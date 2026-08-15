using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Interfaces;
using FinanceFlow.Presentation.Models;
using FinanceFlow.Presentation.Services;

namespace FinanceFlow.Presentation.ViewModels;

public partial record NavItem(string Header, int Index);

public partial class MainViewModel : ViewModelBase
{
    private readonly ISettingsService _settingsService;

    public DashboardViewModel Dashboard { get; }
    public SimulationViewModel Simulation { get; }
    public ProductViewModel Products { get; }
    public ProductSaleViewModel ProductSales { get; }
    public SettingsViewModel Settings { get; }
    public HelpViewModel Help { get; }

    [ObservableProperty]
    private int _selectedTab;

    [ObservableProperty]
    private bool _isDarkMode;

    [ObservableProperty]
    private bool _isReady;

    [ObservableProperty]
    private bool _isNavOpen = true;

    [ObservableProperty]
    private bool _isDashboardTab = true;

    [ObservableProperty]
    private bool _isSimulationTab;

    [ObservableProperty]
    private bool _isProductsTab;

    [ObservableProperty]
    private bool _isSalesTab;

    [ObservableProperty]
    private bool _isSettingsTab;

    [ObservableProperty]
    private bool _isHelpTab;

    public IReadOnlyList<NavItem> NavItems { get; } =
    [
        new("Dashboard", 0),
        new("Simulador", 1),
        new("Productos", 2),
        new("Ventas", 3),
        new("Configuración", 4),
        new("Ayuda", 5)
    ];

    partial void OnSelectedTabChanged(int value)
    {
        IsDashboardTab = value == 0;
        IsSimulationTab = value == 1;
        IsProductsTab = value == 2;
        IsSalesTab = value == 3;
        IsSettingsTab = value == 4;
        IsHelpTab = value == 5;

        switch (value)
        {
            case 0: Dashboard.LoadCommand.Execute(null); break;
            case 1: Simulation.LoadSimulationsCommand.Execute(null); break;
            case 2: Products.LoadProductsCommand.Execute(null); break;
            case 3: ProductSales.LoadProductsCommand.Execute(null); break;
            case 4: Settings.InitializeCommand.Execute(null); break;
        }
    }

    [RelayCommand]
    private void OpenHelp() => SelectedTab = 5;

    [RelayCommand]
    private void ToggleNav() => IsNavOpen = !IsNavOpen;

    public MainViewModel(
        ISettingsService settingsService,
        DashboardViewModel dashboard,
        SimulationViewModel simulation,
        ProductViewModel products,
        ProductSaleViewModel productSales,
        SettingsViewModel settings,
        HelpViewModel help)
    {
        _settingsService = settingsService;
        Dashboard = dashboard;
        Simulation = simulation;
        Products = products;
        ProductSales = productSales;
        Settings = settings;
        Help = help;

        Dispatcher.UIThread.Post(async () =>
        {
            await ApplySettingsAsync();
            Dashboard.LoadCommand.Execute(null);
            await Task.Delay(900);
            IsReady = true;
        });
    }

    private async Task ApplySettingsAsync()
    {
        try
        {
            var saved = await _settingsService.GetAsync();
            AppState.Apply(saved);
            ThemeService.Apply(saved.Theme);
            ThemeService.ApplyMode(saved.IsDarkMode);
            IsDarkMode = saved.IsDarkMode;
        }
        catch
        {
            // Si no hay BD disponible, se usan los valores por defecto.
        }
    }

    partial void OnIsDarkModeChanged(bool value)
    {
        ThemeService.ApplyMode(value);
        _ = SaveDarkModeAsync(value);
    }

    private async Task SaveDarkModeAsync(bool value)
    {
        try
        {
            var dto = new UpdateSettingsDto(
                AppState.BaseCurrency,
                AppState.UsdToCupRate,
                AppState.EurToCupRate,
                AppState.Theme,
                value);
            var saved = await _settingsService.UpdateAsync(dto);
            AppState.Apply(saved);
        }
        catch
        {
            // Si falla la persistencia, el cambio visual se mantiene en la sesión.
        }
    }
}
