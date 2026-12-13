using System.IO;
using System.Text;

namespace NexaIsland.Services;

internal static class CrashLogger
{
    private const long MaxFileBytes = 1_048_576;
    private const int RetainedFiles = 3;
    private static readonly object Sync = new();
    private static string? _activeDirectory;

    public static string CurrentLogPath
    {
        get
        {
            try { return Path.Combine(GetWritableLogDirectory(), "nexaisland.log"); }
            catch { return Path.Combine(Path.GetTempPath(), "nexaisland-startup.log"); }
        }
    }

    public static void Write(string category, Exception? exception, string? message = null)
    {
        var entry = new StringBuilder()
            .Append(DateTimeOffset.Now.ToString("O"))
            .Append(" [").Append(category).Append("] ")
            .Append("pid=").Append(Environment.ProcessId).Append(' ')
            .AppendLine(message ?? exception?.Message ?? "(no details)");
        if (exception is not null) entry.AppendLine(exception.ToString());
        entry.AppendLine();

        lock (Sync)
        {
            try
            {
                var directory = GetWritableLogDirectory();
                RotateIfNeeded(directory);
                File.AppendAllText(Path.Combine(directory, "nexaisland.log"), entry.ToString(), Encoding.UTF8);
            }
            catch { TryWriteFallback(entry.ToString()); }
        }
    }

    private static string GetWritableLogDirectory()
    {
        if (!string.IsNullOrWhiteSpace(_activeDirectory)) return _activeDirectory;
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var candidates = new[]
        {
            Path.Combine(localAppData, "NexaIsland", "logs"),
            Path.Combine(Path.GetTempPath(), "NexaIsland", "logs")
        };

        foreach (var candidate in candidates)
        {
            try
            {
                Directory.CreateDirectory(candidate);
                var probe = Path.Combine(candidate, ".write-test-" + Environment.ProcessId);
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                _activeDirectory = candidate;
                return candidate;
            }
            catch { /* Try temp when the profile is redirected or read-only. */ }
        }
        return Path.GetTempPath();
    }

    private static void RotateIfNeeded(string directory)
    {
        var currentPath = Path.Combine(directory, "nexaisland.log");
        var current = new FileInfo(currentPath);
        if (!current.Exists || current.Length < MaxFileBytes) return;
        var oldest = Path.Combine(directory, $"nexaisland.{RetainedFiles - 1}.log");
        if (File.Exists(oldest)) File.Delete(oldest);
        for (var index = RetainedFiles - 2; index >= 1; index--)
        {
            var source = Path.Combine(directory, $"nexaisland.{index}.log");
            var destination = Path.Combine(directory, $"nexaisland.{index + 1}.log");
            if (File.Exists(source)) File.Move(source, destination, true);
        }
        File.Move(currentPath, Path.Combine(directory, "nexaisland.1.log"), true);
    }

    private static void TryWriteFallback(string entry)
    {
        try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "nexaisland-startup.log"), entry, Encoding.UTF8); }
        catch { /* Diagnostics must never replace the original failure. */ }
    }
}
