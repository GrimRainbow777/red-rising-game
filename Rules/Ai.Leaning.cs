namespace RedRising.Rules;

/// <summary>
/// The numbers by which a computer House weighs what it could do. The plain ones are those of the Harsh Houses of version 0.8, so with them nothing changes.
/// A House that looks ahead tries out several of these. Those that stand alone are factors, the others say what they count.
/// </summary>
public sealed record Leaning
{
    public static readonly Leaning Plain = new();
    /// <summary>Found by 14 minutes of matches against Plain (tests: "tune"). A quick planner with these numbers wins about twice its fair share against Harsh Houses of version 0.8, on every map.</summary>
    public static readonly Leaning Keen = new()
    {
        Hold = 67.267, Favor = 0.978, RedCare = 70.239, Threat = 1.167, ReliefFrom = 34.921, Relief = 0.711, Crack = 0.724, Spy = 0.941, Hunt = 0.963, Reward = 1.131, War = 1.694, Odds = 0.848, Cover = 0.174, Throne = 5.48, Appetite = 5.771, Second = 0.118, Seat = 0.88, Leader = 1.277,
        Land = 1.019, Rain = 1.794, Fleet = 0.85, Raise = 0.966, Idle = 11.991, Purse = 4.945, Move = 1.17, Gather = 0.899, Build = 1.497, Forts = 1.215, Court = 0.947, Law = 1.417, Duel = 1.432, Bribe = 1.134, Screens = 0.909, Peace = 2.706, Fuel = 2.033, Rich = 270.573, Claim = 0.711, Guard = 9.302,
    };
    /// <summary>The same House in other moods: on the attack, behind walls, building, after the throne, after land, close to the Reds, against the leader, at court, and with the fleet. A House that looks ahead starts from the plans of all of them.</summary>
    public static readonly Leaning[] Moods =
    [
        Keen,
        Keen with { War = 1.7 * Keen.War, Odds = .85 * Keen.Odds, Threat = .7 * Keen.Threat, Raise = 1.2 * Keen.Raise, Seat = 1.4 * Keen.Seat },
        Keen with { Threat = 1.7 * Keen.Threat, Forts = 1.6 * Keen.Forts, Raise = 1.4 * Keen.Raise, War = .6 * Keen.War, Cover = 1.4 * Keen.Cover },
        Keen with { Build = 1.9 * Keen.Build, Raise = .65 * Keen.Raise, War = .8 * Keen.War, Favor = .8 * Keen.Favor },
        Keen with { Throne = 2 * Keen.Throne, Seat = 1.8 * Keen.Seat, Odds = .9 * Keen.Odds, Land = .85 * Keen.Land },
        Keen with { Land = 1.6 * Keen.Land, War = 1.2 * Keen.War, Build = .75 * Keen.Build, Second = 1.5 * Keen.Second },
        Keen with { Relief = 1.7 * Keen.Relief, Crack = 1.4 * Keen.Crack, Hunt = 1.4 * Keen.Hunt, Favor = 1.4 * Keen.Favor, Raise = .9 * Keen.Raise },
        Keen with { Leader = 2 * Keen.Leader, Peace = .6 * Keen.Peace, War = 1.3 * Keen.War, Spy = 1.4 * Keen.Spy },
        Keen with { Court = 1.8 * Keen.Court, Law = 1.6 * Keen.Law, Duel = 1.5 * Keen.Duel, Bribe = 1.5 * Keen.Bribe, Favor = 1.2 * Keen.Favor },
        Keen with { Rain = 1.9 * Keen.Rain, Fleet = 1.8 * Keen.Fleet, Fuel = 1.5 * Keen.Fuel },
    ];

    // The people: the hold below which a Color needs a favor, how much favors and threats count, and the same for relief, crackdowns, informants, rewards, and the hunt for the hidden base.
    public double Hold { get; init; } = 71;
    public double Favor { get; init; } = 1;
    public double RedCare { get; init; } = 58;
    public double Threat { get; init; } = 1;
    public double ReliefFrom { get; init; } = 38;
    public double Relief { get; init; } = 1;
    public double Crack { get; init; } = 1;
    public double Spy { get; init; } = 1;
    public double Hunt { get; init; } = 1;
    public double Reward { get; init; } = 1;

    // War: how much attacks count, the odds an attack should have, the share of the worst case that borders are guarded against, the legions that stay on the throne, and the wish for a war that has not begun.
    public double War { get; init; } = 1;
    public double Odds { get; init; } = .75;
    public double Cover { get; init; } = .4;
    public double Throne { get; init; } = 6;
    public double Appetite { get; init; } = 1;
    /// <summary>What remains of that wish for whoever is at war already.</summary>
    public double Second { get; init; } = .1;
    public double Seat { get; init; } = 1;
    public double Leader { get; init; } = 1;
    public double Land { get; init; } = 1;
    public double Rain { get; init; } = 1;
    public double Fleet { get; init; } = 1;

    // Legions: how much raising and moving them counts, the least that a new legion is worth, and for how many turns the purse should pay an army that costs more than the income.
    public double Raise { get; init; } = 1;
    public double Idle { get; init; } = 16;
    public double Purse { get; init; } = 6;
    public double Move { get; init; } = 1;
    public double Gather { get; init; } = 1;

    // The rest: buildings, forts, minor Houses, laws, duels, bribes, screens, how readily it makes peace, the helium-3 it keeps, the credits above which it sells none, and how safe the throne should be for a claim.
    public double Build { get; init; } = 1;
    public double Forts { get; init; } = 1;
    public double Court { get; init; } = 1;
    public double Law { get; init; } = 1;
    public double Duel { get; init; } = 1;
    public double Bribe { get; init; } = 1;
    public double Screens { get; init; } = 1;
    public double Peace { get; init; } = 1;
    public double Fuel { get; init; } = 1;
    public double Rich { get; init; } = 9999;
    public double Claim { get; init; } = .35;
    public double Guard { get; init; } = 5;
    /// <summary>For experiments: a House that plays without its character, to find out what the character costs.</summary>
    public bool Faceless { get; init; }
}
