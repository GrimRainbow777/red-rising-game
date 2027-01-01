using System.Collections.Concurrent;
using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// What the computer Houses do this turn. They work it out on quiet threads while the people at the screen still plan, each from the view that it had when this began.
/// Nobody's orders are part of a view, so the answer is the same whether it was ready long ago or everybody has to wait for it.
/// </summary>
public sealed class Thinking
{
    /// <summary>How many threads they get while somebody still plans, and how many when everybody waits.</summary>
    static int Few => Math.Clamp(Cores / 4, 1, 3); static int Many => Math.Clamp(Cores - 1, 1, 8);
#if DEBUG
    public static int Cores = System.Environment.ProcessorCount;
#else
    static readonly int Cores = System.Environment.ProcessorCount;
#endif
    readonly CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(Behind.End); readonly CancellationToken stopped; readonly Crew crew = new(); readonly Level level; readonly ulong seed; readonly Task<IReadOnlyList<Order>>[] plans;

    public Thinking(GameState s)
    {
        stopped = stop.Token; level = Level.Of(s.Config.Difficulty); seed = s.Config.Seed;
        // The quick planner needs less than a millisecond, so it answers at once. That also keeps the tutorial in step.
        plans = [.. s.Houses.Select(h => { if (h.Human || !h.Alive) return Task.FromResult<IReadOnlyList<Order>>([]); var v = PlayerView.For(s, h.Seat); return level.Deep == null ? Task.FromResult(Plan(v)) : Behind.Run(() => Plan(v), crew); })];
        if (level.Deep != null) { crew.Hire(Few); Task.WhenAll(plans).ContinueWith(_ => crew.Close(), TaskScheduler.Default); }
    }
    /// <summary>One House decides. If looking ahead fails, the quick planner takes over, so that the match always goes on.</summary>
    IReadOnlyList<Order> Plan(PlayerView v)
    {
        foreach (var way in new[] { level, level with { Deep = null } })
            try { return Rivals.Decide(v, seed, way, Many, stopped); }
            catch (Exception) when (stopped.IsCancellationRequested) { break; }
            catch (Exception e) { GD.PushError($"House {v.Me.Id} failed to decide on turn {v.Turn}: {e}"); }
        return [];
    }
    /// <summary>Whether this House has decided.</summary>
    public bool Done(int seat) => plans[seat].IsCompleted;
    /// <summary>The orders of all computer Houses, by seat. Whoever asks is waiting for them, so the rest gets all threads that this computer can spare. Ends as canceled when the match is left before that.</summary>
    public async Task<IReadOnlyList<Order>[]> Plans() { var all = Task.WhenAll(plans); if (!all.IsCompleted) crew.Hire(Many); var orders = await all; stopped.ThrowIfCancellationRequested(); return orders; }
    /// <summary>Nobody needs the answer any more.</summary>
    public void Stop() { stop.Cancel(); stop.Dispose(); }

    /// <summary>Threads of their own, so that nobody has to feel this work: they give way to the picture, and they leave those alone that build cities and read sounds.</summary>
    sealed class Crew : TaskScheduler
    {
        readonly BlockingCollection<Task> work = []; int count; [ThreadStatic] static Crew? mine;
        public void Hire(int all) { for (; count < all; count++) new Thread(() => { mine = this; foreach (var t in work.GetConsumingEnumerable()) TryExecuteTask(t); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Thinking" }.Start(); }
        public void Close() => work.CompleteAdding();
        protected override void QueueTask(Task t) => work.Add(t);
        protected override bool TryExecuteTaskInline(Task t, bool queued) => mine == this && TryExecuteTask(t);
        protected override IEnumerable<Task> GetScheduledTasks() => work;
    }
}
