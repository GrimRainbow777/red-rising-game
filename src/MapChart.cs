using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What is written over the Solar System, like the chart at the front of the books: the names of the worlds, who holds how much of each, and how far every orbit is from the Sun.</summary>
public partial class MapStage
{
    /// <summary>The name of a planet with the row of its provinces, and where they stand.</summary>
    readonly record struct Caption(MapSolar.Planet Planet, Rect2 Box, int Provinces);
    readonly List<Caption> names = []; readonly Dictionary<MapSolar.Planet, int> nameSide = []; const float Peg = 13, Between = 4; const int Star = 19;
    /// <summary>The owners of the provinces of every world, the player first, then whoever holds the most. Minor Houses and the Rising come last.</summary>
    readonly Dictionary<World, int[]> holders = [];
    int[] Holders(World w)
    {
        if (holders.TryGetValue(w, out var all)) return all; all = [.. View!.Regions.Where(r => Lore.Regions[r.Id].World == w).Select(r => OwnerOf(r.Id)).GroupBy(o => o).OrderBy(g => g.Key == View.Seat ? 0 : g.Key == Region.Minor ? 3 : g.Key == Region.Rebels ? 2 : 1).ThenByDescending(g => g.Count()).ThenBy(g => g.Key).SelectMany(g => g)]; return holders[w] = all;
    }
    static float Wide(int[] who) { float w = who.Length * Peg; for (int i = 1; i < who.Length; i++) if (who[i] != who[i - 1]) w += Between; return w; }

    /// <summary>Puts every name below its planet, or on another side when something is in the way there.</summary>
    void PlaceNames()
    {
        names.Clear(); if (showcase) return;
        foreach (var p in solar.Planets.OrderBy(p => p.World == null))
        {
            var who = p.World is { } w && Open(w) && View != null ? Holders(w) : []; int n = who.Length; float wide = Math.Max(Width(p.World == null ? Ui.Head : Ui.Title, p.Name, p.World == null ? 14 : Star), n > 0 ? Wide(who) + (Lore.Regions[View!.Throne].World == p.World ? 48 : 0) : 0) + 10, high = n > 0 ? 45 : 24;
            float side = p.Px * (p.World == World.Saturn ? 2.2f : 1.05f) + 10, up = p.Px * (p.World == World.Saturn ? 1.2f : 1.02f) + 7; int best = 0, last = nameSide.GetValueOrDefault(p, -1); float least = 1e9f; Rect2 spot = default;
            for (int way = 0; way < 4; way++)
            {
                var at = p.Screen + way switch { 0 => new Vector2(-wide / 2, up), 1 => new(-wide / 2, -up - high), 2 => new(side, -high / 2), _ => new(-side - wide, -high / 2) }; var box = new Rect2(at, wide, high);
                float cost = way * 120 - (way == last ? 400 : 0) + (box.Area - box.Intersection(room).Area) * 2 + Cover(solar.SunAt, solar.SunPx * 1.05f); foreach (var x in names) cost += box.Grow(6).Intersection(x.Box).Area * 2; foreach (var q in solar.Planets) if (q != p) cost += Cover(q.Screen, q.Px * (q.World == World.Saturn ? 1.6f : 1.1f));
                if (cost < least) { least = cost; best = way; spot = box; }
                float Cover(Vector2 c, float r) => box.Intersection(new Rect2(c - new Vector2(r, r), new(2 * r, 2 * r))).Area * 2;
            }
            nameSide[p] = best; if (n > 0 || room.Grow(6).Encloses(spot)) names.Add(new(p, spot, n));   // no half names beside the panels
        }
    }

    void DrawSystem(Layer l)
    {
        zones.Clear(); if (showcase) return; Distances(l);
        foreach (var (p, box, n) in names)
        {
            float mid = box.GetCenter().X; if (p.World is not { } w) { Words(l, Ui.Head, new(mid, box.Position.Y + 16), p.Name, 14, White.Alpha(.5f), .6f); continue; }
            bool open = Open(w), hot = hover.World == w || hinted == w; if (hot) Dial(l, p.Screen, p.Px * (w == World.Saturn ? 1.75f : 1.16f) + 6, p.Hover);
            Words(l, Ui.Title, new(mid, box.Position.Y + 19), p.Name, Star, open ? hot ? Colors.White : White : White.Alpha(.42f)); zones.Add((box, new(-1, w))); if (n == 0) continue;
            var who = Holders(w); float wide = Wide(who), x = mid - wide / 2 + Peg / 2, y = box.Position.Y + 34;
            for (int i = 0; i < n; i++) { if (i > 0 && who[i] != who[i - 1]) x += Between; Share(l, new(x, y), who[i]); x += Peg; }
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
    static void Dial(Layer l, Vector2 mid, float r, float a)
    {
        l.Arc(mid, r, 3.6f, Night.Alpha(.45f * a)); l.Arc(mid, r, 1.2f, White.Alpha(.9f * a));
        for (int i = 0; i < 72; i++) { var d = Vector2.FromAngle(i * MathF.Tau / 72); float len = i % 18 == 0 ? 9 : i % 6 == 0 ? 5.5f : 3; l.Bar(mid + d * (r + 1), mid + d * (r + 1 + len), i % 18 == 0 ? 1.6f : 1, White.Alpha((i % 6 == 0 ? .95f : .5f) * a)); }
    }

    static readonly (float Orbit, string Far)[] steps = [(3.4f, "0.4"), (5.2f, "0.7"), (7.4f, "1"), (9.6f, "1.5"), (11.35f, "2.8"), (13.6f, "5.2"), (16.4f, "9.6"), (20.5f, "19"), (24f, "30")];
    /// <summary>The distance of every orbit from the Sun, written along one line of sight from it. The Earth is at 1.</summary>
    void Distances(Layer l)
    {
        const float angle = 108 * MathF.PI / 180; var back = here.AffineInverse(); foreach (var (orbit, far) in steps)
        {
            var seen = back * (new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * orbit); if (seen.Z > -.1f) continue; var at = lens.Screen(seen); float a = Clearance(at, 26); if (a < .05f) continue; string s = orbit == 3.4f ? far + " AU" : far;
            l.Stamp("disc", at, 3.4f, Night.Alpha(.8f * a)); l.Stamp("disc", at, 1.9f, White.Alpha(.9f * a)); l.Write(Ui.CondSemi, at + new Vector2(7, -5), s, 14, White.Alpha(.62f * a), dark: .8f);
        }
    }
}
