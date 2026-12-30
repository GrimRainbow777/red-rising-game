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
    public const int Wide = 440; const int Pad = 16, Face = 104, Side = Wide - 2 * Pad - Face - 16;
    public sealed record Talk(string Chapter, int At, int Of, string Say, string Do, string Next, string? Title = null, string? Gift = null, string? Help = null, bool Remark = false, string Number = "");
    Talk? now;

    public void Show(Talk t, Action next, Action help, Action menu)
    {
        if (t == now) return; bool same = now is { } was && was.Say == t.Say && was.Title == t.Title; now = t; this.Clear(); AddThemeStyleboxOverride("panel", Kit.Slab(Pad));
        // Until the first layout a wrapped line believes that it has no width at all, and stands as a tower of letters. So it is told how wide it will be.
        T Broad<T>(T l, float w) where T : Label { l.CustomMinimumSize = new(w, 0); l.Size = new(w, 0); return l; }
        var col = this.Add(Kit.Col(12)); var top = col.Add(Kit.Row(16)); var niche = top.Add(Kit.Col(5)); niche.SizeFlagsVertical = SizeFlags.ShrinkBegin; niche.Add(Steward.Portrait(Face)); niche.Add(Steward.Plate());
        var talk = top.Add(Kit.Col(8)); talk.CustomMinimumSize = new(Side, 0); var head = talk.Add(Kit.Row(8)); if (t.Title != null) head.Add(Kit.Icon("check", 18, Ui.Good)); Broad(head.Add(Kit.Label(t.Title ?? t.Chapter, 14, t.Title != null ? Ui.Good : Ui.Text, Ui.Head, true)), Side - 90 - (t.Title != null ? 26 : 0)); head.Add(Kit.Label(t.Number, 14, Ui.Dim, Ui.Cond));
        var list = head.Add(Kit.IconButton("help", menu, "The lessons\nWhat you have learned and what is still to come. You can skip a chapter, pause, or leave and go on another day.", 30)); list.SizeFlagsVertical = SizeFlags.ShrinkCenter; list.FocusMode = FocusModeEnum.None;
        talk.Add(new Steps(t.At, t.Of)); talk.Add(Kit.Gap(0)); var say = Broad(talk.Add(Kit.Label(Teach.Speak(t.Say), 16, t.Remark ? Ui.Warn.Lerp(Ui.Text, .6f) : new("e6e6e2"), t.Remark ? Ui.SerifItalic : Ui.Serif, true)), Side); say.AddThemeConstantOverride("line_spacing", 3); if (!same) say.Appear(.25f);
        if (t.Gift != null) { var r = talk.Add(Kit.Row(8)); r.Add(Kit.Icon("reward", 18, Ui.Good)); Broad(r.Add(Kit.Label(t.Gift, 15, Ui.Good, Ui.Medium, true)), Side - 26); }
        if (t.Do != "")
        {
            var box = col.Add(new PanelContainer()); box.AddThemeStyleboxOverride("panel", Kit.Shared("guide do", () => { var s = Ui.Box(Ui.Silver); s.ContentMarginLeft = 12; s.ContentMarginRight = 14; s.ContentMarginTop = 9; s.ContentMarginBottom = 10; return s; }));
            var r = box.Add(Kit.Row(11)); r.Add(Kit.Icon("click", 21, Ui.Onyx)); Broad(r.Add(Kit.Label(t.Do, 16, Ui.Onyx, Ui.Semi, true)), Wide - 2 * Pad - 58); if (!same) box.Appear(.25f);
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
        public Steps(int at, int of) { (this.at, this.of) = (at, Math.Max(1, of)); CustomMinimumSize = new(Side, 10); MouseFilter = MouseFilterEnum.Ignore; }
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
/// The frame around what Festus speaks of: a silver hairline with corner marks, and the stepped wings of the Society on both sides, whose bars light up one after the other towards it.
/// A small pyramid stands on the side that looks to his card. All of it lies outside of the thing itself.
/// </summary>
public partial class GuideFrame : Control
{
    double clock; Rect2 box; float show; Vector2 side;
    public GuideFrame() => MouseFilter = MouseFilterEnum.Ignore;
    /// <param name="side">The side of the frame that looks to the card, or nothing when there is no room for the pyramid.</param>
    public void Lie(Rect2 at, float alpha, Vector2 side, float dt) { clock += dt; (box, show, this.side) = (at, alpha, side); Visible = alpha > .01f; if (Visible) QueueRedraw(); }
    public override void _Draw()
    {
        Color White(float a) => new(1, 1, 1, a * show), Dark(float a) => new(0, 0, 0, a * show); void Bar(float x, float y, float w, float h, Color c) { if (w < 0) { x += w; w = -w; } DrawRect(new Rect2(x, y, w, h).Grow(1.5f), Dark(.55f)); DrawRect(new(x, y, w, h), c); }
        var b = new Rect2(box.Position.Round(), box.Size.Round()); float beat = .5f + .5f * MathF.Sin((float)clock * 3.4f); DrawRect(b.Grow(1), Dark(.6f), false, 4); DrawRect(b, White(.95f), false, 1.5f);
        // Four corner marks that breathe a little.
        float off = 6 + 2.5f * beat, arm = Math.Clamp(Math.Min(b.Size.X, b.Size.Y) * .32f, 9, 24); var o = b.Grow(off); const float t = 3;
        foreach (bool right in new[] { false, true }) foreach (bool low in new[] { false, true }) { float x = right ? o.End.X : o.Position.X, y = low ? o.End.Y : o.Position.Y, dx = right ? -1 : 1, dy = low ? -1 : 1; DrawRect(new Rect2(Math.Min(x, x + dx * arm), Math.Min(y, y + dy * t), arm, t).Grow(1.5f), Dark(.5f)); DrawRect(new Rect2(Math.Min(x, x + dx * t), Math.Min(y, y + dy * arm), t, arm).Grow(1.5f), Dark(.5f)); DrawRect(new(Math.Min(x, x + dx * arm), Math.Min(y, y + dy * t), arm, t), White(1)); DrawRect(new(Math.Min(x, x + dx * t), Math.Min(y, y + dy * arm), t, arm), White(1)); }
        var mid = b.GetCenter().Round(); const float space = 16, run = 1.5f; float phase = (float)(clock * run % 1) * 4.2f;
        for (int e = -1; e <= 1; e += 2)
        {
            // On the side of the card the pyramid takes their place, and at the edge of the screen there is no room for them.
            float from = (e < 0 ? b.Position.X : b.End.X) + e * space; if (side.X == e || (e < 0 ? from < 20 : from > Size.X - 20)) continue;
            for (int i = 0; i < 3; i++) { float lit = Math.Clamp(1.4f - Math.Abs(phase - i), 0, 1), near = from + e * (i == 0 ? 5 : i == 1 ? 0 : 3), far = (3 - i) * 13 + 9; Bar(near, mid.Y - 11 + i * 9, e * far, 3, new(Ui.Accent.Lerp(Colors.White, .35f * lit), (.5f + .5f * lit) * show)); }
        }
        if (side == default) return; var at = mid + side * (b.Size / 2 + new Vector2(space + 1 + 4 * beat, space + 1 + 4 * beat)); var across = side.Orthogonal(); Vector2[] p = [at, at + side * 17 + across * 11, at + side * 17 - across * 11];
        DrawPolyline([.. p, p[0], p[1]], Dark(.7f), 5, true); DrawColoredPolygon(p, new(Ui.Accent, show));
    }
}
