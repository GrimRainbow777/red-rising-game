using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The hangar of the flagship before an Iron Rain. First the volunteers in their ranks, who answer the call with one stamp of the foot, and then the Whites, who bless the leader of the Rain:
/// a laurel for the brow, a cut in the palm, and the hand on the own face. Children hold the three golden standards.
/// </summary>
public sealed class Rite(int region, string house, string leader, Paint paint, Color tint, Color charge, Texture2D mark) : Tableau(region)
{
    const float Kneel = 5.0f, Cut = 9.0f, Mark = 11.3f, Top = 1.2f, Stand = -43; Actor chief = null!, white = null!; MeshInstance3D laurel = null!; OrbitView space = null!; readonly List<Actor> children = []; Vector3 brow;
    public override float Length => 13.6f; protected override CityLook Look => Hall("2c333f"); protected override IEnumerable<string> Pictures => OrbitView.Pictures(Region);
    public override (string, string) Words(float t) => t < Kneel ? ("The volunteers", "Second-born, duelists and hunters of glory. They stamp one foot, and the hull rings.") : ("The blessing", t < Cut ? $"A White lays the laurel on the brow of {leader}." : t < Mark ? "Iron opens the palm. Let fear leave with the blood." : $"The bloody hand on the face, and nobody in House {house} looks away.");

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
        foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { P.Put("banner_long", V(e * 15, high - 1.5f, -46 + i * 23), 0, .78f); P.Put("standard", V(e * 6.2f, 0, Stand + 7.4f + i * 9.6f), 0, .8f); }
        // Two hundred Golds, each for ten legions, and behind them those who go with them.
        var stand = new List<(string, Vector3, float, Color, Stance)>(); var kneel = new List<(string, Vector3, float, Color, Stance)>(); int n = 0; for (int row = 0; row < 17; row++) for (int k = 0; k < 12; k++, n++)
        {
            float x = (k < 6 ? k - 7.9f : k - 3.1f) * 1.52f, z = Stand + 8.6f + row * 1.9f; var at = V(x + .10f * (War.Roll(n, 3) - .5f), 0, z + .12f * (War.Roll(n, 4) - .5f)); string who = n % 9 == 4 ? "gold_knight_helm" : War.Roll(n, 5) < .42f ? "gold_knight_f" : "gold_knight"; var metal = War.Roll(n, 6) < .45f ? Props.Plate(paint) : Wardrobe.Plate((int)(War.Roll(n, 7) * 90)); stand.Add((who, at, MathF.PI, metal, Stance.Salutes)); kneel.Add((who, at, MathF.PI + .1f * (War.Roll(n, 8) - .5f), metal, Stance.Kneels));
        }
        var others = new List<(string, Vector3, float, Color, Stance)>(); for (int i = 0; i < (P.Low ? 90 : 210); i++) { int side = i % 2 * 2 - 1, file = i / 2 % 5; float z = Stand + 9 + i / 10 * 1.9f; bool giant = i / 10 % 4 == 3; others.Add((giant ? "giant_black" : i % 7 == 0 ? "trooper_f" : "trooper", V(side * (14.2f + file * (giant ? 1.9f : 1.45f)), 0, z), MathF.PI, new("3a3c42"), giant ? Stance.Bears : Stance.Guards)); }
        P.Stand(others); foreach (var (all, part) in new[] { (stand, CityLife.Part.People), (kneel, CityLife.Part.Traffic) }) foreach (var g in all.GroupBy(w => w.Item1)) P.Life.Stand(g.Key, [.. g.Select(w => (w.Item2, w.Item3, w.Item4, w.Item5))], part);
        // Those who are seen from close by.
        bool woman = Props.Woman(leader); chief = P.Play(woman ? "gold_knight_f" : "gold_knight", Props.Plate(paint), .37f); chief.Position = V(0, Top, Stand + .55f); chief.Rotation = new(0, MathF.PI, 0); white = P.Play("white_f", new("c9c5ba"), .22f); white.Position = V(0, Top, Stand - .62f);
        for (int i = 0; i < 3; i++) { var c = P.Play(i == 1 ? "white_m" : "white_f", new("c4bfb2"), .2f + .3f * i); c.Scale = Vector3.One * .72f; c.Position = V((i - 1) * 1.75f, Top, Stand - 2.2f + Math.Abs(i - 1) * .35f); c.Take(Posture.Stands with { ArmR = new(.95f, .02f, .75f, .25f), ArmL = new(.95f, .02f, .60f, .25f) }); children.Add(c); var s = P.Add(Props.Standard(i)); s.Position = c.Position + V(0, .02f, .34f); }
        P.Stand([("white_f", V(-2.9f, Top, Stand - 1.0f), .9f, new("c9c5ba"), Stance.Reads), ("white_f", V(3.0f, Top, Stand - 1.1f), -.9f, new("c9c5ba"), Stance.Reads), ("white_m", V(-3.7f, Top, Stand - 2.2f), .5f, new("bdb7a8"), Stance.Waits), ("white_f", V(3.8f, Top, Stand - 2.3f), -.5f, new("c9c5ba"), Stance.Waits)]);
        P.Add(laurel = Props.Laurel());
        float k0 = Pageant.Simple ? .5f : 1; P.Beam(V(-9, 13, mouth - 6), V(0, 0, Stand + 14), new("a9c8ff"), 9 * k0, 90, 40); P.Beam(V(6, 9, Stand - 4), V(0, 1.4f, Stand + .5f), new("ffd9a8"), 5.5f * k0, 24, 24); P.Lamp(V(-3.2f, 3.6f, Stand + 2.6f), new("ffc48a"), 1.5f * k0, 9); P.Lamp(V(3.4f, 2.4f, Stand - 2.4f), new("9fc0ff"), 1.3f * k0, 8);
    }
    static void Tube(CityMesh m, int e, float y, float z)
    {
        const float x = 26.55f, r = 1.35f; const int n = 12; for (int i = 0; i < n; i++) { float a = i * MathF.Tau / n, b = (i + 1) * MathF.Tau / n; Vector3 On(float g, float q, float deep) => V(e * (x + deep), y + 1.6f + MathF.Cos(g) * q, z + MathF.Sin(g) * q); m.Mark = new(1, .2f, 0, 0); m.Bar(On(a, r, -.10f), On(b, r, -.10f), .24f, .24f, "steel"); m.Mark = new(.12f, .4f, 0, 0); if (e > 0) m.Quad(On(a, 0, .1f), On(a, r, .1f), On(b, r, .1f), On(b, 0, .1f), "vent"); else m.Quad(On(b, 0, .1f), On(b, r, .1f), On(a, r, .1f), On(a, 0, .1f), "vent"); }
        m.Mark = new(1, 0, 1, 0); m.Bar(V(e * (x - .15f), y + 3.25f, z - .45f), V(e * (x - .15f), y + 3.25f, z + .45f), .12f, .10f, "lampred"); m.Mark = new(1, .35f, 0, 0);
    }

    protected override void Play(float t)
    {
        bool up = t < Kneel; (P.Life.Crowds, P.Life.Traffic) = up ? (1, 0) : (0, 1); chief.Visible = white.Visible = laurel.Visible = true;
        if (t < 2.5f) { float u = War.Ride(t / 2.6f); P.Film(War.Bow(V(9, 7.6f, 8), V(6, 5.6f, -2), V(3.2f, 4.0f, -12), u), War.Bow(V(-1, 2, -36), V(-1, 2, -43), V(-1, 2.2f, -48), u), 50, 0, Stamp(t)); P.Focus(0, 0); }
        else if (up) { float u = War.Ride((t - 2.5f) / 2.6f, .1f); P.Film(V(-7.6f, 1.72f, Stand + 5.9f).Lerp(V(-2.2f, 1.62f, Stand + 5.7f), u), V(-10.5f, 1.45f, Stand + 13).Lerp(V(-6.6f, 1.5f, Stand + 13), u), 38, 0, Stamp(t)); P.Focus(0, 9); }
        else if (t < Cut) { float u = War.Ride((t - Kneel) / (Cut - Kneel)); P.Film(War.Bow(V(2.5f, Top + 1.62f, Stand + 2.5f), V(2.2f, Top + 1.5f, Stand + 1.9f), V(1.75f, Top + 1.38f, Stand + 1.45f), u), V(.02f, Top + 1.22f, Stand - .1f).Lerp(V(0, Top + 1.16f, Stand + .1f), u), 36); P.Focus(0, 5); }
        else if (t < Mark) { float u = War.Ride((t - Cut) / (Mark - Cut)); P.Film(V(-1.35f, Top + 1.42f, Stand - .85f).Lerp(V(-1.1f, Top + 1.30f, Stand - .75f), u), V(.10f, Top + 1.02f, Stand + .25f), 32); P.Focus(0, 3.4f); }
        else { float u = War.Ride((t - Mark) / (Length - Mark)); P.Film(V(-.62f, Top + 1.16f, Stand - 1.45f).Lerp(V(-.42f, Top + 1.22f, Stand - 1.15f), u), V(0, Top + 1.17f, Stand + .5f), 30); P.Focus(0, 3); }
        // The leader kneels all the time; the White lays the laurel down, then takes the hand.
        float crown = Ease(t, Kneel + .5f, Kneel + 2.2f), leave = Ease(t, Kneel + 2.5f, Kneel + 3.4f), offer = Ease(t, Cut - .5f, Cut + .4f), cut = Ease(t, Cut + .3f, Cut + .9f) * Ease(t, Cut + 2.1f, Cut + 1.7f), face = Ease(t, Mark - .2f, Mark + 1.1f);
        var bow = Posture.Kneels.To(Posture.Offers, offer).To(Posture.Marks, face); white.Position = V(-1.5f * Ease(t, Mark - .3f, Mark + .1f), Top, Stand - .62f - .5f * Ease(t, Mark - .3f, Mark + .1f)); chief.Take(up ? Posture.Kneels : bow); white.Take(Posture.Bears.To(Posture.Crowns, crown).To(Posture.Stands with { ArmL = new(.35f, .1f, 1.2f, .5f), ArmR = new(.35f, .1f, 1.2f, .5f) }, leave).To(Posture.Cuts, offer * (1 - face)));
        brow = chief.Head + V(0, .148f, 0) + chief.Transform.Basis.Z * -.055f; var held = (white.Left + white.Right) / 2 + V(0, .03f, 0); float on = Ease(t, Kneel + 1.9f, Kneel + 2.5f); laurel.Transform = new(new Basis(Vector3.Up, MathF.PI) * new Basis(Vector3.Right, -.16f * on), held.Lerp(brow, on));
        if (cut > 0) { var palm = chief.Left; P.Glow(Fleet.Glow.Beam, palm + V(.05f, .035f, -.02f), palm + V(-.05f, .035f, .02f), .006f, new Color(1, .06f, .04f, 0) * 1.4f * cut); P.Spot(palm + V(0, .04f, 0), .10f, new Color(1, .8f, .6f, 0) * (.5f * cut)); }
        space.Stand(new Vector3(0, .855f, .785f), V(.55f, .62f, .25f).Normalized(), .5f); P.Shine(V(0, .4f, -1), new(.8f, .9f, 1), new Color(.1f, .1f, .12f)); P.Glow(Fleet.Glow.Beam, V(-26, .6f, -63), V(26, .6f, -63), .5f, new Color(.25f, .5f, 1, 0) * .5f);
    }
    /// <summary>The moment when four hundred boots come down together, see the pose in town_figure.gdshader.</summary>
    static float Stamp(float t) { float g = t * .45f % 1; return g is > .27f and < .5f ? 1.1f * MathF.Exp(-(g - .27f) * 26) : 0; }
    public override Color Veil => Colors.Black.Alpha(Math.Max(Ease(P.T, .5f, 0), Ease(P.T, Kneel - .25f, Kneel - .02f) * Ease(P.T, Kneel + .4f, Kneel + .02f)));
}
