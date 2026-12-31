using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Earth: the last great launch fields, towers without end on a brown river, grain to the horizon, poor silo islands, and capitals of marble and music.</summary>
public sealed partial class CityPlan
{
    /// <summary>The inner worlds use the same tools as the towns of Mars, and a few more.</summary>
    abstract class Inner(CityPlan plan) : Mars(plan)
    {
        /// <summary>A closed way for boats or wagons: along a line, and back beside it.</summary>
        protected Vector3[] There(Func<float, Vector2> at, float side, float up, Func<Vector2, float>? floor = null)
        {
            return [.. Enumerable.Range(0, 64).Select(i => { bool back = i > 31; float t = (back ? 63 - i : i) / 31f; var p = at(t); var d = (at(Math.Min(1, t + .01f)) - at(Math.Max(0, t - .01f))).Normalized(); p += Side(d) * (back ? -side : side); return new Vector3(p.X, (floor?.Invoke(p) ?? P.Water) + up, p.Y); })];
        }
        /// <summary>Whether a rectangle around a point is dry and level enough to build on.</summary>
        protected bool Dry(Vector2 mid, float wide, float deep, float most = 5)
        {
            float low = 1e9f, high = -1e9f; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { float y = P.Bare(mid + P.Right * (i * wide / 2) + P.Ahead * (j * deep / 2)); low = Math.Min(low, y); high = Math.Max(high, y); } return low > P.Water + 1.5f && high - low < most;
        }
        /// <summary>A ring for shuttles high over the town.</summary>
        protected Vector3[] Round(float wide, float deep, float up, float ahead = 0) => [.. Enumerable.Range(0, 32).Select(i => L(wide * MathF.Cos(i * MathF.Tau / 32), up, ahead + deep * MathF.Sin(i * MathF.Tau / 32)))];
        protected bool Free(Vector2 p, float room) => P.Blocks.All(b => p.DistanceTo(b.Mid) > Math.Max(b.Wide, b.Deep) * .5f + room);
        protected bool Clear(Vector2 p, float room) => P.Roofs.All(r => p.DistanceTo(r.At) > (r.W + r.D) * .3f + room);
    }

    /// <summary>Africa: dry golden grass, gantries as high as towers, and one ship that climbs so slowly that everybody has time to look up.</summary>
    sealed class Savanna(CityPlan plan) : Inner(plan)
    {
        static readonly (float X, float Y, float Size, bool Ship)[] pads = [(.13f, .46f, 1.3f, false), (-.86f, 1.02f, 1.1f, true), (1.05f, 1.22f, 1.1f, false), (-.12f, 2.0f, 1.1f, true), (2.2f, 2.5f, 1.2f, true), (-2.3f, 2.2f, 1.2f, false)];
        Vector2 Hall => L(-.60f, .36f);
        public override void Form() { P.Centre = Vector2.Zero; foreach (var (x, y, s, _) in pads) P.level.Add((L(x, y), 104 * s, 9)); P.level.Add((Hall, 130, 8)); }
        public override float Land(Vector2 p)
        {
            // Open grass with a few bald hills of rock, and flat mountains far away.
            float y = 6 + 14 * (Hills(p, 900) - .5f) + 3 * Hills(p, 160); foreach (var (x, z, s, h) in new[] { (-1.5f, .5f, 150f, 74f), (1.65f, .62f, 120f, 58f), (.62f, 1.75f, 170f, 90f), (-1.15f, 1.9f, 130f, 62f), (2.9f, 1.4f, 220f, 120f) }) { float e = p.DistanceTo(L(x, z)) / s * (1 + .25f * (Ridges(p, 130, 3) - .4f)); y += h * Smooth(1.1f, .35f, e) * (.75f + .5f * Ridges(p, 60, 3)); }
            float far = Smooth(R * 4.4f, R * 6, p.DistanceTo(P.Centre)), flat = Smooth(.40f, .56f, P.noise.At(p.X / 3400 + 5, p.Y / 3400)); y += far * flat * 640 * (.9f + .1f * Ridges(p, 700)); return P.Leveled(p, y);
        }
        public override void Lay()
        {
            P.Plot(Zone.Plaza, L(-.20f, -.34f), 84, 84, -P.Ahead); P.Plot(Zone.Market, L(-.42f, -.30f), 110, 74, P.Right); P.Plot(Zone.Palace, L(-.22f, -.10f), 118, 104, -P.Ahead); P.Plot(Zone.Barracks, L(-.72f, -.10f), 156, 116, P.Right); P.Plot(Zone.Port, L(.62f, -.06f), 176, 128, -P.Right); P.Plot(Zone.Mine, L(.88f, .36f), 150, 112, -P.Right); P.Plot(Zone.Works, Hall, 190, 210, P.Right);
            // The crews live in round villages that lie in the grass like coins on a table.
            foreach (var (x, y, n) in new[] { (.16f, -.42f, 5), (-.02f, -.70f, 6), (-.50f, -.62f, 6), (.46f, -.52f, 5), (-.92f, -.46f, 5), (.88f, -.44f, 5) }) for (int i = 0; i < n; i++) { var at = Turned(L(x, y), i * 360f / n + x * 90, n == 5 ? 62 : 74); P.Plot(i == 1 ? Zone.Middle : Zone.Low, at, 44, 44, L(x, y) - at); }
            foreach (var (x, y) in new[] { (-.34f, .10f), (-.10f, .14f), (.30f, -.20f), (.12f, -.18f) }) P.Plot(Zone.Middle, L(x, y), 92, 66, -P.Ahead);
            Road(44, (-.50f, .37f), (-.20f, .37f), (.13f, .37f)); Road(40, (-.60f, .50f), (-.78f, .80f), (-.86f, .94f)); Road(20, (-.20f, -1.5f), (-.20f, -.90f), (-.20f, -.40f)); Road(20, (-.31f, -.20f), (-.31f, .02f), (-.36f, .32f)); Road(20, (-.10f, -.33f), (.20f, -.28f), (.52f, -.18f)); Road(10, (.52f, -.10f), (.40f, .16f), (.24f, .36f)); Road(9, (.70f, .02f), (.86f, .28f));
            Road(8, (-.30f, -.33f), (-.52f, -.24f), (-.66f, -.16f)); Road(7, (-.20f, -.62f), (-.50f, -.62f), (-.92f, -.46f)); Road(7, (-.20f, -.66f), (-.02f, -.70f), (.46f, -.52f), (.88f, -.44f)); Road(7, (.02f, -.31f), (.16f, -.42f)); Road(9, (.13f, .60f), (.40f, 1.0f), (1.05f, 1.12f));
        }
        public override string? Role(Zone z, float edge) => z == Zone.Middle ? P.Chance(.6f) ? "plain_b" : "plain_a" : null;
        public override bool Fill(Block b)
        {
            if (b.Zone == Zone.Low) { b.Paved = .1f; b.Green = .3f; P.Solid(P.Chance(.5f) ? "compound_a" : "compound_b", b.Mid, (b.Corners[0] - b.Corners[3]).Normalized(), 1.12f, P.Pick(new Color[] { new("d08a5c"), new("c47a4e"), new("dca070") })); return true; }
            if (b.Zone != Zone.Works) return false; b.Paved = .45f; Say(Zone.Works, Hall, 100, 90, "The great hall", "Ships are put together here, standing up. It has its own clouds under the roof, and sometimes they rain."); return true;
        }
        public override void Build()
        {
            P.Build(); for (int i = 0; i < pads.Length; i++)
            {
                var (x, y, s, ship) = pads[i]; var at = L(x, y); P.Put("gantry", at, Face(-P.Ahead), Vector3.One * s, new Color("c8482c"), 9); foreach (int e in new[] { -1, 1 }) P.Roofs.Add((at + P.Right * e * 58 * s, P.Ahead, 30 * s, 30 * s, 9 + 200 * s)); if (ship) { P.Put("freighter", at, Face(-P.Ahead), Vector3.One * s, Colors.White, 9 + 7 * s); P.Roofs.Add((at, P.Ahead, 46 * s, 46 * s, 9 + 180 * s)); } foreach (int e in new[] { -1, 1 }) for (int k = 0; k < 2; k++) P.Solid("sphere_tank", at + P.Right * e * (132 + k * 40) * s + P.Ahead * (20 + k * 34), -P.Ahead, 1.1f, Colors.White);
                Say(Zone.Port, at, 80 * s, 210 * s, i == 0 ? "The first pad" : "Launch pad", i == 0 ? "One ship climbs from here on most days. On Luna the same load goes up with a sigh." : "Red steel, and room for one of the last heavy ships.");
            }
            P.Roofs.Add((Hall, P.Right, 118, 150, 168)); foreach (int e in new[] { -1, 1 }) P.Solid("goliath", Hall + P.Right * 122, P.Right, new Vector3(1.15f, 1.7f, 1), new Color("c8602c")); foreach (var b in P.Blocks.Where(b => b.Zone is Zone.Market or Zone.Plaza)) for (int i = 0; i < 6; i++) { var q = Turned(b.Mid, i * 60 + 25, Math.Max(b.Wide, b.Deep) * .62f + 16); if (!P.Blocked(q) && Clear(q, 8)) P.Put("shade_market", q, Face(b.Mid - q), 1); }
        }
        public override void Shape(CityMesh m, bool low)
        {
            // The hall where the ships are put together, 160 m high, with doors for something that stands upright.
            Vector3 H(float x, float up, float z) { var p = Hall + P.Right * x + P.Ahead * z; return new(p.X, 8 + up, p.Y); } m.Mark = new(1, .25f, 0, 0); m.Box(H(0, 78, 0), new(150, 158, 118), P.Right, "corrugated", "roof"); m.Box(H(0, 159, 0), new(156, 6, 124), P.Right, "steel", "roof"); m.Mark = new(.6f, .3f, 0, 0); foreach (int e in new[] { -1, 1 }) m.Quad(H(59.6f, 0, e * 38 + 24), H(59.6f, 0, e * 38 - 24), H(59.6f, 140, e * 38 - 24), H(59.6f, 140, e * 38 + 24), "armor"); m.Mark = new(1, .1f, 0, 1); m.Quad(H(59.8f, 100, 11), H(59.8f, 100, -11), H(59.8f, 146, -11), H(59.8f, 146, 11), "paint"); m.Mark = new(1, 0, .8f, 0); foreach (int e in new[] { -1, 0, 1 }) m.Box(H(60, 146, e * 62), new(2, 3, 1), P.Right, "lampred");
        }
        public override void Spread()
        {
            P.Spread(); for (int i = 0; i < 2400; i++) { var p = L(P.Rand(-2.6f, 2.6f), P.Rand(-1.0f, 3)); if (Hills(p, 380) < .47f || P.Slope(p) > .3f || P.level.Any(l => l.At.DistanceTo(p) < l.Size * 1.2f) || !Free(p, 8) || P.Blocked(p)) continue; P.Tree(p, P.Rand(1.2f, 2.3f)); }
        }
        Vector3 First0 => On(L(pads[0].X, pads[0].Y), 7 * pads[0].Size);
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); var f = First0; var fire = Look.Horizon with { A = .62f }; for (int i = 0; i < 9; i++) { var o = Vector2.FromAngle(i * .7f) * (40 + i % 3 * 34); life.Smoke(f + new Vector3(o.X, 4, o.Y), 30 + i % 3 * 12, 30, 16, new(.97f, .94f, .9f, .92f), 18, 0, 2.2f); } life.Smoke(f, 24, 250, 13, fire.Lightened(.4f), 40, 0, .7f); life.Smoke(f + new Vector3(0, 170, 0), 22, 300, 18, new(.97f, .94f, .9f, .6f), 26, 0, 1);
            foreach (var (x, y, s, ship) in pads.Skip(1)) if (ship) life.Smoke(On(L(x, y), 60 * s), 7, 24, 9, new(1, 1, 1, .5f), 9, 0, 1.6f); c.Gathering(On(L(.13f, .19f)), Zone.Low, 60, 4, 30); c.Gathering(On(L(-.02f, .22f)), Zone.Middle, 30, 4, 20);
        }
        // ---- the ship that climbs
        MeshInstance3D? ship; OmniLight3D? light; float age; const float Climb = 300, Rest = 30;
        public override IEnumerable<string> Raise(CityScene scene)
        {
            float s = pads[0].Size; ship = scene.Add(new MeshInstance3D { Mesh = CityParts.Get("freighter").Near, MaterialOverride = CityParts.Look("built"), Basis = new Basis(Vector3.Up, Face(-P.Ahead)).Scaled(Vector3.One * s) });
            var m = new CityMesh { Mark = new(1, 0, 9, 0) }; for (int i = 0; i < 6; i++) { var o = Vector2.FromAngle(i * MathF.Tau / 6) * 12.5f; m.Tube(new(o.X, -30, o.Y), 1.2f, 4.4f, 33, 9, "lamp"); } m.Tube(new(0, -95, 0), .6f, 15, 93, 14, "lamp"); ship.Add(new MeshInstance3D { Mesh = m.Done(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); if (!scene.Low) light = ship.Add(new OmniLight3D { Position = new(0, -40, 0), OmniRange = 900, LightEnergy = 3, LightColor = new("ffb060"), ShadowEnabled = false }); yield return "ship";
        }
        public override void Show(CityScene scene, Camera3D cam, float dt, float clock)
        {
            // It is already in the air when somebody arrives, climbs out of sight, and the next one takes its place.
            if (ship == null) return; float was = age; age += dt; if (age > Climb) age = -Rest; if (was < -28 && age >= -28) scene.Rings?.Invoke("launch"); float up = age < 0 ? MathF.Pow(1 + age / Rest, 3) * 150 : 150 + 4.5f * age + .06f * age * age; ship.Position = First0 + new Vector3(0, up, 0); ship.GetChild<Node3D>(0).Visible = age > -Rest * .8f; if (light != null) light.Visible = age is > -Rest * .8f and < 160;
        }
        public override IReadOnlyList<Stop> Stops() => [View(.05f, .06f, -9, 6.5f, 830) with { Lift = 130, Widest = 2400 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "gantry" => ("Gantry", "Red steel that holds a ship upright until it is allowed to fall upwards."), "compound_a" or "compound_b" => ("Homes of the crews", "Round houses of earth. They stay cool, and they do not shake down when a ship goes up."), "shade_market" => ("Shade", "The most expensive thing on the field at noon."), "sphere_tank" => ("Fuel", "Nobody walks here with a burner in the mouth."), "acacia" => ("Tree of the plain", "Flat on top, as if the ships had pressed it down."), "goliath" => ("Hall crane", "It carries a ship out of the hall, standing up, at the pace of an old man."), _ => base.Tell(model) };
    }

    /// <summary>Asia: a wide brown river, and on both banks towers without end, one wall of windows behind the other until the haze takes them.</summary>
    sealed class Delta(CityPlan plan) : Inner(plan)
    {
        const float Half = 92; static float Bend(float y) => 95 * MathF.Sin(y / 620 + .5f) + 190 * Smooth(900, 2600, y);
        /// <summary>Two arms leave the river, one to each side.</summary>
        static float Arm(float x, float y) { float c = x - Bend(y); return Math.Min(c < 0 ? Math.Abs(y - 330 - c * .22f - 16 * MathF.Sin(x / 90)) : 1e4f, c > 0 ? Math.Abs(y + 210 - c * .34f + 14 * MathF.Sin(x / 80)) : 1e4f); }
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; } public override (float Cell, float Core, float Reach) Grid => (12, R * 1.15f, 12000);
        public override float Land(Vector2 p) { var (x, y) = Axes(p); float off = Math.Abs(x - Bend(y)), arm = Arm(x, y), h = 6 + 2 * (Hills(p, 400) - .5f) + 260 * Smooth(R * 3.5f, R * 7, p.Length()) * Ridges(p, 2300); h = Mathf.Lerp(-13, h, Smooth(Half - 8, Half + 6, off)); return Mathf.Lerp(-10, h, Smooth(20, 30, arm)); }
        public override void Lay()
        {
            const float w = 118, d = 104; for (int j = -9; j <= 10; j++) for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 8; i++)
            {
                float y = j * (d + 20) + 30, x = Bend(y) + e * (Half + 36 + w / 2 + i * (w + 16)); var at = P.Local(x, y); if (at.Length() > R * 1.08f || y < -.60f * R && i < 2 || !Dry(at, w + 4, d + 4)) continue;
                var zone = (e, i, j) switch { (-1, 0, -2) => Zone.Plaza, (1, 0, 2) => Zone.Palace, (-1, 1, -3) or (1, 0, -3) => Zone.Market, (1, 0, -4) => Zone.Port, (1, 2, -3) => Zone.Barracks, (-1, 4, -2) => Zone.Mine, (-1, 2, 0) or (1, 2, 4) => Zone.Park, _ => i == 0 ? P.Chance(.55f) ? Zone.High : Zone.Middle : P.Chance(.4f) ? Zone.Middle : Zone.Low }; P.Plot(zone, at, w, d, i == 0 ? P.Right * -e : -P.Ahead);
            }
            // The quays, the long streets behind them, and the cross streets. Wide ones bridge the arms.
            P.allowed = p => p.Length() < R * 1.1f && P.Bare(p) > P.Water + 1.5f; foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 7; i++) { float off = e * (Half + 18 + i * 134); P.Line(t => { float y = Mathf.Lerp(-R, R * 1.05f, t); return P.Local(Bend(y) + off, y); }, 1, i % 3 == 0 ? 22 : 14.5f, 90); } for (int j = -9; j <= 10; j++) foreach (int e in new[] { -1, 1 }) { float y = j * 124 - 32; P.Line(t => P.Local(Bend(y) + e * (Half + 10 + t * R * .95f), y), 1, j % 4 == 0 ? 20 : 12, 60); }
        }
        public override bool Inside(Vector2 p) => p.Length() < R * 1.08f;
        static readonly string[] slabs = ["hive_a", "hive_b", "hive_c", "hive_a"];
        public override bool Fill(Block b)
        {
            var f = (b.Corners[1] - b.Corners[2]).Normalized(); if (Math.Abs(f.Dot(P.Ahead)) < .7f) f = Side(f); if (f.Dot(P.Ahead) > 0) f = -f; var s = Side(f); if (b.Zone is not (Zone.High or Zone.Middle or Zone.Low)) return false; b.Paved = .6f; var wall = P.Pick(b.Zone == Zone.Low ? Look.LowWalls : Look.MiddleWalls);
            if (b.Zone == Zone.High) { for (int i = 0; i < 2; i++) P.Solid(P.Pick(new[] { "neon_a", "neon_b", "neon_c" }), b.Mid + s * (i * 58 - 29) + f * P.Rand(-18, 18), f, new Vector3(1, P.Rand(.9f, 1.55f), 1), P.Pick(Look.HighWalls)); return true; }
            for (int i = 0; i < 2; i++) P.Solid(P.Pick(slabs), b.Mid + f * (i * 52 - 26), f, new Vector3(P.Rand(.92f, 1.0f), P.Rand(.62f, 1.15f), .92f), wall * P.Rand(.85f, 1.12f)); if (b.Seed < .3f) P.Boards.Add(new(P.At(b.Mid) + new Vector3(f.X * 41, 58, f.Y * 41), Face(f), 40, 20)); return true;
        }
        static readonly float[] bridges = [-.30f, .30f, .84f, 1.5f];
        public override void Build()
        {
            P.Build(); foreach (float at in bridges) { float y = at * R; var p = P.Local(Bend(y), y); P.Put("river_bridge", p, Face(P.Ahead), new Vector3(1, 1.15f, 1), Look.MiddleWalls[0], -9); Say(Zone.Middle, p, 60, 60, "River bridge", "Trams on top, stalls below, and people on every step between."); }
            Sprawl(["hive_a", "hive_b", "hive_c", "neon_a", "neon_b", "hive_a"], 1500, 1.06f, 5.2f, p => { var (x, y) = Axes(p); return Math.Abs(x - Bend(y)) > Half + 46 && y > -R * 1.6f; }, .75f, 1.1f, [.. Look.LowWalls, .. Look.MiddleWalls]); P.Rampart.RemoveAll(r => Math.Abs(Axes(r.At).Side - Bend(Axes(r.At).Up)) < Half + 20);
        }
        public override void Spread() { }
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); Vector2 River(float from, float to, float t) { float y = Mathf.Lerp(from, to, t) * R; return P.Local(Bend(y), y); } var a = There(t => River(-1.5f, 2.4f, t), 34, 0); c.Lane("river_barge", a, 420, 4.5f, 4000); c.Lane("junk", There(t => River(-1.4f, 1.8f, t), 62, 0), 170, 2.6f, 3000, 1.15f, 10); c.Lane("ferry", There(t => River(-1.4f, 1.4f, t), 12, 0), 500, 7, 3000);
            foreach (float at in bridges.Take(3)) { float y = at * R; c.Walkway([P.Local(Bend(y) - 128, y) is var u ? new Vector3(u.X, 10.2f, u.Y) : default, P.Local(Bend(y) + 128, y) is var v ? new Vector3(v.X, 10.2f, v.Y) : default], Zone.Low, 60, 7); } for (int i = 0; i < 4; i++) c.Lane("shuttle", Round(.5f + i * .18f, .7f + i * .16f, 150 + i * 46, .1f), 260, 34, 4000, 1.2f, 14);
        }
        public override bool Trams => true; public override IReadOnlyList<Stop> Stops() => [View(Bend(60) / R, .06f, 2, 5.6f, 1000) with { Lift = 88, Floor = p => Math.Max(P.Y(p), 4), Widest = 2600 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "hive_a" or "hive_b" or "hive_c" => ("Hive", "Forty thousand people and eleven lifts. The gardens are for everybody, by turns."), "neon_a" or "neon_b" or "neon_c" => ("River tower", "Copper offices below, Silver tables above, and light on the outside for those who get neither."), "junk" => ("River trader", "Its sails are older than the Society. The engine under them is not."), "river_barge" => ("Barge", "Rice down the river, and people who look for work up."), _ => base.Tell(model) };
    }

    /// <summary>The Americas: wheat in circles and squares until the world ends, seven grain towers in one row, ships that load for Luna, and a small town with one street.</summary>
    sealed class Plains(CityPlan plan) : Inner(plan)
    {
        const float Mile = 214; float Rail => .46f * R; static readonly (int, int)[] cutting = [(1, -2), (-3, -1), (2, 1)];
        void Tinted(string piece, Color c) { var l = P.Things[piece]; l[^1] = l[^1] with { Tint = c }; }
        public override void Form() => P.Centre = Vector2.Zero; public override float Land(Vector2 p) => 5 + 2.4f * (Hills(p, 1300) - .5f) + 60 * Smooth(R * 6, R * 14, p.Length()) * Hills(p, 5200);
        public override void Lay()
        {
            P.Plot(Zone.Plaza, L(.005f, -.03f), 62, 62, -P.Ahead); P.Plot(Zone.Palace, L(-.46f, .22f), 128, 116, P.Right); P.Plot(Zone.Market, L(-.16f, .19f), 108, 66, P.Right); P.Plot(Zone.Barracks, L(.36f, -.08f), 150, 108, -P.Right); P.Plot(Zone.Port, L(.52f, .62f), 180, 130, -P.Ahead); P.Plot(Zone.Mine, L(-.66f, .62f), 150, 110, P.Right);
            for (int i = 1; i < 7; i++) if (i != 3) foreach (int e in new[] { -1, 1 }) P.Plot(i < 3 ? Zone.Low : Zone.Middle, L(e * .062f, -.32f + i * .096f), 58, 66, P.Right * -e); foreach (var (x, y) in new[] { (-.17f, -.17f), (-.17f, -.05f), (.17f, -.17f), (.17f, .16f), (-.17f, .07f), (.17f, .30f) }) P.Plot(Zone.Low, L(x, y), 76, 56, P.Ahead);
            Road(20, (0, -2.4f), (0, -.6f), (0, -.09f)); Road(20, (0, .02f), (0, .44f)); Road(20, (0, .55f), (0, 2.6f)); foreach (float y in new[] { -.178f, .106f, .345f }) Road(9, (-.30f, y), (0, y), (.30f, y)); Road(11, (-.40f, .12f), (-.30f, .106f), (0, .106f)); for (int i = -3; i <= 3; i++) if (i != 0) Road(7, (i * 2 * Mile / R, -2.2f), (i * 2 * Mile / R, 2.6f)); foreach (int j in new[] { -3, -1, 3, 5, 7 }) Road(7, (-2.2f, j * Mile / R), (0, j * Mile / R), (2.2f, j * Mile / R)); Road(12, (.0f, .56f), (.24f, .56f), (.42f, .56f));
        }
        public override string? Role(Zone z, float edge) => null; public override bool Trams => false;
        public override bool Fill(Block b)
        {
            var f = (b.Corners[1] - b.Corners[2]).Normalized(); b.Paved = .15f; b.Green = .5f; Color[] boards = [new("e8e0cc"), new("c9b48c"), new("a8b4b0"), new("b86a4c"), new("d8cfae")];
            if (b.Zone == Zone.Middle) { var look = (b.Mid - L(0, Axes(b.Mid).Up / R)).Normalized() * -1; var s = Side(look); for (int i = 0; i < 4; i++) P.Solid(i == 1 && b.Seed < .5f ? "workshop_a" : "farm_house", b.Mid + s * (i - 1.5f) * 16 + look * 17, look, i == 1 && b.Seed < .5f ? .5f : 1.12f, P.Pick(boards)); for (int i = 0; i < 4; i++) P.Tree(b.Mid + s * (i - 1.5f) * 15 - look * P.Rand(8, 22), P.Rand(.7f, 1.1f)); return true; }
            if (b.Zone == Zone.Low) { for (int i = 0; i < 2; i++) P.Solid("mess_hall", b.Mid + f * (i * 25 - 12.5f), f, 1, P.Pick(Look.LowWalls)); return true; }
            if (b.Zone != Zone.Palace) return false; b.Green = .8f; P.Solid("villa_c", b.Mid - P.Right * 16, P.Right, 1.35f, Look.HighWalls[0]); foreach (int e in new[] { -1, 1 }) { P.Solid("villa_a", b.Mid + P.Ahead * e * 44 - P.Right * 20, P.Right, 1, Look.HighWalls[1]); for (int i = 0; i < 6; i++) P.Tree(b.Mid + P.Ahead * e * 12 + P.Right * (14 + i * 9), 1, true); } Say(Zone.Palace, b.Mid, 60, 30, "House of the latifundia", "Its owner has a hundred thousand workers, and has never held an ear of wheat."); return true;
        }
        public override void Build()
        {
            P.Build(); Color[] grain = [new("e0a426"), new("d0922a"), new("e8b844"), new("8a9a2c"), new("55822c"), new("a8702c"), new("c8a83c")];
            // One arm of water, one circle of wheat. The rest are squares, and a few of them lie bare.
            for (int i = -14; i <= 14; i++) for (int j = -9; j <= 24; j++)
            {
                var mid = P.Local((i + .5f) * Mile, (j + .5f) * Mile); if (!Free(mid, 62) || Math.Abs((j + .5f) * Mile - Rail) < 150 && i is > -3 and < 2) continue; bool cut = cutting.Contains((i, j)); int k = cut ? 7 : Math.Abs(i * 7 + j * 5 + i * j) % 10; var tint = cut ? grain[0] : grain[(k * 3 + i + 28) % grain.Length] * P.Rand(.9f, 1.1f);
                if (k < 7) { P.Put("wheat_round", mid, P.Rand(0, 6), 1, P.Bare(mid) + .1f); Tinted("wheat_round", tint); if (k == 3) P.Put("wind_pump", mid + (P.Right + P.Ahead) * 88, i, 1); }
                else { P.Put("wheat_square", mid, Face(k == 7 ? P.Ahead : P.Right), 1, P.Bare(mid) + .1f); Tinted("wheat_square", tint); } if (k is 4 or 8 && (i + j) % 3 == 0) { var c = mid + (P.Right - P.Ahead) * 90; P.Solid("barn", c, -P.Ahead, 1, new Color("b8402c")); P.Solid("farm_house", c + P.Right * 34, -P.Ahead, 1, Look.HighWalls[0]); for (int q = 0; q < 6; q++) P.Tree(c + new Vector2(P.Rand(-30, 40), P.Rand(-30, 30)) + P.Right * 40, P.Rand(1, 1.6f)); }
            }
            for (int i = 0; i < 7; i++) P.Solid("silo_a", P.Local((i - 4.2f) * 92, Rail), -P.Ahead, new Vector3(1.0f, 1.75f, 1.2f), Look.HighWalls[i % 3]); Say(Zone.Works, P.Local(-110, Rail), 240, 100, "The seven grain towers", "You see them a day before you reach them. Luna eats what is in them."); P.Solid("town_tank", L(.10f, .40f), -P.Ahead, 1.35f, Look.HighWalls[2]);
            foreach (var (x, y) in new[] { (.34f, .52f), (.72f, .52f), (.52f, .86f), (.86f, .78f) }) { P.Solid("grain_ship", L(x, y), -P.Ahead, 1, Look.LowWalls[0].Lightened(.25f)); P.Put("conveyor", L(x - .045f, y + .02f), Face(P.Right), 1.8f); } Say(Zone.Port, L(.34f, .52f), 62, 40, "Grain ship", "It leaves full and comes back empty. That is the whole trade of Earth.");
        }
        public override void Spread() { for (int i = 0; i < 260; i++) { var p = P.Local(P.rng.Next(-6, 7) * 2 * Mile + P.Rand(-3, 3) + 10, P.Rand(-2, 3.4f) * R); if (Free(p, 12) && !P.Blocked(p)) P.Tree(p, P.Rand(1, 1.8f)); } }
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); foreach (var (x, y) in cutting) for (int i = 0; i < 3; i++) { var a = P.Local((x + .5f) * Mile + i * 34 - 34, y * Mile + 12 + i * 22); c.Lane("harvester", There(t => a + P.Ahead * t * 140, 16, .9f, P.Bare), 5000, 1.6f, 2600); life.Smoke(P.At(a + P.Ahead * 60) + new Vector3(0, 3, 0), 9, 22, 9, new(.86f, .72f, .46f, .42f), 8, 0, 1.8f); } foreach (var (x, y) in new[] { (.4f, -.42f), (-.42f, -.3f), (.3f, -.6f) }) c.Gathering(P.At(L(x, y)), Zone.Fields, 40, 6, 70);
            c.Lane("shuttle", Round(.9f, .8f, 170, .5f), 900, 36, 5000, 1.3f);
        }
        public override IReadOnlyList<Stop> Stops() => [View(.0f, .12f, -11, 16, 820) with { Widest = 2600 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "wheat_round" => ("Round field", "One arm of water goes around once a day, and the wheat stands as far as it reaches."), "wheat_square" => ("Field", "Wheat this year, soybeans the next, and nobody's supper either time."), "silo_a" => ("Grain tower", "Counted by Coppers, guarded by Grays, filled by Reds."), "mess_hall" => ("Mess hall", "A roof of tin and forty tables. Three shifts eat here, and none of them sits long."), "harvester" => ("Harvester", "It cuts as wide as a street. A Red sits on top and keeps it straight."), "town_tank" => ("Water tower", "The town painted the band around it. The color changes with the House."), "barn" => ("Barn", "Red, because it always has been."), "grain_ship" => ("Grain ship", "It leaves full and comes back empty."), _ => base.Tell(model) };
    }

    /// <summary>South Pacifica: a grey sea at the end of the world, flat green islands with grain silos, rows of poor houses with a flag for every child who serves, and rings of nets in the bay.</summary>
    sealed class Pacifica(CityPlan plan) : Inner(plan)
    {
        static readonly (float X, float Y, float W, float D, float Turn)[] land = [(-.06f, .34f, 620, 250, .10f), (-.95f, -.12f, 250, 170, -.3f), (.96f, .06f, 210, 260, .2f), (.10f, 1.45f, 760, 260, -.08f), (-1.5f, .95f, 300, 210, .3f), (1.75f, 1.15f, 340, 240, .2f)]; Vector2 Hill => L(.98f, .20f);
        static readonly (float X, float Y, float S)[] stacks = [(-.50f, .0f, .8f), (-.57f, .05f, .5f), (.52f, -.04f, .9f), (1.32f, -.42f, 1.1f), (1.40f, -.34f, .7f), (-1.35f, .40f, 1.2f), (-1.9f, .2f, 1.5f), (.55f, .95f, .9f), (2.2f, .3f, 1.6f), (-.7f, 1.1f, 1.1f), (2.5f, 1.8f, 1.8f), (-2.6f, 1.5f, 1.9f)];
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; } public override (float Cell, float Core, float Reach) Grid => (10, R * 1.25f, R * 6);
        public override float Land(Vector2 p)
        {
            var (x, y) = Axes(p); float h = -26; foreach (var (a, b, w, d, t) in land) { var (s, c) = MathF.SinCos(t); float u = x - a * R, v = y - b * R, e = MathF.Sqrt(MathF.Pow((u * c + v * s) / w, 2) + MathF.Pow((v * c - u * s) / d, 2)) * (1 + .30f * (Hills(p, 210, 3) - .5f)); h = Math.Max(h, 8.5f * Smooth(1.06f, .90f, e) - 14 * Smooth(1.0f, 1.5f, e) - 2.4f); }
            float k = p.DistanceTo(Hill); h += (h > 0 ? 1 : 0) * 46 * Smooth(200, 60, k); float far = Smooth(R * 2.6f, R * 4, y) * Smooth(R * 6, R * 4, Math.Abs(x)); return h + 1.6f * Hills(p, 90, 3) * Smooth(1, 6, h) + far * 420 * Ridges(p, 1700);
        }
        public override void Lay()
        {
            var a = Axis; P.Plot(Zone.Plaza, L(-.02f, .16f), 64, 64, -P.Ahead); P.Plot(Zone.Market, L(-.30f, .13f), 96, 58, -P.Ahead); P.Plot(Zone.Barracks, L(.30f, .22f), 158, 112, -P.Ahead); P.Plot(Zone.Port, L(-.94f, -.10f), 150, 112, P.Right); P.Plot(Zone.Mine, L(-.46f, .38f), 140, 100, P.Right); P.Plot(Zone.Palace, Hill, 92, 80, -P.Right);
            for (int j = 0; j < 3; j++) for (int i = 0; i < 9; i++) { var at = L(-.02f, .28f) + P.Right * (i - 4.2f) * 96 + P.Ahead * (j * 62 + 8 + (i - 4.2f) * 9.5f); if (Free(at, 24) && Dry(at, 88, 48)) P.Plot(j == 0 && i is 3 or 4 ? Zone.Middle : Zone.Low, at, 86, 46, -P.Ahead); } foreach (var (x, y) in new[] { (.90f, -.06f), (.99f, -.12f), (-1.08f, -.02f), (-.10f, 1.40f), (.16f, 1.42f) }) if (Dry(L(x, y), 80, 40)) P.Plot(Zone.Low, L(x, y), 80, 46, -P.Ahead);
            Road(20, (-.62f, .06f), (-.30f, .06f), (-.02f, .085f), (.22f, .11f), (.44f, .15f)); Road(8, (-.56f, .22f), (-.30f, .235f), (.0f, .26f), (.34f, .315f)); Road(8, (-.50f, .28f), (-.2f, .305f), (.2f, .35f), (.42f, .38f)); Road(8, (-.02f, .20f), (-.03f, .34f), (-.02f, .46f)); Road(7, (.90f, -.08f), (.93f, .06f), (.94f, .16f)); void Over(Vector2 u, Vector2 v) { P.allowed = p => P.Bare(p) > 1.6f; var d = (v - u).Normalized(); float s = 0, t = u.DistanceTo(v); while (s < t && P.Bare(u + d * (s + 4)) > 2.4f) s += 4; while (t > s && P.Bare(u + d * (t - 4)) > 2.4f) t -= 4; P.Bridges.Add((u + d * s, u + d * t, 9, P.Bare(u + d * s), P.Bare(u + d * t))); } Over(L(-.55f, .16f), L(-.86f, .0f)); Over(L(.46f, .20f), L(.86f, .12f));
        }
        Vector2 Axis => P.Right;
        public override bool Fill(Block b)
        {
            b.Green = .7f; b.Paved = .15f; if (b.Zone is Zone.Low or Zone.Middle) { var s = P.Right; for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 2; i++) if (P.Chance(.92f)) P.Solid(P.Chance(.5f) ? "gray_row_a" : "gray_row_b", b.Mid + s * (i * 41 - 20.5f) + P.Ahead * e * 12.5f, P.Ahead * e, 1, P.Pick(Look.LowWalls) * P.Rand(.85f, 1.15f)); return true; }
            if (b.Zone != Zone.Palace) return false; b.Green = .9f; P.Solid("villa_c", b.Mid, -P.Right, 1.2f, Look.HighWalls[0]); for (int i = 0; i < 9; i++) P.Tree(Turned(b.Mid, i * 40, 46), P.Rand(.9f, 1.4f)); Say(Zone.Palace, b.Mid, 50, 26, "Summer house", "A Gold family comes here for three weeks a year, for the quiet. Forty people keep it quiet."); return true;
        }
        public override void Build()
        {
            P.Build(); for (int i = 0; i < 6; i++) { var at = P.Local(-420 + i * 168, .34f * R + 196 + (i - 2.5f) * 15); if (Dry(at, 70, 40, 8)) P.Solid(i % 3 == 2 ? "silo_b" : "silo_a", at, -P.Ahead, i % 3 == 2 ? 1.35f : 1.5f, Look.MiddleWalls[i % 3]); } for (int i = 0; i < 5; i++) { var at = P.Local(-.10f * R - 260 + i * 150, 1.45f * R + 30); if (Dry(at, 60, 40, 8)) P.Solid("silo_a", at, -P.Ahead, 1.6f, Look.MiddleWalls[i % 3]); } foreach (var (x, y) in new[] { (-1.02f, -.22f), (.92f, -.20f) }) P.Solid("silo_b", L(x, y), -P.Ahead, 1.2f, Look.MiddleWalls[0]); Say(Zone.Works, L(-.05f, .55f), 260, 80, "The silos", "Grain for a bad year. In a bad year the Grays who guard them are told not to look at who comes.");
            foreach (var (x, y, s) in stacks) P.Put("sea_stack", L(x, y), x * 9, s * 1.15f, -5); P.Put("rock_c", L(.35f, -.03f), 1, new Vector3(3.4f, 1.1f, 3), Look.Rock, -9); P.Put("beacon", L(.35f, -.03f), Face(-P.Ahead), Vector3.One * 1.25f, Colors.White, 7);
            foreach (var (x, y, t) in new[] { (-.17f, -.16f, .2f), (.10f, -.09f, -.1f), (.13f, -.27f, .4f), (-.02f, -.62f, .1f), (.62f, -.12f, 1.1f), (-.62f, -.24f, .9f), (.30f, -.78f, -.3f) }) P.Put("fish_ring", L(x, y), Face(P.Ahead) + t, Vector3.One * 1.05f, Look.LowWalls[1], 0); foreach (var (x, y) in new[] { (-.34f, -.12f), (.24f, -.12f), (-.34f, -.72f), (.66f, -.62f), (1.3f, -.7f), (-1.2f, -.6f) }) P.Put("kelp_lines", L(x, y), Face(P.Ahead) + x * .3f, Vector3.One, new Color("7a8a3c"), 0);
            // A pier for the farmers, and their huts beside it.
            for (int i = 0; i < 10; i++) { var at = L(-.44f + i * .088f, -.005f + .013f * i - .03f * MathF.Sin(i * 1.7f)); if (P.Bare(at) < 2 && P.Bare(at) > -9) P.Solid("stilt_shack", at, -P.Ahead, 1, P.Pick(Look.LowWalls)); }
        }
        public override void Shape(CityMesh m, bool low)
        {
            // A long wall of names in the square. There is room left on it.
            var at = L(-.02f, .16f) + P.Ahead * 26; float y = P.Bare(at); m.Mark = new(1, .3f, 0, 0); for (int i = -4; i <= 4; i++) { var p = at + P.Right * i * 6.2f - P.Ahead * MathF.Abs(i) * 1.1f; m.Box(new(p.X, y + 2.2f, p.Y), new(5.8f, 4.4f, .8f), -P.Ahead, i % 2 == 0 ? "marble" : "ashlar"); }
        }
        public override void Spread() { for (int i = 0; i < 900; i++) { var p = L(P.Rand(-2, 2.2f), P.Rand(-.4f, 1.9f)); if (P.Bare(p) > 4 && Hills(p, 130) > .56f && Free(p, 6) && Clear(p, 5) && !P.Blocked(p)) P.Tree(p, P.Rand(.6f, 1.2f)); } }
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); foreach (var (x, y, s) in stacks) life.Smoke(new Vector3(L(x, y).X, 1, L(x, y).Y) - Fore * 16 * s, 12 * s, 14, 6, new(.9f, .94f, .96f, .45f), 6, 0, 1.6f); c.Lane("ferry", There(t => L(-.9f + 1.9f * t, -.18f - .34f * MathF.Sin(t * 3)), 20, 0), 420, 4, 3000); foreach (var (x, y) in new[] { (-.17f, -.16f), (.10f, -.09f), (.13f, -.27f) }) c.Gathering(new(L(x, y).X, 1.05f, L(x, y).Y), Zone.Fields, 6, 0, 3); foreach (var b in P.Blocks.Where(b => b.Zone == Zone.Low && b.Seed < .35f)) life.Smoke(P.At(b.Corners[0].Lerp(b.Mid, .4f)) + new Vector3(0, 9, 0), 1.6f, 22, 11, new(.75f, .75f, .77f, .4f), 7, 0, .8f);
            c.Gathering(On(L(-.02f, .16f) + P.Ahead * 15), Zone.Low, 24, 2, 12);
        }
        public override bool Cars => false; public override IReadOnlyList<Stop> Stops() => [View(.02f, .16f, 9, 7, 560) with { Lift = 24, Floor = p => Math.Max(P.Y(p), 3), Widest = 2200 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "gray_row_a" or "gray_row_b" => ("House of a Gray family", "A flag for every child who serves. Some doors have three, and some have a black band around them."), "fish_ring" => ("Sea farm", "Two rings of nets. Someone walks around them all night, because the seals are clever."), "kelp_lines" => ("Weed lines", "It is dried, pressed, and called bread farther north."), "sea_stack" => ("Sea stack", "The rest of an island that did not hold."), "beacon" => ("Beacon", "It still burns, though ships have not needed it for four hundred years."), "silo_a" or "silo_b" => ("Grain silo", "Grain for a bad year, and Grays who guard it from the people who grew it."), "stilt_shack" => ("Hut of a sea farmer", "The tide comes in under the floor. You hear it all night."), _ => base.Tell(model) };
    }

    /// <summary>Europe: an old capital on both sides of a slow river. Stone houses around courts, bridges with statues, the great stage, a gate of victory, and ruins that nobody has cleared.</summary>
    sealed class Capital(CityPlan plan) : Inner(plan)
    {
        const float Half = 58; float Middle(float x) => -.30f * R + 62 * MathF.Sin(x / 330 + .6f) + (x > 0 ? x * x / R * .62f : x * x / R * .10f); float Lean(float x) => (Middle(x + 6) - Middle(x - 6)) / 12; float Off(float x, float y) => Math.Abs(y - Middle(x)) / MathF.Sqrt(1 + Lean(x) * Lean(x));
        Vector2 Star => L(0, .36f); Vector2 Stage => L(-.30f, .02f); static readonly float[] bridges = [-.62f, -.30f, 0, .30f, .60f];
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; P.level.Add((Star, 150, 9)); }
        public override float Land(Vector2 p) { var (x, y) = Axes(p); float off = Off(x, y), h = 8 + 26 * Smooth(R * .5f, R * 1.4f, y) * Hills(p, 700) + 150 * Smooth(R * 1.7f, R * 4, p.Length()) * Hills(p, 1700); h = P.Leveled(p, h); return Mathf.Lerp(-8, h, Smooth(Half - 5, Half + 6, off)); }
        public override bool Inside(Vector2 p) => p.Length() < R * 1.02f;
        public override void Lay()
        {
            P.Plot(Zone.Plaza, L(0, .02f), 118, 118, -P.Ahead); P.Plot(Zone.Palace, L(.30f, .16f), 150, 118, -P.Ahead); P.Plot(Zone.Market, L(-.32f, -.52f), 118, 84, P.Ahead); P.Plot(Zone.Barracks, L(.34f, -.60f), 160, 112, P.Ahead); P.Plot(Zone.Port, L(-.86f, .06f), 160, 116, P.Right); P.Plot(Zone.Mine, L(.66f, .70f), 150, 110, -P.Right); P.Plot(Zone.Park, Stage, 132, 150, -P.Ahead);
            const float w = 124; for (int i = -8; i <= 8; i++) for (int j = -8; j <= 8; j++)
            {
                var at = P.Local(i * w, j * w + 20); var (x, y) = Axes(at); float d = at.Length() / R; if (d > 1.02f || !Free(at, 34) || at.DistanceTo(Star) < 172 || Off(x, y) < Half + 72 || at.DistanceTo(Stage) < 150 || !Dry(at, 100, 100, 9)) continue; bool old = Hills(at, 300) > .56f && d > .22f;
                P.Plot(old ? Zone.Fields : d < .42f ? Zone.High : d < .78f ? Zone.Middle : Zone.Low, at, w - 22, w - 22, -P.Ahead);
            }
            P.allowed = p => p.Length() < R * 1.06f && P.Bare(p) > P.Water + 1.5f && p.DistanceTo(Star) > 118 && Blocks.All(b => p.DistanceTo(b.Mid) > Math.Min(b.Wide, b.Deep) * .5f); for (int i = -8; i <= 8; i++) { float c = (i - .5f) * w; P.Line(t => P.Local(c, Mathf.Lerp(-R, R, t)), 1, 13, 120); P.Line(t => P.Local(Mathf.Lerp(-R, R, t), c + 20), 1, 13, 120); }
            foreach (int e in new[] { -1, 1 }) P.Streets.Add(new([.. Enumerable.Range(0, 60).Select(i => { float x = (i / 59f * 2 - 1) * R * .98f; var n = new Vector2(-Lean(x), 1).Normalized() * e * (Half + 22); return P.Local(x + n.X, Middle(x) + n.Y); }).Where(q => q.Length() < R * 1.04f)], 20)); Road(34, (0, -1.4f), (0, -.62f), (0, (Middle(0) - Half - 12) / R)); Road(34, (0, (Middle(0) + Half + 12) / R), (0, -.045f)); Road(34, (0, .085f), (0, .24f)); Road(34, (0, .48f), (0, .78f), (0, 1.3f)); Arc(Star, 132, -180, 180, 26); foreach (float a in new[] { -135f, -60, 60, 135 }) P.Streets.Add(new([Turned(Star, a, 140), Turned(Star, a, 260), Turned(Star, a, 420)], 24));
        }
        List<Block> Blocks => P.Blocks;
        public override bool Fill(Block b)
        {
            var f = -P.Ahead; var s = Side(f); if (b.Mid.DistanceTo(Stage) < 2) { b.Paved = 1; b.Green = 0; P.Solid("opera", Stage, f, 1.18f, Look.HighWalls[2]); Say(Zone.Park, Stage, 74, 74, "The great stage", "They sang here before there were Colors. A Violet who fills this house once is remembered for life."); return true; }
            if (b.Zone == Zone.Fields) { b.Green = .85f; b.Paved = .3f; if (b.Seed < .75f) P.Solid("ruin", b.Mid + s * 4, b.Seed < .4f ? f : s, new Vector3(1.25f, .8f + b.Seed * .6f, 1.25f), Look.LowWalls[1]); for (int i = 0; i < 12; i++) P.Tree(b.At(P.Rand(.04f, .96f), P.Rand(.04f, .96f)), P.Rand(.8f, 1.5f)); Say(Zone.Park, b.Mid, 40, 26, "Ruin", "Bombs, seven hundred years ago. The new masters wanted people to see it for a while, and then forgot it."); return true; }
            if (b.Zone is not (Zone.High or Zone.Middle or Zone.Low)) return false; b.Paved = .8f; b.Green = 0; if (b.Seed > .93f && b.Zone != Zone.Low && b.Mid.DistanceTo(Stage) > 300) { P.Solid("old_tower", b.Mid, f, 1.05f, Look.LowWalls[2]); return true; }
            for (int i = 0; i < 4; i++) P.Solid("old_block", b.Mid + s * (i % 2 * 50 - 25) + f * (i / 2 * 50 - 25), i / 2 == 0 ? -f : f, new Vector3(1.02f, P.Rand(.78f, 1.12f) * (b.Zone == Zone.High ? 1.12f : b.Zone == Zone.Low ? .8f : 1), 1.02f), P.Pick(b.Zone == Zone.High ? Look.HighWalls : Look.MiddleWalls) * P.Rand(.9f, 1.08f)); return true;
        }
        public override void Build()
        {
            P.Build(); P.Solid("great_arch", Star, -P.Ahead, 1.5f, Look.HighWalls[0]); Say(Zone.High, Star, 60, 70, "Gate of victory", "It was built for a victory over somebody. The Society took the name off and kept the horses."); foreach (int e in new[] { -1, 1 }) P.Solid("victor", L(0, .02f) + P.Right * e * 46 - P.Ahead * 40, -P.Ahead, .9f, Look.HighWalls[1]);
            foreach (float a in bridges) { float x = a * R, l = Lean(x); var n = (P.Ahead - P.Right * l).Normalized(); var at = P.Local(x, Middle(x)); P.Put("stone_bridge", at, Face(Side(n)), new Vector3(1.12f, .78f, a == 0 ? 1.7f : 1), Look.MiddleWalls[1], 0); P.Streets.Add(new([at - n * (Half + 30), at - n * (Half + 6)], a == 0 ? 30 : 17)); P.Streets.Add(new([at + n * (Half + 6), at + n * (Half + 30)], a == 0 ? 30 : 17)); }
            Sprawl(["old_block", "old_block", "old_block", "old_block", "old_tower"], 1700, 1.05f, 2.7f, p => { var (x, y) = Axes(p); return Off(x, y) > Half + 40 && Hills(p, 340) < .55f && y > -R * 1.5f; }, .7f, .95f, Look.MiddleWalls);
        }
        public override void Shape(CityMesh m, bool low)
        {
            // Quays of stone, with steps down to the water.
            m.Mark = new(.9f, .7f, 0, 0); for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 90; i++) { Vector3 Q(int k, float up, float o) { float x = (k / 90f * 2 - 1) * R * 1.05f; var n = new Vector2(-Lean(x), 1).Normalized() * e * (Half + o); var p = P.Local(x + n.X, Middle(x) + n.Y); return new(p.X, up, p.Y); } var (a, b) = e > 0 ? (i, i + 1) : (i + 1, i); m.Quad(Q(b, -3, -3), Q(a, -3, -3), Q(a, 9.4f, -2), Q(b, 9.4f, -2), "ashlar"); m.Quad(Q(b, 9.4f, -2), Q(a, 9.4f, -2), Q(a, 9.4f, 3), Q(b, 9.4f, 3), "marble"); m.Quad(Q(a, 7, 3), Q(b, 7, 3), Q(b, 9.4f, 3), Q(a, 9.4f, 3), "marble"); }
        }
        public override void Spread() { for (int i = 0; i < 2600; i++) { var p = L(P.Rand(-3, 3), P.Rand(-1.2f, 3.4f)); if (Inside(p) || P.Bare(p) < 4 || Hills(p, 340) < .54f) continue; P.Tree(p, P.Rand(1.1f, 2)); } for (int i = 0; i < 130; i++) { float x = (i / 129f * 2 - 1) * R * .95f; foreach (int e in new[] { -1, 1 }) { var n = new Vector2(-Lean(x), 1).Normalized() * e * (Half + 9); var q = P.Local(x + n.X, Middle(x) + n.Y); if (P.Bare(q) > 4 && !P.Blocked(q) && bridges.All(b => Math.Abs(b * R - x) > 20)) P.Tree(q, .9f); q += (P.Right * n.X + P.Ahead * n.Y).Normalized() * 28; if (P.Bare(q) > 4 && !P.Blocked(q) && Clear(q, 4)) P.Tree(q, 1.1f); } } }
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); foreach (float a in bridges) { float x = a * R; var n = (P.Ahead - P.Right * Lean(x)).Normalized(); var at = P.Local(x, Middle(x)); c.Walkway(new Vector3[] { new(at.X - n.X * 66, 10.3f, at.Y - n.Y * 66), new(at.X + n.X * 66, 10.3f, at.Y + n.Y * 66) }, Zone.Middle, 40, a == 0 ? 9 : 5.5f); } Vector2 River(float t) { float x = Mathf.Lerp(-1.1f, .95f, t) * R; return P.Local(x, Middle(x)); } c.Lane("river_barge", There(River, 20, 0), 700, 3, 3000, .55f); c.Lane("ferry", There(River, 34, 0), 460, 3.4f, 3000, .7f);
            c.Gathering(On(Stage - P.Ahead * 84), Zone.High, 90, 2, 26); c.Gathering(On(Star), Zone.High, 60, 30, 70);
        }
        public override Color Leaf => new[] { new Color("c0762a"), new Color("d49a34"), new Color("8f7a34"), new Color("a8562a") }[P.rng.Next(4)]; public override bool Trams => false; public override IReadOnlyList<Stop> Stops() => [View(-.03f, .03f, 7, 11.5f, 660) with { Widest = 2300 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "old_block" => ("House of the old capital", "Five floors around a court. Someone in there is always practicing scales."), "stone_bridge" => ("Old bridge", "Six pillars and twelve statues. Three of them still have their first head."), "old_tower" => ("Two towers", "A church of a faith that nobody may name any more. It is kept for the echo."), "victor" => ("Column", "She holds a wreath out to whoever rules this year."), "ruin" => ("Ruin", "Trees grow on the second floor."), _ => base.Tell(model) };
    }
}
