namespace WebBuilder.Pdf.Model;

public sealed record PdfStarter(string Name, string Description, Func<PdfTemplate> Create);

/// <summary>Complete starting points for a new document.</summary>
public static class PdfTemplates
{
    public static readonly IReadOnlyList<PdfStarter> All =
    [
        new("Invoice", "Customer details, a line-item table and totals.", Invoice),
        new("Statement", "Landscape report with key figures and a long table.", Statement),
        new("Letter", "A one-page letter with a letterhead.", Letter),
        new("Blank document", "An empty A4 page. Connect your object and begin.", () => new PdfTemplate()),
    ];

    private static PdfTemplate Invoice() => new()
    {
        Name = "Invoice",
        Data = new()
        {
            TypeName = "Invoice",
            SampleJson = """
                {
                  "number": "INV-1042",
                  "issuedOn": "2026-01-14",
                  "dueOn": "2026-02-13",
                  "seller": { "name": "Northwind Ltd", "address": "Plot 14, Lugard Avenue, Entebbe", "email": "billing@northwind.example" },
                  "customer": { "name": "Halden Interiors", "address": "22 Harbour Road, Mombasa", "email": "accounts@halden.example" },
                  "lines": [
                    { "description": "Oak desk, 140 cm", "quantity": 4, "unitPrice": 320.00, "total": 1280.00 },
                    { "description": "Task chair", "quantity": 4, "unitPrice": 185.50, "total": 742.00 },
                    { "description": "Desk lamp", "quantity": 6, "unitPrice": 42.25, "total": 253.50 },
                    { "description": "Delivery and assembly", "quantity": 1, "unitPrice": 150.00, "total": 150.00 }
                  ],
                  "subtotal": 2425.50,
                  "tax": 436.59,
                  "total": 2862.09,
                  "note": "Payment by bank transfer within 30 days."
                }
                """,
        },
        Header =
        [
            Columns(2, 1,
                [Text("{Seller.Name}", 20, bold: true, color: BlockColor.Accent), Text("{Seller.Address}", color: BlockColor.Muted), Text("{Seller.Email}", color: BlockColor.Muted)],
                [Text("Invoice {Number}", 14, bold: true, align: Align.Right), Text("Issued {IssuedOn:d MMM yyyy}", align: Align.Right, color: BlockColor.Muted), Text("Due {DueOn:d MMM yyyy}", align: Align.Right, color: BlockColor.Muted)]),
        ],
        Content =
        [
            new PanelBlock { Name = "Billed to", Blocks = [Text("Billed to", 9, color: BlockColor.Muted), Text("{Customer.Name}", 12, bold: true), Text("{Customer.Address}"), Text("{Customer.Email}")] },
            new TableBlock
            {
                List = "Lines",
                Columns =
                [
                    new() { Header = "Description", Text = "{Description}", Width = 5 },
                    new() { Header = "Qty", Text = "{Quantity}", Align = Align.Right },
                    new() { Header = "Unit price", Text = "{UnitPrice:N2}", Width = 2, Align = Align.Right },
                    new() { Header = "Total", Text = "{Total:N2}", Width = 2, Align = Align.Right },
                ],
            },
            Columns(3, 2, [],
            [
                new DetailsBlock
                {
                    Items =
                    [
                        new() { Label = "Subtotal", Text = "{Subtotal:N2}" },
                        new() { Label = "Tax", Text = "{Tax:N2}" },
                        new() { Label = "Total due", Text = "{Total:N2}", Strong = true },
                    ],
                },
            ], "Totals"),
            new TextBlock { Text = "{Note}", VisibleWhen = "Note", Format = new() { Color = BlockColor.Muted } },
        ],
        Footer = [new PageNumberBlock()],
    };

    private static PdfTemplate Statement() => new()
    {
        Name = "Account statement",
        Page = new() { Landscape = true, Accent = "#2563eb" },
        Data = new()
        {
            TypeName = "AccountStatement",
            SampleJson = $$"""
                {
                  "holder": "Amara Nkunda",
                  "account": "0042 1187 553",
                  "from": "2026-01-01",
                  "to": "2026-01-31",
                  "opening": 5210.40,
                  "closing": 6893.90,
                  "movements": [
                {{string.Join(",\n", Enumerable.Range(1, 30).Select(day => FormattableString.Invariant(
                    $"    {{ \"date\": \"2026-01-{day:00}\", \"description\": \"{(day % 3 == 0 ? "Transfer from Halden" : "Card payment, Fresh Market")}\", \"amount\": {(day % 3 == 0 ? 240.75m : -36.20m)}, \"balance\": {5210.40m + (day / 3 * 240.75m) - ((day - (day / 3)) * 36.20m)} }}")))}}
                  ]
                }
                """,
        },
        Header = [Columns(1, 1, [Text("Account statement", 20, bold: true)], [Text("{From:d MMM} – {To:d MMM yyyy}", 12, align: Align.Right, color: BlockColor.Muted)]), new LineBlock { Color = BlockColor.Accent, Thickness = 2 }],
        Content =
        [
            new RowBlock
            {
                Name = "Key figures",
                Columns =
                [
                    Figure("Holder", "{Holder}"), Figure("Account", "{Account}"),
                    Figure("Opening balance", "{Opening:N2}"), Figure("Closing balance", "{Closing:N2}"),
                ],
            },
            new TableBlock
            {
                List = "Movements",
                Columns =
                [
                    new() { Header = "Date", Text = "{Date:d MMM}", Width = 2 },
                    new() { Header = "Description", Text = "{Description}", Width = 6 },
                    new() { Header = "Amount", Text = "{Amount:N2}", Width = 2, Align = Align.Right },
                    new() { Header = "Balance", Text = "{Balance:N2}", Width = 2, Align = Align.Right },
                ],
            },
        ],
        Footer = [new PageNumberBlock()],
    };

    private static PdfTemplate Letter() => new()
    {
        Name = "Letter",
        Page = new() { Margin = 64, FontSize = 11, Accent = "#7c3aed", Spacing = 16 },
        Data = new()
        {
            TypeName = "Letter",
            SampleJson = """
                {
                  "sender": { "name": "Mbira Labs", "address": "7 Mill Lane, Kigali" },
                  "recipient": "Tom Reyes",
                  "date": "2026-01-14",
                  "subject": "Your place on the spring programme",
                  "paragraphs": [
                    "We are glad to offer you a place on the spring programme, starting on 2 March.",
                    "Please confirm by the end of the month. The enclosed schedule lists the workshops and the rooms.",
                    "If you need help with travel, reply to this letter and we will arrange it."
                  ],
                  "signedBy": "Lena Fischer"
                }
                """,
        },
        Header = [Text("{Sender.Name}", 18, bold: true, color: BlockColor.Accent), Text("{Sender.Address}", 9, color: BlockColor.Muted)],
        Content =
        [
            new SpaceBlock { Height = 24 },
            Text("{Date:d MMMM yyyy}", color: BlockColor.Muted),
            Text("Dear {Recipient},"),
            Text("{Subject}", 13, bold: true),
            new RepeatBlock { List = "Paragraphs", Gap = 12, Blocks = [Text("{this}")] },
            new SpaceBlock(),
            Text("Kind regards,"),
            Text("{SignedBy}", bold: true),
        ],
    };

    private static RowColumn Figure(string label, string value) => new()
    {
        Blocks = [new PanelBlock { Blocks = [Text(label, 9, color: BlockColor.Muted), Text(value, 14, bold: true)] }],
    };

    private static RowBlock Columns(int left, int right, List<Block> first, List<Block> second, string? name = null) =>
        new() { Name = name, Columns = [new() { Width = left, Blocks = first }, new() { Width = right, Blocks = second }] };

    private static TextBlock Text(string text, int? size = null, bool bold = false, BlockColor color = BlockColor.Ink, Align align = Align.Left) =>
        new() { Text = text, Format = new() { Size = size, Bold = bold, Color = color, Align = align } };
}
