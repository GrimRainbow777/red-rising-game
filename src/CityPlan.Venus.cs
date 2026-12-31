using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Venus: a hill of white palaces in cool air, a ring of white sand around a warm lagoon, and reefs with shafts that go down below the sea.</summary>
public sealed partial class CityPlan
{
    /// <summary>A town on rings, each higher or lower than the one before, with a wall of stone between them.</summary>
    abstract class Stepped(CityPlan plan) : Inner(plan)
    {
        /// <summary>A wall that follows a circle, seen from outside or from inside, with a walk on top of it.</summary>
        protected void Ringwall(CityMesh m, Vector2 mid, float radius, float low, float high, float from, float to, string surface, bool inward, float walk = 9, int parts = 64)
        {
            Vector3 At(int i, float off, float y) { var p = Turned(mid, Mathf.Lerp(from, to, i / (float)parts), radius + off); return new(p.X, y, p.Y); } int s = inward ? 1 : -1; for (int i = 0; i < parts; i++)
            {
                var (a, b) = inward ? (i, i + 1) : (i + 1, i); m.Mark = new(1, .3f, 0, 0); m.Quad(At(b, 0, low), At(a, 0, low), At(a, 0, high), At(b, 0, high), surface, null, .7f); m.Quad(At(b, 0, high), At(a, 0, high), At(a, s * walk, high), At(b, s * walk, high), "paving");
                m.Quad(At(b, -s * .3f, high - .4f), At(a, -s * .3f, high - .4f), At(a, -s * .3f, high + 1.1f), At(b, -s * .3f, high + 1.1f), "marble"); m.Quad(At(a, s * .3f, high), At(b, s * .3f, high), At(b, s * .3f, high + 1.1f), At(a, s * .3f, high + 1.1f), "marble"); m.Quad(At(b, -s * .3f, high + 1.1f), At(a, -s * .3f, high + 1.1f), At(a, s * .3f, high + 1.1f), At(b, s * .3f, high + 1.1f), "marble");
                m.Mark = new(1, 0, .7f, 0); m.Quad(At(b, -s * .34f, high - 1.4f), At(a, -s * .34f, high - 1.4f), At(a, -s * .34f, high - 1.1f), At(b, -s * .34f, high - 1.1f), "lamp");
            }
        }
        /// <summary>A flat piece of water along a circle.</summary>
        protected ArrayMesh Basin(IReadOnlyList<(Vector2 Mid, float Inner, float Outer, float From, float To, float Y)> all)
        {
            const int n = 24; var v = new List<Vector3>(); var ix = new List<int>(); foreach (var b in all) for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(b.From, b.To, i / (float)n); var p = Turned(b.Mid, a, b.Inner); var q = Turned(b.Mid, a, b.Outer); if (i > 0) { int k = v.Count; ix.AddRange([k - 2, k - 1, k, k, k - 1, k + 1]); } v.Add(new(p.X, b.Y, p.Y)); v.Add(new(q.X, b.Y, q.Y)); } return CityScene.Mesh([.. v], [.. v.Select(_ => Vector3.Up)], [.. ix]);
        }
        /// <summary>Water of its own color far from the sea.</summary>
        protected static void Clear(ShaderMaterial m, Color c) { m.SetShaderParameter("water", c); m.SetShaderParameter("span", 1f); m.SetShaderParameter("storm", .05f); m.SetShaderParameter("hot", 0f); m.SetShaderParameter("ice", 0f); m.SetShaderParameter("swell", 0f); }
    }

    /// <summary>Ishtar: one hill cut into seven terraces, a palace or a garden on every one, and water that comes down the middle from pool to pool.</summary>
    sealed class Ishtar(CityPlan plan) : Stepped(plan)
    {
        const int Steps = 7; const float Rise = 27, Deep = 80, Crown = 122; Vector2 Top => L(0, .52f); static float Rim(int k) => Crown + (Steps - k) * Deep; static float Level(int k) => 6 + k * Rise;
        public override (float Cell, float Core, float Reach) Grid => (8, R * 1.02f, 15000);
        public override void Form() { P.Water = -330; P.Centre = Vector2.Zero; }
        public override float Land(Vector2 p)
        {
            var (x, y) = Axes(p); float d = p.DistanceTo(Top), h = 6; for (int k = 1; k <= Steps; k++) h += Rise * Smooth(Rim(k) - 1, Rim(k) - 9, d);
            // The terraces lean on a mountain with snow on it. On the other sides the land breaks off to the warm sea.
            float back = y - Top.Dot(P.Ahead) - 30 + Math.Abs(x) * .10f, up = Smooth(60, 420, back); h = Mathf.Lerp(h, Math.Max(h, 180 + 1700 * Smooth(200, 3400, back) * (.45f + .55f * Ridges(p, 1300)) + 130 * Smooth(150, 500, back) * Ridges(p, 330)), up); float edge = Math.Max(Smooth(R * 1.0f, R * 2.4f, Math.Abs(x) - Math.Max(0, back) * 1.1f), Smooth(-.86f * R, -2.2f * R, y)); return h - 700 * edge + 60 * (Ridges(p, 400) - .4f) * Smooth(0, .3f, edge) + 1500 * Smooth(R * 6, R * 11, Math.Abs(x)) * Ridges(p, 2600) * Smooth(-R * 2, R * 3, y);
        }
        public override void Lay()
        {
            P.Plot(Zone.Palace, Top - P.Ahead * 8, 190, 130, -P.Ahead); P.Plot(Zone.Plaza, L(0, -.38f), 116, 104, -P.Ahead);
            // Blocks look down the hill. The middle is left to the water, and a road follows the wall of every terrace.
            for (int k = 0; k < Steps; k++)
            {
                float r = Rim(k) - 45; if (k == 0) r = Rim(1) + 62; int n = Math.Max(2, (int)(r * 2.0f / 132)); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < n; i++)
                {
                    float gap = 46 / r * 57.3f, a = e * (gap + (i + .5f) * (112 - gap) / n); var at = Turned(Top, 180 - a, r); if (!Dry(at, 40, 30, 4)) continue; var zone = (k, e, i) switch { (0, -1, 0) => Zone.Market, (0, 1, 1) => Zone.Barracks, (0, -1, 2) => Zone.Port, (0, 1, 3) => Zone.Mine, _ when k == 0 => i % 2 == 0 ? Zone.Middle : Zone.Low, _ when (i + k) % 3 == 2 => Zone.Park, _ => Zone.High }; float w = Math.Min(118, r * 2 * (112 - gap) / n / 57.3f * .5f - 16);
                    P.Plot(zone, zone is Zone.Barracks or Zone.Port or Zone.Mine ? at + (at - Top).Normalized() * 30 : at, zone is Zone.Barracks or Zone.Port or Zone.Mine ? 140 : w, k == 0 ? zone is Zone.Barracks or Zone.Port or Zone.Mine ? 104 : 62 : 46, at - Top);
                }
                if (k > 0) Arc(Top, Rim(k) - 13, 66, 294, 9);
            }
            Arc(Top, Rim(0) + 48, 74, 286, 20); Road(22, (0, -1.3f), (0, -.62f), (0, -.44f)); foreach (int e in new[] { -1, 1 }) Road(20, (e * .07f, -.36f), (e * .10f, -.26f), (e * .13f, -.18f));
        }
        public override bool Fill(Block b)
        {
            var f = (b.Mid - Top).Normalized(); if (b.Zone == Zone.Palace) { b.Paved = 1; P.Solid("terrace_palace", Top - P.Ahead * 4, -P.Ahead, 1.5f, Look.HighWalls[2]); foreach (int e in new[] { -1, 1 }) P.Solid("belvedere", Top + P.Right * e * 104 - P.Ahead * 30, -P.Ahead, 1.1f, Look.HighWalls[2]); P.Spots.Add(new(Zone.Palace, P.At(Top), 100, 70)); return true; }
            if (b.Zone == Zone.Park) { b.Green = 1; b.Paved = .5f; P.Solid("belvedere", b.Mid, f, .8f, Look.HighWalls[2]); var s = Side(f); for (int i = 0; i < 12; i++) P.Tree(b.Mid + s * ((i % 6 - 2.5f) * b.Wide / 6.4f) + f * (i / 6 * 30 - 15), P.Rand(.9f, 1.3f), true); return true; }
            if (b.Zone == Zone.High) { b.Green = .7f; b.Paved = .8f; float k = Math.Min(1.05f, b.Wide / 100); if (b.Seed < .55f) P.Solid("terrace_palace", b.Mid - f * 1, f, new Vector3(k * .92f, .66f, .74f), P.Pick(Look.HighWalls)); else { P.Solid("villa_c", b.Mid - f * 2, f, 1.02f, P.Pick(Look.HighWalls)); var s = Side(f); foreach (int e in new[] { -1, 1 }) if (b.Wide > 90) P.Solid("colonnade", b.Mid + s * e * 37, f, 1, Look.HighWalls[0]); } for (int i = 0; i < 6; i++) P.Tree(b.At((i + .5f) / 6, f.Dot(P.Ahead) < 9 ? .97f : .5f), 1, true); return true; } return false;
        }
        public override string? Role(Zone z, float edge) => z == Zone.Low ? P.Pick(new[] { "villa_b", "hill_a", "hill_c" }) : z == Zone.Middle ? "villa_a" : null;
        public override void Build() { P.Build(); P.Rampart.Clear(); Line([.. Enumerable.Range(0, 60).Select(i => Turned(Top, 104 + i * 152f / 59, Rim(0) + 178))], 50); Say(Zone.Park, Turned(Top, 180, Rim(4)), 60, 40, "The water stairs", "It begins as snow, and it passes seven gardens before anybody drinks it."); }
        public override void Shape(CityMesh m, bool low)
        {
            for (int k = 1; k <= Steps; k++) Ringwall(m, Top, Rim(k), Level(k - 1) - 1, Level(k) + .3f, 62, 298, k % 2 == 0 ? "ashlar" : "palace", false, 10, low ? 40 : 84);
            // Water falls over each wall into a pool. Steps climb on both sides of it.
            for (int k = 1; k <= Steps; k++)
            {
                float y = Level(k - 1), z = Axes(Top).Up - Rim(k); Vector3 W(float x, float up, float on) { var p = P.Local(x, z + on); return new(p.X, y + up, p.Y); } m.Mark = new(1, 0, .10f, 0); m.Quad(W(11, 0, -3.4f), W(-11, 0, -3.4f), W(-9, Rise + .9f, -.6f), W(9, Rise + .9f, -.6f), "marble"); m.Mark = new(1, .2f, 0, 0); foreach (int e in new[] { -1, 1 }) { m.Box(W(e * 13, Rise / 2 + 1, 0), new(3, Rise + 5, 5), -P.Ahead, "marble", "gold"); for (int i = 0; i < 9; i++) m.Box(W(e * 21, Rise * (i + .5f) / 9 - Rise / 18, -13.5f + i * 1.7f), new(12, Rise * (i + 1) / 9, 1.8f), -P.Ahead, "marble", "paving"); }
            }
        }
        public override IEnumerable<Sheet> Sheets(bool low)
        {
            var all = new List<(Vector2, float, float, float, float, float)>(); for (int k = 0; k < Steps; k++) { float r = Rim(k + 1); all.Add((Top, r + 4, r + 34, 180 - 11 / r * 57.3f * 1.6f, 180 + 11 / r * 57.3f * 1.6f, Level(k) + .5f)); } for (int k = 1; k < Steps; k++) foreach (int e in new[] { -1, 1 }) all.Add((Top, Rim(k + 1) + 3, Rim(k + 1) + 9, 180 + e * 30, 180 + e * 74, Level(k) + .4f)); yield return new(Basin([.. all]), "water", m => Clear(m, new("2aa0b4")));
        }
        public override void Spread() { P.Spread(); for (int i = 0; i < 2600; i++) { var p = L(P.Rand(-2.2f, 2.2f), P.Rand(-.8f, 2.2f)); if (P.Bare(p) is < 0 or > 620 || P.Slope(p) > .8f || p.DistanceTo(Top) < Rim(0) + 30 && Axes(p).Up < Axes(Top).Up + 60 || Hills(p, 240) < .47f || !Free(p, 6)) continue; P.Tree(p, P.Rand(1, 2), P.Chance(.5f)); } }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); for (int k = 1; k <= Steps; k++) { var q = P.Local(0, Axes(Top).Up - Rim(k) - 5); life.Smoke(new(q.X, Level(k - 1) + 1, q.Y), 7, 9, 4, new(.95f, .98f, 1, .5f), 6, 0, 1.2f); if (k < 7) c.Walkway([.. Enumerable.Range(0, 24).Select(i => { var w = Turned(Top, 104 + i * 6.6f, Rim(k) - 5); return new Vector3(w.X, Level(k) + .35f, w.Y); })], Zone.High, 7, 2.4f); } }
        public override bool Trams => false; public override IReadOnlyList<Stop> Stops() => [View(.05f, .08f, 17, 9, 800) with { Lift = 74, Widest = 2200 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "terrace_palace" => ("Winter palace", "Closed in good years. Now every window is lit, and nobody inside will say why they came."), "belvedere" => ("Belvedere", "Built for one view. The sea lies so far down that you cannot hear it."), "villa_c" or "villa_a" => ("House in the cool air", "The rent is paid in advance, for as long as the war lasts."), _ => base.Tell(model) };
    }

    /// <summary>Aphrodite: a ring of white sand and palms around a warm lagoon, houses on stilts over the water, and in the middle a hall like a white flower.</summary>
    sealed class Atoll(CityPlan plan) : Stepped(plan)
    {
        Vector2 Eye => L(0, .24f); const float Ring = 640, Wide = 74, Bridge = 150, Other = 30; Vector2 Heart => Eye - P.Ahead * 40; static readonly (float A, float Half)[] passes = [(62, 7), (236, 9), (312, 6)];
        static readonly (float X, float Y, float S)[] isles = [(-.30f, .46f, 78), (.33f, .50f, 96), (1.9f, .6f, 260), (-2.0f, 1.3f, 340), (.6f, 2.4f, 420), (-1.9f, -.35f, 180), (3.2f, 2.6f, 520), (-3.6f, 2.9f, 460)];
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; } public override (float Cell, float Core, float Reach) Grid => (9, R * 1.12f, R * 7);
        public override float Land(Vector2 p)
        {
            var o = p - Eye; float d = o.Length(), a = MathF.Atan2(o.Dot(P.Right), o.Dot(P.Ahead)), g = a * 57.29578f, mid = Ring + 34 * MathF.Sin(a * 3 + 1) + 20 * MathF.Sin(a * 7), wide = Wide + 22 * MathF.Sin(a * 2 + 2) + 12 * (Hills(p, 120, 3) - .5f), e = Math.Abs(d - mid) / wide, h = 5.6f * Smooth(1.06f, .62f, e) - 3 * Smooth(.9f, 1.25f, e); foreach (var (at, half) in passes) { float t = Math.Abs(Mathf.PosMod(g - at + 180, 360) - 180); h -= 9 * Smooth(half, half * .55f, t) * Smooth(1.6f, 1, e); }
            // Inside the ring the water is warm and shallow, outside the reef falls away.
            h += d < mid ? -.8f - 1.6f * Hills(p, 170, 3) : -34 * Smooth(mid + wide * 1.7f, mid + wide * 3.4f, d) - 1.2f * Hills(p, 90, 3); void Isle(Vector2 at, float s, float high) { float k = p.DistanceTo(at) / s * (1 + .2f * (Hills(p, 90, 3) - .5f)); h = Math.Max(h, high * Smooth(1.05f, .8f, k) - 2.6f * Smooth(1, 1.4f, k) - 30 * Smooth(1.5f, 2.4f, k) * Smooth(Ring, Ring * 1.4f, d)); }
            Isle(Heart, 104, 5); foreach (var (x, y, s) in isles) Isle(L(x, y), s, s > 150 ? 7 + s * .16f * Ridges(p, 300) : 5); return h;
        }
        public override void Lay()
        {
            P.Plot(Zone.Plaza, Heart - P.Ahead * 72, 52, 34, -P.Ahead); P.Plot(Zone.Palace, L(.33f, .50f), 118, 82, -P.Ahead);
            float Mid(float g) { float a = MapGeo.Rad(g); return Ring + 34 * MathF.Sin(a * 3 + 1) + 20 * MathF.Sin(a * 7); } bool Open(float g, float room = 12) => passes.All(q => Math.Abs(Mathf.PosMod(g - q.A + 180, 360) - 180) > q.Half + room);
            foreach (var (g, z, w, d) in new[] { (90f, Zone.Barracks, 150f, 96f), (276f, Zone.Port, 150f, 100f), (34f, Zone.Mine, 136f, 96f), (150f, Zone.Market, 100f, 58f) }) { var at = Turned(Eye, g, Mid(g)); P.Plot(z, at, w, d, Eye - at); }
            for (float g = 0; g < 360; g += 9.6f) { var at = Turned(Eye, g, Mid(g) + 12); if (Open(g, 5) && Free(at, 34) && Dry(at, 40, 40)) P.Plot(g is > 160 and < 200 ? Zone.Middle : P.Chance(.7f) ? Zone.High : Zone.Middle, at, 74, 44, at - Eye); }
            for (int i = 0; i < 3; i++) { var (a, b) = i switch { 0 => (74f, 224f), 1 => (250f, 304f), _ => (322f, 410f) }; P.Streets.Add(new([.. Enumerable.Range(0, 40).Select(k => { float g = Mathf.Lerp(a, b, k / 39f); return Turned(Eye, g, Mid(g) - 26); })], 9)); }
        }
        public override string? Role(Zone z, float edge) => z == Zone.High ? P.Pick(new[] { "villa_a", "villa_b", "garden_terrace" }) : z == Zone.Middle ? P.Pick(new[] { "villa_b", "hill_b" }) : null;
        public override bool Fill(Block b) { b.Paved = .35f; if (b.Zone == Zone.Palace) { b.Paved = .9f; P.Solid("terrace_palace", b.Mid, -P.Ahead, new Vector3(1.05f, 1, 1), Look.HighWalls[2]); P.Spots.Add(new(Zone.Palace, P.At(b.Mid), 60, 44)); return true; } b.Green = b.Zone is Zone.High or Zone.Middle ? .55f : 0; return false; }
        /// <summary>Walks of wood over the lagoon, with a house on stilts at every few steps.</summary>
        IEnumerable<(Vector2[] Line, int Houses)> Walks() { foreach (var (from, to, r, n) in new[] { (120f, 158f, 455f, 9), (196f, 226f, 470f, 8), (256f, 300f, 440f, 9), (330f, 392f, 460f, 12) }) yield return ([.. Enumerable.Range(0, 25).Select(i => Turned(Eye, Mathf.Lerp(from, to, i / 24f), r + 24 * MathF.Sin(i * .5f)))], n); }
        public override void Build()
        {
            P.Build(); P.Stand("shell_hall", Heart, -P.Ahead, Vector3.One * 1.35f, new Color("fffdf8"), 96, 96); Say(Zone.Plaza, Heart, 84, 80, "The white flower", "It opens at sunset. The guests never learn who closes it in the morning, or who sweeps.");
            foreach (var (line, n) in Walks()) { for (int i = 0; i < n; i++) { var (p, d) = Along(line, (i + .5f) / n * Total(line)); int e = i % 2 * 2 - 1; var at = p + Side(d) * e * 25; if (P.Bare(at) < 0) P.Put("stilt_villa", at, Face(-Side(d) * e), Vector3.One * 1.25f, P.Pick(Look.HighWalls), 0); P.Roofs.Add((at, d, 28, 28, 20)); } }
            foreach (var (x, y, t) in new[] { (-.16f, -.04f, 1.1f), (.19f, .09f, -.5f), (-.36f, .22f, 2.2f), (.44f, .20f, .7f), (.08f, .62f, -1.2f), (-.12f, .66f, 1.9f), (-.95f, -.42f, .6f) }) { var at = L(x, y); P.Put("pleasure_barge", at, t, Vector3.One * 1.1f, Look.HighWalls[2], 0); P.Roofs.Add((at, Vector2.FromAngle(t), 60, 60, 24)); }
            for (float g = 0; g < 360; g += 6.4f) foreach (int e in new[] { -1, 1 }) { float r = Ring + 34 * MathF.Sin(MapGeo.Rad(g) * 3 + 1) + 20 * MathF.Sin(MapGeo.Rad(g) * 7) + e * 58; var at = Turned(Eye, g, r); if (P.Bare(at) is > 1.1f and < 5 && P.Slope(at) < .3f && Free(at, 14)) P.Put("parasols", at, Face((at - Eye) * e), 1); } for (int i = 0; i < 8; i++) { var at = Turned(Heart, i * 45 + 20, 92); if (P.Bare(at) > 1) P.Put("parasols", at, Face(at - Heart), .8f); }
            for (int i = 0; i < 26; i++) { var at = Turned(Eye, P.Rand(0, 360), P.Chance(.5f) ? P.Rand(140, 400) : P.Rand(840, 1700)); if (P.Bare(at) >= -1.4f) continue; float yaw = P.Rand(0, 6); if (!Strait(at)) P.Put("sail_barge", at, yaw, Vector3.One * 1.1f, Colors.White, 0); }
        }
        /// <summary>The narrow water behind the flower, where every barge has to pass. Nobody drops an anchor there.</summary>
        bool Strait(Vector2 p) => p.DistanceTo(Eye) is > 150 and < 290 && MathF.Atan2((p - Eye).Dot(P.Right), (p - Eye).Dot(P.Ahead)) * 57.29578f is > Bridge or < -132;
        static float Total(Vector2[] l) { float s = 0; for (int i = 0; i + 1 < l.Length; i++) s += l[i].DistanceTo(l[i + 1]); return s; }
        public override void Shape(CityMesh m, bool low)
        {
            m.Mark = new(1, .3f, 0, 0); void Planks(Vector2 a, Vector2 b) => m.Bar(new(a.X, 4, a.Y), new(b.X, 4, b.Y), 5, .6f, "paving"); foreach (var (line, _) in Walks()) { for (int i = 0; i + 1 < line.Length; i++) { Planks(line[i], line[i + 1]); m.Bar(new(line[i].X, -4, line[i].Y), new(line[i].X, 4, line[i].Y), .5f, .5f, "rust"); } foreach (var end in new[] { line[0] }) { var o = (end - Eye).Normalized(); Planks(end, end + o * 120); } }
            foreach (float g in new[] { Bridge, Other }) { var o = Turned(Vector2.Zero, g, 1); Planks(Heart + o * 84, Eye + o * (Ring - 40)); }
        }
        public override void Spread() { for (int i = 0; i < 5200; i++) { var p = i < 3000 ? Turned(Eye, P.Rand(0, 360), Ring + P.Rand(-90, 90)) : i < 3300 ? Turned(Heart, P.Rand(0, 360), P.Rand(82, 104)) : L(isles[i % 8].X, isles[i % 8].Y) + Vector2.FromAngle(P.Rand(0, 6.28f)) * isles[i % 8].S * P.Rand(0, 1); if (P.Bare(p) < 3.2f || !Free(p, -8) && P.Chance(.75f) || !Clear(p, 3) || P.Blocked(p)) continue; P.Tree(p, P.Rand(.9f, 1.6f)); } for (int i = 0; i < 160; i++) { var p = Turned(Eye, P.Rand(0, 360), Ring + (P.Chance(.4f) ? -1 : 1) * P.Rand(110, 210)); if (P.Bare(p) is < -.8f and > -7) P.Put("rock_b", p, P.Rand(0, 6), new Vector3(P.Rand(1, 2.6f), .3f, P.Rand(1, 2.6f)), new Color("b07a78").Lerp(new("5a7a78"), P.Rand()), -2.6f); } }
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) c.Around(b); c.Fires(); c.Lamps(); foreach (var (line, _) in Walks()) c.Walkway([.. line.Select(p => new Vector3(p.X, 4.35f, p.Y))], Zone.High, 7, 1.6f); c.Gathering(On(Heart - P.Ahead * 74), Zone.High, 80, 2, 24); for (float g = 4; g < 360; g += 22) { var at = Turned(Eye, g, Ring - 52); if (P.Bare(at) > 1) c.Gathering(P.At(at), Zone.High, 12, 2, 22); }
            // Two footbridges lead from the flower to the shore, too low for a mast. So the barges sail on the larger part of the lagoon between them: one way out along the houses, and nearer to the flower back.
            // Where an island, a house or a ship lies in their way they go around it on the side of the open water, and they begin to turn long before it.
            const int Marks = CityLife.Points / 2; const float Aside = 6, First = Bridge + 11, Last = 360 + Other - 11; float G(int i) => Mathf.Lerp(First, Last, i / (Marks - 1f)); var moored = P.Things.GetValueOrDefault("sail_barge") ?? [];
            bool Open(int i, float d) => new[] { -Aside, 0, Aside }.All(e => Turned(Eye, G(i), d + e) is var p && P.Bare(p) < -.9f && Clear(p, 20) && moored.All(t => p.DistanceTo(new(t.At.X, t.At.Z)) > 24));
            float[] Course(Func<int, float> start) { var far = Enumerable.Range(0, Marks).Select(start).ToArray(); for (int k = 0; k < 40; k++) for (int i = 0; i < Marks; i++) { far[i] = Math.Min(far[i], Math.Min(far[Math.Min(i + 1, Marks - 1)], far[Math.Max(i - 1, 0)]) + 12); while (far[i] > 120 && !Open(i, far[i])) far[i] -= 4; } return far; }
            var outer = Course(_ => R * .42f); var inner = Course(i => outer[i] - 60);
            c.Lane("sail_barge", [.. Enumerable.Range(0, 2 * Marks).Select(i => i < Marks ? Turned(Eye, G(i), outer[i]) : Turned(Eye, G(2 * Marks - 1 - i), inner[2 * Marks - 1 - i])).Select(p => new Vector3(p.X, 0, p.Y))], 210, 2.2f, 3000, 1, Aside); c.Lane("sail_barge", Round(1.05f, .98f, 0, .24f), 520, 3, 4000, 1.2f, 40); c.Lane("yacht", Round(.8f, .7f, 170, .3f), 1300, 30, 5000, .8f); c.Flyers(Heart, 130, 9); c.Lane("shuttle", Round(.6f, .5f, 120, .3f), 900, 30, 4000, 1);
        }
        public override bool Cars => false; public override bool Trams => false; public override IReadOnlyList<Stop> Stops() => [View(.0f, .08f, -10, 15, 860) with { Widest = 2600, Floor = p => Math.Max(P.Y(p), 0) }];
        public override (string Name, string Text)? Tell(string model) => model switch { "stilt_villa" => ("House over the lagoon", "Two weeks here cost what a Brown earns in a life. The Brown is included."), "pleasure_barge" => ("Pleasure barge", "Three decks, two pools, and an orchestra that is not allowed to sit."), "parasols" => ("Beach", "The sand is combed before dawn, so that the first guest is always the first."), "sail_barge" => ("Sailing boat", "For people who are never in a hurry."), "shell_hall" => ("The white flower", "It opens at sunset."), _ => base.Tell(model) };
    }

    /// <summary>Lada: low reefs under a heavy sky, and in the middle of one a hole in the sea, two hundred meters deep, with galleries around it and pumps that never rest.</summary>
    sealed class Reef(CityPlan plan) : Stepped(plan)
    {
        const float Pit = 150, Deep = 205; Vector2 Hole => L(-.02f, .06f); static readonly (float X, float Y, float R, float D)[] small = [(.92f, .74f, 62, 130), (-1.02f, .84f, 54, 120)];
        static readonly (float X, float Y, float W, float D, float T)[] reefs = [(-.10f, .80f, 420, 150, -.10f), (-.78f, .10f, 150, 210, .2f), (.76f, .02f, 170, 150, 0), (.92f, .74f, 170, 160, 0), (-1.02f, .84f, 150, 160, 0), (.1f, 1.9f, 520, 170, .1f), (-1.9f, .4f, 260, 160, .5f), (2.0f, .3f, 300, 150, -.4f), (1.6f, 1.8f, 300, 190, .2f)];
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; } public override (float Cell, float Core, float Reach) Grid => (8, R * 1.12f, R * 7);
        public override float Land(Vector2 p)
        {
            float h = -26, r = p.DistanceTo(Hole), rough = .28f * (Hills(p, 130, 3) - .5f); foreach (var (a, b, w, d, t) in reefs) { var o = p - L(a, b); var (s, c) = MathF.SinCos(t); float u = o.Dot(P.Right), v = o.Dot(P.Ahead), e = MathF.Sqrt(MathF.Pow((u * c + v * s) / w, 2) + MathF.Pow((v * c - u * s) / d, 2)) * (1 + rough); h = Math.Max(h, 6.2f * Smooth(1.04f, .88f, e) - 2.6f * Smooth(.95f, 1.1f, e) - 22 * Smooth(1.25f, 1.9f, e)); }
            { float e = r / 268 * (1 + rough * .5f); h = Math.Max(h, 8.6f * Smooth(1.03f, .92f, e) - 2.6f * Smooth(.97f, 1.1f, e) - 22 * Smooth(1.3f, 2.1f, e)); } h = Mathf.Lerp(-Deep, h, Smooth(Pit + 2, Pit + 15, r)); foreach (var (x, y, s, d) in small) h = Mathf.Lerp(-d, h, Smooth(s + 2, s + 14, p.DistanceTo(L(x, y)))); return h;
        }
        /// <summary>The sea, without the parts where the reef keeps it out.</summary>
        public override ArrayMesh Sea(bool low)
        {
            const int n = 121; var holes = small.Select(s => (At: L(s.X, s.Y), s.R)).Append((At: Hole, R: Pit)).ToArray(); float At(int i) { float t = i * 2f / (n - 1) - 1; return MathF.Sign(t) * (Math.Abs(t) * 1500 + 28500 * MathF.Pow(Math.Abs(t), 9)); } var v = new Vector3[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) v[j * n + i] = new(At(i), 0, At(j)); bool In(int k) => holes.Any(h => h.At.DistanceTo(new(v[k].X, v[k].Z)) < h.R + 44);
            var ix = new List<int>(); for (int j = 0; j < n - 1; j++) for (int i = 0; i < n - 1; i++) { int a = j * n + i; if (In(a) && In(a + 1) && In(a + n) && In(a + n + 1)) continue; ix.AddRange([a, a + 1, a + n, a + 1, a + n + 1, a + n]); } return CityScene.Mesh(v, [.. v.Select(_ => Vector3.Up)], [.. ix]);
        }
        public override bool Drained(Vector2 p) => p.DistanceTo(Hole) < Pit + 2 || small.Any(s => p.DistanceTo(L(s.X, s.Y)) < s.R + 2);
        public override void Lay()
        {
            Arc(Hole, Pit + 32, -180, 180, 19); Zone?[] first = [null, Zone.Works, Zone.Plaza, Zone.Market, null, Zone.Low, Zone.Works, null, Zone.Works, Zone.Low, Zone.Low, Zone.Middle]; Belt(Hole, Pit + 72, 0, 360, 12, 84, 46, i => first[i]);
            P.Plot(Zone.Port, L(.76f, .02f), 160, 110, -P.Right); P.Plot(Zone.Mine, L(-.80f, .10f), 150, 116, P.Right); P.Plot(Zone.Barracks, L(.12f, .80f), 150, 100, -P.Ahead); P.Plot(Zone.Palace, L(-.13f, .80f), 96, 84, -P.Ahead); for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) { var at = L(-.30f - i * .10f, .74f + j * .115f); if (Dry(at, 66, 50)) P.Plot(Zone.Low, at, 68, 72, -P.Ahead); at = L(.30f + i * .10f, .74f + j * .115f); if (Dry(at, 66, 50)) P.Plot(Zone.Low, at, 68, 72, -P.Ahead); }
            Road(9, (-.56f, .80f), (-.13f, .69f), (.12f, .70f), (.40f, .80f)); Road(20, (-.13f, .69f), (-.02f, .68f), (.12f, .69f)); void Over(Vector2 u, Vector2 v, float wide) { var d = (v - u).Normalized(); float s = 0, t = u.DistanceTo(v); while (s < t && P.Bare(u + d * (s + 4)) > 3) s += 4; while (t > s && P.Bare(u + d * (t - 4)) > 3) t -= 4; P.Bridges.Add((u + d * s, u + d * t, wide, P.Bare(u + d * s), P.Bare(u + d * t))); P.Streets.Add(new([u, u + d * s], wide + 1)); P.Streets.Add(new([v, u + d * t], wide + 1)); }
            Over(Turned(Hole, 0, Pit + 36), L(-.02f, .72f), 15); Over(Turned(Hole, 90, Pit + 36), L(.68f, .02f), 12); Over(Turned(Hole, 270, Pit + 36), L(-.70f, .10f), 12); Over(L(.40f, .80f), L(.80f, .74f), 9); Over(L(-.50f, .80f), L(-.92f, .84f), 9);
        }
        public override string? Role(Zone z, float edge) => z == Zone.Low ? P.Pick(new[] { "tenement_c", "tenement_d", "workshop_a" }) : z == Zone.Middle ? "count_house" : null;
        public override void Build()
        {
            P.Build(); foreach (float g in new[] { 14f, 128, 232, 318 }) { var at = Turned(Hole, g, Pit + 17); P.Solid("deep_crane", at, Hole - at, 1.15f, new Color("d08a3c")); } for (int i = 0; i < 8; i++) { var at = Turned(Hole, i * 45 + 22, 262); if (P.Bare(at) > 1 && Free(at, 0)) P.Solid("pump_house", at, at - Hole, 1, P.Pick(Look.LowWalls)); }
            foreach (var (x, y, s, d) in small) { var o = L(x, y); for (int i = 0; i < 2; i++) { var at = Turned(o, 60 + i * 170, s + 16); P.Solid(i == 0 ? "deep_crane" : "headframe", at, o - at, i == 0 ? .8f : 1.1f, Look.LowWalls[i]); } P.Put("pump_house", Turned(o, 200, s + 74), Face(Turned(Vector2.Zero, 200, 1)), 1); Say(Zone.Mine, o, s, 20, "Shaft", "Another hole in the sea. The numbers on the lifts go down to ninety."); }
            P.Put("drill_rig", Hole, 0, new Vector3(1.7f, 1.5f, 1.7f), new Color("c98a3c"), -Deep); for (int i = 0; i < 9; i++) { var at = Turned(Hole, i * 40 + 12, 92); P.Put(i % 3 == 0 ? "refinery" : i % 3 == 1 ? "workshop_c" : "containers", at, Face(Hole - at), Vector3.One * .8f, P.Pick(Look.LowWalls), -Deep); } Say(Zone.Mine, Hole, Pit, 20, "The hole in the sea", "Twelve pumps hold the ocean back. When one of them stops, everybody on the ladders counts.");
            foreach (var (x, y) in new[] { (-.42f, -.30f), (-.50f, -.24f), (.40f, -.34f), (.47f, -.27f), (.38f, .60f), (-.46f, .56f), (-1.0f, .36f), (1.0f, .22f) }) { var at = L(x, y); for (int i = 0; i < 3; i++) P.Put("stilt_shack", at + P.Right * i * 34 + P.Ahead * (i % 2 * 12), Face(-P.Ahead) + i * .3f, Vector3.One, P.Pick(Look.LowWalls), 0); }
        }
        public override void Shape(CityMesh m, bool low)
        {
            Shaft(Hole, Pit, Deep, 8, low ? 28 : 56); foreach (var (x, y, s, d) in small) Shaft(L(x, y), s, d, 4, low ? 14 : 26);
            void Shaft(Vector2 mid, float r, float deep, int floors, int n)
            {
                // Walls of cast stone with a gallery on every level, lit from below, and ladders between them.
                Vector3 At(int i, float off, float y) { var o = Vector2.FromAngle(i * MathF.Tau / n) * (r + off); return new(mid.X + o.X, y, mid.Y + o.Y); } float top = P.Bare(mid + P.Right * (r + 22)) + .6f, step = (deep + top) / floors; for (int i = 0; i < n; i++)
                {
                    m.Mark = new(.95f, .7f, 0, 0); m.Quad(At(i + 1, 16, top), At(i, 16, top), At(i, 0, top), At(i + 1, 0, top), "paving"); m.Quad(At(i, .2f, top), At(i + 1, .2f, top), At(i + 1, .2f, top + 1.6f), At(i, .2f, top + 1.6f), "concrete"); m.Quad(At(i + 1, 1.2f, top), At(i, 1.2f, top), At(i, 1.2f, top + 1.6f), At(i + 1, 1.2f, top + 1.6f), "concrete"); m.Quad(At(i, .2f, top + 1.6f), At(i + 1, .2f, top + 1.6f), At(i + 1, 1.2f, top + 1.6f), At(i, 1.2f, top + 1.6f), "concrete"); for (int f = 0; f < floors; f++)
                    {
                        float y = top - (f + 1) * step; m.Mark = new(.95f - f * .06f, .6f + f * .06f, 0, 0); string wall = f == 0 ? "concrete" : (i * 5 + f * 7) % 9 < 3 ? "slum" : (i + f) % 4 == 0 ? "corrugated" : "rock"; m.Quad(At(i, 0, y), At(i + 1, 0, y), At(i + 1, 0, y + step), At(i, 0, y + step), wall); if (f == floors - 1) continue;
                        m.Mark = new(.9f, .5f, 0, 0); m.Quad(At(i, -7, y), At(i, 0, y), At(i + 1, 0, y), At(i + 1, -7, y), "concrete"); m.Quad(At(i, 0, y - 1), At(i, -7, y - 1), At(i + 1, -7, y - 1), At(i + 1, 0, y - 1), "rust"); m.Quad(At(i, -7, y - 1), At(i + 1, -7, y - 1), At(i + 1, -7, y + 1.1f), At(i, -7, y + 1.1f), "rust"); m.Mark = new(1, 0, .9f, 0); if (i % 2 == 0) m.Quad(At(i, -.2f, y + 5.4f), At(i + 1, -.2f, y + 5.4f), At(i + 1, -.2f, y + 6.2f), At(i, -.2f, y + 6.2f), "lamp"); if ((i + f * 3) % 14 == 0) { m.Mark = new(.9f, .5f, 0, 0); m.Bar(At(i, -6, y - step), At(i + 1, -6, y), 1.6f, .5f, "steel"); }
                    }
                }
            }
        }
        public override void Spread() { for (int i = 0; i < 700; i++) { var p = L(P.Rand(-2.4f, 2.4f), P.Rand(-.6f, 2.2f)); if (P.Bare(p) > 3 && p.DistanceTo(Hole) > Pit + 30 && Free(p, 2) && Clear(p, 4) && !P.Blocked(p) && Hills(p, 140) > .5f) P.Tree(p, P.Rand(.8f, 1.4f)); } for (int i = 0; i < 520; i++) { var p = L(P.Rand(-2, 2), P.Rand(-1.1f, 1.9f)); if (P.Bare(p) is < -.6f and > -9) P.Put(P.Chance(.7f) ? "rock_b" : "rock_a", p, P.Rand(0, 6), new Vector3(P.Rand(1, 3), P.Rand(.3f, .7f), P.Rand(1, 3)), new Color("a85a5c").Lerp(new("c98a4a"), P.Rand()), Math.Max(P.Bare(p), -2.4f)); } }
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) c.Around(b); foreach (var b in P.Bridges) c.Over(b); c.Fires(); c.Lamps(); foreach (var s in P.Streets.Where(s => s.Width >= 19)) c.Avenue(s); float top = P.Bare(Hole + P.Right * (Pit + 22)) + .6f, step = (Deep + top) / 8; for (int f = 1; f < 8; f++) c.Walkway([.. Enumerable.Range(0, 48).Select(i => { var p = Hole + Vector2.FromAngle(i * MathF.Tau / 48) * (Pit - 3.6f); return new Vector3(p.X, top - f * step + .05f, p.Y); })], Zone.Mine, 13, 2, true); c.Gathering(new(Hole.X, -Deep + .1f, Hole.Y), Zone.Mine, 120, 30, 80); life.Smoke(new(Hole.X, -Deep + 6, Hole.Y), 22, 170, 22, new(.92f, .84f, .74f, .28f), 14, 0, 1);
            for (int i = 0; i < 8; i++) { var o = Turned(Vector2.Zero, i * 45 + 22, 1); var at = Hole + o * 284; if (P.Bare(Hole + o * 262) > 1) life.Smoke(new(at.X, 0, at.Y), 8, 9, 3.4f, new(.92f, .96f, .96f, .6f), 7, 0, 1.5f); } for (int f = 0; f < 3; f++) for (int i = 0; i < 6; i++) { var o = Vector2.FromAngle(i * MathF.Tau / 6 + f) * (Pit - 14); life.Shine(new(Hole.X + o.X, -30 - f * 52, Hole.Y + o.Y), 26, new(1, .62f, .28f, .35f)); }
            c.Lane("ferry", Round(.55f, .42f, 0, .1f), 460, 4, 3000); c.Lane("shuttle", Round(.8f, .7f, 130, .2f), 1100, 34, 4000, 1.2f);
        }
        public override bool Trams => false; public override IReadOnlyList<Stop> Stops() => [View(-.01f, .04f, 8, 26, 520) with { Name = "The reef", Text = "An island that grew around a hole.", Lift = -26, Widest = 2000, Floor = p => p.DistanceTo(Hole) < Pit ? 8 : Math.Max(P.Y(p), 0) }, View(-.02f, .06f, 40, 24, 190) with { Name = "Bottom of the shaft", Text = "Two hundred meters below the sea.", Floor = P.Y, Reach = 130, Widest = 260, Solid = q => new Vector2(q.X, q.Z).DistanceTo(Hole) > Pit - 10 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "pump_house" => ("Pump house", "It gives the sea back what comes in through the walls. A Brown listens to it day and night."), "deep_crane" => ("Shaft crane", "Miners down, ore up, miners up."), "stilt_shack" => ("Hut on the reef", "Divers live here, for as long as they can dive."), _ => base.Tell(model) };
    }
}
