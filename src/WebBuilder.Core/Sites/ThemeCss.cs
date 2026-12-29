using WebBuilder.Core.Common;

namespace WebBuilder.Core.Sites;

/// <summary>Writes a theme as CSS variables. The canvas and every export use this same output.</summary>
public static class ThemeCss
{
    public static string For(Theme theme)
    {
        var neutrals = ThemeOptions.PaletteOf(theme).For(theme.Mode);
        var fonts = ThemeOptions.FontsOf(theme);
        var accent = ColorMath.HexOr(theme.Accent, ThemeOptions.Accents[0]);

        var css = new CodeWriter();
        using (css.InlineBlock(".site"))
        {
            Variable("page", neutrals.Page);
            Variable("surface", neutrals.Surface);
            Variable("ink", neutrals.Ink);
            Variable("muted", neutrals.Muted);
            Variable("line", neutrals.Line);
            Variable("accent", accent);
            Variable("accent-ink", ColorMath.ReadableOn(accent, neutrals.Surface));
            Variable("on-accent", ColorMath.ForegroundOn(accent));
            Variable("radius", theme.Corners switch { Corners.Sharp => "0px", Corners.Round => "1.5rem", _ => "0.75rem" });
            Variable("radius-button", theme.Corners switch { Corners.Sharp => "0px", Corners.Round => "999px", _ => "0.5rem" });
            Variable("font-heading", fonts.HeadingStack);
            Variable("font-body", fonts.BodyStack);
            Variable("heading-weight", fonts.HeadingWeight.ToString(System.Globalization.CultureInfo.InvariantCulture));
            css.Line($"color-scheme: {(theme.Mode == ColorMode.Dark ? "dark" : "light")};");
        }

        return css.ToString();

        void Variable(string name, string value) => css.Line($"--theme-{name}: {value};");
    }
}
