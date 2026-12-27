namespace RedRising.Rules;

/// <summary>A computer House. It sees only its own PlayerView, exactly like a human player.</summary>
public static class Ai
{
    public static List<Order> Decide(PlayerView v, ulong seed)
    {
        var orders = new List<Order>();
        if (v.Over || !v.Me.Alive) return orders;
        var rng = new Rng(seed ^ (ulong)(v.Turn * 7919 + v.Seat * 104729));
        var me = v.Me;
        bool Try(Order o) { if (Checker.Problem(v, orders, o) != null) return false; orders.Add(o); return true; }
        double aggression = me.Id switch { HouseId.Bellona => 1.2, HouseId.Julii => .85, HouseId.Lune => .95, HouseId.Raa => .95, _ => 1.05 };

        foreach (var d in me.Decisions) Try(Answer(v, d, rng));

        var red = me.Mood(Color.Red);
        var quota = red.Loyalty < 45 ? Quota.Merciful : red.Loyalty > 62 && me.Helium < 30 ? Quota.Brutal : Quota.Standard;
        if (quota != me.Quota) Try(new Order(OrderKind.SetQuota) { Quota = quota });

        if (me.Helium > 30) Try(new Order(OrderKind.Sell) { Amount = (int)Math.Min(Checker.MaxSale, me.Helium - 25) });
        if (Checker.ClaimProblem(v) == null) Try(new Order(OrderKind.PressClaim));

        // Everything else is scored, then taken from the top until commands or money run out.
        var ideas = new List<(double Score, Order Order)>();
        void Idea(double score, Order o) { if (score > 0) ideas.Add((score * rng.Range(.85, 1.15), o)); }

        foreach (var c in Enum.GetValues<Color>())
        {
            var m = me.Mood(c); double weight = c is Color.Red or Color.Silver or Color.Gray ? 1.2 : 1;
            double lack = 68 - m.Hold;
            if (lack > 0)
            {
                Idea((22 + lack * 2) * weight, new Order(OrderKind.Favor) { Color = c });
                if (lack > 10) Idea((10 + lack * 2) * weight * (c == Color.Red ? .7 : 1) * (me.Credits < 12 ? 1.6 : .8), new Order(OrderKind.Intimidate) { Color = c });
            }
            else if (c == Color.Red && m.Loyalty < 58) Idea(30, new Order(OrderKind.Favor) { Color = c });
        }

        foreach (var r in v.Mine)
        {
            var info = Lore.Regions[r.Id];
            if (r.Rising is double rise)
            {
                if (rise > 45) Idea(rise * 1.3, new Order(OrderKind.Crackdown) { Region = r.Id });
                if (rise > 25) Idea(rise * .9, new Order(OrderKind.Relief) { Region = r.Id });
            }
            else if (v.Turn > v.Turns / 6) Idea(26 + info.Helium * 2 + (v.RisingPublic ? 14 : 0), new Order(OrderKind.Informants) { Region = r.Id });
            if (me.Credits > 35 && me.Helium > 10) Idea(40 - 6 * (r.Mines + r.Markets), new Order(OrderKind.Build) { Region = r.Id, Works = me.Helium < 25 ? Works.Mines : Works.Markets });

            bool front = v.Links(r.Id).Any(l => v.Regions[l].Owner is Region.Rebels || v.Rival(v.Regions[l].Owner) is { Relation: Relation.War });
            int troops = r.Troops ?? 0, want = (front ? 7 : 3) + (r.Id == v.Throne ? 3 : 0) + (r.Rising > 50 ? 3 : 0);
            int buy = (int)Math.Min(5, Math.Min(me.Credits / 9.0, me.Helium / 3.0));
            if (troops < want + 4 && buy > 0) Idea((front ? 50 : 27) + (want - troops) * 5, new Order(OrderKind.Recruit) { Region = r.Id, Amount = buy });
            if (!front && troops > 3)
                foreach (int l in v.Links(r.Id).Where(v.IsMine))
                    if (v.Links(l).Any(x => !v.IsMine(x))) Idea(12 + troops * 2 - (v.Regions[l].Troops ?? 0), new Order(OrderKind.March) { From = r.Id, Region = l, Amount = troops - 2 });
        }

        int held = v.Mine.Count();
        foreach (var t in v.Regions.Where(t => t.Owner != v.Seat))
        {
            var info = Lore.Regions[t.Id];
            double worth = 34 + info.Credits + info.Helium * 1.5 + info.Influence * 3 + (t.Id == v.Throne ? 32 : 0) + (held >= v.ClaimRegions - 2 ? 15 : 0);
            var rival = v.Rival(t.Owner);
            if (rival is { Claiming: true }) worth += t.Id == v.Throne ? 90 : 60;
            if (t.Owner == Region.Minor) Idea(worth * .85 + t.Favor * .3, new Order(OrderKind.Court) { Region = t.Id });
            if (t.Owner == Region.Rebels) Idea(worth, new Order(OrderKind.Parley) { Region = t.Id });
            if (rival != null && rival.Relation != Relation.War) continue;
            foreach (int f in v.Links(t.Id).Where(v.IsMine))
            {
                int send = (v.Regions[f].Troops ?? 0) - 2; if (send < 2) continue;
                var o = new Order(OrderKind.March) { From = f, Region = t.Id, Amount = send };
                double odds = Balance.Forecast(v, o) ?? 0;
                if (odds > .62) Idea(worth * odds * aggression * 1.15, o);
            }
            var best = v.Mine.MaxBy(r => r.Troops);
            if (best is { Troops: > 5 } && (t.Id == v.Throne || rival != null))
            {
                var o = new Order(OrderKind.IronRain) { From = best.Id, Region = t.Id, Amount = best.Troops.Value - 2 };
                double odds = Balance.Forecast(v, o) ?? 0;
                if (odds > .7) Idea(worth * odds * aggression, o);
            }
        }

        foreach (var p in me.Circle)
        {
            if (p.Loyalty < 42) Idea(75 - p.Loyalty, new Order(OrderKind.Reward) { Person = p.Id });
            var holder = me.Holder(p.Wants);
            if (p.Office != p.Wants && p.Loyalty < 45 && holder != null && holder.Wants != p.Wants) Idea(40, new Order(OrderKind.Appoint) { Person = p.Id, Office = p.Wants });
        }

        foreach (var ref_ in Lore.Reforms.Where(r => !me.Has(r.Key)))
        {
            double s = 14 + me.Influence * .25; if (held >= v.ClaimRegions - 1 && me.Influence < 65) s -= 40; // save up for the claim
            foreach (var (c, l) in ref_.Effects) s += l * (me.Mood(c).Hold < 66 || c == Color.Red ? 1.2 : .3);
            if (me.Mood(Color.Gold).Loyalty < 50 && ref_.Key == "sky") s -= 40;
            Idea(s, new Order(OrderKind.Reform) { Key = ref_.Key });
        }

        foreach (var r in v.Rivals.Where(r => r.Alive))
        {
            double mine = v.Mine.Sum(x => x.Troops ?? 0), hisProvinces = r.Regions;
            bool neighbor = v.Regions.Any(x => x.Owner == r.Seat && v.Borders(x.Id));
            bool noneLeft = v.Regions.All(x => x.Owner != Region.Minor || !v.Borders(x.Id));
            if (r.Relation == Relation.Peace)
            {
                bool ready = mine > hisProvinces * 4.2 / aggression && neighbor;
                if (r.Claiming || (ready && (r.HasCause || noneLeft || held + r.Regions > 8))) Try(new Order(OrderKind.DeclareWar) { House = r.Seat });
            }
            else if (r.Relation == Relation.War && !r.Claiming && mine < hisProvinces * 2.4 && rng.Chance(.4)) Try(new Order(OrderKind.OfferTruce) { House = r.Seat });
            int myBlade = (me.Holder(Office.Heir)?.Blade ?? 0) + (me.Id == HouseId.Bellona ? 1 : 0), hisBlade = r.Circle.FirstOrDefault(p => p.Office == Office.Heir)?.Blade ?? 5;
            if (myBlade > hisBlade + 1) Idea(20 + 7 * (myBlade - hisBlade), new Order(OrderKind.Duel) { House = r.Seat });
            if (r.Circle.Count > 0 && me.Influence > 35) Idea((me.Holder(Office.Spymaster)?.Cunning ?? 0) * 6 + (r.Claiming ? 20 : 0), new Order(OrderKind.Suborn) { House = r.Seat, Person = rng.Pick(r.Circle).Id });
        }

        foreach (var (_, o) in ideas.OrderByDescending(i => i.Score))
        {
            if (Checker.Left(v, orders).Command <= 0) break;
            Try(o);
        }
        return orders;
    }

    static Order Answer(PlayerView v, Decision d, Rng rng)
    {
        int options = Events.Of(d.Key).Options.Length, choice = rng.Chance(.65) ? 0 : rng.Int(options);
        if (d.Key == "duel")
        {
            int mine = v.Me.Holder(Office.Heir)?.Blade ?? 0, his = v.Rival(d.FromHouse)?.Circle.FirstOrDefault(p => p.Office == Office.Heir)?.Blade ?? 5;
            choice = mine >= his - 3 || v.Me.Id == HouseId.Bellona ? 0 : 1;
        }
        else if (d.Key == "truce")
        {
            double mine = v.Mine.Sum(r => r.Troops ?? 0); var r = v.Rival(d.FromHouse);
            choice = r is { Claiming: false } && mine < r.Regions * 4 ? 0 : 1;
        }
        return new Order(OrderKind.Answer) { Decision = d.Id, Choice = choice };
    }
}
