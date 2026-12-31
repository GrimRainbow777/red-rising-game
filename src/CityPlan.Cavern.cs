using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public sealed partial class CityPlan
{
    /// <summary>
    /// Lykos: a common hollowed out of the rock, with a gallows in the middle, homes cut into the walls one above the other, and a screen with four sides hanging over it all.
    /// The Webbery and the deep shaft lie apart, behind tunnels, and a kilometer above them stands a forest that nobody down here has been told about.
    /// </summary>
    sealed class Cavern(CityPlan plan) : Layout(plan)
    {
        // Rows of homes, the height of one row, how far each row steps back, and how wide the floor is.
        const int Rows = 12, Turns = 360; const float Story = 7.7f, Ledge = 2.5f, Floor0 = 112, Above = 1000; const float Top = Rows * Story, Screen = 60, Side0 = 24, High = 14, Turn = .35f;
        Vector2 Silk => P.Local(350, 60); Vector2 Deep => P.Local(-370, 80); Vector2 Pot => P.Local(6, 50); Vector2 Lift => P.Local(6, 50);
        /// <summary>The tunnels to the other townships, by their direction, seen from the middle.</summary>
        static readonly float[] mouths = [14, 68, 121, 196, 248, 305];
        Vector2 Dir(float degrees) { var (s, c) = MathF.SinCos(MapGeo.Rad(degrees)); return P.Right * s + P.Ahead * c; }
        float Angle(Vector2 d) => Mathf.PosMod(Mathf.RadToDeg(MathF.Atan2(d.Dot(P.Right), d.Dot(P.Ahead))), 360);
        float Foot(float deg) { float a = MapGeo.Rad(deg); return Floor0 * (1 + .09f * MathF.Sin(a * 3 + 1) + .05f * MathF.Sin(a * 5 + 2.4f)) + 3 * (P.noise.At(MathF.Cos(a) * 5 + 9, MathF.Sin(a) * 5 + 9) - .5f); }
        static float Gap(float a, float b) { float d = Math.Abs(a - b) % 360; return Math.Min(d, 360 - d); }
        /// <summary>The wall of a row at its floor.</summary>
        float Wall(float deg, int row) => Foot(deg) + row * Ledge + 1.1f * (P.noise.At(deg * .21f + row * 7.3f, row * 3.1f) - .5f);
        float Rim(float deg) => Foot(deg) + Rows * Ledge;

        public override (float, float, float) Grid => (4, 470, 520);
        public override void Form() { }
        public override float Land(Vector2 p) => p.DistanceTo(Deep) < 48 ? -140 : .5f * (P.noise.Hills(p.X / 26, p.Y / 26, 3) - .5f) * Smooth(26, 50, p.DistanceTo(P.Centre));
        public override bool Covered => false;
        public override float Roof(Vector2 p) { var d = p - P.Centre; float t = Math.Min(1, d.Length() / Rim(Angle(d))); return Top + 52 * MathF.Sqrt(1 - t * t) - 9 * P.noise.Ridges(p.X / 40, p.Y / 40, 3) * (1 - t) - 16 * MathF.Pow(P.noise.At(p.X / 13, p.Y / 13), 5) * Smooth(1, .9f, t); }
        public override bool Inside(Vector2 p) => p.Length() < 110;
        public override int RoomOf(Vector3 at) { var p = new Vector2(at.X, at.Z); return at.Y > 600 ? 3 : p.DistanceTo(Silk) < 110 ? 1 : p.DistanceTo(Deep) < 130 ? 2 : 0; }

        // ------------------------------------------------------------ the common

        public override void Lay()
        {
            void Add(Zone z, float deg, float away, float wide, float deep, bool plain = true) { var d = Dir(deg); P.Plot(z, P.Centre + d * away, wide, deep, -d).Plain = plain; }
            Add(Zone.Plaza, 0, .01f, 62, 62); Add(Zone.Market, 95, 84, 46, 26); Add(Zone.Mine, 305, 86, 40, 26); Add(Zone.Barracks, 41, 80, 44, 26); Add(Zone.Low, 222, 84, 30, 18); Add(Zone.Low, 158, 84, 30, 18); Add(Zone.Low, 274, 84, 26, 18);
        }
        public override void Build()
        {
            foreach (var b in P.Blocks) { (b.Green, b.Paved) = (0, .2f); if (b.Zone == Zone.Barracks) P.Drills.Add(P.YardOf(b)); }
            P.Spots.Add(new(Zone.Plaza, P.At(P.Centre), 34, 22)); P.Spots.Add(new(Zone.Barracks, P.At(Pot) with { Y = Roof(Pot) - 34 }, 16, 0)); foreach (var b in P.Blocks.Where(b => b.Zone is Zone.Market or Zone.Mine)) P.Spots.Add(new(b.Zone, P.At(b.Mid), 22, 13));
            P.Solid("gallows", P.Centre, -P.Ahead, 1, Colors.White); P.Put("pot", Pot, 0, 1, Roof(Pot) + 1);
            Homes(); Webbery(); Shaft(); Surface();
            // Long tables in rings, turned to the dance.
            foreach (var (r, n) in new[] { (43f, 22), (52f, 27), (61f, 30) }) for (int i = 0; i < n; i++) { float a = i * 360f / n + r; var p = P.Centre + Dir(a) * (r + P.Rand(-1.2f, 1.2f)); if (P.Chance(.14f) || p.DistanceTo(Lift) < 11 || mouths.Any(m => Gap(m, a) < 6) || P.Blocks.Any(b => b.Zone is Zone.Market or Zone.Mine or Zone.Barracks && p.DistanceTo(b.Mid) < 23)) continue; P.Put("long_table", p, Face(Dir(a)) + P.Rand(-.15f, .15f)); }
        }
        void Homes()
        {
            string[] kinds = ["cave_home_a", "cave_home_b", "cave_home_c"]; Color[] paint = [new("a87a5c"), new("8f6450"), new("9d8a78"), new("7f6a5e"), new("a8583c")];
            foreach (float m in mouths) { var d = Dir(m); P.Put("tunnel_arch", P.Centre + d * (Wall(m, 0) + 1), Face(-d), 1, 0); }
            for (int row = 0; row < Rows; row++)
            {
                float y = row * Story, step = 7.1f / Wall(0, row) * 57.3f; for (float a = row * 1.7f; a < 360 + row * 1.7f - step; a += step)
                {
                    // At the top lie the stores, and some places are bare rock.
                    if (row < 2 && mouths.Any(m => Gap(m, a) < 6.2f) || P.Rand() < (row > 9 ? .55f : .07f)) { Bare(a, row); continue; } var d = Dir(a); var p = P.Centre + d * (Wall(a, row) - .25f); if (row == 0 && !P.Chance(.35f)) { if (P.Chance(.5f)) { P.Put("tavern", p, Face(-d), new Vector3(1, 1, 1), paint[P.rng.Next(5)], 0); a += step * 1.3f; } continue; }
                    P.Put(kinds[P.rng.Next(3)], p, Face(-d) + P.Rand(-.05f, .05f), new Vector3(1.05f, P.Rand(.94f, 1.08f), 1), paint[P.rng.Next(5)], y); if (row < Rows - 1 && P.Chance(.17f)) { var q = P.Centre + Dir(a + step * .5f) * (Wall(a + step * .5f, row + 1) - Ledge - .2f); P.Put("rope_ladder", q, Face(-d), 1, y); }
                }
            }
            // Where the rock is bare the angry paint their signs, and beside the tunnels, where everybody passes.
            void Bare(float a, int row) { if (row is > 0 and < 7) P.Paints.Add(new(new(P.Centre.X + Dir(a).X * (Wall(a, row) - .5f), row * Story + 3.6f, P.Centre.Y + Dir(a).Y * (Wall(a, row) - .5f)), Face(-Dir(a)), 5, 5)); }
            for (int i = 0; i < 90; i++) { float a = P.Rand(0, 360); if (mouths.Any(m => Gap(m, a) < 7)) continue; var p = P.Centre + Dir(a) * (Foot(a) - P.Rand(3, 9)); P.Put("crate", p, P.Rand(0, 6), new Vector3(.7f, P.Rand(.4f, .8f), P.Rand(.3f, .5f)), new Color("6b4a35").Lerp(new("8a8078"), P.Rand())); }
        }

        // ------------------------------------------------------------ the Webbery, the deep, and the world above

        const float SilkWide = 60, SilkHigh = 58, DeepWide = 76, DeepHigh = 74;
        static readonly float[] beams = [11, 22, 33, 44];
        /// <summary>Girders on four levels, along and across.</summary>
        IEnumerable<(Vector3 A, Vector3 B)> Girders()
        {
            foreach (var (y, k) in beams.Select((y, k) => (y, k))) for (int i = -2; i <= 2; i++) { float off = i * 17 + k % 2 * 6, wide = MathF.Sqrt(Math.Max(0, 1 - y * y / 1.1f / (SilkHigh * SilkHigh))) * SilkWide, half = MathF.Sqrt(Math.Max(0, wide * wide - off * off)) + 3; if (half < 14) continue; var (u, v) = k % 2 == 0 ? (P.Right, P.Ahead) : (P.Ahead, P.Right); var a = Silk + v * off - u * half; var b = Silk + v * off + u * half; yield return (new(a.X, y, a.Y), new(b.X, y, b.Y)); }
        }
        void Webbery()
        {
            for (int i = 0; i < 14; i++) { float a = i * 360f / 14 + 9; P.Put("silk_pole", Silk + Dir(a) * (i % 2 == 0 ? 25 : 40), Face(-Dir(a)), 1, 0); } for (int i = 0; i < 8; i++) P.Put("long_table", Silk + Dir(i * 45) * 13, Face(Dir(i * 45)), 1, 0);
            P.Put("tunnel_arch", Silk - P.Right * 57, Face(P.Right), 1, 0); P.Spots.Add(new(Zone.Works, P.At(Silk), 40, 12, "Webbery", "Spiderworms made by carvers crawl on the old girders and spin. The women of the clans wind the silk on silver poles, for gowns that will be worn on a surface they have only heard lies about."));
        }
        void Shaft()
        {
            P.Put("claw_drill", Deep, Face(P.Ahead) + .35f, new Vector3(1, 1, 1), Colors.White, 6); P.Put("tunnel_arch", Deep + P.Right * 69, Face(-P.Right), 1, 0); P.Put("tunnel_arch", Deep - P.Ahead.Rotated(.5f) * 70, Face(P.Ahead.Rotated(.5f)), 1, 0);
            for (int i = 0; i < 26; i++) { var d = Dir(P.Rand(0, 360)); P.Put(P.Chance(.3f) ? "helium_tank" : "crate", Deep + d * P.Rand(56, 66), P.Rand(0, 6), P.Chance(.3f) ? .3f : .8f, 0); }
            P.Spots.Add(new(Zone.Works, P.At(P.Local(-370 + 50, 80)), 90, 16, "The deep shaft", "The clawDrill has ten fingers and hangs ninety meters below the seat of its Helldiver. Gas pockets, pitvipers and heat take the ones who are slow, and now and then one who is not."));
        }
        /// <summary>The hills of the taiga over the mine.</summary>
        float Hill(Vector2 p) { float d = p.Length(); return Above + 46 * (P.noise.Hills(p.X / 420, p.Y / 420, 4) - .5f) * Smooth(90, 420, d) + 620 * Smooth(1500, 5200, d) * P.noise.Ridges(p.X / 1700, p.Y / 1700, 4); }
        void Surface()
        {
            P.Put("pit_head", P.Centre, Face(-P.Ahead) + .5f, 1, Above); var deck = P.Local(132, 40); P.Put("deck_black", deck, Face(-P.Right), 1, Hill(deck) + .4f); P.Put("barracks", P.Local(-104, 46), Face(P.Right), .7f, Hill(P.Local(-104, 46))); P.Put("water_tank", P.Local(-96, 82), 0, .8f, Hill(P.Local(-96, 82))); P.Put("gun_tower", P.Local(-70, -62), Face(-P.Ahead), .8f, Hill(P.Local(-70, -62)));
            for (int i = 0; i < 3400; i++)
            {
                var p = Vector2.FromAngle(P.Rand(0, MathF.Tau)) * (84 + 1750 * MathF.Pow(P.Rand(), 1.15f)); float road = Math.Abs((p - deck).Dot(P.Ahead.Rotated(.25f)) + 30 * MathF.Sin(p.X / 90)); if (p.DistanceTo(deck) < 62 || p.DistanceTo(P.Local(-100, 60)) < 48 || p.DistanceTo(P.Local(-70, -62)) < 20 || road < 9 && (p - deck).Dot(P.Right) > 0 || P.noise.At(p.X / 170 + 40, p.Y / 170) < .26f) continue;
                float s = P.Rand(.65f, 1.45f); var frost = new Color("2c4a40").Lerp(new Color("b4c4c8"), P.Rand(0, .5f)); P.Put("pine", p, P.Rand(0, 6), new Vector3(s, s * P.Rand(.9f, 1.25f), s), frost, Hill(p) - .3f);
            }
            for (int i = 0; i < 70; i++) { var p = Vector2.FromAngle(P.Rand(0, MathF.Tau)) * P.Rand(80, 900); float s = P.Rand(.4f, 1.5f); P.Put(CityParts.Any("boulder", P.rng), p, P.Rand(0, 6), new Vector3(s, s * .7f, s), new Color("8c8680"), Hill(p) - .6f); }
            for (int i = 0; i < 10; i++) P.Put("lamp", P.Local(60 + i % 5 * 9, i < 5 ? 14 : 66), 0, 1, Hill(P.Local(60 + i % 5 * 9, i < 5 ? 14 : 66)));
            P.Spots.Add(new(Zone.Port, new(P.Centre.X, Above, P.Centre.Y), 60, 24, "The pit head", "A blister of metal in the frost, with one deck for the shuttles. Under it the Grays live in a nest three hundred meters deep. The miners are told that nothing can breathe up here."));
        }
        public override void Spread() { }

        // ------------------------------------------------------------ rock

        /// <summary>The walls of the common: rows of ledges that step back, with the tunnels cut through the lowest two, and the roof above.</summary>
        public override IEnumerable<Sheet> Sheets(bool low)
        {
            int turns = low ? Turns / 2 : Turns, dome = low ? 10 : 22; Vector3 At(int i, int j)
            {
                float deg = i % turns * 360f / turns; var d = Dir(deg); bool open = mouths.Any(m => Gap(m, deg) * Foot(deg) / 57.3f < 7.2f); float Row(int k) => k < 2 && open ? Foot(deg) + 47 : Wall(deg, k);
                if (j < Rows * 2) { int k = j / 2; float r = Row(k), y = k * Story - (k == 0 ? 1 : 0); if (j % 2 == 1) { r += .5f; y = (k + 1) * Story - .02f; if (k == 0) y = open ? Story : y; } var p = P.Centre + d * r; return new(p.X, y, p.Y); }
                float t = (j - Rows * 2) / (float)dome, c = Rim(deg) * MathF.Cos(t * MathF.PI / 2); var q = P.Centre + d * c; return new(q.X, j == Rows * 2 ? Top : Roof(q), q.Y);
            }
            void Rock(ShaderMaterial m) { m.SetShaderParameter("lush", 0f); m.SetShaderParameter("strata", .5f); }
            yield return new(CityPlan.Surface(turns + 1, Rows * 2 + dome + 1, At), "ground", Rock);
            Vector3 Hall(Vector2 mid, float wide, float high, int i, int j, int n, int rows) { float a = i % n * 360f / n, t = j / (float)rows * MathF.PI / 2; var d = Dir(a); float r = wide * MathF.Pow(MathF.Cos(t), .62f) * (1 + .10f * MathF.Sin(MapGeo.Rad(a) * 3 + mid.X)) , y = high * MathF.Sin(t); if (j == rows) r = 0; var q = mid + d * r; r += 9 * (P.noise.Hills(q.X / 24 + y / 31, q.Y / 24 + y / 17, 3) - .45f) * Smooth(rows, rows - 3, j); q = mid + d * Math.Max(0, r); return new(q.X, y - (j == 0 ? 2 : 0), q.Y); }
            yield return new(CityPlan.Surface(97, 25, (i, j) => Hall(Silk, SilkWide, SilkHigh, i, j, 96, 24)), "ground", Rock, false, 1); yield return new(CityPlan.Surface(121, 25, (i, j) => Hall(Deep, DeepWide, DeepHigh, i, j, 120, 24)), "ground", Rock, false, 2);
            // The shaft: down along its wall, then across the molten bottom.
            Vector3 Pit(int i, int j) { float a = i % 72 * 5; var d = Dir(a); float r = j == 0 ? 56 : j < 25 ? 41 + 5 * (P.noise.Hills(i % 72 * .3f + 3, j * .4f, 3) - .5f) * (i % 72 is 0 or 71 ? .4f : 1) : j == 25 ? 24 : 0, y = j == 0 ? -.4f : j == 1 ? 1.4f : j < 25 ? 1.4f - (j - 1) * 4.7f : -108 + 3 * MathF.Sin(i); if (j == 26) y = -109; var q = Deep + d * r; return new(q.X, y, q.Y); }
            void Hot(ShaderMaterial m) { Rock(m); m.SetShaderParameter("melt", new Vector4(Deep.X, -108, Deep.Y, 64)); m.SetShaderParameter("veins", .6f); m.SetShaderParameter("rock", new Color("5c3b30")); } yield return new(CityPlan.Surface(73, 27, Pit, true), "ground", Hot, false, 2);
            foreach (var s in Curtains(low)) yield return s;
            void Taiga(ShaderMaterial m) { m.SetShaderParameter("lush", .75f); m.SetShaderParameter("green", new Color("4c5a44")); m.SetShaderParameter("soil", new Color("c9d0d4")); m.SetShaderParameter("rock", new Color("7d716a")); m.SetShaderParameter("strata", .1f); m.SetShaderParameter("snow_line", 1060f); }
            const int n = 151; float L(int i) { float t = (i - (n - 1) / 2) / ((n - 1) / 2f); return MathF.Sign(t) * (400 * Math.Abs(t) + 6600 * MathF.Pow(Math.Abs(t), 3.2f)); }
            yield return new(CityPlan.Surface(n, n, (i, j) => new(L(i), Hill(new(L(i), L(j))), L(j))), "ground", Taiga, true, 3);
        }
        /// <summary>Webs between the girders and long veils of silk below them.</summary>
        IEnumerable<Sheet> Curtains(bool low)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var kind = new List<Vector2>(); var ix = new List<int>(); var r = new Random(5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            void Add(Vector3 p, Vector2 t, Vector3 up, float k) { v.Add(p); n.Add(up); uv.Add(t); kind.Add(new(k, 0)); }
            var bars = Girders().ToList(); foreach (var (a, b) in bars)
            {
                for (int k = 0; k < 2; k++) { float from = R(.1f, .6f), wide = R(6, 15) / a.DistanceTo(b), drop = R(5, 10); var p = a.Lerp(b, from); var q = a.Lerp(b, Math.Min(.95f, from + wide)); var side = (b - a).Normalized().Cross(Vector3.Up); int o = v.Count; const int w = 10, h = 5; for (int j = 0; j <= h; j++) for (int i = 0; i <= w; i++) Add(p.Lerp(q, i / (float)w) - new Vector3(0, drop * j / h, 0) + side * .35f * MathF.Sin(i * 1.9f + j * .4f), new(i / (float)w * p.DistanceTo(q) * 1.4f, j / (float)h), side, 1); for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { int e = o + j * (w + 1) + i; ix.AddRange([e, e + 1, e + w + 1, e + 1, e + w + 2, e + w + 1]); } }
                // A round web, stretched between this girder and the nearest wall or the next one.
                for (int k = 0; k < (low ? 1 : 2); k++) { var mid = a.Lerp(b, R(.12f, .88f)) + new Vector3(0, R(-1, 4), 0); var x = (b - a).Normalized().Rotated(Vector3.Up, R(-1.2f, 1.2f)); var y = Vector3.Up.Rotated(x, R(-.5f, .5f)); float size = R(4, 8); int o = v.Count; const int spokes = 14; Add(mid, new(0, 0), x.Cross(y), 0); for (int i = 0; i <= spokes; i++) { float t = i * MathF.Tau / spokes, far = size * (.9f + .12f * MathF.Sin(i % spokes * 2.7f)); Add(mid + x * MathF.Cos(t) * far + y * MathF.Sin(t) * far, new(i, 1), x.Cross(y), 0); if (i > 0) ix.AddRange([o, o + i, o + i + 1]); } }
            }
            var all = new Godot.Collections.Array(); all.Resize((int)Mesh.ArrayType.Max); all[(int)Mesh.ArrayType.Vertex] = v.ToArray(); all[(int)Mesh.ArrayType.Normal] = n.ToArray(); all[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); all[(int)Mesh.ArrayType.TexUV2] = kind.ToArray(); all[(int)Mesh.ArrayType.Index] = ix.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, all); yield return new(m, "silk", null, false, 1);
        }

        // ------------------------------------------------------------ metal, ropes and cables

        public override void Shape(CityMesh m, bool low)
        {
            var r = new Random(11); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); Vector3 V(Vector2 p, float y) => new(p.X, y, p.Y);
            // The floor around the gallows is worn stone.
            m.Mark = new(.8f, 1, 0, 0); m.Level([.. Enumerable.Range(0, 40).Select(i => P.Centre + Vector2.FromAngle(i * MathF.Tau / 40) * 30)], .32f, "ashlar");
            // Four chains hold the great screen, and small lamps mark its corners.
            for (int i = 0; i < 4; i++) { var a = P.Centre + P.Ahead.Rotated(Turn + (i + .5f) * MathF.PI / 2) * 5; m.Mark = new(.7f, .7f, 0, 0); m.Bar(V(a, Screen + High / 2 - .5f), V(a, Roof(a) + 2), .45f, .45f, "steel"); m.Mark = new(1, 0, .9f, 0); a = P.Centre + (a - P.Centre) / 5 * Side0 * .66f; m.Bar(V(a, Screen - High / 2 - 1.7f), V(a, Screen - High / 2 - .7f), .9f, .9f, "lampcool"); }
            // Cables under the roof, black and red, like creepers in a jungle.
            for (int i = 0; i < (low ? 34 : 78); i++)
            {
                float a = R(0, 360), b = a + R(35, 160), h = R(Top - 26, Top + 6), sag = R(5, 26); var p = P.Centre + Dir(a) * (Wall(a, Rows - 1) - 1); var q = P.Centre + Dir(b) * (Wall(b, Rows - 1) - 1); m.Mark = i % 3 == 0 ? new(.55f, .2f, .10f, 0) : new(.3f, .5f, 0, 0); float wide = R(.12f, .34f); Vector3 last = default; for (int k = 0; k <= 9; k++) { float t = k / 9f; var c = V(p.Lerp(q, t), h - sag * 4 * t * (1 - t)); if (k > 0) m.Bar(last, c, wide, wide, i % 3 == 0 ? "paint" : "rust"); last = c; }
            }
            // Bridges of rope and plank between the ledges, where a bay of the wall is deep.
            foreach (var (a, b, row) in bridges) Rope(m, a, b, row);
            // Lines with baskets run from the ledges to the floor.
            for (int i = 0; i < 16; i++) { float a = i * 22.5f + 11; if (mouths.Any(k => Gap(k, a) < 8)) continue; int row = 4 + i * 5 % 7; var p = V(P.Centre + Dir(a) * (Wall(a, row) - Ledge + .2f), row * Story + 3.4f); var q = V(P.Centre + Dir(a + 4) * (Foot(a) - 22), 1.2f); m.Mark = new(.7f, .4f, 0, 0); m.Bar(p, q, .09f, .09f, "cloth"); var c = p.Lerp(q, R(.2f, .8f)); m.Box(c - new Vector3(0, 1.1f, 0), new(1.2f, .9f, 1.2f), Dir(a), "rust", null, true); m.Bar(p - new Vector3(0, 3.4f, 0), p, .25f, .25f, "rust"); }
            // The lift: four rails of light from the floor to the station in the roof.
            m.Mark = new(.8f, .5f, 0, 0); m.Tube(V(Lift, 0), 7.5f, 7, .9f, 16, "concrete", "steel"); for (int i = 0; i < 4; i++) { var o = Lift + P.Ahead.Rotated(i * MathF.PI / 2 + .78f) * 8.2f; m.Mark = new(.8f, .4f, 0, 0); m.Bar(V(o, 0), V(o, Roof(Pot) - 13), .5f, .5f, "steel"); m.Mark = new(1, 0, .4f, 0); for (int k = 1; k < 13; k++) m.Bar(V(o, k * 9), V(o, k * 9 + 1.4f), .62f, .62f, "lampcool"); }
            foreach (var (a, b) in Girders()) { m.Mark = new(.8f, .8f, 0, 0); m.Bar(a, b, .28f, 1.5f, "rust"); foreach (float e in new[] { -.75f, .75f }) m.Bar(a + new Vector3(0, e, 0), b + new Vector3(0, e, 0), 1.2f, .2f, "rust"); }
            // The shaft: rings of yellow lamps, galleries, and the lines of the drillers who hang below them.
            for (int k = 0; k < 4; k++) for (int i = 0; i < 24; i++) { var (a, b) = (Deep + Dir(i * 15) * 39.5f, Deep + Dir(i * 15 + 15) * 39.5f); float y = -14 - k * 23; m.Mark = new(.7f, .7f, 0, 0); m.Bar(V(a, y), V(b, y), 2.6f, .3f, "rust"); m.Bar(V(a, y + 1.1f), V(b, y + 1.1f), .1f, .1f, "rust"); if (i % 2 == 0) { m.Mark = new(1, 0, 1, 0); m.Bar(V(a, y + 2.4f), V(a, y + 3), .5f, .5f, "lamp"); } }
            for (int i = 0; i < 12; i++) { float a = i * 30 + 13; var p = Deep + Dir(a) * 37; m.Mark = new(.6f, .4f, 0, 0); m.Bar(V(p, 1), V(p, -34 - i * 17 % 44), .1f, .1f, "cloth"); m.Mark = new(1, 0, 1, 0); m.Bar(V(p, -33.4f - i * 17 % 44), V(p, -33 - i * 17 % 44), .4f, .4f, "lampcool"); }
            for (int i = 0; i < 36; i++) { var (a, b) = (Deep + Dir(i * 10) * 47.5f, Deep + Dir(i * 10 + 10) * 47.5f); if (i % 9 is 1 or 2) continue; m.Mark = new(.8f, .5f, 0, 0); m.Bar(V(a, 1), V(a, 2.4f), .14f, .14f, "rust"); m.Bar(V(a, 2.4f), V(b, 2.4f), .12f, .12f, "rust"); }
        }
        static readonly (float A, float B, int Row)[] bridges = [(30, 62, 4), (74, 112, 6), (128, 170, 5), (176, 214, 7), (226, 262, 4), (270, 312, 6), (330, 362, 5), (320, 352, 8), (100, 138, 8)];
        Vector3 Hang(float a, float b, int row, float t) { var p = P.Centre + Dir(a) * (Wall(a, row) - Ledge + .5f); var q = P.Centre + Dir(b) * (Wall(b, row) - Ledge + .5f); var c = p.Lerp(q, t); return new(c.X, row * Story - p.DistanceTo(q) * .07f * 4 * t * (1 - t) + .1f, c.Y); }
        void Rope(CityMesh m, float a, float b, int row)
        {
            const int n = 26; for (int i = 0; i < n; i++)
            {
                var p = Hang(a, b, row, i / (float)n); var q = Hang(a, b, row, (i + 1f) / n); var s = (q - p).Cross(Vector3.Up).Normalized() * .8f; m.Mark = new(.8f, .7f, 0, 0); m.Bar(p, p.Lerp(q, .82f), 1.5f, .1f, "rust"); foreach (int e in new[] { -1, 1 }) { m.Bar(p + s * e + new Vector3(0, 1.1f, 0), q + s * e + new Vector3(0, 1.1f, 0), .07f, .07f, "cloth"); if (i % 2 == 0) m.Bar(p + s * e, p + s * e + new Vector3(0, 1.1f, 0), .05f, .05f, "cloth"); }
            }
        }

        // ------------------------------------------------------------ life

        public override void People(CityPeople c, CityLife life)
        {
            var mid = P.At(P.Centre); Vector3[] Ring(Vector3 at, float r, float up = .05f) => [.. Enumerable.Range(0, 64).Select(i => at + new Vector3(MathF.Cos(i * MathF.Tau / 64) * r, up, MathF.Sin(i * MathF.Tau / 64) * r))];
            // The clans dance in rings around the gallows, each against the next, and the others sit and clap.
            foreach (var (r, n) in new[] { (17f, 34), (21f, 42), (25f, 50) }) c.Dance(P.Centre, r, r is 21 ? -1.7f : 1.8f, n, .3f); foreach (float r in new[] { 34f, 47.5f, 56.5f, 70 }) c.Walkway(Ring(mid, r), Zone.Mine, 13, 2.2f, true); c.Gathering(mid, Zone.Mine, 420, 38, 66); c.Gathering(mid, Zone.Low, 200, 68, 92);
            foreach (float m in mouths) c.Walkway([V(m, 150), V(m, 110), V(m, 70), V(m, 34)], Zone.Mine, 16, 3);
            Vector3 V(float deg, float r) => P.At(P.Centre + Dir(deg) * r) + new Vector3(0, .05f, 0);
            for (int row = 1; row < Rows; row++) for (int half = 0; half < 2; half++) { int k = row; if (row == 1 && half == 0) continue; c.Walkway([.. Enumerable.Range(0, 32).Select(i => { float a = half * 180 + 6 + i * 168 / 31f; if (k == 1) a = 252 + i * 48 / 31f; var p = P.Centre + Dir(a) * (Wall(a, k) - 1.5f); return new Vector3(p.X, k * Story + .02f, p.Y); })], Zone.Low, row > 9 ? 3 : 7, .4f); }
            foreach (var (a, b, row) in bridges) c.Walkway([.. Enumerable.Range(0, 24).Select(i => Hang(a, b, row, i / 23f))], Zone.Low, 5, .3f);
            // Guards on the roof of the pot's hatch, at the lift, and on the scaffold.
            c.Posts("Gray", [.. Enumerable.Range(0, 8).Select(i => { var o = P.Ahead.Rotated(i * MathF.Tau / 8) * 10.5f; return (P.At(Lift + o) + new Vector3(0, .05f, 0), Face(o)); }), .. new[] { -6f, 6 }.Select(x => (new Vector3(P.Local(x, 2).X, 4.8f, P.Local(x, 2).Y), Face(-P.Ahead)))]);
            var s = P.At(Silk); foreach (float r in new[] { 19f, 33, 47 }) c.Walkway(Ring(s, r), Zone.Low, 9, 1.5f, true); c.Gathering(s, Zone.Low, 90, 10, 44);
            // None of them crawls right before the eyes of whoever comes in.
            var flat = Silk - CityPlan.Compass(Look.ViewAz + 18) * 45; var door = new Vector3(flat.X, 26, flat.Y); foreach (var (a, b) in Girders().Where(g => Geometry3D.GetClosestPointToSegment(door, g.A, g.B).DistanceTo(door) > 15)) c.Crawl("spiderworm", [a + new Vector3(0, .85f, 0), b + new Vector3(0, .85f, 0)], 27, .22f, 1.25f);
            var d = new Vector3(Deep.X, 0, Deep.Y); c.Walkway(Ring(d, 58), Zone.Mine, 12, 1.4f, true); c.Gathering(d, Zone.Mine, 70, 58, 66); for (int k = 0; k < 4; k++) c.Walkway(Ring(d, 39.3f, -13.8f - k * 23), Zone.Mine, 7, .5f, true);
            Lamps(life); Up(c, life);
        }
        void Lamps(CityLife life)
        {
            var warm = Look.Lamp; var r = new Random(4); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); Vector3 V(Vector2 p, float y) => new(p.X, y, p.Y);
            foreach (var t in P.Things.Where(t => t.Key.StartsWith("cave_home")).SelectMany(t => t.Value)) if (r.NextDouble() < .4) { var (s, c) = MathF.SinCos(t.Yaw); life.Shine(t.At + new Vector3(s * .5f, 3.3f, c * .5f), 1.7f, warm with { A = 0 }); }
            foreach (var t in P.Things.GetValueOrDefault("long_table") ?? []) life.Shine(t.At + new Vector3(0, 1.4f, 0), 1.1f, warm with { A = 0 });
            foreach (float m in mouths) for (int k = 0; k < 5; k++) foreach (int e in new[] { -1, 1 }) { var q = P.Centre + Dir(m) * (Foot(m) + 2 + k * 10) + Side(Dir(m)) * e * 5.4f; life.Shine(V(q, 6.2f), 1.8f, warm with { A = 0 }); }
            for (int i = 0; i < 70; i++) { var p = P.Centre + Dir(R(0, 360)) * (100 * MathF.Sqrt(R(.02f, 1))); life.Shine(V(p, R(Top - 24, Top + 8)), R(1.5f, 2.3f), warm with { A = 0 }); }
            for (int i = 0; i < 26; i++) { float a = R(0, 360); life.Smoke(V(P.Centre + Dir(a) * (Foot(a) - R(3, 40)), R(1, 40)), R(3, 6), R(30, 60), R(22, 34), new(.55f, .42f, .34f, .20f), 7, 0, 1, r); }
            for (int k = 0; k < 4; k++) for (int i = 0; i < 24; i += 2) life.Shine(V(Deep + Dir(i * 15) * 39.2f, -11.3f - k * 23), 2.4f, new(1, .78f, .22f, 0)); for (int i = 0; i < 5; i++) life.Smoke(V(Deep + Dir(i * 72) * 12, -100), 7, 90, 16, new(.7f, .36f, .2f, .22f), 9, 0, 1.2f, r); for (int i = 0; i < 10; i++) life.Smoke(V(Deep + Dir(i * 36) * R(7, 14), -101), 1.6f, 9, 1.3f, new(.5f, .2f, .08f, .8f), 4, 1, .8f, r);
            for (int i = 0; i < 22; i++) life.Shine(V(Silk + Dir(i * 16.4f) * R(12, 50), i % 3 == 0 ? 9.6f : 3.4f), 1.5f, warm with { A = 0 });
        }
        void Up(CityPeople c, CityLife life)
        {
            Vector3 At(float x, float z, float up) { var p = P.Local(x, z); return new(p.X, Above + up, p.Y); }
            c.Posts("Gray", [.. Enumerable.Range(0, 9).Select(i => (At(96 + i % 3 * 7, 8 + i / 3 * 26, Hill(P.Local(96 + i % 3 * 7, 8 + i / 3 * 26)) - Above + .1f), i * .7f))]); c.Walkway([.. new[] { (52f, 8f), (70, 22), (92, 34), (100, 40) }.Select(p => At(p.Item1, p.Item2, Hill(P.Local(p.Item1, p.Item2)) - Above + .1f))], Zone.Barracks, 14, 1);
            c.Lane("shuttle", [.. new[] { (132f, 40f, 9f), (128, 20, 40), (60, -260, 130), (-700, -900, 320), (-1700, 400, 420), (-400, 1500, 400), (900, 900, 320), (420, 240, 130), (150, 60, 40) }.Select(p => At(p.Item1, p.Item2, p.Item3))], 2600, 44);
            foreach (var (x, z) in new[] { (-26f, 30f), (-18, 38) }) { var q = P.Local(x, -z).Rotated(0); life.Smoke(At(x, z, 26), 5, 80, 22, new(.9f, .92f, .95f, .4f), 14, 0, .6f); } foreach (var t in P.Things["lamp"]) life.Shine(t.At + new Vector3(0, 6.5f, 0), 2.6f, Look.Lamp with { A = 0 });
        }

        // ------------------------------------------------------------ the match

        public override bool Work(CityState s, Block b, CityState.Facts f)
        {
            if (b.Zone != Zone.Mine) return false; var y = P.YardOf(b); for (int i = 0; i <= f.Mines; i++) s.Put("helium_tank", y.In(-14 + i * 10, 2), y.Z, .36f, Colors.White); for (int i = 0; i < f.Mines; i++) s.Put("drill_rig", Deep + Dir(60 + i * 100) * 60, -Dir(60 + i * 100), .55f);
            for (int i = 0; i < 12; i++) s.Put("crate", y.In(-16 + i % 6 * 6.5f, -7 + i / 6 * 3), y.X, new Vector3(.8f, .7f, .5f), new Color("8a5a40")); if (f.Mood >= Obedience.Striking || f.Rebels) s.Crowd(y.At(0, .8f), 11, 70, ["Red", "Red", "Red", "Orange"], .6f, Face(P.Ahead)); if (f.Sites.Contains(Works.Mines)) s.Site(y.In(4, 4), y.Z, 11); return true;
        }
        public override void State(CityState s, CityState.Facts f, CityLife life)
        {
            // Forts below the ground are guns at the tunnels, and above it towers around the pit head.
            for (int i = 0; i < f.Forts * 2; i++) { float a = mouths[i]; foreach (int e in new[] { -1, 1 }) s.Put("gun_tower", P.Centre + Dir(a) * (Foot(a) - 6) + Side(Dir(a)) * e * 13, -Dir(a), .4f); }
            for (int i = 0; i < f.Forts * 5; i++) { var p = P.Centre + Dir(i * 24 + 100) * 150; s.Put(i % 3 == 0 ? "gun_tower" : "fort_tower", p, Dir(i * 24 + 100), Vector3.One, new Color("8a8680"), Hill(p) - .5f); }
        }

        // ------------------------------------------------------------ light and views

        Node3D? lift;
        public override IEnumerable<string> Raise(CityScene scene)
        {
            void Omni(Vector2 at, float y, float range, float power, string tone, int room, float fade = 1.2f) => scene.Keep(new OmniLight3D { Position = new(at.X, y, at.Y), OmniRange = range, LightEnergy = power, LightColor = new(tone), OmniAttenuation = fade, ShadowEnabled = false, LightSpecular = .3f }, room);
            // The pale light of the screen lies on everything, and warm lamps burn below it.
            Omni(P.Centre, Screen - 14, 210, 10, "b9cce2", 0, .7f); Omni(P.Centre, Top + 8, 170, 5, "c79a78", 0, .7f); for (int i = 0; i < 5; i++) Omni(P.Centre + Dir(i * 72 + 20) * 76, 13, 74, 5, "ff9a45", 0); foreach (float m in mouths) Omni(P.Centre + Dir(m) * (Foot(m) + 12), 7, 30, 4, "ffb060", 0);
            Omni(Silk, 30, 100, 34, "e4eaf2", 1); Omni(Silk, 56, 60, 14, "c9d6ea", 1); foreach (int e in new[] { -1, 1 }) { Omni(Silk + P.Right * 26 * e, 7, 60, 26, "ffc27a", 1); Omni(Silk + P.Ahead * 34 * e, 16, 60, 22, "f2e6d6", 1); }
            Omni(Deep, -90, 96, 22, "ff6a20", 2, .9f); Omni(Deep + P.Right * 16, -26, 70, 26, "ffd890", 2); Omni(Deep, 44, 110, 40, "e8d8c4", 2); foreach (int e in new[] { -1, 1 }) Omni(Deep + P.Ahead * 54 * e, 14, 90, 30, "ffb870", 2); yield return "lamps";
            var spot = new SpotLight3D { Position = new(Pot.X, Roof(Pot) - 19, Pot.Y), SpotRange = 170, SpotAngle = 17, LightEnergy = scene.Low ? 6 : 12, LightColor = new("d4e6ff"), ShadowEnabled = !scene.Low, SpotAttenuation = .5f }; scene.Keep(spot, 0); spot.LookAt(new(P.Centre.X, 4, P.Centre.Y), P.Ahead3); lift = new MeshInstance3D { Mesh = CityParts.Get("grav_lift").Near }; scene.Keep(lift, 0);
            var cube = CityScreens.Cube(Side0, High); scene.Screens.Four = true; cube.Position = new(P.Centre.X, Screen + High / 2, P.Centre.Y); cube.Rotation = new(0, Face(P.Ahead.Rotated(Turn)), 0); scene.Keep(cube, 0); yield return "screen";
            // Copies get their paint from the crowd they belong to. A single model has to say that it is alone.
            var alone = (ShaderMaterial)CityParts.Look("wall").Duplicate(); alone.SetShaderParameter("single", 1f); ((MeshInstance3D)lift).MaterialOverride = alone; yield return "lift";
        }
        public override void Show(CityScene scene, Camera3D cam, float dt, float clock) { if (lift == null) return; float t = clock / 46 % 1, up = Smooth(.06f, .44f, t) * Smooth(.94f, .56f, t); lift.Position = new(Lift.X, 2 + up * (Roof(Pot) - 24), Lift.Y); }

        public override IReadOnlyList<Stop> Stops()
        {
            bool Rocky(Vector3 q) { var d = new Vector2(q.X, q.Z) - P.Centre; float a = Angle(d); int row = Math.Clamp((int)(q.Y / Story), 0, Rows - 1); return d.Length() > Wall(a, row) - 3.5f || q.Y > Roof(P.Centre + d) - 5 || new Vector2(d.X, d.Y).Length() < 23 && Math.Abs(q.Y - Screen) < 12; }
            bool Hall(Vector3 q, Vector2 mid, float wide, float high) { float y = Math.Max(0, q.Y) / high; return y > .93f || new Vector2(q.X, q.Z).DistanceTo(mid) > wide * MathF.Pow(1 - y * y, .31f) * .84f; }
            var cold = CityLook.Of(3) with { Site = Site.Plain, Under = false, Light = .85f, Lamp = new("ffc27a"), Soil = new("a9adb0"), Zenith = new("5d7f9f"), Horizon = new("c9ccd0"), Sun = new("ffe9cf"), Dusk = new("ff9a5c"), NightSky = new("070c18"), NightGlow = new("1c2230"), Clouds = .8f, Sight = 3600, Drift = Drift.Snow, SunAz = 230, SunHigh = 24, Hour = 15.2f, Bodies = [new("phobos", 2, 30, 16, .4f)] };
            return
            [
                new("The common", P.Local(0, 4), Look.ViewAz, 3, 104) { Text = "The one open place of the mine, with the gallows in its middle.", Reach = 92, Widest = 124, Nearest = 5, Fov = 64, Lift = 46, Solid = Rocky },
                new("Webbery", Silk, Look.ViewAz + 18, 14, 46) { Text = "Where spiderworms make silk for people on the surface.", Room = 1, Reach = 44, Widest = 56, Nearest = 4, Fov = 62, Lift = 15, Floor = _ => 0, Solid = q => Hall(q, Silk, SilkWide, SilkHigh) },
                new("The deep shaft", Deep, Look.ViewAz - 15, 74, 118) { Text = "The clawDrill at work, ninety meters under the seat of its Helldiver.", Room = 2, Reach = 60, Widest = 122, Nearest = 6, Fov = 60, Floor = p => p.DistanceTo(Deep) < 41 ? -62 : 0, Solid = q => q.Y > 0 && Hall(q, Deep, DeepWide, DeepHigh) || q.Y <= 2 && new Vector2(q.X, q.Z).DistanceTo(Deep) > 37 },
                new("The surface", P.Local(20, 10), Look.ViewAz - 35, 13, 310) { Text = "Cold forest, a thousand meters above the last lamp of the mine.", Room = 3, Reach = 700, Widest = 1100, Shade = 1800, Look = cold, Floor = Hill },
            ];
        }
        public override (string, string)? Tell(string model) => model switch
        {
            "cave_home_a" or "cave_home_b" or "cave_home_c" => ("Miners' homes", "Cut into the walls of an old mine by the people who sleep in them, three families to a door, with a rope for a stair."),
            "gallows" => ("The gallows", "It stands in the middle of the Common, and nobody has ever moved it. The dancing goes around it."), "tavern" => ("Tavern", "The doors stay open. Zithers, drums, swill from a still, and somebody who once saw a pitviper as long as a cart."),
            "tunnel_arch" => ("Tunnel to a township", "Two dozen townships lie around the common, each a hive of one clan, half a mile of tunnel away."), "rope_ladder" => ("Rope ladder", "Children go up and down it faster than anybody walks."), "long_table" => ("Tables", "On the night of the Laurel they are full. The rest of the year there is room."),
            "claw_drill" => ("ClawDrill", "Ten fingers that melt rock. The Helldiver in the seat moves them with his own."), "silk_pole" => ("Silver poles", "The silk is wound around them, washed, and sent up."), "pine" => ("Taiga", "Trees older than the oldest miner. None of them has ever seen one."),
            "pit_head" or "deck_black" => ("The pit head", "A dull blister of metal in the woods. From the air one could take it for a water works."), "pot" => ("The Pot", "The Grays of the garrison live behind these windows in the roof, and look down."), _ => null,
        };
        public override bool Mute(string model) => model is "crate" || base.Mute(model);
    }
    Vector3 Ahead3 => new(Ahead.X, 0, Ahead.Y);
}
