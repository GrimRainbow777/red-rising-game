using System.Diagnostics;
using RedRising.Rules;

static partial class Probe
{
    /// <summary>
    /// How long a player waits for all computer Houses of one turn, and how long the garbage collector stops the whole game meanwhile. The work is kept to some of the processors: give the number of the first one.
    /// (On the computer where this was written 0 to 15 are fast ones and 16 to 27 slow ones, about as fast as an ordinary older PC.)
    /// </summary>
    static void Clock((string Key, MapSize Map, int Turns, int Houses) kind, Depth d, int threads, int first, int matches)
    {
        if (OperatingSystem.IsWindows()) { long mask = 0; for (int k = 0; k <= threads; k++) mask |= 1L << (first < 16 ? first + 2 * k : first + k); Process.GetCurrentProcess().ProcessorAffinity = (nint)mask; }
        var all = new List<double>(); var stops = new List<double>(); int houses = kind.Houses, gcs = GC.CollectionCount(0); long bytes = GC.GetTotalAllocatedBytes(), seen = GC.GetGCMemoryInfo(GCKind.Any).Index;
        for (int m = 0; m < matches; m++)
        {
            var c = Sim.Config((ulong)(600 + m), kind.Turns, houses, Difficulty.Harsh, kind.Map); var e = Engine.NewMatch(c); var moves = new IReadOnlyList<Order>[houses];
            while (!e.S.Over)
            {
                moves[0] = Ai.Decide(e.View(0), c.Seed); var views = Enumerable.Range(1, houses - 1).Select(e.View).ToArray(); int next = 0, left = threads; long t = Stopwatch.GetTimestamp();
                for (int k = 0; k < threads; k++) new Thread(() => { for (int i; (i = Interlocked.Increment(ref next)) < houses;) moves[i] = Foresight.Decide(views[i - 1], c.Seed, d with { Threads = Math.Max(1, threads / (houses - 1)) }); Interlocked.Decrement(ref left); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start();
                // This thread stands for the game, which goes on meanwhile. It notes every stop.
                while (Volatile.Read(ref left) > 0) { Thread.SpinWait(200); var info = GC.GetGCMemoryInfo(GCKind.Any); if (info.Index != seen) { seen = info.Index; stops.Add(info.PauseDurations[0].TotalMilliseconds); } }
                all.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds); e.Resolve(moves);
            }
        }
        double At(List<double> x, double part) => x.Count == 0 ? 0 : x[Math.Min(x.Count - 1, (int)(x.Count * part))]; all.Sort(); stops.Sort(); int n = all.Count;
        Console.WriteLine($"{kind.Key}: {houses - 1} Houses on {threads} threads from processor {first}: {all.Average():0} ms a turn, 99% below {At(all, .99):0}, longest {all[^1]:0} [{n} turns]; {(GC.GetTotalAllocatedBytes() - bytes) / 1e6 / n:0} MB and {(double)(GC.CollectionCount(0) - gcs) / n:0.0} collections a turn, which stop the game for {stops.Sum() / n:0.0} ms: half below {At(stops, .5):0.00}, 99% below {At(stops, .99):0.0}, longest {At(stops, 1):0.0}");
    }

    /// <summary>What the parts of an imagined turn cost on one thread: positions from whole matches, played on for two turns.</summary>
    static void Parts((string Key, MapSize Map, int Turns, int Houses) kind)
    {
        var states = new List<GameState>(); for (ulong seed = 1; seed <= 10; seed++) { var e = Even(seed, kind.Turns, kind.Houses, kind.Map); while (!e.S.Over) { if (e.S.Turn % 4 == 1) states.Add(Fork.Of(e.S)); e.Resolve(Quick(e, _ => Leaning.Keen)); } }
        var sum = new Dictionary<string, (double Us, double Bytes, int N)>(); T Time<T>(string part, Func<T> work) { long b = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp(); var x = work(); double us = Stopwatch.GetElapsedTime(t).TotalMicroseconds; b = GC.GetAllocatedBytesForCurrentThread() - b; var o = sum.GetValueOrDefault(part); sum[part] = (o.Us + us, o.Bytes + b, o.N + 1); return x; }
        for (int pass = 0; pass < 5; pass++)
        {
            sum.Clear(); // the first rounds only warm up
            foreach (var s in states) for (ulong again = 0; again < 4; again++)
            {
                var v = PlayerView.For(s, 0); if (v.Me.Alive) Time("belief", () => Belief.Of(v, again)); var e = Time("fork", () => new Engine(Fork.Of(s), again + 1));
                for (int k = 0; k < 2 && !e.S.Over; k++) { var all = e.S.Houses.Select(h => { var light = Time("view", () => PlayerView.Light(e.S, h.Seat)); return Time("planner", () => Ai.Decide(light, again, Difficulty.Harsh, Leaning.Keen)); }).ToArray(); Time("resolve", () => { e.Resolve(all); return 0; }); }
                Time("outlook", () => Prospect.Chance(e.S, 0));
            }
        }
        Console.WriteLine($"{kind.Key}: " + string.Join(", ", sum.Select(x => $"{x.Key} {x.Value.Us / x.Value.N:0.0} us {x.Value.Bytes / 1024 / x.Value.N:0.0} KB")));
    }

    /// <summary>A number over all orders of many matches and their last states.</summary>
    static void Print(int threads)
    {
        ulong sum = 0; Parallel.For(1, 241, On(threads), i =>
        {
            var map = (MapSize)(i % 4); ulong own = 17; void Add(string s) { foreach (char c in s) own = own * 1099511628211 + c; } var e = Engine.NewMatch(Sim.Config((ulong)i, i % 7 == 0 ? 20 : 60, Math.Min(Lore.MaxHouses(map), 2 + i % 5), (Difficulty)(i % 3), map, i % 2 == 0));
            while (!e.S.Over) { var all = Sim.AllAi(e); foreach (var o in all.SelectMany(x => x)) Add(o.ToString()); e.Resolve(all); } Add(Save.Write(e.S)); lock (Mix) sum += own * (ulong)i;
        });
        Console.WriteLine($"fingerprint {sum:x}");
    }
}
