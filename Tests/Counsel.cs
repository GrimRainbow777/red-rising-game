using System.Collections.Concurrent;
using RedRising.Rules;

/// <summary>What the Politico says: whether it is true, clean and short enough, how often it comes, and whether it helps.</summary>
static class CounselTests
{
    /// <summary>One match as the player in seat 0 sees it. What they do is up to the brain, and everybody else is the computer.</summary>
    public static GameState Follow(ulong seed, MapSize map, int turns, int houses, Difficulty d, Player who, Action<PlayerView, CounselMemory>? each = null, Func<PlayerView, CounselMemory, List<Order>, List<Order>>? change = null, Action<GameState>? after = null)
    {
        var c = Sim.Config(seed, turns, houses, d, map); c.Seats[0] = c.Seats[0] with { Human = true }; var e = Engine.NewMatch(c); var s = e.S; var memory = new CounselMemory();
        while (!s.Over)
        {
            var v = e.View(0); List<Order> own = [];
            if (s.Houses[0].Alive) { own = Players.Decide(who, v, seed); if (each != null || change != null) Counsel.Turn(v, memory); each?.Invoke(v, memory); if (change != null) own = change(v, memory, own); }
            e.Resolve([.. s.Houses.Select(h => h.Seat == 0 ? (IReadOnlyList<Order>)own : Ai.Decide(e.View(h.Seat), seed))]); after?.Invoke(s);
        }
        return s;
    }
    public static void Tool(string what, int n, string[] more)
    {
        var words = more.Where(m => !int.TryParse(m, out _)).ToArray(); var who = words.Select(w => Enum.TryParse<Player>(w, true, out var p) ? p : (Player?)null).FirstOrDefault(p => p != null) ?? Player.Careful;
        if (what == "print") Print(n > 0 ? n : 40, words); else if (what == "often") Often(n > 0 ? n : 10, who); else if (what == "council") Councils(n > 0 ? n : 4); else if (what == "on") Answers(n > 0 ? n : 60); else if (what == "help") Help(n > 0 ? n : 100, who);
    }
    /// <summary>counsel print 40: examples to read. counsel print 40 card: only what comes without being asked.</summary>
    public static void Print(int n, string[] more)
    {
        var maps = Enum.GetValues<MapSize>(); int each = Math.Max(1, n / 8); bool cards = more.Contains("card"); string only = more.FirstOrDefault(m => m != "card") ?? "";
        for (int i = 0; n > 0 && i < 400; i++)
        {
            var map = maps[i % 4]; int left = each; var rng = new Random(i);
            Follow((ulong)(900 + i), map, Balance.UsualTurns(map), Math.Min(4 + i % 2, Lore.MaxHouses(map)), (Difficulty)(i / 4 % 3), (Player)(1 + i % 3), (v, m) =>
            {
                var all = Counsel.Alerts(v, m, []); var card = Counsel.Card(v, m, all); if (card != null) Counsel.Shown(v, m, card); if (left <= 0 || n <= 0 || v.Turn < 3) return;
                foreach (var a in cards ? all.Where(a => a == card) : all.Where(a => only == "" ? rng.NextDouble() < .12 : $"{a.Matter}" == only)) { if (left-- <= 0) break; n--; Console.WriteLine($"{map} {Who(v)}: {(a == card ? "CARD " : "")}{a.Matter} {a.Weight}\n   {a.Title}\n   {a.Text}"); }
            });
        }
    }
    static string Show(Proposal p) => $"{p.Text}{(double.IsNaN(p.After) ? "" : double.IsNaN(p.Before) ? $" [{p.After:0%}]" : $" [{p.Before:0%} -> {p.After:0%}]")}{(p.Instead.Count > 0 ? $" (instead of {string.Join(", ", p.Instead.Select(o => o.Kind))})" : "")}{(p.Problem == null ? "" : $" (NOT NOW: {p.Problem})")}\n        {p.Why}";
    static string Who(PlayerView v) => $"turn {v.Turn}/{v.Turns}, {v.Me.Id}, {(Counsel.Speaker(v) is { } p ? $"{p.Trait}, Cunning {p.Cunning}, loyalty {p.Loyalty:0}" : "steward")}";
    /// <summary>counsel council 6: whole councils to read, from different matches and turns.</summary>
    public static void Councils(int n)
    {
        var maps = Enum.GetValues<MapSize>(); for (int i = 0; i < n; i++)
        {
            var map = maps[i % 4]; int turns = Balance.UsualTurns(map), at = 2 + (int)((turns - 2) * ((i * 0.37 + .3) % 1));
            Follow((ulong)(1300 + i), map, turns, Lore.MaxHouses(map), (Difficulty)(i % 3), (Player)(1 + i % 3), (v, m) =>
            {
                if (v.Turn != at) return; var c = Counsel.Hold(v, m, []); Console.WriteLine($"\n==== {map} {Who(v)}\n{c.Opening}"); foreach (var (topic, text, w) in c.Points) Console.WriteLine($"  {topic} ({w}): {text}"); foreach (var (_, text, w) in c.Rivals) Console.WriteLine($"  - ({w}) {text}");
                foreach (var a in c.Alerts) { Console.WriteLine($"  * {a.Matter} {a.Weight}: {a.Title}. {a.Text}"); foreach (var p in a.Answers) Console.WriteLine($"      > {Show(p)}"); } foreach (var p in c.Proposals) Console.WriteLine($"  >> {Show(p)}");
            });
        }
    }
    /// <summary>counsel on 60: what is said about decisions. Every moment is looked at once with each of the many states of a House that come up in matches.</summary>
    public static void Answers(int n)
    {
        var maps = Enum.GetValues<MapSize>(); var seen = new Dictionary<string, int>(); int asked = 0, silent = 0;
        for (int i = 0; i < 60; i++) Follow((ulong)(1700 + i), maps[i % 4], 40, Lore.MaxHouses(maps[i % 4]), (Difficulty)(i % 3), (Player)(1 + i % 3), (v, m) =>
        {
            foreach (var d in v.Me.Decisions)
            {
                asked++; if (Counsel.On(v, d) is not { } x) { silent++; continue; } string key = $"{d.Key} {x.Option}"; seen[key] = seen.GetValueOrDefault(key) + 1; if (seen[key] > 2 || n-- <= 0) continue;
                Console.WriteLine($"{Who(v)}: {d.Key} -> {(x.Option < 0 ? "-" : Events.Of(d.Key).Options[x.Option].Label)}\n    {x.Text}");
            }
        });
        Console.WriteLine($"{asked} decisions, {silent} without a word. " + string.Join(", ", seen.OrderByDescending(s => s.Value).Select(s => $"{s.Key}: {s.Value}")));
    }
    /// <summary>A player who takes proposals one after the other, and gives their own orders with whatever is left.</summary>
    static List<Order> Follows(PlayerView v, CounselMemory m, List<Order> own, int most, bool answers, ConcurrentDictionary<string, int>? kinds = null)
    {
        var plan = new List<Order>(); if (answers) foreach (var d in v.Me.Decisions) if (Counsel.On(v, d) is { Option: >= 0 } x) { var o = new Order(OrderKind.Answer) { Decision = d.Id, Choice = x.Option }; if (Checker.Problem(v, plan, o) == null) { plan.Add(o); kinds?.AddOrUpdate("Answer", 1, (_, x) => x + 1); } }
        for (int i = 0; i < most; i++) { if (Counsel.Hold(v, m, plan).Proposals.FirstOrDefault(p => p.Problem == null) is not { } p) break; plan.AddRange(p.Orders); kinds?.AddOrUpdate($"{p.Matter}", 1, (_, x) => x + 1); }
        foreach (var o in own) if (Checker.Problem(v, plan, o) == null) plan.Add(o); return plan;
    }
    /// <summary>counsel help 200 Beginner: how often a player wins who gives only their own orders, and one who follows one, two or three proposals a turn before that.</summary>
    public static void Help(int n, Player who)
    {
        foreach (var (map, turns) in new[] { (MapSize.Mars, 40), (MapSize.System, 80) }) foreach (var (most, answers) in new[] { (0, false), (0, true), (1, false), (2, false), (3, false), (3, true) })
        {
            int won = 0, dead = 0; var kinds = new ConcurrentDictionary<string, int>(); Parallel.For(0, n, Sim.Threads, i => { var s = Follow((ulong)(3000 + i), map, turns, 4, Difficulty.Fair, who, change: most == 0 && !answers ? null : (v, m, own) => Follows(v, m, own, most, answers, kinds)); if (s.Winner == 0) Interlocked.Increment(ref won); if (!s.Houses[0].Alive) Interlocked.Increment(ref dead); });
            Console.WriteLine($"{map,-7}{who} with {most} proposals a turn{(answers ? " and all answers" : "")}: wins {100.0 * won / n:0.0}%, falls {100.0 * dead / n:0.0}%. " + string.Join(", ", kinds.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / (double)n:0.0}")));
        }
    }
    /// <summary>counsel often 20: how often a card comes, and what it is about.</summary>
    public static void Often(int n, Player who)
    {
        foreach (var d in Enum.GetValues<Difficulty>()) foreach (var map in Enum.GetValues<MapSize>())
        {
            int turns = 0, row = 0, asked = 0; var kinds = new ConcurrentDictionary<string, int>(); var gate = new object();
            Parallel.For(0, n, Sim.Threads, i => { int last = -9; Follow((ulong)(500 + i), map, Balance.UsualTurns(map), Lore.MaxHouses(map), d, who, (v, m) =>
            {
                var all = Counsel.Alerts(v, m, []); var card = Counsel.Card(v, m, all); lock (gate) { turns++; asked += all.Count; if (card != null) { if (last == v.Turn - 1) row++; last = v.Turn; kinds.AddOrUpdate($"{card.Matter}{(card.Weight == Weight.Critical ? "!" : "")}", 1, (_, x) => x + 1); } } if (card != null) Counsel.Shown(v, m, card);
            }); });
            int cards = kinds.Values.Sum(); Console.WriteLine($"{map,-7}{d,-7}{who}: a card on {100.0 * cards / turns:0}% of turns, two in a row {100.0 * row / turns:0}%, {asked / (double)turns:0.0} matters open. " + string.Join(", ", kinds.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {100.0 * k.Value / cards:0}%")));
        }
    }
}
