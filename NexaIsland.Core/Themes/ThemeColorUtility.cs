using System.Globalization;

namespace NexaIsland.Core.Themes;

public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";
}

public static class ThemeColorUtility
{
    public static bool TryParseHex(string? value, out RgbColor color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var text = value.Trim();
        if (text.StartsWith('#')) text = text[1..];

        if (text.Length != 6 ||
            !byte.TryParse(text.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var red) ||
            !byte.TryParse(text.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var green) ||
            !byte.TryParse(text.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var blue))
            return false;

        color = new RgbColor(red, green, blue);
        return true;
    }

    public static double RelativeLuminance(RgbColor color)
    {
        var red = Linearize(color.R);
        var green = Linearize(color.G);
        var blue = Linearize(color.B);
        return (0.2126 * red) + (0.7152 * green) + (0.0722 * blue);
    }

    public static double ContrastRatio(RgbColor first, RgbColor second)
    {
        var firstLuminance = RelativeLuminance(first);
        var secondLuminance = RelativeLuminance(second);
        return (Math.Max(firstLuminance, secondLuminance) + 0.05) /
               (Math.Min(firstLuminance, secondLuminance) + 0.05);
    }

    public static RgbColor GetContrastingText(RgbColor background)
    {
        var black = new RgbColor(16, 18, 24);
        var white = new RgbColor(255, 255, 255);
        return ContrastRatio(background, black) >= ContrastRatio(background, white) ? black : white;
    }

    private static double Linearize(byte component)
    {
        var value = component / 255d;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
