using Godot;

namespace RedRising;

/// <summary>
/// Those who stand in front of the pictures of the HC, cut out along their outline: assets/people/speaker_*.webp. They are read in the background, so that nobody waits for a face.
/// </summary>
public static class HcPresenter
{
    /// <summary>The picture is this much wider than high, with the head in the middle, room above it for tall hair, and the shoulders whole.</summary>
    public const float Aspect = 784f / 768;
    /// <summary>Those who sit around the Evening Table: a Gold, a Copper, a White and a Green. Everybody else speaks alone.</summary>
    public static readonly string[] Table = ["table1", "table2", "table3", "table4"];
    /// <summary>The figure for a key of Broadcast.Who, without any ground behind it, or null while it is being read and for a key that has no face.</summary>
    public static Texture2D? Presenter(string key, int width) => Exists(key) ? Portrait.Cutout(key) : null;
    public static bool Exists(string key) => key != "" && Portrait.HasCutout(key);
}
