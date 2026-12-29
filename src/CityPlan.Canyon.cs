using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public sealed partial class CityPlan
{
    /// <summary>
    /// Agea: a green canyon with lakes and farms between walls of rock that fade into the sky, a steel wall from cliff to cliff, docks and barracks cut into the stone,
    /// and the Citadel, a net of white spires laced with red, at the end of the avenue. Towers of a kilometer stand around it.
    /// </summary>
    sealed class Canyon(CityPlan plan) : Layout(plan)
    {
        const float High = 6400, Park = 322, Curtain = 3300, Span = 240, DockAt = 260, DockWide = 980; const float West = 4300, East = 7000;
        Vector2 Seat => P.Local(0, 676); Vector2 Field => P.Local(0, 418); readonly List<Block> tall = [];

        // ------------------------------------------------------------ the land

        public override (float, float, float) Grid => (10, R * 1.18f + 40, 19000); public override float Grow => 1.055f;
        public override void Form()
        {
            P.Water = 0; foreach (var (x, y, s) in new[] { (-2350f, 1150f, 430f), (1750, 2250, 520), (-1900, -1500, 400), (2700, -500, 560), (-1150, 2550, 260), (4200, 1500, 760), (-3000, 4700, 700), (900, 5200, 900), (5200, -2300, 800), (-2900, -3600, 760), (2100, 7800, 1200) }) P.lakes.Add((P.Local(x, y), s, 11));
        }
        (float Side, float Up) Axes(Vector2 p) { var c = p - P.Centre; return (c.Dot(P.Right), c.Dot(P.Ahead)); }
        float River(float up) => R * .17f + 136 * MathF.Sin(up / 1700 + .4f) + 48 * MathF.Sin(up / 520) + 40 * MathF.Sin(up / 300);
        public override float Land(Vector2 p)
        {
            var (side, up) = Axes(p); float d = p.DistanceTo(P.Centre), wild = Smooth(R * 1.02f, R * 1.9f, d), far = Smooth(1500, 5000, d);
            float y = 7 + 5 * wild * P.noise.At(p.X / 230, p.Y / 230) + 46 * wild * MathF.Pow(P.noise.Hills(p.X / 1100, p.Y / 1100, 4), 2) * Smooth(200, 900, Math.Abs(up - Curtain)); y = Mathf.Lerp(y, 7, Smooth(70, 30, Math.Abs(side)) * Smooth(R, R * 1.1f, up));
            foreach (var (at, size, deep) in P.lakes) { float e = p.DistanceTo(at) / size; if (e < 1.5f) y = Mathf.Lerp(y, -deep, Smooth(1.12f, .82f, e * (1 + .17f * MathF.Sin(MathF.Atan2(p.Y - at.Y, p.X - at.X) * 3 + size) + .07f * MathF.Sin(MathF.Atan2(p.Y - at.Y, p.X - at.X) * 7)))); }
            float wide = 36 + 120 * far; return Mathf.Lerp(y, -9, Smooth(wide * 1.32f, wide * .72f, Math.Abs(side - River(up))));
        }
        /// <summary>Where a wall of the canyon stands at its foot. In front of the docks the rock is dressed straight.</summary>
        float Foot(int e, float up)
        {
            float wave = 620 * MathF.Sin(up / 2700 + e * 1.3f) + 900 * (P.noise.At(up / 2300 + 7, e * 5 + 9) - .5f); if (e > 0) return East + wave; float dock = Smooth(DockWide * 1.25f, DockWide * .62f, Math.Abs(up - DockAt)); return Mathf.Lerp(West + 260 + Math.Max(-120, wave), West, dock);
        }
        /// <summary>How far the rock has stepped back at a height: cliffs, and between them ledges where pines grow.</summary>
        static float Back(float h) => 260 * Smooth(0, 240, h) + h * .10f + 520 * Smooth(1500, 1760, h) + 620 * Smooth(3500, 3800, h) + 900 * Smooth(5700, 6400, h);
        float Rock(int e, float up, float h)
        {
            float ridge = P.noise.Ridges(up / 900 + e * 7, h / 5200, 4), fine = P.noise.Ridges(up / 210 + e * 3, h / 800, 3), dock = e < 0 ? Smooth(DockWide * .9f, DockWide * .54f, Math.Abs(up - DockAt)) * Smooth(620, 330, h) : 0;
            float back = Foot(e, up) + Back(h) - (640 * (ridge - .35f) + 110 * (fine - .4f)) * Smooth(40, 700, h) * (1 - dock); if (dock > 0) back -= 260 * Smooth(0, 240, h) * dock;
            // The halls in the rock need room behind their fronts.
            return back + (Math.Abs(up - DockAt) < DockWide / 2 + 6 && e < 0 ? 95 * Smooth(290, 272, h) : 0);
        }

        // ------------------------------------------------------------ the town

        public override bool Inside(Vector2 p) => base.Inside(p) && p.DistanceTo(Seat) > Park + 12;
        public override void Lay()
        {
            P.Anchor(); P.Seat = null; P.Lay(); bool InPark(Vector2 a, Vector2 b) => ((a + b) / 2).DistanceTo(Seat) < Park + 8; P.Bridges.RemoveAll(b => InPark(b.From, b.To)); P.Streets.RemoveAll(s => s.Width < 0 && InPark(s.Line[0], s.Line[^1])); P.Blocks.RemoveAll(b => b.Corners.Any(c => c.DistanceTo(Seat) < Park + 4));
            P.Streets.Add(new([.. Enumerable.Range(0, 65).Select(i => Seat + Vector2.FromAngle(i * MathF.Tau / 64) * (Park + 13))], 20)); P.Streets.Add(new([P.Local(0, 676 - Park - 10), P.Local(0, 372)], 30)); P.Streets.Add(new([P.Local(0, R * .9f), P.Local(0, R * 1.29f)], 26));
            P.Plot(Zone.Palace, Seat, 392, 392, -P.Ahead).Plain = true; P.Plot(Zone.Plaza, Field, 210, 88, -P.Ahead); P.Complete();
            // The commercial district: the highest towers of Mars, on both sides of the view to the Citadel.
            foreach (var b in P.Blocks.Where(b => b.Zone is Zone.High or Zone.Middle && Math.Min(b.Wide, b.Deep) > 66).OrderBy(b => Math.Abs(b.Mid.DistanceTo(P.Centre) - 560) + b.Seed * 260)) { var (side, up) = Axes(b.Mid); if (tall.Count < 13 && Math.Abs(side) > 205 && up > -620 && tall.All(o => o.Mid.DistanceTo(b.Mid) > 215)) tall.Add(b); }
        }
        public override string? Role(Zone z, float edge) => z == Zone.High ? P.Chance(.12f) ? "agea_spire_a" : P.Chance(.10f) ? "agea_spire_b" : P.Chance(.08f) ? "agea_spire_c" : null : null;
        public override bool Fill(Block b)
        {
            if (b.Zone == Zone.Palace) { (b.Green, b.Paved) = (1, 1); Citadel(); return true; }
            if (b.Mid == Field) { FieldOfMars(b); return true; }
            var (beside, along) = Axes(b.Mid); if (b.Zone == Zone.High && Math.Abs(beside) < 175 && along > -560)
            {
                // Nothing high stands between the first view and the Citadel.
                (b.Green, b.Paved) = (.45f, .85f); int nx = Math.Max(1, (int)(b.Wide / 48)), nz = Math.Max(1, (int)(b.Deep / 48)); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) P.One(b, P.Chance(.3f) ? "high_hall" : "high_house", i / (float)nx, j / (float)nz, (i + 1f) / nx, (j + 1f) / nz, 6, .5f); return true;
            }
            if (!tall.Contains(b)) return false;
            int n = tall.IndexOf(b); string piece = new[] { "kilotower_a", "kilotower_b", "kilotower_c" }[n % 3]; var size = CityParts.Size(piece); float k = Math.Min(1.5f, Math.Min(b.Wide / size.X, b.Deep / size.Z) * .94f); var y = P.YardOf(b); (b.Green, b.Paved) = (.2f, .9f);
            P.Solid(piece, b.Mid, y.Z, new Vector3(k, P.Rand(.86f, 1.12f) * (n < 4 ? 1.05f : .92f), k), n % 3 == 2 ? new("e4ddd0") : n % 2 == 0 ? new("c9d2d8") : new("d6c8b0")); if (n < 8) { float up = 46; var face = y.Z; P.Boards.Add(new(P.At(b.Mid + face * (size.Z * k * .5f + 1.4f)) with { Y = 13 * .86f + 6 }, Face(face), 20, 10)); _ = up; }
            return true;
        }
        void Citadel()
        {
            P.Put("agea_citadel", Seat, Face(-P.Ahead), Vector3.One, Colors.White, 7); Vector2 At(float x, float back) => Seat + P.Right * x + P.Ahead * back;
            P.Roofs.Add((Seat, P.Ahead, 300, 300, 33)); P.Roofs.Add((At(0, -168), P.Ahead, 78, 70, 20)); P.Roofs.Add((At(0, -64), P.Ahead, 68, 92, 98)); P.Roofs.Add((At(0, 22), P.Ahead, 76, 76, 810)); foreach (var (x, z, r, h) in new[] { (-84f, 8f, 30f, 550f), (84, 8, 30, 590), (-52, 88, 26, 480), (52, 88, 26, 450), (-112, -58, 20, 350), (112, -58, 20, 370), (0, 122, 21, 400), (-124, 48, 16, 280), (124, 48, 16, 265) }) P.Roofs.Add((At(x, z), P.Ahead, r * 2, r * 2, h));
            P.Spots.Add(new(Zone.Palace, P.At(Seat), 176, 300)); P.Spots.Add(new(Zone.Palace, P.At(At(0, -190)), 50, 30, "The lions of the Citadel", "They were cut from one block for the first House that ruled from here. Every House since then has kept them, and told its children that they were its own."));
            // Its park: lawns, old trees, and walks with fountains.
            for (int i = 0; i < 420; i++) { var p = Seat + Vector2.FromAngle(P.Rand(0, MathF.Tau)) * P.Rand(184, Park - 8); var (side, up) = Axes(p); if (up < 676 && Math.Abs(side) < 64 || p.DistanceTo(Field) < 122 && Math.Abs(up - 418) < 56 || P.noise.At(p.X / 60, p.Y / 60) < .36f) continue; if (P.Chance(.28f)) Pine(p, P.Rand(.55f, .95f)); else P.Tree(p, P.Rand(.9f, 1.5f)); }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) P.Tree(P.Local(e * 38, 372 - i * 9), 1, true); foreach (int e in new[] { -1, 1 }) { P.Put("plaza", P.Local(e * 178, 490), Face(-P.Ahead), .8f); for (int i = 0; i < 6; i++) P.Put("lamp", P.Local(e * (70 + i * 26), 478 + i * 9), Face(-P.Ahead)); }
        }
        /// <summary>The square of white stone before the steps, with statues of war and the obelisks of those who won.</summary>
        void FieldOfMars(Block b)
        {
            (b.Green, b.Paved) = (0, 1); P.Spots.Add(new(Zone.Plaza, P.At(Field), 74, 12, "Field of Mars", "White stone, statues of war, and an obelisk for everybody who conquered something here. Triumphs end on this square, and so do some careers."));
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) P.Solid("obelisk", P.Local(e * (34 + i * 28), 446), -P.Ahead, .9f, Colors.White); for (int i = 0; i < 2; i++) P.Solid("statue", P.Local(e * (48 + i * 36), 398), -P.Ahead, 1.05f, Colors.White); P.Solid("stone_lion", P.Local(e * 27, 386), -P.Ahead, 1, Colors.White); for (int i = 0; i < 4; i++) P.Put(i % 2 == 0 ? "flag_pole" : "lamp", P.Local(e * (22 + i * 24), 377), Face(-P.Ahead), 1.1f); }
        }
        void Pine(Vector2 p, float s, float? y = null) => P.Put("pine", p, P.Rand(0, 6), new Vector3(s, s * P.Rand(.9f, 1.25f), s), new Color("2f5138").Lerp(new("5d7a48"), P.Rand()), y);

        // ------------------------------------------------------------ the country

        public override void Spread()
        {
            // Woods on the canyon floor, thick along the river and the lakes.
            for (int i = 0; i < 9000; i++)
            {
                var p = P.Centre + Vector2.FromAngle(P.Rand(0, MathF.Tau)) * R * (.98f + 2.9f * MathF.Pow(P.Rand(), 1.25f)); var (side, up) = Axes(p); if (Inside(p) || P.Bare(p) < 2 || P.noise.At(p.X / 260, p.Y / 260) < .46f || Math.Abs(side) < 24 && up > 0 || Math.Abs(up - Curtain) < 90 || side < -West + 90) continue;
                if (P.Chance(.5f)) Pine(p, P.Rand(.7f, 1.35f)); else P.Tree(p, P.Rand(1.1f, 2.2f));
            }
            // Farms with their rows of crops, small towns, and estates that stand alone.
            for (int i = 0; i < 150; i++)
            {
                var p = P.Centre + Vector2.FromAngle(P.Rand(0, MathF.Tau)) * R * P.Rand(1.08f, 2.7f); var (side, up) = Axes(p); if (Inside(p) || P.Bare(p) < 4 || P.Slope(p) > .06f || P.noise.At(p.X / 260, p.Y / 260) > .47f || Math.Abs(side) < 90 && up > 0 || Math.Abs(up - Curtain) < 130 || side < -West + 300) continue;
                var f = Vector2.FromAngle(P.Rand(0, MathF.Tau)); var s = CityParts.Size("farm_field"); if (i % 5 == 0) { P.Solid(CityParts.Any("high_house", P.rng), p, f, 1, P.Look.HighWalls[P.rng.Next(3)]); for (int k = 0; k < 14; k++) P.Tree(p + Vector2.FromAngle(P.Rand(0, 6.28f)) * P.Rand(34, 70), P.Rand(.9f, 1.5f), k % 3 == 0); continue; }
                for (int a = -1; a <= 1; a++) for (int b = 0; b < 3; b++) { var q = p + Side(f) * a * s.X * 1.05f + f * b * s.Z * 1.05f; if (!Inside(q) && P.Bare(q) > 3) P.Put("farm_field", q, Face(f), new Vector3(1, P.Rand(.8f, 1.1f), 1), Look.Green.Lerp(new("d0ae45"), P.Rand(0, .75f)).Lightened(.2f)); } for (int k = 0; k < 3; k++) P.Solid(CityParts.Any("low_house", P.rng), p - f * 30 + Side(f) * (k - 1) * 40, f, .7f, P.Wall(Zone.Low)); P.Put("water_tank", p - f * 34 + Side(f) * 72, 0, .8f);
            }
            for (int i = 0; i < 70; i++) { var p = P.Centre + Vector2.FromAngle(P.Rand(0, MathF.Tau)) * R * P.Rand(1.05f, 3); if (Inside(p) || P.Bare(p) < 1) continue; float s = P.Rand(.4f, 1.6f); P.Put(CityParts.Any("boulder", P.rng), p, P.Rand(0, 6), new Vector3(s, s * .7f, s), Look.Rock, P.Bare(p) - .5f); }
            Wall_(); Docks();
        }
        /// <summary>The steel curtain across the canyon, with a gate on the road and one for every kilometer.</summary>
        void Wall_()
        {
            float from = -Foot(-1, Curtain) - 300, to = Foot(1, Curtain) + 300; for (int k = (int)MathF.Ceiling(from / Span); k * Span < to; k++) P.Put(k % 5 == 0 ? "steel_gate" : "steel_wall", P.Local(k * Span, Curtain), Face(P.Ahead), Vector3.One, new("9aa3ab"), 3);
            P.Spots.Add(new(Zone.Barracks, P.At(P.Local(0, Curtain)), 150, 90, "The wall of Agea", "Gray steel from cliff to cliff, two hundred meters high, with twelve gates and doors for sorties halfway up. Only two cities on Mars can pay for one like it."));
            for (int i = 0; i < 260; i++) { var p = P.Local(P.Rand(-1500, 1500), Curtain + P.Rand(70, 900)); if (P.Bare(p) > 2 && Math.Abs(Axes(p).Side) > 30 && P.noise.At(p.X / 130, p.Y / 130) > .5f) Pine(p, P.Rand(.7f, 1.3f)); }
        }
        void Docks()
        {
            float u = DockAt - DockWide / 2; for (int row = 0; row < 2; row++) { u = DockAt - DockWide / 2; for (int i = 0; i < 5; i++) { bool dock = (i + row) % 2 == 0; float wide = row == 0 ? dock ? 220 : 160 : dock ? 220 : 160; if (row == 1) wide = dock ? 220 : 160; P.Put(dock ? "rock_dock" : "rock_barracks", P.Local(-West - 1, u + wide / 2), Face(P.Right), new Vector3(1, row == 0 ? 1 : dock ? .97f : 1.09f, 1), new Color("e2b9a0"), row == 0 ? 6 : 144); u += wide; if (u > DockAt + DockWide / 2 + 1) break; } }
            P.Spots.Add(new(Zone.Port, new(P.Local(-West, DockAt).X, 10, P.Local(-West, DockAt).Y), 330, 200, "Docks in the rock", "Ports, hangars, barracks and the factories of the city lie inside the walls of the canyon, where no bomb reaches them and no Gold has to look at them."));
            // Warships lie at the aprons.
            foreach (var (kind, x, y, u2, turn, size) in new[] { (ShipKind.Torchship, 84f, 52f, -432f, 0f, 210f), (ShipKind.Torchship, 92, 214, 250, .1f, 210), (ShipKind.Destroyer, 330, 330, 420, .25f, 430) }) { var q = P.Local(-West + x, DockAt + u2); P.Moored.Add((kind, new(q.X, y, q.Y), Face(P.Ahead) + turn, size)); }
            // Pines lean out of the wall wherever there is a ledge.
            for (int i = 0; i < 700; i++) { int e = P.Chance(.75f) ? -1 : 1; float up = P.Rand(-2600, 3000), h = P.Chance(.5f) ? P.Rand(30, 260) : P.Rand(260, 1000); if (e < 0 && Math.Abs(up - DockAt) < DockWide * .6f && h < 420) continue; Pine(P.Local(e * (Rock(e, up, h) + 3), up), P.Rand(.9f, 1.8f), h - 3); }
        }

        // ------------------------------------------------------------ rock and steel

        public override IEnumerable<Sheet> Sheets(bool low)
        {
            float[] rows = [-20, 8, 40, 80, 130, 190, 240, 266, 274, 284, 292, 330, 390, 470, 560, 660, 780, 920, 1080, 1250, 1400, 1500, 1570, 1640, 1710, 1770, 1900, 2060, 2260, 2480, 2700, 2920, 3140, 3340, 3500, 3580, 3660, 3740, 3810, 3960, 4180, 4420, 4680, 4940, 5200, 5450, 5700, 5840, 5980, 6120, 6260, High]; int step = low ? 2 : 1, n = low ? 150 : 300; if (low) rows = [.. rows.Where((_, i) => i % 2 == 0 || rows[i] is > 260 and < 295)];
            void Paint(ShaderMaterial m) { m.SetShaderParameter("lush", 1.05f); m.SetShaderParameter("moss", .62f); m.SetShaderParameter("strata", 1f); m.SetShaderParameter("snow_line", 5750f); m.SetShaderParameter("green", new Color("4d6b3c")); m.SetShaderParameter("rock", new Color("6f5146")); m.SetShaderParameter("soil", new Color("5f5140")); m.SetShaderParameter("dwellings", 1f); }
            foreach (int e in new[] { -1, 1 })
            {
                float U(int i) { float t = i / (n - 1f) * 2 - 1; return DockAt + MathF.Sign(t) * (1500 * Math.Abs(t) + 23000 * MathF.Pow(Math.Abs(t), 3)); }
                Vector3 At(int i, int j) { float up = U(i); if (j == rows.Length) { var q = P.Local(e * (Rock(e, up, High) + 5200), up); return new(q.X, High - 260 + 500 * P.noise.Ridges(up / 2600, e, 3), q.Y); } float h = rows[j]; if (h > 4000) h += 520 * (P.noise.Hills(up / 1900 + 3, e * 9, 4) - .5f) * Smooth(4000, High, h); var p = P.Local(e * Rock(e, up, rows[j]), up); return new(p.X, h, p.Y); }
                yield return new(CityPlan.Surface(n, rows.Length + 1, At, e < 0), "ground", Paint);
            }
        }
        public override void Shape(CityMesh m, bool low)
        {
            Vector3 V(float x, float y, float up) { var p = P.Local(x, up); return new(p.X, y, p.Y); }
            // The road to the gate, and bars of durosteel where the river goes under the wall.
            m.Mark = new(.75f, .5f, 0, 0); float a = R * 1.22f; for (float u = a; u < Curtain + 1500; u += 180) { float v = Math.Min(u + 180, Curtain + 1500); m.Quad(V(-9, 7.35f, u), V(9, 7.35f, u), V(9, 7.35f, v), V(-9, 7.35f, v), "concrete"); }
            float mid = River(Curtain); m.Mark = new(.8f, .4f, 0, 0); for (float x = mid - 190; x <= mid + 190; x += 7) m.Bar(V(x, -12, Curtain), V(x, 9, Curtain), 1.2f, 1.2f, "steel");
        }

        // ------------------------------------------------------------ life

        public override void People(CityPeople c, CityLife life)
        {
            c.Town(); Vector3 V(float x, float y, float up) { var p = P.Local(x, up); return new(p.X, y, p.Y); } Vector3[] Ring(float x, float y, float up, float r) => [.. Enumerable.Range(0, 64).Select(i => V(x + MathF.Sin(i * MathF.Tau / 64) * r, y, up - MathF.Cos(i * MathF.Tau / 64) * r))];
            // On the terraces of the Citadel, up its steps, and guards between the lions.
            const float s = 676; c.Walkway(Ring(0, 33.1f, s, 144), Zone.Palace, 16, 2, true); c.Walkway(Ring(0, 18.1f, s, 155), Zone.Palace, 8, 1, true); c.Gathering(V(0, 33.1f, s - 124), Zone.Palace, 60, 2, 12); foreach (float x in new[] { -24f, -8, 8, 24 }) c.Walkway([V(x, 7.1f, s - 206), V(x, 7.1f, s - 200), V(x, 33.1f, s - 136), V(x, 33.1f, s - 124)], Zone.Palace, 34, 5);
            c.Posts("Gray", [.. Enumerable.Range(0, 16).Select(i => (V((i % 2 * 2 - 1) * (35 - i / 2 * .1f), 7.1f + 26 * i / 16f, s - 200 + 64 * i / 16f), Face(-P.Ahead)))]); c.Posts("Obsidian", [.. new[] { -14f, 14 }.Select(x => (V(x, 33.1f, s - 134), Face(-P.Ahead)))]);
            // Ships between the city and the docks, and traffic on several levels around the high towers.
            for (int i = 0; i < 4; i++) { float u = DockAt - 380 + i * 240, y = i % 2 == 0 ? 40 : 186; c.Lane("shuttle", [V(-West + 26, y, u), V(-West + 90, y + 6, u), V(-West + 700, 190, u - 60), V(-2300, 330 + i * 26, 100 - i * 170), V(-900, 300, -200 - i * 200), V(-300, 250, -500 - i * 90), V(-900, 420, -760), V(-2600, 470 + i * 20, -300), V(-West + 800, 240, u + 140), V(-West + 120, y + 14, u + 30)], 900, 62, 9000, 1.6f, 4); }
            foreach (var (r, y, gap) in new[] { (640f, 190f, 90f), (800, 300, 120), (560, 440, 150) }) c.Lane("hover_car", [.. Ring(0, y, 60, r).Select((p, i) => p + new Vector3(0, 26 * MathF.Sin(i * .39f), 0))], gap, 34, 3000, 1.5f, 7); c.Lane("patrol_craft", Ring(0, 210, s, 236), 500, 30, 5000, 1.3f, 5, true); c.Lane("patrol_craft", [V(-West + 400, 260, 3000), V(0, 300, Curtain - 40), V(5200, 280, Curtain + 60), V(5200, 330, Curtain + 200), V(0, 340, Curtain + 160), V(-West + 400, 300, 3160)], 1500, 48, 9000, 1.6f, 6, true);
            foreach (float u in new[] { DockAt - 380 - 52, DockAt - 380 + 52, DockAt + 380 - 52, DockAt + 380 + 52, DockAt - 52, DockAt + 52 }) { c.Gathering(V(-West + 20, 24.2f, u), Zone.Port, 34, 2, 19); c.Walkway([V(-West - 50, 24.2f, u), V(-West + 30, 24.2f, u)], Zone.Port, 30, 14); }
            Lights(life);
        }
        void Lights(CityLife life)
        {
            var r = new Random(8); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); Vector3 V(float x, float y, float up) { var p = P.Local(x, up); return new(p.X, y, p.Y); }
            // By night the city lies in the dark canyon like a tray of jewels.
            foreach (var b in tall) if (P.Roofs.FirstOrDefault(o => o.At == b.Mid) is { Top: > 100 } roof) for (int i = 0; i < 9; i++) { float y = roof.Top * (i + 1) / 10, wide = 26 * (1 - .06f * i); life.Shine(new(b.Mid.X + F(-wide, wide), y, b.Mid.Y + F(-wide, wide)), 5, new Color[] { new("ffcf80"), new("7fd4ff"), new("ff7d6b"), new("9dffcf") }[i % 4] with { A = .1f }); }
            for (int i = 0; i < 70; i++) { float up = F(-1400, 2400), h = F(20, 420); if (Math.Abs(up - DockAt) > DockWide * .55f) life.Shine(V(-Rock(-1, up, h) + 4, h, up), 7, new(1, .74f, .4f, 0)); } for (int k = -14; k < 30; k++) life.Shine(V(k * Span, 214, Curtain), 11, new(.75f, .88f, 1, .05f));
        }

        // ------------------------------------------------------------ the match and the camera

        public override void State(CityState s, CityState.Facts f, CityLife life)
        {
            for (int i = 0; i < f.Forts * 14; i++) { int k = i % 28 - 13; s.Put("gun_tower", P.Local(k * Span + (i < 28 ? 0 : 120) + (k % 5 == 0 ? 60 : 0), Curtain), P.Ahead, Vector3.One * 1.5f, new Color("8b9096"), k % 5 == 0 ? 214 : 192); }
            if (f.War != null) for (int i = 0; i < 9; i++) { var p = P.Local(-2600 + i * 700, Curtain + 60 + i * 83 % 400); life.Smoke(P.At(p) + new Vector3(0, 4, 0), 22, 420, 26, new(.13f, .11f, .10f, .7f), 16, 0, .9f); life.Smoke(P.At(p), 12, 40, 3, new(.5f, .2f, .06f, .85f), 6, 1, .8f); }
        }
        public override IReadOnlyList<Stop> Stops()
        {
            bool Stone(Vector3 q) { var (side, up) = Axes(new(q.X, q.Z)); return side < 0 ? -side > Rock(-1, up, Math.Clamp(q.Y, 0, High)) - 14 : side > Rock(1, up, Math.Clamp(q.Y, 0, High)) - 14; }
            return
            [
                First with { Name = "The city", Text = "Down the avenue to the Citadel, between towers a kilometer high.", On = P.Local(0, 180), Reach = 1650, Widest = 4300, Far = 60000, Shade = 3200, Lift = 230, Solid = Stone },
                new("The Citadel", P.Local(0, 440), Look.ViewAz, 6, 330) { Text = "White spires laced with red, and the steps where triumphs end.", Reach = 700, Widest = 1500, Far = 60000, Shade = 1500, Lift = 105, Fov = 56, Solid = Stone },
                new("The docks in the rock", P.Local(-West + 250, DockAt - 10), Look.ViewAz - 68, 4, 620) { Text = "Hangars and barracks inside the wall of the canyon, four kilometers from the city.", Reach = 900, Widest = 1900, Far = 60000, Shade = 2000, Lift = 130, Solid = Stone },
                new("The great wall", P.Local(-60, Curtain - 30), Look.ViewAz + 214, 5, 760) { Text = "A curtain of steel from cliff to cliff, seen by those who come without an invitation.", Reach = 1500, Widest = 2400, Far = 60000, Shade = 3000, Lift = 120, Solid = Stone },
            ];
        }
        public override (string Name, string Text)? Tell(string model) => model switch
        {
            "kilotower_a" or "kilotower_b" or "kilotower_c" => ("Tower of the commercial district", "More than a kilometer from the street to the last lamp. The people at the top see the sun for an hour longer."),
            "agea_spire_a" or "agea_spire_b" or "agea_spire_c" => ("White spire", "Marble laced with red, in the manner of the Citadel."), "stone_lion" => ("Stone lion", "Children are lifted onto its paws for pictures. Children of the right Color."), "obelisk" => ("Obelisk", "One for every conqueror. There is room for more."),
            "steel_wall" or "steel_gate" => ("The wall of Agea", "Two hundred meters of gray steel. Knights fly out of the doors halfway up."), "rock_dock" => ("Dock in the rock", "Warships are mended in there, out of the reach of bombs."), "rock_barracks" => ("Barracks in the rock", "Six floors of Grays behind the stone."), "pine" => ("Pine", "They grow on the canyon floor and lean out of its walls."), "farm_field" => ("Farmland", "The canyon feeds its city."), _ => null,
        };
        public override bool Mute(string model) => model is "agea_citadel" || base.Mute(model);
    }
}
