using RedRising.Rules;
using static RedRising.Rules.Lore;

/// <summary>Tests of the hidden city, cruel means in the mines, guests, the truth on the ice and the manners of House Raa.</summary>
static class RealmTests
{
    /// <summary>Three Houses on Mars that hold only what they are given. The world around them is quiet, and nobody has a fourth of everything in the bank by chance.</summary>
    static Engine Set(ulong seed = 77, int turns = 40, HouseId first = HouseId.Augustus, HouseId second = HouseId.Bellona)
    {
        HouseId[] ids = [first, second, .. Enum.GetValues<HouseId>().Where(h => h != first && h != second && h != HouseId.Raa).Take(1)];
        var e = Engine.NewMatch(new MatchConfig { Seed = seed, Turns = turns, Map = MapSize.Mars, Seats = ids.Select(h => new Seat(h, true)).ToList() }); var s = e.S;
        foreach (var r in s.Regions) (r.Owner, r.Troops, r.Rising) = (Region.Minor, 6, 0);
        foreach (int r in new[] { Lykos, Agea, Tharsis }) (s.Regions[r].Owner, s.Regions[r].Troops) = (0, 10); foreach (int r in new[] { Syrtis, Hellas }) (s.Regions[r].Owner, s.Regions[r].Troops) = (1, 10); (s.Regions[Utopia].Owner, s.Regions[Utopia].Troops) = (2, 10);
        foreach (var h in s.Houses) { h.Credits = h.Helium = h.Influence = 200; h.Standing = 60; h.Decisions.Clear(); foreach (var m in h.Moods) (m.Loyalty, m.Fear) = (80, 20); foreach (var p in h.Circle) p.Loyalty = 90; }
        return e;
    }
    static void Turn(Engine e, params Order[] mine) => Both(e, mine, []);
    static void Both(Engine e, Order[] mine, Order[] theirs)
    {
        // Whatever a test orders has to be allowed, or it would test nothing.
        foreach (var (seat, list) in new[] { (0, mine), (1, theirs) }) for (int i = 0; i < list.Length; i++) if (Checker.Problem(e.View(seat), list[..i], list[i]) is { } no) throw new Exception($"{list[i].Kind}: {no}");
        e.Resolve([mine, theirs, []]);
    }
    static string? Why(Engine e, Order o, params Order[] queued) => Checker.Problem(e.View(0), queued, o);
    static Happening? Seen(Engine e, HappeningKind kind, string detail = "") => e.S.Happenings.FirstOrDefault(x => x.Kind == kind && (detail == "" || x.Detail == detail));
    static void Must(bool ok, string what) { if (!ok) throw new Exception(what); }
    static double Red(Engine e, int seat = 0) => e.S.Houses[seat].Mood(Color.Red).Loyalty;

    static Order Send(Engine e, int to = 1) => new(OrderKind.Hostage) { House = to, Person = e.S.Houses[0].Holder(Office.Heir)!.Id };
    /// <summary>House 0 has sent its Heir to House 1, and both keep a truce.</summary>
    static (Engine E, Person Guest) Sent(ulong seed = 77, HouseId host = HouseId.Bellona)
    {
        var e = Set(seed, second: host); var guest = e.S.Houses[0].Holder(Office.Heir)!; Turn(e, Send(e)); var d = e.S.Houses[1].Decisions.Single(d => d.Key == "guest"); e.S.Houses[1].Decisions.RemoveAll(x => x != d);
        Both(e, [], [new Order(OrderKind.Answer) { Decision = d.Id, Choice = 0 }]); return (e, guest);
    }

    public static void Run(Action<string, Func<bool>> check)
    {
        check("The hidden city grows from cruelty, and everybody hears how large it is but nobody where", () =>
        {
            static double After(Action<Engine> how) { var e = Set(); how(e); for (int i = 0; i < 10; i++) { e.S.Houses[0].Decisions.Clear(); e.Resolve([[], [], []]); } return e.S.Refugees; }
            double calm = After(_ => { }), brutal = After(e => e.S.Houses[0].Quota = Quota.Brutal), black = After(e => (e.S.Houses[1].Screens, e.S.Houses[1].ScreensUntil) = ("black", 99)); Must(calm < brutal && calm < black, $"{calm} {brutal} {black}");
            var e = Set(); e.S.Refugees = 44.9; Turn(e); Must(e.S.Rumor == 3 && e.S.Houses.All(h => h.News.Any(n => n.Text.Contains("of a city"))), "no rumor"); var v = e.View(0); Must(v.Rumor == 3, "the view does not know the rumor");
            string before = System.Text.Json.JsonSerializer.Serialize(v); e.S.Refugees += 5; e.S.Base = e.S.Base == Argyre ? Hellas : Argyre; Must(before == System.Text.Json.JsonSerializer.Serialize(e.View(0)), "the view tells where it is, or the exact size");
            Must(Enumerable.Range(0, 4).All(l => Balance.CityGrowth(l) < Balance.CityGrowth(l + 1) && Balance.CityFind(l) < Balance.CityFind(l + 1)), "a larger city is easier to find and helps the Rising more"); return true;
        });
        check("Each of the four answers does what its button says, for the base and for the city", () =>
        {
            foreach (string key in new[] { "base", "refuge" }) for (int choice = 0; choice < 4; choice++)
            {
                var e = Set(); var (s, h) = (e.S, e.S.Houses[0]); bool town = key == "refuge"; s.Refugees = town ? 50 : 5; int at = s.Base, legions = s.Regions.Where(r => r.Owner == 0).Sum(r => r.Troops); foreach (var r in s.Regions) r.Rising = 40;
                h.Decisions.Add(new Decision { Id = 900, Key = key, Region = at }); double red = Red(e), fame = h.Standing; Turn(e, new Order(OrderKind.Answer) { Decision = 900, Choice = choice });
                var x = Seen(e, HappeningKind.Base); string say = $"{key}, answer {choice}"; Must(choice < 2 ? s.Base < 0 && x?.Detail == (choice == 0 ? "storm" : "bomb") + (town ? " city" : "") && x.Region == at : s.Base >= 0 && (choice == 2 ? x?.Detail == "terms" + (town ? " city" : "") && x.Region == at && x.Only == 0 : x == null), say);
                if (choice == 0) Must(h.Standing > fame && s.Regions.Where(r => r.Owner == 0).Sum(r => r.Troops) == legions - (town ? Balance.TownStormLegions : 0), say);
                if (choice == 1) Must(h.Bombed && h.Standing < fame && Red(e) < red - 10 && Balance.ParleyChance(h) == 0, say); if (choice == 2) Must(s.Base != at && Red(e) > red && s.Regions[Lykos].Rising < 40 - 10, say);
                if (choice == 3) Must(s.Base == at && h.Watched[at] > s.Turn && s.Regions.Where(r => r.Owner == 0).All(r => h.Watched[r.Id] > s.Turn), say);
            }
            // Two Houses in the same place at the same time: the second one finds an empty cave, and has its money back.
            var t = Set(); foreach (var h in t.S.Houses.Take(2)) { h.Decisions.Add(new Decision { Id = 900 + h.Seat, Key = "base", Region = t.S.Base }); h.Credits = 100; } Both(t, [new Order(OrderKind.Answer) { Decision = 900 }], [new Order(OrderKind.Answer) { Decision = 901 }]);
            return t.S.Happenings.Count(x => x.Kind == HappeningKind.Base) == 1 && t.S.Houses.Take(2).Count(h => h.News.Any(n => n.Text.Contains("already empty") && n.Text.Contains("returned"))) == 1;
        });
        check("Nobody forgives a bomb: the Rising grows faster in that land for good", () => { var e = Set(); double was = By(e); e.S.Houses[0].Bombed = true; return By(e) > was + .5; static double By(Engine e) { var h = e.S.Houses[0]; return Balance.RisingGrowth(h, Lykos, 0, 10, .1, false, false, 0).Sum(x => x.By); } });
        check("Left alone until the end, a great city comes up into the light", () =>
        {
            var e = Set(); e.S.Refugees = 90; e.S.Turn = 35; int at = e.S.Base; e.Resolve([[], [], []]); if (e.S.Base < 0) return false; double before = e.S.Regions[Lykos].Rising; e.Resolve([[], [], []]);
            var x = Seen(e, HappeningKind.Base, "rise city"); Must(x is { Attacker: Region.Rebels, Success: true } && x.Region == at && e.S.Regions[at].Owner == Region.Rebels && e.S.RisingPublic && e.S.Regions[Lykos].Rising > before + 5, "it stayed below");
            // A strong garrison above it can hold the province. A town that is not yet great stays where it is.
            e = Set(); e.S.Refugees = 90; e.S.Turn = 36; at = e.S.Base; (e.S.Regions[at].Owner, e.S.Regions[at].Troops) = (0, 60); e.Resolve([[], [], []]); Must(Seen(e, HappeningKind.Base) is { Success: false } && e.S.Regions[at].Owner == 0, "sixty legions could not hold it");
            e = Set(); e.S.Refugees = 40; e.S.Turn = 36; e.Resolve([[], [], []]); return e.S.Base >= 0;
        });

        check("Cruel means bring exactly the helium-3 that the forecast promises, until they end", () =>
        {
            foreach (var m in Balance.Cruelties)
            {
                Engine? e = null; for (ulong seed = 1; e == null; seed++) { var t = Set(seed); t.S.Regions[Lykos].Mines = 2; Turn(t, new Order(OrderKind.Cruelty) { Region = Lykos, Key = m.Key }); if (t.S.Regions[Lykos].Cruelty == m.Key) e = t; }
                var (s, h) = (e.S, e.S.Houses[0]); var plain = Save.Read(Save.Write(s)); plain.Houses[0].Cruel.Clear(); double with = Balance.IncomeOf(e.View(0)).Helium, without = Balance.IncomeOf(new Engine(plain).View(0)).Helium; Must(with > without + 1, $"{m.Key} brings {with - without}");
                double had = h.Helium; e.Resolve([[], [], []]); Must(Math.Abs(h.Helium - had - with) < .01, $"{m.Key}: {h.Helium - had} and not {with}");
                for (int i = 0; i < 6; i++) e.Resolve([[], [], []]); Must(s.Regions[Lykos].Cruelty == "" && h.Cruel.Count == 0, "it never ends");
            }
            return true;
        });
        check("A cruel trick comes to light about as often as its tooltip says, and then it hurts", () =>
        {
            var gas = Balance.CrueltyOf("gas")!; int known = 0; double risk = 0; const int n = 400;
            for (ulong seed = 1; seed <= n; seed++)
            {
                var e = Set(seed); var h = e.S.Houses[0]; risk = Balance.CrueltyRisk(h, gas); e.S.Regions[Lykos].Rising = 50; double red = Red(e), refugees = e.S.Refugees; Turn(e, new Order(OrderKind.Cruelty) { Region = Lykos, Key = "gas" });
                if (Seen(e, HappeningKind.Mines) is not { } x) { Must(e.S.Regions[Lykos].Rising < 30, "gas ends the unrest"); continue; } known++; Must(x is { Region: Lykos, Defender: 0, Attacker: -1 } && Red(e) < red - 10 && h.Standing < 58 && h.Cruel.Count == 0 && e.S.Refugees > refugees + 5, "a scandal without a price");
            }
            Must(Math.Abs(known / (double)n - risk) < .07, $"{known} of {n}, and the tooltip says {risk:0.00}");
            // Somebody who watches the province has the papers, and a just cause.
            for (ulong seed = 1; seed < 60; seed++) { var e = Set(seed); e.S.Houses[1].Watched[Lykos] = 99; Turn(e, new Order(OrderKind.Cruelty) { Region = Lykos, Key = "gas" }); if (Seen(e, HappeningKind.Mines) is { } x) return x.Attacker == 1 && e.S.Houses[1].Cause[0]; } return false;
        });
        check("Cruel means need a mine of one's own, and a new master puts an end to them", () =>
        {
            var e = Set(); Order At(int r, string key = "vipers") => new(OrderKind.Cruelty) { Region = r, Key = key }; Must(Why(e, At(Syrtis)) != null && Why(e, At(Lykos, "poison")) != null && Why(e, At(Agea)) != null && Why(e, At(Tharsis), At(Lykos)) != null && Why(e, At(Lykos)) == null, "checks");
            for (ulong seed = 1; seed < 9; seed++) { e = Set(seed); Turn(e, At(Lykos)); if (e.S.Regions[Lykos].Cruelty != "") break; } Must(Why(e, At(Lykos)) != null, "twice at once"); int from = e.S.Links(Lykos)[0]; (e.S.Regions[from].Owner, e.S.Regions[from].Troops) = (1, 60);
            e.S.Houses[0].Relations[1] = e.S.Houses[1].Relations[0] = Relation.War; Both(e, [], [new Order(OrderKind.March) { From = from, Region = Lykos, Amount = 50 }]); return e.S.Regions[Lykos] is { Owner: 1, Cruelty: "" } && e.S.Houses.All(h => h.Cruel.Count == 0);
        });

        check("A guest seals a truce that holds longer, and leaves an empty office behind", () =>
        {
            var (e, guest) = Sent(); var (a, b) = (e.S.Houses[0], e.S.Houses[1]); Must(a.Relations[1] == Relation.Truce && b.Relations[0] == Relation.Truce && guest.GuestOf == 1 && a.TruceEnds[1] - e.S.Turn >= Balance.TruceTurns(40) + 1, $"ends {a.TruceEnds[1]}");
            Must(Seen(e, HappeningKind.Hostage, "sent") is { Attacker: 0, Defender: 1 } && a.Holder(Office.Heir) == null && a.Circle.Count == 3 && e.View(1).Guests.Single().Who.Id == guest.Id && !e.View(0).Guests.Any(), "who sees what");
            Must(Why(e, new Order(OrderKind.Reward) { Person = guest.Id }) != null && Why(e, new Order(OrderKind.Hostage) { House = 2, Person = a.Holder(Office.Imperator)!.Id }) != null, "a guest is away"); return Save.Read(Save.Write(e.S)).Houses[0].Circle.Any(p => p.GuestOf == 1);
        });
        check("A refused guest stays at home", () => { var e = Set(); Turn(e, Send(e)); e.Resolve([[], [], []]); return e.S.Houses[0].Circle.All(p => p.GuestOf < 0) && e.S.Houses[0].Relations[1] == Relation.Peace && e.S.Houses[0].News.Any(n => n.Text.Contains("back from the door")); });
        check("When the truce has run out, the guest comes home", () =>
        {
            for (ulong seed = 1; seed < 30; seed++) { var (e, guest) = Sent(seed); while (guest.GuestOf == 1 && !e.S.Over) e.Resolve([[], [], []]); if (Seen(e, HappeningKind.Hostage, "escaped") != null) continue; return e.S.Houses[0].Relations[1] == Relation.Peace && guest.GuestOf < 0 && e.S.Houses[0].Holder(Office.Heir) == guest; } return false;
        });
        check("Some guests get away, and the truce does not outlive that for long", () =>
        {
            int away = 0; const int n = 80; for (ulong seed = 1; seed <= n; seed++) { var (e, guest) = Sent(seed); for (int i = 0; i < 6; i++) { e.Resolve([[], [], []]); if (Seen(e, HappeningKind.Hostage, "escaped") == null) continue; away++; Must(guest.GuestOf < 0 && e.S.Houses[1].Cause[0] && e.S.Houses[0].TruceEnds[1] <= e.S.Turn + Balance.AfterEscape, "escaped, but"); break; } } return away is > 3 and < 30 ? true : throw new Exception($"{away} of {n}");
        });
        check("Breaking a truce costs dearly, twice as much with a guest, and never comes with an attack in the same turn", () =>
        {
            double Paid(bool guest, HouseId breaker = HouseId.Bellona)
            {
                var e = guest ? Sent(host: breaker).E : Set(second: breaker); var (a, b) = (e.S.Houses[0], e.S.Houses[1]); if (!guest) { a.Relations[1] = b.Relations[0] = Relation.Truce; a.TruceEnds[1] = b.TruceEnds[0] = 30; } var war = new Order(OrderKind.DeclareWar) { House = 0 };
                Must(Checker.Problem(e.View(1), [], war) != null, "a truce that means nothing"); war = war with { Choice = Balance.BreakTruce }; Must(Checker.Problem(e.View(1), [war], new Order(OrderKind.March) { From = Syrtis, Region = Tharsis, Amount = 3 }) != null, "an attack in the same turn");
                var quiet = new Engine(Save.Read(Save.Write(e.S))); quiet.Resolve([[], [], []]); double gold = b.Mood(Color.Gold).Loyalty; Both(e, [], [war]); Must(b.Relations[0] == Relation.War && a.Broken.Contains(1) && b.Mood(Color.Gold).Loyalty < gold - 3, "nobody noticed"); return quiet.S.Houses[1].Standing - b.Standing;
            }
            double plain = Paid(false), guest = Paid(true), raa = Paid(false, HouseId.Raa); return plain > 5 && guest > plain * 1.4 && raa > plain * 1.5 ? true : throw new Exception($"{plain} {guest} {raa}");
        });
        check("A guest can be sent home with honor, or killed, and nobody forgets the second", () =>
        {
            Engine War() { var (e, _) = Sent(); foreach (var (x, y) in new[] { (0, 1), (1, 0) }) e.S.Houses[x].Relations[y] = Relation.War; e.S.Houses[1].Standing = 50; return e; }
            var e = War(); var guest = e.S.Houses[0].Circle.Find(p => p.GuestOf == 1)!; Both(e, [], [new Order(OrderKind.SendHome) { Person = guest.Id }]); Must(guest.GuestOf < 0 && e.S.Houses[1].Standing > 52 && Seen(e, HappeningKind.Hostage, "home") != null, "home");
            e = War(); guest = e.S.Houses[0].Circle.Find(p => p.GuestOf == 1)!; Both(e, [], [new Order(OrderKind.SendHome) { Person = guest.Id, Choice = Balance.GuestDead }]); var (a, b) = (e.S.Houses[0], e.S.Houses[1]);
            Must(!a.Circle.Contains(guest) && a.Circle.Count == 3 && a.Holder(Office.Heir) != null && b.Standing < 30 && a.Broken.Contains(1) && e.S.Houses[2].Cause[1] && Seen(e, HappeningKind.Hostage, "killed") != null, "killed");
            var (r, g) = Sent(host: HouseId.Raa); return Checker.Problem(r.View(1), [], new Order(OrderKind.SendHome) { Person = g.Id, Choice = Balance.GuestDead }) != null;
        });
        check("House Raa makes no peace with whoever broke a word, and computer Raa never breaks its own", () =>
        {
            var e = Set(second: HouseId.Raa); e.S.Houses[1].Broken.Add(0); Must(Why(e, new Order(OrderKind.OfferTruce) { House = 1 }) != null && Why(e, Send(e)) != null && Checker.Problem(e.View(1), [], new Order(OrderKind.OfferTruce) { House = 0 }) != null, "a truce after all");
            e.Resolve([[], [], []]); Must(e.S.Houses[1].Cause[0], "no just cause"); int broken = 0;
            Parallel.For(0, 30, i => Sim.Play(Sim.Config((ulong)(600 + i), 60, 4), e => { foreach (var h in e.S.Houses) foreach (int b in h.Broken) if (e.S.Houses[b].Id == HouseId.Raa) Interlocked.Increment(ref broken); })); return broken == 0;
        });
        check("House Raa pays its legions less and has no use for a gala", () => Balance.Thrift(HouseId.Raa) < 1 && Balance.Plain(HouseId.Raa) && Set(first: HouseId.Raa) is var e && Events.All.Where(x => x.Key is "gala" or "opera").All(x => x.When?.Invoke(e.S, e.S.Houses[0]) == false) && Events.All.Where(x => x.Key is "luxury" or "stranger").All(x => x.When!(e.S, e.S.Houses[0]) && !x.When(e.S, e.S.Houses[1])));

        Engine Ice(int owner, ulong seed = 77) { var e = Set(seed); (e.S.Regions[SouthernIce].Owner, e.S.Regions[SouthernIce].Troops) = (owner, 10); return e; }
        var raise = new Order(OrderKind.Recruit) { Region = SouthernIce, Amount = 1, Key = "obsidians" }; var truth = new Order(OrderKind.Truth) { Region = SouthernIce };
        check("Obsidians come only from the ice, one band a turn, few and strong", () =>
        {
            var e = Ice(0); Must(Why(e, raise with { Region = Lykos }) != null && Why(e, raise, raise) != null, "checks"); double before = Strength(e); int troops = e.S.Regions[SouthernIce].Troops; for (int i = 0; i < Balance.MostBands; i++) Turn(e, raise);
            return Strength(e) > before * (1 + Balance.BandStrength * 3) && Why(e, raise) != null && e.S.Regions[SouthernIce].Troops == troops && e.View(1).Rivals.Single(r => r.Seat == 0).Obsidians == Balance.MostBands; static double Strength(Engine e) => Balance.TroopQuality(e.S.Houses[0]);
        });
        check("The master who tells the truth keeps the willing, and loses the love of the Golds", () => { var e = Ice(0); Turn(e, raise); double gold = e.S.Houses[0].Mood(Color.Gold).Loyalty; Turn(e, truth); var h = e.S.Houses[0]; Must(h is { Freed: true, Obsidians: 1 } && e.S.TruthTold && h.Mood(Color.Gold).Loyalty < gold - 10 && e.S.Regions[SouthernIce].Owner == 0, "told"); return Why(e, raise) == null && Why(e, truth) != null && Seen(e, HappeningKind.Truth) is { Attacker: 0, Defender: 0, Success: true }; });
        check("Whoever tells the truth on the ice takes the Obsidians from their master, or gives them to the Rising", () =>
        {
            int told = 0, laughed = 0; for (ulong seed = 1; seed <= 60; seed++)
            {
                bool trusted = seed % 2 == 0; var e = Ice(1, seed); var (h, master) = (e.S.Houses[0], e.S.Houses[1]); Must(Why(e, truth) != null, "without informants"); h.Watched[SouthernIce] = 99; master.Obsidians = 3; h.Mood(Color.Red).Loyalty = trusted ? 80 : 40;
                // The army that is told to march from the ice in the same turn is gone too.
                Both(e, [truth], [new Order(OrderKind.March) { From = SouthernIce, Region = Hellas, Amount = 9 }]); var r = e.S.Regions[SouthernIce]; if (Seen(e, HappeningKind.Truth) is { Success: false }) { laughed++; Must(master is { Obsidians: 3 } && master.Cause[0] && r.Owner == 1 && !e.S.TruthTold, "laughed"); continue; }
                told++; Must(master.Obsidians == 0 && e.S.TruthTold && r.Troops > 0 && r.Owner == (trusted ? 0 : Region.Rebels) && h.Obsidians > 0 == trusted && h.Freed == trusted, $"told, trusted {trusted}, owner {r.Owner}"); Must(Checker.Problem(e.View(1), [], raise) != null, "more bands for a liar");
            }
            return told > 15 && laughed > 10 ? true : throw new Exception($"{told} {laughed}");
        });
    }
}
