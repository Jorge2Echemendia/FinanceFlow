using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;

namespace FinanceFlow.Presentation.Services;

public static class ThemeService
{
    private static readonly Dictionary<string, (string Primary, string Dark, string Light, string Accent, string Hover)> Palettes = new()
    {
        ["Azul"] = ("#1565C0", "#0D47A1", "#E3F2FD", "#1976D2", "#BBDEFB"),
        ["Verde"] = ("#2E7D32", "#1B5E20", "#E8F5E9", "#388E3C", "#C8E6C9"),
        ["Rojo"] = ("#C62828", "#B71C1C", "#FFEBEE", "#E53935", "#FFCDD2"),
        ["Violeta"] = ("#6A1B9A", "#4A148C", "#F3E5F5", "#8E24AA", "#E1BEE7"),
        ["Naranja"] = ("#E65100", "#BF360C", "#FFF3E0", "#F57C00", "#FFE0B2")
    };

    public static void Apply(string themeName)
    {
        if (!Palettes.TryGetValue(themeName, out var palette))
            palette = Palettes["Azul"];

        var resources = Avalonia.Application.Current!.Resources;
        resources["PrimaryBrush"] = Brush(palette.Primary);
        resources["PrimaryDarkBrush"] = Brush(palette.Dark);
        resources["PrimaryLightBrush"] = Brush(palette.Light);
        resources["AccentBrush"] = Brush(palette.Accent);
        resources["HoverBrush"] = Brush(palette.Hover);
    }

    public static void ApplyMode(bool isDark)
    {
        var app = Avalonia.Application.Current!;
        app.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;

        var resources = app.Resources;
        resources["ContentBackgroundBrush"] = Brush(isDark ? "#121212" : "#FFFFFF");
        resources["CardBackgroundBrush"] = Brush(isDark ? "#1E1E1E" : "#FFFFFF");
        resources["ContentForegroundBrush"] = Brush(isDark ? "#E0E0E0" : "#212121");
        resources["SubtleForegroundBrush"] = Brush(isDark ? "#9E9E9E" : "#757575");
        resources["PanelBorderBrush"] = Brush(isDark ? "#333333" : "#E0E0E0");
        resources["HeaderForegroundBrush"] = Brush(isDark ? "#90CAF9" : "#0D47A1");
    }

    private static SolidColorBrush Brush(string hex)
        => new(Color.Parse(hex));
}
