using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Places without any ground: Phobos with its needles and its hollows, and the three great docks.</summary>
public sealed partial class CityPlan
{
    /// <summary>What all of them share: small decks for the life of the match, and steel around them.</summary>
    abstract class Station(CityPlan plan) : Place(plan)
    {
        public override bool Ground => false; public override bool Cars => false; public override bool Trams => false; public override bool Air => false;
        protected static readonly Color Black = new("4a4c52"), Gray = new("9da3aa"), Pale = new("e8e4da");
        /// <summary>One block in the middle of a deck, or a square with a ring of houses around it.</summary>
        protected void Quarter(int plate, Zone zone, float wide, float deep) { var k = P.Plates[plate]; P.Plot(zone, k.Mid, wide, deep, P.Centre == k.Mid ? -P.Ahead : P.Centre - k.Mid); }
        protected void Round(int plate, Zone zone, int count, float radius, float wide, float deep) { var k = P.Plates[plate]; for (int i = 0; i < count; i++) { var o = Vector2.FromAngle((i + .5f) * MathF.Tau / count + MathF.Atan2(P.Ahead.Y, P.Ahead.X)); P.Plot(zone, k.Mid + o * radius, wide, deep, -o); } }
        /// <summary>A street across a deck, for barricades and marches.</summary>
        protected void Way(int plate, float reach) { var k = P.Plates[plate]; P.Streets.Add(new([k.Mid - P.Right * reach, k.Mid - P.Right * reach * .4f], 20)); P.Streets.Add(new([k.Mid + P.Right * reach, k.Mid + P.Right * reach * .4f], 20)); }
        public override string? Role(Zone z, float edge) => z is Zone.Low or Zone.Works ? "station_module" : P.Chance(.5f) ? "station_module" : z == Zone.High ? "high_house" : "mid_house";
        protected Vector3[] Circle(Vector3 mid, Vector3 u, Vector3 v, float radius, float wave = 0) => [.. Enumerable.Range(0, 64).Select(i => { var (s, c) = MathF.SinCos(i * MathF.Tau / 64); return mid + (u * c + v * s) * radius * (1 + wave * MathF.Sin(3 * i * MathF.Tau / 64)); })];
        /// <summary>A line of ships there, a turn, and back beside it.</summary>
        protected Vector3[] Queue(Vector3 a, Vector3 b, Vector3 side) => [.. Enumerable.Range(0, 64).Select(i => { float t = i < 32 ? i / 31f : (63 - i) / 31f; return a.Lerp(b, t) + side * (i < 32 ? 1 : -1); })];
        /// <summary>The cold light of welders, and the red lamps of the steel.</summary>
        protected static void Sparks(CityLife life, Vector3 at, float size = 9) { life.Shine(at, size, new(.75f, .88f, 1, .95f)); life.Smoke(at, 1.2f, -14, 2.2f, new(1, .8f, .45f, .5f), 5, 1, 2.4f); }
        protected Stop Start => First with { On = P.Centre, Widest = R * 3, Reach = R * 1.3f, Far = 24000, Shade = 3000, Gap = -59 };
    }

    /// <summary>
    /// Phobos: a small moon in a shell of black metal that nobody sees any more, because towers stand out of it to all sides like needles from a cushion.
    /// Two rings of docks cross around it. Deep inside are the Hollows, where the poor live in cages without weight.
    /// </summary>
    sealed class Phobos(CityPlan plan) : Station(plan)
    {
        const float Wide = 640, High = 560, Deep = -9000; readonly List<(Vector3 A, Vector3 B)> ropes = []; readonly List<(Vector3 At, float Yaw)> edges = []; readonly List<Vector3> lamps = [];
        /// <summary>The height of the shell over a place, 0 at its top.</summary>
        static float Shell(float d) => d < Wide ? High * (MathF.Sqrt(1 - d * d / (Wide * Wide)) - 1) : -1e4f;
        static readonly Vector3 Core = new(0, -High, 0);

        public override void Form()
        {
            P.Centre = Vector2.Zero; P.Floor(default, 150, 150, 26, 12);
            for (int i = 0; i < 6; i++) { var o = Vector2.FromAngle((i + .5f) * MathF.Tau / 6 + MathF.Atan2(P.Ahead.Y, P.Ahead.X)); P.Floor(o * 292, 98, 98, 2, 8); P.Bridge(0, i + 1); }
            for (int i = 0; i < 5; i++) { var o = Vector2.FromAngle(i * MathF.Tau / 5 + .35f); P.Floor(o * 452, 60, 60, -118, 6); }
        }
        public override Zone ZoneAt(Vector2 p) => Zone.Middle;
        public override void Lay()
        {
            Quarter(0, Zone.Plaza, 84, 84); Round(0, Zone.High, 8, 103, 54, 40); for (int i = 0; i < 6; i++) Quarter(i + 1, new[] { Zone.Port, Zone.Palace, Zone.Mine, Zone.Middle, Zone.Market, Zone.Barracks }[i], 128, 112); for (int i = 0; i < 5; i++) Quarter(i + 7, Zone.Low, 74, 60); Way(0, 140); Way(4, 90);
        }
        public override void Build()
        {
            P.Build(); bool Busy(Vector3 n) { var p = new Vector2(n.X * Wide, n.Z * Wide); return n.Y > -.15f && P.Plates.Any(k => p.DistanceTo(k.Mid) < k.Reach + 26); }
            // Needles all over the shell: a golden angle spreads them evenly over a ball.
            const int n = 210; for (int i = 0; i < n; i++)
            {
                float y = 1 - 2 * (i + .5f) / n, a = i * 2.39996f, w = MathF.Sqrt(1 - y * y); var o = new Vector3(MathF.Cos(a) * w, y, MathF.Sin(a) * w); if (Busy(o)) continue; var at = Core + o * new Vector3(Wide, High, Wide) * .985f; var up = (o / new Vector3(Wide, High, Wide)).Normalized(); float q = P.Rand();
                string piece = q < .22f ? "needle_a" : q < .30f ? "needle_b" : q < .62f ? "needle_c" : q < .96f ? "needle_d" : "needle_guard"; P.Hang(piece, at, Upward(up, P.Rand(0, 6)), piece == "needle_b" ? P.Rand(.45f, .7f) : P.Rand(.55f, 1.15f), P.Pick(piece == "needle_d" ? Look.LowWalls : Look.MiddleWalls));
            }
            // The tallest of them all, with a silver crescent at its tip, and the ugly one of the soldiers.
            var great = (Out * .62f + new Vector3(0, .66f, 0) + Fore * .42f).Normalized(); P.Hang("needle_b", Core + great * new Vector3(Wide, High, Wide), Upward((great / new Vector3(Wide, High, Wide)).Normalized()), 1.35f, Look.HighWalls[0]);
            var guard = (-Out * .82f + new Vector3(0, .50f, 0) - Fore * .25f).Normalized(); P.Hang("needle_guard", Core + guard * new Vector3(Wide, High, Wide), Upward((guard / new Vector3(Wide, High, Wide)).Normalized()), 1.25f, Black.Lightened(.3f));
            // Between them the shell is crowded with lower blocks.
            for (int i = 0; i < 760; i++) { float y = P.Rand(-1, 1), a = P.Rand(0, 6.283f), w = MathF.Sqrt(1 - y * y); var o = new Vector3(MathF.Cos(a) * w, y, MathF.Sin(a) * w); if (Busy(o)) continue; P.Hang(P.Pick(new[] { "tower_b", "tower_e", "block_c", "block_d", "refinery", "stacks", "tenement_a", "station_module", "containers" }), Core + o * new Vector3(Wide, High, Wide) * .99f, Upward((o / new Vector3(Wide, High, Wide)).Normalized(), P.Rand(0, 6)), P.Rand(.7f, 1.3f), P.Pick(Look.LowWalls)); }
            // Two rings of docks at right angles, held by spokes, with arms where the ships lie.
            var tilt = Fore * .80f + Out * .60f; foreach (var (u, v, r, part) in new[] { (Out, Fore, 1240f, 0), (tilt.Normalized(), Vector3.Up, 1390f, 1) })
            {
                P.Hoop(Core, u, v, r, 60, 2.2f, Black); P.Hoop(Core, u, v, r - 34, 44, 1.2f, Gray); for (int i = 0; i < 4; i++) { var o = Dir(u, v, i * MathF.PI / 2 + .6f); P.Beam(Core + o * (Wide * .95f), Core + o * r, 1.5f, Black); }
                for (int i = 0; i < 26; i++) { float a = i * MathF.Tau / 26 + .1f; var o = Dir(u, v, a); var flat = u.Cross(v); P.Hang("dock_arm", Core + o * r, Lengthwise(i % 2 == 0 ? o : (o * .3f + flat * (i % 4 - 2)).Normalized(), flat), 1.15f, Black.Lightened(.25f)); if (i % 3 == 0) P.Hang("dock_pod", Core + o * (r + 16), Upward(o), 1.2f, Black.Lightened(.3f)); }
                for (int i = 0; i < 5; i++) { var o = Dir(u, v, i * 1.257f + .35f + part * .5f); var way = Dir(u, v, i * 1.257f + .35f + part * .5f + MathF.PI / 2); var at = Core + o * (r + 95); P.Moored.Add((i switch { 0 or 3 => ShipKind.Hauler, 2 => ShipKind.Destroyer, _ => ShipKind.Torchship }, at, Face(new(way.X, way.Z)), i == 2 ? 330 : 210)); }
            }
            Hollow(); P.Spots.Add(new(Zone.Low, new(0, Deep, 0), 60, 40, "The Hollows", "The poor of Phobos live in here, in cages on endless ropes. Nothing has any weight, so nobody ever has to climb the stairs."));
            static Vector3 Dir(Vector3 u, Vector3 v, float a) => u * MathF.Cos(a) + v * MathF.Sin(a);
        }
        public override (string Name, string Text)? Tell(string model) => model switch
        {
            "needle_a" => ("Needle", "The rich of Phobos live behind these windows. From up here the poor cannot be seen at all."), "needle_b" => ("Twin spiral", "Two towers of glass wound around each other, with a silver crescent at the tip."), "needle_c" => ("Needle", "Offices and apartments. Trams stop at every ring."),
            "needle_d" => ("Workers' tower", "Every family that could pay for steel has added a box of its own."), "needle_guard" => ("Garrison spire", "The soldiers of the moon sleep here, behind docks and guns."), "dock_arm" => ("Dock arm", "Helium-3 goes out, and everything else comes in."), _ => base.Tell(model),
        };

        // ---- the Hollows

        /// <summary>How far a point is from the cages, measured in the open space between them. Less than nothing is inside them. Two streets cross in a round square.</summary>
        float Free(Vector3 q) { float a = q.Dot(Fore), x = q.Dot(Out), y = q.Y - Deep, wave = 7 * MathF.Sin(a * .021f); return Math.Max(Math.Max(Math.Min(Math.Min(27 - Math.Abs(x + wave), 31 - Math.Abs(y)), 290 - Math.Abs(a - 60)), Math.Min(Math.Min(20 - Math.Abs(a - 150), 26 - Math.Abs(y + 8)), 175 - Math.Abs(x))), 84 - new Vector3(x, y * 1.15f, a - 150).Length()); }
        void Hollow()
        {
            const float step = 15.6f; var mid = new Vector3(0, Deep, 0); for (int i = -14; i <= 14; i++) for (int j = -7; j <= 7; j++) for (int k = -17; k <= 25; k++)
            {
                var q = mid + (Out * i + Vector3.Up * j + Fore * k) * step + new Vector3(P.Rand(-2, 2), P.Rand(-2, 2), P.Rand(-2, 2)); float free = Free(q); if (free is > -7 or < -40 || P.Chance(.07f)) continue;
                var turn = new Basis(Vector3.Up, P.rng.Next(4) * MathF.PI / 2 + Face(P.Ahead)) * new Basis(Vector3.Right, P.rng.Next(4) * MathF.PI / 2); P.Hang(P.Pick(new[] { "cages_a", "cages_b", "cages_c" }), q, turn, 1.04f, P.Pick(Look.LowWalls)); if (free > -20 && P.Chance(.35f)) lamps.Add(q + (Free(q + Out * 8) > free ? Out : Free(q - Out * 8) > free ? -Out : Free(q + Vector3.Up * 8) > free ? Vector3.Up : Vector3.Down) * 8.5f);
                if (free > -10) { bool right = Free(q + Out * 8) > free + 4, left = Free(q - Out * 8) > free + 4; if (right || left) for (int e = 0; e < 2; e++) edges.Add((q + Out * (right ? 7.6f : -7.6f) + Fore * P.Rand(-6, 6) + new Vector3(0, P.rng.Next(-1, 2) * 3.7f - .1f, 0), Face(right ? P.Right : -P.Right))); }
            }
            for (int i = 0; i < 90; i++) { float a = P.Rand(-240, 360); if (Math.Abs(a - 150) < 80) continue; float y = P.Rand(-25, 25); var o = mid + Fore * a + Vector3.Up * y; ropes.Add(i % 3 == 0 ? (o - Out * 30, o + Out * 30 + Vector3.Up * P.Rand(-9, 9)) : (o + Out * P.Rand(-20, 20) - Fore * 40, o + Out * P.Rand(-20, 20) + Fore * 40 + Vector3.Up * P.Rand(-8, 8))); }
            for (int i = 0; i < 26; i++) { var o = Vector2.FromAngle(i * 2.4f) * 62; ropes.Add((mid + Fore * 150 + Out * o.X + Vector3.Up * o.Y - Fore * P.Rand(20, 50), mid + Fore * 150 - Out * o.X * .3f + Vector3.Up * P.Rand(-50, 50) + Fore * P.Rand(20, 50))); }
            for (int i = 0; i < 16; i++) { float a = i * .9f; var at = i < 9 ? mid + Fore * (150 + 34 * MathF.Sin(a)) + Out * 40 * MathF.Cos(a * 1.7f) + Vector3.Up * (i * 9 - 40) : mid + Fore * (i * 34 - 480) + Out * (i % 2 * 26 - 13) + Vector3.Up * P.Rand(-20, 14); P.Hang("hang_market", at, new Basis(new Vector3(P.Rand(-1, 1), P.Rand(-1, 1), P.Rand(-1, 1)).Normalized(), P.Rand(0, 3)), P.Rand(.7f, 1.1f)); }
            // The great picture that hangs in the middle of the round square, one on each side.
            var hub = mid + Fore * 150; P.Boards.Add(new(hub - Fore * 6 + Vector3.Up * 4, Face(-P.Ahead), 64, 32)); P.Boards.Add(new(hub + Fore * 6 + Vector3.Up * 4, Face(P.Ahead), 64, 32));
        }
        public override void Shape(CityMesh m, bool low)
        {
            // The shell, plate by plate.
            const int rows = 26, cols = 52; Vector3 S(int i, int j) { float a = i * MathF.PI / rows, b = j * MathF.Tau / cols; var (s, c) = MathF.SinCos(a); return Core + new Vector3(MathF.Cos(b) * s * Wide, c * High, MathF.Sin(b) * s * Wide); }
            var r = new Random(4); string[] skin = ["armor", "armor", "armor", "armor", "panel", "armor", "vent"]; for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) { m.Mark = new((float)r.NextDouble() * .10f + .30f, .5f, 0, 0); m.Quad(S(i + 1, j + 1), S(i + 1, j), S(i, j), S(i, j + 1), skin[r.Next(skin.Length)]); }
            var ink = new Random(9); string[] signs = ["signs", "signs", "lampred", "signs", "signs"]; foreach (var (a, b) in ropes) { m.Mark = new(.8f, .5f, 0, 0); m.Bar(a, b, .16f, .16f, "rust"); }
            // Neon on the cages along both streets.
            for (int i = 0; i < 120; i++)
            {
                float a = -220 + i * 4.6f; int e = ink.Next(2) * 2 - 1; float y = (float)ink.NextDouble() * 50 - 25, w = 3 + (float)ink.NextDouble() * 6, h = 2 + (float)ink.NextDouble() * 5; if (Math.Abs(a - 150) < 70) continue; var q = new Vector3(0, Deep + y, 0) + Fore * a - Out * 7 * MathF.Sin(a * .021f); q += Out * e * 28.5f; if (e < 0) (w, h) = (w * .6f, h * 1.6f);
                var u = Fore * w / 2 * e; var v = new Vector3(0, h / 2, 0); m.Mark = new(1, 0, ink.Next(3) == 0 ? .8f : .2f, 0); m.Quad(q - u - v, q + u - v, q + u + v, q - u + v, signs[ink.Next(5)], new(w, h));
            }
        }
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) c.Around(b); foreach (var b in P.Bridges) c.Over(b); c.Fires(); c.Lamps();
            // Avenues of ships between the needles and around the rings.
            foreach (var (turn, r, gap, speed) in new[] { (.2f, 930f, 120f, 46f), (1.1f, 1010f, 150f, 58f), (-.7f, 1080f, 130f, 52f), (1.75f, 960f, 170f, 40f), (-1.3f, 1160f, 210f, 66f) }) c.Lane("shuttle", Circle(Core, (Out * MathF.Cos(turn) + Vector3.Up * MathF.Sin(turn)).Normalized(), Fore, r, .05f), gap, speed, 7000, 1.7f, 9);
            c.Lane("patrol_craft", Circle(new(0, 90, 0), Out, Fore, 380, .1f), 260, 34, 4000, 2, 4, true); c.Lane("yacht", Circle(Core + new Vector3(0, 260, 0), Out, Fore, 1560, .06f), 900, 38, 9000, 1.2f, 20);
            for (int i = 0; i < ropes.Count; i++) c.Rope(ropes[i].A, ropes[i].B, Zone.Low, 3 + i % 4); c.Seats([.. edges.Take(420)], Zone.Low); foreach (var at in lamps) life.Shine(at, 5, new(1, .62f, .28f, .55f));
            c.Lane("patrol_craft", [.. Queue(new Vector3(0, Deep - 14, 0) - Fore * 230, new Vector3(0, Deep - 10, 0) + Fore * 330, Out * 9)], 190, 6, 700, .8f);
        }
        public override int RoomOf(Vector3 at) => at.Y < Deep / 2 ? 1 : 0;
        public override IReadOnlyList<Stop> Stops() =>
        [
            Start with { Name = "Needles", Text = "Towers and docks on the outside of the moon", Az = Look.ViewAz, Down = 9, Away = 2250, Lift = -430, Widest = 3800, Reach = 560, Floor = Skin, Gap = -5000, Solid = q => { var o = (q - Core) / new Vector3(Wide, High, Wide); return o.LengthSquared() < 1.03f; } },
            new("Hollows", P.Local(0, -120), Look.ViewAz + 4, 3, 92)
            {
                Text = "The city of cages inside", Room = 1, Reach = 330, Widest = 210, Nearest = 5, Fov = 62, Far = 1400, Shade = 200, Floor = _ => Deep - 7, Solid = q => Free(q) < 2.5f,
                Look = Look with { Under = true, Sight = 380, Zenith = new("2c1a12"), Horizon = new("5a3420"), Lamp = new("ffab5a"), Soil = new("3a2a22"), Bodies = [] },
            },
        ];
        float Skin(Vector2 p) => Math.Max(P.Y(p) > -59 ? P.Y(p) : -1e4f, Shell(p.Length()));
    }

    /// <summary>The Flaminius Docks: one enormous wheel of open steel over Luna. Two endless lines of ships wait before it to be searched, and pass between its spokes.</summary>
    sealed class Flaminius(CityPlan plan) : Station(plan)
    {
        const float Rim = 540; Vector3 Hub => L(0, 250, .55f);
        public override void Form()
        {
            P.Centre = Vector2.Zero; P.Floor(L2(0, -.16f), 250, 92, 0, 4, 24); foreach (int e in new[] { -1, 1 }) { P.Floor(L2(e * .74f, .10f), 88, 88, 34, 8); P.Floor(L2(e * .78f, -.52f), 92, 92, -34, 8); } for (int i = 1; i < 5; i++) P.Bridge(0, i);
            Vector2 L2(float x, float y) => new Vector2(0, 0) + P.Right * x * R + P.Ahead * y * R;
        }
        public override void Lay()
        {
            var k = P.Plates[0].Mid; P.Plot(Zone.Plaza, k, 86, 86, -P.Ahead); foreach (int e in new[] { -1, 1 }) { P.Plot(Zone.Middle, k + P.Right * e * 92 + P.Ahead * 42, 70, 62, -P.Ahead); P.Plot(Zone.High, k + P.Right * e * 92 - P.Ahead * 42, 70, 62, -P.Ahead); P.Plot(e < 0 ? Zone.Palace : Zone.Middle, k + P.Right * e * 184, 82, 132, -P.Ahead); }
            Quarter(1, Zone.Barracks, 124, 108); Quarter(2, Zone.Port, 124, 108); Quarter(3, Zone.Market, 118, 104); Quarter(4, Zone.Mine, 124, 108); Way(0, 128);
        }
        public override void Build()
        {
            P.Build(); foreach (int e in new[] { -1, 1 }) { P.Hoop(Hub + Fore * e * 46, Out, Vector3.Up, Rim, 34, 1.7f, Gray); P.Hoop(Hub + Fore * e * 46, Out, Vector3.Up, Rim * .30f, 12, 1.2f, Gray); }
            P.Hoop(Hub, Out, Vector3.Up, Rim + 62, 40, 1.1f, Black); for (int i = 0; i < 34; i++) { float a = i * MathF.Tau / 34; var o = Out * MathF.Cos(a) + Vector3.Up * MathF.Sin(a); P.Beam(Hub + o * Rim - Fore * 46, Hub + o * Rim + Fore * 46, .8f, Black); if (i % 2 == 0) P.Beam(Hub + o * Rim, Hub + o * (Rim + 62), .7f, Black); }
            for (int i = 0; i < 10; i++) { float a = i * MathF.Tau / 10 + .16f; var o = Out * MathF.Cos(a) + Vector3.Up * MathF.Sin(a); P.Beam(Hub + o * Rim * .30f, Hub + o * Rim, 1.3f, Gray); P.Hang("dock_pod", Hub + o * Rim * .66f, Upward(o), 1.5f, Gray); P.Hang("dock_arm", Hub + o * (Rim + 58), Lengthwise(o, Fore), 1.4f, Gray); }
            P.Hang("needle_guard", Hub - Fore * 60, Upward(Fore), .62f, Gray); for (int i = 0; i < 6; i++) P.Hang("dock_pod", Hub + Out * 70 * MathF.Cos(i * 1.047f) + Vector3.Up * 70 * MathF.Sin(i * 1.047f), Upward(Vector3.Up), 1.6f, Pale);
            // Square gates along the lanes, where cranes take every ship apart that looks wrong.
            foreach (var (from, to) in Lanes()) for (int i = 0; i < 4; i++) { var at = from.Lerp(to, .30f + i * .10f); var v = Vector3.Up; for (int s = 0; s < 4; s++) { var (x, y) = s switch { 0 => (-1, -1), 1 => (1, -1), 2 => (1, 1), _ => (-1, 1) }; var (x2, y2) = s switch { 0 => (1, -1), 1 => (1, 1), 2 => (-1, 1), _ => (-1, -1) }; P.Beam(at + (Out * x + v * y) * 62, at + (Out * x2 + v * y2) * 62, .8f, i % 2 == 0 ? Black : Gray); } P.Hang("welder", at + v * 58, Upward(-v, i), 1.1f, Pale); }
            foreach (int e in new[] { -1, 1 }) P.Beam(L(e * .46f, -6, -.10f), Hub + new Vector3(0, -Rim, 0) + Out * e * 120, 1.2f, Gray);
            foreach (var (kind, x, y, z, turn, len) in new[] { (ShipKind.Destroyer, -1.55f, 120f, .2f, .5f, 330f), (ShipKind.Torchship, 1.5f, -60f, .5f, -.4f, 230f), (ShipKind.Hauler, 1.9f, 250f, 1.4f, .2f, 240f) }) P.Moored.Add((kind, L(x, y, z), Face(P.Ahead) + turn, len));
        }
        /// <summary>Two lines of ships that come from far away and go through the wheel.</summary>
        (Vector3 From, Vector3 To)[] Lanes() => [(Hub - Fore * 700 - Out * 760 + new Vector3(0, -110, 0), Hub + Fore * 5200 + Out * 900 + new Vector3(0, 700, 0)), (Hub - Fore * 660 + Out * 700 + new Vector3(0, 190, 0), Hub + Fore * 5200 - Out * 1500 + new Vector3(0, 1100, 0))];
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) c.Around(b); foreach (var b in P.Bridges) c.Over(b); c.Fires(); c.Lamps();
            foreach (var (from, to) in Lanes()) { foreach (var (piece, off, gap, size) in new[] { ("shuttle", 0f, 430f, 2.6f), ("yacht", 0f, 760f, 1.1f), ("hauler", 0f, 590f, 6f) }) c.Lane(piece, Line(from + Vector3.Up * off, to + Vector3.Up * off), gap, 9, 9000, size, 2, true); }
            c.Lane("patrol_craft", Circle(Hub, Out, Vector3.Up, Rim * .82f, .06f), 330, 40, 5000, 2.4f, 6, true);
        }
        /// <summary>A lane that runs one way. Its way back lies far outside of the picture.</summary>
        static Vector3[] Line(Vector3 from, Vector3 to) => [.. Enumerable.Range(0, 64).Select(i => i < 62 ? to.Lerp(from, i / 61f) : i == 62 ? from + new Vector3(0, -9000, 0) : to + new Vector3(0, -9000, 0))];
        public override IReadOnlyList<Stop> Stops() => [Start with { Az = Look.ViewAz, Down = 7, Away = 1080, Lift = 130 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "lattice" => ("Steel of the wheel", "Every ship that wants to go down to Luna has to pass here first."), "dock_pod" => ("Dock master", "Blues speak with the pilots from in here, one ship after the other, all day."), "welder" => ("Search arm", "An Orange crew steers it. What it opens is not always closed again."), _ => base.Tell(model) };
    }

    /// <summary>The Venusian Shipyards: hulls in long rows, each in three rings of white steel like a bird in a cage, over the bright clouds of Venus.</summary>
    sealed class VenusYards(CityPlan plan) : Station(plan)
    {
        IEnumerable<(Vector3 At, int I)> Berths() { for (int i = 0; i < 12; i++) yield return (L(i % 2 == 0 ? -.52f : .52f, 34 - i / 2 % 2 * 66, -.62f + i / 2 * .50f), i); }
        public override void Form() { P.Centre = Vector2.Zero; for (int i = 0; i < 5; i++) P.Floor(P.Ahead * (i * .44f - .62f) * R, 78, i == 1 ? 124 : 96, 0, 4, 22); for (int i = 0; i < 4; i++) { P.Bridges.Add((P.Plates[i].Mid + P.Ahead * (i == 1 ? 122 : 94), P.Plates[i + 1].Mid - P.Ahead * (i == 0 ? 122 : 94), 16, 0, 0)); P.Streets.Add(new([P.Plates[i].Mid + P.Ahead * (i == 1 ? 122 : 94), P.Plates[i + 1].Mid - P.Ahead * (i == 0 ? 122 : 94)], -20)); } }
        public override void Lay()
        {
            var k = P.Plates[1].Mid; P.Plot(Zone.Plaza, k, 72, 72, -P.Ahead); P.Plot(Zone.Palace, k + P.Ahead * 82, 116, 60, -P.Ahead); P.Plot(Zone.High, k - P.Ahead * 82, 116, 60, P.Ahead);
            foreach (var (i, z) in new[] { (0, Zone.Port), (2, Zone.Barracks), (3, Zone.Market), (4, Zone.Mine) }) P.Plot(z, P.Plates[i].Mid, 116, 146, -P.Ahead); P.Streets.Add(new([k + P.Right * 70 - P.Ahead * 44, k + P.Right * 70 + P.Ahead * 40], 20)); P.Streets.Add(new([k - P.Right * 70 - P.Ahead * 44, k - P.Right * 70 + P.Ahead * 40], 20));
        }
        public override void Build()
        {
            P.Build(); var white = Pale; foreach (var (at, i) in Berths())
            {
                int e = i % 2 * 2 - 1; bool small = i is 3 or 6 or 9; for (int k = -1; k <= 1; k++) { P.Hoop(at + Fore * k * 104, Out, Vector3.Up, 66, 9, .62f, k == 0 ? new Color("e0b25a") : white); P.Beam(at + Fore * k * 104 - Out * e * 66, at + Fore * k * 104 - Out * e * 252 + new Vector3(0, -at.Y - 8, 0) * (Math.Abs(at.Y) > 40 ? 0 : 1), .7f, white); }
                foreach (int s in new[] { -1, 1 }) P.Beam(at - Fore * 120 + (Out * s * .8f + Vector3.Up * .6f) * 66, at + Fore * 120 + (Out * s * .8f + Vector3.Up * .6f) * 66, .5f, white);
                if (small) foreach (int s in new[] { -1, 0, 1 }) P.Hang("yacht", at + Fore * s * 88, new Basis(Vector3.Up, Face(P.Ahead)), 1.5f, Colors.White); else P.Hang("hull_ribs", at, Lengthwise(-Fore), new Vector3(.94f, 1.25f, 1.25f) * (i % 4 == 1 ? .86f : 1), i % 3 == 0 ? new Color("e9dcc0") : new Color("b9c0c8"));
                for (int k = 0; k < 4; k++) { float a = k * 1.5f + i; var o = Out * MathF.Cos(a) + Vector3.Up * MathF.Sin(a); P.Hang("welder", at + o * 63 + Fore * (k * 52 - 78), Upward(-o, a * 3), .95f, white); }
            }
            // Two long spines carry all of them.
            foreach (int e in new[] { -1, 1 }) { P.Beam(L(e * .15f, -30, -1.0f), L(e * .15f, -30, 2.4f), 1.6f, white); P.Beam(L(e * .90f, 30, -.9f), L(e * .90f, 30, 2.4f), 1.1f, white); for (int i = 0; i < 6; i++) P.Hang("dock_pod", L(e * .90f, 44, -.6f + i * .5f), Basis.Identity, 1.1f, white); }
            for (int i = 0; i < 8; i++) P.Beam(L(-.15f, -30, -.9f + i * .42f), L(.15f, -30, -.9f + i * .42f), 1.1f, white); P.Moored.Add((ShipKind.Destroyer, L(-.1f, 330, 2.1f), Face(P.Right) + .3f, 420));
        }
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) c.Around(b); foreach (var b in P.Bridges) c.Over(b); c.Fires(); c.Lamps(); foreach (var (at, i) in Berths()) for (int k = 0; k < 3; k++) Sparks(life, at + Fore * (k * 66 - 60 + i * 5) + Out * (k - 1) * 20 + new Vector3(0, 24 - (k - 1) * (k - 1) * 12, 0));
            foreach (int e in new[] { -1, 1 }) c.Lane("shuttle", Queue(L(e * .30f, 60, -1.4f), L(e * .30f, 90, 3.6f), Out * 34), 260, 30, 6000, 1.5f, 6); c.Lane("yacht", Circle(L(0, 260, .8f), Out, Fore, 900, .1f), 900, 34, 8000, 1.3f, 10);
        }
        public override IReadOnlyList<Stop> Stops() => [Start with { Az = Look.ViewAz + 17, Down = 13, Away = 960, On = L(.02f, .18f), Lift = 10 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "hull_ribs" => ("Hull on the stocks", "It has ribs, a keel and a buyer. The plates come next."), "yacht" => ("Yacht", "Made to order, for somebody who will use it twice a year."), "lattice" => ("Cradle", "Rings of steel hold a hull still while it is built."), "welder" => ("Welding arm", "An Orange sits at the foot of it and steers the flame."), "dock_pod" => ("Dock master", "Every hoist and every welder is called from up here."), _ => base.Tell(model) };
    }

    /// <summary>The Ganymede Dockyards: a piece of the gray ring that runs around a whole moon, curving out of sight on both sides, with warships side by side in its slips.</summary>
    sealed class GanymedeYards(CityPlan plan) : Station(plan)
    {
        const float Bend = 3300; Vector2 Mid => P.Ahead * (Bend + 200);
        /// <summary>A place on the ring: meters along it, meters towards the camera, and height.</summary>
        Vector3 Ring(float along, float near, float up) { float a = along / Bend; var o = P.Right * MathF.Sin(a) - P.Ahead * MathF.Cos(a); var p = Mid + o * (Bend + near); return new(p.X, up, p.Y); }
        Vector2 Flat(float along, float near) { var q = Ring(along, near, 0); return new(q.X, q.Z); }
        public override void Form() { P.Centre = Vector2.Zero; for (int i = 0; i < 5; i++) { float s = (i - 2) * 236; var p = Flat(s, 116); P.Floor(p, i == 2 ? 104 : 92, i == 2 ? 104 : 92, i == 2 ? 6 : -4, 8); } for (int i = 0; i < 4; i++) P.Bridge(i, i + 1); }
        public override void Lay() { Quarter(2, Zone.Plaza, 70, 70); Round(2, Zone.Middle, 4, 72, 60, 36); Quarter(0, Zone.Mine, 126, 112); Quarter(1, Zone.Barracks, 126, 112); Quarter(3, Zone.Port, 126, 112); P.Plot(Zone.Market, P.Plates[4].Mid - P.Ahead * 34, 118, 58, -P.Ahead); P.Plot(Zone.Palace, P.Plates[4].Mid + P.Ahead * 34, 118, 58, -P.Ahead); Way(2, 100); }
        public override void Build()
        {
            P.Build(); var dull = new Color("8d939a"); const float half = 4600; const int n = 34; for (int i = -n; i < n; i++)
            {
                float a = i * half / n, b = (i + 1) * half / n; foreach (var (near, up) in new[] { (0f, 96f), (0f, -96f), (-150f, 96f), (-150f, -96f) }) P.Beam(Ring(a, near, up), Ring(b, near, up), 1.9f, dull); P.Beam(Ring(a, 0, -96), Ring(a, 0, 96), 1.4f, dull); P.Beam(Ring(a, -150, 96), Ring(a, 0, 96), 1.1f, dull); P.Beam(Ring(a, 0, i % 2 == 0 ? -96 : 96), Ring(b, 0, i % 2 == 0 ? 96 : -96), .9f, Black);
                if (i % 2 == 0) { P.Hang("dock_pod", Ring((a + b) / 2, 14, 112), Basis.Identity, 1.7f, dull); P.Hang("station_module", Ring((a + b) / 2, -70, 100), new Basis(Vector3.Up, Face(P.Ahead)), 1.6f, dull); }
            }
            // Warships lie across the ring above and below the decks, their bows to the open space.
            for (int i = 0; i < 9; i++) { float s = (i - 4) * 262 + (i % 2) * 30; bool great = i is 2 or 6; float len = great ? 640 : 330, up = i % 2 == 0 ? 205 : -150; var o = Ring(s, 1, 0) - Ring(s, 0, 0); P.Moored.Add((great ? ShipKind.Dreadnought : ShipKind.Destroyer, Ring(s, great ? 150 : 100, up), Face(new(-o.X, -o.Z)), len)); foreach (int e in new[] { -1, 1 }) { P.Hang("dock_arm", Ring(s + e * (great ? 118 : 62), 0, up - Math.Sign(up) * 40), Lengthwise(o), 1.5f, dull); P.Beam(Ring(s + e * (great ? 118 : 62), 4, Math.Sign(up) * 96), Ring(s + e * (great ? 118 : 62), 4, up + 30), 1, dull); P.Hang("welder", Ring(s + e * (great ? 104 : 54), 120, up + 20), Upward(-Tangent(s) * e, 1.5f), 1.3f, dull); } }
            for (int i = 0; i < 6; i++) { float s = 1500 + i * 330; foreach (int e in new[] { -1, 1 }) { P.Hang("hull_ribs", Ring(s * e, 170, i % 2 * 220 - 90), Lengthwise(Ring(s * e, 1, 0) - Ring(s * e, 0, 0)), 1.3f, dull); } }
        }
        Vector3 Tangent(float s) => (Ring(s + 1, 0, 0) - Ring(s, 0, 0)).Normalized();
        public override void Shape(CityMesh m, bool low) { for (int i = -34; i < 34; i++) { float a = i * 4600 / 34f, b = (i + 1) * 4600 / 34f; m.Mark = new(.8f, .4f, 0, 0); foreach (var (lo, hi, s) in new[] { (-84f, -30f, "panel"), (30f, 84f, "armor") }) m.Quad(Ring(b, -30, lo), Ring(a, -30, lo), Ring(a, -30, hi), Ring(b, -30, hi), i % 3 == 0 ? "strip" : s); m.Mark = new(1, 0, .5f, 0); m.Quad(Ring(b, -29, -27), Ring(a, -29, -27), Ring(a, -29, -25), Ring(b, -29, -25), "lampcool"); m.Quad(Ring(b, -29, 25), Ring(a, -29, 25), Ring(a, -29, 27), Ring(b, -29, 27), "lampcool"); } }
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) c.Around(b); foreach (var b in P.Bridges) c.Over(b); c.Fires(); c.Lamps(); for (int i = 0; i < 14; i++) Sparks(life, Ring((i - 7) * 190 + 60, 60 + i % 3 * 50, i % 2 * 330 - 130), 12);
            c.Lane("shuttle", [.. Enumerable.Range(0, 64).Select(i => Ring(((i < 32 ? i : 63 - i) - 15.5f) * 240, i < 32 ? 330 : 400, i < 32 ? 40 : 70))], 200, 44, 7000, 1.8f, 10); c.Lane("patrol_craft", [.. Enumerable.Range(0, 64).Select(i => Ring(((i < 32 ? i : 63 - i) - 15.5f) * 100, i < 32 ? 520 : 460, 150))], 420, 50, 6000, 2.4f, 8, true);
        }
        public override IReadOnlyList<Stop> Stops() => [Start with { Az = Look.ViewAz + 24, Down = 8, Away = 1250, On = L(.10f, .05f), Lift = 30, Widest = 2600 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "lattice" => ("The great ring", "It runs around the whole moon. A crew that starts to paint it never comes to the end."), "hull_ribs" => ("Warship on the stocks", "In a year it will have guns, a crew and a name."), "welder" => ("Welding arm", "An Orange sits at the foot of it and steers the flame."), "dock_pod" => ("Dock master", "Blues call the great ships in from here, slowly, meter by meter."), _ => base.Tell(model) };
    }
}
