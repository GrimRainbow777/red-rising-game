#if DEBUG
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The camera crew of the HC: takes the pictures of assets/footage out of the game's own cities, films and battles, without any panel, bar or word on them. tools/make_footage.py grades what it brings home.
/// Every shot is two files: NAME.png, and NAME_z.png with the distance of every point, from which the grading makes haze and focus.
/// shoot into DIR [W H] (where the pictures go and how large they are; twice the size of the last one makes the finest edges) | shoot plain (no more light and shadow than the game itself has) | shoot NAME (what the city or the reel shows now)
/// city eye X UP Z X UP Z WIDE [ROLL] (a free camera: from here to there, in meters to the right, up and ahead of the middle of the city. UP with ~ before it is counted from the floor there) | city eye off | city dump DIR (the whole city for Blender, see FootageCity4Test.cs) | city sky KEY=VALUE.. (parts of CityLook, for this visit) | city light SIDE HIGH [HOUR] (puts the sun SIDE degrees to the right of where the camera looks, so many degrees high) | city set NAME [X UP Z [TURN]] (a set of tools/footage/sets.txt in the middle of the city) | city set off | city form 0..2 (how finely people are drawn, -1 for as usual) | city clean (the colors of the Society instead of an owner) | city where MODEL (in the same numbers)
/// reel KEY [REGION] (one of Reels) | reel weather KIND | reel at T [X Y Z X Y Z WIDE [ROLL]] | reel off
/// </summary>
public static partial class Footage4Test
{
    static string into = "/tmp"; static Vector2I size = new(1600, 900); static bool warm; static SubViewport? booth; static Reel? reel; static Node Root => ((SceneTree)Godot.Engine.GetMainLoop()).Root;
    /// <summary>Takes the place of the camera of a film or a battle: from, to, the angle in degrees and the roll.</summary>
    public static (Vector3 From, Vector3 At, float Wide, float Roll)? Eye;
    static async Task Frames(int n) { for (int i = 0; i < n; i++) await Root.ToSignal(Root.GetTree(), SceneTree.SignalName.ProcessFrame); }
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    // ------------------------------------------------------------ the picture

    public static async Task Shoot(string[] a, CityStage? stage)
    {
        if (a[1] == "plain") { plain = true; return; }
        if (a[1] == "into") { into = a[2]; System.IO.Directory.CreateDirectory(into); if (a.Length > 4) size = new(int.Parse(a[3]), int.Parse(a[4])); return; }
        var view = booth == null ? stage!.Picture4Test : reel is Tableau t ? t.Picture4Test : booth; var was = view.Size; view.Size = size; view.Scaling3DScale = 1; Fine(view); bool still = CityStage.Still4Test; CityStage.Still4Test = true; if (booth != null) At(null);
        // Drawing one picture costs seconds without a graphics card, so everything settles unseen first.
        await Frames(3); if (booth == null) Attend(view.GetCamera3D(), view); RenderingServer.RenderLoopEnabled = true; await Frames(warm ? 0 : 1); warm = true; (await Take(view)).SavePng($"{into}/{a[1]}.png");
        var cam = view.GetCamera3D(); var before = cam.Environment; var quad = new MeshInstance3D { Mesh = new QuadMesh { Size = new(2, 2) }, MaterialOverride = new ShaderMaterial { Shader = depth ??= new Shader { Code = Depth }, RenderPriority = 127 }, CustomAabb = new(new(-1e5f, -1e5f, -1e5f), new(2e5f, 2e5f, 2e5f)), SortingOffset = 1e7f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        view.Size = size / 2; view.Msaa3D = Viewport.Msaa.Disabled; cam.AddChild(quad); cam.Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.White, TonemapMode = Godot.Environment.ToneMapper.Linear }; await Frames(1); (await Take(view)).SavePng($"{into}/{a[1]}_z.png"); cam.Environment = before; quad.QueueFree();
        RenderingServer.RenderLoopEnabled = false; view.Size = was; CityStage.Still4Test = still; GD.Print($"shot {a[1]}");
    }
    /// <summary>A still picture may cost a hundred times as much as one of a game: eight samples, large shadows that grow softer the further they fall, shadows for the lamps too, and light that surfaces close by give to each other. "shoot plain" leaves that out.</summary>
    static void Fine(SubViewport view)
    {
        view.Msaa3D = plain ? Viewport.Msaa.Msaa4X : Viewport.Msaa.Msaa8X; if (plain) return;
        RenderingServer.DirectionalShadowAtlasSetSize(16384, true); RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftUltra); RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftUltra); RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.Ultra, false, .5f, 4, 200, 900); RenderingServer.EnvironmentSetSsilQuality(RenderingServer.EnvironmentSsilQuality.Ultra, false, .5f, 4, 200, 900);
        view.PositionalShadowAtlasSize = 8192; view.PositionalShadowAtlas16Bits = false; for (int q = 0; q < 4; q++) view.SetPositionalShadowAtlasQuadrantSubdiv(q, Viewport.PositionalShadowAtlasQuadrantSubdiv.Subdiv16);
        foreach (var l in view.FindChildren("*", "DirectionalLight3D", true, false).Cast<DirectionalLight3D>()) l.LightAngularDistance = Math.Max(l.LightAngularDistance, .7f);
        foreach (var l in view.FindChildren("*", "OmniLight3D", true, false).Cast<OmniLight3D>().Where(l => l.IsVisibleInTree()).Take(60)) { l.ShadowEnabled = true; l.OmniShadowMode = OmniLight3D.ShadowMode.Cube; l.LightSize = .25f; l.ShadowBias = .08f; l.ShadowNormalBias = 2; }
        foreach (var l in view.FindChildren("*", "SpotLight3D", true, false).Cast<SpotLight3D>()) l.LightSize = Math.Max(l.LightSize, .25f);
        foreach (var e in view.FindChildren("*", "WorldEnvironment", true, false).Select(e => ((WorldEnvironment)e).Environment)) { e.SsilEnabled = true; e.SsilRadius = 9; e.SsilIntensity = 1.6f; e.SsilNormalRejection = 1; }
    }
    static bool plain;
    static async Task<Image> Take(SubViewport v) { await Root.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var i = v.GetTexture().GetImage(); i.Convert(Image.Format.Rgb8); return i; }
    /// <summary>The logarithm of the distance from half a meter to sixty kilometers in red, and what lies between two of its steps in green, as a wave without jumps.</summary>
    const string Depth = """
        shader_type spatial; render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled; uniform sampler2D deep : hint_depth_texture, repeat_disable, filter_nearest;
        void vertex() { POSITION = vec4(VERTEX.xy, 1.0, 1.0); }
        void fragment() {
            float d = texture(deep, SCREEN_UV).r;
        #if CURRENT_RENDERER == RENDERER_COMPATIBILITY
            vec4 v = INV_PROJECTION_MATRIX * vec4(vec3(SCREEN_UV, d) * 2.0 - 1.0, 1.0);
        #else
            vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, d, 1.0);
        #endif
            float z = -v.z / v.w; if (z <= 0.0 || z > 60000.0) z = 60000.0; float l = clamp(log(z / 0.5) / log(120000.0), 0.0, 1.0); vec3 c = vec3(l, abs(fract(l * 16.0) * 2.0 - 1.0), 0.0); ALBEDO = mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c));
        }
        """; static Shader? depth;

    // ------------------------------------------------------------ in a city

    public static async Task<bool> City(string[] a, CityStage stage)
    {
        var p = stage.Plan4Test; var cam = stage.Cam4Test; var city = stage.City4Test; if (p == null || cam == null || city == null) return false;
        Vector3 On(int i) { var at = p.Local(F(a[i]), F(a[i + 2])); return new(at.X, a[i + 1][0] == '~' ? cam.Floor(at) + F(a[i + 1][1..]) : F(a[i + 1]), at.Y); }
        switch (a[1])
        {
            case "eye":
                if (a[2] == "off") { cam.Eye4Test = null; break; }
                var (from, to) = (On(2), On(5)); cam.Away = from.DistanceTo(to); cam.On = new(to.X, to.Z); cam.Eye4Test = (from, to, a.Length > 8 ? F(a[8]) : 45, a.Length > 9 ? MapGeo.Rad(F(a[9])) : 0); cam.Snap(); await Frames(4); break;
            case "sky":
            {
                var l = city.Sky.Of with { }; Tune(l, a.Skip(2));
                city.Under(l); if (a.Any(x => x.StartsWith("Hour"))) city.Sky.Hour = l.Hour; await Frames(2); break;
            }
            case "light":
            {
                var way = -cam.GlobalBasis.Z; float hour = a.Length > 4 ? F(a[4]) : 17, turn = (hour - 6) / 12 * MathF.PI, want = Mathf.RadToDeg(MathF.Atan2(way.X, -way.Z)) + F(a[2]); city.Under(city.Sky.Of with { SunAz = want + 82 * MathF.Cos(turn), SunHigh = F(a[3]) / MathF.Sin(turn) }); city.Sky.Hour = hour; await Frames(2); break;
            }
            case "fresh": city.Under(CityLook.Of(p.Region)); city.Sky.Hour = CityLook.Of(p.Region).Hour; cam.Eye4Test = null; break;
            case "set": Extend(a, stage, p, city, a.Length > 5 ? On(3) : new(p.Centre.X, 0, p.Centre.Y)); await Frames(2); break;
            case "form": city.Life.Form4Test = int.Parse(a[2]); city.Life.Refresh(); await Frames(1); break;
            case "clean": stage.Facts4Test(f => Plainly(f)); Blank(); break;
            case "where": foreach (var t in stage.Things4Test(a[2]).Take(a.Length > 3 ? int.Parse(a[3]) : 12)) { var d = new Vector2(t.At.X, t.At.Z) - p.Centre; GD.Print($"{a[2]} at {d.Dot(p.Right):0} {t.At.Y:0} {d.Dot(p.Ahead):0}, front {Mathf.RadToDeg(-t.Yaw) - p.Look.ViewAz:0}, size {CityParts.Size(a[2]) * t.Scale:0}"); } break;
            case "spots": foreach (var t in p.Spots) { var d = new Vector2(t.At.X, t.At.Z) - p.Centre; GD.Print($"spot {t.Zone} {t.Name} at {d.Dot(p.Right):0} {t.At.Y:0} {d.Dot(p.Ahead):0}, reach {t.Radius:0}, high {t.Height:0}"); } foreach (var t in p.Stops) { var d = t.On - p.Centre; GD.Print($"stop {t.Name} at {d.Dot(p.Right):0} {t.Lift:0} {d.Dot(p.Ahead):0}, az {t.Az - p.Look.ViewAz:0}, down {t.Down:0}, away {t.Away:0}, wide {t.Fov:0}, room {t.Room}"); } GD.Print($"water {p.Water:0}, R {p.R:0}, sun {p.Look.SunAz - p.Look.ViewAz:0}, hour {p.Look.Hour:0.0}"); break;
            case "scout": await Scout(a[2], stage, p, cam); break;
            case "dump": Dump(a[2], p, city, cam); break;
            case "things": GD.Print(string.Join(", ", p.Things.OrderByDescending(t => CityParts.Size(t.Key).Y).Select(t => $"{t.Key} {t.Value.Count}"))); break;
            case "shade": cam.Enter(cam.At with { Shade = F(a[2]) }); await Frames(2); break;
            case "crowd": (city.Life.Crowds, city.Life.Traffic) = (F(a[2]), F(a[3])); city.Life.Refresh(); await Frames(2); break;
            default: return false;
        }
        return true;
    }
    /// <summary>One sheet with every stop of a city and its famous places from three sides, small and quick, to choose a camera from. Prints the numbers of every tile for city eye.</summary>
    static async Task Scout(string path, CityStage stage, CityPlan p, CityCamera cam)
    {
        const int w = 480, h = 270, across = 4; var view = stage.Picture4Test; view.Size = new(w, h); view.Msaa3D = Viewport.Msaa.Disabled; var tiles = new List<Image>(); CityStage.Still4Test = true;
        async Task Tile(string what) { await Frames(3); RenderingServer.RenderLoopEnabled = true; await Frames(warm ? 0 : 1); warm = true; tiles.Add(await Take(view)); RenderingServer.RenderLoopEnabled = false; var (f, t) = (cam.GlobalPosition, cam.GlobalPosition - cam.GlobalBasis.Z * cam.Away); string N(Vector3 q) { var d = new Vector2(q.X, q.Z) - p.Centre; return $"{d.Dot(p.Right):0} {q.Y:0} {d.Dot(p.Ahead):0}"; } GD.Print($"tile {tiles.Count} {what}: city eye {N(f)} {N(t)} {cam.Fov:0}"); }
        for (int i = 0; i < p.Stops.Count; i++) { stage.Stop4Test(i); await Frames(3); await Tile("stop " + i); } stage.Stop4Test(0); await Frames(2);
        foreach (var s in p.Spots.Where(s => s.Name != "").OrderByDescending(s => s.Radius + s.Height).Take(6)) foreach (float turn in new[] { -35f, 25f }) { float far = Math.Max(s.Radius, s.Height * .6f) * 2.3f + 60; var a = -p.Ahead.Rotated(MapGeo.Rad(turn)); var on = new Vector2(s.At.X, s.At.Z); var e = on + a * far; cam.Away = far; cam.On = on; cam.Eye4Test = (new(e.X, Math.Max(cam.Floor(e) + 4, s.At.Y + s.Height * .22f + 8), e.Y), s.At + new Vector3(0, s.Height * .42f, 0), 48, 0); cam.Snap(); await Tile(s.Name); } cam.Eye4Test = null;
        var sheet = Image.CreateEmpty(w * across, h * ((tiles.Count + across - 1) / across), false, Image.Format.Rgb8); for (int i = 0; i < tiles.Count; i++) sheet.BlitRect(tiles[i], new(0, 0, w, h), new(i % across * w, i / across * h)); sheet.SaveJpg(path, .85f); CityStage.Still4Test = false; GD.Print("scouted ", p.Info.Name);
    }
    /// <summary>Changes parts of a look, each as KEY=VALUE. Bodies are ART,SIZE,AZ,EL,VEIL with ";" between two of them.</summary>
    public static void Tune(CityLook l, IEnumerable<string> what)
    {
        foreach (var x in what)
        {
            var (k, v) = (x.Split('=')[0], x.Split('=')[1]); var f = typeof(CityLook).GetProperty(k)!; var t = f.PropertyType;
            f.SetValue(l, k == "Bodies" ? v.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(b => b.Split(',')).Select(b => new SkyBody(b[0], F(b[1]), F(b[2]), F(b[3]), F(b[4]))).ToArray() : t == typeof(float) ? F(v) : t == typeof(bool) ? v == "1" : t.IsEnum ? Enum.Parse(t, v) : new Color(v));
        }
    }
    /// <summary>What a set adds to a city: things in a field of their own, and people among those who live there.</summary>
    sealed partial class Annex : Node3D { public CityField Field = null!; public Fleet Fleet = null!; public Carpenter Work = null!; }
    static Annex? annex; static readonly StringName[] shared = ["night", "gloom", "sky_high", "sky_low", "land", "sun_at", "sun_tint", "sun_power", "lamp_tint", "shine", "clock", "wet", "frost", "gale", "flash", "fill", "low_glow", "dusk", "bronze", "airless", "sight", "mist", "mist_top", "owner"];
    static void Extend(string[] a, CityStage stage, CityPlan p, CityScene city, Vector3 at)
    {
        annex?.Free(); annex = null; city.Life.Clear(); if (a[2] == "off") { city.Life.Raise(city.Sky.Of); return; }
        var way = -p.Ahead; float turn = MathF.Atan2(way.X, way.Y) + (a.Length > 6 ? MapGeo.Rad(F(a[6])) : 0); var spin = new Basis(Vector3.Up, turn); var n = new Annex { Field = new CityField { Shadows = 400 }, Fleet = new Fleet(2600) }; stage.Picture4Test.AddChild(n); n.AddChild(n.Field); n.AddChild(n.Fleet); Dictionary<string, List<Thing>> things = [];
        n.Work = new Carpenter(Carpenter.Read(a[2]), n, things, city.Life, n.Fleet, v => at + spin * v, turn, p.Region, null, true); n.Field.Fill(things); city.Life.Raise(city.Sky.Of); annex = n;
    }
    static void Attend(Camera3D cam, SubViewport view)
    {
        if (annex is not { } n || !GodotObject.IsInstanceValid(n)) return; n.Fleet.Transform = cam.GlobalTransform; n.Fleet.Focal = view.Size.Y / 2f / MathF.Tan(MapGeo.Rad(cam.Fov) / 2); n.Fleet.Clear(); n.Work.Cam = () => cam.GlobalTransform; n.Work.Moments(); n.Work.Light(shared); n.Fleet.Send(); n.Field.Look(cam, true);
    }
    /// <summary>The weather on a stage of its own.</summary>
    public static Air Sky;
    /// <summary>Banners of the Society, which hang everywhere, whoever owns the province.</summary>
    static CityState.Facts Plainly(CityState.Facts f) => f with { Owner = -7, Tint = new("e9e4d8"), Emblem = Ui.Mark("society"), Charge = new("a8741c"), House = null, Mood = Obedience.Willing, Anger = 0, Rebels = false, War = null };
    /// <summary>The screens of the city show the pyramid and no word.</summary>
    static void Blank()
    {
        var i = Image.CreateEmpty(1024, 512, false, Image.Format.Rgba8); i.Fill(new("0c1424")); var m = Ui.Mark("society").GetImage(); if (m.IsCompressed()) m.Decompress(); m.Convert(Image.Format.Rgba8); m.ClearMipmaps(); m.Resize(420, 420, Image.Interpolation.Lanczos); for (int y = 0; y < 420; y++) for (int x = 0; x < 420; x++) { var c = m.GetPixel(x, y); m.SetPixel(x, y, new(.95f, .93f, .86f, c.A)); }
        i.BlendRect(m, new(0, 0, 420, 420), new(302, 46)); i.GenerateMipmaps(); var t = ImageTexture.CreateFromImage(i); foreach (var name in new[] { "screen", "wall", "built" }) CityParts.Look(name).SetShaderParameter("news", t);
    }

    // ------------------------------------------------------------ on a stage of its own

    static float now;
    static void At(float? t) { if (t is { } x) now = x; reel!.Show(now); }
    public static async Task Play(string[] a)
    {
        switch (a[1])
        {
            case "off": reel?.End(); booth?.QueueFree(); reel = null; booth = null; Eye = null; await Frames(2); break;
            case "weather": Sky = Air.Of(Enum.Parse<Weather>(a[2])); break;
            case "at": Eye = a.Length > 8 ? (new(F(a[3]), F(a[4]), F(a[5])), new(F(a[6]), F(a[7]), F(a[8])), a.Length > 9 ? F(a[9]) : 45, a.Length > 10 ? MapGeo.Rad(F(a[10])) : 0) : null; At(F(a[2])); await Frames(1); break;
            default:
            {
                if (reel != null) await Play(["reel", "off"]); reel = FootageScenes4Test.Make(a[1], a.Length > 2 ? int.Parse(a[2]) : 4, [.. a.Skip(3)]); booth = Root.Add(new SubViewport { Size = size, OwnWorld3D = true, HandleInputLocally = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Viewport.Msaa.Msaa4X });
                var w = System.Diagnostics.Stopwatch.StartNew(); while (!reel.Ready() && w.Elapsed.TotalSeconds < 90) await Frames(1); reel.Begin(booth); now = 0; await Frames(2); GD.Print($"reel {a[1]} after {w.Elapsed.TotalSeconds:0.0} s, {reel.Length:0.0} s long"); break;
            }
        }
    }
}
#endif
