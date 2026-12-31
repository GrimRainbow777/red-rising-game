using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What the province panel offers in the dark: cruel means in the mines, and the Obsidians of the Southern Ice.</summary>
public partial class SidePanel
{
    bool grim;   // the cruel means are unfolded

    /// <summary>What is being done in the mines here, or what the clans of the ice know, in one line under the name of the province.</summary>
    void Dug(Action<string, string, string, Color> note)
    {
        if (region == Lore.SouthernIce && V.TruthTold) note("truth", "The clans know what Golds are.", $"The truth\nSomebody has told the Obsidians that Golds are no gods. {(V.Me.Freed ? "They follow you by choice." : "They will never raise a war band for you.")}", V.Me.Freed ? Ui.Good : Ui.Warn);
        if (!V.IsMine(region) || Here.CrueltyEnds < V.Turn || Balance.CrueltyOf(Here.Cruelty) is not { } m) return;
        note(m.Key, $"{m.Name}, until turn {Here.CrueltyEnds}", $"{m.Name}\n{m.Text}\nThe mines dig {WindowParts.Percent(m.More)} more helium-3. Every turn there is a {WindowParts.Percent(Balance.CrueltyRisk(V.Me, m))} chance that it comes out.", Ui.Warn);
    }
    /// <summary>Three ways to dig more that nobody talks about. They stay folded, because no House needs them.</summary>
    void Drive()
    {
        if (!Balance.Digs(region, Here.Mines) || Here.CrueltyEnds >= V.Turn && Here.Cruelty != "") return;
        bool open = grim || planned.Any(o => o.Kind == OrderKind.Cruelty && o.Region == region); var fold = new RowButton(() => { grim = !open; Rebuild(); }, "Cruel means\nMore helium-3 for some turns, and a chance every turn that all of Mars hears how. Refugees go to the Rising either way.", height: 48);
        into = body.Add(Kit.Col(0)); into.Add(fold); var head = fold.Row; head.Add(Kit.Icon("cruelty", 24, Ui.Bad)); var words = head.Add(Kit.Col(-1)).Grow().Mid(); words.Add(Kit.Label("Cruel means", 16, Ui.Text, Ui.Medium)); words.Add(Kit.Label("More helium-3, at a risk", 14, Ui.Dim)); head.Add(new Chevron { Down = open }); if (!open) return;
        var others = planned.Where(x => x.Kind != OrderKind.Cruelty).ToList(); double Dug(List<Order> plan) => Balance.IncomeOf(Hud.Paying(V, Hud.Ahead(V, plan).Me), V.Mine.Select(r => (r.Id, r.Mines, r.Markets, r.Troops ?? 0)), V.Pace).Helium; double now = Dug(others);
        foreach (var m in Balance.Cruelties)
        {
            var o = new Order(OrderKind.Cruelty) { Region = region, Key = m.Key }; double more = Dug([.. others, o]) - now;
            Act(m.Key, m.Name, $"+{more:0.#} helium-3 for {m.Turns} turns, {WindowParts.Percent(Balance.CrueltyRisk(V.Me, m))} a turn to be found out", o,
                $"{m.Text}\n{(m.Relief > 0 ? $"The Rising here −{m.Relief:0} at once, and a strike ends.\n" : "")}If it comes out: Red loyalty −{Balance.ScandalRed:0}, standing −{Balance.Shame(V.Me.Id, Balance.ScandalShame):0.#}, and the Rising +{Balance.ScandalHere:0} here and +{Balance.ScandalElsewhere:0} in your other provinces. A cunning Politico keeps it quiet for longer.");
        }
    }

    /// <summary>The war bands of the Southern Ice.</summary>
    void Obsidians()
    {
        if (region != Lore.SouthernIce) return; var me = V.Me; double one = me.Freed ? Balance.FreeStrength : Balance.BandStrength;
        Act("warband", "Raise a band of Obsidians", $"All your troops fight {one * 100:0.#}% better. {me.Obsidians} of {Balance.MostBands} follow you", new Order(OrderKind.Recruit) { Region = region, Amount = 1, Key = "obsidians" },
            $"They are few, and each of them is worth many. A war band guards no province. It goes wherever your legions fight.\nRed fear +{Balance.BandFear:0}, Gray loyalty −{Balance.BandGray:0}." + (me.Freed ? "\nThey know that you are no god, and stay by choice." : "\nThey follow you for as long as they believe that Golds are gods. Anyone with informants here can tell them the truth."));
    }
    /// <summary>The truth about Golds, for the clans of the ice.</summary>
    void Truth()
    {
        if (region != Lore.SouthernIce || V.TruthTold) return; var o = new Order(OrderKind.Truth) { Region = region }; bool trusted = V.Me.Mood(Rules.Color.Red).Loyalty >= Balance.TruthTrust;
        if (V.IsMine(region)) Act("truth", "Tell them that you are no god", $"They stay by choice and fight better. Gold loyalty −{Balance.TruthOwnGold:0}", o, $"Your war bands then make your troops {Balance.FreeStrength * 100:0.#}% better each, not {Balance.BandStrength * 100:0.#}%, and nobody can take them from you with the truth. Obsidians who follow other Houses leave them.\nRed loyalty +{Balance.TruthRed:0}. The Golds will be furious.");
        else Act("truth", "Tell them that Golds are no gods", $"{WindowParts.Percent(Balance.TruthChance(V.Me))} that they believe you. Then they follow {(trusted ? "you" : "the Rising")}", o,
            $"The clans leave their master, and every war band leaves the House it serves. {(trusted ? $"Your Reds are at {Balance.TruthTrust:0} loyalty or more, so the clans believe that you mean it, and join you." : $"Your Reds are below {Balance.TruthTrust:0} loyalty. The clans will ask about them, and join the Rising.")}\nGold loyalty −{Balance.TruthGold:0}, Red loyalty +{Balance.TruthRed:0}.\nIf they laugh, the voice is traced to you, and their master has a just cause for war.");
    }
}
