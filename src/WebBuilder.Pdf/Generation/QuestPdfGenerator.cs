using System.Globalization;
using WebBuilder.Core.Common;
using WebBuilder.Pdf.Data;
using WebBuilder.Pdf.Model;

namespace WebBuilder.Pdf.Generation;

/// <param name="BlockId">The block to look at, or null when the problem is in the data source.</param>
public sealed record GenerationIssue(string? BlockId, string Message);

public sealed record GeneratedDocument(IReadOnlyList<CodeFile> Files, IReadOnlyList<GenerationIssue> Issues, string ClassName, string ModelType, string Namespace);

public enum GenerationMode
{
    /// <summary>Files to copy into an existing project.</summary>
    Files,

    /// <summary>The same files plus a console project that runs.</summary>
    Project,

    /// <summary>Compiled in memory for the designer. Always includes the model and records where blocks land.</summary>
    Preview,
}

/// <summary>Writes a template as QuestPDF code. The designer's preview runs this same code.</summary>
public static class QuestPdfGenerator
{
    public const string QuestPdfVersion = "2026.9.2";

    public static GeneratedDocument Generate(PdfTemplate template, GenerationMode mode = GenerationMode.Files)
    {
        var issues = new List<GenerationIssue>();
        if (!DataSourceReader.TryRead(template.Data, out var shape, out var error)) issues.Add(new(null, error!));

        var ns = Naming.Namespace(template.Namespace, "MyApp.Documents");
        var types = new HashSet<string>(ModelWriter.TypeNames(shape)) { "DocumentTheme", "DocumentElements" };
        var className = Naming.Unique(Naming.Pascal(template.Name, "My") + "Document", types);

        var includeModel = mode == GenerationMode.Preview || !template.Data.UsesOwnClasses;
        var modelNamespace = includeModel ? ns : CSharpShapeReader.NamespaceOf(template.Data.CSharp!);

        var writer = new DocumentWriter(template, shape, className, tracePositions: mode == GenerationMode.Preview, issues);
        var document = writer.Write(ns, modelNamespace == ns ? null : modelNamespace);

        var files = new List<CodeFile> { new($"Documents/{className}.cs", document) };
        if (includeModel) files.Add(new($"Documents/Models/{shape.TypeName}.cs", ModelWriter.Write(shape, ns)));
        files.Add(new("Documents/Shared/DocumentTheme.cs", SharedCode.Theme(template.Page, ns)));
        if (writer.UsedElements.Count > 0) files.Add(new("Documents/Shared/DocumentElements.cs", SharedCode.Elements(writer.UsedElements, ns)));
        if (mode == GenerationMode.Project)
        {
            if (!includeModel) files.Add(new($"Documents/Models/{shape.TypeName}.cs", template.Data.CSharp!));
            files.AddRange(SharedCode.Project(template, className, shape.TypeName, ns, modelNamespace));
        }

        return new(files, issues, className, shape.TypeName, ns);
    }
}

/// <summary>Helpers the document may call. Only the ones it uses are exported.</summary>
internal enum SharedElement { HeaderCell, BodyCell, LabelledValue }

/// <summary>Writes the IDocument class, giving each large block its own method.</summary>
internal sealed class DocumentWriter(PdfTemplate template, DataShape shape, string className, bool tracePositions, List<GenerationIssue> issues)
{
    private readonly CodeWriter _code = new();
    private readonly HashSet<string> _methods = [className, "Compose", "ComposeHeader", "ComposeContent", "ComposeFooter"];
    private readonly Queue<(string Method, Block Block)> _pending = new();
    private readonly Scope _root = new("model", shape);
    private readonly HashSet<string> _usings = ["QuestPDF.Fluent", "QuestPDF.Helpers", "QuestPDF.Infrastructure"];

    /// <summary>Names already taken where code is being written, since C# lambdas cannot reuse an outer name.</summary>
    private readonly HashSet<string> _names = ["model", "container", "document", "page"];

    public HashSet<SharedElement> UsedElements { get; } = [];

    public string Write(string ns, string? modelNamespace)
    {
        using (_code.Block($"public sealed class {className}({shape.TypeName} model) : IDocument"))
        {
            WriteCompose();
            foreach (var zone in Enum.GetValues<Zone>())
            {
                var blocks = template.Zone(zone);
                if (blocks.Count == 0) continue;
                _code.Line();
                using (_code.Block($"private void Compose{zone}(IContainer container)")) WriteStack(blocks, "container", _root, extract: true);
            }

            while (_pending.TryDequeue(out var next))
            {
                _code.Line();
                using (_code.Block($"private void {next.Method}(IContainer container)")) WriteBlock(next.Block, "container", _root);
            }
        }

        if (modelNamespace is not null) _usings.Add(modelNamespace);
        var header = new CodeWriter();
        foreach (var name in _usings.Order(StringComparer.Ordinal)) header.Line($"using {name};");
        return header.Line().Line($"namespace {ns};") + "\n" + _code;
    }

    private void WriteCompose()
    {
        var page = template.Page;
        _code.Line("public void Compose(IDocumentContainer container)");
        _code.Line("{");
        using (_code.Indent("}"))
        {
            _code.Line("container.Page(page =>");
            _code.Line("{");
            using (_code.Indent("});"))
            {
                _code.Line($"page.Size(PageSizes.{page.Paper}{(page.Landscape ? ".Landscape()" : "")});");
                _code.Line($"page.Margin({Number(Math.Clamp(page.Margin, 0, 150))});");
                _code.Line("page.DefaultTextStyle(DocumentTheme.Body);");
                if (template.Header.Count > 0) _code.Line("page.Header().Element(ComposeHeader);");
                if (template.Content.Count > 0) _code.Line($"page.Content().PaddingVertical({Number(page.Spacing)}).Element(ComposeContent);");
                if (template.Footer.Count > 0) _code.Line("page.Footer().Element(ComposeFooter);");
                if (tracePositions) _code.Line("page.Foreground().Dynamic(new WebBuilder.Pdf.Preview.PositionProbe());");
            }
        }
    }

    /// <summary>Writes blocks one below the other. A single block needs no column around it.</summary>
    private void WriteStack(List<Block> blocks, string container, Scope scope, bool extract = false, int? gap = null)
    {
        if (blocks.Count == 0) return;
        if (blocks.Count == 1 && blocks[0].VisibleWhen is null or "")
        {
            WriteBlock(blocks[0], container, scope);
            return;
        }

        Lambda($"{container}.Column", "column", column =>
        {
            _code.Line($"{column}.Spacing({Number(gap ?? template.Page.Spacing)});");
            foreach (var block in blocks) WriteItem(block, column, scope, extract);
        });
    }

    private void WriteItem(Block block, string column, Scope scope, bool extract)
    {
        var item = column + ".Item()";
        if (Condition(block, scope) is { } condition)
        {
            _code.Line();
            using (_code.Block($"if ({condition})")) Body();
        }
        else Body();

        void Body()
        {
            if (extract && MethodName(block) is { } name)
            {
                var method = Naming.Unique(name, _methods);
                _pending.Enqueue((method, block));
                _code.Line($"{item}.Element({method});");
            }
            else WriteBlock(block, item, scope);
        }
    }

    /// <summary>Blocks worth a method of their own, named after the data they show.</summary>
    private static string? MethodName(Block block) => block switch
    {
        { Slots.Count: 0 } and not (TableBlock or DetailsBlock) => null,
        { Name.Length: > 0 } => "Compose" + Naming.Pascal(block.Name, "Block"),
        TableBlock table => $"Compose{Naming.Pascal(table.List, "Data")}Table",
        RepeatBlock repeat => $"Compose{Naming.Pascal(repeat.List, "Items")}",
        DetailsBlock => "ComposeDetails",
        RowBlock => "ComposeColumns",
        PanelBlock => "ComposePanel",
        _ => null,
    };

    private void WriteBlock(Block block, string container, Scope scope)
    {
        if (tracePositions) container += $".CaptureContentPosition({CSharpText.Literal(block.Id)})";

        switch (block)
        {
            case TextBlock text:
                _code.Line($"{container}.Text({Expression(text.Text, block, scope)}){Styles(text.Format)};");
                break;

            case RowBlock row:
                Lambda($"{container}.Row", "row", name =>
                {
                    _code.Line($"{name}.Spacing({Number(row.Gap)});");
                    foreach (var column in row.Columns)
                    {
                        var item = $"{name}.RelativeItem({(column.Width > 1 ? Number(column.Width) : "")})";
                        if (column.Blocks.Count == 0) _code.Line(item + ";");
                        else WriteStack(column.Blocks, item, scope, gap: 4);
                    }
                });
                break;

            case PanelBlock panel:
                WriteStack(panel.Blocks, container + PanelStyle(panel), scope, gap: 6);
                if (panel.Blocks.Count == 0) _code.Line($"{container}{PanelStyle(panel)};");
                break;

            case RepeatBlock repeat:
                WriteRepeat(repeat, container, scope);
                break;

            case TableBlock table:
                WriteTable(table, container, scope);
                break;

            case DetailsBlock details:
                UsedElements.Add(SharedElement.LabelledValue);
                Lambda($"{container}.Column", "column", column =>
                {
                    _code.Line($"{column}.Spacing(4);");
                    foreach (var item in details.Items)
                    {
                        var strong = item.Strong ? ", strong: true" : "";
                        _code.Line($"{column}.Item().LabelledValue({Expression(item.Label, block, scope)}, {Expression(item.Text, block, scope)}{strong});");
                    }
                });
                break;

            case ImageBlock image:
                WriteImage(image, container, scope);
                break;

            case LineBlock line:
                _code.Line($"{container}.LineHorizontal({Number(line.Thickness)}).LineColor({(line.Color == BlockColor.Muted ? "DocumentTheme.Line" : ColorOf(line.Color))});");
                break;

            case SpaceBlock space:
                _code.Line($"{container}.Height({Number(space.Height)});");
                break;

            case PageBreakBlock:
                _code.Line($"{container}.PageBreak();");
                break;

            case PageNumberBlock number:
                Lambda($"{container}.Text", "text", text =>
                {
                    if (number.Format.Align != Align.Left) _code.Line($"{text}.Align{number.Format.Align}();");
                    var style = Styles(number.Format, align: false);
                    if (style.Length > 0) _code.Line($"{text}.DefaultTextStyle(style => style{style});");
                    _code.Line($"{text}.CurrentPageNumber();").Line($"{text}.Span(\" / \");").Line($"{text}.TotalPages();");
                });
                break;
        }
    }

    private void WriteRepeat(RepeatBlock repeat, string container, Scope scope)
    {
        if (FindList(repeat.List, repeat, scope) is not { } list) { WriteEmpty(container); return; }

        Lambda($"{container}.Column", "column", column =>
        {
            _code.Line($"{column}.Spacing({Number(repeat.Gap)});").Line();
            Loop(list, inner => WriteStack(repeat.Blocks, column + ".Item()", inner, gap: 4), scope);
        });
    }

    private void WriteTable(TableBlock table, string container, Scope scope)
    {
        if (FindList(table.List, table, scope) is not { } list || table.Columns.Count == 0) { WriteEmpty(container); return; }

        UsedElements.Add(SharedElement.HeaderCell);
        UsedElements.Add(SharedElement.BodyCell);
        Lambda($"{container}.Table", "table", name =>
        {
            Lambda($"{name}.ColumnsDefinition", "columns", columns =>
            {
                foreach (var column in table.Columns) _code.Line($"{columns}.RelativeColumn({(column.Width > 1 ? Number(column.Width) : "")});");
            });
            _code.Line();
            Lambda($"{name}.Header", "header", header =>
            {
                foreach (var column in table.Columns)
                    _code.Line($"{header}.Cell().HeaderCell().Text({Expression(column.Header, table, scope)}){AlignOf(column.Align)};");
            });
            _code.Line();
            Loop(list, inner =>
            {
                foreach (var column in table.Columns)
                    _code.Line($"{name}.Cell().BodyCell().Text({Expression(column.Text, table, inner)}){AlignOf(column.Align)};");
            }, scope);
        });
    }

    /// <summary>Keeps the space of a block that has nothing to show yet. A bare variable is not a statement.</summary>
    private void WriteEmpty(string container) => _code.Line(container.EndsWith(')') ? container + ";" : "// Nothing to show yet.");

    private void WriteImage(ImageBlock image, string container, Scope scope)
    {
        container += $".Height({Number(image.Height)})";
        var field = image.Source.Length == 0 ? null : scope.Find(image.Source);
        if (field is null || !(field.Shape.Kind == DataKind.Binary || field.Shape.IsString))
        {
            if (image.Source.Length > 0) Report(image, image.Source);
            _code.Line($"{container}.Placeholder(\"Image\");");
            return;
        }

        var isBinary = field.Shape.Kind == DataKind.Binary;
        if (!isBinary) _usings.Add("System");
        var bytes = isBinary ? field.Expression : $"Convert.FromBase64String({field.Expression})";
        using (_code.Block(isBinary ? $"if ({field.Expression} is {{ Length: > 0 }})" : $"if (!string.IsNullOrEmpty({field.Expression}))"))
            _code.Line($"{container}.Image({bytes}).FitArea();");
    }

    private void Loop(BoundField list, Action<Scope> body, Scope scope)
    {
        var variable = Naming.Camel(list.Shape.Kind == DataKind.List ? Naming.Singular(list.Shape.Name) : list.Shape.Name);
        variable = Naming.Unique(variable, _names);
        var identifier = CSharpText.Identifier(variable);
        using (_code.Block($"foreach (var {identifier} in {list.Expression}{(list.IsNullable ? " ?? []" : "")})"))
            body(new Scope(identifier, list.Shape.Item, scope));
        _names.Remove(variable);
    }

    /// <summary>Writes <c>call(name => { … });</c> with a name that is free at this depth.</summary>
    private void Lambda(string call, string name, Action<string> body)
    {
        name = Naming.Unique(name, _names);
        _code.Line($"{call}({name} =>").Line("{");
        using (_code.Indent("});")) body(name);
        _names.Remove(name);
    }

    private BoundField? FindList(string path, Block block, Scope scope)
    {
        if (scope.Find(path) is { Shape.Kind: DataKind.List } list) return list;
        issues.Add(new(block.Id, path.Length == 0 ? "Choose a list to show." : $"There is no list called {path}."));
        return null;
    }

    private string? Condition(Block block, Scope scope)
    {
        if (string.IsNullOrEmpty(block.VisibleWhen)) return null;
        if (scope.Find(block.VisibleWhen) is not { } field)
        {
            Report(block, block.VisibleWhen);
            return null;
        }

        if (field.Shape.Kind == DataKind.List) _usings.Add("System.Linq");
        return field.Shape.Kind switch
        {
            DataKind.Text when field.Shape.IsString => $"!string.IsNullOrEmpty({field.Expression})",
            DataKind.Boolean => field.IsNullable ? $"{field.Expression} == true" : field.Expression,
            DataKind.Number => field.IsNullable ? $"{field.Expression} is not (null or 0)" : $"{field.Expression} != 0",
            DataKind.List => field.IsNullable ? $"{field.Expression}?.Any() == true" : $"{field.Expression}.Any()",
            DataKind.Binary => $"{field.Expression} is {{ Length: > 0 }}",
            _ => field.IsNullable ? $"{field.Expression} is not null" : null,
        };
    }

    private string Expression(string text, Block block, Scope scope) =>
        TextTemplate.ToExpression(text, scope, path => Report(block, path));

    private void Report(Block block, string path) => issues.Add(new(block.Id, $"There is no field called {path}."));

    private static string PanelStyle(PanelBlock panel) => string.Concat(
        panel.Border ? ".Border(1).BorderColor(DocumentTheme.Line)" : "",
        panel.Corners > 0 ? $".CornerRadius({Number(panel.Corners)})" : "",
        panel.Filled ? ".Background(DocumentTheme.Surface)" : "",
        $".Padding({Number(panel.Padding)})");

    private static string Styles(TextFormat format, bool align = true) => string.Concat(
        align ? AlignOf(format.Align) : "",
        format.Size is { } size ? $".FontSize({Number(Math.Clamp(size, 4, 120))})" : "",
        format.Bold ? ".Bold()" : "",
        format.Italic ? ".Italic()" : "",
        format.Color != BlockColor.Ink ? $".FontColor({ColorOf(format.Color)})" : "");

    private static string AlignOf(Align align) => align == Align.Left ? "" : $".Align{align}()";

    private static string ColorOf(BlockColor color) => color == BlockColor.White ? "Colors.White" : $"DocumentTheme.{color}";

    private static string Number(int value) => Math.Max(0, value).ToString(CultureInfo.InvariantCulture);
}
