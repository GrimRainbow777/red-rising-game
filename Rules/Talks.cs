namespace RedRising.Rules;

/// <summary>How open a rival is to a truce, as far as anybody can tell from outside.</summary>
public enum Openness { Closed, Doubtful, Open, Eager }

/// <summary>How far the player is from winning over a minor House with visits.</summary>
/// <param name="Gain">Trust that one visit adds.</param>
/// <param name="Visits">Visits that are still needed, one each turn, if no rival comes too.</param>
/// <param name="Joins">The turn at whose end they join, if the first of these visits is made now.</param>
/// <param name="Rivals">Houses who hold a province next door and could court them as well.</param>
public sealed record Courtship(double Trust, double Gain, int Visits, int Joins, IReadOnlyList<RivalView> Rivals);

/// <summary>What an agreement means and where a negotiation stands, worked out only from what the player can see.</summary>
public static class Talks
{
    /// <summary>What is agreed with a rival right now: what both may do, and what can end it.</summary>
    public static (string Now, string Ends) Pact(PlayerView v, RivalView r)
    {
        bool guest = Checker.Pledged(v, r); int last = Math.Min(v.Turns, r.TruceEnds - 1);
        return r.Relation switch
        {
            Relation.War => ("Both sides can attack at any time.", v.Me.Claiming || r.Claiming ? "No truce can be signed while one of you claims the seat." : "The war ends only when one of you offers a truce and the other accepts it."),
            Relation.Truce => ($"No war, no attack and no duel {(last <= v.Turn ? "this turn" : $"up to the end of turn {last}")}{(guest ? ". A guest seals it" : "")}.", $"{(last >= v.Turns ? "It holds to the end of the match." : $"On turn {last + 1} it turns into peace, and either side can declare war again.")} A claim to the seat by either of you ends it at once. Whoever breaks it can attack only one turn later."),
            _ => ("Nobody can attack without declaring war first.", (r.Feud ? "But there is blood between you, and both sides have a just cause at any time. " : "") + "Either side can declare war and attack on the same turn. Only a truce protects you from that."),
        };
    }

    /// <summary>
    /// How a rival would probably answer an offer of a truce, and why. It follows the same reasons as the rivals themselves, but with the numbers that the player can see, so it can be wrong.
    /// Nobody can speak for a person.
    /// </summary>
    public static (Openness Mood, string Why) Truce(PlayerView v, RivalView r)
    {
        var (mood, why) = Weigh(v, r, .85);
        return Wary(r, mood, why);
    }
    /// <summary>Whoever was betrayed once refuses more often than not, whatever else speaks for a truce.</summary>
    static (Openness Mood, string Why) Wary(RivalView r, Openness mood, string why) => r.Broken == 1 && !r.Human && mood > Openness.Doubtful ? (Openness.Doubtful, "You broke your word to them once, and they have not forgotten it.") : (mood, why);
    /// <summary>The same for an offer that comes with a guest. For a guest they think of only half of their legions, and they also listen without a war.</summary>
    public static (Openness Mood, string Why) Guest(PlayerView v, RivalView r)
    {
        double Weight(int seat, int regions) => regions + (v.Regions[v.Throne].Owner == seat ? 1 : 0); double mine = Weight(v.Seat, v.Mine.Count());
        var (mood, why) = r.Claiming || v.Me.Claiming || r.Remembers || r.Broken > 1 || r.Human || r.Relation == Relation.War ? Weigh(v, r, .55)
            : r.Relation == Relation.Truce ? (Openness.Eager, "The two of you have a truce already, and a guest makes it a longer one.")
            : mine > Weight(r.Seat, r.Regions) && v.Rivals.All(x => !x.Alive || Weight(x.Seat, x.Regions) <= mine) ? (Openness.Closed, "You are the strongest House. Without a war they will not tie their hands.")
            : .6 * Character.Of(r.Id).Trust >= .55 ? (Openness.Open, "Without a war they are in no hurry, but they like a full table.") : (Openness.Doubtful, "Without a war they are in no hurry.");
        return Wary(r, mood, why);
    }
    /// <param name="share">How many of their legions they count when they compare themselves with the player.</param>
    static (Openness Mood, string Why) Weigh(PlayerView v, RivalView r, double share)
    {
        if (r.Claiming || v.Me.Claiming) return (Openness.Closed, "Nobody signs a truce while one of you claims the seat.");
        if (r.Remembers) return (Openness.Closed, "You broke your word to them. They will never sign again.");
        if (r.Human) return (Openness.Open, "A person leads this House. Ask them.");
        if (r.Broken > 1) return (Openness.Closed, "They have seen what your word is worth. They will not sign again.");
        if (v.Rivals.FirstOrDefault(x => x.Alive && x.Claiming) is { } crown) return (Openness.Eager, $"The claim of House {Lore.Of(crown.Id).Name} worries them more than you do.");
        if (!v.Regions.Any(x => x.Owner == v.Seat && v.Links(x.Id).Any(l => v.Regions[l].Owner == r.Seat))) return r.Feud ? (Openness.Open, "You share no border, but there is blood between you.") : (Openness.Eager, "You share no border, so this war brings them nothing.");
        // The same comparison that they make: their legions against what your land could throw at them.
        int houses = 1 + v.Rivals.Count(x => x.Alive), mine = v.Mine.Count(), all = mine + v.Rivals.Where(x => x.Alive).Sum(x => x.Regions);
        bool gentle = v.Difficulty == Difficulty.Gentle; double ahead = (double)mine * houses / all;
        if (v.Difficulty == Difficulty.Fair && houses > 2 && ahead > 1.15 && r.Regions * houses <= all && v.Rivals.All(x => x.Regions <= mine)) return (ahead > 1.5 ? Openness.Closed : Openness.Doubtful, "You are too far ahead. The smaller Houses stand together against you.");
        // Where the line is depends on how well they play, and a House with two wars draws it much later. What they see of our troops is what everybody sees: our Golds and Grays are not part of it.
        int wars = (r.Relation == Relation.War ? 1 : 0) + v.Pacts.Count(p => p.Relation == Relation.War && (p.A == r.Seat || p.B == r.Seat)); double line = Character.Of(r.Id).Trust * (gentle ? .6 : wars > 1 ? 1.1 : .75), seen = gentle ? 1 : .96 * Balance.TroopQuality(v.Me) / Balance.Willingness(v.Me);
        double strength = share * v.Regions.Where(x => x.Owner == r.Seat).Sum(x => (double)(x.Troops ?? Threats.HiddenGarrison)) * Balance.KnownQuality(r) / Math.Max(1, mine * 5 * seen) / line;
        return strength < .8 ? (r.Feud ? Openness.Open : Openness.Eager, "They are weaker than you, and they know it." + (r.Feud ? " The feud between you can still spoil it." : "")) : strength < 1.05 ? (r.Feud ? Openness.Doubtful : Openness.Open, "Neither of you is clearly stronger. It can go either way.")
            : strength < 2 ? (Openness.Doubtful, "They feel strong enough to go on. Tired people or a second war could change that.") : (Openness.Closed, "They think that they are winning.");
    }

    /// <summary>Where the courtship of a minor House stands.</summary>
    public static Courtship Court(PlayerView v, int region)
    {
        double trust = v.Regions[region].Favor, gain = Balance.CourtGain(v.Me, region); int visits = Math.Max(1, (int)Math.Ceiling(Math.Max(1, Balance.CourtGoal - trust) / gain - 1e-9));
        return new(trust, gain, visits, v.Turn + visits - 1, [.. v.Rivals.Where(r => r.Alive && v.Links(region).Any(l => v.Regions[l].Owner == r.Seat))]);
    }
}
