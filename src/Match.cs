using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using RedRising.Rules;
using Engine = RedRising.Rules.Engine;
using FileAccess = Godot.FileAccess;

namespace RedRising;

/// <summary>
/// The screen talks to a match only through this. A network version can later put the engine on another
/// computer: it would send each player their PlayerView and receive their orders, and no screen would change.
/// Everything here is called from the thread of the screen and answers at once. Only a turn takes its time, because it needs the orders of everybody.
/// </summary>
public interface IMatch
{
    /// <summary>A screen shows this match from now on, so the other Houses can begin to plan. Leave ends that for good, and with it a turn that is still waiting for them.</summary>
    void Enter();
    void Leave();
    PlayerView View(int seat);
    IReadOnlyList<int> HumanSeats { get; }
    /// <summary>Hands in a player's orders. The answer is false when somebody else at this computer still has to give theirs, and that comes at once.
    /// Otherwise it is true and comes when every House has decided and the turn has been resolved. Until then the views stay as they are. It is canceled when the match is left.</summary>
    Task<bool> Submit(int seat, IReadOnlyList<Order> orders);
    /// <summary>The seats whose orders for this turn are still missing. Everybody may know for whom they are waiting.</summary>
    IReadOnlyList<int> Undecided { get; }
    /// <summary>How things stood when the last person at this computer lost everything in the turn that was just handed in, or null. The match itself has gone on to its end by then.</summary>
    PlayerView? Fall { get; }
    /// <summary>Tells this match from every other one that is played on this computer.</summary>
    string Mark { get; }
    /// <summary>What the Politico of this seat remembers. It stays on the player's side of the match, and nobody else ever sees it.</summary>
    CounselMemory Memory(int seat);
}

/// <summary>What the menu shows about one save. Without a Config it cannot be opened, and Problem says why.</summary>
public sealed record SaveInfo(string Name, DateTime When, MatchConfig? Config = null, int Turn = 0, bool Over = false, string? Problem = null, Lesson? Lesson = null);

/// <summary>A match on this computer, against computer Houses and other people sharing the screen.</summary>
public sealed class LocalMatch(Engine engine) : IMatch
{
    const string Folder = "user://saves";
    public const string AutoSave = "autosave", LessonSave = "tutorial";
    /// <summary>Names that the game writes to by itself.</summary>
    public static bool Own(string name) => name.ToLowerInvariant() is AutoSave or LessonSave;
    readonly Dictionary<int, IReadOnlyList<Order>> waiting = []; Thinking? rivals;
    /// <summary>The last turn that is in a save, or 0. It falls behind when a save could not be written.</summary>
    public int Kept { get; private set; }
    /// <summary>True while somebody at this computer has already ended the turn and others have not.</summary>
    public bool Halfway => waiting.Count > 0;

    public IReadOnlyList<int> HumanSeats => engine.S.Houses.Where(h => h.Human && (h.Alive || engine.S.Over)).Select(h => h.Seat).ToList();
    public PlayerView View(int seat) { Portrait.Cast(engine.S); return engine.View(seat); }
    public PlayerView? Fall { get; private set; }
    public string Mark => $"{engine.S.Config.Seed}";
    public CounselMemory Memory(int seat) => minds.TryGetValue(seat, out var m) ? m : minds[seat] = new(); Dictionary<int, CounselMemory> minds = [];
    /// <summary>How far the tutorial has come, or null in every other match.</summary>
    public Lesson? Lesson => engine.S.Lesson;
    /// <summary>The tutorial prepares its lessons with this. No other match may be touched.</summary>
    public bool Prepare(Func<GameState, bool> change) { if (Lesson == null || engine.S.Over || !change(engine.S)) return false; Again(); return true; }
#if DEBUG
    /// <summary>Changes the match for a picture or a test.</summary>
    public void Change4Test(Action<GameState> change) { change(engine.S); Again(); }
#endif
    /// <summary>The tutorial has a save of its own, so that it never takes the place of a match.</summary>
    public string? Keep() => SaveAs(Lesson != null ? LessonSave : AutoSave);

    public void Enter() => Think();
    public void Leave() { rivals?.Stop(); rivals = null; }
    /// <summary>The computer Houses begin to plan the turn that has just begun.</summary>
    Thinking Think() { Leave(); return rivals = new(engine.S); }
    /// <summary>Something else than a turn has changed the match, so whatever they have planned so far is of no use.</summary>
    void Again() { if (rivals != null) Think(); }
    public IReadOnlyList<int> Undecided => [.. engine.S.Houses.Where(h => h.Alive && !(h.Human ? waiting.ContainsKey(h.Seat) : rivals?.Done(h.Seat) == true)).Select(h => h.Seat)];

    public async Task<bool> Submit(int seat, IReadOnlyList<Order> orders)
    {
        waiting[seat] = orders;
        if (HumanSeats.Any(s => !waiting.ContainsKey(s))) return false;
        var plans = await (rivals ?? Think()).Plans();
        engine.Resolve([.. engine.S.Houses.Select(h => h.Human ? waiting.GetValueOrDefault(h.Seat, []) : Lesson == null ? plans[h.Seat] : Tutorial.Tame(engine.S, h, plans[h.Seat], orders))]); waiting.Clear(); Tutorial.After(engine.S);
        Fall = !engine.S.Over && HumanSeats.Count == 0 ? View(seat) : null;
        // Once every human House has fallen the computer Houses play on, so the match still gets an ending. Nobody watches, so the quick planner is good enough.
        var quick = Level.Of(engine.S.Config.Difficulty) with { Deep = null };
        while (!engine.S.Over && HumanSeats.Count == 0) engine.Resolve([.. engine.S.Houses.Select(h => Rivals.Decide(engine.View(h.Seat), engine.S.Config.Seed, quick))]);
        if (engine.S.Over) Leave(); else Think();
        Keep();
        return true;
    }

    // ------------------------------------------------------------ saves

    /// <summary>Saves under a name that the player may have typed. Returns what went wrong, or null.</summary>
    public string? SaveAs(string name)
    {
        DirAccess.MakeDirRecursiveAbsolute(Folder);
        // Write to a second file first, so a crash halfway never destroys the previous save.
        string path = PathOf(name), temp = path + ".tmp";
        using (var f = FileAccess.Open(temp, FileAccess.ModeFlags.Write))
        {
            if (f == null) return "The save could not be written: " + FileAccess.GetOpenError();
            f.StoreString($"{Save.Write(engine.S)[..^1]},\"{Memories}\":{{{string.Join(",", minds.Select(m => $"\"{m.Key}\":{m.Value.Write()}"))}}}}}");
        }
        var err = DirAccess.RenameAbsolute(temp, path);
        if (err != Error.Ok) return "The save could not be written: " + err;
        Kept = engine.S.Turn; return null;
    }

    static string PathOf(string name) => $"{Folder}/{SafeName(name)}.json";
    /// <summary>The same name in a form that every system accepts for a file. Windows is the strictest: some signs, some words and a final dot are not allowed there.</summary>
    public static string SafeName(string name)
    {
        var s = new string([.. name.Select(c => char.IsControl(c) || "<>:\"/\\|?*".Contains(c) ? '-' : c)]).Trim(' ', '.');
        if (s.Length > 80) s = s[..(char.IsHighSurrogate(s[79]) ? 79 : 80)].Trim(' ', '.');
        bool reserved = s.Split('.')[0].Trim().ToUpperInvariant() is "CON" or "PRN" or "AUX" or "NUL" or ['C', 'O', 'M', >= '0' and <= '9'] or ['L', 'P', 'T', >= '0' and <= '9'];
        return s == "" ? "Saved match" : reserved ? "Save " + s : s;
    }

    public static bool Exists(string name) => FileAccess.FileExists(PathOf(name));
    public static LocalMatch Load(string name) { string json = FileAccess.GetFileAsString(PathOf(name)); var e = new Engine(Save.Read(json)); return e.S.Houses.Any(h => h.Human) ? new(e) { Kept = e.S.Turn, minds = Minds(json) } : throw new InvalidDataException("Nobody plays in this save."); }
    /// <summary>What every Politico at this computer remembers stands behind the match in the same file. A save from before there was any, or one with a damaged memory, begins with an empty one: the match itself is whole.</summary>
    static Dictionary<int, CounselMemory> Minds(string json)
    {
        try { using var all = JsonDocument.Parse(json); return all.RootElement.TryGetProperty(Memories, out var x) && x.ValueKind == JsonValueKind.Object ? x.EnumerateObject().Where(p => int.TryParse(p.Name, out _)).ToDictionary(p => int.Parse(p.Name), p => CounselMemory.Read(p.Value.GetRawText())) : []; } catch (JsonException) { return []; }
    }
    const string Memories = "Counsel";
    public static void Delete(string name) => DirAccess.RemoveAbsolute(PathOf(name));
    public static LocalMatch NewLesson() => new(Tutorial.New());
    public static LocalMatch New(MatchConfig c) => new(Engine.NewMatch(c));

    /// <summary>All saves, newest first. A file with a name that this class would not write is not one of ours.</summary>
    public static List<SaveInfo> Saves() => !DirAccess.DirExistsAbsolute(Folder) ? [] :
        [.. DirAccess.GetFilesAt(Folder).Where(f => f.EndsWith(".json")).Select(f => f[..^5]).Where(n => SafeName(n) == n).Select(Peek).OrderByDescending(s => s.When)];

    static readonly JsonSerializerOptions Words = new() { Converters = { new JsonStringEnumConverter() } };
    /// <summary>Reads only the few values that a list shows. Skipping the rest is many times faster than opening the match, and still finds a file that was cut off.</summary>
    static SaveInfo Peek(string name)
    {
        var info = new SaveInfo(name, DateTimeOffset.FromUnixTimeSeconds((long)FileAccess.GetModifiedTime(PathOf(name))).LocalDateTime); int version = 0;
        try
        {
            var json = new Utf8JsonReader(FileAccess.GetFileAsBytes(PathOf(name))); json.Read();
            while (json.Read() && json.TokenType == JsonTokenType.PropertyName)
            {
                string key = json.GetString()!; json.Read();
                if (key == "Version") { if ((version = json.GetInt32()) != GameState.CurrentVersion) break; }
                else if (key == "Config") info = info with { Config = JsonSerializer.Deserialize<MatchConfig>(ref json, Words) };
                else if (key == "Turn") info = info with { Turn = json.GetInt32() };
                else if (key == "Outcome") info = info with { Over = json.GetString() != nameof(Outcome.None) };
                else if (key == "Lesson") info = info with { Lesson = JsonSerializer.Deserialize<Lesson>(ref json, Words) };
                else json.Skip();
            }
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException) { version = 0; }
        string? problem = version switch
        {
            GameState.CurrentVersion => info.Config is { } c && c.Seats.Any(s => s.Human) ? null : "This file is damaged and cannot be opened.",
            > 0 and < GameState.CurrentVersion => $"Saved by version 0.{version}. This version of the game cannot open it.",
            > GameState.CurrentVersion => "Saved by a newer version of the game.",
            _ => "This file is damaged and cannot be opened.",
        };
        return problem == null ? info : info with { Config = null, Problem = problem };
    }
}
