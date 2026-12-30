using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The sheet between the planet and the words of the menu. It turns the world to silver, and on the title page the pyramid of the fourteen Colors stands on a line
/// that runs through the whole window. Of all the Colors only the lowest layer shows its own. The drawing makes itself once, when the game starts.
/// </summary>
public partial class MenuSky : ColorRect
{
    readonly ShaderMaterial look = MapArt.Material("menu"); float silver = 1, glass, night = 1; Tween? tween; static bool drawn;
    /// <summary>How far the drawing is, from 0 to 1. The letters of the title follow the line.</summary>
    public float Drawn { get; private set; }
    public event Action? Moved;

    readonly Control signs = new();
    public MenuSky() { this.Add(signs).Fill().Quiet().Draw += Sigils; signs.TextureFilter = TextureFilterEnum.LinearWithMipmaps; this.Quiet(); Material = look; Resized += Lay; }
    /// <summary>The height of the line on which the pyramid stands. The title lies below it.</summary>
    public static float Base(Vector2 size) => Mathf.Round(size.Y * .575f);
    static float High(Vector2 size) => Base(size) - 44;

    /// <summary>Changes from one page to the next: whether the pyramid stands before the world, how much of the color of the world is gone, and how dark its far side is.</summary>
    public void Turn(bool pyramid, float gray, float dark)
    {
        tween?.Kill(); tween = CreateTween(); float s = silver, g = glass, n = night;
        if (pyramid && !drawn) { (glass, silver, night, Drawn) = (1, gray, dark, 0); tween.TweenInterval(.25); tween.TweenMethod(Callable.From<float>(t => { Drawn = t; Tell(); }), 0f, 1f, 2.4f); Tell(); }
        else { Drawn = 1; tween.TweenMethod(Callable.From<float>(t => { (silver, glass, night) = (Mathf.Lerp(s, gray, t), Mathf.Lerp(g, pyramid ? 1 : 0, t), Mathf.Lerp(n, dark, t)); Tell(); }), 0f, 1f, .45f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic); }
        drawn = true;
    }
    /// <summary>A part of the drawing: it begins at from and is done at to.</summary>
    float Part(float from, float to) { float t = Math.Clamp((Drawn - from) / (to - from), 0, 1); return t * t * (3 - 2 * t); }
    public float Line => Part(0, .42f);
    void Tell()
    {
        foreach (var (k, v) in new[] { ("silver", silver), ("glass", glass), ("night", night), ("line", Line), ("edge", Part(.30f, .66f)), ("cells", Part(.56f, .86f)), ("red", Part(.66f, 1)) }) look.SetShaderParameter(k, v);
        signs.QueueRedraw(); Moved?.Invoke();
    }
    /// <summary>Where the planet stands, so that its far side can lie in the dark.</summary>
    public Rect2 Ball { set { look.SetShaderParameter("ball", new Vector3(value.GetCenter().X, value.GetCenter().Y, value.Size.X * .464f)); Lay(); } }
    void Lay() { look.SetShaderParameter("size", Size); look.SetShaderParameter("apex", new Vector2(Size.X / 2, Base(Size) - High(Size))); look.SetShaderParameter("high", High(Size)); look.SetShaderParameter("blood", new Color("e4331f")); Tell(); }

    /// <summary>The middle of the cell of each Color, counted in layers from the apex and in halves of a triangle from the axis.</summary>
    static readonly (string Sigil, float X, float Y)[] cells = [("gold", 0, .67f), ("silver", -1, 1.67f), ("white", 0, 1.36f), ("copper", 1, 1.67f), ("blue", -2, 2.67f), ("yellow", -1, 2.36f), ("green", 0, 2.67f), ("violet", 1, 2.36f), ("orange", 2, 2.67f), ("gray", 0, 3.5f), ("brown", -2.9f, 4.5f), ("obsidian", 0, 4.5f), ("pink", 2.9f, 4.5f), ("red", 0, 5.5f)];
    void Sigils()
    {
        float shown = Part(.6f, .9f) * glass; if (shown <= 0) return; float h = High(Size) / 6, k = h * .57735f, s = Mathf.Round(h * .36f), top = Base(Size) - High(Size);
        foreach (var (sigil, x, y) in cells) signs.DrawTextureRect(Ui.Icon(sigil), new Rect2(Size.X / 2 + x * k - s / 2, top + y * h - s / 2, s, s), false, new(1, 1, 1, shown));
    }
}
