using System.Globalization;
using WebBuilder.Core.Common;
using WebBuilder.Pdf.Model;

namespace WebBuilder.Pdf.Generation;

/// <summary>Writes the files that every document in a project can share.</summary>
internal static class SharedCode
{
    public static string Theme(PageSetup page, string ns)
    {
        var accent = ColorMath.HexOr(page.Accent, "#0f766e");
        var code = new CodeWriter()
            .Line("using QuestPDF.Fluent;")
            .Line("using QuestPDF.Infrastructure;")
            .Line()
            .Line($"namespace {ns};")
            .Line()
            .Line("/// <summary>Colours and text defaults shared by every document.</summary>");
        using (code.Block("public static class DocumentTheme"))
        {
            Color("Accent", accent);
            Color("Ink", "#1c1f1e");
            Color("Muted", "#5d6663");
            Color("Line", "#d5dbd8");
            Color("Surface", ColorMath.Mix(accent, "#ffffff", 0.93));
            code.Line().Line($"public static TextStyle Body => TextStyle.Default.FontFamily({CSharpText.Literal(page.Font)})"
                + $".FontSize({Math.Clamp(page.FontSize, 4, 40).ToString(CultureInfo.InvariantCulture)}).FontColor(Ink);");
        }

        return code.ToString();

        void Color(string name, string hex) => code.Line($"public static readonly Color {name} = Color.FromHex(\"{hex}\");");
    }

    public static string Elements(IReadOnlySet<SharedElement> used, string ns)
    {
        var code = new CodeWriter()
            .Line("using QuestPDF.Fluent;")
            .Line("using QuestPDF.Infrastructure;")
            .Line()
            .Line($"namespace {ns};")
            .Line()
            .Line("/// <summary>Reusable pieces, so documents stay short and look alike.</summary>");
        using (code.Block("public static class DocumentElements"))
        {
            var first = true;
            if (used.Contains(SharedElement.HeaderCell))
            {
                Method("public static IContainer HeaderCell(this IContainer container) =>");
                using (code.Indent())
                {
                    code.Line("container.DefaultTextStyle(style => style.Bold().FontColor(DocumentTheme.Accent))");
                    using (code.Indent()) code.Line(".BorderBottom(1).BorderColor(DocumentTheme.Accent).PaddingVertical(6).PaddingRight(6);");
                }
            }

            if (used.Contains(SharedElement.BodyCell))
            {
                Method("public static IContainer BodyCell(this IContainer container) =>");
                using (code.Indent()) code.Line("container.BorderBottom(1).BorderColor(DocumentTheme.Line).PaddingVertical(6).PaddingRight(6);");
            }

            if (used.Contains(SharedElement.LabelledValue))
            {
                Method("public static void LabelledValue(this IContainer container, string label, string value, bool strong = false) =>");
                using (code.Indent())
                {
                    code.Line("container.DefaultTextStyle(style => strong ? style.Bold() : style).Row(row =>").Line("{");
                    using (code.Indent("});"))
                    {
                        code.Line("row.Spacing(12);");
                        code.Line("row.RelativeItem().Text(label).FontColor(strong ? DocumentTheme.Ink : DocumentTheme.Muted);");
                        code.Line("row.AutoItem().Text(value);");
                    }
                }
            }

            void Method(string signature)
            {
                if (!first) code.Line();
                first = false;
                code.Line(signature);
            }
        }

        return code.ToString();
    }

    /// <summary>A console app that fills the document with the sample and writes a PDF.</summary>
    public static IEnumerable<CodeFile> Project(PdfTemplate template, string className, string modelType, string ns, string? modelNamespace)
    {
        var fileName = Naming.Slug(template.Name) + ".pdf";
        yield return new($"{className}.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">

              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
                <RootNamespace>{ns}</RootNamespace>
                <Nullable>enable</Nullable>
                <ImplicitUsings>enable</ImplicitUsings>
              </PropertyGroup>

              <ItemGroup>
                <PackageReference Include="QuestPDF" Version="{QuestPdfGenerator.QuestPdfVersion}" />
                <None Update="sample.json" CopyToOutputDirectory="PreserveNewest" />
              </ItemGroup>

            </Project>

            """.ReplaceLineEndings("\n"));

        var usings = new[] { "System.Text.Json", "System.Text.Json.Serialization", "QuestPDF.Fluent", "QuestPDF.Infrastructure", ns, modelNamespace }
            .OfType<string>().Distinct().Order(StringComparer.Ordinal);
        yield return new("Program.cs", $$"""
            {{string.Join('\n', usings.Select(name => $"using {name};"))}}

            // Free for organisations under $1M in yearly revenue. See https://www.questpdf.com/license/
            QuestPDF.Settings.License = LicenseType.Community;

            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
            var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "sample.json"));
            var model = JsonSerializer.Deserialize<{{modelType}}>(json, options)!;

            new {{className}}(model).GeneratePdf("{{fileName}}");
            Console.WriteLine("Wrote {{fileName}}");

            """.ReplaceLineEndings("\n"));
        yield return new("sample.json", template.Data.SampleJson.ReplaceLineEndings("\n"));
    }
}
