using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>The eye over a city. It looks at a point on the ground, from the whole city down to the height of a person, and never goes through ground or houses.</summary>
public partial class CityCamera : Camera3D
{
    public CityPlan Plan = null!;
    /// <summary>Compass direction and degrees down, and the distance from the point it looks at. The first set is where it wants to be.</summary>
    public float Az, Down, Away; public Vector2 On; float az, down, away; Vector2 on;
    float ground, lift, close = 1, idle, drift;   // the height that counts as the floor below that point, how far something solid pushes the eye up or down, and how much of the distance is free
    public float Nearest = 7, Widest = 2000; public const float StreetEye = 1.75f;
    /// <summary>Seconds without any input. After a few of them the camera begins to circle slowly, until the player takes it into the own hand.</summary>
    public void Touch(bool hand = false) { idle = hand ? float.MinValue : Math.Min(idle, 0); drift = 0; }

    // ------------------------------------------------------------ the solid city

    float[] tops = []; const int N = 700; float half; IReadOnlyList<(Vector2 At, Vector2 Front, float W, float D, float Top)> roofs = [];
    /// <summary>Where in the city the camera is. It keeps to the floors and the limits of this place.</summary>
    public Stop At { get; private set; } = null!;
    public void Enter(Stop stop) { bool other = At == null || stop.Floor != At.Floor || stop.Height != At.Height; At = stop; idle = 0; (Widest, Nearest, Far, Fov) = (stop.Widest, stop.Nearest, stop.Far, stop.Fov); if (other) Learn(Plan, roofs); }
    public float Floor(Vector2 p) => At.Floor?.Invoke(p) ?? Math.Max(Plan.Y(p), Plan.Water);
    /// <summary>Nothing at all is there, only air or space between the decks.</summary>
    bool Void(Vector2 p) => Floor(p) < At.Gap;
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

    static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
    public void Jump(float az, float down, float away, Vector2 on) { (Az, Down, Away, On) = (az, down, away, on); Snap(); }
    public void Snap() { (az, down, away, on) = (Az, Down, Away, On); ground = Floor(on); Let(); Clear(0); Place(); }
    /// <summary>The player takes over while the camera is on a way of its own. Only a part of that way is left, so that it comes to rest softly.</summary>
    public void Halt(float left) { Az = az + (Az - az) * left; Down = down + (Down - down) * left; On = on + (On - on) * left; Away = Math.Min(Widest, away * MathF.Pow(Away / away, left)); }
    public void Move(Vector2 by) { Let(); On = Within(On + by); }
    Vector2 Within(Vector2 p) { var mid = At == Plan.Stops[0] ? Plan.Centre : At.On; return mid + (p - mid).LimitLength(At.Reach); }
    /// <summary>The directions of the screen on the ground.</summary>
    public (Vector2 Right, Vector2 Ahead) Axes { get { var a = CityPlan.Compass(az); return (new(-a.Y, a.X), a); } }
    /// <summary>Turns the view at once, without any delay. In a street, where nobody can look down steeply, the tilt that is seen follows the hand and not the one that is wished for.</summary>
    public void Turn(float by, float tilt)
    {
        if (!gripped) Let(); Az += by; az += by; float street = Street(away), to = down + tilt; if (tilt < 0 && lift > .3f || tilt > 0 && lift < -.3f) return;
        if (down > 16 && street > 0) to = tilt > 0 ? Math.Max(down, Math.Min(to, street > .9f ? 16 : 84)) : Math.Max(16, down + tilt / Math.Max(1 - street, .02f)); to = Math.Clamp(to, -6, 84); Down += to - down; down = to;
    }

    /// <param name="led">The way is one of the game's own, such as the arrival, and the floor below the view counts at once.</param>
    public void Follow(float dt, float speed, bool led = false)
    {
        idle += dt; if (idle > 7) { drift = MapGeo.Damp(drift, 1.7f, .6f, dt); Az += drift * dt; }
        Away = Math.Clamp(Away, Nearest, Widest * 1.2f); Down = Math.Clamp(Down, -6, 84); float was = away, soon = dt * 5 * (led ? 1 : gripped ? 0 : MapGeo.Smooth(160, 40, away));
        az = MapGeo.Damp(az, Az, speed, dt); down = MapGeo.Damp(down, Down, speed, dt); away = MathF.Exp(MapGeo.Damp(MathF.Log(away), MathF.Log(Away), speed, dt));
        if (held == null) { var old = on; on = new(MapGeo.Damp(on.X, On.X, speed, dt), MapGeo.Damp(on.Y, On.Y, speed, dt)); float way = on.DistanceTo(old), zoom = Math.Abs(away - was); Sink(was, way + zoom, way * Mathf.Lerp(.35f, 2, MapGeo.Smooth(400, 60, away)) + zoom * 1.5f, soon); Clear(dt); }
        else { if (away != was) Zoom(was, soon); if (gripped) Drag(); Clear(dt); if (Holds) for (int i = 0; i < 3; i++) on = Within(on + Back().By); On = on; }
        Place(); if (gripped && !Holds) Take(hand); else if (!gripped && Math.Abs(away / Away - 1) < 1e-3f) Let();
    }
    /// <summary>The floor below the view counts only as far as the camera moves, or the picture would go on by itself after every step over a cliff. Near the ground it counts at once.</summary>
    void Sink(float was, float way, float most, float soon)
    {
        // Over decks and between them the height that it already has will do.
        bool decks = At.Gap > float.MinValue; if (decks) ground += Rise(was) - Rise(away); if (Void(on)) return; float want = Floor(on) - ground, now = 1 - MathF.Exp(-soon); if (decks) want = Math.Clamp(0, want - Math.Max(Raised(away), 0), want); ground += Math.Clamp(want * (1 - MathF.Exp(-way / (.35f * away))), -most, most) * (1 - now) + want * now;
    }
    /// <summary>Near the ground the point it looks at rises to the height of a face, and nobody can look down steeply any more.</summary>
    static float Street(float away) => MapGeo.Smooth(130, 9, away); float Raised(float away) => At.Lift * MapGeo.Smooth(60, At.Away * .9f, away); float Rise(float away) => Mathf.Lerp(4, StreetEye, Street(away)) + Raised(away); float Tilt => Mathf.Lerp(down, Math.Clamp(down, -8, 16), Street(away));
    Vector3 Eye(float d) { var a = CityPlan.Compass(az); var (s, c) = MathF.SinCos(MapGeo.Rad(Tilt)); return new(on.X - a.X * d * c, ground + Rise(away) + s * d, on.Y - a.Y * d * c); }
    bool Roofed => Plan.Kind.Roofed && At.Room == 0;
    /// <summary>Looks for whatever stands in the way. The eye comes nearer quickly, and goes back softly.</summary>
    void Clear(float dt)
    {
        // Near the street the camera comes closer than the first thing between it and what it looks at.
        float free = away; bool Shut(float d) { var q = Eye(d); return Top(Flat(q)) >= q.Y - .5f; } bool Low(float d) { var q = Eye(d); return !Open(Flat(q), q.Y - 3); } bool Rock(float d) => At.Solid!(Eye(d));
        if (away < 160) { for (float d = 2; d <= away; d += 2) if (Shut(d)) { free = Math.Max(Edge(Shut, d - 2, d) - 1.5f, 2.2f); break; } }
        // From higher up it stops before a roof instead of jumping over it, as long as it does not have to come much closer.
        else if (Low(away)) for (float d = away * .97f; d > away * .3f; d *= .97f) if (!Low(d)) { free = Edge(Low, d, d / .97f); break; }
        if (At.Solid != null && free > 12 && Rock(free)) { do free *= .96f; while (free > 12 && Rock(free)); free = Edge(Rock, free, free / .96f); }
        close = dt == 0 ? free / away : MapGeo.Damp(close, free / away, free < close * away ? 14 : 4, dt);
        var p = Eye(away * close); var at = Flat(p); float up = p.Y; if (!Open(at, up)) up = Math.Max(up, away < 160 ? Floor(at) + StreetEye - .15f : Top(at) + 6); if (Roofed) up = Math.Min(up, Plan.Roof(at) - 12); up -= p.Y; lift = dt == 0 ? up : MapGeo.Damp(lift, up, up - lift > 6 ? 14 : 6, dt);
        static float Edge(Func<float, bool> shut, float open, float closed) { for (int i = 0; i < 6; i++) { float mid = (open + closed) / 2; if (shut(mid)) closed = mid; else open = mid; } return open; }
    }
    /// <summary>Where the eye is now, and what it looks at.</summary>
    (Vector3 From, Vector3 To) Pose()
    {
        var p = Eye(away * close); p.Y = Math.Max(p.Y + lift, Floor(Flat(p)) + 1.2f); if (Roofed) p.Y = Math.Min(p.Y, Plan.Roof(Flat(p)) - 6);
        var to = new Vector3(on.X, ground + Rise(away), on.Y); if (At.Solid is { } rock) for (int i = 0; i < 60 && rock(p) && p.DistanceSquaredTo(to) > 9; i++) p = p.Lerp(to, .05f); if (p.DistanceSquaredTo(to) < 1) { var a = CityPlan.Compass(az); to = p + new Vector3(a.X, -MathF.Sin(MapGeo.Rad(Tilt)), a.Y); } return (p, to);
    }
    void Place()
    {
#if DEBUG
        if (Eye4Test is { } own) { on = new(own.At.X, own.At.Z); LookAtFromPosition(own.From, own.At, Vector3.Up); Rotate(-GlobalBasis.Z.Normalized(), own.Roll); Fov = own.Wide; Near = Math.Clamp(own.From.DistanceTo(own.At) * .002f, .08f, 2); return; }
#endif
        var (p, to) = Pose();
        if (Watch4Test?.Invoke() is { } who) { var (s, c) = MathF.SinCos(MapGeo.Rad(Tilt)); p = who.At + new Vector3(who.Toward.X, 0, who.Toward.Z).Rotated(Vector3.Up, MapGeo.Rad(-az)) * (away * c) + new Vector3(0, away * s, 0); on = new(who.At.X, who.At.Z); to = who.At; }
        LookAtFromPosition(p, to, Vector3.Up); Near = Math.Clamp((p.Y - Top(Flat(p)) - (away > 160 ? 6 : StreetEye - .15f)) * .03f + away * close * .004f, .12f, Math.Max(6, away * .006f));
    }

    // ------------------------------------------------------------ the hand

    // What the hand holds, or what the wheel leads to, and the street in front of it. Points of the picture are measured from its middle, in halves of its height, with y upwards.
    Vector3? held; Vector3 foot; Vector2 hand, last; bool gripped, firm; float deep;
    /// <summary>What was grabbed is still under the pointer. Near the horizon and at the end of the city it slips.</summary>
    bool Holds => gripped && firm; public bool Stuck { get; private set; }
    Vector3 Ray(Basis b, Vector2 at) { float k = MathF.Tan(MapGeo.Rad(Fov) / 2); return (b * new Vector3(at.X * k, at.Y * k, -1)).Normalized(); }
    /// <summary>What is seen at a point of the picture: ground, a roof, or a wall of rock.</summary>
    public Vector3? See(Vector2 at)
    {
        var from = Position; var d = Ray(Basis, at); float open = 2, end = Math.Min(Far, away * 4 + At.Reach * 2); bool In(float t) { var q = from + d * t; return Top(Flat(q)) > q.Y || t > 5 && At.Solid?.Invoke(q) == true; }
        for (float t = 2; t < end; t += Math.Max(.7f, t * .005f)) { if (!In(t)) { open = t; continue; } for (int i = 0; i < 12; i++) { float mid = (open + t) / 2; if (In(mid)) t = mid; else open = mid; } var p = from + d * t; return p.Y < At.Gap ? null : p; } return null;
    }
    /// <summary>Takes hold of what is seen at a point, until Let. The sky goes along like something that is a little farther away than the city.</summary>
    public void Take(Vector2 at)
    {
        var p = See(at); var d = Ray(Basis, at); float most = away * 2.5f + 60; held = p is { } q && q.DistanceTo(Position) < most * 2 ? q : Position + d * Math.Min(most, away * 1.3f); float far = Math.Min(most, -(held.Value - Position).Dot(Basis.Z)); deep = gripped ? Mathf.Lerp(deep, far, .2f) : far; hand = last = at; gripped = firm = true; Stuck = false;
    }
    /// <summary>The wheel leads to what is seen at a point. A house is a goal from far away, and from near by it is the street in front of it.</summary>
    public void Aim(Vector2 at)
    {
        if (gripped) return; held = See(at); if (held is not { } q) { var d = Ray(Basis, at); float drop = Position.Y - ground - Rise(away); if (d.Y > -.05f || drop < 1 || drop / -d.Y > away * 2.5f) return; held = q = Position + d * (drop / -d.Y); } hand = at; foot = Void(Flat(q)) ? q : q with { Y = Floor(Flat(q)) }; var back = Flat(Position - q).Normalized(); bool Built(Vector2 p) => Top(p) > Floor(p) + 2.5f || At.Solid?.Invoke(new(p.X, Floor(p) + 3, p.Y)) == true;
        if (Built(Flat(q))) for (float d = 2; d < 150; d += 2) if (Flat(q) + back * d is var p && !Built(p)) { p += back * 4; foot = new(p.X, Floor(p), p.Y); break; }
    }
    public void Let() { held = null; gripped = false; }
    /// <summary>The hand has moved to another point of the picture.</summary>
    public void Pull(Vector2 to) => hand = to;
    /// <summary>How far the view has to go over the ground until the held point lies under the hand again, and how well that can be told. Looking along the ground, a pixel is a mile.</summary>
    (Vector2 By, float Firm, float Steep) Back()
    {
        var (p, to) = Pose(); var ray = Ray(Basis.LookingAt(to - p, Vector3.Up), hand); float drop = p.Y - held!.Value.Y, steep = -ray.Y; if (drop < .2f || steep < .05f) return (default, 0, steep); return (Flat(held.Value) - Flat(p + ray * (drop / steep)), MapGeo.Smooth(.07f, .14f, steep), steep);
    }
    void Drag()
    {
        var by = hand - last; last = hand; var (back, sure, steep) = Back(); var (right, ahead) = Axes; float k = deep * MathF.Tan(MapGeo.Rad(Fov) / 2), old = steep;
        var way = (right * -by.X - ahead * by.Y * (steep > .14f ? 1 / steep : Mathf.Lerp(2.5f, 7, MapGeo.Smooth(0, .14f, steep)))) * k; way = way.Lerp(back, sure); var was = on; on = Within(on + way); firm = sure > .999f && on.DistanceSquaredTo(was + way) < 1e-4f; Stuck = by != default && on.DistanceTo(was) < way.Length() * .1f;
        float far = on.DistanceTo(was); Sink(away, far, far * Math.Clamp(steep * .5f, 0, .35f), 0);
    }
    /// <summary>The wheel: on the way in the eye goes straight to the place under the pointer, however high it lies. On the way out the place stays where it is.</summary>
    void Zoom(float was, float soon)
    {
        var q = held!.Value; float k = away / was, way = Math.Abs(away - was); if (k < 1 && !gripped) { float near = MapGeo.Smooth(300, 30, away); q = q.Lerp(foot + new Vector3(0, StreetEye, 0), near); ground = q.Y + (ground + Rise(was) - q.Y) * k - Rise(away); on = Within(Flat(q) + (on - Flat(q)) * k); Sink(away, 0, 0, soon); var (back, sure, _) = Back(); on = Within(on + back * (sure * (1 - near))); return; }
        on = Within(Flat(q) + (on - Flat(q)) * k); if (gripped) return; Sink(was, way, way * 1.5f, soon); { var (back, sure, _) = Back(); on = Within(on + back * sure); }
    }
    /// <summary>For pictures of one person: where they are and where they look. The camera stays in front of them.</summary>
    public Func<(Vector3 At, Vector3 Toward)?>? Watch4Test;
#if DEBUG
    /// <summary>A camera that goes anywhere, for the pictures of the HC (Footage4Test.cs).</summary>
    public (Vector3 From, Vector3 At, float Wide, float Roll)? Eye4Test { get => own4Test; set { own4Test = value; foreach (var n in new[] { "move", "figure" }) CityParts.Look(n).SetShaderParameter("melting", value == null ? 40f : 0f); } } (Vector3 From, Vector3 At, float Wide, float Roll)? own4Test;
    public Vector3? Held4Test => held; public bool Holds4Test => Holds; public float Close4Test => close;
    public ((Vector2 On, float Az, float Down, float Away) Now, (Vector2 On, float Az, float Down, float Away) Want) State4Test => ((on, az, down, away), (On, Az, Down, Away));
#endif
    bool Open(Vector2 p, float y) => Top(p) < y - .5f;
}
