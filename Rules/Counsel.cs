namespace RedRising.Rules;

/// <summary>How loud a matter is. A Note waits until somebody asks, a Warning may speak up, and a Critical matter always does.</summary>
public enum Weight { Note, Warning, Critical }
/// <summary>What the Politico talks about. The first group is what others do or could do, the second is what the player could do.</summary>
public enum Matter
{
    ClaimMade, ClaimNear, WarOnUs, WarLikely, WarElsewhere, TruceElsewhere, TruceEnds, LandWeak, SeatWeak, LandLost, Fleet, Rising, Uprising, Bribed, Betrayal, Courted, WorldNear, Mood, Pay, Guard, Senate, Leader, Docks, Guest, Feud, Reform,
    Claim, Cover, Strike, Visit, Law, Duel, Peace, Reward, Favor, Relief, LastTurn, Save,
}
/// <summary>Who gives counsel, and how much. Full: the Politico, with everything. Cool: a Politico who has had enough and only states facts. Evasive: one who is about to turn. Steward: the office is empty, or its holder lives elsewhere as a guest.</summary>
public enum Voice { Full, Cool, Evasive, Steward }

/// <summary>Something worth doing: orders that are given together with one click, and taken back like all others.</summary>
/// <param name="Text">What to do, in a few words, such as "March 4 legions from Argyre to Hellas".</param>
/// <param name="Why">The reason in one sentence.</param>
/// <param name="Instead">Planned orders that have to give way for it.</param>
/// <param name="Before">The chance of what is feared or hoped for as things stand, and After the same with these orders. NaN when there is no such number.</param>
/// <param name="Problem">Why it cannot be done at the moment, or null.</param>
public sealed record Proposal(string Key, Matter Matter, string Text, string Why, IReadOnlyList<Order> Orders, IReadOnlyList<Order> Instead, double Before = double.NaN, double After = double.NaN, string? Problem = null) { public int Region { get; init; } = -1; public int House { get; init; } = -1; }

/// <summary>One matter that the player should know of.</summary>
/// <param name="House">The seat it is about, or -1. Region: the province where it matters most, or -1.</param>
/// <param name="Chance">How likely the bad thing is, or NaN. Never a number that the rest of the screen would show differently.</param>
public sealed record Alert(Matter Matter, Weight Weight, int House, int Region, double Chance, string Title, string Text, IReadOnlyList<int> Regions, IReadOnlyList<Proposal> Answers)
{
    /// <summary>A member of the player's circle, or -1.</summary>
    public int Person { get; init; } = -1;
    /// <summary>The orders already planned take care of it.</summary>
    public bool Handled { get; init; }
    /// <summary>The same matter keeps the same key from turn to turn.</summary>
    public string Key => $"{Matter} {House} {(Matter is Matter.LandWeak ? -1 : Region)} {Person}";
}
/// <summary>What the Politico says beside a story of the HC, about what a move of others means for the player.</summary>
public sealed record Aside(Weight Weight, string Title, string Text);
/// <summary>Everything at once, for the player who asks.</summary>
/// <param name="Points">Where the House stands, what threatens it, and how it looks at home.</param>
/// <param name="Rivals">One line for every rival.</param>
/// <param name="Proposals">The best things to do now, the best one first.</param>
public sealed record Council(Voice Voice, Person? Speaker, string Opening, IReadOnlyList<(string Topic, string Text, Weight Weight)> Points, IReadOnlyList<(int Seat, string Text, Weight Weight)> Rivals, IReadOnlyList<Alert> Alerts, IReadOnlyList<Proposal> Proposals);

/// <summary>What the Politico remembers from turn to turn. It belongs to the player's side of the match and is saved with it. A match that was saved before there was one starts with an empty memory.</summary>
public sealed class CounselMemory
{
    /// <summary>The turn on which each matter was last spoken of, how heavy it was then, and the chance that was named.</summary>
    public Dictionary<string, (int Turn, Weight Weight, double Chance)> Said { get; set; } = [];
    /// <summary>The last turn on which the Politico spoke without being asked.</summary>
    public int Spoke { get; set; } = -9;
}

/// <summary>
/// The counsel of the player's Politico: what the moves of others mean, what threatens the House, and what could be done about it.
/// It knows what the PlayerView knows and nothing else, and it uses the same numbers as the rest of the screen. Every place that gives advice asks here, so that no two of them disagree.
/// </summary>
public static partial class Counsel
{
    /// <summary>Who speaks, or null when it is the steward.</summary>
    public static Person? Speaker(PlayerView v) => v.Me.Holder(Office.Politico);
    public static Voice VoiceOf(PlayerView v) => Speaker(v) is not { } p ? Voice.Steward : p.Loyalty < Balance.Breaking ? Voice.Evasive : p.Loyalty < 42 ? Voice.Cool : Voice.Full;
    /// <summary>Looks at a new turn, before anything is said: what has changed since the last one.</summary>
    public static void Turn(PlayerView v, CounselMemory memory) { }
    /// <summary>Everything that matters now, the heaviest first, with the planned orders in mind.</summary>
    public static List<Alert> Alerts(PlayerView v, CounselMemory memory, IReadOnlyList<Order> plan) => [];
    /// <summary>The one matter worth speaking up for on this turn without being asked, or null. Shown tells the memory that it was said.</summary>
    /// <param name="urgent">Only what is Critical.</param>
    public static Alert? Card(PlayerView v, CounselMemory memory, IReadOnlyList<Alert> all, bool urgent = false) => null;
    public static void Shown(PlayerView v, CounselMemory memory, Alert a) { }
    /// <summary>What a story of the HC means for the player, or null when it means nothing.</summary>
    public static Aside? OnAir(PlayerView v, CounselMemory memory, Happening h) => null;
    /// <summary>The answer to "What would you do?".</summary>
    public static Council Hold(PlayerView v, CounselMemory memory, IReadOnlyList<Order> plan) => new(VoiceOf(v), Speaker(v), "", [], [], Alerts(v, memory, plan), []);
    /// <summary>The first thing to do, for the line above the orders. The same as the first proposal of Hold.</summary>
    public static Proposal? First(PlayerView v, CounselMemory memory, IReadOnlyList<Order> plan) => null;
    /// <summary>What to answer in a decision: the option, and why. Null when the Politico has no view, or nothing that can be paid.</summary>
    public static (int Option, string Text)? On(PlayerView v, Decision d) => null;
    /// <summary>A word before an order that is about to be given, such as a war, a truce, a bribe, a reform or the claim. Null when there is nothing to add.</summary>
    public static Aside? Before(PlayerView v, CounselMemory memory, Order o, IReadOnlyList<Order> plan) => null;
}
