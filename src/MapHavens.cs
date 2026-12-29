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
    readonly List<int> havens = []; float moored = 1;   // falls to 0 during a replay, when everything else has to step back

    /// <summary>Whose fleets lie over a world: the Praetorians, the player, the rivals.</summary>
    List<int> FleetsOver(World w)
    {
        havens.Clear(); if (View is not { } v || showcase) return havens; if (w == World.Luna && v.HomeFleet) havens.Add(Praetorians); if (v.Me.Orbit == w && v.Me.Alive) havens.Add(v.Seat); foreach (var r in v.Rivals) if (r.Alive && r.Orbit == w) havens.Add(r.Seat); return havens;
    }
    /// <summary>True for a fleet that is still on its way in the replay.</summary>
    bool Moving(int seat) => act is { What.Kind: HappeningKind.Fleet } a && a.What.Attacker == seat && a.What.Success && (!a.Film || !turned) || program.Any(p => p.What.Kind == HappeningKind.Fleet && p.What.Attacker == seat && p.What.Success);
    Paint HavenPaint(int who) => who == Praetorians ? Paint.Sovereign : OwnerPaint(who);
    Color HavenColor(int who) => who == Praetorians ? new Color("e9ebf4") : OwnerColor(who);

    /// <summary>The ships of a home fleet, the largest first. They follow the size of the House.</summary>
    ReadOnlySpan<ShipKind> HomeFleet(int who) => (who == Praetorians ? 8 : View!.Regions.Count(r => r.Owner == who)) switch
    {
        < 3 => [ShipKind.Destroyer, ShipKind.Corvette, ShipKind.Corvette], < 7 => [ShipKind.Dreadnought, ShipKind.Destroyer, ShipKind.Corvette, ShipKind.Corvette],
        < 13 => [ShipKind.Dreadnought, ShipKind.Dreadnought, ShipKind.Destroyer, ShipKind.Torchship, ShipKind.Corvette, ShipKind.Corvette], _ => [ShipKind.Moonbreaker, ShipKind.Dreadnought, ShipKind.Destroyer, ShipKind.Destroyer, ShipKind.Corvette, ShipKind.Corvette, ShipKind.Torchship],
    };
    static readonly Vector2[] wedge = [new(0, 0), new(-46, 19), new(44, 20), new(-26, -20), new(28, -21), new(-74, 4), new(72, -4)];

    /// <summary>Where the nth fleet over the world on the screen has its place on the canvas.</summary>
    Vector2 Haven(int n)
    {
        float r = DiscSize, k = lens.View.Y / 900; var at = Disc + Vector2.FromAngle(MapGeo.Rad(surface ? 211 : 217) + (n % 2 * 2 - 1) * ((n + 1) / 2) * Math.Clamp(80 * k / Math.Max(r, 1), .2f, .7f)) * (r * (surface ? 1.27f : 1.30f));
        return at.Clamp(room.Position + new Vector2(86, 50) * k, room.End - new Vector2(86, 60) * k);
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
        if (built is not { } w || Unrolled > .5f || zoom.X > 1.2) return; float k = lens.View.Y / 900 * .92f, s = seen * moored * MapGeo.Smooth(.5f, .1f, Unrolled) * MapGeo.Smooth(.5f, .1f, (float)zoom.X); if (s < .02f) return; var over = FleetsOver(w);
        for (int i = 0; i < over.Count; i++) if (!Moving(over[i])) Squad(HomeFleet(over[i]), HavenPaint(over[i]), Haven(i), SatDepth - .1f, k * s, new Vector3(.93f, .13f, .34f), .4f, over[i] + 40);
    }
    /// <summary>The sign of each House under its fleet.</summary>
    void DrawHavens(Layer l)
    {
        if (built is not { } w || Unrolled > .1f || zoom.X > .5) return; float k = lens.View.Y / 900, a = moored * MapGeo.Smooth(.4f, .1f, (float)zoom.X); if (a < .02f) return; var over = FleetsOver(w); for (int i = 0; i < over.Count; i++) if (!Moving(over[i])) Sign(l, over[i], Haven(i) + new Vector2(0, 40) * k, 11 * k, a);
    }
    void Sign(Layer l, int who, Vector2 at, float r, float a)
    {
        var c = HavenColor(who); l.Pill(new Rect2(at - new Vector2(r * 3.1f, 1.6f), new(r * 6.2f, 3.2f)), c.Alpha(.85f * a)); l.Stamp("disc", at, r * 1.35f, Night.Alpha(a)); l.Stamp("disc", at, r * 1.18f, c.Alpha(a)); if (who == Praetorians) l.Stamp("claim", at, r * .78f, Night.Alpha(a)); else l.Stamp(MapSheet.Crest(HouseOf(who)), at, r * .86f, Ui.Charge(HouseOf(who)).Alpha(a));
    }
    /// <summary>Which corner of its planet the fleets of the Solar System view keep to: 0 to 3 for left and right, above and below.</summary>
    readonly Dictionary<World, int> corner = [];
    static Vector2 Berth(MapSolar.Planet p, int n, int way) => p.Screen + new Vector2(((way & 1) * 2 - 1) * (p.Px * (p.World == World.Saturn ? 1.9f : .80f) + 28 + n % 2 * 8), (way < 2 ? -1 : 1) * (p.Px * .62f + 12 + n * 31));
    /// <summary>The corner where a fleet hides the least of the names, the other planets and the Sun. It changes only for a much better one.</summary>
    int Corner(MapSolar.Planet p, int fleets)
    {
        int last = corner.GetValueOrDefault(p.World!.Value, -1), best = 0; float least = 1e9f;
        for (int way = 0; way < 4; way++)
        {
            float cost = way * 60 - (way == last ? 300 : 0); for (int n = 0; n < fleets; n++)
            {
                var box = new Rect2(Berth(p, n, way) + new Vector2((way & 1) * 24 - 62, -17), new(100, 32)); cost += (box.Area - box.Intersection(room).Area) * 2; foreach (var x in names) cost += box.Grow(6).Intersection(x.Box).Area * 6; cost += Cover(solar.SunAt, solar.SunPx); foreach (var q in solar.Planets) if (q != p) cost += Cover(q.Screen, q.Px);
                foreach (var s in sights) if (s.Px > 0) cost += Cover(s.At + new Vector2(0, 14), 30); float Cover(Vector2 c, float r) => box.Intersection(new Rect2(c - new Vector2(r, r), new(2 * r, 2 * r))).Area * 2;
            }
            if (cost < least) (least, best) = (cost, way);
        }
        return corner[p.World.Value] = best;
    }
    void FarHavens()
    {
        foreach (var p in solar.Planets)
        {
            if (p.World is not { } w || !Open(w)) continue; var over = FleetsOver(w); if (over.Count == 0) continue; int way = Corner(p, over.Count); for (int i = 0; i < over.Count; i++) { if (Moving(over[i])) continue; var ships = HomeFleet(over[i]); Squad(ships[..Math.Min(ships.Length, 4)], HavenPaint(over[i]), Berth(p, i, way), 11.5f, .50f * ink, new Vector3(.93f, .16f, .30f), .4f, over[i] + 40); }
        }
    }
    void DrawFarHavens(Layer l) { foreach (var p in solar.Planets) if (p.World is { } w && Open(w)) { var over = FleetsOver(w); int way = corner.GetValueOrDefault(w); for (int i = 0; i < over.Count; i++) if (!Moving(over[i])) Sign(l, over[i], Berth(p, i, way) + new Vector2((way & 1) * 92 - 46, 3), 7.5f, 1); } }
}
