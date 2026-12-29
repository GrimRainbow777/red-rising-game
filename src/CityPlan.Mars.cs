using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Mars without Lykos and Agea: the mountain of the eagle, coasts and islands of the northern sea, mines, garrisons, foundries and the white hills of the east.</summary>
public sealed partial class CityPlan
{
    /// <summary>Tools for towns that follow a shore, a rim or a hill instead of a street plan.</summary>
    abstract class Mars(CityPlan plan) : Place(plan)
    {
        protected Vector2 Turned(Vector2 mid, float degrees, float far) { var (s, c) = MathF.SinCos(MapGeo.Rad(degrees)); return mid + (P.Right * s + P.Ahead * c) * far; }
        /// <summary>A street along a part of a circle. Degrees count from the axis, clockwise.</summary>
        protected void Arc(Vector2 mid, float radius, float from, float to, float wide) { int n = Math.Max(6, (int)(Math.Abs(to - from) / 6)); P.Streets.Add(new([.. Enumerable.Range(0, n + 1).Select(i => Turned(mid, Mathf.Lerp(from, to, i / (float)n), radius))], wide)); }
        /// <summary>A ring of blocks around a point that look at it. Zone says what each of them is.</summary>
        protected void Belt(Vector2 mid, float radius, float from, float to, int count, float wide, float deep, Func<int, Zone?> zone, bool outward = false) { for (int i = 0; i < count; i++) if (zone(i) is { } z) { var at = Turned(mid, Mathf.Lerp(from, to, (i + .5f) / count), radius); P.Plot(z, at, wide, deep, outward ? at - mid : mid - at); } }
        /// <summary>A quay of stone from the shore into deep water.</summary>
        protected void Quay(Vector2 from, Vector2 to, float wide, float y) { var d = (to - from).Normalized(); var s = Side(d) * wide / 2; Vector2[] rim = [from - s, to - s, to + s, from + s]; if ((rim[1] - rim[0]).Cross(rim[2] - rim[1]) < 0) Array.Reverse(rim); var mid = (from + to) / 2; P.Plates.Add(new(rim, mid, rim.Max(p => p.DistanceTo(mid)), y, 26)); }
        /// <summary>A bank of cut stone between a street and the water. Edge gives its rim over the water, and inner the side of the street.</summary>
        protected static void Kerb(CityMesh m, int parts, Func<float, Vector2> edge, Func<float, Vector2> inner, float y)
        {
            for (int i = 0; i < parts; i++)
            {
                float t = i / (float)parts, u = (i + 1f) / parts; Vector2 a = edge(t), b = edge(u), c = inner(u), d = inner(t); bool right = (b - a).Cross(d - a) > 0; m.Mark = new(.9f, .5f, 0, 0); if (right) m.Wall(b, a, -9, y, "ashlar"); else m.Wall(a, b, -9, y, "ashlar");
                m.Mark = new(.95f, .3f, 0, 0); m.Level(right ? [a, b, c, d] : [d, c, b, a], y, "paving"); var e = a.Lerp(d, .06f); var f = b.Lerp(c, .06f); m.Bar(new(e.X, y + .5f, e.Y), new(f.X, y + .5f, f.Y), .5f, 1, "concrete");
            }
        }
        /// <summary>The wall of forts along a line of points, its outside to the right of someone who walks along it.</summary>
        protected void Line(IReadOnlyList<Vector2> line, int gate) { P.Rampart.Clear(); float len = 0; for (int i = 0; i + 1 < line.Count; i++) len += line[i].DistanceTo(line[i + 1]); Vector2[] all = [.. line]; int n = (int)(len / 24); for (int i = 0; i < n; i++) { var (p, d) = Along(all, (i + .5f) * 24); if (P.Bare(p) > P.Water + 1.5f && P.Slope(p) < .5f) P.Rampart.Add((p, new(-d.Y, d.X), i == gate * n / 100)); } }
        protected void Say(Zone z, Vector2 at, float radius, float high, string name, string text) => P.Spots.Add(new(z, P.At(at), radius, high, name, text));
        protected static float Bell(float x, float wide) => MathF.Exp(-x * x / (wide * wide));
        public override bool Trams => false;
    }

    /// <summary>Olympus Mons: a high hall on a cliff over a sea of clouds, a road that climbs to it through two stone eagles, and birch woods up to the snow.</summary>
    sealed class Olympus(CityPlan plan) : Mars(plan)
    {
        public override float SnowLine => Foot + 330; const float Foot = 300; Vector2 Spur => L(-.16f, .30f);
        public override void Form()
        {
            P.Centre = Vector2.Zero; foreach (var (x, y, size) in new[] { (.02f, -.70f, 78f), (.34f, -.34f, 84f), (.62f, .02f, 82f), (.40f, .30f, 74f), (-.20f, -.62f, 50f) }) P.level.Add((L(x, y), size, Raw(L(x, y)))); foreach (var (x, y) in homes) P.level.Add((L(x, y), 38, Raw(L(x, y))));
        }
        static readonly (float X, float Y)[] homes = [(.24f, -.66f), (.42f, -.62f), (.62f, -.52f), (.60f, -.26f), (.84f, -.30f), (.88f, -.04f), (.84f, .28f), (.62f, .42f), (.88f, .58f), (.60f, .74f), (.34f, .66f), (.10f, -.36f), (.16f, -.10f)];
        public override float Land(Vector2 p) => P.Leveled(p, Raw(p));
        float Raw(Vector2 p)
        {
            var (x, y) = Axes(p); x /= R; y /= R; float t = x + .16f * y, rough = Ridges(p, 420) - .4f;
            // The land falls to the left into the clouds, and climbs to the right for as long as one can see.
            float h = Foot + 10 + 175 * Smooth(-.25f, 1.15f, t) + 2600 * Smooth(1.0f, 9f, t) + 90 * Math.Max(0, t - 1) - 620 * Smooth(-.24f, -1.5f, t + .10f * MathF.Sin(y * 4)) + rough * (30 + 210 * Smooth(1.05f, 2, Math.Abs(t)));
            // The spur: a nose of rock with sheer sides, grown out of the slope behind it.
            var (sx, sy) = Axes(p - (Spur - P.Centre)); float back = Smooth(120, 900, sy), wide = 104 + 420 * back + 30 * (Ridges(p, 130, 4) - .4f), e = Math.Max(Math.Abs(sx - 190 * back) / wide, (-sy) / 196 + .10f * (Ridges(p, 80, 3) - .4f)), top = Foot + 176 + 420 * Smooth(210, 1500, sy) + 60 * back * rough;
            return Mathf.Lerp(h, Math.Max(h, top), Smooth(1.34f, .97f, e)) + Smooth(1.34f, 1.2f, e) * Smooth(1, 1.1f, e) * 46 * (Ridges(p, 44, 3) - .4f);
        }
        public override void Lay()
        {
            P.Plot(Zone.Palace, Spur, 150, 330, -P.Ahead); P.Plot(Zone.Plaza, L(.02f, -.70f), 96, 96, -P.Ahead); P.Plot(Zone.Barracks, L(.34f, -.34f), 140, 104, -P.Ahead); P.Plot(Zone.Port, L(.62f, .02f), 136, 100, -P.Right); P.Plot(Zone.Market, L(-.20f, -.62f), 92, 60, P.Right); P.Plot(Zone.Mine, L(.40f, .30f), 124, 92, -P.Right);
            foreach (var (x, y) in homes) P.Plot(Zone.High, L(x, y), 62, 52, L(x, y - .4f) - L(x, y));
            Road(17, (.02f, -1.5f), (.02f, -.98f), (.02f, -.78f)); Road(15, (.02f, -.62f), (-.08f, -.50f), (-.10f, -.36f), (-.02f, -.22f), (.08f, -.24f), (.16f, -.28f)); Road(12, (.16f, -.28f), (.30f, -.20f), (.44f, -.10f), (.40f, .08f), (.24f, .16f), (.14f, .32f), (.04f, .50f), (-.10f, .56f), (-.16f, .48f)); Road(9, (.44f, -.44f), (.62f, -.40f), (.74f, -.18f), (.76f, .14f), (.72f, .40f), (.48f, .58f)); Road(9, (.02f, -.72f), (.24f, -.76f), (.44f, -.72f), (.62f, -.62f)); Road(9, (.02f, -.70f), (-.20f, -.66f));
        }
        public override bool Fill(Block b)
        {
            if (b.Zone == Zone.High) { b.Green = .5f; b.Paved = .2f; P.Solid(P.Pick(new[] { "villa_c", "villa_a", "villa_c", "plain_b" }), b.Mid, (b.Corners[0] - b.Corners[3]).Normalized(), P.Rand(1, 1.25f), P.Pick(Look.HighWalls)); return true; }
            if (b.Zone != Zone.Palace) return false; b.Green = .35f; b.Paved = .9f; var f = -P.Ahead; P.Solid("long_hall", Spur + P.Ahead * 30, f, new Vector3(2.5f, 2.9f, 1.55f), Look.HighWalls[0]); foreach (int e in new[] { -1, 1 }) { P.Solid("spire_d", Spur + P.Right * e * 84 + P.Ahead * 118, f, new Vector3(1, .95f, 1), Look.HighWalls[1]); for (int i = 0; i < 5; i++) P.Put("statue", Spur + f * (150 - i * 26) + P.Right * e * 24, Face(-P.Right * e), 1.3f); P.Put("banner_long", Spur + f * 76 + P.Right * e * 34, Face(f), 1.5f); }
            Say(Zone.Palace, Spur, 120, 100, "The high hall", "One table runs through the whole of it. Every feud of the family was sworn at its upper end."); return true;
        }
        public override void Build()
        {
            P.Build(); P.Solid("eagle_gate", L(-.10f, -.40f), -P.Ahead, 1.1f, Colors.White); P.Rampart.Clear(); Line([.. Enumerable.Range(0, 30).Select(i => L(.04f + i * .034f, -.50f + .03f * MathF.Sin(i * .30f)))], 28);
            Say(Zone.High, L(-.10f, -.40f), 46, 60, "Eagle gate", "Two stone eagles look at everybody who comes up the road. Nobody is asked to come up it.");
        }
        public override void Spread() { P.Spread(); for (int i = 0; i < 9000; i++) { var p = L(P.Rand(-.6f, 2.2f), P.Rand(-.9f, 2.4f)); if (P.Bare(p) > Foot + 420 || P.Bare(p) < Foot - 60 || P.Slope(p) > .75f || Hills(p, 260) < .42f || P.Blocks.Any(b => p.DistanceTo(b.Mid) < Math.Max(b.Wide, b.Deep) * .62f) || P.Blocked(p)) continue; P.Put(P.Chance(.75f) ? "tree_b" : "cypress", p, P.Rand(0, 6), P.Chance(.75f) ? new Vector3(.85f, 1.6f, .85f) * P.Rand(.9f, 1.6f) : Vector3.One * P.Rand(1.8f, 2.8f), P.Chance(.22f) ? new Color("b99a3c") : Look.Green * P.Rand(.8f, 1.2f)); } }
        public override bool Air => true; public override IReadOnlyList<Stop> Stops() => [View(.02f, .02f, -6, 4, 860) with { Lift = 96, Widest = 1900 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "eagle_gate" => ("Eagle gate", "Two stone eagles look at everybody who comes up the road."), "villa_a" or "villa_c" or "plain_b" => ("House of a bannerman", "Close enough to be called at night, and far enough to be forgotten by day."), _ => base.Tell(model) };
    }

    /// <summary>Arcadia: fields like a patched blanket down to a white beach, three silos that can be seen from every one of them, a small harbor, and masts from which somebody watches the shore.</summary>
    sealed class Arcadia(CityPlan plan) : Mars(plan)
    {
        float Shore(float x) => R * .66f + 60 * MathF.Sin(x / 310) + 26 * MathF.Sin(x / 97);
        static readonly float[] canals = [-1.02f, -.44f, .44f, 1.02f];
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; }
        public override float Land(Vector2 p)
        {
            var (x, y) = Axes(p); float t = Shore(x) - y, h = 6.5f * Smooth(-4, 60, t) - 15 * Smooth(18, -150, t) + 2.5f * (Hills(p, 260) - .5f) * Smooth(40, 160, t) + 170 * Smooth(R * 1.5f, R * 5, -y + Math.Abs(x) * .4f) * Hills(p, 1500);
            if (t > -20) foreach (float c in canals) h = Mathf.Lerp(h, -5, Smooth(13, 8, Math.Abs(x - c * R - 8 * MathF.Sin(y / 140))) * Smooth(-R * 2.4f, -R * 2.2f, y)); return h;
        }
        public override void Lay()
        {
            P.Plot(Zone.Plaza, L(0, .22f), 84, 84, -P.Ahead); P.Plot(Zone.Market, L(-.19f, .24f), 116, 70, P.Right); P.Plot(Zone.Port, L(.24f, .46f), 140, 104, -P.Ahead); P.Plot(Zone.Barracks, L(.25f, .20f), 150, 108, -P.Right); P.Plot(Zone.Palace, L(-.22f, .47f), 128, 100, -P.Ahead); P.Plot(Zone.Mine, L(.74f, .12f), 150, 110, -P.Right);
            foreach (var (x, y) in new[] { (-.10f, .08f), (.10f, .08f), (-.23f, .09f), (-.10f, .355f), (.09f, .36f), (-.34f, .22f) }) P.Plot(Zone.Middle, L(x, y), 74, 62, P.Centre - L(x, y)); foreach (var (x, y) in new[] { (-.72f, .40f), (-.72f, -.16f), (.72f, -.30f), (0, -.46f), (-.30f, -.72f), (.26f, -.98f) }) P.Plot(Zone.Low, L(x, y), 84, 60, P.Ahead);
            Road(20, (0, -1.9f), (0, -.5f)); Road(20, (0, -.5f), (0, .16f)); foreach (float y in new[] { -1.16f, -.58f, -.02f }) { Road(9, (-1.6f, y), (-.5f, y), (0, y), (.5f, y), (1.6f, y)); foreach (float c in canals) { var a = L(c, y) - P.Right * 16; var b = L(c, y) + P.Right * 16; P.Bridges.Add((a, b, 10, P.Bare(a), P.Bare(b))); } } Road(8, (-.4f, .30f), (-.10f, .29f), (.12f, .29f), (.34f, .34f)); Road(8, (-.73f, -.1f), (-.72f, .32f)); Road(8, (.72f, -.24f), (.72f, .02f));
        }
        /// <summary>Whitewashed houses with red barns between them. The fields belong to somebody else.</summary>
        public override bool Fill(Block b)
        {
            if (b.Zone is not (Zone.Middle or Zone.Low)) return false; b.Green = .5f; b.Paved = .15f; int n = b.Zone == Zone.Middle ? 3 : 4; for (int i = 0; i < n; i++) for (int j = 0; j < 3; j++) { var at = b.At((i + .5f) / n, (j + .5f) / 3); bool barn = (i + j * 2) % 5 == 1; P.Solid(barn ? "farm_barn" : P.Chance(.5f) ? "plain_a" : "plain_b", at, Street(b, at), barn ? .8f : new Vector3(.95f, 1.15f, .95f).X, barn ? new Color("b4492f") : P.Pick(Look.HighWalls)); } return true;
        }
        public override void Build()
        {
            P.Build(); Color[] grain = [new("f2c64a"), new("d8c040"), new("7fae38"), new("4f8f30"), new("b4c04a"), new("d99a3a"), new("5f9f3c")];
            // Every field is one crop. Hedges stand between them.
            for (int i = -15; i <= 15; i++) for (int j = -17; j <= 6; j++)
            {
                var mid = P.Local(i * 124, j * 86 + 20); if (!Dry(mid, 70) || P.Blocks.Any(b => Math.Abs((b.Mid - mid).Dot(P.Right)) < b.Wide / 2 + 62 && Math.Abs((b.Mid - mid).Dot(P.Ahead)) < Math.Max(b.Deep, b.Wide) / 2 + 42) || P.Blocked(mid)) continue; var tint = grain[(i * 7 + j * 5 + (i * j & 3) + 700) % grain.Length] * P.Rand(.9f, 1.08f);
                for (int k = 0; k < 4; k++) { var q = mid + P.Right * (k % 2 * 60 - 30) + P.Ahead * (k / 2 * 40 - 20); if (!Dry(q, 26) || Math.Abs(Axes(q).Side) < 40 || P.Blocked(q)) continue; P.Put("farm_field", q, Face(P.Ahead), new Vector3(1, .8f + (i + j & 1) * .5f, 1), tint); }
                for (int k = -4; k <= 4; k++) { var q = mid + P.Right * k * 13 + P.Ahead * 43; if (Dry(q, 6) && !P.Blocked(q) && P.Chance(.8f)) P.Tree(q, P.Rand(.45f, .8f)); } if (i % 3 == 0 && j % 4 == 0) P.Solid("farm_barn", mid + P.Ahead * 41 + P.Right * 20, -P.Ahead, 1, new Color("a8503a"));
            }
            bool Dry(Vector2 q, float reach) { var (x, y) = Axes(q); return Shore(x) - y > reach + 60 && canals.All(c => Math.Abs(x - c * R - 8 * MathF.Sin(y / 140)) > reach * .5f + 14); }
            for (int i = 0; i < 3; i++) P.Solid("silo_a", L(-.62f + i * .115f, .52f), -P.Ahead, 1.45f, Look.HighWalls[i % 3]); Say(Zone.Works, L(-.50f, .52f), 130, 86, "The three silos", "A harvest from here feeds ten mines. The people who cut it get their bread from a counter, like everybody else.");
            // A white beach, and nobody on it.
            for (int i = -9; i <= 9; i++) { float x = i * .17f; var p = P.Local(x * R, Shore(x * R) - 34); if (P.Bare(p) > 2.5f) P.Solid("watch_mast", p, P.Ahead, .8f, Look.MiddleWalls[1]); }
        }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); foreach (var (x, y) in new[] { (-.3f, -.3f), (.32f, -.42f), (-.2f, -.9f), (.62f, -.7f), (-.8f, .1f) }) c.Gathering(P.At(L(x, y)), Zone.Fields, 26, 20, 90); }
        public override IReadOnlyList<Stop> Stops() => [View(-.06f, .24f, -13, 13, 820) with { Lift = 0 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "watch_mast" => ("Beach watch", "It counts the people on the beach. There are never any."), "farm_field" => ("Field", "Wheat, beans and barley, under a sky that the fields themselves have made."), "farm_barn" => ("Barn", "Carts, tools, and a place to sleep at harvest."), _ => base.Tell(model) };
    }

    /// <summary>Tharsis: one enormous round pit with steps for giants, headframes on its rim, and the town curled around it. Behind it sleeps the mountain.</summary>
    sealed class Tharsis(CityPlan plan) : Mars(plan)
    {
        const float Pit = 285; Vector2 Hole => L(.0f, .10f); Vector2 Peak => L(.9f, 9.5f);
        public override void Form() => P.Centre = Vector2.Zero; public override (float Cell, float Core, float Reach) Grid => (8, R * 1.05f, 15000);
        public override float Land(Vector2 p)
        {
            float d = p.DistanceTo(Hole), turn = MathF.Atan2(p.Y - Hole.Y, p.X - Hole.X) / MathF.Tau, h = Plain(p, 90); h = Mathf.Lerp(h, 6, Smooth(Pit * 1.6f, Pit * 1.2f, d));
            // The steps go down in one long spiral, which is also the road.
            if (d < Pit + 8) { float s = (Pit - d) / 37 + turn, deep = Math.Min(MathF.Floor(s) - turn + 1 + Smooth(.70f, 1f, s - MathF.Floor(s)), 6.6f); h = Math.Min(h, 6 - 25 * Math.Max(0, deep - 1 + turn * .0f) * Smooth(0, 30, Pit - d)); }
            float e = p.DistanceTo(Peak); h += 2700 * MathF.Pow(Smooth(R * 7.6f, 520, e), 1.25f) - 420 * Smooth(620, 260, e) + 160 * Smooth(R * 7, R * 5, e) * (Ridges(p, 900) - .3f); return h;
        }
        public override void Lay()
        {
            Arc(Hole, Pit + 40, -180, 180, 22); Arc(Hole, Pit + 172, -165, 165, 20); Arc(Hole, Pit + 292, -150, -28, 14); Arc(Hole, Pit + 292, 28, 150, 14); for (int i = 0; i < 12; i++) if (i != 6) { float a = i * 30; P.Streets.Add(new([Turned(Hole, a, Pit + 46), Turned(Hole, a, Pit + (i % 2 == 1 ? 400 : 180))], 11)); } P.Streets.Add(new([Turned(Hole, 180, Pit + 46), Turned(Hole, 180, Pit + 900)], 24));
            Zone?[] first = [Zone.Works, Zone.Mine, Zone.Works, Zone.Barracks, Zone.Middle, Zone.Plaza, Zone.Market, Zone.Palace, Zone.Port, Zone.Works, Zone.Works, Zone.Works]; Belt(Hole, Pit + 108, 0, 360, 12, 158, 104, i => first[i]);
            Belt(Hole, Pit + 232, 30, 150, 9, 98, 92, i => i % 4 == 3 ? Zone.Middle : Zone.Low); Belt(Hole, Pit + 232, -150, -30, 9, 98, 92, i => i == 4 ? Zone.Works : Zone.Low); Belt(Hole, Pit + 350, 32, 128, 9, 104, 80, i => Zone.Low); Belt(Hole, Pit + 350, -128, -32, 9, 104, 80, i => i % 3 == 1 ? Zone.Works : Zone.Low);
        }
        public override string? Role(Zone z, float edge) => z == Zone.Low ? P.Chance(.7f) ? P.Pick(new[] { "tenement_d", "tenement_b" }) : "workshop_c" : z == Zone.Middle ? "block_e" : null;
        public override void Build()
        {
            P.Build(); for (int i = 0; i < 9; i++) { var a = Turned(Hole, i * 40 + 20, Pit + 14); P.Solid(i % 3 == 0 ? "drill_rig" : "headframe", a, Hole - a, i % 3 == 0 ? 1.3f : 1.15f, Look.LowWalls[i % 3]); }
            for (int i = 0; i < 26; i++) { var a = Turned(Hole, i * 137.5f, Pit * (.24f + .66f * (i % 6) / 6f)); P.Put(P.Pick(new[] { "conveyor", "workshop_c", "containers", "water_tank" }), a, Face(Hole - a), .8f); } P.Solid("drill_rig", Hole, -P.Ahead, 2.2f, new Color("c98a3c")); for (int i = 0; i < 7; i++) { var a = Turned(Hole, -60 + i * 20, Pit + 470); P.Solid("slag_heap", a, Hole - a, new Vector3(2.4f, 2.6f, 2.4f), Look.Rock); }
            Say(Zone.Mine, Hole, Pit * .8f, 20, "The great pit", "It was a hill when the first of them began to dig.");
        }
        public override void Shape(CityMesh m, bool low)
        {
            // Cables with buckets cross the pit, and pipes run down to its floor.
            m.Mark = new(.8f, .6f, 0, 0); for (int i = 0; i < 9; i++) { var a = Turned(Hole, i * 40 + 20, Pit - 6); var b = Hole + (a - Hole) * .10f; m.Bar(new(a.X, 44, a.Y), new(b.X, -70, b.Y), .5f, .5f, "steel"); var c = Turned(Hole, i * 40 + 34, Pit + 4); var d = Hole + (c - Hole) * .30f; m.Bar(new(c.X, 8, c.Y), new(d.X, -118, d.Y), 3, 3, "rust"); }
            m.Mark = new(1, 0, 1, 0); for (int i = 0; i < 40; i++) { var a = Turned(Hole, i * 27, Pit * (.94f - (i % 6) * .125f)); m.Box(new(a.X, P.Bare(a) + 5, a.Y), new(1.4f, .5f, 1.4f), P.Ahead, "lamp"); }
        }
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); c.Lane("hauler", [.. Enumerable.Range(0, 64).Select(i => { float t = (i < 32 ? i : 63 - i) / 31f; var p = Turned(Hole, 200 + t * 900, Pit - 16 - t * 170 + (i < 32 ? 3 : -3)); return new Vector3(p.X, P.Bare(p) + .6f, p.Y); })], 34, 7, 1800, 1.6f); foreach (float a in new[] { 20f, 140f, 260f }) { var p = Turned(Hole, a, Pit * .55f); life.Smoke(P.At(p), 14, 60, 14, Look.Soil.Lightened(.1f) with { A = .35f }, 12, 0, .8f); } life.Smoke(P.At(Hole), 26, 170, 22, Look.Soil.Lightened(.2f) with { A = .30f }, 16, 0, .7f);
        }
        public override IReadOnlyList<Stop> Stops() => [View(-.02f, .20f, 9, 19, 740) with { Lift = 0 }];
        public override (string Name, string Text)? Tell(string model) => model is "tenement_d" or "tenement_b" ? ("Tenement", "The highReds who drive the haulers live up here. The ones below are not told about them.") : base.Tell(model);
    }

    /// <summary>Syrtis: long black trenches cut side by side to the horizon, one mountain of waste, one row of houses along a railway, and a shaft that was closed with a lid of concrete.</summary>
    sealed class Syrtis(CityPlan plan) : Mars(plan)
    {
        const float Pace = 236; Vector2 Lid => L(-.42f, .30f); Vector2 Heap => L(.40f, 1.75f);
        public override void Form() { P.Centre = Vector2.Zero; P.level.Add((Lid, 170, 6)); }
        /// <summary>Trenches lie on both sides of the town, which stands on the only strip that was left.</summary>
        public override float Land(Vector2 p)
        {
            var (x, y) = Axes(p); float bend = 30 * MathF.Sin(y / 520), h = 5 + 4 * (Hills(p, 300) - .5f), k = (Math.Abs(x + bend) - 250) / Pace, f = k - MathF.Floor(k), ends = Smooth(-R * 1.5f, -R * 1.2f, y) * Smooth(R * 4.6f, R * 4.2f, y); if (p.DistanceTo(Lid) < 280) ends *= Smooth(200, 280, p.DistanceTo(Lid));
            if (k > 0) { float cut = Smooth(.10f, .24f, f) * Smooth(.70f, .56f, f), bank = Smooth(.68f, .84f, f) * Smooth(1.0f, .86f, f); h += ends * (-58 * Terrace(cut, .5f, .5f) + bank * (24 + 12 * Ridges(p, 60, 3))); }
            float e = p.DistanceTo(Heap); h += 265 * MathF.Pow(Smooth(430, 30, e), 1.1f) + 10 * (Ridges(p, 50, 3) - .4f) * Smooth(430, 200, e); return P.Leveled(p, h) + 240 * Smooth(R * 4.6f, R * 9, p.Length()) * Hills(p, 2600);
        }
        public override void Lay()
        {
            Zone?[] left = [Zone.Port, Zone.Low, Zone.Low, Zone.Market, Zone.Low, Zone.Low, Zone.Works, Zone.Low, Zone.Low], right = [Zone.Low, Zone.Barracks, Zone.Low, Zone.Low, Zone.Palace, Zone.Low, Zone.Mine, Zone.Works, Zone.Low];
            for (int i = 0; i < 9; i++) { float y = (i - 3.2f) * 132; P.Plot(left[i]!.Value, P.Local(-84, y), left[i] is Zone.Low ? 112 : 124, 118, P.Right); P.Plot(right[i]!.Value, P.Local(84, y), 112, 118, -P.Right); P.Streets.Add(new([P.Local(-146, y + 66), P.Local(146, y + 66)], 10)); foreach (int e in new[] { -1, 1 }) P.Plot(i % 4 == 2 ? Zone.Works : Zone.Low, P.Local(e * 192, y), 72, 112, -P.Right * e); }
            P.Plot(Zone.Plaza, L(-.42f, .30f) - P.Ahead * 0, 60, 60, P.Right); Road(26, (0, -1.6f), (0, -.6f), (0, .3f), (0, 1.1f)); Road(9, (-.10f, .30f), (-.24f, .30f), (-.34f, .30f)); foreach (int e in new[] { -1, 1 }) Road(9, (e * .30f, -.72f), (e * .30f, 0), (e * .30f, .98f));
        }
        public override string? Role(Zone z, float edge) => z == Zone.Low ? P.Pick(new[] { "tenement_c", "tenement_c", "workshop_a" }) : null;
        public override bool Fill(Block b) { if (b.Zone != Zone.Plaza) return false; b.Paved = .1f; Say(Zone.Mine, Lid, 90, 16, "The silent shaft", "A whole mine lies under this lid. Nobody here says how many, and nobody asks."); return true; }
        public override void Build()
        {
            P.Build(); for (int i = 0; i < 10; i++) { int e = i % 2 * 2 - 1; float x = e * (250 + Pace * (.36f + i / 2 % 3)), y = (-.9f + i * .32f) * R; if (P.Local(x, y).DistanceTo(Lid) < 260) continue; var p = P.Local(x, y); P.Put("goliath", p, Face(P.Ahead), new Vector3(1.55f, .95f, 1.3f), new Color("a8803c"), 6); P.Put("drill_rig", p + P.Ahead * 46, Face(P.Ahead), 1.3f); }
            for (int i = 0; i < 9; i++) { float a = i * 40; var p = Turned(Lid, a, 132); if (i is not (2 or 3)) P.Put("ruin", p, Face(Lid - p), new Vector3(.8f, .7f, .8f), Look.LowWalls[i % 3] * .75f); }
        }
        public override void Shape(CityMesh m, bool low)
        {
            float y = P.Bare(Lid); m.Mark = new(.85f, .8f, 0, 0); m.Tube(new(Lid.X, y - 2, Lid.Y), 74, 68, 9, 36, "concrete", "concrete"); m.Tube(new(Lid.X, y + 7, Lid.Y), 26, 22, 4, 18, "concrete", "steel"); for (int i = 0; i < 12; i++) { var o = Vector2.FromAngle(i * MathF.Tau / 12); var c = Lid + o * 45; m.Box(new(c.X, y + 9, c.Y), new(5, 4.4f, 42), o, "concrete"); }
            // One belt on high legs carries the waste of the whole plain to the heap.
            var from = L(.12f, .92f); var to = Heap - P.Ahead * 20; Vector3 A(float t) { var p = from.Lerp(to, t); return new(p.X, Mathf.Lerp(20, 282, MathF.Pow(t, 1.25f)), p.Y); } const int n = 16; for (int i = 0; i < n; i++) { Vector3 a = A(i / (float)n), b = A((i + 1f) / n); m.Mark = new(.9f, .6f, 0, 0); m.Bar(a, b, 7, 5, "corrugated"); m.Mark = new(1, 0, .5f, 0); m.Bar(a - Vector3.Up * 2.8f, b - Vector3.Up * 2.8f, 1, .4f, "lamp"); m.Mark = new(.9f, .6f, 0, 0); foreach (int e in new[] { -1, 1 }) m.Bar(b, new(b.X + P.Right.X * e * 9, P.Bare(new(b.X, b.Z)) - 1, b.Z + P.Right.Y * e * 9), 1.3f, 1.3f, "steel"); }
        }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); life.Smoke(P.At(Heap) + new Vector3(0, 16, 0), 16, 50, 20, new(.16f, .13f, .12f, .55f), 12, 0, .7f); foreach (int e in new[] { -1, 1 }) c.Lane("hauler", [.. Enumerable.Range(0, 64).Select(i => { float t = (i < 32 ? i : 63 - i) / 31f; var p = P.Local(e * (250 + Pace * .39f) + (i < 32 ? 4 : -4) - 30 * MathF.Sin((-1.1f + 3.4f * t) * R / 520), (-1.1f + 3.4f * t) * R); return new Vector3(p.X, P.Bare(p) + .6f, p.Y); })], 60, 8, 1800, 1.8f); }
        public override bool Air => false; public override IReadOnlyList<Stop> Stops() => [View(-.10f, .34f, -15, 16, 930) with { Lift = 10 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "ruin" => ("Empty houses", "They belonged to the shaft. Nobody has asked for them since."), "goliath" => ("Trench crane", "It walks over the trench on four legs and never gets to the end of it."), _ => base.Tell(model) };
    }

    /// <summary>Hellas: a wall of furnaces along a black lake, and rivers of fire that run from them into the water.</summary>
    sealed class Hellas(CityPlan plan) : Mars(plan)
    {
        float Shore(float x) => -.22f * R + .00020f * x * x + 14 * MathF.Sin(x / 120); const int Fires = 9; float Of(int i) => (i - (Fires - 1) / 2f) * 158;
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; }
        public override float Land(Vector2 p) { var (x, y) = Axes(p); float t = y - Shore(x), h = 9 * Smooth(-6, 16, t) - 16 * Smooth(10, -90, t) + 26 * Smooth(240, 262, t) + 24 * Smooth(520, 545, t); return h + 6 * (Hills(p, 300) - .5f) * Smooth(700, 1000, t) + 900 * Smooth(R * 2.2f, R * 5, Math.Abs(t)) * Ridges(p, 2300) * Smooth(-R * 1.2f, 0, y); }
        public override void Lay()
        {
            float Y(float x) => Shore(x); var line = Enumerable.Range(0, 60).Select(i => (i - 29.5f) * 30).ToArray(); foreach (var (off, w) in new[] { (150f, 22f), (275f, 20f), (406f, 14f), (556f, 14f) }) P.Streets.Add(new([.. line.Select(x => P.Local(x, Y(x) + off))], w));
            Zone?[] back = [Zone.Works, Zone.Port, Zone.Works, Zone.Mine, Zone.Works, Zone.Plaza, Zone.Market, Zone.Works, Zone.Barracks, Zone.Works]; for (int i = 0; i < 10; i++) { float x = (i - 4.5f) * 158; P.Plot(back[i]!.Value, P.Local(x, Y(x) + 213), 138, 96, -P.Ahead); }
            for (int k = 0; k < 2; k++) for (int i = 0; i < 15; i++) { float x = (i - 7) * 106, off = k == 0 ? 341 : 481; if (k == 0 && i is 7) { P.Plot(Zone.Palace, P.Local(x, Y(x) + 341), 98, 108, -P.Ahead); continue; } P.Plot(i % 5 == 3 ? Zone.Middle : Zone.Low, P.Local(x, Y(x) + off), 94, k == 0 ? 106 : 118, -P.Ahead); } P.Streets.Add(new([L(0, .9f), L(0, 1.7f)], 22));
        }
        public override string? Role(Zone z, float edge) => z == Zone.Low ? P.Pick(new[] { "tenement_a", "tenement_b", "tenement_c" }) : null;
        public override void Build()
        {
            P.Build(); for (int i = 0; i < Fires; i++) { float x = Of(i); var p = P.Local(x, Shore(x) + 74); P.Solid("furnace", p, -P.Ahead, new Vector3(1.28f, i % 3 == 1 ? 1.75f : 1.42f, 1.15f), Look.LowWalls[i % 3] * .8f); if (i % 2 == 0) P.Solid("stacks", P.Local(x + 79, Shore(x) + 86), P.Ahead, new Vector3(1.1f, 2.6f, 1.1f), Look.LowWalls[1]); else P.Solid("goliath", P.Local(x + 79, Shore(x) + 24), P.Ahead, new Vector3(.5f, .55f, .8f), new Color("8a5a34")); var mouth = S(i, .72f, 0); P.Fires.Add((new(mouth.X, mouth.Z), 150, .9f)); }
            Say(Zone.Works, L(0, -.12f), 300, 110, "The furnaces of Hellas", "They have not gone out in two hundred years. A child here learns the word for night from a picture.");
        }
        Vector3 S(int i, float t, float e, float up = 0) { float x = Of(i) + e * (7 + 5 * t) + 9 * MathF.Sin(t * 5 + i); var p = P.Local(x, Shore(Of(i)) + 30 - t * 62); return new(p.X, Math.Max(P.Bare(p), P.Water) + .8f + up, p.Y); }
        public override void Shape(CityMesh m, bool low)
        {
            // Slag runs over the bank into the lake.
            for (int i = 0; i < Fires; i++) for (int k = 0; k < 10; k++) { float t = k / 10f, u = (k + 1) / 10f; m.Mark = new(1, 0, 2.6f - t, 0); m.Quad(S(i, t, 1), S(i, t, -1), S(i, u, -1), S(i, u, 1), t > .75f ? "lampred" : "lamp"); }
        }
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); for (int i = 0; i < Fires; i++) { var a = S(i, .9f, 0); life.Shine(a + new Vector3(0, 9, 0), 22, new(1, .33f, .06f, .55f)); life.Shine(S(i, .1f, 0, 16), 40, new(1, .45f, .12f, .55f)); life.Smoke(a, 14, 60, 12, new(.75f, .52f, .42f, .40f), 10, 0, 1); var q = P.At(P.Local(Of(i), Shore(Of(i)) + 80)); life.Smoke(q + new Vector3(0, 140, 0), 15, 210, 24, new(.13f, .08f, .07f, .72f), 16, .12f, .7f); }
        }
        public override IReadOnlyList<Stop> Stops() => [View(-.05f, -.10f, 13, 7, 700) with { Lift = 58, Floor = p => Math.Max(P.Y(p), 4) }];
        public override (string Name, string Text)? Tell(string model) => model == "furnace" ? ("Furnace", "Iron goes in at the top, and hulls for a whole fleet come out at the bottom.") : base.Tell(model);
    }
}
