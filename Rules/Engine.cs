namespace RedRising.Rules;

/// <summary>
/// Runs a match. Every player hands in a list of orders, then the whole turn resolves at once.
/// The same orders on the same state always give the same result.
/// </summary>
public sealed partial class Engine
{
    public GameState S { get; }
    Rng rng;
    readonly double pace;

    public Engine(GameState state) { S = state; rng = new Rng(state.RngState); pace = Balance.Pace(state.Config); foreach (var h in S.Houses) Remember(h); }
    /// <summary>An engine for a House that thinks ahead. It follows the same rules, but nobody hears of anything, and orders are not checked a second time.</summary>
    public Engine(GameState state, bool quiet) : this(state) => this.quiet = quiet;
    readonly bool quiet;
    /// <summary>
    /// The same with dice of its own for every part of a turn and for every battle. Two plans that are played on from the same position then meet the same luck, and differ only by what they do.
    /// </summary>
    public Engine(GameState state, ulong dice) : this(state, true) => this.dice = dice;
    readonly ulong dice;
    void Throw(int part) { if (dice != 0) rng = new Rng(new Rng(dice ^ (ulong)(S.Turn * 1024 + part)).Next()); }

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
                Id = info.Id, Owner = Region.Minor, Forts = info.Forts, Troops = info.Guard - 1 + e.rng.Int(2),
                Rising = e.rng.Range(2, 12) + info.Helium, Favor = new double[n],
            });
        var places = Lore.Starts(c.Map).ToList();
        // On Mars alone, two Houses always begin far apart. Otherwise places are dealt at random, so no House owns the better corner.
        if (c.Map == MapSize.Mars) places = places.Take(n).ToList();
        e.rng.Shuffle(places);
        if (c.Map == MapSize.Core && c.HomeStarts) places = [[Lore.Landing]];
        var starts = new int[n][]; var atHome = new bool[n];
        for (int i = 0; i < n; i++) if (c.HomeStarts && Lore.HomeOf(c.Seats[i].House, c.Map) is { } home) (starts[i], atHome[i]) = (home, true);
        for (int i = 0; i < n; i++) starts[i] ??= places.First(p => !starts.Any(t => t != null && t.Intersect(p).Any()));
        starts = [.. starts.Select((p, i) => atHome[i] ? p : Lore.Land(p, c.Map, starts.Where(o => o != p)))];
        Mood Start(double loyalty, double fear) => new() { Loyalty = loyalty, Fear = fear };
        for (int seat = 0; seat < n; seat++)
        {
            var h = new House
            {
                Seat = seat, Id = c.Seats[seat].House, Human = c.Seats[seat].Human, Credits = 70, Helium = 25, Influence = 25,
                Standing = c.Seats[seat].House switch { HouseId.Lune => 48, HouseId.Raa => 32, _ => 40 },
                Moods = [Start(68, 10), Start(63, 15), Start(63, 20), Start(58, 25), Start(63, 25), Start(38, 55)],
                Relations = new Relation[n], TruceEnds = new int[n], Cause = new bool[n], Watched = new int[count],
            };
            s.Houses.Add(h);
            foreach (var o in Enum.GetValues<Office>()) h.Circle.Add(e.NewPerson($"{e.FreshName(h)} au {Lore.Of(h.Id).Name}", h.Id, o));
            h.Orbit = Lore.Regions[starts[seat][0]].World; h.LongMatch = c.Turns > Balance.UsualTurns(c.Map);
            var (legions, works) = c.HomeStarts ? Lore.StartOf(h.Id, c.Map, starts.Count(p => p != starts[seat] && Lore.Regions[p[0]].World == Lore.Regions[starts[seat][0]].World), h.LongMatch) : Lore.DealtOf(h.Id, c.Map, starts[seat][0]);
            foreach (int r in starts[seat]) (s.Regions[r].Owner, s.Regions[r].Troops, s.Regions[r].Markets, s.Regions[r].Mines) = (seat, legions, (works + 1) / 2, works / 2);
            e.Tell(h, NewsKind.Politics, c.Map == MapSize.Mars
                ? "The ArchGovernor of Mars is dead and Agea has no master. Whoever holds the city and enough of the planet will be ArchGovernor."
                : "The Sovereign is dead and no heir is accepted. Whoever takes the Citadel on Luna, and holds enough worlds to defend it, will rule the Society.", tale: new("opening") { Open = true });
        }
        // The Rising digs in where nobody important looks: in a mining province that belongs to a minor House.
        s.Base = e.rng.Pick(s.Regions.Where(r => r.Owner == Region.Minor && Lore.Regions[r.Id] is { World: World.Mars, Helium: > 1 }).ToList()).Id;
        foreach (var h in s.Houses) e.Remember(h); s.RngState = e.rng.State; e.Count();
        return e;
    }

    Person NewPerson(string name, HouseId house, Office office)
    {
        int Stat(bool main) => Math.Clamp((main ? 5 : 3) + rng.Int(4), 1, 10);
        return new Person
        {
            Id = S.NextId++, Name = name, Office = office, Wants = rng.Chance(.5) ? Office.Heir : (Office)rng.Int(3),
            Trait = (Trait)rng.Int(5), Command = Stat(office == Office.Imperator), Cunning = Stat(office == Office.Politico), Blade = Stat(office == Office.Heir),
            Loyalty = rng.Int(16) + 50 + (house == HouseId.Telemanus ? 12 : 0),
        };
    }
    string FreshName(House h) => FreshName(h.Everyone, Lore.Names(h.Id));
    string FreshName(IEnumerable<Person> circle, string[] names) { var taken = circle.Select(First).ToList(); return rng.Pick(names.Where(f => !taken.Contains(f)).ToList()); }

    // ---------------------------------------------------------------- helpers

    public PlayerView View(int seat) => PlayerView.For(S, seat);
    static string NameOf(House h) => "House " + Lore.Of(h.Id).Name;
    static string Place(int r) => Lore.InText(r);
    Land Held(House h) => new(S.Regions, h.Seat);
    Living Alive => new(S.Houses);
    /// <summary>The provinces of one House. An imagined match asks for them some hundred times a turn, so a loop over them makes no garbage.</summary>
    readonly struct Land(List<Region> all, int seat) : IEnumerable<Region>
    {
        public Loop GetEnumerator() => new(all, seat); IEnumerator<Region> IEnumerable<Region>.GetEnumerator() => GetEnumerator(); System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        public int Count() { int n = 0; foreach (var _ in this) n++; return n; }
        public bool Any() { foreach (var _ in this) return true; return false; }
        public struct Loop(List<Region> all, int seat) : IEnumerator<Region>
        {
            int i = -1; public readonly Region Current => all[i]; readonly object System.Collections.IEnumerator.Current => Current;
            public bool MoveNext() { while (++i < all.Count) if (all[i].Owner == seat) return true; return false; }
            public void Reset() => i = -1; public readonly void Dispose() { }
        }
    }
    /// <summary>The Houses that have not fallen, in the same way.</summary>
    readonly struct Living(List<House> all) : IEnumerable<House>
    {
        public Loop GetEnumerator() => new(all); IEnumerator<House> IEnumerable<House>.GetEnumerator() => GetEnumerator(); System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        public struct Loop(List<House> all) : IEnumerator<House>
        {
            int i = -1; public readonly House Current => all[i]; readonly object System.Collections.IEnumerator.Current => Current;
            public bool MoveNext() { while (++i < all.Count) if (all[i].Alive) return true; return false; }
            public void Reset() => i = -1; public readonly void Dispose() { }
        }
    }
    void Tell(House h, NewsKind k, [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("")] ref Words text, int region = -1, Tale? tale = null) { if (!quiet) Tell(h, k, text.ToString(), region, tale); }
    void TellAll(NewsKind k, [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("")] ref Words text, int region = -1, Tale? tale = null) { if (!quiet) TellAll(k, text.ToString(), region, tale); }
    void Tell(House h, NewsKind k, string text, int region = -1, Tale? tale = null) { if (!quiet) h.News.Add(new News(S.Turn - late, k, text, region) { Tale = tale, Nth = Nth(h, tale) }); }
    void TellAll(NewsKind k, string text, int region = -1, Tale? tale = null) { if (quiet) return; if (tale != null) tale = tale with { Open = true }; foreach (var h in S.Houses) Tell(h, k, text, region, tale); }
    /// <summary>1 while the next morning has begun but still belongs to the turn that is being told.</summary>
    int late;
    /// <summary>Marks a private line about the last public event.</summary>
    Tale Own => quiet ? Nothing : new("own") { Event = S.Happenings.Count - 1 };
    static readonly Tale Nothing = new("");
    /// <summary>How often this House has heard of such a thing lately. Every match begins to count at another number, and the dice of the rules are not touched for it.</summary>
    int Nth(House h, Tale? t)
    {
        if (t == null) return 0; bool Same(Tale x) => x.Tag == t.Tag && x.Won == t.Won && x.Detail == t.Detail && (x.By == h.Seat, x.On == h.Seat) == (t.By == h.Seat, t.On == h.Seat);
        return h.News.FindLast(n => n.Tale is { } x && Same(x)) is { } last ? last.Nth + 1 : Salt(S.Config.Seed ^ (ulong)t.Tag.Aggregate(7L, (sum, c) => sum * 31 + c)) % 100;
    }
    public static int Salt(ulong seed) => (int)(new Rng(seed ^ 0x51C0_9A7E).Next() % 9973);
    /// <summary>Public news that the screen may also want to animate.</summary>
    void Show(HappeningKind kind, NewsKind news, string text, int region = -1, int from = -1, int attacker = -1, int defender = -1, bool success = true, ulong also = 0, Uprising mood = default, string detail = "", Tale? tale = null)
    {
        if (quiet) return; tale ??= new(""); string more = tale.Detail != "" ? tale.Detail : mood != default ? mood.ToString().ToLowerInvariant() : detail;
        TellAll(news, text, region, tale with { Tag = kind.ToString().ToLowerInvariant(), By = attacker, On = defender, From = from, Won = success, Detail = more, Event = S.Happenings.Count });
        S.Happenings.Add(new Happening(S.Turn, kind, region, from, attacker, defender, success, text) { Also = also, Mood = mood, Detail = detail });
    }
    void Show(HappeningKind kind, NewsKind news, [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("")] ref Words text, int region = -1, int from = -1, int attacker = -1, int defender = -1, bool success = true, ulong also = 0, Uprising mood = default, string detail = "", Tale? tale = null)
    {
        if (!quiet) Show(kind, news, text.ToString(), region, from, attacker, defender, success, also, mood, detail, tale);
    }
    /// <summary>A sentence that is only put together when somebody will hear it. The compiler builds every $"..." for the news with it.</summary>
    [System.Runtime.CompilerServices.InterpolatedStringHandler]
    ref struct Words
    {
        System.Runtime.CompilerServices.DefaultInterpolatedStringHandler text;
        public Words(int literal, int holes, Engine e, out bool heard) { heard = !e.quiet; text = heard ? new(literal, holes) : default; }
        public void AppendLiteral(string s) => text.AppendLiteral(s);
        public void AppendFormatted<T>(T x) => text.AppendFormatted(x);
        public void AppendFormatted<T>(T x, string? format) => text.AppendFormatted(x, format);
        public override string ToString() => text.ToStringAndClear();
    }
    /// <summary>What each order of this turn cost. By the time it is called off its price may be another one, because the fleet has moved.</summary>
    readonly List<(Order O, Price P)> paid = [];
    /// <summary>Gives back the price of an order that lost its purpose before it could be carried out.</summary>
    void Refund(House h, Order o, [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("")] ref Words why) => Refund(h, o, quiet ? "" : why.ToString());
    void Refund(House h, Order o, string why)
    {
        int i = paid.Count - 1; while (i >= 0 && !ReferenceEquals(paid[i].O, o)) i--; var p = i >= 0 ? paid[i].P : Balance.PriceOf(h, o);
        h.Credits += p.Credits; h.Helium += p.Helium; h.Influence += p.Influence;
        if (!quiet) Tell(h, NewsKind.Info, why + " What you paid has been returned.", o.Region, new("refund") { Detail = o.Kind.ToString().ToLowerInvariant() });
    }
    void Honor(House h, double d) => h.Standing = Math.Clamp(h.Standing + d, 0, 100);
    public void Shame(House h, double d)
    {
        double before = h.Standing; h.Standing = Math.Clamp(before - Balance.Shame(h.Id, d), 0, 100);
        shamed[h.Seat] = shamed.GetValueOrDefault(h.Seat) + before - h.Standing;
    }

    /// <summary>A broken word, a murdered guest or a bomb: everybody knows who did it, and no writer can turn it into something else.</summary>
    void Infamy(House h, double d) { double before = h.Standing; Shame(h, d); infamy[h.Seat] = infamy.GetValueOrDefault(h.Seat) + before - h.Standing; }

    /// <summary>What setbacks took from each House this turn, by seat. Infamy is the part of the lost standing that cannot be denied.</summary>
    readonly Dictionary<int, double> shamed = [], shaken = [], infamy = [];
    /// <summary>Fear breaks all at once after a public defeat. Loyalty barely notices.</summary>
    void FearBreaks(House h, double by)
    {
        shaken[h.Seat] = shaken.GetValueOrDefault(h.Seat) + Math.Min(by, h.Moods.Max(m => m.Fear));
        foreach (var m in h.Moods) m.AddFear(-by);
    }
    /// <summary>One line for all the setbacks of a turn, so that nobody has to guess why standing and fear fell.</summary>
    void TellSetbacks()
    {
        if (quiet) return;
        foreach (var h in Alive.Where(h => shaken.ContainsKey(h.Seat)))
        {
            double fame = Math.Round(shamed.GetValueOrDefault(h.Seat)), fear = Math.Round(shaken[h.Seat]); if (fame + fear == 0) continue;
            Tell(h, NewsKind.Bad, (fame == 0 ? $"After this turn's setbacks, every Color fears you {fear:0} less." : $"This turn's setbacks cost you {fame:0} standing in all" + (fear == 0 ? "." : $", and every Color fears you {fear:0} less."))
                + (h.Moods.Any(m => m.Obedience >= Obedience.Striking) ? " People who only feared you stop pretending." : ""), tale: new("setbacks") { Sum = fame });
        }
    }

    /// <summary>What the Senate gives a House on the last turn. The parts stand in Tally.</summary>
    public static double Score(GameState s, House h) => Tally.Of(s, h).Total;

    // ---------------------------------------------------------------- a turn

    /// <summary>Resolves one turn. Illegal orders are dropped, so a faulty or dishonest client can't break the match.</summary>
    public void Resolve(IReadOnlyList<IReadOnlyList<Order>> submitted)
    {
        if (S.Over) return;
        S.Happenings.Clear(); paid.Clear(); shamed.Clear(); shaken.Clear(); infamy.Clear(); bent.Clear(); Survey();
        int many = 0; foreach (var list in submitted) many += list?.Count ?? 0; var orders = new List<(House H, Order O)>(many); paid.EnsureCapacity(many);
        foreach (var h in Alive)
        {
            if (quiet) { var list = submitted[h.Seat]; for (int i = 0; i < list.Count; i++) orders.Add((h, list[i])); continue; }
            var view = View(h.Seat); var ok = new List<Order>();
            // No honest player needs more than this many orders. The limit keeps a broken client from stalling the host.
            foreach (var o in (h.Seat < submitted.Count ? submitted[h.Seat] ?? [] : []).Take(200))
                if (o != null && Checker.Problem(view, ok, o) == null) ok.Add(o);
            orders.AddRange(ok.Select(o => (h, o)));
        }
        Throw(1); // Pay first, using the prices each player was shown.
        foreach (var (h, o) in orders)
        {
            var p = Balance.PriceOf(h, o); paid.Add((o, p));
            h.Credits = Math.Max(0, h.Credits - p.Credits); h.Helium = Math.Max(0, h.Helium - p.Helium); h.Influence = Math.Max(0, h.Influence - p.Influence); Toll(h, o);
        }
        if (!quiet) foreach (var h in S.Houses) h.News.RemoveAll(n => n.Turn < S.Turn - 12);

        Throw(2); AnswerDecisions(orders); Throw(3);
        rng.Shuffle(orders);
        foreach (var (h, o) in orders) if (o.Kind == OrderKind.DeclareWar)
            DeclareWar(h, S.Houses[o.House], o.Choice == Balance.BreakTruce, both: Declares(orders, o.House, h.Seat));
        foreach (var (h, o) in orders) Politics(h, o); Throw(4);
        Fleets(orders); Throw(5);
        March(orders); Throw(6);
        Arrivals(orders); Throw(7);
        TheRising(); Throw(8);
        Praetorians(); Throw(9);
        WholeWorlds(); Throw(10);
        Mornings(); Throw(11);
        Upkeep(); Throw(12);
        Docks(); Throw(13);
        Rests(); Throw(14);
        Claims(); Ranks(); Throw(15);
        Circles(); Throw(16);
        Lancers(); Throw(17);
        BendNews();
        TellSetbacks();
        ScreensEnd(); Throw(18);
        CheckEnd(); Throw(19);
        if (!S.Over) { S.Turn++; Oaths(); NewDecisions(); late = 1; ExpireTruces(); late = 0; }
        S.RngState = rng.State; Count(); Throw(20);
    }
    /// <summary>Brings everything up to date that the end of a turn works out from the map: which docks and stations are open to whom, and what everybody holds. For a match that was only imagined.</summary>
    public void Settle() { Survey(); int next = S.NextId; Docks(); Rests(); Survey(); S.NextId = next; }
    void Survey()
    {
        foreach (var h in S.Houses)
        {
            h.Realm = PlayerView.RealmOf(S, h.Seat); h.Idle = 0;
            foreach (var r in Held(h)) if (r.StrikeEnds >= S.Turn) h.Idle |= 1UL << r.Id;
            h.Cruel.Clear(); foreach (var r in Held(h)) if (r.Cruelty != "" && r.CrueltyEnds >= S.Turn) h.Cruel.Add(r.Id, r.Cruelty);
        }
    }
    void Count()
    {
        if (!quiet) S.History.Add(new(S.Turn, [.. S.Houses.Select(h => h.Seat).Append(Region.Rebels).Select(o => S.Regions.Count(r => r.Owner == o))]) { Standing = [.. S.Houses.Select(h => (int)h.Standing)] });
        Survey();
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
                Order? answer = null; foreach (var (who, x) in orders) if (who == h && x.Kind == OrderKind.Answer && x.Decision == d.Id) { answer = x; break; }
                // In a duel on the same turn one of the two may have died before anybody could settle their quarrel.
                if (d.Key == "quarrel" && (h.Circle.All(p => p.Id != d.Person) || h.Circle.All(p => p.Id != d.Other)))
                {
                    const string gone = "The quarrel in your circle is over, because one of the two is gone."; if (answer != null && Events.Of(d.Key).Options[answer.Choice].Price != default) Refund(h, answer, gone); else Tell(h, NewsKind.Info, gone, tale: Own); continue;
                }
                int choice = answer?.Choice ?? options.Length - 1; var (told, o) = (Events.Of(d.Key).Title, options[choice]);
                // What another House or a discovery brings to the table has news of its own.
                if (!quiet && !Events.Brought(d.Key))
                {
                    string Said(string text) => Events.Fill(text, d, h, seat => NameOf(S.Houses[seat])); string label = Said(o.Label), hint = Said(o.Hint);
                    Tell(h, NewsKind.Info, $"{told}. {(answer == null ? "You gave no answer, so your House did what costs nothing" : "You decided")}: {char.ToLowerInvariant(label[0])}{label[1..]}. {Upper(hint)}.".Replace(" -", " −"), tale: new("choice") { Detail = d.Key, Sum = choice });
                }
                reply = answer; o.Apply(this, h, d); Promise(h, o);
            }
        }
    }

    static bool Declares(List<(House H, Order O)> orders, int by, int on) { foreach (var (h, o) in orders) if (o.Kind == OrderKind.DeclareWar && h.Seat == by && o.House == on) return true; return false; }
    /// <summary>When both sides declare in the same turn, neither is blamed for breaking the peace.</summary>
    void DeclareWar(House a, House b, bool breaks, bool both)
    {
        breaks &= a.Relations[b.Seat] == Relation.Truce; if (a.Relations[b.Seat] != Relation.Peace && !breaks) return; // the other side was faster, or a truce was just signed
        if (breaks) BreakWord(a, b);
        else if (!a.Entitled(b.Seat) && !both) { Shame(a, Balance.WarShame); a.Mood(Color.Gold).AddLoyalty(-Balance.WarGold); }
        string why = quiet ? "" : breaks ? $" breaks its word to {NameOf(b)}. The truce between them is over, and so is the trust of everyone who heard it sworn." : both ? $" and {NameOf(b)} have declared war on each other." : $" has declared war on {NameOf(b)}" + (b.Claiming ? " to stop their claim." : a.Entitled(b.Seat) ? ". They have a just cause." : ", without a just cause.");
        string over = both ? "both" : Talks.Casus(S, a, b, breaks && !a.Human), how = breaks ? "broken" : over switch { "both" or "claim" or "league" or "word" => over, _ => a.Entitled(b.Seat) ? "cause" : "greed" };
        // A person speaks for themselves. A computer House says what it is after.
        if (!quiet && !a.Human && Speech.Say("window Herald", new HashSet<string> { a.Id.ToString().ToLowerInvariant(), over, breaks ? "broken" : over }, a.Seat * 7 + b.Seat, S.Turn) is { } word) why += $" Their herald says: \"{word}\"";
        Begin(a, b, over); a.Cause[b.Seat] = b.Cause[a.Seat] = false;
        a.Relations[b.Seat] = b.Relations[a.Seat] = Relation.War;
        Show(HappeningKind.WarDeclared, NewsKind.War, NameOf(a) + why, attacker: a.Seat, defender: b.Seat, tale: new("") { Detail = how });
    }

    static bool Sits(List<Person> circle, int id, bool atHome = false) { foreach (var p in circle) if (p.Id == id) return !atHome || p.GuestOf < 0; return false; }
    /// <summary>Both sides remember when a war began, and what for.</summary>
    void Begin(House a, House b, string over) { Remember(a); Remember(b); foreach (var f in new[] { a.Feuds[b.Seat], b.Feuds[a.Seat] }) (f.Since, f.Over) = (S.Turn, over); }
    /// <summary>All others close ranks against a House that has outgrown them, and open them again when it has not.</summary>
    void Ranks()
    {
        int now = League.Against(S), before = S.League; if (now == before) return; S.League = now; if (quiet) return;
        if (before >= 0 && S.Houses[before].Alive) TellAll(NewsKind.Politics, $"{NameOf(S.Houses[before])} no longer towers over the others, and the ranks against it open again.", tale: new("league over") { On = before });
        if (now >= 0) TellAll(NewsKind.Politics, $"The other Houses close ranks against {NameOf(S.Houses[now])}. It holds {Held(S.Houses[now]).Count()} provinces, and nobody else holds more than {S.Houses.Where(h => h.Seat != now).Max(h => Held(h).Count())}.", tale: new("league") { On = now, Sum = Held(S.Houses[now]).Count() });
    }

    void Politics(House h, Order o)
    {
        var red = h.Mood(Color.Red);
        switch (o.Kind)
        {
            case OrderKind.Favor:
            {
                var m = h.Mood(o.Color); m.AddLoyalty(Balance.FavorGain(m)); m.Spoiled += Balance.Spoiling;
                h.Mood(Balance.Resents(o.Color)).AddLoyalty(-Balance.Resentment);
                break;
            }
            case OrderKind.Intimidate:
                h.Mood(o.Color).AddFear(Balance.ThreatFear); h.Mood(o.Color).AddLoyalty(-Balance.ThreatHurt);
                if (o.Color == Color.Red) foreach (var r in Held(h)) r.Rising = Math.Min(100, r.Rising + Balance.ThreatRising);
                break;
            case OrderKind.SetQuota: h.Quota = o.Quota; break;
            case OrderKind.Informants:
            {
                int until = S.Turn + Balance.InformantTurns(h);
                h.Watched[o.Region] = until;
                foreach (int l in S.Links(o.Region)) h.Watched[l] = Math.Max(h.Watched[l], until - 2);
                Tell(h, NewsKind.Info, $"Informants report from {Place(o.Region)} and the lands around it.", o.Region, new("informants"));
                break;
            }
            case OrderKind.Crackdown:
            {
                var r = S.Regions[o.Region]; Work(h, r); Flee(r.Id, r.Rising >= Balance.CrackdownFrom ? Balance.CityCrackdown : Balance.CityInnocent);
                red.AddFear(Balance.CrackdownFear);
                if (r.Rising >= Balance.CrackdownFrom) { r.Rising = Math.Max(0, r.Rising - Balance.CrackdownPower(h)); red.AddLoyalty(-Balance.CrackdownHurt); Tell(h, NewsKind.Good, $"The crackdown {Lore.Where(r.Id)} broke several rebel cells.", r.Id, new("crackdown")); }
                else { r.Rising = Math.Min(100, r.Rising + Balance.CrackdownBackfire); red.AddLoyalty(-Balance.BackfireHurt); Tell(h, NewsKind.Bad, $"The crackdown {Lore.Where(r.Id)} found almost nobody guilty. It made rebels of the innocent.", r.Id, new("crackdown") { Won = false }); }
                break;
            }
            case OrderKind.Relief: Work(h, S.Regions[o.Region]); Flee(o.Region, -Balance.CityRelief); S.Regions[o.Region].Rising = Math.Max(0, S.Regions[o.Region].Rising - Balance.ReliefPower); red.AddLoyalty(Balance.ReliefLoyalty); break;
            case OrderKind.Court:
                if (S.Regions[o.Region].Owner == Region.Minor) Court(h, S.Regions[o.Region]);
                else Refund(h, o, $"Someone else won over {Place(o.Region)} before your envoys arrived.");
                break;
            case OrderKind.Parley:
            {
                var r = S.Regions[o.Region]; if (r.Owner != Region.Rebels) { Refund(h, o, $"The rebels {Lore.Where(r.Id)} had already made terms with someone else."); break; }
                if (rng.Chance(Balance.ParleyChance(h))) { r.Owner = h.Seat; r.Rising = 20; r.Troops = Math.Max(2, r.Troops / 2); red.AddLoyalty(Balance.ParleyMood); h.Mood(Color.Gold).AddLoyalty(-Balance.ParleyMood); Show(HappeningKind.Joined, NewsKind.Rising, $"The rebels {Lore.Where(r.Id)} lay down their arms after {NameOf(h)} grants them terms.", r.Id, attacker: h.Seat, defender: Region.Rebels); }
                else Tell(h, NewsKind.Bad, $"The rebels {Lore.Where(r.Id)} heard your terms and did not believe them.", r.Id, new("parley") { Won = false, On = Region.Rebels });
                break;
            }
            case OrderKind.Appoint:
            {
                if (h.Lancer?.Id == o.Person) { Raise(h, h.Lancer, o.Office); break; }
                var p = h.Circle.Find(x => x.Id == o.Person); if (p == null || p.Office == o.Office) break;
                var old = h.Circle.Find(x => x.Office == o.Office); var vacated = p.Office; if (old != null) Bind(h, p.Id, old.Id, Balance.Swapped(p, old), Balance.SwappedWhy(p, old));
                p.AddLoyalty(Balance.AppointMood(p, o.Office)); p.Office = o.Office;
                if (old != null)
                {
                    old.AddLoyalty(Balance.DisplacedMood(old, o.Office, vacated)); old.Office = vacated;
                }
                Tell(h, NewsKind.Politics, $"{p.Name} is now your {o.Office}." + (old != null ? $" {old.Name} becomes {vacated}." : ""), tale: new("appoint") { Who = p.Name, Whom = old?.Name ?? "", Detail = o.Office.ToString().ToLowerInvariant() });
                break;
            }
            case OrderKind.Reward:
                if (!Sits(h.Circle, o.Person) && h.Lancer?.Id != o.Person) { Refund(h, o, "The person you meant to reward is no longer with you."); break; }
                foreach (var p in h.Everyone) { p.AddLoyalty(Balance.RewardMood(p, p.Id == o.Person)); if (p.Id != o.Person) Bind(h, p.Id, o.Person, Balance.WatchedReward(p)); }
                break;
            case OrderKind.Suborn:
                if (Sits(S.Houses[o.House].Circle, o.Person, atHome: true)) Suborn(h, S.Houses[o.House], o.Person);
                else Refund(h, o, "The person you meant to bribe is no longer there.");
                break;
            case OrderKind.OfferTruce or OrderKind.Duel when h.Relations[o.House] == Relation.Truce:
                Refund(h, o, $"The truce with {NameOf(S.Houses[o.House])} was faster than your {(o.Kind == OrderKind.Duel ? "challenge" : "offer")}."); break;
            case OrderKind.Duel:
                S.Houses[o.House].Decisions.Add(new Decision { Id = S.NextId++, Key = o.Choice == Balance.ToAYield ? "yield" : "duel", FromHouse = h.Seat });
                h.DuelReady = S.Turn + Balance.RestTurns(pace); (h.Stances, h.Mercy) = (o.Stances, o.Mercy);
                Tell(h, NewsKind.Politics, $"Your challenge has reached {NameOf(S.Houses[o.House])}.", tale: new("challenge") { On = o.House });
                break;
            case OrderKind.Sell: h.Credits += o.Amount * Balance.SellPrice(h); break;
            case OrderKind.Buy: h.Helium += o.Amount; break;
            case OrderKind.OfferTruce:
                Remember(h); h.Feuds[o.House].Asked = S.Turn; S.Houses[o.House].Decisions.Add(new Decision { Id = S.NextId++, Key = "truce", FromHouse = h.Seat });
                Tell(h, NewsKind.Politics, $"Your offer of a truce has reached {NameOf(S.Houses[o.House])}.", tale: new("truce sent") { On = o.House });
                break;
            case OrderKind.Reform:
            {
                var info = Lore.Reform(o.Key); h.Reforms.Add(o.Key);
                foreach (var (c, l) in info.Effects) h.Mood(c).AddLoyalty(l);
                if (o.Key == "sky") foreach (var r in Held(h)) r.Rising *= Balance.SkyShare;
                if (o.Key == "lungs") foreach (var r in Held(h)) r.Rising = Math.Max(0, r.Rising - Balance.LungsRelief);
                TellAll(NewsKind.Politics, $"{NameOf(h)} proclaims a reform: {info.Name}.", tale: new("reform") { By = h.Seat, Detail = o.Key });
                break;
            }
            case OrderKind.Triumph or OrderKind.Docks or OrderKind.Screens: Crown(h, o); break;
            case OrderKind.PressClaim:
                h.Claiming = true; h.ClaimTurns = -1; // the turn of the claim itself does not count
                foreach (var other in Alive)
                {
                    if (other == h) continue; other.Cause[h.Seat] = true;
                    // Otherwise a House could sign a truce and then claim the seat with nobody allowed to stop it.
                    if (h.Relations[other.Seat] == Relation.Truce) h.Relations[other.Seat] = other.Relations[h.Seat] = Relation.Peace;
                }
                Show(HappeningKind.Claimed, NewsKind.Politics, $"{NameOf(h)} claims {Lore.Prize(S.Regions.Count)}. It will be theirs in {Balance.ClaimHold(S.Config, S.Scepter == h.Seat)} turns unless someone stops it. Every truce with them is void.", Lore.Throne(S.Regions.Count), attacker: h.Seat, tale: new("") { Sum = Balance.ClaimHold(S.Config, S.Scepter == h.Seat) });
                break;
            default: Realm(h, o); break;
        }
    }

    /// <summary>Relief or a crackdown ends a strike at once.</summary>
    void Work(House h, Region r) { if (h.Strikes(r.Id)) { r.StrikeEnds = 0; h.Idle &= ~(1UL << r.Id); Tell(h, NewsKind.Good, $"The strike {Lore.Where(r.Id)} is over.", r.Id, new("strike over")); } }

    void Court(House h, Region r)
    {
        if (r.Owner != Region.Minor) return;
        r.Favor[h.Seat] += Balance.CourtGain(h, r.Id); bool won = r.Favor[h.Seat] >= Balance.CourtGoal;
        for (int i = 0; i < r.Favor.Length; i++) if (i != h.Seat && r.Favor[i] > 0)
        {
            r.Favor[i] = Math.Max(0, r.Favor[i] - Balance.CourtRivalry);
            if (!won) Tell(S.Houses[i], NewsKind.Info, $"Envoys of another House were seen {Lore.Where(r.Id)}. Your trust with {Lore.Holder(r.Id)} falls to {r.Favor[i]:0}.", r.Id, new("envoys"));
        }
        if (!won) return;
        r.Owner = h.Seat; Array.Clear(r.Favor); Honor(h, Balance.CourtFame);
        if (r.Id == Lore.Citadel) S.Scepter = h.Seat;
        Show(HappeningKind.Joined, NewsKind.Politics, r.Id == Lore.Citadel ? $"The Praetorian Guard lowers its weapons. {Upper(Place(r.Id))} opens its gates to {NameOf(h)}, and the Senate hands them the Dawn Scepter." : r.Id == Lore.SouthernIce ? $"The clans of the ice swear themselves to {NameOf(h)}. {Upper(Place(r.Id))} is theirs without a fight." : $"{Lore.Holder(r.Id)}, the minor House that holds {Place(r.Id)}, kneels to {NameOf(h)}.", r.Id, attacker: h.Seat, defender: Region.Minor);
    }

    void Suborn(House h, House target, int person)
    {
        var p = target.Circle.Find(x => x.Id == person); if (p == null) return;
        int cunning = Balance.Cunning(h.Circle), guard = Balance.Cunning(target.Circle);
        p.AddLoyalty(-Balance.BribePower(cunning, guard));
        if (!rng.Chance(Balance.BribeCaught(h.Id, cunning, guard, target.Has("quality"))))
        {
            Tell(h, NewsKind.Info, p.Loyalty < (p.Trait == Trait.Devoted ? 5 : 30) ? $"{p.Name} took your bribe, and is close to breaking." : $"{p.Name} took your bribe and said nothing.", tale: new("bribe") { On = target.Seat, Who = p.Name });
            Tell(target, NewsKind.Bad, $"Someone has bribed {p.Name}, who trusts you less now. Nobody can say who paid.", tale: new("bribed") { Who = p.Name }); return;
        }
        double before = h.Standing; Shame(h, Balance.BribeShame); target.Cause[h.Seat] = true; Blood(h, target, Balance.BloodBribe, $"You were caught bribing {p.Name}.", $"They were caught bribing {p.Name}.");
        Tell(h, NewsKind.Bad, $"{p.Name} took your bribe, but your agents were caught. It costs you {before - h.Standing:0} standing, and {NameOf(target)} has a just cause for war.", tale: new("bribe") { Won = false, On = target.Seat, Who = p.Name, Sum = Math.Round(before - h.Standing) });
        Tell(target, NewsKind.Politics, $"{NameOf(h)} was caught bribing {p.Name}. You have a just cause for war.", tale: new("bribed") { Won = false, By = h.Seat, Who = p.Name });
    }

    // ---------------------------------------------------------------- duels and truces

    public void RefuseDuel(int challenger, int defender)
    {
        House a = S.Houses[challenger], b = S.Houses[defender];
        if (!a.Alive || !b.Alive) return;
        Shame(b, Balance.RefusalShame(b.Id)); Honor(a, Balance.RefusalFame); a.Cause[defender] = true;
        Show(HappeningKind.Duel, NewsKind.Politics, $"{NameOf(b)} refuses to duel {NameOf(a)}. People will remember.", attacker: a.Seat, defender: b.Seat, tale: new("") { Detail = "refused" });
    }
    public void AcceptTruce(int from, int to)
    {
        House a = S.Houses[from], b = S.Houses[to];
        if (!a.Alive || !b.Alive || a.Relations[to] != Relation.War) return;
        if (a.Claiming || b.Claiming) { NoTruce(a, b); return; }
        int ends = S.Turn + Balance.TruceTurns(S.Config.Turns);
        a.Relations[to] = b.Relations[from] = Relation.Truce; a.TruceEnds[to] = b.TruceEnds[from] = ends; Blood(a, b, -Balance.BloodTruce);
        Show(HappeningKind.Truce, NewsKind.Politics, $"{NameOf(a)} and {NameOf(b)} agree to a truce {(ends > S.Config.Turns ? "for the rest of the match" : $"until turn {ends}")}.", attacker: from, defender: to, tale: new("") { Sum = ends });
    }
    void NoTruce(House a, House b) { foreach (var (h, o) in new[] { (a, b), (b, a) }) Tell(h, NewsKind.War, $"No truce between {NameOf(a)} and {NameOf(b)}. One of them has made a claim.", tale: new("truce void") { On = o.Seat }); }
    public void RefuseTruce(int from, int to) => Tell(S.Houses[from], NewsKind.War, $"{NameOf(S.Houses[to])} refuses your truce.", tale: new("truce refused") { On = to });

    void ExpireTruces()
    {
        foreach (var h in S.Houses) for (int i = 0; i < h.Relations.Length; i++)
            if (h.Relations[i] == Relation.Truce && S.Turn >= h.TruceEnds[i])
            {
                h.Relations[i] = Relation.Peace; if (i < h.Feuds.Length) h.Feuds[i].Kept++; GuestsGoHome(h, S.Houses[i]);
                Tell(h, NewsKind.Politics, $"Your truce with {NameOf(S.Houses[i])} has run out. An uneasy peace remains.", tale: new("truce over") { On = i });
            }
    }

    // ---------------------------------------------------------------- war

    void March(List<(House H, Order O)> orders)
    {
        // A fleet that was beaten or driven off this turn has nothing left to drop legions from.
        bool Lost(House h, Order o) => o.Kind == OrderKind.IronRain && (h.RainReady > S.Turn || h.Orbit != Lore.Regions[o.Region].World);
        foreach (var (h, o) in orders) if (Lost(h, o)) Refund(h, o, $"The Iron Rain on {Place(o.Region)} is called off, because your fleet was beaten first.");
        // The clans of the ice can leave a House before its armies move. Then these legions are gone too.
        var moves = new List<(House H, Order O)>(); foreach (var x in orders) if (x.O.Kind is OrderKind.March or OrderKind.IronRain && S.Regions[x.O.From].Owner == x.H.Seat && !Lost(x.H, x.O)) moves.Add(x);
        foreach (var (h, o) in moves)
        {
            S.Regions[o.From].Troops -= o.Amount;
            // The fleet has to refit even when the target joined or made peace before the first ship arrived.
            if (o.Kind == OrderKind.IronRain) h.RainReady = S.Turn + Balance.RestTurns(pace);
        }
        foreach (var (h, o) in moves) if (S.Regions[o.Region].Owner == h.Seat) S.Regions[o.Region].Troops += o.Amount;
        // Columns sent to the same place by the same House fight as one army.
        var attacks = new List<(House H, int Region, List<Order> Columns)>();
        foreach (var (h, o) in moves) if (S.Regions[o.Region].Owner != h.Seat) { int i = 0; while (i < attacks.Count && (attacks[i].H != h || attacks[i].Region != o.Region)) i++; if (i == attacks.Count) attacks.Add((h, o.Region, [])); attacks[i].Columns.Add(o); }
        foreach (var (h, region, columns) in attacks) Battle(h, S.Regions[region], columns);
    }

    /// <summary>
    /// Fleets on their way to another world. Whoever arrives over a world where an enemy fleet lies has to beat it first. The beaten one needs time to refit, and leaves that world if its House has land elsewhere.
    /// </summary>
    void Fleets(List<(House H, Order O)> orders)
    {
        foreach (var (h, o) in orders) if (o.Kind == OrderKind.Fleet) Sail(h, o);
    }
    void Sail(House h, Order o)
    {
        static int Port(World w) => Lore.Regions.First(r => r.World == w).Id;
        string world = Lore.Of(o.World).InText; World home = h.Orbit; if (h.RainReady > S.Turn) { Refund(h, o, $"The orders of your fleet over {world} are void, because it was beaten first."); return; }
        if (home == o.World) { Ambush(h, o); return; }
        int from = Port(home), to = Port(o.World);
        var foe = Alive.Where(x => x.Orbit == o.World && h.Relations[x.Seat] == Relation.War).OrderBy(x => Balance.FleetChance(h.Circle, x.Circle, h.Prizes - x.Prizes)).FirstOrDefault();
        if (foe == null) { h.Orbit = o.World; Show(HappeningKind.Fleet, NewsKind.War, $"The fleet of {NameOf(h)} takes up its place over {world}.", to, from, h.Seat); return; }
        bool won = Clash(h, foe, o); if (won) h.Orbit = o.World;
    }

    void Battle(House a, Region r, List<Order> columns)
    {
        Throw(100 + r.Id); int n = columns.Sum(o => o.Amount);
        bool rain = columns.Any(o => o.Kind == OrderKind.IronRain);
        if (r.Owner == a.Seat) { r.Troops += n; return; }
        var d = r.Owner >= 0 ? S.Houses[r.Owner] : null;
        // Peace may have been agreed while the column was on the road.
        if (d != null && a.Relations[d.Seat] != Relation.War) { ReturnHome(a, columns); Tell(a, NewsKind.Info, $"{Legions(n)} turned back from {Place(r.Id)}. {NameOf(d)} holds it, and you are not at war with them.", r.Id, new("turned back") { On = d.Seat }); return; }

        double quality = Balance.TroopQuality(a);
        double ap = columns.Sum(o => o.Amount * (o.Kind == OrderKind.IronRain ? Balance.RainBonus : 1)) * quality * rng.Range(Balance.WorstLuck, Balance.BestLuck);
        double dp = Balance.DefensePower(r.Troops, r.Forts, d == null ? 1 : Balance.TroopQuality(d) * Balance.LastStand(Held(d).Count()) * Balance.HomeGround(d.Id)) * rng.Range(Balance.WorstLuck, Balance.BestLuck);
        int oldOwner = r.Owner;
        // The fleet comes first, then the column with the most legions.
        int[] from = quiet ? [] : columns.OrderByDescending(o => o.Kind == OrderKind.IronRain).ThenByDescending(o => o.Amount).Select(o => o.From).Distinct().ToArray();
        string defender = quiet ? "" : Lore.OwnerName(S, r.Owner, r.Id), start = quiet ? "" : Place(from[0]), all = quiet ? "" : from.Length == 1 ? start : $"{string.Join(", ", from[..^1].Select(Place))} and {Place(from[^1])},";
        string how = quiet ? "" : rain ? $"An Iron Rain from {start} falls on {Place(r.Id)}: {NameOf(a)}" : $"Battle at {Place(r.Id)}: {NameOf(a)} attacks from {all} and";
        int guard = r.Troops; string walls = quiet || r.Forts == 0 ? "" : r.Forts == 1 ? " and a fort" : $" and {r.Forts} forts";
        // Everyone hears who won. Only the two sides learn the numbers.
        void Report(bool won, string text, int fell, int lost, string rest = "")
        {
            if (quiet) return;
            Show(rain ? HappeningKind.IronRain : HappeningKind.Battle, NewsKind.War, text, r.Id, from[0], a.Seat, oldOwner, won, from.Skip(1).Aggregate(0UL, (bits, f) => bits | 1UL << f));
            Tell(a, won ? NewsKind.Good : NewsKind.Bad, $"You sent {Legions(n)} against {(guard == 0 ? "an empty province" : walls == "" ? $"{guard}" : Legions(guard))}{(guard == 0 ? walls.Replace("and", "with") : walls)}, and lost {fell}.{(won ? "" : $" The defeat costs you {Balance.Shame(a.Id, Balance.DefeatShame):0.#} standing and {Balance.DefeatGray:0} Gray loyalty.")}", r.Id, Own);
            if (d != null) Tell(d, won ? NewsKind.Bad : NewsKind.Good, guard == 0 ? $"You had no legions there. {Legions(n)} marched in." : $"You had {Legions(guard)}{walls} against {n}, and lost {lost}.{rest}", r.Id, Own);
        }
        if (a.Holder(Office.Imperator)?.Trait == Trait.Ruthless) r.Rising = Math.Min(100, r.Rising + 6);
        if (ap > dp)
        {
            int left = Balance.Survivors(n, ap, dp);
            var refuge = d == null ? null : S.Links(r.Id).Select(i => S.Regions[i]).FirstOrDefault(x => x.Owner == d.Seat);
            int retreat = refuge == null ? 0 : (int)(r.Troops * .3);
            r.Owner = a.Seat; r.Troops = left; r.Forts = Math.Max(0, r.Forts - 1); r.StrikeEnds = 0; Array.Clear(r.Favor);
            bool scepter = r.Id == Lore.Citadel && d != null && S.Scepter == d.Seat; if (scepter) S.Scepter = a.Seat;
            Report(true, $"{how} takes it from {defender}{(scepter ? ", and the Dawn Scepter with it" : "")}.", n - left, guard - retreat, retreat == 0 ? "" : $" {(retreat == 1 ? "One" : $"The other {retreat}")} escaped to {Place(refuge!.Id)}.");
            if (oldOwner == Region.Rebels) { r.Rising = 35; Honor(a, Balance.ReturnFame); a.Mood(Color.Red).AddFear(10); a.Mood(Color.Red).AddLoyalty(-6); }
            else if (d == null) { Shame(a, Balance.MinorShame); a.Mood(Color.Gold).AddLoyalty(-Balance.MinorGold); r.Rising = Math.Min(100, r.Rising + Balance.ConquestRising); }
            else
            {
                bool seat = r.Id == Lore.Throne(S.Regions.Count), crown = seat && d.Claiming; string place = Place(r.Id);
                Blood(a, d, (seat || Balance.Capital(r.Id) ? Balance.BloodCity : Balance.BloodLand) + (crown ? Balance.BloodClaim : 0), crown ? $"You took {place} from them, and their claim with it." : $"You took {place} from them on turn {S.Turn}.", crown ? $"They took {place} from you, and your claim with it." : $"They took {place} from you on turn {S.Turn}.");
                Honor(a, Balance.VictoryFame); Shame(d, Balance.LossShame); r.Rising = Math.Min(100, r.Rising + Balance.ConquestRising); FearBreaks(d, r.Id == Lore.Throne(S.Regions.Count) ? 2 * Balance.LossFear : Balance.LossFear);
                if (refuge != null) refuge.Troops += retreat;
            }
            Victorious(a, r);
        }
        else
        {
            r.Troops = Math.Max(1, (int)Math.Round(r.Troops * (1 - .5 * ap / dp)));
            int back = Balance.Returning(n); ReturnHome(a, columns, back);
            Report(false, $"{how} is thrown back by {defender}.", n - back, guard - r.Troops);
            Shame(a, Balance.DefeatShame); a.Mood(Color.Gray).AddLoyalty(-Balance.DefeatGray);
            if (d != null) Honor(d, Balance.DefenseFame);
        }
    }
    /// <summary>New legions and buildings are ready after the battles, so every garrison fights as it was seen when the orders were given.</summary>
    void Arrivals(List<(House H, Order O)> orders)
    {
        foreach (var (h, o) in orders)
        {
            if (o.Kind is not (OrderKind.Recruit or OrderKind.Build)) continue; var r = S.Regions[o.Region];
            if (o.Key == "obsidians" && r.Owner == h.Seat && S.TruthTold && !h.Freed) Refund(h, o, "The clans have heard the truth, and nobody came down from the ice.");
            else if (r.Owner != h.Seat) Refund(h, o, $"You lost {Place(r.Id)} before the {(o.Kind == OrderKind.Recruit ? "new legions were" : "building was")} ready.");
            else if (o.Key == "obsidians") RaiseObsidians(h);
            else if (o.Kind == OrderKind.Recruit) r.Troops += o.Amount;
            else if (o.Works == Works.Forts) r.Forts++; else if (o.Works == Works.Mines) r.Mines++; else r.Markets++;
        }
    }
    static string Upper(string text) => char.ToUpperInvariant(text[0]) + text[1..];
    static string Legions(int n) => n == 1 ? "1 legion" : $"{n} legions";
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
        bool claim = false; Span<int> held = stackalloc int[S.Houses.Count]; foreach (var h in S.Houses) { claim |= h.Claiming; held[h.Seat] = Held(h).Count(); }
        ulong rebels = PlayerView.RealmOf(S, Region.Rebels); int easy = Balance.EasyRule(S.Config);
        foreach (var r in S.Regions)
        {
            if ((rebels >> r.Id & 1) != 0) { r.Rising = 100; if (rng.Chance(.35 * pace)) r.Troops++; continue; }
            var h = r.Owner >= 0 ? S.Houses[r.Owner] : null;
            int near = 0; foreach (int l in S.Links(r.Id)) if ((rebels >> l & 1) != 0) near++;
            double g = Balance.RisingSum(h, r.Id, h == null ? 0 : held[h.Seat], easy, (double)S.Turn / S.Config.Turns, S.RisingPublic, claim, near, S.Base >= 0, S.Rumor);
            r.Rising = Math.Clamp(r.Rising + g * pace, 0, 100);
        }
        foreach (var r in S.Regions)
            if ((rebels >> r.Id & 1) == 0 && r.Rising >= Balance.UprisingFrom && rng.Chance((r.Rising - 50) / 90 * pace)) Uprising(r);
        if (!S.RisingPublic && (S.Regions.Any(r => r.Owner == Region.Rebels) || S.Turn > S.Config.Turns * .6))
        {
            S.RisingPublic = true;
            TellAll(NewsKind.Rising, $"A pirate broadcast fills every screen of the Society. The Rising is no longer hidden. If it holds {Balance.RebelLimit(S.Config)} provinces, every House loses.", tale: new("public") { By = Region.Rebels, Sum = Balance.RebelLimit(S.Config) });
        }
        Bury(); MineScandals(); HiddenCity();
    }

    void Uprising(Region r)
    {
        var h = r.Owner >= 0 ? S.Houses[r.Owner] : null;
        // Nobody asks the Reds of a minor House how they feel, so it is anyone's guess.
        var mood = Balance.UprisingMood(r.Rising, h?.Mood(Color.Red).Loyalty ?? rng.Range(30, 75));
        void Rise(string text, bool success) => Show(HappeningKind.Uprising, NewsKind.Rising, text, r.Id, attacker: Region.Rebels, defender: h?.Seat ?? Region.Minor, success: success, mood: mood);
        if (mood == Rules.Uprising.Strike)
        {
            r.StrikeEnds = S.Turn + Balance.StrikeTurns; r.Rising = Balance.UprisingFrom - 20;
            Rise($"The people {Lore.Where(r.Id)} put down their tools. Nobody works there until turn {r.StrikeEnds + 1}, unless somebody listens.", true); return;
        }
        int force = (int)Math.Round(r.Rising / 11) + rng.Int(4);
        double rebels = force * rng.Range(.85, 1.15), guards = (r.Troops + .5) * (1 + .1 * r.Forts) * (h == null ? 1 : .55 + .45 * h.Mood(Color.Gray).Output) * rng.Range(.85, 1.15);
        if (mood == Rules.Uprising.Raid)
        {
            r.Rising = Balance.UprisingFrom - 20; bool loot = rebels > guards; int fallen = Math.Min(r.Troops - 1, 2); r.Troops -= Math.Max(0, fallen);
            Rise(loot ? $"Masked raiders plunder the stores {Lore.Where(r.Id)} and vanish into the tunnels." : $"Masked raiders come for the stores {Lore.Where(r.Id)}. The garrison drives them off.", loot);
            if (h == null || !loot) return;
            double helium = Math.Round(Math.Min(h.Helium, Balance.RaidHelium)), credits = Math.Round(Math.Min(h.Credits, Balance.RaidCredits)); h.Helium -= helium; h.Credits -= credits;
            Tell(h, NewsKind.Bad, $"The raid {Lore.Where(r.Id)} cost you {helium:0} helium-3 and {credits:0} credits. A larger garrison would have stopped it.", r.Id, Own); return;
        }
        if (rebels > guards)
        {
            r.Owner = Region.Rebels; r.Troops = Math.Max(3, (int)(force * .7)); r.Rising = 100; r.StrikeEnds = 0; Array.Clear(r.Favor); bool scepter = r.Id == Lore.Citadel && S.Scepter >= 0; if (scepter) S.Scepter = -1;
            Rise($"The Rising takes {Place(r.Id)}. The garrison is overrun, and nobody with a golden Sigil is seen alive there again." + (scepter ? " The Dawn Scepter is lost." : ""), true);
            if (h != null) { Shame(h, Balance.UprisingShame); FearBreaks(h, Balance.LossFear); h.Mood(Color.Gold).AddLoyalty(-Balance.MassacreHurt); h.Mood(Color.Silver).AddLoyalty(-Balance.MassacreHurt); }
        }
        else
        {
            r.Troops = Math.Max(1, r.Troops - (int)Math.Round(force * .35)); r.Rising = 30;
            Rise($"An uprising {Lore.Where(r.Id)} is put down.", false); Flee(r.Id, Balance.CityUprising);
            if (h != null) { h.Mood(Color.Red).AddFear(10); h.Mood(Color.Red).AddLoyalty(-5); }
        }
    }

    // ---------------------------------------------------------------- end of turn

    void WholeWorlds()
    {
        foreach (var h in S.Houses)
        {
            if (quiet) { Ruled(h); continue; }
            var now = Lore.WorldsIn(S.Regions.Count).Where(w => S.Regions.Where(r => Lore.Regions[r.Id].World == w).All(r => r.Owner == h.Seat)).ToList();
            foreach (var w in now.Except(h.Worlds)) Show(HappeningKind.WorldTaken, NewsKind.Politics, $"{NameOf(h)} now holds every province of {Lore.Of(w).InText}.", S.Regions.First(r => Lore.Regions[r.Id].World == w).Id, attacker: h.Seat);
            foreach (var w in h.Worlds.Except(now)) if (h.Alive) Tell(h, NewsKind.Bad, $"You no longer hold every province of {Lore.Of(w).Name}. Its bonus is gone.", tale: new("world lost") { From = S.Regions.First(r => Lore.Regions[r.Id].World == w).Id });
            h.Worlds = now;
        }
    }

    /// <summary>The same without a word: which worlds this House holds alone, in the order of the provinces.</summary>
    void Ruled(House h)
    {
        h.Worlds.Clear(); for (int i = 0; i < S.Regions.Count;) { var w = Lore.Regions[i].World; bool all = true; for (; i < S.Regions.Count && Lore.Regions[i].World == w; i++) all &= S.Regions[i].Owner == h.Seat; if (all) h.Worlds.Add(w); }
    }

    void Upkeep()
    {
        int person = 0; foreach (var h in Alive) if (h.Human) person = Math.Max(person, Held(h).Count());
        foreach (var h in Alive)
        {
            var inc = Balance.IncomeOf(S, h, pace);
            double edge = h.Human ? 1 : Level.Of(S).Edge(person > 0 ? (double)person / Math.Max(1, Held(h).Count()) : Level.NobodyLeads);
            h.Credits += inc.Credits * edge - inc.Upkeep; h.Helium += inc.Helium * edge; h.Influence += inc.Influence * edge;
            if (h.Credits < 0)
            {
                int leave = Balance.Deserters(-h.Credits);
                h.Credits = 0; h.Mood(Color.Gray).AddLoyalty(-Balance.UnpaidHurt); int gone = 0;
                for (int i = 0; i < leave; i++) if (Held(h).MaxBy(r => r.Troops) is { Troops: > 1 } big) { big.Troops--; gone++; }
                Tell(h, NewsKind.Bad, "You could not pay your legions. " + (gone == 0 ? "" : gone == 1 ? "One has gone home. " : $"{gone} have gone home. ") + "Your Grays will not forget it.", tale: new("unpaid") { Sum = gone });
            }
            foreach (var m in h.Moods)
            {
                m.AddFear(-Balance.FearFade(pace));
                m.AddLoyalty(Balance.LoyaltyDrift(h, m, pace));
                m.Spoiled = Math.Max(0, m.Spoiled - .12 * pace);
            }
            h.Mood(Color.Red).AddLoyalty(Balance.QuotaMood(h.Quota, pace));
            if (h.Relations.Contains(Relation.War)) for (int c = 0; c < h.Moods.Length; c++) if (Balance.TiresOfWar((Color)c)) h.Moods[c].AddLoyalty(-Balance.WarWeariness(pace));
            Honor(h, Balance.StandingDrift(h, S.Regions[Lore.Throne(S.Regions.Count)].Owner == h.Seat, pace));
        }
    }

    void Circles()
    {
        foreach (var h in Alive)
        {
            AgeTies(h);
            // Whoever takes the place of a traitor comes later.
            foreach (var p in h.Circle.ToArray())
            {
                if (p.GuestOf >= 0) continue;
                p.AddLoyalty(Balance.OfficeDrift(h.Id, p, pace)); p.AddLoyalty(Balance.Patience(p, pace)); p.AddLoyalty(Balance.TieDrift(h.Id, h.Ties, p.Id, pace));
                if (Balance.MayBetray(p) && rng.Chance(Balance.BetrayalChance(pace))) Betray(h, p);
            }
        }
        GuestsAndGrudges(); Feuds();
    }

    void Betray(House h, Person p)
    {
        var rival = Alive.Where(o => o != h).OrderByDescending(o => h.Relations[o.Seat] == Relation.War).ThenByDescending(o => o.Standing).FirstOrDefault();
        string text, cost = ""; int along = 0;
        if (p.Office == Office.Imperator)
        {
            var r = Held(h).MaxBy(x => x.Troops)!; int lost = r.Troops / 2; r.Troops -= lost; along = lost;
            text = $"{p.Name}, Imperator of {NameOf(h)}, deserts" + (lost > 1 ? $" and takes {lost} legions along." : lost == 1 ? " and takes a legion along." : ".");
            if (lost > 0 && rival != null && Nearest(rival, r.Id) is { } camp) { camp.Troops += lost; text += $" They now march for {NameOf(rival)}."; }
        }
        else if (p.Office == Office.Politico)
        {
            double lost = Math.Round(h.Influence * .5); h.Influence -= lost; if (lost > 0) cost = $"That costs you {lost:0} influence. ";
            if (rival != null) { rival.Influence += lost; foreach (var r in Held(h)) rival.Watched[r.Id] = S.Turn + 8; cost += $"{NameOf(rival)} will see into your provinces for 8 turns. "; }
            text = $"{p.Name}, Politico of {NameOf(h)}, sells every secret of the House" + (rival != null ? $" to {NameOf(rival)}." : ".");
        }
        else { Shame(h, Balance.HeirShame); h.Mood(Color.Gold).AddLoyalty(-Balance.HeirGold); cost = $"Your Golds lose {Balance.HeirGold} loyalty. "; text = $"{p.Name}, Heir of {NameOf(h)}, denounces the House in public."; }
        Show(HappeningKind.Betrayal, NewsKind.Politics, text, attacker: p.Office == Office.Heir || rival == null ? -1 : rival.Seat, defender: h.Seat, tale: new("") { Detail = p.Office.ToString().ToLowerInvariant(), Who = p.Name, Sum = along });
        Tell(h, NewsKind.Bad, $"{cost}The loyalty of {p.Name.Split(' ')[0]} had fallen to {p.Loyalty:0}.", tale: Own);
        Replace(h, p, dead: false);
    }

    void Replace(House h, Person p, bool dead = true)
    {
        Mourn(h, p, dead); if (h.Lancer is { } waiting) { StepIn(h, waiting, p); Remember(h); return; }
        // Named before the old one is gone, so that nobody is followed by their own name. A lancer from a smaller House takes the place, and keeps the name of their family.
        var next = NewPerson($"{FreshName(h)} au {rng.Pick(Lore.Families)}", h.Id, p.Office); h.Circle.Remove(p); h.Circle.Add(next);
        Tell(h, NewsKind.Politics, $"{next.Name} has been your lancer for years, and now swears a new oath as your {next.Office}.", tale: Own); Remember(h);
    }

    void Claims()
    {
        foreach (var h in S.Houses)
        {
            if (h.Alive && !Held(h).Any()) Fall(h);
            if (!h.Claiming) continue;
            // Standing and Gold support are needed to begin a claim. Only land is needed to keep it.
            if (S.Regions[Lore.Throne(S.Regions.Count)].Owner == h.Seat && Held(h).Count() >= Balance.ClaimRegions(S.Config)) { h.ClaimTurns++; continue; }
            Shame(h, Balance.ClaimFall(h.ClaimTurns)); h.Claiming = false; h.ClaimTurns = 0; FearBreaks(h, Balance.LossFear);
            Show(HappeningKind.Claimed, NewsKind.Politics, $"The claim of {NameOf(h)} has collapsed.", Lore.Throne(S.Regions.Count), attacker: h.Seat, success: false);
        }
    }

    void Fall(House h)
    {
        h.Alive = false; h.Claiming = false; h.Decisions.Clear(); h.Worlds.Clear();
        // The survivors are no longer at war with anyone here, and stop paying for it.
        foreach (var g in Guests(h)) Release(h, g.From, g.Who, kindly: false);
        foreach (var o in S.Houses) { o.Relations[h.Seat] = h.Relations[o.Seat] = Relation.Peace; o.Decisions.RemoveAll(d => d.FromHouse == h.Seat); }
        Show(HappeningKind.Fallen, NewsKind.War, $"{NameOf(h)} has lost its last province and falls.", defender: h.Seat);
    }

    void CheckEnd()
    {
        void End(Outcome o, int winner, string text) { S.Outcome = o; S.Winner = winner; TellAll(NewsKind.Politics, text, tale: new("end") { By = winner >= 0 ? winner : Region.Rebels, Detail = o.ToString().ToLowerInvariant() }); }
        var alive = Alive.ToList();
        if (S.Regions.Count(r => r.Owner == Region.Rebels) >= Balance.RebelLimit(S.Config) || alive.Count == 0) { End(Outcome.Rising, -1, S.Config.Map == MapSize.Mars ? "Mars belongs to the Rising. The Houses are finished here." : "World after world belongs to the Rising. The age of the Houses is over."); return; }
        var done = alive.Where(h => h.Claiming && h.ClaimTurns >= Balance.ClaimHold(S.Config, S.Scepter == h.Seat)).OrderByDescending(h => Score(S, h)).FirstOrDefault();
        if (done != null) { End(Outcome.Claim, done.Seat, S.Config.Map == MapSize.Mars ? $"{NameOf(done)} has held Agea against everyone who came for it. Mars has a new ArchGovernor."
            : $"{NameOf(done)} has held the Citadel against everyone who came for it. The Society has a new Sovereign."); return; }
        if (alive.Count == 1) { End(Outcome.Conquest, alive[0].Seat, $"{NameOf(alive[0])} has no rivals left. Nobody is left to dispute {Lore.Prize(S.Regions.Count)}."); return; }
        if (S.Turn < S.Config.Turns) return;
        var best = alive.OrderByDescending(h => Score(S, h)).ThenByDescending(h => h.Standing).ThenBy(h => h.Seat).First();
        End(Outcome.Standing, best.Seat, $"The Senate will wait no longer. It names {NameOf(best)} first among the Houses, and hails them as the next {Lore.Title(S.Regions.Count)}.");
    }

    readonly List<EventInfo> pool = [];
    void NewDecisions()
    {
        foreach (var h in Alive)
        {
            // Whoever has informants near the base may find it. The answer is given the turn after.
            if (S.Base >= 0 && h.Watched[S.Base] >= S.Turn && rng.Chance(Balance.CityFind(S.Rumor) * pace)) { h.Decisions.Add(new Decision { Id = S.NextId++, Key = S.Rumor >= Balance.Town ? "refuge" : "base", Region = S.Base }); continue; }
            if (h.Decisions.Count > 0 || Recalls(h) || !rng.Chance(.36 * Math.Max(1, pace))) continue;
            pool.Clear(); foreach (var e in Events.All) if (!Events.Special(e.Key) && !h.SeenEvents.Contains(e.Key) && (e.When == null || e.When(S, h))) pool.Add(e);
            if (pool.Count == 0) { h.SeenEvents.Clear(); continue; }
            var ev = rng.Pick(pool); h.SeenEvents.Add(ev.Key);
            h.Decisions.Add(new Decision { Id = S.NextId++, Key = ev.Key });
        }
    }
}
