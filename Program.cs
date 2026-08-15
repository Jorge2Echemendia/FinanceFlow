using Avalonia;

namespace FinanceFlow.Presentation;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var logPath = Path.Combine(AppContext.BaseDirectory, "crash.log");
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            File.AppendAllText(logPath, $"[{DateTime.Now:O}] UNHANDLED: {e.ExceptionObject}{Environment.NewLine}");
        TaskScheduler.UnobservedTaskException += (s, e) =>
            File.AppendAllText(logPath, $"[{DateTime.Now:O}] TASK: {e.Exception}{Environment.NewLine}");
        try
        {
            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            File.AppendAllText(logPath, $"[{DateTime.Now:O}] MAIN: {ex}{Environment.NewLine}");
            Console.Error.WriteLine($"Error al iniciar la aplicación: {ex}");
            throw;
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()

            .WithInterFont()
            .LogToTrace();
}
