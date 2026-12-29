namespace WebBuilder.Core.Sites.Markup;

/// <summary>
/// A framework-neutral template. The canvas resolves it against real content; the exporters print it
/// as Razor or TSX. Because both read the same tree, the export always matches the canvas.
/// </summary>
public abstract record Node;

/// <param name="Editable">The field whose text this element shows, making it click-to-edit.</param>
/// <param name="IsRoot">True for a section's outer element, which carries its id and tone.</param>
public sealed record Element(
    string Tag,
    string Class,
    IReadOnlyList<Node> Children,
    IReadOnlyList<Attribute> Attributes,
    string? Editable = null,
    bool IsRoot = false) : Node;

public sealed record Attribute(string Name, Value Value, AttributeKind Kind = AttributeKind.Text);

public enum AttributeKind
{
    Text,
    Link,
    Image,

    /// <summary>Present when the flag is on, absent otherwise. Pairs with Tailwind's <c>data-*</c> variants.</summary>
    Flag,
}

/// <summary>Fixed text.</summary>
public sealed record Literal(string Text) : Node;

/// <summary>The text of a field. <see cref="Fields.Self"/> is the current entry of a lines field.</summary>
public sealed record Bind(string Field) : Node;

/// <summary>Repeats the body for every entry of a list or lines field.</summary>
public sealed record Each(string List, Node Body) : Node;

/// <summary>Shows one branch depending on whether a field has a value.</summary>
public sealed record When(string Field, Node Then, Node? Else = null) : Node;

/// <summary>Places a shared component.</summary>
public sealed record Use(string Component, IReadOnlyList<Argument> Arguments) : Node;

public sealed record Argument(string Prop, Value Value);

/// <summary>An SVG icon from <see cref="Catalog.IconSet"/>.</summary>
public sealed record Glyph(Value Name, string Class) : Node;

/// <summary>Either a reference to a field or a fixed value.</summary>
public readonly record struct Value(string Text, bool IsField)
{
    public static Value Field(string name) => new(name, true);
    public static Value Fixed(string text) => new(text, false);
}
