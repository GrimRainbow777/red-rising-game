using RedRising.Rules;

using static Sim;

// dotnet run --project Tests -c Release                    checks the rules
// dotnet run --project Tests -c Release -- sim 200         has the computer play itself on every map, to show balance
//     options: a map (mars, luna, core, system), turns=80, houses=4, home or random, gentle or harsh, wide
// dotnet run --project Tests -c Release -- table 200       the same as one line per kind of match
// dotnet run --project Tests -c Release -- map 200 mars    who holds each province as the match goes on
// dotnet run --project Tests -c Release -- neglect 100     shows what happens to Houses that ignore their Colors (same options)
// dotnet run --project Tests -c Release -- skill 200 core  lets one difficulty play against another
// dotnet run --project Tests -c Release -- levels          the table by which the levels are set: pretended people against each level. Its options stand in Levels.cs
// dotnet run --project Tests -c Release -- curve 200       what such a player owns turn by turn (beginner, careful, ... and gentle, fair, stern, ...)
// dotnet run --project Tests -c Release -- drama 200       when matches are decided, and whether claims are fought over
// dotnet run --project Tests -c Release -- odds 200        how often attacks succeed, compared with the forecast on the screen
// dotnet run --project Tests -c Release -- uses 1000       what each choice is worth: orders, reforms, people or events
// dotnet run --project Tests -c Release -- speed           times the computer opponent
// dotnet run --project Tests -c Release -- lab             the laboratory for computer Houses: lists its experiments
// dotnet run --project Tests -c Release -- hc 40           prints stories of the HC to read (any word after it picks a kind, such as battle or duel)
// dotnet run --project Tests -c Release -- counsel print 40 prints what the Politico says (card: only without being asked; or a matter, such as Fleet)
// dotnet run --project Tests -c Release -- counsel often 20 how often the Politico speaks up, on every map and level
// dotnet run --project Tests -c Release -- counsel ...      match 7 Mars Harsh Beginner [council] [takes]: a whole match as the player hears it. council 6: whole councils to read. on 60: decisions. say 40 before: what is said in one place. true 20: how often a warning came true.
//                                                          help 200 Beginner: how much a player wins who follows the proposals. fit 150: weighs the signs of a coming war again

if (args.Length > 1 && args[0] == "export-worlds")
{
    // Gives the province positions to tools/bake_worlds.py, which paints the planets.
    File.WriteAllText(args[1], System.Text.Json.JsonSerializer.Serialize(Lore.Regions.Select(r => new { r.Id, World = r.World.ToString(), r.Name, r.Kind, r.Lat, r.Lon, r.Satellite, r.Links }), new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    return 0;
}
if (args.Length > 0 && Probe.Run(args)) return 0;
if (args is ["levels", ..]) { Levels.Run(args[1..]); return 0; }
if (args is ["hc", "watch", ..]) { BroadcastTests.Watch(args[2..]); return 0; } // hc watch Mars 40 4 5 Augustus [leads]: a whole match in front of the HC
if (args is ["hc", var many, ..] && int.TryParse(many, out int shown)) { BroadcastTests.Print(shown, args.Length > 2 ? args[2] : ""); return 0; }
if (args is ["counsel", var what, ..]) { CounselTests.Tool(what, args.Skip(2).Select(a => int.TryParse(a, out int x) ? x : 0).FirstOrDefault(x => x > 0), args[2..]); return 0; }
if (args.Length > 0 && args[0] is "sim" or "table" or "map" or "neglect" or "skill" or "speed" or "curve" or "drama" or "odds" or "uses" or "claims")
{
    int n = args.Skip(1).Select(a => int.TryParse(a, out int x) ? x : 0).FirstOrDefault(x => x > 0);
    int Number(string name) => args.FirstOrDefault(a => a.StartsWith(name)) is { } a ? int.Parse(a[name.Length..]) : 0;
    T? Named<T>() where T : struct, Enum => args.Skip(1).Select(a => !int.TryParse(a, out _) && Enum.TryParse<T>(a, true, out var x) ? x : (T?)null).FirstOrDefault(x => x != null);
    var map = Named<MapSize>(); int turns = Number("turns="), houses = Number("houses=");
    if (args[0] == "sim") Sim.Report(n > 0 ? n : 200, map, turns, houses, args.Contains("home") ? true : args.Contains("random") ? false : null, Named<Difficulty>() ?? Difficulty.Fair, args.Contains("wide"));
    if (args[0] == "table") Sim.Table(n > 0 ? n : 200, map, turns, houses, args.Contains("home") ? true : args.Contains("random") ? false : null, Named<Difficulty>() ?? Difficulty.Fair, args.Contains("short"));
    if (args[0] == "map") Sim.Map(n > 0 ? n : 200, map ?? MapSize.Mars, turns > 0 ? turns : 40, houses > 0 ? houses : 4, args.Contains("home"));
    if (args[0] == "skill") Sim.Skill(n > 0 ? n : 200, map ?? MapSize.Mars, turns > 0 ? turns : 40, houses > 0 ? houses : 3);
    if (args[0] == "curve") Measure.Curve(n > 0 ? n : 200, map ?? MapSize.Mars, turns > 0 ? turns : 40, houses > 0 ? houses : 3, Named<Player>() ?? Player.Beginner, Named<Difficulty>() ?? Difficulty.Fair);
    if (args[0] == "drama") foreach (var (m, t, h) in map is { } one && turns > 0 && houses > 0 ? [(one, turns, houses)] : Sim.Standard(map)) if ((turns == 0 || t == turns) && (houses == 0 || h == houses)) Measure.Drama(n > 0 ? n : 200, m, t, h, Named<Difficulty>() ?? Difficulty.Fair);
    if (args[0] == "claims") Measure.Claims(n > 0 ? n : 200, map ?? MapSize.Mars, turns > 0 ? turns : 20, houses > 0 ? houses : 4, Named<Player>() ?? Player.Careful, Named<Difficulty>() ?? Difficulty.Fair, Named<HouseId>() ?? HouseId.Augustus);
    if (args[0] == "odds") Measure.Odds(n > 0 ? n : 100, map ?? MapSize.Mars, turns > 0 ? turns : 40, houses > 0 ? houses : 3);
    if (args[0] == "uses") Measure.Uses(new[] { "orders", "reforms", "people", "events" }.FirstOrDefault(args.Contains) ?? "all", n > 0 ? n : 1000, map ?? MapSize.Mars, turns > 0 ? turns : 40, houses > 0 ? houses : 3);
    if (args[0] == "speed") { var (mean, worst) = Sim.Speed(); Console.WriteLine($"One decision on the System map: {mean:0.00} ms on average, 99% are under {worst:0.00} ms."); }
    if (args[0] == "neglect")
    {
        foreach (var (m, t, h) in Sim.Standard(map).Where(x => (turns == 0 || x.Turns == turns) && (houses == 0 || x.Houses == houses)))
        {
            var one = Sim.Neglect(n > 0 ? n : 100, m, t, h); var all = Sim.Neglect(n > 0 ? n : 100, m, t, h, everyone: true);
            Console.WriteLine($"{m} {t} turns, {h} Houses: a House that ignores its Colors wins {one.Wins:0}% (a fair share is {100 / h}%) and loses land to the Rising in {one.Rebels:0}% of matches. If every House does it, the Rising wins {all.Lost:0}%.");
        }
    }
    return 0;
}

int failed = 0;
void Check(string name, Func<bool> test)
{
    bool ok; string note = "";
    try { ok = test(); } catch (Exception ex) { ok = false; note = " " + ex; }
    if (!ok) failed++;
    Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + note);
}
var sizes = Enum.GetValues<MapSize>();
if (args is ["realm"]) { RealmTests.Run(Check); return failed; }
if (args is ["counsel"]) { CounselTests.Run(Check); return failed; }
if (args is ["memory"]) { MemoryTests.Run(Check); return failed; }
if (args is ["rivals"]) { RivalsTests.Run(Check); return failed; }
if (args is ["houses"]) { PersonsTests.Run(Check); return failed; }
if (args is ["hc"] or ["hc", "only", _]) { BroadcastTests.Run(args.Length == 1 ? Check : (name, test) => { if (name.Contains(args[2])) Check(name, test); }); return failed; }
/// Puts a match into a known state: House 0 and House 1 with the given provinces, and quiet minor Houses everywhere else.
Engine Set(MapSize map, int[] mine, int[] theirs, int troops = 10, int houses = 2, int turns = 40)
{
    var e = Engine.NewMatch(new MatchConfig { Seed = 77, Turns = turns, Map = map, Seats = Enum.GetValues<HouseId>().Take(houses).Select(h => new Seat(h, true)).ToList() });
    foreach (var r in e.S.Regions) { r.Owner = Region.Minor; r.Troops = 4; r.Rising = 0; }
    foreach (int i in mine) { e.S.Regions[i].Owner = 0; e.S.Regions[i].Troops = troops; }
    foreach (int i in theirs) { e.S.Regions[i].Owner = 1; e.S.Regions[i].Troops = troops; }
    // Other seats keep one far province, so they stay in the match.
    for (int seat = 2; seat < houses; seat++) { var r = e.S.Regions.Last(r => r.Owner == Region.Minor); r.Owner = seat; r.Troops = troops; }
    foreach (var h in e.S.Houses) { h.Credits = h.Helium = h.Influence = 300; h.Standing = 60; foreach (var m in h.Moods) { m.Loyalty = 80; m.Fear = 20; } }
    return e;
}
IReadOnlyList<Order>[] First(Engine e, params Order[] orders) => [orders, .. e.S.Houses.Skip(1).Select(_ => (IReadOnlyList<Order>)[])];
void War(Engine e, int a, int b) => e.S.Houses[a].Relations[b] = e.S.Houses[b].Relations[a] = Relation.War;
string? Why(Engine e, Order o, params Order[] queued) => Checker.Problem(e.View(0), queued, o);

// ---------------------------------------------------------------- the map

Check("On every map the roads and lanes run both ways and reach every province", () =>
{
    foreach (var m in sizes)
    {
        int n = Lore.Count(m); var seen = new HashSet<int> { 0 }; var queue = new Queue<int>([0]);
        for (int r = 0; r < n; r++) foreach (int l in Lore.Links(r, n)) if (l == r || l >= n || !Lore.Links(l, n).Contains(r)) throw new Exception($"{m}: {r} to {l}");
        while (queue.TryDequeue(out int i)) foreach (int l in Lore.Links(i, n)) if (seen.Add(l)) queue.Enqueue(l);
        if (seen.Count != n) throw new Exception($"{m}: only {seen.Count} of {n} can be reached");
    }
    return Lore.Regions.All(r => r.Links.Distinct().Count() == r.Links.Length) && Lore.Regions.Select((r, i) => r.Id == i).All(x => x);
});
Check("Every start gives each House its own connected land, never the throne", () =>
{
    foreach (var m in sizes) for (int n = 2; n <= Lore.MaxHouses(m); n++) foreach (bool home in new[] { false, true }) for (ulong seed = 0; seed < 60; seed++)
    {
        var c = Config(seed, 40, n, map: m, home: home); var s = Engine.NewMatch(c).S;
        foreach (var h in s.Houses)
        {
            var land = s.Regions.Where(r => r.Owner == h.Seat).Select(r => r.Id).ToList();
            if (land.Count < (home && m == MapSize.Core && h.Id == HouseId.Raa ? 1 : 2) || land.Contains(Lore.Throne(s.Regions.Count))) throw new Exception($"{m} {n} {home} {seed}: {h.Id} starts with {string.Join(",", land)}");
            if (home && Lore.HomeOf(h.Id, m) is { } at && !at.Order().SequenceEqual(land)) throw new Exception($"{m} {seed}: {h.Id} is not at home");
            var seen = new HashSet<int> { land[0] }; var queue = new Queue<int>([land[0]]);
            while (queue.TryDequeue(out int i)) foreach (int l in s.Links(i)) if (land.Contains(l) && seen.Add(l)) queue.Enqueue(l);
            if (seen.Count != land.Count) throw new Exception($"{m}: the land of {h.Id} is split");
        }
    }
    foreach (var m in sizes)
    {
        // All homes at once: nobody may be given a neighbor's province.
        var homes = Enum.GetValues<HouseId>().Select(h => Lore.HomeOf(h, m)).OfType<int[]>().SelectMany(x => x).ToList();
        if (homes.Distinct().Count() != homes.Count) throw new Exception($"{m}: homes overlap");
        var places = Lore.Starts(m).SelectMany(x => x).ToList(); if (places.Distinct().Count() != places.Count) throw new Exception($"{m}: starting places overlap");
    }
    return true;
});

Check("Every province has a name that fits into a sentence", () => Lore.Regions.All(r => Lore.InText(r.Id) is var n && !n.StartsWith("The ") && Lore.Where(r.Id).EndsWith(n) && r.Name.EndsWith(n.Replace("the ", "")))
    && Lore.Where(Lore.Citadel) == "in the Citadel" && Lore.Where(Lore.Phobos) == "on Phobos" && Lore.Where(Lore.Dockyards) == "at the Ganymede Dockyards");

// ---------------------------------------------------------------- the same match everywhere

Check("Same seed and orders give the same match on the System map", () => { var c = Config(7, 60, 6, map: MapSize.System); return Save.Write(Play(c).S) == Save.Write(Play(Config(7, 60, 6, map: MapSize.System)).S); });
Check("A match continues identically after saving and loading, on every map", () =>
{
    Parallel.ForEach(sizes, Threads, m =>
    {
        var a = Engine.NewMatch(Config(11, 60, Lore.MaxHouses(m), map: m)); for (int i = 0; i < 20; i++) a.Resolve(AllAi(a));
        var b = new Engine(Save.Read(Save.Write(a.S))); if (Save.Write(b.S) != Save.Write(a.S)) throw new Exception($"{m}: loading changed something");
        for (int i = 0; i < 15; i++) { a.Resolve(AllAi(a)); b.Resolve(AllAi(b)); }
        if (Save.Write(a.S) != Save.Write(b.S)) throw new Exception($"{m}: the loaded match went another way");
    });
    return true;
});
Check("Everybody has something to say in their own voice, and says it cleanly", () =>
{
    var all = Speech.All.SelectMany(v => v.Value.Select(l => (Voice: v.Key, l.When, l.Text))).ToList(); if (all.Count < 250 || all.Select(l => l.Text).Distinct().Count() != all.Count) return false;
    string[] tags = ["any", "calm", .. Enum.GetNames<World>(), .. Enum.GetNames<HouseId>(), .. Enum.GetNames<Obedience>(), .. Enum.GetNames<Trait>(), .. Enum.GetNames<Office>(), .. Enum.GetNames<Office>().Select(o => "for" + o), .. Enum.GetNames<Relation>(), .. Lore.Regions.SelectMany(r => r.Name.Split(' ')),
        .. "strike slow siege rain uprising rebel rival yours brutal merciful bitter loyal afraid rising black bend bought docks toll plague vipers gas triumph duel guest truth claim empty census content wants low waiting sworn breaking brave sly death cause weak broken rift friend feud league word blood seat land greed both betrayed kept".Split(' '),
        .. "under space sky mine works port market barracks high palace park plaza middle fields".Split(' '), "belt", "ice", "attica", "hildas", "ceres"];
    var known = tags.Select(t => t.ToLowerInvariant()).ToHashSet(); var wrong = all.Where(l => l.When.Any(t => !known.Contains(t)) || l.Text.Length > 135 || l.Text.Contains('\u2014') || l.Text.Contains('\u2013') || !".!?".Contains(l.Text.TrimEnd('"')[^1])).ToList();
    foreach (var l in wrong) Console.WriteLine($"  {l.Voice} @{string.Join(' ', l.When)} ({l.Text.Length}): {l.Text}"); return wrong.Count == 0;
});
Check("Whoever is asked has an answer, on every map and at any time", () =>
{
    bool fine = true; void Ask(Engine e)
    {
        var s = e.S; if (s.Turn % 6 != 2 || !fine) return; var v = PlayerView.For(s, 0); if (!v.Me.Alive) return;
        fine = v.Me.Circle.All(p => Speech.Say("window Circle", Speech.OfCircle(v, p), p.Id, v.Turn) != null) && Enum.GetValues<Color>().All(c => Speech.Say("window " + c, Speech.OfColor(v, c), 1, v.Turn) != null) && v.Rivals.All(r => Speech.Say("window House", Speech.OfRival(v, r), 1, v.Turn) != null);
        foreach (var r in v.Regions) foreach (var voice in Speech.All.Keys.Where(k => !k.StartsWith("window")))
        {
            var now = Speech.Around(v, r.Id, voice); List<string> heard = []; for (int i = 0; i < 4; i++) { if (Speech.Say(voice, now, 7, v.Turn, i, heard) is not { } line || heard.Contains(line) || line != Speech.Say(voice, now, 7, v.Turn, i, heard)) throw new Exception($"{voice} in {Lore.Regions[r.Id].Name} on turn {v.Turn} after {heard.Count} lines: {string.Join(" ", now)}"); else heard.Add(line); }
        }
    }
    foreach (var map in Enum.GetValues<MapSize>()) Play(Config(11, 40, 4, map: map), Ask);
    return fine;
});
Check("Old and broken saves are refused", () =>
{
    var good = Save.Write(Engine.NewMatch(Config(3)).S);
    static string Bent(Action<GameState> change) { var s = Engine.NewMatch(Config(3)).S; change(s); return Save.Write(s); }
    foreach (string bad in new[] { good.Replace($"\"Version\":{GameState.CurrentVersion}", "\"Version\":2"), "{}", "null", "not a save", good[..(good.Length / 2)], good.Replace("\"Map\":\"Mars\"", "\"Map\":\"System\""), Bent(s => s.Regions[3].Owner = 77), Bent(s => s.Houses[0].Decisions.Add(new Decision { Id = 9, Key = "nothing" })), Bent(s => s.Turn = -3) })
        try { Save.Read(bad); return false; } catch (InvalidDataException) { }
    return Save.Read(good).Version == GameState.CurrentVersion;
});
Check("Same seed and orders give the same match", () => Save.Write(Play(Config(7)).S) == Save.Write(Play(Config(7)).S));
Check("A match continues identically after saving and loading", () =>
{
    var a = Engine.NewMatch(Config(11)); for (int i = 0; i < 12; i++) a.Resolve(AllAi(a));
    var b = new Engine(Save.Read(Save.Write(a.S)));
    for (int i = 0; i < 10; i++) { a.Resolve(AllAi(a)); b.Resolve(AllAi(b)); }
    return Save.Write(a.S) == Save.Write(b.S);
});
Check("Orders survive being written and read", () =>
{
    var e = Engine.NewMatch(Config(3)); for (int i = 0; i < 6; i++) e.Resolve(AllAi(e));
    var o = Ai.Decide(e.View(0), 3); return o.Count > 0 && Save.ReadOrders(Save.WriteOrders(o)).SequenceEqual(o);
});
Check("A player's view hides rival garrisons and the Rising", () =>
{
    var e = Engine.NewMatch(Config(5)); var v = e.View(0);
    var hidden = e.S.Regions.Where(r => r.Owner == 1).Select(r => v.Regions[r.Id]).Where(r => !v.Borders(r.Id)).ToList();
    return hidden.Count > 0 && hidden.All(r => r.Troops == null) && v.Regions.All(r => r.Rising == null) && v.Rivals.All(r => r.Circle.All(p => p.Loyalty < 0));
});
Check("Changing a view cannot change the match", () =>
{
    var e = Engine.NewMatch(Config(5)); var before = Save.Write(e.S); var v = e.View(0);
    v.Me.Credits = 9999; v.Me.Moods[0].Loyalty = 0; v.Me.Circle[0].Loyalty = 0; v.Me.Watched[3] = 99; v.Me.Decisions.Add(new Decision());
    return Save.Write(e.S) == before;
});
Check("Neither a view nor a copy to think with shares anything that can still change", () =>
{
    var c = Config(7, 60, 6, map: MapSize.System); var e = Engine.NewMatch(c); while (e.S.Turn < 20) e.Resolve(e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), c.Seed)).ToList());
    foreach (var h in e.S.Houses) h.Decisions.Add(new Decision { Id = e.S.NextId++, Key = "oath", Someone = new Person { Name = "Nobody" } });
    // What nobody ever writes to may be shared: words, records, the set-up of the match, and arrays without a place.
    static HashSet<object> Reach(object from)
    {
        var all = new HashSet<object>(ReferenceEqualityComparer.Instance); Go(from); return all;
        void Go(object? x)
        {
            if (x is null or string or ValueType or News or Happening or Census or Echo or MatchConfig or Array { Length: 0 } || !all.Add(x)) return; if (x is System.Collections.IEnumerable list) { foreach (var y in list) Go(y); return; }
            foreach (var p in x.GetType().GetProperties()) if (p.GetIndexParameters().Length == 0) Go(p.GetValue(x));
        }
    }
    var match = Reach(e.S); foreach (var (name, x) in e.S.Houses.Select(h => ($"the view of seat {h.Seat}", (object)e.View(h.Seat))).Append(("the copy", Fork.Of(e.S)))) if (Reach(x).FirstOrDefault(match.Contains) is { } y) { Console.WriteLine($"       {name} shares a {y.GetType().Name}"); return false; }
    return true;
});
Check("Illegal orders are dropped", () =>
{
    var e = Engine.NewMatch(Config(9)); int mine = e.S.Regions.First(r => r.Owner == 0).Id, theirs = e.S.Regions.First(r => r.Owner == 1).Id;
    e.Resolve([[
        new Order(OrderKind.Recruit) { Region = theirs, Amount = 5 }, new Order(OrderKind.Recruit) { Region = mine, Amount = 500 }, new Order(OrderKind.Recruit) { Region = mine, Amount = -3 },
        new Order(OrderKind.March) { From = theirs, Region = mine, Amount = 1 }, new Order(OrderKind.March) { From = mine, Region = theirs, Amount = 99 }, new Order(OrderKind.March) { From = mine, Region = 77, Amount = 1 },
        new Order(OrderKind.PressClaim), new Order(OrderKind.Reform) { Key = "nonsense" }, new Order(OrderKind.Duel) { House = 0 }, new Order(OrderKind.Suborn) { House = 9 },
        new Order(OrderKind.DeclareWar) { House = -5 }, new Order(OrderKind.Answer) { Decision = 4 }, new Order((OrderKind)99), new Order(OrderKind.Favor) { Color = (Color)44 },
        new Order(OrderKind.Build) { Region = mine, Works = (Works)9 }, new Order(OrderKind.Appoint) { Person = e.S.Houses[0].Circle[0].Id, Office = (Office)12 }, new Order(OrderKind.SetQuota) { Quota = (Quota)7 },
    ], []]);
    return e.S.Regions[mine].Troops == 5 && e.S.Regions[theirs].Troops == 5 && e.S.Houses[0].Relations[1] == Relation.Peace && !e.S.Houses[0].Claiming;
});
Check("Orders cannot spend the same thing twice", () =>
{
    var e = Engine.NewMatch(Config(9)); var v = e.View(0); int f = v.Mine.First(r => r.Troops > 0).Id, to = Lore.Regions[f].Links.First();
    var q = new List<Order> { new(OrderKind.March) { From = f, Region = to, Amount = 4 } };
    return Checker.Problem(v, q, new Order(OrderKind.March) { From = f, Region = to, Amount = 2 }) != null;
});
Check("New legions and buildings are ready after the battles, and are paid back when the province is lost", () =>
{
    var e = Set(MapSize.Mars, [0, 9], [10], 9); e.S.Regions[9].Troops = 1; e.S.Regions[9].Forts = 0; War(e, 0, 1);
    Order raise = new(OrderKind.Recruit) { Region = 9, Amount = 10 }, build = new(OrderKind.Build) { Region = 9, Works = Works.Forts }, safe = new(OrderKind.Recruit) { Region = 0, Amount = 3 }; var paid = Balance.PriceOf(e.S.Houses[0], safe); double income = 0;
    e.S.Regions[0].Rising = 0; e.Resolve([[raise, build, safe], [new Order(OrderKind.March) { From = 10, Region = 9, Amount = 9 }]]); var h = e.S.Houses[0]; var next = Balance.IncomeOf(e.View(0)); income = next.Credits - next.Upkeep;
    return e.S.Regions[9].Owner == 1 && e.S.Regions[9].Forts == 0 && e.S.Regions[0].Troops == 12 && Math.Abs(h.Credits - (300 - paid.Credits + income)) < 1 && h.News.Count(n => n.Text.EndsWith("What you paid has been returned.")) == 2;
});
Check("Attacking a rival needs a declared war", () =>
{
    var e = Engine.NewMatch(Config(9)); e.S.Regions[0].Owner = 0; e.S.Regions[0].Troops = 9; e.S.Regions[1].Owner = 1;
    var v = e.View(0); var o = new Order(OrderKind.March) { From = 0, Region = 1, Amount = 5 };
    return Checker.Problem(v, [], o) != null && Checker.Problem(v, [new Order(OrderKind.DeclareWar) { House = 1 }], o) == null;
});
Check("A held claim wins the Sovereign's seat", () =>
{
    var e = Engine.NewMatch(Config(21)); var s = e.S;
    foreach (var r in s.Regions.Take(9)) { r.Owner = 0; r.Troops = 40; r.Rising = 0; }
    s.Regions[10].Owner = 1; s.Houses[0].Standing = 80; s.Houses[0].Influence = 200;
    e.Resolve([[new Order(OrderKind.PressClaim)], []]);
    for (int i = 0; i < 20 && !s.Over; i++) e.Resolve([[], []]);
    return s.Outcome == Outcome.Claim && s.Winner == 0;
});
Check("Losing Agea breaks a claim", () =>
{
    var e = Engine.NewMatch(Config(21)); foreach (var r in e.S.Regions.Take(9)) r.Owner = 0;
    e.S.Houses[0].Claiming = true; e.S.Houses[0].ClaimTurns = 2; e.S.Regions[Lore.Agea].Owner = Region.Minor;
    e.Resolve([[], []]); return !e.S.Houses[0].Claiming;
});
Check("The Rising can beat everyone", () =>
{
    var e = Engine.NewMatch(Config(2)); foreach (int i in new[] { 2, 3, 4, 5, 6, 8, 9 }) { e.S.Regions[i].Owner = Region.Rebels; e.S.Regions[i].Troops = 9; }
    e.Resolve([[], []]); return e.S.Outcome == Outcome.Rising && e.S.Winner == -1;
});
Check("Every event can be answered every way", () =>
{
    foreach (var ev in Events.All) for (int k = 0; k < ev.Options.Length; k++)
    {
        var e = Engine.NewMatch(Config(4)); e.S.Houses[0].Decisions.Add(new Decision { Id = 999, Key = ev.Key, FromHouse = 1 });
        e.Resolve([[new Order(OrderKind.Answer) { Decision = 999, Choice = k }], []]);
        if (e.S.Houses[0].Decisions.Any(d => d.Id == 999)) return false;
    }
    return true;
});
Check("The words under every answer tell what it does", () =>
{
    foreach (var ev in Events.All.Where(x => !Events.Brought(x.Key) && x.Key is not ("quarrel" or "feud"))) foreach (var o in ev.Options)
    {
        var e = Set(MapSize.Mars, [0, 1], [10, 11]); var h = e.S.Houses[0]; h.Credits = h.Helium = h.Influence = h.Standing = 50;
        foreach (var m in h.Moods) m.Loyalty = m.Fear = 50; foreach (var p in h.Circle) (p.Loyalty, p.Trait) = (50, Trait.Patient); foreach (var r in e.S.Regions) r.Rising = 50;
        Dictionary<string, double> Now()
        {
            var d = new Dictionary<string, double> { ["credits"] = h.Credits, ["helium-3"] = h.Helium, ["influence"] = h.Influence, ["standing"] = h.Standing, ["the Rising"] = e.S.Regions[0].Rising, ["their loyalty"] = h.Circle.Min(p => p.Loyalty) + h.Circle.Max(p => p.Loyalty) - 50 };
            foreach (var c in Enum.GetValues<Color>()) { d[$"{c} loyalty"] = h.Mood(c).Loyalty; d[$"{c} fear"] = h.Mood(c).Fear; }
            return d;
        }
        var before = Now(); h.Credits -= o.Price.Credits; h.Helium -= o.Price.Helium; h.Influence -= o.Price.Influence; o.Apply(e, h, new Decision()); var after = Now(); var said = new Dictionary<string, double>();
        foreach (var part in o.Hint.Split(", "))
        {
            var m = System.Text.RegularExpressions.Regex.Match(part, @"^(?:(?<n>[+-]\d+) (?<what>.+)|(?<what>.+?) (?<n>[+-]\d+)(?: in your provinces)?)$");
            if (m.Success) said[m.Groups["what"].Value.Replace("The", "the")] = int.Parse(m.Groups["n"].Value);
        }
        foreach (var k in before.Keys.Union(said.Keys)) if (Math.Abs(after.GetValueOrDefault(k) - before.GetValueOrDefault(k) - said.GetValueOrDefault(k)) > .01) throw new Exception($"{ev.Key}, {o.Label}: {k} changes by {after.GetValueOrDefault(k) - before.GetValueOrDefault(k):0.#}, not by {said.GetValueOrDefault(k)}");
    }
    return true;
});
Check("People carry the names of their own House, and no name twice", () =>
{
    var all = Enum.GetValues<HouseId>().SelectMany(Lore.Names).ToList(); if (all.Distinct().Count() != all.Count) return false;
    foreach (ulong seed in new ulong[] { 1, 2, 3 })
    {
        var s = Play(Config(seed, 60, 6, map: MapSize.System)).S;
        if (s.Houses.Any(h => h.Circle.Any(p => !(p.Sworn ? Lore.Strangers : Lore.Names(h.Id)).Contains(p.Name.Split(' ')[0])) || h.Circle.Select(p => p.Name).Distinct().Count() != h.Circle.Count)) return false;
    }
    return true;
});

Check("Every answer does exactly what its hint promises", () =>
{
    foreach (var ev in Events.All.Where(x => !Events.Brought(x.Key) && x.Key is not ("quarrel" or "feud"))) foreach (var o in ev.Options)
    {
        var e = Set(MapSize.Mars, [0, 1], [10]); var h = e.S.Houses[0]; foreach (var m in h.Moods) (m.Loyalty, m.Fear) = (50, 50); foreach (var p in h.Circle) (p.Loyalty, p.Trait) = (50, Trait.Devoted); foreach (int r in new[] { 0, 1 }) e.S.Regions[r].Rising = 50;
        Dictionary<string, double> Now()
        {
            var d = new Dictionary<string, double> { ["credits"] = h.Credits, ["helium-3"] = h.Helium, ["influence"] = h.Influence, ["standing"] = h.Standing, ["the Rising"] = e.S.Regions[0].Rising, ["their loyalty"] = h.Circle.Sum(p => p.Loyalty) };
            foreach (var c in Enum.GetValues<Color>()) { d[$"{c} loyalty"] = h.Mood(c).Loyalty; d[$"{c} fear"] = h.Mood(c).Fear; }
            return d;
        }
        var before = Now(); h.Credits -= o.Price.Credits; h.Helium -= o.Price.Helium; h.Influence -= o.Price.Influence; o.Apply(e, h, new Decision { Key = ev.Key }); var after = Now();
        foreach (string part in o.Hint.Replace(" in your provinces", "").Split(", "))
        {
            var word = part.Split(' ').First(w => w[0] is '+' or '-' || w == "see"); if (word == "see") continue; string name = part.Replace(word, "").Trim(); name = name.StartsWith("Their") || name.StartsWith("The ") ? char.ToLower(name[0]) + name[1..] : name;
            if (Math.Abs(after[name] - before[name] - double.Parse(word)) > .01) throw new Exception($"{ev.Key}, {o.Label}: {part}, but {after[name] - before[name]}"); before[name] = after[name];
        }
        if (before.FirstOrDefault(x => Math.Abs(after[x.Key] - x.Value) > .01) is { Key: not null } more) throw new Exception($"{ev.Key}, {o.Label}: nothing is said about {more.Key}");
    }
    return true;
});

// ---------------------------------------------------------------- fleets between worlds

Check("Marching to another world costs helium, and on the same world it does not", () =>
{
    var e = Set(MapSize.Luna, [Lore.Phobos, 5], [0]); double helium = e.View(0).Me.Helium;
    var far = new Order(OrderKind.March) { From = Lore.Phobos, Region = Lore.Flaminius, Amount = 8 }; var near = new Order(OrderKind.March) { From = Lore.Phobos, Region = 5, Amount = 8 };
    if (Balance.PriceOf(e.View(0).Me, far).Helium != 8 || Balance.PriceOf(e.View(0).Me, near).Helium != 0) return false;
    e.S.Houses[0].Helium = 7; return Why(e, far) == "Not enough helium-3." && Why(e, near) == null && Why(e, far with { Amount = 7 }) == null;
});
Check("Unwilling Blues do not fly between worlds, but legions still march at home", () =>
{
    var e = Set(MapSize.Luna, [Lore.Phobos, 5], [0]); var blue = e.S.Houses[0].Mood(Color.Blue); blue.Loyalty = 20; blue.Fear = 10;
    return Why(e, new Order(OrderKind.March) { From = Lore.Phobos, Region = Lore.Flaminius, Amount = 3 }) == "The Blues refuse to fly." && Why(e, new Order(OrderKind.March) { From = Lore.Phobos, Region = 4, Amount = 3 }) == null
        && Why(e, new Order(OrderKind.IronRain) { From = Lore.Phobos, Region = 0, Amount = 3 }, new Order(OrderKind.DeclareWar) { House = 1 }) == "The Blues refuse to fly.";
});
Check("The Iron Rain falls where the fleet lies, on its own world and the next one, and no further", () =>
{
    var e = Set(MapSize.System, [0], [Lore.Enceladus], turns: 80); e.S.Regions[Lore.Citadel].Owner = 1; Order Rain(int to) => new(OrderKind.IronRain) { From = 0, Region = to, Amount = 3 };
    foreach (var r in Lore.Regions.Where(r => r.Id is not (0 or Lore.Enceladus or Lore.Citadel)))
    {
        e.S.Houses[0].Orbit = r.World; if (Why(e, Rain(r.Id)) == null != (r.World == World.Mars || Lore.Lane(World.Mars, r.World))) throw new Exception($"{r.Name}: {Why(e, Rain(r.Id))}");
        e.S.Houses[0].Orbit = r.World == World.Mars ? World.Luna : World.Mars; if (Why(e, Rain(r.Id)) == null) throw new Exception($"{r.Name} without a fleet");
    }
    return true;
});
Check("A fleet moves one lane at a time, and the Sovereign's home fleet keeps everyone away from Luna", () =>
{
    var e = Set(MapSize.System, [0, 5], [Lore.Enceladus], turns: 80); var h = e.S.Houses[0]; h.Orbit = World.Mars; Order To(World w) => new(OrderKind.Fleet) { World = w };
    if (Why(e, To(World.Mars)) == null || Why(e, To(World.Saturn)) == null || Why(e, To(World.Luna))?.Contains("home fleet") != true || Why(e, To(World.Earth)) != null || Why(e, To((World)44)) == null) return false;
    h.Orbit = World.Luna; if (Why(e, new Order(OrderKind.IronRain) { From = 5, Region = Lore.HighCity, Amount = 5 })?.Contains("home fleet") != true) return false; h.Orbit = World.Mars;
    e.S.Regions[Lore.Citadel].Owner = Region.Rebels; double fuel = h.Helium + Balance.IncomeOf(e.View(0)).Helium - Balance.FleetFuel; e.Resolve(First(e, To(World.Luna)));
    return h.Orbit == World.Luna && Math.Abs(h.Helium - fuel) < 1 && e.View(1).Rival(0)!.Orbit == World.Luna && e.S.Happenings.Any(x => x is { Kind: HappeningKind.Fleet, Attacker: 0, Success: true, Defender: -1 } && Lore.Regions[x.Region].World == World.Luna);
});
Check("An enemy fleet has to be beaten first, as often as the button promises, and a beaten fleet drops no Iron Rain", () =>
{
    int won = 0, off = 0; const int n = 400; double chance = 0;
    for (ulong seed = 1; seed <= n; seed++)
    {
        var s = Set(MapSize.Core, [5, Lore.Africa], [0, Lore.Asia], turns: 60).S; s.RngState = seed * 97; var e = new Engine(s); War(e, 0, 1); s.Houses[0].Orbit = World.Mars; s.Houses[1].Orbit = World.Earth; s.Houses[0].Holder(Office.Imperator)!.Command = 7; s.Houses[1].Holder(Office.Imperator)!.Command = 5;
        chance = Balance.FleetChance(e.View(0), e.View(0).Rival(1)!); if (Balance.Guarding(e.View(0), World.Earth)?.Seat != 1) return false;
        e.Resolve([[new Order(OrderKind.Fleet) { World = World.Earth }], [new Order(OrderKind.IronRain) { From = Lore.Asia, Region = Lore.Africa, Amount = 5 }]]);
        bool a = s.Houses[0].Orbit == World.Earth; if (a) won++; if (s.Houses[1].Orbit != (a ? World.Mars : World.Earth) || s.Houses[a ? 1 : 0].RainReady <= s.Turn) return false;
        if (a == s.Happenings.Any(x => x.Kind == HappeningKind.IronRain) || a != s.Houses[1].News.Any(x => x.Text.Contains("called off"))) throw new Exception("the Iron Rain of a beaten fleet"); if (a) off++;
    }
    return Math.Abs(won / (double)n - chance) < .07 && off > 0 ? true : throw new Exception($"{won} of {n}, {chance} promised");
});
Check("Long matches ask more of an Iron Rain, and every missing thing is named", () =>
{
    var e = Set(MapSize.Mars, [0], [10], 20, turns: 80); var h = e.S.Houses[0]; Order Rain(int n) => new(OrderKind.IronRain) { From = 0, Region = 8, Amount = n };
    if (!h.LongMatch || Why(e, Rain(8)) != null || Why(e, Rain(7))?.Contains("8 legions") != true || Balance.PriceOf(h, Rain(8)).Influence != Balance.BlessingPrice) return false;
    h.Standing = 30; if (Why(e, Rain(8))?.Contains("Whites") != true || Balance.RainNeeds(e.View(0), 8, 5).Count(x => !x.Met) != 2) return false;
    var usual = Set(MapSize.Mars, [0], [10], 20); return Why(usual, Rain(3)) == null && Balance.PriceOf(usual.S.Houses[0], Rain(3)).Influence == 0;
});
Check("After an Iron Rain the fleet refits, even if the target joined in the meantime", () =>
{
    var e = Set(MapSize.Mars, [0, 9], [6]); e.S.Regions[8].Favor[0] = 99;
    e.Resolve(First(e, new Order(OrderKind.Court) { Region = 8 }, new Order(OrderKind.IronRain) { From = 0, Region = 8, Amount = 5 }));
    return e.S.Regions[8].Owner == 0 && e.S.Regions[8].Troops == 9 && e.S.Houses[0].RainReady > e.S.Turn;
});
Check("The bonus for a whole world comes and goes with its last province", () =>
{
    var e = Set(MapSize.Core, [Lore.Caloris, Lore.Borealis, Lore.Discovery, Lore.VenusYards], [0]); double PerLegion() => Balance.PriceOf(e.S.Houses[0], new Order(OrderKind.Recruit) { Region = Lore.Caloris, Amount = 5 }).Credits / 5 / Balance.RealmPrice(e.S.Houses[0].Land); double before = PerLegion();
    e.Resolve(First(e)); var h = e.S.Houses[0];
    if (!h.Worlds.SequenceEqual([World.Mercury]) || Math.Abs(PerLegion() - before + 2) > .1 || !e.S.Happenings.Any(x => x.Kind == HappeningKind.WorldTaken && x.Attacker == 0 && x.Region == Lore.Caloris)) return false;
    e.Resolve(First(e)); if (e.S.Happenings.Any(x => x.Kind == HappeningKind.WorldTaken)) return false; // told once, not every turn
    e.S.Regions[Lore.Discovery].Owner = Region.Minor; e.Resolve(First(e));
    return h.Worlds.Count == 0 && Math.Abs(PerLegion() - before) < .1 && !e.View(1).Rival(0)!.Worlds.Any();
});

// ---------------------------------------------------------------- places that matter

Check("Helium-3 comes from Mars, and other worlds can buy it", () =>
{
    double mars = Lore.Regions.Where(r => r.World == World.Mars).Sum(r => r.Helium), rest = Lore.Regions.Where(r => r.World != World.Mars).Sum(r => r.Helium);
    var e = Set(MapSize.Core, [Lore.Americas], [0], turns: 60); var h = e.S.Houses[0]; var buy = new Order(OrderKind.Buy) { Amount = 20 }; var income = Balance.IncomeOf(e.View(0));
    if (Why(e, buy, new Order(OrderKind.Sell) { Amount = 1 }) == null || Balance.PriceOf(h, buy).Credits != 40) return false;
    e.Resolve(First(e, buy)); return mars > 2 * rest && Math.Abs(h.Helium - 320 - income.Helium) < .01 && Math.Abs(h.Credits - 260 - income.Credits + income.Upkeep) < .01 && Balance.MineHelium(0) > 2 * Balance.MineHelium(21) && Balance.MineCredits(21) > 0;
});
Check("Whoever fights the master of Phobos, or lets rebels have it, loses the docks", () =>
{
    var e = Set(MapSize.Luna, [5, 8], [Lore.Phobos]); var h = e.S.Houses[0]; double open = Balance.IncomeOf(e.View(0)).Credits; War(e, 0, 1); e.Resolve(First(e));
    if (!h.DocksShut || e.S.Houses[1].DocksShut || !(Balance.IncomeOf(e.View(0)).Credits < open - 1) || Balance.SellPrice(h) != .5 || Balance.BuyPrice(h) != 3 || !e.S.Happenings.Any(x => x is { Kind: HappeningKind.Docks, Defender: 0, Success: false })) return false;
    var next = Balance.IncomeOf(e.View(0)); double had = h.Credits; e.Resolve(First(e)); if (Math.Abs(h.Credits - had - next.Credits + next.Upkeep) > .01) return false;
    h.Relations[1] = e.S.Houses[1].Relations[0] = Relation.Peace; e.Resolve(First(e)); if (h.DocksShut) return false;
    e.S.Regions[Lore.Phobos].Owner = Region.Rebels; e.Resolve(First(e)); return e.S.Houses.All(x => !x.Alive || x.DocksShut) && e.S.Happenings.Count(x => x.Kind == HappeningKind.Docks) == 1;
});
Check("Every lane between Mars and Jupiter passes the Belt", () =>
{
    var all = Lore.Worlds.Select(w => w.Id).ToList();
    return !Lore.Lane(World.Mars, World.Jupiter) && Lore.Lane(World.Mars, World.Belt) && Lore.Lane(World.Belt, World.Jupiter) && Lore.Toward(World.Mars, World.Jupiter, all) == World.Belt && Lore.Regions.Count(r => r.World == World.Belt) == 2 && Lore.Of(World.Belt).InText == "the Belt";
});
Check("Whoever keeps a station of the Belt flies cheaper, takes a toll, and turns enemies away", () =>
{
    var e = Set(MapSize.System, [Lore.Phobos, Lore.Hellas], [Lore.Hildas, Lore.Ceres], turns: 80); var (h, host) = (e.S.Houses[0], e.S.Houses[1]); e.Resolve(First(e)); var go = new Order(OrderKind.March) { From = Lore.Phobos, Region = Lore.Hildas, Amount = 4 };
    // At peace the traveler pays and the host earns. A flight between other worlds costs no toll.
    if (h.Rest != 1 || host.Rest != 1 || Balance.PriceOf(h, go) is not { Helium: 4 } paid || paid.Credits <= 0 || Balance.PriceOf(h, new Order(OrderKind.March) { From = Lore.Phobos, Region = Lore.FarSide, Amount = 4 }).Credits != 0) return false;
    if (Balance.PriceOf(host, new Order(OrderKind.March) { From = Lore.Hildas, Region = Lore.Phobos, Amount = 4 }) is not { Helium: 2, Credits: 0 }) return false;
    War(e, 0, 1); e.Resolve(First(e)); if (h.Rest != Region.Rebels || Balance.PriceOf(h, go) is not { Helium: 8, Credits: 0 }) return false;
    // One station that is open is enough, and one of your own is the best.
    e.S.Regions[Lore.Ceres].Owner = Region.Minor; e.Resolve(First(e)); if (h.Rest != Region.Minor || Balance.PriceOf(h, go).Credits <= 0) return false;
    e.S.Regions[Lore.Ceres].Owner = 0; e.Resolve(First(e)); return h.Rest == 0 && Balance.PriceOf(h, go) is { Helium: 2, Credits: 0 };
});
Check("The toll reaches the keeper of the station and is told", () =>
{
    double Earned(bool fly) { var e = Set(MapSize.System, [Lore.Phobos], [Lore.Hildas, Lore.Ceres], turns: 80); e.Resolve(First(e)); var (h, host) = (e.S.Houses[0], e.S.Houses[1]); h.Orbit = World.Mars; h.Helium = h.Credits = 200; double had = host.Credits; e.Resolve(fly ? First(e, new Order(OrderKind.Fleet) { World = World.Belt }) : First(e)); return fly && !host.News.Any(n => n.Text.Contains("toll")) ? 0 : host.Credits - had; }
    return Math.Abs(Earned(true) - Earned(false) - Balance.FleetToll) < 3;
});
Check("Io feeds the Rim, and Callisto trains cheap legions", () =>
{
    var e = Set(MapSize.System, [Lore.Io, Lore.Ganymede, Lore.Titan, 0], [Lore.Enceladus], turns: 80); var land = e.View(0).Mine.Select(r => (r.Id, 0, 0, 0)).ToList(); var me = e.View(0).Me; foreach (var m in me.Moods) m.Loyalty = 100;
    double with = Balance.IncomeOf(me, land, 1).Credits, without = Balance.IncomeOf(me, land.Where(r => r.Id != Lore.Io), 1).Credits, bare = Lore.Regions[Lore.Io].Credits;
    double Cost(int r) => Balance.PriceOf(me, new Order(OrderKind.Recruit) { Region = r, Amount = 10 }).Credits; return Math.Abs(with - without - bare - 3 * Balance.IoHarvest) < .01 && Cost(Lore.Callisto) < Cost(Lore.Ganymede);
});
Check("The Praetorians open the Citadel to a friend of the Senate, and the Dawn Scepter shortens the claim", () =>
{
    var e = Set(MapSize.Luna, [Lore.HighCity, Lore.Serenity], [Lore.Anguis], 40); var (a, b) = (e.S.Houses[0], e.S.Houses[1]); var court = new Order(OrderKind.Court) { Region = Lore.Citadel }; a.Standing = 30; if (Why(e, court)?.Contains("Senate") != true) return false;
    a.Standing = 60; e.S.Regions[Lore.Citadel].Favor[0] = 95; e.Resolve(First(e, court)); var v = e.View(0); if (e.S.Scepter != 0 || v.Scepter != 0 || !(v.ClaimHold < v.Rival(1)!.ClaimHold) || e.View(1).Rival(0)!.ClaimHold != v.ClaimHold) return false;
    // Whoever takes the Citadel from its bearer takes the Scepter as well.
    War(e, 0, 1); e.S.Regions[Lore.Citadel].Troops = 1; e.S.Regions[Lore.Citadel].Forts = 0; e.S.Regions[Lore.HighCity].Owner = 1; e.S.Regions[Lore.HighCity].Troops = 40; e.Resolve([[], [new Order(OrderKind.March) { From = Lore.HighCity, Region = Lore.Citadel, Amount = 30 }]]); if (e.S.Scepter != 1) return false;
    // And whoever takes it from the Praetorians by force gets nothing from the Senate.
    var f = Set(MapSize.Luna, [Lore.HighCity, Lore.Serenity], [Lore.Anguis], 60); f.Resolve(First(f, new Order(OrderKind.March) { From = Lore.HighCity, Region = Lore.Citadel, Amount = 60 })); return f.S.Regions[Lore.Citadel].Owner == 0 && f.S.Scepter == -1;
});

// ---------------------------------------------------------------- the Triumph, the Guard, the screens, and the docks

/// The same order given in many matches that differ only in their luck.
IEnumerable<Engine> Lucky(int n, Func<Engine> start) { for (ulong seed = 1; seed <= (ulong)n; seed++) { var s = start().S; s.RngState = seed * 7919; yield return new Engine(s); } }
Order Ride(int region, int way = Balance.WithBread) => new(OrderKind.Triumph) { Region = region, Choice = way };
Order Air(string key) => new(OrderKind.Screens) { Key = key };
Order Dock(DockRule rule) => new(OrderKind.Docks) { Region = Lore.Phobos, Choice = (int)rule };
Engine Conquest(int capital, HouseId id = HouseId.Augustus)
{
    int from = Lore.Regions[capital].Links.First(l => !Lore.Crosses(l, capital)); var e = Set(MapSize.System, [from], [38], 60, turns: 80); e.S.Regions[capital].Troops = 1; e.S.Regions[capital].Forts = 0; e.S.Houses[0].Id = id;
    e.Resolve(First(e, new Order(OrderKind.March) { From = from, Region = capital, Amount = 50 })); return e.S.Regions[capital].Owner == 0 ? e : throw new Exception("the capital did not fall");
}
Check("The capital of each world waits some turns for its victor, and only once", () =>
{
    if (Lore.Regions.Where(r => Balance.Capital(r.Id)).Select(r => r.World).Distinct().Count() != 7 || Lore.Regions.Count(r => Balance.Capital(r.Id)) != 7) return false;
    foreach (var r in Lore.Regions.Where(r => Balance.Capital(r.Id) && r.Id != Lore.Citadel)) if (Conquest(r.Id).S.Houses[0].TriumphAt != r.Id) throw new Exception(r.Name);
    var e = Conquest(Lore.Agea); var h = e.S.Houses[0]; if (Why(e, Ride(Lore.Agea)) != null || Why(e, Ride(Tutorial.Lykos)) == null || Why(e, Ride(Lore.Agea), Ride(Lore.Agea, Balance.WithChains)) == null) return false;
    for (int i = 0; i < Balance.TriumphTurns; i++) { if (h.TriumphAt != Lore.Agea) return false; e.Resolve(First(e)); } if (h.TriumphAt >= 0 || Why(e, Ride(Lore.Agea)) == null) return false;
    // Another province is no reason for petals, House Raa does not want any, and a city that is lost waits for nobody.
    if (Conquest(Tutorial.Lykos).S.Houses[0].TriumphAt >= 0 || Conquest(Lore.Agea, HouseId.Raa).S.Houses[0].TriumphAt >= 0) return false;
    e = Conquest(Lore.Agea); e.S.Regions[Lore.Agea].Owner = Region.Rebels; e.Resolve(First(e)); if (e.S.Houses[0].TriumphAt >= 0) return false;
    // Whoever takes the same city a second time has already had their day there.
    e = Conquest(Lore.Agea); e.Resolve(First(e, Ride(Lore.Agea))); int from = e.S.Regions.First(r => r.Owner == 0 && r.Id != Lore.Agea).Id; e.S.Regions[Lore.Agea].Owner = Region.Minor; e.S.Regions[Lore.Agea].Troops = 1; e.S.Regions[from].Troops = 60;
    e.Resolve(First(e, new Order(OrderKind.March) { From = from, Region = Lore.Agea, Amount = 50 })); return e.S.Regions[Lore.Agea].Owner == 0 && e.S.Houses[0].TriumphAt < 0 && e.S.Houses[0].Triumphs.SequenceEqual([Lore.Agea]);
});
Check("A Triumph fails as often as the button says, and brings what it says", () =>
{
    foreach (int way in new[] { Balance.WithBread, Balance.WithChains })
    {
        int bad = 0; const int n = 500; double risk = 0;
        foreach (var e in Lucky(n, () => { var e = Set(MapSize.Mars, [Lore.Agea], [Lore.Phobos]); var h = e.S.Houses[0]; h.TriumphAt = Lore.Agea; h.TriumphUntil = e.S.Turn + 2; h.Mood(Color.Red).Loyalty = 40; return e; }))
        {
            var h = e.S.Houses[0]; var v = e.View(0); risk = Balance.TriumphRisk(v.Me, v.Regions[Lore.Agea].Troops!.Value, v.RisingPublic, way); double red = h.Mood(Color.Red).Loyalty; e.Resolve(First(e, Ride(Lore.Agea, way)));
            var x = e.S.Happenings.Single(x => x.Kind == HappeningKind.Triumph); if (x.Region != Lore.Agea || x.Attacker != 0 || x.Detail != (way == Balance.WithChains ? "chains" : "bread") || h.TriumphAt >= 0) return false;
            if (!x.Success) { bad++; if (h.Standing >= 60 || e.S.Regions[Lore.Agea].Rising < Balance.TriumphRising) return false; continue; }
            if (h.Standing < 60 + Balance.TriumphFame(h.Id) - 2 || (way == Balance.WithBread) != (h.Mood(Color.Red).Loyalty > red)) throw new Exception($"{h.Standing} standing, Reds {red} to {h.Mood(Color.Red).Loyalty}");
        }
        if (Math.Abs(bad / (double)n - risk) > .06) throw new Exception($"{bad} of {n}, {risk} promised");
    }
    var calm = Set(MapSize.Mars, [0], [1]).S.Houses[0]; double small = Balance.TriumphRisk(calm, 10, false, 0); calm.Mood(Color.Red).Loyalty = 10; return small <= .05 && Balance.TriumphRisk(calm, 10, false, 0) > .35 && Balance.TriumphRisk(calm, 0, true, 1) > Balance.TriumphRisk(calm, 10, false, 0);
});
Check("The Praetorians leave a master of poor standing, in season, and as often as they say", () =>
{
    Engine Held(double mine, double theirs, bool scepter = false, bool claim = true) { var e = Set(MapSize.Luna, [0, Lore.Citadel], [Lore.Phobos]); e.S.Regions[Lore.Citadel].Troops = 12; e.S.Houses[0].Standing = mine; e.S.Houses[1].Standing = theirs; e.S.Scepter = scepter ? 0 : -1; e.S.Houses[0].Claiming = claim; return e; }
    Guard Mood(Engine e) { var g = Balance.GuardOf(e.S)!.Value; return g == Balance.GuardOf(e.View(0)) && g == Balance.GuardOf(e.View(1)) ? g : throw new Exception("the players see another mood"); }
    if (Mood(Held(45, 90)).Heir >= 0 || Mood(Held(36, 90, true)).Heir >= 0 || Mood(Held(36, 90)).Heir != 1 || Mood(Held(20, 39)).Heir >= 0 || Mood(Held(37, 44)).Heir >= 0) throw new Exception("the wrong mood");
    if (Mood(Held(20, 90, claim: false)) is not { Heir: 1, Season: false, Chance: 0 }) return false; var late = Held(20, 90, claim: false); late.S.Turn = late.S.Config.Turns - Balance.GuardTurns(40) + 1; if (!Mood(late).Season) throw new Exception("no season on the last turns");
    int left = 0; const int n = 500; double chance = 0;
    foreach (var e in Lucky(n, () => Held(20, 70, true)))
    {
        chance = Mood(e).Chance; e.Resolve(First(e)); var r = e.S.Regions[Lore.Citadel]; bool gone = r.Owner == 1; if (gone != e.S.Happenings.Any(x => x is { Kind: HappeningKind.Praetorians, Attacker: 1, Defender: 0 })) return false;
        if (gone) { left++; if (e.S.Scepter != 1 || r.Troops != 6 || !e.S.Houses[0].Cause[1]) throw new Exception($"scepter {e.S.Scepter}, {r.Troops} legions, cause {e.S.Houses[0].Cause[1]}"); } else if (!e.S.Houses[0].News.Any(x => x.Text.Contains("will not wait"))) throw new Exception("no warning");
    }
    if (Math.Abs(left / (double)n - chance) > .07) throw new Exception($"{left} of {n}, {chance} promised");
    // On Mars there is no Guard, and a minor House in the Citadel has nobody to leave.
    var free = Set(MapSize.Luna, [0], [1]); return Balance.GuardOf(Set(MapSize.Mars, [0], [1]).S) == null && Balance.GuardOf(free.S) == null && Balance.GuardOf(free.View(0)) == null;
});
Check("A claim ends when the Praetorians open the Citadel to somebody else", () =>
{
    foreach (var e in Lucky(60, () => { var e = Set(MapSize.Luna, [0, 1, 2, 3, 4, Lore.Citadel], [Lore.Phobos]); var h = e.S.Houses[0]; h.Standing = 15; h.Claiming = true; e.S.Houses[1].Standing = 95; return e; }))
    {
        e.Resolve(First(e)); if (e.S.Regions[Lore.Citadel].Owner == 1) return !e.S.Houses[0].Claiming;
    }
    return false;
});
Check("Channels that a House has bought praise it, until the contract ends", () =>
{
    var e = Set(MapSize.Mars, [0, 5], [1]); var twin = Set(MapSize.Mars, [0, 5], [1]); var h = e.S.Houses[0]; if (Balance.PriceOf(h, Air(Balance.Buy)).Credits < Balance.ScreensPrice) return false; h.Standing = twin.S.Houses[0].Standing = 40; double drift = Balance.StandingDrift(h, false, 1);
    e.Resolve(First(e, Air(Balance.Buy))); twin.Resolve(First(twin)); if (h.Screens != Balance.Buy || Why(e, Air(Balance.Buy)) == null || !(h.Standing > twin.S.Houses[0].Standing + 1) || !(Balance.StandingDrift(h, false, 1) > drift + 1)) return false;
    if (e.View(1).Rival(0)!.Screens != Balance.Buy) return false; for (int i = 1; i < Balance.BoughtTurns; i++) { if (h.Screens == "") return false; e.Resolve(First(e)); } return h.Screens == "" && Why(e, Air(Balance.Buy)) == null;
});
Check("Black screens slow the Rising, and every Color minds", () =>
{
    var e = Set(MapSize.Mars, [0, 5], [1]); var twin = Set(MapSize.Mars, [0, 5], [1]); foreach (var x in new[] { e, twin }) x.S.Regions[5].Rising = 40; e.Resolve(First(e, Air(Balance.Black))); twin.Resolve(First(twin)); e.Resolve(First(e)); twin.Resolve(First(twin));
    return e.S.Regions[5].Rising < twin.S.Regions[5].Rising - 2 && e.S.Houses[0].Moods.Zip(twin.S.Houses[0].Moods).All(x => x.First.Loyalty < x.Second.Loyalty - 3) && Why(e, Air(Balance.Bend)) != null && Why(e, Air(Balance.Buy)) != null && Why(e, Air(Balance.Black)) != null;
});
Check("A story that is bent takes back a part of a setback, or is found out as often as the button says", () =>
{
    Engine Lost() { var e = Set(MapSize.Mars, [5], [8], 20); e.S.Regions[8].Troops = 80; War(e, 0, 1); return e; } var attack = new Order(OrderKind.March) { From = 5, Region = 8, Amount = 12 };
    int found = 0; const int n = 400; double risk = 0;
    foreach (var e in Lucky(n, Lost))
    {
        var h = e.S.Houses[0]; risk = Balance.BendRisk(e.View(0).Me, e.S.RisingPublic); var twin = Save.Read(Save.Write(e.S)); e.Resolve(First(e, attack, Air(Balance.Bend))); var plain = new Engine(twin); plain.Resolve(First(plain, attack)); var told = e.S.Happenings.Single(x => x.Kind == HappeningKind.Screens);
        if (told.Success == h.Standing < plain.S.Houses[0].Standing - 1) throw new Exception($"{told.Success}: {h.Standing} instead of {plain.S.Houses[0].Standing}"); if (!told.Success) found++; else if (!(h.Standing > plain.S.Houses[0].Standing + .5)) return false;
    }
    if (Math.Abs(found / (double)n - risk) > .07) throw new Exception($"{found} of {n}, {risk} promised");
    // On a quiet turn the writers have nothing to do and are not paid.
    var quiet = Set(MapSize.Mars, [5], [8]); double had = quiet.S.Houses[0].Influence, gain = Balance.IncomeOf(quiet.View(0)).Influence; quiet.Resolve(First(quiet, Air(Balance.Bend))); return Math.Abs(quiet.S.Houses[0].Influence - had - gain) < .01 && quiet.S.Happenings.All(x => x.Kind != HappeningKind.Screens);
});
Check("Once it is public, the Rising steals the signal, less often where the channels are bought, and never from black screens", () =>
{
    int Thefts(string screens, bool open = true) => Lucky(400, () => { var e = Set(MapSize.Mars, [5], [8]); e.S.RisingPublic = open; e.S.Houses[1].Screens = Balance.Black; e.S.Houses[1].ScreensUntil = 99; e.S.Houses[0].Screens = screens; e.S.Houses[0].ScreensUntil = 99; return e; }).Count(e => { e.Resolve(First(e)); return e.S.Happenings.Any(x => x is { Kind: HappeningKind.Screens, Attacker: Region.Rebels, Defender: 0, Success: true }); });
    int plain = Thefts(""), bought = Thefts(Balance.Buy); return plain > 10 && bought < plain / 2 && Thefts(Balance.Black) == 0 && Thefts("", false) == 0;
});
Check("The master of Phobos takes a toll from everybody on Mars", () =>
{
    var e = Set(MapSize.Mars, [Lore.Phobos, 5], [8, 10]); var (h, foe) = (e.S.Houses[0], e.S.Houses[1]); if (Why(e, Dock(DockRule.Open)) == null || Checker.Problem(e.View(1), [], Dock(DockRule.Toll)) == null) return false;
    double mine = Balance.IncomeOf(e.View(0)).Credits, theirs = Balance.IncomeOf(e.View(1)).Credits, silver = h.Mood(Color.Silver).Loyalty; e.Resolve(First(e, Dock(DockRule.Toll)));
    int all = e.S.Regions.Count(r => Lore.Regions[r.Id].World == World.Mars && r.Owner != 0); if (e.S.DockRule != DockRule.Toll || h.TollFrom != all || !foe.PaysToll || h.PaysToll || !(Balance.IncomeOf(e.View(0)).Credits > mine + all * .8) || !(Balance.IncomeOf(e.View(1)).Credits < theirs - 1) || !(h.Mood(Color.Silver).Loyalty < silver)) return false;
    var next = Balance.IncomeOf(e.View(0)); double had = h.Credits; e.Resolve(First(e)); if (Math.Abs(h.Credits - had - next.Credits + next.Upkeep) > .01) return false;
    // Whoever takes Phobos starts again with open docks.
    e.S.Regions[Lore.Phobos].Owner = 1; e.Resolve(First(e)); return e.S.DockRule == DockRule.Open && !foe.PaysToll && h.TollFrom == 0;
});
Check("Docks that are closed to all anger the Silvers and give every other House a just cause", () =>
{
    var e = Set(MapSize.Mars, [Lore.Phobos, 5], [8, 10], houses: 3); var h = e.S.Houses[0]; double silver = h.Mood(Color.Silver).Loyalty; e.Resolve(First(e, Dock(DockRule.Closed)));
    if (!e.S.Houses[1].DocksShut || !e.S.Houses[2].DocksShut || h.DocksShut || !e.S.Houses[1].Cause[0] || !e.S.Houses[2].Cause[0] || h.Mood(Color.Silver).Loyalty > silver - Balance.ClosedSilver + 2 || Balance.SellPrice(h) != Balance.ClosedPrice || e.S.Happenings.Count(x => x.Kind == HappeningKind.Docks) != 1) return false;
    var back = Save.Read(Save.Write(e.S)); if (back.DockRule != DockRule.Closed || back.DockMaster != 0 || !back.Houses[0].SellsAlone) return false;
    e.Resolve(First(e, Dock(DockRule.Open))); return !e.S.Houses[1].DocksShut && !e.S.Houses[2].DocksShut && Balance.SellPrice(h) == 1;
});
Check("A match on Mars is about the ArchGovernor's seat, and a larger one about the Sovereign's", () =>
{
    foreach (var m in new[] { MapSize.Mars, MapSize.Core })
        Play(Config(12, 60, 3, map: m), e => { foreach (var n in e.S.Houses.SelectMany(h => h.News)) if (n.Text.Contains(m == MapSize.Mars ? "Sovereign's seat" : "ArchGovernor's seat")) throw new Exception(n.Text); });
    return true;
});

// ---------------------------------------------------------------- the moods of the Rising, and its base

Check("A strike stops all work until somebody listens, a raid plunders, and only a massacre takes the province", () =>
{
    if (Balance.UprisingMood(66, 65) != Uprising.Strike || Balance.UprisingMood(67, 56) != Uprising.Raid || Balance.UprisingMood(70, 20) != Uprising.Massacre || Balance.UprisingMood(100, 50) != Uprising.Massacre) return false;
    var seen = new Dictionary<Uprising, int>();
    for (ulong seed = 1; seed <= 300; seed++)
    {
        var s = Set(MapSize.Mars, [2, 3], [10], 2).S; s.RngState = seed * 97; var e = new Engine(s); var h = s.Houses[0]; h.Mood(Color.Red).Loyalty = (seed % 3) switch { 0 => 25, 1 => 70, _ => 90 }; s.Regions[2].Rising = 76; e.Resolve(First(e));
        if (s.Happenings.FirstOrDefault(x => x is { Kind: HappeningKind.Uprising, Region: 2 }) is not { } up) continue; seen[up.Mood] = seen.GetValueOrDefault(up.Mood) + 1; var v = e.View(0);
        if ((s.Regions[2].Owner == Region.Rebels) != (up is { Mood: Uprising.Massacre, Success: true })) throw new Exception("only a massacre takes the province");
        if (up is { Mood: Uprising.Raid, Success: true } && !h.News.Any(n => n.Text.StartsWith("The raid"))) return false; if (up.Mood != Uprising.Strike) continue;
        // Nobody works, everybody can see it, and the forecast knows it. Relief brings them back in the same turn.
        double idle = Balance.IncomeOf(v).Credits; if (!v.Me.Strikes(2) || v.Regions[2].StrikeEnds < s.Turn || Why(e, new Order(OrderKind.Build) { Region = 2 }) == null) return false;
        var again = new Engine(Save.Read(Save.Write(s))); double had = h.Credits; e.Resolve(First(e)); if (Math.Abs(h.Credits - had - idle + Balance.IncomeOf(v).Upkeep) > .01) return false;
        again.Resolve(First(again, new Order(OrderKind.Relief) { Region = 2 })); if (again.View(0).Me.Strikes(2) || !(Balance.IncomeOf(again.View(0)).Credits > idle + 1)) return false;
    }
    return seen.Count == 3 ? true : throw new Exception(string.Join(", ", seen));
});
Check("Informants can find the hidden base, and no view tells where it is", () =>
{
    int found = 0;
    for (ulong seed = 1; seed <= 80; seed++)
    {
        var e = Engine.NewMatch(Config(seed)); int at = e.S.Base; if (e.S.Regions[at].Owner != Region.Minor || Lore.Regions[at] is not { World: World.Mars, Helium: > 1 }) return false;
        var h = e.S.Houses[0]; h.Watched[at] = 99; var other = System.Text.Json.JsonSerializer.Serialize(e.View(0)); e.S.Base = Enumerable.Range(0, 13).First(r => r != at); if (System.Text.Json.JsonSerializer.Serialize(e.View(0)) != other) throw new Exception("the view knows the base"); e.S.Base = at;
        e.Resolve([[], []]); if (e.S.Houses[1].Decisions.Any(d => d.Key == "base")) return false; if (h.Decisions.Find(d => d.Key == "base") is not { } d) continue; found++; if (d.Region != at) return false;
        h.Credits = 100; double grows = Growth(e), fame = h.Standing; bool storm = seed % 2 == 0; e.Resolve([[new Order(OrderKind.Answer) { Decision = d.Id, Choice = storm ? 0 : 2 }], []]);
        if (storm ? e.S.Base >= 0 || e.View(1).BaseStands || h.Standing < fame + 5 || !e.S.Happenings.Any(x => x.Kind == HappeningKind.Base && x.Region == at) || Growth(e) > grows - .1 : e.S.Base < 0 || e.S.Base == at || !e.View(0).Happenings.Any(x => x is { Kind: HappeningKind.Base, Detail: "terms" } && x.Region == at) || e.View(1).Happenings.Any(x => x.Kind == HappeningKind.Base)) throw new Exception($"seed {seed}, storm {storm}");
    }
    return found is > 0 and < 15;
    static double Growth(Engine e) => Balance.RisingGrowth(null, 3, 0, 4, .1, false, false, 0, e.S.Base >= 0).Sum(x => x.By);
});

// ---------------------------------------------------------------- what a player may know

Check("No view ever leaks what its player should not know", () =>
{
    Parallel.ForEach(sizes, Threads, m => Play(Config(31, 60, Lore.MaxHouses(m), map: m), e =>
    {
        var s = e.S; if (s.Over) return;
        var open = s.Houses.Select(h => h.News.Where(n => n.Turn == s.Turn - 1).Select(n => n.Text).ToHashSet()).Aggregate((a, b) => a.Intersect(b).ToHashSet());
        foreach (var h in s.Houses)
        {
            var v = e.View(h.Seat);
            foreach (var r in s.Regions)
            {
                bool mine = r.Owner == h.Seat, near = s.Links(r.Id).Any(l => s.Regions[l].Owner == h.Seat), watched = h.Watched[r.Id] >= s.Turn; var x = v.Regions[r.Id];
                if (x.Troops != null && !(mine || near || watched || r.Owner == Region.Minor)) throw new Exception($"{m}: garrison of {r.Id}");
                if (x.Rising != null && !(watched || r.Owner == Region.Rebels || mine && s.RisingPublic && r.Rising >= 50)) throw new Exception($"{m}: the Rising in {r.Id}");
                if (x.Favor != r.Favor[h.Seat]) throw new Exception("another House's favor");
            }
            if (v.Rivals.Any(r => r.Circle.Any(p => p.Loyalty != -1)) || v.Scores.Count > 0 || v.Me.SeenEvents.Count > 0) throw new Exception("loyalty, scores or events");
            // Whatever the screen animates must be something that every House has read in the news, or a secret of this House alone.
            foreach (var x in v.Happenings) if (x.Turn != s.Turn - 1 || !(x.Only < 0 ? open.Contains(x.Text) : x.Only == h.Seat && h.News.Any(n => n.Text == x.Text))) throw new Exception("a happening nobody told: " + x);
        }
    }));
    return true;
});
Check("Rival plans stay hidden until they happen", () =>
{
    var e = Set(MapSize.Mars, [0, 1], [10, 11]); var before = e.View(1);
    var text = System.Text.Json.JsonSerializer.Serialize(before); _ = Ai.Decide(e.View(0), 5);
    return System.Text.Json.JsonSerializer.Serialize(e.View(1)) == text && !typeof(PlayerView).GetProperties().Any(p => p.PropertyType == typeof(Order) || typeof(IEnumerable<Order>).IsAssignableFrom(p.PropertyType));
});

// ---------------------------------------------------------------- the public event stream

Check("Battles, claims, duels, truces and falls are reported for the screen", () =>
{
    var e = Set(MapSize.Mars, [5, 8], [4, 10], 12); e.S.Regions[4].Troops = 1; e.S.Regions[4].Forts = 0; e.S.Regions[10].Troops = 0; e.S.Regions[10].Forts = 0; War(e, 0, 1);
    e.Resolve(First(e, new Order(OrderKind.March) { From = 5, Region = 4, Amount = 9 }, new Order(OrderKind.IronRain) { From = 8, Region = 10, Amount = 9 }));
    var h = e.S.Happenings; var v = e.View(0);
    return h.Count == v.Happenings.Count && v.Happenings.SequenceEqual(h) && h.All(x => x.Turn == 1 && v.Me.News.Any(n => n.Text == x.Text))
        && h.Any(x => x is { Kind: HappeningKind.Battle, Region: 4, From: 5, Attacker: 0, Defender: 1, Success: true })
        && h.Any(x => x is { Kind: HappeningKind.IronRain, Region: 10, From: 8, Attacker: 0, Defender: 1, Success: true })
        && h.Any(x => x is { Kind: HappeningKind.Fallen, Defender: 1, Region: -1, From: -1 });
});
Check("The event stream covers every kind, holds one turn only and survives saving", () =>
{
    // Enough matches for the rarest kind: the Guard changes sides in about one match of five, and only where there is a Luna.
    var kinds = new System.Collections.Concurrent.ConcurrentDictionary<HappeningKind, int>();
    Parallel.For(0, 60, Threads, i => Play(Config((ulong)(400 + i), 60, 4, map: sizes[i % 4]), e =>
    {
        foreach (var x in e.S.Happenings)
        {
            kinds.AddOrUpdate(x.Kind, 1, (_, n) => n + 1); int turn = e.S.Over ? e.S.Turn : e.S.Turn - 1;
            if (x.Turn != turn || x.Region < -1 || x.Region >= e.S.Regions.Count || x.From < -1 || x.Attacker < -2 || x.Attacker >= 4 || x.Defender < -2 || x.Defender >= 4 || x.Text == "") throw new Exception(x.ToString());
            if (x.Kind is HappeningKind.Battle or HappeningKind.IronRain && (x.From < 0 || x.Attacker < 0 || !x.Text.Contains(Lore.InText(x.From)))) throw new Exception(x.ToString());
        }
        if (e.S.Turn == 20 && !Save.Read(Save.Write(e.S)).Happenings.SequenceEqual(e.S.Happenings)) throw new Exception("not saved");
        // The history of the match: one entry for every turn, with the provinces as they are now in the last one.
        var past = e.S.History; if (past.Count != e.S.Turn + (e.S.Over ? 1 : 0) || past[^1].Held[1] != e.S.Regions.Count(r => r.Owner == 1) || past[^1].Held[^1] != e.S.Regions.Count(r => r.Owner == Region.Rebels)) throw new Exception("history");
        if (e.S.Turn == 20 && Save.Read(Save.Write(e.S)).History.Count != past.Count) throw new Exception("history not saved");
    }));
    var unseen = Enum.GetValues<HappeningKind>().Where(k => !kinds.ContainsKey(k)).ToList();
    return unseen.Count == 0 ? true : throw new Exception("never seen: " + string.Join(", ", unseen));
});

RealmTests.Run(Check);
MemoryTests.Run(Check);
RivalsTests.Run(Check);
PersonsTests.Run(Check);
CounselTests.Run(Check);

// ---------------------------------------------------------------- bugs and exploits that were fixed

Check("A claimant cannot hide behind a truce", () =>
{
    var e = Set(MapSize.Mars, [0, 1, 2, 3, 4, 5, 6, 7], [10, 11]); var (a, b) = (e.S.Houses[0], e.S.Houses[1]);
    a.Relations[1] = b.Relations[0] = Relation.Truce; a.TruceEnds[1] = b.TruceEnds[0] = 30;
    e.Resolve(First(e, new Order(OrderKind.PressClaim)));
    if (!a.Claiming || a.Relations[1] != Relation.Peace || b.Relations[0] != Relation.Peace || !b.Cause[0]) return false;
    War(e, 0, 1); e.AcceptTruce(0, 1); // an offer that was already on the table
    return a.Relations[1] == Relation.War && Checker.Problem(e.View(0), [], new Order(OrderKind.OfferTruce) { House = 1 }) != null && Checker.Problem(e.View(1), [], new Order(OrderKind.OfferTruce) { House = 0 }) != null;
});
Check("Rivals get as many full turns to stop a claim as the news says", () =>
{
    foreach (int turns in new[] { 20, 40, 80, 150 })
    {
        var e = Set(MapSize.Mars, [0, 1, 2, 3, 4, 5, 6, 7, 8, 9], [10, 11], 30, turns: turns); int hold = Balance.ClaimHold(e.S.Config), answers = 0;
        e.Resolve(First(e, new Order(OrderKind.PressClaim)));
        if (!e.S.Houses[0].Claiming || e.S.Houses[0].ClaimTurns != 0 || !e.S.Happenings.Any(x => x.Kind == HappeningKind.Claimed && x.Text.Contains($"in {hold} turns"))) return false;
        while (!e.S.Over) { foreach (var r in e.S.Regions) r.Rising = 0; e.Resolve(First(e)); answers++; }
        if (answers != hold || e.S.Outcome != Outcome.Claim) throw new Exception($"{turns} turns: {answers} answers, {hold} promised, {e.S.Outcome}");
    }
    return true;
});
Check("A champion cannot be sent out every turn", () =>
{
    var e = Set(MapSize.Mars, [0], [10]); var duel = new Order(OrderKind.Duel) { House = 1 }; e.Resolve(First(e, duel));
    int ready = e.S.Houses[0].DuelReady; if (ready < 4 || Why(e, duel) == null) return false;
    while (e.S.Turn < ready) e.Resolve(First(e)); return Why(e, duel) == null;
});
Check("Answers that cost something must be paid for, and the last answer is always free", () =>
{
    if (Events.All.Any(x => x.Options[^1].Price != default)) return false;
    var e = Set(MapSize.Mars, [0], [10]); var h = e.S.Houses[0]; h.Decisions.Add(new Decision { Id = 900, Key = "barracks" }); h.Credits = 14;
    var pay = new Order(OrderKind.Answer) { Decision = 900, Choice = 0 }; if (Why(e, pay) != "Not enough credits.") return false;
    h.Credits = 27; return Why(e, pay) == null && Why(e, new Order(OrderKind.Favor) { Color = Color.Gold }, pay) == null && Why(e, new Order(OrderKind.Relief) { Region = 0 }, pay) == "Not enough credits.";
});
Check("Moving the same people back and forth earns no loyalty", () =>
{
    var e = Set(MapSize.Mars, [0], [10]); var c = e.S.Houses[0].Circle; foreach (var p in c) { p.Loyalty = 50; p.Trait = Trait.Devoted; p.Wants = Office.Heir; }
    var one = c.First(p => p.Office == Office.Imperator);
    for (int i = 0; i < 6; i++) e.Resolve(First(e, new Order(OrderKind.Appoint) { Person = one.Id, Office = i % 2 == 0 ? Office.Heir : Office.Imperator }));
    return one.Loyalty <= 50 && c.All(p => p.Loyalty <= 50);
});
Check("When someone else is faster, courting is refunded", () =>
{
    int refunds = 0;
    for (ulong seed = 1; seed < 9; seed++)
    {
        var s = Set(MapSize.Mars, [2], [7]).S; s.RngState = seed * 97; var e = new Engine(s); e.S.Regions[3].Favor[0] = e.S.Regions[3].Favor[1] = 99; double cost = Balance.PriceOf(e.S.Houses[0], new Order(OrderKind.Court)).Influence;
        var o = new Order(OrderKind.Court) { Region = 3 }; e.Resolve([[o], [o]]);
        int loser = 1 - e.S.Regions[3].Owner; if (loser is not (0 or 1)) return false; if (loser == 0) refunds++;
        var h = e.S.Houses[loser]; double income = Balance.IncomeOf(e.View(loser)).Influence; if (Math.Abs(h.Influence - 300 - income) > .5) throw new Exception($"{h.Influence}, income {income}, cost {cost}");
    }
    return refunds is > 0 and < 8; // and neither seat is always first
});
Check("Parley, rewards and bribes are refunded when their target is gone", () =>
{
    int parleys = 0, rewards = 0, bribes = 0; bool Told(House h) => h.News.Any(n => n.Text.EndsWith("What you paid has been returned."));
    for (ulong seed = 1; seed < 40; seed++)
    {
        Engine Again(GameState s) { s.RngState = seed * 97; return new Engine(s); }
        // Both parley with the same rebels. Whoever comes second must have paid nothing, and only then.
        var e = Again(Set(MapSize.Mars, [2], [7]).S); e.S.Regions[3].Owner = Region.Rebels; foreach (var h in e.S.Houses) h.Mood(Color.Red).Loyalty = 95;
        var o = new Order(OrderKind.Parley) { Region = 3 }; e.Resolve([[o], [o]]); int first = e.S.Regions[3].Owner;
        if (first < 0) { if (e.S.Houses.Any(Told)) return false; }
        else foreach (var h in e.S.Houses)
        {
            double paid = 300 + Balance.IncomeOf(e.View(h.Seat)).Influence - h.Influence, price = Balance.PriceOf(h, o).Influence;
            if (Math.Abs(paid - (Told(h) ? 0 : price)) > .5 || Told(h) && h.Seat == first) throw new Exception($"parley, seed {seed}: paid {paid} of {price}"); if (Told(h)) parleys++;
        }
        // The Heir of House 1 may die in a duel on the turn when one House rewards them and the other bribes them.
        e = Again(Set(MapSize.Mars, [2], [7]).S); var heir = e.S.Houses[1].Holder(Office.Heir)!; heir.Blade = -20; e.S.Houses[1].Decisions.Add(new Decision { Id = 900, Key = "duel", FromHouse = 0 });
        e.Resolve([[new Order(OrderKind.Suborn) { House = 1, Person = heir.Id }], [new Order(OrderKind.Answer) { Decision = 900 }, new Order(OrderKind.Reward) { Person = heir.Id }]]);
        bool dead = e.S.Houses[1].Circle.All(p => p.Id != heir.Id); if (e.S.Houses.Any(h => Told(h) != dead)) throw new Exception($"seed {seed}: dead {dead}"); if (!dead) continue;
        if (Math.Abs(e.S.Houses[1].Influence - 300 - Balance.IncomeOf(e.View(1)).Influence) > .5 || Math.Abs(e.S.Houses[0].Influence - 300 - Balance.Stakes(Balance.ToTheDeath).Influence - Balance.IncomeOf(e.View(0)).Influence) > .5) throw new Exception($"seed {seed}: not all came back"); rewards++; bribes++;
    }
    return parleys > 0 && rewards > 0 && bribes > 0;
});
Check("Duels are answered in a random order, so no seat always goes first", () =>
{
    int zero = 0; const int n = 60;
    for (ulong seed = 1; seed <= n; seed++)
    {
        var s = Set(MapSize.Luna, [2], [7], houses: 3).S; s.RngState = seed * 97; var e = new Engine(s);
        for (int i = 0; i < 2; i++) s.Houses[i].Decisions.Add(new Decision { Id = 900 + i, Key = "duel", FromHouse = 2 });
        e.Resolve([[new Order(OrderKind.Answer) { Decision = 900 }], [new Order(OrderKind.Answer) { Decision = 901 }], []]);
        var duels = e.S.Happenings.Where(x => x.Kind == HappeningKind.Duel).ToList(); if (duels.Count != 2) return false; if (duels[0].Defender == 0) zero++;
    }
    return zero is > n / 4 and < n * 3 / 4;
});
Check("The chance to win a duel that the screen shows is the real one", () =>
{
    foreach (var (mine, theirs) in new[] { (5, 5), (8, 5), (3, 7), (9, 1) })
    {
        var s = Set(MapSize.Mars, [2], [7]).S; int won = 0; const int n = 4000; for (int i = 0; i < 2; i++) s.Houses[i].Holder(Office.Heir)!.Blade = i == 0 ? mine : theirs;
        double chance = Balance.DuelChance(s.Houses[0].Id, s.Houses[0].Holder(Office.Heir)!, s.Houses[1].Id, s.Houses[1].Holder(Office.Heir)!);
        var e = new Engine(s); for (int i = 0; i < n; i++) { foreach (var h in s.Houses) h.Holder(Office.Heir)!.Blade = h.Seat == 0 ? mine : theirs; e.FightDuel(0, 1); if (s.Happenings[^1].Success) won++; }
        if (Math.Abs(won / (double)n - chance) > .03) throw new Exception($"{mine} against {theirs}: {chance:0.00} promised, {won / (double)n:0.00} happened");
    }
    return true;
});
Check("A duel to a yield costs nobody their life, and a lancer of another family takes the place of the dead", () =>
{
    var s = Set(MapSize.Mars, [2], [7]).S; var e = new Engine(s); var (a, b) = (s.Houses[0].Holder(Office.Heir)!, s.Houses[1].Holder(Office.Heir)!); (a.Blade, b.Blade) = (30, 1); double fame = s.Houses[0].Standing;
    if (Why(e, new Order(OrderKind.Duel) { House = 1, Choice = 2 }) == null) return false; e.Resolve(First(e, new Order(OrderKind.Duel) { House = 1, Choice = Balance.ToAYield })); if (s.Houses[1].Decisions.Single().Key != "yield") return false;
    e.FightDuel(0, 1, Balance.ToAYield); if (s.Houses[1].Holder(Office.Heir) != b || s.Houses[0].Standing > fame + 6) return false; e.FightDuel(0, 1); var next = s.Houses[1].Holder(Office.Heir)!;
    return next != b && Lore.Names(s.Houses[1].Id).Contains(next.Name.Split(' ')[0]) && Lore.Families.Contains(next.Name.Split(" au ")[1]) && s.Houses[0].Holder(Office.Heir) == a;
});
Check("Offers of a House that falls disappear with it", () =>
{
    var e = Set(MapSize.Luna, [0], [10], houses: 3); War(e, 0, 1); e.S.Regions[10].Owner = Region.Minor;
    e.Resolve([[], [new Order(OrderKind.OfferTruce) { House = 0 }, new Order(OrderKind.Duel) { House = 2 }], []]);
    return !e.S.Houses[1].Alive && e.S.Houses.All(h => h.Decisions.All(d => d.FromHouse != 1));
});
Check("An unpaid army goes home instead of staying for free", () =>
{
    var e = Set(MapSize.Mars, [0], [10], 100); e.S.Houses[0].Credits = 0; var income = Balance.IncomeOf(e.View(0)); e.Resolve(First(e)); if (e.S.Houses[0].Credits != 0 || e.S.Regions[0].Troops != 100 - Balance.Deserters(income.Upkeep - income.Credits)) return false;
    for (int i = 0; i < 6; i++) e.Resolve(First(e)); return e.S.Regions[0].Troops is > 15 and < 45;
});
Check("After a failed attack the news says what it cost", () =>
{
    var e = Set(MapSize.Mars, [0], [10], 3); var h = e.S.Houses[0]; foreach (var m in h.Moods) m.Fear = 50; e.S.Regions[1].Troops = 40; double before = h.Standing;
    e.Resolve(First(e, new Order(OrderKind.March) { From = 0, Region = 1, Amount = 3 }));
    return h.Moods.All(m => m.Fear > 48) && h.Standing < before && h.News.Any(n => n.Kind == NewsKind.Bad && n.Text.EndsWith("The defeat costs you 4 standing and 5 Gray loyalty."));
});
Check("When a House falls, the survivors are no longer at war with it", () =>
{
    var e = Set(MapSize.Luna, [0], [10], houses: 3); War(e, 0, 1); War(e, 1, 2); e.S.Regions[10].Owner = Region.Minor; e.Resolve(First(e));
    return !e.S.Houses[1].Alive && e.S.Houses.All(h => !h.Relations.Contains(Relation.War)) && !e.S.Over;
});
Check("When both sides declare war at once, neither is shamed", () =>
{
    var e = Set(MapSize.Mars, [0], [10]); e.Resolve([[new Order(OrderKind.DeclareWar) { House = 1 }], [new Order(OrderKind.DeclareWar) { House = 0 }]]);
    return e.S.Houses[0].Relations[1] == Relation.War && e.S.Houses[0].Standing > 55 && e.S.Houses[1].Standing > 55 && e.S.Happenings.Count(x => x.Kind == HappeningKind.WarDeclared) == 1;
});
Check("Beaten columns return to the nearest province, not across the Solar System", () =>
{
    var e = Set(MapSize.System, [0, Lore.Enceladus, Lore.Titan], [Lore.Iapetus]); e.S.Regions[Lore.Iapetus].Troops = 40; War(e, 0, 1); e.S.Regions[0].Troops = 0; e.S.Regions[Lore.Titan].Troops = 0;
    e.Resolve([[new Order(OrderKind.March) { From = Lore.Enceladus, Region = Lore.Iapetus, Amount = 10 }], [new Order(OrderKind.March) { From = Lore.Iapetus, Region = Lore.Enceladus, Amount = 10 }]]);
    return e.S.Regions[0].Troops == 0 && e.S.Regions[Lore.Enceladus].Troops + e.S.Regions[Lore.Titan].Troops > 0;
});
Check("A broken client cannot stall or crash the host", () =>
{
    var e = Set(MapSize.Mars, [0], [10]); var flood = Enumerable.Repeat(new Order(OrderKind.DeclareWar) { House = 1 }, 100_000).ToList();
    var watch = System.Diagnostics.Stopwatch.StartNew(); e.Resolve([flood, [null!, new Order(OrderKind.Reform) { Key = null! }, new Order(OrderKind.March) { From = 10, Region = 8, Amount = int.MaxValue }, new Order(OrderKind.Sell) { Amount = int.MinValue }]]);
    e.Resolve([null!]); return watch.ElapsedMilliseconds < 1000 && e.S.Turn == 3 && e.S.Regions[10].Troops <= 10;
});
Check("The same order cannot be given twice for double effect", () =>
{
    var e = Set(MapSize.Mars, [0, 5], [10]); e.S.Regions[2].Owner = Region.Rebels; var v = e.View(0); War(e, 0, 1); e.S.Houses[0].Decisions.Add(new Decision { Id = 901, Key = "song" });
    Order[] all = [new(OrderKind.Favor) { Color = Color.Red }, new(OrderKind.SetQuota) { Quota = Quota.Brutal }, new(OrderKind.Recruit) { Region = 0, Amount = 5 }, new(OrderKind.Build) { Region = 0 }, new(OrderKind.Informants) { Region = 3 }, new(OrderKind.Relief) { Region = 0 },
        new(OrderKind.Court) { Region = 1 }, new(OrderKind.Parley) { Region = 2 }, new(OrderKind.IronRain) { From = 5, Region = 10, Amount = 4 }, new(OrderKind.Reward) { Person = v.Me.Circle[0].Id }, new(OrderKind.Suborn) { House = 1, Person = e.S.Houses[1].Circle[0].Id },
        new(OrderKind.Duel) { House = 1 }, new(OrderKind.OfferTruce) { House = 1 }, new(OrderKind.Sell) { Amount = 20 }, new(OrderKind.Reform) { Key = "lungs" }, new(OrderKind.Answer) { Decision = 901 }];
    foreach (var o in all) if (Why(e, o) != null) throw new Exception($"{o.Kind}: {Why(e, o)}"); else if (Why(e, o, o) == null) throw new Exception($"{o.Kind} twice");
    return true;
});

// ---------------------------------------------------------------- captured ships, duels in rounds, lancers without a name

/// Two Houses at war whose fleets lie over the same world, with one province each there and one elsewhere.
Engine Meeting(ulong seed) { var s = Set(MapSize.Core, [5, Lore.Africa], [0, Lore.Asia], turns: 60).S; s.RngState = seed * 97; var e = new Engine(s); War(e, 0, 1); foreach (var h in s.Houses) { h.Orbit = World.Mars; h.RainReady = 0; h.Holder(Office.Imperator)!.Command = 7; } return e; }
Order Meet(int choice) => new(OrderKind.Fleet) { World = World.Mars, House = 1, Choice = choice };
Check("Guns, boarding and voices succeed as often as the button promises", () =>
{
    foreach (int way in new[] { Balance.Shell, Balance.Board, Balance.Speak })
    {
        int won = 0; const int n = 500; double chance = 0;
        for (ulong seed = 1; seed <= n; seed++)
        {
            var e = Meeting(seed); var (h, foe) = (e.S.Houses[0], e.S.Houses[1]); h.Prizes = 1; h.Mood(Color.Red).Loyalty = 70; foe.Mood(Color.Red).Loyalty = 30; foe.Mood(Color.Blue).Loyalty = 50; e.S.Regions[0].Troops = 9; h.Watched[0] = 99; var v = e.View(0); var r = v.Rival(1)!; double guns = Balance.FleetChance(v, r);
            var (least, most) = Balance.SpeakGuess(v, r); double truth = Balance.SpeakChance(Balance.Crew(h), Balance.Crew(foe)); if (r.Crew == null || truth < least || truth > most) throw new Exception($"{truth} is not between {least} and {most}");
            chance = way switch { Balance.Board => Balance.BoardChance(guns), Balance.Speak => truth, _ => guns }; double gold = h.Mood(Color.Gold).Loyalty; e.Resolve(First(e, Meet(way)));
            var x = e.S.Happenings.Single(x => x.Kind == HappeningKind.Fleet); if (x.Success) won++; bool ship = x.Success && way != Balance.Shell;
            if (h.Prizes != (ship ? 2 : 1) || x.Detail != (way switch { Balance.Board => "board", Balance.Speak => "speak", _ => "shell" }) + (ship ? " ship" : "") || (x.Success ? foe : h).RainReady <= e.S.Turn || foe.Orbit != (x.Success ? World.Earth : World.Mars)) throw new Exception($"{x} with {h.Prizes} ships");
            if (way == Balance.Speak && h.Mood(Color.Gold).Loyalty > gold - Balance.SpeakGold + 2) throw new Exception("the Golds did not mind");
        }
        if (Math.Abs(won / (double)n - chance) > .07) throw new Exception($"way {way}: {won / (double)n:0.00} instead of {chance:0.00}");
    }
    return true;
});
Check("A fleet can only be attacked over the same world, in war, and while neither side refits", () =>
{
    var e = Meeting(1); var (h, foe) = (e.S.Houses[0], e.S.Houses[1]); var o = Meet(Balance.Board); if (Why(e, o) != null || Why(e, o, o) == null || Why(e, o with { Choice = 7 }) == null || Why(e, o with { House = 0 }) == null || Why(e, o with { House = 9 }) == null) return false;
    foe.Orbit = World.Earth; if (Why(e, o) == null) return false; foe.Orbit = World.Mars; foe.RainReady = 9; if (Why(e, o) == null) return false; foe.RainReady = 0; h.RainReady = 9; if (Why(e, o) == null) return false; h.RainReady = 0;
    h.Relations[1] = foe.Relations[0] = Relation.Peace; return Why(e, o) != null && Why(e, o, new Order(OrderKind.DeclareWar) { House = 1 }) == null;
});
Check("Nobody crews more than three captured ships, they help in battle and in an Iron Rain, and unhappy Blues fly home with them", () =>
{
    var e = Meeting(3); var h = e.S.Houses[0]; double Fuel() => Balance.PriceOf(e.View(0).Me, new Order(OrderKind.IronRain) { From = 5, Region = 0, Amount = 5 }).Helium; double chance = Balance.FleetChance(e.View(0), e.View(0).Rival(1)!), fuel = Fuel();
    h.Prizes = 3; if (Math.Abs(Balance.FleetChance(e.View(0), e.View(0).Rival(1)!) - chance - 3 * Balance.PrizeEdge) > .001 || Fuel() > fuel * .75) return false;
    for (ulong seed = 1; seed < 30; seed++) { var x = Meeting(seed); x.S.Houses[0].Prizes = 3; x.Resolve(First(x, Meet(Balance.Board))); if (x.S.Houses[0].Prizes > 3) return false; }
    for (int i = 0; i < 15; i++) e.Resolve(First(e)); if (h.Prizes != 3) return false; for (int i = 0; i < 25; i++) { h.Mood(Color.Blue).Loyalty = 20; e.Resolve(First(e)); } return h.Prizes < 3;
});
Check("Chosen stances win a duel as often as the screen says, and every round can be read afterwards", () =>
{
    foreach (var (plan, other) in new[] { ("", ""), ("HHH", "BBB"), ("LBH", ""), ("", "HLB"), ("LLL", "HLB") })
    {
        int won = 0; const int n = 1500; var s = Set(MapSize.Mars, [2], [7]).S; var e = new Engine(s); var (a, b) = (s.Houses[0], s.Houses[1]); double chance = 0;
        for (int i = 0; i < n; i++)
        {
            a.Holder(Office.Heir)!.Blade = 6; b.Holder(Office.Heir)!.Blade = 7; chance = Balance.DuelChance(a.Id, a.Holder(Office.Heir)!, b.Id, b.Holder(Office.Heir)!, plan, other); a.Stances = plan; e.FightDuel(0, 1, Balance.ToAYield, other);
            var x = s.Happenings[^1]; var d = Duels.Read(x.Detail) ?? throw new Exception(x.Detail); if (x.Success) won++;
            if (d.Won.Length is < 2 or > 3 || d.Won.Count(c => c == '1') == 2 != x.Success || d.End != "yield" || plan != "" && d.Challenger != plan || other != "" && d.Defender != other) throw new Exception(x.ToString());
        }
        if (Math.Abs(won / (double)n - chance) > .045) throw new Exception($"{plan} against {other}: {won / (double)n:0.00} instead of {chance:0.00}");
    }
    return true;
});
Check("Mercy spares a life, and a death is a just cause for war", () =>
{
    foreach (bool mercy in new[] { true, false }) foreach (int strong in new[] { 0, 1 })
    {
        var e = Set(MapSize.Mars, [2], [7]); var s = e.S; foreach (var h in s.Houses) h.Holder(Office.Heir)!.Blade = h.Seat == strong ? 30 : 1; var loser = s.Houses[1 - strong]; var champion = loser.Holder(Office.Heir)!; double loyal = champion.Loyalty = 60;
        e.Resolve(First(e, new Order(OrderKind.Duel) { House = 1, Choice = Balance.ToTheDeath, Stances = "HLB", Mercy = mercy })); var d = s.Houses[1].Decisions.Single(x => x.Key == "duel");
        // Whoever is challenged sees neither the stances nor whether mercy is planned.
        var v = e.View(1); if (v.Rival(0) is not { } r || Save.Write(e.S).Length == 0 || v.Me.Stances != "" || System.Text.Json.JsonSerializer.Serialize(r).Contains("HLB")) return false;
        e.Resolve([[], [new Order(OrderKind.Answer) { Decision = d.Id, Choice = 0, Stances = "LLL", Mercy = mercy }]]);
        var end = Duels.Read(s.Happenings.Last(x => x.Kind == HappeningKind.Duel).Detail)!; if (end.Challenger != "HLB" || end.Defender != "LLL" || end.End != (mercy ? "mercy" : "death")) return false;
        if (mercy != (loser.Holder(Office.Heir) == champion) || loser.Cause[strong] == mercy || mercy && champion.Loyalty >= loyal) return false;
    }
    var bad = Set(MapSize.Mars, [2], [7]); return Why(bad, new Order(OrderKind.Duel) { House = 1, Stances = "HL" }) != null && Why(bad, new Order(OrderKind.Duel) { House = 1, Stances = "HLX" }) != null && Why(bad, new Order(OrderKind.Duel) { House = 1, Stances = null! }) != null;
});
Person Stranger() => new() { Id = 7001, Name = $"{Lore.Strangers[0]} au {Lore.Nobodies[0]}", Office = Office.Heir, Wants = Office.Heir, Trait = Trait.Devoted, Command = 5, Cunning = 5, Blade = 9, Loyalty = 65, Sworn = true };
Check("A lancer who may stay waits for an office, steps in for the dead, and can be appointed", () =>
{
    var e = Set(MapSize.Mars, [2], [7]); var s = e.S; var h = s.Houses[0]; h.Decisions.Add(new Decision { Id = 900, Key = "oath", Someone = Stranger() }); double gold = h.Mood(Color.Gold).Loyalty; e.Resolve(First(e, new Order(OrderKind.Answer) { Decision = 900, Choice = 0 }));
    if (h.Lancer is not { } p || h.Mood(Color.Gold).Loyalty > gold - Balance.OathGold + 2 || !s.Happenings.Any(x => x.Kind == HappeningKind.Oath) || e.View(1).Rival(0)!.Lancer is not { Loyalty: -1 }) return false;
    var back = Save.Read(Save.Write(s)); if (back.Houses[0].Lancer?.Name != p.Name) return false;
    var heir = h.Holder(Office.Heir)!; if (Why(e, new Order(OrderKind.Reward) { Person = p.Id }) != null) return false; e.Resolve(First(e, new Order(OrderKind.Appoint) { Person = p.Id, Office = Office.Heir })); if (h.Holder(Office.Heir) != p || h.Lancer != heir || h.Circle.Count != 3) return false;
    p.Blade = 1; s.Houses[1].Holder(Office.Heir)!.Blade = 30; e.FightDuel(0, 1); if (h.Holder(Office.Heir) != heir || h.Lancer != null || h.Circle.Count != 3) return false;
    h.Lancer = Stranger(); h.Lancer.Loyalty = Balance.Breaking; h.Lancer.Trait = Trait.Proud; for (int i = 0; i < 4; i++) e.Resolve(First(e)); return h.Lancer == null;
});
Check("A lancer who is sent away may kneel to a rival, but only once", () =>
{
    int passed = 0; const int n = 200;
    for (ulong seed = 1; seed <= n; seed++)
    {
        var s = Set(MapSize.Mars, [2], [7]).S; s.RngState = seed * 31; foreach (var x in s.Houses) x.OathReady = 99; var e = new Engine(s); s.Houses[0].Decisions.Add(new Decision { Id = 900, Key = "oath", Someone = Stranger() }); e.Resolve(First(e, new Order(OrderKind.Answer) { Decision = 900, Choice = 1 })); if (s.Houses[0].Lancer != null) return false;
        if (s.Houses[1].Decisions.FirstOrDefault(d => d.Key == "oath") is not { } d) continue; passed++; if (d.FromHouse != 0 || d.Someone?.Id != 7001) return false;
        e.Resolve([[], [new Order(OrderKind.Answer) { Decision = d.Id, Choice = 1 }]]); if (s.Houses.Any(h => h.Lancer != null || h.Decisions.Any(x => x.Key == "oath"))) return false;
    }
    return Math.Abs(passed / (double)n - Balance.OathPasses) < .12;
});

// ---------------------------------------------------------------- where the parts of version 0.5 meet

Person Kneeling() => new() { Id = 4000, Name = "Someone au Nowhere", Command = 9, Cunning = 4, Blade = 4, Loyalty = 65, Sworn = true };
Check("A guest keeps the office: no lancer takes it, not even in the turn in which the guest leaves, and nobody fights in their place", () =>
{
    var e = Set(MapSize.Mars, [2], [7]); var (h, foe) = (e.S.Houses[0], e.S.Houses[1]); h.Lancer = Kneeling(); var guest = h.Holder(Office.Heir)!; var raise = new Order(OrderKind.Appoint) { Person = 4000, Office = Office.Heir };
    if (Why(e, raise) != null) return false; h.Decisions.Clear(); foe.Decisions.Clear(); War(e, 0, 1); foe.Decisions.Add(new Decision { Id = 900, Key = "guest", FromHouse = 0, Person = guest.Id });
    e.Resolve([[raise], [new Order(OrderKind.Answer) { Decision = 900, Choice = 0 }]]);
    if (guest.GuestOf != 1 || h.Circle.Count != 3 || h.Lancer?.Id != 4000 || h.Holder(Office.Heir) != null || Why(e, raise) == null || Why(e, new Order(OrderKind.Reward) { Person = guest.Id }) == null) return false;
    // Whoever is called out while the champion is away can only refuse, and a plan for a duel does not wait for the next one.
    double fame = h.Standing; foe.Stances = "HHH"; e.FightDuel(1, 0); if (h.Standing >= fame || !foe.Cause[0] || foe.Stances != "" || guest.GuestOf != 1) return false;
    // A lancer in waiting steps in for a guest who never comes home.
    h.Relations[1] = foe.Relations[0] = Relation.Truce; h.TruceEnds[1] = foe.TruceEnds[0] = 30; e.Resolve([[], [new Order(OrderKind.SendHome) { Person = guest.Id, Choice = Balance.GuestDead }]]);
    return h.Lancer == null && h.Circle.Count == 3 && h.Holder(Office.Heir)?.Id == 4000 && h.Relations[1] == Relation.War;
});
Check("A bent story hides a lost battle, but no broken word and no dead guest", () =>
{
    int told = 0; double saved = 0;
    for (ulong seed = 1; seed <= 40; seed++)
    {
        var e = new Engine(Set(MapSize.Mars, [2, 5], [7]).S); e.S.RngState = seed * 53; var (h, foe) = (e.S.Houses[0], e.S.Houses[1]); h.Relations[1] = foe.Relations[0] = Relation.Truce; h.TruceEnds[1] = foe.TruceEnds[0] = 30;
        var bend = new Order(OrderKind.Screens) { Key = Balance.Bend }; var war = new Order(OrderKind.DeclareWar) { House = 1, Choice = Balance.BreakTruce }; if (Why(e, war) != null || Why(e, bend, war) != null) throw new Exception(Why(e, war) ?? Why(e, bend, war));
        e.Resolve(First(e, war, bend)); if (e.S.Happenings.Any(x => x.Kind == HappeningKind.Screens && x.Success)) throw new Exception("a broken word was bent"); if (h.News.Any(n => n.Text.StartsWith("There was nothing"))) told++;
        var s = Set(MapSize.Mars, [5], [4]); s.S.RngState = seed * 53; s.S.Regions[4].Troops = 60; War(s, 0, 1); s.Resolve(First(s, new Order(OrderKind.March) { From = 5, Region = 4, Amount = 9 }, bend)); if (s.S.Happenings.Any(x => x is { Kind: HappeningKind.Screens, Success: true })) saved++;
    }
    return told == 40 && saved > 20 ? true : throw new Exception($"{told} told, {saved} saved");
});
Check("House Raa rides in no Triumph, and a fleet that is stopped gets back what it paid", () =>
{
    var e = Set(MapSize.Mars, [5], [4]); (e.S.Houses[0].Id, e.S.Houses[1].Id) = (HouseId.Raa, HouseId.Lune); War(e, 0, 1); e.S.Regions[4].Troops = 0; e.S.Regions[4].Forts = 0; e.Resolve(First(e, new Order(OrderKind.March) { From = 5, Region = 4, Amount = 9 }));
    if (e.S.Regions[4].Owner != 0 || e.S.Houses[0].TriumphAt != -1) return false;
    // Both fleets attack in the same turn. Whoever is beaten first pays nothing for the order that never happened, wherever the fleet is now.
    for (ulong seed = 1; seed < 40; seed++)
    {
        var x = Meeting(seed); x.S.Houses[0].Prizes = 3; var late = new Order(OrderKind.Fleet) { World = World.Earth }; double fuel = Balance.PriceOf(x.S.Houses[1], late).Helium, had = x.S.Houses[1].Helium, dug = Balance.IncomeOf(x.View(1)).Helium;
        x.Resolve([[Meet(Balance.Shell)], [late]]); if (x.S.Houses[1].News.All(n => !n.Text.Contains("because it was beaten first"))) continue; return Math.Abs(x.S.Houses[1].Helium - had - dug) < 1.5;
    }
    return false;
});
Check("Docks that a House has closed leave the road to the Rim open, and the toll of the Belt is not the toll of Phobos", () =>
{
    var e = Set(MapSize.System, [Lore.Phobos, Lore.Hildas], [Lore.Agea, Lore.Io], turns: 80); var (h, foe) = (e.S.Houses[0], e.S.Houses[1]); foe.Orbit = World.Mars; e.Resolve(First(e, new Order(OrderKind.Docks) { Region = Lore.Phobos, Choice = (int)DockRule.Closed }));
    if (!foe.DocksShut || foe.PaysToll || !h.SellsAlone || foe.Rest != 0 || !foe.Cause[0]) return false; var fly = new Order(OrderKind.Fleet) { World = World.Belt }; double closed = Balance.PriceOf(foe, fly).Credits;
    e.Resolve(First(e, new Order(OrderKind.Docks) { Region = Lore.Phobos, Choice = (int)DockRule.Toll })); if (foe.DocksShut || !foe.PaysToll || h.SellsAlone || h.TollFrom < 1) return false;
    return closed > 0 && Math.Abs(Balance.PriceOf(foe, fly).Credits - closed) < .01 && Balance.PriceOf(h, fly).Credits == 0;
});

// ---------------------------------------------------------------- the computer opponent and whole matches

Check("Computer Houses only give orders that are allowed, at every difficulty", () =>
{
    Parallel.For(0, 20, Threads, i => { var e = Engine.NewMatch(Config((ulong)(700 + i), 60, 4, Level.All[i % 5].Difficulty, sizes[i % 4])); while (!e.S.Over) { foreach (var h in e.S.Houses) { var v = e.View(h.Seat); var q = new List<Order>(); foreach (var o in Ai.Decide(v, 9)) { if (Checker.Problem(v, q, o) is { } p) throw new Exception($"{o}: {p}"); q.Add(o); } } e.Resolve(AllAi(e)); } });
    return true;
});
Check("A stronger difficulty plays better, not just richer", () =>
{
    // Both sides earn the same here. On larger maps Fair Houses would also spare the others, because all of them count as people. One House uses the other skill against three equals, where an even share would be 25%.
    // Only the quick planner of Harsh is asked here, because looking ahead takes too long for so many matches. A small number of them would only measure luck.
    int harsh = 0, gentle = 0; const int n = 1000;
    Parallel.For(0, 2 * n, Threads, i =>
    {
        var c = Config((ulong)(9000 + i / 2), 40, 4); c.Seats = c.Seats.Select(x => x with { Human = true }).ToList(); var e = Engine.NewMatch(c); var one = i % 2 == 0 ? Difficulty.Harsh : Difficulty.Gentle;
        while (!e.S.Over) e.Resolve(e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), c.Seed, h.Seat == 0 ? one : Difficulty.Fair)).ToList());
        if (e.S.Winner == 0) { if (i % 2 == 0) Interlocked.Increment(ref harsh); else Interlocked.Increment(ref gentle); }
    });
    return harsh > n * .28 && gentle < n * .15 ? true : throw new Exception($"Harsh wins {harsh} of {n}, Gentle {gentle} of {n}");
});
Check("A match can be finished on every level, and goes on the same after loading", () =>
{
    // Here the Houses think as they do in the game, looking ahead where the level says so.
    foreach (var l in Level.All)
    {
        var c = Config(77, 15, 3, l.Difficulty); c.Seats[0] = c.Seats[0] with { Human = true }; var e = Engine.NewMatch(c);
        while (!e.S.Over)
        {
            List<IReadOnlyList<Order>> Turn(Engine x, int threads) => [.. x.S.Houses.Select(h => h.Human ? Players.Decide(Player.Careful, x.View(h.Seat), c.Seed) : Rivals.Decide(x.View(h.Seat), c.Seed, threads))];
            var all = Turn(e, 4); foreach (var h in e.S.Houses) { var q = new List<Order>(); foreach (var o in all[h.Seat]) if (Checker.Problem(e.View(h.Seat), q, o) is { } p) throw new Exception($"{l.Name}: {o}: {p}"); else q.Add(o); }
            if (e.S.Turn == 7) { string text = Save.Write(e.S); if (!text.Contains($"\"Difficulty\":\"{l.Name}\"")) throw new Exception($"{l.Name} is not in the save"); var again = Turn(new Engine(Save.Read(text)), 1); if (!all.Zip(again).All(x => x.First.SequenceEqual(x.Second))) throw new Exception($"{l.Name}: other orders after loading"); }
            e.Resolve(all);
        }
        if (e.S.Winner < 0) throw new Exception($"{l.Name}: nobody won");
    }
    return true;
});
Check("From Stern upwards everybody earns the same, and nobody asks who is a person", () =>
{
    foreach (var l in Level.All) if (l.Purse == null != l.Difficulty is Difficulty.Stern or Difficulty.Harsh or Difficulty.Peerless) return false;
    Parallel.For(0, 12, Threads, i =>
    {
        var l = Level.All[2 + i % 3]; var c = Config((ulong)(400 + i), 60, 4, l.Difficulty, sizes[i % 4]); var e = Engine.NewMatch(c);
        while (!e.S.Over)
        {
            var other = Save.Read(Save.Write(e.S)); foreach (var h in other.Houses) h.Human = (h.Seat + e.S.Turn) % 2 == 0; var x = new Engine(other); var all = AllAi(e); bool deep = l.Deep != null && e.S.Turn == 9;
            foreach (var h in e.S.Houses) if (!all[h.Seat].SequenceEqual(Ai.Decide(x.View(h.Seat), c.Seed)) || deep && h.Seat == 1 && !Foresight.Decide(e.View(1), 5, l.Deep! with { Rollouts = 40 }).SequenceEqual(Foresight.Decide(x.View(1), 5, l.Deep! with { Rollouts = 40 }))) throw new Exception($"{l.Name}, turn {e.S.Turn}: seat {h.Seat} plays otherwise against a person");
            x.Resolve(all); e.Resolve(all); if (e.S.Houses.Zip(x.S.Houses).Any(p => p.First.Credits != p.Second.Credits || p.First.Helium != p.Second.Helium)) throw new Exception($"{l.Name}, turn {e.S.Turn}: a person earns something else");
        }
    });
    return true;
});
Check("Matches of older versions keep their level", () =>
{
    // Their saves name the level, and the numbers behind the names have stayed the same as well.
    string text = Save.Write(Engine.NewMatch(Config(5, d: Difficulty.Harsh)).S); if ((int)Difficulty.Gentle != 0 || (int)Difficulty.Fair != 1 || (int)Difficulty.Harsh != 2 || Level.All.Any(l => Level.Of(l.Difficulty) != l) || Level.All.Count != Enum.GetValues<Difficulty>().Length) return false;
    foreach (var (said, means) in new[] { ("\"Gentle\"", Difficulty.Gentle), ("\"Fair\"", Difficulty.Fair), ("\"Harsh\"", Difficulty.Harsh), ("2", Difficulty.Harsh) }) if (Save.Read(text.Replace("\"Harsh\"", said)).Config.Difficulty != means) return false;
    try { Save.Read(text.Replace("\"Harsh\"", "17")); return false; } catch (InvalidDataException) { return true; }
});
Check("A House that ignores its Colors almost never wins", () => Neglect(40, MapSize.Mars, 40, 3).Wins <= 5 && Neglect(40, MapSize.System, 80, 5).Wins <= 5);
Check("On Gentle the Rising does not decide the match by itself", () =>
{
    int lost = 0; Parallel.For(0, 40, Threads, i => { if (Play(Config((ulong)(300 + i), i % 2 == 0 ? 60 : 80, 4, Difficulty.Gentle, i % 2 == 0 ? MapSize.Core : MapSize.System)).S.Outcome == Outcome.Rising) Interlocked.Increment(ref lost); });
    return lost <= 4 ? true : throw new Exception($"{lost} of 40");
});
Check("One decision of the computer takes well under 5 ms on the System map", () => { Speed(20); var (mean, _) = Speed(); return mean < 5 ? true : throw new Exception($"{mean} ms"); });
Check("Every size and House count plays to the end with sane numbers", () =>
{
    var plans = Standard().SelectMany(p => Enumerable.Range(0, 2 * Level.All.Count).Select(k => (p.Map, p.Turns, p.Houses, K: k))).ToList();
    Parallel.For(0, plans.Count, Threads, i =>
    {
        var (map, turns, houses, k) = plans[i];
        var end = Play(Config((ulong)(1000 + i), turns, houses, Level.All[k % Level.All.Count].Difficulty, map, k % 2 == 1), e =>
        {
            foreach (var r in e.S.Regions) if (r.Troops is < 0 or > 1000 || double.IsNaN(r.Rising) || r.Rising is < 0 or > 100 || r.Forts is < 0 or > 3 || r.Mines is < 0 or > 3 || r.Markets is < 0 or > 3 || r.Favor.Any(f => f is < 0 or >= 100)) throw new Exception($"{map} region {r.Id}: troops {r.Troops}, rising {r.Rising}");
            foreach (var h in e.S.Houses) if (h.Credits is < 0 or > 50000 || h.Helium < 0 || h.Influence < 0 || h.Standing is < 0 or > 100 || h.ClaimTurns < 0 || h.Moods.Any(m => m.Loyalty is < 0 or > 100 || m.Fear is < 0 or > 100) || h.Circle.Count != 3 || h.Circle.Select(p => p.Office).Distinct().Count() != 3 || h.Circle.Any(p => p.Loyalty is < 0 or > 100)) throw new Exception($"{map} house {h.Id}: credits {h.Credits}, helium {h.Helium}, influence {h.Influence}, standing {h.Standing}");
        });
        if (end.S.Turn > turns || end.S.Outcome == Outcome.None || end.S.Outcome != Outcome.Rising && end.S.Winner < 0) throw new Exception($"{map}: bad ending");
    });
    return true;
});
Check("Very short, very long and odd matches also finish", () => { Parallel.ForEach(new[] { 1, 5, 12, 15, 25, 300 }, Threads, t => { foreach (var m in sizes) Play(Config((ulong)t, t, 3, map: m)); }); return true; });

// ---------------------------------------------------------------- the HC

BroadcastTests.Run(Check);

// ---------------------------------------------------------------- the tutorial

(int Turns, Outcome Outcome, int Winner, int Fewest) Lessons(ulong seed)
{
    // A player who does anything at all, or nothing, while the guide stands at any step.
    var e = Tutorial.New(); var rng = new Rng(seed); string[] steps = [Tutorial.AfterColors, Tutorial.AfterInformants, Tutorial.AfterUnrest, Tutorial.AfterCircle, Tutorial.AfterRivals, Tutorial.AfterRain, Tutorial.WhileClaiming, ""]; int fewest = 99;
    for (int t = 0; t < 60 && !e.S.Over; t++)
    {
        e.S.Lesson!.Step = steps[rng.Int(steps.Length)]; if (rng.Chance(.1)) Tutorial.CatchUp(e.S, rng.Int(9)); var foe = e.S.Houses[1]; var mine = new List<Order>();
        if (seed % 4 > 0) { mine = Ai.Decide(e.View(0), seed, Level.All[(int)(seed % 5)].Difficulty); if (seed % 4 > 1) mine.RemoveAll(_ => rng.Chance(.4)); if (!foe.Cause[0] && rng.Chance(.2)) mine.Insert(0, new(OrderKind.DeclareWar) { House = 1 }); }
        if (rng.Chance(.3)) foreach (var r in e.View(0).Mine) if (r.Troops > 0) { mine.RemoveAll(o => o.From == r.Id); var to = e.View(0).Links(r.Id).FirstOrDefault(l => e.S.Regions[l].Owner == 0, -1); if (to >= 0) mine.Add(new(OrderKind.March) { From = r.Id, Region = to, Amount = r.Troops!.Value }); }
        e.Resolve([mine, Tutorial.Tame(e.S, foe, Ai.Decide(e.View(1), 7), mine)]); Tutorial.After(e.S); fewest = Math.Min(fewest, e.S.Regions.Count(r => r.Owner == 0));
    }
    return (e.S.Turn, e.S.Outcome, e.S.Winner, fewest);
}
Check("Nobody loses the tutorial, or a province in it, whatever they do", () => { var all = Enumerable.Range(1, 400).AsParallel().Select(i => Lessons((ulong)i)).ToList(); return all.All(x => x.Fewest >= 2 && (x.Outcome == Outcome.None || x.Winner == 0)); });
Check("The tutorial can be played from the first lesson to the last the way it is meant", () =>
{
    var e = Tutorial.New(); var s = e.S; House me = s.Houses[0], foe = s.Houses[1]; int lykos = Tutorial.Lykos, argyre = Tutorial.Argyre, hellas = Tutorial.Hellas, tharsis = Tutorial.Tharsis, elysium = Tutorial.Elysium, prey = Tutorial.Acidalia, agea = e.View(0).Throne;
    // One turn as the guide leads it: missing money is given, every order has to be allowed, and what the lesson promises has to be there on the next morning.
    void Turn(string step, Func<bool> then, params Order[] plan)
    {
        s.Lesson!.Step = step; List<Order> mine = [.. me.Decisions.Select(d => new Order(OrderKind.Answer) { Decision = d.Id, Choice = Events.Of(d.Key).Options.Length - 1 })];
        foreach (var o in plan)
        {
            var p = Balance.PriceOf(me, o); var left = Checker.Left(e.View(0), mine); me.Credits += Math.Max(0, p.Credits - left.Credits + .01); me.Helium += Math.Max(0, p.Helium - left.Helium + .01); me.Influence += Math.Max(0, p.Influence - left.Influence + .01);
            if (Checker.Problem(e.View(0), mine, o) is { } no) throw new Exception($"{step}, turn {s.Turn}: {o.Kind} {(o.Region >= 0 ? Lore.Regions[o.Region].Name : "")}: {no}"); mine.Add(o);
        }
        e.Resolve([mine, Tutorial.Tame(s, foe, Ai.Decide(e.View(1), 7), mine)]); Tutorial.After(s); if (!then()) throw new Exception($"{step}, turn {s.Turn - 1}: the lesson did not come true");
    }
    bool Mine(int r) => s.Regions[r].Owner == 0; Order Build(int r, Works w) => new(OrderKind.Build) { Region = r, Works = w }; Order Raise(int r) => new(OrderKind.Recruit) { Region = r, Amount = 1 }; Order At(OrderKind k, int r) => new(k) { Region = r };
    Order[] Storm(int target, int least) { Tutorial.Muster(s, target, least); return [.. s.Links(target).Select(r => s.Regions[r]).Where(r => r.Owner == 0 && r.Troops > 0).Select(r => new Order(OrderKind.March) { From = r.Id, Region = target, Amount = r.Troops })]; }
    Turn("first-end", () => Mine(lykos), new Order(OrderKind.March) { From = argyre, Region = lykos, Amount = s.Regions[argyre].Troops });
    Turn("raise-end", () => s.Regions[argyre].Troops > 0, Raise(argyre));
    Turn("vault-end", () => s.Regions[lykos].Mines > 0 && s.Regions[hellas].Markets > 0, new Order(OrderKind.Sell) { Amount = 10 }, Build(lykos, Works.Mines), Build(hellas, Works.Markets));
    Turn(Tutorial.AfterColors, () => me.Decisions.Count == 1 && me.Quota == Quota.Merciful, new Order(OrderKind.Favor) { Color = Color.Silver }, new Order(OrderKind.Intimidate) { Color = Color.Blue }, new Order(OrderKind.SetQuota) { Quota = Quota.Merciful });
    Turn(Tutorial.AfterInformants, () => s.Regions[lykos].Rising >= Balance.CrackdownFrom && s.Regions[lykos].Rising < Balance.UprisingFrom && Tutorial.Troubled(s) == (lykos, argyre), At(OrderKind.Informants, lykos));
    Turn(Tutorial.AfterUnrest, () => s.Regions[tharsis].Owner == Region.Rebels && Mine(lykos) && Mine(argyre), At(OrderKind.Relief, lykos), At(OrderKind.Crackdown, argyre));
    Turn("retake-end", () => Mine(tharsis), Storm(tharsis, 5));
    s.Regions[elysium].Favor[0] = Math.Max(s.Regions[elysium].Favor[0], Balance.CourtGoal - Balance.CourtGain(me, elysium) + 6);
    Turn("friends-end", () => Mine(elysium) && me.Has("laurel"), At(OrderKind.Court, elysium), new Order(OrderKind.Reform) { Key = "laurel" });
    var spy = foe.Holder(Office.Politico); Turn(Tutorial.AfterCircle, () => foe.Holder(Office.Politico) != spy && me.Watched[prey] > s.Turn && foe.Alive, new Order(OrderKind.Appoint) { Person = me.Holder(Office.Heir)!.Id, Office = Office.Imperator }, new Order(OrderKind.Reward) { Person = me.Holder(Office.Politico)!.Id });
    Turn(Tutorial.AfterRivals, () => me.Cause[1] && s.Regions[tharsis].Forts > 0, new Order(OrderKind.Duel) { House = 1 }, new Order(OrderKind.Suborn) { House = 1, Person = foe.Circle[0].Id }, Build(tharsis, Works.Forts));
    Turn("war-end", () => me.Relations[1] == Relation.War && s.Happenings.Any(h => h.Kind == HappeningKind.Duel), new Order(OrderKind.DeclareWar) { House = 1 }, Raise(tharsis));
    var (from, _) = Tutorial.Cloud(s, prey, tharsis); Turn(Tutorial.AfterRain, () => Mine(prey) && Mine(tharsis) && foe.Alive, new Order(OrderKind.IronRain) { From = from, Region = prey, Amount = Math.Min(s.Regions[from].Troops, 8) });
    Turn("truce-end", () => foe.Decisions.Any(d => d.FromHouse == 0) || me.Relations[1] == Relation.Truce, new Order(OrderKind.OfferTruce) { House = 1 });
    s.Regions[agea].Troops = 5; Turn("muster-end", () => s.Regions[agea].Owner == Region.Minor && me.Relations[1] == Relation.Truce, new Order(OrderKind.Favor) { Color = Color.Gold }, Raise(lykos));
    Turn("agea-end", () => Mine(agea), Storm(agea, 9)); if (s.Regions.Count(r => r.Owner == 0) < e.View(0).ClaimRegions) throw new Exception("not enough land for a claim"); me.Standing = Math.Max(me.Standing, Balance.ClaimStanding + 3); while (me.Mood(Color.Gold).Obedience != Obedience.Willing) me.Mood(Color.Gold).AddLoyalty(1);
    Turn("claim-end", () => me.Claiming, new Order(OrderKind.PressClaim)); for (int i = 0; i < 12 && !s.Over; i++) Turn(Tutorial.WhileClaiming, () => Mine(agea)); return s.Outcome == Outcome.Claim && s.Winner == 0;
});
Check("Battles, bribes, parleys and betrayals turn out as often as the screens promise", () =>
{
    void Often(string what, int n, double promised, Func<Engine> scene, Func<Engine, bool> hit) { int done = Lucky(n, scene).Count(hit); if (Math.Abs(done / (double)n - promised) > .035) throw new Exception($"{what}: {done} of {n}, {promised:0.000} promised"); }
    Order[] Storm(int kind) => kind switch { 0 => [new(OrderKind.March) { From = 5, Region = 8, Amount = 9 }], 1 => [new(OrderKind.March) { From = 5, Region = 8, Amount = 6 }, new(OrderKind.March) { From = 9, Region = 8, Amount = 5 }], _ => [new(OrderKind.IronRain) { From = 0, Region = 8, Amount = 8 }] };
    foreach (int owner in new[] { Region.Minor, Region.Rebels, 1 }) for (int kind = 0; kind < 3; kind++) foreach (int garrison in new[] { 5, 7 })
    {
        Engine Field() { var e = Set(MapSize.Mars, [0, 5, 9], owner == 1 ? [8, 10] : [10], 20); var r = e.S.Regions[8]; r.Owner = owner; r.Troops = garrison; r.Forts = kind == 0 ? 0 : 1; e.S.Houses[0].Orbit = World.Mars; e.S.Houses[0].Watched[8] = 99; War(e, 0, 1); return e; }
        var v = Field().View(0); var orders = Storm(kind); if (orders.Select(o => Checker.Problem(v, [], o)).FirstOrDefault(w => w != null) is { } why) throw new Exception(why);
        Often($"attack {kind} on {owner} with {garrison}", 3000, Balance.Forecast(v, orders[0], orders.Skip(1), v.Me)!.Value, Field, e => { e.Resolve(First(e, orders)); return e.S.Happenings.First(x => x.Region == 8 && x.Kind is HappeningKind.Battle or HappeningKind.IronRain).Success; });
    }
    Engine Rebels() { var e = Set(MapSize.Mars, [0, 5], [10]); e.S.Regions[8].Owner = Region.Rebels; e.S.Houses[0].Mood(Color.Red).Loyalty = 75; return e; }
    Often("parley", 2000, Balance.ParleyChance(Rebels().View(0).Me), Rebels, e => { e.Resolve(First(e, new Order(OrderKind.Parley) { Region = 8 })); return e.S.Regions[8].Owner == 0; });
    foreach (bool policed in new[] { false, true })
    {
        Engine Hall() { var e = Set(MapSize.Mars, [0], [10]); if (policed) e.S.Houses[1].Reforms.Add("quality"); return e; }
        var v = Hall().View(0); Often("bribe", 2000, Balance.BribeCaught(v.Me.Id, Balance.Cunning(v.Me.Circle), Balance.Cunning(v.Rival(1)!.Circle), policed), Hall, e => { e.Resolve(First(e, new Order(OrderKind.Suborn) { House = 1, Person = e.S.Houses[1].Circle[0].Id })); return e.S.Houses[1].Cause[0]; });
    }
    Engine Sour() { var e = Set(MapSize.Mars, [0], [10]); foreach (var p in e.S.Houses[0].Circle) (p.Loyalty, p.Trait) = (p.Office == Office.Politico ? 5 : 90, Trait.Patient); return e; }
    Often("betrayal", 2000, Balance.BetrayalChance(Sour().View(0).Pace), Sour, e => { int id = e.S.Houses[0].Holder(Office.Politico)!.Id; e.Resolve(First(e)); return e.S.Houses[0].Circle.All(p => p.Id != id); }); return true;
});
Check("The state of the tutorial is part of its save", () => { var e = Tutorial.New(); e.S.Lesson!.Step = "odds"; e.S.Lesson.Plans.Add(new(OrderKind.March) { From = 7, Region = 3, Amount = 5 }); var back = Save.Read(Save.Write(e.S)).Lesson; return back is { Step: "odds", Plans.Count: 1 } && back.Plans[0] == e.S.Lesson.Plans[0]; });
Check("The first attack of the tutorial cannot fail", () => { var v = Tutorial.New().View(0); var o = new Order(OrderKind.March) { From = Tutorial.Argyre, Region = Tutorial.Lykos, Amount = v.Regions[Tutorial.Argyre].Troops!.Value }; return Checker.Problem(v, [], o) == null && Balance.Forecast(v, o, [], v.Me) >= .99; });

Console.WriteLine(failed == 0 ? "\nAll checks passed." : $"\n{failed} checks failed.");
return failed == 0 ? 0 : 1;
