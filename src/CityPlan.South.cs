using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public sealed partial class CityPlan
{
    /// <summary>
    /// The Southern Ice: dozens of black pillars of rock, twisted around each other, stand alone in a white plain by a black sea. The Obsidians live in them and in long halls at their feet.
    /// It is always night here, with a red line where the sun stays under the edge of the world. Far away, over the clouds, shines the house of those whom they take for gods.
    /// </summary>
    sealed class SouthernIce(CityPlan plan) : Mars(plan)
    {
        const float High = 880; Vector2 Ring => L(0, -.30f); Vector2 Heart => L(.02f, .66f); Vector2 Gods => L(1.30f, 3.35f);
        /// <summary>The pillars: where, which model, how large, how far it is turned.</summary>
        readonly List<(Vector2 At, string Piece, float Size, float Turn, float Tall)> spires = [];
        /// <summary>Thin bridges of rope and bone between two of them.</summary>
        readonly List<(Vector3 A, Vector3 B)> spans = [];
        public override float SnowLine => -400; public override bool Cars => false; public override bool Trams => false; public override (float Cell, float Core, float Reach) Grid => (10, R * 1.35f, 14000); public override float Grow => 1.10f;
        /// <summary>How far a point is from the sea: more than nothing on land.</summary>
        float Shore(Vector2 p) { var (x, y) = Axes(p); return y + R * .84f + 46 * MathF.Sin(x / 190) + 22 * MathF.Sin(x / 71 + 1) - .10f * Math.Abs(x); }
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; }
        public override float Land(Vector2 p)
        {
            var (x, y) = Axes(p); float t = Shore(p), town = Smooth(R * .98f, R * 1.3f, p.Length()), h = -26 + 32 * Smooth(-14, 9, t) + 5 * (Hills(p, 210) - .5f) * Smooth(0, 60, t);
            // Ridges where the ice has broken and frozen again, and a skirt of black rock around the pillars.
            h += Smooth(30, 160, t) * town * (70 * Hills(p, 700) + 46 * MathF.Pow(Ridges(p, 260), 3)); float e = p.DistanceTo(Heart); h += 46 * Smooth(430, 60, e) + 40 * Smooth(470, 250, e) * MathF.Pow(Ridges(p, 95, 4), 2);
            h += 1500 * Smooth(R * 1.9f, R * 4.2f, y + Math.Abs(x) * .55f) * MathF.Pow(Ridges(p, 2300), 1.6f) * Smooth(0, 400, t) * Mathf.Lerp(.12f, 1, Smooth(900, 3300, Geometry2D.GetClosestPointToSegment(p, P.Centre, Gods).DistanceTo(p) + 400));
            // The mountain of the gods is black, and too steep for anybody who does not fly.
            float g = p.DistanceTo(Gods), turn = MathF.Atan2(p.Y - Gods.Y, p.X - Gods.X), k = (1740 - g) / 1230 + (.10f * MathF.Sin(turn * 5) + .26f * (Ridges(p, 420) - .4f)) * Smooth(470, 760, g); return k <= 0 ? h : Math.Max(h, k >= 1 ? High : High * (.25f * k + .75f * MathF.Pow(k, 2.4f)));
        }
        public override bool Inside(Vector2 p) => p.Length() < R * .96f && Shore(p) > 26; public override Zone ZoneAt(Vector2 p) => Zone.Low;
        public override void Lay()
        {
            Arc(Ring, 128, 0, 360, 22); Arc(Ring, 268, -128, 128, 20); for (int i = 0; i < 6; i++) P.Streets.Add(new([Turned(Ring, i * 60 + 30, 138), Turned(Ring, i * 60 + 30, i is 2 or 3 ? 330 : 390)], 13)); Road(20, (0, -.12f), (0, .02f), (.01f, .22f)); Road(20, (0, -.46f), (0, -.62f), (0, -.76f));
            P.Plot(Zone.Plaza, Ring, 150, 150, -P.Ahead).Plain = true; P.Plot(Zone.Palace, Turned(Ring, 0, 226), 104, 168, -P.Ahead);
            Zone?[] near = [null, Zone.Low, Zone.Market, Zone.Low, Zone.Low, Zone.Low, Zone.Low, Zone.Low, Zone.Barracks, null]; Belt(Ring, 200, 18, 342, 10, 100, 96, i => near[i]); Belt(Ring, 338, 40, 128, 5, 116, 104, i => i == 1 ? Zone.Mine : Zone.Low); Belt(Ring, 338, -128, -40, 5, 116, 104, i => i == 3 ? Zone.Works : Zone.Low);
            P.Plot(Zone.Port, L(.52f, -.62f), 128, 96, -P.Ahead);
        }
        public override bool Fill(Block b)
        {
            var f = Street(b, b.Mid); var s = Side(f); if (b.Zone is Zone.Port or Zone.Barracks or Zone.Market or Zone.Mine) { b.Paved = .1f; b.Plain = b.Zone is Zone.Market; return false; }
            b.Plain = true; if (b.Zone == Zone.Plaza) { Ringed(); return true; }
            if (b.Zone == Zone.Palace)
            {
                P.Solid("chief_hall", b.Mid + P.Ahead * 14, -P.Ahead, new Vector3(1.1f, 1.1f, .92f), Look.HighWalls[0]); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) P.Put("standard", b.Mid - P.Ahead * (74 - i * 7) + P.Right * e * (13 + i * 6), Face(-P.Ahead), 2);
                Say(Zone.Palace, b.Mid, 70, 70, "The hall of the queen", "The doors are made for people of two and a half meters, and they still bow when they come in. Nobody has ever told the queen what is written on the crates that the gods send."); return true;
            }
            // Two or three long halls, side by side, and wood and boats between them.
            int n = b.Wide > 104 ? 3 : 2; var on = b.Zone == Zone.Works ? f : (Ring - b.Mid).Normalized(); s = Side(on); for (int i = 0; i < n; i++) { var at = b.Mid + s * ((i - (n - 1) / 2f) * 36 + P.Rand(-3, 3)) + on * P.Rand(-10, 6); P.Solid("ice_hall", at, on, new Vector3(P.Rand(1, 1.18f), P.Rand(.95f, 1.2f), P.Rand(1, 1.2f)), P.Pick(Look.LowWalls)); if (P.Chance(.5f)) P.Put("water_tank", at - on * 40 + s * 8, 0, new Vector3(.5f, .3f, .5f), Look.LowWalls[0]); }
            if (b.Zone == Zone.Works) Say(Zone.Works, b.Mid, 60, 26, "The stables of the griffins", "The young ones are broken in here. So are most of the riders.");
            return true;
        }
        /// <summary>A round place under open sky with faces of stone around it.</summary>
        void Ringed()
        {
            for (int i = 0; i < 12; i++) if (i != 6) { var at = Turned(Ring, i * 30, 88); P.Solid("howl_stone", at, Ring - at, i == 0 ? 1.7f : P.Rand(.85f, 1.15f), Look.Rock.Lightened(.30f)); } for (int i = 0; i < 6; i++) P.Put("brazier", Turned(Ring, i * 60 + 15, 52), i, 1.5f);
            Say(Zone.Plaza, Ring, 74, 20, "The screaming faces", "When the wind comes from the sea, the stones scream. The tribes say that it is the voice of the gods. An old Orange could show you the pipes.");
        }
        public override void Build()
        {
            P.Build(); foreach (var boat in new[] { "ferry", "sail_barge", "pier" }) P.Things.Remove(boat); P.Rampart.Clear(); Line([.. Enumerable.Range(0, 60).Select(i => Turned(Ring, 238 - i * 5.0f, 424))], 60);
            // The largest in the middle, the others ever smaller around it, and lonely ones far out on the ice.
            for (int i = 0; i < 62; i++)
            {
                float a = i * 137.5f, d = i < 27 ? 74 * MathF.Sqrt(i) * .93f : R * P.Rand(.62f, 1.9f); var at = Turned(Heart, a, d) + P.Right * P.Rand(-9, 9); if (Shore(at) < 60 || at.DistanceTo(Ring) < 480 || i >= 27 && at.DistanceTo(Heart) < 480) continue;
                string piece = i < 6 ? "spire_twist_a" : i < 15 ? i % 3 == 0 ? "spire_twist_d" : "spire_twist_b" : i < 27 ? "spire_twist_c" : i % 3 == 0 ? "spire_twist_b" : "spire_twist_d"; float size = i == 0 ? 1.42f : i < 27 ? P.Rand(.85f, 1.15f) : P.Rand(.35f, .85f), tall = (piece[^1] switch { 'a' => 430, 'b' => 300, 'c' => 176, _ => 250 }) * size, turn = P.Rand(-.7f, .7f) + Face(-P.Ahead);
                P.Put(piece, at, turn, Vector3.One * size, Look.Rock.Lightened(P.Rand(.22f, .38f)), P.Bare(at) - 3); float w = (piece[^1] switch { 'a' => 92, 'b' => 68, 'c' => 48, _ => 52 }) * size; P.Roofs.Add((at, -P.Ahead, w, w, P.Bare(at) + tall)); spires.Add((at, piece, size, turn, tall)); if (i % 2 == 0 && i < 40) P.Put("griffin_nest", at, P.Rand(0, 6), Vector3.One * 1.5f, Colors.White, P.Bare(at) - 3 + tall + 3 * size);
            }
            for (int i = 0; i < 27 && i < spires.Count; i++) for (int j = i + 1; j < 27 && j < spires.Count; j++) { var (a, _, sa, _, ta) = spires[i]; var (b, _, sb, _, tb) = spires[j]; float d = a.DistanceTo(b); if (d > 165 || spans.Count > 20 || !P.Chance(.55f)) continue; var way = (b - a) / d; float y = Math.Min(P.Bare(a) + ta, P.Bare(b) + tb) * P.Rand(.30f, .52f); var u = a + way * 22 * sa; var v = b - way * 18 * sb; spans.Add((new(u.X, y, u.Y), new(v.X, y + P.Rand(-9, 9), v.Y))); }
            P.Spots.Add(new(Zone.High, P.At(Heart), 300, 420, "The spires", "Golds twisted this rock out of the plain with their machines, long ago. The tribes say that a god did it in one night. Each tribe has a spire of its own, with iron doors at the foot and griffins at the top."));
            // Fires along the roads, and the ships of the clans at their piers.
            foreach (var (a, b, n) in new[] { (L(0, -.47f), L(0, -.78f), 6), (L(0, -.13f), L(0, .20f), 6) }) for (int i = 0; i < n; i++) foreach (int e in new[] { -1, 1 }) P.Put("brazier", a.Lerp(b, (i + .5f) / n) + P.Right * e * 14, i, 1.05f);
            for (int i = -8; i <= 6; i++) { var at = P.Local(i * 62 + 30, 0); while (P.Bare(at) > -3.5f && at.Length() < R * 1.4f) at -= P.Ahead * 4; if (at.DistanceTo(L(.52f, -.62f)) < 120) continue; if (i % 3 == 0) P.Put("pier", at + P.Ahead * 14, Face(-P.Ahead), new Vector3(1.3f, 1, 1.5f), Look.LowWalls[1], 0); P.Put("longship", at - P.Ahead * (20 + 7 * (i & 1)), Face(-P.Ahead) + P.Rand(-.12f, .12f), Vector3.One * P.Rand(.95f, 1.2f), Look.LowWalls[(i + 9) % 3], 0); }
            for (int i = 0; i < 9; i++) P.Put("longship", L(P.Rand(-1.4f, 1.6f), P.Rand(-1.9f, -1.25f)), Face(P.Ahead) + P.Rand(-1.3f, 1.3f), Vector3.One * 1.1f, Look.LowWalls[i % 3], 0);
            Say(Zone.Port, L(-.2f, -.90f), 150, 26, "Longships", "They go out for seals and whales, and for each other.");
            P.Put("gods_mount", Gods, Face(-P.Ahead), new Vector3(1.75f, 2.1f, 1.75f), new Color("6a6c78"), High - 6); P.Spots.Add(new(Zone.Palace, new(Gods.X, High, Gods.Y), 330, 480, "The house of the gods", "The gods are Golds with a stair, a storm machine and a good view. Whoever climbs up to them never comes down to tell."));
        }
        /// <summary>Icebergs in the black water, dark woods in the lee of the hills.</summary>
        public override void Spread()
        {
            for (int i = 0; i < 130; i++) { var p = L(P.Rand(-3.4f, 3.4f), P.Rand(-4.2f, -1.02f)); if (Shore(p) > -60 || P.Things.GetValueOrDefault("longship") is { } l && l.Any(t => new Vector2(t.At.X, t.At.Z).DistanceTo(p) < 60)) continue; float k = MathF.Pow(P.Rand(), 3); var s = new Vector3(P.Rand(1.2f, 2.6f), P.Rand(.5f, 1.5f), P.Rand(1.2f, 2.6f)) * (.7f + 5.5f * k); P.Put(P.Pick(new[] { "rock_b", "rock_c", "slag_heap" }), p, P.Rand(0, 6), P.Things.Count % 2 == 0 ? s : s * new Vector3(1, .8f, 1), new Color("c4dcec") * P.Rand(1.2f, 1.7f), -2.5f * k - 1); }
            for (int i = 0; i < 5200; i++) { var p = Turned(P.Centre, P.Rand(0, 360), R * P.Rand(1.0f, 2.6f)); if (Shore(p) < 60 || Hills(p, 330) < .52f || P.Slope(p) > .6f || p.DistanceTo(Heart) < 500 || p.DistanceTo(Ring) < 470) continue; float s = P.Rand(.6f, 1.3f); P.Put("pine", p, P.Rand(0, 6), new Vector3(s, s * P.Rand(.9f, 1.3f), s), new Color("22342f").Lerp(new Color("aebecb"), P.Rand(.05f, .5f)), P.Bare(p) - .5f); }
            for (int i = 0; i < 420; i++) { var p = Turned(P.Centre, P.Rand(0, 360), R * P.Rand(.5f, 2.6f)); if (Shore(p) < 12 || P.Blocks.Any(b => b.Mid.DistanceTo(p) < 90) || P.Blocked(p)) continue; float s = P.Rand(.4f, 1.8f); P.Put(P.Pick(new[] { "rock_b", "rock_c", "rock_d" }), p, P.Rand(0, 6), new Vector3(s, s * P.Rand(.8f, 1.5f), s), Look.Rock.Lightened(.25f), P.Bare(p) - 1); }
        }
        public override void Shape(CityMesh m, bool low)
        {
            foreach (var (a, b) in spans) { const int n = 8; var s = (b - a).Cross(Vector3.Up).Normalized(); Vector3 At(int i) => Swing(a, b, i / (float)n); for (int i = 0; i < n; i++) { m.Mark = new(.8f, .4f, 0, 0); m.Bar(At(i), At(i + 1), 2.6f, .3f, "rust"); foreach (int e in new[] { -1, 1 }) m.Bar(At(i) + s * e * 1.3f + Vector3.Up * 1.3f, At(i + 1) + s * e * 1.3f + Vector3.Up * 1.3f, .12f, .12f, "rust"); if (i % 3 == 1) { m.Mark = new(1, 0, 1.4f, 0); m.Box(At(i) + s * 1.3f + Vector3.Up * 2, new(.5f, .8f, .5f), P.Ahead, "lamp"); } } }
        }
        static Vector3 Swing(Vector3 a, Vector3 b, float t) => a.Lerp(b, t) - new Vector3(0, a.DistanceTo(b) * .05f * 4 * t * (1 - t), 0);
        public override IEnumerable<Sheet> Sheets(bool low)
        {
            // The clouds end below the gods.
            foreach (var (y, cover, thick) in low ? new[] { (590f, .58f, .9f) } : [(520f, .50f, .7f), (590, .58f, .9f), (650, .42f, .6f)]) yield return new(Surface(9, 9, (i, j) => new(Gods.X + (i - 4) * 1600, y, Gods.Y + (j - 4) * 1600)), "haze", m => { m.SetShaderParameter("cover", cover); m.SetShaderParameter("thick", thick); m.SetShaderParameter("grain", 2600f); m.SetShaderParameter("drift", 12f); m.SetShaderParameter("reach", new Vector4(Gods.X, Gods.Y, 60, 5200)); m.SetShaderParameter("stain", new Color("aab4c8")); });
        }
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) c.Around(b); c.Crews(P.Things); foreach (var (a, b) in spans) c.Walkway([.. Enumerable.Range(0, 24).Select(i => Swing(a, b, (i + .5f) / 24) + Vector3.Up * .2f)], Zone.Low, 5, .4f);
            foreach (var t in P.Things.GetValueOrDefault("brazier") ?? []) { var at = t.At + new Vector3(0, 4.4f * t.Scale.Y, 0); life.Shine(at, 9, new(1, .46f, .14f, .9f)); life.Smoke(at, 1.6f, 16, 5, new(.16f, .13f, .13f, .45f), 5, .3f, .8f); }
            foreach (var t in (P.Things.GetValueOrDefault("ice_hall") ?? []).Where((_, i) => i % 2 == 0)) life.Smoke(t.At + new Vector3(0, 15 * t.Scale.Y, 0), 2.4f, 46, 14, new(.42f, .40f, .44f, .34f), 9, 0, .5f);
            // The light of the gods, which the tribes see from every fire. It hangs in the haze over the mountain, and each tower has its own.
            life.Shine(new(Gods.X, High + 190, Gods.Y), 620, new(.42f, .66f, 1, .30f)); life.Shine(new(Gods.X, High + 384, Gods.Y), 330, new(.80f, .92f, 1, 1)); var tops = new[] { 150, 206, 170, 232, 160, 214, 176, 196 }; for (int i = 0; i < 8; i++) { var (s, k) = MathF.SinCos((i + .5f) * MathF.Tau / 8); life.Shine(new Vector3(Gods.X, High + tops[i] * 1.64f - 6, Gods.Y) + new Basis(Vector3.Up, Face(-P.Ahead)) * new Vector3(k, 0, -s) * 306, 110, new(.62f, .84f, 1, .7f)); }
            // Griffins circle around the tops, some of them with a rider.
            var r = new Random(6); foreach (var (at, _, size, _, tall) in spires.Where((_, i) => i is 0 or 1 or 3 or 6 or 9 or 12)) { float wide = 70 + 60 * r.NextSingle(), up = P.Bare(at) + tall * (.75f + .35f * r.NextSingle()), lean = r.NextSingle() * 6; int path = life.Path([.. Enumerable.Range(0, 64).Select(i => { var (s, k) = MathF.SinCos(i * MathF.Tau / 64); return new Vector3(at.X + k * wide * (1 + .3f * MathF.Sin(2 * i * MathF.Tau / 64 + lean)), up + 18 * MathF.Sin(i * MathF.Tau / 32 + lean), at.Y + s * wide); })]); life.Move("griffin", path, [.. Enumerable.Range(0, 2 + r.Next(2)).Select(i => new Mover(i * .31f + r.NextSingle() * .2f, 13 + 4 * r.NextSingle(), Colors.White, 0, r.NextSingle() * 16, 1.5f))], CityLife.Part.Always, 4200); }
        }
        public override IReadOnlyList<Stop> Stops() =>
        [
            View(0, .16f, 4, 7, 930) with { Name = "The spires", Text = "The home of the tribes", Lift = 120, Widest = 2600, Shade = 1600 },
            new("Ring of fires", Ring, Look.ViewAz, 9, 150) { Text = "The stone faces and the hall of the queen", Reach = R * .7f, Widest = 900, Lift = 6 },
            new("Longships", L(-.12f, -.77f), Look.ViewAz + 38, 11, 105) { Text = "Where the clans go out to sea", Reach = 420, Widest = 1100, Floor = p => Math.Max(P.Bare(p), 0) },
            new("House of the gods", Gods, Look.ViewAz + 14, 7, 980) { Text = "Over the clouds, where nobody may go", Reach = 260, Widest = 1700, Lift = 110, Shade = 1900 },
        ];
        public override (string Name, string Text)? Tell(string model) => model switch
        {
            "spire_twist_a" or "spire_twist_b" or "spire_twist_c" => ("Spire", "Torches burn in halls that were cut by hand. It takes a child of this tribe two days to climb to the top, and it has to do so once."), "spire_twist_d" => ("Empty spire", "The tribe that lived in it lost a war against its neighbor. Both sides were told by the gods that they would win."),
            "ice_hall" => ("Long hall", "One roof, one fire, forty sleepers, and a place at the wall for every axe."), "longship" => ("Longship", "Built without a single nail, because the gods say that iron falls from the sky for them alone."), "howl_stone" => ("Face of stone", "Its mouth is a pipe."),
            "griffin_nest" => ("Griffin", "Carvers made it for the pleasure of some Gold, and it liked the cold."), "brazier" => ("Fire bowl", "Seal oil. You get used to the smell after about a year."), "gods_mount" => ("The house of the gods", "Black glass, and warm floors."), _ => base.Tell(model),
        };
    }
}
