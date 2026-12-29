namespace WebBuilder.Pdf.Data;

public enum DataKind { Text, Number, Date, Boolean, Binary, Object, List }

/// <summary>A field of the connected object, together with everything beneath it.</summary>
/// <param name="TypeName">C# type without the nullable mark. For lists, the type of one item.</param>
/// <param name="Members">Fields of an object, or of one item when this is a list of objects.</param>
/// <param name="JsonName">Set when the JSON name differs from the C# name by more than letter case.</param>
public sealed record DataShape(
    string Name,
    DataKind Kind,
    string TypeName,
    IReadOnlyList<DataShape> Members,
    bool IsNullable = false,
    string? JsonName = null)
{
    /// <summary>True for lists of plain values such as <c>List&lt;string&gt;</c>.</summary>
    public DataKind? ValueItemKind { get; init; }

    /// <summary>Set for enums, which print as text but are not strings in your code.</summary>
    public IReadOnlyList<string>? EnumNames { get; init; }

    /// <summary>True when an expression for this field has the C# type string.</summary>
    public bool IsString => TypeName == "string" && EnumNames is null;

    public DataShape? Member(string name) =>
        Members.FirstOrDefault(member => member.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>One entry of this list, as its own shape.</summary>
    public DataShape Item => this with { Kind = ValueItemKind ?? DataKind.Object, IsNullable = false };

    /// <summary>The placeholder format that suits this kind of value.</summary>
    public string? DefaultFormat => Kind switch
    {
        DataKind.Number when TypeName is "decimal" or "double" or "float" => "N2",
        DataKind.Date => "d MMM yyyy",
        _ => null,
    };

    /// <summary>Paths of every plain value reachable without entering a list.</summary>
    public IEnumerable<(string Path, DataShape Shape)> Values(string prefix = "") => Members.SelectMany(member =>
        member.Kind switch
        {
            DataKind.List => [],
            DataKind.Object => member.Values(prefix + member.Name + "."),
            _ => [(prefix + member.Name, member)],
        });

    /// <summary>Paths of every list reachable without entering another list.</summary>
    public IEnumerable<(string Path, DataShape Shape)> Lists(string prefix = "") => Members.SelectMany(member =>
        member.Kind switch
        {
            DataKind.List => [(prefix + member.Name, member)],
            DataKind.Object => member.Lists(prefix + member.Name + "."),
            _ => Enumerable.Empty<(string, DataShape)>(),
        });
}

/// <summary>The connected object could not be understood. The message is written for the user.</summary>
public sealed class DataSourceException(string message) : Exception(message);
