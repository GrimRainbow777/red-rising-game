using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What the province panel says about fleets: the voyage to another world, and what to do with an enemy fleet in the way.</summary>
public partial class SidePanel
{
    /// <summary>How the fleet will meet an enemy: Balance.Shell, Balance.Board or Balance.Speak.</summary>
    int way = Balance.Shell;

    /// <summary>Sends the fleet to the world of this province or one lane closer to it, or attacks the fleet of whoever holds the province, when both lie over the same world.</summary>
    void Fleet()
    {
        var to = WorldOf(region);
        if (V.Me.Orbit == to) { if (V.Rival(Here.Owner) is { } near && near.Orbit == to && KindOf(region) == Kind.Foe) Meet(near, new(OrderKind.Fleet) { World = to, House = near.Seat }, $"Their fleet lies over {Lore.Of(to).InText}, next to yours"); return; }
        if (!V.Worlds.Skip(1).Any() || to == World.Luna && V.HomeFleet) return; var next = Lore.Toward(V.Me.Orbit, to, V.Worlds); string name = Lore.Of(next).InText; var order = new Order(OrderKind.Fleet) { World = next };
        if (Balance.Guarding(V, next) is { } foe) { Meet(foe, order, $"The ships of {Game.HouseName(foe.Seat)} hold the sky over {name}"); return; }
        Act("ship", $"Send the fleet to {name}", next == to ? $"From {Lore.Of(V.Me.Orbit).InText}. An Iron Rain can fall there next turn" : $"The next step on the way to {Lore.Of(to).InText}", order,
            $"An Iron Rain only falls on the world where your fleet lies. Now that is {Lore.Of(V.Me.Orbit).InText}.\nIf the fleet of a House you are at war with lies over {name} when yours arrives, the two will fight.{Road(next)}");
    }

    /// <summary>What the stations of the Belt add to the price of this voyage, as a line of its own.</summary>
    string Road(World next) => Balance.RoadText(V.Me, V.Me.Orbit, next) is { } road ? "\n" + road : "";

    /// <summary>Three ways to deal with an enemy fleet. The price is the same, and what can be won or lost is not.</summary>
    void Meet(RivalView foe, Order o, string about)
    {
        // What is already ordered can still be changed with one click.
        var planned = Game.Orders.FirstOrDefault(q => q.Kind == OrderKind.Fleet && q.World == o.World && q.House == o.House); if (planned != null) way = planned.Choice; o = o with { Choice = way };
        double guns = Balance.FleetChance(V, foe), board = Balance.BoardChance(guns); var (least, most) = Balance.SpeakGuess(V, foe); bool full = V.Me.Prizes >= Balance.MostPrizes; string name = Game.HouseName(foe.Seat), rest = $"The beaten fleet refits for {Balance.RestTurns(V.Pace)} turns and drops no Iron Rain until then.";
        if (o.World != V.Me.Orbit) rest += Road(o.World);
        var block = Block(); var box = block.Add(Kit.Pad(RowButton.Air, 9, RowButton.Air, 9)).Add(Kit.Col(9)); var head = box.Add(Kit.Row(10)); head.Add(OwnerBadge(foe.Seat, 24)); head.Add(Kit.Label(about, 15, Ui.Text, Ui.Medium, true)).Grow();
        box.Add(Ways([(Balance.Shell, "Guns", $"{guns * 100:0}%", guns, $"Guns\nBroadsides at a distance. {rest}"), (Balance.Board, "Boarding", $"{board * 100:0}%", board, $"Boarding\nCrews in small craft cut into their hulls. Harder than guns, but one of their ships becomes yours. If it fails, your Grays lose {Balance.BoardHurt:0} loyalty."),
            (Balance.Speak, "Voices", $"{least * 100:0} to {most * 100:0}%", (least + most) / 2, $"Voices\nSpeak to the Reds and Blues on their ships over the loudspeakers, and ask them why they fight. It depends on your name among your own Reds and Blues, and on how miserable theirs are.")], w => { way = w; if (planned != null) { Game.Orders.Remove(planned); Game.Give(planned with { Choice = w }); } else Rebuild(); }));
        string range = $"{least * 100:0}% to {most * 100:0}%", ship = full ? "" : " and take a ship";
        var (title, effect, tip) = way switch
        {
            Balance.Board => ("Board their ships", $"{board * 100:0}% to win{ship}", $"{(guns - board) * 100:0}% less likely than with guns.{(full ? $" You cannot crew more than {Balance.MostPrizes} captured ships." : "")}\n{rest}\nA failed boarding costs {Balance.BoardHurt:0} Gray loyalty."),
            Balance.Speak => ("Speak to their crews", $"{range} to win{ship}. Golds −{Balance.SpeakGold:0}", $"Your Reds and Blues are at {Balance.Crew(V.Me):0} loyalty on average. {(foe.Crew is int c ? $"Informants put theirs at about {c}." : $"Nobody knows how theirs feel. Informants in a province of {name} would narrow it down.")}\nIt always offends your Golds. If the crews listen, your Reds and Blues gain {Balance.SpeakPride:0} loyalty, their Blues lose {Balance.SpeakBlue:0}, and the Rising grows by {Balance.SpeakRising:0} in every province of both Houses.\n{rest}"),
            _ => ("Fire on their fleet", $"{guns * 100:0}% to win. Nothing is captured", $"The better Imperator usually wins, and captured ships help.\n{rest}"),
        };
        if (V.Me.Prizes > 0) box.Add(Prizes(V.Me.Prizes));
        bool sent = Game.Orders.Contains(o); block.Add(new OrderRow(GameScreen.Meeting(way), title, effect, Balance.PriceOf(V.Me, o), sent ? null : Game.Why(o), tip, () => { if (sent) Game.Cancel(o); else Game.Give(o); }, Game, sent ? OrderRow.Kind.Planned : (way == Balance.Board ? board : way == Balance.Speak ? (least + most) / 2 : guns) >= .5 ? OrderRow.Kind.Lead : OrderRow.Kind.Calm));
    }
    /// <summary>The ways to meet a fleet side by side, each with its chance as a large number. The chosen one lies on silver.</summary>
    Control Ways((int Way, string Name, string Odds, double Chance, string Tip)[] all, Action<int> pick)
    {
        var frame = new PanelContainer(); frame.AddThemeStyleboxOverride("panel", Kit.Shared("choice", () => Ui.Box(new Color(0, 0, 0, .35f), 1, Ui.Line))); var row = frame.Add(Kit.Row(0));
        foreach (var (w, name, odds, chance, tip) in all)
        {
            bool on = w == way; var t = row.Add(new Tile(() => pick(w), tip, 10, 5)).Grow(); foreach (var s in Kit.States) t.AddThemeStyleboxOverride(s, Kit.Shared($"way {s} {on} {w == all[0].Way}", () => { var b = Ui.Box(on ? Ui.Silver : new(1, 1, 1, s == "hover" ? .1f : 0)); if (!on && w != all[0].Way) { b.BorderColor = Ui.Line; b.BorderWidthLeft = 1; } return b; }));
            var col = t.Body.Add(Kit.Col(-3)); col.Add(Kit.Label(name, 14, Ui.Text, on ? Ui.Semi : Ui.Body)); col.Add(Kit.Label(odds, odds.Length > 4 ? 20 : 24, Tone(chance), Ui.CondBold)).Min(0, 30); if (on) RichTip.Etch(col);
        }
        return frame;
    }
    static Control Prizes(int n) => WindowParts.Line("prize", $"You fly {WindowParts.Count(n, "captured ship", "captured ships")}.", Ui.Accent, size: 14, tip: PrizeTip);
    public static string PrizeTip => $"Captured ships\nEach one adds {Balance.PrizeEdge * 100:0}% to the chance to win a battle of fleets, and an Iron Rain burns {Balance.PrizeFuel * 100:0}% less helium-3. A House can crew {Balance.MostPrizes}.\nIf your Blues fall below {Balance.CrewLoyalty:0} loyalty, a crew may fly home at night.";
}
