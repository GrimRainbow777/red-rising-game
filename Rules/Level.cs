namespace RedRising.Rules;

/// <summary>How the quick planner thinks. Simple misjudges odds, sends one column at a time and leaves borders thin. Sound plans with two columns and guards what matters. Sharp wastes nothing, fights one war at a time, and knows that on the last turns only land and a good name still count.</summary>
public enum Wit { Simple, Sound, Sharp }

/// <summary>What a computer House earns for each credit of a person with the same land: this share, times how many provinces the person has for each one of the House, but never less or more than the bounds. So they keep pace: whoever is larger than the person earns less, and whoever has fallen behind earns more.</summary>
public sealed record Purse(double Share, double Least, double Most);

/// <summary>
/// Everything that a level of the computer Houses changes, in one place. The rules of the game are the same on all of them.
/// What is not named in the table below is what the hardest levels do: they earn what a person earns, leave nobody alone, and never ask who is a person.
/// How hard each level is for which kind of player shows the command "levels" of the tests. When the brain has changed, run it again and turn these: Noise and the leaning of the quick planner, Slack, Rollouts and the leanings of a House that looks ahead, and only on Gentle and Fair the purse.
/// </summary>
/// <param name="Name">What the screen calls it.</param>
/// <param name="For">Whom it is for, in a short sentence, and Mind: how they think.</param>
/// <param name="Deep">How the House looks ahead, or null when the quick planner decides alone.</param>
/// <param name="Quick">The numbers by which the quick planner weighs what it could do.</param>
public sealed record Level(Difficulty Difficulty, string Name, string For, string Mind, Depth? Deep, Leaning Quick, Wit Wit = Wit.Sharp)
{
    /// <summary>All levels, the easiest first. The order of the enum says nothing, because new ones are added at its end.</summary>
    public static readonly IReadOnlyList<Level> All =
    [
        new(Difficulty.Gentle, "Gentle", "For a first match.", "They think simply, send one column at a time and misjudge their chances. If you claim the seat, they are slow to wake up.", null, Leaning.Plain, Wit.Simple)
            { Noise = .6, Purse = new(.35, .2, .55), Calm = [.3, .4, .6, .6], Patient = true, Courtesy = .25, ClaimFrom = .6, Doze = .5 },
        new(Difficulty.Fair, "Fair", "For whoever knows the rules.", "They guard what matters, but they misjudge a thing now and then. If one House towers over all others, the rest close ranks against it.", null, Between(Leaning.Plain, Leaning.Keen, 0), Wit.Sound)
            { Noise = .6, Purse = new(.6, .3, 1.5), Calm = [0, .3, .35, .35], Courtesy = .25 },
        new(Difficulty.Stern, "Stern", "For whoever wins on Fair.", "They make mistakes, but they need no help and spare nobody. If one House towers over all others, the rest close ranks against it.", null, Between(Leaning.Plain, Leaning.Keen, 0), Wit.Sound)
            { Noise = 1 },
        new(Difficulty.Harsh, "Harsh", "For the experienced.", "Before they act they try several plans in their heads, and think of the turn after this one. They waste little and forgive nothing.", new Depth(40) { Rounds = 1, Slack = .3, Leanings = [.. Leaning.Moods.Select(m => Between(Leaning.Plain, m, .2))] }, Leaning.Keen) { Peace = 2.7 },
        new(Difficulty.Peerless, "Peerless", "For the best.", "Before they act they try hundreds of plans in their heads, and ask what you could do about each. This is the best they have. Expect to lose.", new Depth(), Leaning.Keen) { Peace = 2.7 },
    ];
    /// <summary>Leanings that lie between two others: 0 is the first, 1 the second. The habits that keep a House from looking foolish are always those of the second: it does not sell the helium-3 that its attacks need, and claims only a seat that it can hold.</summary>
    public static Leaning Between(Leaning a, Leaning b, double t)
    {
        var x = b with { }; foreach (var p in typeof(Leaning).GetProperties()) if (p.PropertyType == typeof(double) && p is { CanWrite: true, Name: not (nameof(Leaning.Fuel) or nameof(Leaning.Rich) or nameof(Leaning.Claim) or nameof(Leaning.Guard)) }) p.SetValue(x, (double)p.GetValue(a)! * (1 - t) + (double)p.GetValue(b)! * t); return x;
    }
    static readonly Level[] by = [.. All.OrderBy(l => l.Difficulty)];
    public static Level Of(Difficulty d) => by[(int)d];
    /// <summary>The level of a match. The opponent in the tutorial is a gentle one that earns a little more, because its lessons were written for that.</summary>
    public static Level Of(GameState s) => s.Lesson == null ? Of(s.Config.Difficulty) : lesson;
    static readonly Level lesson = Of(Difficulty.Gentle) with { Purse = new(.5, .3, .7) };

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
    /// <summary>The same in turns, counted from the first one.</summary>
    public int Quiet(MapSize m, int turns) => Enumerable.Range(1, turns).TakeWhile(t => t / (double)turns < Welcome(m)).Count();
    /// <summary>Whether they wait that long even for a person who already has more land than they do.</summary>
    public bool Patient { get; init; }
    /// <summary>What remains of their wish for a war against a person with much less land than they have. There is no honor in trampling somebody who is still learning to stand.</summary>
    public double Courtesy { get; init; } = 1;

    /// <summary>The share of the match before which they do not claim the seat.</summary>
    public double ClaimFrom { get; init; }
    /// <summary>The share of a claim that goes by before they declare war on whoever made it, and the same in turns.</summary>
    public double Doze { get; init; }
    public int Dozes(int hold) => (int)(Doze * hold);
    /// <summary>How readily they sign a truce when nothing but legions speaks against it. Whoever plans well would rather fight one war at a time.</summary>
    public double Peace { get; init; } = 1;
}

/// <summary>The door to the computer Houses. Whoever runs a match asks here what they do, on this computer or on the one that hosts an online match.</summary>
public static class Rivals
{
    /// <summary>The orders of one House for this turn. The same view and the same seed always give the same orders, on any number of threads. They are taken from the scheduler that this was called on.</summary>
    /// <param name="stop">Ends the thinking within a few milliseconds, with an OperationCanceledException.</param>
    /// <param name="trouble">Hears of a fault in the thinking. The House then falls back to the quick planner, and does nothing when that fails too, so that the match can always go on.</param>
    public static List<Order> Decide(PlayerView v, ulong seed, int threads = 1, CancellationToken stop = default, Action<Exception>? trouble = null) => Decide(v, seed, Level.Of(v.Difficulty), threads, stop, trouble);
    public static List<Order> Decide(PlayerView v, ulong seed, Level level, int threads = 1, CancellationToken stop = default, Action<Exception>? trouble = null)
    {
        if (level.Deep is { } deep) try { return Foresight.Decide(v, seed, deep with { Threads = threads, Stop = stop }); } catch (Exception e) when (!stop.IsCancellationRequested) { trouble?.Invoke(e); }
        try { return Ai.Decide(v, seed, level, level.Quick); } catch (Exception e) { trouble?.Invoke(e); return []; }
    }
}
