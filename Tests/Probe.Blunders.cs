using RedRising.Rules;

static partial class Probe
{
    /// <summary>What a person would laugh at, counted in whole matches in which all Houses think in the same way. The numbers are for 100 turns of one House.</summary>
    /// <param name="show">Prints up to so many examples of each kind.</param>
    public static void Blunders(string spec, string maps, int n, int threads, ulong from, int show)
    {
        var (name, think) = Thinker(spec); foreach (var (key, map, turns, houses) in Kinds(maps))
        {
            var count = new SortedDictionary<string, int>(); var shown = new Dictionary<string, int>(); int all = 0, length = 0, claims = 0, wins = 0;
            Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
            {
                var e = Even(from + (ulong)i, turns, houses, map); ulong seed = e.S.Config.Seed; var s = e.S; var moves = new List<Order>[houses]; var walked = new List<(int Turn, int Seat, int From, int To, int Amount)>(); var declared = new List<(int Turn, int Seat, int On)>(); var local = new List<(string, string)>(); var gambles = new List<(int Seat, int Region, int Amount, string More)>(); int mine = 0;
                while (!s.Over)
                {
                    for (int k = 0; k < houses; k++)
                    {
                        moves[k] = think(s, k, seed + (ulong)k * 31); var h = s.Houses[k]; if (!h.Alive) continue; mine++; var v = PlayerView.For(s, k); var o = moves[k]; var left = Checker.Left(v, o); bool last = s.Turn == turns, war = v.Rivals.Any(r => r.Alive && r.Relation == Relation.War);
                        void Note(string what, string more = "") => local.Add((what, $"{key} seed {seed} turn {s.Turn} {h.Id}: {more}"));
                        var hits = o.Where(x => x.Kind is OrderKind.March or OrderKind.IronRain && !v.IsMine(x.Region)).GroupBy(x => x.Region).ToList(); double Odds(IGrouping<int, Order> g) => Balance.Forecast(v, g.First(), g.Skip(1), h) ?? 1;
                        if (!last && left.Credits > 150) Note("over 150 credits unspent", $"{left.Credits:0} credits, {left.Command} commands, {left.Helium:0} helium"); if (!last && left.Credits > 150 && o.Any(x => x.Kind == OrderKind.Sell && x.Amount >= 20)) Note("sells 20 helium and leaves 150 credits");
                        if (!last && left.Command > 0) Note("commands unused"); if (!last && left.Command > 0 && left.Credits > 60) Note("commands and 60 credits unused", $"{left.Command} left, {left.Credits:0} credits, {left.Helium:0} helium, {left.Influence:0} influence"); if (war && v.Me.RainReady <= s.Turn && o.All(x => x.Kind is not (OrderKind.Fleet or OrderKind.IronRain))) Note("fleet idle in war");
                        foreach (var x in o.Where(x => x.Kind == OrderKind.March && v.IsMine(x.Region) && x.Amount >= 4)) { if (walked.FindLast(w => w.Seat == k && w.From == x.Region && w.To == x.From && s.Turn - w.Turn <= 2) is { Amount: > 0 } w) Note("4 legions march back within 2 turns", $"{x.Amount} from {x.From} to {x.Region}, came {w.Amount} on turn {w.Turn}"); walked.Add((s.Turn, k, x.From, x.Region, x.Amount)); }
                        foreach (var g in hits) { double p = Odds(g); if (p < .5 && !last) { Note("attack below 50%"); gambles.Add((k, g.Key, g.Sum(x => x.Amount), $"{100 * p:0}% on {g.Key} with {g.Sum(x => x.Amount)}{(g.Any(x => x.Kind == OrderKind.IronRain) ? " and the Rain" : "")} against {v.Regions[g.Key].Troops}")); } if (o.Any(x => x.Kind is OrderKind.Court && x.Region == g.Key)) Note("courts and attacks the same"); }
                        foreach (var x in o.Where(x => x.Kind == OrderKind.DeclareWar)) { if (hits.All(g => s.Regions[g.Key].Owner != x.House)) declared.Add((s.Turn, k, x.House)); } foreach (var w in declared.Where(w => w.Seat == k && s.Turn == w.Turn + 4).ToList()) { Note("war declared, no attack for 4 turns"); } declared.RemoveAll(w => w.Seat == k && (s.Turn >= w.Turn + 4 || hits.Any(g => s.Regions[g.Key].Owner == w.On)));
                        if (last && o.Any(x => x.Kind is OrderKind.Recruit or OrderKind.Build)) Note("builds on the last turn"); if (s.Turn >= turns - 2 && !last && o.Any(x => x.Kind == OrderKind.Build && x.Works != Works.Forts)) Note("builds on the last turns");
                        if (o.Any(x => x.Kind == OrderKind.PressClaim)) Note("claims");
                        // A rival who wins at the end of this turn.
                        foreach (var r in v.Rivals.Where(r => r.Alive && r.Claiming && r.ClaimTurns + 1 >= r.ClaimHold))
                        {
                            int spare = r.Regions - v.ClaimRegions; double best = 0, done = hits.Where(g => s.Regions[g.Key].Owner == r.Seat && (g.Key == v.Throne || spare <= 0)).Select(Odds).DefaultIfEmpty(0).Max();
                            foreach (var t in v.Regions.Where(t => t.Owner == r.Seat && (t.Id == v.Throne || spare <= 0) && t.Troops != null)) { double sum = v.Links(t.Id).Where(v.IsMine).Sum(l => (v.Regions[l].Troops ?? 1) - 1.0); best = Math.Max(best, Balance.WinChance(Math.Min(sum, h.Helium) * Balance.TroopQuality(h), Balance.DefensePower(t.Troops!.Value, t.Forts, Balance.KnownDefense(v, t)))); }
                            Note("a rival wins this turn"); if (best > .1) Note("  and could be stopped with 10%"); if (best > .1 && done < best - .25) Note("  but was not, or with much worse odds", $"{100 * done:0}% instead of {100 * best:0}%");
                        }
                        // Provinces that an enemy next door could simply walk into, while many legions stand where nobody is near.
                        int Stay(int r) => (s.Regions[r].Troops) - o.Where(x => x.Kind is OrderKind.March or OrderKind.IronRain && x.From == r).Sum(x => x.Amount) + o.Where(x => x.Kind == OrderKind.March && x.Region == r).Sum(x => x.Amount); bool Near(int r) => v.Links(r).Any(l => v.Rival(v.Regions[l].Owner) is { Relation: Relation.War });
                        int open = v.Mine.Count(r => Stay(r.Id) <= 1 && v.Links(r.Id).Any(l => v.Rival(v.Regions[l].Owner) is { Relation: Relation.War } && v.Regions[l].Troops > 6)), idle = v.Mine.Where(r => !Near(r.Id)).Sum(r => Math.Max(0, Stay(r.Id) - 4)); if (!last && open > 0 && idle >= 10) Note("empty border and 10 idle legions inland", $"{open} open, {idle} idle");
                        foreach (var x in o.Where(x => x.Kind == OrderKind.March && v.IsMine(x.Region))) if (o.Any(y => y.Kind == OrderKind.March && y.From == x.Region && y.Region == x.From)) Note("two hosts change places");
                    }
                    var before = s.Houses.Select(h => h.Claiming).ToArray(); e.Resolve(moves); for (int k = 0; k < houses; k++) if ((before[k] || moves[k].Any(x => x.Kind == OrderKind.PressClaim)) && !s.Houses[k].Claiming && !(s.Over && s.Winner == k)) local.Add(("claims that fell", $"{key} seed {seed} turn {s.Turn}: {s.Houses[k].Id}"));
                    foreach (var (k, at, amount, more) in gambles) { bool won = s.Regions[at].Owner == k; local.Add((won ? "  and it was won" : amount > 3 ? "  and more than 3 legions were lost for nothing" : "  and up to 3 legions were lost for nothing", $"{key} seed {seed} turn {s.Turn} {s.Houses[k].Id}: {more}")); } gambles.Clear();
                }
                lock (count) { all += mine; length += s.Turn; if (s.Outcome.ToString() == "Claim") wins++; foreach (var (what, more) in local) { count[what] = count.GetValueOrDefault(what) + 1; if (what == "claims") claims++; if (shown.GetValueOrDefault(what) < show && more.Split(": ")[1] != "") { shown[what] = shown.GetValueOrDefault(what) + 1; Console.WriteLine($"   {what}: {more}"); } } }
            });
            Console.WriteLine($"{key} all [{name}], {n} matches, {(double)length / n:0} turns, {100.0 * wins / n:0}% won by claim: " + string.Join(", ", count.OrderByDescending(x => x.Value).Select(x => $"{x.Key.Trim()} {100.0 * x.Value / all:0.0}")));
        }
    }
}
