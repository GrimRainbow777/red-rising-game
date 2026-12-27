using RedRising.Rules;

// dotnet run --project Tests            checks the rules
// dotnet run --project Tests -- sim 400 also has the computer play itself, to show balance

int failed = 0;
void Check(string name, Func<bool> test)
{
    bool ok; string note = "";
    try { ok = test(); } catch (Exception ex) { ok = false; note = " " + ex; }
    if (!ok) failed++;
    Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + note);
}
MatchConfig Config(ulong seed, int turns = 40, int houses = 2, Difficulty d = Difficulty.Fair, MapSize map = MapSize.Mars, bool home = false)
{
    var ids = Enum.GetValues<HouseId>().ToList(); new Rng(seed * 31).Shuffle(ids);
    return new MatchConfig { Seed = seed, Turns = turns, Difficulty = d, Map = map, HomeStarts = home, Seats = ids.Take(houses).Select(i => new Seat(i, false)).ToList() };
}
List<IReadOnlyList<Order>> AllAi(Engine e) => e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), e.S.Config.Seed)).ToList();
Engine Play(MatchConfig c, Action<Engine>? each = null) { var e = Engine.NewMatch(c); while (!e.S.Over) { e.Resolve(AllAi(e)); each?.Invoke(e); } return e; }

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

if (args.Length > 1 && args[0] == "export-worlds")
{
    // Gives the province positions to tools/bake_worlds.py, which paints the planets.
    File.WriteAllText(args[1], System.Text.Json.JsonSerializer.Serialize(Lore.Regions.Select(r => new { r.Id, World = r.World.ToString(), r.Name, r.Kind, r.Lat, r.Lon, r.Satellite, r.Links }), new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    return 0;
}
if (args.Length > 0 && args[0] == "neglect")
{
    // How a House fares if it plays normally but ignores its people.
    OrderKind[] care = [OrderKind.Favor, OrderKind.Intimidate, OrderKind.SetQuota, OrderKind.Relief, OrderKind.Crackdown, OrderKind.Informants];
    int wins = 0, rebel = 0; const int n = 200;
    for (int i = 0; i < n; i++)
    {
        var e = Engine.NewMatch(Config((ulong)(5000 + i))); bool seen = false;
        while (!e.S.Over) { var o = AllAi(e); o[0] = o[0].Where(x => !care.Contains(x.Kind)).ToList(); e.Resolve(o); seen |= e.S.Houses[0].News.Any(x => x.Kind == NewsKind.Rising && x.Text.Contains("rises.")); }
        wins += e.S.Winner == 0 ? 1 : 0; rebel += seen ? 1 : 0;
    }
    Console.WriteLine($"A House that ignores its Colors wins {100 * wins / n}% against one equal rival. A province fell to the Rising in {100 * rebel / n}% of those matches.");
}
if (args.Length > 0 && args[0] == "sim")
{
    int n = args.Length > 1 ? int.Parse(args[1]) : 300;
    foreach (var (houses, turns) in new[] { (2, 40), (3, 40), (4, 40), (2, 20), (2, 80), (4, 150) })
    {
        var wins = new Dictionary<HouseId, (int W, int G)>(); var outs = new Dictionary<Outcome, int>(); double len = 0, wars = 0, rebels = 0, uprisings = 0, minor = 0; var kinds = new Dictionary<OrderKind, int>();
        for (int i = 0; i < n; i++)
        {
            bool war = false; int ups = 0;
            var e = Engine.NewMatch(Config((ulong)(i + 1), turns, houses));
            while (!e.S.Over)
            {
                var o = AllAi(e); foreach (var x in o.SelectMany(x => x)) kinds[x.Kind] = kinds.GetValueOrDefault(x.Kind) + 1;
                e.Resolve(o); war |= e.S.Houses[0].Relations.Any(r => r == Relation.War);
                ups += e.S.Regions.Count(r => r.Owner == Region.Rebels) > 0 ? 1 : 0;
            }
            foreach (var h in e.S.Houses) { var (w, g) = wins.GetValueOrDefault(h.Id); wins[h.Id] = (w + (e.S.Winner == h.Seat ? 1 : 0), g + 1); }
            outs[e.S.Outcome] = outs.GetValueOrDefault(e.S.Outcome) + 1; len += e.S.Turn; wars += war ? 1 : 0; rebels += e.S.Regions.Count(r => r.Owner == Region.Rebels); uprisings += ups > 0 ? 1 : 0; minor += e.S.Regions.Count(r => r.Owner == Region.Minor);
        }
        Console.WriteLine($"\n{houses} Houses, {turns} turns: average length {len / n:0.0}, war in {100 * wars / n:0}%, rebels held land in {100 * uprisings / n:0}%, rebel provinces at end {rebels / n:0.0}, minor {minor / n:0.0}");
        Console.WriteLine("  endings: " + string.Join(", ", outs.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100.0 * x.Value / n:0}%")));
        Console.WriteLine("  win rate: " + string.Join(", ", wins.OrderBy(x => x.Key).Select(x => $"{x.Key} {100.0 * x.Value.W / x.Value.G:0}%")));
        if (turns == 40) Console.WriteLine("  orders per match: " + string.Join(", ", kinds.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / (double)n:0.0}")));
    }
}
Console.WriteLine(failed == 0 ? "\nAll checks passed." : $"\n{failed} checks failed.");
return failed == 0 ? 0 : 1;
