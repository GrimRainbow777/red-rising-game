namespace RedRising.Rules;

public static partial class Balance
{
    // ---------------------------------------------------------------- when fleets meet

    /// <summary>What a fleet does with an enemy fleet in its way, as Order.Choice: fire, take its ships by storm, or talk to its crews over the loudspeakers.</summary>
    public const int Shell = 0, Board = 1, Speak = 2;
    /// <summary>Most captured ships that a House can crew. What each one adds to the chance to win the next battle of fleets, and the share of the helium-3 that it saves an Iron Rain.</summary>
    public const int MostPrizes = 3; public const double PrizeEdge = .05, PrizeFuel = .1;
    /// <summary>How much harder it is to board a fleet than to beat it with guns, and the Gray loyalty that a failed boarding costs.</summary>
    public const double BoardRisk = .12, BoardHurt = 4;
    public static double FleetChance(PlayerView v, RivalView r) => FleetChance(v.Me.Circle, r.Circle, v.Me.Prizes - r.Prizes);
    public static double BoardChance(double guns) => Math.Max(.05, guns - BoardRisk);

    /// <summary>What a House is worth to the lowColors on a ship. The Reds shovel and weld, and the Blues steer.</summary>
    public static double Crew(House h) => (h.Mood(Color.Red).Loyalty + h.Mood(Color.Blue).Loyalty) / 2;
    /// <summary>Chance that the crews of an enemy fleet turn on their masters. Mine is how your own Reds and Blues speak of you, and theirs how content those over there are.</summary>
    public static double SpeakChance(double mine, double theirs) => Math.Clamp(.35 + (mine - theirs) / 100, .05, .85);
    /// <summary>The same, as far as the player can know. Without informants in a province of that House it is a wide guess.</summary>
    public static (double Least, double Most) SpeakGuess(PlayerView v, RivalView r) => (SpeakChance(Crew(v.Me), r.Crew + 5 ?? 80), SpeakChance(Crew(v.Me), r.Crew - 5 ?? 40));
    /// <summary>Speaking to the lowColors of another House offends the Golds, whoever does it. If the crews listen, your own Reds and Blues are proud, their Blues are ashamed, and the Rising grows in the provinces of both Houses, because others heard it too.</summary>
    public const double SpeakGold = 5, SpeakPride = 3, SpeakBlue = 6, SpeakRising = 2;
    /// <summary>Below this loyalty of the Blues, the crew of a captured ship may turn around and fly home, with this chance each turn.</summary>
    public const double CrewLoyalty = 40; public static double CrewLeaves(double pace) => .2 * pace;

    /// <summary>Why the fleet cannot attack another one over the world where both lie, or null.</summary>
    public static string? Ambush(PlayerView v, IReadOnlyList<Order> queued, int seat) => v.Rival(seat) is not { Alive: true } r ? "Your fleet is already there."
        : r.Orbit != v.Me.Orbit ? $"Their fleet lies over {Lore.Of(r.Orbit).InText}." : r.Relation != Relation.War && !queued.Any(q => q.Kind == OrderKind.DeclareWar && q.House == seat) ? "You are not at war with them."
        : r.Refit > v.Turn ? $"Their fleet lies under the guns of its docks until turn {r.Refit}." : v.Me.RainReady > v.Turn ? $"The fleet is refitting until turn {v.Me.RainReady}."
        : queued.Any(q => q.Kind is OrderKind.Fleet or OrderKind.IronRain) ? "The fleet already has its orders." : v.Me.Mood(Color.Blue).Obedience >= Obedience.Striking ? "The Blues refuse to fly." : null;

    // ---------------------------------------------------------------- a duel in three rounds

    /// <summary>In every round luck adds up to this much to the Blade of each side, and the better stance is worth this much Blade. Whoever wins two rounds wins the duel.</summary>
    public const double DuelLuck = 10, StanceEdge = 3;
    /// <summary>How often a champion who may choose takes the stance they like best. The other two share the rest.</summary>
    public const double Habit = .5;
    public static int DuelSkill(HouseId h, Person p) => p.Blade + (h == HouseId.Bellona ? 1 : 0);
    /// <summary>Chance to win a round with this much more Blade, or less.</summary>
    static double RoundChance(double lead) { double rest = Math.Max(0, DuelLuck - Math.Abs(lead)), upset = rest * rest / (2 * DuelLuck * DuelLuck); return lead >= 0 ? 1 - upset : upset; }
    /// <summary>How often a computer House prepares its champion for what the other one likes to do, and how often that champion then keeps to it in a round. Otherwise they do anything.</summary>
    public static double Prepares(Difficulty d) => d switch { Difficulty.Gentle => 0, Difficulty.Fair => .3, _ => .6 }; public const double Prepared = .65;
    static double Takes(Person p, string plan, int round, char stance) => plan != "" ? plan[round] == stance ? 1 : 0 : stance == Duels.Habit(p) ? Habit : (1 - Habit) / 2;
    /// <summary>Chance that the first champion beats the second. Empty stances leave the choice to the champion.</summary>
    public static double DuelChance(HouseId mine, Person a, HouseId theirs, Person b, string plan = "", string other = "")
    {
        return Two(DuelSkill(mine, a) - DuelSkill(theirs, b), (i, x) => Takes(a, plan, i, x), (i, y) => Takes(b, other, i, y));
    }
    static double Two(double lead, Func<int, char, double> a, Func<int, char, double> b)
    {
        double Round(int i) => Duels.All.Sum(x => Duels.All.Sum(y => a(i, x) * b(i, y) * RoundChance(lead + StanceEdge * Duels.Edge(x, y))));
        double p = Round(0), q = Round(1), r = Round(2); return p * q + (p * (1 - q) + (1 - p) * q) * r;
    }
    /// <summary>The chance of the player's Heir against the champion of a rival, as every window shows it, or null when one of them is missing. It counts that a computer House prepares its champion now and then. Nobody can speak for a person.</summary>
    public static double? DuelChance(PlayerView v, RivalView r, string plan = "")
    {
        if (v.Me.Holder(Office.Heir) is not { } own || r.Circle.Serving(Office.Heir) is not { } foe) return null; double often = r.Human ? 0 : Prepares(v.Difficulty); char best = Duels.Counter(Duels.Habit(own));
        return (1 - often) * DuelChance(v.Me.Id, own, r.Id, foe, plan) + often * Two(DuelSkill(v.Me.Id, own) - DuelSkill(r.Id, foe), (i, x) => Takes(own, plan, i, x), (_, y) => (y == best ? Prepared : 0) + (1 - Prepared) / Duels.All.Length);
    }
    /// <summary>
    /// In a duel to the death the winner decides. A death wins the Golds, and gives the House of the dead a just cause for war. Mercy brings this much more standing and costs this much Gold loyalty instead,
    /// and the loser never quite forgives their own House for having to be spared.
    /// </summary>
    public const double MercyFame = 3, MercyGold = 2, MercyDebt = 15;

    // ---------------------------------------------------------------- lancers without a name

    /// <summary>What it costs to accept the oath of a nobody: loyalty of the Golds, and of everybody proud in the circle. Whoever refuses pleases the old families.</summary>
    public const double OathGold = 6, OathProud = 4, OathRefused = 3;
    /// <summary>First turn on which one may come, the chance for each House and turn, the turns until another one dares, and how often one who was sent away kneels to a rival.</summary>
    public const int OathFrom = 4; public static double OathChance(double pace) => .05 * pace; public static int OathRest(double pace) => (int)Math.Round(9 / pace); public const double OathPasses = .6;
    /// <summary>Loyalty that a lancer in waiting loses each turn without an office. Below Breaking they look for another House.</summary>
    public static double WaitingDrift(double pace) => -.3 * pace;
    /// <summary>Loyalty won by a lancer who gets an office at last, and lost by whoever has to make room and wait.</summary>
    public const double RaisedMood = 12;
    public static double BenchedMood(Person old, Office lost) => old.Wants == lost ? -20 : -12;
}
