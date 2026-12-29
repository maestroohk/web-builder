using WebBuilder.Core.Common;
using WebBuilder.Pdf.Data;

namespace WebBuilder.Pdf.Generation;

/// <summary>Writes the classes that hold the document's data.</summary>
internal static class ModelWriter
{
    public static IEnumerable<string> TypeNames(DataShape root) => Types(root).Select(type => type.TypeName);

    public static string Write(DataShape root, string ns)
    {
        var types = Types(root).ToList();
        var members = types.SelectMany(type => type.Members).ToList();

        var code = new CodeWriter();
        if (members.Any(member => member.Kind == DataKind.Date || member.ValueItemKind == DataKind.Date || member.TypeName == "Guid")) code.Line("using System;");
        if (members.Any(member => member.Kind == DataKind.List)) code.Line("using System.Collections.Generic;");
        if (members.Any(member => member.JsonName is not null)) code.Line("using System.Text.Json.Serialization;");
        if (code.ToString().Trim().Length > 0) code.Line();
        code.Line($"namespace {ns};");

        foreach (var type in types)
        {
            code.Line();
            using (code.Block($"public sealed class {type.TypeName}"))
            {
                foreach (var member in type.Members)
                {
                    if (member.JsonName is { } json) code.Line($"[JsonPropertyName({CSharpText.Literal(json)})]");
                    code.Line($"public {TypeOf(member)} {member.Name} {{ get; init; }}{DefaultOf(member)}");
                }
            }
        }

        return code.ToString();
    }

    private static IEnumerable<DataShape> Types(DataShape shape) => shape.Members
        .Where(member => member.Kind is DataKind.Object || member is { Kind: DataKind.List, ValueItemKind: null })
        .SelectMany(Types)
        .Prepend(shape)
        .DistinctBy(type => type.TypeName);

    private static string TypeOf(DataShape member) =>
        (member.Kind == DataKind.List ? $"IReadOnlyList<{member.TypeName}>" : member.TypeName) + (member.IsNullable ? "?" : "");

    private static string DefaultOf(DataShape member) => member switch
    {
        { IsNullable: true } => "",
        { Kind: DataKind.List } or { Kind: DataKind.Binary } => " = [];",
        { Kind: DataKind.Object } => " = new();",
        { TypeName: "string" } => " = \"\";",
        _ => "",
    };
}
