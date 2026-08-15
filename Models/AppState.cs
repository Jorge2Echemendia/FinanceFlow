using FinanceFlow.Application.DTOs;
using FinanceFlow.Domain.Enums;

namespace FinanceFlow.Presentation.Models;

public static class AppState
{
    public static CurrencyType BaseCurrency { get; private set; } = CurrencyType.Cup;
    public static decimal UsdToCupRate { get; private set; } = 600m;
    public static decimal EurToCupRate { get; private set; } = 700m;
    public static string Theme { get; private set; } = "Azul";
    public static bool IsDarkMode { get; private set; }

    public static void Apply(SettingsDto settings)
    {
        BaseCurrency = settings.BaseCurrency;
        UsdToCupRate = settings.UsdToCupRate;
        EurToCupRate = settings.EurToCupRate;
        Theme = settings.Theme;
        IsDarkMode = settings.IsDarkMode;
    }

    public static decimal ConvertFromCup(decimal cupAmount) => BaseCurrency switch
    {
        CurrencyType.Usd => cupAmount / UsdToCupRate,
        CurrencyType.Eur => cupAmount / EurToCupRate,
        _ => cupAmount
    };

    public static string Symbol => BaseCurrency switch
    {
        CurrencyType.Usd => "USD",
        CurrencyType.Eur => "EUR",
        _ => "CUP"
    };

    public static string Format(decimal amount)
        => $"{ConvertFromCup(amount):N2} {Symbol}";

    public static string Format(double amount)
    {
        if (double.IsNaN(amount) || double.IsInfinity(amount))
            return "";
        return Format((decimal)amount);
    }
}
