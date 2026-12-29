using WebBuilder.Pdf.Model;

namespace WebBuilder.Pdf.Data;

/// <summary>The one place that turns a template's data source into fields.</summary>
public static class DataSourceReader
{
    public static DataShape Read(DataSource source) => source.UsesOwnClasses
        ? CSharpShapeReader.Read(source.CSharp!, source.TypeName)
        : JsonShapeReader.Read(source.SampleJson, source.TypeName);

    public static bool TryRead(DataSource source, out DataShape shape, out string? error)
    {
        try
        {
            (shape, error) = (Read(source), null);
            return true;
        }
        catch (DataSourceException problem)
        {
            (shape, error) = (new("model", DataKind.Object, "Model", []), problem.Message);
            return false;
        }
    }

    /// <summary>Uses a JSON object as the sample. Fields follow it, unless your own classes define them.</summary>
    public static void ConnectJson(this DataSource source, string json, string? typeName = null)
    {
        if (!string.IsNullOrWhiteSpace(typeName) && !source.UsesOwnClasses)
            source.TypeName = Core.Common.Naming.Pascal(typeName, source.TypeName);
        JsonShapeReader.Read(json, source.TypeName);
        source.SampleJson = json;
    }

    /// <summary>Uses pasted classes to define the fields, and invents a sample for them.</summary>
    public static void ConnectClasses(this DataSource source, string code, string? rootType = null)
    {
        var shape = CSharpShapeReader.Read(code, rootType);
        source.CSharp = code;
        source.TypeName = shape.TypeName;
        source.SampleJson = SampleBuilder.Create(shape);
    }

    /// <summary>Goes back to fields inferred from the JSON sample.</summary>
    public static void DisconnectClasses(this DataSource source) => source.CSharp = null;
}
