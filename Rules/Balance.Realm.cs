namespace RedRising.Rules;

/// <summary>The numbers of the hidden city, the cruel means in the mines, guests, the Southern Ice and the manners of House Raa.</summary>
public static partial class Balance
{
    // ---------------------------------------------------------------- the hidden city under Mars

    /// <summary>People in the hidden city from which it counts as a village, a town, a city, and one of the great cities of Mars.</summary>
    static readonly int[] cityFrom = [12, 26, 45, 68];
    /// <summary>How large the hidden city is, as rumors tell it: 0 is a base, 1 a village, 2 a town, 3 a city and 4 a great city.</summary>
    public static int CityLevel(double refugees) => cityFrom.Count(from => refugees >= from);
    /// <summary>From this level on it is more than a base. Finding it is another decision, and it can come up into the light at the end.</summary>
    public const int Town = 2, Great = 3;
    /// <summary>What it adds to the Rising in every province, and the chance each turn that informants who report from its province find it. Both grow with its size.</summary>
    public static double CityGrowth(int level) => BaseGrowth + .2 * level;
    public static double CityFind(int level) => BaseFind + .04 * level;
    /// <summary>People who go underground each turn on their own, for each mining province on Mars with a brutal quota, for each province on Mars with cruel means, for each House on Mars whose screens are black, and for each province of a House that fears it more than it loves it.</summary>
    public const double CityDrift = .55, CityQuota = .25, CityCruelty = 1.6, CityBlack = .8;
    /// <summary>People driven there by a crackdown on Mars, by one that hits the innocent, by an uprising that is put down, and by a cruel trick that comes to light. Relief on Mars brings some of them home.</summary>
    public const double CityCrackdown = 1.5, CityInnocent = 3, CityUprising = 2, CityScandal = 7, CityRelief = 1.2;
    /// <summary>The share of the match after which a city comes up into the light.</summary>
    public const double CityWakes = .9;
    /// <summary>Legions of the city when it comes up, and what its example adds to the Rising in every other province of Mars.</summary>
    public static int CityForce(int level) => 3 + 3 * level; public const double CityExample = 10;

    /// <summary>A bomb from orbit costs less than anything else. The Rising falls in every province, and the Reds of that House never forgive it: the Rising grows faster in its land until the match ends, and no rebel ever makes terms with it.</summary>
    public const double BombPrice = 6, BombRelief = 6, BombRed = 16, BombShame = 5, BombGrudge = .8;
    /// <summary>The same choices once it is a town or more.</summary>
    public const double TownStormPrice = 45, TownStormFame = 11, TownStormRelief = 14, TownStormHurt = 13, TownPactRelief = 32, TownPactLoyalty = 13, TownPactGold = 13, TownBombPrice = 10, TownBombRelief = 14, TownBombRed = 28, TownBombShame = 8, TownBombGold = 5;
    public const int TownStormLegions = 4, ListenTurns = 6;

    // ---------------------------------------------------------------- cruel means in the mines

    /// <summary>
    /// A cruel trick in the mines: what it adds to the helium-3 of the province, for how many turns, the chance each turn that it comes out, its price in credits and what the Rising there loses at once.
    /// </summary>
    public sealed record Means(string Key, string Name, double More, int Turns, double Risk, double Credits, double Relief, string Text);
    public static readonly Means[] Cruelties =
    [
        new("plague", "A false plague", .5, 5, .07, 8, 0, "A fever that never was, and a cure for whoever makes the quota. The Yellows who hand it out have been told not to ask what is in it."),
        new("vipers", "Planted vipers", .9, 4, .13, 6, 0, "A nest in the old tunnel, so that the whole shift moves into the new one, and does not stop to look back."),
        new("gas", "Gas in the shafts", 1.3, 3, .22, 14, 35, "The township that talks too much is quarantined. An obedient clan from the equator moves in next morning, and nobody tells them why the beds were made."),
    ];
    public static Means? CrueltyOf(string key) { if (key != "") foreach (var c in Cruelties) if (c.Key == key) return c; return null; }
    /// <summary>The chance each turn that it comes out. A cunning Politico keeps it quieter, and so do screens that are bought or black.</summary>
    public static double CrueltyRisk(House h, Means m) => Math.Clamp(m.Risk * (1 - .06 * (Cunning(h.Circle) - 5)), .02, .5) * (h.Screens is Buy or Black ? .6 : 1);
    /// <summary>What it costs when it does: loyalty of the Reds, standing, and the Rising there and in the other provinces of the House.</summary>
    public const double ScandalRed = 16, ScandalShame = 7, ScandalHere = 22, ScandalElsewhere = 6;
    /// <summary>Whether there is enough to dig in a province to be worth such means.</summary>
    public static bool Digs(int region, int mines) => Lore.Regions[region].Helium + MineHelium(region) * mines >= 2;

    // ---------------------------------------------------------------- guests

    /// <summary>Order.Choice of a declaration of war that breaks a truce, and of what happens to a guest.</summary>
    public const int BreakTruce = 1, GuestHome = 0, GuestDead = 1;
    /// <summary>Turns of a truce that is sealed with a guest. In House Raa a guest is sacred, so there it holds even longer.</summary>
    public static int GuestTruce(int turns, HouseId host) => (int)Math.Round(TruceTurns(turns) * 1.5) + (host == HouseId.Raa ? 2 : 0);
    /// <summary>What it costs to break a truce, without a guest and with one: standing and the loyalty of the Golds. House Raa pays double for a broken word of its own.</summary>
    public static double BreakShame(HouseId h, bool guest) => (guest ? 20 : 12) * (h == HouseId.Raa ? 2 : 1);
    public static double BreakGold(bool guest) => guest ? 12 : 6;
    public const double BreakPrice = 16;
    /// <summary>Chance each turn that a guest gets away. In a war with the House that keeps them they try harder, and from House Raa hardly anybody wants to leave.</summary>
    public static double GuestEscape(HouseId host, bool war, double pace) => (war ? .12 : .03) * pace * (host == HouseId.Raa ? .4 : 1);
    /// <summary>Turns that a truce still holds after its guest has got away.</summary>
    public const int AfterEscape = 2;
    /// <summary>Loyalty that a guest loses each turn far from home, and what somebody who came home feels.</summary>
    public const double GuestDrift = .3, GuestReturn = 8;
    /// <summary>For a guest who is sent home although no truce protects them any more. For a dead one: standing, Golds, the own circle, and the fear of every Gold in reach.</summary>
    public const double GuestFame = 4, GuestGold = 3, MurderShame = 28, MurderGold = 18, MurderCircle = 10, MurderFear = 15;

    // ---------------------------------------------------------------- the Southern Ice

    /// <summary>Most war bands of Obsidians that follow one House, and what each adds to the strength of all its troops. Those who stay by choice fight better.</summary>
    public const int MostBands = 4; public const double BandStrength = .05, FreeStrength = .065;
    public static double Obsidians(int bands, bool free) => 1 + bands * (free ? FreeStrength : BandStrength);
    /// <summary>What a war band costs, and how people like to see it: the Reds are afraid, and the Grays feel replaced.</summary>
    public const double BandCredits = 26, BandHelium = 6, BandFear = 5, BandGray = 3;
    /// <summary>Loyalty that the Golds lose with a House that tells the Obsidians the truth, and with a master who does it himself. The Reds hear of it with joy.</summary>
    public const double TruthGold = 9, TruthOwnGold = 18, TruthRed = 5, TruthPrice = 18;
    /// <summary>Red loyalty from which the Obsidians follow whoever told them. Below that they ask what became of the other lowColors there, and join the Rising.</summary>
    public const double TruthTrust = 55;
    /// <summary>Chance that they believe a stranger. A cunning Politico finds the right voice for it.</summary>
    public static double TruthChance(House h) => Math.Clamp(.15 + .05 * Cunning(h.Circle), .25, .7);

    // ---------------------------------------------------------------- the manners of House Raa

    /// <summary>House Raa has no use for pomp: Triumphs and galas bring it no standing and no influence.</summary>
    public static bool Plain(HouseId h) => h == HouseId.Raa;
    /// <summary>What remains of the pay of the legions in a House that wastes nothing.</summary>
    public static double Thrift(HouseId h) => h == HouseId.Raa ? .9 : 1;
}

public static partial class Checker
{
    /// <summary>True when somebody of this House lives in the other one as a guest, or the other way round.</summary>
    public static bool Pledged(PlayerView v, RivalView r) => v.Me.Circle.Any(p => p.GuestOf == r.Seat) || r.Circle.Any(p => p.GuestOf == v.Seat);
    /// <summary>Why House Raa makes no peace with a House that broke its word, or null.</summary>
    /// <summary>Whether this turn's answers already make peace with a House. Then nothing else has to be offered to it.</summary>
    static bool Pledged(PlayerView v, IReadOnlyList<Order> queued, int house) => queued.Any(q => q is { Kind: OrderKind.Answer, Choice: 0 } && v.Me.Decisions.Any(d => d.Id == q.Decision && d.FromHouse == house && d.Key is "truce" or "guest"));
    const string Agreed = "You are about to sign a truce.";
    /// <summary>Why an order against a House comes to nothing although the rules accept it: this turn's answer makes peace with that House before anybody marches or flies. A claim lets no truce begin, so then the order stands.</summary>
    public static string? Signing(PlayerView v, IReadOnlyList<Order> queued, Order o) =>
        (o.Kind switch { OrderKind.March or OrderKind.IronRain => o.Region >= 0 && o.Region < v.Regions.Count ? v.Regions[o.Region].Owner : -1, OrderKind.Fleet or OrderKind.Duel or OrderKind.OfferTruce => o.House, _ => -1 }) is >= 0 and var foe
        && v.Rival(foe) is { Claiming: false } && !v.Me.Claiming && queued.All(q => q.Kind != OrderKind.PressClaim) && Pledged(v, queued, foe) ? Agreed : null;
    static string? Grudge(PlayerView v, RivalView r) => r.Remembers ? "You broke your word to House Raa. It does not forget." : v.Me.Id == HouseId.Raa && v.Me.Broken.Contains(r.Seat) ? "They broke their word to you, and House Raa does not forget." : null;

    /// <summary>The orders of the hidden city, the mines, the guests and the ice.</summary>
    static string? Realm(PlayerView v, IReadOnlyList<Order> queued, Order o)
    {
        var me = v.Me; bool land = o.Region >= 0 && o.Region < v.Regions.Count;
        switch (o.Kind)
        {
            case OrderKind.Cruelty:
                if (!land || !v.IsMine(o.Region)) return "Only possible in your own provinces."; if (Balance.CrueltyOf(o.Key) == null) return "Unknown means.";
                return !Balance.Digs(o.Region, v.Regions[o.Region].Mines) ? "There is too little helium-3 here." : v.Regions[o.Region].Cruelty != "" && v.Regions[o.Region].CrueltyEnds >= v.Turn ? $"It is already being done here, until turn {v.Regions[o.Region].CrueltyEnds}."
                    : me.Strikes(o.Region) && o.Key != "gas" ? "Nobody works here until the strike is over." : queued.Any(q => q.Kind == OrderKind.Cruelty) ? "One such order each turn. More would be noticed." : null;
            case OrderKind.Hostage:
                if (v.Rival(o.House) is not { Alive: true } r) return "Unknown House."; if (me.Circle.Find(p => p.Id == o.Person) is not { } g) return "Unknown person.";
                return Grudge(v, r) ?? (me.Claiming || r.Claiming ? "No truce during a claim." : me.Circle.Any(p => p.GuestOf >= 0) ? "One of your circle is already a guest elsewhere. You cannot spare two."
                    : r.Circle.Any(p => p.GuestOf == v.Seat) ? "One of theirs already lives with you. That is pledge enough." : Pledged(v, queued, o.House) ? Agreed : queued.Any(q => q.Kind is OrderKind.Hostage || q.Kind == OrderKind.OfferTruce && q.House == o.House) ? "You have already made an offer." : queued.Any(q => q.Kind == OrderKind.DeclareWar && q.House == o.House) ? "You are about to declare war on them." : null);
            case OrderKind.SendHome:
                if (v.Rivals.SelectMany(x => x.Circle).FirstOrDefault(p => p.Id == o.Person && p.GuestOf == v.Seat) == null) return "This person does not live with you."; if (o.Choice is not (Balance.GuestHome or Balance.GuestDead)) return "Unknown order.";
                return o.Choice == Balance.GuestDead && me.Id == HouseId.Raa ? "A guest is sacred in House Raa." : queued.Any(q => q.Kind == OrderKind.SendHome && q.Person == o.Person) ? "Already ordered." : null;
            default:
                if (!land || o.Region != Lore.SouthernIce) return "Only the Obsidians of the Southern Ice would listen."; if (v.TruthTold) return "They know already."; if (v.Regions[o.Region].Owner == Region.Rebels) return "The Rising has told them long ago.";
                return !v.IsMine(o.Region) && me.Watched[o.Region] < v.Turn ? "You need informants there first." : queued.Any(q => q.Kind == OrderKind.Truth) ? "Already ordered." : null;
        }
    }
    /// <summary>Why no war band of Obsidians can be raised here, or null. It is an order to recruit with the Key "obsidians".</summary>
    static string? Bands(PlayerView v, IReadOnlyList<Order> queued, Order o)
    {
        if (o.Region != Lore.SouthernIce || !v.IsMine(o.Region)) return "Obsidians come only from the Southern Ice."; if (o.Amount != 1) return "One war band each turn.";
        return v.TruthTold && !v.Me.Freed ? "They know that Golds are no gods, and follow nobody who hid it." : v.Me.Obsidians >= Balance.MostBands ? $"{Balance.MostBands} war bands follow you. The clans have no more to give." : queued.Any(q => q.Kind == OrderKind.Recruit && q.Key == "obsidians") ? "One war band each turn." : null;
    }
}
