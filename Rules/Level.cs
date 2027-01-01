namespace RedRising.Rules;

/// <summary>Everything that a level of the computer Houses changes, in one place. The rules of the game are the same on all of them.</summary>
/// <param name="Name">What the screen calls it.</param>
/// <param name="Deep">How the House looks ahead, or null when the quick planner decides alone.</param>
/// <param name="Quick">The numbers by which the quick planner weighs what it could do.</param>
public sealed record Level(Difficulty Difficulty, string Name, Depth? Deep, Leaning Quick)
{
    /// <summary>All levels, the easiest first. The order of the enum says nothing, because new ones are added at its end.</summary>
    public static readonly IReadOnlyList<Level> All =
    [
        new(Difficulty.Gentle, "Gentle", null, Leaning.Plain),
        new(Difficulty.Fair, "Fair", null, Leaning.Plain),
        new(Difficulty.Stern, "Stern", null, Leaning.Keen),
        new(Difficulty.Harsh, "Harsh", new Depth(120) { Slack = .06 }, Leaning.Keen),
        new(Difficulty.Peerless, "Peerless", new Depth(), Leaning.Keen),
    ];
    public static Level Of(Difficulty d) => All.First(l => l.Difficulty == d);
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
        try { return Ai.Decide(v, seed, level.Difficulty is Difficulty.Gentle or Difficulty.Fair ? level.Difficulty : Difficulty.Harsh, level.Quick); } catch (Exception e) { trouble?.Invoke(e); return []; }
    }
}
