using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public sealed partial class CityPlan
{
    /// <summary>
    /// Attica: seven sharp peaks around a deep valley, each with a crown of glass thorns, and bridges from one to the next so high that trams hang under them in the clouds.
    /// The rich and their offices are up there. The valley below is a second city, with banks along one avenue and with everybody who works for them behind it.
    /// </summary>
    sealed class Attica(CityPlan plan) : Mars(plan)
    {
        /// <summary>Place, height, half the width of the top and half the width of the foot. The first one is the highest and carries the fortress.</summary>
        static readonly (float X, float Y, float High, float Top, float Foot)[] peaks = [(.05f, 1.36f, 1000, 142, 560), (-.86f, 1.04f, 800, 100, 420), (.98f, .98f, 730, 100, 410), (-1.26f, .20f, 620, 96, 400), (1.30f, .12f, 670, 96, 410), (-1.08f, -.70f, 480, 92, 350), (1.12f, -.78f, 540, 92, 370)];
        /// <summary>Which peaks have a bridge between them: one long line that begins and ends over the way into the valley.</summary>
        static readonly (int A, int B)[] links = [(5, 3), (3, 1), (1, 0), (0, 2), (2, 4), (4, 6)];
        Vector2 Peak(int i) => L(peaks[i].X, peaks[i].Y);
        public override float SnowLine => 34; public override (float Cell, float Core, float Reach) Grid => (10, R * 1.75f, 15000);
        public override void Form() => P.Centre = Vector2.Zero;
        /// <summary>How far up a peak a point is, from 0 at its foot to 1 where its top begins.</summary>
        float Climb(int i, Vector2 p) { var (_, _, _, top, foot) = peaks[i]; return (foot - p.DistanceTo(Peak(i))) / (foot - top); }
        public override float Land(Vector2 p)
        {
            var (x, y) = Axes(p); float valley = 6 + 3 * (Hills(p, 260) - .5f), h = valley + Far(p, 1500, 1.7f, 4.6f) * Smooth(-2.2f, -.4f, y / R + Math.Abs(x) / R * .8f) + 60 * Smooth(.80f, 1.5f, p.Length() / R) * Hills(p, 500), rough = Ridges(p, 210) - .4f;
            for (int i = 0; i < peaks.Length; i++)
            {
                float t = Climb(i, p) * 1.05f; if (t < -.3f) continue; float turn = MathF.Atan2(p.Y - Peak(i).Y, p.X - Peak(i).X), rib = MathF.Sin(turn * 5 + i * 2) * .5f + MathF.Sin(turn * 11 + i) * .3f; t += (.15f * rib + .34f * rough) * Smooth(-.1f, .25f, t) * Smooth(1, .80f, t); float up = t >= 1 ? peaks[i].High : peaks[i].High * (.20f * Math.Max(0, t) + .80f * MathF.Pow(Math.Max(0, t), 2.5f)); h = Math.Max(h, Mathf.Lerp(h, up, Smooth(-.1f, .12f, t)));
            }
            return h;
        }
        bool Valley(Vector2 p) => p.Length() < R * .90f && Enumerable.Range(0, peaks.Length).All(i => Climb(i, p) < -.04f);
        public override bool Inside(Vector2 p) => Valley(p);
        public override void Lay()
        {
            P.Anchor(); P.Seat = null; P.Lay(); for (int i = 0; i < peaks.Length; i++) P.Plot(i == 0 ? Zone.Palace : Zone.High, Peak(i), peaks[i].Top * 1.3f, peaks[i].Top * 1.3f, i == 0 ? -P.Ahead : -Peak(i)); P.Complete();
        }
        public override bool Fill(Block b)
        {
            int i = Array.FindIndex(peaks, k => L(k.X, k.Y).DistanceTo(b.Mid) < 5); var f = i == 0 ? -P.Ahead : -b.Mid.Normalized(); var s = Side(f);
            if (i == 0) { b.Paved = .9f; P.Put("peak_fort", b.Mid, Face(f), Vector3.One, Look.MiddleWalls[0], P.Y(b.Mid) - 5); P.Roofs.Add((b.Mid, f, 170, 170, P.Y(b.Mid) + 270)); Say(Zone.Palace, b.Mid, 150, 250, "The highest peak", "Below it is bare stone, and above it is glass. The deck at its side has room for one ship at a time, and it is never the ship of a guest who was not asked."); return true; }
            if (i > 0)
            {
                b.Paved = .85f; float top = peaks[i].Top; P.Solid(i % 2 == 0 ? "thorn_b" : "thorn_a", b.Mid - f * 14, f, i < 3 ? 1.12f : 1, P.Pick(Look.HighWalls)); foreach (int e in new[] { -1, 1 }) P.Solid(e < 0 == (i % 2 == 0) ? "thorn_c" : "thorn_b", b.Mid + s * e * top * .60f - f * 6, f, .52f, P.Pick(Look.HighWalls)); P.Solid("landing_pad", b.Mid + f * top * .62f + s * 22, f, .9f, Look.MiddleWalls[0]); P.Solid("garden_terrace", b.Mid + f * top * .58f - s * 20, f, .55f, Look.HighWalls[0]);
                var (name, text) = i switch { 1 => ("The peak of contracts", "Every sale of a mine on Mars is signed up here. The people who dig in it hear of that later, or never."), 2 => ("The peak of the exchange", "Helium-3 changes its owner here forty times before anybody has dug it out."), 3 => ("The peak of the insurers", "They know the price of everything that can break, and of everybody."), 4 => ("The peak of the auditors", "Coppers count here by day and by night. Not one of them has ever seen the vaults."), 5 => ("The peak of the guests", "Hotels, slopes for skiing, and rooms where someone listens."), _ => ("The peak of the heirs", "Whoever lives here has never had to ask what anything costs.") }; Say(Zone.High, b.Mid, top, 200, name, text); return true;
            }
            if (b.Zone != Zone.High || Math.Min(b.Wide, b.Deep) < 74) return false;
            // The avenue of the banks: a temple with a round door, or four counting houses.
            b.Paved = .95f; var on = Street(b, b.Mid); if (b.Wide > 98 && b.Deep > 86 && P.Chance(.62f)) { P.Solid("vault_bank", b.Mid, on, Math.Min(1, Math.Min(b.Wide, b.Deep) / 100), P.Pick(Look.HighWalls)); return true; }
            for (int k = 0; k < 4; k++) { var at = b.At(k % 2 * .5f + .25f, k / 2 * .5f + .25f); P.Solid("bank_tower", at, Street(b, at), new Vector3(.82f, P.Rand(.75f, 1.25f), .82f), P.Pick(Look.HighWalls)); } return true;
        }
        public override string? Role(Zone z, float edge) => z == Zone.Middle ? P.Pick(new[] { "tower_c", "tower_e", "block_a", "block_c", "block_f" }) : null;
        public override void Build()
        {
            P.Build(); P.Rampart.Clear(); Line([.. Enumerable.Range(0, 30).Select(i => Turned(P.Centre, 214 - i * 2.4f, R * .86f))], 50);
            for (int i = 0; i < 40; i++) { var at = Turned(P.Centre, i * 137.5f, R * (.6f + .2f * P.Rand())); if (Valley(at) && !P.Blocked(at) && P.Blocks.All(b => b.Mid.DistanceTo(at) > 90)) P.Solid("stacks", at, -at, P.Rand(1.2f, 1.9f), P.Pick(Look.LowWalls)); }
        }
        /// <summary>Dark conifers up to the bare rock, with snow on them.</summary>
        public override void Spread()
        {
            for (int i = 0; i < 9000; i++) { var p = Turned(P.Centre, P.Rand(0, 360), R * P.Rand(.62f, 2.1f)); float y = P.Bare(p); if (y > 330 + 160 * Hills(p, 300) || P.Slope(p) > 1.15f || Hills(p, 210) < .45f || Valley(p) || P.Blocks.Any(b => p.DistanceTo(b.Mid) < b.Wide * .75f)) continue; float s = P.Rand(.8f, 1.6f); P.Put("pine", p, P.Rand(0, 6), new Vector3(s, s * P.Rand(.9f, 1.3f), s), new Color("2c4640").Lerp(new Color("c4d0d6"), P.Rand(.1f, .6f)), y - .5f); }
            for (int i = 0; i < 160; i++) { var p = Turned(P.Centre, P.Rand(0, 360), R * P.Rand(.9f, 2.2f)); if (P.Slope(p) < .9f && !Valley(p) && Enumerable.Range(0, peaks.Length).All(k => Climb(k, p) < .8f)) P.Put(P.Pick(new[] { "rock_b", "rock_c" }), p, P.Rand(0, 6), P.Rand(.8f, 2.2f), P.Bare(p) - 1); }
        }

        // ---- the bridges

        /// <summary>The two ends of a bridge, on the edge of each top.</summary>
        (Vector3 A, Vector3 B) Ends(int k) { var (a, b) = links[k]; var d = (Peak(b) - Peak(a)).Normalized(); var u = Peak(a) + d * (peaks[a].Top - 20); var v = Peak(b) - d * (peaks[b].Top - 20); return (new(u.X, peaks[a].High + 1, u.Y), new(v.X, peaks[b].High + 1, v.Y)); }
        Vector3 Deck(int k, float t) { var (a, b) = Ends(k); return a.Lerp(b, t) + new Vector3(0, a.DistanceTo(b) * .030f * 4 * t * (1 - t), 0); }
        /// <summary>The rope of the cabins that go up from the valley: its foot, and the edge of a top.</summary>
        (Vector3 A, Vector3 B)[] Ropes() => [.. new[] { (1, -.40f, .30f), (4, .46f, .10f), (5, -.42f, -.30f) }.Select(r => { var foot = L(r.Item2, r.Item3); var d = (Peak(r.Item1) - foot).Normalized(); var top = Peak(r.Item1) - d * (peaks[r.Item1].Top - 8); return (new Vector3(foot.X, P.Bare(foot) + 20, foot.Y), new Vector3(top.X, peaks[r.Item1].High + 16, top.Y)); })];
        static Vector3 Sag(Vector3 a, Vector3 b, float t) => a.Lerp(b, t) - new Vector3(0, a.DistanceTo(b) * .035f * 4 * t * (1 - t), 0);
        public override void Shape(CityMesh m, bool low)
        {
            for (int k = 0; k < links.Length; k++)
            {
                var (a, b) = Ends(k); float len = a.DistanceTo(b); int n = low ? 18 : 30; var s = Up3(Side(new Vector2(b.X - a.X, b.Z - a.Z).Normalized()));
                for (int i = 0; i < n; i++)
                {
                    var p = Deck(k, i / (float)n); var q = Deck(k, (i + 1f) / n); m.Mark = new(.95f, .2f, 0, 0); m.Bar(p, q, 17, 1.2f, "paving"); m.Bar(p - Vector3.Up * 4.4f, q - Vector3.Up * 4.4f, 7, 3.4f, "steel"); foreach (int e in new[] { -1, 1 }) { m.Bar(p + s * e * 8.3f + Vector3.Up * 1.2f, q + s * e * 8.3f + Vector3.Up * 1.2f, .5f, 1.4f, "marble"); m.Bar(p + s * e * 4.2f - Vector3.Up * 6.9f, q + s * e * 4.2f - Vector3.Up * 6.9f, 1, .8f, "armor"); }
                    m.Mark = new(1, 0, .5f, 0); foreach (int e in new[] { -1, 1 }) m.Bar(p + s * e * 8.7f - Vector3.Up * .2f, q + s * e * 8.7f - Vector3.Up * .2f, .3f, .5f, "lampcool");
                    // Two ropes in a wide curve carry the deck, from masts like splinters of the same glass.
                    float C(float t) => 6 + 96 * MathF.Pow(Math.Abs(t * 2 - 1), 2.0f); m.Mark = new(.9f, .2f, 0, 0); foreach (int e in new[] { -1, 1 }) { var u = p + s * e * 8.6f + Vector3.Up * C(i / (float)n); var v = q + s * e * 8.6f + Vector3.Up * C((i + 1f) / n); m.Bar(u, v, .9f, .9f, "steel"); if (i > 0) m.Bar(p + s * e * 8.6f, u, .28f, .28f, "steel"); }
                }
                foreach (var end in new[] { a, b }) foreach (int e in new[] { -1, 1 }) { m.Mark = new(.95f, .2f, 0, 0); m.Tube(end + s * e * 10.5f - Vector3.Up * 46, 5.6f, 3.6f, 104, 6, "steel"); m.Tube(end + s * e * 10.5f + Vector3.Up * 58, 3.6f, .3f, 74, 6, "curtain"); m.Mark = new(1, 0, 1, 0); m.Box(end + s * e * 10.5f + Vector3.Up * 133, new(1.4f, 1.8f, 1.4f), P.Ahead, "lampred"); }
            }
            foreach (var (a, b) in Ropes()) { m.Mark = new(.9f, .3f, 0, 0); m.Box(a + new Vector3(0, -9, 0), new(22, 20, 16), new Vector2(b.X - a.X, b.Z - a.Z).Normalized(), "concrete", "roof"); for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 16; i++) { var s = Up3(Side(new Vector2(b.X - a.X, b.Z - a.Z).Normalized())) * e * 4; m.Bar(Sag(a, b, i / 16f) + s, Sag(a, b, (i + 1) / 16f) + s, .22f, .22f, "steel"); } }
        }
        static Vector3 Up3(Vector2 v) => new(v.X, 0, v.Y);
        public override IEnumerable<Sheet> Sheets(bool low)
        {
            // Low clouds lie around the mountains. Over the valley they are open.
            foreach (var (y, cover, thick) in low ? new[] { (300f, .56f, .85f) } : [(250f, .50f, .7f), (300, .56f, .85f), (360, .44f, .5f)]) yield return new(Surface(9, 9, (i, j) => new((i - 4) * 3000, y, (j - 4) * 3000)), "haze", m => { m.SetShaderParameter("cover", cover); m.SetShaderParameter("thick", thick); m.SetShaderParameter("grain", 3100f); m.SetShaderParameter("reach", new Vector4(0, 0, R * 1.02f, 12000)); m.SetShaderParameter("stain", new Color("f2f4f8")); });
        }
        public override void People(CityPeople c, CityLife life)
        {
            base.People(c, life); for (int k = 0; k < links.Length; k++)
            {
                int at = k; Vector3[] Way(float side, float up) => [.. Enumerable.Range(0, 64).Select(i => { var (a, b) = Ends(at); var s = Up3(Side(new Vector2(b.X - a.X, b.Z - a.Z).Normalized())); return Deck(at, (i < 32 ? i + .5f : 63.5f - i) / 32) + s * (i < 32 ? side : -side) + Vector3.Up * up; })];
                c.Walkway([.. Enumerable.Range(0, 40).Select(i => Deck(at, (i + .5f) / 40) + Vector3.Up * 1.25f)], Zone.High, 5, 6); c.Lane("tram", Way(4.2f, -11.4f), 300, 34, 6000, 1.15f);
            }
            foreach (var (a, b) in Ropes()) { var s = Up3(Side(new Vector2(b.X - a.X, b.Z - a.Z).Normalized())) * 4; c.Lane("gondola", [.. Enumerable.Range(0, 64).Select(i => i < 32 ? Sag(a, b, i / 31f) + s : Sag(a, b, (63 - i) / 31f) - s)], 130, 9, 4000, 1.3f, 0, true); }
            // Plows keep the wide streets open, all day long.
            foreach (var s in P.Streets.Where(s => s.Width is >= 19 and < 30 && s.Line.Length > 4).OrderByDescending(s => s.Line.Length).Take(5)) c.Lane("snow_plow", [.. s.Line.Concat(s.Line.Reverse()).Select((p, i) => P.At(p) + Up3(Side((s.Line[^1] - s.Line[0]).Normalized())) * (i < s.Line.Length ? 3.4f : -3.4f))], 620, 5, 1500);
            c.Lane("yacht", [.. Enumerable.Range(0, 64).Select(i => { var p = Turned(P.Centre, i * 5.625f, R * (1.5f + .25f * MathF.Sin(i * MathF.Tau / 32))); return new Vector3(p.X, 1080 + 60 * MathF.Sin(i * MathF.Tau / 21.33f), p.Y); })], 1500, 38, 9000, 1.1f, 20);
        }
        public override IReadOnlyList<Stop> Stops() =>
        [
            View(0, .32f, 5, 11, 1900) with { Name = "Seven peaks", Text = "The bridges, and the valley under them", Lift = 430, Widest = 3400, Reach = R * 1.5f, Shade = 2600 },
            new("Street of the banks", L(0, -.20f), Look.ViewAz, 7, 120) { Text = "The avenue in the valley", Reach = R * .8f, Widest = 900 },
            new("High bridge", Ground2(Deck(2, .5f)), Look.ViewAz + 62, 10, 210) { Text = "Between the second peak and the first", Floor = p => Math.Max(P.Bare(p), Deck(2, Math.Clamp(Along(2, p), 0, 1)).Y * (Off(2, p) < 60 ? 1 : 0)), Reach = 420, Widest = 1200 },
        ];
        static Vector2 Ground2(Vector3 p) => new(p.X, p.Z);
        float Along(int k, Vector2 p) { var (a, b) = Ends(k); var d = Ground2(b) - Ground2(a); return (p - Ground2(a)).Dot(d) / d.LengthSquared(); }
        float Off(int k, Vector2 p) { var (a, b) = Ends(k); return Geometry2D.GetClosestPointToSegment(p, Ground2(a), Ground2(b)).DistanceTo(p); }
        public override (string Name, string Text)? Tell(string model) => model switch
        {
            "thorn_a" or "thorn_b" or "thorn_c" => ("Crown of glass", "Offices of Silvers, with a floor for their Golds at the very top."), "vault_bank" => ("Vault", "The round door weighs as much as a frigate. Nobody has ever seen it open."), "bank_tower" => ("Counting house", "Every credit that leaves a mine of Mars passes one of these desks."),
            "stacks" => ("Heating works", "The valley is warm. The smoke of it stays in the valley, too."), _ => base.Tell(model),
        };
    }
}
