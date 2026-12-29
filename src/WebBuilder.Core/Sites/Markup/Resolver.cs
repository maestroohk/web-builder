using WebBuilder.Core.Sites.Catalog;

namespace WebBuilder.Core.Sites.Markup;

/// <summary>A template with its content filled in, ready to be drawn.</summary>
public abstract record ResolvedNode;

/// <param name="EditPath">Set when the element shows an editable field.</param>
public sealed record ResolvedElement(
    string Tag,
    string Class,
    IReadOnlyList<KeyValuePair<string, string>> Attributes,
    IReadOnlyList<ResolvedNode> Children,
    FieldPath? EditPath,
    bool IsRoot) : ResolvedNode;

public sealed record ResolvedText(string Text) : ResolvedNode;

public sealed record ResolvedIcon(string Name, string Class) : ResolvedNode;

/// <summary>Fills a section's template with its content.</summary>
public sealed class Resolver
{
    private readonly Section _section;

    private Resolver(Section section) => _section = section;

    public static IReadOnlyList<ResolvedNode> Resolve(Section section, string id)
    {
        if (SectionCatalog.Find(section.Type) is not { } definition) return [];

        var resolver = new Resolver(section);
        return [.. resolver.Walk(definition.Template, resolver.ContentScope(section.Content), id)];
    }

    private IEnumerable<ResolvedNode> Walk(Node node, Scope scope, string id) => node switch
    {
        Element element => [ResolveElement(element, scope, id)],
        Literal literal => [new ResolvedText(literal.Text)],
        Bind bind => [new ResolvedText(scope.Lookup(bind.Field).Text)],
        Glyph glyph => [new ResolvedIcon(scope.Read(glyph.Name), glyph.Class)],
        Each each => scope.Entries(each.List).SelectMany(entry => Walk(each.Body, entry, id)),
        When choice => Walk(choice, scope, id),
        Use use => Walk(ComponentCatalog.Get(use.Component).Template, ComponentScope(use, scope), id),
        _ => throw new NotSupportedException(node.GetType().Name),
    };

    private IEnumerable<ResolvedNode> Walk(When choice, Scope scope, string id)
    {
        var value = scope.Lookup(choice.Field).Text;
        var branch = value.Length > 0 && value != "false" ? choice.Then : choice.Else;
        return branch is null ? [] : Walk(branch, scope, id);
    }

    private ResolvedElement ResolveElement(Element element, Scope scope, string id)
    {
        var path = element.Editable is { } field ? scope.Lookup(field).Path : null;
        var style = path is { } editable ? _section.StyleOf(editable.StyleKey).Classes : "";
        var tone = element.IsRoot ? Tones.ClassOf(_section.Tone) : "";

        var attributes = new List<KeyValuePair<string, string>>();
        if (element.IsRoot) attributes.Add(new("id", id));
        foreach (var attribute in element.Attributes)
        {
            var value = scope.Read(attribute.Value);
            if (attribute.Kind == AttributeKind.Flag && !Fields.IsOn(value)) continue;
            attributes.Add(new(attribute.Name, attribute.Kind switch
            {
                AttributeKind.Link => SafeUrl.Link(value),
                AttributeKind.Image => SafeUrl.Image(value),
                AttributeKind.Flag => "",
                _ => value,
            }));
        }

        return new(
            element.Tag,
            string.Join(' ', new[] { tone, element.Class, style }.Where(part => part.Length > 0)),
            attributes,
            [.. element.Children.SelectMany(child => Walk(child, scope, id))],
            path,
            element.IsRoot);
    }

    private Scope ContentScope(ContentNode content, string? list = null, int index = 0)
    {
        return new(Lookup, Entries);

        Binding Lookup(string field)
        {
            var path = new FieldPath(field, list, index);
            return new(_section.IsFieldHidden(path.StyleKey) ? "" : content[field], path);
        }

        IEnumerable<Scope> Entries(string name) => content.Lists.TryGetValue(name, out var items)
            ? items.Select((item, i) => ContentScope(item, name, i))
            : LineScopes(Lookup(name).Text);
    }

    private static Scope ComponentScope(Use use, Scope outer)
    {
        var arguments = use.Arguments.ToDictionary(argument => argument.Prop, argument => argument.Value);
        return new(Lookup, name => LineScopes(Lookup(name).Text));

        Binding Lookup(string prop) =>
            !arguments.TryGetValue(prop, out var value) ? new("", null)
            : value.IsField ? outer.Lookup(value.Text)
            : new(value.Text, null);
    }

    private static IEnumerable<Scope> LineScopes(string lines) =>
        Fields.SplitLines(lines).Select(line => new Scope(_ => new(line, null), _ => []));

    private readonly record struct Binding(string Text, FieldPath? Path);

    private sealed record Scope(Func<string, Binding> Lookup, Func<string, IEnumerable<Scope>> Entries)
    {
        public string Read(Value value) => value.IsField ? Lookup(value.Text).Text : value.Text;
    }
}
