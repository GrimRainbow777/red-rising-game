namespace RedRising.Rules;

/// <summary>
/// What people say, in the voice of their Color. Every line is written for the game: none is taken from the books, and none names a character.
/// The texts stand in Speech.Streets.cs and Speech.Voices.cs. A line only fits when all of its tags are true, and the more it knows about the moment, the sooner it is picked.
/// </summary>
public static partial class Speech
{
    public sealed record Line(string[] When, string Text);
    static readonly Dictionary<string, Line[]> lines = Read(Streets).Concat(Read(Voices)).ToLookup(p => p.Key, p => p.Value).ToDictionary(g => g.Key, g => g.SelectMany(l => l).ToArray());
    // The streets and the windows both have a voice for Gold, so those of the windows are kept apart by their name.
    static IEnumerable<KeyValuePair<string, Line[]>> Read(string text)
    {
        string voice = ""; string[] when = []; var all = new List<(string Voice, Line Line)>(); string kind = text == Voices ? "window " : "";
        foreach (var raw in text.Split('\n')) { var s = raw.Trim(); if (s == "") continue; if (s[0] == '[') voice = kind + s[1..^1]; else if (s[0] == '@') when = s[1..].ToLowerInvariant().Split(' '); else all.Add((voice, new(when, s))); }
        return all.GroupBy(x => x.Voice).Select(g => new KeyValuePair<string, Line[]>(g.Key, [.. g.Select(x => x.Line)]));
    }
    /// <summary>All voices, for the tests: the Colors of the streets by name, and those of the windows behind the word "window".</summary>
    public static IReadOnlyDictionary<string, Line[]> All => lines;

    /// <summary>What nobody in the middle of it could keep quiet about.</summary>
    static readonly HashSet<string> loud = ["strike", "siege", "rain", "uprising", "rebel", "plague", "vipers", "gas", "triumph", "breaking", "guest", "death", "broken", "claim", "feud"];
    /// <summary>
    /// One line for somebody. The same person says the same thing until the turn changes, or until they are asked again, which is what nth counts.
    /// Lines in heard are left out as long as others fit. Null when nobody has written a line that fits.
    /// </summary>
    public static string? Say(string voice, IReadOnlySet<string> now, int who, int turn, int nth = 0, ICollection<string>? heard = null)
    {
        if (!lines.TryGetValue(voice, out var all)) return null; string? best = null; double least = double.MaxValue;
        for (int i = 0; i < all.Length; i++)
        {
            var l = all[i]; if (!l.When.All(t => t == "any" || now.Contains(t))) continue; bool plain = l.When[0] is "any" or "calm";
            double weight = plain ? 1 : l.When.Any(loud.Contains) ? 7 : l.When.Length > 1 ? 5 : 2.5; if (heard?.Contains(l.Text) == true) weight *= .001;
            double u = (new Rng(((ulong)(uint)who << 32) ^ (ulong)(uint)(turn * 7919 + nth * 104729 + i)).Next() >> 12) / (double)(1UL << 52), at = -Math.Log(Math.Max(u, 1e-12)) / weight; if (at < least) (least, best) = (at, l.Text);
        }
        return best;
    }

    // ------------------------------------------------------------ what is true at this moment

    /// <summary>The six Colors whose mood the rules know. Everybody else feels like the Reds below, or like the Coppers in between.</summary>
    static Color Heart(string voice) => voice switch { "Gold" => Color.Gold, "Silver" or "Violet" => Color.Silver, "Copper" or "Yellow" or "White" => Color.Copper, "Blue" or "Green" => Color.Blue, "Gray" or "Obsidian" => Color.Gray, _ => Color.Red };
    static void Mood(HashSet<string> t, Mood m) { bool afraid = m.Fear >= 40 && m.Fear > m.Loyalty; if (afraid) t.Add("afraid"); else if (m.Loyalty >= 58) t.Add("loyal"); if (m.Loyalty < 35) t.Add("bitter"); }

    /// <summary>What somebody of this voice sees around them in the streets of a province. Extra is what only the picture of the city knows, such as the kind of place. It holds nothing that the player may not know.</summary>
    public static HashSet<string> Around(PlayerView v, int region, string voice, params string[] extra)
    {
        var r = v.Regions[region]; var info = Lore.Regions[region]; var t = new HashSet<string>(extra) { info.World.ToString().ToLowerInvariant() }; var owner = v.Rival(r.Owner); bool mine = v.IsMine(region);
        foreach (var word in info.Name.ToLowerInvariant().Split(' ')) t.Add(word);
        if (r.Owner == Region.Rebels) t.Add("rebel"); else if (mine) t.Add("yours"); else if (owner != null) t.Add("rival"); if ((mine ? v.Me.Id : owner?.Id) is { } house) t.Add(house.ToString().ToLowerInvariant());
        if (mine)
        {
            var red = v.Me.Mood(Color.Red); if (v.Me.Strikes(region) || red.Obedience >= Obedience.Striking) t.Add("strike"); else if (red.Obedience == Obedience.Slowing) t.Add("slow"); Mood(t, v.Me.Mood(Heart(voice)));
            if (v.Me.Quota != Quota.Standard) t.Add(v.Me.Quota.ToString().ToLowerInvariant()); if (r.CrueltyEnds >= v.Turn && r.Cruelty != "") t.Add(r.Cruelty); if (v.Me.Has("census")) t.Add("census"); if (v.Me.DocksShut) t.Add("docks");
        }
        if (mine ? v.Rivals.Any(x => x.Alive && x.Relation == Relation.War) : owner?.Relation == Relation.War) t.Add("war"); if (mine ? v.Rivals.Any(x => x.Alive && x.Relation == Relation.Truce) : owner?.Relation == Relation.Truce) t.Add("truce");
        if (r.Troops == 0) t.Add("empty"); if (v.RisingPublic && r.Owner != Region.Rebels) t.Add("rising"); if (v.TruthTold) t.Add("truth"); if (v.DockRule == DockRule.Closed) t.Add("docks"); if (v.DockRule == DockRule.Toll) t.Add("toll"); if (v.Me.Claiming || v.Rivals.Any(x => x.Claiming)) t.Add("claim");
        string screens = mine ? v.Me.ScreensUntil >= v.Turn ? v.Me.Screens : "" : owner?.Screens ?? ""; if (screens != "") t.Add(screens == Balance.Buy ? "bought" : screens);
        if (v.Happenings.Any(h => h.Kind == HappeningKind.Screens && h.Detail == Balance.Bend && h.Attacker == r.Owner)) t.Add("bend");
        if (r.Owner >= 0 && (v.Me.Circle.Any(p => p.GuestOf == r.Owner) || v.Rivals.Any(x => x.Circle.Any(p => p.GuestOf == r.Owner)))) t.Add("guest");
        foreach (var h in v.Happenings.Where(h => h.Region == region)) switch (h.Kind)
        {
            case HappeningKind.Battle: t.Add("siege"); break; case HappeningKind.IronRain: t.Add("siege"); t.Add("rain"); break; case HappeningKind.Triumph: t.Add("triumph"); break;
            case HappeningKind.Uprising: t.Add(h.Mood == Uprising.Strike ? "strike" : "uprising"); break;
        }
        if (v.Happenings.Any(h => h.Kind == HappeningKind.Duel)) t.Add("duel");
        if (!t.Overlaps(["strike", "siege", "uprising", "rebel"])) t.Add("calm"); return t;
    }

    /// <summary>What is on the mind of somebody in the inner circle of the player.</summary>
    public static HashSet<string> OfCircle(PlayerView v, Person p, params string[] extra)
    {
        var t = new HashSet<string>(extra) { p.Trait.ToString().ToLowerInvariant() };
        if (p.GuestOf >= 0) { t.Add("guest"); if (v.Rival(p.GuestOf)?.Id == HouseId.Raa) t.Add("raa"); return t; }
        if (v.Me.Everyone.Contains(p) && !v.Me.Circle.Contains(p)) { t.Add("waiting"); if (p.Loyalty < 42) t.Add("low"); return t; } if (p.Sworn) t.Add("sworn");
        if (p.Loyalty < Balance.Breaking) t.Add("breaking");
        else
        {
            t.Add(p.Office.ToString().ToLowerInvariant()); if (v.Rivals.Any(r => r.Alive && r.Relation == Relation.War)) t.Add("war"); else t.Add("peace"); if (v.Me.Claiming) t.Add("claim"); foreach (var tie in v.Me.Ties) if (tie.Joins(p.Id)) { var bond = Balance.Between(tie.Value); if (bond == Bond.Rift) t.Add("rift"); else if (bond == Bond.Friends) t.Add("friend"); } if (p.Blade >= 8) t.Add("brave"); if (p.Cunning >= 8) t.Add("sly");
            if (p.Loyalty < 42) t.Add("low"); else if (p.Wants == p.Office) t.Add("content"); if (p.Wants != p.Office) { t.Add("wants"); t.Add("for" + p.Wants.ToString().ToLowerInvariant()); }
        }
        return t;
    }
    /// <summary>What the one who speaks for a Color has come to say.</summary>
    public static HashSet<string> OfColor(PlayerView v, Color c)
    {
        var m = v.Me.Mood(c); bool afraid = m.Fear > m.Loyalty && m.Obedience <= Obedience.Slowing; var t = new HashSet<string> { afraid ? "afraid" : m.Obedience.ToString().ToLowerInvariant() };
        if (v.Me.Quota == Quota.Brutal) t.Add("brutal"); if (v.Me.Quota == Quota.Merciful && m.Obedience <= Obedience.Slowing) t.Add("merciful"); if (v.DockRule == DockRule.Closed || v.Me.DocksShut) t.Add("docks"); if (v.Me.Has("census") && m.Obedience == Obedience.Willing) t.Add("census"); if (v.TruthTold) t.Add("truth"); return t;
    }
    /// <summary>How the head of a rival House speaks to the player.</summary>
    public static HashSet<string> OfRival(PlayerView v, RivalView r)
    {
        var t = new HashSet<string> { r.Id.ToString().ToLowerInvariant(), r.Relation.ToString().ToLowerInvariant() }; if (r.Claiming) t.Add("claim"); if (r.HasCause && r.Relation == Relation.Peace) t.Add("cause"); if (v.Mine.Count() < 3) t.Add("weak"); if (r.Remembers) { t.Add("broken"); t.Remove("peace"); } if (r.Feud) { t.Add("feud"); t.Remove("peace"); }
        if (v.League == v.Seat && r.Relation != Relation.Truce) { t.Add("league"); t.Remove("peace"); } if (r.Broken > 0 && !r.Remembers) { t.Add("betrayed"); t.Remove("peace"); } else if (r.Seat < v.Me.Feuds.Length && v.Me.Feuds[r.Seat].Kept > 0 && !r.Feud && r.Relation != Relation.War) t.Add("kept");
        if (v.Me.Circle.Any(p => p.GuestOf == r.Seat)) t.Add("guest"); return t;
    }
    /// <summary>Who speaks for a Color before the player.</summary>
    public static string Speaker(Color c) => c switch
    {
        Color.Gold => "The eldest of your bannermen", Color.Silver => "Your first banker", Color.Copper => "The head of your chancery", Color.Blue => "The helmBlue of your flagship", Color.Gray => "The oldest sergeant of your guard", _ => "The headTalk of your mines",
    };
}
