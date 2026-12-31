namespace RedRising.Rules;

public static partial class Broadcast
{
    // ------------------------------------------------------------ programs for quiet turns

    sealed record Show(Channel Channel, string[] When, string Footage, string Speaker, string Headline, string Lead, string Facts);
    static readonly Show[] shows = [.. ReadPrograms(Programs)];
    static IEnumerable<Show> ReadPrograms(string text)
    {
        Channel c = default; string[] when = []; string footage = "", speaker = "";
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim(); if (line == "") continue; if (line[0] == '[') { c = Enum.Parse<Channel>(line[1..^1]); continue; }
            if (line[0] == '@') { var p = line[1..].Split('>'); when = p[0].Split(' ', StringSplitOptions.RemoveEmptyEntries); var x = p[1].Split(' ', StringSplitOptions.RemoveEmptyEntries); (footage, speaker) = (x[0], x[1]); continue; }
            var s = line.Split('|', StringSplitOptions.TrimEntries); yield return new(c, when, footage, speaker, s[0], s[1], s[2]);
        }
    }
    /// <summary>What a channel shows beside the news: films, serials, advice and advertisements. Every match has its own order, a new one each turn, and nothing comes back before the others have had their turn.</summary>
    public static IReadOnlyList<Story> Fillers(PlayerView v, int turn, Channel c)
    {
        if (SignalAt(v, turn) == Signal.Black) return [new(turn, c, "filler", "The pyramid", Dark[(v.Salt + turn + (int)c * 5) % Dark.Length], "You have switched off the screens. The people see a black square with a pyramid, and nothing of what stands here.", -1, "black", "", 0, false)];
        bool empire = v.Regions.Count > Lore.Citadel; bool Fits(string w) => w switch { "mars" => !empire, "empire" => empire, "known" => v.RisingPublic, "hidden" => !v.RisingPublic, _ => false }; if (v.Turn == 1 && turn == 1 && Moment(v, c, "first", v.Rivals.Count + 1) is { } first) return [first];
        // When the Rising speaks up some programs go and others come, and the order of all the rest stays as it was.
        var all = shows.Where(s => s.Channel == c && s.When.All(w => w is "known" or "hidden" || Fits(w))).ToList(); int n = all.Count; new Rng((ulong)(v.Salt * 4 + (int)c)).Shuffle(all); return [Air(v, turn, new[] { 0, n / 2, n / 3, n / 4, n / 5 }.Select(i => all[(turn + i) % n]).First(s => s.When.All(Fits)))];
    }
    /// <summary>The program that belongs to this evening and to no other: the clock beside the empty chair, or the last evenings before the Senate decides.</summary>
    static Story? Special(PlayerView v)
    {
        if (v.Over || SignalOf(v) == Signal.Black) return null; var rival = v.Rivals.Where(r => r is { Alive: true, Claiming: true }).OrderBy(r => r.ClaimHold - r.ClaimTurns).FirstOrDefault(); string word = v.Me.Claiming ? "mine" : rival != null ? "claim" : v.Turns - v.Turn is >= 0 and < 5 ? "late" : ""; if (word == "") return null;
        return Moment(v, Channel.Society, word, word switch { "mine" => v.ClaimHold - Math.Max(0, v.Me.ClaimTurns), "claim" => rival!.ClaimHold - Math.Max(0, rival.ClaimTurns), _ => v.Turns - v.Turn + 1 }, rival);
    }
    /// <summary>A program for one moment. N is how many turns are left, or how many Houses there are.</summary>
    static Story? Moment(PlayerView v, Channel c, string word, int n, RivalView? rival = null)
    {
        var all = shows.Where(s => s.Channel == c && s.When is [var w] && w == word).ToList(); if (all.Count == 0) return null; string[] rivals = [.. v.Rivals.Select(r => "House " + Lore.Of(r.Id).Name)];
        return Air(v, Last(v), all[(v.Salt + n) % all.Count], new() { ["Left"] = Turns(n), ["N"] = Count(n), ["A"] = "House " + Lore.Of(word == "claim" ? rival!.Id : v.Me.Id).Name, ["Seat"] = v.Prize, ["T"] = Lore.InText(v.Throne), ["Rivals"] = rivals.Length == 1 ? rivals[0] : string.Join(", ", rivals[..^1]) + " and " + rivals[^1] }) with { Region = word is "claim" or "mine" ? v.Throne : -1 };
    }
    /// <summary>Small numbers are written out where somebody speaks them.</summary>
    static string Count(int n) => n is > 1 and < 8 ? new[] { "two", "three", "four", "five", "six", "seven" }[n - 2] : $"{n}";
    static string Turns(int n) => n <= 1 ? "1 turn" : $"{n} turns";
    static Story Air(PlayerView v, int turn, Show s, Dictionary<string, string>? more = null)
    {
        Channel c = s.Channel;
        // A program about a place is made somewhere else each time, first of all where the player has land.
        var where = v.Mine.Concat(v.Regions.Where(r => Balance.Capital(r.Id))).Where(r => r.Owner != Region.Rebels).Select(r => r.Id).DefaultIfEmpty(0).ToList();
        var best = v.Rivals.Where(r => r.Alive).Select(r => (r.Id, r.Standing)).Append((v.Me.Id, v.Me.Standing)).MaxBy(x => x.Item2).Item1;
        Dictionary<string, string> Slots(int region) { var world = Lore.Of(Lore.Regions[region].World); return new() { ["P"] = Lore.InText(region), ["at"] = Lore.Where(region), ["on"] = world.Id == World.Belt ? "in the Belt" : "on " + world.Name, ["Fav"] = "House " + Lore.Of(best).Name }; }
        bool place = (s.Headline + s.Lead + s.Facts).Contains("{P}") || (s.Headline + s.Lead + s.Facts).Contains("{at}"); int region = where[(v.Salt + turn * 5 + (int)c) % where.Count];
        if (place && (Fill(s.Headline, Slots(region)).Length > LongestHeadline || Fill(s.Lead, Slots(region)).Length > LongestLead)) region = where.MinBy(r => Lore.Where(r).Length); var slots = Slots(region); foreach (var (k, x) in more ?? []) slots[k] = x;
        return new(turn, c, "filler", Fill(s.Headline, slots), Fill(s.Lead, slots), Fill(s.Facts, slots), place ? region : -1, s.Footage, Teller(s.Speaker, s.Lead, v.Salt + turn), 1, false);
    }
    /// <summary>
    /// Everything that one evening shows, in the order in which it is shown. The heaviest story opens it, but of several that weigh nearly the same one of another kind than yesterday. After that the box turns to another channel as often as it can without leaving something great for later.
    /// Behind the news comes what the channels without any always show, each evening beginning with another one.
    /// </summary>
    public static List<Story> Evening(PlayerView v, int turn)
    {
        var left = Of(v, turn).ToList(); var all = new List<Story>(); string before = Of(v, turn - 1).FirstOrDefault()?.Key ?? "";
        while (left.Count > 0) { int most = left[0].Weight; var next = all.Count == 0 ? left.FirstOrDefault(s => s.Weight > most - 7 && s.Key != before) : left.FirstOrDefault(s => s.Weight > most - 27 && s.Channel != all[^1].Channel); all.Add(next ?? left[0]); left.Remove(all[^1]); }
        if (turn == Last(v) && Special(v) is { } special) all.Add(special);
        foreach (int i in Enumerable.Range(turn, 4)) if ((Channel)(i % 4) is var c && all.All(s => s.Channel != c)) all.AddRange(Fillers(v, turn, c).Take(1)); return all;
    }

    // ------------------------------------------------------------ the ticker

    /// <summary>The lines that run below the picture: what everybody may know of this turn, the heaviest first, with a slogan or a trifle after every second one.</summary>
    public static IReadOnlyList<string> Ticker(PlayerView v, int turn)
    {
        var signal = SignalAt(v, turn); if (signal == Signal.Black) return ["No picture", "Please stay calm", "The technicians have been thanked in advance"];
        var real = Open(v, v.Seat).GetValueOrDefault(turn, []).Take(7).Select(s => s.Headline).ToList(); if (turn >= Last(v)) real.AddRange(Figures(v)); if (signal == Signal.Stolen) real.InsertRange(0, [Shouts[(v.Salt + turn) % Shouts.Length], Shouts[(v.Salt + turn + 3) % Shouts.Length]]);
        // Slogans and trifles take turns, each in an order that belongs to this match.
        int n = 0; var between = new List<string>[] { [.. Slogans], [.. Trifles] }; for (int i = 0; i < 2; i++) new Rng((ulong)(v.Salt + i)).Shuffle(between[i]); string Next() { var from = between[n % 2]; return from[(turn * 3 + n++ / 2) % from.Count]; }
        var list = new List<string>(); foreach (var line in real) { list.Add(line); if (list.Count % 3 == 2) list.Add(Next()); } while (list.Count < 8) list.Add(Next()); return [.. list.Distinct()];
    }
    /// <summary>What the Coppers have counted. Everybody may know these numbers.</summary>
    static IEnumerable<string> Figures(PlayerView v)
    {
        if (v.Over) yield break; string Name(HouseId id) => Lore.Of(id).Name;
        foreach (var r in v.Rivals.Where(r => r is { Alive: true, Claiming: true })) yield return $"House {Name(r.Id)} is {Turns(r.ClaimHold - Math.Max(0, r.ClaimTurns))} away from {Seat(v)}"; if (v.Me.Claiming) yield return $"House {Name(v.Me.Id)} is {Turns(v.ClaimHold - Math.Max(0, v.Me.ClaimTurns))} away from {Seat(v)}";
        var fame = v.Rivals.Where(r => r.Alive).Select(r => (r.Id, r.Standing)).Append((v.Me.Id, v.Me.Alive ? v.Me.Standing : -1)).Where(x => x.Item2 >= 0).OrderByDescending(x => x.Item2).Take(3); yield return "Standing in the Senate: " + string.Join(", ", fame.Select(x => $"{Name(x.Item1)} {(int)x.Item2}"));
        var land = v.Rivals.Where(r => r.Alive).Select(r => (r.Id, r.Regions)).Append((v.Me.Id, v.Mine.Count())).MaxBy(x => x.Item2); yield return $"Most provinces: House {Name(land.Item1)} with {land.Item2}";
        if (v.DockRule != DockRule.Open) yield return v.DockRule == DockRule.Toll ? "Phobos: a toll is due before you land" : "Phobos: no landing without a permit"; if (v.RisingPublic && v.RebelRegions > 0) yield return v.RebelRegions == 1 ? "Closed for repairs: 1 province" : $"Closed for repairs: {v.RebelRegions} provinces";
        if (v.Turns - v.Turn is >= 0 and < 6 and var left) yield return $"The Senate decides in {Turns(left + 1)}";
        static string Seat(PlayerView v) => v.Prize;
    }

    // ------------------------------------------------------------ the screens in the streets

    /// <summary>What the big screens of a city say. Whoever rules there owns them, so the same battle is told differently in the city of the loser. Nothing in it is private.</summary>
    public static string[] Headlines(PlayerView v, int region)
    {
        int owner = v.Regions[region].Owner, last = Last(v); var world = Lore.Regions[region].World; string name = Lore.InText(region);
        if (owner == Region.Rebels)
        {
            // The Rising has no use for a slant. It says what happened.
            var plain = Open(v, Neutral).OrderByDescending(d => d.Key).Take(3).SelectMany(d => d.Value).Select(s => s.Plain).Distinct().Take(4);
            return [.. plain, Fill($"{name} is free", []), "Nobody digs for others today", .. Enumerable.Range(0, 3).Select(i => Shouts[(v.Salt + region + v.Turn + i) % Shouts.Length])];
        }
        string screens = owner == v.Seat ? SignalOf(v) == Signal.Black ? Balance.Black : "" : v.Rival(owner)?.Screens ?? ""; if (screens == Balance.Black) return ["No picture", "Please stay calm", "The technicians have been thanked in advance"];
        var news = Open(v, owner >= 0 ? owner : Neutral).Where(d => d.Key > last - 5).SelectMany(d => d.Value).OrderBy(s => s.Region == region ? 0 : s.Turn < last - 1 ? 2 : s.Region >= 0 && Lore.Regions[s.Region].World == world ? 0 : 1).ThenByDescending(s => s.Turn).ThenByDescending(s => s.Weight);
        var list = news.Select(s => s.Headline).Distinct().Take(6).ToList(); for (int i = 0; list.Count < 8; i++) list.Add(Slogans[(v.Salt + region * 3 + v.Turn + i) % Slogans.Length]); return [.. list.Distinct()];
    }
    /// <summary>The lens of somebody who belongs to no House.</summary>
    const int Neutral = -9;
}
