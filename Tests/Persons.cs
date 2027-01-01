using System.Collections.Concurrent;
using RedRising.Rules;
using static RedRising.Rules.Lore;

/// <summary>Tests of the Houses as persons: each has its own character, wars and truces have reasons that the screen can name, words are remembered, and nobody is treated differently because a person leads them.</summary>
static class PersonsTests
{
    static void Must(bool ok, string what) { if (!ok) throw new Exception(what); }
    static List<Order> Plan(PlayerView v, ulong seed) => Rivals.Decide(v, seed);
    static IReadOnlyList<Order>[] All(Engine e) => [.. e.S.Houses.Select(h => (IReadOnlyList<Order>)(h.Alive ? Plan(e.View(h.Seat), e.S.Config.Seed) : []))];
    /// <summary>Lets computer Houses play whole matches against each other, and shows every turn with its orders before it is played.</summary>
    static void Many(int matches, Difficulty level, Action<Engine, IReadOnlyList<Order>[]> each, Action<Engine, IReadOnlyList<Order>[], Relation[][]>? after = null) => Parallel.For(1, matches + 1, Sim.Threads, i =>
    {
        var e = Engine.NewMatch(i % 4 == 0 ? Sim.Config((ulong)i, 60, 5, level, MapSize.Core) : Sim.Config((ulong)i, 40, 4, level));
        while (!e.S.Over) { var all = All(e); each(e, all); var before = e.S.Houses.Select(h => h.Relations.ToArray()).ToArray(); e.Resolve(all); after?.Invoke(e, all, before); }
    });
    /// <summary>A calm match of three Houses on Mars, two of which share a border.</summary>
    static Engine Field(Difficulty level = Difficulty.Stern, HouseId first = HouseId.Augustus, HouseId second = HouseId.Bellona)
    {
        HouseId[] ids = [first, second, .. Enum.GetValues<HouseId>().Where(h => h != first && h != second).Take(1)]; var e = Engine.NewMatch(new MatchConfig { Seed = 5, Turns = 40, Map = MapSize.Mars, Difficulty = level, Seats = [.. ids.Select(h => new Seat(h, false))] }); var s = e.S; s.Turn = 12;
        foreach (var r in s.Regions) (r.Owner, r.Troops, r.Rising) = (Region.Minor, 5, 0); s.Regions[Lykos].Owner = s.Regions[Agea].Owner = 0; int next = s.Links(Agea).First(l => l != Lykos); s.Regions[next].Owner = 1; s.Regions[s.Links(next).First(l => s.Regions[l].Owner == Region.Minor)].Owner = 1;
        s.Regions[s.Regions.Last(r => r.Owner == Region.Minor && s.Links(r.Id).All(l => s.Regions[l].Owner == Region.Minor)).Id].Owner = 2; foreach (var h in s.Houses) { h.Decisions.Clear(); foreach (var m in h.Moods) (m.Loyalty, m.Fear) = (80, 20); } return e;
    }
    static void War(Engine e, int a, int b, int since, string over) { var (x, y) = (e.S.Houses[a], e.S.Houses[b]); x.Relations[b] = y.Relations[a] = Relation.War; foreach (var f in new[] { x.Feuds[b], y.Feuds[a] }) (f.Since, f.Over) = (since, over); }
    /// <summary>What House b says to an offer of House a, as a can foresee it.</summary>
    static Weighing Asked(Engine e, int a = 0, int b = 1) { var v = e.View(a); return Talks.Theirs(v, v.Rival(b)!); }

    public static void Run(Action<string, Func<bool>> check)
    {
        check("Every House plays like itself: each does more of what it is known for than the others do, and some things it never does", () =>
        {
            var done = new ConcurrentDictionary<(HouseId, OrderKind), int>(); var turns = new ConcurrentDictionary<HouseId, int>();
            Many(60, Difficulty.Stern, (e, all) => { foreach (var h in e.S.Houses.Where(h => h.Alive)) { turns.AddOrUpdate(h.Id, 1, (_, n) => n + 1); foreach (var o in all[h.Seat]) done.AddOrUpdate((h.Id, o.Kind), 1, (_, n) => n + 1); } });
            double Rate(HouseId h, OrderKind k) => 100.0 * done.GetValueOrDefault((h, k)) / turns[h]; var houses = Enum.GetValues<HouseId>();
            foreach (var (house, kind, than) in new[] { (HouseId.Augustus, OrderKind.Crackdown, 4), (HouseId.Bellona, OrderKind.Duel, 1.5), (HouseId.Julii, OrderKind.Screens, 1.2), (HouseId.Lune, OrderKind.Court, 1.5), (HouseId.Lune, OrderKind.Suborn, 2), (HouseId.Telemanus, OrderKind.Relief, 1.25) })
            { double own = Rate(house, kind), others = houses.Where(h => h != house).Average(h => Rate(h, kind)); Must(own > than * others, $"{house} {kind}: {own:0.0} against {others:0.0}"); }
            foreach (var (house, kind) in new[] { (HouseId.Bellona, OrderKind.Suborn), (HouseId.Telemanus, OrderKind.Suborn), (HouseId.Raa, OrderKind.Suborn), (HouseId.Raa, OrderKind.Triumph), (HouseId.Julii, OrderKind.Duel) }) Must(Rate(house, kind) == 0, $"{house} {kind}");
            return houses.Select(Character.Of).Distinct().Count() == houses.Length && houses.Select(Character.Manner).Distinct().Count() == houses.Length;
        });
        check("No House asks for a truce every turn, ends a war that has just begun, begins one where a truce has just run out, or breaks its word without need", () =>
        {
            foreach (var level in new[] { Difficulty.Fair, Difficulty.Stern }) { var asked = new ConcurrentDictionary<(ulong, int, int), int>(); Many(24, level, (e, all) =>
            {
                var s = e.S; double pace = Balance.Pace(s.Config); int young = Balance.YoungWar(pace); foreach (var h in s.Houses.Where(h => h.Alive)) foreach (var o in all[h.Seat])
                {
                    string who = $"House {h.Id} on turn {s.Turn} of match {s.Config.Seed} on {level}"; if (o.House < 0 || o.House >= s.Houses.Count) continue; var foe = s.Houses[o.House]; var page = h.Feuds.Length > o.House ? h.Feuds[o.House] : new Feud();
                    if (o.Kind is OrderKind.OfferTruce or OrderKind.Hostage)
                    {
                        Must(!asked.TryGetValue((s.Config.Seed, h.Seat, o.House), out int last) || s.Turn >= last + Balance.AskAgain(pace), "asks again at once: " + who); asked[(s.Config.Seed, h.Seat, o.House)] = s.Turn;
                        Must(!foe.Claiming && !h.Claiming && s.League != foe.Seat, "offers a truce to whoever is about to win: " + who); Must(page.Since == 0 || s.Turn >= page.Since + young || page.Over is "claim" or "league" || s.Houses.Any(x => x.Claiming) || s.League >= 0, "ends a young war: " + who);
                    }
                    if (o.Kind == OrderKind.DeclareWar && o.Choice == Balance.BreakTruce) Must(h.Id is HouseId.Augustus or HouseId.Lune && s.Houses.All(x => !x.Claiming), "breaks a truce: " + who);
                    else if (o.Kind == OrderKind.DeclareWar && h.TruceEnds[o.House] > 0) Must(s.Turn >= h.TruceEnds[o.House] + young - 1 || h.Cause[o.House] || foe.Claiming || s.League == foe.Seat, "the truce had only just run out: " + who);
                }
            }); }
            return true;
        });
        check("Both sides of a truce find the same reason, on every level, so that the screen tells the truth", () =>
        {
            int same = 0; foreach (var level in Level.All.Select(l => l.Difficulty)) for (int i = 1; i < 4; i++)
            {
                var e = Engine.NewMatch(i == 3 ? Sim.Config(3, 60, 5, level, MapSize.Core) : Sim.Config((ulong)i, 40, 4, level)); while (!e.S.Over)
                {
                    var views = e.S.Houses.Select(h => e.View(h.Seat)).ToList(); foreach (var a in e.S.Houses.Where(h => h.Alive)) foreach (var b in e.S.Houses.Where(h => h.Alive && h != a && h.Relations[a.Seat] != Relation.Truce))
                        foreach (bool guest in new[] { false, true }) foreach (double power in new[] { 0, 20, 1e6 })
                        { var asks = Talks.Weigh(views[a.Seat], views[a.Seat].Rival(b.Seat)!, true, power, 1, guest: guest); var hears = Talks.Weigh(views[b.Seat], views[b.Seat].Rival(a.Seat)!, false, power, 1, guest: guest); Must(asks.Why == hears.Why && Math.Abs(asks.Ratio - hears.Ratio) < 1e-6, $"{level}, turn {e.S.Turn}: {a.Id} expects {asks}, and {b.Id} says {hears}"); same++; }
                    e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), e.S.Config.Seed, level == Difficulty.Gentle ? level : Difficulty.Fair))]);
                }
            }
            return same > 10000;
        });
        check("A House answers an offer as it weighs it: not in a young war, not to whoever towers over all, and at once when somebody else claims", () =>
        {
            foreach (var level in new[] { Difficulty.Fair, Difficulty.Stern, Difficulty.Peerless })
            {
                bool Signs(Engine e) { var d = new Decision { Id = 9000, Key = "truce", FromHouse = 0 }; var s = Save.Read(Save.Write(e.S)); s.Houses[1].Decisions.Add(d); return Rivals.Decide(PlayerView.For(s, 1), 3, Level.Of(level) is { Deep: { } deep } l ? l with { Deep = deep with { Rollouts = 40 } } : Level.Of(level)).Any(o => o.Kind == OrderKind.Answer && o.Decision == 9000 && o.Choice == 0); }
                Engine At(int since, string over, Action<GameState>? more = null) { var e = Field(level); War(e, 0, 1, since, over); more?.Invoke(e.S); return e; }
                void Says(Engine e, Ground why, bool yes) { var w = Asked(e); Must(w.Why == why && w.Yes == yes && Signs(e) == yes, $"{level}: {w} instead of {why} {yes}, signs {Signs(e)}"); }
                Says(At(10, "greed"), Ground.Young, false); Says(At(10, "claim"), Ground.Over, true); Says(At(2, "greed", s => s.League = 0), Ground.Ranks, false); Says(At(10, "greed", s => s.Houses[2].Claiming = true), Ground.Crown, true);
                Says(At(2, "greed", s => s.Houses[0].Claiming = true), Ground.Claim, false); Says(At(2, "greed", s => s.Houses[1].Broken.AddRange([0, 0])), Ground.Oath, false); var old = At(2, "greed", s => { foreach (var r in s.Regions) if (r.Owner == 1) r.Troops = 1; }); Must(Asked(old).Yes && Signs(old), $"{level}: a weak House fights on");
                var v = At(10, "greed").View(0); var (mood, text) = Talks.Truce(v, v.Rival(1)!); Must(mood == Openness.Closed && text.Contains($"turn {10 + Balance.YoungWar(v.Pace)}"), text);
            }
            return true;
        });
        check("A broken word is remembered by the victim and heard by all others, and a truce that was kept to the end speaks for both", () =>
        {
            double Ratio(Action<GameState> change, int of = 1) { var e = Field(); War(e, 0, of, 2, "greed"); var s = e.S; foreach (var r in s.Regions) if (r.Owner == of) r.Troops = 12; if (of == 2) s.Regions[s.Links(Agea).First(l => s.Regions[l].Owner == Region.Minor)].Owner = 2; change(s); return Asked(e, 0, of).Ratio; }
            double plain = Ratio(_ => { }), victim = Ratio(s => s.Houses[1].Broken.Add(0)), kept = Ratio(s => s.Houses[0].Feuds[1].Kept = 2), others = Ratio(_ => { }, 2), heard = Ratio(s => s.Houses[1].Broken.Add(0), 2); Must(victim > 2 * plain && heard > others && heard < victim / plain * others && kept < plain, $"{plain} {victim} {kept}, {others} {heard}");
            // The engine keeps count of it, and a save does too.
            var e = Field(); e.S.Houses[0].Decisions.Add(new Decision { Id = 9000, Key = "truce", FromHouse = 1 }); War(e, 0, 1, 2, "greed"); e.Resolve([[new(OrderKind.Answer) { Decision = 9000 }], [], []]); Must(e.S.Houses[0].Relations[1] == Relation.Truce, "no truce"); while (e.S.Houses[0].Relations[1] == Relation.Truce) e.Resolve([[], [], []]);
            var back = new Engine(Save.Read(Save.Write(e.S))); return back.View(0).Rival(1)!.Kept == 1 && back.View(2).Rival(0)!.Kept == 1 && back.S.Houses[1].Feuds[0].Kept == 1;
        });
        check("The Houses close ranks against whoever towers over them, person or not, say so to everybody, and open them again", () =>
        {
            foreach (bool person in new[] { false, true })
            {
                var e = Field(); var s = e.S; if (person) s.Config.Seats[0] = s.Config.Seats[0] with { Human = s.Houses[0].Human = true }; void Hold(int n) { foreach (var r in s.Regions) if (r.Owner == 0) r.Owner = Region.Minor; foreach (var r in s.Regions.Where(r => r.Owner == Region.Minor && r.Id != Agea).Take(n)) (r.Owner, r.Troops) = (0, 20); }
                int second = s.Regions.Count(r => r.Owner == 1); Hold(second + 2); Must(League.Against(s) < 0, "too early"); s.Turn = 3; Hold(second + 5); Must(League.Against(s) < 0, "in the first turns"); s.Turn = 12; Must(League.Against(s) == 0, "nobody is afraid");
                e.Resolve([[], [], []]); Must(s.League == 0 && s.Houses.All(h => h.News.Any(n => n.Tale is { Tag: "league", On: 0 })) && e.View(1).League == 0, "nobody hears of it"); Must(Save.Read(Save.Write(s)).League == 0 && Asked(e).Why == Ground.Ranks, "it is forgotten");
                Hold(second + 2); Must(League.Against(s) == 0, "it ends too soon"); Hold(second + 1); e.Resolve([[], [], []]); Must(s.League < 0 && s.Houses.All(h => h.News.Any(n => n.Tale is { Tag: "league over" })), "it does not end");
            }
            return true;
        });
        check("From Stern upwards nobody looks at who is a person", () =>
        {
            foreach (var level in Level.All.Select(l => l.Difficulty).Where(d => d >= Difficulty.Harsh && Balance.Edge(d) == 1)) for (int i = 1; i < (level == Difficulty.Stern ? 7 : 2); i++)
            {
                var deep = Level.Of(level); if (deep.Deep is { } d) deep = deep with { Deep = d with { Rollouts = 40 } }; var e = Engine.NewMatch(Sim.Config((ulong)i, 40, 4, level)); string Said(PlayerView v) => string.Join("\n", Rivals.Decide(v, 9, deep).Select(o => o.ToString()));
                while (!e.S.Over) { if (level == Difficulty.Stern || e.S.Turn % 9 == 4) foreach (var h in e.S.Houses.Where(h => h.Alive)) { var other = Save.Read(Save.Write(e.S)); foreach (var x in other.Houses.Where(x => x.Seat != h.Seat)) x.Human = true; Must(Said(e.View(h.Seat)) == Said(PlayerView.For(other, h.Seat)), $"{level}: House {h.Id} on turn {e.S.Turn} of match {i}"); } e.Resolve(Sim.AllAi(e)); }
            }
            return true;
        });
        check("Every computer House says why it goes to war, in its own voice, and nobody speaks for a person", () =>
        {
            var reasons = new ConcurrentDictionary<string, int>(); Many(16, Difficulty.Stern, (_, _) => { }, (e, _, _) => { foreach (var x in e.S.Happenings.Where(x => x.Kind == HappeningKind.WarDeclared)) { Must(x.Text.Contains("Their herald says: \""), x.Text); reasons.AddOrUpdate(e.S.Houses[x.Attacker].Feuds[x.Defender].Over, 1, (_, n) => n + 1); } }); Must(reasons.Count >= 5, string.Join(", ", reasons.Keys));
            foreach (var h in Enum.GetValues<HouseId>()) foreach (string why in new[] { "claim", "league", "word", "blood", "cause", "seat", "land", "weak", "greed", "both", "broken" }) Must(Speech.Say("window Herald", new HashSet<string> { h.ToString().ToLowerInvariant(), why }, 1, 1) != null, $"{h} has no word for {why}");
            var f = Field(); f.S.Houses[0].Human = true; f.Resolve([[new(OrderKind.DeclareWar) { House = 1 }], [], []]); return f.S.Happenings.Any(x => x.Kind == HappeningKind.WarDeclared && !x.Text.Contains("herald"));
        });
    }
}
