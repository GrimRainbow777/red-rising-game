using RedRising.Rules;

static partial class Probe
{
    /// <summary>How far ahead is it worth to look? Plans of the same position are judged after a few turns, and compared with what they come to when the matches are played to the end.</summary>
    public static void Lab(MapSize map, int turns, int houses, int positions, int threads, Leaning self, Leaning[] others, int worlds)
    {
        int[] depths = [1, 2, 3, 4, 6, 9, 13]; var rows = new System.Collections.Concurrent.ConcurrentBag<double[]>();
        Parallel.For(0, positions, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
        {
            var c = Sim.Config((ulong)(70000 + i), turns, houses, Difficulty.Harsh, map); c.Seats = [.. c.Seats.Select(x => x with { Human = true })]; var e = new Engine(Engine.NewMatch(c).S, true); int stop = 2 + (int)(new Rng((ulong)i).Next() % (ulong)(turns * 3 / 4));
            while (!e.S.Over && e.S.Turn < stop) e.Resolve(e.S.Houses.Select(h => Ai.Decide(PlayerView.Light(e.S, h.Seat), c.Seed, Difficulty.Harsh, self)).ToArray()); if (e.S.Over || !e.S.Houses[0].Alive) return;
            var v = PlayerView.For(e.S, 0); var plans = new List<List<Order>> { Ai.Decide(v, 1, Difficulty.Harsh, self) }; var p = new Planner(v, 1, Difficulty.Harsh, self); p.Think(); var rng = new Rng((ulong)i + 99);
            // Half of the plans come from other leanings, the other half are the usual one with one idea more or less.
            foreach (var o in others.Take(5)) plans.Add(Ai.Decide(v, 1, Difficulty.Harsh, o)); var scores = p.Ideas.Select(x => x.Score).ToArray();
            for (int k = 0; k < 6 && scores.Length > 3; k++) { var y = (double[])scores.Clone(); int at = Enumerable.Range(0, y.Length).OrderByDescending(j => y[j]).ElementAt(Math.Min(y.Length - 1, rng.Int(14))); y[at] = k % 2 == 0 ? 1e9 : -1; plans.Add(p.Pick(y)); }
            var d = new Depth { Self = self, Others = self, Rollouts = worlds }; var truth = Foresight.Table(v, 5, plans, d with { Turns = 999, Rollouts = worlds * 2 }); double[] real = [.. truth.Select(x => x.Average())]; double level = real.Average();
            double noiseTruth = Enumerable.Range(1, plans.Count - 1).Average(a => { var diff = truth[a].Zip(truth[0], (x, y) => x - y).ToArray(); double m = diff.Average(); return diff.Sum(x => (x - m) * (x - m)) / (diff.Length - 1); });
            rows.Add([99, noiseTruth, Enumerable.Range(1, plans.Count - 1).Average(a => (real[a] - real[0]) * (real[a] - real[0])) - noiseTruth / truth[0].Length, 0, 0, level, 1]);
            foreach (int k in depths)
            {
                long t = System.Diagnostics.Stopwatch.GetTimestamp(); var table = Foresight.Table(v, 777, plans, d with { Turns = k }); double us = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMicroseconds / table.Length / worlds; double noise = 0, signal = 0, both = 0; int n = plans.Count - 1;
                for (int a = 1; a <= n; a++) { var diff = table[a].Zip(table[0], (x, y) => x - y).ToArray(); double m = diff.Average(), s2 = diff.Sum(x => (x - m) * (x - m)) / (worlds - 1); noise += s2 / n; signal += (m * m - s2 / worlds) / n; both += m * (real[a] - real[0]) / n; }
                rows.Add([k, noise, signal, both, us, table.Average(x => x.Average()) - level, 1]);
            }
        });
        double truthVar = rows.Where(r => r[0] == 99).Average(r => r[2]); Console.WriteLine($"{map} {houses} Houses, {rows.Count(r => r[0] == 99)} positions. Played to the end: plans differ by {100 * Math.Sqrt(Math.Max(0, truthVar)):0.00}% (true spread), noise of one pair {100 * Math.Sqrt(rows.Where(r => r[0] == 99).Average(r => r[1])):0.0}%");
        foreach (int k in depths)
        {
            var x = rows.Where(r => r[0] == k).ToList(); double noise = x.Average(r => r[1]), signal = x.Average(r => r[2]), both = x.Average(r => r[3]), us = x.Average(r => r[4]), corr = both / Math.Sqrt(Math.Max(1e-12, signal * truthVar));
            Console.WriteLine($"  {k,2} turns: spread {100 * Math.Sqrt(Math.Max(0, signal)):0.00}%, noise of one pair {100 * Math.Sqrt(noise):0.0}%, agrees with the end {corr:0.00}, off by {100 * x.Average(r => r[5]):0.0}%, {us:0} us each; worth per second {both * both / signal / truthVar * signal / noise / us * 1e6:0.0}");
        }
    }
}
