using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>A block with its own axes in meters: X along its longer side, Z towards its front, which looks at the middle of the city.</summary>
public sealed class Yard
{
    public readonly Vector2 Mid, X, Z; public readonly float W, D;
    public Yard(Block b, Vector2 centre)
    {
        Mid = b.Mid; var c = b.Corners; var a = ((c[1] - c[0]) + (c[2] - c[3])).Normalized(); float w = Math.Min((c[1] - c[0]).Dot(a), (c[2] - c[3]).Dot(a)), d = Math.Min(Math.Abs((c[3] - c[0]).Cross(a)), Math.Abs((c[2] - c[1]).Cross(a)));
        if (w < d) { a = new(-a.Y, a.X); (w, d) = (d, w); } var z = new Vector2(-a.Y, a.X); if (z.Dot(centre - Mid) < 0) z = -z; (X, Z, W, D) = (a, z, w, d);
    }
    /// <summary>A place on the yard, from -1 to 1 in both directions.</summary>
    public Vector2 At(float x, float z) => Mid + X * (x * W / 2) + Z * (z * D / 2);
    public Vector2 In(float x, float z) => Mid + X * x + Z * z;
}

/// <summary>The places with a job that look the same in every match: the port, the barracks, piers, and the line where forts would stand.</summary>
public sealed partial class CityPlan
{
    /// <summary>Where shuttles land, where soldiers drill, and the line around the city that forts guard: its points, the direction away from the city, and whether a road leaves there.</summary>
    public readonly List<Vector3> Pads = []; public readonly List<Yard> Drills = []; public readonly List<(Vector2 At, Vector2 Out, bool Gate)> Rampart = [];
    public readonly List<Vector2> Piers = [];
    /// <summary>Warships beside the decks of a station, and hulls that are still being built.</summary>
    public readonly List<(ShipKind Kind, Vector3 At, float Yaw, float Length)> Moored = []; public readonly List<(Vector3 At, float Yaw, float Length, float Done)> Hulls = [];
    void Berths()
    {
        if (Look.Site != Site.Deck) return; float along = Face(Ahead), across = Face(Right); Vector3 At(float x, float y, float up) { var p = Local(x * R, y * R); return new(p.X, up, p.Y); }
        if (Region == 27) { for (int i = 0; i < 6; i++) Hulls.Add((At((i % 2 * 2 - 1) * 1.28f, (i / 2 - 1) * .72f, 10 - i / 2 * 14), along, 300, new[] { .85f, .3f, .15f, .6f, .45f, 0 }[i])); Moored.Add((ShipKind.Destroyer, At(-.2f, 1.9f, 90), across + .3f, 420)); return; }
        Moored.Add((ShipKind.Torchship, At(.62f, -.78f, -46), along + .5f, 240)); Moored.Add((ShipKind.Torchship, At(-.70f, -.72f, -60), along - .5f, 240)); Moored.Add((ShipKind.Destroyer, At(1.35f, .55f, 70), along + 2.4f, 420)); Moored.Add((ShipKind.Dreadnought, At(-1.75f, 1.5f, 130), across - .5f, 760)); Moored.Add((ShipKind.Hauler, At(.1f, 1.45f, 24), across, 210));
    }
    public Yard YardOf(Block b) => new(b, Centre);

    void Port(Block b)
    {
        var y = YardOf(b);
        // The great elevators of Earth stand where the climb is shortest. The cable goes up in CityScene.
        if (Region == 19 && b.Mid.DistanceTo(Local(-.1f * R, -.62f * R)) < 200) { float k = Math.Min(1, Math.Min(y.W, y.D) / 118); Solid("space_elevator_base", y.Mid, y.Z, k, Colors.White); Elevator = At(y.Mid) + new Vector3(0, 400 * k, 0); Spots.Add(new(Zone.Port, At(b.Mid), 70, 300)); return; }
        Color w = Wall(Zone.Works); bool deck = Look.Site is Site.Deck or Site.Platforms; int n = Math.Clamp((int)((y.W - 30) / 46), 1, 4);
        for (int i = 0; i < n; i++) { var p = y.In((i - (n - 1) / 2f) * 46, y.D * .10f); Solid("landing_pad", p, y.Z, 1.2f, Colors.White); Pads.Add(At(p) + new Vector3(0, 9.7f, 0)); }
        float back = -y.D / 2 + 22; int m = Math.Max(1, (int)((y.W - 20) / 52)); for (int i = 0; i < m; i++) Solid(deck ? "station_module" : CityParts.Any("works", rng) is "refinery" ? "workshop_a" : "workshop_b", y.In((i - (m - 1) / 2f) * 50, back), y.Z, .95f, w);
        if (y.D > 120) foreach (int e in new[] { -1, 1 }) Solid("dock_crane", y.In(e * (y.W / 2 - 24), y.D * .30f), y.X * -e, .8f, w);
        // Goods wait in rows between the pads and the street.
        for (int i = 0; i < y.W * .5f; i++) { var p = y.In(Rand(-.42f, .42f) * y.W, Rand(.27f, .46f) * y.D); Put("crate", new Vector2(MathF.Round(p.Dot(y.X) / 7) * 7, 0).X * y.X + p.Dot(y.Z) * y.Z, Face(Chance(.8f) ? y.X : y.Z), new Vector3(1, Chance(.3f) ? 2 : 1, 1), Pick(new Color[] { new("a8472c"), new("3f6b80"), new("b98a34"), new("8a8f94"), new("56684a") })); }
        for (int i = 0; i < 4; i++) Put("lamp", y.At(i % 2 * 1.8f - .9f, i / 2 * 1.84f - .92f), Rand(0, 6), 1.5f);
        Spots.Add(new(Zone.Port, At(b.Mid), Math.Min(b.Wide, b.Deep) * .55f, 24));
    }
    public Vector3? Elevator;

    void Barracks(Block b)
    {
        var y = YardOf(b); var w = Wall(Zone.Barracks); int n = Math.Max(1, (int)((y.W - 10) / 48)); for (int i = 0; i < n; i++) Solid("barracks", y.In((i - (n - 1) / 2f) * 48, -y.D / 2 + 22), y.Z, 1, w);
        Drills.Add(y); Put("parade_ground", y.In(0, y.D * .12f), Face(y.Z), 1); foreach (int e in new[] { -1, 1 }) if (y.W > 130) { Solid("gun_tower", y.In(e * (y.W / 2 - 15), y.D / 2 - 18), y.Z, .9f, w); Put("flag_pole", y.In(e * 40, y.D / 2 - 6), Face(y.Z), 1.3f); }
        Spots.Add(new(Zone.Barracks, At(b.Mid), Math.Min(b.Wide, b.Deep) * .55f, 20));
    }

    /// <summary>Piers along the shore below the city, for barges and ferries.</summary>
    void Shore()
    {
        if (Look.Fluid != Fluid.Sea || Look.Site is Site.Platforms or Site.Layers) return; float last = -99; for (float a = 0; a < 360; a += 3)
        {
            var d = Compass(a); float r = 0; bool wet = false; for (r = R * .3f; r < R * 1.15f; r += 4) if (Bare(Centre + d * r) < Water - .8f) { wet = true; break; }
            if (!wet || r * MapGeo.Rad(a - last) < 105) continue; var p = Centre + d * r; if (Bare(p + d * 24) > Water - 2 || Bridges.Any(b => Geometry2D.GetClosestPointToSegment(p, b.From, b.To).DistanceTo(p) < 45)) continue; last = a;
            Put("pier", p + d * 9, Face(d), new Vector3(1, 1, 1.25f), Colors.White, Water); Piers.Add(p + d * 26); var s = Side(d); if (Chance(.85f)) Put("sail_barge", p + d * 16 + s * 9.5f, Face(d), Vector3.One, Colors.White, Water); if (Chance(.4f)) Put("ferry", p + d * 14 - s * 11.5f, Face(d), Vector3.One, Colors.White, Water);
        }
    }

    /// <summary>The line of the walls: around the town on open ground, along the edges of floors and decks, with a gate on the main avenue.</summary>
    void Walls()
    {
        const float step = 24; if (Look.Under) return;
        if (!Ground) { foreach (var k in Plates.OrderByDescending(k => k.Reach).Take(3)) for (int i = 0; i < k.Rim.Length; i++) { var a = k.Rim[i]; var b = k.Rim[(i + 1) % k.Rim.Length]; var d = (b - a).Normalized(); var o = new Vector2(d.Y, -d.X); float len = a.DistanceTo(b); for (float t = step / 2; t < len; t += step) { var p = a + d * t - o * 7; if (!Bridges.Any(q => q.From.DistanceTo(p) < 24 || q.To.DistanceTo(p) < 24)) Rampart.Add((p, o, false)); } } return; }
        float turn = MathF.Atan2(-Ahead.Y, -Ahead.X); for (float a = 0; a < MathF.Tau;)
        {
            float at = turn + a, r = Edge(at) + 26; var o = Vector2.FromAngle(at); var p = Centre + o * r; a += step / r; if (Bare(p) < Water + 1.5f || Slope(p) > .4f || Plates.Any(k => k.Has(p, -20))) continue;
            var q = Centre + Vector2.FromAngle(at + .01f) * (Edge(at + .01f) + 26); var d = (q - p).Normalized(); Rampart.Add((p, new(d.Y, -d.X), a < step / r * 1.5f));
        }
    }
}
