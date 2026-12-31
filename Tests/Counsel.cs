using System.Collections.Concurrent;
using RedRising.Rules;

/// <summary>What the Politico says: whether it is true, clean and short enough, how often it comes, and whether it helps.</summary>
static class CounselTests
{
    /// <summary>One match as the player in seat 0 sees it. What they do is up to the brain, and everybody else is the computer.</summary>
    public static GameState Follow(ulong seed, MapSize map, int turns, int houses, Difficulty d, Player who, Action<PlayerView, CounselMemory>? each = null, Func<PlayerView, CounselMemory, List<Order>, List<Order>>? change = null, Action<GameState>? after = null)
    {
        var c = Sim.Config(seed, turns, houses, d, map); c.Seats[0] = c.Seats[0] with { Human = true }; var e = Engine.NewMatch(c); var s = e.S; var memory = new CounselMemory();
        while (!s.Over)
        {
            var v = e.View(0); List<Order> own = [];
            if (s.Houses[0].Alive) { own = Players.Decide(who, v, seed); if (each != null || change != null) Counsel.Turn(v, memory); each?.Invoke(v, memory); if (change != null) own = change(v, memory, own); }
            e.Resolve([.. s.Houses.Select(h => h.Seat == 0 ? (IReadOnlyList<Order>)own : Ai.Decide(e.View(h.Seat), seed))]); after?.Invoke(s);
        }
        return s;
    }
    public static void Tool(string what, int n, string[] more)
    {
        var words = more.Where(m => !int.TryParse(m, out _)).ToArray(); var who = words.Select(w => Enum.TryParse<Player>(w, true, out var p) ? p : (Player?)null).FirstOrDefault(p => p != null) ?? Player.Careful;
        if (what == "print") Print(n > 0 ? n : 40, words); else if (what == "often") Often(n > 0 ? n : 10, who);
    }
    /// <summary>counsel print 40: examples to read. counsel print 40 card: only what comes without being asked.</summary>
    public static void Print(int n, string[] more)
    {
        var maps = Enum.GetValues<MapSize>(); int each = Math.Max(1, n / 8); bool cards = more.Contains("card"); string only = more.FirstOrDefault(m => m != "card") ?? "";
        for (int i = 0; n > 0 && i < 400; i++)
        {
            var map = maps[i % 4]; int left = each; var rng = new Random(i);
            Follow((ulong)(900 + i), map, Balance.UsualTurns(map), Math.Min(4 + i % 2, Lore.MaxHouses(map)), (Difficulty)(i / 4 % 3), (Player)(1 + i % 3), (v, m) =>
            {
                var all = Counsel.Alerts(v, m, []); var card = Counsel.Card(v, m, all); if (card != null) Counsel.Shown(v, m, card); if (left <= 0 || n <= 0 || v.Turn < 3) return; var p = Counsel.Speaker(v);
                foreach (var a in cards ? all.Where(a => a == card) : all.Where(a => only == "" ? rng.NextDouble() < .12 : $"{a.Matter}" == only)) { if (left-- <= 0) break; n--; Console.WriteLine($"{map} turn {v.Turn}/{v.Turns}, {v.Me.Id}, {(p == null ? "steward" : $"{p.Trait}, Cunning {p.Cunning}, loyalty {p.Loyalty:0}")}: {(a == card ? "CARD " : "")}{a.Matter} {a.Weight}\n   {a.Title}\n   {a.Text}"); }
            });
        }
    }
    /// <summary>counsel often 20: how often a card comes, and what it is about.</summary>
    public static void Often(int n, Player who)
    {
        foreach (var d in Enum.GetValues<Difficulty>()) foreach (var map in Enum.GetValues<MapSize>())
        {
            int turns = 0, row = 0, asked = 0; var kinds = new ConcurrentDictionary<string, int>(); var gate = new object();
            Parallel.For(0, n, Sim.Threads, i => { int last = -9; Follow((ulong)(500 + i), map, Balance.UsualTurns(map), Lore.MaxHouses(map), d, who, (v, m) =>
            {
                var all = Counsel.Alerts(v, m, []); var card = Counsel.Card(v, m, all); lock (gate) { turns++; asked += all.Count; if (card != null) { if (last == v.Turn - 1) row++; last = v.Turn; kinds.AddOrUpdate($"{card.Matter}{(card.Weight == Weight.Critical ? "!" : "")}", 1, (_, x) => x + 1); } } if (card != null) Counsel.Shown(v, m, card);
            }); });
            int cards = kinds.Values.Sum(); Console.WriteLine($"{map,-7}{d,-7}{who}: a card on {100.0 * cards / turns:0}% of turns, two in a row {100.0 * row / turns:0}%, {asked / (double)turns:0.0} matters open. " + string.Join(", ", kinds.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {100.0 * k.Value / cards:0}%")));
        }
    }
}
