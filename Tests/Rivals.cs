using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using RedRising.Rules;

/// <summary>Tests of the computer Houses that look ahead: they know only what they may know, always answer the same, never hold up a match, and follow the real rules in the matches that they imagine.</summary>
static class RivalsTests
{
    static void Must(bool ok, string what) { if (!ok) throw new Exception(what); }
    static string Text(IEnumerable<Order> orders) => Save.WriteOrders(orders);
    /// <summary>All that a view holds. The salt only chooses words for the HC.</summary>
    static string Text(PlayerView v) => Regex.Replace(JsonSerializer.Serialize(v), "\"Salt\":\\d+", "");

    /// <summary>A position from the middle of some match, and the seat that has to think.</summary>
    static (Engine E, int Seat) Position(int i)
    {
        for (int again = 0; ; again++)
        {
            var (map, turns, houses) = Probe.Mix[i % Probe.Mix.Length]; var e = Engine.NewMatch(Sim.Config((ulong)(700 + i + 1000 * again), turns, houses, Difficulty.Harsh, map)); int stop = 2 + i * 7 % (turns * 3 / 4), seat = i % houses;
            while (!e.S.Over && e.S.Turn < stop) e.Resolve(Sim.AllAi(e)); if (e.S.Over || !e.S.Houses[seat].Alive) continue;
            // Somebody kneels to every third House, because a lancer is one of the few things that change after the question was put.
            var h = e.S.Houses[seat]; if (i % 3 == 0) { h.Lancer = null; h.Decisions.RemoveAll(d => d.Key == "oath"); h.Decisions.Add(new() { Id = e.S.NextId++, Key = "oath", Someone = new() { Id = e.S.NextId++, Name = "Milo au Nobody", Command = 9, Cunning = 5, Blade = 4, Loyalty = 65, Sworn = true } }); }
            return (e, seat);
        }
    }

    /// <summary>The same orders on 1, 2 and 8 threads, a second time, after saving and loading, and whatever is true about things that the House cannot see. And no match changes because somebody thinks about it.</summary>
    public static int Steady(Depth d, int positions)
    {
        for (int i = 0; i < positions; i++)
        {
            var (e, seat) = Position(i); var v = e.View(seat); ulong seed = (ulong)i * 31 + 5; string before = Save.Write(e.S); string Deep(PlayerView x, int threads) => Text(Foresight.Decide(x, seed, d with { Threads = threads })); string first = Deep(v, 1), quick = Text(Ai.Decide(v, seed, Difficulty.Harsh, Leaning.Keen));
            foreach (int threads in new[] { 1, 2, 8 }) Must(Deep(v, threads) == first, $"position {i}: other orders on {threads} threads"); Must(Save.Write(e.S) == before, $"position {i}: thinking has changed the match");
            var ok = new List<Order>(); foreach (var o in Save.ReadOrders(first)) { Must(Checker.Problem(v, ok, o) == null, $"position {i}: {o} is not allowed"); ok.Add(o); }
            var s = Save.Read(before); Must(Deep(new Engine(s).View(seat), 2) == first, $"position {i}: other orders after loading");
            for (ulong k = 1; k <= 2; k++)
            {
                s = Save.Read(before); Secrets(s, seat, new Rng(k * 77 + (ulong)i)); var same = PlayerView.For(s, seat); Must(Text(same) == Text(v), $"position {i}: the test has changed something that the House can see");
                Must(Text(Ai.Decide(same, seed, Difficulty.Harsh, Leaning.Keen)) == quick, $"position {i}: the quick planner knows something hidden"); Must(Deep(same, 2) == first, $"position {i}: the House knows something hidden");
            }
        }
        return positions;
    }

    /// <summary>Changes everything that this House cannot see: what the others own, feel and plan, garrisons and the Rising far away, the hidden base, and the dice of the match.</summary>
    static void Secrets(GameState s, int seat, Rng rng)
    {
        var me = s.Houses[seat]; double Any() => rng.Range(5, 100); s.RngState = rng.Next(); s.Config.Seed = rng.Next(); s.NextId += 500; s.Refugees = Any(); if (s.Base >= 0) s.Base = rng.Pick(s.Regions.Where(r => Lore.Regions[r.Id] is { World: World.Mars, Helium: > 1 }).ToList()).Id;
        me.Echoes.Clear(); me.Echoes.Add(new("song_spreads", s.Turn + 1)); me.SeenEvents.Clear();
        foreach (var h in s.Houses.Where(h => h != me))
        {
            bool told = s.Regions.Any(r => r.Owner == h.Seat && me.Watched[r.Id] >= s.Turn); foreach (var c in Enum.GetValues<Color>()) if (!told || c is not (Color.Red or Color.Blue)) { var m = h.Mood(c); (m.Loyalty, m.Fear, m.Spoiled) = (Any(), Any(), Any()); }
            (h.Credits, h.Helium, h.Influence) = (3 * Any(), 2 * Any(), Any()); foreach (var p in h.Everyone) p.Loyalty = Any(); foreach (var t in h.Ties) (t.Value, t.Why, t.Quiet) = (Any() - 50, "?", 7); h.Decisions.Clear(); h.News.Clear(); h.Echoes.Clear(); h.SeenEvents.Clear();
            (h.Quota, h.OathReady, h.DuelReady, h.Stances, h.Mercy, h.Bombed, h.SellsAlone) = ((Quota)rng.Int(3), rng.Int(40), rng.Int(40), "HHH", !h.Mercy, !h.Bombed, !h.SellsAlone); (h.TriumphAt, h.TriumphUntil) = (rng.Int(5), 99); for (int i = 0; i < h.Watched.Length; i++) h.Watched[i] = rng.Int(2) * 99;
            for (int o = 0; o < h.Cause.Length; o++) h.Cause[o] ^= rng.Chance(.5); foreach (var f in h.Feuds) (f.Why, f.Quiet) = ("?", 9);
        }
        var v = PlayerView.For(s, seat);
        foreach (var r in s.Regions)
        {
            var known = v.Regions[r.Id]; if (known.Troops == null) r.Troops = 1 + rng.Int(40); if (known.Rising == null) r.Rising = rng.Range(0, s.RisingPublic && r.Owner == seat ? Balance.NoticedFrom : 100);
            for (int o = 0; o < r.Favor.Length; o++) if (o != seat) r.Favor[o] = Any(); if (r.Owner != seat) (r.Cruelty, r.CrueltyEnds) = ("plague", 99);
        }
    }

    /// <summary>Plays matches in the real engine and in a quiet one, which gives light views. Both have to come to the same orders and to the same state on every turn. Half of the Houses take ideas that no planner would take, because a House that looks ahead tries those too.</summary>
    public static int Quiet(int matches, int threads)
    {
        int turns = 0; static string Facts(GameState s) => Save.Write(Fork.Of(s));
        Parallel.For(1, matches + 1, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
        {
            var map = (MapSize)(i % 4); var e = Engine.NewMatch(Sim.Config((ulong)i, i % 3 == 0 ? 60 : 30, Math.Min(Lore.MaxHouses(map), 2 + i % 5), (Difficulty)(i % 3), map, i % 2 == 0)); var q = new Engine(Fork.Of(e.S), true); ulong seed = e.S.Config.Seed;
            List<Order> Orders(PlayerView v, bool wild)
            {
                if (!v.Me.Alive) return []; if (!wild) return Ai.Decide(v, seed); var rng = new Rng(seed * 100 + (ulong)(v.Turn * 10 + v.Seat)); var p = new Planner(v, seed, Difficulty.Harsh, Leaning.Keen) { Wide = true }; p.Think(); return p.Pick([.. p.Ideas.Select(_ => rng.Chance(.5) ? rng.Unit() : 0)]);
            }
            while (!e.S.Over)
            {
                string at = $"match {i} on {map}, turn {e.S.Turn}"; var loud = e.S.Houses.Select(h => Orders(e.View(h.Seat), (h.Seat + i) % 2 == 0)).ToArray(); var light = q.S.Houses.Select(h => Orders(PlayerView.Light(q.S, h.Seat), (h.Seat + i) % 2 == 0)).ToArray();
                for (int k = 0; k < loud.Length; k++) Must(Text(loud[k]) == Text(light[k]), $"{at}, seat {k}: other orders from a light view"); e.Resolve(loud); q.Resolve(light); Must(Facts(e.S) == Facts(q.S), $"{at}: the quiet engine comes to another state"); Interlocked.Increment(ref turns);
            }
        });
        return turns;
    }

    /// <summary>Gives every number, word and list of an object another value.</summary>
    static void Change(object x)
    {
        foreach (var p in x.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanWrite && p.GetIndexParameters().Length == 0)) switch (p.GetValue(x))
        {
            case int n: p.SetValue(x, n + 1); break; case ulong n: p.SetValue(x, n + 2); break; case double n: p.SetValue(x, n + .5); break; case bool b: p.SetValue(x, !b); break; case string t: p.SetValue(x, t + "?"); break; case Enum k: p.SetValue(x, Enum.ToObject(k.GetType(), (Convert.ToInt32(k) + 1) % 2)); break;
            case int[] a: for (int i = 0; i < a.Length; i++) a[i]++; break; case double[] a: for (int i = 0; i < a.Length; i++) a[i]++; break; case bool[] a: for (int i = 0; i < a.Length; i++) a[i] ^= true; break; case Relation[] a: for (int i = 0; i < a.Length; i++) a[i] = a[i] == Relation.War ? Relation.Truce : Relation.War; break;
            case List<int> l: l.Add(3); break; case List<string> l: l.Add("?"); break; case List<World> l: l.Add(World.Luna); break; case List<Echo> l: l.Add(new("?", 4)); break; case Dictionary<int, string> l: l[70 + l.Count] = "?"; break;
            case MatchConfig or null: break; case IEnumerable l: foreach (var y in l) if (y is not (News or Happening or Census)) Change(y); break; case var y: Change(y); break;
        }
    }

    public static void Run(Action<string, Func<bool>> check)
    {
        check("A House that looks ahead always gives the same orders, and what it cannot see does not matter", () => Steady(new Depth(60), 20) == 20);
        check("The quiet engine and the light view follow the rules of the match", () => Quiet(24, Sim.Threads.MaxDegreeOfParallelism) > 400);
        check("A copy of a match to think with leaves nothing out and shares nothing", () =>
        {
            var s = Position(3).E.S; foreach (var h in s.Houses) { h.Lancer ??= new() { Id = 5, Name = "Somebody" }; h.Decisions.Add(new() { Id = 1, Key = "oath", Someone = new() { Id = 6, Name = "Nobody" } }); } var spare = Fork.Of(s); Change(s); foreach (var h in s.Houses) h.News.Clear(); s.Happenings.Clear(); s.History.Clear();
            string all = Save.Write(s); var copy = Fork.Of(s); Must(Save.Write(copy) == all, "something is missing in the copy"); Change(copy); Must(Save.Write(copy) != all && Save.Write(s) == all, "the copy shares something with the match"); return true;
        });
        check("No House holds up a match, however strange it has become", () =>
        {
            void Try(string what, Action<GameState, House> change, bool possible = true)
            {
                for (int i = 0; i < 3; i++)
                {
                    var (e, seat) = Position(i); change(e.S, e.S.Houses[seat]); var v = PlayerView.For(e.S, seat);
                    foreach (var l in Level.All) { var orders = Rivals.Decide(v, 5, l.Deep == null ? l : l with { Deep = l.Deep with { Rollouts = 40 } }, trouble: x => { if (possible) throw new Exception($"{what}, {l.Name}", x); }); var ok = new List<Order>(); foreach (var o in orders) { Must(Checker.Problem(v, ok, o) == null, $"{what}, {l.Name}: {o}"); ok.Add(o); } }
                }
            }
            void Give(GameState s, int from, int to) { foreach (var r in s.Regions) if (r.Owner == from) r.Owner = to; }
            Try("no land", (s, h) => Give(s, h.Seat, Region.Rebels)); Try("all the land", (s, h) => { foreach (var r in s.Regions) r.Owner = h.Seat; }); Try("no legions", (s, h) => { foreach (var r in s.Regions) r.Troops = 0; }); Try("huge numbers", (s, h) => { h.Credits = h.Helium = h.Influence = 1e7; foreach (var r in s.Regions) r.Troops = 9000; });
            Try("nothing left", (s, h) => { h.Credits = h.Helium = h.Influence = h.Standing = 0; foreach (var m in h.Moods) m.Loyalty = m.Fear = 0; }); Try("everybody away", (s, h) => { foreach (var p in h.Circle) p.GuestOf = (h.Seat + 1) % s.Houses.Count; }); Try("nobody left", (s, h) => { h.Circle.Clear(); h.Ties.Clear(); });
            Try("the last turn", (s, h) => s.Turn = s.Config.Turns); Try("alone", (s, h) => { foreach (var x in s.Houses) if (x != h) { x.Alive = false; Give(s, x.Seat, Region.Minor); } }); Try("no Rising", (s, h) => s.Base = -1); Try("only rebels", (s, h) => { foreach (var r in s.Regions) if (r.Owner != h.Seat) r.Owner = Region.Rebels; });
            Try("a question that nobody knows", (s, h) => h.Decisions.Add(new() { Id = 99999, Key = "?" }), false); Try("no moods", (s, h) => h.Moods = [], false);
            // When only the look ahead fails, the quick planner takes over.
            var (e, seat) = Position(1); int heard = 0; var broken = Level.Of(Difficulty.Peerless) with { Deep = new Depth(40) { Leanings = [] } }; var orders = Rivals.Decide(e.View(seat), 5, broken, trouble: _ => heard++); return heard == 1 && Text(orders) == Text(Ai.Decide(e.View(seat), 5, Difficulty.Harsh, broken.Quick));
        });
        check("The numbers of the outlook belong to what it looks at, and its chances add up", () =>
        {
            Must(Prospect.Fits, "Prospect.Names has changed. Learn the numbers again: see tools/prospect/README.md"); for (int i = 0; i < 10; i++) { var s = Position(i).E.S; double sum = s.Houses.Sum(h => Prospect.Chance(s, h.Seat)); Must(sum is > .39 and < 1.0001, $"position {i}: {sum}"); } return true;
        });
        check("The rules remember nothing outside of a match", () =>
        {
            var found = typeof(Engine).Assembly.GetTypes().Where(t => !t.Name.Contains('<')).SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)).Where(f => !f.IsInitOnly && !f.IsLiteral).Select(f => $"{f.DeclaringType!.Name}.{f.Name}").ToList();
            Must(found.Count == 0, string.Join(", ", found)); return true;
        });
        check("Every level is known, and a match keeps its level when it is saved", () =>
        {
            foreach (var d in Enum.GetValues<Difficulty>()) { var c = Sim.Config(9, 20, 3, d); var e = Engine.NewMatch(c); Must(Level.Of(d).Difficulty == d && Save.Read(Save.Write(e.S)).Config.Difficulty == d, $"{d}"); } return true;
        });
    }
}
