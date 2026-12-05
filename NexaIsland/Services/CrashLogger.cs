using System.IO;
using System.Text;

namespace NexaIsland.Services;

internal static class CrashLogger
{
    private const long MaxFileBytes = 1_048_576;
    private const int RetainedFiles = 3;
    private static readonly object Sync = new();
    private static readonly string LogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NexaIsland", "logs");

    public static string CurrentLogPath => Path.Combine(LogDirectory, "nexaisland.log");

    public static void Write(string category, Exception? exception, string? message = null)
    {
        lock (Sync)
        {
            try
            {
                Directory.CreateDirectory(LogDirectory);
                RotateIfNeeded();
                var entry = new StringBuilder()
                    .Append(DateTimeOffset.Now.ToString("O"))
                    .Append(" [").Append(category).Append("] ")
                    .AppendLine(message ?? exception?.Message ?? "(no details)");
                if (exception is not null)
                    entry.AppendLine(exception.ToString());
                entry.AppendLine();
                File.AppendAllText(CurrentLogPath, entry.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Logging must never prevent shutdown or replace the original failure.
            }
        }
    }

    private static void RotateIfNeeded()
    {
        var current = new FileInfo(CurrentLogPath);
        if (!current.Exists || current.Length < MaxFileBytes)
            return;

        var oldest = Path.Combine(LogDirectory, $"nexaisland.{RetainedFiles - 1}.log");
        if (File.Exists(oldest)) File.Delete(oldest);
        for (var index = RetainedFiles - 2; index >= 1; index--)
        {
            var source = Path.Combine(LogDirectory, $"nexaisland.{index}.log");
            var destination = Path.Combine(LogDirectory, $"nexaisland.{index + 1}.log");
            if (File.Exists(source)) File.Move(source, destination, true);
        }

        var firstBackup = Path.Combine(LogDirectory, "nexaisland.1.log");
        File.Move(CurrentLogPath, firstBackup, true);
    }
}
