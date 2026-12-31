using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public enum ShipKind { Dreadnought, Destroyer, Torchship, Shuttle, Hauler, Ripwing, Starshell, Droppod, Corvette, Moonbreaker, Leechcraft, Assault, Trooper, Yacht, Racer, Skyline, Pylon, Cannon }

/// <summary>How the hulls of a fleet are painted. The first six are the Houses, in the order of HouseId.</summary>
public enum Paint { Augustus, Bellona, Julii, Lune, Telemanus, Raa, Sovereign, Rising, Minor, Civil, Trade, Pearl, Crimson }

/// <summary>
/// The ship models. Each is one mesh, one unit long, with its bow towards -z and its deck towards +y. A trooper is one unit high and stands on its origin, and so do the last three, which are places on the ground and no ships. tools/make_ships.py makes them.
/// One gives a single ship that can stand anywhere. A Fleet draws hundreds of them, with their engines and all light around them, in one draw call for each kind.
/// </summary>
public static class Ships
{
    /// <summary>Real sizes in units of a hundred meters: 0.4, 0.5, 1.5, 4 and 8 kilometers for the ships of the line (Morning Star, chapter 45). Soldiers are larger than in truth, or nobody would see them.</summary>
    public static float Size(ShipKind k) => k switch { ShipKind.Moonbreaker => 80, ShipKind.Dreadnought => 40, ShipKind.Destroyer => 15, ShipKind.Torchship => 5, ShipKind.Corvette => 4, ShipKind.Hauler => 5, ShipKind.Yacht => 1.6f, ShipKind.Racer => .9f, ShipKind.Assault => .6f, ShipKind.Leechcraft => .42f, ShipKind.Ripwing => .32f, ShipKind.Droppod => .12f, ShipKind.Starshell or ShipKind.Trooper => .07f, _ => .5f };
    /// <summary>Windows along one unit of the hull. Small craft have real windows in their models.</summary>
    static float Grain(ShipKind k) => k switch { ShipKind.Moonbreaker => 640, ShipKind.Dreadnought => 430, ShipKind.Destroyer => 230, ShipKind.Torchship => 130, ShipKind.Corvette => 95, ShipKind.Hauler => 90, ShipKind.Skyline => 520, _ => 34 };
    /// <summary>The width of all engines together, and how far behind the middle they end.</summary>
    internal static (float Wide, float Back) Jet(ShipKind k) => k switch { ShipKind.Moonbreaker => (.070f, .49f), ShipKind.Dreadnought => (.052f, .475f), ShipKind.Destroyer => (.056f, .47f), ShipKind.Corvette => (.070f, .45f), ShipKind.Torchship => (.066f, .47f), ShipKind.Hauler => (.085f, .46f), ShipKind.Ripwing => (.085f, .42f), ShipKind.Shuttle or ShipKind.Leechcraft => (.12f, .47f), ShipKind.Yacht or ShipKind.Racer => (.05f, .44f), _ => (.10f, .46f) };
    /// <summary>Where the bells of the engines sit in the model, in lengths of the ship: aside, up, back from the middle, and their radius. All but those on the center line exist on both sides. They are the numbers of tools/make_ships.py.</summary>
    internal static readonly Dictionary<ShipKind, (float X, float Up, float Back, float Wide)[]> Engines = new()
    {
        [ShipKind.Dreadnought] = [(.030f, .020f, .477f, .021f), (.030f, -.024f, .477f, .021f), (0, -.002f, .474f, .0125f), (.094f, -.008f, .453f, .0165f)], [ShipKind.Destroyer] = [(0, .002f, .358f, .024f), (.096f, -.006f, .482f, .0225f)], [ShipKind.Corvette] = [(.046f, .006f, .443f, .040f), (0, -.034f, .427f, .018f)],
        [ShipKind.Moonbreaker] = [(.021f, .019f, .488f, .019f), (.021f, -.021f, .488f, .019f), (.061f, .019f, .488f, .019f), (.061f, -.021f, .488f, .019f), (.112f, 0, .492f, .020f)], [ShipKind.Torchship] = [(0, 0, .45f, .060f)], [ShipKind.Hauler] = [(.042f, .036f, .465f, .029f), (.042f, -.036f, .465f, .029f)], [ShipKind.Ripwing] = [(.044f, .004f, .438f, .040f)],
        [ShipKind.Leechcraft] = [(.10f, .06f, .415f, .070f), (.10f, -.08f, .412f, .055f)], [ShipKind.Assault] = [(.055f, .030f, .464f, .044f), (.395f, -.110f, .385f, .034f)], [ShipKind.Shuttle] = [(.078f, .065f, .470f, .050f), (0, -.005f, .451f, .034f)], [ShipKind.Yacht] = [(.035f, .012f, .46f, .026f)], [ShipKind.Racer] = [(0, .004f, .403f, .038f)],
    };
    static bool Large(ShipKind k) => k is ShipKind.Moonbreaker or ShipKind.Dreadnought or ShipKind.Destroyer or ShipKind.Corvette or ShipKind.Torchship or ShipKind.Hauler or ShipKind.Skyline;

    static string Path(ShipKind k) => $"res://assets/ships/{k.ToString().ToLowerInvariant()}.glb"; static readonly ShipKind[] kinds = Enum.GetValues<ShipKind>(); static readonly Mesh?[] meshes = new Mesh?[kinds.Length * 3];
    /// <summary>Starts to load all models in the background.</summary>
    public static void Preload() { foreach (var k in kinds) if (meshes[(int)k * 3] == null) MapArt.Get<PackedScene>(Path(k)); }
    /// <summary>True once no model has to be waited for.</summary>
    public static bool Ready => kinds.All(k => meshes[(int)k * 3] != null || MapArt.Settled(Path(k)));
    /// <param name="level">0 is the full model for close-ups, 1 the one for a few hundred pixels, 2 the one for a few dozen, where every small part would only shimmer. Small craft have one model for all.</param>
    public static Mesh Of(ShipKind k, int level = 0)
    {
        int i = (int)k * 3 + (Large(k) ? level : 0); if (meshes[i] is { } m) return m;
        var scene = MapArt.Now<PackedScene>(Path(k))!.Instantiate(); foreach (var part in scene.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) meshes[(int)k * 3 + (part.Name.ToString() switch { "mid" => 1, "far" => 2, _ => 0 })] = part.Mesh; scene.Free(); return meshes[i]!;
    }
    /// <summary>Which model a length in pixels asks for.</summary>
    internal static int Level(ShipKind k, float pixels) => !Large(k) ? 0 : pixels > (Settings.Level switch { Quality.High => 330, Quality.Medium => 460, _ => 900 }) ? 0 : pixels > (Settings.LowGraphics ? 190 : 64) ? 1 : 2;

    // ------------------------------------------------------------ paint

    /// <summary>
    /// The coats of the books (Golden Son 29, 36; Morning Star 44, 45, 51, 57): black and gold, black with blue and silver, black with an orange sun, white and violet, dark red, tan and black, and all white for the Sovereign.
    /// Each has the color of the armor, of the hull below it, of its bands and of its sign. The bands have the color of the House on the map, so that a few pixels are enough to know it.
    /// </summary>
    static readonly (Color Main, Color Second, Color Trim, Color Mark, int Sign)[] coats =
    [
        (new("33312e"), new("24221f"), Ui.Of(HouseId.Augustus), new("f0c04a"), 0), (new("2b3444"), new("8f9cb0"), Ui.Of(HouseId.Bellona), new("16397e"), 1), (new("302b2c"), new("211e1f"), Ui.Of(HouseId.Julii), new("ff8126"), 2),
        (new("d9d8e2"), new("4b3a72"), Ui.Of(HouseId.Lune), new("f3f0ff"), 3), (new("6a1f1d"), new("331a1b"), new("c2443c"), new("e8803f"), 4), (new("a08762"), new("231f1b"), Ui.Of(HouseId.Raa), new("f4f6f6"), 5),
        (new("eceef2"), new("c9cdd6"), new("f8f9ff"), new("7a4fd0"), 3), (new("5f6164"), new("39322f"), Ui.RebelRed, new("ff3a48"), 7), (new("b4ada0"), new("6b6f78"), Ui.Neutral, new("d9b25a"), 6),
        (new("aeb6c0"), new("5c6674"), new("7e9cc4"), new("d9b25a"), 6), (new("8d8578"), new("56524c"), new("d6a55a"), new("d9b25a"), 6), (new("e9e2d2"), new("8a6a48"), new("d9b05c"), new("d9b25a"), 6), (new("9c1c28"), new("b9c0ca"), new("d9dde4"), new("ffffff"), 6),
    ];
    public static Paint Of(HouseId h) => (Paint)(int)h;
    static Vector3 Linear(Color c) { c = c.SrgbToLinear(); return new(c.R, c.G, c.B); }
    static Texture2DArray? signs;
    /// <summary>The signs of all Houses in one picture, one behind the other.</summary>
    static Texture2DArray Signs()
    {
        if (signs != null) return signs; var all = new Godot.Collections.Array<Image>();
        foreach (var name in new[] { "augustus", "bellona", "julii", "lune", "telemanus", "raa", "society", "rising" })
        {
            var i = GD.Load<Texture2D>($"res://assets/crests/{name}_mark.png")?.GetImage() ?? Image.CreateEmpty(256, 256, false, Image.Format.Rgba8); if (i.IsCompressed()) i.Decompress(); i.ClearMipmaps(); i.Convert(Image.Format.Rgba8); i.Resize(256, 256, Image.Interpolation.Lanczos); i.GenerateMipmaps(); all.Add(i);
        }
        signs = new Texture2DArray(); signs.CreateFromImages(all); return signs;
    }
    /// <param name="crowd">True when the paint and the power of the engines come with each instance.</param>
    /// <param name="own">A color for the bands of a ship that belongs to nobody in this list.</param>
    public static ShaderMaterial Skin(ShipKind k, bool crowd = false, Color? own = null)
    {
        var m = MapArt.Material("ship"); m.SetShaderParameter(Param.Grain, Grain(k)); m.SetShaderParameter("crowd", crowd); m.SetShaderParameter(Param.Sun, MapGeo.Sun); m.SetShaderParameter("signs", Signs()); var list = coats.Append((new("8c8983"), new("55575e"), own ?? Ui.Neutral, new("d9b25a"), 6)).ToArray();
        m.SetShaderParameter("coat_main", list.Select(c => Linear(c.Item1)).ToArray()); m.SetShaderParameter("coat_second", list.Select(c => Linear(c.Item2)).ToArray()); m.SetShaderParameter("coat_trim", list.Select(c => Linear(c.Item3)).ToArray()); m.SetShaderParameter("coat_mark", list.Select(c => Linear(c.Item4)).ToArray()); m.SetShaderParameter("coat_sign", list.Select(c => (float)c.Item5).ToArray()); return m;
    }
    /// <summary>One ship as a node, for example a shuttle over a city. Its light comes from a fixed direction in the world.</summary>
    public static MeshInstance3D One(ShipKind k, Paint paint, Vector3 sun) => One(k, (int)paint, sun, null);
    public static MeshInstance3D One(ShipKind k, Color bands, Vector3 sun) => One(k, coats.Length, sun, bands);
    static MeshInstance3D One(ShipKind k, int paint, Vector3 sun, Color? bands) { var skin = Skin(k, false, bands); skin.SetShaderParameter("single", new Vector4(paint + .48f, .6f, paint, 0)); skin.SetShaderParameter(Param.Sun, sun); skin.SetShaderParameter("sun_in_world", true); return new MeshInstance3D { Mesh = Of(k), MaterialOverride = skin }; }
}

/// <summary>
/// Many ships and lights that are placed anew in every frame: Clear, any number of Ship and Light calls, then Send.
/// All places are in the space of this node. The camera has to be the one that looks at it.
/// </summary>
public partial class Fleet : Node3D
{
    /// <summary>What a light looks like. The shader glow.gdshader draws them, and the order must be the same there.</summary>
    public enum Glow { Star, Beam, Fire, Jet, Fountain, Blast, Smoke, Umbrella, Swing, Ring }

    /// <summary>One list of instances that the graphics card draws at once.</summary>
    sealed class Crowd
    {
        public readonly MultiMeshInstance3D Node; readonly MultiMesh all; float[] data; readonly int limit; const int step = 20; int most, count, sent = -1;
        /// <summary>Each one is a matrix with 12 numbers, a color and four of our own. Ships need no color, but the simple renderer mixes up the numbers if there is none, so theirs is white.</summary>
        public Crowd(Mesh mesh, Material skin, int most, int limit)
        {
            this.most = most; this.limit = limit; data = new float[most * step]; all = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = most, VisibleInstanceCount = 0 };
            // Which of its models a ship uses is decided here for each one alone, so the engine must not choose again.
            Node = new MultiMeshInstance3D { Multimesh = all, MaterialOverride = skin, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-4000, -4000, -4000), new(8000, 8000, 8000)), LodBias = 1e5f, Visible = false };
        }
        public void Clear() => count = 0;
        public Span<float> Next()
        {
            // A great battle needs more room than a quiet map. It grows once and then stays.
            if (count == most) { if (most >= limit) return default; most = Math.Min(most * 2, limit); Array.Resize(ref data, most * step); all.InstanceCount = most; all.VisibleInstanceCount = Math.Max(sent, 0); }
            return data.AsSpan(count++ * step, step);
        }
        public void Send()
        {
            if (count == 0 && sent == 0) return; if (count > 0) all.Buffer = data; if (count != sent) { all.VisibleInstanceCount = count; Node.Visible = count > 0; sent = count; }
        }
    }
    static readonly ShipKind[] kinds = Enum.GetValues<ShipKind>(); readonly Crowd?[] ships = new Crowd?[kinds.Length * 3]; readonly Crowd lights; readonly ShaderMaterial[] skins = new ShaderMaterial[kinds.Length];
    /// <summary>Canvas pixels per unit at distance 1. It decides which ships are far away.</summary>
    public float Focal = 1000;

    public Fleet(int lightsAtMost = 900)
    {
        foreach (var k in kinds)
        {
            var skin = skins[(int)k] = Ships.Skin(k, true); bool men = k is ShipKind.Starshell or ShipKind.Droppod or ShipKind.Trooper; for (int level = 0; level < 3; level++) if (level == 0 || Ships.Of(k, level) != Ships.Of(k)) AddChild((ships[(int)k * 3 + level] = new Crowd(Ships.Of(k, level), skin, men ? 128 : level == 0 ? 16 : 48, men ? 1024 : 256)).Node);
        }
        lights = new Crowd(new QuadMesh { Size = new(2, 2) }, MapArt.Material("glow", 3), lightsAtMost, lightsAtMost); lights.Node.TopLevel = true; AddChild(lights.Node);
        // The lights lie in the world and not before the camera. The films have a stage for ships twelve kilometers beside the first one, and out there every blast, shot and engine fire was culled.
        lights.Node.CustomAabb = new Aabb(new(-2e4f, -2e4f, -2e4f), new(4e4f, 4e4f, 4e4f));
    }
    /// <summary>The light on all ships: the direction of the sun, and the color and direction of what the ground below throws back. Directions are in the space of the camera.</summary>
    /// <param name="air">Color of the air between the ships and the camera, and how much of it lies in one unit.</param>
    public void Shine(Vector3 sun, Color ground, Vector3 below, Color? tint = null, Color? air = null)
    {
        var c = ground.SrgbToLinear(); var t = tint ?? new Color(1, .96f, .90f); var h = air ?? default; foreach (var s in skins) { s.SetShaderParameter(Param.Sun, sun); s.SetShaderParameter("bounce", new Vector3(c.R, c.G, c.B)); s.SetShaderParameter("below", below); s.SetShaderParameter("sun_tint", new Vector3(t.R, t.G, t.B)); s.SetShaderParameter("haze", new Vector4(h.R, h.G, h.B, h.A)); }
    }

    /// <summary>Call it once this node stands where it should, because the lights are placed in the world.</summary>
    public void Clear() { frame = GlobalTransform; size = frame.Basis.Scale.X; foreach (var s in ships) s?.Clear(); lights.Clear(); }
    Transform3D frame; float size = 1;
    public void Send() { foreach (var s in ships) s?.Send(); lights.Send(); }

    /// <param name="ahead">Where the bow points. Up is roughly where the deck points.</param>
    /// <param name="power">0 for dead engines, 1 for cruising, up to 2 for a full burn.</param>
    /// <param name="lit">The share of its lights that burn.</param>
    /// <param name="seed">Tells two ships of one class apart, by their windows and the dirt on them. It has to stay the same from frame to frame.</param>
    /// <param name="taken">The paint of a captor. It spreads over the hull from the stern as over goes from 0 to 1.</param>
    public void Ship(ShipKind k, Vector3 at, Vector3 ahead, Vector3 up, float length, Paint paint, float power = .5f, float lit = 1, Paint? taken = null, float over = 0, float seed = .5f)
    {
        float pixels = length * Focal / Math.Max(Math.Abs(at.Z), 1e-4f); int level = Ships.Level(k, pixels); var f = (ships[(int)k * 3 + level] ?? ships[(int)k * 3]!).Next(); if (f.IsEmpty) return; var z = -ahead.Normalized(); var x = up.Cross(z); x = x.LengthSquared() < 1e-6f ? Vector3.Right : x.Normalized(); var y = z.Cross(x); Place(f, x * length, y * length, z * length, at);
        f[12] = f[13] = f[14] = f[15] = 1; f[16] = (int)paint + .49f * Math.Clamp(lit, 0, 1); f[17] = .15f + power * .85f; f[18] = (int)(taken ?? paint) + Math.Clamp(seed, .02f, .98f); f[19] = over;
        if (power <= .02f) return; var fire = new Color(.45f, .72f, 1) * (.5f + .6f * power); float burn = length * (.10f + .42f * power);
        // Near the camera each bell has its own fire. One for the whole ship hung as a bar of light in the dark between them.
        if (pixels > 110 && Ships.Engines.TryGetValue(k, out var bells))
        {
            float most = bells.Max(b => b.Wide); foreach (var b in bells) for (int s = b.X > 0 ? -1 : 1; s < 2; s += 2) { var from = at + (x * (b.X * s) + y * b.Up + z * b.Back) * length; Light(Glow.Jet, from, from + z * (burn * MathF.Sqrt(b.Wide / most)), length * b.Wide * 1.45f, fire, 0, at.X * 7 + b.X * 90 * s + b.Up * 50); }
            return;
        }
        var (wide, back) = Ships.Jet(k); var stern = at + z * (length * back);
        Light(Glow.Jet, stern - z * (length * .02f), stern + z * burn, length * wide * 1.5f, fire, 0, k switch { ShipKind.Hauler => 3, ShipKind.Torchship => 5, _ => at.X * 7 });
    }
    /// <param name="b">A light runs from a to b. For round ones both are the same point.</param>
    /// <param name="wide">Half its width.</param>
    /// <param name="tint">Linear color. Values above 1 glow.</param>
    /// <param name="life">How far it is on its way from 0 to 1, for those that change.</param>
    public void Light(Glow kind, Vector3 a, Vector3 b, float wide, Color tint, float life = 0, float seed = 0)
    {
        var f = lights.Next(); if (f.IsEmpty) return; Place(f, frame * a, frame * b, new((int)kind, wide * size, 0), default); f[12] = tint.R; f[13] = tint.G; f[14] = tint.B; f[15] = tint.A; f[16] = life; f[17] = seed; f[18] = f[19] = 0;
    }
    static void Place(Span<float> f, Vector3 x, Vector3 y, Vector3 z, Vector3 at) { f[0] = x.X; f[1] = y.X; f[2] = z.X; f[3] = at.X; f[4] = x.Y; f[5] = y.Y; f[6] = z.Y; f[7] = at.Y; f[8] = x.Z; f[9] = y.Z; f[10] = z.Z; f[11] = at.Z; }
}
