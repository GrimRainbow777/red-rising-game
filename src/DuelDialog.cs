using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>Everything around a duel: the stage on which two champions face each other, and before a challenge the terms, a stance for each round, and whether a beaten enemy may live.</summary>
public static class DuelDialog
{
    /// <summary>Shows the plan for a duel with this House, or the one that is already ordered. Back returns to where the player came from.</summary>
    public static void Show(GameScreen g, RivalView r, Action back)
    {
        var v = g.V; if (v.Me.Holder(Office.Heir) is not { } mine || r.Circle.Serving(Office.Heir) is not { } theirs) return;
        var planned = g.Orders.FirstOrDefault(o => o.Kind == OrderKind.Duel && o.House == r.Seat); var plan = planned ?? new Order(OrderKind.Duel) { House = r.Seat, Choice = Balance.ToAYield };
        g.Say("duel_plan", 8); var tint = Ui.Ink(r.Id); int home = Seat(v, r); var col = g.Dialog(1240); col.Add(new Hum("duel_hum")); ((Control)col.GetParent()).AddThemeStyleboxOverride("panel", Kit.Slab(1)); col.AddThemeConstantOverride("separation", 0);
        Container terms = null!; Label chance = null!, stakes = null!;
        col.Add(Stage(v, r, Scene.Over(home, Scene.Low) with { Wash = new(tint, .5f) }, home, c =>
        {
            c.Add(Kit.Label($"You call out House {Lore.Of(r.Id).Name}", 16, tint.Lightened(.1f), Ui.Medium).Centred()); c.Add(Kit.Label("Three rounds, two razors", 30, Ui.Text, Ui.Title).Centred()); c.Add(Kit.Gap(2)); terms = c.Add(Kit.Col(0)); c.Add(Kit.Gap(2));
            var line = c.Add(Kit.Row(20)); var number = line.Add(Kit.Col(-8)).Mid().Min(108); chance = number.Add(Kit.Label("", 52, null, Ui.CondBold)).Right(); number.Add(Kit.Label("to win", 16, Ui.Dim, Ui.Cond)).Right(); stakes = line.Add(Kit.Label("", 15, new("dcdcda"), wrap: true)).Grow(); stakes.Min(60, 100);
        }));
        var body = col.Add(Kit.Pad(34, 18, 34, 18)).Add(Kit.Col(16)); var picker = body.Add(Kit.Col(0));
        var foot = body.Add(Kit.Row(14)); foot.Add(Kit.Button("Back", back, tip: "Back\nEsc")).Min(90, 44).Mid(); var word = foot.Add(Kit.Row()).Grow(); var cost = foot.Add(Kit.Row(0)).Mid(); var go = foot.Add(Kit.Button("", Send, look: Look.Primary, icon: "duel")).Min(220, 44).Mid(); go.AddThemeFontSizeOverride("font_size", 17);
        var free = g.Orders.Where(o => o != planned).ToList(); Build();
        body.Add(new Keys(k => { if (k == Key.Escape) back(); else return false; return true; }));

        void Build()
        {
            terms.Clear(); terms.Add(Kit.Choice([(Balance.ToAYield, "Until one yields", "Until one yields\nHalf as much is at stake, and nobody dies."), (Balance.ToTheDeath, "To the death", "To the death\nMore is at stake, and only the winner can end it early.")], plan.Choice, t => { plan = plan with { Choice = t }; Build(); }, font: 16));
            picker.Clear(); picker.Add(new StancePicker(mine, theirs, plan.Choice == Balance.ToTheDeath, plan.Stances, plan.Mercy, (s, m) => { plan = plan with { Stances = s, Mercy = m }; Build(); }, tint)); Count();
        }
        void Count()
        {
            double p = Balance.DuelChance(v, r, plan.Stances)!.Value; chance.Text = Percent(p); chance.AddThemeColorOverride("font_color", Tone(p)); var s = Balance.Stakes(plan.Choice); bool spare = plan.Choice == Balance.ToTheDeath && plan.Mercy;
            stakes.Text = $"That is if {FirstName(theirs)} fights as expected. If you win, you gain {s.Fame + (spare ? Balance.MercyFame : 0):0} standing and {s.Influence:0} influence, and your Golds {(spare ? $"lose {Balance.MercyGold:0}" : $"gain {s.Gold:0}")} loyalty. If you lose, it costs you {Balance.Shame(v.Me.Id, s.Shame):0} standing" + (plan.Choice == Balance.ToTheDeath ? $", and probably {FirstName(mine)}." : ".");
            string? no = Checker.Problem(v, free, plan); go.Text = planned == null ? "Throw the glove" : "Change the plan"; go.Disabled = no != null; go.TooltipText = "They answer next turn. Until then they do not know how your champion will fight." + (no == null ? "" : "\n!" + no); cost.Clear(); cost.Add(OrderRow.Bill(Balance.PriceOf(v.Me, plan), g)).Mid(); word.Clear(); if (g.Politico.Before(plan) is { } said) word.Add(new CounselLine(g, said));
        }
        void Send() { if (planned != null) g.Orders.Remove(planned); g.Give(plan); back(); }
    }
    public static Color Tone(double chance) => chance >= .6 ? Ui.Good : chance >= .4 ? Ui.Warn : Ui.Bad;

    // ------------------------------------------------------------ the stage

    const int High = 392, Face = 250;
    /// <summary>The ring from edge to edge: the own champion on the left, the enemy on the right, both looking at each other, their razors crossed above the words in the middle.</summary>
    public static Control Stage(PlayerView v, RivalView r, Scene scene, int region, Action<VBoxContainer> middle)
    {
        var all = new Control { ClipContents = true, MouseFilter = Control.MouseFilterEnum.Pass }.Min(0, High); DecideDialog.Backdrop(all, region, scene, .7f, "circuit");
        // The words need a quiet ground. It runs out towards both champions.
        foreach (bool left in new[] { true, false }) { var s = all.Add(left ? Shade(new(0, 0, 0, .25f), new(0, 0, 0, .78f), false) : Shade(new(0, 0, 0, .78f), new(0, 0, 0, .25f), false)); s.SetAnchorsPreset(Control.LayoutPreset.FullRect); if (left) s.AnchorRight = .5f; else s.AnchorLeft = .5f; }
        var floor = all.Add(new Ring()).Quiet(); floor.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var blades = all.Add(new Razors { Left = Ui.Accent, Right = Ui.Ink(r.Id), Hilt = new(.252f, .375f), Cross = new(.5f, .112f), Long = 1.18f }).Quiet().Fill();
        Fighter(all, v.Me.Holder(Office.Heir), v.Me.Id, true, Temper.Loyal); Fighter(all, r.Circle.Serving(Office.Heir), r.Id, false, Temper.Hostile);
        var col = all.Add(Kit.Col(5)); col.SetAnchorsPreset(Control.LayoutPreset.Center); (col.AnchorTop, col.AnchorBottom) = (0, 1); (col.OffsetLeft, col.OffsetRight, col.OffsetTop, col.OffsetBottom) = (-285, 285, 84, -14); col.Alignment = BoxContainer.AlignmentMode.Center; middle(col);
        var edge = all.Add(new ColorRect { Color = Ui.Line }.Quiet()); edge.SetAnchorsPreset(Control.LayoutPreset.BottomWide); edge.OffsetTop = -1; return all;
    }
    static void Fighter(Control all, Person? p, HouseId h, bool left, Temper mood)
    {
        const int edge = 26; float wide = Face + 2 * Arch.Room; var arch = all.Add(new Arch(Portrait.Of(p, h, Face, mood).Facing(left), Face, tone: Ui.Ink(h))); arch.Named(p?.Name ?? "No champion", bare: p == null); float high = arch.CustomMinimumSize.Y;
        arch.SetAnchorsPreset(left ? Control.LayoutPreset.TopLeft : Control.LayoutPreset.TopRight); (arch.OffsetLeft, arch.OffsetRight) = left ? ((float)edge, edge + wide) : (-edge - wide, -edge); (arch.OffsetTop, arch.OffsetBottom) = (10, 10 + high); arch.Quiet();
        var badge = all.Add(Kit.Badge(h, 78)); badge.SetAnchorsPreset(left ? Control.LayoutPreset.TopLeft : Control.LayoutPreset.TopRight); (badge.OffsetLeft, badge.OffsetRight, badge.OffsetTop, badge.OffsetBottom) = left ? (12, 90, 12, 90) : (-90, -12, 12, 90);
        if (p == null) return; int more = h == HouseId.Bellona ? 1 : 0; string tip = more > 0 ? Lore.Of(h).Strength : "Skill with the razor, and luck, decide a duel.";
        var skill = all.Add(new Notches("blade", p.Blade, more, Ui.Ink(h), $"Blade {p.Blade}{(more > 0 ? $", and {more} more for the House" : "")}\n{tip}", Face + 4)); skill.SetAnchorsPreset(left ? Control.LayoutPreset.TopLeft : Control.LayoutPreset.TopRight);
        float near = edge + Arch.Room - 2; (skill.OffsetLeft, skill.OffsetRight) = left ? (near, near + Face + 4) : (-near - Face - 4, -near); (skill.OffsetTop, skill.OffsetBottom) = (High - 42, High - 14);
    }

    // ------------------------------------------------------------ the way to the plan

    /// <summary>The order that is planned for a duel on these terms, or a plain one. A plan with stances still belongs to the same button.</summary>
    public static Order For(GameScreen g, RivalView r, int terms) => g.Orders.FirstOrDefault(o => o.Kind == OrderKind.Duel && o.House == r.Seat && o.Choice == terms) ?? new(OrderKind.Duel) { House = r.Seat, Choice = terms };
    /// <summary>The way from the two plain orders to the plan. It is left out while no challenge is possible.</summary>
    /// <param name="row">As a row on a hairline like the orders beside it, with a word about what waits behind it.</param>
    public static void Button(Container c, GameScreen g, RivalView r, Action back, bool row = false)
    {
        var planned = g.Orders.FirstOrDefault(o => o.Kind == OrderKind.Duel && o.House == r.Seat); if (planned == null && g.Why(new(OrderKind.Duel) { House = r.Seat }) != null) return; string mine = g.V.Me.Holder(Office.Heir) is { } p ? FirstName(p) : "your Heir", text = planned is { Stances: not "" } ? string.Join(", ", planned.Stances.Select(Duels.Name)) : $"Choose how {mine} fights";
        if (row) { c.Add(new OrderRow("blade", $"Choose how {mine} fights", planned is { Stances: not "" } ? text : "A stance for each of the three rounds, and mercy or death at the end", default, null, "", () => Show(g, r, back), g) { TooltipText = $"Choose how {mine} fights\nIf you leave this alone, your champion decides." }); return; }
        c.Add(Kit.Button(text, () => Show(g, r, back), tip: "Plan the duel\nA stance for each of the three rounds, and mercy or death at the end. If you leave this alone, your champion decides.", icon: "blade")).Min(0, 44).Alignment = HorizontalAlignment.Left;
    }
}

/// <summary>The ring on the floor in which a duel is fought, seen from the side.</summary>
public partial class Ring : Control
{
    public override void _Draw()
    {
        var c = new Vector2(Size.X / 2, Size.Y * 1.10f); DrawSetTransform(c, 0, new(1, .17f)); foreach (var (r, a) in new[] { (Size.X * .36f, .34f), (Size.X * .345f, .16f), (Size.X * .20f, .14f) }) DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 160, new(1, 1, 1, a), 2, true);
        for (int i = 0; i < 90; i++) { var d = Vector2.Right.Rotated(i * Mathf.Tau / 90); DrawLine(d * Size.X * .345f, d * Size.X * .36f, new(1, 1, 1, .3f), 2, true); } DrawSetTransform(Vector2.Zero);
    }
}

/// <summary>
/// The plan of a fight, as a fencing master would note it down: three rounds, in each the way of both blades and what comes of it. The player chooses a stance for each round,
/// or leaves it to the champion, and decides what happens to a beaten enemy.
/// </summary>
public partial class StancePicker : VBoxContainer
{
    public StancePicker() { }
    public StancePicker(Person mine, Person theirs, bool toDeath, string plan, bool mercy, Action<string, bool> changed, Color? foes = null)
    {
        AddThemeConstantOverride("separation", 12); string name = FirstName(mine), foe = FirstName(theirs); char habit = Duels.Habit(theirs), answer = Duels.Counter(habit), own = Duels.Habit(mine); var enemy = foes ?? Ui.Silver;
        var top = this.Add(Kit.Row(20)); top.Add(Line("informants", $"{foe} {Duels.HabitText(theirs)}. {Duels.Name(answer)} beats that.", Ui.Dim, Ui.Text, 16, $"What everybody knows\nA champion who may choose takes the stance they like best about every other time. The better stance is worth {Balance.StanceEdge:0} Blade in that round. Luck is worth up to {Balance.DuelLuck:0}. Whoever wins two rounds wins the duel.\nTheir House can also tell {foe} to do something else. The chance counts that a computer House does so now and then.")).Mid();
        top.Add(Kit.Choice([(false, $"Let {name} decide", $"Let {name} decide\n{name} {Duels.HabitText(mine)}: in about every other round it will be {Duels.Name(own)}."), (true, "Choose the stances", "Choose the stances\nOne for each round. High cuts through Bind, Bind catches Low, Low slips under High.")], plan != "", on => changed(on ? plan != "" ? plan : new string(answer, Duels.Rounds) : "", mercy), font: 15)).Min(400);
        var rounds = this.Add(Kit.Row(14));
        for (int i = 0; i < Duels.Rounds; i++)
        {
            int n = i; bool chosen = plan != ""; char now = chosen ? plan[i] : own; var card = rounds.Add(new PanelContainer { MouseFilter = MouseFilterEnum.Pass }).Grow(); card.AddThemeStyleboxOverride("panel", Kit.Shared("round", () => Ui.Box(new Color(1, 1, 1, .03f), 1, Ui.Faint))); var c = card.Add(Kit.Col(0));
            var note = c.Add(Kit.Pad(14, 12, 14, 10)).Add(Kit.Row(14)); note.Add(new Fence(now, chosen, habit, Ui.Accent, enemy, 104)); var words = note.Add(Kit.Col(4)).Grow().Mid();
            var title = words.Add(Kit.Row(8)); title.Add(Kit.Label(i switch { 0 => "First round", 1 => "Second round", _ => "Third round" }, 13, Ui.Text, Ui.Head)); if (i == 2) title.Add(Kit.Label("if needed", 14, Ui.Dim, Ui.Cond)).Mid(); var l = words.Add(Kit.Label(chosen || i == 0 ? Note(chosen, now, habit, name, foe) : $"{name} decides again.", 14, new("c9cbcf"), Ui.SerifItalic, true)); l.AddThemeConstantOverride("line_spacing", 1); l.Min(60, 84); l.VerticalAlignment = VerticalAlignment.Top;
            var row = c.Add(Kit.Row(0)); foreach (char s in Duels.All) row.Add(new StanceButton(s, chosen && plan[i] == s, () => { Ears.Instead(); Sfx.Play("duel_pick_" + Duels.Name(s).ToLowerInvariant()); string from = chosen ? plan : new string(answer, Duels.Rounds); changed(from[..n] + s + from[(n + 1)..], mercy); })).Grow();
        }
        if (!toDeath) return;
        var end = this.Add(Kit.Row(20)); end.Add(Line(mercy ? "spared" : "death", $"If {name} wins", Ui.Text, Ui.Text, 16)).Mid();
        end.Add(Kit.Choice([(false, $"{foe} dies", $"A death\nThe Golds approve: +{Balance.Stakes(Balance.ToTheDeath).Gold:0} loyalty. A younger champion takes the place, and their House gains a just cause for war against you."),
            (true, "Show mercy", $"Mercy\n{Balance.MercyFame:0} more standing, and no debt of blood. Your Golds lose {Balance.MercyGold:0} loyalty, because they came to see an ending. {foe} lives, and trusts their own House {Balance.MercyDebt:0} less.")], mercy, m => changed(plan, m), font: 15)).Min(400);
    }
    /// <summary>What comes of a round when the enemy does what everybody expects.</summary>
    static string Note(bool chosen, char mine, char habit, string name, string foe) => !chosen ? $"{name} decides, and will most often fight {Duels.Name(mine)}." : Duels.Edge(mine, habit) switch
    {
        > 0 => mine switch { Duels.High => $"If {foe} binds, the cut from above goes through the whip.", Duels.Low => $"If {foe} strikes high, {name} slips under the blade.", _ => $"If {foe} stays low, the whip takes the front leg." },
        0 => $"If {foe} does the same, only skill and luck decide.",
        _ => mine switch { Duels.High => $"If {foe} stays low, the cut goes over their head.", Duels.Low => $"If {foe} binds, the whip will find {name}.", _ => $"If {foe} strikes high, the whip is cut through." },
    };
}

/// <summary>One stance to press: its picture and its name. The chosen one lies on silver.</summary>
public partial class StanceButton : RichButton
{
    public StanceButton() { }
    public StanceButton(char stance, bool on, Action press)
    {
        TooltipText = Duels.Name(stance) + "\n" + Duels.About(stance); Pressed += press; CustomMinimumSize = new(62, 42); FocusMode = FocusModeEnum.None; bool wall = stance != Duels.All[0];
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"stance {s} {on} {wall}", () => { var x = Ui.Box(on ? Ui.Silver : new Color(1, 1, 1, s == "hover" ? .13f : s == "pressed" ? .2f : .02f)); x.BorderColor = Ui.Faint; x.BorderWidthTop = 1; x.BorderWidthLeft = wall ? 1 : 0; return x; }));
        var row = this.Add(Kit.Row(8).Quiet()).Fill(); row.Alignment = BoxContainer.AlignmentMode.Center; row.Add(Kit.Icon(DuelStrip.IconOf(stance), 26, on ? Ui.Onyx : Ui.Dim)); row.Add(Kit.Label(Duels.Name(stance), 16, on ? Ui.Onyx : Ui.Text, on ? Ui.Semi : Ui.Medium)).Quiet();
    }
}

/// <summary>A duel that was fought, round by round: both stances, and who took the round.</summary>
public static class DuelStrip
{
    public static string IconOf(char stance) => stance switch { Duels.High => "stance_high", Duels.Low => "stance_low", _ => "stance_bind" };
    /// <summary>Null when nobody fought.</summary>
    public static Control? Of(GameScreen g, Happening h)
    {
        if (h.Kind != HappeningKind.Duel || Duels.Read(h.Detail) is not { } d) return null; HouseId a = g.HouseOf(h.Attacker), b = g.HouseOf(h.Defender); var row = Kit.Row(8);
        for (int i = 0; i < d.Won.Length; i++)
        {
            bool first = d.First(i); char x = d.Challenger[i], y = d.Defender[i]; var box = row.Add(new RichBox()).Tip($"Round {i + 1}\nHouse {Lore.Of(a).Name} fights {Duels.Name(x)}, House {Lore.Of(b).Name} fights {Duels.Name(y)}. " + (Duels.Edge(x, y) switch { 0 => "Neither stance is better.", > 0 => $"{Duels.Name(x)} beats {Duels.Name(y)}.", _ => $"{Duels.Name(y)} beats {Duels.Name(x)}." }) + $" House {Lore.Of(first ? a : b).Name} wins the round.");
            box.Add(Kit.Card(out var c, 8, gap: 2, bg: new Color(1, 1, 1, .05f))).Quiet(); var top = c.Add(Kit.Row(8)).Quiet(); Side(top, a, x, first); top.Add(Kit.Label($"{i + 1}", 15, Ui.Dim, Ui.CondSemi)).Quiet(); Side(top, b, y, !first);
        }
        var (icon, text) = d.End switch { "death" => ("death", "To the death"), "mercy" => ("spared", "Spared"), _ => ("yielded", "Yielded") }; var end = row.Add(Kit.Row(6)).Quiet(); end.Add(Kit.Icon(icon, 17)); end.Add(Kit.Label(text, 15, Ui.Dim)).Quiet(); return row;
    }
    static void Side(Container row, HouseId h, char stance, bool won)
    {
        row.Add(Kit.Badge(h, 20)).Modulate = new(1, 1, 1, won ? 1 : .45f); row.Add(Kit.Icon(IconOf(stance), 24, won ? Ui.Text : Ui.Mute)); row.Add(Kit.Label(Duels.Name(stance), 14, won ? Ui.Text : Ui.Dim, won ? Ui.Semi : Ui.Body)).Quiet();
    }
}
