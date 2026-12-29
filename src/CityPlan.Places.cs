using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Tools that several layouts share: models that lean or hang, beams of steel, hills and shores.</summary>
public sealed partial class CityPlan
{
    /// <summary>Turns the top of a model to a direction, and spins it around itself.</summary>
    static Basis Upward(Vector3 up, float spin = 0) { var x = (Math.Abs(up.Y) < .95f ? up.Cross(Vector3.Up) : up.Cross(Vector3.Right)).Normalized(); return new Basis(x, up, x.Cross(up)) * new Basis(Vector3.Up, spin); }
    /// <summary>Lays the long side of a model, its X, along a direction. Over says where its top looks as far as possible.</summary>
    static Basis Lengthwise(Vector3 way, Vector3? over = null) { var o = over ?? Vector3.Up; if (Math.Abs(way.Dot(o)) > .98f) o = Vector3.Right; var y = (o - way * o.Dot(way)).Normalized(); return new Basis(way, y, way.Cross(y)); }
    void Hang(string piece, Vector3 at, Basis turn, Vector3 scale, Color tint) => (Things.TryGetValue(piece, out var l) ? l : Things[piece] = []).Add(new(at, 0, scale, tint, Rand(), 0, turn));
    void Hang(string piece, Vector3 at, Basis turn, float scale = 1, Color? tint = null) => Hang(piece, at, turn, Vector3.One * scale, tint ?? Colors.White);
    /// <summary>A beam of open steel from one point to another, made of as many pieces as it takes.</summary>
    void Beam(Vector3 a, Vector3 b, float thick, Color tint)
    {
        float len = a.DistanceTo(b); if (len < 1) return; int n = Math.Max(1, (int)MathF.Round(len / (60 * thick))); var turn = Lengthwise((b - a) / len); for (int i = 0; i < n; i++) Hang("lattice", a.Lerp(b, (i + .5f) / n), turn, new Vector3(len / n / 60, thick, thick), tint);
    }
    /// <summary>A ring of such beams. U and V are two directions in its plane, from and to the part of the circle.</summary>
    void Hoop(Vector3 mid, Vector3 u, Vector3 v, float radius, int parts, float thick, Color tint, float from = 0, float to = MathF.Tau)
    {
        Vector3 P(int i) { var (s, c) = MathF.SinCos(from + (to - from) * i / parts); return mid + (u * c + v * s) * radius; } for (int i = 0; i < parts; i++) Beam(P(i), P(i + 1), thick, tint);
    }

    /// <summary>Round holes in the sea, kept dry by dams. No more than eight.</summary>
    public readonly List<(Vector2 At, float Size)> Dry = [];
    /// <summary>Lights by the water with a long reflection in it. No more than twelve.</summary>
    public readonly List<(Vector2 At, float Length, float Strength)> Fires = [];
    /// <summary>Places that the land makes level, because something round or wide stands there: where, how wide, how high.</summary>
    readonly List<(Vector2 At, float Size, float Y)> level = [];
    float Leveled(Vector2 p, float y) { foreach (var (at, size, h) in level) { float d = p.DistanceTo(at); if (d < size * 1.6f) y = Mathf.Lerp(y, h, Smooth(size * 1.6f, size * 1.08f, d)); } return y; }

    /// <summary>What most layouts of this file and its neighbors have in common: places given as parts of the radius, and forms of land.</summary>
    abstract class Place(CityPlan plan) : Layout(plan)
    {
        /// <summary>A place to the right of the axis and along it, in parts of the radius.</summary>
        protected Vector2 L(float right, float ahead) => P.Local(right * R, ahead * R);
        protected Vector3 L(float right, float up, float ahead) { var p = L(right, ahead); return new(p.X, up, p.Y); }
        protected Vector3 On(Vector2 p, float up = 0) => new(p.X, P.Y(p) + up, p.Y);
        /// <summary>The axis of the city as directions in space.</summary>
        protected Vector3 Fore => new(P.Ahead.X, 0, P.Ahead.Y); protected Vector3 Out => new(P.Right.X, 0, P.Right.Y);
        protected (float Side, float Up) Axes(Vector2 p) { var d = p - P.Centre; return (d.Dot(P.Right), d.Dot(P.Ahead)); }
        protected float Hills(Vector2 p, float size, int deep = 5) => P.noise.Hills(p.X / size, p.Y / size, deep); protected float Ridges(Vector2 p, float size, int deep = 5) => P.noise.Ridges(p.X / size, p.Y / size, deep);
        /// <summary>Mountains that begin behind the town and stand on the horizon.</summary>
        protected float Far(Vector2 p, float high, float from = 2.2f, float to = 6) => high * Smooth(R * from, R * to, p.DistanceTo(P.Centre)) * Ridges(p, 4200);
        /// <summary>Open country: small hills that grow outside the town.</summary>
        protected float Plain(Vector2 p, float hills = 120) => 4 + 5 * (P.noise.At(p.X / 340, p.Y / 340) - .5f) + (Hills(p, 900) - .5f) * hills * Smooth(R * 1.02f, R * 1.9f, p.DistanceTo(P.Centre));
        protected static float Terrace(float y, float step, float sharp = .14f) => Step(y / step, sharp) * step;
        /// <summary>The first view: what it looks at, how many degrees from the axis of the city, degrees down, and distance.</summary>
        protected Stop View(float right, float ahead, float turn, float down, float away) => First with { On = L(right, ahead), Az = Look.ViewAz + turn, Down = down, Away = away, Widest = Math.Max(R * 2.1f, away * 1.5f) };
        /// <summary>A country road through some points, given in parts of the radius.</summary>
        protected void Road(float wide, params (float X, float Y)[] on) => P.Streets.Add(new([.. Enumerable.Range(0, on.Length * 6 - 5).Select(i => L(on[i / 6].X, on[i / 6].Y).Lerp(L(on[Math.Min(i / 6 + 1, on.Length - 1)].X, on[Math.Min(i / 6 + 1, on.Length - 1)].Y), i % 6 / 6f))], wide));
        /// <summary>Several models in a row, each with its front to one side.</summary>
        protected void Row(string piece, Vector2 from, Vector2 to, int count, Vector2 front, float scale, Color tint) { for (int i = 0; i < count; i++) P.Solid(piece, from.Lerp(to, count == 1 ? .5f : i / (count - 1f)), front, scale, tint); }
        /// <summary>A city that goes on to the horizon, without streets, because nobody can walk there.</summary>
        protected void Sprawl(string[] pieces, int count, float from, float to, Func<Vector2, bool> where, float low, float high, Color[] walls)
        {
            float step = MathF.Sqrt(MathF.PI * (to * to - from * from) * R * R / count); int n = (int)(to * R / step); for (int i = -n; i <= n; i++) for (int j = -n; j <= n; j++)
            {
                var p = P.Centre + new Vector2(i + P.Rand(-.22f, .22f), j + P.Rand(-.22f, .22f)) * step; float d = p.DistanceTo(P.Centre) / R; if (d < from || d > to || P.Bare(p) < P.Water + 2 || !where(p)) continue;
                float k = Mathf.Lerp(high, low, (d - from) / (to - from)) * P.Rand(.7f, 1.3f); P.Put(pieces[P.rng.Next(pieces.Length)], p, P.rng.Next(4) * MathF.PI / 2 + MathF.Atan2(P.Ahead.X, P.Ahead.Y), new Vector3(1.15f, k, 1.15f), P.Pick(walls) * P.Rand(.8f, 1.1f), P.Bare(p) - 1);
            }
        }
        /// <summary>A clear dome over a round place, such as a shield over a field.</summary>
        protected static ArrayMesh Dome(IReadOnlyList<(Vector3 At, float Size, float High)> domes)
        {
            const int n = 33, levels = 9; int k = 0; var v = new Vector3[domes.Count * n * levels]; var nor = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var ix = new List<int>();
            foreach (var (at, size, high) in domes) { int first = k; for (int j = 0; j < levels; j++) for (int i = 0; i < n; i++, k++) { float a = i * MathF.Tau / (n - 1), b = j * MathF.PI / 2 / (levels - 1); var o = new Vector3(MathF.Cos(a) * MathF.Cos(b), MathF.Sin(b), MathF.Sin(a) * MathF.Cos(b)); v[k] = at + o * new Vector3(size, high, size); nor[k] = (o / new Vector3(size, high, size)).Normalized(); uv[k] = new(i, j); } for (int j = 0; j + 1 < levels; j++) for (int i = 0; i + 1 < n; i++) { int a = first + j * n + i, b = a + n; ix.AddRange([a, b, a + 1, a + 1, b, b + 1]); } }
            var all = new Godot.Collections.Array(); all.Resize((int)Mesh.ArrayType.Max); all[(int)Mesh.ArrayType.Vertex] = v; all[(int)Mesh.ArrayType.Normal] = nor; all[(int)Mesh.ArrayType.TexUV] = uv; all[(int)Mesh.ArrayType.TexUV2] = new Vector2[v.Length]; all[(int)Mesh.ArrayType.Index] = ix.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, all); return m;
        }
    }
}
