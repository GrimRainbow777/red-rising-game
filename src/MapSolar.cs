using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The composed view of the Solar System: where the camera stands, how steeply it looks down, and its lens.</summary>
public struct Pose
{
    public Vector3 At; public float Tilt; public Lens Lens;
}

/// <summary>
/// The Solar System view: the Sun, all planets on one tilted disc, the belt and the orbits. Distances are squeezed so that every world is large enough to click.
/// The planets only sway around their places, so the picture stays composed however long a turn takes.
/// </summary>
public partial class MapSolar : Node3D
{
    public sealed class Planet
    {
        public World? World; public string Name = ""; public MapBody Body = null!; public float Orbit, Angle, Tall, Broad, Size, Sway, Spin, MinPx; public ShaderMaterial? Line; public Planet? Around;
        public Vector3 Centre; public float Radius, Hover, Px; public Vector2 Screen; public double Lon; public float Lat = .32f, Drift, Here = 1; public bool InMatch = true;
        /// <summary>The Belt is a world without a planet: two stations among rocks, which MapSights draws.</summary>
        public bool Hollow => World == Rules.World.Belt;
        /// <summary>Its radius on the canvas when the camera stands before it, how near it is to that now (1 when it is there), and the direction of its light for the camera.</summary>
        public float Rest, Close; public Vector3 Sun = MapGeo.Sun, Seen;
        /// <summary>1 for a planet that stands well before the camera, 0 for one beside or behind it.</summary>
        public float Ahead = 1;
        /// <summary>Its radius on the canvas in the composed view, whether the camera is on its way to or from it, and the side from which the camera looks at it: the same from which the player has looked at the Sun.</summary>
        public float Usual, Goal, Side;
    }
    public readonly List<Planet> Planets = []; readonly Dictionary<World, Planet> byWorld = [];
    readonly ShaderMaterial star = MapArt.Material("sun"), corona = MapArt.Material("corona", -2), rock = MapArt.Material("rock"); readonly MeshInstance3D sun, glow; readonly MultiMeshInstance3D belt; float time;
    public const float SunSize = 1.6f;
    /// <summary>Where the Sun stands on the canvas, and its radius there.</summary>
    public Vector2 SunAt; public float SunPx = 1;

    public MapSolar()
    {
        starSolid = star.Shader; starFaint = MapBody.Sheer(starSolid);
        AddChild(sun = new MeshInstance3D { Mesh = new SphereMesh { Radius = SunSize, Height = SunSize * 2, RadialSegments = 64, Rings = 32 }, MaterialOverride = star });
        AddChild(glow = new MeshInstance3D { Mesh = new QuadMesh { Size = new(12.4f, 12.4f) }, MaterialOverride = corona, Scale = Vector3.One * SunSize });
        // Angles: 0 is right, 90 is towards the player, 180 is left. "tall" is the angle when the free space is not wider than high.
        Add(World.Mercury, "Mercury", 3.4f, 22, .46f, 16, tall: 8); Add(World.Venus, "Venus", 5.2f, 155, .82f, 24, tall: 200); var earth = Add(World.Earth, "Earth", 7.4f, 70, .90f, 26, tall: 38);
        Add(World.Luna, "Luna", 2.2f, -24, .42f, 16).Around = earth; Add(World.Mars, "Mars", 9.6f, 126, .78f, 24, tall: 128);
        Add(World.Belt, "The Belt", 11.35f, 88, .52f, 20, tall: 98);
        Add(World.Jupiter, "Jupiter", 13.6f, 24, 1.80f, 44, tall: 66); Add(World.Saturn, "Saturn", 16.4f, 168, 1.30f, 30, tall: 222);
        Add(null, "Uranus", 20.5f, 312, .80f, 11, MapArt.Uranus); Add(null, "Neptune", 24f, 246, .82f, 10, MapArt.Neptune).Broad = MapGeo.Rad(-34);
        AddChild(belt = Belt(1500));
    }
    Planet Add(World? w, string name, float orbit, float angle, float size, float minPx, BodyLook? look = null, float? tall = null)
    {
        var p = new Planet { World = w, Name = name, Orbit = orbit, Angle = MapGeo.Rad(angle), Tall = MapGeo.Rad(tall ?? angle), Size = size, MinPx = minPx, Sway = .05f, Spin = w is World.Jupiter or World.Saturn or null ? .10f : .05f, Body = new MapBody(look ?? MapArt.Of(w!.Value)), Lon = Planets.Count * 1.3 };
        AddChild(p.Body); Planets.Add(p); if (w is { } k) byWorld[k] = p; return p;
    }
    public Planet Of(World w) => byWorld[w];
    /// <summary>
    /// How much of a round thing may be drawn, seen from the camera. MapBody.Unstretched slants everything towards the camera, so that it looks round wherever it stands on the screen.
    /// But what stands right beside the camera would be slanted without end, and its flat side would lie over half the screen like a gray wedge. So it fades before it gets there, long after it has left the picture.
    /// </summary>
    public static float InFront(Vector3 seen, float size) => MapGeo.Smooth(1.2f, 1.7f, -seen.Z / size);

    public override void _Ready()
    {
        foreach (var p in Planets.Where(p => p.Around == null && !p.Hollow))
        {
            p.Line = MapArt.Material("orbit", -5); p.Line.SetShaderParameter(Param.Tint, Ui.Text);
            AddChild(new MeshInstance3D { Mesh = Circle(p.Orbit, 256), MaterialOverride = p.Line });
        }
    }

    /// <summary>The composed view, chosen so that every playable world fits into the free part of the screen. The player moves the camera away from here, but its lens stays the same.</summary>
    /// <param name="left">What a note covers on the left side. The picture gets smaller and moves away from it, but everything stands where it always does.</param>
    /// <param name="right">The same on the right side.</param>
    public Pose View(Vector2 view, Rect2 clear, float left = 0, float right = 0)
    {
        float aspect = clear.Size.X / Math.Max(clear.Size.Y, 1), tilt = Mathf.Lerp(.95f, .56f, MapGeo.Smooth(.8f, 2.2f, aspect)), far = 44; narrow = MapGeo.Smooth(1.75f, 1.15f, aspect); broad = MapGeo.Smooth(1.9f, 2.4f, aspect);
        var facing = Basis.FromEuler(new Vector3(-tilt, 0, 0)); var pose = new Pose { Tilt = tilt, At = facing.Z * far };
        var back = facing.Transposed(); Vector2 lo = Vector2.Inf, hi = -Vector2.Inf; float top = 1e9f; bool small = !byWorld[World.Jupiter].InMatch;
        foreach (var p in Planets)
        {
            // On a small map the picture shows the inner planets only, so that the worlds in play are as large as they can be.
            if (small && p.Orbit > 10) continue;
            var c = back * (Spot(p) - pose.At); if (p.World == null) { top = Math.Min(top, c.Y / c.Z); continue; } float r = p.Size * (p.World == World.Saturn ? 2.1f : 1.1f); var q = new Vector2(c.X, -c.Y) / -c.Z; float s = r / -c.Z;
            lo = lo.Min(q - new Vector2(s, s)); hi = hi.Max(q + new Vector2(s, s));
        }
        lo.Y = Math.Min(lo.Y, top * 1.03f);   // the outer planets as well
        // Room for the names under the planets.
        var room = new Rect2(clear.Position + new Vector2(left + 46, 26), (clear.Size - new Vector2(left + right + 92, 104)).Max(new Vector2(80, 80))); float focal = Math.Min(room.Size.X / (hi.X - lo.X), room.Size.Y / (hi.Y - lo.Y));
        pose.Lens = new Lens { View = view, Focal = focal, Centre = room.GetCenter() - (lo + hi) / 2 * focal }; return pose;
    }
    public float Narrow => narrow; float narrow, broad;   // 0 to 1: how much the free space is too narrow, or too low, for the usual places
    Vector3 Spot(Planet p)
    {
        float a = p.Angle + (p.Tall - p.Angle) * narrow + p.Broad * broad + p.Sway * MathF.Sin(time * .11f + p.Orbit); var v = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * p.Orbit;
        return p.Around is { } o ? Spot(o) + (v + new Vector3(0, .55f, 0)) * Math.Max(1, o.Radius / o.Size) : v;
    }

    /// <summary>In a small window the planets grow a little compared with their orbits, so they never get too small to hit.</summary>
    public void Fit(in Pose cam) { foreach (var p in Planets) { p.Centre = Spot(p); float far = (cam.At - p.Centre).Length(); p.Radius = Math.Max(p.Size, p.MinPx * far / cam.Lens.Focal); p.Usual = p.Radius * cam.Lens.Focal / far; } }
    /// <summary>The camera has gone a little further round the Sun, or higher: every world shows more of that side.</summary>
    /// <param name="high">How much more steeply it looks down than in the composed view.</param>
    public void Turn(float round, float high) { float up = high * .6f - lift; lift += up; if (round != 0 || up != 0) foreach (var p in Planets) { p.Lon += round; p.Lat += up; } }
    float lift;

    /// <summary>The planets move on. They come softly to rest during a flight, so that the target does not run away.</summary>
    public void Advance(float dt, bool free) { pace = MapGeo.Damp(pace, free ? 1 : 0, 3, dt); time += dt * pace; }
#if DEBUG
    public void Stop4Test(float t) { time = t; pace = 0; for (int i = 0; i < Planets.Count; i++) (Planets[i].Lon, Planets[i].Drift) = (i * 1.3 - t * .05, 0); }
#endif
    float pace = 1; readonly Shader starSolid, starFaint;

    /// <summary>Works out where the camera sees every planet, and how large.</summary>
    /// <param name="from">The two worlds between which the camera flies, or the one before which it stands.</param>
    public void Look(in Transform3D cam, in Lens lens, World? from, World? to, float dt)
    {
        var back = cam.AffineInverse(); var centre = back * Vector3.Zero; SunAt = On(centre, lens); SunPx = centre.Z < 0 ? SunSize * lens.Focal / -centre.Z : 0;
        foreach (var p in Planets)
        {
            p.Seen = back * p.Centre; p.Px = p.Seen.Z < 0 ? p.Radius * lens.Focal / -p.Seen.Z : 0; p.Ahead = InFront(p.Seen, p.Radius * (p.World == World.Saturn ? 2.2f : 1)); p.Screen = On(p.Seen, lens); p.Close = p.Rest > 0 ? p.Radius * lens.Focal / Math.Max(p.Seen.Length(), .01f) / p.Rest : 0;
            // A planet between the player and the Sun would be black, so part of the light always comes from the player's side. Before a world it comes from the upper left, as on every map, but not on a planet that only grows because the player looks at the Solar System from nearer.
            p.Goal = MapGeo.Damp(p.Goal, p.World is { } w && (w == from || w == to) ? 1 : 0, 10, dt); float near = p.Rest > 0 ? Mathf.Lerp(Math.Min(p.Close, p.Usual / p.Rest), p.Close, p.Goal) : p.Close;
            p.Sun = (cam.Basis.Inverse() * -p.Centre.Normalized() + new Vector3(0, .25f, .85f)).Normalized().Slerp(MapGeo.Sun, MapGeo.Smooth(.15f, .8f, near));
        }
    }
    /// <summary>Where a place is on the canvas. One behind the camera is far outside, on its own side, so that the lanes still lead there.</summary>
    static Vector2 On(Vector3 seen, in Lens lens) => seen.Z < 0 ? lens.Screen(seen) : lens.Centre + new Vector2(seen.X, -seen.Y).Normalized() * 9999;
    /// <param name="staged">The world that MapScene draws in detail. Over it lies its simple picture, which fades with seen. Without a surface both look the same, and the simple one is left out.</param>
    /// <param name="light">Falls to 0 before a world, where nothing else of the Solar System shall be seen.</param>
    public void Show(float dt, in Transform3D cam, in Lens lens, World? staged, float seen, bool surface, float light, float want)
    {
        var fire = light < .999f ? starFaint : starSolid; if (star.Shader != fire) star.Shader = fire; star.SetShaderParameter(MapBody.Presence, light); corona.SetShaderParameter(Param.Light, light); rock.SetShaderParameter(Param.Light, light); belt.Visible = sun.Visible = light > .02f;
        glow.Basis = cam.Basis.Scaled(Vector3.One * SunSize); belt.Rotation = new(0, -time * .006f, 0);
        foreach (var p in Planets)
        {
            bool chosen = staged != null && p.World == staged; if (!chosen || seen == 0) { p.Drift = MapGeo.Damp(p.Drift, p.Spin, 1.5f, dt); p.Lon -= dt * p.Drift; p.Lat = MapGeo.Damp(p.Lat, .32f + lift, 1.5f, dt); } else p.Drift = 0;
            // A world that was on the screen a moment ago is still there in full.
            p.Here = chosen ? 1 : MapGeo.Damp(p.Here, want, 14, dt);
            p.Body.Visible = !p.Hollow && p.Ahead > .01f && (chosen ? surface ? seen < 1 : seen == 0 : p.Here > .01f); if (p.Line != null) { float a = MathF.Atan2(p.Centre.Z, p.Centre.X) / MathF.Tau; p.Line.SetShaderParameter(Param.Head, a - MathF.Floor(a)); p.Line.SetShaderParameter(Param.Gap, p.Radius / p.Orbit / MathF.Tau * 1.9f); p.Line.SetShaderParameter(Param.Light, light * (p.InMatch || p.World == null ? 1 : .5f)); }
            if (!p.Body.Visible) continue;
            p.Body.Turn.Lon = p.Lon; p.Body.Turn.Lat = p.Lat; p.Body.Hover = p.Hover; p.Body.Dim = p.InMatch || p.World == null ? 1 : .34f; p.Body.Stand(p.Seen, p.Radius * (chosen && seen > 0 ? 1.003f : 1), cam); p.Body.Show(p.Sun, dt); p.Body.Fade((chosen ? 1 - seen : p.Here) * p.Ahead, chosen && seen > 0);
        }
    }

    /// <summary>An orbit as on a chart: a fine circle with a tick at every fifth degree, and a longer one at every thirtieth. UV.y tells the shader how strong a tick is.</summary>
    static ArrayMesh Circle(float r, int n)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); void Put(float turn, float away, float tick) { float a = turn * MathF.Tau; v.Add(new(MathF.Cos(a) * away, 0, MathF.Sin(a) * away)); uv.Add(new(turn, tick)); }
        for (int i = 0; i < n; i++) { Put((float)i / n, r, 0); Put((i + 1f) / n, r, 0); }
        for (int i = 0; i < 72; i++) { bool long0 = i % 6 == 0; float half = long0 ? .13f : .055f; Put(i / 72f, r - half, long0 ? 1 : .5f); Put(i / 72f, r + half, long0 ? 1 : .5f); }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, arr); return m;
    }
    MultiMeshInstance3D Belt(int count)
    {
        var rng = new Random(11); float N() => (float)rng.NextDouble();
        // One lumpy stone, turned and stretched differently for each.
        var ball = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 7, Rings = 4 }; var arr = ball.GetMeshArrays(); var v = (Vector3[])arr[(int)Mesh.ArrayType.Vertex]; for (int i = 0; i < v.Length; i++) { var p = v[i]; v[i] = p * (.78f + .30f * MathF.Sin(p.X * 3.1f + 1) * MathF.Cos(p.Y * 2.7f + p.Z * 3.7f)); } arr[(int)Mesh.ArrayType.Vertex] = v;
        var stone = new ArrayMesh(); stone.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = stone, InstanceCount = count };
        for (int i = 0; i < count; i++)
        {
            float a = N() * MathF.Tau, r = 11.25f + (N() + N() - 1) * .75f, s = .020f + .075f * MathF.Pow(N(), 6); var b = Basis.FromEuler(new(N() * 6, N() * 6, N() * 6)).Scaled(new Vector3(1, .6f + N() * .6f, .6f + N() * .6f) * s);
            mm.SetInstanceTransform(i, new(b, new(MathF.Cos(a) * r, (N() + N() - 1) * .22f, MathF.Sin(a) * r))); float t = .7f + .3f * N(); mm.SetInstanceColor(i, new Color(t, t * .90f, t * .78f));
        }
        return new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = rock };
    }
}
