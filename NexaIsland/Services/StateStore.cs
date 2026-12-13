using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using NexaIsland.Core.Focus;
using NexaIsland.Core.Tasks;
using NexaIsland.Core.Water;
using NexaIsland.Models;

namespace NexaIsland.Services;

public sealed class StateStore
{
    private const int CurrentSchemaVersion = 2;
    private const int MaximumSettingsFileBytes = 2 * 1024 * 1024;
    private const int MaximumWaterEntries = 10_000;
    private readonly string _directory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NexaIsland");
    private readonly string _file;
    private readonly string _backupFile;
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        MaxDepth = 24
    };

    public StateStore()
    {
        // Keep field initialization side-effect free. A redirected or read-only profile
        // must not prevent WPF from constructing the recovery window.
        _file = Path.Combine(_directory, "settings.json");
        _backupFile = _file + ".bak";
    }

    public void ResetLocalState()
    {
        Directory.CreateDirectory(_directory);
        var suffix = ".reset-" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + "-" + Guid.NewGuid().ToString("N");
        PreserveForReset(_file, _file + suffix);
        PreserveForReset(_backupFile, _backupFile + suffix);
        TryDelete(_file + ".tmp");
        CrashLogger.Write("Storage", null, "Settings and backup were archived by an explicit reset request.");
    }

    private static void PreserveForReset(string source, string destination)
    {
        if (File.Exists(source))
            File.Move(source, destination, overwrite: false);
    }

    public IslandState Load()
    {
        var loadedFromBackup = false;
        var state = TryLoad(_file, out var primaryError);
        if (state is null && File.Exists(_backupFile))
        {
            state = TryLoad(_backupFile, out var backupError);
            loadedFromBackup = state is not null;
            if (state is null && backupError is not null)
                CrashLogger.Write("Storage", backupError, "Backup settings could not be read.");
        }

        if (primaryError is not null)
        {
            PreserveCorruptFile();
            CrashLogger.Write("Storage", primaryError, loadedFromBackup
                ? "Restored settings from the .bak copy."
                : "Could not read settings; using defaults.");
        }

        if (state is null) state = new IslandState();
        if (loadedFromBackup)
        {
            try { File.Copy(_backupFile, _file, overwrite: true); }
            catch (Exception ex) { CrashLogger.Write("Storage", ex, "Could not restore the backup to settings.json."); }
        }
        // Schema 2 changes the first-run fullscreen behavior. Schema 1 wrote
        // HideInFullscreen=true even when the user had never enabled the option,
        // which could hide the island immediately on some Windows notification states.
        if (state.SchemaVersion < 2)
            state.HideInFullscreen = false;

        Normalize(state);
        if (state.SchemaVersion < CurrentSchemaVersion)
        {
            // Version 0.1.0 did not include a schema marker. Its fields remain compatible.
            state.SchemaVersion = CurrentSchemaVersion;
            try { Save(state); }
            catch (Exception ex) { CrashLogger.Write("Storage", ex, "Could not write migrated settings; continuing in memory."); }
        }

        return state;
    }

    public void Save(IslandState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Directory.CreateDirectory(_directory);
        Normalize(state);
        state.SchemaVersion = CurrentSchemaVersion;

        var temporaryFile = _file + ".tmp";
        try
        {
            var json = JsonSerializer.Serialize(state, _options);
            if (System.Text.Encoding.UTF8.GetByteCount(json) > MaximumSettingsFileBytes)
                throw new InvalidDataException("The settings would exceed the 2 MiB storage safety limit. Remove old history or unused File Shelf pins before saving.");

            using (var stream = new FileStream(temporaryFile, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(json);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(_file))
            {
                // The .bak is replaced only after the new JSON has been fully written.
                File.Replace(temporaryFile, _file, _backupFile, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(temporaryFile, _file);
            }
        }
        catch
        {
            TryDelete(temporaryFile);
            throw;
        }
    }

    private IslandState? TryLoad(string path, out Exception? error)
    {
        error = null;
        if (!File.Exists(path)) return null;

        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length > MaximumSettingsFileBytes)
                throw new InvalidDataException("The settings file exceeded the 2 MiB safety limit.");

            return JsonSerializer.Deserialize<IslandState>(stream, _options);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or InvalidDataException or ArgumentException or InvalidOperationException or OverflowException)
        {
            error = ex;
            return null;
        }
    }

    private static void Normalize(IslandState state)
    {
        state.WaterEntries ??= [];
        state.Tasks ??= [];
        state.ShelfFiles ??= [];
        state.PreferredMonitorDeviceName = string.IsNullOrWhiteSpace(state.PreferredMonitorDeviceName)
            ? ""
            : state.PreferredMonitorDeviceName.Trim()[..Math.Min(state.PreferredMonitorDeviceName.Trim().Length, 256)];
        state.LastPage = state.LastPage is "Music" or "Lyrics" or "Focus" or "Water" or "Tasks" or "Shelf" or "System" or "Settings"
            ? state.LastPage
            : "Music";
        state.GlassStyle = state.GlassStyle is "Acrylic" or "Mica" or "None" ? state.GlassStyle : "Acrylic";
        state.FocusSession ??= new FocusSessionState();
        state.FocusHistory = FocusStatisticsService.Normalize(
            (state.FocusHistory ?? []).Where(record => record is not null).ToList(),
            DateTimeOffset.UtcNow);
        state.FocusSession.CompletedFocusSessions = Math.Max(0, state.FocusSession.CompletedFocusSessions);
        state.FocusSession.PausedRemainingTicks = Math.Clamp(
            state.FocusSession.PausedRemainingTicks, 0, TimeSpan.FromHours(3).Ticks);
        state.WaterGoalMl = Math.Clamp(state.WaterGoalMl, 250, 10000);
        state.WaterBottleMl = Math.Clamp(state.WaterBottleMl, 50, 2000);
        state.WaterReminderIntervalMinutes = WaterReminderPolicy.NormalizeIntervalMinutes(state.WaterReminderIntervalMinutes);
        state.FocusMinutes = Math.Clamp(state.FocusMinutes, 1, 180);
        state.BreakMinutes = Math.Clamp(state.BreakMinutes, 1, 180);
        state.ShelfFiles = state.ShelfFiles.Where(path => !string.IsNullOrWhiteSpace(path) && path.Length <= 32767)
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(50).ToList();
        state.WaterEntries = WaterIntakeService.Normalize(
                state.WaterEntries.Where(entry => entry is not null).ToList())
            .TakeLast(MaximumWaterEntries)
            .ToList();
        state.Tasks = TaskCollectionService.Normalize(
            state.Tasks.Where(task => task is not null).ToList());
    }

    private void PreserveCorruptFile()
    {
        try
        {
            if (File.Exists(_file))
            {
                var corruptPath = _file + ".corrupt-" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + "-" + Guid.NewGuid().ToString("N");
                // Rename instead of copying: a corrupt/oversized local file must not cause
                // the recovery path to duplicate gigabytes of untrusted input.
                File.Move(_file, corruptPath, overwrite: false);
            }
        }
        catch (Exception ex)
        {
            CrashLogger.Write("Storage", ex, "Could not preserve the corrupt settings file.");
        }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (Exception ex) { CrashLogger.Write("Storage", ex, "Could not delete a temporary settings file."); }
    }
}
