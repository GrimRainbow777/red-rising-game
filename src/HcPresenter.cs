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
    /// <summary>Where the eyes are, as a part of the height of the picture. No two of them are painted alike, but a camera looks everybody in the eyes at the same height.</summary>
    static float Eyes(string key) => key switch { "flamma" => .275f, "pell" => .281f, "amarant" => .288f, "table4" or "table3" => .295f, "lorne" => .300f, "throne" => .304f, "helm" => .363f, _ => .291f };
    /// <summary>By how much a picture of this height has to be lower.</summary>
    public static float Level(string key, float high) => (.291f - Eyes(key)) * high;
    /// <summary>The figure for a key of Broadcast.Who, without any ground behind it, or null while it is being read and for a key that has no face.</summary>
    public static Texture2D? Presenter(string key, int width) => Exists(key) ? Portrait.Cutout(key) : null;
    public static bool Exists(string key) => key != "" && Portrait.HasCutout(key);
    /// <summary>
    /// Draws them where there is no shader that could do it: in the streets, on the small HC, and when the Rising breaks in. As everywhere else both sides melt into the picture, and so does the lower end, if they do not stand on a plate.
    /// </summary>
    public static void Paint(CanvasItem on, Texture2D t, Rect2 at, Color tint, float melt = 0)
    {
        ReadOnlySpan<float> xs = [0, .05f, .11f, .89f, .95f, 1], ys = [0, 1 - melt, 1]; Color A(int x, int y) => tint with { A = tint.A * (x is 0 or 5 ? 0 : x is 1 or 4 ? .5f : 1) * (y == 2 && melt > 0 ? 0 : 1) };
        for (int y = 0; y < (melt > 0 ? 2 : 1); y++) for (int x = 0; x < 5; x++) { Vector2 a = new(xs[x], ys[y]), b = new(xs[x + 1], melt > 0 ? ys[y + 1] : 1); on.DrawPolygon([at.Position + a * at.Size, at.Position + new Vector2(b.X, a.Y) * at.Size, at.Position + b * at.Size, at.Position + new Vector2(a.X, b.Y) * at.Size], [A(x, y), A(x + 1, y), A(x + 1, y + 1), A(x, y + 1)], [a, new(b.X, a.Y), b, new(a.X, b.Y)], t); }
    }
}
