using System.Reflection;

namespace WebBuilder.Core.Sites;

/// <summary>The stylesheets embedded in this assembly.</summary>
public static class SiteAssets
{
    /// <summary>Tailwind input, for projects that run Tailwind themselves.</summary>
    public static string SourceCss { get; } = Read("site.css");

    /// <summary>Plain CSS, for projects that do not.</summary>
    public static string CompiledCss { get; } = Read("site.compiled.css");

    private static string Read(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Missing embedded asset '{name}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }
}
