#if DEBUG
using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// Drives the game from a text file, one command per line, for tests and screenshots. Not part of release builds.
/// menu | match Mars|Luna|Core|System TURNS HOUSES SEED [Augustus..] | auto N (computer plays your seat) | select ID | focus ID | world Mars|none | flat on|off
/// window circle|rivals|reforms|news | dialog help|pause|end|decide KEY | orders (computer fills in your orders) | reveal | endturn | close
/// still (hide the slow 3D map and show /tmp/still.png instead) | fast [SCALE|off] (3D without smoothing at a part of the size, for quicker tests) | stats LABEL (prints the draw calls) | size W H | click X Y | move X Y | key NAME | wait FRAMES | settle | shot PATH.png | quit
/// </summary>
public partial class Dev : Node
{
    public Main Main = null!; public string File = "";
    GameScreen? G => Main.Screen as GameScreen;
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    public override async void _Ready()
    {
        await Frames(1);
        foreach (var line in System.IO.File.ReadAllLines(File))
        {
            var a = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0 || a[0][0] == '#') continue; GD.Print("> ", line);
            try { await Do(a); } catch (Exception e) { GD.PushError(e.ToString()); }
        }
    }
    static List<IReadOnlyList<Order>> All(RedRising.Rules.Engine e) => e.S.Houses.Select(h => (IReadOnlyList<Order>)(h.Alive ? Ai.Decide(e.View(h.Seat), e.S.Config.Seed) : [])).ToList();
    async Task Do(string[] a)
    {
        switch (a[0])
        {
            case "menu": Main.ShowMenu(); break;
            case "match":
            {
                var map = Enum.Parse<MapSize>(a[1]); int turns = int.Parse(a[2]), n = int.Parse(a[3]); ulong seed = ulong.Parse(a[4]); var me = a.Length > 5 ? Enum.Parse<HouseId>(a[5]) : HouseId.Augustus;
                var seats = Enum.GetValues<HouseId>().Where(h => h != me).Take(n - 1).Select(h => new Seat(h, false)).Prepend(new Seat(me, true)).ToList();
                var e = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = map, Seed = seed, Turns = Math.Max(40, turns * 2), Seats = seats }); for (int t = 0; t < turns && !e.S.Over; t++) e.Resolve(All(e)); Main.Start(new LocalMatch(e)); break;
            }
            case "auto": for (int i = 0; i < int.Parse(a[1]) && !G!.V.Over; i++) { await Do(["orders"]); G!.EndTurn(); await Frames(2); } break;
            case "orders": G!.CloseModal(); G.Orders.Clear(); foreach (var o in Ai.Decide(G.V, 5)) G.Give(o); break;
            case "endturn": G!.EndTurn(); break;
            case "select": G!.Select(int.Parse(a[1])); break;
            case "focus": G!.Select(int.Parse(a[1]), true); break;
            case "world": G!.Map.ShowWorld(a[1] == "none" ? null : Enum.Parse<World>(a[1]), true); break;
            case "flat": G!.Map.Flat = a[1] == "on"; G.Refresh(); break;
            case "window": G!.Open(a[1] switch { "circle" => new CircleWindow(), "rivals" => new RivalsWindow(), "reforms" => new ReformsWindow(), _ => new NewsWindow() }); break;
            case "dialog": if (a[1] == "help") Dialogs.Help(G!, true, () => { }); else if (a[1] == "pause") Dialogs.Pause(G!); else if (a[1] == "end") Dialogs.End(G!); else { var d = new Decision { Id = 9999, Key = a[2], FromHouse = G!.V.Rivals[0].Seat }; G.V.Me.Decisions.Add(d); Dialogs.Decide(G, d); } break;
            case "close": G!.CloseModal(); break;
            case "still":
            {
                G!.Map.Visible = false; var img = Image.LoadFromFile("/tmp/still.png"); var t = new TextureRect { Texture = ImageTexture.CreateFromImage(img), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered }; G.Add(t); G.MoveChild(t, 0); t.Fill(); break;
            }
            case "hud": foreach (var c in G!.GetChildren().OfType<Control>().Where(c => c != G.Map)) c.Visible = a[1] == "on" && c.GetChildCount() > 0; break;
            case "fast": { bool off = a.Length > 1 && a[1] == "off"; GetViewport().Msaa3D = off ? Viewport.Msaa.Msaa4X : Viewport.Msaa.Disabled; GetViewport().Scaling3DScale = off ? 1 : a.Length > 1 ? float.Parse(a[1]) : .5f; break; }
            case "stats": await Frames(2); GD.Print($"stats {string.Join(' ', a.Skip(1))}: {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} draw calls, {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} primitives, {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0} ms"); break;
            case "size": GetWindow().Size = new(int.Parse(a[1]), int.Parse(a[2])); await Frames(4); break;
            case "move": Input.WarpMouse(new(float.Parse(a[1]), float.Parse(a[2]))); Input.ParseInputEvent(new InputEventMouseMotion { Position = new(float.Parse(a[1]), float.Parse(a[2])), GlobalPosition = new(float.Parse(a[1]), float.Parse(a[2])) }); break;
            case "click": foreach (bool down in new[] { true, false }) { var p = new Vector2(float.Parse(a[1]), float.Parse(a[2])); Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = MouseButton.Left, Pressed = down }); await Frames(2); } break;
            case "key": Input.ParseInputEvent(new InputEventKey { Keycode = Enum.Parse<Key>(a[1]), Pressed = true }); await Frames(2); break;
            case "wait": await Frames(int.Parse(a[1])); break;
            case "settle": { int n = 0; do { await Frames(3); n += 3; } while (G is { } g && g.Map.Visible && (g.Map.Flying || !g.Map.Ready4Test) && n < 400); await Frames(20); break; }
            case "shot": await Frames(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(a[1]); break;
            case "quit": GetTree().Quit(); break;
            default: GD.PushError("unknown command " + a[0]); break;
        }
    }
}
#endif
