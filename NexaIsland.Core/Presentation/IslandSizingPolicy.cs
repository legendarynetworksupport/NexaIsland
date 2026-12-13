namespace NexaIsland.Core.Presentation;

/// <summary>
/// Device-independent window sizing based on the target monitor's usable work area.
/// The policy intentionally favors the 90% safety bound on short or unusually small displays.
/// </summary>
public static class IslandSizingPolicy
{
    public static double GetUiScale(string? preset) => preset switch
    {
        "Small" => 0.90,
        "Large" => 1.10,
        _ => 1.00
    };

    public static IslandSizePair Calculate(double workAreaWidthDip, double workAreaHeightDip)
    {
        if (!double.IsFinite(workAreaWidthDip) || workAreaWidthDip <= 0)
            throw new ArgumentOutOfRangeException(nameof(workAreaWidthDip));
        if (!double.IsFinite(workAreaHeightDip) || workAreaHeightDip <= 0)
            throw new ArgumentOutOfRangeException(nameof(workAreaHeightDip));

        var maximumWidth = workAreaWidthDip * 0.90;
        var maximumHeight = workAreaHeightDip * 0.90;

        var compact = new IslandWindowSize(
            Math.Min(maximumWidth, Math.Clamp(workAreaWidthDip * 0.28, 360, 520)),
            Math.Min(maximumHeight, 66));

        var expanded = new IslandWindowSize(
            Math.Min(maximumWidth, Math.Clamp(workAreaWidthDip * 0.43, 680, 860)),
            Math.Min(maximumHeight, Math.Clamp(workAreaHeightDip * 0.62, 420, 560)));

        return new IslandSizePair(compact, expanded);
    }
}

public readonly record struct IslandWindowSize(double Width, double Height);

public readonly record struct IslandSizePair(IslandWindowSize Compact, IslandWindowSize Expanded);
