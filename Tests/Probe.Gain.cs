using System.Diagnostics;
using RedRising.Rules;

static partial class Probe
{
    /// <summary>
    /// How much better than the quick planner's plan is the one that a search finds? Both are played on in many new imagined matches, for many turns. This needs far fewer matches than counting who wins, so it is the tool for choosing the numbers of a search.
    /// The matches are imagined, so mistakes of Belief do not show here.
    /// </summary>
    public static void Gain(string name, Func<PlayerView, ulong, List<Order>> think, string maps, int positions, int threads, Leaning self, int worlds, int ahead)
    {
        foreach (var (key, map, turns, houses) in new[] { ("m3", MapSize.Mars, 40, 3), ("m4", MapSize.Mars, 40, 4), ("c4", MapSize.Core, 60, 4), ("s5", MapSize.System, 80, 5) }) if (maps.Split(',').Contains(key))
        {
            var gain = new double[positions]; var ms = new double[positions]; var same = new bool[positions];
            Parallel.For(0, positions, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
            {
                ulong salt = (ulong)i; Engine e; MatchConfig c; int stop = 1 + (int)(new Rng(salt + 7).Next() % (ulong)(turns - 1));
                do { c = Sim.Config(90000 + salt, turns, houses, Difficulty.Harsh, map); c.Seats = [.. c.Seats.Select(x => x with { Human = true })]; e = new Engine(Engine.NewMatch(c).S, true); while (!e.S.Over && e.S.Turn < stop) e.Resolve(e.S.Houses.Select(h => Ai.Decide(PlayerView.Light(e.S, h.Seat), c.Seed, Difficulty.Harsh, self)).ToArray()); salt += 100000; } while (e.S.Over || !e.S.Houses[0].Alive);
                var v = PlayerView.For(e.S, 0); var plain = Ai.Decide(v, c.Seed, Difficulty.Harsh, self); long t = Stopwatch.GetTimestamp(); var found = think(v, c.Seed); ms[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                if (found.Count == plain.Count && found.Zip(plain).All(x => x.First.ToString() == x.Second.ToString())) { same[i] = true; return; }
                var table = Foresight.Table(v, 424242 + salt, [plain, found], new Depth(worlds, ahead) { Self = self, Others = self }); gain[i] = table[1].Average() - table[0].Average();
            });
            double m = gain.Average(), se = Math.Sqrt(gain.Sum(x => (x - m) * (x - m)) / positions / (positions - 1)); Console.WriteLine($"{name,-40} {key}: gains {100 * m:0.00}% +-{196 * se:0.00} each turn, {ms.Average():0} ms, no change in {100.0 * same.Count(x => x) / positions:0}%");
        }
    }
}
