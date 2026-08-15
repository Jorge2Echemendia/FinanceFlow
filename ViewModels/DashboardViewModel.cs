using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Interfaces;
using FinanceFlow.Presentation.Models;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FinanceFlow.Presentation.ViewModels;

public partial class DashboardViewModel : ViewModelBase
{
    private readonly ISimulationService _simulationService;
    private readonly IProductSaleRecordService _saleRecordService;

    public ObservableCollection<RecentSaleDto> RecentSales { get; } = [];
    public ObservableCollection<RecentSimulationDto> RecentSimulations { get; } = [];

    [ObservableProperty]
    private bool _hasSales;

    [ObservableProperty]
    private bool _hasSimulations;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private decimal _totalRevenue;

    [ObservableProperty]
    private decimal _totalGain;

    [ObservableProperty]
    private string? _bestProductName;

    [ObservableProperty]
    private decimal _bestProductGain;

    [ObservableProperty]
    private decimal _lostRevenue;

    [ObservableProperty]
    private int _productCount;

    public ISeries[] SalesSeries { get; private set; } = [];
    public Axis[] SalesXAxes { get; private set; } = [];
    public Axis[] SalesYAxes { get; private set; } =
        [new Axis { Labeler = v => AppState.Format(v) }];

    public ISeries[] SimulationSeries { get; private set; } = [];
    public Axis[] SimulationXAxes { get; private set; } = [];
    public Axis[] SimulationYAxes { get; private set; } =
        [new Axis { Labeler = v => AppState.Format(v) }];

    public DashboardViewModel(
        ISimulationService simulationService,
        IProductSaleRecordService saleRecordService)
    {
        _simulationService = simulationService;
        _saleRecordService = saleRecordService;
    }

    [RelayCommand]
    private async Task LoadAsync() => await ExecuteSafe(async () =>
    {
        IsLoading = true;
        try
        {
            var summary = await _saleRecordService.GetDashboardSummaryAsync();
            var sales = await _saleRecordService.GetRecentAsync(5);
            var simulations = await _simulationService.GetRecentAsync(5);

            TotalRevenue = summary.TotalRevenue;
            TotalGain = summary.TotalGain;
            BestProductName = summary.BestProductName;
            BestProductGain = summary.BestProductGain;
            LostRevenue = summary.LostRevenue;
            ProductCount = summary.ProductCount;

            RecentSales.Clear();
            foreach (var s in sales)
                RecentSales.Add(s);

            RecentSimulations.Clear();
            foreach (var s in simulations)
                RecentSimulations.Add(s);

            HasSales = RecentSales.Count > 0;
            HasSimulations = RecentSimulations.Count > 0;

            BuildSalesChart(sales);
            BuildSimulationChart(simulations);
        }
        finally
        {
            IsLoading = false;
        }
    });

    private void BuildSalesChart(IReadOnlyList<RecentSaleDto> sales)
    {
        if (sales.Count == 0)
        {
            SalesSeries = [];
            OnPropertyChanged(nameof(SalesSeries));
            return;
        }

        SalesSeries =
        [
            new ColumnSeries<double?>
            {
                Name = "Ingreso Esperado",
                Values = sales.Select(s => (double?)s.ExpectedRevenue).ToArray(),
                Fill = new SolidColorPaint(new SKColor(21, 101, 192))
            },
            new ColumnSeries<double?>
            {
                Name = "Ingreso Real",
                Values = sales.Select(s => s.ActualRevenue is null ? null : (double?)s.ActualRevenue).ToArray(),
                Fill = new SolidColorPaint(new SKColor(46, 125, 50))
            },
            new ColumnSeries<double?>
            {
                Name = "Ganancia Real",
                Values = sales.Select(s => s.ActualGain is null ? null : (double?)s.ActualGain).ToArray(),
                Fill = new SolidColorPaint(new SKColor(255, 167, 38))
            }
        ];

        SalesXAxes =
        [
            new Axis
            {
                Labels = sales.Select(s => $"{s.ProductName} P{s.PeriodNumber}").ToArray(),
                LabelsRotation = -20
            }
        ];

        OnPropertyChanged(nameof(SalesSeries));
        OnPropertyChanged(nameof(SalesXAxes));
    }

    private void BuildSimulationChart(IReadOnlyList<RecentSimulationDto> simulations)
    {
        if (simulations.Count == 0)
        {
            SimulationSeries = [];
            OnPropertyChanged(nameof(SimulationSeries));
            return;
        }

        SimulationSeries =
        [
            new LineSeries<double>
            {
                Name = "Capital Final",
                Values = simulations.Select(s => (double)s.FinalCapital).ToArray(),
                Stroke = new SolidColorPaint(new SKColor(21, 101, 192), 3),
                Fill = null,
                GeometryFill = new SolidColorPaint(new SKColor(21, 101, 192)),
                GeometryStroke = new SolidColorPaint(SKColors.White),
                GeometrySize = 6
            }
        ];

        SimulationXAxes =
        [
            new Axis
            {
                Labels = simulations.Select(s => s.Name).ToArray(),
                LabelsRotation = -20
            }
        ];

        OnPropertyChanged(nameof(SimulationSeries));
        OnPropertyChanged(nameof(SimulationXAxes));
    }
}
