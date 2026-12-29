using System.Text.Json;
using System.Text.Json.Nodes;

namespace WebBuilder.Pdf.Data;

/// <summary>Invents readable sample values for pasted classes, so the preview has something to show.</summary>
public static class SampleBuilder
{
    private const int ListLength = 3;

    private static readonly (string Hint, string[] Values)[] TextHints =
    [
        ("email", ["amara@halden.example", "tom@kestrel.example", "lena@fieldnote.example"]),
        ("phone", ["+256 700 000 001", "+256 700 000 002", "+256 700 000 003"]),
        ("address", ["Plot 14, Lugard Avenue", "22 Harbour Road", "7 Mill Lane"]),
        ("city", ["Entebbe", "Mombasa", "Kigali"]),
        ("country", ["Uganda", "Kenya", "Rwanda"]),
        ("currency", ["USD", "USD", "USD"]),
        ("number", ["A-1042", "A-1043", "A-1044"]),
        ("code", ["KT-210", "KT-315", "KT-420"]),
        ("status", ["Open", "Paid", "Overdue"]),
        ("description", ["Oak desk, 140 cm", "Task chair", "Desk lamp"]),
        ("note", ["Thank you for your order."]),
        ("name", ["Amara Nkunda", "Tom Reyes", "Lena Fischer"]),
    ];

    public static string Create(DataShape root) =>
        ObjectOf(root, 0).ToJsonString(new JsonSerializerOptions { WriteIndented = true });

    private static JsonObject ObjectOf(DataShape shape, int index) =>
        new(shape.Members.Select(member => KeyValuePair.Create(member.Name, ValueOf(member, index))));

    private static JsonNode? ValueOf(DataShape shape, int index) => shape.Kind switch
    {
        DataKind.Object => ObjectOf(shape, index),
        DataKind.List => new JsonArray([.. Enumerable.Range(0, ListLength).Select(i => ValueOf(shape.Item, i))]),
        DataKind.Boolean => index % 2 == 0,
        DataKind.Number => shape.TypeName is "decimal" or "double" or "float" ? 120.5m + (index * 45.25m) : index + 1,
        DataKind.Date => DateOf(shape, index),
        DataKind.Binary => null,
        _ => TextOf(shape, index),
    };

    private static string DateOf(DataShape shape, int index)
    {
        var date = new DateTime(2026, 1, 14, 9, 30, 0, DateTimeKind.Utc).AddDays(index * 7);
        return date.ToString(shape.TypeName == "DateOnly" ? "yyyy-MM-dd" : "yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string TextOf(DataShape shape, int index)
    {
        if (shape.EnumNames is { Count: > 0 } names) return names[index % names.Count];
        if (shape.TypeName == "Guid") return $"00000000-0000-0000-0000-{index + 1:D12}";
        if (shape.TypeName == "char") return "A";
        foreach (var (hint, values) in TextHints)
        {
            if (shape.Name.Contains(hint, StringComparison.OrdinalIgnoreCase)) return values[index % values.Length];
        }

        return $"{shape.Name} {index + 1}";
    }
}
