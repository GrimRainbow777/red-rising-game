using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What stands on the blocks: houses on their lots, squares, parks, and the places with a job.</summary>
public sealed partial class CityPlan
{
    /// <summary>Whole buildings can be asked for by role, see CityParts. The first of a pair is as wide as the lot, seen from the street.</summary>
    public void Put(string piece, Vector2 at, float yaw, Vector3 scale, Color tint, float? y = null, float harm = 0) => (Things.TryGetValue(piece, out var l) ? l : Things[piece] = []).Add(new(new(at.X, y ?? Y(at), at.Y), yaw, scale, tint, Rand(), harm));
    public void Put(string piece, Vector2 at, float yaw, float scale = 1, float? y = null) => Put(piece, at, yaw, Vector3.One * scale, Colors.White, y);
    /// <summary>Turns the front of a model to a direction on the ground.</summary>
    public static float Face(Vector2 to) => MathF.Atan2(to.X, to.Y);
    static Vector2 Side(Vector2 d) => new(-d.Y, d.X);

    /// <summary>Plaster and paint, so that no quarter has only one color.</summary>
    static readonly Color[] paints = [new("cfa36f"), new("b0573c"), new("8996a0"), new("ddcfb2"), new("6f8078"), new("c07f4e")];
    Color Wall(Zone z)
    {
        var l = z switch { Zone.High or Zone.Palace or Zone.Plaza => Look.HighWalls, Zone.Middle or Zone.Market or Zone.Barracks or Zone.Port => Look.MiddleWalls, _ => Look.LowWalls };
        var c = Pick(l); float k = Rand(.86f, 1.12f); if (z is not (Zone.High or Zone.Palace or Zone.Plaza) && Chance(z == Zone.Middle ? .25f : .45f)) c = c.Lerp(Pick(paints), Rand(.18f, .5f)); return new(Math.Min(1, c.R * k), Math.Min(1, c.G * k), Math.Min(1, c.B * k));
    }
    string Role(Zone z, float edge) => Kind.Role(z, edge) ?? z switch
    {
        // Some worlds have buildings of their own, and nobody builds towers under the rock.
        _ when Look.Under => z == Zone.Works || Chance(.12f) ? "works" : "low_house",
        Zone.High or Zone.Middle when Look.Site == Site.Ice && Chance(.3f) => "ice_dome", Zone.High when Region == Lore.Io && Chance(.4f) => "volcano_hold", Zone.High or Zone.Middle when Look.Site == Site.Cliff && Chance(.35f) => "cliff_house",
        Zone.High => Chance(.30f - edge * .2f) ? "high_tower" : Chance(.25f) ? "high_hall" : "high_house",
        Zone.Middle => Chance(.36f - edge * .3f) ? "mid_tower" : "mid_house", Zone.Works => Chance(.6f) ? "works" : "low_house", _ => Chance(.16f) ? "low_tower" : "low_house",
    };

    void Build()
    {
        foreach (var b in Blocks)
        {
            (b.Green, b.Paved) = b.Zone switch { Zone.Park => (1f, .6f), Zone.Fields => (.8f, .12f), Zone.Plaza => (0f, 1f), Zone.Palace => (.55f, 1f), Zone.High => (.45f * Math.Min(1, Look.Lush * 1.4f), .85f), Zone.Middle => (.2f * Look.Lush, .6f), Zone.Market => (0f, .8f), Zone.Barracks => (0f, .5f), Zone.Port => (0f, .45f), Zone.Mine or Zone.Works => (0f, .2f), _ => (0f, .38f) };
            if (Kind.Fill(b)) continue;
            switch (b.Zone)
            {
                case Zone.Plaza: Square(b); break; case Zone.Park: Park(b); break; case Zone.Fields: Fields(b); break; case Zone.Palace: Palace(b); break;
                case Zone.Port: Port(b); break; case Zone.Barracks: Barracks(b); break;
                case Zone.Market or Zone.Mine: Spots.Add(new(b.Zone, At(b.Mid), Math.Min(b.Wide, b.Deep) * .55f, 14)); break;   // these depend on the match and are filled by CityState
                default: Lots(b); break;
            }
            if (b.Zone == Zone.Works && Anchors.Any(a => a.Zone == Zone.Works && a.At.DistanceTo(b.Mid) < 60)) Spots.Add(new(Zone.Works, At(b.Mid), 70, 30));
        }
        Shore(); Walls(); Trees();
    }
    public Vector3 At(Vector2 p) => new(p.X, Y(p), p.Y);
    /// <summary>The street that a point of a block looks at: the nearest side, as a direction.</summary>
    static Vector2 Street(Block b, Vector2 p)
    {
        float best = 1e9f; var dir = Vector2.Down; for (int i = 0; i < 4; i++) { var a = b.Corners[i]; var d = (b.Corners[(i + 1) % 4] - a).Normalized(); float s = d.Cross(p - a); if (s < best) { best = s; dir = new(d.Y, -d.X); } } return dir;
    }

    // ------------------------------------------------------------ ordinary houses

    void Lots(Block b)
    {
        float edge = Math.Clamp((b.Mid - Centre).Length() / R, 0, 1), lot = b.Zone switch { Zone.High => Rand(34, 50), Zone.Middle => Rand(25, 36), Zone.Works => 48, _ => Rand(17, 25) }; if (Look.Under && b.Zone != Zone.Works) lot = Rand(10, 15);
        // A few blocks near the middle carry a single great tower.
        if (b.Zone == Zone.High && Look.Tall > 1 && edge < .55f && Chance(.16f * Look.Tall)) { One(b, "high_tower", 0, 0, 1, 1, 7, edge, 1.35f); return; }
        Cut(0, 0, 1, 1, 0);
        void Cut(float s0, float t0, float s1, float t1, int deep)
        {
            float w = b.Wide * (s1 - s0), d = b.Deep * (t1 - t0); if (Math.Max(w, d) > lot * 1.55f && deep < 8) { float m = Rand(.44f, .56f); if (w > d) { m = s0 + (s1 - s0) * m; Cut(s0, t0, m, t1, deep + 1); Cut(m, t0, s1, t1, deep + 1); } else { m = t0 + (t1 - t0) * m; Cut(s0, t0, s1, m, deep + 1); Cut(s0, m, s1, t1, deep + 1); } return; }
            float gap = b.Zone switch { Zone.High => 5, Zone.Middle => 1.6f, Zone.Works => 4, _ => .7f }; if (Rand() < (b.Zone == Zone.High ? .06f : .04f) + edge * .06f) { Yard(b, b.At((s0 + s1) / 2, (t0 + t1) / 2), Math.Min(w, d)); return; }
            One(b, Role(b.Zone, edge), s0, t0, s1, t1, gap, edge);
        }
    }
    /// <summary>Puts one building on a lot. It turns to the nearest street and is stretched a little until it fills the lot.</summary>
    void One(Block b, string role, float s0, float t0, float s1, float t1, float gap, float edge, float grown = 1)
    {
        Vector2 a = b.At(s0, t0), c = b.At(s1, t0), e = b.At(s1, t1), f = b.At(s0, t1), mid = (a + c + e + f) / 4, along = ((c - a) + (e - f)).Normalized(); float wide = Math.Min(Math.Abs((c - a).Dot(along)), Math.Abs((e - f).Dot(along))) - gap, up = Math.Min(Math.Abs((f - a).Cross(along)), Math.Abs((e - c).Cross(along))) - gap; if (wide < 5 || up < 5) return;
        var look = Street(b, mid); bool sideways = Math.Abs(look.Dot(along)) > .7f; var front = sideways ? along * Math.Sign(look.Dot(along)) : Side(along) * Math.Sign(look.Dot(Side(along))); float w = sideways ? up : wide, d = sideways ? wide : up;
        var piece = CityParts.Fit(role, w, d, rng); var size = CityParts.Size(piece); float sx = w / size.X, sz = d / size.Z, even = Math.Min(sx, sz); sx = Math.Min(sx, even * 1.3f); sz = Math.Min(sz, even * 1.3f); if (even > 1.7f) (sx, sz) = (1.7f, 1.7f);
        // Heights fall from the middle of the city to its edge, and no two neighbors are alike.
        float tall = Mathf.Lerp(1.2f, .72f, edge) * Rand(.82f, 1.22f) * grown * (role.EndsWith("tower") ? Look.Tall : 1 + (Look.Tall - 1) * .45f); tall = Math.Clamp(tall * MathF.Sqrt(even), .5f, 3.2f);
        Stand(piece, mid, front, new(sx, tall, sz), Wall(b.Zone), w, d);
    }
    /// <summary>Houses on a slope get a base of stone, so that no corner hangs in the air.</summary>
    public readonly List<(Vector2 At, Vector2 Front, float W, float D, float Low, float High)> Bases = [];
    void Stand(string piece, Vector2 at, Vector2 front, Vector3 scale, Color tint, float w, float d)
    {
        var s = Side(front) * (w / 2); var f = front * (d / 2); float low = Y(at), high = low; foreach (var q in new[] { at + s + f, at - s + f, at + s - f, at - s - f }) { float y = Y(q); if (Math.Abs(y - Y(at)) > 12) return; low = Math.Min(low, y); high = Math.Max(high, y); }
        if (high - low > .5f) Bases.Add((at, front, w + .6f, d + .6f, low - 1, high)); else high = low - .05f;
        Put(piece, at, Face(front), scale, tint, high); Roofs.Add((at, front, w, d, high + CityParts.Size(piece).Y * scale.Y));
    }
    /// <summary>The outlines of everything solid with the height of its roof. The camera stays outside, and people walk around it.</summary>
    public readonly List<(Vector2 At, Vector2 Front, float W, float D, float Top)> Roofs = [];
    public void Solid(string piece, Vector2 at, Vector2 front, float scale, Color tint) => Solid(piece, at, front, Vector3.One * scale, tint);
    public void Solid(string piece, Vector2 at, Vector2 front, Vector3 scale, Color tint) { var s = CityParts.Size(piece) * scale; Stand(piece, at, front.Normalized(), scale, tint, s.X, s.Z); }

    void Yard(Block b, Vector2 at, float size)
    {
        if (b.Zone is Zone.High or Zone.Middle && Look.Lush > .05f) for (int i = 0; i < 4; i++) Tree(at + Vector2.FromAngle(Rand(0, MathF.Tau)) * size * Rand(.05f, .32f), .8f);
        else for (int i = 0; i < 3; i++) Put("clutter", at + Vector2.FromAngle(Rand(0, MathF.Tau)) * size * Rand(.05f, .3f), Rand(0, 6), Rand(.8f, 1.2f));
    }

    // ------------------------------------------------------------ squares, parks and the palace

    /// <summary>The round common of a mine, where its people meet.</summary>
    public Vector2? Common;
    void Square(Block b)
    {
        float s = Math.Min(b.Wide, b.Deep); bool main = b.Mid.DistanceTo(Centre) < 4; if (Look.Under) { if (main) { Common = b.Mid; Solid("fort_tower", b.Mid - Ahead * 6 + Right * s * .36f, -Ahead, .42f, Look.LowWalls[0]); } else Put("water_tank", b.Mid, Face(-Ahead), .6f); } else if (s > 66) Put("plaza", b.Mid, Face(-Ahead), Math.Min(1.5f, s / 80)); else Put("statue", b.Mid, Face(-Ahead), Math.Min(1, s / 40));
        Spots.Add(new(Zone.Plaza, At(b.Mid), s * .5f, main ? 24 : 9)); if (Common == null) Roofs.Add((b.Mid, Ahead, 11, 11, Y(b.Mid) + 20));
        if (s < 50) return;
        for (int i = 0; i < 4; i++)
        {
            var c = b.Corners[i].Lerp(b.Mid, .42f); if (main && !Look.Under) Put("statue", c, Face(b.Mid - c), 1);
            var p = b.Corners[i]; var q = b.Corners[(i + 1) % 4]; for (float t = .12f; t < .95f; t += 11 / p.DistanceTo(q)) { var e = p.Lerp(q, t).Lerp(b.Mid, .085f); if (Math.Abs(t - .5f) < .1f) continue; if (Look.Lush > .15f) Tree(e, .75f, true); else Put("lamp", e, 0); }
        }
    }
    void Park(Block b)
    {
        // Where nothing grows outside, gardens are kept under glass.
        if (Look.Lush < .13f) { var y = YardOf(b); b.Green = .25f; int nx = Math.Max(1, (int)(y.W / 46)), nz = Math.Max(1, (int)(y.D / 28)); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) Solid("greenhouse", y.In((i - (nx - 1) / 2f) * 45, (j - (nz - 1) / 2f) * 27), y.Z, 1, Colors.White); Spots.Add(new(Zone.Park, At(b.Mid), Math.Min(b.Wide, b.Deep) * .4f, 8)); return; }
        float area = b.Wide * b.Deep; int n = (int)(area / 120 * Math.Clamp(Look.Lush * 1.3f, .15f, 1)); bool basin = Math.Min(b.Wide, b.Deep) > 90; if (basin) Put("plaza", b.Mid, Face(b.Corners[1] - b.Corners[0]), 1); else Put("statue", b.Mid, Rand(0, 6), .7f);
        for (int i = 0; i < n; i++) { float s = Rand(.05f, .95f), t = Rand(.05f, .95f); if (Math.Abs(s - .5f) < 3 / b.Wide + .02f || Math.Abs(t - .5f) < 3 / b.Deep + .02f || new Vector2((s - .5f) * b.Wide, (t - .5f) * b.Deep).Length() < (basin ? 34 : 12)) continue; Tree(b.At(s, t), Rand(.7f, 1.25f)); }
        for (int i = 0; i < 8; i++) Put("shrub", b.At(.5f + (i % 2 * 2 - 1) * 3.4f / b.Wide, .12f + i / 2 * .06f), i, 1.2f);
        if (area > 24000) Spots.Add(new(Zone.Park, At(b.Mid), Math.Min(b.Wide, b.Deep) * .4f, 8));
    }
    void Fields(Block b)
    {
        // Rows of crops around a farm, or an open field with a few trees.
        if (Look.Lush < .13f) { Park(b); return; }
        if (Look.Lush > .3f && Chance(.75f)) { var d = (b.Corners[1] - b.Corners[0]).Normalized(); var size = CityParts.Size("crops"); for (float s = .5f * size.X / b.Wide; s < 1 - .3f * size.X / b.Wide; s += size.X * 1.06f / b.Wide) for (float t = .5f * size.Z / b.Deep; t < 1 - .3f * size.Z / b.Deep; t += size.Z * 1.06f / b.Deep) if (s > .3f || t > .35f) Put("crops", b.At(s, t), Face(Side(d)), new Vector3(1, Rand(.8f, 1.1f), 1), Look.Green.Lerp(new Color("c9a83e"), Rand(0, .6f)).Lightened(.25f)); One(b, "low_house", 0, 0, Math.Min(.28f, 24 / b.Wide), Math.Min(.33f, 24 / b.Deep), 2, 1); }
        else for (int i = 0; i < 5 + b.Wide * b.Deep / 500 * Look.Lush; i++) Tree(b.At(Rand(), Rand()), Rand(.7f, 1.3f));
    }
    void Palace(Block b)
    {
        // The seat of whoever rules here looks down the avenue to the main square, with gardens at its feet.
        var front = (Centre - b.Mid).Normalized(); if (Math.Abs(front.Dot(Ahead)) > .9f) front = -Ahead; var side = Side(front); float s = Math.Min(b.Wide, b.Deep); var piece = CityParts.Any(Region is Lore.Citadel or Lore.Agea or Lore.OlympusMons ? "citadel" : "palace", rng); var size = CityParts.Size(piece); float k = Math.Clamp(s * .74f / Math.Max(size.X, size.Z), .4f, 2.4f); var at = b.Mid - front * s * .10f;
        Solid(piece, at, front, k, Look.HighWalls[0]); Spots.Add(new(Zone.Palace, At(b.Mid), s * .5f, size.Y * k * .8f));
        for (int i = -1; i <= 1; i += 2) { Put("statue", b.Mid + front * s * .38f + side * i * s * .14f, Face(front), 1.4f); for (int j = 0; j < 6; j++) Tree(b.Mid + front * s * (.42f - j * .15f) + side * i * s * .44f, 1, true); }
    }

    // ------------------------------------------------------------ plants

    public void Tree(Vector2 p, float scale, bool neat = false)
    {
        if (Look.Lush <= .01f || Y(p) < Water + 1) return; string kind = World == World.Venus && Region != Lore.Ishtar ? "tree_palm" : Region == Lore.Africa ? "acacia" : neat ? "tree_neat" : World is World.Jupiter or World.Mars && Chance(.35f) ? "tree_tall" : "tree_round";
        var c = Kind.Leaf; float k = Rand(.85f, 1.25f); Put(CityParts.Any(kind, rng), p, Rand(0, 6.28f), Vector3.One * scale * Rand(.8f, 1.2f), new(Math.Min(1, c.R * k + Rand(0, .05f)), Math.Min(1, c.G * k), c.B * k));
    }
    /// <summary>Rows of trees and lamps along the wide avenues.</summary>
    void Trees()
    {
        // A promenade runs along the edge of every raised floor.
        foreach (var k in Plates) for (int i = 0; i < k.Rim.Length; i++) { var a = k.Rim[i]; var b = k.Rim[(i + 1) % k.Rim.Length]; var d = (b - a).Normalized(); var o = new Vector2(-d.Y, d.X) * 7; float len = a.DistanceTo(b); int n = 0; for (float t = 8; t < len - 6; t += 11, n++) { var p = a + d * t + o; if (Blocked(p) || Math.Abs(Y(p) - k.Y) > 1 || Bridges.Any(q => q.From.DistanceTo(p) < 16 || q.To.DistanceTo(p) < 16)) continue; if (n % 4 == 0) Put("lamp", p, Face(o)); else if (Look.Lush > .05f) Tree(p, .8f, n % 2 == 0); } }
        foreach (var s in Streets)
        {
            if (s.Width < 19) continue; float walk = 0; for (int i = 0; i + 1 < s.Line.Length; i++)
            {
                var a = s.Line[i]; var d = s.Line[i + 1] - a; float len = d.Length(); d /= Math.Max(len, .01f); var n = Side(d) * (s.Width / 2 - (Sorted && !Kind.Great(s) ? 2.95f : 1.4f));
                for (float t = 12 - walk % 12; t < len; t += 12) for (int e = -1; e <= 1; e += 2) { var p = a + d * t + n * e; if (Blocked(p)) continue; int k = (int)((walk + t) / 12); if (k % 3 == 0) Put("lamp", p, Face(-n * e), 1); else if (s.Width > 30 && k % 6 == 4) Put(e < 0 ? "flag_pole" : "order_flag_pole", p, Face(Side(d)), .8f); else if (Look.Lush > .12f && Rand() < Look.Lush + .3f) Tree(p, .8f, true); }
                walk += len;
            }
        }
        foreach (var s in Streets) if (s.Width is > 0 and < 19) { float len = 0; for (int i = 0; i + 1 < s.Line.Length; i++) len += s.Line[i].DistanceTo(s.Line[i + 1]); for (float t = 14; t < len - 8; t += 30) { var (p, d) = Along(s.Line, t); var q = p + Side(d) * (s.Width / 2 - .6f) * ((int)(t / 30) % 2 * 2 - 1); if (!Blocked(q)) Put("lamp", q, Face(p - q), .8f); } }
    }
    /// <summary>A point in the middle of a crossing.</summary>
    bool Blocked(Vector2 p) { int n = 0; foreach (var s in Streets) { if (s.Width <= 0) continue; for (int i = 0; i + 1 < s.Line.Length; i++) { var a = s.Line[i]; var d = s.Line[i + 1] - a; if (Math.Abs(p.X - a.X) + Math.Abs(p.Y - a.Y) > Math.Abs(d.X) + Math.Abs(d.Y) + 60) continue; float t = Math.Clamp((p - a).Dot(d) / Math.Max(d.LengthSquared(), .01f), 0, 1); if (p.DistanceTo(a + d * t) < s.Width / 2 - 2.2f && ++n > 0) return true; } } return false; }
    public static (Vector2 At, Vector2 Dir) Along(Vector2[] line, float t)
    {
        for (int i = 0; i + 1 < line.Length; i++) { float l = line[i].DistanceTo(line[i + 1]); if (t <= l || i + 2 == line.Length) { var d = (line[i + 1] - line[i]) / Math.Max(l, .01f); return (line[i] + d * Math.Min(t, l), d); } t -= l; } return (line[0], Vector2.Right);
    }

    // ------------------------------------------------------------ the country around

    void Spread()
    {
        if (!Ground || Look.Under) return;
        // Woods, rocks and lonely farms, fewer with distance. They stop where nobody could make them out.
        int woods = (int)((Look.Site == Site.Slope ? 4200 : 2600) * Look.Lush); for (int i = 0; i < woods; i++)
        {
            float a = Rand(0, MathF.Tau), d = R * (Look.Site == Site.Slope ? .15f + 2.4f * Rand() : 1.0f + 2.4f * MathF.Pow(Rand(), 1.4f)); var p = Centre + Vector2.FromAngle(a) * d; if (Inside(p) && !(Look.Site is Site.Slope or Site.Cliff && Slope(p) is > .2f and < .6f) || Bare(p) < Water + 2 || Slope(p) > .75f || noise.At(p.X / 210, p.Y / 210) < .42f) continue; Tree(p, Rand(1, 1.9f));
        }
        for (int i = 0; i < (Look.Lush > .4f ? 60 : 230); i++)
        {
            float a = Rand(0, MathF.Tau), d = R * (1.05f + 2.6f * MathF.Pow(Rand(), 1.3f)); var p = Centre + Vector2.FromAngle(a) * d; float y = Bare(p); if (Inside(p) || y < Water - 3) continue;
            float s = Rand(.35f, 1.25f) * (1 + d / R * .25f); Put(CityParts.Any("boulder", rng), p, Rand(0, 6.28f), new Vector3(s * Rand(.8f, 1.3f), s * Rand(.7f, 1.2f), s), Look.Rock.Lerp(Look.Soil, Rand(0, .5f)), y - .4f);
        }
        for (int i = 0; i < 60; i++) { var p = Centre + Vector2.FromAngle(Rand(0, MathF.Tau)) * R * Rand(1.12f, 2.4f); if (Inside(p) || Bare(p) < Water + 3 || Slope(p) > .10f) continue; var f = Vector2.FromAngle(Rand(0, MathF.Tau)); for (int k = 0; k < 4; k++) { var q = p + Side(f) * (k - 1.5f) * 24 + f * Rand(-6, 6); if (Slope(q) < .12f && Bare(q) > Water + 3) Solid(CityParts.Any(Look.Site == Site.Moon || Look.Lush < .1f ? "works" : "low_house", rng), q, f, Rand(.7f, 1), Wall(Zone.Low)); } }
    }
}
