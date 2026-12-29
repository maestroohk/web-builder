using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using WebBuilder.Core.Sites;
using WebBuilder.Core.Sites.Catalog;
using WebBuilder.Core.Sites.Export;
using WebBuilder.Core.Sites.Markup;

namespace WebBuilder.App.Components.Sites;

/// <summary>Draws resolved sections. In editing mode it also marks what can be selected.</summary>
public sealed class SiteMarkup : ComponentBase
{
    [Parameter, EditorRequired] public required Site Site { get; set; }
    [Parameter] public bool Editing { get; set; }
    [Parameter] public SiteSelection? Selection { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        foreach (var instance in SectionInstance.Of(Site))
        {
            builder.OpenRegion(0);
            foreach (var node in Resolver.Resolve(instance.Section, instance.Id)) Draw(builder, node, instance.Section);
            builder.CloseRegion();
        }
    }

    private void Draw(RenderTreeBuilder builder, ResolvedNode node, Section section)
    {
        builder.OpenRegion(1);
        switch (node)
        {
            case ResolvedText text:
                builder.AddContent(0, text.Text);
                break;

            case ResolvedIcon icon:
                builder.OpenElement(0, "svg");
                builder.AddAttribute(1, "class", icon.Class);
                builder.AddAttribute(2, "viewBox", "0 0 24 24");
                builder.AddAttribute(3, "fill", "none");
                builder.AddAttribute(4, "stroke", "currentColor");
                builder.AddAttribute(5, "stroke-width", "1.75");
                builder.AddAttribute(6, "stroke-linecap", "round");
                builder.AddAttribute(7, "stroke-linejoin", "round");
                builder.OpenElement(8, "path");
                builder.AddAttribute(9, "d", IconSet.Paths.GetValueOrDefault(icon.Name));
                builder.CloseElement();
                builder.CloseElement();
                break;

            case ResolvedElement element:
                DrawElement(builder, element, section);
                break;
        }

        builder.CloseRegion();
    }

    private void DrawElement(RenderTreeBuilder builder, ResolvedElement element, Section section)
    {
        builder.OpenElement(0, element.Tag);
        if (element.IsRoot) builder.SetKey(section.Id);
        builder.AddAttribute(1, "class", element.Class);
        builder.AddMultipleAttributes(2, element.Attributes.Select(pair => KeyValuePair.Create(pair.Key, (object)pair.Value)));
        if (Editing)
        {
            var selected = Selection?.Section.Id == section.Id;
            if (element.IsRoot)
            {
                builder.AddAttribute(3, "data-section", section.Id);
                builder.AddAttribute(4, "data-selected", selected && Selection!.Path is null);
            }
            else if (element.EditPath is { } path)
            {
                builder.AddAttribute(3, "data-path", path.ToString());
                builder.AddAttribute(4, "data-selected", selected && Selection!.Path == path);
            }
        }

        foreach (var child in element.Children) Draw(builder, child, section);
        builder.CloseElement();
    }
}
