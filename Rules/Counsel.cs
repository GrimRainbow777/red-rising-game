namespace RedRising.Rules;

/// <summary>How loud a matter is. A Note waits until somebody asks, a Warning may speak up, and a Critical matter always does.</summary>
public enum Weight { Note, Warning, Critical }
/// <summary>What the Politico talks about. The first group is what others do or could do, the second is what the player could do.</summary>
public enum Matter
{
    ClaimMade, ClaimNear, WarOnUs, WarLikely, WarElsewhere, TruceElsewhere, TruceEnds, LandWeak, SeatWeak, LandLost, Fleet, Rising, Uprising, Bribed, Betrayal, Courted, WorldNear, Mood, Pay, Guard, Senate, Leader, Docks, Guest, Feud, Reform,
    Claim, Cover, Strike, Visit, Law, Duel, Peace, Reward, Favor, Relief, LastTurn, Build,
}
/// <summary>Who gives counsel, and how much. Full: the Politico, with everything. Cool: a Politico who has had enough and only states facts. Evasive: one who is about to turn. Steward: the office is empty, or its holder lives elsewhere as a guest.</summary>
public enum Voice { Full, Cool, Evasive, Steward }

/// <summary>Something worth doing: orders that are given together with one click, and taken back like all others.</summary>
/// <param name="Text">What to do, in a few words, such as "March 4 legions from Argyre to Hellas".</param>
/// <param name="Why">The reason in one sentence.</param>
/// <param name="Instead">Planned orders that have to give way for it.</param>
/// <param name="Before">The chance of what is feared or hoped for as things stand, and After the same with these orders. NaN when there is no such number.</param>
/// <param name="Problem">Why it cannot be done at the moment, or null.</param>
public sealed record Proposal(string Key, Matter Matter, string Text, string Why, IReadOnlyList<Order> Orders, IReadOnlyList<Order> Instead, double Before = double.NaN, double After = double.NaN, string? Problem = null) 
{
    public int Region { get; init; } = -1; public int House { get; init; } = -1; public int Line { get; init; }
    /// <summary>The province that new legions are meant for.</summary>
    public int Aim { get; init; } = -1;
    /// <summary>New legions and buildings are ready only when the next turn begins. Until then After is not true yet.</summary>
    public bool Later => Orders.Count > 0 && Orders.All(o => o.Kind is OrderKind.Recruit or OrderKind.Build);
}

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
    public string Key => Matter switch { Matter.WarLikely or Matter.Fleet => $"{Matter} {House}", _ => $"{Matter} {House} {Region} {Person}" };
    /// <summary>Which sentence was chosen, so that the memory knows what has been heard.</summary>
    public int Line { get; init; }
}
/// <summary>What the Politico says beside a story of the HC, about what a move of others means for the player.</summary>
public sealed record Aside(Weight Weight, string Title, string Text)
{
    /// <summary>What it is about, so that the card does not say it a second time, and which sentence was chosen.</summary>
    public Matter? Matter { get; init; } public int Line { get; init; }
}
/// <summary>Everything at once, for the player who asks.</summary>
/// <param name="Points">Where the House stands, what threatens it, and how it looks at home.</param>
/// <param name="Rivals">One line for every rival.</param>
/// <param name="Proposals">The best things to do now, the best one first.</param>
public sealed record Council(Voice Voice, Person? Speaker, string Opening, IReadOnlyList<(string Topic, string Text, Weight Weight)> Points, IReadOnlyList<(int Seat, string Text, Weight Weight)> Rivals, IReadOnlyList<Alert> Alerts, IReadOnlyList<Proposal> Proposals)
{
    /// <summary>The sentences in it, for the memory.</summary>
    public IReadOnlyCollection<int> Lines { get; init; } = [];
}

/// <summary>What the Politico remembers from turn to turn. It belongs to the player's side of the match and is saved with it. A match that was saved before there was one starts with an empty memory.</summary>
public sealed class CounselMemory
{
    /// <summary>The turn on which each matter was last spoken of, how heavy it was then, and the chance that was named.</summary>
    public Dictionary<string, (int Turn, Weight Weight, double Chance)> Said { get; set; } = [];
    /// <summary>The last turn on which the Politico spoke without being asked.</summary>
    public int Spoke { get; set; } = -9;
    /// <summary>When each sentence was last heard, by its number, and those of the turn that is being played. They count from the next turn on, so that nothing changes while the player looks at it.</summary>
    public Dictionary<int, int> Heard { get; set; } = [];
    public HashSet<int> Told { get; set; } = [];
    /// <summary>The sentences that were said beside the HC on this turn, and what they were about. Nothing else says them again today.</summary>
    public Dictionary<int, Matter?> Aired { get; set; } = [];
    /// <summary>Proposals that stood above the orders and were not taken: the turns on which that began and on which it was last so.</summary>
    public Dictionary<string, (int First, int Last)> Offered { get; set; } = [];
    /// <summary>Provinces that the player was warned about, with the turn and the chance that was named, and those that were proposed as a target.</summary>
    public Dictionary<int, (int Turn, double Chance)> Feared { get; set; } = [];
    public Dictionary<int, int> Advised { get; set; } = [];
    /// <summary>Provinces that legions were to be raised against, with the turn. Whoever said so has to come back to it.</summary>
    public Dictionary<int, int> Aims { get; set; } = [];
    /// <summary>The last turn that was looked at. What follows was seen then, and what stood there a turn before: how many legions of each rival were next door, how far minor Houses trusted us, and the truces between other Houses.</summary>
    public int Seen { get; set; } = -9;
    public Dictionary<int, int> Hosts { get; set; } = [];
    public Dictionary<int, int> HostsBefore { get; set; } = [];
    public Dictionary<int, double> Trust { get; set; } = [];
    public Dictionary<int, double> TrustBefore { get; set; } = [];
    public List<Pact> Truces { get; set; } = [];
    public List<Pact> TrucesBefore { get; set; } = [];
    /// <summary>Houses who have let an Iron Rain fall in this match.</summary>
    public HashSet<int> Rained { get; set; } = [];

    static readonly System.Text.Json.JsonSerializerOptions Options = new() { IncludeFields = true, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };
    public string Write() => System.Text.Json.JsonSerializer.Serialize(this, Options);
    /// <summary>The memory from a save. Without one, or with one that cannot be read, a new one: nothing in the match depends on it.</summary>
    public static CounselMemory Read(string? saved)
    {
        try { return string.IsNullOrWhiteSpace(saved) ? new() : System.Text.Json.JsonSerializer.Deserialize<CounselMemory>(saved, Options) is { Said: not null, Heard: not null, Told: not null, Aired: not null, Offered: not null, Feared: not null, Advised: not null, Aims: not null, Hosts: not null, HostsBefore: not null, Trust: not null, TrustBefore: not null, Truces: not null, TrucesBefore: not null, Rained: not null } m ? m : new(); }
        catch (System.Text.Json.JsonException) { return new(); }
    }
}

/// <summary>
/// The counsel of the player's Politico: what the moves of others mean, what threatens the House, and what could be done about it.
/// It knows what the PlayerView knows and nothing else, and it uses the same numbers as the rest of the screen. Every place that gives advice asks here, so that no two of them disagree.
/// </summary>
public static partial class Counsel
{
    /// <summary>Who speaks, or null when it is the steward.</summary>
    public static Person? Speaker(PlayerView v) => v.Me.Holder(Office.Politico);
    /// <summary>From this loyalty on there is advice, and not only facts.</summary>
    public const double Frank = 42;
    public static Voice VoiceOf(PlayerView v) => Speaker(v) is not { } p ? Voice.Steward : p.Loyalty < Balance.Breaking ? Voice.Evasive : p.Loyalty < Frank ? Voice.Cool : Voice.Full;
    /// <summary>Looks at a new turn, before anything is said: what has changed since the last one. A second call on the same turn does nothing.</summary>
    public static void Turn(PlayerView v, CounselMemory memory)
    {
        if (memory.Seen == v.Turn) return; foreach (int line in memory.Told) memory.Heard[line] = memory.Seen; memory.Told.Clear(); memory.Aired.Clear(); bool next = memory.Seen == v.Turn - 1; memory.HostsBefore = next ? memory.Hosts : []; memory.TrustBefore = next ? memory.Trust : []; memory.TrucesBefore = next ? memory.Truces : []; memory.Seen = v.Turn;
        memory.Hosts = v.Rivals.Where(r => r.Alive).ToDictionary(r => r.Seat, r => Host(v, r)); memory.Trust = v.Regions.Where(r => r.Owner == Region.Minor && r.Favor >= 1).ToDictionary(r => r.Id, r => r.Favor); memory.Truces = [.. v.Pacts.Where(p => p.Relation == Relation.Truce)];
        memory.Rained.UnionWith(v.Happenings.Where(h => h.Kind == HappeningKind.IronRain).Select(h => h.Attacker));
        foreach (int line in memory.Heard.Where(x => v.Turn - x.Value >= Fresh).Select(x => x.Key).ToList()) memory.Heard.Remove(line);
        foreach (string key in memory.Offered.Where(x => v.Turn - x.Value.Last > Rest).Select(x => x.Key).ToList()) memory.Offered.Remove(key);
    }
    /// <summary>Everything that matters now, the heaviest first, with the planned orders in mind.</summary>
    public static List<Alert> Alerts(PlayerView v, CounselMemory memory, IReadOnlyList<Order> plan) => new Desk(v, memory, plan).Alerts();
    /// <summary>The one matter worth speaking up for on this turn without being asked, or null. Shown tells the memory that it was said, and from then on there is no other on the same turn.</summary>
    /// <param name="urgent">Only what is Critical.</param>
    public static Alert? Card(PlayerView v, CounselMemory memory, IReadOnlyList<Alert> all, bool urgent = false)
    {
        // Whatever ends the match is said again on every second turn, and the rest not before the fourth, unless it has become worse. Weak land, an open chance and a claim that still lacks something can wait longer, because the council shows them all the time. Two turns in a row are only for what is Critical, and for land that is as good as lost while one click can still help it.
        // A Warning that was heard beside the HC a moment ago comes again only when something can be done about it with one click.
        static int Pause(Alert a) => a.Matter switch { Matter.ClaimMade => 2, Matter.SeatWeak when a.Weight == Weight.Critical => 2, Matter.Claim => 6, Matter.LandWeak or Matter.WarLikely => 8, Matter.ClaimNear when a.Weight != Weight.Critical => 8, _ => 4 }; if (memory.Spoke == v.Turn) return null;
        return all.FirstOrDefault(a => !a.Handled && (a.Weight == Weight.Critical || a.Weight == Weight.Warning && !urgent && (memory.Spoke < v.Turn - 1 || a is { Matter: Matter.LandWeak, Chance: >= .8 } && a.Answers.Any(p => p.Problem == null) && !memory.Said.Any(s => s.Value.Turn == v.Turn - 1 && s.Key.StartsWith("LandWeak"))) && (!memory.Aired.ContainsValue(a.Matter) || a.Answers.Any(p => p.Problem == null)))
            && (!memory.Said.TryGetValue(a.Key, out var s) || v.Turn - s.Turn >= Pause(a) || a.Weight > s.Weight || a.Chance >= s.Chance + .2));
    }
    public static void Shown(PlayerView v, CounselMemory memory, Alert a)
    {
        memory.Said[a.Key] = (v.Turn, a.Weight, a.Chance); memory.Spoke = v.Turn; memory.Told.Add(a.Line);
        if (a.Matter is Matter.LandWeak or Matter.SeatWeak or Matter.WarLikely && !double.IsNaN(a.Chance)) memory.Feared[a.Region] = (v.Turn, a.Chance); Advise(v, memory, a.Answers);
    }
    /// <summary>What was proposed where the player could see it. When it comes true, it was good advice.</summary>
    static void Advise(PlayerView v, CounselMemory memory, IEnumerable<Proposal> shown) { foreach (var p in shown) { memory.Told.Add(p.Line); if (p.Matter == Matter.Visit || p.Matter == Matter.Strike && !p.Later) memory.Advised[p.Region] = v.Turn; if (p.Aim >= 0) memory.Aims[p.Aim] = v.Turn; } }
    /// <summary>What the stories of the HC mean for the player. Those that mean nothing are missing.</summary>
    public static IReadOnlyDictionary<Happening, Aside> OnAir(PlayerView v, CounselMemory memory) => new Desk(v, memory, []).OnAir();
    /// <summary>The same for news that nobody acts out on the map, such as a reform, a feud or a bribe.</summary>
    public static Aside? OnAir(PlayerView v, CounselMemory memory, News n) => new Desk(v, memory, []).OnAir(n);
    /// <summary>Tells the memory that a word was heard beside the HC. The replay does not show everything.</summary>
    public static void Heard(CounselMemory memory, Aside a) { memory.Aired[a.Line] = a.Matter; memory.Told.Add(a.Line); }
    /// <summary>The answer to "What would you do?". Heard tells the memory that the player has it before them.</summary>
    public static Council Hold(PlayerView v, CounselMemory memory, IReadOnlyList<Order> plan) => new Desk(v, memory, plan).Hold();
    public static void Heard(PlayerView v, CounselMemory memory, Council c) { memory.Told.UnionWith(c.Lines); Advise(v, memory, c.Proposals); }
    /// <summary>The first thing to do, for the line above the orders. The same as the first proposal of Hold, unless that has stood there for two turns and nobody took it.</summary>
    public static Proposal? First(PlayerView v, CounselMemory memory, IReadOnlyList<Order> plan)
    {
        foreach (var key in plan.SelectMany(Keys)) memory.Offered.Remove(key); if (new Desk(v, memory, plan).Proposals(1).FirstOrDefault(p => !Stale(v, memory, p)) is not { } p) return null;
        memory.Offered[p.Key] = (memory.Offered.TryGetValue(p.Key, out var x) && x.Last >= v.Turn - 1 ? x.First : v.Turn, v.Turn); Advise(v, memory, [p]); return p;
    }
    /// <summary>What stands above the orders: something to do, or else what worries them most. Land that no order can hold comes before a gift or a visit, because a pleasant word beside it would look as if nobody had seen it.</summary>
    /// <param name="card">What the Politico says on the card just now. It is not said twice.</param>
    public static (Proposal? Do, Alert? See) Above(PlayerView v, CounselMemory memory, IReadOnlyList<Order> plan, IReadOnlyList<Alert> alerts, Alert? card = null)
    {
        bool Said(Proposal p) => card != null && card.Answers.Any(x => x.Key == p.Key); var best = First(v, memory, plan); if (best != null && Said(best)) best = Hold(v, memory, plan).Proposals.FirstOrDefault(p => p.Problem == null && !Said(p));
        var open = alerts.Where(a => a.Weight > Weight.Note && !a.Handled && a.Key != card?.Key).ToList(); if (open.Find(a => a.Matter is Matter.LandWeak or Matter.SeatWeak && a.Chance >= .5 && !a.Answers.Any(p => p.Problem == null)) is { } lost && best is null or { Matter: Matter.Visit or Matter.Law or Matter.Duel or Matter.Reward or Matter.Favor or Matter.Build }) return (null, lost);
        return best != null ? (best, null) : (null, open.FirstOrDefault());
    }
    /// <summary>For so many turns a proposal that was passed over twice stands behind all others.</summary>
    const int Rest = 5;
    static bool Stale(PlayerView v, CounselMemory memory, Proposal p) => p.Matter is not (Matter.ClaimMade or Matter.Claim or Matter.LastTurn or Matter.Pay) && memory.Offered.TryGetValue(p.Key, out var x) && x.Last < v.Turn && x.Last > x.First && v.Turn - x.Last <= Rest;
    /// <summary>The proposals that an order takes up.</summary>
    static string[] Keys(Order o) => o.Kind switch { OrderKind.March or OrderKind.IronRain => [$"strike {o.Region}", $"cover {o.Region}"], OrderKind.Recruit => [$"raise {o.Region}"], OrderKind.Court => [$"visit {o.Region}"], OrderKind.Reform => [$"law {o.Key}"], OrderKind.Duel => ["duel"], OrderKind.Reward => [$"reward {o.Person}"], OrderKind.Favor => [$"favor {o.Color}"], OrderKind.OfferTruce => [$"truce {o.House}"], OrderKind.Relief => [$"relief {o.Region}"], OrderKind.Crackdown => [$"crackdown {o.Region}"], OrderKind.Build => [$"build {o.Region}"], _ => [] };
    /// <summary>What to answer in a decision: the option, and why. Null when the Politico has no view, or nothing that can be paid. The option is -1 when they only have something to say, because it is about them or because it makes no difference.</summary>
    /// <param name="plan">The orders of this turn. What they have spent cannot pay for an answer.</param>
    public static (int Option, string Text)? On(PlayerView v, Decision d, IReadOnlyList<Order>? plan = null) => new Desk(v, new(), plan ?? []).On(d);
    /// <summary>A word before an order that is about to be given, such as a war, a truce, a bribe, a reform or the claim. Null when there is nothing to add.</summary>
    public static Aside? Before(PlayerView v, CounselMemory memory, Order o, IReadOnlyList<Order> plan) => new Desk(v, memory, plan).Before(o);

    /// <summary>The legions of a rival that stand beside our land.</summary>
    static int Host(PlayerView v, RivalView r) => v.Regions.Where(x => x.Owner == r.Seat && v.Borders(x.Id)).Sum(x => x.Troops ?? 0);
}
