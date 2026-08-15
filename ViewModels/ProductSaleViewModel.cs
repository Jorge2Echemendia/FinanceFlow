using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Interfaces;
using FinanceFlow.Domain.Enums;
using FinanceFlow.Presentation.Services;

namespace FinanceFlow.Presentation.ViewModels;

public partial class ProductSaleViewModel : ViewModelBase
{
    private readonly IProductService _productService;
    private readonly IProductSaleRecordService _saleRecordService;

    [ObservableProperty]
    private int _frequencyIndex;

    [ObservableProperty]
    private int _periodCount = 10;

    [ObservableProperty]
    private decimal _expectedQuantityPerPeriod = 10;

    [ObservableProperty]
    private ProductDto? _selectedProduct;

    [ObservableProperty]
    private bool _hasRecords;

    [ObservableProperty]
    private DateTime? _filterFrom;

    [ObservableProperty]
    private DateTime? _filterTo;

    public ObservableCollection<ProductDto> Products { get; } = [];
    public ObservableCollection<ProductSaleRecordDto> Records { get; } = [];

    public List<string> FrequencyOptions { get; } =
    [
        "Días", "Semanas", "Meses", "Años"
    ];

    public ProductSaleViewModel(
        IProductService productService,
        IProductSaleRecordService saleRecordService)
    {
        _productService = productService;
        _saleRecordService = saleRecordService;
    }

    private FrequencyType GetSelectedFrequency() => FrequencyIndex switch
    {
        0 => FrequencyType.Days,
        1 => FrequencyType.Weeks,
        2 => FrequencyType.Months,
        _ => FrequencyType.Years
    };

    [RelayCommand]
    private async Task LoadProductsAsync() => await ExecuteSafe(async () =>
    {
        var products = await _productService.GetAllAsync();
        Products.Clear();
        foreach (var p in products)
            Products.Add(p);

        if (SelectedProduct is null && Products.Count > 0)
            SelectedProduct = Products[0];
    });

    partial void OnSelectedProductChanged(ProductDto? value)
    {
        ClearError();
        if (value is not null)
            _ = ExecuteSafe(() => LoadRecordsInternalAsync(value.Id));
    }

    partial void OnFilterFromChanged(DateTime? value)
    {
        if (SelectedProduct is not null)
            _ = ExecuteSafe(() => LoadRecordsInternalAsync(SelectedProduct.Id));
    }

    partial void OnFilterToChanged(DateTime? value)
    {
        if (SelectedProduct is not null)
            _ = ExecuteSafe(() => LoadRecordsInternalAsync(SelectedProduct.Id));
    }

    [RelayCommand]
    private async Task GeneratePeriodsAsync() => await ExecuteSafe(async () =>
    {
        if (SelectedProduct is null)
        {
            ErrorMessage = "Seleccioná un producto primero.";
            HasError = true;
            return;
        }

        var existing = await _saleRecordService.GetByProductIdAsync(SelectedProduct.Id);
        foreach (var r in existing)
            await _saleRecordService.DeleteAsync(r.Id);

        var frequency = GetSelectedFrequency();
        var startDate = DateTime.UtcNow;
        var dtos = new List<CreateProductSaleRecordDto>(PeriodCount);

        for (int i = 1; i <= PeriodCount; i++)
        {
            var (periodStart, periodEnd) = frequency switch
            {
                FrequencyType.Days => (startDate.AddDays(i - 1), startDate.AddDays(i)),
                FrequencyType.Weeks => (startDate.AddDays((i - 1) * 7), startDate.AddDays(i * 7)),
                FrequencyType.Months => (startDate.AddMonths(i - 1), startDate.AddMonths(i)),
                _ => (startDate.AddYears(i - 1), startDate.AddYears(i))
            };

            dtos.Add(new CreateProductSaleRecordDto(
                SelectedProduct.Id,
                frequency,
                i,
                periodStart,
                periodEnd,
                ExpectedQuantityPerPeriod));
        }

        await _saleRecordService.CreateBatchAsync(dtos);
        await LoadRecordsInternalAsync(SelectedProduct.Id);
    });

    [RelayCommand]
    private async Task LoadRecordsAsync() => await ExecuteSafe(async () =>
    {
        if (SelectedProduct is null) return;
        await LoadRecordsInternalAsync(SelectedProduct.Id);
    });

    private async Task LoadRecordsInternalAsync(Guid productId)
    {
        var records = await _saleRecordService.GetByDateRangeAsync(FilterFrom, FilterTo);
        var filtered = records.Where(r => r.ProductId == productId).ToList();
        Records.Clear();
        foreach (var r in filtered)
            Records.Add(r);

        HasRecords = Records.Count > 0;
    }

    [RelayCommand]
    private async Task ClearFilterAsync() => await ExecuteSafe(async () =>
    {
        FilterFrom = null;
        FilterTo = null;
        if (SelectedProduct is not null)
            await LoadRecordsInternalAsync(SelectedProduct.Id);
    });

    [RelayCommand]
    private async Task UpdateActualQuantityAsync(ProductSaleRecordDto record) => await ExecuteSafe(async () =>
    {
        var updated = await _saleRecordService.UpdateActualQuantityAsync(record.Id, record.ActualQuantity ?? 0);
        var index = Records.IndexOf(record);
        if (index >= 0)
            Records[index] = updated;
    });

    [RelayCommand]
    private async Task ExportCsvAsync() => await ExecuteSafe(async () =>
    {
        if (Records.Count == 0)
        {
            ErrorMessage = "No hay registros para exportar.";
            HasError = true;
            return;
        }

        var path = await ExportService.PickSavePathAsync("ventas", "CSV", "*.csv");
        if (path is null) return;
        await ExportService.ExportSalesCsvAsync(Records.ToList(), path);
    });

    [RelayCommand]
    private async Task ExportPdfAsync() => await ExecuteSafe(async () =>
    {
        if (Records.Count == 0)
        {
            ErrorMessage = "No hay registros para exportar.";
            HasError = true;
            return;
        }

        var path = await ExportService.PickSavePathAsync("ventas", "PDF", "*.pdf");
        if (path is null) return;
        await ExportService.ExportSalesPdfAsync(Records.ToList(), path);
    });

}
