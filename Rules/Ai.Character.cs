namespace RedRising.Rules;

/// <summary>
/// What a House likes to do, compared with the average of 1. War also counts for the declaration, Guard for garrisons and forts, Trust for how readily it signs a truce. Whoever is sly breaks one when the seat is at stake.
/// Seat is the wish for the throne, Minor for the land of minor Houses, Fame for Triumphs, Care for relief and rewards, Fist for crackdowns and threats, Eyes for informants, and Show for screens and docks.
/// </summary>
public sealed record Character(double War = 1, double Court = 1, double Build = 1, double Law = 1, double Scheme = 1, double Duel = 1, double Guard = 1, double Trust = 1,
    double Seat = 1, double Minor = 1, double Fame = 1, double Care = 1, double Fist = 1, double Eyes = 1, double Show = 1, bool Sly = false)
{
    static readonly Character[] all =
    [
        new(War: 1.05, Court: 1.1, Law: 1.6, Scheme: 1.3, Duel: .7, Trust: 1.2, Seat: 1.25, Fame: 1.5, Care: .9, Fist: 1.7, Sly: true),
        new(War: 1.3, Court: .65, Build: .8, Law: .75, Scheme: 0, Duel: 3, Seat: .95, Fame: 1.6, Care: .9, Eyes: .7),
        new(War: .85, Court: 1.15, Build: 1.6, Scheme: 2.5, Duel: 0, Trust: 1.3, Minor: .85, Show: 2.2),
        new(War: .95, Court: 1.45, Law: 1.3, Duel: .4, Trust: 1.2, Seat: 1.2, Eyes: 1.6, Show: 1.2, Sly: true),
        new(War: .95, Court: 1.1, Scheme: 0, Duel: 1.4, Guard: 1.15, Trust: 1.6, Care: 2, Fist: .3, Show: .8),
        new(War: .9, Build: 1.15, Scheme: 0, Duel: 1.5, Guard: 2.2, Trust: 1.2, Minor: 1.1, Fist: .8, Show: .4),
    ];
    public static Character Of(HouseId h) => all[(int)h];
    /// <summary>The same in words, for the player.</summary>
    public static string Manner(HouseId h) => h switch
    {
        HouseId.Augustus => "Ambitious. Rules with an iron hand, reaches for the seat, and breaks a truce that stands in the way of a claim.",
        HouseId.Bellona => "Warlike. Attacks often, sends one challenge after the other, keeps its word and despises bribes.",
        HouseId.Julii => "Calculating. Buys the screens and the people of others, and never sends a champion.",
        HouseId.Lune => "Courtly. Wins minor Houses with words, listens everywhere, and breaks a truce that stands in the way of a claim.",
        HouseId.Telemanus => "Loyal. Feeds its people instead of beating them, signs fair truces and keeps them, and never bribes.",
        _ => "Patient. Builds forts, never bribes, holds no Triumphs, and never forgives a broken word.",
    };
    /// <summary>How much this House likes such an order. The planner counts some kinds already where it scores them, and those are left out when whole is false.</summary>
    public double Likes(OrderKind kind, bool whole) => kind switch
    {
        OrderKind.Triumph => Fame, OrderKind.Relief or OrderKind.Reward => Care, OrderKind.Crackdown or OrderKind.Intimidate => Fist, OrderKind.Informants => Eyes, OrderKind.Screens or OrderKind.Docks => Show, _ when !whole => 1,
        OrderKind.DeclareWar => War, OrderKind.Court => Court, OrderKind.Build => Build, OrderKind.Reform => Law, OrderKind.Suborn => Scheme, OrderKind.Duel => Duel, _ => 1,
    };
}

/// <summary>The House as a person: what it likes, whom it trusts, and whom it fears.</summary>
public sealed partial class Planner
{
    /// <summary>How much more this House likes a plan than its worth alone would say.</summary>
    double Likes(Order[] plan, int target)
    {
        double x = self.Likes(plan[^1].Kind, false); if (target >= 0 && plan[^1].Kind is OrderKind.March or OrderKind.IronRain) x *= target == v.Throne ? self.Seat : v.Regions[target].Owner == Region.Minor ? self.Minor : 1; return x;
    }
    /// <summary>The same for a House that compares whole plans by the chance to win: a small push towards what it likes, never more than two in a hundred. Between plans that are about equally good, its character decides.</summary>
    public double Taste(List<Order> plan)
    {
        double sum = 0; foreach (var o in plan)
        {
            double x = self.Likes(o.Kind, true); if (o.Kind is OrderKind.March or OrderKind.IronRain && !v.IsMine(o.Region)) x = o.Region == v.Throne ? self.Seat : v.Regions[o.Region].Owner == Region.Minor ? self.Minor : self.War * Grudge(v.Regions[o.Region].Owner);
            else if (o.Kind == OrderKind.Build && o.Works == Works.Forts) x = self.Guard; else if (o.Kind == OrderKind.DeclareWar) x = o.Choice == Balance.BreakTruce ? .3 * self.Trust : x * Grudge(o.House);
            if (x != 1) sum += Math.Log(Math.Max(.2, x));
        }
        return Math.Clamp(Push * sum, -.02, .02);
    }
    /// <summary>What a liking of 2.7 times the average is worth, as a chance to win.</summary>
    const double Push = .006;
    /// <summary>How much more, or less, a House wants to fight somebody because of what they have done: a broken word, blood, and the ranks that all close against the largest. Truces that were kept speak for them.</summary>
    double Grudge(int seat)
    {
        if (Rival(seat) is not { } r) return 1; double w = v.League == seat ? 1.6 : 1; int broke = me.Broken.Count(b => b == seat); if (broke > 0) w *= me.Id == HouseId.Raa ? 2 : 1.4; if (r.Feud) w *= Balance.FeudWar;
        return seat < me.Feuds.Length ? w * Math.Pow(.85, Math.Min(3, me.Feuds[seat].Kept)) : w;
    }

    double Power(double share) { double n = 0; foreach (var x in mine) n += x.Troops ?? 0; return n * quality * share; }
    bool Tired => me.Mood(Color.Red).Hold < 50 || me.Mood(Color.Gray).Hold < 50;
    /// <summary>What this House thinks of a truce with somebody, whoever offers it.</summary>
    Weighing Peace(RivalView r, bool guest = false) => Talks.Weigh(v, r, false, Power(guest ? Talks.Table : Talks.Usual), Balance.KnownQuality(r), Tired, guest);
    /// <summary>Whether it would be foolish to ask: they have just said no, or everybody can see that they will.</summary>
    bool Asks(RivalView r, bool guest = false)
    {
        if (r.Relation != Relation.War || r.Seat < me.Feuds.Length && me.Feuds[r.Seat].Asked is > 0 and var last && v.Turn < last + Balance.AskAgain(v.Pace)) return false;
        return Talks.Theirs(v, r, guest).Yes;
    }
    /// <summary>A truce has run out only a moment ago, and nothing has happened since that would be worth a new war.</summary>
    bool Fresh(RivalView r) => !me.Cause[r.Seat] && r.TruceEnds > 0 && v.Turn < r.TruceEnds + Balance.YoungWar(v.Pace) - 1;
    /// <summary>Whoever is much weaker and has been refused, or would be, sends somebody from the circle along: the one who is missed least, and never the Imperator of a House with another war.</summary>
    void OfferPeace(RivalView r)
    {
        if (Peace(r) is not { Yes: true, Ratio: var mood }) return; bool plain = Asks(r), refused = r.Seat < me.Feuds.Length && me.Feuds[r.Seat] is { Asked: > 0 } f && f.Asked >= f.Since;
        if (!gentle && (refused || !plain) && mood < .6 && Asks(r, true) && me.Circle.All(p => p.GuestOf < 0))
        {
            var guest = me.Circle.Where(p => p.Loyalty > Balance.Breaking + 10 && (p.Office != Office.Imperator || wars <= 1)).MinBy(p => Skill(p, p.Office) + (p.Office == Office.Imperator ? 3 : 0));
            if (guest != null && Skill(guest, guest.Office) <= 7 && Try(new Order(OrderKind.Hostage) { House = r.Seat, Person = guest.Id })) return;
        }
        if (plain) Try(new Order(OrderKind.OfferTruce) { House = r.Seat });
    }
    /// <summary>A bribe is for somebody who is dangerous, and only from a Politico who is a match for theirs.</summary>
    bool Bribes(RivalView r, int cunning, int guard) => self.Scheme > 0 && cunning >= guard - 1 && (r.Claiming || r == leader || v.League == r.Seat || r.Relation == Relation.War);
}
