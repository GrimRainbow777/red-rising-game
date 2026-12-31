using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>What is heard on the map: the air of each world, the flights between them, and the happenings of a replay. The pictures only read their clocks, and so do the sounds.</summary>
public partial class MapStage
{
    Track? story, scene; Voice? air, flying, mist; string airs = ""; float airy = -1; bool shown = true;

    // ------------------------------------------------------------ the replay

    /// <summary>An act begins on the map. If it is a film, the reels speak for themselves.</summary>
    void Sound(Act a) { story?.Stop(.2f, true); story = a.Film || Afar ? null : new(ActSound(a), a.Length); }
    /// <summary>A reel of a film begins.</summary>
    void Sound(Reel r, bool cut)
    {
        scene?.Stop(cut ? .15f : .3f, !cut); int me = View?.Seat ?? -1; var h = act!.What; r.Glad = h.Attacker == me ? h.Success : h.Defender == me ? !h.Success : null; scene = new(r.Cues, r.Length); airy = 0; air?.Fade(0, .4f); Music.Over("film", r.Mood, .5f);
    }
    /// <summary>The film is over, or somebody has gone on to the next reel.</summary>
    void Quiet(bool cut) { if (scene != null) { scene.Stop(cut ? .15f : .35f, !cut); scene = null; } Music.Back("film", 1.5f); }
    /// <summary>Everything that belongs to the map falls silent at once, because the screen is closed.</summary>
    void Mute() { story?.Stop(.1f); scene?.Stop(.1f); story = scene = null; Music.Back("film", .5f); foreach (var v in new[] { air, flying, mist }) v?.Stop(.4f); air = flying = mist = null; airs = ""; }

    /// <summary>The sounds of a happening that is shown on the map alone. The times are those of its picture, at a pace of 1.</summary>
    List<Cue> ActSound(Act a)
    {
        var h = a.What; int me = View!.Seat; bool won = h.Success, mine = h.Attacker == me, hit = h.Defender == me, city = h.Detail.EndsWith("city"); string way = h.Detail.Split(' ')[0]; float far = mine || hit ? 0 : -3; List<Cue> all = []; void Put(string name, float at = 0, float db = 0, float side = 0, float pitch = 1) => all.Add(new(at, name, db + far, side, pitch));
        switch (h.Kind)
        {
            case HappeningKind.IronRain when a.Rain:
                bool thin = OrbitView.Look(h.Region).Halo < .5f; Put(thin ? "act_rain_moon" : "act_rain"); for (int n = 0; n < 9; n++) Put("act_rain_near", .65f + .24f * n, n is 3 or 7 ? 1 : -2, n % 2 == 0 ? -.55f : .55f, n is 3 or 7 ? .8f : 1); Put(won ? "act_rain_won" : "act_rain_lost", 2.65f); break;
            case HappeningKind.Battle or HappeningKind.IronRain or HappeningKind.Fleet when a.Space || h.Kind == HappeningKind.IronRain:
                if (h.Kind == HappeningKind.Fleet) Put(way switch { "board" => "act_fleet_board", "speak" => "act_fleet_speak", _ => "act_fleet_shell" }, 0, -1); else Put("act_void");
                float[] dies = won ? [1.10f, 1.40f, 1.65f] : [1.25f, 1.35f, 1.60f]; for (int i = 0; i < 3; i++) Put("act_ship", dies[i], -i, (won ? .35f : -.35f) * (1 - i * .4f)); Put("act_dreadnought", 1.95f, 0, won ? .2f : -.2f); if (!won) Put("act_shield", 1.85f, -3); break;
            case HappeningKind.Battle: Put("act_field"); Put("act_clash", .70f); if (!won) Put("act_shield", .80f); break;
            case HappeningKind.Uprising when h.Mood == Uprising.Strike: Put("act_strike"); if (!won) Put("act_strike_broken", 1.2f); break;
            case HappeningKind.Uprising when h.Mood == Uprising.Raid: Put(won ? "act_raid_won" : "act_raid_lost"); break;
            case HappeningKind.Uprising when h.Mood == Uprising.Massacre && won: Put("act_massacre"); break;
            case HappeningKind.Uprising: Put("act_revolt"); Put(won ? "act_revolt_won" : "act_revolt_lost", won ? .58f : .62f); break;
            case HappeningKind.Joined: Put(h.Region == Lore.Citadel ? "act_joined_seat" : h.Region == Lore.SouthernIce ? "act_joined_ice" : h.Defender == Region.Rebels ? "act_joined_red" : "act_joined"); break;
            case HappeningKind.Claimed: Put(!won ? "act_claim_failed" : mine ? "act_claim_own" : "act_claim_foe"); break;
            case HappeningKind.WorldTaken: Put(mine ? "act_world_own" : "act_world_foe"); break;
            case HappeningKind.Fleet: Put(won ? "act_fleet" : "act_fleet_beaten"); break;
            case HappeningKind.Base when way == "rise": Put(won ? "act_base_rise_won" : "act_base_rise_lost"); break;
            case HappeningKind.Base: Put(way switch { "terms" => "act_base_terms", "bomb" => city ? "act_base_bomb_city" : "act_base_bomb", _ => city ? "act_base_storm_city" : "act_base_storm" }); break;
            case HappeningKind.Docks: Put(!won ? "act_docks_closed" : View.DockRule == DockRule.Toll ? "act_docks_toll" : "act_docks_open"); break;
            case HappeningKind.Triumph: Put(!won ? "act_triumph_failed" : way == "chains" ? "act_triumph_chains" : "act_triumph"); break;
            case HappeningKind.Praetorians: Put("act_guard"); break;
            case HappeningKind.Screens when h.Attacker == Region.Rebels: Put(won ? "act_screens_steal" : "act_screens_steal_lost"); break;
            case HappeningKind.Screens: Put(way switch { Balance.Buy => "act_screens_buy", Balance.Black => "act_screens_black", _ => won ? "act_screens_bend" : "act_screens_bend_lost" }); break;
            case HappeningKind.Mines: Put(way switch { "vipers" => "act_mines_vipers", "gas" => "act_mines_gas", _ => "act_mines_plague" }); break;
            case HappeningKind.Hostage: Put(way switch { "home" => "act_guest_home", "escaped" => "act_guest_fled", "killed" => "act_guest_killed", _ => "act_guest_sent" }); break;
            case HappeningKind.Truth: Put(won ? "act_truth_won" : "act_truth_lost"); break;
            case HappeningKind.Oath: Put("act_oath"); break;
            case HappeningKind.WarDeclared: bool broke = h.Detail == "broken"; if (broke) Put("act_broken_word"); Put("act_war", broke ? .45f : 0, hit ? 0 : -1, 0, hit ? .94f : 1); break;
            case HappeningKind.Truce: Put("act_truce"); break;
            case HappeningKind.Betrayal: Put("act_betrayal"); break;
            case HappeningKind.Fallen: Put("act_fallen"); break;
            case HappeningKind.Duel: Put(Duels.Read(h.Detail) is not { } told ? "act_duel_refused" : told.End switch { "death" => "act_duel_death", "mercy" => "act_duel_mercy", _ => "act_duel_yield" }); break;
        }
        return all;
    }
    /// <summary>The new color runs over the land.</summary>
    void SoundOwner(Act a)
    {
        var h = a.What; int to = h.Kind == HappeningKind.Uprising ? Region.Rebels : h.Attacker; bool seat = h.Region == View!.Throne; float under = a.Film ? -2 : h.Kind is HappeningKind.Battle or HappeningKind.Uprising ? 0 : -3;
        Sfx.Play(seat ? "own_throne" : a.Before == View.Seat ? "own_lose" : to == View.Seat ? "own_win" : to == Region.Rebels ? "own_rising" : "own_other", under, wait: .02f);
    }

    // ------------------------------------------------------------ flights and air

    void SoundFlight(Flight.Pace pace)
    {
        if (showcase || trip == null || !IsVisibleInTree()) return; flying?.Stop(.12f); float own = pace == Flight.Pace.Dive ? 1.7f : pace == Flight.Pace.Climb ? 1.3f : 1.4f, quick = Math.Clamp(own / Math.Max(.4f, trip.Length), .85f, 1.6f);
        flying = Sfx.Play(pace switch { Flight.Pace.Dive => "fly_down", Flight.Pace.Climb => "fly_up", _ => Current == null ? "fly_out" : "fly_to" }, Playing ? -7 : 0, quick);
    }
    /// <summary>Called in every frame: the clouds around the camera, and the air of whatever is on the screen. Behind a city or a full window there is none.</summary>
    void Hear()
    {
        if (cover.Amount > .02f && !showcase && IsVisibleInTree()) { mist ??= Sfx.Loop(CloudCover.Look(shroud >= 0 ? shroud : 0).Kind == 2 ? "city_hull" : "city_cloud", -2, .05f); mist?.Fade(cover.Amount, .08f); } else if (mist != null) { mist.Stop(.35f); mist = null; }
        string want = showcase || View == null || trip is { T: < .6f } ? airs : Current is { } w ? "at_" + w.ToString().ToLowerInvariant() : "at_space"; if (want == "") return;
        if (want != airs || air is not { Alive: true }) { if (air != null && want != airs) air.Stop(1.6f); if (want != airs || air is not { Alive: true }) { airs = want; air = Sfx.Loop(want, 0, 1.6f); airy = 1; } }
        float level = filming || diving >= 0 ? 0 : Playing ? .35f : 1; if (level != airy) { airy = level; air?.Fade(level, .5f); }
    }
    /// <summary>The map is hidden behind something, or comes back. Its air stands still meanwhile.</summary>
    void HearShown(bool on) { if (on == shown) return; shown = on; if (!on) { air?.Fade(0, .3f); airy = 0; mist?.Stop(.15f); mist = null; } else if (air != null) airy = -1; }
}
