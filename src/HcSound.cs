using Godot;
using RedRising.Rules;
using Signal = RedRising.Rules.Signal;

namespace RedRising;

/// <summary>What the HC sounds like: which air a picture has, who speaks, and how heavy a story is.</summary>
public static class HcSound
{
    public static string Of(Channel c) => c.ToString().ToLowerInvariant();
    /// <summary>The air behind a picture of the HC. Footage is the name of the file, because the one that is shown is often a relative of the one that was asked for.</summary>
    public static string View(string footage) => footage.Split('_') is var p && p[0] == "place" && p.Length > 1 && int.TryParse(p[1], out int r) && r < Lore.Regions.Length ? Lore.Regions[r].Satellite || Lore.Regions[r].World == World.Belt ? "hc_view_ship" : "hc_view_market" : p[0] switch
    {
        "battle" or "rain" => "hc_view_battle", "uprising" or "raid" or "strike" => "hc_view_riot", "boarding" or "mutiny" => "hc_view_ship", "massacre" or "gallows" or "ash" => "hc_view_grave", "duel" or "circuit" => "hc_view_arena", "triumph" or "praetorians" or "ceremony" => "hc_view_parade",
        "gala" or "drama" or "guest" or "treaty" or "bribe" => "hc_view_feast", "senate" or "throne" or "address" or "kneel" or "oath" or "reform" => "hc_view_senate", "fleet" or "ships" or "docks" or "contact" => "hc_view_docks", "mine" or "base" or "refuge" => "hc_view_mine", "ice" or "weather" => "hc_view_ice",
        "legions" => "hc_view_camp", "plague" or "relief" => "hc_view_ward", "market" or "advert" => "hc_view_market", "terraform" => "hc_view_works", "pirate" => "hc_view_carrier", _ => "",
    };
    /// <summary>What rings under a headline that everybody will remember, or nothing.</summary>
    public static string Toll(Story s) => s.Key switch
    {
        "fallen" or "hostage killed" or "duel death" or "uprising massacre" or "mines gas" or "base bomb" => "hc_news_mourning", "ironrain" or "worldtaken" or "triumph bread" or "triumph chains" or "end claim" or "end conquest" or "end standing" or "base storm" => "hc_news_glory",
        "claimed" or "claimed failed" or "praetorians" or "base rise" or "triumph failed" => "hc_news_alarm", "public" or "screens steal" or "truth ours" or "truth rising" or "end rising" => "hc_news_rising", "betrayal" when s.Yours => "hc_news_scandal", _ => "",
    };
    /// <summary>How a story of the replay is announced. For the player it is good or bad, for everybody else it is only news.</summary>
    public static string Note(PlayerView v, Happening h)
    {
        bool mine = h.Attacker == v.Seat, against = h.Defender == v.Seat; switch (h.Kind)
        {
            case HappeningKind.Fallen: return "hc_news_mourning"; case HappeningKind.Betrayal or HappeningKind.Hostage: return "hc_note_cold"; case HappeningKind.Truce or HappeningKind.Oath: return "hc_note_calm"; case HappeningKind.Uprising or HappeningKind.Mines: return "hc_note_uneasy"; case HappeningKind.Screens: return "";
            case HappeningKind.WarDeclared: return "hc_note_war";
        }
        return mine ? h.Success ? "hc_note_good" : "hc_note_bad" : against ? h.Success ? "hc_note_bad" : "hc_note_good" : h.Kind is HappeningKind.Battle or HappeningKind.IronRain or HappeningKind.Fleet or HappeningKind.Docks ? "hc_note_war" : "";
    }
    public static Voice? Speaks(string who, float db = 0) => who != "" && Sfx.Known("hc_voice_" + who) ? Sfx.Loop("hc_voice_" + who, db, .25f) : null;
}

/// <summary>The sound of the great HC. The box says when its signs, plates and break-ins come, because its picture has a clock of its own.</summary>
public partial class HcScreen
{
    Voice? hum, grain, carrier, view, speech, sting, burst; (Story? Of, Voice? Now) toll; readonly List<Voice> shots = []; string air = ""; Channel? heard; Story? told; bool tuning, begun, spoken; float since, talk; readonly HashSet<Story> tolled = []; readonly HashSet<string> beds = [];

    void Wake()
    {
        Sfx.Play("hc_open"); hum = Sfx.Loop("hc_hum", 0, 1.4f); grain = Sfx.Loop("hc_static", 0, .01f); grain?.Fade(0, .01f); TreeExiting += Sleep; bar.Toggle = Catch; box.Pressed += Catch;
        foreach (var c in Hc.Channels)
        {
            var f = box.Face(c); f.Signs = () => { sting?.Stop(.06f); sting = Sfx.Play("hc_sting_" + HcSound.Of(c), Calm); }; f.Breaks = on => { if (c != now.Channel) return; burst?.Stop(.12f); burst = Sfx.Play(on ? "hc_break_in" : "hc_break_end"); if (on) { speech?.Stop(.1f); speech = null; Music.Aside(4.2f); } };
            f.Plates = () => { if (c != now.Channel || facts.Signal == Signal.Black) return; Sfx.Play("hc_plate_" + HcSound.Of(c), Calm, gap: .12f); if (HcSound.Toll(now) is var heavy && heavy != "" && tolled.Add(now)) toll = (now, Sfx.Play(heavy, wait: .3f)); };
        }
    }
    /// <summary>While the program runs by itself and nobody touches anything, it steps back a little.</summary>
    float Calm => runs && told != null ? -4 : 0;
    /// <summary>What comes a moment later must not come any more when the HC has been closed.</summary>
    void Shot(Voice? v) { shots.RemoveAll(x => !x.Alive); if (v != null) shots.Add(v); }
    void Sleep() { foreach (var x in new[] { hum, grain, carrier, view, speech, sting, burst, toll.Now }.Concat(shots)) x?.Stop(.2f); foreach (var b in beds) Music.Back(b, 1.2f); Music.Hush("reports", 1); Sfx.Play("hc_close"); }
    void Catch() { Ears.Instead(); Sfx.Play(runs ? "hc_hold" : "hc_go"); Run(!runs); }

    /// <summary>Another story is on. A held key runs through many of them in a moment, and over the edge of a turn two come at once, so only the last one of each frame is heard.</summary>
    void Tune() { if (tuning) return; tuning = true; Callable.From(Heed).CallDeferred(); }
    void Heed()
    {
        tuning = false; if (!IsInsideTree() || now == told && heard == now.Channel) return; bool first = heard == null, other = heard != now.Channel, black = facts.Signal == Signal.Black; speech?.Stop(.12f); speech = null; if (toll.Of != now) toll.Now?.Stop(.3f);
        if (other) { sting?.Stop(.06f); burst?.Stop(.12f); burst = null; Sfx.Play("hc_turn", Calm, side: .3f, wait: first ? .18f : 0, gap: .12f); if (first && now.Channel == Channel.Net) Shot(Sfx.Play("hc_marker", wait: 1.2f)); }
        else if (!black) { Ears.Instead(); Sfx.Play("hc_cut_" + HcSound.Of(now.Channel), Calm, gap: .12f); }
        if (first && facts.Signal == Signal.Bought) Shot(Sfx.Play("hc_gift", wait: 1.5f)); string bed = black ? "hc_black" : "hc_" + HcSound.Of(now.Channel); beds.Add(bed); Music.Over(bed, bed, .8f);
        if (facts.Signal == Signal.Stolen) carrier ??= Sfx.Loop("hc_taken", 0, 2); else { carrier?.Stop(.6f); carrier = null; }
        if (told?.Turn != now.Turn && !black) Shot(Sfx.Play("hc_ticker", wait: 1.1f, gap: .5f)); (heard, told, since, begun, spoken, talk) = (now.Channel, now, other ? -.35f : 0, false, black, 0);
    }
    /// <summary>The picture gets its air, and a little later somebody speaks, for about as long as the words on the plate would take.</summary>
    void Listen(float d)
    {
        if (told == null) return; bool read = reports != null; var f = box.Face(box.Front); grain?.Fade(read ? 0 : Math.Clamp(Math.Max(f.Grain, f.Tear), 0, 1), .05f); if (read) return; since += d;
        if (!begun && since > .22f) { begun = true; string next = facts.Signal == Signal.Black ? "" : HcSound.View(Footage.Of(told)); if (next != air) { view?.Stop(.6f); view = null; air = next; if (next != "") view = Sfx.Loop(next, 0, .7f); } }
        if (!spoken && since > .8f && !f.Stolen) { spoken = true; talk = Math.Clamp((told.Headline.Length + told.Lead.Length) / 16f, 3.5f, 11); speech = HcSound.Speaks(told.Speaker); } if (speech != null && (talk -= d) <= 0) { speech.Stop(.35f); speech = null; }
    }
    /// <summary>The desk of the Politico, with all the reports, is a quiet place. The program goes on behind a closed door.</summary>
    void Desk(bool on) { Ears.Instead(); Sfx.Play(on ? "hc_papers" : "hc_papers_off"); Music.Hush("reports", on ? .25f : 1); view?.Fade(on ? 0 : 1, .25f); hum?.Fade(on ? .3f : 1, .25f); carrier?.Fade(on ? 0 : 1, .25f); if (on) { speech?.Stop(.2f); speech = null; spoken = true; sting?.Stop(.1f); burst?.Stop(.1f); toll.Now?.Stop(.2f); foreach (var s in shots) s.Stop(.1f); } }
}

/// <summary>The sound of the HC while a turn is played back. It keeps below the map, which has the guns.</summary>
public partial class HcLive
{
    Voice? sign, shows, talks; readonly Voice?[] calls = new Voice?[3]; bool talked, jolted;

    void Tune() { sign = Sfx.Play(signal == Signal.Black ? "hc_live_black" : "hc_live_open"); Music.Over(this, signal == Signal.Black ? "hc_black" : "hc_live", 1.2f); }
    /// <summary>The cut to the next story. The first one has none, because the sign of the HC ends in it.</summary>
    void Switch(bool opens, bool breaks, Channel before)
    {
        Still(.2f); if (breaks) { Sfx.Play("hc_live_break"); Music.Over(this, "hc_live_taken", .5f); } else if (wanted != form) Sfx.Play(wanted == Form.Own ? "hc_off" : "hc_on"); else if (!opens && form != Form.Own) Sfx.Play("hc_live_cut", gap: .2f);
        if (wanted == Form.Own || breaks || opens || film || channel == before) return; Sfx.Play("hc_sting_" + HcSound.Of(channel), -13, side: .5f, wait: .1f);
    }
    void Announce(Happening h, Story s, bool alone, bool word)
    {
        talked = alone || h.Kind is HappeningKind.Battle or HappeningKind.IronRain or HappeningKind.Fleet; float late = Math.Max(0, cut - .34f); if (!alone) calls[0] = Sfx.Play("hc_plate_" + HcSound.Of(channel), -7, side: -.3f, wait: late + .06f);
        if (alone || word || s.Yours) calls[1] = Sfx.Play("hc_politico", alone ? 0 : -4, side: alone ? 0 : .4f, wait: alone ? .14f : late + .46f); if (HcSound.Note(v!, h) is var n && n != "") calls[2] = Sfx.Play(n, wait: late + .26f);
    }
    void Listen()
    {
        if (!open) return; if (!talked && saying && !film && age > .5f && now is { } n) { talked = true; talks = HcSound.Speaks(taken ? "helm" : n.Story.Speaker, -5); } if (talks != null && !saying) { talks.Stop(.3f); talks = null; }
        bool jolt = taken && !first && age % 2.7f > 2.52f; if (jolt && !jolted) Sfx.Play("hc_jolt"); jolted = jolt;
    }
    void Still(float seconds) { shows?.Stop(seconds); talks?.Stop(seconds); shows = talks = null; }
    void Quit() { foreach (var x in calls) x?.Stop(.1f); }
    void Hang(bool cut, bool flies) { Still(cut ? .1f : .3f); if (cut) { sign?.Stop(.1f); Quit(); } Music.Back(this, 1.5f); if (cut || flies) Sfx.Play(cut ? "hc_live_skip" : "hc_live_close"); }
}
