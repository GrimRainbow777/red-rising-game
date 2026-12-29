using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>Before a challenge: the terms, a stance for each round, and whether a beaten enemy may live.</summary>
public static class DuelDialog
{
    /// <summary>Shows the plan for a duel with this House, or the one that is already ordered. Back returns to where the player came from.</summary>
    public static void Show(GameScreen g, RivalView r, Action back)
    {
        var v = g.V; if (v.Me.Holder(Office.Heir) is not { } mine || r.Circle.FirstOrDefault(p => p.Office == Office.Heir) is not { } theirs) return;
        var planned = g.Orders.FirstOrDefault(o => o.Kind == OrderKind.Duel && o.House == r.Seat); var plan = planned ?? new Order(OrderKind.Duel) { House = r.Seat, Choice = Balance.ToAYield };
        var tint = Ui.Of(r.Id); int home = v.Regions.FirstOrDefault(x => x.Owner == r.Seat)?.Id ?? v.Throne; var (head, body) = Dialogs.Sheet(g, 820, 150, Scene.Over(home, Scene.Low) with { Wash = new(tint, .5f) });
        var title = head.Add(Kit.Row(20)); title.Alignment = BoxContainer.AlignmentMode.Begin; title.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd; title.Add(Kit.Badge(r.Id, 78));
        var words = title.Add(Kit.Col(0)).Grow().Mid(); words.Add(Kit.Label($"You call out House {Lore.Of(r.Id).Name}", 17, tint.Lightened(.15f), Ui.Semi).Shadowed()); words.Add(Kit.Label("Three rounds, two razors", 32, Ui.Text, Ui.Title, true).Shadowed());
        body.Add(DecideDialog.Champions(v, r));
        var terms = body.Add(Kit.Col(0)); var picker = body.Add(Kit.Col(10)); var line = body.Add(Kit.Row(14)); var chance = line.Add(Kit.Label("", 34, null, Ui.CondBold)).Min(78); var stakes = line.Add(Kit.Label("", 16, Ui.Dim, wrap: true)).Grow();
        var foot = body.Add(Kit.Row(10)); foot.Add(Kit.Button("Back", back, look: Look.Ghost)); foot.Add(Kit.Spring()); var cost = foot.Add(Kit.Row(0)); var go = foot.Add(Kit.Button("", Send, look: Look.Primary, icon: "duel"));
        var free = g.Orders.Where(o => o != planned).ToList(); Build();
        body.Add(new Keys(k => { if (k == Key.Escape) back(); else return false; return true; }));

        void Build()
        {
            terms.Clear(); terms.Add(Kit.Choice([(Balance.ToAYield, "Until one yields", "Until one yields\nHalf as much is at stake, and nobody dies."), (Balance.ToTheDeath, "To the death", "To the death\nMore is at stake, and only the winner can end it early.")], plan.Choice, t => { plan = plan with { Choice = t }; Build(); }, font: 16));
            picker.Clear(); picker.Add(new StancePicker(mine, theirs, plan.Choice == Balance.ToTheDeath, plan.Stances, plan.Mercy, (s, m) => { plan = plan with { Stances = s, Mercy = m }; Build(); })); Count();
        }
        void Count()
        {
            double p = Balance.DuelChance(v.Me.Id, mine, r.Id, theirs, plan.Stances); chance.Text = Percent(p); chance.AddThemeColorOverride("font_color", p >= .6 ? Ui.Good : p >= .4 ? Ui.Warn : Ui.Bad); var s = Balance.Stakes(plan.Choice); bool spare = plan.Choice == Balance.ToTheDeath && plan.Mercy;
            stakes.Text = $"to win, if {FirstName(theirs)} fights as usual. Then you gain {s.Fame + (spare ? Balance.MercyFame : 0):0} standing and {s.Influence:0} influence, and your Golds {(spare ? $"lose {Balance.MercyGold:0}" : $"gain {s.Gold:0}")} loyalty. If you lose, it costs you {Balance.Shame(v.Me.Id, s.Shame):0} standing" + (plan.Choice == Balance.ToTheDeath ? $", and probably {FirstName(mine)}." : ".");
            string? no = Checker.Problem(v, free, plan); go.Text = planned == null ? "Throw the glove" : "Change the plan"; go.Disabled = no != null; go.TooltipText = "They answer next turn. Until then they do not know how your champion will fight." + (no == null ? "" : "\n!" + no); cost.Clear(); cost.Add(Kit.Cost(Balance.PriceOf(v.Me, plan), g, 17)).Mid();
        }
        void Send() { if (planned != null) g.Orders.Remove(planned); g.Give(plan); back(); }
    }

    /// <summary>The order that is planned for a duel on these terms, or a plain one. A plan with stances still belongs to the same button.</summary>
    public static Order For(GameScreen g, RivalView r, int terms) => g.Orders.FirstOrDefault(o => o.Kind == OrderKind.Duel && o.House == r.Seat && o.Choice == terms) ?? new(OrderKind.Duel) { House = r.Seat, Choice = terms };
    /// <summary>The way from the two plain orders to the plan. It is left out while no challenge is possible.</summary>
    public static void Button(Container c, GameScreen g, RivalView r, Action back)
    {
        var planned = g.Orders.FirstOrDefault(o => o.Kind == OrderKind.Duel && o.House == r.Seat); if (planned == null && g.Why(new(OrderKind.Duel) { House = r.Seat }) != null) return; string mine = g.V.Me.Holder(Office.Heir) is { } p ? FirstName(p) : "your Heir", text = planned is { Stances: not "" } ? string.Join(", ", planned.Stances.Select(Duels.Name)) : $"Choose how {mine} fights";
        c.Add(Kit.Button(text, () => Show(g, r, back), tip: "Plan the duel\nA stance for each of the three rounds, and mercy or death at the end. If you leave this alone, your champion decides.", look: Look.Ghost, icon: "blade"));
    }
}

/// <summary>Lets the player choose a stance for each round, or leave it to the champion, and what happens to a beaten enemy.</summary>
public partial class StancePicker : VBoxContainer
{
    public StancePicker() { }
    public StancePicker(Person mine, Person theirs, bool toDeath, string plan, bool mercy, Action<string, bool> changed)
    {
        AddThemeConstantOverride("separation", 10); string name = FirstName(mine), foe = FirstName(theirs); char habit = Duels.Habit(theirs), answer = Duels.Counter(habit);
        this.Add(Line("informants", $"{foe} {Duels.HabitText(theirs)}. {Duels.Name(answer)} beats that.", Ui.Dim, size: 16, tip: $"What everybody knows\nA champion who may choose takes the stance they like best about every other time. The better stance is worth {Balance.StanceEdge:0} Blade in that round. Luck is worth up to {Balance.DuelLuck:0}. Whoever wins two rounds wins the duel.\nTheir House can also tell {foe} to do something else."));
        this.Add(Kit.Choice([(false, $"Let {name} decide", $"Let {name} decide\n{name} {Duels.HabitText(mine)}: in about every other round it will be {Duels.Name(Duels.Habit(mine))}."), (true, "Choose the stances", "Choose the stances\nOne for each round. High cuts through Bind, Bind catches Low, Low slips under High.")], plan != "", on => changed(on ? new string(answer, Duels.Rounds) : "", mercy), font: 16));
        if (plan != "")
        {
            var rounds = this.Add(Kit.Row(10));
            for (int i = 0; i < Duels.Rounds; i++)
            {
                int n = i; rounds.Add(Kit.Card(out var c, 10, gap: 6)).Grow(); c.Add(Kit.Label(i switch { 0 => "First round", 1 => "Second round", _ => "Third round, if needed" }, 15, Ui.Dim, Ui.CondSemi)); var row = c.Add(Kit.Row(6));
                foreach (char s in Duels.All) row.Add(new StanceButton(s, plan[i] == s, () => changed(plan[..n] + s + plan[(n + 1)..], mercy))).Grow();
            }
        }
        if (!toDeath) return;
        var end = this.Add(Kit.Row(14)); end.Add(Kit.Label($"If {name} wins", 16, Ui.Text, Ui.Medium)).Min(130);
        end.Add(Kit.Choice([(false, $"{foe} dies", $"A death\nThe Golds approve: +{Balance.Stakes(Balance.ToTheDeath).Gold:0} loyalty. A younger champion takes the place, and their House gains a just cause for war against you."),
            (true, "Show mercy", $"Mercy\n{Balance.MercyFame:0} more standing, and no debt of blood. Your Golds lose {Balance.MercyGold:0} loyalty, because they came to see an ending. {foe} lives, and trusts their own House {Balance.MercyDebt:0} less.")], mercy, m => changed(plan, m), font: 16)).Grow();
    }
    static string FirstName(Person p) => WindowParts.FirstName(p);
}

/// <summary>One stance to press: its picture and its name.</summary>
public partial class StanceButton : RichButton
{
    public StanceButton() { }
    public StanceButton(char stance, bool on, Action press)
    {
        TooltipText = Duels.Name(stance) + "\n" + Duels.About(stance); Pressed += press; CustomMinimumSize = new(62, 62); FocusMode = FocusModeEnum.None;
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"stance {s} {on}", () => Ui.Box(on ? new Color(Ui.Accent, .2f) : s == "hover" ? Ui.Hover : new Color("0a101c"), 0, on || s == "hover" ? Ui.Accent : Ui.Faint, 1, 5)));
        var col = this.Add(Kit.Col(2).Quiet()).Fill(); col.Alignment = BoxContainer.AlignmentMode.Center; var icon = col.Add(Kit.Icon(DuelStrip.IconOf(stance), 28, on ? Ui.Accent : Ui.Dim)); icon.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        col.Add(Kit.Label(Duels.Name(stance), 15, on ? Ui.Text : Ui.Dim, Ui.Medium).Centred()).Quiet();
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
            box.Add(Kit.Card(out var c, 8, gap: 2)).Quiet(); var top = c.Add(Kit.Row(8)).Quiet(); Side(top, a, x, first); top.Add(Kit.Label($"{i + 1}", 15, Ui.Dim, Ui.CondSemi)).Quiet(); Side(top, b, y, !first);
        }
        var (icon, text) = d.End switch { "death" => ("fear", "To the death"), "mercy" => ("relief", "Spared"), _ => ("check", "Yielded") }; var end = row.Add(Kit.Row(6)).Quiet(); end.Add(Kit.Icon(icon, 17)); end.Add(Kit.Label(text, 15, Ui.Dim)).Quiet(); return row;
    }
    static void Side(Container row, HouseId h, char stance, bool won)
    {
        row.Add(Kit.Badge(h, 20)).Modulate = new(1, 1, 1, won ? 1 : .45f); row.Add(Kit.Icon(IconOf(stance), 24, won ? Ui.Text : Ui.Mute)); row.Add(Kit.Label(Duels.Name(stance), 14, won ? Ui.Text : Ui.Dim, won ? Ui.Semi : Ui.Body)).Quiet();
    }
}
