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
    /// <summary>How many programs a channel offers in one turn.</summary>
    const int Offered = 3;

    /// <summary>What a channel shows beside the news: films, serials, advice and advertisements. Every match has its own order, and nothing comes back before the other programs have had their turn.</summary>
    public static IReadOnlyList<Story> Fillers(PlayerView v, int turn, Channel c)
    {
        if (SignalAt(v, turn) == Signal.Black) return [new(turn, c, "filler", "The pyramid", Dark[(v.Salt + turn) % Dark.Length], "You have switched off the screens. The people see a black square with a pyramid, and nothing of what stands here.", -1, "black", "", 0, false)];
        bool empire = v.Regions.Count > Lore.Citadel; bool Fits(string w) => w switch { "mars" => !empire, "empire" => empire, "known" => v.RisingPublic, "hidden" => !v.RisingPublic, _ => false };
        var all = shows.Where(s => s.Channel == c && s.When.All(Fits)).ToList(); new Rng((ulong)(v.Salt * 4 + (int)c)).Shuffle(all);
        // A program about a place is made somewhere else each time, first of all where the player has land.
        var where = v.Mine.Concat(v.Regions.Where(r => Balance.Capital(r.Id))).Where(r => r.Owner != Region.Rebels).Select(r => r.Id).DefaultIfEmpty(0).ToList();
        var best = v.Rivals.Where(r => r.Alive).Select(r => (r.Id, r.Standing)).Append((v.Me.Id, v.Me.Standing)).MaxBy(x => x.Item2).Item1;
        Dictionary<string, string> Slots(int region) { var world = Lore.Of(Lore.Regions[region].World); return new() { ["P"] = Lore.InText(region), ["at"] = Lore.Where(region), ["on"] = world.Id == World.Belt ? "in the Belt" : "on " + world.Name, ["Fav"] = "House " + Lore.Of(best).Name }; }
        return [.. Enumerable.Range(0, Math.Min(Offered, all.Count)).Select(i => all[(turn * Offered + i) % all.Count]).Select((s, i) =>
        {
            bool place = (s.Headline + s.Lead + s.Facts).Contains("{P}") || (s.Headline + s.Lead + s.Facts).Contains("{at}"); int region = where[(v.Salt + turn * 5 + (int)c) % where.Count];
            if (Fill(s.Headline, Slots(region)).Length > LongestHeadline || Fill(s.Lead, Slots(region)).Length > LongestLead) region = where.MinBy(r => Lore.Where(r).Length); var slots = Slots(region);
            return new Story(turn, c, "filler", Fill(s.Headline, slots), Fill(s.Lead, slots), Fill(s.Facts, slots), place ? region : -1, s.Footage, s.Speaker.Split(',') is var who ? who[(v.Salt + turn) % who.Length] : "", Offered - i, false);
        })];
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
        var fame = v.Rivals.Where(r => r.Alive).Select(r => (r.Id, r.Standing)).Append((v.Me.Id, v.Me.Alive ? v.Me.Standing : -1)).Where(x => x.Item2 >= 0).OrderByDescending(x => x.Item2).Take(3); yield return "Standing in the Senate: " + string.Join(", ", fame.Select(x => $"{Name(x.Item1)} {x.Item2:0}"));
        var land = v.Rivals.Where(r => r.Alive).Select(r => (r.Id, r.Regions)).Append((v.Me.Id, v.Mine.Count())).MaxBy(x => x.Item2); yield return $"Most provinces: House {Name(land.Item1)} with {land.Item2}";
        if (v.DockRule != DockRule.Open) yield return v.DockRule == DockRule.Toll ? "Phobos: a toll is due before you land" : "Phobos: no landing without a permit"; if (v.RisingPublic && v.RebelRegions > 0) yield return v.RebelRegions == 1 ? "Closed for repairs: 1 province" : $"Closed for repairs: {v.RebelRegions} provinces";
        if (v.Turns - v.Turn is >= 0 and < 6 and var left) yield return $"The Senate decides in {Turns(left + 1)}";
        static string Turns(int n) => n <= 1 ? "1 turn" : $"{n} turns"; static string Seat(PlayerView v) => v.Prize;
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
