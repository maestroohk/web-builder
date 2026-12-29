using WebBuilder.Pdf.Data;
using WebBuilder.Pdf.Generation;

namespace WebBuilder.Pdf.Model;

public sealed record BlockKind(string Name, string Icon, Type Type, Func<Scope, Block> Create);

/// <summary>The blocks the designer offers. New ones start out bound to the connected data where possible.</summary>
public static class BlockCatalog
{
    public static readonly IReadOnlyList<BlockKind> All =
    [
        new("Text", "text", typeof(TextBlock), _ => new TextBlock()),
        new("Table", "table", typeof(TableBlock), CreateTable),
        new("Details", "list", typeof(DetailsBlock), CreateDetails),
        new("Columns", "columns", typeof(RowBlock), _ => new RowBlock
        {
            Columns = [new() { Blocks = [new TextBlock { Text = "Left" }] }, new() { Blocks = [new TextBlock { Text = "Right" }] }],
        }),
        new("Panel", "panel", typeof(PanelBlock), _ => new PanelBlock { Blocks = [new TextBlock()] }),
        new("Repeat", "repeat", typeof(RepeatBlock), CreateRepeat),
        new("Image", "image", typeof(ImageBlock), _ => new ImageBlock()),
        new("Line", "line", typeof(LineBlock), _ => new LineBlock()),
        new("Space", "space", typeof(SpaceBlock), _ => new SpaceBlock()),
        new("Page break", "break", typeof(PageBreakBlock), _ => new PageBreakBlock()),
        new("Page number", "file", typeof(PageNumberBlock), _ => new PageNumberBlock()),
    ];

    public static BlockKind KindOf(Block block) => All.First(kind => kind.Type == block.GetType());

    /// <summary>One column per field, with formats and alignment chosen from the types.</summary>
    public static List<TableColumn> ColumnsFor(DataShape list)
    {
        var item = list.Item;
        var fields = item.Kind == DataKind.Object ? item.Values() : [(Scope.Self, item)];
        return [.. fields.Where(field => field.Shape.Kind != DataKind.Binary).Take(7).Select(field => new TableColumn
        {
            Header = Core.Sites.Markup.Fields.Humanize(field.Shape.Name),
            Text = TextTemplate.Token(field.Path, field.Shape),
            Width = field.Shape.Kind == DataKind.Text ? 3 : 2,
            Align = field.Shape.Kind == DataKind.Number ? Align.Right : Align.Left,
        })];
    }

    private static TableBlock CreateTable(Scope scope)
    {
        var (path, shape) = scope.Lists().FirstOrDefault();
        return new() { List = path ?? "", Columns = shape is null ? [] : ColumnsFor(shape) };
    }

    private static RepeatBlock CreateRepeat(Scope scope)
    {
        var (path, _) = scope.Lists().FirstOrDefault();
        if (path is null) return new();
        var (field, shape) = scope.Enter(path).Values().FirstOrDefault();
        return new() { List = path, Blocks = [new TextBlock { Text = field is null ? "Text" : TextTemplate.Token(field, shape) }] };
    }

    private static DetailsBlock CreateDetails(Scope scope) => new()
    {
        Items = [.. scope.Values().Where(field => field.Shape.Kind != DataKind.Binary).Take(4).Select(field => new DetailItem
        {
            Label = Core.Sites.Markup.Fields.Humanize(field.Shape.Name),
            Text = TextTemplate.Token(field.Path, field.Shape),
        })],
    };
}
