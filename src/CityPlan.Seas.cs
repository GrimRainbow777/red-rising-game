using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Mars by the water: the port of Chryse, the slipways of Acidalia, the lake of Argyre and the holes in the sea of Utopia. And the white hills of Elysium.</summary>
public sealed partial class CityPlan
{
    /// <summary>Chryse: a round harbor with one unbroken front of narrow counting-houses around it, five quays full of goods, and the silver towers of the Exchange behind.</summary>
    sealed class Chryse(CityPlan plan) : Mars(plan)
    {
        const float Basin = 340; Vector2 Mid => L(0, -.26f); static readonly float[] quays = [-88, -44, 0, 44, 88];
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; foreach (float a in quays) Quay(Turned(Mid, a, Basin + 14), Turned(Mid, a, Basin - (a == 0 ? 150 : 205)), a == 0 ? 52 : 40, 7); }
        public override float Land(Vector2 p) { var (x, y) = Axes(p); float d = p.DistanceTo(Mid), t = Math.Min(d - Basin, y + .47f * R + 20 * MathF.Sin(x / 170) - .08f * Math.Abs(x)); return 7 * Smooth(-3, 9, t) - 20 * Smooth(8, -60, t) + 34 * Smooth(230, 900, d - Basin) * Smooth(0, 200, t) + 300 * Smooth(R * 1.7f, R * 5, d) * Hills(p, 1700) * Smooth(0, 700, t); }
        public override void Lay()
        {
            Arc(Mid, Basin + 20, -112, 112, 24); Arc(Mid, Basin + 104, -110, 110, 20); Arc(Mid, Basin + 222, -106, 106, 20); Arc(Mid, Basin + 340, -100, 100, 14); for (int i = -24; i < 24; i++) P.aprons.Add((Turned(Mid, i * 5, Basin + 56), Turned(Mid, i * 5 + 5, Basin + 56), 46)); for (int i = -5; i <= 5; i++) P.Streets.Add(new([Turned(Mid, i * 20, Basin + 24), Turned(Mid, i * 20, Basin + (i % 2 == 0 ? 460 : 340))], i == 0 ? 30 : 13)); P.Streets.Add(new([Turned(Mid, 0, Basin + 460), Turned(Mid, 0, Basin + 1100)], 24));
            Zone[] ring = [Zone.Port, Zone.Middle, Zone.Mine, Zone.Middle, Zone.High, Zone.Palace, Zone.Plaza, Zone.High, Zone.Market, Zone.Middle, Zone.Barracks, Zone.Works]; for (int i = 0; i < 11; i++) { int k = i - 5; var z = k switch { 0 => Zone.Plaza, -4 => Zone.Port, 3 => Zone.Barracks, -2 => Zone.Market, 4 => Zone.Mine, -5 or 5 => Zone.Works, -1 or 1 => Zone.High, _ => Zone.Middle }; if (k == 0) { P.Plot(Zone.Palace, Turned(Mid, 0, Basin + 164), 164, 96, -P.Ahead); continue; } P.Plot(z, Turned(Mid, k * 20 + (k > 0 ? 0 : 0), Basin + 163), 152, 98, Mid - Turned(Mid, k * 20, Basin)); }
            Belt(Mid, Basin + 281, -100, 100, 22, 84, 98, i => i is 10 ? Zone.Plaza : i is 11 ? Zone.Middle : i % 6 == 2 ? Zone.High : Zone.Middle); Belt(Mid, Basin + 402, -92, 92, 24, 88, 96, i => i % 7 == 3 ? Zone.Works : Zone.Low);
        }
        public override string? Role(Zone z, float edge) => z == Zone.High ? P.Chance(.6f) ? "high_house" : "high_hall" : null;
        public override bool Fill(Block b)
        {
            if (b.Zone != Zone.Palace) return false; b.Paved = 1; var f = -P.Ahead; P.Solid("market_hall", b.Mid + f * 8, f, new Vector3(1.5f, 1.8f, 1.2f), Look.HighWalls[0]); foreach (int e in new[] { -1, 1 }) { P.Solid("spire_b", b.Mid + P.Right * e * 62 - f * 14, f, new Vector3(.82f, 1.02f, .82f), new Color("c6ced6")); } P.Solid("spire_c", b.Mid - f * 34, f, new Vector3(.8f, 1.65f, .8f), new Color("d3dae0")); Say(Zone.Palace, b.Mid, 80, 120, "The Exchange", "One bell rings here in the morning, and the price of helium-3 changes on eight worlds."); return true;
        }
        public override void Build()
        {
            P.Build(); Color[] fronts = [new("e6e2d8"), new("c9d2d8"), new("d8c3a0"), new("b9c4c2"), new("d9b7a2"), new("aebccb"), new("efe9dc")]; int n = 0;
            for (float a = -108; a <= 108; a += 7.55f, n++) { if (Math.Abs(a) < 6) continue; var p = Turned(Mid, a, Basin + 62); P.Solid("count_house", p, Mid - p, new Vector3(1.14f, 1.1f + .35f * ((n * 7) % 5) / 5f, 1.2f), fronts[n * 3 % 7]); }
            Color[] goods = [new("a8472c"), new("3f6b80"), new("b98a34"), new("8a8f94"), new("56684a")]; foreach (float a in quays)
            {
                float reach = a == 0 ? 140 : 195; var d = (Turned(Mid, a, 1) - Mid).Normalized(); var s = Side(d); Vector2 Q(float along, float side) => Mid + d * (Basin - along) + s * side; if (a != 0) P.Solid("dock_crane", Q(reach - 40, 0), s, .85f, new Color("c0912f")); else P.Put("statue", Q(118, 0), Face(-d), 3.2f, 7);
                for (int i = 0; i < 14; i++) P.Put("containers", Q(20 + i / 2 * 21, (i % 2 * 2 - 1) * (a == 0 ? 17 : 10)), Face(d), new Vector3(.75f, i % 3 == 0 ? 1.6f : .8f, .75f), goods[(i * 3 + (int)a + 90) % 5], 7);
                for (int i = 0; i < 5; i++) foreach (int e in new[] { -1, 1 }) { var q = Q(40 + i * 34, e * (a == 0 ? 36 : 31)); if (P.Chance(.75f)) P.Put(P.Chance(.6f) ? "sail_barge" : "ferry", q, Face(s * e), Vector3.One * 1.05f, Colors.White, 0); }
            }
            foreach (int e in new[] { -1, 1 }) { var p = Turned(Mid, e * 127, Basin + 120); if (P.Bare(p) > 3) P.Solid("launch_tower", p, -P.Ahead, 1.35f, Look.HighWalls[1]); }
        }
        public override void Shape(CityMesh m, bool low) => Kerb(m, 48, t => Turned(Mid, t * 236 - 118, Basin - 3), t => Turned(Mid, t * 236 - 118, Basin + 12), 7.3f);
        public override void People(CityPeople c, CityLife life) { base.People(c, life); foreach (float a in quays) c.Walkway([.. Enumerable.Range(0, 9).Select(i => { var p = Turned(Mid, a, Basin - 6 - i * (a == 0 ? 15 : 22)); return new Vector3(p.X, 7.1f, p.Y); })], Zone.Port, 16, 3); c.Lane("ferry", [.. Enumerable.Range(0, 48).Select(i => { var p = Mid - P.Ahead * (190 + 330 * MathF.Cos(i * MathF.Tau / 48)) + P.Right * 74 * MathF.Sin(i * MathF.Tau / 48); return new Vector3(p.X, .2f, p.Y); })], 170, 6, 3000, 1.2f); foreach (int e in new[] { -1, 1 }) { var p = Turned(Mid, e * 127, Basin + 120); c.Lane("shuttle", [.. Enumerable.Range(0, 32).Select(i => { float t = i / 31f; return new Vector3(p.X, 170 + 2600 * t * t, p.Y) + new Vector3(P.Ahead.X, 0, P.Ahead.Y) * 1600 * t + new Vector3(P.Right.X, 0, P.Right.Y) * e * 300 * t; })], 900, 44, 6000, 2.2f, 0, true); } }
        public override IReadOnlyList<Stop> Stops() => [View(0, -.16f, 0, 15, 900) with { Lift = 10, Floor = p => Math.Max(P.Y(p), 3) }];
        public override (string Name, string Text)? Tell(string model) => model switch { "count_house" => ("Counting-house", "Silvers sit behind these windows. Each floor owns the one below it."), "containers" => ("Goods", "Weighed twice, taxed three times, and still lighter than when they left the mine."), "launch_tower" => ("Launch tower", "What is sold in the morning leaves for Phobos before noon."), _ => base.Tell(model) };
    }

    /// <summary>Acidalia: a bow of narrow islands in a gray, rough sea. On each of them hulls stand on slipways with their bows to the water.</summary>
    sealed class Acidalia(CityPlan plan) : Mars(plan)
    {
        /// <summary>The islands along the bow: angle from its middle, half their length and half their width.</summary>
        static readonly (float A, float Long, float Wide)[] isles = [(-62, 150, 78), (-33, 170, 88), (0, 280, 112), (33, 170, 86), (60, 150, 80), (86, 120, 66)]; const float Bow = 900; Vector2 Hub => L(.16f, -1.02f);
        static readonly (float X, float Y, float S)[] rocks = [(-1.5f, .9f, 60), (.55f, .95f, 46), (1.7f, 1.4f, 120), (-.8f, 1.5f, 90), (-1.9f, -.2f, 40), (.1f, 1.9f, 130), (1.35f, -.72f, 22), (-.62f, -.80f, 16)];
        Vector2 At(int i, float along, float outward) { var (a, _, _) = isles[i]; var m = Turned(Hub, a, Bow); var o = (m - Hub).Normalized(); return m + o * outward + Side(o) * along; }
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; }
        public override float Land(Vector2 p)
        {
            float y = -34; for (int i = 0; i < isles.Length; i++) { var (a, len, wide) = isles[i]; var m = Turned(Hub, a, Bow); var o = (m - Hub).Normalized(); var d = p - m; float e = MathF.Pow(MathF.Pow(Math.Abs(d.Dot(Side(o))) / len, 3.2f) + MathF.Pow(Math.Abs(d.Dot(o)) / wide, 3.2f), 1 / 3.2f) + .10f * (Ridges(p, 70, 3) - .4f); y = Math.Max(y, 8 * Smooth(1.05f, .97f, e) - 34 * Smooth(1.02f, 1.5f, e) + 14 * Smooth(.72f, 1, d.Dot(o) / wide) * Smooth(1.0f, .9f, e) * Hills(p, 60, 3)); }
            foreach (var (x, z, s) in rocks) { float e = p.DistanceTo(L(x, z)) / s + .3f * (Ridges(p, 50, 3) - .4f); y = Math.Max(y, s * (.45f * Smooth(1.1f, .2f, e) - .5f * Smooth(.9f, 1.8f, e))); } return y;
        }
        public override void Lay()
        {
            Zone[][] on = [[Zone.Low, Zone.Barracks], [Zone.Market, Zone.Low, Zone.Low], [Zone.Low, Zone.Middle, Zone.Palace, Zone.Plaza, Zone.Middle], [Zone.Low, Zone.Port], [Zone.Low, Zone.Mine], [Zone.Works, Zone.Low]];
            for (int i = 0; i < isles.Length; i++) { var (_, len, wide) = isles[i]; var z = on[i]; float w = len * 1.66f / z.Length; for (int k = 0; k < z.Length; k++) { float x = (k - (z.Length - 1) / 2f) * w; P.Plot(z[k], At(i, x, wide * .36f), Math.Min(w - 10, 144), wide * .92f, Hub - At(i, 0, 0)); } P.Streets.Add(new([.. Enumerable.Range(0, 7).Select(k => At(i, (k / 3f - 1) * len * .93f, -wide * .20f))], 13)); }
            for (int i = 0; i + 1 < isles.Length; i++) { var a = At(i, isles[i].Long * .93f, -isles[i].Wide * .2f); var b = At(i + 1, -isles[i + 1].Long * .93f, -isles[i + 1].Wide * .2f); P.Bridges.Add((a, b, 13, P.Bare(a), P.Bare(b))); P.Streets.Add(new([a, b], -18)); }
        }
        public override string? Role(Zone z, float edge) => z is Zone.Low ? P.Pick(new[] { "workshop_a", "workshop_c", "tenement_c" }) : z == Zone.Middle ? "block_e" : null;
        public override void Build()
        {
            P.Build(); for (int i = 0; i < isles.Length; i++)
            {
                var (_, len, wide) = isles[i]; var o = (At(i, 0, 1) - At(i, 0, 0)).Normalized(); if (i == 2) continue; int n = i is 1 or 3 ? 3 : 2; for (int k = 0; k < n; k++) { float x = (k - (n - 1) / 2f) * 104; var p = At(i, x, -wide * .92f - 26); P.Hulls.Add((new(p.X, 17, p.Y), Face(-o), 126, .25f + .2f * ((i + k * 2) % 4))); P.Solid("goliath", At(i, x, -wide * .70f), -o, new Vector3(.62f, .72f, .8f), new Color("b5822f")); }
            }
            // The flagship of somebody's fleet lies along the shore of the great island.
            var u = (At(2, 1, 0) - At(2, 0, 0)).Normalized(); var hull = At(2, 0, -isles[2].Wide - 46); P.Hang("hull_ribs", new(hull.X, 42, hull.Y), Lengthwise(new(u.X, 0, u.Y)), 1.75f, new Color("a4a9ae")); foreach (float x in new[] { -190f, -64f, 64f, 190f }) P.Put("goliath", At(2, x, -isles[2].Wide - 46), Face(u), new Vector3(1.05f, 1.35f, 1.1f), new Color("b5822f"), -8);
            Say(Zone.Works, hull, 150, 90, "The great slip", "Four years, nine thousand workers, and one bottle at the end of it.");
            for (int i = 0; i < 44; i++) { int k = i % isles.Length; var p = At(k, P.Rand(-.9f, .9f) * isles[k].Long, isles[k].Wide + P.Rand(8, 44)); if (P.Bare(p) is < 1 and > -26) P.Put("stilt_shack", p, Face(Hub - p) + P.Rand(-.3f, .3f), new Vector3(.8f, 1, .8f), P.Pick(Look.LowWalls), -5); }
            for (int i = 0; i < 420; i++) { int k = i % isles.Length; var p = At(k, P.Rand(-1, 1) * isles[k].Long, P.Rand(.5f, .98f) * isles[k].Wide); if (P.Bare(p) > 4 && P.Blocks.All(b => p.DistanceTo(b.Mid) > Math.Min(b.Wide, b.Deep) * .62f)) P.Put("cypress", p, i, P.Rand(.8f, 1.5f)); }
        }
        public override void Shape(CityMesh m, bool low)
        {
            for (int i = 0; i < isles.Length; i++) { var (_, len, wide) = isles[i]; var o = (At(i, 0, 1) - At(i, 0, 0)).Normalized(); if (i == 2) { var h = At(2, 0, -wide - 46); m.Mark = new(.8f, .6f, 0, 0); m.Box(new(h.X, 1, h.Y), new(520, 14, 78), o, "concrete", "concrete"); for (int k = 0; k < 9; k++) { var q = At(2, (k - 4) * 52, -wide - 46); m.Box(new(q.X, 14, q.Y), new(7, 16, 62), o, "rust"); } continue; } int n = i is 1 or 3 ? 3 : 2; for (int k = 0; k < n; k++) { float x = (k - (n - 1) / 2f) * 104; var a = At(i, x, -wide * .55f); var b = At(i, x, -wide - 100); m.Mark = new(.8f, .6f, 0, 0); m.Bar(new(a.X, 7, a.Y), new(b.X, -5, b.Y), 32, 6, "concrete"); foreach (int e in new[] { -1, 1 }) { var s = Side(o) * e * 9; m.Bar(new(a.X + s.X, 11, a.Y + s.Y), new(b.X + s.X, -1, b.Y + s.Y), 1.4f, 2, "rust"); } } }
        }
        public override void People(CityPeople c, CityLife life) { base.People(c, life); foreach (var (at, yaw, len, _) in P.Hulls) { life.Shine(at + new Vector3(MathF.Sin(yaw) * -30, 9, MathF.Cos(yaw) * -30), 8, new(.75f, .88f, 1, .95f)); life.Smoke(at + new Vector3(MathF.Sin(yaw) * 20, 8, MathF.Cos(yaw) * 20), 1.2f, -14, 2.2f, new(1, .8f, .45f, .5f), 5, 1, 2.4f); } foreach (var (x, y, s) in rocks) life.Smoke(On(L(x, y) - P.Ahead * s * .7f) with { Y = 1 }, 12, 18, 5, new(.85f, .9f, .95f, .35f), 6, 0, 1.6f); }
        public override IReadOnlyList<Stop> Stops() => [View(-.06f, -.02f, -20, 17, 760) with { Lift = 0, Floor = p => Math.Max(P.Y(p), 6) }];
        public override (string Name, string Text)? Tell(string model) => model switch { "stilt_shack" => ("Shack on poles", "The yard builds ships for the whole fleet. For the people who do it there was no wood left."), "hull_ribs" => ("The great slip", "Four years, nine thousand workers, and one bottle at the end of it."), "goliath" => ("Yard crane", "It carries a whole engine as if it were a loaf."), _ => base.Tell(model) };
    }

    /// <summary>Argyre: an old crater with a round lake in it. Barracks climb its sides on rings of terraces like the seats of a theater, and all of them look at the fort in the water.</summary>
    sealed class Argyre(CityPlan plan) : Mars(plan)
    {
        const float Lake = 330;
        public override float SnowLine => 120;
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; }
        public override float Land(Vector2 p)
        {
            float d = p.Length(), a = MathF.Atan2(p.Y, p.X), t = d - Lake, k = d / (R * 1.62f * (1 + .05f * MathF.Sin(a * 3) + .03f * MathF.Sin(a * 8))), h = 6 * Smooth(-3, 9, t) - 22 * Smooth(6, -70, t) + 17 * Smooth(150, 160, t) + 17 * Smooth(282, 292, t) + 17 * Smooth(414, 424, t); h += 330 * (k < 1 ? MathF.Pow(Smooth(.60f, 1, k), 1.4f) : Mathf.Lerp(.35f, 1, MathF.Exp(-(k - 1) * 3))) * (.65f + .6f * Ridges(p, 520)); if (d < 130) h = Math.Max(h, 12 * Smooth(94, 84, d) - 22 * Smooth(88, 126, d)); return h + Far(p, 500);
        }
        public override bool Inside(Vector2 p) => p.Length() < R * .97f;
        public override void Lay()
        {
            foreach (var (off, w) in new[] { (18f, 24f), (172f, 20f), (304f, 14f) }) Arc(P.Centre, Lake + off, 0, 360, w); for (int i = 0; i < 8; i++) P.Streets.Add(new([Turned(P.Centre, i * 45 + 22.5f, Lake + 24), Turned(P.Centre, i * 45 + 22.5f, Lake + (i == 3 ? 900 : 430))], i == 3 ? 24 : 15));
            Zone[] first = [Zone.Barracks, Zone.Works, Zone.Middle, Zone.Market, Zone.Works, Zone.Works, Zone.Barracks, Zone.Plaza, Zone.Works, Zone.Mine, Zone.Works, Zone.Works, Zone.Barracks, Zone.Works, Zone.Port, Zone.Works]; for (int i = 0; i < 16; i++) { var at = Turned(P.Centre, i * 22.5f + 11.25f, Lake + 94); P.Plot(first[i], at, 138, 106, -at); }
            Belt(P.Centre, Lake + 228, 0, 360, 32, 88, 92, i => i % 8 == 5 ? Zone.Middle : Zone.Works); Belt(P.Centre, Lake + 360, 0, 360, 32, 104, 84, i => i % 3 == 0 ? Zone.Low : Zone.Works); P.Plot(Zone.Palace, P.Centre, 104, 104, -P.Ahead);
            var shore = Turned(P.Centre, 157.5f, Lake + 4); var isle = Turned(P.Centre, 157.5f, 80); P.Bridges.Add((isle, shore, 12, 11, 6)); P.Streets.Add(new([isle, shore], -16));
        }
        /// <summary>Works here are barracks: two rows of the same house in every block.</summary>
        public override bool Fill(Block b)
        {
            if (b.Zone == Zone.Works) { b.Paved = .35f; var f = (P.Centre - b.Mid).Normalized(); var s = Side(f); int n = (int)(b.Wide / 42); for (int i = 0; i < n; i++) for (int j = 0; j < 2; j++) P.Solid("barracks", b.Mid + s * (i - (n - 1) / 2f) * 42 + f * (j * 48 - 24), f, new Vector3(1.1f, 1, 1), P.Pick(Look.LowWalls)); if (n > 1) P.Put("flag_pole", b.Mid + f * 4, Face(f), 1.3f); return true; }
            if (b.Zone != Zone.Palace) return false; b.Paved = .8f; for (int i = 0; i < 10; i++) { var a = Turned(P.Centre, i * 36 + 18, 66); P.Solid("fort_wall", a, a, new Vector3(1.75f, 1.3f, 1), Look.MiddleWalls[0]); P.Solid(i % 5 == 0 ? "gun_tower" : "fort_tower", Turned(P.Centre, i * 36, 70), a, 1.15f, Look.MiddleWalls[1]); } P.Solid("needle_guard", P.Centre, -P.Ahead, .40f, Look.MiddleWalls[0]); Say(Zone.Palace, P.Centre, 70, 90, "The fort in the lake", "Every barracks on the shore can see it, and every window of it can see them."); return true;
        }
        public override string? Role(Zone z, float edge) => z is Zone.Middle or Zone.High ? "block_e" : z == Zone.Low ? P.Pick(new[] { "tenement_c", "workshop_a" }) : null;
        public override void Build() { P.Build(); for (int i = 0; i < 8; i++) { var p = Turned(P.Centre, i * 45 + 5, Lake + 446); if (P.Slope(p) < .4f) P.Solid("gun_tower", p, -p, 1.3f, Look.MiddleWalls[0]); } P.Rampart.Clear(); Line([.. Enumerable.Range(0, 73).Select(i => Turned(P.Centre, i * 5 + 157, Lake + 440))], 1); }
        public override void Shape(CityMesh m, bool low) => Kerb(m, 60, t => Turned(P.Centre, t * 360, Lake - 3), t => Turned(P.Centre, t * 360, Lake + 11), 6.3f);
        public override void People(CityPeople c, CityLife life) { base.People(c, life); c.Lane("patrol_craft", [.. Enumerable.Range(0, 64).Select(i => { var p = Turned(P.Centre, i * 360 / 64f, 210); return new Vector3(p.X, 5, p.Y); })], 220, 12, 3000, 1.6f); foreach (float a in new[] { 40f, 150f, 260f }) c.Lane("patrol_craft", [.. Enumerable.Range(0, 64).Select(i => { var p = Turned(P.Centre, a + i * 360 / 64f, 620); return new Vector3(p.X, 190, p.Y); })], 900, 40, 4000, 2); }
        public override IReadOnlyList<Stop> Stops() => [View(0, -.06f, 12, 21, 1120) with { Lift = 0 }];
        public override (string Name, string Text)? Tell(string model) => model == "barracks" ? ("Barracks", "One hundred and twenty beds, one stove, one window that opens.") : base.Tell(model);
    }

    /// <summary>Elysium: five hills with white walled towns on them, each a bundle of slim towers, joined by an aqueduct over orchards in straight rows.</summary>
    sealed class Elysium(CityPlan plan) : Mars(plan)
    {
        static readonly (float X, float Y, float Size, float High)[] hills = [(.04f, .30f, 205, 128), (-.66f, -.06f, 140, 74), (.68f, .02f, 145, 92), (-.52f, 1.02f, 150, 150), (.74f, 1.02f, 150, 164)]; static readonly (float X, float Y, float Size, float High)[] far = [(-1.9f, 1.3f, 190, 170), (2.0f, 1.9f, 220, 230), (0, 2.5f, 260, 300), (-1.4f, 2.8f, 220, 260)];
        public override void Form() => P.Centre = Vector2.Zero;
        public override float Land(Vector2 p) { float y = Plain(p, 150) + 14 * Hills(p, 420); foreach (var (x, z, s, h) in hills.Concat(far)) { float e = p.DistanceTo(L(x, z)) / s * (1 + .05f * MathF.Sin(MathF.Atan2(p.Y, p.X) * 5 + s)); y = Mathf.Lerp(y, 4 + h, Smooth(1.95f, 1.04f, e)); } return y + Far(p, 1500, 2.4f, 7); }
        public override void Lay()
        {
            for (int i = 0; i < hills.Length; i++) { var (x, y, s, _) = hills[i]; var m = L(x, y); if (i == 0) { P.Plot(Zone.Palace, m + P.Ahead * 34, 116, 96, -P.Ahead); P.Plot(Zone.Plaza, m - P.Ahead * 66, 84, 66, P.Ahead); Belt(m, 140, -150, 150, 8, 78, 66, k => k is 3 or 4 ? Zone.High : Zone.High); Arc(m, 98, -140, 140, 9); } else { P.Plot(i == 1 ? Zone.Market : i == 2 ? Zone.Barracks : Zone.Plaza, m, i == 2 ? 130 : 78, i == 2 ? 100 : 66, L(0, -.4f) - m); if (i != 2) Belt(m, 86, 0, 360, 6, 66, 52, k => k % 3 == 0 ? Zone.Middle : Zone.High); else Belt(m, 100, 100, 260, 3, 66, 46, k => Zone.High); } }
            P.Plot(Zone.Port, L(-.12f, -.44f), 140, 100, -P.Ahead); P.Plot(Zone.Mine, L(.44f, -.56f), 150, 110, P.Ahead); foreach (var (x, y) in new[] { (-.36f, -.62f), (.16f, -.52f), (-.62f, .50f), (.44f, .62f), (.20f, .92f) }) P.Plot(Zone.Low, L(x, y), 86, 60, P.Ahead);
            Road(15, (.02f, -1.5f), (.02f, -.60f), (.0f, -.20f), (.05f, -.02f), (.02f, .10f)); Road(10, (.0f, -.30f), (-.36f, -.28f), (-.56f, -.20f)); Road(10, (.0f, -.30f), (.36f, -.26f), (.58f, -.12f)); Road(9, (-.70f, .10f), (-.76f, .5f), (-.62f, .86f)); Road(9, (.80f, .14f), (.96f, .5f), (.82f, .86f));
        }
        public override bool Fill(Block b)
        {
            if (b.Zone is Zone.High or Zone.Middle) { b.Green = .15f; b.Paved = .9f; var f = (b.Corners[0] - b.Corners[3]).Normalized(); var s = Side(f); for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) { var at = b.Mid + s * (i - 1) * b.Wide * .31f + f * (j - .5f) * b.Deep * .46f; bool tower = (i * 2 + j + (int)(b.Seed * 9)) % 3 == 0; if (tower) P.Solid(P.Chance(.6f) ? "spire_d" : "spire_a", at, f, new Vector3(.40f, P.Rand(.36f, .68f), .40f), P.Pick(Look.HighWalls)); else P.Solid(P.Pick(new[] { "villa_a", "hill_b", "hill_b", "plain_b" }), at, f, .82f, P.Pick(Look.HighWalls)); } return true; }
            if (b.Zone == Zone.Low) { b.Green = .6f; b.Paved = .1f; for (int i = 0; i < 4; i++) P.Solid(i == 0 ? "farm_barn" : "plain_a", b.At(.25f + i % 2 * .5f, .25f + i / 2 * .5f), -P.Ahead, 1, P.Pick(Look.HighWalls)); return true; }
            if (b.Zone != Zone.Palace) return false; b.Paved = 1; P.Solid("dome", b.Mid + P.Ahead * 4, -P.Ahead, new Vector3(1.15f, 1.25f, 1.15f), Look.HighWalls[0]); foreach (int e in new[] { -1, 1 }) { P.Solid("spire_a", b.Mid + P.Right * e * 50 + P.Ahead * 18, -P.Ahead, new Vector3(.55f, .92f, .55f), Look.HighWalls[2]); P.Solid("spire_d", b.Mid + P.Right * e * 46 - P.Ahead * 30, -P.Ahead, new Vector3(.45f, .6f, .45f), Look.HighWalls[0]); } Say(Zone.Palace, b.Mid, 70, 110, "The old bannermen's hall", "White stone, red wine, and the longest memory on Mars."); return true;
        }
        public override void Build()
        {
            P.Build(); void Arches(int a, int b, float top) { Vector2 u = L(hills[a].X, hills[a].Y), v = L(hills[b].X, hills[b].Y); var d = (v - u).Normalized(); float len = u.DistanceTo(v); for (float t = hills[a].Size * .9f; t < len - hills[b].Size * .9f; t += 47.6f) { var p = u + d * (t + 24); float h = top - P.Bare(p); if (h > 6) P.Put("aqueduct", p, Face(Side(d)), new Vector3(1, h / 33.6f, 1.25f), Look.HighWalls[0]); } }
            Arches(1, 0, 84); Arches(0, 2, 98); Arches(3, 0, 138); for (int i = 0; i < 3; i++) P.Boards.Clear();
            // Orchards in rows, wherever the valley is flat enough.
            for (int i = -46; i <= 46; i++) for (int j = -36; j <= 60; j++) { var p = L(0, .2f) + (P.Right * (i + j * .35f) + P.Ahead * j) * 19; if (P.Slope(p) > .22f || hills.Any(h => p.DistanceTo(L(h.X, h.Y)) < h.Size * 1.5f) || P.noise.At(p.X / 330, p.Y / 330) < .40f || P.Blocks.Any(b => p.DistanceTo(b.Mid) < Math.Max(b.Wide, b.Deep) * .66f) || P.Blocked(p)) continue; P.Put("tree_c", p, i, new Vector3(1, .85f, 1) * P.Rand(.95f, 1.25f), (P.noise.At(p.X / 180 + 9, p.Y / 180) < .5f ? Look.Green : new Color("a89a3c")) * P.Rand(.9f, 1.15f)); }
            // Olives and cypresses in rings up the sides of the hills, in groves with bare rock between them.
            foreach (var (x, y, s, _) in hills) for (float e = 1.10f; e < 1.9f; e += 15 / s) for (float a = P.Rand(0, .1f); a < MathF.Tau; a += 13 / (s * e))
            {
                var p = L(x, y) + Vector2.FromAngle(a) * (s * e + P.Rand(-3, 3)); if (P.noise.At(p.X / 140 + 5, p.Y / 140) < .47f || P.Blocks.Any(b => p.DistanceTo(b.Mid) < Math.Max(b.Wide, b.Deep) * .66f) || P.Blocked(p)) continue;
                if (P.Chance(.22f)) P.Put("cypress", p, a, new Vector3(1, 1.15f, 1) * P.Rand(.9f, 1.3f), new Color("4d6238") * P.Rand(.85f, 1.1f)); else P.Put("tree_c", p, a, new Vector3(1, .8f, 1) * P.Rand(.95f, 1.35f), Look.Green.Lerp(new("5f7340"), P.Rand()) * P.Rand(.85f, 1.05f));
            }
        }
        public override void Shape(CityMesh m, bool low)
        {
            // A white wall around every town, with round towers.
            foreach (var (x, y, s, _) in hills) { var o = L(x, y); int n = 22; float r = s * .97f; for (int i = 0; i < n; i++) { var a = o + Vector2.FromAngle(i * MathF.Tau / n) * r; var b = o + Vector2.FromAngle((i + 1) * MathF.Tau / n) * r; float ya = P.Bare(a), yb = P.Bare(b); m.Mark = new(1, .3f, 0, 0); m.Wall(b, a, yb - 14, yb + 11, "ashlar", ya - 14, ya + 11); m.Wall(a, b, ya - 14, ya + 11, "ashlar", yb - 14, yb + 11); if (i % 2 == 0) m.Tube(new(a.X, ya - 14, a.Y), 6.4f, 5.6f, 32, 10, "ashlar", "tiles"); } }
        }
        public override void Spread() { P.Spread(); foreach (var (x, y, s, _) in far) for (int i = 0; i < 26; i++) { var p = L(x, y) + Vector2.FromAngle(i * 2.4f) * s * .9f * MathF.Sqrt(i / 26f); P.Put(i % 3 == 0 ? "spire_d" : "hill_b", p, i, i % 3 == 0 ? new Vector3(.5f, .6f, .5f) : Vector3.One, Look.HighWalls[i % 3], P.Bare(p) - 1); } }
        public override IReadOnlyList<Stop> Stops() => [View(.02f, .16f, 4, 6.5f, 830) with { Lift = 62, Widest = 2100 }];
        public override (string Name, string Text)? Tell(string model) => model switch { "aqueduct" => ("Aqueduct", "Water from the ice of the mountain. It was here before the families who own it."), "tree_c" => ("Orchard", "Apples and olives. The oldest trees are older than the oldest feud."), "spire_d" or "spire_a" => ("Family tower", "Each family builds one, and each a little higher than the last."), _ => base.Tell(model) };
    }

    /// <summary>Utopia: mud islands with houses on poles, in the mist of a shallow sea. In the sea there are round holes behind dams, and the mines lie at the bottom of them, below the waves.</summary>
    sealed class Utopia(CityPlan plan) : Mars(plan)
    {
        static readonly (float X, float Y, float S, float Deep)[] pits = [(.0f, .16f, 205, 92), (-.92f, .72f, 150, 78), (.94f, .58f, 145, 76), (.35f, 1.45f, 160, 80)]; static readonly (float X, float Y, float S)[] mud = [(-.50f, -.26f, 170), (.52f, -.32f, 180), (-.28f, .92f, 130), (1.5f, -.1f, 120), (-1.55f, .1f, 150), (.95f, 1.35f, 120), (-1.2f, 1.6f, 170), (.0f, -1.2f, 80), (1.9f, 1.1f, 190)];
        public override (float Cell, float Core, float Reach) Grid => (8, R * 1.2f, 12000);
        public override void Form() { P.Water = 0; P.Centre = Vector2.Zero; foreach (var (x, y, s, _) in pits) P.Dry.Add((L(x, y), s)); }
        public override float Land(Vector2 p)
        {
            float y = -9; foreach (var (x, z, s) in mud) { float e = p.DistanceTo(L(x, z)) / s + .55f * (Hills(p, 190, 4) - .5f); y = Math.Max(y, 3.6f * Smooth(1.05f, .82f, e) - 9 * Smooth(.98f, 1.25f, e)); }
            foreach (var (x, z, s, deep) in pits) { float d = p.DistanceTo(L(x, z)); if (d < s + 60) y = Math.Max(y, 9.5f * Smooth(s + 46, s + 16, d) - 9); if (d < s + 2) return 7 - (7 + deep) * (.46f * Smooth(s, s - 14, d) + .30f * Smooth(s * .80f, s * .74f, d) + .24f * Smooth(s * .60f, s * .54f, d)); } return y;
        }
        public override bool Inside(Vector2 p) => p.Length() < R * 1.1f;
        public override void Lay()
        {
            P.Plot(Zone.Mine, L(pits[0].X, pits[0].Y), 130, 96, -P.Ahead); P.Plot(Zone.Plaza, L(-.42f, -.30f), 62, 62, P.Right); P.Plot(Zone.Market, L(-.56f, -.24f), 86, 60, P.Right); P.Plot(Zone.Barracks, L(.47f, -.32f), 128, 96, -P.Right); P.Plot(Zone.Port, L(.66f, -.32f), 100, 90, -P.Right); P.Plot(Zone.Palace, L(-.28f, .92f), 90, 74, -P.Ahead); P.Plot(Zone.Low, L(-.47f, -.40f), 80, 40, -P.Ahead); P.Plot(Zone.Low, L(-.56f, -.13f), 90, 46, P.Ahead); P.Plot(Zone.Middle, L(.55f, -.19f), 100, 46, -P.Ahead);
            foreach (var (x, y, s, _) in pits) Arc(L(x, y), s + 11, 0, 360, 11); Link(L(-.36f, -.20f), Rim(0, L(-.36f, -.20f))); Link(L(.40f, -.22f), Rim(0, L(.40f, -.22f))); Link(Rim(0, L(-.24f, .80f)), L(-.24f, .80f)); Link(L(-.38f, .94f), Rim(1, L(-.38f, .94f))); Link(Rim(0, L(pits[2].X, pits[2].Y)), Rim(2, L(pits[0].X, pits[0].Y))); Vector2 Rim(int i, Vector2 from) { var o = L(pits[i].X, pits[i].Y); return o + (from - o).Normalized() * (pits[i].S + 15); } Road(20, (-.44f, -.22f), (-.38f, -.22f), (-.34f, -.22f)); Road(20, (.40f, -.24f), (.42f, -.235f), (.46f, -.235f));
            void Link(Vector2 u, Vector2 v) { P.Bridges.Add((u, v, 9, Math.Max(3, P.Bare(u)), Math.Max(3, P.Bare(v)))); P.Streets.Add(new([u, v], -12)); }
        }
        public override bool Fill(Block b)
        {
            if (b.Zone is Zone.Low or Zone.Middle) { b.Paved = .1f; for (int i = 0; i < 6; i++) P.Put("stilt_shack", b.At((i % 3 + .5f) / 3, .27f + i / 3 * .5f), Face(b.Corners[i < 3 ? 0 : 3] - b.Corners[i < 3 ? 3 : 0]) + P.Rand(-.2f, .2f), new Vector3(.85f, .85f, .85f), P.Pick(Look.LowWalls), 1); return true; } if (b.Zone != Zone.Palace) return false;
            P.Solid("old_block", b.Mid, -P.Ahead, .9f, Look.MiddleWalls[0]); Say(Zone.Palace, b.Mid, 50, 40, "The overseer's house", "The only house on the islands that stands on stone. The word over its door is the name of the province. Somebody has scratched a question mark behind it."); return true;
        }
        public override void Build()
        {
            P.Build(); foreach (var (x, y, s) in mud) for (int i = 0; i < 64; i++) { var p = L(x, y) + Vector2.FromAngle(i * 2.4f) * s * (.40f + .85f * i / 64f); if (P.Bare(p) < -7.5f || P.Blocks.Any(b => p.DistanceTo(b.Mid) < 62)) continue; P.Put("stilt_shack", p, P.Rand(0, 6), new Vector3(.9f, 1, .9f), P.Pick(Look.LowWalls), -3); if (i % 3 == 0) P.Put(i % 2 == 0 ? "sail_barge" : "ferry", p + Vector2.FromAngle(i) * 24, i, .8f, 0); }
            for (int k = 0; k < pits.Length; k++) { var (x, y, s, deep) = pits[k]; var o = L(x, y); int n = 5; for (int i = 0; i < n; i++) { var p = Turned(o, i * 72 + 36, s * .67f); P.Solid(i % 2 == 0 ? "headframe" : "drill_rig", p, o - p, 1.05f, Look.LowWalls[i % 3]); } if (k > 0) P.Solid("refinery", o, -P.Ahead, 1, Look.LowWalls[0]); for (int i = 0; i < 6; i++) { var p = Turned(o, i * 60 + 12, s + 14); P.Solid(i % 3 == 0 ? "water_tank" : "workshop_c", p, o - p, .8f, Look.MiddleWalls[i % 2]); } P.Spots.Add(new(Zone.Mine, new(o.X, -deep, o.Y), s * .6f, 40, "Hole in the sea", "The dam holds back the sea, and the pumps never stop. Everybody down there listens to them, also in their sleep.")); }
        }
        public override void Shape(CityMesh m, bool low)
        {
            foreach (var (x, y, s, deep) in pits)
            {
                var o = L(x, y); const int n = 40; for (int i = 0; i < n; i++) { var a = o + Vector2.FromAngle(i * MathF.Tau / n) * (s + 1); var b = o + Vector2.FromAngle((i + 1) * MathF.Tau / n) * (s + 1); m.Mark = new(.9f, .7f, 0, 0); m.Wall(a, b, -26, 9.4f, "concrete"); m.Wall(b, a, 5, 9.4f, "concrete"); if (i % 4 == 0) { var c = o + (a - o) * .965f; m.Bar(new(c.X, -deep * .55f, c.Y), new(a.X, 9.4f, a.Y), 4, 5, "concrete"); } }
                // Pumps lift what comes in over the dam again.
                for (int i = 0; i < 5; i++) { var a = Turned(o, i * 72 + 50, s - 16); var b = Turned(o, i * 72 + 50, s + 34); m.Mark = new(.9f, .7f, 0, 0); m.Bar(new(a.X, -deep * .5f, a.Y), new(a.X, 14, a.Y), 3.4f, 3.4f, "rust"); m.Bar(new(a.X, 14, a.Y), new(b.X, 12, b.Y), 3.4f, 3.4f, "rust"); }
            }
        }
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); foreach (var (x, y, s, deep) in pits) { var o = L(x, y); for (int i = 0; i < 5; i++) { var b = Turned(o, i * 72 + 50, s + 36); life.Smoke(new(b.X, 11, b.Y), 4, -10, 1.8f, new(.86f, .92f, .95f, .6f), 12, 0, 2); } c.Walkway([.. Enumerable.Range(0, 24).Select(i => { var p = Turned(o, i * 15, s + 8); return new Vector3(p.X, 7.4f, p.Y); })], Zone.Mine, 8, 1.6f, true); life.Smoke(new(o.X, -deep + 6, o.Y), 16, 70, 18, new(.8f, .8f, .78f, .25f), 12, 0, .7f); foreach (int i in new[] { 0, 1, 2, 3, 4, 5 }) { var q = Turned(o, i * 60, s - 40); life.Shine(new(q.X, P.Bare(q) + 6, q.Y), 9, new(1, .72f, .38f, .8f)); } }
        }
        public override IReadOnlyList<Stop> Stops() => [View(.0f, .17f, 6, 31, 800) with { Lift = -30, Floor = p => Math.Max(P.Bare(p) < -14 ? P.Bare(p) : P.Y(p), P.Dry.Any(d => p.DistanceTo(d.At) < d.Size) ? -200 : 2) }];
        public override (string Name, string Text)? Tell(string model) => model == "stilt_shack" ? ("House on poles", "The sea comes under the floor twice a day. The rent comes once a week.") : base.Tell(model);
    }
}
