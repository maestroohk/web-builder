namespace WebBuilder.Core.Sites.Catalog;

/// <summary>Compact builders for starter content.</summary>
internal static class Content
{
    public static ContentNode Of(params (string Field, string Value)[] values) =>
        new() { Values = values.ToDictionary(pair => pair.Field, pair => pair.Value) };

    public static ContentNode With(this ContentNode node, string list, params ContentNode[] items)
    {
        node.Lists[list] = [.. items];
        return node;
    }

    /// <summary>Builds one list item per row, with values in the order of <paramref name="fields"/>.</summary>
    public static ContentNode[] Rows(string fields, params string[][] rows)
    {
        var names = fields.Split(' ');
        return [.. rows.Select(row => new ContentNode { Values = names.Zip(row).ToDictionary(pair => pair.First, pair => pair.Second) })];
    }
}
