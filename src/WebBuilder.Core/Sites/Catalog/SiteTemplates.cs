using static WebBuilder.Core.Sites.Catalog.Content;

namespace WebBuilder.Core.Sites.Catalog;

public sealed record SiteTemplate(string Name, string Description, Func<Site> Create);

/// <summary>Complete starting points for a new site.</summary>
public static class SiteTemplates
{
    public static readonly IReadOnlyList<SiteTemplate> All =
    [
        new("Product landing", "Hero, features, pricing and questions for a software product.", () => Build("Northwind", "Fresh",
            ("Navbar", Tone.Default), ("Hero", Tone.Default), ("Logos", Tone.Default), ("Bento", Tone.Default),
            ("Features", Tone.Muted), ("Steps", Tone.Default), ("Testimonials", Tone.Default), ("Pricing", Tone.Muted),
            ("Faq", Tone.Default), ("Cta", Tone.Accent), ("Footer", Tone.Default))),

        new("Portfolio", "Selected work, numbers and contact details for one person.", Portfolio),

        new("Link page", "A profile and a short list of links for a social bio.", () => Build("Bar Bakehouse", "Terracotta",
            ("Profile", Tone.Default), ("Links", Tone.Default), ("Footer", Tone.Default))),

        new("Blank", "An empty page. Add sections one at a time.", () => new Site()),
    ];

    /// <summary>The section samples describe a product, so a personal site brings its own numbers and quotes.</summary>
    private static Site Portfolio()
    {
        var site = Build("Maya Okello", "Journal",
            ("SplitHero", Tone.Default), ("Gallery", Tone.Default), ("Stats", Tone.Muted), ("Testimonials", Tone.Default),
            ("Contact", Tone.Inverted), ("Footer", Tone.Default));

        Content("Stats").With("Items", Rows("Value Label",
            ["10", "years building for the web"], ["24", "products shipped"], ["1.4 s", "typical load time on 3G"], ["AA", "accessibility, as a minimum"]));

        var quotes = Content("Testimonials");
        quotes["Title"] = "What clients say";
        quotes.With("Items", Rows("Quote Name Role",
            ["Maya rebuilt our checkout without stopping a single release.", "Amara Nkunda", "Product lead, Halden"],
            ["The design system is still the first thing we show new engineers.", "Tom Reyes", "Head of engineering, Kestrel"],
            ["Clear estimates, and work that arrives when it was promised.", "Lena Fischer", "Founder, Fieldnote"]));
        return site;

        ContentNode Content(string type) => site.Sections.First(section => section.Type == type).Content;
    }

    private static Site Build(string name, string look, params (string Key, Tone Tone)[] sections)
    {
        var site = new Site
        {
            Name = name,
            Theme = ThemeOptions.Looks.First(option => option.Name == look).Theme.Copy(),
            Sections = [.. sections.Select(section => SectionCatalog.Find(section.Key)!.Create(section.Tone))],
        };

        foreach (var section in site.Sections.Where(section => section.Content.Values.ContainsKey("Brand")))
            section.Content["Brand"] = name;
        foreach (var footer in site.Sections.Where(section => section.Type == "Footer"))
            footer.Content["Note"] = $"© {DateTime.UtcNow.Year} {name}";
        return site;
    }
}
