using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;

namespace RedRising;

/// <summary>What is heard in a match beside the map: the orders, the questions and their answers, the turn of the year, and which music fits how things stand.</summary>
public partial class GameScreen
{
    string? word; int heft; float under; readonly HashSet<int> asked = []; int dawns; readonly Dictionary<int, string> goals = []; readonly Dictionary<int, (double Credits, double Standing)> purses = []; readonly Dictionary<int, HashSet<World>> alarms = []; readonly Dictionary<int, (int Place, bool Rising)> stood = [];   // all by seat, because several people may play at one screen

    /// <summary>Lets one sound be heard for everything that happens in this moment. When a click does several things at once, only the weightiest of them speaks.</summary>
    public void Say(string name, int weight, float db = 0)
    {
        Ears.Instead(); if (word != null && weight <= heft) return; bool first = word == null; (word, heft, under) = (name, weight, db); if (!first) return;
        Callable.From(() => { if (word is not { } w) return; word = null; if (w == "ord_break") { Sfx.Play("ord_break"); Sfx.Play("ord_war", wait: .35f); } else if (w != "") Sfx.Play(w, under); }).CallDeferred();
    }

    // ------------------------------------------------------------ orders

    /// <summary>What an order sounds like while it is only planned. What comes of it is heard in the replay.</summary>
    string SoundOf(Order o) => o.Kind switch
    {
        OrderKind.Favor => "ord_favor", OrderKind.Relief => "ord_relief", OrderKind.Intimidate => "ord_threat", OrderKind.Crackdown => "ord_crackdown", OrderKind.SetQuota => o.Quota switch { Quota.Merciful => "ord_quota_mild", Quota.Brutal => "ord_quota_hard", _ => "ord_quota_even" },
        OrderKind.Cruelty => o.Key switch { "vipers" => "ord_vipers", "gas" => "ord_gas", _ => "ord_plague" }, OrderKind.Recruit => o.Key == "obsidians" ? "ord_obsidians" : "ord_recruit", OrderKind.March => V.IsMine(o.Region) ? "ord_march" : "ord_attack", OrderKind.IronRain => "ord_rain",
        OrderKind.Build => o.Works switch { Works.Forts => "ord_forts", Works.Mines => "ord_mines", _ => "ord_markets" }, OrderKind.Informants => "ord_spy", OrderKind.Suborn => "ord_bribe", OrderKind.Parley => "ord_parley", OrderKind.Court => "ord_court", OrderKind.Appoint or OrderKind.Reward => "ord_honor",
        OrderKind.Hostage => "ord_guest", OrderKind.SendHome => o.Choice == Balance.GuestDead ? "ord_guest_dead" : "ord_guest_home", OrderKind.Duel => "ord_duel", OrderKind.DeclareWar => o.Choice == Balance.BreakTruce ? "ord_break" : "ord_war", OrderKind.OfferTruce => "ord_truce", OrderKind.Sell => "ord_sell", OrderKind.Buy => "ord_buy",
        OrderKind.Reform => "ord_law", OrderKind.PressClaim => "ord_claim", OrderKind.Fleet => o.House < 0 ? "ord_fleet" : o.Choice switch { Balance.Board => "ord_board", Balance.Speak => "ord_speak", _ => "ord_shell" },
        OrderKind.Docks => (DockRule)o.Choice switch { DockRule.Toll => "ord_docks_toll", DockRule.Closed => "ord_docks_closed", _ => "ord_docks_open" }, OrderKind.Triumph => o.Choice == Balance.WithChains ? "ord_chains" : "ord_triumph",
        OrderKind.Screens => o.Key switch { Balance.Buy => "ord_screens_buy", Balance.Bend => "ord_screens_bend", _ => "ord_screens_black" }, OrderKind.Truth => "ord_truth", _ => "",
    };
    static int WeightOf(Order o) => o.Kind switch { OrderKind.PressClaim => 12, OrderKind.IronRain => 11, OrderKind.DeclareWar => 10, OrderKind.SendHome when o.Choice == Balance.GuestDead => 10, OrderKind.Truth or OrderKind.Duel => 9, OrderKind.SetQuota or OrderKind.Answer => 4, _ => 6 };

    // ------------------------------------------------------------ questions and answers

    /// <summary>A question opens. Its own sound is heard only the first time, because the player may look at the map and come back.</summary>
    public void Ask(Decision d)
    {
        if (!asked.Add(d.Id)) { Say("ui_open", 3, -2); return; } Music.Aside(2.5f); Ears.Instead();
        Sfx.Play(d.Key switch
        {
            "duel" or "yield" => "ask_duel", "pirate" => "ask_pirate", "dockstrike" or "song_place" => "ask_strike", "dockstrike_fire" => "ask_fire", "slingblades" or "barracks_rifles" or "bloodprice_child" or "quarterly_interest" or "captain_flies" => "ask_threat", "quarrel" or "heirloom" => "ask_quarrel",
            "refuge" => "ask_hidden", "base" or "deserter" or "carver" => "ask_dark", "obsidians" => "ask_ice", "pitvipers" => "ask_snakes", "collapse" => "ask_rockfall", "collapse_knock" => "ask_knock", "song" or "song_spreads" => "ask_song", "feud" or "bloodprice" or "institute" => "ask_grief", "fever" or "fever_list" => "ask_sick",
            "oath" => "ask_oath", "guest" or "stranger" => "ask_guest", "truce" => "ask_truce", "laurel" or "collapse_gift" or "barracks_watch" => "ask_hope", "captain" or "captain_sails" or "sect" => "ask_ship", "ledger" or "ledger_again" or "ledger_verdict" or "shortweight" or "barracks" => "ask_court", "gala" or "luxury" => "ask_gala", "opera" => "ask_opera", _ => "ask_letter",
        }, wait: .45f);
    }
    /// <summary>The question is answered.</summary>
    public void Answered(Decision d, int i, bool paid)
    {
        Say((d.Key, i) switch
        {
            ("duel" or "yield", 0) => "ans_duel", ("duel" or "yield", _) => "ans_scorn", ("base" or "refuge", 0) => "ans_storm", ("base" or "refuge", 1) => "ans_bomb", ("song", 1) => "ans_rope", ("collapse", 1) => "ans_sealed", ("song" or "song_spreads", 0) => "ans_song",
            ("collapse_knock" or "fever" or "fever_list" or "song_place" or "dockstrike" or "dockstrike_fire" or "barracks_rifles" or "slingblades" or "feud" or "carver" or "heirloom" or "pitvipers", 1) or ("deserter", 0) => "ans_grim",
            ("oath" or "truce" or "guest" or "stranger" or "collapse" or "collapse_knock" or "song_place" or "captain" or "captain_flies" or "captain_sails" or "laurel" or "barracks" or "fever" or "fever_list" or "feud" or "bloodprice" or "bloodprice_child" or "dockstrike" or "dockstrike_fire" or "institute" or "sect" or "obsidians", 0) or ("barracks_watch" or "collapse_gift", _) or ("base" or "refuge" or "quarrel", 2) => "ans_warm",
            ("truce" or "guest" or "oath" or "stranger", _) or ("base" or "refuge", 3) => "ans_door", _ => "ans_sign",
        }, 9); if (paid) Sfx.Play("ans_coins", -3, wait: .15f);
    }

    // ------------------------------------------------------------ the turn

    /// <summary>A province is chosen: the same click, with a tone for whoever holds it.</summary>
    void SaySelect(int region)
    {
        if (region < 0) { Say("ui_land_free", 1, -6); return; } int owner = V.Regions[region].Owner; Say(owner == V.Seat ? "ui_land_own" : owner == Region.Minor ? "ui_land_free" : owner == Region.Rebels ? "ui_land_rising" : "ui_land_foe", 1);
    }
    /// <summary>The replay is over, and the player sees the numbers of the new turn. What has changed is heard one thing after another, the most urgent one alone.</summary>
    void Dawn()
    {
        Unsay(); Feel(); if (V.Over) return; bool first = dawns++ == 0, busy = Waiting != null; if (!first) Sfx.Play("ui_turn", busy ? -5 : 0);
        if (purses.TryGetValue(V.Seat, out var was)) { double change = V.Me.Credits - was.Credits + (V.Me.Standing - was.Standing) * 2; if (Math.Abs(change) >= 1) Tell(change > 0 ? "ui_more" : "ui_less", .35f); } purses[V.Seat] = (V.Me.Credits, V.Me.Standing); var threats = Get<HudWorlds>().Warned(); if (threats.Except(alarms.GetValueOrDefault(V.Seat, [])).Any()) Tell("ui_radar", .7f); alarms[V.Seat] = threats;
        var claimant = V.Rivals.Where(r => r.Alive && r.Claiming).MinBy(r => r.ClaimHold - r.ClaimTurns); int left = V.ClaimHold - V.Me.ClaimTurns; string now = claimant != null ? "rival " + claimant.Seat : V.Me.Claiming ? "mine" : Checker.ClaimProblem(V) == null ? "open" : ""; bool fresh = goals.GetValueOrDefault(V.Seat, "") != now; goals[V.Seat] = now; float at = busy ? 4.2f : first ? 3.2f : 1.7f;
        // The place among the Houses is counted in provinces, which everybody can see.
        int place = V.Rivals.Count(r => r.Alive && r.Regions > V.Mine.Count()); bool known = stood.TryGetValue(V.Seat, out var old); stood[V.Seat] = (place, V.RisingPublic);
        if (claimant != null) { if (fresh) Tell("ui_rival_claims", at); else Tell("ui_drum", at, pitch: claimant.ClaimHold - claimant.ClaimTurns <= 1 ? .8f : .9f); }
        else if (now == "mine" && fresh) Loud("fare_claim", 6);
        else if (now == "mine") for (int i = 0; i < Math.Clamp(left, 1, 4); i++) Tell("ui_drum", at + i * .62f, -i);
        else if (now == "open" && fresh) Tell("ui_reach", at);
        else if (known && V.RisingPublic && !old.Rising) Loud("fare_rising", 5);
        else if (known && place < old.Place) Loud("fare_standing", 3);
        void Loud(string name, float room) { Tell(name, at, -2); Music.Aside(at + room); }
    }
    /// <summary>What Dawn has to say, one thing after another. All of it ends when the turn is given or the match is left.</summary>
    void Tell(string name, float wait, float db = 0, float pitch = 1) { if (Sfx.Play(name, db, pitch, wait: wait, gap: .3f) is { } v) told.Add(v); }
    void Unsay() { foreach (var v in told) v.Stop(.15f); told.Clear(); }
    readonly List<Voice> told = [];
    public override void _ExitTree() { Unsay(); Match.Leave(); }
    /// <summary>The music that fits how things stand for this player. It is chosen once a turn, after the replay, so that it never tells the news before the news does.</summary>
    void Feel()
    {
        if (V.Over) { Music.Mood(V.Winner < 0 ? "ashes" : V.Winner == V.Seat || !V.Rivals.All(r => !r.Human) ? "victory" : "defeat", 2.5f, 8.3f); return; }   // it waits for the fanfare
        int mine = V.Mine.Count(); var rivals = V.Rivals.Where(r => r.Alive).ToList();
        Music.Mood(rivals.Any(r => r.Claiming) ? "threat" : V.Me.Claiming ? "claim" : V.RisingPublic && V.RebelRegions * 2 >= V.RebelLimit ? "rising" : mine <= 2 && V.History.Any(c => c.Held[V.Seat] >= 4) ? "last"
            : Checker.ClaimProblem(V) == null || V.IsMine(V.Throne) && mine >= V.ClaimRegions - 1 || rivals.Count == 1 && rivals[0].Regions <= 2 ? "claim" : rivals.Any(r => r.Relation == Relation.War) ? "war" : "court", 3.5f);
    }
    /// <summary>The match is over. The fanfare is heard once, and then the music of what remains.</summary>
    public void Fanfare()
    {
        if (played) return; played = true; Feel(); Music.Aside(6); bool won = V.Winner == V.Seat || V.Winner >= 0 && V.Rivals.Any(r => r.Human);
        Tell(V.Winner < 0 ? "end_cold" : won ? "end_good" : "end_bad", .25f);
    }
    bool played;
    /// <summary>The short melody of a House.</summary>
    public static string Motif(HouseId h) => "house_" + h.ToString().ToLowerInvariant();
}
