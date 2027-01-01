#if DEBUG
using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// Plays the tutorial with a real pointer and real keys. "good" does what the guide asks for. The other ways do something else first: "wrong" clicks and presses at random (any ending gives other dice),
/// "early" ends the turn before every step, "leave" leaves the match and comes back at every step, "help" only ever presses "Do it for me", "sizes" changes the window at every step.
/// </summary>
public partial class TutorialTest : Node
{
    public Main Main = null!; public string Way = "good", Shots = ""; public int Chapter; public bool Talk; Random dice = new(); int tries, all, count, turn; string last = "";
    GameScreen G => (GameScreen)Main.Screen!; Guide? Guide => G.Guide;
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    static readonly Vector2I[] sizes = [new(1600, 900), new(1100, 680), new(1920, 1080), new(2200, 900), new(1280, 720)];

    public async Task Play(int until = 99)
    {
        dice = new(Way.Sum(c => c * 31)); if (Shots != "") RenderingServer.RenderLoopEnabled = false; Main.Start(Chapter < 0 ? LocalMatch.Load(LocalMatch.LessonSave) : Teach.Lesson(Chapter)); await Frames(12); var clock = System.Diagnostics.Stopwatch.StartNew(); string where = "";
        while (!G.V.Over && Guide?.Now is { } s && s.Chapter < until)
        {
            if (count > 130) { GD.Print("BAD: going around in circles"); return; }
            if (clock.Elapsed.TotalSeconds > (Shots == "" ? 95 : 900)) { Guide.Keep(); GD.Print("TIME, go on with chapter 0"); return; }
            if (G.Map.Playing) { G.Map.Skip(); await Frames(4); continue; }
            if (s.Id != last)
            {
                last = s.Id; tries = 0; count++; await Frames(3); GD.Print($"{count,3} {s.Chapter + 1} turn {G.V.Turn,2} {s.Id,-14} {clock.Elapsed.TotalSeconds,5:0} s  words {Guide!.Now!.Say().Split(' ').Length,2}  c{G.V.Me.Credits:0} h{G.V.Me.Helium:0} i{G.V.Me.Influence:0} p{G.V.Mine.Count()} s{G.V.Me.Standing:0} left {Checker.Left(G.V, G.Orders).Command}");
                if (Shots != "") { await Frames(50); await Shot($"{Shots}/{s.Chapter + 1}_{s.Id}.png"); if (Guide?.Now != s) continue; }
                if (Way == "leave") { var plans = G.Orders.Count; var screen = G; Guide!.Keep(); Main.Start(LocalMatch.Load(LocalMatch.LessonSave)); await Frames(8); while (G.Map.Playing) { G.Map.Skip(); await Frames(4); } if (Guide?.Now?.Id != s.Id && s.Id is not ("back" or "visited")) GD.Print($"    BAD: came back to {Guide?.Now?.Id}"); if (G.Orders.Count != plans) GD.Print($"    BAD: {plans} plans before, {G.Orders.Count} after"); continue; }
                if (Way == "sizes") { GetWindow().Size = sizes[count % sizes.Length]; await Frames(6); }
                if (Way == "early" && !G.Busy) { G.EndTurn(); await Frames(5); continue; }
                if (Way.StartsWith("wrong")) { for (int i = 0; i < 7; i++) await Wrong(); while (G.Map.Playing) { G.Map.Skip(); await Frames(4); } continue; }
            }
            if (G.V.Turn != turn) (turn, tries) = (G.V.Turn, 0);
            if (++tries > 40) { GD.Print($"STUCK at {s.Id}: “{Guide!.NowWay?.Do}”, aim {Guide.NowAt}, hovered {GetViewport().GuiGetHoveredControl()?.GetPath()}, turn {G.V.Turn}, since {G.Match.Lesson!.Since}, playing {G.Map.Playing}, screen {G.Size}, world {G.Map.Current}, busy {G.Busy}, flying {G.Map.Flying}, selected {G.Selected}, window {G.Window}, city {G.City}, diving {G.Map.Diving}, flat {G.Map.Flat}, spot {string.Join(" ", G.Map.Clear, Guide.NowWay?.Province is >= 0 and var q ? G.Map.Where(q) : null)}, popovers {string.Join(" ", G.GetChildren().OfType<Popover>().Select(o => (o.Visible, o.GetGlobalRect())))}, target {Guide.NowWay?.Where?.Invoke()?.GetGlobalRect()} hidden by {Hidden(Guide.NowWay?.Where?.Invoke())}, orders {string.Join(" | ", G.Orders)}"); if (DisplayServer.GetName() != "headless") await Shot($"{(Shots == "" ? "/tmp/v3_tutorial" : Shots)}/stuck_{Way}_{s.Id}.png"); return; }
            string now = $"{Guide!.NowWay?.Do}"; await Frames(1); if (Guide?.Now != s) continue;
            if (Guide.Card is { Visible: true, Modulate.A: > 0 } && !G.Map.Flying) { var c = Guide.CardAt; if (Guide.NowAt is { } a && a.Grow(-4).Intersects(c)) GD.Print($"    BAD: the card {c} covers {a} at {s.Id}, “{now}”, screen {G.Size}"); if (!new Rect2(default, G.Size).Encloses(c.Grow(-1))) GD.Print($"    BAD: the card {c} leaves the screen {G.Size} at {s.Id}"); }
            if (now != where) { where = now; if (Talk) GD.Print($"      {now}"); } all++; await Right(s);
        }
        GD.Print($"END {Way}: turn {G.V.Turn}, over {G.V.Over}, winner {G.V.Winner}, outcome {G.V.Outcome}, {count} steps, {all} actions, {clock.Elapsed.TotalSeconds:0} s");
    }
    static string Hidden(Node? n) { for (; n != null; n = n.GetParent()) if (n is CanvasItem { Visible: false }) return n.GetType().Name; return "nothing"; }
    async Task Shot(string file) { RenderingServer.RenderLoopEnabled = true; await Frames(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(file); RenderingServer.RenderLoopEnabled = Shots == ""; }

    // ------------------------------------------------------------ what the guide asks for

    async Task Right(Step s)
    {
        var guide = Guide!; Button? Said(string text) => guide.Card.FindChildren("*", "", true, false).OfType<Button>().FirstOrDefault(b => b.Text == text && b.IsVisibleInTree());
        // A desktop that nobody looks at has no pointer that could rest on something. There the guide has to go on without it.
        if ((Way == "help" || s.Id == "credits" && tries > 2) && s.Done != null) { if ((Said("Do it for me") ?? Said("Go on without it")) is { } b) await Click(b.GetGlobalRect().GetCenter()); else { guide.Hurry(); await Frames(8); } return; }
        if (G.Busy && G.Window == null && Main.FindChildren("*", "", true, false).OfType<RichButton>().LastOrDefault(b => b.GetType().Name == "AnswerRow" && b.IsVisibleInTree() && !b.Disabled) is { } answer) { await Click(answer.GetGlobalRect().GetCenter()); return; }
        // A wrong click can also give the lessons a rest.
        if (G.Match.Lesson!.Paused && !G.Busy) { if (guide.FindChildren("*", "", true, false).OfType<Tile>().FirstOrDefault(b => b.TooltipText.StartsWith("Go on") && b.IsVisibleInTree()) is { } on) await Click(on.GetGlobalRect().GetCenter()); else await Frames(4); return; }
        // Whoever opened something else has to close it first.
        if (G.Busy && G.Window == null) { await Key(Godot.Key.Escape); return; }
        if (s.Done == null && guide.NowWay is not { Do: not "" }) { if (guide.Card.FindChildren("*", "", true, false).OfType<Button>().LastOrDefault(b => b.IsVisibleInTree()) is { Text: not "" } next) await Click(next.GetGlobalRect().GetCenter()); else await Frames(4); return; }
        switch (s.Id)
        {
            // Whatever moves the map counts for a lesson about moving it. Nothing does during a flight and in the moment after it.
            case "turn":
            {
                var c = G.Map.Clear.GetCenter(); var by = new Vector2(45, 5); await Counts("a drag", 30, () => Drag(c, c + by)); await Counts("a drag with the right button", 30, () => Drag(c, c - by, MouseButton.Right)); await Counts("the key D", 10, () => Key(Godot.Key.D, 8)); if (Guide?.Now == s) await Drag(c, c + by); return;
                async Task Counts(string what, float least, Func<Task> way) { if (!await Calm()) return; float was = G.Map.Strokes; await way(); if (G.Map.Strokes - was < least) GD.Print($"    BAD: {what} counts {G.Map.Strokes - was:0} px for the lesson"); }
            }
            case "zoom":
            {
                var c = G.Map.Clear.GetCenter(); await Counts("a notch of the wheel", () => Wheel(c, true, 1)); await Counts("two fingers", async () => { Input.ParseInputEvent(new InputEventMagnifyGesture { Position = GetViewport().GetScreenTransform() * c, Factor = 1.1f }); await Frames(3); }); await Counts("the key +", () => Key(Godot.Key.KpAdd, 3)); if (Guide?.Now == s) await Wheel(c, true, 1); return;
                async Task Counts(string what, Func<Task> way) { if (!await Calm()) return; float was = G.Map.Notches; await way(); if (G.Map.Notches - was < .4f) GD.Print($"    BAD: {what} counts {G.Map.Notches - was:0.0} notches for the lesson"); }
            }
            // The other ways that the card names: the wheel, a double click, and the key.
            case "worlds" when dice.Next(2) == 0 && !G.Map.Flying: await Wheel(G.Map.Clear.GetCenter(), false, 24); return;
            case "back" when dice.Next(2) == 0 && !G.Map.Flying && G.Map.Sphere(World.Mars) is { } red: await Wheel(red.GetCenter(), true, 4); return;
            case "visit" when dice.Next(2) == 0 && G.Selected == Tutorial.Argyre: for (int i = 0; i < 2 && G.City < 0 && G.Map.Where(Tutorial.Argyre) is { } town; i++) { await Click(town); await Click(town, true); await Frames(50); } return;
            case "visited" when dice.Next(3) == 0: await Key(Godot.Key.Backspace); await Frames(20); return;
            case "visited" when dice.Next(2) == 0: await Wheel(G.Map.Clear.GetCenter(), false, 30); await Frames(20); return;
        }
        if (guide.NowAt is { } at)
        {
            var p = at.GetCenter(); if (guide.NowWay!.Province is >= 0 and var r && G.Map.Where(r) is { } marker) p = marker;
            if (s.Id == "credits") { Send(new InputEventMouseMotion(), p); GetViewport().WarpMouse(p); await ToSignal(GetTree().CreateTimer(2), SceneTreeTimer.SignalName.Timeout); var off = G.Map.Clear.GetCenter(); Send(new InputEventMouseMotion(), off); GetViewport().WarpMouse(off); await Frames(12); return; }
            await Click(p);
        }
        else if (G.GetChildren().OfType<Popover>().Any(o => o.Visible)) await Key(Godot.Key.Escape);
        else await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
    }
    void Send(InputEventMouse e, Vector2 at) { var p = GetViewport().GetScreenTransform() * at; e.Position = e.GlobalPosition = p; Input.ParseInputEvent(e); }
    async Task Wheel(Vector2 at, bool closer, int notches) { for (int i = 0; i < notches; i++) { foreach (bool down in new[] { true, false }) Send(new InputEventMouseButton { ButtonIndex = closer ? MouseButton.WheelUp : MouseButton.WheelDown, Pressed = down, Factor = 1 }, at); await Frames(2); } }
    async Task Click(Vector2 at, bool twice = false)
    {
        Send(new InputEventMouseMotion(), at); await Frames(1); foreach (bool down in new[] { true, false }) { Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, ButtonMask = down ? MouseButtonMask.Left : 0, DoubleClick = twice && down }, at); await Frames(2); } await Frames(4);
    }
    async Task Drag(Vector2 a, Vector2 b, MouseButton hand = MouseButton.Left)
    {
        var mask = hand == MouseButton.Left ? MouseButtonMask.Left : MouseButtonMask.Right; Send(new InputEventMouseMotion(), a); await Frames(1); Send(new InputEventMouseButton { ButtonIndex = hand, Pressed = true, ButtonMask = mask }, a);
        for (int i = 1; i <= 10; i++) { Send(new InputEventMouseMotion { Relative = (b - a) / 10, ButtonMask = mask }, a.Lerp(b, i / 10f)); await Frames(1); } Send(new InputEventMouseButton { ButtonIndex = hand, Pressed = false }, b); await Frames(3);
    }
    async Task<bool> Calm() { var s = Guide?.Now; for (int i = 0; i < 200 && G.Map.Flying; i++) await Frames(1); await Frames(16); return !G.Busy && Guide?.Now == s; }
    async Task Key(Key k, int frames = 2) { foreach (bool down in new[] { true, false }) { Input.ParseInputEvent(new InputEventKey { Keycode = k, Pressed = down }); await Frames(frames); } await Frames(2); }

    // ------------------------------------------------------------ what it does not ask for

    async Task Wrong()
    {
        // A dialog other than the lesson's would lead out of the match. Everything on it is tested elsewhere.
        if (G.Busy && G.Window == null && Guide?.Now?.OnDialog != true) { await Key(Godot.Key.Escape); return; }
        switch (dice.Next(11))
        {
            case 0: await Key(new[] { Godot.Key.Escape, Godot.Key.Enter, Godot.Key.R, Godot.Key.C, Godot.Key.F, Godot.Key.N, Godot.Key.M, Godot.Key.S, Godot.Key.Key3, Godot.Key.Key4, Godot.Key.V, Godot.Key.Backspace, Godot.Key.Key0, Godot.Key.E, Godot.Key.Home }[dice.Next(15)]); break;
            case 1: { var c = G.Map.Clear; await Drag(c.Position + new Vector2(dice.NextSingle(), dice.NextSingle()) * c.Size, c.GetCenter(), dice.Next(2) == 0 ? MouseButton.Left : MouseButton.Right); break; }
            case 2: if (G.V.Regions.Where(r => G.Map.Where(r.Id) != null).ToList() is { Count: > 0 } seen && !G.Busy) await Click(G.Map.Where(seen[dice.Next(seen.Count)].Id)!.Value); break;
            case 9: { var c = G.Map.Clear; await Wheel(c.Position + new Vector2(dice.NextSingle(), dice.NextSingle()) * c.Size, dice.Next(2) == 0, 2 + dice.Next(24)); break; }
            case 10: if (G.V.Regions.Where(r => G.Map.Where(r.Id) != null).ToList() is { Count: > 0 } near && !G.Busy) { var p = G.Map.Where(near[dice.Next(near.Count)].Id)!.Value; await Click(p); await Click(p, true); } break;
            case 3: if (!G.Busy && dice.Next(3) == 0) { await Key(Godot.Key.Enter); } break;
            default:
                var some = G.FindChildren("*", "", true, false).OfType<Button>().Where(b => b.IsVisibleInTree() && !b.Disabled && !Guide!.Card.IsAncestorOf(b) && b.Text is not ("Quit game" or "Leave to menu" or "Main menu" or "New match" or "Save game" or "Full screen")).ToList();
                if (some.Count > 0) await Click(some[dice.Next(some.Count)].GetGlobalRect().GetCenter()); break;
        }
    }
}
#endif
