using WebBuilder.Core.Common;
using WebBuilder.Core.Sites.Catalog;
using WebBuilder.Core.Sites.Markup;

namespace WebBuilder.Core.Sites.Export;

/// <summary>Prints a site as React server components for the Next.js app router.</summary>
public sealed class NextExporter(Site site) : SiteExporter(site)
{
    private string Folder => $"components/{Plan.SiteSlug}";

    protected override string PathOf(Owner owner) =>
        $"{Folder}/{(owner.IsSection ? "sections" : "shared")}/{FileName(owner.Name)}.tsx";

    protected override CodeFile Page()
    {
        var code = new CodeWriter();
        if (Plan.Instances.Count > 0) code.Line("import * as content from \"./content\";");
        foreach (var name in Plan.Sections.Select(Owner.NameOf)) code.Line(Import(name, "./sections"));

        code.Line();
        using (code.InlineBlock($"export function {Plan.SiteName}Page()"))
        {
            code.Line("return (");
            using (code.Indent(");"))
            {
                code.Line("<main className=\"site\">");
                using (code.Indent("</main>"))
                {
                    code.Line($"<link rel=\"stylesheet\" precedence=\"default\" href=\"{ThemeOptions.FontsOf(Plan.Site.Theme).StylesheetUrl.Replace("&", "&amp;")}\" />");
                    foreach (var instance in Plan.Instances)
                    {
                        var parts = new List<string> { "<" + Owner.NameOf(instance.Definition), $"id=\"{instance.Id}\"" };
                        if (Tones.ClassOf(instance.Section.Tone) is { Length: > 0 } tone) parts.Add($"tone=\"{tone}\"");
                        parts.Add($"content={{content.{Naming.Camel(instance.Name)}}}");
                        parts.AddRange(ExportPlan.StyledKeys(instance).Select(key =>
                            $"{Naming.Camel(ExportPlan.ClassParameter(key))}=\"{instance.Section.StyleOf(key).Classes}\""));
                        code.Line(string.Join(' ', parts) + " />");
                    }
                }
            }
        }

        return new($"{Folder}/{Plan.SiteSlug}-page.tsx", code.ToString());
    }

    protected override CodeFile Component(Owner owner, Node template)
    {
        var body = new CodeWriter();
        using (body.Indent()) using (body.Indent()) new TsxPrinter(Plan, body).PrintRoot(template, owner);

        var code = new CodeWriter();
        var printed = body.ToString();
        var imports = ComponentCatalog.All.Select(component => component.Name).Append("Icon")
            .Where(name => printed.Contains($"<{name} ", StringComparison.Ordinal))
            .Select(name => Import(name, owner.IsSection ? "../shared" : "."))
            .ToList();
        var contentType = owner.IsSection ? ContentType(owner.Name[..^"Section".Length]) : null;
        if (contentType is not null) imports.Add($"import type {{ {contentType} }} from \"../types\";");
        foreach (var import in imports) code.Line(import);
        if (imports.Count > 0) code.Line();

        var styles = Plan.StyledFields(owner.Name).Select(ExportPlan.ClassParameter).Select(Naming.Camel).ToList();
        using (code.InlineBlock($"interface {owner.Name}Props"))
        {
            if (contentType is not null) code.Line("id: string;").Line("tone?: string;").Line($"content: {contentType};");
            else foreach (var field in owner.Fields) code.Line(Member(field));
            foreach (var style in styles) code.Line($"{style}?: string;");
        }

        var props = (contentType is not null ? ["id", "tone = \"\"", "content"] : owner.Fields.Select(field => Naming.Camel(field.Name)))
            .Concat(styles.Select(style => style + " = \"\""));
        code.Line().Line($"export function {owner.Name}({{ {string.Join(", ", props)} }}: {owner.Name}Props) {{");
        using (code.Indent("}"))
        {
            code.Line("return (");
            foreach (var line in printed.TrimEnd('\n').Split('\n')) code.Line(line.Length > 4 ? line[4..] : line);
            code.Line(");");
        }

        return new(PathOf(owner), code.ToString());
    }

    protected override CodeFile Icon()
    {
        var code = new CodeWriter();
        using (code.InlineBlock("const paths: Record<string, string> =", "};"))
        {
            foreach (var (name, path) in IconSet.Paths) code.Line($"{name}: {CSharpText.Literal(path)},");
        }

        code.Line();
        using (code.InlineBlock("interface IconProps")) code.Line("name: string;").Line("className?: string;");
        code.Line();
        using (code.InlineBlock("export function Icon({ name, className = \"size-5\" }: IconProps)"))
        {
            code.Line("return (");
            using (code.Indent(");"))
            {
                code.Line("<svg className={className} viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" strokeWidth={1.75} strokeLinecap=\"round\" strokeLinejoin=\"round\" aria-hidden=\"true\">");
                using (code.Indent("</svg>")) code.Line("<path d={paths[name]} />");
            }
        }

        return new($"{Folder}/shared/icon.tsx", code.ToString());
    }

    protected override IEnumerable<CodeFile> SupportFiles()
    {
        yield return Types();
        yield return Content();
        yield return new($"{Folder}/site-theme.css", ThemeCss.For(Plan.Site.Theme));
        yield return new($"{Folder}/site.css", SiteAssets.SourceCss);
    }

    protected override IEnumerable<CodeFile> ProjectFiles()
    {
        yield return new("app/globals.css", $$"""
            @import "../components/{{Plan.SiteSlug}}/site-theme.css";
            @import "../components/{{Plan.SiteSlug}}/site.css";

            body {
              margin: 0;
            }

            """.ReplaceLineEndings("\n"));
        yield return new("app/layout.tsx", $$"""
            import type { Metadata } from "next";
            import type { ReactNode } from "react";
            import "./globals.css";

            export const metadata: Metadata = { title: {{CSharpText.Literal(Plan.Site.Name)}} };

            export default function RootLayout({ children }: { children: ReactNode }) {
              return (
                <html lang="en">
                  <body>{children}</body>
                </html>
              );
            }

            """.ReplaceLineEndings("\n"));
        yield return new("app/page.tsx", $$"""
            import { {{Plan.SiteName}}Page } from "../components/{{Plan.SiteSlug}}/{{Plan.SiteSlug}}-page";

            export default function Home() {
              return <{{Plan.SiteName}}Page />;
            }

            """.ReplaceLineEndings("\n"));
        yield return new("package.json", $$"""
            {
              "name": "{{Plan.SiteSlug}}",
              "private": true,
              "scripts": {
                "dev": "next dev",
                "build": "next build",
                "start": "next start"
              },
              "dependencies": {
                "next": "^16.5.3",
                "react": "^19.3.1",
                "react-dom": "^19.3.1"
              },
              "devDependencies": {
                "@tailwindcss/postcss": "^4.3.5",
                "@types/node": "^22.0.0",
                "@types/react": "^19.3.4",
                "tailwindcss": "^4.3.5",
                "typescript": "^5.9.0"
              }
            }

            """.ReplaceLineEndings("\n"));
        yield return new("postcss.config.mjs", "export default { plugins: { \"@tailwindcss/postcss\": {} } };\n");
        yield return new("tsconfig.json", """
            {
              "compilerOptions": {
                "target": "ES2022",
                "lib": ["dom", "dom.iterable", "esnext"],
                "strict": true,
                "noEmit": true,
                "skipLibCheck": true,
                "module": "esnext",
                "moduleResolution": "bundler",
                "esModuleInterop": true,
                "resolveJsonModule": true,
                "isolatedModules": true,
                "jsx": "react-jsx",
                "incremental": true,
                "plugins": [{ "name": "next" }]
              },
              "include": ["next-env.d.ts", "**/*.ts", "**/*.tsx", ".next/types/**/*.ts"],
              "exclude": ["node_modules"]
            }

            """.ReplaceLineEndings("\n"));
    }

    private CodeFile Types()
    {
        var code = new CodeWriter();
        var first = true;
        foreach (var section in Plan.Sections)
        {
            Write(ContentType(section.Key), section.Fields, section.Key);
            foreach (var list in section.Fields.Where(field => field.Kind == FieldKind.List))
                Write(ItemType(section.Key, list), list.Items!, section.Key);
        }

        return new($"{Folder}/types.ts", first ? "export {};\n" : code.ToString());

        void Write(string name, IReadOnlyList<Field> fields, string section)
        {
            if (!first) code.Line();
            first = false;
            using (code.InlineBlock($"export interface {name}"))
            {
                foreach (var field in fields) code.Line(Member(field, section));
            }
        }
    }

    private CodeFile Content()
    {
        var code = new CodeWriter();
        if (Plan.Sections.Count == 0) code.Line("export {};");
        else code.Line($"import type {{ {string.Join(", ", Plan.Sections.Select(section => ContentType(section.Key)))} }} from \"./types\";");

        foreach (var instance in Plan.Instances)
        {
            code.Line();
            using (code.InlineBlock($"export const {Naming.Camel(instance.Name)}: {ContentType(instance.Definition.Key)} =", "};"))
                WriteValues(code, instance.Section, instance.Definition.Fields, instance.Section.Content);
        }

        return new($"{Folder}/content.ts", code.ToString());
    }

    private static void WriteValues(CodeWriter code, Section section, IReadOnlyList<Field> fields, ContentNode node, string? list = null)
    {
        foreach (var field in fields)
        {
            var name = Naming.Camel(field.Name);
            if (field.Kind == FieldKind.List)
            {
                code.Line($"{name}: [");
                using (code.Indent("],"))
                {
                    foreach (var item in node.List(field.Name))
                    {
                        code.Line("{");
                        using (code.Indent("},")) WriteValues(code, section, field.Items!, item, field.Name);
                    }
                }

                continue;
            }

            var value = Clean(section, field, node, list);
            if (field.Optional && (value.Length == 0 || value == "false")) continue;
            code.Line($"{name}: {field.Kind switch
            {
                FieldKind.Flag => value == "true" ? "true" : "false",
                FieldKind.Lines => $"[{string.Join(", ", Fields.SplitLines(value).Select(CSharpText.Literal))}]",
                _ => CSharpText.Literal(value),
            }},");
        }
    }

    private static string Member(Field field) => Member(field, "");

    private static string Member(Field field, string section) =>
        $"{Naming.Camel(field.Name)}{(field.Optional ? "?" : "")}: {field.Kind switch
        {
            FieldKind.Flag => "boolean",
            FieldKind.Lines => "string[]",
            FieldKind.List => ItemType(section, field) + "[]",
            _ => "string",
        }};";

    private static string Import(string component, string folder) =>
        $"import {{ {component} }} from \"{folder}/{FileName(component)}\";";

    /// <summary>"FeatureCard" → "feature-card".</summary>
    private static string FileName(string component) => Naming.Slug(Fields.Humanize(component));

    private sealed class TsxPrinter(ExportPlan plan, CodeWriter code) : MarkupPrinter(plan, code)
    {
        private Node? _loopRoot;

        protected override string HtmlClassName => "className";

        /// <summary>JSX needs a single root, so anything that is not an element gets a fragment.</summary>
        public void PrintRoot(Node node, Owner owner)
        {
            if (node is Element) Print(node, owner);
            else
            {
                Code.Line("<>");
                using (Code.Indent("</>")) Print(node, owner);
            }
        }

        protected override string PropName(string name) => name == "Class" ? "className" : Naming.Camel(name);

        protected override string Expression(string field, Owner owner) => owner switch
        {
            _ when field == Fields.Self => "line",
            { InList: true } => "item." + Naming.Camel(field),
            { IsSection: true } => "content." + Naming.Camel(field),
            _ => Naming.Camel(field),
        };

        protected override string Interpolate(string expression) => $"{{{expression}}}";

        protected override string EscapeText(string text) => text
            .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
            .Replace("{", "&#123;").Replace("}", "&#125;").Replace("\"", "&quot;");

        protected override string ClassAttribute(string name, string classes, IReadOnlyList<string> parameters)
        {
            name = PropName(name == "className" ? "Class" : name);
            return parameters.Count == 0
                ? $"{name}=\"{classes}\""
                : $"{name}={{`{string.Join(' ', parameters.Select(parameter => $"${{{Naming.Camel(parameter)}}}").Prepend(classes).Where(part => part.Length > 0))}`}}";
        }

        protected override string BoundAttribute(string name, string expression, AttributeKind kind) =>
            kind == AttributeKind.Flag ? $"{name}={{{expression} || undefined}}" : $"{name}={{{expression}}}";

        protected override IEnumerable<string> ExtraAttributes(Node node, Owner owner) =>
            ReferenceEquals(node, _loopRoot) ? ["key={index}"] : [];

        protected override void PrintWhen(When choice, Owner owner)
        {
            var expression = Expression(choice.Field, owner);
            Code.Line($"{{{expression} {(choice.Else is null ? "&&" : "?")} (");
            using (Code.Indent()) Print(choice.Then, owner);
            if (choice.Else is { } otherwise)
            {
                Code.Line(") : (");
                using (Code.Indent()) Print(otherwise, owner);
            }

            Code.Line(")}");
        }

        protected override void PrintEach(Each each, Owner inner, string list)
        {
            Code.Line($"{{{list}.map(({(inner.InList ? "item" : "line")}, index) => (");
            _loopRoot = each.Body;
            using (Code.Indent("))}")) Print(each.Body, inner);
        }
    }
}
