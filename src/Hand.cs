using Godot;

namespace RedRising;

/// <summary>
/// The globe under the hand. What was taken stays exactly under the pointer. Beyond the edge the ball goes on softly, so that a hand can leave the disc and come back without a jerk.
/// All points are measured from the middle of the disc, in radii of the disc, with y downwards as on the screen.
/// </summary>
public struct Hand
{
    const double Edge = .88, Wide = .35, Behind = 2.6; static readonly double Rim = Tilted(Edge), Fast = (Tilted(Edge + 1e-5) - Tilted(Edge - 1e-5)) / 2e-5;
    static double Tilted(double r) { double a = Math.Atan(r * MapGeo.LimbScale); return Math.Asin(Math.Min(1, MapGeo.Away * Math.Sin(a))) - a; }
    /// <summary>The angle between the middle of the globe and a point that is so many radii away from it. Up to near the edge that is the true view, and from there on it only grows as fast as the hand moves.</summary>
    static double Bow(double r) { double x = r - Edge; return x <= 0 ? Tilted(r) : Math.Min(Behind, Rim + x + (Fast - 1) * Wide * (1 - Math.Exp(-x / Wide))); }
    readonly (double X, double Y, double Z) On(Vector2 q) { double r = Math.Max(q.Length(), 1e-7), t = strict ? Tilted(r) : Bow(r), s = Math.Sin(t) / r; return (q.X * s, -q.Y * s, Math.Cos(t)); }
    static double Smooth(double a, double b, double x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    Vector2 was; double la, lo; bool strict;   // the pointer, the ground below it, and whether that is the true ground also at the very edge
    /// <param name="strict">For the wheel, which brings the ground away from the edge of the disc. There is no hand that could leave it, so nothing has to be soft.</param>
    public void Take(Vector2 q, double lon, double lat, bool strict = false) { this.strict = strict; was = q; var v = On(q); double c = Math.Cos(lat), s = Math.Sin(lat); la = Math.Asin(Math.Clamp(v.Y * c + v.Z * s, -1, 1)); lo = lon + Math.Atan2(v.X, -v.Y * s + v.Z * c); }
    /// <summary>Turns the globe so that the ground comes back under the pointer. Near a pole and at the limit it slips instead of racing. True as long as it holds exactly.</summary>
    /// <param name="most">How far north or south the globe may be turned.</param>
    public bool Pull(Vector2 q, ref double lon, ref double lat, double most)
    {
        var v = On(q); var u = On(was); double step = Math.Acos(Math.Clamp(v.X * u.X + v.Y * u.Y + v.Z * u.Z, -1, 1)) + 1e-9, cos = Math.Max(Math.Cos(la), 1e-4), side = v.X / cos;
        double a = Math.Asin(Math.Clamp(side, -1, 1)), here = Projection.Wrap(lo - lon); if (Math.Abs(Projection.Wrap(Math.PI - a - here)) < Math.Abs(Projection.Wrap(a - here))) a = Math.PI - a;
        double dlon = Projection.Wrap(lo - a - lon), dlat = Projection.Wrap(Math.Atan2(Math.Sin(la), cos * Math.Cos(a)) - Math.Atan2(v.Y, v.Z) - lat);
        // Where the ground cannot follow, near a pole, the globe turns like a plain ball instead.
        double free = Math.Max(Smooth(MapGeo.Rad(58), MapGeo.Rad(70), Math.Abs(la)), strict ? Smooth(.96, 1, Math.Abs(side)) : Smooth(.80, .98, Math.Abs(side))), k = (Per(q) + Per(was)) / 2;
        dlon += (-(q.X - was.X) * k / Math.Max(Math.Cos(lat), .45) - dlon) * free; dlat += ((q.Y - was.Y) * k - dlat) * free;
        double l1 = Math.Clamp(dlon, -2.4 * step, 2.4 * step), l2 = Math.Clamp(dlat, -1.4 * step, 1.4 * step); bool holds = free == 0 && l1 == dlon && l2 == dlat; if (l2 * lat > 0 && 1 - Smooth(most - .23, most, Math.Abs(lat)) is < 1 and var wall) { l2 *= wall; holds = false; }
        lon += l1; double to = Math.Clamp(lat + l2, -most, most); lat = to; was = q; if (!holds) Take(q, lon, lat, strict); return holds;
        static double Per(Vector2 p) { double r = Math.Max(p.Length(), 1e-6f); return Bow(r) / r; }
    }
}

/// <summary>How fast the hand moved in the last moments, and what is left of it after it lets go. One rule for everything that can be thrown: a globe, the flat map, a shifted picture, the Solar System and the ground of a city.</summary>
public struct Throw
{
    const int Room = 32; const double Span = .0801, Rest = .05; (double T, double X, double Y)[]? past; int n; double still;
    /// <summary>The hand takes hold.</summary>
    public void Clear(double t, double x, double y) { past ??= new (double, double, double)[Room]; n = 0; still = t; Note(t, x, y, true); }
    /// <summary>Called once a frame while the hand holds on, also when it rests.</summary>
    public void Note(double t, double x, double y, bool moved) { past![n++ % Room] = (t, x, y); if (moved) still = t; }
    /// <summary>The mean speed over the last 80 ms. None when the hand has rested before it let go, or was slower than a throw.</summary>
    /// <param name="per">Pixels for one unit of what is thrown.</param>
    public readonly (double X, double Y) Speed(double t, double per, double least = 160, double most = 2400)
    {
        if (past == null || n < 2 || t - still > Rest) return default; var end = past[(n - 1) % Room]; var from = end; for (int i = 2; i <= Math.Min(n, Room); i++) { var p = past[(n - i) % Room]; if (end.T - p.T > Span) break; from = p; }
        double dt = end.T - from.T; if (dt < .004) return default; double x = (end.X - from.X) / dt, y = (end.Y - from.Y) / dt, px = Math.Sqrt(x * x + y * y) * per; if (px < least) return default; double k = Math.Min(1, most / px); return (x * k, y * k);
    }
    /// <summary>One frame of rolling on. A part of the speed goes in every moment and a little more on top, so that it really comes to an end instead of creeping. The way does not depend on how many frames the screen shows.</summary>
    public static void Roll(ref double x, ref double y, ref double vx, ref double vy, double dt, double per, double rate = 5, double drag = 300)
    {
        double v = Math.Sqrt(vx * vx + vy * vy); if (v == 0) return; double c = drag / per, e = Math.Exp(-rate * dt), to = (v + c / rate) * e - c / rate;
        if (to <= 0) { double end = Math.Log(1 + rate * v / c) / rate, way = v / rate - c * end / rate; x += vx / v * way; y += vy / v * way; vx = vy = 0; return; }
        double go = (v + c / rate) * (1 - e) / rate - c / rate * dt; x += vx / v * go; y += vy / v * go; vx *= to / v; vy *= to / v;
    }
}

/// <summary>
/// The end of the zoom. The wheel rests against it for two notches before it leads on to the next place, so that nobody falls out of a world by accident.
/// It takes the same number of notches however fast or slowly the wheel is turned, and forgets them when the wheel rests for a while.
/// </summary>
public struct Border
{
    public const float Notches = 2; const float Memory = 1.4f; float over, rest; int side; bool shut;
    /// <summary>How far the wheel has gone beyond the end, from 0 to 1, for the picture that gives way a little. It is positive on both ends, and it comes back softly while the wheel rests.</summary>
    public readonly float Give { get { float t = rest / Memory; return Math.Min(1, over / Notches) * (1 - t * t * (3 - 2 * t)); } }
    /// <summary>The same with the end it belongs to: below 0 at the far one.</summary>
    public readonly float Lean => Give * side;
    /// <summary>How many notches the wheel has been turned against the end a moment ago.</summary>
    public readonly float Over => over;
    /// <summary>One more turn of the wheel against the end. True when the way beyond is open.</summary>
    /// <param name="way">1 for nearer and -1 for farther.</param>
    /// <param name="shut">There is no way on from here, or not yet. The picture gives way all the same, but these notches do not count for the next place.</param>
    public bool Push(int way, float by, float notches = Notches, bool shut = false) { if (way != side || shut != this.shut) (over, side, this.shut) = (0, way, shut); over += by; rest = 0; if (shut || over < notches - .01f) return false; Clear(); return true; }
    public void Step(float dt) { if (over > 0 && (rest += dt) > Memory) Clear(); }
    public void Clear() { over = rest = 0; side = 0; }
}
