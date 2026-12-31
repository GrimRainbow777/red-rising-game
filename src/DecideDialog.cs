using System.Text.RegularExpressions;
using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>
/// An event at home, or a message from another House, that needs an answer. It is played as a scene: the place and whoever brings the matter on the left,
/// the story and the answers on the right. A challenge to a duel has a stage of its own, see DuelDialog.
/// </summary>
public static partial class DecideDialog
{
    /// <summary>How a moment looks: who brings it, an icon for when nobody stands there, the province it happens in, and a light that fits the story.</summary>
    sealed record Setting(string From, string Icon, Color Tint, int Region, Scene Scene);
    const int Wide = 1240, Picture = 440, Side = 34;

    public static void Show(GameScreen g, Decision d)
    {
        var v = g.V; g.Ask(d); var ev = Worded(g, d); var rival = d.FromHouse >= 0 && d.Key != "oath" ? v.Rival(d.FromHouse) : null; var restless = v.Me.Circle.MinBy(p => p.Loyalty); var guest = d.Key == "guest" ? rival?.Circle.FirstOrDefault(p => p.Id == d.Person) : null; var look = Of(g, d, rival, restless); ulong opened = Time.GetTicksMsec();
        string story = ev.Text.Replace("{house}", rival == null ? "A rival House" : g.HouseName(rival.Seat)).Replace("{ambitious}", restless == null ? "adviser" : $"{restless.Office}, {restless.Name},");
        // Somebody who lives elsewhere as a guest cannot come in person.
        if (restless is { GuestOf: >= 0 }) story = story.Replace("asks for a moment alone", $"has sent a letter from {g.HouseName(restless.GuestOf)}");
        if (d.Someone is { } stranger) story = story.Replace("{lancer}", stranger.Name).Replace("{talent}", Lore.Talent(stranger)) + (d.FromHouse >= 0 ? $" {g.HouseName(d.FromHouse)} has already sent them away." : "");
        if (d.Region >= 0) story = story.Replace("{place}", Lore.Where(d.Region));
        if (d.Key == "truce") { int end = v.Turn + Balance.TruceTurns(v.Turns); story = story.Replace("for some time", end > v.Turns ? "for the rest of the match" : $"until turn\u00a0{end}"); }
        if (guest != null) { int end = v.Turn + Balance.GuestTruce(v.Turns, v.Me.Id); story = story.Replace("{guest}", $"{guest.Name}, their {guest.Office},").Replace("{until}", end > v.Turns ? "for the rest of the match" : $"until turn\u00a0{end}"); }

        bool duel = rival != null && Events.IsDuel(d.Key); int all = v.Me.Decisions.Count, nth = v.Me.Decisions.Count(x => g.Orders.Any(o => o.Kind == OrderKind.Answer && o.Decision == x.Id)) + 1; string count = all > 1 ? $"{nth} of {all}" : "";
        var col = g.Dialog(Wide); ((Control)col.GetParent()).AddThemeStyleboxOverride("panel", Kit.Slab(1)); col.AddThemeConstantOverride("separation", 0); Container body;
        if (duel) { col.Add(DuelDialog.Stage(v, rival!, look.Scene, look.Region, c => { Title(c, look.From, ev.Title, look.Tint, count, true); c.Add(Prose(story, 16, new("dcdcda"), 4).Centred()); })); body = col.Add(Kit.Pad(Side, 18, Side, 16)).Add(Kit.Col(14)); }
        else
        {
            var row = col.Add(Kit.Row(0)); row.Add(Stand(v, d, rival, restless, look)).Min(Picture, 560); var right = row.Add(Kit.Pad(Side, 26, Side, 16)).Grow().Add(Kit.Col(14)); body = right;
            Title(right, look.From, ev.Title, look.Tint, count, false); bool tale = story.Length > 330 || ev.Options.Length > 3; right.Add(Prose(story, tale ? 16 : story.Length < 140 ? 20 : 18, air: tale ? 4 : 7));
        }
        if (NoTruce(v, d)) body.Add(Kit.Label("One of you has made a claim. Until that is settled no truce can hold, whatever is signed here.", 16, Ui.Warn, wrap: true));
        if (d.Key == "quarrel") body.Add(Pair(v, d)); else if (rival != null && !duel) body.Add(Houses(v, rival, d.Key == "feud")); else if (d.Key == "ambition" && restless != null) body.Add(Adviser(v, restless)); else if (d.Someone is { } who) body.Add(Stranger(v, who));
        var view = g.On(d); string plan = ""; bool mercy = false; bool crowd = ev.Options.Length > 3, paid = ev.Options.Any(o => o.Price != default); Container answers = duel ? Kit.Row(14) : Kit.Col(crowd ? 7 : 8); if (duel) Fight(); else body.Add(Kit.Spring()).Grow(false, true);
        body.Add(answers);
        void Choose(int i)
        {
            // A second click on Ready, or on the battles of last turn, must not answer a question that has only just appeared.
            var o = new Order(OrderKind.Answer) { Decision = d.Id, Choice = i, Stances = i == 0 ? plan : "", Mercy = i == 0 && mercy }; if (i >= ev.Options.Length || g.Why(o) != null || Time.GetTicksMsec() - opened < 350) return; g.Answered(d, i, ev.Options[i].Price != default); g.Give(o); g.NextDecision();
        }
        void Answers()
        {
            answers.Clear(); float wide = Wide - 2 - 2 * Side - (duel ? 14 : Picture); if (duel) wide /= ev.Options.Length;
            for (int i = 0; i < ev.Options.Length; i++) { int n = i; var a = answers.Add(new AnswerRow(g, d, ev.Options[i], n, () => Choose(n), plan, mercy, wide - (paid ? 96 : 0), crowd ? 8 : 11, view?.Option == i)); if (duel) a.Grow(); }
        }
        Answers();
        // The defender chooses with the answer. Nobody tells them what the challenger has planned.
        void Fight()
        {
            if (v.Me.Holder(Office.Heir) is not { } mine || rival!.Circle.Serving(Office.Heir) is not { } theirs) return; var room = body.Add(Kit.Col(0)); Pick();
            void Pick() { room.Clear(); room.Add(new StancePicker(mine, theirs, d.Key == "duel", plan, mercy, (s, m) => { (plan, mercy) = (s, m); Pick(); Answers(); }, Ui.Ink(rival.Id))); }
        }
        void Aside() => g.Fold(look.Icon, look.Tint, ev.Title, "Return to the decision", g.NextDecision);
        var foot = body.Add(Kit.Pad(-14, 0, 0, 0)).Add(Kit.Row(20)); foot.Add(Kit.Button("Look at the map first", Aside, tip: "Look at the map first\nThe question waits in a small bar until you return to it. The turn cannot end before you have answered.\nEsc", look: Look.Ghost, icon: "map")).Mid(); if (view is { } word) foot.Add(new CounselLine(g, word.Said));
        body.Add(new Keys(k => { if (k == Key.Escape) Aside(); else if (k is >= Key.Key1 and <= Key.Key4) Choose((int)(k - Key.Key1)); else if (k is >= Key.Kp1 and <= Key.Kp4) Choose((int)(k - Key.Kp1)); else return false; return true; }));
    }

    /// <summary>The event with the names of those whom it is about this time, in the story and in the answers.</summary>
    public static EventInfo Worded(GameScreen g, Decision d)
    {
        var ev = Events.Of(d.Key); if (d.Key is not ("quarrel" or "feud")) return ev; string In(string text) => Events.Fill(text, d, g.V.Me, g.HouseName);
        return ev with { Text = In(ev.Text), Options = [.. ev.Options.Select(o => o with { Label = In(o.Label), Hint = In(o.Hint) })] };
    }

    /// <summary>Who brings the matter, and its title over a band of ticks.</summary>
    static void Title(Container c, string from, string title, Color tint, string count, bool middle)
    {
        var words = c.Add(Kit.Col(4)); var top = words.Add(Kit.Row(12)); var l = top.Add(Kit.Label(from, 16, tint.S < .12f ? Ui.Dim : tint.Lightened(.1f), Ui.Medium)).Grow();
        if (count != "") { top.Add(Kit.Label(count, 17, Ui.Text, Ui.CondSemi)).Tip("More than one matter waits for your answer this turn."); if (middle) l.Text = from + ", "; }
        var name = words.Add(Kit.Label(title, 32, Ui.Text, Ui.Title, true)); if (!middle) { words.Add(Kit.Gap(2)); words.Add(Kit.Ticks()); return; }
        name.HorizontalAlignment = HorizontalAlignment.Center; if (count == "") l.HorizontalAlignment = HorizontalAlignment.Center; else { l.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; top.Alignment = BoxContainer.AlignmentMode.Center; top.AddThemeConstantOverride("separation", 0); }
    }

    static Setting Of(GameScreen g, Decision d, RivalView? rival, Person? restless)
    {
        var v = g.V; var dust = Ui.Of(v.Me.Id);
        // The picture shows a province of the player that fits the story.
        int Mine(Func<RegionInfo, double> best) => v.Mine.Select(r => Lore.Regions[r.Id]).OrderBy(r => r.Satellite).ThenByDescending(best).FirstOrDefault()?.Id ?? Lore.Agea;
        Setting Make(string from, string icon, Color tint, int region, Vector3 sun, Func<Scene, Scene>? more = null) { var s = Scene.Over(region, sun); return new(from, icon, tint, region, more?.Invoke(s) ?? s); }
        if (rival != null)
        {
            var tint = Ui.Ink(rival.Id); int home = Seat(v, rival); string name = g.HouseName(rival.Seat);
            return d.Key == "feud" ? Make($"Blood between you and {name}", "mourning", tint, home, Scene.Low, s => s with { Wash = new(tint, .3f) }) : Events.IsDuel(d.Key) ? Make(name + " calls you out", "duel", tint, home, Scene.Low, s => s with { Wash = new(tint, .5f) }) : Make("An envoy from " + name, d.Key == "guest" ? "guest" : "truce", tint, home, Scene.Behind, s => s with { Wash = new(tint, .3f), Dawn = .9f, Lamps = 1 });
        }
        if (d.Someone is { } who) return Make("In the middle of a feast", "oath", Ui.Of(Caste.Gold), Mine(r => r.Influence), Scene.Night, s => s with { Lamps = 2.6f, Wash = new(Ui.Of(Caste.Gold), .25f) });
        int mine = Mine(r => r.Helium), trade = Mine(r => r.Credits), seat = Mine(r => r.Influence); var red = Ui.RebelRed;
        return d.Key switch
        {
            "collapse" => Make("A report from the mines", "tunnel", Ui.Of(Caste.Red).Lightened(.1f), mine, Scene.Low),
            "song" => Make("A report from the Common", "song", Ui.Of(Caste.Red).Lightened(.1f), mine, Scene.Night, s => s with { Lamps = 2.4f }),
            "ledger" => Make("Your Coppers ask for an hour", "copper", Ui.Of(Caste.Copper).Lightened(.1f), trade, Scene.Day),
            "captain" => Make("A report from the fleet", "blue", Ui.Of(Caste.Blue), trade, Scene.Behind, s => s with { Rise = .5f, Shift = .2f, Lamps = 2, Dawn = .6f }),
            "barracks" => Make("A visitor from the barracks", "legion", Ui.Of(Caste.Gray).Lightened(.1f), seat, Scene.Low with { X = .85f }),
            "gala" => Make("From the oldest families", "gold", Ui.Of(Caste.Gold), seat, Scene.Night, s => s with { Lamps = 2.6f, Wash = new(Ui.Of(Caste.Gold), .2f) }),
            "heirloom" => Make("A dispute in your hall", "rivals", Ui.Of(Caste.Gold), seat, Scene.Day),
            "pirate" => Make("An unlawful broadcast", "signal", red.Lightened(.2f), trade, Scene.Night, s => s with { Lamps = 2.4f, Wash = new(red, .7f) }),
            "quarterly" => Make("A sealed letter from Luna", "letter", Ui.Text, Lore.Citadel, Scene.Day),
            "ambition" => Make("Your inner circle", restless?.Office.ToString().ToLowerInvariant() ?? "circle", dust, seat, Scene.Low),
            "dockstrike" => Make("A report from the docks", "strike", Ui.Of(Caste.Silver), trade, Scene.Behind, s => s with { Rise = .5f, Shift = -.2f, Lamps = 2, Dawn = .6f }),
            "deserter" => Make("Word from the cells", "cells", red.Lightened(.2f), mine, Scene.Night, s => s with { Lamps = 1.6f, Wash = new(red, .45f) }),
            "laurel" => Make("A report from the mines", "law_laurel", Ui.Of(Caste.Red).Lightened(.1f), mine, Scene.Low),
            "pitvipers" => Make("A question from the overseers", "vipers", Ui.Of(Caste.Red).Lightened(.1f), mine, Scene.Night, s => s with { Lamps = 1.8f }),
            "carver" => Make("A quiet word from your Grays", "carver", Ui.Of(Caste.Copper).Lightened(.1f), trade, Scene.Night, s => s with { Lamps = 2.4f }),
            "institute" => Make("A bannerman asks to see you alone", "gold", Ui.Of(Caste.Gold), seat, Scene.Day),
            "obsidians" => Make("A ship from the ice", "warband", Ui.Text, seat, Scene.Behind, s => s with { Dawn = .8f, Lamps = 1 }),
            "bloodprice" => Make("A family in mourning", "mourning", Ui.Of(Caste.Gold), seat, Scene.Low),
            "shortweight" => Make("A report from the docks", "shortweight", Ui.Of(Caste.Silver), trade, Scene.Behind, s => s with { Rise = .5f, Shift = -.2f, Lamps = 2, Dawn = .6f }),
            "sect" => Make("A report from the fleet", "law_sect", Ui.Of(Caste.Blue), trade, Scene.Behind, s => s with { Rise = .5f, Shift = .2f, Lamps = 2, Dawn = .6f }),
            "opera" => Make("An evening at the opera", "opera", Ui.Of(Caste.Gold), seat, Scene.Night, s => s with { Lamps = 2.6f, Wash = new(Ui.Of(Caste.Gold), .2f) }),
            "fever" => Make("Your Yellows need an answer", "yellow", dust, mine, Scene.Night, s => s with { Lamps = 2.2f }),
            "base" => Make("Your informants have found something", "hideout", red.Lightened(.2f), d.Region >= 0 ? d.Region : mine, Scene.Night, s => s with { Lamps = 1.6f, Wash = new(red, .6f) }),
            "refuge" => Make("Your informants have found a door", "hidden_city", red.Lightened(.2f), d.Region >= 0 ? d.Region : mine, Scene.Night, s => s with { Lamps = 3, Wash = new(Ui.Warn, .35f) }),
            "luxury" => Make("A gift from Luna", "silver", Ui.Of(Caste.Silver), seat, Scene.Behind, s => s with { Dawn = .8f, Lamps = 1 }),
            "stranger" => Make("Somebody asks for shelter", "stranger", dust, seat, Scene.Night, s => s with { Lamps = 1.6f }),
            "quarrel" => Make("Your inner circle", "circle", dust, seat, Scene.Low),
            // What comes back from an earlier answer says so, before it says anything else.
            "captain_sails" => Make("Weeks later, from the fleet", "blue", Ui.Of(Caste.Blue), trade, Scene.Behind, s => s with { Rise = .5f, Shift = .2f, Lamps = 2, Dawn = .6f }),
            "captain_flies" => Make("Weeks later, from the patrols", "blue", Ui.Of(Caste.Blue), trade, Scene.Behind, s => s with { Rise = .5f, Shift = .2f, Lamps = 2, Dawn = .6f }),
            "collapse_gift" => Make("Weeks later, from the ninth level", "tunnel", Ui.Of(Caste.Red).Lightened(.1f), mine, Scene.Low),
            "collapse_knock" => Make("Weeks later, from the ninth level", "tunnel", red.Lightened(.2f), mine, Scene.Night, s => s with { Lamps = 1.6f }),
            "ledger_again" => Make("Weeks later, in your chancery", "copper", Ui.Of(Caste.Copper).Lightened(.1f), trade, Scene.Day),
            "ledger_verdict" => Make("Weeks later, from the courts", "copper", Ui.Of(Caste.Copper).Lightened(.1f), trade, Scene.Low),
            "song_spreads" => Make("Weeks later, from the Common", "song", Ui.Of(Caste.Red).Lightened(.1f), mine, Scene.Night, s => s with { Lamps = 2.4f }),
            "song_place" => Make("Weeks later, from the mines", "song", red.Lightened(.2f), mine, Scene.Low),
            "barracks_watch" => Make("Weeks later, a visitor you know", "legion", Ui.Of(Caste.Gray).Lightened(.1f), seat, Scene.Low with { X = .85f }),
            "barracks_rifles" => Make("Weeks later, from the barracks", "legion", Ui.Of(Caste.Gray).Lightened(.1f), seat, Scene.Night, s => s with { Lamps = 1.8f }),
            "bloodprice_child" => Make("Months later, at your own gate", "mourning", Ui.Of(Caste.Gold), seat, Scene.Low),
            "quarterly_interest" => Make("A second letter from Luna", "letter", Ui.Text, Lore.Citadel, Scene.Day),
            "dockstrike_fire" => Make("Weeks later, from the docks", "strike", red.Lightened(.2f), trade, Scene.Night, s => s with { Lamps = 1.8f, Wash = new(red, .4f) }),
            "fever_list" => Make("When the fever was over", "plague", dust, mine, Scene.Low),
            "slingblades" => Make("A report from the streets", "slingblade", red.Lightened(.2f), trade, Scene.Low, s => s with { Wash = new(red, .45f) }),
            _ => Make("Your House must answer", "letter", dust, seat, Scene.Day),
        };
    }

    // ------------------------------------------------------------ who it is about

    /// <summary>The face of whoever brings the matter, or null when nobody stands there, as with a pirate broadcast.</summary>
    static TextureRect? Speaker(PlayerView v, Decision d, RivalView? rival, Person? restless, int size)
    {
        if (rival?.Circle.FirstOrDefault(p => p.Id == d.Person) is { } guest && d.Key == "guest") return Portrait.Of(guest, rival.Id, size, Temper.Doubtful);
        if (rival != null && d.Key != "feud") return rival.Circle.FirstOrDefault(p => p.Office == Office.Politico) is { } envoy ? Portrait.Of(envoy, rival.Id, size, Temper.Doubtful) : null;
        if (d.Key == "feud") return Portrait.Of("white", 2, size, Temper.Doubtful); if (d.Someone is { } stranger) return Portrait.Stranger(stranger, size);
        return d.Key == "ambition" && restless != null ? Portrait.Of(restless, v.Me.Id, size) : Brings(d.Key) is { } w ? Portrait.Of(w.Color, Other(w.Color), size, w.Mood) : null;
        // Nobody comes with the face of somebody who has knelt to this House. Whoever comes back has the same face as the first time.
        int Other(string color)
        {
            int first = d.Key switch { "ledger_verdict" or "bloodprice_child" => 3, "captain" or "captain_sails" or "barracks" or "barracks_watch" or "ledger" or "ledger_again" or "quarterly" or "quarterly_interest" => v.Salt % 4 + d.Key.Split('_')[0].Length, _ => d.Id + d.Key.Length };
            return Enumerable.Range(first, 4).FirstOrDefault(n => v.Me.Everyone.All(p => p.Face != Portrait.Any(color, n)), first);
        }
    }
    static (string Color, Temper Mood)? Brings(string key) => key switch
    {
        "collapse" or "song" or "pitvipers" or "deserter" => ("red", Temper.Doubtful), "laurel" => ("red", Temper.Hostile), "dockstrike" => ("orange", Temper.Hostile), "ledger" or "quarterly" => ("copper", Temper.Doubtful),
        "collapse_knock" or "song_spreads" => ("red", Temper.Doubtful), "collapse_gift" => ("red", Temper.Loyal), "song_place" => ("copper", Temper.Doubtful), "dockstrike_fire" => ("orange", Temper.Hostile), "ledger_again" or "quarterly_interest" => ("copper", Temper.Doubtful), "ledger_verdict" => ("silver", Temper.Doubtful),
        "captain_sails" => ("blue", Temper.Loyal), "captain_flies" => ("blue", Temper.Doubtful), "barracks_watch" => ("gray", Temper.Loyal), "barracks_rifles" => ("gray", Temper.Doubtful), "bloodprice_child" => ("gold", Temper.Hostile), "fever_list" => ("yellow", Temper.Doubtful), "feud" => ("white", Temper.Doubtful),
        "captain" or "sect" => ("blue", Temper.Doubtful), "barracks" or "slingblades" or "base" or "refuge" => ("gray", Temper.Doubtful), "carver" => ("violet", Temper.Doubtful), "opera" => ("violet", Temper.Loyal), "gala" => ("gold", Temper.Loyal),
        "heirloom" or "bloodprice" => ("gold", Temper.Hostile), "institute" => ("gold", Temper.Doubtful), "luxury" => ("silver", Temper.Loyal), "stranger" => ("gold", Temper.Doubtful), "obsidians" => ("obsidian", Temper.Doubtful), "shortweight" => ("silver", Temper.Hostile), "fever" => ("yellow", Temper.Doubtful), _ => null,
    };
    /// <summary>The name on the plate under the picture, and the Sigil or badge beside it.</summary>
    static (string Name, string Rank, string Sigil) Called(PlayerView v, Decision d, RivalView? rival, Person? restless)
    {
        if (d.Key == "quarrel") return (string.Join(" and ", Both(v, d).Select(FirstName)), "Your " + string.Join(" and your ", Both(v, d).Select(p => p.Office)), "gold");
        if (rival != null && d.Key != "feud") { var p = rival.Circle.FirstOrDefault(p => p.Id == d.Person && d.Key == "guest") ?? rival.Circle.FirstOrDefault(p => p.Office == Office.Politico); return (p?.Name ?? "House " + Lore.Of(rival.Id).Name, p == null ? "" : $"{p.Office} of House {Lore.Of(rival.Id).Name}", rival.Id.ToString().ToLowerInvariant()); }
        if (d.Someone is { } s) return (s.Name, "A lancer without a House", "gold"); if (d.Key == "ambition" && restless != null) return (restless.Name, $"Your {restless.Office}", "gold");
        if (Brings(d.Key) is not { } w) return ("", "", ""); string who = d.Key switch
        {
            "feud" => "An old White", "collapse_gift" => "One of the forty", "collapse_knock" => "A Helldiver", "song_spreads" => "A Red of the Common", "song_place" => "An overseer", "dockstrike_fire" => "A docker who saw nothing", "ledger_again" => "Your first auditor", "ledger_verdict" => "The youngest daughter", "quarterly_interest" => "A Copper from Luna",
            "captain_sails" => "The captain", "captain_flies" => "An officer of your patrols", "barracks_watch" => "The centurion", "barracks_rifles" => "A quartermaster", "bloodprice_child" => "The other child", "fever_list" => "A Yellow who could not sleep",
            "collapse" or "pitvipers" => "A headTalk of the mines", "song" => "A Red of the Common", "deserter" => "A courier in chains", "laurel" => "A Helldiver", "dockstrike" => "A docker", "ledger" => "Your first auditor", "quarterly" => "A Copper from Luna", "captain" => "The captain", "sect" => "A young pilot",
            "barracks" => "A centurion", "slingblades" => "A sergeant of the watch", "base" or "refuge" => "One of your informants", "carver" => "The carver", "opera" => "The composer", "gala" => "The host of the night", "heirloom" => "A bannerman", "bloodprice" => "The family of the dead", "institute" => "A bannerman", "luxury" => "A Silver from Luna", "stranger" => "A stranger", "obsidians" => "One of the clans of the ice", "shortweight" => "An owner of cargo", "fever" => "Your first physician", _ => "",
        };
        return (who, d.Key == "feud" ? "Came on foot, and alone" : GameScreen.Upper(w.Color), w.Color);
    }

    /// <summary>The left half of the scene: the place from edge to edge, whoever has come in front of it, and their name on a plate at the foot.</summary>
    static Control Stand(PlayerView v, Decision d, RivalView? rival, Person? restless, Setting look)
    {
        const int face = 296, plate = 62; var all = new Control { ClipContents = true, MouseFilter = Control.MouseFilterEnum.Pass }; var (name, rank, sigil) = Called(v, d, rival, restless); var hue = rival != null && d.Key != "feud" ? Ui.Of(rival.Id) : sigil == "" ? look.Tint : Hue(sigil); var portrait = Speaker(v, d, rival, restless, face); if (portrait is Niche { Bare: true }) { portrait.Free(); portrait = null; }
        // What has happened is seen above whoever tells of it. When nobody stands there, the picture has the whole room.
        all.Add(new ColorRect { Color = new("0b0c0e") }.Quiet()).Fill();
        if (Film(Shows(d.Key)) is { } film) { all.Add(film).Fill(); if (portrait != null) { film.AnchorBottom = .66f; Melt(film, .02f, .62f, 0, true); } else all.Add(Shade(new(0, 0, 0, 0), new(0, 0, 0, .55f), true)).Fill(); } else Backdrop(all, look.Region, look.Scene, .5f);
        // Two who quarrel stand there together, and look at each other rather than at the player.
        if (d.Key == "quarrel") foreach (var (p, n) in Both(v, d).Select((p, n) => (p, n)))
        {
            const int half = 214; var one = all.Add(Portrait.Of(p, v.Me.Id, half, Temper.Hostile).Facing(n == 0)).Quiet(); one.SetAnchorsPreset(Control.LayoutPreset.CenterBottom); int x = n == 0 ? -half - 1 : 1;
            (one.OffsetLeft, one.OffsetRight, one.OffsetTop, one.OffsetBottom) = (x, x + half, -plate - half * 1.2f, -plate);
        }
        if (portrait != null)
        {
            var p = all.Add(portrait.Facing(true)).Quiet(); p.SetAnchorsPreset(Control.LayoutPreset.CenterBottom); (p.OffsetLeft, p.OffsetRight, p.OffsetTop, p.OffsetBottom) = (-face / 2, face / 2, -plate - face * 1.2f, -plate);
        }
        if (name != "")
        {
            var bar = all.Add(new PanelContainer()).Quiet(); bar.SetAnchorsPreset(Control.LayoutPreset.BottomWide); (bar.OffsetTop, bar.OffsetBottom) = (-plate, 0); bar.AddThemeStyleboxOverride("panel", Kit.Shared("lower third", () => Ui.Box(Ui.Silver))); var row = bar.Add(Kit.Row(0)).Quiet();
            var field = row.Add(new PanelContainer()).Quiet().Min(plate); field.AddThemeStyleboxOverride("panel", Ui.Box(hue)); var sign = field.Add(Kit.Icon(sigil, 34, Ui.Onyx)); sign.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            var words = row.Add(Kit.Pad(16, 0, 12, 0)).Quiet().Grow().Add(Kit.Col(0)).Quiet().Mid(); words.Add(Kit.Label(name, 18, Ui.Onyx, Ui.Bold).Within(Picture - plate - 34, 14)).Quiet(); if (rank != "") words.Add(Kit.Label(rank, 15, new("3c3e43"))).Quiet();
        }
        else if (portrait == null && d.Key != "quarrel") { var sign = all.Add(new TextureRect { Texture = look.Icon == "signal" ? Ui.Crest("rising") : Ui.Icon(look.Icon), Modulate = look.Icon == "signal" ? Colors.White : look.Tint, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps }.Quiet()); sign.SetAnchorsPreset(Control.LayoutPreset.Center); (sign.OffsetLeft, sign.OffsetRight, sign.OffsetTop, sign.OffsetBottom) = (-110, 110, -110, 110); }
        var edge = all.Add(new ColorRect { Color = Ui.Line }.Quiet()); edge.SetAnchorsPreset(Control.LayoutPreset.RightWide); edge.OffsetLeft = -1; return all;
    }
    /// <summary>The picture of the matter itself. Those that have none show a province of the House.</summary>
    static string Shows(string key) => key switch
    {
        "truce" => "treaty", "guest" => "guest", "oath" => "kneel", "collapse" => "mine_1", "song" => "gallows", "ledger" => "market_2", "captain" => "fleet_2", "barracks" => "legions_1", "gala" => "gala", "heirloom" => "throne", "pirate" => "pirate", "luxury" => "place_16", "quarterly" => "address", "ambition" => "bribe",
        "dockstrike" => "strike_2", "deserter" => "raid", "laurel" => "relief", "pitvipers" => "mine_2", "carver" => "market_1", "institute" => "ceremony", "obsidians" => "ice", "stranger" => "weather", "bloodprice" => "duel_2", "shortweight" => "docks_1", "sect" => "docks_2", "opera" => "drama", "fever" => "plague",
        "slingblades" => "massacre", "base" => "base", "refuge" => "refuge", "quarrel" => "throne", "feud" => "duel_1", "captain_sails" => "fleet_1", "captain_flies" => "ships_2", "collapse_gift" => "mine_2", "collapse_knock" => "mine_1", "ledger_again" => "market_2", "ledger_verdict" => "senate_2", "song_spreads" => "strike_1", "song_place" => "gallows",
        "barracks_watch" => "legions_2", "barracks_rifles" => "raid", "bloodprice_child" => "duel_2", "quarterly_interest" => "docks_1", "dockstrike_fire" => "uprising_2", "fever_list" => "plague", _ => "",
    };
    /// <summary>The place where something happens: its picture when there is one, and otherwise the land as it looks from the sky.</summary>
    public static void Backdrop(Control all, int region, Scene scene, float dim, string film = "")
    {
        if (Film(film) is { } shot) { shot.Modulate = new(.85f, .85f, .87f); all.Add(shot).Fill(); all.Add(Shade(new(0, 0, 0, .1f), new(0, 0, 0, dim), true)).Fill(); return; }
        if (Sight(region) is { } sight) { float night = scene.Sun.Z < 0 ? .55f : .85f; sight.Modulate = new(night, night, night * 1.06f); all.Add(sight).Fill(); if (scene.Wash.A > 0) all.Add(new ColorRect { Color = new(scene.Wash, scene.Wash.A * .22f) }.Quiet()).Fill(); } else all.Add(new Vista(scene)).Fill();
        all.Add(Shade(new(0, 0, 0, .1f), new(0, 0, 0, dim), true)).Fill();
    }
    static Color Hue(string color) => color switch
    {
        "gold" => Ui.Of(Caste.Gold), "silver" => Ui.Of(Caste.Silver), "copper" => Ui.Of(Caste.Copper), "blue" => Ui.Of(Caste.Blue), "gray" => Ui.Of(Caste.Gray), "red" => Ui.Of(Caste.Red), "orange" => new("f0953a"), "violet" => new("b48ae8"), "yellow" => new("e4cf5a"), "obsidian" => new("8f949e"), _ => new("d9dadd"),
    };

    // ------------------------------------------------------------ what the player should know before the answer

    static PanelContainer Facts(out VBoxContainer col) { var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Pass }; p.AddThemeStyleboxOverride("panel", Kit.Shared("facts", () => { var s = Ui.Box(Colors.Transparent, 0); s.BorderColor = Ui.Faint; s.BorderWidthTop = s.BorderWidthBottom = 1; s.ContentMarginTop = s.ContentMarginBottom = 12; return s; })); col = p.Add(Kit.Col(8)); return p; }
    /// <summary>Both Houses side by side, with what they hold and how they are seen between them.</summary>
    static Control Houses(PlayerView v, RivalView r, bool feud = false)
    {
        var p = Facts(out var col); var row = col.Add(Kit.Row(18)); row.Add(Kit.Badge(v.Me.Id, 88)); Name("You", "House " + Lore.Of(v.Me.Id).Name, Ui.Ink(v.Me.Id), HorizontalAlignment.Left);
        var grid = row.Add(new GridContainer { Columns = 3 }).Mid(); grid.AddThemeConstantOverride("h_separation", 14); grid.AddThemeConstantOverride("v_separation", 2);
        foreach (var (a, what, b) in new[] { (v.Mine.Count(), "provinces", r.Regions), ((int)Math.Floor(v.Me.Standing + 1e-6), "standing", (int)Math.Floor(r.Standing + 1e-6)) }) { grid.Add(Kit.Label($"{a}", 26, a >= b ? Ui.Text : Ui.Dim, Ui.CondBold)).Right().Min(40); grid.Add(Kit.Label(what, 15, Ui.Dim).Centred()).Min(76); grid.Add(Kit.Label($"{b}", 26, b >= a ? Ui.Text : Ui.Dim, Ui.CondBold)).Min(40); }
        Name("They", "House " + Lore.Of(r.Id).Name, Ui.Ink(r.Id), HorizontalAlignment.Right); row.Add(Kit.Badge(r.Id, 88)); if (feud) col.Add(Blood(r)); return p;
        void Name(string who, string house, Color ink, HorizontalAlignment side) { var c = row.Add(Kit.Col(0)).Grow().Mid(); foreach (var l in new[] { Kit.Label(house, 17, ink, Ui.Title).Within(168, 12), Kit.Label(who, 15, Ui.Dim) }) { l.HorizontalAlignment = side; c.Add(l); } }
    }
    /// <summary>How hot a feud burns, and where it stops being one.</summary>
    static Control Blood(RivalView r)
    {
        var row = Kit.Row(12); row.Tip(FeudText.Tip(r)); row.Add(Kit.Icon("mourning", 22, Ui.Bad)).Quiet(); row.Add(Kit.Label("Blood feud", 16, null, Ui.Medium)).Quiet(); row.Add(Kit.Label($"{r.Heat:0}", 26, Ui.Bad, Ui.CondBold)).Quiet(); row.Add(new Meter(r.Heat, Ui.Bad, 8, Balance.BloodFeud)).Quiet().Grow();
        row.Add(Kit.Label($"ends below {Balance.BloodFeud:0}", 15, Ui.Dim)).Quiet(); return row;
    }
    /// <summary>The two people of a quarrel, in the order in which the story names them.</summary>
    static List<Person> Both(PlayerView v, Decision d) => [.. new[] { d.Person, d.Other }.Select(id => v.Me.Everyone.FirstOrDefault(p => p.Id == id)).OfType<Person>()];
    /// <summary>Both of them side by side: how loyal each is, and what would happen if they went.</summary>
    static Control Pair(PlayerView v, Decision d)
    {
        var box = Facts(out var col); var row = col.Add(Kit.Row(28));
        foreach (var p in Both(v, d))
        {
            var tone = Trust(p); var x = row.Add(Kit.Col(4)).Grow(); var top = x.Add(Kit.Row(8)); top.Add(Kit.Icon("loyalty", 20, tone)); top.Add(Kit.Label(FirstName(p), 16, null, Ui.Medium).Within(150, 13)); top.Add(Kit.Label(Hud.Points(p.Loyalty), 24, tone, Ui.CondBold)); top.Add(new Meter(p.Loyalty, tone, 8, Balance.Breaking)).Grow();
            x.Add(Kit.Label(p.Trait + (p.Wants == p.Office ? $", content as {p.Office}" : $", wants to be {p.Wants}"), 15, Ui.Dim, wrap: true));
        }
        if (Both(v, d) is [var a, var b] && v.Me.Tie(a.Id, b.Id) is { } tie && Odds.Tied(v, tie, a, b) is not "" and var loss) col.Add(Kit.Label($"While they quarrel: {loss}.", 15, Ui.Dim, wrap: true)); return box;
    }
    /// <summary>What the kneeling stranger can do, next to those who hold the offices now.</summary>
    static Control Stranger(PlayerView v, Person p)
    {
        var box = Facts(out var col); var row = col.Add(Kit.Row(24));
        foreach (var (name, icon, office, of) in Skills)
        {
            int n = of(p), now = v.Me.Holder(office) is { } h ? of(h) : 0; var x = row.Add(Kit.Row(10)).Grow(); x.Add(new Dial(icon, "", n, n > now, $"{name} {n}\nOut of 10.", 26)); var c = x.Add(Kit.Col(0)).Mid(); c.Add(Kit.Label(name, 16, n > now ? Ui.Text : Ui.Dim, Ui.Semi)); c.Add(Kit.Label($"Your {office} has {now}", 14, Ui.Dim));
        }
        col.Add(Kit.Label($"{p.Trait}. {Lore.Paced(Lore.TraitText(p.Trait), v.Pace)}", 15, Ui.Dim, wrap: true)); return box;
    }
    static Control Adviser(PlayerView v, Person p)
    {
        var tone = Trust(p); var box = Facts(out var col); var row = col.Add(Kit.Row(12)); row.Add(Kit.Icon("loyalty", 24, tone)); row.Add(Kit.Label("Loyalty", 16, null, Ui.Medium)); row.Add(Kit.Label(Hud.Points(p.Loyalty), 26, tone, Ui.CondBold)); row.Add(new Meter(p.Loyalty, tone, 8, Balance.Breaking)).Grow();
        col.Add(Kit.Label($"{p.Trait}. {Lore.Paced(Lore.TraitText(p.Trait), v.Pace)}", 15, Ui.Dim, wrap: true)); return box;
    }

    // ------------------------------------------------------------ what an answer does

    /// <summary>By is the amount, and Who the Color it changes, or null.</summary>
    public sealed record Effect(string Icon, Color Tint, string Name, string Value, string Rest, Color Tone, double By = 0, Caste? Who = null);
    [GeneratedRegex(@"^(?:(?<name>[A-Za-z ]+?) (?<n>[+-]\d+(\.\d+)?)(?<rest> .+)?|(?<n>[+-]\d+) (?<name>[a-z0-9-]+))$")] private static partial Regex Change();

    /// <summary>
    /// Splits a hint such as "Red loyalty +7, Gold loyalty -5" into its parts, so that each gets its icon and tone. The price is left out, because it has its own chips.
    /// A hint in full sentences comes back empty and is shown as it is. Losses are those of this House, because some Houses and people take them harder.
    /// </summary>
    public static List<Effect> Effects(EventOption o, House me)
    {
        if (o.Hint.EndsWith('.')) return []; var list = new List<Effect>(); string wind = o.Hint.Contains("the quarrel") ? "rivals" : "mourning"; (string, double)[] paid = [("credits", o.Price.Credits), ("helium-3", o.Price.Helium), ("influence", o.Price.Influence)];
        foreach (var part in o.Hint.Split(", "))
        {
            var m = Change().Match(part); if (!m.Success) { bool grave = part.StartsWith("never"), tie = part.StartsWith("the quarrel") || part.StartsWith("the feud"); list.Add(new(grave ? "warning" : tie ? wind : part.StartsWith("and time") ? "time" : "hidden", grave ? Ui.Bad : Ui.Dim, part[..1].ToUpper() + part[1..], "", "", Ui.Text)); continue; }
            string name = m.Groups["name"].Value, n = m.Groups["n"].Value; if (paid.Any(p => p.Item1 == name && p.Item2 > 0 && n == $"-{p.Item2:0}")) continue;
            bool up = n[0] == '+', rebels = name == "the Rising" || name == "The Rising"; double by = double.Parse(n, System.Globalization.CultureInfo.InvariantCulture); if (!up && name == "standing") by = -Balance.Shame(me.Id, -by); if (name == "Their loyalty") by = me.Circle.MinBy(p => p.Loyalty)?.Feels(by) ?? by; var caste = Enum.GetValues<Caste>().Cast<Caste?>().FirstOrDefault(c => name.StartsWith(c + " "));
            list.Add(new(caste is { } c ? c.ToString()!.ToLowerInvariant() : rebels ? "rising" : name switch { "credits" => "credits", "helium-3" => "helium", "influence" => "influence", "standing" => "standing", "legions" => "legion", _ => "loyalty" },
                caste is { } t ? Ui.Of(t) : rebels ? Ui.RebelRed.Lightened(.2f) : Ui.Dim, name[..1].ToUpper() + name[1..], $"{by:+0.#;−0.#}", m.Groups["rest"].Value, name.EndsWith("fear") ? Ui.Warn : up != rebels ? Ui.Good : Ui.Bad, by, caste));
        }
        if (o.Echo != "") list.Add(new("time", Ui.Dim, "May come back to you", "", "", Ui.Text)); return list;
    }

    /// <summary>The words under an answer. For a duel they give this House's own odds and losses, the same as in the window of the rival Houses.</summary>
    static string Hint(PlayerView v, Decision d, EventOption o, int n, string plan, bool mercy)
    {
        if (d.Key == "truce" && v.Rival(d.FromHouse)?.Relation != Relation.War) return "You are not at war any more, so nothing changes."; if (n == 0 && NoTruce(v, d)) return "Nothing changes while the claim stands."; if (!Events.IsDuel(d.Key) || v.Rival(d.FromHouse) is not { } r) return o.Hint;
        string refused = $"ou lose {Odds.Refusal(v.Me.Id):0.#} standing, and they gain a just cause for war."; if (n > 0) return "Y" + refused; if (v.Me.Holder(Office.Heir) == null) return "Nobody is there to fight, so it counts as a refusal. Y" + refused;
        return Chance(v, d, plan) != null ? o.Hint.Replace($"drops {Balance.Stakes(Terms(d)).Shame:0}", $"drops {Balance.Shame(v.Me.Id, Balance.Stakes(Terms(d)).Shame):0}") + (mercy ? $" With mercy you gain {Balance.MercyFame:0} standing more, and lose {Balance.MercyGold:0} Gold loyalty instead." : "") : o.Hint;
    }

    /// <summary>During a claim the rules let no truce begin, so no answer may promise one.</summary>
    static bool NoTruce(PlayerView v, Decision d) => d.Key is "truce" or "guest" && (v.Me.Claiming || v.Rival(d.FromHouse)?.Claiming == true);
    static int Terms(Decision d) => d.Key == "yield" ? Balance.ToAYield : Balance.ToTheDeath;

    /// <summary>One answer: its number key, its words, what it does as tags that stand in columns, and what it costs.</summary>
    sealed partial class AnswerRow : RichButton
    {
        const int Air = 8;
        readonly MarginContainer? pad;
        public AnswerRow() { }
        public AnswerRow(GameScreen g, Decision d, EventOption o, int n, Action press, string plan, bool mercy, float wide, int air, bool advised)
        {
            string? problem = g.Why(new Order(OrderKind.Answer) { Decision = d.Id, Choice = n }); bool no = problem != null; var effects = Effects(o, g.V.Me); string hint = Hint(g.V, d, o, n, plan, mercy); Disabled = no;
            if (g.Ended(new(OrderKind.Answer) { Decision = d.Id, Choice = n }).Count is > 0 and var off) hint += off == 1 ? " Your order against them is taken back." : $" Your {off} orders against them are taken back."; Pressed += press; var lines = new List<string> { o.Label };
            foreach (var c in Enum.GetValues<Caste>().Where(c => effects.Any(e => e.Name.StartsWith(c + " ")))) { var m = g.V.Me.Mood(c); lines.Add($"The {c}s are at {Hud.Points(m.Loyalty)} loyalty and {Hud.Points(m.Fear)} fear now."); }
            if (Events.IsDuel(d.Key) && n > 0 && g.V.Me.Id == HouseId.Bellona) lines.Add(Lore.Of(HouseId.Bellona).Problem); if (o.Echo != "") lines.Add("Those whom it concerns will remember this answer. In some turns you may hear what became of it.");
            if (o.Price != default) lines.Add("Cost: " + Kit.CostText(o.Price)); if (no) lines.Add("!" + problem); if (advised) lines.Insert(1, $"{CounselLine.Called(g.V)} would choose this."); TooltipText = string.Join('\n', lines);
            foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared("answer " + s, () => Ui.Box(new Color(1, 1, 1, s switch { "hover" => .11f, "pressed" => .17f, "disabled" => 0, _ => .05f }), 0, s is "hover" or "pressed" ? Ui.Accent : s == "disabled" ? Ui.Faint : Ui.Line)));
            pad = this.Add(Kit.Pad(0, 0, 16, 0).Quiet()).Fill(); var row = pad.Add(Kit.Row(16).Quiet());
            var key = row.Add(new PanelContainer().Quiet()).Min(46); key.AddThemeStyleboxOverride("panel", Kit.Shared($"answer key {no}", () => { var s = Ui.Box(new Color(1, 1, 1, no ? .02f : .07f)); s.BorderColor = no ? Ui.Faint : Ui.Line; s.BorderWidthRight = 1; return s; })); key.Add(Kit.Label($"{n + 1}", 22, no ? Ui.Mute : Ui.Text, Ui.CondBold).Centred()).Quiet();
            var col = row.Add(Kit.Pad(0, air - 1, 0, air + 1).Quiet()).Grow().Add(Kit.Col(5).Quiet()).Mid(); bool costs = o.Price != default, odds = Events.IsDuel(d.Key) && n == 0;
            // The sign of the Politico stands right behind the words of the answer that they would give.
            var name = col.Add(Kit.Row(9).Quiet()); name.Add(Kit.Label(o.Label, 18, no ? Ui.Dim : Ui.Text, Ui.Semi, !advised || Ui.Semi.GetStringSize(o.Label, fontSize: 18).X > wide - 46 - 32 - 24 - (odds ? 92 : 0))).Quiet(); if (advised) name.Add(CounselLine.Mark());
            if (effects.Count == 0 && hint.EndsWith('.')) col.Add(Kit.Label(hint, 15, Ui.Dim, wrap: true)).Quiet();
            else
            {
                // Three columns, so that the tags of one answer stand under those of the other. A long one takes the room of two or of all three.
                // The short ones come first.
                float cell = MathF.Floor((wide - 46 - 32 - 16 - 2 * Air) / 3); var flow = col.Add(Kit.Flow(Air).Quiet()); flow.AddThemeConstantOverride("v_separation", 2); foreach (var x in effects.Select(e => (Effect: e, Span: Span(e, cell))).OrderBy(x => x.Span)) flow.Add(Tag(x.Effect, x.Span, cell, no));
            }
            if (no) col.Add(Kit.Label(problem!, 15, Ui.Bad, Ui.Medium, true)).Quiet();
            if (costs) { var price = row.Add(Kit.Col(2).Quiet()).Mid().Min(80); Cost("credits", o.Price.Credits, "credits"); Cost("helium", o.Price.Helium, "helium-3"); Cost("influence", o.Price.Influence, "influence"); void Cost(string icon, double by, string what) { if (by <= 0) return; bool poor = no; var x = price.Add(Kit.Row(6).Quiet()); x.Alignment = BoxContainer.AlignmentMode.End; x.Add(Kit.Label($"{by:0}", 24, poor ? Ui.Bad : Ui.Text, Ui.CondBold)).Quiet(); x.Add(Kit.Icon(icon, 20, poor ? Ui.Bad : Ui.Dim)); price.Add(Kit.Label(what, 14, Ui.Dim, Ui.Cond)).Right(); } }
            if (odds && Chance(g.V, d, plan) is { } p) { var c = row.Add(Kit.Col(-4).Quiet()).Mid().Min(76); c.Add(Kit.Label(Percent(p), 32, DuelDialog.Tone(p), Ui.CondBold)).Right(); c.Add(Kit.Label("to win", 15, Ui.Dim, Ui.Cond)).Right(); }
            pad.MinimumSizeChanged += Fit; Fit();
        }
        /// <summary>One thing that an answer changes: the Sigil or icon, the name, and the number right behind it.</summary>
        static float Need(Effect e) { static float W(string s, Font f, int size) => s == "" ? 0 : 7 + f.GetStringSize(s, fontSize: size).X; return 18 + W(e.Name, Ui.Body, 15) + W(e.Value, Ui.CondBold, 18) + W(e.Rest.Trim(), Ui.Body, 15); }
        static int Span(Effect e, float cell) => Math.Clamp((int)MathF.Ceiling((Need(e) + Air) / (cell + Air)), 1, 3);
        static Control Tag(Effect e, int span, float cell, bool no)
        {
            string rest = e.Rest.Trim();
            var x = Kit.Row(7).Quiet().Min(span * cell + (span - 1) * Air, 24); x.Add(Kit.Icon(e.Icon, 18, no ? Ui.Mute : e.Tint)); bool wrap = Need(e) > 3 * cell + 2 * Air; var name = x.Add(Kit.Label(e.Name, 15, no ? Ui.Mute : new("c9cbcf"), wrap: wrap)).Quiet(); if (wrap) name.Grow();
            if (e.Value != "") x.Add(Kit.Label(e.Value, 18, no ? Ui.Dim : e.Tone, Ui.CondBold)).Quiet(); if (rest != "") x.Add(Kit.Label(rest, 15, no ? Ui.Mute : Ui.Dim)).Quiet(); return x;
        }
        void Fit() { if (pad != null) CustomMinimumSize = new(0, Math.Max(60, pad.GetCombinedMinimumSize().Y)); }
    }
    static double? Chance(PlayerView v, Decision d, string plan) => v.Rival(d.FromHouse) is { } r && v.Me.Holder(Office.Heir) is { } a && r.Circle.Serving(Office.Heir) is { } b ? Balance.DuelChance(v.Me.Id, a, r.Id, b, plan) : null;
}
