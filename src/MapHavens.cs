using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The home fleets of the Houses. Each lies over one world, and that decides who can let an Iron Rain fall there. On a globe it stands at the upper left edge with the sign of its House, in the Solar System beside its planet.
/// Luna has one more, all in white, for as long as the Praetorians hold the Citadel.
/// </summary>
public partial class MapStage
{
    const int Praetorians = -9;   // stands for the neutral home fleet, which belongs to no seat
    readonly List<int> havens = []; float moored = 1, posted = 1;   // the fleets, and the signposts to other worlds: they fall to 0 during a replay, when everything else has to step back and no button can be pressed

    /// <summary>Whose fleets lie over a world: the Praetorians, the player, the rivals.</summary>
    List<int> FleetsOver(World w)
    {
        havens.Clear(); if (View is not { } v || showcase) return havens; if (w == World.Luna && v.HomeFleet) havens.Add(Praetorians); if (v.Me.Orbit == w && v.Me.Alive) havens.Add(v.Seat); foreach (var r in v.Rivals) if (r.Alive && r.Orbit == w) havens.Add(r.Seat); return havens;
    }
    /// <summary>True for a fleet that is still on its way in the replay.</summary>
    bool Moving(int seat) => act is { What.Kind: HappeningKind.Fleet } a && a.What.Attacker == seat && a.What.Success && (!a.Film || !turned) || program.Any(p => p.What.Kind == HappeningKind.Fleet && p.What.Attacker == seat && p.What.Success);
    Paint HavenPaint(int who) => who == Praetorians ? Paint.Sovereign : OwnerPaint(who);
    Color HavenColor(int who) => who == Praetorians ? White : OwnerColor(who);

    /// <summary>The ships of a home fleet, the largest first. They follow the size of the House.</summary>
    ReadOnlySpan<ShipKind> HomeFleet(int who) => (who == Praetorians ? 8 : View!.Regions.Count(r => r.Owner == who)) switch
    {
        < 3 => [ShipKind.Destroyer, ShipKind.Corvette, ShipKind.Corvette], < 7 => [ShipKind.Dreadnought, ShipKind.Destroyer, ShipKind.Corvette, ShipKind.Corvette],
        < 13 => [ShipKind.Dreadnought, ShipKind.Dreadnought, ShipKind.Destroyer, ShipKind.Torchship, ShipKind.Corvette, ShipKind.Corvette], _ => [ShipKind.Moonbreaker, ShipKind.Dreadnought, ShipKind.Destroyer, ShipKind.Destroyer, ShipKind.Corvette, ShipKind.Corvette, ShipKind.Torchship],
    };
    static readonly Vector2[] wedge = [new(0, 0), new(-46, 19), new(44, 20), new(-26, -20), new(28, -21), new(-74, 4), new(72, -4)];

    /// <summary>Where the nth fleet over the world on the screen has its place on the canvas, and its size. Three or more stand smaller in a column along the edge of a globe, clear of the markers.</summary>
    (Vector2 At, float Size) Haven(int n, int of)
    {
        float r = DiscSize, k = lens.View.Y / 900;
        if (surface && of > 2)
        {
            float small = .64f * k, y = room.Position.Y + (36 + n * Math.Min(62, 250f / of)) * k, dy = y - Disc.Y, edge = Math.Abs(dy) < r ? Disc.X - MathF.Sqrt(r * r - dy * dy) : Disc.X - r * .3f;
            return (new(Math.Max(room.Position.X + 66 * k, Math.Min(edge - 62 * k, Disc.X - r * .72f)), y), small);
        }
        var at = Disc + Vector2.FromAngle(MapGeo.Rad(surface ? 211 : 217) + (n % 2 * 2 - 1) * ((n + 1) / 2) * Math.Clamp(80 * k / Math.Max(r, 1), .2f, .7f)) * (r * (surface ? 1.27f : 1.30f));
        return (at.Clamp(room.Position + new Vector2(86, 50) * k, room.End - new Vector2(86, 60) * k), k);
    }
    /// <summary>One squadron: its middle on the canvas, its depth, and the way it flies.</summary>
    void Squad(ReadOnlySpan<ShipKind> ships, Paint paint, Vector2 mid, float deep, float size, Vector3 ahead, float power, int seed)
    {
        for (int i = 0; i < ships.Length; i++)
        {
            float sway = (float)clock * .4f + seed * 2.3f + i * 1.9f; var off = wedge[i] + new Vector2(MathF.Sin(sway) * 1.4f, MathF.Cos(sway * .8f)); if (ahead.X < 0) off.X = -off.X;
            fleet!.Ship(ships[i], lens.At(mid + off * size, deep - i * .012f), ahead, new Vector3(0, .62f, .78f), Units(Pixels(ships[i]) * size, deep), paint, power, seed: Dice(seed, i));
        }
    }
    void Havens(float seen)
    {
        if (built is not { } w || Unrolled > .5f || zoom.X > 1.2) return; float s = seen * moored * MapGeo.Smooth(.5f, .1f, Unrolled) * MapGeo.Smooth(.5f, .1f, (float)zoom.X); if (s < .02f) return; var over = FleetsOver(w);
        for (int i = 0; i < over.Count; i++) if (!Moving(over[i])) { var (at, k) = Haven(i, over.Count); Squad(HomeFleet(over[i]), HavenPaint(over[i]), at, SatDepth - .1f, .92f * k * s, new Vector3(.93f, .13f, .34f), .4f, over[i] + 40); }
    }
    /// <summary>The sign of each House under its fleet.</summary>
    void DrawHavens(Layer l)
    {
        if (built is not { } w || Unrolled > .1f || zoom.X > .5) return; float a = moored * MapGeo.Smooth(.4f, .1f, (float)zoom.X); if (a < .02f) return; var over = FleetsOver(w); for (int i = 0; i < over.Count; i++) if (!Moving(over[i])) { var (at, k) = Haven(i, over.Count); Sign(l, over[i], at + new Vector2(0, 40) * k, (over.Count > 2 ? 13 : 11) * k, a); }
    }
    readonly List<Rect2> moorings = []; int column;   // from here on they are fleets that stand one below the other along the edge of the globe, from the highest to the lowest
    static readonly Comparer<Rect2> downwards = Comparer<Rect2>.Create((a, b) => a.Position.Y.CompareTo(b.Position.Y));
    /// <summary>Notes where the moons and the signs of the fleets stand, so that no mark and no button hides one.</summary>
    void MoorBoxes()
    {
        moorings.Clear(); column = 99; if (built is not { } w || showcase) return; foreach (var x in lids) if (x.Now.Size.X > 0) moorings.Add(x.Now); foreach (var a in aired) if (a.Size.Y > 0) moorings.Add(a); foreach (var s in sats) { float r = s.Unit * s.Extent * (s.Works != null ? 1.05f : 1.24f) * .95f; moorings.Add(new Rect2(s.At - new Vector2(r, r), new Vector2(r, r) * 2)); } if (Unrolled > .1f || zoom.X > .3) return; var over = FleetsOver(w); if (surface && over.Count > 1) column = moorings.Count; for (int i = 0; i < over.Count; i++) if (!Moving(over[i])) { var (at, k) = Haven(i, over.Count); moorings.Add(over.Count > 2 ? new Rect2(at + new Vector2(-46, 22) * k, new Vector2(92, 54) * k) : new Rect2(at + new Vector2(-80, -28) * k, new Vector2(160, 104) * k)); } if (column < moorings.Count) moorings.Sort(column, moorings.Count - column, downwards);
    }
    /// <summary>The sign of a fleet leads to a province of the same House below, because the orders against a fleet are given there. -1 without a sign at that point or a province.</summary>
    int FleetAt(Vector2 at)
    {
        if (built is not { } w || Unrolled > .1f || zoom.X > .4 || View is not { } v) return -1; var over = FleetsOver(w);
        for (int i = 0; i < over.Count; i++) if (Haven(i, over.Count) is var (dock, k) && at.DistanceTo(dock + new Vector2(0, 40) * k) < 22 * k) return v.Regions.Where(r => r.Owner == over[i] && Lore.Regions[r.Id].World == w).Select(r => r.Id).DefaultIfEmpty(-1).First();
        return -1;
    }
    /// <summary>The badge of a fleet between short wings: a triangle for a House, and for the Praetorians the pyramid of the Society in its circle. R is the radius of its charge.</summary>
    void Sign(Layer l, int who, Vector2 at, float r, float a)
    {
        at = Still(at); var c = HavenColor(who); bool society = who == Praetorians; float half = society ? r * 1.5f : r * 1.8f, high = society ? -r * .45f : -r * 1.05f, thick = Math.Max(1.5f, r * .17f), step = r * .52f;
        for (int pass = 0; pass < 2; pass++) for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 2; i++)
        {
            float y = high + i * step, from = society ? half : half - i * step * .577f, to = half + r * (2.1f - i * .9f), more = pass == 0 ? 1.3f : 0; l.Bar(at + new Vector2(side * (from - more), y), at + new Vector2(side * (to + more), y), thick + more * 2, pass == 0 ? Night.Alpha(.8f * a) : c.Alpha(a));
        }
        if (society) { l.Stamp("disc", at, r * 1.45f, Night.Alpha(a)); l.Stamp("disc", at, r * 1.28f, c.Alpha(a)); l.Stamp("disc", at, r * 1.12f, Night.Alpha(a)); l.Tri(at + new Vector2(0, r * .12f), -r * .78f, c.Alpha(a)); return; }
        float tri = r * 2.1f - 2; l.Tri(at, tri, Night.Alpha(.92f * a), 2.6f); l.Tri(at, tri, White.Alpha(a), 1.1f); l.Tri(at, tri, c.Alpha(a)); Charge(l, HouseOf(who), at, tri, a);
    }
    /// <summary>Which corner of its planet the fleets of the Solar System view keep to: 0 to 3 for left and right, above and below, 4 and 5 for higher up, 6 and 7 for further down, 8 and 9 for level with it, 10 to 15 for beside its name with the row of provinces, from the planet downwards, from there upwards and from the name downwards, 16 to 19 for above and below that name.</summary>
    readonly Dictionary<World, int> corner = []; readonly List<Rect2> berths = []; readonly List<(Vector2 From, Vector2 To)> cables = [];
    Vector2 Berth(MapSolar.Planet p, int n, int way) => way > 15 ? new Vector2(NameOf(p).GetCenter().X + 16 - (way & 1) * 32, way < 18 ? NameOf(p).Position.Y - 20 - n * 31 : NameOf(p).End.Y + 20 + n * 31) : way > 9 ? p.Screen + new Vector2(((way & 1) * 2 - 1) * Math.Max(p.Px * (p.World == World.Saturn ? 2.2f : 1.05f) + 84, Math.Max(NameOf(p).End.X - p.Screen.X, p.Screen.X - NameOf(p).Position.X) + 48), way > 13 ? p.Px * .62f + 26 + n * 31 : (way < 12 ? 1 : -1) * (n * 31 - p.Px * .3f)) : way > 7 ? p.Screen + new Vector2(((way & 1) * 2 - 1) * (p.Px * (p.World == World.Saturn ? 2.2f : 1.05f) + 84), (n % 2 * 2 - 1) * ((n + 1) / 2) * 31) : p.Screen + new Vector2(((way & 1) * 2 - 1) * (p.Px * (p.World == World.Saturn ? 1.9f : .80f) + 28 + n % 2 * 8), (way is 2 or 3 or 6 or 7 ? 1 : -1) * (p.Px * .62f + (way > 3 ? 40 : 12) + n * 31));
    Rect2 NameOf(MapSolar.Planet p) { foreach (var x in names) if (x.Planet == p) return x.Box; return new Rect2(p.Screen, Vector2.Zero); }
    /// <summary>The room of one fleet there, with its badge.</summary>
    Rect2 BerthBox(MapSolar.Planet p, int n, int way) => new(Berth(p, n, way) + new Vector2((way & 1) * 32 - 70, -17), new(108, 32));
    /// <summary>The corner where a fleet hides the least of the names, the other planets and the Sun. It changes only for a much better one.</summary>
    int Corner(MapSolar.Planet p, int fleets)
    {
        int last = corner.GetValueOrDefault(p.World!.Value, -1), best = 0; float least = 1e9f;
        for (int way = 0; way < 20; way++)
        {
            float cost = (way > 9 ? way * 15 : way > 7 ? 90 : way * 60) - (way == last && ink > 0 ? turning ? 9000 : 100 : 0); for (int n = 0; n < fleets; n++)
            {
                var box = BerthBox(p, n, way); foreach (var b in berths) cost += box.Intersection(b).Area * 4; cost += Lost(box) * box.Area * 8; foreach (var x in names) cost += box.Grow(6).Intersection(x.Box).Area * 6; cost += Cover(solar.SunAt, solar.SunPx) * 4; foreach (var q in solar.Planets) if (q != p) cost += Cover(q.Screen, q.Px * 1.1f + (way > 15 ? 16 : 0)) * 6; if (way > 15) cost += Cover(p.Screen, p.Px) * 6;   // without a line it must not even come near another planet
                foreach (var s in sights) if (s.Px > 0) cost += Cover(s.At + new Vector2(0, 14), 36) * 3; float Cover(Vector2 c, float r) { if (!box.Intersects(new Rect2(c - new Vector2(r, r), new(2 * r, 2 * r)))) return 0; int hit = 0; for (int i = 0; i < 24; i++) if (c.DistanceTo(box.Position + new Vector2(i % 8 + .5f, i / 8 + .5f) * box.Size / new Vector2(8, 3)) < r) hit++; return hit * box.Area / 12; }
            }
            if (cost < least && Tangled(p, fleets, way)) cost += 4000; if (cost < least) (least, best) = (cost, way);
        }
        return corner[p.World.Value] = best;
    }
    /// <summary>True where the line to the fleets would run through a fleet, a name or a planet that has nothing to do with them, or where they would lie on the line of another world: then a fleet seems to be where it is not.</summary>
    bool Tangled(MapSolar.Planet p, int fleets, int way)
    {
        for (int n = 0; n < fleets; n++) { var box = BerthBox(p, n, way); foreach (var c in cables) if (Cuts(c, box)) return true; } if (way > 15 || Cable(p, fleets, way) is not { } mine) return false;
        foreach (var b in berths) if (Cuts(mine, b)) return true; if (elsewhere) foreach (var x in names) if (Cuts(mine, x.Box)) return true; foreach (var q in solar.Planets) if (q != p && Geometry2D.GetClosestPointToSegment(q.Screen, mine.From, mine.To).DistanceTo(q.Screen) < q.Px * 1.04f) return true; return false;
        static bool Cuts((Vector2 From, Vector2 To) c, Rect2 box) { for (int i = 0; i <= 24; i++) if (box.HasPoint(c.From.Lerp(c.To, i / 24f))) return true; return false; }
    }
    readonly Dictionary<World, (Vector2 Slip, float Seen)> lying = [];
    void FarHavens(float dt)
    {
        lying.Clear(); berths.Clear(); cables.Clear(); foreach (var p in solar.Planets)
        {
            if (p.World is not { } w || !Open(w)) continue; var over = FleetsOver(w); if (over.Count == 0) continue; int way = Corner(p, over.Count); if (way < 16 && Cable(p, over.Count, way) is { } cable) cables.Add(cable); float seen = 0; for (int i = 0; i < over.Count; i++) { var box = BerthBox(p, i, way); berths.Add(box); seen += MapGeo.Smooth(.2f, .7f, 1 - Lost(box)) / over.Count; }
            var slip = Slip(100 + (int)w, way * 8 + nameSide.GetValueOrDefault(p), Berth(p, 0, way) - p.Screen, dt); if (seen == 0) continue; lying[w] = (slip, seen); for (int i = 0; i < over.Count; i++)
            {
                if (Moving(over[i])) continue; var ships = HomeFleet(over[i]); Squad(ships[..Math.Min(ships.Length, 4)], HavenPaint(over[i]), Berth(p, i, way) + slip, 11.5f, .50f * ink * seen, new Vector3(.93f, .16f, .30f), .4f, over[i] + 40);
            }
        }
    }
    /// <summary>Where the line from a planet to its fleets runs. It begins behind the name of the planet if that lies on the way. Null when they lie so near that it needs none.</summary>
    (Vector2 From, Vector2 To)? Cable(MapSolar.Planet p, int fleets, int way, Vector2 slip = default)
    {
        Rect2 all = default; for (int i = 0; i < fleets; i++) { var box = BerthBox(p, i, way); all = i == 0 ? box : all.Merge(box); } all.Position += slip;
        var to = p.Screen.Clamp(all.Position, all.End); var d = to - p.Screen; float from = p.Px * (p.World == World.Saturn ? 1.6f : 1.04f) + 4; if (d.Length() < from + 8) return null; var start = p.Screen + d.Normalized() * from; if (!elsewhere) return (start, to);
        for (int i = 1; i <= 24; i++) if (NameOf(p).Grow(4).HasPoint(p.Screen.Lerp(to, i / 24f))) start = p.Screen.Lerp(to, Math.Min(i + 1, 24) / 24f); return start.DistanceTo(to) < 24 && start.DistanceTo(p.Screen) > from + 1 ? null : (start, to);
    }
    /// <summary>A fine line from a planet to its fleets, because other worlds may lie just as near to them.</summary>
    void Moor(Layer l, MapSolar.Planet p, int fleets, int way, Vector2 slip)
    {
        if (Cable(p, fleets, way, slip) is not var (from, to)) return; if (way < 16) { l.Bar(from, to, 2.6f, Night.Alpha(.5f)); l.Bar(from, to, 1, White.Alpha(.6f)); l.Stamp("disc", from, 2.2f, White.Alpha(.9f)); }   // over its own name nobody has to ask whose fleets they are
        for (int i = 1; i < fleets; i++) if (way is < 8 or > 9) l.Bar(Badge(p, i - 1, way) + slip, Badge(p, i, way) + slip, 1, White.Alpha(.6f));   // those that lie together hang on one line
    }
    Vector2 Badge(MapSolar.Planet p, int n, int way) => Berth(p, n, way) + new Vector2((way & 1) * 92 - 46, 3);
    void DrawFarHavens(Layer l)
    {
        foreach (var p in solar.Planets) if (p.World is { } w && lying.TryGetValue(w, out var at))
        {
            var over = FleetsOver(w); int way = corner.GetValueOrDefault(w); var from = l.Here; if (!over.All(Moving)) Moor(l, p, over.Count, way, at.Slip); for (int i = 0; i < over.Count; i++) if (!Moving(over[i])) Sign(l, over[i], Badge(p, i, way) + at.Slip, 7.5f, 1); if (at.Seen < 1) l.Fade(from, at.Seen);
        }
    }
}
