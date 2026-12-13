namespace NexaIsland.Core.Theming;

public readonly record struct RgbColor(byte Red, byte Green, byte Blue)
{
    public string ToHex() => $"#{Red:X2}{Green:X2}{Blue:X2}";
}

public static class ThemeColorUtility
{
    public static bool TryParseHex(string? value, out RgbColor color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var hex = value.Trim();
        if (hex.StartsWith('#'))
            hex = hex[1..];

        if (hex.Length != 6 ||
            !byte.TryParse(hex.AsSpan(0, 2), System.Globalization.NumberStyles.HexNumber, null, out var red) ||
            !byte.TryParse(hex.AsSpan(2, 2), System.Globalization.NumberStyles.HexNumber, null, out var green) ||
            !byte.TryParse(hex.AsSpan(4, 2), System.Globalization.NumberStyles.HexNumber, null, out var blue))
            return false;

        color = new RgbColor(red, green, blue);
        return true;
    }

    public static double GetContrastRatio(RgbColor foreground, RgbColor background)
    {
        var first = RelativeLuminance(foreground);
        var second = RelativeLuminance(background);
        var lighter = Math.Max(first, second);
        var darker = Math.Min(first, second);
        return (lighter + 0.05d) / (darker + 0.05d);
    }

    public static RgbColor GetBestContrastingText(RgbColor background)
    {
        var white = new RgbColor(255, 255, 255);
        var black = new RgbColor(8, 8, 10);
        return GetContrastRatio(white, background) >= GetContrastRatio(black, background)
            ? white
            : black;
    }

    public static RgbColor Lighten(RgbColor color, byte amount = 28) =>
        new(
            (byte)Math.Min(255, color.Red + amount),
            (byte)Math.Min(255, color.Green + amount),
            (byte)Math.Min(255, color.Blue + amount));

    private static double RelativeLuminance(RgbColor color)
    {
        static double Linearize(byte component)
        {
            var value = component / 255d;
            return value <= 0.04045d
                ? value / 12.92d
                : Math.Pow((value + 0.055d) / 1.055d, 2.4d);
        }

        return 0.2126d * Linearize(color.Red)
             + 0.7152d * Linearize(color.Green)
             + 0.0722d * Linearize(color.Blue);
    }
}

public static class ThemeCatalog
{
    private static readonly string[] Names =
    [
        "Midnight", "Aurora", "Sunset", "Mono", "Light", "WindowsAccent"
    ];

    private static readonly (string Name, string Foreground, string Background)[] ContrastSamples =
    [
        ("Midnight", "#F7F7FF", "#090B14"),
        ("Aurora", "#F1FFFD", "#081C22"),
        ("Sunset", "#FFF4EF", "#21120F"),
        ("Mono", "#F7F7F8", "#060608"),
        ("Light", "#151D2E", "#F5F7FC"),
        ("WindowsAccent", "#F7F7FF", "#090B14")
    ];

    public static IReadOnlyList<string> KnownThemes => Names;

    public static bool IsKnown(string? themeName) =>
        themeName is not null && Names.Contains(themeName, StringComparer.Ordinal);

    public static string Normalize(string? themeName) =>
        IsKnown(themeName) ? themeName! : "Midnight";

    public static IEnumerable<(string Name, double ContrastRatio)> GetContrastSamples() =>
        ContrastSamples.Select(sample =>
        {
            ThemeColorUtility.TryParseHex(sample.Foreground, out var foreground);
            ThemeColorUtility.TryParseHex(sample.Background, out var background);
            return (sample.Name, ThemeColorUtility.GetContrastRatio(foreground, background));
        });
}
