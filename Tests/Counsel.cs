using System.Collections.Concurrent;
using RedRising.Rules;

/// <summary>What the Politico says: whether it is true, clean and short enough, how often it comes, and whether it helps.</summary>
static class CounselTests
{
    /// <summary>One match as the player in seat 0 sees it. What they do is up to the brain, and everybody else is the computer.</summary>
    public static GameState Follow(ulong seed, MapSize map, int turns, int houses, Difficulty d, Player who, Action<PlayerView, CounselMemory>? each = null, Func<PlayerView, CounselMemory, List<Order>, List<Order>>? change = null, Action<GameState>? start = null)
    {
        var c = Sim.Config(seed, turns, houses, d, map); c.Seats[0] = c.Seats[0] with { Human = true }; var e = Engine.NewMatch(c); var s = e.S; var memory = new CounselMemory(); start?.Invoke(s);
        while (!s.Over)
        {
            var v = e.View(0); List<Order> own = [];
            if (s.Houses[0].Alive) { own = Players.Decide(who, v, seed); if (each != null || change != null) Counsel.Turn(v, memory); each?.Invoke(v, memory); if (change != null) own = change(v, memory, own); }
            e.Resolve([.. s.Houses.Select(h => h.Seat == 0 ? (IReadOnlyList<Order>)own : Ai.Decide(e.View(h.Seat), seed))]);
        }
        return s;
    }
    /// <summary>The replay before anything else is said: everything about the player's own House, and the two heaviest of the other stories that the Politico has a word about.</summary>
    static void Replay(PlayerView v, CounselMemory m)
    {
        var all = Counsel.OnAir(v, m).Select(x => (H: x.Key, A: x.Value)).ToList(); bool Own(Happening h) => h.Attacker == v.Seat || h.Defender == v.Seat; foreach (var x in all.Where(x => Own(x.H)).Concat(all.Where(x => !Own(x.H)).OrderByDescending(x => x.A.Weight).Take(2))) Counsel.Heard(m, x.A);
    }
    public static void Tool(string what, int n, string[] more)
    {
        var words = more.Where(m => !int.TryParse(m, out _)).ToArray(); var who = words.Select(w => Enum.TryParse<Player>(w, true, out var p) ? p : (Player?)null).FirstOrDefault(p => p != null) ?? Player.Careful;
        if (what == "match") Whole(n, more, who); else if (what == "print") Print(n > 0 ? n : 40, words); else if (what == "say") Say(n > 0 ? n : 40, words.FirstOrDefault() ?? "beside"); else if (what == "often") Often(n > 0 ? n : 10, who); else if (what == "council") Councils(n > 0 ? n : 4); else if (what == "on") Answers(n > 0 ? n : 60); else if (what == "true") True(n > 0 ? n : 20, who); else if (what == "strikes") Strikes(n > 0 ? n : 10, who); else if (what == "fit") Fit(n > 0 ? n : 20); else if (what == "help") Help(n > 0 ? n : 100, who);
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
    /// <summary>counsel say 40 beside: what is said in one place, such as beside (the HC), before (an order), point, rival, proposal or answer. No place twice in a row, and every text once.</summary>
    public static void Say(int n, string where)
    {
        var maps = Enum.GetValues<MapSize>(); var seen = new HashSet<string>(); var rng = new Random(3); for (int i = 0; n > 0 && i < 200; i++) { int left = 4; Follow((ulong)(8100 + i), maps[i % 4], Balance.UsualTurns(maps[i % 4]), Lore.MaxHouses(maps[i % 4]), (Difficulty)(i % 3), (Player)(1 + i % 3), (v, m) =>
        {
            foreach (var x in Everything(v, m).Where(x => x.Where.StartsWith(where)).OrderBy(_ => rng.Next()).Take(1)) if (left > 0 && n > 0 && rng.Next(3) == 0 && seen.Add(x.Text)) { left--; n--; Console.WriteLine($"{maps[i % 4]} {Who(v)}: {x.Where}\n   {x.Title}\n   {x.Text}"); }
        }); }
    }
    /// <summary>counsel match 7 Mars Harsh Beginner [council] [takes]: a whole match as the player hears it. Beside the HC, the card, the line above the orders, the advice in decisions, and with "council" what stands there. With "takes" the player does what the line says before anything else.</summary>
    public static void Whole(int seed, string[] more, Player who)
    {
        T Named<T>(T other) where T : struct, Enum => more.Select(m => !int.TryParse(m, out _) && Enum.TryParse<T>(m, true, out var x) ? x : (T?)null).FirstOrDefault(x => x != null) ?? other; var map = Named(MapSize.Mars); int turns = more.FirstOrDefault(m => m.StartsWith("turns=")) is { } t ? int.Parse(t[6..]) : Balance.UsualTurns(map); bool all = more.Contains("council"), takes = more.Contains("takes");
        int spoke = 0, last = 0; var s = Follow((ulong)seed, map, turns, Math.Min(4, Lore.MaxHouses(map)), Named(Difficulty.Fair), who, (v, m) =>
        {
            last = v.Turn; Console.WriteLine($"\n== {Who(v)}, {v.Mine.Count()} provinces, {v.Me.Standing:0} standing | " + string.Join(", ", v.Rivals.Where(r => r.Alive).Select(r => $"{r.Id} {r.Regions} {r.Relation}{(r.Claiming ? $" CLAIMS {r.ClaimTurns}/{r.ClaimHold}" : "")}")));
            var air = Counsel.OnAir(v, m); foreach (var h in v.Happenings) { var a = air.GetValueOrDefault(h); if (a != null || h.Attacker == v.Seat || h.Defender == v.Seat) Console.WriteLine($"  hc: {h.Text}{(a == null ? "" : $"\n      -> {a.Weight}: {a.Title}. {a.Text}")}"); }
            Replay(v, m); var alerts = Counsel.Alerts(v, m, []); if (Counsel.Card(v, m, alerts) is { } card) { Counsel.Shown(v, m, card); spoke++; Console.WriteLine($"  CARD {card.Weight} [{card.Key}] {card.Title}. {card.Text}"); foreach (var p in card.Answers) Console.WriteLine($"      > {Show(p)}"); }
            foreach (var d in v.Me.Decisions) if (Counsel.On(v, d) is { } x) Console.WriteLine($"  asked: {d.Key} -> {(x.Option < 0 ? "-" : Events.Of(d.Key).Options[x.Option].Label)}. {x.Text}"); Console.WriteLine($"  LINE {(Counsel.First(v, m, []) is { } f ? Show(f) : "-")}"); if (!all) return;
            var c = Counsel.Hold(v, m, []); Counsel.Heard(v, m, c); Console.WriteLine($"  \"{c.Opening}\""); foreach (var (topic, text, w) in c.Points) Console.WriteLine($"  {topic} ({w}): {text}"); foreach (var (_, text, w) in c.Rivals) Console.WriteLine($"  - ({w}) {text}"); foreach (var a in c.Alerts) Console.WriteLine($"  * {a.Matter} {a.Weight}{(a.Handled ? " handled" : "")}: {a.Title}. {a.Text}"); foreach (var p in c.Proposals) Console.WriteLine($"  >> {Show(p)}");
        }, (v, m, own) => { var plan = takes ? Follows(v, m, own, 1, true) : own; Console.WriteLine("  given: " + string.Join(", ", plan.Select(o => $"{o.Kind}{(o.Region >= 0 ? " " + Lore.InText(o.Region) : "")}{(o.Amount > 0 ? $" {o.Amount}" : "")}{(o.House >= 0 ? " " + v.Rival(o.House)?.Id : "")}"))); return plan; });
        Console.WriteLine($"\n{s.Outcome}, winner {(s.Winner < 0 ? "nobody" : s.Houses[s.Winner].Id)}, {spoke} cards on {last} turns.");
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
        for (int i = 0; i < most; i++) { var c = Counsel.Hold(v, m, plan); Counsel.Heard(v, m, c); if (c.Proposals.FirstOrDefault(p => p.Problem == null) is not { } p) break; plan.AddRange(p.Orders); kinds?.AddOrUpdate($"{p.Matter}", 1, (_, x) => x + 1); }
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
    /// <summary>counsel strikes 20: how often the attacks that are proposed succeed, by the chance if all help came that could.</summary>
    public static void Strikes(int n, Player who)
    {
        var sums = new ConcurrentDictionary<string, (int N, int Won, double Said)>(); var maps = Enum.GetValues<MapSize>(); Parallel.For(0, n * 12, Sim.Threads, i =>
        {
            var sent = new List<(int Region, string Key, double P)>(); Follow((ulong)(8000 + i), maps[i % 4], Balance.UsualTurns(maps[i % 4]), Lore.MaxHouses(maps[i % 4]), (Difficulty)(i / 4 % 3), who, change: (v, m, own) =>
            {
                foreach (var (region, key, p) in sent) { bool won = v.Happenings.Any(h => h.Region == region && h.Attacker == 0 && h.Success); sums.AddOrUpdate(key, (1, won ? 1 : 0, p), (_, x) => (x.N + 1, x.Won + (won ? 1 : 0), x.Said + p)); } sent.Clear();
                var plan = new List<Order>(); foreach (var p in Counsel.Hold(v, m, []).Proposals.Where(p => p.Matter == Matter.Strike && p.Orders[0].Kind == OrderKind.March)) { var t = v.Regions[p.Region]; double least = Balance.Forecast(v, new(OrderKind.March) { Region = p.Region, Amount = p.Orders.Sum(o => o.Amount) }, [], v.Me, Balance.Reinforcements(v, t)) ?? 0; plan.AddRange(p.Orders); sent.Add((p.Region, t.Owner < 0 ? "minor" : $"rival, at least {Math.Floor(least * 4) / 4:0%}", p.After)); }
                foreach (var o in own) if (Checker.Problem(v, plan, o) == null) plan.Add(o); return plan;
            });
        });
        foreach (var (key, x) in sums.OrderBy(x => x.Key)) Console.WriteLine($"  {key,-22} {x.N,5} attacks, promised {x.Said / x.N:0%}, won {x.Won / (double)x.N:0%}");
    }
    /// <summary>counsel true 20: how often a card was followed by what it warned of, within a few turns, and how often the same thing comes on any turn.</summary>
    public static void True(int n, Player who)
    {
        // What has to be seen, and within how many turns.
        static (int, Func<Happening, bool>)? Test(Alert a, int me) => a.Matter switch
        {
            Matter.LandWeak or Matter.SeatWeak => (3, h => h.Defender == me && h.Region >= 0 && a.Regions.Contains(h.Region) && h.Kind is HappeningKind.Battle or HappeningKind.IronRain), Matter.WarOnUs => (3, h => h.Defender == me && h.Attacker == a.House && h.Kind is HappeningKind.Battle or HappeningKind.IronRain),
            Matter.ClaimNear => (5, h => h.Kind == HappeningKind.Claimed && h.Success && h.Attacker == a.House), Matter.WarLikely => (3, h => h.Kind == HappeningKind.WarDeclared && h.Defender == me && h.Attacker == a.House), Matter.Fleet => (3, h => h.Defender == me && h.Kind == HappeningKind.IronRain && h.Attacker == a.House),
            Matter.WorldNear => (6, h => h.Kind == HappeningKind.WorldTaken && h.Attacker == a.House), Matter.Rising => (5, h => h.Kind == HappeningKind.Uprising && h.Region == a.Region), Matter.Courted => (5, h => h.Kind == HappeningKind.Joined && h.Region == a.Region), Matter.TruceEnds => (4, h => h.Kind == HappeningKind.WarDeclared && (h.Defender == me && h.Attacker == a.House || h.Attacker == me && h.Defender == a.House)), _ => null,
        };
        var hits = new ConcurrentDictionary<string, (int Cards, int True, int Lost)>(); var maps = Enum.GetValues<MapSize>(); int turns = 0, attacked = 0; Parallel.For(0, n * 12, Sim.Threads, i =>
        {
            var map = maps[i % 4]; var cards = new List<(int Turn, Alert A)>(); var tape = new Dictionary<int, List<Happening>>();
            Follow((ulong)(7000 + i), map, Balance.UsualTurns(map), Lore.MaxHouses(map), (Difficulty)(i / 4 % 3), who, (v, m) => { tape[v.Turn] = [.. v.Happenings]; Replay(v, m); if (Counsel.Card(v, m, Counsel.Alerts(v, m, [])) is { } a) { cards.Add((v.Turn, a)); Counsel.Shown(v, m, a); } }); int last = tape.Keys.DefaultIfEmpty(0).Max();
            IEnumerable<Happening> After(int turn, int k) => Enumerable.Range(turn + 1, k).SelectMany(t => tape.GetValueOrDefault(t) ?? []);
            foreach (var (turn, a) in cards) if (Test(a, 0) is var (k, yes) && turn + k <= last) { bool so = After(turn, k).Any(yes), lost = After(turn, k).Any(h => yes(h) && h.Success); hits.AddOrUpdate($"{a.Matter} {a.Weight}", (1, so ? 1 : 0, lost ? 1 : 0), (_, x) => (x.Cards + 1, x.True + (so ? 1 : 0), x.Lost + (lost ? 1 : 0))); }
            for (int t = 1; t + 3 <= last; t++) { Interlocked.Increment(ref turns); if (After(t, 3).Any(h => h.Defender == 0 && h.Kind is HappeningKind.Battle or HappeningKind.IronRain)) Interlocked.Increment(ref attacked); }
        });
        Console.WriteLine($"{who}, {n * 12} matches. On any turn an attack on some province follows within three turns in {attacked / (double)turns:0%}."); foreach (var (key, x) in hits.OrderByDescending(h => h.Value.Cards)) Console.WriteLine($"  {key,-22} {x.Cards,5} cards, came true {x.True / (double)x.Cards:0%}, and successfully {x.Lost / (double)x.Cards:0%}");
    }
    /// <summary>
    /// counsel fit 40: weighs the signs of a war again. For every turn on which a House next door is at peace with the player, it notes the signs and whether that House declared war within three turns.
    /// Every second match is left out of the count and tells how good the result is. The last line belongs into Counsel.Alerts.cs.
    /// </summary>
    public static void Fit(int n)
    {
        var rows = new ConcurrentBag<(bool Test, double[] Signs, bool War)>(); var jobs = Enum.GetValues<MapSize>().SelectMany(map => Enum.GetValues<Difficulty>().SelectMany(d => Enumerable.Range(0, n).Select(i => (map, d, i)))).ToArray();
        Parallel.ForEach(jobs, Sim.Threads, j =>
        {
            var seen = new List<(int Turn, int Seat, double[] Signs)>(); var wars = new HashSet<(int, int)>(); int last = 0;
            Follow((ulong)(20000 + j.i + 1000 * (int)j.d), j.map, Balance.UsualTurns(j.map), Lore.MaxHouses(j.map) - j.i % 2, j.d, (Player)(1 + j.i % 3), (v, m) =>
            {
                last = v.Turn; foreach (var h in v.Happenings) if (h.Kind == HappeningKind.WarDeclared && h.Defender == v.Seat) wars.Add((v.Turn, h.Attacker));
                foreach (var r in v.Rivals) if (r.Alive && r.Relation == Relation.Peace && v.Mine.Any(x => v.Links(x.Id).Any(l => v.Regions[l].Owner == r.Seat))) seen.Add((v.Turn, r.Seat, Counsel.Signs(v, m, r)));
            });
            foreach (var x in seen) if (x.Turn + 3 <= last) rows.Add((j.i / 2 % 2 == 1, x.Signs, Enumerable.Range(1, 3).Any(k => wars.Contains((x.Turn + k, x.Seat)))));
        });
        var learn = rows.Where(r => !r.Test).ToArray(); var test = rows.Where(r => r.Test).ToArray(); int size = Counsel.SignNames.Length; var w = new double[size]; double P(double[] s, double[] by) => 1 / (1 + Math.Exp(-s.Zip(by, (a, b) => a * b).Sum()));
        for (int step = 0; step < 25; step++)
        {
            var g = new double[size]; var a = new double[size, size]; for (int i = 1; i < size; i++) { g[i] = -w[i]; a[i, i] = 1; }
            foreach (var (_, s, war) in learn) { double p = P(s, w), q = p * (1 - p); for (int i = 0; i < size; i++) { g[i] += s[i] * ((war ? 1 : 0) - p); for (int k = 0; k < size; k++) a[i, k] += q * s[i] * s[k]; } }
            for (int i = 0; i < size; i++) { double top = a[i, i] + 1e-9; for (int k = i; k < size; k++) a[i, k] /= top; g[i] /= top; for (int r = 0; r < size; r++) if (r != i) { double f = a[r, i]; for (int k = i; k < size; k++) a[r, k] -= f * a[i, k]; g[r] -= f * g[i]; } }
            for (int i = 0; i < size; i++) w[i] += g[i];
        }
        double Rank(Func<double[], double> by) { var o = test.OrderBy(r => by(r.Signs)).ToArray(); double sum = 0; int yes = 0; for (int i = 0; i < o.Length; i++) if (o[i].War) { sum += i + 1; yes++; } return (sum - yes * (yes + 1.0) / 2) / (yes * (double)(o.Length - yes)); }
        Console.WriteLine($"{learn.Length} cases to learn from and {test.Length} to test, war in {test.Average(r => r.War ? 1.0 : 0):0.0%} of them. A war ranks above no war in {Rank(s => P(s, w)):0.0%} of all pairs, with the best chance alone in {Rank(s => s[3]):0.0%}.");
        foreach (var (lo, hi) in new[] { (0, .1), (.1, .2), (.2, .35), (.35, .5), (.5, .6), (.6, 1) }) { var part = test.Where(r => P(r.Signs, w) is var p && p >= lo && p < hi).ToArray(); if (part.Length > 0) Console.WriteLine($"  said {lo:0%} to {hi:0%}: {part.Length / (double)test.Length:0.0%} of the cases, and war came in {part.Average(r => r.War ? 1.0 : 0):0%}"); }
        for (int i = 0; i < size; i++) Console.WriteLine($"  {w[i],6:0.00}  {Counsel.SignNames[i]}"); Console.WriteLine($"signs = [{string.Join(", ", w.Select(x => x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)))}];");
    }
    /// <summary>counsel often 20: how often a card comes, and what it is about.</summary>
    public static void Often(int n, Player who)
    {
        foreach (var d in Enum.GetValues<Difficulty>()) foreach (var map in Enum.GetValues<MapSize>())
        {
            int turns = 0, row = 0, asked = 0; var kinds = new ConcurrentDictionary<string, int>(); var gate = new object();
            Parallel.For(0, n, Sim.Threads, i => { int last = -9; Follow((ulong)(500 + i), map, Balance.UsualTurns(map), Lore.MaxHouses(map), d, who, (v, m) =>
            {
                Replay(v, m); var all = Counsel.Alerts(v, m, []); var card = Counsel.Card(v, m, all); lock (gate) { turns++; asked += all.Count; if (card != null) { if (last == v.Turn - 1) row++; last = v.Turn; kinds.AddOrUpdate($"{card.Matter}{(card.Weight == Weight.Critical ? "!" : "")}", 1, (_, x) => x + 1); } } if (card != null) Counsel.Shown(v, m, card);
            }); });
            int cards = kinds.Values.Sum(); Console.WriteLine($"{map,-7}{d,-7}{who}: a card on {100.0 * cards / turns:0}% of turns, two in a row {100.0 * row / turns:0}%, {asked / (double)turns:0.0} matters open. " + string.Join(", ", kinds.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {100.0 * k.Value / cards:0}%")));
        }
    }

    // ------------------------------------------------------------ the checks

    static void Must(bool ok, string what) { if (!ok) throw new Exception(what); }
    /// <summary>Everything the Politico could say to this player now, and where it was said.</summary>
    static IEnumerable<(string Where, string Title, string Text)> Everything(PlayerView v, CounselMemory m)
    {
        var c = Counsel.Hold(v, m, []); yield return ("opening", "-", c.Opening); foreach (var p in c.Points) yield return ($"point {p.Topic}", p.Topic, p.Text); foreach (var r in c.Rivals) yield return ("rival", "-", r.Text); foreach (var p in c.Proposals.Concat(c.Alerts.SelectMany(a => a.Answers))) yield return ($"proposal {p.Key}", p.Text, p.Why);
        foreach (var a in c.Alerts) yield return ($"alert {a.Matter}", a.Title, a.Text); foreach (var (h, x) in Counsel.OnAir(v, m)) yield return ($"beside {h.Kind}", x.Title, x.Text); foreach (var n in v.Me.News.Where(n => n.Turn == v.Turn - 1)) if (Counsel.OnAir(v, m, n) is { } x) yield return ($"about {n.Tale?.Tag}", x.Title, x.Text); foreach (var d in v.Me.Decisions) if (Counsel.On(v, d) is { } x) yield return ($"answer {d.Key}", "-", x.Text);
        foreach (var o in Orders(v)) if (Counsel.Before(v, m, o, []) is { } x) yield return ($"before {o.Kind}", x.Title, x.Text);
    }
    /// <summary>One order of every kind that the Politico has a word about, against every House.</summary>
    static IEnumerable<Order> Orders(PlayerView v) => v.Rivals.Where(r => r.Alive).SelectMany(r => new Order[]
    {
        new(OrderKind.DeclareWar) { House = r.Seat, Choice = r.Relation == Relation.Truce ? Balance.BreakTruce : 0 }, new(OrderKind.OfferTruce) { House = r.Seat }, new(OrderKind.Suborn) { House = r.Seat, Person = r.Circle[v.Turn % r.Circle.Count].Id }, new(OrderKind.Hostage) { House = r.Seat, Person = v.Me.Circle[v.Turn % v.Me.Circle.Count].Id },
        new(OrderKind.Duel) { House = r.Seat, Choice = Balance.ToTheDeath, Stances = "HHH" }, new(OrderKind.Duel) { House = r.Seat, Choice = Balance.ToAYield, Stances = "LBH" },
    }).Append(new(OrderKind.PressClaim)).Concat(Lore.Reforms.Where(l => !v.Me.Has(l.Key)).Select(l => new Order(OrderKind.Reform) { Key = l.Key })).Concat(v.Mine.Where(r => r.Troops > 1).Select(r => new Order(OrderKind.March) { From = r.Id, Region = v.Links(r.Id).First(), Amount = r.Troops!.Value - 1 })).Where(o => Checker.Problem(v, [], o) == null);
    static void Many(int matches, Action<PlayerView, CounselMemory, GameState> look, ulong first = 4000)
    {
        var maps = Enum.GetValues<MapSize>(); Parallel.For(0, matches, Sim.Threads, i =>
        {
            GameState? now = null; Follow(first + (ulong)i, maps[i % 4], Balance.UsualTurns(maps[i % 4]), Lore.MaxHouses(maps[i % 4]) - i % 2, (Difficulty)(i / 4 % 3), (Player)(1 + i % 3), (v, m) => { try { look(v, m, now!); } catch (Exception e) { throw new Exception($"match {i}, {Who(v)}: {e.Message}", e); } }, start: s => now = s);
        });
    }
    /// <summary>The same House with another Politico, or none.</summary>
    static PlayerView With(GameState s, Trait? trait, int cunning, double loyalty)
    {
        var copy = Save.Read(Save.Write(s)); var p = copy.Houses[0].Holder(Office.Politico); if (p == null) return new Engine(copy).View(0); if (trait is not { } t) p.GuestOf = copy.Houses.Skip(1).First(h => h.Alive).Seat; else (p.Trait, p.Cunning, p.Loyalty) = (t, cunning, loyalty); return new Engine(copy).View(0);
    }

    public static void Run(Action<string, Func<bool>> check)
    {
        check("The texts of the Politico are clean, short enough and never the same twice", () =>
        {
            // The longest word that can stand in each gap.
            string Longest(IEnumerable<string> all) => all.MaxBy(x => x.Length)!; string land = Longest(Lore.Regions.Select(r => Lore.InText(r.Id))), house = Longest(Enum.GetValues<HouseId>().Select(h => "House " + Lore.Of(h).Name));
            var gaps = new Dictionary<string, string> { ["A"] = house, ["D"] = Longest(Lore.Regions.Select(r => Lore.Holder(r.Id)).Append(house)), ["P"] = land, ["it"] = "them", ["F"] = land, ["T"] = "the Citadel", ["at"] = Longest(Lore.Regions.Select(r => Lore.Where(r.Id))), ["W"] = Longest(Enum.GetValues<World>().Select(w => Lore.Of(w).InText)), ["Seat"] = "the ArchGovernor's seat", ["Law"] = Longest(Lore.Reforms.Select(r => r.Name)) };
            var lines = Counsel.Script.ToList(); Must(lines.Count > 600, $"only {lines.Count} lines"); if (lines.GroupBy(l => (l.Text, l.Title, l.Title || l.Section.StartsWith("plain ") ? l.Section : "")).FirstOrDefault(g => g.Count() > 1) is { } two) throw new Exception("twice: " + two.Key.Text); if (lines.Where(l => !l.Title).Select(l => (l.Text, l.Mark)).Distinct().GroupBy(l => l.Mark).Any(g => g.Count() > 1)) throw new Exception("two lines have the same mark");
            foreach (var l in lines)
            {
                string full = l.Text; foreach (var gap in l.Slots) full = full.Replace("{" + gap + "}", gaps.GetValueOrDefault(gap, "12 legions")); int max = l.Title ? Counsel.LongestTitle + 14 : Counsel.LongestText + 20; Must(full.Length <= max, $"{full.Length} letters: {full}"); Must(!full.Any(c => c is ';' or '!' or '\u2013' or '\u2014') && !full.Contains(" - ") && !full.Contains("  "), "writing: " + l.Text);
                Must(l.Title || l.Text.Count(c => c is '.' or '?') <= 2 && l.Text[^1] is '.' or '?', "sentences: " + l.Text); Must(l.When.Length > 0 && l.When.All(w => w != ""), "no tag: " + l.Text);
            }
            foreach (var section in lines.Select(l => l.Section).Where(s => s.StartsWith("advice "))) Must(Events.Of(section[7..]) != null, section); foreach (var e in Events.All) Must(lines.Any(l => l.Section == "advice " + e.Key), "no advice on " + e.Key); return true;
        });
        check("Whatever the Politico says in a match has no gaps, fits, and is the same when it is asked again", () => { Many(16, (v, m, _) =>
        {
            var said = Everything(v, m).ToList(); foreach (var (where, title, text) in said) { Must(title != "" && text != "" && !(title + text).Contains('{') && !text.Contains("NaN") && !text.Contains("-1"), $"{where}: {title} | {text}"); Must(text.Length <= Counsel.LongestText + (where.StartsWith("point") ? 20 : 0) && (where.StartsWith("proposal") || title.Length <= Counsel.LongestTitle), $"{where}, {text.Length} letters: {title} | {text}"); }
            if (v.Turn % 9 == 0) Must(said.SequenceEqual(Everything(v, m)), "it said something else the second time"); if (Counsel.Card(v, m, Counsel.Alerts(v, m, [])) is { } a) Counsel.Shown(v, m, a);
        }); return true; });
        check("Every Politico names the same facts, whatever they are like. One who is about to turn hides all but the worst, and the steward sees less", () => { Many(12, (v, m, s) =>
        {
            if (v.Turn % 6 != 3 || v.Me.Holder(Office.Politico) == null) return; static string[] Facts(PlayerView v, CounselMemory m) => [.. Counsel.Alerts(v, m, []).Where(a => a.Matter is not (Matter.Reward or Matter.Betrayal or Matter.Bribed)).Select(a => $"{a.Key} {a.Weight} {a.Chance:0.000}").Order()];
            static void Same(string[] a, string[] b) => Must(a.SequenceEqual(b), "other facts: " + string.Join(", ", a.Except(b).Select(x => "without " + x).Concat(b.Except(a).Select(x => "with " + x)))); foreach (int cunning in new[] { 4, 7, 9 })
            {
                var all = Enum.GetValues<Trait>().Select(t => With(s, t, cunning, 70)).ToList(); var facts = Facts(all[0], m); foreach (var x in all) { Must(Counsel.VoiceOf(x) == Voice.Full, "voice"); Same(facts, Facts(x, m)); }
                Must(all.All(x => Counsel.Hold(x, m, []).Proposals.Count <= (cunning == 4 ? 1 : cunning == 7 ? 2 : 3)), "too many proposals"); var cool = With(s, Trait.Proud, cunning, 30); Must(Counsel.VoiceOf(cool) == Voice.Cool, "voice"); Same(facts, Facts(cool, m)); var plain = Counsel.Hold(cool, m, []); Must(plain.Proposals.Count == 0 && plain.Alerts.All(a => a.Answers.Count == 0) && v.Me.Decisions.All(d => Counsel.On(cool, d) == null), "a cool Politico proposes something");
            }
            var sly = With(s, Trait.Proud, 9, 10); var open = Counsel.Alerts(sly, m, []); Must(Counsel.VoiceOf(sly) == Voice.Evasive && Counsel.Hold(sly, m, []) is { Proposals.Count: 0, Opening.Length: > 0 }, "evasive"); Must(v.Rivals.All(r => !r.Claiming || open.Any(a => a.Matter == Matter.ClaimMade && a.House == r.Seat)), "a claim is hidden"); Must(open.All(a => a.Matter is Matter.ClaimMade or Matter.WarOnUs or Matter.ClaimNear or Matter.Betrayal), "an evasive one says too much");
            var steward = With(s, null, 0, 0); Must(Counsel.VoiceOf(steward) == Voice.Steward && Counsel.First(steward, m, []) == null && Everything(steward, m).All(x => !x.Text.Contains("my liege")), "the steward speaks like a Politico");
        }); return true; });
        check("The Politico speaks up on two turns in five at most, once a turn, and on two in a row only when it is critical or land can still be saved", () =>
        {
            int turns = 0, cards = 0; var last = new ConcurrentDictionary<CounselMemory, int>(); Many(24, (v, m, _) =>
            {
                Interlocked.Increment(ref turns); Replay(v, m); var all = Counsel.Alerts(v, m, []); if (Counsel.Card(v, m, all) is not { } a) return; Interlocked.Increment(ref cards); Must(a.Weight == Weight.Critical || last.GetValueOrDefault(m, -9) < v.Turn - 1 || a is { Matter: Matter.LandWeak, Chance: >= .8 } && a.Answers.Any(p => p.Problem == null), "two in a row"); Must(a.Weight != Weight.Note, "a note on a card"); last[m] = v.Turn; Counsel.Shown(v, m, a); Must(Counsel.Card(v, m, all) == null, "a second card on the same turn");
            }, 4100); double share = cards / (double)turns; return share is > .2 and < .42 ? true : throw new Exception($"on {share:0.0%} of the turns");
        });
        check("Every proposal can be ordered as it stands, is no worse than doing nothing, and never cruel or faithless", () => { Many(16, (v, m, _) =>
        {
            var c = Counsel.Hold(v, m, []); var before = m.Offered.ToDictionary(); string top = c.Proposals.FirstOrDefault()?.Key ?? "", line = Counsel.First(v, m, [])?.Key ?? ""; Must(line == top || line == "" && before.TryGetValue(top, out var stood) && stood.Last > stood.First, "the first proposal is another one"); Must(line == "" || m.Offered[line].Last == v.Turn && m.Offered[line].Last - m.Offered[line].First < 2 || c.Proposals[0].Matter is Matter.ClaimMade or Matter.Claim or Matter.LastTurn or Matter.Pay, $"{line} stands there for the third turn"); int half = Math.Max(2, Balance.Commands(v) / 2); if (!v.Me.Claiming && c.Proposals.All(p => p.Matter is not (Matter.ClaimMade or Matter.LastTurn or Matter.Claim))) Must(c.Proposals.Sum(p => p.Orders.Sum(o => Balance.PriceOf(v.Me, o).Command)) <= half, "they take more than half of the commands");
            // Together, one after the other, and with orders that are planned already.
            var plan = new List<Order>(); foreach (var p in c.Proposals.Where(p => p.Problem == null)) { foreach (var o in p.Instead) plan.Remove(o); Take(plan, p); } var own = Players.Decide(Player.Careful, v, 1); foreach (var p in Counsel.Hold(v, m, own).Proposals.Concat(c.Alerts.SelectMany(a => a.Answers))) if (p.Problem == null) { var l = c.Alerts.Any(a => a.Answers.Contains(p)) ? [] : own.Where(o => !p.Instead.Contains(o)).ToList(); Take(l, p); }
            void Take(List<Order> l, Proposal p)
            {
                Must(p.Orders.Count > 0, "nothing to order: " + p.Key); foreach (var o in p.Orders) { if (Checker.Problem(v, l, o) is { } no) throw new Exception($"{p.Key}, {p.Text}: {no}"); l.Add(o); }
                Must(p.Orders.All(o => o.Kind is OrderKind.March or OrderKind.Recruit or OrderKind.Court or OrderKind.Reward or OrderKind.Favor or OrderKind.Relief or OrderKind.Crackdown or OrderKind.Sell or OrderKind.OfferTruce or OrderKind.Reform or OrderKind.PressClaim || o is { Kind: OrderKind.Build, Works: not Works.Forts } or { Kind: OrderKind.Duel, Choice: Balance.ToAYield } || o.Kind == OrderKind.IronRain && p.Matter == Matter.ClaimMade || o.Kind == OrderKind.DeclareWar && o.Choice != Balance.BreakTruce && (v.Rival(o.House)!.Claiming || v.Turn >= v.Turns - 2 && v.Me.Entitled(o.House))), "they should not propose this: " + p.Text);
                if (!double.IsNaN(p.Before)) Must(p.Matter == Matter.Cover ? p.After < p.Before : p.After > p.Before, $"{p.Text}: {p.Before:0.00} becomes {p.After:0.00}");
            }
        }, 4200); return true; });
        check("Nobody hears that they are safe while an enemy stands next door or is strong enough, and land that nothing can hold comes before a gift", () => { Many(16, (v, m, _) =>
        {
            var ready = Threats.Ready(v, []); bool near = v.Mine.Any(r => v.Links(r.Id).Any(l => v.Rival(v.Regions[l].Owner) is { Relation: Relation.War })), weak = v.Mine.Any(r => Threats.Planned(v, [], ready, r.Id).Land >= .5); var c = Counsel.Hold(v, m, []);
            if (c.Voice == Voice.Full) foreach (var p in c.Points.Where(p => p.Topic == "What threatens us")) { Must(!near || !p.Text.Contains("can reach us"), "an enemy is next door: " + p.Text); Must(!weak || p.Weight > Weight.Note, "one of ours can fall: " + p.Text); }
            var (best, see) = Counsel.Above(v, m, [], c.Alerts); Must(best == null || see == null, "two things in one line"); if (best is { Matter: Matter.Favor or Matter.Visit or Matter.Reward }) Must(!c.Alerts.Any(a => a is { Matter: Matter.LandWeak or Matter.SeatWeak, Weight: > Weight.Note, Handled: false, Chance: >= .5 } && !a.Answers.Any(p => p.Problem == null)), "a kind word while land is lost");
            if (c.Alerts.FirstOrDefault(a => a.Answers.Any(p => p.Problem == null)) is { } card) Must(Counsel.Above(v, m, [], c.Alerts, card) is var (other, more) && (other == null || card.Answers.All(p => p.Key != other.Key)) && more?.Key != card.Key, "the card and the line say the same");
        }, 4250); return true; });
        check("The Politico knows nothing that the player could not know", () => { Many(8, (v, m, s) =>
        {
            if (v.Turn % 5 != 2) return; var other = Save.Read(Save.Write(s)); foreach (var h in other.Houses.Skip(1)) { h.Credits += 500; h.Helium += 300; h.Influence += 200; foreach (var x in h.Moods) (x.Loyalty, x.Fear) = (100 - x.Loyalty, 50); foreach (var p in h.Circle) p.Loyalty = 100 - p.Loyalty; } foreach (var r in v.Regions) if (r.Troops == null) other.Regions[r.Id].Troops += 7;
            var w = new Engine(other).View(0); var a = Everything(v, m).ToList(); var b = Everything(w, m).ToList(); Must(a.SequenceEqual(b), "it has seen something: " + a.Except(b).Concat(b.Except(a)).FirstOrDefault());
        }, 4300); return true; });
        check("Wars and truces between others are told to everybody else, once each, and to nobody about themselves", () =>
        {
            for (int i = 0; i < 6; i++) { var e = Engine.NewMatch(Sim.Config((ulong)(4400 + i), 40, 5, Difficulty.Fair, MapSize.Core)); while (!e.S.Over) { foreach (var h in e.S.Houses.Where(h => h.Alive)) { var pacts = e.View(h.Seat).Pacts; Must(pacts.All(p => p.A < p.B && p.A != h.Seat && p.B != h.Seat && e.S.Houses[p.A].Relations[p.B] == p.Relation && p.Relation != Relation.Peace && (p.Relation != Relation.Truce || p.Ends == e.S.Houses[p.B].TruceEnds[p.A])), "a wrong pact"); Must(pacts.Select(p => (p.A, p.B)).Distinct().Count() == pacts.Count, "a pact twice"); Must(pacts.Count == e.S.Houses.Where(a => a.Alive && a.Seat != h.Seat).Sum(a => e.S.Houses.Count(b => b.Alive && b.Seat > a.Seat && b.Seat != h.Seat && a.Relations[b.Seat] != Relation.Peace)), "a pact is missing"); } e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), 1))]); } }
            return true;
        });
        check("There is a view on all decisions, it can be paid, and it is never a bomb", () =>
        {
            var held = new ConcurrentDictionary<string, bool>(); Many(12, (v, m, s) =>
            {
                if (v.Turn % 4 != 1 || Counsel.VoiceOf(v) != Voice.Full) return; int id = 900; foreach (var e in Events.All)
                {
                    var foe = v.Rivals.First(r => r.Alive); var two = v.Me.Circle.Where(p => p.GuestOf < 0).Take(2).ToList(); if (two.Count < 2) return; var d = new Decision { Id = id++, Key = e.Key, FromHouse = foe.Seat, Region = v.Mine.First().Id, Person = two[0].Id, Other = two[1].Id, Someone = two[1] }; var spent = new List<Order>(); foreach (var r in v.Mine.Take(2)) { var o = new Order(OrderKind.Recruit) { Region = r.Id, Amount = Balance.MostRecruits }; if (Checker.Problem(v, spent, o) == null) spent.Add(o); }
                    var left = Checker.Left(v, spent); if (Counsel.On(v, d, spent) is var (late, _) && late >= 0 && e.Options[late].Price is var due) Must(due.Credits <= left.Credits && due.Helium <= left.Helium && due.Influence <= left.Influence, "the orders have spent what it costs"); if (Counsel.On(v, d) is not var (n, text)) continue; held[e.Key] = true; Must(!text.Contains('{') && text.Length <= Counsel.LongestText, text);
                    if (n < 0) continue; Must(n < e.Options.Length, "no such option"); var p = e.Options[n].Price; Must(p.Credits <= v.Me.Credits && p.Helium <= v.Me.Helium && p.Influence <= v.Me.Influence, "it cannot be paid: " + text); Must(e.Key is not ("base" or "refuge") || n != 1, "a bomb");
                }
            }, 4500); var none = Events.All.Where(e => !held.ContainsKey(e.Key)).Select(e => e.Key).ToList(); return none.Count == 0 ? true : throw new Exception("never a word about " + string.Join(", ", none));
        });
        check("What the Politico remembers is saved, and a match without it starts with an empty memory", () =>
        {
            Many(8, (v, m, _) => { if (Counsel.Card(v, m, Counsel.Alerts(v, m, [])) is { } a) Counsel.Shown(v, m, a); if (v.Turn % 7 != 0) return; var back = CounselMemory.Read(m.Write()); Must(back.Write() == m.Write(), "it comes back changed"); Must(Everything(v, m).SequenceEqual(Everything(v, back)), "it speaks differently after loading"); }, 4600);
            foreach (var bad in new[] { null, "", "{}", "[]", "nonsense", "{\"Said\":null}", "{\"Heard\":{\"x\":1}}" }) { var m = CounselMemory.Read(bad); Must(m.Said.Count == 0 && m.Heard.Count + m.Told.Count == 0 && m.Spoke < 0, "not empty: " + bad); } return true;
        });
        check("A whole council on the largest map takes less than five milliseconds", () =>
        {
            var times = new List<double>(); Follow(4700, MapSize.System, 60, Lore.MaxHouses(MapSize.System), Difficulty.Fair, Player.Careful, (v, m) => { long t = System.Diagnostics.Stopwatch.GetTimestamp(); Counsel.Alerts(v, m, []); Counsel.Hold(v, m, []); times.Add(System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds); });
            double usual = times.Order().ElementAt(times.Count / 2); return usual < 5 ? true : throw new Exception($"{usual:0.0} ms");
        });
    }
}
