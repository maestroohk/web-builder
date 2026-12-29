using WebBuilder.Core.Sites.Markup;

namespace WebBuilder.Core.Sites.Catalog;

/// <summary>A kind of section: its editable fields, its markup and its starter content.</summary>
public sealed record SectionDefinition(
    string Key,
    string Name,
    string Category,
    IReadOnlyList<Field> Fields,
    Node Template,
    Func<ContentNode> Starter)
{
    public Field? Field(string styleKey) => styleKey.Split('.') is [var list, var item]
        ? Fields.FirstOrDefault(field => field.Name == list)?.Items?.FirstOrDefault(field => field.Name == item)
        : Fields.FirstOrDefault(field => field.Name == styleKey);

    public Section Create(Tone tone = Tone.Default) => new() { Type = Key, Tone = tone, Content = Starter() };
}
