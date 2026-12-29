using System.Globalization;
using System.Text.RegularExpressions;

namespace WebBuilder.Core.Common;

/// <summary>Hex colour helpers: validation, WCAG contrast and readable foregrounds.</summary>
public static partial class ColorMath
{
    private const double ReadableContrast = 4.5;

    public static bool IsHex(string? value) => value is not null && Hex().IsMatch(value);

    public static string HexOr(string? value, string fallback) => IsHex(value) ? value!.ToLowerInvariant() : fallback;

    public static double Contrast(string a, string b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>Near-black or white, whichever reads better on <paramref name="background"/>.</summary>
    public static string ForegroundOn(string background) =>
        Contrast(background, "#ffffff") >= Contrast(background, "#111111") ? "#ffffff" : "#111111";

    /// <summary>Nudges a colour towards black or white until it is readable as text on the background.</summary>
    public static string ReadableOn(string color, string background)
    {
        var target = ForegroundOn(background);
        for (var step = 0; step < 20 && Contrast(color, background) < ReadableContrast; step++)
            color = Mix(color, target, 0.1);
        return color;
    }

    public static string Mix(string from, string to, double amount)
    {
        var (a, b) = (Channels(from), Channels(to));
        var mixed = a.Zip(b, (x, y) => (int)Math.Round(x + (y - x) * amount));
        return "#" + string.Concat(mixed.Select(c => c.ToString("x2", CultureInfo.InvariantCulture)));
    }

    private static double Luminance(string hex)
    {
        var linear = Channels(hex)
            .Select(c => c / 255d)
            .Select(c => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4))
            .ToArray();
        return 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2];
    }

    private static int[] Channels(string hex) =>
        [.. new[] { 1, 3, 5 }.Select(i => int.Parse(hex.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture))];

    [GeneratedRegex(@"\A#[0-9a-fA-F]{6}\z")]
    private static partial Regex Hex();
}
