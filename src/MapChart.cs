using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What is written over the Solar System, like the chart at the front of the books: the names of the worlds, who holds how much of each, and how far every orbit is from the Sun.</summary>
public partial class MapStage
{
    /// <summary>The name of a planet with the row of its provinces, and where they stand: the side of the planet, how far they are still from there, and how much of them is seen.</summary>
    readonly record struct Caption(MapSolar.Planet Planet, Rect2 Box, int Count, int Side, Vector2 Slip = default, float Seen = 1);
    readonly List<Caption> names = []; readonly Dictionary<MapSolar.Planet, int> nameSide = []; const float Peg = 13, Between = 4; const int Star = 19;
    /// <summary>The owners of the provinces of every world, the player first, then whoever holds the most. Minor Houses and the Rising come last.</summary>
    readonly Dictionary<World, int[]> holders = [];
    int[] Holders(World w)
    {
        if (holders.TryGetValue(w, out var all)) return all; all = [.. View!.Regions.Where(r => Lore.Regions[r.Id].World == w).Select(r => OwnerOf(r.Id)).GroupBy(o => o).OrderBy(g => g.Key == View.Seat ? 0 : g.Key == Region.Minor ? 3 : g.Key == Region.Rebels ? 2 : 1).ThenByDescending(g => g.Count()).ThenBy(g => g.Key).SelectMany(g => g)]; return holders[w] = all;
    }
    static float Wide(int[] who) { float w = who.Length * Peg; for (int i = 1; i < who.Length; i++) if (who[i] != who[i - 1]) w += Between; return w; }

    /// <summary>Puts every name below its planet, or on another side when something is in the way there. While the player turns the view a name leaves its place only for a much better one.</summary>
    void PlaceNames(float dt)
    {
        names.Clear(); if (showcase) return; foreach (var p in solar.Planets.OrderBy(p => p.World == null)) names.Add(Placed(p));
        // Those that were placed first did not know of the later ones.
        if (elsewhere) for (int k = 0; k < 2 * names.Count; k++) { int i = k % names.Count; if (names.Any(x => x.Planet != names[i].Planet && x.Box.Intersects(names[i].Box))) names[i] = Placed(names[i].Planet); }
        for (int i = names.Count - 1; i >= 0; i--)
        {
            // A name that goes under a panel together with its planet fades, and those of the worlds outside the match are there in full or not at all.
            var x = names[i]; float seen = x.Count > 0 ? MapGeo.Smooth(.35f, .85f, 1 - Lost(x.Box)) : room.Grow(6).Encloses(x.Box) && (!elsewhere || Lost(x.Box) < .05f && Lost(new Rect2(x.Planet.Screen, default).Grow(2)) < .5f) ? 1 : 0; if (ink > 0) nameSide[x.Planet] = x.Side; else nameSide.Remove(x.Planet);   // on the way there the best side still changes
            if (seen == 0) names.RemoveAt(i); else names[i] = x with { Seen = seen, Slip = Slip(solar.Planets.IndexOf(x.Planet), x.Side, x.Box.Position - x.Planet.Screen, dt) };
        }
    }
    Caption Placed(MapSolar.Planet p)
    {
        var who = p.World is { } w && Open(w) && View != null ? Holders(w) : []; int n = who.Length; float wide = Math.Max(Width(Ui.Head, p.Name, p.World == null ? 14 : Star), n > 0 ? Wide(who) + (Lore.Regions[View!.Throne].World == p.World ? 48 : 0) : 0) + 10, high = n > 0 ? 45 : 24;
        float side = p.Px * (p.World == World.Saturn ? 2.2f : 1.05f) + 10, up = p.Px * (p.World == World.Saturn ? 1.2f : 1.02f) + 7; int best = 0, last = nameSide.GetValueOrDefault(p, -1); float least = 1e9f; Rect2 spot = default;
        for (int way = 0; way < 8; way++)
        {
            var at = p.Screen + way switch { 0 => new Vector2(-wide / 2, up), 1 => new(-wide / 2, -up - high), 2 => new(side, -high / 2), 3 => new(-side - wide, -high / 2), 4 => new(side * .7f, -high - 3), 5 => new(side * .7f, 3), 6 => new(-side * .7f - wide, -high - 3), _ => new(-side * .7f - wide, 3) }; var box = new Rect2(at, wide, high);
            float cost = way * (way > 3 ? 90 : 120) - (way == last ? turning ? 4000 : 95 : 0) + Lost(box) * box.Area * (elsewhere ? 12 : 2) + Cover(solar.SunAt, solar.SunPx * 1.05f); foreach (var x in names) if (x.Planet != p) cost += box.Grow(6).Intersection(x.Box).Area * (elsewhere ? 25 : 2); foreach (var q in solar.Planets) if (q != p) cost += Cover(q.Screen, q.Px * (q.World == World.Saturn ? 1.6f : 1.1f));
            if (cost < least) { least = cost; best = way; spot = box; }
            // Words over another planet hurt more than words that touch each other. Planets are round, so points are counted here.
            float Cover(Vector2 c, float r) { if (!box.Intersects(new Rect2(c - new Vector2(r, r), new(2 * r, 2 * r)))) return 0; int hit = 0; for (int i = 0; i < 40; i++) if (c.DistanceTo(box.Position + new Vector2(i % 10 + .5f, i / 10 + .5f) * box.Size / new Vector2(10, 4)) < r) hit++; return hit * box.Area / 10; }
        }
        return new(p, spot, n, best);
    }
    /// <summary>The part of a box that lies outside the free part of the screen, or under a note.</summary>
    float Lost(Rect2 box) => (box.Area - box.Intersection(room).Area + Under(box)) / box.Area;
    readonly Dictionary<int, (int Side, Vector2 At, Vector2 Slip)> slips = [];
    /// <summary>A name or a fleet that changes to another side of its planet glides there. This is how far it still is from its new place.</summary>
    Vector2 Slip(int who, int side, Vector2 at, float dt)
    {
        if (ink <= 0) { slips.Remove(who); return default; } var slip = slips.TryGetValue(who, out var was) ? was.Side == side ? was.Slip * MathF.Exp(-13 * dt) : was.At + was.Slip - at : default; if (dt <= 0 || slip.LengthSquared() < .1f) slip = default; slips[who] = (side, at, slip); return slip;
    }

    void DrawSystem(Layer l)
    {
        zones.Clear(); if (showcase) return; Distances(l);
        foreach (var x in names) { var done = l.Here; Name(x.Planet, new(x.Box.Position + x.Slip, x.Box.Size), x.Count); if (x.Seen < 1) l.Fade(done, x.Seen); }
        void Name(MapSolar.Planet p, Rect2 box, int n)
        {
            float mid = box.GetCenter().X; if (p.World is not { } w) { Words(l, Ui.Head, new(mid, box.Position.Y + 16), p.Name, 14, White.Alpha(.5f), .6f); return; }
            bool open = Open(w), hot = hover.World == w || hinted == w; if (hot) Around(l, p.Screen, p.Px * (w == World.Saturn ? 1.75f : 1.16f) + 6, p.Hover);
            Words(l, Ui.Head, new(mid, box.Position.Y + 19), p.Name, Star, open ? hot ? Colors.White : White : White.Alpha(.42f)); zones.Add((box, new(-1, w))); if (n == 0) return;
            var who = Holders(w); float wide = Wide(who), x = mid - wide / 2 + Peg / 2, y = box.Position.Y + 34;
            for (int i = 0; i < n; i++) { if (i > 0 && who[i] != who[i - 1]) x += Between; Share(l, new(x, y), who[i]); x += Peg; }
            // The same white hairline as along the player's borders on the globe.
            if (who.Count(o => o == View!.Seat) is > 0 and var mine) { float left = mid - wide / 2 + 1; Vector2 a = new(left, y + 9.5f), b = new(left + mine * Peg - 2, a.Y); l.Bar(a, b, 3, Night.Alpha(.7f)); l.Bar(a, b, 1.2f, White); }
            if (Lore.Regions[View!.Throne].World == w) for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 3; i++) { float near = wide / 2 + 5; Vector2 a = new(mid + side * near, y - 4 + i * 4), b = new(mid + side * (near + 18 - i * 6), a.Y); l.Bar(a - new Vector2(side, 0), b + new Vector2(side, 0), 3.4f, Night.Alpha(.8f)); l.Bar(a, b, 1.4f, White); }
        }
        DrawFarHavens(l); foreach (var n in notes) Note(l, n);
        if (hover is not { From: { } from, World: { } end }) return;
        // A lane under the pointer says where a click on it leads.
        int k = Lane(from, end); if (k == 0) return; float far = ChipWide((int)end); Signpost(l, new Rect2(way[k * 2 / 3] - new Vector2(far, ChipHigh) / 2, new(far, ChipHigh)), toWorld[(int)end], true, 1);
    }
    /// <summary>One province in the row under a world: a small triangle in the color of its House, an empty one for a minor House, a star for the Rising.</summary>
    void Share(Layer l, Vector2 at, int owner)
    {
        if (owner == Region.Rebels) { l.Stamp("disc", at + new Vector2(0, 1), 6.2f, Night.Alpha(.9f)); l.Stamp("disc", at + new Vector2(0, 1), 4.6f, Ui.RebelRed); return; }
        l.Tri(at, 6.6f, Night.Alpha(.9f), 1.6f); l.Tri(at, 6.6f, owner == Region.Minor ? White.Alpha(.75f) : OwnerColor(owner)); if (owner == Region.Minor) l.Tri(at, 6.6f, Night, -1.2f);
    }
    /// <summary>A fine ring with a scale around whatever the pointer is on.</summary>
    static void Around(Layer l, Vector2 mid, float r, float a)
    {
        l.Arc(mid, r, 3.6f, Night.Alpha(.45f * a)); l.Arc(mid, r, 1.2f, White.Alpha(.9f * a));
        for (int i = 0; i < 72; i++) { var d = Vector2.FromAngle(i * MathF.Tau / 72); float len = i % 18 == 0 ? 9 : i % 6 == 0 ? 5.5f : 3; l.Bar(mid + d * (r + 1), mid + d * (r + 1 + len), i % 18 == 0 ? 1.6f : 1, White.Alpha((i % 6 == 0 ? .95f : .5f) * a)); }
    }

    static readonly (float Orbit, string Far)[] steps = [(3.4f, "0.4"), (5.2f, "0.7"), (7.4f, "1"), (9.6f, "1.5"), (11.35f, "2.8"), (13.6f, "5.2"), (16.4f, "9.6"), (20.5f, "19"), (24f, "30")];
    int axis = -1; double axisSince; readonly List<(Vector2 At, string Far)> marksOut = [];
    /// <summary>A ruler from the Sun outwards with the distance of every orbit, where the Earth is at 1. It lies where the fewest planets, names and fleets are in its way, and moves only for a much better place.</summary>
    void Distances(Layer l)
    {
        const int ways = 48; var back = here.AffineInverse(); Vector2? Seen(float r, int way) { float a = way * MathF.Tau / ways; var p = back * (new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * r); return p.Z > -.1f ? null : lens.Screen(p); }
        float Cost(int way)
        {
            float sum = 0; Vector2 last = solar.SunAt; foreach (var (r, _) in steps) { if (Seen(r, way) is not { } p || !room.HasPoint(p)) { sum += r > 18 ? .25f : 1.5f; continue; } sum += 2 - Clearance(p, 24) - Clearance(p + new Vector2(16, -8), 14); if (p.DistanceTo(last) < 26) sum += .8f; last = p; foreach (var b in berths) if (b.Grow(8).HasPoint(p)) sum += 1; if (lids.Any(x => x.Now.HasPoint(p))) sum += 1; } return sum;
        }
        // Only a few places are tried in every frame. A new one fades in.
        bool anew = axis < 0; int best = axis; float least = anew ? 1e9f : Cost(axis) - 2; for (int i = anew ? 0 : (int)(Godot.Engine.GetProcessFrames() % 12); i < ways; i += anew ? 1 : 12) if (Cost(i) is var c && c < least) { least = c; best = i; }
        if (best != axis && (anew || !Flying)) { axis = best; axisSince = anew ? -1 : clock; } float on = MapGeo.Smooth(0, .5f, (float)(clock - axisSince));
        marksOut.Clear(); foreach (var (r, far) in steps) if (Seen(r, axis) is { } p && room.Grow(4).HasPoint(p)) marksOut.Add((p, far)); if (marksOut.Count < 2) return;
        Vector2 from = solar.SunAt, to = marksOut[^1].At, d = (to - from).Normalized(), n = new(-d.Y, d.X); to += d * 10; const int parts = 48; for (int i = 0; i < parts; i++) { Vector2 a = from.Lerp(to, i / (float)parts), b = from.Lerp(to, (i + 1f) / parts); l.Bar(a, b, 1, White.Alpha(.38f * on * Clearance((a + b) / 2, 16))); }
        foreach (var (at, far) in marksOut)
        {
            float a = on * Clearance(at, 16); l.Bar(at - n * 5, at + n * 5, 3.4f, Night.Alpha(.6f * a)); l.Bar(at - n * 5, at + n * 5, 1.4f, White.Alpha(.95f * a)); string s = far == marksOut[^1].Far ? far + " AU" : far; float w = Width(Ui.CondSemi, s, 14);
            // The number stands beside the ruler, on the side that is further right.
            var side = n.X < 0 ? -n : n; if (MathF.Abs(n.X) < .3f) side = new(0, -1); var mid = at + side * (12 + w / 2 * MathF.Abs(side.X)); l.Write(Ui.CondSemi, new(mid.X - w / 2, mid.Y + 5), s, 14, White.Alpha(.9f * on * MapGeo.Smooth(.1f, .5f, Clearance(mid, 8))), dark: 1);
        }
    }
}
