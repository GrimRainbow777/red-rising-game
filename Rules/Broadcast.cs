using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
namespace RedRising.Rules;

/// <summary>The four sides of the holoCan: power and politics, war and fleets, duels and the high families, and the holoNet, where leaks, the Rising and everything turns up that nobody should see.</summary>
public enum Channel { Society, Legions, Circuit, Net }
/// <summary>Who owns the screens in the player's lands now.</summary>
public enum Signal { Clear, Bought, Black, Stolen }
/// <summary>
/// One program of the HC. Headline and Lead are what the people see, and they are slanted. Facts is the plain truth with every number, as the Politico of the House knows it.
/// Region is the province it is about, or -1. Footage is the key of a picture, or "place" for the picture of Region. Speaker is a key for Broadcast.Who, and empty when nobody speaks.
/// Weight sorts them, the heaviest first. Yours is true when it is about the House of the player.
/// </summary>
public sealed record Story(int Turn, Channel Channel, string Key, string Headline, string Lead, string Facts, int Region, string Footage, string Speaker, int Weight, bool Yours)
{
    /// <summary>The headline without any slant, as the Politico files it: "Strike in Lykos".</summary>
    public string Plain { get; init; } = "";
}
/// <param name="Color">The color of their caste, for the plate with the name, as hex.</param>
public sealed record Speaker(string Key, string Name, string Role, string Color);

/// <summary>
/// The HC: what the people of the Society watch on the holoCans, made from the news of the match. The rules never look at it.
/// The texts stand in the other files of this class, in the manner of Speech. A section in brackets is one kind of event, and a line below it is a headline and what the presenter says.
/// A line that starts with @ says when the lines below it fit, and behind a > who tells them, and with which picture.
/// </summary>
public static partial class Broadcast
{
    /// <summary>The longest headline that fits on the plate, and the longest lead.</summary>
    public const int LongestHeadline = 46, LongestLead = 190;
    /// <summary>For so many turns no headline is used twice.</summary>
    public const int Memory = 6;

    // ------------------------------------------------------------ who speaks

    /// <summary>Everybody who has a face or a voice on the HC. All of them are invented.</summary>
    public static readonly IReadOnlyList<Speaker> Cast =
    [
        new("amarant", "Ysolde Amarant", "Violet, first voice of the Society", "9a6bd8"),
        new("pell", "Lucien Pell", "Violet, your evening with the high families", "9a6bd8"),
        new("harrow", "Brann ti Harrow", "Gray, with the legions", "98a0aa"),
        new("flamma", "Dorian Flamma", "Pink, the voice of the Circuit", "f08cb4"),
        new("lorne", "Perpetua ag Hollen", "Silver, the market report", "c8ced8"),
        new("table", "The Evening Table", "Four guests, one opinion", "9a6bd8"),
        new("throne", "The Sovereign", "The daily address", "e6b84a"),
        new("helm", "The voice under the helm", "Stolen signal", "e0402e"),
    ];
    static readonly Speaker nobody = new("", "No picture", "The pyramid turns", "808890");
    public static Speaker Who(string key) => Cast.FirstOrDefault(s => s.Key == key) ?? nobody;
    /// <summary>What a channel says about itself when it comes on.</summary>
    public static string Ident(Channel c) => c switch
    {
        Channel.Society => "The Society Channel. We see, so that you can work.",
        Channel.Legions => "The Legions. A victory every evening.",
        Channel.Circuit => "The Circuit. Steel, silk and scandal.",
        _ => "The holoNet. You did not see this here.",
    };

    /// <summary>How three of them speak to those who watch. Nobody else says these words.</summary>
    static readonly (string Word, string Key)[] manners = [("darling", "flamma"), ("y dears", "pell"), ("y friend", "lorne"), ("y colleagues", "lorne"), ("ear citizens", "amarant")];
    /// <summary>Which of the speakers of a story tells it: the one whose manner it has, and otherwise they take turns. Only the Evening Table has guests and a table, so whatever they say is told there.</summary>
    static string Teller(string speakers, string lead, int nth) { if (AtTable(lead)) return "table"; var all = speakers.Split(','); return manners.FirstOrDefault(m => lead.Contains(m.Word) && all.Contains(m.Key)).Key ?? all[nth % all.Length]; }
    [GeneratedRegex(@"\b[Oo]ur (\w+ )?guests?\b|\b(at|has) (our|this) table\b|\b[Oo]ur table\b|\b[Ff]our guests\b")] private static partial Regex Table();
    static bool AtTable(string lead) => Table().IsMatch(lead);

    // ------------------------------------------------------------ who owns the screens

    /// <summary>Who owns the screens in the player's lands now.</summary>
    public static Signal SignalOf(PlayerView v) => SignalAt(v, Last(v));
    /// <summary>The turn that the newest programs are about. The clock stands still when the match is over.</summary>
    public static int Last(PlayerView v) => v.Over ? v.Turn : Math.Max(1, v.Turn - 1);
    /// <summary>The same for the programs about an earlier turn, as the news remembers it.</summary>
    public static Signal SignalAt(PlayerView v, int turn)
    {
        if (v.Me.News.Any(n => n.Turn == turn && n.Tale is { Tag: "screens", Detail: "steal", Won: true } t && t.On == v.Seat)) return Signal.Stolen;
        if (turn == Last(v)) return Owned(v.Me.ScreensUntil >= v.Turn || v.Over ? v.Me.Screens : "");
        var last = v.Me.News.LastOrDefault(n => n.Turn <= turn && n.Tale is { Tag: "screens", Detail: Balance.Buy or Balance.Black } t && t.By == v.Seat);
        return last != null && turn < last.Turn + (last.Tale!.Detail == Balance.Black ? Balance.BlackTurns : Balance.BoughtTurns) - 1 ? Owned(last.Tale.Detail) : Signal.Clear;
    }
    static Signal Owned(string screens) => screens switch { Balance.Buy => Signal.Bought, Balance.Black => Signal.Black, _ => Signal.Clear };

    // ------------------------------------------------------------ the program

    /// <summary>What the HC makes of a turn, the heaviest story first. Every line of news is in the Facts of exactly one of them.</summary>
    public static IReadOnlyList<Story> Of(PlayerView v, int turn) => archive.GetValue(v, v => new(v)).Turns.GetValueOrDefault(turn) ?? [];
    /// <summary>A view never changes, so its programs are made once. A screen may ask as often as it likes.</summary>
    static readonly ConditionalWeakTable<PlayerView, Archive> archive = [];
    sealed class Archive(PlayerView v) { public readonly Dictionary<int, List<Story>> Turns = Program(v, v.Seat, false); public readonly Dictionary<int, Dictionary<int, List<Story>>> Open = []; }
    /// <summary>The programs in the lands of any House, made only from what everybody has heard.</summary>
    static Dictionary<int, List<Story>> Open(PlayerView v, int lens) { var a = archive.GetValue(v, v => new(v)); lock (a) return a.Open.TryGetValue(lens, out var all) ? all : a.Open[lens] = Program(v, lens, true); }

    /// <summary>The news of one event.</summary>
    sealed record Matter(News Main, Tale Tale, List<News> Lines);

    /// <summary>
    /// All programs that the news still remembers, from the oldest turn on, because a headline depends on those before it.
    /// They are made for the lands of one House, the lens. Only the player hears the private lines, and everybody else gets what is open.
    /// </summary>
    static Dictionary<int, List<Story>> Program(PlayerView v, int lens, bool open)
    {
        var all = new Dictionary<int, List<Story>>(); var said = new Dictionary<int, HashSet<string>>(); int last = Last(v);
        foreach (var day in v.Me.News.Where(n => !open || n.Tale is { Open: true }).GroupBy(n => Math.Clamp(n.Turn, 1, last)).OrderBy(g => g.Key))
        {
            var used = Enumerable.Range(day.Key - Memory, Memory).SelectMany(t => all.GetValueOrDefault(t) ?? []).Select(s => s.Headline).ToHashSet(); var lines = Enumerable.Range(day.Key - Memory, Memory).SelectMany(t => said.GetValueOrDefault(t) ?? []).ToHashSet(); said[day.Key] = [];
            var scene = new Scene(v, lens, day.Key, day); var list = new List<Story>(); int n = 0;
            foreach (var m in Matters(v, lens, day).OrderByDescending(m => scene.Weight(m))) { var (s, line) = scene.Tell(m, used, lines, n++); used.Add(s.Headline); lines.Add(line); said[day.Key].Add(line); list.Add(s); }
            all[day.Key] = [.. list.OrderByDescending(s => s.Weight)];
        }
        return all;
    }

    /// <summary>Puts lines together that tell of the same event: the public battle and the losses that only the two sides know, or all the orders that were called back. Several Houses with the same reform, or before the same docks, are one story too.</summary>
    static IEnumerable<Matter> Matters(PlayerView v, int lens, IEnumerable<News> day)
    {
        int loose = 0; string Of(News n) => n.Tale switch
        {
            null => $"loose {loose++}", { Tag: "reform", Open: true } t when t.By != lens => $"reform {t.Detail}", { Tag: "docks", Detail: "", Open: true, On: >= 0 } t when t.On != lens => $"docks {t.Won}", { Event: >= 0 } t => $"event {t.Event}", { Tag: "refund" } => "refund", { Tag: "crackdown" or "strike over" } => $"work {n.Region}",
            var t => $"{t.Tag} {t.Detail} {n.Region} {t.Who} {t.By} {t.On}",
        };
        foreach (var g in day.GroupBy(Of))
        {
            var lines = g.ToList(); var main = lines.FirstOrDefault(n => n.Tale is { Open: true }) ?? lines.FirstOrDefault(n => n.Tale is { Tag: not ("own" or "strike over") }) ?? lines[0];
            var tale = main.Tale ?? Old(v, main); int many = tale is { Tag: "reform" } or { Tag: "docks", Detail: "", On: >= 0 } ? lines.Count(n => n.Tale is { Open: true }) : 1;
            if (many > 1) tale = tale with { Tag = tale.Tag == "docks" ? "docks many" : "reforms", By = tale.Tag == "docks" ? tale.By : -1, On = -1, Sum = many }; yield return new(main, tale, [main, .. lines.Where(n => n != main)]);
        }
    }
    /// <summary>A line from a match that began before the HC. What everybody saw in the last turn can still be read from the Happenings, and the rest is told as plain news.</summary>
    static Tale Old(PlayerView v, News n)
    {
        var plain = new Tale("old " + n.Kind.ToString().ToLowerInvariant()); if (v.Happenings.FirstOrDefault(h => h.Turn == n.Turn && h.Text == n.Text) is not { } h) return plain;
        var t = new Tale(h.Kind.ToString().ToLowerInvariant()) { By = h.Attacker, On = h.Defender, From = h.From, Won = h.Success, Detail = h.Kind == HappeningKind.Uprising ? h.Mood.ToString().ToLowerInvariant() : h.Kind == HappeningKind.Duel ? h.Detail.Split(' ')[^1] : h.Detail };
        return Find(t).Plain.Contains("{who") ? plain : t; // The names stand only in the sentence itself.
    }

    // ------------------------------------------------------------ one story

    /// <summary>One turn as it is seen in the lands of one House: who owns the screens, who is admired, and who is not.</summary>
    sealed class Scene
    {
        readonly PlayerView v; readonly int lens, turn; readonly Signal signal; readonly bool bent; readonly int[] fame; readonly int darling;
        public Scene(PlayerView v, int lens, int turn, IEnumerable<News> day)
        {
            (this.v, this.lens, this.turn) = (v, lens, turn); bool mine = lens == v.Seat;
            signal = mine ? SignalAt(v, turn) : Owned(v.Rival(lens)?.Screens ?? ""); bent = day.Any(n => n.Tale is { Tag: "screens", Detail: Balance.Bend, Won: true } t && t.By == lens);
            // The match knows how high everybody stood on the morning after that turn. An old save does not, and then today has to do.
            fame = turn < Last(v) && v.History.FirstOrDefault(c => c.Turn == turn + 1) is { Standing.Length: > 0 } then ? then.Standing : [.. Enumerable.Range(0, v.Rivals.Count + 1).Select(s => (int)(s == v.Seat ? v.Me.Standing : v.Rival(s)!.Standing))];
            darling = Enumerable.Range(0, fame.Length).Where(s => s == v.Seat ? v.Me.Alive : v.Rival(s)!.Alive).OrderByDescending(s => fame[s]).FirstOrDefault(-1);
        }
        HouseId? House(int seat) => seat == v.Seat ? v.Me.Id : v.Rival(seat)?.Id;

        /// <summary>The winner of a duel comes first in its story, whoever threw the glove.</summary>
        static Tale Turned(Tale t) => t is { Tag: "duel", Won: false } ? t with { By = t.On, On = t.By, Won = true } : t;

        public int Weight(Matter m)
        {
            var t = Turned(m.Tale); int w = Find(t).Weight; bool fight = t.Tag is "battle" or "ironrain" or "joined" or "uprising";
            // Whoever gets the city with the empty chair opens the evening, also when a minor House or the Guard gave it away.
            if (fight && m.Main.Region == v.Throne) w = t.Tag != "uprising" && t.Won ? Math.Max(w + 14, 84) : w + 14; else if (fight && t.On == Region.Minor) w -= 12; if (t.By == v.Seat || t.On == v.Seat) w += 10; if (t.Tag == "opening" && v.Turn > 1) w = 26; /* It was the news of the first evening. */ return Math.Clamp(w, 1, 100);
        }

        /// <summary>The story, and the line that it was made from. Used are the headlines of the last turns, and said are the lines behind them, also with other names in them.</summary>
        public (Story, string) Tell(Matter m, HashSet<string> used, HashSet<string> said, int place)
        {
            var t = Turned(m.Tale); var section = Find(t); int region = m.Main.Region, nth = m.Main.Nth + (lens == v.Seat ? 0 : Math.Abs(lens + 1)); var now = Now(m.Main, t); var slots = Slots(region, t);
            string facts = string.Join(' ', m.Lines.Select(n => n.Text).Distinct()), headline = "", lead = ""; Take? take = null; bool yours = m.Lines.Any(n => n.Tale is not { Open: true }) || t.By == v.Seat || t.On == v.Seat || v.IsMine(region);
            bool dark = signal == Signal.Black && t.Tag != "end"; // Nobody keeps the end of the match off the screens.
            if (!dark)
            {
                // The lines that say most about this moment, in turn. A line that would be too long here, or that was on the screen a few turns ago, lets the next one go first.
                var ranks = section.Takes.Where(x => x.When.All(now.Contains)).GroupBy(x => x.Rank).OrderByDescending(g => g.Key).Select(g => g.ToList()).ToList();
                void Pick(List<Take> fit, bool again) { for (int i = 0; i < fit.Count && take == null; i++) { var x = fit[(nth + i) % fit.Count]; if (x.Slots.Any(s => slots[s] == "") || !again && said.Contains(x.Lead)) continue; string h = Fill(x.Headline, slots), l = Fill(x.Lead, slots); if (h.Length <= LongestHeadline && l.Length <= LongestLead && !used.Contains(h)) (take, headline, lead) = (x, h, l); } }
                // Whoever has bought the screens, stolen them or taken the capital is told of in these words, and if need be in the same ones again.
                foreach (var fit in ranks) { Pick(fit, false); if (fit[0].Rank >= 20) Pick(fit, true); } foreach (var fit in ranks) Pick(fit, true);
            }
            if (take == null) { headline = Fresh(Fill(section.Plain, slots), used); lead = dark ? Dark[(v.Salt + turn * 3 + place) % Dark.Length] : Fill(Quiet[(v.Salt + turn + place) % Quiet.Length], slots); }
            string footage = dark ? "black" : take?.Footage ?? section.Footage; if (footage == "place" && region < 0) footage = "senate";
            return (new(turn, take?.Channel ?? section.Channel, section.Key, headline, lead, facts, region, footage, dark ? "" : Teller(take?.Speaker ?? section.Speaker, lead, nth), Weight(m), yours) { Plain = Fill(section.Plain, slots) }, take?.Lead ?? "");
        }
        /// <summary>When every other way to say it has been used, the news says honestly that it is not the first time.</summary>
        string Fresh(string plain, HashSet<string> used)
        {
            if (!used.Contains(plain)) return plain; string[] again = ["Again", "Once more", "Still", "Yet again", "As before", "And again", "Another time", "Not over", "Repeat", "Encore"];
            for (int i = 0; ; i++) { string h = $"{again[(turn + i) % again.Length]}: {plain}{(i < again.Length ? "" : $" {i}")}"; if (!used.Contains(h) && (h.Length <= LongestHeadline || i >= again.Length)) return h; }
        }

        /// <summary>Everything that is true about this story, in single words. A line needs all of its words.</summary>
        HashSet<string> Now(News n, Tale t)
        {
            var now = new HashSet<string>(t.Detail.Split(' ', StringSplitOptions.RemoveEmptyEntries)) { t.Tag };
            // Lines without a seat are private, and so they are about the House itself.
            bool ours = t.By == lens || !t.Open && t.On != lens && t.By < 0, onus = t.On == lens; if (ours) now.Add("ours"); if (onus) now.Add("onus");
            if (signal == Signal.Bought || bent) now.Add("bent"); if (signal == Signal.Bought || darling == lens) now.Add("loved"); if (signal == Signal.Stolen) now.Add("stolen");
            if (t.By >= 0 && !ours) now.Add(t.By == darling ? "fave" : fame[t.By] < 32 ? "low" : "fair"); if (t.On >= 0 && !onus && t.On == darling) now.Add("favehit");
            if (House(t.By) is { } by) now.Add(by.ToString().ToLowerInvariant()); if (House(t.On) is { } on) now.Add("vs" + on.ToString().ToLowerInvariant());
            now.Add(t.On switch { Region.Minor => n.Region >= 0 && Lore.Holder(n.Region).StartsWith("House ") ? "minor" : "guards", Region.Rebels => "rebels", _ => "house" }); now.Add(t.By >= 0 ? "led" : t.By == Region.Rebels ? "byrebels" : "alone");
            if (t.Tag == "duel") now.Add(t.Sum == 2 ? "short" : "long"); if (t.Tag == "choice") now.Add(t.Sum switch { 0 => "first", 1 => "second", 2 => "third", _ => "fourth" }); if (t.Whom != "") now.Add("whom"); if (t.Sum > 0) now.Add("sum");
            now.Add(v.RisingPublic ? "known" : "hidden"); now.Add(v.Regions.Count > Lore.Citadel ? "empire" : "mars"); if (t.Sum > v.Turns) now.Add("forever");
            if (n.Region >= 0)
            {
                var r = Lore.Regions[n.Region]; now.Add(r.Satellite ? "space" : "ground"); now.Add("on" + r.World.ToString().ToLowerInvariant()); if (r.World == World.Mars && r.Helium >= 4) now.Add("dig"); if (n.Region == v.Throne) now.Add("throne"); if (Balance.Capital(n.Region)) now.Add("capital"); if (n.Region == Lore.SouthernIce) now.Add("ice"); if (n.Region == Lore.Citadel) now.Add("citadel");
                foreach (var word in r.Name.ToLowerInvariant().Split(' ')) now.Add(word);
            }
            return now;
        }

        Dictionary<string, string> Slots(int region, Tale t)
        {
            string Long(int seat) => seat switch { Region.Rebels => "the Rising", < 0 => region >= 0 ? Lore.Holder(region) : "a minor House", _ => "House " + Lore.Of(House(seat)!.Value).Name };
            string Short(int seat) => seat switch { Region.Rebels => "the Rising", < 0 => region switch { < 0 => "a minor House", Lore.Citadel => "the Guard", Lore.SouthernIce => "the clans", _ => Lore.Holder(region)[6..] }, _ => Lore.Of(House(seat)!.Value).Name };
            string Beast(int seat) => House(seat) switch { HouseId.Augustus => "the lion", HouseId.Bellona => "the eagle", HouseId.Julii => "the sun", HouseId.Lune => "the crescent", HouseId.Telemanus => "the fox", HouseId.Raa => "the dragon", _ => "the banner" };
            bool there = region >= 0; var info = Lore.Regions[Math.Max(0, there ? region : t.From)]; var world = Lore.Of(info.World); string on = info.World == World.Belt ? "in the Belt" : "on " + world.Name;
            return new()
            {
                ["A"] = Long(t.By), ["a"] = Short(t.By), ["B"] = Beast(t.By), ["D"] = Long(t.On), ["d"] = Short(t.On), ["E"] = Beast(t.On), ["Me"] = lens < 0 ? "" : Long(lens), ["me"] = lens < 0 ? "" : Short(lens), ["Mine"] = Beast(lens), /* Whoever belongs to no House hears no line about it. */
                ["P"] = there ? Lore.InText(region) : "the Society", ["at"] = there ? Lore.Where(region) : "in the Society", ["F"] = t.From >= 0 ? Lore.InText(t.From) : "home", ["W"] = there || t.From >= 0 ? world.InText : "the Society", ["on"] = there || t.From >= 0 ? on : "in the Society",
                ["Who"] = t.Who, ["who"] = t.Who.Split(' ')[0], ["Whom"] = t.Whom, ["whom"] = t.Whom.Split(' ')[0], ["N"] = t.Tag is "reforms" or "docks many" ? Count((int)t.Sum) : $"{t.Sum:0}", ["Fav"] = Long(darling), ["fav"] = Short(darling),
                ["Seat"] = v.Prize, ["Title"] = Lore.Title(v.Regions.Count), ["Crown"] = v.Regions.Count > Lore.Citadel ? "the Morning Throne" : "the seat in Agea",
            };
        }
    }

    /// <summary>Words with an s at the end that are no verbs, as they come after a name.</summary>
    static readonly HashSet<string> loose = ["as", "always", "this", "its", "less", "besides"];
    /// <summary>Small words that may stand between a name and its verb: "the clans still hold".</summary>
    static readonly string[] between = [" still", " now", " never", " always", " only", " also"];
    /// <summary>Some names are more than one: the clans of the ice, the Venusian Shipyards. The verb after such a name has to follow.</summary>
    /// <summary>Names that stand for more than one, such as the Flaminius Docks.</summary>
    internal static bool Many(string name) => name.StartsWith("the clans") || name.EndsWith("Docks") || name.EndsWith("yards") || name.EndsWith("Americas");
    static string Agree(string name, string rest)
    {
        if (!Many(name)) return rest;
        if (between.FirstOrDefault(w => rest.StartsWith(w + " ")) is { } small) return small + Agree(name, rest[small.Length..]);
        int end = 1; while (end < rest.Length && char.IsAsciiLetterLower(rest[end])) end++; if (rest == "" || rest[0] != ' ' || end < 3) return rest; string verb = rest[1..end], tail = rest[end..];
        string many = verb switch { "is" => "are", "was" => "were", "has" => "have", "does" => "do", "goes" => "go", _ => loose.Contains(verb) || !verb.EndsWith('s') ? verb : verb.EndsWith("shes") || verb.EndsWith("ches") || verb.EndsWith("sses") ? verb[..^2] : verb.EndsWith("ies") ? verb[..^3] + "y" : verb[..^1] };
        if (many != verb && tail.IndexOf(" its ") is >= 0 and < 14 and var own) tail = tail[..own] + " their " + tail[(own + 5)..]; return $" {many}{tail}";
    }
    static readonly string[] leads = [" of ", " in ", " over ", " at ", " from ", " for ", " to "];
    /// <summary>Fills in names and places. A sentence begins with a capital, also when a name such as "the Rising" opens it.</summary>
    internal static string Fill(string text, Dictionary<string, string> slots)
    {
        var s = new System.Text.StringBuilder(); bool begins = true;
        void Put(string part) { foreach (char c in part) { s.Append(begins && char.IsLetter(c) ? char.ToUpperInvariant(c) : c); if (char.IsLetterOrDigit(c)) begins = false; else if (c is '.' or '!' or '?') begins = true; } }
        for (int i = 0; i < text.Length;)
        {
            int open = text.IndexOf('{', i); if (open < 0) { Put(text[i..]); break; }
            int close = text.IndexOf('}', open); Put(text[i..open]); string key = text[(open + 1)..close], name = slots[key]; Put(name);
            // The verb belongs to somebody else in "the garrison {at} was" and in "the walls of {P} have".
            bool other = key is "at" or "on" || leads.Any(text[..open].EndsWith); (text, i) = (other ? text[(close + 1)..] : Agree(name, text[(close + 1)..]), 0);
        }
        return s.ToString();
    }

    // ------------------------------------------------------------ the texts

    sealed record Take(string[] When, int Rank, string Headline, string Lead, Channel Channel, string Footage, string Speaker) { public readonly string[] Slots = [.. $"{Headline} {Lead}".Split('{').Skip(1).Select(p => p[..p.IndexOf('}')])]; }
    sealed record Section(string Key, Channel Channel, string Footage, string Speaker, int Weight, string Plain, List<Take> Takes);
    /// <summary>Words that make a line fit much better than one without them, and how much.</summary>
    static readonly Dictionary<string, int> ranks = new() { ["stolen"] = 40, ["throne"] = 25, ["bent"] = 20, ["ours"] = 10, ["onus"] = 10, ["loved"] = 5, ["rebels"] = 4, ["byrebels"] = 4 };
    static readonly Dictionary<string, Section> sections = new[] { War, Court, Below, Home, Choices }.SelectMany(Read).ToDictionary(s => s.Key);

    /// <summary>Every line that somebody may say, for the tests.</summary>
    public static IEnumerable<(string Key, string[] When, string Headline, string Lead, string Footage, string Speaker)> Script => sections.Values.SelectMany(s => s.Takes.Select(t => (s.Key, t.When, t.Headline, t.Lead, t.Footage, t.Speaker)));

    static IEnumerable<Section> Read(string text)
    {
        Section? s = null; string[] when = []; (Channel, string, string) how = (default, "", "");
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim(); if (line == "") continue;
            if (line[0] == '[')
            {
                if (s != null) yield return s; int end = line.IndexOf(']'); var parts = line[(end + 1)..].Split('|', StringSplitOptions.TrimEntries); var x = parts[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                s = new(line[1..end], Enum.Parse<Channel>(x[0]), x[1], x[2], int.Parse(x[3]), parts[1], []); when = []; how = (s.Channel, s.Footage, s.Speaker); continue;
            }
            if (line[0] == '@')
            {
                var parts = line[1..].Split('>'); when = parts[0].Split(' ', StringSplitOptions.RemoveEmptyEntries); how = (s!.Channel, s.Footage, s.Speaker); bool told = false; if (parts.Length == 1) continue;
                // The throne is a picture and somebody who speaks. With a speaker behind it, it is the picture.
                foreach (var word in parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)) if (Enum.TryParse<Channel>(word, out var c)) how.Item1 = c; else if (word.Split(',').All(w => Cast.Any(p => p.Key == w))) { if (told) how.Item2 = how.Item3; how.Item3 = word; told = true; } else how.Item2 = word;
                continue;
            }
            int cut = line.IndexOf('|'); s!.Takes.Add(new(when, when.Sum(w => ranks.GetValueOrDefault(w)), line[..cut].Trim(), line[(cut + 1)..].Trim(), how.Item1, how.Item2, how.Item3));
        }
        if (s != null) yield return s;
    }

    /// <summary>The section for an event, from the exact one to the general one.</summary>
    static Section Find(Tale t)
    {
        string detail = t.Detail.Split(' ')[0], failed = t.Won ? "" : " failed";
        foreach (var key in new[] { $"{t.Tag} {detail}{failed}", $"{t.Tag}{failed}", $"{t.Tag} {detail}", t.Tag }) if (sections.TryGetValue(key, out var s)) return s;
        return sections["old info"];
    }
}
