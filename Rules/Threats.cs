namespace RedRising.Rules;

/// <summary>An Iron Rain that a rival could let fall on one province this turn: where its legions would come from, how many, and the helium-3 it would burn.</summary>
/// <param name="Known">Whether the player can see that garrison. Otherwise the number is the guess that Threats.HiddenHost stands for.</param>
public sealed record RainThreat(int From, int Legions, bool Known, double Fuel);

/// <summary>What one rival could throw at one province of the player in a single turn, worked out from what the player can see.</summary>
/// <param name="Near">Legions that stand next door. All of them are counted, although hardly anybody sends the last one.</param>
/// <param name="Power">How strong they are in battle, and RainPower the same together with an Iron Rain.</param>
/// <param name="Chance">The chance that the province falls if all of them come, and RainChance the same together with an Iron Rain.</param>
/// <param name="Sky">Why no Iron Rain can fall there this turn, or an empty text when one can.</param>
/// <param name="Open">Whether they can come at once: they are at war with the player, or a claim of the player has given them the right to.</param>
public sealed record Danger(RivalView Foe, int Near, double Power, double Chance, RainThreat? Rain, double RainPower, double RainChance, string Sky, bool Open)
{
    public double Worst => Math.Max(Chance, RainChance);
}

/// <summary>
/// The estimates of the player's own staff: who could take a province this turn, and with what. Everything here is public or seen by the player.
/// The mood of a rival's Colors, their helium-3 and the garrisons far away stay secret, so the staff takes the worst case for the first two and a guess for the last.
/// </summary>
public static class Threats
{
    /// <summary>Legions that the staff expects in a garrison nobody has seen, and in the strongest one of all those that a rival hides.</summary>
    public const int HiddenGarrison = 4, HiddenHost = 8;

    /// <summary>The strength of the walls of a province of the player with that many legions in it. New legions and forts of this turn do not count, because they are ready only when the battles are over.</summary>
    public static double Walls(PlayerView v, House me, RegionView r, int troops) => Balance.DefensePower(troops, r.Forts, Balance.TroopQuality(me) * Balance.LastStand(v.Mine.Count()) * Balance.HomeGround(me.Id));

    /// <summary>Every rival who could come for this province this turn, the worst one first. A House under a truce is left out: it would have to break its word first, and could march only on the turn after that.</summary>
    /// <param name="me">The House as it will be when the battles begin.</param>
    /// <param name="claim">Counts as if a claim of the player stood already. It ends every truce and gives every rival a just cause.</param>
    public static List<Danger> To(PlayerView v, RegionView r, int troops, House me, bool claim = false)
    {
        claim |= v.Me.Claiming;
        double walls = Walls(v, me, r, troops); var list = new List<Danger>();
        foreach (var foe in v.Rivals.Where(x => x.Alive && (claim || x.Relation != Relation.Truce)))
        {
            var near = v.Links(r.Id).Select(l => v.Regions[l]).Where(x => x.Owner == foe.Seat).Select(x => (x.Id, Legions: x.Troops ?? HiddenGarrison)).ToList(); double quality = Balance.KnownQuality(foe);
            var (rain, sky) = Rain(v, foe, r.Id); int all = near.Sum(x => x.Legions); if (all == 0 && rain == null) continue;
            // Legions next door that fall from the sky instead of marching count once, with the bonus of the Rain.
            double power = all * quality, storm = rain == null ? 0 : power + rain.Legions * quality * (Balance.RainBonus - (near.Any(x => x.Id == rain.From) ? 1 : 0));
            list.Add(new(foe, all, power, Balance.WinChance(power, walls), rain, storm, rain == null ? 0 : Balance.WinChance(storm, walls), sky, foe.Relation == Relation.War || claim));
        }
        return [.. list.OrderByDescending(d => d.Open).ThenByDescending(d => d.Chance).ThenByDescending(d => d.Worst)];
    }
    /// <summary>The Iron Rain that a rival could let fall on a province this turn, or the reason why there can be none.</summary>
    public static (RainThreat? Rain, string Sky) Rain(PlayerView v, RivalView foe, int region)
    {
        var w = Lore.Regions[region].World; string world = Lore.Of(w).InText;
        if (w == World.Luna && v.HomeFleet) return (null, "The Sovereign's home fleet lets no Iron Rain fall on Luna.");
        if (v.Worlds.Count() > 1 && foe.Orbit != w) return (null, $"Their fleet lies over {Lore.Of(foe.Orbit).InText}" + (Lore.Lane(foe.Orbit, w) ? $". If it sails now, an Iron Rain can fall on {world} from next turn on." : $", too far away from {world}."));
        if (foe.Refit > v.Turn) return (null, $"Their fleet is refitting until turn {foe.Refit}.");
        if (v.Me.LongMatch && foe.Standing < Balance.BlessingStanding) return (null, $"The Whites bless no Iron Rain of a House below {Balance.BlessingStanding:0} standing.");
        var from = v.Regions.Where(x => x.Owner == foe.Seat && (Lore.Regions[x.Id].World == w || Lore.Lane(Lore.Regions[x.Id].World, w))).ToList();
        // Next door their legions could march as well, so there the Rain adds only its bonus.
        var links = v.Links(region); double More((int Id, int Legions, bool Known) x) => x.Legions * (Balance.RainBonus - (links.Contains(x.Id) ? 1 : 0));
        var hosts = from.Select(x => (x.Id, Legions: x.Troops ?? HiddenHost, Known: x.Troops != null)).Where(x => x.Legions >= (v.Me.LongMatch ? Balance.GrandRain : 1)).ToList();
        if (hosts.Count == 0) return (null, v.Me.LongMatch && from.Count > 0 ? $"An Iron Rain needs {Balance.GrandRain} legions in one province, and they have not that many together." : "None of their legions stand close enough for an Iron Rain.");
        var (id, legions, known) = hosts.OrderByDescending(More).First();
        double fuel = Math.Round((Balance.RainFuel + 2 * legions) * (1 - Balance.PrizeFuel * foe.Prizes) * (foe.Reforms.Contains("sect") ? .5 : 1) * (foe.Worlds.Contains(World.Venus) ? .5 : 1));
        return (new(id, legions, known, fuel), "");
    }
    /// <summary>The chance that a province falls when all of these come on the same turn, one after the other. Each attack that fails still costs the garrison legions.</summary>
    public static double Together(PlayerView v, RegionView r, int troops, House me, IEnumerable<Danger> all, bool rain)
    {
        double stands = 1, left = troops;
        foreach (var d in all.OrderByDescending(d => d.Power))
        {
            double power = rain ? Math.Max(d.Power, d.RainPower) : d.Power, walls = Walls(v, me, r, (int)Math.Round(left)); if (power <= 0) continue;
            stands *= 1 - Balance.WinChance(power, walls); left = Math.Max(Math.Min(1, left), left * (1 - .5 * Math.Min(1, power / walls)));
        }
        return 1 - stands;
    }
}

/// <summary>What a claim to the seat asks for and what it sets loose, for the player who is about to make one.</summary>
public static class ClaimPlan
{
    /// <summary>What has to be true on the turn of the claim. Only the first two have to stay true.</summary>
    public static List<(bool Met, string Need, bool Lasting)> Needs(PlayerView v)
    {
        int n = v.Mine.Count(); bool seat = v.IsMine(v.Throne);
        return [(seat, seat ? $"{Lore.Regions[v.Throne].Name} is yours" : $"Hold {Lore.InText(v.Throne)}", true), (n >= v.ClaimRegions, $"{v.ClaimRegions} provinces: you hold {n}", true),
            (v.Me.Standing >= Balance.ClaimStanding, $"{Balance.ClaimStanding:0} standing: you have {Math.Floor(v.Me.Standing):0}", false), (v.Me.Mood(Color.Gold).Obedience == Obedience.Willing, v.Me.Mood(Color.Gold).Obedience == Obedience.Willing ? "Your Golds are willing" : "Your Golds are not willing", false)];
    }
    /// <summary>The turns that count: the first one after the claim, and the one at whose end the seat is won. The turn of the claim itself does not count.</summary>
    public static (int First, int Last) Span(PlayerView v) => v.Me.Claiming ? (v.Turn, v.Turn + Math.Max(1, v.ClaimHold - v.Me.ClaimTurns) - 1) : (v.Turn + 1, v.Turn + v.ClaimHold);
    /// <summary>Whether the match is over before a claim made now could be won.</summary>
    public static bool TooLate(PlayerView v) => !v.Me.Claiming && Span(v).Last > v.Turns;
    /// <summary>Provinces that can be lost before the claim falls. The seat is never one of them.</summary>
    public static int Spare(PlayerView v) => v.Mine.Count() - v.ClaimRegions;

    /// <summary>What a rival will probably do about a claim of this player, in one sentence. The computer Houses follow the skill that the match was set to, and nobody can speak for a person.</summary>
    public static string Reaction(PlayerView v, RivalView r)
    {
        int next = v.Me.Claiming ? v.Turn : v.Turn + 1; string truce = r.Relation == Relation.Truce ? $"The truce until turn {r.TruceEnds} ends with your claim. " : "";
        if (r.Relation == Relation.War) return "Already at war with you. The seat and any province that your claim needs become their first targets.";
        if (r.Human) return truce + "A person leads this House. The claim gives them the right to declare war for free.";
        int late = v.ClaimHold / 2 - Math.Max(0, v.Me.ClaimTurns); if (v.Difficulty == Difficulty.Gentle && late > 0) return truce + $"Slow to act: expect war on turn {next + late}.";
        return truce + $"Expect war on turn {next}, and an attack on the same turn.";
    }
}
