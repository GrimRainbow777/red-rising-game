namespace RedRising.Rules;

// The world of books 1 to 3 only. No characters from the books, and nothing from later books.

public sealed record RegionInfo(int Id, string Name, string Kind, float X, float Y, int Credits, int Helium, int Influence, int Forts, int[] Links, string Text);
public sealed record HouseInfo(HouseId Id, string Name, string Words, string Strength, string Problem);
public sealed record ReformInfo(string Key, string Name, int Cost, string Text, (Color Color, int Loyalty)[] Effects);

public static class Lore
{
    public const int Agea = 4;

    public static readonly RegionInfo[] Regions =
    [
        new(0, "Olympus Mons", "Highland estates", 215, 330, 5, 1, 1, 1, [1, 2], "The tallest mountain on Mars, crowned with the estates of old Gold families."),
        new(1, "Arcadia", "Mines and farmland", 410, 170, 4, 4, 0, 0, [0, 2, 6], "Green plains won from the dust by centuries of Red and Brown labor, with rich seams beneath."),
        new(2, "Tharsis", "Helium-3 mines", 430, 430, 2, 5, 0, 0, [0, 1, 3, 4], "Deep volcanic shafts. The lowborn who work them are told the surface is still dead."),
        new(3, "Lykos", "Helium-3 mines", 560, 655, 1, 6, 0, 0, [2, 4, 7], "One of the oldest mining colonies, far beneath the southern rock."),
        new(4, "Agea", "Capital of Mars", 715, 450, 8, 0, 3, 2, [2, 3, 5, 7], "The ArchGovernor's city in the Valles Marineris. Nobody can claim Mars without it."),
        new(5, "Chryse", "Trade port", 860, 300, 6, 1, 1, 0, [4, 6, 8], "Silver counting-houses and docks where helium-3 is weighed, sold and stolen."),
        new(6, "Acidalia", "Shipyards", 690, 165, 3, 3, 0, 0, [1, 5], "Orange crews and Blue captains keep the northern yards running."),
        new(7, "Argyre", "Garrison basin", 830, 690, 4, 2, 0, 1, [3, 4, 9], "Gray barracks fill the old crater from wall to wall."),
        new(8, "Syrtis", "Helium-3 mines", 1085, 380, 2, 5, 0, 0, [5, 9, 10, 11], "Dark plains over rich seams. The shafts here have a history of silence."),
        new(9, "Hellas", "Foundries", 1130, 640, 5, 2, 0, 0, [7, 8, 10], "The great southern basin, lit all night by its furnaces."),
        new(10, "Elysium", "Highland cities", 1385, 435, 6, 1, 1, 1, [8, 9, 11], "White cities on the eastern rise, proud and expensive."),
        new(11, "Utopia", "Mines and plains", 1275, 190, 3, 4, 0, 0, [8, 10], "The name is an old joke among the people who dig there."),
    ];

    /// <summary>Starting pairs, in an order that puts two Houses on opposite sides of the planet.</summary>
    public static readonly int[][] Starts = [[0, 1], [10, 8], [9, 7], [6, 5]];

    public static readonly HouseInfo[] Houses =
    [
        new(HouseId.Augustus, "Augustus", "The lion of Mars", "Mines give 40% more helium-3.", "The Rising grows 10% faster in your provinces."),
        new(HouseId.Bellona, "Bellona", "The eagle of Mars", "Troops fight 8% better and champions duel at +1.", "Refusing a duel costs twice the standing."),
        new(HouseId.Julii, "Julii", "Masters of trade", "Provinces give 20% more credits.", "Few trust you. Everything bought with influence costs 20% more."),
        new(HouseId.Lune, "Lune", "Kin of the Sovereign", "You start with 12 more standing and earn 2 extra influence each turn.", "Losses of standing hurt 25% more."),
    ];
    public static HouseInfo Of(HouseId id) => Houses[(int)id];

    public static readonly ReformInfo[] Reforms =
    [
        new("lungs", "Shaft Safety Edict", 25, "Clean air and sound drills in every mine. The Rising loses recruits.", [(Color.Red, 14), (Color.Silver, -6)]),
        new("laurel", "Honest Laurel", 20, "The food prize for the best mining clan is finally awarded fairly. Mines give 15% more helium-3.", [(Color.Red, 8), (Color.Gray, -3)]),
        new("charter", "Silver Charter", 25, "Merchants write their own rules. Provinces give 15% more credits.", [(Color.Silver, 14), (Color.Copper, -6)]),
        new("census", "Copper Census", 25, "Every household counted and filed. Informants cost half, and you earn 2 extra influence each turn.", [(Color.Copper, 12), (Color.Red, -5)]),
        new("sect", "Blue Sect Privileges", 30, "Ship crews are raised and judged by their own. The Iron Rain costs a third less.", [(Color.Blue, 15), (Color.Gold, -5)]),
        new("pension", "Legion Pensions", 30, "Grays who live to grow old are paid for it. Each legion costs less to raise.", [(Color.Gray, 15), (Color.Silver, -6)]),
        new("quality", "Board of Quality Control", 30, "A secret police with an innocent name. Crackdowns are stronger and spies are caught more often.", [(Color.Copper, 5), (Color.Red, -8), (Color.Silver, -4)]),
        new("merit", "Old Merit", 30, "Commands go to the able and not the well-born. Your troops fight 10% better.", [(Color.Gold, -8), (Color.Gray, 8)]),
        new("sky", "Open the Sky", 45, "Tell the mines the truth: Mars was made green long ago. Reds rejoice, Golds are appalled, and the Rising loses its best argument.", [(Color.Red, 30), (Color.Gold, -18), (Color.Copper, -8)]),
    ];
    public static ReformInfo Reform(string key) => Reforms.First(r => r.Key == key);

    public static readonly string[] FirstNames =
        ["Severin", "Domitia", "Aurelian", "Livia", "Corvin", "Hadria", "Sabina", "Quintus", "Flavian", "Drusilla", "Calista", "Maximian", "Junia", "Tullia",
         "Ophelia", "Decimus", "Faustina", "Gallus", "Honoria", "Isaura", "Lucan", "Emeric", "Valeria", "Septimus", "Cornelia", "Rufian", "Marcella", "Otho"];

    public static string TraitText(Trait t) => t switch
    {
        Trait.Proud => "Takes every slight badly.",
        Trait.Devoted => "Will not betray you while any loyalty is left.",
        Trait.Ruthless => "Wins more battles, and feeds the Rising.",
        Trait.Beloved => "Earns 1 extra influence each turn.",
        _ => "Forgives in time. Loyalty recovers on its own.",
    };
    public static string OfficeText(Office o) => o switch
    {
        Office.Praetor => "Leads your troops. Command decides battles.",
        Office.Spymaster => "Runs informants and guards your circle. Cunning decides plots.",
        _ => "Your public face and duelist. Blade decides duels.",
    };
    public static string ColorJob(Color c) => c switch
    {
        Color.Gold => "Command. Troops fight worse when Golds hold back.",
        Color.Silver => "Money. Province credits depend on them.",
        Color.Copper => "Administration. Influence depends on them.",
        Color.Blue => "Fleets. The Iron Rain needs them.",
        Color.Gray => "Legions. Recruiting and defense depend on them.",
        _ => "Helium-3. When Reds stop digging, everything stops.",
    };
    public static string OwnerName(GameState s, int owner) => owner switch
    {
        Region.Minor => "a minor House",
        Region.Rebels => "the Rising",
        _ => "House " + Of(s.Houses[owner].Id).Name,
    };
}
