using WebBuilder.Core.Sites.Markup;
using static WebBuilder.Core.Sites.Catalog.Content;
using static WebBuilder.Core.Sites.Markup.Fields;
using static WebBuilder.Core.Sites.Markup.Html;

namespace WebBuilder.Core.Sites.Catalog;

/// <summary>Every section the builder offers. Adding an entry here adds it to the editor and to both exports.</summary>
public static class SectionCatalog
{
    private const string Band = "bg-page px-6 py-20 text-ink md:py-28";
    private const string Container = "mx-auto max-w-6xl";

    private static readonly Field[] Heading = [OptionalText("Eyebrow"), Text("Title"), OptionalLongText("Lead")];
    private static readonly Field[] PrimaryAction = [Text("CtaLabel") with { Label = "Button text" }, Url("CtaHref") with { Label = "Button link" }];
    private static readonly Field[] Actions = [.. PrimaryAction, OptionalText("SecondLabel") with { Label = "Second button text" }, Url("SecondHref") with { Label = "Second button link" }];

    private static readonly Node HeadingNode = Component("SectionHeading", "Eyebrow", "Title", "Lead");
    private static readonly Node PrimaryNode = Component("PrimaryButton", ("Label", "CtaLabel"), ("Href", "CtaHref"));
    private static readonly Node SecondNode =
        new When("SecondLabel", Component("SecondaryButton", ("Label", "SecondLabel"), ("Href", "SecondHref")));

    public static readonly IReadOnlyList<SectionDefinition> All =
    [
        new("Navbar", "Navigation bar", "Top",
            [Text("Brand"), List("Links", Text("Label"), Url("Href") with { Label = "Link" }), .. PrimaryAction],
            Root("header", "border-b border-line bg-page px-6 text-ink",
                Div($"{Container} flex h-18 items-center justify-between gap-6",
                    Text("strong", "font-heading text-lg", "Brand"),
                    El("nav", "hidden gap-7 text-sm text-muted md:flex",
                        new Each("Links", Link("hover:text-ink", "Label", "Href"))),
                    Div("hidden md:block", PrimaryNode),
                    El("details", "relative md:hidden",
                        El("summary", "grid size-10 cursor-pointer list-none place-items-center", Html.Icon("menu", "size-6"))
                            .WithFixed("aria-label", "Menu"),
                        El("nav", "absolute right-0 z-10 flex w-56 flex-col gap-1 rounded-theme border border-line bg-page p-3 shadow-lg",
                            new Each("Links", Link("rounded-button px-3 py-2 hover:bg-surface", "Label", "Href")))))),
            () => Of(("Brand", "Northwind"), ("CtaLabel", "Get started"), ("CtaHref", "#contact"))
                .With("Links", Rows("Label Href", ["Features", "#features"], ["Pricing", "#pricing"], ["Questions", "#faq"]))),

        new("Hero", "Hero, centred", "Top",
            [OptionalText("Eyebrow"), Text("Title"), LongText("Lead"), .. Actions],
            Root("section", "bg-page px-6 py-24 text-center text-ink md:py-36",
                Div("mx-auto flex max-w-4xl flex-col items-center gap-7",
                    Optional("p", "rounded-full border border-line px-4 py-1.5 text-sm text-muted", "Eyebrow"),
                    Text("h1", "text-5xl text-balance md:text-7xl", "Title"),
                    Text("p", "max-w-2xl text-lg text-pretty text-muted md:text-xl", "Lead"),
                    Div("flex flex-wrap justify-center gap-3", PrimaryNode, SecondNode))),
            () => Of(("Eyebrow", "Now with team workspaces"), ("Title", "Close the month in an afternoon"),
                ("Lead", "Northwind matches your bank lines to invoices, flags what is missing, and hands your accountant a clean file."),
                ("CtaLabel", "Start free"), ("CtaHref", "#pricing"), ("SecondLabel", "See how it works"), ("SecondHref", "#steps"))),

        new("SplitHero", "Hero with image", "Top",
            [OptionalText("Eyebrow"), Text("Title"), LongText("Lead"), .. Actions, Image("Image")],
            Root("section", "bg-page px-6 py-16 text-ink md:py-24",
                Div($"{Container} grid items-center gap-12 lg:grid-cols-2",
                    Div("flex flex-col items-start gap-6",
                        Optional("p", "text-sm font-semibold text-accent-ink", "Eyebrow"),
                        Text("h1", "text-5xl text-balance md:text-6xl", "Title"),
                        Text("p", "max-w-xl text-lg text-pretty text-muted", "Lead"),
                        Div("flex flex-wrap gap-3", PrimaryNode, SecondNode)),
                    Div("aspect-4/3 overflow-hidden rounded-theme border border-line",
                        Component("Visual", ("Image", "Image"), ("Alt", "Title"))))),
            () => Of(("Eyebrow", "Frontend engineer, Kampala"), ("Title", "I build fast, accessible interfaces"),
                ("Lead", "Ten years of design systems, dashboards and checkout flows for teams that ship every week."),
                ("CtaLabel", "Get in touch"), ("CtaHref", "#contact"), ("SecondLabel", "Selected work"), ("SecondHref", "#gallery"), ("Image", ""))),

        new("Profile", "Profile header", "Top",
            [Image("Image"), Text("Title"), LongText("Lead")],
            Root("section", "bg-page px-6 pt-20 pb-8 text-center text-ink",
                Div("mx-auto flex max-w-md flex-col items-center gap-4",
                    Div("size-24 overflow-hidden rounded-full", Component("Visual", ("Image", "Image"), ("Alt", "Title"))),
                    Text("h1", "text-3xl", "Title"),
                    Text("p", "text-pretty text-muted", "Lead"))),
            () => Of(("Image", ""), ("Title", "Bar Bakehouse"), ("Lead", "Sourdough, rye and Saturday cardamom buns. Baked in Entebbe, gone by noon."))),

        new("Logos", "Client names", "Proof",
            [Text("Title"), List("Names", Text("Name"))],
            Root("section", "bg-page px-6 py-12 text-ink",
                Div($"{Container} flex flex-col items-center gap-7",
                    Text("p", "text-sm text-muted", "Title"),
                    El("ul", "flex flex-wrap justify-center gap-x-12 gap-y-5",
                        new Each("Names", Text("li", "font-heading text-xl text-muted", "Name"))))),
            () => Of(("Title", "Finance teams that switched this year"))
                .With("Names", Rows("Name", ["Halden"], ["Orbit Foods"], ["Kestrel"], ["Mbira Labs"], ["Fieldnote"]))),

        new("Features", "Feature cards", "Content",
            [.. Heading, List("Items", Icon("Icon"), Text("Title"), LongText("Text"))],
            Root("section", Band,
                Div(Container, HeadingNode,
                    Div("mt-12 grid gap-5 md:grid-cols-2 lg:grid-cols-3",
                        new Each("Items", Component("FeatureCard", "Icon", "Title", "Text"))))),
            () => Of(("Eyebrow", "Features"), ("Title", "The dull parts, handled"), ("Lead", "Connect a bank account once. The rest runs in the background."))
                .With("Items", Rows("Icon Title Text",
                    ["bolt", "Instant matching", "Bank lines pair with invoices by amount, date and reference."],
                    ["shield", "Approval trail", "Every change records who made it, when, and what it was before."],
                    ["chart", "Live cash view", "See what is due this week without opening a spreadsheet."],
                    ["users", "Accountant access", "Invite your accountant at no cost, with read-only by default."],
                    ["globe", "Multi-currency", "Book in shillings, report in euros, at the day's rate."],
                    ["lock", "Your data, exportable", "Download everything as CSV whenever you like."]))),

        new("Bento", "Bento grid", "Content",
            [.. Heading, Text("LeadTitle"), LongText("LeadText"), Image("Image"), List("Items", Icon("Icon"), Text("Title"), LongText("Text"))],
            Root("section", Band,
                Div(Container, HeadingNode,
                    Div("mt-12 grid gap-5 lg:grid-cols-3",
                        El("article", "flex flex-col overflow-hidden rounded-theme bg-surface lg:col-span-2 lg:row-span-2",
                            Div("p-8",
                                Text("h3", "text-2xl", "LeadTitle"),
                                Text("p", "mt-2 max-w-lg text-muted", "LeadText")),
                            Div("min-h-64 grow", Component("Visual", ("Image", "Image"), ("Alt", "LeadTitle")))),
                        new Each("Items", Component("FeatureCard", "Icon", "Title", "Text"))))),
            () => Of(("Eyebrow", ""), ("Title", "One place for the whole cycle"), ("Lead", ""),
                    ("LeadTitle", "A ledger that explains itself"), ("LeadText", "Open any figure to see the documents behind it."), ("Image", ""))
                .With("Items", Rows("Icon Title Text",
                    ["clock", "Closes on time", "Reminders go out before the deadline, not after."],
                    ["layers", "Works with your stack", "Two-way sync with the tools you already pay for."]))),

        new("Stats", "Key numbers", "Proof",
            [List("Items", Text("Value"), Text("Label"))],
            Root("section", "bg-page px-6 py-16 text-ink",
                El("dl", $"{Container} grid gap-10 sm:grid-cols-2 lg:grid-cols-4",
                    new Each("Items", Div("flex flex-col-reverse gap-2 border-t border-line pt-5",
                        Text("dt", "text-muted", "Label"),
                        Text("dd", "font-heading text-5xl", "Value"))))),
            () => new ContentNode().With("Items", Rows("Value Label",
                ["4.2 h", "average monthly close"], ["1,900", "teams on Northwind"], ["99.98%", "uptime in 2026"], ["31", "currencies supported"]))),

        new("Steps", "Numbered steps", "Content",
            [.. Heading, List("Items", Text("Title"), LongText("Text"))],
            Root("section", Band,
                Div($"{Container} grid gap-12 lg:grid-cols-2", HeadingNode,
                    El("ol", "steps",
                        new Each("Items", El("li", "border-t border-line py-7 pl-14",
                            Text("h3", "text-xl", "Title"),
                            Text("p", "mt-2 text-muted", "Text")))))),
            () => Of(("Eyebrow", "How it works"), ("Title", "Set up before lunch"), ("Lead", "No migration project and no consultants."))
                .With("Items", Rows("Title Text",
                    ["Connect your bank", "Read-only access, revocable at any time."],
                    ["Import open invoices", "Drop in a CSV or sync from your current tool."],
                    ["Review the matches", "Approve in bulk, fix the few that need a person."]))),

        new("Gallery", "Work gallery", "Content",
            [.. Heading, List("Items", Image("Image"), Text("Title"), LongText("Text"), OptionalText("Meta"), Url("Href") with { Label = "Link" })],
            Root("section", Band,
                Div(Container, HeadingNode,
                    Div("mt-12 grid gap-x-8 gap-y-14 md:grid-cols-2",
                        new Each("Items", Component("WorkCard", "Image", "Title", "Text", "Meta", "Href"))))),
            () => Of(("Eyebrow", ""), ("Title", "Selected work"), ("Lead", ""))
                .With("Items", Rows("Image Title Text Meta Href",
                    ["", "Checkout rebuild", "Cut load time from 3.1 s to 1.4 s for a grocery chain.", "2026", "#"],
                    ["", "Atlas design system", "One component library shared by six product teams.", "2025", "#"],
                    ["", "Clinic scheduler", "Booking that works on a slow phone connection.", "2025", "#"],
                    ["", "Transit map", "Live routes for 140 stops, usable by screen reader.", "2024", "#"]))),

        new("Testimonials", "Testimonials", "Proof",
            [.. Heading, List("Items", LongText("Quote"), Text("Name"), OptionalText("Role"))],
            Root("section", Band,
                Div(Container, HeadingNode,
                    Div("mt-12 grid gap-5 md:grid-cols-2 lg:grid-cols-3",
                        new Each("Items", Component("QuoteCard", "Quote", "Name", "Role"))))),
            () => Of(("Eyebrow", ""), ("Title", "What customers say"), ("Lead", ""))
                .With("Items", Rows("Quote Name Role",
                    ["We used to close on the ninth. Now it is the second, and nobody works the weekend.", "Amara Nkunda", "Finance lead, Halden"],
                    ["The approval trail settled our last audit in one call.", "Tom Reyes", "Controller, Kestrel"],
                    ["I stopped keeping a shadow spreadsheet. That says enough.", "Lena Fischer", "Founder, Fieldnote"]))),

        new("Pricing", "Pricing plans", "Convert",
            [
                .. Heading,
                List("Plans", Text("Name"), Text("Price"), OptionalText("Period"), LongText("Text"), Lines("Features"),
                    Text("CtaLabel") with { Label = "Button text" }, Url("CtaHref") with { Label = "Button link" }, Flag("Featured")),
            ],
            Root("section", Band,
                Div(Container, HeadingNode,
                    Div("mt-12 grid items-stretch gap-5 lg:grid-cols-3",
                        new Each("Plans", Component("PriceCard", "Name", "Price", "Period", "Text", "Features", "CtaLabel", "CtaHref", "Featured"))))),
            () => Of(("Eyebrow", "Pricing"), ("Title", "Pay for the company, not the seat"), ("Lead", "Every plan includes unlimited users."))
                .With("Plans", Rows("Name Price Period Text Features CtaLabel CtaHref Featured",
                    ["Starter", "$0", "forever", "For a first set of books.", "1 bank account\n50 matches a month\nCSV export", "Start free", "#", "false"],
                    ["Growth", "$49", "per month", "For teams closing monthly.", "10 bank accounts\nUnlimited matches\nApproval trail", "Try 14 days", "#", "true"],
                    ["Group", "$190", "per month", "For several entities.", "Unlimited accounts\nConsolidated reports\nPriority support", "Talk to us", "#", "false"]))),

        new("Faq", "Questions", "Content",
            [.. Heading, List("Items", Text("Question"), LongText("Answer"))],
            Root("section", Band,
                Div($"{Container} grid gap-12 lg:grid-cols-2", HeadingNode,
                    Div("border-t border-line",
                        new Each("Items", El("details", "group border-b border-line",
                            El("summary", "flex cursor-pointer list-none items-center justify-between gap-6 py-5",
                                Text("span", "text-lg font-medium", "Question"),
                                Html.Icon("plus", "size-5 shrink-0 text-muted transition group-open:rotate-45")),
                            Text("p", "max-w-prose pb-6 text-muted", "Answer")))))),
            () => Of(("Eyebrow", ""), ("Title", "Before you ask"), ("Lead", "Anything else? Write to hello@northwind.example."))
                .With("Items", Rows("Question Answer",
                    ["Can I leave at any time?", "Yes. Export everything as CSV, then cancel from the billing page."],
                    ["Do you move money?", "No. Bank access is read-only."],
                    ["Where is my data kept?", "In the region you choose when you sign up."]))),

        new("Cta", "Call to action", "Convert",
            [Text("Title"), OptionalLongText("Lead"), .. Actions],
            Root("section", "bg-page px-6 py-20 text-ink md:py-28",
                Div($"{Container} flex flex-col items-start justify-between gap-8 lg:flex-row lg:items-end",
                    Div("max-w-2xl",
                        Text("h2", "text-4xl text-balance md:text-6xl", "Title"),
                        Optional("p", "mt-4 text-lg text-muted", "Lead")),
                    Div("flex shrink-0 flex-wrap gap-3", PrimaryNode, SecondNode))),
            () => Of(("Title", "Make next month the easy one"), ("Lead", "Free until you connect a second bank account."),
                ("CtaLabel", "Start free"), ("CtaHref", "#"), ("SecondLabel", ""), ("SecondHref", "#"))),

        new("Links", "Link list", "Convert",
            [List("Items", Text("Label"), OptionalText("Note"), Url("Href") with { Label = "Link" })],
            Root("section", "bg-page px-6 py-6 text-ink",
                El("nav", "mx-auto flex max-w-md flex-col gap-3",
                    new Each("Items", El("a", "flex items-center justify-between gap-4 rounded-theme border border-line px-5 py-4 transition hover:bg-surface",
                        El("span", "",
                            Text("strong", "block font-semibold", "Label"),
                            Optional("span", "text-sm text-muted", "Note")),
                        Html.Icon("arrow", "size-5 shrink-0 text-accent-ink")).With("href", "Href", AttributeKind.Link)))),
            () => new ContentNode().With("Items", Rows("Label Note Href",
                ["Order for Saturday", "Closes Thursday at 18:00", "#"], ["This week's menu", "", "#"], ["Find the shop", "Plot 14, Lugard Avenue", "#"], ["Baking classes", "Next one on 24 January", "#"]))),

        new("Contact", "Contact details", "Convert",
            [.. Heading, List("Items", Icon("Icon"), Text("Label"), Text("Value"), Url("Href") with { Label = "Link" })],
            Root("section", Band,
                Div($"{Container} grid gap-12 lg:grid-cols-2", HeadingNode,
                    El("ul", "border-t border-line",
                        new Each("Items", El("li", "flex items-center gap-5 border-b border-line py-5",
                            IconField("Icon", "size-5 shrink-0 text-accent-ink"),
                            Text("span", "w-24 text-sm text-muted", "Label"),
                            Link("font-medium hover:underline", "Value", "Href")))))),
            () => Of(("Eyebrow", ""), ("Title", "Tell me about the project"), ("Lead", "I reply within two working days."))
                .With("Items", Rows("Icon Label Value Href",
                    ["mail", "Email", "hello@studio.example", "mailto:hello@studio.example"],
                    ["phone", "Phone", "+256 700 000 000", "tel:+256700000000"],
                    ["calendar", "Calls", "Book 20 minutes", "#"]))),

        new("Footer", "Footer", "Bottom",
            [Text("Brand"), OptionalText("Note"), List("Links", Text("Label"), Url("Href") with { Label = "Link" })],
            Root("footer", "border-t border-line bg-page px-6 py-10 text-ink",
                Div($"{Container} flex flex-col justify-between gap-6 text-sm md:flex-row md:items-center",
                    Div("flex flex-wrap items-baseline gap-4",
                        Text("strong", "font-heading text-base", "Brand"),
                        Optional("span", "text-muted", "Note")),
                    El("nav", "flex flex-wrap gap-6 text-muted", new Each("Links", Link("hover:text-ink", "Label", "Href"))))),
            () => Of(("Brand", "Northwind"), ("Note", "© 2026 Northwind Ltd"))
                .With("Links", Rows("Label Href", ["Privacy", "#"], ["Terms", "#"], ["Status", "#"]))),
    ];

    private static readonly Dictionary<string, SectionDefinition> ByKey = All.ToDictionary(definition => definition.Key);

    public static SectionDefinition? Find(string key) => ByKey.GetValueOrDefault(key);
}
