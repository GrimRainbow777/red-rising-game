using RedRising.Rules;

static partial class Probe
{
    /// <summary>A number over all orders of many matches. It must not change when a change of the code should change nothing.</summary>
    public static void Print()
    {
        ulong sum = 0; Parallel.For(1, 241, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
        {
            var map = (MapSize)(i % 4); int n = Math.Min(Lore.MaxHouses(map), 2 + i % 5); ulong own = 17; var e = Engine.NewMatch(Sim.Config((ulong)i, i % 7 == 0 ? 20 : 60, n, (Difficulty)(i % 3), map, i % 2 == 0));
            while (!e.S.Over) { var all = Sim.AllAi(e); foreach (var o in all.SelectMany(x => x)) foreach (char c in o.ToString()) own = own * 1099511628211 + c; e.Resolve(all); }
            foreach (char c in Save.Write(e.S)) own = own * 1099511628211 + c; lock (typeof(Probe)) sum += own * (ulong)i;
        });
        Console.WriteLine($"fingerprint {sum:x}");
    }
}
