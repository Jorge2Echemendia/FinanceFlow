using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Interfaces;
using FinanceFlow.Domain.Enums;
using FinanceFlow.Presentation.Models;
using FinanceFlow.Presentation.Services;
namespace FinanceFlow.Presentation.ViewModels;

public partial record ThemeOption(string Name, string ColorHex);

public partial class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private int _baseCurrencyIndex;

    [ObservableProperty]
    private decimal _usdToCupRate = 600;

    [ObservableProperty]
    private decimal _eurToCupRate = 700;

    [ObservableProperty]
    private ThemeOption? _selectedTheme;

    [ObservableProperty]
    private bool _isDarkMode;

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    private bool _hasStatus;

    public List<string> CurrencyOptions { get; } = ["CUP", "USD", "EUR"];

    public IReadOnlyList<ThemeOption> ThemeOptions { get; } =
    [
        new("Azul", "#1565C0"),
        new("Verde", "#2E7D32"),
        new("Rojo", "#C62828"),
        new("Violeta", "#6A1B9A"),
        new("Naranja", "#E65100")
    ];

    public SettingsViewModel(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    private CurrencyType GetSelectedCurrency() => BaseCurrencyIndex switch
    {
        1 => CurrencyType.Usd,
        2 => CurrencyType.Eur,
        _ => CurrencyType.Cup
    };

    [RelayCommand]
    private async Task InitializeAsync() => await ExecuteSafe(async () =>
    {
        var settings = await _settingsService.GetAsync();
        BaseCurrencyIndex = settings.BaseCurrency switch
        {
            CurrencyType.Usd => 1,
            CurrencyType.Eur => 2,
            _ => 0
        };
        UsdToCupRate = settings.UsdToCupRate;
        EurToCupRate = settings.EurToCupRate;
        SelectedTheme = ThemeOptions.FirstOrDefault(t => t.Name == settings.Theme) ?? ThemeOptions[0];
        IsDarkMode = settings.IsDarkMode;
        HasStatus = false;
    });

    partial void OnSelectedThemeChanged(ThemeOption? value)
    {
        if (value is not null)
            ThemeService.Apply(value.Name);
    }

    [RelayCommand]
    private async Task SaveAsync() => await ExecuteSafe(async () =>
    {
        if (UsdToCupRate <= 0 || EurToCupRate <= 0)
        {
            ErrorMessage = "Las tasas de conversión deben ser mayores que cero.";
            HasError = true;
            return;
        }

        var dto = new UpdateSettingsDto(
            GetSelectedCurrency(),
            UsdToCupRate,
            EurToCupRate,
            SelectedTheme?.Name ?? "Azul",
            IsDarkMode);

        var saved = await _settingsService.UpdateAsync(dto);
        AppState.Apply(saved);
        ThemeService.Apply(saved.Theme);
        ThemeService.ApplyMode(saved.IsDarkMode);

        StatusMessage = "Configuración guardada correctamente.";
        HasStatus = true;
    });

    [RelayCommand]
    private async Task BackupDatabaseAsync() => await ExecuteSafe(async () =>
    {
        var path = await ExportService.PickSavePathAsync(
            $"backup_financeflow_{DateTime.Now:yyyyMMdd_HHmmss}",
            "PostgreSQL Backup",
            "*.backup", "*.dump");

        if (path is null) return;

        await BackupService.BackupDatabaseAsync(path);

        StatusMessage = $"Backup creado correctamente en: {path}";
        HasStatus = true;
    });
}
