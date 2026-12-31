using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public sealed partial class CityPlan
{
    /// <summary>
    /// The High City of Luna. Towers kilometers high stand in a floor of smog. Decks between them carry the quarters of the rich, the port and the garrison, each at its own height,
    /// with clouds, trams and air ladders between. Under the smog, where no sun has ever been, lies Lost City.
    /// </summary>
    sealed class Levels(CityPlan plan) : Layout(plan)
    {
        const float Smog = 440, Far = 3300;
        /// <summary>The decks: where they are, how wide, how high, and who lives there.</summary>
        static readonly (float X, float Y, float Size, float High, Zone Zone)[] decks = [(0, 0, 270, 1650, Zone.High), (-500, -260, 200, 1390, Zone.Middle), (500, -330, 190, 1290, Zone.Middle), (-330, -730, 150, 1130, Zone.Middle), (375, -770, 145, 1080, Zone.Low)];
        static readonly (float X, float Y)[] operas = [(-440, 270), (455, 300)];
        readonly List<(Vector2 At, string Piece, float Wide, float High)> towers = []; readonly List<(Vector3 A, Vector3 B)> ladders = [];
        Vector3 Hub => ladders.Count == 0 ? new(P.Centre.X, 760, P.Centre.Y) : (ladders[0].A + ladders[0].B) / 2;

        // ------------------------------------------------------------ the levels

        public override bool Ground => true; public override (float, float, float) Grid => (12, 1260, 16000);
        public override void Form() { foreach (var (x, y, s, h, _) in decks) P.Floor(P.Local(x, y), s, s, h, s > 180 ? 12 : 8); }
        public override float Land(Vector2 p) => 0;
        public override bool Inside(Vector2 p) => P.Plates.Any(k => k.Has(p, 6));
        public override Zone ZoneAt(Vector2 p) { int i = P.Plates.FindIndex(k => k.Has(p)); return i < 0 ? Zone.Low : i == 1 && p.DistanceTo(P.Plates[1].Mid) < 100 ? Zone.High : decks[i].Zone; }
        public override int RoomOf(Vector3 at) => at.Y < Smog - 10 ? 1 : 0;
        public override void Lay()
        {
            P.Anchors.Add((Zone.Plaza, P.Centre, 120)); P.Anchors.Add((Zone.Market, P.Local(decks[1].X + 90, decks[1].Y - 84), 120)); P.Seat = (100, 170); P.Lay();
            // The three lower decks each have one job, and no room for streets.
            bool Small(Vector2 p) => P.Plates.FindIndex(k => k.Has(p)) > 1; P.Blocks.RemoveAll(b => Small(b.Mid)); P.Streets.RemoveAll(s => Small(s.Line[s.Line.Length / 2])); foreach (var (deck, zone, y, wide, deep) in new[] { (2, Zone.Port, -76, 226, 128), (2, Zone.Middle, 74, 226, 118), (3, Zone.Barracks, -34, 196, 134), (3, Zone.Middle, 78, 150, 58), (4, Zone.Mine, -34, 186, 130), (4, Zone.Works, 76, 142, 56) }) P.Plot(zone, P.Local(decks[deck].X, decks[deck].Y + y), wide, deep, -P.Ahead);
            P.Complete();
            // Lost City: one long street at the bottom, straight below the first view.
            P.Streets.Add(new([P.Local(0, -1210), P.Local(0, -350)], 26)); for (int i = 0; i < 7; i++) foreach (int e in new[] { -1, 1 }) P.Plot(Zone.Low, P.Local(e * 55, -1140 + i * 115), 106, 66, P.Right * -e);
        }
        public override string? Role(Zone z, float edge) => z == Zone.High ? P.Chance(.07f) ? "high_tower" : P.Chance(.3f) ? "high_hall" : "high_house" : null;
        public override void Build()
        {
            Towers(); P.Build(); foreach (var (piece, l) in P.Things) if (piece is "cypress" || piece.StartsWith("tree")) l.RemoveAll(t => t.At.Y < 1); P.Rampart.Clear(); foreach (var k in P.Plates.Take(3)) for (int i = 0; i < k.Rim.Length; i++) { var a = k.Rim[i]; var d = (k.Rim[(i + 1) % k.Rim.Length] - a).Normalized(); var o = new Vector2(d.Y, -d.X); float len = a.DistanceTo(k.Rim[(i + 1) % k.Rim.Length]); for (float t = 12; t < len; t += 24) P.Rampart.Add((a + d * t - o * 7, o, false)); }
            LostCity(); P.Spots.Add(new(Zone.Plaza, P.At(P.Centre), 60, 20)); foreach (var (x, y) in operas) P.Spots.Add(new(Zone.Palace, new(P.Local(x, y).X, 1650, P.Local(x, y).Y), 66, 84, "Opera", "White petals around a hall of gold, on top of a tower of its own. The people who built it live one kilometer lower and have not heard a note."));
            P.Spots.Add(new(Zone.Low, P.At(P.Local(0, -700)), 90, 20, "Lost City", "Half a kilometer of tenements under a roof of smog. Reds and Browns are born down here, and many of them hold the sun for a rumor.")); var port = P.Plates[2].Mid; P.Moored.Add((ShipKind.Torchship, new(port.X + P.Right.X * 330, 1330, port.Y + P.Right.Y * 330), Face(P.Ahead) + .2f, 230));
        }

        // ------------------------------------------------------------ the towers

        /// <summary>The ways of the trams and the air traffic, which no tower blocks.</summary>
        Vector2 Way(int k, float t) { float a = t * MathF.Tau, r = new[] { 690f, 1180, 1800 }[k]; r *= 1 + .10f * MathF.Sin(a * 3 + k * 2) + .05f * MathF.Sin(a * 5 + k); return P.Local(MathF.Sin(a) * r, MathF.Cos(a) * r - 150); }
        void Towers()
        {
            var ways = Enumerable.Range(0, 3).SelectMany(k => Enumerable.Range(0, 180).Select(i => Way(k, i / 180f))).ToArray(); void Tower(Vector2 at, int kind, float wide, float top) { string piece = $"stack_tower_{"abc"[kind]}"; float high = (top - Smog) / CityParts.Size(piece).Y; towers.Add((at, piece, wide, high)); P.Put(piece, at, Face(-P.Ahead) + (kind == 2 ? 0 : P.rng.Next(4) * MathF.PI / 2), new Vector3(wide, high, wide), P.Wall(Zone.High), Smog); P.Roofs.Add((at, P.Ahead, 84 * wide, 84 * wide, top)); }
            // Each deck rests on the heads of towers, and each opera on one of its own.
            foreach (var (x, y, s, h, _) in decks) for (int i = 0; i < (s > 250 ? 5 : s > 180 ? 3 : 2); i++) { float a = i * MathF.Tau / (s > 250 ? 5 : s > 180 ? 3 : 2) + .6f; var at = P.Local(x + MathF.Sin(a) * s * .56f, y + MathF.Cos(a) * s * .56f); float high = (h - 24 - Smog) / 980; P.Put("stack_tower_a", at, Face(P.Ahead), new Vector3(.95f, high, .95f), P.Wall(Zone.High), Smog - 60 * high); }
            foreach (var (x, y) in operas) { var at = P.Local(x, y); float high = (1650 - Smog) / 1180; P.Put("stack_tower_b", at, Face(P.Ahead), new Vector3(1.2f, high, 1.2f), Look.HighWalls[0], Smog); P.Put("sky_opera", at, Face(-P.Ahead), 1, 1650); P.Roofs.Add((at, P.Ahead, 112, 112, 1735)); float d = at.DistanceTo(P.Centre); var u = (at - P.Centre) / d; var mid = P.Centre + u * ((264 + d - 58) / 2); P.Put("skyway", mid, Face(Side(u)), new Vector3((d - 58 - 264) / 200 + .06f, 1, 1), Colors.White, 1650.5f); }
            for (int i = 0; i < 9000 && towers.Count < 190; i++)
            {
                float r = Far * MathF.Sqrt(P.Rand()); var p = P.Centre + Vector2.FromAngle(P.Rand(0, MathF.Tau)) * r; var c = p - P.Centre; float side = Math.Abs(c.Dot(P.Right)), up = c.Dot(P.Ahead); if (up < 120 && side < 190 + Math.Max(0, -1300 - up) * .5f || up < -1500 && side < 700 || P.Plates.Any(k => k.Has(p, -58)) || operas.Any(o => P.Local(o.X, o.Y).DistanceTo(p) < 135) || P.Local(-500, 80).DistanceTo(p) < 170 || towers.Any(t => t.At.DistanceTo(p) < 128 + r * .035f) || ways.Any(w => w.DistanceSquaredTo(p) < 4900)) continue;
                int kind = P.rng.Next(3); float top = Mathf.Lerp(new[] { 1750f, 1950, 2350 }[kind], new[] { 1250f, 1500, 1800 }[kind], r / Far) * P.Rand(.82f, 1.1f); if (up < 0) top = Math.Min(top, 1250 + 500 * Smooth(300, 900, side) + up * -.05f); Tower(p, kind, P.Rand(.85f, 1.25f), top);
            }
            // Air ladders hang between towers that stand close to each other, the lowest ones first.
            var near = towers.Where(t => t.At.DistanceTo(P.Centre) < 1500).ToList(); var pairs = (from i in Enumerable.Range(0, near.Count) from j in Enumerable.Range(i + 1, near.Count - i - 1) let d = near[i].At.DistanceTo(near[j].At) where d < 300 select (A: near[i], B: near[j], Dist: d)).OrderBy(p => ((p.A.At + p.B.At) / 2).DistanceTo(P.Local(-330, -330)) + p.Dist * .5f).Take(26).ToList();
            foreach (var ((a, _, wa, ha), (b, _, wb, hb), _) in pairs) { var u = (b - a).Normalized(); float y = ladders.Count < 6 ? 700 + ladders.Count * 37 : P.Rand(620, 1280); var from = a + u * 38 * wa; var to = b - u * 38 * wb; ladders.Add((new(from.X, y, from.Y), new(to.X, y + P.Rand(-26, 26), to.Y))); }
            // News on the walls of the middle levels.
            foreach (var t in towers.Where(t => t.Piece == "stack_tower_c").OrderBy(t => t.At.DistanceTo(P.Local(0, -500))).Take(9)) { var at = t.At - P.Ahead * (92 * .748f * .5f * t.Wide + 1.6f); P.Boards.Add(new(new(at.X, Smog + 1400 * .43f * t.High, at.Y), Face(-P.Ahead), 48 * t.Wide, 24 * t.Wide)); }
        }
        /// <summary>The city goes on in every direction, as far as anybody can see.</summary>
        public override void Spread() { for (int i = 0; i < 420; i++) { float r = P.Rand(3400, 13000); var p = P.Centre + Vector2.FromAngle(P.Rand(0, MathF.Tau)) * r; int k = P.rng.Next(4); float s = P.Rand(1.2f, 2.1f); P.Put(k == 3 ? "kilotower_c" : $"stack_tower_{"abc"[k]}", p, P.rng.Next(4) * MathF.PI / 2, new Vector3(s, P.Rand(.7f, 1.35f), s), P.Wall(Zone.High), Smog - 60); } }

        // ------------------------------------------------------------ Lost City

        public override bool Fill(Block b)
        {
            if (b.Zone != Zone.Low || P.Y(b.Mid) > 1) return false; (b.Green, b.Paved) = (0, .55f); var front = ((P.Local(0, 0) - b.Mid).Dot(P.Right) > 0 ? 1 : -1) * P.Right; var side = Side(front);
            for (int i = 0; i < 2; i++) P.Solid($"slum_wall_{"abc"[P.rng.Next(3)]}", b.Mid + front * 19 + side * (i * 54 - 27), front, Vector3.One, Slum()); for (int i = 0; i < 2; i++) P.Solid($"slum_wall_{"abc"[P.rng.Next(3)]}", b.Mid - front * P.Rand(12, 22) + side * (i * 56 - 28), front, new Vector3(1.05f, P.Rand(1, 1.2f), 1), Slum()); return true;
        }
        Color Slum() => P.Pick(new Color[] { new("8a6a56"), new("6f625c"), new("7d5a48"), new("5f6a70"), new("8d7a5c") });
        void LostCity()
        {
            P.Solid("lost_tavern", P.Local(0, -330), -P.Ahead, 1, new Color("7a5c52")); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { P.Solid($"slum_wall_{"abc"[i]}", P.Local(e * (54 + i * 54), -326), -P.Ahead, 1, Slum()); P.Solid($"slum_wall_{"cab"[i]}", P.Local(e * (27 + i * 54), -1226), P.Ahead, 1, Slum()); }
            Color[] cloth = [new("d9d2c0"), new("b5402f"), new("4f7a8c"), new("d9a441"), new("7c5a86"), new("8fa08a"), new("c9c4be")]; for (int i = 0; i < 120; i++) { float y = 13 + 150 * MathF.Pow(P.Rand(), 1.4f); P.Put("wash_line", P.Local(0, P.Rand(-1190, -365)), Face(P.Ahead) + P.Rand(-.12f, .12f), new Vector3(1.12f, 1.1f, 1), P.Pick(cloth), y); }
            for (int i = 0; i < 260; i++) { int e = P.Chance(.5f) ? -1 : 1; var p = P.Local(e * P.Rand(13.5f, 20), P.Rand(-1190, -360)); if (P.Chance(.24f)) P.Put(CityParts.Any("clutter", P.rng), p, Face(P.Ahead), P.Rand(.16f, .3f), 0); else if (P.Chance(.3f)) P.Put("rock_b", p, P.Rand(0, 6), new Vector3(.4f, P.Rand(.15f, .35f), .4f), new Color("4a4038"), 0); else P.Put("crate", p, P.Rand(0, 6), new Vector3(P.Rand(.4f, .9f), P.Rand(.3f, .9f), P.Rand(.3f, .6f)), new Color("5f4636").Lerp(new("77706a"), P.Rand()), 0); }
            for (int i = 0; i < 42; i++) { int e = i % 2 * 2 - 1; var p = P.Local(e * 16.5f, -1180 + i * 19.5f); P.Put("long_table", p, Face(P.Ahead) + P.Rand(-.2f, .2f), .9f, 0); if (i % 3 == 0) P.Put("arcade", P.Local(e * 17.5f, -1171 + i * 19.5f), Face(P.Right * -e), new Vector3(.42f, .42f, .3f), P.Pick(cloth), 0); }
        }

        // ------------------------------------------------------------ smog, clouds, ropes and rails

        public override IEnumerable<Sheet> Sheets(bool low)
        {
            Sheet Layer(float y, float reach, float cover, float thick, string stain, Color below, float grain, float drift, int room) => new(CityPlan.Surface(5, 5, (i, j) => new((i - 2) * reach / 2, y, (j - 2) * reach / 2)), "haze", m => { foreach (var (k, v) in new (string, Variant)[] { ("cover", cover), ("thick", thick), ("stain", new Color(stain)), ("below", below), ("grain", grain), ("drift", drift), ("reach", new Vector4(0, 0, -100, reach)) }) m.SetShaderParameter(k, v); }, false, room);
            yield return Layer(Smog, 15000, .97f, .97f, "6e5c50", new Color(.30f, .23f, .17f), 5200, 3, 0); if (!low) yield return Layer(Smog + 60, 9000, .5f, .55f, "7d6c62", new Color(.14f, .10f, .08f), 3100, 7, 0);
            foreach (var (y, cover, thick) in low ? new[] { (985f, .50f, .72f) } : [(940f, .44f, .5f), (990, .50f, .7f), (1045, .42f, .45f)]) yield return Layer(y, 11000, cover, thick, "ffffff", new Color(.10f, .08f, .07f), 3900, 9, 0);
            yield return Layer(330, 2600, .96f, .97f, "4a382c", new Color(.20f, .09f, .05f), 700, 3, 1); yield return Layer(210, 2600, .46f, .6f, "4a382c", new Color(.16f, .06f, .05f), 420, 5, 1);
        }
        public override void Shape(CityMesh m, bool low)
        {
            Vector3 V(Vector2 p, float y) => new(p.X, y, p.Y); var r = new Random(6); float F(float a, float b) => a + (float)r.NextDouble() * (b - a);
            // An air ladder is two ropes with a rung every arm's length. Nobody climbs here: people pull themselves along and float.
            foreach (var (a, b) in ladders)
            {
                float len = a.DistanceTo(b); var s = (b - a).Cross(Vector3.Up).Normalized() * 1.5f; int n = (int)(len / (low ? 7 : 3.2f)); m.Mark = new(.9f, .3f, 0, 0); foreach (int e in new[] { -1, 1 }) m.Bar(a + s * e, b + s * e, .28f, .28f, "steel"); for (int i = 1; i < n; i++) { var p = a.Lerp(b, i / (float)n); m.Bar(p - s, p + s, .22f, .22f, "gold"); }
                m.Mark = new(1, 0, .9f, 0); for (int i = 0; i <= n; i += 7) { var p = a.Lerp(b, i / (float)n); foreach (int e in new[] { -1, 1 }) m.Bar(p + s * e * 1.1f, p + s * e * 1.1f + new Vector3(0, .8f, 0), .4f, .4f, "lampcool"); } foreach (var p in new[] { a, b }) { m.Mark = new(.9f, .4f, 0, 0); m.Box(p - new Vector3(0, 2.4f, 0), new(9, .8f, 9), new(b.X - a.X, b.Z - a.Z), "steel", "concrete", true); }
            }
            // The rails of the trams wind through the city on two levels.
            for (int k = 0; k < 2; k++) { int n = low ? 90 : 180; for (int i = 0; i < n; i++) { var (p, q) = (Rail(k, i / (float)n), Rail(k, (i + 1f) / n)); m.Mark = new(.9f, .4f, 0, 0); m.Bar(p - new Vector3(0, 1.4f, 0), q - new Vector3(0, 1.4f, 0), 5.4f, 1.6f, "steel"); m.Mark = new(1, 0, .8f, 0); var s = (q - p).Cross(Vector3.Up).Normalized() * 2.9f; foreach (int e in new[] { -1, 1 }) m.Bar(p + s * e - new Vector3(0, 1.4f, 0), q + s * e - new Vector3(0, 1.4f, 0), .3f, .3f, "lamp"); } }
            // Cables and dead pipes over the street of Lost City.
            for (int i = 0; i < (low ? 40 : 95); i++) { float up = F(-1190, -365), y = F(10, 190), sag = F(1, 9), w = F(.10f, .5f); var a = P.Local(-21, up); var b = P.Local(21, up + F(-30, 30)); Vector3 last = default; m.Mark = new(.5f, .7f, 0, 0); for (int k = 0; k <= 6; k++) { float t = k / 6f; var c = V(a.Lerp(b, t), y - sag * 4 * t * (1 - t)); if (k > 0) m.Bar(last, c, w, w, "rust"); last = c; } }
            // Beacons along the roadway, red on one side and white on the other.
            for (int i = 0; i < 42; i++) foreach (int e in new[] { -1, 1 }) { var p = P.Local(e * 12.2f, -1190 + i * 20); m.Mark = new(.8f, .7f, 0, 0); m.Bar(V(p, 0), V(p, 3.4f), .3f, .3f, "rust"); m.Mark = new(1, 0, 1, 0); m.Bar(V(p, 3.4f), V(p, 4.1f), .6f, .6f, e < 0 ? "lampred" : "lampcool"); }
        }
        Vector3 Rail(int k, float t) { var p = Way(k, t); return new(p.X, (k == 0 ? 860 : 1120) + 46 * MathF.Sin(t * MathF.Tau * 2 + k), p.Y); }

        // ------------------------------------------------------------ life

        public override bool Trams => false;
        public override void People(CityPeople c, CityLife life)
        {
            c.Town(); Vector3 V(float x, float y, float up) { var p = P.Local(x, up); return new(p.X, y, p.Y); } var r = new Random(15); float F(float a, float b) => a + (float)r.NextDouble() * (b - a);
            // People like ants on the air ladders.
            string[] who = ["Copper", "Green", "Violet", "Orange", "Brown", "Gray", "Yellow", "Silver", "Orange"]; foreach (var (a, b) in ladders) { var line = new[] { a + new Vector3(0, .9f, 0), b + new Vector3(0, .9f, 0), a + new Vector3(0, .9f, 0) }; int path = life.Path([a + new Vector3(0, .9f, 0), a.Lerp(b, .5f) + new Vector3(0, .9f, 0), b + new Vector3(0, .9f, 0), b.Lerp(a, .5f) + new Vector3(0, .9f, 0)]), n = (int)(line[0].DistanceTo(line[1]) / 7); foreach (var g in Enumerable.Range(0, n).Select(i => (I: i, Who: c.Dress(who[r.Next(who.Length)], Zone.Middle))).GroupBy(x => x.Who.Figure)) life.Move(g.Key, path, [.. g.Select(x => new Mover((x.I + F(0, .7f)) / n, F(1.6f, 3.4f), x.Who.Paint, F(-.8f, .8f)) with { Stance = Stance.Flies })], CityLife.Part.People, 900); }
            for (int k = 0; k < 2; k++) { int j = k; c.Lane("tram", [.. Enumerable.Range(0, 180).Select(i => Rail(j, i / 180f))], k == 0 ? 520 : 700, 26, 5200, 1.5f); }
            foreach (var (k, y, gap, speed) in new[] { (0, 930f, 46f, 42f), (0, 700, 40, -36), (1, 1010, 60, 48), (1, 760, 48, -40), (2, 900, 70, 52), (1, 1420, 120, 50), (2, 1300, 130, -46) }) c.Lane(k == 2 ? "open_car" : "hover_car", [.. Enumerable.Range(0, 180).Select(i => { var p = Way(k, i / 180f); return new Vector3(p.X, y + 24 * MathF.Sin(i * .21f), p.Y); })], gap, speed, 4200, 1.7f, 9);
            c.Lane("patrol_craft", [.. Enumerable.Range(0, 48).Select(i => Hub + new Vector3(MathF.Cos(i * MathF.Tau / 48) * 54, 26 + 9 * MathF.Sin(i * .4f), MathF.Sin(i * MathF.Tau / 48) * 54))], 170, 11, 3000, 1.2f, 2, true); foreach (var (k, y) in new[] { (0, 1190f), (1, 1560) }) c.Lane("patrol_craft", [.. Enumerable.Range(0, 90).Select(i => { var p = Way(k, i / 90f); return new Vector3(p.X, y, p.Y); })], 900, 30, 5000, 1.5f, 8, true);
            foreach (var (x, y) in operas) { c.Gathering(V(x, 1659.05f, y - 50), Zone.High, 34, 3, 9); c.Walkway([.. Enumerable.Range(0, 48).Select(i => V(x + MathF.Sin(i * MathF.Tau / 48) * 56, 1655.05f, y - MathF.Cos(i * MathF.Tau / 48) * 56))], Zone.High, 18, 2, true); }
            // The street below: Reds and Browns, hawkers, fires in the garbage.
            foreach (int e in new[] { -1, 1 }) foreach (var (x, many) in new[] { (14.6f, 40f), (17.6f, 34) }) c.Walkway([V(e * x, .05f, -1190), V(e * x, .05f, -900), V(e * x, .05f, -600), V(e * x, .05f, -352)], Zone.Low, many, 1.1f); c.Walkway([V(-6, .05f, -360), V(5, .05f, -520), V(-5, .05f, -800), V(4, .05f, -1180)], Zone.Low, 16, 6); for (int i = 0; i < 16; i++) c.Gathering(V(i % 2 * 30 - 15, .05f, -1160 + i * 50), Zone.Low, 12, 1, 4);
            c.Gathering(V(0, .05f, -354), Zone.Low, 40, 1, 8); for (int i = 0; i < 12; i++) { var p = V((i % 2 * 2 - 1) * F(12.8f, 15), 0, -1170 + i * 71); life.Smoke(p + new Vector3(0, .4f, 0), .9f, 3.4f, 1.5f, new(.45f, .17f, .05f, .85f), 5, 1, .5f, r); life.Smoke(p + new Vector3(0, 2, 0), 2, 40, 9, new(.12f, .10f, .10f, .5f), 10, 0, .7f, r); life.Shine(p + new Vector3(0, 1.4f, 0), 6, new(1, .42f, .12f, .3f)); }
            for (int i = 0; i < 44; i++) life.Smoke(V(F(-19, 19), F(0, 6), F(-1190, -365)), F(1.4f, 3.4f), F(16, 50), F(12, 22), new(.5f, .42f, .40f, .22f), 8, 0, 1, r); Color[] neon = [new(1, .22f, .45f, .1f), new(.3f, .6f, 1, .1f), new(1, .5f, .15f, .1f), new(.55f, .3f, 1, .1f), new(.2f, 1, .7f, .05f)]; for (int i = 0; i < 150; i++) life.Shine(V((i % 2 * 2 - 1) * F(18, 21.5f), F(4, 90) * F(.3f, 1), F(-1190, -365)), F(3, 9), neon[i % 5] with { A = F(0, .5f) });
            for (int i = 0; i < 42; i++) foreach (int e in new[] { -1, 1 }) life.Shine(V(e * 12.2f, 3.8f, -1190 + i * 20), 2.6f, e < 0 ? new(1, .2f, .12f, .2f) : new(.6f, .8f, 1, 0));
            // Between the levels every tower has a million lamps.
            foreach (var t in towers.Where(t => t.At.DistanceTo(P.Centre) < 2200)) for (int i = 0; i < 6; i++) { float h = F(.05f, .55f), half = 40 * t.Wide; int side = r.Next(4); var o = P.Ahead.Rotated(side * MathF.PI / 2); var p = t.At + o * half + Side(o) * F(-half, half) * .8f; life.Shine(new(p.X, Smog + h * 1200 * t.High, p.Y), F(4, 9), neon[r.Next(5)] with { A = F(0, .3f) }); }
        }

        // ------------------------------------------------------------ the camera and the words

        public override IReadOnlyList<Stop> Stops()
        {
            var mid = Hub; float Air(Vector2 p) { float y = P.Y(p); return y > 1000 ? y : Smog + 30; } var night = Look with { Under = true, Drift = Drift.Rain, Zenith = new("241a16"), Horizon = new("5a3a2a"), NightSky = new("1a1210"), NightGlow = new("6e4028"), Lamp = new("ff9c62"), Stars = 0, Clouds = 0, Bodies = [], Sight = 1100 }; var line = ladders.Count == 0 ? P.Ahead : new Vector2(ladders[0].B.X - ladders[0].A.X, ladders[0].B.Z - ladders[0].A.Z).Normalized();
            return
            [
                First with { Name = "The High City", Text = "Decks and towers above the clouds. The higher the floor, the fewer the names on the doors.", On = P.Local(0, -380), Down = 9, Away = 1500, Reach = 1500, Widest = 3000, Far = 40000, Shade = 2600, Lift = 1010, Fov = 58, Floor = Air, Gap = Smog + 31 },
                new("The opera", P.Local(operas[0].X, operas[0].Y), Look.ViewAz + 16, 7, 250) { Text = "The highest deck, where the Golds hear music with the clouds at their feet.", Reach = 520, Widest = 900, Far = 40000, Shade = 1200, Lift = 20, Floor = p => p.DistanceTo(P.Local(operas[0].X, operas[0].Y)) < 60 ? 1660 : Air(p), Gap = Smog + 31 },
                new("Between the levels", new(mid.X, mid.Z), Mathf.RadToDeg(MathF.Atan2(line.X, -line.Y)) + 24, 6, 120) { Text = "Air ladders, trams and traffic, with clouds above and smog below. A sixth of the weight of Earth makes people brave.", Reach = 700, Widest = 700, Far = 30000, Shade = 1200, Lift = mid.Y - Smog - 24, Fov = 64, Floor = Air, Gap = Smog + 31 },
                new("Lost City", P.Local(0, -560), Look.ViewAz, 2, 62) { Text = "The bottom. It rains slowly down here, and nobody remembers why.", Reach = 440, Widest = 240, Far = 6000, Shade = 500, Lift = 9, Fov = 68, Room = 1, Look = night, Floor = _ => 0, Solid = q => { var d = new Vector2(q.X, q.Z) - P.Centre; return Math.Abs(d.Dot(P.Right)) > 15 || d.Dot(P.Ahead) is > -347 or < -1206; } },
            ];
        }
        public override (string Name, string Text)? Tell(string model) => model switch
        {
            "stack_tower_a" or "stack_tower_b" or "stack_tower_c" or "kilotower_c" => ("Tower of the High City", "Browns at the bottom, Coppers in the middle, Golds on the roof. The lifts do not stop everywhere for everybody."), "skyway" => ("Skyway", "A garden between two towers, for people who do not like to look down."),
            "slum_wall_a" or "slum_wall_b" or "slum_wall_c" => ("Tenements", "Rooms of one meter by three, rented by the shift."), "lost_tavern" => ("Tavern", "Fifteen open floors around one bar. The sign has flickered for thirty years, and by now it is the name of the place."), "wash_line" => ("Washing line", "Nothing ever dries down here, but people keep trying."), _ => null,
        };
        public override bool Mute(string model) => model is "sky_opera" || base.Mute(model);
    }
}
