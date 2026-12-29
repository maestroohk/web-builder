using WebBuilder.Core.Common;
using WebBuilder.Core.Sites.Catalog;
using WebBuilder.Core.Sites.Markup;

namespace WebBuilder.Core.Sites.Export;

/// <summary>A visible section together with the unique name and anchor id it gets on the page.</summary>
public sealed record SectionInstance(Section Section, SectionDefinition Definition, string Name, string Id)
{
    public static IReadOnlyList<SectionInstance> Of(Site site, bool includeHidden = false)
    {
        var names = new HashSet<string>();
        var instances = new List<SectionInstance>();
        foreach (var section in site.Sections)
        {
            if (section.Hidden && !includeHidden) continue;
            if (SectionCatalog.Find(section.Type) is not { } definition) continue;

            var name = Naming.Unique(definition.Key, names);
            instances.Add(new(section, definition, name, name.ToLowerInvariant()));
        }

        return instances;
    }
}

/// <summary>Everything both exporters need to know about a site before printing it.</summary>
public sealed class ExportPlan
{
    private readonly HashSet<(string Owner, string Field)> _styled = [];
    private readonly HashSet<string> _components = [];

    public ExportPlan(Site site)
    {
        Site = site;
        Instances = SectionInstance.Of(site);
        Sections = [.. Instances.Select(instance => instance.Definition).DistinctBy(definition => definition.Key)];

        foreach (var instance in Instances)
        {
            foreach (var key in StyledKeys(instance)) _styled.Add((Owner.NameOf(instance.Definition), key));
        }

        foreach (var section in Sections) Visit(section.Template, Owner.Of(section));
    }

    public Site Site { get; }
    public IReadOnlyList<SectionInstance> Instances { get; }

    /// <summary>Distinct section types: each becomes one component, however often it is used.</summary>
    public IReadOnlyList<SectionDefinition> Sections { get; }

    public IEnumerable<ComponentDefinition> Components =>
        ComponentCatalog.All.Where(component => _components.Contains(component.Name));

    public bool UsesIcons { get; private set; }

    /// <summary>"NorthwindSite": the folder, namespace segment and page prefix.</summary>
    public string SiteName
    {
        get
        {
            var name = Naming.Pascal(Site.Name, "My");
            if (!char.IsLetter(name[0])) name = "Site" + name.TrimStart('_');
            return name.EndsWith("Site", StringComparison.Ordinal) ? name : name + "Site";
        }
    }

    public string SiteSlug => Naming.Slug(Site.Name, "my").Replace("-site", "") + "-site";

    /// <summary>Style keys on this section that need extra classes.</summary>
    public static IEnumerable<string> StyledKeys(SectionInstance instance) => instance.Section.Styles
        .Where(style => style.Value.Classes.Length > 0 && instance.Definition.Field(style.Key) is { IsText: true })
        .Select(style => style.Key)
        .Order(StringComparer.Ordinal);

    /// <summary>True when an owner needs a parameter that carries extra classes for this field.</summary>
    public bool IsStyled(string owner, string styleKey) => _styled.Contains((owner, styleKey));

    public IEnumerable<string> StyledFields(string owner) =>
        _styled.Where(entry => entry.Owner == owner).Select(entry => entry.Field).Order(StringComparer.Ordinal);

    public static string ClassParameter(string styleKey) => styleKey.Replace(".", "") + "Class";

    /// <summary>Collects used components, and passes style parameters down to the components that need them.</summary>
    private void Visit(Node node, Owner owner)
    {
        switch (node)
        {
            case Element element:
                foreach (var child in element.Children) Visit(child, owner);
                break;
            case Each each:
                Visit(each.Body, owner.Enter(each.List));
                break;
            case When choice:
                Visit(choice.Then, owner);
                if (choice.Else is { } otherwise) Visit(otherwise, owner);
                break;
            case Glyph:
                UsesIcons = true;
                break;
            case Use use:
                _components.Add(use.Component);
                foreach (var argument in use.Arguments.Where(argument => argument.Value.IsField))
                {
                    if (IsStyled(owner.Name, owner.StyleKey(argument.Value.Text))) _styled.Add((use.Component, argument.Prop));
                }

                var component = ComponentCatalog.Get(use.Component);
                Visit(component.Template, Owner.Of(component));
                break;
        }
    }
}

/// <summary>The component being printed, and the loop it is currently inside.</summary>
public sealed record Owner(string Name, IReadOnlyList<Field> Fields, bool IsSection, Field? Loop = null)
{
    public static string NameOf(SectionDefinition section) => section.Key + "Section";

    public static Owner Of(SectionDefinition section) => new(NameOf(section), section.Fields, IsSection: true);

    public static Owner Of(ComponentDefinition component) => new(component.Name, component.Props, IsSection: false);

    public bool InList => Loop?.Kind == FieldKind.List;

    public Owner Enter(string list) => this with { Loop = Find(list) };

    public Field Find(string name) =>
        (InList ? Loop!.Items! : Fields).First(field => field.Name == name);

    public string StyleKey(string field) => FieldPath.KeyOf(InList ? Loop!.Name : null, field);
}
