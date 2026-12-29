using System.Globalization;
using System.Text.RegularExpressions;

namespace WebBuilder.Core.Sites;

/// <summary>Address of one value in a section: "Title" or "Items[2].Title".</summary>
public readonly partial record struct FieldPath(string Field, string? List = null, int Index = 0)
{
    /// <summary>Items of a list share one style, so the exported component stays a single loop.</summary>
    public string StyleKey => KeyOf(List, Field);

    public static string KeyOf(string? list, string field) => list is null ? field : $"{list}.{field}";

    public static bool TryParse(string? text, out FieldPath path)
    {
        path = default;
        if (text is null || Pattern().Match(text) is not { Success: true } match) return false;

        var list = match.Groups["list"];
        path = list.Success
            ? new(match.Groups["field"].Value, list.Value, int.Parse(match.Groups["index"].Value, CultureInfo.InvariantCulture))
            : new(match.Groups["field"].Value);
        return true;
    }

    /// <summary>The node holding this field, or null when the list item no longer exists.</summary>
    public ContentNode? OwnerIn(ContentNode content)
    {
        if (List is null) return content;
        return content.Lists.TryGetValue(List, out var items) && Index < items.Count ? items[Index] : null;
    }

    public override string ToString() =>
        List is null ? Field : string.Create(CultureInfo.InvariantCulture, $"{List}[{Index}].{Field}");

    [GeneratedRegex(@"\A(?:(?<list>[A-Za-z]+)\[(?<index>\d{1,4})\]\.)?(?<field>[A-Za-z]+)\z")]
    private static partial Regex Pattern();
}
