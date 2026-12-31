using RedRising.Rules;

static partial class Probe
{
    /// <summary>Writes positions of many matches with what counts in them and who won in the end, for tools that learn what a position is worth.</summary>
    /// <summary>
    /// The same positions with different plans. Each plan is played for one turn, and the position after it goes into the file together with what it comes to on average when it is played on several times for some more turns.
    /// This teaches much more than who won, because luck is averaged out and the positions differ only by a decision.
    /// </summary>
    /// <param name="play">With how many rollouts some of the Houses think in the matches from which the positions come, or 0 if only quick planners play.</param>
    public static void Deep(string file, int matches, int threads, string leanings, double wild, int plans, int dice, int runs, int ahead, int from, int play, int every)
    {
        Leaning[] known = [.. File.ReadAllLines(leanings).Where(l => l.Contains('=')).Select(Parse)]; var main = known[0]; int f = Outlook.Count; using var o = new BinaryWriter(new BufferedStream(File.Create(file), 1 << 20)); o.Write(f); long rows = 0, roots = 0; var watch = System.Diagnostics.Stopwatch.StartNew(); var depth = new Depth(play, 3) { Self = main, Others = main, Leanings = [.. known.Skip(1)] };
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
        {
            var (map, t, h) = Mix[i % Mix.Length]; var rng = new Random(from + i * 7 + 1); var c = Sim.Config((ulong)(from + i), t, h, Difficulty.Harsh, map); c.Seats = [.. c.Seats.Select(x => x with { Human = true })];
            Leaning Any(double w) { var x = Vector(rng.Next(3) == 0 ? main : known[rng.Next(known.Length)]); for (int k = 0; k < x.Length; k++) x[k] += w * (rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * 2; return From(x); }
            var who = Enumerable.Range(0, h).Select(_ => rng.Next(6) == 0 ? Leaning.Plain : Any(wild)).ToArray(); var clever = Enumerable.Range(0, h).Select(_ => play > 0 && rng.Next(5) < 2).ToArray(); var e = new Engine(Engine.NewMatch(c).S, true); var all = new List<Order>[h]; int next = 1 + rng.Next(every);
            while (!e.S.Over)
            {
                if (e.S.Turn == next) { next += 1 + rng.Next(2 * every - 1); Root(e.S, i * 100 + e.S.Turn, c, rng); }
                for (int k = 0; k < h; k++) all[k] = clever[k] ? Foresight.Decide(PlayerView.Light(e.S, k), c.Seed, depth) : Ai.Decide(PlayerView.Light(e.S, k), c.Seed, Difficulty.Harsh, who[k]); e.Resolve(all);
            }

            void Root(GameState s, int id, MatchConfig c, Random rng)
            {
                var alive = s.Houses.Where(x => x.Alive).Select(x => x.Seat).ToList(); int me = alive[rng.Next(alive.Count)]; var view = PlayerView.Light(s, me); var all = new List<Order>[h]; for (int k = 0; k < h; k++) all[k] = Ai.Decide(PlayerView.Light(s, k), c.Seed, Difficulty.Harsh, main);
                var tries = new List<List<Order>> { all[me] }; var p = new Planner(view, c.Seed, Difficulty.Harsh, main) { Wide = true }; p.Think(); var scores = p.Ideas.Select(x => x.Score).ToArray();
                while (tries.Count < plans) if (tries.Count % 4 == 0 || scores.Length < 4) tries.Add(Ai.Decide(view, (ulong)rng.Next(), Difficulty.Harsh, Any(wild * 2))); else { var y = (double[])scores.Clone(); int at = Enumerable.Range(0, y.Length).OrderByDescending(j => Math.Abs(y[j])).ElementAt(Math.Min(y.Length - 1, rng.Next(20))); y[at] = tries.Count % 4 == 1 && y[at] > 0 ? 0 : 1e9; tries.Add(p.Pick(y)); }
                var found = new List<(int Plan, int Die, int Turn, double[] X, double[] Y, double Old, double[] Half)>(); ulong die = 0;
                for (int d = 0; d < dice; d++) for (int k = 0; k < tries.Count; k++)
                {
                    if (k == 0) die = (ulong)rng.NextInt64() | 1; var one = new Engine(Fork.Of(s), die); all[me] = tries[k]; one.Resolve(all); if (one.S.Over) continue;
                    var x = new double[h * f]; Outlook.Look(one.S, x); var y = new double[h]; var half = new double[2];
                    for (int r = 0; r < runs; r++)
                    {
                        var on = new Engine(Fork.Of(one.S), die + (ulong)r * 977 + 5); var moves = new List<Order>[h]; for (int a = 0; a < ahead && !on.S.Over; a++) { for (int q = 0; q < h; q++) moves[q] = Ai.Decide(PlayerView.Light(on.S, q), die + (ulong)r, Difficulty.Harsh, main); on.Resolve(moves); }
                        for (int q = 0; q < h; q++) { double z = Outlook.Chance(on.S, q); y[q] += z / runs; if (q == me) half[r % 2] += z / (runs / 2); }
                    }
                    found.Add((k, d, one.S.Turn, x, y, Outlook.Chance(one.S, me), half));
                }
                lock (o) { roots++; foreach (var (k, d, turn, x, y, old, half) in found) { o.Write(from + id); o.Write((int)map); o.Write(h); o.Write(turn); o.Write(t); o.Write(me); o.Write(k); o.Write(d); for (int q = 0; q < 6; q++) o.Write(q < h ? (float)y[q] : 0f); o.Write((float)old); o.Write((float)half[0]); o.Write((float)half[1]); for (int q = 0; q < 6 * f; q++) o.Write(q < x.Length ? (Half)x[q] : (Half)0); rows++; } }
            }
        });
        Console.WriteLine($"{rows} positions from {roots} roots in {matches} matches, {f} numbers for each House, {watch.Elapsed.TotalSeconds:0}s");
    }
    public static void Data(string file, int count, int threads, string leanings, double wild)
    {
        Leaning[] known = leanings == "" ? [Leaning.Plain] : [Leaning.Plain, .. File.ReadAllLines(leanings).Where(l => l.Contains('=')).Select(Parse)]; int f = 40, full = Outlook.Count; using var o = new BinaryWriter(File.Create(file)); long rows = 0;
        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
        {
            var (map, t, h) = Mix[i % Mix.Length]; var rng = new Random(i * 7 + 1); var c = Sim.Config((ulong)(9000000 + i), t, h, Difficulty.Harsh, map); c.Seats = [.. c.Seats.Select(x => x with { Human = true })];
            Leaning Any() { var x = Vector(known[rng.Next(known.Length)]); for (int k = 0; k < x.Length; k++) if (Knobs[k].Name is not "Claim") x[k] += wild * (rng.NextDouble() + rng.NextDouble() + rng.NextDouble() - 1.5) * 2; return From(x); }
            var who = Enumerable.Range(0, h).Select(_ => Any()).ToArray(); var e = new Engine(Engine.NewMatch(c).S, true); var all = new List<Order>[h]; var kept = new List<(int Turn, float[] X)>(); var buffer = new double[h * full]; int next = 2 + rng.Next(3);
            while (!e.S.Over)
            {
                if (e.S.Turn == next) { Outlook.Look(e.S, buffer); kept.Add((next, [.. Enumerable.Range(0, h * f).Select(j => (float)buffer[j / f * full + j % f])])); next += 2 + rng.Next(3); }
                for (int k = 0; k < h; k++) all[k] = Ai.Decide(PlayerView.Light(e.S, k), c.Seed, Difficulty.Harsh, who[k]); e.Resolve(all);
            }
            lock (o) foreach (var (turn, x) in kept) { o.Write(i); o.Write((int)map); o.Write(h); o.Write(turn); o.Write(t); o.Write(e.S.Winner); for (int k = 0; k < 6 * f; k++) o.Write(k < x.Length ? x[k] : 0f); rows++; }
        });
        Console.WriteLine($"{rows} positions of {count} matches, {f} numbers for each House");
    }
}
