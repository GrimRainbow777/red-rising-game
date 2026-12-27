using Godot;
using RedRising.Rules;
using Engine = RedRising.Rules.Engine;
using FileAccess = Godot.FileAccess;

namespace RedRising;

/// <summary>
/// The screen talks to a match only through this. A network version can later put the engine on another
/// computer: it would send each player their PlayerView and receive their orders, and no screen would change.
/// </summary>
public interface IMatch
{
    PlayerView View(int seat);
    IReadOnlyList<int> HumanSeats { get; }
    /// <summary>Hands in a player's orders. Returns true once everyone has answered and the turn has been resolved.</summary>
    bool Submit(int seat, IReadOnlyList<Order> orders);
}

/// <summary>A match on this computer, against computer Houses and other people sharing the screen.</summary>
public sealed class LocalMatch(Engine engine) : IMatch
{
    const string Folder = "user://saves";
    public const string AutoSave = "autosave";
    readonly Dictionary<int, IReadOnlyList<Order>> waiting = [];

    public IReadOnlyList<int> HumanSeats => engine.S.Houses.Where(h => h.Human && (h.Alive || engine.S.Over)).Select(h => h.Seat).ToList();
    public PlayerView View(int seat) => engine.View(seat);

    public bool Submit(int seat, IReadOnlyList<Order> orders)
    {
        waiting[seat] = orders;
        if (HumanSeats.Any(s => !waiting.ContainsKey(s))) return false;
        var all = engine.S.Houses.Select(h => h.Human ? waiting.GetValueOrDefault(h.Seat, []) : Ai.Decide(engine.View(h.Seat), engine.S.Config.Seed)).ToList();
        engine.Resolve(all); waiting.Clear();
        // Once every human House has fallen the computer Houses play on, so the match still gets an ending.
        while (!engine.S.Over && HumanSeats.Count == 0)
            engine.Resolve(engine.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(engine.View(h.Seat), engine.S.Config.Seed)).ToList());
        SaveAs(AutoSave);
        return true;
    }

    public string? SaveAs(string name)
    {
        DirAccess.MakeDirRecursiveAbsolute(Folder);
        // Write to a second file first, so a crash halfway never destroys the previous save.
        string path = $"{Folder}/{name}.json", temp = path + ".tmp";
        using (var f = FileAccess.Open(temp, FileAccess.ModeFlags.Write))
        {
            if (f == null) return "The save could not be written: " + FileAccess.GetOpenError();
            f.StoreString(Save.Write(engine.S));
        }
        var err = DirAccess.RenameAbsolute(temp, path);
        return err == Error.Ok ? null : "The save could not be written: " + err;
    }

    public static bool Exists(string name) => FileAccess.FileExists($"{Folder}/{name}.json");
    public static LocalMatch Load(string name) => new(new Engine(Save.Read(FileAccess.GetFileAsString($"{Folder}/{name}.json"))));
    public static LocalMatch New(MatchConfig c) => new(Engine.NewMatch(c));
}
