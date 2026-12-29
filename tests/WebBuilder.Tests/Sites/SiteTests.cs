using System.Text.RegularExpressions;
using WebBuilder.Core.Common;
using WebBuilder.Core.Sites;
using WebBuilder.Core.Sites.Catalog;
using WebBuilder.Core.Sites.Export;
using WebBuilder.Core.Sites.Markup;

namespace WebBuilder.Tests.Sites;

public class SiteTests
{
    public static TheoryData<string> SectionKeys => [.. SectionCatalog.All.Select(section => section.Key)];

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData(" JaVaScRiPt:alert(1)")]
    [InlineData("java\tscript:alert(1)")]
    [InlineData("data:text/html,<script>")]
    [InlineData("vbscript:x")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil.example")]
    public void Unsafe_links_become_harmless(string link)
    {
        var site = new Site();
        var hero = site.AddSection("Hero");
        site.SetValue(hero.Id, new("CtaHref"), link);
        Assert.Equal("#", hero.Content["CtaHref"]);
    }

    [Fact]
    public void Unsafe_values_in_a_hand_edited_file_never_reach_the_canvas_or_the_export()
    {
        var site = new Site();
        site.AddSection("Hero").Content["CtaHref"] = "javascript:alert(1)";
        var instance = SectionInstance.Of(site)[0];

        var links = Flatten(Resolver.Resolve(instance.Section, instance.Id)).SelectMany(element => element.Attributes);
        Assert.DoesNotContain(links, attribute => attribute.Value.Contains("javascript"));
        foreach (var target in Enum.GetValues<ExportTarget>())
            Assert.DoesNotContain(SiteExporter.Export(site, target), file => file.Content.Contains("javascript:alert"));
    }

    [Fact]
    public void Unknown_fields_are_ignored()
    {
        var site = new Site();
        var hero = site.AddSection("Hero");
        site.SetValue(hero.Id, new("OnClick"), "x");
        site.SetValue(hero.Id, new("Title", "Nope", 3), "x");
        Assert.DoesNotContain("OnClick", hero.Content.Values.Keys);
        Assert.False(FieldPath.TryParse("Items[1].Title; x", out _));
    }

    [Theory, MemberData(nameof(SectionKeys))]
    public void Every_field_is_shown_and_optional_fields_can_be_hidden(string key)
    {
        var definition = SectionCatalog.Find(key)!;
        var fields = definition.Fields
            .SelectMany(field => field.Kind == FieldKind.List ? field.Items!.Select(item => (field.Name, Item: item)) : [(null!, field)]);

        foreach (var (list, field) in fields.Where(pair => pair.Item.IsText))
        {
            var site = new Site();
            var section = site.AddSection(key);
            var path = list is null ? new FieldPath(field.Name) : new FieldPath(field.Name, list);
            site.SetValue(section.Id, path, "Probe text");

            Assert.Contains(Elements(section), element => element.EditPath == path);
            if (!field.Optional) continue;

            site.SetStyle(section.Id, path.StyleKey, style => style with { Hidden = true });
            Assert.DoesNotContain(Elements(section), element => element.EditPath?.StyleKey == path.StyleKey);
        }
    }

    [Fact]
    public void Required_fields_cannot_be_hidden()
    {
        var site = new Site();
        var hero = site.AddSection("Hero");
        site.SetStyle(hero.Id, "Title", style => style with { Hidden = true });
        Assert.Empty(hero.Styles);
    }

    [Fact]
    public void Duplicated_sections_do_not_share_content()
    {
        var site = new Site();
        var original = site.AddSection("Features");
        var copy = site.DuplicateSection(original.Id)!;
        site.SetValue(copy.Id, new("Title", "Items", 0), "Changed");
        Assert.NotEqual("Changed", original.Content.List("Items")[0]["Title"]);
        Assert.Equal(["Features", "Features2"], SectionInstance.Of(site).Select(instance => instance.Name));
    }

    [Fact]
    public void Accent_text_is_readable_in_every_theme()
    {
        foreach (var palette in ThemeOptions.Palettes)
        foreach (var mode in Enum.GetValues<ColorMode>())
        foreach (var accent in ThemeOptions.Accents.Append("#ffff00"))
        {
            var neutrals = palette.For(mode);
            var text = ColorMath.ReadableOn(accent, neutrals.Surface);
            Assert.True(ColorMath.Contrast(text, neutrals.Surface) >= 4.5, $"{accent} on {palette.Name} {mode}");
            Assert.True(ColorMath.Contrast(neutrals.Muted, neutrals.Surface) >= 4.5, $"muted on {palette.Name} {mode}");
        }
    }

    [Fact]
    public void Compiled_css_contains_every_class_in_the_catalog()
    {
        var css = SiteExporter.Export(new Site(), ExportTarget.Blazor).Single(file => file.Path.EndsWith("/site.css")).Content;
        var site = new Site();
        foreach (var definition in SectionCatalog.All) site.AddSection(definition.Key);

        var styles = new[]
        {
            new TextStyle(true, true, TextAlign.Left, true), new TextStyle(false, false, TextAlign.Center), new TextStyle(Align: TextAlign.Right),
        };
        var classes = site.Sections.SelectMany(Elements).Select(element => element.Class)
            .Concat(styles.Select(style => style.Classes))
            .SelectMany(names => names.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Distinct()
            .Where(name => name != "group");

        var missing = classes.Where(name => !css.Contains("." + Regex.Replace(name, "[^A-Za-z0-9_-]", @"\$0")));
        Assert.Empty(missing);
    }

    private static IEnumerable<ResolvedElement> Elements(Section section) => Flatten(Resolver.Resolve(section, "x"));

    private static IEnumerable<ResolvedElement> Flatten(IEnumerable<ResolvedNode> nodes) =>
        nodes.OfType<ResolvedElement>().SelectMany(element => Flatten(element.Children).Prepend(element));
}
