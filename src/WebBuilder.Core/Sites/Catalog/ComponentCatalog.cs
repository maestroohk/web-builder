using WebBuilder.Core.Sites.Markup;
using static WebBuilder.Core.Sites.Markup.Fields;
using static WebBuilder.Core.Sites.Markup.Html;

namespace WebBuilder.Core.Sites.Catalog;

public sealed record ComponentDefinition(string Name, IReadOnlyList<Field> Props, Node Template);

/// <summary>Small building blocks that sections share, exported once as reusable components.</summary>
public static class ComponentCatalog
{
    private const string ButtonBase =
        "inline-flex items-center justify-center rounded-button px-5 py-3 text-sm font-semibold transition";

    private static readonly Dictionary<string, ComponentDefinition> Components = new ComponentDefinition[]
    {
        new("PrimaryButton", [Text("Label"), Url("Href")],
            Link($"{ButtonBase} bg-accent text-on-accent hover:opacity-90", "Label", "Href")),

        new("SecondaryButton", [Text("Label"), Url("Href")],
            Link($"{ButtonBase} border border-line text-ink hover:bg-surface", "Label", "Href")),

        new("SectionHeading", [OptionalText("Eyebrow"), Text("Title"), OptionalLongText("Lead")],
            El("header", "max-w-2xl",
                Optional("p", "mb-3 text-sm font-semibold text-accent-ink", "Eyebrow"),
                Text("h2", "text-3xl text-balance md:text-5xl", "Title"),
                Optional("p", "mt-4 text-lg text-pretty text-muted", "Lead"))),

        new("Visual", [Image("Image"), Text("Alt")],
            new When("Image",
                El("img", "size-full object-cover").With("src", "Image", AttributeKind.Image).With("alt", "Alt"),
                Div("visual size-full"))),

        new("FeatureCard", [Icon("Icon"), Text("Title"), LongText("Text")],
            El("article", "flex flex-col gap-3 rounded-theme border border-line bg-page p-6",
                IconField("Icon", "size-6 text-accent-ink"),
                Text("h3", "mt-2 text-xl", "Title"),
                Text("p", "text-muted", "Text"))),

        new("WorkCard", [Image("Image"), Text("Title"), LongText("Text"), OptionalText("Meta"), Url("Href")],
            El("a", "group block",
                Div("aspect-4/3 overflow-hidden rounded-theme border border-line",
                    Component("Visual", ("Image", "Image"), ("Alt", "Title"))),
                Div("mt-4 flex items-baseline justify-between gap-4",
                    Text("h3", "text-xl group-hover:underline", "Title"),
                    Optional("span", "shrink-0 text-sm text-muted", "Meta")),
                Text("p", "mt-1 text-muted", "Text")).With("href", "Href", AttributeKind.Link)),

        new("QuoteCard", [LongText("Quote"), Text("Name"), OptionalText("Role")],
            El("figure", "flex flex-col justify-between gap-8 rounded-theme bg-surface p-7",
                Text("blockquote", "text-lg text-pretty", "Quote"),
                El("figcaption", "text-sm",
                    Text("strong", "block font-semibold", "Name"),
                    Optional("span", "text-muted", "Role")))),

        new("PriceCard",
            [
                Text("Name"), Text("Price"), OptionalText("Period"), LongText("Text"), Lines("Features"),
                Text("CtaLabel"), Url("CtaHref"), Flag("Featured"),
            ],
            El("article",
                "flex flex-col gap-6 rounded-theme border border-line bg-page p-7 data-featured:border-2 data-featured:border-accent",
                Div("",
                    Text("h3", "text-xl", "Name"),
                    Text("p", "mt-1 text-muted", "Text")),
                El("p", "flex items-baseline gap-2",
                    Text("span", "font-heading text-5xl", "Price"),
                    Optional("span", "text-sm text-muted", "Period")),
                El("ul", "grow space-y-2 text-sm", new Each("Features",
                    El("li", "flex items-start gap-2",
                        Html.Icon("check", "mt-0.5 size-4 shrink-0 text-accent-ink"),
                        El("span", "", new Bind(Self))))),
                Component("PrimaryButton", ("Label", "CtaLabel"), ("Href", "CtaHref")))
            .With("data-featured", "Featured", AttributeKind.Flag)),
    }.ToDictionary(component => component.Name);

    public static IEnumerable<ComponentDefinition> All => Components.Values;

    public static ComponentDefinition Get(string name) => Components[name];
}
