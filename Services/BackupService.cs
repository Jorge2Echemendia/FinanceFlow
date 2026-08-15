using System.Diagnostics;
using System.Text;
using FinanceFlow.Infrastructure.Data;

namespace FinanceFlow.Presentation.Services;

public static class BackupService
{
    private static string DatabaseName => DbConfig.DatabaseName;
    private static string User => DbConfig.User;
    private static string Password => DbConfig.Password;
    private static string Host => DbConfig.Host;

    public static async Task<bool> BackupDatabaseAsync(string outputPath)
    {
        var pgDump = FindPgDump();
        if (pgDump is null)
            throw new InvalidOperationException(
                "No se encontró pg_dump.exe. Instalá PostgreSQL o indicá la ruta correcta en la carpeta bin de PostgreSQL.");

        var psi = new ProcessStartInfo
        {
            FileName = pgDump,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8
        };

        psi.ArgumentList.Add("-h");
        psi.ArgumentList.Add(Host);
        psi.ArgumentList.Add("-U");
        psi.ArgumentList.Add(User);
        psi.ArgumentList.Add("--format=custom");
        psi.ArgumentList.Add("-f");
        psi.ArgumentList.Add(outputPath);
        psi.ArgumentList.Add(DatabaseName);

        psi.Environment["PGPASSWORD"] = Password;

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("No se pudo iniciar pg_dump.");

        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"pg_dump falló: {stderr}");

        return File.Exists(outputPath);
    }

    private static string? FindPgDump()
    {
        var candidates = new List<string>
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PostgreSQL")
        };

        foreach (var baseDir in candidates)
        {
            if (!Directory.Exists(baseDir)) continue;

            var versions = Directory.GetDirectories(baseDir)
                .OrderByDescending(Path.GetFileName);
            foreach (var versionDir in versions)
            {
                var candidate = Path.Combine(versionDir, "bin", "pg_dump.exe");
                if (File.Exists(candidate))
                    return candidate;
            }
        }

        return null;
    }
}
