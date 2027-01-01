using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Ships on the map: warships in orbit over the provinces where a House keeps legions, squadrons that wait for a planned march, and the quiet traffic between towns, moons and worlds.
/// They are placed from canvas points and depths, so they keep their size on the screen and their distance to markers. Everything on top of the map covers them, and none of them can be clicked.
/// </summary>
public partial class MapStage
{
    Fleet? fleet; float calm = 1;   // calm falls to 0 while a battle is shown, when everything else has to step back
    /// <summary>Planned marches to other worlds and planned Iron Rains, noted while their arrows are drawn: the way on the canvas, the legions and whether it is an Iron Rain.</summary>
    readonly List<(Vector2[] Way, int Legions, bool Rain)> sailing = [];
    void Sail(ReadOnlySpan<Vector2> along, int legions, bool rain) => sailing.Add((along.ToArray(), legions, rain));

    /// <summary>How the ships of a House are painted. House Lune leads the Sovereign's fleet, all in white, for as long as it holds the seat.</summary>
    Paint OwnerPaint(int owner) => owner switch
    {
        Region.Minor => Paint.Minor, Region.Rebels => Paint.Rising,
        _ => View is not { } v || (owner == v.Seat ? v.Me.Id : v.Rival(owner)?.Id) is not { } h ? Paint.Minor : h == HouseId.Lune && OwnerOf(v.Throne) == owner ? Paint.Sovereign : Ships.Of(h),
    };
    /// <summary>The length of a number of canvas pixels at a depth.</summary>
    float Units(float px, float depth) => px * depth / lens.Focal;
    /// <summary>How deep a place on the ground lies for the camera, in radii of the world.</summary>
    float Deep(Vector3 ground) => -Seen(ground).Z / ballSize;
    static float Dice(int a, int b = 0) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffffff) / 16777216f; }

    /// <summary>Draws all ships of this frame. Called once the picture of the world stands.</summary>
    void ShowFleet(float dt)
    {
        if (fleet == null) { if (showcase) return; space.AddChild(fleet = new Fleet()); }
        bool there = face != null && face == built; float unit = there ? ballSize : 1;
        // Before a world, lengths and depths are counted in its radii.
        fleet.Transform = here.ScaledLocal(Vector3.One * unit); fleet.Clear(); fleet.Focal = lens.Focal; bool quiet = act != null && arrived && act.Placed && !act.Film && act.What.Kind is HappeningKind.Battle or HappeningKind.IronRain; calm = MapGeo.Damp(calm, quiet ? 0 : 1, 6, dt); float moor = Playing && act?.What.Kind != HappeningKind.Fleet ? 0 : 1; Step(ref moored, moor); Step(ref posted, Playing ? 0 : 1); void Step(ref float a, float to) { if (a != to) { a = Math.Abs(a - to) < .02f ? to : MapGeo.Damp(a, to, 6, dt); dirty = true; } }
        if (!showcase && View != null && ink > 0)
        {
            if (there)
            {
                fleet.Shine(MapGeo.Sun, MapArt.Of(built!.Value).Air.Darkened(.35f), surface ? new Vector3(0, 0, -1) : Vector3.Down); Fountains(); if (calm > .01f) { float seen = calm * ink; Standing(seen); Havens(seen); Traffic(seen); Squadrons(seen); } ShowBattle();
            }
            else if (face == null) { fleet.Shine(MapGeo.Sun, Colors.Black, Vector3.Down); Highways(); FarHavens(dt); Squadrons(ink); }
        }
        fleet.Send();
    }

    // ------------------------------------------------------------ warships over their provinces

    /// <summary>The ships that stand for a number of legions, the largest first: a patrol is a corvette, a great army comes with dreadnoughts. Where nobody knows the number, one ship keeps watch.</summary>
    static ReadOnlySpan<ShipKind> Squadron(int? legions, bool flagship = false) => flagship ? [ShipKind.Moonbreaker, ShipKind.Destroyer, ShipKind.Destroyer, ShipKind.Corvette, ShipKind.Corvette, ShipKind.Corvette] : legions switch
    {
        null => [ShipKind.Torchship], 0 => [], < 3 => [ShipKind.Corvette], < 5 => [ShipKind.Torchship, ShipKind.Corvette], < 8 => [ShipKind.Destroyer, ShipKind.Corvette, ShipKind.Corvette], < 13 => [ShipKind.Destroyer, ShipKind.Destroyer, ShipKind.Torchship, ShipKind.Corvette],
        < 20 => [ShipKind.Dreadnought, ShipKind.Destroyer, ShipKind.Corvette, ShipKind.Corvette], _ => [ShipKind.Dreadnought, ShipKind.Destroyer, ShipKind.Destroyer, ShipKind.Torchship, ShipKind.Corvette, ShipKind.Corvette],
    };
    /// <summary>The one province where a moonBreaker lies: the largest army of the match, once it is a truly great one.</summary>
    int Flagship() { int best = -1, most = 27; foreach (var r in View!.Regions) if (r.Owner >= 0 && r.Troops is { } n && n > most) (best, most) = (r.Id, n); return best; }
    /// <summary>Length on the screen in pixels, less different than in truth, so that the small ones can still be seen.</summary>
    static float Pixels(ShipKind k) => k switch { ShipKind.Moonbreaker => 124, ShipKind.Dreadnought => 90, ShipKind.Destroyer => 56, ShipKind.Torchship => 38, ShipKind.Corvette => 27, ShipKind.Hauler => 24, ShipKind.Yacht => 17, ShipKind.Shuttle or ShipKind.Racer => 11, _ => 9 };
    static readonly Vector2[] echelon = [new(0, 0), new(-42, -19), new(42, -21), new(-8, -36), new(62, -2), new(-66, -4)];

    void Standing(float seen)
    {
        float k = MathF.Exp((float)zoom.X * .85f) * (surface ? 1 - .3f * MapGeo.Ease(Unrolled) : 1); int great = Flagship();   // smaller on the flat map, where all provinces are in sight
        foreach (var m in marks)
        {
            var v = View!.Regions[m.Region]; int owner = OwnerOf(m.Region); if (owner < 0 || m.Vis < .05f) continue; var ships = Squadron(was.ContainsKey(m.Region) ? null : v.Troops, m.Region == great); var paint = OwnerPaint(owner); float s = m.Vis * seen * (m.Fixed ? 1 : Underneath(m.Region)); if (s < .02f) continue;
            if (m.Fixed)
            {
                // Around a moon or station they patrol on a slanted orbit, and pass behind it.
                if (sats.Find(x => x.Region == m.Region) is not { } moon || moon.Pop < .5f) continue; float R = moon.Works != null ? 1.10f * moon.Extent : 1.50f, slant = m.Region == Dockyards ? -.30f : .22f + .1f * (m.Region % 3), depth = SatDepth;
                for (int i = 0; i < ships.Length; i++)
                {
                    float a = (float)(clock * (.045 + .008 * (m.Region % 3))) + m.Region * 1.3f - i * .34f - (i > 2 ? 1.6f : 0); var (sin, cos) = MathF.SinCos(a); var flat = new Vector3(cos, sin * .30f, sin * .95f); var go = new Vector3(-sin, cos * .30f, cos * .95f); var turned = new Basis(Vector3.Back, slant); flat = turned * flat; go = turned * go;
                    float px = Pixels(ships[i]) * .66f * Math.Clamp(moon.Unit * moon.Extent / 110, .9f, 1.5f); fleet!.Ship(ships[i], lens.At(moon.At, depth) + flat * Units(moon.Unit * R, depth), go, Vector3.Up, Units(px * s, depth), paint, .45f, seed: Dice(m.Region, i));
                }
                continue;
            }
            // Over a province they hold their place above its marker, a little closer to the player than the ground.
            var info = Lore.Regions[m.Region]; turn.Place(MapGeo.Rad(info.Lat), Meridian(info), 0, out var ground, out _); float far = Deep(ground), deep = Math.Max(far - .10f, 1.2f), roof = m.Top + 13 + 10 * k;
            for (int i = 0; i < ships.Length; i++)
            {
                float sway = (float)(clock * .35) + m.Region * 2.1f + i * 1.7f; var at = m.At + new Vector2(-3, -roof) * Size01(m) + (echelon[i] + new Vector2(MathF.Sin(sway) * 1.6f, MathF.Cos(sway * .8f) * 1.1f)) * k; var ahead = new Vector3(.93f, .20f, .30f); if (m.Region % 2 == 1) ahead.X = -ahead.X;
                // Their shade on the ground lifts them off the busy land below.
                float px = Pixels(ships[i]) * k; var shade = at + new Vector2(4, 11) * k; var half = new Vector2(ahead.X, -ahead.Y) * px * .36f; fleet!.Light(Fleet.Glow.Beam, lens.At(shade - half, deep + .06f), lens.At(shade + half, deep + .06f), Units(px * .17f, deep), new Color(0, 0, 0, .62f * s));
                fleet.Ship(ships[i], lens.At(at, deep - i * .02f), ahead, new Vector3(0, .45f, .90f), Units(px * s, deep), paint, .45f, seed: Dice(m.Region, i));
            }
        }
    }
    /// <summary>While the replay hangs a sign over a province, its own ships make room for it: both have the same place above the mark. 0 while the sign is there.</summary>
    float Underneath(int region) => act is { Film: false, What.Kind: HappeningKind.Uprising or HappeningKind.Claimed or HappeningKind.Base or >= HappeningKind.Triumph } && arrived && act.What.Region == region && act.What.Mood != Uprising.Raid ? 1 - MapGeo.Smooth(0, .25f, actTime) * MapGeo.Smooth(act.Length, act.Length - .3f, actTime) : 1;
    const float SatDepth = 2.3f;

    // ------------------------------------------------------------ traffic

    const Paint Civil = Paint.Civil, Trade = Paint.Trade;

    void Traffic(float seen)
    {
        foreach (var s in sats)
        {
            if (s.Pop < 1) continue; var info = Lore.Regions[s.Region]; float R = s.Unit * s.Extent; int seed = s.Region * 97; bool dock = s.Works != null;
            // Small craft around the docks: they come out, fly a wide curve and dock again somewhere else.
            for (int i = 0; i < (dock ? 7 : 3) / (Settings.LowGraphics ? 2 : 1); i++)
            {
                double beat = clock / (11 + 5 * Dice(seed, i)) + Dice(seed, i + 40); int round = seed + i * 13 + (int)beat * 7; float u = (float)(beat % 1), a = Dice(round) * MathF.Tau, b = a + 1.2f + 2.2f * Dice(round, 1), r0 = dock ? .62f : .98f, r1 = (dock ? .95f : 1.35f) + .25f * Dice(round, 2); if (s.Region == Dockyards) { r0 = .80f; r1 = 1.08f; }
                Vector3 On(float t) { float c = a + (b - a) * t, r = Mathf.Lerp(r0, r1, MathF.Sin(MathF.PI * t)); return new Vector3(MathF.Cos(c), MathF.Sin(c) * .42f + .12f * MathF.Sin(MathF.PI * t) * (i % 2 * 2 - 1), .45f + .5f * MathF.Sin(MathF.PI * t)) * r; }
                var p = On(u); var q = On(Math.Min(u + .01f, 1.01f)); float px = (i % 3 == 0 ? 20 : 12) * Math.Clamp(R / 100, .8f, 1.6f) * Ends(u) * seen, deep = SatDepth; var craft = i % 3 == 0 ? ShipKind.Hauler : i == 2 || i == 4 ? ShipKind.Yacht : i == 5 ? ShipKind.Racer : ShipKind.Shuttle; fleet!.Ship(craft, lens.At(s.At, deep) + p * Units(R, deep), q - p, new Vector3(0, .9f, .5f), Units(px, deep), craft switch { ShipKind.Hauler => Trade, ShipKind.Yacht => Paint.Pearl, ShipKind.Racer => Paint.Crimson, _ => Civil }, 1);
            }
            // Between moons the haulers follow the lanes on the map.
            foreach (int other in info.Links)
            {
                if (other < s.Region || other >= View!.Regions.Count || Lore.Regions[other].World != info.World || !Lore.Regions[other].Satellite) continue; int n = Path(s.Region, other, 0, 0); if (n == 0) continue;
                for (int i = 0; i < 2; i++)
                {
                    float u = (float)((clock / 34 + i * .47 + Dice(other, s.Region)) % 1); bool home = i == 1; float t = home ? 1 - u : u; var p = Along(way.AsSpan(0, n), t); var q = Along(way.AsSpan(0, n), t + (home ? -.02f : .02f)); if (p.DistanceTo(way[0]) < gapA || p.DistanceTo(way[n - 1]) < gapB) continue; float vis = InOpen(p);
                    var fly = (q - p).Normalized(); fleet!.Ship(i == 0 ? ShipKind.Hauler : ShipKind.Torchship, lens.At(p, SatDepth + .1f), new Vector3(fly.X, -fly.Y, .25f), new Vector3(0, .75f, .65f), Units((i == 0 ? 32 : 28) * vis * seen, SatDepth), i == 0 ? Trade : Civil, .9f);
                }
            }
            // One long-distance hauler comes in or leaves for another world.
            if (info.Links.Any(l => l < View!.Regions.Count && Lore.Regions[l].World != info.World))
            {
                double beat = clock / 19 + Dice(seed, 9); float u = (float)(beat % 1); bool leaving = (int)beat % 2 == 0; float t = leaving ? u : 1 - u, e = t * t; var away = (s.At - Disc).Normalized() + new Vector2(0, -.55f); away = away.Normalized().Rotated((Dice(seed, (int)beat) - .5f) * .9f);
                float deep = SatDepth + 5 * e; var p = s.At + away * (R * .9f + 360 * e); fleet!.Ship(ShipKind.Hauler, lens.At(p, deep), new Vector3(away.X, -away.Y, -.55f) * (leaving ? 1 : -1), new Vector3(0, .85f, .5f), Units(40 * MapGeo.Smooth(0, .06f, t) * MapGeo.Smooth(1, .8f, t) * seen, SatDepth), Trade, leaving ? 1.6f : .35f);
            }
        }
        if (!surface || sats.Count == 0 || Unrolled > 0 && Unrolled < 1) return;
        // Shuttles between the towns and the station above them. The busiest road leads to the docks themselves.
        var port = sats[0]; int k = 0;
        foreach (var m in marks)
        {
            if (m.Fixed || m.Vis < .35f) continue; var r = Lore.Regions[m.Region]; bool near = r.Links.Contains(port.Region); turn.Place(MapGeo.Rad(r.Lat), Meridian(r), 0, out var ground, out _); float d1 = Math.Max(Deep(ground) - .03f, 1.2f);
            for (int i = 0; i < (near ? 2 : 1); i++, k++)
            {
                float u = (float)((clock / (near ? 17 : 26) + i * .5 + Dice(m.Region, 5)) % 1); bool landing = i == 1 || m.Region % 2 == 0; float t = landing ? 1 - u : u; Vector2 a = m.Spot, b = port.At + (a - port.At).LimitLength(port.Unit * port.Extent * .85f), side = new Vector2(b.Y - a.Y, a.X - b.X) * .16f * (k % 2 == 0 ? 1 : -1);
                Vector3 On(float x) { x = Math.Clamp(x, 0, 1); var p = a.Lerp(b, x) + side * (4 * x * (1 - x)); return lens.At(p, MapGeo.LogMix(d1, SatDepth, MapGeo.Smooth(-.25f, 1, x))); }
                var p0 = On(t); var p1 = On(t + (landing ? -.015f : .015f)); fleet!.Ship(near && i == 0 ? ShipKind.Hauler : ShipKind.Shuttle, p0, p1 - p0, new Vector3(0, .6f, .8f), Units((near && i == 0 ? 26 : 15) * Ends(u) * seen * m.Vis, -p0.Z), near && i == 0 ? Trade : Civil, 1.1f);
            }
        }
    }
    /// <summary>Ships grow at the start of their way and shrink at its end, as if they came from inside.</summary>
    static float Ends(float u) => MapGeo.Smooth(0, .07f, u) * MapGeo.Smooth(1, .93f, u);
    /// <summary>0 behind a gas giant and next to moons, 1 in the open.</summary>
    float InOpen(Vector2 p) => Beside(p) * (surface || Hollow(built) ? 1 : MapGeo.Smooth(DiscSize * .98f, DiscSize * 1.05f, p.DistanceTo(Disc)));

    // ------------------------------------------------------------ planned marches

    /// <summary>The squadrons of planned marches fly along their arrows again and again. Those of an Iron Rain gather above their target.</summary>
    void Squadrons(float seen)
    {
        var tint = OwnerPaint(View!.Seat); float deep = face == null ? 12 : SatDepth - .1f; int n = 0;
        foreach (var (path, legions, rain) in sailing)
        {
            var ships = Squadron(legions); n++;
            for (int i = 0; i < ships.Length; i++)
            {
                if (rain)
                {
                    // The streaks of the planned rain begin at their bellies.
                    var off = new Vector2((i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 62, (i + 1) / 2 * -17 + 2.5f * MathF.Sin((float)clock * .5f + i * 2)); fleet!.Ship(ships[i], lens.At(path[0] + off, deep), new Vector3(-.90f, -.06f, .42f), new Vector3(0, .95f, .3f), Units(Pixels(ships[i]) * 1.55f * seen, deep), tint, .4f); continue;
                }
                float u = (float)((clock / 7 + n * .37) % 1), t = Math.Clamp(.05f + .85f * u - .11f * i, 0, 1); var p = Along(path, t); var fly = (Along(path, Math.Min(t + .03f, 1)) - Along(path, t - .03f)).Normalized(); if (fly == default) continue; var side = new Vector2(-fly.Y, fly.X) * ((i % 2 == 0 ? 1 : -1) * (i == 0 ? 0 : 15));
                fleet!.Ship(ships[i], lens.At(p + side, deep), new Vector3(fly.X, -fly.Y, .22f), new Vector3(0, .55f, .83f), Units(Pixels(ships[i]) * .72f * MapGeo.Smooth(0, .12f, u) * MapGeo.Smooth(1, .86f, u) * seen, deep), tint, 1.2f);
            }
        }
    }

    /// <summary>Haulers on the lanes between the worlds, in the Solar System view.</summary>
    void Highways()
    {
        var open = Lore.WorldsIn(View!.Regions.Count).ToArray(); int k = 0;
        for (int a = 0; a < open.Length; a++) for (int b = a + 1; b < open.Length; b++)
        {
            if (!Lore.Lane(open[a], open[b])) continue; k++; int n = Lane(open[a], open[b]); if (n == 0) continue; float len = 0; for (int i = 1; i < n; i++) len += way[i].DistanceTo(way[i - 1]); var p0 = solar.Of(open[a]); var p1 = solar.Of(open[b]);
            for (int i = 0; i < 3; i++)
            {
                float u = (float)((clock * 13 / Math.Max(len, 60) + i * .36 + Dice(k, i)) % 1); bool back = i == 1; float t = back ? 1 - u : u; var p = Along(way.AsSpan(0, n), t); var fly = (Along(way.AsSpan(0, n), Math.Min(t + .02f, 1)) - Along(way.AsSpan(0, n), Math.Max(t - .02f, 0))).Normalized() * (back ? -1 : 1);
                fleet!.Ship(i == 2 ? ShipKind.Torchship : ShipKind.Hauler, lens.At(p + new Vector2(-fly.Y, fly.X) * 4, 12), new Vector3(fly.X, -fly.Y, .2f), new Vector3(0, .6f, .8f), Units((i == 2 ? 20 : 22) * Ends(u) * Clearance(p, 20, p0, p1) * ink, 12), i == 2 ? Civil : Trade, 1.3f);
            }
        }
    }

    // ------------------------------------------------------------ fire and ice on the moons

    static readonly (float Lat, float Lon, float Tall)[] volcanoes = [(48, 40, .42f), (-46, 100, .34f), (4, 75, .50f), (50, -110, .38f), (-50, -50, .46f), (2, -115, .36f), (-5, 180, .44f)];

    /// <summary>The plumes of Io's volcanoes and the fountains of Enceladus, which rise from the same places as in the models.</summary>
    void Fountains()
    {
        foreach (var s in sats)
        {
            if (s.Region is not (33 or 38) || s.Moon is not { } m || s.Pop < .6f) continue; float depth = SatDepth, unit = Units(s.Unit * s.Pop, depth); var centre = lens.At(s.At, depth);
            void Rise(Fleet.Glow kind, float lat, float lon, float tall, float wide, Color tint, float seed)
            {
                double la = MapGeo.Rad(lat), lo = MapGeo.Rad(lon) - m.Turn.Lon; var n = Projection.Unit(la, lo); var up = new Basis(Vector3.Back, m.Look.Roll) * new Basis(Vector3.Right, (float)m.Turn.Lat) * n; if (up.Z < -.45f) return;
                // Seen from above a plume is only a bright spot, so it shows best at the edge of the moon.
                float edge = MapGeo.Smooth(.99f, .55f, MathF.Abs(up.Z)); fleet!.Light(kind, centre + up * unit * 1.02f, centre + up * unit * (1.02f + tall), unit * wide, tint * (.35f + .65f * edge), 0, seed);
            }
            if (s.Region == Lore.Io) foreach (var (lat, lon, tall) in volcanoes) Rise(Fleet.Glow.Umbrella, lat, lon, tall, tall * .85f, new Color(.95f, .62f, .30f) * (.55f + .15f * MathF.Sin((float)clock * .7f + lon)), lon);
            else for (int i = 0; i < 4; i++) Rise(Fleet.Glow.Fountain, -72 - i % 2 * 6, i * 90 + 20, .85f + .15f * (i % 3), .22f, new Color(.55f, .78f, 1) * .85f, i * 3 + 1);
        }
    }
}
