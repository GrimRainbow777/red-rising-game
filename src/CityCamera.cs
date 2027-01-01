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
    public float Top(Vector2 p) => Math.Max(Floor(p), Roof(p));
    float Roof(Vector2 p) { int x = (int)((p.X + half) / (2 * half) * N), y = (int)((p.Y + half) / (2 * half) * N); return x < 0 || y < 0 || x >= N || y >= N ? -1e4f : tops[y * N + x]; }

    // ------------------------------------------------------------ moving

    static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
    public void Jump(float az, float down, float away, Vector2 on) { (Az, Down, Away, On) = (az, down, away, on); Snap(); }
    public void Snap() { (az, down, away, on) = (Az, Down, Away, On); ground = Floor(on); Let(); Clear(0); Place(); }
    /// <summary>The player takes over while the camera is on a way of its own. Only a part of that way is left, so that it comes to rest softly.</summary>
    public void Halt(float left) { Az = az + (Az - az) * left; Down = down + (Down - down) * left; On = on + (On - on) * left; Away = away * MathF.Pow(Away / away, left); }
    public void Move(Vector2 by) { Let(); On = Within(On + by); }
    /// <summary>As far as the view may go towards a point: to the end of the city, in a cave along its walls, and in a street along its houses.</summary>
    Vector2 Within(Vector2 p)
    {
        var mid = At == Plan.Stops[0] ? Plan.Centre : At.On; p = mid + (p - mid).LimitLength(At.Reach); if (p == on || !Walled(p)) return p;
        if (Rock(on)) { var home = At.On - on; for (float r = .5f; r < Math.Min(home.Length(), 40); r += .5f) if (!Rock(on + home.Normalized() * r)) return on + home.Normalized() * r; return p; } if (Walled(on)) return p;
        // Up to the wall, and then along it.
        var way = p - on; float open = 0, shut = 1, far = way.Length(); for (int i = 0; i < 6; i++) { float t = (open + shut) / 2; if (Walled(on + way * t)) shut = t; else open = t; } if (open * far > .4f) return on + way * (open - .3f / far);
        for (int i = 1; i <= 5; i++) foreach (int side in new[] { 1, -1 }) { float turn = i * side * MathF.PI / 12; var along = way.Rotated(turn) * MathF.Cos(turn); if (!Walled(on + along * (1 + .3f / far))) return on + along; }
        return on;
    }
    bool Rock(Vector2 p) => At.Solid != null && At.Lift >= 0 && At.Solid(new(p.X, Floor(p) + Rise(away), p.Y)); bool Walled(Vector2 p) => away < 70 && Built(p) || Rock(p);
    /// <summary>A house stands there, and not a street or a square.</summary>
    bool Built(Vector2 p) => Roof(p) is > -1e4f and var top && top > Floor(p) + 2.5f;
    /// <summary>Whoever comes down on a house lands beside it.</summary>
    void Aside() { if (away > 70 || gripped || !Walled(on)) return; for (float r = 3; r < 90; r += 3) for (int i = 0; i < 12; i++) if (on + Vector2.FromAngle(i * MathF.Tau / 12 + MapGeo.Rad(az)) * r is var p && !Walled(p)) { On = p; return; } }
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
        az = MapGeo.Damp(az, Az, speed, dt); down = MapGeo.Damp(down, Down, speed, dt); away = To(away, Away);
        // On the way in the eye itself comes nearer from where a wall holds it, and does not go back for a moment as soon as the wall is behind it.
        bool into = away < was * .9999f && close < 1; if (into) close = Math.Min(1, To(was * close, Math.Min(was * close, Away)) / away); float To(float now, float to) => MathF.Exp(MapGeo.Damp(MathF.Log(now), MathF.Log(to), speed, dt));
        if (held == null) { Aside(); var old = on; on = new(MapGeo.Damp(on.X, On.X, speed, dt), MapGeo.Damp(on.Y, On.Y, speed, dt)); float way = on.DistanceTo(old), zoom = Math.Abs(away - was); Sink(was, way + zoom, way * Mathf.Lerp(.35f, 2, MapGeo.Smooth(400, 60, away)) + zoom * 1.5f, soon); Clear(dt, into); }
        else
        {
            if (away != was) Zoom(was, soon); var old = on; var before = Back().By; if (gripped) Drag(); Clear(dt, into);
            if (Holds)
            {
                var here = on; for (int i = 0; i < 3; i++) on = Within(on + Back().By); var (left, sure, _) = Back();
                if (sure == 0 || left.Length() > away * .001f || on.DistanceTo(here) > away * .06f) { on = left.Length() > before.Length() * .7f ? old : here.MoveToward(on, away * .06f); firm = false; }   // with its back to a wall it stays where it is
            }
            On = on;
        }
        Place(); if (gripped && !Holds) Take(hand); else if (!gripped && Math.Abs(away / Away - 1) < 1e-3f) Let();
    }
    /// <summary>The floor below the view counts only as far as the camera moves, or the picture would go on by itself after every step over a cliff. Near the ground it counts at once.</summary>
    void Sink(float was, float way, float most, float soon)
    {
        // Over decks and between them the height that it already has will do.
        bool decks = At.Gap > float.MinValue && At.Lift >= 0; if (decks) ground += Rise(was) - Rise(away); if (Void(on)) return; float want = Floor(on) - ground, now = 1 - MathF.Exp(-soon); if (decks) want = Math.Clamp(0, want - Math.Max(Raised(away), 0), want); ground += Math.Clamp(want * (1 - MathF.Exp(-way / (.35f * away))), -most, most) * (1 - now) + want * now;
    }
    /// <summary>Near the ground the point it looks at rises to the height of a face, and nobody can look down steeply any more.</summary>
    static float Street(float away) => MapGeo.Smooth(130, 9, away); float Raised(float away) => At.Lift * MapGeo.Smooth(60, At.Away * .9f, away); float Rise(float away) => Mathf.Lerp(4, StreetEye, Street(away)) + Raised(away); float Tilt => Mathf.Lerp(down, Math.Clamp(down, -8, 16), Street(away));
    Vector3 Eye(float d) { var a = CityPlan.Compass(az); var (s, c) = MathF.SinCos(MapGeo.Rad(Tilt)); return new(on.X - a.X * d * c, ground + Rise(away) + s * d, on.Y - a.Y * d * c); }
    bool Roofed => Plan.Kind.Roofed && At.Room == 0;
    /// <summary>Looks for whatever stands in the way: how much of the distance is free, and how much higher the eye has to be. It climbs over a house, and stays in front of a tower or of a wall in a street.</summary>
    (float Free, float Up) Way()
    {
        float free = away, up = 0, open = 1 - Street(away), climb = away * .4f * open * open, sight = MapGeo.Smooth(230, 130, away), eye = Eye(away).Y; bool House(float d) { var q = Eye(d); var at = Flat(q); return Built(at) && Roof(at) >= q.Y - .5f; }
        // Close to the street nothing may stand between the eye and what it looks at. From high up it only has to be outside itself.
        if (sight > 0) for (float d = 2, was = 0; d <= away; was = d, d += Math.Max(2, d * .02f)) if (House(d)) { float over = Roof(Flat(Eye(d))) + 2 - eye; if (over < climb) up = Math.Max(up, over * sight); else if (away < 160) { free = Math.Max(Edge(House, was, d) - 1.5f, 1.1f); break; } }
        if (free == away) { float best = float.MaxValue; for (float d = away; d > away * .3f; d *= .97f) { var q = Eye(d); float over = Built(Flat(q)) ? Roof(Flat(q)) + 3 - q.Y : 0; if (over < best) { best = over; free = d; } if (over < climb) break; } up = Math.Max(up, Math.Min(best, away)); }
        if (away < 160) { bool Earth(float d) { var q = Eye(d); return Floor(Flat(q)) >= q.Y - .5f; } for (float d = 2, was = 0; d <= free; was = d, d += Math.Max(2, d * .02f)) if (Earth(d)) { free = Math.Min(free, Mathf.Lerp(away, Math.Max(Edge(Earth, was, d) - 1.5f, 1.1f), MapGeo.Smooth(160, 110, away))); break; } }
        if (At.Solid != null) { bool Stone(float d) => At.Solid(Eye(d)); if (free > 12 && !Stone(0) && Stone(free)) { do free *= .96f; while (free > 12 && Stone(free)); free = Edge(Stone, free, free / .96f); } }
        if (away > 160 && At.Gap == float.MinValue) { var (from, to) = (Eye(free), Eye(0)); float over = 0; for (float t = .5f; t < 1; t += .04f) { var q = to.Lerp(from, t); over = Math.Max(over, (Floor(Flat(q)) - q.Y) / t); } up = Math.Max(up, Math.Min(over, away * .8f) * MapGeo.Smooth(160, 260, away)); }   // a mountain between the eye and the city
        return (free, up); static float Edge(Func<float, bool> shut, float open, float closed) { for (int i = 0; i < 6; i++) { float mid = (open + closed) / 2; if (shut(mid)) closed = mid; else open = mid; } return open; }
    }
    /// <summary>The eye comes nearer and rises quickly, and goes back softly.</summary>
    void Clear(float dt, bool into = false)
    {
        var (free, up) = Way(); if (dt == 0) close = free / away; else if (!into || free < close * away) close = MapGeo.Damp(close, free / away, free < close * away ? 10 : 4, dt); var p = Eye(away * close); float least = Floor(Flat(p)) + Mathf.Lerp(StreetEye - .15f, 6, MapGeo.Smooth(110, 260, away));
        up = Math.Max(up, least - p.Y); if (Roofed) up = Math.Min(up, Plan.Roof(Flat(p)) - 12 - p.Y); lift = dt == 0 ? up : MapGeo.Damp(lift, up, up - lift > 6 ? 10 : 5, dt);
    }
    /// <summary>Some notches of the wheel, as a part of the distance. Near the ground each of them is longer, or the way between a street and the whole city would be endless. Where a wall holds the eye they count from there. On the way out they lead up from the street and over the roofs, higher if there is no other way, so that none of them is without effect.</summary>
    public void Notches(float notches)
    {
        float k = MathF.Exp(-notches * (1 + 1.2f * MapGeo.Smooth(260, 30, Away) * MapGeo.Smooth(100, 600, Widest))), to = Away * k, here = away * close; if (close < .9f && notches > 0) to = Math.Min(Away, here) * k; else if (notches < 0) { Down = Math.Max(Down, Math.Min(At.Down, 24) * MapGeo.Smooth(12, 120, to)); if (close < .9f) (to, Down) = Out(to, here * 1.12f); } Away = Math.Clamp(to, Nearest, Widest);
    }
    (float Away, float Down) Out(float to, float more)
    {
        var (a, d) = (away, down); try { for (int n = 0; n < 24; n++) for (int j = 0; j <= Math.Min(n, 7); j++) { away = to * MathF.Pow(1.15f, n - j); down = Math.Min(Math.Max(Down, j > 0 ? 0 : -6) + j * 10, 75); if (away < Widest && Way().Free > more) return (away, down); } return (to, Down); } finally { (away, down) = (a, d); }
    }
    /// <summary>Where the eye is now, and what it looks at.</summary>
    (Vector3 From, Vector3 To) Pose()
    {
        var p = Eye(away * close); p.Y += lift; if (Roofed) p.Y = Math.Min(p.Y, Plan.Roof(Flat(p)) - 6); var to = new Vector3(on.X, ground + Rise(away), on.Y);
        // Rock is around the camera in a cave, and on Phobos the camera is around the rock.
        if (At.Solid is { } rock && rock(p)) { var shut = p; for (int i = 0; i < 60 && rock(p); i++) (shut, p) = (p, At.Lift < 0 ? p + new Vector3(0, 1 + i * .3f, 0) : i < 59 ? p.Lerp(to, .05f) : to); for (int i = 0; i < 9; i++) if ((shut + p) / 2 is var mid && rock(mid)) shut = mid; else p = mid; }
        p.Y = Math.Max(p.Y, Floor(Flat(p)) + 1.2f); if (.09f * Math.Abs(to.Y - p.Y) - Flat(to - p).Length() is > 0 and var more) { var a = CityPlan.Compass(az) * more; to += new Vector3(a.X, 0, a.Y); }   // never straight down
        if (p.DistanceSquaredTo(to) < 1) { var a = CityPlan.Compass(az); to = p + new Vector3(a.X, -MathF.Sin(MapGeo.Rad(Tilt)), a.Y); } return (p, to);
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
    Vector3? held; Vector3 foot; Vector2 hand, last; bool gripped, firm; float deep, reach;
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
        if (gripped) return; held = See(at); if (held is not { } q) { var d = Ray(Basis, at); float drop = Position.Y - ground - Rise(away); if (d.Y > -.05f || drop < 1 || drop / -d.Y > away * 2.5f) return; held = q = Position + d * (drop / -d.Y); } hand = at; foot = Void(Flat(q)) ? q : q with { Y = Floor(Flat(q)) }; var back = Flat(Position - q).Normalized(); bool Wall(Vector2 p) => Built(p) || Rock(p);
        if (Wall(Flat(q))) for (float d = 2; d < 150; d += 2) if (Flat(q) + back * d is var p && !Wall(p) && !Void(p)) { p += back * 4; foot = new(p.X, Floor(p), p.Y); break; }
    }
    public void Let() { held = null; gripped = false; }
    /// <summary>The hand has moved to another point of the picture.</summary>
    /// <param name="most">The farthest that the ground may go for it, in meters. What was thrown does not race through a street.</param>
    public void Pull(Vector2 to, float most = 1e6f) { hand = to; reach = most; }
    /// <summary>How far the view has to go over the ground until the held point lies under the hand again, and how well that can be told. Looking along the ground, a pixel is a mile.</summary>
    (Vector2 By, float Firm, float Steep) Back()
    {
        var (p, to) = Pose(); var ray = Ray(Basis.LookingAt(to - p, Vector3.Up), hand); float drop = p.Y - held!.Value.Y, steep = -ray.Y; if (drop < .2f || steep < .05f) return (default, 0, steep); return (Flat(held.Value) - Flat(p + ray * (drop / steep)), Math.Max(MapGeo.Smooth(.07f, .14f, steep), MapGeo.Smooth(8, 4, drop / steep / steep / away)), steep);
    }
    void Drag()
    {
        var by = hand - last; last = hand; var (back, sure, steep) = Back(); var (right, ahead) = Axes; float k = deep * MathF.Tan(MapGeo.Rad(Fov) / 2);
        var way = (right * -by.X - ahead * by.Y * (steep > .14f ? 1 / steep : Mathf.Lerp(2.5f, 7, MapGeo.Smooth(0, .14f, steep)))) * k; way = way.Lerp(back.LimitLength(way.Length() * 2 + away * .06f), sure).LimitLength(reach); var was = on; on = Within(on + way); firm = sure > .999f && on.DistanceSquaredTo(was + way) < 1e-4f; Stuck = by != default && on.DistanceTo(was) < way.Length() * .1f;
        float far = on.DistanceTo(was); Sink(away, far, far * Math.Clamp(steep * .5f, 0, .35f), 0);
    }
    /// <summary>The wheel: on the way in the eye goes straight to the place under the pointer, however high it lies. On the way out the place stays where it is.</summary>
    void Zoom(float was, float soon)
    {
        float k = away / was, way = Math.Abs(away - was), near = MapGeo.Smooth(300, 30, away); var q = held!.Value; if (gripped) { on = Within(Flat(q) + (on - Flat(q)) * k); return; } if (k < 1) q = q.Lerp(foot + new Vector3(0, StreetEye, 0), near);
        float far = q.DistanceTo(Position); q = Position.Lerp(q, (k < 1 ? Math.Min(far, was * 4) : Math.Clamp(far, was, was * 2.5f)) / Math.Max(far, .1f));   // what is far away in a street pulls no harder than its other end, and a wall right before the eye does not stop the way out
        if (k < 1) ground = q.Y + (ground + Rise(was) - q.Y) * k - Rise(away); on = Within(Flat(q) + (on - Flat(q)) * k); if (k < 1) Sink(away, 0, 0, soon); else Sink(was, way, way * 1.5f, soon); var (back, sure, _) = Back(); on = Within(on + back * (sure * (1 - near)));
    }
    /// <summary>For pictures of one person: where they are and where they look. The camera stays in front of them.</summary>
    public Func<(Vector3 At, Vector3 Toward)?>? Watch4Test;
#if DEBUG
    /// <summary>A camera that goes anywhere, for the pictures of the HC (Footage4Test.cs).</summary>
    public (Vector3 From, Vector3 At, float Wide, float Roll)? Eye4Test { get => own4Test; set { own4Test = value; foreach (var n in new[] { "move", "figure" }) CityParts.Look(n).SetShaderParameter("melting", value == null ? 40f : 0f); } } (Vector3 From, Vector3 At, float Wide, float Roll)? own4Test;
    public Vector3? Held4Test => held; public bool Holds4Test => Holds;
    /// <summary>The view cannot go on: it is at the end of the city, or the eye has a wall behind it.</summary>
    public bool Edge4Test => on.DistanceTo(At == Plan.Stops[0] ? Plan.Centre : At.On) > At.Reach - 1 || close < .98f || At.Solid?.Invoke(Position + Basis.Z * 8) == true;
    public string More4Test => $"ground {ground:0} rise {Rise(away):0} lift {lift:0} floor {Floor(on):0} floor below the eye {Floor(Flat(Position)):0}{(held is { } h ? $" held {h:0} {(gripped ? "gripped" : "aimed")} {firm}" : "")}"; public float Close4Test => close;
    public ((Vector2 On, float Az, float Down, float Away) Now, (Vector2 On, float Az, float Down, float Away) Want) State4Test => ((on, az, down, away), (On, Az, Down, Away));
#endif
}
