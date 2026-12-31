using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The orders on the province panel: armies, the Iron Rain, buildings, the people, and dealings with whoever holds the province.</summary>
public partial class SidePanel
{
    /// <summary>
    /// Picks the likeliest start for an attack: the legions the player just looked at, or else the largest force next door. Where no single column is likely to win, all of them go together.
    /// Once the columns already ordered are nearly sure to win, there is nothing left to suggest, and just as little where all of them together would fail.
    /// </summary>
    void Suggest()
    {
        march = null; rain = false; rainFrom = -1; if (region < 0 || KindOf(region) is Kind.Mine or Kind.Peace) return;
        if (planned.Any(IsArmy) && Planning(region, Help(region)) is not < Sure) return;
        var from = V.Links(region).Where(l => V.IsMine(l) && Free(l) > 0).OrderByDescending(l => l == before).ThenByDescending(Free).ToList(); if (from.Count == 0 || Together(region, 0) is < .05) return;
        march = (planned.Any(IsArmy) || from.Count < 2 || V.Regions[region].Troops == null ? from[0] : from.Find(f => AllIn(f, region) >= .8) is var good && AllIn(good, region) >= .8 ? good : Everyone, region);
    }
    const double Sure = .95;
    /// <summary>In place of the province that an attack starts from: every province next door sends a column.</summary>
    const int Everyone = -1;
    /// <summary>Legions that a rival could move in from next door before the attack arrives.</summary>
    int Help(int r) => Balance.Reinforcements(V, V.Regions[r]);
    /// <summary>The House as it will be when the armies meet. Favors, laws, offices and answers of this turn come before the battles.</summary>
    House Soon => Hud.Ahead(V, Game.Orders.Where(o => o.Key != "obsidians")).Me; // the war band only comes down when the battles are over
    /// <summary>The odds of one more column, together with those already ordered.</summary>
    double? Chance(Order o, int more = 0) => Balance.Forecast(V, o, Game.Orders, Soon, more);
    /// <summary>The odds of the columns already ordered to attack a province.</summary>
    double? Planning(int r, int more = 0) => Chance(new(OrderKind.March) { Region = r }, more);
    /// <summary>The odds when every free legion next door joins them that there is helium-3 for. Unless told otherwise it expects a rival to send all the help there is.</summary>
    double? Together(int r, int? more = null) => Chance(new(OrderKind.March) { Region = r, Amount = Fueled(r) }, more ?? Help(r));
    int Fueled(int r) => Columns(r).Sum(o => o.Amount);
    /// <summary>One column from every province next door, as far as the helium-3 and the commands that are left will go. The shortest roads are paid first. With fewer legions than could march, as many as possible stay behind everywhere.</summary>
    List<Order> Columns(int r, int most = int.MaxValue)
    {
        var (hands, _, fuel, _) = Checker.Left(V, Game.Orders); var all = new List<Order>(); Order March(int from, int n) => new(OrderKind.March) { From = from, Region = r, Amount = n }; double Burn(int from, int n) => Balance.PriceOf(V.Me, March(from, n)).Helium;
        foreach (int from in V.Links(r).Where(x => V.IsMine(x) && Free(x) > 0).OrderBy(x => Burn(x, Free(x)) / Free(x)).ThenByDescending(Free).Take(hands > 0 ? hands : int.MaxValue))
        {
            int go = Enumerable.Range(1, Free(from)).LastOrDefault(n => Burn(from, n) <= fuel); if (go > 0) { fuel -= Burn(from, go); all.Add(March(from, go)); }
        }
        for (int spare = most == int.MaxValue ? 0 : all.Sum(o => o.Amount) - most; spare > 0; spare--) { int i = Enumerable.Range(0, all.Count).Where(i => all[i].Amount > 0).MinBy(i => Free(all[i].From) - all[i].Amount); all[i] = March(all[i].From, all[i].Amount - 1); }
        return [.. all.Where(o => o.Amount > 0)];
    }
    bool IsArmy(Order o) => o.Kind is OrderKind.March or OrderKind.IronRain && o.Region == region;

    /// <summary>What is already ordered for this province or its owner. A click takes it back. Null when there is nothing. A Triumph has its own place below.</summary>
    Control? Plans()
    {
        int owner = Here.Owner; var here = planned.Where(o => o.Region == region || o.From == region || owner >= 0 && o.House == owner && o.Kind is OrderKind.DeclareWar or OrderKind.OfferTruce or OrderKind.Hostage or OrderKind.Duel).Where(o => o.Kind != OrderKind.Triumph).ToList(); if (here.Count == 0) return null;
        var flow = Kit.Flow(6); flow.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        foreach (var o in here)
        {
            string text = o.Kind switch
            {
                OrderKind.Recruit when o.Key == "" => o.Amount == 1 ? "+1 legion" : $"+{o.Amount} legions", OrderKind.March => o.From == region ? $"{Peril.Legions(o.Amount)} to {Lore.InText(o.Region)}" : $"{Peril.Legions(o.Amount)} from {Lore.InText(o.From)}",
                OrderKind.IronRain => o.From == region ? $"{Peril.Legions(o.Amount)} fall on {Lore.InText(o.Region)}" : $"{Peril.Legions(o.Amount)} from {Lore.InText(o.From)}", OrderKind.Build => $"+1 {GameScreen.One(o.Works)}", _ => Game.NameOf(o),
            };
            var chip = flow.Add(new Chip(() => Game.Cancel(o), $"{Game.About(o)}\n{(o.Kind is OrderKind.March or OrderKind.IronRain && !V.IsMine(o.Region) && Planning(o.Region) is double p ? $"{p * 100:0}% to win as planned. " : "")}Click to take this order back.", true)).Row;
            chip.Add(Kit.Icon(Game.IconOf(o), 17)); chip.Add(Kit.Label(text, 14, Ui.Text, Ui.Semi)); chip.Add(Kit.Label("×", 18, Ui.Dim)); RichTip.Etch(chip);
        }
        return flow;
    }

    // ------------------------------------------------------------ armies

    void Army()
    {
        int free = Free(region); bool fight = V.Links(region).Any(l => !V.IsMine(l) && KindOf(l) != Kind.Peace); var list = Group("Move or attack", Note($"{free} free"), Across, ("Legions", Men), (fight && free > 0 ? "Chance" : "", Luck));
        foreach (int l in V.Links(region).OrderBy(V.IsMine)) if (V.IsMine(l) && free == 0 && Free(l) > 0) Road(list, l, region, l); else Road(list, region, l, l);
        // The chosen order and the recruiting share one place below the list, so that no row ever moves away from the mouse.
        if (march == null) Obsidians(); pinned = !full.Contains((region, march != null)); if (march == null) Raise(); else Planned();
    }
    void Raise()
    {
        Order Make(int n) => new(OrderKind.Recruit) { Region = region, Amount = n }; const string when = "They are ready after this turn's battles, and can march next turn.";
        if (planned.Find(o => o.Kind == OrderKind.Recruit && o.Region == region && o.Key == "") is { } sent) { Act("recruit", $"Raise {WindowParts.Count(sent.Amount, "legion", "legions")}", "", sent, ""); return; }
        int can = Enumerable.Range(1, Balance.MostRecruits).LastOrDefault(n => Game.Why(Make(n)) == null); if (can == 0) { Act("recruit", "Raise legions", "Ready next turn", Make(1), when); return; }
        var block = Block(Ui.Accent); var amount = new Amount(can, can); var go = block.Add(new OrderRow(Game, () => Game.Give(Make(amount.Value)))); block.Add(Kit.Pad(RowButton.Air, 8, RowButton.Air, 8)).Add(amount); amount.Changed += Show; Show(can);
        void Show(int n) { var o = Make(n); go.Set("recruit", $"Raise {WindowParts.Count(n, "legion", "legions")}", "Ready next turn", Balance.PriceOf(V.Me, o), Game.Why(o), when, OrderRow.Kind.Lead); }
    }
    /// <summary>The plate that holds an instrument and the order it belongs to. They touch, so that nobody has to ask what a number is for.</summary>
    VBoxContainer Block(Color? edge = null) { var p = new PanelContainer { MouseFilter = MouseFilterEnum.Pass }; p.AddThemeStyleboxOverride("panel", Kit.Shared($"block {edge?.ToRgba32()}", () => Ui.Box(new(1, 1, 1, .045f), 0, edge is { } e ? new(e, .6f) : Ui.Line))); Spot.Add(p); return p.Add(Kit.Col(0)); }

    /// <summary>How far from the right edge the odds of a road end, and how wide the columns of the legions and of the odds are.</summary>
    const int Go = 12 + RowButton.Air * 2, Across = Go + RowButton.Air, Men = 46, Luck = 62;
    /// <summary>One road or lane between two provinces. A click on it opens the order, and the arrow goes to the other province.</summary>
    void Road(Container list, int from, int to, int other)
    {
        bool open = march == (from, to) || march == (to, from), attack = !V.IsMine(to); var r = V.Regions[other]; var line = list.Add(Kit.Row(0)); if (open) lit = line;
        string about = attack && !V.IsMine(other) ? r.Troops is int t ? $"{t} {(t == 1 ? "legion" : "legions")} and {r.Forts} {(r.Forts == 1 ? "fort" : "forts")}. On their own ground they fight like {Balance.DefensePower(t, r.Forts, Stand(r)) / Balance.TroopQuality(V.Me):0} of your legions." : "Nobody knows its garrison." : $"{WindowParts.Count(Free(other), "legion is", "legions are")} free there.";
        string verb = attack ? other == to ? "Attack" : "Attack from" : other == to ? "Move to" : "Bring from", lane = Lore.Crosses(from, to) ? $"\nA fleet lane to {Lore.Of(WorldOf(other)).InText}. {Balance.FlightText(V.Me, WorldOf(from), WorldOf(to))}" : "";
        bool peace = KindOf(to) == Kind.Peace, truce = V.Rival(r.Owner)?.Relation == Relation.Truce; double? odds = attack && !peace ? AllIn(from, to) : null;
        string word = peace ? truce ? "Truce" : "Peace" : Free(from) < 1 ? "" : !attack ? other == to ? "Move" : "Bring" : odds is double p ? $"{p * 100:0}%" : "?"; bool number = odds != null && Free(from) > 0;
        var row = line.Add(new RoadRow(() => { march = open ? null : (from, to); rain = false; Rebuild(); }, $"{verb} {Lore.InText(other)}\n{Game.OwnerName(other)}. {about}{lane}", open, odds, odds is double q ? Tone(q) : Ui.Dim, (V.IsMine(region) ? V.Links(region).Count() : V.Links(region).Count(V.IsMine) + 2) > 4 ? 30 : 32)).Grow().Row;
        bool flies = Lore.Crosses(from, to); row.Add(OwnerBadge(r.Owner, 24, other)); row.Add(Fitted(Place(other), 16, flies ? 125 : 151)).Grow(); if (flies) row.Add(Kit.Icon("lane", 16));
        End(row, r.Troops == null ? "?" : $"{(V.IsMine(other) ? Free(other) : r.Troops)}", Men, Ui.Text, 18); End(row, word, Luck, odds is double z ? Tone(z) : Ui.Dim, number ? 23 : 16); if (open) RichTip.Etch(row);
        line.Add(Visit(other)); if (open) See(line);
    }
    /// <summary>The order at the foot makes a long list shorter. The road that it is about must not go out of sight below it, because the order does not name it.</summary>
    async void See(Control road)
    {
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInstanceValid(road) || !road.IsInsideTree() || !sill.Visible) return;
        const int dark = 24; float top = road.GlobalPosition.Y - body.GlobalPosition.Y, at = scroll.ScrollVertical, to = Math.Min(top, Math.Max(at, top + road.Size.Y + dark - scroll.Size.Y)); if (Math.Abs(to - at) > 1) CreateTween().TweenProperty(scroll, "scroll_vertical", (int)to, .16f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }
    /// <summary>A name for a narrow column. A long one is set in the condensed letters, so that nothing of it is cut off.</summary>
    static Label Fitted(string text, int size, float room)
    {
        float Long(Font f, int z) => f.GetStringSize(text, fontSize: z).X; Font font = Ui.Medium; if (Long(font, size) > room) { font = Ui.Cond; size++; while (size > 14 && Long(font, size) > room) size--; }
        var l = Kit.Label(text, size, Ui.Text, font); l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; return l;
    }
    /// <summary>The card for the road that was picked.</summary>
    void Planned()
    {
        var (from, to) = march!.Value; int other = from == region ? to : from; if (KindOf(to) == Kind.Peace) { AtPeace(to); return; }
        var block = Block(); var box = block.Add(Kit.Pad(RowButton.Air, 9, RowButton.Air, 9)).Add(Kit.Col(9)); shown = block.GetParent<Control>();
        if (V.IsMine(to)) box.Add(Kit.Choice([(true, "Send there", $"From {Lore.InText(region)} to {Lore.InText(other)}"), (false, "Bring here", $"From {Lore.InText(other)} to {Lore.InText(region)}")], from == region, there => { march = there ? (region, other) : (other, region); Rebuild(); }));
        Compose(block, box, OrderKind.March, from, to);
    }
    Control Visit(int r) { var b = new RowButton(() => Game.Select(r, true), $"Go to {Lore.InText(r)}").Min(Go); b.Row.Alignment = BoxContainer.AlignmentMode.Center; b.Row.Add(new Chevron()); return b; }

    /// <summary>The amount, the odds and the button for one attack or move. Moving the slider changes only these few things, so a drag goes on.</summary>
    void Compose(Container block, Container box, OrderKind kind, int from, int to)
    {
        // Several columns count as one order for the odds, and are given one by one.
        Order Make(int n) => new(kind) { From = from, Region = to, Amount = n }; List<Order> Sent(int n) => from == Everyone ? Columns(to, n) : [Make(n)];
        int free = from == Everyone ? V.Links(to).Where(V.IsMine).Sum(Free) : Free(from); bool attack = !V.IsMine(to); if (free < 1) { box.Add(Kit.Label($"No legions are free {Lore.Where(from)}.", 15, Ui.Dim, wrap: true)); return; }
        // An attack starts with just enough legions to be nearly sure of it.
        double all = attack ? Together(to, 0) ?? 0 : 0; bool help = from != Everyone && all >= .6 && AllIn(from, to, kind) < .5, more = help && planned.Any(IsArmy); int max = from == Everyone ? Fueled(to) : Most(kind, from, to); if (max < 1) { box.Add(Kit.Label("You have no helium-3 to send them.", 15, Ui.Dim, wrap: true)); return; }
        int few = kind == OrderKind.IronRain && V.Me.LongMatch ? Math.Min(max, Balance.GrandRain) : 1, start = attack ? Enumerable.Range(few, max - few + 1).FirstOrDefault(n => Chance(Make(n), Help(to)) >= Sure, max) : Math.Max(1, max - 1);
        if (attack && kind == OrderKind.March) start = Guarded(from, to, start) ?? start;
        if (max < free) box.Add(Kit.Label($"You have helium-3 {(from == Everyone ? "and commands " : "")}for {max} of {free} legions.", 14, Ui.Warn, wrap: true));
        var row = box.Add(Kit.Pad(4, 0, 0, 0)).Add(Kit.Row(12)); row.GetParent<Control>().Visible = attack; var odds = row.Add(Kit.Label("", 38, null, Ui.CondBold)).Min(74); var words = row.Add(Kit.Col(-1)).Grow().Mid();
        var line = words.Add(Kit.Row()); var first = line.Add(Kit.Label("", 16, Ui.Text, Ui.Semi)).Grow(); var why = line.Add(new Tile(() => { }, " ", 6, 2)).Mid(); why.Explains(Game); why.Body.Add(Kit.Label("Why?", 14, Ui.Accent, Ui.Medium)); var second = words.Add(Kit.Label("", 14, Ui.Dim, wrap: true));
        // Rivals give their orders at the same moment, so today's garrison is not the whole truth.
        var third = words.Add(Kit.Row(5)); third.Add(Kit.Label(Help(to) == 1 ? "If the legion next door helps:" : $"If {Help(to)} legions next door help:", 14, Ui.Dim)); var worst = third.Add(Kit.Label("", 17, null, Ui.CondSemi)); third.Visible = attack && Help(to) > 0 && V.Regions[to].Troops != null;
        var sheet = attack ? box.Add(Sheet()) : null;
        if (V.Regions[to].Owner == Region.Minor) { var price = box.Add(Kit.Row(8)); price.Add(Kit.Icon("standing", 16, Ui.Warn)); price.Add(Kit.Label($"Force costs {Balance.Shame(V.Me.Id, Balance.MinorShame):0.#} standing and {Balance.MinorGold:0} Gold loyalty", 14, Ui.Warn, wrap: true)); }
        var amount = box.Add(new Amount(start, max)); var go = block.Add(new OrderRow(Game, Give));
        amount.Changed += Show; Show(start);

        // While the attack is not sure to succeed, the next column is suggested at once, under the same button.
        void Give() { var send = Sent(amount.Value); march = null; rain = false; foreach (var o in send) Game.Give(o); if (to == region && attack) { Suggest(); Rebuild(); } }
        void Show(int n)
        {
            var o = Make(n); var send = Sent(n); string? no = send.Select(Game.Why).FirstOrDefault(x => x != null); var cost = send.Select(x => Balance.PriceOf(V.Me, x)).Aggregate((x, y) => new(x.Command + y.Command, x.Credits + y.Credits, x.Helium + y.Helium, x.Influence + y.Influence)); var e = attack ? Estimate(o) : null; string home = free == n ? "nobody stays" : free - n == 1 ? "1 stays" : $"{free - n} stay";
            odds.Text = e is { } x ? $"{x.Chance * 100:0}%" : "?"; odds.AddThemeColorOverride("font_color", e is { } y ? Tone(y.Chance) : Ui.Dim);
            why.Visible = e != null; why.Ledger = () => Weigh(o);
            double least = attack ? Chance(o, Help(to)) ?? 0 : 0; worst.Text = $"{least * 100:0}%"; worst.AddThemeColorOverride("font_color", Tone(least));
            first.Text = e is not { } z ? "Odds unknown" : z.Chance < .5 && help ? "Not enough alone" : z.Chance >= .8 && least < .8 ? "Good if no help comes" : Word(z.Chance);
            second.Text = e is not { } w ? "Informants can count the garrison." : w.Chance < .5 && help ? more ? $"Send the others too for {all * 100:0}%." : $"Choose “Together” for {all * 100:0}%." : Coming(to).Count > 0 ? "together with what you have ordered" : send.Count > 1 ? "with every column at once" : ""; second.Visible = second.Text != ""; if (sheet != null) Fill(sheet, to, [.. Coming(to), .. send]);
            // An attack that will probably fail does not get the metal of the House.
            go.Set(kind == OrderKind.IronRain ? "rain" : attack ? "attack" : "march", Said(kind, from, to, n, send.Count), $"{GameScreen.Upper(home)}{(from == Everyone ? " behind" : $" {Lore.Where(from)}")}", cost, no, !attack ? "They arrive this turn, before any battle there." : $"Columns sent to the same province fight together. The odds count those already ordered, the garrison as it stands now, and what everyone knows about a rival's commander and reforms. Rivals give their orders at the same moment as you.\nA failed attack costs {Balance.Shame(V.Me.Id, Balance.DefeatShame):0.#} standing and {Balance.DefeatGray:0} Gray loyalty."
                + (kind == OrderKind.IronRain ? "\nAfterwards the fleet needs several turns to refit." : ""), kind == OrderKind.IronRain ? OrderRow.Kind.Danger : e?.Chance < .5 && !more ? OrderRow.Kind.Calm : OrderRow.Kind.Lead, warn: free == n, tall: true);
        }
    }
    /// <summary>What the button does, in one whole sentence: how many legions, from where, and to where.</summary>
    string Said(OrderKind kind, int from, int to, int n, int columns)
    {
        string who = Peril.Legions(n), start = from == Everyone ? columns == 1 ? "next door" : $"{columns} provinces" : Lore.InText(from), end = Lore.InText(to);
        return kind == OrderKind.IronRain ? $"Launch {who} from {start} onto {end}" : V.IsMine(to) ? $"Move {who} from {start} to {end}" : $"Attack {end} with {who} from {start}";
    }

    // ------------------------------------------------------------ the whole attack at a glance

    /// <summary>The columns that are already ordered against a province.</summary>
    List<Order> Coming(int to) => [.. Game.Orders.Where(o => o.Kind is OrderKind.March or OrderKind.IronRain && o.Region == to)];
    static GridContainer Sheet() { var g = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Pass }; g.AddThemeConstantOverride("h_separation", 10); g.AddThemeConstantOverride("v_separation", 0); return g; }
    /// <summary>Everything about one attack, over all of its columns: who goes, who stands against them, what it will probably cost in legions, and what it costs in orders.</summary>
    void Fill(GridContainer sheet, int to, List<Order> all)
    {
        sheet.Clear(); if (all.Count == 0) return; var t = V.Regions[to]; int n = all.Sum(o => o.Amount); void Line(string name, string text) { sheet.Add(Kit.Label(name, 14, Ui.Dim, Ui.Cond)).Min(52).SizeFlagsVertical = SizeFlags.ShrinkBegin; sheet.Add(Kit.Label(text, 14, Ui.Text, wrap: true)).Grow(); }
        Line("Forces", all.Count == 1 ? $"{Peril.Legions(n)} from {Lore.InText(all[0].From)}{(all[0].Kind == OrderKind.IronRain ? ", from the sky" : "")}" : $"{Peril.Legions(n)}: {string.Join(", ", all.OrderByDescending(o => o.Amount).Select(o => $"{o.Amount} from {Lore.InText(o.From)}{(o.Kind == OrderKind.IronRain ? " by Iron Rain" : "")}"))}");
        double mine = all.Sum(o => o.Amount * (o.Kind == OrderKind.IronRain ? Balance.RainBonus : 1)) * Balance.TroopQuality(Soon);
        if (t.Troops is int guard)
        {
            double theirs = Balance.DefensePower(guard, t.Forts, Stand(t)); int won = n - Balance.Survivors(n, Math.Max(mine, theirs), theirs), lost = n - Balance.Returning(n); double chance = Balance.WinChance(mine, theirs);
            Line("Against", $"{Peril.Legions(guard)}{(t.Forts > 0 ? $" and {WindowParts.Count(t.Forts, "fort", "forts")}" : "")}, worth {theirs / Balance.TroopQuality(Soon):0} of yours");
            Line("Losses", chance > .99 ? $"about {won} of {n}" : chance < .01 ? $"about {lost} of {n}, for nothing" : $"about {won} of {n} if you win, {lost} if not");
        }
        else Line("Against", "a garrison that nobody has counted");
        var cost = all.Select(o => Balance.PriceOf(V.Me, o)).Aggregate((x, y) => new(x.Command + y.Command, x.Credits + y.Credits, x.Helium + y.Helium, x.Influence + y.Influence)); int paid = Coming(to).Count; Line("Cost", Kit.CostText(cost).Replace(" helium-3", "\u00a0helium-3") + (all.Count > 1 ? paid > 0 && paid < all.Count ? ", in part ordered" : " in all" : ""));
    }

    /// <summary>With how many legions an attack still leaves one in every province that it would empty. Null when it empties none, or when its odds would get much worse.</summary>
    int? Guarded(int from, int to, int n)
    {
        double? At(int amount) => Chance(new(OrderKind.March) { From = from, Region = to, Amount = amount }, Help(to)); var go = from == Everyone ? Columns(to, n) : [new(OrderKind.March) { From = from, Region = to, Amount = n }];
        int less = n - go.Count(o => o.Amount >= Free(o.From)); return less > 0 && less < n && At(less) is >= .6 and var odds && odds >= At(n) - .2 ? less : null;
    }
    /// <summary>True when all the legions next door can take a province and one still stays in each of theirs.</summary>
    public bool Spares(int to) { int n = Fueled(to); return Columns(to).All(o => o.Amount < Free(o.From)) || Guarded(Everyone, to, n) != null; }

    /// <summary>How many legions can go. Fuel can run out before legions do. When the order is refused for another reason, it is all of them.</summary>
    int Most(OrderKind kind, int from, int to) => Enumerable.Range(1, Free(from)).LastOrDefault(n => Game.Why(new Order(kind) { From = from, Region = to, Amount = n }) == null) is > 0 and var n ? n : Free(from);
    /// <summary>The odds when as many legions as possible go.</summary>
    double? AllIn(int from, int to, OrderKind kind = OrderKind.March) => Free(from) < 1 ? null : Chance(new(kind) { From = from, Region = to, Amount = Most(kind, from, to) });
    /// <summary>The chance to win, and the legions lost at average luck, counted over every column sent there.</summary>
    (double Chance, int Sent, int Won, int Lost)? Estimate(Order o)
    {
        if (Chance(o) is not double chance) return null; var t = V.Regions[o.Region]; var all = Game.Orders.Where(q => q.Kind is OrderKind.March or OrderKind.IronRain && q.Region == o.Region).Append(o).ToList(); int n = all.Sum(q => q.Amount);
        double attack = all.Sum(q => q.Amount * (q.Kind == OrderKind.IronRain ? Balance.RainBonus : 1)) * Balance.TroopQuality(Soon), defense = Balance.DefensePower(t.Troops!.Value, t.Forts, Stand(t));
        return (chance, n, n - Balance.Survivors(n, Math.Max(attack, defense), defense), n - Balance.Returning(n));
    }
    /// <summary>The odds as a sum: what speaks for the attack, and what speaks against it.</summary>
    Control Weigh(Order o)
    {
        var t = V.Regions[o.Region]; var all = Game.Orders.Where(q => q.Kind is OrderKind.March or OrderKind.IronRain && q.Region == o.Region).Append(o).ToList(); double n = all.Sum(q => q.Amount), rain = all.Where(q => q.Kind == OrderKind.IronRain).Sum(q => q.Amount) * (Balance.RainBonus - 1), skill = (n + rain) * (Balance.TroopQuality(Soon) - 1);
        double guard = t.Troops ?? 0, walls = Balance.DefensePower(t.Troops ?? 0, t.Forts, 1) - Balance.DefensePower(t.Troops ?? 0, 0, 1), theirs = Balance.DefensePower(t.Troops ?? 0, t.Forts, Stand(t)), ground = theirs - guard - walls, lead = n + rain + skill - theirs;
        return Hud.Ledger("Attack against defense", [(n, n == 1 ? "for your legion" : $"for your {n:0} legions"), (rain, "for falling from the sky"), (skill, "for your Imperator, your Golds and your Grays"), (-guard, guard == 1 ? "for the legion on guard" : $"for the {guard:0} legions on guard"), (-ground, "for knowing the ground" + (V.Rival(t.Owner) != null ? ", and for their commander" : "")), (-walls, t.Forts == 1 ? "for a fort" : $"for {t.Forts} forts")],
            "", (Math.Abs(lead) < .05 ? "Both sides are equally strong." : lead > 0 ? $"You are stronger by {lead:0.#}." : $"They are stronger by {-lead:0.#}.") + "\nLuck moves each side up or down by as much as 15%.");
    }
    static Color Tone(double chance) => chance >= .8 ? Ui.Good : chance >= .5 ? Ui.Warn : Ui.Bad;
    static string Word(double chance) => chance switch { >= .95 => "Almost certain", >= .8 => "Very likely", >= .6 => "Likely", >= .4 => "Could go either way", >= .1 => "Unlikely", _ => "Hopeless" };

    void Attack(Kind kind)
    {
        if (kind == Kind.Peace) { AtPeace(region); Neighbors(); return; }
        var from = V.Links(region).Where(V.IsMine).OrderByDescending(r => V.Regions[r].Troops).ToList();
        // The last line of the list, like the sum on the page of a register.
        void Sum(VBoxContainer list, string name, int men, double? odds, string tip, bool open = false)
        {
            list.Add(Kit.Rule(Ui.Line)); Control pad; HBoxContainer row; bool lit = open && march == (Everyone, region);
            if (open) { var line = Kit.Row(0); var press = line.Add(new RoadRow(() => { march = lit ? null : (Everyone, region); rain = false; Rebuild(); }, tip, lit, odds, odds is double t ? Tone(t) : Ui.Dim, 32)).Grow(); line.Add(new Control()).Min(Go); (pad, row) = (line, press.Row); row.Add(Kit.Icon("legion", 24)); }
            else { pad = Kit.Pad(RowButton.Air + 34, 0, Across, 0); row = pad.Add(Kit.Row(10)).Min(0, 32); }
            row.Add(Kit.Label(name, 15, Ui.Text, Ui.Semi)).Grow(); End(row, $"{men}", Men, Ui.Text, 18); End(row, odds is double p ? $"{p * 100:0}%" : "?", Luck, odds is double q ? Tone(q) : Ui.Dim, 23); if (lit) RichTip.Etch(row); list.Add(open ? pad : Rich(pad, tip));
        }
        // What is on its way already: how many, with which chance, and what they bring.
        void Sent(VBoxContainer list)
        {
            if (Coming(region) is not { Count: > 0 } sent) return; Sum(list, "As planned", sent.Sum(o => o.Amount), Planning(region), "As planned\nThe odds of the columns that you have already ordered. They fight together.");
            if (march == null) Fill(list.Add(Kit.Pad(RowButton.Air, 4, RowButton.Air, 6)).Add(Sheet()), region, sent);
        }
        if (from.Count > 0)
        {
            // Where the helium-3 ends before the legions do, the odds are those of fewer legions, and nobody would understand them without that word.
            bool dry = from.Any(f => Most(OrderKind.March, f, region) < Free(f)); var list = Group("March from", dry ? Note($"helium-3 for {from.Max(f => Free(f) < 1 ? 0 : Most(OrderKind.March, f, region))}", Ui.Warn) : Note("if all go"), Across, ("Legions", Men), ("Chance", Luck));
            if (V.Rival(Here.Owner) is { } foe && Balance.LastStand(foe.Regions) is > 1 and var grit) { list.Add(Kit.Gap(5)); list.Add(Kit.Label($"Down to {(foe.Regions == 1 ? "one province" : $"{foe.Regions} provinces")}, they fight {(grit - 1) * 100:0}% harder.", 14, Ui.Warn, wrap: true)); list.Add(Kit.Gap(6)); }
            foreach (int f in from) Road(list, f, region, f);
            Sent(list); if (!planned.Any(IsArmy) && from.Count(f => Free(f) > 0) > 1) Sum(list, "Together", Fueled(region), Together(region, 0), "Attack together\nEvery province next door sends its free legions, and they fight as one. Each column costs 1 command.", true);
            if (march != null) Planned();
        }
        else if (Coming(region).Count > 0) Sent(Group("From orbit", null, Across, ("Legions", Men), ("Chance", Luck)));
        else body.Add(Kit.Label("You hold no province next to it.", 15, Ui.Dim, wrap: true));
        Rain(); if (from.Count == 0) Neighbors();
    }

    static string RainBonus => $"{(Balance.RainBonus - 1) * 100:0}%";
    void Rain()
    {
        var bases = V.Mine.Select(r => r.Id).Where(r => Free(r) > 0 && (!Lore.Crosses(r, region) || Lore.Lane(WorldOf(r), WorldOf(region)))).OrderByDescending(Free).ToList(); if (!bases.Contains(rainFrom)) rainFrom = bases.FirstOrDefault(-1);
        // In a long match a small drop is refused, so the question is asked for the smallest one that could be allowed.
        int least = V.Me.LongMatch && rainFrom >= 0 ? Math.Min(Balance.GrandRain, Free(rainFrom)) : 1; var needs = Balance.RainNeeds(V, region, rainFrom < 0 ? 0 : Free(rainFrom)); int lacks = needs.Count(n => !n.Met);
        string? no = rainFrom < 0 ? "None of your free legions can reach it." : Game.Why(new Order(OrderKind.IronRain) { From = rainFrom, Region = region, Amount = least }); bool ready = no == null, open = rain && (ready || lacks > 0);
        // The one order that is allowed to look dangerous. Streaks fall over it, so that it is never taken for the metal of a House.
        var frame = body.Add(new PanelContainer { MouseFilter = MouseFilterEnum.Pass }); frame.AddThemeStyleboxOverride("panel", Kit.Shared($"rain {ready}", () => Ui.Box(ready ? new(Ui.Bad, .07f) : Colors.Transparent, 0, ready ? new(Ui.Bad, .6f) : Ui.Faint))); var streaks = ready ? frame.Add(new Streaks()) : null; var box = frame.Add(Kit.Col(0));
        var b = box.Add(new RowButton(() => { rain = !open; march = null; Rebuild(); }, $"Iron Rain\nLegions fall from orbit in starShells, onto any province of the world where your fleet lies, and fight {RainBonus} better.\nThe fleet then needs several turns to refit." + (ready ? "" : "\n!" + no), height: open && ready ? 38 : 50) { Disabled = !ready && lacks == 0 });
        b.AddThemeStyleboxOverride("normal", new StyleBoxEmpty()); b.AddThemeStyleboxOverride("disabled", new StyleBoxEmpty()); b.Row.Add(Kit.Icon("rain", 24, ready ? Ui.Bad : Ui.Mute)); var text = b.Row.Add(Kit.Col(-1).Quiet()).Grow().Mid();
        if (streaks != null) { b.MouseEntered += () => streaks.Fall(true); b.MouseExited += () => streaks.Fall(false); }
        text.Add(Kit.Label("Iron Rain", 16, ready ? Ui.Text : Ui.Dim, Ui.Semi)); if (!open || !ready) text.Add(Kit.Label(!ready && lacks > 1 ? $"{lacks} things are missing.{(open ? "" : " Click to see them.")}" : no ?? $"Drop and fight {RainBonus} better", 14, Ui.Dim, wrap: true));
        if (ready && !open && AllIn(rainFrom, region, OrderKind.IronRain) is double p) End(b.Row, $"{p * 100:0}%", 0, Tone(p), 23); if (ready || lacks > 0) b.Row.Add(new Chevron { Down = open });
        if (open && !ready)
        {
            // What an Iron Rain on this province needs, and what is still missing.
            shown = frame; var list = box.Add(Kit.Pad(15, 0, 12, 12)).Add(Kit.Col(4));
            foreach (var (met, need, missing) in needs) { var line = list.Add(Kit.Row(14)); var mark = line.Add(Kit.Icon(met ? "check" : "close", 15, met ? Ui.Good : Ui.Bad)); mark.SizeFlagsVertical = SizeFlags.ShrinkBegin; mark.CustomMinimumSize = new(15, 19); line.Add(Kit.Label(met ? need : missing, 14, met ? Ui.Dim : Ui.Text, wrap: true)).Grow(); }
        }
        Fleet(); if (!open || !ready) return;
        shown = frame; var inner = box.Add(Kit.Pad(RowButton.Air, 2, RowButton.Air, 10)).Add(Kit.Col(10)); var flow = inner.Add(Kit.Flow(6));
        foreach (int f in bases.Take(4).Union([rainFrom])) { var chip = flow.Add(new Chip(() => { rainFrom = f; Rebuild(); }, $"Launch from {Lore.InText(f)}\n{WindowParts.Count(Free(f), "legion is", "legions are")} free there.", f == rainFrom)).Row; chip.Add(Kit.Label(Place(f), 15, Ui.Text, Ui.Cond)); chip.Add(Kit.Label($"{Free(f)}", 16, Ui.Dim, Ui.CondSemi)); foreach (var side in new[] { "margin_left", "margin_right" }) chip.GetParent<MarginContainer>().AddThemeConstantOverride(side, 7); if (f == rainFrom) RichTip.Etch(chip); }
        Compose(box, inner, OrderKind.IronRain, rainFrom, region);
    }

    // ------------------------------------------------------------ the land and its people

    VBoxContainer? into;   // the group that the next rows belong to
    /// <param name="done">Nothing is left to order here, so a price would only be in the way.</param>
    OrderRow Act(string icon, string title, string effect, Order o, string tip, bool lead = false, Color? tint = null, bool done = false)
    {
        bool planned = Game.Orders.Contains(o); return Put(new OrderRow(icon, title, effect, Balance.PriceOf(V.Me, o), planned ? null : Game.Why(o), tip, () => { if (planned) Game.Cancel(o); else Game.Give(o); }, Game, planned ? OrderRow.Kind.Planned : done ? OrderRow.Kind.Done : lead ? OrderRow.Kind.Lead : OrderRow.Kind.Plain, tint));
    }
    OrderRow Put(OrderRow r) { if (into is { } g && IsInstanceValid(g) && g.IsInsideTree() && g.GetParent() == Spot && g.GetIndex() == Spot.GetChildCount() - 1) g.Add(r); else (into = Spot.Add(Kit.Col(0))).Add(r); return r; }

    void Build()
    {
        var r = Here; var now = IncomeOf(V.Mine); Income With(RegionView changed) => IncomeOf(V.Mine.Select(x => x.Id == region ? changed : x));
        string Digs(Income then) => $"+{then.Helium - now.Helium:0.#} helium-3" + (then.Credits - now.Credits is > .04 and var x ? $", +{x:0.#} credits" : "") + " each turn";
        double quality = Balance.TroopQuality(V.Me) * Stand(r); int t = r.Troops ?? 0; double Guard(int forts) => Balance.DefensePower(t, forts, quality) / Balance.TroopQuality(V.Me);
        Income dug = With(r with { Mines = r.Mines + 1 }), sold = With(r with { Markets = r.Markets + 1 }); double digs = dug.Helium - now.Helium + dug.Credits - now.Credits, sells = sold.Credits - now.Credits;
        // Walls first where an enemy stands next door and there are none, or else whatever brings more.
        bool edge = r.Forts == 0 && V.Links(region).Any(l => KindOf(l) == Kind.Foe); var best = edge ? Rules.Works.Forts : r.Mines < Balance.MaxWorks && (digs >= sells || r.Markets >= Balance.MaxWorks) ? Rules.Works.Mines : r.Markets < Balance.MaxWorks ? Rules.Works.Markets : Rules.Works.Forts;
        void Works(Works w, string icon, string name, int have, string effect, string tip) => Act(icon, $"{name}  {have} of {Balance.MaxWorks}", effect, new Order(OrderKind.Build) { Region = region, Works = w }, tip, w == best, done: have >= Balance.MaxWorks);
        foreach (var w in new[] { Rules.Works.Mines, Rules.Works.Markets, Rules.Works.Forts }.OrderBy(w => w != best)) switch (w)
        {
            case Rules.Works.Mines: Works(w, "mine", "Mines", r.Mines, Digs(dug), Places.Of(w).Text + "\nOne more mine. It is ready after this turn's battles and digs at once."); break;
            case Rules.Works.Markets: Works(w, "market", "Markets", r.Markets, $"+{sells:0.#} credits each turn", Places.Of(w).Text + "\nOne more market. It is ready after this turn's battles and earns at once."); break;
            default: Works(w, "fort", "Forts", r.Forts, $"Defense {Guard(r.Forts + 1):0.#}, up from {Guard(r.Forts):0.#}", Places.Of(w).Text + "\nDefense says how many of your legions in the open the garrison is worth. A new fort is ready after this turn's battles."); break;
        }
    }

    void People()
    {
        double? x = Here.Rising; bool quiet = x < Balance.CrackdownFrom, strike = V.Me.Strikes(region); string works = $"Rising −{Balance.CrackdownPower(V.Me):0}, Red fear +{Balance.CrackdownFear:0}, loyalty −{Balance.CrackdownHurt:0}";
        // What helps most stands first: to know, to feed, or to break it before it is too late.
        int best = strike ? 1 : x == null ? 0 : x >= Balance.UprisingFrom ? 2 : x >= Balance.CrackdownFrom ? 1 : -1;
        foreach (int i in new[] { 0, 1, 2 }.OrderBy(i => i != best)) if (i == 0) Informants(best == 0);
            else if (i == 1) Act("relief", "Relief", $"Rising −{Balance.ReliefPower:0}, Red loyalty +{Balance.ReliefLoyalty:0}{(strike ? "\nThe strike ends" : "")}", new Order(OrderKind.Relief) { Region = region }, "Food, medicine and rest for the people who need it most.", best == 1);
            else Act("crackdown", "Crackdown", quiet ? "Too quiet here. It would backfire." : x == null ? $"Backfires below {Balance.CrackdownFrom:0}% Rising" : works, new Order(OrderKind.Crackdown) { Region = region },
                $"If the Rising here is at {Balance.CrackdownFrom:0}% or more: {works}.\nIf it is lower, you punish the innocent: Rising +{Balance.CrackdownBackfire:0}, Red fear +{Balance.CrackdownFear:0}, loyalty −{Balance.BackfireHurt:0}.", best == 2, quiet ? Ui.Bad : null);
        Truth(); Drive();
    }
    void Informants(bool lead = false)
    {
        int until = V.Me.Watched[region]; Act("informants", "Informants", until >= V.Turn ? $"They report from here until turn {until}" : "Count legions and find the Rising", new Order(OrderKind.Informants) { Region = region }, $"They show the Rising and the garrison here for {Balance.InformantTurns(V.Me)} turns, and next door for {Balance.InformantTurns(V.Me) - 2}.", lead);
    }

    // ------------------------------------------------------------ dealing with the owner

    /// <summary>Names one after another, with "and" before the last one.</summary>
    static string Listed(List<string> all) => all.Count < 2 ? string.Concat(all) : $"{string.Join(", ", all.SkipLast(1))} and {all[^1]}";
    void Talk(Kind kind)
    {
        if (kind == Kind.Minor)
        {
            var c = Talks.Court(V, region); var visit = new Order(OrderKind.Court) { Region = region }; string troops = Here.Troops is int t0 ? Peril.Legions(t0) : "its garrison", late = c.Joins > V.Turns ? " That is after the match." : "";
            var talks = Group("Your courtship", Note($"{Math.Floor(c.Trust):0} of {Balance.CourtGoal:0} trust")); talks.Add(Kit.Pad(RowButton.Air, 7, RowButton.Air, 9)).Add(Kit.Label(!V.Borders(region) ? $"You can court them once you hold a province next to theirs. {(c.Visits <= 1 ? "Then one visit is enough" : $"Each visit adds {c.Gain:0} trust, so {c.Visits} of them win them over")}, and {Lore.InText(region)} joins you with {troops} and without a fight." : c.Visits <= 1 ? $"One visit is enough. If you court them now, {Lore.InText(region)} joins you when this turn ends, with {troops} and without a fight." : $"Each visit adds {c.Gain:0} trust, one each turn. With a visit every turn, {Lore.InText(region)} joins you when turn {c.Joins} ends, with {troops} and without a fight.{late}", 15, Ui.Text, wrap: true));
            if (c.Rivals.Count > 0) talks.Add(Kit.Pad(RowButton.Air, 0, RowButton.Air, 9)).Add(Kit.Label($"{Listed([.. c.Rivals.Select(r => Game.HouseName(r.Seat))])} can court them too. Every visit of theirs costs you {Balance.CourtRivalry:0} trust, and whoever reaches {Balance.CourtGoal:0} first has them.", 14, Ui.Dim, wrap: true));
            into = talks; Act("court", $"Court {Lore.Holder(region)}", c.Visits <= 1 ? "They join you when this turn ends" : $"Trust +{c.Gain:0}, {Math.Min(Balance.CourtGoal, c.Trust + c.Gain):0} after this visit", visit, $"At {Balance.CourtGoal:0} trust they join you and bring their garrison. Your visit also costs every rival {Balance.CourtRivalry:0} trust here.{(region == Lore.Citadel ? "\nThe Senate then gives you the Dawn Scepter, and your claim is won sooner." : "")}\nHigher standing wins trust faster. Well guarded Houses take longer.", true);
        }
        else if (kind == Kind.Rebels)
        {
            double chance = Balance.ParleyChance(V.Me);
            Act("parley", "Offer terms", $"{chance * 100:0}% that they accept", new Order(OrderKind.Parley) { Region = region }, $"If they accept, the province joins you without a fight. Red loyalty +{Balance.ParleyMood:0}, Gold loyalty −{Balance.ParleyMood:0}.\nThe chance rises with the loyalty of your Reds.", true);
        }
        else
        {
            var r = V.Rival(Here.Owner)!; string name = Game.HouseName(r.Seat); into = Group(name, r.HasCause && r.Relation != Relation.War ? Note("you have a just cause", Ui.Good) : null); into.Add(Kit.Pad(RowButton.Air, 7, RowButton.Air, 9)).Add(Game.Terms(r, 0)); into.Add(Kit.Rule(Ui.Faint));
            if (r.Relation == Relation.War) Act("truce", "Offer a truce", Game.Truce(r).Effect, new Order(OrderKind.OfferTruce) { House = r.Seat }, Game.Truce(r).Tip, !Game.Asked(r)); else War(r);
            foreach (int terms in new[] { Balance.ToAYield, Balance.ToTheDeath }) if (Odds.Duel(V, r, terms) is { } duel) Act("duel", Odds.DuelName(terms), duel.Effect, DuelDialog.For(Game, r, terms), duel.Tip);
            DuelDialog.Button(into!, Game, r, () => { Game.CloseModal(); Game.Refresh(); }); if (into!.GetChild(-1) is Button plan and not OrderRow) Plain(plan);
            if (Game.Pledge(r) is ActionRow pledge) Put(OrderRow.From(pledge, Game));
            Plain(into!.Add(Kit.Button($"More about {name}", () => Game.Open(new RivalsWindow()), look: Look.Ghost, icon: "rivals")));
        }
        if (kind != Kind.Rebels || Here.Troops == null) Informants(); Truth();
        Neighbors();
    }
    /// <summary>A button that leads somewhere else, set into the columns of the rows above it. An arrow tells it from an order.</summary>
    static void Plain(Button b)
    {
        b.Alignment = HorizontalAlignment.Left; b.CustomMinimumSize = new(0, 40); b.AddThemeConstantOverride("h_separation", 13); b.AddThemeConstantOverride("icon_max_width", 20); b.AddThemeFontSizeOverride("font_size", 16);
        foreach (var c in new[] { "font_color", "icon_normal_color", "font_focus_color", "icon_focus_color" }) b.AddThemeColorOverride(c, Ui.Text); var arrow = b.Add(new Chevron()); arrow.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight, LayoutPresetMode.Minsize, RowButton.Air);
        foreach (var s in Kit.States) b.AddThemeStyleboxOverride(s, Kit.Shared($"plain {s}", () => { var x = RowButton.Line(new(1, 1, 1, s switch { "hover" => .08f, "pressed" => .14f, _ => 0 }), Ui.Faint); x.ContentMarginLeft = RowButton.Air + 2; return x; }));
    }
    void AtPeace(int r) { body.Add(Kit.Label("You can only attack a House you are at war with.", 15, Ui.Dim, wrap: true)); into = null; War(V.Rival(V.Regions[r].Owner)!); }
    void War(RivalView r)
    {
        if (r.Relation == Relation.Truce) { if (Game.Break(r) is ActionRow row) Put(OrderRow.From(row, Game)); return; }
        Act("war", "Declare war", r.HasCause ? "You have a just cause" : $"No just cause: standing −{Balance.Shame(V.Me.Id, Balance.WarShame):0}, Golds −{Balance.WarGold:0}", new Order(OrderKind.DeclareWar) { House = r.Seat }, $"War with {Game.HouseName(r.Seat)}. You can attack on the same turn." + (r.HasCause ? "\nNobody will blame you, and it costs no influence." : "\nWithout a just cause, people will blame you for it."), r.HasCause);
    }

    void Neighbors()
    {
        var g = Group("Neighbors"); g.Add(Kit.Gap(10)); var flow = g.Add(Kit.Flow(6));
        foreach (int l in V.Links(region))
        {
            bool lane = Lore.Crosses(region, l); var chip = flow.Add(new Chip(() => Game.Select(l, true), $"{Place(l)}\n{Game.OwnerName(l)}. {(lane ? $"A fleet lane to {Lore.Of(WorldOf(l)).InText}." : "A road on the same world.")}")).Row;
            chip.Add(OwnerBadge(V.Regions[l].Owner, 18, l)); chip.Add(Kit.Label(Place(l), 14, Ui.Text, Ui.Medium)); if (lane) chip.Add(Kit.Icon("lane", 15)); else chip.Add(new Chevron());
        }
    }
}
