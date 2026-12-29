namespace RedRising.Rules;

// The road between Mars and Jupiter. It is too long to fly in one go, so everybody rests at one of the two stations of the Belt.
public static partial class Balance
{
    /// <summary>What the helium-3 for a flight costs on that road with a station of your own, and what it costs when every station is closed to you.</summary>
    public const double OwnStation = .5, NoStation = 2;
    /// <summary>Toll in credits that a station takes from other Houses: for each legion, and for a whole fleet.</summary>
    public const double LegionToll = 1, FleetToll = 8;
    /// <summary>True for a flight to the Belt or away from it.</summary>
    public static bool LongRoad(World a, World b) => a != b && (a == World.Belt || b == World.Belt);
    /// <summary>The part of the usual helium-3 that a flight between two worlds burns for this House.</summary>
    public static double FlightShare(House me, World a, World b)
    {
        double share = !LongRoad(a, b) ? 1 : me.Rest == me.Seat ? OwnStation : me.Rest == Region.Rebels ? NoStation : 1;
        return me.Worlds.Contains(World.Belt) ? Math.Min(share, OwnStation) : share;
    }
    public static bool PaysOnRoad(House me, World a, World b) => LongRoad(a, b) && me.Rest != me.Seat && me.Rest != Region.Rebels;
    /// <summary>Most legions that this House can pay for on one flight.</summary>
    public static int MostFlying(House me, int from, int to)
    {
        var (a, b) = (Lore.Regions[from].World, Lore.Regions[to].World); double most = me.Helium / FlightShare(me, a, b);
        return (int)(PaysOnRoad(me, a, b) ? Math.Min(most, me.Credits / (LegionToll * RealmPrice(me.Land)) - 1) : most);
    }
    /// <summary>What one legion burns on a flight between two worlds, in one sentence.</summary>
    public static string FlightText(House me, World a, World b) => $"Each legion that flies burns {FlightShare(me, a, b):0.##} helium-3.{(RoadText(me, a, b) is { } road ? " " + road : "")}";
    /// <summary>What a flight between two worlds costs beside the usual price, in one sentence, or null when there is nothing to say.</summary>
    public static string? RoadText(House me, World a, World b) =>
        !LongRoad(a, b) ? null : me.Rest == me.Seat ? "Your station in the Belt halves the helium-3." : me.Rest == Region.Rebels ? "Every station in the Belt is closed to you, so this burns twice as much helium-3."
        : $"The stations of the Belt take a toll of {LegionToll:0} credit for each legion and {FleetToll:0} for a fleet.";
}
