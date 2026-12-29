using WebBuilder.Core.Common;

namespace WebBuilder.Core.Sites;

public enum Corners { Sharp, Soft, Round }

public enum ColorMode { Light, Dark }

public sealed class Theme
{
    public string Accent { get; set; } = "#0f766e";
    public string Palette { get; set; } = "Paper";
    public string Fonts { get; set; } = "Modern";
    public Corners Corners { get; set; } = Corners.Soft;
    public ColorMode Mode { get; set; } = ColorMode.Light;

    public Theme Copy() => (Theme)MemberwiseClone();
}

/// <summary>Neutral colours for one mode.</summary>
public sealed record Neutrals(string Page, string Surface, string Ink, string Muted, string Line);

public sealed record Palette(string Name, Neutrals Light, Neutrals Dark)
{
    public Neutrals For(ColorMode mode) => mode == ColorMode.Dark ? Dark : Light;
}

public sealed record FontPair(string Name, string Heading, string Body, string Fallback, int HeadingWeight = 600)
{
    public string HeadingStack => $"\"{Heading}\", {Fallback}";
    public string BodyStack => $"\"{Body}\", ui-sans-serif, system-ui, sans-serif";

    public string StylesheetUrl
    {
        get
        {
            var families = new[] { Heading, Body }.Distinct()
                .Select(family => $"family={family.Replace(' ', '+')}:wght@400;500;600;700");
            return $"https://fonts.googleapis.com/css2?{string.Join('&', families)}&display=swap";
        }
    }
}

/// <summary>A named combination of every theme choice.</summary>
public sealed record Look(string Name, Theme Theme);

/// <summary>The allow-list of theme choices, used by the editor and the exporters.</summary>
public static class ThemeOptions
{
    private const string Sans = "ui-sans-serif, system-ui, sans-serif";
    private const string Serif = "ui-serif, Georgia, serif";

    public static readonly IReadOnlyList<string> Accents =
        ["#0f766e", "#2563eb", "#7c3aed", "#db2777", "#e4572e", "#d99a00", "#4d7c0f", "#18181b"];

    public static readonly IReadOnlyList<Palette> Palettes =
    [
        new("Paper", new("#fbfaf7", "#f1efe8", "#1c1a16", "#686358", "#dfdbd0"), new("#141310", "#1f1d19", "#f4f1ea", "#a8a297", "#35322b")),
        new("Snow", new("#ffffff", "#f4f4f5", "#111113", "#5f5f69", "#e2e2e6"), new("#0b0b0d", "#17171a", "#f5f5f7", "#a0a0ab", "#2b2b31")),
        new("Mist", new("#f7f9fb", "#e9eef3", "#101a24", "#546472", "#d5dee6"), new("#0c1218", "#162029", "#eef4f8", "#93a5b3", "#273542")),
        new("Clay", new("#fbf5f1", "#f3e6de", "#2a1812", "#7a5b50", "#e6d2c7"), new("#19100d", "#271a15", "#f8ede7", "#bb9f94", "#402c25")),
        new("Moss", new("#f6f8f2", "#e8eddf", "#18200f", "#5a6650", "#d5dcc9"), new("#0f140b", "#1a2214", "#f0f5e9", "#9fac93", "#2e3925")),
    ];

    public static readonly IReadOnlyList<FontPair> Fonts =
    [
        new("Modern", "Inter Tight", "Inter", Sans),
        new("Editorial", "Newsreader", "Inter", Serif, 500),
        new("Classic", "EB Garamond", "EB Garamond", Serif, 500),
        new("Studio", "Bricolage Grotesque", "DM Sans", Sans, 700),
        new("Tech", "Space Grotesk", "IBM Plex Sans", Sans),
        new("Friendly", "Nunito", "Nunito", Sans, 700),
        new("Elegant", "Cormorant Garamond", "Work Sans", Serif),
        new("Bold", "Archivo", "Archivo", Sans, 700),
        new("Swiss", "Schibsted Grotesk", "Schibsted Grotesk", Sans),
        new("Poster", "Oswald", "Karla", Sans, 700),
    ];

    public static readonly IReadOnlyList<Look> Looks =
    [
        new("Fresh", new() { Accent = "#0f766e", Palette = "Snow", Fonts = "Modern", Corners = Corners.Round }),
        new("Journal", new() { Accent = "#e4572e", Palette = "Paper", Fonts = "Editorial", Corners = Corners.Sharp }),
        new("Signal", new() { Accent = "#2563eb", Palette = "Mist", Fonts = "Tech", Corners = Corners.Soft }),
        new("Night", new() { Accent = "#d99a00", Palette = "Snow", Fonts = "Studio", Corners = Corners.Soft, Mode = ColorMode.Dark }),
        new("Orchard", new() { Accent = "#4d7c0f", Palette = "Moss", Fonts = "Friendly", Corners = Corners.Round }),
        new("Terracotta", new() { Accent = "#db2777", Palette = "Clay", Fonts = "Elegant", Corners = Corners.Soft }),
    ];

    public static Palette PaletteOf(Theme theme) => ByName(Palettes, theme.Palette, palette => palette.Name);

    public static FontPair FontsOf(Theme theme) => ByName(Fonts, theme.Fonts, font => font.Name);

    private static T ByName<T>(IReadOnlyList<T> options, string name, Func<T, string> nameOf) =>
        options.FirstOrDefault(option => nameOf(option) == name) ?? options[0];
}
