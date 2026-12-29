using Godot;

namespace RedRising;

/// <summary>
/// Pictures of the city kit for the people who work on it, run with tools/city/Sheet.tscn. Not part of the game.
///   godot --path . res://tools/city/Sheet.tscn -- OUT.png day|dusk|night sheet NAME|GROUP..        all models side by side, with their names
///   godot --path . res://tools/city/Sheet.tscn -- OUT.png day|dusk|night look NAME DISTANCE [TURN] [TILT] [HEIGHT]   one model from so many meters
///   godot --path . res://tools/city/Sheet.tscn -- OUT.png day|dusk|night crowd DISTANCE [TILT]    people of every Color and build
///   godot --path . res://tools/city/Sheet.tscn -- OUT.png day|dusk|night high|mid|low DISTANCE [TURN] [TILT]    a small quarter put together from the kit, with crowds and traffic
/// </summary>
public partial class CitySheet : Node3D
{
    static readonly Dictionary<string, string[]> groups = [];
    readonly Random dice = new(7); bool fog;
    public override async void _Ready()
    {
        var a = OS.GetCmdlineUserArgs(); string light = a[1]; float night = light == "night" ? 1 : light == "dusk" ? .7f : 0;
        foreach (var m in new[] { CityKit.Wall, CityKit.Traffic }) foreach (var n in new[] { "color_tex", "data_tex" }) m.SetShaderParameter(n, Plain(n));
        CityKit.Night(night); CityKit.Owner(new("9c1f1a")); fog = a[2] is "high" or "mid" or "low"; Light(light);
        try
        {
            if (a[2] == "sheet") Sheet(a[3..]);
            else if (a[2] == "crowd") { Ground(4000, "8a8478"); Crowd(); Eye(new(0, 1, 0), float.Parse(a[3]), 30, a.Length > 4 ? float.Parse(a[4]) : 25); }
            else if (a[2] == "look") { Add(a[3], Vector3.Zero); var b = CityKit.Get(a[3]).GetAabb(); Eye(new(0, a.Length > 7 ? float.Parse(a[7]) : b.GetCenter().Y, 0), float.Parse(a[4]), a.Length > 5 ? float.Parse(a[5]) : 30, a.Length > 6 ? float.Parse(a[6]) : 20); }
            else { Quarter(a[2]); Eye(new(0, 6, 0), float.Parse(a[3]), a.Length > 4 ? float.Parse(a[4]) : 30, a.Length > 5 ? float.Parse(a[5]) : 30); }
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); return; }
        for (int i = 0; i < 12; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(a[0]);
        GD.Print($"{a[0]}: {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} draw calls, {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} triangles"); GetTree().Quit();
    }
    static readonly Dictionary<string, Texture2DArray> plain = [];
    /// <summary>The surfaces unpacked: without a graphics card packed ones are read many times slower.</summary>
    static Texture2DArray Plain(string name)
    {
        if (plain.TryGetValue(name, out var done)) return done; var from = CityKit.Wall.GetShaderParameter(name).As<TextureLayered>(); var all = new Godot.Collections.Array<Image>();
        for (int i = 0; i < from.GetLayers(); i++) { var m = from.GetLayerData(i); m.Decompress(); m.Convert(Image.Format.Rgba8); all.Add(m); }
        var t = new Texture2DArray(); t.CreateFromImages(all); return plain[name] = t;
    }
    void Light(string light)
    {
        bool day = light == "day", dusk = light == "dusk";
        var sky = new ProceduralSkyMaterial { SkyTopColor = day ? new("4a78b4") : dusk ? new("28304e") : new("0a1222"), SkyHorizonColor = day ? new("c4cdd2") : dusk ? new("c07a58") : new("26304a"), GroundBottomColor = day ? new("5a5148") : new("0c0b0c"), GroundHorizonColor = day ? new("b0a898") : dusk ? new("8a5a48") : new("141822"), SunAngleMax = 3 };
        AddChild(new WorldEnvironment { Environment = new() { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new() { SkyMaterial = sky }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = day ? .9f : 1.1f, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = day ? 1.15f : 1.2f, SsaoEnabled = true, SsaoRadius = 3, SsaoIntensity = 2.5f, GlowEnabled = true, GlowIntensity = .5f, GlowBloom = .02f, GlowHdrThreshold = 1.1f, FogEnabled = fog, FogLightColor = day ? new("aebccb") : dusk ? new("7a5a58") : new("10141f"), FogDensity = .00035f, FogSkyAffect = 0 } });
        AddChild(new DirectionalLight3D { RotationDegrees = new(day ? -46 : dusk ? -9 : -50, -52, 0), LightEnergy = day ? 1.5f : dusk ? .9f : .35f, LightColor = day ? new("fff0da") : dusk ? new("ff9a5c") : new("9ab4ff"), ShadowEnabled = true, DirectionalShadowMaxDistance = 900, ShadowBias = .06f, ShadowNormalBias = 1.5f });
    }
    void Eye(Vector3 at, float far, float turn, float tilt)
    {
        var b = Basis.FromEuler(new(-Mathf.DegToRad(tilt), Mathf.DegToRad(turn), 0)); var c = new Camera3D { Fov = 40, Far = 4000, Near = .5f, Transform = new(b, at + b.Z * far) }; AddChild(c); c.MakeCurrent();
    }
    void Ground(float size, string color)
    {
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(size, size), Material = new StandardMaterial3D { AlbedoColor = new(color), Roughness = .95f } }, Position = new(0, -.06f, 0) });
    }
    MeshInstance3D Add(string name, Vector3 at, float turn = 0) { if (GetChildCount() == 2) Ground(4000, "6d675e"); var n = new MeshInstance3D { Mesh = CityKit.Get(name), Position = at, RotationDegrees = new(0, turn, 0) }; AddChild(n); return n; }
    void Sheet(string[] wanted)
    {
        Ground(4000, "6d675e"); var all = CityKit.Names.ToList();
        foreach (var g in wanted) if (ResourceLoader.Exists($"res://assets/city/{g}.glb")) { var root = GD.Load<PackedScene>($"res://assets/city/{g}.glb").Instantiate(); groups[g] = [.. root.FindChildren("*", "MeshInstance3D", true, false).Select(n => n.Name.ToString()).Where(n => !n.EndsWith("_far"))]; root.Free(); }
        var names = wanted.SelectMany(w => groups.GetValueOrDefault(w) ?? [w]).OrderByDescending(n => CityKit.Get(n).GetAabb().Size.Y).ToList();
        var size = names.Select(n => CityKit.Get(n).GetAabb().Size).ToList(); float gap = Math.Max(.6f, size.Average(s => s.X) * .22f), wide = MathF.Sqrt(size.Sum(s => (s.X + gap) * (s.Z + gap + s.Y * .55f)) * 1.75f), x = 0, z = 0, deep = 0, most = 0; var spots = new List<Vector3>(); var row = new List<int>();
        void Close() { foreach (var i in row) spots[i] = new(spots[i].X - x / 2, 0, z + deep / 2); z += deep + gap; most = Math.Max(most, x); x = 0; row.Clear(); }
        for (int i = 0; i < names.Count; i++)
        {
            float w = size[i].X + gap; if (x > 0 && x + w > wide) { Close(); deep = 0; } deep = row.Count == 0 ? 0 : deep; spots.Add(new(x + w / 2, 0, 0)); x += w; row.Add(i); deep = Math.Max(deep, size[i].Z + size[i].Y * .55f);
        }
        Close(); float unit = most / 90;
        for (int i = 0; i < names.Count; i++) { var b = CityKit.Get(names[i]).GetAabb(); Add(names[i], spots[i] - new Vector3(b.GetCenter().X, Math.Min(0, b.Position.Y), b.GetCenter().Z)); AddChild(new Label3D { Text = names[i], PixelSize = unit * .022f, FontSize = 64, OutlineSize = 16, Position = spots[i] + new Vector3(0, unit * .4f, size[i].Z / 2 + unit * 1.6f), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true }); }
        // the nearest place from which the camera sees every corner of every model
        var turn = Basis.FromEuler(new(-Mathf.DegToRad(32), 0, 0)); var back = turn.Inverse(); float up = Mathf.Tan(Mathf.DegToRad(20)), side = up * 16 / 9, l = 1e9f, r = -1e9f, t = 1e9f, o = -1e9f; var corners = new List<Vector3>();
        for (int i = 0; i < names.Count; i++) for (int k = 0; k < 8; k++) corners.Add(back * (spots[i] + new Vector3((k & 1) - .5f, k >> 1 & 1, (k >> 2) - .5f) * size[i] + new Vector3(0, 0, (k >> 2) * unit * 3)));
        foreach (var c in corners) { l = Math.Min(l, c.X); r = Math.Max(r, c.X); t = Math.Min(t, c.Y); o = Math.Max(o, c.Y); }
        var mid = new Vector3((l + r) / 2, (t + o) / 2, 0); float away = 0; for (int k = 0; k < 4; k++) { away = corners.Max(c => c.Z + Math.Max(Math.Abs(c.X - mid.X) / side, Math.Abs(c.Y - mid.Y) / up)); float lo = corners.Min(c => (c.Y - mid.Y) / (away - c.Z)), hi = corners.Max(c => (c.Y - mid.Y) / (away - c.Z)); mid.Y += (lo + hi) / 2 * away * .8f; }
        var cam = new Camera3D { Fov = 40, Far = 6000, Near = .2f, Transform = new(turn, turn * new Vector3(mid.X, mid.Y, away * 1.03f)) }; AddChild(cam); cam.MakeCurrent();
    }

    // ---------------------------------------------------------------- a small quarter, only to see the models together

    /// <summary>People of every Color and build, walking and standing, to judge the figures.</summary>
    void Crowd()
    {
        string[] dress = ["Gold", "Silver", "Copper", "Blue", "Gray", "Red", "Orange", "Brown", "White", "Violet", "Pink", "Obsidian"], build = ["person_a", "person_b", "person_c", "noble", "soldier"];
        for (int b = 0; b < build.Length; b++) { int row = b; AddChild(CityKit.Many(CityKit.Get(build[b]), [.. Enumerable.Range(0, 24).Select(i => At((i % 12 - 5.5f) * 1.5f, 0, row * 2.4f - 5 + i / 12 * 1.2f, 20))], i => CityKit.Walk(dice.NextSingle(), 0, i < 12 ? 1.4f : 0, i == 14), i => CityKit.Clothes(dress[i % 12], i), 0)); }
    }
    Transform3D At(float x, float y, float z, float turn = 0) => new(Basis.FromEuler(new(0, Mathf.DegToRad(turn), 0)), new(x, y, z));
    void Quarter(string kind)
    {
        Ground(4000, kind == "low" ? "3a3632" : "8a8478"); var spots = new Dictionary<string, List<Transform3D>>(); void Put(string n, float x, float z, float turn = 0, float y = 0) { if (!spots.TryGetValue(n, out var l)) spots[n] = l = []; l.Add(At(x, y, z, turn)); }
        string[] big = kind switch { "high" => ["palace_a", "spire_a", "palace_b", "spire_c", "villa_c", "dome", "spire_d", "garden_terrace", "spire_b"], "mid" => ["tower_a", "block_a", "tower_b", "block_c", "tower_c", "block_f", "tower_d", "block_b", "tower_e", "block_d", "tower_f", "block_e", "market_hall"], _ => ["tenement_a", "tenement_c", "workshop_a", "tenement_b", "stacks", "tenement_d", "workshop_b", "water_tank", "workshop_c"] };
        float step = kind == "high" ? 110 : kind == "mid" ? 62 : 44; int n = kind == "high" ? 2 : 4, k = 0;
        for (int i = -n; i <= n; i++) for (int j = -n; j <= n; j++)
        {
            if (i == 0 && j == 0) { Put(kind == "low" ? "lamp" : "plaza", 0, 0); if (kind == "high") Put("statue", 0, -34); continue; }
            Put(big[(i * 5 + j * 3 + k++ + 900) % big.Length], i * step, j * step, dice.Next(4) * 90);
        }
        float half = step / 2; int m = n;
        for (int i = -m; i <= m; i++) for (int s = -m * 3; s <= m * 3; s++)
        {
            float t = s * step / 3; if (kind == "low") { Put("lamp", i * step + half - 4, t, 90); if (s % 3 == 0) Put("pipes", i * step + half, t, 90); continue; }
            Put(kind == "high" ? "cypress" : "tree_" + "abc"[(i + s + 900) % 3], i * step + half - 6, t, dice.Next(360)); Put(kind == "high" ? "shrub" : "tree_c", t, i * step + half + 6, dice.Next(360)); if (kind == "high" && s % 2 == 0) Put("lamp", i * step + half + 6, t, 90);
        }
        if (kind == "mid") for (int s = -18; s <= 18; s++) Put("elevated_track", s * 24, half);
        foreach (var (name, at) in spots) AddChild(CityKit.Many(CityKit.Get(name), at));
        // people on the pavements and on the square
        string[] dress = kind switch { "high" => ["Gold", "Silver", "Copper", "White", "Pink", "Gold"], "mid" => ["Copper", "Silver", "White", "Orange", "Violet", "Blue", "Brown"], _ => ["Red", "Orange", "Brown", "Red", "Gray"] }; string[] build = kind == "high" ? ["noble", "person_b", "person_a", "person_c"] : ["person_a", "person_b", "person_c"];
        foreach (var b in build)
        {
            var at = new List<Transform3D>(); int people = 3000 / build.Length;
            for (int i = 0; i < people; i++) { if (i % 6 == 0) at.Add(At(dice.NextSingle() * 44 - 22, kind == "low" ? 0 : .3f, dice.NextSingle() * 44 - 22, dice.Next(360))); else { float line = (dice.Next(-n, n) + .5f) * step + (dice.Next(2) * 2 - 1) * (4.5f + dice.NextSingle() * 3), along = (dice.NextSingle() * 2 - 1) * n * step; at.Add(dice.Next(2) == 0 ? At(line, 0, along, dice.Next(2) * 180) : At(along, 0, line, dice.Next(2) * 180 + 90)); } }
            AddChild(CityKit.Many(CityKit.Get(b), at, i => CityKit.Walk(dice.NextSingle(), i % 6 == 0 ? (i % 12 == 0 ? 0 : 9) : 60, i % 12 == 0 ? 0 : 1 + dice.NextSingle() * .6f), i => CityKit.Clothes(dress[dice.Next(dress.Length)], i), 70));
        }
        foreach (var (car, count) in new[] { ("hover_car", 90), ("hauler", kind == "low" ? 40 : 10), ("shuttle", 8), ("patrol_craft", 8) })
        {
            var at = new List<Transform3D>(); bool air = car is "shuttle" or "patrol_craft"; float len = n * step * 2;
            for (int i = 0; i < count; i++) { float line = (dice.Next(-n, n) + .5f) * step; int s = dice.Next(2) * 2 - 1; at.Add(dice.Next(2) == 0 ? At(line + s * 1.9f, air ? 60 + dice.Next(90) : .3f, -s * len / 2, s > 0 ? 0 : 180) : At(s * len / 2, air ? 60 + dice.Next(90) : .3f, line + s * 1.9f, s > 0 ? -90 : 90)); }
            AddChild(CityKit.Many(CityKit.Get(car), at, i => CityKit.Drive(dice.NextSingle(), len, air ? 30 : 11, 1 + dice.Next(7)), null, len));
        }
    }
}
