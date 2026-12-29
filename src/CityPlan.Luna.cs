using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Luna outside the capital: the crowded shore, the Serpent Sea, and the side that visitors are not shown.</summary>
public sealed partial class CityPlan
{
    /// <summary>The Sea of Serenity: a cliff of towers, shoulder to shoulder, along water that has no light of its own. It has no end to the left, to the right or behind.</summary>
    sealed class Serenity(CityPlan plan) : Mars(plan)
    {
        const float Step = 92; static readonly string[] tall = ["tower_a", "tower_c", "tower_d", "tower_f", "tower_e", "tower_b"];
        float Shore(float x) => -.10f * R + 105 * MathF.Sin(x / 330 + .5f) - .00022f * x * x;
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; }
        public override float Land(Vector2 p) { var (x, y) = Axes(p); float t = y - Shore(x); return 8 * Smooth(-2, 6, t) - 24 * Smooth(4, -40, t) + 130 * Smooth(900, 4200, t) * Hills(p, 1600); }
        public override bool Inside(Vector2 p) { var (x, y) = Axes(p); return Math.Abs(x) < R * 1.25f && y > Shore(x) && y < Shore(x) + 640; }
        public override void Lay()
        {
            float[] lines = [16, 128, 240, 358, 480]; for (int k = 0; k < lines.Length; k++) P.Streets.Add(new([.. Enumerable.Range(0, 61).Select(i => { float x = (i / 30f - 1) * R * 1.2f; return P.Local(x, Shore(x) + lines[k]); })], k == 1 ? 26 : 19));
            for (int i = -10; i <= 10; i++) { float x = (i + .5f) * Step * 1.06f; P.Streets.Add(new([P.Local(x, Shore(x) + 20), P.Local(x, Shore(x) + 560)], i is 0 ? 24 : 10)); }
            for (int k = 0; k < 5; k++) for (int i = -10; i <= 10; i++) { float x = i * Step * 1.06f, deep = k < 4 ? lines[Math.Min(k + 1, 4)] - lines[k] - 22 : 96; var zone = (k, i) switch { (0, 0) => Zone.Plaza, (1, 2) => Zone.Palace, (1, -3) => Zone.Market, (2, -6) => Zone.Barracks, (1, 7) => Zone.Port, (3, 6) => Zone.Mine, (0, _) => Zone.High, (1 or 2, _) => Zone.Middle, _ => Zone.Low }; P.Plot(zone, P.Local(x, Shore(x) + (k < 4 ? (lines[k] + lines[k + 1]) / 2 : 540)), Step - 7, deep, -P.Ahead); }
        }
        public override bool Fill(Block b)
        {
            if (b.Zone == Zone.Palace) { b.Paved = 1; P.Solid("spire_b", b.Mid, -P.Ahead, new Vector3(1.5f, 2.5f, 1.5f), Look.HighWalls[0]); Say(Zone.Palace, b.Mid, 50, 260, "The Prefect's tower", "Five million people live between this tower and the next one. All of them can see its clock."); return true; }
            if (b.Zone is not (Zone.High or Zone.Middle or Zone.Low)) return false; b.Paved = 1; b.Green = 0; var f = b.Zone == Zone.High || P.Chance(.5f) ? -P.Ahead : P.Ahead; int n = b.Zone == Zone.Low ? 2 : P.Chance(.45f) ? 2 : 1; var walls = b.Zone == Zone.High ? Look.HighWalls : b.Zone == Zone.Middle ? Look.MiddleWalls : Look.LowWalls;
            for (int i = 0; i < n; i++) { var at = b.Mid + P.Right * (n == 1 ? 0 : (i * 2 - 1) * 21); string piece = P.Pick(tall); var size = CityParts.Size(piece); float w = n == 1 ? 78 : 40, k = w / size.X, h = (n == 1 ? P.Rand(1.7f, 2.6f) : P.Rand(1.2f, 2.0f)) * (b.Zone == Zone.High ? 1 : 1.2f); P.Solid(piece, at, f, new Vector3(k, h, Math.Min(k * 1.2f, (b.Deep - 4) / size.Z)), P.Pick(walls)); if (b.Zone == Zone.High && P.Chance(.55f)) P.Boards.Add(new(P.At(at) + new Vector3(0, size.Y * h * P.Rand(.35f, .75f), 0) - Fore * (size.Z * Math.Min(k * 1.2f, (b.Deep - 4) / size.Z) / 2 + 2), Face(-P.Ahead), w * .62f, w * .31f)); }
            return true;
        }
        public override void Build()
        {
            P.Build(); for (int i = -10; i <= 10; i++) { float x = (i + .5f) * Step * 1.06f; if (i % 2 == 0) { P.Put("pier", P.Local(x, Shore(x) - 14), Face(-P.Ahead), new Vector3(1.4f, 1, 1.6f), Colors.White, 0); P.Put("ferry", P.Local(x + 13, Shore(x) - 20), Face(-P.Ahead), 1.2f, 0); } }
            Sprawl(tall, 1500, .72f, 5.2f, p => { var (x, y) = Axes(p); return y > Shore(x) + 630 || Math.Abs(x) > R * 1.12f && y > Shore(x) + 30; }, 1.1f, 2.6f, [.. Look.MiddleWalls, .. Look.LowWalls]);
        }
        public override void Spread() { }
        public override void Shape(CityMesh m, bool low)
        {
            Vector2 Edge(float t, float off) { float x = (t * 2 - 1) * R * 1.9f; return P.Local(x, Shore(x) + off); } Kerb(m, 80, t => Edge(t, -3), t => Edge(t, 8), 8.3f);
            // Walkways between the towers of the first rows, at three heights.
            for (int i = -9; i < 9; i++) for (int k = 0; k < 3; k++) { if ((i * 5 + k * 3) % 4 == 0) continue; float x = i * Step * 1.06f, y = 62 + k * 58 + i % 3 * 9, off = k % 2 == 0 ? 72 : 184; var a = P.Local(x, Shore(x) + off); float u = x + Step * 1.06f; var b = P.Local(u, Shore(u) + off); m.Mark = new(1, .4f, 0, 0); m.Bar(new(a.X, y, a.Y), new(b.X, y, b.Y), 6, 4.5f, "strip"); m.Mark = new(1, 0, .7f, 0); m.Bar(new(a.X, y - 2.6f, a.Y), new(b.X, y - 2.6f, b.Y), 1, .4f, "lampcool"); }
        }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); foreach (var (up, speed, gap, size) in new[] { (70f, 30f, 34f, 1.4f), (130f, 42f, 46f, 1.4f), (210f, 52f, 70f, 1.8f) }) c.Lane("hover_car", [.. Enumerable.Range(0, 64).Select(i => { float t = (i < 32 ? i : 63 - i) / 31f, x = (t * 2 - 1) * R * 1.9f, o = (up > 200 ? -40 : 128) + (i < 32 ? 9 : -9); var p = P.Local(x, Shore(x) + o); return new Vector3(p.X, up, p.Y); })], gap, speed, 2600, size, 4); c.Lane("shuttle", [.. Enumerable.Range(0, 48).Select(i => L(1.3f * MathF.Cos(i * .131f), 330, -.1f + .5f * MathF.Sin(i * .131f)))], 300, 44, 4000, 1.4f, 12); }
        public override bool Trams => true; public override IReadOnlyList<Stop> Stops() => [View(.02f, .04f, 12, 4.5f, 760) with { Lift = 120, Floor = p => Math.Max(P.Y(p), 4) }];
        public override (string Name, string Text)? Tell(string model) => model.StartsWith("tower_") ? ("Tower block", "Sixty floors, four lifts, and two of them work.") : base.Tell(model);
    }

    /// <summary>Mare Anguis: a narrow sea that winds like a snake between banks of old tenements. Their lowest doors open onto the water.</summary>
    sealed class Serpent(CityPlan plan) : Mars(plan)
    {
        const float Half = 66; static float Bend(float y) => 215 * MathF.Sin(y / 235 + .3f); static float Lean(float y) => 215 / 235f * MathF.Cos(y / 235 + .3f);
        /// <summary>A place beside the water: meters along the town, and meters from the middle of the channel to one side.</summary>
        Vector2 Bank(float y, float off) { var n = new Vector2(1, -Lean(y)).Normalized(); return P.Local(Bend(y) + n.X * off, y + n.Y * off); }
        float Off(Vector2 p) { var (x, y) = Axes(p); float best = 1e9f; for (int i = -6; i <= 6; i++) { float v = y + i * 42; best = Math.Min(best, new Vector2(x - Bend(v), y - v).Length()); } return best; }
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; }
        public override float Land(Vector2 p) { float t = Off(p) - Half, y = Axes(p).Up; t = Mathf.Lerp(t, Math.Max(t, 0) + 8, Smooth(R * 5, R * 6, Math.Abs(y))); return 5 * Smooth(-2, 6, t) - 16 * Smooth(5, -30, t) + 13 * Smooth(118, 128, t) + 15 * Smooth(236, 246, t) + 80 * Smooth(500, 2600, t) * Hills(p, 900); }
        public override bool Inside(Vector2 p) { var (x, y) = Axes(p); return Math.Abs(y) < R * 1.05f && Math.Abs(x) < R * .75f && Off(p) > Half; }
        public override void Lay()
        {
            foreach (int e in new[] { -1, 1 }) foreach (var (off, w) in new[] { (12f, 20f), (122f, 13f), (240f, 13f) }) P.Streets.Add(new([.. Enumerable.Range(0, 71).Select(i => Bank((i / 35f - 1) * R, e * (Half + off)))], w));
            foreach (int k in new[] { 0, 1, 2 }) foreach (int e in new[] { -1, 1 }) for (float y = -R * .98f; y < R; y += 47) { var at = Bank(y, e * (Half + new[] { 68f, 182f, 300f }[k])); if (P.Blocks.Any(b => b.Mid.DistanceTo(at) < 97) || Off(at) < Half + 52) continue; P.Plot(Zone.Low, at, 88, 88, Bank(y, 0) - at); }
            // The places with a job take the blocks that are nearest to where they belong.
            foreach (var (z, x, y) in new[] { (Zone.Plaza, .0f, -.05f), (Zone.Market, -.34f, -.22f), (Zone.Port, .46f, -.40f), (Zone.Palace, .18f, .34f), (Zone.Barracks, -.46f, .30f), (Zone.Mine, .52f, .62f), (Zone.Middle, .30f, .10f), (Zone.Middle, -.2f, .52f) }) if (P.Blocks.Where(b => b.Zone == Zone.Low).MinBy(b => b.Mid.DistanceTo(L(x, y))) is { } best) best.Zone = z;
            for (float y = -.78f; y < .95f; y += .29f) { var a = Bank(y * R, -Half - 5); var b = Bank(y * R, Half + 5); P.Bridges.Add((a, b, 11, 5, 5)); P.Streets.Add(new([a, b], -14)); }
        }
        public override bool Fill(Block b)
        {
            if (b.Zone == Zone.Low) { b.Paved = .6f; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { var at = b.At((i + .5f) / 3, (j + .5f) / 3); if ((i, j) == (1, 1)) { P.Put("clutter", at, i, 1.2f); continue; } P.Solid(P.Pick(new[] { "tenement_a", "tenement_b", "tenement_d", "tenement_c" }), at, Street(b, at), new Vector3(1.05f, Off(b.Mid) < Half + 90 ? P.Rand(.5f, .8f) : P.Rand(.8f, 1.75f), 1.15f), P.Wall(Zone.Low)); } return true; }
            if (b.Zone != Zone.Palace) return false; b.Paved = .8f; P.Solid("old_tower", b.Mid, P.Centre - b.Mid, new Vector3(1.1f, 1.75f, 1.1f), Look.MiddleWalls[1]); Say(Zone.Palace, b.Mid, 45, 160, "The harbor master's towers", "Two bells. The high one is for ships, and the low one is for the rent."); return true;
        }
        public override void Build()
        {
            P.Build(); foreach (int e in new[] { -1, 1 }) for (float y = -R * 1.0f; y < R * 1.5f; y += 33) { var at = Bank(y, e * (Half - 9)); if (P.Bridges.Any(b => Geometry2D.GetClosestPointToSegment(at, b.From, b.To).DistanceTo(at) < 22)) continue; int k = P.rng.Next(5); var f = Bank(y, 0) - at; if (k < 2) P.Put("stilt_shack", at, Face(f), new Vector3(.8f, .8f, .8f), P.Pick(Look.LowWalls), -2); else if (k < 4) P.Put(k == 2 ? "sail_barge" : "ferry", Bank(y, e * (Half - 14)), Face(P.Ahead) + MathF.Atan(Lean(y)) * -1 + P.Rand(-.1f, .1f), .9f, 0); else P.Put("pier", at, Face(f), 1, 0); }
            Sprawl(["tenement_a", "tenement_b", "tenement_c", "tenement_d", "tower_b", "block_b"], 1300, .5f, 4.2f, p => { var (x, y) = Axes(p); return Off(p) > Half + 366 || Math.Abs(y) > R * 1.03f && Off(p) > Half + 30; }, .9f, 1.8f, [.. Look.LowWalls, .. Look.LowWalls, .. Look.MiddleWalls]);
        }
        public override void Spread() { }
        public override void Shape(CityMesh m, bool low)
        {
            foreach (int e in new[] { -1, 1 }) Kerb(m, 110, t => Bank((t * 2.4f - 1) * R, e * (Half - 2)), t => Bank((t * 2.4f - 1) * R, e * (Half + 6)), 5.25f);
            // Lines with washing from bank to bank, wherever the sea is narrow, and stairs down to the water.
            Color[] cloth = [new(.95f, .3f, 0, 0), new(.75f, .5f, 0, 0), new(.6f, .4f, 0, 0)]; var r = new Random(6); string[] linen = ["cloth", "cloth", "marble", "paint"];
            for (int i = 0; i < 46; i++) { float y = (-.95f + i * .042f) * R; int e = i % 2 * 2 - 1; Vector2 a = Bank(y, e * (Half + 24)), b = Bank(y + 30, e * (Half - 26)); float h = 13 + i % 5 * 3; m.Mark = new(.6f, .5f, 0, 0); m.Bar(new(b.X, -4, b.Y), new(b.X, h - 3, b.Y), .5f, .5f, "rust"); Vector3 A(float t) { var p = a.Lerp(b, t); return new(p.X, h - 3 * t - 8 * t * (1 - t), p.Y); } m.Bar(A(0), A(.5f), .12f, .12f, "steel"); m.Bar(A(.5f), A(1), .12f, .12f, "steel"); for (int k = 1; k < 9; k++) { var q = A(k / 9f); var u = (A(k / 9f + .03f) - q).Normalized() * 1.1f; float d = 1.6f + (float)r.NextDouble() * 1.6f; m.Mark = cloth[k % 3]; string s = linen[r.Next(4)]; m.Quad(q - u - Vector3.Up * d, q + u - Vector3.Up * d, q + u, q - u, s); m.Quad(q + u - Vector3.Up * d, q - u - Vector3.Up * d, q - u, q + u, s); } }
        }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); c.Lane("ferry", [.. Enumerable.Range(0, 64).Select(i => { float y = ((i < 32 ? i : 63 - i) / 15.5f - 1) * R; var p = Bank(y, i < 32 ? 20 : -20); return new Vector3(p.X, .2f, p.Y); })], 190, 5, 2500, 1); foreach (int e in new[] { -1, 1 }) for (float y = -R; y < R * 1.4f; y += 58) { var p = Bank(y, e * (Half + 3)); life.Shine(new(p.X, 8, p.Y), 11, new(1, .70f, .36f, .7f)); } }
        public override IReadOnlyList<Stop> Stops() => [View(.0f, .06f, 3, 27, 880) with { Lift = 0, Floor = p => Math.Max(P.Y(p), 3) }];
        public override (string Name, string Text)? Tell(string model) => model switch { "stilt_shack" => ("Shack on the water", "Outside the city, says the owner of the bank. Inside, says the tax."), _ when model.StartsWith("tenement") => ("Tenement", "Nine floors, and the lowest one belongs to the sea at every spring tide."), _ => base.Tell(model) };
    }

    /// <summary>The far side of Luna: gray dust, a black sky without Earth, tanks in endless rows, torches of burning gas, and warships that lie without lights behind the next ridge.</summary>
    sealed class FarSide(CityPlan plan) : Mars(plan)
    {
        public override void Form() { P.Centre = Vector2.Zero; for (int i = 0; i < 30; i++) P.bowls.Add((Vector2.FromAngle(i * 2.4f + 1) * R * (1.55f + i * .22f), 90 + i * 97 % 460, .17f)); }
        public override float Land(Vector2 p) { var (x, y) = Axes(p); float d = p.Length(), wild = Smooth(R * 1.02f, R * 1.5f, d), ridge = Bell(y - 1.75f * R - 160 * MathF.Sin(x / 700), 260) * (150 + 190 * Ridges(p, 420)); return 4 + 50 * wild * (Hills(p, 700) - .4f) + P.Dents(p, wild) + ridge + Far(p, 700, 3, 9); }
        public override bool Inside(Vector2 p) { var (x, y) = Axes(p); return Math.Abs(x) < R * .95f && Math.Abs(y) < R * .82f; }
        public override void Lay()
        {
            Zone?[,] map = { { null, Zone.Works, Zone.Works, Zone.Low, Zone.Low, null }, { Zone.Works, Zone.Works, Zone.Market, Zone.Plaza, Zone.Low, Zone.Barracks }, { Zone.Works, Zone.Mine, Zone.Works, Zone.Low, Zone.Palace, Zone.Low }, { Zone.Works, Zone.Works, Zone.Works, Zone.Port, Zone.Works, Zone.Works }, { null, Zone.Works, Zone.Works, Zone.Works, Zone.Works, null } };
            const float w = 262, d = 262; for (int j = 0; j < 5; j++) for (int i = 0; i < 6; i++) if (map[j, i] is { } z) P.Plot(z, P.Local((i - 2.5f) * w, (j - 2) * d), z is Zone.Works ? 236 : 176, z is Zone.Works ? 236 : 176, -P.Ahead); for (int i = -3; i <= 3; i++) P.Streets.Add(new([.. Enumerable.Range(0, 9).Select(k => P.Local(i * w, (k / 4f - 1) * d * 2.5f))], i == 0 ? 24 : 20)); for (int j = -2; j <= 3; j++) P.Streets.Add(new([.. Enumerable.Range(0, 9).Select(k => P.Local((k / 4f - 1) * w * 3, (j - .5f) * d))], 20));
        }
        public override bool Fill(Block b)
        {
            if (b.Zone is Zone.Low) { b.Paved = .4f; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) if ((i + j) % 4 != 3) P.Solid("tenement_c", b.At((i + .5f) / 4, (j + .5f) / 4), -P.Ahead, new Vector3(.9f, 1.1f, 1.1f), P.Pick(Look.LowWalls)); return true; }
            if (b.Zone == Zone.Palace) { b.Green = 0; b.Paved = .7f; P.Solid("needle_guard", b.Mid, -P.Ahead, .55f, Look.MiddleWalls[2]); P.Solid("shield_generator", b.Mid - P.Right * 62, -P.Ahead, 1.3f, Look.MiddleWalls[0]); Say(Zone.Palace, b.Mid, 70, 150, "Control", "It knows how much gas goes through every pipe. About the ships behind the ridge it has no information."); return true; }
            if (b.Zone != Zone.Works) return false; b.Paved = .2f; var s = P.Right; var f = -P.Ahead; int kind = (int)(b.Seed * 3); if (b.Mid.Dot(P.Ahead) < -R * .2f && kind == 1) kind = 0;
            if (kind == 0) { for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) P.Solid("sphere_tank", b.Mid + s * (i - 1.5f) * 56 + f * (j - 1.5f) * 56, f, 1.25f, Colors.White); }
            else if (kind == 1) { for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) P.Solid((i + j) % 2 == 0 ? "refinery" : "helium_tank", b.Mid + s * (i - 1) * 74 + f * (j - 1) * 72, (i + j) % 4 == 0 ? f : s, (i + j) % 2 == 0 ? 1.35f : 2.1f, P.Pick(Look.MiddleWalls)); }
            else { for (int i = 0; i < 3; i++) { P.Solid("stacks", b.Mid + s * (i - 1) * 72 + P.Ahead * 60, f, new Vector3(1.6f, 2.5f, 1.6f), Look.LowWalls[i]); P.Solid("refinery", b.Mid + s * (i - 1) * 74 - P.Ahead * 34, f, 1.4f, Look.MiddleWalls[i]); torches.Add(P.At(b.Mid + s * (i - 1) * 72 + P.Ahead * 60) + new Vector3(0, 154, 0)); } } return true;
        }
        readonly List<Vector3> torches = [];
        public override void Build()
        {
            P.Build(); // The fleet that is not there.
            for (int i = 0; i < 8; i++) { var kind = i == 3 ? ShipKind.Dreadnought : i % 3 == 0 ? ShipKind.Torchship : ShipKind.Destroyer; P.Moored.Add((kind, L(-1.5f + i * .52f, 250 + i % 3 * 60, 2.35f + i % 2 * .35f), Face(P.Right) + .12f * (i % 3 - 1), i == 3 ? 760 : 330)); } P.Spots.Add(new(Zone.Port, L(.06f, 330, 2.4f), 420, 90, "Ships without lights", "A whole fleet could hide behind Luna. The people who work here have learned not to count."));
        }
        public override void Shape(CityMesh m, bool low)
        {
            // Pipes as wide as houses run beside every road and out over the plain.
            m.Mark = new(.95f, .5f, 0, 0); void Pipe(Vector2 a, Vector2 b, float up, float wide) { int n = Math.Max(1, (int)(a.DistanceTo(b) / 66)); for (int i = 0; i < n; i++) { var p = a.Lerp(b, i / (float)n); var q = a.Lerp(b, (i + 1f) / n); float y = P.Bare(p) + up, z = P.Bare(q) + up; m.Bar(new(p.X, y, p.Y), new(q.X, z, q.Y), wide, wide, "steel"); m.Bar(new(p.X, P.Bare(p) - 1, p.Y), new(p.X, y, p.Y), 1.6f, 1.6f, "rust"); } }
            for (int i = -3; i <= 3; i++) foreach (int e in new[] { -1, 1 }) Pipe(P.Local(i * 262 + e * 15, -640), P.Local(i * 262 + e * 15, i % 2 == 0 ? 1500 : 650), 9 + e, 3.4f); for (int j = -2; j <= 3; j++) Pipe(P.Local(-(j % 2 == 0 ? 2600 : 800), (j - .5f) * 262 + 15), P.Local(800, (j - .5f) * 262 + 15), 14, 4.4f);
        }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); foreach (var t in torches) { life.Smoke(t, 6, 26, 1.8f, new(1, .5f, .16f, .95f), 9, 1, .5f); life.Shine(t + new Vector3(0, 10, 0), 58, new(1, .46f, .14f, .5f)); } }
        public override void Spread() { for (int i = 0; i < 260; i++) { var p = Vector2.FromAngle(P.Rand(0, 6.28f)) * R * (1.1f + 2.6f * MathF.Pow(P.Rand(), 1.4f)); float s = P.Rand(.5f, 2.2f); if (!Inside(p)) P.Put(CityParts.Any("boulder", P.rng), p, P.Rand(0, 6), new Vector3(s, s * .8f, s), Look.Rock, P.Bare(p) - .4f); } }
        public override IReadOnlyList<Stop> Stops() => [View(0, .02f, -14, 11, 980) with { Lift = 40 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "sphere_tank" => ("Gas tank", "Every one of them is half full. That is the rule, and nobody remembers the reason."), "stacks" => ("Torch", "What cannot be sold is burned. From orbit this is the only light on this side."), "refinery" => ("Refinery", "Helium-3 comes in from the mines of Luna, and air for its cities goes out."), _ => base.Tell(model) };
    }
}
