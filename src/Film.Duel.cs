using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>One of the two in a duel: the name, the House, and its colors.</summary>
public sealed record Fighter(string Name, string House, Paint Paint, Color Tint) { public string First => Name.Split(' ')[0]; }

/// <summary>
/// A duel in the Bleeding Place, round by round, as the rules have fought it (Duels.Story). Every round shows the stances of both, three quick exchanges, and the one that counted.
/// In Bind the razor is a whip. What happens at the very end is only hinted at.
/// </summary>
public sealed class DuelFilm(Fighter a, Fighter b, Duels.Story story) : Tableau(0)
{
    const float Intro = 3.0f, Round = 5.1f, Last = 5.0f, Hit = 3.3f, Ring = 7; static readonly float[] clashes = [1.45f, 2.05f, 2.62f];
    int Rounds => story.Won.Length; bool FirstWins => story.Won.Count(c => c == '1') > Rounds / 2; Fighter Winner => FirstWins ? a : b; Fighter Loser => FirstWins ? b : a; readonly Actor[] two = new Actor[2]; float shake; static readonly Color Edges = new("bcd4ff");
    public override float Length => Intro + Round * Rounds + Last; public override int Where => -1; protected override CityLook Look => Hall("343039", "ffcf94");
    public override IReadOnlyList<Cue> Cues => FilmSound.Duel(story, Intro, Round, clashes, Glad); public override string Mood => "duel";
    static readonly string[] count = ["The first round", "The second round", "The third round"];

    public override (string, string) Words(float t)
    {
        if (t < Intro) return ("The Bleeding Place", $"{a.First} of House {a.House} has called out {b.First} of House {b.House}.");
        if (At(t) is var (i, s) && i < Rounds) { bool first = story.First(i); var (w, l) = first ? (a, b) : (b, a); char x = first ? story.Challenger[i] : story.Defender[i], y = first ? story.Defender[i] : story.Challenger[i]; return (count[i], s < Hit + .15f ? $"{a.First} fights {How(story.Challenger[i])}, and {b.First} fights {How(story.Defender[i])}." : Duels.Round(w.First, x, l.First, y)); }
        return story.End switch { "death" => (Winner.Name, $"{Loser.First} will not leave this circle."), "mercy" => (Winner.Name, $"{Winner.First} spares {Loser.First}. The crowd does not know whether to cheer."), _ => (Winner.Name, $"{Loser.First} yields, and the crowd remembers how to breathe.") };
    }
    static string How(char s) => s switch { Duels.High => "high", Duels.Low => "low", _ => "with the whip" };
    (int Round, float Age) At(float t) { int i = Math.Clamp((int)((t - Intro) / Round), 0, Rounds); return (i, t - Intro - i * Round); }

    protected override void Build()
    {
        P.Livery(new("3b1a3f"), Colors.White, MapArt.Plain(Colors.Black.Alpha(0))); var m = new CityMesh { Mark = new(1, .15f, 0, 0) }; const int n = 48; static Vector3 On(int i, float r, float y) { float g = i * MathF.Tau / n; return V(MathF.Cos(g) * r, y, MathF.Sin(g) * r); }
        for (int i = 0; i < n; i++)
        {
            // The white circle with its golden edge, the dark floor around it, three broad steps for the crowd, and behind the pillars a wall.
            void Band(float r0, float r1, float y, string s) => m.Quad(On(i, r1, y), On(i + 1, r1, y), On(i + 1, r0, y), On(i, r0, y), s); void Rise(float r, float y0, float y1, string s) => m.Quad(On(i + 1, r, y0), On(i, r, y0), On(i, r, y1), On(i + 1, r, y1), s); void Drop(float r, float y0, float y1, string s) => m.Quad(On(i, r, y0), On(i + 1, r, y0), On(i + 1, r, y1), On(i, r, y1), s);
            m.Quad(On(i, Ring - .5f, .14f), On(i + 1, Ring - .5f, .14f), V(0, .14f, 0), V(0, .14f, 0), "marble"); Band(Ring - .5f, Ring - .25f, .14f, "gold"); Band(Ring - .25f, Ring, .14f, "marble"); Drop(Ring, 0, .14f, "gold"); m.Mark = new(.30f, .15f, 0, 0); Band(Ring, 9.4f, 0, "tiles"); m.Mark = new(.55f, .15f, 0, 0);
            for (int k = 0; k < 4; k++) { float r = 9.4f + k * 1.55f; Rise(r, k * .42f, (k + 1) * .42f, "marble"); Band(r, r + (k == 3 ? 7.5f : 1.55f), (k + 1) * .42f, "marble"); } Rise(20.5f, 0, 15, "ashlar"); Rise(17.2f, 12.4f, 14.4f, "marble"); Band(17.2f, 20.6f, 14.4f, "marble");
            m.Mark = new(.8f, .1f, 0, 0); if (i % 2 == 0) { var c = On(i, 18, 1.68f); m.Bar(c, c + V(0, 10.9f, 0), 1.1f, 1.1f, "marble"); m.Bar(c + V(0, .3f, 0), c + V(0, .7f, 0), 1.5f, 1.5f, "gold"); m.Bar(c + V(0, 10.3f, 0), c + V(0, 10.7f, 0), 1.5f, 1.5f, "gold"); m.Mark = new(1, 0, 1, 0); var l = On(i + 1, 20.2f, 5.2f); m.Bar(l, l + V(0, 1.2f, 0), .35f, .35f, "lamp"); m.Mark = new(1, .15f, 0, 0); if (i % 8 == 0) P.Put("banner_long", On(i + 1, 17.6f, 12.8f), -(i + 1) * MathF.Tau / n - MathF.PI / 2, .42f); }
        }
        P.Build(m); var still = new List<(string, Vector3, float, Color, Stance)>(); var loud = new List<(string, Vector3, float, Color, Stance)>(); int people = P.Low ? 130 : 300; for (int i = 0; i < people; i++)
        {
            int row = i % 4; float g = (i / 4 + .5f * (row % 2) + .3f * (War.Roll(i, 2) - .5f)) / (people / 4) * MathF.Tau, r = 9.4f + row * 1.55f + .75f; var at = V(MathF.Cos(g) * r, (row + 1) * .42f, MathF.Sin(g) * r); bool firsts = MathF.Cos(g - .4f) > 0; var side = firsts ? a : b; float dice = War.Roll(i, 4);
            string who = dice < .36f ? "gold_lord" : dice < .74f ? "gold_lady" : dice < .84f ? "gold_officer" : dice < .92f ? "gold_officer_f" : row == 3 ? "giant_black" : "gold_lord"; var dress = War.Roll(i, 5) < .5f ? side.Tint.Darkened(.55f) : Wardrobe.Plate((int)(War.Roll(i, 6) * 90)).Darkened(.4f); float yaw = MathF.Atan2(-at.X, -at.Z);
            still.Add((who, at, yaw, dress, who.StartsWith("giant") ? Stance.Guards : War.Roll(i, 7) < .3f ? Stance.Talks : Stance.Waits)); loud.Add((who, at, yaw, dress, who.StartsWith("giant") ? Stance.Guards : War.Roll(i, 7) < .8f ? Stance.Cheers : Stance.Waits));
        }
        foreach (var (all, part) in new[] { (still, CityLife.Part.People), (loud, CityLife.Part.Traffic) }) foreach (var g in all.GroupBy(w => w.Item1)) P.Life.Stand(g.Key, [.. g.Select(w => (w.Item2, w.Item3, w.Item4, w.Item5))], part);
        P.Stand([("white_f", V(0, 0, -8.4f), 0, new("c9c5ba"), Stance.Reads), ("white_m", V(1.0f, 0, -8.6f), -.1f, new("bdb7a8"), Stance.Waits)]);
        foreach (var (i, f) in new[] { (0, a), (1, b) }) two[i] = P.Play(Props.Woman(f.Name) ? "gold_officer_f" : "gold_officer", f.Tint.Darkened(.42f), .2f + .55f * i, true);
        float k0 = Pageant.Simple ? .26f : 1; P.Beam(V(2, 17, 2), V(0, 0, 0), new("fff0d8"), 7.5f * k0, 32, 30); P.Beam(V(-12, 10, -9), V(0, 1, 0), new("9db8ff"), 4 * k0, 34, 26); P.Lamp(V(0, 5, 0), new("ffd9b0"), .6f * k0, 16);
    }

    // ------------------------------------------------------------ how they move

    static Posture Guard(char s) => s switch
    {
        Duels.High => new(new(.42f, .32f, 0), new(-.38f, .38f, .45f), new(1.05f, .12f, .65f, .25f), new(2.55f, .28f, .95f, 0), new(.06f, -.30f, .26f, 0), .055f, new(-.55f, 0)),
        Duels.Low => new(new(.95f, 1.20f, 0), new(-.25f, 1.15f, .75f), new(.75f, .45f, .55f, .1f), new(.15f, .75f, .35f, -.2f), new(.38f, -.35f, .30f, -.34f), .20f, new(.45f, -.35f)),
        _ => new(new(.20f, .18f, 0), new(-.22f, .22f, .2f), new(.65f, .35f, .85f, .3f), new(.35f, 1.05f, .35f, 0), new(-.02f, -.35f, .32f, 0), .025f, new(.2f, 0)),
    };
    static Posture Strike(char s) => s switch
    {
        Duels.High => new(new(.95f, .95f, 0), new(-.62f, .22f, .75f), new(-.35f, .45f, .4f, 0), new(1.18f, -.05f, .10f, .10f), new(.38f, .38f, -.30f, -.12f), .165f, new(.05f, 0)),
        Duels.Low => new(new(1.15f, 1.35f, 0), new(-.50f, .95f, .85f), new(.10f, .75f, .5f, 0), new(1.02f, -.18f, .08f, .30f), new(.42f, .55f, -.40f, -.30f), .255f, new(.10f, .25f)),
        _ => new(new(.55f, .45f, 0), new(-.45f, .18f, .6f), new(-.20f, .55f, .5f, 0), new(1.55f, .02f, .06f, .05f), new(.16f, .42f, -.36f, 0), .08f, new(.1f, 0)),
    };
    /// <summary>The blows of the quick exchanges end at the blade that parries them, so they do not go as far as the one that counts.</summary>
    static Posture Cut(char s) => s switch
    {
        Duels.High => Strike(s) with { LegL = new(.72f, .72f, 0), LegR = new(-.50f, .20f, .6f), ArmR = new(1.12f, -.25f, .99f, 0), Spine = new(.20f, .30f, -.25f, -.06f), Drop = .11f, Blade = new(-.06f, -.29f) },
        Duels.Low => Strike(s) with { LegL = new(1.0f, 1.15f, 0), LegR = new(-.42f, .80f, .75f), ArmR = new(.82f, -.16f, .66f, 0), Spine = new(.34f, .40f, -.35f, -.22f), Drop = .20f, Blade = new(0, -.20f) },
        _ => Strike(s),
    };
    /// <summary>How far ahead of whoever strikes the two blades meet.</summary>
    static float Reach(char s) => s switch { Duels.High => 1.40f, Duels.Low => 1.37f, _ => 1.55f };
    static readonly Posture Slips = Guard(Duels.Bind) with { LegL = new(.10f, .40f, 0), LegR = new(-.42f, .50f, .5f), ArmL = new(.30f, .75f, .6f, 0), Spine = new(-.30f, -.30f, .30f, .12f), Drop = .07f }, Parries = new(new(.30f, .45f, 0), new(-.48f, .55f, .5f), new(.30f, .55f, .8f, 0), new(1.10f, .22f, 1.05f, .55f), new(-.12f, -.22f, .16f, 0), .075f, new(.95f, .55f)),
        Beaten = Posture.Kneels with { ArmL = new(.75f, .20f, .30f, .1f), ArmR = new(.15f, .45f, .35f, 0), Spine = new(.36f, .12f, 0, .18f), Blade = new(.9f, .6f) }, Begs = Posture.Kneels with { ArmL = new(1.35f, .12f, .75f, .1f), ArmR = new(-.1f, .4f, .3f, 0), Spine = new(-.10f, 0, 0, -.42f), Blade = new(.9f, .6f) };

    char Holds(int who, int i) => who == 0 ? story.Challenger[i] : story.Defender[i];
    /// <summary>How much of a blow or of a parry there is, d seconds after the blades have met.</summary>
    static float Into(float d) => Ease(d, -.26f, -.02f) * Ease(d, .34f, .06f);
    /// <summary>How somebody stands s seconds into a round: how far from the middle, how far to the side, and the limbs.</summary>
    (float Out, float Side, Posture Pose, float Turn) Moves(int who, int i, float s)
    {
        char own = Holds(who, i), foe = Holds(1 - who, i); bool wins = story.First(i) == (who == 0); var guard = Guard(own); float near = 1.62f, pace = MathF.Sin(s * 4.6f + who) * .05f; var pose = guard with { LegL = guard.LegL + new Vector3(pace, 0, 0), LegR = guard.LegR - new Vector3(pace, 0, 0), Spine = guard.Spine + new Vector4(.02f * MathF.Sin(s * 2.2f + who), 0, 0, 0) }; float gap = Mathf.Lerp(near + .5f, near, Ease(s, .2f, 1.1f)), side = 0, turn = 0;
        for (int k = 0; k < clashes.Length; k++)
        {
            float d = s - clashes[k]; bool attacks = (k + i + who) % 2 == 0; float into = Into(d); if (into <= 0) continue; float wind = Ease(d, -.40f, -.24f) * Ease(d, -.05f, -.20f);
            // Whoever holds a whip has nothing to parry with, and steps back before the blade.
            bool slips = own == Duels.Bind; pose = attacks ? pose.To(guard with { Spine = guard.Spine + new Vector4(-.10f, -.25f, 0, 0) }, wind).To(Cut(own), into) : pose.To(slips ? Slips : Parries, into); gap = Mathf.Lerp(gap, attacks ? .80f : Reach(foe) + (slips ? .05f : -.18f), into); side += (attacks ? .10f : -.08f) * into;
        }
        float f = s - Hit; if (f > (wins && Trips(i) ? -.70f : -.45f))
        {
            float go = Ease(f, -.30f, .02f); if (wins)
            {
                pose = pose.To(guard, Ease(f, -.45f, -.28f)); if (Trips(i) && Caught(f) is > 0 and var pull) { pose = pose with { LegL = pose.LegL.Lerp(new(1.05f, .45f, 0), pull), ArmL = pose.ArmL.Lerp(new(.35f, 1.15f, .4f, 0), pull), Spine = pose.Spine.Lerp(new(-.28f, -.20f, .20f, .30f), pull), Drop = pose.Drop + .05f * pull }; gap -= .22f * pull; } pose = pose.To(Strike(own), go); gap = Mathf.Lerp(gap, own == Duels.High ? .66f : own == Duels.Low ? .74f : 1.45f, go); if (own == Duels.Low) side += .30f * Ease(f, -.28f, -.05f) * Ease(f, .55f, .15f);
                pose = pose.To(Posture.Stands with { ArmR = new(.35f, .35f, .15f, 0), Blade = new(.5f, 0), LegL = new(.22f, .15f, 0), LegR = new(-.22f, .12f, 0), Spine = new(.04f, 0, 0, .12f) }, Ease(f, .55f, 1.15f)); gap = Mathf.Lerp(gap, 1.1f, Ease(f, .5f, 1.1f));
            }
            else { pose = pose.To(Strike(own), go * .8f).To(Posture.Falls, Ease(f, .02f, .22f)).To(Beaten, Ease(f, .30f, .80f)); gap = Mathf.Lerp(Mathf.Lerp(gap, .85f, go), 1.15f, Ease(f, .02f, .6f)); }
        }
        return (gap, side, pose, turn);
    }
    /// <summary>True for a round that the whip loses although it was thrown well: it takes the ankle of whoever fights low, but does not keep it.</summary>
    bool Trips(int i) => Holds(story.First(i) ? 1 : 0, i) == Duels.Bind && Holds(story.First(i) ? 0 : 1, i) == Duels.Low;
    static float Caught(float f) => Ease(f, -.66f, -.56f) * Ease(f, .02f, -.12f);
    /// <summary>The stage direction of a round: which way the line between the two points.</summary>
    static float Line(int i) => .55f + i * 2.05f;
    void Set(int who, float line, float gap, float side, Posture pose, float turn, Vector3 mid)
    {
        var way = V(MathF.Cos(line), 0, MathF.Sin(line)) * (who == 0 ? 1 : -1); var right = V(-way.Z, 0, way.X); two[who].Position = mid - way * gap + right * side + V(0, .14f, 0); two[who].Rotation = new(0, MathF.Atan2(way.X, way.Z) + turn, 0); two[who].Take(pose);
    }

    void Put(int who, int i, float s, float line, Vector3 mid) { var (gap, side, pose, turn) = Moves(who, i, s); Set(who, line, gap, side, pose, turn, mid); }
    /// <summary>Where the blades meet in an exchange, and which way the one points that parries. Way is zero if nothing meets the blow, because the other one holds a whip.</summary>
    (int Hitter, Vector3 At, Vector3 Way) Meet(int k, int i, float line, Vector3 mid)
    {
        int w = (k + i) % 2; Put(w, i, clashes[k], line, mid); Put(1 - w, i, clashes[k], line, mid); var (me, foe) = (two[w], two[1 - w]); var left = foe.Transform.Basis.X; if (!Parried(k, i)) return (w, default, default);
        if (Holds(w, i) == Duels.Bind) return (w, foe.Position + (me.Position - foe.Position).Normalized() * .55f + V(0, 1.30f, 0), (V(0, .9f, 0) + left * .4f).Normalized());
        var at = me.Blade(.62f); var blow = (me.Blade(1) - me.Blade(0)).Normalized(); var way = at.Y < 1.2f ? V(0, -.9f, 0) + left * .3f : V(0, .85f, 0) + left * .5f; return (w, at, (way - blow * way.Dot(blow)).Normalized());
    }
    /// <summary>Puts somebody where he is at this moment. The arm and the blade of a parry go where the blow comes, and the blow that counts goes where it lands, or steel would never touch anything.</summary>
    void Hold(int who, int i, float s, float line, Vector3 mid, (int Hitter, Vector3 At, Vector3 Way) met, float clash, Vector3 wound)
    {
        Put(who, i, s, line, mid); float into = Into(s - clash), last = Ease(s, Hit - .30f, Hit) * Ease(s, Hit + 1, Hit + .5f); if (last > 0 && story.First(i) == (who == 0)) two[who].Aim(wound - two[who].Right, last); if (who == met.Hitter || met.Way == default || into <= 0) return; var me = two[who]; var pose = Moves(who, i, s).Pose; me.Take(pose with { ArmR = pose.ArmR.Lerp(me.Reach(pose, null, met.At - met.Way * .42f).ArmR, into) }); me.Aim(met.Way, into);
    }

    bool Parried(int k, int i) => Holds(1 - (k + i) % 2, i) != Duels.Bind && !(k == clashes.Length - 1 && Holds((k + i) % 2, i) == Duels.Bind && Trips(i));   // the last throw of a round may go for the ankle

    protected override void Play(float t)
    {
        var (i, s) = t < Intro ? (-1, t) : At(t); bool end = i == Rounds; bool cheers = end && story.End == "yield" && s > 1.9f || !end && i >= 0 && s > Hit + .35f; (P.Life.Crowds, P.Life.Traffic) = cheers ? (0, 1) : (1, 0); shake = 0; for (int w = 0; w < 2; w++) { two[w].Visible = true; two[w].Armed = true; two[w].Shine(Edges, .32f); }
        P.Focus(0, 0); if (i < 0) Enter(s); else if (end) Finish(s); else Fight(i, s);
    }
    void Enter(float s)
    {
        float line = Line(0), u = War.Ride(s / Intro, .1f); for (int w = 0; w < 2; w++) { float walk = Math.Min(s, 1.7f), out0 = 5.6f - walk * 1.75f, stop = Ease(s, 1.45f, 1.8f); var pose = Posture.Walks(walk * 1.15f + w * .5f, .40f).To(Posture.Stands with { ArmR = new(.9f, .1f, 1.5f, .35f), Blade = new(.35f, .1f) }, stop).To(Guard(w == 0 ? story.Challenger[0] : story.Defender[0]), Ease(s, 2.4f, 2.9f)); Set(w, line, out0, 0, pose, 0, default); two[w].Shine(new("fff2dc"), .32f + 1.4f * Ease(s, 1.7f, 2.0f) * Ease(s, 2.6f, 2.1f)); }
        Take(War.Bow(V(-9, 9.2f, 15), V(-6, 5.6f, 11.5f), V(-2.4f, 1.9f, 7.4f), u), War.Bow(V(0, .5f, 0), V(0, .9f, 0), V(0, 1.15f, 0), u), 42);
    }
    void Fight(int i, float s)
    {
        // The blow that counts is seen a little slower.
        float slow = s < Hit - .12f ? s : s < Hit + .55f ? Hit - .12f + (s - Hit + .12f) * .55f : s - .30f, line = Line(i) + .10f * s; var mid = V(.5f * MathF.Cos(i * 2.2f), 0, .5f * MathF.Sin(i * 2.2f));
        int next = 0, hit = -1; float age = 0; for (int k = 0; k <= clashes.Length; k++) { float at = k < clashes.Length ? clashes[k] : Hit; if (k < clashes.Length && Math.Abs(slow - at) < Math.Abs(slow - clashes[next])) next = k; if (slow - at is >= 0 and < .34f and var d && (k == clashes.Length || Parried(k, i))) (hit, age) = (k, d / .34f); }
        shake = hit < 0 ? 0 : (hit == clashes.Length ? 1.2f : .5f) * (1 - age); var wound = Wound(i, line, mid); var spark = hit < 0 ? default : hit < clashes.Length ? Meet(hit, i, line, mid).At : wound; var met = Meet(next, i, line, mid);
        // The camera never crosses the line between the two: the challenger stays on the left, below the own name. It swings from one shoulder to the other, so that the face of the one who takes the round is seen at the blow. A challenger with the blade held high is never seen from behind, the own arm would hide the face.
        bool raised = story.Challenger[i] == Duels.High; float to = story.First(i) ? -.42f : raised ? .20f : .42f, look = line + MathF.PI / 2 + Mathf.Lerp(raised ? -.24f : -.8f * to, to, War.Ride(s / 4.2f, .1f)), close = Ease(s, Hit - .7f, Hit + .5f), r = Mathf.Lerp(5.3f, 4.1f, close), h = i switch { 0 => 1.55f, 1 => 1.05f, _ => 1.95f }; Take(mid + V(MathF.Cos(look) * r, h, MathF.Sin(look) * r), mid + V(0, Mathf.Lerp(1.26f, 1.14f, close), 0), 38);
        for (int w = 0; w < 2; w++)
        {
            // What the eye keeps of a fast blade: many faint pictures of it, one right behind the other, brightest at the tip.
            bool whip = Holds(w, i) == Duels.Bind; two[w].Armed = !whip; const int ghosts = 40; const float step = .0025f; Vector3 was = default; for (int k = whip ? 0 : ghosts; k >= 0; k--)
            {
                Hold(w, i, slow - k * step, line, mid, met, clashes[next], wound); var tip = two[w].Blade(1); if (k < ghosts && !whip) { float far = tip.DistanceTo(was), fast = Math.Clamp(far / .05f - .20f, 0, 1.6f) * (1 - k / (float)ghosts); if (fast > 0) P.Glow(Fleet.Glow.Swing, tip, two[w].Blade(.25f), .07f + 1.3f * far, new Color(.70f, .84f, 1, 0) * (.42f * fast)); } was = tip;
            }
        }
        for (int w = 0; w < 2; w++) if (Holds(w, i) == Duels.Bind) Whip(w, i, slow, met);
        if (hit == clashes.Length && Holds(story.First(i) ? 0 : 1, i) == Duels.Bind) spark = two[story.First(i) ? 1 : 0].Ankle(1); if (hit >= 0) { Sparks(spark, age, i * 7 + hit, hit == clashes.Length ? 1.35f : 1); for (int w = 0; w < 2; w++) two[w].Shine(new("dfeaff"), .32f + 1.3f * (1 - age)); }
    }
    /// <summary>Where the blow that counts lands.</summary>
    Vector3 Wound(int i, float line, Vector3 mid)
    {
        int w = story.First(i) ? 0 : 1; Put(w, i, Hit, line, mid); Put(1 - w, i, Hit, line, mid); var foe = two[1 - w]; return Holds(w, i) switch { Duels.Bind => foe.Ankle(1), var s => foe.Position + (two[w].Position - foe.Position).Normalized() * .14f + two[w].Basis.X * .22f + V(0, s == Duels.High ? .98f : .82f, 0) };
    }
    void Sparks(Vector3 at, float life, int seed, float k)
    {
        P.Spot(at, .40f * k * (1 - life), new Color(.9f, .95f, 1, 0) * (1.8f * (1 - life))); if (life < .8f) for (int n = 0; n < (P.Low ? 8 : 18); n++) { var way = new Vector3(War.Roll(n, seed) - .5f, War.Roll(n, seed + 1) * .7f - .1f, War.Roll(n, seed + 2) - .5f).Normalized() * (1.5f + 3 * War.Roll(n, seed + 3)); Vector3 On(float g) => at + way * g * .34f + V(0, -4.9f * g * g * .12f, 0); P.Glow(Fleet.Glow.Beam, On(life), On(life + .10f), .012f * k, new Color(1, .82f, .5f, 0) * (2 * (1 - life))); }
    }
    /// <summary>The razor as a whip: it drags along the ground while its owner waits, and flies out in a long curve. Whoever is caught by it is held by the ankle. Half of its pieces are in the last quarter, which winds around the leg.</summary>
    void Whip(int w, int i, float s, (int Hitter, Vector3 At, Vector3 Way) met)
    {
        bool wins = story.First(i) == (w == 0); var me = two[w]; var foe = two[1 - w]; var hand = me.Right; var way = (foe.Position - me.Position).Normalized(); var side = V(-way.Z, 0, way.X); float cast = 0, held = 0; for (int k = 0; k < clashes.Length; k++) if ((k + i + w) % 2 == 0) { float d = s - clashes[k]; cast = Math.Max(cast, Ease(d, -.22f, .02f) * Ease(d, .32f, .08f)); } float f = s - Hit; if (f > -.3f) { cast = Math.Max(cast, Ease(f, -.22f, .02f) * (wins ? Ease(f, .9f, .6f) : Ease(f, .30f, .05f))); held = wins ? Ease(f, -.02f, .05f) * Ease(f, .9f, .6f) : 0; }
        bool trips = !wins && Trips(i) && f > -.92f; if (trips) { cast = Ease(f, -.88f, -.62f) * Ease(f, .16f, -.04f); held = Caught(f); }
        const int n = 84, half = 40; var tint = new Color(.62f, .76f, 1, 0) * (.62f + .56f * cast); Vector3 before = hand; var to = held > 0 || trips ? foe.Ankle(1) : f < -.3f && met.Hitter == w ? met.Way != default ? met.At : foe.Position + V(0, 1.15f, 0) - way * .55f : foe.Position + V(0, 1.15f, 0) - way * .25f; float cut = !wins && f > 0 && (w == 0 ? story.Defender[i] : story.Challenger[i]) == Duels.High ? Ease(f, 0, .5f) : 0;
        for (int k = 1; k <= n; k++)
        {
            float u = k <= half ? k / (float)half * .72f : .72f + (k - half) / (float)(n - half) * .28f; var idle = hand + side * (-.35f * u - .30f * MathF.Sin(u * 5 + s * 1.7f) * u) - way * (1.25f * u) + V(0, 0, 0); idle.Y = Mathf.Lerp(hand.Y, .18f, MathF.Pow(u, .45f)); var flung = hand.Lerp(to, u) + side * (.42f * MathF.Sin(u * 6.5f - s * 21) * MathF.Sin(u * MathF.PI)) + V(0, .45f * MathF.Sin(u * MathF.PI) * MathF.Cos(s * 13), 0);
            if (held > 0 && u > .72f) { float g = (u - .72f) / .28f * MathF.Tau * 2.2f; flung = to + (way * MathF.Cos(g) + side * MathF.Sin(g)) * .10f + V(0, .16f * (u - .86f), 0); } var p = idle.Lerp(flung, cast); if (cut > 0 && u > .5f) p = p.Lerp(p with { Y = .17f } + side * (.5f * cut * (u - .5f)), cut); P.Glow(Fleet.Glow.Beam, before, p, .030f - .016f * u, tint); before = p;
        }
    }
    void Finish(float s)
    {
        int win = FirstWins ? 0 : 1, lose = 1 - win; float line = Line(Rounds - 1) + .10f * Round, side = win == 0 ? 1 : -1; var way = V(MathF.Cos(line), 0, MathF.Sin(line)) * side; var right = V(-way.Z, 0, way.X) * side; bool death = story.End == "death", mercy = story.End == "mercy"; const float blow = 1.75f;
        var rests = Posture.Stands with { ArmR = new(.35f, .25f, .15f, 0), Blade = new(.45f, 0), LegL = new(.18f, .10f, 0), LegR = new(-.16f, .10f, 0) }; var points = rests with { ArmR = new(1.12f, .02f, .10f, .05f), Blade = new(-.12f, 0), Spine = new(.10f, .22f, -.15f, .14f) }; var lifts = Guard(Duels.High) with { ArmR = new(2.75f, .62f, .60f, 0), Spine = new(-.06f, -.12f, .05f, .10f) };
        if (death && s > blow)
        {
            // One of them walks out of the circle, towards the camera. What lies behind is out of focus.
            float g = s - blow; Set(win, line, -2.6f - g * .75f, 0, Posture.Walks(g * 1.0f, .30f, rests with { Spine = new(.05f, 0, 0, .22f) }), 0, default); Set(lose, line, 1.3f, 0, Posture.Lies, MathF.PI / 2 * side, default); two[lose].Armed = false; two[lose].Rotation = new(-MathF.PI / 2, two[lose].Rotation.Y, 0); two[lose].Position += V(0, .13f, 0);
            float u = War.Ride(g / (Last - blow), .1f); Take(way * 9.1f + right * (2.1f - .7f * u) + V(0, 1.30f, 0), way * 2.6f + right * (.25f - .1f * u) + V(0, 1.22f, 0), 36); P.Focus(0, 6.6f - 1.4f * u, .11f); return;
        }
        var pose = rests.To(points, Ease(s, .2f, .75f)); if (death) pose = pose.To(lifts, Ease(s, 1.0f, 1.55f)).To(Strike(Duels.High), Ease(s, blow - .10f, blow)); else if (mercy) pose = pose.To(rests with { ArmL = new(1.15f, .05f, .20f, -.05f), Spine = new(.28f, -.12f, 0, .20f) }, Ease(s, 1.9f, 2.7f)); else pose = pose.To(Posture.Hails, Ease(s, 2.1f, 2.7f));
        Set(win, line, death ? Mathf.Lerp(1.10f, .75f, Ease(s, 1.0f, blow)) : 1.10f, 0, pose, 0, default); Set(lose, line, .95f, 0, Beaten.To(Begs, Ease(s, .5f, 1.1f)).To(mercy ? Begs with { ArmL = new(1.22f, .05f, .25f, .05f) } : Begs, Ease(s, 2.3f, 3.0f)), 0, default); two[win].Aim(two[lose].Head - V(0, .20f, 0) - two[win].Right, Ease(s, .2f, .75f) * (death ? Ease(s, 1.4f, 1.0f) : mercy ? Ease(s, 2.5f, 1.9f) : Ease(s, 2.5f, 2.1f))); if (!mercy) two[lose].Armed = s < .4f; two[win].Shine(new("fff2dc"), .25f + (death ? 1.2f * Ease(s, 1.2f, blow) : 0));
        if (story.End == "yield" && s > 2.4f) { float u = War.Ride((s - 2.4f) / (Last - 2.4f), .1f); Take(way * (3.4f + u) + right * (2.1f - .1f * u) + V(0, .75f, 0), V(0, 1.55f, 0) - way * .7f, 44); }
        // Over the shoulder of the one who kneels, so that the raised arm does not cross the face.
        else if (death) { float u = War.Ride(s / blow, .1f); Take(way * (3.3f - .35f * u) + right * (1.30f - .25f * u) + V(0, 1.80f, 0), way * -.3f + V(0, 1.38f, 0), 43); }
        else { float u = War.Ride(s / Last, .1f); Take(way * 2.1f + right * (2.6f - .7f * u) + V(0, 1.35f, 0), V(0, 1.22f, 0) - way * .15f, 43); }
    }
    void Take(Vector3 from, Vector3 at, float fov) => P.Film(from, at, fov, 0, shake);

    public override Color Veil
    {
        get
        {
            float t = P.T; if (t < .5f) return Colors.Black.Alpha(Ease(t, .5f, 0)); var (i, s) = At(t); if (i == Rounds && story.End == "death") { float d = s - 1.75f; return d is > -.03f and < .7f ? new Color(.02f, 0, 0).Alpha(d < .05f ? 1 : Ease(d, .7f, .25f)) : default; }
            float cut = t < Intro + .2f ? 0 : Math.Min(s, 1); return i > 0 && cut < .16f ? Colors.Black.Alpha(1 - cut / .16f) : default;
        }
    }

    // ------------------------------------------------------------ names, stances and score

    /// <summary>The two of them face each other in the upper bar, each beside the badge of the House, which hangs down into the picture. The stance stands on a plate below the name, and three small shields between them keep the score.</summary>
    public override void Draw(FilmFrame f, float t)
    {
        float on = Ease(t, .6f, 1.2f), w = f.Size.X, h = f.Edge; var (i, s) = t < Intro ? (-1, t) : At(t); bool over = i == Rounds; for (int k = 0; k < 2; k++)
        {
            var who = k == 0 ? a : b; float inner = f.Party(k, who.Paint, who.Name, "House " + who.House, on * (over && who == Loser ? Mathf.Lerp(1, .42f, Ease(s, .3f, 1.2f)) : 1));
            if (i < 0 || over) continue; char own = k == 0 ? story.Challenger[i] : story.Defender[i]; float show = Ease(s, .15f, .45f) * Ease(s, Round - .1f, Round - .5f); if (show <= 0) continue; string stance = Duels.Name(own); float word = Ui.Semi.GetStringSize(stance, fontSize: 17).X, wide = word + 58, left = k == 0 ? inner : inner - wide, y = h + 9 - 6 * (1 - show);
            // Whoever takes the round has the stance lit up in silver, from the blow on.
            bool wins = s > Hit + .1f && story.First(i) == (k == 0); var plate = new Rect2(left, y, wide, 34); f.DrawRect(plate, (wins ? Ui.Silver : new Color(Ui.Panel, .92f)).Alpha((wins ? 1 : .92f) * show)); if (!wins) f.DrawRect(plate.Grow(-.5f), Ui.Line.Alpha(.34f * show), false, 1); var ink = (wins ? Ui.Onyx : Ui.Text).Alpha(show); f.DrawTextureRect(Ui.Icon("stance_" + stance.ToLowerInvariant()), new(left + 10, y + 5, 24, 24), false, ink); f.DrawString(Ui.Semi, new(left + 42, y + 23), stance, fontSize: 17, modulate: ink);
        }
        for (int k = 0; k < 3; k++)
        {
            bool done = k < Rounds && t > Intro + k * Round + Hit + .15f; float fresh = done ? Ease(t - (Intro + k * Round + Hit + .15f), .6f, 0) : 0, r = 12 + 6 * fresh; var c = new Vector2(w / 2 + (k - 1) * 40, h / 2 - 3); Vector2[] shape = [c + new Vector2(-r, -r * .72f), c + new Vector2(r, -r * .72f), c + new Vector2(0, r)];
            if (done) f.DrawColoredPolygon(shape, (story.First(k) ? a : b).Tint.Alpha(on)); f.DrawPolyline([.. shape, shape[0], shape[1]], Colors.White.Alpha((done || k == i ? 1 : .34f) * on), 1.4f, true); if (fresh > 0) f.DrawPolyline([.. shape.Select(p => c + (p - c) * (1 + 1.6f * (1 - fresh))), c + (shape[0] - c) * (1 + 1.6f * (1 - fresh))], Colors.White.Alpha(.7f * fresh), 1.2f, true);
        }
    }
}
