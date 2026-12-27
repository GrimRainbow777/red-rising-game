using RedRising.Rules;

using static Sim;

// dotnet run --project Tests -c Release                    checks the rules
// dotnet run --project Tests -c Release -- sim 200         has the computer play itself on every map, to show balance
//     options: a map (mars, luna, core, system), turns=80, houses=4, home or random, gentle or harsh, wide
// dotnet run --project Tests -c Release -- table 200       the same as one line per kind of match
// dotnet run --project Tests -c Release -- map 200 mars    who holds each province as the match goes on
// dotnet run --project Tests -c Release -- neglect 100     shows what happens to Houses that ignore their Colors (same options)
// dotnet run --project Tests -c Release -- skill 200 core  lets one difficulty play against another
// dotnet run --project Tests -c Release -- speed           times the computer opponent

if (args.Length > 1 && args[0] == "export-worlds")
{
    // Gives the province positions to tools/bake_worlds.py, which paints the planets.
    File.WriteAllText(args[1], System.Text.Json.JsonSerializer.Serialize(Lore.Regions.Select(r => new { r.Id, World = r.World.ToString(), r.Name, r.Kind, r.Lat, r.Lon, r.Satellite, r.Links }), new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    return 0;
}
if (args.Length > 0 && args[0] is "sim" or "table" or "map" or "neglect" or "skill" or "speed")
{
    int n = args.Skip(1).Select(a => int.TryParse(a, out int x) ? x : 0).FirstOrDefault(x => x > 0);
    int Number(string name) => args.FirstOrDefault(a => a.StartsWith(name)) is { } a ? int.Parse(a[name.Length..]) : 0;
    T? Named<T>() where T : struct, Enum => args.Skip(1).Select(a => !int.TryParse(a, out _) && Enum.TryParse<T>(a, true, out var x) ? x : (T?)null).FirstOrDefault(x => x != null);
    var map = Named<MapSize>(); int turns = Number("turns="), houses = Number("houses=");
    if (args[0] == "sim") Sim.Report(n > 0 ? n : 200, map, turns, houses, args.Contains("home") ? true : args.Contains("random") ? false : null, Named<Difficulty>() ?? Difficulty.Fair, args.Contains("wide"));
    if (args[0] == "table") Sim.Table(n > 0 ? n : 200, map, turns, houses, args.Contains("home") ? true : args.Contains("random") ? false : null, Named<Difficulty>() ?? Difficulty.Fair);
    if (args[0] == "map") Sim.Map(n > 0 ? n : 200, map ?? MapSize.Mars, turns > 0 ? turns : 40, houses > 0 ? houses : 4, args.Contains("home"));
    if (args[0] == "skill") Sim.Skill(n > 0 ? n : 200, map ?? MapSize.Mars, turns > 0 ? turns : 40, houses > 0 ? houses : 3);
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
Check("Every road runs both ways", () => Lore.Regions.All(r => r.Links.All(l => Lore.Regions[l].Links.Contains(r.Id))));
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
    var e = Engine.NewMatch(Config(2)); foreach (int i in new[] { 2, 3, 4, 5, 6, 9 }) { e.S.Regions[i].Owner = Region.Rebels; e.S.Regions[i].Troops = 9; }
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
Check("300 matches of every size and length finish with sane numbers", () =>
{
    int[] lengths = [15, 25, 40, 80, 150];
    for (ulong i = 0; i < 300; i++)
        Play(Config(1000 + i, lengths[i % 5], 2 + (int)(i % 3), (Difficulty)(i % 3)), e =>
        {
            foreach (var r in e.S.Regions) if (r.Troops < 0 || double.IsNaN(r.Rising)) throw new Exception($"region {r.Id} troops {r.Troops}");
            foreach (var h in e.S.Houses) if (h.Credits < 0 || h.Helium < 0 || h.Influence < 0 || h.Moods.Any(m => m.Loyalty is < 0 or > 100) || h.Circle.Count != 3 || h.Circle.Select(p => p.Office).Distinct().Count() != 3) throw new Exception("house " + h.Id);
        });
    return true;
});

Console.WriteLine(failed == 0 ? "\nAll checks passed." : $"\n{failed} checks failed.");
return failed == 0 ? 0 : 1;
