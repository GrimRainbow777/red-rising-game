using System.Text.Json.Serialization;
namespace RedRising.Rules;

// Everything in this library is plain C#. It must never reference Godot:
// the same rules run in the game, in the tests, and later on a multiplayer host.

public enum Color { Gold, Silver, Copper, Blue, Gray, Red }
public enum HouseId { Augustus, Bellona, Julii, Lune, Telemanus, Raa }
/// <summary>In the order of the provinces in Lore. The Belt is no planet, only two stations between Mars and Jupiter.</summary>
public enum World { Mars, Luna, Earth, Venus, Mercury, Belt, Jupiter, Saturn }
/// <summary>How much of the Solar System a match covers. Each size contains all the smaller ones.</summary>
public enum MapSize { Mars, Luna, Core, System }
public enum Office { Imperator, Politico, Heir }
public enum Trait { Proud, Devoted, Ruthless, Beloved, Patient }
public enum Relation { Peace, War, Truce }
public enum Quota { Merciful, Standard, Brutal }
public enum Works { Forts, Mines, Markets }
public enum Difficulty { Gentle, Fair, Harsh, Stern, Peerless }
public enum Obedience { Willing, Slowing, Striking, Defiant }
/// <summary>How the people of a province rise up. In a strike they stop working, in a raid they plunder, and in a massacre they take the province.</summary>
public enum Uprising { None, Strike, Raid, Massacre }
public enum Outcome { None, Claim, Conquest, Standing, Rising }

public enum OrderKind
{
    Favor, Intimidate, SetQuota,
    Recruit, March, IronRain, Build,
    Informants, Crackdown, Relief, Court, Parley,
    Appoint, Reward, Suborn, Duel,
    DeclareWar, OfferTruce, Sell, Buy, Reform, PressClaim, Answer,
    /// <summary>Sends the fleet of the House into the orbit of World. Choice says how it meets an enemy fleet there: Balance.Shell, Balance.Board or Balance.Speak.</summary>
    Fleet,
    /// <summary>A parade through Region, a capital that this House has just taken.</summary>
    Triumph,
    /// <summary>What the holder of Phobos does with its docks: Choice is a DockRule.</summary>
    Docks,
    /// <summary>What the House does with the public screens this turn: Key is "buy", "bend" or "black".</summary>
    Screens,
    /// <summary>A cruel trick to raise the output of the mines in Region: Key is "plague", "vipers" or "gas".</summary>
    Cruelty,
    /// <summary>Offers House a guest from the inner circle, the Person, as a pledge of peace.</summary>
    Hostage,
    /// <summary>Sends a guest who lives with this House, the Person, home again.</summary>
    SendHome,
    /// <summary>Tells the Obsidians of the Southern Ice that Golds are no gods.</summary>
    Truth,
}
/// <summary>The docks of Phobos open to all, open for a toll, or closed to every other House.</summary>
public enum DockRule { Open, Toll, Closed }

/// <summary>One instruction from a player. Unused fields stay at their defaults, which keeps orders easy to save and send.</summary>
public sealed record Order(OrderKind Kind)
{
    public Color Color { get; init; }
    public int Region { get; init; } = -1;
    public int From { get; init; } = -1;
    public int Amount { get; init; }
    public int House { get; init; } = -1;
    public int Person { get; init; } = -1;
    public Office Office { get; init; }
    public Quota Quota { get; init; }
    public Works Works { get; init; }
    public string Key { get; init; } = "";
    public int Decision { get; init; } = -1;
    /// <summary>The answer to a decision, or the terms of a duel: Balance.ToTheDeath or Balance.ToAYield.</summary>
    public int Choice { get; init; }
    public World World { get; init; }
    /// <summary>The stances of a champion in the three rounds of a duel, one letter each, in the order and also in the answer to a challenge. Empty leaves it to the champion. See Balance.Stances.</summary>
    public string Stances { get; init; } = "";
    /// <summary>In a duel to the death: whether the champion lets a beaten enemy live.</summary>
    public bool Mercy { get; init; }
}

public sealed class Mood
{
    public double Loyalty { get; set; }
    public double Fear { get; set; }
    /// <summary>Repeated favors to the same Color are worth less for a while.</summary>
    public double Spoiled { get; set; }
    /// <summary>Either loyalty or fear is enough on its own; together they overlap.</summary>
    [JsonIgnore] public double Hold => 100 - (100 - Loyalty) * (100 - Fear) / 100;
    /// <summary>The hold from which a Color is willing, from which it only slows down, and from which it strikes. Below that it is defiant.</summary>
    public const int Willing = 60, Slowing = 45, Striking = 30;
    [JsonIgnore] public Obedience Obedience => Hold >= Willing ? Obedience.Willing : Hold >= Slowing ? Obedience.Slowing : Hold >= Striking ? Obedience.Striking : Obedience.Defiant;
    [JsonIgnore] public double Output => Obedience switch { Obedience.Willing => 1, Obedience.Slowing => .65, Obedience.Striking => .3, _ => 0 };
    public void AddLoyalty(double d) => Loyalty = Math.Clamp(Loyalty + d, 0, 100);
    public void AddFear(double d) => Fear = Math.Clamp(Fear + d, 0, 100);
    public Mood Copy() => (Mood)MemberwiseClone();
}

public sealed class Person
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public Office Office { get; set; }
    public Office Wants { get; set; }
    public Trait Trait { get; set; }
    public int Command { get; set; }
    public int Cunning { get; set; }
    public int Blade { get; set; }
    public double Loyalty { get; set; }
    /// <summary>The seat of the House where this person lives as a guest, or -1 at home. A guest holds the office in name only: see Circles.Serving.</summary>
    public int GuestOf { get; set; } = -1;
    /// <summary>A lancer without a name who knelt to the House in public, and comes from no family that anybody knows.</summary>
    public bool Sworn { get; set; }
    /// <summary>The portrait that the screen has given this person for the whole match, or null before anybody has seen them. The rules never read it, see Portrait.Cast.</summary>
    public string? Face { get; set; }
    /// <summary>What a change of loyalty comes to for this person. The proud feel every loss more.</summary>
    public double Feels(double d) => d < 0 && Trait == Trait.Proud ? d * 1.6 : d;
    public void AddLoyalty(double d) => Loyalty = Math.Clamp(Loyalty + Feels(d), 0, 100);
    public Person Copy() => (Person)MemberwiseClone();
}

public static class Circles
{
    /// <summary>Whoever serves in this office now. Somebody who lives elsewhere as a guest does not.</summary>
    public static Person? Serving(this IEnumerable<Person> circle, Office o)
    {
        if (circle is List<Person> list) { foreach (var p in list) if (p.Office == o && p.GuestOf < 0) return p; return null; }
        return circle.FirstOrDefault(p => p.Office == o && p.GuestOf < 0);
    }
}

public sealed class Region
{
    public int Id { get; set; }
    /// <summary>Seat number of the owner, or one of the constants below.</summary>
    public int Owner { get; set; }
    public int Troops { get; set; }
    public int Forts { get; set; }
    public int Mines { get; set; }
    public int Markets { get; set; }
    public double Rising { get; set; }
    /// <summary>Last turn of a strike. Until then nobody works here.</summary>
    public int StrikeEnds { get; set; }
    /// <summary>How far each House has won over the minor House that holds this province.</summary>
    public double[] Favor { get; set; } = [];
    /// <summary>The last cruel trick in the mines here, the turn it ends, and whether everybody knows about it. See OrderKind.Cruelty.</summary>
    public string Cruelty { get; set; } = "";
    public int CrueltyEnds { get; set; }
    public const int Minor = -1;
    public const int Rebels = -2;
}

public sealed class Decision
{
    public int Id { get; set; }
    public string Key { get; set; } = "";
    public int FromHouse { get; set; } = -1;
    public int Region { get; set; } = -1;
    /// <summary>Whom it is about: the guest that a House offers.</summary>
    public int Person { get; set; } = -1;
    /// <summary>The second one in a quarrel between two people of the circle. Person is the first.</summary>
    public int Other { get; set; } = -1;
    /// <summary>The stranger who kneels in front of the House, or null.</summary>
    public Person? Someone { get; set; }
    /// <summary>The stranger is copied too. Once they have sworn, they belong to a circle and change like everybody in it.</summary>
    public Decision Copy() { var c = (Decision)MemberwiseClone(); c.Someone = Someone?.Copy(); return c; }
}

public enum NewsKind { Info, Good, Bad, War, Rising, Politics }
public sealed record News(int Turn, NewsKind Kind, string Text, int Region = -1)
{
    /// <summary>The same in pieces, for whoever wants to tell it in other words. Null in matches that began in version 0.5.</summary>
    public Tale? Tale { get; init; }
    /// <summary>Goes up by one each time this House hears of the same kind of thing, so that the HC never has to tell it twice in the same way.</summary>
    public int Nth { get; init; }
}
/// <summary>
/// What a line of news is about, so that Broadcast can make a story of it without reading the sentence. It never holds more than the line itself says.
/// Tag is the kind of event, and Detail tells more about it. By and On are seats, Region.Minor or Region.Rebels, and -1 where nobody fits. Who and Whom are people by their full names.
/// </summary>
public sealed record Tale(string Tag)
{
    public int By { get; init; } = -1;
    public int On { get; init; } = -1;
    public int From { get; init; } = -1;
    public bool Won { get; init; } = true;
    public string Detail { get; init; } = "";
    public string Who { get; init; } = "";
    public string Whom { get; init; } = "";
    /// <summary>A number from the line: a turn, a price or a count.</summary>
    public double Sum { get; init; }
    /// <summary>The place of a public event among the Happenings of its turn. Lines with the same number tell of the same event. -1 for everything else.</summary>
    public int Event { get; init; } = -1;
    /// <summary>Everybody was told this line, word for word.</summary>
    public bool Open { get; init; }
}

public enum HappeningKind { Battle, IronRain, Uprising, Joined, Claimed, Duel, Betrayal, WarDeclared, Truce, WorldTaken, Fallen, Fleet, Base, Docks,
    Triumph, Praetorians, Screens, Mines, Hostage, Truth, Oath }
/// <summary>
/// One public event of the last resolved turn, for the screen to animate. It never holds more than the news told everyone.
/// Region and From are province numbers. Attacker and Defender are seats, Region.Minor or Region.Rebels. -1 means it does not apply.
/// Battle, IronRain: Success when the attacker takes the province; From is where the largest column started.
/// Uprising: the attacker is Region.Rebels, and Mood tells a strike from a raid and a massacre; Success when the rebels get what they came for. Only a massacre takes the province.
/// Joined: a province came over to Attacker without a fight, from Defender (Region.Minor or Region.Rebels).
/// Claimed: Success when Attacker begins a claim, false when that claim collapses. Region is the throne.
/// Duel: Attacker is the challenger; Success when the challenger wins or is refused.
/// Betrayal: Defender is the House betrayed, Attacker the House that profits, or -1.
/// WorldTaken: Attacker holds all of a world; Region is that world's first province. Fallen: Defender is the House that fell.
/// Fleet: the fleet of Attacker moves from the world of From to the world of Region, which are the first provinces there. Defender is the House whose fleet it had to beat, or -1; Success is false when it was beaten itself.
/// Base: Attacker finds the hidden base of the Rising in Region, and Detail is "storm" or "bomb", or "terms" when both sides came to a bargain, which nobody else hears of. When Attacker is Region.Rebels it has come up into the light by itself, and Detail is "rise". With " city" behind it, it had grown into a town or a city. Docks: the docks of Phobos close to Defender, or open again when Success is true.
/// Triumph: Attacker parades through Region; Success is false when it goes wrong. Praetorians: the guard of the Citadel leaves Defender for Attacker.
/// Screens: Attacker uses the screens (Detail is "buy", "bend" or "black"), or the Rising steals the signal (Attacker is Region.Rebels).
/// Mines: a cruel trick of Defender in Region has been found out. Hostage: a guest of House Attacker who lives with Defender; Detail is "sent", "home", "escaped" or "killed".
/// Truth: Attacker tells the Obsidians in Region the truth; Success when they believe it. Oath: a lancer without a name kneels to Attacker.
/// Detail carries what only the pictures need. Duel: "HLB LLH 101 mercy", the stances of challenger and defender, who won each round (1 is the challenger), and how it ended (yield, death or mercy).
/// Fleet: "shell", "board" or "speak", and " ship" behind it when a ship changed hands.
/// </summary>
public sealed record Happening(int Turn, HappeningKind Kind, int Region, int From, int Attacker, int Defender, bool Success, string Text)
{
    public Uprising Mood { get; init; }
    public string Detail { get; init; } = "";
    /// <summary>The one seat that knows of it, or -1 when everybody does.</summary>
    public int Only { get; init; } = -1;
    /// <summary>The other provinces that sent legions to the same battle, one bit for each. From is the one that sent the fleet or the most legions.</summary>
    public ulong Also { get; init; }
    /// <summary>Every province that sent legions, From first.</summary>
    public IEnumerable<int> Origins() => Enumerable.Range(0, 64).Where(r => (Also >> r & 1) != 0).Prepend(From);
}

/// <summary>How many provinces each seat holds at the start of a turn, and last the Rising. The match ends with one more, for its last turn.</summary>
public sealed record Census(int Turn, int[] Held)
{
    /// <summary>The standing of each seat on that day, which everybody knows. Empty in old saves.</summary>
    public int[] Standing { get; init; } = [];
}

public sealed class House
{
    public int Seat { get; set; }
    public HouseId Id { get; set; }
    public bool Human { get; set; }
    public bool Alive { get; set; } = true;
    /// <summary>The provinces of the realm at the start of the turn, one bit for each. Prices depend on them.</summary>
    public ulong Realm { get; set; }
    [JsonIgnore] public int Land => System.Numerics.BitOperations.PopCount(Realm);
    /// <summary>Provinces of the realm where nobody works this turn because of a strike.</summary>
    public ulong Idle { get; set; }
    public bool Strikes(int region) => (Idle >> region & 1) != 0;
    /// <summary>The world over which the fleet of this House lies. The Iron Rain falls only there.</summary>
    public World Orbit { get; set; }
    /// <summary>The docks of Phobos are closed to this House, because rebels or an enemy hold them.</summary>
    public bool DocksShut { get; set; }
    /// <summary>Who lets the ships of this House rest in the Belt on the road to the Rim: its own seat when it holds a station there, another House or Region.Minor for a toll, and Region.Rebels when nobody does.</summary>
    public int Rest { get; set; } = Region.Minor;
    /// <summary>What the rule for those docks means for this House: it pays a toll, it takes one from this many provinces, or it is the only one who can still sell helium-3.</summary>
    public bool PaysToll { get; set; }
    public int TollFrom { get; set; }
    public bool SellsAlone { get; set; }
    /// <summary>In a match that is long for its map, an Iron Rain needs more legions and the blessing of the Whites.</summary>
    public bool LongMatch { get; set; }
    /// <summary>Ships of the enemy that now fly for this House. Each makes the fleet stronger.</summary>
    public int Prizes { get; set; }
    /// <summary>The capital where this House may still hold a Triumph, and the last turn for it. -1 when there is none.</summary>
    public int TriumphAt { get; set; } = -1;
    public int TriumphUntil { get; set; }
    /// <summary>Capitals where this House has held one already.</summary>
    public List<int> Triumphs { get; set; } = [];
    /// <summary>Last turn on which the screens of this House are bought, bent or black, and which of these it is.</summary>
    public string Screens { get; set; } = "";
    public int ScreensUntil { get; set; }
    /// <summary>War bands of Obsidians from the Southern Ice that fight for this House, and whether they know the truth and stay by choice.</summary>
    public int Obsidians { get; set; }
    public bool Freed { get; set; }
    /// <summary>This House bombed the hidden city. The Reds never forgive it.</summary>
    public bool Bombed { get; set; }
    /// <summary>The cruel means now used in the mines of the realm, by province. They change what the provinces dig.</summary>
    public Dictionary<int, string> Cruel { get; set; } = [];
    /// <summary>Seats of Houses that broke their word to this one. House Raa never forgets.</summary>
    public List<int> Broken { get; set; } = [];
    public bool Holds(int region) => region >= 0 && (Realm >> region & 1) != 0;
    public double Credits { get; set; }
    public double Helium { get; set; }
    public double Influence { get; set; }
    public double Standing { get; set; }
    public Quota Quota { get; set; } = Quota.Standard;
    public Mood[] Moods { get; set; } = [];
    public List<Person> Circle { get; set; } = [];
    /// <summary>The fourth place in the circle: a lancer in waiting, who holds no office yet and steps in for whoever falls. Null while there is none.</summary>
    public Person? Lancer { get; set; }
    /// <summary>First turn on which another lancer without a name may kneel to this House.</summary>
    public int OathReady { get; set; }
    [JsonIgnore] public IEnumerable<Person> Everyone => Lancer == null ? Circle : Circle.Append(Lancer);
    /// <summary>What lies between the people of the circle, one for each two of them. Empty in matches that began before version 0.7, until they go on.</summary>
    public List<Tie> Ties { get; set; } = [];
    public Tie? Tie(int a, int b) { foreach (var t in Ties) if (t.Joins(a) && t.Joins(b)) return t; return null; }
    /// <summary>Answers that will come back. No player may know which, and when.</summary>
    public List<Echo> Echoes { get; set; } = [];
    /// <summary>What lies between this House and the others, by seat. Empty in matches that began before version 0.7, until they go on.</summary>
    public Feud[] Feuds { get; set; } = [];
    public double Heat(int seat) => seat >= 0 && seat < Feuds.Length ? Feuds[seat].Heat : 0;
    public List<string> Reforms { get; set; } = [];
    public List<Decision> Decisions { get; set; } = [];
    public List<News> News { get; set; } = [];
    public Relation[] Relations { get; set; } = [];
    public int[] TruceEnds { get; set; } = [];
    /// <summary>Just causes for war, by rival seat.</summary>
    public bool[] Cause { get; set; } = [];
    /// <summary>Whether a war against that House would be just: because of something it did, or because there is a blood feud, for as long as it lasts.</summary>
    public bool Entitled(int seat) => seat >= 0 && seat < Cause.Length && Cause[seat] || Heat(seat) >= Balance.BloodFeud;
    /// <summary>Turn until which informants report on each province.</summary>
    public int[] Watched { get; set; } = [];
    public int RainReady { get; set; }
    /// <summary>First turn on which this House may send another challenge to a duel.</summary>
    public int DuelReady { get; set; }
    /// <summary>What the champion was told before the challenge that is still unanswered: the stances, and whether to spare a beaten enemy. No rival may see it.</summary>
    public string Stances { get; set; } = "";
    public bool Mercy { get; set; }
    /// <summary>Worlds where this House holds every province. Each gives a lasting bonus.</summary>
    public List<World> Worlds { get; set; } = [];
    public int ClaimTurns { get; set; }
    public bool Claiming { get; set; }
    public List<string> SeenEvents { get; set; } = [];
    public Mood Mood(Color c) => Moods[(int)c];
    /// <summary>Whoever serves in this office now. Somebody who lives elsewhere as a guest does not.</summary>
    public Person? Holder(Office o) => Circle.Serving(o);
    public bool Has(string reform) => Reforms.Contains(reform);
}

public sealed class MatchConfig
{
    public ulong Seed { get; set; } = 1;
    public int Turns { get; set; } = 40;
    public Difficulty Difficulty { get; set; } = Difficulty.Fair;
    public MapSize Map { get; set; } = MapSize.Mars;
    /// <summary>Houses begin on the worlds they come from. Otherwise starting places are dealt at random.</summary>
    public bool HomeStarts { get; set; }
    public List<Seat> Seats { get; set; } = [];
}
public sealed record Seat(HouseId House, bool Human);

public sealed class GameState
{
    public const int CurrentVersion = 5;
    public int Version { get; set; } = CurrentVersion;
    public MatchConfig Config { get; set; } = new();
    public int Turn { get; set; } = 1;
    public ulong RngState { get; set; }
    public int NextId { get; set; } = 1;
    public List<House> Houses { get; set; } = [];
    public List<Region> Regions { get; set; } = [];
    public bool RisingPublic { get; set; }
    /// <summary>The province where the Rising hides its base, or -1 when somebody has burned it out. No player may see this number.</summary>
    public int Base { get; set; } = -1;
    /// <summary>How many people live in the hidden city around that base, from 0 to 100. Harsh rule anywhere on Mars sends it more.</summary>
    public double Refugees { get; set; }
    /// <summary>The size of that city in the last rumor that everybody heard: see Balance.CityLevel.</summary>
    public int Rumor { get; set; }
    /// <summary>What the holder of Phobos does with its docks.</summary>
    public DockRule DockRule { get; set; }
    /// <summary>The seat that made this rule. It ends when somebody else takes Phobos.</summary>
    public int DockMaster { get; set; } = -1;
    /// <summary>The Obsidians of the Southern Ice know that Golds are no gods.</summary>
    public bool TruthTold { get; set; }
    /// <summary>The seat that carries the Dawn Scepter, or -1 while the Senate keeps it.</summary>
    public int Scepter { get; set; } = -1;
    /// <summary>The seat of the House against which all others have closed ranks, or -1. It changes no rule: see League.</summary>
    public int League { get; set; } = -1;
    public Outcome Outcome { get; set; }
    public int Winner { get; set; } = -1;
    /// <summary>What everyone saw happen in the last resolved turn, in order.</summary>
    public List<Happening> Happenings { get; set; } = [];
    /// <summary>How the map has changed hands since the first turn, for the last page of the match.</summary>
    public List<Census> History { get; set; } = [];
    /// <summary>Only in the tutorial: how far the guide has come.</summary>
    public Lesson? Lesson { get; set; }
    [JsonIgnore] public bool Over => Outcome != Outcome.None;
    public int[] Links(int region) => Lore.Links(region, Regions.Count);
}

/// <summary>Small random source whose whole state is one number, so a saved match continues exactly as it would have.</summary>
public sealed class Rng(ulong state)
{
    public ulong State { get; private set; } = state;
    public ulong Next()
    {
        State += 0x9E3779B97F4A7C15UL;
        ulong z = State;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
    public double Unit() => (Next() >> 11) / (double)(1UL << 53);
    public int Int(int n) => (int)(Unit() * n);
    public double Range(double a, double b) => a + Unit() * (b - a);
    public bool Chance(double p) => Unit() < p;
    public T Pick<T>(IReadOnlyList<T> list) => list[Int(list.Count)];
    public void Shuffle<T>(IList<T> list) { for (int i = list.Count - 1; i > 0; i--) { int j = Int(i + 1); (list[i], list[j]) = (list[j], list[i]); } }
}
