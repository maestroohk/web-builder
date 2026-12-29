using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace WebBuilder.Pdf.Data;

/// <summary>
/// Reads fields from pasted C# classes, records and enums. The code is parsed, never compiled or run.
/// </summary>
public sealed class CSharpShapeReader
{
    private const int MaxDepth = 8;

    private static readonly Dictionary<string, DataKind> Values = new()
    {
        ["string"] = DataKind.Text, ["String"] = DataKind.Text, ["char"] = DataKind.Text, ["Guid"] = DataKind.Text,
        ["int"] = DataKind.Number, ["long"] = DataKind.Number, ["short"] = DataKind.Number, ["byte"] = DataKind.Number,
        ["decimal"] = DataKind.Number, ["double"] = DataKind.Number, ["float"] = DataKind.Number,
        ["bool"] = DataKind.Boolean,
        ["DateTime"] = DataKind.Date, ["DateTimeOffset"] = DataKind.Date, ["DateOnly"] = DataKind.Date,
        ["byte[]"] = DataKind.Binary,
    };

    private static readonly HashSet<string> Lists =
        ["List", "IList", "IReadOnlyList", "ICollection", "IReadOnlyCollection", "IEnumerable", "Collection", "ObservableCollection"];

    private readonly Dictionary<string, TypeDeclarationSyntax> _types;
    private readonly Dictionary<string, string[]> _enums;

    private CSharpShapeReader(SyntaxNode root)
    {
        _types = root.DescendantNodes().OfType<TypeDeclarationSyntax>()
            .Where(type => type is not InterfaceDeclarationSyntax)
            .DistinctBy(type => type.Identifier.Text)
            .ToDictionary(type => type.Identifier.Text);
        _enums = root.DescendantNodes().OfType<EnumDeclarationSyntax>()
            .DistinctBy(type => type.Identifier.Text)
            .ToDictionary(type => type.Identifier.Text, type => type.Members.Select(member => member.Identifier.Text).ToArray());
    }

    /// <summary>The type to start from: the requested one, or the one that leads to the most others.</summary>
    public static DataShape Read(string code, string? rootType)
    {
        var tree = CSharpSyntaxTree.ParseText(code);
        if (tree.GetDiagnostics().FirstOrDefault(issue => issue.Severity == DiagnosticSeverity.Error) is { } error)
            throw new DataSourceException($"Line {error.Location.GetLineSpan().StartLinePosition.Line + 1}: {error.GetMessage()}");

        var reader = new CSharpShapeReader(tree.GetRoot());
        if (reader._types.Count == 0) throw new DataSourceException("No class or record was found in the code.");

        var root = rootType is not null && reader._types.TryGetValue(rootType, out var requested) ? requested : reader.FindRoot();
        return new("model", DataKind.Object, root.Identifier.Text, reader.Members(root, [root.Identifier.Text]));
    }

    /// <summary>Names of the types that could be the root, for the editor's drop-down.</summary>
    public static IReadOnlyList<string> TypeNames(string code) =>
        [.. new CSharpShapeReader(CSharpSyntaxTree.ParseText(code).GetRoot())._types.Keys];

    public static string? NamespaceOf(string code) => CSharpSyntaxTree.ParseText(code).GetRoot()
        .DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault()?.Name.ToString();

    /// <summary>The type that leads to the most others. Classes that point back at each other are no problem.</summary>
    private TypeDeclarationSyntax FindRoot() => _types.Values.MaxBy(type => Reachable(type, []).Count)!;

    private HashSet<string> Reachable(TypeDeclarationSyntax type, HashSet<string> seen)
    {
        if (!seen.Add(type.Identifier.Text)) return seen;
        var referenced = Properties(type)
            .SelectMany(property => property.Type.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
            .Select(name => _types.GetValueOrDefault(name.Identifier.Text))
            .OfType<TypeDeclarationSyntax>();
        foreach (var next in referenced) Reachable(next, seen);
        return seen;
    }

    private DataShape[] Members(TypeDeclarationSyntax type, HashSet<string> path) =>
        [.. Properties(type).Select(property => ReadType(property.Name, property.Type, path)).OfType<DataShape>()];

    private static IEnumerable<(string Name, TypeSyntax Type)> Properties(TypeDeclarationSyntax type)
    {
        var positional = type is RecordDeclarationSyntax { ParameterList: { } parameters }
            ? parameters.Parameters.Where(parameter => parameter.Type is not null).Select(parameter => (parameter.Identifier.Text, parameter.Type!))
            : [];
        var declared = type.Members.OfType<PropertyDeclarationSyntax>()
            .Where(property => property.Modifiers.Any(SyntaxKind.PublicKeyword) && !property.Modifiers.Any(SyntaxKind.StaticKeyword))
            .Select(property => (property.Identifier.Text, property.Type));
        return positional.Concat(declared).DistinctBy(property => property.Item1);
    }

    /// <summary>Returns null for types a document cannot show, such as dictionaries, and for circular references.</summary>
    private DataShape? ReadType(string name, TypeSyntax syntax, HashSet<string> path)
    {
        var nullable = false;
        if (syntax is NullableTypeSyntax wrapper) (syntax, nullable) = (wrapper.ElementType, true);
        if (syntax is QualifiedNameSyntax qualified) syntax = qualified.Right;

        var typeName = syntax.ToString();
        if (Values.TryGetValue(typeName, out var kind)) return new(name, kind, typeName == "String" ? "string" : typeName, [], nullable);
        if (_enums.TryGetValue(typeName, out var names)) return new(name, DataKind.Text, "string", [], nullable) { EnumNames = names };

        var itemType = syntax switch
        {
            ArrayTypeSyntax array => array.ElementType,
            GenericNameSyntax { TypeArgumentList.Arguments.Count: 1 } generic when Lists.Contains(generic.Identifier.Text) =>
                generic.TypeArgumentList.Arguments[0],
            _ => null,
        };
        if (itemType is not null)
        {
            if (ReadType(name, itemType, path) is not { Kind: not DataKind.List } item) return null;
            return item with { Kind = DataKind.List, IsNullable = nullable, ValueItemKind = item.Kind == DataKind.Object ? null : item.Kind };
        }

        if (!_types.TryGetValue(typeName, out var type) || path.Contains(typeName) || path.Count >= MaxDepth) return null;
        return new(name, DataKind.Object, typeName, Members(type, [.. path, typeName]), nullable);
    }
}
