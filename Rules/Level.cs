namespace RedRising.Rules;

/// <summary>How the quick planner thinks. Simple misjudges odds, sends one column at a time and leaves borders thin. Sound plans with two columns and guards what matters. Sharp wastes nothing, fights one war at a time, and knows that on the last turns only land and a good name still count.</summary>
public enum Wit { Simple, Sound, Sharp }

/// <summary>What a computer House earns for each credit of a person with the same land: this share, times how many provinces the person has for each one of the House, but never less or more than the bounds. So they keep pace: whoever is larger than the person earns less, and whoever has fallen behind earns more.</summary>
public sealed record Purse(double Share, double Least, double Most);

/// <summary>
/// Everything that a level of the computer Houses changes, in one place. The rules of the game are the same on all of them.
/// What is not named in the table below is what the hardest levels do: they earn what a person earns, leave nobody alone, and never ask who is a person.
/// </summary>
/// <param name="Name">What the screen calls it.</param>
/// <param name="Deep">How the House looks ahead, or null when the quick planner decides alone.</param>
/// <param name="Quick">The numbers by which the quick planner weighs what it could do.</param>
public sealed record Level(Difficulty Difficulty, string Name, Depth? Deep, Leaning Quick, Wit Wit = Wit.Sharp)
{
    /// <summary>All levels, the easiest first. The order of the enum says nothing, because new ones are added at its end.</summary>
    public static readonly IReadOnlyList<Level> All =
    [
        new(Difficulty.Gentle, "Gentle", null, Leaning.Plain, Wit.Simple) { Noise = .6, Purse = new(.5, .3, .7), Calm = [.3, .3, .45, .45], Patient = true, Courtesy = .25, ClaimFrom = .6, Doze = .5 },
        new(Difficulty.Fair, "Fair", null, Leaning.Plain, Wit.Sound) { Noise = .6, Purse = new(.6, .3, 1.5), Calm = [0, .3, .35, .35], Courtesy = .25, Together = 1.3 },
        new(Difficulty.Stern, "Stern", null, Leaning.Keen),
        new(Difficulty.Harsh, "Harsh", new Depth(120) { Slack = .06 }, Leaning.Keen) { Purse = new(1.15, 1.15, 1.15) },
        new(Difficulty.Peerless, "Peerless", new Depth(), Leaning.Keen),
    ];
    static readonly Level[] by = [.. All.OrderBy(l => l.Difficulty)];
    public static Level Of(Difficulty d) => by[(int)d];

    /// <summary>How far the quick planner may be wrong about each single idea: .6 means that it counts for something between 40 and 160 percent.</summary>
    public double Noise { get; init; } = .05;

    /// <summary>What they earn, or null when they earn exactly what a person earns.</summary>
    public Purse? Purse { get; init; }
    /// <param name="lead">How many provinces the largest person has for each one of this House.</param>
    public double Edge(double lead = 1) => Purse is { } p ? Math.Clamp(p.Share * lead, p.Least, p.Most) : 1;
    /// <summary>Without a person there is nobody to keep pace with. Such a match, which only the tests play, runs like one with a person who is a little ahead.</summary>
    public const double NobodyLeads = 1.25;

    /// <summary>The share of the match in which no House starts a quarrel with a person, for each size of the map. A larger map takes longer to learn.</summary>
    public IReadOnlyList<double>? Calm { get; init; }
    public double Welcome(MapSize m) => Calm?[(int)m] ?? 0;
    /// <summary>Whether they wait that long even for a person who already has more land than they do.</summary>
    public bool Patient { get; init; }
    /// <summary>What remains of their wish for a war against a person with much less land than they have. There is no honor in trampling somebody who is still learning to stand.</summary>
    public double Courtesy { get; init; } = 1;

    /// <summary>The share of the match before which they do not claim the seat.</summary>
    public double ClaimFrom { get; init; }
    /// <summary>The share of a claim that goes by before they declare war on whoever made it, and the same in turns.</summary>
    public double Doze { get; init; }
    public int Dozes(int hold) => (int)(Doze * hold);
    /// <summary>How many times an equal share of all land a House may hold before the small ones stand together against it, or 0 when they never do.</summary>
    public double Together { get; init; }
}

/// <summary>The door to the computer Houses. Whoever runs a match asks here what they do, on this computer or on the one that hosts an online match.</summary>
public static class Rivals
{
    /// <summary>The orders of one House for this turn. The same view and the same seed always give the same orders, on any number of threads.</summary>
    public static List<Order> Decide(PlayerView v, ulong seed, int threads = 1) => Decide(v, seed, Level.Of(v.Difficulty), threads);
    public static List<Order> Decide(PlayerView v, ulong seed, Level level, int threads = 1) => level.Deep is { } deep ? Foresight.Decide(v, seed, deep with { Threads = threads }) : Ai.Decide(v, seed, level, level.Quick);
}
