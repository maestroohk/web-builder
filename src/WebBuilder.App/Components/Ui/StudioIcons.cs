using WebBuilder.Core.Sites.Catalog;

namespace WebBuilder.App.Components.Ui;

/// <summary>The studio's own icons, on top of the ones sites can use.</summary>
public static class StudioIcons
{
    private static readonly Dictionary<string, string> Own = new()
    {
        ["undo"] = "M9 14 4 9l5-5M4 9h10a6 6 0 0 1 0 12h-3",
        ["redo"] = "m15 14 5-5-5-5M20 9H10a6 6 0 0 0 0 12h3",
        ["up"] = "m6 15 6-6 6 6",
        ["down"] = "m6 9 6 6 6-6",
        ["eye"] = "M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12ZM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6Z",
        ["eye-off"] = "M4 4l16 16M10 5a10 10 0 0 1 12 7 14 14 0 0 1-3 4M6 7a14 14 0 0 0-4 5s4 7 10 7a9 9 0 0 0 4-1",
        ["copy"] = "M9 9h11v11H9zM5 15H4V4h11v1",
        ["trash"] = "M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13",
        ["desktop"] = "M3 4h18v12H3zM8 20h8M12 16v4",
        ["tablet"] = "M5 3h14v18H5zM11 18h2",
        ["download"] = "M12 4v11M7 10l5 5 5-5M4 20h16",
        ["external"] = "M14 4h6v6M20 4l-9 9M18 14v6H4V6h6",
        ["file"] = "M6 3h8l4 4v14H6zM14 3v4h4",
        ["text"] = "M5 6V4h14v2M12 4v16M9 20h6",
        ["table"] = "M3 5h18v14H3zM3 10h18M3 15h18M9 5v14",
        ["columns"] = "M4 4h7v16H4zM13 4h7v16h-7z",
        ["image"] = "M3 5h18v14H3zM3 16l5-5 5 5 3-3 5 5M15 9h.01",
        ["line"] = "M4 12h16",
        ["space"] = "M4 5h16M4 19h16M12 8v8M9 13l3 3 3-3M9 11l3-3 3 3",
        ["repeat"] = "M4 11V9a3 3 0 0 1 3-3h12l-3-3M20 13v2a3 3 0 0 1-3 3H5l3 3",
        ["panel"] = "M4 5h16v14H4z",
        ["list"] = "M4 6h7M15 6h5M4 12h7M15 12h5M4 18h7M15 18h5",
        ["break"] = "M4 4v5h16V4M4 20v-5h16v5M3 12h2M8 12h3M13 12h3M19 12h2",
    };

    public static string PathOf(string name) =>
        Own.TryGetValue(name, out var path) ? path : IconSet.Paths.GetValueOrDefault(name, "");
}
