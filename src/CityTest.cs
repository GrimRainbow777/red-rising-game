#if DEBUG
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Draws the plan of a city from above into a picture, to check its streets without the engine's 3D.</summary>
public static class CityMap4Test
{
    public static Image Draw(CityPlan p)
    {
        const int n = 900; float half = p.R * 1.35f; var img = Image.CreateEmpty(n, n, false, Image.Format.Rgb8); var paint = p.Paint(); int Px(float v) => (int)((v + half) / (2 * half) * n);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            var q = new Vector2((x + .5f) / n * 2 * half - half, (y + .5f) / n * 2 * half - half); float h = p.Y(q); var c = h < p.Water ? p.Look.Water : p.Look.Soil.Darkened(Math.Clamp(.5f - h / 300, 0, .8f)); int i = (int)((q.X + p.Half) / (2 * p.Half) * CityPlan.Pixels), j = (int)((q.Y + p.Half) / (2 * p.Half) * CityPlan.Pixels);
            if (i >= 0 && j >= 0 && i < CityPlan.Pixels && j < CityPlan.Pixels) { int o = (j * CityPlan.Pixels + i) * 4; if (paint[o] > 128) c = new Color(.75f, .72f, .66f).Lerp(p.Look.Green, paint[o + 1] / 255f); else if (paint[o] > 6 || paint[o + 2] > 128) c = new(.25f, .25f, .28f); } img.SetPixel(x, y, c);
        }
        foreach (var r in p.Roofs) { var f = r.Front.Normalized(); var s = new Vector2(-f.Y, f.X); for (float a = -.5f; a <= .5f; a += .04f) for (float b = -.5f; b <= .5f; b += .04f) { var q = r.At + s * r.W * a + f * r.D * b; int x = Px(q.X), y = Px(q.Y); if (x >= 0 && y >= 0 && x < n && y < n) img.SetPixel(x, y, new Color(.55f, .2f, .15f).Lerp(Colors.White, Math.Clamp((r.Top - p.Y(r.At)) / 200, 0, 1))); } }
        foreach (var s in p.Spots) for (int k = 0; k < 200; k++) { var q = new Vector2(s.At.X, s.At.Z) + Vector2.FromAngle(k * MathF.Tau / 200) * s.Radius; int x = Px(q.X), y = Px(q.Y); if (x >= 0 && y >= 0 && x < n && y < n) img.SetPixel(x, y, s.Zone switch { Zone.Port => Colors.Cyan, Zone.Mine => Colors.Orange, Zone.Market => Colors.Yellow, Zone.Barracks => Colors.Red, Zone.Palace => Colors.Magenta, _ => Colors.Lime }); }
        GD.Print($"plan {p.Region} {p.Info.Name}: {p.Blocks.Count} blocks, {p.Streets.Count} streets, {p.Roofs.Count} houses, {p.Things.Sum(t => t.Value.Count)} things, {p.Bridges.Count} bridges, spots {string.Join(' ', p.Spots.Select(s => s.Zone))}"); return img;
    }
}

/// <summary>
/// The hand in a city, for tests of the camera.
/// city track FILE|off (writes the camera and the pointer of every frame) | city pull X Y X2 Y2 FRAMES [Right|Middle] [HOLD] (a drag of even speed that rests for so many frames before it lets go)
/// </summary>
public sealed partial class CityHand4Test : Node
{
    CityStage stage = null!; StreamWriter? file; Vector2 at; int buttons; double t; static CityHand4Test? one;
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    public static async Task Do(string[] a, CityStage stage)
    {
        if (one == null || !IsInstanceValid(one)) { one = new CityHand4Test { stage = stage, ProcessPriority = 1000 }; stage.AddChild(one); } var me = one;
        switch (a[1])
        {
            case "track": me.file?.Dispose(); me.file = a[2] == "off" ? null : new(a[2]); me.t = 0; me.file?.WriteLine("t dt mx my buttons ex ey ez rx ry rz ux uy uz bx by bz fov onx onz az down away tox toz toaz todown toaway floor top wide high gx gy gz"); break;
            case "monkey": await me.Monkey(int.Parse(a[2]), int.Parse(a[3])); break;
            case "pull": await me.Pull(new(F(a[2]), F(a[3])), new(F(a[4]), F(a[5])), int.Parse(a[6]), a.Length > 7 ? Enum.Parse<MouseButton>(a[7]) : MouseButton.Left, a.Length > 8 ? int.Parse(a[8]) : 0); break;
        }
    }
    static MouseButtonMask Mask(MouseButton b) => b switch { MouseButton.Left => MouseButtonMask.Left, MouseButton.Right => MouseButtonMask.Right, _ => MouseButtonMask.Middle };
    MouseButtonMask down;
    void Press(MouseButton b, bool on, Vector2 p) { down = on ? down | Mask(b) : down & ~Mask(b); Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = on, ButtonMask = down }); }
    void Wheel(int up, Vector2 p) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = up > 0 ? MouseButton.WheelUp : MouseButton.WheelDown, Pressed = on, ButtonMask = down, Factor = 1 }); }
    void Go(Vector2 p, Vector2 was) => Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = p - was, ButtonMask = down });
    async Task Pull(Vector2 from, Vector2 to, int n, MouseButton b, int hold) { Go(from, from); await Frames(1); Press(b, true, from); await Frames(1); var was = from; for (int i = 1; i <= n; i++) { var p = from.Lerp(to, i / (float)n); Go(p, was); was = p; await Frames(1); } await Frames(hold); Press(b, false, to); await Frames(1); }

    /// <summary>Somebody who presses, drags, turns, throws and zooms without any plan. The camera has to stay above the ground, out of the rock and near the city, and it must never leap.</summary>
    async Task Monkey(int seed, int count)
    {
        var dice = new Random(seed); var p = stage.Size / 2; int[] bad = new int[6]; float worst = 0, lately = 0; var cam = stage.Eye!; Vector3 eye = cam.Position; int still = 0;
        MouseButton[] all = [MouseButton.Left, MouseButton.Right, MouseButton.Middle]; var held = new HashSet<MouseButton>(); Vector2 way = default; Key? key = null; int wheel = 0, up = 1; float move = 0;
        void Hold(Key k, bool on) => Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = on });
        for (int i = 0; i < count; i++)
        {
            if (stage.Eye != cam) { GD.Print($"monkey {stage.Region} {seed}: left the city after {i} frames"); return; } move = 0;
            if (i % 12 == 0) way = Vector2.FromAngle(dice.NextSingle() * MathF.Tau) * (dice.NextSingle() < .3f ? 0 : dice.NextSingle() * 60);
            if (dice.NextSingle() < .04f) { var b = all[dice.Next(3)]; if (held.Remove(b)) Press(b, false, p); else { held.Add(b); Press(b, true, p); } }
            if (dice.NextSingle() < .02f) (wheel, up) = (dice.Next(1, 9), dice.NextSingle() < .55f ? 1 : -1); if (wheel > 0 && i % 3 == 0 && (up > 0 || cam.State4Test.Want.Away < cam.Widest * .9f)) { wheel--; Wheel(up, p); }
            if (dice.NextSingle() < .015f) { if (key is { } old) Hold(old, false); key = key == null ? new[] { Key.W, Key.A, Key.S, Key.D, Key.Q, Key.E }[dice.Next(6)] : null; if (key is { } k) Hold(k, true); }
            var was = p; p = (p + way).Clamp(new(60, 60), stage.Size - new Vector2(60, 60)); if (p != was) { Go(p, was); move = p.DistanceTo(was); } var before = cam.State4Test.Now; await Frames(1); if (stage.Eye != cam) continue;
            var e = cam.Position; var q = new Vector2(e.X, e.Z); var (now, _) = cam.State4Test; string what = ""; void Say(int n, bool wrong, string s) { if (!wrong) return; bad[n]++; if (what == "") what = s; }
            Say(0, !e.IsFinite() || e.Y < cam.Floor(q) + 1.1f, $"{e.Y - cam.Floor(q):0.0} over the ground"); Say(1, stage.Plan4Test!.Kind.Roofed && cam.At.Room == 0 && e.Y > stage.Plan4Test.Roof(q) - 5, "in the ceiling"); Say(2, cam.At.Solid?.Invoke(e) == true, "in the rock"); Say(3, cam.At.On.DistanceTo(now.On) > cam.At.Reach * 1.5f + 1, "outside");
            Say(4, e.Y < cam.Top(q) - 1 && cam.Top(q) < 5000, "in a house"); float leap = e.DistanceTo(eye) / Math.Max(now.Away, 20); if (leap > worst) worst = leap; Say(5, leap > .25f && move + lately < 5, $"leaps {e.DistanceTo(eye):0} m at {now.Away:0} away (hand {move:0} px, turned {now.Az - before.Az:0.0} {now.Down - before.Down:0.0}, on {now.On.DistanceTo(before.On):0} m)"); if (what != "" && (what != "in a house" ? still++ < 6 : i % 25 == 0)) GD.Print($"monkey {stage.Region} {seed} frame {i}: {what}; eye {e:0} on {now.On:0} az {now.Az:0} down {now.Down:0} away {now.Away:0} was {before.Away:0} close {cam.Close4Test:0.00} buttons {string.Join("+", held)} key {key} wheel {wheel * up}; {cam.More4Test}"); eye = e; lately = move;
        }
        foreach (var b in held) Press(b, false, p); if (key is { } last) Hold(last, false); GD.Print($"monkey {stage.Region} {seed}: {count} frames, {bad[0]} under the ground, {bad[1]} in the ceiling, {bad[2]} in rock, {bad[3]} outside, {bad[4]} in houses, {bad[5]} leaps, the largest {worst:0.00} of the distance");
    }

    public override void _Input(InputEvent e) { if (e is InputEventMouse m) at = m.Position; if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } b) { int bit = 1 << (int)b.ButtonIndex; buttons = b.Pressed ? buttons | bit : buttons & ~bit; if (b.Pressed) held = See(at) ?? default; } }
    Vector3 held;
    /// <summary>What is seen at a point of the picture: ground or roof, by going along the ray in small steps.</summary>
    Vector3? See(Vector2 p)
    {
        if (stage.Eye is not { } cam) return null; var from = cam.Position; var d = Ray(cam.Basis, cam.Fov, p, stage.Size); bool In(float x) { var q = from + d * x; return q.Y < cam.Top(new(q.X, q.Z)); } float was = 0; for (float x = 1; x < 9000; x += Math.Max(.3f, x * .002f)) { if (In(x)) { for (int i = 0; i < 20; i++) { float mid = (was + x) / 2; if (In(mid)) x = mid; else was = mid; } return from + d * x; } was = x; } return null;
    }
    static Vector3 Ray(Basis b, float fov, Vector2 p, Vector2 size) { float k = 2 * MathF.Tan(Mathf.DegToRad(fov) / 2) / size.Y; return (b * new Vector3((p.X - size.X / 2) * k, (size.Y / 2 - p.Y) * k, -1)).Normalized(); }
    public override void _Process(double delta)
    {
        if (file == null || stage.Eye is not { } cam) return; t += delta; var p = cam.Position; var b = cam.Basis; var (now, want) = cam.State4Test; var q = new Vector2(p.X, p.Z);
        float[] all = [(float)t, (float)delta, at.X, at.Y, buttons, p.X, p.Y, p.Z, b.X.X, b.X.Y, b.X.Z, b.Y.X, b.Y.Y, b.Y.Z, b.Z.X, b.Z.Y, b.Z.Z, cam.Fov, now.On.X, now.On.Y, now.Az, now.Down, now.Away, want.On.X, want.On.Y, want.Az, want.Down, want.Away, cam.Floor(q), cam.Top(q), stage.Size.X, stage.Size.Y, held.X, held.Y, held.Z];
        file.WriteLine(string.Join(' ', all.Select(x => x.ToString("G9", System.Globalization.CultureInfo.InvariantCulture))));
    }
    public override void _ExitTree() => file?.Dispose();
}
#endif
