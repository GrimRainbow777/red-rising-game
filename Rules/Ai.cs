namespace RedRising.Rules;

/// <summary>A computer House. It sees only its own PlayerView, exactly like a human player.</summary>
public static class Ai
{
    /// <summary>Plans a turn with the skill that the match was set to.</summary>
    public static List<Order> Decide(PlayerView v, ulong seed) => Decide(v, seed, v.Difficulty);
    /// <summary>
    /// Plans a turn. Gentle looks after its people, but misjudges odds, attacks with one column at a time, leaves borders thin and is slow to stop a claim.
    /// Fair plans with several columns, guards what matters, and stands together against a House that runs away from all others.
    /// Harsh wastes nothing: it wins its people over before it has to break them, fights one war at a time, leaves borders thinner to hit harder, and knows that on the last turns only land and a good name still count.
    /// </summary>
    public static List<Order> Decide(PlayerView v, ulong seed, Difficulty skill) => Decide(v, seed, skill, Leaning.Plain);
    public static List<Order> Decide(PlayerView v, ulong seed, Difficulty skill, Leaning lean) => v.Over || !v.Me.Alive ? [] : new Planner(v, seed, skill, lean).Run();
}

/// <summary>
/// What a House likes to do, compared with the average of 1. War also counts for the declaration, Guard for garrisons and forts, Trust for truces.
/// </summary>
public sealed record Character(double War = 1, double Court = 1, double Build = 1, double Law = 1, double Scheme = 1, double Duel = 1, double Guard = 1, double Trust = 1)
{
    public static Character Of(HouseId h) => h switch
    {
        HouseId.Augustus => new(War: 1.05, Law: 1.5, Scheme: 1.3, Trust: .8),
        HouseId.Bellona => new(War: 1.25, Court: .8, Scheme: .3, Duel: 1.8, Trust: .8),
        HouseId.Julii => new(War: .85, Build: 1.4, Scheme: 1.5, Duel: .5, Trust: 1.2),
        HouseId.Lune => new(War: .95, Court: 1.25, Law: 1.3, Duel: .8),
        HouseId.Telemanus => new(War: .95, Court: 1.1, Scheme: 0, Guard: 1.15, Trust: 1.6),
        _ => new(War: .85, Build: 1.15, Scheme: .7, Guard: 1.25, Trust: 1.2),
    };
    /// <summary>The same in words, for the player.</summary>
    public static string Manner(HouseId h) => h switch
    {
        HouseId.Augustus => "Ambitious. Passes laws early, buys people and breaks truces when they stop being useful.",
        HouseId.Bellona => "Warlike. Attacks first, settles quarrels with duels and despises bribes.",
        HouseId.Julii => "Calculating. Builds and buys, and prefers a bribe to a battle.",
        HouseId.Lune => "Courtly. Wins minor Houses with words and rules by law.",
        HouseId.Telemanus => "Loyal. Guards what it holds, accepts fair truces and never bribes.",
        _ => "Patient. Fortifies, builds and lets others tire themselves out.",
    };
}

/// <summary>One turn of thinking. Everything worth doing becomes an idea with a score, and the best ideas are taken until commands or money run out.</summary>
public sealed partial class Planner
{
    readonly PlayerView v; readonly House me; readonly Difficulty skill; readonly Rng rng;
    List<Order> orders = [];
    /// <summary>Several orders that only make sense together, such as three columns and a declaration of war.</summary>
    readonly List<(double Score, int Target, Order[] Orders)> ideas = [];
    readonly RivalView?[] rivals;
    readonly double[] rivalForce;
    readonly List<RegionView> mine;
    readonly int[] keep, need, steps;
    /// <summary>What comes against each province, and how much each one is wanted as the place from which to attack.</summary>
    readonly double[] threat, gather;
    /// <summary>For each world, how many provinces it has and how many of them belong to somebody else.</summary>
    readonly (int Size, int Missing)[] worlds = new (int, int)[Enum.GetValues<World>().Length];
    readonly double quality, home, aggression, slack;
    /// <summary>After: the turns that follow this one.</summary>
    readonly int held, wars, after;
    readonly bool gentle, harsh, flies;
    readonly RivalView? claimant, leader;
    readonly double progress;
    readonly Character self; readonly Leaning lean;

    public Planner(PlayerView view, ulong seed, Difficulty level, Leaning? leaning = null)
    {
        lean = leaning ?? Leaning.Plain;
        v = view; me = v.Me; skill = level;
        gentle = skill == Difficulty.Gentle; harsh = skill == Difficulty.Harsh;
        rng = new Rng(seed ^ (ulong)(v.Turn * 7919 + v.Seat * 104729));
        slack = harsh ? .05 : .6; after = v.Turns - v.Turn;
        mine = v.Mine.ToList(); held = mine.Count; progress = v.Turn / (double)v.Turns;
        self = Character.Of(me.Id); aggression = self.War * lean.War;
        quality = Balance.TroopQuality(me); home = Balance.HomeGround(me.Id) * Balance.LastStand(held);
        flies = me.Mood(Color.Blue).Obedience < Obedience.Striking;
        rivals = new RivalView?[v.Rivals.Count + 1]; rivalForce = new double[rivals.Length];
        foreach (var r in v.Rivals)
        {
            rivals[r.Seat] = r; rivalForce[r.Seat] = Force(r);
            if (r.Claiming) claimant = r;
            if (r.Alive && r.Relation == Relation.War && !r.Claiming) wars++;
            if (r.Alive && (leader == null || Weight(r) > Weight(leader))) leader = r;
        }
        // Whoever sits on the throne is close to a claim, so they count as larger than they are.
        double Weight(RivalView r) => r.Regions + (v.Regions[v.Throne].Owner == r.Seat ? 1 : 0) + r.Standing / 100;
        if (leader != null && Weight(leader) <= held + (v.IsMine(v.Throne) ? 1 : 0)) leader = null;

        foreach (var r in v.Regions) { ref var w = ref worlds[(int)Lore.Regions[r.Id].World]; w.Size++; if (r.Owner != v.Seat) w.Missing++; }
        // Steps from every province to the throne, over roads and lanes.
        steps = new int[v.Regions.Count]; Array.Fill(steps, 99); steps[v.Throne] = 0;
        var queue = new Queue<int>([v.Throne]);
        while (queue.TryDequeue(out int i)) foreach (int l in v.Links(i)) if (steps[l] == 99) { steps[l] = steps[i] + 1; queue.Enqueue(l); }

        threat = new double[v.Regions.Count]; gather = new double[threat.Length]; need = new int[threat.Length]; keep = new int[threat.Length];
        foreach (var r in mine)
        {
            foreach (int l in v.Links(r.Id)) threat[r.Id] += ThreatFrom(l);
            need[r.Id] = Needed(r, threat[r.Id]);
            keep[r.Id] = Keep(r, threat[r.Id]);
        }
    }

    // ---------------------------------------------------------------- what the staff can work out from public facts

    RivalView? Rival(int owner) => owner >= 0 && owner < rivals.Length ? rivals[owner] : null;
    /// <summary>How well a rival probably fights. Commanders and reforms are public, moods are not.</summary>
    double Force(RivalView r) => gentle ? 1 : .96 * Balance.KnownQuality(r);
    double ThreatFrom(int region)
    {
        var t = v.Regions[region];
        if (Rival(t.Owner) is not { } r || r.Relation == Relation.Truce) return 0;
        double will = r.Relation == Relation.War || me.Claiming ? 1 : r.HasCause ? .5 : .4;
        return Math.Max(0, (t.Troops ?? 4) - 1) * rivalForce[r.Seat] * will;
    }
    /// <summary>Garrison that would probably hold this province against that much power.</summary>
    int Needed(RegionView r, double power) => power <= 0 ? 0 : (int)Math.Clamp(Math.Ceiling(power * 1.05 / (1 + .2 * r.Forts) / (quality * home) - Balance.Militia), 1, 30);
    int Keep(RegionView r, double power)
    {
        if (gentle) return 2;
        if (harsh && after == 0) return r.Id == v.Throne ? Math.Max(1, (r.Troops ?? 1) / 2) : 1; // whoever stays at home on the last turn wins nothing
        int calm = r.Rising is double x ? x > 62 ? 7 : x > 48 ? 4 : 1 : v.RisingPublic ? 3 : 1;
        if (r.Id == v.Throne) calm = Math.Max(calm, (int)(.8 * lean.Throne * (me.Claiming ? 1.5 : 1)));
        else if (v.Links(r.Id).Any(l => Lore.Crosses(l, r.Id) && !v.IsMine(l))) calm = Math.Max(calm, 3);
        // Standing still behind walls loses matches, so only part of the worst case is covered.
        double cover = r.Id == v.Throne || me.Claiming ? 1 : (harsh ? lean.Cover : .65) * self.Guard;
        return Math.Max(calm, (int)Math.Round(Needed(r, power) * cover));
    }
    double Odds(double troops, RegionView t)
    {
        double q = Rival(t.Owner) is { } r ? rivalForce[r.Seat] * Balance.LastStand(r.Regions) * Balance.HomeGround(r.Id) : 1;
        return Balance.WinChance(troops * quality, Balance.DefensePower((t.Troops ?? 6) + Expected(t), t.Forts, q));
    }

    /// <summary>Legions that a rival will probably move in from next door while the attack is on its way.</summary>
    int Expected(RegionView t) => !harsh || t.Owner < 0 ? 0 : (int)(Balance.Reinforcements(v, t) * .25);

    double Worth(RegionView t)
    {
        var info = Lore.Regions[t.Id];
        double w = 32 + info.Credits + info.Helium * 1.4 + info.Influence * 3 + 1.5 * (t.Mines + t.Markets);
        // A station on the long road is worth more to whoever is turned away from the others.
        if (info.World == World.Belt) w += me.Rest == Region.Rebels ? 14 : me.Rest == me.Seat ? 0 : 5;
        if (gentle) return w + (t.Id == v.Throne ? 14 : 0);
        int toClaim = v.ClaimRegions - held;
        if (t.Id == v.Throne) w += (toClaim <= 3 ? 55 : 28) * .5 * lean.Seat;
        else if (v.IsMine(v.Throne)) w += toClaim is > 0 and <= 5 ? 30 * lean.Land : toClaim < -2 ? -10 : 0;
        else
        {
            // Every step toward the throne counts, and counts double once there is enough land for a claim.
            w += 1.1 * Math.Max(0, 20 - 5 * steps[t.Id]) * (toClaim <= 2 ? 2 : 1);
            if (toClaim < 0) w -= 10;
        }
        // The last provinces of a world bring its bonus with them.
        var (size, missing) = worlds[(int)info.World];
        if (size <= 6 ? missing <= 2 : missing <= 3) w += missing == 1 ? 24 : 12;
        if (Rival(t.Owner) is { } r)
        {
            if (r.Claiming)
            {
                // Either the throne falls, or they lose enough land. Whatever is closer to breaking the claim counts most.
                int spareLand = r.Regions - v.ClaimRegions;
                w += t.Id == v.Throne ? 110 : spareLand <= 0 ? 110 : spareLand == 1 ? 60 : 35;
            }
            else if (r == leader) w += (harsh ? 12 : 20) * lean.Leader;
            if (r.Worlds.Contains(info.World)) w += 10;
        }
        return w;
    }

    // ---------------------------------------------------------------- the turn

    bool Try(Order o) { if (Checker.Problem(v, orders, o) != null) return false; orders.Add(o); return true; }
    void Idea(double score, Order o, int target = -1) => Plan(score, [o], target);
    void Plan(double score, Order[] plan, int target = -1) { if (score > 0) ideas.Add((score * rng.Range(1 - slack, 1 + slack), target, plan)); }

    public List<Order> Run() { Think(); return Pick(); }

    /// <summary>What is certain before anything is weighed: answers, the quota, and what a claim asks for. It stands at the beginning of every plan.</summary>
    Order[] first = [];
    /// <summary>All ideas of this turn, for a House that wants to try other choices than the best ones. Latent ones have a score below zero: the planner itself would never take them.</summary>
    public IReadOnlyList<(double Score, int Target, Order[] Orders)> Ideas => ideas;
    public IReadOnlyList<Order> First => first;
    /// <summary>Also think of what the planner itself would not do. Only for a House that tries its ideas out. Such ideas have a negative score, and its size says how interesting they are.</summary>
    public bool Wide { get; init; }
    void Maybe(double interest, Order[] plan, int target = -1) { if (Wide && interest > 0) ideas.Add((-interest, target, plan)); }
    /// <summary>Works out everything that could be done.</summary>
    public void Think()
    {
        foreach (var d in me.Decisions) if (!Try(Reply(d))) Try(new Order(OrderKind.Answer) { Decision = d.Id, Choice = Events.Of(d.Key).Options.Length - 1 });

        var red = me.Mood(Color.Red);
        // The present quota is kept for a while, so that the mines do not change course every other turn. Harsh knows that a steady one is worth most.
        double calm = red.Loyalty + (me.Quota == Quota.Merciful ? -4 : me.Quota == Quota.Brutal ? 4 : 0);
        var quota = calm < (harsh ? 35 : 47) ? Quota.Merciful : !harsh && calm > (me.Helium < 30 ? 66 : 76) ? Quota.Brutal : Quota.Standard;
        if (quota != me.Quota) Try(new Order(OrderKind.SetQuota) { Quota = quota });

        if (claimant != null && claimant.Relation == Relation.Peace && !(gentle && claimant.ClaimTurns < claimant.ClaimHold / 2)) Try(new Order(OrderKind.DeclareWar) { House = claimant.Seat });
        if (WantsClaim()) Try(new Order(OrderKind.PressClaim));

        People(); War(); Land(); Court(); Laws(); Diplomacy(); Dark(); Crown();

        Sail();

        // Fuel worth keeping for the fleets. The rest is worth more as credits.
        fuel = (gentle ? 25 : v.Worlds.Count() == 1 ? 32 : held >= v.ClaimRegions - 2 && !v.IsMine(v.Throne) ? 75 : 60) * lean.Fuel;
        if (me.Helium > fuel + 5 && me.Credits < lean.Rich) Try(new Order(OrderKind.Sell) { Amount = (int)Math.Min(Checker.MaxSale, me.Helium - fuel) });
        // Beyond Mars almost everything that flies runs on bought helium-3. Enough for the coming turn is bought now, because it arrives with the new day.
        else if (me.Helium + Balance.IncomeOf(v).Helium < (gentle ? 15 : 24) && me.Credits > 34) Try(new Order(OrderKind.Buy) { Amount = (int)Math.Min(20, (me.Credits - 24) / 2 / Balance.BuyPrice(me)) });

        if (Wide) { Unlikely(); Bold(); } first = [.. orders]; savings = Savings();
    }
    double savings, fuel;

    /// <summary>Takes the best ideas until commands or money run out.</summary>
    /// <param name="scores">Other scores for the ideas, in their order. An idea with a score of 0 or less is left out.</param>
    /// <param name="start">Another beginning. Orders in it that are not allowed are skipped.</param>
    public List<Order> Pick(double[]? scores = null, IEnumerable<Order>? start = null)
    {
        orders = []; if (start == null) orders.AddRange(first); else foreach (var o in start) Try(o);
        var left = Checker.Left(v, orders); var aimed = new HashSet<int>();
        foreach (int i in Enumerable.Range(0, ideas.Count).Where(i => (scores?[i] ?? ideas[i].Score) > 0).OrderByDescending(i => scores?[i] ?? ideas[i].Score))
        {
            var (_, target, plan) = ideas[i];
            if (left.Command <= 0) break;
            if (target >= 0 && aimed.Contains(target) || harsh && after == 0 && TooLate(plan[0])) continue;
            Price all = default; foreach (var o in plan) { var p = Balance.PriceOf(me, o); all = new(all.Command + p.Command, all.Credits + p.Credits, all.Helium + p.Helium, all.Influence + p.Influence); }
            if (all.Command > left.Command || all.Credits > left.Credits || all.Helium > left.Helium || all.Influence > 0 && left.Influence - all.Influence < savings) continue;
            int before = orders.Count;
            // A war is declared once, however many attacks begin it. And two hosts do not change places.
            foreach (var o in plan) if (!(o.Kind == OrderKind.DeclareWar && orders.Any(x => x.Kind == o.Kind && x.House == o.House)) && (o.Kind == OrderKind.March && orders.Any(x => x.Kind == OrderKind.March && x.From == o.Region && x.Region == o.From) || !Try(o))) { orders.RemoveRange(before, orders.Count - before); break; }
            if (orders.Count == before) continue;
            left = Checker.Left(v, orders); if (target >= 0) aimed.Add(target);
        }
        Cover(); Stock(); return orders;
    }
    /// <summary>Credits that nobody needs today buy the helium-3 for tomorrow's legions and fleets. It costs no command.</summary>
    void Stock()
    {
        if (gentle || after == 0 || orders.Any(o => o.Kind is OrderKind.Sell or OrderKind.Buy)) return; var left = Checker.Left(v, orders);
        int amount = (int)Math.Min((left.Credits - 60) / Balance.BuyPrice(me), 1.5 * fuel - left.Helium - Balance.IncomeOf(v).Helium); if (amount > 4) Try(new Order(OrderKind.Buy) { Amount = amount });
    }
    /// <summary>Orders that only bear fruit after the turn. On the last one they are wasted.</summary>
    bool TooLate(Order o) => o.Kind is OrderKind.Recruit or OrderKind.Build or OrderKind.Informants or OrderKind.Intimidate or OrderKind.Reward || o.Kind == OrderKind.March && v.IsMine(o.Region) || o.Kind == OrderKind.Crackdown && v.Regions[o.Region].Rising < Balance.UprisingFrom - 5;

    /// <summary>Influence held back for a claim that is almost within reach.</summary>
    double Savings()
    {
        if (gentle || me.Claiming || claimant != null) return 0;
        double price = Balance.PriceOf(me, new Order(OrderKind.PressClaim)).Influence;
        return v.IsMine(v.Throne) && held >= v.ClaimRegions - 1 ? price : v.IsMine(v.Throne) && held >= v.ClaimRegions - 3 ? price * .6 : 0;
    }

    bool WantsClaim()
    {
        if (me.Claiming || Checker.ClaimProblem(v) != null) return false;
        if (gentle) return progress > Balance.GentleClaim;
        if (v.Turn + v.ClaimHold > v.Turns) return false; // it could no longer be finished
        if (Wavering(true)) return false; // the Guard would open the gates to somebody else
        var throne = v.Regions[v.Throne];
        // A claim turns every rival into an enemy, so the throne should survive its first bad day.
        double odds = threat[v.Throne] <= 0 ? 1 : 1 - Balance.WinChance(threat[v.Throne], Balance.DefensePower(throne.Troops ?? 0, throne.Forts, quality * home));
        return (throne.Troops ?? 0) >= lean.Guard && odds > lean.Claim;
    }

    static int Skill(Person p, Office o) => o switch { Office.Imperator => p.Command, Office.Politico => p.Cunning, _ => p.Blade };

    void People()
    {
        foreach (var c in Enum.GetValues<Color>())
        {
            var m = me.Mood(c); double weight = c is Color.Red or Color.Silver or Color.Gray ? 1.2 : c == Color.Gold && v.IsMine(v.Throne) ? 1.2 : 1;
            double lack = (gentle ? 63 : lean.Hold) - m.Hold;
            if (lack > 0)
            {
                Idea((22 + lack * 2) * weight * (harsh ? 2.2 : 1.3) * lean.Favor, new Order(OrderKind.Favor) { Color = c });
                if (lack > 10) Idea((10 + lack * 2) * weight * (c == Color.Red ? .7 : 1) * (me.Credits < 12 ? 1.6 : .8) * lean.Threat, new Order(OrderKind.Intimidate) { Color = c });
            }
            else if (c == Color.Red && m.Loyalty < lean.RedCare) Idea(55 * lean.Favor, new Order(OrderKind.Favor) { Color = c });
        }
        // Somebody has to look for the hidden base. Mines that nobody watches yet are the best places.
        if (v.BaseStands && !gentle && progress > .1) foreach (var r in v.Regions) if (Lore.Regions[r.Id] is { World: World.Mars, Helium: > 1 } && me.Watched[r.Id] < v.Turn) Idea((3 + 2 * v.Rumor + 2.5 * v.Links(r.Id).Count(l => Lore.Regions[l].Helium > 1 && me.Watched[l] < v.Turn)) * (1 + progress) * lean.Hunt, new Order(OrderKind.Informants) { Region = r.Id });
        foreach (var p in me.Circle.Where(p => p.GuestOf < 0))
        {
            if (p.Loyalty < (gentle ? 32 : 42)) Idea((78 - p.Loyalty) * lean.Reward, new Order(OrderKind.Reward) { Person = p.Id });
            var holder = me.Holder(p.Wants);
            // Give people what they want, unless it takes the best one away from an office where skill counts.
            if (p.Office != p.Wants && p.Loyalty < 40 && holder != null && holder.Wants != p.Wants && Skill(p, p.Wants) >= Skill(holder, p.Wants) - 2 && p.Office != Office.Imperator) Idea(20, new Order(OrderKind.Appoint) { Person = p.Id, Office = p.Wants });
        }
        Lancer();
        foreach (var r in mine)
        {
            var info = Lore.Regions[r.Id];
            if (me.Strikes(r.Id)) Idea((58 + 3 * info.Credits) * lean.Relief, new Order(OrderKind.Relief) { Region = r.Id });
            else if (r.Rising is double rise)
            {
                // Fear holds for a while, but every crackdown makes the next one more likely. Relief comes first.
                if (rise > 50) Idea(rise * (harsh ? .8 : 1.2) * lean.Crack, new Order(OrderKind.Crackdown) { Region = r.Id });
                if (rise > lean.ReliefFrom) Idea(rise * (harsh ? 1.6 : 1.3) * lean.Relief, new Order(OrderKind.Relief) { Region = r.Id });
            }
            else if (progress > .15) Idea((9 + info.Helium * 2 + (v.RisingPublic ? 14 : 0) + v.Links(r.Id).Count(v.IsMine) * 2) * lean.Spy, new Order(OrderKind.Informants) { Region = r.Id });
        }
    }

    // ---------------------------------------------------------------- war

    sealed record Column(int From, int Free, bool Crosses);

    /// <summary>Provinces next to the target, with the legions each can spare for this attack, strongest first.</summary>
    List<Column> Columns(RegionView t)
    {
        var list = new List<Column>();
        foreach (int f in v.Links(t.Id))
        {
            if (!v.IsMine(f)) continue;
            bool crosses = Lore.Crosses(f, t.Id); if (crosses && !flies) continue;
            var r = v.Regions[f];
            // If the attack succeeds, that neighbor is no longer a threat.
            int stay = gentle ? 2 : Math.Max(1, Keep(r, threat[f] - ThreatFrom(t.Id)));
            int free = (r.Troops ?? 0) - stay;
            free = Math.Min(free, crosses ? Balance.MostFlying(me, f, t.Id) : (int)me.Helium);
            if (free > 0) list.Add(new(f, free, crosses));
        }
        list.Sort((a, b) => b.Free != a.Free ? b.Free.CompareTo(a.Free) : a.From.CompareTo(b.From));
        return list;
    }

    void War()
    {
        int most = gentle ? 1 : harsh ? 4 : 2;
        double wish = gentle ? rng.Range(.4, .8) : lean.Odds;
        var launch = mine.MaxBy(r => (r.Troops ?? 0) - keep[r.Id]);
        var missing = new double[gather.Length];

        foreach (var t in v.Regions)
        {
            if (t.Owner == v.Seat) continue;
            var rival = Rival(t.Owner);
            if (rival is { Relation: Relation.Truce }) continue;
            bool urgent = rival is { Claiming: true } && !gentle;
            double limit = urgent ? Math.Max(.3, wish - .12 * (1 + claimant!.ClaimTurns)) : wish;
            double worth = Worth(t);
            double will = rival == null || rival.Relation == Relation.War ? 1 : WarAppetite(rival) * lean.Appetite;
            if (Wide && will <= 0) will = .3; if (will <= 0 || t.Troops == null && v.Borders(t.Id)) continue;

            var columns = Columns(t);
            double sum = 0, odds = 0; int used = 0;
            foreach (var c in columns)
            {
                if (used >= most) break;
                sum += c.Free; used++;
                odds = Odds(sum, t);
                if (odds >= Math.Max(limit, .9)) break;
            }
            if (used > 0 && odds >= limit)
            {
                var plan = new List<Order>();
                if (rival is { Relation: Relation.Peace }) plan.Add(new(OrderKind.DeclareWar) { House = rival.Seat });
                foreach (var c in columns.Take(used)) plan.Add(new(OrderKind.March) { From = c.From, Region = t.Id, Amount = c.Free });
                Plan(worth * odds * aggression * will * (harsh ? 2.8 : 2.2) * Math.Pow(used, -.3), [.. plan], t.Id);
                if (Wide && used < columns.Count && odds < .97) Maybe(worth * odds * 2, [.. plan, new(OrderKind.March) { From = columns[used].From, Region = t.Id, Amount = columns[used].Free }], t.Id);
            }
            else if (Wide && used > 0 && odds > .3)
            {
                Maybe(worth * odds * 2, [.. rival is { Relation: Relation.Peace } ? [new Order(OrderKind.DeclareWar) { House = rival.Seat }] : Array.Empty<Order>(), .. columns.Take(used).Select(c => new Order(OrderKind.March) { From = c.From, Region = t.Id, Amount = c.Free })], t.Id);
            }
            else if (!gentle && columns.Count > 0 && t.Troops != null)
            {
                // Not yet. Work out how many legions are missing and where they should gather.
                double q = rival != null ? rivalForce[rival.Seat] * Balance.LastStand(rival.Regions) * Balance.HomeGround(rival.Id) : 1;
                double lack = Balance.DefensePower(t.Troops.Value + Expected(t), t.Forts, q) * 1.15 / quality - sum;
                double pull = worth * will * aggression / (1.4 + Math.Max(0, lack) / 4);
                int stage = columns[0].From; if (pull > gather[stage]) (gather[stage], missing[stage]) = (pull, lack);
            }
            else if (!gentle && columns.Count == 0 && t.Troops != null)
                foreach (int f in v.Links(t.Id))
                {
                    double lack = Balance.DefensePower(t.Troops.Value, t.Forts, 1), pull = worth * will * aggression / (1.8 + lack / 4);
                    if (v.IsMine(f) && pull > gather[f]) (gather[f], missing[f]) = (pull, lack);
                }

            Rain(t, columns, worth, will, limit, launch, rival);
        }
        Muster(missing);
    }

    void Rain(RegionView t, List<Column> columns, double worth, double will, double limit, RegionView? launch, RivalView? rival)
    {
        if (gentle && !rng.Chance(.12) || !flies || launch == null || me.RainReady > v.Turn || t.Troops == null) return;
        var sky = Lore.Regions[t.Id].World; if (sky == World.Luna && v.HomeFleet || me.LongMatch && me.Standing < Balance.BlessingStanding) return;
        if (t.Id != v.Throne && rival == null && t.Owner != Region.Rebels) return; // too costly for a quiet province
        var from = columns.Count > 0 && columns[0].Free >= (launch.Troops ?? 0) - keep[launch.Id] ? v.Regions[columns[0].From] : launch;
        bool crosses = Lore.Crosses(from.Id, t.Id);
        if (crosses && !Lore.Lane(Lore.Regions[from.Id].World, Lore.Regions[t.Id].World)) return;
        int amount = (from.Troops ?? 0) - keep[from.Id];
        if (amount < 4) return;
        // Take as many legions as the fuel allows.
        double empty = Balance.PriceOf(me, new Order(OrderKind.IronRain) { From = from.Id, Region = t.Id, Amount = 0 }).Helium, full = Balance.PriceOf(me, new Order(OrderKind.IronRain) { From = from.Id, Region = t.Id, Amount = 100 }).Helium;
        amount = Math.Min(amount, (int)((me.Helium - empty) / ((full - empty) / 100)));
        if (amount < (me.LongMatch ? Balance.GrandRain : 4)) return;
        var plan = new List<Order>();
        if (rival is { Relation: Relation.Peace }) plan.Add(new(OrderKind.DeclareWar) { House = rival.Seat });
        plan.Add(new(OrderKind.IronRain) { From = from.Id, Region = t.Id, Amount = amount });
        double sum = amount * Balance.RainBonus, odds = Odds(sum, t); int used = 1;
        foreach (var c in columns)
        {
            if (odds >= .85 || used >= 3 || gentle) break;
            if (c.From == from.Id || c.Crosses) continue;
            sum += c.Free; used++; odds = Odds(sum, t);
            plan.Add(new(OrderKind.March) { From = c.From, Region = t.Id, Amount = c.Free });
        }
        if (odds < limit) return; double score = (worth * odds * aggression - 8) * will * Math.Pow(used, -.45) * lean.Rain;
        // The fleet has to be there first. What it could do is remembered for each world.
        if (me.Orbit == sky) Plan(score, [.. plan], t.Id); else prey[(int)sky] = Math.Max(prey[(int)sky], score);
    }
    /// <summary>The best Iron Rain that is only missing a fleet over that world.</summary>
    readonly double[] prey = new double[Enum.GetValues<World>().Length];

    /// <summary>Sends the fleet to the world where it is worth most, one lane at a time.</summary>
    void Sail()
    {
        if (!flies || me.Helium < Balance.FleetFuel + 14) return; Hunt(); if (!v.Worlds.Skip(1).Any()) return; var best = v.Worlds.MaxBy(w => prey[(int)w]); double worth = prey[(int)best]; if (worth <= 0 || best == me.Orbit) return;
        var next = Lore.Toward(me.Orbit, best, v.Worlds); if (me.Helium < Balance.PriceOf(me, new Order(OrderKind.Fleet) { World = next }).Helium + 14) return;
        var (odds, way) = Balance.Guarding(v, next) is { } foe ? Approach(foe) : (1, Balance.Shell);
        if (odds > .35) Idea(worth * odds * .55 * lean.Fleet, new Order(OrderKind.Fleet) { World = next, Choice = way });
    }

    /// <summary>One House is so much larger than an equal share that the small ones can only stop it together. Harsh Houses trust nobody enough for that.</summary>
    bool RunsAway(RivalView r)
    {
        int houses = 1, all = held; foreach (var x in v.Rivals) if (x.Alive) { houses++; all += x.Regions; }
        return !gentle && !harsh && r == leader && houses > 2 && r.Regions * houses > 1.3 * all && held * houses <= all;
    }

    /// <summary>How much this House would like a war it is not yet in. 0 means it does not.</summary>
    double WarAppetite(RivalView r)
    {
        if (r.Human && !r.Claiming && progress < Balance.Welcome(skill, v.Map) && (gentle || r.Regions <= held)) return 0; // nobody waits for a person who is already ahead
        if (r.Claiming) return gentle ? .7 : 1.2;
        if (claimant != null || me.Claiming) return 0;
        if (RunsAway(r)) return 1.5; if (harsh && after < 3) return 1; // the Senate is about to count provinces
        double w = .75;
        bool room = v.Regions.Any(x => x.Owner == Region.Minor && v.Borders(x.Id));
        w *= room ? .75 : 1.15;
        if (r.Feud) w *= Balance.FeudWar;
        if (r.HasCause) w *= 1.3;
        else if (me.Standing < 30) w *= .6;
        if (r == leader) w *= .9;
        // There is no honor in trampling somebody who is still learning to stand.
        if (r.Human && !harsh && r.Regions < held * .75) w *= .25;
        if (v.IsMine(v.Throne) && held < v.ClaimRegions && !gentle) w *= 1.35; // only land is missing
        if (wars > 0) w *= gentle ? .8 : harsh ? lean.Second : .25;
        if (progress < .12) w *= .7;
        return w;
    }

    /// <summary>Raises legions where they are needed and walks idle ones toward the front.</summary>
    void Muster(double[] missing)
    {
        var income = Balance.IncomeOf(v);
        double net = income.Credits - income.Upkeep;
        bool poor = net < 0 && me.Credits < 30;
        double legion = Balance.PriceOf(me, new Order(OrderKind.Recruit) { Amount = 1 }).Credits;
        int buy = (int)Math.Min(Balance.MostRecruits, Math.Min(me.Credits / legion, me.Helium / 3));
        double total = 0; foreach (var r in mine) total += r.Troops ?? 0;
        // More legions than the income can pay for go home again, so an army only grows as far as it can be kept for some turns.
        double room = (net + me.Credits / lean.Purse) / (Balance.Wage * Balance.RealmPrice(held) * v.Pace);
        buy = (int)Math.Min(buy, Math.Max(gentle ? 2 : 1, room));
        foreach (var r in mine)
        {
            int troops = r.Troops ?? 0;
            if (buy <= 0) break;
            bool front = v.Links(r.Id).Any(l => v.Regions[l].Owner is Region.Rebels || Rival(v.Regions[l].Owner) is { Relation: Relation.War });
            if (gentle)
            {
                int want = front ? 7 : 3;
                if (troops < want + 4) Idea((front ? 46 : 30) + (want - troops) * 4, new Order(OrderKind.Recruit) { Region = r.Id, Amount = Math.Min(buy, 5) });
                continue;
            }
            int lack = Math.Max(keep[r.Id], (int)(need[r.Id] * .85)) - troops;
            double defend = lack > 0 ? 34 + Math.Min(8, lack) * 5 + (r.Id == v.Throne ? 20 : 0) + (me.Claiming ? 15 : 0) : 0;
            double attack = Math.Min(125, gather[r.Id] * 5 * lean.Gather);
            double score = Math.Max(Math.Max(defend, attack) + (troops < 3 ? 6 : 0), lean.Idle);
            if (poor) score *= .5;
            int n = (int)Math.Clamp(Math.Max(lack, attack > defend ? missing[r.Id] + 1 : 0), Math.Min(buy, 4 + (int)(Math.Max(0, me.Credits - 60) / 20)), buy);
            Idea(score * Math.Min(1, .4 + n * .14) * lean.Raise, new Order(OrderKind.Recruit) { Region = r.Id, Amount = n });
        }
        if (gentle)
        {
            foreach (var r in mine)
                if ((r.Troops ?? 0) > 4 && v.Links(r.Id).All(v.IsMine))
                    Idea(20 + r.Troops!.Value * 2, new Order(OrderKind.March) { From = r.Id, Region = rng.Pick(v.Links(r.Id)), Amount = r.Troops.Value - 2 });
            return;
        }
        // Distance over our own roads to the places that want troops. A strong wish is worth a longer walk.
        var pull = new double[v.Regions.Count];
        foreach (var r in mine)
        {
            int lack = Math.Max(keep[r.Id], need[r.Id]) - (r.Troops ?? 0);
            pull[r.Id] = Math.Max(gather[r.Id], lack > 0 ? 25 + lack * 4 + (r.Id == v.Throne ? 25 : 0) : 0);
        }
        var best = (double[])pull.Clone();
        for (int pass = 0; pass < 6; pass++)
            foreach (var r in mine)
                foreach (int l in v.Links(r.Id))
                    if (v.IsMine(l) && (flies || !Lore.Crosses(l, r.Id))) best[r.Id] = Math.Max(best[r.Id], best[l] * (Lore.Crosses(l, r.Id) ? .72 : .8));
        foreach (var r in mine)
        {
            int free = (r.Troops ?? 0) - Math.Max(1, keep[r.Id]); if (free < 2) continue;
            int next = -1; double top = pull[r.Id] * 1.15 + 1;
            foreach (int l in v.Links(r.Id))
            {
                if (!v.IsMine(l) || Lore.Crosses(l, r.Id) && (!flies || me.Helium < 12)) continue;
                double worth = best[l] * (Lore.Crosses(l, r.Id) ? .8 : .9);
                if (worth > top) { top = worth; next = l; }
            }
            if (next < 0) continue;
            int go = Lore.Crosses(next, r.Id) ? Math.Min(free, Balance.MostFlying(me, r.Id, next) - 6) : free;
            if (go >= 2) Idea((8 + Math.Min(go, 12) * 2.6 + top * .25) * 1.2 * lean.Move, new Order(OrderKind.March) { From = r.Id, Region = next, Amount = go });
        }
    }

    // ---------------------------------------------------------------- land, laws and rivals

    void Land()
    {
        double left = 1 - progress;
        foreach (var r in mine)
        {
            bool risky = need[r.Id] > (r.Troops ?? 0) + 2;
            if (me.Strikes(r.Id)) continue; // nobody would lift a stone
            if (me.Credits > 24 && me.Helium > 9 && !risky && left > .2)
                Idea((20 + 72 * left - 5 * (r.Mines + r.Markets)) * self.Build * 2.2 * lean.Build, new Order(OrderKind.Build) { Region = r.Id, Works = me.Helium < 25 && (Balance.MineCredits(r.Id) == 0 || r.Mines < r.Markets) ? Works.Mines : Works.Markets });
            if (!gentle && r.Forts < Balance.MaxWorks && me.Credits > 26 && (threat[r.Id] > 4 || r.Id == v.Throne))
                Idea(((r.Id == v.Throne ? 34 : 14) + Math.Min(14, threat[r.Id]) - r.Forts * 5 + (me.Claiming && r.Id == v.Throne ? 20 : 0)) * self.Guard * .7 * lean.Forts, new Order(OrderKind.Build) { Region = r.Id, Works = Works.Forts });
        }
    }

    void Court()
    {
        foreach (var t in v.Regions)
        {
            // The road through the Senate is quick for whoever knows it, so only Harsh Houses take it early.
            if (t.Id == Lore.Citadel && progress < (gentle ? .6 : harsh ? 0 : .3)) continue;
            if (t.Owner == Region.Minor && v.Borders(t.Id))
            {
                double gain = Balance.CourtGain(me, t.Id), visits = Math.Ceiling((100 - t.Favor) / gain);
                Idea((Worth(t) * .8 + t.Favor * .35 - visits * 3) * self.Court * lean.Court, new Order(OrderKind.Court) { Region = t.Id }, t.Id);
            }
            else if (t.Owner == Region.Rebels) Idea(Worth(t) * 1.05 * lean.Court, new Order(OrderKind.Parley) { Region = t.Id }, t.Id);
        }
    }

    void Laws()
    {
        foreach (var law in Lore.Reforms)
        {
            if (me.Has(law.Key)) continue;
            double s = 12 + me.Influence * .22;
            foreach (var (c, l) in law.Effects) s += l * (me.Mood(c).Hold < 66 || c == Color.Red ? 1.2 : .3);
            if (me.Mood(Color.Gold).Loyalty < 55 && law.Key == "sky") s -= 40;
            if (law.Key is "merit" && !gentle) s += 6 * aggression; if (law.Key == "lungs") s += 8;
            // Laws last for the whole match, so a strong player passes them early.
            Idea(s * (gentle ? .8 : 4.4) * self.Law * (1 - .5 * progress) * lean.Law, new Order(OrderKind.Reform) { Key = law.Key });
        }
    }

    void Diplomacy()
    {
        double total = mine.Sum(x => x.Troops ?? 0);
        bool spare = me.Influence > 35;
        foreach (var r in v.Rivals)
        {
            if (!r.Alive || r.Human && progress < Balance.Welcome(skill, v.Map)) continue;
            bool touches = v.Regions.Any(x => x.Owner == r.Seat && v.Borders(x.Id));
            if (r.Relation == Relation.War && !r.Claiming && !me.Claiming && WantsPeace(r, total, touches) && !r.Remembers && !Blood(r) && rng.Chance(gentle ? .25 : .45)) OfferPeace(r);
            var champion = r.Circle.Serving(Office.Heir);
            int my = (me.Holder(Office.Heir)?.Blade ?? 0) + (me.Id == HouseId.Bellona ? 1 : 0), his = (champion?.Blade ?? 5) + (r.Id == HouseId.Bellona ? 1 : 0);
            // To the death only when the odds are clear, because the own champion may be the one who dies.
            if (my > his + (gentle ? 0 : 1)) Idea(self.Duel * 18 + 6 * (my - his) + (me.Standing < Balance.ClaimStanding && held >= v.ClaimRegions - 2 ? 25 : 0) + (r.Claiming ? 10 : 0) - (1 - lean.Duel) * 40, new Order(OrderKind.Duel) { House = r.Seat, Choice = my > his + (me.Id == HouseId.Bellona ? 1 : 2) ? Balance.ToTheDeath : Balance.ToAYield, Stances = Fight(champion), Mercy = Spares(champion) });
            if (r.Circle.Any(p => p.GuestOf < 0) && spare && self.Scheme > 0)
            {
                int cunning = me.Holder(Office.Politico)?.Cunning ?? 0, guard = r.Circle.Serving(Office.Politico)?.Cunning ?? 3;
                var mark = gentle ? rng.Pick(r.Circle.Where(p => p.GuestOf < 0).ToList()) : r.Circle.Where(p => p.GuestOf < 0).MinBy(p => (p.Trait == Trait.Devoted ? 20 : p.Trait == Trait.Proud ? -6 : 0) + (int)p.Office * 2)!;
                Idea((12 + (cunning - guard) * 5 + (r.Claiming ? 20 : 0) + (r.Relation == Relation.War ? 8 : 0) + (r == leader ? 6 : 0)) * self.Scheme * lean.Bribe, new Order(OrderKind.Suborn) { House = r.Seat, Person = mark.Id });
            }
        }
    }

    bool WantsPeace(RivalView r, double total, bool touches)
    {
        if (claimant != null) return true; // everyone else can wait
        if (!touches) return true; if (RunsAway(r)) return false;
        double strength = total * quality / Math.Max(1, r.Regions * 5.0 * rivalForce[r.Seat]);
        bool tired = me.Mood(Color.Red).Hold < 50 || me.Mood(Color.Gray).Hold < 50;
        return strength < (gentle ? .6 : wars > 1 ? 1.1 : .75) * self.Trust * lean.Peace || tired && strength < 1.2 * self.Trust * lean.Peace;
    }

    /// <summary>What a cautious planner does not even consider, for a House that can find out whether it would work.</summary>
    void Unlikely()
    {
        foreach (var r in v.Rivals.Where(r => r.Alive)) if (r.Relation == Relation.War) Maybe(60, [new(OrderKind.OfferTruce) { House = r.Seat }]);
        foreach (var r in mine.OrderByDescending(r => threat[r.Id]).Take(3)) { int most = (int)Math.Min(Balance.MostRecruits, Math.Min(me.Credits / Math.Max(1, Balance.PriceOf(me, new Order(OrderKind.Recruit) { Region = r.Id, Amount = 1 }).Credits), me.Helium / 3)); if (most > 1) Maybe(40 + threat[r.Id], [new(OrderKind.Recruit) { Region = r.Id, Amount = most }]); }
        if (me.Helium > 25) Maybe(45, [new(OrderKind.Sell) { Amount = (int)Math.Min(Checker.MaxSale, me.Helium - 12) }]);
        foreach (var r in mine.OrderByDescending(r => Lore.Regions[r.Id].Helium - 2 * r.Mines).Take(2)) if (!me.Strikes(r.Id)) Maybe(35, [new(OrderKind.Build) { Region = r.Id, Works = Works.Mines }]);
        foreach (var c in Enum.GetValues<Color>()) if (me.Mood(c) is { Loyalty: < 85 } m && m.Hold >= lean.Hold) Maybe(75 - .6 * m.Loyalty, [new(OrderKind.Favor) { Color = c }]);
    }

    int Choose(Decision d)
    {
        var options = Events.Of(d.Key).Options;
        var rival = Rival(d.FromHouse);
        if (Events.IsDuel(d.Key))
        {
            int my = (me.Holder(Office.Heir)?.Blade ?? 0) + (me.Id == HouseId.Bellona ? 1 : 0), his = (rival?.Circle.Serving(Office.Heir)?.Blade ?? 5) + (rival?.Id == HouseId.Bellona ? 1 : 0);
            return my >= his - (d.Key == "yield" ? 5 : 2) || me.Id == HouseId.Bellona ? 0 : 1;
        }
        if (d.Key == "truce")
        {
            if (rival == null || rival.Claiming || Resents(rival) || Hates(rival)) return 1;
            bool touches = v.Regions.Any(x => x.Owner == rival.Seat && v.Borders(x.Id));
            return WantsPeace(rival, mine.Sum(x => x.Troops ?? 0) * .85, touches) ? 0 : 1;
        }
        if (d.Key == "guest") return ChooseGuest(rival); if (d.Key is "base" or "refuge") return ChooseBase(d);
        if (gentle) return rng.Int(options.Length);
        // Whoever pays for peace has better things to do than to hate: a war elsewhere, or a claim.
        if (d.Key == "feud") return rival == null || me.Id == HouseId.Bellona && !me.Claiming ? 1 : me.Credits > 45 && (wars > 0 || me.Claiming || held >= v.ClaimRegions - 2) ? 0 : 2;
        if (d.Key == "quarrel") return me.Influence > Balance.QuarrelPrice + 15 ? 2 : me.Circle.Find(p => p.Id == d.Person) is { } one && me.Circle.Find(p => p.Id == d.Other) is { } two && Math.Abs(one.Loyalty - two.Loyalty) > 20 ? one.Loyalty < two.Loyalty ? 0 : 1 : 3;
        double Mood(Color c) => me.Mood(c).Hold;
        return d.Key switch
        {
            "song" => Mood(Color.Gold) < 62 && me.Mood(Color.Red).Loyalty > 55 ? 1 : 0,
            "ledger" => Mood(Color.Copper) > 70 && me.Credits < 60 ? 0 : 1,
            "captain" => Mood(Color.Gray) < 55 && Mood(Color.Blue) > 70 ? 1 : 0,
            "gala" => me.Credits > 50 ? 0 : 1,
            "heirloom" => me.Standing < Balance.ClaimStanding && Mood(Color.Gold) > 68 ? 1 : 0,
            "quarterly" => me.Helium > 24 ? 0 : 1,
            "ambition" => me.Credits > 24 ? 0 : 1,
            "dockstrike" => Mood(Color.Copper) < 62 && Mood(Color.Silver) > 70 ? 1 : 0,
            "deserter" => me.Credits > 30 ? 0 : 1,
            "carver" => me.Influence > 20 ? 0 : 1,
            "institute" => me.Credits > 40 && Mood(Color.Gold) < 75 ? 0 : 1,
            "obsidians" => me.Credits > 60 && Mood(Color.Gold) < 70 ? 0 : 1,
            "bloodprice" => me.Credits > 40 && Mood(Color.Gold) > 65 ? 0 : 1,
            "sect" => Mood(Color.Gold) < 62 && Mood(Color.Blue) > 72 ? 1 : 0,
            "opera" => Mood(Color.Gold) < 66 ? 1 : 0,
            "slingblades" => me.Credits > 20 ? 0 : 1,
            "stranger" => me.Influence > 30 ? 0 : 1, "luxury" => me.Credits < 40 ? 0 : 1,
            "oath" => Mood(Color.Gold) > 63 ? 0 : 1,
            "captain_sails" => Mood(Color.Blue) > 75 ? 1 : 0, "collapse_gift" => me.Helium < 30 && Mood(Color.Red) > 60 ? 0 : 1, "ledger_again" => 1, "ledger_verdict" => me.Credits < 30 && Mood(Color.Silver) > 70 ? 0 : 1,
            "song_spreads" => Mood(Color.Gold) < 62 && Mood(Color.Red) > 65 ? 1 : 0, "bloodprice_child" => me.Credits > 45 ? 0 : 1, "quarterly_interest" => me.Helium > 32 ? 0 : 1,
            _ => 0,
        };
    }
}
