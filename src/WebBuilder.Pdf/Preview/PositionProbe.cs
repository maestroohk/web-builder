using QuestPDF.Elements;
using QuestPDF.Infrastructure;

namespace WebBuilder.Pdf.Preview;

/// <summary>Where a block landed on a page, in points.</summary>
public sealed record BlockPosition(string BlockId, int Page, float X, float Y, float Width, float Height);

/// <summary>An invisible element that reads the positions QuestPDF captured, so the designer can make blocks clickable.</summary>
public sealed class PositionProbe : IDynamicComponent
{
    private static readonly AsyncLocal<Request?> Current = new();

    public DynamicComponentComposeResult Compose(DynamicContext context)
    {
        if (Current.Value is { } request)
        {
            foreach (var id in request.BlockIds)
            {
                foreach (var location in context.GetContentCapturedPositions(id))
                    request.Found[(id, location.PageNumber, location.Y)] = new(id, location.PageNumber, location.X, location.Y, location.Width, location.Height);
            }
        }

        return new() { Content = context.CreateElement(_ => { }), HasMoreContent = false };
    }

    /// <summary>Runs <paramref name="render"/> and returns its result with the positions seen along the way.</summary>
    internal static (T Result, IReadOnlyList<BlockPosition> Positions) Collect<T>(IReadOnlyList<string> blockIds, Func<T> render)
    {
        var request = new Request(blockIds, []);
        Current.Value = request;
        try { return (render(), [.. request.Found.Values]); }
        finally { Current.Value = null; }
    }

    private sealed record Request(IReadOnlyList<string> BlockIds, Dictionary<(string, int, float), BlockPosition> Found);
}
