using System.Text;
using WebBuilder.Core.Common;
using WebBuilder.Core.Workspaces;
using WebBuilder.Pdf.Data;
using WebBuilder.Pdf.Generation;
using WebBuilder.Pdf.Model;
using WebBuilder.Pdf.Preview;

namespace WebBuilder.App.Pdfs;

public static class PdfEndpoints
{
    private const int MaxDataBytes = 5 * 1024 * 1024;

    public static string PdfUrl(Guid id) => $"/download/document/{id}.pdf";

    public static string CodeUrl(Guid id, GenerationMode mode) => $"/download/document/{id}/code?mode={mode}";

    public static string DataUrl(Guid id) => $"api/documents/{id}/data";

    public static void MapPdfEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/documents/{id:guid}/pages/{version:int}/{index:int}.png", (Guid id, int version, int index, PreviewService previews) =>
            previews.Page(id, version, index) is { } image ? Results.File(image, "image/png") : Results.NotFound());

        app.MapGet("/download/document/{id:guid}.pdf", (Guid id, Workspace<PdfTemplate> documents) =>
        {
            if (documents.Find(id)?.Document is not { } template) return Results.NotFound();
            var (pdf, error) = PreviewEngine.RenderPdf(template);
            return pdf is null ? Results.Problem(error, statusCode: StatusCodes.Status422UnprocessableEntity) : Results.File(pdf, "application/pdf");
        });

        app.MapGet("/download/document/{id:guid}/code", (Guid id, GenerationMode mode, Workspace<PdfTemplate> documents) =>
            documents.Find(id)?.Document is { } template && mode != GenerationMode.Preview
                ? Results.File(
                    ZipArchiver.Create(QuestPdfGenerator.Generate(template, mode).Files),
                    "application/zip",
                    Naming.Slug(template.Name) + "-questpdf.zip")
                : Results.NotFound());

        app.MapPost("/api/documents/{id:guid}/data", ReceiveData);
    }

    /// <summary>
    /// Takes an object from the user's running app and shows it at once. Requiring a JSON content type means
    /// a web page on another site cannot post here: browsers would ask for permission first, which is never given.
    /// </summary>
    private static async Task<IResult> ReceiveData(Guid id, string? type, HttpRequest request, Workspace<PdfTemplate> documents)
    {
        if (documents.Find(id) is not { } session) return Results.NotFound();
        if (!request.HasJsonContentType()) return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
        if (request.ContentLength > MaxDataBytes) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        var json = await reader.ReadToEndAsync(request.HttpContext.RequestAborted);
        try
        {
            session.Apply(template => template.Data.ConnectJson(Indent(json), type));
            return Results.NoContent();
        }
        catch (DataSourceException error)
        {
            return Results.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static string Indent(string json)
    {
        try { return System.Text.Json.Nodes.JsonNode.Parse(json)?.ToJsonString(new() { WriteIndented = true }) ?? json; }
        catch (System.Text.Json.JsonException) { return json; } // ConnectJson explains what is wrong
    }
}
