using System.Globalization;
using System.Reflection;
using RedRising.Rules;

static partial class Probe
{
    static void Persons(Func<string, string, string> say, Func<string, int, int> num, int threads)
    {
        // "self" gives one House another character for this run, such as self=Lune:Court=1.6,Duel=.3
        if (say("self", "") is { Length: > 0 } other)
        {
            var all = (Character[])typeof(Character).GetField("all", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!; ref var face = ref all[(int)Enum.Parse<HouseId>(other.Split(':')[0], true)]; face = face with { };
            foreach (var part in other.Split(':')[1].Split(',')) typeof(Character).GetProperty(part.Split('=')[0])!.SetValue(face, double.Parse(part.Split('=')[1], CultureInfo.InvariantCulture));
        }
        HouseId? House(string name) => say(name, "") is { Length: > 0 } x ? Enum.Parse<HouseId>(x, true) : null;
        var level = Level.Of(Enum.Parse<Difficulty>(say("level", "Stern"), true)); if (level.Deep is { } deep) level = level with { Deep = deep with { Rollouts = num("rollouts", deep.Rollouts) } }; var claims = num("guard", 0) is > 0 and var g ? Leaning.Keen with { Guard = g, Claim = .9 } : null;
        var bare = level with { Quick = level.Quick with { Faceless = true }, Deep = level.Deep is { } d ? d with { Leanings = [.. d.Leanings.Select(l => l with { Faceless = true })] } : null }; var without = House("without");
        Func<PlayerView, ulong, List<Order>>? person = say("who", "") is { Length: > 0 } who ? (v, seed) => Players.Decide(Enum.Parse<Player>(who, true), v, seed) : claims != null ? (v, seed) => Ai.Decide(v, seed, Difficulty.Harsh, claims) : null;
        Persons(level.Name, (v, seed) => Rivals.Decide(v, seed, v.Me.Id == without ? bare : level), person, level.Difficulty, say("maps", "m4"), num("n", 200), threads, num("from", 300000), num("orders", 0) > 0, House("house"));
    }

    /// <summary>
    /// How the six Houses play and how they deal with each other: what each of them orders, which wars and truces make sense, and whether a person in seat 0 is treated like everybody else.
    /// The person is a pretended one, or nobody. Every number is counted from what really happened in the matches.
    /// </summary>
    static void Persons(string name, Func<PlayerView, ulong, List<Order>> think, Func<PlayerView, ulong, List<Order>>? person, Difficulty level, string maps, int n, int threads, int from, bool orders, HouseId? seat0 = null)
    {
        foreach (var (key, map, turns, houses) in new[] { ("m3", MapSize.Mars, 40, 3), ("m4", MapSize.Mars, 40, 4), ("c5", MapSize.Core, 60, 5), ("s6", MapSize.System, 80, 6) }) if (maps.Split(',').Contains(key))
        {
            var kinds = new double[6, 64]; var alive = new double[6]; var won = new double[6]; var played = new double[6]; var gate = new Lock(); var x = new Dictionary<string, double>(); void Add(string what, double by = 1) => x[what] = x.GetValueOrDefault(what) + by;
            Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
            {
                var c = Sim.Config((ulong)(from + i), turns, houses, level, map); if (seat0 is { } own) { c.Seats.RemoveAll(s => s.House == own); c.Seats.Insert(0, new(own, false)); while (c.Seats.Count > houses) c.Seats.RemoveAt(c.Seats.Count - 1); }
                if (person != null) c.Seats[0] = c.Seats[0] with { Human = true }; var e = Engine.NewMatch(c); var s = e.S; var war = new int[houses, houses]; var signed = new int[houses, houses]; var asked = new int[houses, houses]; var first = new int[houses, houses]; int league = -1;
                while (!s.Over)
                {
                    var all = new List<Order>[houses]; for (int k = 0; k < houses; k++) all[k] = k == 0 && person != null ? person(e.View(0), c.Seed) : think(e.View(k), c.Seed);
                    lock (gate)
                    {
                        int claimant = s.Houses.FindIndex(h => h.Claiming), living = s.Houses.Count(h => h.Alive), most = s.Houses.Max(h => s.Regions.Count(r => r.Owner == h.Seat));
                        foreach (var h in s.Houses.Where(h => h.Alive))
                        {
                            int a = h.Seat; if (person == null || a > 0) { alive[(int)h.Id]++; foreach (var o in all[a]) { kinds[(int)h.Id, (int)o.Kind]++; if (o.Works == Works.Forts && o.Kind == OrderKind.Build) kinds[(int)h.Id, 63]++; } }
                            foreach (var o in all[a].Where(o => o.Kind is OrderKind.OfferTruce or OrderKind.Hostage && (person == null || a > 0)))
                            {
                                Add("offers"); if (asked[a, o.House] > 0 && s.Turn - asked[a, o.House] <= 2) Add("offers within 2 turns of the last one to the same House"); asked[a, o.House] = s.Turn; if (first[a, o.House] > 0 && s.Turn - first[a, o.House] <= 3 && claimant < 0) Add("offers within 3 turns of declaring that war");
                            }
                        }
                        if (person != null && s.Houses[0].Alive)
                        {
                            // How often each House is attacked, for each of its provinces that has a rival next door.
                            for (int b = 0; b < houses; b++) if (s.Houses[b].Alive)
                            {
                                int edge = s.Regions.Count(r => r.Owner == b && s.Links(r.Id).Any(l => s.Regions[l].Owner is >= 0 and var o && o != b)); var by = Enumerable.Range(1, houses - 1).Where(a => a != b && all[a].Any(o => o.Kind is OrderKind.March or OrderKind.IronRain && s.Regions[o.Region].Owner == b)).ToList(); bool claims = s.Houses[b].Claiming; string who = b == 0 ? "person" : "others", when = claims ? " while claiming" : "";
                                double rivals = Enumerable.Range(1, houses - 1).Count(a => a != b && s.Houses[a].Alive); if (rivals == 0 || edge == 0) continue; Add($"{who} edge{when}", edge * rivals); Add($"{who} attacks{when}", by.Count); Add($"{who} turns{when}", rivals); if (by.Count == rivals && rivals > 1) Add($"{who} all at once{when}", rivals);
                            }
                        }
                    }
                    var before = s.Houses.Select(h => h.Relations.ToArray()).ToArray(); bool claim = s.Houses.Any(h => h.Claiming); e.Resolve(all);
                    lock (gate)
                    {
                        if (s.League >= 0) { Add("turns under a league"); if (person != null) Add(s.League == 0 ? "turns under a league against the person" : "turns under a league against others"); } if (s.League != league && s.League >= 0) Add("leagues"); if (s.League >= 0 && s.Over) Add(s.Winner == s.League ? "matches won by the target of a league" : "matches lost by the target of a league at the end"); league = s.League;
                        foreach (var h in s.Happenings)
                        {
                            var (a, b) = (h.Attacker, h.Defender);
                            if (h.Kind == HappeningKind.WarDeclared)
                            {
                                bool free = person == null || a > 0; if (free) { Add("wars"); Add(claim ? "wars during a claim" : "wars without a claim"); if (person != null && !claim) Add(b == 0 ? "wars on the person" : "wars on others", b == 0 ? 1 : 1.0 / Math.Max(1, houses - 2)); }
                                if (before[a][b] == Relation.Truce) { Add($"truces broken by {s.Houses[a].Id}"); Add("truces broken"); } if (free && signed[a, b] > 0 && s.Turn - signed[a, b] <= 3) { Add("wars within 3 turns of a truce's end"); Add($"wars within 3 turns of a truce's end, {(before[a][b] == Relation.Truce ? "broken" : s.Turn < signed[a, b] ? "ended by a claim" : "ran out")}: over {s.Houses[a].Feuds[b].Over}"); } war[a, b] = war[b, a] = s.Turn; first[a, b] = s.Turn; first[b, a] = 0;
                            }
                            if (h.Kind == HappeningKind.Truce || h.Kind == HappeningKind.Hostage && h.Detail == "sent")
                            {
                                Add("truces"); if (h.Kind == HappeningKind.Hostage) Add("truces with a guest"); if (war[a, b] > 0 && s.Turn - war[a, b] <= 3 && !claim) Add("truces within 3 turns of that war's beginning"); if (s.Houses[a].Alive) signed[a, b] = signed[b, a] = s.Houses[a].TruceEnds[b];
                                int need = Balance.ClaimRegions(c); foreach (int z in new[] { a, b }) if (s.Regions[Lore.Throne(s.Regions.Count)].Owner == z && s.Regions.Count(r => r.Owner == z) >= need && s.Turn + Balance.ClaimHold(c) <= turns) Add("truces with somebody who could claim at once");
                            }
                            if (h.Kind == HappeningKind.Claimed && h.Success) Add(person != null && a == 0 ? "claims of the person" : "claims"); if (h.Kind == HappeningKind.Claimed && !h.Success) Add(person != null && a == 0 ? "claims of the person that fell" : "claims that fell");
                        }
                    }
                }
                lock (gate) { foreach (var h in s.Houses) if (person == null || h.Seat > 0) { played[(int)h.Id]++; if (s.Winner == h.Seat) won[(int)h.Id]++; } if (person != null && s.Winner == 0) Add("person won"); if (person != null && !s.Houses[0].Alive) Add("person fell"); Add("length", s.Turn); }
            });
            Console.WriteLine($"\n{name} {key} {n} matches, each number for one match"); foreach (var (what, sum) in x.Where(q => !q.Key.StartsWith("person ") && !q.Key.StartsWith("others ")).OrderBy(q => q.Key)) Console.WriteLine($"  {what,-62} {sum / n,7:0.00}"); double X(string k) => x.GetValueOrDefault(k);
            if (person != null) foreach (var when in new[] { "", " while claiming" }) { double p = X("person attacks" + when) / Math.Max(1, X("person edge" + when)), o = X("others attacks" + when) / Math.Max(1, X("others edge" + when)); Console.WriteLine($"  attacks by each rival on one borderland{when}: person {100 * p:0.00}%, others {100 * o:0.00}%, so {p / Math.Max(1e-9, o):0.00} times (+-{1.96 * p / Math.Max(1e-9, o) * Math.Sqrt(1 / Math.Max(1, X("person attacks" + when)) + 1 / Math.Max(1, X("others attacks" + when))):0.00}); all rivals at once in {100 * X("person all at once" + when) / Math.Max(1, X("person turns" + when)):0.0}% and {100 * X("others all at once" + when) / Math.Max(1, X("others turns" + when)):0.0}% of turns"); }
            if (person != null) Console.WriteLine($"  the person wins {100 * X("person won") / n:0}% and falls in {100 * X("person fell") / n:0}%");
            Console.WriteLine("  wins, 100 = a fair share: " + string.Join(", ", Enum.GetValues<HouseId>().Select(h => $"{h} {100 * won[(int)h] / Math.Max(1, played[(int)h]) * houses:0}")));
            if (orders) foreach (var k in Enum.GetValues<OrderKind>().Append((OrderKind)63)) { var row = Enum.GetValues<HouseId>().Select(h => 100 * kinds[(int)h, (int)k] / Math.Max(1, alive[(int)h])).ToArray(); if (row.Max() > 1) Console.WriteLine($"  {((int)k == 63 ? "Forts" : k.ToString()),-12} " + string.Join(" ", row.Select(r => $"{r,7:0.0}"))); }
        }
    }
}
