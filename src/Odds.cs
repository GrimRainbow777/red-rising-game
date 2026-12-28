using RedRising.Rules;

namespace RedRising;

/// <summary>Forecasts for duels, bribes and the loyalty of people, worked out from what the player can see. The formulas are those of Balance.</summary>
public static class Odds
{
    public const double Breaking = Balance.Breaking;
    /// <summary>What a loss of standing really comes to. It hurts House Lune more.</summary>
    public static double Shame(HouseId h, double loss) => Balance.Shame(h, loss);
    public static double Refusal(HouseId h) => Shame(h, Balance.RefusalShame(h));
    /// <summary>Chance that the champion of the first House beats the champion of the second.</summary>
    public static double Duel(HouseId mine, Person a, HouseId theirs, Person b) => Balance.DuelChance(mine, a, theirs, b);

    /// <summary>Loyalty a bribe takes from this person.</summary>
    public static double Bribe(House me, RivalView r, Person p) => -p.Feels(-Balance.BribePower(Balance.Cunning(me.Circle), Balance.Cunning(r.Circle)));
    public static double Caught(House me, RivalView r) => Math.Min(1, Balance.BribeCaught(me.Id, Balance.Cunning(me.Circle), Balance.Cunning(r.Circle), r.Reforms.Contains("quality")));

    public static int InformantTurns(House me) => Balance.InformantTurns(me);
    /// <summary>How much loyalty this person gains or loses each turn while nothing else happens.</summary>
    public static double Drift(PlayerView v, Person p) => p.Feels(Balance.OfficeDrift(v.Me.Id, p, v.Pace)) + Balance.Patience(p, v.Pace);
    /// <summary>True when this person may turn on their House at the end of any turn.</summary>
    public static bool MayBetray(Person p) => Balance.MayBetray(p);
    public static double Betrayal(PlayerView v) => Balance.BetrayalChance(v.Pace);

    /// <summary>Loyalty won or lost when a person takes an office, and by the one who has to make room for them.</summary>
    public static (double Person, double Other) Appoint(Person p, Office to, Person? old) => (p.Feels(Balance.AppointMood(p, to)), old?.Feels(Balance.DisplacedMood(old, to, p.Office)) ?? 0);
    /// <summary>Loyalty won by a reward, or lost by someone who has to watch another being rewarded.</summary>
    public static double Reward(Person p, bool chosen) => p.Feels(Balance.RewardMood(p, chosen));
}
