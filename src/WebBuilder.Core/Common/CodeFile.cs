namespace WebBuilder.Core.Common;

/// <summary>A generated file, with a path relative to the folder it will be dropped into.</summary>
public sealed record CodeFile(string Path, string Content)
{
    public string Name => System.IO.Path.GetFileName(Path);
}
