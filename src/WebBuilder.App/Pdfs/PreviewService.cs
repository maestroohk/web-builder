using System.Collections.Concurrent;
using WebBuilder.Pdf.Model;
using WebBuilder.Pdf.Preview;

namespace WebBuilder.App.Pdfs;

/// <summary>
/// Holds recent previews so the browser can load pages as ordinary images. Several are kept because
/// renders overlap: a slow old one may finish after a newer one, and two tabs may show the same document.
/// </summary>
public sealed class PreviewService
{
    private const int Kept = 24;

    private readonly ConcurrentDictionary<int, Preview> _previews = new();
    private int _version;

    public sealed record Preview(Guid DocumentId, int Version, PreviewResult Result)
    {
        public string PageUrl(int index) => $"/documents/{DocumentId}/pages/{Version}/{index}.png";
    }

    public Preview Render(PdfTemplate template)
    {
        var result = PreviewEngine.RenderPages(template);
        var preview = new Preview(template.Id, Interlocked.Increment(ref _version), result);
        _previews[preview.Version] = preview;
        _previews.TryRemove(preview.Version - Kept, out _);
        return preview;
    }

    public byte[]? Page(Guid id, int version, int index) =>
        _previews.TryGetValue(version, out var preview) && preview.DocumentId == id
            ? preview.Result.Pages.ElementAtOrDefault(index)?.Image
            : null;
}
