using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>A test bench for the map. It reads commands from a file: godot --path . -- script.txt</summary>
public partial class Main : Control
{
    readonly MapStage map = new(); GameState? state; readonly Queue<string> script = []; double wait; int frames;
    public override async void _Ready()
    {
        GetWindow().MinSize = new(400, 300);
        AddChild(map); map.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        map.Picked += r => { GD.Print("picked ", r, " ", Lore.Regions[r].Name); map.Selected = r; map.Refresh(); }; map.WorldChanged += () => GD.Print("world ", map.Current?.ToString() ?? "none");
        var args = OS.GetCmdlineUserArgs(); if (args.Length == 0) { Match(MapSize.System, 14); return; }
        foreach (var line in System.IO.File.ReadAllLines(args[0])) if (line.Trim().Length > 0 && line[0] != '#') await Do(line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    void Match(MapSize size, int turns, ulong seed = 5)
    {
        HouseId[] ids = [HouseId.Augustus, HouseId.Bellona, HouseId.Lune, HouseId.Julii, HouseId.Raa, HouseId.Telemanus];
        var m = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = size, Turns = 60, Seed = seed, Seats = ids.Take(Lore.MaxHouses(size)).Select((h, i) => new Seat(h, i == 0)).ToList() });
        for (int t = 0; t < turns && !m.S.Over; t++) m.Resolve(m.S.Houses.Select(h => (IReadOnlyList<Order>)(h.Alive ? Ai.Decide(m.View(h.Seat), (ulong)(t * 31 + h.Seat)) : [])).ToList());
        state = m.S; if (size == MapSize.System) for (int i = 0; i < 39; i += 7) state.Regions[i].Owner = i % 2 == 0 ? Region.Rebels : state.Regions[i].Owner;
        map.View = PlayerView.For(state, 0); map.Orders = []; map.Refresh();
    }
    async Task Do(string[] a)
    {
        GD.Print("> ", string.Join(' ', a));
        switch (a[0])
        {
            case "match": Match(Enum.Parse<MapSize>(a[1]), int.Parse(a[2]), a.Length > 3 ? ulong.Parse(a[3]) : 5); break;
            case "rising": state!.RisingPublic = true; for (int i = 0; i < state.Regions.Count; i++) { state.Regions[i].Rising = 20 + i * 13 % 70; state.Houses[0].Watched[i] = 99; } map.View = PlayerView.For(state, 0); map.Refresh(); break;
            case "world": map.ShowWorld(a[1] == "none" ? null : Enum.Parse<World>(a[1]), a.Length > 2); break;
            case "flat": map.Flat = a[1] == "on"; break;
            case "clear": { var s = map.Size; map.Clear = a.Length < 5 ? default : new Rect2(float.Parse(a[1]), float.Parse(a[2]), s.X - float.Parse(a[1]) - float.Parse(a[3]), s.Y - float.Parse(a[2]) - float.Parse(a[4])); break; }
            case "size": GetWindow().Size = new(int.Parse(a[1]), int.Parse(a[2])); await Frames(4); break;
            case "select": map.Selected = int.Parse(a[1]); map.Refresh(); break;
            case "focus": map.Focus(int.Parse(a[1])); break;
            case "showcase": map.Showcase = a[1] == "on"; break;
            case "orders": map.Orders = a.Skip(1).Select(x => { var p = x.Split(','); return new Order(p[0] == "rain" ? OrderKind.IronRain : OrderKind.March) { From = int.Parse(p[1]), Region = int.Parse(p[2]), Amount = int.Parse(p[3]) }; }).ToList(); map.Refresh(); break;
            case "wait": await Frames(int.Parse(a[1])); break;
            case "settle": { int n = 0; do { await Frames(3); n += 3; } while ((map.Flying || !map.Ready4Test) && n < 400); await Frames(a.Length > 1 ? int.Parse(a[1]) : 22); break; }
            case "shot": await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng("/tmp/map3d/" + a[1] + ".png"); break;
            case "picktest": GD.Print(map.PickTest()); break;
            case "fps": { ulong t0 = Time.GetTicksUsec(); await Frames(4); GD.Print("ms per frame ", (Time.GetTicksUsec() - t0) / 4000.0, "  draw calls ", RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), "  video memory MB ", RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576); break; }
            case "state": GD.Print(map.State4Test); break;
            case "msaa": GetViewport().Msaa3D = (Viewport.Msaa)int.Parse(a[1]); break;
            case "quit": GetTree().Quit(); break;
        }
    }
}
