namespace RedRising.Rules;

/// <summary>How long a House thinks: how often it plays a plan on, for how many turns, and how it divides this between whole plans and single changes. Nothing here is a time, so the same position always gets the same answer.</summary>
/// <param name="Rollouts">How many times altogether a plan is played on for Turns turns in an imagined match. A longer look at the best plans counts as several.</param>
/// <param name="Turns">For how many turns every plan is played on at first, counting the one that is being planned.</param>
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
    /// <summary>How often the best plan is changed, and how many changes are tried each time at most.</summary>
    public int Rounds { get; init; } = 3;
    public int Changes { get; init; } = 24;
    /// <summary>A short look says little about what a plan leads to. So the best few of each round are played on for more turns, and that decides. Proof is the part of the rollouts for it.</summary>
    public int Far { get; init; } = 4;
    public int Finalists { get; init; } = 5;
    public double Proof { get; init; } = .55;
    /// <summary>How sure a change has to be, in standard errors, before it is made.</summary>
    public double Doubt { get; init; } = 0;
    /// <summary>Whether ideas are tried too that the planner itself would not consider.</summary>
    public bool Wide { get; init; } = true;
    /// <summary>The least that an order to walk from one own province to another has to add to the chance to win.</summary>
    public double Trouble { get; init; } = .004;
    /// <summary>The same for an attack that is lost for sure unless the garrison marches off this very turn. Without it a House bets on that again and again, which looks foolish when the garrison stays.</summary>
    public double Gamble { get; init; } = .03;
    /// <summary>How often a rival in an imagined match keeps its legions where they are. Nobody knows for sure what a rival will do, so no plan may count on it.</summary>
    public double Calm { get; init; } = .3;
    /// <summary>How badly the House misjudges a plan, as a standard error of the chance to win. 0 for the strongest. A House with slack plays sensible turns, but not always the best ones, and that makes weaker levels that are still worth playing.</summary>
    public double Slack { get; init; } = 0;
    /// <summary>Breaks the thinking off, for a match that nobody plays any more.</summary>
    public CancellationToken Stop { get; init; }
}

/// <summary>
/// A computer House that looks ahead. It thinks of several plans for this turn, imagines how the match might really stand, plays each plan on with the real rules while the quick planner decides for everybody, and takes the plan after which its chances look best.
/// Then it tries to improve that plan by a few orders at a time. It knows only what its PlayerView shows: see Belief.
/// </summary>
public sealed class Foresight
{
    /// <summary>A plan, the planner that made it, and the scores that the planner was given. Near and Far hold the result of a short and of a long look in every imagined match so far.</summary>
    sealed class Plan(Planner mind, double[] scores, List<Order> start, List<Order> orders)
    {
        public readonly Planner Mind = mind; public readonly double[] Scores = scores; public readonly List<Order> Start = start, Orders = orders; public readonly List<double> Near = [], Far = []; public double Whim;
        /// <summary>The changes that made this plan out of the one before it.</summary>
        public Change[] Steps = [];
        /// <summary>How much better than another plan this one is, in the matches that both have seen, and the standard error of that.</summary>
        public (double Better, double Error) Than(Plan o, bool far) { var (a, b) = far ? (Far, o.Far) : (Near, o.Near); int n = Math.Min(a.Count, b.Count); double sum = 0, sq = 0; for (int i = 0; i < n; i++) { double x = a[i] - b[i]; sum += x; sq += x * x; } double m = sum / Math.Max(1, n); return (m + Whim - o.Whim, n < 2 ? 1 : Math.Sqrt(Math.Max(1e-12, sq / n - m * m) / (n - 1))); }
    }
    /// <summary>One thing that could be different in a plan. What says which idea or order it is about, and Into whether it comes in or goes out.</summary>
    sealed record Change(object What, bool Into, Action<double[], List<Order>> Do);
    /// <summary>One imagined match, and what the rivals do in it this turn. That does not depend on our own plan, because nobody sees it before the turn is over.</summary>
    sealed class World(GameState s, List<Order>[] moves, ulong dice) { public readonly GameState S = s; public readonly List<Order>[] Moves = moves; public readonly ulong Dice = dice; }

    readonly PlayerView v; readonly ulong seed; readonly Depth d; readonly List<World> near = [], far = []; readonly HashSet<string> known = [];
    /// <summary>What a short look said about the changes that were tried, in earlier rounds too.</summary>
    readonly Dictionary<(object What, bool Into), double> felt = [];
    readonly Rng whims; Foresight(PlayerView v, ulong seed, Depth d) { this.v = v; this.seed = seed; this.d = d; whims = new Rng(seed ^ (ulong)(v.Turn * 6151 + v.Seat * 3079 + 11)); }

    public static List<Order> Decide(PlayerView v, ulong seed, Depth d) => v.Over || !v.Me.Alive ? [] : new Foresight(v, seed, d).Run();

    List<Order> Run()
    {
        var signs = d.Wide ? Omens(8) : null; var plans = new List<Plan>(); foreach (var l in d.Leanings) { var p = new Planner(v, seed, Difficulty.Harsh, l) { Wide = d.Wide, Signs = signs }; p.Think(); if (Make(p, [.. p.Ideas.Select(i => i.Score)], [.. p.First]) is { } x) plans.Add(x); }
        var best = plans[0]; if (plans.Count > 1) best = Choose(plans, plans[0], d.Rounds == 0 ? d.Rollouts : d.Rollouts * d.Whole);
        for (int round = 0; round < d.Rounds; round++) { double budget = d.Rollouts * (1 - d.Whole) / d.Rounds; var other = Around(best, (int)Math.Clamp(budget * (1 - d.Proof) / 2, 6, d.Changes)); if (other.Count == 0) break; best = Choose(other, best, budget); }
        return best.Orders;
    }

    /// <summary>What the rivals do in the first imagined matches: whose garrisons march off, and where they strike.</summary>
    Planner.Omens Omens(int count)
    {
        Look([], count, false); int n = v.Regions.Count; var thin = new double[n]; var guard = new double[n]; var fall = new double[n]; var power = new double[n]; var stay = new int[n]; var come = new double[n];
        foreach (var w in near)
        {
            for (int i = 0; i < n; i++) (stay[i], come[i]) = (w.S.Regions[i].Troops, 0);
            for (int seat = 0; seat < w.Moves.Length; seat++)
            {
                double force = Balance.TroopQuality(w.S.Houses[seat]); foreach (var o in w.Moves[seat]) if (o.Kind is OrderKind.March or OrderKind.IronRain) { stay[o.From] -= o.Amount; int to = w.S.Regions[o.Region].Owner; if (to == seat) stay[o.Region] += o.Amount; else if (to == v.Seat) come[o.Region] = Math.Max(come[o.Region], force * w.Moves[seat].Where(x => x.Kind is OrderKind.March or OrderKind.IronRain && x.Region == o.Region).Sum(x => x.Amount * (x.Kind == OrderKind.IronRain ? Balance.RainBonus : 1))); }
            }
            for (int i = 0; i < n; i++)
            {
                var r = w.S.Regions[i]; if (r.Owner >= 0 && r.Owner != v.Seat && stay[i] < r.Troops - 1 && stay[i] < .7 * r.Troops) { thin[i]++; guard[i] += stay[i]; }
                if (come[i] > 0 && r.Owner == v.Seat) { fall[i] += Balance.WinChance(come[i], Balance.DefensePower(r.Troops, r.Forts, Balance.TroopQuality(v.Me) * Balance.HomeGround(v.Me.Id))); power[i] = Math.Max(power[i], come[i]); }
            }
        }
        return new([.. thin.Select(x => x / near.Count)], [.. guard.Select((x, i) => thin[i] == 0 ? 0 : (int)Math.Ceiling(x / thin[i]))], [.. fall.Select(x => x / near.Count)], power);
    }

    /// <summary>The plan that follows from these scores, or nothing if it has been tried already.</summary>
    Plan? Make(Planner mind, double[] scores, List<Order> start)
    {
        var orders = mind.Pick(scores, start); if (!known.Add(Key(orders))) return null; double slip = d.Slack <= 0 ? 0 : d.Slack * Math.Sqrt(-2 * Math.Log(1 - whims.Unit())) * Math.Cos(2 * Math.PI * whims.Unit());
        // Legions that only walk about have to be worth the trouble, or they would march to and fro for nothing.
        int walks = orders.Count(o => o.Kind == OrderKind.March && v.IsMine(o.Region)), gambles = orders.Where(o => o.Kind is OrderKind.March or OrderKind.IronRain && !v.IsMine(o.Region)).GroupBy(o => o.Region).Count(g => Balance.Forecast(v, g.First(), g.Skip(1), v.Me) < .1);
        return new(mind, scores, start, orders) { Whim = mind.Taste(orders) + slip - d.Trouble * walks - d.Gamble * gambles };
    }
    /// <summary>The same plan with these changes.</summary>
    Plan? Changed(Plan p, params Change[] steps) { var scores = (double[])p.Scores.Clone(); var start = new List<Order>(p.Start); foreach (var c in steps) c.Do(scores, start); var x = Make(p.Mind, scores, start); if (x != null) x.Steps = steps; return x; }

    /// <summary>How much a try of such a change brought on average in some hundred positions, in tenths of a percent of the chance to win. So truces, attacks and walks are tried long before another favor or more informants.</summary>
    double Yield(Order o, bool into) => o.Kind switch
    {
        OrderKind.OfferTruce => into ? 6 : 1, OrderKind.March => into ? 3.5 : 2.5, OrderKind.IronRain => into ? 1.7 : 6, OrderKind.Recruit => into ? 2 : 1, OrderKind.Reform => into ? 2 : 3, OrderKind.Appoint or OrderKind.Triumph => 3, OrderKind.Intimidate => 2, OrderKind.DeclareWar => 4,
        OrderKind.Build => o.Works == Works.Mines ? 1.4 : o.Works == Works.Markets ? into ? .5 : 1 : into ? .3 : 2, OrderKind.Sell => into ? 1.4 : .6, OrderKind.Favor => .5, OrderKind.Court => into ? .5 : 1.5, OrderKind.Fleet => into ? .4 : 3, OrderKind.Duel or OrderKind.Suborn => into ? .6 : 1, OrderKind.Informants => into ? .4 : .2, _ => into ? .2 : .6,
    };
    /// <summary>Everything that could be different in this plan: one of its ideas is dropped, or another idea comes first. What promises most comes first, but of each kind only a few.</summary>
    List<Change> Changes(Plan p)
    {
        var list = new List<(double Hope, Change Change)>(); var taken = p.Orders.ToHashSet(ReferenceEqualityComparer.Instance); var ideas = p.Mind.Ideas; var seen = new Dictionary<(OrderKind, bool, bool), int>();
        void Swap(double hope, object what, bool into, Action<List<Order>> how) => list.Add((hope, new(what, into, (_, start) => how(start))));
        // A claim is the greatest decision of all, so the opposite is always looked at.
        if (p.Start.Find(o => o.Kind == OrderKind.PressClaim) is { } claim) Swap(99, "claim", false, s => s.Remove(claim)); else if (!v.Me.Claiming && Checker.ClaimProblem(v) == null) Swap(99, "claim", true, s => s.Add(new(OrderKind.PressClaim)));
        foreach (var o in p.Start)
            if (o.Kind == OrderKind.Answer && v.Me.Decisions.Find(x => x.Id == o.Decision) is { } q) { /* Truces are signed for the reasons that the screen gives. */ if (q.Key is "truce" or "guest") continue; for (int k = 0; k < Events.Of(q.Key).Options.Length; k++) if (k != o.Choice) { int other = k; Swap(2, (o.Decision, k), true, s => { int at = s.FindIndex(x => x.Kind == OrderKind.Answer && x.Decision == o.Decision); if (at >= 0) s[at] = o with { Choice = other, Stances = "" }; }); } }
            else if (d.Wide && o.Kind is not (OrderKind.Answer or OrderKind.PressClaim)) Swap(Yield(o, false), o, false, s => s.Remove(o));
        foreach (int i in Enumerable.Range(0, ideas.Count).Where(i => p.Scores[i] != 0).OrderByDescending(i => ideas[i].Score > 0 ? ideas[i].Score : -.6 * ideas[i].Score))
        {
            bool into = !ideas[i].Orders.All(o => o.Kind == OrderKind.DeclareWar || taken.Contains(o)); var main = Array.Find(ideas[i].Orders, o => o.Kind == OrderKind.IronRain) ?? ideas[i].Orders[^1]; var kind = (main.Kind, into, main.Kind == OrderKind.March && v.IsMine(main.Region)); int rank = seen[kind] = seen.GetValueOrDefault(kind) + 1;
            list.Add((Yield(main, into) / (rank + 2), new(ideas[i].Orders, into, into ? (y, _) => y[i] = 1e6 - i : (y, _) => y[i] = 0)));
        }
        return [.. list.OrderByDescending(x => x.Hope).Select(x => x.Change)];
    }
    /// <summary>Plans that differ a little from this one. What looked good in an earlier round is tried again, what looked bad is not.</summary>
    List<Plan> Around(Plan p, int most)
    {
        var list = new List<Plan>(); var all = Changes(p); double? Felt(Change c) => felt.TryGetValue((c.What, c.Into), out double x) ? x : null; var good = all.Where(c => Felt(c) > 0).OrderByDescending(Felt).ToList();
        void Add(params Change[] steps) { if (list.Count < most && Changed(p, steps) is { } x) list.Add(x); }
        foreach (var c in good.Take(most / 4)) Add(c); foreach (var c in all) if (Felt(c) == null) Add(c); return list;
    }

    /// <summary>Compares plans in the same imagined matches: all of them in a short look, then the best ones and the champion in a long one.</summary>
    Plan Choose(List<Plan> plans, Plan champion, double budget)
    {
        double Near(Plan x) => x.Than(champion, false).Better; int spent = Look(plans.Contains(champion) ? plans : [.. plans, champion], Math.Max(1, (int)Math.Round(budget * (1 - d.Proof) / plans.Count)), false); var best = plans.OrderByDescending(Near).ToList();
        foreach (var x in plans) if (x.Steps.Length == 1) felt[(x.Steps[0].What, x.Steps[0].Into)] = Near(x);
        var final = best.Take(d.Finalists).ToList(); var steps = best.Where(x => x.Steps.Length == 1 && Near(x) > 0).Select(x => x.Steps[0]).ToList();
        // What helps alone often helps together, so two and four of the best changes at once go into the long look too.
        foreach (int n in new[] { 2, 4 }) if (steps.Count >= n && Changed(champion, [.. steps.Take(n)]) is { } both) final[^(n / 2)] = both;
        if (!final.Contains(champion)) final.Add(champion); Look(final, Math.Max(2, (int)((budget - spent) * d.Turns / d.Far / Math.Min(final.Count, d.Finalists))), true);
        var top = final.Where(x => x != champion).OrderByDescending(x => x.Than(champion, true).Better).FirstOrDefault(); if (top == null) return champion; var (better, error) = top.Than(champion, true); if (better <= d.Doubt * error) return champion;
        foreach (var c in top.Steps) felt[(c.What, !c.Into)] = -1; return top;
    }
    /// <summary>Plays these plans on until each of them has been seen in so many matches.</summary>
    int Look(List<Plan> plans, int count, bool deep)
    {
        var worlds = deep ? far : near; int from = worlds.Count; while (worlds.Count < count) worlds.Add(null!); Each(count - from, k => worlds[from + k] = Imagine(v, seed + (ulong)(from + k) * 1000003 + (deep ? 500009UL : 1), d));
        var jobs = new List<(List<double> To, int K, List<Order> Orders)>(); foreach (var p in plans) { var to = deep ? p.Far : p.Near; for (int k = to.Count; k < count; k++) { jobs.Add((to, k, p.Orders)); to.Add(0); } }
        Each(jobs.Count, j => { var (to, k, orders) = jobs[j]; to[k] = Play(worlds[k], v.Seat, orders, deep ? d.Far : d.Turns, d); }); return jobs.Count;
    }

    /// <summary>For experiments: what each of these plans is worth in each of many imagined matches.</summary>
    public static double[][] Table(PlayerView v, ulong seed, List<List<Order>> plans, Depth d)
    {
        var all = new double[plans.Count][]; for (int i = 0; i < all.Length; i++) all[i] = new double[d.Rollouts];
        for (int k = 0; k < d.Rollouts; k++) { var w = Imagine(v, seed + (ulong)k * 1000003 + 1, d); for (int i = 0; i < all.Length; i++) all[i][k] = Play(w, v.Seat, plans[i], d.Turns, d); } return all;
    }

    void Each(int n, Action<int> work) { if (d.Threads <= 1 || n < 2) for (int i = 0; i < n; i++) { d.Stop.ThrowIfCancellationRequested(); work(i); } else Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = d.Threads, TaskScheduler = TaskScheduler.Current, CancellationToken = d.Stop }, work); }
    static string Key(List<Order> orders) => string.Join("|", orders.Select(o => $"{(int)o.Kind},{(int)o.Color},{o.Region},{o.From},{o.Amount},{o.House},{o.Person},{(int)o.Office},{(int)o.Quota},{(int)o.Works},{o.Key},{o.Decision},{o.Choice},{(int)o.World}").Order());

    static World Imagine(PlayerView v, ulong seed, Depth d)
    {
        var s = Belief.Of(v, seed); var moves = new List<Order>[s.Houses.Count];
        for (int i = 0; i < moves.Length; i++) moves[i] = i == v.Seat ? [] : Ai.Decide(PlayerView.Light(s, i), seed, Difficulty.Harsh, d.Others);
        for (int i = 0; i < moves.Length; i++) if (new Rng(seed * 41 + (ulong)i).Unit() < d.Calm) moves[i].RemoveAll(o => o.Kind is OrderKind.March or OrderKind.IronRain);
        return new(s, moves, new Rng(seed).Next() | 1);
    }

    /// <summary>Plays one plan on in one imagined match, and returns the chance to win at the end.</summary>
    static double Play(World w, int me, List<Order> plan, int turns, Depth d)
    {
        var e = new Engine(Fork.Of(w.S), w.Dice); int n = w.Moves.Length; var all = new List<Order>[n]; for (int i = 0; i < n; i++) all[i] = i == me ? plan : w.Moves[i];
        e.Resolve(all);
        for (int t = 1; t < turns && !e.S.Over; t++) { if (!e.S.Houses[me].Alive) return 0; for (int i = 0; i < n; i++) all[i] = Ai.Decide(PlayerView.Light(e.S, i), w.Dice, Difficulty.Harsh, i == me ? d.Self : d.Others); e.Resolve(all); }
        return Prospect.Chance(e.S, me);
    }
}
