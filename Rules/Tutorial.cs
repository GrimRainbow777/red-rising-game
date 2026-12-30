namespace RedRising.Rules;

/// <summary>How far the tutorial has come. Only the tutorial match has one. It is saved with the match, and the rules never look at it.</summary>
public sealed class Lesson
{
    public int Chapter { get; set; }
    /// <summary>The step the guide is at, and the turn on which it began.</summary>
    public string Step { get; set; } = "";
    public int Since { get; set; } = 1;
    public bool Paused { get; set; }
    /// <summary>Chapters that are behind the player, learned or skipped.</summary>
    public List<int> Learned { get; set; } = [];
    /// <summary>Things that happen only once, such as a gift or the attack of the rival.</summary>
    public List<string> Marks { get; set; } = [];
    /// <summary>What the player had planned in this turn, so that leaving in the middle of it loses nothing.</summary>
    public List<Order> Plans { get; set; } = [];
    public int PlansTurn { get; set; }
    /// <summary>True the first time, and never again.</summary>
    public bool Once(string mark) { if (Marks.Contains(mark)) return false; Marks.Add(mark); return true; }
}

/// <summary>
/// Arranges the tutorial match: who starts with what, what the rival may do, and which events fall into which turn.
/// It only prepares states and picks orders. Every turn is resolved by the same rules as in any other match.
/// </summary>
public static class Tutorial
{
    public const int Olympus = 0, Arcadia = 1, Tharsis = 2, Lykos = 3, Acidalia = 6, Argyre = 7, Hellas = 9, Elysium = 10, Utopia = 11, Me = 0, Foe = 1;
    /// <summary>Steps of the guide that end a turn after which something is arranged to happen.</summary>
    public const string AfterColors = "colors-end", AfterInformants = "informants-end", AfterUnrest = "unrest-end", AfterCircle = "circle-end", AfterRivals = "rivals-end", AfterRain = "rain-end", WhileClaiming = "hold-end";

    /// <summary>As high as the Rising goes in this match without being asked. Not even the worst turn lifts it from here to an uprising.</summary>
    const double Simmer = 48;

    public static Engine New()
    {
        var s = Engine.NewMatch(new() { Seed = 7, Turns = 30, Difficulty = Difficulty.Gentle, Map = MapSize.Mars, HomeStarts = true, Seats = [new(HouseId.Augustus, true), new(HouseId.Bellona, false)] }).S; s.Lesson = new();
        // The guide teaches what informants are for with a province of his own choice. A second secret would only confuse.
        s.Base = -1;
        // The lessons name their provinces, so the land is dealt here, and stays the same when the starting places of the Houses change.
        foreach (var r in s.Regions.Where(r => r.Owner >= 0)) { r.Owner = Region.Minor; r.Troops = Lore.Regions[r.Id].Guard; }
        foreach (var (seat, land) in new[] { (Me, new[] { Hellas, Argyre }), (Foe, [Olympus, Arcadia, Acidalia]) }) foreach (int r in land) { s.Regions[r].Owner = seat; s.Regions[r].Troops = 5; }
        foreach (int r in new[] { Lykos, Tharsis }) { s.Regions[r].Troops = 2; s.Regions[r].Rising = 12; }
        // The duelist leads the legions and the commander fights the duels, so that changing places helps everyone.
        var h = s.Houses[Me]; Set(h.Holder(Office.Imperator)!, 5, 4, 10, Office.Heir, Trait.Patient, 58); Set(h.Holder(Office.Heir)!, 9, 5, 3, Office.Imperator, Trait.Devoted, 60); Set(h.Holder(Office.Politico)!, 3, 8, 4, Office.Politico, Trait.Proud, 46);
        var foe = s.Houses[Foe].Holder(Office.Heir)!; foe.Blade = 3; foe.Loyalty = 60;
        // The first attack has to be a sure thing from the first look at it.
        Muster(s, Lykos, 5); return new(s);
        static void Set(Person p, int command, int cunning, int blade, Office wants, Trait trait, double loyalty) => (p.Command, p.Cunning, p.Blade, p.Wants, p.Trait, p.Loyalty) = (command, cunning, blade, wants, trait, loyalty);
    }

    // ------------------------------------------------------------ the rival

    /// <summary>
    /// What the rival really orders. It governs its own land as it likes and takes a few provinces far from the player, but it never claims the seat, and it attacks
    /// the player only when the lesson asks for it, with a force that cannot win. So nobody loses the tutorial by accident.
    /// </summary>
    public static List<Order> Tame(GameState s, House foe, IEnumerable<Order> plan, IReadOnlyList<Order> player)
    {
        int held = s.Regions.Count(r => r.Owner == foe.Seat);
        var list = plan.Where(o => o.Kind switch
        {
            OrderKind.March => s.Regions[o.Region].Owner is var owner && (owner == foe.Seat || owner == Region.Minor && o.Region == Utopia && held < 4),
            OrderKind.Favor or OrderKind.SetQuota or OrderKind.Recruit or OrderKind.Build or OrderKind.Informants or OrderKind.Crackdown or OrderKind.Relief or OrderKind.Appoint or OrderKind.Reward or OrderKind.Sell or OrderKind.Buy or OrderKind.Reform => true,
            OrderKind.Answer => foe.Decisions.Find(d => d.Id == o.Decision) is { FromHouse: < 0 }, _ => false,
        }).ToList();
        // Nobody is warned of the Iron Rain that the player learns to call.
        list.RemoveAll(o => o.Kind is OrderKind.Recruit or OrderKind.March && player.Any(p => p.Kind == OrderKind.IronRain && p.Region == o.Region));
        // A challenge is taken up, and a truce is accepted.
        list.AddRange(foe.Decisions.Where(d => d.FromHouse >= 0).Select(d => new Order(OrderKind.Answer) { Decision = d.Id }));
        var strike = Strike(s, foe, player); if (strike.Count > 0) { int from = strike[^1].From; list.RemoveAll(o => o.From == from || o.Kind == OrderKind.Recruit); list.InsertRange(0, strike); }
        return list;
    }

    /// <summary>The attack that shows what a garrison and a fort are for. It is always too small.</summary>
    static List<Order> Strike(GameState s, House foe, IReadOnlyList<Order> player)
    {
        var l = s.Lesson!; var me = s.Houses[Me]; bool war = foe.Relations[Me] == Relation.War; if (!(l.Step == AfterRain && war) && !(l.Step == WhileClaiming && me.Claiming) || l.Marks.Contains("strike " + l.Step)) return [];
        if (!war && foe.Relations[Me] != Relation.Peace) return [];
        var best = s.Regions.Where(r => r.Owner == foe.Seat).SelectMany(f => s.Links(f.Id).Select(t => (From: f, To: s.Regions[t]))).Where(x => x.To.Owner == Me).Select(x => (x.From, x.To, N: Most(x.From, x.To))).Where(x => x.N > 0).OrderByDescending(x => x.To.Id == Tharsis).ThenByDescending(x => x.N).FirstOrDefault();
        if (best.N == 0) return []; l.Marks.Add("strike " + l.Step);
        List<Order> list = [new(OrderKind.March) { From = best.From.Id, Region = best.To.Id, Amount = best.N }]; if (!war) list.Insert(0, new(OrderKind.DeclareWar) { House = Me }); return list;

        // Whatever the player sends away this turn no longer defends the province, and the mood of the troops may still fall a little.
        int Most(Region f, Region t)
        {
            int left = t.Troops - player.Where(o => o.From == t.Id && o.Kind is OrderKind.March or OrderKind.IronRain).Sum(o => o.Amount);
            double guard = Balance.DefensePower(Math.Max(0, left), t.Forts, Balance.TroopQuality(me) * Balance.LastStand(s.Regions.Count(r => r.Owner == Me)) * Balance.HomeGround(me.Id)) * .9;
            return left < 2 ? 0 : Enumerable.Range(1, Math.Min(f.Troops, 6)).LastOrDefault(n => Balance.WinChance(n * Balance.TroopQuality(foe), guard) == 0);
        }
    }

    // ------------------------------------------------------------ after a turn

    /// <summary>Runs after every turn of the tutorial, and does nothing in any other match.</summary>
    public static void After(GameState s)
    {
        if (s.Lesson is not { } l || s.Over) return; House me = s.Houses[Me], foe = s.Houses[Foe];
        // Whoever takes their time gets more of it. A claim needs room before the last turn.
        if (!me.Claiming && s.Turn > s.Config.Turns - 7) s.Config.Turns += 3;
        // Unrest and grudges grow as usual, but stop before the point where they would cost the player a province.
        foreach (var r in s.Regions.Where(r => r.Owner != Region.Rebels)) r.Rising = Math.Min(r.Rising, Simmer);
        foreach (var p in me.Circle.Concat(foe.Circle)) p.Loyalty = Math.Max(p.Loyalty, Balance.Breaking + 2);
        // A Color may slow down, but it never strikes in the middle of a lesson about something else.
        foreach (var c in Enum.GetValues<Color>()) while (me.Mood(c).Obedience >= Obedience.Striking) me.Mood(c).AddLoyalty(1);
        me.Decisions.Clear(); foe.Decisions.RemoveAll(d => d.FromHouse < 0);
        switch (l.Step)
        {
            case AfterColors when l.Once("collapse"): me.Helium = Math.Max(me.Helium, 12); me.Decisions.Add(new() { Id = s.NextId++, Key = "collapse" }); break;
            case AfterInformants: Unrest(s); break;
            case AfterUnrest when s.Regions[Tharsis].Owner == Region.Minor && l.Once("revolt"): Revolt(s); break;
            case AfterCircle when l.Once("betrayal"): Betrayal(s); break;
            case AfterRivals when foe.Alive && me.Relations[Foe] == Relation.Peace && l.Once("cause"):
                me.Cause[Foe] = true; Tell(me, NewsKind.Politics, $"House {Lore.Of(foe.Id).Name} was caught bribing {me.Holder(Office.Politico)?.Name ?? "one of your people"}. You have a just cause for war.", tale: new("bribed") { Won = false, By = Foe, Who = me.Holder(Office.Politico)?.Name ?? "" }); break;
        }
    }
    // News of a turn is read at the start of the next one.
    static void Tell(House h, NewsKind k, string text, int region = -1, int turn = 0, Tale? tale = null) => h.News.Add(new(turn > 0 ? turn : Math.Max(1, h.News.Count > 0 ? h.News.Max(n => n.Turn) : 1), k, text, region) { Tale = tale });
    static void Show(GameState s, HappeningKind kind, NewsKind news, string text, int region, int attacker, int defender, Uprising mood = default, Tale? tale = null)
    {
        tale = (tale ?? new("")) with { Tag = kind.ToString().ToLowerInvariant(), By = attacker, On = defender, Event = s.Happenings.Count, Open = true }; foreach (var h in s.Houses) Tell(h, news, text, region, s.Turn - 1, tale); s.Happenings.Add(new(s.Turn - 1, kind, region, -1, attacker, defender, true, text) { Mood = mood });
    }

    /// <summary>The provinces where the player learns what bread and boots are for.</summary>
    public static bool Unrest(GameState s)
    {
        var (bread, boots) = Troubled(s); bool done = s.Regions[bread].Rising < 45 || boots >= 0 && s.Regions[boots].Rising < 30; s.Regions[bread].Rising = Math.Max(s.Regions[bread].Rising, Simmer); if (boots >= 0) s.Regions[boots].Rising = Math.Max(s.Regions[boots].Rising, 38); return done;
    }
    public static (int Bread, int Boots) Troubled(GameState s) => Troubled([.. s.Regions.Where(r => r.Owner == Me).Select(r => r.Id)]);
    /// <summary>The province with the most to dig, and one next door. The second is -1 when the player holds only one.</summary>
    public static (int Bread, int Boots) Troubled(IReadOnlyList<int> mine)
    {
        int bread = mine.Contains(Lykos) ? Lykos : mine.MaxBy(r => Lore.Regions[r].Helium); return (bread, mine.Contains(Argyre) && bread != Argyre ? Argyre : mine.Where(r => r != bread).OrderByDescending(r => Lore.Regions[bread].Links.Contains(r)).FirstOrDefault(-1));
    }
    static void Revolt(GameState s)
    {
        var r = s.Regions[Tharsis]; r.Owner = Region.Rebels; r.Troops = 2; r.Rising = 100; Array.Clear(r.Favor);
        Show(s, HappeningKind.Uprising, NewsKind.Rising, $"The Rising takes {Lore.InText(Tharsis)}. The garrison is overrun, and a rebel flag goes up.", Tharsis, Region.Rebels, Region.Minor, Uprising.Massacre, new("") { Detail = "massacre" });
        if (!s.RisingPublic) { s.RisingPublic = true; foreach (var h in s.Houses) Tell(h, NewsKind.Rising, "A pirate broadcast fills every screen of the Society. The Rising is no longer hidden.", turn: s.Turn - 1, tale: new("public") { By = Region.Rebels, Open = true, Sum = Balance.RebelLimit(s.Config) }); }
    }
    /// <summary>The Politico of the rival does what neglected Politicos do: takes half of the influence along, and opens every province to the other side.</summary>
    static void Betrayal(GameState s)
    {
        House me = s.Houses[Me], foe = s.Houses[Foe]; if (!foe.Alive || foe.Holder(Office.Politico) is not { } p) return;
        double lost = Math.Round(foe.Influence * .5); foe.Influence -= lost; me.Influence += lost; foreach (var r in s.Regions.Where(r => r.Owner == Foe)) me.Watched[r.Id] = s.Turn + 8;
        string name = new[] { "Drusus", "Valeria", "Cassian" }.First(f => s.Houses.SelectMany(h => h.Circle).All(x => !x.Name.StartsWith(f))), text = $"{p.Name}, Politico of House {Lore.Of(foe.Id).Name}, sells every secret of the House to House {Lore.Of(me.Id).Name}.";
        foe.Circle.Remove(p); foe.Circle.Add(new() { Id = s.NextId++, Name = $"{name} au {Lore.Families[0]}", Office = Office.Politico, Wants = Office.Politico, Trait = Trait.Devoted, Command = 3, Cunning = 4, Blade = 3, Loyalty = 55 });
        Show(s, HappeningKind.Betrayal, NewsKind.Politics, text, -1, Me, Foe, tale: new("") { Detail = "politico", Who = p.Name });
        Tell(me, NewsKind.Good, $"That brings you {lost:0} influence, and you will see into every province of theirs for 8 turns.", turn: s.Turn - 1, tale: new("own") { Event = s.Happenings.Count - 1 });
    }

    // ------------------------------------------------------------ help for the guide

    /// <summary>What a skipped chapter would have brought: the provinces taken and the offices changed. Returns the provinces that came over.</summary>
    public static List<int> CatchUp(GameState s, int chapter)
    {
        var won = new List<int>(); var me = s.Houses[Me];
        void Take(int r, int troops) { var x = s.Regions[r]; if (x.Owner == Me || x.Owner == Foe) return; x.Owner = Me; x.Troops = Math.Max(x.Troops, troops); x.Rising = Math.Min(x.Rising, 30); Array.Clear(x.Favor); won.Add(r); }
        if (chapter >= 2) Take(Lykos, 3);
        if (chapter >= 5) { Take(Tharsis, 3); s.RisingPublic = true; }
        if (chapter >= 6) Take(Elysium, 4);
        if (chapter >= 7 && me.Holder(Office.Heir) is { Wants: Office.Imperator } a && me.Holder(Office.Imperator) is { Wants: Office.Heir } b) { (a.Office, b.Office) = (Office.Imperator, Office.Heir); a.AddLoyalty(16); b.AddLoyalty(10); foreach (var r in s.Regions.Where(r => r.Owner == Foe)) me.Watched[r.Id] = s.Turn + 8; }
        foreach (var r in s.Regions.Where(r => r.Owner == Me && r.Troops < 2 && chapter >= 3)) r.Troops = 2;
        return won;
    }
    /// <summary>Thins out a garrison until an attack of this strength is sure to beat it. Returns whether anything changed.</summary>
    public static bool Weaken(GameState s, int region, double attack)
    {
        var r = s.Regions[region]; int troops = r.Troops, forts = r.Forts;
        while (Balance.WinChance(attack, Guard(s, region)) < .97 && r.Troops + r.Forts > 1) if (r.Troops > 1) r.Troops--; else r.Forts--;
        return troops != r.Troops || forts != r.Forts;
    }
    /// <summary>Makes an attack from next door certain. A few fresh legions join, and if that is not enough, the garrison turns out smaller than people say. Returns where the fresh ones are, how many came, and whether the garrison has changed.</summary>
    public static (int From, int More, bool Thinner) Muster(GameState s, int target, int least)
    {
        var doors = s.Links(target).Select(r => s.Regions[r]).Where(r => r.Owner == Me).OrderByDescending(r => r.Troops).ToList(); if (doors.Count == 0) return (-1, 0, false);
        double q = Balance.TroopQuality(s.Houses[Me]) * .97; int have = doors.Sum(r => r.Troops), n = Math.Max(have, least); bool Sure() => Balance.WinChance(n * q, Guard(s, target)) >= .999; for (int i = 0; i < 3 && !Sure(); i++) n++;
        bool thinner = !Sure() && Weaken(s, target, n * q); while (n < 40 && !Sure()) n++;
        doors[0].Troops += n - have; return (doors[0].Id, n - have, thinner);
    }
    static double Guard(GameState s, int region)
    {
        var r = s.Regions[region]; double stand = r.Owner >= 0 ? Balance.TroopQuality(s.Houses[r.Owner]) * Balance.LastStand(s.Regions.Count(x => x.Owner == r.Owner)) * Balance.HomeGround(s.Houses[r.Owner].Id) : 1; return Balance.DefensePower(r.Troops, r.Forts, stand);
    }
    /// <summary>Makes sure that an Iron Rain on a province of the rival can win, and that it starts from a province where nobody will miss the legions. Returns where that is and how many had to be added.</summary>
    public static (int From, int More) Cloud(GameState s, int region, int border)
    {
        var me = s.Houses[Me]; double q = Balance.TroopQuality(me) * Balance.RainBonus; var mine = s.Regions.Where(r => r.Owner == Me).ToList(); var from = mine.Where(r => r.Id != border).DefaultIfEmpty(mine[0]).MaxBy(r => r.Troops)!; Weaken(s, region, Math.Max(6, from.Troops - 2) * q);
        int need = Enumerable.Range(1, 40).First(n => n == 40 || Balance.WinChance(n * q * .97, Guard(s, region)) >= .999);
        int was = from.Troops; from.Troops = Math.Max(was, Math.Max(need + 3, mine.Where(r => r != from).Select(r => r.Troops).DefaultIfEmpty(0).Max() + 1)); return (from.Id, from.Troops - was);
    }
}
