using RedRising.Rules;
using static Sim;

/// <summary>Questions about single matches and single choices: how strong each kind of player is, what a match feels like, and whether a choice is worth making.</summary>
static class Measure
{
    static double Pct(double a, double b) => b == 0 ? 0 : 100 * a / b;

    /// <summary>Plays a match in which seat 0 is a person and all others are computer Houses. Change may add or remove orders of the person.</summary>
    public static Engine Person(MatchConfig c, Player who, Action<Engine, List<Order>>? each = null, Func<Engine, List<Order>, List<Order>>? change = null)
    {
        c.Seats[0] = c.Seats[0] with { Human = true }; var e = Engine.NewMatch(c);
        while (!e.S.Over)
        {
            var all = e.S.Houses.Select(h => (IReadOnlyList<Order>)(h.Seat == 0 ? Players.Decide(who, e.View(0), c.Seed) : Ai.Decide(e.View(h.Seat), c.Seed))).ToList();
            var mine = all[0].ToList(); if (change != null && e.S.Houses[0].Alive) all[0] = mine = change(e, mine);
            each?.Invoke(e, mine); e.Resolve(all);
        }
        return e;
    }

    /// <summary>How often each kind of player wins against each kind of computer House, starting at home.</summary>
    public static void Skills(int n, MapSize map, int turns, int houses)
    {
        Console.WriteLine($"\n{map} {turns} turns, {houses} Houses, {n} matches each: wins in % (an equal would win {100 / houses}), and matches lost to the Rising");
        foreach (var who in Enum.GetValues<Player>())
        {
            string line = $"  {who,-9}";
            foreach (var d in Enum.GetValues<Difficulty>())
            {
                int wins = 0, rising = 0, fell = 0;
                Parallel.For(0, n, Threads, i => { var s = Person(Config((ulong)(20000 + i), turns, houses, d, map, true), who).S; if (s.Winner == 0) Interlocked.Increment(ref wins); if (s.Outcome == Outcome.Rising) Interlocked.Increment(ref rising); if (!s.Houses[0].Alive) Interlocked.Increment(ref fell); });
                line += $"  {d}: {Pct(wins, n),3:0} (Rising {Pct(rising, n):0}, fallen {Pct(fell, n):0})";
            }
            Console.WriteLine(line);
        }
    }

    /// <summary>What a person owns and how willing the Colors are as the match goes on.</summary>
    public static void Curve(int n, MapSize map, int turns, int houses, Player who, Difficulty d)
    {
        int[] marks = [1, 2, 3, 4, 6, 8, 10, 15, 20, 30, 40, 50, 60, 80, 100, 120, 150]; var sums = marks.ToDictionary(m => m, _ => new double[12]);
        Parallel.For(0, n, Threads, i => Person(Config((ulong)(30000 + i), turns, houses, d, map, true), who, (e, orders) =>
        {
            if (!sums.TryGetValue(e.S.Turn, out var s)) return; var h = e.S.Houses[0]; if (!h.Alive) return; var v = e.View(0); var income = Balance.IncomeOf(v); var others = e.S.Houses.Skip(1).Where(x => x.Alive).ToList();
            double[] x = [1, v.Mine.Count(), h.Credits, income.Credits - income.Upkeep, h.Helium, income.Helium, h.Influence, v.Mine.Sum(r => r.Troops ?? 0), Balance.Commands(v), Balance.Commands(v) - Checker.Left(v, orders).Command,
                h.Moods.Count(m => m.Obedience == Obedience.Willing), others.Count == 0 ? 6 : others.Average(o => o.Moods.Count(m => m.Obedience == Obedience.Willing))];
            lock (s) for (int k = 0; k < x.Length; k++) s[k] += x[k];
        }));
        Console.WriteLine($"\n{who} on {map}, {turns} turns, {houses} Houses, {d}, {n} matches\n turn  alive  land  credits (+)  helium (+)  influence  legions  commands (used)  willing Colors (rivals)");
        foreach (int m in marks) if (sums[m] is var s && s[0] > n * .1) Console.WriteLine($" {m,4} {Pct(s[0], n),5:0}% {s[1] / s[0],5:0.0} {s[2] / s[0],6:0} {s[3] / s[0],5:+0;-0} {s[4] / s[0],6:0} {s[5] / s[0],5:+0;-0} {s[6] / s[0],8:0} {s[7] / s[0],9:0} {s[8] / s[0],9:0.0} {s[9] / s[0],5:0.0} {s[10] / s[0],12:0.0} {s[11] / s[0],7:0.0}");
    }

    /// <summary>What a match feels like: when it is decided, whether claims are fought over, and how many turns pass without news.</summary>
    public static void Drama(int n, MapSize map, int turns, int houses, Difficulty d = Difficulty.Fair)
    {
        double length = 0, tail = 0, claims = 0, fought = 0, broken = 0, back = 0, crisis = 0, close = 0, limit = 0, first = 0, quietEnd = 0, rebels = 0, early = 0, won = 0, claimed = 0;
        Parallel.For(0, n, Threads, i =>
        {
            var e = Engine.NewMatch(Config((ulong)(40000 + i), turns, houses, d, map, true)); var s = e.S; var leads = new List<int>(); int firstFight = turns, throneLate = 0, started = 0, met = 0, failed = 0; bool rebel = false, contested = false, fallen = false; int quiet = 0; double[]? third = null; int throne = Lore.Throne(s.Regions.Count), king = Region.Minor;
            while (!s.Over)
            {
                int claimant = s.Houses.FindIndex(h => h.Claiming); int turn = s.Turn; e.Resolve(AllAi(e));
                leads.Add(s.Houses.MaxBy(h => Engine.Score(s, h))!.Seat); if (turn == Math.Max(3, turns / 3)) third = s.Houses.Select(h => Engine.Score(s, h)).ToArray();
                quiet = s.Happenings.Count == 0 ? quiet + 1 : 0;
                foreach (var x in s.Happenings)
                {
                    if (x.Kind is HappeningKind.Battle or HappeningKind.IronRain or HappeningKind.Joined) firstFight = Math.Min(firstFight, turn);
                    if (x.Kind is HappeningKind.Battle or HappeningKind.IronRain && claimant >= 0 && x.Defender == claimant) contested = true;
                    if (x.Kind == HappeningKind.Uprising && x.Success) rebel = true; if (x.Kind == HappeningKind.Fallen) fallen = true;
                    if (x.Kind == HappeningKind.Claimed) { if (x.Success) { started++; contested = false; } else { failed++; if (contested) met++; } }
                }
                if (s.Regions[throne].Owner != king) { king = s.Regions[throne].Owner; if (turn > turns / 2) throneLate++; }
            }
            if (s.Outcome == Outcome.Claim && contested) met++;
            int decided = leads.FindLastIndex(x => x != s.Winner) + 2; var end = s.Houses.Select(h => Engine.Score(s, h)).OrderDescending().ToArray();
            lock (sync)
            {
                length += s.Turn; claims += started; fought += met; broken += failed; claimed += started > 0 ? 1 : 0; first += firstFight; rebels += rebel ? 1 : 0; quietEnd += quiet; if (started + throneLate + (rebel ? 1 : 0) + (fallen ? 1 : 0) > 0) crisis++;
                if (s.Winner >= 0) { won++; tail += s.Turn - decided; if (third != null && third[s.Winner] < third.Max() - 1e-6) back++; if (third != null && third[s.Winner] <= third.Min()) early++; }
                if (s.Outcome == Outcome.Standing) { limit++; if (end[1] > end[0] * .85) close++; }
            }
        });
        Console.WriteLine($"{map,-6} {turns,4} {houses} {d,-6} | length {length / n,4:0} ({Pct(length / n, turns),3:0}%)  first gain turn {first / n:0.0}  claims {claims / n:0.0}, in {Pct(claimed, n),3:0}% of matches, fought over {Pct(fought, claims),3:0}%, broken {Pct(broken, claims),3:0}% | crisis {Pct(crisis, n),3:0}%  rebels {Pct(rebels, n),3:0}% | same leader for the last {Pct(tail / Math.Max(1, won), length / n),3:0}% of it | winner was not first after a third {Pct(back, won),3:0}%, was last {Pct(early, won),3:0}% | decided by score {Pct(limit, n),3:0}%, close {Pct(close, limit),3:0}%");
    }
    /// <summary>Whether attacks succeed as often as the screen says, with and without the help that a rival could send from next door.</summary>
    public static void Odds(int n, MapSize map, int turns, int houses)
    {
        var said = new Dictionary<(string, int), (int All, int Won, int Worst)>();
        Parallel.For(0, n, Threads, i =>
        {
            var e = Engine.NewMatch(Config((ulong)(60000 + i), turns, houses, Difficulty.Fair, map, true));
            while (!e.S.Over)
            {
                var all = AllAi(e); var told = new List<(int Seat, int Region, string Who, double Said, double Worst)>();
                foreach (var h in e.S.Houses.Where(h => h.Alive))
                {
                    var v = e.View(h.Seat);
                    foreach (var g in all[h.Seat].Where(o => o.Kind is OrderKind.March or OrderKind.IronRain && !v.IsMine(o.Region)).GroupBy(o => o.Region))
                        if (v.Regions[g.Key] is var t && Balance.Forecast(v, g.First(), g.Skip(1), v.Me) is double p) told.Add((h.Seat, g.Key, t.Owner < 0 ? "minor or rebels" : "rival", p, Balance.Forecast(v, g.First(), g.Skip(1), v.Me, Balance.Reinforcements(v, t))!.Value));
                }
                e.Resolve(all);
                foreach (var x in told) if (e.S.Happenings.FirstOrDefault(a => a.Kind is HappeningKind.Battle or HappeningKind.IronRain && a.Attacker == x.Seat && a.Region == x.Region) is { } b)
                    lock (sync) { var key = (x.Who, (int)Math.Min(9, x.Said * 10)); var (a, w, l) = said.GetValueOrDefault(key); said[key] = (a + 1, w + (b.Success ? 1 : 0), l + (int)Math.Round(100 * x.Worst)); }
            }
        });
        Console.WriteLine($"\n{map} {turns} turns, {houses} Houses: what the screen promised, and how often it came true");
        foreach (var ((who, step), (a, w, l)) in said.OrderBy(x => x.Key)) Console.WriteLine($"  {who,-16} {step * 10,3}% and more: {a,6} attacks, {Pct(w, a),3:0}% won, {l / a,3}% was the promise if all help comes");
    }
    static readonly Lock sync = new();

    // ---------------------------------------------------------------- is a choice worth making?

    /// <summary>Wins of a House that plays like everyone else, except for one change of its orders.</summary>
    static double Wins(int n, MapSize map, int turns, int houses, Func<Engine, List<Order>, List<Order>>? change, Action<Engine>? setup = null)
    {
        int wins = 0;
        Parallel.For(0, n, Threads, i =>
        {
            var c = Config((ulong)(50000 + i), turns, houses, Difficulty.Fair, map, true); c.Seats[0] = c.Seats[0] with { Human = true }; var e = Engine.NewMatch(c); setup?.Invoke(e);
            while (!e.S.Over) { var all = AllAi(e); if (change != null && e.S.Houses[0].Alive) all[0] = change(e, all[0].ToList()); e.Resolve(all); }
            if (e.S.Winner == 0) Interlocked.Increment(ref wins);
        });
        return Pct(wins, n);
    }
    static Func<Engine, List<Order>, List<Order>> Never(Func<Order, bool> ban) => (_, o) => [.. o.Where(x => !ban(x))];
    /// <summary>Puts an order first whenever it is allowed.</summary>
    static Func<Engine, List<Order>, List<Order>> Always(Func<PlayerView, Order?> make) => (e, o) => make(e.View(0)) is { } first && Checker.Problem(e.View(0), [], first) == null ? [first, .. o.Where(x => x != first)] : o;

    public static void Uses(string what, int n, MapSize map, int turns, int houses)
    {
        double usual = Wins(n, map, turns, houses, null), noise = 100 * Math.Sqrt(usual / 100 * (1 - usual / 100) / n); Console.WriteLine($"\n{map} {turns} turns, {houses} Houses, {n} matches each. Normal play wins {usual:0.0}%, give or take {noise:0.0}.");
        void Line(string name, Func<Engine, List<Order>, List<Order>>? change, Action<Engine>? setup = null) => Console.WriteLine($"  {name,-44} {Wins(n, map, turns, houses, change, setup) - usual,6:+0.0;-0.0}");
        if (what is "orders" or "all")
        {
            foreach (var k in Enum.GetValues<OrderKind>().Where(k => k is not (OrderKind.Answer or OrderKind.PressClaim))) Line($"never {k}", Never(o => o.Kind == k));
            foreach (var w in Enum.GetValues<Works>()) Line($"never build {w}", Never(o => o.Kind == OrderKind.Build && o.Works == w));
            foreach (var w in Enum.GetValues<Works>()) Line($"only build {w}", (_, l) => [.. l.Select(o => o.Kind == OrderKind.Build ? o with { Works = w } : o)]);
            foreach (var q in Enum.GetValues<Quota>()) Line($"always a {q} quota", (e, l) => [.. l.Where(o => o.Kind != OrderKind.SetQuota), .. e.S.Houses[0].Quota == q ? Array.Empty<Order>() : [new Order(OrderKind.SetQuota) { Quota = q }]]);
        }
        if (what is "reforms" or "all")
        {
            Line("no reforms", Never(o => o.Kind == OrderKind.Reform));
            foreach (var r in Lore.Reforms) { Line($"never {r.Name}", Never(o => o.Key == r.Key)); Line($"{r.Name} as soon as possible", Always(v => v.Me.Has(r.Key) ? null : new(OrderKind.Reform) { Key = r.Key })); }
        }
        if (what is "people" or "all")
        {
            foreach (var office in Enum.GetValues<Office>())
            {
                foreach (var t in Enum.GetValues<Trait>()) Line($"a {t} {office}", null, e => e.S.Houses[0].Holder(office)!.Trait = t);
                Line($"a brilliant {office} (9)", null, e => { var p = e.S.Houses[0].Holder(office)!; if (office == Office.Praetor) p.Command = 9; else if (office == Office.Spymaster) p.Cunning = 9; else p.Blade = 9; });
                Line($"a poor {office} (3)", null, e => { var p = e.S.Houses[0].Holder(office)!; if (office == Office.Praetor) p.Command = 3; else if (office == Office.Spymaster) p.Cunning = 3; else p.Blade = 3; });
            }
        }
        if (what is "events" or "all")
            // The same message arrives every fourth turn, so that the difference between its answers can be seen at all.
            foreach (var ev in Events.All.Where(x => x.Key is not ("duel" or "truce"))) for (int k = 0; k < ev.Options.Length; k++)
            {
                int choice = k; Line($"{ev.Key}: {ev.Options[k].Label}", (e, l) =>
                {
                    var h = e.S.Houses[0]; if (e.S.Turn % 4 == 0) h.Decisions = [new Decision { Id = e.S.NextId++, Key = ev.Key }];
                    var answers = h.Decisions.Where(d => d.Key == ev.Key).Select(d => new Order(OrderKind.Answer) { Decision = d.Id, Choice = choice }).Where(o => Checker.Problem(e.View(0), [], o) == null).ToList();
                    return [.. answers, .. l.Where(o => o.Kind != OrderKind.Answer || answers.All(a => a.Decision != o.Decision))];
                });
            }
    }

    // Every House of every match plays with its own weights, each a step above or below the present ones. What the winners have in common shows the way.
    // The state is a file, so that it can run in parts.
    public static void Evolve(string file, int seconds, Difficulty d, double step)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew(); var keys = Environment.GetEnvironmentVariable("KEYS") is { } only ? only.Split(',') : Defaults.Keys.ToArray(); (MapSize, int, int)[] plans = [(MapSize.Mars, 40, 3), (MapSize.Mars, 20, 4), (MapSize.Mars, 40, 3), (MapSize.Mars, 60, 3), (MapSize.Luna, 40, 4), (MapSize.Core, 60, 4)];
        // Thresholds need finer steps than weights.
        double Step(string k) => k is "hold" or "crackat" or "reliefat" or "wish" ? Math.Pow(step, .3) : step;
        while (watch.Elapsed.TotalSeconds < seconds)
        {
            var now = File.Exists(file) ? File.ReadAllLines(file).Where(x => x != "").Select(x => x.Split('=')).ToDictionary(x => x[0], x => double.Parse(x[1])) : [];
            double[] sum = new double[keys.Length], up = new double[keys.Length]; double total = 0, squares = 0; int seats = 0; var rng = new Rng((ulong)DateTime.Now.Ticks); ulong batch = rng.Next() % 1000000;
            Parallel.For(0, 1500, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
            {
                var (map, turns, houses) = plans[i % plans.Length]; var mine = new Rng(batch * 7919 + (ulong)i); var c = Config(batch * 3000 + (ulong)i, turns, houses, Difficulty.Fair, map, i % 4 > 0); var e = Engine.NewMatch(c);
                var signs = e.S.Houses.Select(_ => keys.Select(_ => mine.Chance(.5)).ToArray()).ToArray();
                var weights = signs.Select(x => keys.Select((k, n) => (k, V: now.GetValueOrDefault(k, Defaults[k]) * Math.Pow(Step(k), x[n] ? 1 : -1))).ToDictionary(y => y.k, y => y.V)).ToArray();
                while (!e.S.Over) e.Resolve(e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), c.Seed, d, weights[h.Seat])).ToList());
                double all = Math.Max(1, e.S.Houses.Sum(h => Engine.Score(e.S, h)));
                lock (sync) foreach (var h in e.S.Houses)
                {
                    double got = houses * ((e.S.Winner == h.Seat ? .5 : 0) + .5 * Engine.Score(e.S, h) / all); total += got; squares += got * got; seats++;
                    for (int k = 0; k < keys.Length; k++) if (signs[h.Seat][k]) { sum[k] += got; up[k]++; }
                }
            });
            double noise = 2 * Math.Sqrt((squares / seats - total * total / seats / seats) / seats);
            Console.WriteLine($"-- {watch.Elapsed.TotalSeconds:0}s, noise {noise:0.000}");
            for (int k = 0; k < keys.Length; k++)
            {
                double effect = sum[k] / up[k] - (total - sum[k]) / (seats - up[k]), old = now.GetValueOrDefault(keys[k], Defaults[keys[k]]); if (Math.Abs(effect) < 1.3 * noise) continue;
                now[keys[k]] = Math.Round(old * Math.Pow(Step(keys[k]), Math.Clamp(effect / noise / 4, -1, 1)), 3); Console.WriteLine($"{keys[k],-10} {old,7:0.###} -> {now[keys[k]],7:0.###}  ({effect / noise:+0.0;-0.0})");
            }
            File.WriteAllLines(file, now.Select(x => $"{x.Key}={x.Value}"));
        }
    }
    static readonly Dictionary<string, double> Defaults = new() { ["throne"] = 0.8, ["cover"] = 0.65, ["expect"] = 0.25, ["wthrone"] = 0.5, ["path"] = 1.1, ["fuel"] = 60, ["hold"] = 71, ["wfavor"] = 1.3, ["wred"] = 55, ["wappoint"] = 20, ["crackat"] = 50, ["wcrack"] = 1.35, ["reliefat"] = 38, ["wrelief"] = 1.1, ["wspy"] = 9, ["wish"] = 0.75, ["wmarch"] = 2.2, ["columns"] = -0.3, ["far"] = 4, ["wwar"] = 0.75, ["leader"] = 0.9, ["second"] = 0.25, ["wearly"] = 0.7, ["horizon"] = 6, ["wdefend"] = 34, ["topatk"] = 125, ["wgather"] = 5, ["claimodds"] = .35, ["idle"] = 16, ["least"] = 4, ["rich"] = 60, ["wmove"] = 1.2, ["buildat"] = 24, ["bbase"] = 20, ["bleft"] = 72, ["wbuild"] = 2.2, ["wfort"] = 0.7, ["wcourt"] = 0.8, ["lungs"] = 8, ["wlaw"] = 4.4 };
}
