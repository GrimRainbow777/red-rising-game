namespace RedRising.Rules;

/// <summary>
/// What the House and its land will be like when the income is counted, if every planned order with a certain result is carried out.
/// The credits and influence of this House are only what answers bring in.
/// </summary>
/// <param name="Most">
/// The highest loyalty that each Color can have at that moment. The orders of a turn are carried out in random order, and loyalty ends at 0 and at 100, so near those ends it matters which one comes first:
/// what is given to people who are content already is lost, and what they are hurt by afterwards is not. A crackdown in a province without informants hurts more or less, too. The House here has the lowest value. Nearly always both are the same.
/// </param>
/// <param name="Docks">The rule for the docks of Phobos. A new one already counts at the end of this turn.</param>
public sealed record Outlook(House Me, List<(int Id, int Mines, int Markets, int Troops)> Land, double[] Most, DockRule Docks)
{
    /// <summary>A copy of a House, with everything its income and its troops depend on, for asking "what if".</summary>
    public static House Copy(House h) => new()
    {
        Seat = h.Seat, Id = h.Id, Realm = h.Realm, Standing = h.Standing, Quota = h.Quota, Claiming = h.Claiming, Moods = [.. h.Moods.Select(m => m.Copy())], Circle = [.. h.Circle.Select(p => p.Copy())], Lancer = h.Lancer?.Copy(), Reforms = [.. h.Reforms], Worlds = h.Worlds, Idle = h.Idle,
        Orbit = h.Orbit, Prizes = h.Prizes, DocksShut = h.DocksShut, Rest = h.Rest, PaysToll = h.PaysToll, TollFrom = h.TollFrom, SellsAlone = h.SellsAlone, LongMatch = h.LongMatch, Relations = [.. h.Relations], Obsidians = h.Obsidians, Freed = h.Freed, Bombed = h.Bombed, Cruel = new(h.Cruel), Screens = h.Screens, ScreensUntil = h.ScreensUntil,
    };
    public static Outlook Of(PlayerView v, IReadOnlyList<Order> orders)
    {
        var h = Copy(v.Me); var land = v.Mine.ToDictionary(r => r.Id, r => (r.Id, r.Mines, r.Markets, Troops: r.Troops ?? 0));
        // Answers come first, then the declarations of war, then everything else in random order, and the war band when the battles are over. For the random part, gains and losses are added up apart.
        double spare = 0; static int Part(Order o) => o.Kind switch { OrderKind.Answer => 0, OrderKind.DeclareWar => 1, OrderKind.Recruit => 3, _ => 2 }; foreach (var o in orders.Where(o => Part(o) < 2).OrderBy(Part)) Do(o);
        var start = h.Moods.Select(m => m.Loyalty).ToArray(); var up = new double[start.Length]; var down = new double[start.Length];
        foreach (var o in orders.Where(o => Part(o) == 2)) { foreach (var m in h.Moods) m.Loyalty = 50; Do(o); for (int i = 0; i < up.Length; i++) { double by = h.Moods[i].Loyalty - 50; if (by > 0) up[i] += by; else down[i] -= by; } }
        var top = new double[start.Length]; for (int i = 0; i < top.Length; i++) { h.Moods[i].Loyalty = Math.Max(0, Math.Min(100, start[i] + up[i]) - down[i]); top[i] = Math.Min(100, Math.Max(0, start[i] - down[i] + (i == (int)Color.Red ? spare : 0)) + up[i]) - h.Moods[i].Loyalty; }
        foreach (var o in orders.Where(o => Part(o) == 3)) Do(o); return new(h, [.. land.Values], [.. h.Moods.Select((m, i) => Math.Min(100, m.Loyalty + top[i]))], orders.FirstOrDefault(o => o.Kind == OrderKind.Docks) is { } rule ? (DockRule)rule.Choice : v.DockRule);
        void Do(Order o) { switch (o.Kind)
        {
            case OrderKind.Favor: { var m = h.Mood(o.Color); m.AddLoyalty(Balance.FavorGain(m)); m.Spoiled += Balance.Spoiling; h.Mood(Balance.Resents(o.Color)).AddLoyalty(-Balance.Resentment); break; }
            case OrderKind.Intimidate: h.Mood(o.Color).AddFear(Balance.ThreatFear); h.Mood(o.Color).AddLoyalty(-Balance.ThreatHurt); break;
            case OrderKind.Appoint when h.Lancer?.Id == o.Person: { var (up, down) = (h.Lancer!, h.Holder(o.Office)); if (down != null) h.Circle.Remove(down); up.Office = o.Office; h.Circle.Add(up); h.Lancer = down; break; }
            case OrderKind.Appoint when h.Circle.Find(p => p.Id == o.Person) is { } p: if (h.Circle.Find(x => x.Office == o.Office) is { } old) old.Office = p.Office; p.Office = o.Office; break;
            case OrderKind.SetQuota: h.Quota = o.Quota; break;
            case OrderKind.SendHome when o.Choice == Balance.GuestDead: h.Standing = Math.Max(0, h.Standing - Balance.Shame(h.Id, Balance.MurderShame)); h.Mood(Color.Gold).AddLoyalty(-Balance.MurderGold); h.Mood(Color.Gold).AddFear(Balance.MurderFear); foreach (var x in v.Guests.Where(g => g.Who.Id == o.Person)) h.Relations[x.From.Seat] = Relation.War; break;
            case OrderKind.SendHome: if (v.Guests.Any(g => g.Who.Id == o.Person && g.From.Relation != Relation.Truce)) { h.Standing = Math.Min(100, h.Standing + Balance.GuestFame); h.Mood(Color.Gold).AddLoyalty(Balance.GuestGold); } break;
            case OrderKind.Truth when v.IsMine(o.Region): h.Mood(Color.Gold).AddLoyalty(-Balance.TruthOwnGold); h.Mood(Color.Red).AddLoyalty(Balance.TruthRed); break;
            case OrderKind.DeclareWar when o.Choice == Balance.BreakTruce: { bool guest = v.Rival(o.House) is { } r && Checker.Pledged(v, r); h.Relations[o.House] = Relation.War; h.Standing = Math.Max(0, h.Standing - Balance.Shame(h.Id, Balance.BreakShame(h.Id, guest))); h.Mood(Color.Gold).AddLoyalty(-Balance.BreakGold(guest)); break; }
            case OrderKind.DeclareWar: h.Relations[o.House] = Relation.War; if (!v.Me.Entitled(o.House)) { h.Standing = Math.Max(0, h.Standing - Balance.Shame(h.Id, Balance.WarShame)); h.Mood(Color.Gold).AddLoyalty(-Balance.WarGold); } break;
            case OrderKind.Relief: h.Idle &= ~(1UL << o.Region); h.Mood(Color.Red).AddLoyalty(Balance.ReliefLoyalty); break;
            case OrderKind.Crackdown: h.Idle &= ~(1UL << o.Region); h.Mood(Color.Red).AddFear(Balance.CrackdownFear); h.Mood(Color.Red).AddLoyalty(-(v.Regions[o.Region].Rising >= Balance.CrackdownFrom ? Balance.CrackdownHurt : Balance.BackfireHurt)); if (v.Regions[o.Region].Rising == null) spare += Balance.BackfireHurt - Balance.CrackdownHurt; break; // without informants nobody knows which of the two
            case OrderKind.Answer when v.Me.Decisions.Find(d => d.Id == o.Decision) is { } d: Answered(h, d, o.Choice); break;
            case OrderKind.Triumph: h.Mood(Color.Red).AddLoyalty(o.Choice == Balance.WithChains ? -Balance.ChainsRed : Balance.BreadRed); break; // the rest is not certain
            case OrderKind.Docks when o.Choice == (int)DockRule.Closed: h.Mood(Color.Silver).AddLoyalty(-Balance.ClosedSilver); break; // what the new rule costs every turn stands in Drift
            case OrderKind.Screens when o.Key == Balance.Bend: h.Mood(Color.Copper).AddLoyalty(-Balance.BendCopper); break;
            case OrderKind.Screens: h.Screens = o.Key; if (o.Key == Balance.Black) foreach (var m in h.Moods) m.AddLoyalty(-Balance.BlackHurt); else h.Mood(Color.Gold).AddLoyalty(-Balance.BoughtGold); break;
            case OrderKind.Reform: h.Reforms.Add(o.Key); foreach (var (c, l) in Lore.Reform(o.Key).Effects) h.Mood(c).AddLoyalty(l); break;
            case OrderKind.Cruelty: h.Cruel[o.Region] = o.Key; if (Balance.CrueltyOf(o.Key)?.Relief > 0) h.Idle &= ~(1UL << o.Region); break;
            case OrderKind.Recruit when o.Key == "obsidians": h.Mood(Color.Red).AddFear(Balance.BandFear); h.Mood(Color.Gray).AddLoyalty(-Balance.BandGray); break; // the band itself fights from the next turn on
            case OrderKind.Recruit when o.Key == "": { var r = land[o.Region]; land[o.Region] = r with { Troops = r.Troops + o.Amount }; break; }
            case OrderKind.Build: { var r = land[o.Region]; land[o.Region] = o.Works switch { Works.Mines => r with { Mines = r.Mines + 1 }, Works.Markets => r with { Markets = r.Markets + 1 }, _ => r }; break; }
        } }
    }
    static void Answered(House h, Decision d, int choice)
    {
        if (Events.IsDuel(d.Key) && choice > 0) h.Standing = Math.Max(0, h.Standing - Balance.Shame(h.Id, Balance.RefusalShame(h.Id)));
        if (d.Key is "truce" or "guest" && choice == 0) h.Relations[d.FromHouse] = Relation.Truce;
        foreach (var e in Events.Changes(Events.Of(d.Key).Options[choice], h))
            if (e.Who is { } c) { if (e.Name.EndsWith("fear")) h.Mood(c).AddFear(e.By); else h.Mood(c).AddLoyalty(e.By); }
            else if (e.Name == "credits") h.Credits += e.By; else if (e.Name == "helium-3") h.Helium += e.By; else if (e.Name == "influence") h.Influence += e.By; else if (e.Name == "standing") h.Standing = Math.Clamp(h.Standing + e.By, 0, 100);
    }
    /// <summary>The mood in which a Color will begin the next turn, if nothing unforeseen happens. From is its loyalty before that, when it is not the one of the House: see Most.</summary>
    public static Mood Next(PlayerView v, House then, DockRule docks, Color c, double? from = null)
    {
        var m = then.Mood(c).Copy(); if (from is { } x) m.Loyalty = x; foreach (var (fear, by, _) in Drift(v, then, docks, c, from).ToList()) if (fear) m.AddFear(by); else m.AddLoyalty(by); return m;
    }
    static readonly House Plain = new();
    /// <summary>What the screens and the docks cost every turn. The rules take it before they count the income, and everything else in Drift after it.</summary>
    static IEnumerable<(double By, string Why)> Mornings(PlayerView v, House h, DockRule docks, Color c)
    {
        if (h.Screens == Balance.Black) yield return (Balance.CrownMood(h, DockRule.Open, false, c, v.Pace), "Black screens");
        if (c == Color.Silver && v.IsMine(Lore.Phobos) && docks != DockRule.Open) yield return (Balance.CrownMood(Plain, docks, true, c, v.Pace), docks == DockRule.Toll ? "The toll at Phobos" : "The closed docks of Phobos");
    }
    /// <summary>The House in the very moment when the income is counted: a Color on the edge of slowing down may have crossed it by then. For the best case the highest loyalty is given, see Most.</summary>
    public static House Paying(PlayerView v, House then, DockRule docks, double[]? most = null)
    {
        var h = Copy(then); foreach (var c in Enum.GetValues<Color>()) { var m = h.Mood(c); if (most != null) m.Loyalty = most[(int)c]; foreach (var (by, _) in Mornings(v, then, docks, c)) m.AddLoyalty(by); } return h;
    }
    /// <summary>What the end of this turn brings with the orders given so far: income, trade, answers and the drift of your name. Battles, news and whatever the rivals do come on top of it.</summary>
    public (double Credits, double Helium, double Influence, double Standing) Coming(PlayerView v, IReadOnlyList<Order> orders)
    {
        var next = Balance.IncomeOf(Paying(v, Me, Docks), Land, v.Pace); double Traded(OrderKind k, double each) => orders.Where(o => o.Kind == k).Sum(o => o.Amount * each);
        return (next.Credits - next.Upkeep + Traded(OrderKind.Sell, Balance.SellPrice(v.Me)) + Me.Credits, next.Helium + Traded(OrderKind.Buy, 1) + Me.Helium, next.Influence + Me.Influence, Me.Standing - v.Me.Standing + Balance.StandingDrift(Me, v.IsMine(v.Throne), v.Pace));
    }
    /// <summary>What moves the mood of a Color at the end of every turn.</summary>
    public static IEnumerable<(bool Fear, double By, string Why)> Drift(PlayerView v, House h, DockRule docks, Color c, double? from = null)
    {
        // In the order in which the rules count them, because at 0 and at 100 that makes a difference.
        var m = h.Mood(c).Copy(); if (from is { } x) m.Loyalty = x; foreach (var (by, why) in Mornings(v, h, docks, c)) { m.AddLoyalty(by); yield return (false, by, why); }
        double old = Balance.LoyaltyDrift(h, m, v.Pace); if (old != 0) yield return (false, old, old < 0 ? "Old favors are forgotten" : "Old anger cools");
        if (c == Color.Red) yield return (false, Balance.QuotaMood(h.Quota, v.Pace), $"{h.Quota} mine quota");
        if (Balance.TiresOfWar(c) && h.Relations.Contains(Relation.War)) yield return (false, -Balance.WarWeariness(v.Pace), "War wears them down");
        if (m.Fear > 0) yield return (true, -Math.Min(m.Fear, Balance.FearFade(v.Pace)), "Fear fades");
    }
}
