using WebBuilder.Core.Workspaces;

namespace WebBuilder.Core.Sites;

/// <summary>A one-page site: a theme plus an ordered list of sections. It holds data only, never markup.</summary>
public sealed class Site : IWorkspaceDocument
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "Untitled site";
    public DateTimeOffset UpdatedAt { get; set; }
    public Theme Theme { get; set; } = new();
    public List<Section> Sections { get; set; } = [];

    /// <summary>Root namespace for the exported C#.</summary>
    public string Namespace { get; set; } = "MyApp";

    public Section? Find(Guid sectionId) => Sections.Find(section => section.Id == sectionId);
}

public sealed class Section
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Key of the <see cref="Catalog.SectionDefinition"/> that draws this section.</summary>
    public string Type { get; set; } = "";

    public Tone Tone { get; set; }
    public bool Hidden { get; set; }
    public ContentNode Content { get; set; } = new();

    /// <summary>Style overrides by <see cref="FieldPath.StyleKey"/>.</summary>
    public Dictionary<string, TextStyle> Styles { get; set; } = [];

    public TextStyle StyleOf(string styleKey) => Styles.GetValueOrDefault(styleKey, TextStyle.None);

    public bool IsFieldHidden(string styleKey) => StyleOf(styleKey).Hidden;
}

/// <summary>Values and lists of a section, or of one item inside a section's list.</summary>
public sealed class ContentNode
{
    public Dictionary<string, string> Values { get; set; } = [];
    public Dictionary<string, List<ContentNode>> Lists { get; set; } = [];

    public string this[string field]
    {
        get => Values.GetValueOrDefault(field, "");
        set => Values[field] = value;
    }

    public List<ContentNode> List(string name)
    {
        if (!Lists.TryGetValue(name, out var items)) Lists[name] = items = [];
        return items;
    }
}

/// <summary>Colour treatment of a whole section, relative to the theme.</summary>
public enum Tone { Default, Muted, Accent, Inverted }

public enum TextAlign { Left, Center, Right }

/// <summary>Per-element overrides. Null means "whatever the design says".</summary>
public sealed record TextStyle(
    bool? Bold = null, bool? Italic = null, TextAlign? Align = null, bool Accent = false, bool Hidden = false)
{
    public static readonly TextStyle None = new();

    /// <summary>Tailwind classes, marked important so they win over the section's own classes.</summary>
    public string Classes => string.Join(' ', new[]
    {
        Bold switch { true => "font-bold!", false => "font-normal!", null => null },
        Italic switch { true => "italic!", false => "not-italic!", null => null },
        Align switch
        {
            TextAlign.Left => "text-left!",
            TextAlign.Center => "text-center!",
            TextAlign.Right => "text-right!",
            _ => null,
        },
        Accent ? "text-accent-ink!" : null,
    }.OfType<string>());
}
