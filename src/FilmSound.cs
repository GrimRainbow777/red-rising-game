using RedRising.Rules;

namespace RedRising;

/// <summary>
/// What is heard in the films, reel by reel. All times are those of the reel itself, as in its pictures: whoever moves a blow there has to move it here too.
/// The times of the shots and explosions come from War.Roll, which gives the same numbers in every film.
/// </summary>
public static class FilmSound
{
    /// <summary>The end of a film as music: good news for the player, or bad news. Somebody else's war has none.</summary>
    static IEnumerable<Cue> Ending(float at, bool? glad) => glad is { } g ? [new(at, g ? "fare_conquest" : "fare_loss")] : [];

    // ------------------------------------------------------------ duel

    /// <summary>The challenger always stands on the left.</summary>
    public static List<Cue> Duel(Duels.Story story, float intro, float round, IReadOnlyList<float> clashes, bool? glad)
    {
        const float hit = 3.3f, blow = 3.398f, l = -.4f, r = .4f; int rounds = story.Won.Length; float end = intro + round * rounds; char Holds(int who, int i) => who == 0 ? story.Challenger[i] : story.Defender[i];
        static string Stance(char s) => s switch { Duels.High => "high", Duels.Low => "low", _ => "bind" };
        List<Cue> all = [new(0, "duel_hall", Rise: .5f), new(2.4f, "*", Level: .55f, Rise: .8f)];
        foreach (float t in new[] { .435f, .870f, 1.304f }) { all.Add(new(t, "duel_step", 0, l)); all.Add(new(t + .03f, "duel_step", -1.5f, r, .96f)); }
        all.Add(new(1.55f, "duel_salute")); all.Add(new(2.42f, "duel_" + Stance(Holds(0, 0)), 0, l)); all.Add(new(2.52f, "duel_" + Stance(Holds(1, 0)), 0, r)); int[] won = [0, 0];
        for (int i = 0; i < rounds; i++)
        {
            float at = intro + i * round; bool first = story.First(i); int w = first ? 0 : 1; char with = Holds(w, i); bool trips = Holds(1 - w, i) == Duels.Bind && with == Duels.Low; if (i > 0) { all.Add(new(at, "duel_dark")); all.Add(new(at + .3f, "duel_" + Stance(Holds(0, i)), -4, l)); all.Add(new(at + .4f, "duel_" + Stance(Holds(1, i)), -4, r)); all.Add(new(at + .1f, "*", Level: .6f, Rise: .6f)); }
            all.Add(new(at + .15f, "duel_plate"));
            for (int k = 0; k < clashes.Count; k++)
            {
                int who = (k + i) % 2; char own = Holds(who, i); float side = who == 0 ? -.25f : .25f, t = at + clashes[k]; if (trips && k == clashes.Count - 1 && own == Duels.Bind) { all.Add(new(at + 2.42f, "duel_trip", 0, side)); continue; }
                all.Add(own == Duels.Bind ? new(t - .24f, "duel_whip", 0, side) : new(t - .26f, own == Duels.High ? "duel_swing_high" : "duel_swing_low", 0, side)); if (Holds(1 - who, i) == Duels.Bind) all.Add(new(t + .05f, "duel_step", -3, -side)); else all.Add(new(t, "duel_clash_" + Stance(own), 0, side * .4f));   // whoever holds a whip has nothing to parry with, and steps back
            }
            all.Add(new(at + hit - .12f, "duel_slow")); all.Add(new(at + hit - .12f, "*", Level: .22f, Rise: .15f)); all.Add(new(at + blow, "duel_blow_" + Stance(with), i == rounds - 1 ? 1 : 0)); all.Add(new(at + blow + .03f, "duel_gasp", -2)); won[w]++; all.Add(new(at + hit + .17f, "duel_mark", 0, 0, won[w] > 1 ? 1.122f : 1));
            all.Add(new(at + hit + .35f, "duel_cheer", i == rounds - 1 ? 1 : -2)); all.Add(new(at + hit + .4f, "*", Level: 1.3f, Rise: .3f)); all.Add(new(at + 3.8f, "duel_knee", 0, first ? r : l));
        }
        all.Add(new(end, "duel_dark")); all.Add(new(end + .1f, "*", Level: .4f, Rise: .8f)); all.Add(new(end + .2f, "duel_point"));
        switch (story.End)
        {
            case "death":
                all.Add(new(end + .4f, "duel_drop")); all.Add(new(end + 1.0f, "duel_death")); all.Add(new(end + 1.62f, "music:silence", Rise: .12f)); all.Add(new(end + 1.75f, "*", Level: .06f, Rise: .06f)); for (int i = 0; i < 6; i++) all.Add(new(end + 2.25f + i * .5f, "duel_step", -4 + i)); break;
            case "mercy": all.Add(new(end + 1.9f, "duel_mercy")); all.Add(new(end + 2.0f, "music:silence", Rise: .8f)); all.AddRange(Ending(end + 2.2f, glad)); break;
            default: all.Add(new(end + .4f, "duel_drop")); all.Add(new(end + 1.9f, "duel_yield")); all.Add(new(end + 1.9f, "*", Level: 1.4f, Rise: .3f)); all.Add(new(end + 2.0f, "music:silence", Rise: .6f)); all.AddRange(Ending(end + 2.1f, glad)); all.Add(new(end + 2.9f, "duel_cheer")); break;
        }
        return all;
    }

    // ------------------------------------------------------------ fleet against fleet, from the inside

    static readonly float[] shipGuns = [.09f, .25f, .37f, .63f, .74f, .87f, .98f, 1.09f, 1.21f, 1.57f, 1.69f, 1.91f, 2.06f, 2.32f, 2.57f, 2.75f, 2.94f], lateGuns = [7.42f, 7.59f, 7.74f, 7.91f, 8.17f, 8.46f, 8.57f, 8.88f, 9.04f, 9.32f, 9.78f, 9.92f, 10.13f, 10.25f, 10.39f];
    public static List<Cue> Boarding(bool won, bool prize, bool? glad)
    {
        List<Cue> all = [new(0, "board_fly"), new(.7f, "void_wings", -4), .. Cue.Many("war_gun", .12f, 0, .6f, shipGuns), new(1.07f, "war_pop", 1, -.4f), new(1.23f, "war_pop", 0, .5f), new(1.31f, "war_pop", 1, .1f), new(2.2f, "board_bite"), new(2.3f, "void_cut", Until: 2.92f, Fall: .1f), new(2.33f, "void_bite", -8, .5f), new(2.45f, "void_bite", -9, -.6f), new(2.6f, "void_bite", -10, .7f),
            new(2.98f, "board_hall", Until: 7.3f, Rise: .1f, Fall: .1f), new(3.05f, "board_melt", 0, -.25f), new(3.55f, "board_ready"), new(4.55f, "board_breach"), new(4.6f, "*", Level: .3f, Rise: .05f), new(4.83f, "board_run"), new(4.83f, "board_cry#1"), new(5.35f, "board_cry#2"), new(6.13f, "board_cry#2", -1, .3f, .92f), new(5.21f, "board_debris"),
            .. Cue.Many("war_bolt", .1f, 0, .4f, 4.95f, 5.10f, 5.17f, 5.54f, 5.60f, 5.75f, 5.95f, 6.31f, 6.43f, 6.54f, 6.61f, 6.94f, 7.10f, 7.21f, 7.30f), .. Cue.Many("war_ping", .1f, 0, .5f, 5.23f, 5.67f, 6.08f, 6.56f, 7.07f, 7.34f), .. Cue.Many("war_fist", .12f, 0, .3f, 5.57f, 5.81f, 6.22f, 6.35f, 6.92f), new(7.3f, "music:silence", Rise: .25f), .. Ending(7.6f, glad)];
        if (won) { all.Add(new(7.42f, "board_bridge", Until: 10.75f, Rise: .3f, Fall: .1f)); foreach (float t in new[] { 7.84f, 8.27f, 8.70f, 9.14f, 9.57f }) all.Add(new(t, "board_steps")); foreach (float t in new[] { 7.98f, 8.10f, 8.44f, 8.56f, 8.89f, 9.01f, 9.35f, 9.47f }) all.Add(new(t, "board_steps", -8, .4f)); all.Add(new(9.7f, "duel_bind", -5)); }
        else all.AddRange([.. Cue.Many("war_gun", .12f, -1, .7f, lateGuns), .. Cue.Many("war_ship", .2f, -4, .5f, 8.16f, 8.69f, 8.91f, 9.17f), new(9.67f, "war_ship", 0, .2f)]);
        if (prize) all.AddRange(Turncoat(10.8f)); return all;
    }
    /// <summary>A captured ship lies dark, and then its lights come back in other colors.</summary>
    static IEnumerable<Cue> Turncoat(float at) => [new(at, "war_dark", -3), new(at + .22f, "hc_jolt", -4), new(at + .43f, "hc_jolt", -6), new(at + .6f, "war_light")];
    public static List<Cue> Loudspeaker(bool woman, bool won, bool prize, bool? glad)
    {
        string who = woman ? "speak_woman" : "speak_man"; List<Cue> all = [new(0, "board_bridge", Until: 3.5f, Rise: .4f, Fall: .1f), new(0, "speak_wave", Until: 3.5f, Fall: .1f), new(.05f, who, Until: 3.52f, Fall: .08f), new(3.6f, "speak_deck", Until: 8.9f, Rise: .15f, Fall: .1f), new(3.62f, who + "_far", 0, .3f, Until: won ? 8.9f : 6.7f, Fall: .06f)];
        if (won) all.AddRange([new(6.3f, "speak_rise"), .. Ending(8.8f, glad), .. new[] { 9.30f, 9.52f, 9.74f, 9.96f, 10.18f, 10.40f, 10.62f, 10.84f, 11.06f }.Select((t, i) => new Cue(t, "war_dark", i % 3 == 1 ? 0 : -5, (i % 2 == 0 ? -1 : 1) * .5f, (i % 3 == 1 ? .8f : 1.05f) - i * .02f))]);
        else all.AddRange([new(6.3f, "speak_silence"), .. Ending(8.8f, glad), new(9.3f, "void_salvos", Until: 12.0f), .. Cue.Many("war_beam", .2f, -3, .6f, 9.5f, 9.8f, 10.1f, 10.45f, 10.7f, 11.0f, 11.3f, 11.6f), new(10.3f, "war_ship_big", 0, -.2f), new(11.1f, "war_ship_big", 0, .3f)]);
        if (prize) all.AddRange(Turncoat(12.4f)); return all;
    }

    // ------------------------------------------------------------ triumph, rite, tubes

    public static List<Cue> Triumph(bool well, bool chains)
    {
        float run = well ? 12.55f : 8.2f, fall = well ? .3f : .08f; List<Cue> all = [new(0, "tri_crowd", 0, Until: well ? 0 : run, Rise: .6f, Fall: fall), new(0, "tri_hoofs", Until: run, Fall: fall), new(0, "tri_wheels", Until: run, Fall: fall), new(4.3f, "tri_swell")];
        if (!well) { all.AddRange([new(8.12f, "music:silence", Rise: .08f), new(8.2f, "tri_shot"), new(8.35f, "tri_horse", 0, -.3f), new(9.4f, "tri_horse", -1, .3f), new(10.3f, "tri_horse", -4, -.5f), new(9.0f, "tri_panic", Until: 12.5f, Fall: .15f), new(9.6f, "war_pop", -2, .5f), new(12.6f, "tri_empty", Rise: .8f)]); return all; }
        all.Add(chains ? new(8.6f, "tri_chains", Until: 12.5f) : new(8.6f, "tri_bread", Until: 12.5f)); all.AddRange([new(12.95f, "*", Level: .22f, Rise: .5f), new(13.0f, "tri_hush"), new(15.0f, "*", Level: 1.35f, Rise: .2f), new(15.0f, "tri_roar"), new(15.15f, "tri_legions", Rise: .2f)]); return all;
    }
    public static List<Cue> Rite() => [new(0, "rite_hall", Rise: .6f), new(.600f, "rite_stamp"), new(2.822f, "rite_stamp"), new(5.04f, "rite_stamp", 1), new(5.35f, "rite_kneel"), new(5.6f, "duel_hall", -8, Until: 5.7f), new(7.0f, "rite_laurel"), new(8.9f, "rite_paint"), new(11.4f, "rite_palm")];
    public static List<Cue> Tubes()
    {
        List<Cue> all = [new(0, "tube_room"), new(2.5f, "tube_shut"), new(2.6f, "tube_rings"), new(3.35f, "tube_open"), new(4.15f, "tube_throw")];
        for (int i = 0; i < 11; i++) all.Add(new(.77f + i * .17f, "tube_door", -9 + i * .85f, (i % 2 == 0 ? -.15f : .15f) * (1 + i * .3f), 1.04f - i * .008f)); return all;   // from the far end towards the player
    }

    // ------------------------------------------------------------ war

    public static List<Cue> War(War.Cast cast, bool? glad) => cast.Part switch { RedRising.War.Act.Call => Call(cast.Great), RedRising.War.Act.Rain => Rain(cast.Won, cast.Great, OrbitView.Look(cast.Region).Halo < .5f, glad), _ => Space(cast.Won, cast.Great, glad) };
    static List<Cue> Call(bool great) => [new(0, "call_fleet", 0, 0, great ? .84f : 1), new(.4f, "call_horn"), .. new[] { 0f, .3f, .75f, 1.05f, 1.65f, 1.8f, 2.5f, 3.1f, 3.8f }.Select((t, i) => new Cue(t, "call_pass", i % 3 == 2 ? -4 : -1, (i % 2 == 0 ? -.2f : .2f)))];
    static List<Cue> Rain(bool won, bool great, bool airless, bool? glad)
    {
        List<Cue> all = [new(0, "call_fleet", -2, 0, great ? .84f : 1), new(.22f, "rain_wake"), new(.8f, "rain_launch", Until: 3.4f, Rise: .5f, Fall: .5f), new(1.3f, "void_wings", -4), new(3.3f, airless ? "rain_fall_moon" : "rain_fall"), .. Cue.Many("war_flak", .1f, -1, .7f, 4.24f, 4.37f, 4.51f, 4.63f, 4.76f, 4.97f),
            new(5.12f, "rain_siege", Rise: .12f), new(5.2f, "rain_guns", Until: won ? 9.75f : 0), .. Cue.Many("war_shield", .22f, -5, .6f, 5.41f, 5.81f, 6.13f, 6.42f, 6.74f, 7.06f, 7.42f, 7.66f, 7.91f, 8.23f, 8.46f, 8.83f, 9.02f), .. Cue.Many("war_hit", .3f, -5, .7f, 5.23f, 5.51f, 5.88f, 6.25f, 6.51f, 6.97f, 7.34f, 7.60f, 7.92f, 8.44f, 8.73f, 9.09f, 9.42f, 9.74f, 10.05f), .. Cue.Many("war_flak", .3f, -8, .8f, 5.45f, 5.85f, 6.2f, 6.6f, 7.0f, 7.4f, 7.8f, 8.2f, 8.6f, 9.0f, 9.4f, 9.8f),
            new(5.85f, "war_wing"), new(7.10f, "war_wing", -3), new(8.35f, "war_wing", -2), .. new[] { 7.18f, 7.46f, 7.70f, 8.05f, 8.50f }.Select((t, i) => new Cue(t - .55f, "rain_pod", i == 0 ? 0 : -1.5f - i * .4f, (i % 2 == 0 ? -.25f : .3f))), new(7.0f, "rain_charge", Until: won ? 10.6f : 9.6f, Fall: .5f),
            .. Cue.Many("war_fist", .2f, -4, .6f, 7.2f, 7.5f, 7.8f, 8.1f, 8.4f, 8.7f, 9.0f, 9.3f, 9.6f, 9.9f), .. Cue.Many("war_shell", .14f, -3, .6f, 7.21f, 7.49f, 7.68f, 8.12f, 8.29f, 8.50f, 8.65f)];
        if (!airless) all.AddRange([new(4.25f, "rain_tear", 0, -.3f), new(4.45f, "rain_tear", -3, .4f), new(4.7f, "rain_tear", -5, -.5f)]);
        if (won) all.AddRange([new(8.75f, "rain_overload"), new(9.25f, "rain_generator"), new(9.25f, "*", Level: .5f, Rise: .05f), new(9.35f, "rain_shield_falls"), new(9.41f, "war_ship", -6, -.4f), new(9.57f, "war_ship", -8, .5f), new(9.73f, "war_ship", -10, -.6f), new(9.89f, "war_ship", -11, .7f), new(9.6f, "rain_second"), new(9.3f, "music:silence", Rise: .15f), .. Ending(9.4f, glad)]);
        else all.AddRange([new(8.70f, "rain_wreck", 0, .2f), new(9.12f, "rain_flare"), new(9.2f, "*", Level: .4f, Rise: .06f), new(9.6f, "rain_retreat"), .. Cue.Many("war_shell", .14f, -3, .6f, 9.31f, 9.60f, 9.94f, 10.10f), new(9.1f, "music:silence", Rise: .2f), .. Ending(9.3f, glad)]);
        return all;
    }
    static List<Cue> Space(bool won, bool great, bool? glad)
    {
        float[] beams = [1.14f, 1.79f, 2.28f, 2.68f, 2.99f, 3.51f, 3.74f, 4.08f, 4.29f, 4.49f, 4.79f]; List<Cue> all = [new(0, "void_near", 0, 0, great ? .86f : 1), new(.9f, "void_salvos", Until: won ? 6.0f : 5.8f, Rise: 1.4f, Fall: .9f), .. Cue.Many("war_beam", .15f, 0, .5f, beams), .. Cue.Many("war_shield", .18f, -3, .6f, 1.48f, 1.7f, 2.13f, 2.45f, 2.62f, 3.02f, 3.33f, 3.6f, 3.85f, 4.08f), .. Cue.Many("war_hull", .18f, -2, .6f, 4.42f, 4.63f, 4.83f, 5.13f, 5.44f, 5.58f),
            new(2.0f, "void_wings"), new(2.5f, "void_wings", -2), new(3.0f, "void_wings"), new(3.5f, "void_wings", -2), .. Cue.Many("void_bite", .09f, -1, .5f, won ? [4.40f, 4.53f, 4.66f, 4.79f, 4.91f, 5.03f] : [4.53f, 4.66f, 4.80f, 4.90f]), new(4.5f, "void_cut", 0, Until: 5.7f), new(4.10f, "war_dark", -1, won ? 0 : .4f), new(5.0f, "war_light", -3), .. Cue.Many("war_pop", .17f, -3, .6f, 4.7f, 4.95f, 5.15f, 5.4f, 5.6f, 5.85f),
            new(won ? 4.41f : 4.13f, "war_chain", 0, -.3f), new(4.97f, "war_chain", -2, .4f), new(won ? 5.16f : 4.88f, "war_ship_big", 0, -.2f), new(5.72f, "war_ship", -1, .4f), new(5.2f, "void_flee", 0, .3f), new(5.35f, "music:silence", Rise: .5f), .. Ending(5.6f, glad)];
        if (!won) all.AddRange(Cue.Many("war_pop", .1f, 1, .5f, 3.84f, 4.17f, 4.28f, 4.40f, 4.54f, 4.70f)); return all;
    }
}
