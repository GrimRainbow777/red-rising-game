using System.Text.Json;
using System.Text.Json.Serialization;
namespace RedRising.Rules;

public static class Save
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = false, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Converters = { new JsonStringEnumConverter() } };
    public static string Write(GameState s) => JsonSerializer.Serialize(s, Options);
    public static GameState Read(string json)
    {
        GameState s;
        try { s = JsonSerializer.Deserialize<GameState>(json, Options) ?? throw new InvalidDataException("Empty save."); }
        catch (JsonException e) { throw new InvalidDataException("This save cannot be read.", e); }
        if (s.Version != GameState.CurrentVersion || s.Regions.Count != Lore.Count(s.Config.Map) || s.Houses.Count != s.Config.Seats.Count) throw new InvalidDataException("This save does not fit this version of the game.");
        // A damaged file can still be well formed. With a holder or a question that does not exist the match would stop on a dead screen.
        if (s.Turn < 1 || s.League < -1 || s.League >= s.Houses.Count || !Enum.IsDefined(s.Config.Difficulty) || s.Houses.Any(h => h.Circle == null || h.Decisions == null || h.Decisions.Any(d => Events.All.All(e => e.Key != d.Key))) || s.Regions.Any(r => r.Owner < Region.Rebels || r.Owner >= s.Houses.Count)) throw new InvalidDataException("This save is damaged.");
        return s;
    }
    // Orders travel in this form too, once there is a network to send them over.
    public static string WriteOrders(IEnumerable<Order> o) => JsonSerializer.Serialize(o, Options);
    public static List<Order> ReadOrders(string json) => JsonSerializer.Deserialize<List<Order>>(json, Options) ?? [];
}
