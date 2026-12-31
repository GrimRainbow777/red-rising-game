using System.Diagnostics;
using RedRising.Rules;

static partial class Probe
{
    /// <summary>How long a player would wait for all computer Houses of one turn. The work is kept to some of the processors: on this computer 0-15 are fast ones and 16-27 slow ones, about as fast as an ordinary older PC.</summary>
    public static void Clock(string maps, Depth d, int threads, int first, int matches)
    {
        if (OperatingSystem.IsWindows()) { long mask = 0; for (int k = 0; k < threads; k++) mask |= 1L << (first < 16 ? first + 2 * k : first + k); Process.GetCurrentProcess().ProcessorAffinity = (nint)mask; } ThreadPool.SetMinThreads(threads, 1);
        foreach (var (key, map, turns, houses) in new[] { ("m3", MapSize.Mars, 40, 3), ("m4", MapSize.Mars, 40, 4), ("c5", MapSize.Core, 60, 5), ("s6", MapSize.System, 80, 6) }) if (maps.Split(',').Contains(key))
        {
            var all = new List<double>(); long bytes = GC.GetTotalAllocatedBytes(); int gcs = GC.CollectionCount(0);
            for (int m = 0; m < matches; m++)
            {
                var c = Sim.Config((ulong)(600 + m), turns, houses, Difficulty.Harsh, map); var e = Engine.NewMatch(c); var moves = new IReadOnlyList<Order>[houses];
                while (!e.S.Over)
                {
                    moves[0] = Ai.Decide(e.View(0), c.Seed); var views = Enumerable.Range(1, houses - 1).Select(k => e.View(k)).ToArray(); long t = Stopwatch.GetTimestamp();
                    Parallel.For(0, views.Length, new ParallelOptions { MaxDegreeOfParallelism = threads }, k => moves[k + 1] = Foresight.Decide(views[k], c.Seed, d with { Threads = threads })); all.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds); e.Resolve(moves);
                }
            }
            all.Sort(); Console.WriteLine($"{key}: {houses - 1} Houses think together on {threads} threads from processor {first}: {all.Average():0} ms a turn, half below {all[all.Count / 2]:0}, 99% below {all[(int)(all.Count * .99)]:0}, longest {all[^1]:0} [{all.Count} turns, {(GC.GetTotalAllocatedBytes() - bytes) / 1e6 / all.Count:0} MB and {(double)(GC.CollectionCount(0) - gcs) / all.Count:0.0} collections a turn]");
        }
    }
    /// <summary>The same position has to get the same answer, however many threads work on it.</summary>
    public static void Steady(Depth d, int positions)
    {
        int bad = 0, seen = 0; for (int i = 0; i < positions; i++)
        {
            var (map, t, h) = Mix[i % Mix.Length]; var c = Sim.Config((ulong)(700 + i), t, h, Difficulty.Harsh, map); var e = Engine.NewMatch(c); int stop = 2 + i * 7 % (t / 2); while (!e.S.Over && e.S.Turn < stop) e.Resolve(e.S.Houses.Select(x => (IReadOnlyList<Order>)Ai.Decide(e.View(x.Seat), c.Seed)).ToList()); if (e.S.Over) continue;
            string before = Save.Write(e.S); var v = e.View(i % h); string One(int n) => string.Join("|", Foresight.Decide(v, c.Seed, d with { Threads = n })); string a = One(1), b = One(4), g = One(7); seen++; if (a != b || a != g) { bad++; Console.WriteLine($"DIFFERENT at {i}: {a}\n  {b}"); } if (Save.Write(e.S) != before) { bad++; Console.WriteLine("The match was changed by thinking."); }
            // What nobody may know must not matter: other true values behind the same view give the same answer.
            var s = Save.Read(before); var rng = new Rng(5); foreach (var x in s.Houses) if (x.Seat != i % h) { x.Credits += 300; x.Helium += 77; x.Influence += 50; foreach (var m in x.Moods) m.Loyalty = Math.Clamp(m.Loyalty + rng.Range(-9, 9), 5, 100); foreach (var p in x.Circle) p.Loyalty = 50; }
            foreach (var r in s.Regions) { var known = v.Regions[r.Id]; if (known.Troops == null) r.Troops += 9; if (known.Rising == null && r.Owner != i % h) r.Rising = 33; } if (string.Join("|", Foresight.Decide(PlayerView.For(s, i % h), c.Seed, d)) is var other && other != a) { bad++; Console.WriteLine($"HIDDEN THINGS MATTER at {i}: {a}\n  {other}"); }
        }
        Console.WriteLine($"{seen} positions, {bad} problems");
    }
}
