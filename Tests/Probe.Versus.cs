using System.Diagnostics;
using System.Globalization;
using RedRising.Rules;

static partial class Probe
{
    /// <summary>A way to think, written as "rollouts=400,rounds=6". What is left out stays as it is in the game. "quick" is the quick planner alone.</summary>
    static (string Name, Func<GameState, int, ulong, List<Order>> Think) Thinker(string text)
    {
        if (text == "quick") return (text, (s, seat, seed) => Ai.Decide(PlayerView.Light(s, seat), seed, Difficulty.Harsh, Leaning.Keen)); if (text == "plain") return (text, (s, seat, seed) => Ai.Decide(PlayerView.Light(s, seat), seed, Difficulty.Harsh)); if (text.StartsWith("old") && Older != null) return (text, Older(text)); var d = new Depth();
        foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries).Where(p => p.Contains('='))) { var kv = part.Split('='); var p = typeof(Depth).GetProperties().First(p => p.Name.Equals(kv[0], StringComparison.OrdinalIgnoreCase)); p.SetValue(d, p.PropertyType == typeof(bool) ? kv[1] == "1" : Convert.ChangeType(kv[1], p.PropertyType, CultureInfo.InvariantCulture)); }
        return (text == "" ? "as in the game" : text, (s, seat, seed) => Foresight.Decide(PlayerView.For(s, seat), seed, d));
    }
    /// <summary>The door for an earlier version of the rules in the same program: "old". Only an experiment fills it.</summary>
    static Func<string, Func<GameState, int, ulong, List<Order>>>? Older;
    static readonly (string Key, MapSize Map, int Turns, int Houses)[] Fields = [("m3", MapSize.Mars, 40, 3), ("m4", MapSize.Mars, 40, 4), ("l4", MapSize.Luna, 40, 4), ("c4", MapSize.Core, 60, 4), ("c5", MapSize.Core, 60, 5), ("s5", MapSize.System, 80, 5), ("s6", MapSize.System, 80, 6)];
    static MatchConfig Equal(ulong seed, int turns, int houses, MapSize map) { var c = Sim.Config(seed, turns, houses, Difficulty.Harsh, map); c.Seats = [.. c.Seats.Select(x => x with { Human = true })]; return c; }

    /// <summary>
    /// Several ways to think plan the same turn of one House, in matches between Houses that look ahead. Its rivals do what they really would do, thinking in the way of rest, and the real match is played on many times from there by quick planners.
    /// The first way is the measure for the others. This finds small differences with far less work than whole matches. Imagined rivals instead of real ones would be no fair test: a House knows too well what those do.
    /// </summary>
    public static void Versus(string[] specs, string rest, string maps, int matches, int threads, int dice, int ahead, ulong from, int every)
    {
        var all = specs.Select(Thinker).ToArray(); var foe = Thinker(rest); var walk = Thinker("rollouts=100"); foreach (var (key, map, turns, houses) in Fields) if (maps.Split(',').Contains(key))
        {
            var rows = new List<(double[] Gain, double[] Ms)>(); var watch = Stopwatch.StartNew();
            Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
            {
                var c = Equal(from + (ulong)i, turns, houses, map); var e = new Engine(Engine.NewMatch(c).S, true); var moves = new List<Order>[houses]; int next = 1 + i % every, me = i % houses;
                while (!e.S.Over && e.S.Houses[me].Alive)
                {
                    if (e.S.Turn == next)
                    {
                        next += every; for (int k = 0; k < houses; k++) if (k != me) moves[k] = foe.Think(e.S, k, c.Seed + (ulong)k * 31); var gain = new double[all.Length]; var ms = new double[all.Length];
                        for (int k = 0; k < all.Length; k++)
                        {
                            long t = Stopwatch.GetTimestamp(); moves[me] = all[k].Think(e.S, me, c.Seed + (ulong)me * 31); ms[k] = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                            for (int r = 1; r <= dice; r++) { var on = new Engine(Fork.Of(e.S), (ulong)(r * 7717 + e.S.Turn)); on.Resolve(moves); var then = new List<Order>[houses]; for (int a = 1; a < ahead && !on.S.Over; a++) { for (int q = 0; q < houses; q++) then[q] = Ai.Decide(PlayerView.Light(on.S, q), (ulong)r, Difficulty.Harsh, Leaning.Keen); on.Resolve(then); } gain[k] += Outlook.Chance(on.S, me) / dice; }
                        }
                        lock (rows) rows.Add(([.. gain.Select(x => x - gain[0])], ms));
                    }
                    for (int k = 0; k < houses; k++) moves[k] = walk.Think(e.S, k, c.Seed + (ulong)k * 31); e.Resolve(moves);
                }
            });
            for (int k = 0; k < all.Length; k++) { double m = rows.Average(x => x.Gain[k]); Console.WriteLine($"{key} {all[k].Name,-44} {100 * m,6:0.00}% +-{196 * Math.Sqrt(rows.Sum(x => (x.Gain[k] - m) * (x.Gain[k] - m)) / rows.Count / (rows.Count - 1)):0.00} a turn, {rows.Average(x => x.Ms[k]):0} ms"); }
            Console.WriteLine($"   [{rows.Count} turns of {matches} matches, {watch.Elapsed.TotalSeconds:0}s]");
        }
    }

    /// <summary>Whole matches: some Houses, usually one, that think in the first way against rivals that all think in the second.</summary>
    public static void Fight(string one, string rest, string maps, int n, int threads, ulong from, int team)
    {
        var a = Thinker(one); var b = Thinker(rest); foreach (var (key, map, turns, houses) in Fields) if (maps.Split(',').Contains(key))
        {
            int won = 0; double share = 0; var watch = Stopwatch.StartNew();
            Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
            {
                var c = Equal(from + (ulong)i, turns, houses, map); var e = new Engine(Engine.NewMatch(c).S, true); bool Mine(int seat) => (seat + i) % houses is var x && (team == 1 ? x == 0 : x % 2 == 0 && x / 2 < team); int size = Enumerable.Range(0, houses).Count(Mine); var all = new List<Order>[houses];
                while (!e.S.Over) { for (int k = 0; k < houses; k++) all[k] = (Mine(k) ? a : b).Think(e.S, k, c.Seed + (ulong)k * 31); e.Resolve(all); }
                double sum = e.S.Houses.Sum(h => Engine.Score(e.S, h)); lock (all.GetType()) { if (e.S.Winner >= 0 && Mine(e.S.Winner)) won++; share += e.S.Houses.Where(h => Mine(h.Seat)).Sum(h => Engine.Score(e.S, h)) / Math.Max(1, sum) / size; }
            });
            double p = (double)won / n; Console.WriteLine($"{key} {team} [{a.Name}] against [{b.Name}]: wins {100 * p:0.0}% +-{196 * Math.Sqrt(p * (1 - p) / n):0.0}, {p * houses / team:0.00} x fair, {share / n * houses:0.00} x the score [{n} matches, {watch.Elapsed.TotalSeconds:0}s]");
        }
    }
}
