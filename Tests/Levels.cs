using System.Diagnostics;
using RedRising.Rules;

/// <summary>
/// Lets pretended people play against every level and prints one table, so that the levels can be set again in a few minutes whenever the brain behind them has changed.
/// Options: maps=m3,m4,c4,s6  who=beginner,careful  level=fair,harsh (without it: all but Peerless, which takes long)  n=300 (matches for each number against quick planners)  deep=100 (the same against Houses that play 40 plans on. Against those that do more of it there are fewer matches, but never below 24)  threads=6
/// To try another setting without building again, for the levels named by level=: rollouts=120 (0: no looking ahead)  slack=60 (thousandths)  noise=50 (hundredths)  quick=40 (percent of the way from Leaning.Plain to Leaning.Keen)  moods=40 (the same for the plans of a House that looks ahead)  rounds=3  wit=sound
/// </summary>
static class Levels
{
    static readonly (string Key, MapSize Map, int Turns, int Houses)[] Maps = [("m3", MapSize.Mars, 40, 3), ("m4", MapSize.Mars, 40, 4), ("c4", MapSize.Core, 60, 4), ("s6", MapSize.System, 80, 6), ("m2", MapSize.Mars, 40, 2), ("l3", MapSize.Luna, 60, 3), ("c5", MapSize.Core, 80, 5)];

    public static void Run(string[] args)
    {
        string Say(string name, string other) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? other; int Num(string name, int other) => int.Parse(Say(name, $"{other}"));
        var who = Say("who", "beginner,careful,best").Split(',').Select(x => Enum.Parse<Player>(x, true)).ToArray(); var levels = Level.All.Where(l => Say("level", "gentle,fair,stern,harsh").Split(',').Contains(l.Name, StringComparer.OrdinalIgnoreCase)).Select(l =>
        {
            if (Say("rollouts", "") != "") l = l with { Deep = Num("rollouts", 0) is > 0 and var r ? (l.Deep ?? new()) with { Rollouts = r } : null }; if (Say("slack", "") != "") l = l with { Deep = l.Deep! with { Slack = Num("slack", 0) / 1000.0 } };
            if (Say("noise", "") != "") l = l with { Noise = Num("noise", 0) / 100.0 }; if (Say("quick", "") != "") l = l with { Quick = Level.Between(Leaning.Plain, Leaning.Keen, Num("quick", 0) / 100.0) }; if (Say("moods", "") != "") l = l with { Deep = l.Deep! with { Leanings = [.. Leaning.Moods.Select(x => Level.Between(Leaning.Plain, x, Num("moods", 0) / 100.0))] } }; if (Say("rounds", "") != "") l = l with { Deep = l.Deep! with { Rounds = Num("rounds", 0) } }; if (Say("wit", "") != "") l = l with { Wit = Enum.Parse<Wit>(Say("wit", ""), true) }; return l;
        }).ToArray();
        int n = Num("n", 300), deep = Num("deep", 100), threads = Num("threads", 6); var watch = Stopwatch.StartNew();
        int Count(Player p, Level l) => Math.Max(l.Deep is { } d ? d.Rollouts : 0, p == Player.Seer ? 60 : 0) is > 0 and var r ? Math.Clamp(deep * 40 / r, Math.Min(24, deep), deep) : n;
        foreach (var (key, map, turns, houses) in Maps) if (Say("maps", "m3,m4,c4,s6").Split(',').Contains(key))
        {
            Console.WriteLine($"\n{map} {turns} turns, {houses} Houses. Wins of the person in % (a fair share is {100 / houses}), and in brackets how often the person is wiped out / in the first half of the match\n  {"",-9}{string.Concat(levels.Select(l => $"{$"{l.Name}, {Count(who[0], l)} matches",-22}"))}");
            foreach (var p in who)
            {
                Console.Write($"  {p,-9}");
                foreach (var l in levels)
                {
                    int count = Count(p, l), won = 0, fell = 0, early = 0;
                    Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = threads }, i => { var (w, f) = Match(Sim.Config((ulong)(20000 + i), turns, houses, l.Difficulty, map, true), p, l); if (w) Interlocked.Increment(ref won); if (f > 0) Interlocked.Increment(ref fell); if (f > 0 && f <= turns / 2) Interlocked.Increment(ref early); });
                    double near = (won + 2.0) / (count + 4); Console.Write($"{$"{100.0 * won / count,3:0} +-{200 * Math.Sqrt(near * (1 - near) / (count + 4)),-2:0} ({100.0 * fell / count:0}/{100.0 * early / count:0})",-22}"); // near: as if two more were won and two more lost, so that no win in a few matches does not look certain
                }
                Console.WriteLine();
            }
        }
        Console.WriteLine($"\n{watch.Elapsed.TotalMinutes:0.0} minutes. The +- holds for 95 of 100 such tables.");
    }

    /// <summary>One match of a person in seat 0 against computer Houses of a level. It ends when the person has fallen, and then Fell is the turn of that.</summary>
    static (bool Won, int Fell) Match(MatchConfig c, Player who, Level level)
    {
        c.Seats[0] = c.Seats[0] with { Human = true }; var e = new Engine(Engine.NewMatch(c).S, true); var all = new List<Order>[c.Seats.Count];
        while (!e.S.Over)
        {
            if (!e.S.Houses[0].Alive) return (false, e.S.Turn - 1);
            all[0] = Players.Decide(who, who <= Player.Beginner ? e.View(0) : PlayerView.Light(e.S, 0), c.Seed); for (int k = 1; k < all.Length; k++) all[k] = Rivals.Decide(PlayerView.Light(e.S, k), c.Seed, level); e.Resolve(all);
        }
        return (e.S.Winner == 0, 0);
    }
}
