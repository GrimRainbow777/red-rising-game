using System.Diagnostics;
using RedRising.Rules;

static partial class Probe
{
    /// <summary>Times the quiet engine: copies of states from whole matches, played on for a few turns by today's planner.</summary>
    public static void Fast(MapSize map, int turns, int houses, int passes = 4)
    {
        var states = new List<GameState>();
        for (ulong seed = 1; seed <= 10; seed++) { var e = Engine.NewMatch(Sim.Config(seed, turns, houses, Difficulty.Harsh, map)); while (!e.S.Over) { if (e.S.Turn % 4 == 1) states.Add(Fork.Of(e.S)); e.Resolve(Sim.AllAi(e)); } }
        double T(long a) => Stopwatch.GetElapsedTime(a).TotalMicroseconds; string line = "";
        for (int pass = 0; pass < passes; pass++)
        {
            double fork = 0, view = 0, plan = 0, resolve = 0; int nf = 0, np = 0, nr = 0; long bytes = GC.GetAllocatedBytesForCurrentThread(); long whole = Stopwatch.GetTimestamp();
            foreach (var s in states) for (int again = 0; again < 3; again++)
            {
                long t = Stopwatch.GetTimestamp(); var e = new Engine(Fork.Of(s), true); fork += T(t); nf++;
                for (int k = 0; k < 6 && !e.S.Over; k++)
                {
                    var all = new List<Order>[houses];
                    foreach (var h in e.S.Houses) { t = Stopwatch.GetTimestamp(); var v = PlayerView.Light(e.S, h.Seat); view += T(t); t = Stopwatch.GetTimestamp(); all[h.Seat] = Ai.Decide(v, (ulong)again); plan += T(t); np++; }
                    t = Stopwatch.GetTimestamp(); e.Resolve(all); resolve += T(t); nr++;
                }
            }
            line = $"{map,-6} {houses} Houses: fork {fork / nf:0.0} us, view {view / np:0.0} us, planner {plan / np:0.0} us, resolve {resolve / nr:0.0} us; one simulated turn {T(whole) / nr:0.0} us, {(GC.GetAllocatedBytesForCurrentThread() - bytes) / nr / 1024} KB";
        }
        Console.WriteLine(line);
#if PROBE
        Console.WriteLine("   " + string.Join(", ", Engine.Parts.OrderByDescending(x => x.Value.Us).Select(x => $"{x.Key} {x.Value.Us / Engine.Laps:0.0}us {x.Value.Bytes / 1024.0 / Engine.Laps:0.0}KB"))); Engine.Parts.Clear(); Engine.Laps = 0;
#endif
    }
}
