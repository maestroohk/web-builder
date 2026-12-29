namespace WebBuilder.Core.Common;

public static class ListExtensions
{
    /// <summary>Moves an item up or down. Does nothing when either position is outside the list.</summary>
    public static void MoveBy<T>(this List<T> items, int index, int offset)
    {
        var target = index + offset;
        if (index < 0 || index >= items.Count || target < 0 || target >= items.Count) return;
        (items[index], items[target]) = (items[target], items[index]);
    }
}
