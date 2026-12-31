using Godot;

namespace RedRising;

/// <summary>A number that follows its goal like a well damped spring. Position and speed never jump, and the result does not depend on the frame rate.</summary>
public struct Spring
{
    public double X, V, To;
    public void Set(double x) { X = To = x; V = 0; }
    /// <summary>Moves on towards To. Settled within about 5 / rate seconds.</summary>
    public void Step(double rate, double dt, double near = 1e-6)
    {
        double d = X - To, b = V + rate * d, e = Math.Exp(-rate * dt); X = To + (d + b * dt) * e; V = (V - rate * b * dt) * e;
        if (Math.Abs(X - To) < near && Math.Abs(V) < near * 10) { X = To; V = 0; }
    }
    /// <summary>Rolls on by itself while its speed goes over to the wanted one. To stays where the number is.</summary>
    public void Coast(double want, double rate, double dt)
    {
        double e = Math.Exp(-rate * dt); X += want * dt + (V - want) * (1 - e) / rate; V = want + (V - want) * e; To = X;
        if (want == 0 && Math.Abs(V) < 1e-3) V = 0;
    }
    /// <summary>Pulls the number softly back between two limits.</summary>
    public void Keep(double lo, double hi, double dt)
    {
        double to = Math.Clamp(X, lo, Math.Max(lo, hi)); if (to == X) return; double e = Math.Exp(-12 * dt); X = to + (X - to) * e; To = Math.Clamp(To, lo, Math.Max(lo, hi)); if (V * (X - to) > 0) V *= e;
    }
}

/// <summary>
/// One picture of the camera in the space of the Solar System: the point it looks at, how high it is above the solid thing there, its direction and its lens.
/// Rise and Zoom are logarithms, because that is how the eye measures distance.
/// </summary>
public struct Shot
{
    public Vector3 At; public float Solid, Rise, Zoom; public Quaternion Turn; public Vector2 Centre;
    public readonly float High => MathF.Exp(Rise);
    public readonly Vector3 Camera => At + Turn * new Vector3(0, 0, Solid + High);
    /// <summary>The same picture, measured from another thing in front of the camera.</summary>
    public readonly Shot Onto(in Shot other)
    {
        var axis = Turn * Vector3.Back; float deep = Math.Max(Camera.DistanceTo(other.At), other.Solid * 1.01f); return this with { At = Camera - axis * deep, Solid = other.Solid, Rise = MathF.Log(deep - other.Solid) };
    }
    public readonly Lens Lens(Vector2 view) => new() { View = view, Centre = Centre, Focal = MathF.Exp(Zoom) };
}

/// <summary>
/// A flight from one shot to another, along the smoothest way to zoom and pan (van Wijk and Nuij, 2003): between two far places the camera draws back until it sees both.
/// The goal may move while the camera is on its way. A flight that begins in the middle of another movement takes over its speed and lets it fade.
/// </summary>
public sealed class Flight
{
    /// <summary>How the speed runs: slow at both ends, fast into the clouds, or fast out of them.</summary>
    public enum Pace { Glide, Dive, Climb }
    /// <summary>How long flights take, in seconds: at least that long, more for every step of the way, and only within these limits.</summary>
    public readonly record struct Time(float Start, float Step, float Least, float Most);
    const double Rho = 1.35, Screen = 760;   // how willingly the camera draws back, and the width of the picture in pixels that must hold both ends
    readonly Shot from; readonly Pace pace; readonly bool same, down; readonly Vector3 slide, spin; readonly Vector2 shift; readonly float solid, rise, zoom; readonly float bow; float clock;
    /// <summary>From 0 to 1. Length is in seconds.</summary>
    public float T { get; private set; } public float Length { get; }
    /// <summary>How far along the way the camera is.</summary>
    public float Done => pace switch { Pace.Dive => T * T * (1.5f - .5f * T), Pace.Climb => 1 - (1 - T) * (1 - T) * (1 + .5f * T), _ => MapGeo.Ease(1 - MathF.Pow(1 - T, 1.3f)) };

    /// <param name="before">The shot of the frame before, which was dt seconds earlier. It tells how fast the camera is moving.</param>
    /// <param name="same">Both ends are at the same world. Then all distances are measured from the nearer end, so that the camera goes straight to a moon and does not draw back.</param>
    public Flight(Shot now, Shot before, float dt, Shot to, bool same, Pace pace, Time time)
    {
        this.same = same; down = to.Rise < now.Rise; if (same && down) { now = now.Onto(to); before = before.Onto(to); } else if (same) to = to.Onto(now);
        from = now; this.pace = pace; float k = dt > 0 ? 1 / dt : 0; slide = (now.At - before.At) * k; shift = (now.Centre - before.Centre) * k; solid = (now.Solid - before.Solid) * k; rise = (now.Rise - before.Rise) * k; zoom = (now.Zoom - before.Zoom) * k;
        var q = (now.Turn * before.Turn.Inverse()).Normalized(); if (q.W < 0) q = -q; float half = new Vector3(q.X, q.Y, q.Z).Length(); spin = half < 1e-6f ? default : new Vector3(q.X, q.Y, q.Z) / half * (2 * MathF.Atan2(half, q.W) * k);
        float far = (to.At - now.At).Length(); bow = pace == Pace.Glide && Math.Abs(to.Rise - now.Rise) < 1.6f ? .17f * MapGeo.Smooth(1.5f, 9, far) : 0; Length = Math.Clamp(time.Start + time.Step * (float)Way(now, to).Length, time.Least, time.Most);
    }
    public void Step(float dt) { clock += dt; T = Math.Min(1, T + dt / Length); }

    /// <summary>The way in the plane of distance and width.</summary>
    static (double Far, double W0, double W1, double R0, double Length) Way(in Shot a, in Shot b)
    {
        double w0 = Math.Exp(a.Rise - a.Zoom) * Screen, w1 = Math.Exp(b.Rise - b.Zoom) * Screen, d = (b.At - a.At).Length(); if (d < 1e-4 * Math.Min(w0, w1)) return (0, w0, w1, 0, Math.Abs(Math.Log(w1 / w0)) / Rho);
        const double r2 = Rho * Rho, r4 = r2 * r2; double b0 = (w1 * w1 - w0 * w0 + r4 * d * d) / (2 * w0 * r2 * d), b1 = (w1 * w1 - w0 * w0 - r4 * d * d) / (2 * w1 * r2 * d), r0 = -Math.Asinh(b0), r1 = -Math.Asinh(b1);
        return (d, w0, w1, r0, (r1 - r0) / Rho);
    }
    public Shot Show(Shot to)
    {
        float e = Done; if (T >= 1) return to; if (same && !down) to = to.Onto(from); var w = Way(from, to); double s = w.Length * e, wide, part;
        if (w.Far == 0) { wide = w.W0 * Math.Pow(w.W1 / w.W0, e); part = e; }
        else { double c = Math.Cosh(w.R0); wide = w.W0 * c / Math.Cosh(Rho * s + w.R0); part = Math.Clamp(w.W0 / (Rho * Rho) * (c * Math.Tanh(Rho * s + w.R0) - Math.Sinh(w.R0)) / w.Far, 0, 1); }
        var now = new Shot { At = from.At.Lerp(to.At, (float)part), Solid = Mathf.Lerp(from.Solid, to.Solid, e), Zoom = Mathf.Lerp(from.Zoom, to.Zoom, e), Centre = from.Centre.Lerp(to.Centre, e), Turn = from.Turn.Slerp(to.Turn, e) };
        now.Rise = (float)Math.Log(wide / Screen) + now.Zoom;
        // On a long way the camera sinks a little towards the plane of the planets and looks ahead.
        if (bow > 0) { float lean = MathF.Sin(MathF.PI * e); now.Turn *= new Quaternion(Vector3.Right, bow * lean * lean); }
        // The speed from before the flight fades within its first half.
        float half = Length * .55f, u = clock / half; if (u < 1)
        {
            float h = clock * (1 - u) * (1 - u) * (1 - u); now.At += slide * (h * (float)(wide / w.W0)); now.Solid += solid * h; now.Rise += rise * h; now.Zoom += zoom * h; now.Centre += shift * h;
            float a = spin.Length(); if (a > 1e-5f) now.Turn = new Quaternion(spin / a, a * h) * now.Turn;
        }
        now.Turn = now.Turn.Normalized(); return now;
    }
}
