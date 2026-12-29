namespace RedRising.Rules;

/// <summary>How a computer House uses its fleet, its champion and a lancer in waiting.</summary>
sealed partial class Planner
{
    /// <summary>The way to meet this fleet that promises most. A captured ship is worth a little risk, and only Houses with patient Golds talk to stokers.</summary>
    (double Odds, int Way) Approach(RivalView foe)
    {
        double guns = Balance.FleetChance(v, foe); if (gentle) return (guns, Balance.Shell);
        double board = Balance.BoardChance(guns), speak = Balance.SpeakChance(Balance.Crew(me), foe.Crew ?? 55), prize = me.Prizes < Balance.MostPrizes ? 1.2 : 1;
        if (me.Mood(Color.Gold).Loyalty < 58) speak = 0; if (me.Mood(Color.Gray).Hold < 58) board = 0;
        return speak * prize > Math.Max(guns, board * prize) ? (speak, Balance.Speak) : board * prize > guns ? (board, Balance.Board) : (guns, Balance.Shell);
    }
    /// <summary>Attacks an enemy fleet over the same world, which could otherwise drop an Iron Rain at any time.</summary>
    void Hunt()
    {
        if (gentle) return;
        foreach (var r in v.Rivals)
        {
            if (!r.Alive || r.Relation != Relation.War || r.Orbit != me.Orbit || r.Refit > v.Turn) continue;
            var (odds, way) = Approach(r); if (odds > .45) Idea((14 + (me.Prizes < Balance.MostPrizes ? 8 : 0) + (r.Claiming || me.Claiming ? 10 : 0)) * odds * aggression, new Order(OrderKind.Fleet) { World = me.Orbit, House = r.Seat, Choice = way });
        }
    }

    /// <summary>The stances for a duel. A House with good advisers prepares its champion for what the other one likes to do.</summary>
    string Fight(Person? other) => other == null || gentle || !rng.Chance(harsh ? .6 : .3) ? "" : string.Concat(Enumerable.Range(0, Duels.Rounds).Select(_ => rng.Chance(.65) ? Duels.Counter(Duels.Habit(other)) : rng.Pick(Duels.All.ToList())));
    /// <summary>The kind Houses spare a beaten enemy, the clever ones only somebody who is no danger, and the old enemies of Mars nobody.</summary>
    bool Spares(Person? other) => other != null && me.Id switch { HouseId.Telemanus or HouseId.Raa => true, HouseId.Lune or HouseId.Julii => other.Blade < 7, _ => false };
    Order Reply(Decision d)
    {
        var o = new Order(OrderKind.Answer) { Decision = d.Id, Choice = Choose(d) }; if (!Events.IsDuel(d.Key) || o.Choice != 0) return o;
        var other = Rival(d.FromHouse)?.Circle.FirstOrDefault(p => p.Office == Office.Heir); return o with { Stances = Fight(other), Mercy = d.Key == "duel" && Spares(other) };
    }

    /// <summary>Talent that waits is talent wasted. The lancer gets an office as soon as they are clearly better at it.</summary>
    void Lancer()
    {
        if (me.Lancer is not { } p) return;
        var (office, lead) = Enum.GetValues<Office>().Select(o => (o, Skill(p, o) - (me.Holder(o) is { } now ? Skill(now, o) : 0))).MaxBy(x => x.Item2);
        if (lead >= 2) Idea(12 + 8 * lead, new Order(OrderKind.Appoint) { Person = p.Id, Office = office }); else if (p.Loyalty < 34) Idea(30, new Order(OrderKind.Reward) { Person = p.Id });
    }
}
