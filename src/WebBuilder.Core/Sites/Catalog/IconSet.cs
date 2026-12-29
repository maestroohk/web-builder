namespace WebBuilder.Core.Sites.Catalog;

/// <summary>24×24 stroke icons, stored as the "d" attribute of a single path.</summary>
public static class IconSet
{
    public static readonly IReadOnlyDictionary<string, string> Paths = new SortedDictionary<string, string>(StringComparer.Ordinal)
    {
        ["arrow"] = "M5 12h14M13 6l6 6-6 6",
        ["bolt"] = "M13 2 4 14h7l-1 8 9-12h-7l1-8Z",
        ["box"] = "M12 3 4 7v10l8 4 8-4V7l-8-4ZM4 7l8 4 8-4M12 11v10",
        ["calendar"] = "M4 6h16v14H4zM4 10h16M8 3v4M16 3v4",
        ["chart"] = "M4 20V4M4 20h16M8 16v-4M12 16V8M16 16v-6",
        ["check"] = "m5 12 5 5 9-10",
        ["clock"] = "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18ZM12 7v5l3 2",
        ["code"] = "m8 7-5 5 5 5M16 7l5 5-5 5M14 4l-4 16",
        ["globe"] = "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18ZM3 12h18M12 3c3 3 3 15 0 18M12 3c-3 3-3 15 0 18",
        ["heart"] = "M12 20S4 15 4 9a4 4 0 0 1 8-1 4 4 0 0 1 8 1c0 6-8 11-8 11Z",
        ["layers"] = "m12 3 9 5-9 5-9-5 9-5ZM3 13l9 5 9-5",
        ["lock"] = "M6 11h12v9H6zM9 11V7a3 3 0 0 1 6 0v4",
        ["mail"] = "M3 6h18v12H3zM3 7l9 6 9-6",
        ["menu"] = "M4 7h16M4 12h16M4 17h16",
        ["phone"] = "M7 3h10v18H7zM11 18h2",
        ["plus"] = "M12 5v14M5 12h14",
        ["shield"] = "M12 3 5 6v5c0 5 3 8 7 10 4-2 7-5 7-10V6l-7-3ZM9 12l2 2 4-4",
        ["spark"] = "M12 3v6M12 15v6M3 12h6M15 12h6M6 6l3 3M15 15l3 3M18 6l-3 3M9 15l-3 3",
        ["star"] = "m12 3 2.7 5.8 6.3.8-4.6 4.3 1.2 6.2L12 17l-5.6 3.1 1.2-6.2L3 9.6l6.3-.8L12 3Z",
        ["users"] = "M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8ZM2 21c0-4 3-6 7-6s7 2 7 6M16 3a4 4 0 0 1 0 8M18 15c3 1 4 3 4 6",
    };
}
