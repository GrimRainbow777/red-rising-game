namespace RedRising.Rules;

/// <summary>
/// Runs a match. Every player hands in a list of orders, then the whole turn resolves at once.
/// The same orders on the same state always give the same result.
/// </summary>
public sealed class Engine
{
    public GameState S { get; }
    readonly Rng rng;
    readonly double pace;

    public Engine(GameState state) { S = state; rng = new Rng(state.RngState); pace = Balance.Pace(state.Config); }

    // ---------------------------------------------------------------- setup

    public static Engine NewMatch(MatchConfig c)
    {
        if (c.Seats.Count < 2 || c.Seats.Count > Lore.MaxHouses(c.Map)) throw new ArgumentException($"This map takes 2 to {Lore.MaxHouses(c.Map)} Houses.");
        if (c.Seats.Select(x => x.House).Distinct().Count() != c.Seats.Count) throw new ArgumentException("Each House can only be played once.");
        var s = new GameState { Config = c, RngState = c.Seed };
        var e = new Engine(s);
        int n = c.Seats.Count;
        int count = Lore.Count(c.Map);
        foreach (var info in Lore.Regions.Take(count))
            s.Regions.Add(new Region
            {
                Id = info.Id, Owner = Region.Minor, Forts = info.Forts, Troops = info.Guard + e.rng.Int(2),
                Rising = e.rng.Range(2, 12) + info.Helium, Favor = new double[n],
            });
        var names = Lore.FirstNames.ToList(); e.rng.Shuffle(names);
        var places = Lore.Starts(c.Map).ToList();
        // On Mars alone, two Houses always begin far apart. Otherwise places are dealt at random, so no House owns the better corner.
        if (c.Map == MapSize.Mars) places = places.Take(n).ToList();
        e.rng.Shuffle(places);
        var starts = new int[n][];
        for (int i = 0; i < n; i++) if (c.HomeStarts && Lore.Home(c.Seats[i].House, c.Map) is { } home) starts[i] = home;
        for (int i = 0; i < n; i++) starts[i] ??= places.First(p => !starts.Any(t => t != null && t.Intersect(p).Any()));
        for (int seat = 0; seat < n; seat++)
        {
            var h = new House
            {
                Seat = seat, Id = c.Seats[seat].House, Human = c.Seats[seat].Human, Credits = 55, Helium = 25, Influence = 25,
                Standing = c.Seats[seat].House switch { HouseId.Lune => 48, HouseId.Raa => 32, _ => 40 },
                Moods = [new() { Loyalty = 60, Fear = 10 }, new() { Loyalty = 55, Fear = 15 }, new() { Loyalty = 55, Fear = 20 }, new() { Loyalty = 50, Fear = 25 }, new() { Loyalty = 55, Fear = 25 }, new() { Loyalty = 32, Fear = 55 }],
                Relations = new Relation[n], TruceEnds = new int[n], Cause = new bool[n], Watched = new int[count],
            };
            s.Houses.Add(h);
            foreach (var o in Enum.GetValues<Office>()) h.Circle.Add(e.NewPerson(names[(seat * 3 + (int)o) % names.Count], h.Id, o));
            foreach (int r in starts[seat]) { s.Regions[r].Owner = seat; s.Regions[r].Troops = 5; }
            e.Tell(h, NewsKind.Politics, c.Map == MapSize.Mars
                ? "The ArchGovernor of Mars is dead and Agea has no master. Whoever takes this planet can take the Sovereign's seat."
                : "The Sovereign is dead and no heir is accepted. Whoever takes the Citadel on Luna, and holds enough worlds to defend it, will rule the Society.");
        }
        s.RngState = e.rng.State;
        return e;
    }

    Person NewPerson(string first, HouseId house, Office office)
    {
        int Stat(bool main) => Math.Clamp((main ? 5 : 3) + rng.Int(4), 1, 10);
        return new Person
        {
            Id = S.NextId++, Name = $"{first} au {Lore.Of(house).Name}", Office = office, Wants = rng.Chance(.5) ? Office.Heir : (Office)rng.Int(3),
            Trait = (Trait)rng.Int(5), Command = Stat(office == Office.Praetor), Cunning = Stat(office == Office.Spymaster), Blade = Stat(office == Office.Heir),
            Loyalty = rng.Int(16) + 50 + (house == HouseId.Telemanus ? 12 : 0),
        };
    }
    string FreshName()
    {
        var used = S.Houses.SelectMany(h => h.Circle).Select(p => p.Name.Split(' ')[0]).ToHashSet();
        return rng.Pick(Lore.FirstNames.Where(f => !used.Contains(f)).ToList());
    }

    // ---------------------------------------------------------------- helpers

    public PlayerView View(int seat) => PlayerView.For(S, seat);
    static string NameOf(House h) => "House " + Lore.Of(h.Id).Name;
    static string Place(int r) => Lore.InText(r);
    IEnumerable<Region> Held(House h) => S.Regions.Where(r => r.Owner == h.Seat);
    IEnumerable<House> Alive => S.Houses.Where(h => h.Alive);
    void Tell(House h, NewsKind k, string text, int region = -1) => h.News.Add(new News(S.Turn, k, text, region));
    void TellAll(NewsKind k, string text, int region = -1) { foreach (var h in S.Houses) Tell(h, k, text, region); }
    /// <summary>Public news that the screen may also want to animate.</summary>
    void Show(HappeningKind kind, NewsKind news, string text, int region = -1, int from = -1, int attacker = -1, int defender = -1, bool success = true)
    {
        TellAll(news, text, region);
        S.Happenings.Add(new Happening(S.Turn, kind, region, from, attacker, defender, success, text));
    }
    /// <summary>Gives back the price of an order that lost its purpose before it could be carried out.</summary>
    void Refund(House h, Order o, string why)
    {
        var p = Balance.PriceOf(h, o);
        h.Credits += p.Credits; h.Helium += p.Helium; h.Influence += p.Influence;
        Tell(h, NewsKind.Info, why + " What you paid has been returned.", o.Region);
    }
    void Honor(House h, double d) => h.Standing = Math.Clamp(h.Standing + d, 0, 100);
    public void Shame(House h, double d)
    {
        double before = h.Standing; h.Standing = Math.Clamp(before - d * (h.Id == HouseId.Lune ? 1.25 : 1), 0, 100);
        shamed[h.Seat] = shamed.GetValueOrDefault(h.Seat) + before - h.Standing;
    }

    /// <summary>What setbacks took from each House this turn, by seat.</summary>
    readonly Dictionary<int, double> shamed = [], shaken = [];
    /// <summary>Fear breaks all at once after a public defeat. Loyalty barely notices.</summary>
    void FearBreaks(House h, double by)
    {
        shaken[h.Seat] = shaken.GetValueOrDefault(h.Seat) + Math.Min(by, h.Moods.Max(m => m.Fear));
        foreach (var m in h.Moods) m.AddFear(-by);
    }
    /// <summary>One line for all the setbacks of a turn, so that nobody has to guess why standing and fear fell.</summary>
    void TellSetbacks()
    {
        foreach (var h in Alive.Where(h => shaken.ContainsKey(h.Seat)))
        {
            double fame = Math.Round(shamed.GetValueOrDefault(h.Seat)), fear = Math.Round(shaken[h.Seat]); if (fame + fear == 0) continue;
            Tell(h, NewsKind.Bad, (fame == 0 ? $"After this turn's setbacks, every Color fears you {fear:0} less." : $"This turn's setbacks cost you {fame:0} standing" + (fear == 0 ? "." : $", and every Color fears you {fear:0} less."))
                + (h.Moods.Any(m => m.Obedience >= Obedience.Striking) ? " People who only feared you stop pretending." : ""));
        }
    }

    public static double Score(GameState s, House h)
    {
        if (!h.Alive) return 0;
        var mine = s.Regions.Where(r => r.Owner == h.Seat).ToList();
        return Math.Round(mine.Count * 6 + (mine.Any(r => r.Id == Lore.Throne(s.Regions.Count)) ? 12 : 0) + h.Worlds.Count * 5 + h.Standing * .4 + h.Moods.Average(m => m.Loyalty) * .3 + h.Reforms.Count * 2);
    }

    // ---------------------------------------------------------------- a turn

    /// <summary>Resolves one turn. Illegal orders are dropped, so a faulty or dishonest client can't break the match.</summary>
    public void Resolve(IReadOnlyList<IReadOnlyList<Order>> submitted)
    {
        if (S.Over) return;
        S.Happenings.Clear(); shamed.Clear(); shaken.Clear();
        var orders = new List<(House H, Order O)>();
        foreach (var h in Alive)
        {
            var view = View(h.Seat); var ok = new List<Order>();
            // No honest player needs more than this many orders. The limit keeps a broken client from stalling the host.
            foreach (var o in (h.Seat < submitted.Count ? submitted[h.Seat] ?? [] : []).Take(200))
                if (o != null && Checker.Problem(view, ok, o) == null) ok.Add(o);
            orders.AddRange(ok.Select(o => (h, o)));
        }
        // Pay first, using the prices each player was shown.
        foreach (var (h, o) in orders)
        {
            var p = Balance.PriceOf(h, o);
            h.Credits = Math.Max(0, h.Credits - p.Credits); h.Helium = Math.Max(0, h.Helium - p.Helium); h.Influence = Math.Max(0, h.Influence - p.Influence);
        }
        foreach (var h in S.Houses) h.News.RemoveAll(n => n.Turn < S.Turn - 12);

        AnswerDecisions(orders);
        rng.Shuffle(orders);
        foreach (var (h, o) in orders.Where(x => x.O.Kind == OrderKind.DeclareWar))
            DeclareWar(h, S.Houses[o.House], both: orders.Any(x => x.O.Kind == OrderKind.DeclareWar && x.H.Seat == o.House && x.O.House == h.Seat));
        foreach (var (h, o) in orders) Politics(h, o);
        March(orders);
        TheRising();
        WholeWorlds();
        Upkeep();
        Claims();
        Circles();
        TellSetbacks();
        CheckEnd();
        if (!S.Over) { S.Turn++; NewDecisions(); ExpireTruces(); }
        S.RngState = rng.State;
    }

    void AnswerDecisions(List<(House H, Order O)> orders)
    {
        // Duels can kill a champion, so nobody may always answer first.
        var order = Alive.ToList(); rng.Shuffle(order);
        foreach (var h in order)
        {
            var pending = h.Decisions; h.Decisions = [];
            foreach (var d in pending)
            {
                var options = Events.Of(d.Key).Options;
                var answer = orders.FirstOrDefault(x => x.H == h && x.O.Kind == OrderKind.Answer && x.O.Decision == d.Id).O;
                options[answer?.Choice ?? options.Length - 1].Apply(this, h, d);
            }
        }
    }

    /// <summary>When both sides declare in the same turn, neither is blamed for breaking the peace.</summary>
    void DeclareWar(House a, House b, bool both)
    {
        if (a.Relations[b.Seat] != Relation.Peace) return; // the other side was faster, or a truce was just signed
        if (!a.Cause[b.Seat] && !both) { Shame(a, 8); a.Mood(Color.Gold).AddLoyalty(-4); }
        a.Cause[b.Seat] = b.Cause[a.Seat] = false;
        a.Relations[b.Seat] = b.Relations[a.Seat] = Relation.War;
        Show(HappeningKind.WarDeclared, NewsKind.War, $"{NameOf(a)} has declared war on {NameOf(b)}.", attacker: a.Seat, defender: b.Seat);
    }

    void Politics(House h, Order o)
    {
        var red = h.Mood(Color.Red);
        var spy = h.Holder(Office.Spymaster)?.Cunning ?? 3;
        switch (o.Kind)
        {
            case OrderKind.Favor:
            {
                var m = h.Mood(o.Color); m.AddLoyalty(Balance.FavorGain(m)); m.Spoiled += .5;
                h.Mood(Balance.Resents(o.Color)).AddLoyalty(-3);
                break;
            }
            case OrderKind.Intimidate:
                h.Mood(o.Color).AddFear(24); h.Mood(o.Color).AddLoyalty(-6);
                foreach (var r in Held(h)) r.Rising = Math.Min(100, r.Rising + (o.Color == Color.Red ? 4 : 1));
                break;
            case OrderKind.SetQuota: h.Quota = o.Quota; break;
            case OrderKind.Recruit: S.Regions[o.Region].Troops += o.Amount; break;
            case OrderKind.Build:
            {
                var r = S.Regions[o.Region];
                if (o.Works == Works.Forts) r.Forts++; else if (o.Works == Works.Mines) r.Mines++; else r.Markets++;
                break;
            }
            case OrderKind.Informants:
            {
                int until = S.Turn + 4 + spy / 3;
                h.Watched[o.Region] = until;
                foreach (int l in S.Links(o.Region)) h.Watched[l] = Math.Max(h.Watched[l], until - 2);
                Tell(h, NewsKind.Info, $"Informants report from {Place(o.Region)} and the lands around it.", o.Region);
                break;
            }
            case OrderKind.Crackdown:
            {
                var r = S.Regions[o.Region]; double power = h.Has("quality") ? 38 : 26;
                red.AddFear(8);
                if (r.Rising >= 20) { r.Rising = Math.Max(0, r.Rising - power); red.AddLoyalty(-3); Tell(h, NewsKind.Good, $"The crackdown in {Place(r.Id)} broke several rebel cells.", r.Id); }
                else { r.Rising = Math.Min(100, r.Rising + 9); red.AddLoyalty(-7); Tell(h, NewsKind.Bad, $"The crackdown in {Place(r.Id)} found almost nobody guilty. It made rebels of the innocent.", r.Id); }
                break;
            }
            case OrderKind.Relief: S.Regions[o.Region].Rising = Math.Max(0, S.Regions[o.Region].Rising - 12); red.AddLoyalty(4); break;
            case OrderKind.Court:
                if (S.Regions[o.Region].Owner == Region.Minor) Court(h, S.Regions[o.Region]);
                else Refund(h, o, $"Someone else won over {Place(o.Region)} before your envoys arrived.");
                break;
            case OrderKind.Parley:
            {
                var r = S.Regions[o.Region]; if (r.Owner != Region.Rebels) { Refund(h, o, $"The rebels in {Place(r.Id)} had already made terms with someone else."); break; }
                if (rng.Chance((red.Loyalty - 30) / 60)) { r.Owner = h.Seat; r.Rising = 20; r.Troops = Math.Max(2, r.Troops / 2); red.AddLoyalty(6); h.Mood(Color.Gold).AddLoyalty(-6); Show(HappeningKind.Joined, NewsKind.Rising, $"The rebels in {Place(r.Id)} lay down their arms after {NameOf(h)} grants them terms.", r.Id, attacker: h.Seat, defender: Region.Rebels); }
                else Tell(h, NewsKind.Bad, $"The rebels in {Place(r.Id)} heard your terms and did not believe them.", r.Id);
                break;
            }
            case OrderKind.Appoint:
            {
                var p = h.Circle.Find(x => x.Id == o.Person); if (p == null) break;
                var old = h.Holder(o.Office); var vacated = p.Office; p.Office = o.Office;
                // Leaving an office they wanted hurts as much as losing it, so moving people back and forth gains nothing.
                p.AddLoyalty(o.Office == p.Wants ? 16 : vacated == p.Wants ? -18 : -4);
                if (old != null) { old.Office = vacated; old.AddLoyalty(vacated == old.Wants ? 10 : old.Wants == o.Office ? -18 : -7); }
                Tell(h, NewsKind.Politics, $"{p.Name} is now your {o.Office}." + (old != null ? $" {old.Name} becomes {vacated}." : ""));
                break;
            }
            case OrderKind.Reward:
                if (h.Circle.All(p => p.Id != o.Person)) { Refund(h, o, "The person you meant to reward is no longer with you."); break; }
                foreach (var p in h.Circle) p.AddLoyalty(p.Id == o.Person ? 16 : p.Trait == Trait.Proud ? -4 : -1);
                break;
            case OrderKind.Suborn:
                if (S.Houses[o.House].Circle.Any(p => p.Id == o.Person)) Suborn(h, S.Houses[o.House], o.Person, spy);
                else Refund(h, o, "The person you meant to bribe is no longer there.");
                break;
            case OrderKind.Duel:
                S.Houses[o.House].Decisions.Add(new Decision { Id = S.NextId++, Key = "duel", FromHouse = h.Seat });
                h.DuelReady = S.Turn + Math.Max(3, (int)Math.Round(5 / pace));
                Tell(h, NewsKind.Politics, $"Your challenge has reached {NameOf(S.Houses[o.House])}.");
                break;
            case OrderKind.Sell: h.Credits += o.Amount * Balance.HeliumPrice; break;
            case OrderKind.OfferTruce:
                S.Houses[o.House].Decisions.Add(new Decision { Id = S.NextId++, Key = "truce", FromHouse = h.Seat });
                break;
            case OrderKind.Reform:
            {
                var info = Lore.Reform(o.Key); h.Reforms.Add(o.Key);
                foreach (var (c, l) in info.Effects) h.Mood(c).AddLoyalty(l);
                if (o.Key == "sky") foreach (var r in Held(h)) r.Rising *= .5;
                if (o.Key == "lungs") foreach (var r in Held(h)) r.Rising = Math.Max(0, r.Rising - 8);
                TellAll(NewsKind.Politics, $"{NameOf(h)} proclaims a reform: {info.Name}.");
                break;
            }
            case OrderKind.PressClaim:
                h.Claiming = true; h.ClaimTurns = -1; // the turn of the claim itself does not count
                foreach (var other in Alive.Where(x => x != h))
                {
                    other.Cause[h.Seat] = true;
                    // Otherwise a House could sign a truce and then claim the seat with nobody allowed to stop it.
                    if (h.Relations[other.Seat] == Relation.Truce) h.Relations[other.Seat] = other.Relations[h.Seat] = Relation.Peace;
                }
                Show(HappeningKind.Claimed, NewsKind.Politics, $"{NameOf(h)} claims the Sovereign's seat. It will be theirs in {Balance.ClaimHold(S.Config)} turns unless someone stops it. Every truce with them is void.", Lore.Throne(S.Regions.Count), attacker: h.Seat);
                break;
        }
    }

    void Court(House h, Region r)
    {
        if (r.Owner != Region.Minor) return;
        r.Favor[h.Seat] += Balance.CourtGain(h, r.Id); bool won = r.Favor[h.Seat] >= 100;
        for (int i = 0; i < r.Favor.Length; i++) if (i != h.Seat && r.Favor[i] > 0)
        {
            r.Favor[i] = Math.Max(0, r.Favor[i] - 12);
            if (!won) Tell(S.Houses[i], NewsKind.Info, $"Envoys of another House were seen in {Place(r.Id)}. The trust you won there falls to {r.Favor[i]:0}.", r.Id);
        }
        if (!won) return;
        r.Owner = h.Seat; Array.Clear(r.Favor); Honor(h, 2);
        Show(HappeningKind.Joined, NewsKind.Politics, $"The minor House of {Place(r.Id)} kneels to {NameOf(h)}.", r.Id, attacker: h.Seat, defender: Region.Minor);
    }

    void Suborn(House h, House target, int person, int cunning)
    {
        var p = target.Circle.Find(x => x.Id == person); if (p == null) return;
        int guard = target.Holder(Office.Spymaster)?.Cunning ?? 3;
        double hit = Math.Max(4, 16 + 2 * (cunning - guard));
        p.AddLoyalty(-hit);
        if (!rng.Chance(Math.Clamp(.3 + .05 * (guard - cunning) + (target.Has("quality") ? .25 : 0), .05, .9) * (h.Id == HouseId.Telemanus ? 2 : 1)))
        {
            Tell(h, NewsKind.Info, p.Loyalty < 30 ? $"{p.Name} took your bribe, and is close to breaking." : $"{p.Name} took your bribe and said nothing.");
            Tell(target, NewsKind.Bad, $"Someone has bribed {p.Name}, who trusts you less now. Nobody can say who paid."); return;
        }
        double before = h.Standing; Shame(h, 6); target.Cause[h.Seat] = true;
        Tell(h, NewsKind.Bad, $"{p.Name} took your bribe, but your agents were caught. It costs you {before - h.Standing:0} standing, and {NameOf(target)} has a just cause for war.");
        Tell(target, NewsKind.Politics, $"{NameOf(h)} was caught bribing {p.Name}. You have a just cause for war.");
    }

    // ---------------------------------------------------------------- duels and truces

    public void FightDuel(int challenger, int defender)
    {
        House a = S.Houses[challenger], b = S.Houses[defender];
        if (!a.Alive || !b.Alive) return;
        Person? pa = a.Holder(Office.Heir), pb = b.Holder(Office.Heir); if (pa == null || pb == null) return;
        double Roll(House h, Person p) => p.Blade + (h.Id == HouseId.Bellona ? 1 : 0) + rng.Range(0, 7);
        bool aWins = Roll(a, pa) > Roll(b, pb);
        var (w, pw, l, pl) = aWins ? (a, pa, b, pb) : (b, pb, a, pa);
        Honor(w, 9); w.Influence += 8; w.Mood(Color.Gold).AddLoyalty(4); pw.AddLoyalty(5);
        Shame(l, 8); FearBreaks(l, 8);
        bool dies = rng.Chance(.35);
        Show(HappeningKind.Duel, NewsKind.Politics, $"{pw.Name} defeats {pl.Name} in a duel" + (dies ? ", and it ends in a death." : ". The loser yields."), attacker: a.Seat, defender: b.Seat, success: aWins);
        if (dies) Replace(l, pl);
    }
    public void RefuseDuel(int challenger, int defender)
    {
        House a = S.Houses[challenger], b = S.Houses[defender];
        if (!a.Alive || !b.Alive) return;
        Shame(b, b.Id == HouseId.Bellona ? 14 : 7); Honor(a, 3); a.Cause[defender] = true;
        Show(HappeningKind.Duel, NewsKind.Politics, $"{NameOf(b)} refuses to duel {NameOf(a)}. People will remember.", attacker: a.Seat, defender: b.Seat);
    }
    public void AcceptTruce(int from, int to)
    {
        House a = S.Houses[from], b = S.Houses[to];
        if (!a.Alive || !b.Alive || a.Relations[to] != Relation.War) return;
        if (a.Claiming || b.Claiming) { foreach (var h in new[] { a, b }) Tell(h, NewsKind.War, $"No truce between {NameOf(a)} and {NameOf(b)}. One of them claims the Sovereign's seat."); return; }
        int ends = S.Turn + Math.Max(4, S.Config.Turns / 5);
        a.Relations[to] = b.Relations[from] = Relation.Truce; a.TruceEnds[to] = b.TruceEnds[from] = ends;
        Show(HappeningKind.Truce, NewsKind.Politics, $"{NameOf(a)} and {NameOf(b)} agree to a truce {(ends > S.Config.Turns ? "for the rest of the match" : $"until turn {ends}")}.", attacker: from, defender: to);
    }
    public void RefuseTruce(int from, int to) => Tell(S.Houses[from], NewsKind.War, $"{NameOf(S.Houses[to])} refuses your truce.");

    void ExpireTruces()
    {
        foreach (var h in S.Houses) for (int i = 0; i < h.Relations.Length; i++)
            if (h.Relations[i] == Relation.Truce && S.Turn >= h.TruceEnds[i])
            {
                h.Relations[i] = Relation.Peace;
                Tell(h, NewsKind.Politics, $"Your truce with {NameOf(S.Houses[i])} has run out. An uneasy peace remains.");
            }
    }

    // ---------------------------------------------------------------- war

    void March(List<(House H, Order O)> orders)
    {
        var moves = orders.Where(x => x.O.Kind is OrderKind.March or OrderKind.IronRain).ToList();
        foreach (var (h, o) in moves)
        {
            S.Regions[o.From].Troops -= o.Amount;
            // The fleet has to refit even when the target joined or made peace before the first ship arrived.
            if (o.Kind == OrderKind.IronRain) h.RainReady = S.Turn + Math.Max(3, (int)Math.Round(5 / pace));
        }
        foreach (var (h, o) in moves.Where(x => S.Regions[x.O.Region].Owner == x.H.Seat)) S.Regions[o.Region].Troops += o.Amount;
        var attacks = moves.Where(x => S.Regions[x.O.Region].Owner != x.H.Seat).ToList();
        // Columns sent to the same place by the same House fight as one army.
        var groups = attacks.GroupBy(x => (x.H, x.O.Region)).Select(g => (g.Key.H, g.Key.Region, Orders: g.Select(x => x.O).ToList())).ToList();
        foreach (var (h, region, list) in groups) Battle(h, S.Regions[region], list);
    }

    void Battle(House a, Region r, List<Order> columns)
    {
        int n = columns.Sum(o => o.Amount);
        bool rain = columns.Any(o => o.Kind == OrderKind.IronRain);
        if (r.Owner == a.Seat) { r.Troops += n; return; }
        var d = r.Owner >= 0 ? S.Houses[r.Owner] : null;
        // Peace may have been agreed while the column was on the road.
        if (d != null && a.Relations[d.Seat] != Relation.War) { ReturnHome(a, columns); return; }

        double quality = Balance.TroopQuality(a);
        double ap = columns.Sum(o => o.Amount * (o.Kind == OrderKind.IronRain ? Balance.RainBonus : 1)) * quality * rng.Range(.85, 1.15);
        double dp = Balance.DefensePower(r.Troops, r.Forts, d == null ? 1 : Balance.TroopQuality(d) * Balance.LastStand(Held(d).Count()) * Balance.HomeGround(d.Id)) * rng.Range(.85, 1.15);
        int oldOwner = r.Owner;
        string defender = Lore.OwnerName(S, r.Owner), start = Place(columns.MaxBy(o => o.Amount)!.From);
        string how = rain ? $"An Iron Rain from {start} falls on {Place(r.Id)}: {NameOf(a)}" : $"Battle at {Place(r.Id)}: {NameOf(a)} attacks from {start} and";
        void Report(bool won, string text) => Show(rain ? HappeningKind.IronRain : HappeningKind.Battle, NewsKind.War, text, r.Id, columns.MaxBy(o => o.Amount)!.From, a.Seat, oldOwner, won);
        if (a.Holder(Office.Praetor)?.Trait == Trait.Ruthless) r.Rising = Math.Min(100, r.Rising + 6);
        if (ap > dp)
        {
            int left = Math.Max(1, (int)Math.Round(n * (1 - .6 * dp / ap)));
            int retreat = (int)(r.Troops * .3);
            r.Owner = a.Seat; r.Troops = left; r.Forts = Math.Max(0, r.Forts - 1); Array.Clear(r.Favor);
            Report(true, $"{how} takes it from {defender}.");
            if (oldOwner == Region.Rebels) { r.Rising = 35; Honor(a, 4); a.Mood(Color.Red).AddFear(10); a.Mood(Color.Red).AddLoyalty(-6); }
            else if (d == null) { Shame(a, 5); a.Mood(Color.Gold).AddLoyalty(-3); r.Rising = Math.Min(100, r.Rising + 14); }
            else
            {
                Honor(a, 5); Shame(d, 5); r.Rising = Math.Min(100, r.Rising + 16); r.Mines = Math.Max(0, r.Mines - 1); r.Markets = Math.Max(0, r.Markets - 1); FearBreaks(d, r.Id == Lore.Throne(S.Regions.Count) ? 22 : 13);
                var refuge = S.Links(r.Id).Select(i => S.Regions[i]).FirstOrDefault(x => x.Owner == d.Seat);
                if (refuge != null) refuge.Troops += retreat;
            }
        }
        else
        {
            int back = (int)(n * .35);
            r.Troops = Math.Max(1, (int)Math.Round(r.Troops * (1 - .5 * ap / dp)));
            ReturnHome(a, columns, back);
            Report(false, $"{how} is thrown back by {defender}.");
            Shame(a, 4); FearBreaks(a, 9); a.Mood(Color.Gray).AddLoyalty(-4);
            if (d != null) Honor(d, 4);
        }
    }
    void ReturnHome(House a, List<Order> columns, int total = -1)
    {
        foreach (var o in columns)
        {
            int k = total < 0 ? o.Amount : Math.Min(o.Amount, total); if (total >= 0) total -= k;
            if (Nearest(a, o.From) is { } home) home.Troops += k;
        }
    }
    /// <summary>The closest province of this House, counted in roads and lanes, or null when it has none left.</summary>
    Region? Nearest(House h, int start)
    {
        var seen = new HashSet<int> { start }; var queue = new Queue<int>([start]);
        while (queue.TryDequeue(out int i))
        {
            if (S.Regions[i].Owner == h.Seat) return S.Regions[i];
            foreach (int l in S.Links(i)) if (seen.Add(l)) queue.Enqueue(l);
        }
        return null;
    }

    // ---------------------------------------------------------------- the Rising

    void TheRising()
    {
        bool claim = S.Houses.Any(h => h.Claiming);
        var rebelsBefore = S.Regions.Where(r => r.Owner == Region.Rebels).Select(r => r.Id).ToHashSet();
        foreach (var r in S.Regions)
        {
            if (rebelsBefore.Contains(r.Id)) { r.Rising = 100; if (rng.Chance(.35 * pace)) r.Troops++; continue; }
            var h = r.Owner >= 0 ? S.Houses[r.Owner] : null;
            var info = Lore.Regions[r.Id];
            double red = h?.Mood(Color.Red).Loyalty ?? 38;
            double g = (60 - red) / 60 * 3.2 + info.Helium * .2 + .9 + 1.4 * S.Turn / S.Config.Turns;
            if (h != null)
            {
                g += h.Quota switch { Quota.Merciful => -.7, Quota.Brutal => 1.6, _ => 0 };
                g -= (h.Has("lungs") ? .7 : 0) + (h.Has("sky") ? 1.2 : 0);
                if (h.Id == HouseId.Augustus && g > 0) g *= 1.1;
                g += .2 * Math.Max(0, Held(h).Count() - Balance.EasyRule(S.Config));
                if (h.Claiming) g += 1.2;
            }
            else g *= .32; // minor Houses live closer to their people
            if (S.RisingPublic) g += .5;
            if (claim) g += .3;
            g += .9 * S.Links(r.Id).Count(rebelsBefore.Contains);
            r.Rising = Math.Clamp(r.Rising + g * pace, 0, 100);
        }
        foreach (var r in S.Regions.Where(r => !rebelsBefore.Contains(r.Id)).ToList())
            if (r.Rising >= 65 && rng.Chance((r.Rising - 50) / 90 * pace)) Uprising(r);
        if (!S.RisingPublic && (S.Regions.Any(r => r.Owner == Region.Rebels) || S.Turn > S.Config.Turns * .6))
        {
            S.RisingPublic = true;
            TellAll(NewsKind.Rising, $"A pirate broadcast fills every screen from here to Luna. The Rising is no longer hidden. If it holds {Balance.RebelLimit(S.Config)} provinces, every House loses.");
        }
    }

    void Uprising(Region r)
    {
        var h = r.Owner >= 0 ? S.Houses[r.Owner] : null;
        int force = (int)Math.Round(r.Rising / 11) + rng.Int(4);
        double rebels = force * rng.Range(.85, 1.15), guards = (r.Troops + .5) * (1 + .1 * r.Forts) * (h == null ? 1 : .55 + .45 * h.Mood(Color.Gray).Output) * rng.Range(.85, 1.15);
        if (rebels > guards)
        {
            r.Owner = Region.Rebels; r.Troops = Math.Max(3, (int)(force * .7)); r.Rising = 100; Array.Clear(r.Favor);
            Show(HappeningKind.Uprising, NewsKind.Rising, $"The Rising takes {Place(r.Id)}. The garrison is overrun, and a rebel flag goes up.", r.Id, attacker: Region.Rebels, defender: h?.Seat ?? Region.Minor);
            if (h != null) { Shame(h, 7); FearBreaks(h, 12); }
        }
        else
        {
            r.Troops = Math.Max(1, r.Troops - (int)Math.Round(force * .35)); r.Rising = 30;
            Show(HappeningKind.Uprising, NewsKind.Rising, $"An uprising in {Place(r.Id)} is put down.", r.Id, attacker: Region.Rebels, defender: h?.Seat ?? Region.Minor, success: false);
            if (h != null) { h.Mood(Color.Red).AddFear(10); h.Mood(Color.Red).AddLoyalty(-5); }
        }
    }

    // ---------------------------------------------------------------- end of turn

    void WholeWorlds()
    {
        foreach (var h in S.Houses)
        {
            var now = Lore.WorldsIn(S.Regions.Count).Where(w => S.Regions.Where(r => Lore.Regions[r.Id].World == w).All(r => r.Owner == h.Seat)).ToList();
            foreach (var w in now.Except(h.Worlds)) Show(HappeningKind.WorldTaken, NewsKind.Politics, $"{NameOf(h)} now holds every province of {Lore.Of(w).Name}.", S.Regions.First(r => Lore.Regions[r.Id].World == w).Id, attacker: h.Seat);
            foreach (var w in h.Worlds.Except(now)) if (h.Alive) Tell(h, NewsKind.Bad, $"You no longer hold every province of {Lore.Of(w).Name}. Its bonus is gone.");
            h.Worlds = now;
        }
    }

    void Upkeep()
    {
        foreach (var h in Alive)
        {
            var inc = Balance.IncomeOf(h, Held(h).Select(r => (r.Id, r.Mines, r.Markets, r.Troops)), pace);
            // Difficulty changes only what computer Houses earn.
            double edge = h.Human ? 1 : S.Config.Difficulty switch { Difficulty.Gentle => .8, Difficulty.Harsh => 1.25, _ => 1 };
            h.Credits += inc.Credits * edge - inc.Upkeep; h.Helium += inc.Helium * edge; h.Influence += inc.Influence * edge;
            if (h.Credits < 0)
            {
                // Every 6 credits of unpaid wages send one more legion home, so a huge army can't be kept for free.
                int leave = 1 + (int)(-h.Credits / 6);
                h.Credits = 0; h.Mood(Color.Gray).AddLoyalty(-6); int gone = 0;
                for (int i = 0; i < leave; i++) if (Held(h).MaxBy(r => r.Troops) is { Troops: > 1 } big) { big.Troops--; gone++; }
                Tell(h, NewsKind.Bad, "You could not pay your legions. " + (gone == 0 ? "" : gone == 1 ? "One has gone home. " : $"{gone} have gone home. ") + "Your Grays will not forget it.");
            }
            foreach (var c in Enum.GetValues<Color>())
            {
                var m = h.Mood(c);
                m.AddFear(-1.5 * pace * (h.Worlds.Contains(World.Saturn) ? .5 : 1));
                m.AddLoyalty((m.Loyalty > 45 ? -.6 : m.Loyalty < 25 ? .4 : 0) * pace);
                m.Spoiled = Math.Max(0, m.Spoiled - .12 * pace);
            }
            h.Mood(Color.Red).AddLoyalty(h.Quota switch { Quota.Merciful => 1.2, Quota.Brutal => -1.8, _ => -.4 } * pace);
            // A long war wears on everyone who has to fight it or pay for it.
            if (h.Relations.Contains(Relation.War)) foreach (var c in new[] { Color.Silver, Color.Blue, Color.Gray, Color.Red }) h.Mood(c).AddLoyalty(-.45 * pace);
            Honor(h, (Balance.NaturalStanding(h, S.Regions[Lore.Throne(S.Regions.Count)].Owner == h.Seat) - h.Standing) * .03 * pace);
        }
    }

    void Circles()
    {
        foreach (var h in Alive.ToList())
            foreach (var p in h.Circle.ToList())
            {
                double drift = p.Office == p.Wants ? .5 : p.Wants == Office.Heir ? -.7 : -.35;
                p.AddLoyalty((h.Id == HouseId.Telemanus ? Math.Max(0, drift) : drift) * pace);
                if (p.Trait == Trait.Patient && p.Loyalty < 55) p.AddLoyalty(1 * pace);
                if (p.Loyalty >= 25 || (p.Trait == Trait.Devoted && p.Loyalty > 0) || !rng.Chance(.2 * pace)) continue;
                Betray(h, p);
            }
    }

    void Betray(House h, Person p)
    {
        var rival = Alive.Where(o => o != h).OrderByDescending(o => h.Relations[o.Seat] == Relation.War).ThenByDescending(o => o.Standing).FirstOrDefault();
        string text, cost = "";
        if (p.Office == Office.Praetor)
        {
            var r = Held(h).MaxBy(x => x.Troops)!; int lost = r.Troops / 2; r.Troops -= lost;
            text = $"{p.Name}, Praetor of {NameOf(h)}, deserts" + (lost > 1 ? $" and takes {lost} legions along." : lost == 1 ? " and takes a legion along." : ".");
            if (lost > 0 && rival != null && Nearest(rival, r.Id) is { } camp) { camp.Troops += lost; text += $" They now march for {NameOf(rival)}."; }
        }
        else if (p.Office == Office.Spymaster)
        {
            double lost = Math.Round(h.Influence * .5); h.Influence -= lost; if (lost > 0) cost = $"That costs you {lost:0} influence. ";
            if (rival != null) { rival.Influence += lost; foreach (var r in Held(h)) rival.Watched[r.Id] = S.Turn + 8; cost += $"{NameOf(rival)} will see into your provinces for 8 turns. "; }
            text = $"{p.Name}, Spymaster of {NameOf(h)}, sells every secret of the House" + (rival != null ? $" to {NameOf(rival)}." : ".");
        }
        else { Shame(h, 14); h.Mood(Color.Gold).AddLoyalty(-10); cost = "Your Golds lose 10 loyalty. "; text = $"{p.Name}, Heir of {NameOf(h)}, denounces the House in public."; }
        Show(HappeningKind.Betrayal, NewsKind.Politics, text, attacker: p.Office == Office.Heir || rival == null ? -1 : rival.Seat, defender: h.Seat);
        Tell(h, NewsKind.Bad, $"{cost}The loyalty of {p.Name.Split(' ')[0]} had fallen to {p.Loyalty:0}.");
        FearBreaks(h, 8); Replace(h, p);
    }

    void Replace(House h, Person p)
    {
        h.Circle.Remove(p);
        var next = NewPerson(FreshName(), h.Id, p.Office); h.Circle.Add(next);
        Tell(h, NewsKind.Politics, $"{next.Name} takes over as {next.Office}.");
    }

    void Claims()
    {
        foreach (var h in S.Houses)
        {
            if (h.Alive && !Held(h).Any())
            {
                h.Alive = false; h.Claiming = false; h.Decisions.Clear(); h.Worlds.Clear();
                // The survivors are no longer at war with anyone here, and stop paying for it.
                foreach (var o in S.Houses) o.Relations[h.Seat] = h.Relations[o.Seat] = Relation.Peace;
                Show(HappeningKind.Fallen, NewsKind.War, $"{NameOf(h)} has lost its last province and falls.", defender: h.Seat);
            }
            if (!h.Claiming) continue;
            // Standing and Gold support are needed to begin a claim. Only land is needed to keep it.
            if (S.Regions[Lore.Throne(S.Regions.Count)].Owner == h.Seat && Held(h).Count() >= Balance.ClaimRegions(S.Config)) { h.ClaimTurns++; continue; }
            h.Claiming = false; h.ClaimTurns = 0; Shame(h, 12); FearBreaks(h, 10);
            Show(HappeningKind.Claimed, NewsKind.Politics, $"The claim of {NameOf(h)} has collapsed.", Lore.Throne(S.Regions.Count), attacker: h.Seat, success: false);
        }
    }

    void CheckEnd()
    {
        void End(Outcome o, int winner, string text) { S.Outcome = o; S.Winner = winner; TellAll(NewsKind.Politics, text); }
        var alive = Alive.ToList();
        if (S.Regions.Count(r => r.Owner == Region.Rebels) >= Balance.RebelLimit(S.Config) || alive.Count == 0) { End(Outcome.Rising, -1, S.Config.Map == MapSize.Mars ? "Mars belongs to the Rising. The Houses are finished here." : "World after world belongs to the Rising. The age of the Houses is over."); return; }
        var done = alive.Where(h => h.Claiming && h.ClaimTurns >= Balance.ClaimHold(S.Config)).OrderByDescending(h => Score(S, h)).FirstOrDefault();
        if (done != null) { End(Outcome.Claim, done.Seat, S.Config.Map == MapSize.Mars ? $"The fleets of {NameOf(done)} reach Luna with all of Mars behind them. The Sovereign's seat is theirs."
            : $"{NameOf(done)} has held the Citadel against everyone who came for it. The Society has a new Sovereign."); return; }
        if (alive.Count == 1) { End(Outcome.Conquest, alive[0].Seat, $"{NameOf(alive[0])} has no rivals left. The road to the Sovereign's seat is open."); return; }
        if (S.Turn < S.Config.Turns) return;
        var best = alive.OrderByDescending(h => Score(S, h)).ThenByDescending(h => h.Standing).ThenBy(h => h.Seat).First();
        End(Outcome.Standing, best.Seat, $"The Summit will wait no longer. It names {NameOf(best)} first among the Houses, and first in line for the Sovereign's seat.");
    }

    void NewDecisions()
    {
        foreach (var h in Alive)
        {
            if (h.Decisions.Count > 0 || !rng.Chance(.36 * Math.Max(1, pace))) continue;
            var pool = Events.All.Where(e => e.Key is not ("duel" or "truce") && !h.SeenEvents.Contains(e.Key) && (e.When == null || e.When(S, h))).ToList();
            if (pool.Count == 0) { h.SeenEvents.Clear(); continue; }
            var ev = rng.Pick(pool); h.SeenEvents.Add(ev.Key);
            h.Decisions.Add(new Decision { Id = S.NextId++, Key = ev.Key });
        }
    }
}
