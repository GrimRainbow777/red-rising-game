namespace RedRising.Rules;

/// <summary>
/// The three stances of the razor, one for each round of a duel. High is a hard cut from above, Low slips and circles close to the ground, and in Bind the razor goes limp and becomes a whip.
/// Each one beats another: High cuts through a whip, a whip catches whoever stays low, and Low slips under a high blade.
/// </summary>
public static class Duels
{
    public const char High = 'H', Low = 'L', Bind = 'B'; public const string All = "HLB"; public const int Rounds = 3;
    /// <summary>In a report the course of a duel begins with these words. What stands before them is what it brought or cost.</summary>
    public const string Course = "First round: ";
    public static string Name(char s) => s switch { High => "High", Low => "Low", _ => "Bind" };
    public static string About(char s) => s switch
    {
        High => "Hard cuts from above. High cuts through a whip, and is open to whoever slips under it.",
        Low => "Circling, close to the ground. Low slips under a high blade, and is easily caught by a whip.",
        _ => "The razor goes limp and becomes a whip. It catches whoever stays low, and is cut through from above.",
    };
    /// <summary>The stance that this one beats, and the one that beats it.</summary>
    public static char Beats(char s) => s switch { High => Bind, Bind => Low, _ => High };
    public static char Counter(char s) => Beats(Beats(s));
    /// <summary>1 if the first stance beats the second, -1 the other way round, and 0 for the same stance.</summary>
    public static int Edge(char a, char b) => a == b ? 0 : Beats(a) == b ? 1 : -1;
    /// <summary>True for three stances, or for none, which leaves it to the champion.</summary>
    public static bool Known(string? stances) => stances is "" || stances is { Length: Rounds } && stances.All(All.Contains);

    /// <summary>The stance this person likes best. Everybody has watched them fight, so everybody knows it.</summary>
    public static char Habit(Person p) => p.Trait switch { Trait.Proud or Trait.Beloved => High, Trait.Ruthless => Bind, _ => Low };
    public static string HabitText(Person p) => p.Trait switch
    {
        Trait.Proud => "is too proud to fight any other way than high", Trait.Beloved => "likes to strike high, for the crowd", Trait.Ruthless => "likes to bind an enemy and pull them down",
        Trait.Patient => "stays low and waits for a mistake", _ => "stays low and takes no risks",
    };

    /// <summary>One round in words.</summary>
    /// <param name="winner">The name and the stance of whoever won it.</param>
    public static string Round(string winner, char with, string loser, char against) => Edge(with, against) switch
    {
        > 0 => with switch
        {
            High => $"{loser} throws the whip, and {winner} cuts down through it before it closes.",
            Low => $"{loser} strikes high. {winner} is no longer there, and cuts from below.",
            _ => $"{loser} circles low, and the whip of {winner} takes the front leg away.",
        },
        0 => with switch { High => $"Both strike high. {winner} is faster.", Low => $"Both circle low. {loser} moves first, and {winner} was waiting for it.", _ => $"Two whips meet and lock. {winner} pulls harder." },
        _ => with switch
        {
            High => $"{loser} slips under the cut, and it should have ended there. {winner} turns the blade over and takes the round.",
            Low => $"The whip of {loser} catches {winner} by the ankle. {winner} rolls with it and comes up cutting.",
            _ => $"{loser} cuts through the whip. {winner} strikes with what is left of it.",
        },
    };

    /// <summary>What Happening.Detail tells about a duel. Null when nobody fought.</summary>
    public sealed record Story(string Challenger, string Defender, string Won, string End)
    {
        /// <summary>True when the challenger won that round.</summary>
        public bool First(int round) => Won[round] == '1';
    }
    public static Story? Read(string detail) => detail.Split(' ') is { Length: 4 } x ? new(x[0], x[1], x[2], x[3]) : null;
}
