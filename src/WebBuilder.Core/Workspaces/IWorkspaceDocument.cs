namespace WebBuilder.Core.Workspaces;

/// <summary>Anything that can be listed, edited with undo, and saved.</summary>
public interface IWorkspaceDocument
{
    Guid Id { get; set; }
    string Name { get; set; }
    DateTimeOffset UpdatedAt { get; set; }
}
