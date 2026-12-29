using WebBuilder.Core.Common;
using WebBuilder.Core.Sites.Markup;
using Attribute = WebBuilder.Core.Sites.Markup.Attribute;

namespace WebBuilder.Core.Sites.Export;

/// <summary>Walks a template and prints it. Subclasses supply only what differs between Razor and TSX.</summary>
public abstract class MarkupPrinter(ExportPlan plan, CodeWriter code)
{
    private const int MaxTagLength = 110;

    private readonly HashSet<string> _used = [];

    /// <summary>Names of the shared components printed so far.</summary>
    public IReadOnlySet<string> UsedComponents => _used;

    protected CodeWriter Code => code;

    public void Print(Node node, Owner owner)
    {
        switch (node)
        {
            case Element element: PrintElement(element, owner); break;
            case Use use: PrintUse(use, owner); break;
            case Glyph glyph: PrintGlyph(glyph, owner); break;
            case When choice: PrintWhen(choice, owner); break;
            case Each each: PrintEach(each, owner.Enter(each.List), Expression(each.List, owner)); break;
            default: code.Line(Inline(node, owner)); break;
        }
    }

    /// <summary>An expression that reads a field, for example <c>item.Title</c>.</summary>
    protected abstract string Expression(string field, Owner owner);

    protected abstract string Interpolate(string expression);

    protected abstract string EscapeText(string text);

    /// <summary>A class attribute made of fixed classes plus parameters that may add more.</summary>
    protected abstract string ClassAttribute(string name, string classes, IReadOnlyList<string> parameters);

    protected abstract string BoundAttribute(string name, string expression, AttributeKind kind);

    protected abstract string PropName(string name);

    protected abstract string HtmlClassName { get; }

    protected abstract void PrintWhen(When choice, Owner owner);

    protected abstract void PrintEach(Each each, Owner inner, string list);

    protected virtual IEnumerable<string> ExtraAttributes(Node node, Owner owner) => [];

    protected string Argument(string prop, Value value, Owner owner) => value.IsField
        ? BoundAttribute(PropName(prop), Expression(value.Text, owner), AttributeKind.Text)
        : $"{PropName(prop)}=\"{EscapeText(value.Text)}\"";

    private void PrintElement(Element element, Owner owner)
    {
        var parameters = new List<string>();
        if (element.IsRoot) parameters.Add("Tone");
        if (element.Editable is { } field && plan.IsStyled(owner.Name, owner.StyleKey(field)))
            parameters.Add(ExportPlan.ClassParameter(owner.StyleKey(field)));

        var attributes = new List<string>(ExtraAttributes(element, owner));
        if (element.IsRoot) attributes.Add(BoundAttribute("id", PropName("Id"), AttributeKind.Text));
        if (element.Class.Length > 0 || parameters.Count > 0)
            attributes.Add(ClassAttribute(HtmlClassName, element.Class, parameters));
        attributes.AddRange(element.Attributes.Select(attribute => Print(attribute, owner)));

        var open = string.Join(' ', attributes.Prepend("<" + element.Tag));
        if (element.Children.Count == 0)
            code.Line(element.Tag == "img" ? open + " />" : $"{open}></{element.Tag}>");
        else if (element.Children.All(child => child is Bind or Literal))
            code.Line($"{open}>{string.Concat(element.Children.Select(child => Inline(child, owner)))}</{element.Tag}>");
        else
        {
            code.Line(open + ">");
            using (code.Indent($"</{element.Tag}>"))
            {
                foreach (var child in element.Children) Print(child, owner);
            }
        }
    }

    private void PrintGlyph(Glyph glyph, Owner owner)
    {
        _used.Add("Icon");
        code.Line($"<Icon {Argument("Name", glyph.Name, owner)} {ClassAttribute("Class", glyph.Class, [])} />");
    }

    private void PrintUse(Use use, Owner owner)
    {
        _used.Add(use.Component);
        var parts = new List<string> { "<" + use.Component };
        parts.AddRange(ExtraAttributes(use, owner));
        foreach (var argument in use.Arguments)
        {
            parts.Add(Argument(argument.Prop, argument.Value, owner));
            if (!argument.Value.IsField) continue;

            var styleKey = owner.StyleKey(argument.Value.Text);
            if (plan.IsStyled(owner.Name, styleKey))
            {
                parts.Add(BoundAttribute(
                    PropName(ExportPlan.ClassParameter(argument.Prop)),
                    PropName(ExportPlan.ClassParameter(styleKey)),
                    AttributeKind.Text));
            }
        }

        PrintTag(parts, " />");
    }

    /// <summary>One line when it fits; otherwise one attribute per line.</summary>
    protected void PrintTag(IReadOnlyList<string> parts, string end)
    {
        var line = string.Join(' ', parts) + end;
        if (line.Length <= MaxTagLength || parts.Count < 4)
        {
            code.Line(line);
            return;
        }

        code.Line(parts[0]);
        using (code.Indent())
        {
            for (var i = 1; i < parts.Count; i++) code.Line(i == parts.Count - 1 ? parts[i] + end : parts[i]);
        }
    }

    private string Print(Attribute attribute, Owner owner) => attribute.Value.IsField
        ? BoundAttribute(attribute.Name, Expression(attribute.Value.Text, owner), attribute.Kind)
        : $"{attribute.Name}=\"{EscapeText(attribute.Value.Text)}\"";

    private string Inline(Node node, Owner owner) => node switch
    {
        Bind bind => Interpolate(Expression(bind.Field, owner)),
        Literal literal => EscapeText(literal.Text),
        _ => throw new NotSupportedException(node.GetType().Name),
    };
}
