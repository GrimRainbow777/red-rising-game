using RedRising.Rules;

static partial class Probe
{
    /// <summary>The commands of the experiments with a House that looks ahead. False when the word is none of them.</summary>
    public static bool Run(string[] args)
    {
        if (args[0] == "cost") { foreach (var (m, t, h) in new[] { (MapSize.Mars, 40, 3), (MapSize.Mars, 40, 4), (MapSize.Core, 60, 4), (MapSize.System, 80, 6) }) Cost(m, t, h, Difficulty.Harsh); return true; }
        if (args[0] == "fast") { foreach (var (m, t, h) in new[] { (MapSize.Mars, 40, 3), (MapSize.Mars, 40, 4), (MapSize.Core, 60, 4), (MapSize.System, 80, 6) }) Fast(m, t, h); return true; }
        if (args[0] == "print") { Print(); return true; }
        if (args[0] == "same") { Same(); return true; }
        string Say(string name, string other = "") => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? other; int Num(string name, int other) => int.Parse(Say(name, $"{other}"));
        Outlook.Old = Num("old", 0) > 0;
        if (args[0] == "deep") { Deep(Say("file", "deep.bin"), Num("n", 1000), Num("threads", 8), Say("leanings"), Num("wild", 25) / 100.0, Num("plans", 8), Num("dice", 2), Num("runs", 4), Num("ahead", 8), Num("from", 20000000), Num("play", 0), Num("every", 5)); return true; }
        if (args[0] == "data") { Data(Say("file", "data.bin"), Num("n", 4000), Num("threads", 8), Say("leanings"), Num("wild", 25) / 100.0); return true; }
        if (args[0] == "hidden") { Hidden(Say("folder"), Num("n", 1000), Num("threads", 6), Say("lean") is var l && l == "" ? Leaning.Plain : Parse(File.ReadAllText(l))); return true; }
        if (args[0] == "tune") { Tune(Say("file", "tuned.txt"), Num("minutes", 10), Num("threads", 8), Say("start"), Say("rivals")); return true; }
        if (args[0] == "judge") { Judge(Say("lean") is var j && j == "" ? Leaning.Plain : Parse(File.ReadAllText(j)), Num("n", 6000), Num("threads", 8)); return true; }
        if (args[0] == "lab") { Lab(Enum.Parse<MapSize>(Say("map", "Mars")), Num("turns", 40), Num("houses", 3), Num("n", 60), Num("threads", 8), Parse(File.ReadAllText(Say("self"))), [.. File.ReadAllLines(Say("leanings")).Where(x => x.Contains((char)61)).Select(Parse)], Num("worlds", 150)); return true; }
        if (args[0] == "versus") { Versus([.. args.Skip(1).Where(a => a.StartsWith("t:")).Select(a => a[2..]).Prepend("")], Say("rest"), Say("maps", "m4"), Num("n", 40), Num("threads", 6), Num("dice", 60), Num("end", 12), (ulong)Num("from", 90000), Num("every", 4)); return true; }
        if (args[0] == "blunders") { Blunders(Say("one"), Say("maps", "m4"), Num("n", 40), Num("threads", 6), (ulong)Num("from", 60000), Num("show", 0)); return true; }
        if (args[0] == "fight") { Fight(Say("one"), Say("rest", "quick"), Say("maps", "m4"), Num("n", 100), Num("threads", 6), (ulong)Num("from", 40000), Num("team", 1)); return true; }
        if (args[0] is "arena" or "gain" or "clock" or "steady")
        {
            // A leaning is "keen", "plain" or a file, and so are the rivals.
            Leaning Read(string name) => Say(name, "keen") switch { "keen" => Leaning.Keen, "plain" => Leaning.Plain, var x => Parse(File.ReadAllText(x)) }; var self = Read("self"); Leaning[] list = Say("leanings") switch { "" => Leaning.Moods, "one" => [self], var f => [self, .. File.ReadAllLines(f).Where(x => x.Contains('=')).Select(Parse)] };
var d = new Depth(Num("rollouts", 800), Num("ahead", 2), 1) { Self = self, Others = Read("others"), Leanings = list, Whole = Num("whole", 25) / 100.0, Rounds = Num("rounds", 3), Changes = Num("changes", 16), Doubt = Num("doubt", 0) / 100.0, Wide = Num("wide", 1) > 0, Slack = Num("slack", 0) / 1000.0 };
            Func<PlayerView, ulong, List<Order>> think = args[1] == "plain" ? (v, seed) => Ai.Decide(v, seed, Difficulty.Harsh, self) : (v, seed) => Foresight.Decide(v, seed, d); if (args[0] == "clock") { Clock(Say("maps", "m3,m4,c5,s6"), d, Num("threads", 4), Num("cpu", 0), Num("n", 3)); return true; } if (args[0] == "steady") { Steady(d, Num("n", 40)); return true; }
            if (args[0] == "gain") { Gain(Say("name", args[1]), think, Say("maps", "m3"), Num("n", 200), Num("threads", 8), self, Num("worlds", 200), Num("end", 12)); return true; }
            Contest(Say("name", args[1]), think, Num("n", 200), Num("threads", 8), Say("maps", "m3"), Read("rivals"), Num("story", 0) > 0, Num("foe", 0) == 0 ? null : (v, seed) => Foresight.Decide(v, seed + 31, new Depth(Num("foe", 0), Num("foeahead", 2)))); return true;
        }
        return false;
    }
}
