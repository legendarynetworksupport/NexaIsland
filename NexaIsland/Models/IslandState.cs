using NexaIsland.Core.Focus;
using NexaIsland.Core.Tasks;
namespace NexaIsland.Models;

public sealed class IslandState
{
    public int SchemaVersion { get; set; }
    public bool StartWithWindows { get; set; }
    public bool HideInFullscreen { get; set; } = true;
    public string LastPage { get; set; } = "Music";
    public string GlassStyle { get; set; } = "Acrylic";
    public string PreferredMonitorDeviceName { get; set; } = "";
    public FocusSessionState FocusSession { get; set; } = new();
    public bool WaterRemindersEnabled { get; set; }
    public int WaterGoalMl { get; set; } = 2000;
    public int WaterBottleMl { get; set; } = 250;
    public DateTime WaterReminderStart { get; set; } = DateTime.Today.AddHours(8);
    public DateTime WaterReminderEnd { get; set; } = DateTime.Today.AddHours(22);
    public DateTime? LastWaterReminder { get; set; }
    public int FocusMinutes { get; set; } = 25;
    public int BreakMinutes { get; set; } = 5;
    public List<WaterEntry> WaterEntries { get; set; } = [];
    public List<IslandTask> Tasks { get; set; } = [];
    public List<string> ShelfFiles { get; set; } = [];
}

public sealed class WaterEntry
{
    public DateTime Time { get; set; } = DateTime.Now;
    public int Milliliters { get; set; }
}

public sealed class IslandTask
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public DateTime? DueAt { get; set; }
    public bool IsDone { get; set; }
    public bool ReminderShown { get; set; }
    public TaskRecurrence Recurrence { get; set; }
    public int RecurrenceDayOfMonth { get; set; }
}

