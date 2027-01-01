using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using RedRising.Rules;
using FileAccess = Godot.FileAccess;

namespace RedRising;

/// <summary>The choices on the New match page and what follows from them. They are remembered in a small file for the next match.</summary>
public sealed class MatchSetup
{
    public HouseId House { get; set; } = HouseId.Augustus;
    public MapSize Map { get; set; } = MapSize.Mars;
    /// <summary>The other Houses, in the order in which they were added.</summary>
    public List<Seat> Rivals { get; set; } = [new(HouseId.Bellona, false), new(HouseId.Julii, false)];
    public int Turns { get; set; } = 40;
    public Difficulty Difficulty { get; set; } = Difficulty.Fair;
    public bool HomeStarts { get; set; } = true;
    /// <summary>Any words or number, or nothing for a new match every time. Never remembered, so that nobody plays the same match twice by accident.</summary>
    [JsonIgnore] public string Seed { get; set; } = "";

    public const int Shortest = 15, Longest = 200;
    static readonly string[] names = ["Short", "Standard", "Long", "Epic"];
    static int[] LengthsOf(MapSize m) => m switch { MapSize.Mars => [20, 40, 80, 150], MapSize.Luna => [30, 60, 100, 160], MapSize.Core => [40, 80, 120, 180], _ => [50, 100, 150, 200] };
    /// <summary>Lengths that suit the map: a larger one needs more turns before the Houses meet.</summary>
    [JsonIgnore] public IEnumerable<(int Turns, string Name)> Lengths => LengthsOf(Map).Zip(names);

    // ------------------------------------------------------------ choices

    /// <summary>Takes a House to play. When a rival had it, that rival gets the old one.</summary>
    public void Play(HouseId h) { Rivals = [.. Rivals.Select(r => r.House == h ? r with { House = House } : r)]; House = h; }
    public void PlayOn(MapSize m)
    {
        // A preset stays the same preset on the new map, and a length that the player set by hand stays as it is.
        int i = Array.IndexOf(LengthsOf(Map), Turns); if (i >= 0) Turns = LengthsOf(m)[i];
        Map = m; while (Rivals.Count >= Lore.MaxHouses(m)) Rivals.Remove(Rivals.FindLast(r => !r.Human) ?? Rivals[^1]);
    }
    public Seat? Rival(HouseId h) => Rivals.Find(r => r.House == h);
    public bool Full => Rivals.Count >= Lore.MaxHouses(Map) - 1;
    /// <summary>Adds a rival, changes who plays it, or takes it out when human is null.</summary>
    public void SetRival(HouseId h, bool? human)
    {
        int i = Rivals.FindIndex(r => r.House == h);
        if (human is not { } x) { if (i >= 0) Rivals.RemoveAt(i); } else if (i >= 0) Rivals[i] = new(h, x); else if (!Full) Rivals.Add(new(h, x));
    }
    /// <summary>Deals new computer Houses, as many as there are now. Friends keep theirs.</summary>
    public void Shuffle()
    {
        var friends = Rivals.Where(r => r.Human).ToList(); var rest = Enum.GetValues<HouseId>().Where(h => h != House && friends.All(f => f.House != h)).ToArray(); Random.Shared.Shuffle(rest);
        Rivals = [.. friends, .. rest.Take(Math.Max(1, Rivals.Count) - friends.Count).Select(h => new Seat(h, false))];
    }

    // ------------------------------------------------------------ what they mean

    /// <summary>The world a House comes from. The Julii only live on Venus when Venus is on the map.</summary>
    public World HomeOf(HouseId h) => Lore.Regions[(Lore.HomeOf(h, Map) ?? Lore.HomeOf(h, MapSize.System)!)[0]].World;
    public string? Problem => Rivals.Count == 0 ? "Choose at least one rival House." : null;
    public int People => 1 + Rivals.Count(r => r.Human);

    /// <summary>Minutes for one turn of one player. A larger map has more provinces to look at and gives more commands.</summary>
    public double Minutes => Map switch { MapSize.Mars => 3, MapSize.Luna => 3.5, MapSize.Core => 4.5, _ => 5.5 };
    double Hours => Turns * Minutes * People / 60;
    /// <summary>How long the match takes, in words a player can plan with.</summary>
    public string Time
    {
        get
        {
            double h = Hours < 4.75 ? Math.Max(1, Math.Round(Hours * 2) / 2) : Math.Round(Hours); string sense = h switch { < 2 => "part of an evening", < 5 => "an evening", < 9 => "two evenings", < 17 => "a weekend", < 27 => "a couple of days", _ => "many evenings" };
            return $"about {h.ToString("0.#", CultureInfo.InvariantCulture)} {(h == 1 ? "hour" : "hours")}, {sense}";
        }
    }

    public MatchConfig Config()
    {
        string s = Seed.Trim(); ulong seed = (ulong)Random.Shared.NextInt64();
        if (s != "" && !ulong.TryParse(s, out seed)) { seed = 14695981039346656037; foreach (char c in s.ToLowerInvariant()) seed = (seed ^ c) * 1099511628211; }
        return new() { Seed = seed, Turns = Turns, Difficulty = Difficulty, Map = Map, HomeStarts = HomeStarts, Seats = [new(House, true), .. Rivals.OrderBy(r => !r.Human)] };
    }

    // ------------------------------------------------------------ the file

    public const string File = "user://last_match.json";
    static readonly JsonSerializerOptions options = new() { WriteIndented = true, IgnoreReadOnlyProperties = true, Converters = { new JsonStringEnumConverter() } };
    public void Remember() { using var f = FileAccess.Open(File, FileAccess.ModeFlags.Write); f?.StoreString(JsonSerializer.Serialize(this, options)); }
    /// <summary>The choices of the last match, or the usual ones when there are none or when they make no sense. Whoever has never been here begins with gentle rivals.</summary>
    public static MatchSetup Last()
    {
        if (!FileAccess.FileExists(File)) return new() { Difficulty = LocalMatch.Saves().All(s => s.Name == LocalMatch.LessonSave) ? Difficulty.Gentle : Difficulty.Fair };
        try
        {
            var s = JsonSerializer.Deserialize<MatchSetup>(FileAccess.GetFileAsString(File), options);
            bool sound = s != null && Enum.IsDefined(s.House) && Enum.IsDefined(s.Map) && Enum.IsDefined(s.Difficulty) && s.Turns is >= Shortest and <= Longest && s.Rivals.Count < Lore.MaxHouses(s.Map)
                && s.Rivals.All(r => Enum.IsDefined(r.House) && r.House != s.House) && s.Rivals.DistinctBy(r => r.House).Count() == s.Rivals.Count;
            return sound ? s! : new();
        }
        catch (Exception) { return new(); }   // someone changed the file by hand
    }
}
