namespace WebBuilder.Core.Sites.Markup;

public enum FieldKind { Text, LongText, Url, Image, Icon, Flag, Lines, List }

/// <summary>Describes one piece of content: how it is edited and how it is typed in exported code.</summary>
public sealed record Field(string Name, FieldKind Kind = FieldKind.Text, bool Optional = false, IReadOnlyList<Field>? Items = null)
{
    public string Label { get; init; } = Fields.Humanize(Name);

    public bool IsText => Kind is FieldKind.Text or FieldKind.LongText;
}

public static class Fields
{
    public const string Self = ".";

    public static Field Text(string name) => new(name);
    public static Field OptionalText(string name) => new(name, Optional: true);
    public static Field LongText(string name) => new(name, FieldKind.LongText);
    public static Field OptionalLongText(string name) => new(name, FieldKind.LongText, Optional: true);
    public static Field Url(string name) => new(name, FieldKind.Url);
    public static Field Image(string name) => new(name, FieldKind.Image, Optional: true);
    public static Field Icon(string name) => new(name, FieldKind.Icon);
    public static Field Flag(string name) => new(name, FieldKind.Flag, Optional: true);
    public static Field Lines(string name) => new(name, FieldKind.Lines);
    public static Field List(string name, params Field[] items) => new(name, FieldKind.List, Items: items);

    public static bool IsOn(string value) => value == "true";

    public static string[] SplitLines(string value) =>
        value.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>"CtaLabel" → "Cta label".</summary>
    public static string Humanize(string name) =>
        string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? " " + char.ToLowerInvariant(c) : c.ToString()));
}
