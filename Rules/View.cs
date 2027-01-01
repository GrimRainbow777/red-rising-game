namespace RedRising.Rules;

public sealed record RegionView(int Id, int Owner, int? Troops, int Forts, int Mines, int Markets, double? Rising, double Favor, int StrikeEnds = 0, string Cruelty = "", int CrueltyEnds = 0);
/// <param name="Refit">The turn until which the fleet of this House lies in the docks after a defeat or an Iron Rain. Everybody saw either.</param>
/// <param name="Crew">How content its Reds and Blues are, to the nearest 10, as told by informants in one of its provinces. Null when nobody reports from there.</param>
/// <param name="Heat">How much blood lies between it and the player, from 0 to 100, and BloodWhy is what was done last. See Balance.BloodFeud.</param>
/// <param name="Feuds">The seats of all Houses with which it has a blood feud. Everybody knows of those.</param>
/// <param name="Broken">How often the player broke their word to it. Broke is how often it broke its own to anybody, and Kept how many of its truces have held to the end. Everybody heard of those.</param>
public sealed record RivalView(int Seat, HouseId Id, bool Alive, bool Human, double Standing, int Regions, Relation Relation, int TruceEnds,
    bool HasCause, bool Claiming, int ClaimTurns, int ClaimHold, World Orbit, IReadOnlyList<Person> Circle, IReadOnlyList<string> Reforms, IReadOnlyList<World> Worlds,
    int Prizes = 0, string Screens = "", int Obsidians = 0, bool Freed = false, bool Remembers = false, int Refit = 0, Person? Lancer = null, int? Crew = null,
    double Heat = 0, string BloodWhy = "", IReadOnlyList<int>? Feuds = null, int Broken = 0, int Broke = 0, int Kept = 0)
{
    /// <summary>There is a blood feud between this House and the player.</summary>
    public bool Feud => Heat >= Balance.BloodFeud;
}

/// <summary>A war or a truce between two other Houses. Both are announced to everybody, and so is the turn until which a truce holds.</summary>
public sealed record Pact(int A, int B, Relation Relation, int Ends);

/// <summary>
/// Exactly what one player is allowed to know. The screen and the computer opponents only ever get this,
/// so a multiplayer host can send it to a client without leaking rival plans or the hidden Rising.
/// </summary>
public sealed class PlayerView
{
    public required int Turn { get; init; }
    public required int Turns { get; init; }
    public required double Pace { get; init; }
    public required House Me { get; init; }
    public required IReadOnlyList<RegionView> Regions { get; init; }
    public required IReadOnlyList<RivalView> Rivals { get; init; }
    /// <summary>All wars and truces between two living rivals.</summary>
    public IReadOnlyList<Pact> Pacts { get; init; } = [];
    public required bool RisingPublic { get; init; }
    public required int RebelRegions { get; init; }
    public required int RebelLimit { get; init; }
    public required int ClaimRegions { get; init; }
    /// <summary>Turns that a claim of this player has to be held. The Dawn Scepter makes it shorter, and every rival has a number of their own.</summary>
    public required int ClaimHold { get; init; }
    /// <summary>The seat that carries the Dawn Scepter, or -1.</summary>
    public int Scepter { get; init; } = -1;
    /// <summary>The seat of the House against which all others have closed ranks, or -1: see League.</summary>
    public int League { get; init; } = -1;
    /// <summary>The Rising still has a hidden base somewhere. Where it is stays secret until informants find it.</summary>
    public bool BaseStands { get; init; }
    /// <summary>How large the hidden city around that base is, as everybody whispers: see Balance.CityLevel.</summary>
    public int Rumor { get; init; }
    public DockRule DockRule { get; init; }
    public bool TruthTold { get; init; }
    public required Outcome Outcome { get; init; }
    public required int Winner { get; init; }
    public required IReadOnlyList<double> Scores { get; init; }
    /// <summary>What each score was made of, seat by seat. Like the scores it stays secret until the match is over.</summary>
    public IReadOnlyList<Tally> Tallies { get; init; } = [];
    /// <summary>What everyone saw happen in the last resolved turn, for the screen to animate.</summary>
    public IReadOnlyList<Happening> Happenings { get; init; } = [];
    public IReadOnlyList<Census> History { get; init; } = [];
    /// <summary>A small number that belongs to this match, for choices that only change words. The seed itself stays secret.</summary>
    public int Salt { get; init; }
    public Difficulty Difficulty { get; init; } = Difficulty.Fair;
    public MapSize Map { get; init; }
    public bool Over => Outcome != Outcome.None;
    public int Seat => Me.Seat;
    /// <summary>People from the circles of other Houses who live with this one, with the seat they come from.</summary>
    public IEnumerable<(RivalView From, Person Who)> Guests => Rivals.Where(r => r.Alive).SelectMany(r => r.Circle.Where(p => p.GuestOf == Seat).Select(p => (r, p)));
    /// <summary>How two other Houses stand with each other.</summary>
    public Relation Stand(int a, int b) { foreach (var p in Pacts) if (p.A == a && p.B == b || p.A == b && p.B == a) return p.Relation; return Relation.Peace; }
    public RivalView? Rival(int seat) { foreach (var r in Rivals) if (r.Seat == seat) return r; return null; }
    public IReadOnlyList<RegionView> Mine => mine ??= [.. Regions.Where(r => r.Owner == Me.Seat)];
    IReadOnlyList<RegionView>? mine; IReadOnlyList<World>? worlds;
    public bool IsMine(int region) => region >= 0 && region < Regions.Count && Regions[region].Owner == Me.Seat;
    public int[] Links(int region) => Lore.Links(region, Regions.Count);
    public bool Borders(int region) { foreach (int l in Links(region)) if (IsMine(l)) return true; return false; }
    /// <summary>The province that must be held for a claim, and the seat that is claimed there.</summary>
    public int Throne => Lore.Throne(Regions.Count);
    public string Prize => Lore.Prize(Regions.Count);
    /// <summary>The Sovereign's own fleet guards Luna for as long as the Praetorians hold the Citadel.</summary>
    public bool HomeFleet => Regions.Count > Lore.Citadel && Regions[Lore.Citadel].Owner == Region.Minor;
    public IEnumerable<World> Worlds => worlds ??= [.. Lore.WorldsIn(Regions.Count)];
    public IEnumerable<RegionView> On(World w) => Regions.Where(r => Lore.Regions[r.Id].World == w);

    public static PlayerView For(GameState s, int seat)
    {
        var h = s.Houses[seat];
        bool mine(int r) => s.Regions[r].Owner == seat;
        var regions = s.Regions.Select(r =>
        {
            bool watched = h.Watched[r.Id] >= s.Turn;
            bool sees = s.Over || mine(r.Id) || watched || r.Owner == Region.Minor || s.Links(r.Id).Any(mine);
            bool feels = s.Over || watched || r.Owner == Region.Rebels || (s.RisingPublic && mine(r.Id) && r.Rising >= Balance.NoticedFrom);
            return new RegionView(r.Id, r.Owner, sees ? r.Troops : null, r.Forts, r.Mines, r.Markets, feels ? r.Rising : null, r.Favor[seat], r.StrikeEnds, mine(r.Id) ? r.Cruelty : "", mine(r.Id) ? r.CrueltyEnds : 0);
        }).ToList();
        var rivals = s.Houses.Where(o => o.Seat != seat).Select(o => new RivalView(o.Seat, o.Id, o.Alive, o.Human, o.Standing,
            s.Regions.Count(r => r.Owner == o.Seat), h.Relations[o.Seat], h.TruceEnds[o.Seat], h.Entitled(o.Seat), o.Claiming, o.ClaimTurns, Balance.ClaimHold(s.Config, s.Scepter == o.Seat), o.Orbit,
            // A rival's people are public. How loyal they are is not.
            o.Circle.Select(Hidden).ToList(), o.Reforms.ToList(), o.Worlds.ToList(), o.Prizes, o.ScreensUntil >= s.Turn ? o.Screens : "", o.Obsidians, o.Freed, o.Id == HouseId.Raa && o.Broken.Contains(seat),
            o.RainReady, o.Lancer == null ? null : Hidden(o.Lancer), s.Regions.Any(r => r.Owner == o.Seat && h.Watched[r.Id] >= s.Turn) ? (int)Math.Round(Balance.Crew(o) / 10) * 10 : null,
            h.Heat(o.Seat), o.Seat < h.Feuds.Length ? h.Feuds[o.Seat].Why : "", Foes(s, o), o.Broken.Count(x => x == seat), Broke(s, o.Seat), Kept(o))).ToList();
        return new PlayerView
        {
            Turn = s.Turn, Turns = s.Config.Turns, Pace = Balance.Pace(s.Config), Me = Copy(h, RealmOf(s, seat)), Regions = regions, Rivals = rivals, Pacts = Between(s, seat),
            RisingPublic = s.RisingPublic, RebelRegions = s.Regions.Count(r => r.Owner == Region.Rebels), RebelLimit = Balance.RebelLimit(s.Config),
            ClaimRegions = Balance.ClaimRegions(s.Config), ClaimHold = Balance.ClaimHold(s.Config, s.Scepter == seat), Scepter = s.Scepter, League = s.League, BaseStands = s.Base >= 0, Rumor = s.Base >= 0 ? s.Rumor : 0, DockRule = s.DockRule, TruthTold = s.TruthTold, Outcome = s.Outcome, Winner = s.Winner,
            Happenings = [.. s.Happenings.Where(x => x.Only < 0 || x.Only == seat)], History = [.. s.History], Difficulty = s.Config.Difficulty, Map = s.Config.Map, Salt = Engine.Salt(s.Config.Seed),
            Scores = s.Over ? s.Houses.Select(o => Engine.Score(s, o)).ToList() : [], Tallies = s.Over ? s.Houses.Select(o => Tally.Of(s, o)).ToList() : [],
        };
    }

    static IReadOnlyList<Pact> Between(GameState s, int seat)
    {
        List<Pact>? list = null; foreach (var a in s.Houses) if (a.Alive && a.Seat != seat) for (int b = a.Seat + 1; b < s.Houses.Count; b++) if (b != seat && s.Houses[b].Alive && a.Relations[b] is not Relation.Peace and var r) (list ??= []).Add(new(a.Seat, b, r, r == Relation.Truce ? a.TruceEnds[b] : 0));
        return list ?? (IReadOnlyList<Pact>)[];
    }
    static IReadOnlyList<int> Foes(GameState s, House h) { List<int>? list = null; foreach (var x in s.Houses) if (x.Alive && h.Heat(x.Seat) >= Balance.BloodFeud) (list ??= []).Add(x.Seat); return list ?? (IReadOnlyList<int>)[]; }

    /// <summary>
    /// The same view for a House that thinks ahead in a copy of the match. It copies nothing, so it is good only until the turn is resolved. It leaves out what no planner reads: news, happenings, history, and why there is blood between two Houses.
    /// The people of the rivals are the real ones of that copy, so a planner must never look at how loyal they are: in the true view that number is -1.
    /// </summary>
    public static PlayerView Light(GameState s, int seat)
    {
        var h = s.Houses[seat]; int n = s.Regions.Count; ulong realm = h.Realm, near = realm; var regions = new RegionView[n]; Span<int> held = stackalloc int[s.Houses.Count]; int rebels = 0;
        foreach (var r in s.Regions) { if (r.Owner == seat) foreach (int l in s.Links(r.Id)) near |= 1UL << l; if (r.Owner >= 0) held[r.Owner]++; else if (r.Owner == Region.Rebels) rebels++; }
        for (int i = 0; i < n; i++)
        {
            var r = s.Regions[i]; bool mine = r.Owner == seat, watched = h.Watched[i] >= s.Turn, sees = s.Over || watched || r.Owner == Region.Minor || (near >> i & 1) != 0, feels = s.Over || watched || r.Owner == Region.Rebels || s.RisingPublic && mine && r.Rising >= Balance.NoticedFrom;
            regions[i] = new(i, r.Owner, sees ? r.Troops : null, r.Forts, r.Mines, r.Markets, feels ? r.Rising : null, r.Favor[seat], r.StrikeEnds, mine ? r.Cruelty : "", mine ? r.CrueltyEnds : 0);
        }
        var rivals = new RivalView[s.Houses.Count - 1]; int k = 0;
        foreach (var o in s.Houses)
        {
            if (o == h) continue; bool told = false; foreach (var r in s.Regions) if (r.Owner == o.Seat && h.Watched[r.Id] >= s.Turn) { told = true; break; }
            rivals[k++] = new(o.Seat, o.Id, o.Alive, o.Human, o.Standing, held[o.Seat], h.Relations[o.Seat], h.TruceEnds[o.Seat], h.Entitled(o.Seat), o.Claiming, o.ClaimTurns, Balance.ClaimHold(s.Config, s.Scepter == o.Seat), o.Orbit,
                o.Circle, o.Reforms, o.Worlds, o.Prizes, o.ScreensUntil >= s.Turn ? o.Screens : "", o.Obsidians, o.Freed, o.Id == HouseId.Raa && o.Broken.Contains(seat), o.RainReady, o.Lancer, told ? (int)Math.Round(Balance.Crew(o) / 10) * 10 : null, h.Heat(o.Seat), "", Foes(s, o), o.Broken.Count(x => x == seat), Broke(s, o.Seat), Kept(o));
        }
        return new PlayerView
        {
            Turn = s.Turn, Turns = s.Config.Turns, Pace = Balance.Pace(s.Config), Me = h, Regions = regions, Rivals = rivals, Pacts = Between(s, seat), RisingPublic = s.RisingPublic, RebelRegions = rebels, RebelLimit = Balance.RebelLimit(s.Config),
            ClaimRegions = Balance.ClaimRegions(s.Config), ClaimHold = Balance.ClaimHold(s.Config, s.Scepter == seat), Scepter = s.Scepter, League = s.League, BaseStands = s.Base >= 0, Rumor = s.Base >= 0 ? s.Rumor : 0, DockRule = s.DockRule, TruthTold = s.TruthTold, Outcome = s.Outcome, Winner = s.Winner,
            Scores = [], Difficulty = s.Config.Difficulty, Map = s.Config.Map,
        };
    }

    static int Broke(GameState s, int seat) { int n = 0; foreach (var h in s.Houses) foreach (int b in h.Broken) if (b == seat) n++; return n; }
    static int Kept(House h) { int n = 0; foreach (var f in h.Feuds) n += f.Kept; return n; }
    static Person Hidden(Person p) { var c = p.Copy(); c.Loyalty = -1; return c; }
    internal static ulong RealmOf(GameState s, int seat) { ulong realm = 0; foreach (var r in s.Regions) if (r.Owner == seat) realm |= 1UL << r.Id; return realm; }
    static House Copy(House h, ulong realm) => new()
    {
        Seat = h.Seat, Id = h.Id, Human = h.Human, Alive = h.Alive, Realm = realm, Credits = h.Credits, Helium = h.Helium, Influence = h.Influence, Standing = h.Standing,
        Quota = h.Quota, Moods = h.Moods.Select(m => m.Copy()).ToArray(), Circle = h.Circle.Select(p => p.Copy()).ToList(), Reforms = [.. h.Reforms],
        Decisions = [.. h.Decisions.Select(d => d.Copy())], News = [.. h.News], Relations = [.. h.Relations], TruceEnds = [.. h.TruceEnds], Cause = [.. h.Cause],
        Watched = [.. h.Watched], Worlds = [.. h.Worlds], RainReady = h.RainReady, DuelReady = h.DuelReady, ClaimTurns = h.ClaimTurns, Claiming = h.Claiming, SeenEvents = [],
        Idle = h.Idle, Orbit = h.Orbit, DocksShut = h.DocksShut, Rest = h.Rest, LongMatch = h.LongMatch, PaysToll = h.PaysToll, TollFrom = h.TollFrom, SellsAlone = h.SellsAlone, Triumphs = [.. h.Triumphs],
        Lancer = h.Lancer?.Copy(), OathReady = h.OathReady, Stances = h.Stances, Mercy = h.Mercy,
        Prizes = h.Prizes, TriumphAt = h.TriumphAt, TriumphUntil = h.TriumphUntil, Screens = h.Screens, ScreensUntil = h.ScreensUntil, Broken = [.. h.Broken],
        Obsidians = h.Obsidians, Freed = h.Freed, Bombed = h.Bombed, Cruel = new(h.Cruel), Ties = [.. h.Ties.Select(t => t.Copy())], Feuds = [.. h.Feuds.Select(f => f.Copy())],
    };
}
