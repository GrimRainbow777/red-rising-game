using Godot;
using RedRising.Rules;
using static RedRising.WindowParts;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Truces, the guests who seal them, and what it costs to break one. The province panel and the window of the rival Houses show the same rows.</summary>
public static class Pacts
{
    /// <summary>The row that breaks a truce.</summary>
    public static Control Break(this GameScreen g, RivalView r)
    {
        var me = g.V.Me.Id; bool guest = Checker.Pledged(g.V, r); string name = g.HouseName(r.Seat); double shame = Balance.Shame(me, Balance.BreakShame(me, guest));
        return g.Order("war", "Break the truce", $"Standing −{shame:0}, Golds −{Balance.BreakGold(guest):0}", new Order(OrderKind.DeclareWar) { House = r.Seat, Choice = Balance.BreakTruce },
            $"You are at war with {name} at once, but your legions can only attack them from next turn on.{(guest ? "\nA guest sealed this truce, so it costs you more." : "")}\n{(r.Id == HouseId.Raa ? "House Raa will not make peace with you again in this match." : "They will not trust your word again for a long time.")}", Ui.Bad);
    }
    /// <summary>Whether they have an offer of last turn before them. The news of the House remembers it.</summary>
    public static bool Asked(this GameScreen g, RivalView r) => g.V.Me.News.Any(n => n.Turn == g.V.Turn - 1 && n.Tale is { Tag: "truce sent" } t && t.On == r.Seat);
    /// <summary>What a truce brings and how they look at it, in one line and in a tooltip, for both places where one can be offered.</summary>
    public static (string Effect, string Tip) Truce(this GameScreen g, RivalView r)
    {
        var (mood, why) = Talks.Truce(g.V, r); int ends = g.V.Turn + 1 + Balance.TruceTurns(g.V.Turns);
        return (g.Asked(r) ? Sent : Would(mood, r.Human), (g.Asked(r) ? Again : "") + $"They answer on turn {g.V.Turn + 1}. If they accept, neither side can attack the other {(ends > g.V.Turns ? "for the rest of the match" : $"before turn {ends}")}. If they refuse, the war goes on and nothing else is lost.\n{Would(mood, r.Human)}. {why}\nThis is what {(Counsel.Speaker(g.V) == null ? "everybody expects" : "your Politico believes")}, not a promise.");
    }
    /// <summary>How they would answer, in a few words.</summary>
    static string Would(Openness mood, bool human) => human && mood == Openness.Open ? "They answer next turn" : mood switch { Openness.Eager => "They would probably accept", Openness.Open => "They might accept", Openness.Doubtful => "They would probably refuse", _ => "They should refuse" };
    /// <summary>What is agreed between the player and a rival, as a short text with its sign: what both may do now, and what can end it.</summary>
    public static Control Terms(this GameScreen g, RivalView r, float wide)
    {
        var (now, ends) = Talks.Pact(g.V, r); var (icon, tone) = r.Relation switch { Relation.War => ("war", Ui.Bad), Relation.Truce => ("truce", Ui.Good), _ => ("cause", Ui.Dim) };
        var row = Kit.Row(11); row.Add(Kit.Icon(icon, 20, tone)).SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; var col = row.Add(Kit.Col(0)).Grow(); if (wide > 0) row.CustomMinimumSize = new(wide, 0);
        col.Add(Kit.Label(now, 15, Ui.Text, wrap: true)); col.Add(Kit.Label(ends, 14, Ui.Dim, wrap: true)); return row;
    }
    const string Sent = "They answer your offer this turn", Again = "They already have an offer from you, and they answer it when this turn ends. Another one costs the same again.\n";
    /// <summary>The row that offers a guest. It opens the question who goes, or takes the offer back. Null while a guest already lives with one of the two, or with somebody else.</summary>
    public static Control? Pledge(this GameScreen g, RivalView r)
    {
        const string title = "Offer a guest for a truce"; if (g.Orders.Find(o => o.Kind == OrderKind.Hostage && o.House == r.Seat) is { } sent) return g.Order("guest", $"{First(g, sent.Person)} goes to {g.HouseName(r.Seat)}", "", sent);
        if (Checker.Pledged(g.V, r) || g.V.Me.Circle.Any(p => p.GuestOf >= 0)) return null;
        var orders = g.V.Me.Circle.Select(p => new Order(OrderKind.Hostage) { House = r.Seat, Person = p.Id }).ToList(); string? no = orders.Count == 0 ? "Nobody is there to go." : orders.Any(o => g.Why(o) == null) ? null : g.Why(orders[0]);
        var (mood, why) = Talks.Guest(g.V, r); return new ActionRow("guest", title, g.Asked(r) ? Sent : $"{Would(mood, r.Human)}. One of yours goes", orders.Count == 0 ? default : Balance.PriceOf(g.V.Me, orders[0]), no, (g.Asked(r) ? Again : "") + $"Somebody from your inner circle lives with them as a pledge of peace, and the truce lasts until turn {Ends(g.V, r)}. {why}\nWhoever breaks such a truce pays far more for it.{(Word(g, r) is { } said ? CounselLine.Tip(g.Politico.Called, said) : "")}", () => Choose(g, r), g);
    }
    /// <summary>What the Politico says of a guest for this House: the heaviest word on any of those who could go.</summary>
    static Rules.Aside? Word(GameScreen g, RivalView r) => g.V.Me.Circle.Select(p => g.Politico.Before(new(OrderKind.Hostage) { House = r.Seat, Person = p.Id })).MaxBy(a => a?.Weight);
    static string First(GameScreen g, int id) => g.PersonName(id).Split(' ')[0];
    static int Ends(PlayerView v, RivalView r) => Math.Min(v.Turns, v.Turn + 1 + Balance.GuestTruce(v.Turns, r.Id));

    /// <summary>Who shall go? The portraits of the circle side by side, each with what the House loses while they are away.</summary>
    static void Choose(GameScreen g, RivalView r)
    {
        const int face = 216; var v = g.V; string name = g.HouseName(r.Seat); var window = g.Window; void Done() { g.CloseModal(); if (window != null) g.Open(window); else g.Refresh(); }
        var col = g.Dialog(1120); ((Control)col.GetParent()).AddThemeStyleboxOverride("panel", Kit.Slab(1)); col.AddThemeConstantOverride("separation", 0); int home = Seat(v, r);
        var head = col.Add(new Control { ClipContents = true }.Quiet()).Min(0, 168); DecideDialog.Backdrop(head, home, Scene.Over(home, Scene.Night) with { Lamps = 2.2f, Wash = new(Ui.Of(r.Id), .3f) }, .8f, "guest"); var title = head.Add(Kit.Pad(34, 0, 34, 0)).Fill().Add(Kit.Row(24)); title.Add(Kit.Badge(r.Id, 116));
        var words = title.Add(Kit.Col(3)).Grow().Mid(); words.Add(Kit.Label($"A pledge to {name}", 17, Ui.Ink(r.Id), Ui.Semi).Soft()); words.Add(Kit.Label("Who shall be their guest?", 34, Ui.Text, Ui.Title).Soft());
        words.Add(Prose(r.Id == HouseId.Raa ? "A guest is sacred in House Raa. Whoever eats at that table is safer there than at home." : "They will be treated well, for as long as the truce holds. Everybody at the table knows it, and nobody says it.", 16, air: 2).Soft());
        var body = col.Add(Kit.Pad(34, 16, 34, 18)).Add(Kit.Col(14)); body.Add(Kit.Label($"If they accept next turn, neither side can attack the other until turn {Ends(v, r)}. Until then the office of your guest stands empty.", 16, Ui.Dim, wrap: true).Centred());
        var row = body.Add(Kit.Row(20)); bool first = true;
        foreach (var p in v.Me.Circle.OrderBy(p => p.Office))
        {
            if (!first) row.Add(new ColorRect { Color = Ui.Faint }.Quiet()).Min(1); first = false; var o = new Order(OrderKind.Hostage) { House = r.Seat, Person = p.Id }; string? no = g.Why(o); var c = row.Add(Kit.Col(8)).Grow(true, true); var tone = Trust(p);
            var arch = c.Add(new Arch(Portrait.Of(p, v.Me.Id, face, p.Loyalty < Balance.Breaking ? Temper.Doubtful : Temper.Loyal), face, p.Loyalty / 100, tone, Balance.Breaking / 100.0).Named(p.Name)); arch.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            var line = c.Add(Kit.Row(8)); line.Alignment = BoxContainer.AlignmentMode.Center; line.Add(Kit.Icon(IconOf(p.Office), 18, Ui.Text)); line.Add(Kit.Label($"{p.Office}, loyalty", 16)); line.Add(Kit.Label(Hud.Points(p.Loyalty), 19, tone, Ui.CondBold)); c.Add(Kit.Label(Missed(v, p), 15, Ui.Warn, wrap: true).Centred());
            c.Add(Kit.Spring()).Grow(false, true); var send = c.Add(Kit.Button($"Send {FirstName(p)}", () => { g.Give(o); Done(); }, no, $"Send {p.Name}\nThey lose {Balance.GuestDrift * v.Pace:0.#} loyalty each turn far from home, and may slip away.\nCost: {Kit.CostText(Balance.PriceOf(v.Me, o))}")).Min(0, 44); send.Add(Kit.Pad(0, 0, 14, 0).Quiet()).Fill().Add(OrderRow.Bill(Balance.PriceOf(v.Me, o), g)).SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
            if (no != null) c.Add(Kit.Label(no, 14, Ui.Bad, wrap: true).Centred());
        }
        var foot = body.Add(Kit.Pad(-14, 0, 0, 0)).Add(Kit.Row(20)); foot.Add(Kit.Button("Nobody goes", Done, tip: "Nobody goes\nEsc", look: Look.Ghost)).Mid();
        if (Word(g, r) is { } word) foot.Add(new CounselLine(g, word)); body.Add(new Keys(k => { if (k != Key.Escape) return false; Done(); return true; }));
    }
    /// <summary>What an empty office costs.</summary>
    static string Missed(PlayerView v, Person p)
    {
        var without = Hud.Copy(v.Me); without.Circle.Find(x => x.Id == p.Id)!.GuestOf = v.Rivals[0].Seat;
        return p.Office switch
        {
            Office.Imperator => $"Troop strength falls from {Percent(Balance.TroopQuality(v.Me))} to {Percent(Balance.TroopQuality(without))}.",
            Office.Politico => (Balance.InformantTurns(without) == Balance.InformantTurns(v.Me) ? "Nobody" : $"Informants report for {Balance.InformantTurns(without)} turns instead of {Balance.InformantTurns(v.Me)}, nobody") + " warns you of what others plan, and rivals bribe your people more easily.",
            _ => "Nobody is left to fight your duels. You would have to refuse every challenge.",
        };
    }

    /// <summary>What can be done with somebody from another House who lives here as a guest.</summary>
    /// <param name="beside">Both answers beside each other, where there is room.</param>
    public static void Guest(this GameScreen g, Container c, RivalView r, Person p, bool beside = false)
    {
        bool truce = r.Relation == Relation.Truce; var me = g.V.Me.Id; Order To(int what) => new(OrderKind.SendHome) { Person = p.Id, Choice = what };
        c.Add(Line("guest", "Your guest", Ui.Good, size: 14, tip: truce ? "Your guest\nWhile the guest stays, the truce holds longer, and it costs whoever breaks it far more." : "Your guest\nThe truce is over, but the guest is still here.")); if (beside) c = c.Add(Kit.Row(8));
        c.Add(g.OrderButton("guest_home", "Send home", To(Balance.GuestHome), truce ? "The truce still holds without them, but it is easier to break." : $"Standing +{Balance.GuestFame:0}, Gold loyalty +{Balance.GuestGold:0}. Nobody expects it of you."));
        c.Add(g.OrderButton("guest_dead", "Kill the guest", To(Balance.GuestDead), $"Standing −{Balance.Shame(me, Balance.MurderShame):0}, Gold loyalty −{Balance.MurderGold:0}, Gold fear +{Balance.MurderFear:0}, and every one of your circle loses {Balance.MurderCircle:0} loyalty.\nYou are at war with {g.HouseName(r.Seat)}, and every House has a just cause against you.\nIt cannot be undone, and nobody will forget it.")); if (beside) foreach (var b in c.GetChildren().OfType<Control>()) b.Grow();
    }
}
