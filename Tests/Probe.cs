using System.Diagnostics;
using RedRising.Rules;

/// <summary>Times the parts of a simulated turn, for the search of computer Houses.</summary>
static partial class Probe
{
    public static void Cost(MapSize map, int turns, int houses, Difficulty d)
    {
        double view = 0, plan = 0, resolve = 0, copy = 0; long nv = 0, nr = 0; double T(long a) => Stopwatch.GetElapsedTime(a).TotalMicroseconds; long gv = 0, gp = 0, gr = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            view = plan = resolve = copy = 0; nv = nr = 0; gv = gp = gr = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var e = Engine.NewMatch(Sim.Config(seed, turns, houses, d, map));
                while (!e.S.Over)
                {
                    var all = new List<IReadOnlyList<Order>>();
                    foreach (var h in e.S.Houses)
                    {
                        long b = GC.GetAllocatedBytesForCurrentThread(); long t = Stopwatch.GetTimestamp(); var v = e.View(h.Seat); view += T(t); gv += GC.GetAllocatedBytesForCurrentThread() - b;
                        b = GC.GetAllocatedBytesForCurrentThread(); t = Stopwatch.GetTimestamp(); all.Add(Ai.Decide(v, seed)); plan += T(t); nv++; gp += GC.GetAllocatedBytesForCurrentThread() - b;
                    }
                    if (e.S.Turn % 10 == 0) { long t0 = Stopwatch.GetTimestamp(); var x = Save.Read(Save.Write(e.S)); copy += T(t0) * 10; }
                    long c = GC.GetAllocatedBytesForCurrentThread(); long s = Stopwatch.GetTimestamp(); e.Resolve(all); resolve += T(s); nr++; gr += GC.GetAllocatedBytesForCurrentThread() - c;
                }
            }
        }
        Console.WriteLine($"{map} {houses} Houses {turns} turns {d}: View.For {view / nv:0.0} us ({gv / nv / 1024.0:0.0} KB), Planner {plan / nv:0.0} us ({gp / nv / 1024.0:0.0} KB), Resolve {resolve / nr:0.0} us ({gr / nr / 1024.0:0.0} KB), copy by JSON {copy / nr:0.0} us. A whole turn {(view + plan + resolve) / nr:0.0} us");
    }
}
