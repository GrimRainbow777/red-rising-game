using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>People, cars and lights for layouts that have no streets: they are asked for by zone and place, never by model.</summary>
public sealed partial class CityPeople
{
    /// <summary>People who walk along a line there and back, or around it when it is a ring. Many is their number on every hundred meters, side how far they spread.</summary>
    public void Walkway(IReadOnlyList<Vector3> line, Zone zone, float many, float side = 1, bool ring = false)
    {
        var way = ring ? line : [.. line, .. line.Reverse().Skip(1).SkipLast(1)]; float len = Length([.. way]); if (len > 4) Walk(life.Path(way), len, Folk(zone), many / 3, side);
    }
    /// <summary>The same on the ground of the plan.</summary>
    public void Walkway(IReadOnlyList<Vector2> line, Zone zone, float many, float side = 1, bool ring = false) => Walkway([.. line.Select(p => On(p))], zone, many, side, ring);
    /// <summary>Small groups who stand and talk, between two distances from a point. The floor is that of the point.</summary>
    public void Gathering(Vector3 mid, Zone zone, int count, float inner, float outer) => Groups(mid, Folk(zone), count, inner, outer);
    void Groups(Vector3 at, Folks who, int count, float inner, float outer)
    {
        var all = new List<(string Figure, (Vector3, float, Color, Stance) Who)>(); while (all.Count < count)
        {
            var o = Vector2.FromAngle(Rand(0, MathF.Tau)) * Rand(inner, outer); int n = rng.Next(2, 6); float turn = Rand(0, 6); for (int i = 0; i < n; i++) { var e = Vector2.FromAngle(turn + i * MathF.Tau / n); var (f, p) = Dress(who); var q = o + e * Rand(.7f, 1.0f); all.Add((f, (at + new Vector3(q.X, .04f, q.Y), CityPlan.Face(-e) + Rand(-.3f, .3f), p, Stance.Stands))); }
        }
        foreach (var g in all.GroupBy(x => x.Figure)) life.Stand(g.Key, [.. g.Select(x => x.Who)], CityLife.Part.People);
    }
    /// <summary>Guards and others of one Color who stand still, each looking one way.</summary>
    public void Posts(string color, IReadOnlyList<(Vector3 At, float Yaw)> posts, Color? paint = null, float size = 1) { foreach (var g in posts.Select(p => (p, Who: Dress(color, Zone.Palace))).GroupBy(x => x.Who.Figure)) life.Stand(g.Key, [.. g.Select(x => (x.p.At, x.p.Yaw, paint ?? x.Who.Paint, Stance.Stands))], CityLife.Part.Always, false, size); }
    /// <summary>Miners who dance one behind the other around a ring.</summary>
    public void Dance(IReadOnlyList<Vector3> ring, int count, float speed)
    {
        int path = life.Path(ring); foreach (var g in Enumerable.Range(0, count).Select(i => (i, Who: Dress(rng.Next(6) == 0 ? "Orange" : "Red"))).GroupBy(x => x.Who.Figure)) life.Move(g.Key, path, [.. g.Select(x => new Mover((x.i + Rand(-.2f, .2f)) / count, speed, x.Who.Paint))], CityLife.Part.People, 620);
    }
    /// <summary>Animals that go there and back along a line.</summary>
    public void Crawl(string piece, IReadOnlyList<Vector3> line, float gap, float speed, float size) { int path = life.Path([.. line, .. line.Reverse().Skip(1).SkipLast(1)]), n = Math.Max(1, (int)(2 * Length([.. line]) / gap)); life.Move(piece, path, [.. Enumerable.Range(0, n).Select(i => new Mover((i + Rand(0, .7f)) / n, speed * (i % 2 == 0 ? 1 : .6f), new Color("5a4636").Lerp(new("2a2422"), Rand()), 0, 0, size * Rand(.8f, 1.15f)))], CityLife.Part.Always, 300); }
    /// <summary>Vehicles that follow a closed line: "hover_car", "shuttle", "patrol_craft", "tram" and the like. Gap is the distance between them in meters.</summary>
    public void Lane(string piece, IReadOnlyList<Vector3> ring, float gap, float speed, float reach = 5000, float size = 1, float spread = 0, bool always = false)
    {
        int path = life.Path(ring), n = Math.Max(1, (int)(Length([.. ring]) / gap)); life.Move(piece, path, [.. Enumerable.Range(0, n).Select(i => new Mover((i + Rand(.1f, .6f)) / n, speed, Pick(Paints), Rand(-spread, spread), Rand(-spread, spread), size, piece is "patrol_craft" || Rand() < .3f))], always ? CityLife.Part.Always : CityLife.Part.Traffic, reach);
    }

    // ------------------------------------------------------------ over the roofs, and at the machines

    /// <summary>The rich do not walk when they are in a hurry: Golds and a few Silvers fly over the high town. Rings around some of its blocks, always above the roofs.</summary>
    public void Flyers(int rings = 9)
    {
        var high = plan.Blocks.Where(b => b.Zone is Zone.High or Zone.Palace).OrderBy(b => b.Mid.DistanceTo(plan.Centre)).ToList(); if (high.Count == 0 || look.Under) return; for (int k = 0; k < Math.Min(rings, high.Count); k++) Flyers(high[k * high.Count / Math.Min(rings, high.Count)].Mid, Rand(45, 130), 3 + rng.Next(3));
    }
    public void Flyers(Vector2 mid, float radius, int count)
    {
        float turn = Rand(0, MathF.Tau), up = Rand(9, 20); var at = Enumerable.Range(0, 64).Select(i => { float a = i * MathF.Tau / 64; return mid + Vector2.FromAngle(a) * radius * (1 + .28f * MathF.Sin(2 * a + turn)); }).ToArray(); var top = at.Select(p => plan.Roofs.Where(r => r.At.DistanceTo(p) < Math.Max(r.W, r.D) * .6f + 9).Select(r => r.Top).Append(plan.Y(p) + 14).Max()).ToArray();
        // They rise long before a tower and sink slowly behind it. What is too high for that is passed on the way through its street.
        float roof = top.Order().ElementAt(40); for (int i = 0; i < 64; i++) top[i] = Math.Min(top[i], roof + 30); for (int k = 0; k < 40; k++) top = [.. Enumerable.Range(0, 64).Select(i => Math.Max(top[i], (top[(i + 63) % 64] + top[(i + 1) % 64]) / 2 - .4f))];
        int path = life.Path([.. at.Select((p, i) => new Vector3(p.X, top[i] + up, p.Y))]); float speed = Rand(9, 15) * (Rand() < .5f ? 1 : -1), start = Rand(); string[] who = ["gold_knight", "gold_officer", "gold_officer_f", "gold_knight_f", "gold_knight_helm", "silver_m"];
        foreach (var g in Enumerable.Range(0, count).Select(i => (i, Figure: who[rng.Next(who.Length)])).GroupBy(x => x.Figure)) life.Move(g.Key, path, [.. g.Select(x => new Mover(start + x.i * Rand(5, 11) / life.Length(path), speed, g.Key.StartsWith("gold_knight") ? Wardrobe.Plate(rng.Next(99)) : g.Key.StartsWith("gold") ? Wardrobe.Uniform(rng.Next(99)) : Dress("Silver", Zone.High).Paint, x.i % 2 * 3.4f - 1.7f, Rand(-1.5f, 1.5f), 1.05f, false, Stance.Flies))], CityLife.Part.Always, 900);
    }
    /// <summary>Machines are not allowed to think, so somebody stands at every one of them.</summary>
    public void Crews(IReadOnlyDictionary<string, List<Thing>> things, bool extra = false)
    {
        var all = new List<(string Figure, (Vector3, float, Color, Stance) Who)>();
        foreach (var (piece, list) in things) if (Wardrobe.Crew(piece) is { Length: > 0 } crew) foreach (var t in list) foreach (var (x, y, z, turn, who, does, desk) in crew)
        {
            var (s, c) = MathF.SinCos(t.Yaw); var o = new Vector3(x * t.Scale.X, y * t.Scale.Y, z * t.Scale.Z); var at = t.At + new Vector3(o.X * c + o.Z * s, o.Y + .04f, o.Z * c - o.X * s); if (y < 1) at.Y = Math.Max(at.Y, plan.Y(new(at.X, at.Z)) + .04f); float yaw = t.Yaw + turn * MathF.PI; var (f, p) = Dress(who, who == "Gray" && piece is not ("headframe") ? Zone.Barracks : Zone.Mine);
            all.Add((f, (at, yaw, p, does))); if (desk) all.Add(("console", (at, yaw, Colors.White, Stance.Stands)));
        }
        foreach (var g in all.GroupBy(x => x.Figure)) life.Stand(g.Key, [.. g.Select(x => x.Who)], CityLife.Part.Always, extra);
    }
}
