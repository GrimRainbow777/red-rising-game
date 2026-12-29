namespace RedRising.Rules;

// The world of books 1 to 3 only. No characters from the books, and nothing from later books.

/// <summary>
/// A province. Lat and Lon place it on its globe. A satellite is a moon or station beside the globe and has no spot on the surface.
/// Links are roads on the same world, or fleet lanes when they lead to another one. At is the word before the name in a sentence, when it is not plain "in" or "on".
/// </summary>
public sealed record RegionInfo(int Id, World World, string Name, string Kind, float Lat, float Lon, bool Satellite, int Credits, int Helium, int Influence, int Forts, int Guard, int[] Links, string Text, string At = "");
public sealed record WorldInfo(World Id, string Name, string Title, string Text, string Bonus, string BonusText);
public sealed record HouseInfo(HouseId Id, string Name, string Words, string Strength, string Problem);
public sealed record ReformInfo(string Key, string Name, int Cost, string Text, (Color Color, int Loyalty)[] Effects);

public static class Lore
{
    public const int Agea = 4, Phobos = 12, Citadel = 13, Io = 33, Callisto = 35;
    /// <summary>Where House Raa begins in the Core, which has no home for it. It gets this one province, because nobody else is near.</summary>
    public const int Landing = 30;

    public static readonly WorldInfo[] Worlds =
    [
        new(World.Mars, "Mars", "The red heart", "Green valleys and new seas above, and miles of mines below. No other world has so much helium-3, and no fleet or farm of the Society can live without it.", "The helium throne", "Your mines give 25% more helium-3."),
        new(World.Luna, "Luna", "Seat of the Sovereign", "The Society was born here, in cities stacked so high that the poor never see the Sun.", "Heart of the Society", "You earn 5 extra influence each turn."),
        new(World.Earth, "Earth", "The first home", "The old mother of mankind, conquered long ago and still too rich to ignore.", "Cradle of mankind", "You earn 12 extra credits each turn."),
        new(World.Venus, "Venus", "The shipwrights' pearl", "Warm seas, white islands, and the busiest shipyards in the Core.", "Masters of the yards", "The Iron Rain burns half as much helium-3."),
        new(World.Mercury, "Mercury", "The Sun's anvil", "Small, bright and rich in metal, with cities that hide from the noon.", "Metal without end", "Each legion costs 2 fewer credits."),
        new(World.Jupiter, "Jupiter", "Realm of the Moon Lords", "Proud, spare people on hard moons, and the great ring of docks that builds their ships.", "Moon Lord discipline", "Your troops fight 15% better."),
        new(World.Saturn, "Saturn", "The quiet edge", "Cold moons under the rings, so far from Luna that its laws arrive late. Within living memory the Sovereign had one of them burned. Rhea still hangs there, black, and nobody has gone back.", "Too far to be bullied", "The loyalty of your Colors no longer fades with time."),
    ];
    public static WorldInfo Of(World w) => Worlds[(int)w];

    // The order matters: every map size is the first part of this list, so a province keeps its number on every map.
    public static readonly RegionInfo[] Regions =
    [
        new(0, World.Mars, "Olympus Mons", "Mountain of the eagle", 20, -131, false, 8, 1, 1, 1, 4, [1, 2], "The tallest mountain of all, with eagles on its gates. House Bellona has kept its hearth up here for centuries.", "on"),
        new(1, World.Mars, "Arcadia", "Farming coast", 47, -88, false, 5, 4, 0, 0, 4, [0, 2, 6, 11], "Green plains that run down to the northern sea. Reds and Browns won both from the dust, and few of them have ever been allowed to swim."),
        new(2, World.Mars, "Tharsis", "Helium-3 mines", 3, -83, false, 4, 5, 0, 0, 4, [0, 1, 3, 4], "Deep volcanic shafts under a sleeping mountain. The people who work them are told that the air above would kill them."),
        new(3, World.Mars, "Lykos", "Helium-3 mines", -34, -54, false, 2, 4, 0, 0, 4, [2, 4, 7], "A small old colony under the cold forests of the south. Its people dance well, and believe they are pioneers."),
        new(4, World.Mars, "Agea", "Capital of Mars", 0, -19, false, 9, 0, 3, 2, 10, [2, 3, 5, 7, 12], "The ArchGovernor's city on the green floor of the Valles Marineris, behind a wall of steel ninety kilometers long."),
        new(5, World.Mars, "Chryse", "Trade port", 25, 13, false, 8, 1, 1, 1, 4, [4, 6, 8, 12, 19], "Silver counting-houses and docks where helium-3 is weighed, sold and stolen."),
        new(6, World.Mars, "Acidalia", "Island shipyards", 48, -25, false, 5, 3, 0, 1, 4, [1, 5, 18], "Slipways on a string of northern islands. Orange crews build in the spray, and Blue captains wait for their ships."),
        new(7, World.Mars, "Argyre", "Lakeside garrisons", -40, 7, false, 9, 6, 0, 1, 4, [3, 4, 9], "Gray barracks ring the old crater lake, right above some of the richest seams of the south."),
        new(8, World.Mars, "Syrtis", "Helium-3 mines", 12, 64, false, 4, 5, 0, 1, 7, [5, 9, 10, 11], "Dark plains over rich seams. The shafts here have a history of silence."),
        new(9, World.Mars, "Hellas", "Foundries", -32, 74, false, 9, 5, 0, 1, 4, [7, 8, 10, 35], "A wide lake in the great southern basin, red all night with the light of its furnaces."),
        new(10, World.Mars, "Elysium", "Highland cities", 2, 131, false, 7, 1, 1, 1, 4, [8, 9, 11, 27], "White cities on the eastern rise, among old bannermen and older orchards."),
        new(11, World.Mars, "Utopia", "Islands and mines", 43, 107, false, 4, 4, 0, 0, 4, [1, 8, 10], "Low islands where the northern sea drowned the plain, with shafts below the waves. The name is an old joke among the people who dig there."),
        new(12, World.Mars, "Phobos", "Moon of docks", 0, 0, true, 9, 0, 1, 1, 9, [4, 5, 17, 18, 31], "Thirty million people live in its needles and hollows, and all the helium-3 of Mars passes through its docks."),

        new(13, World.Luna, "The Citadel", "The Sovereign's seat", 8, -8, false, 6, 0, 5, 3, 16, [14, 15], "Woods, lakes and villas around one tower shaped like a sword. Purple Praetorians guard whoever sits here.", "in the"),
        new(14, World.Luna, "The High City", "City of layers", -16, 38, false, 9, 0, 3, 1, 9, [13, 15, 16, 18], "The greatest city of the Society, street above street. Every level down is darker, poorer and louder, until the last one, which is called Lost City.", "in the"),
        new(15, World.Luna, "Sea of Serenity", "Crowded shore", 40, 14, false, 7, 0, 2, 0, 5, [13, 14, 16, 17], "Towers stand shoulder to shoulder along the dark water. One district alone holds five million people, and all of them are late.", "in the"),
        new(16, World.Luna, "Mare Anguis", "Harbor districts", 22, 74, false, 6, 1, 0, 0, 5, [14, 15, 17], "The Serpent Sea, and the millions who live along it. The tenements go down to the waterline. The rents do not."),
        new(17, World.Luna, "Far Side", "Refineries", 10, 160, false, 4, 2, 0, 0, 5, [12, 15, 16, 18], "The half of Luna that visitors are not shown. A whole fleet could hide behind it, and some have.", "on the"),
        new(18, World.Luna, "Flaminius Docks", "Orbital dock", 0, 0, true, 7, 0, 2, 1, 7, [14, 17, 6, 12, 19, 27], "The gate of Earth and Luna, where every civilian ship is searched.", "at the"),

        new(19, World.Earth, "Africa", "Spaceports", 6, 20, false, 8, 0, 1, 0, 7, [20, 21, 23, 5, 18], "The last great launch fields of Earth. Leaving this planet is hard work, so most cargo goes by way of Luna."),
        new(20, World.Earth, "Asia", "Megacities", 42, 92, false, 10, 0, 1, 0, 8, [19, 22, 23], "More people than some whole moons, and as many Coppers counting them."),
        new(21, World.Earth, "The Americas", "Farm belts", 22, -88, false, 8, 0, 0, 0, 5, [19, 22, 23], "Two continents of grain and cattle. The ships that feed Luna are loaded here.", "in the"),
        new(22, World.Earth, "South Pacifica", "Silos and sea farms", -28, 142, false, 6, 1, 0, 0, 6, [20, 21], "A poor corner of a rich world: grain silos, sea farms, and families who have given their children to the Grays for generations."),
        new(23, World.Earth, "Europe", "Old capitals", 52, 14, false, 6, 0, 2, 1, 7, [19, 20, 21], "Old capitals of music and marble, with ruins between them. Every soprano dreams of the stage in Vienna."),

        new(24, World.Venus, "Ishtar", "Highland palaces", 58, -10, false, 7, 0, 2, 1, 9, [25, 27], "Cool heights above the warm sea, where the rich of the Core wait out the wars they pay for."),
        new(25, World.Venus, "Aphrodite", "Island cities", -5, 70, false, 9, 0, 0, 0, 5, [24, 26, 27], "A long chain of white beaches, reefs and pleasure cities."),
        new(26, World.Venus, "Lada", "Reef mines", -52, -20, false, 7, 1, 0, 0, 5, [25], "Low islands in the southern sea, with deep shafts beneath the coral."),
        new(27, World.Venus, "Venusian Shipyards", "Orbital shipyards", 0, 0, true, 8, 0, 0, 1, 9, [24, 25, 10, 18, 28], "One of the two great yards of the Society. Hulls hang here in rows, with their ribs open to the stars.", "at the"),

        new(28, World.Mercury, "Caloris", "Crater cities", 28, -40, false, 9, 0, 1, 1, 8, [27, 29, 30], "Glass towers inside the widest crater on the planet."),
        new(29, World.Mercury, "Borealis", "Polar plains", 62, 60, false, 7, 1, 0, 0, 5, [28, 30], "Smooth northern plains where the shade lasts long enough to work."),
        new(30, World.Mercury, "Discovery", "Metal mines", -38, 48, false, 7, 1, 0, 0, 5, [28, 29], "A cliff longer than some countries, cut open for its iron."),

        new(31, World.Jupiter, "Ganymede Dockyards", "The great ring", 0, 0, true, 8, 0, 0, 2, 11, [12, 32, 35], "A gray curve of docks two hundred kilometers long, high above the moon. The oldest slip is two and a half centuries old.", "at the"),
        new(32, World.Jupiter, "Ganymede", "Forests and oceans", 0, 0, true, 7, 0, 1, 0, 9, [31, 33, 34, 35], "The largest moon of all, blue and green and glowing with cities."),
        new(33, World.Jupiter, "Io", "Farms under shields", 0, 0, true, 6, 1, 1, 2, 7, [32, 34], "The breadbasket of the Rim. Round green farms lie under shields in a yellow desert, and feed every table from here to Uranus."),
        new(34, World.Jupiter, "Europa", "Banks and storms", 0, 0, true, 9, 0, 0, 0, 10, [32, 33], "One dark sea, quiet banks, and holiday homes with very thick windows. The hurricanes pay no attention to either."),
        new(35, World.Jupiter, "Callisto", "Training grounds", 0, 0, true, 6, 1, 1, 1, 11, [9, 31, 32, 36], "Old, scarred and full of recruits. Half of the Rim has learned to march here, and the road to Saturn begins here."),

        new(36, World.Saturn, "Titan", "Amber cities", 0, 0, true, 8, 1, 1, 1, 10, [35, 37, 38], "Lamps burn all day under the orange haze. The ArchGovernor here obeys Luna, as soon as the mail arrives."),
        new(37, World.Saturn, "Iapetus", "Two-faced moon", 0, 0, true, 6, 2, 1, 0, 8, [36, 38], "One side black, one side white. The miners say it suits their masters."),
        new(38, World.Saturn, "Enceladus", "Ice harbors", 0, 0, true, 7, 1, 0, 0, 8, [36, 37], "Fountains of ice taller than any tower, and quiet harbors beneath them."),
    ];

    static string Bare(string name) => name.StartsWith("The ") ? name[4..] : name;
    /// <summary>The name of a province inside a sentence, such as "the Citadel" or "Arcadia".</summary>
    public static string InText(int region) => Regions[region] is var r && r.At.EndsWith("the") ? "the " + Bare(r.Name) : r.Name;
    /// <summary>The same as an answer to "where": "in Arcadia", "on Phobos", "at the Flaminius Docks".</summary>
    public static string Where(int region) => Regions[region] is var r && r.At != "" ? $"{r.At} {Bare(r.Name)}" : (r.Satellite ? "on " : "in ") + r.Name;

    public static int Count(MapSize m) => m switch { MapSize.Mars => 13, MapSize.Luna => 19, MapSize.Core => 31, _ => Regions.Length };
    public static string NameOf(MapSize m) => m switch { MapSize.Mars => "Mars", MapSize.Luna => "Mars and Luna", MapSize.Core => "The Core", _ => "The Solar System" };
    public static int MaxHouses(MapSize m) => m switch { MapSize.Mars => 4, MapSize.Luna => 4, MapSize.Core => 5, _ => 6 };
    /// <summary>The province a House must hold to claim the Sovereign's seat.</summary>
    public static int Throne(int regionCount) => regionCount > Citadel ? Citadel : Agea;
    /// <summary>What such a claim is for: a match on Mars alone is about the planet, and every larger one about the whole Society.</summary>
    public static string Prize(int regionCount) => Throne(regionCount) == Citadel ? "the Sovereign's seat" : "the ArchGovernor's seat";
    /// <summary>The title that comes with it.</summary>
    public static string Title(int regionCount) => Throne(regionCount) == Citadel ? "Sovereign" : "ArchGovernor of Mars";
    public static IEnumerable<World> WorldsIn(int regionCount) => Regions.Take(regionCount).Select(r => r.World).Distinct();

    static readonly Dictionary<int, int[][]> linkCache = new[] { MapSize.Mars, MapSize.Luna, MapSize.Core, MapSize.System }
        .ToDictionary(Count, m => Regions.Take(Count(m)).Select(r => r.Links.Where(l => l < Count(m)).ToArray()).ToArray());
    /// <summary>Neighbors of a province on a map with this many provinces.</summary>
    public static int[] Links(int region, int regionCount) => linkCache[regionCount][region];
    public static bool Crosses(int a, int b) => a >= 0 && b >= 0 && a < Regions.Length && b < Regions.Length && Regions[a].World != Regions[b].World;
    /// <summary>The first stop on the shortest way from one world to another.</summary>
    public static World Toward(World from, World to, IEnumerable<World> worlds)
    {
        var all = worlds.ToList(); var seen = new HashSet<World> { to }; var queue = new Queue<World>([to]);
        while (queue.TryDequeue(out var w)) { if (Lane(from, w)) return w; foreach (var n in all) if (Lane(n, w) && seen.Add(n)) queue.Enqueue(n); }
        return to;
    }
    /// <summary>True for two worlds with a fleet lane between them.</summary>
    public static bool Lane(World a, World b) => lanes.Contains((a, b));
    static readonly HashSet<(World, World)> lanes = [.. Regions.SelectMany(r => r.Links.Select(l => (r.World, Regions[l].World))).Where(x => x.Item1 != x.Item2)];

    /// <summary>
    /// Starting places used when they are dealt at random. The first two are on opposite sides of Mars.
    /// Each lists its provinces in the order in which they are given out: see Land.
    /// </summary>
    public static int[][] Starts(MapSize m) => m switch
    {
        MapSize.Mars => [[0, 1], [10, 11], [9, 7], [6, 5]],
        MapSize.Luna => [[0, 1, 2], [10, 11, 8], [9, 7, 3], [17, 16]],
        MapSize.Core => [[0, 1, 2], [6, 5, 12], [9, 7, 3], [17, 16], [21, 22], [25, 24], [30, 29]],
        _ => [[0, 1, 2], [6, 5, 12], [9, 7, 3], [17, 16], [21, 22], [25, 24], [30, 29], [33, 32], [37, 38]],
    };
    /// <summary>The provinces with which a House begins at home, or null when its world is not on this map.</summary>
    public static int[]? HomeOf(HouseId h, MapSize m)
    {
        int[] home = h switch
        {
            // Olympus Mons is Bellona land in the books, Augustus lives beside Agea, and Telemanus in the east.
            HouseId.Augustus => [9, 7], HouseId.Bellona => m == MapSize.Mars ? [0, 1] : [0, 1, 2], HouseId.Telemanus => [10, 11],
            HouseId.Julii => [6, 5], HouseId.Lune => [17, 16], _ => [33, 32],
        };
        return home[0] < Count(m) ? home : null;
    }
    /// <summary>
    /// Legions and buildings in each province with which a House begins at home. Neighbors is the number of other Houses that begin on the same world.
    /// A crowded world leaves less room to grow, but its land is older and richer. The quiet east is the other way round.
    /// </summary>
    /// <remarks>In a match that is long for its map, small advantages grow for longer. The Houses of Mars, who meet rich neighbors first, then begin with less, and those far from it with more.</remarks>
    public static (int Legions, int Works) StartOf(HouseId h, MapSize m, int neighbors, bool longer)
    {
        var (legions, works) = StartOf(h, m, neighbors); if (!longer || m == MapSize.Mars) return (legions, works);
        var (more, built) = h switch { HouseId.Augustus => (-1, -1), HouseId.Bellona => (0, -1), HouseId.Lune => m == MapSize.Core ? (0, 1) : (3, 2), HouseId.Raa => m == MapSize.Luna ? (0, 0) : (2, 1), _ => (0, 0) };
        return (legions + more, Math.Clamp(works + built, 0, 6));
    }
    static (int Legions, int Works) StartOf(HouseId h, MapSize m, int neighbors) => h switch
    {
        HouseId.Augustus => m == MapSize.System ? (10, 3 + neighbors) : (m == MapSize.Core ? 6 : 5, Math.Clamp(2 * neighbors, 0, m == MapSize.Mars ? 6 : 5)), HouseId.Bellona => m == MapSize.Mars ? (7, neighbors) : (8, neighbors + 1), HouseId.Julii => m == MapSize.System ? (9, 5) : (m == MapSize.Mars ? 6 : 7, m == MapSize.Luna ? 6 : m == MapSize.Mars ? 2 : 4),
        HouseId.Telemanus => m == MapSize.System ? (9, 5) : (m == MapSize.Core ? 9 : 6, 4 - neighbors), HouseId.Lune => m == MapSize.Luna ? (2, neighbors) : m == MapSize.System ? (5, 2 + neighbors) : (3, 1 + neighbors),
        // On the largest map the Moon Lords have Jupiter to themselves. In the Core they are guests in a single province.
        _ => m == MapSize.System ? (2, 0) : m == MapSize.Core ? (7, 2) : (6, Math.Min(neighbors, 2)),
    };
    /// <summary>The part of a starting place that a House gets when places are dealt at random: two provinces, and on the larger maps one more for each other House on the same world.</summary>
    public static int[] Land(int[] place, MapSize m, IEnumerable<int[]> others) => [.. place.Take(m == MapSize.Mars ? 2 : 2 + others.Count(o => Regions[o[0]].World == Regions[place[0]].World))];

    // ---------------------------------------------------------------- minor Houses

    /// <summary>
    /// The family that holds each province while none of the great Houses does. All of them are names of Houses in the books, and only names. Where a book ties one to a place, it stands there:
    /// Arcos on Europa, Cordovan on Ganymede, Rath on Elysium, Caan on Phobos, Trachus in the south of Mars, Carthii on Venus, Norvo beyond Jupiter. Some own land on more than one world.
    /// </summary>
    static readonly string[] families =
    [
        "Adriatus", "Volox", "Corvo", "Trachus", "Corialus", "Valii", "Velocitor", "Ran", "Falthe", "Sarna", "Rath", "Tanus", "Caan",
        "", "Grimmus", "Thorne", "Faran", "Barca", "Rein", "Severus", "Drusilla", "Fabii", "Drusilla", "Severus", "Carthii", "Carthii", "Rein", "Carthii", "Valii", "Faran", "Barca",
        "Cordovan", "Cordovan", "Norvo", "Arcos", "Falthe", "Norvo", "Corvo", "Ran",
    ];
    /// <summary>Whoever holds a province that belongs to no great House: "House Falthe", or "the Praetorian Guard" in the Citadel, which serves the office and not a family.</summary>
    public static string Holder(int region) => region == Citadel ? "the Praetorian Guard" : "House " + families[region];

    /// <summary>Families whose lancers may win a place in the inner circle of a great House.</summary>
    public static readonly string[] Families = [.. families.Where(f => f != "").Distinct()];

    /// <summary>Given names and family names that open no doors. Whoever kneels to a great House out of nowhere has one of each.</summary>
    public static readonly string[] Strangers = ["Aelia", "Nerissa", "Hadrian", "Silvana", "Castor", "Portia", "Remus", "Fabian", "Calix", "Vesper", "Marcian", "Renata"];
    public static readonly string[] Nobodies = ["Tessaro", "Ostian", "Lucero", "Novian", "Merro", "Sestian", "Corvane", "Altair", "Verrin", "Pellario"];

    public static readonly HouseInfo[] Houses =
    [
        new(HouseId.Augustus, "Augustus", "The lion of Mars", "Your mines give 40% more helium-3.", "The Rising grows 10% faster in your provinces."),
        new(HouseId.Bellona, "Bellona", "The eagle of Mars", "Your troops fight 8% better, and your champion has 1 more Blade in a duel.", "Refusing a duel costs you twice as much standing."),
        new(HouseId.Julii, "Julii", "The sun of trade", "Your provinces give 15% more credits.", "Few trust you. Everything bought with influence costs 20% more."),
        new(HouseId.Lune, "Lune", "The crescent of Luna", "You start with 8 more standing and earn 3 extra influence each turn.", "Whenever you lose standing, you lose 25% more."),
        new(HouseId.Telemanus, "Telemanus", "The fox at the door", "Your inner circle starts 12 more loyal, and their loyalty does not wear away. Legions cost 1 fewer credit.", "Too honest to scheme. Your bribes are caught twice as often."),
        new(HouseId.Raa, "Raa", "The dragon of the Rim", "Your provinces defend 15% better.", "Luna has never trusted the Rim. You start with 8 less standing."),
    ];
    public static HouseInfo Of(HouseId id) => Houses[(int)id];

    public static readonly ReformInfo[] Reforms =
    [
        new("lungs", "Shaft Safety Edict", 25, "Clean air, sound drills and real pay for the danger in every mine. The Rising loses recruits.", [(Color.Red, 14), (Color.Silver, -6)]),
        new("laurel", "Honest Laurel", 20, "The food prize that the best mining clan wins each quarter is finally awarded fairly. Your mines give 25% more helium-3.", [(Color.Red, 8), (Color.Gray, -3)]),
        new("charter", "Silver Charter", 25, "Merchants write their own rules. Your provinces give 15% more credits.", [(Color.Silver, 14), (Color.Copper, -6)]),
        new("census", "Copper Census", 25, "Every household counted and filed. Informants cost half, and you earn 2 extra influence each turn.", [(Color.Copper, 12), (Color.Red, -5)]),
        new("sect", "Blue Sect Privileges", 25, "The sects that raise the Blues may also judge them. The Iron Rain burns half as much helium-3.", [(Color.Blue, 15), (Color.Gold, -5)]),
        new("pension", "Pensions Paid in Full", 30, "Every Gray is promised a pension after twenty years, and most are refused it. Yours will get it. Each legion costs 2 fewer credits.", [(Color.Gray, 15), (Color.Silver, -6)]),
        new("quality", "Quality Control Mandate", 25, "The Board of Quality Control may open every door in your provinces, even the gilded ones. Crackdowns are stronger, and rivals who bribe your people are caught more often.", [(Color.Copper, 8), (Color.Red, -8), (Color.Gold, -5)]),
        new("merit", "Old Merit", 30, "Rank goes to the able and not the well-born. Your troops fight 10% better.", [(Color.Gold, -8), (Color.Gray, 8)]),
        new("sky", "Open the Sky", 40, "Tell the mines the truth: Mars was made green long ago. Reds rejoice, Golds are appalled, and the Rising loses its best argument.", [(Color.Red, 30), (Color.Gold, -18), (Color.Copper, -8)]),
    ];
    public static ReformInfo Reform(string key) => Reforms.First(r => r.Key == key);

    /// <summary>Given names by House, in the manner of each family. No name belongs to two Houses, and none is the name of a character in the books.</summary>
    public static string[] Names(HouseId h) => names[(int)h];
    static readonly string[][] names =
    [
        ["Aurelian", "Domitia", "Septimus", "Honoria", "Gordian", "Faustina", "Maximian", "Plotina", "Probus", "Sabina", "Caecilian", "Galeria"],
        ["Corvin", "Junia", "Quintus", "Marcella", "Otho", "Camilla", "Torquatus", "Justina", "Varian", "Lucilla", "Decimus", "Aquila"],
        ["Calista", "Flavian", "Isaura", "Severin", "Tullia", "Crispin", "Petronia", "Cyprian", "Vibia", "Emeric", "Lavinia", "Rufina"],
        ["Lucan", "Ophelia", "Evander", "Cynthia", "Caelian", "Phoebe", "Philon", "Theodosia", "Leander", "Hadria", "Ariston", "Selene"],
        ["Torvax", "Ixia", "Axon", "Roxane", "Broxus", "Oxana", "Tarax", "Rexa", "Garrax", "Maxia", "Voltax", "Moxa"],
        ["Theron", "Leda", "Orestes", "Ianthe", "Damon", "Halia", "Eteon", "Phaedra", "Adrastos", "Danae", "Cleon", "Eudora"],
    ];

    /// <summary>What people whisper about a lancer without a name, as the end of "They have no family, and".</summary>
    public static string Talent(Person p) => p.Command >= Math.Max(p.Cunning, p.Blade) ? "the best eye for a battle that anybody at the Academy can remember" : p.Cunning >= p.Blade ? "a memory for everything that the people at this table would like to see forgotten" : "a razor that has not lost a duel since the Institute";

    public static string TraitText(Trait t) => t switch
    {
        Trait.Proud => "Takes every slight badly, and loses loyalty faster.",
        Trait.Devoted => "Will not betray you while any loyalty is left.",
        Trait.Ruthless => "As Imperator, wins more battles and feeds the Rising.",
        Trait.Beloved => "Earns 1 extra influence each turn.",
        _ => "Forgives in time. Low loyalty recovers on its own.",
    };
    public static string OfficeText(Office o) => o switch
    {
        Office.Imperator => "Leads your fleets and legions. Command makes them fight better.",
        Office.Politico => "Runs informants and guards your circle. Cunning makes your bribes work better and rivals' bribes work worse.",
        _ => "Your public face, and the razor that fights your duels. Blade decides them.",
    };
    public static string ColorJob(Color c) => c switch
    {
        Color.Gold => "They lead. Your troops fight worse when Golds hold back.",
        Color.Silver => "They run the money. Your credits depend on them.",
        Color.Copper => "They run the offices. Your influence depends on them.",
        Color.Blue => "They fly the ships, and are raised for nothing else. The Iron Rain and marches between worlds need them.",
        Color.Gray => "They fill your legions and do the fighting.",
        _ => "They dig the helium-3. When Reds stop, everything stops.",
    };
    /// <summary>The name of an owner inside a sentence. Region is the province in question, because every minor House has a name of its own.</summary>
    public static string OwnerName(GameState s, int owner, int region) => owner switch
    {
        Region.Minor => Holder(region),
        Region.Rebels => "the Rising",
        _ => "House " + Of(s.Houses[owner].Id).Name,
    };
}
