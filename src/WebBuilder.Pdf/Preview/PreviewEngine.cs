using System.Buffers.Binary;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using WebBuilder.Pdf.Generation;
using WebBuilder.Pdf.Model;

namespace WebBuilder.Pdf.Preview;

/// <param name="Width">Page width in points.</param>
public sealed record PreviewPage(byte[] Image, float Width, float Height);

/// <param name="Error">Why there are no pages, in words for the user.</param>
public sealed record PreviewResult(
    IReadOnlyList<PreviewPage> Pages, IReadOnlyList<BlockPosition> Positions, IReadOnlyList<GenerationIssue> Issues, string? Error);

/// <summary>
/// Compiles the generated code in memory and runs it, so the preview is the export. Only generated code
/// is compiled: pasted classes are read for their fields and written out again from scratch.
/// </summary>
public static class PreviewEngine
{
    private const int Dpi = 130;

    private static readonly Lazy<IReadOnlyList<MetadataReference>> References = new(() =>
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) is var name && (name.StartsWith("System.", StringComparison.Ordinal) || name is "netstandard.dll" or "mscorlib.dll" or "QuestPDF.dll" or "WebBuilder.Pdf.dll"))
            .Select(path => MetadataReference.CreateFromFile(path)),
    ]);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new LenientTextConverter() },
    };

    static PreviewEngine() => QuestPDF.Settings.License = LicenseType.Community;

    public static PreviewResult RenderPages(PdfTemplate template)
    {
        var settings = new ImageGenerationSettings { RasterDpi = Dpi, ImageFormat = ImageFormat.Png };
        var ids = template.AllBlocks().Select(block => block.Id).ToList();
        IReadOnlyList<BlockPosition> positions = [];
        var (pages, issues, error) = Run(template, document =>
        {
            (var images, positions) = PositionProbe.Collect(ids, () => document.GenerateImages(settings).Select(ToPage).ToList());
            return images;
        });
        return new(pages ?? [], positions, issues, error);
    }

    public static (byte[]? Pdf, string? Error) RenderPdf(PdfTemplate template)
    {
        var (pdf, _, error) = Run(template, document => document.GeneratePdf());
        return (pdf, error);
    }

    private static (T? Result, IReadOnlyList<GenerationIssue> Issues, string? Error) Run<T>(PdfTemplate template, Func<IDocument, T> render)
        where T : class
    {
        var generated = QuestPdfGenerator.Generate(template, GenerationMode.Preview);
        if (generated.Issues.FirstOrDefault(issue => issue.BlockId is null) is { } dataIssue) return (null, generated.Issues, dataIssue.Message);

        var context = new AssemblyLoadContext("pdf-preview", isCollectible: true);
        try
        {
            var assembly = context.LoadFromStream(Compile(generated));
            var modelType = assembly.GetType($"{generated.Namespace}.{generated.ModelType}", throwOnError: true)!;
            var model = JsonSerializer.Deserialize(template.Data.SampleJson, modelType, Json);
            var document = (IDocument)Activator.CreateInstance(assembly.GetType($"{generated.Namespace}.{generated.ClassName}", throwOnError: true)!, model)!;
            return (render(document), generated.Issues, null);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return (null, generated.Issues, Describe(error));
        }
        finally
        {
            context.Unload();
        }
    }

    private static PreviewPage ToPage(byte[] png)
    {
        return new(png, PointsAt(16), PointsAt(20));

        // A PNG header stores its pixel size as big-endian integers at these offsets.
        float PointsAt(int offset) => BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset, 4)) * 72f / Dpi;
    }

    private static MemoryStream Compile(GeneratedDocument generated)
    {
        var compilation = CSharpCompilation.Create(
            "Preview",
            generated.Files.Select(file => CSharpSyntaxTree.ParseText(file.Content)),
            References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        if (!result.Success)
        {
            var first = result.Diagnostics.First(issue => issue.Severity == DiagnosticSeverity.Error);
            throw new InvalidOperationException($"The generated code did not compile: {first.GetMessage()}");
        }

        stream.Position = 0;
        return stream;
    }

    private static string Describe(Exception error) => error switch
    {
        TargetInvocationException { InnerException: { } inner } => Describe(inner),
        JsonException json => $"The sample does not match the fields: {json.Path ?? "check the JSON"}.",
        FormatException => "An image field does not contain valid base64, or a format such as {Total:N2} does not suit its value.",
        _ when error.GetType().Name == "DocumentLayoutException" =>
            "Something is too large for the page. Try smaller margins, images or spacing.",
        _ => error.Message,
    };

    /// <summary>Accepts numbers and booleans for text fields, which is how enums usually arrive.</summary>
    private sealed class LenientTextConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String) return reader.GetString();
            using var value = JsonDocument.ParseValue(ref reader);
            return value.RootElement.GetRawText();
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) => writer.WriteStringValue(value);
    }
}
