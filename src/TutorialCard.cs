using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// What Festus says. He stands in his arch on the left, and beside him are the chapter with a band of ticks that fills up step by step, and his words.
/// Below them the one thing to do now lies on silver, as everything does that asks for a click, and under it the few buttons that always work.
/// </summary>
public partial class GuideCard : PanelContainer
{
    /// <summary>Its width, and the one beside an open window, which needs the room more.</summary>
    public const int Wide = 460, Slim = 360; const int Pad = 16;
    public sealed record Talk(string Chapter, int At, int Of, string Say, string Do, string Next, string? Title = null, string? Gift = null, string? Help = null, bool Remark = false, string Number = "", bool Slim = false);
    Talk? now;

    public void Show(Talk t, Action next, Action help, Action menu)
    {
        if (t == now) return; int wide = t.Slim ? Slim : Wide, face = t.Slim ? 84 : 124, side = wide - 2 * Pad - face - 14; bool same = now is { } was && was.Say == t.Say && was.Title == t.Title; now = t; this.Clear(); AddThemeStyleboxOverride("panel", Kit.Slab(Pad));
        // Until the first layout a wrapped line believes that it has no width at all, and stands as a tower of letters. So it is told how wide it will be.
        T Broad<T>(T l, float w) where T : Label { l.CustomMinimumSize = new(w, 0); l.Size = new(w, 0); return l; }
        var col = this.Add(Kit.Col(12)); var top = col.Add(Kit.Row(14)); var niche = top.Add(Kit.Col(5)); niche.SizeFlagsVertical = SizeFlags.ShrinkBegin; niche.Add(Steward.Portrait(face)); niche.Add(Steward.Plate());
        var talk = top.Add(Kit.Col(8)); talk.CustomMinimumSize = new(side, 0); var head = talk.Add(Kit.Row(8)); if (t.Title != null) head.Add(Kit.Icon("check", 18, Ui.Good)); Broad(head.Add(Kit.Label(t.Title ?? t.Chapter, 14, t.Title != null ? Ui.Good : Ui.Text, Ui.Head, true)), side - (t.Title != null ? 72 : t.Slim ? 40 : 90)); if (t.Title == null && !t.Slim) head.Add(Kit.Label(t.Number, 14, Ui.Dim, Ui.Cond));
        var list = head.Add(Kit.IconButton("lesson", menu, "The lessons\nWhat you have learned and what is still to come. You can skip a chapter, pause, or leave and go on another day.", 30)); list.SizeFlagsVertical = SizeFlags.ShrinkCenter; list.FocusMode = FocusModeEnum.None;
        talk.Add(new Steps(t.At, t.Of, side)); talk.Add(Kit.Gap(0)); var say = Broad(talk.Add(Kit.Label(Teach.Speak(t.Say), 16, t.Remark ? Ui.Warn.Lerp(Ui.Text, .6f) : new("e6e6e2"), t.Remark ? Ui.SerifItalic : Ui.Serif, true)), side); say.AddThemeConstantOverride("line_spacing", 3); if (!same) say.Appear(.25f);
        if (t.Gift != null) { var r = talk.Add(Kit.Row(8)); r.Add(Kit.Icon("reward", 18, Ui.Good)); Broad(r.Add(Kit.Label(t.Gift, 15, Ui.Good, Ui.Medium, true)), side - 26); }
        if (t.Do != "")
        {
            var box = col.Add(new PanelContainer()); box.AddThemeStyleboxOverride("panel", Kit.Shared("guide do", () => { var s = Ui.Box(Ui.Silver); s.ContentMarginLeft = 12; s.ContentMarginRight = 14; s.ContentMarginTop = 9; s.ContentMarginBottom = 10; return s; }));
            var r = box.Add(Kit.Row(11)); r.Add(Kit.Icon("click", 21, Ui.Onyx)); Broad(r.Add(Kit.Label(t.Do, 16, Ui.Onyx, Ui.Semi, true)), wide - 2 * Pad - 58); if (!same) box.Appear(.25f);
        }
        if (t.Next != "" || t.Help != null)
        {
            var foot = col.Add(Kit.Row(8)); if (t.Help != null) { var b = foot.Add(Kit.Button(t.Help, help)).Min(0, 38); b.FocusMode = FocusModeEnum.None; } foot.Add(Kit.Spring());
            if (t.Next != "") { var b = foot.Add(Kit.Button(t.Next, next, look: Look.Primary)).Min(132, 38); b.FocusMode = FocusModeEnum.None; }
        }
        ResetSize();
    }

    /// <summary>The band of ticks under the chapter. What is behind the player is bright, and a longer tick stands for every step.</summary>
    partial class Steps : Control
    {
        readonly int at, of;
        public Steps() { }
        public Steps(int at, int of, int wide) { (this.at, this.of) = (at, Math.Max(1, of)); CustomMinimumSize = new(wide, 10); MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw()
        {
            float w = MathF.Floor((Size.X - 2) / 4) * 4, done = w * at / of, next = w * (at + 1) / of; for (float x = 0; x <= w; x += 4) DrawRect(new(x, 4, 1, 5), x < done ? Ui.Text : x < next ? Ui.Accent : new(1, 1, 1, .26f));
            for (int i = 0; i <= of; i++) { float x = MathF.Round(w * i / of / 4) * 4; DrawRect(new(x, 0, 1, 9), i <= at ? Ui.Text : i == at + 1 ? Ui.Accent : new(1, 1, 1, .4f)); }
        }
    }
}

/// <summary>Darkens the screen around the thing in question. While a lesson is strict it also catches every click that is not part of it. GuideFrame draws the frame itself.</summary>
public partial class GuideShade : ColorRect
{
    static readonly Shader look = new() { Code = """
        shader_type canvas_item;
        uniform vec2 size; uniform vec4 hole; uniform vec4 clear_part; uniform float dark;
        float box(vec2 p, vec4 r) { vec2 h = r.zw * 0.5, q = abs(p - r.xy - h) - h; return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0); }
        void fragment() {
            vec2 p = UV * size; float d = hole.z > 0.0 ? box(p, hole) : 1e4, e = clear_part.z > 0.0 ? box(p, clear_part) : 1e4;
            COLOR = vec4(0.004, 0.005, 0.007, dark * smoothstep(0.0, 5.0, d) * mix(0.35, 1.0, smoothstep(-2.0, 7.0, e)));
        }
        """ };
    readonly ShaderMaterial skin = new() { Shader = look }; float dark, ring;
    /// <summary>What to frame, and how dark the rest should be. Open is a part of the screen that stays bright.</summary>
    public Rect2? Hole, Open; public float Dark, Nudge; public Func<Vector2, bool>? Blocked; Rect2 shown;
    public GuideShade() { Material = skin; MouseFilter = MouseFilterEnum.Stop; }
    public override bool _HasPoint(Vector2 p) => Blocked?.Invoke(p) == true;
    /// <summary>The frame as it is drawn now, on its way to its target, and how much of it can be seen.</summary>
    public Rect2 Frame => shown.Grow(Nudge * 14 * MathF.Abs(MathF.Sin(Nudge * 9))); public float Ring => ring;
    public void Jump(Rect2 to) => shown = to.Grow(46);

    public void Move(float dt)
    {
        Nudge = Math.Max(0, Nudge - dt * 2.2f); dark = MapGeo.Damp(dark, Dark, 9, dt); ring = MapGeo.Damp(ring, Hole == null ? 0 : 1, 12, dt);
        if (Hole is { } h) { if (shown.Size.X < 1) Jump(h); shown = new(shown.Position.Lerp(h.Position, 1 - MathF.Exp(-13 * dt)), shown.Size.Lerp(h.Size, 1 - MathF.Exp(-13 * dt))); }
        static Vector4 V(Rect2 x) => new(x.Position.X, x.Position.Y, x.Size.X, x.Size.Y); skin.SetShaderParameter("size", Size); skin.SetShaderParameter("hole", ring > .01f ? V(Frame) : default); skin.SetShaderParameter("clear_part", Open is { } o ? V(o) : default); skin.SetShaderParameter("dark", dark); Visible = dark > .005f || ring > .01f || Blocked != null;
    }
}

/// <summary>
/// The frame around what Festus speaks of: a silver hairline with corner marks, and at the side that looks to his card the winged pyramid of the Society, which points at it.
/// All of it lies outside of the thing itself.
/// </summary>
public partial class GuideFrame : Control
{
    double clock; Rect2 box; float show; Vector2 side;
    public GuideFrame() => MouseFilter = MouseFilterEnum.Ignore;
    /// <summary>The room that the winged pyramid takes up on one side of a thing.</summary>
    public static Rect2 Sign(Rect2 box, Vector2 side) { var from = box.GetCenter() + side * (box.Size / 2 + Vector2.One * 14); var across = side.Orthogonal().Abs() * 60; return new Rect2(from - across, side * 28 + 2 * across).Abs(); }
    /// <param name="side">The side of the frame that looks to the card, or another one when there is no room for the pyramid.</param>
    public void Lie(Rect2 at, float alpha, Vector2 side, float dt) { clock += dt; (box, show, this.side) = (at, alpha, side); Visible = alpha > .01f; if (Visible) QueueRedraw(); }
    public override void _Draw()
    {
        Color White(float a) => new(1, 1, 1, a * show); Color Dark(float a) => new(0, 0, 0, a * show);
        var b = new Rect2(box.Position.Round(), box.Size.Round()); float beat = .5f + .5f * MathF.Sin((float)clock * 3.4f); DrawRect(b.Grow(1), Dark(.6f), false, 4); DrawRect(b, White(.95f), false, 1.5f);
        // Four corner marks that breathe a little. On a small button they stay close to the line, because its neighbours stand close to it too, and they never leave the screen.
        float off = b.Size.X < 90 ? 2 + beat : 6 + 2.5f * beat, arm = Math.Clamp(Math.Min(b.Size.X, b.Size.Y) * .32f, 9, 24); var o = b.Grow(off).Intersection(new Rect2(default, Size).Grow(-1)); const float t = 3;
        foreach (bool right in new[] { false, true }) foreach (bool low in new[] { false, true }) { float x = right ? o.End.X : o.Position.X, y = low ? o.End.Y : o.Position.Y, dx = right ? -1 : 1, dy = low ? -1 : 1; DrawRect(new Rect2(Math.Min(x, x + dx * arm), Math.Min(y, y + dy * t), arm, t).Grow(1.5f), Dark(.5f)); DrawRect(new Rect2(Math.Min(x, x + dx * t), Math.Min(y, y + dy * arm), t, arm).Grow(1.5f), Dark(.5f)); DrawRect(new(Math.Min(x, x + dx * arm), Math.Min(y, y + dy * t), arm, t), White(1)); DrawRect(new(Math.Min(x, x + dx * t), Math.Min(y, y + dy * arm), t, arm), White(1)); }
        if (side == default) return;
        // The pyramid points at the thing, and its wings are three bars on either side of it, the longest at its foot. Light runs in from their ends.
        var across = side.Orthogonal(); var at = (b.GetCenter() + side * (b.Size / 2 + Vector2.One * (16 + 4 * beat))).Round(); float phase = (float)(clock * 1.4 % 1) * 4.4f - .4f; Vector2[] p = [at, at + side * 19 + across * 12, at + side * 19 - across * 12];
        foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++)
        {
            float lit = Math.Clamp(1.3f - Math.Abs(phase - i), 0, 1), deep = 4 + i * 6, from = 8 + deep * .63f, far = 14 + i * 13; var one = at + side * deep + across * (e * from); var end = one + side * 3 + across * (e * far); var bar = new Rect2(one, end - one).Abs();
            DrawRect(bar.Grow(1.5f), Dark(.6f)); DrawRect(bar, new(Ui.Accent.Lerp(Colors.White, .5f * lit), (.6f + .4f * lit) * show));
        }
        DrawPolyline([.. p, p[0], p[1]], Dark(.7f), 5, true); DrawColoredPolygon(p, new(Ui.Accent, show)); DrawPolyline([.. p, p[0]], new(Ui.Accent, show), 1, true);
    }
}
