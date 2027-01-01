using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>
/// Every other House. On the left all of them are compared in one chart, which is also the way to their pages. On the right stands the page of one House:
/// how it lives, how it stands with the player, who runs it, and what can be done with it or to it.
/// </summary>
public sealed class RivalsWindow : GameWindow
{
    public override string Title => "Rival Houses";
    public override string Icon => "rivals";
    public override string Note => V.Me.Claiming ? "" : $"Who holds what, who runs it, and who may be bought.";
    public override Vector2 Size => new(1560, 860);
    PlayerView V => Game.V;

    /// <summary>The House on the page. The window opens again where the player left it.</summary>
    int seat; static int last = -1; bool narrow; int face, high;
    /// <param name="seat">The House to begin with. Without one it is whoever claims the seat, then the last one that was looked at, then an enemy.</param>
    public RivalsWindow(int seat = -1) => this.seat = seat;
    RivalView? Shown()
    {
        var all = V.Rivals.Where(r => r.Alive).ToList(); if (all.Find(r => r.Seat == seat) is { } r) return r;
        return all.Find(r => r.Claiming) ?? all.Find(r => r.Seat == last) ?? all.Find(r => r.Relation == Relation.War) ?? all.FirstOrDefault();
    }

    public override void Build(Container body)
    {
        narrow = Game.Aside > 0; var shown = Shown(); if (shown != null) last = seat = shown.Seat;
        var row = body.Add(Kit.Row(26)); var list = row.Add(Kit.Col(0)).Min(narrow ? 392 : 512); Compare(list, shown); if (shown == null) { row.Add(Kit.Label("No other House is left.", 18, Ui.Dim)); return; }
        Page(row.Add(Kit.Col(14)).Grow(true, true), shown, narrow ? 0 : Size.X - 58 - 512 - 26);
    }

    // ------------------------------------------------------------ all Houses compared

    void Compare(Container c, RivalView? shown)
    {
        var living = V.Rivals.Where(r => r.Alive).ToList(); int name = narrow ? 104 : 126, wide = narrow ? 92 : 112, badge = narrow || living.Count > 4 ? 58 : living.Count == 4 ? 64 : 76; double most = Math.Max(V.ClaimRegions, Math.Max(V.Mine.Count(), living.Select(r => r.Regions).DefaultIfEmpty(0).Max()));
        (string Name, string Icon, double Full, double Need, string Tip)[] columns = [("Standing", "standing", 100, Balance.ClaimStanding, $"Standing\nHow the Society sees a House. A claim to {V.Prize} takes {Balance.ClaimStanding:0}."), ("Provinces", "land", most, V.ClaimRegions, $"Provinces\nA claim to {V.Prize} takes {V.ClaimRegions} of the {V.Regions.Count} on this map.")];
        var head = c.Add(Kit.Pad(10, 0, 10, 0)).Add(Kit.Row(12)); head.Add(new Control().Quiet()).Min(badge); head.Add(new Control().Quiet()).Min(name);
        foreach (var x in columns) { var box = head.Add(new RichBox()).Tip(x.Tip).Min(wide).Grow().Add(Kit.Col(2)).Quiet(); box.Add(Kit.Label(x.Name, 13, Ui.Text, Ui.Head)).Right(); box.Add(new Gauge { Head = true, Text = $"{x.Need:0} for a claim", Full = x.Full, Need = x.Need }).Quiet().Min(wide, 28); }
        int high = living.Count switch { > 4 => 78, 4 => 86, _ => 100 }; c.Add(Kit.Rule());
        void House(HBoxContainer line, HouseId id, string who, string note, Color ink, double standing, int provinces, bool me)
        {
            line.Add(Kit.Badge(id, badge)); var words = line.Add(Kit.Col(1)).Quiet().Mid().Min(name); words.Add(Kit.Label(who, 16, me ? Ui.Text : Ui.Ink(id), Ui.Title).Within(name, 12)).Quiet(); words.Add(Kit.Label(note, 14, ink)).Quiet();
            for (int i = 0; i < 2; i++) line.Add(new Gauge { Value = i == 0 ? standing : provinces, Full = columns[i].Full, Need = columns[i].Need, Ink = Ui.Of(id), Strong = me }).Quiet().Min(wide).Grow();
        }
        if (V.Me.Alive) { var mine = c.Add(new RichBox()).Min(0, high).Tip($"House {Lore.Of(V.Me.Id).Name}\nYour own House."); var pad = mine.Add(Kit.Pad(10, 0, 10, 0)).Quiet(); House(pad.Add(Kit.Row(12)).Quiet(), V.Me.Id, Lore.Of(V.Me.Id).Name, "You", Ui.Text, V.Me.Standing, V.Mine.Count(), true); c.Add(Kit.Rule(Ui.Line)); }
        // A House that claims the seat comes first: it has to be stopped, or the match ends.
        foreach (var r in living.OrderByDescending(r => r.Claiming).ThenBy(r => r.Seat))
        {
            var (word, tone) = r.Claiming ? ("Claims the seat", Ui.Bad) : r.Relation switch { Relation.War => ("At war", Ui.Bad), Relation.Truce => ($"Truce, {Count(r.TruceEnds - V.Turn, "turn", "turns")}", Ui.Good), _ => r.Feud ? ("Blood feud", Ui.Warn) : ("At peace", Ui.Dim) };
            var tab = c.Add(new HouseTab(() => { seat = r.Seat; Game.Refresh(); }, r == shown, $"House {Lore.Of(r.Id).Name}\n{Lore.Of(r.Id).Words}. {Bond(r).Text}", high)); House(tab.Row, r.Id, Lore.Of(r.Id).Name, word, tone, r.Standing, r.Regions, false); c.Add(Kit.Rule());
        }
        if (V.Rivals.Where(r => !r.Alive).ToList() is { Count: > 0 } fallen)
        {
            var row = c.Add(Kit.Pad(10, 12, 0, 0)).Add(Kit.Flow(18)); foreach (var r in fallen) { var x = row.Add(new RichBox()).Tip($"House {Lore.Of(r.Id).Name} has fallen\nIt lost its last province.").Add(Kit.Row(8)).Quiet(); x.Add(Kit.Badge(r.Id, 30)).Modulate = new(1, 1, 1, .45f); x.Add(Kit.Label($"{Lore.Of(r.Id).Name} has fallen", 15, Ui.Mute)).Quiet(); }
        }
        // The past fills the room below them.
        if (V.History.Count <= 3) return; c.Add(Kit.Gap(living.Count > 4 ? 16 : 22)); c.Add(Kit.Heading("Provinces, turn by turn")); c.Add(Kit.Gap(8)); c.Add(new Course(Game)).Grow(true, true).Min(0, 110);
    }
    (string Icon, string Name, string Text, Color Tone) Bond(RivalView r) => r.Relation switch
    {
        Relation.War => ("war", "At war", Pact(r) + " War wears on Silvers, Blues, Grays and Reds every turn.", Ui.Bad),
        Relation.Truce => ("truce", $"Truce for {Count(r.TruceEnds - V.Turn, "turn", "turns")}", Pact(r), Ui.Good),
        _ => ("", "Uneasy peace", Pact(r), Ui.Dim),
    };

    string Pact(RivalView r) { var (now, ends) = Talks.Pact(V, r); return now + " " + ends; }

    // ------------------------------------------------------------ the page of one House

    /// <param name="wide">The width of the page, or 0 beside the card of the tutorial.</param>
    void Page(Container c, RivalView r, float wide)
    {
        // Whatever this House needs has to stand on one page, so the arches take the height that is left.
        (string Icon, string Text, Color Tone)[] manners = [("", r.Human ? "Played at this table. Nobody knows what they will do." : Character.Manner(r.Id), Ui.Dim), ("good", Theirs(Lore.Paced(Lore.Of(r.Id).Strength, V.Pace)), Ui.Good), ("bad", Theirs(Lore.Of(r.Id).Problem), Ui.Bad)];
        // What the Politico says of them takes the place of how they live, and has half of the page. Their strength and their weakness then stand below each other.
        var said = narrow ? null : Game.Politico.Rival(r.Seat); float half = (wide - 20) / 2; float High((string Icon, string Text, Color Tone) m, float room) => Ui.Body.GetMultilineStringSize(m.Text, width: room - (m.Icon == "" ? 4 : 28), fontSize: 15).Y;
        float told = narrow ? 38 : said != null ? Math.Max(CounselLine.High(said.Text, half), 6 + manners.Skip(1).Sum(m => High(m, half))) : Math.Max(38, manners.Max(m => High(m, (wide - 40) / 3)));
        var tags = Traits(r); int chips = tags.GetChildCount(); high = narrow || r.Claiming ? 146 : 160; float rest = 742 - high - told - 39 - 126 - 5 * 14 - (r.Claiming ? 61 : 0) - (chips == 0 ? 0 : chips > 6 ? 66 : 38) - (r.Circle.Any(p => p.GuestOf == V.Seat) ? 66 : 42);
        face = narrow ? 92 : (int)Math.Clamp(rest / 1.2f, 108, 184) / 2 * 2; high += (int)Math.Clamp(rest - face * 1.2f - (narrow ? 64 : 0), narrow ? 0 : -16, narrow ? 60 : 44); Banner(c, r); if (r.Claiming) Claim(c, r);
        var ways = c.Add(Kit.Row(20)); Container facts = ways; if (said != null) { ways.Add(new CounselLine(Game, said)); facts = ways.Add(Kit.Col(6)).Grow().Mid(); }
        foreach (var (icon, text, tone) in manners.Skip(said != null ? 1 : 0))
        {
            var way = facts.Add(Kit.Row(8)).Grow().Min(60, said != null ? 0 : 38); if (icon != "") way.Add(Kit.Icon(icon, 17, tone)).SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            way.Add(icon == "" && text.Split(". ") is [var how, var more, ..] && how.Length < 14 ? Lead(how + ".", more, 15, null, new("c9cbcf")) : Lead("", text, 15, null, new("c9cbcf")));
        }
        var people = c.Add(Kit.Col(10)); var head = people.Add(Kit.Col(6)); var top = head.Add(Kit.Row(12)); top.Add(Kit.Label("Their inner circle", 13, Ui.Text, Ui.Head)).Grow(); double caught = Odds.Caught(V.Me, r);
        top.Add(Line("bribe", $"{Percent(caught)} of your bribes to this House would be caught", caught > .5 ? Ui.Warn : Ui.Dim, caught > .5 ? Ui.Warn : Ui.Dim, 14, "Bribes\nThe Cunning of both Politicos decides how well a bribe works and how often it is found out.")).SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd; head.Add(Kit.Ticks());
        ((Label)top.GetChild(1).GetChild(0).GetChild(1)).AutowrapMode = TextServer.AutowrapMode.Off;
        var circle = people.Add(Kit.Row(20)); foreach (var p in r.Circle.OrderBy(p => p.Office)) Someone(circle.Add(Kit.Col(8)).Grow(), r, p);
        if (r.Circle.Count == 0) circle.Add(Kit.Label("Nobody holds an office there.", 16, Ui.Dim)); for (int i = Math.Max(1, r.Circle.Count); i < 3; i++) circle.Add(new Control().Quiet()).Grow();
        c.Add(Kit.Spring()).Grow(false, true); var deeds = c.Add(Kit.Col(6)); deeds.Add(Kit.Heading("What you can do")); var acts = deeds.Add(Kit.Row(20)).Min(0, 100);
        // War and peace stand under the first of their people, everything about duels under the other two.
        float cell = (wide - 40) / 3; var peace = acts.Add(Kit.Col(0)).Grow(); var fight = acts.Add(Kit.Col(0)).Grow(); if (!narrow) (peace.SizeFlagsStretchRatio, fight.SizeFlagsStretchRatio) = (cell, 2 * cell + 20); War(peace, r); Duel(fight, r, cell); if (tags.GetChildCount() > 0) c.Add(tags); else tags.Free();
    }

    /// <summary>The badge, the name and the voice of the House in front of its first city, and what lies between it and the player.</summary>
    void Banner(Container c, RivalView r)
    {
        var info = Lore.Of(r.Id); var ink = Ui.Ink(r.Id);
        var band = c.Add(new PanelContainer { ClipContents = true, MouseFilter = Control.MouseFilterEnum.Pass }).Min(0, high); band.AddThemeStyleboxOverride("panel", Kit.Shared("banner", () => Ui.Box(new Color("0a0b0d"), 1, Ui.Line)));
        var back = band.Add(new Control { ClipContents = true }.Quiet());
        if (Melting(WindowParts.Seat(V, r), .18f, 1.02f) is { } sight) { back.Add(sight).Fill(); sight.AnchorLeft = .26f; }
        else { var mark = back.Add(new TextureRect { Texture = Ui.Mark(r.Id), Modulate = new(ink, .10f), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps }.Quiet()); mark.SetAnchorsPreset(Control.LayoutPreset.CenterRight); (mark.OffsetLeft, mark.OffsetRight, mark.OffsetTop, mark.OffsetBottom) = (-360, 20, -190, 190); }
        var row = band.Add(Kit.Pad(18, 12, 18, 12)).Add(Kit.Row(20)); row.Add(Kit.Badge(r.Id, Math.Min(high - 26, narrow ? 116 : 148))); var words = row.Add(Kit.Col(2)).Grow().Mid(); words.Add(Kit.Pad(-2, 0, 0, 0)).Add(Kit.Label("House " + info.Name, narrow ? 28 : 38, ink, Ui.Title).Soft()); words.Add(Kit.Label(info.Words + (r.Human ? ", played at this table" : ""), 16, Ui.Text).Soft()); words.Add(Kit.Gap(4));
        heard.Clear(); if (!r.Human && Speech.Say("window House", Speech.OfRival(V, r), r.Seat, V.Turn, 0, heard) is { } line) words.Add(Voice(line, 16).Soft());
        var side = row.Add(Kit.Col(6)); side.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; var (icon, name, text, tone) = Bond(r);
        void Tag(Control chip) { chip.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd; side.Add(chip); }
        if (icon != "") Tag(Plate(icon, name, tone, name + "\n" + text));
        if (FeudText.Word(r) is { } blood) Tag(Plate("mourning", $"{blood}, {r.Heat:0}", r.Feud ? Ui.Bad : Ui.Warn, FeudText.Tip(r)));
        if (r.HasCause && !r.Remembers && !r.Feud && r.Relation != Relation.War) Tag(Plate("cause", "Just cause for war", Ui.Warn, "Just cause\nThe Society would take your side. Declaring war on them costs no influence, no standing and no Gold loyalty."));
        if (r.Remembers) Tag(Plate("grudge", "Does not forget", Ui.Bad, "A broken word\nYou broke your word to this House. It will never agree to a truce with you again, and it always has a just cause."));
        if (V.League == r.Seat) Tag(Plate("war", "All against them", Ui.Warn, $"Closed ranks\nThis House towers over all others, so they stand together against it for as long as it holds more than {League.Calm(V)} provinces."));
        if (V.Scepter == r.Seat) Tag(Plate("scepter", "Dawn Scepter", Ui.Warn, $"The Dawn Scepter\nThe Senate stands behind whoever carries it. A claim of theirs is won after {r.ClaimHold} turns."));
        if (Balance.GuardOf(V) is { Heir: >= 0 } g && g.Master == r.Seat) Tag(Plate("praetorian", "The Guard looks around", g.Heir == V.Seat ? Ui.Good : Ui.Dim, GuardText.Tip(V, g, Game)));
    }
    readonly List<string> heard = [];
    /// <summary>A tag that stands on a picture, so it has a dark ground.</summary>
    static Control Plate(string icon, string text, Color tone, string tip) { var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Pass }; p.AddThemeStyleboxOverride("panel", Kit.Shared("dark tag", () => Ui.Box(new Color(.03f, .033f, .04f, .82f)))); p.Add(Chip(icon, text, tone, tip)); return p; }

    void Claim(Container c, RivalView r)
    {
        int left = Math.Max(1, r.ClaimHold - Math.Max(0, r.ClaimTurns)); var p = c.Add(new PanelContainer()); p.AddThemeStyleboxOverride("panel", Kit.Shared("claimed", () => { var s = Ui.Box(new Color(Ui.Bad, .17f), 10, Ui.Bad); s.ContentMarginLeft = s.ContentMarginRight = 16; return s; }));
        var row = p.Add(Kit.Row(14)); row.Add(Kit.Icon("claim", 26, Ui.Bad)); row.Add(Kit.Label($"Claims {V.Prize}. It is theirs in {Count(left, "turn", "turns")}.", 18, Ui.Text, Ui.Semi)); row.Add(Kit.Label($"Take {Lore.InText(V.Throne)}, or leave them fewer than {Count(V.ClaimRegions, "province", "provinces")}.", 15, Ui.Text, wrap: true)).Right();
    }

    /// <summary>Everything else that is worth knowing, as small tags along the foot of its page: its ships and soldiers, its tricks, the worlds it rules and the reforms it has made.</summary>
    HFlowContainer Traits(RivalView r)
    {
        var row = Kit.Flow(8);
        if (r.Obsidians > 0) row.Add(Chip("warband", $"{Count(r.Obsidians, "band", "bands")} of Obsidians", Ui.Warn, $"Obsidians\nThey make all troops of this House {(Balance.Obsidians(r.Obsidians, r.Freed) - 1) * 100:0.#}% stronger. " + (r.Freed ? "They follow it by choice." : "They would leave if somebody told the clans of the Southern Ice that Golds are no gods."), 14));
        if (V.Worlds.Skip(1).Any()) row.Add(Chip("ship", $"Fleet over {Lore.Of(r.Orbit).InText}", Ui.Dim, $"Its fleet\nAn Iron Rain of this House can only fall on {Lore.Of(r.Orbit).InText}. If you send your own fleet there while you are at war, the two will fight. If both already lie there, open the Attack tab of one of their provinces on that world.", 14));
        if (r.Feuds is { Count: > 0 } feuds && feuds.Where(s => s != V.Seat && V.Rival(s)?.Alive == true).ToList() is { Count: > 0 } foes) row.Add(Chip("mourning", "Blood feud with " + string.Join(" and ", foes.Select(s => Lore.Of(V.Rival(s)!.Id).Name)), Ui.Dim, "A feud between rivals\nBoth have a just cause for war at any time, and they like it better than a war against anybody else.", 14));
        if (r.Prizes > 0) row.Add(Chip("prize", Count(r.Prizes, "captured ship", "captured ships"), Ui.Dim, Theirs(SidePanel.PrizeTip), 14));
        if (r.Lancer is { } waiting) row.Add(Chip("lancer", "A lancer waits", Ui.Dim, $"{waiting.Name}\nA lancer in waiting, who steps in for whoever falls.\nCommand {waiting.Command}, Cunning {waiting.Cunning}, Blade {waiting.Blade}.", 14));
        if (r.Screens != "") row.Add(Chip(GameScreen.Screens(r.Screens), r.Screens == Balance.Black ? "Screens are black" : "Owns the channels", Ui.Dim, r.Screens == Balance.Black ? "Black screens\nThe Rising grows more slowly in their lands, and all their Colors are angry." : "Bought channels\nTheir standing rises a little each turn, and they can bend a story more safely.", 14));
        if (V.DockRule != DockRule.Open && V.Regions[Lore.Phobos].Owner == r.Seat) row.Add(Chip(GameScreen.Docks(V.DockRule), V.DockRule == DockRule.Toll ? "Takes a toll at Phobos" : "Closed the docks", V.DockRule == DockRule.Toll ? Ui.Dim : Ui.Bad, V.DockRule == DockRule.Toll ? $"The toll\nEvery province on Mars that is not theirs pays {Balance.TollText(V.Pace)} a turn." : "Closed docks\nNo other House can use Phobos. All of them have a just cause for war.", 14));
        foreach (var w in r.Worlds) row.Add(Chip("world", $"Rules all of {Lore.Of(w).InText}", Ui.Warn, Lore.Of(w).Bonus + "\n" + Theirs(Lore.Paced(Lore.Of(w).BonusText, V.Pace)), 14));
        if (r.Reforms.Count > 2) row.Add(Chip("reform", Count(r.Reforms.Count, "reform", "reforms"), Ui.Dim, "Their reforms\n" + string.Join("\n", r.Reforms.Select(k => $"{Lore.Reform(k).Name}. {Law(k)}")), 14)); else foreach (var k in r.Reforms) row.Add(Chip("law_" + k, Lore.Reform(k).Name, Ui.Dim, Lore.Reform(k).Name + "\n" + Law(k), 14));
        return row; string Law(string k) => Theirs(Lore.Paced(Lore.Reform(k).Text, V.Pace));
    }
    // The lore speaks to whoever plays the House.
    static string Theirs(string s) => s.Replace(" you lose", " they lose").Replace(" you earn", " they earn").Replace("Yours ", "Theirs ").Replace("you send", "they send").Replace("Your ", "Their ").Replace("your ", "their ").Replace(" you ", " them ").Replace(" you.", " them.").Replace("You ", "They ");

    // ------------------------------------------------------------ their people

    void Someone(Container c, RivalView r, Person p)
    {
        bool restless = p.Wants != p.Office && r.Id != HouseId.Telemanus;   // in House Telemanus loyalty does not wear away
        var top = c.Add(new RichBox()).Tip($"{p.Name}\n{p.Office}. {Theirs(Lore.OfficeText(p.Office))}\nCommand {p.Command}, Cunning {p.Cunning}, Blade {p.Blade}.\n{p.Trait}. {Lore.Paced(Lore.TraitText(p.Trait), V.Pace).Replace("betray you", "betray them")}" + (p.Wants == p.Office ? "" : $"\nWants to be {p.Wants}." + (restless ? " That wears on their loyalty." : ""))).Add(Kit.Row(14)).Quiet();
        top.Add(Portrait.Of(p, r.Id, face, restless ? Temper.Doubtful : V.Me.Relations[r.Seat] == Relation.War ? Temper.Hostile : Temper.Loyal)); var t = top.Add(Kit.Col(2)).Quiet().Grow().Mid(); t.Add(Kit.Label(FirstName(p), 17, Ui.Text, Ui.Title).Within(narrow ? 110 : 112, 13)).Quiet();
        t.Add(Kit.Label(p.Office.ToString(), 15, Ui.Text)).Quiet(); t.Add(Kit.Label(p.Trait + (restless ? ", restless" : ""), 14, restless ? Ui.Warn : Ui.Dim)).Quiet(); t.Add(Kit.Gap(4));
        var skills = t.Add(new GridContainer { Columns = 3 }).Quiet(); skills.AddThemeConstantOverride("h_separation", 6); skills.AddThemeConstantOverride("v_separation", 0);
        foreach (var (name, icon, needs, of) in Skills) { bool key = needs == p.Office; skills.Add(Kit.Icon(icon, 15, key ? Ui.Text : Ui.Mute)); skills.Add(Kit.Label(name, 14, key ? Ui.Text : Ui.Dim, Ui.Cond)).Quiet().Min(54); skills.Add(Kit.Label($"{of(p)}", 17, key ? Ui.Text : Ui.Dim, key ? Ui.CondBold : Ui.CondSemi)).Right().Min(20); }
        if (p.GuestOf == V.Seat) { Game.Guest(c, r, p, !narrow); return; }
        double hit = Odds.Bribe(V.Me, r, p);
        c.Add(Game.OrderButton("bribe", "Bribe", new Order(OrderKind.Suborn) { House = r.Seat, Person = p.Id }, $"Takes about {hit:0} loyalty to their House from {FirstName(p)}. {(p.Trait == Trait.Devoted ? "They will not betray it while any loyalty is left." : $"Below {Balance.Breaking} they may betray it.")}\nIf you are caught, you lose {Balance.Shame(V.Me.Id, Balance.BribeShame):0.#} standing and give House {Lore.Of(r.Id).Name} a just cause for war."));
    }

    // ------------------------------------------------------------ what can be done

    void War(Container c, RivalView r)
    {
        var declare = new Order(OrderKind.DeclareWar) { House = r.Seat };
        if (r.Relation == Relation.War) c.Add(Game.Row("truce", "Offer a truce", Game.Truce(r).Effect, new Order(OrderKind.OfferTruce) { House = r.Seat }, Game.Truce(r).Tip));
        else if (r.Relation == Relation.Truce) c.Add(Game.Dressed(Game.Break(r)));
        else c.Add(Game.Row("war", "Declare war", r.HasCause ? "You have a just cause" : $"Standing −{Balance.Shame(V.Me.Id, Balance.WarShame):0}, Golds −{Balance.WarGold:0}", declare, r.HasCause ? "Nobody will blame you, so you lose no standing and no loyalty with your Golds." : "You have no just cause. The Society will think less of you, and so will your Golds. If they declare war on you in the same turn, nobody is blamed.", Ui.Bad));
        if (Game.Pledge(r) is { } pledge) c.Add(Game.Dressed(pledge)); else c.Add(Kit.Pad(RowButton.Air, 9, 0, 0)).Add(Kit.Label(Talks.Pact(V, r) is var (now, ends) && r.Relation == Relation.Truce ? now : ends, 14, Ui.Dim, wrap: true));
    }

    void Duel(Container c, RivalView r, float cell)
    {
        var mine = V.Me.Holder(Office.Heir); var theirs = r.Circle.Serving(Office.Heir); bool fight = mine != null && theirs != null;
        if (!fight) { c.Add(Kit.Pad(RowButton.Air, 9, 0, 0)).Add(Kit.Label(mine == null ? "Nobody is there to fight a duel for you." : "They have no champion whom you could call out.", 15, Ui.Dim, wrap: true)); return; }
        Container two = narrow ? c : c.Add(Kit.Row(20)); List<OrderRow> rows = []; foreach (int terms in new[] { Balance.ToAYield, Balance.ToTheDeath }) { var (effect, tip) = Odds.Duel(V, r, terms)!.Value; var row = two.Add(Game.Row("duel", Odds.DuelName(terms), $"Standing\u00a0+{Balance.Stakes(terms).Fame:0} or\u00a0−{Balance.Shame(V.Me.Id, Balance.Stakes(terms).Shame):0}", DuelDialog.For(Game, r, terms), tip)).Grow(); Bet(row, Balance.DuelChance(V.Me.Id, mine!, r.Id, theirs!), effect); rows.Add(row); }
        // Side by side each has only the width of one person. If one of the names is too long for it, both are set in the condensed letters.
        if (!narrow && rows.Any(x => ((Control)x.GetChild(0)).GetCombinedMinimumSize().X > cell)) foreach (var x in rows) if (x.GetChild(0).GetChild(0).GetChild(1).GetChild(0) is Label name) { name.AddThemeFontOverride("font", Ui.CondSemi); name.AddThemeFontSizeOverride("font_size", 17); }
        DuelDialog.Button(c, Game, r, () => Game.Open(new RivalsWindow(r.Seat)), true);
    }
    /// <summary>The chance to win stands large before the price, as the odds of an attack do in the side panel.</summary>
    static void Bet(OrderRow row, double chance, string words)
    {
        row.TooltipText += "\n" + words.Split(':')[0] + "."; if (row.Disabled || row.GetChild(0).GetChild(0) is not HBoxContainer line || line.GetChildCount() < 3) return;
        var l = line.Add(Kit.Label(Percent(chance), 22, DuelDialog.Tone(chance), Ui.CondBold)).Quiet().Mid(); line.MoveChild(l, line.GetChildCount() - 2);
    }
}
