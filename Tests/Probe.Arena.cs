using System.Collections.Concurrent;
using System.Diagnostics;
using RedRising.Rules;

static partial class Probe
{
    /// <summary>One House that thinks in its own way against others with equal income. The match is the real one, and the thinker gets the same view as any player.</summary>
    static void Arena(string name, Func<PlayerView, ulong, List<Order>> think, (string Key, MapSize Map, int Turns, int Houses) kind, int n, int threads, Func<PlayerView, ulong, List<Order>>? foe, Leaning rivals, bool story)
    {
        int houses = kind.Houses, won = 0, mine = 0, theirs = 0; long length = 0; double land = 0; var times = new ConcurrentBag<double>(); var watch = Stopwatch.StartNew(); var kinds = new ConcurrentDictionary<(bool, OrderKind), int>(); var ends = new ConcurrentDictionary<string, int>();
        Parallel.For(0, n, On(threads), i =>
        {
            var e = Even((ulong)(9000 + i), kind.Turns, houses, kind.Map); ulong seed = e.S.Config.Seed; var all = new List<Order>[houses];
            while (!e.S.Over)
            {
                for (int k = 1; k < houses; k++) all[k] = foe != null ? foe(PlayerView.For(e.S, k), seed) : Ai.Decide(PlayerView.Light(e.S, k), seed, Difficulty.Harsh, rivals);
                var v = PlayerView.For(e.S, 0); long t = Stopwatch.GetTimestamp(); all[0] = think(v, seed); if (v.Me.Alive) times.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds);
                // Nothing illegal may slip through, because this engine trusts its orders.
                var ok = new List<Order>(); foreach (var o in all[0]) if (Checker.Problem(v, ok, o) is { } why) throw new Exception($"{o}: {why}"); else ok.Add(o);
                if (story) for (int k = 0; k < houses; k++) if (e.S.Houses[k].Alive) { if (k == 0) Interlocked.Increment(ref mine); else Interlocked.Increment(ref theirs); foreach (var o in all[k]) kinds.AddOrUpdate((k == 0, o.Kind), 1, (_, x) => x + 1); } e.Resolve(all);
            }
            if (e.S.Winner == 0) Interlocked.Increment(ref won); Interlocked.Add(ref length, e.S.Turn); ends.AddOrUpdate($"{(e.S.Winner == 0 ? "won" : e.S.Winner < 0 ? "nobody" : e.S.Houses[0].Alive ? "lost" : "fell")} by {e.S.Outcome}", 1, (_, x) => x + 1); lock (times) land += e.S.Regions.Count(r => r.Owner == 0);
        });
        double p = (double)won / n, error = 1.96 * Math.Sqrt(p * (1 - p) / n); var ms = times.Order().ToList();
        Console.WriteLine($"{name,-24} {kind.Key} {kind.Turns} turns, 1 against {houses - 1}: wins {100 * p:0.0}% +-{100 * error:0.0} ({p * houses:0.00} x fair), land {land / n:0.0}, {ms.Average():0} ms a decision (99%: {ms[(int)(ms.Count * .99)]:0}) [{n} matches, {watch.Elapsed.TotalSeconds:0}s]"); if (!story) return;
        Console.WriteLine($"   ends after {(double)length / n:0} turns: {string.Join(", ", ends.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100.0 * x.Value / n:0}%"))}");
        Console.WriteLine("   orders each turn, its own and those of one rival: " + string.Join(", ", Enum.GetValues<OrderKind>().Select(k => (k, a: kinds.GetValueOrDefault((true, k)) / (double)mine, b: kinds.GetValueOrDefault((false, k)) / (double)theirs)).Where(x => x.a + x.b > .02).OrderByDescending(x => x.a).Select(x => $"{x.k} {x.a:0.00}/{x.b:0.00}")));
    }

    /// <summary>
    /// How much better than the quick planner's plan is the one that a search finds? Both are played on in many new imagined matches, for many turns. This needs far fewer matches than counting who wins, so it is the tool for choosing the numbers of a search.
    /// The matches are imagined, so mistakes of Belief do not show here.
    /// </summary>
    static void Gain(string name, Func<PlayerView, ulong, List<Order>> think, (string Key, MapSize Map, int Turns, int Houses) kind, int positions, int threads, Leaning self, int worlds, int ahead)
    {
        var gain = new double[positions]; var ms = new double[positions]; int same = 0;
        Parallel.For(0, positions, On(threads), i =>
        {
            ulong salt = (ulong)i; Engine e; int stop = 1 + (int)(new Rng(salt + 7).Next() % (ulong)(kind.Turns - 1));
            do { e = Even(90000 + salt, kind.Turns, kind.Houses, kind.Map); while (!e.S.Over && e.S.Turn < stop) e.Resolve(Quick(e, _ => self)); salt += 100000; } while (e.S.Over || !e.S.Houses[0].Alive);
            var v = PlayerView.For(e.S, 0); ulong seed = e.S.Config.Seed; var plain = Ai.Decide(v, seed, Difficulty.Harsh, self); long t = Stopwatch.GetTimestamp(); var found = think(v, seed); ms[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
            if (found.SequenceEqual(plain)) { Interlocked.Increment(ref same); return; }
            var table = Foresight.Table(v, 424242 + salt, [plain, found], new Depth(worlds, ahead) { Self = self, Others = self }); gain[i] = table[1].Average() - table[0].Average();
        });
        double m = gain.Average(), se = Math.Sqrt(gain.Sum(x => (x - m) * (x - m)) / positions / (positions - 1)); Console.WriteLine($"{name,-24} {kind.Key}: gains {100 * m:0.00}% +-{196 * se:0.00} each turn, {ms.Average():0} ms, no change in {100.0 * same / positions:0}%");
    }
}
