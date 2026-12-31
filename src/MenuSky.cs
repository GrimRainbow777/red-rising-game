using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The sheet between the planet and the words of the menu. It turns the world to silver, and on the title page the pyramid of the fourteen Colors stands on a line
/// that runs through the whole window. When its two sides meet at the tip, the sun comes up behind it. Of all the Colors only the lowest layer shows its own.
/// The drawing makes itself once, when the game starts.
/// </summary>
public partial class MenuSky : ColorRect
{
    readonly ShaderMaterial look = MapArt.Material("menu"); float silver = 1, glass, night = 1; Vector3 sun = MapGeo.Sun; Tween? tween; static bool drawn;
    /// <summary>The sun just behind the edge of the world, and long before that.</summary>
    static readonly Vector3 Rises = new Vector3(0, .97f, -.17f).Normalized(), Waits = new Vector3(0, .62f, -.80f).Normalized();
    /// <summary>The planet behind this sheet, which follows the sun.</summary>
    public MapStage? Map;
    /// <summary>How far the drawing is, from 0 to 1. The letters of the title follow the line.</summary>
    public float Drawn { get; private set; }
    public event Action? Moved;

#if DEBUG
    /// <summary>The next title page makes its drawing once more.</summary>
    public static void Again4Test() => drawn = false;
#endif
    readonly Control signs = new();
    public MenuSky() { this.Add(signs).Fill().Quiet().Draw += Sigils; signs.TextureFilter = TextureFilterEnum.LinearWithMipmaps; this.Quiet(); Material = look; Resized += Lay; }
    /// <summary>The height of the line on which the pyramid stands. The title lies below it.</summary>
    public static float Base(Vector2 size) => Mathf.Round(size.Y * .590f);
    /// <summary>Where the sides of the pyramid meet. The edge of the world runs through this point.</summary>
    public static float Tip(Vector2 size) => Mathf.Round(size.Y * .098f);
    static float High(Vector2 size) => Base(size) - Tip(size);

    Voice? dawn;
    /// <summary>Changes from one page to the next: whether the pyramid stands before the world, how much of the color of the world is gone, and how dark its far side is.</summary>
    public void Turn(bool pyramid, float gray, float dark)
    {
        tween?.Kill(); tween = CreateTween(); float s = silver, g = glass, n = night; var from = sun; var to = pyramid ? Rises : MapGeo.Sun;
        if (pyramid && !drawn) { dawn = Sfx.Play("title_dawn", wait: .25f); TreeExiting += () => dawn?.Stop(.4f); (glass, silver, night, Drawn) = (1, gray, dark, 0); tween.TweenInterval(.25); tween.TweenMethod(Callable.From<float>(t => { Drawn = t; Tell(); }), 0f, 1f, Length); Tell(); }
        else { dawn?.Stop(.4f); Drawn = 1; tween.TweenMethod(Callable.From<float>(t => { (silver, glass, night, sun) = (Mathf.Lerp(s, gray, t), Mathf.Lerp(g, pyramid ? 1 : 0, t), Mathf.Lerp(n, dark, t), from.Lerp(to, t).Normalized()); Tell(); }), 0f, 1f, .45f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic); }
        drawn = true;
    }
    /// <summary>A part of the drawing: it begins at from and is done at to.</summary>
    float Part(float from, float to) { float t = Math.Clamp((Drawn - from) / (to - from), 0, 1); return t * t * (3 - 2 * t); }
    public float Line => Part(0, .30f);
    const float Length = 4.2f, Meet = .46f;
    void Tell()
    {
        // The light breaks through at the tip, falls down the pyramid and wakes the coal at its foot.
        float since = (Drawn - Meet) * Length; if (Drawn < 1) sun = Waits.Slerp(Rises, Part(Meet - .03f, Meet + .36f));
        foreach (var (k, v) in new[] { ("silver", silver), ("glass", glass), ("night", night), ("line", Line), ("edge", Part(.20f, Meet)), ("dawn", Part(Meet - .01f, Meet + .10f)), ("flash", since > 0 && Drawn < 1 ? Math.Min(1, since * 9) * MathF.Exp(-since * 2.6f) : 0), ("cells", Part(Meet, .74f)), ("red", Part(.62f, .90f)) }) look.SetShaderParameter(k, v);
        if (Map != null) Map.Sun = sun;
        signs.QueueRedraw(); Moved?.Invoke();
    }
    /// <summary>Where the planet stands, so that its far side can lie in the dark.</summary>
    public Rect2 Ball { set { look.SetShaderParameter("ball", new Vector3(value.GetCenter().X, value.GetCenter().Y, value.Size.X * Globe)); Lay(); } }
    /// <summary>The radius of the globe as a share of the square that it is given.</summary>
    public const float Globe = .464f;
    void Lay() { look.SetShaderParameter("size", Size); look.SetShaderParameter("apex", new Vector2(Size.X / 2, Tip(Size))); look.SetShaderParameter("high", High(Size)); look.SetShaderParameter("blood", new Color("e4331f")); Tell(); }

    /// <summary>The middle of the cell of each Color, counted in layers from the apex and in halves of a triangle from the axis.</summary>
    static readonly (string Sigil, float X, float Y)[] cells = [("gold", 0, .67f), ("silver", -1, 1.67f), ("white", 0, 1.36f), ("copper", 1, 1.67f), ("blue", -2, 2.67f), ("yellow", -1, 2.36f), ("green", 0, 2.67f), ("violet", 1, 2.36f), ("orange", 2, 2.67f), ("gray", 0, 3.5f), ("brown", -2.9f, 4.5f), ("obsidian", 0, 4.5f), ("pink", 2.9f, 4.5f), ("red", 0, 5.5f)];
    void Sigils()
    {
        // One layer after the other, from the tip down. The Golds are dark, because they stand in the light.
        float h = High(Size) / 6, k = h * .57735f, s = Mathf.Round(h * .37f), top = Tip(Size);
        foreach (var (sigil, x, y) in cells) { float shown = Part(Meet + .04f * y, Meet + .16f + .04f * y) * glass; if (shown > 0) signs.DrawTextureRect(Ui.Icon(sigil), new Rect2(Mathf.Round(Size.X / 2 + x * k - s / 2), Mathf.Round(top + y * h - s / 2), s, s), false, new(sigil == "gold" ? Ui.Onyx : Colors.White, shown)); }
    }
}
