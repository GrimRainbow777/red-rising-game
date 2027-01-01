namespace RedRising.Rules;

/// <summary>
/// A whole match as one House imagines it. What the House can see stands in its PlayerView and is taken from there. Everything else is a guess: garrisons far away, the mood, the purse and the plans of the rivals, and the hidden Rising.
/// The guesses follow what is usual at this point of a match, with some luck, so that several of them show what could be true. The real match is never asked.
/// </summary>
public static class Belief
{
    public static GameState Of(PlayerView v, ulong seed)
    {
        var rng = new Rng(new Rng(seed ^ (ulong)(v.Turn * 7919 + v.Seat * 104729)).Next()); int n = v.Regions.Count, houses = v.Rivals.Count + 1; double p = (v.Turn - 1.0) / v.Turns;
        double Gauss() => Math.Sqrt(-2 * Math.Log(1 - rng.Unit())) * Math.Cos(2 * Math.PI * rng.Unit());
        double Some(double mean, double spread) => mean * Math.Exp(spread * Gauss() - spread * spread / 2);
        var seats = new Seat[houses]; seats[v.Seat] = new(v.Me.Id, v.Me.Human); foreach (var r in v.Rivals) seats[r.Seat] = new(r.Id, r.Human);
        var s = new GameState
        {
            Config = new() { Seed = seed, Turns = v.Turns, Difficulty = v.Difficulty, Map = v.Map, Seats = [.. seats] }, Turn = v.Turn, RngState = rng.Next(), NextId = 100000, RisingPublic = v.RisingPublic, DockRule = v.DockRule,
            DockMaster = v.DockRule == DockRule.Open ? -1 : v.Regions[Lore.Phobos].Owner, TruthTold = v.TruthTold, Scepter = v.Scepter, League = v.League, Rumor = v.Rumor, Refugees = v.Rumor switch { 0 => 6, 1 => 18, 2 => 34, 3 => 55, _ => 80 },
        };

        // ---- the Houses
        for (int seat = 0; seat < houses; seat++)
        {
            if (seat == v.Seat) { s.Houses.Add(Fork.Of(v.Me)); continue; }
            var r = v.Rival(seat)!; double Mood(double usual) => Math.Clamp(usual + 6 * Gauss(), 5, 100); double early = Math.Min(1, 2.2 * p), pace = v.Pace; double Fear(double start) => Math.Max(0, start - pace * (v.Turn - 1));
            var h = new House
            {
                Seat = seat, Id = r.Id, Human = r.Human, Alive = r.Alive, Orbit = r.Orbit, LongMatch = v.Me.LongMatch, Prizes = r.Prizes, Screens = r.Screens, ScreensUntil = r.Screens != "" ? v.Turn + 1 : 0, Obsidians = r.Obsidians, Freed = r.Freed,
                Broken = [.. Enumerable.Repeat(v.Seat, r.Broken)], Standing = r.Standing, Credits = Math.Round(Some(16 + r.Regions * (6 + 34 * p), .6)), Helium = Math.Round(Some(38 + r.Regions * (7 + 6 * p), .4)), Influence = Math.Round(Some(13 + 32 * p, .5)),
                Moods = [new() { Loyalty = Mood(70), Fear = Fear(10) }, new() { Loyalty = Mood(71), Fear = Fear(15) }, new() { Loyalty = Mood(71), Fear = Fear(20) }, new() { Loyalty = Mood(60 + 14 * early), Fear = Fear(25) }, new() { Loyalty = Mood(62 + 13 * early), Fear = Fear(25) }, new() { Loyalty = Mood(57 + 70 * p - 33 * p * p), Fear = Fear(55) }],
                Circle = [.. r.Circle.Select(x => { var c = x.Copy(); c.Loyalty = Math.Clamp(60 + 9 * Gauss(), 26, 100); return c; })], Reforms = [.. r.Reforms], Worlds = [.. r.Worlds], RainReady = r.Refit, Claiming = r.Claiming, ClaimTurns = r.ClaimTurns,
                Relations = new Relation[houses], TruceEnds = new int[houses], Cause = new bool[houses], Watched = new int[n], OathReady = v.Turn + 3,
            };
            h.Relations[v.Seat] = r.Relation; h.TruceEnds[v.Seat] = r.TruceEnds; h.Feuds = [.. Enumerable.Range(0, houses).Select(o => new Feud { Heat = o == v.Seat ? r.Heat : r.Feuds?.Contains(o) == true ? Balance.BloodFeud + 10 : 0, Quiet = v.Turn + 3, Since = o == v.Seat && v.Seat < v.Me.Feuds.Length && seat < v.Me.Feuds.Length ? v.Me.Feuds[seat].Since : 0, Over = o == v.Seat && seat < v.Me.Feuds.Length ? v.Me.Feuds[seat].Over : "", Kept = o == v.Seat ? r.Kept : 0 })];
            if (r.Lancer != null) { h.Lancer = r.Lancer.Copy(); h.Lancer.Loyalty = 58; }
            if (v.Me.Claiming) h.Cause[v.Seat] = true; foreach (var o in v.Rivals) if (o != r && o.Claiming) h.Cause[o.Seat] = true;
            s.Houses.Add(h);
        }
        foreach (var (a, b, stands, ends) in v.Pacts) { var (x, y) = (s.Houses[a], s.Houses[b]); x.Relations[b] = y.Relations[a] = stands; x.TruceEnds[b] = y.TruceEnds[a] = ends; }

        // ---- the provinces. A House leaves more legions where rivals stand next door, and many more where it is at war with them.
        double per = 3.6 + 10 * p - 4.5 * p * p;
        foreach (var r in v.Regions)
        {
            bool mine = r.Owner == v.Seat; int helium = Lore.Regions[r.Id].Helium; int troops = r.Troops ?? 0;
            if (r.Troops == null && r.Owner < 0) troops = Math.Clamp((int)Math.Round(Some(6 + 5 * p, .5)), 2, 30);
            else if (r.Troops == null)
            {
                int near = 0, foes = 0; var own = s.Houses[r.Owner]; foreach (int l in v.Links(r.Id)) if (v.Regions[l].Owner is >= 0 and var o && o != r.Owner) { near++; if (own.Relations[o] == Relation.War) foes++; }
                double share = foes > 0 ? 1.05 + .2 * Math.Min(near, 3) : .68 + .2 * Math.Min(near, 3); if (r.Id == v.Throne) share = Math.Max(share, 1.2); if (own.Claiming) share *= 1.15;
                troops = Math.Clamp((int)Math.Round(Some(per * share, foes > 0 ? .75 : .95)), 1, 60);
            }
            double rising = r.Rising ?? (r.Owner < 0 ? Math.Clamp(10 + 32 * p + 8 * Gauss(), 0, 90) : Math.Clamp(9 + 55 * p - 25 * p * p + 2.3 * (helium - 1) + 12 * Gauss(), 0, mine && v.RisingPublic ? Balance.NoticedFrom - 1 : 78));
            var region = new Region { Id = r.Id, Owner = r.Owner, Troops = troops, Forts = r.Forts, Mines = r.Mines, Markets = r.Markets, Rising = rising, StrikeEnds = r.StrikeEnds, Favor = new double[houses], Cruelty = r.Cruelty, CrueltyEnds = r.CrueltyEnds };
            if (r.Owner == Region.Minor) { region.Favor[v.Seat] = r.Favor; foreach (var o in v.Rivals) if (o.Alive && rng.Chance(.22) && v.Links(r.Id).Any(l => v.Regions[l].Owner == o.Seat)) region.Favor[o.Seat] = Math.Round(rng.Range(40, 66)); }
            s.Regions.Add(region);
        }
        // The hidden base lies in a mining province of Mars. One where our own informants have listened for a while without a word is less likely, but it stays possible.
        if (v.BaseStands)
        {
            var known = v.Me.Decisions.Find(d => d.Key is "base" or "refuge"); var places = v.Regions.Where(r => Lore.Regions[r.Id] is { World: World.Mars, Helium: > 1 }).Select(r => r.Id).ToList(); s.Base = known != null ? known.Region : rng.Pick(places);
        }
        new Engine(s, true).Settle(); return s;
    }
}
