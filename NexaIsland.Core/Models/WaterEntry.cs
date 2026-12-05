namespace NexaIsland.Core.Models;

/// <summary>
/// Persisted local water-intake entry. Property names are stable for settings.json compatibility.
/// </summary>
public sealed class WaterEntry
{
    public DateTime Time { get; set; } = DateTime.Now;
    public int Milliliters { get; set; }
}
