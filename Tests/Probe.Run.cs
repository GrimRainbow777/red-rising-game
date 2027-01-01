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
        if (args[0] == "persons")
        {
            // Every House plays on the same level, and in seat 0 there may be a pretended person. With "self" a House gets another character, such as self=Lune:Court=1.6,Duel=.3
            if (Say("self") is { Length: > 0 } other)
            {
                var all = (Character[])typeof(Character).GetField("all", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!; ref var face = ref all[(int)Enum.Parse<HouseId>(other.Split(':')[0], true)]; face = face with { };
                foreach (var part in other.Split(':')[1].Split(',')) typeof(Character).GetProperty(part.Split('=')[0])!.SetValue(face, double.Parse(part.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture));
            }
            var d0 = Enum.Parse<Difficulty>(Say("level", "Stern"), true); var level = Level.Of(d0); if (level.Deep is { } deep) level = level with { Deep = deep with { Rollouts = Num("rollouts", 160) } }; Player? who = Say("who") == "" ? null : Enum.Parse<Player>(Say("who"), true); var claimer = Num("guard", 0) is > 0 and var g ? Leaning.Keen with { Guard = g, Claim = .9 } : null; // a person who only claims with so many legions on the throne
            var bare = level with { Quick = level.Quick with { Faceless = true }, Deep = level.Deep is { } x ? x with { Leanings = [.. x.Leanings.Select(l => l with { Faceless = true })] } : null }; int without = Say("without") == "" ? -1 : (int)Enum.Parse<HouseId>(Say("without"), true);
            Persons($"{d0}", (v, seed) => Rivals.Decide(v, seed, (int)v.Me.Id == without ? bare : level), who is { } one ? (v, seed) => Players.Decide(one, v, seed) : claimer != null ? (v, seed) => Ai.Decide(v, seed, Difficulty.Harsh, claimer) : null, d0, Say("maps", "m4"), Num("n", 200), Num("threads", 6), Num("from", 300000), Num("orders", 0) > 0, Say("house") == "" ? null : Enum.Parse<HouseId>(Say("house"), true)); return true;
        }
        if (args[0] is "arena" or "gain" or "clock" or "steady")
        {
            // A leaning is "keen", "plain" or a file, and so are the rivals.
            Leaning Read(string name) => Say(name, "keen") switch { "keen" => Leaning.Keen, "plain" => Leaning.Plain, var x => Parse(File.ReadAllText(x)) }; var self = Read("self"); Leaning[] list = Say("leanings") switch { "" => Leaning.Moods, "one" => [self], var f => [self, .. File.ReadAllLines(f).Where(x => x.Contains('=')).Select(Parse)] };
            if (Num("faceless", 0) > 0) (self, list) = (self with { Faceless = true }, [.. list.Select(l => l with { Faceless = true })]);
var d = new Depth(Num("rollouts", 800), Num("ahead", 2), 1) { Self = self, Others = Read("others"), Leanings = list, Whole = Num("whole", 25) / 100.0, Rounds = Num("rounds", 3), Changes = Num("changes", 16), Doubt = Num("doubt", 0) / 100.0, Wide = Num("wide", 1) > 0, Slack = Num("slack", 0) / 1000.0 };
            Func<PlayerView, ulong, List<Order>> think = args[1] == "plain" ? (v, seed) => Ai.Decide(v, seed, Difficulty.Harsh, self) : (v, seed) => Foresight.Decide(v, seed, d); if (args[0] == "clock") { Clock(Say("maps", "m3,m4,c5,s6"), d, Num("threads", 4), Num("cpu", 0), Num("n", 3)); return true; } if (args[0] == "steady") { Steady(d, Num("n", 40)); return true; }
            if (args[0] == "gain") { Gain(Say("name", args[1]), think, Say("maps", "m3"), Num("n", 200), Num("threads", 8), self, Num("worlds", 200), Num("end", 12)); return true; }
            Contest(Say("name", args[1]), think, Num("n", 200), Num("threads", 8), Say("maps", "m3"), Read("rivals"), Num("story", 0) > 0, Num("foe", 0) == 0 ? null : (v, seed) => Foresight.Decide(v, seed + 31, new Depth(Num("foe", 0), Num("foeahead", 2)))); return true;
        }
        return false;
    }
}
