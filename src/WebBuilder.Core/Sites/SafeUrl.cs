namespace WebBuilder.Core.Sites;

/// <summary>The safety gate for links and images: anything that could run code becomes harmless.</summary>
public static class SafeUrl
{
    private static readonly string[] LinkSchemes = ["http", "https", "mailto", "tel"];
    private static readonly string[] ImageSchemes = ["http", "https"];

    public static string Link(string value) => Clean(value, LinkSchemes, "#");

    public static string Image(string value) => Clean(value, ImageSchemes, "");

    private static string Clean(string value, string[] schemes, string fallback)
    {
        value = value.Trim();
        if (value.Length == 0 || value.Any(char.IsControl) || value.Contains('\\')) return fallback;
        if (value[0] is '#' || (value[0] == '/' && !value.StartsWith("//", StringComparison.Ordinal))) return value;

        return Uri.TryCreate(value, UriKind.Absolute, out var uri) && schemes.Contains(uri.Scheme) ? value : fallback;
    }
}
