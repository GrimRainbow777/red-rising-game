using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>How somebody looks: the figure and the paint of the clothes. The alpha of the paint says how new they are.</summary>
public readonly record struct Dressed(string Figure, Color Paint) { public void Deconstruct(out string figure, out Color paint) => (figure, paint) = (Figure, Paint); }

/// <summary>
/// Who wears what, and what each figure does with its hands. Every Color has its own figures (tools/city/people.py); which of them somebody gets, and in what cloth,
/// depends on the zone and the province: rich cloth high up, work suits where people work, washed-out gray at the bottom.
/// </summary>
public static class Wardrobe
{
    /// <summary>What a Color can look like in one kind of place: figures, each as often as it is named, and paints.</summary>
    sealed record Rack(string[] Figures, Color[] Paints);
    static Rack R(string figures, string paints) => new(figures.Split(' '), [.. paints.Split(' ').Select(h => new Color(h))]);
    static readonly Dictionary<string, Rack> common = new()
    {
        ["Gold"] = R("gold_officer gold_officer_f gold_lord gold_lady gold_lady", "17171d ece8de 17171d ece8de 6d1522 1c2c4e 23493c"), ["Silver"] = R("silver_m silver_f", "3d4a5c 8e99a8 23272f b9c0ca 54465c"), ["Copper"] = R("copper_m copper_f", "8a4d2c 6d3b22 9c6a44 54382c"),
        ["White"] = R("white_m white_f", "f1ede2 e4ddcc f6f4ee"), ["Blue"] = R("blue_m blue_f", "1f3f7a 2c5597 16294f 39649c"), ["Yellow"] = R("yellow_m yellow_f", "e6dcae d8c27a efe9d2 c7a94c"), ["Green"] = R("green_m green_f", "39633c 28472f 5f7f4a 3f5a50"),
        ["Violet"] = R("violet_m violet_f violet_f", "6b3a94 a24f8e 3f3a86 c08a3e 2f7f86"), ["Orange"] = R("orange_m orange_f orange_m", "b8642a 8a5a34 c98a4a 5d6068"), ["Gray"] = R("trooper trooper trooper_f", "5a5f66"), ["Brown"] = R("brown_m brown_f", "8a6a48 6b4e35 a58a66 5c5a48"),
        ["Obsidian"] = R("giant_m giant_f giant_black", "4a4038"), ["Pink"] = R("pink_f pink_f pink_m", "d995a6 efd3d0 9c4560 c9a0c4 7f5a8c"), ["Red"] = R("red_man red_woman red_wife red_man", "9a4a34 7d3a2c b0704a 6a5a4c"), ["Child"] = R("child_m child_f", "a8563c 6f7f8a b89a5a 7a8a5c"),
    };
    static readonly Dictionary<(string Color, Zone Zone), Rack> special = new()
    {
        [("Gold", Zone.Palace)] = R("gold_officer gold_officer_f gold_officer gold_knight gold_knight_f gold_lady gold_lord", "141419 141419 efebe2 141419 7a1826"), [("Gold", Zone.Barracks)] = R("gold_knight gold_knight_helm gold_officer gold_officer_f", "141419 efebe2"),
        [("Obsidian", Zone.High)] = R("giant_helm giant_black", "26262b"), [("Obsidian", Zone.Palace)] = R("giant_helm giant_helm giant_black", "26262b"), [("Obsidian", Zone.Barracks)] = R("giant_black giant_helm giant_m", "26262b"),
        [("Orange", Zone.Port)] = R("docker_m docker_f orange_m", "c2662a a35424 4d5a68"), [("Orange", Zone.Works)] = R("docker_m orange_m orange_f", "a5602f 7a5638 565a60"), [("Orange", Zone.Mine)] = R("orange_m orange_f", "8a5030 6a4a38"),
        [("Red", Zone.Port)] = R("docker_m docker_f red_man", "8f4a30 6d5648 7a7670"), [("Red", Zone.Works)] = R("docker_m red_man red_wife miner_m", "8f4a30 6d5648 7a7670"), [("Red", Zone.Mine)] = R("miner_m miner_f miner_m miner_m red_man", "8a3f2a 6e3a2a 75604f"), [("Red", Zone.Fields)] = R("red_man red_wife", "8f5a3c 8a7a62"),
        [("Gray", Zone.Mine)] = R("mine_guard", "5c5a50 4e5048 665a48"), [("Gray", Zone.Low)] = R("mine_guard trooper", "55564f 60594c"),
    };
    /// <summary>What each world puts on when it can choose. It colors those who live high up.</summary>
    static readonly Dictionary<Rules.World, Color[]> fashions = new Dictionary<Rules.World, string>
    {
        [Rules.World.Mars] = "8c1f1f d9b98a 2c2a30 b5562c", [Rules.World.Luna] = "20202a e9e7e2 4b3a78 8fa3bf", [Rules.World.Earth] = "2f5a48 e6ddc6 3a4f7a a87f3c", [Rules.World.Venus] = "2f9a94 f6ead2 e39a7a 3b6ea5", [Rules.World.Mercury] = "d0a24a 6e2f24 f0dcae 4a3a4e",
    }.ToDictionary(p => p.Key, p => p.Value.Split(' ').Select(h => new Color(h)).ToArray());
    static readonly Color[] Plates = [.. "d8ab4e d8ab4e 2a2830 2a2830 d9d6cf 6e1c22 2c4270 b9773c".Split(' ').Select(h => new Color(h))];
    /// <summary>The metal of a knight's armor.</summary>
    public static Color Plate(int number) => Plates[number % Plates.Length];
    static readonly Color[] uniforms = [.. "17171d ece8de 17171d ece8de 6d1522 1c2c4e".Split(' ').Select(h => new Color(h))];
    /// <summary>The cloth of a Gold in uniform.</summary>
    public static Color Uniform(int number) => uniforms[number % uniforms.Length];
    static readonly Color Ash = new("85807a");
    /// <summary>Provinces where Obsidians walk about as themselves, because it is their home or the end of all roads.</summary>
    static bool Wild(int region) => region is 38;

    static uint Mix(int n) { uint h = (uint)n * 2654435761u; h ^= h >> 15; h *= 2246822519u; return h ^ h >> 13; }
    /// <summary>Somebody of a Color in a zone. The same number always gives the same person.</summary>
    public static Dressed Of(string color, Zone zone, int number, int region = -1)
    {
        uint h = Mix(number + 71); float a = (h & 1023) / 1023f, b = (h >> 10 & 1023) / 1023f; var rack = special.GetValueOrDefault((color, zone)) ?? common.GetValueOrDefault(color) ?? common["Brown"]; string figure = rack.Figures[(h >> 20) % rack.Figures.Length]; var paint = rack.Paints[(h >> 4) % rack.Paints.Length];
        if (color == "Obsidian" && Wild(region)) figure = a < .55f ? "giant_m" : "giant_f";
        // Away from home they wear the plate of those they serve.
        else if (figure is "giant_m" or "giant_f" && a > .25f) figure = "giant_black";
        // The guard of the highest hall wears its own coat.
        if (region == Rules.Lore.Citadel && color == "Gray" && zone is not (Zone.Low or Zone.Works or Zone.Mine)) figure = "palace_guard";
        bool high = zone is Zone.High or Zone.Palace or Zone.Plaza or Zone.Park, low = zone is Zone.Low or Zone.Works or Zone.Mine or Zone.Fields; float worn = high ? 0 : low ? .35f + .6f * b : zone is Zone.Port ? .25f + .4f * b : .10f + .25f * b;
        if (high && region >= 0 && color is "Silver" or "Copper" or "Violet" or "Pink" or "Child" && a < .5f && fashions.TryGetValue(Rules.Lore.Regions[region].World, out var l)) paint = l[(h >> 7) % l.Length].Lerp(paint, .25f);
        if (figure is "gold_lady" or "gold_lord" && a < .3f) paint = new Color("d8b04c");
        // Every knight has a plate of his own making.
        if (figure.StartsWith("gold_knight")) return new(figure, Plate((int)(h >> 6)));
        if (low && color != "Gold") paint = paint.Lerp(Ash, zone == Zone.Low ? .16f + .28f * a : .15f * a); float k = .82f + .32f * b; return new(figure, new(paint.R * k, paint.G * k, paint.B * k, 1 - worn));
    }

    /// <summary>Old names, and names for a role.</summary>
    public static string Model(string figure) => figure switch { "soldier" => "trooper", "noble" => "gold_officer", "person_a" => "red_man", "person_b" => "brown_f", "person_c" => "orange_m", _ => figure };
    static bool Poled(string f) => f is "giant_m" or "giant_f" or "giant_helm" or "giant_black" or "palace_guard"; static bool Armed(string f) => f is "trooper" or "trooper_f" or "mine_guard";
    /// <summary>How a figure walks when nobody says otherwise.</summary>
    public static Stance Walk(string figure, Stance s) => s != Stance.Stands ? Poled(figure) && s == Stance.Marches ? Stance.Bears : s : Poled(figure) ? Stance.Bears : Armed(figure) ? Stance.Marches : Stance.Stands;
    /// <summary>How a figure stands when nobody says otherwise. The number tells those of one group apart.</summary>
    public static Stance Stay(string figure, Stance s, int number)
    {
        if (s == Stance.Cheers && (Poled(figure) || Armed(figure))) s = Stance.Stands; if (s != Stance.Stands) return s == Stance.Guards && Poled(figure) ? Stance.Bears : s; if (Poled(figure)) return Stance.Bears; if (Armed(figure)) return Stance.Guards; uint r = Mix(number * 31 + figure.Length) % 100;
        if (figure.StartsWith("copper") || figure.StartsWith("green")) return r < 35 ? Stance.Reads : r < 75 ? Stance.Talks : Stance.Stands; if (figure.StartsWith("gold_officer") || figure.StartsWith("gold_knight")) return r < 45 ? Stance.Waits : r < 80 ? Stance.Talks : Stance.Stands; if (figure.Contains("crate") || figure is "bench_seat" or "console") return Stance.Stands;
        return r < 52 ? Stance.Talks : r < 62 ? Stance.Waits : Stance.Stands;
    }

    /// <summary>Who goes along with a vehicle: to its side, up and ahead of its middle, in meters.</summary>
    public static IEnumerable<(float X, float Up, float Z, string Who, Stance Does)> Riders(string piece) => piece switch
    {
        "open_car" => [(-.42f, .42f, .02f, "Copper", Stance.Sits), (.42f, .42f, .02f, "Brown", Stance.Sits)], "hauler" => [(-.75f, 1.02f, 3.32f, "Orange", Stance.Waits), (.70f, 1.02f, 3.34f, "Red", Stance.Stands)],
        "patrol_craft" => [(0, 1.05f, 1.2f, "Gray", Stance.Guards)],
        "sail_barge" => [(1.0f, 2.25f, 8.5f, "Gold", Stance.Talks), (-.2f, 2.25f, 9.2f, "Silver", Stance.Talks), (-1.5f, 2.25f, 6.0f, "Pink", Stance.Stands), (0, 2.25f, -10.6f, "Orange", Stance.Steers)],
        "ferry" => [(1.8f, 2.65f, 12.5f, "Copper", Stance.Talks), (.9f, 2.65f, 12.9f, "Red", Stance.Talks), (-1.8f, 2.65f, 11.2f, "Brown", Stance.Stands), (-2.6f, 2.65f, 9.6f, "Orange", Stance.Waits), (0, 9.95f, 3.4f, "Orange", Stance.Steers)],
        _ => [],
    };
    /// <summary>Who works at a machine or a gun that stands in the city, seen from its middle: to its side, up, to its front, in meters at its common size. Turn 0 looks to the front, 1 to the back.</summary>
    public static (float X, float Up, float Z, float Turn, string Who, Stance Does, bool Desk)[] Crew(string piece) => piece switch
    {
        "headframe" => [(-6.5f, 0, 6.5f, .8f, "Red", Stance.Works, true), (6.6f, 0, 7.5f, 1.2f, "Orange", Stance.Works, false), (5.4f, 0, 8.6f, .2f, "Gray", Stance.Guards, false), (3.6f, 39, 4.4f, 0, "Orange", Stance.Waits, false), (-2, 0, 31, 1, "Orange", Stance.Works, true)],
        "drill_rig" => [(-3.5f, 0, 9.5f, 1, "Orange", Stance.Works, true), (3.8f, 0, 10, 1.1f, "Red", Stance.Works, false), (0, 18, 4.6f, 0, "Red", Stance.Waits, false), (-2, 18, 4.8f, .3f, "Red", Stance.Talks, false)],
        "refinery" => [(-8, .85f, 16, 1, "Orange", Stance.Works, true), (6, .85f, 16.2f, 1, "Green", Stance.Reads, false), (7.2f, .85f, 15.6f, .7f, "Red", Stance.Works, false)], "conveyor" => [(3.7f, 0, 8, .5f, "Red", Stance.Works, false), (-3.7f, 0, 2, -.5f, "Red", Stance.Works, false), (3.6f, 0, 17, .6f, "Orange", Stance.Works, true)],
        "helium_tank" => [(-8, 0, 13.6f, 1, "Orange", Stance.Works, true)], "gun_tower" => [(-5.8f, 14.65f, 4, 0, "Gray", Stance.Guards, false), (5.9f, 14.65f, 3.4f, 1, "Gray", Stance.Works, true)], "fort_tower" => [(-5.6f, 28.45f, 3.6f, 0, "Gray", Stance.Guards, false), (4.9f, 28.45f, -4.4f, 1, "Gray", Stance.Works, true)],
        "shield_generator" => [(-4, 0, 16, 1, "Green", Stance.Works, true), (5, 0, 16.4f, 1, "Blue", Stance.Reads, false), (6.4f, 0, 16, .8f, "Gray", Stance.Guards, false)], "workshop_a" or "workshop_b" or "workshop_c" => [], _ => [],
    };
}
