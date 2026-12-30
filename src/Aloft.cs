using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Words that lie on a living picture, such as the sky over a city or a film, without a box around them. A soft dark halo keeps them readable
/// on snow and on clouds, and nobody sees it over a dark street. Whole blocks of words get a Shade on top of that.
/// </summary>
public static class Aloft
{
    static readonly Dictionary<(Font, int, Color, float), LabelSettings> inks = [];
    // Each ring of the halo is wider and fainter than the one before, which looks like a blur and costs next to nothing.
    static readonly (int Size, float Alpha)[] halo = [(3, .55f), (7, .26f), (13, .13f), (21, .07f)];
    /// <summary>The lettering of such a label. All labels of one kind share it, so nobody may change it.</summary>
    public static LabelSettings Ink(Font font, int size, Color color, float dark = 1)
    {
        if (inks.TryGetValue((font, size, color, dark), out var s)) return s; s = inks[(font, size, color, dark)] = new LabelSettings { Font = font, FontSize = size, FontColor = color };
        foreach (var (wide, a) in halo) { s.AddStackedShadow(); int i = s.StackedShadowCount - 1; s.SetStackedShadowOffset(i, new(0, 1)); s.SetStackedShadowOutlineSize(i, wide); s.SetStackedShadowColor(i, new(0, 0, 0, a * dark)); } return s;
    }
    public static Label Say(string text, Font font, int size, Color? color = null, bool wrap = false)
    {
        var l = new Label { Text = text, LabelSettings = Ink(font, size, color ?? Ui.Text), VerticalAlignment = VerticalAlignment.Center }.Quiet(); if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.Grow().Min(60); } return l;
    }
    /// <summary>The same halo for whoever draws his words himself. Anchor is 0 for left, .5 for the middle and 1 for right.</summary>
    public static void Write(this CanvasItem on, Font font, int size, string text, Vector2 at, Color tint, float anchor = 0)
    {
        at.X = MathF.Round(at.X - font.GetStringSize(text, fontSize: size).X * anchor); foreach (var (wide, a) in halo.Take(3).Reverse()) on.DrawStringOutline(font, at + new Vector2(0, 1), text, fontSize: size, size: wide, modulate: new(0, 0, 0, a * tint.A)); on.DrawString(font, at, text, fontSize: size, modulate: tint);
    }
    /// <summary>A thin silver line with a dark edge, which can be seen on any ground.</summary>
    public static void Thread(this CanvasItem on, Vector2 a, Vector2 b, Color tint, float width = 1.4f) { on.DrawLine(a, b, new(0, 0, 0, .42f * tint.A), width + 2.4f, true); on.DrawLine(a, b, tint, width, true); }
    /// <summary>The size at which a name fits into a width.</summary>
    public static int Fit(Font font, string text, float room, int largest, int least) { int s = largest; while (s > least && font.GetStringSize(text, fontSize: s).X > room) s--; return s; }
}

/// <summary>A soft shadow without any edge behind a block of words, on a picture that may be as bright as snow. It covers the whole screen and is dark only around Over.</summary>
public partial class Shade : ColorRect
{
    static readonly Shader look = new() { Code = """
        shader_type canvas_item;
        uniform vec2 size; uniform vec4 over; uniform float reach; uniform float dark;
        void fragment() {
            vec2 h = over.zw * 0.5, q = max(abs(UV * size - over.xy - h) - h, 0.0) / reach; float grain = fract(sin(dot(FRAGCOORD.xy, vec2(12.9898, 78.233))) * 43758.5453) - 0.5;
            COLOR = vec4(0.012, 0.014, 0.018, dark * exp(-dot(q, q) * 1.6) + grain / 255.0);
        }
        """ };
    readonly ShaderMaterial skin = new() { Shader = look }; Rect2 over; Vector2 all; float dark = -1;
    public Shade() { Material = skin; MouseFilter = MouseFilterEnum.Ignore; }
    /// <param name="reach">How far the shadow runs out beyond the words.</param>
    public void Lie(Rect2 at, float reach, float strength)
    {
        Visible = strength > .01f; if (!Visible || at == over && strength == dark && all == Size) return; (over, dark, all) = (at, strength, Size);
        skin.SetShaderParameter("size", Size); skin.SetShaderParameter("over", new Vector4(at.Position.X, at.Position.Y, at.Size.X, at.Size.Y)); skin.SetShaderParameter("reach", reach); skin.SetShaderParameter("dark", strength);
    }
}
