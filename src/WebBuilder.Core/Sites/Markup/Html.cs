namespace WebBuilder.Core.Sites.Markup;

/// <summary>Short factory methods that keep the section catalog readable.</summary>
public static class Html
{
    public static Element El(string tag, string cls, params Node[] children) => new(tag, cls, children, []);

    public static Element Div(string cls, params Node[] children) => El("div", cls, children);

    /// <summary>The outer element of a section.</summary>
    public static Element Root(string tag, string cls, params Node[] children) => new(tag, cls, children, [], IsRoot: true);

    /// <summary>An element that shows one field and can be edited in place.</summary>
    public static Element Text(string tag, string cls, string field) => new(tag, cls, [new Bind(field)], [], Editable: field);

    /// <summary>Same as <see cref="Text"/>, but left out when the field is empty or hidden.</summary>
    public static When Optional(string tag, string cls, string field) => new(field, Text(tag, cls, field));

    public static Element Link(string cls, string label, string href) => Text("a", cls, label).With("href", href, AttributeKind.Link);

    public static Element With(this Element element, string name, string field, AttributeKind kind = AttributeKind.Text) =>
        element with { Attributes = [.. element.Attributes, new(name, Value.Field(field), kind)] };

    public static Element WithFixed(this Element element, string name, string value) =>
        element with { Attributes = [.. element.Attributes, new(name, Value.Fixed(value))] };

    /// <summary>Uses a component whose props have the same names as the fields passed to it.</summary>
    public static Use Component(string name, params string[] fields) =>
        new(name, [.. fields.Select(field => new Argument(field, Value.Field(field)))]);

    public static Use Component(string name, params (string Prop, string Field)[] map) =>
        new(name, [.. map.Select(pair => new Argument(pair.Prop, Value.Field(pair.Field)))]);

    public static Glyph Icon(string name, string cls) => new(Value.Fixed(name), cls);

    public static Glyph IconField(string field, string cls) => new(Value.Field(field), cls);
}
