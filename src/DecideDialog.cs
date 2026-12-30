using System.Text.RegularExpressions;
using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>An event at home, or a message from another House, that needs an answer.</summary>
public static partial class DecideDialog
{
    /// <summary>How a moment looks: who brings it, an icon in a disc, and a place and light that fit the story.</summary>
    sealed record Setting(string From, string Icon, Color Tint, Scene Scene);

    public static void Show(GameScreen g, Decision d)
    {
        var v = g.V; var ev = Events.Of(d.Key); var rival = d.FromHouse >= 0 && d.Key != "oath" ? v.Rival(d.FromHouse) : null; var restless = v.Me.Circle.MinBy(p => p.Loyalty); var guest = d.Key == "guest" ? rival?.Circle.FirstOrDefault(p => p.Id == d.Person) : null; var look = Of(g, d, rival, restless); ulong opened = Time.GetTicksMsec();
        var (head, body) = Dialogs.Sheet(g, 820, Events.IsDuel(d.Key) ? 150 : d.Key is "base" or "refuge" ? 200 : 252, look.Scene, Events.IsDuel(d.Key) ? 11 : 14);

        var title = head.Add(Kit.Row(20)); title.Alignment = BoxContainer.AlignmentMode.Begin; title.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd; title.Add(Speaker(v, d, rival, restless) ?? Kit.Badge(look.Icon, look.Tint, 92));
        var words = title.Add(Kit.Col(0)).Grow().Mid(); words.Add(Kit.Label(look.From, 17, look.Tint.Lightened(.15f), Ui.Semi).Shadowed()); words.Add(Kit.Label(ev.Title, 34, Ui.Text, Ui.Title, true).Shadowed());
        int all = v.Me.Decisions.Count, nth = v.Me.Decisions.Count(x => g.Orders.Any(o => o.Kind == OrderKind.Answer && o.Decision == x.Id)) + 1;
        if (all > 1) { var count = head.Add(Kit.Label($"{nth} of {all}", 17, Ui.Text, Ui.CondSemi).Shadowed()); count.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd; count.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; count.TooltipText = "More than one matter waits for your answer this turn."; }

        string story = ev.Text.Replace("{house}", rival == null ? "A rival House" : g.HouseName(rival.Seat)).Replace("{ambitious}", restless == null ? "adviser" : $"{restless.Office}, {restless.Name},");
        if (d.Someone is { } stranger) story = story.Replace("{lancer}", stranger.Name).Replace("{talent}", Lore.Talent(stranger)) + (d.FromHouse >= 0 ? $" {g.HouseName(d.FromHouse)} has already sent them away." : "");
        if (d.Region >= 0) story = story.Replace("{place}", Lore.Where(d.Region));
        if (d.Key == "truce") { int end = v.Turn + Balance.TruceTurns(v.Turns); story = story.Replace("for some time", end > v.Turns ? "for the rest of the match" : $"until turn {end}"); }
        if (guest != null) { int end = v.Turn + Balance.GuestTruce(v.Turns, v.Me.Id); story = story.Replace("{guest}", $"{guest.Name}, their {guest.Office},").Replace("{until}", end > v.Turns ? "for the rest of the match" : $"until turn {end}"); }
        var text = body.Add(Kit.Label(story, 20, Ui.Text, wrap: true)); text.AddThemeConstantOverride("line_spacing", 5);
        if (d.Key is "truce" or "guest" && (v.Me.Claiming || rival?.Claiming == true)) body.Add(Kit.Label("One of you has made a claim. Until that is settled no truce can hold, whatever is signed here.", 16, Ui.Warn, wrap: true));
        if (rival != null) body.Add(Events.IsDuel(d.Key) ? Champions(v, rival) : Houses(v, rival)); else if (d.Key == "ambition" && restless != null) body.Add(Adviser(restless)); else if (d.Someone is { } who) body.Add(Stranger(v, who));
        string plan = ""; bool mercy = false; var answers = Kit.Col(8); if (rival != null && Events.IsDuel(d.Key)) Fight();
        body.Add(Kit.Gap(2));
        body.Add(answers);
        void Choose(int i)
        {
            // A second click on Ready, or on the battles of last turn, must not answer a question that has only just appeared.
            var o = new Order(OrderKind.Answer) { Decision = d.Id, Choice = i, Stances = i == 0 ? plan : "", Mercy = i == 0 && mercy }; if (i >= ev.Options.Length || g.Why(o) != null || Time.GetTicksMsec() - opened < 350) return; g.Give(o); g.NextDecision();
        }
        void Answers() { answers.Clear(); for (int i = 0; i < ev.Options.Length; i++) { int n = i; answers.Add(new AnswerRow(g, d, ev.Options[i], n, () => Choose(n), plan, mercy)); } }
        Answers();
        // The defender chooses with the answer. Nobody tells them what the challenger has planned.
        void Fight()
        {
            if (v.Me.Holder(Office.Heir) is not { } mine || rival!.Circle.Serving(Office.Heir) is not { } theirs) return; var room = body.Add(Kit.Col(0)); Pick();
            void Pick() { room.Clear(); room.Add(new StancePicker(mine, theirs, d.Key == "duel", plan, mercy, (s, m) => { (plan, mercy) = (s, m); Pick(); Answers(); })); }
        }
        void Aside() => g.Fold(look.Icon, look.Tint, ev.Title, "Return to the decision", g.NextDecision);
        var foot = body.Add(Kit.Row()); foot.Add(Kit.Button("Look at the map first", Aside, tip: "Look at the map first\nThe question waits in a small bar until you return to it. The turn cannot end before you have answered.\nEsc", look: Look.Ghost, icon: "map"));
        body.Add(new Keys(k => { if (k == Key.Escape) Aside(); else if (k is >= Key.Key1 and <= Key.Key4) Choose((int)(k - Key.Key1)); else if (k is >= Key.Kp1 and <= Key.Kp4) Choose((int)(k - Key.Kp1)); else return false; return true; }));
    }

    static Setting Of(GameScreen g, Decision d, RivalView? rival, Person? restless)
    {
        var v = g.V; var dust = Ui.Of(v.Me.Id);
        // The picture shows a province of the player that fits the story.
        int Mine(Func<RegionInfo, double> best) => v.Mine.Select(r => Lore.Regions[r.Id]).OrderBy(r => r.Satellite).ThenByDescending(best).FirstOrDefault()?.Id ?? Lore.Agea;
        if (rival != null)
        {
            var tint = Ui.Of(rival.Id); int home = v.Regions.FirstOrDefault(r => r.Owner == rival.Seat)?.Id ?? v.Throne; string name = g.HouseName(rival.Seat);
            return Events.IsDuel(d.Key) ? new(name + " calls you out", "duel", tint, Scene.Over(home, Scene.Low) with { Wash = new(tint, .5f) }) : new("An envoy from " + name, "parley", tint, Scene.Over(home, Scene.Behind) with { Wash = new(tint, .3f), Dawn = .9f, Lamps = 1 });
        }
        if (d.Someone is { } who) return new("In the middle of a feast", "circle", Ui.Of(Caste.Gold), Scene.Over(Mine(r => r.Influence), Scene.Night) with { Lamps = 2.6f, Wash = new(Ui.Of(Caste.Gold), .25f) });
        int mine = Mine(r => r.Helium), trade = Mine(r => r.Credits), seat = Mine(r => r.Influence); var red = Ui.RebelRed;
        return d.Key switch
        {
            "collapse" => new("A report from the mines", "mine", Ui.Of(Caste.Red).Lightened(.1f), Scene.Over(mine, Scene.Low)),
            "song" => new("A report from the common", "song", Ui.Of(Caste.Red).Lightened(.1f), Scene.Over(mine, Scene.Night) with { Lamps = 2.4f }),
            "ledger" => new("Your Coppers ask for an hour", "silver", Ui.Of(Caste.Copper).Lightened(.1f), Scene.Over(trade, Scene.Day)),
            "captain" => new("A report from the fleet", "blue", Ui.Of(Caste.Blue), Scene.Over(trade, Scene.Behind) with { Rise = .5f, Shift = .2f, Lamps = 2, Dawn = .6f }),
            "barracks" => new("A visitor from the barracks", "legion", Ui.Of(Caste.Gray).Lightened(.1f), Scene.Over(seat, Scene.Low with { X = .85f })),
            "gala" => new("From the oldest families", "gold", Ui.Of(Caste.Gold), Scene.Over(seat, Scene.Night) with { Lamps = 2.6f, Wash = new(Ui.Of(Caste.Gold), .2f) }),
            "heirloom" => new("A dispute in your hall", "circle", Ui.Of(Caste.Gold), Scene.Over(seat, Scene.Day)),
            "pirate" => new("An unlawful broadcast", "signal", red.Lightened(.2f), Scene.Over(trade, Scene.Night) with { Lamps = 2.4f, Wash = new(red, .7f) }),
            "quarterly" => new("A sealed letter from Luna", "influence", Ui.Text, Scene.Over(Lore.Citadel, Scene.Day)),
            "ambition" => new("Your inner circle", restless?.Office.ToString().ToLowerInvariant() ?? "circle", dust, Scene.Over(seat, Scene.Low)),
            "dockstrike" => new("A report from the docks", "dock", Ui.Of(Caste.Silver), Scene.Over(trade, Scene.Behind) with { Rise = .5f, Shift = -.2f, Lamps = 2, Dawn = .6f }),
            "deserter" => new("Word from the cells", "lock", red.Lightened(.2f), Scene.Over(mine, Scene.Night) with { Lamps = 1.6f, Wash = new(red, .45f) }),
            "laurel" => new("A report from the mines", "red", Ui.Of(Caste.Red).Lightened(.1f), Scene.Over(mine, Scene.Low)),
            "pitvipers" => new("A question from the overseers", "mine", Ui.Of(Caste.Red).Lightened(.1f), Scene.Over(mine, Scene.Night) with { Lamps = 1.8f }),
            "carver" => new("A quiet word from your Grays", "hidden", Ui.Of(Caste.Copper).Lightened(.1f), Scene.Over(trade, Scene.Night) with { Lamps = 2.4f }),
            "institute" => new("A bannerman asks to see you alone", "gold", Ui.Of(Caste.Gold), Scene.Over(seat, Scene.Day)),
            "obsidians" => new("A ship from the ice", "fear", Ui.Text, Scene.Over(seat, Scene.Behind) with { Dawn = .8f, Lamps = 1 }),
            "bloodprice" => new("A family in mourning", "blade", Ui.Of(Caste.Gold), Scene.Over(seat, Scene.Low)),
            "shortweight" => new("A report from the docks", "dock", Ui.Of(Caste.Silver), Scene.Over(trade, Scene.Behind) with { Rise = .5f, Shift = -.2f, Lamps = 2, Dawn = .6f }),
            "sect" => new("A report from the fleet", "blue", Ui.Of(Caste.Blue), Scene.Over(trade, Scene.Behind) with { Rise = .5f, Shift = .2f, Lamps = 2, Dawn = .6f }),
            "opera" => new("An evening at the opera", "song", Ui.Of(Caste.Gold), Scene.Over(seat, Scene.Night) with { Lamps = 2.6f, Wash = new(Ui.Of(Caste.Gold), .2f) }),
            "fever" => new("Your Yellows need an answer", "relief", dust, Scene.Over(mine, Scene.Night) with { Lamps = 2.2f }),
            "base" => new("Your informants have found something", "hidden", red.Lightened(.2f), Scene.Over(d.Region >= 0 ? d.Region : mine, Scene.Night) with { Lamps = 1.6f, Wash = new(red, .6f) }),
            "refuge" => new("Your informants have found a door", "hidden", red.Lightened(.2f), Scene.Over(d.Region >= 0 ? d.Region : mine, Scene.Night) with { Lamps = 3, Wash = new(Ui.Warn, .35f) }),
            "luxury" => new("A gift from Luna", "silver", Ui.Of(Caste.Silver), Scene.Over(seat, Scene.Behind) with { Dawn = .8f, Lamps = 1 }),
            "stranger" => new("Somebody asks for shelter", "city", dust, Scene.Over(seat, Scene.Night) with { Lamps = 1.6f }),
            "slingblades" => new("A report from the streets", "rising", red.Lightened(.2f), Scene.Over(trade, Scene.Low) with { Wash = new(red, .45f) }),
            _ => new("Your House must answer", "news", dust, Scene.Over(seat, Scene.Day)),
        };
    }

    // ------------------------------------------------------------ who it is about

    /// <summary>The face of whoever brings the matter, or null when nobody stands there, as with a pirate broadcast.</summary>
    static Control? Speaker(PlayerView v, Decision d, RivalView? rival, Person? restless)
    {
        // Before a duel both champions stand further down, so the crest is enough here.
        if (rival?.Circle.FirstOrDefault(p => p.Id == d.Person) is { } guest && d.Key == "guest") return Portrait.Of(guest, rival.Id, 100, Temper.Doubtful);
        if (rival != null) return d.Key == "truce" ? Portrait.Of(rival.Circle.FirstOrDefault(p => p.Office == Office.Politico), rival.Id, 100, Temper.Doubtful) : Kit.Badge(rival.Id, 92);
        if (d.Someone is { } stranger) return Portrait.Of(stranger, v.Me.Id, 100, Temper.Loyal);
        (string Color, Temper Mood)? who = d.Key switch
        {
            "collapse" or "song" or "pitvipers" or "deserter" => ("red", Temper.Doubtful), "laurel" => ("red", Temper.Hostile), "dockstrike" => ("orange", Temper.Hostile), "ledger" or "quarterly" => ("copper", Temper.Doubtful),
            "captain" or "sect" => ("blue", Temper.Doubtful), "barracks" or "slingblades" or "base" or "refuge" => ("gray", Temper.Doubtful), "carver" => ("violet", Temper.Doubtful), "opera" => ("violet", Temper.Loyal), "gala" => ("gold", Temper.Loyal),
            "heirloom" or "bloodprice" => ("gold", Temper.Hostile), "institute" => ("gold", Temper.Doubtful), "luxury" => ("silver", Temper.Loyal), "stranger" => ("gold", Temper.Doubtful), "obsidians" => ("obsidian", Temper.Doubtful), "shortweight" => ("silver", Temper.Hostile), "fever" => ("yellow", Temper.Doubtful), _ => null,
        };
        return d.Key == "ambition" && restless != null ? Portrait.Of(restless, v.Me.Id, 100) : who is { } w ? Portrait.Of(w.Color, d.Id + d.Key.Length, 100, w.Mood) : null;
    }

    /// <summary>The player on the left and a rival on the right, each with a name and one line of numbers.</summary>
    static Control Facing(string icon, Control mine, string name, Control numbers, Control theirs, string otherName, Control otherNumbers)
    {
        var card = Kit.Card(out var col, 14, bg: new Color(Ui.Raised, .6f)); var row = col.Add(Kit.Row(14));
        VBoxContainer Side(string n, Control x, HorizontalAlignment where) { var c = Kit.Col(0).Grow().Mid(); var l = c.Add(Kit.Label(n, 18, Ui.Text, Ui.Semi)); l.HorizontalAlignment = where; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; x.SizeFlagsHorizontal = where == HorizontalAlignment.Left ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ShrinkEnd; c.Add(x); return c; }
        row.Add(mine); row.Add(Side(name, numbers, HorizontalAlignment.Left)); row.Add(Kit.Icon(icon, 34, Ui.Dim)); row.Add(Side(otherName, otherNumbers, HorizontalAlignment.Right)); row.Add(theirs); return card;
    }
    public static Control Champions(PlayerView v, RivalView r)
    {
        Person? a = v.Me.Holder(Office.Heir), b = r.Circle.Serving(Office.Heir);
        Control Blade(Person? p, HouseId h) { var row = Kit.Row(6).Tip(h == HouseId.Bellona ? Lore.Of(h).Strength : "Skill with the razor, and luck, decide a duel."); row.Add(Kit.Icon("blade", 16)); row.Add(Kit.Label(p == null ? "No champion" : $"Blade {p.Blade}" + (h == HouseId.Bellona ? " +1" : ""), 16, Ui.Dim)); return row; }
        return Facing("duel", Portrait.Of(a, v.Me.Id, 64), a?.Name ?? "Your House", Blade(a, v.Me.Id), Portrait.Of(b, r.Id, 64, Temper.Hostile), b?.Name ?? "House " + Lore.Of(r.Id).Name, Blade(b, r.Id));
    }
    static Control Houses(PlayerView v, RivalView r)
    {
        Control Power(int land, double standing) { var row = Kit.Row(14); foreach (var (i, n, what) in new[] { ("map", land, "provinces"), ("standing", (int)Math.Round(standing), "standing") }) { var x = row.Add(Kit.Row(6)); x.Add(Kit.Icon(i, 16)); x.Add(Kit.Label($"{n} {what}", 16, Ui.Dim)); } return row; }
        return Facing("parley", Kit.Badge(v.Me.Id, 46), "Your House", Power(v.Mine.Count(), v.Me.Standing), Kit.Badge(r.Id, 46), "House " + Lore.Of(r.Id).Name, Power(r.Regions, r.Standing));
    }
    /// <summary>What the kneeling stranger can do, next to those who hold the offices now.</summary>
    static Control Stranger(PlayerView v, Person p)
    {
        var card = Kit.Card(out var col, 14, bg: new Color(Ui.Raised, .6f)); var row = col.Add(Kit.Row(28));
        foreach (var (name, icon, office, of) in WindowParts.Skills)
        {
            int n = of(p), now = v.Me.Holder(office) is { } h ? of(h) : 0; var x = row.Add(Kit.Row(8)).Grow(); x.Add(Kit.Icon(icon, 22, n > now ? Ui.Good : Ui.Dim)); var c = x.Add(Kit.Col(-2)); c.Add(Kit.Label($"{name} {n}", 18, n > now ? Ui.Text : Ui.Dim, Ui.Semi)); c.Add(Kit.Label($"Your {office} has {now}", 14, Ui.Dim));
        }
        col.Add(Kit.Label($"{p.Trait}. {Lore.TraitText(p.Trait)}", 15, Ui.Dim, wrap: true)); return card;
    }
    static Control Adviser(Person p)
    {
        var card = Kit.Card(out var col, 14, bg: new Color(Ui.Raised, .6f)); var row = col.Add(Kit.Row(14)); row.Add(Kit.Icon("loyalty", 26, p.Loyalty < Balance.Breaking ? Ui.Bad : p.Loyalty < 50 ? Ui.Warn : Ui.Good));
        var words = row.Add(Kit.Col(4)).Grow().Mid(); words.Add(Kit.Label($"Loyalty {p.Loyalty:0}. {p.Trait}. {Lore.TraitText(p.Trait)}", 16, Ui.Text)); words.Add(new Meter(p.Loyalty, p.Loyalty < Balance.Breaking ? Ui.Bad : p.Loyalty < 50 ? Ui.Warn : Ui.Good, 6, Balance.Breaking)); return card;
    }

    // ------------------------------------------------------------ what an answer does

    /// <summary>By is the amount, and Who the Color it changes, or null.</summary>
    public sealed record Effect(string Icon, Color Tint, string Name, string Value, string Rest, Color Tone, double By = 0, Caste? Who = null);
    [GeneratedRegex(@"^(?:(?<name>[A-Za-z ]+?) (?<n>[+-]\d+)(?<rest> .+)?|(?<n>[+-]\d+) (?<name>[a-z0-9-]+))$")] private static partial Regex Change();

    /// <summary>
    /// Splits a hint such as "Red loyalty +7, Gold loyalty -5" into its parts, so that each gets its icon and tone. The price is left out, because it has its own chips.
    /// A hint in full sentences comes back empty and is shown as it is. Losses are those of this House, because some Houses and people take them harder.
    /// </summary>
    public static List<Effect> Effects(EventOption o, House me)
    {
        if (o.Hint.EndsWith('.')) return []; var list = new List<Effect>(); (string, double)[] paid = [("credits", o.Price.Credits), ("helium-3", o.Price.Helium), ("influence", o.Price.Influence)];
        foreach (var part in o.Hint.Split(", "))
        {
            var m = Change().Match(part); if (!m.Success) { bool grave = part.StartsWith("never"); list.Add(new(grave ? "fear" : "informants", grave ? Ui.Bad : Ui.Dim, part[..1].ToUpper() + part[1..], "", "", Ui.Text)); continue; }
            string name = m.Groups["name"].Value, n = m.Groups["n"].Value; if (paid.Any(p => p.Item1 == name && p.Item2 > 0 && n == $"-{p.Item2:0}")) continue;
            bool up = n[0] == '+', rebels = name == "the Rising" || name == "The Rising"; double by = int.Parse(n); if (!up && name == "standing") by = -Balance.Shame(me.Id, -by); if (name == "Their loyalty") by = me.Circle.MinBy(p => p.Loyalty)?.Feels(by) ?? by; var caste = Enum.GetValues<Caste>().Cast<Caste?>().FirstOrDefault(c => name.StartsWith(c + " "));
            list.Add(new(caste is { } c ? c.ToString()!.ToLowerInvariant() : rebels ? "rising" : name switch { "credits" => "credits", "helium-3" => "helium", "influence" => "influence", "standing" => "standing", "legions" => "legion", _ => "loyalty" },
                caste is { } t ? Ui.Of(t) : rebels ? Ui.RebelRed.Lightened(.2f) : Ui.Dim, name[..1].ToUpper() + name[1..], $"{by:+0.#;−0.#}", m.Groups["rest"].Value, name.EndsWith("fear") ? Ui.Warn : up != rebels ? Ui.Good : Ui.Bad, by, caste));
        }
        return list;
    }

    /// <summary>The words under an answer. For a duel they give this House's own odds and losses, the same as in the window of the rival Houses.</summary>
    static string Hint(PlayerView v, Decision d, EventOption o, int n, string plan, bool mercy)
    {
        if (!Events.IsDuel(d.Key) || v.Rival(d.FromHouse) is not { } r) return o.Hint;
        if (n > 0) return $"You lose {Odds.Refusal(v.Me.Id):0.#} standing, and they gain a just cause for war.";
        return v.Me.Holder(Office.Heir) is { } a && r.Circle.Serving(Office.Heir) is { } b ? $"{WindowParts.Percent(Balance.DuelChance(v.Me.Id, a, r.Id, b, plan))} to win. " + o.Hint.Replace($"drops {Balance.Stakes(Terms(d)).Shame:0}", $"drops {Balance.Shame(v.Me.Id, Balance.Stakes(Terms(d)).Shame):0}") + (mercy ? $" With mercy you gain {Balance.MercyFame:0} standing more, and lose {Balance.MercyGold:0} Gold loyalty instead." : "") : o.Hint;
    }

    static int Terms(Decision d) => d.Key == "yield" ? Balance.ToAYield : Balance.ToTheDeath;

    /// <summary>One answer: its number key, its words, what it does, and what it costs.</summary>
    sealed partial class AnswerRow : RichButton
    {
        readonly MarginContainer? pad;
        public AnswerRow() { }
        public AnswerRow(GameScreen g, Decision d, EventOption o, int n, Action press, string plan, bool mercy)
        {
            string? problem = g.Why(new Order(OrderKind.Answer) { Decision = d.Id, Choice = n }); bool no = problem != null; var effects = Effects(o, g.V.Me); string hint = Hint(g.V, d, o, n, plan, mercy); Disabled = no; Pressed += press; var lines = new List<string> { o.Label };
            foreach (var c in Enum.GetValues<Caste>().Where(c => effects.Any(e => e.Name.StartsWith(c + " ")))) { var m = g.V.Me.Mood(c); lines.Add($"The {c}s are at {m.Loyalty:0} loyalty and {m.Fear:0} fear now."); }
            if (Events.IsDuel(d.Key) && n > 0 && g.V.Me.Id == HouseId.Bellona) lines.Add(Lore.Of(HouseId.Bellona).Problem);
            if (o.Price != default) lines.Add("Cost: " + Kit.CostText(o.Price)); if (no) lines.Add("!" + problem); TooltipText = string.Join('\n', lines);
            foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) AddThemeStyleboxOverride(s, Ui.Box(s switch { "hover" => Ui.Hover, "pressed" => Ui.Faint, "disabled" => new Color(Ui.Raised, .35f), _ => Ui.Raised }, 0, s is "hover" or "pressed" ? Ui.Accent : null, 1, 6));
            pad = this.Add(Kit.Pad(14, 12, 18, 12).Quiet()).Fill(); var row = pad.Add(Kit.Row(16).Quiet());
            var key = row.Add(new PanelContainer().Quiet()).Min(30, 30).Mid(); key.AddThemeStyleboxOverride("panel", Ui.Box(new Color(0, 0, 0, .35f), 0, no ? Ui.Faint : Ui.Line, 1, 5)); key.Add(Kit.Label($"{n + 1}", 17, no ? Ui.Mute : Ui.Accent, Ui.CondBold).Centred()).Quiet();
            var col = row.Add(Kit.Col(2).Quiet()).Grow().Mid(); col.Add(Kit.Label(o.Label, 19, no ? Ui.Dim : Ui.Text, Ui.Semi, true)).Quiet();
            if (effects.Count == 0 && hint.EndsWith('.')) col.Add(Kit.Label(hint, 16, Ui.Dim, wrap: true)).Quiet();
            else
            {
                var flow = col.Add(Kit.Flow(18).Quiet()); flow.AddThemeConstantOverride("v_separation", 2);
                foreach (var e in effects)
                {
                    var x = flow.Add(Kit.Row(5).Quiet()); x.Add(Kit.Icon(e.Icon, 17, no ? Ui.Mute : e.Tint)); x.Add(Kit.Label(e.Name, 16, Ui.Dim)).Quiet();
                    if (e.Value != "") x.Add(Kit.Label(e.Value, 16, no ? Ui.Dim : e.Tone, Ui.Semi)).Quiet(); if (e.Rest != "") x.Add(Kit.Label(e.Rest.Trim(), 16, Ui.Dim)).Quiet();
                }
            }
            if (no) col.Add(Kit.Label(problem!, 16, Ui.Bad, Ui.Medium, true)).Quiet();
            row.Add(Kit.Cost(o.Price, g, 19)).Mid(); pad.MinimumSizeChanged += Fit; Fit();
        }
        void Fit() { if (pad != null) CustomMinimumSize = new(0, Math.Max(62, pad.GetCombinedMinimumSize().Y)); }
    }
}
