using NexaIsland.Core.Focus;
using NexaIsland.Core.Models;
namespace NexaIsland.Models;

public sealed class IslandState
{
    public int SchemaVersion { get; set; }
    public bool StartWithWindows { get; set; }
    public bool HideInFullscreen { get; set; } = false;
    public string LastPage { get; set; } = "Music";
    public string GlassStyle { get; set; } = "Acrylic";
    public string UiSize { get; set; } = "Medium";
    public string ThemeName { get; set; } = "Midnight";
    public string AccentColorOverride { get; set; } = "";
    public int SurfaceOpacityPercent { get; set; } = 88;
    public bool ReduceMotion { get; set; }
    public bool PinOpen { get; set; }
    public string PreferredMonitorDeviceName { get; set; } = "";
    public FocusSessionState FocusSession { get; set; } = new();
    public List<FocusSessionRecord> FocusHistory { get; set; } = [];
    public bool WaterRemindersEnabled { get; set; }
    public int WaterGoalMl { get; set; } = 2000;
    public int WaterBottleMl { get; set; } = 250;
    public DateTime WaterReminderStart { get; set; } = DateTime.Today.AddHours(8);
    public DateTime WaterReminderEnd { get; set; } = DateTime.Today.AddHours(22);
    public DateTime? LastWaterReminder { get; set; }
    public int WaterReminderIntervalMinutes { get; set; } = 60;
    public int FocusMinutes { get; set; } = 25;
    public int BreakMinutes { get; set; } = 5;
    public List<WaterEntry> WaterEntries { get; set; } = [];
    public List<IslandTask> Tasks { get; set; } = [];
    public List<string> ShelfFiles { get; set; } = [];
}

