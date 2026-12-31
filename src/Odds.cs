using RedRising.Rules;

namespace RedRising;

/// <summary>Forecasts for duels, bribes and the loyalty of people, worked out from what the player can see. The formulas are those of Balance.</summary>
public static class Odds
{
    /// <summary>Standing lost by refusing a duel.</summary>
    public static double Refusal(HouseId h) => Balance.Shame(h, Balance.RefusalShame(h));

    /// <summary>The duel this House could fight against another one, in the words of the orders: the odds with what is at stake, and the tip. Null when a champion is missing.</summary>
    public static (string Effect, string Tip)? Duel(PlayerView v, RivalView r, int terms)
    {
        Person? mine = v.Me.Holder(Office.Heir), theirs = r.Circle.Serving(Office.Heir); if (mine == null || theirs == null) return null;
        var s = Balance.Stakes(terms); double shame = Balance.Shame(v.Me.Id, s.Shame);
        return ($"{WindowParts.Percent(Balance.DuelChance(v.Me.Id, mine, r.Id, theirs))} to win: standing\u00a0+{s.Fame:0}\u00a0or\u00a0−{shame:0}",
            $"{mine.Name}, Blade {mine.Blade}, against {theirs.Name}, Blade {theirs.Blade}. They answer next turn.\nThe winner gains {s.Fame:0} standing, {s.Influence:0} influence and {s.Gold:0} Gold loyalty. The loser drops {s.Shame:0} standing"
            + (terms == Balance.ToTheDeath ? ", and the champion who loses dies. That can be yours." : ". Nobody dies.") + $"\nRefusing costs them {Refusal(r.Id):0.#} standing and gives you a just cause for war.");
    }
    public static string DuelName(int terms) => terms == Balance.ToTheDeath ? "Duel to the death" : "Duel until one yields";

    /// <summary>Loyalty a bribe takes from this person.</summary>
    public static double Bribe(House me, RivalView r, Person p) => -p.Feels(-Balance.BribePower(Balance.Cunning(me.Circle), Balance.Cunning(r.Circle)));
    public static double Caught(House me, RivalView r) => Math.Min(1, Balance.BribeCaught(me.Id, Balance.Cunning(me.Circle), Balance.Cunning(r.Circle), r.Reforms.Contains("quality")));

    /// <summary>What a quarrel or a friendship does to the loyalty of the two, as each of them feels it. Empty when it does nothing.</summary>
    public static string Tied(PlayerView v, Tie t, Person a, Person b)
    {
        double By(Person p) => p.GuestOf >= 0 ? 0 : p.Feels(Balance.TieDrift(v.Me.Id, [t], p.Id, v.Pace)); string Amount(double d) => $"{d:+0.0#;−0.0#}"; var (x, y) = (Amount(By(a)), Amount(By(b))); if (By(a) == 0 && By(b) == 0) return "";
        return (x == y ? $"both {x}" : By(b) == 0 ? $"{WindowParts.FirstName(a)} {x}" : By(a) == 0 ? $"{WindowParts.FirstName(b)} {y}" : $"{WindowParts.FirstName(a)} {x}, {WindowParts.FirstName(b)} {y}") + " loyalty each turn";
    }
    /// <summary>How much loyalty this person gains or loses each turn while nothing else happens.</summary>
    public static double Drift(PlayerView v, Person p)
    {
        if (p.GuestOf >= 0) return p.Feels(-Balance.GuestDrift * v.Pace); double office = Balance.OfficeDrift(v.Me.Id, p, v.Pace); var then = p.Copy(); then.AddLoyalty(office); return p.Feels(office) + Balance.Patience(then, v.Pace) + p.Feels(Balance.TieDrift(v.Me.Id, Balance.Grown(v.Me, v.Pace), p.Id, v.Pace));   // the patient recover from where the office has left them
    }

    /// <summary>Loyalty won or lost when a person takes an office, and by the one who has to make room for them.</summary>
    public static (double Person, double Other) Appoint(Person p, Office to, Person? old) => (p.Feels(Balance.AppointMood(p, to)), old?.Feels(Balance.DisplacedMood(old, to, p.Office)) ?? 0);
    /// <summary>Loyalty won by a reward, or lost by someone who has to watch another being rewarded.</summary>
    public static double Reward(Person p, bool chosen) => p.Feels(Balance.RewardMood(p, chosen));
}
