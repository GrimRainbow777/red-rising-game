using RedRising.Rules;

namespace RedRising;

/// <summary>
/// Forecasts for duels, bribes and the loyalty of people, for tooltips and order rows. Balance holds the formulas for prices, income and battles,
/// but these live inside the Engine (FightDuel, Suborn, Circles and Politics), so this is the one place in the interface that repeats them.
/// </summary>
public static class Odds
{
    public const int Breaking = 25;
    /// <summary>What a change to standing really comes to. Losses hurt House Lune more.</summary>
    public static double Shame(HouseId h, double loss) => loss * (h == HouseId.Lune ? 1.25 : 1);
    public static double Refusal(HouseId h) => Shame(h, h == HouseId.Bellona ? 14 : 7);

    /// <summary>Chance that the champion of the first House beats the champion of the second. Both add a roll from 0 to 7 to their Blade.</summary>
    public static double Duel(HouseId mine, Person a, HouseId theirs, Person b)
    {
        double lead = a.Blade + (mine == HouseId.Bellona ? 1 : 0) - b.Blade - (theirs == HouseId.Bellona ? 1 : 0), rest = Math.Max(0, 7 - Math.Abs(lead));
        return lead >= 0 ? 1 - rest * rest / 98 : rest * rest / 98;
    }

    static int Cunning(IEnumerable<Person> circle) => circle.FirstOrDefault(p => p.Office == Office.Spymaster)?.Cunning ?? 3;
    /// <summary>Loyalty a bribe takes from this person. Proud people feel it more, like every other change for the worse.</summary>
    public static double Bribe(House me, RivalView r, Person p) => Math.Max(4, 16 + 2 * (Cunning(me.Circle) - Cunning(r.Circle))) * (p.Trait == Trait.Proud ? 1.6 : 1);
    public static double Caught(House me, RivalView r) => Math.Min(1, Math.Clamp(.3 + .05 * (Cunning(r.Circle) - Cunning(me.Circle)) + (r.Reforms.Contains("quality") ? .25 : 0), .05, .9) * (me.Id == HouseId.Telemanus ? 2 : 1));

    public static int InformantTurns(House me) => 4 + Cunning(me.Circle) / 3;
    /// <summary>How much loyalty this person gains or loses each turn while nothing else happens.</summary>
    public static double Drift(PlayerView v, Person p)
    {
        double d = p.Office == p.Wants ? .5 : p.Wants == Office.Heir ? -.7 : -.35;
        if (v.Me.Id == HouseId.Telemanus) d = Math.Max(0, d);
        return Fall(p, d * v.Pace) + (p.Trait == Trait.Patient && p.Loyalty < 55 ? v.Pace : 0);
    }
    static double Fall(Person p, double d) => d < 0 && p.Trait == Trait.Proud ? d * 1.6 : d;
    /// <summary>True when this person may turn on their House at the end of any turn.</summary>
    public static bool MayBetray(Person p) => p.Loyalty < Breaking && (p.Trait != Trait.Devoted || p.Loyalty <= 0);
    public static double Betrayal(PlayerView v) => .2 * v.Pace;

    /// <summary>Loyalty won or lost when a person takes an office, and by the one who has to make room for them.</summary>
    public static (double Person, double Other) Appoint(Person p, Office to, Person? old) =>
        (Fall(p, to == p.Wants ? 16 : p.Office == p.Wants ? -18 : -4), old == null ? 0 : Fall(old, p.Office == old.Wants ? 10 : old.Wants == to ? -18 : -7));
    /// <summary>Loyalty won by a reward, or lost by someone who has to watch another being rewarded.</summary>
    public static double Reward(Person p, bool chosen) => chosen ? 16 : p.Trait == Trait.Proud ? Fall(p, -4) : -1;
}
