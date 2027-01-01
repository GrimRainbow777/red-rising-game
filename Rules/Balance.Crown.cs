namespace RedRising.Rules;

/// <summary>What the Praetorians make of whoever holds the Citadel. Heir is the seat they would leave for, or -1, and Chance how likely that is this turn. Season is false while they stay whatever happens.</summary>
public readonly record struct Guard(int Master, int Heir, double Chance, bool Season);

// The Triumph, the Praetorian Guard, the screens, and the docks of Phobos.
public static partial class Balance
{
    static Price CrownPrice(Order o, double size, double influence) => o.Kind switch
    {
        OrderKind.Triumph => new(1, Math.Round(TriumphPrice * size)),
        OrderKind.Screens => o.Key switch { Buy => new(1, Math.Round(ScreensPrice * size)), Bend => new(1, 0, 0, Math.Round(BendPrice * influence)), _ => new(1) },
        _ => new(1),
    };

    // ---------------------------------------------------------------- the Triumph

    /// <summary>The first city of each world. Only here a victor may hold a Triumph. They are found by name, because the maps grow and the numbers of the provinces move.</summary>
    static readonly int[] capitals = [.. new[] { "Agea", "The Citadel", "Europe", "Ishtar", "Caloris", "Ganymede", "Titan" }.Select(n => Lore.Regions.First(r => r.Name == n).Id)];
    public static bool Capital(int region) => capitals.Contains(region);
    /// <summary>How a Triumph is held, as Order.Choice: with bread for the streets, or with the prisoners in chains behind the chariot.</summary>
    public const int WithBread = 0, WithChains = 1;
    /// <summary>Turns after the battle in which the city still waits for its victor.</summary>
    public const int TriumphTurns = 5;
    /// <summary>What it costs, before the size of the realm counts. What it brings in standing, and in loyalty of the Golds and the Grays. What the chains add in fear, and take from the Reds.</summary>
    public const double TriumphPrice = 24, TriumphGold = 6, TriumphGray = 6, ChainsFear = 8, ChainsRed = 5, BreadRed = 3;
    public static double TriumphFame(HouseId h) => Plain(h) ? 0 : 10;
    /// <summary>When it goes wrong: the loss of standing and of Gold loyalty, and what it adds to the Rising in the city.</summary>
    public const double TriumphShame = 7, TriumphScorn = 4, TriumphRising = 12;
    /// <summary>The chance that somebody in the crowd has waited for this day. Angry Reds make it larger, and legions on the roofs smaller.</summary>
    public static double TriumphRisk(House h, int legions, bool open, int way) =>
        Math.Clamp(.05 + .009 * Math.Max(0, 60 - h.Mood(Color.Red).Loyalty) + (h.Quota == Quota.Brutal ? .06 : 0) + (open ? .06 : 0) + (way == WithChains ? .10 : 0) - .01 * Math.Min(10, legions), .02, .75);

    // ---------------------------------------------------------------- the Praetorian Guard

    /// <summary>The Guard serves the office. Below this standing it begins to look around, and it bears a little more from whoever carries the Dawn Scepter.</summary>
    public static double GuardPatience(bool scepter) => scepter ? 34 : 40;
    /// <summary>How much more standing another House needs before the Guard and the Senate would rather serve them, and the least they accept.</summary>
    public const double GuardLead = 8, GuardLeast = SenateStanding;
    /// <summary>The last turns of a match, in which the Guard thinks of the day after.</summary>
    public static int GuardTurns(int turns) => Math.Max(3, turns / 10);
    static Guard GuardOf(int master, double standing, bool claiming, bool scepter, int turnsLeft, int turns, int heir, double best)
    {
        bool season = claiming || turnsLeft < GuardTurns(turns);
        if (standing >= GuardPatience(scepter) || best < GuardLeast || best < standing + GuardLead) return new(master, -1, 0, season);
        return new(master, heir, season ? Math.Clamp(.20 + .012 * (best - standing - GuardLead), .20, .50) : 0, season);
    }
    /// <summary>The mood of the Guard, from what everybody knows. Null without Luna, or while no great House holds the Citadel.</summary>
    public static Guard? GuardOf(PlayerView v)
    {
        if (v.Regions.Count <= Lore.Citadel || v.Over || v.Regions[Lore.Citadel].Owner is var at && at < 0) return null;
        double standing = 0, best = -1; bool claiming = false; int heir = -1; See(v.Seat, v.Me.Standing, v.Me.Claiming); foreach (var r in v.Rivals) if (r.Alive) See(r.Seat, r.Standing, r.Claiming);
        void See(int seat, double fame, bool claims) { if (seat == at) (standing, claiming) = (fame, claims); else if (fame > best || fame == best && seat < heir) (heir, best) = (seat, fame); }
        return GuardOf(at, standing, claiming, v.Scepter == at, v.Turns - v.Turn, v.Turns, heir, Math.Max(0, best));
    }
    public static Guard? GuardOf(GameState s)
    {
        if (s.Regions.Count <= Lore.Citadel || s.Regions[Lore.Citadel].Owner is var at && at < 0) return null; var h = s.Houses[at];
        House? heir = null; foreach (var o in s.Houses) if (o.Alive && o != h && (heir == null || o.Standing > heir.Standing)) heir = o;
        return GuardOf(at, h.Standing, h.Claiming, s.Scepter == at, s.Config.Turns - s.Turn, s.Config.Turns, heir?.Seat ?? -1, heir?.Standing ?? 0);
    }

    // ---------------------------------------------------------------- the screens

    /// <summary>What a House does with the public screens, as Order.Key.</summary>
    public const string Buy = "buy", Bend = "bend", Black = "black";
    /// <summary>Turns for which the channels are bought, or the screens stay black. The turn of the order counts.</summary>
    public const int BoughtTurns = 5, BlackTurns = 4;
    public const double ScreensPrice = 18, BendPrice = 8;
    /// <summary>Standing that friendly channels bring each turn. The Golds sneer once at a House that has to pay for it.</summary>
    public const double BoughtFame = 1.4, BoughtGold = 2;
    /// <summary>The share of this turn's setbacks that a bent story takes back, the loyalty it costs with the Coppers who have to write it, and the standing it costs when nobody believes it.</summary>
    public const double BendShare = .6, BendCopper = 5, BendShame = 4;
    /// <summary>The chance that the true pictures come out. A cunning Politico leaves fewer of them, and channels that are bought ask fewer questions.</summary>
    public static double BendRisk(House h, bool open) => Math.Clamp(.36 - .02 * Cunning(h.Circle) + (open ? .10 : 0), .05, .6) * (h.Screens == Buy ? .5 : 1);
    /// <summary>What black screens take from the growth of the Rising in every province of the House, and what they cost in loyalty with every Color, at once and then each turn.</summary>
    public const double BlackCalm = 2.2, BlackHurt = 4, BlackDaily = .4;
    /// <summary>The chance each turn that the Rising steals the signal somewhere, once it is public. Channels that are bought cut it off most of the time, and black screens show nothing at all.</summary>
    public static double StealChance(double pace) => .12 * pace;
    public const double StealCut = .75, StealRising = 5, StealRed = 3;

    // ---------------------------------------------------------------- the docks of Phobos

    /// <summary>Credits that each province on Mars pays to the master of Phobos while there is a toll, and the loyalty it costs that master with the Silvers, each turn.</summary>
    public const double TollPrice = 1, TollSilver = .6;
    /// <summary>The Silver loyalty that closed docks cost at once and then each turn, and the credits the master then gets for helium-3, because nobody else can sell any.</summary>
    public const double ClosedSilver = 8, ClosedDaily = 1, ClosedPrice = 1.5;
    /// <summary>The toll as each turn of this match pays it.</summary>
    public static string TollText(double pace) => FormattableString.Invariant($"{TollPrice * pace:0.#} credit") + (TollPrice * pace == 1 ? "" : "s");
    /// <summary>What a toll changes in the income of a House. No bonus makes it more, because a toll is a toll. Each of its provinces on Mars that works pays, and the master takes from all of them.</summary>
    static double Tolls(House h, int working) => TollPrice * (h.TollFrom - (h.PaysToll ? working : 0));
    /// <summary>Loyalty that a Color loses each turn because of black screens, or because of what the House does with the docks.</summary>
    public static double CrownMood(House h, DockRule docks, bool phobos, Color c, double pace) =>
        -((h.Screens == Black ? BlackDaily : 0) + (c == Color.Silver && phobos ? docks switch { DockRule.Toll => TollSilver, DockRule.Closed => ClosedDaily, _ => 0 } : 0)) * pace;
}

public static partial class Checker
{
    static string? Crown(PlayerView v, IReadOnlyList<Order> queued, Order o)
    {
        var me = v.Me; bool twice = queued.Any(q => q.Kind == o.Kind);
        return o.Kind switch
        {
            OrderKind.Triumph => o.Region < 0 || o.Region != me.TriumphAt ? "Only the city you have just taken waits for its victor." : !v.IsMine(o.Region) ? $"You no longer hold {Lore.InText(o.Region)}." : v.Turn > me.TriumphUntil ? "The day for it has passed."
                : o.Choice is not (Balance.WithBread or Balance.WithChains) ? "Unknown way." : twice ? "One Triumph is enough." : null,
            OrderKind.Docks => !v.IsMine(Lore.Phobos) ? "Only the master of Phobos decides about its docks." : !Enum.IsDefined((DockRule)o.Choice) ? "Unknown rule." : (DockRule)o.Choice == v.DockRule ? "That is how it is now." : twice ? "One order for the docks each turn." : null,
            _ => twice ? "One order for the screens each turn." : o.Key switch
            {
                Balance.Buy => me.Screens != "" ? me.Screens == Balance.Buy ? $"They are yours until turn {me.ScreensUntil}." : "Your screens are black. There is nothing to buy." : null,
                Balance.Black => me.Screens == Balance.Black ? $"They stay black until turn {me.ScreensUntil}." : null,
                Balance.Bend => me.Screens == Balance.Black ? "Your screens are black. Nobody would see it." : null,
                _ => "Unknown use of the screens.",
            },
        };
    }
}
