using System.Runtime.Intrinsics;
namespace RedRising.Rules;

/// <summary>
/// How likely each House is to win from here. A computer House that looks ahead asks this about positions that it has only imagined, so it may look at everything in them.
/// Every House gets a number from what it owns, and the chances are shared out by these numbers. What each thing is worth was learned from many thousands of matches between computer Houses: see tools/outlook.
/// </summary>
public static partial class Outlook
{
    public static readonly string[] Names =
    [
        "land", "toclaim", "throne", "ready", "claiming", "claimdone", "claimspare", "safety", "claimsafety", "army", "legions", "works", "income", "credits", "helium", "influence", "standing", "honored", "golds", "loyalty", "sullen", "worlds", "laws",
        "rising", "hot", "wars", "pressure", "score", "lead", "circle", "commands", "way", "bands", "front", "one", "besthost", "reach", "quality", "truces", "favor",
        "red", "lowest", "listening", "mines", "guard", "strikes", "cruel", "doubt", "lancer", "prey", "risk", "hottest", "docks", "overland", "fuel",
        "time", "ending", "mars", "luna", "core", "system", "houses", "topscore", "toptoclaim", "topclaimdone", "topclaiming", "toparmy", "topthrone", "topland", "toprisk",
    ];
    public static int Count => Names.Length;
    /// <summary>The first number that says something about the whole match or about the strongest rival, and not about the House itself.</summary>
    const int Around = 55;

    /// <summary>What counts about each House, seat after seat, into x. Houses that have fallen get only zeros.</summary>
    public static void Look(GameState s, Span<double> x)
    {
        int n = s.Regions.Count, houses = s.Houses.Count, throne = Lore.Throne(n), need = Balance.ClaimRegions(s.Config), f = Count; double pace = Balance.Pace(s.Config); x.Clear();
        Span<int> land = stackalloc int[houses], legions = stackalloc int[houses], works = stackalloc int[houses], hot = stackalloc int[houses], best = stackalloc int[houses], front = stackalloc int[houses]; Span<double> rising = stackalloc double[houses], quality = stackalloc double[houses], pressure = stackalloc double[houses], score = stackalloc double[houses], reach = stackalloc double[houses];
        foreach (var h in s.Houses) quality[h.Seat] = Balance.TroopQuality(h);
        foreach (var r in s.Regions) if (r.Owner >= 0) { int o = r.Owner; land[o]++; legions[o] += r.Troops; works[o] += r.Mines + r.Markets; rising[o] += r.Rising; if (r.Rising > 58) hot[o]++; if (r.Troops > best[o]) best[o] = r.Troops; }
        foreach (var r in s.Regions)
        {
            if (r.Owner < 0) continue; var h = s.Houses[r.Owner]; double power = 0, prey = 0;
            foreach (int l in s.Links(r.Id))
            {
                var t = s.Regions[l]; if (t.Owner == r.Owner) continue; if (t.Owner < 0) { prey += .5; continue; }
                if (h.Relations[t.Owner] == Relation.Truce && !h.Claiming) continue; power += Math.Max(0, t.Troops - 1) * quality[t.Owner] * (h.Relations[t.Owner] == Relation.War || h.Claiming ? 1 : .5); prey += 1;
            }
            double walls = Balance.DefensePower(r.Troops, r.Forts, quality[r.Owner] * Balance.HomeGround(h.Id)); if (power > 0) { front[r.Owner]++; pressure[r.Owner] += Math.Clamp(power / walls - .6, 0, 2); } if (prey > 0) reach[r.Owner] += Math.Max(0, r.Troops - 1);
            if (r.Id == throne)
            {
                double safe = power <= 0 ? 1 : 1 - Balance.WinChance(power, walls); var y = x[(r.Owner * f)..]; y[2] = 1; y[7] = safe; if (h.Claiming) y[8] = safe;
            }
        }
        double army = 0, top = 0, second = 0; int alive = 0; foreach (var h in s.Houses) { if (!h.Alive) continue; alive++; army += legions[h.Seat] * quality[h.Seat]; score[h.Seat] = Engine.Score(s, h); if (score[h.Seat] > top) (top, second) = (score[h.Seat], top); else if (score[h.Seat] > second) second = score[h.Seat]; }
        foreach (var h in s.Houses)
        {
            if (!h.Alive) continue; int i = h.Seat; var y = x.Slice(i * f, f); int hold = Balance.ClaimHold(s.Config, s.Scepter == i); bool can = y[2] > 0 && land[i] >= need && s.Turn + hold <= s.Config.Turns;
            y[0] = land[i] * (double)houses / n; y[1] = Math.Min(1, (double)land[i] / need); y[3] = can && !h.Claiming ? 1 : 0; y[4] = h.Claiming ? 1 : 0; y[5] = h.Claiming ? (double)Math.Max(0, h.ClaimTurns) / hold : 0; y[6] = h.Claiming ? Math.Clamp(land[i] - need, 0, 4) / 4.0 : 0;
            y[9] = legions[i] * quality[i] * alive / Math.Max(1, army); y[10] = Math.Log(1 + legions[i] / (double)Math.Max(1, land[i])); y[11] = works[i] / 10.0;
            var income = Income(s, h, pace); y[12] = (income.Credits - income.Upkeep) / 40; y[13] = Math.Log(1 + h.Credits / 40); y[14] = Math.Log(1 + h.Helium / 20); y[15] = Math.Log(1 + h.Influence / 20); y[16] = h.Standing / 50; y[17] = Math.Clamp((h.Standing - Balance.ClaimStanding) / 5, -1, 1);
            double sum = 0, sullen = 0; foreach (var m in h.Moods) { sum += m.Loyalty; sullen += Math.Max(0, 66 - m.Hold); } y[18] = Math.Clamp((h.Mood(Color.Gold).Hold - 60) / 5, -1, 1); y[19] = sum / 600; y[20] = sullen / 60;
            y[21] = h.Worlds.Count; y[22] = h.Reforms.Count / 3.0; y[23] = land[i] == 0 ? 0 : rising[i] / land[i] / 50; y[24] = land[i] == 0 ? 0 : (double)hot[i] / land[i]; int wars = 0, truces = 0; for (int o = 0; o < houses; o++) if (o != i && s.Houses[o].Alive) { if (h.Relations[o] == Relation.War) wars++; else if (h.Relations[o] == Relation.Truce) truces++; }
            y[25] = wars; y[26] = pressure[i] / Math.Max(1, Math.Sqrt(land[i])); y[27] = score[i] / 50; y[28] = Math.Clamp((score[i] - (score[i] >= top ? second : top)) / 25, -2, 2); double skill = 0; foreach (var p in h.Circle) if (p.GuestOf < 0) skill += p.Office switch { Office.Imperator => p.Command, Office.Politico => p.Cunning, _ => p.Blade }; y[29] = skill / 20;
            y[30] = Balance.Commands(h, y[2] > 0, land[i]) / 5.0; y[31] = Way(s, i, throne) / 4.0; y[32] = (h.Obsidians + h.Prizes) / 3.0; y[33] = land[i] == 0 ? 0 : (double)front[i] / land[i]; y[34] = 1; y[35] = best[i] / 10.0; y[36] = legions[i] == 0 ? 0 : reach[i] / legions[i]; y[37] = quality[i]; y[38] = truces;
            double favor = 0; foreach (var r in s.Regions) if (r.Owner == Region.Minor) favor += r.Favor[i] / 100; y[39] = favor;
            double low = 100, doubt = 100, mines = 0, watched = 0, hottest = 0; foreach (var m in h.Moods) low = Math.Min(low, m.Hold); foreach (var q in h.Circle) if (q.GuestOf < 0) doubt = Math.Min(doubt, q.Loyalty);
            foreach (var r in s.Regions) if (r.Owner == i) { mines += r.Mines; if (h.Watched[r.Id] >= s.Turn) watched++; if (r.Rising > hottest) hottest = r.Rising; }
            double each = Math.Max(1, land[i]); y[40] = h.Mood(Color.Red).Loyalty / 100; y[41] = Math.Clamp((low - 55) / 20, -1, 1); y[42] = watched / each; y[43] = mines / 10; y[44] = y[2] > 0 ? Math.Log(1 + s.Regions[throne].Troops) / 2 : 0; y[45] = System.Numerics.BitOperations.PopCount(h.Idle) / each; y[46] = h.Cruel.Count; y[47] = Math.Clamp((doubt - 45) / 20, -1, 1); y[48] = h.Lancer == null ? 0 : 1;
            y[51] = Math.Clamp((hottest - 55) / 25, -1, 1); y[52] = h.DocksShut ? 1 : 0; y[53] = Math.Max(0, land[i] - need) / 5.0; y[54] = Math.Clamp((h.Helium - 24) / 24, -1, 1);
        }
        // Who could take what next turn.
        Span<double> force = stackalloc double[houses];
        foreach (var t in s.Regions)
        {
            force.Clear(); bool any = false; foreach (int l in s.Links(t.Id)) { var r = s.Regions[l]; if (r.Owner >= 0 && r.Owner != t.Owner && r.Troops > 1) { force[r.Owner] += (r.Troops - 1) * quality[r.Owner]; any = true; } } if (!any) continue;
            double walls = Balance.DefensePower(t.Troops, t.Forts, t.Owner >= 0 ? quality[t.Owner] * Balance.HomeGround(s.Houses[t.Owner].Id) : 1), worst = 0;
            for (int i = 0; i < houses; i++)
            {
                if (force[i] <= 0) continue; double will = 1; if (t.Owner >= 0) { var rel = s.Houses[i].Relations[t.Owner]; will = rel == Relation.War || s.Houses[t.Owner].Claiming ? 1 : rel == Relation.Truce ? .1 : .4; }
                double odds = Balance.WinChance(force[i], walls) * will; x[i * f + 49] += odds / 4; worst = Math.Max(worst, odds);
            }
            if (t.Owner >= 0) x[t.Owner * f + 50] += worst / 4;
        }
        double time = (s.Turn - 1.0) / s.Config.Turns, end = Math.Exp(-(s.Config.Turns - s.Turn) / 4.0);
        foreach (var h in s.Houses)
        {
            if (!h.Alive) continue; int i = h.Seat, at = i * f; x[at + 55] = time; x[at + 56] = end; x[at + 57 + (int)s.Config.Map] = 1; x[at + 61] = alive / 6.0;
            for (int k = 0; k < Tops.Length; k++) { double most = 0; for (int o = 0; o < houses; o++) if (o != i && s.Houses[o].Alive) most = Math.Max(most, x[o * f + Tops[k]]); x[at + 62 + k] = most; }
        }
    }
    /// <summary>The chance of one House to win.</summary>
    public static double Chance(GameState s, int seat)
    {
        if (s.Over) return s.Winner == seat ? 1 : 0; if (!s.Houses[seat].Alive) return 0;
        int f = Count, n = s.Houses.Count; Span<double> x = stackalloc double[n * f]; Look(s, x); double mine = 0, all = 0, top = double.MinValue; Span<double> u = stackalloc double[n];
        for (int i = 0; i < n; i++) { u[i] = !s.Houses[i].Alive ? double.NegativeInfinity : Net(x.Slice(i * f, f)); if (u[i] > top) top = u[i]; }
        for (int i = 0; i < n; i++) { double q = Math.Exp(u[i] - top); all += q; if (i == seat) mine = q; }
        // When the Rising holds almost enough provinces, everybody is about to lose.
        int rebels = 0; foreach (var r in s.Regions) if (r.Owner == Region.Rebels) rebels++; double fear = (double)rebels / Balance.RebelLimit(s.Config); return mine / all * (1 - .6 * fear * fear * fear);
    }
    /// <summary>What Names comes to as one number, to compare with Learned.</summary>
    public static ulong Stamp() { ulong sum = 14695981039346656037; foreach (char c in string.Join(",", Names)) sum = (sum ^ c) * 1099511628211; return sum; }
    /// <summary>All numbers are there, and nothing but them: one for each name in the first row, and two more in every cell.</summary>
    public static bool Fits => Learned == Stamp() && Direct.Length == Count && Cells.All(c => c.Length == Count + 2);
    /// <summary>A small net with one hidden layer. Eight numbers at a time, and their sums always in the same order.</summary>
    static double Net(ReadOnlySpan<double> x)
    {
        int f = Count, full = (f + 7) & ~7; Span<float> y = stackalloc float[full]; for (int k = 0; k < f; k++) y[k] = (float)x[k]; for (int k = f; k < full; k++) y[k] = 0;
        double sum = 0; for (int k = 0; k < f; k++) sum += Direct[k] * y[k];
        foreach (var cell in Table.Cells)
        {
            var add = Vector256<float>.Zero; for (int k = 0; k < full; k += 8) add += Vector256.Create<float>(cell.AsSpan(2 + k, 8)) * Vector256.Create<float>(y.Slice(k, 8)); var half = add.GetLower() + add.GetUpper(); sum += cell[0] * MathF.Tanh(cell[1] + (half.GetElement(0) + half.GetElement(1) + (half.GetElement(2) + half.GetElement(3))));
        }
        return sum;
    }
    /// <summary>The cells with zeros at the end, so that eight numbers always fit. In a class of its own, because the numbers are in another file and have to be there first.</summary>
    static class Table { public static readonly float[][] Cells = [.. Outlook.Cells.Select(c => { var p = new float[2 + ((Count + 7) & ~7)]; c.CopyTo(p, 0); return p; })]; }
    static readonly int[] Tops = [27, 1, 5, 4, 9, 2, 0, 50];
    static Income Income(GameState s, House h, double pace)
    {
        var list = new List<(int, int, int, int)>(); foreach (var r in s.Regions) if (r.Owner == h.Seat) list.Add((r.Id, r.Mines, r.Markets, r.Troops)); return Balance.IncomeOf(h, list, pace);
    }
    /// <summary>Steps from the nearest province of a House to the throne, at most 6.</summary>
    static int Way(GameState s, int seat, int throne)
    {
        if (s.Regions[throne].Owner == seat) return 0; ulong seen = 1UL << throne, edge = seen;
        for (int step = 1; step < 6; step++)
        {
            ulong next = 0; for (ulong e = edge; e != 0; e &= e - 1) foreach (int l in s.Links(System.Numerics.BitOperations.TrailingZeroCount(e))) next |= 1UL << l;
            next &= ~seen; seen |= next; for (ulong e = next; e != 0; e &= e - 1) if (s.Regions[System.Numerics.BitOperations.TrailingZeroCount(e)].Owner == seat) return step; edge = next;
        }
        return 6;
    }
}
