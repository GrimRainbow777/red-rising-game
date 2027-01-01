namespace RedRising.Rules;

/// <summary>How a computer House uses its fleet, its champion and a lancer in waiting.</summary>
public sealed partial class Planner
{
    /// <summary>The way to meet this fleet that promises most. A captured ship is worth a little risk, and only Houses with patient Golds talk to stokers.</summary>
    (double Odds, int Way) Approach(RivalView foe)
    {
        double guns = Balance.FleetChance(v, foe); if (gentle) return (guns, Balance.Shell);
        double board = Balance.BoardChance(guns), speak = Balance.SpeakChance(Balance.Crew(me), foe.Crew ?? 65), prize = me.Prizes < Balance.MostPrizes ? 1.2 : 1;
        if (me.Mood(Color.Gold).Loyalty < 58) speak = 0; if (me.Mood(Color.Gray).Hold < 58) board = 0;
        return speak * prize > Math.Max(guns, board * prize) ? (speak, Balance.Speak) : board * prize > guns ? (board, Balance.Board) : (guns, Balance.Shell);
    }
    /// <summary>Attacks an enemy fleet over the same world, which could otherwise drop an Iron Rain at any time.</summary>
    void Hunt()
    {
        if (gentle) return;
        foreach (var r in v.Rivals)
        {
            if (!r.Alive || r.Relation != Relation.War || r.Orbit != me.Orbit || r.Refit > v.Turn) continue;
            var (odds, way) = Approach(r); if (odds > .45) Idea((12 + (me.Prizes < Balance.MostPrizes ? 8 : 0) + (r.Claiming || me.Claiming ? 10 : 0)) * odds * aggression, new Order(OrderKind.Fleet) { World = me.Orbit, House = r.Seat, Choice = way });
        }
    }

    /// <summary>The stances for a duel. A House with good advisers prepares its champion for what the other one likes to do.</summary>
    string Fight(Person? other) => other == null || gentle || !rng.Chance(Balance.Prepares(level.Wit)) ? "" : string.Concat(Enumerable.Range(0, Duels.Rounds).Select(_ => rng.Chance(Balance.Prepared) ? Duels.Counter(Duels.Habit(other)) : rng.Pick(Duels.All.ToList())));
    /// <summary>The kind Houses spare a beaten enemy, the clever ones only somebody who is no danger, and the old enemies of Mars nobody.</summary>
    bool Spares(Person? other) => other != null && me.Id switch { HouseId.Telemanus or HouseId.Raa => true, HouseId.Lune or HouseId.Julii => other.Blade < 7, _ => false };
    Order Reply(Decision d)
    {
        var o = new Order(OrderKind.Answer) { Decision = d.Id, Choice = Choose(d) }; if (!Events.IsDuel(d.Key) || o.Choice != 0) return o;
        var other = Rival(d.FromHouse)?.Circle.Serving(Office.Heir); return o with { Stances = Fight(other), Mercy = d.Key == "duel" && Spares(other) };
    }

    /// <summary>Talent that waits is talent wasted. The lancer gets an office as soon as they are clearly better at it.</summary>
    void Lancer()
    {
        if (me.Lancer is not { } p) return;
        var (office, lead) = Enum.GetValues<Office>().Select(o => (o, Skill(p, o) - (me.Holder(o) is { } now ? Skill(now, o) : 0))).MaxBy(x => x.Item2);
        if (lead >= 2) Idea(12 + 8 * lead, new Order(OrderKind.Appoint) { Person = p.Id, Office = office }); else if (p.Loyalty < 34) Idea(30, new Order(OrderKind.Reward) { Person = p.Id });
    }

    // ---------------------------------------------------------------- bold ideas, only for a House that can find out whether they work

    /// <summary>What a House that looks ahead expects of its rivals this turn, province by province. Thin is how often the garrison marches off, and Guard what then stays there. Fall is how often an own province is stormed with success, and Power what comes against it.</summary>
    public sealed record Omens(double[] Thin, int[] Guard, double[] Fall, double[] Power);
    public Omens? Signs { get; init; }

    /// <summary>Attacks that rules of thumb pass over, and answers to what the rivals are about to do.</summary>
    void Bold()
    {
        foreach (var t in v.Regions)
        {
            if (t.Owner == v.Seat || Rival(t.Owner) is { Relation: not Relation.War } r && (r.Relation == Relation.Truce || WarAppetite(r) <= 0) || t.Troops == null && v.Borders(t.Id)) continue;
            Storm(t, (t.Troops ?? 6) + Expected(t), 1); if (Signs is { } s && s.Thin[t.Id] > .45) Storm(t, s.Guard[t.Id], .5 + s.Thin[t.Id]);
        }
        if (after == 0) return;
        if (Signs is { } o) foreach (var r in mine) if (o.Fall[r.Id] > .12)
        {
            // Walk in enough to hold it, or save the legions that would be lost with it.
            double price = (Worth(r) + (r.Id == v.Throne ? 60 : 20)) * o.Fall[r.Id]; int lack = (int)Math.Ceiling(o.Power[r.Id] * 1.1 / (1 + Balance.FortBonus * r.Forts) / (quality * home) - Balance.Militia) - (r.Troops ?? 0); if (lack < 1) lack = 1;
            var help = Near(r); int sum = 0; var plan = new List<Order>(); foreach (var c in help.Take(3)) { int n = Math.Min(c.Free, lack - sum); plan.Add(new(OrderKind.March) { From = c.From, Region = r.Id, Amount = n }); sum += n; if (sum >= lack) break; }
            if (sum > 0) Maybe(price * 2 * Math.Min(1, (sum + 1.0) / lack), [.. plan]); if (help.Count > 0 && r.Troops > 3) Maybe(price * .6, [new(OrderKind.March) { From = r.Id, Region = help[0].From, Amount = r.Troops.Value - 1 }]);
        }
        // Large orders of new legions where they threaten most, and whole hosts that go to another front.
        double each = Balance.PriceOf(me, new Order(OrderKind.Recruit) { Amount = 10 }).Credits / 10; int most = (int)Math.Min(Balance.MostRecruits, Math.Min(me.Credits / Math.Max(1, each), me.Helium / 3));
        if (most > 1) foreach (var r in mine.Where(r => gather[r.Id] > 0).OrderByDescending(r => gather[r.Id]).Take(3)) Maybe(50 + gather[r.Id], [new(OrderKind.Recruit) { Region = r.Id, Amount = most }]);
        foreach (var r in mine.Where(r => r.Troops > 5).OrderByDescending(r => r.Troops).Take(3)) foreach (int l in v.Links(r.Id).Where(l => v.IsMine(l) && gather[l] + threat[l] > 0 && (flies || !Lore.Crosses(l, r.Id))).OrderByDescending(l => gather[l] + threat[l]).Take(2))
        { int go = Math.Min(r.Troops!.Value - 1, Lore.Crosses(l, r.Id) ? Balance.MostFlying(me, r.Id, l) : 99); if (go > 2) Maybe(40 + gather[l] + threat[l], [new(OrderKind.March) { From = r.Id, Region = l, Amount = go }]); }
        if (flies && me.RainReady <= v.Turn) foreach (var w in v.Worlds) if (w != me.Orbit && Lore.Lane(me.Orbit, w)) { var (odds, way) = Balance.Guarding(v, w) is { } foe ? Approach(foe) : (1, Balance.Shell); if (odds > .3) Maybe(60 * odds, [new(OrderKind.Fleet) { World = w, Choice = way }]); }
    }

    /// <summary>All legions next door, with one left behind in each province.</summary>
    List<Column> Near(RegionView t) => [.. v.Links(t.Id).Where(l => v.IsMine(l) && (flies || !Lore.Crosses(l, t.Id))).Select(l => { bool far = Lore.Crosses(l, t.Id); int n = (v.Regions[l].Troops ?? 0) - 1; return new Column(l, far ? Math.Min(n, Balance.MostFlying(me, l, t.Id)) : v.IsMine(t.Id) ? n : Math.Min(n, (int)me.Helium), far); }).Where(c => c.Free > 0).OrderByDescending(c => c.Free).ThenBy(c => c.From)];

    /// <summary>The ways to take a province that is held by so many: with exactly the legions that it takes, or with everybody when that is still not enough, and from the sky, alone or together with a column.</summary>
    void Storm(RegionView t, int guard, double weight)
    {
        var rival = Rival(t.Owner); double worth = Worth(t) * weight * 2, walls = Balance.DefensePower(guard, t.Forts, rival is { } r ? rivalForce[r.Seat] * Balance.LastStand(r.Regions) * Balance.HomeGround(r.Id) : 1); double Sure(double legions) => Balance.WinChance(legions * quality, walls);
        Order[] war = rival is { Relation: Relation.Peace } ? [new(OrderKind.DeclareWar) { House = rival.Seat }] : []; var near = Near(t); int sum = 0, used = 0;
        foreach (var c in near.Take(4)) { sum += c.Free; used++; if (Sure(sum) >= .93) break; }
        if (used > 0 && Sure(sum) is > .12 and var odds)
        {
            int spare = 0; while (sum - spare > used && Sure(sum - spare - 1) >= .93) spare++;
            var plan = new List<Order>(war); for (int i = used - 1; i >= 0; i--) { int cut = Math.Min(spare, near[i].Free - 1); spare -= cut; plan.Add(new(OrderKind.March) { From = near[i].From, Region = t.Id, Amount = near[i].Free - cut }); } Maybe(worth * odds, [.. plan], t.Id);
        }
        var sky = Lore.Regions[t.Id].World; if (!flies || t.Troops == null || me.RainReady > v.Turn || me.Orbit != sky || sky == World.Luna && v.HomeFleet || me.LongMatch && me.Standing < Balance.BlessingStanding) return;
        double empty = Balance.PriceOf(me, new Order(OrderKind.IronRain) { Region = t.Id }).Helium, fuel = Balance.PriceOf(me, new Order(OrderKind.IronRain) { Region = t.Id, Amount = 100 }).Helium - empty;
        foreach (var from in mine.OrderByDescending(r => r.Troops).Take(2))
        {
            if (Lore.Crosses(from.Id, t.Id) && !Lore.Lane(Lore.Regions[from.Id].World, sky)) continue; int n = Math.Min((from.Troops ?? 0) - 1, (int)((me.Helium - empty) / (fuel / 100))), least = me.LongMatch ? Balance.GrandRain : 3; if (n < least) continue;
            var side = near.Find(c => c.From != from.Id && !c.Crosses); double alone = Sure(n * Balance.RainBonus), both = side == null ? 0 : Sure(n * Balance.RainBonus + side.Free);
            if (alone > .25) { while (n > least && Sure((n - 1) * Balance.RainBonus) >= .95) n--; Maybe(worth * alone * .8, [.. war, new(OrderKind.IronRain) { From = from.Id, Region = t.Id, Amount = n }], t.Id); }
            if (side != null && both > .25 && alone < .9) Maybe(worth * both * .7, [.. war, new(OrderKind.IronRain) { From = from.Id, Region = t.Id, Amount = n }, new(OrderKind.March) { From = side.From, Region = t.Id, Amount = side.Free }], t.Id);
        }
    }
}
