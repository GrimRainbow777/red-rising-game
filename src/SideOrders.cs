using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The orders on the province panel: armies, the Iron Rain, buildings, the people, and dealings with whoever holds the province.</summary>
public partial class SidePanel
{
    static readonly Color RainRed = new("26121b");

    /// <summary>
    /// Picks the likeliest start for an attack: the legions the player just looked at, or else the largest force next door.
    /// Once the columns already ordered are nearly sure to win, there is nothing left to suggest.
    /// </summary>
    void Suggest()
    {
        march = null; rain = false; rainFrom = -1; if (region < 0 || KindOf(region) is Kind.Mine or Kind.Peace) return;
        if (planned.Any(IsArmy) && Planning(region, Help(region)) is not < Sure) return;
        var from = V.Links(region).Where(l => V.IsMine(l) && Free(l) > 0).OrderByDescending(l => l == before).ThenByDescending(Free).ToList(); if (from.Count > 0) march = (from[0], region);
    }
    const double Sure = .95;
    /// <summary>Legions that a rival could move in from next door before the attack arrives.</summary>
    int Help(int r) => Balance.Reinforcements(V, V.Regions[r]);
    /// <summary>The House as it will be when the armies meet. Favors, laws, offices and answers of this turn come before the battles.</summary>
    House Soon => Hud.Ahead(V, Game.Orders).Me;
    /// <summary>The odds of one more column, together with those already ordered.</summary>
    double? Chance(Order o, int more = 0) => Balance.Forecast(V, o, Game.Orders, Soon, more);
    /// <summary>The odds of the columns already ordered to attack a province.</summary>
    double? Planning(int r, int more = 0) => Chance(new(OrderKind.March) { Region = r }, more);
    /// <summary>The odds when every free legion next door joins them. Unless told otherwise it expects a rival to send all the help there is.</summary>
    double? Together(int r, int? more = null) => Chance(new(OrderKind.March) { Region = r, Amount = V.Links(r).Where(V.IsMine).Sum(Free) }, more ?? Help(r));
    bool IsArmy(Order o) => o.Kind is OrderKind.March or OrderKind.IronRain && o.Region == region;

    /// <summary>What is already ordered for this province or its owner. A click takes it back. Null when there is nothing.</summary>
    Control? Plans()
    {
        int owner = Here.Owner; var here = planned.Where(o => o.Region == region || o.From == region || owner >= 0 && o.House == owner && o.Kind is OrderKind.DeclareWar or OrderKind.OfferTruce or OrderKind.Hostage or OrderKind.Duel).ToList(); if (here.Count == 0) return null;
        var flow = Kit.Flow(6);
        foreach (var o in here)
        {
            string text = o.Kind switch
            {
                OrderKind.Recruit when o.Key == "" => o.Amount == 1 ? "+1 legion" : $"+{o.Amount} legions", OrderKind.March => o.From == region ? $"{o.Amount} to {Lore.InText(o.Region)}" : $"{o.Amount} from {Lore.InText(o.From)}",
                OrderKind.IronRain => o.From == region ? $"{o.Amount} fall on {Lore.InText(o.Region)}" : $"{o.Amount} from {Lore.InText(o.From)}", OrderKind.Build => $"+1 {GameScreen.One(o.Works)}", _ => Game.NameOf(o),
            };
            var chip = flow.Add(new RowButton(() => Game.Cancel(o), $"{Game.About(o)}\n{(o.Kind is OrderKind.March or OrderKind.IronRain && !V.IsMine(o.Region) && Planning(o.Region) is double p ? $"{p * 100:0}% to win as planned. " : "")}Click to take this order back.", true, 28)).Row;
            chip.Add(Kit.Icon(Game.IconOf(o), 16, Ui.Accent)); chip.Add(Kit.Label(text, 14, Ui.Text, Ui.Medium)); chip.Add(Kit.Label("×", 17, Ui.Dim));
        }
        return flow;
    }

    // ------------------------------------------------------------ armies

    void Army()
    {
        var list = body.Add(Kit.Col(3)); int free = Free(region); list.Add(Kit.Heading("Move or attack", "march")).Add(Kit.Label(free == 0 ? "no legions free" : $"{free} free", 15, Ui.Dim, Ui.Cond));
        foreach (int l in V.Links(region).OrderBy(V.IsMine)) if (V.IsMine(l) && free == 0 && Free(l) > 0) Road(list, l, region, l); else Road(list, region, l, l);
        // The chosen order and the recruiting share one place below the list, so that no row ever moves away from the mouse.
        if (march == null) { Raise(); Obsidians(); } else Planned();
    }
    void Raise()
    {
        Order Make(int n) => new(OrderKind.Recruit) { Region = region, Amount = n };
        if (planned.Any(o => o.Kind == OrderKind.Recruit && o.Region == region && o.Key == "")) return;
        int can = Enumerable.Range(1, Balance.MostRecruits).LastOrDefault(n => Game.Why(Make(n)) == null); body.Add(Kit.Card(out var box, 10));
        var head = box.Add(Kit.Row(8)); head.Add(Kit.Icon("recruit", 20, Ui.Accent)); head.Add(Kit.Label("Raise legions", 16, Ui.Text, Ui.Medium)).Grow(); var cost = head.Add(Kit.Row(0));
        var row = box.Add(Kit.Row(8)); var amount = row.Add(new Amount(Math.Max(1, can), can == 0 ? Balance.MostRecruits : can)).Grow(); var go = row.Add(Kit.Button("", () => Game.Give(Make(amount.Value)))).Min(92);
        amount.Changed += Show; Show(amount.Value); if (can == 0) box.Add(Kit.Label(Game.Why(Make(1))!, 14, Ui.Bad, wrap: true));
        void Show(int n) { var o = Make(n); cost.Clear(); cost.Add(Kit.Cost(Balance.PriceOf(V.Me, o), Game)); go.Text = $"Raise {n}"; Explain(go, "Raise legions\nThey are ready after this turn's battles, and can march next turn.", Game.Why(o)); }
    }

    /// <summary>One road or lane between two provinces. A click on it opens the order, and the arrow goes to the other province.</summary>
    void Road(Container list, int from, int to, int other)
    {
        bool open = march == (from, to) || march == (to, from), attack = !V.IsMine(to); var r = V.Regions[other]; var line = list.Add(Kit.Row(4));
        string about = attack && !V.IsMine(other) ? r.Troops is int t ? $"{t} {(t == 1 ? "legion" : "legions")} and {r.Forts} {(r.Forts == 1 ? "fort" : "forts")}." : "Nobody knows its garrison." : $"{WindowParts.Count(Free(other), "legion is", "legions are")} free there.";
        string verb = attack ? other == to ? "Attack" : "Attack from" : other == to ? "Move to" : "Bring from", lane = Lore.Crosses(from, to) ? $"\nA fleet lane to {Lore.Of(WorldOf(other)).InText}. {Balance.FlightText(V.Me, WorldOf(from), WorldOf(to))}" : "";
        var row = line.Add(new RowButton(() => { march = open ? null : (from, to); rain = false; Rebuild(); }, $"{verb} {Lore.InText(other)}\n{Game.OwnerName(other)}. {about}{lane}", open)).Grow().Row;
        row.Add(OwnerBadge(r.Owner, 20)); row.Add(Kit.Label(Place(other), 15, Ui.Text, Ui.Medium)); if (Lore.Crosses(from, to)) row.Add(Kit.Icon("ship", 15)); row.Add(Kit.Spring());
        row.Add(Kit.Icon("legion", 14)); row.Add(Kit.Label(r.Troops == null ? "?" : $"{(V.IsMine(other) ? Free(other) : r.Troops)}", 16, Ui.Text, Ui.CondSemi)).Min(16);
        bool peace = KindOf(to) == Kind.Peace, truce = V.Rival(r.Owner)?.Relation == Relation.Truce; double? odds = attack && !peace ? AllIn(from, to) : null;
        string word = peace ? truce ? "Truce" : "Peace" : Free(from) < 1 ? "" : !attack ? other == to ? "Move" : "Bring" : odds is double p ? $"{p * 100:0}%" : "?";
        row.Add(Kit.Label(word, 16, odds is double q ? Tone(q) : Ui.Dim, Ui.CondSemi)).Min(40).HorizontalAlignment = HorizontalAlignment.Right;
        line.Add(Visit(other));
    }
    /// <summary>The card for the road that was picked.</summary>
    void Planned()
    {
        var (from, to) = march!.Value; int other = from == region ? to : from; if (KindOf(to) == Kind.Peace) { AtPeace(to); return; }
        body.Add(Kit.Card(out var box, 12, Ui.Accent, gap: 8));
        if (V.IsMine(to)) box.Add(Kit.Choice([(true, "Send there", $"From {Lore.InText(region)} to {Lore.InText(other)}"), (false, "Bring here", $"From {Lore.InText(other)} to {Lore.InText(region)}")], from == region, there => { march = there ? (region, other) : (other, region); Rebuild(); }));
        Compose(box, OrderKind.March, from, to);
    }
    Control Visit(int r) { var b = new RowButton(() => Game.Select(r, true), $"Go to {Lore.InText(r)}", bare: true).Min(22); b.Row.Alignment = BoxContainer.AlignmentMode.Center; b.Row.Add(new Chevron()); return b; }

    /// <summary>The amount, the odds and the button for one attack or move. Moving the slider changes only these few things, so a drag goes on.</summary>
    void Compose(Container box, OrderKind kind, int from, int to)
    {
        Order Make(int n) => new(kind) { From = from, Region = to, Amount = n };
        int free = Free(from); bool attack = !V.IsMine(to); if (free < 1) { box.Add(Kit.Label($"No legions are free {Lore.Where(from)}.", 15, Ui.Dim, wrap: true)); return; }
        // An attack starts with just enough legions to be nearly sure of it.
        double all = attack ? Together(to, 0) ?? 0 : 0; bool help = all >= .6 && AllIn(from, to, kind) < .5; int max = Most(kind, from, to);
        int few = kind == OrderKind.IronRain && V.Me.LongMatch ? Math.Min(max, Balance.GrandRain) : 1, start = attack ? Enumerable.Range(few, max - few + 1).FirstOrDefault(n => Chance(Make(n), Help(to)) >= Sure, max) : Math.Max(1, max - 1);
        // A move says in its own line who stays, and the Iron Rain on its button.
        var title = box.Add(Kit.Row()); title.Visible = attack && kind == OrderKind.March; var stay = Kit.Label("", 15, null, Ui.Cond);
        title.Add(Kit.Label($"{Place(from)} to {Lore.InText(to)}", 15, Ui.Text, Ui.Medium)).Grow().TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; title.Add(stay);
        var amount = box.Add(new Amount(start, max)); if (max < free) box.Add(Kit.Label($"You have helium-3 for {max} of {free} legions.", 14, Ui.Warn, wrap: true));
        var row = box.Add(Kit.Row(10)); var odds = row.Add(Kit.Label("", 27, null, Ui.CondBold)).Min(50); odds.Visible = attack; var words = row.Add(Kit.Col(-2)).Grow().Mid();
        var line = words.Add(Kit.Row()); var first = line.Add(Kit.Label("", 16, Ui.Text, Ui.Medium)).Grow(); var why = line.Add(new Tile(() => { }, " ", 6, 0)).Mid(); why.MouseDefaultCursorShape = CursorShape.Help; why.Body.Add(Kit.Label("Why?", 14, Ui.Accent, Ui.Medium)); var cost = line.Add(Kit.Row(0)); var second = words.Add(Kit.Label("", 14, Ui.Dim, wrap: true));
        // Rivals give their orders at the same moment, so today's garrison is not the whole truth.
        var third = words.Add(Kit.Row(5)); third.Add(Kit.Label(Help(to) == 1 ? "If the legion next door comes to help:" : $"If {Help(to)} legions next door come to help:", 14, Ui.Dim)); var worst = third.Add(Kit.Label("", 16, null, Ui.CondSemi)); third.Visible = attack && Help(to) > 0 && V.Regions[to].Troops != null;
        if (V.Regions[to].Owner == Region.Minor) { var price = box.Add(Kit.Row(7)); price.Add(Kit.Icon("standing", 15, Ui.Warn)); price.Add(Kit.Label($"Force costs {Balance.Shame(V.Me.Id, Balance.MinorShame):0.#} standing and {Balance.MinorGold:0} Gold loyalty", 14, Ui.Warn, wrap: true)); }
        RichButton Send(Look look) => box.Add(Kit.Button("", Give, look: look, icon: kind == OrderKind.IronRain ? "rain" : attack ? "attack" : "march"));
        // An attack that will probably fail does not get the bright button.
        var good = Send(kind == OrderKind.IronRain ? Look.Danger : Look.Primary); var poor = Send(Look.Normal);
        amount.Changed += Show; Show(start);

        // While the attack is not sure to succeed, the next column is suggested at once, under the same button.
        void Give() { var o = Make(amount.Value); march = null; rain = false; Game.Give(o); if (to == region && attack) { Suggest(); Rebuild(); } }
        void Show(int n)
        {
            var o = Make(n); string? no = Game.Why(o); var e = attack ? Estimate(o) : null; string home = free == n ? "nobody stays" : free - n == 1 ? "1 stays" : $"{free - n} stay";
            stay.Text = home; stay.AddThemeColorOverride("font_color", free == n ? Ui.Warn : Ui.Dim); cost.Clear(); cost.Add(Kit.Cost(Balance.PriceOf(V.Me, o), Game));
            odds.Text = e is { } x ? $"{x.Chance * 100:0}%" : "?"; odds.AddThemeColorOverride("font_color", e is { } y ? Tone(y.Chance) : Ui.Dim);
            why.Visible = e != null; why.Ledger = () => Weigh(o);
            double least = attack ? Chance(o, Help(to)) ?? 0 : 0; worst.Text = $"{least * 100:0}%"; worst.AddThemeColorOverride("font_color", Tone(least));
            first.Text = !attack ? $"{n} go, {home}" : e is not { } z ? "Odds unknown" : z.Chance < .5 && help ? "Not enough alone" : z.Chance >= .8 && least < .8 ? "Good if no help comes" : Word(z.Chance);
            second.Text = no ?? (!attack ? "" : e is not { } w ? "Informants can count the garrison." : w.Chance < .5 && help ? $"Send the others next door too for {all * 100:0}%." : w.Chance > .99 ? $"You lose about {w.Won} of {w.Sent}."
                : w.Chance < .01 ? $"You lose about {w.Lost} of {w.Sent}." : $"You lose about {w.Won} if you win, {w.Lost} if you fail.");
            second.Visible = second.Text != ""; second.AddThemeColorOverride("font_color", no != null ? Ui.Bad : Ui.Dim);
            var go = kind != OrderKind.IronRain && e?.Chance < .5 && !help ? poor : good; (good.Visible, poor.Visible) = (go == good, go == poor);
            go.Text = kind == OrderKind.IronRain ? $"Launch {n}, {home}" : attack ? $"Attack with {n}" : $"Move {n}";
            Explain(go, !attack ? "Move legions\nThey arrive this turn, before any battle there." : $"{(kind == OrderKind.IronRain ? "Iron Rain" : "Attack")}\nColumns sent to the same province fight together. The odds count those already ordered, the garrison as it stands now, and what everyone knows about a rival's commander and reforms. Rivals give their orders at the same moment as you.\nA failed attack costs {Balance.Shame(V.Me.Id, Balance.DefeatShame):0.#} standing and {Balance.DefeatGray:0} Gray loyalty."
                + (kind == OrderKind.IronRain ? "\nAfterwards the fleet needs several turns to refit." : ""), no);
        }
    }
    static void Explain(Button b, string tip, string? no) { b.Disabled = no != null; b.TooltipText = no == null ? tip : $"{tip}\n!{no}"; }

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
        var from = V.Links(region).Where(V.IsMine).OrderByDescending(r => V.Regions[r].Troops).ToList(); var list = body.Add(Kit.Col(3));
        if (from.Count > 0)
        {
            var (odds, note) = planned.Any(IsArmy) ? (Planning(region), "as planned") : from.Count(f => Free(f) > 0) > 1 ? (Together(region, 0), "together") : (null, ""); var head = list.Add(Kit.Heading("March from", "attack"));
            head.Add(odds is double p ? Kit.Label($"{p * 100:0}% {note}", 15, Tone(p), Ui.CondSemi) : Kit.Label("odds if all go", 15, Ui.Dim, Ui.Cond));
            if (V.Rival(Here.Owner) is { } foe && Balance.LastStand(foe.Regions) is > 1 and var grit) list.Add(Kit.Label($"Down to {(foe.Regions == 1 ? "one province" : $"{foe.Regions} provinces")}, they fight {(grit - 1) * 100:0}% harder.", 14, Ui.Warn, wrap: true));
            foreach (int f in from) Road(list, f, region, f); if (march != null) Planned();
        }
        else list.Add(Kit.Label("You hold no province next to it.", 15, Ui.Dim, wrap: true));
        Rain(); if (from.Count == 0) Neighbors();
    }

    static string RainBonus => $"{(Balance.RainBonus - 1) * 100:0}%";
    void Rain()
    {
        var bases = V.Mine.Select(r => r.Id).Where(r => Free(r) > 0 && (!Lore.Crosses(r, region) || Lore.Lane(WorldOf(r), WorldOf(region)))).OrderByDescending(Free).ToList(); if (!bases.Contains(rainFrom)) rainFrom = bases.FirstOrDefault(-1);
        // In a long match a small drop is refused, so the question is asked for the smallest one that could be allowed.
        int least = V.Me.LongMatch && rainFrom >= 0 ? Math.Min(Balance.GrandRain, Free(rainFrom)) : 1; var needs = Balance.RainNeeds(V, region, rainFrom < 0 ? 0 : Free(rainFrom)); int lacks = needs.Count(n => !n.Met);
        string? no = rainFrom < 0 ? "None of your free legions can reach it." : Game.Why(new Order(OrderKind.IronRain) { From = rainFrom, Region = region, Amount = least }); bool open = rain && (no == null || lacks > 0);
        body.Add(Kit.Card(out var box, 0, no == null ? Ui.Bad : Ui.Line, RainRed, 0));
        var b = box.Add(new RowButton(() => { rain = !open; march = null; Rebuild(); }, $"Iron Rain\nLegions fall from orbit in starShells, onto any province of the world where your fleet lies, and fight {RainBonus} better.\nThe fleet then needs several turns to refit." + (no == null ? "" : "\n!" + no), height: open ? 38 : 48, bare: true) { Disabled = no != null && lacks == 0 });
        var pad = b.Row.Add(Kit.Pad(10, 5, 12, 5).Quiet()).Grow().Add(Kit.Row(10).Quiet()); pad.Add(Kit.Icon("rain", 26, no == null ? Ui.Bad : Ui.Mute)); var text = pad.Add(Kit.Col(-2).Quiet()).Grow().Mid();
        text.Add(Kit.Label("Iron Rain", 17, no == null ? Ui.Text : Ui.Dim, Ui.Semi)); if (!open) text.Add(Kit.Label(lacks > 1 ? $"{lacks} things are missing. Click to see them." : no ?? $"Drop from orbit and fight {RainBonus} better", 14, Ui.Dim, wrap: true));
        if (no == null && !open && AllIn(rainFrom, region, OrderKind.IronRain) is double p) pad.Add(Kit.Label($"{p * 100:0}%", 16, Tone(p), Ui.CondSemi)); if (no == null || lacks > 0) pad.Add(new Chevron { Down = open });
        if (open && no != null)
        {
            // What an Iron Rain on this province needs, and what is still missing.
            var list = box.Add(Kit.Pad(14, 0, 12, 10)).Add(Kit.Col(3));
            foreach (var (met, need, missing) in needs) { var line = list.Add(Kit.Row(8)); var mark = line.Add(Kit.Icon(met ? "check" : "close", 14, met ? Ui.Good : Ui.Bad)); mark.SizeFlagsVertical = SizeFlags.ShrinkBegin; mark.CustomMinimumSize = new(14, 19); line.Add(Kit.Label(met ? need : missing, 14, met ? Ui.Dim : Ui.Text, wrap: true)).Grow(); }
        }
        Fleet(); if (!open || no != null) return;
        var inner = box.Add(Kit.Pad(12, 0, 12, 10)).Add(Kit.Col(7)); var flow = inner.Add(Kit.Flow(4));
        foreach (int f in bases.Take(4).Union([rainFrom])) { var chip = flow.Add(new RowButton(() => { rainFrom = f; Rebuild(); }, $"Launch from {Lore.InText(f)}\n{WindowParts.Count(Free(f), "legion is", "legions are")} free there.", f == rainFrom, 25)).Row; chip.Add(Kit.Label(Place(f), 14, Ui.Text, Ui.Medium)); chip.Add(Kit.Label($"{Free(f)}", 15, Ui.Dim, Ui.CondSemi)); }
        Compose(inner, OrderKind.IronRain, rainFrom, region);
    }

    /// <summary>Sends the fleet to the world of this province, or one lane closer to it.</summary>
    void Fleet()
    {
        var to = WorldOf(region); if (V.Me.Orbit == to || !V.Worlds.Skip(1).Any() || to == World.Luna && V.HomeFleet) return; var next = Lore.Toward(V.Me.Orbit, to, V.Worlds); string name = Lore.Of(next).InText; var foe = Balance.Guarding(V, next);
        string effect = foe == null ? next == to ? $"From {Lore.Of(V.Me.Orbit).InText}. An Iron Rain can fall there next turn" : $"The next step on the way to {Lore.Of(to).InText}" : $"{Balance.FleetChance(V.Me.Circle, foe.Circle) * 100:0}% to beat the ships of {Game.HouseName(foe.Seat)}";
        Act("ship", $"Send the fleet to {name}", effect, new Order(OrderKind.Fleet) { World = next }, $"An Iron Rain only falls on the world where your fleet lies. Now that is {Lore.Of(V.Me.Orbit).InText}.\nIf the fleet of a House you are at war with lies over {name}, the two will fight, and the better Imperator usually wins. The beaten fleet needs {Balance.RestTurns(V.Pace)} turns to refit.{(Balance.RoadText(V.Me, V.Me.Orbit, next) is { } road ? "\n" + road : "")}");
    }

    // ------------------------------------------------------------ the land and its people

    void Act(string icon, string title, string effect, Order o, string tip) => body.Add(Game.Order(icon, title, effect, o, tip));

    void Build()
    {
        var r = Here; var now = IncomeOf(V.Mine); Income With(RegionView changed) => IncomeOf(V.Mine.Select(x => x.Id == region ? changed : x));
        string Digs(Income then) => $"+{then.Helium - now.Helium:0.#} helium-3" + (then.Credits - now.Credits is > .04 and var x ? $", +{x:0.#} credits" : "") + " each turn";
        void Works(Works w, string icon, string name, int have, string effect, string tip) => Act(icon, $"{name}  {have} of {Balance.MaxWorks}", effect, new Order(OrderKind.Build) { Region = region, Works = w }, tip);
        double quality = Balance.TroopQuality(V.Me) * Stand(r); int t = r.Troops ?? 0; double Guard(int forts) => Balance.DefensePower(t, forts, quality) / Balance.TroopQuality(V.Me);
        Works(Rules.Works.Mines, "mine", "Mines", r.Mines, Digs(With(r with { Mines = r.Mines + 1 })), Places.Of(Rules.Works.Mines).Text + "\nOne more mine. It is ready after this turn's battles and digs at once.");
        Works(Rules.Works.Markets, "market", "Markets", r.Markets, $"+{With(r with { Markets = r.Markets + 1 }).Credits - now.Credits:0.#} credits each turn", Places.Of(Rules.Works.Markets).Text + "\nOne more market. It is ready after this turn's battles and earns at once.");
        Works(Rules.Works.Forts, "fort", "Forts", r.Forts, $"Defense {Guard(r.Forts + 1):0.#}, up from {Guard(r.Forts):0.#}", Places.Of(Rules.Works.Forts).Text + "\nDefense says how many of your legions in the open the garrison is worth. A new fort is ready after this turn's battles.");
    }

    void People()
    {
        Informants();
        Act("relief", "Relief", $"Rising −{Balance.ReliefPower:0}, Red loyalty +{Balance.ReliefLoyalty:0}{(V.Me.Strikes(region) ? ", the strike ends" : "")}", new Order(OrderKind.Relief) { Region = region }, "Food, medicine and rest for the people who need it most.");
        double? x = Here.Rising; bool quiet = x < Balance.CrackdownFrom; string works = $"Rising −{Balance.CrackdownPower(V.Me):0}, Red fear +{Balance.CrackdownFear:0}, loyalty −{Balance.CrackdownHurt:0}";
        body.Add(Game.Order("crackdown", "Crackdown", quiet ? "Too quiet here. It would backfire." : x == null ? $"Works from {Balance.CrackdownFrom:0}% Rising, and backfires below" : works, new Order(OrderKind.Crackdown) { Region = region },
            $"If the Rising here is at {Balance.CrackdownFrom:0}% or more: {works}.\nIf it is lower, you punish the innocent: Rising +{Balance.CrackdownBackfire:0}, Red fear +{Balance.CrackdownFear:0}, loyalty −{Balance.BackfireHurt:0}.", quiet ? Ui.Bad : null)); Truth(); Drive();
    }
    void Informants()
    {
        int until = V.Me.Watched[region]; Act("informants", "Informants", until >= V.Turn ? $"They report from here until turn {until}" : "Count the garrison and find the Rising", new Order(OrderKind.Informants) { Region = region }, $"They show the Rising and the garrison here for {Balance.InformantTurns(V.Me)} turns, and next door for {Balance.InformantTurns(V.Me) - 2}.");
    }

    // ------------------------------------------------------------ dealing with the owner

    void Talk(Kind kind)
    {
        if (kind == Kind.Minor)
        {
            double gain = Balance.CourtGain(V.Me, region); int times = (int)Math.Ceiling(Math.Max(1, Balance.CourtGoal - Here.Favor) / gain);
            Act("court", $"Court {Lore.Holder(region)}", times <= 1 ? "One more visit wins them over" : $"Trust +{gain:0}. It takes about {times} visits", new Order(OrderKind.Court) { Region = region }, $"At {Balance.CourtGoal:0} trust they join you and bring their garrison. Your visit also costs every rival {Balance.CourtRivalry:0} trust here.{(region == Lore.Citadel ? "\nThe Senate then gives you the Dawn Scepter, and your claim is won sooner." : "")}\nHigher standing wins trust faster. Well guarded Houses take longer.");
        }
        else if (kind == Kind.Rebels)
        {
            double chance = Balance.ParleyChance(V.Me);
            Act("parley", "Offer terms", $"{chance * 100:0}% chance that they accept", new Order(OrderKind.Parley) { Region = region }, $"If they accept, the province joins you without a fight. Red loyalty +{Balance.ParleyMood:0}, Gold loyalty −{Balance.ParleyMood:0}.\nThe chance rises with the loyalty of your Reds.");
        }
        else
        {
            var r = V.Rival(Here.Owner)!; string name = Game.HouseName(r.Seat); body.Add(Kit.Heading(name, "rivals"));
            if (r.Relation == Relation.War) Act("parley", "Offer a truce", "They answer next turn", new Order(OrderKind.OfferTruce) { House = r.Seat }, $"If they accept, neither side can attack the other for {Balance.TruceTurns(V.Turns)} turns. If they refuse, the war goes on and nothing else is lost."); else War(r);
            if (Game.Pledge(r) is { } pledge) body.Add(pledge);
            foreach (int terms in new[] { Balance.ToAYield, Balance.ToTheDeath }) if (Odds.Duel(V, r, terms) is { } duel) Act("duel", Odds.DuelName(terms), duel.Effect, new Order(OrderKind.Duel) { House = r.Seat, Choice = terms }, duel.Tip);
            body.Add(Kit.Button($"More about {name}", () => Game.Open(new RivalsWindow()), look: Look.Ghost));
        }
        if (kind != Kind.Rebels || Here.Troops == null) { body.Add(Kit.Heading("Spy", "informants")); Informants(); } Truth();
        Neighbors();
    }
    void AtPeace(int r) { body.Add(Kit.Label("You can only attack a House you are at war with.", 15, Ui.Dim, wrap: true)); War(V.Rival(V.Regions[r].Owner)!); }
    void War(RivalView r) { if (r.Relation == Relation.Truce) body.Add(Game.Break(r)); else Act("war", "Declare war", r.HasCause ? "You have a just cause" : $"No just cause: standing −{Balance.Shame(V.Me.Id, Balance.WarShame):0}, Golds −{Balance.WarGold:0}", new Order(OrderKind.DeclareWar) { House = r.Seat },
        $"War with {Game.HouseName(r.Seat)}. You can attack on the same turn." + (r.HasCause ? "\nNobody will blame you, and it costs no influence." : "\nWithout a just cause, people will blame you for it.")); }

    void Neighbors()
    {
        body.Add(Kit.Heading("Neighbors", "map")); var flow = body.Add(Kit.Flow(6));
        foreach (int l in V.Links(region))
        {
            bool lane = Lore.Crosses(region, l); var chip = flow.Add(new RowButton(() => Game.Select(l, true), $"{Place(l)}\n{Game.OwnerName(l)}. {(lane ? $"A fleet lane to {Lore.Of(WorldOf(l)).InText}." : "A road on the same world.")}", height: 28)).Row;
            chip.Add(OwnerBadge(V.Regions[l].Owner, 16)); chip.Add(Kit.Label(Place(l), 14, Ui.Text, Ui.Medium)); if (lane) chip.Add(Kit.Icon("ship", 14)); else chip.Add(new Chevron());
        }
    }
}

/// <summary>A slider for a number of legions, with minus, plus and quick picks. It reports every change and never rebuilds itself.</summary>
public partial class Amount : HBoxContainer
{
    public event Action<int>? Changed;
    public int Value => (int)slider.Value;
    readonly HSlider slider = new();
    public Amount() { }
    public Amount(int value, int max, bool quick = true)
    {
        AddThemeConstantOverride("separation", 6); var number = Kit.Label("", 20, Ui.Text, Ui.CondBold); number.HorizontalAlignment = HorizontalAlignment.Center;
        slider.MinValue = 1; slider.MaxValue = Math.Max(2, max); slider.Value = value; slider.Editable = max > 1; slider.FocusMode = FocusModeEnum.None; number.Text = $"{value}";
        Step("−", -1); this.Add(number).Min(26); Step("+", 1); this.Add(slider).Grow().Mid().Min(50);
        if (quick && max > 2) Pick("Half", (max + 1) / 2); if (quick && max > 1) Pick("All", max);
        slider.ValueChanged += x => { number.Text = $"{x:0}"; Changed?.Invoke((int)x); };
        void Step(string sign, int by) { var b = Small(sign, () => slider.Value = Math.Clamp(Value + by, 1, max)); b.Min(28); b.AddThemeFontSizeOverride("font_size", 18); }
        void Pick(string name, int n) => Small(name, () => slider.Value = n).AddThemeFontSizeOverride("font_size", 14);
        Button Small(string text, Action press)
        {
            var b = this.Add(Kit.Button(text, press, max > 1 ? null : "Only one is possible.")); b.FocusMode = FocusModeEnum.None;
            foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) { var x = Ui.Box(s switch { "hover" => Ui.Hover, "normal" => Ui.Raised, _ => Ui.Faint }, 0, s == "hover" ? Ui.Accent : Ui.Line, 1, 5); x.ContentMarginLeft = x.ContentMarginRight = 8; x.ContentMarginTop = x.ContentMarginBottom = 2; b.AddThemeStyleboxOverride(s, x); }
            return b;
        }
    }
}
