using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What the staff can say about an attack on a province of the player, in the words of the panels. The numbers come from Threats.</summary>
public static class Peril
{
    /// <summary>The House as it will be when the battles of this turn begin.</summary>
    public static House Soon(GameScreen g) => Hud.Ahead(g.V, g.Orders.Where(o => o.Key != "obsidians")).Me;
    /// <summary>Legions that will stand in a province when the battles begin: those that stay, and those that march in from next door. New ones are ready only afterwards, so they count from the next turn on.</summary>
    public static int Garrison(GameScreen g, int region, bool later = false) => Checker.Free(g.V, g.Orders, region) + g.Orders.Where(o => o.Region == region && (o.Kind == OrderKind.March || later && o.Kind == OrderKind.Recruit)).Sum(o => o.Amount);
    /// <summary>Forts that will stand there: those of today, and later also the new ones.</summary>
    public static int Forts(GameScreen g, int region, bool later = false) => Math.Min(Balance.MaxWorks, g.V.Regions[region].Forts + (later ? g.Orders.Count(o => o.Kind == OrderKind.Build && o.Region == region && o.Works == Works.Forts) : 0));
    /// <summary>Everybody who could come for a province this turn. With claim it looks at the turn after a claim that is made now, when new legions and forts are ready.</summary>
    public static (List<Danger> All, int Troops, double Land, double Fall) To(GameScreen g, int region, bool claim = false)
    {
        var v = g.V; int troops = Garrison(g, region, claim); var r = v.Regions[region] with { Forts = Forts(g, region, claim) };
        var me = Soon(g); var all = Threats.To(v, r, troops, me, claim); var open = all.Where(d => d.Open).ToList(); return (all, troops, Threats.Together(v, r, troops, me, open, false), Threats.Together(v, r, troops, me, open, true));
    }
    public static string Legions(int n) => WindowParts.Count(n, "legion", "legions");
    static string Guess(RainThreat r) => r.Known ? $"{r.Legions}" : $"about {r.Legions}";

    /// <summary>One rival and one province in one line: who can come, and how likely the province falls then.</summary>
    public static string Line(GameScreen g, Danger d) => d.Near == 0 ? $"{g.HouseName(d.Foe.Seat)}: an Iron Rain, {Guess(d.Rain!)} legions" : $"{g.HouseName(d.Foe.Seat)}: {Legions(d.Near)} next door" + (d.Rain != null ? ", and an Iron Rain" : "");
    /// <summary>Where the numbers come from, what is only a guess, and why an Iron Rain can or cannot fall. With claim it speaks about the turn after a claim that is made now.</summary>
    public static string Why(GameScreen g, Danger d, int region, int troops, bool claim = false)
    {
        int forts = Forts(g, region, claim); string place = GameScreen.Place(region), who = g.HouseName(d.Foe.Seat); var text = new List<string> { $"{who} against {place}" };
        if (d.Near > 0) text.Add($"Next door stand {Legions(d.Near)}. If all of them come, {place} falls with a chance of {WindowParts.Percent(d.Chance)}. {Legions(troops)}{(forts > 0 ? $" and {WindowParts.Count(forts, "fort", "forts")}" : "")} hold it.");
        if (d.Rain is { } rain) text.Add($"Iron Rain: possible. Their fleet {(claim ? "will be" : "lies")} ready, and {Guess(rain)} legions could fall from {Lore.InText(rain.From)}{(rain.Known ? "" : ". Nobody has seen that garrison, so the number is a guess")}. Then the chance is {WindowParts.Percent(d.RainChance)}. It would burn {rain.Fuel:0} helium-3, and nobody can see how much they have.");
        else text.Add($"Iron Rain: not {(claim ? "yet" : "this turn")}. " + d.Sky);
        if (!d.Open) text.Add($"You are at peace. They would have to declare war first, but that can happen on the same turn as the attack.");
        text.Add("The mood of their Colors stays secret. If it is bad, they fight worse than this."); return string.Join('\n', text);
    }
    /// <summary>The same for all of them together, for the tooltip of a province.</summary>
    public static string All(GameScreen g, List<Danger> all, int region, int troops, double fall, bool claim = false)
    {
        var open = all.Where(d => d.Open).ToList(); string place = GameScreen.Place(region);
        return $"The danger to {place}\n{Legions(troops)} and {WindowParts.Count(Forts(g, region, claim), "fort", "forts")} " + (claim ? $"will hold it on turn {g.V.Turn + 1}, with what you have ordered now.\n" : "hold it when the battles of this turn begin. Legions and forts ordered now are ready only afterwards.\n")
            + string.Join('\n', all.Take(4).Select(d => $"{Line(g, d)}: {(d.Near == 0 ? WindowParts.Percent(d.RainChance) : WindowParts.Percent(d.Chance) + (d.Rain != null ? $", with the Rain {WindowParts.Percent(d.RainChance)}" : ""))}{(d.Open ? "" : ", if they declare war")}"))
            + (open.Count > 1 ? $"\nIf they all come on the same turn: {WindowParts.Percent(fall)}." : "") + "\nThese are the chances that it falls if everybody next door comes. Nobody sends everybody every time.";
    }
    public static Color Tone(double falls) => falls >= .5 ? Ui.Bad : falls >= .2 ? Ui.Warn : Ui.Good;
}

/// <summary>
/// Everything about the player's claim to the seat, before it is made and while it stands: what it asks for, which turns count, what each rival will do about it, and where it can break.
/// </summary>
public sealed class ClaimWindow : GameWindow
{
    PlayerView V => Game.V;
    /// <summary>Five rivals need so much room that they stand closer together, and that one weak province fewer is listed.</summary>
    bool Crowded => V.Rivals.Count(r => r.Alive) > 4;
    public override string Title => V.Me.Claiming ? "Your claim" : "Plan your claim";
    public override string Icon => "claim";
    public override Vector2 Size => new(1400, 860);
    Order? Planned => Game.Orders.Find(o => o.Kind == OrderKind.PressClaim);

    public override void Build(Container body)
    {
        var sides = body.Add(Kit.Row(28)); var left = sides.Add(Kit.Col(15)).Min(540); sides.Add(new ColorRect { Color = Ui.Faint }.Quiet()).Min(1); var right = sides.Add(Kit.Col(16)).Grow();
        Needs(left); Turns(left); Breaks(left); if (!V.Me.Claiming) Decide(left); if (Game.Claim() is { } said) left.Add(new CounselLine(Game, said)); Rivals(right); Weak(right);
    }
    static void Say(Container to, string text, Color? tint = null) => to.Add(Kit.Label(text, 15, tint ?? Ui.Dim, wrap: true));

    /// <summary>What the claim needs on the day it is made, and what it needs on every day after that.</summary>
    void Needs(VBoxContainer col)
    {
        bool on = V.Me.Claiming; col.Add(Kit.Heading(on ? "What you must keep" : "What it needs")); var list = col.Add(Kit.Col(6));
        foreach (var (met, need, lasting) in ClaimPlan.Needs(V).Where(n => !on || n.Lasting))
        {
            var row = list.Add(Kit.Row(9)); row.Add(HudGoal.Mark(met)); row.Add(Kit.Label(need, 16, met ? Ui.Text : Ui.Warn, Ui.Medium)).Grow(); if (!on) row.Add(Kit.Label(lasting ? "until you win" : "to begin", 14, lasting ? Ui.Text : Ui.Dim, Ui.Cond));
        }
        var price = Balance.PriceOf(V.Me, new Order(OrderKind.PressClaim));
        if (!on) { var row = list.Add(Kit.Row(9)); row.Add(HudGoal.Mark(Checker.Left(V, Game.Orders.Where(o => o.Kind != OrderKind.PressClaim)).Influence + 1e-6 >= price.Influence)); row.Add(Kit.Label($"{Kit.CostText(price)}", 16, Ui.Text, Ui.Medium)).Grow(); row.Add(Kit.Label("to begin", 14, Ui.Dim, Ui.Cond)); }
        // Low standing does not break a claim by itself. But the Praetorians look at it, and they can give the Citadel away.
        string guard = V.Throne == Lore.Citadel ? $" But keep {Balance.GuardPatience(V.Scepter == V.Seat):0} standing: below that the Praetorians may open the gates to a House with {Balance.GuardLead:0} more." : "";
        Say(list, on ? guard == "" ? "Standing and the mood of your Golds no longer matter for the claim." : "The mood of your Golds no longer matters for the claim." + guard : $"After the day of the claim only {Lore.InText(V.Throne)} and the number of provinces count. " + (guard == "" ? "Standing may fall and Golds may sulk." : "Golds may sulk." + guard));
    }
    /// <summary>One plate for each turn, so that nobody has to work out which ones count.</summary>
    void Turns(VBoxContainer col)
    {
        var (first, last) = ClaimPlan.Span(V); bool on = V.Me.Claiming, late = ClaimPlan.TooLate(V); int hold = V.ClaimHold; int begin = on ? first - V.Me.ClaimTurns : first; col.Add(Kit.Heading("How long you must hold")); var row = col.Add(Kit.Row(5));
        void Plate(int turn, string under, Color line, Color ink, bool now = false)
        {
            var p = row.Add(new PanelContainer()).Grow(); var s = Ui.Box(now ? Ui.Silver : new Color(1, 1, 1, .04f), 0, line); s.ContentMarginTop = 5; s.ContentMarginBottom = 6; p.AddThemeStyleboxOverride("panel", s); var c = p.Add(Kit.Col(-2)); var tint = now ? Ui.Onyx : ink;
            c.Add(Kit.Label($"{turn}", 21, tint, Ui.CondBold).Centred()); c.Add(Kit.Label(under, 13, now ? Ui.Onyx : Ui.Dim, Ui.Cond).Centred());
        }
        if (!on) Plate(V.Turn, "you claim", Ui.Faint, Ui.Dim, true);
        for (int i = 0; i < hold; i++) { int t = begin + i; bool past = t < V.Turn; Plate(t, past ? "held" : t == last ? "you win" : $"{i + 1} of {hold}", t > V.Turns ? Ui.Bad : past ? Ui.Good : Ui.Line, t > V.Turns ? Ui.Bad : past ? Ui.Good : Ui.Text, on && t == V.Turn); }
        if (late) Say(col, $"Too late: the match ends after turn {V.Turns}, before this claim could be won. It would only turn everybody against you. Work on what the Senate counts instead.", Ui.Bad);
        else Say(col, on ? $"Hold on through the battles of {(first == last ? $"turn {last}" : $"turns {first} to {last}")}. The seat is yours when turn {last} ends." : $"The turn of the claim does not count. Your rivals answer on turn {first}, and you must hold on through the battles of {hold} turns. The seat is yours when turn {last} ends.");
        if (V.Scepter == V.Seat) Say(col, "The Dawn Scepter already makes this shorter.", Ui.Accent);
    }
    void Breaks(VBoxContainer col)
    {
        int spare = ClaimPlan.Spare(V); col.Add(Kit.Heading("What breaks it"));
        Say(col, $"At the end of any turn without {Lore.InText(V.Throne)}, or with fewer than {V.ClaimRegions} provinces, the claim collapses. {(spare < 0 ? "" : spare == 0 ? "You have no province to spare." : $"You can lose {WindowParts.Count(spare, "province", "provinces")}.")}", spare == 0 ? Ui.Warn : null);
        double Fall(int held) => Balance.Shame(V.Me.Id, Balance.ClaimFall(held)); int stood = V.Me.Claiming ? Math.Max(0, V.Me.ClaimTurns) : 0;
        Say(col, (V.Me.Claiming ? $"If it collapses now, you lose {Fall(stood):0} standing." + (Fall(stood + 1) < Fall(stood) ? $" One more turn makes that {Fall(stood + 1):0}." : "") : $"If it collapses at once, you lose {Fall(0):0} standing. Each turn that you have held on makes that {Fall(0) - Fall(1):0} less, down to {Fall(99):0}.") + $" Every Color fears you {Balance.LossFear:0} less. You can claim again as soon as you meet the terms.");
        if (Balance.GuardOf(V) is { } guard && guard.Master == V.Seat && guard.Heir >= 0) Say(col, $"The Praetorians look to {Game.HouseName(guard.Heir)}. While a claim stands, they may open the gates. Raise your standing first.", Ui.Bad);
    }

    /// <summary>What each rival can bring, and what they will probably do.</summary>
    void Rivals(VBoxContainer col)
    {
        bool on = V.Me.Claiming; col.Add(Kit.Heading(on ? "Who stands against you" : "What your rivals will do")); var list = col.Add(Kit.Col(0)); var danger = V.Mine.ToDictionary(r => r.Id, r => Peril.To(Game, r.Id, !on)); bool first = true;
        foreach (var r in V.Rivals.Where(r => r.Alive).OrderByDescending(r => danger.Values.SelectMany(d => d.All).Where(d => d.Foe == r).Select(d => d.Worst).DefaultIfEmpty(0).Max()))
        {
            if (!first) list.Add(Kit.Rule()); first = false; var row = list.Add(Crowded ? Kit.Pad(0, 5, 0, 5) : Kit.Pad(0, 8, 0, 8)).Add(Kit.Row(12)); row.Add(Kit.Badge(r.Id, 40)).SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; var c = row.Add(Kit.Col(2)).Grow(); var head = c.Add(Kit.Row(8)); head.Add(Kit.Label(Lore.Of(r.Id).Name, 17, Ui.Text, Ui.Head)); 
            var (word, tone) = r.Relation switch { Relation.War => ("At war", Ui.Bad), Relation.Truce => (on ? "Truce" : "Truce ends", Ui.Warn), _ => ("At peace", Ui.Dim) }; head.Add(Kit.Label(word, 15, tone, Ui.CondSemi)).Grow();
            var worst = V.Mine.Select(m => (m.Id, D: danger[m.Id].All.Find(d => d.Foe == r))).Where(x => x.D != null).OrderByDescending(x => x.Id == V.Throne).ThenByDescending(x => x.D!.Worst).ToList(); Say(c, ClaimPlan.Reaction(V, r, worst.Count > 0));
            var seat = worst.Find(x => x.Id == V.Throne); var other = worst.Find(x => x.Id != V.Throne);
            foreach (var (id, d) in new[] { seat, other }.Where(x => x.D != null)) { var say = c.Add(new RichBox()).Tip(Peril.Why(Game, d!, id, danger[id].Troops, !on)); var line = say.Add(Kit.Row(8)).Quiet(); line.Add(Kit.Icon(d!.Rain != null ? "rain" : "legion", 16, Peril.Tone(d.Worst))); line.Add(Kit.Label($"{GameScreen.Place(id)}: {Reach(d)}", 15, Ui.Text, wrap: true)).Quiet(); }
            // A fleet one lane away can sail on this turn, and then its Rain falls on the next.
            string when = on ? "this turn" : $"on turn {V.Turn + 1}"; var sail = V.Mine.Select(m => Lore.Regions[m.Id].World).Distinct().Where(w => Threats.Sails(V, r, w)).Select(w => (World?)w).FirstOrDefault();
            if (worst.Count == 0) Say(c, sail is { } w ? $"None of their legions can reach you {when}, unless their fleet sails to {Lore.Of(w).InText} now. Then an Iron Rain can fall there on turn {V.Turn + 1}." : $"None of their legions can reach you {when}.", sail == null ? Ui.Good : Ui.Warn);
        }
        Say(col, on ? "Nobody signs a truce with you now, and your rivals settle their own wars to deal with you." : "No truce can be signed with you while the claim stands, and your rivals settle their own wars to deal with you. Everybody gains a just cause, so declaring war costs them nothing.");
    }
    static string Reach(Danger d) => (d.Near > 0 ? $"{Peril.Legions(d.Near)} next door, {WindowParts.Percent(d.Chance)} to take it" : "nobody next door") + (d.Rain is { } rain && d.Chance < .995 ? $". With an Iron Rain of {(rain.Known ? "" : "about ")}{rain.Legions}: {WindowParts.Percent(d.RainChance)}" : "");

    /// <summary>The seat first, then the provinces that would fall most easily.</summary>
    void Weak(VBoxContainer col)
    {
        if (!V.Mine.Any()) return; bool on = V.Me.Claiming; var part = col.Add(Kit.Col(2)); var top = part.Add(Kit.Row(0)); top.Add(Kit.Label("Where you are weak", 13, Ui.Text, Ui.Head)).Grow(); foreach (var h in new[] { "Garrison", "By land", "With Rain" }) End(top, h, h == "Garrison" ? 140 : 76, Ui.Dim, 14, Ui.Cond); part.Add(Kit.Ticks()); int spare = ClaimPlan.Spare(V);
        foreach (var (id, d) in V.Mine.Select(r => (r.Id, D: Peril.To(Game, r.Id, !on))).OrderByDescending(x => x.Id == V.Throne).ThenByDescending(x => x.D.Land).ThenByDescending(x => x.D.Fall).Where((x, i) => i < (Crowded ? 4 : 5) && (x.Id == V.Throne || x.D.Fall > .02)))
        {
            var row = part.Add(new RowButton(() => { Game.CloseWindow(); Game.Get<SidePanel>().Tend(id, true); }, $"{Peril.All(Game, d.All, id, d.Troops, d.Fall, !on)}\nClick to go there.", height: 36) { Room = 740 }).Flush().Row; row.AddThemeConstantOverride("separation", 0); row.Add(Prospect.Print(id)); row.Add(new Control().Quiet()).Min(10); row.Add(Kit.Label(GameScreen.Place(id), 16, Ui.Text, Ui.Medium)); row.Add(new Control().Quiet()).Min(8); row.Add(Kit.Label(id == V.Throne ? "never to be lost" : spare <= 0 ? "none to spare" : "", 14, id == V.Throne || spare <= 0 ? Ui.Warn : Ui.Dim, Ui.Cond)).Grow();
            int forts = Peril.Forts(Game, id, !on); End(row, $"{Peril.Legions(d.Troops)}{(forts > 0 ? $", {WindowParts.Count(forts, "fort", "forts")}" : "")}", 140, Ui.Dim, 15, Ui.Cond); End(row, WindowParts.Percent(d.Land), 76, Peril.Tone(d.Land), 18, Ui.CondSemi); End(row, WindowParts.Percent(d.Fall), 66, Peril.Tone(d.Fall), 18, Ui.CondSemi);
        }
        Say(part, $"The chance that a province falls {(on ? "this turn" : $"on turn {V.Turn + 1}")} if every rival who can reach it comes with everything. That is the worst case. Each House can let only one Iron Rain fall in a turn, on one province.");
        static void End(Container row, string text, int wide, Color tone, int size, Font font) { var l = row.Add(Kit.Label(text, size, tone, font)).Quiet().Min(wide); l.HorizontalAlignment = HorizontalAlignment.Right; }
    }
    void Decide(VBoxContainer col)
    {
        col.Add(Kit.Rule()); var row = col.Add(Kit.Row(12)); var o = new Order(OrderKind.PressClaim); string? no = Planned == null ? Game.Why(o) : null; row.Add(Kit.Label(Planned != null ? "Your claim goes out when the turn ends." : no ?? "", 15, no != null ? Ui.Warn : Ui.Text, wrap: true)).Grow();
        if (Planned is { } p) { row.Add(Kit.Button("Take it back", () => Game.Cancel(p), icon: "undo")).Min(160, 46); return; }
        row.Add(Kit.Button("Not yet", Game.CloseWindow)).Min(120, 46).Mid(); row.Add(Kit.Button($"Claim {V.Prize}", () => { Game.Give(o); Game.CloseWindow(); }, no, $"Claim {V.Prize}\nThe claim goes out when the turn ends. Until then you can take it back.\nCost: {Kit.CostText(Balance.PriceOf(V.Me, o))}", Look.Primary, "claim")).Min(0, 46).Mid();
    }
}
