namespace RedRising.Rules;

public static partial class Broadcast
{
    /// <summary>
    /// The stories behind the first lines of Headlines, for the big screens of a city that want to show pictures with them. The Rising tells them plainly. Nothing comes from a city where the screens are black.
    /// </summary>
    public static IReadOnlyList<Story> Streets(PlayerView v, int region)
    {
        int owner = v.Regions[region].Owner; if (ScreensAt(v, region) == Signal.Black) return [];
        if (owner == Region.Rebels) return [.. Open(v, Neutral).OrderByDescending(d => d.Key).Take(3).SelectMany(d => d.Value).DistinctBy(s => s.Plain).Take(4).Select(s => s with { Headline = s.Plain, Lead = "", Speaker = "helm", Channel = Channel.Net })];
        return [.. Street(v, region).DistinctBy(s => s.Headline).Take(6)];
    }
    /// <summary>What a House lets its city see, the nearest and the newest first. The holoNet is forbidden there, and only a stolen signal carries it.</summary>
    static IEnumerable<Story> Street(PlayerView v, int region)
    {
        int owner = v.Regions[region].Owner, last = Last(v); var world = Lore.Regions[region].World; bool free = ScreensAt(v, region) == Signal.Stolen;
        return Open(v, owner >= 0 ? owner : Neutral).Where(d => d.Key > last - 5).SelectMany(d => d.Value).Where(s => free || s.Channel != Channel.Net).OrderBy(s => s.Region == region ? 0 : s.Turn < last - 1 ? 2 : s.Region >= 0 && Lore.Regions[s.Region].World == world ? 0 : 1).ThenByDescending(s => s.Turn).ThenByDescending(s => s.Weight);
    }
    /// <summary>Who owns the screens in one city. Whoever rules there decides about that, and the Rising needs nobody's leave.</summary>
    public static Signal ScreensAt(PlayerView v, int region) => v.Regions[region].Owner is var o && o == v.Seat ? SignalOf(v) : o == Region.Rebels ? Signal.Stolen : Owned(v.Rival(o)?.Screens ?? "");
}
