using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Where people walk: never through a house, and in the cities of the Core each Color in its own ribbon of the pavement.</summary>
public sealed partial class CityPeople
{
    // ------------------------------------------------------------ around houses

    readonly Dictionary<(int, int), List<int>> tiles = []; int tiled = -1; const float Tile = 48;
    /// <summary>Whether a point lies in a house. Nobody is put there, and nobody walks there.</summary>
    bool Walled(Vector3 p, float margin = -.4f) => House(p, margin) != null;
    /// <summary>The house in which a point lies. One that stands on higher or lower floors than the point does not count.</summary>
    (Vector2 At, Vector2 Front, float W, float D, float Top)? House(Vector3 p, float margin)
    {
        if (tiled != plan.Roofs.Count)
        {
            tiles.Clear(); tiled = plan.Roofs.Count; for (int i = 0; i < tiled; i++) { var r = plan.Roofs[i]; float h = (MathF.Sqrt(r.W * r.W + r.D * r.D)) / 2 + 1; for (int x = (int)MathF.Floor((r.At.X - h) / Tile); x <= (int)MathF.Floor((r.At.X + h) / Tile); x++) for (int y = (int)MathF.Floor((r.At.Y - h) / Tile); y <= (int)MathF.Floor((r.At.Y + h) / Tile); y++) (tiles.TryGetValue((x, y), out var l) ? l : tiles[(x, y)] = []).Add(i); }
        }
        if (!tiles.TryGetValue(((int)MathF.Floor(p.X / Tile), (int)MathF.Floor(p.Z / Tile)), out var near)) return null; float land = plan.Y(new(p.X, p.Z));
        foreach (int i in near) { var r = plan.Roofs[i]; if (r.Top < p.Y + 2 || p.Y < Math.Min(plan.Y(r.At), land) - 1) continue; var d = new Vector2(p.X, p.Z) - r.At; var f = r.Front.Normalized(); if (Math.Abs(d.Dot(f)) < r.D / 2 + margin && Math.Abs(d.Dot(new(-f.Y, f.X))) < r.W / 2 + margin) return r; }
        return null;
    }
    /// <summary>The nearest place beside the house in which a point lies, or the point itself where it is free. It keeps its height above the ground.</summary>
    Vector3 Beside(Vector3 p, float reach = 14)
    {
        for (int tries = 0; tries < 4 && House(p, .3f) is { } r; tries++)
        {
            var f = r.Front.Normalized(); var s = Side(f); var d = new Vector2(p.X, p.Z) - r.At; float u = d.Dot(f), v = d.Dot(s), du = r.D / 2 + .9f - Math.Abs(u), dv = r.W / 2 + .9f - Math.Abs(v); var o = du < dv ? f * (u < 0 ? -du : du) : s * (v < 0 ? -dv : dv); if (Math.Min(du, dv) > reach) return p;
            var q = p + new Vector3(o.X, 0, o.Y); float up = p.Y - plan.Y(new(p.X, p.Z)), y = plan.Y(new(q.X, q.Z)) + up; p = Math.Abs(up) < 1.5f && Math.Abs(y - p.Y) < 9 ? q with { Y = y } : q;
        }
        return p;
    }
    /// <summary>Whether a point is under the ground, as on a slope too steep to follow, or in the edge of a deck.</summary>
    bool Under(Vector3 p) { var q = new Vector2(p.X, p.Z); return plan.Ground && p.Y < plan.Bare(q) - .5f || plan.Plates.Any(k => p.Y < k.Y - .5f && p.Y > k.Y - 4 && k.Has(q)); }
    /// <summary>
    /// Sends people along a line, or around it when it is a ring. Place puts each point on the ground. Where a house, water or a step stands in the way the line is cut, and people turn around there.
    /// </summary>
    void Stroll(IReadOnlyList<Vector3> line, bool ring, Func<Vector3, Vector3>? place, Folks who, float perHundred, float side, bool kerb = false, Predicate<Vector3>? shut = null)
    {
        var corners = ring ? line.Append(line[0]).ToArray() : [.. line]; float len = 0; for (int i = 0; i + 1 < corners.Length; i++) len += corners[i].DistanceTo(corners[i + 1]); if (len < 4) return;
        // Corners stay corners: every side is cut into pieces of its own.
        float step = Math.Clamp(len / 60, 3, 9); var at = new List<Vector3> { corners[0] }; for (int i = 0; i + 1 < corners.Length; i++) { int k = Math.Max(1, (int)(corners[i].DistanceTo(corners[i + 1]) / step)); for (int j = 1; j <= k; j++) at.Add(corners[i].Lerp(corners[i + 1], j / (float)k)); }
        if (ring) at.RemoveAt(at.Count - 1); var on = at.Select(p => Beside(place == null ? p : place(p))).ToArray(); int n = on.Length; Func<Vector3, Vector3>? Grounded = place == null ? null : p => Beside(Ground(p)); bool Bad(int i) { var p = on[i]; var q = on[(i + 1) % n]; return Walled(p) || Walled(q) || Walled(p.Lerp(q, .5f)) || Math.Abs(p.Y - q.Y) > 1.2f + p.DistanceTo(q) * .7f || Wet(p) || Wet(q) || place != null && (Under(p) || Under(q)) || shut != null && shut(p); }
        int links = ring ? n : n - 1; var bad = new bool[links]; for (int i = 0; i < links; i++) bad[i] = Bad(i);
        if (!bad.Any(b => b)) { if (ring) { Walk(life.Path(on, Grounded), len, who, perHundred, side, 0, kerb); return; } }
        int start = ring && bad.Any(b => b) ? Array.IndexOf(bad, true) : 0; var run = new List<Vector3>(); float far = 0; void Flush() { if (run.Count > 2 && far > 14) Walk(life.Path([.. run, .. Enumerable.Reverse(run).Skip(1).SkipLast(1)], Grounded), far * 2, who, perHundred / 2, side, 0, kerb); run.Clear(); far = 0; }
        for (int k = 0; k < links; k++) { int i = (start + k) % links; if (bad[i]) { Flush(); continue; } var p = on[i]; var q = on[(i + 1) % n]; if (run.Count == 0) run.Add(p); run.Add(q); far += p.DistanceTo(q); if (far > 420 || run.Count > CityLife.Points / 2) Flush(); } Flush();
    }

    /// <summary>The street around a block at some distance from it, as those walk who go in file. Null where water, a slope or a large house is in the way.</summary>
    public Vector3[]? Around(Block b, float off)
    {
        var c = b.Corners; var ring = Enumerable.Range(0, 4).Select(i => { Vector2 Out(Vector2 a, Vector2 e) { var d = (e - a).Normalized(); return new(d.Y, -d.X); } return c[i] + (Out(c[(i + 3) % 4], c[i]) + Out(c[i], c[(i + 1) % 4])) * off; }).ToArray(); float all = 0; for (int i = 0; i < 4; i++) all += ring[i].DistanceTo(ring[(i + 1) % 4]);
        var way = new List<Vector3>(); var parts = ring.Select((p, i) => Math.Max(1, (int)(p.DistanceTo(ring[(i + 1) % 4]) / all * CityLife.Points))).ToArray(); parts[Array.IndexOf(parts, parts.Max())] += CityLife.Points - parts.Sum(); for (int i = 0; i < 4; i++) { var (p, q) = (ring[i], ring[(i + 1) % 4]); int n = parts[i]; for (int k = 0; k < n; k++) way.Add(Beside(On(p.Lerp(q, k / (float)n), .05f))); }
        for (int i = 0; i < way.Count; i++) { var p = way[i]; var q = way[(i + 1) % way.Count]; if (Wet(p) || Under(p) || Walled(p) || Walled(p.Lerp(q, .5f)) || Math.Abs(p.Y - q.Y) > 1.2f + p.DistanceTo(q) * .7f) return null; }
        return [.. way];
    }

    // ------------------------------------------------------------ the great avenues

    /// <summary>How many of each Color walk on a hundred meters of one side of an avenue, in the low, the middle and the high town.</summary>
    static readonly Dictionary<string, (float Low, float Middle, float High)> crowd = new() { ["Silver"] = (.4f, 2.2f, 5), ["White"] = (.2f, .6f, 1.2f), ["Copper"] = (1.4f, 4.5f, 3.2f), ["Blue"] = (.6f, 2, .8f), ["Yellow"] = (.6f, 1.6f, .9f), ["Green"] = (.6f, 2, .8f), ["Violet"] = (.2f, .9f, 1.4f), ["Orange"] = (4, 2.4f, .5f), ["Gray"] = (2.2f, 1.6f, 1.6f), ["Brown"] = (3.4f, 2.2f, 2.4f), ["Pink"] = (.8f, 1.2f, 2.2f), ["Red"] = (9, 4.5f, 1.6f) };
    /// <summary>People of every Color in their own ribbon, on both sides. Those with no business above turn around at the gates. The golden lane belongs to a few Golds and their guards.</summary>
    public void Avenues()
    {
        foreach (var a in plan.Avenues)
        {
            var cuts = plan.Gates.Where(g => g.Great).Select(g => (g, At: CityPlan.Whereabouts(a, g.At))).Where(x => x.At.Off < 4).Select(x => x.At.T).Append(0).Append(a.Length).Order().ToArray();
            foreach (var r in CityPlan.Ribbons.Skip(1)) foreach (int e in new[] { -1, 1 })
            {
                bool low = r.Color is "Red" or "Brown" or "Orange" or "Pink"; var stops = low ? cuts : [0, a.Length]; for (int i = 0; i + 1 < stops.Length; i++) for (float from = stops[i] + 3; from < stops[i + 1] - 12;)
                {
                    float to = Math.Min(from + 300, stops[i + 1] - 3); if (stops[i + 1] - to < 40) to = stops[i + 1] - 3; float len = to - from, rank = a.RankAt((from + to) / 2); var (l, m, h) = crowd[r.Color]; float many = (rank < 1 ? Mathf.Lerp(l, m, rank) : Mathf.Lerp(m, h, rank - 1)) * len / 100 * 1.5f; int n = (int)many + (Rand() < many % 1 ? 1 : 0); float wide = (r.To - r.From) * a.Scale;
                    if (n > 0)
                    {
                        // There on one half of the ribbon and back on the other.
                        Vector3 At(float t, float off) { var (p, d) = CityPlan.Along(a.Line, t); return Beside(On(p + Side(d) * (e * r.Mid * a.Scale + off))); } float half = wide * .25f * e; int path = life.Path([.. Enumerable.Range(0, 64).Select(k => k < 32 ? At(Mathf.Lerp(from, to, (k + .5f) / 32), half * -e * 1) : At(Mathf.Lerp(to, from, (k - 31.5f) / 32), half * e))]);
                        var zone = rank > 1.5f ? Zone.High : rank > .5f ? Zone.Middle : Zone.Low; foreach (var g in Enumerable.Range(0, n).Select(_ => (Who: Dress(r.Color == "Red" && Rand() < .12f ? "Child" : r.Color == "Gray" && zone == Zone.High && Rand() < .3f ? "Obsidian" : r.Color, zone), Roll: Rand())).GroupBy(x => x.Who.Figure))
                            life.Move(g.Key, path, [.. g.Select(x => new Mover(Rand(), Rand(1.0f, 1.5f) + (r.Moves ? .9f : 0), x.Who.Paint, Rand(-.12f, .12f) * wide, 0, 1, false, r.Moves && x.Roll < .4f ? Stance.Waits : Stance.Stands))], CityLife.Part.People, 700);
                    }
                    from = to;
                }
            }
            // A Gold who walks takes the middle of the golden lane, with two guards behind, and nobody else for a long way.
            for (float t = 60; t < a.Length - 60; t += Rand(260, 420)) { float to = Math.Min(t + 170, a.Length - 8); var line = Enumerable.Range(0, 24).Select(k => On(CityPlan.Along(a.Line, Mathf.Lerp(t, to, k / 23f)).At)).ToArray(); int path = life.Path([.. line, .. line.Reverse().Skip(1).SkipLast(1)]); float all = life.Length(path), start = Rand(), speed = Rand(1.0f, 1.2f); var gold = Dress("Gold", Zone.High); life.Move(gold.Figure, path, [new(start, speed, gold.Paint)], CityLife.Part.People, 700); foreach (int e in new[] { -1, 1 }) { var guard = Dress("Obsidian", Zone.High); life.Move(guard.Figure, path, [new(start - 3.2f / all, speed, guard.Paint, e * 1.3f)], CityLife.Part.People, 700); } }
        }
        Guards();
    }
    /// <summary>Grays read the badges at every gate, a Copper keeps the list, and a few people wait below for a pass that they will not get.</summary>
    void Guards()
    {
        foreach (var g in plan.Gates)
        {
            var side = Side(g.Up); float k = g.Width / (g.Great ? 34 : 22); Vector3 P(float x, float z) => On(g.At + side * x * k + g.Up * z); float down = CityPlan.Face(-g.Up); var posts = new List<(Vector3, float)>(); if (g.Great) foreach (float x in new[] { 5.0f, 10.3f, 13.9f }) foreach (int e in new[] { -1, 1 }) posts.Add((P(x * e, -1.9f), down + Rand(-.2f, .2f))); else foreach (int e in new[] { -1, 1 }) { posts.Add((P(e * 7.75f, -2.3f), down)); posts.Add((P(e * 7.75f, 2.3f), down + MathF.PI)); }
            foreach (var x in posts.Select(p => (p, Who: Dress("Gray", Zone.Barracks))).GroupBy(x => x.Who.Figure)) life.Stand(x.Key, [.. x.Select(y => (y.p.Item1, y.p.Item2, y.Who.Paint, Stance.Guards))], CityLife.Part.Always);
            foreach (int e in g.Great ? new[] { -1, 1 } : [1]) { var clerk = Dress("Copper", Zone.Middle); var at = P(e * (g.Great ? 15.9f : 10.5f), -2.6f); life.Stand(clerk.Figure, [(at, down, clerk.Paint, Stance.Reads)], CityLife.Part.Always); life.Stand("console", [(at, down, Colors.White, Stance.Stands)], CityLife.Part.Always); }
            string[] who = g.Rank == 2 ? ["Red", "Brown", "Orange", "Copper", "Green", "Brown"] : ["Red", "Red", "Orange", "Child", "Brown", "Red"]; var wait = new List<(string Figure, (Vector3, float, Color, Stance) Who)>(); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { var (f, p) = Dress(who[rng.Next(who.Length)], g.Rank == 2 ? Zone.Middle : Zone.Low); wait.Add((f, (P(e * (g.Great ? 15.9f : 10.5f) + Rand(-.35f, .35f), -4.6f - i * 1.05f), CityPlan.Face(g.Up) + Rand(-.4f, .4f), p, Rand() < .5f ? Stance.Waits : Stance.Stands))); }
            foreach (var x in wait.GroupBy(x => x.Figure)) life.Stand(x.Key, [.. x.Select(y => y.Who)], CityLife.Part.People);
        }
    }
}
