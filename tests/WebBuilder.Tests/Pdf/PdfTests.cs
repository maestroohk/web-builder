using WebBuilder.Core.Workspaces;
using WebBuilder.Pdf.Data;
using WebBuilder.Pdf.Generation;
using WebBuilder.Pdf.Model;
using WebBuilder.Pdf.Preview;

namespace WebBuilder.Tests.Pdf;

public class PdfTests
{
    private const string OwnClasses = """
        namespace Acme.Billing;

        public enum OrderStatus { Open, Paid }

        public record Money(decimal Amount, string Currency);

        public class Order
        {
            public Guid Id { get; set; }
            public string Reference { get; set; } = "";
            public OrderStatus Status { get; set; }
            public Buyer? Buyer { get; set; }
            public List<OrderLine> Lines { get; set; } = [];
            public string[] Tags { get; set; } = [];
            public DateOnly? PaidOn { get; set; }
            public byte[] Logo { get; set; } = [];
            public Dictionary<string, string> Extra { get; set; } = [];
            public decimal Total => Lines.Sum(line => line.Quantity * line.Price.Amount);
            private string Secret { get; set; } = "";
        }

        public class Buyer { public string Name { get; set; } = ""; public Order? LastOrder { get; set; } }

        public class OrderLine { public int Quantity { get; set; } public string Product { get; set; } = ""; public Money Price { get; set; } = new(0, ""); }
        """;

    public static TheoryData<string> StarterNames => [.. PdfTemplates.All.Select(starter => starter.Name)];

    private static PdfTemplate Starter(string name) => PdfTemplates.All.First(starter => starter.Name == name).Create();

    private static PdfTemplate WithJson(string json, params Block[] blocks) =>
        new() { Name = "Test", Data = new() { TypeName = "Root", SampleJson = json }, Content = [.. blocks] };

    private static PdfTemplate OwnClassTemplate()
    {
        var template = new PdfTemplate { Name = "Order", Namespace = "Acme.Documents" };
        template.Data.ConnectClasses(OwnClasses);
        var scope = new Scope("model", DataSourceReader.Read(template.Data));
        foreach (var kind in BlockCatalog.All) template.Content.Add(kind.Create(scope));
        template.Content.Add(new TextBlock { Text = "{Buyer.Name} paid {PaidOn:d MMM} {Status}", VisibleWhen = "Buyer.Name" });
        template.Content.Add(new TextBlock { Text = "{Status}", VisibleWhen = "Status" });
        template.Content.Add(new ImageBlock { Source = "Logo" });
        template.Content.Add(new RepeatBlock { List = "Lines", Blocks = [new TextBlock { Text = "{Product} {Price.Amount:N2} for {Reference}" }] });
        template.Content.Add(new RepeatBlock { List = "Tags", Blocks = [new TextBlock { Text = "{this}" }] });
        return template;
    }

    private static PreviewResult Render(PdfTemplate template)
    {
        var result = PreviewEngine.RenderPages(template);
        Assert.Null(result.Error);
        Assert.NotEmpty(result.Pages);
        return result;
    }

    [Theory, MemberData(nameof(StarterNames))]
    public void Starters_render_without_issues(string name) => Assert.Empty(Render(Starter(name)).Issues);

    [Fact]
    public void Every_visible_block_has_a_position_on_the_page()
    {
        var template = Starter("Invoice");
        var found = Render(template).Positions.Select(position => position.BlockId).ToHashSet();
        Assert.All(template.AllBlocks(), block => Assert.Contains(block.Id, found));
    }

    [Fact]
    public void Long_tables_continue_on_the_next_page() => Assert.True(Render(Starter("Statement")).Pages.Count > 1);

    [Fact]
    public void Json_types_are_inferred_and_optional_fields_become_nullable()
    {
        var shape = JsonShapeReader.Read("""
            { "id": 7, "big": 5000000000, "rate": 1.5, "on": "2026-01-02", "ok": true, "none": null,
              "rows": [ { "a": 1, "b": "x" }, { "a": 2.5 } ], "tags": ["x"] }
            """, "Root");
        Assert.Equal(["int", "long", "decimal", "DateTime", "bool", "string", "Row", "string"], shape.Members.Select(member => member.TypeName));
        Assert.Equal("decimal", shape.Member("Rows")!.Member("A")!.TypeName);
        Assert.True(shape.Member("Rows")!.Member("B")!.IsNullable);
    }

    [Fact]
    public void Awkward_json_names_still_compile()
    {
        var template = WithJson("""
            { "first-name": "A", "class": "B", "root": { "root": 1 }, "2nd": 2, "to_string": "c", "ToString": "d", "a b": 1, "aB": 2,
              "models": [ { "container": "x", "columns": [ { "table": "y" } ] } ], "namespaces": [ { "v": 1 } ], "empty": [], "text style": { "x": 1 } }
            """,
            new TextBlock { Text = "{FirstName} {Class} {Root.Root}" },
            new RepeatBlock { List = "Models", Blocks = [new TableBlock { List = "Columns", Columns = [new() { Header = "T", Text = "{Table} {Container}" }] }] },
            new RepeatBlock { List = "Namespaces", Blocks = [new TextBlock { Text = "{V}" }] });
        Assert.Empty(Render(template).Issues);
    }

    [Theory]
    [InlineData("\"); System.IO.File.Delete(\"x")]
    [InlineData("{Name:\"+x+\"} {Name:}}\" + 1 + $\"{{} \\ \n \u2028")]
    [InlineData("{Name + 1} {Name)} {{Name}} {Nam\u00e9}")]
    public void Text_is_always_data(string text)
    {
        var template = WithJson("""{ "name": "A" }""", new TextBlock { Text = text });
        Render(template);
    }

    [Fact]
    public void Unknown_fields_are_reported_against_their_block()
    {
        var block = new TextBlock { Text = "{Nope}" };
        var issue = Assert.Single(Render(WithJson("{}", block)).Issues);
        Assert.Equal(block.Id, issue.BlockId);
        Assert.Contains("Nope", issue.Message);
    }

    [Fact]
    public void Own_classes_define_the_fields()
    {
        var template = OwnClassTemplate();
        var shape = DataSourceReader.Read(template.Data);
        Assert.Equal("Order", shape.TypeName);
        Assert.Equal(["Id", "Reference", "Status", "Buyer", "Lines", "Tags", "PaidOn", "Logo", "Total"], shape.Members.Select(member => member.Name));
        Assert.Empty(Render(template).Issues);

        var files = QuestPdfGenerator.Generate(template).Files;
        Assert.DoesNotContain(files, file => file.Path.Contains("/Models/"));
        Assert.Contains("using Acme.Billing;", files[0].Content);
        Assert.Contains("model.Buyer?.Name", files[0].Content);
    }

    [Theory]
    [InlineData("[1]", "must be an object")]
    [InlineData("{\n\"a\": }", "line 2")]
    public void Bad_json_is_explained_and_changes_nothing(string json, string message)
    {
        var source = new DataSource { SampleJson = """{ "a": 1 }""" };
        Assert.Contains(message, Assert.Throws<DataSourceException>(() => source.ConnectJson(json)).Message);
        Assert.Equal("""{ "a": 1 }""", source.SampleJson);
    }

    [Fact]
    public void The_root_can_refer_to_itself_through_other_classes()
    {
        const string code = "class Buyer { public Order? Last { get; set; } } class Order { public Buyer? Buyer { get; set; } public Line? Line { get; set; } } class Line { public int N { get; set; } }";
        Assert.Equal("Order", CSharpShapeReader.Read(code, "Order").TypeName);
        Assert.Equal(["Buyer", "Line"], CSharpShapeReader.Read(code, "Order").Members.Select(member => member.Name));
    }

    [Fact]
    public void Lists_that_are_not_chosen_yet_still_compile()
    {
        var template = WithJson("{}", new TableBlock(), new RepeatBlock(), new LineBlock());
        var folder = QuestPdfGenerator.Generate(template);
        Assert.DoesNotContain("container;", folder.Files[0].Content);
        Assert.Equal(2, Render(template).Issues.Count);
    }

    [Fact]
    public void A_layout_can_be_drafted_from_any_object()
    {
        foreach (var template in PdfTemplates.All.Select(starter => starter.Create()).Append(OwnClassTemplate()))
        {
            template.UseDraftLayout(DataSourceReader.Read(template.Data));
            Assert.Empty(Render(template).Issues);
        }
    }

    [Fact]
    public void Templates_survive_saving()
    {
        var template = OwnClassTemplate();
        var copy = JsonDocumentStore<PdfTemplate>.Deserialize(JsonDocumentStore<PdfTemplate>.Serialize(template));
        Assert.Equal(QuestPdfGenerator.Generate(template).Files, QuestPdfGenerator.Generate(copy).Files);
    }

    [Fact]
    public void Blocks_can_be_nested_moved_and_removed()
    {
        var template = Starter("Blank document");
        var panel = new PanelBlock();
        var (first, second) = (new LineBlock(), new SpaceBlock());
        template.Insert(panel, null);
        template.Insert(first, panel.Id);
        template.Insert(second, first.Id);
        template.Move(second.Id, -1);
        Assert.Equal([second, first], panel.Blocks);
        template.Remove(first.Id);
        Assert.Equal([second], panel.Blocks);
    }

    [Theory]
    [Trait("Category", "Slow")]
    [InlineData("pdf-invoice")]
    [InlineData("pdf-own-classes")]
    public async Task Exported_project_builds_and_writes_a_pdf(string folderName)
    {
        var template = folderName == "pdf-invoice" ? Starter("Invoice") : OwnClassTemplate();
        var folder = TestFiles.Write(folderName, QuestPdfGenerator.Generate(template, GenerationMode.Project).Files);
        await TestFiles.DotnetBuild(folder);

        var program = Directory.GetFiles(Path.Combine(folder, "bin", "Debug", "net10.0"), "*Document.dll").Single();
        await TestFiles.Run("dotnet", $"\"{program}\"", folder);
        Assert.StartsWith("%PDF", File.ReadAllText(Directory.GetFiles(folder, "*.pdf").Single())[..4]);
    }
}
