using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The moons of Jupiter and Saturn.</summary>
public sealed partial class CityPlan
{
    /// <summary>Io: yellow dunes under a sky of blue steel that Jupiter fills, round green farms under shields, and the white home of House Raa, low, plain and without a roof. Nobody builds towers here.</summary>
    sealed class Io(CityPlan plan) : Place(plan)
    {
        /// <summary>The farms: place, half their width.</summary>
        static readonly (float X, float Y, float Size)[] farms = [(-.52f, .40f, 150), (.52f, .44f, 160), (.02f, .80f, 140), (1.06f, .10f, 130), (-1.06f, .06f, 124), (.42f, 1.36f, 170), (-.62f, 1.10f, 160), (1.12f, .96f, 150), (-1.30f, .82f, 150), (1.85f, .55f, 170), (-.34f, 1.85f, 180), (1.05f, 1.95f, 190), (-1.5f, 1.75f, 190), (-2.1f, .5f, 170), (0, 2.7f, 210), (2.1f, 1.6f, 200)];
        static readonly Vector2 volcano = new(1.9f, 9.5f);
        public override void Form() { P.Centre = Vector2.Zero; P.Vents.Add((L(volcano.X, volcano.Y), 700, 0)); foreach (var (x, y, s) in farms) P.level.Add((L(x, y), s * 1.10f, 9)); P.level.Add((L(0, .02f), 118, 13)); foreach (var (x, y) in new[] { (0f, -.27f), (-.22f, -.66f), (.42f, -.36f), (-.62f, -.58f) }) P.level.Add((L(x, y), 70, 10)); }
        public override float Land(Vector2 p)
        {
            var (side, up) = Axes(p); float bend = 60 * MathF.Sin(up / 260) + 90 * MathF.Sin(side / 410), w = (up * .92f + side * .38f + bend) / 150, f = w - MathF.Floor(w);
            // Dunes: a long back, a sharp edge, and a steep side away from the wind.
            float dune = (f < .72f ? Smooth(0, .72f, f) : Smooth(1, .72f, f)) * (5 + 24 * P.noise.At(p.X / 330, p.Y / 330)) * Mathf.Lerp(.45f, 1.15f, Smooth(R * .5f, R * 1.4f, Math.Abs(side) + Math.Max(0, up - R))), y = 4 + dune + 14 * Hills(p, 1300), far = Smooth(R * 2.4f, R * 5, p.DistanceTo(P.Centre));
            float cut = MathF.Pow(Ridges(p, 1500), 2.2f); y += far * 760 * cut * (.35f + .65f * Smooth(.2f, .8f, P.noise.At(p.X / 3600, p.Y / 3600))); float e = p.DistanceTo(L(volcano.X, volcano.Y)); y += 1750 * MathF.Exp(-e / 1500) * Smooth(140, 420, e) + 1150 * Smooth(420, 140, e) * MathF.Exp(-.2f); return P.Leveled(p, y);
        }
        public override void Lay()
        {
            P.Plot(Zone.Palace, L(0, .02f), 172, 132, -P.Ahead); P.Plot(Zone.Plaza, L(0, -.27f), 58, 58, -P.Ahead); P.Plot(Zone.Market, L(-.22f, -.66f), 108, 62, P.Right); P.Plot(Zone.Barracks, L(.42f, -.36f), 140, 104, -P.Right); P.Plot(Zone.Port, L(-.62f, -.58f), 128, 96, P.Right); P.Plot(Zone.Mine, L(.84f, -.22f), 150, 110, -P.Right);
            foreach (var (x, y, z) in new[] { (-.12f, -.50f, Zone.Middle), (.14f, -.52f, Zone.High), (-.32f, -.08f, Zone.Middle), (.30f, -.08f, Zone.High), (.0f, .42f, Zone.Low), (-.80f, -.28f, Zone.Low) }) P.Plot(z, L(x, y), 74, 54, P.Centre - L(x, y));
            Road(20, (0, -1.5f), (0, -.62f), (0, -.34f)); Road(19, (0, -.34f), (.02f, -.20f), (0, -.09f)); Road(11, (-.62f, -.52f), (-.24f, -.56f), (0, -.44f), (.42f, -.26f), (.78f, -.16f)); Road(9, (0, .16f), (0, .34f), (0, .56f)); Road(9, (-.10f, .10f), (-.30f, .14f)); Road(9, (.10f, .10f), (.30f, .16f)); Road(8, (-.62f, -.52f), (-.90f, -.38f), (-1.0f, -.10f));
        }
        public override bool Fill(Block b)
        {
            b.Green = b.Zone == Zone.Palace ? .1f : 0; b.Paved = b.Zone is Zone.Plaza ? .7f : .2f;
            if (b.Zone == Zone.Palace) { P.Solid("raa_home", b.Mid, -P.Ahead, 1.5f, new Color(1.5f, 1.45f, 1.35f)); P.Spots.Add(new(Zone.Palace, P.At(b.Mid), 52, 9, "The home of House Raa", "White walls, orange trees, and no roof. The first House of the Rim shows nobody how rich it is.")); return true; }
            if (b.Zone is not (Zone.Low or Zone.Middle or Zone.High)) return false; for (int i = 0; i < 4; i++) if (i < 2 || P.Chance(.6f)) P.Solid(P.Chance(.6f) ? "plain_a" : "plain_b", b.At(.25f + i % 2 * .5f, .27f + i / 2 * .48f), i / 2 == 0 ? (b.Corners[0] - b.Corners[3]).Normalized() : (b.Corners[3] - b.Corners[0]).Normalized(), P.Rand(.8f, 1.05f), P.Pick(Look.HighWalls)); return true;
        }
        public override void Build()
        {
            P.Build(); P.Rampart.Clear(); var fort = L(.42f, -.36f); foreach (var (o, wide, deep) in new[] { (P.Right, 8, 128f), (P.Ahead, 9, 108f), (-P.Right, 8, 128f), (-P.Ahead, 9, 108f) }) for (int i = 0; i < wide; i++) P.Rampart.Add((fort + (Math.Abs(o.Dot(P.Right)) > .5f ? o * 116 : o * 102) + Side(o) * (i - (wide - 1) / 2f) * 24, o, i == wide / 2 && o == -P.Right));
            foreach (var (x, y, s) in farms) { var at = L(x, y); P.Put("pivot_field", at, x * 9, Vector3.One * (s / 61), new Color(1.05f, 1.85f, .55f) * P.Rand(.85f, 1.1f), 9.4f); var o = Vector2.FromAngle(x * 7); P.Solid("plain_a", at + o * (s * 1.32f), -o, 1, Look.HighWalls[0]); P.Put("helium_tank", at + o * (s * 1.3f) + Side(o) * 24, Face(o), .5f); P.Spots.Add(new(Zone.Fields, On(at), s, 30, "Farm under a shield", "The shield keeps the cold out and the air in. Bread for half the Rim grows under such rings.")); }
        }
        public override void Spread() { for (int i = 0; i < 150; i++) { var p = Vector2.FromAngle(P.Rand(0, 6.28f)) * R * P.Rand(1.2f, 3.6f); float s = P.Rand(.6f, 2.6f); if (P.level.All(l => l.At.DistanceTo(p) > l.Size * 1.3f)) P.Put(CityParts.Any("rock", P.rng), p, P.Rand(0, 6), new Vector3(s, s * P.Rand(.8f, 1.7f), s), Look.Rock, P.Bare(p) - 1); } }
        public override IEnumerable<Sheet> Sheets(bool low) { yield return new(Dome([.. farms.Select(f => (On(L(f.X, f.Y), -1), f.Size * 1.08f, f.Size * .42f))]), "vault"); }
        public override bool Trams => false; public override void People(CityPeople c, CityLife life) { foreach (var b in P.Blocks) c.Around(b); c.Fires(); c.Lamps(); c.Lane("shuttle", [.. Enumerable.Range(0, 32).Select(i => L(1.3f * MathF.Cos(i * .196f), 190, .6f + 1.2f * MathF.Sin(i * .196f)))], 1500, 40, 5000, 1.2f); foreach (var (x, y, s) in farms.Take(7)) c.Walkway([.. Enumerable.Range(0, 20).Select(i => L(x, y) + Vector2.FromAngle(i * MathF.Tau / 20) * s * .64f)], Zone.Fields, 5, 1.4f, true); }
        public override IReadOnlyList<Stop> Stops() => [View(-.02f, .12f, 5, 14.5f, 540) with { Nearest = 6, Widest = 2000, Lift = 14 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "plain_a" or "plain_b" => ("Plain house", "White plaster and a court with one tree. More would be called vain on Io."), "pivot_field" => ("Round farm", "An arm with water turns around the middle, once a day."), _ => base.Tell(model) };
    }

    /// <summary>Europa: a black sea with waves like houses, a castle of pale stone and glass on a single rock, and a few platforms on legs.</summary>
    sealed class Europa(CityPlan plan) : Place(plan)
    {
        const float Rock = 225; Vector2 Isle => L(.06f, .42f); static readonly (float X, float Y, float S)[] skerries = [(.62f, 1.5f, 70), (-1.05f, 1.15f, 90), (-1.7f, .1f, 60), (1.75f, .75f, 110), (.95f, -1.0f, 34), (-.75f, -.98f, 26)];
        public override bool Ground => true; public override (float Cell, float Core, float Reach) Grid => (10, R * 1.1f, R * 3);
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; Add(-.02f, -.34f, 104, 34); Add(-.74f, -.10f, 112, 38); Add(.80f, -.18f, 112, 30); Add(-.80f, .66f, 92, 32); Add(.92f, .62f, 96, 38); P.Bridge(0, 1); P.Bridge(0, 2); void Add(float x, float y, float s, float h) => P.Floor(L(x, y), s, s, h, 8); }
        public override float Land(Vector2 p)
        {
            float y = -70; void Stone(Vector2 at, float size, float high) { float e = p.DistanceTo(at) / size * (1 + .16f * MathF.Sin(MathF.Atan2(p.Y - at.Y, p.X - at.X) * 5 + size) + .10f * (Ridges(p, 60, 3) - .4f)); y = Math.Max(y, e < 1.6f ? high * Smooth(1.12f, .74f, e) + 26 * Ridges(p, 38, 3) * Smooth(1.3f, 1, e) * Smooth(.70f, .82f, e) - 60 * Smooth(1, 1.5f, e) - 6 : -70); }
            Stone(Isle, Rock, 62); foreach (var (x, z, s) in skerries) Stone(L(x, z), s, s * .7f); return y;
        }
        public override void Lay()
        {
            var k = P.Plates; P.Plot(Zone.Plaza, k[0].Mid, 74, 74, -P.Ahead); for (int i = 0; i < 4; i++) { var o = Vector2.FromAngle((i + .5f) * MathF.PI / 2 + MathF.Atan2(P.Ahead.Y, P.Ahead.X)); P.Plot(i < 2 ? Zone.Middle : Zone.High, k[0].Mid + o * 70, 58, 32, -o); }
            P.Plot(Zone.Mine, k[1].Mid, 146, 136, P.Right); P.Plot(Zone.Port, k[2].Mid, 146, 136, -P.Right); P.Plot(Zone.Barracks, k[3].Mid, 126, 112, P.Right); P.Plot(Zone.Market, k[4].Mid - P.Ahead * 34, 112, 58, -P.Right); P.Plot(Zone.Low, k[4].Mid + P.Ahead * 34, 112, 58, -P.Right); P.Plot(Zone.Palace, Isle, 130, 100, -P.Ahead); P.Streets.Add(new([k[4].Mid - P.Right * 80, k[4].Mid + P.Right * 80], 9)); P.Streets.Add(new([k[0].Mid - P.Right * 92, k[0].Mid - P.Right * 44], 20)); P.Streets.Add(new([k[0].Mid + P.Right * 92, k[0].Mid + P.Right * 44], 20));
        }
        public override string? Role(Zone z, float edge) => z == Zone.Low ? P.Chance(.5f) ? "workshop_b" : "tenement_d" : P.Chance(.5f) ? "block_d" : "station_module";
        public override bool Fill(Block b)
        {
            if (b.Zone != Zone.Palace) return false; b.Paved = .4f; P.Put("sea_castle", Isle, Face(-P.Ahead), new Vector3(1.3f, 1.25f, 1.3f), new Color("d8d2c4"), 74); P.Roofs.Add((Isle, P.Ahead, 270, 210, 250)); P.Spots.Add(new(Zone.Palace, new(Isle.X, 74, Isle.Y), 130, 150, "The sea castle", "Walls a hundred meters high, and still the spray comes over them in winter. There are pines inside, under a shield that hisses in the rain.")); return true;
        }
        public override void Build()
        {
            P.Build(); foreach (var (x, y, t) in new[] { (-.36f, -.92f, .4f), (1.45f, -.35f, 1.9f), (-1.5f, .72f, 2.4f), (.25f, 1.25f, 0) }) P.Put("sea_platform", L(x, y), t, new Vector3(1.4f, 1.3f, 1.4f), Look.LowWalls[0], -4);
            // The harbor behind its two arms of stone.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { float a = e * (.12f + i * .085f); var p = Isle - P.Ahead * (Rock + 74 - i * 5) * MathF.Cos(a) + P.Right * (Rock + 74) * MathF.Sin(a) * 1.1f; P.Put("rock_c", p, i * 2.1f, new Vector3(1.5f, .8f, 1.5f), Look.Rock.Lightened(.2f), -4); }
        }
        public override void Spread() { }
        public override void Shape(CityMesh m, bool low) { m.Mark = new(.9f, .5f, 0, 0); var a = Isle - P.Ahead * (Rock + 4); m.Box(new(a.X, 6, a.Y), new(74, 20, 34), P.Ahead, "ashlar", "paving"); }
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) if (b.Zone != Zone.Palace) c.Around(b); foreach (var b in P.Bridges) c.Over(b); c.Fires(); c.Lamps(); foreach (var (x, y, s) in skerries) life.Smoke(On(L(x, y) - P.Ahead * s * .8f) with { Y = 2 }, 16, 26, 5, new(.85f, .9f, .95f, .35f), 6, 0, 1.6f);
            for (int i = 0; i < 9; i++) { float a = i * .7f - 2.8f; var p = Isle + (-P.Ahead * MathF.Cos(a) + P.Right * MathF.Sin(a)) * Rock * 1.05f; life.Smoke(new(p.X, 3, p.Y), 15, 34, 4.5f, new(.85f, .9f, .95f, .42f), 7, 0, 1.4f); }
            c.Lane("shuttle", [.. Enumerable.Range(0, 32).Select(i => L(1.1f * MathF.Cos(i * .196f), 130, .2f + .8f * MathF.Sin(i * .196f)))], 700, 36, 4000, 1.3f, 8); c.Lane("ferry", [.. Enumerable.Range(0, 32).Select(i => L(-.32f + .13f * MathF.Cos(i * .196f), 3.2f, -.62f + .08f * MathF.Sin(i * .196f)))], 400, 5, 3000, 1.5f);
        }
        public override bool Cars => false; public override bool Trams => false;
        /// <summary>The camera keeps above the waves.</summary>
        public override IReadOnlyList<Stop> Stops() => [View(.03f, .08f, -7, 5.5f, 860) with { Lift = 62, Floor = p => Math.Max(P.Y(p), 11), Widest = 1700 }];
        public override (string Name, string Text)? Tell(string model) => model == "sea_platform" ? ("Pump rig", "It drinks the sea and keeps the helium-3. The crew is changed when the waves allow it.") : base.Tell(model);
    }

    /// <summary>Callisto: a camp for soldiers in an old crater. Everything is in rows: tents, barracks, and one drill square after the other.</summary>
    sealed class Callisto(CityPlan plan) : Place(plan)
    {
        readonly List<Block> drills = [];
        public override void Form() => P.Centre = Vector2.Zero;
        public override float Land(Vector2 p)
        {
            float d = p.DistanceTo(P.Centre), a = MathF.Atan2(p.Y, p.X), rim = R * 2.0f * (1 + .06f * MathF.Sin(a * 3) + .04f * MathF.Sin(a * 7)), k = d / rim, crest = k < 1 ? Smooth(.74f, 1, k) : Mathf.Lerp(.3f, 1, MathF.Exp(-(k - 1) * 3)); return 4 + crest * 300 * (.7f + .55f * Ridges(p, 620)) + 2 * Hills(p, 200) + P.Dents(p, Smooth(R * 1.02f, R * 1.3f, d)) + Far(p, 420);
        }
        public override bool Inside(Vector2 p) { var (x, y) = Axes(p); return Math.Abs(x) < R * .97f && Math.Abs(y) < R * .88f; }
        public override void Lay()
        {
            // Seven columns and six rows of equal blocks, straight as a ruler.
            const int nx = 7, ny = 6; float w = R * 1.86f / nx, d = R * 1.68f / ny; for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
            {
                var at = P.Local((i - (nx - 1) / 2f) * w, (j - (ny - 1) / 2f) * d); var zone = (i, j) switch { (3, 2) => Zone.Plaza, (3, 4) => Zone.Palace, (2, 1) or (4, 1) or (1, 3) or (5, 3) => Zone.Barracks, (0, 5) or (6, 5) => Zone.Barracks, (0, 1) => Zone.Port, (6, 2) => Zone.Mine, (0, 3) => Zone.Market, (2, 3) or (4, 3) => Zone.High, (3, 5) or (2, 5) or (4, 5) => Zone.Middle, (3, 1) or (3, 0) or (1, 1) or (5, 1) or (3, 3) or (1, 5) or (5, 5) => Zone.Works, _ => Zone.Low }; P.Plot(zone, at, w - 24, d - 24, -P.Ahead);
            }
            for (int i = 0; i <= nx; i++) { float x = (i - nx / 2f) * w; Line(x, -R * .86f, x, R * .86f, i is 3 or 4 ? 24 : 20); } for (int j = 0; j <= ny; j++) { float y = (j - ny / 2f) * d; Line(-R * .95f, y, R * .95f, y, 20); }
            void Line(float x, float y, float u, float v, float wide) { var a = P.Local(x, y); var b = P.Local(u, v); P.Streets.Add(new([.. Enumerable.Range(0, 9).Select(k => a.Lerp(b, k / 8f))], wide)); }
        }
        public override bool Fill(Block b)
        {
            var f = -P.Ahead; var s = Side(f); b.Paved = .3f; if (b.Zone == Zone.Low) { for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) P.Solid("tents", b.Mid + s * (i - 1.5f) * 45 + f * (j - 1.5f) * 42, f, new Vector3(1, 1.15f, 1), new Color("b9b09c")); P.Put("flag_pole", b.Mid, Face(f), 1.6f); return true; }
            // A drill square: bare stone, a line of flags, and nowhere to stand in the shade.
            if (b.Zone == Zone.Works) { b.Green = 0; b.Paved = 1; drills.Add(b); for (int i = 0; i < 7; i++) P.Put("flag_pole", b.Mid + s * (i - 3) * b.Wide * .13f - f * b.Deep * .43f, Face(f), 1.2f); return true; }
            if (b.Zone is Zone.High or Zone.Middle) { for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) P.Solid("barracks", b.Mid + s * (i - 1) * 58 + f * (j - 1) * 58, f, 1, P.Pick(Look.MiddleWalls)); return true; }
            if (b.Zone == Zone.Palace) { P.Solid("needle_guard", b.Mid, f, .42f, Look.MiddleWalls[0]); foreach (int e in new[] { -1, 1 }) { P.Solid("shield_generator", b.Mid + s * e * 66, f, 1, Look.MiddleWalls[0]); P.Put("banner_long", b.Mid + s * e * 28 + f * 62, Face(f), 1.4f); } P.Spots.Add(new(Zone.Palace, P.At(b.Mid), 70, 100, "Headquarters", "From up here an officer sees every square of the camp, and every square knows it.")); return true; } return false;
        }
        public override void Build() { P.Build(); for (int i = 0; i < 8; i++) for (int j = 0; j < 7; j++) if ((i + j) % 3 == 0 || i is 0 or 7 || j is 0 or 6) P.Solid("watch_mast", P.Local((i - 3.5f) * R * 1.86f / 7 + 9, (j - 3) * R * 1.68f / 6 + 9), -P.Ahead, 1.15f, Look.MiddleWalls[1]); P.Rampart.Clear(); float x = R * 1.0f, y = R * .92f; Side(new(-x, -y), new(x, -y)); Side(new(x, -y), new(x, y)); Side(new(x, y), new(-x, y)); Side(new(-x, y), new(-x, -y)); void Side(Vector2 a, Vector2 b) { int n = (int)(a.DistanceTo(b) / 24); var d = (b - a).Normalized(); var o = new Vector2(d.Y, -d.X); for (int i = 0; i < n; i++) { var p = a.Lerp(b, (i + .5f) / n); P.Rampart.Add((P.Local(p.X, p.Y), P.Right * o.X + P.Ahead * o.Y, o.Y < -.5f && i == n / 2)); } } }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); foreach (var b in P.Blocks.Where(b => b.Zone == Zone.Low)) c.Gathering(P.At(b.Mid), Zone.Barracks, 30, 8, 60); var f = -P.Ahead; var s = Side(f); foreach (var (b, k) in drills.Select((b, k) => (b, k))) { var ranks = new List<(Vector3, float, Color, Stance)>(); for (int n = 0; n < 4; n++) for (int i = 0; i < 12; i++) for (int j = 0; j < 7; j++) ranks.Add((P.At(b.Mid + s * ((n % 2 - .5f) * b.Wide * .44f + (i - 5.5f) * 4.2f) + f * ((n / 2 - .5f) * b.Deep * .40f + (j - 3) * 5)) + new Vector3(0, .06f, 0), Face(f), (n + k) % 3 == 0 ? new Color("8a7a5c") : new Color("5d636b"), (n + k) % 3 == 1 ? Stance.Cheers : Stance.Stands)); life.Stand(k % 3 == 2 ? "trooper_f" : "trooper", ranks, CityLife.Part.People); } }
        public override bool Trams => false; public override IReadOnlyList<Stop> Stops() => [View(.0f, -.18f, 9, 20, 900)];
        public override (string Name, string Text)? Tell(string model) => model switch { "tents" => ("Tents", "Recruits sleep here, eight to a tent, until somebody decides that they are soldiers."), "watch_mast" => ("Watch tower", "Its light goes over the tents all night. It looks inward more often than outward."), _ => base.Tell(model) };
    }

    /// <summary>Ganymede: towers like green stems in an endless forest, and a palace that hangs on cables over a bay.</summary>
    sealed class Ganymede(CityPlan plan) : Place(plan)
    {
        public override void Form() { P.Water = 0; P.Centre = P.Ahead * R * .16f; }
        /// <summary>The sea lies in front, and a bay cuts deep into the land below the palace.</summary>
        public override float Land(Vector2 p)
        {
            var (x, y) = Axes(p); float shore = -.60f * R + 150 * (Hills(new(x, 0), 520, 3) - .5f), bay = Smooth(150, 96, Math.Abs(x) + 14 * MathF.Sin(y / 60)) * Smooth(-.10f * R, -.24f * R, y), t = y - shore, h = 13 * Smooth(-6, 90, t) - 18 * Smooth(20, -150, t) + 46 * Smooth(120, 900, t); h = Mathf.Lerp(h, -14, bay); float cape = Smooth(120, 60, Math.Abs(Math.Abs(x) - 190)) * Smooth(110, 40, Math.Abs(y + .40f * R)); h = Mathf.Lerp(h, Math.Max(h, 30), cape);
            return h + Smooth(R * .9f, R * 2.2f, y + Math.Abs(x) * .3f) * 420 * Ridges(p, 1500) + Far(p, 900, 2.6f) * Smooth(-R, R, y);
        }
        public override bool Inside(Vector2 p) { var (x, y) = Axes(p); return y > -.52f * R && y < .92f * R && Math.Abs(x) < R * (.96f - .2f * Math.Max(0, y / R)); }
        public override Zone ZoneAt(Vector2 p) { var (x, y) = Axes(p); float k = y / R + P.noise.At(p.X / 240, p.Y / 240) * .3f; return k < .10f ? Zone.High : k < .46f ? Zone.Middle : Zone.Low; }
        public override void Lay() { P.Anchor(); P.Seat = null; P.Lay(); P.Complete(); }
        public override string? Role(Zone z, float edge) => P.Chance(z == Zone.High ? .42f : .24f) ? "leaf_tower" : z == Zone.Low ? "tenement_c" : P.Chance(.5f) ? "garden_terrace" : null;
        public override bool Fill(Block b) { if (b.Zone == Zone.Palace) b.Zone = Zone.Park; if (b.Zone is Zone.Low or Zone.Middle && P.Chance(.42f)) { b.Zone = Zone.Park; } return false; }
        public override void Build()
        {
            P.Build(); var at = L(0, -.40f); P.Put("hanging_palace", at, Face(-P.Ahead), new Vector3(1.5f, 1.35f, 1.5f), Colors.White, 14); P.Roofs.Add((at, P.Ahead, 270, 80, 200)); P.Spots.Add(new(Zone.Palace, new(at.X, 90, at.Y), 130, 110, "The hanging palace", "Marble on cables between two pylons, with gardens that trail down to the sea. Its columns tell the story of the House."));
            for (int i = 0; i < 46; i++) { var p = P.Local(P.Rand(-1.5f, 1.5f) * R, P.Rand(.5f, 2.2f) * R); if (!Inside(p) && P.Bare(p) > 8 && P.Slope(p) < .35f) P.Solid("leaf_tower", p, -P.Ahead, P.Rand(.7f, 1.2f), P.Pick(Look.HighWalls)); }
        }
        public override void Spread() { P.Spread(); for (int i = 0; i < 5200; i++) { var p = P.Centre + Vector2.FromAngle(P.Rand(0, 6.283f)) * R * P.Rand(.3f, 2.3f); if (P.Bare(p) < 7 || P.Slope(p) > .7f || Inside(p) && P.Blocks.Any(b => p.DistanceSquaredTo(b.Mid) < b.Wide * b.Wide * .6f) || Inside(p) && P.Blocked(p)) continue; P.Tree(p, P.Rand(1.3f, 3.1f)); } }
        public override IReadOnlyList<Stop> Stops() => [View(0, -.32f, 11, 7, 700) with { Lift = 74, Widest = 2400 }];
        public override (string Name, string Text)? Tell(string model) => model == "leaf_tower" ? ("Stem tower", "A garden on every floor. The forest does not stop at the door here.") : base.Tell(model);
    }

    /// <summary>Titan: an amber haze that never lifts, a lake as black as oil, and lamps everywhere: on masts, on houses, and in towers shaped like lanterns.</summary>
    sealed class Titan(CityPlan plan) : Place(plan)
    {
        public override void Form() { P.Water = 0; P.Centre = P.Ahead * R * .14f; }
        public override float Land(Vector2 p) { var (x, y) = Axes(p); float shore = -.40f * R + 200 * (Hills(new(x, 3), 480, 3) - .5f) + 90 * MathF.Cos(x / 330), t = y - shore; return 8 * Smooth(-8, 60, t) - 14 * Smooth(20, -120, t) + 90 * Smooth(R * .9f, R * 2.4f, p.DistanceTo(P.Centre)) * Hills(p, 700) * Smooth(-60, 200, t); }
        public override bool Inside(Vector2 p) => P.InTown(p) && Axes(p).Up > -.56f * R; public override void Lay() { P.Anchor(); P.Seat = null; P.Lay(); P.Complete(); }
        public override string? Role(Zone z, float edge) => z switch { Zone.High => P.Chance(.55f) ? "lantern_tower" : P.Chance(.5f) ? "ice_dome" : "high_hall", Zone.Middle => P.Chance(.20f) ? "lantern_tower" : P.Chance(.4f) ? "ice_dome" : null, _ => null };
        public override bool Fill(Block b)
        {
            if (b.Zone != Zone.Palace) return false; b.Paved = .9f; for (int i = 0; i < 7; i++) { var o = i == 0 ? Vector2.Zero : Vector2.FromAngle(i * MathF.Tau / 6) * 48; P.Solid("lantern_tower", b.Mid + o, -P.Ahead, i == 0 ? 2.1f : .95f, Look.HighWalls[i % 2]); } P.Spots.Add(new(Zone.Palace, P.At(b.Mid), 70, 230, "The great lantern", "Whoever rules Titan sits in its light. Ships steer by it when the haze closes.")); return true;
        }
        public override void Build()
        {
            P.Build(); foreach (var s in P.Streets.Where(s => s.Width >= 20)) { float len = 0; for (int i = 0; i + 1 < s.Line.Length; i++) len += s.Line[i].DistanceTo(s.Line[i + 1]); for (float t = 40; t < len; t += 105) { var (p, d) = Along(s.Line, t); var q = p + Side(d) * (s.Width / 2 - 1.5f); if (!P.Blocked(q)) P.Put("lamp_mast", q, 0, 1); } }
            for (int i = 0; i < 16; i++) { var p = L(-.75f + i * .1f, -.55f - i % 3 * .10f); if (P.Bare(p) < -2) { P.Put("lamp_mast", p, i, 1.1f, -1); if (P.Fires.Count < 12) P.Fires.Add((p, 70, 1.3f)); } }
        }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); foreach (var t in P.Things.GetValueOrDefault("lamp_mast") ?? []) life.Shine(t.At + new Vector3(0, 44, 0), 26, new(1, .62f, .22f, .62f)); foreach (var t in P.Things.GetValueOrDefault("lantern_tower") ?? []) life.Shine(t.At + new Vector3(0, 60 * t.Scale.Y, 0), 46 * t.Scale.X, new(1, .55f, .18f, .34f)); }
        public override IReadOnlyList<Stop> Stops() => [View(0, -.10f, 10, 8, 760) with { Lift = 34 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "lantern_tower" => ("Lantern tower", "Homes behind amber glass. Nobody on Titan ever turns the light off."), "lamp_mast" => ("Lamp mast", "Without these nobody would find the way home at noon."), _ => base.Tell(model) };
    }

    /// <summary>Iapetus: a moon with a black side and a white side. The line between them runs through the middle of the town, along the ridge around the waist of the moon.</summary>
    sealed class Iapetus(CityPlan plan) : Place(plan)
    {
        public override void Form() => P.Centre = Vector2.Zero;
        public override float Land(Vector2 p) { var (x, y) = Axes(p); float d = p.DistanceTo(P.Centre), ridge = MathF.Exp(-MathF.Pow((x - 40 * MathF.Sin(y / 700)) / (130 + .10f * Math.Max(0, y)), 2)) * Smooth(R * .62f, R * 2.6f, y) * 900 * (.55f + .75f * Ridges(p, 460)); return Plain(p, 60) + ridge + P.Dents(p, Smooth(R * 1.02f, R * 1.7f, d)); }
        public override void Lay() { P.Anchor(); P.Seat = null; P.Lay(); P.Complete(); }
        public override string? Role(Zone z, float edge) => z is Zone.High or Zone.Middle ? P.Chance(.55f) ? "plain_b" : P.Chance(.6f) ? "ice_dome" : "mid_house" : z == Zone.Low ? "plain_a" : null;
        /// <summary>White houses on the black ground, black houses on the white.</summary>
        public override bool Fill(Block b)
        {
            if (b.Zone != Zone.Palace) return false; b.Paved = 1; foreach (int e in new[] { -1, 1 }) P.Solid("spire_d", b.Mid + P.Right * e * 30, -P.Ahead, 1.15f, e < 0 ? Look.HighWalls[1] : Look.HighWalls[0]); P.Spots.Add(new(Zone.Palace, P.At(b.Mid), 60, 200, "The two towers", "One is black and stands on the white side. The other is white and stands on the black side. Their owner is the same.")); return true;
        }
        public override void Build() { P.Build(); foreach (var (name, list) in P.Things) if (CityParts.Size(name).Y > 3 && name is not ("lamp" or "statue" or "plaza" or "flag_pole")) for (int i = 0; i < list.Count; i++) { var t = list[i]; bool dark = Axes(new(t.At.X, t.At.Z)).Side < 0; var c = dark ? new Color("1f1d1d") : new Color("f4f1ea"); list[i] = t with { Tint = c * P.Rand(.9f, 1.1f) }; } }
        public override IReadOnlyList<Stop> Stops() => [View(0, .06f, 0, 13, 900)];
    }

    /// <summary>Enceladus: a harbor on the floor of a canyon of blue ice, with domes on its ledges and fountains of ice behind it, higher than any tower.</summary>
    sealed class Enceladus(CityPlan plan) : Place(plan)
    {
        /// <summary>The middle line of the canyon and half its width at the water.</summary>
        static float Bend(float y) => 85 * MathF.Sin(y / 330 + .6f) + 30 * MathF.Sin(y / 120);
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; for (int i = 0; i < 9; i++) P.Vents.Add((L(-1.5f + i * .38f + P.Rand(-.1f, .1f), P.Rand(1.7f, 3.4f)), P.Rand(.8f, 1.7f), 0)); }
        public override float Land(Vector2 p)
        {
            var (x, y) = Axes(p); float off = Math.Abs(x - Bend(y)), wide = 74 + 26 * P.noise.At(y / 160, x > 0 ? 2 : 7), t = off - wide, h = -12 + 17 * Smooth(-6, 5, t) + 40 * Smooth(122, 140, t) + 46 * Smooth(262, 284, t) + 70 * Smooth(420, 470, t), wild = Smooth(430, 700, t); return h + wild * (60 * Hills(p, 500) + 30 * Ridges(p, 150, 3)) + (Ridges(p, 45, 3) - .4f) * 9 * (Smooth(118, 126, t) * Smooth(146, 136, t) + Smooth(258, 266, t) * Smooth(292, 280, t) + Smooth(415, 425, t)) + Far(p, 420, 2.4f);
        }
        public override bool Inside(Vector2 p) { var (x, y) = Axes(p); return Math.Abs(y) < R * 1.0f && Math.Abs(x) < 500; }
        public override void Lay()
        {
            // Three ledges on each side, with a row of blocks and a street on every one.
            foreach (int e in new[] { -1, 1 }) for (int k = 0; k < 3; k++)
            {
                float mid = new[] { 148f, 280f, 430f }[k], step = 104; var line = new List<Vector2>(); for (float y = -R * .96f; y <= R * .97f; y += 24) line.Add(P.Local(Bend(y) + e * (mid - 58), y)); P.Streets.Add(new([.. line], k == 0 ? 22 : 13));
                int n = (int)(R * 1.86f / step); for (int i = 0; i < n; i++) { float y = -R * .9f + (i + .5f) * step; var at = P.Local(Bend(y) + e * mid, y); var on = P.Local(Bend(y) + e * (mid - 58), y); var zone = (e, k, i) switch { (1, 0, 2) => Zone.Port, (-1, 0, 3) => Zone.Market, (1, 0, 6) => Zone.Plaza, (-1, 0, 8) => Zone.Barracks, (1, 1, 9) => Zone.Mine, (-1, 1, 6) => Zone.Palace, (_, 0, _) => Zone.Middle, (_, 1, _) => i > 4 ? Zone.High : Zone.Middle, _ => Zone.Low }; P.Plot(zone, at, zone is Zone.Port or Zone.Barracks or Zone.Mine ? 98 : 88, 84, on - at); }
            }
            foreach (float y in new[] { -.42f, .10f, .62f }) { Vector2 Foot(int e) { float o = 86; while (o < 170 && P.Bare(P.Local(Bend(y * R) + e * o, y * R)) < 2.5f) o += 3; return P.Local(Bend(y * R) + e * o, y * R); } var a = Foot(-1); var b = Foot(1); P.Bridges.Add((a, b, 13, P.Bare(a), P.Bare(b))); P.Streets.Add(new([a, b], -18)); }
        }
        public override string? Role(Zone z, float edge) => z is Zone.High or Zone.Middle ? P.Chance(.5f) ? "ice_dome" : z == Zone.High ? "high_house" : null : null;
        public override void Build()
        {
            P.Build(); for (int i = 0; i < 13; i++) { float y = R * (-.86f + i * .145f); if (new[] { -.42f, .10f, .62f }.Any(b => Math.Abs(y / R - b) < .07f)) continue; int e = i % 2 * 2 - 1; var at = P.Local(Bend(y) + e * 58, y); var d = -P.Right * e; P.Put("pier", at, Face(d), new Vector3(1, .9f, 1.1f), Colors.White, 0); P.Put(i % 3 == 0 ? "sail_barge" : "ferry", at + d * 14 + P.Ahead * 11, Face(d), Vector3.One, Colors.White, 0); }
            foreach (var (y, len, kind) in new[] { (-.20f, 120f, ShipKind.Hauler), (.36f, 150f, ShipKind.Torchship) }) { var at = P.Local(Bend(y * R), y * R); P.Moored.Add((kind, new(at.X, 9, at.Y), Face(-P.Ahead) + .12f, len)); }
        }
        public override bool Trams => false; public override IReadOnlyList<Stop> Stops() => [View(-.02f, .02f, 3, 13, 640) with { Lift = 30, Shade = 2000 }];
    }
}
