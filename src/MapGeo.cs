using Godot;

namespace RedRising;

/// <summary>Where a camera point lands on the canvas. The optical axis goes through Centre, so a planet on the axis is always perfectly round, wherever it stands on the screen.</summary>
public struct Lens
{
    /// <summary>Size of the visible canvas, the canvas point of the optical axis, and canvas pixels per unit at distance 1.</summary>
    public Vector2 View, Centre; public float Focal;
    public readonly Vector2 Screen(Vector3 p) => Centre + new Vector2(p.X, -p.Y) * (Focal / Math.Max(-p.Z, 1e-3f));
    public readonly Vector3 Ray(Vector2 at) => new((at.X - Centre.X) / Focal, (Centre.Y - at.Y) / Focal, -1);
    /// <summary>The camera point at this depth that shows up at a canvas point.</summary>
    public readonly Vector3 At(Vector2 at, float depth) => Ray(at) * depth;
    public readonly void Apply(Camera3D cam, float near = .02f, float far = 400)
    {
        cam.SetFrustum(near * View.Y / Focal, new Vector2(View.X / 2 - Centre.X, Centre.Y - View.Y / 2) * (near / Focal), near, far);
    }
    public static Lens Mix(Lens a, Lens b, float t) => new() { View = b.View, Centre = a.Centre.Lerp(b.Centre, t), Focal = MapGeo.LogMix(a.Focal, b.Focal, t) };
}

/// <summary>
/// The projection of a planet, the same one as in planet.gdshaderinc. Bend 1 is a sphere of radius 1, bend near 0 a flat map.
/// The origin is the point of the surface that faces the player. Angles are radians.
/// </summary>
public struct Projection
{
    /// <summary>FlatEdge: the flat map leaves out the stretched land beyond this latitude, in degrees.</summary>
    public const float Flattest = .002f, FlatEdge = 80;
    public double Bend, Lon, Lat;
    /// <summary>Extra height of the flat map, 1 for none. The globe never has any.</summary>
    public double Tall;
    public readonly double Stretch => 1 + (Math.Max(Tall, 1) - 1) * (1 - Bend);

    public static Vector3 Unit(double lat, double lon) => new((float)(Math.Cos(lat) * Math.Sin(lon)), (float)Math.Sin(lat), (float)(Math.Cos(lat) * Math.Cos(lon)));
    public static double Wrap(double a) => a - Math.Tau * Math.Floor(a / Math.Tau + .5);

    public readonly void Place(double lat, double lon, double lift, out Vector3 pos, out Vector3 up)
    {
        double a = Bend * Wrap(lon - Lon), b = Bend * lat, t = Bend * Lat;
        double nx = Math.Cos(b) * Math.Sin(a), ny = Math.Sin(b), nz = Math.Cos(b) * Math.Cos(a), ct = Math.Cos(t), st = Math.Sin(t);
        double ux = nx, uy = ny * ct - nz * st, uz = ny * st + nz * ct;
        up = new Vector3((float)ux, (float)uy, (float)uz);
        pos = new Vector3((float)(ux / Bend + ux * lift), (float)((uy / Bend + uy * lift) * Stretch), (float)((uz - 1) / Bend + uz * lift));
    }
    /// <summary>Where a ray first meets the surface. Eye is the camera seen from the origin.</summary>
    public readonly bool Hit(Vector3 eye, Vector3 ray, out double lat, out double lon)
    {
        lat = lon = 0;
        ray.Y /= (float)Stretch; eye.Y /= (float)Stretch; double r = 1 / Bend, ox = eye.X, oy = eye.Y, oz = eye.Z + r, len = ray.Length(), dx = ray.X / len, dy = ray.Y / len, dz = ray.Z / len;
        // The eye lies close to the surface compared with a very large radius, so the distance is written out to keep its digits.
        double c = eye.X * (double)eye.X + eye.Y * (double)eye.Y + eye.Z * (eye.Z + 2 * r), h = ox * dx + oy * dy + oz * dz, d = h * h - c;
        if (d < 0 || h > 0) return false;
        double t = c / (-h + Math.Sqrt(d));
        double ux = (ox + dx * t) * Bend, uy = (oy + dy * t) * Bend, uz = (oz + dz * t) * Bend, ct = Math.Cos(Bend * Lat), st = Math.Sin(Bend * Lat);
        double ny = uy * ct + uz * st, nz = -uy * st + uz * ct;
        lat = Math.Asin(Math.Clamp(ny, -1, 1)) / Bend; double off = Math.Atan2(ux, nz) / Bend;
        if (Math.Abs(off) > Math.PI + 1e-6 || Math.Abs(lat) > Math.PI / 2 + 1e-6) return false;
        lon = Wrap(Lon + off);
        return true;
    }
}

/// <summary>Small bits of arithmetic shared by the map files.</summary>
public static class MapGeo
{
    /// <summary>Distance from the camera to the centre of the globe, in radii.</summary>
    public const float Away = 5;
    public static readonly Vector3 Sun = new Vector3(-.45f, .47f, .76f).Normalized();
    public static readonly float LimbScale = 1 / MathF.Sqrt(Away * Away - 1);

    /// <summary>Runs softly from 0 at a to 1 at b. A may be the larger one.</summary>
    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public static float Ease(float x) { x = Math.Clamp(x, 0, 1); return x * x * x * (x * (x * 6 - 15) + 10); }
    public static float LogMix(float a, float b, float t) => a * MathF.Pow(b / a, t);
    /// <summary>Moves a value towards a target at a speed that does not depend on the frame rate.</summary>
    public static float Damp(float from, float to, float rate, float dt) => Math.Abs(to - from) < 1e-4f ? to : to + (from - to) * MathF.Exp(-rate * dt);
    public static double Damp(double from, double to, float rate, float dt) => Math.Abs(to - from) < 1e-5 ? to : to + (from - to) * Math.Exp(-rate * dt);
    public static float Rad(float deg) => deg * (MathF.PI / 180);
    public static Color Alpha(this Color c, float a) => new(c.R, c.G, c.B, c.A * a);

    /// <summary>A point on the way from a to b. On the globe that is the shortest way, on the flat map a gentle line.</summary>
    public static void Along(double lat1, double lon1, double lat2, double lon2, double t, double bend, out double lat, out double lon)
    {
        var u = Projection.Unit(lat1, lon1); var v = Projection.Unit(lat2, lon2);
        float w = MathF.Acos(Math.Clamp(u.Dot(v), -1, 1)); var p = w < .001f ? u : (u * MathF.Sin((1 - (float)t) * w) + v * MathF.Sin((float)t * w)) / MathF.Sin(w);
        double glat = Math.Asin(Math.Clamp(p.Y, -1, 1)), glon = Math.Atan2(p.X, p.Z), d = Projection.Wrap(lon2 - lon1);
        double flat = lat1 + (lat2 - lat1) * t, flon = lon1 + d * t;
        lat = flat + (glat - flat) * bend; lon = Projection.Wrap(flon + Projection.Wrap(glon - flon) * bend);
    }
}
