namespace RedRising.Rules;

/// <summary>How open a rival is to a truce, as far as anybody can tell from outside.</summary>
public enum Openness { Closed, Doubtful, Open, Eager }

/// <summary>How far the player is from winning over a minor House with visits.</summary>
/// <param name="Gain">Trust that one visit adds.</param>
/// <param name="Visits">Visits that are still needed, one each turn, if no rival comes too.</param>
/// <param name="Joins">The turn at whose end they join, if the first of these visits is made now.</param>
/// <param name="Rivals">Houses who hold a province next door and could court them as well.</param>
public sealed record Courtship(double Trust, double Gain, int Visits, int Joins, IReadOnlyList<RivalView> Rivals);

/// <summary>What decides whether a House signs a truce, from what outweighs everything to what is only a comparison of legions.</summary>
public enum Ground { Claim, Oath, Crown, Ranks, Seat, Over, Young, Border, End, Word, Blood, Weak, Even, Strong }
/// <summary>How a House answers an offer of a truce, and the one ground that decides it.</summary>
/// <param name="Ratio">How strong it feels, compared with the strength up to which it signs. 0 when nothing speaks against a truce, and Never when nothing can move it.</param>
public readonly record struct Weighing(Ground Why, double Ratio) { public const double Never = 99; public bool Yes => Ratio <= 1; }

/// <summary>
/// What an agreement means, how a House weighs a truce or a war, and where a negotiation stands. The computer Houses decide by the same reasons on every level, and the screen names those reasons, so that a person can understand them and act on them.
/// Nothing here asks who is a person.
/// </summary>
public static class Talks
{
    /// <summary>What is agreed with a rival right now: what both may do, and what can end it.</summary>
    public static (string Now, string Ends) Pact(PlayerView v, RivalView r)
    {
        bool guest = Checker.Pledged(v, r); int last = Math.Min(v.Turns, r.TruceEnds - 1);
        return r.Relation switch
        {
            Relation.War => ($"Both sides can attack at any time.{About(v, r)}", v.Me.Claiming || r.Claiming ? "No truce can be signed while one of you claims the seat." : "The war ends only when one of you offers a truce and the other accepts it."),
            Relation.Truce => ($"No war, no attack and no duel {(last <= v.Turn ? "this turn" : $"up to the end of turn {last}")}{(guest ? ". A guest seals it" : "")}.", $"{(last >= v.Turns ? "It holds to the end of the match." : $"On turn {last + 1} it turns into peace, and either side can declare war again.")} A claim to the seat by either of you ends it at once. Whoever breaks it can attack only one turn later."),
            _ => ("Nobody can attack without declaring war first.", (r.Feud ? "But there is blood between you, and both sides have a just cause at any time. " : "") + "Either side can declare war and attack on the same turn. Only a truce protects you from that."),
        };
    }

    // ---------------------------------------------------------------- what a war is about

    /// <summary>What a House is after when it declares a war: what weighs most in its own reckoning, and everybody can see that it is so. Computer Houses let their herald say it.</summary>
    public static string Casus(GameState s, House a, House b, bool breaks = false)
    {
        int Land(House h) { int n = 0; foreach (var r in s.Regions) if (r.Owner == h.Seat) n++; return n; }
        int throne = s.Regions[Lore.Throne(s.Regions.Count)].Owner, mine = Land(a), need = Balance.ClaimRegions(s.Config); if (breaks) return throne == b.Seat ? "seat" : "land"; // nobody breaks a truce for less
        return b.Claiming ? "claim" : s.League == b.Seat ? "league" : a.Broken.Contains(b.Seat) ? "word" : a.Heat(b.Seat) >= Balance.BloodFeud ? "blood" : a.Cause[b.Seat] ? "cause" : throne == b.Seat ? "seat" : throne == a.Seat && mine < need ? "land" : Land(b) < mine ? "weak" : "greed";
    }
    /// <summary>The same for the war that is on, in one sentence.</summary>
    static string About(PlayerView v, RivalView r) => r.Seat >= v.Me.Feuds.Length || v.Me.Feuds[r.Seat] is not { Since: > 0 } f ? "" : $" This war began on turn {f.Since}, " + f.Over switch
    {
        "claim" => "over a claim to the seat.", "league" => "when the Houses closed ranks against the largest one.", "word" => "over a broken word.", "blood" => "over spilled blood.", "cause" => "over an old wrong.", "both" => "and both of you declared it.",
        "seat" => $"over {Lore.InText(v.Throne)}.", "land" => "because a claim needs land.", "weak" => "because one of you looked weak.", _ => "without any reason but land.",
    };

    // ---------------------------------------------------------------- how a truce is weighed

    /// <summary>How the one who is asked for a truce weighs it. Both sides can work this out, only the one who is asked knows their own legions and people better.</summary>
    /// <param name="theirs">The rival is asked and the House of this view offers. Otherwise it is the other way round.</param>
    /// <param name="power">The power of all legions of the one who is asked.</param>
    /// <param name="foe">How well the legions of the other one fight.</param>
    /// <param name="tired">Their own Reds or Grays have had enough.</param>
    /// <param name="guest">Somebody comes with the offer, to live with them as a pledge. That also ends a war that has just begun.</param>
    public static Weighing Weigh(PlayerView v, RivalView r, bool theirs, double power, double foe, bool tired = false, bool guest = false)
    {
        var me = v.Me; var id = theirs ? r.Id : me.Id; int asker = theirs ? v.Seat : r.Seat, land = theirs ? v.Mine.Count : r.Regions, betrayed = theirs ? r.Broken : me.Broken.Count(b => b == r.Seat); bool gentle = v.Difficulty == Difficulty.Gentle;
        var page = r.Seat < me.Feuds.Length ? me.Feuds[r.Seat] : null; static Weighing No(Ground g) => new(g, Weighing.Never); static Weighing Yes(Ground g) => new(g, 0);
        if (r.Claiming || me.Claiming) return No(Ground.Claim); if (betrayed > 1 || betrayed == 1 && id == HouseId.Raa) return No(Ground.Oath);
        if (Crown(v, r) != null) return Yes(Ground.Crown); if (v.League == asker) return No(Ground.Ranks); if (v.League >= 0 && v.League != (theirs ? r.Seat : v.Seat) && (theirs ? v.Stand(r.Seat, v.League) : v.Rival(v.League)?.Relation) == Relation.War) return Yes(Ground.Crown);
        if (v.Regions[v.Throne].Owner == asker && land >= v.ClaimRegions - 1 && v.Turn + (theirs ? v.ClaimHold : r.ClaimHold) <= v.Turns) return No(Ground.Seat);
        if (page != null && r.Relation == Relation.War) { if (page.Over == "claim" || page.Over == "league" && v.League < 0) return Yes(Ground.Over); if (!guest && page.Since > 0 && v.Turn < page.Since + Balance.YoungWar(v.Pace)) return No(Ground.Young); }
        bool touch = false; foreach (var x in v.Regions) if (x.Owner == r.Seat && v.Borders(x.Id)) { touch = true; break; } if (!touch && betrayed == 0) return Yes(Ground.Border);
        if (!gentle && v.Turns - v.Turn <= Late(v) && Ahead(v, asker)) return No(Ground.End);
        // Their legions against what the land of the other one could throw at them.
        int wars = 0; if (theirs) { foreach (var p in v.Pacts) if (p.Relation == Relation.War && (p.A == r.Seat || p.B == r.Seat)) wars++; if (r.Relation == Relation.War) wars++; } else foreach (var x in v.Rivals) if (x.Alive && x.Relation == Relation.War) wars++;
        double word = theirs ? Balance.Word(v.Rivals.Sum(x => x.Broken), me.Feuds.Sum(f => f.Kept)) : Balance.Word(r.Broke, r.Kept), own = betrayed > 0 ? Balance.Betrayed : 1, blood = r.Feud ? Balance.FeudTrust : 1;
        double limit = (gentle ? .6 : wars > 1 ? 1.1 : .75) * (tired ? 1.5 : 1) * Character.Of(id).Trust * Level.Of(v.Difficulty).Peace, ratio = power / Math.Max(1, land * 5 * foe) / limit, all = ratio / (word * own * blood);
        return new(all <= 1 ? all < .6 ? Ground.Weak : Ground.Even : ratio > 1 ? Ground.Strong : own < 1 || word < 1 && ratio / word > 1 ? Ground.Word : Ground.Blood, all);
    }
    /// <summary>The share of the legions that the one who is asked for a truce counts, without a guest and with one.</summary>
    public const double Usual = .85, Table = .55;
    static RivalView? Crown(PlayerView v, RivalView but) { foreach (var x in v.Rivals) if (x.Alive && x.Claiming && x != but) return x; return null; }
    /// <summary>The last turns, in which everybody counts what the Senate will count.</summary>
    static int Late(PlayerView v) => Math.Max(3, v.Turns / 10);
    /// <summary>Whether this House would be first if the Senate counted now, as far as everybody can see it.</summary>
    static bool Ahead(PlayerView v, int seat)
    {
        double Of(int s, int held, double name, int laws, int worlds) => held * Balance.ScoreProvince + (v.Regions[v.Throne].Owner == s ? Balance.ScoreThrone : 0) + worlds * Balance.ScoreWorld + name * Balance.ScoreStanding + laws * Balance.ScoreReform;
        double best = Of(v.Seat, v.Mine.Count, v.Me.Standing, v.Me.Reforms.Count, v.Me.Worlds.Count); int first = v.Seat; foreach (var x in v.Rivals) if (x.Alive && Of(x.Seat, x.Regions, x.Standing, x.Reforms.Count, x.Worlds.Count) is var n && n > best) (best, first) = (n, x.Seat); return first == seat;
    }

    /// <summary>How a rival would answer an offer of a truce, and why. It is how they really decide, but with the legions that the player can see, so it can be wrong where legions decide. Nobody can speak for a person.</summary>
    public static (Openness Mood, string Why) Truce(PlayerView v, RivalView r) => Answer(v, r, false);
    /// <summary>The same for an offer that comes with a guest. For a guest they think of only half of their legions, and they also listen without a war.</summary>
    public static (Openness Mood, string Why) Guest(PlayerView v, RivalView r) => r.Relation == Relation.War || r.Claiming || v.Me.Claiming || r.Remembers || r.Broken > 1 || r.Human ? Answer(v, r, true)
        : r.Relation == Relation.Truce ? (Openness.Eager, "The two of you have a truce already, and a guest makes it a longer one.") : Bound(v, r, true) is { } why ? why == Ground.Even ? (Openness.Closed, "Without a war they will not tie their hands.") : (Openness.Closed, Say(v, r, new(why, Weighing.Never))) : (Openness.Eager, "Without a war they are in no hurry, but they like a full table.");
    /// <summary>What keeps a House from taking a guest in the middle of peace, or null when it opens the door.</summary>
    public static Ground? Bound(PlayerView v, RivalView r, bool theirs)
    {
        var why = Weigh(v, r, theirs, 0, 1, guest: true); return !why.Yes ? why.Why : (theirs ? r.Broken : v.Me.Broken.Count(b => b == r.Seat)) > 0 ? Ground.Word : r.Feud ? Ground.Blood : Character.Of(theirs ? r.Id : v.Me.Id).Sly ? Ground.Even : null;
    }
    /// <summary>How a rival weighs an offer of this House, as far as it can be seen from here.</summary>
    public static Weighing Theirs(PlayerView v, RivalView r, bool guest = false)
    {
        double legions = 0; foreach (var x in v.Regions) if (x.Owner == r.Seat) legions += x.Troops ?? Threats.HiddenGarrison;
        return Weigh(v, r, true, (guest ? Table : Usual) * legions * Balance.KnownQuality(r), Balance.TroopQuality(v.Me) / Balance.Willingness(v.Me), guest: guest);
    }
    static (Openness Mood, string Why) Answer(PlayerView v, RivalView r, bool guest)
    {
        if (r.Human && !r.Claiming && !v.Me.Claiming && !r.Remembers) return (Openness.Open, "A person leads this House. Ask them."); var w = Theirs(v, r, guest);
        return (w.Ratio >= Weighing.Never ? Openness.Closed : w.Ratio <= .7 ? Openness.Eager : w.Yes ? Openness.Open : Openness.Doubtful, Say(v, r, w));
    }
    /// <summary>Why a rival comes with an offer of a truce, in one sentence, for the player who has to answer it.</summary>
    public static string Offer(PlayerView v, RivalView r) => r.Human || Answer(v, r, false) is not (>= Openness.Open, var why) ? "" : why;

    /// <summary>The ground that decides, told to the player.</summary>
    static string Say(PlayerView v, RivalView r, Weighing w) => w.Why switch
    {
        Ground.Claim => "Nobody signs a truce while one of you claims the seat.",
        Ground.Oath => r.Remembers ? "You broke your word to them. They will never sign again." : "They have seen what your word is worth. They will not sign again.",
        Ground.Crown => Crown(v, r) is { } c ? $"The claim of House {Lore.Of(c.Id).Name} worries them more than you do." : $"They are at war with House {Lore.Of(v.Rival(v.League)!.Id).Name}, against which all have closed ranks. One war is enough for them.",
        Ground.Ranks => $"You are too far ahead. All others stand together against you for as long as you hold more than {League.Calm(v)} provinces.",
        Ground.Seat => "You hold the seat and could soon claim it. Nobody gives you quiet nights for that.",
        Ground.Over => "What this war began over is settled. They see no reason to go on.",
        Ground.Young => $"This war has only just begun. They will not talk about peace before turn {v.Me.Feuds[r.Seat].Since + Balance.YoungWar(v.Pace)}, unless a guest comes with the offer.",
        Ground.Border => "You share no border, so this war brings them nothing.",
        Ground.End => "The Senate will soon count the provinces, and you are ahead. They will not let you rest now.",
        Ground.Word => r.Broken > 0 ? "You broke your word to them once, and they have not forgotten it." : "They have heard what became of others who trusted your word.",
        Ground.Blood => "There is blood between you, and it speaks louder than reason.",
        Ground.Weak => "They are weaker than you, and they know it.",
        Ground.Even => "Neither of you is clearly stronger. A pause would suit them.",
        _ => "They think that they are winning." + (v.Rivals.Count(x => x.Alive) > 1 ? " A second war or tired people could change that." : ""),
    };

    /// <summary>Where the courtship of a minor House stands.</summary>
    public static Courtship Court(PlayerView v, int region)
    {
        double trust = v.Regions[region].Favor, gain = Balance.CourtGain(v.Me, region); int visits = Math.Max(1, (int)Math.Ceiling(Math.Max(1, Balance.CourtGoal - trust) / gain - 1e-9));
        return new(trust, gain, visits, v.Turn + visits - 1, [.. v.Rivals.Where(r => r.Alive && v.Links(region).Any(l => v.Regions[l].Owner == r.Seat))]);
    }
}
