using System.Globalization;
using Avalonia.Data.Converters;

namespace FinanceFlow.Presentation.Converters;

public class TabIndexConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is int selectedIndex && parameter is string s && int.TryParse(s, out var targetIndex))
            return selectedIndex == targetIndex;
        return false;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}