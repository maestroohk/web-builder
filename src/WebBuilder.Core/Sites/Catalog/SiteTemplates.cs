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

        new("Portfolio", "Selected work, numbers and contact details for one person.", () => Build("Maya Okello", "Journal",
            ("SplitHero", Tone.Default), ("Gallery", Tone.Default), ("Stats", Tone.Muted), ("Testimonials", Tone.Default),
            ("Contact", Tone.Inverted), ("Footer", Tone.Default))),

        new("Link page", "A profile and a short list of links for a social bio.", () => Build("Bar Bakehouse", "Terracotta",
            ("Profile", Tone.Default), ("Links", Tone.Default), ("Footer", Tone.Default))),

        new("Blank", "An empty page. Add sections one at a time.", () => new Site()),
    ];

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
