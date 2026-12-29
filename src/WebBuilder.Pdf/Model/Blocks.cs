using System.Text.Json.Serialization;

namespace WebBuilder.Pdf.Model;

/// <summary>One visible piece of a document.</summary>
[JsonDerivedType(typeof(TextBlock), "text")]
[JsonDerivedType(typeof(RowBlock), "row")]
[JsonDerivedType(typeof(PanelBlock), "panel")]
[JsonDerivedType(typeof(RepeatBlock), "repeat")]
[JsonDerivedType(typeof(TableBlock), "table")]
[JsonDerivedType(typeof(DetailsBlock), "details")]
[JsonDerivedType(typeof(ImageBlock), "image")]
[JsonDerivedType(typeof(LineBlock), "line")]
[JsonDerivedType(typeof(SpaceBlock), "space")]
[JsonDerivedType(typeof(PageBreakBlock), "break")]
[JsonDerivedType(typeof(PageNumberBlock), "page")]
public abstract class Block
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    /// <summary>What this block is for, such as "Totals". Names its method in the generated code.</summary>
    public string? Name { get; set; }

    /// <summary>A field that must have a value for this block to appear.</summary>
    public string? VisibleWhen { get; set; }

    /// <summary>The lists of blocks inside this one.</summary>
    [JsonIgnore]
    public virtual IReadOnlyList<List<Block>> Slots => [];
}

public enum BlockColor { Ink, Muted, Accent, White }

public enum Align { Left, Center, Right }

/// <summary>How a piece of text looks. A null size means the page's own.</summary>
public sealed class TextFormat
{
    public int? Size { get; set; }
    public bool Bold { get; set; }
    public bool Italic { get; set; }
    public BlockColor Color { get; set; }
    public Align Align { get; set; }
}

/// <summary>Text with <c>{Field}</c> or <c>{Field:format}</c> placeholders, as in a C# interpolated string.</summary>
public sealed class TextBlock : Block
{
    public string Text { get; set; } = "Text";
    public TextFormat Format { get; set; } = new();
}

public sealed class RowBlock : Block
{
    public int Gap { get; set; } = 16;
    public List<RowColumn> Columns { get; set; } = [new(), new()];
    public override IReadOnlyList<List<Block>> Slots => [.. Columns.Select(column => column.Blocks)];
}

public sealed class RowColumn
{
    /// <summary>Share of the free width.</summary>
    public int Width { get; set; } = 1;
    public List<Block> Blocks { get; set; } = [];
}

public sealed class PanelBlock : Block
{
    public bool Filled { get; set; } = true;
    public bool Border { get; set; }
    public int Padding { get; set; } = 12;
    public int Corners { get; set; } = 4;
    public List<Block> Blocks { get; set; } = [];
    public override IReadOnlyList<List<Block>> Slots => [Blocks];
}

/// <summary>Draws its blocks once for every item in a list.</summary>
public sealed class RepeatBlock : Block
{
    public string List { get; set; } = "";
    public int Gap { get; set; } = 10;
    public List<Block> Blocks { get; set; } = [];
    public override IReadOnlyList<List<Block>> Slots => [Blocks];
}

public sealed class TableBlock : Block
{
    public string List { get; set; } = "";
    public List<TableColumn> Columns { get; set; } = [];
}

public sealed class TableColumn
{
    public string Header { get; set; } = "";
    public string Text { get; set; } = "";
    public int Width { get; set; } = 1;
    public Align Align { get; set; }
}

/// <summary>Label and value pairs, such as totals.</summary>
public sealed class DetailsBlock : Block
{
    public List<DetailItem> Items { get; set; } = [];
}

public sealed class DetailItem
{
    public string Label { get; set; } = "";
    public string Text { get; set; } = "";
    public bool Strong { get; set; }
}

public sealed class ImageBlock : Block
{
    /// <summary>A field holding image bytes, or base64 text. Empty draws a placeholder.</summary>
    public string Source { get; set; } = "";
    public int Height { get; set; } = 60;
}

public sealed class LineBlock : Block
{
    public int Thickness { get; set; } = 1;
    public BlockColor Color { get; set; } = BlockColor.Muted;
}

public sealed class SpaceBlock : Block
{
    public int Height { get; set; } = 20;
}

public sealed class PageBreakBlock : Block;

public sealed class PageNumberBlock : Block
{
    public TextFormat Format { get; set; } = new() { Size = 8, Color = BlockColor.Muted, Align = Align.Right };
}
