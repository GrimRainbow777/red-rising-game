namespace RedRising.Rules;

/// <summary>What people and Houses remember of each other: the ties in a circle, the feuds between Houses, and the answers that come back.</summary>
public sealed partial class Engine
{
    // ---------------------------------------------------------------- the ties in a circle

    /// <summary>Every two people of a circle have a tie, nobody has one with somebody who is gone, and every House keeps a page for each other one. Matches from before version 0.7 get theirs here.</summary>
    void Remember(House h) { if (!Settled(h)) Renew(h); }
    void Renew(House h)
    {
        h.Ties.RemoveAll(t => h.Circle.All(p => p.Id != t.A) || h.Circle.All(p => p.Id != t.B));
        for (int i = 0; i < h.Circle.Count; i++) for (int j = i + 1; j < h.Circle.Count; j++)
        {
            var (a, b) = (h.Circle[i], h.Circle[j]); if (h.Tie(a.Id, b.Id) == null) h.Ties.Add(new() { A = a.Id, B = b.Id, Value = Balance.FirstTie(a, b) });
        }
        if (h.Feuds.Length != S.Houses.Count) h.Feuds = [.. S.Houses.Select(x => x.Seat < h.Feuds.Length ? h.Feuds[x.Seat] : new Feud())];
    }
    /// <summary>Nothing has changed: there is one tie for every two people, and a page for every House.</summary>
    bool Settled(House h)
    {
        int n = h.Circle.Count; if (h.Ties.Count != n * (n - 1) / 2 || h.Feuds.Length != S.Houses.Count) return false;
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) { bool found = false; foreach (var t in h.Ties) if (t.Joins(h.Circle[i].Id) && t.Joins(h.Circle[j].Id)) { found = true; break; } if (!found) return false; }
        return true;
    }
    static void Bind(House h, int a, int b, double by, string why = "")
    {
        if (h.Tie(a, b) is not { } t) return; t.Value = Math.Clamp(t.Value + by, -100, 100); if (why != "") t.Why = why;
    }
    static string First(Person p) => p.Name.Split(' ')[0];

    /// <summary>Time does its work between those who sit at the same table.</summary>
    void AgeTies(House h) { Remember(h); foreach (var t in h.Ties) t.Value = Balance.Grown(h, t, pace); }
    /// <summary>Whoever loses a friend asks what it was for.</summary>
    void Mourn(House h, Person gone, bool dead)
    {
        foreach (var t in h.Ties.Where(t => t.Joins(gone.Id) && Balance.Between(t.Value) == Bond.Friends).ToList())
        {
            if (h.Circle.Find(p => p.Id == t.Other(gone.Id)) is not { } friend) continue; double before = friend.Loyalty; friend.AddLoyalty(-(dead ? Balance.MournsDeath : Balance.MournsTreason));
            Tell(h, NewsKind.Bad, dead ? $"{friend.Name} has buried a friend. {First(gone)} died for your House, and it costs you {before - friend.Loyalty:0} loyalty of {First(friend)}." : $"{friend.Name} was a friend of {First(gone)}, and has {before - friend.Loyalty:0} less loyalty to you.", tale: Own);
        }
    }
    /// <summary>The answer to two people who cannot sit at one table.</summary>
    public void Quarrel(House h, Decision d, int answer)
    {
        if (h.Circle.Find(p => p.Id == d.Person) is not { } a || h.Circle.Find(p => p.Id == d.Other) is not { } b) return;
        switch (answer)
        {
            case 0 or 1:
                var (up, down) = answer == 0 ? (a, b) : (b, a); up.AddLoyalty(Balance.QuarrelChosen); down.AddLoyalty(-Balance.QuarrelPassed); Bind(h, a.Id, b.Id, -Balance.QuarrelHurt, $"You took the side of {First(up)}, and {First(down)} has not forgotten it."); break;
            case 2:
                a.AddLoyalty(Balance.QuarrelPeace); b.AddLoyalty(Balance.QuarrelPeace); if (h.Tie(a.Id, b.Id) is { } t) (t.Value, t.Why) = (0, "They shook hands before the whole House."); break;
            default: a.AddLoyalty(-Balance.QuarrelIgnored); b.AddLoyalty(-Balance.QuarrelIgnored); break;
        }
    }
    /// <summary>Two people of the circle who hate each other enough to say so in front of the House, and the turn on which they may do it again is set.</summary>
    bool Quarrels(House h)
    {
        bool Here(int id) { foreach (var p in h.Circle) if (p.Id == id) return p.GuestOf < 0; return false; }
        Tie? t = null; foreach (var x in h.Ties) if (x.Value <= Balance.RiftAt && x.Quiet <= S.Turn && (t == null || x.Value < t.Value) && Here(x.A) && Here(x.B)) t = x;
        if (t == null || !rng.Chance(Balance.QuarrelChance(pace))) return false;
        t.Quiet = S.Turn + Balance.QuarrelRest(pace); h.Decisions.Add(new Decision { Id = S.NextId++, Key = "quarrel", Person = t.A, Other = t.B }); return true;
    }

    // ---------------------------------------------------------------- the feuds between Houses

    /// <summary>Adds to what lies between two Houses, or takes from it. The first sentence is told by whoever did it, the second one by the other side. They say what the blood is about, so a kind deed has none.</summary>
    void Blood(House by, House on, double heat, string did = "", string suffered = "")
    {
        if (by == on || S.Lesson != null) return; Remember(by); Remember(on); double before = by.Heat(on.Seat), now = Math.Clamp(before + heat, 0, 100);
        by.Feuds[on.Seat].Heat = on.Feuds[by.Seat].Heat = now; if (did != "") (by.Feuds[on.Seat].Why, on.Feuds[by.Seat].Why) = (did, suffered);
        if (before < Balance.BloodFeud == now < Balance.BloodFeud) return;
        if (now >= Balance.BloodFeud)
        {
            by.Feuds[on.Seat].Quiet = on.Feuds[by.Seat].Quiet = S.Turn + 2;
            TellAll(NewsKind.Politics, $"There is a blood feud between {NameOf(by)} and {NameOf(on)}. Until it ends, both have a just cause for war.", tale: new("feud") { By = by.Seat, On = on.Seat });
        }
        else TellAll(NewsKind.Politics, $"The blood feud between {NameOf(by)} and {NameOf(on)} is over.", tale: new("feud over") { By = by.Seat, On = on.Seat });
    }
    /// <summary>Feuds cool in peace.</summary>
    void Feuds()
    {
        if (S.Lesson != null) return;
        foreach (var a in Alive) foreach (var b in Alive) if (b.Seat > a.Seat && a.Relations[b.Seat] != Relation.War && a.Heat(b.Seat) > 0) Blood(a, b, -Balance.BloodCools(pace));
    }
    /// <summary>Somebody comes between two Houses with a feud and asks one of them to end it. That can happen in the middle of a war, and it does not end the war.</summary>
    bool Peacemaker(House h)
    {
        House? foe = null; foreach (var x in Alive) if (x != h && h.Heat(x.Seat) >= Balance.BloodFeud && h.Feuds[x.Seat].Quiet <= S.Turn && (foe == null || h.Heat(x.Seat) > h.Heat(foe.Seat))) foe = x;
        if (foe == null || !rng.Chance(Balance.FeudChance(pace))) return false;
        h.Feuds[foe.Seat].Quiet = foe.Feuds[h.Seat].Quiet = S.Turn + Balance.FeudRest(pace); h.Decisions.Add(new Decision { Id = S.NextId++, Key = "feud", FromHouse = foe.Seat }); return true;
    }
    public void PayBlood(House h, Decision d)
    {
        Honor(h, 3); if (d.FromHouse < 0 || S.Houses[d.FromHouse] is not { Alive: true } foe) return;
        foe.Credits += Balance.FeudPrice;
        Tell(foe, NewsKind.Politics, $"{NameOf(h)} has paid you the price of blood, before a White and in silver: +{Balance.FeudPrice} credits.", tale: new("blood paid") { By = h.Seat, On = foe.Seat }); Blood(h, foe, -Balance.BloodPaid);
    }
    public void SwearBlood(House h, Decision d)
    {
        h.Mood(Color.Gold).AddLoyalty(Balance.FeudGold); if (d.FromHouse >= 0 && S.Houses[d.FromHouse] is { Alive: true } foe) Blood(h, foe, Balance.FeudOath, "You swore never to forget it.", "They swore never to forget it.");
    }

    // ---------------------------------------------------------------- answers that come back

    void Promise(House h, EventOption o)
    {
        if (o.Echo != "" && S.Lesson == null && rng.Chance(Balance.EchoChance)) h.Echoes.Add(new(o.Echo, S.Turn + Balance.EchoTurns(pace, rng.Int(3))));
    }
    /// <summary>What the memory of this House brings to the table on a new morning, before anything comes up by chance.</summary>
    bool Recalls(House h)
    {
        if (S.Lesson != null) return false;
        while (h.Echoes.Count > 0 && h.Echoes.Find(x => x.Due <= S.Turn) is { } x)
        {
            h.Echoes.Remove(x); var ev = Events.Of(x.Key); if (ev.When != null && !ev.When(S, h)) continue;
            h.Decisions.Add(new Decision { Id = S.NextId++, Key = x.Key }); return true;
        }
        return Quarrels(h) || Peacemaker(h);
    }
}
