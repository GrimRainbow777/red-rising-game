namespace RedRising.Rules;

/// <summary>
/// When one House has grown so large that nobody could stop it alone, all others close ranks against it. This changes no rule. It is what everybody sees on the map, said aloud on the HC, so that the computer Houses act on it together and a person can read why.
/// It counts provinces and nothing else, so it is the same for a person and for a computer House.
/// </summary>
public static class League
{
    /// <summary>The share of the match before which nobody is afraid yet.</summary>
    public const double From = .2;
    /// <summary>What the others see when they look at a House: its provinces, and one more for whoever holds the seat.</summary>
    static int Size(int held, bool seat) => held + (seat ? 1 : 0);
    /// <summary>The House that is feared now, or -1. It begins with a lead of three over the second and nearly half as much again, and it ends when the lead has shrunk to one.</summary>
    public static int Against(GameState s)
    {
        if (s.Lesson != null) return -1; Span<int> size = stackalloc int[s.Houses.Count]; int living = 0, top = -1, second = 0; foreach (var r in s.Regions) if (r.Owner >= 0) size[r.Owner] += Size(1, r.Id == Lore.Throne(s.Regions.Count));
        foreach (var h in s.Houses) if (h.Alive) { living++; if (top < 0 || size[h.Seat] > size[top]) { second = top < 0 ? 0 : size[top]; top = h.Seat; } else second = Math.Max(second, size[h.Seat]); }
        if (living < 3) return -1; return size[top] >= (s.League == top ? second + 2 : Math.Max(second + 3, 1.45 * second)) && (s.League == top || s.Turn >= From * s.Config.Turns) ? top : -1;
    }
    /// <summary>How many provinces the House against which they stand may hold, at most, for them to let it be.</summary>
    public static int Calm(PlayerView v)
    {
        int Of(int seat, int held) => Size(held, v.Regions[v.Throne].Owner == seat); int second = v.League == v.Seat ? 0 : Of(v.Seat, v.Mine.Count); foreach (var r in v.Rivals) if (r.Alive && r.Seat != v.League) second = Math.Max(second, Of(r.Seat, r.Regions)); return second + 1 - Of(v.League, 0);
    }
}
