using RedRising.Rules;

/// <summary>How well a pretended person plays.</summary>
enum Player { Random, Beginner, Careful, Expert, Best, Seer }

/// <summary>People as the simulations imagine them. Like the computer Houses, they see nothing but their own view.</summary>
static class Players
{
    /// <summary>
    /// Random gives any allowed orders. A beginner reads the screen and follows the obvious hints, one province at a time, and does not think ahead.
    /// Careful and Expert play like the Fair and the Harsh computer Houses of version 0.8, Best like the best quick planner, and Seer looks ahead a little. None of them gets any extra income.
    /// They have their own settings here, so that they stay the same measure when the levels change.
    /// </summary>
    public static List<Order> Decide(Player p, PlayerView v, ulong seed) => p switch
    {
        Player.Random => Any(v, new Rng(seed ^ (ulong)(v.Turn * 6007 + v.Seat * 911))),
        Player.Beginner => Beginner(v, new Rng(seed ^ (ulong)(v.Turn * 6007 + v.Seat * 911))),
        Player.Seer => Foresight.Decide(v, seed, seer),
        _ => Ai.Decide(v, seed, p == Player.Careful ? careful : expert, p == Player.Best ? Leaning.Keen : Leaning.Plain),
    };
    static readonly Level careful = new(Difficulty.Fair, "", "", "", null, Leaning.Plain, Wit.Sound) { Noise = .6, Together = 1.3 }, expert = new(Difficulty.Harsh, "", "", "", null, Leaning.Plain); static readonly Depth seer = new(60);

    /// <summary>One random order that could be meant seriously. It may still be refused.</summary>
    static Order Guess(PlayerView v, Rng rng)
    {
        var mine = v.Mine.Select(r => r.Id).ToList(); int at = rng.Pick(mine), next = rng.Pick(v.Links(at)), troops = v.Regions[at].Troops ?? 0; var rival = rng.Pick(v.Rivals.ToList());
        return rng.Pick(Enum.GetValues<OrderKind>()) switch
        {
            OrderKind.Recruit => new(OrderKind.Recruit) { Region = at, Amount = 1 + rng.Int(Balance.MostRecruits) },
            OrderKind.March => new(OrderKind.March) { From = at, Region = next, Amount = 1 + rng.Int(Math.Max(1, troops)) },
            OrderKind.IronRain => new(OrderKind.IronRain) { From = at, Region = rng.Int(v.Regions.Count), Amount = 1 + rng.Int(Math.Max(1, troops)) },
            OrderKind.Court or OrderKind.Parley => new(v.Regions[next].Owner == Region.Rebels ? OrderKind.Parley : OrderKind.Court) { Region = next },
            OrderKind.Appoint => new(OrderKind.Appoint) { Person = rng.Pick(v.Me.Everyone.ToList()).Id, Office = (Office)rng.Int(3) },
            OrderKind.Reward => new(OrderKind.Reward) { Person = rng.Pick(v.Me.Everyone.ToList()).Id },
            OrderKind.Suborn when rival.Circle.Count > 0 => new(OrderKind.Suborn) { House = rival.Seat, Person = rng.Pick(rival.Circle.ToList()).Id },
            OrderKind.Reform => new(OrderKind.Reform) { Key = rng.Pick(Lore.Reforms).Key },
            OrderKind.Sell => new(OrderKind.Sell) { Amount = 1 + rng.Int(20) },
            OrderKind.Buy => new(OrderKind.Buy) { Amount = 1 + rng.Int(20) },
            OrderKind.Cruelty => new(OrderKind.Cruelty) { Region = at, Key = rng.Pick(Balance.Cruelties).Key },
            OrderKind.Hostage => new(OrderKind.Hostage) { House = rival.Seat, Person = rng.Pick(v.Me.Circle).Id },
            OrderKind.SendHome when v.Guests.FirstOrDefault().Who is { } guest => new(OrderKind.SendHome) { Person = guest.Id, Choice = rng.Int(2) },
            OrderKind.Truth => new(OrderKind.Truth) { Region = Lore.SouthernIce },
            OrderKind.Fleet when rng.Chance(.5) && v.Rivals.FirstOrDefault(r => r.Alive && r.Orbit == v.Me.Orbit) is { } near => new(OrderKind.Fleet) { World = v.Me.Orbit, House = near.Seat, Choice = rng.Int(3) },
            OrderKind.Fleet => new(OrderKind.Fleet) { World = rng.Pick(v.Worlds.ToList()), Choice = rng.Int(3) },
            OrderKind.Duel => new(OrderKind.Duel) { House = rival.Seat, Choice = rng.Int(2), Stances = rng.Chance(.5) ? "" : string.Concat(Enumerable.Range(0, Duels.Rounds).Select(_ => Duels.All[rng.Int(3)])), Mercy = rng.Chance(.5) },
            var kind => new(kind) { Region = at, Color = (Color)rng.Int(6), Quota = (Quota)rng.Int(3), Works = (Works)rng.Int(3), House = rival.Seat, Choice = rng.Int(2) },
        };
    }

    static List<Order> Any(PlayerView v, Rng rng)
    {
        var list = new List<Order>(); if (v.Over || !v.Me.Alive) return list;
        foreach (var d in v.Me.Decisions) Give(v, list, new(OrderKind.Answer) { Decision = d.Id, Choice = rng.Int(Events.Of(d.Key).Options.Length) });
        for (int i = 0; i < 60 && Checker.Left(v, list).Command > 0; i++) Give(v, list, Guess(v, rng));
        return list;
    }
    static bool Give(PlayerView v, List<Order> list, Order o) { if (Checker.Problem(v, list, o) != null) return false; list.Add(o); return true; }

    static List<Order> Beginner(PlayerView v, Rng rng)
    {
        var list = new List<Order>(); if (v.Over || !v.Me.Alive) return list; var me = v.Me; bool Do(Order o) => Give(v, list, o);
        foreach (var d in me.Decisions) for (int i = 0; i < 6 && !Do(new(OrderKind.Answer) { Decision = d.Id, Choice = rng.Int(Events.Of(d.Key).Options.Length) }); i++) ;
        Do(new(OrderKind.PressClaim));
        foreach (var r in v.Rivals) if (r.Claiming) Do(new(OrderKind.DeclareWar) { House = r.Seat });
        if (me.Helium > 60) Do(new(OrderKind.Sell) { Amount = (int)me.Helium - 40 });
        // A button that says "not enough helium-3" leads everybody to the place where it is sold.
        if (me.Helium < 12 && me.Credits > 40) Do(new(OrderKind.Buy) { Amount = 12 });
        foreach (var r in v.Mine) if (me.Strikes(r.Id)) Do(new(OrderKind.Relief) { Region = r.Id });
        // What the screen shows in red or yellow comes first, but never more than half of the commands.
        int most = Math.Max(1, Balance.Commands(v) / 2);
        foreach (var c in Enum.GetValues<Color>().Where(c => me.Mood(c).Obedience != Obedience.Willing).OrderBy(c => me.Mood(c).Hold)) if (list.Count(o => o.Kind == OrderKind.Favor) < most) Do(new(OrderKind.Favor) { Color = c });
        foreach (var r in v.Mine.Where(r => r.Rising >= 50).OrderByDescending(r => r.Rising).Take(2)) Do(new(rng.Chance(.5) ? OrderKind.Crackdown : OrderKind.Relief) { Region = r.Id });
        foreach (var p in me.Circle) if (p.Loyalty < 30) Do(new(OrderKind.Reward) { Person = p.Id });
        for (int tries = 0; tries < 12 && Checker.Left(v, list).Command > 0; tries++)
            switch (rng.Int(10))
            {
                case 0 or 1 or 2: Attack(); break;
                case 3 or 4: if (v.Regions.Where(r => r.Owner == Region.Minor && v.Borders(r.Id)).MaxBy(r => r.Favor + rng.Unit()) is { } court) Do(new(OrderKind.Court) { Region = court.Id }); break;
                case 5 or 6: var weak = v.Mine.OrderByDescending(r => v.Links(r.Id).Count(l => !v.IsMine(l)) + rng.Unit() * 2).First().Id; for (int n = Balance.MostRecruits; n > 0; n--) if (Do(new(OrderKind.Recruit) { Region = weak, Amount = n })) break; break;
                case 7: Do(new(OrderKind.Build) { Region = rng.Pick(v.Mine.ToList()).Id, Works = (Works)rng.Int(3) }); break;
                case 8: Do(new(OrderKind.Reform) { Key = rng.Pick(Lore.Reforms).Key }); break;
                default: if (v.Turn > 5) Do(new(OrderKind.Informants) { Region = rng.Pick(v.Mine.ToList()).Id }); break;
            }
        return list;

        // The best odds that one neighbor offers, and a second column when the first is not sure.
        void Attack()
        {
            Order? best = null; double top = .65;
            foreach (var t in v.Regions)
            {
                if (t.Owner == v.Seat || !v.Borders(t.Id) || list.Any(o => o.Region == t.Id && o.Kind == OrderKind.March)) continue;
                var rival = v.Rival(t.Owner); if (rival is { Relation: Relation.Truce } || rival is { Relation: Relation.Peace } && !rng.Chance(.1)) continue;
                foreach (int f in v.Links(t.Id)) if (v.IsMine(f) && Checker.Free(v, list, f) - 1 is > 0 and var n)
                {
                    var o = new Order(OrderKind.March) { From = f, Region = t.Id, Amount = n }; double chance = (Balance.Forecast(v, o, list, me) ?? 0) + rng.Range(-.05, .05) + (t.Id == v.Throne ? .15 : 0);
                    if (chance > top) (top, best) = (chance, o);
                }
            }
            if (best == null) return;
            if (v.Rival(v.Regions[best.Region].Owner) is { Relation: Relation.Peace } r) Do(new(OrderKind.DeclareWar) { House = r.Seat });
            Do(best);
        }
    }
}
