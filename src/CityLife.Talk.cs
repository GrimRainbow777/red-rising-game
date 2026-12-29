using Godot;

namespace RedRising;

/// <summary>Finds single people in the crowd, so that they can be pointed at and spoken to.</summary>
public partial class CityLife
{
    /// <summary>One of the many. Id is always the same for the same person of a city.</summary>
    public sealed class Passer(CityLife life, string figure, float[] data, int at, int id)
    {
        public string Figure => figure; public int Id => id;
        /// <summary>The feet of this person now. It is the sum of the shader: the place on the path, and the step to its side.</summary>
        public Vector3 Feet(float clock)
        {
            var p = life.Where(data, at, clock) - Vector3.Up; if (data[at + 19] >= 16) return p; var row = life.rows[(int)(data[at + 3] + .5f)].At; float t = data[at + 7] + clock * data[at + 11]; int i = Math.Min((int)((t - MathF.Floor(t)) * Points), Points - 1);
            var d = (row[(i + 1) % Points] - row[i]) with { Y = 0 }; if (data[at + 11] < 0) d = -d; return d.LengthSquared() < 1e-6f ? p : p + d.Normalized().Cross(Vector3.Down) * data[at];
        }
        public Vector3 Head(float clock) => Feet(clock) + new Vector3(0, life.Grown * (Voice(figure) switch { "Child" => 1.25f, "Obsidian" => 2.35f, "Gold" => 2.1f, _ => 1.85f }), 0);
    }
    /// <summary>From high above people are drawn larger than they are.</summary>
    float Grown = 1;
    /// <summary>The Color that somebody of this figure belongs to, or null for a thing.</summary>
    public static string? Voice(string figure) => figure.Split('_')[0] switch { "trooper" or "palace" => "Gray", "mine" => "Gray", "giant" => "Obsidian", "miner" => "Red", "docker" => "Orange", "gold" or "silver" or "copper" or "white" or "blue" or "yellow" or "green" or "violet" or "orange" or "brown" or "pink" or "red" or "child" => char.ToUpperInvariant(figure[0]) + figure.Split('_')[0][1..], _ => null };

    /// <summary>Everybody who is out now and stands within reach of a point, with the distance to it.</summary>
    public IEnumerable<(Passer Who, Vector3 Feet)> Near(Vector3 eye, float reach, float clock)
    {
        foreach (var (key, h) in herds) if (h.Person && Voice(key) != null) foreach (var g in h.Fixed.Concat(h.Extra))
        {
            if (Rooms != null && g.Room != room || eye.DistanceTo(g.Mid) - g.Radius > reach) continue; int show = (int)MathF.Ceiling(g.Count * (g.Part == Part.People ? Crowds : 1) * (Low && g.Part != Part.Always ? .45f : 1));
            for (int i = 0; i < show; i++) { int o = i * Stride; if (Where(g.Data, o, clock).DistanceTo(eye) > reach + 2) continue; var who = new Passer(this, key, g.Data, o, key.Sum(c => c) * 7919 + (int)(g.Mid.X * 7 + g.Mid.Z * 13) + i); yield return (who, who.Feet(clock)); }
        }
    }
    /// <summary>Whoever a ray meets first, not farther away than reach. Those who are small in the picture are easier to hit.</summary>
    public (Passer Who, Vector3 Feet)? Met(Vector3 from, Vector3 way, float reach, float clock)
    {
        (Passer, Vector3)? best = null; float first = reach; foreach (var (who, feet) in Near(from, reach, clock))
        {
            var head = who.Head(clock); var two = Geometry3D.GetClosestPointsBetweenSegments(from, from + way * reach, feet, head); float d = two[0].DistanceTo(from); if (d < first && two[0].DistanceTo(two[1]) < Math.Max(.38f, d * .008f) * Grown) (first, best) = (d, (who, feet));
        }
        return best;
    }
}
