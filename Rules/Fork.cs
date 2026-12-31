namespace RedRising.Rules;

/// <summary>A copy of a match to think with. It leaves out what was told to anybody, because no rule reads it.</summary>
public static class Fork
{
    public static GameState Of(GameState s) => new()
    {
        Version = s.Version, Config = s.Config, Turn = s.Turn, RngState = s.RngState, NextId = s.NextId, Houses = [.. s.Houses.Select(Of)], Regions = [.. s.Regions.Select(Of)],
        RisingPublic = s.RisingPublic, Base = s.Base, Refugees = s.Refugees, Rumor = s.Rumor, DockRule = s.DockRule, DockMaster = s.DockMaster, TruthTold = s.TruthTold, Scepter = s.Scepter, Outcome = s.Outcome, Winner = s.Winner, Lesson = s.Lesson,
    };
    static Region Of(Region r) => new()
    {
        Id = r.Id, Owner = r.Owner, Troops = r.Troops, Forts = r.Forts, Mines = r.Mines, Markets = r.Markets, Rising = r.Rising, StrikeEnds = r.StrikeEnds, Favor = [.. r.Favor], Cruelty = r.Cruelty, CrueltyEnds = r.CrueltyEnds,
    };
    internal static House Of(House h) => new()
    {
        Seat = h.Seat, Id = h.Id, Human = h.Human, Alive = h.Alive, Realm = h.Realm, Idle = h.Idle, Orbit = h.Orbit, DocksShut = h.DocksShut, Rest = h.Rest, PaysToll = h.PaysToll, TollFrom = h.TollFrom, SellsAlone = h.SellsAlone, LongMatch = h.LongMatch,
        Prizes = h.Prizes, TriumphAt = h.TriumphAt, TriumphUntil = h.TriumphUntil, Triumphs = Copy(h.Triumphs), Screens = h.Screens, ScreensUntil = h.ScreensUntil, Obsidians = h.Obsidians, Freed = h.Freed, Bombed = h.Bombed,
        Cruel = h.Cruel.Count == 0 ? [] : new(h.Cruel), Broken = Copy(h.Broken), Credits = h.Credits, Helium = h.Helium, Influence = h.Influence, Standing = h.Standing, Quota = h.Quota,
        Moods = Array.ConvertAll(h.Moods, m => m.Copy()), Circle = h.Circle.ConvertAll(p => p.Copy()), Lancer = h.Lancer?.Copy(), OathReady = h.OathReady, Ties = h.Ties.ConvertAll(t => t.Copy()), Echoes = Copy(h.Echoes), Feuds = Array.ConvertAll(h.Feuds, f => f.Copy()),
        Reforms = Copy(h.Reforms), Decisions = h.Decisions.Count == 0 ? [] : h.Decisions.ConvertAll(Of), Relations = [.. h.Relations], TruceEnds = [.. h.TruceEnds], Cause = [.. h.Cause], Watched = [.. h.Watched], RainReady = h.RainReady, DuelReady = h.DuelReady, Stances = h.Stances, Mercy = h.Mercy,
        Worlds = Copy(h.Worlds), ClaimTurns = h.ClaimTurns, Claiming = h.Claiming, SeenEvents = Copy(h.SeenEvents),
    };
    // Whoever kneels to a House may become its lancer, and changes from then on.
    static Decision Of(Decision d) => d.Someone == null ? d : new() { Id = d.Id, Key = d.Key, FromHouse = d.FromHouse, Region = d.Region, Person = d.Person, Other = d.Other, Someone = d.Someone.Copy() };
    static List<T> Copy<T>(List<T> x) => x.Count == 0 ? [] : [.. x];
}
