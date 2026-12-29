using Godot;
using Color = Godot.Color;

namespace RedRising;

public enum ShipKind { Dreadnought, Destroyer, Torchship, Shuttle, Hauler, Ripwing, Starshell, Droppod }

/// <summary>
/// The ship models. Each is one mesh, one unit long, with its bow towards -z and its deck towards +y. tools/make_ships.py makes them.
/// One gives a single ship that can stand anywhere. A Fleet draws hundreds of them, with their engines and all light around them, in one draw call for each kind.
/// </summary>
public static class Ships
{
    /// <summary>Real sizes compared with one another, for scenes where several kinds stand side by side. A shuttle is 1.</summary>
    public static float Size(ShipKind k) => k switch { ShipKind.Dreadnought => 40, ShipKind.Destroyer => 22, ShipKind.Torchship => 17, ShipKind.Hauler => 12, ShipKind.Ripwing => .7f, ShipKind.Starshell => .14f, ShipKind.Droppod => .35f, _ => 1 };
    /// <summary>Windows along one unit of the hull. Small craft have real windows in their models.</summary>
    static float Grain(ShipKind k) => k switch { ShipKind.Dreadnought => 170, ShipKind.Destroyer => 120, ShipKind.Torchship => 110, ShipKind.Hauler => 90, _ => 34 };
    /// <summary>The width of all engines together, and how far behind the middle they end.</summary>
    internal static (float Wide, float Back) Jet(ShipKind k) => k switch { ShipKind.Dreadnought => (.050f, .475f), ShipKind.Destroyer => (.052f, .455f), ShipKind.Torchship => (.060f, .46f), ShipKind.Hauler => (.085f, .46f), ShipKind.Ripwing => (.085f, .42f), ShipKind.Shuttle => (.12f, .47f), _ => (.10f, .46f) };

    static string Path(ShipKind k) => $"res://assets/ships/{k.ToString().ToLowerInvariant()}.glb"; static readonly Mesh?[] meshes = new Mesh?[16];
    /// <summary>Starts to load all models in the background.</summary>
    public static void Preload() { foreach (var k in Enum.GetValues<ShipKind>()) if (meshes[(int)k] == null) MapArt.Get<PackedScene>(Path(k)); }
    /// <summary>True once no model has to be waited for.</summary>
    public static bool Ready => Enum.GetValues<ShipKind>().All(k => meshes[(int)k] != null || MapArt.Settled(Path(k)));
    /// <param name="far">The simple copy of the larger ships, for lengths below 120 pixels. It stays clear where the full model would only shimmer.</param>
    public static Mesh Of(ShipKind k, bool far = false)
    {
        far &= HasFar(k); int i = (int)k + (far ? 8 : 0); if (meshes[i] is { } m) return m;
        var scene = MapArt.Now<PackedScene>(Path(k))!.Instantiate(); foreach (var part in scene.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) meshes[(int)k + (part.Name == "far" ? 8 : 0)] = part.Mesh; scene.Free(); return meshes[i]!;
    }
    internal static bool HasFar(ShipKind k) => k is ShipKind.Dreadnought or ShipKind.Destroyer or ShipKind.Torchship or ShipKind.Hauler;
    /// <param name="crowd">True when the color of the House and the power of the engines come with each instance.</param>
    public static ShaderMaterial Skin(ShipKind k, bool crowd = false) { var m = MapArt.Material("hull"); m.SetShaderParameter(Param.Grain, Grain(k)); m.SetShaderParameter("crowd", crowd); if (crowd) m.SetShaderParameter("tinge", k is ShipKind.Hauler or ShipKind.Shuttle ? 0 : .15f); m.SetShaderParameter(Param.Sun, MapGeo.Sun); return m; }

    /// <summary>The color of a House as paint on a hull: deeper than on a panel, but still easy to tell from the others.</summary>
    internal static Vector3 Coat(Color c) => new(MathF.Pow(c.R, 1.5f), MathF.Pow(c.G, 1.5f), MathF.Pow(c.B, 1.5f));
    /// <summary>One ship as a node, for example a shuttle over a city. Its light comes from a fixed direction in the world.</summary>
    public static MeshInstance3D One(ShipKind k, Color house, Vector3 sun)
    {
        var skin = Skin(k); skin.SetShaderParameter("house", Coat(house)); skin.SetShaderParameter(Param.Sun, sun); skin.SetShaderParameter("sun_in_world", true); return new MeshInstance3D { Mesh = Of(k), MaterialOverride = skin };
    }
}

/// <summary>
/// Many ships and lights that are placed anew in every frame: Clear, any number of Ship and Light calls, then Send.
/// All places are in the space of this node. The camera has to be the one that looks at it.
/// </summary>
public partial class Fleet : Node3D
{
    /// <summary>What a light looks like. The shader glow.gdshader draws them, and the order must be the same there.</summary>
    public enum Glow { Star, Beam, Fire, Jet, Fountain, Blast, Smoke, Umbrella }

    /// <summary>One list of instances that the graphics card draws at once.</summary>
    sealed class Crowd
    {
        public readonly MultiMeshInstance3D Node; readonly MultiMesh all; readonly float[] data; readonly int most; int count, sent = -1;
        /// <summary>Numbers for each instance: a matrix with 12, a color and four of our own.</summary>
        const int Step = 20;
        public Crowd(Mesh mesh, Material skin, int most, float bias)
        {
            this.most = most; data = new float[most * Step]; all = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = most, VisibleInstanceCount = 0 };
            // The box lies in front of the camera, because the level of detail depends on its distance. The bias tells how small the ships really are.
            Node = new MultiMeshInstance3D { Multimesh = all, MaterialOverride = skin, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new(-40, -40, -60), new(80, 80, 58.5f)), LodBias = bias, Visible = false };
        }
        public void Clear() => count = 0;
        public Span<float> Next() => count < most ? data.AsSpan(count++ * Step, Step) : default;
        public void Send()
        {
            if (count == 0 && sent == 0) return; if (count > 0) all.Buffer = data; if (count != sent) { all.VisibleInstanceCount = count; Node.Visible = count > 0; sent = count; }
        }
    }
    readonly Crowd?[] ships = new Crowd?[16]; readonly Crowd lights; readonly ShaderMaterial[] skins = new ShaderMaterial[8];
    /// <summary>Canvas pixels per unit at distance 1. It decides which ships are far away.</summary>
    public float Focal = 1000;
    /// <summary>Ships below this length in pixels use the simple copy.</summary>
    static float Simple => Settings.LowGraphics ? 250 : 120;

    public Fleet(int lightsAtMost = 900)
    {
        foreach (var k in Enum.GetValues<ShipKind>())
        {
            var skin = skins[(int)k] = Ships.Skin(k, true); for (int far = 0; far < (Ships.HasFar(k) ? 2 : 1); far++) AddChild((ships[(int)k + far * 8] = new Crowd(Ships.Of(k, far > 0), skin, k switch { ShipKind.Starshell or ShipKind.Droppod => 160, _ => 64 }, far > 0 ? 1 : k is ShipKind.Dreadnought or ShipKind.Destroyer ? .16f : .05f)).Node);
        }
        lights = new Crowd(new QuadMesh { Size = new(2, 2) }, MapArt.Material("glow", 3), lightsAtMost, 1); lights.Node.TopLevel = true; lights.Node.CustomAabb = new(new(-500, -500, -500), new(1000, 1000, 1000)); AddChild(lights.Node);
    }
    /// <summary>The light on all ships: the direction of the sun, and the color and direction of what the ground below throws back. Directions are in the space of the camera.</summary>
    public void Shine(Vector3 sun, Color ground, Vector3 below) { var c = ground.SrgbToLinear(); foreach (var s in skins) { s.SetShaderParameter(Param.Sun, sun); s.SetShaderParameter("bounce", new Vector3(c.R, c.G, c.B)); s.SetShaderParameter("below", below); } }

    /// <summary>Call it once this node stands where it should, because the lights are placed in the world.</summary>
    public void Clear() { frame = GlobalTransform; size = frame.Basis.Scale.X; foreach (var s in ships) s?.Clear(); lights.Clear(); }
    Transform3D frame; float size = 1;
    public void Send() { foreach (var s in ships) s?.Send(); lights.Send(); }

    /// <param name="ahead">Where the bow points. Up is roughly where the deck points.</param>
    /// <param name="power">0 for dead engines, 1 for cruising, up to 2 for a full burn.</param>
    public void Ship(ShipKind k, Vector3 at, Vector3 ahead, Vector3 up, float length, Color house, float power = .5f)
    {
        bool far = Ships.HasFar(k) && length * Focal < Simple * Math.Abs(at.Z); var f = ships[(int)k + (far ? 8 : 0)]!.Next(); if (f.IsEmpty) return; var z = -ahead.Normalized(); var x = up.Cross(z); x = x.LengthSquared() < 1e-6f ? Vector3.Right : x.Normalized(); var y = z.Cross(x); Place(f, x * length, y * length, z * length, at); var c = Ships.Coat(house); f[12] = f[13] = f[14] = f[15] = 1; f[16] = c.X; f[17] = c.Y; f[18] = c.Z; f[19] = .15f + power * .85f;
        if (power <= .02f) return; var (wide, back) = Ships.Jet(k); var stern = at + z * (length * back);
        Light(Glow.Jet, stern - z * (length * .02f), stern + z * (length * (.10f + .42f * power)), length * wide * 1.5f, new Color(.45f, .72f, 1) * (.5f + .6f * power), 0, k switch { ShipKind.Hauler => 3, ShipKind.Torchship => 5, _ => at.X * 7 });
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
