using WebBuilder.Core.Common;
using WebBuilder.Core.Sites.Catalog;
using WebBuilder.Core.Sites.Markup;

namespace WebBuilder.Core.Sites;

/// <summary>
/// The only functions that change a site. Each checks its input against the section catalog, so a
/// site can never hold unknown fields, unsafe links or invalid colours.
/// </summary>
public static class SiteEditor
{
    private const int MaxTextLength = 5000;

    public static Section AddSection(this Site site, string key, Guid? after = null)
    {
        var definition = SectionCatalog.Find(key) ?? throw new ArgumentException($"Unknown section '{key}'.", nameof(key));
        var section = definition.Create();
        var index = after is { } id ? site.Sections.FindIndex(item => item.Id == id) : -1;
        site.Sections.Insert(index < 0 ? site.Sections.Count : index + 1, section);
        return section;
    }

    public static void RemoveSection(this Site site, Guid id) => site.Sections.RemoveAll(section => section.Id == id);

    public static void MoveSection(this Site site, Guid id, int offset) =>
        site.Sections.MoveBy(site.Sections.FindIndex(section => section.Id == id), offset);

    public static Section? DuplicateSection(this Site site, Guid id)
    {
        var index = site.Sections.FindIndex(section => section.Id == id);
        if (index < 0) return null;

        var source = site.Sections[index];
        var copy = new Section
        {
            Type = source.Type,
            Tone = source.Tone,
            Hidden = source.Hidden,
            Content = Copy(source.Content),
            Styles = new(source.Styles),
        };
        site.Sections.Insert(index + 1, copy);
        return copy;
    }

    public static void SetValue(this Site site, Guid id, FieldPath path, string value)
    {
        if (site.Find(id) is not { } section || FieldOf(section, path.StyleKey) is not { } field) return;
        if (path.OwnerIn(section.Content) is { } owner) owner[path.Field] = CleanValue(field, value);
    }

    /// <summary>Changes how a text element looks. Only optional fields can be hidden.</summary>
    public static void SetStyle(this Site site, Guid id, string styleKey, Func<TextStyle, TextStyle> change)
    {
        if (site.Find(id) is not { } section || FieldOf(section, styleKey) is not { } field) return;

        var style = change(section.StyleOf(styleKey));
        if (!field.Optional) style = style with { Hidden = false };
        if (style == TextStyle.None) section.Styles.Remove(styleKey);
        else section.Styles[styleKey] = style;
    }

    public static void AddItem(this Site site, Guid id, string list)
    {
        if (site.Find(id) is not { } section || FieldOf(section, list) is not { Kind: FieldKind.List }) return;

        var items = section.Content.List(list);
        var starter = SectionCatalog.Find(section.Type)!.Starter().List(list);
        items.Add(Copy(items.LastOrDefault() ?? starter[0]));
    }

    public static void RemoveItem(this Site site, Guid id, string list, int index)
    {
        if (site.ItemsOf(id, list) is { } items && index >= 0 && index < items.Count) items.RemoveAt(index);
    }

    public static void MoveItem(this Site site, Guid id, string list, int index, int offset) =>
        site.ItemsOf(id, list)?.MoveBy(index, offset);

    public static void SetAccent(this Site site, string color)
    {
        if (ColorMath.IsHex(color)) site.Theme.Accent = color.ToLowerInvariant();
    }

    private static List<ContentNode>? ItemsOf(this Site site, Guid id, string list) =>
        site.Find(id)?.Content.Lists.GetValueOrDefault(list);

    private static Field? FieldOf(Section section, string styleKey) =>
        SectionCatalog.Find(section.Type)?.Field(styleKey);

    private static string CleanValue(Field field, string value)
    {
        value = value.ReplaceLineEndings("\n");
        if (value.Length > MaxTextLength) value = value[..MaxTextLength];
        return field.Kind switch
        {
            FieldKind.Url => SafeUrl.Link(value),
            FieldKind.Image => SafeUrl.Image(value),
            FieldKind.Icon => IconSet.Paths.ContainsKey(value) ? value : IconSet.Paths.Keys.First(),
            FieldKind.Flag => Fields.IsOn(value) ? "true" : "false",
            FieldKind.Lines => value,
            _ => value.Replace('\n', ' ').Trim(),
        };
    }

    private static ContentNode Copy(ContentNode node) => new()
    {
        Values = new(node.Values),
        Lists = node.Lists.ToDictionary(pair => pair.Key, pair => pair.Value.ConvertAll(Copy)),
    };
}
