namespace RedRising.Rules;

// STUB until branch v6-hcwords is merged. Delete this file then.
public enum Channel { Society, Legions, Circuit, Net }
public enum Signal { Clear, Bought, Black, Stolen }
public sealed record Story(int Turn, Channel Channel, string Key, string Headline, string Lead, string Facts, int Region, string Footage, string Speaker, int Weight, bool Yours);
public sealed record Speaker(string Key, string Name, string Role, string Color);
public static partial class Broadcast
{
    static readonly Speaker[] cast = [new("amarant", "Ysolde Amarant", "Violet, first voice of the Society", "9a6bd8"), new("pell", "Lucien Pell", "Violet, your evening with the high families", "9a6bd8"), new("harrow", "Brann ti Harrow", "Gray, with the legions", "98a0aa"), new("flamma", "Dorian Flamma", "Pink, the voice of the Circuit", "f08cb4"), new("lorne", "Perpetua ag Lorne", "Silver, the market report", "c8ced8"), new("table", "The Evening Table", "Four guests, one opinion", "9a6bd8"), new("throne", "The Sovereign", "The daily address", "e6b84a"), new("helm", "The voice under the helm", "Stolen signal", "e0402e")];
    public static Speaker Who(string key) => cast.FirstOrDefault(s => s.Key == key) ?? cast[0];
    public const int LongestHeadline = 46; public static int Last(PlayerView v) => v.Over ? v.Turn : Math.Max(1, v.Turn - 1);
    public static string Ident(Channel c) => c.ToString();
    public static Signal? Force; public static Signal SignalOf(PlayerView v) => v.Me.News.Any(n => n.Turn == v.Turn - 1 && n.Text.Contains("steals")) ? Signal.Stolen : v.Me.Screens switch { "buy" => Signal.Bought, "black" => Signal.Black, _ => Signal.Clear };
    public static IReadOnlyList<Story> Of(PlayerView v, int turn) => [.. v.Me.News.Where(n => n.Turn == turn).Select(n =>
    {
        var h = v.Happenings.FirstOrDefault(h => h.Text == n.Text); string t = n.Text.Split(". ")[0].TrimEnd('.'); if (t.Contains(": ")) t = t[(t.IndexOf(": ") + 2)..]; string head = t.Length <= 46 ? t : t[..t[..46].LastIndexOf(' ')];
        var (c, f, s) = n.Kind switch { NewsKind.War => (Channel.Legions, "battle", "harrow"), NewsKind.Rising => (Channel.Net, "uprising", "pell"), NewsKind.Politics => (Channel.Circuit, "senate", "flamma"), _ => (Channel.Society, "place", "amarant") };
        return new Story(turn, c, n.Kind.ToString(), head, "The House of the lion stands tall tonight. The people of the city line the streets and sing.", n.Text, n.Region, f, s, h != null ? 60 : 20, h?.Attacker == v.Seat || h?.Defender == v.Seat);
    }).OrderByDescending(s => s.Weight)];
    public static IReadOnlyList<string> Ticker(PlayerView v, int turn) => ["Obedience. Sacrifice. Prosperity.", "The docks of Phobos stay open", "Every Color in its place", .. Of(v, turn).Select(s => s.Headline)];
    public static IReadOnlyList<Story> Fillers(PlayerView v, int turn, Channel c) => [new(turn, c, "address", "The daily address", "Obedience. Sacrifice. Prosperity. The Sovereign speaks to every world at the same hour.", "Nothing has happened.", -1, "address", "throne", 1, false)];
    public static string[] Headlines(PlayerView v, int region) => [.. Of(v, v.Turn - 1).Take(6).Select(s => s.Headline)];
}
