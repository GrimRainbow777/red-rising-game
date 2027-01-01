namespace RedRising.Rules;

// How a computer House uses the Triumph, the screens and the docks, and how it keeps the Praetorians, or wins them.
public sealed partial class Planner
{
    void Crown()
    {
        double left(Order o) => me.Credits - Balance.PriceOf(me, o).Credits;
        if (me.TriumphAt >= 0 && v.IsMine(me.TriumphAt))
        {
            int legions = v.Regions[me.TriumphAt].Troops ?? 0; double Risk(int way) => Balance.TriumphRisk(me, legions, v.RisingPublic, way);
            // Chains are for Houses that would rather be feared, and only where the Reds can bear the sight.
            int way = self.War > 1 && me.Mood(Color.Red).Loyalty > 52 && Risk(Balance.WithChains) < .2 ? Balance.WithChains : Balance.WithBread;
            var o = new Order(OrderKind.Triumph) { Region = me.TriumphAt, Choice = way }; if (Risk(way) < (gentle ? .4 : .3)) Idea((95 + Math.Max(0, 50 - me.Standing)) * (1 - 1.5 * Risk(way)), o);
        }
        if (v.IsMine(Lore.Phobos)) Harbor();
        Channels(left(new Order(OrderKind.Screens) { Key = Balance.Buy }));
    }

    /// <summary>A toll for as long as the Silvers bear it. Closing the docks is for Houses that scheme, and only against several rivals who live from Mars.</summary>
    void Harbor()
    {
        var silver = me.Mood(Color.Silver); int others = v.Regions.Count(r => Lore.Regions[r.Id].World == World.Mars && r.Owner != v.Seat && r.Owner != Region.Rebels), hurt = v.Regions.Count(r => Lore.Regions[r.Id].World == World.Mars && Rival(r.Owner) is { Relation: not Relation.War });
        void Rule(double score, DockRule d) { if (d != v.DockRule) Idea(score, new Order(OrderKind.Docks) { Choice = (int)d }); }
        if (silver.Hold < 58) Rule(70, DockRule.Open);
        else if (!gentle && self.Scheme >= 1 && silver.Hold > 74 && hurt >= 5 && wars == 0 && !me.Claiming && progress > .25 && mine.Sum(r => r.Troops ?? 0) > 5 * held) Rule(55, DockRule.Closed);
        else if (v.DockRule == DockRule.Closed && hurt < 3 || v.DockRule == DockRule.Open && silver.Hold > (gentle ? 74 : 66) && others >= 4) Rule(48, DockRule.Toll);
    }

    /// <summary>Bought channels when standing is worth money, and black screens when the Rising is close to taking several provinces.</summary>
    void Channels(double rest)
    {
        bool near = held >= v.ClaimRegions - 2, watched = Wavering(me.Claiming) || Balance.GuardOf(v) is { Heir: var heir } && heir == v.Seat;
        double fame = (watched ? 70 : 0) + (near && me.Standing < Balance.ClaimStanding + 4 ? 45 : 0) + (v.RisingPublic ? 6 : 0) + .6 * Math.Max(0, 52 - me.Standing);
        if (rest > 24 && fame > 12) Idea(fame * lean.Screens, new Order(OrderKind.Screens) { Key = Balance.Buy });
        if (watched && self.Duel > 0) foreach (var r in v.Rivals.Where(r => r.Alive && r.Circle.Serving(Office.Heir) is { } p && me.Holder(Office.Heir) is { } own && Balance.DuelChance(me.Id, own, r.Id, p) > .55)) Idea(55, new Order(OrderKind.Duel) { House = r.Seat, Choice = Balance.ToAYield, Stances = Fight(r.Circle.Serving(Office.Heir)) });
        int hot = mine.Count(r => r.Rising > 48); if (!gentle && hot >= 3 && hot * 3 >= held && me.Moods.Min(m => m.Hold) > Mood.Willing + Balance.BlackHurt) Idea(20 + 12 * hot, new Order(OrderKind.Screens) { Key = Balance.Black });
    }

    /// <summary>The Praetorians would leave this House for another one, if it made a claim or the match came to its end.</summary>
    bool Wavering(bool claiming) => v.IsMine(Lore.Citadel) && Balance.GuardOf(v) is { Heir: >= 0 } g && (g.Season || claiming);

    /// <summary>What is left of the turn pays for a better story, when the orders are likely to cost standing.</summary>
    void Cover()
    {
        if (gentle || me.Mood(Color.Copper).Hold < 68 || orders.Any(o => o.Kind == OrderKind.Screens)) return; double loss = 0;
        foreach (var o in orders.Where(o => o.Kind == OrderKind.DeclareWar && o.Choice != Balance.BreakTruce && !me.Entitled(o.House))) loss += Balance.WarShame;
        foreach (var g in orders.Where(o => o.Kind is OrderKind.March or OrderKind.IronRain && !v.IsMine(o.Region)).GroupBy(o => o.Region))
        { double odds = Odds(g.Sum(o => o.Amount), v.Regions[g.Key]); loss += (1 - odds) * Balance.DefeatShame + (v.Regions[g.Key].Owner == Region.Minor ? odds * Balance.MinorShame : 0); }
        if (loss * Balance.BendShare * (1 - Balance.BendRisk(me, v.RisingPublic)) > 1.6 && me.Influence - Savings() > 12) Try(new Order(OrderKind.Screens) { Key = Balance.Bend });
    }
}
