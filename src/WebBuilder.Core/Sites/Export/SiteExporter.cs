using WebBuilder.Core.Common;
using WebBuilder.Core.Sites.Markup;

namespace WebBuilder.Core.Sites.Export;

public enum ExportTarget { Blazor, NextJs }

/// <summary>Turns a site into source files. The steps are shared; subclasses print one framework.</summary>
public abstract class SiteExporter
{
    protected SiteExporter(Site site) => Plan = new ExportPlan(site);

    protected ExportPlan Plan { get; }

    /// <param name="fullProject">Adds the files that make the export run on its own.</param>
    public static IReadOnlyList<CodeFile> Export(Site site, ExportTarget target, bool fullProject = false)
    {
        SiteExporter exporter = target == ExportTarget.Blazor ? new BlazorExporter(site) : new NextExporter(site);
        return
        [
            exporter.Page(),
            .. exporter.Plan.Sections.Select(section => exporter.Component(Owner.Of(section), section.Template)),
            .. exporter.Plan.Components.Select(component => exporter.Component(Owner.Of(component), component.Template)),
            .. exporter.Plan.UsesIcons ? [exporter.Icon()] : Array.Empty<CodeFile>(),
            .. exporter.SupportFiles(),
            .. fullProject ? exporter.ProjectFiles() : [],
        ];
    }

    /// <summary>The path of one section's component, so the editor can show it for the selection.</summary>
    public static string SectionPath(Site site, ExportTarget target, string sectionType)
    {
        SiteExporter exporter = target == ExportTarget.Blazor ? new BlazorExporter(site) : new NextExporter(site);
        return exporter.PathOf(new Owner(sectionType + "Section", [], IsSection: true));
    }

    protected abstract string PathOf(Owner owner);
    protected abstract CodeFile Page();
    protected abstract CodeFile Component(Owner owner, Node template);
    protected abstract CodeFile Icon();
    protected abstract IEnumerable<CodeFile> SupportFiles();
    protected abstract IEnumerable<CodeFile> ProjectFiles();

    protected static string ContentType(string section) => section + "Content";

    protected static string ItemType(string section, Field list) => section + Naming.Singular(list.Name);

    /// <summary>The value to export: hidden fields are blank and links are made safe.</summary>
    protected static string Clean(Section section, Field field, ContentNode node, string? list = null)
    {
        if (section.IsFieldHidden(FieldPath.KeyOf(list, field.Name))) return "";
        var value = node[field.Name];
        return field.Kind switch
        {
            FieldKind.Url => SafeUrl.Link(value),
            FieldKind.Image => SafeUrl.Image(value),
            _ => value,
        };
    }
}
