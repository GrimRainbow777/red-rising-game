using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The orders planned for this turn, each on a silver tag that can be taken back, and the commands that are left for more. The panel grows upward with them.</summary>
public partial class HudOrders : GamePanel
{
    const int Tag = 30, Gap = 6, Rows = 5; ScrollContainer? scroll; int last;

    public override void Refresh()
    {
        int at = IsInstanceValid(scroll) ? scroll!.ScrollVertical : 0; this.Clear(); scroll = null; var v = Game.V; var orders = Game.Orders; GrowVertical = GrowDirection.Begin;
        AddThemeStyleboxOverride("panel", Kit.Shared("orders", () => { var g = Kit.Glass(0); g.ContentMarginLeft = g.ContentMarginRight = 13; g.ContentMarginTop = 9; g.ContentMarginBottom = 12; return g; })); var col = this.Add(Kit.Col(8)); int left = Checker.Left(v, orders).Command;
        var head = col.Add(Kit.Row(12)).Min(0, 24); head.Add(Hud.Label("Orders", 14, Ui.Text, Ui.Head)); var words = v.Over ? null : Commands(head, left); head.Add(Kit.Spring()); var mine = orders.Where(o => o.Kind != OrderKind.Answer).ToList();
        if (mine.Count > 1) { var b = head.Add(Kit.Button("Take all back", () => { Game.Say("ui_sweep", 5); orders.RemoveAll(mine.Contains); Game.Refresh(); }, tip: "Take back every order", look: RedRising.Look.Ghost)); b.FocusMode = FocusModeEnum.None; b.AddThemeFontSizeOverride("font_size", 14); foreach (var state in Kit.States) b.AddThemeStyleboxOverride(state, Kit.Shared("take back " + state, () => { var x = Ui.Box(new Color(1, 1, 1, state switch { "hover" => .1f, "pressed" => .17f, _ => 0 })); x.ContentMarginLeft = x.ContentMarginRight = 7; return x; })); }
        // The row never makes the panel wider: first everything moves a little closer, and then the bars alone say what is counted.
        bool Wide() => head.GetCombinedMinimumSize().X > GameScreen.OrdersWidth - 26; if (Wide()) head.AddThemeConstantOverride("separation", 8); if (Wide() && words != null && left > 0) words.Text = $"{left} of {Balance.Commands(v)} left";
        if (Game.Politico.Here) col = Beside(col);
        if (v.Over || orders.Count == 0) { last = 0; if (v.Over) col.Add(Hud.Label("The match is over. You can still look around.", 16, Ui.Text)).Grow(true, true); else Hint(col); return; }

        scroll = col.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Grow(true, true); var flow = scroll.Add(Kit.Flow(Gap)).Grow();
        foreach (var o in orders) flow.Add(Make(o)); if (mine.Count == 0) Hint(col);
        // As high as the tags need, up to a few rows. After that it scrolls, and shows the newest order.
        var s = scroll; bool more = orders.Count > last; last = orders.Count;
        flow.Resized += () =>
        {
            if (!IsInstanceValid(s)) return; s.CustomMinimumSize = new(0, Math.Min(flow.GetCombinedMinimumSize().Y, Rows * (Tag + Gap) - Gap));
            Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = more ? 9999 : at; }).CallDeferred();
        };
    }
    const int Face = 32;
    /// <summary>The Politico sits beside the orders, with a badge for what is still open. A click asks for counsel. Returns the column for everything else.</summary>
    VBoxContainer Beside(Container col)
    {
        var p = Game.Politico; var open = p.Open.ToList(); var row = col.Add(Kit.Row(10)).Grow(true, true); var t = row.Add(new Tile(p.Council, Adviser.Hint + (open.Count > 0 ? $"\n{string.Join("\n", open.Take(4).Select(a => Adviser.Words(a.Title)))}{(open.Count > 4 ? $"\nand {open.Count - 4} more" : "")}" : ""), 0, 0)); t.SizeFlagsVertical = SizeFlags.ShrinkBegin; t.Body.Add(p.Face(Face));
        if (open.Count > 0) { var n = t.Add(Hud.Count($"{open.Count}", Adviser.Tone(open.Max(a => a.Weight)))); n.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight); n.GrowHorizontal = GrowDirection.Begin; n.Position += new Vector2(5, -5); }
        return row.Add(Kit.Col(8)).Grow(true, true);
    }
    /// <summary>One upright bar for each command, lit while it is left. Resting on it tells where they come from.</summary>
    Label Commands(Container row, int left)
    {
        var v = Game.V; int all = Balance.Commands(v), n = v.Mine.Count(), plain = Balance.Commands(v.Me, false, 0), copper = v.Me.Mood(Caste.Copper).Obedience >= Obedience.Striking ? -1 : 0; bool throne = v.IsMine(v.Throne);
        var t = row.Add(new Tile(() => { }, " ", 6, 0) { Name = "commands", Ledger = () => Hud.Ledger("Commands",
            [(plain - copper, "for every House"), (throne ? 1 : 0, "for holding " + Lore.InText(v.Throne)), (Balance.Commands(v.Me, false, n) - plain, $"for every {Balance.ProvincesPerCommand} provinces"), (copper, "because the Coppers do not work"), (left - all, "used by the orders of this turn")],
            "", "What you can do in one turn. Most orders take one command. Commands you do not use are lost.") }.Explains(Game)).Mid(); var r = t.Body.Min(0, 24).Add(Kit.Row(10)); r.Add(new Bars(all, left, Ui.Accent, new(1, 1, 1, .2f)));
        var words = r.Add(Hud.Label(left == 0 ? "all commands used" : $"{left} of {all} commands left", 15, Ui.Dim)); t.CustomMinimumSize = t.Body.GetCombinedMinimumSize(); return words;   // the tile itself would only tell the row on the next frame
    }

    /// <summary>With nothing planned yet: what is worth a look first. A click goes there.</summary>
    void Hint(Container col)
    {
        if (Game.Guide?.Shows("hint") == false) { col.Add(Hud.Label("What you plan for this turn stands here.", 16, Ui.Dim)).Grow(true, true); return; }
        if (Game.Politico.First is { } best) { Line(col, Game.Politico.Icon(best), Ui.Accent, Adviser.Words(best.Text), Adviser.Words(best.Why), Game.Politico.Way(best) ?? Game.Politico.Council, Game.Politico.Brief(best)); return; }
        var v = Game.V; var worst = Enum.GetValues<Caste>().MinBy(c => v.Me.Mood(c).Hold); var state = v.Me.Mood(worst).Obedience; bool golds = v.Me.Mood(Caste.Gold).Obedience != Obedience.Willing; (string Icon, Color Ink, string Text, string More, Action Go)? hint = null;
        // Slow Golds stand in the way of the claim. The others can wait until they strike.
        void People(Caste c, string how) => hint = (c.ToString().ToLower(), Ui.Of(c), $"Your {c}s {how}.", "Win them back with a favor, or with fear.", () => Game.Get<HudColors>().Show(c));
        // The claim of a rival ends the match, so nothing else comes before it. After it comes a province that is about to be lost, and only then a strike.
        var risk = Game.Get<SidePanel>().Threat(); var home = v.Mine.OrderByDescending(r => r.Troops == 0).ThenByDescending(r => r.Troops).FirstOrDefault(r => Game.Why(new Order(OrderKind.Recruit) { Region = r.Id, Amount = 3 }) == null);
        void Bare(string more) => hint = ("recruit", Ui.Accent, $"Nobody guards {Lore.InText(home!.Id)}.", more, () => Game.Get<SidePanel>().Tend(home.Id, true));
        if (v.Rivals.FirstOrDefault(r => r.Claiming) is { } crown) hint = ("claim", Ui.Ink(crown.Id), $"{Game.HouseName(crown.Seat)} wins in {Math.Max(1, crown.ClaimHold - crown.ClaimTurns)} {(crown.ClaimHold - crown.ClaimTurns > 1 ? "turns" : "turn")}.", $"{(crown.Relation == Relation.War ? "" : "Declare war. ")}Take {Lore.InText(v.Throne)}, or {HudGoal.Many(v, crown)}.", () =>
        {
            // The easier of the two ways is the one to look at.
            var side = Game.Get<SidePanel>(); var open = side.Reach(crown.Relation != Relation.War).Where(x => v.Regions[x.Id].Owner == crown.Seat).Select(x => x.Id).ToList(); side.Aim(open.Count == 0 || open.Contains(v.Throne) ? v.Throne : open[0]);
        });
        else if (risk == null && state >= Obedience.Striking) People(worst, state == Obedience.Striking ? "are on strike" : "defy you");
        else if (risk == null && v.Mine.FirstOrDefault(r => v.Me.Strikes(r.Id)) is { } idle) hint = ("strike", Ui.Warn, $"Nobody works {Lore.Where(idle.Id)}.", "Relief ends a strike at once.", () => Game.Get<SidePanel>().Tend(idle.Id, false));
        else if (risk is { } threat) hint = threat.Foe == v.Seat ? ("uprising", Ui.RebelRed, $"{GameScreen.Place(threat.Id)} may rise up any turn.", "Send relief, or crack down.", () => Game.Get<SidePanel>().Tend(threat.Id, false)) : ("fort", threat.Sky ? Ui.Warn : Ui.Bad, threat.Sky ? $"An Iron Rain could take {Lore.InText(threat.Id)}: {threat.Odds * 100:0}%." : $"{Game.HouseName(threat.Foe)} could take {Lore.InText(threat.Id)}: {threat.Odds * 100:0}%.", "Move legions there. New ones are ready next turn.", () => Game.Get<SidePanel>().Tend(threat.Id, true));
        // Whoever can claim should not be sent off with the legions that have to hold the seat.
        else if (Game.Why(new Order(OrderKind.PressClaim)) == null) hint = ("claim", Ui.Accent, $"You can claim {v.Prize} now.", "Click here to see what it brings.", () => Game.Get<HudGoal>().Open());
        else if (golds && !v.Me.Claiming && v.IsMine(v.Throne) && v.Mine.Count() >= v.ClaimRegions && v.Me.Standing >= Balance.ClaimStanding) hint = ("gold", Ui.Of(Caste.Gold), "Only your Golds keep you from the claim.", "Win them back with a favor, or with fear.", () => Game.Get<HudColors>().Show(Caste.Gold));
        // During a claim an empty province can cost the match, so it comes before anything that sends legions away.
        else if (v.Me.Claiming && home is { Troops: 0 }) Bare("Losing it could end your claim.");
        else if (v.Me.TriumphAt >= 0) hint = ("triumph", Ui.Warn, $"{GameScreen.Place(v.Me.TriumphAt)} waits for your Triumph.", "It would raise your standing.", () => Game.Select(v.Me.TriumphAt, true));
        // Land without a fight comes before land that costs legions.
        else if (Game.Get<SidePanel>().Friend() is { } friend) hint = ("court", Ui.Accent, $"One more visit wins over {Lore.Holder(friend)}.", $"{GameScreen.Upper(Lore.InText(friend))} then joins you with its garrison.", () => Game.Get<SidePanel>().Call(friend));
        // Festus tells everybody to leave a legion in each province, so nothing is proposed here that would need them all.
        else if (Game.Get<SidePanel>().Reach().Where(x => Game.Get<SidePanel>().Spares(x.Id)).ToList() is [var weak, ..]) hint = ("attack", Ui.Accent, $"{GameScreen.Place(weak.Id)} can be taken this turn.", "Click here to see it on the map.", () => Game.Get<SidePanel>().Aim(weak.Id));
        else if (golds) People(Caste.Gold, "are slowing down");
        // More legions would burn what is missing for the attack.
        else if (home is not { Troops: 0 } && Game.Get<SidePanel>().Thirst() is { } dry) hint = ("helium", Ui.Accent, $"With {Math.Ceiling(dry.Helium):0} helium-3 you could take {Lore.InText(dry.Id)}.", $"You have {Math.Floor(Checker.Left(v, Game.Orders).Helium):0}. More comes every turn.", () => Game.Get<SidePanel>().Aim(dry.Id));
        else if (home is { Troops: 0 }) Bare("Raise legions there first.");
        else if (Game.Get<SidePanel>().Reach(true).Where(x => Game.Get<SidePanel>().Spares(x.Id)).ToList() is [var calm, ..]) hint = ("war", Ui.Accent, $"You are strong enough to take {Lore.InText(calm.Id)}.", "Declare war first. You can attack on the same turn.", () => Game.Get<SidePanel>().Aim(calm.Id));
        else if (home != null && Game.Get<SidePanel>().Reach() is [var near, ..]) hint = ("recruit", Ui.Accent, $"With more legions you could take {Lore.InText(near.Id)}.", "One should stay in every province.", () => Game.Get<SidePanel>().Tend(home.Id, true));
        else if (home != null) hint = ("recruit", Ui.Accent, "No attack is safe yet.", "Raise legions first.", () => Game.Get<SidePanel>().Tend(home.Id, true));
        // Whoever cannot pay for three legions often sits on helium-3 without knowing that it is worth something.
        else if (Balance.SellPrice(v.Me) * v.Me.Helium >= 40) hint = ("helium", Ui.Accent, "You are short of credits.", "Luna buys your helium-3. Click here to sell some.", () => Game.Get<HudTop>().Trade());
        if (hint is not { } h) { var plain = col.Add(Kit.Col(-1)).Grow(true, true); plain.Alignment = BoxContainer.AlignmentMode.Center; plain.Add(Hud.Label("Nothing is planned yet.", 15, Ui.Text)); plain.Add(Hud.Label("Pick a province on the map, or a Color on the left.", 14, Ui.Dim)); return; }
        Line(col, h.Icon, h.Ink, h.Text, h.More, h.Go);
    }
    /// <summary>One thing to do, and why. Next to the Politico there is less room, so a long line ends early and stands whole in the tooltip.</summary>
    /// <param name="brief">What to say instead of a reason that is too long.</param>
    void Line(Container col, string icon, Color ink, string text, string more, Action go, string? brief = null)
    {
        bool near = Game.Politico.Here; const int all = GameScreen.OrdersWidth - 26; int room = near ? all - Face - 10 - 16 - 20 - 9 - 12 - 9 : all - 22 - 24 - 24 - 12; var (one, two) = (Hud.Label(text, 15, Ui.Text, Ui.Medium), Hud.Label(more, 14, Ui.Dim)); bool Long(Label l) => l.GetCombinedMinimumSize().X > room; bool cut = Long(one) || Long(two); if (Long(two)) two.Text = brief ?? two.Text;
        var t = col.Add(new Tile(go, cut ? $"{text}\n{more}\nClick to go there." : "Show me", near ? 8 : 11, 2, new Color(1, 1, 1, .055f))); t.SizeFlagsVertical = SizeFlags.ExpandFill; var row = t.Body.Add(Kit.Row(near ? 9 : 12)); row.Add(Kit.Icon(icon, near ? 20 : 24, ink)); var say = row.Add(Kit.Col(-3)).Grow().Mid(); foreach (var l in new[] { one, two }.Where(l => l.Text != "")) say.Add(Long(l) ? Adviser.Trim(l, room) : l); row.Add(new Chevron()).Mid();
    }

    Tile Make(Order o)
    {
        bool answer = o.Kind == OrderKind.Answer; var price = Balance.PriceOf(Game.V.Me, o); int most = GameScreen.OrdersWidth - 26 - 72 - (Game.Politico.Here ? Face + 10 : 0);
        var t = new Tile(() => Look(o), $"{Game.About(o)}\nCost: {Kit.CostText(price)}", 0, 0, Ui.Silver); t.AddThemeStyleboxOverride("hover", Kit.Shared("tag", () => Ui.Box(Colors.White))); var r = t.Body.Min(0, Tag).Add(Kit.Pad(9, 0, 2, 0)).Add(Kit.Row(7)); r.Add(Kit.Icon(Game.IconOf(o), 18, Ui.Onyx));
        var text = r.Add(Hud.Label(Game.Describe(o), 16, Ui.Onyx, Ui.CondSemi)).Mid(); float wide = Ui.CondSemi.GetStringSize(text.Text, fontSize: 16).X; if (wide > most) { text.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; text.Min(most); }
        var x = r.Add(Kit.IconButton("undo", () => { if (answer) { Game.Say("ui_undo", 2); Game.Orders.Remove(o); Game.NextDecision(); } else Game.Cancel(o); }, answer ? "Answer differently" : "Take this order back", Tag - 2)).Mid(); x.FocusMode = FocusModeEnum.None; x.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Enabled;
        x.AddThemeConstantOverride("icon_max_width", 13); x.AddThemeColorOverride("icon_normal_color", new Color(Ui.Onyx, .6f)); foreach (var c in new[] { "icon_hover_color", "icon_pressed_color" }) x.AddThemeColorOverride(c, Ui.Onyx); foreach (var s in new[] { "hover", "pressed" }) x.AddThemeStyleboxOverride(s, Kit.Shared("untag " + s, () => Ui.Box(new Color(0, 0, 0, s == "hover" ? .16f : .3f)))); return t;
    }
    /// <summary>Goes to the place where this order was given.</summary>
    void Look(Order o)
    {
        if (o.Region >= 0) Game.Select(o.Region, true);
        else if (o.Kind is OrderKind.Favor or OrderKind.Intimidate) Game.Get<HudColors>().Show(o.Color);
        else if (o.Kind == OrderKind.SetQuota) Game.Get<HudColors>().Show(Caste.Red);
        else if (o.Kind is OrderKind.Appoint or OrderKind.Reward) Game.Open(new CircleWindow());
        else if (o.Kind is OrderKind.Suborn or OrderKind.Duel or OrderKind.DeclareWar or OrderKind.OfferTruce) Game.Open(new RivalsWindow());
        else if (o.Kind == OrderKind.Screens) Game.Open(new NewsWindow());
        else if (o.Kind == OrderKind.Reform) Game.Open(new ReformsWindow());
    }
}

/// <summary>The one button that moves time forward: a plate in the metal of the House once everything is said. While commands are left it is dark and only framed in that metal.</summary>
public partial class HudEndTurn : GamePanel
{
    public override void Refresh()
    {
        this.Clear(); AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); var v = Game.V; int left = Checker.Left(v, Game.Orders).Command; bool soft = left > 0 && !v.Over, claim = Checker.ClaimProblem(v) == null && !v.Me.Claiming && Game.Orders.All(o => o.Kind != OrderKind.PressClaim); var ink = soft ? Ui.Accent : Ui.Onyx;
        var tip = v.Over ? "Final result\nShows who won, and how every House did." : "End turn\nEvery House carries out its orders at the same time." + (soft ? $"\nYou have {left} {(left == 1 ? "command" : "commands")} left. Commands you do not use are lost." : "") + (claim ? $"\nYou could claim {v.Prize} now." : "") + "\nKey: Enter";
        var t = this.Add(new Tile(() => { if (v.Over) Dialogs.End(Game); else Game.EndTurn(); }, tip, 0, 0)); if (!v.Over && Game.Guide == null) t.Ledger = () => Last(tip);
        foreach (var s in new[] { "normal", "hover", "pressed" }) t.AddThemeStyleboxOverride(s, Kit.Shared($"end {s} {soft}", () => soft ? Ui.Box(s == "hover" ? new("25241f") : s == "pressed" ? Ui.Panel : Ui.Glass, 0, Ui.Accent, 2) : Ui.Box(s == "hover" ? Ui.Accent.Lightened(.25f) : s == "pressed" ? Ui.Accent.Darkened(.15f) : Ui.Accent)));
        t.Draw += () => t.DrawRect(new Rect2(new(5.5f, 5.5f), t.Size - new Vector2(11, 11)), new(ink, soft ? .5f : .6f), false, Ui.Hair);
        // The line of words keeps its place whether there is something to say or not.
        var row = t.Body.Add(Kit.Pad(14, 0, 12, 0)).Add(Kit.Row(10)); row.Add(new Wings { Ink = ink, Lit = ink, Back = Colors.Transparent, Radius = 26, Reach = 27 }.Min(100)).Quiet(); var col = row.Add(Kit.Col(0)).Mid(); col.Add(Hud.Label(v.Over ? "Result" : "End turn", 22, soft ? Ui.Text : ink, Ui.Title));
        col.Add(Hud.Label(v.Over ? "How every House did" : soft ? $"{left} {(left == 1 ? "command" : "commands")} left" : claim ? "You could claim now" : "All commands used", 15, soft ? Ui.Accent : ink, Hud.Tight ? Ui.CondSemi : Ui.Medium));
    }
    /// <summary>What a click on the button does, and below it what the turn will bring as things stand.</summary>
    Control Last(string tip)
    {
        var col = Kit.Col(5); var lines = tip.Split('\n'); foreach (var line in lines.Skip(1)) col.Add(Kit.Label(line, 15, line.StartsWith("Key") ? Ui.Dim : Ui.Text, wrap: true)).Min(372); col.Add(Kit.Gap(4)); col.Add(Hud.Forecast(Game)); return col;
    }
}
