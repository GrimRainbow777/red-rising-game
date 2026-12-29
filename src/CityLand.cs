using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The land under the city: its form, its heights, and the picture that tells the ground shader where streets, squares and gardens are.</summary>
public sealed partial class CityPlan
{
    /// <summary>False for decks and platforms, where nothing but the floors carries a city.</summary>
    public bool Ground => Look.Site is not (Site.Deck or Site.Platforms);
    public readonly List<(Vector2 At, float Size)> Isles = [];
    /// <summary>Holes in the rock above a cavern, and the mouths that throw fire, ice or lava.</summary>
    public readonly List<(Vector2 At, float Size, float Y)> Shafts = [], Vents = [];
    readonly List<(Vector2 At, float Size, float Depth)> bowls = [], lakes = [];

    void Form()
    {
        Centre = Vector2.Zero;
        switch (Look.Site)
        {
            case Site.Coast: Water = 0; Centre = -Ahead * R * .12f; break;
            case Site.Volcano: Water = 0; foreach (var (x, y, s) in new[] { (-.9f, 2.6f, 620f), (1.5f, 3.4f, 900f), (-2.6f, 1.2f, 500f) }) Vents.Add((Local(x * R, y * R), s, 0)); break;
            case Site.Ice: Water = 0; for (int i = 0; i < 7; i++) { float a = -1.1f + i * .36f; Vents.Add((Local(MathF.Sin(a) * R * Rand(1.5f, 3.4f), MathF.Cos(a) * R * Rand(1.5f, 3.2f)), Rand(.6f, 1.4f), 0)); } break;
            case Site.Garden: Water = -1.5f; foreach (var (x, y, s) in new[] { (.42f, .02f, .17f), (-.44f, .16f, .15f), (.2f, .66f, .2f), (-.28f, -.66f, .15f), (.62f, -.6f, .16f) }) lakes.Add((Local(x * R, y * R), s * R, 9)); break;
            case Site.Canyon: Water = 0; break;
            case Site.Cavern: for (int i = 0; i < 5; i++) Shafts.Add((Local(R * (i == 0 ? .1f : .75f * MathF.Cos(i * 1.6f + .5f)), R * (i == 0 ? .42f : .75f * MathF.Sin(i * 1.6f + .5f))), i == 0 ? 34 : Rand(14, 24), 0)); break;
            case Site.Moon: for (int i = 0; i < 26; i++) bowls.Add((Vector2.FromAngle(Rand(0, MathF.Tau)) * R * Rand(1.4f, 7), Rand(90, 620), Rand(.12f, .2f))); break;
            case Site.Islands:
                Water = 0; Isles.Add((Centre, R * .60f)); float turn = Rand(0, MathF.Tau);
                for (int i = 0; i < 7; i++) Isles.Add((Vector2.FromAngle(turn + i * MathF.Tau / 7 + Rand(-.15f, .15f)) * R * Rand(.92f, 1.12f), R * Rand(.17f, .29f)));
                for (int i = 0; i < 9; i++) lakes.Add((Vector2.FromAngle(Rand(0, MathF.Tau)) * R * Rand(2, 6.5f), Rand(120, 480), 0)); break;   // empty green islands farther out
            case Site.Layers:
                Floor(Local(-.62f * R, .10f * R), .27f * R, .27f * R, 42, 9); Floor(Local(.66f * R, -.04f * R), .25f * R, .25f * R, 46, 9); Floor(Local(.42f * R, .62f * R), .26f * R, .24f * R, 58, 9); Floor(Local(-.40f * R, .66f * R), .22f * R, .22f * R, 62, 8);
                Floor(Local(0, .16f * R), .45f * R, .42f * R, 74, 14); Floor(Local(0, .24f * R), .25f * R, .24f * R, 150, 12);
                Bridge(4, 0); Bridge(4, 1); Bridge(4, 2); Bridge(4, 3); break;
            case Site.Platforms:
                Water = 0; Floor(Centre, R * .50f, R * .50f, 30, 8); for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6 + .45f, s = R * (i % 2 == 0 ? .26f : .20f); Floor(Local(MathF.Sin(a) * R * .88f, MathF.Cos(a) * R * .88f), s, s, i % 2 == 0 ? 24 : 38, 6); Bridge(0, i + 1); } break;
            case Site.Deck when Region == 18:
                Floor(Centre, R * .56f, R * .56f, 0, 16); for (int i = 0; i < 6; i++) { float a = (i + .5f) * MathF.Tau / 6; Floor(Local(MathF.Sin(a) * R * .96f, MathF.Cos(a) * R * .96f), R * .24f, R * .24f, i % 2 == 0 ? 0 : -26, 8); Bridge(0, i + 1); } break;
            case Site.Deck when Region == 27:
                Floor(Centre, R * .34f, R * 1.15f, 0, 4, 24); for (int i = 0; i < 6; i++) { int side = i % 2 * 2 - 1; Floor(Local(side * R * .66f, (i / 2 - 1) * R * .70f), R * .22f, R * .25f, i / 2 == 1 ? -18 : 10, 4, 14); Bridge(0, i + 1); } break;
            case Site.Deck:
                // A piece of the great ring, with hanging docks on both sides.
                Floor(Centre, R * 1.35f, R * .36f, 0, 4, 28); for (int i = 0; i < 6; i++) { int side = i % 2 * 2 - 1; Floor(Local((i / 2 - 1) * R * .86f, side * R * .72f), R * .27f, R * .25f, side < 0 ? -22 : 16, 4, 20); Bridge(0, i + 1); } break;
        }
    }
    /// <summary>Adds a level floor with four or more corners. Four corners make a long deck with cut edges.</summary>
    void Floor(Vector2 mid, float wide, float deep, float y, int corners, float cut = 0)
    {
        Vector2[] rim = corners == 4
            ? [new(-wide + cut, -deep), new(wide - cut, -deep), new(wide, -deep + cut), new(wide, deep - cut), new(wide - cut, deep), new(-wide + cut, deep), new(-wide, deep - cut), new(-wide, -deep + cut)]
            : [.. Enumerable.Range(0, corners).Select(i => Vector2.FromAngle((i + .5f) * MathF.Tau / corners) * new Vector2(wide, deep) * (Look.Site == Site.Layers ? Rand(.92f, 1.04f) : 1))];
        rim = [.. rim.Select(p => mid + Right * p.X + Ahead * p.Y)]; var a = rim[1] - rim[0]; if (a.Cross(rim[2] - rim[1]) < 0) Array.Reverse(rim);
        Plates.Add(new(rim, mid, rim.Max(p => p.DistanceTo(mid)), y, Look.Site == Site.Layers ? y : 26));
    }
    /// <summary>A bridge between two floors, from edge to edge.</summary>
    void Bridge(int a, int b)
    {
        var (p, q) = (Plates[a], Plates[b]); var u = p.Mid; var v = q.Mid;
        // A long deck is left at the point beside the other floor, not from its middle.
        if (p.Rim.Length == 8 && Look.Site == Site.Deck) { var side = Region == 27 ? Ahead : Right; u = p.Mid + side * (q.Mid - p.Mid).Dot(side); }
        Vector2 Out(Plate k, Vector2 from, Vector2 to) { float lo = 0, hi = 1; for (int i = 0; i < 18; i++) { float m = (lo + hi) / 2; if (k.Has(from.Lerp(to, m), 5)) lo = m; else hi = m; } return from.Lerp(to, lo); }
        var s = Out(p, u, v); var e = Out(q, v, u); if (s.DistanceTo(e) < 6) return; Bridges.Add((s, e, 18, p.Y, q.Y)); Streets.Add(new([s, e], -24));
    }

    // ------------------------------------------------------------ heights

    static float Step(float x, float sharp) { float i = MathF.Floor(x), f = x - i; return i + Smooth(1 - sharp, 1, f); }
    float Land(Vector2 p)
    {
        var c = p - Centre; float d = c.Length(), up = c.Dot(Ahead), side = c.Dot(Right), x = p.X, z = p.Y, wild = Smooth(R * 1.02f, R * 1.9f, d), hills = noise.Hills(x / 900, z / 900, 5) - .5f, far = Smooth(R * 2.2f, R * 6, d);
        switch (Look.Site)
        {
            case Site.Canyon:
            {
                float line = 170 * MathF.Sin(up / 1700 + .4f) + 60 * MathF.Sin(up / 520), off = Math.Abs(side - line), wall = R * 1.02f + 90 * noise.Ridges(x / 420, z / 420, 4) + 160 * (noise.At(up / 900, side > line ? 3 : 9) - .5f);
                float rise = Math.Max(0, off - wall), cliff = Smooth(0, 260, rise), rock = 640 * cliff + 420 * Smooth(520, 1500, rise); rock = Mathf.Lerp(rock, Step(rock / 95, .35f) * 95, .75f) + (noise.Ridges(x / 170, z / 170, 4) - .4f) * 90 * Smooth(0, 200, rise);
                float river = Math.Abs(side - line * .8f - R * .17f - 40 * MathF.Sin(up / 300)), bed = Smooth(46, 26, river);
                return Mathf.Lerp(7 + 6 * wild * noise.At(x / 200, z / 200) + 10 * Smooth(0, 400, off), -8, bed) + rock;
            }
            case Site.Cavern:
            {
                float n = noise.Hills(x / 90, z / 90, 4), edge = R * (1.12f + .16f * MathF.Sin(MathF.Atan2(c.Y, c.X) * 3 + 1) + .1f * (noise.At(x / 120, z / 120) - .5f)), s = Smooth(edge - 30, edge + 130, d);
                float y = 2 * (n - .5f) * Smooth(R * .8f, R * 1.1f, d) + 190 * s + 26 * (noise.Ridges(x / 60, z / 60, 3) - .4f) * s; foreach (var (at, size, _) in Shafts.Skip(1)) y -= 60 * Smooth(size, size * .7f, p.DistanceTo(at)) * 0; return y;
            }
            case Site.Slope:
            {
                // Terraces climb from the first view to the estates. Behind them the mountain goes on, and in front the land falls away to the clouds.
                float t = up / R, climb = 150 * Smooth(-.75f, 1.0f, t) + 24 * (noise.At(side / 420, 5) - .5f), step = 25, ledge = Step(climb / step, .13f) * step, inside = Smooth(R * 1.15f, R * .95f, Math.Max(d, Math.Abs(side)));
                float peak = Region == 0 ? 2100 : 1100, mount = peak * Smooth(R * 1.0f, R * 8.5f, up + Math.Abs(side) * -.22f) + 260 * noise.Ridges(x / 1500, z / 1500, 5) * wild * Smooth(-R, R * 2, up + Math.Abs(side));
                // The main square and the palace each lie on a broad terrace of their own.
                float square = MathF.Floor((150 * Smooth(-.75f, 1.0f, 0) + 5) / step) * step; ledge = Mathf.Lerp(ledge, square, Smooth(145, 112, d));
                float seat = MathF.Floor((150 * Smooth(-.75f, 1.0f, .34f) + 5) / step) * step; ledge = Mathf.Lerp(ledge, seat, Smooth(150, 118, Math.Abs(side)) * Smooth(.19f, .22f, t) * Smooth(.50f, .47f, t));
                float drop = 620 * Smooth(-R * 1.02f, -R * 3.2f, up) + 260 * Smooth(R * 1.1f, R * 3.6f, Math.Abs(side)) * Smooth(R, -R, up);
                return Mathf.Lerp(climb, ledge, inside) + mount - drop + hills * 130 * wild;
            }
            case Site.Crater:
            {
                float a = MathF.Atan2(c.Y, c.X), rim = R * (Region == 28 ? 1.75f : 1.9f) * (1 + .1f * MathF.Sin(a * 3 + Region) + .06f * MathF.Sin(a * 5)), k = d / rim, crest = k < 1 ? Smooth(.72f, 1, k) : Mathf.Lerp(.28f, 1, MathF.Exp(-(k - 1) * 3.2f));
                return 4 + crest * (Region is 7 or 9 ? 260 : 360) * (.75f + .5f * noise.Ridges(x / 700, z / 700, 5)) + hills * 40 * wild + Dents(p, wild) + 500 * far * noise.Ridges(x / 4200, z / 4200, 4);
            }
            case Site.Coast:
            {
                float shore = .56f * R + 170 * (noise.Hills(side / 800, 3, 3) - .5f) - Math.Abs(side) * .06f, t = shore - up, y = 9 * Smooth(-10, 70, t) - 16 * Smooth(20, -140, t);
                // Two arms of land hold the bay, and hills stand on the horizon.
                float arm = Smooth(R * 1.1f, R * 2.3f, Math.Abs(side)) * Smooth(R * 2.9f, R * 1.0f, up); y += arm * (150 * noise.Ridges(x / 900, z / 900, 5) + 14);
                return y + wild * Smooth(100, -900, up) * 190 * noise.Ridges(x / 1300, z / 1300, 5) + 620 * far * noise.Ridges(x / 5200, z / 5200, 5) * Smooth(.25f, .8f, noise.At(x / 7000 + 3, z / 7000));
            }
            case Site.Islands:
            {
                float y = -22; foreach (var (at, size) in Isles) { float e = size * (1.03f + .09f * MathF.Sin(MathF.Atan2(p.Y - at.Y, p.X - at.X) * 4 + at.X)); y = Math.Max(y, 7.5f * Smooth(e + 26, e - 34, p.DistanceTo(at)) - 14 * Smooth(e, e + 170, p.DistanceTo(at)) - 1.2f); }
                foreach (var (at, size, _) in lakes) { float e = p.DistanceTo(at) / size; if (e < 1.25f) y = Math.Max(y, (1 - e * e) * size * (.25f + .5f * noise.Ridges(x / 400, z / 400, 4)) - 4); }
                return y;
            }
            case Site.Volcano:
            {
                float y = 10 + hills * 60 * wild; foreach (var (at, size, _) in Vents) { float e = p.DistanceTo(at) / size; y = Math.Max(y, (MathF.Exp(-e * 1.25f) * 1.32f - .10f) * size * .78f * (.86f + .3f * noise.Ridges(x / 260, z / 260, 4)) - Math.Max(0, .13f - e) * size * 3.4f + 6); }
                foreach (var (o, w) in new[] { (R * .50f, 20f), (-R * .78f, 28f), (R * 1.35f, 42f) }) { float river = Math.Abs(side - o - 90 * MathF.Sin(up / 330 + o) - 40 * MathF.Sin(up / 120)); y = Mathf.Lerp(y, -7, Smooth(w * 1.9f, w * .8f, river) * Smooth(R * 2.3f, R * 1.7f, up)); }
                return y + 340 * far * noise.Ridges(x / 3000, z / 3000, 5);
            }
            case Site.Cliff:
            {
                // The city lies at the foot of the great scarp and on three broad steps cut into it.
                float face = R * .30f + 80 * (noise.Hills(side / 500, 7, 4) - .5f), t = up - face, y = 5; foreach (var (at, height) in new[] { (0f, 48f), (190f, 52f), (390f, 58f), (640f, 330f) }) y += height * Smooth(at, at + height * .55f, t + 14 * (noise.Ridges(x / 90, z / 90, 3) - .4f));
                return y + hills * 90 * wild * Smooth(0, 700, Math.Abs(t)) + 160 * far * noise.Ridges(x / 2600, z / 2600, 4) + (noise.Ridges(x / 130, z / 130, 4) - .4f) * 26 * Smooth(600, 760, t) * Smooth(1100, 800, t);
            }
            case Site.Ice:
            {
                float y = 6 + hills * 46 * wild; foreach (var (o, w, s) in new[] { (R * .72f, 60f, 1f), (-R * .95f, 44f, -1f), (R * 1.7f, 90f, .5f) }) { float crack = Math.Abs(side - o - s * 120 * MathF.Sin(up / 520 + o) - 36 * (noise.Ridges(x / 160, z / 160, 3) - .4f)); y = Mathf.Lerp(y, -14, Smooth(w * 1.25f, w, crack)) + 12 * Smooth(w * 3, w * 1.3f, crack) * Smooth(w, w * 1.3f, crack) * wild; }
                return y + 260 * far * noise.Ridges(x / 1900, z / 1900, 5) + 22 * wild * noise.Ridges(x / 260, z / 260, 3);
            }
            case Site.Moon: return 3 + hills * 100 * wild + Dents(p, wild) + 160 * far * noise.Ridges(x / 1500, z / 1500, 4) - Math.Max(0, d - R) * Math.Max(0, d - R) / 52000;   // a small moon: the ground curves away
            case Site.Garden:
            {
                float y = 3 + 5 * (noise.At(x / 300, z / 300) - .4f) + hills * 90 * wild; foreach (var (at, size, deep) in lakes) { float e = p.DistanceTo(at) / size * (1 + .16f * MathF.Sin(MathF.Atan2(p.Y - at.Y, p.X - at.X) * 3 + size)); y = Mathf.Lerp(y, -deep, Smooth(1.12f, .8f, e)); }
                return y + 420 * far * noise.Ridges(x / 3300, z / 3300, 5);
            }
            case Site.Layers: { float rift = Math.Abs(up + R * .60f + 60 * MathF.Sin(side / 260)); return 2 - 120 * Smooth(74, 52, rift) * Smooth(R * 1.15f, R * .9f, Math.Abs(side)) + 140 * far * noise.Ridges(x / 2200, z / 2200, 4); }
            case Site.Platforms or Site.Deck: return -60;
            default: return 4 + 5 * (noise.At(x / 340, z / 340) - .5f) + hills * 120 * wild + 900 * far * MathF.Pow(noise.Ridges(x / 4600, z / 4600, 5), 1.5f) + (World == World.Mercury ? Dents(p, wild) : 0);
        }
    }
    World World => Info.World;
    float Dents(Vector2 p, float wild)
    {
        if (World is World.Earth or World.Venus || wild <= 0) return 0; if (bowls.Count == 0) for (int i = 0; i < 22; i++) bowls.Add((Vector2.FromAngle(i * 2.4f + Region) * R * (2 + i * .35f), 110 + i * 97 % 420, .13f));
        float y = 0; foreach (var (at, size, deep) in bowls) { float e = p.DistanceTo(at) / size; if (e < 1.7f) y += (e < 1 ? e * e * 1.25f - 1 : .25f * MathF.Exp(-(e - 1) * 5)) * size * deep; } return y * wild;
    }
    /// <summary>The rock above a cavern.</summary>
    public float Roof(Vector2 p)
    {
        float d = (p - Centre).Length(), y = 150 - 46 * (d / R) * (d / R) * .8f - 34 * noise.Ridges(p.X / 85, p.Y / 85, 4) - 22 * MathF.Pow(noise.At(p.X / 26, p.Y / 26), 6);
        foreach (var (at, size, _) in Shafts) y += 420 * Smooth(size * 1.25f, size * .9f, p.DistanceTo(at)); return y;
    }

    // ------------------------------------------------------------ the grid

    /// <summary>The ground is one grid of triangles, fine under the city and wide at the horizon. Everything stands on these triangles and not on the formula, so nothing floats.</summary>
    public float[] Lines = [], Heights = []; int half; float cell, core, grow;
    void Survey()
    {
        cell = Look.Under ? 6 : 10; core = Look.Under ? R * 1.5f : R * 1.18f + 40; grow = 1.13f; float reach = Look.Under ? R * 1.9f : Look.Site is Site.Deck or Site.Platforms ? R * 1.4f : Math.Min(15000, Math.Max(9000, Look.Sight));
        var l = new List<float> { 0 }; float w = cell; while (l[^1] < reach) { l.Add(l[^1] + w); if (l[^1] > core) w *= grow; } half = l.Count - 1; int n = half * 2 + 1;
        Lines = new float[n]; for (int i = 0; i <= half; i++) { Lines[half + i] = l[i]; Lines[half - i] = -l[i]; }
        Heights = new float[n * n]; if (!Ground) { Array.Fill(Heights, -60f); return; }
        if (World is World.Mars or World.Mercury or World.Luna) Dents(new(1e6f, 0), 1);   // fills the list once, before several threads read it
        Parallel.For(0, n, j => { for (int i = 0; i < n; i++) Heights[j * n + i] = Land(new(Lines[i], Lines[j])); });
    }
    int Index(float x) { int inner = (int)(core / cell) , i; float a = Math.Abs(x); if (a < inner * cell) i = (int)(a / cell); else { i = Math.Min(inner, half - 1); while (i < half - 1 && Lines[half + i + 1] <= a) i++; } return x >= 0 ? half + Math.Min(i, half - 1) : half - Math.Min(i, half - 1) - 1; }
    /// <summary>The height of the ground itself, without the floors above it.</summary>
    public float Bare(Vector2 p)
    {
        int n = Lines.Length, i = Index(p.X), j = Index(p.Y); float x = Math.Clamp((p.X - Lines[i]) / (Lines[i + 1] - Lines[i]), 0, 1), z = Math.Clamp((p.Y - Lines[j]) / (Lines[j + 1] - Lines[j]), 0, 1), a = Heights[j * n + i], b = Heights[j * n + i + 1], c = Heights[(j + 1) * n + i], d = Heights[(j + 1) * n + i + 1];
        return x + z < 1 ? a + (b - a) * x + (c - a) * z : d + (c - d) * (1 - x) + (b - d) * (1 - z);
    }
    /// <summary>Where a person would stand: on the highest floor here, or on the ground.</summary>
    public float Y(Vector2 p) { float y = Ground ? Bare(p) : -60; foreach (var k in Plates) if (k.Y > y && k.Has(p)) y = k.Y; return y; }
    float Slope(Vector2 p) { const float e = 9; return MathF.Max(Math.Abs(Bare(p + new Vector2(e, 0)) - Bare(p - new Vector2(e, 0))), Math.Abs(Bare(p + new Vector2(0, e)) - Bare(p - new Vector2(0, e)))) / (2 * e); }

    // ------------------------------------------------------------ the picture of the plan

    public const int Pixels = 2048; public float Half => R * 1.3f;
    /// <summary>
    /// R: how far a point is inside a block, in steps of an eighth of a meter around 128, so that a street is below it. G: how green the block is.
    /// B: the same measure as R for the country roads outside. A: the paving, from bare soil over plain stone to the mosaics of the squares.
    /// </summary>
    public byte[] Paint()
    {
        var px = new byte[Pixels * Pixels * 4]; float k = Pixels / (2 * Half); const int band = 16; var rows = Blocks.Select(b => (Block: b, Top: (int)((b.Corners.Min(c => c.Y) - 17 + Half) * k), Bottom: (int)((b.Corners.Max(c => c.Y) + 17 + Half) * k))).ToArray(); var roads = Roads().ToArray();
        Parallel.For(0, Pixels / band, part =>
        {
            int from = part * band, to = from + band;
            foreach (var (b, top, bottom) in rows)
            {
                if (bottom < from || top >= to) continue; var c = b.Corners; var nx = new float[4]; var ny = new float[4]; var o = new float[4];
                for (int i = 0; i < 4; i++) { var d = (c[(i + 1) % 4] - c[i]).Normalized(); nx[i] = -d.Y; ny[i] = d.X; o[i] = -(nx[i] * c[i].X + ny[i] * c[i].Y); }
                int x0 = Math.Max(0, (int)((c.Min(q => q.X) - 17 + Half) * k)), x1 = Math.Min(Pixels - 1, (int)((c.Max(q => q.X) + 17 + Half) * k)); byte green = (byte)(b.Green * 255), paved = (byte)(b.Paved * 255);
                for (int y = Math.Max(from, top); y < Math.Min(to, bottom + 1); y++) for (int x = x0; x <= x1; x++)
                {
                    float px1 = (x + .5f) / k - Half, py = (y + .5f) / k - Half, d = Math.Min(Math.Min(nx[0] * px1 + ny[0] * py + o[0], nx[1] * px1 + ny[1] * py + o[1]), Math.Min(nx[2] * px1 + ny[2] * py + o[2], nx[3] * px1 + ny[3] * py + o[3]));
                    if (d <= -16) continue; int v = Math.Clamp((int)(128 + d * 8), 1, 255), at = (y * Pixels + x) * 4; if (v <= px[at]) continue; px[at] = (byte)v; if (v > 100 || px[at + 3] == 0) { px[at + 1] = green; px[at + 3] = paved; }
                }
            }
            foreach (var (a, e, w) in roads)
            {
                float top = (Math.Min(a.Y, e.Y) - w - 16 + Half) * k, bottom = (Math.Max(a.Y, e.Y) + w + 16 + Half) * k; if (bottom < from || top >= to) continue; var d = e - a; float len = d.LengthSquared();
                int x0 = Math.Max(0, (int)((Math.Min(a.X, e.X) - w - 16 + Half) * k)), x1 = Math.Min(Pixels - 1, (int)((Math.Max(a.X, e.X) + w + 16 + Half) * k));
                for (int y = Math.Max(from, (int)top); y < Math.Min(to, (int)bottom + 1); y++) for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2((x + .5f) / k - Half, (y + .5f) / k - Half); float t = Math.Clamp((p - a).Dot(d) / len, 0, 1), s = w - p.DistanceTo(a + d * t); int v = Math.Clamp((int)(128 + s * 8), 0, 255), at = (y * Pixels + x) * 4 + 2; if (v > px[at]) px[at] = (byte)v;
                }
            }
        });
        return px;
    }
    /// <summary>Streets as short pieces with half their width. They paint the ways that no block has beside it, such as the last piece of an avenue that leaves the city.</summary>
    readonly List<(Vector2, Vector2, float)> aprons = [];
    IEnumerable<(Vector2, Vector2, float)> Roads() { foreach (var a in aprons) yield return a; foreach (var s in Streets) if (s.Width > 0) for (int i = 0; i + 1 < s.Line.Length; i++) if (s.Line[i].DistanceSquaredTo(s.Line[i + 1]) > .01f) yield return (s.Line[i], s.Line[i + 1], s.Width * .5f - 1.5f); }
}
