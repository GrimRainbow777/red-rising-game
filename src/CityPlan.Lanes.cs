using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The sorted street. In the cities of the Core every Color has its own ribbon in the pavement: a narrow red strip at the edge, wider ones for those above, some of which move by themselves,
/// and in the middle of the great avenues a wide golden lane that is almost always empty. Gates stand where one district ends and the next begins.
/// </summary>
public sealed partial class CityPlan
{
    /// <summary>The ribbon of one Color on one side of a great avenue, from and to in meters from its middle, for an avenue of 34 meters. The numbers are also in town_lanes.gdshader.</summary>
    public sealed record Ribbon(string Color, float From, float To, bool Moves = false) { public float Mid => (From + To) / 2; }
    public static readonly Ribbon[] Ribbons =
    [
        new("Gold", 0, 3.7f), new("Silver", 4, 6.2f, true), new("White", 6.2f, 7.2f, true), new("Copper", 7.2f, 8.7f, true), new("Blue", 8.7f, 9.5f), new("Yellow", 9.5f, 10.3f), new("Green", 10.3f, 11.1f), new("Violet", 11.1f, 11.9f),
        new("Orange", 11.9f, 12.6f), new("Gray", 12.6f, 13.4f), new("Brown", 13.4f, 14), new("Pink", 14, 14.6f), new("Red", 14.6f, 15.2f),
    ];
    /// <summary>On the pavement of an ordinary street the same order holds on less room: the distance of each Color from the houses, in meters. The bands are also in town_ground.gdshader.</summary>
    public static float Kerb(string color) => color switch { "Gold" or "Silver" or "Copper" or "White" => .42f, "Blue" or "Green" or "Yellow" or "Violet" => 1.04f, "Gray" or "Obsidian" => 1.5f, "Orange" or "Brown" or "Pink" => 1.93f, _ => 2.38f };

    /// <summary>A great avenue with a ribbon for every Color: its middle line, its width, and for every four meters of it how high the district stands, from 0 for the low town to 2 for the high one.</summary>
    public sealed record Avenue(Vector2[] Line, float Width, float Length, float[] Rank)
    {
        public float Scale => Width / 34; public float RankAt(float t) => Rank[Math.Clamp((int)(t / 4), 0, Rank.Length - 1)];
    }
    public readonly List<Avenue> Avenues = [];
    /// <summary>A gate between two districts. Up is the way to the higher one, Rank which it is: 1 for the middle town, 2 for the high town.</summary>
    public sealed record Gate(Vector2 At, Vector2 Up, float Width, int Rank, bool Great);
    public readonly List<Gate> Gates = [];
    /// <summary>Whether the pavements of this city are sorted by Color.</summary>
    public bool Sorted => Kind.Sorted;

    /// <summary>Whether a point lies on a great avenue, whose people keep to its ribbons.</summary>
    public bool OnAvenue(Vector2 p, float margin = 0) { foreach (var a in Avenues) for (int i = 0; i + 1 < a.Line.Length; i++) if (Geometry2D.GetClosestPointToSegment(p, a.Line[i], a.Line[i + 1]).DistanceSquaredTo(p) < (a.Width / 2 + margin) * (a.Width / 2 + margin)) return true; return false; }

    /// <summary>How far along an avenue a point lies, and how far from its middle.</summary>
    public static (float T, float Off) Whereabouts(Avenue a, Vector2 p) { float t = 0, best = 1e9f, at = 0; for (int i = 0; i + 1 < a.Line.Length; i++) { var q = Geometry2D.GetClosestPointToSegment(p, a.Line[i], a.Line[i + 1]); if (q.DistanceTo(p) is var d && d < best) (best, at) = (d, t + a.Line[i].DistanceTo(q)); t += a.Line[i].DistanceTo(a.Line[i + 1]); } return (at, best); }

    /// <summary>Joins the pieces of streets to whole ones. The plan notes them from one crossing to the next.</summary>
    static List<Vector2[]> Whole(IEnumerable<Street> streets)
    {
        var left = streets.Where(s => s.Line.Length > 1).Select(s => s.Line.ToList()).ToList(); var done = new List<Vector2[]>();
        while (left.Count > 0)
        {
            var line = left[0]; left.RemoveAt(0); for (bool grown = true; grown;)
            {
                grown = false; for (int i = 0; i < left.Count && !grown; i++) foreach (bool turned in new[] { false, true })
                {
                    var o = left[i]; if (turned) o = [.. Enumerable.Reverse(o)]; bool Same(Vector2 a, Vector2 b) => a.Normalized().Dot(b.Normalized()) > .9f;
                    if (line[^1].DistanceTo(o[0]) < 4 && Same(line[^1] - line[^2], o[1] - o[0])) { line.AddRange(o.Skip(1)); left.RemoveAt(i); grown = true; break; }
                    if (o[^1].DistanceTo(line[0]) < 4 && Same(line[1] - line[0], o[^1] - o[^2])) { line.InsertRange(0, o.SkipLast(1)); left.RemoveAt(i); grown = true; break; }
                }
            }
            done.Add([.. line]);
        }
        return done;
    }
    static float Reach(Vector2[] l) { float s = 0; for (int i = 0; i + 1 < l.Length; i++) s += l[i].DistanceTo(l[i + 1]); return s; }

    /// <summary>Finds the great avenues and the places for gates. Runs when all blocks have their zones.</summary>
    void Sort()
    {
        if (!Sorted) return; static int RankOf(Zone z) => z switch { Zone.High or Zone.Palace => 2, Zone.Middle => 1, Zone.Low or Zone.Works or Zone.Fields or Zone.Mine => 0, _ => -1 };
        // The district of a point on a street is that of the houses beside it. Squares and parks belong to whatever is around them.
        var homes = Blocks.Where(b => RankOf(b.Zone) >= 0).ToArray(); float[] Ranks(Vector2[] line, float wide, float len)
        {
            var r = new float[(int)(len / 4) + 1]; for (int i = 0; i < r.Length; i++) { var p = Along(line, i * 4).At; float best = wide / 2 + 46, rank = -1; foreach (var b in homes) { float d = p.DistanceTo(b.Mid) - (b.Wide + b.Deep) / 4; if (d < best) (best, rank) = (d, RankOf(b.Zone)); } r[i] = rank; }
            float last = r.FirstOrDefault(x => x >= 0, 0); for (int i = 0; i < r.Length; i++) if (r[i] < 0) r[i] = last; else last = r[i]; return r;
        }
        var great = Streets.Where(s => Kind.Great(s)).ToList(); foreach (var g in great.GroupBy(s => s.Width)) foreach (var line in Whole(g))
        {
            // The ribbons end where the houses end, and in front of everything that stands on the avenue.
            float len = Reach(line), from = 0; bool Free(float t) { var (p, d) = Along(line, t); var n = Side(d) * g.Key / 17; return Blocks.Any(b => b.Mid.DistanceTo(p) < g.Key / 2 + 48 + (b.Wide + b.Deep) / 4) && Enumerable.Range(-2, 5).All(k => Roofs.All(r => { var q = p + n * k * 3.4f - r.At; var f = r.Front.Normalized(); return Math.Abs(q.Dot(f)) > r.D / 2 + 1 || Math.Abs(q.Cross(f)) > r.W / 2 + .5f; })); }
            for (float t = 0; ; t += 4)
            {
                if (t <= len && Free(t)) continue; if (t - 4 - from > 130) { var part = new List<Vector2>(); for (float u = from; u < t - 6; u += 8) part.Add(Along(line, u).At); part.Add(Along(line, Math.Min(t - 4, len)).At); Avenues.Add(new([.. part], g.Key, Reach([.. part]), Ranks([.. part], g.Key, Reach([.. part])))); }
                from = t + 4; if (t > len) break;
            }
        }
        var gates = new List<Gate>(); void Gates(Vector2[] line, float wide, float len, float[] rank, bool big)
        {
            float before = -1e4f;
            // A change counts when the new district lasts for a while.
            float at = rank[0]; for (int i = 1; i < rank.Length; i++)
            {
                if (rank[i] == at || i + 9 < rank.Length && Enumerable.Range(i, 9).Count(k => rank[k] == rank[i]) < 7 || i + 9 >= rank.Length) continue; int high = (int)Math.Max(at, rank[i]); bool up = rank[i] > at; at = rank[i]; if (i * 4 - before < 190) continue;
                foreach (int off in Enumerable.Range(0, 26).Select(k => (k + 1) / 2 * (k % 2 * 2 - 1) * 4)) { float t = i * 4 + off; if (t < 12 || t > len - 12) continue; var (p, d) = Along(line, t); if (Crossed(p, wide) || Y(p) < Water + 1.5f) continue; gates.Add(new(p, up ? d : -d, wide, high, big)); before = t; break; }
            }
        }
        foreach (var a in Avenues) Gates(a.Line, a.Width, a.Length, a.Rank, true);
        foreach (var g in Streets.Where(s => s.Width is >= 19 and < 30 && !great.Contains(s)).GroupBy(s => s.Width)) foreach (var line in Whole(g)) if (Reach(line) is > 90 and var len) Gates(line, g.Key, len, Ranks(line, g.Key, len), false);
        foreach (var g in gates.OrderBy(g => g.Great ? 0 : 1).ThenBy(g => g.At.DistanceTo(Centre))) if (this.Gates.Count(o => o.Great == g.Great) < (g.Great ? 4 : 8) && this.Gates.All(o => o.At.DistanceTo(g.At) > 150)) this.Gates.Add(g);
        foreach (var g in this.Gates)
        {
            // Trees and lamps make room for it, and it is solid only at its two ends.
            foreach (var l in Things.Values) l.RemoveAll(t => new Vector2(t.At.X, t.At.Z) is var p && Math.Abs((p - g.At).Dot(g.Up)) < 7 && Math.Abs((p - g.At).Cross(g.Up)) < g.Width / 2 + 1);
            string piece = g.Great ? "gate_avenue" : "gate_street"; Put(piece, g.At, Face(-g.Up), new Vector3(g.Width / (g.Great ? 34 : 22), g.Great ? 1 : g.Width / 22, 1), Kind.GateStone(g)); var s = Side(g.Up) * (g.Great ? g.Width / 2 - .9f : 7.75f * g.Width / 22); foreach (int e in new[] { -1, 1 }) Roofs.Add((g.At + s * e, g.Up, 1.4f, 3, Y(g.At) + 12));
            Spots.Add(new(Zone.Plaza, At(g.At), g.Width * .42f, 12, g.Rank == 2 ? "Gate of the high town" : "Gate of the middle town", g.Rank == 2 ? "Gold and Silver pass without a word. Everyone else shows a badge of warrant, and those who have none turn around here." : "Grays read the badge of everyone who comes up from the low town. The golden lane has no scanner."));
        }
    }
    /// <summary>Whether another street crosses here, or ends here.</summary>
    bool Crossed(Vector2 p, float wide)
    {
        foreach (var s in Streets) for (int i = 0; i + 1 < s.Line.Length; i++) { var a = s.Line[i]; var d = s.Line[i + 1] - a; var q = Geometry2D.GetClosestPointToSegment(p, a, a + d); if (q.DistanceTo(p) is > 3 and var o && o < Math.Abs(s.Width) / 2 + wide * .3f + 9) return true; }
        return Plates.Count > 0 && !Ground && !Plates.Any(k => k.Has(p, wide * .6f));
    }

    static Vector3 To3(Vector2 p) => new(p.X, 0, p.Y);
    /// <summary>The pavement of the great avenues. UV holds the place on it: meters from the middle for an avenue of 34 meters, and meters along it. Red says how high the district stands.</summary>
    public ArrayMesh? Lanes()
    {
        if (Avenues.Count == 0) return null; var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var ix = new List<int>(); float[] across = [-16.95f, -8, 0, 8, 16.95f];
        foreach (var a in Avenues)
        {
            int n = (int)MathF.Ceiling(a.Length / 5); for (int i = 0; i <= n; i++)
            {
                float t = a.Length * i / n; var (p, d) = Along(a.Line, t); var (_, e) = Along(a.Line, Math.Min(t + 2, a.Length)); var side = Side((d + e).Normalized()); int k = v.Count;
                foreach (float x in across) { var q = p + side * x * a.Scale; v.Add(At(q) + new Vector3(0, .03f, 0)); uv.Add(new(x, t)); c.Add(new(a.RankAt(t) / 2, Smooth(0, 6, Math.Min(t, a.Length - t)), 0)); }
                if (i > 0) for (int j = 0; j < 4; j++) { int s = k - 5 + j; ix.AddRange([s, k + j, s + 1, s + 1, k + j, k + j + 1]); }
            }
        }
        // Under the lintel of a great gate a lit plate with its Sigil hangs over every ribbon. Blue says that this is a plate.
        foreach (var g in Gates.Where(g => g.Great)) foreach (int face in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) foreach (var r in Ribbons.Skip(1))
        {
            var side = Side(g.Up) * g.Width / 34; float half = (r.To - r.From) * .43f; int k = v.Count; foreach (var (x, y) in new[] { (r.Mid - half, 0f), (r.Mid + half, 0f), (r.Mid + half, .9f), (r.Mid - half, .9f) }) { v.Add(At(g.At) + new Vector3(0, 5.42f + y, 0) + To3(side * x * e + g.Up * face * .62f)); uv.Add(new((x - r.Mid) * e * -face, y)); c.Add(new(r.Mid / 20, 0, 1)); }
            ix.AddRange(e * face > 0 ? [k, k + 1, k + 2, k, k + 2, k + 3] : [k, k + 2, k + 1, k, k + 3, k + 2]);
        }
        var all = new Godot.Collections.Array(); all.Resize((int)Mesh.ArrayType.Max); all[(int)Mesh.ArrayType.Vertex] = v.ToArray(); all[(int)Mesh.ArrayType.Normal] = v.Select(_ => Vector3.Up).ToArray(); all[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); all[(int)Mesh.ArrayType.Color] = c.ToArray(); all[(int)Mesh.ArrayType.Index] = ix.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, all); return m;
    }
}
