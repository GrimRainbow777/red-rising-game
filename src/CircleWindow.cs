using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>The three offices of the House side by side, each with what it gives and the person who holds it, and below them the lancer in waiting.</summary>
public sealed class CircleWindow : GameWindow
{
    public override string Title => "Inner circle";
    public override string Icon => "circle";
    public override Vector2 Size => new(1260, V.Me.Lancer == null ? 850 : 880);
    PlayerView V => Game.V;

    readonly List<string> heard = [];
    /// <summary>What somebody in the circle says now. No two of them use the same words.</summary>
    string? Say(Person p, params string[] extra) { var line = Speech.Say("window Circle", Speech.OfCircle(V, p, extra), p.Id, V.Turn, 0, heard); if (line != null) heard.Add(line); return line; }

    public override void Build(Container body)
    {
        heard.Clear(); var col = body.Add(Kit.Col(14)); if (V.Me.Lancer == null) col.Add(Kit.Label($"You rule through three people. Below {Balance.Breaking} loyalty, any of them may betray you.", 16, Ui.Dim, wrap: true));
        var row = col.Add(Kit.Row(16)).Grow(true, true); foreach (var o in Enum.GetValues<Office>()) Place(row, o, V.Me.Circle.Find(p => p.Office == o));
        if (V.Me.Lancer is { } p) Waiting(col, p); else col.Add(Line("recruit", "Nobody waits for an office. Now and then somebody with great talent and no name kneels in your hall.", Ui.Dim, tip: "The lancer in waiting\nAccept such an oath, and the lancer steps in at once when somebody in the circle falls or leaves. You can also give them an office yourself. The old families do not like it."));
    }

    /// <summary>The fourth place: a lancer without an office. One click puts them into any of the three.</summary>
    void Waiting(Container col, Person p)
    {
        col.Add(Sheet(out var c, 12, gap: 8)); var row = c.Add(Kit.Row(16)); row.Add(Portrait.Of(p, V.Me.Id, 84)); var about = row.Add(Kit.Col(1)).Mid().Min(330);
        about.Add(Kit.Label(p.Name, 19, Ui.Text, Ui.Semi, wrap: true)); about.Add(new RichBox()).Tip($"The lancer in waiting\nSteps in at once when somebody in the circle falls or leaves.\n{p.Trait}. {Lore.TraitText(p.Trait)}\nWants to be {p.Wants}. Loses {-p.Feels(Balance.WaitingDrift(V.Pace)):0.0} loyalty each turn without an office, and leaves below {Balance.Breaking}.").Add(Kit.Label($"Lancer in waiting. {p.Trait}, wants to be {p.Wants}", 15, Ui.Dim, wrap: true)).Quiet();
        about.Said(Say(p), Ui.Accent, "", 14);
        var skills = about.Add(Kit.Row(6)); foreach (var (name, icon, _, of) in Skills) { var s = skills.Add(new RichBox()).Tip($"{name} {of(p)}\nOut of 10.").Add(Kit.Row(4)).Quiet(); s.Add(Kit.Icon(icon, 16, of(p) >= 8 ? Ui.Accent : Ui.Dim)); s.Add(Kit.Label($"{of(p)}", 17, of(p) >= 8 ? Ui.Text : Ui.Dim, Ui.CondSemi)).Quiet(); skills.Add(Kit.Gap(4)); }
        skills.Add(Kit.Icon("loyalty", 16, p.Loyalty < 40 ? Ui.Warn : Ui.Good)); skills.Add(Kit.Label($"Loyalty {p.Loyalty:0}", 15, p.Loyalty < 40 ? Ui.Warn : Ui.Dim));
        var acts = row.Add(new GridContainer { Columns = 2 }).Grow().Mid(); acts.AddThemeConstantOverride("h_separation", 8); acts.AddThemeConstantOverride("v_separation", 6);
        foreach (var o in Enum.GetValues<Office>()) { var box = acts.Add(Kit.Col(0)).Grow(); Raise(box, p, o); } Reward(acts.Add(Kit.Col(0)).Grow(), p);
    }
    void Raise(Container c, Person p, Office to)
    {
        var old = V.Me.Holder(to); var order = new Order(OrderKind.Appoint) { Person = p.Id, Office = to }; double loss = old?.Feels(Balance.BenchedMood(old, to)) ?? 0;
        string tip = old == null ? $"{p.Name} takes the empty office." : $"{p.Name} takes the office, and {old.Name} becomes the lancer in waiting."; if (to == Office.Imperator) tip += $"\nTroop strength goes from {Percent(Balance.TroopQuality(V.Me))} to {Percent(Balance.TroopQuality(Hud.Ahead(V, [order]).Me))}.";
        c.Add(Game.Order("appoint", $"Make {to}", $"Loyalty {p.Feels(Balance.RaisedMood):+0;−0}" + (old == null ? "" : $", {FirstName(old)} {loss:+0;−0}"), order, tip));
    }

    void Place(Container row, Office o, Person? p)
    {
        row.Add(Sheet(out var c, 16, gap: V.Me.Lancer == null ? 10 : 8)).Grow(true, true);
        var head = c.Add(new RichBox()).Min(0, 64).Tip($"{o}\n{Lore.OfficeText(o)}\n{Gift(o).Tip}").Add(Kit.Row(12)).Quiet(); head.Add(Kit.Badge(IconOf(o), Ui.Accent, 44));
        var name = head.Add(Kit.Col(-1)).Quiet().Grow().Mid(); name.Add(Kit.Label(o.ToString(), 21, Ui.Text, Ui.Semi)).Quiet(); name.Add(Kit.Label(Lore.OfficeText(o).Split(". ")[0] + ".", 15, Ui.Dim, wrap: true)).Quiet();
        var gift = head.Add(Kit.Col(-3)).Quiet().Mid(); Right(gift.Add(Kit.Label(Gift(o).Value, 24, Ui.Text, Ui.CondBold))); Right(gift.Add(Kit.Label(Gift(o).Caption, 14, Ui.Dim, Ui.Cond)));
        c.Add(Kit.Rule(Ui.Line)); if (p == null) Empty(c, o); else Someone(c, p);
    }
    static void Right(Label l) { l.HorizontalAlignment = HorizontalAlignment.Right; l.Quiet(); }

    /// <summary>What an office gives the House at this moment.</summary>
    (string Value, string Caption, string Tip) Gift(Office o)
    {
        switch (o)
        {
            case Office.Imperator: return (Percent(Balance.TroopQuality(V.Me)), "troop strength", "Troop strength multiplies every legion in battle. It rises with Command, and it falls when Golds or Grays hold back.");
            case Office.Politico: int n = Balance.InformantTurns(V.Me); return ($"{n} turns", "of informants' reports", "That is how long informants keep reporting. Cunning also makes your bribes work better and rivals' bribes work worse.");
            default:
                var champions = V.Rivals.Where(r => r.Alive).Select(r => (r.Id, Heir: r.Circle.Serving(Office.Heir))).Where(x => x.Heir != null).ToList();
                int beaten = V.Me.Holder(Office.Heir) is { } mine ? champions.Count(x => Balance.DuelChance(V.Me.Id, mine, x.Id, x.Heir!) >= .505) : 0;
                return ($"{beaten} of {champions.Count}", "rivals likely beaten", "Your Heir fights every duel. This counts the rival champions they would beat more often than not.");
        }
    }

    void Empty(Container c, Office o)
    {
        var niche = c.Add(Portrait.Of(null, V.Me.Id, 108)); niche.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; var l = c.Add(Kit.Label($"Nobody holds this office. Someone else can be made {o}.", 16, Ui.Dim, wrap: true)); l.HorizontalAlignment = HorizontalAlignment.Center;
    }

    void Someone(Container c, Person p)
    {
        var top = c.Add(Kit.Row(16)); top.Add(Portrait.Of(p, V.Me.Id, 108)); var about = top.Add(Kit.Col(6)).Grow().Mid();
        about.Add(Kit.Label(p.Name, 20, Ui.Text, Ui.Semi, wrap: true));
        bool content = p.Office == p.Wants; about.Add(Line(content ? "check" : IconOf(p.Wants), content ? "Has the office they want" : $"Wants to be {p.Wants}", content ? Ui.Good : Ui.Warn, content ? Ui.Good : Ui.Warn));
        about.Add(Kit.Label($"{p.Trait}. {Lore.TraitText(p.Trait)}", 15, Ui.Dim, wrap: true));

        string[] fight = Game.Orders.Any(o => o.Kind == OrderKind.Duel && o.Choice == Balance.ToTheDeath) && p.Office == Office.Heir ? ["death"] : []; c.Said(Say(p, fight), Ui.Accent);
        var skills = c.Add(new GridContainer { Columns = 4 }); skills.AddThemeConstantOverride("h_separation", 8); skills.AddThemeConstantOverride("v_separation", 2);
        foreach (var (name, icon, office, of) in Skills)
        {
            // The skill their office calls for is lit. The others only matter if they change places.
            bool key = office == p.Office; skills.Add(Kit.Icon(icon, 16, key ? Ui.Accent : Ui.Dim)); skills.Add(Kit.Label(name, 15, key ? Ui.Text : Ui.Dim)).Min(76);
            skills.Add(new Meter(of(p) * 10, key ? Ui.Accent : Ui.Dim.Darkened(.25f), 5)).Grow(); skills.Add(Kit.Label($"{of(p)}", 17, key ? Ui.Text : Ui.Dim, Ui.CondSemi)).Min(20).HorizontalAlignment = HorizontalAlignment.Right;
        }
        Loyalty(c.Add(Kit.Col(6)), p);

        if (p.GuestOf >= 0) { Away(c, p); return; }
        c.Add(Kit.Spring()).Grow(false, true); var acts = c.Add(Kit.Col(6)); Reward(acts, p); foreach (var o in Enum.GetValues<Office>().Where(x => x != p.Office)) Appoint(acts, p, o);
    }

    /// <summary>Somebody who lives with another House as a pledge can do nothing here, and nothing can be done for them.</summary>
    void Away(Container c, Person p)
    {
        var host = V.Rival(p.GuestOf)!; c.Add(Line("circle", $"Lives with {Game.HouseName(p.GuestOf)} as a guest. " + (host.Relation == Relation.Truce ? $"The truce holds until turn {host.TruceEnds}. After that they come home." : "The truce is over, and they are still there."), host.Relation == Relation.War ? Ui.Bad : Ui.Warn, size: 16));
        c.Add(Line("fear", p.Office switch { Office.Imperator => "Nobody commands your legions until then.", Office.Politico => "Nobody guards your secrets until then.", _ => "Nobody fights your duels until then." }, Ui.Dim, Ui.Dim, 16));
    }

    void Loyalty(Container c, Person p)
    {
        double drift = Odds.Drift(V, p); var tone = p.Loyalty < Balance.Breaking ? Ui.Bad : p.Loyalty < 40 ? Ui.Warn : Ui.Good;
        var box = c.Add(new RichBox()).Tip($"Loyalty {p.Loyalty:0} of 100\nBelow {Balance.Breaking}, there is a {Percent(Balance.BetrayalChance(V.Pace))} chance of betrayal each turn.\nHolding the office they want keeps them loyal. Duels won and rewards help. Rivals can bribe them.").Add(Kit.Col(4)).Quiet();
        var (icon, text, color) = Outlook(p, drift); var row = box.Add(Kit.Row(8)).Quiet(); row.Add(Kit.Icon("loyalty", 18, tone)); row.Add(Kit.Label("Loyalty", 16)).Quiet(); row.Add(Kit.Spring());
        if (Math.Abs(drift) >= .05) row.Add(Kit.Label($"{drift:+0.0;−0.0} each turn", 15, drift < 0 && color != Ui.Good ? color : Ui.Dim, Ui.Cond)).Quiet(); row.Add(Kit.Label($"{p.Loyalty:0}", 22, tone, Ui.CondBold)).Quiet();
        box.Add(new Meter(p.Loyalty, tone, 8, Balance.Breaking)).Quiet(); if (p.GuestOf < 0) c.Add(Line(icon, text, color, color == Ui.Good ? Ui.Dim : color));
    }
    /// <summary>The one thing the player should know about this person's loyalty now.</summary>
    (string Icon, string Text, Color Tone) Outlook(Person p, double drift)
    {
        if (Balance.MayBetray(p)) return ("fear", "May betray you on any turn. " + p.Office switch { Office.Imperator => "Half of your largest garrison would go along.", Office.Politico => "Half of your influence and every secret would go along.", _ => "It would cost you standing and the trust of your Golds." }, Ui.Bad);
        if (p.Loyalty < Balance.Breaking) return ("fear", "Only devotion keeps them here. It ends at 0.", Ui.Bad);
        if (drift >= 0) return ("check", p.Office == p.Wants ? "Safe, and growing on its own." : "Safe. It does not wear away on its own.", Ui.Good);
        if (p.Trait == Trait.Patient) return ("check", $"Wears away, but patience stops the fall near {Balance.PatientBelow:0}.", Ui.Good);
        int turns = (int)Math.Ceiling((p.Loyalty - Balance.Breaking) / -drift); if (turns > V.Turns - V.Turn) return ("check", "Wears away, but will last until the match ends.", Ui.Good);
        return ("endturn", $"Falls below {Balance.Breaking} in about {Count(turns, "turn", "turns")} if nothing changes.", turns <= 10 ? Ui.Warn : Ui.Dim);
    }

    void Reward(Container c, Person p)
    {
        var others = V.Me.Everyone.Where(x => x != p).Select(x => $"{FirstName(x)} {Odds.Reward(x, false):+0;−0}");
        c.Add(Game.Order("reward", "Reward", $"Loyalty {p.Loyalty:0} to {Math.Min(100, p.Loyalty + Odds.Reward(p, true)):0}", new Order(OrderKind.Reward) { Person = p.Id }, $"A public honor for {p.Name}. The others notice, and it costs a little of their loyalty: {string.Join(", ", others)}."));
    }
    void Appoint(Container c, Person p, Office to)
    {
        var old = V.Me.Circle.Find(x => x.Office == to); var (gain, loss) = Odds.Appoint(p, to, old); string tip = old == null ? $"{p.Name} takes the empty office." : $"{p.Name} and {old.Name} change places. Whoever loses an office they wanted will resent it.";
        var order = new Order(OrderKind.Appoint) { Person = p.Id, Office = to }; string Strength(params Order[] orders) => Percent(Balance.TroopQuality(Hud.Ahead(V, orders).Me));
        if (to == Office.Imperator || p.Office == Office.Imperator) tip += $"\nTroop strength goes from {Strength()} to {Strength(order)}.";
        c.Add(Game.Order("appoint", $"Make {to}", $"Loyalty {gain:+0;−0}" + (old == null ? "" : $", {FirstName(old)} {loss:+0;−0}"), order, tip));
    }
}
