using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// A Triumph in a capital that has just been taken: the avenue under red petals, four white horses, the victor in a chariot, the legions behind, and at last the laurel on the white stairs.
/// With chains the prisoners walk behind the chariot, with bread the baskets go round. If it goes wrong, somebody on a roof has waited for it, and the petals fall on an empty street.
/// The light, the sky and the towers behind the roofs are those of the real city, the avenue is made for the film.
/// </summary>
public sealed class Triumph(int region, bool well, bool chains, string house, string victor, Paint paint, Color tint, Color charge, Texture2D mark, string told) : Tableau(region)
{
    const float Pace = 1.55f, Start = 34, Near = 4.4f, Crowd = 8.6f, Stairs = 12.6f, Shot = 8.2f, Flight = 9.0f, Empty = 12.6f, Rows = 5, Side = 9.2f, Foot = -92, Top = 5.4f, Late = 39, Turn = 2.6f; float now;
    Actor hero = null!, white = null!; Node3D car = null!; Node3D[] wheels = []; readonly Horse[] team = new Horse[4]; MeshInstance3D laurel = null!; OmniLight3D lit = null!; readonly List<Actor> walkers = []; readonly List<Node3D> loaves = []; readonly List<MeshInstance3D> links = [], reins = []; readonly List<(MeshInstance3D Sign, Vector3 At)> signs = [];
    public override (Paint?, Paint?) Sides => (paint, null); public override float Length => well ? 17.6f : 16.6f; protected override CityLook Look => CityLook.Of(Region) with { Hour = 9.4f, SunAz = 128, SunHigh = 46, Drift = Drift.Petals, Mist = 0, Clouds = Math.Min(.45f, CityLook.Of(Region).Clouds), Sight = Math.Max(5000, CityLook.Of(Region).Sight) };
    public override IReadOnlyList<Cue> Cues => FilmSound.Triumph(well, chains); public override string Mood => "triumph";
    CityPlan? plan; public override bool Ready() => (plan = CityStage.Drawn(Region)) != null & base.Ready(); public override FilmWarm.Kind Made => FilmWarm.Kind.Open;

    public override (string, string) Words(float t)
    {
        string city = Lore.InText(Region); if (!well && t >= Shot) return ("The Triumph", t < Empty ? "Somebody on a roof has waited for this day." : told);
        return t < Near ? ("The Triumph", $"House {house} rides through {city} behind four white horses.") : t < Crowd ? (victor, "Red petals, because blood was shed for this day.") : t < Stairs ? ("The Triumph", chains ? "Those who lost the city walk behind the chariot in chains." : "There is bread on every corner, and nobody asks who pays for it.") : t < Stairs + Turn ? (victor, $"The laurel, on the white stairs {Lore.Where(Region)}.") : ("The Triumph", "The legions come up the avenue, and the whole city cheers.");
    }
    /// <summary>Who stands where: highColors near the palace, and the low ones at the far end of the avenue.</summary>
    Dressed Somebody(Zone zone, int n)
    {
        string[] all = zone switch { Zone.High => ["Gold", "Silver", "Gold", "Copper", "Violet", "White"], Zone.Low => ["Red", "Brown", "Red", "Orange", "Child", "Red"], _ => ["Copper", "Yellow", "Green", "Blue", "Orange", "Pink", "Violet", "Brown", "Child", "Red"] }; return Wardrobe.Of(all[(int)(War.Roll(n, 11) * all.Length)], zone, n, Region);
    }
    /// <summary>What lines the avenue on this world: houses with the distance to the next one, trees, and what stands at its end with its distance and size.</summary>
    static (string[] Houses, float Step, string Tree, string End, float Away, float Size, string Paving) Avenue(World w) => w switch
    {
        World.Luna => (["block_c", "old_block", "block_a"], 50, "cypress", "senate", 175, 1, "marble"), World.Earth => (["old_block", "block_e", "old_block"], 54, "tree_b", "opera", 100, 1.15f, "paving"), World.Venus => (["block_b", "villa_c", "block_f"], 46, "palm", "palace_a", 78, 1.7f, "tiles"),
        World.Mercury => (["block_d", "block_c", "block_f"], 46, "palm", "palace_b", 78, 1.6f, "paving"), World.Jupiter => (["block_f", "block_b", "market_hall"], 52, "pine", "dome", 80, 1.5f, "paving"), World.Saturn => (["block_d", "block_a", "block_e"], 48, "cypress", "palace_b", 78, 1.6f, "paving"), _ => (["block_a", "block_c", "block_e"], 48, "tree_a", "agea_citadel", 330, .62f, "marble"),
    };

    protected override void Build()
    {
        P.Livery(tint, charge, mark); P.Life.Flakes = 14; CityParts.Look("drift").SetShaderParameter("dust_tint", new Color("b3121c")); var (houses, step, tree, last, away, size, paving) = Avenue(Lore.Regions[Region].World); var look = CityLook.Of(Region); var rng = new Random(Region * 7 + 3);
        var m = new CityMesh { Mark = new(.92f, .25f, 0, 0) }; const float far = 210; m.Quad(V(Side - 1.4f, 0, far), V(-Side + 1.4f, 0, far), V(-Side + 1.4f, 0, Foot), V(Side - 1.4f, 0, Foot), paving); foreach (int e in new[] { -1, 1 })
        {
            float a = e * (Side - 1.4f), b = e * 24, c = e * 420; void Flat(float x0, float x1, float y, string s) { var (l, r) = (Math.Min(x0, x1), Math.Max(x0, x1)); m.Quad(V(r, y, far), V(l, y, far), V(l, y, -300), V(r, y, -300), s); } Flat(a, b, .16f, "ashlar"); Flat(b, c, .10f, "paving"); m.Bar(V(a, .08f, far), V(a, .08f, Foot), .5f, .24f, "marble"); m.Mark = new(1, .1f, 0, 0); m.Bar(V(e * 7.2f, .012f, far), V(e * 7.2f, .012f, Foot), .22f, .02f, "gold"); m.Mark = new(.92f, .25f, 0, 0);
            for (float z = far - 12; z > Foot + 6; z -= 14) P.Put(tree, V(e * 18.2f, .16f, z), z, .9f + .2f * rng.NextSingle(), look.Green); for (float z = far - 5; z > Foot; z -= 21) { P.Put("flag_pole", V(e * 8.4f, .1f, z), e > 0 ? MathF.PI / 2 : -MathF.PI / 2, .92f); }
            int n = 0; for (float z = far - 10; z > Foot - 60; z -= step, n++) { string h = houses[n % houses.Length]; var box = CityParts.Get(h).Near.GetAabb(); float deep = e > 0 ? box.Size.X / 2 : box.Size.X / 2; float x = e * (25.5f + Math.Max(deep, box.Size.Z / 2)); P.Put(h, V(x, .1f, z), e > 0 ? -MathF.PI / 2 : MathF.PI / 2, 1, look.HighWalls[n % look.HighWalls.Length]); if (z < 150) foreach (float o in new[] { -.24f, .24f }) P.Put("banner_long", V(e * (25.0f + Math.Max(deep, box.Size.Z / 2) - box.Size.Z / 2 - .35f), 25.5f, z + o * step), e > 0 ? -MathF.PI / 2 : MathF.PI / 2, .72f); }
        }
        // The white stairs, two lions, two obelisks, and the palace behind them.
        const int steps = 15; for (int i = 0; i < steps; i++) m.Box(V(0, (i + .5f) * Top / steps, Foot - 20 - i * .275f), new(34, Top / steps, 40 - i * .55f), Vector2.Down, "marble", "marble"); foreach (int e in new[] { -1, 1 }) { P.Put("stone_lion", V(e * 20.5f, .16f, Foot - 1), e * -.12f, .9f, new("e9e2d2")); P.Put("obelisk", V(e * 27, .16f, Foot - 14), 0, 1, new("efe9da")); for (int i = 0; i < 3; i++) P.Put("standard", V(e * (7 + 4 * i), Top, Foot - 8.5f), 0, .95f); }
        m.Box(V(0, Top + .40f, Foot - 6.27f), new(2.4f, .80f, 1.0f), Vector2.Down, "marble", "marble");   // the block for the White, so that the hands come from above and hide no face
        P.Put(last, V(0, last == "agea_citadel" ? .1f : 2, Foot - 24 - away * size), 0, size, new("f0e9db")); P.Build(m);
        // The towers of the real city, turned so that its own main street runs along the avenue.
        if (plan is { } p) foreach (var (name, list) in p.Things) { if (P.Low && list.Count < 6 || CityParts.Get(name) is not { } piece) continue; float tall = piece.Near.GetAabb().Size.Y; foreach (var t in list) if (tall * t.Scale.Y is > 70 and < 1500 && t.Lean == null) { var d = new Vector2(t.At.X, t.At.Z) - p.Centre; float x = d.Dot(p.Right), z = -d.Dot(p.Ahead) - 260; if (Math.Abs(x) < 95 + t.Scale.X * 20 || z > 330 || name == last || name.Contains("citadel") || name.StartsWith("sword")) continue; P.Things.TryAdd(name, []); P.Things[name].Add(t with { At = V(x, 0, z), Yaw = 0 }); } }

        // ---------------------------------------------------------------- the people of the city, in rows on both sides
        var here = new List<(string, Vector3, float, Color, Stance)>(); int count = P.Low ? 3 : (int)Rows, q = 0; for (float z = 120; z > Foot + 3; z -= P.Low ? 1.35f : .92f) foreach (int e in new[] { -1, 1 }) for (int row = 0; row < count; row++)
        {
            q++; if (War.Roll(q, 1) < .10f) continue; float x = e * (Side + .9f + row * 1.02f + .3f * War.Roll(q, 2)); bool high = z < Foot + 45, low = z > 40; var zone = high ? Zone.High : low ? Zone.Low : Zone.Middle; var (who, dress) = Somebody(zone, q * 7 + e); float dice = War.Roll(q, 3);
            here.Add((who, V(x, .16f, z + .5f * War.Roll(q, 4)), (e > 0 ? -MathF.PI / 2 : MathF.PI / 2) + .7f * (War.Roll(q, 5) - .5f), dress, dice < .66f ? Stance.Cheers : dice < .82f ? Stance.Talks : Stance.Waits));
        }
        foreach (var g in here.GroupBy(w => w.Item1)) P.Life.Stand(g.Key, [.. g.Select(w => (w.Item2, w.Item3, w.Item4, w.Item5))], CityLife.Part.People);
        var watch = new List<(string, Vector3, float, Color, Stance)>(); for (float z = 118; z > Foot; z -= 5.2f) foreach (int e in new[] { -1, 1 }) watch.Add(("trooper", V(e * (Side - .55f), .1f, z + e), e > 0 ? MathF.PI / 2 : -MathF.PI / 2, new("3a3c42"), Stance.Guards)); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 7; i++) watch.Add((i % 2 == 0 ? "palace_guard" : "giant_black", V(e * (6.2f + i * 1.5f), Top, Foot - 7.4f), 0, new("4a2a5a"), Stance.Guards)); P.Stand(watch);
        if (!well)
        {
            // The same people a moment later, running for the side streets.
            var r = new Random(9); for (int k = 0; k < 10; k++) { int e = k % 2 * 2 - 1; float z0 = 70 - k * 15, z1 = z0 + (r.NextSingle() - .5f) * 50; int path = P.Life.Path([V(e * 3, .12f, z0), V(e * 9, .17f, (z0 + z1) / 2), V(e * 15.5f, .17f, z1), V(e * 15.5f, .17f, z1 - 40), V(e * 11, .17f, z0 - 48), V(e * 3, .12f, z0 - 22)]); foreach (var g in Enumerable.Range(0, P.Low ? 10 : 22).Select(i => (i, Who: Somebody(k < 5 ? Zone.Low : Zone.Middle, i * 13 + k))).GroupBy(q => q.Who.Figure)) P.Life.Move(g.Key, path, [.. g.Select(q => new Mover(r.NextSingle(), 3.6f + 1.6f * r.NextSingle(), q.Who.Paint, (r.NextSingle() - .5f) * 3))], CityLife.Part.Traffic, 300); }
            P.Life.Stand("red_man", [.. Enumerable.Range(0, 9).Select(i => (V((i % 2 * 2 - 1) * (10.5f + 3 * War.Roll(i, 8)), .16f, 50 - i * 13.5f), i * 1.3f, new Color("7a4a34"), Stance.Kneels))], CityLife.Part.Traffic);
        }
        // ---------------------------------------------------------------- the train of the victor
        int road = P.Life.Path([V(0, .02f, 330), V(0, .02f, Foot + 6), V(600, .02f, Foot + 6), V(600, .02f, 330)]); float round = P.Life.Length(road); void Troop(string figure, float behind, int rows, int files, float gap, float step0, Color color, Stance s = Stance.Marches) { List<Mover> l = []; for (int i = 0; i < rows; i++) for (int k = 0; k < files; k++) l.Add(new((330 - Start - behind - i * step0) / round, Pace, color, (k - (files - 1) / 2f) * gap, Stance: s)); P.Life.Move(figure, road, l, well ? CityLife.Part.Always : CityLife.Part.People, 420); }
        Troop("gold_officer", -17.5f, 2, 4, 1.7f, 1.8f, tint.Darkened(.35f)); int after = chains ? 11 : 5; Troop("gold_knight_helm", after, 3, 8, 1.35f, 1.7f, Props.Plate(paint)); Troop("trooper", after + 8, P.Low ? 14 : 34, 9, 1.15f, 1.35f, new("3a3c42")); Troop("giant_helm", after + 58, P.Low ? 4 : 9, 6, 1.9f, 2.1f, new("3a3c42")); Troop("trooper_f", after + 82, P.Low ? 6 : 24, 9, 1.15f, 1.35f, new("3a3c42"));
        for (int k = 0; k < 12; k++) if (k != 1 /* no cloth behind the head of the victor */) signs.Add((P.Add(new MeshInstance3D { Mesh = CityParts.Get("standard").Near, CastShadow = P.Low ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On }), V((k % 3 - 1) * 5.6f, 0, after + 6.2f + k / 3 * 16)));
        var chain = new BoxMesh { Size = new(.022f, .022f, 1) }; if (chains) for (int i = 0; i < 9; i++) { var w = P.Play(i % 3 == 1 ? "gold_officer_f" : i % 3 == 0 ? "gold_officer" : "gold_lord", new Color("5a544c").Darkened(.1f * (i % 3)), .1f * i); walkers.Add(w); links.Add(P.Add(new MeshInstance3D { Mesh = Props.Chain(i < 3 ? 2.4f : 1.1f), MaterialOverride = Props.Metal("6c6f76", .4f) })); }
        var (body, round0) = Props.Chariot(); (car, wheels) = (P.Add(body), round0); for (int i = 0; i < 4; i++) P.Add(team[i] = new Horse(charge, i * .27f)); for (int i = 0; i < 8; i++) reins.Add(P.Add(new MeshInstance3D { Mesh = chain, MaterialOverride = Props.Plain("3a1210", .45f) })); hero = P.Play(Props.Woman(victor) ? "gold_knight_f" : "gold_knight", Props.Plate(paint), .37f); white = P.Play("white_f", new("c9c5ba"), .22f); P.Add(laurel = Props.Laurel()); lit = P.Lamp(default, new("ffe9c8"), 0, 5.5f); lit.LightCullMask &= ~Horse.Layer;   // it hangs right above the horses, and would burn a white spot on their backs
        if (!chains) foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float z = 22 - i * 9; P.Put("bench_seat", V(e * (Side - .2f), .16f, z), e * MathF.PI / 2, 1.3f, new("8a6238")); P.Life.Stand(i % 2 == 0 ? "brown_f" : "brown_m", [(V(e * (Side - .9f), .12f, z + .5f), e * MathF.PI / 2, new("8a7358"), Stance.Carries)], CityLife.Part.People); var bread = P.Add(Props.Bread()); bread.Position = V(e * (Side - .47f), 1.16f, z + .5f); loaves.Add(bread); }
    }

    public override void Show(float t) { base.Show(t); foreach (var h in team) h.Light(); }
    protected override Air Weather => default; float Car(float t) => Start - Pace * (well || t < Shot ? t : Shot + .5f * (1 - MathF.Exp(-(t - Shot) * 2)));
    protected override void Play(float t)
    {
        now = t; bool panic = !well && t > Flight, stairs = well && t >= Stairs; if (stairs) P.T = t + Late; (P.Life.Crowds, P.Life.Traffic) = panic ? (0, t > Empty ? 0 : 1) : (1, 0); float z = Car(P.T), step = well || t < Shot ? t * Pace : (Start - z), fear = well ? 0 : Ease(t, Shot + .1f, Shot + .5f) * Ease(t, Shot + 3.4f, Shot + 2.6f);
        car.Position = V(0, .02f * MathF.Sin(t * 5), z); car.Rotation = new(0, MathF.PI, 0); foreach (var w in wheels) w.Rotation = new(step / .62f, 0, 0); for (int i = 0; i < 4; i++) { team[i].Position = V((i - 1.5f) * 1.12f, 0, z - 3.5f - .03f * (i % 2)); team[i].Rotation = new(0, MathF.PI + (i - 1.5f) * -.03f, 0); team[i].Walk(step / Horse.Stride + i switch { 0 => .06f, 1 => .55f, 2 => 0, _ => .47f }, 1, fear * (i % 2 == 0 ? 1 : .55f)); }
        foreach (var b in loaves) b.Visible = !panic; foreach (var (sign, at) in signs) { sign.Position = at + V(0, .55f + .04f * MathF.Sin(P.T * 5.2f + at.X + at.Z), Start - Pace * (panic ? Flight : P.T)); sign.Rotation = new(0, MathF.PI, 0); if (panic) { sign.Position = sign.Position with { Y = .12f }; sign.Rotation = new(-MathF.PI / 2, at.X + at.Z, 0); } }
        signs[0].Sign.Visible = panic || t >= Near;   // the first camera comes down right past this one, and its golden tip would fill the picture with the glare of the sun
        for (int i = 0; i < walkers.Count; i++) { var w = walkers[i]; w.Position = V((i % 3 - 1) * 1.7f, 0, z + 3.6f + i / 3 * 1.7f); w.Rotation = new(0, MathF.PI, 0); w.Take(Posture.Walks(step / 1.35f + i * .31f, .26f, Posture.Stands with { ArmL = new(.50f, -.02f, .55f, .62f), ArmR = new(.50f, -.02f, .55f, .62f), Spine = new(.12f, 0, .15f * (i % 3 - 1), .42f) })); var from = (w.Left + w.Right) / 2; var to = i < 3 ? V((i % 3 - 1) * .5f, .76f, z + .8f) : walkers[i - 3].Position + V(0, .95f, .18f); links[i].LookAtFromPosition((from + to) / 2, to); links[i].Scale = new(1, 1, from.DistanceTo(to) / (i < 3 ? 2.4f : 1.1f)); }
        hero.Visible = !panic || t < Empty; white.Visible = laurel.Visible = stairs; hero.Position = V(0, .80f, z + .05f); hero.Rotation = new(0, MathF.PI, 0);
        var drives = Posture.Drives with { ArmR = Posture.Hails.ArmR with { X = 2.35f + .12f * MathF.Sin(t * 1.9f) }, Spine = new(.02f, .10f * MathF.Sin(t * .8f), .35f * MathF.Sin(t * .8f), -.06f) }; hero.Take(well || t < Shot ? drives : drives.To(Posture.Kneels with { ArmL = new(1.5f, .2f, 1.6f, .3f) }, Ease(t, Shot + .10f, Shot + .5f)));
        for (int i = 0; i < 8; i++) { reins[i].Visible = hero.Visible && !stairs && fear < .5f; var from = team[i / 2].Ring(i % 2 * 2 - 1); var to = hero.Left; reins[i].LookAtFromPosition((from + to) / 2, to); reins[i].Scale = new(.5f, .5f, from.DistanceTo(to)); }
        // The broadcaster has brought a lamp of his own for the face of the victor.
        lit.Position = stairs ? V(1.6f, Top + 2.1f, Foot - 3.2f) : V(1.1f, 3.3f, z - 2.7f); lit.LightEnergy = hero.Visible && fear < .5f ? (Pageant.Simple ? 1.1f : 2.2f) : 0;
        if (stairs) { Crown(t); return; } if (panic) { Panic(t, z); return; }
        if (t < Near) { float u = War.Ride(t / Near, .1f); P.Film(War.Bow(V(-7.2f, 12.5f, Start + 25), V(-5.6f, 8.0f, Start + 17), V(-3.3f, 4.3f, z + 11.5f), u), War.Bow(V(.5f, 5, -20), V(.5f, 3.0f, -8), V(.4f, 2.0f, z - 12), u), 44); P.Focus(0, 0); }
        else if (!well || t < Crowd) { float u = War.Ride((t - Near) / (Crowd - Near), .1f), kick = !well && t > Shot ? 1.4f * MathF.Exp(-(t - Shot) * 5) : 0; P.Film(V(-.10f + .22f * u, 1.25f + 1.05f * u, z - 13.4f + 2.4f * u), V(-1.0f + .75f * u, 2.05f + .15f * u, z), 25 - 2 * u, 0, .10f + kick); P.Focus(0, 26); }
        else { float u = War.Ride((t - Crowd) / (Stairs - Crowd), .1f); // Beside the road and ahead of those who walk, never behind them: the bowed faces, and on the other side the bread before the coming horses.
            if (chains) { P.Film(V(6.2f - 1.0f * u, 1.62f, z - 1.9f + 1.5f * u), V(-.5f, 1.30f, z + 4.7f), 36); P.Focus(0, 22); } else { P.Film(V(-6.6f - .3f * u, 1.85f, -1.3f + 1.1f * u), V(-5.0f, 1.55f, 12), 40); P.Focus(0, 40); } }
        if (!well && t > Shot) { var from = V(28, 33, z - 34); var to = V(1.5f, .4f, z - 1.2f); float d = t - Shot; if (d < .18f) P.Glow(Fleet.Glow.Beam, from, to, .16f, new Color(1, .16f, .08f, 0) * 3); P.Glow(Fleet.Glow.Blast, to, to, 2.4f, new Color(1, .55f, .25f, 1), Math.Min(.98f, d / .8f), 3); P.Spot(to, 7, new Color(1, .6f, .3f, 0) * (1.6f * MathF.Exp(-d * 6))); }
    }
    void Crown(float t)
    {
        float s = t - Stairs, on = Ease(s, .5f, 1.6f), up = Ease(s, 2.4f, 3.1f); float y = Top, z = Foot - 5.4f; hero.Position = V(0, y, z); hero.Rotation = default; bool last = s >= Turn; white.Position = last ? V(1.45f, y, z - .30f) : V(0, y + .80f, z - .42f); white.Rotation = default; hero.Take((Posture.Stands with { Spine = new(.02f, 0, 0, .16f) }).To(Posture.Hails with { ArmR = new(2.85f, .22f, .10f, 0), Spine = new(-.04f, 0, 0, -.10f) }, up));
        // The laurel comes down from above the head, and the hands stay at it until it lies on the brow.
        var brow = hero.Brow; laurel.Transform = new Transform3D(brow.Basis, brow.Origin + V(0, .30f, -.10f)).InterpolateWith(brow, on); var held = laurel.Position; white.Take(white.Reach(Posture.Stands with { Spine = new(.04f + .08f * on, 0, 0, .16f + .12f * on) }, held + V(.12f, 0, -.06f), held + V(-.12f, 0, -.06f)).To(Posture.Stands with { ArmL = new(.35f, .1f, 1.2f, .5f), ArmR = new(.35f, .1f, 1.2f, .5f) }, last ? 1 : Ease(s, 1.8f, 2.5f)));
        if (!last) { float u = War.Ride(s / Turn, .1f); P.Film(V(1.25f - .35f * u, y + 1.58f, z + 3.1f - .75f * u), V(.0f, y + 1.62f, z), 36); P.Focus(0, 12); }
        else { float u = War.Ride((s - Turn) / 2.4f, .1f); P.Film(War.Bow(V(-1.3f, y + 1.9f, z - 3.4f), V(-1.6f, y + 2.4f, z - 4.6f), V(-2.1f, y + 3.4f, z - 6.2f), u), V(0, y + 1.0f - .3f * u, z + 14), 48); P.Focus(0, 0); }
    }
    void Panic(float t, float z)
    {
        float s = t - Flight; if (t < Empty) { float u = War.Ride(s / (Empty - Flight), .1f); P.Film(V(-6.8f + .8f * u, 4.3f, z - 15.5f + 2 * u), V(1.0f, 1.55f, z + 1), 42, .03f, .5f * MathF.Exp(-s * .8f) + .12f); P.Focus(0, 0); }
        else { float u = War.Ride((t - Empty) / (Length - Empty), .1f); P.Film(War.Bow(V(3, 3.4f, z + 17), V(4, 6.5f, z + 22), V(5, 11, z + 28), u), V(0, 1.5f, z - 14 - 8 * u), 46); P.Focus(0, 0); }
        // Smoke where the shot went in, and behind it further down the street.
        foreach (var (at, wide, seed) in new[] { (V(1.5f, .4f, z - 1.2f), 2.2f, 0), (V(-7, .4f, z - 26), 3.4f, 5), (V(12, .4f, z - 48), 4.6f, 9), (V(-13, .4f, z + 14), 2.6f, 13) }) for (int i = 0; i < (P.Low ? 5 : 11); i++) { float g = (t * .16f + i / 11f + seed * .13f) % 1; var p = at + V(.9f * g * wide + MathF.Sin(i * 2.1f) * .3f, g * wide * 3.4f, MathF.Cos(i * 1.7f) * .3f); P.Glow(Fleet.Glow.Smoke, p, p, wide * (.5f + 1.1f * g), new Color(.25f, .235f, .225f, .56f * Math.Min(1, g * 7) * (1 - g)), .2f + .6f * g, i + seed); }
        foreach (var (at, wide) in new[] { (V(1.5f, .1f, z - 1.2f), .8f), (V(-7, .1f, z - 26), 1.4f), (V(12, .1f, z - 48), 1.8f) }) for (int j = 0; j < 7; j++) { float g = (t * 1.15f + j * .143f + wide) % 1; var p = at + V(wide * .32f * MathF.Sin(j * 2.4f) * (1 - g), wide * (.15f + 1.5f * g), wide * .32f * MathF.Cos(j * 2.4f) * (1 - g)); P.Glow(Fleet.Glow.Blast, p, p, wide * (.75f - .35f * g), new Color(1, .5f, .2f, .5f), .18f + .42f * g, j * 3.1f + wide); }
    }
    public override void End() { CityParts.Look("drift").SetShaderParameter("dust_tint", Colors.Black); base.End(); }
    public override Color Veil
    {
        get { float t = now, dark = Ease(t, .6f, 0); foreach (float cut in well ? [Near, Crowd, Stairs, Stairs + Turn] : new[] { Near, Flight, Empty }) dark = Math.Max(dark, Ease(t, cut - .10f, cut) * Ease(t, cut + .14f, cut)); return Colors.Black.Alpha(.9f * dark); }
    }
}
