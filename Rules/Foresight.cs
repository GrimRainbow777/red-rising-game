namespace RedRising.Rules;

/// <summary>How long a House thinks: how often it plays a plan on, for how many turns, and how it divides this between whole plans and single changes. Nothing here is a time, so the same position always gets the same answer.</summary>
/// <param name="Rollouts">How many times altogether a plan is played on in an imagined match.</param>
/// <param name="Turns">For how many turns, counting the one that is being planned.</param>
/// <param name="Threads">How many plans may be played on at once. The answer does not depend on it.</param>
public sealed record Depth(int Rollouts = 800, int Turns = 2, int Threads = 1)
{
    /// <summary>How the House itself and its rivals decide in the imagined turns.</summary>
    public Leaning Self { get; init; } = Leaning.Keen;
    public Leaning Others { get; init; } = Leaning.Keen;
    /// <summary>The plans that are compared first come from planners with these leanings.</summary>
    public Leaning[] Leanings { get; init; } = Leaning.Moods;
    /// <summary>The part of all rollouts that goes to whole plans. The rest tries single changes of the best one.</summary>
    public double Whole { get; init; } = .25;
    /// <summary>How often the best plan is changed, and how many changes are tried each time.</summary>
    public int Rounds { get; init; } = 3;
    public int Changes { get; init; } = 16;
    /// <summary>How sure a change has to be, in standard errors, before it is made.</summary>
    public double Doubt { get; init; } = 0;
    /// <summary>Whether ideas are tried too that the planner itself would not consider.</summary>
    public bool Wide { get; init; } = true;
    /// <summary>How badly the House misjudges a plan, as a standard error of the chance to win. 0 for the strongest. A House with slack plays sensible turns, but not always the best ones, and that makes weaker levels that are still worth playing.</summary>
    public double Slack { get; init; } = 0;
    /// <summary>Breaks the thinking off, for a match that nobody plays any more.</summary>
    public CancellationToken Stop { get; init; }
}

/// <summary>
/// A computer House that looks ahead. It thinks of several plans for this turn, imagines how the match might really stand, plays each plan on with the real rules while the quick planner decides for everybody, and takes the plan after which its chances look best.
/// Then it tries to improve that plan by one order at a time. It knows only what its PlayerView shows: see Belief.
/// </summary>
public sealed class Foresight
{
    /// <summary>A plan, the planner that made it, and the scores that the planner was given. Worth holds the result in every imagined match so far.</summary>
    sealed class Plan(Planner mind, double[] scores, List<Order> start, List<Order> orders)
    {
        public readonly Planner Mind = mind; public readonly double[] Scores = scores; public readonly List<Order> Start = start, Orders = orders; public readonly List<double> Worth = []; public double Whim; public double Mean => Worth.Count == 0 ? 0 : Worth.Average() + Whim;
        /// <summary>How much better than another plan this one is, in the matches that both have seen, and the standard error of that.</summary>
        public (double Better, double Error) Than(Plan o) { int n = Math.Min(Worth.Count, o.Worth.Count); if (n < 2) return (0, 1); double sum = 0, sq = 0; for (int i = 0; i < n; i++) { double x = Worth[i] - o.Worth[i]; sum += x; sq += x * x; } double m = sum / n; return (m + Whim - o.Whim, Math.Sqrt(Math.Max(1e-12, sq / n - m * m) / (n - 1))); }
    }
    /// <summary>One imagined match, and what the rivals do in it this turn. That does not depend on our own plan, because nobody sees it before the turn is over.</summary>
    sealed class World(GameState s, List<Order>[] moves, ulong dice) { public readonly GameState S = s; public readonly List<Order>[] Moves = moves; public readonly ulong Dice = dice; }

    readonly PlayerView v; readonly ulong seed; readonly Depth d; readonly List<World> worlds = []; readonly HashSet<string> known = [];
    readonly Rng whims; Foresight(PlayerView v, ulong seed, Depth d) { this.v = v; this.seed = seed; this.d = d; whims = new Rng(seed ^ (ulong)(v.Turn * 6151 + v.Seat * 3079 + 11)); }

    public static List<Order> Decide(PlayerView v, ulong seed, Depth d) => v.Over || !v.Me.Alive ? [] : new Foresight(v, seed, d).Run();

    List<Order> Run()
    {
        var plans = new List<Plan>(); foreach (var l in d.Leanings) { var p = new Planner(v, seed, Difficulty.Harsh, l) { Wide = d.Wide }; p.Think(); if (Make(p, [.. p.Ideas.Select(i => i.Score)], [.. p.First]) is { } x) plans.Add(x); }
        var best = Halve(plans, null, d.Rounds == 0 ? d.Rollouts : (int)(d.Rollouts * d.Whole));
        for (int round = 0; round < d.Rounds; round++) { var other = Around(best); if (other.Count == 0) break; best = Halve(other, best, (int)(d.Rollouts * (1 - d.Whole) / d.Rounds)); }
        return best.Orders;
    }

    /// <summary>The plan that follows from these scores, or nothing if it has been tried already.</summary>
    Plan? Make(Planner mind, double[] scores, List<Order> start) { var orders = mind.Pick(scores, start); return known.Add(Key(orders)) ? new(mind, scores, start, orders) { Whim = d.Slack <= 0 ? 0 : d.Slack * Math.Sqrt(-2 * Math.Log(1 - whims.Unit())) * Math.Cos(2 * Math.PI * whims.Unit()) } : null; }

    /// <summary>Plans that differ from this one by a single thing: one of its ideas is dropped, or another idea comes first.</summary>
    List<Plan> Around(Plan p)
    {
        var list = new List<Plan>(); var taken = p.Orders.ToHashSet(ReferenceEqualityComparer.Instance); var ideas = p.Mind.Ideas; bool In(int i) => ideas[i].Orders.All(taken.Contains);
        void Add(double[] scores, List<Order> start) { if (list.Count < d.Changes && Make(p.Mind, scores, start) is { } x) list.Add(x); }
        double[] With(int i, double score) { var y = (double[])p.Scores.Clone(); y[i] = score; return y; }
        // A claim is the greatest decision of all, so the opposite is always looked at.
        if (p.Start.Find(o => o.Kind == OrderKind.PressClaim) is { } claim) Add(p.Scores, [.. p.Start.Where(o => o != claim)]); else if (!v.Me.Claiming && Checker.ClaimProblem(v) == null) Add(p.Scores, [.. p.Start, new(OrderKind.PressClaim)]);
        foreach (var o in p.Start)
            if (o.Kind == OrderKind.Answer && v.Me.Decisions.Find(x => x.Id == o.Decision) is { } q) { for (int k = 0; k < Events.Of(q.Key).Options.Length; k++) if (k != o.Choice) Add(p.Scores, [.. p.Start.Select(x => x == o ? o with { Choice = k, Stances = "" } : x)]); }
            else if (d.Wide && o.Kind is not (OrderKind.Answer or OrderKind.PressClaim)) Add(p.Scores, [.. p.Start.Where(x => x != o)]);
        double Interest(int i) => ideas[i].Score > 0 ? ideas[i].Score : -.6 * ideas[i].Score;
        var order = Enumerable.Range(0, ideas.Count).Where(i => p.Scores[i] != 0).OrderByDescending(Interest).ToList(); var inside = order.Where(In).ToList(); var outside = order.Where(i => !In(i)).ToList();
        for (int k = 0; k < Math.Max(inside.Count, outside.Count) && list.Count < d.Changes; k++) { if (k < outside.Count) Add(With(outside[k], 1e6 + k), p.Start); if (k < inside.Count) Add(With(inside[^(k + 1)], 0), p.Start); }
        return list;
    }

    /// <summary>Plays all plans on in the same imagined matches, drops the worse half, and goes on with the others until the budget is spent.</summary>
    Plan Halve(List<Plan> plans, Plan? champion, int budget)
    {
        if (plans.Count == 0) return champion!; if (plans.Count == 1 && champion == null) return plans[0];
        var left = plans; int rounds = Math.Max(1, (int)Math.Ceiling(Math.Log2(plans.Count + (champion == null ? 0 : 1)))), seen = 0;
        for (int round = 0; round < rounds; round++)
        {
            // The champion has already been played on in the first matches, and is tried again only in new ones.
            int all = left.Count, more = Math.Max(1, budget / (rounds - round) / all); if (champion != null) { int extra = Math.Max(0, seen + more - champion.Worth.Count); if (extra > 0) more = Math.Max(1, (budget / (rounds - round) - extra) / all); }
            seen += more; Fill(left, seen, ref budget, champion);
            left = champion == null ? [.. left.OrderByDescending(x => x.Mean)] : [.. left.OrderByDescending(x => x.Than(champion).Better)]; left = [.. left.Take(Math.Max(1, (left.Count + 1) / 2))]; if (left.Count == 1 && champion == null) break;
        }
        if (champion == null) return left[0]; var (better, error) = left[0].Than(champion); return better > d.Doubt * error ? left[0] : champion;
    }
    void Fill(List<Plan> plans, int seen, ref int budget, Plan? champion)
    {
        int from = worlds.Count; while (worlds.Count < seen) worlds.Add(null!); Each(seen - from, k => worlds[from + k] = Imagine(v, seed + (ulong)(from + k) * 1000003 + 1, d));
        var jobs = new List<(Plan P, int K)>(); foreach (var p in champion == null ? plans : plans.Append(champion)) for (int k = p.Worth.Count; k < seen; k++) { jobs.Add((p, k)); p.Worth.Add(0); }
        Each(jobs.Count, j => { var (p, k) = jobs[j]; p.Worth[k] = Play(worlds[k], v.Seat, p.Orders, d.Self, d); }); budget -= jobs.Count;
    }

    /// <summary>For experiments: what each of these plans is worth in each of many imagined matches.</summary>
    public static double[][] Table(PlayerView v, ulong seed, List<List<Order>> plans, Depth d)
    {
        var all = new double[plans.Count][]; for (int i = 0; i < all.Length; i++) all[i] = new double[d.Rollouts];
        for (int k = 0; k < d.Rollouts; k++) { var w = Imagine(v, seed + (ulong)k * 1000003 + 1, d); for (int i = 0; i < all.Length; i++) all[i][k] = Play(w, v.Seat, plans[i], d.Self, d); } return all;
    }

    void Each(int n, Action<int> work) { if (d.Threads <= 1 || n < 2) for (int i = 0; i < n; i++) { d.Stop.ThrowIfCancellationRequested(); work(i); } else Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = d.Threads, TaskScheduler = TaskScheduler.Current, CancellationToken = d.Stop }, work); }
    static string Key(List<Order> orders) => string.Join("|", orders.Select(o => $"{(int)o.Kind},{(int)o.Color},{o.Region},{o.From},{o.Amount},{o.House},{o.Person},{(int)o.Office},{(int)o.Quota},{(int)o.Works},{o.Key},{o.Decision},{o.Choice},{(int)o.World}").Order());

    static World Imagine(PlayerView v, ulong seed, Depth d)
    {
        var s = Belief.Of(v, seed); var moves = new List<Order>[s.Houses.Count];
        for (int i = 0; i < moves.Length; i++) moves[i] = i == v.Seat ? [] : Ai.Decide(PlayerView.Light(s, i), seed, Difficulty.Harsh, d.Others);
        return new(s, moves, new Rng(seed).Next() | 1);
    }

    /// <summary>Plays one plan on in one imagined match, and returns the chance to win at the end.</summary>
    static double Play(World w, int me, List<Order> plan, Leaning self, Depth d)
    {
        var e = new Engine(Fork.Of(w.S), w.Dice); int n = w.Moves.Length; var all = new List<Order>[n]; for (int i = 0; i < n; i++) all[i] = i == me ? plan : w.Moves[i];
        e.Resolve(all);
        for (int t = 1; t < d.Turns && !e.S.Over; t++) { if (!e.S.Houses[me].Alive) return 0; for (int i = 0; i < n; i++) all[i] = Ai.Decide(PlayerView.Light(e.S, i), w.Dice, Difficulty.Harsh, i == me ? self : d.Others); e.Resolve(all); }
        return Outlook.Chance(e.S, me);
    }
}
