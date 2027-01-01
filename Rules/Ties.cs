namespace RedRising.Rules;

/// <summary>What lies between two people of the same circle: from -100, where they would gladly bury each other, to 100, where one would die for the other.</summary>
public sealed class Tie
{
    public int A { get; set; }
    public int B { get; set; }
    public double Value { get; set; }
    /// <summary>What made it so, in one sentence.</summary>
    public string Why { get; set; } = "";
    /// <summary>First turn on which they may bring their quarrel before the head of the House again.</summary>
    public int Quiet { get; set; }
    public bool Joins(int person) => A == person || B == person;
    public int Other(int person) => A == person ? B : A;
    public Tie Copy() => (Tie)MemberwiseClone();
}
/// <summary>An answer that comes back: on the turn Due the House hears what became of it, as the event Key.</summary>
public sealed record Echo(string Key, int Due);
/// <summary>What lies between two Houses. It is the same on both sides, only the sentence is not: Why is told by the House that holds it.</summary>
public sealed class Feud
{
    /// <summary>From 0 to 100. From Balance.BloodFeud on it is a feud.</summary>
    public double Heat { get; set; }
    public string Why { get; set; } = "";
    /// <summary>First turn on which somebody may offer to end it.</summary>
    public int Quiet { get; set; }
    /// <summary>The turn on which the present war between them began, or the last one, and what for: see Talks.Casus. The whole Society has heard of both.</summary>
    public int Since { get; set; }
    public string Over { get; set; } = "";
    /// <summary>How many truces between them have held to their last day, and the last turn on which this House asked for one.</summary>
    public int Kept { get; set; }
    public int Asked { get; set; }
    public Feud Copy() => (Feud)MemberwiseClone();
}
public enum Bond { Rift, Strained, None, Warm, Friends }

public static partial class Balance
{
    // ---------------------------------------------------------------- between two people of a circle

    /// <summary>Up to the first two people quarrel, and from the last on they are friends. In between it is only a mood.</summary>
    public const double RiftAt = -50, StrainAt = -20, WarmAt = 20, FriendsAt = 50;
    public static Bond Between(double tie) => tie <= RiftAt ? Bond.Rift : tie <= StrainAt ? Bond.Strained : tie >= FriendsAt ? Bond.Friends : tie >= WarmAt ? Bond.Warm : Bond.None;
    /// <summary>True when the first wants the office that the second one has.</summary>
    public static bool Envies(Person a, Person b) => a.Office != a.Wants && a.Wants == b.Office;
    /// <summary>Two people who would both be glad to change places are no rivals.</summary>
    public static bool Rivals(Person a, Person b) => Envies(a, b) != Envies(b, a);
    /// <summary>How two people begin who have only just come to sit at the same table.</summary>
    public static double FirstTie(Person a, Person b)
    {
        int proud = (a.Trait == Trait.Proud ? 1 : 0) + (b.Trait == Trait.Proud ? 1 : 0), mild = (a.Trait is Trait.Beloved or Trait.Patient ? 1 : 0) + (b.Trait is Trait.Beloved or Trait.Patient ? 1 : 0);
        return (Rivals(a, b) ? -25 : BothWant(a, b) ? -12 : 10) - 6 * proud + (Rivals(a, b) || BothWant(a, b) ? 4 : 8) * mild;
    }
    static bool BothWant(Person a, Person b) => a.Wants == b.Wants && a.Office != a.Wants && b.Office != b.Wants;
    /// <summary>What lies behind it now, in one sentence. As long as one has what the other wants, nothing else matters.</summary>
    public static string TieWhy(Person a, Person b, Tie t)
    {
        static string First(Person p) => p.Name.Split(' ')[0];
        if (Rivals(a, b)) { var (wants, has) = Envies(a, b) ? (a, b) : (b, a); return $"{First(wants)} wants to be {has.Office} in place of {First(has)}."; }
        return t.Why != "" ? t.Why : BothWant(a, b) ? $"Both want to be {a.Wants}." : Envies(a, b) ? "Each would rather have the office of the other." : "Neither stands in the way of the other.";
    }
    /// <summary>What time does to it each turn: envy eats away at it, and those who want nothing from each other grow closer.</summary>
    public static double TieGrowth(Person a, Person b, double tie, double pace) => a.GuestOf >= 0 || b.GuestOf >= 0 ? 0 : Rivals(a, b) ? tie > -70 ? -1.5 * pace : 0 : tie < 60 ? pace : 0;
    /// <summary>The ties of a House as they will be when this turn is over, if nobody does anything about them. Whoever lives elsewhere as a guest is out of it.</summary>
    public static List<Tie> Grown(House h, double pace) => h.Ties.ConvertAll(t => { var x = t.Copy(); x.Value = Grown(h, t, pace); return x; });
    public static double Grown(House h, Tie t, double pace)
    {
        Person? a = null, b = null; foreach (var p in h.Circle) if (p.Id == t.A) a ??= p; else if (p.Id == t.B) b ??= p;
        return a is { GuestOf: < 0 } && b is { GuestOf: < 0 } ? t.Value + TieGrowth(a, b, t.Value, pace) : t.Value;
    }
    /// <summary>Loyalty that a quarrel at the table takes from each of the two every turn, and what a friend there gives.</summary>
    public const double RiftDrift = .3, FriendDrift = .25;
    /// <summary>The same for one person, over all the ties they have. In House Telemanus loyalty does not wear away.</summary>
    public static double TieDrift(HouseId h, List<Tie> ties, int person, double pace)
    {
        double d = 0; foreach (var t in ties) if (t.Joins(person)) d += Between(t.Value) switch { Bond.Rift => -RiftDrift, Bond.Friends => FriendDrift, _ => 0 };
        return (h == HouseId.Telemanus ? Math.Max(0, d) : d) * pace;
    }
    /// <summary>What a reward does to the ties between whoever got it and those who had to watch.</summary>
    public static double WatchedReward(Person watching) => watching.Trait == Trait.Proud ? -7 : -3;
    /// <summary>What it does to two people when they change places, whichever of them the order names. Being pushed out of an office that one wanted is not forgiven soon.</summary>
    public static double Swapped(Person a, Person b) => a.Wants == a.Office || b.Wants == b.Office ? -30 : a.Wants == b.Office && b.Wants == a.Office ? 30 : -8;
    /// <summary>The same in one sentence. The one who had to give up more is named last.</summary>
    public static string SwappedWhy(Person a, Person b)
    {
        static string First(Person p) => p.Name.Split(' ')[0]; if (Swapped(a, b) > 0) return "They changed places, and both are glad of it.";
        var (took, lost) = a.Wants == a.Office && b.Wants != b.Office ? (b, a) : (a, b); return $"{First(took)} took the office of {lost.Office} from {First(lost)}.";
    }
    /// <summary>What a won duel is worth between the champion and everybody else at the table.</summary>
    public const double DuelPride = 6;
    /// <summary>Loyalty lost by whoever loses a friend: to death, and to another House.</summary>
    public const double MournsDeath = 10, MournsTreason = 6;
    /// <summary>Turns before the same two people come with their quarrel again.</summary>
    public static int QuarrelRest(double pace) => Math.Max(4, (int)Math.Round(9 / pace));
    public static double QuarrelChance(double pace) => .45 * Math.Max(1, pace);
    public const int QuarrelChosen = 8, QuarrelPassed = 10, QuarrelHurt = 15, QuarrelPeace = 5, QuarrelIgnored = 3, QuarrelPrice = 12;

    // ---------------------------------------------------------------- between two Houses

    /// <summary>From here on there is a blood feud between two Houses.</summary>
    public const double BloodFeud = 50;
    /// <summary>What adds to it: a champion killed in a duel, a duel that was only lost, a province taken, more for a capital, a broken truce, a murdered guest, a bribe that was found out, and a claim that was broken by force.</summary>
    public const double BloodDeath = 40, BloodYield = 6, BloodLand = 8, BloodCity = 18, BloodBreak = 35, BloodGuest = 70, BloodBribe = 12, BloodClaim = 20;
    /// <summary>And what takes from it: mercy in a duel, a truce, a guest at the table, a guest sent home with honor, and the price of blood.</summary>
    public const double BloodMercy = 15, BloodTruce = 10, BloodTable = 20, BloodHome = 20, BloodPaid = 45;
    /// <summary>How fast it cools while the two are not at war.</summary>
    public static double BloodCools(double pace) => 1.2 * pace;
    public static int FeudRest(double pace) => Math.Max(5, (int)Math.Round(8 / pace));
    public static double FeudChance(double pace) => .3 * Math.Max(1, pace);
    public const int FeudPrice = 20, FeudOath = 12, FeudGold = 6;
    /// <summary>How much more a House likes a war against a House with which it has a feud, and how much less a truce.</summary>
    public const double FeudWar = 1.25, FeudTrust = .75;

    /// <summary>For so many turns nobody signs away a war that has just begun, or begins a new one where a truce has just run out. The second number is how long a computer House waits before it asks again.</summary>
    public static int YoungWar(double pace) => Math.Max(3, (int)Math.Round(4 / pace)); public static int AskAgain(double pace) => Math.Max(3, (int)Math.Round(4 / pace));
    /// <summary>What a promise of this House is worth to all the others: less for every broken one, and more for every truce that it kept to the end.</summary>
    public static double Word(int broke, int kept) => Math.Clamp(1 - .3 * broke + .08 * Math.Min(kept, 4), .3, 1.32);
    /// <summary>What is left of that for the one who was betrayed.</summary>
    public const double Betrayed = .35;

    // ---------------------------------------------------------------- answers that come back

    /// <summary>The chance that an answer which may come back does so, and the turns until then.</summary>
    public const double EchoChance = .75;
    public static int EchoTurns(double pace, int roll) => Math.Max(2, (int)Math.Round((3 + roll) / pace));
}
