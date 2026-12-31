using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>The eye over a city. It looks at a point on the ground, from the whole city down to the height of a person, and never goes through ground or houses.</summary>
public partial class CityCamera : Camera3D
{
    public CityPlan Plan = null!;
    /// <summary>Compass direction and degrees down, and the distance from the point it looks at. The first set is where it wants to be.</summary>
    public float Az, Down, Away; public Vector2 On; float az, down, away; Vector2 on; float ground; float idle, drift;
    public float Nearest = 7, Widest = 2000; public const float StreetEye = 1.75f;
    /// <summary>Seconds without any input. After a few of them the camera begins to circle slowly.</summary>
    public void Touch() { idle = 0; drift = 0; }

    // ------------------------------------------------------------ the solid city

    float[] tops = []; const int N = 700; float half; IReadOnlyList<(Vector2 At, Vector2 Front, float W, float D, float Top)> roofs = [];
    /// <summary>Where in the city the camera is. It keeps to the floors and the limits of this place.</summary>
    public Stop At { get; private set; } = null!;
    public void Enter(Stop stop) { bool other = At == null || stop.Floor != At.Floor || stop.Height != At.Height; At = stop; (Widest, Nearest, Far, Fov) = (stop.Widest, stop.Nearest, stop.Far, stop.Fov); if (other) Learn(Plan, roofs); }
    public float Floor(Vector2 p) => At.Floor?.Invoke(p) ?? Math.Max(Plan.Y(p), Plan.Water);
    /// <summary>The height of roofs and ground on a grid.</summary>
    public void Learn(CityPlan plan, IEnumerable<(Vector2 At, Vector2 Front, float W, float D, float Top)> more)
    {
        Plan = plan; At ??= plan.Stops[0]; roofs = [.. more]; half = plan.R * 1.25f; tops = new float[N * N]; Array.Fill(tops, -1e4f); float cell = 2 * half / N;
        foreach (var r in plan.Roofs.Concat(roofs))
        {
            if (At.Height < 1e6f && r.Top > Floor(r.At) + At.Height) continue;
            var f = r.Front.Normalized(); var s = new Vector2(-f.Y, f.X); float reach = (r.W + r.D) / 2 + 3; int x0 = Math.Max(0, (int)((r.At.X - reach + half) / cell)), x1 = Math.Min(N - 1, (int)((r.At.X + reach + half) / cell)), y0 = Math.Max(0, (int)((r.At.Y - reach + half) / cell)), y1 = Math.Min(N - 1, (int)((r.At.Y + reach + half) / cell));
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { var d = new Vector2((x + .5f) * cell - half, (y + .5f) * cell - half) - r.At; if (Math.Abs(d.Dot(s)) < r.W / 2 + 1.5f && Math.Abs(d.Dot(f)) < r.D / 2 + 1.5f) tops[y * N + x] = Math.Max(tops[y * N + x], r.Top); }
        }
    }
    public float Top(Vector2 p) { int x = (int)((p.X + half) / (2 * half) * N), y = (int)((p.Y + half) / (2 * half) * N); float g = Floor(p); return x < 0 || y < 0 || x >= N || y >= N ? g : Math.Max(g, tops[y * N + x]); }

    // ------------------------------------------------------------ moving

    public void Jump(float az, float down, float away, Vector2 on) { (Az, Down, Away, On) = (az, down, away, on); Snap(); }
    public void Snap() { (az, down, away, on) = (Az, Down, Away, On); ground = Floor(on); Place(1, 0); }
    public void Move(Vector2 by) { On += by; var mid = At == Plan.Stops[0] ? Plan.Centre : At.On; var d = On - mid; if (d.Length() > At.Reach) On = mid + d.Normalized() * At.Reach; }
    /// <summary>The directions of the screen on the ground.</summary>
    public (Vector2 Right, Vector2 Ahead) Axes { get { var a = CityPlan.Compass(az); return (new(-a.Y, a.X), a); } }

    public void Follow(float dt, float speed = 6)
    {
        idle += dt; if (idle > 7) { drift = MapGeo.Damp(drift, 1.7f, .6f, dt); Az += drift * dt; }
        Away = Math.Clamp(Away, Nearest, Widest * 1.2f); Down = Math.Clamp(Down, -6, 84);
        az = MapGeo.Damp(az, Az, speed, dt); down = MapGeo.Damp(down, Down, speed, dt); away = MathF.Exp(MapGeo.Damp(MathF.Log(away), MathF.Log(Away), speed, dt)); on = new(MapGeo.Damp(on.X, On.X, speed, dt), MapGeo.Damp(on.Y, On.Y, speed, dt)); Place(1 - MathF.Exp(-5 * dt), dt);
    }
    void Place(float ease, float dt)
    {
        // Near the ground the point it looks at rises to the height of a face, and nobody can look down steeply any more.
        float near = MapGeo.Smooth(130, 9, away), g = Floor(on); ground += (g - ground) * ease;
        float look = ground + Mathf.Lerp(4, StreetEye, near) + At.Lift * MapGeo.Smooth(60, At.Away * .9f, away), tilt = Mathf.Lerp(down, Math.Clamp(down, -8, 16), near); var a = CityPlan.Compass(az); float c = MathF.Cos(MapGeo.Rad(tilt)), s = MathF.Sin(MapGeo.Rad(tilt));
        Vector3 Eye(float d) => new(on.X - a.X * d * c, look + s * d, on.Y - a.Y * d * c);
        // Something stands in the way: near the street the camera comes closer, higher up it climbs over the roof.
        float free = away; if (away < 160) { for (float d = 2; d <= away; d += 2) { var q = Eye(d); if (Top(new(q.X, q.Z)) > q.Y - .6f && !Open(new(q.X, q.Z), q.Y)) { free = Math.Max(d - 2.5f, 2.2f); break; } } }
        // From higher up the camera stops before a roof instead of jumping over it, as long as it does not have to come much closer.
        else for (float d = away; d > away * .3f; d *= .97f) { var q = Eye(d); if (Open(new(q.X, q.Z), q.Y - 3)) { free = d; break; } }
        if (At.Solid != null) while (free > 12 && At.Solid(Eye(free))) free *= .96f; bool roofed = Plan.Kind.Roofed && At.Room == 0;
        var p = Eye(free); float floor = Top(new(p.X, p.Z)) + (away > 160 ? 6 : StreetEye - .15f); if (!Open(new(p.X, p.Z), p.Y)) p.Y = Math.Max(p.Y, away < 160 ? Floor(new(p.X, p.Z)) + StreetEye - .15f : floor); if (roofed) p.Y = Math.Min(p.Y, Plan.Roof(new(p.X, p.Z)) - 12);
        if (dt > 0) p = p with { Y = Position.Y + (p.Y - Position.Y) * Math.Max(ease, p.Y - Position.Y > 6 ? .5f : ease) }; p.Y = Math.Max(p.Y, Floor(new(p.X, p.Z)) + 1.2f);
#if DEBUG
        if (Eye4Test is { } own) { on = new(own.At.X, own.At.Z); LookAtFromPosition(own.From, own.At, Vector3.Up); Rotate(-GlobalBasis.Z.Normalized(), own.Roll); Fov = own.Wide; Near = Math.Clamp(own.From.DistanceTo(own.At) * .002f, .08f, 2); return; }
#endif
        if (Watch4Test?.Invoke() is { } who) { p = who.At + new Vector3(who.Toward.X, 0, who.Toward.Z).Rotated(Vector3.Up, MapGeo.Rad(-az)) * (away * c) + new Vector3(0, away * s, 0); on = new(who.At.X, who.At.Z); look = who.At.Y; }
        var aim = new Vector3(on.X, look, on.Y); if (p.DistanceSquaredTo(aim) < 1) aim = p + new Vector3(a.X, -s, a.Y); LookAtFromPosition(p, aim, Vector3.Up); Near = Math.Clamp((p.Y - floor) * .03f + free * .004f, .12f, Math.Max(6, away * .006f));
    }
    /// <summary>For pictures of one person: where they are and where they look. The camera stays in front of them.</summary>
    public Func<(Vector3 At, Vector3 Toward)?>? Watch4Test;
#if DEBUG
    /// <summary>A camera that goes anywhere, for the pictures of the HC (Footage4Test.cs).</summary>
    public (Vector3 From, Vector3 At, float Wide, float Roll)? Eye4Test { get => own4Test; set { own4Test = value; foreach (var n in new[] { "move", "figure" }) CityParts.Look(n).SetShaderParameter("melting", value == null ? 40f : 0f); } } (Vector3 From, Vector3 At, float Wide, float Roll)? own4Test;
#endif
    bool Open(Vector2 p, float y) => Top(p) < y - .5f;
}
