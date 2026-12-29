using WebBuilder.Core.Sites;
using WebBuilder.Core.Workspaces;

namespace WebBuilder.App.Components.Sites;

/// <summary>What is selected on the canvas: a section, and optionally one text element in it.</summary>
public sealed record SiteSelection(Section Section, FieldPath? Path)
{
    public static string Key(Guid section, FieldPath? path = null) => $"{section}|{path}";

    public static SiteSelection? Of(EditorSession<Site> session)
    {
        if (session.Selection?.Split('|') is not [var id, var path]) return null;
        if (!Guid.TryParse(id, out var sectionId) || session.Document.Find(sectionId) is not { } section) return null;
        return new(section, FieldPath.TryParse(path, out var parsed) ? parsed : null);
    }
}
