namespace RedRising.Rules;

/// <summary>What a computer House does in the dark: the mines, its guests, the hidden city and the Obsidians of the Southern Ice.</summary>
public sealed partial class Planner
{
    /// <summary>How little a House cares about what is done below. House Telemanus and House Raa never do such things.</summary>
    double Cruel => me.Id switch { HouseId.Augustus => 1.5, HouseId.Julii => 1.1, HouseId.Lune => .8, HouseId.Bellona => .5, _ => 0 };
    /// <summary>Houses that would never break their word or lay a hand on a guest.</summary>
    bool Honest => self.Trust >= 1;

    void Dark()
    {
        if (!gentle && Cruel > 0 && me.Helium < 40 && me.Mood(Color.Red).Loyalty > 50 && me.Standing > 40 && me.Cruel.Count == 0) foreach (var r in mine.Where(r => Balance.Digs(r.Id, r.Mines))) foreach (var m in Balance.Cruelties)
        {
            // What it brings, less what a scandal would cost, and nothing at all for whoever has helium-3 enough.
            double more = (Lore.Regions[r.Id].Helium + Balance.MineHelium(r.Id) * r.Mines) * m.More * m.Turns, caught = 1 - Math.Pow(1 - Balance.CrueltyRisk(me, m), m.Turns);
            Idea((more * (me.Helium < 20 ? 2.1 : 1.3) + (r.Rising is > 55 && m.Relief > 0 ? 45 : 0) - 90 * caught) * Cruel, new Order(OrderKind.Cruelty) { Region = r.Id, Key = m.Key });
        }
        Ice(); Household();
    }

    void Ice()
    {
        int ice = Lore.SouthernIce; if (ice < 0 || ice >= v.Regions.Count) return; int owner = v.Regions[ice].Owner; double red = me.Mood(Color.Red).Loyalty;
        if (v.IsMine(ice))
        {
            if (!gentle && me.Mood(Color.Gray).Hold > 55) Idea(62 * aggression, new Order(OrderKind.Recruit) { Region = ice, Amount = 1, Key = "obsidians" });
            if (me.Id == HouseId.Telemanus && me.Obsidians >= 2 && me.Mood(Color.Gold).Loyalty > 78) Idea(40, new Order(OrderKind.Truth) { Region = ice });
        }
        else if (!v.TruthTold && !gentle && progress > .35 && rng.Chance(.15))
        {
            // The truth is a weapon against whoever leads an army of believers. Against a minor House it only pays if the clans would come over.
            double wish = Rival(owner) is { } r ? r.Relation == Relation.Truce ? 0 : (r.Relation == Relation.War ? 22 : 0) + 9 * r.Obsidians + (r == leader ? 12 : 0) : owner == Region.Minor && red > Balance.TruthTrust + 12 ? 18 : 0;
            if (red < Balance.TruthTrust) wish *= .4; if (me.Mood(Color.Gold).Hold < 62) wish = 0;
            if (me.Watched[ice] >= v.Turn) Idea(wish * 1.6, new Order(OrderKind.Truth) { Region = ice }); else Idea(wish * .9, new Order(OrderKind.Informants) { Region = ice });
        }
    }

    /// <summary>Guests in the house, and words that could be broken.</summary>
    void Household()
    {
        foreach (var (from, p) in v.Guests)
        {
            if (from.Relation == Relation.Truce) continue; bool wronged = me.Broken.Contains(from.Seat);
            if (from.Relation != Relation.War || Honest || !Blood(from) && me.Standing < Balance.ClaimStanding + 5) Try(new Order(OrderKind.SendHome) { Person = p.Id });
            else if (wronged && me.Id == HouseId.Augustus && !gentle && rng.Chance(.08)) Try(new Order(OrderKind.SendHome) { Person = p.Id, Choice = Balance.GuestDead });
        }
        if (Honest || gentle || me.Claiming || claimant != null || wars > 1 || progress < .25 || me.Standing < 42 || !rng.Chance(.4)) return;
        double total = mine.Sum(x => x.Troops ?? 0) * quality;
        var prey = v.Rivals.Where(r => r.Alive && r.Relation == Relation.Truce && r.TruceEnds > v.Turn + 3 && !me.Circle.Any(p => p.GuestOf == r.Seat) && v.Regions.Any(x => x.Owner == r.Seat && v.Borders(x.Id)) && total > 4 * r.Regions * rivalForce[r.Seat] && !(r.Human && progress < Balance.Welcome(skill, v.Map))).MinBy(r => r.Regions);
        if (prey != null) Try(new Order(OrderKind.DeclareWar) { House = prey.Seat, Choice = Balance.BreakTruce });
    }

    /// <summary>Offers peace, sometimes with somebody from the circle as a pledge. The one who is missed least goes, and never the Imperator of a House with another war.</summary>
    void OfferPeace(RivalView r)
    {
        if (!gentle && me.Circle.All(p => p.GuestOf < 0) && rng.Chance(.3 * self.Trust))
        {
            var guest = me.Circle.Where(p => p.Loyalty > Balance.Breaking + 10 && (p.Office != Office.Imperator || wars <= 1)).MinBy(p => Skill(p, p.Office) + (p.Office == Office.Imperator ? 3 : 0));
            if (guest != null && Skill(guest, guest.Office) <= 7 && Try(new Order(OrderKind.Hostage) { House = r.Seat, Person = guest.Id })) return;
        }
        Try(new Order(OrderKind.OfferTruce) { House = r.Seat });
    }

    /// <summary>Whoever broke their word is not trusted easily again, and never by House Raa.</summary>
    bool Resents(RivalView r) => me.Broken.Contains(r.Seat) && (me.Id == HouseId.Raa || Blood(r) || rng.Chance(.6));
    /// <summary>Whether a feud speaks louder than reason. Whoever would sign otherwise often signs all the same.</summary>
    bool Hates(RivalView r) => r.Feud && !r.Claiming && claimant == null && rng.Chance(1 - Balance.FeudTrust);
    /// <summary>Whether they have killed a guest from this House. There is no peace after that.</summary>
    bool Blood(RivalView r) => me.Broken.Count(b => b == r.Seat) > 1;
    int ChooseGuest(RivalView? r)
    {
        if (r == null || r.Claiming || Resents(r) || Hates(r)) return 1; if (r.Relation == Relation.Peace) return r != leader && rng.Chance(.6 * self.Trust) ? 0 : 1;
        return r.Relation == Relation.Truce || WantsPeace(r, mine.Sum(x => x.Troops ?? 0) * .55, v.Regions.Any(x => x.Owner == r.Seat && v.Borders(x.Id))) ? 0 : 1;
    }
    /// <summary>Whoever is strong wants the Rising gone, and whoever has trouble at home buys peace. What people think of a bomb depends on the House.</summary>
    int ChooseBase(Decision d)
    {
        const int storm = 0, bomb = 1, terms = 2, listen = 3; bool town = d.Key == "refuge"; if (gentle) return rng.Chance(.5) ? terms : storm;
        if (mine.Any(r => r.Rising > 50) && me.Mood(Color.Gold).Hold > 68) return terms; double price = town ? Balance.TownStormPrice : Balance.StormPrice; bool rich = me.Credits > price + 10;
        if (me.Id is HouseId.Raa or HouseId.Telemanus) return rich && !town ? storm : terms;
        if (rng.Chance(.22 * Cruel) && me.Mood(Color.Red).Loyalty > 45) return bomb; return rich && rng.Chance(town ? .7 : .45) ? storm : me.Mood(Color.Gold).Hold > 68 ? terms : listen;
    }
}
