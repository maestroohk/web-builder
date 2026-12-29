using System.Text.Json;
using System.Text.Json.Serialization;

namespace WebBuilder.Core.Workspaces;

/// <summary>Stores each document as one readable JSON file, so designs can live in source control.</summary>
public sealed class JsonDocumentStore<T>(string folder) where T : class, IWorkspaceDocument
{
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize(T document) => JsonSerializer.Serialize(document, Json);

    public static T Deserialize(string json) =>
        JsonSerializer.Deserialize<T>(json, Json) ?? throw new JsonException("The document is empty.");

    /// <summary>Loads every readable document. A damaged file is skipped and left on disk untouched.</summary>
    public IEnumerable<T> LoadAll()
    {
        if (!Directory.Exists(folder)) yield break;

        foreach (var path in Directory.EnumerateFiles(folder, "*.json"))
        {
            T? document;
            try { document = Deserialize(File.ReadAllText(path)); }
            catch (JsonException) { continue; }

            yield return document;
        }
    }

    public void Save(T document)
    {
        Directory.CreateDirectory(folder);
        var path = PathOf(document.Id);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, Serialize(document));
        File.Move(temporary, path, overwrite: true);
    }

    public void Delete(Guid id) => File.Delete(PathOf(id));

    private string PathOf(Guid id) => Path.Combine(folder, $"{id:N}.json");
}
