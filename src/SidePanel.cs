using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The panel on the right. With nothing selected it lists the player's provinces, those that need care first. With a province selected
/// it shows the facts and every order that makes sense there. This file holds the frame, the facts and the list. SideOrders.cs holds the orders.
/// </summary>
public partial class SidePanel : GamePanel
{
    enum Kind { Mine, Minor, Rebels, Peace, Foe }
    enum Tab { Army, Build, People, Attack, Talk }

    PlayerView? seen; int region = -2, before = -1; List<Order> planned = [];                       // what the panel shows now
    readonly Dictionary<Kind, Tab> tabs = []; bool folded;                                           // kept from one province to the next, the tabs for one turn
    (int From, int To)? march; bool rain; int rainFrom = -1;                                        // the attack or move being planned
    readonly VBoxContainer top = Kit.Col(8), body = Kit.Col(8); readonly ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; PanelContainer frame = null!;

    PlayerView V => Game.V;
    RegionView Here => V.Regions[region];
    int Free(int r) => Checker.Free(V, Game.Orders, r);
    static World WorldOf(int r) => Lore.Regions[r].World;
    static string Place(int r) => GameScreen.Place(r);

    public override void _Ready()
    {
        // The glass is only as tall as what it shows, and the map can be clicked below it.
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); MouseFilter = MouseFilterEnum.Ignore;
        frame = this.Add(new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin }); frame.AddThemeStyleboxOverride("panel", Kit.Glass());
        var col = frame.Add(Kit.Col(10)); col.Add(top); col.Add(scroll).Add(body).Grow();
        // A full list holds the panel open when the window shrinks, so its own size does not tell. The screen does.
        top.MinimumSizeChanged += Fit; body.MinimumSizeChanged += Fit; Resized += Fit; Game.Resized += () => Callable.From(Fit).CallDeferred();
    }
    /// <summary>The panel grows with its content until the space between the bars is used up. Only then the lower part scrolls.</summary>
    void Fit()
    {
        float room = GetParentAreaSize().Y + OffsetBottom - OffsetTop - 42 - top.GetCombinedMinimumSize().Y;
        scroll.CustomMinimumSize = new(0, MathF.Ceiling(Math.Min(body.GetCombinedMinimumSize().Y, room)));
    }

    public override void Refresh()
    {
        // Without news nothing is rebuilt, because that would end a drag on the slider.
        bool moved = seen != V || region != Game.Selected; if (!moved && planned.SequenceEqual(Game.Orders)) return;
        if (seen != V) tabs.Clear();
        if (moved) { before = seen == V ? region : -1; region = Game.Selected; }
        (seen, planned) = (V, [.. Game.Orders]); if (moved) Suggest();
        Rebuild(moved);
    }
#if DEBUG
    /// <summary>Makes the next Refresh rebuild the panel even without news, to see how long that takes.</summary>
    public void Forget4Test() => seen = null;
#endif
    /// <summary>True while a march is being put together, which takes the place of the recruiting.</summary>
    public bool Marching => march != null;
    void Rebuild(bool moved = false)
    {
        int y = moved ? 0 : scroll.ScrollVertical; top.Clear(); body.Clear(); Visible = region >= 0 || V.Mine.Any(); if (!Visible) return;
        if (region < 0) Overview(); else Province();
        scroll.Visible = body.GetChildCount() > 0; Fit(); Callable.From(() => { if (IsInstanceValid(scroll)) scroll.ScrollVertical = y; }).CallDeferred();
        if (moved) { top.Appear(); body.Appear(); }
    }

    // ------------------------------------------------------------ a province

    Kind KindOf(int r) => V.Regions[r].Owner switch
    {
        Region.Minor => Kind.Minor, Region.Rebels => Kind.Rebels, var o when o == V.Seat => Kind.Mine,
        var o => V.Rival(o)!.Relation == Relation.War || Game.Orders.Any(q => q.Kind == OrderKind.DeclareWar && q.House == o) ? Kind.Foe : Kind.Peace,
    };
    Control OwnerBadge(int owner, int size) => owner switch { Region.Minor => Kit.Badge("minor", Ui.Neutral, size), Region.Rebels => Kit.Badge("rising", Ui.RebelRed, size), _ => Kit.Badge(Game.HouseOf(owner), size) };

    void Province()
    {
        var kind = KindOf(region); Header(kind); Facts(kind); Laurels(); if (V.Over) return;
        (Tab Value, string Name, string Tip)[] all = kind == Kind.Mine
            ? [(Tab.Army, "Army", "Raise legions, move them or attack"), (Tab.Build, "Build", "Mines, markets and forts"), (Tab.People, "People", "Informants, relief and crackdowns")]
            : [(Tab.Attack, "Attack", "March on it, or call down the Iron Rain"), kind switch { Kind.Minor => (Tab.Talk, "Win over", $"Court {Lore.Holder(region)} until it joins you"), Kind.Rebels => (Tab.Talk, "Parley", "Offer the rebels terms"), _ => (Tab.Talk, "Diplomacy", "War, truces and duels") }];
        var tab = tabs.GetValueOrDefault(kind, kind == Kind.Peace ? Tab.Talk : all[0].Value); top.Add(Kit.Choice(all, tab, t => { tabs[kind] = t; if (kind == Kind.Mine) march = null; Rebuild(); }));
        switch (tab) { case Tab.Army: Army(); break; case Tab.Build: Build(); break; case Tab.People: People(); break; case Tab.Attack: Attack(kind); break; default: Talk(kind); break; }
    }

    void Header(Kind kind)
    {
        var info = Lore.Regions[region]; var world = Lore.Of(info.World); int owner = Here.Owner; var color = Game.Map.OwnerColor(owner);
        var head = top.Add(Kit.Row(12)); head.Add(OwnerBadge(owner, 54)); var names = head.Add(Kit.Col(-3)).Grow().Mid();

        var land = V.On(info.World).ToList(); var home = V.Rivals.Select(r => r.Id).Append(V.Me.Id).Where(h => Lore.HomeOf(h, V.Map)?.Contains(region) == true).Select(h => $"House {Lore.Of(h).Name} comes from here.");
        names.Add(Rich(Kit.Label($"{world.Name}  ·  {info.Kind}", 14, Ui.Dim, Ui.Cond), $"{world.Name}, {char.ToLower(world.Title[0])}{world.Title[1..]}\n{world.Text}\nYou hold {land.Count(r => V.IsMine(r.Id))} of its {land.Count} provinces. {Hud.Whole(info.World)}\n{string.Join("\n", home)}"));
        // The longest names get a smaller size, so that none is cut.
        int size = 24; while (size > 17 && Ui.Title.GetStringSize(info.Name, fontSize: size).X > 236) size--;
        names.Add(Kit.Label(info.Name, size, Ui.Text, Ui.Title)).Min(0, Ui.Title.GetHeight(24));
        string state = V.Rival(owner) is not { } r ? "" : kind == Kind.Foe ? r.Relation == Relation.War ? ", at war with you" : ", war is planned" : r.Relation == Relation.Truce ? $", truce until turn {r.TruceEnds}" : ", at peace with you";
        names.Add(Kit.Label(Game.OwnerName(region) + state, 15, color, Ui.Semi));
        var corner = head.Add(Kit.Col(-2)); corner.Add(Kit.IconButton("close", () => Game.Select(-1), "Close\nEsc", 32));
        if (region != Game.City) corner.Add(Kit.IconButton("city", () => Game.EnterCity(region), $"Visit\nFly down and see {Lore.InText(region)} from close by.\nKey: V", 32));
        top.Add(new ColorRect { Color = color }.Min(0, 2).Quiet());
        // Orders take the place of the text, and both have room for two lines, so that the buttons below stay where they are.
        // A city that waits for a Triumph needs the room for something else.
        var plans = Plans(); if (plans != null || V.Me.TriumphAt != region) { var words = top.Add(Kit.Pad(0, 0, 0, 0)).Min(0, 38); words.Add(plans ?? Kit.Label(info.Text, 14, Ui.Dim, wrap: true)).Mid(); }
        void Note(string icon, string text, string tip, Color tone) { var x = Kit.Row(8); x.Add(Kit.Icon(icon, 18, tone)); x.Add(Kit.Label(text, 15, tone, Ui.Medium)); top.Add(Rich(x, tip)); }
        if (region == V.Throne) Note("claim", $"{GameScreen.Upper(V.Prize)} is claimed from here.", $"{GameScreen.Upper(V.Prize)}\nTo claim it, hold this province and {V.ClaimRegions} in all, with {Balance.ClaimStanding:0} standing and willing Golds. Then keep them for {V.ClaimHold} turns.", Ui.Warn);
        if (region == Lore.Citadel && V.HomeFleet) Note("ship", "The Sovereign's home fleet guards Luna.", "The home fleet\nWhile the Praetorians hold the Citadel, no other fleet may lie over Luna, and no Iron Rain can fall on any of its provinces. Legions still land where a fleet lane ends.", Ui.Dim);
        if (WorldOf(region) == World.Belt && V.Me.Rest == Region.Rebels) Note("ship", "The stations are closed to your ships.", $"Closed stations\nYour ships burn {Balance.NoStation:0} times the usual helium-3 on every flight to the Belt and away from it, until you take a station or make peace with whoever keeps one.", Ui.Bad);
        else if ((region != Lore.Phobos || !V.IsMine(region)) && Balance.Perk(region, V.IsMine(region)) is { } perk) { int dot = perk.IndexOf(". ", StringComparison.Ordinal); Note(region switch { Lore.Phobos => "dock", Lore.Hildas or Lore.Ceres => "ship", Lore.Citadel => "influence", Lore.Callisto or Lore.SouthernIce => "recruit", _ => "credits" }, perk[..(dot + 1)], $"{Place(region)}\n{perk[(dot + 2)..]}", Ui.Accent); }
        Harbor(); Dug(Note); if (Here.StrikeEnds >= V.Turn) Note("red", $"On strike until turn {Here.StrikeEnds + 1}", "A strike\nNobody works here, so the province earns nothing, and nobody can build or raise legions." + (V.IsMine(region) ? "\nRelief ends it at once, and so does a crackdown." : ""), Ui.Bad);
    }

    void Facts(Kind kind)
    {
        var r = Here; var me = V.Me; bool mine = kind == Kind.Mine; int count = V.Mine.Count(); var stats = top.Add(Kit.Row(4));
        void Stat(string icon, string n, string name, string tip) => stats.Add(Rich(Kit.Stat(icon, n, name), tip)).Grow();
        Stat("legion", r.Troops?.ToString() ?? "?", r.Troops == 1 ? "legion" : "legions", r.Troops is not int t ? "Legions\nNobody knows how many. Send informants, or hold a province next to it."
            : $"Legions\nWith its forts, the garrison defends like {Balance.DefensePower(t, r.Forts, Stand(r)) / (mine ? 1 : Balance.TroopQuality(me)):0} of your legions in the open.");
        Stat("fort", $"{r.Forts}", r.Forts == 1 ? "fort" : "forts", $"Forts\nEach one makes defenders fight {Balance.FortBonus * 100:0}% better. A province can hold {Balance.MaxWorks}. One falls when the province is taken.");
        Stat("mine", $"{r.Mines}", r.Mines == 1 ? "mine" : "mines", $"Mines\nEach one here brings {Balance.MineText(region)} more a turn, before bonuses. Only Mars has rich seams of helium-3. A province can hold {Balance.MaxWorks}.");
        Stat("market", $"{r.Markets}", r.Markets == 1 ? "market" : "markets", $"Markets\nEach one earns {Balance.MarketYield:0.#} more credits a turn, before bonuses. A province can hold {Balance.MaxWorks}.");

        var with = mine ? IncomeOf(V.Mine) : IncomeOf(V.Mine.Append(r with { Troops = 0 })); var without = IncomeOf(V.Mine.Where(x => x.Id != region));
        var income = Kit.Row(14); income.Add(Kit.Label(mine ? "Each turn" : "Would give you", 15, Ui.Dim)).Grow();
        foreach (var (icon, n) in new[] { ("credits", with.Credits - without.Credits), ("helium", with.Helium - without.Helium), ("influence", with.Influence - without.Influence) })
        { var x = income.Add(Kit.Row(5)); x.Add(Kit.Icon(icon, 16)); x.Add(Kit.Label($"{n:+0.#;−0.#;0}", 17, n > .04 ? Ui.Text : Ui.Dim, Ui.CondSemi)); }
        top.Add(Rich(income, (mine ? "Income\nWhat this province adds each turn" : "Income\nWhat this province would add each turn") + ", with your bonuses and the mood of your Colors."));

        if (kind == Kind.Minor) Bar("court", "Trust", r.Favor, Ui.Accent, $"{Math.Floor(r.Favor):0}", Ui.Text, $"Trust\nHow far you have won {Lore.Holder(region)} over. At {Balance.CourtGoal:0} it joins you and brings its garrison. Each time a rival courts it, you lose {Balance.CourtRivalry:0}.");
        var (word, tone, tip) = kind == Kind.Rebels ? ("In control", Ui.RebelRed.Lightened(.2f), "The rebels rule here. They gather legions slowly, and spread to the provinces next to them.")
            : r.Rising is double x1 ? ($"{Math.Floor(x1):0}%", Heat(x1), x1 >= Balance.UprisingFrom ? "It can rise up on any turn now." : x1 >= Balance.CrackdownFrom ? "Relief calms it. A crackdown breaks it." : "All is quiet.")
            : mine && V.RisingPublic ? ($"Below {Balance.NoticedFrom:0}%", Ui.Dim, "Nobody knows exactly. Informants would.") : ("Unknown", Ui.Dim, "Rebels gather in secret. Informants can find out.");
        if (mine)
        {
            // The player knows every reason, even while nobody can say how strong the Rising already is.
            var why = Balance.RisingGrowth(Hud.Ahead(V, planned).Me, region, count, Balance.EasyRule(V.Regions.Count, V.Rivals.Count + 1), (double)V.Turn / V.Turns, V.RisingPublic, me.Claiming || V.Rivals.Any(x => x.Claiming), V.Links(region).Count(x => V.Regions[x].Owner == Region.Rebels), V.BaseStands, V.Rumor);
            tip += $"\nEach turn {Hud.Signed(why.Sum(x => x.By) * V.Pace)}%: {string.Join(", ", why.Where(x => Math.Abs(x.By * V.Pace) >= .05).OrderByDescending(x => Math.Abs(x.By)).Select(x => $"{x.Why} {Hud.Signed(x.By * V.Pace)}"))}.";
        }
        var bar = Bar("rising", "Rising", r.Rising ?? 0, tone, word, tone, $"The Rising\n{tip}{(kind == Kind.Rebels ? "" : $"\nFrom {Balance.CrackdownFrom:0}% a crackdown works. Below that it makes rebels of the innocent.\nFrom {Balance.UprisingFrom:0}% the province can rise up.")}", Balance.CrackdownFrom, Balance.UprisingFrom);
        var spy = new Order(OrderKind.Informants) { Region = region }; string? no = Game.Why(spy);
        if (me.Watched[region] >= V.Turn) bar.Add(Rich(Kit.Icon("informants", 18, Ui.Accent), $"Informants\nThey report from here until turn {me.Watched[region]}."));
        else if (kind != Kind.Rebels || r.Troops == null) bar.Add(Kit.IconButton("informants", () => Game.Give(spy), $"Send informants\nThey show the Rising and the garrison, here and next door.\nCost: {Kit.CostText(Balance.PriceOf(me, spy))}", 26, no, no == null));
    }
    /// <summary>Income with the moods, reforms and quota that this turn's orders lead to, as in the bar at the top.</summary>
    Income IncomeOf(IEnumerable<RegionView> land) => Balance.IncomeOf(Hud.Ahead(V, planned).Me, land.Select(r => (r.Id, r.Mines, r.Markets, r.Troops ?? 0)), V.Pace);
    /// <summary>Extra strength of the defenders, as far as the player can know, the same as in Balance.Forecast.</summary>
    double Stand(RegionView r) => r.Owner == V.Seat ? Balance.LastStand(V.Mine.Count()) * Balance.HomeGround(V.Me.Id) : Balance.KnownDefense(V, r);
    static Color Heat(double rising) => rising >= Balance.UprisingFrom ? Ui.Bad : rising >= Balance.CrackdownFrom ? Ui.Warn : Ui.Good;

    /// <summary>A named meter with its value in words. Returns the row, for a button at its end.</summary>
    HBoxContainer Bar(string icon, string name, double value, Color fill, string word, Color tone, string tip, params double[] marks)
    {
        var row = Kit.Row(8); row.Add(Kit.Icon(icon, 18)); row.Add(Kit.Label(name, 15, Ui.Dim)).Min(42);
        // A thin outline, so that an empty meter still looks like one.
        var track = row.Add(new PanelContainer { MouseFilter = MouseFilterEnum.Pass }).Grow().Mid(); track.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Line, 1, null, 0, 5)); track.Add(new Meter(value, fill, 8, marks)); row.Add(Kit.Label(word, 16, tone, Ui.CondSemi));
        top.Add(Rich(row, tip)).Min(0, 26); return row;
    }
    static RichBox Rich(Control inside, string tip) { var b = new RichBox { TooltipText = tip, MouseFilter = MouseFilterEnum.Pass }; b.Add(inside); return b; }

    // ------------------------------------------------------------ all provinces

    void Overview()
    {
        var mine = V.Mine.Select(r => (r.Id, Care: Care(r))).OrderBy(x => x.Care?.Rank ?? 9).ToList(); var urgent = mine.Where(x => x.Care != null).ToList();
        var title = top.Add(new RowButton(() => { folded = !folded; Rebuild(); }, folded ? "Show your provinces" : "Fold this list", height: 32, bare: true)).Row;
        title.Add(Kit.Label("Your provinces", 18, Ui.Text, Ui.Semi)); title.Add(Kit.Label($"{mine.Count}", 18, Ui.Dim, Ui.CondSemi)).Grow();
        if (urgent.Count > 0) { title.Add(Kit.Icon("fear", 16, Ui.Warn)); title.Add(Kit.Label($"{urgent.Count}", 17, Ui.Warn, Ui.CondSemi)); }
        title.Add(new Chevron { Down = !folded }); if (folded) return;

        // Whatever went wrong last turn stands here, so that nobody has to look for the reason.
        var told = V.Me.News.Where(n => n.Kind == NewsKind.Bad && n.Turn == V.Turn - 1).ToList();
        // What only this House knows about a battle follows the news that everyone heard.
        string Whole(Happening x) { var more = told.Find(n => n.Region >= 0 && n.Region == x.Region); if (more != null) told.Remove(more); return more == null ? x.Text : $"{x.Text} {more.Text}"; }
        var bad = V.Happenings.Where(x => x.Kind != HappeningKind.Truce && x.Attacker != x.Defender && !(x.Kind == HappeningKind.Docks && x.Attacker == V.Seat) && x.Detail is not ("sent" or "home") && (x.Success ? x.Defender : x.Attacker) == V.Seat).Select(Whole).ToList(); bad.AddRange(told.Select(n => n.Text).Distinct());
        if (bad.Count > 0 && !V.Over)
        {
            var part = body.Add(Kit.Col(3)); part.Add(Kit.Heading("Bad news from last turn", "news")); part.Add(Kit.Card(out var words, 10, Ui.Bad, new Color(Ui.Raised, .7f), 8));
            foreach (var text in bad.TakeLast(4)) words.Add(Kit.Label(text, 15, Ui.Text, wrap: true));
            if (bad.Count > 4) words.Add(Kit.Label($"{bad.Count - 4} more in the News window.", 15, Ui.Dim, wrap: true));
        }
        Honors();
        if (urgent.Count > 0) Group("Needs attention", "fear", urgent.Select(x => (x.Id, x.Care!.Value.Words, x.Care!.Value.Tone, x.Care!.Value.Foe)));
        var targets = Reach();
        if (targets.Count > 0) Group("Within reach", "attack", targets.Select(x => (x.Id, $"{x.Odds * 100:0}% to take", Tone(x.Odds), V.Regions[x.Id].Owner)));
        if (mine.Count > urgent.Count) Group(urgent.Count > 0 ? "All quiet" : "Yours", "check", mine.Where(x => x.Care == null).Select(x => (x.Id, $"{Free(x.Id)} {(Free(x.Id) == 1 ? "legion" : "legions")}", Ui.Dim, V.Seat)));

        void Group(string name, string icon, IEnumerable<(int Id, string Words, Color Tone, int Who)> items)
        {
            var col = body.Add(Kit.Col(3)); col.Add(Kit.Heading(name, icon));
            foreach (var (id, words, tone, who) in items)
            {
                var row = col.Add(new RowButton(() => { if (mine.Find(x => x.Id == id).Care is { } care) tabs[Kind.Mine] = care.Rank is 0 or 3 ? Tab.People : Tab.Army; Game.Select(id, true); }, $"{Place(id)}\n{Lore.Of(WorldOf(id)).Name}, {char.ToLower(Lore.Regions[id].Kind[0])}{Lore.Regions[id].Kind[1..]}. {(V.IsMine(id) && who != V.Seat ? $"{Game.HouseName(who)} could take it with the legions next door." : V.IsMine(id) ? "Click to go there." : "These are the odds when every free legion next door goes that you have helium-3 for.")}")).Row;
                row.Add(Kit.Label(Place(id), 15, Ui.Text, Ui.Medium)).Grow(); row.Add(Kit.Label(words, 15, tone, Ui.CondSemi)); if (who != V.Seat) row.Add(OwnerBadge(who, 20));
            }
        }
    }
    /// <summary>The provinces that the player could take this turn with the legions next door, the surest first.</summary>
    public List<(int Id, double Odds)> Reach()
    {
        bool act = !V.Over && Checker.Left(V, Game.Orders).Command > 0;
        return V.Regions.Where(r => act && r.Owner != V.Seat && KindOf(r.Id) != Kind.Peace && Game.Orders.All(o => o.Region != r.Id))
            .Select(r => (r.Id, Odds: Together(r.Id) ?? 0)).Where(x => x.Odds >= .6).OrderByDescending(x => x.Odds).ThenByDescending(x => Lore.Regions[x.Id].Credits).Take(3).ToList();
    }
    /// <summary>Why a province of the player needs care, worst first, or null when it does not.</summary>
    (double Rank, string Words, Color Tone, int Foe)? Care(RegionView r)
    {
        if (V.Over) return null; int troops = Free(r.Id) + planned.Where(o => o.Region == r.Id && o.Kind is OrderKind.Recruit or OrderKind.March).Sum(o => o.Amount);
        double guard = Balance.DefensePower(troops, r.Forts, Balance.TroopQuality(Soon) * Stand(r));
        var foe = V.Links(r.Id).Select(l => V.Regions[l]).Where(x => V.Rival(x.Owner)?.Relation == Relation.War).GroupBy(x => x.Owner).Select(g => (g.Key, Troops: g.Sum(x => x.Troops ?? 0), Odds: Balance.WinChance(g.Sum(x => x.Troops ?? 0) * Balance.KnownQuality(V.Rival(g.Key)!), guard))).OrderByDescending(x => x.Odds).FirstOrDefault();
        if (r.Rising >= Balance.UprisingFrom) return (0, "May rise up any turn", Ui.Bad, V.Seat);
        if (foe.Odds >= .5) return (1 - foe.Odds, $"{troops} against {foe.Troops}", Ui.Bad, foe.Key);
        if (V.Me.Strikes(r.Id)) return (1.5, "On strike", Ui.Bad, V.Seat);
        if (troops < 1) return (2, "No legions", Ui.Warn, V.Seat);
        return r.Rising >= 40 ? (3, $"Rising at {Math.Floor(r.Rising ?? 0):0}%", Ui.Warn, V.Seat) : null;
    }
}

/// <summary>A button that holds a row of icons and labels, and is as large as they need.</summary>
public partial class RowButton : RichButton
{
    public readonly HBoxContainer Row = Kit.Row(8).Quiet(); readonly MarginContainer? pad; readonly int height;
    public RowButton() { }
    public RowButton(Action press, string tip, bool lit = false, int height = 30, bool bare = false)
    {
        TooltipText = tip; Pressed += press; FocusMode = FocusModeEnum.None; this.height = height;
        foreach (var s in Kit.States)
            AddThemeStyleboxOverride(s, Kit.Shared($"row {s} {lit} {bare}", () => bare ? new StyleBoxEmpty() : Ui.Box(lit ? new Color(Ui.Accent, .18f) : s switch { "hover" => Ui.Hover, "pressed" => Ui.Faint, "disabled" => new Color(Ui.Raised, .35f), _ => new Color(Ui.Raised, .7f) }, 0, lit || s is "hover" or "pressed" ? Ui.Accent : null, 1, 5)));
        int side = bare ? 0 : 8; pad = this.Add(Kit.Pad(side, 0, side, 0).Quiet()).Fill(); pad.Add(Row); pad.MinimumSizeChanged += Fit;
    }
    public override void _Ready() => Fit();
    void Fit() { if (pad != null) CustomMinimumSize = new(pad.GetCombinedMinimumSize().X, Math.Max(height, pad.GetCombinedMinimumSize().Y)); }
}

/// <summary>A thin arrow that points right, or down.</summary>
public partial class Chevron : Control
{
    public bool Down;
    public Chevron() { CustomMinimumSize = new(12, 12); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw() => DrawPolyline(Down ? [new(2, 4), new(6, 8), new(10, 4)] : [new(4, 2), new(8, 6), new(4, 10)], Ui.Dim, 1.8f, true);
}
