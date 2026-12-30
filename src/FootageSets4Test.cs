#if DEBUG
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Builds the stages of the footage from tools/footage/sets.txt, so that a scene can be changed without building the game again. A set begins with "@NAME" and has one command per line. Numbers may be sums with i, j, r and s but without spaces, and "for i=0..9 j=-1|1 : command" repeats a line (r and s are two dice from 0 to 1 that fall anew each time).
/// Meters: x to the right, y up, z towards the camera. Angles in degrees, and 0 looks towards the camera. Paints are six hex digits.
/// look hall AMBIENT LAMP | look city | look KEY=VALUE.. (CityLook) || livery CLOTH CHARGE [MARK] || plan REGION, then towers X Z LOW (the towers of that city, seen along its main street) || flakes N TINT || fog DENSITY TINT [GLOW] || expose TIMES
/// mark SHADE DIRT GLOW OWN (for all surfaces that follow) || floor / ceil X0 X1 Z0 Z1 Y SURFACE || wall X0 Z0 X1 Z1 LOW HIGH SURFACE (seen from the right hand of whoever walks along it) || box X Y Z SX SY SZ SURFACE [TOP] || bar X Y Z X Y Z W H SURFACE || tube X Y Z R0 R1 HIGH SIDES SURFACE [CAP] || emblem X Y Z R DEEP YAW RING LEFT RIGHT WINGS || blade X Y Z SIZE TURN SURFACE (a slingBlade)
/// solid X Y Z SX SY SZ YAW PAINT ROUGH METAL GLOW || ball X Y Z R PAINT ROUGH METAL GLOW || curtain X0 Z0 X1 Z1 LOW HIGH FOLDS DEEP PAINT ROUGH GLOW || screen X Y Z W H YAW society|rising|PATH TINT GLOW || laurel X Y Z YAW PITCH SCALE || badge KIND X Y Z YAW SCALE (golden standards) || chariot X Y Z YAW
/// put MODEL X Y Z YAW SCALE [PAINT] [SX SY SZ] || stand FIGURE X Y Z YAW PAINT STANCE || crowd COLOR,COLOR X0 X1 Z0 Z1 Y COUNT YAW SPREAD STANCE,STANCE ZONE || actor FIGURE X Y Z YAW PAINT POSTURE[+POSTURE:SHARE] [razor] [OWN]
/// beam X Y Z X Y Z TINT POWER RANGE ANGLE [noshade] || lamp X Y Z TINT POWER RANGE || smoke X Y Z SIZE RISE SECONDS TINT COUNT HEAT || shine X Y Z SIZE TINT
/// Every moment: glow KIND X Y Z X Y Z WIDE TINT POWER || spot X Y Z WIDE TINT POWER || ship KIND X Y Z DX DY DZ LONG PAINT || space REGION EX EY EZ SX SY SZ COVERED || film X Y Z X Y Z WIDE [ROLL] || focus NEAR FAR AMOUNT
/// </summary>
public sealed class Carpenter
{
    public static IEnumerable<string[]> Read(string name)
    {
        bool on = false; foreach (var raw in System.IO.File.ReadLines(ProjectSettings.GlobalizePath("res://tools/footage/sets.txt")))
        {
            string line = raw.Split('#')[0].Trim(); if (line == "") continue; if (line[0] == '@') { on = line[1..].Split(' ')[0] == name; continue; } if (!on) continue;
            var word = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (word[0] == "like") foreach (var w in Read(word[1])) yield return w; else yield return word;
        }
    }

    // ------------------------------------------------------------ numbers

    float i, j, r, s; int dice; static readonly Dictionary<string, Expression> sums = [];
    float F(string t)
    {
        if (float.TryParse(t, System.Globalization.CultureInfo.InvariantCulture, out float v)) return v;
        if (!sums.TryGetValue(t, out var e)) { sums[t] = e = new Expression(); if (e.Parse(t, ["i", "j", "r", "s"]) != Error.Ok) throw new FormatException($"what is {t}? {e.GetErrorText()}"); }
        return (float)e.Execute([i, j, r, s]).AsDouble();
    }
    static Color Tint(string t, float power = 1) { var c = new Color(t); return new(c.R * power, c.G * power, c.B * power, 1); }
    /// <summary>Runs a line once, or as often as its "for" says.</summary>
    void Each(string[] w, Action<string[]> act)
    {
        if (w[0] != "for") { (r, s) = (War.Roll(++dice, 1), War.Roll(dice, 2)); act(w); return; }
        int colon = Array.IndexOf(w, ":"); var rest = w[(colon + 1)..]; var loops = w[1..colon].Select(l => { var (k, v) = (l.Split('=')[0], l.Split('=')[1]); if (v.Contains('|')) return (k, All: v.Split('|').Select(F).ToArray()); var ends = v.Split("..").Select(F).ToArray(); return (k, All: Enumerable.Range(0, (int)(ends[1] - ends[0]) + 1).Select(n => ends[0] + n).ToArray()); }).ToArray();
        void Go(int n) { if (n == loops.Length) { (r, s) = (War.Roll(++dice, 1), War.Roll(dice, 2)); act(rest); return; } foreach (float v in loops[n].All) { if (loops[n].k == "i") i = v; else j = v; Go(n + 1); } } Go(0);
    }

    // ------------------------------------------------------------ the place where it is built

    readonly Node view; readonly Func<Vector3, Vector3> on; readonly float turn; readonly Dictionary<string, List<Thing>> things; readonly CityLife life; readonly Fleet fleet; readonly CityPlan? plan; readonly List<Actor> actors = []; readonly List<string[]> moments = [];
    readonly CityMesh m = new() { Mark = new(1, .15f, 0, 0) }; readonly List<(string, Vector3, float, Color, Stance)> people = [];
    /// <param name="on">From the numbers of the set to the place, which is turned by so many radians.</param>
    public Carpenter(IEnumerable<string[]> lines, Node view, Dictionary<string, List<Thing>> things, CityLife life, Fleet fleet, Func<Vector3, Vector3> on, float turn, int region, CityPlan? plan = null, bool extra = false)
    {
        (this.view, this.things, this.life, this.fleet, this.on, this.turn, Region, this.plan) = (view, things, life, fleet, on, turn, region, plan);
        foreach (var w in lines) { string what = w[0] == "for" ? w[Array.IndexOf(w, ":") + 1] : w[0]; if (what is "glow" or "spot" or "ship" or "space" or "film" or "focus") moments.Add(w); else try { Each(w, Make); } catch (Exception e) { GD.PushError($"set: {string.Join(" ", w)}: {e.Message}"); } }
        var mesh = m.Done(); if (mesh.GetSurfaceCount() > 0) Add(new MeshInstance3D { Mesh = mesh, Position = on(default), Rotation = new(0, turn, 0) });
        foreach (var g in people.GroupBy(p => p.Item1)) life.Stand(g.Key, [.. g.Select(p => (p.Item2, p.Item3, p.Item4, p.Item5))], CityLife.Part.Always, extra);
    }
    T Add<T>(T n) where T : Node { view.AddChild(n); return n; }
    Vector3 V(string[] w, int k) => new(F(w[k]), F(w[k + 1]), F(w[k + 2])); Vector3 P(string[] w, int k) => on(V(w, k)); float A(string t) => MapGeo.Rad(F(t)) + turn;
    public void Light(StringName[] shared) { foreach (var a in actors) a.Light(shared); Props.Light(shared); }

    void Make(string[] w)
    {
        switch (w[0])
        {
            case "look": case "plan": break;
            case "livery": { CityParts.Tell("owner", Tint(w[1])); var f = CityParts.Look("flag"); f.SetShaderParameter("charge", Tint(w[2])); f.SetShaderParameter("emblem", w.Length > 3 ? Ui.Mark(w[3]) : MapArt.Plain(Colors.Black.Alpha(0))); break; }
            case "flakes": life.Flakes = (int)F(w[1]); CityParts.Look("drift").SetShaderParameter("dust_tint", Tint(w[2])); break;
            case "fog": foreach (var e in Airs()) { e.VolumetricFogEnabled = true; e.VolumetricFogDensity = F(w[1]); e.VolumetricFogAlbedo = Tint(w[2]); e.VolumetricFogLength = 90; e.VolumetricFogAmbientInject = .15f; e.VolumetricFogSkyAffect = 0; if (w.Length > 3) { e.VolumetricFogEmission = Tint(w[3]); e.VolumetricFogEmissionEnergy = 1; } } break;
            case "expose": foreach (var e in Airs()) e.AdjustmentBrightness = F(w[1]); break;
            case "mark": m.Mark = new(F(w[1]), F(w[2]), F(w[3]), F(w[4])); break;
            case "floor": { float x0 = F(w[1]), x1 = F(w[2]), z0 = F(w[3]), z1 = F(w[4]), y = F(w[5]); m.Quad(new(x1, y, z1), new(x0, y, z1), new(x0, y, z0), new(x1, y, z0), w[6]); break; }
            case "ceil": { float x0 = F(w[1]), x1 = F(w[2]), z0 = F(w[3]), z1 = F(w[4]), y = F(w[5]); m.Quad(new(x0, y, z1), new(x1, y, z1), new(x1, y, z0), new(x0, y, z0), w[6]); break; }
            case "wall": m.Wall(new(F(w[1]), F(w[2])), new(F(w[3]), F(w[4])), F(w[5]), F(w[6]), w[7]); break;
            case "box": m.Box(V(w, 1), V(w, 4), Vector2.Down, w[7], w.Length > 8 ? w[8] : null, true); break;
            case "bar": m.Bar(V(w, 1), V(w, 4), F(w[7]), F(w[8]), w[9]); break;
            case "tube": m.Tube(V(w, 1), F(w[4]), F(w[5]), F(w[6]), (int)F(w[7]), w[8], w.Length > 9 ? w[9] : null); break;
            case "emblem": Emblem(m, new(new Basis(Vector3.Up, MapGeo.Rad(F(w[6]))), V(w, 1)), F(w[4]), F(w[5]), w[7], w[8], w[9], w[10]); break;
            case "blade": Blade(m, V(w, 1), F(w[4]), MapGeo.Rad(F(w[5])), w[6]); break;
            case "solid": Add(new MeshInstance3D { Mesh = new BoxMesh { Size = V(w, 4) }, Position = P(w, 1), Rotation = new(0, A(w[7]), 0), MaterialOverride = Props.Plain(w[8], F(w[9]), F(w[10]), F(w[11])) }); break;
            case "ball": Add(new MeshInstance3D { Mesh = new SphereMesh { Radius = F(w[4]), Height = 2 * F(w[4]), RadialSegments = 48, Rings = 24 }, Position = P(w, 1), MaterialOverride = Props.Plain(w[5], F(w[6]), F(w[7]), F(w[8])) }); break;
            case "curtain": Curtain(w); break;
            case "screen":
            {
                var tint = Tint(w[8], F(w[9])); var skin = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = tint, AlbedoTexture = Sign(w[7]), CullMode = BaseMaterial3D.CullModeEnum.Disabled, Transparency = w[7] is "society" or "rising" ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled };
                Add(new MeshInstance3D { Mesh = new QuadMesh { Size = new(F(w[4]), F(w[5])) }, Position = P(w, 1), Rotation = new(0, A(w[6]), 0), MaterialOverride = skin, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); break;
            }
            case "laurel": { var l = Add(Props.Laurel()); l.Position = P(w, 1); l.Rotation = new(MapGeo.Rad(F(w[5])), A(w[4]), 0); l.Scale = Vector3.One * F(w[6]); break; }
            case "badge": { var b = Add(Props.Standard((int)F(w[1]))); b.Position = P(w, 2); b.Rotation = new(0, A(w[5]), 0); b.Scale = Vector3.One * F(w[6]); break; }
            case "chariot": { var c = Add(Props.Chariot().Car); c.Position = P(w, 1); c.Rotation = new(0, A(w[4]), 0); break; }
            case "put": { var tint = w.Length > 7 ? Tint(w[7]) : new Color("d8d0c2"); var size = w.Length > 10 ? V(w, 8) : Vector3.One * F(w[6]); if (!things.TryGetValue(w[1], out var l)) things[w[1]] = l = []; l.Add(new(P(w, 2), A(w[5]), size, tint, War.Roll(l.Count, w[1].Length))); break; }
            case "towers":
            {
                if (plan is not { } p) break; float dx = F(w[1]), dz = F(w[2]), low = F(w[3]); foreach (var (name, list) in p.Things.ToList()) { float tall = CityParts.Size(name).Y; foreach (var t in list) if (tall * t.Scale.Y > low && t.Lean == null) { var d = new Vector2(t.At.X, t.At.Z) - p.Centre; if (!things.TryGetValue(name, out var l)) things[name] = l = []; l.Add(t with { At = on(new(d.Dot(p.Right) + dx, t.At.Y, -d.Dot(p.Ahead) + dz)), Yaw = t.Yaw - MathF.Atan2(-p.Ahead.X, -p.Ahead.Y) + turn }); } } break;
            }
            case "stand": people.Add((w[1], P(w, 2), A(w[5]), Tint(w[6]), Enum.Parse<Stance>(w[7]))); break;
            case "crowd":
            {
                // A loose grid, so that nobody stands inside somebody else.
                var colors = w[1].Split(','); float x0 = F(w[2]), x1 = F(w[3]), z0 = F(w[4]), z1 = F(w[5]), y = F(w[6]), yaw = F(w[8]), spread = F(w[9]); int n = (int)F(w[7]); var does = w[10].Split(',').Select(Enum.Parse<Stance>).ToArray(); var zone = Enum.Parse<Zone>(w[11]);
                float step = MathF.Sqrt((x1 - x0) * (z1 - z0) / n); int across = Math.Max(1, (int)((x1 - x0) / step)), deep = Math.Max(1, n / across); for (int k = 0; k < across * deep; k++)
                {
                    int q = k + ++dice * 7; float x = x0 + (k % across + .5f + .62f * (War.Roll(q, 3) - .5f) + .5f * (k / across % 2) - .25f) * (x1 - x0) / across, z = z0 + (k / across + .5f + .62f * (War.Roll(q, 4) - .5f)) * (z1 - z0) / deep; var d = Wardrobe.Of(colors[(int)(War.Roll(q, 5) * colors.Length)], zone, q, Region);
                    people.Add((d.Figure, on(new(x, y, z)), MapGeo.Rad(yaw + spread * (War.Roll(q, 6) - .5f)) + turn, d.Paint, does[(int)(War.Roll(q, 7) * does.Length)]));
                }
                break;
            }
            case "actor":
            {
                var a = Add(new Actor(w[1], Tint(w[6]), w.Length > 9 ? F(w[9]) : r, w.Length > 8 && w[8] == "razor")); a.Position = P(w, 2); a.Rotation = new(0, A(w[5]), 0); var pose = Posture.Stands; bool first = true; foreach (var part in w[7].Split('+')) { var (name, share) = (part.Split(':')[0], part.Contains(':') ? F(part.Split(':')[1]) : 1); var next = name.StartsWith("Walk") ? Posture.Walks(F(name[4..])) : (Posture)typeof(Posture).GetField(name)!.GetValue(null)!; pose = first ? next : pose.To(next, share); first = false; }
                a.Take(pose); actors.Add(a); break;
            }
            case "beam": { var l = Add(new SpotLight3D { LightColor = Tint(w[7]), LightEnergy = F(w[8]), SpotRange = F(w[9]), SpotAngle = F(w[10]), SpotAttenuation = .8f, SpotAngleAttenuation = .7f, ShadowEnabled = w.Length < 12, ShadowBias = .05f, ShadowNormalBias = 4, ShadowBlur = 1.5f, LightVolumetricFogEnergy = 1 }); var (a, b) = (P(w, 1), P(w, 4)); l.LookAtFromPosition(a, b, Math.Abs((b - a).Normalized().Y) > .98f ? Vector3.Right : Vector3.Up); break; }
            case "lamp": Add(new OmniLight3D { Position = P(w, 1), LightColor = Tint(w[4]), LightEnergy = F(w[5]), OmniRange = F(w[6]), OmniAttenuation = 1.1f, LightVolumetricFogEnergy = .4f }); break;
            case "smoke": life.Smoke(P(w, 1), F(w[4]), F(w[5]), F(w[6]), Tint(w[7]), (int)F(w[8]), F(w[9])); break;
            case "shine": life.Shine(P(w, 1), F(w[4]), Tint(w[5])); break;
            default: throw new ArgumentException("no such command");
        }
    }
    readonly int Region; IEnumerable<Godot.Environment> Airs() => view.FindChildren("*", "WorldEnvironment", true, false).Select(e => ((WorldEnvironment)e).Environment);

    // ------------------------------------------------------------ what is made anew every moment

    public Action<Vector3, Vector3, float, float>? Film; public Action<float, float, float>? Focus; public Func<int, OrbitView>? Space; public Func<Transform3D>? Cam;
    public void Moments() { foreach (var w in moments) try { Each(w, Moment); } catch (Exception e) { GD.PushError($"set: {string.Join(" ", w)}: {e.Message}"); } }
    void Moment(string[] w)
    {
        var back = Cam!().AffineInverse(); switch (w[0])
        {
            case "film": Film?.Invoke(P(w, 1), P(w, 4), F(w[7]), w.Length > 8 ? MapGeo.Rad(F(w[8])) : 0); break;
            case "focus": Focus?.Invoke(F(w[1]), F(w[2]), F(w[3])); break;
            case "glow": fleet.Light(Enum.Parse<Fleet.Glow>(w[1]), back * P(w, 2), back * P(w, 5), F(w[8]), Tint(w[9], F(w[10])) with { A = w[1] == "Smoke" ? F(w[10]) : 0 }, .5f, r); break;
            case "spot": { var a = back * P(w, 1); fleet.Light(Fleet.Glow.Star, a, a, F(w[4]), Tint(w[5], F(w[6])) with { A = 0 }, 0, r); break; }
            case "ship": { var ahead = (on(V(w, 5)) - on(default)).Normalized(); fleet.Ship(Enum.Parse<ShipKind>(w[1]), back * P(w, 2), back.Basis * ahead, back.Basis * Vector3.Up, F(w[8]), Enum.Parse<Paint>(w[9]), .7f, 1, seed: r); break; }
            case "space": Space?.Invoke((int)F(w[1])).Stand(V(w, 2), V(w, 5).Normalized(), F(w[8])); break;
        }
    }

    // ------------------------------------------------------------ shapes

    static readonly Dictionary<string, Texture2D> signs = [];
    /// <summary>A picture for a screen: the pyramid, the slingBlade of the Rising, or a file.</summary>
    static Texture2D Sign(string name)
    {
        if (signs.TryGetValue(name, out var t)) return t; if (name == "society") return signs[name] = Ui.Mark("society"); if (name != "rising") return signs[name] = ImageTexture.CreateFromImage(Image.LoadFromFile(name.StartsWith('/') ? name : ProjectSettings.GlobalizePath("res://" + name)));
        // Painted by hand with a wide brush: the hook, the back of the blade and the grip.
        const int n = 512; var i = Image.CreateEmpty(n, n, true, Image.Format.Rgba8); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = (x + .5f) / n * 2 - 1, v = 1 - (y + .5f) / n * 2; float a = Math.Clamp(Hook(u, v) * n * .06f, 0, 1); float dry = .75f + .25f * MathF.Sin(v * 90 + MathF.Sin(u * 23) * 3) * MathF.Sin(u * 61 + v * 17); i.SetPixel(x, y, new(1, 1, 1, a * Math.Clamp(dry + .25f, 0, 1))); }
        i.GenerateMipmaps(); return signs[name] = ImageTexture.CreateFromImage(i);
    }
    /// <summary>How deep a point lies inside the outline of a slingBlade in the square from -1 to 1, less than 0 outside.</summary>
    static float Hook(float u, float v)
    {
        float grip = Math.Min(.085f - Math.Abs(u + .42f - .12f * (v + .4f)), Math.Min(v + .92f, .05f - v)); var c = new Vector2(.02f, .02f); var d = new Vector2(u, v) - c; float g = MathF.Atan2(d.Y, d.X), len = d.Length(); float k = Math.Clamp((g + .55f) / (MathF.PI + .55f), 0, 1); if (g < -.55f && g > -2.6f) return grip; if (g <= -2.6f) k = 1;
        float outer = .80f - .10f * k, wide = .03f + .30f * MathF.Pow(MathF.Sin(MathF.PI * Math.Min(1, k * .8f + .06f)), .8f); return Math.Max(grip, Math.Min(outer - len, len - (outer - wide)));
    }
    static void Prism(CityMesh m, Transform3D t, float z0, float z1, string s, params Vector2[] p)
    {
        // The corners run clockwise from the lower right one, as in CityMesh.Quad.
        Vector3 At(Vector2 q, float z) => t * new Vector3(q.X, q.Y, z); var d = p.Length > 3 ? p[3] : p[2]; m.Quad(At(p[0], z1), At(p[1], z1), At(p[2], z1), At(d, z1), s); for (int i = 0; i < p.Length; i++) { var (a, b) = (p[i], p[(i + 1) % p.Length]); m.Quad(At(b, z0), At(a, z0), At(a, z1), At(b, z1), s); m.Quad(At(a, z0), At(b, z0), At(b, z1), At(a, z1), s); }
    }
    /// <summary>The sign of the Society in relief: a pyramid with a light and a dark side, three stepped wings on each side, and the circle around them. It looks along +z.</summary>
    public static void Emblem(CityMesh m, Transform3D t, float r, float deep, string ring, string left, string right, string wings)
    {
        t = t * new Transform3D(new Basis(new Vector3(r, 0, 0), new Vector3(0, r, 0), new Vector3(0, 0, 1)), default); const int n = 96; const float inner = .875f; Vector3 On(int i, float q, float z) => t * new Vector3(MathF.Sin(i * MathF.Tau / n) * q, MathF.Cos(i * MathF.Tau / n) * q, z);
        for (int i = 0; i < n; i++) { m.Quad(On(i + 1, inner, deep), On(i, inner, deep), On(i, 1, deep), On(i + 1, 1, deep), ring); m.Quad(On(i, 1, 0), On(i + 1, 1, 0), On(i + 1, 1, deep), On(i, 1, deep), ring); m.Quad(On(i + 1, inner, 0), On(i, inner, 0), On(i, inner, deep), On(i + 1, inner, deep), ring); }
        // The pyramid stands out from the ground, with its edge towards whoever looks at it.
        Vector3 top = t * new Vector3(-.012f, .60f, deep * .9f), bl = t * new Vector3(-.545f, -.40f, deep * .35f), mid = t * new Vector3(.128f, -.40f, deep * 2.4f), top2 = t * new Vector3(.035f, .57f, deep * .9f), mid2 = t * new Vector3(.172f, -.40f, deep * 2.4f), br = t * new Vector3(.560f, -.40f, deep * .35f), b0 = t * new Vector3(-.545f, -.40f, 0), b1 = t * new Vector3(.560f, -.40f, 0), t0 = t * new Vector3(0, .6f, 0);
        m.Quad(mid, bl, top, top, left); m.Quad(br, mid2, top2, top2, right); m.Quad(mid2, mid, top, top2, right); m.Quad(bl, b0, t0, top, left); m.Quad(b1, br, top2, t0, right); m.Quad(b1, b0, bl, mid, left); m.Quad(b1, mid, mid2, br, right);
        foreach (int e in new[] { -1, 1 }) for (int k = 0; k < 3; k++)
        {
            float hi = .272f - k * .222f, lo = hi - .132f; float Rim(float y) => MathF.Sqrt(inner * inner - y * y) - .055f; float Side(float y) => (.60f - y) * .533f + .105f; Vector2 a = new(e * Side(lo), lo), b = new(e * Rim(lo), lo), c = new(e * Rim(hi), hi), d = new(e * Side(hi), hi); if (e > 0) Prism(m, t, 0, deep * .8f, wings, b, a, d, c); else Prism(m, t, 0, deep * .8f, wings, a, b, c, d);
        }
    }
    /// <summary>The tool of the miners that became their sign, flat and seen from its side.</summary>
    static void Blade(CityMesh m, Vector3 at, float size, float turn, string s)
    {
        var t = new Transform3D(new Basis(Vector3.Back, turn).Scaled(Vector3.One * size), at); const int n = 22; for (int i = 0; i < n; i++) { (Vector2 In, Vector2 Out) On(int q) { float k = q / (float)n, g = -.55f + k * (MathF.PI + .75f), outer = .80f - .10f * k, wide = .01f + .30f * MathF.Pow(MathF.Sin(MathF.PI * Math.Min(1, k * .8f + .02f)), .8f); var d = Vector2.FromAngle(g); return (d * (outer - wide), d * outer); } var (a, b) = (On(i), On(i + 1)); Prism(m, t, -.02f, .02f, s, b.In, a.In, a.Out, b.Out); }
        Prism(m, t, -.05f, .05f, "rust", new(-.44f, -1.05f), new(-.62f, -1.02f), new(-.72f, -.05f), new(-.54f, -.02f));
    }
    /// <summary>A cloth that hangs in folds.</summary>
    void Curtain(string[] w)
    {
        Vector3 a = P([w[0], w[1], "0", w[2]], 1), b = P([w[0], w[3], "0", w[4]], 1); float lo = F(w[5]), hi = F(w[6]), folds = F(w[7]), deep = F(w[8]); var side = (b - a).Normalized(); var away = new Vector3(-side.Z, 0, side.X); int nx = (int)(folds * 10), ny = 14; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); Vector3 At(int x, int y) { float u = x / (float)nx, v = y / (float)ny; float f = u * folds * MathF.Tau + .6f * MathF.Sin(u * 13); return a.Lerp(b, u) + away * (MathF.Sin(f) * deep * (.45f + .55f * (1 - v)) + .3f * deep * MathF.Sin(f * 2.3f + v * 2)) + Vector3.Up * (Mathf.Lerp(lo, hi, v) + .02f * MathF.Sin(f)); }
        for (int y = 0; y <= ny; y++) for (int x = 0; x <= nx; x++) { st.SetUV(new(x / (float)nx, y / (float)ny)); st.AddVertex(At(x, y)); } for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) { int q = y * (nx + 1) + x; foreach (int k in new[] { q, q + nx + 1, q + 1, q + 1, q + nx + 1, q + nx + 2 }) st.AddIndex(k); }
        st.GenerateNormals(); Add(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = Props.Plain(w[9], F(w[10]), 0, F(w[11])) });
    }
}

/// <summary>A set of tools/footage/sets.txt on a stage of its own.</summary>
public sealed class StageSet : Tableau
{
    readonly List<string[]> lines; readonly CityLook look; readonly int city = -1; CityPlan? plan; Carpenter work = null!; OrbitView? orbit; static readonly StringName[] shared = ["night", "gloom", "sky_high", "sky_low", "land", "sun_at", "sun_tint", "sun_power", "lamp_tint", "shine", "clock", "wet", "frost", "gale", "flash", "fill", "low_glow", "dusk", "bronze", "airless", "sight", "mist", "mist_top", "owner"];
    public StageSet(string name, int region) : base(region)
    {
        lines = [.. Carpenter.Read(name)]; if (lines.Count == 0) throw new ArgumentException("no set " + name); look = Hall();
        foreach (var w in lines) if (w[0] == "plan") city = int.Parse(w[1]); else if (w[0] == "look") { if (w[1] == "hall") look = Hall(w[2], w[3]); else if (w[1] == "city") look = CityLook.Of(w.Length > 2 ? int.Parse(w[2]) : region) with { }; else Footage4Test.Tune(look, w.Skip(1)); }
    }
    public override float Length => 60; protected override CityLook Look => look; protected override IEnumerable<string> Pictures => lines.Where(w => w[0] == "space").SelectMany(w => OrbitView.Pictures(int.Parse(w[1]))); protected override Air Weather => Footage4Test.Sky;
    public override bool Ready() => base.Ready() & (city < 0 || (plan = CityStage.Drawn(city)) != null) & (!lines.Any(w => w.Contains("ship") || w.Contains("space")) || ShipsReady()); static bool ShipsReady() { Ships.Preload(); return Ships.Ready; }
    protected override void Build()
    {
        work = new Carpenter(lines, P.Picture4Test, P.Things, P.Life, P.Fleet, v => v, 0, Region, plan) { Film = (a, b, wide, roll) => P.Film(a, b, wide, roll), Focus = (near, far, amount) => P.Focus(near, far, amount), Cam = () => P.Cam }; work.Space = r => orbit ??= P.Space(r);
    }
    protected override void Play(float t) { P.Film(new(0, 2, 10), new(0, 2, 0), 45); P.Shine(new(.4f, .5f, .6f), new(1, .95f, .85f), new Color(.1f, .1f, .12f)); work.Moments(); work.Light(shared); }
}
#endif
