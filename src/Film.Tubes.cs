using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The tubes of the flagship. A row of soldiers in starShells stands in open tubes, red light runs along them, and door after door falls shut. Then the last one falls shut before the eyes of the player,
/// the rings of the shaft wake up below, the far end opens on the world, and the magnets throw.
/// </summary>
public sealed class Tubes(int region, Color tint, Color plate, Color charge, Texture2D mark) : Tableau(region)
{
    const float Shaft = 2.5f, Open = 3.35f, Throw = 4.15f, Far = 300, Deep = 17, Step = 2.1f, Gap = 2.7f; const int Row = 11; readonly List<(MeshInstance3D Door, float At)> doors = []; readonly MeshInstance3D[] iris = new MeshInstance3D[2]; readonly OmniLight3D[] lamps = new OmniLight3D[3]; OrbitView space = null!;
    public override IReadOnlyList<Cue> Cues => FilmSound.Tubes(); public override string Mood => "rite";
    public override float Length => 4.9f; protected override CityLook Look => Hall("241c22", "ff9a6a"); protected override IEnumerable<string> Pictures => OrbitView.Pictures(Region);
    public override (string, string) Words(float t) => ("The tubes", t < Shaft ? "The doors fall shut, one after the other. The magnets begin to hum." : "The far end opens, and there is a world in it.");

    protected override void Build()
    {
        P.Livery(tint, charge, mark); space = P.Space(Region); const float w = 5.2f, high = 5.4f, a = -Row * Gap / 2 - 5, b = Row * Gap / 2 + 9; var m = new CityMesh { Mark = new(.8f, .4f, 0, 0) };
        m.Quad(V(w, 0, b), V(-w, 0, b), V(-w, 0, a), V(w, 0, a), "vent"); m.Quad(V(-w, high, b), V(w, high, b), V(w, high, a), V(-w, high, a), "armor"); m.Wall(new(w, a), new(w, b), 0, high, "armor"); m.Wall(new(-w, b), new(-w, a), 0, high, "armor"); m.Wall(new(-w, a), new(w, a), 0, high, "armor"); m.Wall(new(w, b), new(-w, b), 0, high, "armor");
        m.Quad(V(1.5f, .02f, b), V(-1.5f, .02f, b), V(-1.5f, .02f, a), V(1.5f, .02f, a), "steel"); foreach (int e in new[] { -1, 1 }) { m.Bar(V(e * 1.55f, .08f, a), V(e * 1.55f, .08f, b), .10f, .12f, "steel"); m.Bar(V(e * 2.6f, high - .5f, a), V(e * 2.6f, high - .5f, b), .5f, .5f, "steel"); m.Bar(V(e * 1.8f, high - .3f, a), V(e * 1.8f, high - .3f, b), .22f, .22f, "rust"); m.Mark = new(1, 0, .8f, 0); m.Bar(V(e * .9f, high - .1f, a), V(e * .9f, high - .1f, b), .14f, .08f, "lampcool"); m.Mark = new(.8f, .4f, 0, 0); }
        for (int i = 0; i < Row; i++) foreach (int e in new[] { -1, 1 })
        {
            float z = (i - Row / 2f) * Gap; Cradle(m, V(e * 3.95f, 0, z), e); P.Stand([(i % 4 == 3 ? "gold_knight_helm" : i % 3 == 1 ? "giant_helm" : "gold_knight_helm", V(e * 4.0f, .22f, z), e > 0 ? -MathF.PI / 2 : MathF.PI / 2, i % 5 == 2 ? new("3a3c42") : plate, Stance.Guards)]);
            var d = new CityMesh { Mark = new(1, .3f, 0, 0) }; for (int k = 0; k < 6; k++) { float g = (k - 3) * .55f, h = g + .55f; /* It reaches the back of the tube on both sides, so no cape hangs out of a closed door. */ Vector3 On(float q, float y) => V(-e * MathF.Cos(q) * 1.02f, y, MathF.Sin(q) * 1.02f); var (l, r) = e > 0 ? (h, g) : (g, h); d.Quad(On(l, 0), On(r, 0), On(r, 3.0f), On(l, 3.0f), k is 2 or 3 ? "armor" : "steel"); d.Bar(On(g, .06f), On(h, .06f), .12f, .10f, "steel"); d.Bar(On(g, 1.5f), On(h, 1.5f), .08f, .06f, "gold"); }
            var door = P.Build(d); door.Position = V(e * 3.95f, 3.3f, z); doors.Add((door, .55f + .17f * (Row - 1 - i) + (e > 0 ? .06f : 0)));
        }
        // Oranges who close the last clasps, and a Blue with a list.
        P.Stand([("orange_m", V(-2.5f, 0, -4.7f), -1.4f, new("b06a35"), Stance.Works), ("orange_f", V(2.45f, 0, 1.6f), 1.5f, new("b06a35"), Stance.Works), ("blue_f", V(-.7f, 0, -11.6f), .2f, new("3f63a8"), Stance.Reads)]);
        // The shaft, seen from above.
        m.Mark = new(.55f, .5f, 0, 0); const int n = 16; const float r0 = 1.5f; for (int i = 0; i < n; i++) { float g = i * MathF.Tau / n, h = (i + 1) * MathF.Tau / n; Vector3 On(float q, float y, float r = r0) => V(Far + MathF.Cos(q) * r, y, MathF.Sin(q) * r); for (int k = 0; k < 6; k++) { m.Quad(On(h, -(k + 1) * Deep / 6), On(g, -(k + 1) * Deep / 6), On(g, -k * Deep / 6), On(h, -k * Deep / 6), i % 4 == 0 ? "vent" : "steel"); } if (i % 4 == 0) m.Bar(On(g, 0, r0 - .10f), On(g, -Deep, r0 - .10f), .16f, .12f, "gold"); for (float y = -2; y > -Deep; y -= Step) m.Bar(On(g, y, r0 - .08f), On(h, y, r0 - .08f), .22f, .12f, "armor"); }
        for (int s = 0; s < 2; s++) { var half = new CityMesh { Mark = new(.8f, .4f, 0, 0) }; for (int i = 0; i < n / 2; i++) { float g = (i + s * n / 2) * MathF.Tau / n, h = g + MathF.Tau / n; half.Quad(V(0, 0, 0), V(MathF.Cos(h) * 1.6f, 0, MathF.Sin(h) * 1.6f), V(MathF.Cos(g) * 1.6f, 0, MathF.Sin(g) * 1.6f), V(0, 0, 0), "armor"); half.Quad(V(0, 0, 0), V(MathF.Cos(g) * 1.6f, 0, MathF.Sin(g) * 1.6f), V(MathF.Cos(h) * 1.6f, 0, MathF.Sin(h) * 1.6f), V(0, 0, 0), "armor"); } iris[s] = P.Build(half); }
        m.Mark = new(1, 0, 1, 0); foreach (int e in new[] { -1, 1 }) m.Bar(V(e * 1.5f, .3f, a + .2f), V(e * 1.5f, 3.6f, a + .2f), .16f, .16f, "lampred"); m.Bar(V(-1.5f, 3.6f, a + .2f), V(1.5f, 3.6f, a + .2f), .16f, .16f, "lampred"); P.Put("banner_small", V(0, 4.9f, a + .3f)); P.Lamp(V(0, 3, a + 2.5f), new("ff8a60"), 1.6f, 8); P.Build(m); float k0 = Pageant.Simple ? .6f : 1; for (int i = 0; i < 4; i++) P.Lamp(V(0, 4.6f, -11 + i * 7.5f), new("ff5a3a"), 1.6f * k0, 9); P.Lamp(V(0, 2.2f, 8), new("9fc0ff"), 1.4f * k0, 10); for (int i = 0; i < 3; i++) lamps[i] = P.Lamp(V(Far, -3.2f - 5.2f * i, 0), Colors.White, 0, 8);
    }
    /// <summary>The back of an upright tube, open to the middle of the room, with a ring above and below.</summary>
    static void Cradle(CityMesh m, Vector3 at, int e)
    {
        const int n = 12; for (int i = 0; i < n; i++) { float g = i * MathF.Tau / n, h = (i + 1) * MathF.Tau / n; Vector3 On(float q, float y, float r) => at + V(-e * MathF.Cos(q) * r, y, MathF.Sin(q) * r); foreach (var (y, r, t) in new[] { (.10f, 1.05f, .22f), (3.2f, 1.05f, .34f) }) m.Bar(On(g, y, r), On(h, y, r), t, t, "steel"); if (i is >= 3 and < 9) { var (l, k) = e > 0 ? (g, h) : (h, g); m.Quad(On(l, .1f, .98f), On(k, .1f, .98f), On(k, 3.2f, .98f), On(l, 3.2f, .98f), i % 2 == 0 ? "armor" : "vent"); } }
        m.Bar(at + V(0, 3.4f, 0), at + V(0, 5.4f, 0), .7f, .7f, "steel"); m.Bar(at + V(e * .7f, .2f, -.45f), at + V(e * .7f, 3.1f, -.45f), .10f, .10f, "gold"); m.Bar(at + V(e * .7f, .2f, .45f), at + V(e * .7f, 3.1f, .45f), .10f, .10f, "gold"); m.Box(at + V(0, .10f, 0), new(1.5f, .2f, 1.5f), Vector2.Down, "armor");
    }

    protected override void Play(float t)
    {
        foreach (var (door, when) in doors) { float g = Part(t, when, .22f); door.Position = door.Position with { Y = Mathf.Lerp(3.3f, .16f, g * g) }; }
        if (t < Shaft)
        {
            float u = War.Ride(t / (Shaft + .2f), .1f); P.Film(War.Bow(V(-1.3f, 1.9f, 11.5f), V(-.9f, 1.75f, 7.5f), V(-.3f, 1.65f, 3.2f), u), War.Bow(V(1.5f, 1.65f, 1), V(2.2f, 1.6f, -3), V(3.4f, 1.55f, -5), u), 50, 0, .25f); P.Focus(0, 14);
            foreach (var (door, when) in doors) { float on = Ease(t, when - .35f, when - .2f), side = MathF.Sign(door.Position.X); var top = V(side * 2.78f, 3.18f, door.Position.Z); P.Glow(Fleet.Glow.Beam, top + V(0, 0, -.5f), top + V(0, 0, .5f), .07f, new Color(1, .10f, .05f, 0) * (.25f + 1.6f * on)); float shut = Part(t, when + .2f, .35f); if (shut is > 0 and < 1) for (int i = 0; i < 4; i++) P.Glow(Fleet.Glow.Smoke, V(side * 2.9f, .2f, door.Position.Z + (i - 1.5f) * .5f), V(side * 2.9f, .2f + shut * .3f, door.Position.Z + (i - 1.5f) * .5f), .5f + shut, new Color(.5f, .45f, .45f, .35f * (1 - shut)), shut, i * .21f); }
        }
        else
        {
            float age = t - Shaft, rush = Math.Max(0, t - Throw), fall = 76 * rush * rush, open = Ease(t, Open, Open + .4f); P.Film(V(Far + .12f, 1.2f - .25f * age - fall, .1f), V(Far, -Deep * 9, 0), 50 + 34 * Math.Min(1, rush * 2.2f), .25f * age, .15f + 1.6f * rush); P.Focus(0, 0);
            for (int s = 0; s < 2; s++) iris[s].Position = V(Far, -Deep + 1, (s == 0 ? 1 : -1) * open * 1.7f); space.Stand(new Vector3(0, 1.30f, 0), V(.34f, .88f, .20f).Normalized(), .66f);   // high enough that the hole shows land, sea and cloud, not one dark patch of forest
            const int n = 16; int ring = 0; for (float y = -2; y > -Deep; y -= Step, ring++) { float on = Ease(t, Shaft + .1f + ring * .07f, Shaft + .2f + ring * .07f), run = MathF.Pow(Math.Max(0, MathF.Cos((ring * .55f - age * 9))), 4); if (on > 0) for (int i = 0; i < n; i++) { float g = i * MathF.Tau / n, h = g + MathF.Tau / n; P.Glow(Fleet.Glow.Beam, V(Far + MathF.Cos(g) * 1.4f, y, MathF.Sin(g) * 1.4f), V(Far + MathF.Cos(h) * 1.4f, y, MathF.Sin(h) * 1.4f), .05f + .03f * run, (t < Open ? new Color(1, .12f, .06f, 0) : new Color(.55f, .75f, 1, 0)) * (on * (.35f + 1.3f * run))); } }
            for (int i = 0; i < 3; i++) (lamps[i].LightColor, lamps[i].LightEnergy) = (t < Open ? new("ff4a30") : new("8fb4ff"), 1.5f * Ease(t, Shaft + .1f + i * .22f, Shaft + .3f + i * .22f));
        }
    }
    public override Color Veil => P.T > Throw + .2f ? Colors.White.Alpha(.85f * Ease(P.T, Throw + .48f, Length)) : Colors.Black.Alpha(Math.Max(Ease(P.T, .35f, 0), Ease(P.T, Shaft - .12f, Shaft - .02f) * Ease(P.T, Shaft + .2f, Shaft)));
}
