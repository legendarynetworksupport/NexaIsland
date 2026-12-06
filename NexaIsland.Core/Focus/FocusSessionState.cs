namespace NexaIsland.Core.Focus;

/// <summary>
/// Serializable Focus timer state. Deadlines are stored in UTC so session recovery
/// is unaffected by daylight-saving or local time-zone changes.
/// </summary>
public sealed class FocusSessionState
{
    public DateTimeOffset? EndsAtUtc { get; set; }
    public long PausedRemainingTicks { get; set; }
    public bool IsBreak { get; set; }
    public int CompletedFocusSessions { get; set; }
    public long PlannedDurationTicks { get; set; }
}
