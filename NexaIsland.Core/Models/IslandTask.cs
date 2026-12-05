using NexaIsland.Core.Tasks;

namespace NexaIsland.Core.Models;

/// <summary>
/// Persisted task data. Property names are kept stable for settings.json compatibility.
/// </summary>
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
