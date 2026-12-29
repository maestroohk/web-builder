using System.Text.RegularExpressions;
using WebBuilder.Core.Common;
using WebBuilder.Core.Sites;
using WebBuilder.Core.Sites.Catalog;
using WebBuilder.Core.Sites.Export;

namespace WebBuilder.Tests.Sites;

public class ExportTests
{
    /// <summary>Uses every section, a repeated section, every style and awkward text.</summary>
    internal static Site KitchenSink()
    {
        var site = new Site { Name = "Kitchen \"Sink\" @home <b>", Namespace = "Acme.Shop" };
        foreach (var definition in SectionCatalog.All) site.AddSection(definition.Key);
        var second = site.DuplicateSection(site.Sections.First(section => section.Type == "Features").Id)!;
        second.Tone = Tone.Inverted;
        site.SetValue(second.Id, new("Title"), "Quotes \" braces {x} @(1+1) </h2> \\ ${y} `z`");
        site.SetStyle(second.Id, "Title", _ => new(Bold: true, Italic: true, Align: TextAlign.Center, Accent: true));
        site.SetStyle(second.Id, "Items.Title", _ => new(Italic: true));
        site.SetStyle(second.Id, "Lead", _ => new(Hidden: true));
        return site;
    }

    private static string FileEnding(IEnumerable<CodeFile> files, string end) => files.Single(file => file.Path.EndsWith(end)).Content;

    [Fact]
    public void Blazor_sections_loop_over_typed_content()
    {
        var files = SiteExporter.Export(KitchenSink(), ExportTarget.Blazor);
        var section = FileEnding(files, "Sections/FeaturesSection.razor");
        Assert.Contains("@foreach (var item in Content.Items)", section);
        Assert.Contains("<FeatureCard Icon=\"@item.Icon\" Title=\"@item.Title\" TitleClass=\"@ItemsTitleClass\"", section);
        Assert.Contains("TitleClass=\"font-bold! italic! text-center! text-accent-ink!\"", FileEnding(files, "Page.razor"));
        Assert.Single(files, file => file.Path.EndsWith("FeaturesSection.razor"));
    }

    [Fact]
    public void Next_sections_loop_over_typed_content()
    {
        var files = SiteExporter.Export(KitchenSink(), ExportTarget.NextJs);
        var section = FileEnding(files, "sections/features-section.tsx");
        Assert.Contains("{content.items.map((item, index) => (", section);
        Assert.Contains("<FeatureCard key={index} icon={item.icon}", section);
        Assert.Contains("import { FeatureCard } from \"../shared/feature-card\";", section);
    }

    [Fact]
    public void Next_components_import_everything_they_use()
    {
        foreach (var file in SiteExporter.Export(KitchenSink(), ExportTarget.NextJs).Where(file => file.Path.EndsWith(".tsx")))
        {
            foreach (Match tag in Regex.Matches(file.Content, @"<([A-Z]\w+)\s"))
                Assert.Contains($"import {{ {tag.Groups[1].Value} }}", file.Content);
        }
    }

    [Fact]
    public void Unstyled_sites_have_no_style_parameters()
    {
        var site = new Site();
        site.AddSection("Features");
        Assert.DoesNotContain(SiteExporter.Export(site, ExportTarget.Blazor), file => file.Content.Contains("TitleClass"));
    }

    [Fact]
    public void Only_used_components_are_exported()
    {
        var site = new Site();
        site.AddSection("Stats");
        Assert.DoesNotContain(SiteExporter.Export(site, ExportTarget.Blazor), file => file.Path.Contains("/Shared/"));
    }

    [Fact]
    [Trait("Category", "Slow")]
    public async Task Exported_blazor_project_builds()
    {
        var folder = TestFiles.Write("blazor-site", SiteExporter.Export(KitchenSink(), ExportTarget.Blazor, fullProject: true));
        await TestFiles.DotnetBuild(folder);
    }

    /// <summary>Writes the sample that tools/verify-next.ps1 builds with npm.</summary>
    [Fact]
    public void Exported_next_project_is_written() =>
        TestFiles.Write("next-site", SiteExporter.Export(KitchenSink(), ExportTarget.NextJs, fullProject: true));
}
