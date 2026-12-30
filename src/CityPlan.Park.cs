using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public sealed partial class CityPlan
{
    /// <summary>
    /// The Citadel of Luna: not a city but a park, far away from one. One tower stands in it like a sword in a lawn, two kilometers high. Around it lie the white funnel of the Senate,
    /// halls of black marble, lakes, woods, and villas that cannot see each other. Nobody drives here, and the towers of other cities are only a fence on the horizon.
    /// </summary>
    sealed class Garden(CityPlan plan) : Layout(plan)
    {
        const float Level = 4.3f, Guard = 1700; static readonly Color night = new("08080a"); Vector2 Sword => P.Local(0, 520); Vector2 House => P.Local(-330, 236);
        /// <summary>Villas, each on a ground of its own.</summary>
        static readonly (float X, float Y, int Kind)[] villas = [(-1010, -90, 1), (-690, 900, 0), (-250, 1170, 2), (330, 1130, 0), (800, 820, 1), (1060, 330, 2), (760, -640, 0), (300, -860, 1), (-470, -760, 2), (-960, -560, 0)];
        static readonly (Zone Zone, float X, float Y, float Wide, float Deep)[] places = [(Zone.Barracks, -700, 60, 190, 140), (Zone.Port, 760, -110, 190, 150), (Zone.Mine, 980, -300, 170, 120), (Zone.Market, -300, -300, 120, 84)];
        /// <summary>The walks: gravel under old trees.</summary>
        static readonly (float Width, float X, float Y)[][] walks =
        [
            [(20, 0, -1290), (20, 6, -900), (20, -6, -560), (20, 0, -300), (20, 0, -209)], [(20, 0, -31), (20, 0, 120), (20, 0, 205)], [(9, -20, -520), (9, -180, -400), (9, -300, -358)], [(9, -300, -245), (9, -470, -190), (9, -600, -60), (9, -690, -20)], [(9, 15, -480), (9, 260, -420), (9, 560, -260), (9, 700, -190)], [(9, 860, -110), (9, 940, -170), (9, 980, -232)],
            [(9, 0, 60), (9, -150, 90), (9, -330, 96)], [(9, 0, 60), (9, 170, 96), (9, 400, 130)], [(9, -455, 230), (9, -560, 260), (9, -690, 330), (9, -800, 400)], [(9, 560, 330), (9, 760, 400), (9, 960, 360)], [(9, -130, 660), (9, -330, 760), (9, -600, 850)], [(9, 70, 690), (9, 160, 900), (9, 320, 1066)], [(9, 160, 620), (9, 450, 720), (9, 720, 790)], [(9, -60, 690), (9, -130, 900), (9, -240, 1100)],
            [(9, -8, -640), (9, -220, -700), (9, -400, -740)], [(9, 4, -740), (9, 140, -800), (9, 240, -850)], [(9, 280, -430), (9, 520, -500), (9, 690, -600)], [(9, -620, -100), (9, -780, -120), (9, -940, -90)], [(9, -480, -690), (9, -700, -560), (9, -890, -540)],
        ];

        // ------------------------------------------------------------ the land

        public override (float, float, float) Grid => (6, 900, 16000); public override float Grow => 1.06f;
        public override void Form() { P.Water = -1.5f; foreach (var (x, y, s) in new[] { (-560f, 560f, 150f), (520, 960, 190), (520, -760, 170), (-820, -330, 130), (1500, 1100, 420), (-1500, 700, 380), (-1900, -900, 520), (1900, -700, 460), (300, 2300, 600) }) P.lakes.Add((P.Local(x, y), s, 9)); }
        (float Side, float Up) Axes(Vector2 p) { var c = p - P.Centre; return (c.Dot(P.Right), c.Dot(P.Ahead)); }
        float Hills(Vector2 p) { float d = p.DistanceTo(P.Centre); return Level + 7 * (P.noise.At(p.X / 260, p.Y / 260) - .4f) * Smooth(260, 520, d) + 46 * Smooth(600, 1500, d) * (P.noise.Hills(p.X / 700, p.Y / 700, 4) - .3f) + 420 * Smooth(2600, 9000, d) * P.noise.Ridges(p.X / 3300, p.Y / 3300, 5); }
        /// <summary>How far a point is from the shore of the long lake that crosses the way to the tower. Below zero it is water.</summary>
        static float Shore(float side, float up) { float mid = -120 + 40 * MathF.Sin(side / 210), wide = 72 + 74 * Smooth(90, 330, Math.Abs(side)) + 14 * MathF.Sin(side / 70 + 1), end = 640 + 30 * MathF.Sin(up / 40); return Math.Max(Math.Abs(up - mid) - wide * MathF.Sqrt(Math.Max(0, 1 - MathF.Pow(Math.Abs(side) / end, 3))), Math.Abs(side) - end); }
        /// <summary>The streams that wind through the garden at the foot of the tower. They end before the square.</summary>
        float Stream(Vector2 p) { var (side, up) = Axes(p - P.Ahead * 520); float d = MathF.Sqrt(side * side + up * up), a = MathF.Atan2(side, up); if (d is < 128 or > 300 || up < 0 && Math.Abs(side) < 26) return 99; float square = Math.Max(Math.Abs(side) - 85, Math.Abs(up + 230) - 42); return 20 * Smooth(26, 6, square) + Math.Abs(MathF.Sin(a * 4.5f + d / 34 + .5f * MathF.Sin(d / 15))) * d / 4.5f; }
        public override float Land(Vector2 p)
        {
            float y = Hills(p); var (side, up) = Axes(p); foreach (var (x, z, _) in villas) { float d = p.DistanceTo(P.Local(x, z)); if (d < 130) y = Mathf.Lerp(y, Hills(P.Local(x, z)) + 3, Smooth(130, 84, d)); } foreach (var q in places) { float d = Math.Max(Math.Abs(side - q.X) / q.Wide, Math.Abs(up - q.Y) / q.Deep); y = Mathf.Lerp(y, Level + 1, Smooth(.9f, .58f, d)); }
            y = Mathf.Lerp(y, Level, Math.Max(Smooth(70, 30, Math.Abs(side)) * Smooth(1500, 1300, Math.Abs(up)), Smooth(420, 340, p.DistanceTo(P.Local(0, 380)))));
            float s = Stream(p); if (s < 20) y = Mathf.Lerp(y, -3, Smooth(9, 3.5f, s) * Smooth(126, 140, p.DistanceTo(Sword)) * Smooth(300, 280, p.DistanceTo(Sword)));
            foreach (var (at, size, deep) in P.lakes) { float e = p.DistanceTo(at) / size; if (e < 1.5f) { float a = MathF.Atan2(p.Y - at.Y, p.X - at.X); y = Mathf.Lerp(y, -deep, Smooth(1.12f, .84f, e * (1 + .16f * MathF.Sin(a * 3 + size) + .06f * MathF.Sin(a * 7)))); } }
            return Mathf.Lerp(y, -8, Smooth(9, -16, Shore(side, up)));
        }

        // ------------------------------------------------------------ the park

        public override void Lay()
        {
            foreach (var w in walks) P.Streets.Add(new([.. w.Select(q => P.Local(q.X, q.Y))], w[0].Width)); P.Streets.Add(new([.. Enumerable.Range(0, 65).Select(i => Sword + Vector2.FromAngle(i * MathF.Tau / 64) * 118)], 12));
            P.Plot(Zone.Palace, Sword, 210, 210, -P.Ahead).Plain = true; P.Plot(Zone.Plaza, P.Local(0, 290), 170, 84, -P.Ahead); P.Plot(Zone.Plaza, P.Local(410, 178), 210, 70, -P.Ahead); P.Plot(Zone.Palace, House, 190, 190, -P.Ahead).Plain = true;
            foreach (var (z, x, y, w, d) in places) P.Plot(z, P.Local(x, y), w, d, (P.Local(0, 100) - P.Local(x, y)).Normalized() is var f && z is Zone.Barracks or Zone.Port ? P.Right * -Math.Sign(x) : f); foreach (var (x, y, _) in villas) P.Plot(Zone.High, P.Local(x, y), 118, 102, (Sword - P.Local(x, y)).Normalized()).Plain = true;
        }
        public override void Build()
        {
            foreach (var b in P.Blocks)
            {
                (b.Green, b.Paved) = b.Zone switch { Zone.Plaza => (0, 1), Zone.Market => (.5f, .8f), Zone.Barracks => (.4f, .6f), Zone.Port => (.5f, .5f), Zone.Mine => (.45f, .3f), _ => (1, 1) }; if (b.Zone == Zone.Barracks) P.Barracks(b); else if (b.Zone == Zone.Port) Pads(b); else if (b.Zone is Zone.Market or Zone.Mine) P.Spots.Add(new(b.Zone, P.At(b.Mid), Math.Min(b.Wide, b.Deep) * .55f, 14));
            }
            Tower(); Halls(); foreach (var (x, y, kind) in villas) Villa(P.Local(x, y), kind); P.Walls(); P.Rampart.RemoveAll(w => Taken(w.At, 26)); Walks(); Woods();
        }
        void Tower()
        {
            var at = Sword; float yaw = Face(-P.Ahead); P.Put("sword_tower", at, yaw, 1, Level); foreach (var (piece, tint, turn) in new[] { ("sword_vines", new Color("5b3f86"), 0f), ("sword_vines", new("a23a3c"), MathF.PI), ("sword_vines", new("4f7d3a"), .0f) }) P.Put(piece, at, yaw + turn, new Vector3(tint.G > .4f ? -1.0f : 1.0f, tint.R > .5f ? .82f : tint.G > .4f ? 1.25f : 1, tint.G > .4f ? -1 : 1), tint, Level);
            P.Roofs.Add((at, P.Ahead, 100, 38, 1600)); P.Roofs.Add((at, P.Ahead, 170, 70, Guard - 4)); P.Roofs.Add((at, P.Ahead, 408, 158, Guard)); P.Roofs.Add((at, P.Ahead, 58, 42, 1960)); P.Spots.Add(new(Zone.Palace, P.At(at), 96, 1500, "The tower of the Sovereign", "Two kilometers of stone and glass, like a sword that a giant left in the lawn. Six plates of marble without rails carry visitors to the top. Nobody has ever complained about them twice."));
            P.Spots.Add(new(Zone.Palace, new(at.X, Guard + 2, at.Y), 190, 40, "The winter on the roof", "Snow, dark pines and a frozen lake, above the clouds and above everybody else. It has been winter up here for as long as anyone remembers.")); P.Moored.Add((ShipKind.Shuttle, new(at.X, 1957 + Level, at.Y), yaw + .6f, 34));
            // Trees that keep their snow all year stand on the guard of the sword, on both sides of a frozen lake.
            for (int i = 0; i < 90; i++) { float x = P.Rand(-196, 196), z = P.Rand(-70, 70); if (Math.Abs(x) < 44 && Math.Abs(z) < 40 || Ice(x, z) < 1.15f || Math.Abs(x) > 160 && Math.Abs(z) > 48 || Math.Abs(z) < 7 && x < 0) continue; float s = P.Rand(.35f, .85f); var p = at + P.Right * x + P.Ahead * z; P.Put("pine", p, P.Rand(0, 6), new Vector3(s, s * P.Rand(.9f, 1.2f), s), new Color("2c4a40").Lerp(new("d4dfe4"), P.Rand(.1f, .6f)), Snow(x, z) - .3f); }
            for (int i = 0; i < 14; i++) { float x = P.Rand(-180, 180), z = P.Rand(-66, 66); if (Math.Abs(x) < 48 && Math.Abs(z) < 40 || Ice(x, z) < 1.1f) continue; float s = P.Rand(.12f, .3f); P.Put(CityParts.Any("boulder", P.rng), at + P.Right * x + P.Ahead * z, P.Rand(0, 6), Vector3.One * s, new Color("c4ccd2"), Snow(x, z) - .4f); }
        }
        static float Ice(float x, float z) { float a = (x - 118) / 58, b = (z + 6) / 36; return MathF.Sqrt(a * a + b * b) * (1 + .09f * MathF.Sin(MathF.Atan2(b, a) * 3 + 1)); }
        /// <summary>The snow on the guard of the sword, measured from its middle.</summary>
        float Snow(float x, float z) => Level + Guard + .5f + 7 * (P.noise.Hills(x / 60 + 5, z / 60, 3) - .25f) * Smooth(1, 1.7f, Ice(x, z)) * Smooth(202, 170, Math.Abs(x)) * Smooth(77, 58, Math.Abs(z)) * Smooth(34, 60, Math.Abs(x) + Math.Abs(z) * .5f);
        void Halls()
        {
            float yaw = Face(-P.Ahead); P.Put("senate", House, yaw, 1, Level - .2f); P.Spots.Add(new(Zone.Palace, P.At(House), 108, 76, "The Senate", "A funnel of white marble. Ten rings of benches go down to a small round floor, so that whoever speaks has to look up at everybody."));
            foreach (var (x, y) in new[] { (320f, 268f), (506, 284) }) { P.Solid("black_hall", P.Local(x, y), -P.Ahead, 1, night); P.Spots.Add(new(Zone.Palace, P.At(P.Local(x, y)), 78, 58, "Hall of state", "Black marble and golden giants. In here the Society counts its people, its ships and its money, in that order when somebody asks.")); }
            foreach (var (x, y, s) in new[] { (-800f, 440f, 1f), (-880, 372, .78f), (-735, 392, .7f), (-845, 520, .62f), (-930, 450, .5f) }) P.Solid("moon_spire", P.Local(x, y), P.Right, s, Colors.White); foreach (var (x, y) in new[] { (-770f, 330f), (-900, 540) }) P.Solid("high_hall_a", P.Local(x, y), P.Right, 1.1f, Look.HighWalls[0]); P.Spots.Add(new(Zone.Palace, P.At(P.Local(-820, 440)), 120, 300, "The western spires", "The children of the best families are taught here. The lessons are strict, and the view is supposed to help."));
            P.Put("white_bridge", P.Local(0, -120), Face(P.Right), 1, Level - 8.9f); foreach (var (x, y) in new[] { (0f, -240f), (0, 130), (0, -1240) }) P.Solid("moon_gate", P.Local(x, y), -P.Ahead, 1, Colors.White);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) P.Solid("statue", P.Local(e * (40 + i * 26) + (i == 2 ? 0 : 0), 322), -P.Ahead, 1, Colors.White); foreach (float x in new[] { 350f, 470 }) P.Put("plaza", P.Local(x, 176), yaw, .7f); P.Put("plaza", P.Local(0, 284), yaw, 1); P.Spots.Add(new(Zone.Plaza, P.At(P.Local(0, 290)), 60, 12));
        }
        void Pads(Block b)
        {
            // Pads for shuttles, hidden between tall trees.
            for (int i = 0; i < 6; i++) { var p = b.At(i % 3 * .34f + .16f, i / 3 * .5f + .25f); P.Solid("landing_pad", p, -P.Ahead, 1.05f, Colors.White); P.Pads.Add(P.At(p) + new Vector3(0, 8.5f, 0)); } for (int i = 0; i < 34; i++) P.Tree(b.At(P.Chance(.5f) ? P.Rand(-.06f, .02f) : P.Rand(.98f, 1.06f), P.Rand()), P.Rand(1.6f, 2.3f)); for (int i = 0; i < 40; i++) P.Tree(b.At(P.Rand(), P.Chance(.5f) ? P.Rand(-.07f, .01f) : P.Rand(.99f, 1.07f)), P.Rand(1.6f, 2.3f)); P.Spots.Add(new(Zone.Port, P.At(b.Mid), 80, 20, "Landing pads", "Round pads among tall trees, for guests who were asked to come and for guests who were told to."));
        }
        void Villa(Vector2 at, int kind)
        {
            var front = (Sword - at).Normalized(); P.Solid($"estate_{"abc"[kind]}", at, front, 1, Look.HighWalls[kind]); var side = Side(front); P.Spots.Add(new(Zone.High, P.At(at), 56, 30));
            for (int i = 0; i < 26; i++) { float x = P.Rand(-52, 52), z = P.Rand(-44, 44); if (Math.Abs(x) < 44 && Math.Abs(z) < 34) continue; P.Tree(at + side * x + front * z, P.Rand(.5f, .9f), i % 2 == 0); }
        }
        /// <summary>Lamps, benches and white trees with lilac crowns along the walks.</summary>
        void Walks()
        {
            foreach (var s in P.Streets)
            {
                bool broad = s.Width > 15; float len = 0; for (int i = 0; i + 1 < s.Line.Length; i++) len += s.Line[i].DistanceTo(s.Line[i + 1]); int n = 0; for (float t = 8; t < len - 6; t += broad ? 13 : 17, n++) foreach (int e in broad ? new[] { -1, 1 } : [n % 2 * 2 - 1])
                { var (p, d) = Along(s.Line, t); var q = p + Side(d) * e * (s.Width / 2 + 3); if (P.Bare(q) < 1 || P.Blocked(q) || Taken(q, 0)) continue; if (n % 4 == 0) P.Put("lamp", q, Face(p - q), .8f); else Lilac(q, P.Rand(.8f, 1.25f)); }
            }
            for (int i = 0; i < 150; i++) { var p = Sword + Vector2.FromAngle(P.Rand(0, MathF.Tau)) * P.Rand(132, 300); if (Stream(p) < 9 || P.Bare(p) < 1 || Taken(p, 4) || P.Blocked(p) || Math.Abs(Axes(p).Side) < 60 && Axes(p).Up < 520) continue; if (P.Chance(.5f)) Lilac(p, P.Rand(.8f, 1.5f)); else { P.Tree(p, .8f, true); for (int k = 0; k < 3; k++) P.Put("shrub", p + Vector2.FromAngle(P.Rand(0, 6)) * P.Rand(3, 9), k, P.Rand(1, 1.8f)); } }
        }
        void Lilac(Vector2 p, float s) { float yaw = P.Rand(0, 6); P.Put("ivory_trunk", p, yaw, new Vector3(s, s, s), new Color("fffaf0")); P.Put("lilac_crown", p, yaw, new Vector3(s, s, s), new Color("8f78c4").Lerp(new("c8a8dc"), P.Rand())); }
        bool Taken(Vector2 p, float room) { var (side, up) = Axes(p); return P.Blocks.Any(b => Math.Abs((p - b.Mid).Dot((b.Corners[1] - b.Corners[0]).Normalized())) < b.Wide / 2 + room && Math.Abs((p - b.Mid).Cross((b.Corners[1] - b.Corners[0]).Normalized())) < b.Deep / 2 + room) || p.DistanceTo(House) < 128 || side is > 225 and < 602 && up is > 205 and < 340 || p.DistanceTo(P.Local(-820, 440)) < 60; }
        /// <summary>1 inside a wood, 0 in the open. Woods keep away from walks, halls and water.</summary>
        float Wood(Vector2 p)
        {
            var (side, up) = Axes(p); float d = p.DistanceTo(P.Local(0, 240)), t = Smooth(.47f, .56f, P.noise.At(p.X / 230, p.Y / 230) + .12f * (P.noise.At(p.X / 60, p.Y / 60) - .5f) - .16f * Smooth(620, 420, d)); if (t <= 0 || d < 250 || Shore(side, up) < 16 || p.DistanceTo(Sword) < 300 || Math.Abs(side) < 60 && up is < 330 and > -1400 || P.Bare(p) < 1.2f || Taken(p, 14)) return 0;
            foreach (var s in P.Streets) for (int i = 0; i + 1 < s.Line.Length; i++) if (Geometry2D.GetClosestPointToSegment(p, s.Line[i], s.Line[i + 1]).DistanceSquaredTo(p) < 260) return 0; return t;
        }
        void Woods()
        {
            // Old woods with glades in them. Along the first view they stay low and let the tower stand free.
            for (int i = 0; i < 26000; i++)
            {
                var p = P.Centre + Vector2.FromAngle(P.Rand(0, MathF.Tau)) * R * 3.1f * MathF.Pow(P.Rand(), .72f); bool wild = p.DistanceTo(P.Centre) > 2600; if (wild ? P.Bare(p) < 1 || P.noise.At(p.X / 230, p.Y / 230) < .5f : Wood(p) < (P.Chance(.06f) ? -1 : .4f) || P.Bare(p) < 1 || Taken(p, 10) || P.Blocked(p) || p.DistanceTo(Sword) < 300) continue;
                if (P.Chance(.36f)) { float s = P.Rand(1.1f, 1.9f); P.Put("pine", p, P.Rand(0, 6), new Vector3(s, s * P.Rand(.9f, 1.25f), s), new Color("2f5138").Lerp(new("55744a"), P.Rand())); } else { float s = P.Rand(1.4f, 2.5f); P.Put(CityParts.Any("tree_round", P.rng), p, P.Rand(0, 6), new Vector3(s, s * P.Rand(.85f, 1.15f), s), new Color("2b4a28").Lerp(new("4f6f34"), P.Rand())); }
            }
        }
        /// <summary>The cities of the moon, far away on every side: a fence of towers in the haze.</summary>
        public override void Spread()
        {
            for (int k = 0; k < 15; k++) { float turn = k * MathF.Tau / 15 + P.Rand(-.1f, .1f), away = P.Rand(6400, 9800); var mid = P.Centre + Vector2.FromAngle(turn) * away; for (int i = 0; i < 9; i++) { var p = mid + new Vector2(P.Rand(-1, 1), P.Rand(-1, 1)) * 900; float s = P.Rand(.9f, 1.7f); P.Put(new[] { "kilotower_a", "kilotower_b", "kilotower_c" }[i % 3], p, P.Rand(0, 6), new Vector3(s * 1.5f, s, s * 1.5f), new Color("c4ccd8"), P.Bare(p) - 20); } }
            for (int i = 0; i < 50; i++) { var p = P.Centre + Vector2.FromAngle(P.Rand(0, MathF.Tau)) * R * P.Rand(.4f, 2.4f); if (Taken(p, 20) || P.Blocked(p) || p.DistanceTo(Sword) < 330) continue; float s = P.Rand(.3f, 1.1f); P.Put(CityParts.Any("boulder", P.rng), p, P.Rand(0, 6), new Vector3(s, s * .7f, s), Look.Rock.Lightened(.2f), P.Bare(p) - .5f); }
        }

        // ------------------------------------------------------------ snow and clouds

        public override IEnumerable<Sheet> Sheets(bool low)
        {
            var at = Sword; void White(ShaderMaterial m) { m.SetShaderParameter("lush", 0f); m.SetShaderParameter("soil", new Color("e6edf2")); m.SetShaderParameter("rock", new Color("b9c6d0")); m.SetShaderParameter("snow_line", 0f); m.SetShaderParameter("span", 1f); m.SetShaderParameter("water", -9999f); }
            yield return new(CityPlan.Surface(61, 25, (i, j) => { float x = (i / 30f - 1) * 202, z = (j / 12f - 1) * Math.Min(77, 77 - Math.Max(0, Math.Abs(x) - 157)); var p = at + P.Right * x + P.Ahead * z; return new(p.X, Snow(x, z), p.Y); }, true), "ground", White);
            void Frozen(ShaderMaterial m) { White(m); m.SetShaderParameter("soil", new Color("5d8298")); m.SetShaderParameter("rock", new Color("456f88")); m.SetShaderParameter("snow", 1f); m.SetShaderParameter("snow_line", 1e6f); }
            yield return new(CityPlan.Surface(49, 6, (i, j) => { float a = i * MathF.Tau / 48, k = 1.04f * j / 5 / (1 + .09f * MathF.Sin(a * 3 + 1)); var p = at + P.Right * (118 + 58 * k * MathF.Cos(a)) + P.Ahead * (-6 + 36 * k * MathF.Sin(a)); return new(p.X, Level + Guard + .75f, p.Y); }), "ground", Frozen);
            // Seen from the air the woods are one dark roof of leaves. The trees stand in it.
            void Leaves(ShaderMaterial m) { foreach (var (k, c) in new[] { ("soil", "1c2c1a"), ("rock", "182616"), ("green", "294023") }) m.SetShaderParameter(k, new Color(c)); m.SetShaderParameter("lush", .8f); m.SetShaderParameter("span", 1f); } int n = low ? 151 : 261; float L(int i) { float t = 2f * i / (n - 1) - 1; return MathF.Sign(t) * (1500 * Math.Abs(t) + 2100 * MathF.Pow(Math.Abs(t), 3)); }
            yield return new(CityPlan.Surface(n, n, (i, j) => { var p = new Vector2(L(i), L(j)); float w = Wood(p); return new(p.X, P.Bare(p) - 3 + w * (8 + 7 * P.noise.At(p.X / 17, p.Y / 17)), p.Y); }), "ground", Leaves, true);
            // The upper third of the tower stands above the clouds.
            foreach (var (y, cover, thick) in low ? new[] { (1240f, .56f, .8f) } : [(1190f, .50f, .6f), (1240, .58f, .8f), (1290, .47f, .5f)]) yield return new(CityPlan.Surface(9, 9, (i, j) => new(at.X + (i - 4) * 300, y, at.Y + (j - 4) * 300)), "haze", m => { m.SetShaderParameter("cover", cover); m.SetShaderParameter("thick", thick); m.SetShaderParameter("reach", new Vector4(at.X, at.Y, 0, 1150)); m.SetShaderParameter("grain", 1500f); m.SetShaderParameter("drift", 4f); });
        }

        // ------------------------------------------------------------ life

        public override bool Cars => false; public override bool Trams => false;
        public override void People(CityPeople c, CityLife life)
        {
            c.Town(); Vector3 V(float x, float y, float up) { var p = P.Local(x, up); return new(p.X, y, p.Y); } Vector3 On(float x, float up) => P.At(P.Local(x, up)) + new Vector3(0, .05f, 0); var toUs = Face(-P.Ahead);
            foreach (var w in walks) c.Walkway([.. w.Select(q => { var p = On(q.X, q.Y); return new Vector2(p.X, p.Z); })], Zone.Palace, w[0].Width > 15 ? 12 : 4, w[0].Width / 2 - 1.5f); c.Walkway([.. Enumerable.Range(0, 25).Select(i => V(0, Level + .2f + 5 * (1 - MathF.Pow((i - 12) / 12f, 2)), -210 + i * 7.5f))], Zone.Palace, 14, 5);
            c.Walkway([.. Enumerable.Range(0, 64).Select(i => V(MathF.Sin(i * MathF.Tau / 64) * 118, Level + .1f, 520 - MathF.Cos(i * MathF.Tau / 64) * 118))], Zone.Palace, 11, 4, true); c.Gathering(V(0, Level + 5.05f, 452), Zone.Palace, 60, 6, 20); c.Gathering(V(0, Guard + Level + .7f, 484), Zone.Palace, 16, 2, 9);
            // The guard of the Sovereign at every door, and two giants at the ivory doors of the Senate.
            var h = Axes(House); c.Posts("Gray", [.. Enumerable.Range(0, 20).Select(i => (V((i % 2 * 2 - 1) * 12, Level + .1f, 408 - i / 2 * 11), toUs)), .. Enumerable.Range(0, 16).Select(i => { var o = Vector2.FromAngle(i * MathF.Tau / 16) * 88; return (new Vector3(Sword.X + o.X, Level + 5.05f, Sword.Y + o.Y), Face(o)); }), .. Enumerable.Range(0, 8).Select(i => (V(h.Side + (i % 2 * 2 - 1) * 33, Level, h.Up - 126 - i / 2 * 9), toUs)), .. new[] { 320f, 506 }.SelectMany(x => Enumerable.Range(0, 6).Select(i => (V(x - 40 + i * 16, Level + .05f, 205), toUs)))]);
            c.Posts("Obsidian", [(V(h.Side - 9.5f, Level + 3, h.Up - 123.5f), toUs), (V(h.Side + 9.5f, Level + 3, h.Up - 123.5f), toUs)]); Senators(c, life);
            foreach (var (r, y, n) in new[] { (320f, 900f, 700f), (520, 420, 900), (1500, 240, 1300) }) c.Lane("patrol_craft", [.. Enumerable.Range(0, 48).Select(i => V(MathF.Sin(i * MathF.Tau / 48) * r, y + 30 * MathF.Sin(i * .52f), 520 - MathF.Cos(i * MathF.Tau / 48) * r))], n, 44, 6000, 1.4f, 5, true);
            foreach (var p in P.Things["lamp"]) life.Shine(p.At + new Vector3(0, 5.2f, 0), 2.6f, Look.Lamp with { A = 0 }); foreach (float x in new[] { -34f, 34 }) for (int i = 0; i < 4; i++) life.Shine(V(x, Level + 9 + i * 14, 494), 14, new(.62f, .72f, 1, 0));
        }
        /// <summary>Golds on all ten rings of benches, turned to the one who speaks.</summary>
        void Senators(CityPeople c, CityLife life)
        {
            var r = new Random(13); var all = new List<(string Figure, (Vector3, float, Color, Stance) Who)>(); for (int ring = 0; ring < 10; ring++) { float d = 15 + ring * 8.4f + 3.3f, y = Level + 4.7f + (ring + 1) * 6.6f; int n = (int)(d * MathF.Tau / 1.7f); for (int i = 0; i < n; i++) { float a = (i + .3f * (float)r.NextDouble()) * MathF.Tau / n; if (r.NextDouble() > .52 || Math.Abs(MathF.Sin((a + MathF.PI / 8) * 4)) < 3.4f / d * 4) continue; var o = Vector2.FromAngle(a); var (f, paint) = c.Dress(r.Next(9) == 0 ? "White" : "Gold", Zone.Palace); all.Add((f, (new(House.X + o.X * d, y, House.Y + o.Y * d), Face(-o), paint, r.Next(14) == 0 ? Stance.Talks : Stance.Sits))); } }
            foreach (var g in all.GroupBy(x => x.Figure)) life.Stand(g.Key, [.. g.Select(x => x.Who)], CityLife.Part.Always); c.Posts("Gold", [(new(House.X, Level + 5, House.Y), Face(P.Ahead))]); c.Posts("White", [(new(House.X + 6, Level + 4, House.Y + 2), Face(P.Ahead)), (new(House.X - 6, Level + 4, House.Y + 2), Face(P.Ahead))]);
        }

        // ------------------------------------------------------------ the match and the camera

        public override IReadOnlyList<Stop> Stops()
        {
            var h = House; float Bowl(Vector2 p) { float d = p.DistanceTo(h); return d > 118 ? P.Y(p) : d > 98 ? Level + 79 : d < 15 ? Level + 4 : Level + 4 + 6.6f * MathF.Ceiling((d - 15) / 8.4f); } float Deck(Vector2 p) { var d = p - Sword; float x = d.Dot(P.Right), z = d.Dot(P.Ahead); return Math.Abs(x) < 204 && Math.Abs(z) < 79 ? Math.Max(Snow(x, z), Level + Guard) : Level + 1500; }
            return
            [
                First with { Name = "The park", Text = "Woods, lakes and one tower. No car has ever been allowed in here.", On = P.Local(0, 330), Reach = 1500, Widest = 3600, Far = 60000, Shade = 2600, Lift = 640, Fov = 60 },
                new("The Senate", h, Look.ViewAz + 12, 40, 118) { Text = "Ten rings of white benches, and one small floor in the middle for whoever has to speak.", Reach = 92, Widest = 420, Floor = Bowl, Fov = 58, Hall = true },
                new("The foot of the tower", P.Local(0, 400), Look.ViewAz + 24, 3, 215) { Text = "Vines in three colors have climbed the first hundred meters. It took them seven hundred years.", Reach = 420, Widest = 700, Far = 60000, Lift = 62, Fov = 66 },
                new("The winter on the roof", Sword + P.Right * 92 - P.Ahead * 6, Look.ViewAz - 62, 9, 78) { Text = "A frozen lake above the clouds, where the Sovereign likes to walk.", Reach = 110, Widest = 230, Far = 60000, Lift = 4, Fov = 60, Floor = Deck },
            ];
        }
        public override (string Name, string Text)? Tell(string model) => model switch
        {
            "estate_a" or "estate_b" or "estate_c" => ("Villa", "Seven levels, a high wall, and a wood of its own. The neighbors are a rumor."), "ivory_trunk" or "lilac_crown" => ("Lilac tree", "The trunk is as white as ivory. Carvers made it that way for somebody's wedding."), "white_bridge" => ("The white bridge", "Limestone from Earth. It is said to have cost more than the lake."), "moon_gate" => ("Gate with a crescent", "The sign of the House that has ruled from here longer than anyone."),
            "moon_spire" => ("Spire", "Dark glass with thorns, much photographed and rarely loved."), "kilotower_a" or "kilotower_b" or "kilotower_c" => ("The cities of Luna", "Three billion people live behind that haze. From here they are a fence."), "pine" => ("Pine", "The woods of the Citadel are older than most Houses."), _ => null,
        };
        public override bool Mute(string model) => model is "sword_tower" or "sword_vines" or "senate" or "black_hall" || base.Mute(model);
    }
}
