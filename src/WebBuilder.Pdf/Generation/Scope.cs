using WebBuilder.Pdf.Data;

namespace WebBuilder.Pdf.Generation;

/// <summary>A field found in the data, with the C# expression that reads it.</summary>
public sealed record BoundField(string Expression, DataShape Shape, bool IsNullable);

/// <summary>The variables visible at a point in the document: the model, plus one per enclosing loop.</summary>
public sealed record Scope(string Variable, DataShape Shape, Scope? Outer = null)
{
    /// <summary>Refers to the current entry inside a loop over plain values.</summary>
    public const string Self = "this";

    /// <summary>Looks in the innermost loop first, then outwards to the model.</summary>
    public BoundField? Find(string path) => FindHere(path) ?? Outer?.Find(path);

    public IEnumerable<(string Path, DataShape Shape)> Values()
    {
        var own = Shape.Kind == DataKind.Object ? Shape.Values() : [(Self, Shape)];
        return Outer is null ? own : own.Concat(Outer.Values()).DistinctBy(field => field.Path, StringComparer.OrdinalIgnoreCase);
    }

    public IEnumerable<(string Path, DataShape Shape)> Lists()
    {
        var own = Shape.Kind == DataKind.Object ? Shape.Lists() : [];
        return Outer is null ? own : own.Concat(Outer.Lists()).DistinctBy(field => field.Path, StringComparer.OrdinalIgnoreCase);
    }

    private BoundField? FindHere(string path)
    {
        if (path == Self) return Shape.Kind == DataKind.Object ? null : new(Variable, Shape, false);

        var (expression, shape, nullable) = (Variable, Shape, false);
        foreach (var part in path.Split('.'))
        {
            if (shape.Kind != DataKind.Object || shape.Member(part) is not { } member) return null;
            // Once "?." appears, the rest of the chain is skipped on null, so later dots stay plain
            // unless that member can itself be null.
            expression += (!ReferenceEquals(shape, Shape) && shape.IsNullable ? "?." : ".") + member.Name;
            nullable |= member.IsNullable;
            shape = member;
        }

        return new(expression, shape, nullable);
    }
}
