using System.Net;
using WebBuilder.Core.Common;
using WebBuilder.Core.Sites.Catalog;
using WebBuilder.Core.Sites.Markup;

namespace WebBuilder.Core.Sites.Export;

/// <summary>Prints a site as Razor components with typed C# content.</summary>
public sealed class BlazorExporter(Site site) : SiteExporter(site)
{
    private string Folder => $"Components/{Plan.SiteName}";
    private string RootNamespace => Naming.Namespace(Plan.Site.Namespace, "MyApp");
    private string SiteNamespace => $"{RootNamespace}.{Plan.SiteName}";

    protected override string PathOf(Owner owner) =>
        $"{Folder}/{(owner.IsSection ? "Sections" : "Shared")}/{owner.Name}.razor";

    protected override CodeFile Page()
    {
        var code = new CodeWriter()
            .Line("@page \"/\"")
            .Line()
            .Line($"<PageTitle>{WebUtility.HtmlEncode(Plan.Site.Name).Replace("@", "@@")}</PageTitle>")
            .Line("<HeadContent>");
        using (code.Indent("</HeadContent>"))
        {
            code.Line($"<link rel=\"stylesheet\" href=\"{WebUtility.HtmlEncode(ThemeOptions.FontsOf(Plan.Site.Theme).StylesheetUrl).Replace("@", "@@")}\" />")
                .Line($"<link rel=\"stylesheet\" href=\"{Plan.SiteSlug}/site-theme.css\" />")
                .Line($"<link rel=\"stylesheet\" href=\"{Plan.SiteSlug}/site.css\" />");
        }

        code.Line().Line("<main class=\"site\">");
        using (code.Indent("</main>"))
        {
            foreach (var instance in Plan.Instances)
            {
                var parts = new List<string> { "<" + Owner.NameOf(instance.Definition), $"Id=\"{instance.Id}\"" };
                if (Tones.ClassOf(instance.Section.Tone) is { Length: > 0 } tone) parts.Add($"Tone=\"{tone}\"");
                parts.Add($"Content=\"SiteContent.{instance.Name}\"");
                parts.AddRange(ExportPlan.StyledKeys(instance).Select(key =>
                    $"{ExportPlan.ClassParameter(key)}=\"{instance.Section.StyleOf(key).Classes}\""));
                code.Line(string.Join(' ', parts) + " />");
            }
        }

        return new($"{Folder}/{Plan.SiteName}Page.razor", code.ToString());
    }

    protected override CodeFile Component(Owner owner, Node template)
    {
        var code = new CodeWriter();
        new RazorPrinter(Plan, code).Print(template, owner);

        code.Line();
        using (code.Block("@code"))
        {
            var parameters = new List<string>();
            if (owner.IsSection)
            {
                parameters.Add(Required("string", "Id"));
                parameters.Add(Optional("Tone"));
                parameters.Add(Required(ContentType(owner.Name[..^"Section".Length]), "Content"));
            }
            else
            {
                parameters.AddRange(owner.Fields.Select(field => field switch
                {
                    { Kind: FieldKind.Flag } => $"[Parameter] public bool {field.Name} {{ get; set; }}",
                    { Optional: true } => Optional(field.Name),
                    _ => Required(TypeOf(field), field.Name),
                }));
            }

            parameters.AddRange(Plan.StyledFields(owner.Name).Select(key => Optional(ExportPlan.ClassParameter(key))));
            foreach (var parameter in parameters) code.Line(parameter);
        }

        return new(PathOf(owner), code.ToString());

        static string Required(string type, string name) =>
            $"[Parameter, EditorRequired] public required {type} {name} {{ get; set; }}";

        static string Optional(string name) => $"[Parameter] public string {name} {{ get; set; }} = \"\";";
    }

    protected override CodeFile Icon()
    {
        var code = new CodeWriter()
            .Line("<svg class=\"@Class\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\">");
        using (code.Indent("</svg>")) code.Line("<path d=\"@Paths.GetValueOrDefault(Name)\" />");

        code.Line();
        using (code.Block("@code"))
        {
            code.Line("[Parameter, EditorRequired] public required string Name { get; set; }").Line()
                .Line("[Parameter] public string Class { get; set; } = \"size-5\";").Line();
            using (code.Block("private static readonly Dictionary<string, string> Paths = new()", "};"))
            {
                foreach (var (name, path) in IconSet.Paths)
                    code.Line($"[{CSharpText.Literal(name)}] = {CSharpText.Literal(path)},");
            }
        }

        return new($"{Folder}/Shared/Icon.razor", code.ToString());
    }

    protected override IEnumerable<CodeFile> SupportFiles()
    {
        yield return Imports();
        yield return Models();
        yield return Content();
        yield return new($"wwwroot/{Plan.SiteSlug}/site-theme.css", ThemeCss.For(Plan.Site.Theme));
        yield return new($"wwwroot/{Plan.SiteSlug}/site.css", SiteAssets.CompiledCss);
    }

    protected override IEnumerable<CodeFile> ProjectFiles()
    {
        var root = RootNamespace;
        yield return new($"{root}.csproj", """
            <Project Sdk="Microsoft.NET.Sdk.Web">

              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <Nullable>enable</Nullable>
                <ImplicitUsings>enable</ImplicitUsings>
              </PropertyGroup>

            </Project>

            """.ReplaceLineEndings("\n"));
        yield return new("Program.cs", $"""
            using {root}.Components;

            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddRazorComponents();

            var app = builder.Build();
            app.UseAntiforgery();
            app.MapStaticAssets();
            app.MapRazorComponents<App>();
            app.Run();

            """.ReplaceLineEndings("\n"));
        yield return new("Components/App.razor", $$"""
            @namespace {{root}}.Components
            @using Microsoft.AspNetCore.Components.Routing
            @using Microsoft.AspNetCore.Components.Web
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="utf-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1" />
                <base href="/" />
                <style>body { margin: 0; }</style>
                <HeadOutlet />
            </head>
            <body>
                <Router AppAssembly="typeof(App).Assembly">
                    <Found Context="route">
                        <RouteView RouteData="route" />
                    </Found>
                </Router>
            </body>
            </html>

            """.ReplaceLineEndings("\n"));
    }

    private CodeFile Imports()
    {
        var code = new CodeWriter()
            .Line($"@namespace {SiteNamespace}")
            .Line("@using Microsoft.AspNetCore.Components.Web")
            .Line($"@using {SiteNamespace}.Content");
        if (Plan.Sections.Count > 0) code.Line($"@using {SiteNamespace}.Sections");
        if (Plan.UsesIcons || Plan.Components.Any()) code.Line($"@using {SiteNamespace}.Shared");
        return new($"{Folder}/_Imports.razor", code.ToString());
    }

    private CodeFile Models()
    {
        var code = new CodeWriter().Line($"namespace {SiteNamespace}.Content;");
        foreach (var section in Plan.Sections)
        {
            WriteRecord(code, ContentType(section.Key), section.Fields, section.Key);
            foreach (var list in section.Fields.Where(field => field.Kind == FieldKind.List))
                WriteRecord(code, ItemType(section.Key, list), list.Items!, section.Key);
        }

        return new($"{Folder}/Content/SiteModels.cs", code.ToString());
    }

    private static void WriteRecord(CodeWriter code, string name, IReadOnlyList<Field> fields, string section)
    {
        code.Line();
        using (code.Block($"public sealed record {name}"))
        {
            foreach (var field in fields)
            {
                code.Line(field switch
                {
                    { Kind: FieldKind.Flag } => $"public bool {field.Name} {{ get; init; }}",
                    { Optional: true } => $"public string {field.Name} {{ get; init; }} = \"\";",
                    _ => $"public required {TypeOf(field, section)} {field.Name} {{ get; init; }}",
                });
            }
        }
    }

    private CodeFile Content()
    {
        var code = new CodeWriter()
            .Line($"namespace {SiteNamespace}.Content;")
            .Line()
            .Line("/// <summary>All text, links and images on the page. Edit here; the components stay untouched.</summary>");
        using (code.Block("public static class SiteContent"))
        {
            var first = true;
            foreach (var instance in Plan.Instances)
            {
                if (!first) code.Line();
                first = false;
                using (code.Block($"public static readonly {ContentType(instance.Definition.Key)} {instance.Name} = new()", "};"))
                    WriteValues(code, instance.Section, instance.Definition.Fields, instance.Section.Content);
            }
        }

        return new($"{Folder}/Content/SiteContent.cs", code.ToString());
    }

    private static void WriteValues(CodeWriter code, Section section, IReadOnlyList<Field> fields, ContentNode node, string? list = null)
    {
        foreach (var field in fields)
        {
            if (field.Kind == FieldKind.List)
            {
                code.Line($"{field.Name} =").Line("[");
                using (code.Indent("],"))
                {
                    foreach (var item in node.List(field.Name))
                    {
                        using (code.Block("new()", "},")) WriteValues(code, section, field.Items!, item, field.Name);
                    }
                }

                continue;
            }

            var value = Clean(section, field, node, list);
            if (field.Optional && (value.Length == 0 || value == "false")) continue;
            code.Line($"{field.Name} = {field.Kind switch
            {
                FieldKind.Flag => value == "true" ? "true" : "false",
                FieldKind.Lines => $"[{string.Join(", ", Fields.SplitLines(value).Select(CSharpText.Literal))}]",
                _ => CSharpText.Literal(value),
            }},");
        }
    }

    private static string TypeOf(Field field, string section = "") => field.Kind switch
    {
        FieldKind.Flag => "bool",
        FieldKind.Lines => "IReadOnlyList<string>",
        FieldKind.List => $"IReadOnlyList<{ItemType(section, field)}>",
        _ => "string",
    };

    private sealed class RazorPrinter(ExportPlan plan, CodeWriter code) : MarkupPrinter(plan, code)
    {
        protected override string HtmlClassName => "class";

        protected override string PropName(string name) => name;

        protected override string Expression(string field, Owner owner) => owner switch
        {
            _ when field == Fields.Self => "line",
            { InList: true } => "item." + field,
            { IsSection: true } => "Content." + field,
            _ => field,
        };

        protected override string Interpolate(string expression) => "@" + expression;

        protected override string EscapeText(string text) => WebUtility.HtmlEncode(text).Replace("@", "@@");

        protected override string ClassAttribute(string name, string classes, IReadOnlyList<string> parameters) =>
            $"{name}=\"{string.Join(' ', parameters.Select(parameter => "@" + parameter).Prepend(classes).Where(part => part.Length > 0))}\"";

        protected override string BoundAttribute(string name, string expression, AttributeKind kind) => $"{name}=\"@{expression}\"";

        protected override void PrintWhen(When choice, Owner owner)
        {
            var expression = Expression(choice.Field, owner);
            var condition = owner.Find(choice.Field).Kind == FieldKind.Flag ? expression : $"!string.IsNullOrEmpty({expression})";
            using (Code.Block($"@if ({condition})")) Print(choice.Then, owner);
            if (choice.Else is not { } otherwise) return;
            using (Code.Block("else")) Print(otherwise, owner);
        }

        protected override void PrintEach(Each each, Owner inner, string list)
        {
            using (Code.Block($"@foreach (var {(inner.InList ? "item" : "line")} in {list})")) Print(each.Body, inner);
        }
    }
}
