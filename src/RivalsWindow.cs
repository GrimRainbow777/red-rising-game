using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>Every other House: where it stands beside the player's, who runs it, and what can be done to it.</summary>
public sealed class RivalsWindow : GameWindow
{
    public override string Title => "Rival Houses";
    public override string Icon => "rivals";
    // Two Houses on a small map should not leave most of a large window empty.
    public override Vector2 Size => new(1340, Math.Min(860, 170 + 342 * V.Rivals.Count(r => r.Alive) + 27 * V.Rivals.Count));
    PlayerView V => Game.V; readonly List<string> heard = [];

    public override void Build(Container body)
    {
        var col = body.Add(Kit.Col(16)); Compare(col); heard.Clear();
        // A House that claims the seat comes first: it has to be stopped, or the match ends.
        foreach (var r in V.Rivals.Where(r => r.Alive).OrderByDescending(r => r.Claiming).ThenBy(r => r.Seat)) Rival(col, r);
        var fallen = V.Rivals.Where(r => !r.Alive).ToList(); if (fallen.Count == 0) return;
        col.Add(Kit.Heading("Fallen")); var row = col.Add(Kit.Flow(24));
        foreach (var r in fallen) { var x = row.Add(Kit.Row(8)); x.Add(Kit.Badge(r.Id, 28)).Modulate = new(1, 1, 1, .45f); x.Add(Kit.Label("House " + Lore.Of(r.Id).Name, 16, Ui.Dim)); }
    }

    // ------------------------------------------------------------ all Houses compared

    void Compare(Container c)
    {
        var all = V.Rivals.Where(r => r.Alive).Select(r => (r.Id, r.Standing, r.Regions)).ToList(); if (V.Me.Alive) all.Add((V.Me.Id, V.Me.Standing, V.Mine.Count())); if (all.Count == 0) return;
        var row = c.Add(Kit.Row(40)); double most = Math.Max(V.ClaimRegions, all.Max(h => h.Regions));
        Ranking("Standing", "standing", $"Standing\nHow the Society sees a House. A claim to {V.Prize} takes {Balance.ClaimStanding:0}.", all.OrderByDescending(h => h.Standing).Select(h => (h.Id, h.Standing)), 100, Balance.ClaimStanding);
        Ranking("Provinces", "map", $"Provinces\nA claim to {V.Prize} takes {V.ClaimRegions} of the {V.Regions.Count} on this map.", all.OrderByDescending(h => h.Regions).ThenByDescending(h => h.Standing).Select(h => (h.Id, (double)h.Regions)), most, V.ClaimRegions);

        void Ranking(string name, string icon, string tip, IEnumerable<(HouseId Id, double Value)> houses, double full, double needed)
        {
            var list = row.Add(new RichBox()).Tip(tip).Grow().Add(Kit.Col(4)).Quiet(); var head = list.Add(Kit.Row(8)).Quiet(); head.Add(Kit.Icon(icon, 16, Ui.Accent)); head.Add(Kit.Label(name, 15, Ui.Accent, Ui.CondSemi)).Quiet(); head.Add(Kit.Spring()); head.Add(Kit.Label($"{needed:0} needed for a claim", 14, Ui.Dim, Ui.Cond)).Quiet();
            foreach (var (id, value) in houses)
            {
                bool me = id == V.Me.Id; var line = list.Add(Kit.Row(8)).Quiet(); line.Add(Kit.Badge(id, 22)); line.Add(Kit.Label(me ? "You" : Lore.Of(id).Name, 15, me ? Ui.Text : Ui.Dim, me ? Ui.Semi : Ui.Medium)).Quiet().Min(92);
                line.Add(new Meter(100 * value / full, Ui.Of(id), 6, 100 * needed / full)).Quiet().Grow(); var n = line.Add(Kit.Label($"{value:0}", 17, me ? Ui.Text : Ui.Dim, Ui.CondSemi)).Quiet(); n.Min(26); n.HorizontalAlignment = HorizontalAlignment.Right;
            }
        }
    }

    // ------------------------------------------------------------ one House

    void Rival(Container parent, RivalView r)
    {
        var info = Lore.Of(r.Id); var tint = Ui.Ink(r.Id); parent.Add(Sheet(out var c, 18, tint, gap: 14));
        if (r.Claiming) Claim(c, r);
        var head = c.Add(Kit.Row(14)); head.Add(Kit.Badge(r.Id, 54)); var name = head.Add(Kit.Col(-3)).Mid(); name.Add(Kit.Label("House " + info.Name, 24, tint, Ui.Title)); name.Add(Kit.Label(info.Words + (r.Human ? ", played at this table" : ""), 15, Ui.Dim));
        head.Add(Kit.Spring()); if (r.HasCause && !r.Remembers && r.Relation != Relation.War) head.Add(Chip("claim", "You have a just cause for war", Ui.Warn, "Just cause\nThe Society would take your side. Declaring war on them costs no influence, no standing and no Gold loyalty."));
        if (r.Remembers) head.Add(Chip("lock", "Does not forget", Ui.Bad, "A broken word\nYou broke your word to this House. It will never agree to a truce with you again, and it always has a just cause."));
        if (V.Scepter == r.Seat) head.Add(Chip("influence", "Dawn Scepter", Ui.Warn, $"The Dawn Scepter\nThe Praetorians opened the Citadel to this House, and the Senate stands behind it. A claim of theirs is won after {r.ClaimHold} turns."));
        if (Balance.GuardOf(V) is { Heir: >= 0 } g && g.Master == r.Seat) head.Add(Chip("fort", "The Guard looks around", g.Heir == V.Seat ? Ui.Good : Ui.Dim, GuardText.Tip(V, g, Game)));
        head.Add(Bond(r)); head.Add(new Control().Quiet().Min(8)); head.Add(Kit.Stat("standing", $"{r.Standing:0}", "standing", "How the Society sees this House")); head.Add(Kit.Stat("map", $"{r.Regions}", r.Regions == 1 ? "province" : "provinces", ""));

        if (!r.Human && Speech.Say("window House", Speech.OfRival(V, r), r.Seat, V.Turn, 0, heard) is { } line) { heard.Add(line); c.Said(line, tint); }   // no two of them greet the player with the same words
        var parts = c.Add(Kit.Row(24)); if (Game.Aside == 0) Nature(parts.Add(Kit.Col(8)).Min(250), r);   // the tutorial needs the room
        var circle = parts.Add(Kit.Col(8)).Grow(); var people = circle.Add(Kit.Row(16)); foreach (var p in r.Circle.OrderBy(p => p.Office)) Someone(people.Add(Kit.Col(8)).Grow(), r, p);
        double caught = Odds.Caught(V.Me, r); circle.Add(Line("cunning", $"{Percent(caught)} of your bribes to this House would be caught.", caught > .5 ? Ui.Warn : Ui.Dim, size: 14, tip: "Bribes\nThe Cunning of both Politicos decides how well a bribe works and how often it is found out."));
        var acts = parts.Add(Kit.Col(6)).Min(330); War(acts, r); Duel(acts, r); Traits(c, r);
    }
    void Claim(Container c, RivalView r)
    {
        int left = Math.Max(1, r.ClaimHold - Math.Max(0, r.ClaimTurns)); var p = c.Add(new PanelContainer()); var s = Ui.Box(new Color(Ui.Bad, .16f), 10, null, 0, 5); s.ContentMarginLeft = s.ContentMarginRight = 14; p.AddThemeStyleboxOverride("panel", s);
        var row = p.Add(Kit.Row(12)); row.Add(Kit.Icon("claim", 26, Ui.Bad)); row.Add(Kit.Label($"Claims {V.Prize}. It is theirs in {Count(left, "turn", "turns")}.", 18, Ui.Text, Ui.Semi)); row.Add(Kit.Spring());
        row.Add(Kit.Label($"Take {Lore.InText(V.Throne)}, or leave them fewer than {Count(V.ClaimRegions, "province", "provinces")}.", 15, Ui.Text));
    }
    Control Bond(RivalView r) => r.Relation switch
    {
        Relation.War => Chip("war", "At war", Ui.Bad, "At war\nYou can attack each other's provinces. War wears on Silvers, Blues, Grays and Reds every turn."),
        Relation.Truce => Chip("parley", $"Truce for {Count(r.TruceEnds - V.Turn, "turn", "turns")}", Ui.Good, $"Truce until turn {r.TruceEnds}\nNeither side can declare war or call for a duel before it ends."),
        _ => Chip("parley", "Uneasy peace", Ui.Dim, "Peace\nNeither side can attack until one of them declares war."),
    };

    static void Nature(Container c, RivalView r)
    {
        if (!r.Human) c.Add(Line("cunning", Character.Manner(r.Id), Ui.Dim)); c.Add(Line("check", Theirs(Lore.Of(r.Id).Strength), Ui.Good)); c.Add(Line("fear", Theirs(Lore.Of(r.Id).Problem), Ui.Bad));
    }
    /// <summary>Everything else that is worth knowing, as small tags along the foot of its card: its ships and soldiers, its tricks, the worlds it rules and the reforms it has made.</summary>
    void Traits(Container c, RivalView r)
    {
        var row = Kit.Flow(8);
        if (r.Obsidians > 0) row.Add(Chip("recruit", $"{Count(r.Obsidians, "band", "bands")} of Obsidians", Ui.Warn, $"Obsidians\nThey make all troops of this House {(Balance.Obsidians(r.Obsidians, r.Freed) - 1) * 100:0.#}% stronger. " + (r.Freed ? "They follow it by choice." : "They would leave if somebody told the clans of the Southern Ice that Golds are no gods."), 14));
        if (V.Worlds.Skip(1).Any()) row.Add(Chip("ship", $"Fleet over {Lore.Of(r.Orbit).InText}", Ui.Dim, $"Its fleet\nAn Iron Rain of this House can only fall on {Lore.Of(r.Orbit).InText}. If you send your own fleet there while you are at war, the two will fight. If both already lie there, open the Attack tab of one of their provinces on that world.", 14));
        if (r.Prizes > 0) row.Add(Chip("ship", Count(r.Prizes, "captured ship", "captured ships"), Ui.Dim, Theirs(SidePanel.PrizeTip), 14));
        if (r.Lancer is { } waiting) row.Add(Chip("recruit", "A lancer waits", Ui.Dim, $"{waiting.Name}\nA lancer in waiting, who steps in for whoever falls.\nCommand {waiting.Command}, Cunning {waiting.Cunning}, Blade {waiting.Blade}.", 14));
        if (r.Screens != "") row.Add(Chip("screens", r.Screens == Balance.Black ? "Screens are black" : "Owns the news", Ui.Dim, r.Screens == Balance.Black ? "Black screens\nThe Rising grows more slowly in their lands, and all their Colors are angry." : "Bought channels\nTheir standing rises a little each turn, and they can bend a story more safely.", 14));
        if (V.DockRule != DockRule.Open && V.Regions[Lore.Phobos].Owner == r.Seat) row.Add(Chip("dock", V.DockRule == DockRule.Toll ? "Takes a toll at Phobos" : "Closed the docks", V.DockRule == DockRule.Toll ? Ui.Dim : Ui.Bad, V.DockRule == DockRule.Toll ? $"The toll\nEvery province on Mars that is not theirs pays {Balance.TollPrice:0} credit a turn." : "Closed docks\nNo other House can use Phobos. All of them have a just cause for war.", 14));
        foreach (var w in r.Worlds) row.Add(Chip("world", $"Rules all of {Lore.Of(w).InText}", Ui.Warn, Lore.Of(w).Bonus + "\n" + Theirs(Lore.Of(w).BonusText), 14));
        foreach (var k in r.Reforms) row.Add(Chip("reform", Lore.Reform(k).Name, Ui.Dim, Lore.Reform(k).Name + "\n" + Lore.Reform(k).Text, 14));
        if (row.GetChildCount() > 0) c.Add(row); else row.Free();
    }
    // The lore speaks to whoever plays the House.
    static string Theirs(string s) => s.Replace(" you lose", " they lose").Replace("Your ", "Their ").Replace("your ", "their ").Replace(" you ", " them ").Replace(" you.", " them.").Replace("You ", "They ");

    void Someone(Container c, RivalView r, Person p)
    {
        bool restless = p.Wants != p.Office && r.Id != HouseId.Telemanus;   // in House Telemanus loyalty does not wear away
        var top = c.Add(new RichBox()).Tip($"{p.Name}\n{p.Office}. {Theirs(Lore.OfficeText(p.Office))}\nCommand {p.Command}, Cunning {p.Cunning}, Blade {p.Blade}.\n{p.Trait}. {Lore.TraitText(p.Trait)}" + (p.Wants == p.Office ? "" : $"\nWants to be {p.Wants}." + (restless ? " That wears on their loyalty." : ""))).Add(Kit.Row(10)).Quiet();
        top.Add(Portrait.Of(p, r.Id, 74, restless ? Temper.Doubtful : V.Me.Relations[r.Seat] == Relation.War ? Temper.Hostile : Temper.Loyal)); var t = top.Add(Kit.Col(1)).Quiet().Grow().Mid(); t.Add(Kit.Label(FirstName(p), 18, Ui.Text, Ui.Semi)).Quiet();
        var office = t.Add(Kit.Row(5)).Quiet(); office.Add(Kit.Icon(IconOf(p.Office), 14)); office.Add(Kit.Label(p.Office.ToString(), 15, Ui.Dim)).Quiet(); t.Add(Kit.Label(p.Trait + (restless ? ", restless" : ""), 14, restless ? Ui.Warn : Ui.Dim)).Quiet();
        var skills = t.Add(Kit.Row(4)).Quiet(); foreach (var (_, icon, needs, of) in Skills) { bool key = needs == p.Office; skills.Add(Kit.Icon(icon, 15, key ? Ui.Text : Ui.Dim)); skills.Add(Kit.Label($"{of(p)}", 16, key ? Ui.Text : Ui.Dim, Ui.CondSemi)).Quiet().Min(16); }
        if (p.GuestOf == V.Seat) { Game.Guest(c, r, p); return; }
        double hit = Odds.Bribe(V.Me, r, p);
        c.Add(Game.OrderButton("bribe", "Bribe", new Order(OrderKind.Suborn) { House = r.Seat, Person = p.Id }, $"Takes about {hit:0} loyalty to their House from {FirstName(p)}. Below {Balance.Breaking} they may betray it.\nIf you are caught, you lose {Balance.Shame(V.Me.Id, Balance.BribeShame):0.#} standing and give House {Lore.Of(r.Id).Name} a just cause for war."));
    }

    void War(Container c, RivalView r)
    {
        var declare = new Order(OrderKind.DeclareWar) { House = r.Seat };
        if (r.Relation == Relation.War) c.Add(Game.Order("parley", "Offer a truce", "They answer next turn", new Order(OrderKind.OfferTruce) { House = r.Seat }, $"If they accept, neither side can attack the other for {Balance.TruceTurns(V.Turns)} turns. If they refuse, the war goes on and nothing else is lost."));
        else if (r.Relation == Relation.Truce) c.Add(Game.Break(r));
        else c.Add(Game.Order("war", "Declare war", r.HasCause ? "You have a just cause" : $"Standing −{Balance.Shame(V.Me.Id, Balance.WarShame):0}, Golds −{Balance.WarGold:0}", declare, r.HasCause ? "Nobody will blame you, so you lose no standing and no loyalty with your Golds." : "You have no just cause. The Society will think less of you, and so will your Golds. If they declare war on you in the same turn, nobody is blamed.", Ui.Bad));
        if (Game.Pledge(r) is { } pledge) c.Add(pledge);
    }

    void Duel(Container c, RivalView r)
    {
        var mine = V.Me.Holder(Office.Heir); var theirs = r.Circle.Serving(Office.Heir); if (mine == null || theirs == null) return;
        foreach (int terms in new[] { Balance.ToAYield, Balance.ToTheDeath }) { var (effect, tip) = Odds.Duel(V, r, terms)!.Value; c.Add(Game.Order("duel", Odds.DuelName(terms), effect, DuelDialog.For(Game, r, terms), tip)); }
        DuelDialog.Button(c, Game, r, () => Game.Open(new RivalsWindow()));
    }
}
