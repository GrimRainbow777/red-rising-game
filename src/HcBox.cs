using Godot;
using RedRising.Rules;
using Signal = RedRising.Rules.Signal;

namespace RedRising;

/// <summary>
/// The holoCan: a box with a picture on each of its four sides, and never switched off. The player stands a little to the right of it, so that the next side always shows as a dark sliver.
/// Changing the channel turns it by a quarter. Each side is a small screen of its own (HcFace), and hc_side.gdshader puts them into the room. Only what can be seen is drawn.
/// </summary>
public partial class HcBox : Control
{
    const float Quarter = MathF.PI / 2, Left = 110, Right = 150, Over = 70; readonly HcFace[] faces = [.. Hc.Channels.Select(c => new HcFace(c))]; readonly ColorRect[] sides = new ColorRect[4]; readonly ColorRect room = new() { Material = MapArt.Material("hc_room") };
    bool started; float turn, from, to, way = 1, moved = 1, idle; HcFacts facts = null!;
    /// <summary>The side in front, or the one that is about to be.</summary>
    public Channel Front => (Channel)(((int)MathF.Round(to) % 4 + 4) % 4);
    public bool Turning => moved < 1;
    /// <summary>How far the box reaches into the room while it turns, from 0 to 1. What stands beside it steps back as long.</summary>
    public float Swing => MathF.Sin(Math.Clamp(moved, 0, 1) * MathF.PI);
    public HcFace Face(Channel c) => faces[(int)c];
    /// <summary>A click on the picture, and one on the sliver of the next side.</summary>
    public event Action? Pressed; public event Action? Beside;

    public HcBox() { MouseDefaultCursorShape = CursorShape.PointingHand; }
    public override void _Ready()
    {
        this.Add(room.Quiet()); foreach (var f in faces) AddChild(f);
        for (int i = 0; i < 4; i++) { var m = MapArt.Material("hc_side"); m.SetShaderParameter("picture", faces[i].GetTexture()); sides[i] = this.Add(new ColorRect { Material = m }.Quiet()); }
        MouseExited += () => beside = false;
        Resized += Fit; ItemRectChanged += Fit; Fit(); Footage.Hold(); TreeExiting += Footage.Release;
    }
    void Fit()
    {
        if (!IsInsideTree() || Size.X < 8) return; float k = Size.X / HcFace.Wide; var scale = GetViewport().GetFinalTransform().Scale.X * GetGlobalTransformWithCanvas().Scale.X; var px = new Vector2I((int)MathF.Round(Size.X * scale), (int)MathF.Round(Size.Y * scale)); foreach (var f in faces) f.Fit(px);
        var area = new Vector2((Left + Right) * k + Size.X, Over * 2 * k + Size.Y); foreach (var s in sides) { s.Position = new(-Left * k, -Over * k); s.Size = area; var m = (ShaderMaterial)s.Material; m.SetShaderParameter("area", area); m.SetShaderParameter("mid", new Vector2(Left * k, Over * k) + Size / 2); m.SetShaderParameter("side", Size); }
        var screen = GetViewportRect().Size; room.Position = -GlobalPosition; room.Size = screen; var r = (ShaderMaterial)room.Material; r.SetShaderParameter("area", screen); r.SetShaderParameter("box", new Vector4(GlobalPosition.X, GlobalPosition.Y, Size.X, Size.Y));
    }

    // ------------------------------------------------------------ what is on

    /// <summary>Puts a story on a side that is not in front, so that something runs there when the box turns.</summary>
    public void Prepare(Story s, HcFacts f) { facts = f; var face = Face(s.Channel); if (s.Channel != Front || face.Now == null) face.Say(s, f, false, true); idle = 9; }
    /// <summary>Shows a story, and turns the box to its channel first. AtOnce leaves out every movement.</summary>
    public void Show(Story s, HcFacts f, bool atOnce = false)
    {
        facts = f; int goal = (int)s.Channel; if (!started)
        {
            // It comes in with a quarter turn, as if somebody had just looked up at it.
            started = true; to = goal; (turn, from, moved) = atOnce ? (goal, goal, 1) : (goal - 1, goal - 1, -.4f); Face(s.Channel).Say(s, f, !atOnce, atOnce); return;
        }
        if (goal != (int)Front || atOnce) { float d = ((goal - to) % 4 + 6) % 4 - 2; if (d == -2) d = 2; to += d; from = turn; way = Math.Max(1, Math.Abs(to - turn)); moved = atOnce ? 1 : 0; if (atOnce) turn = to; Face(s.Channel).Say(s, f, !atOnce, atOnce); }
        else Face(s.Channel).Say(s, f, false);
    }
    /// <summary>The seconds until the Rising breaks in again.</summary>
    float quiet = 2.6f;

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return; float d = (float)delta; if (moved < 1) { moved = Math.Min(1, moved + d / (.45f + .16f * (way - 1))); float x = moved < 0 ? 0 : moved < .5f ? 4 * moved * moved * moved : 1 - MathF.Pow(-2 * moved + 2, 3) / 2; turn = Mathf.Lerp(from, to, x); if (moved >= 1) { turn = to; Sfx.Play("hc_lock", gap: .12f); } }
        idle += d; bool rare = idle > .24f; if (rare) idle = 0; if (facts?.Signal == Signal.Stolen && !Turning) { quiet -= d; if (quiet < 0) { quiet = 19 + 7 * Hc.Dice((int)(Clock * 10), 3); Face(Front).Steal(); } }
        float half = Size.X / 2, k = Size.X / HcFace.Wide, now = turn + peek, spin = now - MathF.Floor(now), lean = (MathF.Cos(spin * Quarter) + MathF.Sin(spin * Quarter) - 1) * half, back = lean * 2.3f; var eye = new Vector2(half + (96 + 34 * look.X) * k, 2900 * k);
        for (int i = 0; i < 4; i++)
        {
            float a = MathF.IEEERemainder((i - now) * Quarter, MathF.Tau); bool seen = eye.X * MathF.Sin(a) + (eye.Y + half + back) * MathF.Cos(a) > half + .01f, live = seen && MathF.Cos(a) > .02f; sides[i].Visible = seen; var f = faces[i];
            if (!seen) { f.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; continue; }
            // The sliver of the next side only needs a new picture now and then.
            if (live) { f.Look = look; f.Step(d); f.RenderTargetUpdateMode = SubViewport.UpdateMode.Always; } else if (rare) { f.Step(.24f); f.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; }
            var m = (ShaderMaterial)sides[i].Material; m.SetShaderParameter("eye", eye); m.SetShaderParameter("turned", a); m.SetShaderParameter("back", back); m.SetShaderParameter("weak", f.Weak); m.SetShaderParameter("tear", f.Tear); m.SetShaderParameter("grain", f.Grain); m.SetShaderParameter("red", f.Red); m.SetShaderParameter("still", f.Clock % 600);
        }
        Clock += d; Lean(d); var light = (ShaderMaterial)room.Material; light.SetShaderParameter("picture", faces[(int)Front].GetTexture()); light.SetShaderParameter("strong", 1 - .35f * Swing);
    }
    float Clock;
    /// <summary>The head of the player moves with the pointer, so what lies deeper in the box moves against what stands in front. And when the pointer is on the next side, the box already turns a little towards it.</summary>
    Vector2 look; float peek; bool beside;
    void Lean(float d)
    {
        var at = GetLocalMousePosition(); var goal = new Vector2(Math.Clamp(at.X / Size.X * 2 - 1, -1.3f, 1.3f), Math.Clamp(at.Y / Size.Y * 2 - 1, -1.3f, 1.3f)); float soft = 1 - MathF.Exp(-d * 5); look = look.Lerp(goal, soft); peek = Mathf.Lerp(peek, beside && !Turning ? .036f : 0, 1 - MathF.Exp(-d * 9)); if (peek < .0004f) peek = 0;
    }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseMotion m) beside = m.Position.X > Size.X; if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b) { AcceptEvent(); if (b.Position.X > Size.X) Beside?.Invoke(); else Pressed?.Invoke(); } }
    public override bool _HasPoint(Vector2 p) => new Rect2(0, 0, Size.X + 34 * Size.X / HcFace.Wide, Size.Y).HasPoint(p);
}
