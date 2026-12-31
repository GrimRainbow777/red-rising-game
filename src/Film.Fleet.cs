using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What the two films about a fleet have in common: ships before the world, seen from outside.</summary>
public abstract class Aboard(int region, Paint ours, Paint theirs, bool won, bool prize) : Tableau(region)
{
    public override (Paint?, Paint?) Sides => (Ours, Theirs); protected const float Out = 12000; protected readonly Paint Ours = ours, Theirs = theirs; protected readonly bool Won = won, Prize = won && prize; protected OrbitView World = null!; protected override IEnumerable<string> Pictures => OrbitView.Pictures(Region); protected override CityLook Look => Hall("2b3038", "ffc08a");
    protected static Vector3 Off(float x, float y, float z) => V(Out + x, y, z);
    /// <summary>Points the camera at the open sky, with the world below.</summary>
    protected void Outside(Vector3 from, Vector3 at, float wide, float roll = 0, float shake = 0) { P.Film(from, at, wide, roll, shake); P.Focus(0, 0); World.Stand(new Vector3(0, .93f, .62f), V(.62f, .55f, .10f).Normalized(), .5f); P.Shine(V(.62f, .55f, .10f), new Color(1.9f, 1.75f, 1.55f), new Color(.10f, .13f, .18f)); }
    protected void Steps(CityMesh m, float x0, float x1, float z0, float z1, float high, string floor = "vent", string walls = "armor") { m.Quad(V(x1, 0, z1), V(x0, 0, z1), V(x0, 0, z0), V(x1, 0, z0), floor); m.Quad(V(x0, high, z1), V(x1, high, z1), V(x1, high, z0), V(x0, high, z0), walls); m.Wall(new(x1, z0), new(x1, z1), 0, high, walls); m.Wall(new(x0, z1), new(x0, z0), 0, high, walls); }
    /// <summary>The bridge of a warship around z: a wide window on the world, steps with consoles, and lamps in the ribs.</summary>
    protected void Bridge(CityMesh m, float z)
    {
        m.Mark = new(.9f, .2f, 0, 0); Steps(m, -11, 11, z - 13, z + 13, 8, "steel"); m.Wall(new(11, z + 13), new(-11, z + 13), 0, 8, "armor"); m.Wall(new(-11, z - 13), new(11, z - 13), 0, .9f, "armor"); m.Wall(new(-11, z - 13), new(11, z - 13), 7.2f, 8, "armor");
        for (int i = 0; i <= 6; i++) { float x = -11 + i * 22 / 6f; m.Bar(V(x, .8f, z - 13), V(x * .92f, 7.3f, z - 13), .28f, .5f, "steel"); m.Bar(V(x, 7.8f, z - 13), V(x, 7.8f, z + 13), .3f, .4f, "steel"); } foreach (int e in new[] { -1, 1 }) { m.Mark = new(1, 0, .9f, 0); m.Bar(V(e * 10.8f, 3.6f, z - 12), V(e * 10.8f, 3.6f, z + 12), .08f, .14f, "lampcool"); m.Bar(V(e * 5, 7.7f, z - 12), V(e * 5, 7.7f, z + 12), .12f, .06f, "lampcool"); m.Mark = new(.9f, .2f, 0, 0); }
        m.Box(V(0, .18f, z + 5.5f), new(9, .36f, 9), Vector2.Down, "steel", "tiles"); for (int i = 0; i < 8; i++) { float x = (i - 3.5f) * 2.5f; P.Put("console", V(x, 0, z - 9.4f), MathF.PI, 1.25f); if (i is < 2 or > 5) P.Put("console", V(MathF.Sign(x) * 8.2f, 0, z - 4 + i % 2 * 3), MathF.PI, 1.25f); }
        foreach (int e in new[] { -1, 1 }) P.Put("banner_small", V(e * 9.6f, 5.6f, z + 6), -e * MathF.PI / 2, 1.2f); float k = Pageant.Simple ? .5f : 1; P.Beam(V(3, 7.4f, z + 9), V(0, 1, z + 4.5f), new("ffe2bd"), 5 * k, 16, 38); P.Lamp(V(0, 3, z - 9), new("8fb4ff"), 1.5f * k, 12); P.Lamp(V(-6, 4, z + 1), new("ffc48a"), 1.0f * k, 11);
    }
    /// <summary>A ship that has changed sides: its lights went out, they come back in new colors, and it turns towards its new fleet.</summary>
    protected void Turncoat(float s, float length)
    {
        float u = War.Ride(s / length, .1f), turn = Ease(s, .9f, length + .8f); Outside(Off(70 - 40 * u, 26, 320 - 40 * u), Off(-30 + 30 * u, -6, 0), 40, .03f); float lit = s < .7f ? .10f + (((int)(s * 23) % 5) == 0 ? .25f : 0) : Math.Min(1, .25f + (s - .7f) * 1.4f);
        P.Ship(ShipKind.Destroyer, Off(-20, -8, 0), V(MathF.Cos(turn * 1.5f), .02f, -MathF.Sin(turn * 1.5f)), V(0, 1, .16f * turn), 190, s < .7f ? Theirs : Ours, .1f + .9f * turn, lit, .3f); foreach (var (x, y, z, l, seed) in new[] { (150f, 30f, -240f, 330f, 1f), (-250f, 20f, -330f, 210f, 2f), (20f, 62f, -470f, 260f, 3f) }) P.Ship(ShipKind.Dreadnought, Off(x + 6 * u, y, z), V(.35f, 0, -1).Normalized(), Vector3.Up, l, Ours, .7f, 1, seed); for (int i = 0; i < 9; i++) { var p = Off(-210 + 46 * i + 60 * u, 14 + 9 * MathF.Sin(i * 2.1f), 60 - 24 * i - 60 * u); P.Ship(ShipKind.Ripwing, p, V(.6f, 0, -1).Normalized(), V(.3f, 1, 0).Normalized(), 11, Ours, 1.4f, 1, i * .1f); }
        if (s is > .6f and < 1.3f) P.Spot(Off(-20, -8, 0), 160, Lit(Ours) * (.5f * (1.3f - s)));
    }
    protected static Color Lit(Paint p) { var c = Props.Plate(p).Lightened(.25f).SrgbToLinear(); return new(c.R, c.G, c.B, 0); }
}

/// <summary>
/// Boarding: craft with teeth cross the gap and bite into the hull, a wall in a quiet corridor begins to glow and falls in, and then the bridge belongs to somebody else. Or the corridor is held, and the craft burn outside.
/// </summary>
public sealed class Boarding(int region, string house, Paint ours, Paint theirs, Color foe, Color charge, Texture2D mark, bool won, bool prize, string told) : Aboard(region, ours, theirs, won, prize)
{
    const float Cross = 3.0f, Burst = 4.55f, Inside = 7.4f, Last = 10.8f, Turned = 3.8f; readonly List<(Actor Who, float When, Vector3 To)> party = []; readonly List<(MeshInstance3D Bit, Vector3 Way)> bits = []; readonly List<Actor> crew = [], watch = []; MeshInstance3D plate = null!, set = null!; OmniLight3D glare = null!;
    public override float Length => Last + (Prize ? Turned : 0); public override IReadOnlyList<Cue> Cues => FilmSound.Boarding(Won, Prize, Glad); public override string Mood => "battle";
    public override (string, string) Words(float t) => t < Cross ? ("Boarding", $"The craft of House {house} cross the gap. They are built to bite.") : t < Inside ? ("Boarding", "They cut a door where there was none.") : t < Last ? (Won ? "The bridge is theirs" : "The corridor holds", told) : ("A captured ship", $"It turns, and flies for House {house}.");

    protected override void Build()
    {
        P.Livery(foe, charge, mark); World = P.Space(Region); var m = new CityMesh { Mark = new(.8f, .4f, 0, 0) }; const float w = 3.1f, h = 3.7f, r = 1.3f, y = 1.45f; m.Quad(V(w, 0, 16), V(-w, 0, 16), V(-w, 0, -16), V(w, 0, -16), "vent"); m.Quad(V(-w, h, 16), V(w, h, 16), V(w, h, -16), V(-w, h, -16), "armor"); m.Wall(new(w, -16), new(w, 16), 0, h, "armor"); m.Wall(new(-w, 16), new(-w, 2.2f), 0, h, "armor"); m.Wall(new(-w, -2.2f), new(-w, -16), 0, h, "armor"); m.Wall(new(-w, -16), new(w, -16), 0, h, "steel"); m.Wall(new(w, 16), new(-w, 16), 0, h, "steel");
        // The wall around the hole, and the tunnel of the craft behind it.
        const int n = 20; for (int i = 0; i < n; i++)
        {
            float a = i * MathF.Tau / n, b = (i + 1) * MathF.Tau / n; Vector3 Hole(float g, float x) => V(x, y + MathF.Sin(g) * r, MathF.Cos(g) * r); Vector3 Rim(float g) { var d = new Vector2(MathF.Cos(g), MathF.Sin(g)); float k = Math.Min(2.2f / Math.Max(.001f, Math.Abs(d.X)), d.Y > 0 ? (h - y) / Math.Max(.001f, d.Y) : y / Math.Max(.001f, -d.Y)); return V(-w, y + d.Y * k, d.X * k); } m.Quad(Rim(a), Rim(b), Hole(b, -w), Hole(a, -w), "armor"); m.Mark = new(.4f, .8f, 0, 0); m.Quad(Hole(b, -w - 4), Hole(a, -w - 4), Hole(a, -w), Hole(b, -w), "steel"); m.Quad(Hole(a, -w - 4), Hole(b, -w - 4), V(-w - 4, y, 0), V(-w - 4, y, 0), "steel"); m.Mark = new(.8f, .4f, 0, 0);
            // No part of the ring ends in a corner of the wall. The one that goes around it takes the corner along, or space looks in there.
            var (from, to) = (Rim(a), Rim(b)); if (Math.Abs(from.Y - to.Y) > .001f && Math.Abs(from.Z - to.Z) > .001f) { var corner = V(-w, from.Y + to.Y > 2 * y ? h : 0, from.Z + to.Z > 0 ? 2.2f : -2.2f); m.Quad(to, from, corner, corner, "armor"); }
        }
        for (float z = -15; z <= 15; z += 3.75f) { foreach (int e in new[] { -1, 1 }) { if (e < 0 && Math.Abs(z) < 2) continue; m.Bar(V(e * (w - .12f), 0, z), V(e * (w - .12f), h, z), .3f, .3f, "steel"); m.Mark = new(1, 0, .8f, 0); m.Bar(V(e * (w - .3f), 2.9f, z + .7f), V(e * (w - .3f), 2.9f, z + 3), .06f, .10f, "lampcool"); m.Mark = new(.8f, .4f, 0, 0); } m.Bar(V(-w, h - .12f, z), V(w, h - .12f, z), .3f, .3f, "steel"); } foreach (int e in new[] { -1, 1 }) m.Bar(V(e * 1.9f, h - .4f, -16), V(e * 1.9f, h - .4f, 16), .26f, .26f, "rust");
        var door = new CityMesh { Mark = new(.7f, .4f, 0, 0) }; var disc = Enumerable.Range(0, n).Select(i => V(0, MathF.Sin(i * MathF.Tau / n) * r, MathF.Cos(i * MathF.Tau / n) * r)).ToArray(); for (int i = 0; i < n; i++) door.Quad(disc[i], disc[(i + 1) % n], Vector3.Zero, Vector3.Zero, "armor"); plate = P.Build(door); for (int i = 0; i < 9; i++) { var bit = new CityMesh { Mark = new(.6f, .6f, 0, 0) }; bit.Box(default, new(.25f + .35f * War.Roll(i, 1), .06f, .2f + .4f * War.Roll(i, 2)), Vector2.Down, "steel", "steel", true); bits.Add((P.Build(bit), V(3 + 5 * War.Roll(i, 3), 1.2f + 3 * War.Roll(i, 4), (War.Roll(i, 5) - .5f) * 7))); }
        set = P.Build(m); var up = new CityMesh(); Bridge(up, 200); P.Build(up); glare = P.Lamp(V(-w + .8f, y, 0), new("ff9a50"), 0, 9);
        // The guards of the ship on both sides of the hole, two of them close before the camera, and in the smoke those who come through the wall.
        foreach (var (who, x, z) in new[] { ("trooper", 2.35f, 4.3f), ("trooper", -2.25f, 5.9f), ("trooper", -1.7f, -6.4f), ("trooper_f", .5f, -7.3f), ("trooper", 2.2f, -6.0f), ("trooper", -.7f, -9.4f), ("trooper", 1.6f, -9.9f) }) { var g = P.Play(who, new("3a3c42"), .13f * watch.Count); g.Position = V(x, 0, z); g.Rotation = new(0, MathF.Atan2(-w - x, -z), 0); watch.Add(g); }
        P.Lamp(V(.9f, 3.2f, 5.6f), new("b4c8e6"), 1.5f, 9); P.Lamp(V(0, 3.2f, -7), new("a9c0e4"), Pageant.Simple ? .9f : 2.2f, 12);
        for (int i = 0; i < 8; i++) { bool giant = i % 3 == 2; party.Add((P.Play(giant ? "giant_m" : i % 3 == 1 ? "gold_knight_f" : "gold_knight_helm", giant ? new("2a2a2e") : Props.Plate(Ours), .1f * i, !giant), Burst + .28f + .26f * i, new[] { V(-.2f, 0, 2.7f), V(-1.6f, 0, 1.9f), V(.9f, 0, .3f), V(1.2f, 0, -2.1f), V(-1.3f, 0, -2.6f), V(.1f, 0, -3.6f), V(1.5f, 0, 1.8f), V(-.4f, 0, .9f) }[i])); }
        // The bridge at the end: its crew with raised hands.
        for (int i = 0; i < 7; i++) { var c = P.Play(i % 2 == 0 ? "blue_m" : "blue_f", new("1f3f7a"), .13f * i); c.Position = V(-2.6f + i * 1.75f, 0, 192.4f + .5f * (i % 3)); c.Rotation = new(0, .25f - .07f * i, 0); crew.Add(c); }
        var guards = new List<(string, Vector3, float, Color, Stance)>(); for (int i = 0; i < 4; i++) guards.Add((i % 2 == 0 ? "gold_knight_helm" : "giant_m", V(6.0f + i * .6f, 0, 195.4f + i * 2.1f), -1.2f, i % 2 == 0 ? Props.Plate(Ours) : new("2a2a2e"), Stance.Guards)); P.Stand(guards);
        P.Beam(V(-6, 6.6f, 193), V(.4f, 1.0f, 198.4f), new("ffe6c8"), Pageant.Simple ? 3 : 7, 11.5f, 22);
    }

    protected override void Play(float t)
    {
        P.Life.Crowds = (set.Visible = t < Inside) ? 1 : 0; foreach (var p in party) p.Who.Visible = t >= Cross; foreach (var c in crew) c.Visible = false; foreach (var g in watch) g.Visible = t is >= Cross and < Inside; plate.Visible = t < Burst; if (t < Cross) Gap(t); else if (t < Inside) Breach(t); else if (t < Last) { if (Won) Taken(t - Inside); else Thrown(t - Inside); } else Turncoat(t - Last, Turned);
    }
    void Gap(float t)
    {
        // The camera flies behind one of the craft, and comes round to its side when it bites. Others keep beside it.
        float u = War.Ride(t / Cross, .1f), near = Math.Min(t / 2.2f, 1), dash = 1 - (1 - near) * (1 - near); var bite = Off(97, 19, -93); var set = bite + V(34, 46, 260); var on = (bite - set).Normalized(); var first = set.Lerp(bite, dash); float round = Ease(t, .9f, 2.9f);
        Outside(first - on * (30 - 21 * round) + V(15 - 39 * round, 9 - 3 * round, 0), first + on * (22 - 17 * round) + V(-4 + 4 * round, -2 * round, 0), 46, .08f - .12f * u, .15f + .8f * Ease(t, 2.15f, 2.25f) * Ease(t, 2.7f, 2.25f));
        void Bites(Vector3 at, float seed) { for (int i = 0; i < 22; i++) { float g = (t * 2.1f + i * .37f + seed) % 1; var way = V(War.Roll(i, 81) * 2 - 1, War.Roll(i, 82) * 1.6f - .5f, .1f + .9f * War.Roll(i, 83)); var from = at + way * g * 9; P.Glow(Fleet.Glow.Beam, from, from + way * 1.3f, .10f, new Color(1, .66f, .3f, 0) * (2 * (1 - g))); } P.Spot(at, 8 + MathF.Sin(t * 47 + seed), new Color(1, .55f, .2f, 0) * (.7f + .3f * MathF.Sin(t * 40 + seed * 9))); }
        P.Ship(ShipKind.Leechcraft, first, on, V(.2f - .2f * u, 1, 0).Normalized(), 13, Ours, near < 1 ? .7f : .05f, 1, .33f); if (near < 1) P.Glow(Fleet.Glow.Beam, first - on * 7, first - on * 19, .8f, new Color(.4f, .65f, 1, 0) * .6f); else Bites(first + on * 6, 0);
        for (int i = 0; i < 6; i++) { var (x, y, early) = new[] { (-66f, 5f, .16f), (30f, -9f, .10f), (-92f, -7f, .22f), (60f, 8f, .20f), (-122f, 9f, .28f), (18f, 17f, .30f) }[i]; float g = Math.Min(t / 2.2f + early * Ease(t, 2.2f, 0), 1), e = 1 - (1 - g) * (1 - g); var end = bite + V(x, y * .6f, -y * .3f); var p = (set + V(x * .6f, y * 1.5f, 0)).Lerp(end, e); P.Ship(ShipKind.Leechcraft, p, on, V(.1f * (i % 3 - 1), 1, 0).Normalized(), 13, Ours, g < 1 ? 1.1f : .05f, 1, .1f + .13f * i); if (g < 1) P.Glow(Fleet.Glow.Beam, p - on * 7, p - on * 20, 1.0f, new Color(.4f, .65f, 1, 0) * .7f); else Bites(p + on * 6, .4f * i); }
        var hull = Off(20, -10, -130); P.Ship(ShipKind.Dreadnought, hull, V(1, 0, -.12f).Normalized(), Vector3.Up, 520, Theirs, .4f, 1, .4f); P.Ship(ShipKind.Destroyer, Off(-240, 60, -330), V(1, 0, -.1f).Normalized(), Vector3.Up, 210, Theirs, .4f, 1, .7f);
        for (int i = 0; i < (P.Low ? 12 : 26); i++)
        {
            float late = War.Roll(i, 1) * .8f, g = Math.Clamp((t - late * .5f) / 2.3f, 0, 1), e = 1 - (1 - g) * (1 - g); var from = Off(-150 + 330 * War.Roll(i, 2), 70 - 110 * War.Roll(i, 3), 300 + 120 * War.Roll(i, 4)); var to = hull + V(-190 + 380 * War.Roll(i, 5), 14 + 26 * War.Roll(i, 6), 34); if (Math.Abs(to.X - bite.X + 8) < 52) continue; var p = from.Lerp(to, e); var way = (to - from).Normalized(); P.Ship(ShipKind.Leechcraft, p, way, Vector3.Up, 13, Ours, g < .97f ? 1.6f : .1f, 1, i * .07f); if (g < .97f) P.Glow(Fleet.Glow.Beam, p - way * 7, p - way * (16 + 10 * War.Roll(i, 7)), 1.6f, new Color(.4f, .65f, 1, 0) * .9f); else { P.Spot(p + way * 5, 9, new Color(1, .55f, .2f, 0) * (.8f + .4f * MathF.Sin(t * 40 + i))); }
            if (i % 5 == 0 && g is > .45f and < .52f) P.Glow(Fleet.Glow.Blast, p, p, 26, new Color(1, .6f, .3f, 1), (g - .45f) / .07f, i);
        }
        for (int i = 0; i < 26; i++) { float at = War.Roll(i, 11) * Cross, d = t - at; if (d is < 0 or > .20f) continue; var from = hull + V(-200 + 400 * War.Roll(i, 12), 20, 30); P.Glow(Fleet.Glow.Beam, from, from + V((War.Roll(i, 13) - .5f) * 160, 40 * War.Roll(i, 14), 380), 1.5f, new Color(1, .35f, .2f, 0) * 1.5f); }
    }
    void Breach(float t)
    {
        float s = t - Burst, u = War.Ride((t - Cross) / (Inside - Cross), .1f), kick = s > 0 ? 2.2f * MathF.Exp(-s * 3.2f) : .15f; P.Film(V(1.5f - .5f * u, 1.75f, 9.4f - 1.5f * u), V(-1.7f + .7f * u, 1.35f, 0), 48, 0, kick); P.Focus(0, 0); var mid = V(-3.05f, 1.45f, 0); float heat = Ease(t, Cross + .1f, Burst); glare.LightEnergy = (Pageant.Simple ? .6f : 1) * (s < 0 ? 2.4f * heat : 1.1f + 5 * MathF.Exp(-s * 4));
        if (s < 0) { for (int i = 0; i < 28; i++) { float a = i * MathF.Tau / 28, b = a + MathF.Tau / 28, lit = Ease(heat * 1.25f - i / 28f * .25f, 0, .3f); P.Glow(Fleet.Glow.Beam, mid + V(.03f, MathF.Sin(a) * 1.3f, MathF.Cos(a) * 1.3f), mid + V(.03f, MathF.Sin(b) * 1.3f, MathF.Cos(b) * 1.3f), .07f + .06f * heat, new Color(1, .45f, .12f, 0) * (2.2f * lit)); } float run = t * 9; var cut = mid + V(.05f, MathF.Sin(run) * 1.3f, MathF.Cos(run) * 1.3f); P.Spot(cut, .7f, new Color(1, .8f, .55f, 0) * 2); for (int i = 0; i < 10; i++) { float g = (t * 2.3f + i * .1f) % 1; var way = V(1.5f + War.Roll(i, 21), 1.2f - 2 * War.Roll(i, 22), War.Roll(i, 23) * 2 - 1); P.Glow(Fleet.Glow.Beam, cut + way * g * .8f + V(0, -g * g, 0), cut + way * (g + .07f) * .8f + V(0, -g * g - .1f, 0), .02f, new Color(1, .7f, .35f, 0) * (2 * (1 - g))); } plate.Position = V(-3.1f, 1.45f, 0);   // exactly in its hole: in front of the wall one could look past its edge
            }
        else
        {
            P.Glow(Fleet.Glow.Blast, mid + V(.4f, 0, 0), mid + V(.4f, 0, 0), 2.6f, new Color(1, .6f, .3f, 1), Math.Min(.98f, s / .7f), 2); P.Spot(mid, 6, new Color(1, .65f, .35f, 0) * (2.2f * MathF.Exp(-s * 6))); for (int i = 0; i < 28; i++) { float a = i * MathF.Tau / 28, b = a + MathF.Tau / 28; P.Glow(Fleet.Glow.Beam, mid + V(.03f, MathF.Sin(a) * 1.3f, MathF.Cos(a) * 1.3f), mid + V(.03f, MathF.Sin(b) * 1.3f, MathF.Cos(b) * 1.3f), .09f, new Color(1, .35f, .08f, 0) * (.5f + 1.5f * MathF.Exp(-s))); }
            for (int i = 0; i < 9; i++) { float g = Math.Min(1.5f, s * 1.3f + i * .08f), old = 1 - s / 3.5f; P.Glow(Fleet.Glow.Smoke, mid + V(.6f + g * 2.2f * War.Roll(i, 31), -.6f + g * War.Roll(i, 32), (War.Roll(i, 33) - .5f) * 5 * g), mid + V(.6f + g * 2.2f * War.Roll(i, 31), -.6f + g * War.Roll(i, 32), (War.Roll(i, 33) - .5f) * 5 * g), .8f + 1.1f * g, new Color(.32f, .30f, .29f, .42f * old), Math.Min(.95f, s / 3.2f), i * .13f); }
        }
        foreach (var (bit, way) in bits) { bit.Visible = s >= 0; float g = Math.Max(0, s); var p = mid + way * g + V(0, -5 * g * g, 0); if (p.Y < .04f) p = p with { Y = .04f }; bit.Position = V(Math.Min(p.X, 2.8f), p.Y, p.Z * (p.Y < .05f ? .9f : 1)); bit.Rotation = p.Y < .05f ? new(0, way.Z, 0) : new(g * way.X, g * way.Z, 0); }
        foreach (var (who, when, to) in party)
        {
            float g = t - when; who.Visible = g > 0; if (g <= 0) continue; float far = V(-6, 0, 0).DistanceTo(to), run = Math.Min(1, g * 4.2f / far); var start = V(-6, .15f, 0); var gate = V(-2.2f, 0, 0); float first = start.DistanceTo(gate) / far; var p = run < first ? start.Lerp(gate, run / first) : gate.Lerp(to, (run - first) / (1 - first)); var way = run < first ? V(1, 0, 0) : (to - gate).Normalized(); if (run >= 1) way = V(0, 0, to.Z > 0 ? 1 : -1); who.Position = p; who.Rotation = new(0, MathF.Atan2(way.X, way.Z), 0);
            var fights = Posture.Stands with { LegL = new(.35f, .45f, 0), LegR = new(-.35f, .25f, .3f), ArmR = new(1.5f + .3f * MathF.Sin(t * 9 + when * 7), .15f, .5f, .1f), ArmL = new(.8f, .3f, 1.0f, .3f), Spine = new(.16f, -.2f, .2f, 0), Drop = .05f, Blade = new(.3f, .1f) }; float fist = 0; for (int i = 0; i < 34; i += 3) if (Shooter(i) is { } b && party[b].Who == who) fist = Math.Max(fist, Ease(Math.Abs(s - Shot(i) - .05f), .38f, .12f)); if (fist > 0) fights = fights with { ArmL = fights.ArmL.Lerp(new(1.45f, .02f, .12f, 0), fist) }; who.Take(Posture.Walks(g * 2.6f, .62f, fights).To(fights, Ease(run, .88f, 1)));
        }
        // The guards raise their rifles one after another while the wall glows, start back when it falls in, and then shoot. Bolt i belongs to guard i * 5 % 7.
        for (int k = 0; k < watch.Count; k++)
        {
            float up = Ease(t, Cross + .55f + .13f * k, Cross + 1.05f + .13f * k), back = s > 0 ? MathF.Exp(-s * 4) * Ease(s, 0, .07f) : 0, push = 0; for (int i = 0; i < 34; i++) if (i % 3 != 0 && i * 5 % 7 == k && s - Shot(i) is >= 0 and < .3f and var d) push = Math.Max(push, MathF.Exp(-d * 14));
            float sway = MathF.Sin(t * 1.9f + k * 2.3f); watch[k].Aims(Posture.Stands with { LegL = new(.12f + .26f * up, .12f + .30f * up, 0), LegR = new(-.08f - .16f * up, .06f + .14f * up, .10f + .12f * up), Spine = new(.02f + .08f * up - .24f * back - .03f * push, .02f * sway, .10f * (1 - up) * sway, .012f * sway), Drop = .035f * up }, up, .045f * push);
        }
        // Bolts, not lines: each is seen on its way from a muzzle to where it strikes.
        if (s > .3f) for (int i = 0; i < 34; i++)
        {
            float d = (s - Shot(i)) / .13f; if (d is < 0 or > 1.3f) continue; bool guard = i % 3 != 0; var by = guard ? null : Shooter(i); if (!guard && by == null) continue; var from = by is { } b ? party[b].Who.Left : watch[i * 5 % 7].Muzzle; var to = guard ? from.Lerp(V(-3.0f, .6f + 1.5f * War.Roll(i, 45), 1.4f * (War.Roll(i, 46) - .5f)), .6f + .4f * War.Roll(i, 44)) : V(-2.6f + 5.2f * War.Roll(i, 44), .7f + 1.7f * War.Roll(i, 45), party[by!.Value].To.Z > 0 ? 7 : -14);
            var tint = guard ? new Color(1, .25f, .15f, 0) : new Color(.35f, .65f, 1, 0); if (d < 1) P.Glow(Fleet.Glow.Beam, from.Lerp(to, Math.Max(0, d - .28f)), from.Lerp(to, d), .03f, tint * 2.2f); if (d < .5f) P.Spot(from, .5f, tint * 1.6f); if (d > .85f) P.Spot(to, .45f, new Color(1, .7f, .4f, 0) * 1.5f);
        }
    }
    /// <summary>Who of the boarders fires bolt i out of the glove: one of the Golds that are through the wall by then.</summary>
    int? Shooter(int i) { int here = 0; int[] golds = [0, 1, 3, 4, 6, 7]; foreach (int g in golds) if (Shot(i) > party[g].When - Burst + .35f) here++; return here == 0 ? null : golds[i / 3 % here]; }
    static float Shot(int i) => .35f + 2.4f * War.Roll(i, 41);
    /// <summary>The bridge after it: the leader of the party walks to the window, and the crew has its hands in the air.</summary>
    void Taken(float s)
    {
        float u = War.Ride(s / (Last - Inside), .1f); P.Film(V(-5.6f + .5f * u, 1.62f, 199.6f - .5f * u), V(1.3f - .5f * u, 1.52f, 196.4f - .9f * u), 44); P.Focus(0, 0); World.Stand(new Vector3(0, .93f, .62f), V(.62f, .55f, .10f).Normalized(), .5f); P.Shine(V(.6f, .5f, .3f), new Color(1.6f, 1.5f, 1.4f), new Color(.1f, .12f, .16f)); for (int i = 0; i < party.Count; i++) party[i].Who.Visible = i < 3; for (int i = 0; i < crew.Count; i++) { float up = 1.55f + .25f * War.Roll(i, 91), sway = .04f * MathF.Sin(s * 2.1f + i * 1.7f); crew[i].Visible = true; crew[i].Take(Posture.Stands with { ArmL = new(up + sway, .45f, 1.30f, 0), ArmR = new(up - sway, .45f, 1.35f, 0), Spine = new(-.05f, 0, .15f * MathF.Sin(s * .8f + i * 2), .10f) }); }
        // The leader has an open face, and walks from the right to the crew at the window. The other two stay a step behind.
        float walk = Math.Min(s, 2.2f), halt = Ease(s, 2.0f, 2.35f); var a = party[1].Who; a.Position = V(.5f - .1f * walk, 0, 200.9f - walk * 1.55f); a.Rotation = new(0, MathF.PI + .06f, 0); a.Take(Posture.Walks(walk * 1.15f, .38f, Posture.Stands with { ArmR = new(.2f, .22f, .15f, 0), Blade = new(.4f, 0), Spine = new(.03f, 0, .25f, 0) }).To(Posture.Stands with { ArmR = new(.35f, .25f, .2f, 0), Blade = new(.4f, 0), Spine = new(0, .12f, .5f, -.05f) }, halt));
        for (int i = 0; i < 2; i++) { float own = Math.Max(0, walk - .25f - .15f * i); var who = party[i * 2].Who; who.Position = V(i == 0 ? 2.1f : 3.6f, 0, 201.6f + .5f * i - own * 1.5f); who.Rotation = new(0, MathF.PI + .1f, 0); who.Take(Posture.Walks(own * 1.1f + .3f * i, .36f, Posture.Stands with { ArmR = new(i == 0 ? 1.2f : .1f, .1f, .2f, .1f), Blade = new(.1f, 0) }).To(Posture.Stands with { ArmR = new(i == 0 ? 1.35f : .05f, .08f, .15f, .1f), Blade = new(.1f, 0) }, halt)); }
        P.Ship(ShipKind.Destroyer, V(120, 20, -260), V(-1, 0, .1f).Normalized(), Vector3.Up, 170, Ours, .6f, 1, .3f); P.Ship(ShipKind.Destroyer, V(-190, 60, -420), V(-1, 0, .1f).Normalized(), Vector3.Up, 170, Ours, .6f, 1, .6f);
    }
    /// <summary>The boarding craft come off the hull, some of them in flames.</summary>
    void Thrown(float s)
    {
        foreach (var p in party) p.Who.Visible = false; float u = War.Ride(s / (Last - Inside), .1f); Outside(Off(-44 + 34 * u, 40 + 8 * u, 46 + 44 * u), Off(26, 4, -100), 46, -.04f, .2f); var hull = Off(20, -10, -130); P.Ship(ShipKind.Dreadnought, hull, V(1, 0, -.12f).Normalized(), Vector3.Up, 520, Theirs, .4f, 1, .4f);
        for (int i = 0; i < 15; i++)
        {
            var from = hull + V(-60 + 20.0f * i - 150 * (i % 2) * (i > 9 ? 1 : 0), 14 + 22 * War.Roll(i, 6), 34); var way = V((War.Roll(i, 51) - .6f) * .8f, .20f + .3f * War.Roll(i, 52), 1).Normalized(); float off = s * (18 + 26 * War.Roll(i, 53)); var p = from + way * off; bool burns = i % 5 < 3; float dies = .35f + 2.6f * War.Roll(i, 54); if (burns && s > dies) { P.Glow(Fleet.Glow.Blast, p, p, 34, new Color(1, .6f, .3f, 1), Math.Min(.98f, (s - dies) / .9f), i); P.Spot(p, 70, new Color(1, .6f, .3f, 0) * (1.4f * MathF.Exp(-(s - dies) * 7))); continue; }
            P.Ship(ShipKind.Leechcraft, p, V(MathF.Sin(s * 1.4f + i), .4f * MathF.Cos(s + i), 1).Normalized(), V(MathF.Sin(s * 1.1f + i * 2), 1, 0).Normalized(), 13, Ours, burns ? .1f : 1.2f, burns ? .3f : 1, i * .07f); if (burns) for (int k = 0; k < 3; k++) P.Glow(Fleet.Glow.Smoke, p - way * k * 7, p - way * k * 7, 7 + 4 * k, new Color(.12f, .11f, .11f, .5f), .2f + .25f * k, i + k);
        }
        for (int i = 0; i < 30; i++) { float at = War.Roll(i, 61) * 3.2f, d = s - at; if (d is < 0 or > .20f) continue; var from = hull + V(-200 + 400 * War.Roll(i, 62), 24, 32); P.Glow(Fleet.Glow.Beam, from, from + V((War.Roll(i, 63) - .5f) * 200, 90 * War.Roll(i, 64), 300), 1.6f, new Color(1, .35f, .2f, 0) * 1.7f); }
    }
    public override Color Veil { get { float t = P.T, dark = Ease(t, .5f, 0); foreach (float cut in new[] { Cross, Inside, Last }) dark = Math.Max(dark, Ease(t, cut - .10f, cut) * Ease(t, cut + .16f, cut)); float flash = t > Burst ? .55f * MathF.Exp(-(t - Burst) * 11) : 0; return flash > .03f ? new Color(1, .86f, .7f).Alpha(flash) : Colors.Black.Alpha(dark); } }
}

/// <summary>
/// The loudspeaker: somebody speaks from the bridge to the lowColors on the ships of the enemy. Below decks tools stop, heads turn to the wall, and then either every fist goes up or everybody looks at the floor.
/// </summary>
public sealed class Loudspeaker(int region, string house, string foe, string speaker, Paint ours, Paint theirs, Color tint, Color charge, Texture2D mark, bool won, bool prize, string told) : Aboard(region, ours, theirs, won, prize)
{
    const float Below = 3.6f, Answer = 6.3f, Fleets = 9.0f, Last = 12.4f, Turned = 3.8f, Bow = -200; readonly List<Actor> hands = []; Actor voice = null!, officer = null!; OmniLight3D alarm = null!; MeshInstance3D deck = null!; public override float Length => Last + (Prize ? Turned : 0); public override IReadOnlyList<Cue> Cues => FilmSound.Loudspeaker(Props.Woman(speaker), Won, Prize, Glad);
    public override (string, string) Words(float t) => t < Below ? (speaker, $"House {house} speaks to every ship of House {foe}, through every loudspeaker on board.") : t < Answer ? ("Below decks", "Nobody has ever said \"please\" to them before.") : t < Fleets ? ("Below decks", Won ? "One fist goes up, and then all of them." : "They look at the floor. The officer is still standing there.") : t < Last ? (Won ? "The crews have answered" : "Nobody answers", told) : ("A captured ship", $"It turns, and flies for House {house}.");

    protected override void Build()
    {
        P.Livery(tint, charge, mark); World = P.Space(Region); var up = new CityMesh(); Bridge(up, Bow); P.Build(up); var m = new CityMesh { Mark = new(.8f, .5f, 0, 0) };
        // The engine deck: pipes, tanks, a gallery for the officers, and on the wall the loudspeaker.
        const float w = 13, h = 9; Steps(m, -w, w, -18, 18, h, "vent", "rust"); m.Wall(new(-w, -18), new(w, -18), 0, h, "rust"); m.Wall(new(w, 18), new(-w, 18), 0, h, "rust"); foreach (int e in new[] { -1, 1 }) for (float z = -15; z < 18; z += 6) { m.Bar(V(e * (w - .3f), 0, z), V(e * (w - .3f), h, z), .7f, .7f, "steel"); m.Mark = new(1, 0, 1, 0); m.Bar(V(e * (w - .8f), 5.4f, z), V(e * (w - .8f), 6.2f, z), .16f, .16f, "lampred"); m.Mark = new(.7f, .6f, 0, 0); P.Put("pipes", V(e * 10.6f, 0, z + 3), MathF.PI / 2, .42f); }
        for (int i = 0; i < 5; i++) m.Bar(V(-w, h - 1 - .3f * (i % 2), -14 + i * 6.5f), V(w, h - 1 - .3f * (i % 2), -14 + i * 6.5f), .5f, .5f, "rust"); m.Box(V(0, 3.1f, -16), new(26, .25f, 3.6f), Vector2.Down, "steel", "vent", true); m.Bar(V(-w, 4.15f, -14.3f), V(w, 4.15f, -14.3f), .07f, .07f, "steel"); for (float x = -12; x <= 12; x += 2) m.Bar(V(x, 3.2f, -14.3f), V(x, 4.15f, -14.3f), .05f, .05f, "steel");
        m.Box(V(5.4f, 6.4f, -17.6f), new(2.2f, 1.7f, .5f), Vector2.Down, "steel", "steel", true); for (int k = 0; k < 6; k++) m.Bar(V(4.5f, 5.8f + k * .24f, -17.3f), V(6.3f, 5.8f + k * .24f, -17.3f), .10f, .05f, "vent"); deck = P.Build(m);
        // The lamp of the speaker has next to no gloss: the flat end of a gold cuff threw it into the lens like a mirror.
        voice = P.Play(Props.Woman(speaker) ? "gold_officer_f" : "gold_officer", tint.Darkened(.42f), .3f); voice.Position = V(0, .36f, Bow + 1.6f); voice.Rotation = new(0, .12f, 0); P.Beam(V(3.4f, 4.4f, Bow + 7), V(0, 1.9f, Bow + 1.6f), new("ffe9cf"), Pageant.Simple ? 1.6f : 5, 9, 24).LightSpecular = .12f; officer = P.Play("gold_officer", new("1a1a20"), .7f); officer.Position = V(-1.5f, 3.23f, -15.4f);
        P.Stand([.. Enumerable.Range(0, 8).Select(i => (i % 2 == 0 ? "blue_m" : "blue_f", V((i - 3.5f) * 2.5f, 0, Bow - 8.1f), MathF.PI, new Color("1f3f7a"), i % 3 == 0 ? Stance.Reads : Stance.Works)), ("gold_officer_f", V(-3.9f, 0, Bow - 1.6f), .9f, new("1c2c4e"), Stance.Waits), ("gold_knight", V(-5.6f, 0, Bow - 2.8f), 1.0f, Props.Plate(Ours), Stance.Waits), ("giant_black", V(5.4f, 0, Bow - 3), -.6f, new("2a2a2e"), Stance.Guards), ("trooper", V(-5.2f, 3.23f, -15.6f), 0, new("3a3c42"), Stance.Guards), ("trooper", V(2.4f, 3.23f, -15.7f), 0, new("3a3c42"), Stance.Guards)]);
        for (int set = 0; set < 2; set++) { var all = new List<(string, Vector3, float, Color, Stance)>(); for (int i = 0; i < (P.Low ? 70 : 190); i++) { float x = -9.4f + 18.8f * War.Roll(i, 1), z = -12.2f + 23 * MathF.Pow(War.Roll(i, 2), 1.3f); var d = Wardrobe.Of(War.Roll(i, 3) switch { < .5f => "Red", < .8f => "Orange", < .92f => "Brown", _ => "Blue" }, Zone.Works, i * 5 + 1); if (V(x, 0, z).DistanceTo(set == 0 ? V(-7, 0, 7.8f) : Won ? V(0, 0, -18) : V(.7f, 0, -4.4f)) < 3.6f) continue; all.Add((d.Figure, V(x, 0, z), MathF.Atan2(5.4f - x, -17.6f - z) + .4f * (War.Roll(i, 4) - .5f), d.Paint, set == 0 ? War.Roll(i, 5) < .12f ? Stance.Works : Stance.Waits : Won ? War.Roll(i, 5) < .85f ? Stance.Cheers : Stance.Salutes : War.Roll(i, 5) < .3f ? Stance.Waits : War.Roll(i, 5) < .75f ? Stance.Works : Stance.Kneels)); } foreach (var g in all.GroupBy(q => q.Item1)) P.Life.Stand(g.Key, [.. g.Select(q => (q.Item2, q.Item3, q.Item4, q.Item5))], set == 0 ? CityLife.Part.People : CityLife.Part.Traffic); }
        float k0 = Pageant.Simple ? .8f : 1; P.Beam(V(-6, 8.6f, 11), V(0, 0, -4), new("ffb981"), 11 * k0, 34, 52); P.Beam(V(5, 8.6f, -5), V(-1.5f, 3.6f, -16), new("ffe0c0"), 8 * k0, 20, 30); P.Lamp(V(0, 6.5f, 2), new("ffb070"), 1.6f * k0, 16); alarm = P.Lamp(V(5.4f, 6, -15.5f), new("ff5030"), 1.4f * k0, 14); P.Lamp(V(-4, 5.5f, -9), new("ffc49a"), 2.2f * k0, 15); P.Lamp(V(4, 6, 12), new("ff9a5a"), 2.0f * k0, 15);
        // Three who turn away from the voice: only from their side the bowed faces are seen, and the officer above them.
        if (!Won) foreach (var (who, cloth, x, z, yaw) in new[] { ("docker_m", "8f4a30", -.95f, -5.8f, .34f), ("red_wife", "6d5648", .32f, -6.5f, .06f), ("miner_m", "7a7670", 1.62f, -5.9f, -.22f) }) { var a = P.Play(who, new(cloth), .3f + .2f * hands.Count); a.Position = V(x, 0, z); a.Rotation = new(0, yaw, 0); hands.Add(a); }
    }
    void Rings(Vector3 mid, float size, float t, Color c, float thick = .009f) { for (int k = 0; k < 4; k++) { float g = (t * .75f + k * .25f) % 1, r = size * (.2f + g); var tint = c * (MathF.Sin(g * MathF.PI) * .8f); P.Glow(Fleet.Glow.Ring, mid, mid + Vector3.Back * r, r / .9f, tint, size * thick * (1 - .4f * g) / r); } }

    protected override void Play(float t)
    {
        bool answered = t >= Answer + (Won ? .25f : 0); (P.Life.Crowds, P.Life.Traffic) = t < Below ? (0, 0) : answered ? (0, 1) : (1, 0); deck.Visible = officer.Visible = t >= Below; foreach (var a in hands) a.Visible = t is >= Answer and < Fleets; if (t < Below) { Bridge0(t); return; } if (t < Fleets) { Deck(t); return; } if (t < Last) Outcome(t - Fleets); else Turncoat(t - Last, Turned);
    }
    void Bridge0(float t)
    {
        // Whoever speaks stands with the back to the window: the face is seen, and behind it the crew, the ships that hear it and the world.
        float u = War.Ride(t / Below, .1f); P.Film(War.Bow(V(-2.6f, 2.35f, Bow + 7.2f), V(-1.2f, 2.15f, Bow + 5.6f), V(.35f, 2.0f, Bow + 4.5f), u), V(.55f - .25f * u, 1.93f, Bow), 42); P.Focus(0, 0); World.Stand(new Vector3(0, .93f, .62f), V(.62f, .55f, .10f).Normalized(), .5f); P.Shine(V(.6f, .5f, .3f), new Color(1.6f, 1.5f, 1.4f), new Color(.1f, .12f, .16f));
        float talk = MathF.Sin(t * 2.3f), hand = MathF.Sin(t * 3.7f + 1); voice.Take(Posture.Speaks with { ArmL = Posture.Speaks.ArmL + new Vector4(.45f + .25f * talk, 0, .3f * hand, 0), ArmR = Posture.Speaks.ArmR + new Vector4(.35f * hand, .08f, .25f * talk, 0), Spine = new(.05f + .03f * hand, .08f * talk, .12f * hand, -.05f) });
        for (int i = 0; i < 6; i++) { float x = -230 + i * 88; P.Ship(i % 3 == 1 ? ShipKind.Dreadnought : ShipKind.Destroyer, V(x, 18 + 26 * (i % 2), Bow - 530 - 60 * (i % 3)), V(-.4f, 0, 1).Normalized(), Vector3.Up, i % 3 == 1 ? 200 : 110, Theirs, .4f, 1, i * .15f); } Rings(V(0, 30, Bow - 530), 260, t, new Color(.45f, .7f, 1, 0) * .5f);
    }
    void Deck(float t)
    {
        float s = t - Below, turned = t - Answer; alarm.LightEnergy = (Pageant.Simple ? .5f : 1) * (Won ? 1.2f + .5f * MathF.Sin(t * 6) : turned > 0 ? 2.6f : 1.2f + .5f * MathF.Sin(t * 6)); if (turned < 0) { float u = War.Ride(s / (Answer - Below), .1f); P.Film(V(-7.6f + 1.2f * u, 2.7f, 8.5f - 1.4f * u), V(2.6f, 3.0f + .4f * u, -14), 42); P.Focus(0, 0); } else { float u = War.Ride(turned / (Fleets - Answer), .1f); if (Won) P.Film(V(.9f - .5f * u, 5.45f, -18.2f + .3f * u), V(-1.5f, 3.35f, -9), 52); else { P.Film(V(1.5f - .9f * u, 1.55f, -1.9f - .4f * u), V(-.35f, 2.45f, -14), 44); for (int i = 0; i < hands.Count; i++) hands[i].Take(Posture.Stands with { ArmL = new(.42f, -.12f, 1.05f, .55f), ArmR = new(.42f, -.12f, 1.05f, .55f), Spine = new(.10f, 0, .10f * MathF.Sin(t * .8f + i * 2), Mathf.Lerp(.10f, .42f, Ease(turned, .2f + .25f * i, .8f + .25f * i))) }); } P.Focus(0, 0); }
        if (turned < .4f || Won) Rings(V(5.4f, 6.4f, -17.1f), 3.4f, t, new Color(1, .75f, .4f, 0) * .8f, .022f); var calm = Posture.Stands with { ArmL = new(-.25f, .10f, .55f, .9f), ArmR = new(-.25f, .10f, .55f, .9f), Spine = new(0, 0, .3f * MathF.Sin(t * .9f), .22f) }; var yields = Posture.Stands with { ArmL = new(1.7f, .5f, 1.35f, 0), ArmR = new(1.7f, .5f, 1.35f, 0), Spine = new(-.10f, 0, .3f * MathF.Sin(t * 2.4f), .15f), LegL = new(-.25f, .2f, 0) }; officer.Take(calm.To(Won ? yields : Posture.Speaks with { ArmR = new(1.35f, .1f, .15f, 0), Spine = new(.12f, .1f, 0, .28f) }, Ease(turned, .3f, .9f))); officer.Rotation = new(0, turned > 0 && !Won ? .5f : 0, 0);
    }
    /// <summary>What becomes of the ships: their lights go out one after the other and they drift apart, or they open fire.</summary>
    void Outcome(float s)
    {
        float u = War.Ride(s / (Last - Fleets), .1f); Outside(Off(-60 + 40 * u, 40, 330 - 30 * u), Off(0, 8, -120), 46, .02f, Won ? 0 : .35f); P.Shine(V(-.35f, .75f, .60f), new Color(2.3f, 2.15f, 1.95f), new Color(.16f, .18f, .22f)); for (int i = 0; i < 9; i++)
        {
            bool big = i % 3 == 1; var at = Off(-330 + 82 * i, -20 + 48 * (i % 3), -60 - 95 * (i % 4)); float dark = .3f + .22f * i, off = Won ? Ease(s, dark, dark + .12f) : 0; float lit = Won ? s < dark ? 1 : (int)(s * 31 + i) % 4 == 0 && s < dark + .5f ? .6f : .04f : 1, drift = off * (s - dark); var way = V(MathF.Sin(.35f + drift * .16f * (i % 2 * 2 - 1)), -.05f * drift, MathF.Cos(.35f)).Normalized(); P.Ship(big ? ShipKind.Dreadnought : ShipKind.Destroyer, at + V(0, -5 * drift, 0), way, V(.10f * drift * (i % 2 * 2 - 1), 1, 0).Normalized(), big ? 260 : 130, Theirs, Won ? .5f * (1 - off) : .7f, lit, i * .11f);
            if (!Won) for (int k = 0; k < 9; k++) { float when = .3f + 2.9f * War.Roll(i * 9 + k, 71), d = s - when; if (d is < 0 or > .22f) continue; var from = at + V(0, 6, 30); P.Glow(Fleet.Glow.Beam, from, from + V((War.Roll(i * 9 + k, 72) - .5f) * 260, 60 * (War.Roll(i * 9 + k, 73) - .4f), 460), 2.6f, new Color(1, .35f, .2f, 0) * 1.9f); P.Spot(from, 40, new Color(1, .6f, .35f, 0) * (1 - d / .22f)); }
        }
        for (int i = 0; i < 3; i++) P.Ship(ShipKind.Torchship, Off(-104 + 94 * i, 2 + 5 * i, 172 - 22 * i - 7 * s), V(.12f, 0, -1).Normalized(), Vector3.Up, 62, Ours, .8f, 1, i * .3f); if (!Won) foreach (var (at, when) in new[] { (Off(-104, 2, 163), 1.3f), (Off(84, 12, 113), 2.1f) }) if (s > when) { P.Glow(Fleet.Glow.Blast, at, at, 46, new Color(1, .6f, .3f, 1), Math.Min(.98f, (s - when) / 1.1f), when); P.Spot(at, 90, new Color(1, .6f, .3f, 0) * (1.5f * MathF.Exp(-(s - when) * 6))); }
    }
    public override Color Veil { get { float t = P.T, dark = Ease(t, .5f, 0); foreach (float cut in new[] { Below, Answer, Fleets, Last }) dark = Math.Max(dark, Ease(t, cut - .10f, cut) * Ease(t, cut + .16f, cut)); return Colors.Black.Alpha(dark); } }
}
