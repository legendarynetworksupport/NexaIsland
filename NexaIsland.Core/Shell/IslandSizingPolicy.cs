namespace NexaIsland.Core.Shell;

/// <summary>The user-facing density preference for the Dynamic Island.</summary>
public enum IslandUiSize
{
    Small,
    Medium,
    Large
}

/// <summary>A window size in device-independent pixels (DIPs).</summary>
public readonly record struct IslandWindowSize(double Width, double Height);

/// <summary>
/// Compact and expanded window dimensions. Width/height values are layout DIPs before
/// applying <see cref="UiScale"/> to the visual root.
/// </summary>
public readonly record struct IslandWindowSizes(
    IslandWindowSize Compact,
    IslandWindowSize Expanded,
    double UiScale);

/// <summary>
/// Calculates responsive island dimensions from the target monitor's work area.
/// The visual size is kept within 90% of that work area, including user scale.
/// </summary>
public static class IslandSizingPolicy
{
    private const double WorkAreaLimit = 0.90;

    public static IslandWindowSizes Calculate(
        double workAreaWidthDips,
        double workAreaHeightDips,
        IslandUiSize uiSize = IslandUiSize.Medium)
    {
        if (!double.IsFinite(workAreaWidthDips) || workAreaWidthDips <= 0)
            throw new ArgumentOutOfRangeException(nameof(workAreaWidthDips));
        if (!double.IsFinite(workAreaHeightDips) || workAreaHeightDips <= 0)
            throw new ArgumentOutOfRangeException(nameof(workAreaHeightDips));

        var scale = uiSize switch
        {
            IslandUiSize.Small => 0.90,
            IslandUiSize.Large => 1.10,
            _ => 1.0
        };

        var maxWidth = workAreaWidthDips * WorkAreaLimit / scale;
        var maxHeight = workAreaHeightDips * WorkAreaLimit / scale;

        var compactWidth = ClampToAvailable(workAreaWidthDips * 0.28, 360, 520, maxWidth);
        var expandedWidth = ClampToAvailable(workAreaWidthDips * 0.43, 680, 860, maxWidth);
        var compactHeight = Math.Min(66, maxHeight);
        var expandedHeight = ClampToAvailable(workAreaHeightDips * 0.68, 420, 560, maxHeight);

        return new IslandWindowSizes(
            new IslandWindowSize(compactWidth, compactHeight),
            new IslandWindowSize(expandedWidth, expandedHeight),
            scale);
    }

    private static double ClampToAvailable(double value, double minimum, double preferredMaximum, double availableMaximum)
    {
        var maximum = Math.Max(1, Math.Min(preferredMaximum, availableMaximum));
        var minimumBound = Math.Min(minimum, maximum);
        return Math.Clamp(value, minimumBound, maximum);
    }
}
