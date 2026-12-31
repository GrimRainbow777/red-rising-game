using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What only a few provinces offer: a Triumph in a capital that has just been taken, and the docks of Phobos.</summary>
public partial class SidePanel
{
    /// <summary>The two ways to hold a Triumph, for as long as this city waits for one.</summary>
    void Laurels()
    {
        var me = V.Me; if (V.Over || me.TriumphAt != region || !V.IsMine(region)) return; int left = me.TriumphUntil - V.Turn + 1;
        var planned = Game.Orders.Find(o => o.Kind == OrderKind.Triumph); var frame = top.Add(new PanelContainer { MouseFilter = MouseFilterEnum.Pass }); frame.AddThemeStyleboxOverride("panel", Kit.Shared("laurels", () => Ui.Box(new(Ui.Warn, .07f), 1, new(Ui.Warn, .5f)))); var box = frame.Add(Kit.Col(0));
        var head = box.Add(Kit.Pad(RowButton.Air, 6, RowButton.Air, 4)).Add(Kit.Row(10)); head.Add(Kit.Icon("triumph", 24, Ui.Warn)); var words = head.Add(Kit.Col(-1)).Grow(); var line = words.Add(Kit.Row(8)); line.Add(Kit.Label("The city waits for its victor", 16, Ui.Text, Ui.Semi)).Grow(); line.Add(Kit.Label(left == 1 ? "last turn" : $"{left} turns left", 16, left == 1 ? Ui.Warn : Ui.Dim, Ui.CondSemi));
        words.Add(Kit.Label($"Standing +{Balance.TriumphFame(me.Id):0}, Golds and Grays +{Balance.TriumphGold:0} at best", 14, Ui.Dim, wrap: true));
        // The planned Triumph itself says nothing about its own risk, so both ways are weighed without it.
        var mood = Hud.Ahead(V, [.. Game.Orders.Where(o => o != planned)]).Me;
        foreach (var (way, title, extra, tip) in new[]
        {
            (Balance.WithBread, "Triumph with bread", $"Reds +{Balance.BreadRed:0}", "Petals, music, and food on every corner."),
            (Balance.WithChains, "Triumph with prisoners", $"Reds −{Balance.ChainsRed:0}, fear +{Balance.ChainsFear:0}", "Those who lost the city walk behind the chariot. Everybody will be more afraid of you, and somebody may lose their temper."),
        })
        {
            var o = new Order(OrderKind.Triumph) { Region = region, Choice = way }; double risk = Balance.TriumphRisk(mood, Here.Troops ?? 0, V.RisingPublic, way); bool sent = planned == o, other = planned != null && !sent;
            // The other way stays in its place and takes over with one click, so that nothing below moves. It costs the same, so the price is no question any more.
            box.Add(new OrderRow("triumph", title, $"{extra}. {risk * 100:0}% risk", Balance.PriceOf(me, o), planned != null ? null : Game.Why(o),
                $"{(other ? "It would take the place of the one you have planned.\n" : "")}{tip}\nWith a chance of {risk * 100:0}% it goes wrong. That costs {Balance.Shame(me.Id, Balance.TriumphShame):0.#} standing and {Balance.TriumphScorn:0} Gold loyalty, and adds {Balance.TriumphRising:0} to the Rising here. Angry Reds and a brutal quota make that more likely, and legions in the city less.\nYou can only hold one Triumph in each city.", () => { if (planned != null) Game.Cancel(planned); if (!sent) Game.Give(o); }, other ? null : Game, sent ? OrderRow.Kind.Planned : OrderRow.Kind.Plain, risk < .25 ? null : Ui.Bad));
        }
    }

    /// <summary>What closed docks or a toll mean for everybody who does not hold Phobos.</summary>
    void Shut(Action<string, string, string, Color> note)
    {
        if (region != Lore.Phobos || V.Over || V.IsMine(region)) return; var me = V.Me;
        if (me.DocksShut) note("dock_closed", "The docks are closed to your ships.", $"Closed docks\nYour provinces on Mars earn {Fewer} fewer credits, and helium-3 is worse to sell and to buy, until " + (V.DockRule == DockRule.Closed ? "their master opens them again or loses Phobos. It gives you a just cause for war." : "you hold Phobos or make peace with whoever does."), Ui.Bad);
        else if (me.PaysToll) note("dock_toll", "You pay a toll here.", $"The toll\nEach of your provinces on Mars pays {Balance.TollText(V.Pace)} a turn to {Game.HouseName(Here.Owner)}, for as long as they hold Phobos and want it.", Ui.Warn);
    }
    static string Fewer => $"{(1 - Balance.DocksShare) * 100:0}%";
    /// <summary>The master of Phobos decides here who may use the docks.</summary>
    void Harbor()
    {
        if (region != Lore.Phobos || V.Over || !V.IsMine(region)) return;
        var planned = Game.Orders.Find(o => o.Kind == OrderKind.Docks); var rule = planned == null ? V.DockRule : (DockRule)planned.Choice; int paying = V.Regions.Count(r => WorldOf(r.Id) == World.Mars && !V.IsMine(r.Id) && r.Owner != Region.Rebels && V.Rival(r.Owner)?.Relation != Relation.War);
        var others = V.Rivals.Where(r => r.Alive && r.Relation != Relation.War).ToList(); string daily(double x) => $"{x * V.Pace:0.#}";
        // The three rules stand in the three columns of the numbers above.
        var box = top.Add(Kit.Col(5)); var line = box.Add(Kit.Row(0)); var title = Kit.Row(8); title.Add(Kit.Label("Docks", 15, Ui.Dim, Ui.Cond)); if (planned == null) title.Add(OrderRow.Bill(new(1), Game, true)); line.Add(Rich(title, "The docks\nYou hold Phobos, so you decide who may use them. A new rule costs one command.")).Min(First);
        line.Add(Kit.Choice([
            (DockRule.Open, "Open", $"Open docks\nEverybody who is not at war with you may trade."),
            (DockRule.Toll, "Toll", $"A toll\nEach province on Mars that belongs to somebody else pays you {Balance.TollText(V.Pace)} a turn. Now that would be {daily(paying * Balance.TollPrice)}.\nYour Silvers pass it on to their customers, and lose {daily(Balance.TollSilver)} loyalty each turn."),
            (DockRule.Closed, "Closed", $"Closed docks\nEvery other House earns {Fewer} fewer credits on Mars, and trades helium-3 at half its worth. You are the only one who can still deliver, and you sell yours for {Balance.ClosedPrice:0.#} credits.\nYour Silvers lose {Balance.ClosedSilver:0} loyalty at once and {daily(Balance.ClosedDaily)} more each turn, and every other House gains a just cause for war."),
        ], rule, Rule, planned == null && Checker.Left(V, Game.Orders).Command < 1 ? "No commands left this turn." : null)).Grow();
        var below = box.Add(Kit.Row(8)); below.Add(Kit.Label(rule switch
        {
            DockRule.Toll => $"{WindowParts.Count(paying, "province pays", "provinces pay")} you {Balance.TollText(V.Pace)}{(paying == 1 ? "" : " each")}. Silvers −{daily(Balance.TollSilver)} a turn.",
            DockRule.Closed => $"Rivals earn {Fewer} less on Mars. Silvers −{(planned == null ? "" : $"{Balance.ClosedSilver:0}, then −")}{daily(Balance.ClosedDaily)} a turn. " + (others.Count == 0 ? "" : $"{(others.Count == 1 ? Game.HouseName(others[0].Seat) + " has" : "All of them have")} a just cause."),
            _ => "Free trade for all who are not at war with you.",
        }, 14, rule == DockRule.Closed ? Ui.Warn : Ui.Dim, wrap: true)); if (planned != null) below.Add(Kit.Label("from next turn", 15, Ui.Accent, Ui.CondSemi)).SizeFlagsVertical = SizeFlags.ShrinkBegin;

        void Rule(DockRule d) { Game.Orders.RemoveAll(o => o.Kind == OrderKind.Docks); if (d == V.DockRule) Game.Refresh(); else Game.Give(new Order(OrderKind.Docks) { Region = Lore.Phobos, Choice = (int)d }); }
    }

    /// <summary>In the list of all provinces: the city that waits for a Triumph, and the Guard when it looks around.</summary>
    void Honors()
    {
        if (V.Over) return; int city = V.Me.TriumphAt; bool open = city >= 0 && Game.Orders.All(o => o.Kind != OrderKind.Triumph); var guard = Balance.GuardOf(V) is { Season: true, Heir: >= 0 } g && (g.Master == V.Seat || g.Heir == V.Seat) ? g : (Guard?)null; if (!open && guard == null) return;
        var col = Group("What people talk about");
        if (open) Line("triumph", Ui.Warn, $"Triumph {Lore.Where(city)}", V.Me.TriumphUntil == V.Turn ? "last turn" : $"until turn {V.Me.TriumphUntil}", city, $"A Triumph {Lore.Where(city)}\nYou took this capital in battle, and may ride through it as its victor. Click to go there.");
        if (guard is { } x) Line("praetorian", x.Master == V.Seat ? Ui.Bad : Ui.Good, x.Master == V.Seat ? "Praetorians may leave you" : "Praetorians look to you", $"{x.Chance * 100:0}%", Lore.Citadel, GuardText.Tip(V, x, Game));
        void Line(string icon, Color tone, string text, string word, int to, string tip)
        {
            var row = col.Add(new RowButton(() => Game.Select(to, true), tip, height: 34)).Flush().Row; row.Add(Prospect.Print(to)); row.Add(Kit.Icon(icon, 20, tone)); row.Add(Fitted(text, 15, word.Length > 5 ? 156 : 200)).Grow(); row.Add(Kit.Label(word, 16, tone, Ui.CondSemi));
        }
    }
}

/// <summary>How firm the Praetorians stand behind the master of the Citadel, in the same words everywhere.</summary>
/// <summary>What lies between the player and a rival, in words.</summary>
public static class FeudText
{
    /// <summary>The word for it, or null while it is not worth one.</summary>
    public static string? Word(RivalView r) => r.Feud ? "Blood feud" : r.Heat >= Balance.BloodFeud * .4 ? "Bad blood" : null;
    public static string Tip(RivalView r) => $"{Word(r) ?? "Bad blood"}\nIt stands at {r.Heat:0} of 100. {r.BloodWhy}\nFrom {Balance.BloodFeud:0} on it is a blood feud: both of you have a just cause for war at any time, they like a war against you better, and they are slower to sign a truce.\nProvinces taken, champions killed and broken words add to it. Peace cools it a little each turn. Mercy, a truce, a guest at the table and the price of blood cool it more.";
}

public static class GuardText
{
    static string Whom(PlayerView v, int seat, GameScreen g) => seat == v.Seat ? "you" : g.HouseName(seat);
    public static (string Word, Color Tone) State(PlayerView v, Guard g)
    {
        var (word, tone) = g.Heir < 0 ? ("firm", Ui.Good) : g.Season ? ($"{g.Chance * 100:0}% to leave this turn", Ui.Bad) : ("wavering", Ui.Warn);
        // What is bad for a rival is good for the player.
        return g.Heir < 0 ? (word, g.Master == v.Seat ? Ui.Good : Ui.Dim) : (word, g.Master == v.Seat ? tone : g.Heir == v.Seat ? Ui.Good : Ui.Dim);
    }
    static double Fame(PlayerView v, int seat) => seat == v.Seat ? v.Me.Standing : v.Rival(seat)?.Standing ?? 0;
    public static string Text(PlayerView v, Guard g, GameScreen s)
    {
        double patience = Balance.GuardPatience(v.Scepter == g.Master), fame = Fame(v, g.Master); bool mine = g.Master == v.Seat; string they = mine ? "you" : "they", have = mine ? "You have" : "They have";
        string rule = $"During a claim and on the last {Balance.GuardTurns(v.Turns)} turns, they leave a master with less than {patience:0} standing for a House with {Balance.GuardLead:0} more, and at least {Balance.GuardLeast:0}.";
        return g.Heir < 0 ? $"{rule} {have} {Hud.Points(fame)}, so they stay." : $"{have} {Hud.Points(fame)} standing, and {Whom(v, g.Heir, s)} {(g.Heir == v.Seat ? "have" : "has")} {Hud.Points(Fame(v, g.Heir))}. " + (g.Season ? $"The gates of the Citadel may open to {Whom(v, g.Heir, s)} before dawn." : rule)
            + (mine ? $" From {patience:0} standing they stay with you." : g.Heir == v.Seat ? " More standing makes it likelier." : "");
    }
    public static string Tip(PlayerView v, Guard g, GameScreen s) => $"The Praetorian Guard\n{Text(v, g, s)}\nThe Guard serves the office and not the House. Whoever wins it gets the Citadel, half of its garrison and the Dawn Scepter.";
}
