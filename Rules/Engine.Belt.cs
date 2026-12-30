namespace RedRising.Rules;

// The stations of the Belt: who may rest there, and who earns the toll.
public sealed partial class Engine
{
    /// <summary>Hands the toll of this order to whoever keeps the station where its ships rest.</summary>
    void Toll(House h, Order o)
    {
        if (h.Rest < 0 || h.Rest == h.Seat || S.Houses[h.Rest] is not { Alive: true } host) return;
        var (a, b) = o.Kind == OrderKind.Fleet ? (h.Orbit, o.World) : o.Kind == OrderKind.March && Lore.Crosses(o.From, o.Region) ? (Lore.Regions[o.From].World, Lore.Regions[o.Region].World) : default;
        if (a == b || !Balance.PaysOnRoad(h, a, b)) return; double toll = Balance.PriceOf(h, o).Credits; host.Credits += toll; tolls[host.Seat] = tolls.GetValueOrDefault(host.Seat) + toll;
    }
    readonly Dictionary<int, double> tolls = [];

    /// <summary>Whoever holds a station rests there for free. Everybody else pays, and an enemy or the Rising lets nobody in.</summary>
    void Rests()
    {
        foreach (var (seat, toll) in tolls) Tell(S.Houses[seat], NewsKind.Good, $"Ships of other Houses paid {toll:0} credits in toll at your station in the Belt.", S.Regions[Lore.Hildas].Owner == seat ? Lore.Hildas : Lore.Ceres, new("toll") { Sum = Math.Round(toll) });
        tolls.Clear(); if (S.Regions.Count <= Lore.Ceres) return; int[] keepers = [S.Regions[Lore.Hildas].Owner, S.Regions[Lore.Ceres].Owner];
        foreach (var h in Alive)
        {
            int before = h.Rest; bool Open(int who) => who != Region.Rebels && (who < 0 || h.Relations[who] != Relation.War);
            h.Rest = keepers.Contains(h.Seat) ? h.Seat : keepers.FirstOrDefault(Open, Region.Rebels); if (h.Rest == before) continue;
            // Only those who have something out there need to hear of it.
            if (h.Orbit < World.Belt && Held(h).All(r => Lore.Regions[r.Id].World is not (World.Mars or World.Belt or World.Jupiter or World.Saturn))) continue;
            if (h.Rest == Region.Rebels) Tell(h, NewsKind.Bad, "Both stations of the Belt are closed to you. Until that changes, your ships burn twice as much helium-3 on the road to the Rim.", Lore.Hildas, new("belt") { Won = false });
            else if (before == Region.Rebels) Tell(h, NewsKind.Good, "Your ships may rest in the Belt again.", Lore.Hildas, new("belt"));
        }
    }
}
