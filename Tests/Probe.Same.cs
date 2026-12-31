using RedRising.Rules;

static partial class Probe
{
    /// <summary>What the rules know of a match, without anything that was only told.</summary>
    static string Facts(GameState s) { var c = Fork.Of(s); return Save.Write(c); }
    /// <summary>Plays matches and lets a quiet engine follow the same orders. Both have to come to the same state on every turn.</summary>
    public static void Same()
    {
        int turns = 0, wrong = 0;
        Parallel.For(1, 41, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i =>
        {
            var map = (MapSize)(i % 4); var e = Engine.NewMatch(Sim.Config((ulong)i, 60, Math.Min(6, 2 + i % 5) is var n && n > Lore.MaxHouses(map) ? Lore.MaxHouses(map) : n, (Difficulty)(i % 3), map, i % 2 == 0));
            var q = new Engine(Fork.Of(e.S), quiet: true);
            while (!e.S.Over)
            {
                var all = Sim.AllAi(e); var light = q.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(PlayerView.Light(q.S, h.Seat), e.S.Config.Seed)).ToList();
                for (int k = 0; k < all.Count; k++) if (!all[k].SequenceEqual(light[k])) { if (Interlocked.Increment(ref wrong) < 5) Console.WriteLine($"other orders: match {i} {map} turn {e.S.Turn} seat {k}\n  {Save.WriteOrders(all[k])}\n  {Save.WriteOrders(light[k])}"); return; }
                e.Resolve(all); q.Resolve(light); Interlocked.Increment(ref turns); string a = Facts(e.S), b = Facts(q.S);
                if (a != b) { if (Interlocked.Increment(ref wrong) < 5) { int at = Enumerable.Range(0, Math.Min(a.Length, b.Length)).FirstOrDefault(j => a[j] != b[j]); Console.WriteLine($"other state: match {i} {map} turn {e.S.Turn}: {a.Substring(Math.Max(0, at - 80), 120)}\n   {b.Substring(Math.Max(0, at - 80), 120)}"); } return; }
            }
        });
        Console.WriteLine($"quiet engine and light view: {turns} turns compared, {wrong} differences");
    }
}
