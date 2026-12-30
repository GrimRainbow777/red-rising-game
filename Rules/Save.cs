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
        return s;
    }
    // Orders travel in this form too, once there is a network to send them over.
    public static string WriteOrders(IEnumerable<Order> o) => JsonSerializer.Serialize(o, Options);
    public static List<Order> ReadOrders(string json) => JsonSerializer.Deserialize<List<Order>>(json, Options) ?? [];
}
