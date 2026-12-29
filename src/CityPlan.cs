using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public enum Zone { High, Middle, Low, Palace, Plaza, Market, Mine, Port, Barracks, Works, Park, Fields }

/// <summary>One model somewhere in the city. Seed makes every copy a little different, Harm is how badly it has burned.</summary>
public record struct Thing(Vector3 At, float Yaw, Vector3 Scale, Color Tint, float Seed, float Harm = 0);
/// <summary>A piece of land between streets. The corners run around it, seen from above.</summary>
public sealed class Block
{
    public required Vector2[] Corners; public Zone Zone; public Vector2 Mid; public float Wide, Deep, Y, Seed; public float Green, Paved = .5f;
    /// <summary>True for a place that is not marked on the ground: no pavement and no curb around it.</summary>
    public bool Plain;
    public Vector2 At(float s, float t) => Corners[0].Lerp(Corners[1], s).Lerp(Corners[3].Lerp(Corners[2], s), t);
}
/// <summary>A street or an avenue, as a line with a width.</summary>
public sealed record Street(Vector2[] Line, float Width);
/// <summary>A place that the mouse can ask about. One with a name says its own words instead of those of its zone.</summary>
public sealed record Spot(Zone Zone, Vector3 At, float Radius, float Height, string Name = "", string Text = "");
/// <summary>A flat floor that is not the ground: a level of a stacked city, a platform at sea, or a deck in space.</summary>
public sealed record Plate(Vector2[] Rim, Vector2 Mid, float Reach, float Y, float Thick)
{
    public bool Has(Vector2 p, float margin = 0)
    {
        if (p.DistanceSquaredTo(Mid) > Reach * Reach) return false;
        for (int i = 0; i < Rim.Length; i++) { var a = Rim[i]; var d = Rim[(i + 1) % Rim.Length] - a; if (d.Cross(p - a) < margin * d.Length()) return false; }
        return true;
    }
}

/// <summary>
/// The plan of one city: its land, streets, blocks and everything that stands on them. It depends only on the province, so a city looks the same on every visit.
/// All of it is worked out on another thread and without touching the engine. What a match adds, such as forts and mines, comes on top in CityScene.
/// </summary>
public sealed partial class CityPlan
{
    public readonly int Region; public readonly CityLook Look; public readonly RegionInfo Info; public readonly float R;
    /// <summary>The main axis of the city: away from the first view, and to the right of it.</summary>
    public readonly Vector2 Ahead, Right;
    public readonly List<Block> Blocks = []; public readonly List<Street> Streets = []; public readonly List<Plate> Plates = []; public readonly List<Spot> Spots = [];
    public readonly Dictionary<string, List<Thing>> Things = []; public readonly List<(Vector2 From, Vector2 To, float Width, float YFrom, float YTo)> Bridges = [];
    public Vector2 Centre; public float Water = -1e5f;
    readonly Random rng; readonly CityNoise noise;

    public CityPlan(int region)
    {
        Region = region; Info = Lore.Regions[region]; Look = CityLook.Of(region); R = Look.Size; rng = new Random(region * 7919 + 17); noise = new CityNoise(region * 31 + 5);
        Ahead = Compass(Look.ViewAz); Right = new(-Ahead.Y, Ahead.X); Kind = LayoutOf(this); Kind.Form(); Survey(); Kind.Lay(); Kind.Build(); Kind.Spread(); Stops = Kind.Stops();
    }
    /// <summary>What makes this city unlike the others, see CityLayout.cs, and the places where its camera can be.</summary>
    public readonly Layout Kind; public readonly IReadOnlyList<Stop> Stops;
    public static Vector2 Compass(float degrees) { var (s, c) = MathF.SinCos(MapGeo.Rad(degrees)); return new(s, -c); }
    /// <summary>A place given by the axis of the city: to the right of it, and along it.</summary>
    public Vector2 Local(float right, float ahead) => Centre + Right * right + Ahead * ahead;
    float Rand(float a = 0, float b = 1) => a + (float)rng.NextDouble() * (b - a);
    bool Chance(float p) => rng.NextDouble() < p;
    T Pick<T>(IReadOnlyList<T> l) => l[rng.Next(l.Count)];
    static float Smooth(float a, float b, float x) => MapGeo.Smooth(a, b, x);

    // ------------------------------------------------------------ streets and blocks

    /// <summary>The places with a job of their own. They are found before the streets, and no street cuts through them.</summary>
    public readonly List<(Zone Zone, Vector2 At, float Size)> Anchors = [];
    void Anchor()
    {
        float r = R; bool small = r < 600;
        void Put(Zone z, float x, float y, float size)
        {
            // The wanted place may lie in the water or on a slope. Then the nearest good one is taken.
            for (int i = 0; i < 260; i++)
            {
                float a = i * 2.4f, d = MathF.Sqrt(i) * r * .055f; var p = Local(x * r + d * MathF.Cos(a), y * r + d * MathF.Sin(a));
                if (Good(p, size * .46f) && Anchors.All(o => o.At.DistanceTo(p) > (o.Size + size) * .62f)) { Anchors.Add((z, p, size)); return; }
            }
        }
        Anchors.Add((Zone.Plaza, Centre, small ? 90 : 130));
        if (!Look.Under) Seat = (R * (Region == Lore.Citadel ? .45f : .33f), Region == Lore.Citadel ? 330 : R < 700 ? 150 : 200);
        Put(Zone.Barracks, -.60f, -.22f, small ? 130 : 200); Put(Zone.Port, .62f, -.30f, small ? 130 : 220);
        Put(Zone.Mine, .60f, .32f, small ? 120 : 190); Put(Zone.Market, -.24f, -.26f, small ? 80 : 120); Put(Zone.Works, -.62f, .34f, 180);
        if (Look.Lush > .3f) { Put(Zone.Park, .25f, -.12f, 130); Put(Zone.Park, -.32f, .22f, 150); }
        if (Look.Site == Site.Garden) { Put(Zone.Park, .3f, .3f, 220); Put(Zone.Park, -.5f, 0, 220); Put(Zone.Park, .5f, .02f, 180); Put(Zone.Park, 0, -.42f, 160); }
        if (Info.Kind.Contains("ock") || Info.Id is 5 or 6 or 19 or 38) Put(Zone.Port, -.1f, -.62f, 220);
    }
    /// <summary>Level, dry and inside the city.</summary>
    bool Good(Vector2 p, float reach)
    {
        float y = Y(p), low = y, high = y; if (!Inside(p)) return false;
        for (int i = 0; i < 8; i++) { var q = p + Vector2.FromAngle(i * MathF.Tau / 8) * reach; if (!Inside(q)) return false; float h = Y(q); low = Math.Min(low, h); high = Math.Max(high, h); }
        return low > Water + 1.5f && high - low < reach * .16f + 1;
    }
    /// <summary>The edge of the city is not a circle: it follows a slow wave.</summary>
    public float Edge(float angle) => R * (.88f + .12f * MathF.Sin(angle * 3 + Region) + .06f * MathF.Sin(angle * 7 + Region * 2.3f));
    public bool Inside(Vector2 p) => Kind.Inside(p);
    bool InTown(Vector2 p) { var d = p - Centre; return Plates.Count > 0 && !Ground ? Plates.Any(k => k.Has(p, 6)) : d.Length() < Edge(MathF.Atan2(d.Y, d.X)); }

    public Zone ZoneAt(Vector2 p) => Kind.ZoneAt(p);
    Zone ZoneOf(Vector2 p)
    {
        if (Look.Site == Site.Layers) { float y = Y(p); return y > 100 ? Zone.High : y > 30 ? Zone.Middle : Zone.Low; }
        float d = (p - Centre).Length() / R, wave = noise.At(p.X / 260, p.Y / 260) * .16f - .08f;
        // On a slope and by the sea the rich live where the view is.
        if (Look.Site is Site.Slope) d = d * .5f + .42f - (p - Centre).Dot(Ahead) / R * .55f;
        if (Look.Site is Site.Coast) d -= Math.Max(0, (p - Centre).Dot(Ahead) / R) * .25f;
        d += wave; return d < Look.High ? Zone.High : d < Look.Middle ? Zone.Middle : Zone.Low;
    }

    struct Cell { public float U0, V0, U1, V1, A, B, C, D; }   // the insets A, B, C and D belong to the sides V0, U1, V1 and U0
    Func<float, float, Vector2> chart = null!; Predicate<Vector2> allowed = null!;

    void Lay()
    {
        switch (Look.Site)
        {
            case Site.Islands:
                foreach (var (at, size) in Isles) { bool main = at == Centre; allowed = p => p.DistanceTo(at) < size && Y(p) > Water + 2.2f; Wheel(at, size, main ? 60 : 22, main ? 6 : Math.Max(3, (int)(size / 60)), 0); }
                foreach (var (at, _) in Isles.Skip(1))
                {
                    // One bridge from the main island to every other.
                    var d = (at - Centre).Normalized(); float from = 0, to = at.DistanceTo(Centre); while (Y(Centre + d * (from + 4)) > Water + 3) from += 4; while (Y(Centre + d * (to - 4)) > Water + 3) to -= 4; if (to > from) { Vector2 a = Centre + d * from, b = Centre + d * to; Bridges.Add((a, b, 13, Y(a), Y(b))); Streets.Add(new([a, b], -18)); }
                }
                break;
            case Site.Layers:
                for (int i = Plates.Count - 1; i >= 0; i--) { var k = Plates[i]; var above = Plates.Skip(i + 1).ToArray(); allowed = p => k.Has(p, 7) && !above.Any(o => o.Has(p, -12)); Wheel(k.Mid, k.Reach, i == Plates.Count - 1 ? 60 : 30, 6, 0); }
                allowed = p => Inside(p) && Y(p) > Water + 1.5f && !Plates.Any(o => o.Has(p, -14)) && Level(p); Wheel(Centre, R * 1.06f, 60, 10, 0); break;
            case Site.Deck or Site.Platforms:
                foreach (var k in Plates) { allowed = p => k.Has(p, 7); if (k.Reach > 260) Wheel(k.Mid, k.Reach, k.Mid == Centre ? 60 : 34, 6, 0); else Squares(k.Mid, k.Reach); }
                break;
            default:
                allowed = p => Inside(p) && Y(p) > Water + 1.5f && Level(p); if (Look.Round) Wheel(Centre, R * 1.06f, Look.Under ? 42 : 64, R > 1050 ? 10 : R > 700 ? 8 : 6, 1); else Squares(Centre, R * 1.06f); break;
        }
    }
    /// <summary>Every city has a port, barracks, a market and works for helium-3. Where the streets left no room for one, the largest block nearby is given to it.</summary>
    void Complete()
    {
        foreach (var (z, x, y) in new[] { (Zone.Port, .62f, -.3f), (Zone.Mine, .6f, .32f), (Zone.Barracks, -.6f, -.22f), (Zone.Market, -.2f, -.25f), (Zone.Palace, 0, .35f) })
            if (Blocks.All(b => b.Zone != z) && !(z == Zone.Palace && Look.Under) && Blocks.Where(b => b.Zone is Zone.High or Zone.Middle or Zone.Low or Zone.Works or Zone.Fields or Zone.Park).MaxBy(b => Math.Min(b.Wide, b.Deep) - b.Mid.DistanceTo(Local(x * R, y * R)) * .08f) is { } best) best.Zone = z;
    }
    bool Level(Vector2 p) => Slope(p) < .17f;

    /// <summary>Distance and size of the palace on the main axis.</summary>
    (float Dist, float Size)? Seat; bool placed;
    /// <summary>A town on spokes and rings around one square.</summary>
    void Wheel(Vector2 mid, float r, float hub, int spokes, int belts)
    {
        // One spoke always runs along the axis, so that the avenue leads from the first view to the palace.
        float turn = MathF.Atan2(Ahead.Y, Ahead.X); chart = (u, v) => mid + Vector2.FromAngle(turn + u * MathF.Tau) * v;
        var rings = new List<float> { hub + 14 }; for (float d = hub + 14 + 150; d < r - 60; d += 190 + d * .12f) rings.Add(d); rings.Add(r);
        if (allowed(mid)) AddBlock([.. Enumerable.Range(0, 4).Select(i => mid + Vector2.FromAngle(turn + MathF.PI / 4 + i * MathF.PI / 2) * hub)], Zone.Plaza);
        // The square is not round, so the ring road around it is wider at its sides.
        if (allowed(mid)) for (int i = 0; i < 24; i++) aprons.Add((mid + Vector2.FromAngle(i * MathF.Tau / 24) * hub, mid + Vector2.FromAngle((i + 1) * MathF.Tau / 24) * hub, hub * .3f));
        for (int k = 0; k + 1 < rings.Count; k++)
        {
            float wide = k == 0 ? 22 : k % 2 == 1 ? 24 : 15; Line(i => chart(i, rings[k]), 1, wide, 48);
            int cut = spokes * (rings[k] > 330 ? 2 : 1);
            // The palace closes the main avenue: it takes the land on both sides of the axis.
            float seat = 0; if (Seat is { } p && mid == Centre && p.Dist > rings[k] && p.Dist <= rings[k + 1] + 60 && !placed) { placed = true; seat = Math.Min(p.Size / 2 / ((rings[k] + rings[k + 1]) / 2) / MathF.Tau, .8f / cut); AddBlock(Inset(chart(-seat, rings[k]), chart(seat, rings[k]), chart(seat, rings[k + 1]), chart(-seat, rings[k + 1]), wide / 2, 9, 9, 9), Zone.Palace); }
            for (int s = 0; s < cut; s++)
            {
                bool avenue = s * spokes % cut == 0; float w = s == 0 || s == cut / 2 ? 34 : avenue ? 24 : 13, next = s + 1 == cut || s + 1 == cut / 2 ? 34 : (s + 1) * spokes % cut == 0 ? 24 : 13; float u = s / (float)cut + (s == 0 ? seat : 0), to = (s + 1f) / cut - (s + 1 == cut ? seat : 0); if (seat > 0 && s == 0) w = 18; if (seat > 0 && s + 1 == cut) next = 18;
                Line(i => chart(u, Mathf.Lerp(rings[k], rings[k + 1], i)), 1, w, 6); if (seat > 0 && s + 1 == cut) Line(i => chart(to, Mathf.Lerp(rings[k], rings[k + 1], i)), 1, w, 6);
                Split(new Cell { U0 = u, U1 = to, V0 = rings[k], V1 = rings[k + 1], D = w / 2, B = next / 2, A = wide / 2, C = (k + 1) % 2 == 1 ? 12 : 7.5f }, 0);
            }
        }
    }
    /// <summary>A town of straight streets along one boulevard.</summary>
    void Squares(Vector2 mid, float r)
    {
        chart = (u, v) => { var p = mid + Right * u + Ahead * v; return p + Right * (MathF.Sin(v / r * 2.2f + Region) * r * .035f * Math.Min(1, Math.Abs(u) / r * 3)) + Ahead * (MathF.Sin(u / r * 2.7f) * r * .03f); };
        float half = Math.Min(65, r * .28f); float[] us = r > 420 ? [-r, -r * .52f, 0, r * .52f, r] : [-r, 0, r], vs = r > 420 ? [-r, -r * .46f, -half - 10, half + 10, r * .5f, r] : [-r, 0, r];
        float W(int i, int n) => i == 0 || i == n ? 0 : i == n / 2 ? 34 : 22;
        void Along(float u, float from, float to, float wide) => Line(t => chart(u, Mathf.Lerp(from, to, t)), 1, wide, Math.Max(4, (int)(40 * (to - from) / (2 * r))));
        for (int i = 1; i + 1 < us.Length; i++)
        {
            if (r <= 420 || i != 2) { Along(us[i], -r, r, W(i, us.Length - 1)); continue; }
            // The boulevard parts around the main square and around the palace.
            float go = vs[3]; Along(0, -r, vs[2], 34); foreach (int side in new[] { -1, 1 }) Along(side * (half + 5.5f), vs[2], vs[3], 11);
            if (Seat is { } seat) { go += seat.Size; foreach (int side in new[] { -1, 1 }) Along(side * seat.Size / 2, vs[3], go, 18); }
            Along(0, go, r, 34);
        }
        for (int j = 1; j + 1 < vs.Length; j++) { float v = vs[j]; Line(t => chart(Mathf.Lerp(-r, r, t), v), 1, 20, 40); }
        for (int i = 0; i + 1 < us.Length; i++) for (int j = 0; j + 1 < vs.Length; j++)
        {
            // The main square lies across the boulevard.
            if (r > 420 && j == 2 && (i == 1 || i == 2)) { float a = i == 1 ? -half : half, b = i == 1 ? us[1] : us[3]; if (i == 1) AddBlock([chart(-half, -half), chart(half, -half), chart(half, half), chart(-half, half)], Zone.Plaza); Split(new Cell { U0 = Math.Min(a, b), U1 = Math.Max(a, b), V0 = vs[j], V1 = vs[j + 1], A = 10, C = 10, D = i == 1 ? 11 : 10, B = i == 1 ? 10 : 11 }, 0); continue; }
            var c = new Cell { U0 = us[i], U1 = us[i + 1], V0 = vs[j], V1 = vs[j + 1], A = 10, C = 10, D = W(i, us.Length - 1) / 2, B = W(i + 1, us.Length - 1) / 2 };
            if (r > 420 && j == 3 && Seat is { } p && (i == 1 || i == 2))
            {
                // The boulevard ends at the palace, and behind it the town goes on.
                float w = p.Size / 2, end = vs[3] + p.Size; if (i == 1) { AddBlock(Inset(chart(-w, vs[3]), chart(w, vs[3]), chart(w, end), chart(-w, end), 10, 9, 9, 9), Zone.Palace); }
                var side = c; if (i == 1) (side.U1, side.B) = (-w, 9); else (side.U0, side.D) = (w, 9); side.V1 = end; side.C = 9; Split(side, 0); c.V0 = end; c.A = 9;
            }
            Split(c, 0);
        }
    }
    /// <summary>Notes a street wherever there is ground for it, and a bridge wherever it crosses water or a gap.</summary>
    void Line(Func<float, Vector2> at, float to, float width, int steps)
    {
        var run = new List<Vector2>(); Vector2? shore = null;
        for (int i = 0; i <= steps; i++)
        {
            var p = at(i * to / steps); bool dry = allowed(p) || OnLand(p);
            if (dry)
            {
                if (shore is { } s && run.Count == 0 && width > 14 && s.DistanceTo(p) is > 16 and < 420) { Bridges.Add((s, p, width * .72f, Y(s), Y(p))); Streets.Add(new([s, p], -width)); }
                run.Add(p); shore = p;
            }
            else Flush();
        }
        Flush();
        void Flush() { if (run.Count > 1) Streets.Add(new([.. run], width)); run.Clear(); }
    }
    bool OnLand(Vector2 p) => Inside(p) && Y(p) > Water + 1.5f && Slope(p) < .3f && Look.Site is not (Site.Islands or Site.Layers or Site.Deck or Site.Platforms);

    float SizeFor(Zone z) => (z switch { Zone.High => 118, Zone.Middle => 92, _ => 74 }) * (Look.Under ? .72f : R < 600 ? .85f : 1);
    void Split(Cell c, int depth)
    {
        float um = (c.U0 + c.U1) / 2, vm = (c.V0 + c.V1) / 2; var mid = chart(um, vm); float w = chart(c.U0, vm).DistanceTo(chart(c.U1, vm)), d = chart(um, c.V0).DistanceTo(chart(um, c.V1));
        if (w > d * 1.02f && c.U1 - c.U0 >= .12f && c.V1 <= R * 2 && c.U1 <= 1.0001f && c.U0 >= -.0001f) w *= 1.05f;
        float big = Math.Max(w, d); var held = Anchors.Where(a => Holds(c, a.At, a.Size * .3f)).ToList();
        float want = held.Count == 1 ? held[0].Size * 1.05f : SizeFor(ZoneAt(mid));
        if (big > want * 1.38f && depth < 9)
        {
            bool across = w >= d; float street = big > 520 ? 20 : big > 240 ? 13 : 8, best = .5f, room = -1;
            for (int i = 0; i < 7; i++)
            {
                float t = Rand(.4f, .6f); if (held.Count == 0) { best = t; break; }
                float s = Free(across ? chart(Mathf.Lerp(c.U0, c.U1, t), vm) : chart(um, Mathf.Lerp(c.V0, c.V1, t)), held, across ? chart(um, c.V1) - chart(um, c.V0) : chart(c.U1, vm) - chart(c.U0, vm)); if (s > room) (room, best) = (s, t);
            }
            var a = c; var b = c;
            if (across) { float u = Mathf.Lerp(c.U0, c.U1, best); a.U1 = b.U0 = u; a.B = b.D = street / 2; Line(t => chart(u, Mathf.Lerp(c.V0, c.V1, t)), 1, street, 8); }
            else { float v = Mathf.Lerp(c.V0, c.V1, best); a.V1 = b.V0 = v; a.C = b.A = street / 2; Line(t => chart(Mathf.Lerp(c.U0, c.U1, t), v), 1, street, 8); }
            Split(a, depth + 1); Split(b, depth + 1); return;
        }
        AddBlock(Inset(chart(c.U0, c.V0), chart(c.U1, c.V0), chart(c.U1, c.V1), chart(c.U0, c.V1), c.A, c.B, c.C, c.D), held.Count > 0 ? held[0].Zone : null);
    }
    /// <summary>How far a new street stays from the places that want to stay whole.</summary>
    static float Free(Vector2 on, List<(Zone Zone, Vector2 At, float Size)> held, Vector2 along) { along = along.Normalized(); return held.Min(h => Math.Abs((h.At - on).Cross(along)) / h.Size); }
    bool Holds(Cell c, Vector2 p, float reach)
    {
        Vector2 a = chart(c.U0, c.V0), b = chart(c.U1, c.V0), e = chart(c.U1, c.V1), f = chart(c.U0, c.V1); var m = (a + b + e + f) / 4;
        Vector2[] q = [a, b, e, f]; float turn = Math.Sign((b - a).Cross(e - b)); for (int i = 0; i < 4; i++) { var s = q[(i + 1) % 4] - q[i]; if (s.Cross(p - q[i]) * turn < 0) return false; }
        return reach > 0 || m == p;
    }
    static Vector2[] Inset(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float ab, float bc, float cd, float da)
    {
        Vector2[] p = [a, b, c, d]; float[] w = [ab, bc, cd, da]; float turn = Math.Sign((b - a).Cross(c - b)); var r = new Vector2[4];
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 3) % 4; var u = (p[i] - p[j]).Normalized(); var v = (p[(i + 1) % 4] - p[i]).Normalized(); var nu = new Vector2(-u.Y, u.X) * turn; var nv = new Vector2(-v.Y, v.X) * turn;
            float k = u.Cross(v); if (Math.Abs(k) < .1f) { r[i] = p[i] + (nu * w[j] + nv * w[i]) / 2; continue; }
            var o = p[i] + nu * w[j]; var q = p[i] + nv * w[i]; r[i] = o + u * ((q - o).Cross(v) / k);
        }
        return turn > 0 ? r : [r[0], r[3], r[2], r[1]];
    }

    void AddBlock(Vector2[] q, Zone? held)
    {
        if ((q[1] - q[0]).Cross(q[2] - q[1]) < 0) q = [q[1], q[0], q[3], q[2]];
        var mid = (q[0] + q[1] + q[2] + q[3]) / 4; float wide = Math.Min(q[0].DistanceTo(q[1]), q[3].DistanceTo(q[2])), deep = Math.Min(q[1].DistanceTo(q[2]), q[0].DistanceTo(q[3])); if (wide < 16 || deep < 16) return;
        // Corners that fall into the water or over an edge pull the whole block back a little before it is given up.
        for (int i = 0; i < 4; i++) for (int k = 0; !allowed(q[i]); k++) { if (k == 5) return; q[i] = q[i].Lerp(mid, .16f); }
        wide = Math.Min(q[0].DistanceTo(q[1]), q[3].DistanceTo(q[2])); deep = Math.Min(q[1].DistanceTo(q[2]), q[0].DistanceTo(q[3])); if (wide < 16 || deep < 16 || !allowed(mid)) return;
        float edge = (mid - Centre).Length() / R; var zone = held ?? ZoneAt(mid);
        // Towards the edge the houses give way to gardens and open land.
        if (held == null && Ground && Look.Site != Site.Islands && Rand() < Smooth(.72f, 1.05f, edge) * .75f) zone = Look.Lush > .25f ? Zone.Fields : Zone.Works;
        if (held == null && zone != Zone.Fields && Rand() < .05f + Look.Lush * .05f) zone = Zone.Park;
        if (held is Zone.Mine or Zone.Port or Zone.Barracks or Zone.Palace or Zone.Works && Math.Min(wide, deep) < 62) zone = ZoneAt(mid);
        Blocks.Add(new Block { Corners = q, Zone = zone, Mid = mid, Wide = wide, Deep = deep, Y = Y(mid), Seed = Rand() });
    }
}

/// <summary>Smooth random hills, the same on every computer.</summary>
public sealed class CityNoise(int seed)
{
    float Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }
    /// <summary>One layer of noise, from 0 to 1.</summary>
    public float At(float x, float y)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); x -= i; y -= j; x = x * x * x * (x * (x * 6 - 15) + 10); y = y * y * y * (y * (y * 6 - 15) + 10);
        float a = Hash(i, j), b = Hash(i + 1, j), c = Hash(i, j + 1), d = Hash(i + 1, j + 1); return a + (b - a) * x + (c - a + (a - b - c + d) * x) * y;
    }
    /// <summary>Several layers, from about 0 to 1.</summary>
    public float Hills(float x, float y, int layers) { float s = 0, w = .5f; for (int i = 0; i < layers; i++) { s += At(x, y) * w; w *= .5f; (x, y) = (x * 1.63f - y * 1.17f + 17.3f, x * 1.17f + y * 1.63f - 5.1f); } return s; }
    /// <summary>Sharp crests, from about 0 to 1.</summary>
    public float Ridges(float x, float y, int layers) { float s = 0, w = .5f; for (int i = 0; i < layers; i++) { float n = 1 - Math.Abs(At(x, y) * 2 - 1); s += n * n * w; w *= .5f; (x, y) = (x * 1.63f - y * 1.17f + 17.3f, x * 1.17f + y * 1.63f - 5.1f); } return s; }
}
