using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What Festus says: who speaks and in which chapter, the words, what to do now, and the few buttons that always work.</summary>
public partial class GuideCard : PanelContainer
{
    public const int Wide = 356;
    public sealed record Talk(string Chapter, int At, int Of, string Say, string Do, string Next, string? Title = null, string? Gift = null, string? Help = null, bool Remark = false);
    Talk? now;

    public void Show(Talk t, Action next, Action help, Action menu)
    {
        if (t == now) return; bool same = now is { } was && was.Say == t.Say && was.Title == t.Title; now = t; this.Clear();
        var glass = Kit.Glass(16); glass.BgColor = new(glass.BgColor, .97f); glass.BorderColor = new(Ui.Accent, .45f); AddThemeStyleboxOverride("panel", glass);
        var col = this.Add(Kit.Col(11)); col.CustomMinimumSize = new(Wide - 32, 0);
        var head = col.Add(Kit.Row(12)); head.Add(Steward.Portrait(58)); var who = head.Add(Kit.Col(-1)).Grow().Mid(); who.Add(Kit.Label(Steward.Name, 18, Ui.Text, Ui.Semi)); who.Add(Kit.Label(t.Chapter, 14, Ui.Dim, wrap: true)); who.Add(Kit.Gap(5)); who.Add(new Beads(t.At, t.Of));
        var top = head.Add(Kit.IconButton("help", menu, "The lessons\nWhat you have learned and what is still to come. You can skip a chapter, pause, or leave and go on another day.", 34)); top.SizeFlagsVertical = SizeFlags.ShrinkBegin; top.FocusMode = FocusModeEnum.None;
        if (t.Title != null) { var r = col.Add(Kit.Row(8)); r.Add(Kit.Icon("check", 20, Ui.Good)); r.Add(Kit.Label(t.Title, 19, Ui.Good, Ui.Semi, true)); }
        var say = col.Add(Kit.Label(Teach.Speak(t.Say), 17, t.Remark ? Ui.Warn.Lerp(Ui.Text, .55f) : Ui.Text, wrap: true)); say.AddThemeConstantOverride("line_spacing", 3); if (!same) say.Appear(.25f);
        if (t.Gift != null) { var r = col.Add(Kit.Row(8)); r.Add(Kit.Icon("reward", 18, Ui.Good)); r.Add(Kit.Label(t.Gift, 15, Ui.Good, Ui.Medium, true)); }
        if (t.Do != "")
        {
            var box = col.Add(new PanelContainer()); var s = Ui.Box(new Color(Ui.Accent, .15f), 0, new Color(Ui.Accent, .5f), 1, 6); s.ContentMarginLeft = 10; s.ContentMarginRight = 12; s.ContentMarginTop = 7; s.ContentMarginBottom = 8; box.AddThemeStyleboxOverride("panel", s);
            var r = box.Add(Kit.Row(9)); r.Add(Kit.Icon("click", 20, Ui.Accent)); r.Add(Kit.Label(t.Do, 17, Ui.Text, Ui.Semi, true)); if (!same) box.Appear(.25f);
        }
        if (t.Next != "" || t.Help != null)
        {
            var foot = col.Add(Kit.Row(8)); if (t.Help != null) { var b = foot.Add(Kit.Button(t.Help, help, look: Look.Ghost)); b.FocusMode = FocusModeEnum.None; } foot.Add(Kit.Spring());
            if (t.Next != "") { var b = foot.Add(Kit.Button(t.Next, next, look: Look.Primary)).Min(104, 38); b.FocusMode = FocusModeEnum.None; }
        }
        // Until the first layout a wrapped line believes that it has no width at all, and stands as a tower of letters. So it is told how wide it will be.
        foreach (var l in this.FindChildren("*", "Label", true, false).OfType<Label>().Where(l => l.AutowrapMode != TextServer.AutowrapMode.Off)) { float w = Wide - 32; for (Node n = l.GetParent(); n != this; n = n.GetParent()) if (n is HBoxContainer) w -= n == head ? 116 : 29; else if (n is PanelContainer) w -= 22; l.Size = new(w, 0); }
        ResetSize();
    }
    public void Forget() => now = null;

    /// <summary>One bead for each step of the chapter.</summary>
    partial class Beads : Control
    {
        readonly int at, of;
        public Beads() { }
        public Beads(int at, int of) { (this.at, this.of) = (at, of); CustomMinimumSize = new(100, 6); MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw() { float gap = 3, w = Math.Min(14, (Size.X + gap) / Math.Max(1, of) - gap); for (int i = 0; i < of; i++) DrawRect(new Rect2(i * (w + gap), 1, w, 3), i < at ? new(Ui.Accent, .8f) : i == at ? Ui.Text : Ui.Line); }
    }
}

/// <summary>Darkens the screen around the thing in question and draws a glowing frame around it. While a lesson is strict it also catches every click that is not part of it.</summary>
public partial class GuideShade : ColorRect
{
    static readonly Shader look = new() { Code = """
        shader_type canvas_item;
        uniform vec2 size; uniform vec4 hole; uniform vec4 clear_part; uniform float radius; uniform float dark; uniform float ring; uniform vec3 glow : source_color; uniform float beat;
        float box(vec2 p, vec4 r, float k) { vec2 h = r.zw * 0.5, q = abs(p - r.xy - h) - h + k; return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - k; }
        void fragment() {
            vec2 p = UV * size; float d = hole.z > 0.0 ? box(p, hole, min(radius, min(hole.z, hole.w) * 0.5)) : 1e4, e = clear_part.z > 0.0 ? box(p, clear_part, 8.0) : 1e4;
            float shade = dark * smoothstep(0.0, 7.0, d) * mix(0.35, 1.0, smoothstep(-2.0, 7.0, e));
            float line = ring * smoothstep(1.6, 0.6, abs(d - 1.5)), halo = ring * step(0.0, d) * exp(-d / 11.0) * (0.30 + 0.30 * beat); float a = max(shade, max(line, halo));
            COLOR = vec4(mix(vec3(0.004, 0.007, 0.016), glow, clamp((line + halo * 1.4) / max(a, 0.001), 0.0, 1.0)), a);
        }
        """ };
    readonly ShaderMaterial skin = new() { Shader = look }; float dark, ring; double clock;
    /// <summary>What to frame, how round it is, and how dark the rest should be. Open is a part of the screen that stays bright.</summary>
    public Rect2? Hole, Open; public float Radius = 8, Dark, Nudge; public Func<Vector2, bool>? Blocked; Rect2 shown;
    public GuideShade() { Material = skin; MouseFilter = MouseFilterEnum.Stop; }
    public override bool _HasPoint(Vector2 p) => Blocked?.Invoke(p) == true;
    /// <summary>The frame as it is drawn now, on its way to its target.</summary>
    public Rect2 Frame => shown;
    public void Jump(Rect2 to) => shown = to.Grow(46);

    public void Move(float dt)
    {
        clock += dt; Nudge = Math.Max(0, Nudge - dt * 2.2f); dark = MapGeo.Damp(dark, Dark, 9, dt); ring = MapGeo.Damp(ring, Hole == null ? 0 : 1, 12, dt);
        if (Hole is { } h) { if (shown.Size.X < 1) Jump(h); shown = new(shown.Position.Lerp(h.Position, 1 - MathF.Exp(-13 * dt)), shown.Size.Lerp(h.Size, 1 - MathF.Exp(-13 * dt))); }
        var r = shown.Grow(Nudge * 14 * MathF.Abs(MathF.Sin(Nudge * 9))); Vector4 V(Rect2 x) => new(x.Position.X, x.Position.Y, x.Size.X, x.Size.Y);
        skin.SetShaderParameter("size", Size); skin.SetShaderParameter("hole", ring > .01f ? V(r) : default); skin.SetShaderParameter("clear_part", Open is { } o ? V(o) : default); skin.SetShaderParameter("radius", Radius); skin.SetShaderParameter("dark", dark); skin.SetShaderParameter("ring", ring);
        skin.SetShaderParameter("glow", Ui.Accent); skin.SetShaderParameter("beat", .5f + .5f * MathF.Sin((float)clock * 3.4f)); Visible = dark > .005f || ring > .01f || Blocked != null;
    }
}

/// <summary>A small arrow between the card and what it speaks of.</summary>
public partial class GuideArrow : Control
{
    double clock; public Vector2 Tip, Way;
    public GuideArrow() => MouseFilter = MouseFilterEnum.Ignore;
    public override void _Process(double delta) { if (!Visible) return; clock += delta; QueueRedraw(); }
    public override void _Draw()
    {
        var w = Way.Normalized(); var side = w.Orthogonal(); var tip = Tip - w * (6 + 5 * MathF.Sin((float)clock * 4.2f)); Vector2[] p = [tip, tip - w * 17 + side * 11, tip - w * 12, tip - w * 17 - side * 11];
        DrawColoredPolygon(p, Ui.Accent); DrawPolyline([.. p, p[0]], new Color("0a0f1a"), 1.5f, true);
    }
}
