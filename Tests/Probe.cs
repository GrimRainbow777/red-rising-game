using System.Globalization;
using System.Reflection;
using RedRising.Rules;

/// <summary>The laboratory for computer Houses. Nothing here belongs to the usual checks: those are in Rivals.cs.</summary>
static partial class Probe
{
    const string Help = """
        The laboratory for computer Houses. Start it with: dotnet run --project Tests -c Release -- WORD name=value ...

        How strong is it?
          arena    One House that looks ahead plays real matches against quick planners who earn the same.
                   maps=m3,c4 n=200   rivals=plain (Harsh of version 0.8) or keen   foe=800 (the rivals look ahead too)   story=1 (what it orders, and how matches end)
          gain     How much better are its plans than those of the quick planner, played on in imagined matches? Needs far fewer matches than arena.
                   maps=m3 n=200   worlds=200 end=12 (how often and how far the plans are played on)
          versus   Several ways to think plan the same turns of matches against rivals that look ahead, and quick planners play on. Finds smaller differences than arena.
                   t:quick t:rollouts=400,rounds=6 (any number of them)   rest=quick   maps=m4 n=40   dice=60 end=12 every=4 (turns)
          fight    Whole matches: team Houses think in one way, all others in another.   one=rollouts=400 rest=quick team=1 maps=m4 n=100
          blunders What a person would laugh at, such as legions marching to and fro, for each 100 turns of a House.   one=quick maps=m4 n=40 show=0 (examples)
          persons  How the six Houses play and deal with each other, and whether a person is treated like everybody else.   level=Stern maps=m4 n=200 orders=1 (what each House orders)
                   who=Careful (a pretended person in seat 0)   guard=16 (one who claims only with so many legions on the seat)   without=Lune (this House plays without its character)   self=Lune:Court=1.6,Duel=.3 (or with another one)   house=Lune (who sits in seat 0)
          tune     Finds better numbers for the quick planner.   minutes=10 file=tuned.txt start=FILE rivals=FILE
          judge    The quick planner with the numbers of a file against that of version 0.8, on every kind of match.   lean=FILE n=6000

        How does it think? These options are for arena, gain, clock and steady:
                   rollouts=800 ahead=2 rounds=3 changes=24 whole=25 (%) doubt=0 (%) wide=1 slack=0 (thousandths)
                   self=keen others=keen (or plain, or a FILE with a leaning)   leanings=FILE or one   faceless=1 (without character)   think=plain (does not look ahead at all)

        Is it quick and safe?
          clock    What a player waits for all Houses of a turn, the garbage they leave, and how long the collector holds up the game.   maps=m3,m4,c5,s6 n=3 cpu=0 (the first processor)
          parts    What each part of an imagined turn costs, in time and in garbage.   maps=m4,s6
          steady   The checks of Rivals.cs on many positions: the same orders on any number of threads, and nothing hidden matters.   n=100
          same     The quiet engine against the one of the game, in many matches.   n=200
          print    One number for all orders and states of 240 matches. It stays when a change of the code changes nothing.

        What does it know?
          hidden   What a House cannot see of its rivals, as tables. The guesses in Rules/Belief.cs come from them.   folder=. n=1000 lean=FILE
          deep     Positions from which tools/prospect/net.py learns what a position is worth. See the README there.   file=deep.bin n=1000 from=20000000 leanings=FILE play=0

        For all of them: threads=6. The maps are m2 m3 m4 (Mars, with 2 to 4 Houses), l3 (Luna), c4 c5 (Core), s5 s6 (System).
        """;

    /// <summary>Runs an experiment. False when the first word is none of them.</summary>
    public static bool Run(string[] args)
    {
        string Say(string name, string other = "") => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? other; int Num(string name, int other) => int.Parse(Say(name, $"{other}"));
        Leaning Read(string name, string other = "keen") => Say(name, other) switch { "keen" => Leaning.Keen, "plain" => Leaning.Plain, var x => Parse(File.ReadAllText(x)) }; Leaning[] All(string name) => Say(name) is "" ? [] : [.. File.ReadAllLines(Say(name)).Where(x => x.Contains('=')).Select(Parse)];
        int threads = Num("threads", 6); if (args[0] == "persons") { Persons(Say, Num, threads); return true; } var self = Read("self");
        var d = new Depth(Num("rollouts", 800), Num("ahead", 2)) { Self = self, Others = Read("others"), Leanings = Say("leanings") switch { "" => Leaning.Moods, "one" => [self], _ => [self, .. All("leanings")] }, Whole = Num("whole", 25) / 100.0, Rounds = Num("rounds", 3), Changes = Num("changes", 24), Doubt = Num("doubt", 0) / 100.0, Wide = Num("wide", 1) > 0, Slack = Num("slack", 0) / 1000.0 };
        if (Num("faceless", 0) > 0) d = d with { Self = self = self with { Faceless = true }, Leanings = [.. d.Leanings.Select(l => l with { Faceless = true })] };
        Func<PlayerView, ulong, List<Order>> think = Say("think") == "plain" ? (v, seed) => Ai.Decide(v, seed, Difficulty.Harsh, self) : (v, seed) => Foresight.Decide(v, seed, d); int foe = Num("foe", 0);
        switch (args[0])
        {
            case "lab": Console.WriteLine(Help); break;
            case "arena": foreach (var kind in Kinds(Say("maps", "m3"))) Arena(Say("name", "the House"), think, kind, Num("n", 200), threads, foe > 0 ? (v, seed) => Foresight.Decide(v, seed + 31, new Depth(foe)) : null, Read("rivals", "plain"), Num("story", 0) > 0); break;
            case "gain": foreach (var kind in Kinds(Say("maps", "m3"))) Gain(Say("name", "the House"), think, kind, Num("n", 200), threads, self, Num("worlds", 200), Num("end", 12)); break;
            case "versus": Versus([.. args.Skip(1).Where(a => a.StartsWith("t:")).Select(a => a[2..]).Prepend("")], Say("rest"), Say("maps", "m4"), Num("n", 40), threads, Num("dice", 60), Num("end", 12), (ulong)Num("from", 90000), Num("every", 4)); break;
            case "fight": Fight(Say("one"), Say("rest", "quick"), Say("maps", "m4"), Num("n", 100), threads, (ulong)Num("from", 40000), Num("team", 1)); break;
            case "blunders": Blunders(Say("one"), Say("maps", "m4"), Num("n", 40), threads, (ulong)Num("from", 60000), Num("show", 0)); break;
            case "tune": Tune(Say("file", "tuned.txt"), Num("minutes", 10), threads, Say("start") == "" ? new Leaning { Rich = 400 } : Read("start"), All("rivals")); break;
            case "judge": Judge(Read("lean"), Num("n", 6000), threads); break;
            case "clock": foreach (var kind in Kinds(Say("maps", "m3,m4,c5,s6"))) Clock(kind, d, threads, Num("cpu", 0), Num("n", 3)); break;
            case "parts": foreach (var kind in Kinds(Say("maps", "m4,s6"))) Parts(kind); break;
            case "steady": Console.WriteLine($"{RivalsTests.Steady(d, Num("n", 100))} positions, and nothing was wrong"); break;
            case "same": Console.WriteLine($"{RivalsTests.Quiet(Num("n", 200), threads)} turns, and nothing was different"); break;
            case "print": Print(threads); break;
            case "hidden": Hidden(Say("folder", "."), Num("n", 1000), threads, Read("lean")); break;
            case "deep": Deep(Say("file", "deep.bin"), Num("n", 1000), threads, All("leanings") is { Length: > 0 } list ? list : Leaning.Moods, Num("wild", 25) / 100.0, Num("plans", 8), Num("dice", 2), Num("runs", 4), Num("ahead", 8), Num("from", 20000000), Num("play", 0), Num("every", 5)); break;
            default: return false;
        }
        return true;
    }

    /// <summary>The kinds of matches in which something is tried, and all of them mixed.</summary>
    static readonly (string Key, MapSize Map, int Turns, int Houses)[] Known = [("m2", MapSize.Mars, 40, 2), ("m3", MapSize.Mars, 40, 3), ("m4", MapSize.Mars, 40, 4), ("l3", MapSize.Luna, 40, 3), ("c4", MapSize.Core, 60, 4), ("c5", MapSize.Core, 60, 5), ("s5", MapSize.System, 80, 5), ("s6", MapSize.System, 80, 6)];
    static IEnumerable<(string Key, MapSize Map, int Turns, int Houses)> Kinds(string keys) => keys.Split(',').Select(k => Known.First(x => x.Key == k));
    public static readonly (MapSize Map, int Turns, int Houses)[] Mix = [(MapSize.Mars, 40, 3), (MapSize.Core, 60, 4), (MapSize.Mars, 40, 4), (MapSize.System, 80, 5), (MapSize.Luna, 40, 3), (MapSize.Mars, 20, 3), (MapSize.Mars, 40, 2), (MapSize.Core, 60, 5), (MapSize.Luna, 80, 4), (MapSize.System, 80, 6)];

    /// <summary>A match in which all Houses earn the same, because the rules take every one of them for a person. It is played by the quiet engine, which trusts all orders.</summary>
    static Engine Even(ulong seed, int turns, int houses, MapSize map) { var c = Sim.Config(seed, turns, houses, Difficulty.Harsh, map); c.Seats = [.. c.Seats.Select(x => x with { Human = true })]; return new Engine(Engine.NewMatch(c).S, true); }
    /// <summary>One turn of quick planners, each with a leaning of its own.</summary>
    static List<Order>[] Quick(Engine e, Func<int, Leaning> who) => [.. e.S.Houses.Select(h => Ai.Decide(PlayerView.Light(e.S, h.Seat), e.S.Config.Seed, Difficulty.Harsh, who(h.Seat)))];
    static GameState Finish(Engine e, Func<int, Leaning> who) { while (!e.S.Over) e.Resolve(Quick(e, who)); return e.S; }
    static ParallelOptions On(int threads) => new() { MaxDegreeOfParallelism = threads };

    // Leanings as text, and as rows of numbers to calculate with.
    static readonly PropertyInfo[] Knobs = [.. typeof(Leaning).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.PropertyType == typeof(double) && p.CanWrite)];
    static double[] Vector(Leaning l) => [.. Knobs.Select(p => Math.Log((double)p.GetValue(l)!))];
    static Leaning From(double[] x) { var l = new Leaning(); for (int i = 0; i < x.Length; i++) Knobs[i].SetValue(l, Math.Exp(x[i])); return l; }
    static string Text(Leaning l) => "new() { " + string.Join(", ", Knobs.Select(p => FormattableString.Invariant($"{p.Name} = {(double)p.GetValue(l)!:0.###}"))) + " }";
    static Leaning Parse(string text) { var l = new Leaning(); foreach (var part in text.Replace("new()", "").Trim(' ', '{', '}', '\r', '\n').Split(',')) { var kv = part.Split('='); Knobs.First(p => p.Name == kv[0].Trim()).SetValue(l, double.Parse(kv[1], CultureInfo.InvariantCulture)); } return l; }
}
