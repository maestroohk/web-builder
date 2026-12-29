namespace WebBuilder.Core.Sites.Catalog;

public static class Tones
{
    public static string ClassOf(Tone tone) => tone switch
    {
        Tone.Muted => "tone-muted",
        Tone.Accent => "tone-accent",
        Tone.Inverted => "tone-inverted",
        _ => "",
    };
}
