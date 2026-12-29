using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The two stations of the Belt, on the long road between Mars and Jupiter.</summary>
public sealed partial class CityPlan
{
    /// <summary>A rock in space, never quite round. The same seed always gives the same one.</summary>
    static ArrayMesh Boulder(Vector3 mid, float size, int seed, bool low)
    {
        var n = new CityNoise(seed); int rows = low ? 16 : 48, cols = low ? 26 : 80; var r = new Random(seed); var form = new Vector3(1, .62f + .3f * r.NextSingle(), .7f + .3f * r.NextSingle()); var turn = Basis.FromEuler(new(r.NextSingle() * 3, r.NextSingle() * 6, r.NextSingle() * 3));
        var bites = Enumerable.Range(0, 26).Select(i => (At: new Vector3(r.NextSingle() - .5f, r.NextSingle() - .5f, r.NextSingle() - .5f).Normalized(), Wide: i < 3 ? .75f : .10f + .22f * r.NextSingle())).ToArray();
        return Surface(cols + 1, rows + 1, (i, j) =>
        {
            var (s, c) = MathF.SinCos(j * MathF.PI / rows); var (z, x) = MathF.SinCos(i % cols * MathF.Tau / cols); var o = new Vector3(x * s, c, z * s); float bump = .72f + .42f * n.Hills(o.X * 1.4f + 9, o.Y * 1.4f + o.Z * 1.1f + 9, 3) + .10f * n.Hills(o.X * 6 + 40, o.Y * 6 + o.Z * 5 + 40, 3);
            // Bites that something else has taken: a bowl with a rim around it.
            foreach (var (at, wide) in bites) { float d = o.DistanceTo(at) / wide; if (d < 1.5f) bump += wide * (d < 1 ? .34f * (d * d - .8f) : .068f * (1 - Smooth(1, 1.5f, d))); }
            return mid + turn * (o * form * bump * size);
        });
    }

    /// <summary>
    /// Hildas: a star of steel with six points, halfway to Jupiter. Haulers wait in a long line for its three berths while guns follow every one of them, and over all of it stands the mast that carries each word between the Core and the Rim.
    /// </summary>
    sealed class Hildas(CityPlan plan) : Station(plan)
    {
        const float Point = 640; const int Arms = 6;
        Vector2 Way2(int i) => Vector2.FromAngle(MathF.Atan2(P.Ahead.Y, P.Ahead.X) + i * MathF.Tau / Arms); Vector3 Dir(int i) => new(Way2(i).X, 0, Way2(i).Y);
        /// <summary>Berths are on three points of the star, guns on the other three.</summary>
        static bool Berth(int i) => i % 2 == 1; Vector2 Mast => Way2(0) * 330;
        public override void Form()
        {
            P.Centre = Vector2.Zero; P.Floor(default, 156, 156, 10, 12); for (int i = 0; i < Arms; i++) { P.Floor(Way2(i) * 330, 96, 96, 0, 8, 26); P.Bridge(0, i + 1); } for (int i = 0; i < Arms; i++) P.Floor((Way2(i) + Way2(i + 1)).Normalized() * 268, 56, 56, -58, 6);
        }
        public override Zone ZoneAt(Vector2 p) => Zone.Middle;
        public override void Lay()
        {
            Quarter(0, Zone.Plaza, 84, 84); Round(0, Zone.Middle, 8, 106, 56, 42); P.Blocks[1].Zone = P.Blocks[8].Zone = Zone.High; Zone[] arms = [Zone.Palace, Zone.Port, Zone.Mine, Zone.Market, Zone.Barracks, Zone.Port]; for (int i = 0; i < Arms; i++) Quarter(i + 1, arms[i], 124, 108); for (int i = 0; i < Arms; i++) Quarter(i + 7, Zone.Low, 70, 60); Way(0, 146); Way(5, 90);
        }
        public override bool Fill(Block b)
        {
            if (b.Zone != Zone.Palace) return false; b.Paved = .9f; P.Solid("relay_mast", b.Mid, -P.Ahead, .92f, Pale);
            Say(Zone.Palace, P.At(b.Mid), 56, 440, "The relay mast", "Every word between Luna and the Rim passes through these dishes. The Greens at the foot of it are paid well, and they sleep behind guards."); return true;
        }
        void Say(Zone z, Vector3 at, float radius, float high, string name, string text) => P.Spots.Add(new(z, at, radius, high, name, text));
        public override void Build()
        {
            P.Build(); for (int i = 0; i < Arms; i++)
            {
                var o = Dir(i); var s = new Vector3(-o.Z, 0, o.X); if (Berth(i)) { P.Hang("berth", o * (Point + 120) - new Vector3(0, 46, 0), new Basis(Vector3.Up, Face(Way2(i))), 1.35f, Gray); P.Moored.Add((i == 3 ? ShipKind.Torchship : ShipKind.Hauler, o * (Point + 110) + new Vector3(0, -8, 0), Face(Way2(i)), i == 3 ? 215 : 236)); }
                else { P.Hang("long_gun", o * (Point + 6) + new Vector3(0, -8, 0), new Basis(Vector3.Up, Face(Way2(i)) + .5f), 1.25f, Black.Lightened(.25f)); P.Hang("long_gun", o * (Point - 40) - new Vector3(0, 62, 0), new Basis(o, MathF.PI) * new Basis(Vector3.Up, Face(Way2(i)) - .7f), 1.05f, Black.Lightened(.2f)); }
                foreach (int e in new[] { -1, 1 }) { P.Beam(o * 470 + s * e * 44 - Vector3.Up * 30, (o * .55f + s * e * .835f) * 450 - Vector3.Up * 84, 1, Black); P.Hang("dock_pod", o * 505 + s * e * 46 - Vector3.Up * 22, Upward(Vector3.Up, i), 1, Gray); }
            }
            // Two hoops hold the points of the star together.
            P.Hoop(new(0, -34, 0), Out, Fore, 470, 48, 1.5f, Gray); P.Hoop(new(0, -92, 0), Out, Fore, 380, 40, 1.2f, Black);
            var line = Queue(); for (int i = 0; i < line.Count; i++) { var (at, way) = line[i]; P.Moored.Add((i % 4 == 2 ? ShipKind.Torchship : ShipKind.Hauler, at, Face(way), 190 + i * 37 % 60)); }
            P.Moored.Add((ShipKind.Destroyer, L(-1.75f, 260, .9f), Face(P.Ahead) + 1.9f, 330)); for (int i = 0; i < 170; i++) { var p = Vector2.FromAngle(P.Rand(0, 6.283f)) * R * P.Rand(3, 12); P.Hang("rock_a", new(p.X, P.Rand(-900, 900), p.Y), new Basis(new Vector3(P.Rand(-1, 1), P.Rand(-1, 1), P.Rand(.1f, 1)).Normalized(), P.Rand(0, 6)), P.Rand(4, 17), Look.Rock.Lightened(.2f)); }
            Say(Zone.Port, line[2].At, 150, 60, "The line", "Some of them have waited for nine days. The captain at the front has paid to be at the front.");
        }
        /// <summary>The haulers that wait: a long curve that ends before the first berth.</summary>
        List<(Vector3 At, Vector2 Way)> Queue()
        {
            Vector3 Q(float t) { float a = t * 1.05f; return Dir(5) * (1120 + t * 1500) + Fore * (-t * 260 + 210 * MathF.Sin(a * 2.2f)) + new Vector3(0, 30 + 260 * t + 60 * MathF.Sin(a * 3), 0); } return [.. Enumerable.Range(0, 11).Select(i => { var a = Q(i * .17f); var d = Q(i * .17f - .05f) - a; return (a, new Vector2(d.X, d.Z)); })];
        }
        static readonly (float X, float Y, float Z, float Size)[] rocks = [(1.35f, -230, 1.9f, 330), (-1.95f, -120, 1.6f, 260), (2.6f, 380, 2.7f, 240), (-.9f, -480, 2.6f, 380), (-2.7f, 260, .2f, 170), (.5f, 560, 3.6f, 200), (2.2f, -420, -.4f, 210)];
        public override void Shape(CityMesh m, bool low)
        {
            // The six points: long wedges of armor under the decks, with a line of light along each edge.
            for (int i = 0; i < Arms; i++)
            {
                var o = Dir(i); var s = new Vector3(-o.Z, 0, o.X); Vector3 C(float r, float wide, float y) => o * r + s * wide + Vector3.Up * y; const int n = 5; for (int k = 0; k < n; k++)
                {
                    float r0 = Mathf.Lerp(120, Point, k / (float)n), r1 = Mathf.Lerp(120, Point, (k + 1f) / n), w0 = Mathf.Lerp(78, 15, k / (float)n), w1 = Mathf.Lerp(78, 15, (k + 1f) / n), y0 = Mathf.Lerp(-88, -40, k / (float)n), y1 = Mathf.Lerp(-88, -40, (k + 1f) / n); string skin = k % 2 == 0 ? "armor" : "panel"; m.Mark = new(.8f, .4f, 0, 0);
                    m.Quad(C(r0, -w0, -27), C(r1, -w1, -27), C(r1, w1, -27), C(r0, w0, -27), "armor"); m.Quad(C(r0, w0, y0), C(r1, w1, y1), C(r1, -w1, y1), C(r0, -w0, y0), "armor"); m.Quad(C(r0, w0, -27), C(r1, w1, -27), C(r1, w1 * .8f, y1), C(r0, w0 * .8f, y0), skin); m.Quad(C(r1, -w1, -27), C(r0, -w0, -27), C(r0, -w0 * .8f, y0), C(r1, -w1 * .8f, y1), skin);
                    m.Mark = new(1, 0, .8f, 0); foreach (int e in new[] { -1, 1 }) m.Bar(C(r0, e * (w0 + .6f), -28), C(r1, e * (w1 + .6f), -28), .9f, .9f, Berth(i) ? "lamp" : "lampred");
                }
                m.Mark = new(.8f, .4f, 0, 0); m.Quad(C(Point, 15, -27), C(Point, -15, -27), C(Point, -12, -40), C(Point, 12, -40), "armor");
            }
            // A drum below the hub, where the reactor sits.
            m.Mark = new(.8f, .5f, 0, 0); m.Tube(new(0, -178, 0), 64, 118, 90, 24, "armor", "armor"); m.Tube(new(0, -268, 0), 20, 64, 90, 24, "panel"); m.Mark = new(1, 0, 1, 0); m.Tube(new(0, -136, 0), 94, 98, 5, 24, "lampcool");
        }
        public override IEnumerable<Sheet> Sheets(bool low) => rocks.Select((r, i) => new Sheet(Boulder(L(r.X, r.Y, r.Z), r.Size, i + 3, low), "ground", m => { m.SetShaderParameter("ceiling", 1f); m.SetShaderParameter("lush", 0f); m.SetShaderParameter("rock", new Color(i % 3 == 1 ? "6a5a4e" : "5c5a5a")); m.SetShaderParameter("soil", new Color("4c4846")); }));
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) c.Around(b); foreach (var b in P.Bridges) c.Over(b); c.Fires(); c.Lamps();
            // Tugs go along the line, and gunships pass without a word.
            var line = Queue(); c.Lane("shuttle", [.. Enumerable.Range(0, 64).Select(i => { float t = (i < 32 ? i : 63 - i) / 31f * (line.Count - 1.01f); int k = (int)t; return line[k].At.Lerp(line[k + 1].At, t - k) + new Vector3(0, i < 32 ? 62 : -56, 0) + Out * (i < 32 ? 26 : -26); })], 340, 34, 7000, 1.6f, 8, true);
            foreach (var (turn, r, gap, speed) in new[] { (.35f, 860f, 420f, 62f), (-.5f, 1010f, 520f, 74f), (.05f, 1190f, 700f, 88f) }) c.Lane("patrol_craft", Circle(new(0, 60, 0), (Out * MathF.Cos(turn) + Vector3.Up * MathF.Sin(turn)).Normalized(), Fore, r, .07f), gap, speed, 7000, 2.6f, 6, true);
            foreach (int i in new[] { 1, 3, 5 }) { var at = Dir(i) * (Point + 110); for (int k = -1; k <= 1; k++) Sparks(life, at + Dir(i) * k * 70 + new Vector3(0, 34, 0), 7); c.Lane("shuttle", Circle(at + new Vector3(0, 20, 0), Dir(i), new Vector3(-Dir(i).Z, 0, Dir(i).X), 150, .1f), 330, 14, 4000, 1.1f, 3); }
        }
        public override IReadOnlyList<Stop> Stops() =>
        [
            Start with { Name = "The star", Text = "Six points, three berths and the mast", Az = Look.ViewAz + 24, Down = 15, Away = 1560, Lift = 20, Widest = 3600 },
            new("Berths", Way2(5) * 640, Look.ViewAz + 38, 12, 560) { Text = "Where the long line ends", Reach = 700, Widest = 1700, Lift = 10, Shade = 2200, Floor = p => P.Y(p) > -59 ? P.Y(p) : -20 },
            new("Foot of the mast", Mast, Look.ViewAz - 24, 10, 210) { Text = "Every message to the Rim passes here", Reach = 420, Widest = 1200, Lift = 40, Shade = 1400 },
        ];
        public override (string Name, string Text)? Tell(string model) => model switch
        {
            "berth" => ("Berth", "Clamps, hoses, and a Copper with a list. A ship that is not on the list does not get water."), "long_gun" => ("Long gun", "It follows each ship until the ship is gone. Then it follows the next one."), "relay_mast" => ("Relay mast", "Whoever holds it can hear the Core and the Rim talk about each other."),
            "lattice" => ("Steel of the star", "It was built from the ribs of the ships that did not get any further."), "dock_pod" => ("Tug crew", "Oranges sleep here between two shifts, in their suits."), "rock_a" => ("Rock of the Belt", "The next one is farther away than it looks."), _ => base.Tell(model),
        };
    }

    /// <summary>
    /// Ceres: a dark little world with white fields of salt, and in it the war reserve of the whole Society. The tanks stand on steps of blue ice in a pit under a cage of steel, and most of them are deeper still, in halls that were melted out of the ice.
    /// </summary>
    sealed class Ceres(CityPlan plan) : Mars(plan)
    {
        const float Pit = 300, Step3 = 52, Deep = -3000, Long = 330, Wide = 74, Tall = 128; Vector2 Hole => L(0, .12f); Vector2 Salt => L(1.35f, 4.6f);
        public override (float Cell, float Core, float Reach) Grid => (8, R * 1.05f, 13000); public override bool Trams => false;
        public override void Form() { P.Form(); P.Centre = Vector2.Zero; }
        public override float Land(Vector2 p)
        {
            float d = p.DistanceTo(Hole), h = Mathf.Lerp(4, P.Land(p), Smooth(R * .92f, R * 1.35f, p.Length())); if (d < Pit + 6) { float s = (Pit - d) / 62, k = Math.Min(MathF.Floor(s) + Smooth(.0f, .16f, s - MathF.Floor(s)), 3); h = Math.Min(h, 4 - Step3 * Math.Max(0, k)); }
            // One lonely mountain that a slow mud of salt has built.
            float e = p.DistanceTo(Salt); return h + 1150 * MathF.Pow(Smooth(1900, 360, e), 1.2f) * (.86f + .3f * Ridges(p, 300, 4)) - 90 * Smooth(420, 120, e);
        }
        public override void Lay()
        {
            Arc(Hole, Pit + 40, -180, 180, 22); Arc(Hole, Pit + 176, -150, 150, 20); for (int i = 0; i < 12; i++) if (i != 6) P.Streets.Add(new([Turned(Hole, i * 30, Pit + 48), Turned(Hole, i * 30, Pit + (i is > 0 and < 11 ? 300 : 170))], 12)); P.Streets.Add(new([Turned(Hole, 180, Pit + 48), Turned(Hole, 180, Pit + 640)], 24));
            Zone[] first = [Zone.Works, Zone.Mine, Zone.Works, Zone.Barracks, Zone.Middle, Zone.Plaza, Zone.Market, Zone.Palace, Zone.Barracks, Zone.Works, Zone.Port, Zone.Works]; Belt(Hole, Pit + 108, 0, 360, 12, 150, 104, i => first[i]);
            Belt(Hole, Pit + 238, 30, 146, 8, 118, 92, i => i is 2 or 5 ? Zone.Works : Zone.Low); Belt(Hole, Pit + 238, -146, -30, 8, 118, 92, i => i is 1 ? Zone.Middle : i == 4 ? Zone.Works : Zone.Low);
        }
        public override bool Fill(Block b)
        {
            var f = (Hole - b.Mid).Normalized(); var s = Side(f); if (b.Zone is Zone.Low) { b.Paved = .3f; for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) P.Solid(j == 0 ? "gray_row_a" : "gray_row_b", b.Mid + s * ((j - .5f) * 50) + f * ((i - 1) * 27), f, new Vector3(1.15f, 1.3f, 1.1f), P.Pick(Look.LowWalls)); return true; }
            if (b.Zone == Zone.Middle) { b.Paved = .8f; P.Solid("ice_dome", b.Mid, f, 1.05f, P.Pick(Look.HighWalls)); return true; }
            if (b.Zone == Zone.Works) { b.Paved = .3f; int n = b.Wide > 130 ? 3 : 2; for (int i = 0; i < n; i++) P.Solid(i % 2 == 0 ? "sphere_tank" : "refinery", b.Mid + s * (i - (n - 1) / 2f) * 48, f, i % 2 == 0 ? 1.1f : .82f, P.Pick(Look.MiddleWalls)); return true; }
            if (b.Zone != Zone.Palace) return false; b.Paved = .9f; P.Solid("rock_barracks", b.Mid - f * 6, f, new Vector3(.74f, .62f, .74f), Look.MiddleWalls[0]); foreach (int e in new[] { -1, 1 }) P.Solid("fort_tower", b.Mid + s * e * 64 + f * 34, f, 1.25f, Look.MiddleWalls[1]);
            Say(Zone.Palace, b.Mid, 70, 90, "The keeper's fort", "The keeper of the reserve has one duty: to say no. The Sovereign alone can change it."); return true;
        }
        public override void Build()
        {
            P.Build(); foreach (var (count, radius, size, floor) in new[] { (16, 206f, .86f, 1), (11, 145f, .8f, 2), (6, 74f, .9f, 3) }) for (int i = 0; i < count; i++) { var at = Turned(Hole, (i + floor * .5f) * 360 / count, radius); P.Put("deep_tank", at, Face(Hole - at), Vector3.One * size, P.Pick(Look.HighWalls), 4 - Step3 * floor); P.Roofs.Add((at, P.Ahead, 42 * size, 42 * size, 4 - Step3 * floor + 80 * size)); }
            P.Put("deep_tank", Hole, Face(-P.Ahead), new Vector3(1.2f, 1.75f, 1.2f), Look.HighWalls[0], 4 - Step3 * 3); P.Roofs.Add((Hole, P.Ahead, 54, 54, 4 - Step3 * 3 + 140)); for (int i = 0; i < 24; i++) { var at = Turned(Hole, i * 15 + 7, Pit - 24); if (i % 4 != 0 && i is < 9 or > 13) P.Put(i % 3 == 0 ? "pipes" : "containers", at, Face(Hole - at), 1); }
            for (int k = 1; k <= 3; k++) for (int i = 0; i < 32 - k * 6; i++) { var at = Turned(Hole, i * 360f / (32 - k * 6) + 3, Pit - k * 62 + 14); P.Put("lamp", at, Face(Hole - at), 1.5f); }
            // The cage over the pit: ribs that meet in a ring, from which the cranes hang.
            var top = new Vector3(Hole.X, 150, Hole.Y); for (int i = 0; i < 12; i++) { var o = Turned(default, i * 30 + 15, 1); Vector3 A(float t) => new(Hole.X + o.X * Mathf.Lerp(Pit + 14, 62, t), 4 + 146 * MathF.Sin(t * MathF.PI / 2), Hole.Y + o.Y * Mathf.Lerp(Pit + 14, 62, t)); for (int k = 0; k < 5; k++) P.Beam(A(k / 5f), A((k + 1) / 5f), .85f, new("b9c0c6")); }
            P.Hoop(top, Out, Fore, 62, 12, .9f, new("b9c0c6")); P.Hoop(top - Vector3.Up * 46, Out, Fore, 196, 28, .7f, new("b9c0c6")); for (int i = 0; i < 4; i++) { var o = Turned(default, i * 90 + 45, 1); P.Hang("welder", top + new Vector3(o.X * 62, -4, o.Y * 62), Upward(Vector3.Down, i), 1.3f, new("d6b24a")); }
            foreach (float a in new[] { 28f, 88f, 148f, 212f, 272f, 332f }) { var at = Turned(Hole, a, Pit + 322); P.Put("long_gun", at, Face(at - Hole) + .4f, Vector3.One * .9f, Look.MiddleWalls[0], P.Bare(at) + 5); P.Roofs.Add((at, P.Ahead, 44, 44, P.Bare(at) + 40)); }
            P.Rampart.Clear(); Line([.. Enumerable.Range(0, 73).Select(i => Turned(Hole, 187 - i * 5, Pit + 356))], 99); foreach (var (x, y, turn) in new[] { (-1.05f, .75f, .6f), (1.1f, .35f, -.5f) }) P.Moored.Add((ShipKind.Hauler, new(L(x, y).X, 330, L(x, y).Y), Face(P.Ahead) + turn, 210));
            Say(Zone.Mine, Hole, Pit * .7f, 60, "The war reserve", "Helium-3 for ten years of war. It is counted every morning, by three Coppers who are not allowed to know each other."); Hall();
        }
        public override void Spread() { P.Spread(); foreach (string s in new[] { "tree_a", "tree_b", "tree_c", "tree_d", "cypress", "pine" }) P.Things.Remove(s); }

        // ---- the halls in the ice

        void Hall()
        {
            for (int i = 0; i < 8; i++) foreach (int e in new[] { -1, 1 }) P.Hang("deep_tank", Down(e * 46, 0, (i - 3.5f) * 78), new Basis(Vector3.Up, Face(-P.Right * e)), new Vector3(1.05f, 1.12f, 1.05f), P.Pick(Look.HighWalls)); for (int i = 0; i < 5; i++) foreach (int e in new[] { -1, 1 }) P.Hang("lamp", Down(e * 13, 0, (i - 2) * 117), new Basis(Vector3.Up, Face(P.Right * -e)), 1.3f);
            P.Spots.Add(new(Zone.Mine, Down(0, 0, 0), 90, 60, "The deep tanks", "Nobody has emptied one of these since the war against the Rim. The cold keeps them, and the salt keeps the cold."));
        }
        Vector3 Down(float side, float up, float ahead) => new Vector3(Hole.X, Deep + up, Hole.Y) + Out * side + Fore * ahead;
        /// <summary>The walls of the hall: a vault that was melted, not cut, with a rib of clear ice every few steps.</summary>
        Vector3 Vault(float t, float ahead) { float a = Mathf.Lerp(-.18f, MathF.PI + .18f, t), rib = 1 + .045f * MathF.Pow(MathF.Abs(MathF.Sin(ahead * MathF.PI / 39)), 6) + .05f * (P.noise.At(ahead / 21 + 40, t * 9) - .5f); return Down(-MathF.Cos(a) * (Wide + 12) * rib, MathF.Sin(a) * Tall * rib, ahead); }
        public override void Shape(CityMesh m, bool low)
        {
            Vector2 F(float side, float ahead) { var q = Down(side, 0, ahead); return new(q.X, q.Z); } for (int i = 0; i < 17; i++) { float a = (i - 8.5f) * 39; m.Mark = new(.8f, .5f, 0, 0); m.Level([F(-15, a), F(-15, a + 39), F(15, a + 39), F(15, a)], Deep + .05f, "paving"); foreach (int e in new[] { -1, 1 }) { var q = e < 0 ? new[] { F(-Wide - 10, a), F(-Wide - 10, a + 39), F(-15, a + 39), F(-15, a) } : [F(15, a), F(15, a + 39), F(Wide + 10, a + 39), F(Wide + 10, a)]; m.Level(q, Deep, "concrete"); m.Mark = new(1, 0, .9f, 0); m.Bar(Down(e * 15.4f, .3f, a), Down(e * 15.4f, .3f, a + 39), .5f, .4f, "lampcool"); m.Mark = new(.8f, .5f, 0, 0); } }
            // A line of light along the edge of every step in the pit, which the sun hardly reaches.
            m.Mark = new(1, 0, .3f, 0); for (int k = 1; k <= 3; k++) for (int i = 0; i < 48; i++) { Vector3 E(int j, float r) { var p = Turned(Hole, j * 7.5f, r); return new(p.X, 4 - Step3 * k + .8f, p.Y); } m.Bar(E(i, Pit - k * 62 + 11.5f), E(i + 1, Pit - k * 62 + 11.5f), .3f, .25f, "lampcool"); if (k < 3) m.Bar(E(i, Pit - k * 62 - 50), E(i + 1, Pit - k * 62 - 50), .3f, .3f, "lamp"); }
            // Two walks high between the tanks, with a bridge at every second one, and pipes over them.
            foreach (int e in new[] { -1, 1 }) { m.Mark = new(.9f, .4f, 0, 0); m.Bar(Down(e * 17, 34, -Long + 10), Down(e * 17, 34, Long - 10), 4, .5f, "steel"); foreach (float s in new[] { 15.1f, 18.9f }) m.Bar(Down(e * s, 35.4f, -Long + 10), Down(e * s, 35.4f, Long - 10), .12f, .12f, "steel"); m.Bar(Down(e * 9, 96, -Long), Down(e * 9, 96, Long), 3.4f, 3.4f, "rust"); }
            for (int i = 0; i < 4; i++) { float a = (i - 1.5f) * 156; m.Mark = new(.9f, .4f, 0, 0); m.Bar(Down(-15, 34, a), Down(15, 34, a), 3.4f, .5f, "steel"); m.Bar(Down(-60, 97, a), Down(60, 97, a), 2.4f, 2.4f, "steel"); m.Mark = new(1, 0, 1, 0); m.Box(Down(0, 92, a), new(16, 1, 5), P.Ahead, "lampcool", "lampcool", true); }
            // Pillars of salt that grew where the ice weeps.
            var r = new Random(8); for (int i = 0; i < 44; i++) { int e = i % 2 * 2 - 1; float a = (float)r.NextDouble() * 2 * Long - Long, s = 2 + 5 * r.NextSingle(); m.Mark = new(1, .05f, 0, 0); m.Tube(Down(e * (Wide - 4 + 8 * r.NextSingle()), -1, a), s, s * .2f, 8 + 26 * r.NextSingle(), 7, "marble", "marble"); }
            foreach (int e in new[] { -1, 1 }) { var o = Down(0, 0, e * (Long - 2)); m.Mark = new(.8f, .4f, 0, 0); m.Box(o + Vector3.Up * 58, new(170, 134, 4), P.Ahead, "armor"); m.Box(o + Vector3.Up * 17 - Fore * e * 3, new(26, 34, 4), P.Ahead, "steel"); m.Mark = new(1, 0, 1, 0); m.Box(o + Vector3.Up * 36 - Fore * e * 4, new(28, 2, 3), P.Ahead, "lampred"); }
        }
        public override IEnumerable<Sheet> Sheets(bool low)
        {
            int n = low ? 40 : 100, k = low ? 18 : 40; yield return new(Surface(k, n, (i, j) => Vault(i / (k - 1f), Mathf.Lerp(-Long, Long, j / (n - 1f)))), "ground", m => { m.SetShaderParameter("rock", new Color("a9c6d2")); m.SetShaderParameter("soil", new Color("d3e2e8")); m.SetShaderParameter("ceiling", 1f); m.SetShaderParameter("snow", 1f); m.SetShaderParameter("lush", 0f); }, Room: 1);
        }
        public override void People(CityPeople c, CityLife life)
        {
            foreach (var b in P.Blocks) c.Around(b); foreach (var s in P.Streets.Where(s => s.Width >= 19)) c.Avenue(s); c.Fires(); c.Lamps(); c.Flyers(); c.Crews(P.Things); foreach (int k in new[] { 1, 2, 3 }) c.Walkway([.. Enumerable.Range(0, 48).Select(i => { var p = Turned(Hole, i * 7.5f, Pit - k * 62 + 5); return new Vector3(p.X, 4 - Step3 * k + .06f, p.Y); })], Zone.Mine, 5, 1.2f, true);
            // The cold air of the pit runs over the steps like water.
            for (int i = 0; i < 16; i++) { var p = Turned(Hole, i * 22.5f, i % 2 == 0 ? 190 : 110); life.Smoke(new(p.X, i % 2 == 0 ? -46 : -98, p.Y), 13, 10, 12, new(.86f, .93f, 1, .26f), 7, 0, 1.5f); }
            foreach (float side in new[] { -9f, 9 }) c.Walkway([.. Enumerable.Range(0, 40).Select(i => Down(side, .1f, Mathf.Lerp(-Long + 20, Long - 20, i / 39f)))], Zone.Mine, 6, 2.6f); foreach (int e in new[] { -1, 1 }) c.Walkway([.. Enumerable.Range(0, 40).Select(i => Down(e * 17, 34.3f, Mathf.Lerp(-Long + 20, Long - 20, i / 39f)))], Zone.Mine, 3, .7f);
            c.Posts("Gray", [.. Enumerable.Range(0, 14).Select(i => (Down(i % 2 == 0 ? -13.4f : 13.4f, .1f, (i / 2 - 3) * 78), Face(P.Right * (i % 2 == 0 ? 1 : -1))))]); c.Lane("hauler", [.. Enumerable.Range(0, 64).Select(i => Down(i < 32 ? 3.4f : -3.4f, .3f, Mathf.Lerp(-Long + 24, Long - 24, (i < 32 ? i : 63 - i) / 31f)))], 170, 6, 900, 1.1f); for (int i = 0; i < 10; i++) life.Smoke(Down((i % 2 * 2 - 1) * 34, 1, (i - 4.5f) * 64), 8, 7, 11, new(.80f, .92f, 1, .24f), 6, 0, 1.6f);
            c.Lane("shuttle", [.. Enumerable.Range(0, 64).Select(i => { var p = Turned(Hole, i * 5.625f, R * (1.0f + .2f * MathF.Sin(i * .196f))); return new Vector3(p.X, 240 + 40 * MathF.Sin(i * .3f), p.Y); })], 620, 30, 5000, 1.3f, 8); c.Lane("patrol_craft", [.. Enumerable.Range(0, 64).Select(i => { var p = Turned(Hole, -i * 5.625f, Pit + 330); return new Vector3(p.X, 120, p.Y); })], 640, 34, 4000, 2, 5);
        }
        public override int RoomOf(Vector3 at) => at.Y < Deep / 2 ? 1 : 0;
        public override IReadOnlyList<Stop> Stops() =>
        [
            View(0, .08f, 8, 24, 860) with { Name = "The reserve", Text = "The pit, its cage and the garrison around it", Widest = 2300 },
            new("Down in the pit", Turned(Hole, 184, Pit - 170), Look.ViewAz + 12, 21, 150) { Text = "Three steps of blue ice under the cage", Reach = 300, Widest = 700, Lift = 34, Nearest = 5, Shade = 700 },
            new("Deep tanks", new Vector2(Hole.X, Hole.Y) - P.Ahead * 60, Look.ViewAz, 6, 150)
            {
                Text = "The halls in the ice", Room = 1, Reach = 250, Widest = 230, Nearest = 5, Fov = 62, Far = 1400, Shade = 260, Hall = true, Lift = 26, Floor = _ => Deep, Solid = q => { var d = q - Down(0, 0, 0); float x = d.Dot(Out) / (Wide - 6), y = d.Y / (Tall - 10); return x * x + y * y > 1 || Math.Abs(d.Dot(Fore)) > Long - 14 || d.Y < 1.2f; },
                Look = Look with { Under = true, Sight = 900, Zenith = new("26363f"), Horizon = new("4a646f"), Lamp = new("dcefff"), Soil = new("5a7a88"), Bodies = [] },
            },
        ];
        public override (string Name, string Text)? Tell(string model) => model switch
        {
            "deep_tank" => ("War tank", "One of them moves a fleet from here to Saturn. The numbers on the side are wrong on purpose."), "sphere_tank" => ("Water", "Melted from the ice, and salty enough to kill you."), "gray_row_a" or "gray_row_b" => ("Barracks row", "Two years on Ceres count as four. Nobody has ever asked for a third."), "ice_dome" => ("Quarters", "Inside there are plants, warm floors, and a line for the only window."),
            "long_gun" => ("Long gun", "It has never fired at anybody, and it is cleaned every day."), "lattice" => ("The cage", "Nothing falls through it, and nothing flies out of it."), _ => base.Tell(model),
        };
    }
}
