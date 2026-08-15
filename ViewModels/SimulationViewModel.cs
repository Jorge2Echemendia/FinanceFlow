using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Interfaces;
using FinanceFlow.Domain.Enums;
using FinanceFlow.Presentation.Models;
using FinanceFlow.Presentation.Services;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FinanceFlow.Presentation.ViewModels;

public partial class SimulationViewModel : ViewModelBase
{
    private readonly ISimulationService _simulationService;

    [ObservableProperty]
    private string _simulationName = "Mi Simulación";

    [ObservableProperty]
    private decimal _initialCapital = 10000;

    [ObservableProperty]
    private decimal _interestRate = 5;

    [ObservableProperty]
    private decimal _recurringContribution = 500;

    [ObservableProperty]
    private int _frequencyIndex;

    [ObservableProperty]
    private int _totalPeriods = 12;

    [ObservableProperty]
    private bool _hasResult;

    [ObservableProperty]
    private string _resultSummary = "";

    [ObservableProperty]
    private SimulationDto? _selectedSimulation;

    public ObservableCollection<SimulationPeriodDto> Periods { get; } = [];
    public ObservableCollection<SimulationDto> SavedSimulations { get; } = [];

    [ObservableProperty]
    private SimulationDto? _simulationA;

    [ObservableProperty]
    private SimulationDto? _simulationB;

    [ObservableProperty]
    private bool _showComparison;

    public ObservableCollection<ISeries> ComparisonSeries { get; } = new();
    public ObservableCollection<Axis> ComparisonXAxes { get; } = new();
    [ObservableProperty]
    private bool _useRealTimeAxis = true;
    public Axis[] ComparisonYAxes { get; private set; } =
        [new Axis { Labeler = v => AppState.Format(v) }];


    public List<string> FrequencyOptions { get; } =
    [
        "Días", "Semanas", "Meses", "Años"
    ];

    public SimulationViewModel(ISimulationService simulationService)
    {
        _simulationService = simulationService;
    }

    private FrequencyType GetSelectedFrequency() => FrequencyIndex switch
    {
        0 => FrequencyType.Days,
        1 => FrequencyType.Weeks,
        2 => FrequencyType.Months,
        _ => FrequencyType.Years
    };

    [RelayCommand]
    private async Task RunAsync() => await ExecuteSafe(async () =>
    {
        var dto = new RunSimulationDto(
            SimulationName,
            InitialCapital,
            InterestRate,
            RecurringContribution,
            GetSelectedFrequency(),
            TotalPeriods);

        var result = await _simulationService.RunAsync(dto);

        Periods.Clear();
        foreach (var p in result.Periods)
            Periods.Add(p);

        ResultSummary =
            $"Total Invertido: {AppState.Format(result.TotalInvested)} | " +
            $"Capital Final: {AppState.Format(result.FinalCapital)} | " +
            $"Ganancia Neta: {AppState.Format(result.NetGain)} | " +
            $"Interés Total: {AppState.Format(result.TotalInterest)}";

        HasResult = true;
        await LoadSimulationsAsync();
    });

    [RelayCommand]
    private async Task LoadSimulationsAsync() => await ExecuteSafe(async () =>
    {
        var simulations = await _simulationService.GetAllAsync();
        SavedSimulations.Clear();
        foreach (var s in simulations)
            SavedSimulations.Add(s);
    });

    [RelayCommand]
    private async Task DeleteSimulationAsync(Guid id) => await ExecuteSafe(async () =>
    {
        await _simulationService.DeleteAsync(id);
        await LoadSimulationsAsync();
    });

    [RelayCommand]
    private async Task ExportCsvAsync() => await ExecuteSafe(async () =>
    {
        if (SavedSimulations.Count == 0)
        {
            ErrorMessage = "No hay simulaciones para exportar.";
            HasError = true;
            return;
        }

        var path = await ExportService.PickSavePathAsync("simulaciones", "CSV", "*.csv");
        if (path is null) return;
        await ExportService.ExportSimulationsCsvAsync(SavedSimulations.ToList(), path);
    });

    [RelayCommand]
    private async Task ExportPdfAsync() => await ExecuteSafe(async () =>
    {
        if (SavedSimulations.Count == 0)
        {
            ErrorMessage = "No hay simulaciones para exportar.";
            HasError = true;
            return;
        }

        var path = await ExportService.PickSavePathAsync("simulaciones", "PDF", "*.pdf");
        if (path is null) return;
        await ExportService.ExportSimulationsPdfAsync(SavedSimulations.ToList(), path);
    });

    partial void OnSelectedSimulationChanged(SimulationDto? value)
    {
        if (value is null) return;

        Periods.Clear();
        foreach (var p in value.Periods)
            Periods.Add(p);

        ResultSummary =
            $"Total Invertido: {AppState.Format(value.TotalInvested)} | " +
            $"Capital Final: {AppState.Format(value.FinalCapital)} | " +
            $"Ganancia Neta: {AppState.Format(value.NetGain)} | " +
            $"Interés Total: {AppState.Format(value.TotalInterest)}";

        HasResult = true;
    }

    partial void OnSimulationAChanged(SimulationDto? value) => UpdateComparisonChart();
    partial void OnSimulationBChanged(SimulationDto? value) => UpdateComparisonChart();
    partial void OnUseRealTimeAxisChanged(bool value) => UpdateComparisonChart();

    private void UpdateComparisonChart()
    {
        try
        {
            ComparisonSeries.Clear();
            ComparisonXAxes.Clear();

            if (SimulationA is null || SimulationB is null) return;

            var aPeriods = SimulationA.Periods.ToList();
            var bPeriods = SimulationB.Periods.ToList();

            if (aPeriods.Count == 0 || bPeriods.Count == 0) return;
            IReadOnlyList<ObservablePoint> aPoints, bPoints;

            // Calcular valores X e Y según el modo seleccionado
            if (UseRealTimeAxis)
            {
                aPoints = GetTimePoints(aPeriods, SimulationA.Frequency);
                bPoints = GetTimePoints(bPeriods, SimulationB.Frequency);
            }
            else
            {
                // Modo clásico: X = índice del período
                aPoints = aPeriods.Select((p, i) => new ObservablePoint(i, (double)p.FinalCapital)).ToList();
                bPoints = bPeriods.Select((p, i) => new ObservablePoint(i, (double)p.FinalCapital)).ToList();
            }

            // Serie A
            var seriesA = new LineSeries<ObservablePoint>
            {
                Name = $"{SimulationA.Name} ({SimulationA.Frequency})",
                Values = aPoints,
                Stroke = new SolidColorPaint(new SKColor(21, 101, 192), 3),
                Fill = null,
                GeometryFill = new SolidColorPaint(new SKColor(21, 101, 192)),
                GeometryStroke = new SolidColorPaint(SKColors.White),
                GeometrySize = 5
            };

            // Serie B
            var seriesB = new LineSeries<ObservablePoint>
            {
                Name = $"{SimulationB.Name} ({SimulationB.Frequency})",
                Values = bPoints,
                Stroke = new SolidColorPaint(new SKColor(46, 125, 50), 3),
                Fill = null,
                GeometryFill = new SolidColorPaint(new SKColor(46, 125, 50)),
                GeometryStroke = new SolidColorPaint(SKColors.White),
                GeometrySize = 5
            };

            ComparisonSeries.Add(seriesA);
            ComparisonSeries.Add(seriesB);

            // Configurar el eje X
            var xAxis = new Axis
            {
                Labeler = value =>
                {
                    if (!UseRealTimeAxis)
                        return $"P{(int)value + 1}";

                    // Formatear el tiempo en días de forma legible
                    if (value < 1) return "0 d";
                    if (value < 30) return $"{value:F0} d";
                    if (value < 365) return $"{(int)(value / 30)} m"; // meses aproximados
                    return $"{(int)(value / 365)} a"; // años
                }
            };

            ComparisonXAxes.Add(xAxis);
        }
        catch (Exception ex)
        {

            SetError(ex);
        }

    }
    private IReadOnlyList<ObservablePoint> GetTimePoints(
    IEnumerable<SimulationPeriodDto> periods,
    FrequencyType frequency)
    {
        int daysPerPeriod = frequency switch
        {
            FrequencyType.Days => 1,
            FrequencyType.Weeks => 7,
            FrequencyType.Months => 30,
            FrequencyType.Years => 365,
            _ => 1
        };

        return periods
            .Select((p, i) => new ObservablePoint(i * daysPerPeriod, (double)p.FinalCapital))
            .ToList(); // .ToList() devuelve List<ObservablePoint>, que implementa IReadOnlyList
    }
}
