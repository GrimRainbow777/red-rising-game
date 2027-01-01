namespace RedRising.Rules;

public readonly record struct Price(int Command, double Credits = 0, double Helium = 0, double Influence = 0);
public readonly record struct Income(double Credits, double Helium, double Influence, double Upkeep);

/// <summary>Every tunable number and formula that the screen also needs to show.</summary>
public static partial class Balance
{
    static int Provinces(MatchConfig c) => Lore.Count(c.Map);
    /// <summary>If the Rising holds this many provinces, every House loses.</summary>
    public static int RebelLimit(MatchConfig c) => (int)Math.Round(Provinces(c) * .46);
    public const int MaxWorks = 3;
    public const double ClaimStanding = 35;

    /// <summary>Above 1 in short matches and below 1 in long ones: income, unrest and politics all move at this speed.</summary>
    public static double Pace(MatchConfig c) => Math.Clamp(Math.Pow(40.0 / c.Turns, .4), .5, 1.6);
    /// <summary>Provinces needed for a claim: fewer with many Houses, more in matches that are long for their map.</summary>
    public static int ClaimRegions(MatchConfig c)
    {
        double usual = c.Map switch { MapSize.Mars => 40, MapSize.Luna => 70, MapSize.Core => 80, _ => 95 };
        return (int)Math.Round(Provinces(c) * (c.Seats.Count switch { <= 2 => .5, 3 => .39, 4 => .33, 5 => .29, _ => .26 }) * Math.Clamp(Math.Pow(c.Turns / usual, .25), .8, 1.15));
    }
    /// <summary>Turns that a claim must be held. The Senate stands behind whoever carries the Dawn Scepter, so they need fewer.</summary>
    public static int ClaimHold(MatchConfig c, bool scepter = false) => ClaimHold(c.Turns, scepter);
    public static int ClaimHold(int turns, bool scepter = false) => Math.Clamp((int)Math.Round(turns / 14.0), 3, 8) is var hold && scepter ? Math.Max(2, (int)Math.Round(hold * .67)) : hold;
    /// <summary>Standing from which the Senate lets a House court the Praetorians.</summary>
    public const double SenateStanding = 40;
    /// <summary>The longest match in which an Iron Rain is still an ordinary order.</summary>
    public static int UsualTurns(MapSize m) => m switch { MapSize.Mars or MapSize.Luna => 40, MapSize.Core => 60, _ => 80 };
    /// <summary>Turns of a truce, in a match of this length.</summary>
    public static int TruceTurns(int turns) => Math.Max(4, turns / 5);
    /// <summary>Turns that the fleet needs after an Iron Rain, and a champion after a challenge.</summary>
    public static int RestTurns(double pace) => Math.Max(3, (int)Math.Round(5 / pace));

    public const int ProvincesPerCommand = 7;
    public static int Commands(PlayerView v) => Commands(v.Me, v.IsMine(v.Throne), v.Mine.Count);
    public static int Commands(House h, bool throne, int provinces) => 4 + (throne ? 1 : 0) + provinces / ProvincesPerCommand - (h.Mood(Color.Copper).Obedience >= Obedience.Striking ? 1 : 0);

    /// <summary>Everything that is paid in credits costs this much more for each province of the realm.</summary>
    public const double PerProvince = .05;
    /// <summary>Influence that each reform in force adds to the price of the next one.</summary>
    public const double NextReform = 8;
    public static double RealmPrice(int provinces) => 1 + PerProvince * provinces;
    /// <summary>Helium-3 that each legion burns when it attacks or flies to another world.</summary>
    public const double Fuel = 1;
    public static Price PriceOf(House me, Order o)
    {
        double inf = me.Id == HouseId.Julii ? 1.2 : 1, size = RealmPrice(me.Land);
        double R(double x) => Math.Round(x); double Credits(double x) => R(x * size);
        Price Flight(double fuel, double toll, World a, World b) => new(1, PaysOnRoad(me, a, b) ? Credits(toll) : 0, Math.Ceiling(fuel * FlightShare(me, a, b)));
        return o.Kind switch
        {
            OrderKind.Favor => new(1, Credits(10)),
            OrderKind.Intimidate => new(1),
            OrderKind.Recruit when o.Key == "obsidians" => new(1, Credits(BandCredits), BandHelium),
            OrderKind.Cruelty => new(1, Credits(CrueltyOf(o.Key)?.Credits ?? 0)),
            OrderKind.Hostage => new(0, 0, 0, R(5 * inf)),
            OrderKind.Truth => new(1, 0, 0, me.Holds(o.Region) ? 0 : R(TruthPrice * inf)),
            OrderKind.Recruit => new(1, Credits(o.Amount * (8 - (me.Has("pension") ? 2 : 0) - (me.Worlds.Contains(World.Mercury) ? 2 : 0) - (o.Region == Lore.Callisto ? CallistoDiscount : 0) - (me.Id == HouseId.Telemanus ? 1 : 0))), o.Amount * 3),
            // Legions walk for free on their own world inside the realm. An attack and a flight to another world burn helium-3.
            OrderKind.March => Lore.Crosses(o.From, o.Region) ? Flight(o.Amount * Fuel, o.Amount * LegionToll, Lore.Regions[o.From].World, Lore.Regions[o.Region].World) : new(1, 0, !me.Holds(o.Region) ? o.Amount * Fuel : 0),
            OrderKind.IronRain => new(1, Credits(10), R((RainFuel + 2 * o.Amount) * (1 - PrizeFuel * me.Prizes) * (me.Has("sect") ? .5 : 1) * (me.Worlds.Contains(World.Venus) ? .5 : 1)), me.LongMatch ? R(BlessingPrice * inf) : 0),
            OrderKind.Fleet => Flight(FleetFuel, FleetToll, me.Orbit, o.World),
            OrderKind.Build => new(1, Credits(24), 5),
            OrderKind.Informants => new(1, 0, 0, R(6 * inf * (me.Has("census") ? .5 : 1))),
            OrderKind.Crackdown => new(1, Credits(10)),
            OrderKind.Relief => new(1, Credits(12)),
            OrderKind.Court => new(1, 0, 0, R(10 * inf)),
            OrderKind.Parley => new(1, Credits(10), 0, R(12 * inf)),
            OrderKind.Appoint => new(1),
            OrderKind.Reward => new(1, Credits(10), 0, R(4 * inf)),
            OrderKind.Suborn => new(1, 0, 0, R(14 * inf)),
            OrderKind.Duel => new(1, 0, 0, R(8 * inf)),
            OrderKind.DeclareWar => new(0, 0, 0, o.Choice == BreakTruce ? R(BreakPrice * inf) : me.Entitled(o.House) ? 0 : R(10 * inf)),
            OrderKind.Sell => new(0, 0, o.Amount),
            OrderKind.Buy => new(0, Math.Ceiling(o.Amount * BuyPrice(me))),
            OrderKind.OfferTruce => new(0, 0, 0, R(5 * inf)),
            OrderKind.Reform => new(1, 0, 0, R((ReformCost(o.Key) + NextReform * me.Reforms.Count) * inf)),
            OrderKind.PressClaim => new(1, 0, 0, R(30 * inf)),
            OrderKind.Triumph or OrderKind.Docks or OrderKind.Screens => CrownPrice(o, size, inf),
            OrderKind.Answer => AnswerPrice(me, o),
            _ => new(0),
        };
    }

    static int ReformCost(string key) { foreach (var r in Lore.Reforms) if (r.Key == key) return r.Cost; return 0; }
    static Price AnswerPrice(House me, Order o)
    {
        foreach (var d in me.Decisions) if (d.Id == o.Decision) return Events.Of(d.Key).Options is var options && o.Choice >= 0 && o.Choice < options.Length ? options[o.Choice].Price : default;
        return default;
    }

    /// <summary>What each point of an Imperator's Command above 5 adds to the strength of the troops.</summary>
    public const double PerCommand = .04;
    public static double TroopQuality(House h) =>
        (1 + PerCommand * ((h.Holder(Office.Imperator)?.Command ?? 3) - 5))
        * Willingness(h)
        * (h.Holder(Office.Imperator)?.Trait == Trait.Ruthless ? 1.08 : 1)
        * (h.Id == HouseId.Bellona ? 1.12 : 1) * (h.Has("merit") ? 1.1 : 1) * (h.Worlds.Contains(World.Jupiter) ? 1.15 : 1) * Obsidians(h.Obsidians, h.Freed);
    /// <summary>What the mood of the Golds and the Grays does to the troops. Nobody outside the House can see it.</summary>
    public static double Willingness(House h) => (.7 + .3 * h.Mood(Color.Gold).Output) * (.7 + .3 * h.Mood(Color.Gray).Output);
    /// <summary>The same for a rival, from what everybody knows: their Imperator, their House, their reforms and their worlds. The mood of their Colors stays secret.</summary>
    public static double KnownQuality(RivalView r)
    {
        var imperator = r.Circle.Serving(Office.Imperator);
        return Obsidians(r.Obsidians, r.Freed) * (1 + PerCommand * ((imperator?.Command ?? 3) - 5)) * (imperator?.Trait == Trait.Ruthless ? 1.08 : 1) * (r.Id == HouseId.Bellona ? 1.12 : 1) * (r.Reforms.Contains("merit") ? 1.1 : 1) * (r.Worlds.Contains(World.Jupiter) ? 1.15 : 1);
    }
    /// <summary>How well the garrison of a province that belongs to somebody else fights, as far as the player can know.</summary>
    public static double KnownDefense(PlayerView v, RegionView t) => v.Rival(t.Owner) is { } r ? KnownQuality(r) * LastStand(r.Regions) * HomeGround(r.Id) : 1;
    /// <summary>Legions that a rival could move into this province from next door in the same turn, as far as the player can know.</summary>
    public static int Reinforcements(PlayerView v, RegionView t) { int n = 0; if (t.Owner >= 0) foreach (int l in v.Links(t.Id)) if (v.Regions[l] is var r && r.Owner == t.Owner) n += Math.Max(0, (r.Troops ?? 4) - 1); return n; }
    /// <summary>Extra strength a House has only on its own ground.</summary>
    public static double HomeGround(HouseId h) => h == HouseId.Raa ? 1.15 : 1;

    /// <summary>Most legions that one order can raise.</summary>
    public const int MostRecruits = 10;
    /// <summary>The Iron Rain multiplies the strength of the legions that fall. Each fort adds a share to the strength of the defenders.</summary>
    public const double RainBonus = 1.3, FortBonus = .2;
    /// <summary>Helium-3 that an Iron Rain burns before the first legion is counted. Each legion burns 2 more.</summary>
    public const double RainFuel = 10;
    /// <summary>In a long match an Iron Rain needs this many legions at once, and the blessing of the Whites, who give it only to a House with this much standing, for this much influence.</summary>
    public const int GrandRain = 8; public const double BlessingStanding = 35, BlessingPrice = 12;
    /// <summary>Helium-3 that the fleet burns on its way to the orbit of the next world.</summary>
    public const double FleetFuel = 8;
    /// <summary>Chance that a fleet drives off another one with its guns. The Command of the two Imperators counts, and every captured ship that one side has more.</summary>
    public static double FleetChance(IEnumerable<Person> mine, IEnumerable<Person> theirs, int ships = 0)
    {
        static int Command(IEnumerable<Person> c) => c.Serving(Office.Imperator)?.Command ?? 3;
        return Math.Clamp(.5 + .1 * (Command(mine) - Command(theirs)) + PrizeEdge * ships, .1, .9);
    }
    /// <summary>The enemy whose fleet has to be beaten before one can lie over this world: the one with the best Imperator.</summary>
    public static RivalView? Guarding(PlayerView v, World w) => v.Rivals.Where(r => r.Alive && r.Relation == Relation.War && r.Orbit == w).OrderBy(r => FleetChance(v, r)).FirstOrDefault();
    /// <summary>
    /// Everything that an Iron Rain on this province needs besides legions, war and helium-3, whether it is there, and what to do about it. The first missing line is also the reason why the order is refused.
    /// </summary>
    public static List<(bool Met, string Need, string Missing)> RainNeeds(PlayerView v, int region, int amount)
    {
        var w = Lore.Regions[region].World; string world = Lore.Of(w).InText; List<(bool, string, string)> list = [];
        if (w == World.Luna && v.HomeFleet) list.Add((false, "The Sovereign's home fleet is gone", "The Sovereign's home fleet guards Luna while the Praetorians hold the Citadel."));
        else if (v.Worlds.Count() > 1) list.Add((v.Me.Orbit == w, $"Your fleet lies over {world}", $"Send your fleet to {world} first."));
        list.Add((v.Me.Mood(Color.Blue).Obedience < Obedience.Striking, "The Blues are willing to fly", "The Blues refuse to fly."));
        list.Add((v.Me.RainReady <= v.Turn, "The fleet is ready", $"The fleet is refitting until turn {v.Me.RainReady}."));
        if (!v.Me.LongMatch) return list;
        list.Add((v.Me.Standing >= BlessingStanding, "The Whites give their blessing", $"The Whites bless an Iron Rain only for a House with {BlessingStanding:0} standing."));
        list.Add((amount >= GrandRain, $"At least {GrandRain} legions fall together", $"In a match this long, at least {GrandRain} legions have to fall together."));
        return list;
    }
    /// <summary>A House down to its last provinces fights for its life.</summary>
    public static double LastStand(int provinces) => provinces <= 1 ? 2 : provinces == 2 ? 1.5 : provinces == 3 ? 1.2 : 1;
    /// <summary>What each province beyond an easy realm adds to the Rising in all of them.</summary>
    public const double TooLarge = .35;
    /// <summary>Provinces beyond this many are hard to govern, and rebels do well in them.</summary>
    public static int EasyRule(MatchConfig c) => EasyRule(Provinces(c), c.Seats.Count);
    public static int EasyRule(int provinces, int houses) => Math.Max(4, provinces / (houses + 1));
    /// <summary>
    /// How much the Rising grows in a province each turn, reason by reason, before the pace of the match. Land without a House belongs to a minor one.
    /// Progress is the share of the match that is over, and rebels is the number of rebel provinces next door.
    /// </summary>
    public static List<(double By, string Why)> RisingGrowth(House? h, int region, int provinces, int easyRule, double progress, bool open, bool claim, int rebels, bool secret = false, int city = 0)
    {
        double red = h?.Mood(Color.Red).Loyalty ?? 38;
        List<(double By, string Why)> g = [((60 - red) / 60 * 3.2, red < 60 ? "unhappy Reds" : "loyal Reds"), (Lore.Regions[region].Helium * .2, "helium-3 to dig"), (Lore.Regions[region].World == World.Mars ? .9 + 3.3 * progress : .5 + 2 * progress, "time")];
        if (h != null)
        {
            g.Add((h.Quota switch { Quota.Merciful => -.7, Quota.Brutal => 1.6, _ => 0 }, $"{h.Quota.ToString().ToLowerInvariant()} quota"));
            g.Add((-((h.Has("lungs") ? .7 : 0) + (h.Has("sky") ? 1.2 : 0)), "your reforms"));
            if (h.Id == HouseId.Augustus) g.Add((Math.Max(0, g.Sum(x => x.By)) * .1, "hatred of House Augustus"));
            g.Add((TooLarge * Math.Max(0, provinces - easyRule), "too many provinces for one House"));
            if (h.Claiming) g.Add((1.2, "your claim")); if (h.Bombed) g.Add((BombGrudge, "the city you bombed"));
        }
        else g = [.. g.Select(x => (x.By * .32, x.Why))]; // minor Houses live closer to their people
        if (h?.Screens == Black) g.Add((-BlackCalm, "black screens"));
        if (secret) g.Add((CityGrowth(city) * (h == null ? .32 : 1), city < Town ? "a hidden base on Mars" : "a hidden city on Mars"));
        if (open) g.Add((.5, "a Rising in the open")); if (claim) g.Add((.3, "a claim to the throne")); if (rebels > 0) g.Add((.9 * rebels, "rebels next door"));
        return g;
    }
    /// <summary>The sum of the same reasons in the same order, without the words.</summary>
    public static double RisingSum(House? h, int region, int provinces, int easyRule, double progress, bool open, bool claim, int rebels, bool secret, int city)
    {
        double red = h?.Mood(Color.Red).Loyalty ?? 38, a = (60 - red) / 60 * 3.2, b = Lore.Regions[region].Helium * .2, c = Lore.Regions[region].World == World.Mars ? .9 + 3.3 * progress : .5 + 2 * progress, sum;
        if (h != null)
        {
            sum = a + b + c; sum += h.Quota switch { Quota.Merciful => -.7, Quota.Brutal => 1.6, _ => 0 }; sum += -((h.Has("lungs") ? .7 : 0) + (h.Has("sky") ? 1.2 : 0));
            if (h.Id == HouseId.Augustus) sum += Math.Max(0, sum) * .1; sum += TooLarge * Math.Max(0, provinces - easyRule); if (h.Claiming) sum += 1.2; if (h.Bombed) sum += BombGrudge;
        }
        else sum = a * .32 + b * .32 + c * .32;
        if (h?.Screens == Black) sum += -BlackCalm; if (secret) sum += CityGrowth(city) * (h == null ? .32 : 1); if (open) sum += .5; if (claim) sum += .3; if (rebels > 0) sum += .9 * rebels; return sum;
    }
    /// <summary>The people of a province help its garrison. This is worth that many legions.</summary>
    public const double Militia = 3;
    public static double DefensePower(int troops, int forts, double quality) => (troops + Militia) * (1 + FortBonus * forts) * quality;
    /// <summary>Legions left after a battle that the attacker won. A narrow victory costs up to 60% of them.</summary>
    public static int Survivors(int sent, double attack, double defense) => Math.Max(1, (int)Math.Round(sent * (1 - .6 * defense / attack)));
    /// <summary>Legions that come back from a failed attack.</summary>
    public static int Returning(int sent) => (int)(sent * .35);

    /// <summary>Luck in battle: each side fights with 85% to 115% of its strength.</summary>
    public const double WorstLuck = .85, BestLuck = 1.15;
    /// <summary>Chance that an attack of this power beats that defense.</summary>
    public static double WinChance(double attack, double defense)
    {
        if (attack <= 0) return 0; if (defense <= 0) return 1;
        // For each luck of the defenders, the share of the attackers' luck that is enough. Up to a everything is, and from b on nothing.
        double r = defense / attack, luck = BestLuck - WorstLuck, a = Math.Clamp(WorstLuck / r, WorstLuck, BestLuck), b = Math.Clamp(BestLuck / r, WorstLuck, BestLuck);
        return Math.Clamp((a - WorstLuck + (BestLuck * (b - a) - r * (b * b - a * a) / 2) / luck) / luck, 0, 1);
    }
    /// <summary>
    /// What the player's own staff would estimate, counting other columns already ordered to the same place.
    /// Null when nobody knows the garrison. Me is the House as it will be when the battle begins, because other orders of the turn can change its mood first.
    /// More is a number of legions that the defender might still add this turn.
    /// </summary>
    public static double? Forecast(PlayerView v, Order o, IEnumerable<Order> queued, House me, int more = 0)
    {
        static double Weight(Order x) => x.Amount * (x.Kind == OrderKind.IronRain ? RainBonus : 1);
        var t = v.Regions[o.Region];
        if (t.Troops is not int troops) return null;
        return WinChance((Weight(o) + queued.Where(q => (q.Kind is OrderKind.March or OrderKind.IronRain) && q.Region == o.Region).Sum(Weight)) * TroopQuality(me), DefensePower(troops + more, t.Forts, KnownDefense(v, t)));
    }

    /// <summary>What a mine digs in this province, before bonuses. Only Mars has rich seams. Everywhere else a mine brings up other metals as well.</summary>
    public static double MineHelium(int region) => Lore.Regions[region].World == World.Mars ? 4 : 1.5;
    public static double MineCredits(int region) => Lore.Regions[region].World == World.Mars ? 0 : 2;
    /// <summary>The same in words: "4 helium-3", or "1.5 helium-3 and 2 credits".</summary>
    public static string MineText(int region, double pace) => FormattableString.Invariant($"{MineHelium(region) * pace:0.#} helium-3") + (MineCredits(region) * pace is > 0 and var c ? FormattableString.Invariant($" and {c:0.#} credits") : "");
    /// <summary>Credits that Io, the breadbasket, earns for each province of its owner at Jupiter and Saturn. Credits by which legions raised on Callisto are cheaper.</summary>
    public const double IoHarvest = 2, CallistoDiscount = 2;
    public static bool Rim(int region) => Lore.Regions[region].World is World.Jupiter or World.Saturn;
    /// <summary>What remains of the credits of a province on Mars while the docks of Phobos are closed.</summary>
    public const double DocksShare = .75;
    /// <summary>What makes a province of this match special, whoever holds it now.</summary>
    public static string? Perk(PlayerView v, int region) => region == Lore.Citadel && v.Regions[region].Owner is >= 0 and var master && master != v.Seat
        ? $"The Praetorians serve whoever holds the Citadel. While somebody claims the seat, and on the last {GuardTurns(v.Turns)} turns of the match, they may open the gates to a House with far more standing."
        : region == Lore.Citadel && v.Regions[region].Owner == Region.Rebels ? null : Perk(region, v.IsMine(region), v.Pace, v.Scepter == v.Seat);
    /// <summary>What makes a province special, in one sentence, or null. Mine is true for the House that holds it.</summary>
    public static string? Perk(int region, bool mine = false, double pace = 1, bool scepter = false) => region switch
    {
        Lore.Phobos => $"Trade port of Mars. While rebels or an enemy of yours hold it, your provinces on Mars earn {(1 - DocksShare) * 100:0}% fewer credits, and helium-3 sells for half. Whoever holds it can also take a toll from everybody else, or close the docks to all of them.",
        _ when region == Lore.SouthernIce => $"Home of the Obsidians. Whoever holds it can raise war bands here, for as long as the clans believe that Golds are gods.",
        Lore.Citadel when mine => $"The Praetorians serve you while your standing is at least {GuardPatience(scepter):0}. Below that they may open the gates to a House with far more, above all while somebody claims the seat.",
        Lore.Citadel => $"With {SenateStanding:0} standing you can court the Praetorians. That way the Senate also hands over the Dawn Scepter, and your claim is won sooner.",
        Lore.Io => $"Breadbasket of the Rim. Its owner earns {IoHarvest * pace:0.#} credits a turn for each province they hold at Jupiter and Saturn.",
        Lore.Callisto => $"Training grounds. Legions raised here cost {CallistoDiscount:0} fewer credits each.",
        Lore.Hildas or Lore.Ceres => $"Resting place on the road to the Rim. Whoever holds a station of the Belt burns half as much helium-3 on every flight there or away from there, and takes a toll from all others: {LegionToll:0} credit for each legion and {FleetToll:0} for a fleet. Enemies are turned away and burn twice as much.",
        _ => null,
    };

    /// <summary>Credits that a market adds, before bonuses. This many legions in each province serve without pay.</summary>
    public const double MarketYield = 3, Wage = .7; public const int FreeLegions = 3;
    /// <summary>Loyalty that the Grays lose in a turn when they are not paid.</summary>
    public const double UnpaidHurt = 6;
    /// <summary>Legions that go home when this many credits of their pay are missing.</summary>
    public static int Deserters(double missing) => (int)Math.Ceiling(missing / 2);
    /// <summary>What the quota does to the helium-3 that the Reds dig.</summary>
    public static double QuotaYield(Quota q) => q switch { Quota.Merciful => .7, Quota.Brutal => 1.4, _ => 1 };
    public static Income IncomeOf(House h, IEnumerable<(int Id, int Mines, int Markets, int Troops)> regions, double pace) => Earned(h, [.. regions], pace);
    public static Income IncomeOf(GameState s, House h, double pace)
    {
        Span<(int, int, int, int)> land = stackalloc (int, int, int, int)[s.Regions.Count]; int n = 0; foreach (var r in s.Regions) if (r.Owner == h.Seat) land[n++] = (r.Id, r.Mines, r.Markets, r.Troops); return Earned(h, land[..n], pace);
    }
    public static Income IncomeOf(PlayerView v)
    {
        Span<(int, int, int, int)> land = stackalloc (int, int, int, int)[v.Mine.Count]; for (int i = 0; i < land.Length; i++) { var r = v.Mine[i]; land[i] = (r.Id, r.Mines, r.Markets, r.Troops ?? 0); } return Earned(v.Me, land, v.Pace);
    }
    static Income Earned(House h, ReadOnlySpan<(int Id, int Mines, int Markets, int Troops)> regions, double pace)
    {
        double cr = 14, he = 3, inf = 4 + (h.Id == HouseId.Lune ? 3 : 0) + (h.Has("census") ? 2 : 0) + (h.Worlds.Contains(World.Luna) ? 5 : 0); foreach (var p in h.Circle) if (p.Trait == Trait.Beloved) inf++;
        if (h.Worlds.Contains(World.Earth)) cr += 12;
        double troops = 0, rim = 0; int count = 0, trade = 0; bool io = false;
        foreach (var r in regions)
        {
            var info = Lore.Regions[r.Id]; count++; troops += r.Troops;
            if (h.Strikes(r.Id)) continue;
            cr += (info.Credits + MarketYield * r.Markets + MineCredits(r.Id) * r.Mines) * (h.DocksShut && info.World == World.Mars ? DocksShare : 1); he += (info.Helium + MineHelium(r.Id) * r.Mines) * (1 + (CrueltyOf(h.Cruel.GetValueOrDefault(r.Id, ""))?.More ?? 0)); inf += info.Influence;
            if (Rim(r.Id)) rim++; if (r.Id == Lore.Io) io = true; if (info.World == World.Mars) trade++;
        }
        if (io) cr += IoHarvest * rim;
        cr *= h.Mood(Color.Silver).Output * (h.Id == HouseId.Julii ? 1.15 : 1) * (h.Has("charter") ? 1.15 : 1);
        he *= h.Mood(Color.Red).Output * (h.Id == HouseId.Augustus ? 1.5 : 1) * (h.Has("laurel") ? 1.25 : 1) * (h.Worlds.Contains(World.Mars) ? 1.25 : 1)
            * QuotaYield(h.Quota);
        inf = inf * (.4 + .6 * h.Mood(Color.Copper).Output) + FameInfluence(h);
        return new((cr + Tolls(h, trade)) * pace, he * pace, inf * pace, Math.Max(0, troops - FreeLegions * count) * Wage * Thrift(h.Id) * RealmPrice(count) * pace);
    }
    /// <summary>Influence that comes with standing, before the pace of the match.</summary>
    public static double FameInfluence(House h) => h.Standing / 25;
    /// <summary>Standing drifts toward this value. People look up to whoever sits on the throne, or rules a whole world.</summary>
    public static double NaturalStanding(House h, bool throne) => 40 + (throne ? 12 : 0) + 4 * h.Worlds.Count;
    public static double StandingDrift(House h, bool throne, double pace) => ((NaturalStanding(h, throne) - h.Standing) * .05 + (h.Screens == Buy ? BoughtFame : 0)) * pace;

    /// <summary>Credits for one unit of helium-3, sold or bought. All of it goes through Phobos, so both are worse while the docks there are closed.</summary>
    public static double SellPrice(House h) => h.DocksShut ? .5 : h.SellsAlone ? ClosedPrice : 1;
    public static double BuyPrice(House h) => h.DocksShut ? 3 : 2;
    /// <summary>Favor at which a minor House joins, and what every rival loses there when someone else comes courting.</summary>
    public const double CourtGoal = 100, CourtRivalry = 12;
    public static double CourtGain(House h, int region) => (40 + h.Standing / 4) * CourtEase(region);
    /// <summary>Well guarded minor Houses take longer to win over: 1 for a guard of 4 legions, about half for the Citadel.</summary>
    public static double CourtEase(int region) => 1 / (1 + .11 * Math.Max(0, Lore.Regions[region].Guard - 4));
    public static double FavorGain(Mood m) => 13 / (1 + m.Spoiled);
    /// <summary>The Color that resents a favor to another.</summary>
    public static Color Resents(Color favored) => favored switch
    {
        Color.Gold => Color.Copper, Color.Silver => Color.Gold, Color.Copper => Color.Silver,
        Color.Blue => Color.Gray, Color.Gray => Color.Blue, _ => Color.Gold,
    };

    // ---------------------------------------------------------------- the mood of the Colors

    /// <summary>Loyalty that a favor costs with the Color that resents it. How much a favor spoils a Color for the next one.</summary>
    public const double Resentment = 3, Spoiling = .5;
    /// <summary>Fear that a threat brings, and the loyalty it costs.</summary>
    public const double ThreatFear = 25, ThreatHurt = 5;
    /// <summary>What it adds to the Rising in every province of the House when the Reds are threatened.</summary>
    public const double ThreatRising = 4;
    /// <summary>Loyalty that is forgotten each turn, or anger that cools. In between a Color stays as it is.</summary>
    public static double LoyaltyDrift(House h, Mood m, double pace) => (m.Loyalty > 50 ? h.Worlds.Contains(World.Saturn) ? 0 : -.5 : m.Loyalty < 30 ? .5 : 0) * pace;
    public static double FearFade(double pace) => pace;
    /// <summary>What the quota does to the loyalty of the Reds each turn.</summary>
    public static double QuotaMood(Quota q, double pace) => q switch { Quota.Merciful => 1.2, Quota.Brutal => -1.8, _ => -.4 } * pace;
    /// <summary>Loyalty that a war costs each turn with everyone who has to fight it or pay for it.</summary>
    public static double WarWeariness(double pace) => .45 * pace;
    public static bool TiresOfWar(Color c) => c is not (Color.Gold or Color.Copper);

    // ---------------------------------------------------------------- the Rising

    /// <summary>A crackdown works from the first number on, a province can rise up from the second, and from the third its owner notices once the Rising is public.</summary>
    public const double CrackdownFrom = 20, UprisingFrom = 65, NoticedFrom = 50;
    /// <summary>What an uprising turns into: the stronger the Rising in the province and the angrier the Reds, the worse.</summary>
    public static Uprising UprisingMood(double rising, double redLoyalty) => rising + .8 * (50 - redLoyalty) is var heat && heat < 56 ? Uprising.Strike : heat < 67 ? Uprising.Raid : Uprising.Massacre;
    /// <summary>Turns that a strike lasts unless relief or a crackdown ends it. Most helium-3 and credits that a raid carries off. Loyalty that Golds and Silvers lose when a province is taken in a massacre.</summary>
    public const int StrikeTurns = 3; public const double RaidHelium = 10, RaidCredits = 15, MassacreHurt = 2;
    /// <summary>What the hidden base adds to the Rising in every province. Informants who report from its province find it with this chance each turn.</summary>
    public const double BaseGrowth = .5, BaseFind = .035;
    /// <summary>Storming the base costs this many credits. It brings standing and takes away this much of the Rising in every province. An agreement with it does that only for the House that makes it.</summary>
    public const double StormPrice = 25, StormFame = 7, StormRelief = 8, StormHurt = 6, PactRelief = 25, PactLoyalty = 8, PactGold = 8;
    public static double CrackdownPower(House h) => h.Has("quality") ? 45 : 30;
    /// <summary>What a crackdown does with the Reds, and what it does to the Rising where there was almost none.</summary>
    public const double CrackdownFear = 8, CrackdownHurt = 5, CrackdownBackfire = 9, BackfireHurt = 7;
    public const double ReliefPower = 15; public const double ReliefLoyalty = 4;
    /// <summary>Red loyalty from which rebels begin to listen, and the chance that they accept the terms.</summary>
    public const double ParleyLoyalty = 30;
    public static double ParleyChance(House h) => h.Bombed ? 0 : Math.Clamp((h.Mood(Color.Red).Loyalty - ParleyLoyalty) / 50, 0, 1);
    /// <summary>Loyalty won with the Reds and lost with the Golds when rebels accept terms.</summary>
    public const double ParleyMood = 6;
    /// <summary>What two of the reforms do at once in every province: they take away this much, or leave this share.</summary>
    public const double LungsRelief = 8, SkyShare = .5;

    // ---------------------------------------------------------------- standing

    /// <summary>What a loss of standing really comes to.</summary>
    public static double Shame(HouseId h, double loss) => loss * (h == HouseId.Lune ? 1.25 : 1);
    /// <summary>A war without a just cause costs standing and the loyalty of the Golds, and so does taking a minor House by force.</summary>
    public const double WarShame = 5, WarGold = 4, MinorShame = 5, MinorGold = 3;
    /// <summary>What it adds to the Rising in a province when it is taken by force.</summary>
    public const double ConquestRising = 10;
    /// <summary>For a province won from a rival, one lost to a rival, a failed attack, and an attack thrown back.</summary>
    public const double VictoryFame = 6, LossShame = 5, DefeatShame = 4, DefenseFame = 4;
    /// <summary>Loyalty that a failed attack costs with the Grays, and fear that every Color loses when a province or a claim is lost. For the throne it is twice as much.</summary>
    public const double DefeatGray = 5, LossFear = 8;
    /// <summary>For a province lost to the Rising, one won back from it, a minor House won over, a claim that collapses, and an Heir who turns. The Heir also takes the trust of many Golds along.</summary>
    public const double UprisingShame = 7, ReturnFame = 4, CourtFame = 2, ClaimShame = 12, HeirShame = 14, HeirGold = 10;
    /// <summary>What it costs when a claim collapses. Whoever has held the seat against everybody for a turn or two falls less deep than somebody who only reached for it.</summary>
    public static double ClaimFall(int held) => Math.Max(ClaimShame / 2, ClaimShame - 3 * Math.Max(0, held));

    // ---------------------------------------------------------------- duels, bribes and the inner circle

    /// <summary>The terms of a duel, as Order.Choice.</summary>
    public const int ToTheDeath = 0, ToAYield = 1;
    /// <summary>What the winner gains in standing, influence and Gold loyalty, and what the loser loses in standing. A duel to a yield brings half of everything, and nobody dies.</summary>
    public static (double Fame, double Influence, double Gold, double Shame) Stakes(int terms) => terms == ToAYield ? (5, 4, 2, 4) : (10, 8, 4, 8);
    /// <summary>Standing that a refused duel costs, before Shame, and what it brings the challenger.</summary>
    public static double RefusalShame(HouseId h) => h == HouseId.Bellona ? 14 : 7;
    public const double RefusalFame = 3;

    /// <summary>The Cunning of a Politico, or what the House manages without one.</summary>
    public static int Cunning(IEnumerable<Person> circle) => circle.Serving(Office.Politico)?.Cunning ?? 3;
    /// <summary>Turns that informants report from the province they were sent to. From the lands around it they report 2 turns less.</summary>
    public static int InformantTurns(House h) => 4 + Cunning(h.Circle) / 3;
    /// <summary>Loyalty that a bribe takes, before the person's own nature counts.</summary>
    public static double BribePower(int cunning, int guard) => Math.Max(4, 16 + 2 * (cunning - guard));
    public static double BribeCaught(HouseId briber, int cunning, int guard, bool policed) => Math.Clamp(.3 + .05 * (guard - cunning) + (policed ? .25 : 0), .05, .9) * (briber == HouseId.Telemanus ? 2 : 1);
    public const double BribeShame = 6;

    /// <summary>Below this loyalty a person may turn on their House.</summary>
    public const double Breaking = 25;
    public static bool MayBetray(Person p) => p.Loyalty < Breaking && (p.Trait != Trait.Devoted || p.Loyalty <= 0);
    public static double BetrayalChance(double pace) => .2 * pace;
    /// <summary>Loyalty that a person gains or loses each turn because of the office they hold.</summary>
    public static double OfficeDrift(HouseId h, Person p, double pace)
    {
        double drift = p.Office == p.Wants ? .5 : p.Wants == Office.Heir ? -.7 : -.35;
        return (h == HouseId.Telemanus ? Math.Max(0, drift) : drift) * pace;
    }
    /// <summary>Loyalty that a patient person recovers each turn while it is below this.</summary>
    public const double PatientBelow = 55;
    public static double Patience(Person p, double pace) => p.Trait == Trait.Patient && p.Loyalty < PatientBelow ? pace : 0;
    /// <summary>Loyalty won or lost by taking an office. Leaving one they wanted hurts as much as losing it, so moving people back and forth gains nothing.</summary>
    public static double AppointMood(Person p, Office to) => to == p.Wants ? 16 : p.Office == p.Wants ? -18 : -4;
    /// <summary>The same for whoever has to make room and gets the other office instead.</summary>
    public static double DisplacedMood(Person old, Office lost, Office given) => given == old.Wants ? 10 : old.Wants == lost ? -18 : -7;
    /// <summary>Loyalty won by a reward, or lost by someone who has to watch another being rewarded.</summary>
    public static double RewardMood(Person p, bool chosen) => chosen ? 16 : p.Trait == Trait.Proud ? -4 : -1;

    // ---------------------------------------------------------------- the score at the last turn

    public const int ScoreProvince = 6, ScoreThrone = 15, ScoreWorld = 5, ScoreReform = 2;
    /// <summary>Points for each point of standing, and for each point of the average loyalty of the Colors.</summary>
    public const double ScoreStanding = .4, ScoreLoyalty = .3;
}

/// <summary>What the Senate counts for one House, before it is turned into points: provinces, whole worlds, the seat, standing, the average loyalty of the Colors, and reforms.</summary>
public sealed record Tally(int Provinces, int Worlds, bool Seat, double Standing, double Loyalty, int Reforms)
{
    public static Tally Of(GameState s, House h)
    {
        if (!h.Alive) return new(0, 0, false, 0, 0, 0); int land = 0; foreach (var r in s.Regions) if (r.Owner == h.Seat) land++;
        return new(land, h.Worlds.Count, s.Regions[Lore.Throne(s.Regions.Count)].Owner == h.Seat, h.Standing, h.Moods.Average(m => m.Loyalty), h.Reforms.Count);
    }
    /// <summary>The same for the player's own House on a turn of the match.</summary>
    public static Tally Of(PlayerView v) => new(v.Mine.Count(), v.Me.Worlds.Count, v.IsMine(v.Throne), v.Me.Standing, v.Me.Moods.Average(m => m.Loyalty), v.Me.Reforms.Count);
    /// <summary>A rival, counted only from what everybody can see. The loyalty of their Colors comes on top.</summary>
    public static Tally Seen(PlayerView v, RivalView r) => new(r.Regions, r.Worlds.Count, v.Regions[v.Throne].Owner == r.Seat, r.Standing, 0, r.Reforms.Count);
    /// <summary>The score: every part in points, rounded only at the end.</summary>
    public double Total => Math.Round(Provinces * Balance.ScoreProvince + (Seat ? Balance.ScoreThrone : 0) + Worlds * Balance.ScoreWorld + Standing * Balance.ScoreStanding + Loyalty * Balance.ScoreLoyalty + Reforms * Balance.ScoreReform);
    /// <summary>The parts in whole points. What rounding leaves over goes to the Colors, so that the parts always add up to the total.</summary>
    public (int Provinces, int Worlds, int Seat, int Standing, int Colors, int Reforms) Points
    {
        get
        {
            var (land, worlds, seat, name, laws) = (Provinces * Balance.ScoreProvince, Worlds * Balance.ScoreWorld, Seat ? Balance.ScoreThrone : 0, (int)Math.Round(Standing * Balance.ScoreStanding), Reforms * Balance.ScoreReform);
            return (land, worlds, seat, name, (int)Total - land - worlds - seat - name - laws, laws);
        }
    }
}

/// <summary>Decides whether an order is legal, using only what the player can see. The host runs the same check again.</summary>
public static partial class Checker
{
    public const int MaxSale = 999;
    public static (int Command, double Credits, double Helium, double Influence) Left(PlayerView v, IEnumerable<Order> queued)
    {
        int c = Balance.Commands(v); double cr = v.Me.Credits, he = v.Me.Helium, inf = v.Me.Influence;
        foreach (var q in queued) { var p = Balance.PriceOf(v.Me, q); c -= p.Command; cr -= p.Credits; he -= p.Helium; inf -= p.Influence; }
        return (c, cr, he, inf);
    }
    public static int Free(PlayerView v, IEnumerable<Order> queued, int region)
    {
        int n = v.Regions[region].Troops ?? 0; foreach (var q in queued) if (q.From == region && q.Kind is OrderKind.March or OrderKind.IronRain) n -= q.Amount; return n;
    }

    /// <summary>One column from every province next door with everything that is free there, as far as the helium-3 and the commands that are left will go. The shortest roads are paid first.</summary>
    public static List<Order> Columns(PlayerView v, IReadOnlyList<Order> queued, int region)
    {
        var (hands, _, fuel, _) = Left(v, queued); var all = new List<Order>(); Order March(int from, int n) => new(OrderKind.March) { From = from, Region = region, Amount = n }; double Burn(int from, int n) => Balance.PriceOf(v.Me, March(from, n)).Helium; int Idle(int from) => Free(v, queued, from);
        foreach (int from in v.Links(region).Where(x => v.IsMine(x) && Idle(x) > 0).OrderBy(x => Burn(x, Idle(x)) / Idle(x)).ThenByDescending(Idle).Take(hands > 0 ? hands : int.MaxValue))
        {
            int go = Enumerable.Range(1, Idle(from)).LastOrDefault(n => Burn(from, n) <= fuel); if (go > 0) { fuel -= Burn(from, go); all.Add(March(from, go)); }
        }
        return all;
    }

    /// <summary>Returns null when the order is fine, or a sentence that says why not.</summary>
    public static string? Problem(PlayerView v, IReadOnlyList<Order> queued, Order o)
    {
        if (v.Over) return "The match is over.";
        if (!v.Me.Alive) return "Your House has fallen.";
        var me = v.Me;
        bool regionOk = o.Region >= 0 && o.Region < v.Regions.Count;
        bool Same(OrderKind k) => queued.Any(q => q.Kind == k && q.Region == o.Region);
        bool war(int seat) => v.Rival(seat) is { } r && (r.Relation == Relation.War || queued.Any(q => q.Kind == OrderKind.DeclareWar && q.House == seat && q.Choice != Balance.BreakTruce));

        string? why = o.Kind switch
        {
            OrderKind.Favor or OrderKind.Intimidate =>
                !Enum.IsDefined(o.Color) ? "Unknown Color." :
                queued.Any(q => q.Kind is OrderKind.Favor or OrderKind.Intimidate && q.Color == o.Color) ? "One order a turn." : null,
            OrderKind.SetQuota => Enum.IsDefined(o.Quota) ? null : "Unknown quota.",
            OrderKind.Recruit when o.Key == "obsidians" => Bands(v, queued, o),
            OrderKind.Recruit => !regionOk || !v.IsMine(o.Region) ? "You can only raise legions in your own provinces." : me.Strikes(o.Region) ? "Nobody works here until the strike is over." : o.Amount < 1 || o.Amount > Balance.MostRecruits ? $"Raise 1 to {Balance.MostRecruits} legions at a time."
                : queued.Any(q => q.Kind == OrderKind.Recruit && q.Region == o.Region && q.Key == "") ? "You are already raising legions here." : me.Mood(Color.Gray).Obedience >= Obedience.Striking ? "The Grays refuse to enlist." : null,
            OrderKind.March or OrderKind.IronRain => Attack(),
            OrderKind.Build => !regionOk || !v.IsMine(o.Region) ? "You can only build in your own provinces." : me.Strikes(o.Region) ? "Nobody works here until the strike is over." : Same(OrderKind.Build) ? "One building each turn in a province."
                : !Enum.IsDefined(o.Works) ? "Unknown works."
                : (o.Works switch { Works.Forts => v.Regions[o.Region].Forts, Works.Mines => v.Regions[o.Region].Mines, _ => v.Regions[o.Region].Markets }) >= Balance.MaxWorks ? $"A province can hold {Balance.MaxWorks} at most." : null,
            OrderKind.Informants => !regionOk ? "Pick a province." : Same(OrderKind.Informants) ? "Informants are already on their way." : null,
            OrderKind.Crackdown or OrderKind.Relief => !regionOk || !v.IsMine(o.Region) ? "Only possible in your own provinces."
                : Same(OrderKind.Crackdown) || Same(OrderKind.Relief) ? "Only one relief or crackdown a turn in each province." : null,
            OrderKind.Court => !regionOk || v.Regions[o.Region].Owner != Region.Minor ? "Only minor Houses can be courted." : !v.Borders(o.Region) ? "You need a province next to it."
                : o.Region == Lore.Citadel && me.Standing < Balance.SenateStanding ? $"The Senate lets nobody speak to the Praetorians who has less than {Balance.SenateStanding:0} standing."
                : Same(OrderKind.Court) ? "You are already courting this House." : null,
            OrderKind.Parley => !regionOk || v.Regions[o.Region].Owner != Region.Rebels ? "Only provinces held by the Rising can be parleyed with." : !v.Borders(o.Region) ? "You need a province next to it."
                : me.Bombed ? "No rebel will ever make terms with the House that bombed their city." : Balance.ParleyChance(me) <= 0 ? $"The Rising will only talk if your Reds are above {Balance.ParleyLoyalty:0} loyalty." : Same(OrderKind.Parley) ? "Already talking." : null,
            OrderKind.Appoint => me.Everyone.FirstOrDefault(p => p.Id == o.Person) is not { } a ? "Unknown person." : !Enum.IsDefined(o.Office) ? "Unknown office." : a.GuestOf >= 0 ? "They live elsewhere as a guest."
                : a != me.Lancer && a.Office == o.Office ? "Already holds this office." : a == me.Lancer && me.Circle.Find(p => p.Office == o.Office) is { GuestOf: >= 0 } away ? $"{away.Name.Split(' ')[0]} keeps it while away as a guest."
                : queued.Any(q => q.Kind == OrderKind.Appoint) ? "One appointment each turn." : null,
            OrderKind.Reward => me.Everyone.FirstOrDefault(p => p.Id == o.Person) is not { } b ? "Unknown person." : b.GuestOf >= 0 ? "They live elsewhere as a guest." : queued.Any(q => q.Kind == OrderKind.Reward && q.Person == o.Person) ? "Already being rewarded." : null,
            OrderKind.Suborn => v.Rival(o.House) is not { Alive: true } r1 || r1.Circle.FirstOrDefault(p => p.Id == o.Person) is not { } mark ? "Unknown person." : mark.GuestOf >= 0 ? "They are not at home."
                : queued.Any(q => q.Kind == OrderKind.Suborn) ? "One bribe each turn." : null,
            OrderKind.Duel => v.Rival(o.House) is not { Alive: true } ? "Unknown House." : o.Choice is not (Balance.ToTheDeath or Balance.ToAYield) ? "Unknown terms." : !Duels.Known(o.Stances) ? "Unknown stance." : queued.Any(q => q.Kind == OrderKind.Duel) ? "One challenge each turn."
                : me.DuelReady > v.Turn ? $"Champion rests until turn {me.DuelReady}."
                : v.Rival(o.House)!.Relation == Relation.Truce ? "Not while a truce holds." : Pledged(v, queued, o.House) ? Agreed : me.Holder(Office.Heir) == null ? "Your champion is not at home." : v.Rival(o.House)!.Circle.Serving(Office.Heir) == null ? "Their champion is not at home." : null,
            OrderKind.DeclareWar => v.Rival(o.House) is not { Alive: true } r2 ? "Unknown House." : r2.Relation == Relation.War ? "Already at war."
                : r2.Relation == Relation.Truce && o.Choice != Balance.BreakTruce ? $"A truce holds until turn {r2.TruceEnds}." : r2.Relation == Relation.Peace && o.Choice == Balance.BreakTruce ? "There is no truce to break." : queued.Any(q => q is { Kind: OrderKind.SendHome, Choice: Balance.GuestDead } && r2.Circle.Any(p => p.Id == q.Person)) ? "The death of their guest starts the war already." : queued.Any(q => q.Kind == OrderKind.DeclareWar && q.House == o.House) ? "Already ordered." : null,
            OrderKind.OfferTruce => v.Rival(o.House) is not { Alive: true } r3 ? "Unknown House." : r3.Relation != Relation.War ? "You are not at war." : Pledged(v, queued, o.House) ? Agreed : Grudge(v, r3) is { } old ? old
                : me.Claiming || r3.Claiming ? "No truce during a claim."
                : queued.Any(q => q.Kind == OrderKind.OfferTruce && q.House == o.House || q.Kind == OrderKind.Hostage && q.House == o.House) ? "Already offered." : null,
            OrderKind.Sell => o.Amount < 1 || o.Amount > MaxSale ? $"You can sell up to {MaxSale} helium-3 a turn." : queued.Any(q => q.Kind is OrderKind.Sell or OrderKind.Buy) ? "One trade each turn." : null,
            OrderKind.Buy => o.Amount < 1 || o.Amount > MaxSale ? $"You can buy up to {MaxSale} helium-3 a turn." : queued.Any(q => q.Kind is OrderKind.Sell or OrderKind.Buy) ? "One trade each turn." : null,
            OrderKind.Fleet => Sail(),
            OrderKind.Reform => Lore.Reforms.All(r => r.Key != o.Key) ? "Unknown reform." : me.Has(o.Key) ? "Already law." : queued.Any(q => q.Kind == OrderKind.Reform) ? "One reform each turn." : null,
            OrderKind.PressClaim => me.Claiming ? "Your claim already stands." : ClaimProblem(v),
            OrderKind.Answer => me.Decisions.Find(d => d.Id == o.Decision) is not { } dec ? "That moment has passed." : queued.Any(q => q.Kind == OrderKind.Answer && q.Decision == o.Decision) ? "Already answered."
                : o.Choice < 0 || o.Choice >= Events.Of(dec.Key).Options.Length ? "Unknown answer." : !Duels.Known(o.Stances) ? "Unknown stance." : null,
            OrderKind.Cruelty or OrderKind.Hostage or OrderKind.SendHome or OrderKind.Truth => Realm(v, queued, o),
            OrderKind.Triumph or OrderKind.Docks or OrderKind.Screens => Crown(v, queued, o),
            _ => "Unknown order.",
        };
        if (why != null) return why;
        if (o.Kind == OrderKind.SetQuota && queued.Any(q => q.Kind == OrderKind.SetQuota)) return "You have already changed the quota this turn.";

        var left = Left(v, queued); var price = Balance.PriceOf(me, o);
        if (price.Command > left.Command) return "No commands left this turn.";
        // The small margin stops rounding on screen from disagreeing with the rules.
        if (price.Credits > left.Credits + 1e-6 && price.Credits > 0) return "Not enough credits.";
        if (price.Helium > left.Helium + 1e-6 && price.Helium > 0) return "Not enough helium-3.";
        if (price.Influence > left.Influence + 1e-6 && price.Influence > 0) return "Not enough influence.";
        return null;

        string? Sail()
        {
            if (!v.Worlds.Contains(o.World)) return "Unknown world.";
            if (o.Choice is not (Balance.Shell or Balance.Board or Balance.Speak)) return "Unknown order for the fleet.";
            if (me.Orbit == o.World) return Balance.Ambush(v, queued, o.House);
            if (!Lore.Lane(me.Orbit, o.World)) return $"{Lore.Of(o.World).Name} is too far from {Lore.Of(me.Orbit).InText}. The fleet can only move to the next world.";
            if (o.World == World.Luna && v.HomeFleet) return "The Sovereign's home fleet lets no other fleet near Luna while the Praetorians hold the Citadel.";
            if (me.RainReady > v.Turn) return $"The fleet is refitting until turn {me.RainReady}.";
            if (queued.Any(q => q.Kind is OrderKind.Fleet or OrderKind.IronRain)) return "The fleet already has its orders.";
            return me.Mood(Color.Blue).Obedience >= Obedience.Striking ? "The Blues refuse to fly." : null;
        }
        string? Attack()
        {
            if (!regionOk || o.From < 0 || o.From >= v.Regions.Count || !v.IsMine(o.From)) return "Troops must leave from one of your provinces.";
            if (o.From == o.Region) return "They are already there.";
            if (o.Amount < 1) return "Send at least one legion.";
            if (o.Amount > Checker.Free(v, queued, o.From)) return "Not enough legions there.";
            int owner = v.Regions[o.Region].Owner;
            if (owner >= 0 && owner != v.Seat && !war(owner)) return "You are not at war with " + "House " + Lore.Of(v.Rival(owner)!.Id).Name + ".";
            if (o.Kind == OrderKind.March) 
            {
                if (!v.Links(o.From).Contains(o.Region)) return "Too far to march. Only the Iron Rain reaches that far.";
                return Lore.Crosses(o.From, o.Region) && me.Mood(Color.Blue).Obedience >= Obedience.Striking ? "The Blues refuse to fly." : null;
            }
            if (owner == v.Seat) return "The Iron Rain is for provinces you do not hold.";
            if (Lore.Crosses(o.From, o.Region) && !Lore.Lane(Lore.Regions[o.From].World, Lore.Regions[o.Region].World)) return "That world is too far even for the Iron Rain.";
            if (queued.Any(q => q.Kind == OrderKind.IronRain)) return "One Iron Rain each turn.";
            if (queued.FirstOrDefault(q => q.Kind == OrderKind.Fleet) is { } sails) return sails.World == v.Me.Orbit ? "The fleet attacks another one this turn." : "The fleet is leaving this turn.";
            return Balance.RainNeeds(v, o.Region, o.Amount).FirstOrDefault(n => !n.Met).Missing;
        }
    }

    public static string? ClaimProblem(PlayerView v)
    {
        if (!v.IsMine(v.Throne)) return $"You must hold {Lore.InText(v.Throne)}.";
        int n = v.Mine.Count();
        if (n < v.ClaimRegions) return $"You need {v.ClaimRegions} provinces and hold {n}.";
        if (v.Me.Standing < Balance.ClaimStanding) return $"You need {Balance.ClaimStanding:0} standing.";
        if (v.Me.Mood(Color.Gold).Obedience != Obedience.Willing) return "Your Golds are not willing.";
        return null;
    }
}
