using System.Diagnostics;
using RedRising.Rules;

static partial class Probe
{
    /// <summary>One House that thinks in its own way against Harsh ones of today, with equal income for everybody. The match is the real one, and the thinker gets the same view as any player.</summary>
    public static (double Share, double Error) Arena(string name, Func<PlayerView, ulong, List<Order>> think, MapSize map, int turns, int houses, int n, int threads, int from = 9000, Leaning? rivals = null, bool say = true, bool story = false, Func<PlayerView, ulong, List<Order>>? foe = null)
    {
        int won = 0; var times = new System.Collections.Concurrent.ConcurrentBag<double>(); var watch = Stopwatch.StartNew(); double land = 0; var kinds = new System.Collections.Concurrent.ConcurrentDictionary<(bool, OrderKind), int>(); var ends = new System.Collections.Concurrent.ConcurrentDictionary<string, int>(); int mine = 0, theirs = 0; long length = 0;
        Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
        {
            var c = Sim.Config((ulong)(from + i), turns, houses, Difficulty.Harsh, map); c.Seats = [.. c.Seats.Select(x => x with { Human = true })]; var e = new Engine(Engine.NewMatch(c).S, true); var all = new List<Order>[houses];
            while (!e.S.Over)
            {
                for (int k = 1; k < houses; k++) all[k] = foe != null ? foe(PlayerView.For(e.S, k), c.Seed) : Ai.Decide(PlayerView.Light(e.S, k), c.Seed, Difficulty.Harsh, rivals ?? Leaning.Plain);
                var v = PlayerView.For(e.S, 0); long t = Stopwatch.GetTimestamp(); all[0] = think(v, c.Seed); if (v.Me.Alive) times.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds);
                // Nothing illegal may slip through, because this engine trusts its orders.
                var ok = new List<Order>(); foreach (var o in all[0]) if (Checker.Problem(v, ok, o) is { } why) throw new Exception($"{o}: {why}"); else ok.Add(o);
                if (story) for (int k = 0; k < houses; k++) if (e.S.Houses[k].Alive) { if (k == 0) Interlocked.Increment(ref mine); else Interlocked.Increment(ref theirs); foreach (var o in all[k]) kinds.AddOrUpdate((k == 0, o.Kind), 1, (_, x) => x + 1); } e.Resolve(all);
            }
            if (e.S.Winner == 0) Interlocked.Increment(ref won); Interlocked.Add(ref length, e.S.Turn); if (story) ends.AddOrUpdate($"{(e.S.Winner == 0 ? "won" : e.S.Winner < 0 ? "nobody" : e.S.Houses[0].Alive ? "lost" : "fell")} by {e.S.Outcome}", 1, (_, x) => x + 1); lock (times) land += e.S.Regions.Count(r => r.Owner == 0);
        });
        double p = (double)won / n, error = 1.96 * Math.Sqrt(p * (1 - p) / n); var ms = times.Order().ToList();
        if (say) Console.WriteLine($"{name,-34} {map,-6} {turns,3} turns, 1 against {houses - 1}: wins {100 * p:0.0}% +-{100 * error:0.0} ({p * houses:0.00} x fair), land {land / n:0.0}, {ms.Average():0} ms a decision (99%: {ms[(int)(ms.Count * .99)]:0}) [{n} matches, {watch.Elapsed.TotalSeconds:0}s]");
        if (story) { Console.WriteLine($"   ends after {(double)length / n:0} turns: {string.Join(", ", ends.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100.0 * x.Value / n:0}%"))}"); Console.WriteLine("   orders each turn, its own and those of one rival: " + string.Join(", ", Enum.GetValues<OrderKind>().Select(k => (k, a: kinds.GetValueOrDefault((true, k)) / (double)mine, b: kinds.GetValueOrDefault((false, k)) / (double)theirs)).Where(x => x.a + x.b > .02).OrderByDescending(x => x.a).Select(x => $"{x.k} {x.a:0.00}/{x.b:0.00}"))); }
        return (p, error);
    }
    public static void Contest(string name, Func<PlayerView, ulong, List<Order>> think, int n, int threads, string maps, Leaning? rivals, bool story = false, Func<PlayerView, ulong, List<Order>>? foe = null)
    {
        foreach (var (key, m, t, h) in new[] { ("m3", MapSize.Mars, 40, 3), ("m4", MapSize.Mars, 40, 4), ("m2", MapSize.Mars, 40, 2), ("c4", MapSize.Core, 60, 4), ("c5", MapSize.Core, 60, 5), ("s5", MapSize.System, 80, 5), ("s6", MapSize.System, 80, 6) }) if (maps.Split(',').Contains(key)) Arena(name, think, m, t, h, n, threads, rivals: rivals, story: story, foe: foe);
    }
}
