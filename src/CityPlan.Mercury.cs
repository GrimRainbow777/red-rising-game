using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Mercury: a city on the rings of a crater under one dome of glass, long walls that make shade on a burning plain, and a cliff with a town that hangs on it.</summary>
public sealed partial class CityPlan
{
    /// <summary>Caloris: eight rings that step down into a crater, golden towers like sails in the middle, and a dome with golden ribs over all of it.</summary>
    sealed class Caloris(CityPlan plan) : Stepped(plan)
    {
        const int Rings = 8; const float First0 = 196, Deep = 82, Rise = 19, Span = 985, High = 440; static float Rim(int k) => First0 + (k - 1) * Deep; static float Level(int k) => 4 + k * Rise;
        public override void Form() => P.Centre = Vector2.Zero; public override (float Cell, float Core, float Reach) Grid => (8, R * 1.02f, 15000);
        public override float Land(Vector2 p)
        {
            float d = p.DistanceTo(P.Centre), h = 4 - 7 * Smooth(172, 164, d) * Smooth(104, 112, d); for (int k = 1; k <= Rings; k++) h += Rise * Smooth(Rim(k) + 1, Rim(k) + 9, d); if (d > R) { float rim = Smooth(R * 1.02f, R * 1.4f, d), out_ = Smooth(R * 1.5f, R * 2.6f, d); h += rim * (190 + 200 * Ridges(p, 420)) * (1 - .85f * out_); }
            return h + P.Dents(p, Smooth(R * 1.7f, R * 2.2f, d)) + 650 * Smooth(R * 3, R * 8, d) * Ridges(p, 3000);
        }
        public override void Lay()
        {
            P.Plot(Zone.Palace, P.Centre, 150, 150, -P.Ahead); for (int i = 0; i < 4; i++) { float a = 45 + i * 90; P.Bridges.Add((Turned(P.Centre, a, 104), Turned(P.Centre, a, 174), 13, 4, 4)); }
            for (int k = 1; k <= Rings; k++)
            {
                float r = Rim(k) + 48; int n = (int)(r * MathF.Tau / 122 / 4) * 4; Belt(P.Centre, r, 0, 360, n, 104, 44, i =>
                {
                    float a = (i + .5f) * 360f / n; int at = (int)(a / 45); bool first = (int)((i - .5f) * 360f / n / 45) != at || i == 0; if (!first) return k > 5 ? P.Chance(.35f) ? Zone.Low : Zone.Middle : (i + k) % 5 == 3 ? Zone.Park : P.Chance(.7f) ? Zone.High : Zone.Middle;
                    return (k, at) switch { (1, 4) => Zone.Plaza, (2, 3) => Zone.Market, (3, 6) => Zone.Barracks, (4, 1) => Zone.Port, (5, 5) => Zone.Mine, _ => Zone.High };
                }); Arc(P.Centre, Rim(k) + 14, -180, 180, 11);
            }
            foreach (var b in P.Blocks) if (b.Zone is Zone.Barracks or Zone.Port or Zone.Mine) { var o = (b.Mid - P.Centre).Normalized(); b.Wide = 150; b.Deep = 62; var s = Side(o) * 75; var f = o * 31; var m = b.Mid = b.Mid + o * 2; Vector2[] q = [m - s - f, m + s - f, m + s + f, m - s + f]; if ((q[1] - q[0]).Cross(q[2] - q[1]) < 0) q = [q[1], q[0], q[3], q[2]]; b.Corners = q; }
            P.Blocks.RemoveAll(b => b.Zone is not (Zone.Barracks or Zone.Port or Zone.Mine or Zone.Palace) && P.Blocks.Any(o => o.Zone is Zone.Barracks or Zone.Port or Zone.Mine && o.Mid.DistanceTo(b.Mid) < 126)); Arc(P.Centre, 186, -180, 180, 19);
        }
        public override bool Fill(Block b)
        {
            var f = (P.Centre - b.Mid).Normalized(); var s = Side(f); if (b.Zone == Zone.Palace)
            {
                b.Green = .8f; b.Paved = 1; P.Solid("sail_tower_a", b.Mid, -P.Ahead, new Vector3(1.35f, 1.45f, 1.35f), Look.HighWalls[1]); for (int i = 0; i < 6; i++) { var o = Vector2.FromAngle(i * MathF.Tau / 6 + .3f) * 68; P.Solid(i % 2 == 0 ? "sail_tower_b" : "sail_tower_a", b.Mid + o, -o, new Vector3(.62f, .82f, .62f), Look.HighWalls[i % 3]); } P.Spots.Add(new(Zone.Palace, P.At(b.Mid), 90, 250, "The golden sails", "They turn a little during the day, so that the light never reaches the desk of anybody important.")); return true;
            }
            if (b.Zone == Zone.Park) { b.Green = 1; for (int i = 0; i < 14; i++) P.Tree(b.At(P.Rand(.05f, .95f), P.Rand(.1f, .9f)), P.Rand(.8f, 1.2f), i % 2 == 0); P.Solid("belvedere", b.Mid, f, .7f, Look.HighWalls[0]); return true; }
            if (b.Zone is not (Zone.High or Zone.Middle or Zone.Low)) return false; b.Paved = .85f; b.Green = .2f; float a = MathF.Abs(MathF.Atan2(Axes(b.Mid).Side, -Axes(b.Mid).Up)) * 57.3f, d = b.Mid.DistanceTo(P.Centre);
            if (b.Seed > (d < 420 ? .72f : .9f) && (a > 50 || d < 330)) { P.Solid(b.Seed > .88f ? "sail_tower_a" : "sail_tower_b", b.Mid, f, new Vector3(.8f, P.Rand(.7f, 1.05f), .8f), P.Pick(Look.HighWalls)); foreach (int e in new[] { -1, 1 }) P.Tree(b.Mid + s * e * 40, 1.2f); return true; }
            for (int i = 0; i < 3; i++) P.Solid("ring_house", b.Mid + s * (i - 1) * 34.2f + f * -4, f, new Vector3(.98f, b.Zone == Zone.Low ? .8f : P.Rand(.9f, 1.2f), 1.05f), P.Pick(b.Zone == Zone.High ? Look.HighWalls : Look.MiddleWalls)); return true;
        }
        public override void Build() { P.Build(); P.Rampart.Clear(); Line([.. Enumerable.Range(0, 121).Select(i => Turned(P.Centre, 180 - i * 3, R * 1.12f))], 0); }
        public override void Shape(CityMesh m, bool low)
        {
            for (int k = 1; k <= Rings; k++) Ringwall(m, P.Centre, Rim(k), Level(k - 1) - 1, Level(k) + .3f, 0, 360, k % 3 == 0 ? "palace" : "ashlar", true, 9, low ? 48 : 60 + k * 12);
            // Golden ribs carry the glass. They stand on the rim.
            m.Mark = new(1, .1f, 0, 0); int ribs = 20, n = low ? 10 : 18; Vector3 At(float a, float b, float grow = 1) { var (s, c) = MathF.SinCos(b); var o = Vector2.FromAngle(a); return new(P.Centre.X + o.X * c * Span * grow, 100 + s * High * grow, P.Centre.Y + o.Y * c * Span * grow); } for (int i = 0; i < ribs; i++) for (int j = 0; j < n; j++) m.Bar(At(i * MathF.Tau / ribs, j * 1.48f / n), At(i * MathF.Tau / ribs, (j + 1) * 1.48f / n), 5 - 3.2f * j / n, 8 - 5f * j / n, "gold");
            foreach (float b in new[] { .02f, .42f, .82f, 1.2f, 1.48f }) for (int i = 0; i < 60; i++) m.Bar(At(i * MathF.Tau / 60, b), At((i + 1) * MathF.Tau / 60, b), 2.4f, 3.4f, "gold");
            // Stairs climb from ring to ring in eight lines.
            for (int k = 1; k <= Rings; k++) for (int i = 0; i < 8; i++) { var o = Turned(Vector2.Zero, i * 45, 1); for (int t = 0; t < 6; t++) { var p = P.Centre + o * (Rim(k) - 11.5f + t * 2); m.Mark = new(1, .2f, 0, 0); m.Box(new(p.X, Level(k - 1) + Rise * (t + 1) / 12, p.Y), new(11, Rise * (t + 1) / 6, 2.1f), o, "marble", "paving"); } }
        }
        public override IEnumerable<Sheet> Sheets(bool low) { yield return new(Basin([(P.Centre, 107, 171, 0, 180, 3.1f), (P.Centre, 107, 171, 180, 360, 3.1f)]), "water", m => Clear(m, new("2f8f9a"))); yield return new(Dome([(new(P.Centre.X, 100, P.Centre.Y), Span, High)]), "vault"); }
        public override void Spread() { for (int i = 0; i < 260; i++) { float a = P.Rand(0, 360); var p = Turned(P.Centre, a, P.Chance(.5f) ? P.Rand(174, 182) : P.Rand(92, 104)); if (!P.Blocked(p)) P.Tree(p, P.Rand(.8f, 1.2f), P.Chance(.5f)); } for (int i = 0; i < 220; i++) { var p = Vector2.FromAngle(P.Rand(0, 6.28f)) * R * P.Rand(1.2f, 3); float s = P.Rand(.6f, 2.4f); P.Put(CityParts.Any("boulder", P.rng), p, P.Rand(0, 6), Vector3.One * s, Look.Rock, P.Bare(p) - .6f); } }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); for (int k = 1; k <= Rings; k++) c.Walkway([.. Enumerable.Range(0, 60).Select(i => { var p = Turned(P.Centre, i * 6, Rim(k) + 4.5f); return new Vector3(p.X, Level(k) + .35f, p.Y); })], k < 5 ? Zone.High : Zone.Middle, 9, 2, true); foreach (var b in P.Bridges) c.Over(b); c.Flyers(P.Centre, 150, 12); c.Lane("shuttle", Round(.5f, .5f, 210), 500, 26, 4000, 1); }
        public override bool Trams => false; public override bool Air => false; public override IReadOnlyList<Stop> Stops() => [View(.03f, .02f, 13, 15, 700) with { Lift = 44, Widest = 860, Solid = q => { var d = new Vector2(q.X, q.Z).DistanceTo(P.Centre) / Span; return d < 1 && q.Y > 92 + High * MathF.Sqrt(1 - d * d) || d > .96f; } }];
        public override (string Name, string Text)? Tell(string model) => model switch { "ring_house" => ("House on the ring", "The lower your ring, the less sky you see, and the more you pay for it."), "sail_tower_a" or "sail_tower_b" => ("Sail tower", "The glass is gold because gold is what keeps the heat out. The masters like that story."), _ => base.Tell(model) };
    }

    /// <summary>Borealis: a plain as smooth as a table under a sun that never climbs. Walls a kilometer long make strips of shade, and everybody lives and works in them.</summary>
    sealed class Borealis(CityPlan plan) : Inner(plan)
    {
        const float Pace = 232; static readonly float[] walls = [-2, -1, 0, 1, 2, 3, 4]; Vector2 Mast => L(.86f, 1.45f);
        public override void Form() => P.Centre = Vector2.Zero; public override float Land(Vector2 p) { float d = p.Length(); return 4 + 1.2f * (Hills(p, 600) - .5f) + 30 * Smooth(R * 1.5f, R * 4, d) * (Hills(p, 1500) - .5f) + P.Dents(p, .32f * Smooth(R * 2.2f, R * 3, d)) + 330 * Smooth(R * 6, R * 11, d) * Ridges(p, 2600); }
        public override void Lay()
        {
            foreach (float j in walls) for (int i = -4; i <= 4; i++)
            {
                if (i == 0) continue; var at = P.Local((i - Math.Sign(i) * .5f) * 124 + Math.Sign(i) * 18, j * Pace - 64); if (j == 4 && Math.Abs(i) > 3 || j == -2 && Math.Abs(i) > 3) continue; var zone = (i, (int)j) switch { (-1, 0) => Zone.Plaza, (1, 0) => Zone.Market, (1, 2) => Zone.Palace, (3, 0) or (3, 1) => Zone.Low, (-3, 1) => Zone.Barracks, (-2, -1) => Zone.Middle, (2, 3) => Zone.Middle, _ => Zone.Low }; if ((i, (int)j) == (-2, 1)) continue; P.Plot(zone, zone == Zone.Barracks ? at + P.Right * 62 : at, zone == Zone.Barracks ? 226 : 112, 100, -P.Ahead);
            }
            P.Plot(Zone.Port, L(-1.06f, .30f), 170, 124, P.Right); P.Plot(Zone.Mine, L(1.04f, .12f), 160, 116, -P.Right);
            Road(24, (0, -1.8f), (0, -.6f), (0, .4f), (0, 1.35f)); foreach (float j in walls) Road(20, (-.72f, (j * Pace + 78) / R), (0, (j * Pace + 78) / R), (.72f, (j * Pace + 78) / R)); Road(10, (-.95f, .30f), (-.72f, .27f)); Road(10, (.94f, .12f), (.72f, .1f)); Road(9, (.72f, .95f), (.86f, 1.3f));
        }
        public override bool Fill(Block b)
        {
            var f = -P.Ahead; b.Green = 0; b.Paved = .3f; if (b.Zone is Zone.Low or Zone.Middle) { for (int i = 0; i < 3; i++) P.Solid(b.Zone == Zone.Middle && i == 1 ? "station_module" : "low_hall", b.Mid + f * (i * 31 - 31), f, b.Zone == Zone.Middle && i == 1 ? .8f : new Vector3(1.18f, 1, 1).X, P.Pick(b.Zone == Zone.Low ? Look.LowWalls : Look.MiddleWalls)); return true; }
            if (b.Zone != Zone.Palace) return false; b.Paved = .9f; P.Solid("long_hall", b.Mid - P.Ahead * -4, P.Right, new Vector3(.62f, .5f, .68f), Look.HighWalls[1]); foreach (int e in new[] { -1, 1 }) P.Solid("low_hall", b.Mid + P.Ahead * e * 38, f, 1.1f, Look.HighWalls[0]); P.Spots.Add(new(Zone.Palace, P.At(b.Mid), 56, 30, "The cool hall", "The only house here with a door of wood. It has never stood in the sun.")); return true;
        }
        /// <summary>How many pieces of 120 m a wall has on each side of the road.</summary>
        static int Pieces(float j) => j == 4 ? 3 : j == -2 ? 4 : 5;
        public override void Build()
        {
            P.Build(); foreach (float j in walls) for (int i = -5; i <= 5; i++) { if (i == 0 || Math.Abs(i) > Pieces(j)) continue; var at = P.Local((i - Math.Sign(i) * .5f) * 120 + Math.Sign(i) * 18, j * Pace); P.Solid("shade_wall", at, -P.Ahead, Vector3.One, P.Pick(Look.MiddleWalls)); }
            // Mirrors in half rings throw the low sun at the head of one tower.
            P.Solid("sun_tower", Mast, -P.Ahead, new Vector3(1.7f, 1.6f, 1.7f), Look.HighWalls[2]); Say(Zone.Works, Mast, 70, 300, "The sun tower", "Four thousand mirrors look at it. Nobody else can."); for (int r = 0; r < 7; r++) for (int i = 0; i < 22 + r * 5; i++) { var at = Turned(Mast, i * 360f / (22 + r * 5) + r * 7, 130 + r * 38); P.Put("heliostat", at, Face(Mast - at), Vector3.One * 1.35f, Colors.White); }
            P.Rampart.Clear(); (float X, float Y)[] c = [(-1.3f, -.78f), (1.3f, -.78f), (1.3f, 1.26f), (-1.3f, 1.26f), (-1.3f, -.78f)]; Line([.. c.Select(p => L(p.X, p.Y))], 18);
        }
        public override void Shape(CityMesh m, bool low)
        {
            // A line of lamps on every wall, so that ships find the shade. It ends where the wall ends.
            m.Mark = new(1, 0, 1.4f, 0); foreach (float j in walls) for (int i = -11; i <= 11; i++) { if (i == 0 || Math.Abs(i) * 52 > Pieces(j) * 120 + 18) continue; var p = P.Local(i * 52, j * Pace); m.Box(new(p.X, P.Bare(p) + 40, p.Y), new(2, 1.4f, 1), P.Ahead, "lampred"); }
        }
        public override void Spread() { for (int i = 0; i < 260; i++) { var p = Vector2.FromAngle(P.Rand(0, 6.28f)) * R * P.Rand(1.3f, 4); float s = P.Rand(.5f, 2); if (p.DistanceTo(Mast) > 420) P.Put(CityParts.Any("boulder", P.rng), p, P.Rand(0, 6), new Vector3(s, s * .7f, s), Look.Rock, P.Bare(p) - .5f); } }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); life.Shine(On(Mast, 282), 170, new(1, .92f, .7f, .85f)); foreach (float j in walls) foreach (int e in new[] { -1, 1 }) c.Walkway([.. Enumerable.Range(0, 12).Select(i => P.Local(e * (26 + i * 40), j * Pace - 9))], Zone.Low, 16, 2.4f); c.Lane("hauler", There(t => L(-1.0f + 2 * t, (Pace + 78) / R), 5, .4f, P.Y), 160, 9, 2600, 1.4f); }
        public override bool Trams => false; public override IReadOnlyList<Stop> Stops() => [View(.06f, .16f, 24, 11, 760) with { Lift = 10, Widest = 2200 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "shade_wall" => ("Shade wall", "In its shadow water stays water. Ten steps farther on, it does not."), "low_hall" => ("Low hall", "Nobody builds higher than the shade."), "heliostat" => ("Mirror", "A Red cleans it at night. There are three nights in a year."), _ => base.Tell(model) };
    }

    /// <summary>Discovery: a cliff higher than most towers, cut open for its iron. The town hangs on the rock in rows, and beside it the diggers eat their way into the wall.</summary>
    sealed class Scarp(CityPlan plan) : Inner(plan)
    {
        const float Step = 112, Run = 17, Bench = 44; static float Face0(float x) => 96 + 44 * MathF.Sin(x / 270 + .6f) + 16 * MathF.Sin(x / 104); Vector2 Cut => L(.66f, .62f);
        public override void Form() => P.Centre = Vector2.Zero; public override (float Cell, float Core, float Reach) Grid => (5.5f, R * .98f, 15000);
        static float Wall(int k) => k * Bench;
        public override float Land(Vector2 p)
        {
            var (x, y) = Axes(p); float t = y - Face0(x), bump = 7 * (Ridges(p, 46, 3) - .4f), h = 5; for (int k = 0; k < 3; k++) h += Step * Smooth(Wall(k), Wall(k) + Run, t + bump * (k == 0 ? .4f : .25f)); h += 120 * Smooth(240, 900, t) * Hills(p, 600) + 10 * Smooth(180, 300, t) * Hills(p, 120);
            // The cut: benches in a horseshoe that is open to the plain.
            var o = p - Cut; float u = o.Dot(P.Right), v = o.Dot(P.Ahead), e = v > 0 ? o.Length() : Math.Abs(u) * (1 - .0004f * Math.Min(0, v)), c = 5; for (int k = 0; k < 4; k++) c += 85 * Smooth(148 + k * 58, 160 + k * 58, e + 10 * (Ridges(p, 60, 3) - .4f)); h = Math.Min(h, e < 340 ? c : h); return h + 5 * (Hills(p, 220) - .5f) * Smooth(0, -200, t) + 700 * Smooth(R * 4, R * 9, -y) * Ridges(p, 2600) + P.Dents(p, Smooth(R * 1.4f, R * 1.9f, -y));
        }
        public override void Lay()
        {
            Road(22, (-1.1f, -.10f), (-.4f, -.08f), (.1f, -.08f), (.66f, -.06f), (1.1f, -.10f)); Road(20, (-.1f, -1.3f), (-.1f, -.7f), (-.1f, -.09f)); Road(13, (-1.0f, -.30f), (-.1f, -.30f), (1.0f, -.30f)); Road(16, (.66f, -.05f), (.66f, .22f), (.66f, .46f)); foreach (float x in new[] { -.72f, -.40f, .22f, .92f }) Road(9, (x, -.46f), (x, -.09f));
            (float X, float Y, Zone Z)[] at = [(-.23f, -.19f, Zone.Plaza), (.04f, -.19f, Zone.Market), (-.56f, -.19f, Zone.Barracks), (.44f, -.19f, Zone.Port), (.24f, -.39f, Zone.Middle), (.05f, -.39f, Zone.Low), (-.25f, -.39f, Zone.Low), (-.56f, -.39f, Zone.Low), (-.86f, -.19f, Zone.Works), (.74f, -.19f, Zone.Works), (.72f, -.39f, Zone.Works), (-.86f, -.39f, Zone.Low)]; foreach (var (x, y, z) in at) P.Plot(z, L(x, y), z is Zone.Barracks or Zone.Port or Zone.Works ? 150 : 108, 100, z is Zone.Plaza ? -P.Ahead : P.Ahead);
            P.Plot(Zone.Mine, L(.66f, .60f), 160, 120, -P.Ahead); P.Plot(Zone.Palace, P.Local(-.34f * R, Face0(-.34f * R) + 190), 120, 84, -P.Ahead); for (int i = 0; i < 5; i++) { float x = (-.92f + i * .24f) * R; P.Plot(Zone.Low, P.Local(x, Face0(x) - 44), 120, 40, -P.Ahead); }
        }
        public override string? Role(Zone z, float edge) => z == Zone.Low ? P.Pick(new[] { "tenement_c", "tenement_d", "workshop_a" }) : z == Zone.Middle ? "block_e" : null;
        /// <summary>Homes in rows on each of the three walls, turned as the rock turns.</summary>
        void Hanging()
        {
            for (int k = 0; k < 3; k++) for (int row = 0; row < 3; row++) for (float x = -1.12f * R; x < .19f * R; x += 42)
            {
                bool lift = lifts.Any(l => Math.Abs(l * R - x) < 26); if (lift || Hills(new(x * 1.7f, k * 90 + row * 31), 130, 3) < (row == 2 ? .44f : .33f)) continue; float high = 20 + row * 31; var n = -P.Ahead + P.Right * ((Face0(x + 8) - Face0(x - 8)) / 16); n = n.Normalized(); var at = P.Local(x, Face0(x) + Wall(k) + Run * (.25f + high / Step * .55f) + 3); float y = 5 + k * Step + high; P.Put(P.Pick(new[] { "cliff_homes_a", "cliff_homes_b", "cliff_homes_c" }), at, Face(n), new Vector3(1.03f, 1.05f, 1.1f), P.Pick(homes) * P.Rand(.85f, 1.1f), y);
            }
        }
        static readonly Color[] homes = [new("c98a5a"), new("d8b080"), new("a87c60"), new("8f9a98"), new("c2684a"), new("e0c8a0")]; static readonly float[] lifts = [-.78f, -.34f, .06f];
        public override void Build()
        {
            P.Build(); Hanging(); foreach (float l in lifts) for (int k = 0; k < 3; k++) { float x = l * R; P.Put("cliff_lift", P.Local(x, Face0(x) + Wall(k) + 1), Face(-P.Ahead), new Vector3(1.5f, Step / 60 * 1.03f, 1.3f), Look.LowWalls[k], 5 + k * Step); }
            for (int i = 0; i < 9; i++) { float x = (-1.02f + i * .15f) * R; int k = i % 3; P.Put("gallery_mouth", P.Local(x, Face0(x) + Wall(k) + 2), Face(-P.Ahead), new Vector3(1, .8f, 1), Look.LowWalls[1], 5 + k * Step); }
            foreach (var (a, k, s) in new[] { (-52f, 1, 1.25f), (28f, 2, 1.3f), (74f, 1, 1.15f), (-8f, 3, 1.2f) }) { float r = 148 + k * 58 - 24; var at = Turned(Cut, a, r); var way = Turned(Vector2.Zero, a + 78, 1); P.Put("wheel_digger", at, Face(way), Vector3.One * s, new Color("d89a3c"), 5 + k * 85); P.Roofs.Add((at, way, 40, 150, 5 + k * 85 + 50)); } for (int i = 0; i < 5; i++) { var at = Turned(Cut, -80 + i * 40, 150); P.Put("gallery_mouth", at, Face(Cut - at), Vector3.One, Look.LowWalls[0], 5); }
            foreach (float x in new[] { .66f, .84f }) P.Solid("furnace", L(x, -.62f), P.Ahead, 1.2f, Look.LowWalls[0]); Say(Zone.Mine, Cut, 220, 60, "The cut", "In a hundred years they have eaten one part in nine of this cliff. The contract is for the whole of it."); Say(Zone.Low, P.Local(-.5f * R, Face0(-.5f * R) + 20), 200, 330, "The hanging town", "Rock behind, air in front. Children here learn to climb before they learn to walk.");
            P.Rampart.Clear(); Line([.. Enumerable.Range(0, 40).Select(i => L(-1.12f + i * 2.24f / 39, -.60f + .10f * MathF.Cos(i * .16f - 3.1f)))], 46);
        }
        public override void Shape(CityMesh m, bool low)
        {
            // Bridges of steel hang between the lifts, and one belt carries the ore out of the cut.
            for (int k = 0; k < 3; k++) for (float x = -1.12f * R; x < .16f * R; x += 21) { float y = 5 + (k + 1) * Step - 8, u = x + 21; Vector3 A(float a, float o, float up) { var p = P.Local(a, Face0(a) + Wall(k) + Run - 4 - o); return new(p.X, y + up, p.Y); } m.Mark = new(.9f, .5f, 0, 0); m.Bar(A(x, 3, 0), A(u, 3, 0), 5, .5f, "rust"); m.Bar(A(x, 5.4f, 1.3f), A(u, 5.4f, 1.3f), .2f, .2f, "steel"); m.Bar(A(x, 3, 0), A(x, -4, -9), .5f, .5f, "steel"); if ((int)(x / 21) % 2 == 0) { m.Mark = new(1, 0, 1.2f, 0); m.Box(A(x, 1, 3), new(1, .5f, .5f), P.Ahead, "lamp"); } }
            var from = Turned(Cut, 200, 60); var to = L(.74f, -.56f); for (int i = 0; i < 14; i++) { Vector3 B(float t) { var p = from.Lerp(to, t); return new(p.X, 24 + 46 * MathF.Sin(t * 2.6f), p.Y); } Vector3 a = B(i / 14f), b = B((i + 1) / 14f); m.Mark = new(.9f, .6f, 0, 0); m.Bar(a, b, 6, 4.4f, "corrugated"); foreach (int e in new[] { -1, 1 }) m.Bar(b, new(b.X + P.Right.X * e * 8, P.Bare(new(b.X, b.Z)) - 1, b.Z + P.Right.Y * e * 8), 1.1f, 1.1f, "steel"); }
        }
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); for (int k = 0; k < 3; k++) { int j = k; c.Walkway([.. Enumerable.Range(0, 30).Select(i => { float x = Mathf.Lerp(-1.05f, .15f, i / 29f) * R; return P.Local(x, Face0(x) + (j == 0 ? -8 : Wall(j) - 10)); })], Zone.Low, 16, 4); float up = 5 + (j + 1) * Step - 7.7f; c.Walkway([.. Enumerable.Range(0, 30).Select(i => { float x = Mathf.Lerp(-1.1f, .15f, i / 29f) * R; var p = P.Local(x, Face0(x) + Wall(j) + Run - 7); return new Vector3(p.X, up, p.Y); })], Zone.Low, 9, 1.4f); }
            foreach (var (a, k) in new[] { (-34f, 1), (44f, 2), (92f, 1), (8f, 3) }) { var at = Turned(Cut, a, 148 + k * 58 - 10); life.Smoke(new(at.X, 14 + k * 85, at.Y), 14, 44, 13, Look.Rock.Lightened(.25f) with { A = .5f }, 12, 0, 1.3f); } foreach (float x in new[] { .66f, .84f }) life.Smoke(On(L(x + .02f, -.6f), 96), 11, 130, 20, new(.2f, .15f, .13f, .6f), 13, 0, .8f); c.Lane("hauler", There(t => L(.66f, -.10f + .62f * t), 6, .5f, P.Y), 60, 7, 2600, 1.6f); c.Lane("shuttle", Round(.9f, .24f, 210, -.35f), 800, 30, 4000, 1.2f);
            for (int i = 0; i < 60; i++) { float x = P.Rand(-1.08f, .16f) * R; int k = P.rng.Next(3); var p = P.Local(x, Face0(x) + Wall(k) - 14); life.Shine(new(p.X, 5 + k * Step + P.Rand(24, 96), p.Y), 7, new(1, .68f, .32f, .1f)); }
        }
        public override bool Trams => false; public override IReadOnlyList<Stop> Stops() => [View(.08f, .06f, 9, 2.5f, 800) with { Lift = 160, Widest = 2000 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "cliff_homes_a" or "cliff_homes_b" or "cliff_homes_c" => ("Hanging homes", "Every family hangs one more room on the beams when a child is born. The beams are old."), "wheel_digger" => ("Wheel digger", "Its driver has never seen the front of it. They talk by com."), "cliff_lift" => ("Cliff lift", "Up at the start of the shift, down at the end. Most people say it the other way around."), "gallery_mouth" => ("Gallery", "Iron comes out. The people who go in are counted twice."), "furnace" => ("Furnace", "The iron leaves Discovery as plates, already cut for ships."), _ => base.Tell(model) };
    }
}
