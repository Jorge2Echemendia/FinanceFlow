using System.Globalization;
using Avalonia.Data.Converters;
using FinanceFlow.Presentation.Models;

namespace FinanceFlow.Presentation.Converters;

public class CurrencyConverter : IValueConverter
{
    public static readonly CurrencyConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value switch
        {
            decimal d => AppState.Format(d),
            double dbl => AppState.Format(dbl),
            null => "-",
            _ => value
        };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
