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
/// city monkey SEED FRAMES (somebody without any plan) | city time (what the camera costs in a frame) | city hands (everything that a hand may expect in this city, with a line BAD for whatever is wrong, see tools/check_city.sh)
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
            case "monkey": await me.Monkey(int.Parse(a[2]), int.Parse(a[3])); break; case "hands": await me.Hands(); break; case "time": me.Cost(); break;
            case "pull": await me.Pull(new(F(a[2]), F(a[3])), new(F(a[4]), F(a[5])), int.Parse(a[6]), a.Length > 7 ? Enum.Parse<MouseButton>(a[7]) : MouseButton.Left, a.Length > 8 ? int.Parse(a[8]) : 0); break;
        }
    }
    static MouseButtonMask Mask(MouseButton b) => b switch { MouseButton.Left => MouseButtonMask.Left, MouseButton.Right => MouseButtonMask.Right, _ => MouseButtonMask.Middle };
    MouseButtonMask down;
    /// <summary>A place of the city as the window counts it.</summary>
    Vector2 Out(Vector2 p) => stage.GetViewport().GetFinalTransform() * p;
    void Press(MouseButton b, bool on, Vector2 p) { down = on ? down | Mask(b) : down & ~Mask(b); Input.ParseInputEvent(new InputEventMouseButton { Position = Out(p), GlobalPosition = Out(p), ButtonIndex = b, Pressed = on, ButtonMask = down }); }
    void Wheel(int up, Vector2 p) { foreach (bool on in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { Position = Out(p), GlobalPosition = Out(p), ButtonIndex = up > 0 ? MouseButton.WheelUp : MouseButton.WheelDown, Pressed = on, ButtonMask = down, Factor = 1 }); }
    void Go(Vector2 p, Vector2 was) => Input.ParseInputEvent(new InputEventMouseMotion { Position = Out(p), GlobalPosition = Out(p), Relative = Out(p) - Out(was), ButtonMask = down });
    async Task Pull(Vector2 from, Vector2 to, int n, MouseButton b, int hold) { Go(from, from); await Frames(1); Press(b, true, from); await Frames(1); var was = from; for (int i = 1; i <= n; i++) { var p = from.Lerp(to, i / (float)n); Go(p, was); was = p; await Frames(1); } await Frames(hold); Press(b, false, to); await Frames(1); }

    void Hold(Key k, bool on) => Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = on });
    Action? each;   // looks at the camera in every frame, after it has moved
    Vector2 Seen(Vector3 p) { var cam = stage.Eye!; var d = cam.Basis.Inverse() * (p - cam.Position); float k = stage.Size.Y / 2 / MathF.Tan(MapGeo.Rad(cam.Fov) / 2); return stage.Size / 2 + new Vector2(d.X, -d.Y) / Math.Max(-d.Z, .01f) * k; }

    void Cost()
    {
        var cam = stage.Eye!; var (home, _) = cam.State4Test; var said = new List<string>(); void Time(string what, Action<int> each) { var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 600; i++) { each(i); cam.Follow(1 / 60f, 10); } said.Add($"{what} {w.Elapsed.TotalMilliseconds / 600:0.000}"); }
        foreach (float away in new[] { home.Away, 140, 12 }) { cam.Jump(home.Az, home.Down, away, home.On); Time($"at {away:0} m: rest", _ => { }); cam.Take(new(0, -.2f)); Time("drag", i => cam.Pull(new(MathF.Sin(i * .05f) * .2f, -.2f))); cam.Let(); Time("turn", _ => cam.Turn(.5f, 0)); Time("a notch in every frame", i => { cam.Notches(i / 20 % 2 == 0 ? .05f : -.05f); cam.Aim(new(.1f, -.2f)); }); } GD.Print($"camera {stage.Region}, ms in a frame: {string.Join(", ", said)}"); cam.Jump(home.Az, home.Down, home.Away, home.On);
    }

    async Task Hands()
    {
        int bad = 0; void Want(bool good, string what) { if (good) return; bad++; GD.Print($"BAD city {stage.Region}: {what}"); } var size = stage.Size; Vector2 P(float x, float y) => size * new Vector2(x, y); (bool rolls, float wheel, bool backwards, bool mirrored) = (Settings.Rolls, Settings.Wheel, Settings.Backwards, Settings.Mirrored); (Settings.Rolls, Settings.Wheel, Settings.Backwards, Settings.Mirrored) = (false, 1, false, false);
        var home = stage.Eye!.State4Test.Now; async Task Home() { stage.View4Test(home.Az, home.Down, home.Away, home.On.X, home.On.Y); stage.Eye!.Touch(true); Go(P(.5f, .5f), P(.5f, .5f)); await Frames(20); }
        // What was grabbed stays under the pointer: less than a pixel away in the inner part of the picture, and less than three elsewhere.
        await Home(); float worst = 0;
        foreach (var (from, to, most) in new[] { (P(.5f, .55f), P(.62f, .64f), 1f), (P(.55f, .6f), P(.4f, .56f), 1f), (P(.45f, .6f), P(.5f, .7f), 1f), (P(.15f, .9f), P(.35f, .7f), 3f), (P(.85f, .7f), P(.65f, .92f), 3f) })
        {
            await Home(); float slip = 0; int held = 0, all = 0; Vector3? was = null; each = () => { if ((down & MouseButtonMask.Left) == 0) return; all++; if (stage.Eye is not { Held4Test: { } h } cam || !cam.Holds4Test) return; if (was == null || h == was || -Ray(cam.Basis, cam.Fov, at, stage.Size).Y < .14f || cam.Edge4Test) held++; else GD.Print($"lost on {cam.State4Test.Now.On:0} reach {cam.At.Reach:0} of {cam.At.On:0} {cam.State4Test.Now.Away:0} at {at:0} {was:0.0} to {h:0.0} eye {cam.Position:0.0} close {cam.Close4Test:0.00} {cam.More4Test}"); was = h; if (Seen(h).DistanceTo(at) is var x && x > slip) { slip = x; if (x > most) GD.Print($"slip {x:0.0} at {at:0} eye {cam.Position:0.0} {cam.More4Test}"); } }; await Pull(from, to, 24, MouseButton.Left, 12); each = null; worst = Math.Max(worst, slip);
            Want(slip < most, $"the ground slips {slip:0.0} px from the pointer between {from:0} and {to:0}"); Want(held >= all - 4, $"the ground was lost in {all - held} of {all} frames between {from:0} and {to:0}");
        }
        // The turn is drawn in the same frame as the hand moves.
        await Home(); float az = stage.Eye.State4Test.Now.Az, late = 0; each = () => { var (now, want) = stage.Eye!.State4Test; late = Math.Max(late, Math.Abs(now.Az - want.Az) + Math.Abs(now.Down - want.Down)); }; await Pull(P(.5f, .5f), P(.6f, .52f), 20, MouseButton.Right, 6); each = null; Want(late < .01f, $"the turn is {late:0.00} degrees behind the hand"); float turned = stage.Eye.State4Test.Now.Az - az; Want(Math.Abs(turned - size.X * .1f * .22f) < 1, $"a turn of {turned:0.0} degrees for a tenth of the picture");
        Settings.Mirrored = true; az = stage.Eye.State4Test.Now.Az; await Pull(P(.5f, .5f), P(.6f, .5f), 20, MouseButton.Middle, 6); Settings.Mirrored = false; Want(stage.Eye.State4Test.Now.Az < az - 5, "the mirrored turn goes the wrong way");
        // A press changes nothing, and neither does another button in the middle of a drag while the hand rests.
        await Home(); var still = stage.Eye.Position; float moved = 0; each = () => moved = Math.Max(moved, stage.Eye!.Position.DistanceTo(still) / stage.Eye.State4Test.Now.Away); foreach (var b in new[] { MouseButton.Right, MouseButton.Middle, MouseButton.Left }) { Press(b, true, P(.7f, .3f)); await Frames(4); Go(P(.7f, .3f) + new Vector2(3, 0), P(.7f, .3f)); await Frames(3); Press(b, false, P(.7f, .3f) + new Vector2(3, 0)); await Frames(4); } each = null; Want(moved < 1e-4f, $"a press moves the camera by {moved:0.0000} of the distance");
        await Home(); Go(P(.5f, .6f), P(.5f, .6f)); await Frames(1); Press(MouseButton.Left, true, P(.5f, .6f)); await Frames(1); Go(P(.55f, .62f), P(.5f, .6f)); await Frames(30); still = stage.Eye.Position; moved = 0; each = () => moved = Math.Max(moved, stage.Eye!.Position.DistanceTo(still) / stage.Eye.State4Test.Now.Away);
        foreach (var (b, on) in new[] { (MouseButton.Right, true), (MouseButton.Left, false), (MouseButton.Left, true), (MouseButton.Right, false), (MouseButton.Middle, true), (MouseButton.Middle, false), (MouseButton.Left, false) }) { Press(b, on, P(.55f, .62f)); await Frames(5); } each = null; Want(moved < 5e-3f, $"other buttons in the middle of a drag move the camera by {moved:0.0000} of the distance");
        // Nothing lights up before the pointer itself has moved a little.
        Go(P(.55f, .62f) + new Vector2(2, 0), P(.55f, .62f)); await Frames(2); Want(stage.Rests4Test, "2 px after a drag the city already looks for something under the pointer"); Go(P(.55f, .62f) + new Vector2(9, 0), P(.55f, .62f)); await Frames(2); Want(!stage.Rests4Test, "9 px after a drag the city still looks for nothing");
        // A throw rolls on, and the next press stops it.
        foreach (bool on in new[] { true, false }) { Settings.Rolls = on; await Home(); await Pull(P(.4f, .6f), P(.55f, .6f), 8, MouseButton.Left, 0); still = stage.Eye.Position; await Frames(8); float far = stage.Eye.Position.DistanceTo(still) / home.Away; Want(on ? far > .01f : far < 5e-3f, $"the city rolls {far:0.000} of the distance after a throw, with rolling {(on ? "on" : "off")}"); if (!on) continue; Press(MouseButton.Left, true, P(.55f, .6f)); await Frames(2); still = stage.Eye.Position; await Frames(8); Press(MouseButton.Left, false, P(.55f, .6f)); await Frames(4); Want(stage.Eye.Position.DistanceTo(still) < home.Away * 5e-3f, "a press does not stop what rolls"); }
        // Wheel and keys.
        await Home(); Wheel(1, P(.5f, .6f)); await Frames(40); float near = stage.Eye.State4Test.Now.Away; Want(near < home.Away * .9f, "a notch does not lead nearer"); Settings.Backwards = true; Wheel(1, P(.5f, .6f)); await Frames(40); Settings.Backwards = false; Want(stage.Eye.State4Test.Now.Away > near * 1.08f, "the wheel does not turn round"); await Home(); Hold(Key.Equal, true); Hold(Key.Equal, false); await Frames(40); Want(Math.Abs(stage.Eye.State4Test.Now.Away / near - 1) < .02f, "plus is not a notch of the wheel");
        await Home(); az = stage.Eye.State4Test.Want.Az; Hold(Key.E, true); await Frames(30); Hold(Key.E, false); await Frames(30); turned = stage.Eye.State4Test.Now.Az - az; Want(turned is > 25 and < 65, $"E turns the city by {turned:0} degrees in half a second"); Want(stage.Region >= 0 && !stage.Leaving4Test, "E leads out of the city");
        // The way to another place of the city takes the ground out of the hand.
        if (stage.Plan4Test!.Stops.Count > 1)
        {
            await Home(); var p = P(.5f, .6f); Go(p, p); Press(MouseButton.Left, true, p); await Frames(1); Go(p + new Vector2(40, 0), p); await Frames(3); Want(stage.Eye.Held4Test != null, "a drag holds nothing"); Hold(Key.Pagedown, true); Hold(Key.Pagedown, false); await Frames(100); Go(p + new Vector2(90, 0), p); await Frames(4); Want(stage.Stop == 1 && stage.Eye.Held4Test == null, "a drag goes on in another place of the city"); Press(MouseButton.Left, false, p); await Frames(4); stage.Stop4Test(0); await Frames(4);
        }
        // The way out takes the same number of notches in every rhythm.
        var counts = new List<int>(); foreach (int every in new[] { 4, 10, 24, 36 })
        {
            await Home(); for (int i = 0; i < 60 && stage.Eye!.State4Test.Want.Away < stage.Eye.Widest * .985f; i++) { Wheel(-1, P(.5f, .5f)); await Frames(3); } await Frames(100); Want(!stage.Leaving4Test, "the way to the widest view already leads out"); int n = 0; while (n < 9 && !stage.Leaving4Test) { Wheel(-1, P(.5f, .5f)); n++; await Frames(2); if (n == 1) Want(stage.Eye!.State4Test.Want.Away > stage.Eye.Widest * 1.01f, "the picture does not give way at the border"); if (!stage.Leaving4Test) await Frames(every - 2); } counts.Add(n); stage.Leaving4Test = false; await Frames(60);
        }
        Want(counts.All(n => n == (int)Border.Notches), $"notches of the way out in four rhythms: {string.Join(' ', counts)}");
        // From the ground of a street up and out it is not a long way, and the eye rises from the first notches on.
        var ways = new List<string>(); foreach (var spot in new[] { P(.5f, .55f), P(.35f, .6f), P(.62f, .5f), P(.5f, .75f) })
        {
            await Home(); int n = 0, back = 0; for (float was = 0; n < 60 && stage.Eye!.State4Test.Want.Away is var away && away != was; n++) { was = away; Wheel(1, spot); await Frames(3); } await Frames(60); float low = stage.Eye!.Position.Y, high = 0;
            while (back < 60 && !stage.Leaving4Test) { Wheel(-1, spot); back++; await Frames(8); if (back == 8 && !stage.Leaving4Test) high = stage.Eye!.Position.Y - low; } if (back > 31 || back - n > 8 || back > 22 && high < 5) ways.Add($"{n} in, {back} out, {high:0.0} m higher after eight of them"); stage.Leaving4Test = false; await Frames(60);
        }
        Want(ways.Count == 0, $"the way out of a street is long: {string.Join("; ", ways)}");
        // The first touch ends the arrival, and the camera goes on without a leap.
        foreach (string by in new[] { "nothing", "a drag", "a turn", "a notch", "a key" })
        {
            stage.Arrive4Test(); await Frames(2); Wheel(1, P(.5f, .6f)); await Frames(38); Want(!stage.Ready4Test, "a late notch of the dive ends the arrival"); var last = stage.Eye!.Position; float step = 0, most = 0; bool touched = false; each = () => { float far = stage.Eye!.Position.DistanceTo(last); last = stage.Eye.Position; if (touched) most = Math.Max(most, far); else step = far; }; await Frames(3); touched = true;
            switch (by) { case "a drag": await Pull(P(.5f, .6f), P(.503f, .603f), 4, MouseButton.Left, 20); break; case "a turn": await Pull(P(.5f, .6f), P(.503f, .603f), 4, MouseButton.Right, 20); break; case "a notch": Wheel(1, P(.5f, .5f)); break; case "a key": Hold(Key.D, true); await Frames(1); Hold(Key.D, false); break; } await Frames(20); each = null; Want(stage.Ready4Test == (by != "nothing"), $"after {by} the arrival {(by == "nothing" ? "is over too early" : "goes on")}"); Want(most < step * 1.6f + stage.Eye.State4Test.Now.Away * (by is "nothing" or "a key" ? .004f : by == "a notch" ? .05f : .03f), $"{by} in the arrival makes the camera leap: {most:0.0} m in a frame after {step:0.0}");
        }
        await Home(); (Settings.Rolls, Settings.Wheel, Settings.Backwards, Settings.Mirrored) = (rolls, wheel, backwards, mirrored); var wild = await Monkey(1, 900); Want(wild is { } w && w[0] + w[1] + w[3] == 0, "somebody without a plan gets out of the city"); GD.Print($"HANDS {stage.Region}: {bad} bad, the ground slips {worst:0.00} px at most");
    }

    /// <summary>Somebody who presses, drags, turns, throws and zooms without any plan. The camera has to stay above the ground, out of the rock and near the city, and it must never leap.</summary>
    async Task<int[]?> Monkey(int seed, int count)
    {
        var dice = new Random(seed); var p = stage.Size / 2; int[] bad = new int[6]; float worst = 0, lately = 0; var cam = stage.Eye!; Vector3 eye = cam.Position; int still = 0;
        MouseButton[] all = [MouseButton.Left, MouseButton.Right, MouseButton.Middle]; var held = new HashSet<MouseButton>(); Vector2 way = default; Key? key = null; int wheel = 0, up = 1; float move = 0;
        for (int i = 0; i < count; i++)
        {
            if (stage.Eye != cam) { GD.Print($"monkey {stage.Region} {seed}: left the city after {i} frames"); return null; } move = 0;
            if (i % 12 == 0) way = Vector2.FromAngle(dice.NextSingle() * MathF.Tau) * (dice.NextSingle() < .3f ? 0 : dice.NextSingle() * 60);
            if (dice.NextSingle() < .04f) { var b = all[dice.Next(3)]; if (held.Remove(b)) Press(b, false, p); else { held.Add(b); Press(b, true, p); } }
            if (dice.NextSingle() < .02f) (wheel, up) = (dice.Next(1, 9), dice.NextSingle() < .55f ? 1 : -1); if (wheel > 0 && i % 3 == 0 && (up > 0 || cam.State4Test.Want.Away < cam.Widest * .9f)) { wheel--; Wheel(up, p); }
            if (dice.NextSingle() < .015f) { if (key is { } old) Hold(old, false); key = key == null ? new[] { Key.W, Key.A, Key.S, Key.D, Key.Q, Key.E }[dice.Next(6)] : null; if (key is { } k) Hold(k, true); }
            var was = p; p = (p + way).Clamp(new(60, 60), stage.Size - new Vector2(60, 60)); if (p != was) { Go(p, was); move = p.DistanceTo(was); } var before = cam.State4Test.Now; await Frames(1); if (stage.Eye != cam) continue;
            var e = cam.Position; var q = new Vector2(e.X, e.Z); var (now, _) = cam.State4Test; string what = ""; void Say(int n, bool wrong, string s) { if (!wrong) return; bad[n]++; if (what == "") what = s; }
            Say(0, !e.IsFinite() || e.Y < cam.Floor(q) + 1.1f, $"{e.Y - cam.Floor(q):0.0} over the ground"); Say(1, stage.Plan4Test!.Kind.Roofed && cam.At.Room == 0 && e.Y > stage.Plan4Test.Roof(q) - 5, "in the ceiling"); Say(2, cam.At.Solid?.Invoke(e) == true, "in the rock"); Say(3, cam.At.On.DistanceTo(now.On) > cam.At.Reach * 1.5f + 1, "outside");
            Say(4, e.Y < cam.Top(q) - 1 && cam.Top(q) < 5000, "in a house"); float leap = e.DistanceTo(eye) / Math.Max(now.Away, 20); if (leap > worst) worst = leap; Say(5, leap > .25f && move + lately < 5, $"leaps {e.DistanceTo(eye):0} m at {now.Away:0} away (hand {move:0} px, turned {now.Az - before.Az:0.0} {now.Down - before.Down:0.0}, on {now.On.DistanceTo(before.On):0} m)"); if (what != "" && (what != "in a house" ? still++ < 6 : i % 25 == 0)) GD.Print($"monkey {stage.Region} {seed} frame {i}: {what}; eye {e:0} on {now.On:0} az {now.Az:0} down {now.Down:0} away {now.Away:0} was {before.Away:0} close {cam.Close4Test:0.00} buttons {string.Join("+", held)} key {key} wheel {wheel * up}; {cam.More4Test}"); eye = e; lately = move;
        }
        foreach (var b in held) Press(b, false, p); if (key is { } last) Hold(last, false); GD.Print($"monkey {stage.Region} {seed}: {count} frames, {bad[0]} under the ground, {bad[1]} in the ceiling, {bad[2]} in rock, {bad[3]} outside, {bad[4]} in houses, {bad[5]} leaps, the largest {worst:0.00} of the distance"); return bad;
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
        if (stage.Eye != null) each?.Invoke();
        if (file == null || stage.Eye is not { } cam) return; t += delta; var p = cam.Position; var b = cam.Basis; var (now, want) = cam.State4Test; var q = new Vector2(p.X, p.Z);
        float[] all = [(float)t, (float)delta, at.X, at.Y, buttons, p.X, p.Y, p.Z, b.X.X, b.X.Y, b.X.Z, b.Y.X, b.Y.Y, b.Y.Z, b.Z.X, b.Z.Y, b.Z.Z, cam.Fov, now.On.X, now.On.Y, now.Az, now.Down, now.Away, want.On.X, want.On.Y, want.Az, want.Down, want.Away, cam.Floor(q), cam.Top(q), stage.Size.X, stage.Size.Y, held.X, held.Y, held.Z];
        file.WriteLine(string.Join(' ', all.Select(x => x.ToString("G9", System.Globalization.CultureInfo.InvariantCulture))));
    }
    public override void _ExitTree() => file?.Dispose();
}
#endif
