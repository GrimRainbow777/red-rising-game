#if DEBUG
using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// Takes the map in a real hand and says where it does not do what the hand meant: whether what was grabbed stays under the pointer, whether the wheel needs the same number of notches however fast it is turned,
/// whether a province that is looked for comes to the middle, and whether every way back leads to the same view.
/// </summary>
public partial class HandTest : Node
{
    public Main Main = null!; GameScreen G => (GameScreen)Main.Screen!; MapStage Map => G.Map; Vector2 at; int bad;
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    /// <summary>Waits until nothing moves any more.</summary>
    async Task Rest() { for (int i = 0, calm = 0; i < 500 && calm < 4; i++) { await Frames(1); calm = Map.Rests4Test ? calm + 1 : 0; } if (!Map.Rests4Test) Say(false, $"the map does not come to rest: {Map.State4Test}, {Map.View4Test}, {Map.Trip4Test}"); }
    void Say(bool good, string what) { if (!good) bad++; GD.Print(good ? "  good  " : "  BAD   ", what); }

    // ------------------------------------------------------------ the hand

    void Button(MouseButton b, bool down, bool twice = false) => Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = b, Pressed = down, DoubleClick = twice, ButtonMask = !down ? 0 : b == MouseButton.Right ? MouseButtonMask.Right : MouseButtonMask.Left });
    void Go(Vector2 to, MouseButton held = MouseButton.None) { var by = to - at; at = to; Input.ParseInputEvent(new InputEventMouseMotion { Position = to, GlobalPosition = to, Relative = by, ButtonMask = held == MouseButton.Left ? MouseButtonMask.Left : held == MouseButton.Right ? MouseButtonMask.Right : 0 }); }
    async Task Click(Vector2 to, bool twice = false) { Go(to); await Frames(1); for (int i = 0; i < (twice ? 2 : 1); i++) { Button(MouseButton.Left, true, i == 1); await Frames(2); Button(MouseButton.Left, false); await Frames(2); } }
    async Task Wheel(int notches, int every) { for (int i = 0; i < Math.Abs(notches); i++) { Notch(notches > 0); await Frames(every); } }
    void Notch(bool up) { foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = up ? MouseButton.WheelUp : MouseButton.WheelDown, Pressed = down, Factor = 1 }); }
    /// <summary>Drags along a line, and says how far the ground slipped away from the pointer: in the inner part of the globe, on the rest of it, and the greatest step that the globe made in one frame, in degrees.</summary>
    async Task<(float In, float Out, float Step, string Holds, float Jump)> Drag(MouseButton b, int frames, bool rest, params Vector2[] way)
    {
        float inner = 0, outer = 0, step = 0, jump = 0, last = -1; string holds = ""; Go(way[0]); await Frames(2); Button(b, true); await Frames(1); var was = Map.View4Test;
        void Look() { var (what, slip, edge) = Map.Hand4Test; if (what != "") holds = what; if (what is "Globe" or "Flat" && slip >= 0 && edge < 1) { if (edge < .85f) inner = Math.Max(inner, slip); else outer = Math.Max(outer, slip); if (edge < .85f && last >= 0) jump = Math.Max(jump, Math.Abs(slip - last)); last = edge < .85f ? slip : -1; } else last = -1; var now = Map.View4Test; step = Math.Max(step, (float)(Math.Sqrt(Math.Pow(Projection.Wrap(now.Lon - was.Lon), 2) + Math.Pow(now.Lat - was.Lat, 2)) * 180 / Math.PI)); was = now; }
        for (int k = 1; k < way.Length; k++) for (int i = 1; i <= frames; i++) { Go(way[k - 1].Lerp(way[k], MapGeo.Smooth(0, frames, i)), b); await Frames(1); Look(); }
        if (rest) for (int i = 0; i < 8; i++) { await Frames(1); Look(); } Button(b, false); await Frames(2); return (inner, outer, step, holds, jump);
    }

    /// <param name="only">The names of the parts with commas between them, or nothing for all of them.</param>
    public async Task Run(string only = "")
    {
        if (DisplayServer.GetName() == "headless") Godot.Engine.MaxFps = 0;   // without a picture the time runs as fast as it can
        var clock = System.Diagnostics.Stopwatch.StartNew(); Map.Flat = false; Map.ShowWorld(World.Mars); await Rest(); var mid = Map.Mid4Test; float R = Map.Sphere4Test;
        foreach (var (name, part) in new (string, Func<Task>)[] { ("drags", () => Drags(mid, R)), ("clicks", () => Pointer(mid, R)), ("zooms", () => Zooms(mid, R)), ("flights", Flights), ("finds", Finds), ("backs", Backs), ("notches", () => Notches(mid)), ("replays", () => Replays(mid)), ("orbits", Orbits), ("settings", () => Choices(mid)), ("page", Page), ("path", Path) }) if (only == "" || only.Split(',').Contains(name)) { GD.Print(name); await part(); GD.Print($"        {clock.Elapsed.TotalSeconds:0} s"); }
        GD.Print($"HANDS {(bad == 0 ? "good" : $"{bad} BAD")}, {clock.Elapsed.TotalSeconds:0} s");
    }
    async Task See(double la, double lo, double near) { Map.Look4Test((float)la, (float)lo, (float)near); await Frames(3); await Rest(); }

    async Task Drags(Vector2 mid, float R)
    {
        foreach (var (name, la, near, frames, way) in new (string, double, double, int, Vector2[])[]
        {
            ("across the middle", 15, 1, 30, [new(-.5f, 0), new(.5f, .1f)]), ("in all directions", 0, 1, 20, [new(-.4f, -.3f), new(.5f, .5f), new(.1f, -.7f), new(-.6f, .2f)]), ("fast", 10, 1, 7, [new(-.6f, .2f), new(.6f, -.2f)]), ("over the edge and back", 15, 1, 30, [new(.5f, 0), new(1.5f, .1f), new(.3f, .1f)]),
            ("tilted far to the north", 45, 1, 30, [new(.2f, -.1f), new(-.3f, .3f)]), ("near", 20, 3, 30, [new(-.7f, -.4f), new(.6f, .5f)]),
        })
        {
            await See(la, -60, near); var (inner, outer, step, holds, jump) = await Drag(MouseButton.Left, frames, true, [.. way.Select(p => mid + p * R)]);
            bool pole = la > 40, edge = name.StartsWith("over"); Say(holds == "Globe" && jump < (edge ? 1.5f : 1) && (edge || inner < (pole ? 3 : 1) && outer < 3) && step < 14, $"globe, {name}: slips {inner:0.00} px in the inner disc, never more than {jump:0.00} in a frame, {outer:0.00} px near the edge, and turns at most {step:0.0} degrees in a frame"); await Rest();
        }
        await See(70, 30, 1); var (_, _, race, _, _) = await Drag(MouseButton.Left, 40, true, mid + new Vector2(-.5f, -.5f) * R, mid + new Vector2(.5f, -.55f) * R); Say(race < 9, $"globe, over a pole: at most {race:0.0} degrees in a frame");
        await See(10, 0, 1); var right = await Drag(MouseButton.Right, 30, true, mid, mid + new Vector2(.4f, .2f) * R); Say(right is { Holds: "Globe", In: < 1 }, $"globe, right button: holds {right.Holds}, slips {right.In:0.00} px");
        Map.Flat = true; await Frames(5); await Rest();
        foreach (float near in new[] { 1f, 2.5f }) { await See(0, 20, near); var (inner, _, _, holds, _) = await Drag(MouseButton.Left, 30, true, mid + new Vector2(-260, -40), mid + new Vector2(200, near > 1 ? 60 : -40)); Say(holds == "Flat" && inner < 3, $"flat map at zoom {near}: slips {inner:0.00} px"); await Rest(); }
        Map.Flat = false; await Frames(5); await Rest();
        // What has no ground is held as a picture.
        foreach (var (w, moon) in new[] { (World.Jupiter, Lore.Callisto), (World.Belt, Lore.Ceres) })
        {
            if (!G.V.Worlds.Contains(w)) continue; Map.ShowWorld(w); await Rest(); var from = Map.Stands4Test(moon); var by = new Vector2(-60, -50); var (_, _, _, holds, _) = await Drag(MouseButton.Left, 30, true, from, from + by); float off = Map.Stands4Test(moon).DistanceTo(from + by); Say(holds == "Picture" && off < 1, $"{w}: {holds}, the moon is {off:0.0} px away from the pointer");
            await Rest(); from = Map.Stands4Test(moon); await Drag(MouseButton.Left, 30, true, from, from + new Vector2(-400, 0)); await Rest(); float far = Map.View4Test.Pan.Length(); Say(far is > 80 and < 160, $"{w}: the picture ends {far:0} px away");
        }
        Map.ShowWorld(World.Mars); await Rest(); await See(0, -130, 2.4); Map.Focus(Lore.Phobos); await Rest(); var phobos = Map.Stands4Test(Lore.Phobos); var sky = await Drag(MouseButton.Left, 30, true, phobos, phobos + new Vector2(-90, 70)); float slip = Map.Stands4Test(Lore.Phobos).DistanceTo(phobos + new Vector2(-90, 70)); Say(sky.Holds == "Picture" && slip < 1, $"Phobos: {sky.Holds}, {slip:0.0} px away from the pointer"); await Rest();
    }

    async Task Pointer(Vector2 mid, float R)
    {
        Map.ShowWorld(World.Mars); await Rest(); await See(15, -60, 1); var was = Map.View4Test;
        Go(mid); await Frames(2); Button(MouseButton.Left, true); await Frames(1); Go(mid + new Vector2(60, 0), MouseButton.Left); await Frames(2); string shape = Map.Shape4Test; Button(MouseButton.Left, false); await Frames(2); Say(shape == "Drag", $"the pointer while dragging: {shape}, and after it: {Map.Shape4Test}"); await Rest();
        await See(15, -60, 1); await Drag(MouseButton.Left, 7, false, mid + new Vector2(-150, 0), mid + new Vector2(150, 0)); var let = Map.View4Test; await Frames(4); int before = G.Selected; Button(MouseButton.Left, true); await Frames(2); var caught = Map.View4Test; Button(MouseButton.Left, false); await Frames(20); var after = Map.View4Test;
        Say(Math.Abs(Projection.Wrap(caught.Lon - let.Lon)) > .02 && after.Lon == caught.Lon && G.Selected == before, $"a throw rolls on by {Far(let, caught):0.0} degrees in four frames, a press stops it (then {Far(caught, after):0.00}), and that is no click");
        await See(15, -60, 1); await Drag(MouseButton.Left, 30, true, mid + new Vector2(-150, 0), mid + new Vector2(150, 0)); let = Map.View4Test; await Frames(30); Say(Far(let, Map.View4Test) < .01, $"a hand that rested before it let go throws nothing: {Far(let, Map.View4Test):0.00} degrees");
        Settings.Rolls = false; await See(15, -60, 1); await Drag(MouseButton.Left, 7, false, mid + new Vector2(-150, 0), mid + new Vector2(150, 0)); let = Map.View4Test; await Frames(30); Say(Far(let, Map.View4Test) < .01, "with rolling switched off nothing rolls"); Settings.Rolls = true;
        // An even stroke of 200 px that is still moving when it lets go: how much of it the globe rolls on.
        async Task<double> On(int frames) { await See(0, -60, 1); var a = mid - new Vector2(100, 0); Go(a); await Frames(2); Button(MouseButton.Left, true); await Frames(1); var from = Map.View4Test; for (int i = 1; i <= frames; i++) { Go(a + new Vector2(200f * i / frames, 0), MouseButton.Left); await Frames(1); } Button(MouseButton.Left, false); await Frames(1); let = Map.View4Test; await Rest(); return Far(let, Map.View4Test) / Far(from, let); }
        double slow = await On(48), even = await On(18), quick = await On(9); Say(slow < .25 && even is > .3 and < .7 && quick is > .8 and < 1.4, $"after 200 px the globe rolls on by {slow:P0} of the way when the hand took .8 s, {even:P0} after .3 s, {quick:P0} after .15 s");
        // A double click comes nearer first, and leads into the city from there.
        await See(-40, 7, 1); await Click(Map.Stands4Test(7), true); await Rest(); var near = Map.View4Test; Say(G.City < 0 && near.Zoom > 2.1 && Map.Stands4Test(7).DistanceTo(Map.Mid4Test) < 8, $"double click on Argyre: zoom {near.Zoom:0.00}, {Map.Stands4Test(7).DistanceTo(Map.Mid4Test):0.0} px from the middle"); await Frames(30);
        await Click(Map.Stands4Test(7) + new Vector2(30, 30), true); await Frames(3); Say(Map.Trip4Test.Diving == 7, $"the next one dives to {Map.Trip4Test.Diving}"); Map.Up(); await Rest(); var up = Map.View4Test; Say(Far(near, up) < .05 && Math.Abs(near.Zoom - up.Zoom) < .01, $"and breaking that off leads back to the same view: {Far(near, up):0.00} degrees");
        await See(15, -60, 1); Go(mid); await Frames(50); bool card = Map.Card4Test; Map.ShowWorld(null); await Rest(); await Frames(60); Say(!Map.Card4Test, $"no card opens by itself after a flight (before it, over a province: {card})");
        // The same after a drag, until the pointer itself has moved a little. Another button in the middle of a drag changes nothing.
        Map.ShowWorld(World.Mars); await Rest(); await See(15, -60, 1); var spot = mid + new Vector2(60, 20); await Drag(MouseButton.Left, 10, true, mid, spot); await Frames(40); card = Map.Card4Test; Go(spot + new Vector2(2, 0)); await Frames(40); card |= Map.Card4Test; Go(spot + new Vector2(9, 0)); await Frames(40); Say(!card && Map.Card4Test, $"after a drag a card opens once the pointer has moved: {Map.Card4Test}, and not before: {!card}");
        await See(15, -60, 1); Go(mid); await Frames(2); Button(MouseButton.Left, true); await Frames(1); Go(mid + new Vector2(40, 0), MouseButton.Left); await Frames(2); foreach (bool down in new[] { true, false }) { Button(MouseButton.Right, down); await Frames(2); } Go(spot + new Vector2(60, 30), MouseButton.Left); await Frames(2); var (still, slid, _) = Map.Hand4Test; Button(MouseButton.Left, false); Say(still == "Globe" && slid < 1, $"the right button in the middle of a drag: it still holds {(still == "" ? "nothing" : still)}, {slid:0.00} px off"); await Rest();
    }
    static double Far((World? World, double Lon, double Lat, double Zoom, Vector2 Pan, float Flat) a, (World? World, double Lon, double Lat, double Zoom, Vector2 Pan, float Flat) b) => Math.Sqrt(Math.Pow(Projection.Wrap(a.Lon - b.Lon) * Math.Cos((a.Lat + b.Lat) / 2), 2) + Math.Pow(a.Lat - b.Lat, 2)) * 180 / Math.PI;

    async Task Zooms(Vector2 mid, float R)
    {
        Map.ShowWorld(World.Mars); await Rest();
        foreach (float q in new[] { .31f, .61f, .76f, .84f, .96f })
        {
            await See(15, -60, 1); Go(mid + new Vector2(q * R, 0)); await Frames(2); var ground = Map.Under4Test(at, out _); await Wheel(8, 3); await Rest(); float off = Map.Seen4Test(ground).DistanceTo(at); await Wheel(-8, 3); await Rest(); float back = (float)Far(Map.View4Test, (null, MapGeo.Rad(-60), MapGeo.Rad(15), 1, default, 0));
            Say(off < (q < .85f ? 2 : 60), $"at {q:0.00} of the radius: {off:0.0} px off after eight notches, and {back:0.0} degrees after eight back");
        }
        Map.Flat = true; await Frames(5); await Rest(); await See(0, 20, 1.3); Go(mid + new Vector2(200, 60)); await Frames(2); var land = Map.Under4Test(at, out _); await Wheel(5, 3); await Rest(); Say(Map.Seen4Test(land).DistanceTo(at) < 1.5f, $"flat map: {Map.Seen4Test(land).DistanceTo(at):0.0} px off"); Map.Flat = false; await Frames(5); await Rest();
    }

    async Task Flights()
    {
        float longest = 0; string way = ""; var stops = new List<World?> { null }; foreach (var a in G.V.Worlds) foreach (var b in G.V.Worlds) if (a < b) { stops.Add(a); stops.Add(b); } World? from = Map.Current;
        foreach (var to in stops) { if (to == from) continue; Map.ShowWorld(to); float length = Map.Trip4Test.Length; if (length > longest) (longest, way) = (length, $"{from?.ToString() ?? "Sun"} to {to?.ToString() ?? "Sun"}"); from = to; for (int i = 0; i < 90 && Map.Flying; i++) await Frames(1); }
        Say(longest <= 1.1f, $"the longest of {stops.Count} flights: {longest:0.00} s, {way}"); Map.ShowWorld(null); await Rest();
        // Whatever the mouse does on the way, the camera arrives where it was sent.
        Map.ShowWorld(World.Mars); await Rest(); await See(15, -60, 1); Map.ShowWorld(null); await Rest(); Map.ShowWorld(World.Mars); await Rest(); var plain = Map.View4Test;
        foreach (string what in new[] { "a click", "a drag", "a double click", "the key D" })
        {
            Map.ShowWorld(null); await Rest(); Map.ShowWorld(World.Mars); await Frames(6); var spot = new Vector2(120, 200); if (what == "a drag") await Drag(MouseButton.Left, 6, false, spot, spot + new Vector2(150, 40)); else if (what == "the key D") { Press(Godot.Key.D, true); await Frames(12); Press(Godot.Key.D, false); } else await Click(spot, what == "a double click");
            await Rest(); Say(Far(plain, Map.View4Test) < .02 && Map.Current == World.Mars, $"{what} during a flight: {Far(plain, Map.View4Test):0.00} degrees off");
        }
        Map.ShowWorld(null); await Rest(); var p = Map.Sphere(World.Mars)!.Value.GetCenter(); await Click(p, true); await Rest(); Say(Map.Current == World.Mars && Far(plain, Map.View4Test) < .02, $"a double click on Mars: at {Map.Current}, {Far(plain, Map.View4Test):0.00} degrees off");
        Map.ShowWorld(null); await Rest(); Map.ShowWorld(World.Mars); int n = 0; while (Map.Trip4Test.T < .7f && n++ < 200) await Frames(1); Button(MouseButton.Left, false); var (inner, _, _, holds, _) = await Drag(MouseButton.Left, 25, true, Map.Mid4Test, Map.Mid4Test + new Vector2(150, 30)); Say(holds == "Globe" && inner < 6, $"a drag at the end of a flight holds {holds} and slips {inner:0.0} px"); await Rest();
    }
    void Press(Key k, bool down) => Input.ParseInputEvent(new InputEventKey { Keycode = k, Pressed = down });

    async Task Finds()
    {
        foreach (var w in G.V.Worlds) foreach (double near in new[] { 1, 2.5 })
        {
            Map.ShowWorld(w); await Rest(); float worst = 0; string who = "";
            foreach (var r in G.V.On(w)) { await See(0, r.Id * 40, near); await Drag(MouseButton.Left, 8, true, new Vector2(700, 300), new Vector2(880, 430)); Map.Focus(r.Id); await Rest(); var goal = Lore.Regions[r.Id].Satellite ? Map.Room4Test.GetCenter() : Map.Mid4Test; float off = Map.Stands4Test(r.Id).DistanceTo(goal); if (off > worst) (worst, who) = (off, Lore.Regions[r.Id].Name); }
            Say(worst < 8, $"{w} at zoom {near}: at most {worst:0.0} px from the middle ({who})");
        }
        Map.ShowWorld(World.Mars); await Rest(); Map.Focus(G.Capital == 7 ? 4 : 7); await Rest(); Map.ShowWorld(World.Venus); await Rest(); Map.Focus(10); await Rest(); Say(Map.Current == World.Mars && Map.Stands4Test(10).DistanceTo(Map.Mid4Test) < 8, $"from Venus to Elysium: {Map.Stands4Test(10).DistanceTo(Map.Mid4Test):0.0} px");
    }

    async Task Backs()
    {
        foreach (var (la, lo, near) in new[] { (58.0, 14.5, 2.5), (-30, 100, 1), (12, -60, 3.6) })
        {
            async Task Same(string what, Func<Task> way) { Map.Flat = false; Map.ShowWorld(World.Mars); await Rest(); await See(la, lo, near); var was = Map.View4Test; await way(); await Rest(); var now = Map.View4Test; Say(now.World == was.World && Far(was, now) < .05 && Math.Abs(was.Zoom - now.Zoom) < .01 && was.Pan.DistanceTo(now.Pan) < 1, $"{what} from {la} {lo} at zoom {near}: {Far(was, now):0.00} degrees off, zoom {now.Zoom:0.00}, at {now.World}"); }
            await Same("M twice", async () => { G.Unroll(); await Rest(); var flat = Map.View4Test; Say(flat.Flat == 1 && Math.Abs(Projection.Wrap(flat.Lon - MapGeo.Rad((float)lo))) < .001 && Math.Abs(flat.Zoom - near) < .01, $"the flat map keeps the longitude and the zoom: {flat.Lon * 180 / Math.PI:0.0}, {flat.Zoom:0.00}"); G.Unroll(); });
            await Same("0 and back", async () => { G.Visit((World?)null); await Rest(); G.Visit(World.Mars); }); await Same("Luna and back", async () => { G.Visit(World.Luna); await Rest(); G.Visit(World.Mars); }); await Same("0 and back before it arrives", async () => { G.Visit((World?)null); await Frames(20); G.Visit(World.Mars); });
        }
        Map.Flat = true; Map.ShowWorld(World.Mars); await Rest(); await See(0, 70, 2.5); var flatly = Map.View4Test; G.Visit(World.Luna); await Rest(); G.Visit(World.Mars); await Rest(); Say(Far(flatly, Map.View4Test) < .05 && Math.Abs(flatly.Zoom - Map.View4Test.Zoom) < .01, $"the flat map, Luna and back: {Far(flatly, Map.View4Test):0.00} degrees off"); Map.Flat = false; await Frames(5); await Rest();
    }

    async Task Notches(Vector2 mid)
    {
        int[] every = [4, 10, 24, 36]; List<int> leave = [], enter = [], back = [], empty = [];
        foreach (int e in every)
        {
            Map.ShowWorld(World.Mars); await Rest(); await See(-40, 7, 1); int n = 0; Go(mid); while (Map.Current != null && n < 60) { Notch(false); n++; await Frames(e); } leave.Add(n); Map.ShowWorld(null); await Rest();
            var mars = Map.Sphere(World.Mars)!.Value.GetCenter(); Go(mars); await Frames(14); n = 0;   // for a fifth of a second after an arrival the wheel does nothing
             while (Map.Current == null && n < 60) { Notch(true); n++; await Frames(e); } back.Add(Map.Current == World.Mars ? n : 99); Map.ShowWorld(null); await Rest();
            Go(new Vector2(mars.X, 300)); for (int k = 0; k < 3 && Map.Current == null; k++) await Wheel(12, e); empty.Add(Map.Current == null ? 0 : 1); Map.ShowWorld(World.Mars); await Rest(); await See(-40, 7, 3.6); Go(Map.Stands4Test(7) + new Vector2(20, 20)); await Frames(2); n = 0; while (Map.Trip4Test.Diving < 0 && n < 60) { Notch(true); n++; await Frames(e); } enter.Add(n); G.Rise(); await Rest();
        }
        Say(leave.Distinct().Count() == 1 && leave[0] <= 3, $"notches to leave Mars, .07 .17 .4 .6 s apart: {string.Join(' ', leave)}"); Say(back.Distinct().Count() == 1 && back[0] == 3, $"to come back to it from the Solar System: {string.Join(' ', back)}"); Say(enter.Distinct().Count() == 1 && enter[0] <= 3, $"to enter a city: {string.Join(' ', enter)}"); Say(empty.Sum() == 0, "over empty space the wheel never flies");
        // During a flight: the first notch against it brakes, the second turns it back.
        Map.ShowWorld(World.Mars); await Rest(); await See(12, -60, 1); var was = Map.View4Test; Go(mid); Map.ShowWorld(null); await Frames(8); await Wheel(2, 4); await Rest(); Say(Map.Current == World.Mars && Far(was, Map.View4Test) < .05, $"two notches against a flight from Mars lead back to {Map.Current}, {Far(was, Map.View4Test):0.00} degrees off");
        Map.ShowWorld(null); await Rest(); Map.ShowWorld(World.Mars); await Frames(8); await Wheel(-1, 4); await Rest(); Say(Map.Current == World.Mars, "one notch only brakes"); Map.ShowWorld(null); await Frames(8); await Wheel(-20, 3); await Rest(); Say(Map.Current == null, "many notches along with a flight lead no farther");
    }

    /// <summary>A replay goes on while the player moves the map, and leaves the map where the player has put it. A click still ends it and brings back the old view.</summary>
    async Task Replays(Vector2 mid)
    {
        var films = Settings.Show; Settings.Show = Films.Never; int me = G.V.Seat, foe = G.V.Rivals[0].Seat; Happening War(int at, int from) => new(G.V.Turn, HappeningKind.Battle, at, from, me, foe, true, $"Battle at {Lore.Regions[at].Name}: House Augustus takes it.");
        foreach (string what in new[] { "a drag", "the wheel", "the key D", "a click", "nothing" })
        {
            Map.ShowWorld(World.Mars); await Rest(); await See(10, 100, 1); var was = Map.View4Test; int ends = 0; Map.Play([War(8, 5), War(9, 7), War(10, 8)], () => ends++); await Frames(100); bool ran = Map.Playing; var seen = Map.View4Test;
            if (what == "a drag") await Drag(MouseButton.Left, 20, true, mid, mid + new Vector2(180, 60)); else if (what == "the wheel") { Go(mid); await Wheel(5, 6); } else if (what == "the key D") { Press(Key.D, true); await Frames(30); Press(Key.D, false); } else if (what == "a click") { Go(mid); Button(MouseButton.Left, true); await Frames(3); Button(MouseButton.Left, false); }
            await Frames(50); bool on = Map.Playing; var put = Map.View4Test; for (int i = 0; i < 1500 && Map.Playing; i++) await Frames(1); await Rest(); var now = Map.View4Test; bool click = what == "a click", moved = Far(seen, put) > 3 || Math.Abs(seen.Zoom - put.Zoom) > .5, stays = Far(put, now) < .1 && Math.Abs(put.Zoom - now.Zoom) < .01, home = Far(was, now) < .1 && Math.Abs(was.Zoom - now.Zoom) < .01;
            Say(ran && ends == 1 && (what == "nothing" ? on && !home : click ? !on && home : on && moved && stays), $"{what} in a replay: it {(on ? "goes on" : "ends")}, the map {(moved ? "moves" : "does not move")}, and at the end it {(stays ? "stays there" : home ? "is where it was before" : "is with the news")}");
        }
        Settings.Show = films;
    }

    /// <summary>The Solar System: the plane of the orbits stays under the pointer, the camera goes round without an end, and every way back leads to the same view, from every side.</summary>
    async Task Orbits()
    {
        Map.ShowWorld(null); await Rest(); Map.ShowWorld(null); await Rest(); var rest = Map.View4Test; var (usual, far, focal, _) = Map.Stance4Test; var c = Map.Room4Test.GetCenter(); Say(rest is { Lon: 0, Lat: 0, Zoom: 1 } && rest.Pan == default, "it begins in the composed view");
        async Task See(float round, float down, float near = 1, float x = 0, float z = 0) { Map.Around4Test(round, down, near, x, z); await Frames(3); await Rest(); }
        bool Same((World? World, double Lon, double Lat, double Zoom, Vector2 Pan, float Flat) a) { var b = Map.View4Test; return a.World == b.World && Math.Abs(Projection.Wrap(a.Lon - b.Lon)) < 1e-3 && Math.Abs(a.Lat - b.Lat) < 1e-3 && Math.Abs(a.Zoom - b.Zoom) < 1e-3 && a.Pan.DistanceTo(b.Pan) < 5e-3; }
        // A place off the middle where nothing stands.
        Vector2 Empty(float free) => Enumerable.Range(0, 900).Select(i => c + new Vector2(i % 30 * 17 - 250, i / 30 * 13 - 140)).Where(v => v.DistanceTo(c) > 110 && Map.World4Test(v) == null && Map.Names4Test.All(n => !n.Box.HasPoint(v))).FirstOrDefault(v => G.V.Worlds.All(w => Map.Sphere(w) is not { } s || s.GetCenter().DistanceTo(v) > s.Size.X / 2 + free), c + new Vector2(0, 150));
        string Now() { var v = Map.View4Test; return $"{v.Lon * 180 / Math.PI:0.0} degrees round, {v.Lat * 180 / Math.PI:0.0} up, zoom {v.Zoom:0.000}, {v.Pan.X:0.00} {v.Pan.Y:0.00} from the Sun, at {v.World?.ToString() ?? "the Sun"}"; }

        // The left hand holds the plane.
        float slips = 0, jumps = 0; string holds = ""; foreach (float round in new[] { 0f, 90, 180, 270 }) foreach (float down in new[] { 25f, 45, 71 }) foreach (float near in new[] { 1f, 3 })
        {
            await See(round, down, near); var (_, slip, _, what, jump) = await Drag(MouseButton.Left, 24, true, c + new Vector2(-260, 60), c + new Vector2(180, 150), c + new Vector2(240, -20)); if (slip < 0 || what != "Plane") holds = what; slips = Math.Max(slips, slip); jumps = Math.Max(jumps, jump); await Rest();
        }
        Say(holds == "" && slips < 1, $"the plane of the orbits slips at most {slips:0.00} px, from 24 sides, low, high, near and far {holds}");
        await See(30, 45); for (int i = 0; i < 4; i++) await Drag(MouseButton.Left, 12, true, c + new Vector2(0, 200), c + new Vector2(0, -200)); await Rest(); float edge = Map.View4Test.Pan.Length(); Say(Math.Abs(edge - 17) < .01, $"it ends {edge:0.00} from the Sun");
        await See(0, 45, 2); await Drag(MouseButton.Left, 7, false, c + new Vector2(-150, 0), c + new Vector2(150, 0)); var let = Map.View4Test.Pan; await Rest(); float rolls = Map.View4Test.Pan.DistanceTo(let) * (float)(focal / far * 2); Say(rolls is > 40 and < 420, $"a throw rolls on by {rolls:0} px");

        // The right hand goes round, as far as it likes, but never below the plane or over the top.
        await See(0, 45); double gone = 0, last = 0; bool same = true; for (int i = 0; i < 8; i++) { await Drag(MouseButton.Right, 20, true, c + new Vector2(-250, 0), c + new Vector2(250, 0)); await Rest(); double lon = Map.View4Test.Lon; gone += Projection.Wrap(lon - last); last = lon; same &= Math.Abs(Map.Stance4Test.Focal / focal - 1) < .02f && Math.Abs(Map.Stance4Test.Far - far) < .01f; }   // the planets sway a little, and the composed lens with them
        Say(Math.Abs(gone + 8 * 500 * .0045) < .3 && same, $"eight strokes with the right button go round by {gone * 180 / Math.PI:0} degrees, and the lens stays the same: {same}");
        for (int i = 0; i < 2; i++) await Drag(MouseButton.Right, 20, true, c + new Vector2(0, -200), c + new Vector2(0, 200)); await Rest(); float high = Map.Stance4Test.Down; for (int i = 0; i < 3; i++) await Drag(MouseButton.Right, 20, true, c + new Vector2(0, 200), c + new Vector2(0, -200)); await Rest(); float low = Map.Stance4Test.Down; Say(Math.Abs(high - 1.25f) < 1e-3 && Math.Abs(low - .42f) < 1e-3, $"it looks down by {low:0.00} to {high:0.00}");

        // The pointer shows what the hand does, and the keys move the picture equally fast every way.
        string shapes = ""; await See(20, 45); foreach (var hand in new[] { MouseButton.Left, MouseButton.Right }) { var free = Empty(40); Go(free); await Frames(2); Button(hand, true); await Frames(1); Go(free + new Vector2(60, 0), hand); await Frames(2); shapes += Map.Shape4Test + " "; Button(hand, false); await Frames(2); shapes += Map.Shape4Test + " "; await Rest(); }
        Say(shapes == "Drag Arrow Move Arrow ", $"the pointer holds, orbits and is an arrow again: {shapes}");
        List<float> paces = []; float reach = 0; foreach (var key in new[] { Key.D, Key.W, Key.A, Key.S }) { await See(70, 35, 2.6f); Press(key, true); await Frames(45); var from = Map.View4Test.Pan; double took = 0; for (int i = 0; i < 9; i++) { await Frames(1); took += GetProcessDeltaTime(); } var step = Map.View4Test.Pan - from; reach = Math.Max(reach, Map.View4Test.Pan.Length()); Press(key, false); paces.Add(step.Length() * (float)(focal / far * 2.6 / took) * (key is Key.W or Key.S ? MathF.Sin(MapGeo.Rad(35)) : 1)); await Rest(); }
        Say(paces.All(x => Math.Abs(x - 620) < 25), $"the keys D, W, A and S move it by {string.Join(", ", paces.Select(x => $"{x:0}"))} px a second, {reach:0.0} from the Sun at most");

        // The wheel comes nearer to what is under the pointer, and goes back to the Sun.
        float off = 0, home = 0; foreach (float round in new[] { 0f, 90, 180, 270 }) { await See(round, 40); Go(Empty(60)); await Frames(2); var floor = Map.Floor4Test(at); await Wheel(5, 5); await Rest(); off = Math.Max(off, Map.Shown4Test(floor).DistanceTo(at)); float zoom = (float)Map.View4Test.Zoom; if (Math.Abs(zoom - Math.E) > .01) off = 999; await Wheel(-5, 5); await Rest(); home = Math.Max(home, Map.View4Test.Pan.Length()); }
        Say(off < 2.5f && home < 1e-3f, $"five notches of the wheel over empty space: {off:0.00} px off, and after five back the Sun is {home:0.00} from the middle");
        await See(60, 35); var venus = Map.Sphere(World.Venus)!.Value; Go(venus.GetCenter() + new Vector2(venus.Size.X / 2 + 16, 0)); await Frames(2); float before = Math.Abs(Map.Sphere(World.Venus)!.Value.GetCenter().DistanceTo(at) - 16 - Map.Sphere(World.Venus)!.Value.Size.X / 2); await Wheel(1, 5); await Rest(); var grown = Map.Sphere(World.Venus)!.Value; Say(Map.Current == null && grown.Size.X > venus.Size.X * 1.1f && grown.GetCenter().DistanceTo(at) < grown.Size.X / 2 + 22, $"beside Venus it goes towards Venus: {grown.GetCenter().DistanceTo(at) - grown.Size.X / 2:0} px from it");
        await See(40, 45, 1, 6, 5); await Wheel(-1, 5); await Rest(); Say(Map.View4Test.Pan == default && Math.Abs(Map.View4Test.Zoom - 1) < 1e-4 && Map.View4Test.Lon != 0, $"a notch out at the far end brings the Sun back to the middle: {Now()}");

        // Every way back.
        foreach (var (name, way) in new (string, Func<Task>)[] { ("the key 0", async () => { Press(Key.Key0, true); await Frames(2); Press(Key.Key0, false); }), ("the Sun in the bar", async () => { G.Visit((World?)null); await Frames(1); }), ("a double click", async () => { await Click(Empty(30), true); }) })
        { await See(200, 30, 2.2f, 5, -4); await way(); await Frames(1); await Rest(); Say(Same(rest), $"{name} leads back to the composed view: {Now()}"); await Frames(30); }

        // To every world and back, from every side.
        float longest = 0, tight = 9; string longer = "", tighter = ""; int lost = 0; foreach (float round in new[] { 0f, 90, 180, 270 }) foreach (var (down, near) in new[] { (71f, 1f), (25, 2.6f) })
        {
            await See(round, down, near, near > 1 ? 5 : 0, near > 1 ? -4 : 0); var was = Map.View4Test; foreach (var w in G.V.Worlds)
            {
                foreach (World? to in new World?[] { w, null })
                {
                    Map.ShowWorld(to); float length = Map.Trip4Test.Length; string who = $"{(to == null ? "from" : "to")} {w}, {round:0} degrees round, {down:0} down, zoom {near}"; if (length > longest) (longest, longer) = (length, who); for (int i = 0; i < 100 && Map.Flying; i++) { await Frames(1); if (Map.Stance4Test.Near is var gap && gap < tight) (tight, tighter) = (gap, who); }
                    await Rest();
                }
                if (!Same(was)) { lost++; Say(false, $"{w} and back from {was.Lon * 180 / Math.PI:0} degrees round: {Now()}"); }
            }
        }
        Say(lost == 0, $"{8 * G.V.Worlds.Count()} worlds and back: always the view that was left"); Say(longest <= 1.1f, $"the longest of these flights: {longest:0.00} s, {longer}"); Say(tight > .15f, $"no flight comes nearer to another planet or the Sun than {tight:0.00} of its radius, {tighter}");
        await See(120, 40, 1.4f, 2, 3); var left = Map.View4Test; Go(Map.Sphere(World.Mars)!.Value.GetCenter()); await Frames(14); for (int i = 0; i < 8 && Map.Current == null; i++) await Wheel(1, 8); await Rest(); var there = Map.Current; await Frames(14); for (int i = 0; i < 8 && Map.Current != null; i++) await Wheel(-1, 8); await Rest(); Say(there == World.Mars && Same(left), $"into Mars and out again with the wheel alone: {Now()}");

        // A replay ends where the news is, or, with a click, in the view from before it. The way back to the Sun leads there in both cases. People who share the screen keep their own views.
        var films = Settings.Show; Settings.Show = Films.Never; await See(140, 38, 1.6f, 3, -2); left = Map.View4Test; int me = G.V.Seat, foe = G.V.Rivals[0].Seat; Happening War(int at, int from) => new(G.V.Turn, HappeningKind.Battle, at, from, me, foe, true, "Battle");
        foreach (bool click in new[] { false, true })
        {
            int ends = 0; Map.Play([War(8, 5), War(9, 7), War(10, 8)], () => ends++); await Frames(100); bool ran = Map.Playing; if (click) await Click(c); for (int i = 0; i < 1500 && Map.Playing; i++) await Frames(1); await Rest(); var end = Map.Current; if (!click) { Map.ShowWorld(null); await Rest(); } Say(ran && ends == 1 && end == (click ? null : World.Mars) && Same(left), $"a replay {(click ? "that a click ends" : "to its end")} is left at {end?.ToString() ?? "the Sun"}, and there it is {Now()}");
        }
        Settings.Show = films; Map.Watch(foe, World.Venus); await Rest(); Map.ShowWorld(null); await Rest(); bool fresh = Same(rest); Map.Watch(me, null); await Rest(); Say(fresh && Same(left), $"somebody else at the screen begins in the composed view ({fresh}), and this player finds the old one: {Now()}");

        // Of two that lie behind each other, the pointer means the nearer one.
        int hidden = 0, wrong = 0; for (int i = 0; i < 36; i++) { await See(i * 10, 24.1f); var all = G.V.Worlds.Where(w => w != World.Belt).Select(w => (World: w, Disc: Map.Sphere(w)!.Value, Far: Map.Far4Test(w))).ToList(); foreach (var a in all) foreach (var b in all) if (a.Far < b.Far && a.Disc.GetCenter().DistanceTo(b.Disc.GetCenter()) is var d && d < (a.Disc.Size.X + b.Disc.Size.X) * .42f) { var p = a.Disc.GetCenter().MoveToward(b.Disc.GetCenter(), a.Disc.Size.X * .46f); if (p.DistanceTo(b.Disc.GetCenter()) > b.Disc.Size.X * .48f) continue; hidden++; if (Map.World4Test(p) is { } hot && Map.Far4Test(hot) > a.Far + .01f) wrong++; } }
        Say(hidden > 0 && wrong == 0, $"where one planet covers a part of another, {wrong} of {hidden} times the one behind is meant");

        // The names from all sides.
        int clash = 0, bare = 0, shown = 0; List<string> which = []; for (int i = 0; i < 24; i++) foreach (float down in new[] { 24.1f, 45, 71 })
        {
            await See(i * 15, down); await Frames(20); var all = Map.Names4Test.ToList(); shown += all.Count; for (int a = 0; a < all.Count; a++) for (int b = a + 1; b < all.Count; b++) if (all[a].Box.Intersection(all[b].Box).Area > 250) { clash++; which.Add($"{all[a].World} and {all[b].World} at {i * 15} degrees, {down:0} down"); }
            foreach (var w in G.V.Worlds) if (Map.Sphere(w) is { } disc && Map.Room4Test.Grow(-40).HasPoint(disc.GetCenter()) && !all.Any(n => n.World == w && n.Seen > .5f)) { bare++; which.Add($"{w} without a name at {i * 15} degrees, {down:0} down"); }
        }
        Say(clash == 0 && bare == 0, $"{shown} names from 72 sides: {clash} lie on each other, {bare} are missing. {string.Join(", ", which)}"); Map.ShowWorld(null); await Rest(); Say(Same(rest), $"and at last the composed view: {Now()}");
    }

    /// <summary>The settings for the mouse and the flights.</summary>
    async Task Choices(Vector2 mid)
    {
        Map.ShowWorld(World.Mars); await Rest(); await See(12, -60, 1); Go(mid); async Task<double> Turned() { Map.Look4Test(12, -60, 2); await Frames(2); Notch(true); await Rest(); return Math.Log(Map.View4Test.Zoom / 2); }
        double plain = await Turned(); Settings.Backwards = true; double back = await Turned(); Settings.Backwards = false; Settings.Wheel = 2; double far = await Turned(); Settings.Wheel = 1; Say(plain > .1 && Math.Abs(back + plain) < 1e-3 && Math.Abs(far - 2 * plain) < 1e-3, $"one notch: {plain:0.000}, the other way round {back:0.000}, with twice the speed {far:0.000}");
        List<int> leave = []; foreach (float speed in new[] { .6f, 1.6f }) { Settings.Wheel = speed; Map.ShowWorld(World.Mars); await Rest(); await See(12, -60, 1); await Frames(14); int n = 0; Go(mid); while (Map.Current != null && n < 60) { Notch(false); n++; await Frames(12); } leave.Add(n); } Settings.Wheel = 1; Say(leave.All(n => n == 2), $"notches to leave Mars with a slow and with a fast wheel: {string.Join(' ', leave)}");
        Map.ShowWorld(null); await Rest(); float Side() => Map.Sphere(World.Saturn)!.Value.GetCenter().X; float was = Side(); await Drag(MouseButton.Right, 10, true, mid, mid + new Vector2(120, 0)); await Rest(); float one = Side() - was; Map.ShowWorld(null); await Rest();
        Settings.Mirrored = true; was = Side(); await Drag(MouseButton.Right, 10, true, mid, mid + new Vector2(120, 0)); await Rest(); float two = Side() - was; Settings.Mirrored = false; Say(one * two < 0 && Math.Abs(one) > 20, $"the right button moves Saturn by {one:0} px, and mirrored by {two:0} px"); Map.ShowWorld(null); await Rest(); Map.ShowWorld(World.Mars); await Rest(); await See(12, -60, 1);
        Settings.Flights = Trips.Quick; Map.ShowWorld(World.Saturn); float quick = Map.Trip4Test.Length; await Rest(); Map.ShowWorld(World.Mars); await Rest(); Settings.Flights = Trips.None; Map.ShowWorld(World.Venus); await Frames(1); bool cut = !Map.Flying && Map.Current == World.Venus; await Rest(); Map.ShowWorld(World.Mars); await Rest(); double la = Map.View4Test.Lat * 180 / Math.PI, lo = Map.View4Test.Lon * 180 / Math.PI; Settings.Flights = Trips.Full;
        Say(quick is > .2f and <= .55f && cut && Math.Abs(la - 12) < .1 && Math.Abs(lo + 60) < .1, $"quick flights: Mars to Saturn in {quick:0.00} s. Without flights the map is there at once ({cut}), and the way back leads to {la:0.0} {lo:0.0}");
    }

    /// <summary>The page on which all this can be changed. Every button does what it says, the file remembers it, and a file from before there was such a page still counts.</summary>
    async Task Page()
    {
        const string path = "user://settings.cfg"; string Kept(string key) { var f = new ConfigFile(); f.Load(path); return f.GetValue("mouse", key, "").AsString(); } string All() => $"{Settings.Wheel:0.0} {Settings.Backwards} {Settings.Mirrored} {Settings.Rolls} {Settings.Flights}";
        IEnumerable<T> Seen<T>(Node under) where T : Control => under.FindChildren("*", "", true, false).OfType<T>().Where(c => c.IsVisibleInTree()); Vector2 On(Control c) => c.GetGlobalRect().GetCenter(); string usual = All();
        Map.ShowWorld(World.Mars); await Rest(); Dialogs.Pause(G); await Frames(4); await Click(On(Seen<Godot.Button>(G).Last(b => b.Text == "Mouse and view"))); await Frames(4); List<string> wrong = []; int tried = 0;
        foreach (var (row, key, choices) in new (string, string, (string Name, string File, Func<bool> Is)[])[]
        {
            ("Wheel speed", "wheel", [("Slow", "60", () => Settings.Wheel == .6f), ("Fast", "160", () => Settings.Wheel == 1.6f), ("Normal", "100", () => Settings.Wheel == 1)]), ("Wheel direction", "backwards", [("Reversed", "true", () => Settings.Backwards), ("Normal", "false", () => !Settings.Backwards)]), ("Turning the view", "mirrored", [("Reversed", "true", () => Settings.Mirrored), ("Normal", "false", () => !Settings.Mirrored)]),
            ("Rolling on", "rolls", [("Off", "false", () => !Settings.Rolls), ("On", "true", () => Settings.Rolls)]), ("Flights between worlds", "flights", [("Quick", "quick", () => Settings.Flights == Trips.Quick), ("None", "none", () => Settings.Flights == Trips.None), ("Full", "full", () => Settings.Flights == Trips.Full)]),
        }) foreach (var (name, file, done) in choices) { tried++; if (Seen<Label>(G).LastOrDefault(l => l.Text == row) is not { } label) { wrong.Add("no row " + row); continue; } await Click(On(Seen<Godot.Button>(label.GetParent()).First(b => b.Text == name))); await Frames(2); if (!done() || Kept(key) != file) wrong.Add($"{row} {name}: {All()}, in the file {Kept(key)}"); }
        Say(wrong.Count == 0 && All() == usual, $"{tried} buttons of the page: {(wrong.Count == 0 ? "each does what it says" : string.Join("; ", wrong))}"); await Click(On(Seen<Godot.Button>(G).Last(b => b.Text == "Back"))); await Frames(3); Press(Key.Escape, true); Press(Key.Escape, false); await Frames(3); Say(!G.Busy, "and it leads back to the menu and out of it");
        var disk = new ConfigFile(); disk.Load(path); foreach (var (key, value) in new[] { ("wheel", "160"), ("backwards", "true"), ("mirrored", "true"), ("rolls", "false"), ("flights", "none") }) disk.SetValue("mouse", key, value); disk.Save(path); Settings.Load(GetViewport()); string read = All(); disk.EraseSection("mouse"); disk.Save(path); Settings.Load(GetViewport()); Say(read == $"{1.6f:0.0} True True False None" && All() == usual, $"read from the file: {read}, and from a file of an older version: {All()}");
    }

    /// <summary>The whole way with the wheel alone: from the Sun to Mars, down to a province and into its city, and all the way out again. Then the other ways out of a city.</summary>
    async Task Path()
    {
        const int town = 7; var stage = G.GetChildren().OfType<CityStage>().First(); async Task<int> Until(bool nearer, int every, Func<bool> there) { int n = 0; while (!there() && n < 90) { Notch(nearer); n++; await Frames(every); } return n; } async Task Open() { ulong late = Time.GetTicksMsec() + 30000; while (stage.Eye == null && Time.GetTicksMsec() < late) await Frames(1); await Frames(30); Say(G.City == town && stage.Eye != null, "the city stands"); }
        Map.ShowWorld(null); await Rest(); Map.Around4Test(150, 40, 1, 2, 3); await Frames(3); await Rest(); var sun = Map.View4Test; Go(Map.Sphere(World.Mars)!.Value.GetCenter()); await Frames(2); int first = await Until(true, 4, () => Map.Current == World.Mars); await Rest();
        await See(-40, 7, 1); Go(Map.Stands4Test(town) + new Vector2(20, 20)); await Frames(14); int second = await Until(true, 4, () => G.City == town || Map.Trip4Test.Diving == town); await Open(); Say(first == 3 && second is > 8 and < 13 && G.City == town, $"in with the wheel: {first} notches from the Sun to Mars, {second} into the city {G.City}");
        Go(stage.Size / 2); int third = await Until(false, 4, () => G.City < 0); while (Map.Flying) { Notch(false); await Frames(4); } await Rest(); float off = Map.Stands4Test(town).DistanceTo(Map.Mid4Test); bool up = Map.Current == World.Mars; Say(up && third < 60 && off < 8, $"out of the city after {third} notches at most, the rest of a fast wheel leads no farther than {Map.Current}, and the city lies {off:0.0} px from the middle");
        await Frames(14); int fourth = await Until(false, 4, () => Map.Current == null); await Rest(); var now = Map.View4Test; Say(Math.Abs(Projection.Wrap(sun.Lon - now.Lon)) < 1e-3 && Math.Abs(sun.Lat - now.Lat) < 1e-3 && Math.Abs(sun.Zoom - now.Zoom) < 1e-3 && sun.Pan.DistanceTo(now.Pan) < 5e-3, $"after {fourth} more the Solar System looks as it was left: {now.Lon * 180 / Math.PI:0} degrees round, {now.Pan.X:0.00} {now.Pan.Y:0.00} from the Sun");
        foreach (var (key, flights) in new[] { (Key.Escape, Trips.Full), (Key.Backspace, Trips.None) }) { Settings.Flights = flights; G.EnterCity(town); await Open(); Press(key, true); await Frames(2); bool leaves = stage.Leaving4Test; Press(key, false); for (int i = 0; i < 300 && G.City >= 0; i++) await Frames(1); await Rest(); off = Map.Stands4Test(town).DistanceTo(Map.Mid4Test); Say(leaves && G.City < 0 && Map.Current == World.Mars && off < 8, $"{key} leaves the city at once with flights {flights}: {leaves}, and the city lies {off:0.0} px from the middle of {Map.Current}"); } Settings.Flights = Trips.Full;
        foreach (var flights in new[] { Trips.Full, Trips.None }) { Settings.Flights = flights; Map.ShowWorld(World.Mars); await Rest(); await See(-40, 7, 1); G.EnterCity(town); await Open(); Go(stage.Size / 2); await Wheel(-40, 4); await Rest(); var end = Map.Current; await Wheel(-2, 12); await Rest(); Say(G.City < 0 && end == World.Mars && Map.Current == null, $"with flights {flights} one long turn of the wheel leads from the city to {end?.ToString() ?? "the Sun"}, and the next one to {Map.Current?.ToString() ?? "the Sun"}"); } Settings.Flights = Trips.Full; Map.ShowWorld(World.Mars); await Rest();
        // A city that is still being built can be left at once.
        string late = "none of them"; Settings.Flights = Trips.None; foreach (int place in new[] { 12, 3, 9, 5, 1, 11 })
        {
            G.EnterCity(place); for (int i = 0; i < 300 && (G.City != place || Map.Visible); i++) await Frames(1); Go(stage.Size / 2); await Wheel(-1, 2); if (stage.Eye != null) { G.LeaveCity(); for (int i = 0; i < 300 && G.City >= 0; i++) await Frames(1); await Rest(); continue; }   // this one was faster than the hand
            bool one = G.City == place; await Wheel(-1, 2); bool leaves = stage.Leaving4Test || G.City < 0; for (int i = 0; i < 300 && G.City >= 0; i++) await Frames(1); await Rest(); late = one && leaves && G.City < 0 && Map.Current == World.Mars ? "" : $"{place}: after one notch {(one ? "still there" : "gone")}, after two {(leaves ? "on the way out" : "still there")}"; break;
        }
        Say(late == "", $"two notches lead out of a city that is not there yet {late}"); Settings.Flights = Trips.Full; Map.ShowWorld(World.Mars); await Rest();
        // Q and E turn a city, and on the map they lead to the next world.
        async Task Tap(Key k, int frames) { Press(k, true); await Frames(frames); Press(k, false); await Frames(2); } G.EnterCity(town); await Open(); float az = stage.Eye!.State4Test.Want.Az; await Tap(Key.E, 20); float turned = stage.Eye.State4Test.Want.Az - az; bool stays = G.City == town && !stage.Leaving4Test && Map.Current == World.Mars; Press(Key.V, true); await Frames(2); Press(Key.V, false); for (int i = 0; i < 300 && G.City >= 0; i++) await Frames(1); await Rest();
        await Tap(Key.E, 2); await Rest(); var next = Map.Current; await Tap(Key.Q, 2); await Rest(); Say(stays && turned > 10 && next is not (null or World.Mars) && Map.Current == World.Mars, $"E turns the city by {turned:0} degrees and leads from Mars to {next}, and Q leads back to {Map.Current}");
    }
}
#endif
