using System.Text;
using Avalonia.Platform.Storage;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Presentation.Models;
using SkiaSharp;

namespace FinanceFlow.Presentation.Services;

public static class ExportService
{
    public static async Task<bool> PickSaveFileAsync(string suggestedFileName, string fileTypeName, params string[] patterns)
    {
        var window = App.MainWindow;
        if (window is null) return false;

        var file = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = suggestedFileName,
            FileTypeChoices = [new FilePickerFileType(fileTypeName) { Patterns = patterns }]
        });

        return file is not null;
    }

    public static async Task<string?> PickSavePathAsync(string suggestedFileName, string fileTypeName, params string[] patterns)
    {
        var window = App.MainWindow;
        if (window is null) return null;

        var file = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = suggestedFileName,
            FileTypeChoices = [new FilePickerFileType(fileTypeName) { Patterns = patterns }]
        });

        return file?.TryGetLocalPath();
    }

    public static async Task ExportSalesCsvAsync(IReadOnlyList<ProductSaleRecordDto> records, string path)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Período;Producto;Frecuencia;Cant. Esperada;Cant. Real;Ingreso Esperado;Ingreso Real;Costo Esperado;Costo Real;Ganancia Esperada;Ganancia Real;Pérdida (no vendido)");
        foreach (var r in records)
        {
            sb.AppendLine(string.Join(";",
                r.PeriodNumber,
                Csv(r.ProductName),
                r.FrequencyType,
                Csv(r.ExpectedQuantity.ToString("N2")),
                Csv(r.ActualQuantity?.ToString("N2") ?? ""),
                Csv(Format(r.ExpectedRevenue)),
                Csv(Format(r.ActualRevenue)),
                Csv(Format(r.ExpectedCost)),
                Csv(Format(r.ActualCost)),
                Csv(Format(r.ExpectedGain)),
                Csv(Format(r.ActualGain)),
                Csv(Format(r.LostRevenue))));
        }
        await File.WriteAllTextAsync(path, sb.ToString(), Encoding.UTF8);
    }

    public static Task ExportSalesPdfAsync(IReadOnlyList<ProductSaleRecordDto> records, string path)
    {
        var headers = new[] { "Período", "Producto", "Cant. Esp", "Cant. Real", "Ingreso Esp", "Ingreso Real", "Ganancia" };
        var rows = records.Select(r => new[] {
            r.PeriodNumber.ToString(),
            r.ProductName,
            r.ExpectedQuantity.ToString("N2"),
            r.ActualQuantity?.ToString("N2") ?? "",
            Format(r.ExpectedRevenue),
            Format(r.ActualRevenue),
            Format(r.ActualGain ?? r.ExpectedGain)
        }).ToList();
        return WritePdfAsync($"Informe de Ventas — {DateTime.Now:dd/MM/yyyy}", headers, rows, path);
    }

    public static async Task ExportSimulationsCsvAsync(IReadOnlyList<SimulationDto> simulations, string path)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Nombre;Capital Inicial;Tasa (%);Aporte Rec;Total Períodos;Total Invertido;Capital Final;Ganancia Neta");
        foreach (var s in simulations)
        {
            sb.AppendLine(string.Join(";",
                Csv(s.Name),
                Csv(Format(s.InitialCapital)),
                Csv(s.InterestRate.ToString("N2")),
                Csv(Format(s.RecurringContribution)),
                s.TotalPeriods,
                Csv(Format(s.TotalInvested)),
                Csv(Format(s.FinalCapital)),
                Csv(Format(s.NetGain))));
        }
        await File.WriteAllTextAsync(path, sb.ToString(), Encoding.UTF8);
    }

    public static Task ExportSimulationsPdfAsync(IReadOnlyList<SimulationDto> simulations, string path)
    {
        var headers = new[] { "Nombre", "Capital Inicial", "Tasa (%)", "Total Invertido", "Capital Final", "Ganancia Neta" };
        var rows = simulations.Select(s => new[] {
            s.Name,
            Format(s.InitialCapital),
            s.InterestRate.ToString("N2"),
            Format(s.TotalInvested),
            Format(s.FinalCapital),
            Format(s.NetGain)
        }).ToList();
        return WritePdfAsync($"Informe de Simulaciones — {DateTime.Now:dd/MM/yyyy}", headers, rows, path);
    }

    private static string Csv(string value)
        => $"\"{value.Replace("\"", "\"\"")}\"";

    private static string Format(decimal? value)
        => value.HasValue ? AppState.Format(value.Value) : "";

    private static async Task WritePdfAsync(string title, string[] headers, List<string[]> rows, string path)
    {
        await using var stream = File.OpenWrite(path);
        using var document = SKDocument.CreatePdf(stream);

        // Dibujar todas las páginas necesarias
        bool hasMoreRows;
        int startIndex = 0;
        do
        {
            using var canvas = document.BeginPage(612, 792); // A4 tamaño en puntos (8.5x11 pulgadas)
            startIndex = DrawPdfPage(canvas, title, headers, rows, startIndex, out hasMoreRows);
            document.EndPage();
        } while (hasMoreRows);

        document.Close();
        await Task.CompletedTask;
    }

    private static int DrawPdfPage(SKCanvas canvas, string title, string[] headers, List<string[]> rows, int startIndex, out bool hasMoreRows)
    {
        const int xStart = 40;
        const int yStart = 70;
        const int rowHeight = 22;
        const int maxRowsPerPage = 28; // Ajustado para que quepan con el título

        // Fuentes
        var titlePaint = new SKPaint
        {
            Color = SKColors.Black,
            TextSize = 20,
            IsAntialias = true,
            Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyleWeight.Bold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
        };
        var headerPaint = new SKPaint
        {
            Color = SKColors.White,
            TextSize = 11,
            IsAntialias = true,
            Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyleWeight.Bold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
        };
        var cellPaint = new SKPaint
        {
            Color = SKColors.Black,
            TextSize = 10,
            IsAntialias = true,
            Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
        };
        var headerBg = new SKPaint { Color = new SKColor(21, 101, 192) };
        var zebraBg = new SKPaint { Color = new SKColor(232, 234, 246) };

        // Calcular ancho de columnas dinámicamente
        int[] colWidths = new int[headers.Length];
        for (int i = 0; i < headers.Length; i++)
        {
            // Ancho inicial basado en el título
            int width = (int)Math.Ceiling(headerPaint.MeasureText(headers[i])) + 16;
            // Revisar todas las filas (solo hasta el final de la página) para ajustar
            for (int r = startIndex; r < Math.Min(startIndex + maxRowsPerPage, rows.Count); r++)
            {
                if (i < rows[r].Length)
                {
                    float textWidth = cellPaint.MeasureText(rows[r][i] ?? "");
                    width = Math.Max(width, (int)Math.Ceiling(textWidth) + 16);
                }
            }
            colWidths[i] = Math.Clamp(width, 50, 180); // límite para evitar desborde
        }
        // Asegurar que el total quepa en el ancho de la página (612 - 2*xStart)
        int totalWidth = colWidths.Sum();
        if (totalWidth > 612 - 2 * xStart)
        {
            // Reducir proporcionalmente si es necesario
            float scale = (612 - 2 * xStart) / (float)totalWidth;
            for (int i = 0; i < colWidths.Length; i++)
                colWidths[i] = (int)(colWidths[i] * scale);
        }

        // Dibujar título
        canvas.DrawText(title, xStart, 40, titlePaint);

        // Dibujar encabezados
        int y = yStart;
        canvas.DrawRect(xStart, y - 16, colWidths.Sum(), rowHeight, headerBg);
        float currentX = xStart;
        for (int i = 0; i < headers.Length; i++)
        {
            // Truncar el texto del encabezado si es muy largo
            string text = TruncateText(headers[i], colWidths[i] - 8, headerPaint);
            canvas.DrawText(text, currentX + 4, y, headerPaint);
            currentX += colWidths[i];
        }
        y += rowHeight;

        // Dibujar filas
        int rowsProcessed = 0;
        int maxRows = Math.Min(maxRowsPerPage, rows.Count - startIndex);
        for (int r = 0; r < maxRows; r++)
        {
            int rowIndex = startIndex + r;
            if (rowIndex >= rows.Count) break;

            if (r % 2 == 1)
                canvas.DrawRect(xStart, y - 16, colWidths.Sum(), rowHeight, zebraBg);

            currentX = xStart;
            for (int c = 0; c < Math.Min(headers.Length, rows[rowIndex].Length); c++)
            {
                string cellText = TruncateText(rows[rowIndex][c] ?? "", colWidths[c] - 8, cellPaint);
                canvas.DrawText(cellText, currentX + 4, y, cellPaint);
                currentX += colWidths[c];
            }
            y += rowHeight;
            rowsProcessed++;
        }

        hasMoreRows = startIndex + rowsProcessed < rows.Count;
        return startIndex + rowsProcessed;
    }

    private static string TruncateText(string text, int maxWidthPixels, SKPaint paint)
    {
        if (string.IsNullOrEmpty(text)) return text;
        float fullWidth = paint.MeasureText(text);
        if (fullWidth <= maxWidthPixels) return text;

        // Reducir progresivamente añadiendo "..."
        string ellipsis = "…";
        for (int i = text.Length; i > 0; i--)
        {
            string candidate = text.Substring(0, i) + ellipsis;
            if (paint.MeasureText(candidate) <= maxWidthPixels)
                return candidate;
        }
        return ellipsis;
    }
}