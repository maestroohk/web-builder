using WebBuilder.Core.Sites.Markup;
using WebBuilder.Pdf.Data;
using WebBuilder.Pdf.Generation;

namespace WebBuilder.Pdf.Model;

/// <summary>Drafts a whole document from the connected object, as a starting point to edit.</summary>
public static class LayoutBuilder
{
    public static void UseDraftLayout(this PdfTemplate template, DataShape shape)
    {
        template.Header = [Heading(Fields.Humanize(shape.TypeName), 20, BlockColor.Accent)];
        template.Content = [.. Summary(shape), .. shape.Lists().SelectMany(list => ListSection(list.Path, list.Shape))];
        template.Footer = [new PageNumberBlock()];
    }

    private static IEnumerable<Block> Summary(DataShape shape)
    {
        var values = shape.Values().Where(field => field.Shape.Kind != DataKind.Binary).ToList();
        if (values.Count == 0) yield break;

        yield return new DetailsBlock
        {
            Name = "Summary",
            Items = [.. values.Select(field => new DetailItem
            {
                Label = Fields.Humanize(field.Path.Replace(".", "")),
                Text = TextTemplate.Token(field.Path, field.Shape),
            })],
        };
    }

    private static IEnumerable<Block> ListSection(string path, DataShape list)
    {
        yield return Heading(Fields.Humanize(list.Name), 13, BlockColor.Ink);
        yield return list.ValueItemKind is null
            ? new TableBlock { List = path, Columns = BlockCatalog.ColumnsFor(list) }
            : new RepeatBlock { List = path, Gap = 4, Blocks = [new TextBlock { Text = TextTemplate.Token(Scope.Self, list.Item) }] };
    }

    private static TextBlock Heading(string text, int size, BlockColor color) =>
        new() { Text = text, Format = new() { Size = size, Bold = true, Color = color } };
}
