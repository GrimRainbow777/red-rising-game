using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The hangar of the flagship before an Iron Rain. First the volunteers in their ranks, who answer the call with one stamp of the foot, and then the Whites, who bless the leader of the Rain:
/// a laurel for the brow, iron that is wet with red war paint across the palm, and the red hand on the own cheek. Children hold the three golden standards.
/// </summary>
public sealed class Rite(int region, string house, string leader, Paint paint, Color tint, Color charge, Texture2D mark) : Tableau(region)
{
    const float Kneel = 5.0f, Cut = 9.0f, Mark = 11.1f, Top = 1.2f, Stand = -43; Actor chief = null!, white = null!; MeshInstance3D laurel = null!; Node3D knife = null!; OrbitView space = null!; readonly List<Actor> children = [];
    public override IReadOnlyList<Cue> Cues => FilmSound.Rite(); public override string Mood => "rite";
    public override float Length => 13.6f; public override (Paint?, Paint?) Sides => (paint, null); protected override CityLook Look => Hall("2c333f"); protected override IEnumerable<string> Pictures => OrbitView.Pictures(Region);
    public override (string, string) Words(float t) => t < Kneel ? ("The volunteers", "Second-born, duelists and hunters of glory. They stamp one foot, and the hull rings.") : ("The blessing", t < Cut ? $"A White lays the laurel on the brow of {leader}." : t < Mark ? "The iron is wet with red war paint. It draws one line across the open palm." : $"The red hand marks the face, and nobody in House {house} looks away.");

    protected override void Build()
    {
        P.Livery(tint, charge, mark); space = P.Space(Region); var m = new CityMesh(); const float w = 27, back = 46, mouth = -64, high = 30; m.Mark = new(1, .35f, 0, 0);
        // The floor with its lines of light, the walls between their ribs, and the roof.
        m.Quad(V(w, 0, back), V(-w, 0, back), V(-w, 0, mouth), V(w, 0, mouth), "steel"); m.Quad(V(-w, high, back), V(w, high, back), V(w, high, mouth), V(-w, high, mouth), "armor"); foreach (int e in new[] { -1, 1 }) { m.Wall(new(e * w, e > 0 ? mouth : back), new(e * w, e > 0 ? back : mouth), 0, high, "armor"); m.Mark = new(1, 0, .9f, 0); m.Quad(V(e * 25 + .15f, .02f, back), V(e * 25 - .15f, .02f, back), V(e * 25 - .15f, .02f, mouth), V(e * 25 + .15f, .02f, mouth), "lampcool"); m.Mark = new(1, .35f, 0, 0); } m.Wall(new(w, back), new(-w, back), 0, high, "armor");
        for (float z = mouth; z <= back; z += 11) { foreach (int e in new[] { -1, 1 }) { m.Bar(V(e * (w - .5f), 0, z), V(e * (w - .5f), high - 6, z), 1.6f, 1.4f, "steel"); m.Bar(V(e * (w - .5f), high - 6, z), V(e * (w - 9), high - .6f, z), 1.5f, 1.4f, "steel"); m.Mark = new(1, 0, 1, 0); m.Bar(V(e * (w - 1.5f), 3, z), V(e * (w - 1.5f), 11, z), .18f, .18f, z < -20 ? "lampcool" : "lamp"); m.Mark = new(1, .35f, 0, 0); } m.Bar(V(-w + 9, high - .7f, z), V(w - 9, high - .7f, z), 1.5f, 1.4f, "steel"); }
        // The tubes: two rows of round doors along both walls, with a causeway before the upper one.
        foreach (int e in new[] { -1, 1 }) { m.Bar(V(e * (w - 2.6f), 6.4f, mouth), V(e * (w - 2.6f), 6.4f, back), 4, .3f, "vent"); m.Bar(V(e * (w - 4.5f), 7.5f, mouth), V(e * (w - 4.5f), 7.5f, back), .07f, .07f, "steel"); for (int row = 0; row < 2; row++) for (float z = mouth + 4; z < back - 2; z += 3.6f) if ((z - mouth) % 11 is > 1.6f and < 9.6f) Tube(m, e, .2f + row * 6.6f, z); }
        // The dais with its steps, and the frame of the open side.
        for (int i = 0; i < 4; i++) m.Box(V(0, .15f + .3f * i, Stand - i * .1f), new(15 - 1.6f * i, .3f, 11 - 1.6f * i), Vector2.Down, "ashlar", "marble"); foreach (int e in new[] { -1, 1 }) m.Bar(V(e * (w - 1), 0, mouth), V(e * (w - 1), high, mouth), 3, 3, "armor"); m.Bar(V(-w, high - 1.2f, mouth), V(w, high - 1.2f, mouth), 3, 3, "armor"); m.Bar(V(-w, .1f, mouth), V(w, .1f, mouth), 2, .7f, "armor"); P.Build(m);
        foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { P.Put("banner_long", V(e * 15, high - 1.5f, -46 + i * 23), 0, .78f); P.Put("standard", V(e * 3.6f, 0, Stand + 12.0f + i * 9.6f), 0, .8f); }
        // Two hundred Golds, each for ten legions, and behind them those who go with them.
        var stand = new List<(string, Vector3, float, Color, Stance)>(); var kneel = new List<(string, Vector3, float, Color, Stance)>(); int n = 0; for (int row = 0; row < 17; row++) for (int k = 0; k < 12; k++, n++)
        {
            float x = (k < 6 ? k - 7.9f : k - 3.1f) * 1.52f, z = Stand + 8.6f + row * 1.9f; var at = V(x + .10f * (War.Roll(n, 3) - .5f), 0, z + .12f * (War.Roll(n, 4) - .5f)); string who = n % 9 == 4 ? "gold_knight_helm" : War.Roll(n, 5) < .42f ? "gold_knight_f" : "gold_knight"; var metal = War.Roll(n, 6) < .45f ? Props.Plate(paint) : Wardrobe.Plate((int)(War.Roll(n, 7) * 90)); stand.Add((who, at, MathF.PI, metal, Stance.Salutes)); kneel.Add((who, at, MathF.PI + .1f * (War.Roll(n, 8) - .5f), metal, Stance.Kneels));
        }
        var others = new List<(string, Vector3, float, Color, Stance)>(); for (int i = 0; i < (P.Low ? 90 : 210); i++) { int side = i % 2 * 2 - 1, file = i / 2 % 5; float z = Stand + 9 + i / 10 * 1.9f; bool giant = i / 10 % 4 == 3; others.Add((giant ? "giant_black" : i % 7 == 0 ? "trooper_f" : "trooper", V(side * (14.2f + file * (giant ? 1.9f : 1.45f)), 0, z), MathF.PI, new("3a3c42"), giant ? Stance.Bears : Stance.Guards)); }
        P.Stand(others); foreach (var (all, part) in new[] { (stand, CityLife.Part.People), (kneel, CityLife.Part.Traffic) }) foreach (var g in all.GroupBy(w => w.Item1)) P.Life.Stand(g.Key, [.. g.Select(w => (w.Item2, w.Item3, w.Item4, w.Item5))], part);
        // Those who are seen from close by.
        bool woman = Props.Woman(leader); chief = P.Play(woman ? "gold_knight_f" : "gold_knight", Props.Plate(paint), .37f); chief.Position = V(0, Top, Stand + .55f); chief.Rotation = new(0, MathF.PI, 0); white = P.Play("white_f", new("c9c5ba"), .22f); white.Position = V(0, Top, Stand - .62f);
        for (int i = 0; i < 3; i++) { var c = P.Play(i == 1 ? "white_m" : "white_f", new("c4bfb2"), .2f + .3f * i); c.Scale = Vector3.One * .72f; c.Position = V((i - 1) * 1.75f, Top, Stand - 2.2f + Math.Abs(i - 1) * .35f); c.Take(Posture.Stands with { ArmR = new(.73f, -.35f, 1.17f, .23f), ArmL = new(.81f, -.34f, .16f, 0) }); children.Add(c); var s = P.Add(Props.Standard(i)); s.Position = c.Position + V(0, .02f, .34f); }
        P.Stand([("white_f", V(-2.9f, Top, Stand - 1.0f), .9f, new("c9c5ba"), Stance.Reads), ("white_f", V(3.0f, Top, Stand - 1.1f), -.9f, new("c9c5ba"), Stance.Reads), ("white_m", V(-3.7f, Top, Stand - 2.2f), .5f, new("bdb7a8"), Stance.Waits), ("white_f", V(3.8f, Top, Stand - 2.3f), -.5f, new("c9c5ba"), Stance.Waits)]);
        P.Add(laurel = Props.Laurel()); P.Add(knife = new Node3D());
        // A plain knife: its grip begins at the origin, the point is at .30, and one side of the blade is red.
        void Part(Mesh mesh, Material skin, float x, float y) => knife.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = skin, Position = V(x, y, 0) }); var iron = Props.Metal("c4cbd6", .25f); var gold = Props.Metal("c8963a", .35f); var red = Props.Plain("7c0a08", .3f, 0, .04f);
        Part(new BoxMesh { Size = new(.030f, .17f, .005f) }, iron, 0, .145f); Part(new PrismMesh { Size = new(.030f, .07f, .005f) }, iron, 0, .265f); Part(new BoxMesh { Size = new(.012f, .16f, .0065f) }, red, .0095f, .150f); Part(new PrismMesh { Size = new(.024f, .055f, .0065f) }, red, .002f, .257f); Part(new BoxMesh { Size = new(.075f, .014f, .016f) }, gold, 0, .055f); Part(new CylinderMesh { TopRadius = .011f, BottomRadius = .013f, Height = .11f }, gold, 0, -.005f); Part(new SphereMesh { Radius = .017f, Height = .034f }, gold, 0, -.066f);
        float k0 = Pageant.Simple ? .34f : 1; P.Beam(V(-9, 13, mouth - 6), V(0, 0, Stand + 14), new("a9c8ff"), 9 * k0, 90, 40); P.Beam(V(6, 9, Stand - 4), V(0, 1.4f, Stand + .5f), new("ffd9a8"), 5.5f * k0, 24, 24); P.Lamp(V(-3.2f, 3.6f, Stand + 2.6f), new("ffc48a"), 1.5f * k0, 9); P.Lamp(V(3.4f, 2.4f, Stand - 2.4f), new("9fc0ff"), 1.3f * k0, 8);
    }
    static void Tube(CityMesh m, int e, float y, float z)
    {
        const float x = 26.55f, r = 1.35f; const int n = 12; for (int i = 0; i < n; i++) { float a = i * MathF.Tau / n, b = (i + 1) * MathF.Tau / n; Vector3 On(float g, float q, float deep) => V(e * (x + deep), y + 1.6f + MathF.Cos(g) * q, z + MathF.Sin(g) * q); m.Mark = new(1, .2f, 0, 0); m.Bar(On(a, r, -.10f), On(b, r, -.10f), .24f, .24f, "steel"); m.Mark = new(.12f, .4f, 0, 0); if (e > 0) m.Quad(On(a, 0, .1f), On(a, r, .1f), On(b, r, .1f), On(b, 0, .1f), "vent"); else m.Quad(On(b, 0, .1f), On(b, r, .1f), On(a, r, .1f), On(a, 0, .1f), "vent"); }
        m.Mark = new(1, 0, 1, 0); m.Bar(V(e * (x - .15f), y + 3.25f, z - .45f), V(e * (x - .15f), y + 3.25f, z + .45f), .12f, .10f, "lampred"); m.Mark = new(1, .35f, 0, 0);
    }

    protected override void Play(float t)
    {
        bool up = t < Kneel; (P.Life.Crowds, P.Life.Traffic) = up ? (1, 0) : (0, 1); chief.Visible = white.Visible = laurel.Visible = true;
        // Down the lane between the standards, along the first rank, and then to the dais. There the camera always sees the face of the one who is blessed.
        if (t < 2.5f) { float u = War.Ride(t / 2.6f); P.Film(War.Bow(V(3.4f, 8.8f, 10), V(1.6f, 5.8f, -2), V(-.6f, 3.9f, -14), u), War.Bow(V(-.6f, 2, -36), V(-.2f, 2, -43), V(0, 2.2f, -48), u), 50, 0, Stamp(t)); P.Focus(0, 0); }
        else if (up) { float u = War.Ride((t - 2.5f) / 2.6f, .1f); P.Film(V(-8.2f, 1.72f, Stand + 5.5f).Lerp(V(-3.0f, 1.62f, Stand + 5.3f), u), V(-10.8f, 1.45f, Stand + 13).Lerp(V(-7.0f, 1.5f, Stand + 13), u), 38, 0, Stamp(t)); P.Focus(0, 9); }
        else if (t < Cut) { float u = War.Ride((t - Kneel) / (Cut - Kneel)); P.Film(War.Bow(V(1.74f, Top + 1.00f, Stand - 1.30f), V(1.62f, Top + .94f, Stand - 1.16f), V(1.30f, Top + 1.06f, Stand - 1.02f), u), V(-.10f, Top + 1.33f, Stand + .22f).Lerp(V(.02f, Top + 1.22f, Stand + .42f), u), 40); P.Focus(0, 5); }
        else if (t < Mark) { float u = War.Ride((t - Cut) / (Mark - Cut)); P.Film(V(-1.52f, Top + 1.50f, Stand - .52f).Lerp(V(-1.40f, Top + 1.42f, Stand - .49f), u), V(-.02f, Top + 1.09f, Stand + .22f).Lerp(V(-.04f, Top + 1.10f, Stand + .22f), u), 40); P.Focus(0, 3.4f); }
        else { float u = War.Ride((t - Mark) / (Length - Mark)); P.Film(V(.12f, Top + 1.20f, Stand - 1.06f).Lerp(V(-.02f, Top + 1.21f, Stand - .82f), u), V(-.10f, Top + 1.235f, Stand + .46f), 33); P.Focus(0, 3); }
        // The leader kneels all the time and bows for the laurel. The White lifts it above the head and lays it down from there, so that nothing comes before the face, and then takes the hand.
        float bows = Ease(t, Kneel + .5f, Kneel + 1.5f) * Ease(t, Kneel + 3.6f, Kneel + 2.6f), lifts = Ease(t, Kneel + .5f, Kneel + 1.5f), lays = Ease(t, Kneel + 1.6f, Kneel + 2.3f), leave = Ease(t, Kneel + 2.5f, Kneel + 3.4f), offer = Ease(t, Cut - .5f, Cut + .4f), cut = Ease(t, Cut + .45f, Cut + 1.35f), face = Ease(t, Mark, Mark + .55f), open = Ease(t, Mark + .95f, Mark + 1.55f);
        var bow = Posture.Kneels.To(Posture.Offers, offer).To(Posture.Marks, face).To(Posture.Shows, open); bool gone = t >= Mark; white.Position = V(gone ? -1.5f : 0, Top, Stand - (gone ? 1.12f : t < Cut ? .45f : .84f)); chief.Take(up ? Posture.Kneels : bow with { Spine = bow.Spine + new Vector4(.13f, 0, 0, .17f) * bows }); chief.Smear(cut + Ease(t, Mark + .1f, Mark + .5f), t > Mark + .5f ? 1 : 0);
        var brow = chief.Brow; laurel.Transform = new Transform3D(new Basis(Vector3.Up, MathF.PI), white.Position + V(0, 1.14f, .38f)).InterpolateWith(new(brow.Basis, brow.Origin + V(0, .27f, -.12f)), lifts).InterpolateWith(brow, lays); var held = laurel.Position;
        white.Take(white.Reach(Posture.Stands with { Spine = new(.04f + .14f * lifts, 0, 0, .20f + .12f * lifts) }, held + V(.11f, 0, -.08f), held + V(-.11f, 0, -.08f)).To(Posture.Stands with { ArmL = new(.35f, .1f, 1.2f, .5f), ArmR = new(.35f, .1f, 1.2f, .5f) }, leave).To(Posture.Cuts, offer * (1 - face)));
        // The knife lies in the hand of the White, and its red point goes across the palm of the other.
        knife.Visible = t > Cut - .3f && !gone; if (knife.Visible) { var tip = chief.Left + V(Mathf.Lerp(.05f, -.045f, cut), .020f, -.022f); var way = (tip - white.Right).Normalized(); var flat = way.Cross(Vector3.Up).Normalized(); knife.Transform = new(new Basis(flat, way, flat.Cross(way)), tip - way * .30f); }
        space.Stand(new Vector3(0, .855f, .785f), V(.55f, .62f, .25f).Normalized(), .5f); P.Shine(V(0, .4f, -1), new(.8f, .9f, 1), new Color(.1f, .1f, .12f)); P.Glow(Fleet.Glow.Beam, V(-26, .6f, -63), V(26, .6f, -63), .5f, new Color(.25f, .5f, 1, 0) * .5f);
    }
    /// <summary>The moment when four hundred boots come down together, see the pose in town_figure.gdshader.</summary>
    static float Stamp(float t) { float g = t * .45f % 1; return g is > .27f and < .5f ? 1.1f * MathF.Exp(-(g - .27f) * 26) : 0; }
    public override Color Veil => Colors.Black.Alpha(Math.Max(Ease(P.T, .5f, 0), Ease(P.T, Kneel - .25f, Kneel - .02f) * Ease(P.T, Kneel + .4f, Kneel + .02f)));
}
