using WebBuilder.Pdf.Model;
using WebBuilder.Pdf.Preview;

namespace WebBuilder.App.Pdfs;

/// <summary>
/// Draws one sample document in the background at startup. Loading the C# compiler for the first time
/// can take many seconds, and this way nobody waits for it in front of an empty page.
/// </summary>
public sealed class PreviewWarmUp(ILogger<PreviewWarmUp> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.Run(() =>
    {
        var started = TimeProvider.System.GetTimestamp();
        var error = PreviewEngine.RenderPages(PdfTemplates.All[0].Create()).Error;
        if (error is null) logger.LogInformation("PDF preview ready after {Seconds:N1} s", TimeProvider.System.GetElapsedTime(started).TotalSeconds);
        else logger.LogWarning("PDF preview warm-up failed: {Error}", error);
    }, stoppingToken);
}
