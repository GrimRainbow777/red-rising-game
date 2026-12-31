using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>The people the House rules through, as a gallery of portraits. The halo of ticks around each is their loyalty, and what can be done with them stands below in one grid.</summary>
public sealed class CircleWindow : GameWindow
{
    public override string Title => "Inner circle";
    public override string Icon => "circle";
    public override string Note => $"Below {Balance.Breaking} loyalty, whoever is not devoted may betray you.";
    public override Vector2 Size => new(V.Me.Lancer == null ? 1400 : 1540, 860);
    PlayerView V => Game.V;

    /// <summary>The width of one place in the gallery and of its portrait.</summary>
    int room, face; const int Gap = 22;
    /// <summary>Beside the card of the tutorial the dials move below the picture.</summary>
    bool tight;
    readonly List<string> heard = [];
    /// <summary>What somebody in the circle says now. No two of them use the same words.</summary>
    string? Say(Person p, params string[] extra) { var line = Speech.Say("window Circle", Speech.OfCircle(V, p, extra), p.Id, V.Turn, 0, heard); if (line != null) heard.Add(line); return line; }

    public override void Build(Container body)
    {
        int places = V.Me.Lancer == null ? 3 : 4; float wide = Math.Min(Size.X, Game.Size.X - Game.Aside - 40) - 58; room = (int)((wide - (places - 1) * (2 * Gap + 1)) / places); tight = room < 300; face = Math.Clamp(room - (tight ? 44 : 110), 112, tight ? 156 : places == 4 ? 174 : 220) / 2 * 2;
        heard.Clear(); var all = body.Add(Kit.Col(6)).Grow(true, true); var row = all.Add(Kit.Row(Gap)).Grow(true, true); bool first = true;
        VBoxContainer Next() { if (!first) row.Add(new ColorRect { Color = Ui.Faint }.Quiet()).Min(1); first = false; return row.Add(Kit.Col(tight ? 6 : 9)).Grow(true, true); }
        foreach (var o in Enum.GetValues<Office>()) Place(Next(), o, V.Me.Circle.Find(p => p.Office == o)); if (V.Me.Lancer is { } waiting) Waiting(Next(), waiting);
        if (V.Me.Ties.Count > 0 && Game.Aside == 0) Ties(all);
    }

    // ------------------------------------------------------------ what lies between them

    /// <summary>One line for every two of them: who, how they stand, why, and what it does to their loyalty.</summary>
    void Ties(Container body)
    {
        var row = body.Add(Kit.Row(2 * Gap + 1)).Min(0, 42);
        foreach (var t in V.Me.Ties)
        {
            if (V.Me.Circle.Find(p => p.Id == t.A) is not { } a || V.Me.Circle.Find(p => p.Id == t.B) is not { } b) continue; var (icon, word, tone) = Stand(t); string drift = Odds.Tied(V, t, a, b).Replace(" loyalty", "");
            var box = row.Add(new RichBox()).Grow().Tip(Told(a, b, t)); var line = box.Add(Kit.Row(10)).Quiet(); line.Add(Kit.Icon(icon, 24, tone)).Quiet(); var words = line.Add(Kit.Col(1)).Quiet().Grow().Mid();
            var top = words.Add(Kit.Row(8)).Quiet(); top.Add(Kit.Label($"{FirstName(a)} and {FirstName(b)}", 16, Ui.Text, Ui.Semi)).Quiet(); top.Add(Kit.Label(word, 16, tone, Ui.Medium)).Quiet(); if (drift != "") top.Add(Kit.Label(drift, 15, Ui.Dim, Ui.Cond)).Quiet();
            words.Add(Kit.Label(Balance.TieWhy(a, b, t), 15, Ui.Dim, wrap: true)).Quiet();
        }
    }
    static (string Icon, string Word, Color Tone) Stand(Tie t) => Balance.Between(t.Value) switch
    {
        Bond.Rift => ("rivals", "quarrel", Ui.Bad), Bond.Strained => ("rivals", "are on bad terms", Ui.Warn), Bond.Friends => ("circle", "are friends", Ui.Good), Bond.Warm => ("circle", "get along well", Ui.Good), _ => ("circle", "work together", Ui.Dim),
    };
    string Told(Person a, Person b, Tie t)
    {
        double by = Balance.TieGrowth(a, b, t.Value, V.Pace); string turn = by == 0 ? a.GuestOf >= 0 || b.GuestOf >= 0 ? "Nothing changes between them while one of them lives with another House." : "It does not change on its own now." : $"It {(by > 0 ? "grows" : "falls")} by {Math.Abs(by):0.0#} each turn.";
        return $"{FirstName(a)} and {FirstName(b)}\nWhat lies between them stands at {t.Value:0;−0}, from −100 to 100. {turn}\n{Balance.TieWhy(a, b, t)}\nAt {Balance.RiftAt:0;−0} two people quarrel: {(V.Me.Id == HouseId.Telemanus ? "in your House that costs no loyalty, but" : "both lose loyalty each turn, and")} they may ask you to take a side. At {Balance.FriendsAt:0} they are friends: both gain loyalty, and each of them mourns when the other dies or leaves.\nEnvy for an office drives two people apart. Time brings the others together.";
    }

    // ------------------------------------------------------------ one place in the gallery

    void Head(Container c, string icon, string name, string duty, string tip, string value = "", string caption = "")
    {
        var row = c.Add(new RichBox()).Min(0, 44).Tip(tip).Add(Kit.Row(10)).Quiet(); row.Add(Kit.Icon(icon, 30, Ui.Text)); var words = row.Add(Kit.Col(0)).Quiet().Grow().Mid(); words.Add(Kit.Label(name, 18, Ui.Text, Ui.Title)).Quiet(); words.Add(Kit.Label(duty, 14, Ui.Dim, wrap: true)).Quiet();
        if (value != "") { var gift = row.Add(Kit.Col(-3)).Quiet().Mid(); gift.Add(Kit.Label(value, 24, Ui.Text, Ui.CondBold)).Right(); gift.Add(Kit.Label(caption, 14, Ui.Dim, Ui.Cond)).Right(); }
        c.Add(Kit.Ticks());
    }
    void Place(Container c, Office o, Person? p)
    {
        var (value, caption, tip) = Gift(o); Head(c, IconOf(o), o.ToString(), Duty(o), $"{o}\n{Lore.OfficeText(o)}\n{tip}", value, caption); if (p == null) Empty(c, o); else Someone(c, p);
    }
    static string Duty(Office o) => o switch { Office.Imperator => "Leads your legions", Office.Politico => "Advises and warns you", _ => "Fights your duels" };

    /// <summary>What an office gives the House at this moment.</summary>
    (string Value, string Caption, string Tip) Gift(Office o)
    {
        switch (o)
        {
            case Office.Imperator: return (Percent(Balance.TroopQuality(V.Me)), "troop strength", "Troop strength multiplies every legion in battle. It rises with Command, and it falls when Golds or Grays hold back.");
            case Office.Politico: int n = Balance.InformantTurns(V.Me); return (Count(n, "turn", "turns"), "of reports", "That is how long informants keep reporting. Cunning also makes your bribes work better and rivals' bribes work worse.");
            default:
                var champions = V.Rivals.Where(r => r.Alive).Select(r => (r.Id, Heir: r.Circle.Serving(Office.Heir))).Where(x => x.Heir != null).ToList();
                int beaten = V.Me.Holder(Office.Heir) is { } mine ? champions.Count(x => Balance.DuelChance(V.Me.Id, mine, x.Id, x.Heir!) >= .505) : 0;
                return ($"{beaten} of {champions.Count}", "rivals are weaker", "Your Heir fights every duel. This counts the rival champions they would beat more often than not.");
        }
    }

    /// <summary>The picture with its halo, the name on silver, and the three instruments beside it.</summary>
    void Picture(Container c, Person p, Office? key)
    {
        var tone = Trust(p); var row = Stand(c); row.Add(new Arch(Portrait.Of(p, V.Me.Id, face), face, p.Loyalty / 100, tone, Balance.Breaking / 100.0).Named(tight ? FirstName(p) : p.Name, face < 200 ? 15 : 17)).Tip(About(p)); Container dials = tight ? c.Add(Kit.Row(8)) : row.Add(Kit.Col(face > 240 ? 12 : 4)).Mid(); if (dials is HBoxContainer line) line.Alignment = BoxContainer.AlignmentMode.Center;
        // The skill their office calls for is lit. The others only matter if they change places.
        foreach (var (name, icon, office, of) in Skills) { bool lit = key == office || key == null && of(p) >= 8; dials.Add(new Dial(icon, name, of(p), lit, $"{name} {of(p)}\nOut of 10. {Use(office)}", tight ? 21 : room - face < 116 ? 23 : 31)); }
    }
    HBoxContainer Stand(Container c) { var row = c.Add(Kit.Row(room - face > 130 ? 20 : 12)); row.Alignment = BoxContainer.AlignmentMode.Center; return row; }
    static string Use(Office o) => o switch { Office.Imperator => "Makes your legions stronger while they are Imperator.", Office.Politico => "Decides about bribes and informants while they are Politico.", _ => "Decides your duels while they are Heir." };
    string About(Person p) => $"{p.Name}\nLoyalty {Hud.Points(p.Loyalty)} of 100. The ticks around the arch show it.\n{(p == V.Me.Lancer ? $"Below {Balance.Breaking} they leave your House." : p.Trait == Trait.Devoted ? "They will not betray you while any of it is left." : $"Below {Balance.Breaking}, there is a {Percent(Balance.BetrayalChance(V.Pace))} chance of betrayal each turn.")}\nHolding the office they want keeps them loyal. Duels won and rewards help. Rivals can bribe them." + (p.Office == Office.Politico && p != V.Me.Lancer ? "\nThe less loyal they are, the less your Politico tells you." : "");

    void Empty(Container c, Office o)
    {
        // The arch stands where it stands in the other places, with room for the dials beside it.
        var row = Stand(c); var chair = Portrait.Of(null, V.Me.Id, face); chair.FlipH = o == Office.Politico; row.Add(new Arch(chair, face).Named("An empty chair", face < 200 ? 14 : 17, true)); if (!tight) row.Add(new Control().Quiet()).Min(room - face < 116 ? 62 : 68);
        // What that costs stands where the loyalty of the others stands.
        c.Add(Kit.Label(Lost(o), 17, Ui.Warn, Ui.Medium, true).Centred()).Min(60, tight ? 62 : 44); c.Add(Line("bad", Price(o), Ui.Warn, new("c9cbcf")));
        if (V.Me.Lancer == null && V.Me.Circle.All(p => p.GuestOf >= 0)) { if (o == Enum.GetValues<Office>().First(x => V.Me.Circle.All(p => p.Office != x))) c.Add(Prose("Now and then somebody with great talent and no name kneels in your hall. Take the oath, and they can sit here at once.", 15, Ui.Dim, 3).Centred()); return; }
        // Whoever could take it stands right below, the lancer first.
        c.Add(Kit.Spring()).Grow(false, true); var acts = Acts(c); if (o == Office.Politico) Ask(acts); if (V.Me.Lancer is { } waits) Raise(acts, waits, o, $"Make {FirstName(waits)} {o}"); foreach (var p in V.Me.Circle.Where(p => p.GuestOf < 0).OrderBy(p => p.Office)) Appoint(acts, p, o, $"Make {FirstName(p)} {o}");
    }
    /// <summary>What can be done with somebody: a list on hairlines at the foot of the place.</summary>
    static VBoxContainer Acts(Container c) { var acts = c.Add(Kit.Col(0)); acts.Add(Kit.Rule()); return acts; }
    string Price(Office o) => o switch
    {
        Office.Imperator => "Your legions fight as if somebody with a Command of 3 led them.",
        Office.Politico => "You hear only what everybody knows. Bribes against your people work better, yours work less, and informants report for a shorter time.",
        _ => $"You would have to refuse every duel, and that costs {Odds.Refusal(V.Me.Id):0} standing each time.",
    };
    static string Lost(Office o) => o switch { Office.Imperator => "Nobody commands your legions.", Office.Politico => "Nobody warns you.", _ => "Nobody fights your duels." };

    void Someone(Container c, Person p)
    {
        Picture(c, p, p.Office); string[] fight = Game.Orders.Any(o => o.Kind == OrderKind.Duel && o.Choice == Balance.ToTheDeath) && p.Office == Office.Heir ? ["death"] : []; Speaks(c, Say(p, fight));
        bool content = p.Office == p.Wants; Nature(c, p); Loyalty(c, p, content ? "" : $"Wants to be {p.Wants}. ");
        if (p.GuestOf >= 0) { Away(c, p); return; }
        c.Add(Kit.Spring()).Grow(false, true); var acts = Acts(c); if (p.Office == Office.Politico) Ask(acts); Reward(acts, p); foreach (var o in Enum.GetValues<Office>().Where(x => x != p.Office)) Appoint(acts, p, o);
    }
    /// <summary>The line under the picture always takes the same room, so that everything below stands on one height in all places.</summary>
    void Speaks(Container c, string? line)
    {
        float wide = line == null ? 0 : Ui.SerifItalic.GetStringSize(line, fontSize: 15).X; var l = Voice(line ?? "", wide > 1.75f * room ? 14 : 15); if (line == null) l.Text = ""; l.HorizontalAlignment = HorizontalAlignment.Center; l.VerticalAlignment = VerticalAlignment.Center; 
        // Two lines of nearly the same length look better than a long one with a single word below it.
        int side = wide > room && !tight ? (int)Math.Max(0, (room - wide * .58f - 34) / 2) : 0; c.Add(Kit.Pad(side, 0, side, 0)).Add(l).Min(60, tight ? 62 : 44);
    }
    void Nature(Container c, Person p) => c.Add(Lead(p.Trait + ".", Lore.Paced(Lore.TraitText(p.Trait), V.Pace))).Min(60, room < 380 ? 44 : 23);

    /// <summary>The fourth place: a lancer without an office. One click puts them into any of the three.</summary>
    void Waiting(Container c, Person p)
    {
        Head(c, "lancer", "Lancer", "Waits for an office", $"The lancer in waiting\nSteps in at once when somebody in the circle falls or leaves.\nLoses {-p.Feels(Balance.WaitingDrift(V.Pace)):0.0} loyalty each turn without an office, and leaves below {Balance.Breaking}.");
        Picture(c, p, null); Speaks(c, Say(p)); Nature(c, p); Loyalty(c, p, $"Wants to be {p.Wants}. ");
        c.Add(Kit.Spring()).Grow(false, true); var acts = Acts(c); Reward(acts, p); foreach (var o in Enum.GetValues<Office>()) Raise(acts, p, o);
    }
    void Raise(Container c, Person p, Office to, string title = "")
    {
        var old = V.Me.Holder(to); var order = new Order(OrderKind.Appoint) { Person = p.Id, Office = to }; double loss = old?.Feels(Balance.BenchedMood(old, to)) ?? 0;
        string tip = V.Me.Circle.Find(x => x.Office == to && x.GuestOf >= 0) is { } away ? $"{away.Name} holds this office and lives with another House." : old == null ? $"{p.Name} takes the empty office." : $"{p.Name} takes the office, and {old.Name} becomes the lancer in waiting."; if (to == Office.Imperator) tip += $"\nTroop strength goes from {Percent(Balance.TroopQuality(V.Me))} to {Percent(Balance.TroopQuality(Hud.Ahead(V, [order]).Me))}.";
        c.Add(Game.Slim(IconOf(to), title == "" ? $"Make {to}" : title, Moods(p.Feels(Balance.RaisedMood), old, loss), order, tip, room));
    }

    /// <summary>Somebody who lives with another House as a pledge can do nothing here, and nothing can be done for them.</summary>
    void Away(Container c, Person p)
    {
        var host = V.Rival(p.GuestOf)!; c.Add(Kit.Spring()).Grow(false, true); if (p.Office == Office.Politico) Ask(c); c.Add(Sheet(out var card, 12, Ui.Ink(host.Id), gap: 8)); var row = card.Add(Kit.Row(14)); if (!tight) row.Add(Kit.Badge(host.Id, 58)); var words = row.Add(Kit.Col(2)).Grow().Mid();
        words.Add(Kit.Label($"A guest of {Game.HouseName(p.GuestOf)}", 17, Ui.Text, Ui.Semi, true)); words.Add(Kit.Label(host.Relation == Relation.Truce ? $"The truce holds until turn {host.TruceEnds}. After that they come home." : "The truce is over, and they are still there.", 15, host.Relation == Relation.War ? Ui.Bad : Ui.Dim, wrap: true));
        words.Add(Kit.Label(Lost(p.Office).TrimEnd('.') + " until then.", 15, Ui.Warn, wrap: true));
    }

    // ------------------------------------------------------------ loyalty

    void Loyalty(Container c, Person p, string wish)
    {
        bool waits = p == V.Me.Lancer; double drift = waits ? p.Feels(Balance.WaitingDrift(V.Pace)) : Odds.Drift(V, p); var tone = Trust(p); var (icon, text, color) = p.GuestOf >= 0 ? ("time", "It wears away while they live so far from home.", Ui.Dim) : waits ? Leaving(p, drift) : Outlook(p, drift); bool danger = color == Ui.Bad;
        var box = c.Add(new RichBox()).Tip(About(p)); var plate = box.Add(new PanelContainer()).Quiet(); plate.AddThemeStyleboxOverride("panel", Kit.Shared($"loyalty {danger}", () => { var s = Ui.Box(danger ? new Color(Ui.Bad, .13f) : Colors.Transparent, 0, danger ? new Color(Ui.Bad, .55f) : null); if (!danger) { s.BorderColor = Ui.Faint; s.BorderWidthTop = 1; } s.ContentMarginLeft = s.ContentMarginRight = danger ? 10 : 0; s.ContentMarginTop = 9; s.ContentMarginBottom = 5; return s; }));
        var words = plate.Add(Kit.Col(2)).Quiet().Min(0, 66); var row = words.Add(Kit.Row(8)).Quiet(); row.Add(Kit.Icon("loyalty", 18, tone)); row.Add(Kit.Label("Loyalty", 16, null, Ui.Medium)).Quiet(); row.Add(Kit.Label(Hud.Points(p.Loyalty), 22, tone, Ui.CondBold)).Quiet(); row.Add(Kit.Spring());
        if (Math.Abs(drift) >= .05) row.Add(Kit.Label($"{drift:+0.0;−0.0} each turn", 15, drift < 0 && color != Ui.Good ? color : Ui.Dim, Ui.Cond)).Quiet();
        var say = words.Add(Kit.Row(8)).Quiet(); var i = say.Add(Kit.Icon(icon, 16, color)); i.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; i.CustomMinimumSize = new(16, 21); say.Add(Lead(wish.Trim(), text, 15, Ui.Warn, color == Ui.Good ? null : color));
    }
    (string Icon, string Text, Color Tone) Leaving(Person p, double drift)
    {
        int turns = (int)Math.Ceiling((p.Loyalty - Balance.Breaking) / Math.Max(.01, -drift)); if (turns <= 0) return ("warning", "Leaves on any turn now. Give them an office.", Ui.Bad);
        return turns > V.Turns - V.Turn ? ("check", "Will wait until the match ends.", Ui.Good) : ("time", $"Leaves in about {Count(turns, "turn", "turns")} without an office.", turns <= 10 ? Ui.Warn : Ui.Dim);
    }
    /// <summary>The one thing the player should know about this person's loyalty now.</summary>
    (string Icon, string Text, Color Tone) Outlook(Person p, double drift)
    {
        if (Balance.MayBetray(p)) return ("betray", "May betray you on any turn. " + p.Office switch { Office.Imperator => "Half of your largest garrison would go along.", Office.Politico => "Half of your influence and every secret would go along.", _ => "It would cost you standing and the trust of your Golds." }, Ui.Bad);
        if (p.Loyalty < Balance.Breaking) return ("warning", "Only devotion keeps them here. It ends at 0.", Ui.Bad);
        if (drift >= 0) return ("check", p.Office == p.Wants ? "Safe, and growing on its own." : "Safe. It does not wear away on its own.", Ui.Good);
        if (p.Trait == Trait.Patient) return ("check", $"Wears away, but patience stops the fall near {Balance.PatientBelow:0}.", Ui.Good);
        int turns = (int)Math.Ceiling((p.Loyalty - Balance.Breaking) / -drift); if (turns > V.Turns - V.Turn) return ("check", "Wears away, but will last until the match ends.", Ui.Good);
        return ("time", $"Falls below {Balance.Breaking} in about {Count(turns, "turn", "turns")} if nothing changes.", turns <= 10 ? Ui.Warn : Ui.Dim);
    }

    // ------------------------------------------------------------ what can be done with them

    /// <summary>What a change of office does to the loyalty of both. A narrow row leaves the first word out, the tooltip says all of it.</summary>
    static string Moods(double gain, Person? old, double loss) => $"Loyalty {gain:+0;−0}" + (old == null ? "" : $", {FirstName(old)} {loss:+0;−0}");

    /// <summary>The way to the council, which costs nothing. Without a Politico the steward answers.</summary>
    void Ask(Container c)
    {
        if (!Advice.Speaks(Game)) return; int open = Game.Warnings(); bool alone = Counsel.Speaker(V) == null;
        c.Add(new SlimRow("politico", alone ? $"Ask {Steward.Name}" : "Ask for counsel", open == 0 ? "" : Count(open, "warning", "warnings"), default, null, $"{(alone ? $"Ask {Steward.Name}\nYour steward tells you what everybody knows: " : "Ask for counsel\nYour Politico tells you ")}where your House stands, what threatens it, and what you could do now.\nIt costs nothing.\nKey: P", Game.AskCounsel, Game, room, false));
    }
    void Reward(Container c, Person p)
    {
        var others = V.Me.Everyone.Where(x => x != p).Select(x => $"{FirstName(x)} {Odds.Reward(x, false):+0;−0}"); string envy = string.Join(", ", V.Me.Circle.Where(x => x != p && V.Me.Tie(x.Id, p.Id) != null).Select(x => $"{FirstName(x)} {Balance.WatchedReward(x):+0;−0}")); if (envy != "") envy = $"\nIt also comes between {FirstName(p)} and the others: {envy}.";
        c.Add(Game.Row("reward", "Reward", (tight ? "" : "Loyalty ") + $"{Hud.Points(p.Loyalty)} to {Hud.Points(Math.Min(100, p.Loyalty + Odds.Reward(p, true)))}", new Order(OrderKind.Reward) { Person = p.Id }, $"A public honor for {p.Name}. The others notice, and it costs a little of their loyalty: {string.Join(", ", others)}.{envy}"));
    }
    void Appoint(Container c, Person p, Office to, string title = "")
    {
        var old = V.Me.Circle.Find(x => x.Office == to); var (gain, loss) = Odds.Appoint(p, to, old); string tip = old == null ? $"{p.Name} takes the empty office." : $"{p.Name} and {old.Name} change places. Whoever loses an office they wanted will resent it.";
        if (old != null && V.Me.Tie(p.Id, old.Id) is { } tie) tip += $"\nWhat lies between them goes from {tie.Value:0;−0} to {Math.Clamp(tie.Value + Balance.Swapped(p, old), -100, 100):0;−0}.";
        var order = new Order(OrderKind.Appoint) { Person = p.Id, Office = to }; string Strength(params Order[] orders) => Percent(Balance.TroopQuality(Hud.Ahead(V, orders).Me));
        if (to == Office.Imperator || p.Office == Office.Imperator) tip += $"\nTroop strength goes from {Strength()} to {Strength(order)}.";
        c.Add(Game.Slim(IconOf(to), title == "" ? $"Make {to}" : title, Moods(gain, old, loss), order, tip, room));
    }
}
