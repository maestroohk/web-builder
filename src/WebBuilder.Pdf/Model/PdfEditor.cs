using WebBuilder.Core.Common;
using WebBuilder.Pdf.Data;
using WebBuilder.Pdf.Generation;

namespace WebBuilder.Pdf.Model;

/// <summary>Finds, adds and rearranges blocks.</summary>
public static class PdfEditor
{
    public static IEnumerable<Block> AllBlocks(this PdfTemplate template) =>
        Enum.GetValues<Zone>().SelectMany(zone => Flatten(template.Zone(zone)));

    public static Block? Find(this PdfTemplate template, string? id) => template.AllBlocks().FirstOrDefault(block => block.Id == id);

    /// <summary>Adds inside the selected container, after the selected block, or at the end of the content.</summary>
    public static void Insert(this PdfTemplate template, Block block, string? selected)
    {
        if (template.Find(selected) is { Slots: [var slot, ..] }) slot.Add(block);
        else if (template.ListOf(selected) is { } list) list.Insert(list.FindIndex(item => item.Id == selected) + 1, block);
        else template.Content.Add(block);
    }

    public static void Remove(this PdfTemplate template, string id) => template.ListOf(id)?.RemoveAll(block => block.Id == id);

    public static void Move(this PdfTemplate template, string id, int offset)
    {
        if (template.ListOf(id) is { } list) list.MoveBy(list.FindIndex(block => block.Id == id), offset);
    }

    /// <summary>The variables a block can use: the model, and an item for every loop around it.</summary>
    public static Scope ScopeOf(this PdfTemplate template, string id, DataShape shape)
    {
        var root = new Scope("model", shape);
        return Enum.GetValues<Zone>().Select(zone => ScopeIn(template.Zone(zone), root)).FirstOrDefault(scope => scope is not null) ?? root;

        Scope? ScopeIn(List<Block> blocks, Scope scope)
        {
            foreach (var block in blocks)
            {
                if (block.Id == id) return scope;
                var inner = block is RepeatBlock repeat ? scope.Enter(repeat.List) : scope;
                if (block.Slots.Select(slot => ScopeIn(slot, inner)).FirstOrDefault(found => found is not null) is { } result) return result;
            }

            return null;
        }
    }

    /// <summary>The scope inside a loop over <paramref name="list"/>.</summary>
    public static Scope Enter(this Scope scope, string list) =>
        scope.Find(list) is { Shape.Kind: DataKind.List } found ? new("item", found.Shape.Item, scope) : scope;

    private static List<Block>? ListOf(this PdfTemplate template, string? id) =>
        Enum.GetValues<Zone>().Select(template.Zone)
            .Concat(template.AllBlocks().SelectMany(block => block.Slots))
            .FirstOrDefault(list => list.Exists(block => block.Id == id));

    private static IEnumerable<Block> Flatten(IEnumerable<Block> blocks) =>
        blocks.SelectMany(block => Flatten(block.Slots.SelectMany(slot => slot)).Prepend(block));
}
