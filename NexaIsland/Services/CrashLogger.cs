using System.IO;
using System.Text;

namespace NexaIsland.Services;

internal static class CrashLogger
{
    private const long MaxFileBytes = 1_048_576;
    private const int RetainedFiles = 3;
    private static readonly object Sync = new();
    private static readonly string PrimaryDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NexaIsland", "logs");
    private static readonly string TemporaryDirectory = Path.Combine(Path.GetTempPath(), "NexaIsland", "logs");
    private static string? _activeDirectory;

    public static string CurrentLogPath
    {
        get
        {
            lock (Sync)
                return Path.Combine(_activeDirectory ?? PrimaryDirectory, "nexaisland.log");
        }
    }

    public static void Write(string category, Exception? exception, string? message = null)
    {
        lock (Sync)
        {
            var entry = new StringBuilder()
                .Append(DateTimeOffset.Now.ToString("O"))
                .Append(" [").Append(category).Append("] ")
                .AppendLine(message ?? exception?.Message ?? "(no details)");
            if (exception is not null)
                entry.AppendLine(exception.ToString());
            entry.AppendLine();

            var directories = new[] { _activeDirectory, PrimaryDirectory, TemporaryDirectory }
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct(StringComparer.OrdinalIgnoreCase);

            foreach (var directory in directories)
            {
                try
                {
                    Directory.CreateDirectory(directory!);
                    RotateIfNeeded(directory!);
                    File.AppendAllText(Path.Combine(directory!, "nexaisland.log"), entry.ToString(), Encoding.UTF8);
                    _activeDirectory = directory;
                    return;
                }
                catch
                {
                    // Try the next safe location. Logging must never replace the original failure.
                }
            }
        }
    }

    private static void RotateIfNeeded(string directory)
    {
        var currentPath = Path.Combine(directory, "nexaisland.log");
        var current = new FileInfo(currentPath);
        if (!current.Exists || current.Length < MaxFileBytes)
            return;

        var oldest = Path.Combine(directory, $"nexaisland.{RetainedFiles - 1}.log");
        if (File.Exists(oldest)) File.Delete(oldest);
        for (var index = RetainedFiles - 2; index >= 1; index--)
        {
            var source = Path.Combine(directory, $"nexaisland.{index}.log");
            var destination = Path.Combine(directory, $"nexaisland.{index + 1}.log");
            if (File.Exists(source)) File.Move(source, destination, true);
        }

        var firstBackup = Path.Combine(directory, "nexaisland.1.log");
        File.Move(currentPath, firstBackup, true);
    }
}
