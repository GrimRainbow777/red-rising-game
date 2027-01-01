using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What the panel shows while no province is selected: the land of the player like a page of a register, the provinces that need care first.</summary>
public partial class SidePanel
{
    void Overview()
    {
        var land = V.Mine.ToList(); var mine = land.Select(r => (r.Id, Care: Care(r))).OrderBy(x => x.Care?.Rank ?? 9).ToList(); var urgent = mine.Where(x => x.Care != null).ToList();
        var page = top.Add(Kit.Col(4)); var title = page.Add(new RowButton(() => { folded = !folded; Rebuild(); }, folded ? "Show your provinces" : "Fold this list", height: 30, bare: true)).Row;
        title.Add(Kit.Label("Your provinces", 18, Ui.Text, Ui.Title)); title.Add(Kit.Label($"{mine.Count}", 21, Ui.Dim, Ui.CondSemi)).Grow();
        if (urgent.Count > 0) { title.Add(Kit.Icon("warning", 18, Ui.Warn)); title.Add(Kit.Label($"{urgent.Count}", 19, Ui.Warn, Ui.CondSemi)); }
        title.Add(new Chevron { Down = !folded }); if (folded) return;
        page.Add(Kit.Ticks()); int troops = land.Sum(r => r.Troops ?? 0), forts = land.Sum(r => r.Forts), mines = land.Sum(r => r.Mines), markets = land.Sum(r => r.Markets); var sums = Columns(top);
        void Sum(int n, string one, string many, string tip, bool last = false) => Column(sums, new Figure($"{n}", n == 1 ? one : many, tip, last: last));
        Sum(troops, "legion", "legions", $"Legions\nAll that stand in your provinces, {land.Sum(r => Free(r.Id))} of them without an order for this turn."); Sum(forts, "fort", "forts", "Forts\nAll that you have built or taken."); Sum(mines, "mine", "mines", "Mines\nAll that dig for you."); Sum(markets, "market", "markets", "Markets\nAll that trade for you.", true);

        // Whatever went wrong last turn stands here, so that nobody has to look for the reason. An order that came to nothing counts too, or legions would be home again without a word.
        var told = V.Me.News.Where(n => (n.Kind == NewsKind.Bad || n.Tale?.Tag is "turned back" or "refund") && n.Turn == V.Turn - 1).ToList();
        // What only this House knows about a battle follows the news that everyone heard. Of a duel only the price stands here, the rounds are on the HC.
        // Fleets meet over a whole world, so no province may lend them its picture.
        int At(Happening x) => x.Kind == HappeningKind.Fleet ? -1 : x.Region;
        string Whole(Happening x) { bool duel = x.Kind == HappeningKind.Duel; var more = told.Find(n => duel ? n.Text.Contains(Duels.Course) : n.Region >= 0 && n.Region == At(x)); if (more != null) told.Remove(more); return more == null ? x.Text : $"{x.Text} {(duel ? more.Text[..more.Text.IndexOf(Duels.Course, StringComparison.Ordinal)] : more.Text)}".TrimEnd(); }
        var bad = V.Happenings.Where(x => x.Kind != HappeningKind.Truce && x.Attacker != x.Defender && !(x.Kind == HappeningKind.Docks && x.Attacker == V.Seat) && x.Detail is not ("sent" or "home") && (x.Success ? x.Defender : x.Attacker) == V.Seat).Select(x => (Text: Whole(x), Region: At(x))).ToList(); bad.AddRange(told.Select(n => (n.Text, n.Region)).DistinctBy(n => n.Text));
        if (bad.Count > 0 && !V.Over)
        {
            // What happened stands first, and what it meant below it.
            var part = Group("Bad news from last turn");
            foreach (var (text, place) in bad.TakeLast(4))
            {
                var row = part.Add(Kit.Pad(0, 7, RowButton.Air, 7)).Add(Kit.Row(10)); Control mark = place >= 0 ? Prospect.Print(place) : new NewsMark { Ink = Ui.Bad }; mark.SizeFlagsVertical = SizeFlags.ShrinkBegin; row.Add(mark); var words = row.Add(Kit.Col(1)).Grow(); int cut = text.IndexOf(": ", StringComparison.Ordinal);
                if (cut > 0) words.Add(Kit.Label(text[..cut], 15, Ui.Text, Ui.Semi, true)); words.Add(Kit.Label(cut > 0 ? GameScreen.Upper(text[(cut + 2)..]) : text, 14, cut > 0 ? Ui.Dim : Ui.Text, wrap: true)); part.Add(Kit.Rule());
            }
            if (bad.Count > 4) part.Add(Kit.Pad(RowButton.Air, 7, RowButton.Air, 0)).Add(Kit.Label($"{bad.Count - 4} more on the HC.", 14, Ui.Dim, wrap: true));
        }
        // Whoever holds land on several worlds also reads where each province lies.
        Honors(); var targets = Reach(); bool wide = land.Select(r => WorldOf(r.Id)).Distinct().Skip(1).Any();
        if (urgent.Count > 0) List("Needs attention", [], urgent.Select(x => (x.Id, x.Care!.Value.Words, x.Care!.Value.Tone, x.Care!.Value.Foe)));
        if (targets.Count > 0) List("Within reach", [("Chance", 60)], targets.Select(x => (x.Id, $"{x.Odds * 100:0}%", Tone(x.Least), V.Regions[x.Id].Owner)));
        if (mine.Count > urgent.Count) List(urgent.Count > 0 ? "All quiet" : "Yours", [("Rising", 56), ("Legions", 60)], mine.Where(x => x.Care == null).Select(x => (x.Id, $"{Free(x.Id)}", Free(x.Id) == 0 ? Ui.Mute : Ui.Text, V.Seat)));

        void List(string name, (string Name, int Wide)[] heads, IEnumerable<(int Id, string Words, Color Tone, int Who)> items)
        {
            var all = items.ToList(); bool marked = all.Any(x => x.Who != V.Seat); var col = Group(name, null, RowButton.Air, heads);
            foreach (var (id, words, tone, who) in all)
            {
                var row = col.Add(new RowButton(() => { if (!V.IsMine(id)) Aim(id); else if (mine.Find(x => x.Id == id).Care is { } care) Tend(id, care.Foe != V.Seat || care.Words == Bare); else Game.Select(id, true); }, $"^{Place(id)}\n{Lore.Of(WorldOf(id)).Name}, {char.ToLower(Lore.Regions[id].Kind[0])}{Lore.Regions[id].Kind[1..]}. {(V.IsMine(id) && who != V.Seat ? Danger(id) : V.IsMine(id) ? "Click to go there." : $"These are the odds when every free legion next door goes that you have helium-3 for.{(targets.Find(x => x.Id == id) is var t && t.Least < t.Odds - .01 ? $" If they bring in all that could still reach it in time, it is {t.Least * 100:0}%." : "")}")}", height: 34)).Flush().Row;
                row.Add(Prospect.Print(id)); if (marked) row.Add(OwnerBadge(who, 20, id)); row.Add(Kit.Label(Place(id), 15, Ui.Text, Ui.Medium)); row.Add(Entire(wide ? Lore.Of(WorldOf(id)).Name : "")).Grow(); bool plain = heads.Length == 2;
                if (plain) End(row, V.Regions[id].Rising is double x ? $"{Math.Floor(x):0}%" : "?", 56, V.Regions[id].Rising is double y ? Heat(y) : Ui.Mute); End(row, words, heads.Length == 0 ? 0 : heads[^1].Wide, tone, heads.Length == 0 ? 16 : 18);
            }
        }
    }
    /// <summary>What the staff makes of the danger to a province, for the tooltip of its row.</summary>
    string Danger(int id) { var (all, troops, _, fall) = Peril.To(Game, id); var said = Peril.All(Game, all, id, troops, fall); return said[(said.IndexOf('\n') + 1)..] + "\nClick to go there."; }
    /// <summary>A word that is there as a whole or not at all, for the place that is left between two others.</summary>
    static Label Entire(string text) { var l = Kit.Label(text, 14, Ui.Dim, Ui.Cond); l.ClipText = true; float need = Ui.Cond.GetStringSize(text, fontSize: 14).X; l.Resized += () => l.SelfModulate = new(1, 1, 1, l.Size.X + .5f >= need ? 1 : 0); return l; }
    /// <summary>A number or a few words that end at the right edge of a column.</summary>
    static Label End(Container row, string text, int wide, Color tone, int size = 17) { var l = row.Add(Kit.Label(text, size, tone, Ui.CondSemi)); l.HorizontalAlignment = HorizontalAlignment.Right; if (wide > 0) l.CustomMinimumSize = new(wide - 10, 0); return l; }

    /// <summary>Goes to a province that can be taken, and opens the attack there, even if somebody was just courted.</summary>
    public void Aim(int id) => Open(id, Tab.Attack);
    /// <summary>Goes to a province of the player and opens what helps there: the legions against an enemy, or the people against a strike and the Rising.</summary>
    public void Tend(int id, bool army) => Open(id, army ? Tab.Army : Tab.People);
    /// <summary>Goes to a province of the player and opens what can be built there.</summary>
    public void Raise(int id) => Open(id, Tab.Build);
    void Open(int id, Tab tab) { tabs[KindOf(id)] = tab; if (region == id) { Suggest(); Rebuild(true); } Game.Select(id, true); }
    const string Bare = "No legions";
    /// <summary>The provinces that the player could take this turn with the legions next door, the surest first. Least are the odds if the enemy brings in everything that is near.</summary>
    public List<(int Id, double Odds, double Least)> Reach()
    {
        bool act = !V.Over && Checker.Left(V, Game.Orders).Command > 0;
        return V.Regions.Where(r => act && r.Owner != V.Seat && KindOf(r.Id) != Kind.Peace && Game.Orders.All(o => o.Region != r.Id) && Checker.Signing(V, Game.Orders, new(OrderKind.March) { Region = r.Id }) == null)
            .Select(r => (r.Id, Odds: Together(r.Id, 0) ?? 0, Least: Together(r.Id) ?? 0)).Where(x => x.Least >= .6).OrderByDescending(x => x.Least).ThenByDescending(x => Lore.Regions[x.Id].Credits).Take(3).ToList();
    }
    /// <summary>Goes to a province of somebody else and opens what can be done there with words.</summary>
    public void Call(int id) => Open(id, Tab.Talk);
    /// <summary>A minor House that one more visit would win over, the richest province first. Null when there is none, or when the influence for it is missing.</summary>
    public int? Friend() => V.Over ? null : V.Regions.Where(r => r.Owner == Region.Minor && r.Favor + Balance.CourtGain(V.Me, r.Id) >= Balance.CourtGoal && Game.Why(new Order(OrderKind.Court) { Region = r.Id }) == null).OrderByDescending(r => Lore.Regions[r.Id].Credits).Select(r => (int?)r.Id).FirstOrDefault();
    /// <summary>The province that only a lack of helium-3 keeps from being taken, and how much all the legions next door would burn. Null when there is none, or when it would take longer than a few turns.</summary>
    public (int Id, double Helium)? Thirst()
    {
        var (hands, _, fuel, _) = Checker.Left(V, Game.Orders); double soon = fuel + 3 * IncomeOf(V.Mine).Helium; if (V.Over || hands < 1) return null;
        (int Id, double Helium)? Need(int r) { var send = V.Links(r).Where(x => V.IsMine(x) && Free(x) > 0).OrderByDescending(Free).Take(hands).Select(x => new Order(OrderKind.March) { From = x, Region = r, Amount = Free(x) }).ToList(); return Chance(new(OrderKind.March) { Region = r, Amount = send.Sum(o => o.Amount) }, Help(r)) >= .6 ? (r, send.Sum(o => Balance.PriceOf(V.Me, o).Helium)) : null; }
        return V.Regions.Where(r => r.Owner != V.Seat && KindOf(r.Id) != Kind.Peace && Game.Orders.All(o => o.Region != r.Id)).Select(r => Need(r.Id)).Where(x => x is { } n && n.Helium > fuel && n.Helium <= soon).OrderBy(x => x!.Value.Helium).FirstOrDefault();
    }
    /// <summary>The province of the player that is most likely to be lost, and to whom: to an enemy who can reach it, or to its own people, when it is the seat of the player that is named. Null when none is in danger. Odds is the chance that it falls if they come with everything, Sky tells whether they need an Iron Rain for that, and Many whether it takes all enemies next door together.</summary>
    public (int Id, int Foe, double Odds, bool Sky, bool Many)? Threat() => V.Mine.Select(r => (r.Id, Care: Care(r))).Where(x => x.Care is { Rank: < 1 }).OrderBy(x => x.Care!.Value.Rank).Select(x => ((int, int, double, bool, bool)?)(x.Id, x.Care!.Value.Foe, x.Care!.Value.Odds, x.Care!.Value.Sky, x.Care!.Value.Many)).FirstOrDefault();
    /// <summary>Why a province of the player needs care, worst first, or null when it does not.</summary>
    (double Rank, string Words, Color Tone, int Foe, double Odds, bool Sky, bool Many)? Care(RegionView r)
    {
        if (V.Over) return null; var (all, troops, land, _) = Peril.To(Game, r.Id); var open = all.Where(d => d.Open).ToList(); var foe = open.MaxBy(d => d.Chance); var sky = open.MaxBy(d => d.RainChance); bool dear = r.Id == V.Throne || V.Me.Claiming && ClaimPlan.Spare(V) <= 0;
        if (r.Rising >= Balance.UprisingFrom) return (0, "May rise up any turn", Ui.Bad, V.Seat, 0, false, false);
        if (foe is { Chance: >= .5 }) return (1 - foe.Chance, $"{troops} against {foe.Near}", Ui.Bad, foe.Foe.Seat, foe.Chance, false, false);
        if (foe != null && land >= .5) return (1 - land, $"{troops} against {open.Sum(d => d.Near)}", Ui.Bad, foe.Foe.Seat, land, false, true);
        // A Rain can fall almost anywhere, so the list names it only where a loss would hurt most, or where the Politico warns of it.
        if ((dear || Game.Politico.Open.Any(a => a.Matter == Matter.Fleet && a.Region == r.Id)) && sky is { RainChance: >= .5 }) return (.95, $"Iron Rain: {WindowParts.Percent(sky.RainChance)}", Ui.Warn, sky.Foe.Seat, sky.RainChance, true, false);
        if (V.Me.Strikes(r.Id)) return (1.5, "On strike", Ui.Bad, V.Seat, 0, false, false);
        if (troops < 1) return (2, Bare, Ui.Warn, V.Seat, 0, false, false);
        return r.Rising >= 40 ? (3, $"Rising at {Math.Floor(r.Rising ?? 0):0}%", Ui.Warn, V.Seat, 0, false, false) : null;
    }
}
