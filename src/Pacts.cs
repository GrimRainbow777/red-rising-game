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
    /// <summary>The row that offers a guest. It opens the question who goes, or takes the offer back. Null while a guest already lives with one of the two, or with somebody else.</summary>
    public static Control? Pledge(this GameScreen g, RivalView r)
    {
        const string title = "Offer a guest for a truce"; if (g.Orders.Find(o => o.Kind == OrderKind.Hostage && o.House == r.Seat) is { } sent) return g.Order("circle", $"{First(g, sent.Person)} goes to {g.HouseName(r.Seat)}", "", sent);
        if (Checker.Pledged(g.V, r) || g.V.Me.Circle.Any(p => p.GuestOf >= 0)) return null;
        var orders = g.V.Me.Circle.Select(p => new Order(OrderKind.Hostage) { House = r.Seat, Person = p.Id }).ToList(); string? no = orders.Count == 0 ? "Nobody is there to go." : orders.Any(o => g.Why(o) == null) ? null : g.Why(orders[0]);
        return new ActionRow("circle", title, $"Holds until turn {Ends(g.V, r)}, but one of your circle has to go", orders.Count == 0 ? default : Balance.PriceOf(g.V.Me, orders[0]), no, "Somebody from your inner circle lives with them as a pledge of peace. Whoever breaks such a truce pays far more for it.", () => Choose(g, r), g);
    }
    static string First(GameScreen g, int id) => g.PersonName(id).Split(' ')[0];
    static int Ends(PlayerView v, RivalView r) => Math.Min(v.Turns, v.Turn + 1 + Balance.GuestTruce(v.Turns, r.Id));

    /// <summary>Who shall go? Each of the three with what the House loses while they are away.</summary>
    static void Choose(GameScreen g, RivalView r)
    {
        var v = g.V; string name = g.HouseName(r.Seat); var window = g.Window; void Done() { g.CloseModal(); if (window != null) g.Open(window); else g.Refresh(); }
        var (head, body) = Dialogs.Sheet(g, 860, 210, Scene.Over(v.Regions.FirstOrDefault(x => x.Owner == r.Seat)?.Id ?? v.Throne, Scene.Night) with { Lamps = 2.2f, Wash = new(Ui.Of(r.Id), .3f) });
        var title = head.Add(Kit.Row(20)); title.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd; title.Add(Kit.Badge(r.Id, 84)); var words = title.Add(Kit.Col(0)).Grow().Mid(); words.Add(Kit.Label($"A pledge to {name}", 17, Ui.Ink(r.Id), Ui.Semi).Shadowed()); words.Add(Kit.Label("Who shall be their guest?", 34, Ui.Text, Ui.Title).Shadowed());
        body.Add(Kit.Label(r.Id == HouseId.Raa ? "A guest is sacred in House Raa. Whoever eats at that table is safer there than at home." : "They will be treated well, for as long as the truce holds. Everybody at the table knows it, and nobody says it.", 18, Ui.Text, wrap: true));
        body.Add(Kit.Label($"If they accept next turn, neither side can attack the other until turn {Ends(v, r)}. Until then the office of your guest stands empty.", 16, Ui.Dim, wrap: true));
        foreach (var p in v.Me.Circle.OrderBy(p => p.Office))
        {
            var o = new Order(OrderKind.Hostage) { House = r.Seat, Person = p.Id }; string? no = g.Why(o); body.Add(Kit.Card(out var c, 12, bg: new Color(Ui.Raised, .6f))); var row = c.Add(Kit.Row(16)); row.Add(Portrait.Of(p, v.Me.Id, 78, p.Loyalty < Balance.Breaking ? Temper.Doubtful : Temper.Loyal));
            var about = row.Add(Kit.Col(2)).Grow().Mid(); about.Add(Kit.Label(p.Name, 19, Ui.Text, Ui.Semi)); about.Add(Kit.Label($"{p.Office}, loyalty {p.Loyalty:0}", 15, Ui.Dim)); about.Add(Kit.Label(Missed(v, p), 15, Ui.Warn, wrap: true));
            row.Add(Kit.Button($"Send {FirstName(p)}", () => { g.Give(o); Done(); }, no, $"Send {p.Name}\nThey lose {Balance.GuestDrift * v.Pace:0.#} loyalty each turn far from home, and may slip away.\nCost: {Kit.CostText(Balance.PriceOf(v.Me, o))}", Look.Primary)).Min(150, 40).Mid();
        }
        var foot = body.Add(Kit.Row()); foot.Add(Kit.Button("Nobody goes", Done, tip: "Nobody goes\nEsc", look: Look.Ghost)); body.Add(new Keys(k => { if (k != Key.Escape) return false; Done(); return true; }));
    }
    /// <summary>What an empty office costs.</summary>
    static string Missed(PlayerView v, Person p)
    {
        var without = Hud.Copy(v.Me); without.Circle.Find(x => x.Id == p.Id)!.GuestOf = v.Rivals[0].Seat;
        return p.Office switch
        {
            Office.Imperator => $"Troop strength falls from {Percent(Balance.TroopQuality(v.Me))} to {Percent(Balance.TroopQuality(without))}.",
            Office.Politico when Balance.InformantTurns(without) == Balance.InformantTurns(v.Me) => "Rivals bribe your people more easily, and your own bribes work less.",
            Office.Politico => $"Informants report for {Balance.InformantTurns(without)} turns instead of {Balance.InformantTurns(v.Me)}, and rivals bribe your people more easily.",
            _ => "Nobody is left to fight your duels. You would have to refuse every challenge.",
        };
    }

    /// <summary>What can be done with somebody from another House who lives here as a guest.</summary>
    public static void Guest(this GameScreen g, Container c, RivalView r, Person p)
    {
        bool truce = r.Relation == Relation.Truce; var me = g.V.Me.Id; Order To(int what) => new(OrderKind.SendHome) { Person = p.Id, Choice = what };
        c.Add(Line("circle", "Your guest", Ui.Good, size: 14, tip: truce ? "Your guest\nWhile the guest stays, the truce holds longer, and it costs whoever breaks it far more." : "Your guest\nThe truce is over, but the guest is still here."));
        c.Add(g.OrderButton("loyalty", "Send home", To(Balance.GuestHome), truce ? "The truce still holds without them, but it is easier to break." : $"Standing +{Balance.GuestFame:0}, Gold loyalty +{Balance.GuestGold:0}. Nobody expects it of you."));
        c.Add(g.OrderButton("blade", "Kill the guest", To(Balance.GuestDead), $"Standing −{Balance.Shame(me, Balance.MurderShame):0}, Gold loyalty −{Balance.MurderGold:0}, Gold fear +{Balance.MurderFear:0}, and every one of your circle loses {Balance.MurderCircle:0} loyalty.\nYou are at war with {g.HouseName(r.Seat)}, and every House has a just cause against you.\nIt cannot be undone, and nobody will forget it."));
    }
}
