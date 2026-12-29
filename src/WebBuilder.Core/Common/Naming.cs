using System.Text;
using System.Text.RegularExpressions;

namespace WebBuilder.Core.Common;

/// <summary>Turns free text into safe identifiers, file names and slugs.</summary>
public static partial class Naming
{
    public static string Pascal(string text, string fallback = "Item")
    {
        var result = new StringBuilder();
        foreach (var word in Words().Matches(text).Select(m => m.Value))
            result.Append(char.ToUpperInvariant(word[0])).Append(word.AsSpan(1));

        if (result.Length == 0) return fallback;
        return char.IsDigit(result[0]) ? "_" + result : result.ToString();
    }

    public static string Camel(string text)
    {
        var pascal = Pascal(text);
        return char.ToLowerInvariant(pascal[0]) + pascal[1..];
    }

    public static string Slug(string text, string fallback = "untitled")
    {
        var slug = NonSlug().Replace(text.ToLowerInvariant(), "-").Trim('-');
        return slug.Length == 0 ? fallback : slug;
    }

    /// <summary>"Items" → "Item", "Categories" → "Category". Falls back to appending "Item".</summary>
    public static string Singular(string plural) => plural switch
    {
        _ when plural.EndsWith("ies", StringComparison.OrdinalIgnoreCase) && plural.Length > 4 => plural[..^3] + "y",
        _ when plural.EndsWith("sses", StringComparison.OrdinalIgnoreCase) => plural[..^2],
        _ when plural.EndsWith("ss", StringComparison.OrdinalIgnoreCase) => plural + "Item",
        _ when plural.EndsWith('s') && plural.Length > 2 => plural[..^1],
        _ => plural + "Item",
    };

    /// <summary>A dotted C# namespace with every segment made valid.</summary>
    public static string Namespace(string text, string fallback)
    {
        var parts = text.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => CSharpText.Identifier(Pascal(part, "")))
            .Where(part => part.Length > 0);
        var result = string.Join('.', parts);
        return result.Length == 0 ? fallback : result;
    }

    /// <summary>Returns <paramref name="name"/>, or the first free "name2", "name3"… and reserves it.</summary>
    public static string Unique(string name, ISet<string> taken)
    {
        var candidate = name;
        for (var i = 2; !taken.Add(candidate); i++) candidate = name + i;
        return candidate;
    }

    [GeneratedRegex("[A-Za-z0-9]+")]
    private static partial Regex Words();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlug();
}
