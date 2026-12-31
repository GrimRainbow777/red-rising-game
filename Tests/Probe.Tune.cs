using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using RedRising.Rules;

static partial class Probe
{
    public static readonly (MapSize Map, int Turns, int Houses)[] Mix = [(MapSize.Mars, 40, 3), (MapSize.Core, 60, 4), (MapSize.Mars, 40, 4), (MapSize.System, 80, 5), (MapSize.Luna, 40, 3), (MapSize.Mars, 20, 3), (MapSize.Mars, 40, 2), (MapSize.Core, 60, 5), (MapSize.Luna, 80, 4), (MapSize.System, 80, 6)];
    /// <summary>A match in which everybody earns the same, played by the quiet engine.</summary>
    static GameState Quick(MatchConfig c, Func<int, Leaning> who, int threads = 0)
    {
        c.Seats = [.. c.Seats.Select(x => x with { Human = true })]; var e = new Engine(Engine.NewMatch(c).S, true); int n = c.Seats.Count; var all = new List<Order>[n];
        while (!e.S.Over) { for (int i = 0; i < n; i++) all[i] = Ai.Decide(PlayerView.Light(e.S, i), c.Seed, Difficulty.Harsh, who(i)); e.Resolve(all); }
        return e.S;
    }
    static readonly PropertyInfo[] Knobs = [.. typeof(Leaning).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.PropertyType == typeof(double) && p.CanWrite)];
    static double[] Vector(Leaning l) => [.. Knobs.Select(p => Math.Log((double)p.GetValue(l)!))];
    static Leaning From(double[] x) { var l = new Leaning(); for (int i = 0; i < x.Length; i++) Knobs[i].SetValue(l, Math.Exp(x[i])); return l; }
    public static string Text(Leaning l) => "new() { " + string.Join(", ", Knobs.Select(p => FormattableString.Invariant($"{p.Name} = {(double)p.GetValue(l)!:0.###}"))) + " }";
    public static Leaning Parse(string text) { var l = new Leaning(); foreach (var part in text.Replace("new()", "").Trim(' ', '{', '}').Split(',')) { var kv = part.Split('='); Knobs.First(p => p.Name == kv[0].Trim()).SetValue(l, double.Parse(kv[1], CultureInfo.InvariantCulture)); } return l; }

    /// <summary>How often a House with this leaning wins against rivals with another one, in % of a fair share, and the error of that.</summary>
    static double Worth(Leaning one, Leaning[] rest, int from, int count, bool smooth, int threads)
    {
        var sum = new double[count];
        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => sum[i] = Round(one, rest, from + i, smooth)); return sum.Average();
    }
    static double Round(Leaning one, Leaning[] rest, int i, bool smooth)
    {
        var (m, t, h) = Mix[i % Mix.Length]; var s = Quick(Sim.Config((ulong)(100000 + i), t, h, Difficulty.Harsh, m), seat => seat == 0 ? one : rest[(i / Mix.Length + seat) % rest.Length]);
        double fair = 1.0 / h, won = s.Winner == 0 ? 1 : 0; if (!smooth) return won / fair; double total = s.Houses.Sum(x => Engine.Score(s, x)); return (.7 * won + .3 * (total > 0 ? Engine.Score(s, s.Houses[0]) / total : 0)) / fair;
    }

    /// <summary>Finds a better leaning by the cross-entropy method: many small changes of the best one so far, each judged by the same matches.</summary>
    public static void Tune(string file, int minutes, int threads, string start, string rivals)
    {
        var watch = Stopwatch.StartNew(); var rng = new Random(5); var mean = Vector(start == "" ? new Leaning { Rich = 400 } : Parse(File.ReadAllText(start))); int n = mean.Length; var sd = Enumerable.Repeat(.3, n).ToArray();
        Leaning[] rest = rivals == "" ? [Leaning.Plain] : [Leaning.Plain, .. File.ReadAllLines(rivals).Where(l => l.Contains('=')).Select(Parse)]; const int people = 36, best = 9; int matches = 200, seed = 0;
        double Gauss() { double u = 1 - rng.NextDouble(), v = rng.NextDouble(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v); }
        for (int round = 0; watch.Elapsed.TotalMinutes < minutes; round++)
        {
            var all = Enumerable.Range(0, people).Select(k => k == 0 ? (double[])mean.Clone() : [.. mean.Select((x, i) => x + sd[i] * Gauss())]).ToArray(); var score = new double[people, matches]; int from = seed; seed += matches;
            Parallel.For(0, people * matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, j => score[j / matches, j % matches] = Round(From(all[j / matches]), rest, from + j % matches, true));
            var order = Enumerable.Range(0, people).OrderByDescending(k => Enumerable.Range(0, matches).Average(j => score[k, j])).ToArray(); var top = order.Take(best).Select(k => all[k]).ToArray();
            for (int i = 0; i < n; i++) { double m = top.Average(x => x[i]), s = Math.Sqrt(top.Average(x => (x[i] - mean[i]) * (x[i] - mean[i]))); mean[i] += .8 * (m - mean[i]); sd[i] = Math.Max(.05, .6 * sd[i] + .4 * s); }
            Console.WriteLine($"round {round}: mean of all {100 * Enumerable.Range(0, people).Average(k => Enumerable.Range(0, matches).Average(j => score[k, j])):0}, best {100 * Enumerable.Range(0, matches).Average(j => score[order[0], j]):0}, center {100 * Enumerable.Range(0, matches).Average(j => score[0, j]):0}, spread {sd.Average():0.000}, {watch.Elapsed.TotalSeconds:0}s");
            File.WriteAllText(file, Text(From(mean))); if (round % 5 == 4) matches = Math.Min(600, matches + 50);
        }
        Console.WriteLine(Text(From(mean))); Judge(From(mean), 6000, threads);
    }
    public static void Judge(Leaning one, int count, int threads)
    {
        for (int m = 0; m < Mix.Length; m++)
        {
            int won = 0, n = count / Mix.Length; var (map, t, h) = Mix[m]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => { if (Quick(Sim.Config((ulong)(5000000 + i), t, h, Difficulty.Harsh, map), seat => seat == 0 ? one : Leaning.Plain).Winner == 0) Interlocked.Increment(ref won); });
            double p = (double)won / n; Console.WriteLine($"  {map} {t} turns, {h} Houses: wins {100 * p:0.0}% +- {196 * Math.Sqrt(p * (1 - p) / n):0.0} (an equal {100.0 / h:0}%), {p * h:0.00} times a fair share");
        }
    }
}
