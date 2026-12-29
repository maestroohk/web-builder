using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using WebBuilder.Core.Common;

namespace WebBuilder.Pdf.Data;

/// <summary>Infers C# types from a JSON sample. List items are merged, so optional fields become nullable.</summary>
public sealed partial class JsonShapeReader
{
    /// <summary>Names the generated files already use, or that every C# object already has.</summary>
    private static readonly string[] ReservedTypes =
        ["DocumentTheme", "DocumentElements", "TextStyle", "PageSizes", "IContainer", "IDocument", "IDocumentContainer", "Color", "Convert", "DateTime"];

    private static readonly HashSet<string> ReservedMembers =
        ["Equals", "GetHashCode", "GetType", "ToString", "MemberwiseClone", "Finalize", "ReferenceEquals"];

    private readonly HashSet<string> _types = [.. ReservedTypes];

    public static DataShape Read(string json, string rootType)
    {
        JsonDocument document;
        try { document = JsonDocument.Parse(json, new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }); }
        catch (JsonException error)
        {
            throw new DataSourceException($"The JSON has a mistake on line {(error.LineNumber ?? 0) + 1}.");
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new DataSourceException("The JSON must be an object. Wrap a list in one, for example { \"items\": [ … ] }.");
            return new JsonShapeReader().ReadObject("model", rootType, [document.RootElement]);
        }
    }

    private DataShape ReadObject(string name, string typeName, IReadOnlyList<JsonElement> samples)
    {
        var properties = samples.SelectMany(sample => sample.EnumerateObject())
            .GroupBy(property => property.Name)
            .ToList();

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var named = properties.Select(group => (
            Json: group.Key,
            Name: Naming.Unique(MemberName(group.Key), names),
            Values: group.Select(property => property.Value).ToList())).ToList();

        var type = CSharpText.Identifier(Naming.Pascal(typeName, "Model"));
        if (names.Contains(type)) type += "Data"; // a class cannot contain a member with its own name
        type = Naming.Unique(type, _types);

        return new(name, DataKind.Object, type, [.. named.Select(property => ReadMember(
            property.Name,
            property.Name.Equals(property.Json, StringComparison.OrdinalIgnoreCase) ? null : property.Json,
            property.Values,
            isMissingSomewhere: property.Values.Count < samples.Count))]);
    }

    private DataShape ReadMember(string name, string? jsonName, List<JsonElement> values, bool isMissingSomewhere)
    {
        var present = values.Where(value => value.ValueKind != JsonValueKind.Null).ToList();
        var nullable = isMissingSomewhere || present.Count < values.Count;
        if (present.Count == 0) return new(name, DataKind.Text, "string", [], IsNullable: true, jsonName);

        if (present.All(value => value.ValueKind == JsonValueKind.Object))
            return ReadObject(name, name, present) with { IsNullable = nullable, JsonName = jsonName };

        if (present.All(value => value.ValueKind == JsonValueKind.Array))
        {
            var items = present.SelectMany(value => value.EnumerateArray()).Where(item => item.ValueKind != JsonValueKind.Null).ToList();
            if (items.Count > 0 && items.All(item => item.ValueKind == JsonValueKind.Object))
                return ReadObject(name, Naming.Singular(name), items) with { Kind = DataKind.List, IsNullable = nullable, JsonName = jsonName };

            var (itemKind, itemType) = items.Count == 0 ? (DataKind.Text, "string") : ValueType(items);
            return new(name, DataKind.List, itemType, [], nullable, jsonName) { ValueItemKind = itemKind };
        }

        var (kind, type) = ValueType(present);
        return new(name, kind, type, [], nullable, jsonName);
    }

    private static (DataKind Kind, string Type) ValueType(IReadOnlyList<JsonElement> values)
    {
        if (values.All(value => value.ValueKind is JsonValueKind.True or JsonValueKind.False)) return (DataKind.Boolean, "bool");
        if (values.All(value => value.ValueKind == JsonValueKind.Number))
        {
            return (DataKind.Number,
                values.All(value => value.TryGetInt32(out _)) ? "int"
                : values.All(value => value.TryGetInt64(out _)) ? "long"
                : values.All(value => value.TryGetDecimal(out _)) ? "decimal"
                : "double");
        }

        return values.All(value => value.ValueKind == JsonValueKind.String && IsDate(value.GetString()!))
            ? (DataKind.Date, "DateTime")
            : (DataKind.Text, "string");
    }

    private static bool IsDate(string text) =>
        IsoDate().IsMatch(text) && DateTime.TryParse(text, CultureInfo.InvariantCulture, out _);

    private static string MemberName(string json)
    {
        var name = Naming.Pascal(json, "Value");
        return ReservedMembers.Contains(name) ? name + "Value" : name;
    }

    [GeneratedRegex(@"\A\d{4}-\d{2}-\d{2}(T\d{2}:\d{2}(:\d{2}(\.\d+)?)?(Z|[+-]\d{2}:\d{2})?)?\z")]
    private static partial Regex IsoDate();
}
