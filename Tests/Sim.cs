using System.Diagnostics;
using RedRising.Rules;

/// <summary>Lets the computer play itself many times and reports how balanced the game is.</summary>
static class Sim
{
    public static readonly ParallelOptions Threads = new() { MaxDegreeOfParallelism = 2 };

    public static MatchConfig Config(ulong seed, int turns = 40, int houses = 2, Difficulty d = Difficulty.Fair, MapSize map = MapSize.Mars, bool home = false)
    {
        var ids = Enum.GetValues<HouseId>().ToList(); new Rng(seed * 31 + 7).Shuffle(ids);
        return new MatchConfig { Seed = seed, Turns = turns, Difficulty = d, Map = map, HomeStarts = home, Seats = ids.Take(houses).Select(i => new Seat(i, false)).ToList() };
    }
    public static List<IReadOnlyList<Order>> AllAi(Engine e) => e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), e.S.Config.Seed)).ToList();
    public static Engine Play(MatchConfig c, Action<Engine>? each = null) { var e = Engine.NewMatch(c); while (!e.S.Over) { e.Resolve(AllAi(e)); each?.Invoke(e); } return e; }

    /// <summary>The turn counts and House counts that each map is meant for.</summary>
    public static IEnumerable<(MapSize Map, int Turns, int Houses)> Standard(MapSize? only = null)
    {
        foreach (var (map, lengths) in new[] { (MapSize.Mars, new[] { 20, 40, 80 }), (MapSize.Luna, [40, 80]), (MapSize.Core, [60, 100]), (MapSize.System, [80, 150]) })
            if (only == null || only == map) foreach (int t in lengths) for (int h = 2; h <= Lore.MaxHouses(map); h++) yield return (map, t, h);
    }

    public sealed class Match
    {
        public required GameState S; public int[] Start = []; public int HalfLeader = -1; public bool WorldHeld, RebelsHeld; public int Changes, Wars, Crossings, Rains, Throne, Uprisings, Claims, Collapsed, NeutralHalf, Fallen;
        public double CommandsUsed, CommandsHad; public Dictionary<OrderKind, int> Kinds = []; public int[] LandHalf = []; public int ThroneTurns; public Dictionary<string, int> Blocks = [], Seen = [];
    }
    public static Match Run(MatchConfig c)
    {
        var e = Engine.NewMatch(c); var s = e.S; int n = s.Houses.Count;
        var m = new Match { S = s, Start = s.Houses.Select(h => s.Regions.First(r => r.Owner == h.Seat).Id).ToArray() };
        var owners = s.Regions.Select(r => r.Owner).ToArray(); int throne = Lore.Throne(owners.Length);
        while (!s.Over)
        {
            var all = AllAi(e);
            if (s.Regions[throne].Owner is >= 0 and var king && !s.Houses[king].Claiming)
            {
                // What keeps the House on the throne from claiming the seat this turn.
                var v = e.View(king); m.ThroneTurns++;
                string why = Checker.ClaimProblem(v) is { } p ? p.Contains("provinces") ? "land" : p.Contains("standing") ? "standing" : "Golds" : all[king].Any(o => o.Kind == OrderKind.PressClaim) ? "claims" : v.Turn + v.ClaimHold > v.Turns ? "too late" : v.Me.Influence < Balance.PriceOf(v.Me, new Order(OrderKind.PressClaim)).Influence ? "influence" : "caution";
                m.Blocks[why] = m.Blocks.GetValueOrDefault(why) + 1;
            }
            foreach (var h in s.Houses.Where(h => h.Alive))
            {
                m.CommandsHad += Balance.Commands(h, s.Regions[throne].Owner == h.Seat, s.Regions.Count(r => r.Owner == h.Seat));
                foreach (var o in all[h.Seat])
                {
                    m.CommandsUsed += Balance.PriceOf(h, o).Command; m.Kinds[o.Kind] = m.Kinds.GetValueOrDefault(o.Kind) + 1;
                    if (o.Kind is OrderKind.March or OrderKind.IronRain && Lore.Crosses(o.From, o.Region)) m.Crossings++;
                }
            }
            e.Resolve(all);
            foreach (var r in s.Regions) if (r.Owner != owners[r.Id]) { if (owners[r.Id] != Region.Minor) m.Changes++; if (r.Id == throne) m.Throne++; owners[r.Id] = r.Owner; }
            m.RebelsHeld |= owners.Contains(Region.Rebels); m.WorldHeld |= s.Houses.Any(h => h.Worlds.Count > 0);
            void Note(string what) => m.Seen[what] = m.Seen.GetValueOrDefault(what) + 1;
            foreach (var x in s.Happenings) foreach (string what in Seen(x)) Note(what);
            foreach (var h in s.Houses) if (h.News.Any(n => n.Turn == s.Turn - 1 && n.Text.StartsWith("Terms were agreed"))) Note("base bargained");
            if (s.Turn == Math.Round(s.Config.Turns * .5)) Note("half: rumor " + (s.Base < 0 ? "none" : $"{s.Rumor}"));
            foreach (var h in s.Houses.Where(h => h.Alive)) { m.Seen["war bands (turns)"] = m.Seen.GetValueOrDefault("war bands (turns)") + h.Obsidians; if (h.Cruel.Count > 0) Note("cruel mines (turns)"); }
            if (s.Over) Note("hidden city " + (s.Base < 0 ? "gone" : $"{s.Rumor}")); if (s.Outcome == Outcome.Claim && s.Scepter == s.Winner) Note("won with the Scepter");
            foreach (var x in s.Happenings)
                if (x.Kind == HappeningKind.WarDeclared) m.Wars++; else if (x.Kind == HappeningKind.IronRain) m.Rains++; else if (x.Kind == HappeningKind.Uprising && x.Success) m.Uprisings++;
                else if (x.Kind == HappeningKind.Claimed) { if (x.Success) m.Claims++; else m.Collapsed++; } else if (x.Kind == HappeningKind.Fallen) m.Fallen++;
            if (s.Turn == c.Turns / 2 + 1 || s.Over && m.HalfLeader < 0)
            {
                m.HalfLeader = s.Houses.MaxBy(h => Engine.Score(s, h))!.Seat; m.NeutralHalf = owners.Count(o => o == Region.Minor);
                m.LandHalf = s.Houses.Select(h => owners.Count(o => o == h.Seat)).ToArray();
            }
        }
        return m;
    }

    /// <summary>What the table counts under "seen": everything new and rare gets a name of its own.</summary>
    static IEnumerable<string> Seen(Happening x)
    {
        string vain = x.Success ? "" : " in vain", first = x.Detail.Split(' ')[0];
        if (x.Kind == HappeningKind.WarDeclared && x.Text.Contains("breaks its word")) yield return "truce broken";
        if (x.Kind == HappeningKind.Fleet && x.Detail != "") yield return $"{first}{(x.Success ? x.Detail.EndsWith(" ship") ? ", ship taken" : "" : " failed")}";
        if (x.Kind switch
        {
            HappeningKind.Uprising => $"{x.Mood.ToString().ToLowerInvariant()}{(x.Success ? "" : " beaten")}",
            HappeningKind.Fleet => !x.Success ? "fleet beaten back" : x.Defender >= 0 ? "fleet driven off" : "fleet moved",
            HappeningKind.Duel => first == "" ? "duel refused" : x.Detail.EndsWith("death") ? "duel to the death" : x.Detail.EndsWith("mercy") ? "duel with mercy" : "duel to a yield",
            HappeningKind.Base => "base: " + x.Detail, HappeningKind.Hostage => "guest " + x.Detail, HappeningKind.Mines => "mine scandal", HappeningKind.Oath => "lancer sworn",
            HappeningKind.Truth => x.Success ? "truth told" : "truth laughed at",
            HappeningKind.Triumph or HappeningKind.Praetorians or HappeningKind.Screens => $"{x.Kind.ToString().ToLowerInvariant()} {x.Detail}".Trim() + vain,
            HappeningKind.Docks => x.Detail != "" ? "docks " + x.Detail : x.Success ? null : "docks shut by war",
            HappeningKind.Joined when x.Region == Lore.Citadel => "Scepter given", _ => null,
        } is { } what) yield return what;
    }

    /// <summary>One line per map, length, House count and kind of start. This is the table to look at after changing a number.</summary>
    public static void Table(int n, MapSize? only, int turns, int houses, bool? home, Difficulty d, bool quick = false)
    {
        if (!quick) Console.WriteLine($"{n} matches a row, {d}. Endings, half-time leader and the rest in %. Houses and starts: 100 = fair share of the matches a House won.");
        if (!quick) Console.WriteLine("map    turns H start | claim limit conq rise | len half-leader | neutral half/end | rebels world | throne hands wars claims fail rains cross upris cmd | Aug Bel Jul Lun Tel Raa | starts");
        // Averages over every length and House count of a map, which are far less noisy than one line.
        var sums = new SortedDictionary<(MapSize, bool), (Dictionary<HouseId, (double W, double E)> Houses, Dictionary<int, (double W, double E)> Places)>();
        foreach (var (map, t, h) in Standard(only))
        {
            if (turns > 0 && t != turns || houses > 0 && h != houses) continue;
            foreach (bool at in new[] { false, true })
            {
                if (home != null && home != at) continue;
                var all = new Match[n]; Parallel.For(0, n, Threads, i => all[i] = Run(Config((ulong)(i + 1), t, h, d, map, at)));
                double Avg(Func<Match, double> f) => all.Average(f); double Share(Func<Match, bool> f) => Pct(all.Count(f), n);
                double won = all.Count(m => m.S.Winner >= 0), fair = Math.Max(1e-9, won / n / h);
                string end(Outcome o) => $"{Share(m => m.S.Outcome == o),4:0}";
                var starts = all.SelectMany(m => m.Start.Select((p, seat) => (p, Won: m.S.Winner == seat))).GroupBy(x => x.p).OrderBy(g => g.Key);
                if (!sums.TryGetValue((map, at), out var sum)) sums[(map, at)] = sum = ([], []);
                foreach (var m in all) foreach (var x in m.S.Houses)
                {
                    double w = m.S.Winner == x.Seat ? 1 : 0; var a = sum.Houses.GetValueOrDefault(x.Id); sum.Houses[x.Id] = (a.W + w, a.E + fair);
                    var b = sum.Places.GetValueOrDefault(m.Start[x.Seat]); sum.Places[m.Start[x.Seat]] = (b.W + w, b.E + fair);
                }
                if (quick) { Console.WriteLine($"{map,-6} {t,5} {h} {(at ? "home  " : "random")}" + string.Concat(Ids.Select(id => { var games = all.Where(m => m.S.Houses.Any(x => x.Id == id)).ToList(); return $" {id.ToString()[..3]} {100.0 * games.Count(m => m.S.Winner >= 0 && m.S.Houses[m.S.Winner].Id == id) / Math.Max(1, games.Count) / fair,3:0}"; })) + "  land" + string.Concat(Ids.Select(id => $" {all.SelectMany(m => m.S.Houses.Where(x => x.Id == id && m.LandHalf.Length > 0).Select(x => m.LandHalf[x.Seat])).DefaultIfEmpty(0).Average(),4:0.0}")) + "  claims " + end(Outcome.Claim) + "  hands " + $"{Avg(m => m.Changes):0}"); continue; }
                Console.WriteLine($"{map,-6} {t,5} {h} {(at ? "home " : "random")}|{end(Outcome.Claim)}  {end(Outcome.Standing)}  {end(Outcome.Conquest)} {end(Outcome.Rising)} | {Avg(m => m.S.Turn),3:0} {Pct(all.Count(m => m.S.Winner >= 0 && m.S.Winner == m.HalfLeader), won),10:0} | {Avg(m => m.NeutralHalf),7:0.0} {Avg(m => m.S.Regions.Count(r => r.Owner == Region.Minor)),6:0.0}   | {Share(m => m.RebelsHeld),5:0} {Share(m => m.WorldHeld),5:0} |"
                    + $" {Avg(m => m.Throne),5:0.0} {Avg(m => m.Changes),5:0.0} {Avg(m => m.Wars),4:0.0} {Avg(m => m.Claims),5:0.0} {Avg(m => m.Collapsed),5:0.0} {Avg(m => m.Rains),5:0.0} {Avg(m => m.Crossings),5:0.0} {Avg(m => m.Uprisings),5:0.0} {Pct(all.Sum(m => m.CommandsUsed), all.Sum(m => m.CommandsHad)),4:0} |"
                    + string.Concat(Ids.Select(id => { var games = all.Where(m => m.S.Houses.Any(x => x.Id == id)).ToList(); return $" {(games.Count == 0 ? 0 : 100.0 * games.Count(m => m.S.Winner >= 0 && m.S.Houses[m.S.Winner].Id == id) / games.Count / fair),3:0}"; }))
                    + " | " + string.Join(" ", starts.Select(g => $"{g.Key}:{100.0 * g.Count(x => x.Won) / g.Count() / fair:0}")));
            }
        }
        Console.WriteLine("\nAll lengths and House counts together");
        foreach (var ((map, at), sum) in sums)
            Console.WriteLine($"{map,-6} {(at ? "home  " : "random")} | " + string.Join("  ", sum.Houses.OrderBy(x => x.Key).Select(x => $"{x.Key} {100 * x.Value.W / x.Value.E:0}")) + " | " + string.Join("  ", sum.Places.OrderBy(x => x.Key).Select(x => $"{Lore.Regions[x.Key].Name} {100 * x.Value.W / x.Value.E:0}")));
    }

    static readonly HouseId[] Ids = Enum.GetValues<HouseId>();
    static double Pct(double a, double b) => b == 0 ? 0 : 100 * a / b;

    public static void Report(int n, MapSize? only, int turns, int houses, bool? home, Difficulty d, bool wide)
    {
        foreach (var (map, t, h) in Standard(only))
        {
            if (turns > 0 && t != turns || houses > 0 && h != houses) continue;
            foreach (bool at in new[] { false, true }) if (home == null || home == at) Report(n, map, t, h, at, d, wide);
        }
    }

    public static void Report(int n, MapSize map, int turns, int houses, bool home, Difficulty d, bool wide)
    {
        var watch = Stopwatch.StartNew(); var all = new Match[n];
        Parallel.For(0, n, Threads, i => all[i] = Run(Config((ulong)(i + 1), turns, houses, d, map, home)));
        double Avg(Func<Match, double> f) => all.Average(f); double Share(Func<Match, bool> f) => Pct(all.Count(f), n);
        double won = all.Count(m => m.S.Winner >= 0), fair = won / n / houses;
        Console.WriteLine($"\n{map} {turns} turns, {houses} Houses, {(home ? "home" : "random")} starts, {d}  ({n} matches, {watch.Elapsed.TotalSeconds:0.0}s)");
        Console.WriteLine($"  end: claim {Share(m => m.S.Outcome == Outcome.Claim):0}%  limit {Share(m => m.S.Outcome == Outcome.Standing):0}%  conquest {Share(m => m.S.Outcome == Outcome.Conquest):0}%  rising {Share(m => m.S.Outcome == Outcome.Rising):0}%   turns {Avg(m => m.S.Turn):0}   half leader wins {Pct(all.Count(m => m.S.Winner >= 0 && m.S.Winner == m.HalfLeader), won):0}%   neutral at half {Avg(m => m.NeutralHalf):0.0}, at end {Avg(m => m.S.Regions.Count(r => r.Owner == Region.Minor)):0.0}");
        Console.WriteLine($"  per match: changed hands {Avg(m => m.Changes):0.0}  wars {Avg(m => m.Wars):0.0}  throne {Avg(m => m.Throne):0.0}  claims {Avg(m => m.Claims):0.0} ({Avg(m => m.Collapsed):0.0} fail)  uprisings {Avg(m => m.Uprisings):0.0}  rains {Avg(m => m.Rains):0.0}  crossings {Avg(m => m.Crossings):0.0}  fallen {Avg(m => m.Fallen):0.0}   rebels held land {Share(m => m.RebelsHeld):0}%  whole world {Share(m => m.WorldHeld):0}%  commands used {Pct(all.Sum(m => m.CommandsUsed), all.Sum(m => m.CommandsHad)):0}%");
        // 100 is a fair share of the matches that a House won at all.
        Console.WriteLine("  House (100 = fair): " + string.Join("  ", Ids.Select(id =>
        {
            var games = all.Where(m => m.S.Houses.Any(x => x.Id == id)).ToList(); int w = games.Count(m => m.S.Winner >= 0 && m.S.Houses[m.S.Winner].Id == id);
            return $"{id} {(games.Count == 0 ? 0 : 100.0 * w / games.Count / fair):0}";
        })));
        var starts = all.SelectMany(m => m.Start.Select((p, seat) => (p, Won: m.S.Winner == seat))).GroupBy(x => x.p).OrderBy(g => g.Key);
        Console.WriteLine("  start (100 = fair): " + string.Join("  ", starts.Select(g => $"{Lore.Regions[g.Key].Name} {100.0 * g.Count(x => x.Won) / g.Count() / fair:0}")));
        if (wide)
        {
            var kinds = all.SelectMany(m => m.Kinds).GroupBy(k => k.Key).ToDictionary(g => g.Key, g => g.Sum(x => x.Value));
            double seats = all.Sum(m => (double)m.S.Turn * houses);
            Console.WriteLine("  orders per House and turn: " + string.Join(", ", kinds.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / seats:0.00}")));
            Console.WriteLine($"  land of the best House at half time {Avg(m => m.LandHalf.Max()):0.0}, worst {Avg(m => m.LandHalf.Min()):0.0}, at the end best {Avg(m => m.S.Houses.Max(h => m.S.Regions.Count(r => r.Owner == h.Seat))):0.0}; standing {Avg(m => m.S.Houses.Average(h => h.Standing)):0}, credits {Avg(m => m.S.Houses.Average(h => h.Credits)):0}, helium {Avg(m => m.S.Houses.Average(h => h.Helium)):0}, influence {Avg(m => m.S.Houses.Average(h => h.Influence)):0}, legions {Avg(m => m.S.Regions.Where(r => r.Owner >= 0).Sum(r => r.Troops) / (double)Math.Max(1, m.S.Houses.Count(h => h.Alive))):0}");
            Console.WriteLine("  mean loyalty at the end: " + string.Join(", ", Enum.GetValues<Color>().Select(c => $"{c} {Avg(m => m.S.Houses.Where(h => h.Alive).Select(h => h.Mood(c).Loyalty).DefaultIfEmpty(0).Average()):0}")) + $"; the Rising in their provinces {Avg(m => m.S.Regions.Where(r => r.Owner >= 0).Select(r => r.Rising).DefaultIfEmpty(0).Average()):0}");
            Console.WriteLine("  land at half time by start: " + string.Join("  ", all.SelectMany(m => m.Start.Select((p, seat) => (p, Land: m.LandHalf[seat]))).GroupBy(x => x.p).OrderBy(g => g.Key).Select(g => $"{Lore.Regions[g.Key].Name} {g.Average(x => x.Land):0.0}")));
            Console.WriteLine($"  the throne is held without a claim for {Avg(m => m.ThroneTurns):0.0} turns, because of: " + string.Join(", ", all.SelectMany(m => m.Blocks).GroupBy(b => b.Key).OrderByDescending(g => g.Sum(x => x.Value)).Select(g => $"{g.Key} {g.Sum(x => x.Value) / (double)n:0.0}")));
            Console.WriteLine("  seen per match: " + string.Join(", ", all.SelectMany(m => m.Seen).GroupBy(b => b.Key).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Sum(x => x.Value) / (double)n:0.0}")));
            Console.WriteLine("  mean hold at the end: " + string.Join(", ", Enum.GetValues<Color>().Select(c => $"{c} {Avg(m => m.S.Houses.Where(h => h.Alive).Select(h => h.Mood(c).Hold).DefaultIfEmpty(0).Average()):0}")));
        }
    }

    /// <summary>One House plays with a different skill than the others. Everyone earns the same, so only the choices differ.</summary>
    public static void Skill(int n, MapSize map, int turns, int houses)
    {
        foreach (var (one, rest) in new[] { (Difficulty.Harsh, Difficulty.Gentle), (Difficulty.Harsh, Difficulty.Fair), (Difficulty.Fair, Difficulty.Gentle), (Difficulty.Gentle, Difficulty.Fair) })
        {
            int wins = 0;
            Parallel.For(0, n, Threads, i =>
            {
                var c = Config((ulong)(9000 + i), turns, houses, Difficulty.Fair, map); c.Seats = c.Seats.Select(x => x with { Human = true }).ToList();
                var e = Engine.NewMatch(c);
                while (!e.S.Over) e.Resolve(e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), c.Seed, h.Seat == 0 ? one : rest)).ToList());
                if (e.S.Winner == 0) Interlocked.Increment(ref wins);
            });
            Console.WriteLine($"  {map} {turns} turns, one {one} against {houses - 1} {rest}: wins {Pct(wins, n):0}% (an equal would win {100 / houses}%)");
        }
    }

    /// <summary>How a House fares if it plays normally but ignores its people.</summary>
    public static (double Wins, double Rebels, double Lost) Neglect(int n, MapSize map, int turns, int houses, bool everyone = false)
    {
        OrderKind[] care = [OrderKind.Favor, OrderKind.Intimidate, OrderKind.SetQuota, OrderKind.Relief, OrderKind.Crackdown, OrderKind.Informants];
        int wins = 0, rebel = 0, lost = 0;
        Parallel.For(0, n, Threads, i =>
        {
            var e = Engine.NewMatch(Config((ulong)(5000 + i), turns, houses, Difficulty.Fair, map)); bool seen = false;
            while (!e.S.Over)
            {
                var o = AllAi(e); for (int k = 0; k < (everyone ? houses : 1); k++) o[k] = o[k].Where(x => !care.Contains(x.Kind)).ToList();
                e.Resolve(o); seen |= e.S.Happenings.Any(x => x.Kind == HappeningKind.Uprising && x.Success && x.Defender == 0);
            }
            if (e.S.Winner == 0) Interlocked.Increment(ref wins); if (seen) Interlocked.Increment(ref rebel); if (e.S.Outcome == Outcome.Rising) Interlocked.Increment(ref lost);
        });
        return (Pct(wins, n), Pct(rebel, n), Pct(lost, n));
    }

    /// <summary>Who holds each province as the match goes on, for matches where a House starts at each place. Useful for judging the map.</summary>
    public static void Map(int n, MapSize map, int turns, int houses, bool home)
    {
        int count = Lore.Count(map); var marks = new[] { turns / 8, turns / 4, turns / 2, turns * 3 / 4 }; var tally = new System.Collections.Concurrent.ConcurrentDictionary<(int Mark, int Region, int Start), int>(); var games = new System.Collections.Concurrent.ConcurrentDictionary<(int Mark, int Start), int>();
        Parallel.For(0, n, Threads, i =>
        {
            var e = Engine.NewMatch(Config((ulong)(i + 1), turns, houses, Difficulty.Fair, map, home)); var start = e.S.Houses.Select(h => e.S.Regions.First(r => r.Owner == h.Seat).Id).ToArray();
            while (!e.S.Over)
            {
                if (marks.Contains(e.S.Turn)) { foreach (int p in start) games.AddOrUpdate((e.S.Turn, p), 1, (_, x) => x + 1); foreach (var r in e.S.Regions) tally.AddOrUpdate((e.S.Turn, r.Id, r.Owner < 0 ? r.Owner : start[r.Owner]), 1, (_, x) => x + 1); }
                e.Resolve(AllAi(e));
            }
        });
        var places = games.Keys.Select(k => k.Start).Distinct().Order().ToList();
        foreach (int m in marks)
        {
            Console.WriteLine($"\nturn {m}: holder of each province in % of the matches with that start (column = lowest province of the start)\n{"",-22}" + string.Concat(places.Select(p => $"{p,5}")) + "  minor rebel");
            for (int r = 0; r < count; r++) Console.WriteLine($"{r,2} {Lore.Regions[r].Name,-19}" + string.Concat(places.Select(p => $"{Pct(tally.GetValueOrDefault((m, r, p)), games.GetValueOrDefault((m, p))),5:0}")) + $"{Pct(tally.GetValueOrDefault((m, r, Region.Minor)), n),7:0}{Pct(tally.GetValueOrDefault((m, r, Region.Rebels)), n),6:0}");
        }
    }

    /// <summary>Slowest and average time of one decision, on the largest map.</summary>
    public static (double Mean, double Worst) Speed(int turns = 80)
    {
        var e = Engine.NewMatch(Config(3, turns, 6, Difficulty.Harsh, MapSize.System)); var times = new List<double>();
        while (!e.S.Over)
        {
            var all = new List<IReadOnlyList<Order>>();
            foreach (var h in e.S.Houses) { var v = e.View(h.Seat); long t = Stopwatch.GetTimestamp(); all.Add(Ai.Decide(v, 3)); if (e.S.Turn > 5) times.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds); }
            e.Resolve(all);
        }
        times.Sort(); return (times.Average(), times[(int)(times.Count * .99)]);
    }
}
