using System.Diagnostics;
using RedRising.Rules;

static partial class Probe
{
    /// <summary>How well a House with this leaning does in one match, in parts of a fair share. Land counts a little too, so that a match says more than yes or no.</summary>
    static double Round(Leaning one, Leaning[] rest, int i)
    {
        var (map, turns, h) = Mix[i % Mix.Length]; var s = Finish(Even((ulong)(100000 + i), turns, h, map), seat => seat == 0 ? one : rest[(i / Mix.Length + seat) % rest.Length]);
        double total = s.Houses.Sum(x => Engine.Score(s, x)); return (.7 * (s.Winner == 0 ? 1 : 0) + .3 * (total > 0 ? Engine.Score(s, s.Houses[0]) / total : 0)) * h;
    }

    /// <summary>Finds a better leaning by the cross-entropy method: many small changes of the best one so far, each judged by the same matches.</summary>
    static void Tune(string file, int minutes, int threads, Leaning start, Leaning[] rivals)
    {
        var watch = Stopwatch.StartNew(); var rng = new Random(5); var mean = Vector(start); int n = mean.Length; var sd = Enumerable.Repeat(.3, n).ToArray(); Leaning[] rest = [Leaning.Plain, .. rivals]; const int people = 36, best = 9; int matches = 200, seed = 0;
        double Gauss() => Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble());
        for (int round = 0; watch.Elapsed.TotalMinutes < minutes; round++)
        {
            var all = Enumerable.Range(0, people).Select(k => k == 0 ? (double[])mean.Clone() : [.. mean.Select((x, i) => x + sd[i] * Gauss())]).ToArray(); var score = new double[people, matches]; int from = seed; seed += matches;
            Parallel.For(0, people * matches, On(threads), j => score[j / matches, j % matches] = Round(From(all[j / matches]), rest, from + j % matches)); double Mean(int k) => Enumerable.Range(0, matches).Average(j => score[k, j]);
            var order = Enumerable.Range(0, people).OrderByDescending(Mean).ToArray(); var top = order.Take(best).Select(k => all[k]).ToArray();
            for (int i = 0; i < n; i++) { double m = top.Average(x => x[i]), s = Math.Sqrt(top.Average(x => (x[i] - mean[i]) * (x[i] - mean[i]))); mean[i] += .8 * (m - mean[i]); sd[i] = Math.Max(.05, .6 * sd[i] + .4 * s); }
            Console.WriteLine($"round {round}: mean of all {100 * Enumerable.Range(0, people).Average(Mean):0}, best {100 * Mean(order[0]):0}, center {100 * Mean(0):0}, spread {sd.Average():0.000}, {watch.Elapsed.TotalSeconds:0}s");
            File.WriteAllText(file, Text(From(mean))); if (round % 5 == 4) matches = Math.Min(600, matches + 50);
        }
        Console.WriteLine(Text(From(mean))); Judge(From(mean), 6000, threads);
    }
    static void Judge(Leaning one, int count, int threads)
    {
        foreach (var (map, turns, h) in Mix)
        {
            int won = 0, n = count / Mix.Length; Parallel.For(0, n, On(threads), i => { if (Finish(Even((ulong)(5000000 + i), turns, h, map), seat => seat == 0 ? one : Leaning.Plain).Winner == 0) Interlocked.Increment(ref won); });
            double p = (double)won / n; Console.WriteLine($"  {map} {turns} turns, {h} Houses: wins {100 * p:0.0}% +- {196 * Math.Sqrt(p * (1 - p) / n):0.0} (an equal {100.0 / h:0}%), {p * h:0.00} times a fair share");
        }
    }
}
