using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using FinanceFlow.Application.Interfaces;
using FinanceFlow.Application.Services;
using FinanceFlow.Domain.Interfaces;
using FinanceFlow.Infrastructure.Data;
using FinanceFlow.Infrastructure.Repositories;
using FinanceFlow.Presentation.ViewModels;
using FinanceFlow.Presentation.Views;
using FinanceFlow.Presentation.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceFlow.Presentation;

public partial class App : Avalonia.Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var collection = new ServiceCollection();
        ConfigureServices(collection);
        Services = collection.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = Services.GetRequiredService<MainViewModel>(),
            };
            MainWindow = (MainWindow)desktop.MainWindow;
        }

        base.OnFrameworkInitializationCompleted();
    }

    public static MainWindow? MainWindow { get; private set; }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(DbConfig.ConnectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ISimulationRepository, SimulationRepository>();
        services.AddScoped<IProductSaleRecordRepository, ProductSaleRecordRepository>();
        services.AddScoped<ISettingRepository, SettingRepository>();

        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ISimulationService, SimulationService>();
        services.AddScoped<IProductSaleRecordService, ProductSaleRecordService>();
        services.AddScoped<ISettingsService, SettingsService>();

        services.AddTransient<DashboardViewModel>();
        services.AddTransient<SimulationViewModel>();
        services.AddTransient<ProductViewModel>();
        services.AddTransient<ProductSaleViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<HelpViewModel>();
        services.AddTransient<MainViewModel>();
    }
}
