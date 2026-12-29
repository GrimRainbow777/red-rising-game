using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The form of the ground under a city.</summary>
public enum Site { Plain, Canyon, Cavern, Slope, Garden, Coast, Islands, Crater, Volcano, Cliff, Platforms, Ice, Moon, Deck }
/// <summary>What fills the low ground, the sea or the space below.</summary>
public enum Fluid { None, Sea, Lava, Ice }
/// <summary>What drifts through the air.</summary>
public enum Drift { None, Dust, Snow, Ash, Rain, Petals }
/// <summary>A planet or moon in the sky of the city. Size is its width in degrees, Az and El are where it stands, and Veil is how much the air hides of it by day.</summary>
public sealed record SkyBody(string Art, float Size, float Az, float El, float Veil = .35f, float Tilt = 0);

/// <summary>
/// The art direction of one city: ground, colors, air, light, sky and the first view. Everything else is built from it by CityPlan.
/// Directions are compass degrees: 0 looks north, which is -Z, and 90 looks east, which is +X.
/// </summary>
public sealed record CityLook
{
    public Site Site { get; init; } = Site.Plain;
    /// <summary>Radius of the built land, in meters, and how much taller than usual its buildings are.</summary>
    public float Size { get; init; } = 900; public float Tall { get; init; } = 1;
    /// <summary>1 for a city on spokes and rings, 0 for a city of straight streets.</summary>
    public bool Round { get; init; } = true;
    /// <summary>Shares of the radius that belong to the high town and the middle town. The rest is low town.</summary>
    public float High { get; init; } = .30f; public float Middle { get; init; } = .66f;

    public Color Soil { get; init; } = new("8a5a40"); public Color Rock { get; init; } = new("6d4433"); public Color Green { get; init; } = new("56683a"); public Color Paving { get; init; } = new("a89a8c"); public Color Street { get; init; } = new("57504e");
    /// <summary>How much of the open land is green, and how many trees stand in it.</summary>
    public float Lush { get; init; } = .4f;
    public Fluid Fluid { get; init; } public Color Water { get; init; } = new("1d5a6e");
    public Color[] HighWalls { get; init; } = [new("efe7d8"), new("e6d6bd"), new("f4efe6")];
    public Color[] MiddleWalls { get; init; } = [new("cdb79c"), new("bda58c"), new("d8c9b2")];
    public Color[] LowWalls { get; init; } = [new("9a7660"), new("846556"), new("a68a72")];
    public Color Trim { get; init; } = new("d3a550");
    /// <summary>Lamps and windows at night.</summary>
    public Color Lamp { get; init; } = new("ffb765");

    public Color Zenith { get; init; } = new("5b87b4"); public Color Horizon { get; init; } = new("d9bfa3"); public Color Sun { get; init; } = new("ffedd2"); public Color Dusk { get; init; } = new("ff8c4a");
    public Color NightSky { get; init; } = new("0a1226"); public Color NightGlow { get; init; } = new("2a2a3e");
    /// <summary>Strength of the sun, width of its disc in degrees, clouds from 0 to 1, stars that can be seen by day, and how far one can see, in meters.</summary>
    public float Light { get; init; } = 1; public float SunSize { get; init; } = .7f; public float Clouds { get; init; } = .4f; public float Stars { get; init; } public float Sight { get; init; } = 9000;
    /// <summary>Haze that lies in the low ground, and how high it reaches.</summary>
    public float Mist { get; init; } public float MistTop { get; init; } = 45;
    public Drift Drift { get; init; }
    /// <summary>How much snow lies on roofs and streets even when none falls, from 0 to 1.</summary>
    public float Frost { get; init; }
    /// <summary>How heavy things are, with 1 for Earth: rain and snow fall slowly on a small moon.</summary>
    public float Weight { get; init; } = 1;
    /// <summary>How much of the whole sky a low sun turns to bronze, and how many times slower than usual the evening passes.</summary>
    public float Bronze { get; init; } public float Evening { get; init; } = 1;
    /// <summary>Height of the waves at sea, in meters. 0 keeps the water flat.</summary>
    public float Swell { get; init; }
    public SkyBody[] Bodies { get; init; } = [];
    /// <summary>Under rock or in a windowless hall: lamps burn all day, and no sun is seen.</summary>
    public bool Under { get; init; }
    /// <summary>Glass vaults over the town.</summary>
    public bool Glass { get; init; }

    /// <summary>The first view: compass direction, degrees down, and distance. Hour is the time of day at arrival, SunAz the side on which the sun stands at noon. SunHigh is how high it climbs there; less than 0 is a place where it only moves along under the horizon.</summary>
    public float ViewAz { get; init; } public float ViewDown { get; init; } = 9.5f; public float ViewAway { get; init; } = 900; public float Hour { get; init; } = 9.2f; public float SunAz { get; init; } = 180; public float SunHigh { get; init; } = 58;

    public static CityLook Of(int region)
    {
        var mars = new CityLook { Drift = Drift.Dust, Weight = .75f };
        var luna = new CityLook
        {
            Soil = new("8d8f94"), Rock = new("6e7178"), Green = new("5f7f5a"), Paving = new("b9bcc4"), Street = new("4d525d"), Trim = new("d8b04e"), Tall = 1.5f, Lamp = new("ffd9a0"),
            HighWalls = [new("f3f1ec"), new("e4e6ec"), new("f7f3e6")], MiddleWalls = [new("b8c0cc"), new("a5adbb"), new("ccd0d6")], LowWalls = [new("6f7683"), new("5b616e"), new("7d7a80")],
            Zenith = new("24406e"), Horizon = new("9db4d2"), Sun = new("fff7ea"), Dusk = new("ffb27a"), NightSky = new("050812"), NightGlow = new("1c2338"), Stars = .25f, Clouds = .18f, Sight = 13000,
            Bodies = [new("earth", 13, 14, 9, .22f)], SunAz = 120, Weight = .32f, Bronze = 1, Evening = 6,
        };
        var earth = new CityLook
        {
            Soil = new("8a7a55"), Rock = new("7b7467"), Green = new("4d7438"), Paving = new("b3aca0"), Street = new("4b4c50"), Lush = .7f, Fluid = Fluid.Sea, Water = new("14506f"),
            HighWalls = [new("ece6da"), new("dfe6ea"), new("f2ede2")], MiddleWalls = [new("b9c4cb"), new("c9b9a0"), new("a9b3b8")], LowWalls = [new("a08d76"), new("8c8a86"), new("b19a80")],
            Zenith = new("2f6fc0"), Horizon = new("bcd6ea"), Sun = new("fff3da"), Dusk = new("ff9550"), NightSky = new("070d20"), NightGlow = new("23283f"), Clouds = .55f, Sight = 14000,
            Bodies = [new("luna", 4, 18, 11, .4f)],
        };
        var venus = new CityLook
        {
            Soil = new("e4d3ac"), Rock = new("c0a98a"), Green = new("4a7a45"), Paving = new("d2c6b2"), Street = new("7f776d"), Lush = .8f, Fluid = Fluid.Sea, Water = new("0f8f95"), Trim = new("e0b25a"), Lamp = new("ffc98a"),
            HighWalls = [new("fbf8f1"), new("f6efe2"), new("ffffff")], MiddleWalls = [new("f1ece0"), new("e9dcc8"), new("f4e3d6")], LowWalls = [new("dccbb2"), new("d5c0ae"), new("e6d8c4")],
            Zenith = new("4a93c4"), Horizon = new("fbe3bd"), Sun = new("fff0cf"), Dusk = new("ff9f5a"), NightSky = new("0d1530"), NightGlow = new("3a3350"), SunSize = 1.3f, Clouds = .6f, Sight = 12000, Light = 1.08f, Drift = Drift.Petals,
        };
        var mercury = new CityLook
        {
            Soil = new("8a7867"), Rock = new("6b5c50"), Green = new("6f7a4a"), Paving = new("b8a48c"), Street = new("52483f"), Lush = .12f, Trim = new("e0a040"), Lamp = new("ffc27a"),
            HighWalls = [new("e8d3a8"), new("d8b98a"), new("f0e4c8")], MiddleWalls = [new("b8946a"), new("a9845e"), new("c7a67c")], LowWalls = [new("7f6650"), new("6d5747"), new("8d7359")],
            Zenith = new("2a2430"), Horizon = new("c79a6a"), Sun = new("fff6e0"), Dusk = new("ff9a4a"), NightSky = new("07060a"), NightGlow = new("241c20"), Light = 1.35f, SunSize = 2.6f, Clouds = 0, Stars = .3f, Sight = 16000,
            Bodies = [new("venus", 1.2f, 22, 11, .1f)],
        };
        var rim = new CityLook
        {
            Soil = new("8c8579"), Rock = new("6a655e"), Paving = new("a3a7ad"), Street = new("474c55"), Lush = .15f, Light = .78f, SunSize = .35f, Sun = new("fff4e4"), Lamp = new("ffc071"),
            HighWalls = [new("dfe2e4"), new("cfd6da"), new("e9e4d8")], MiddleWalls = [new("a9b2b8"), new("98a1a8"), new("b7b4aa")], LowWalls = [new("6c7278"), new("5d6268"), new("7c776e")],
            Zenith = new("1a2a48"), Horizon = new("8fa6bd"), NightSky = new("04060e"), NightGlow = new("1b2233"), Clouds = .15f, Stars = .45f, Sight = 13000, SunAz = 230,
        };
        var jupiter = new SkyBody("jupiter", 30, 14, 9, .16f, .05f);
        return region switch
        {
            Lore.OlympusMons => mars with { Site = Site.Slope, Size = 1000, Soil = new("8a6a45"), High = .62f, Middle = .85f, Lush = .92f, Green = new("5f7a3e"), Zenith = new("3f6aa0"), Horizon = new("e6cdb0"), Clouds = .35f, Mist = 6, MistTop = 235, ViewAz = 330, Hour = 8.1f, SunAz = 210, Sight = 15000, Bodies = [new("phobos", 2.2f, 350, 12, .3f)] },
            Lore.Arcadia => mars with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("2a6474"), Size = 820, High = .16f, Middle = .45f, Lush = .95f, Green = new("6f8a3c"), Soil = new("94603f"), Horizon = new("e3cba6"), ViewAz = 20, Hour = 8.6f },
            Lore.Tharsis => mars with { Size = 760, High = .12f, Middle = .38f, Lush = .1f, Rock = new("5d352a"), Soil = new("7d4632"), Horizon = new("dba67c"), Zenith = new("7b7e92"), Round = false, ViewAz = 40, Hour = 16.2f, Sight = 13000 },
            Lore.Lykos => mars with
            {
                Site = Site.Cavern, Under = true, Size = 200, Light = 0, High = 0, Middle = .18f, Lush = 0, Soil = new("5e3b2f"), Rock = new("4b2e26"), Paving = new("7a5a4a"), Street = new("4a3530"), Lamp = new("ffa348"), Trim = new("a8683c"), Tall = .55f,
                HighWalls = [new("8a6a55")], MiddleWalls = [new("7a5a49"), new("6d5247")], LowWalls = [new("6e4c3e"), new("5b4038"), new("7d5a45")],
                Zenith = new("341c13"), Horizon = new("4e2b1d"), NightSky = new("0c0706"), NightGlow = new("2a1811"), Sight = 1900, ViewAz = 25, ViewDown = 15, ViewAway = 520, Clouds = 0, Drift = Drift.Dust,
            },
            Lore.Agea => mars with
            {
                Site = Site.Canyon, Size = 1250, Tall = 1.35f, High = .42f, Middle = .74f, Lush = .95f, Green = new("587c3a"), Soil = new("6d6344"), Rock = new("75503f"), Fluid = Fluid.Sea, Water = new("2a6f7c"), Horizon = new("b4c6d2"), Zenith = new("3a6cae"), NightGlow = new("1a2238"), NightSky = new("060b1c"), Clouds = .5f, ViewAz = 82, ViewDown = 8, ViewAway = 2050, Hour = 8.4f, SunAz = 285, Sight = 25000, Drift = Drift.Petals,
                HighWalls = [new("f3efe6"), new("e9e2d4"), new("f7f4ee")], MiddleWalls = [new("d8cdb9"), new("c7baa4"), new("dfd6c6")], Bodies = [new("phobos", 2, 90, 21, .35f)],
            },
            Lore.Chryse => mars with { Site = Site.Coast, Lush = .3f, Fluid = Fluid.Sea, Water = new("2b5f66"), Size = 950, High = .22f, Middle = .62f, Tall = 1.1f, ViewAz = 340, Hour = 9f, Bodies = [new("phobos", 2, 350, 11, .35f)] },
            Lore.Acidalia => mars with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("2c4a55"), Swell = 2.2f, Size = 900, High = .14f, Middle = .5f, Round = false, Soil = new("7a5c48"), Green = new("4c5f36"), Rock = new("5a4640"), Zenith = new("5d7688"), Horizon = new("b9bcb8"), Clouds = .8f, Lush = .45f, ViewAz = 315, Hour = 10.4f, SunAz = 190 },
            Lore.Argyre => mars with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("234a58"), Size = 880, High = .15f, Middle = .42f, Round = false, Lush = .2f, LowWalls = [new("8b8580"), new("77706b"), new("9b8e80")], MiddleWalls = [new("a9a097"), new("b7a892")], ViewAz = 200, Hour = 8.8f, SunAz = 120 },
            Lore.Syrtis => mars with { Size = 760, High = .1f, Middle = .34f, Lush = .02f, Soil = new("352d2d"), Rock = new("1f1c1e"), Paving = new("7e6c64"), Horizon = new("a9988c"), Zenith = new("4a5262"), Round = false, ViewAz = 70, Hour = 10.5f, Sight = 7500, Clouds = .6f },
            Lore.Hellas => mars with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("1a1214"), Size = 920, High = .1f, Middle = .4f, Lush = .05f, Soil = new("6b4334"), Horizon = new("c98a5c"), Zenith = new("5a4c52"), Dusk = new("ff6a2c"), Round = false, ViewAz = 10, Hour = 18.5f, Sight = 6000, Clouds = .8f, NightGlow = new("4a2618") },
            Lore.Elysium => mars with { Size = 950, High = .55f, Middle = .85f, Tall = 1.25f, Lush = .75f, Green = new("7d8a45"), Soil = new("a06a48"), HighWalls = [new("fbf8f2"), new("f3eee4"), new("ffffff")], MiddleWalls = [new("ebe3d6"), new("e0d3c0")], ViewAz = 60, Hour = 8.8f, SunAz = 292, Sight = 13000, Clouds = .5f },
            Lore.Utopia => mars with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("3a6266"), Size = 780, High = .1f, Middle = .36f, Lush = .3f, Green = new("7f8350"), Soil = new("8a6b52"), Horizon = new("dccfb8"), Zenith = new("7d97a4"), ViewAz = 140, Hour = 15.8f, SunAz = 220 },
            Lore.Attica => mars with
            {
                Size = 900, High = .30f, Middle = .60f, Round = false, Lush = .1f, Green = new("6a776c"), Soil = new("8b888a"), Rock = new("4a4852"), Paving = new("a5a6ac"), Street = new("4c4e55"), Frost = .5f, Drift = Drift.Snow, Trim = new("d8b25a"),
                HighWalls = [new("d5dde4"), new("c3ccd6"), new("e6e2d8")], MiddleWalls = [new("a9adb4"), new("979ca6"), new("b8b2a8")], LowWalls = [new("7f7c7c"), new("6c6a6e"), new("8d8378")],
                Zenith = new("3568a8"), Horizon = new("c6cfdc"), Sun = new("ffe4c8"), Dusk = new("ff7446"), Clouds = .3f, Mist = .3f, MistTop = 60, ViewAz = 200, Hour = 8.0f, SunAz = 160, Sight = 15000,
            },
            Lore.SouthernIce => mars with
            {
                Size = 900, High = 0, Middle = 0, Lush = 0, Fluid = Fluid.Sea, Water = new("0a141d"), Swell = 1.2f, Soil = new("b9c6d4"), Rock = new("26262e"), Paving = new("79828e"), Street = new("8a95a3"), Frost = .85f, Drift = Drift.Snow, Lamp = new("ff9440"),
                HighWalls = [new("8d7a68")], MiddleWalls = [new("7a6c60")], LowWalls = [new("7a6a5c"), new("665a54"), new("85735f")],
                Zenith = new("0b1630"), Horizon = new("2c3e60"), Dusk = new("d8452a"), NightSky = new("0a1530"), NightGlow = new("2b3c5e"), Clouds = .25f, Stars = 1, Mist = 1.1f, MistTop = 26, Bodies = [new("phobos", 2.6f, 318, 24, .05f)], ViewAz = 330, Hour = 10.6f, SunAz = 338, SunHigh = -5.4f, Sight = 13000,
            },
            Lore.Phobos => mars with
            {
                Site = Site.Deck, Size = 760, Lush = 0, Glass = true, Soil = new("6a5c52"), Rock = new("594d45"), Paving = new("9a948e"), Street = new("46444a"), Trim = new("d3a550"),
                MiddleWalls = [new("a8a09a"), new("958d88"), new("b8aea2")], LowWalls = [new("7c6a60"), new("6a5b54"), new("8c7668")], Zenith = new("05070d"), Horizon = new("161318"), NightSky = new("030408"), NightGlow = new("141016"), Dusk = new("ffd9b0"), Stars = 1, Clouds = 0, Sight = 60000, Drift = Drift.None,
                Bodies = [new("mars", 82, 17, 7, 0)], ViewAz = 6, ViewDown = 8, Hour = 9.6f, SunAz = 250,
            },

            Lore.Citadel => luna with
            {
                Site = Site.Garden, Size = 1100, Lush = .95f, Green = new("4a7440"), Soil = new("66704a"), Paving = new("e2ddd2"), Street = new("b9b09c"), Fluid = Fluid.Sea, Water = new("2a5d7c"), Zenith = new("35528c"), Horizon = new("d2c4b0"), Dusk = new("e89a4c"), Clouds = .3f, Sight = 26000, Drift = Drift.Petals,
                ViewAz = 5, ViewDown = 2, ViewAway = 2600, Hour = 17.2f, SunAz = 145, Bodies = [new("earth", 15, 24, 17, .1f)],
            },
            Lore.HighCity => luna with
            {
                Site = Site.Platforms, Size = 1150, Lush = .4f, Lamp = new("ffcf90"), Zenith = new("2c4c94"), Horizon = new("bca4a6"), Dusk = new("ff9560"), NightGlow = new("1f1b36"), Clouds = .25f, Sight = 10000,
                ViewAz = 14, ViewDown = 10, ViewAway = 1500, Hour = 17.4f, SunAz = 140, Bodies = [new("earth", 13, 33, 11, .15f)],
            },
            Lore.Serenity => luna with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("0a1a26"), Size = 900, Tall = 1.6f, High = .3f, Middle = .7f, Lush = .04f, ViewAz = 14, Hour = 18f, SunAz = 235, Zenith = new("243a62"), Horizon = new("90a6c4"), Sight = 7500, Clouds = .35f, Bodies = [new("earth", 19, 22, 16, .12f)] },
            Lore.Anguis => luna with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("10262a"), Size = 900, High = .1f, Middle = .4f, Lush = .03f, Soil = new("4c4a48"), Rock = new("45444a"), Paving = new("7d7a76"), LowWalls = [new("7a7468"), new("66625e"), new("8a7a66")], Zenith = new("39424c"), Horizon = new("8f959a"), ViewAz = 20, Hour = 18.7f, SunAz = 220, Sight = 4500, Clouds = .85f, Mist = .35f, MistTop = 60 },
            // Earth never rises over the far side.
            Lore.FarSide => luna with { Site = Site.Moon, Size = 860, Tall = 1.2f, High = .08f, Middle = .36f, Lush = .02f, Round = false, Zenith = new("05070c"), Horizon = new("262b36"), NightGlow = new("0c0e14"), Soil = new("8a8a8c"), Rock = new("5e6066"), Stars = 1, Clouds = 0, Bronze = 0, Bodies = [], ViewAz = 30, Hour = 8.2f, SunAz = 246, Sight = 16000 },
            Lore.Flaminius => luna with { Site = Site.Deck, Size = 620, Lush = 0, Glass = true, Zenith = new("020308"), Horizon = new("05070d"), NightSky = new("020308"), NightGlow = new("05070d"), Dusk = new("fff0dc"), Stars = 1, Sight = 90000, Clouds = 0, Bodies = [new("luna", 62, 18, -13, 0), new("earth", 12, 345, 10, 0)], ViewAz = 5, ViewDown = 11, ViewAway = 820, SunAz = 250 },

            Lore.Africa => earth with { Size = 950, High = .2f, Middle = .6f, Fluid = Fluid.None, Soil = new("a8743c"), Rock = new("94684a"), Green = new("a88c34"), Street = new("8f6a42"), Paving = new("b08a60"), Lush = .62f, Horizon = new("ecc98c"), Zenith = new("2f6cb8"), LowWalls = [new("c48458"), new("b87850"), new("d09a6c")], ViewAz = 25, Hour = 8.0f, SunAz = 196, Clouds = .3f, Sight = 17000 },
            Lore.Asia => earth with { Size = 1180, High = .36f, Middle = .7f, Water = new("8a6434"), Soil = new("6e5f48"), Horizon = new("d8b48c"), Zenith = new("6d86a6"), Lush = .25f, HighWalls = [new("d8d2cc"), new("b8c4cc"), new("c9b8a8")], MiddleWalls = [new("b9b4ac"), new("a49a90"), new("c0ab98")], LowWalls = [new("a08d7c"), new("8f8a86"), new("ad8f78")], ViewAz = 350, Hour = 18.0f, SunAz = 215, Clouds = .6f, Sight = 5200, Lamp = new("ffb060") },
            Lore.Americas => earth with { Size = 800, High = .14f, Middle = .5f, Fluid = Fluid.None, Round = false, Lush = .75f, Green = new("80782c"), Soil = new("80602e"), Street = new("8a6e46"), Paving = new("a08660"), Horizon = new("e8ca92"), Zenith = new("1f5cb0"), HighWalls = [new("efe8d6"), new("dcd2bc"), new("f4efe2")], ViewAz = 300, Hour = 16.4f, SunAz = 95, Clouds = .65f, Sight = 20000 },
            Lore.Pacifica => earth with { Size = 900, High = .1f, Middle = .3f, Lush = .95f, Green = new("5a7440"), Soil = new("7d745c"), Rock = new("5f5a52"), Water = new("2c4a4c"), Horizon = new("b4bec2"), Zenith = new("7d8c98"), Sun = new("e8ecec"), Light = .72f, HighWalls = [new("e4e0d6"), new("d8d4ca"), new("ece8de")], MiddleWalls = [new("b4b2ac"), new("a8a8a4"), new("c0bcb2")], LowWalls = [new("9aa0a0"), new("a89888"), new("8a8f92")], ViewAz = 330, Hour = 8.6f, SunAz = 200, Clouds = 1, Sight = 7000 },
            Lore.Europe => earth with { Size = 1000, High = .34f, Middle = .74f, Lush = .6f, Water = new("3c5a52"), Green = new("66743c"), Soil = new("8c8068"), Horizon = new("ecd8b8"), Zenith = new("5c88ba"), Paving = new("b8a88e"), HighWalls = [new("f0e2c4"), new("e6d2ae"), new("f4ecd8")], MiddleWalls = [new("d9bf94"), new("e2cda4"), new("cfae86")], LowWalls = [new("b09a78"), new("a39480"), new("c0a888")], ViewAz = 35, Hour = 16.8f, SunAz = 235, Clouds = .4f, Sight = 12000 },

            Lore.Ishtar => venus with { Size = 920, High = .8f, Middle = .95f, Lush = .95f, Green = new("3c6a40"), Soil = new("6e6c54"), Rock = new("625c5e"), Water = new("1f7f90"), Zenith = new("3a78b8"), Horizon = new("dfe4ea"), HighWalls = [new("fbf8f1"), new("f4f1ec"), new("ffffff")], ViewAz = 340, Hour = 8.6f, SunAz = 300, Clouds = .5f, Sight = 16000 },
            Lore.Aphrodite => venus with { Size = 1000, High = .4f, Middle = .85f, Lush = .9f, Green = new("41803c"), Soil = new("dccba4"), Rock = new("cdb898"), Water = new("0a9aa0"), Zenith = new("2f8fd0"), Horizon = new("d8eef0"), Street = new("c9b89a"), ViewAz = 25, Hour = 10.4f, SunAz = 230, Clouds = .4f, Sight = 16000 },
            Lore.Lada => venus with { Size = 820, High = .08f, Middle = .5f, Lush = .35f, Green = new("5f7a4a"), Soil = new("cbb488"), Rock = new("8a6a5c"), Water = new("0e6a68"), Street = new("7a6a58"), Paving = new("a8987c"), LowWalls = [new("a88c74"), new("94806c"), new("b89a80")], Zenith = new("4a6a8c"), Horizon = new("f0b684"), ViewAz = 310, Hour = 16.9f, SunAz = 160, Clouds = .85f, Sight = 9000 },
            Lore.VenusYards => venus with
            {
                Site = Site.Deck, Size = 700, Lush = 0, Glass = true, Paving = new("cfc9be"), Street = new("7a7772"), Zenith = new("020308"), Horizon = new("06070c"), NightSky = new("020308"), NightGlow = new("06070c"), Dusk = new("fff0dc"), Stars = 1, Clouds = 0, Sight = 90000, Drift = Drift.None,
                Bodies = [new("venus", 74, 350, -16, 0)], ViewAz = 0, ViewDown = 11, ViewAway = 900, SunAz = 205,
            },

            Lore.Caloris => mercury with { Size = 860, Tall = 1.5f, High = .5f, Middle = .85f, Lush = .55f, Green = new("6f8a44"), Soil = new("a08464"), HighWalls = [new("f0dfb8"), new("ecd9ae"), new("dce6e8")], MiddleWalls = [new("e0c89a"), new("d4b888"), new("ecdcb8")], ViewAz = 300, Hour = 8.6f, SunAz = 330, Zenith = new("2c2636"), Horizon = new("d8a870") },
            Lore.Borealis => mercury with { Size = 760, High = .14f, Middle = .5f, Lush = 0, Soil = new("9a8a7c"), Rock = new("71655c"), Street = new("5a5048"), Paving = new("8a7c70"), MiddleWalls = [new("b8a894"), new("a8988a"), new("c4b6a4")], LowWalls = [new("8f8276"), new("80746a"), new("9c8e80")], Horizon = new("8f7460"), Zenith = new("0c0b14"), ViewAz = 80, Hour = 9, SunAz = 158, SunHigh = 15, SunSize = 3.4f, Stars = .8f },
            Lore.Discovery => mercury with { Site = Site.Cliff, Size = 820, High = .1f, Middle = .42f, Lush = 0, Rock = new("684636"), Paving = new("7c6652"), Soil = new("5a4c40"), LowWalls = [new("a87c5c"), new("946c54"), new("b08c6c")], ViewAz = 60, Hour = 15.2f, SunAz = 97, Horizon = new("d09a68") },

            Lore.Hildas => rim with { Site = Site.Deck, Size = 620, Lush = 0, Glass = true, Light = .95f, SunSize = .24f, Rock = new("5a5550"), Zenith = new("020308"), Horizon = new("05070d"), NightSky = new("020308"), NightGlow = new("05070d"), Dusk = new("fff0dc"), Stars = 1, Clouds = 0, Sight = 90000, Bodies = [new("jupiter", 1.1f, 21, 7, 0, .05f)], ViewAz = 0, ViewDown = 12, ViewAway = 1200, SunAz = 215 },
            Lore.Ceres => rim with { Site = Site.Moon, Size = 860, Lush = .28f, Green = new("f0efea"), Soil = new("454547"), Rock = new("98b5c6"), Paving = new("8e9298"), Street = new("4a4d54"), HighWalls = [new("e6eaec"), new("d4dadd")], Zenith = new("04060c"), Horizon = new("10131a"), NightSky = new("020308"), NightGlow = new("0c0f16"), Stars = 1, Clouds = 0, Sight = 60000, SunSize = .3f, Light = .9f, Weight = .1f, Bodies = [new("jupiter", .9f, 16, 14, 0, .05f)], ViewAz = 0, Hour = 8.6f, SunAz = 235, Lamp = new("ffd2a0") },

            Lore.Dockyards => rim with { Site = Site.Deck, Size = 720, Lush = 0, Glass = true, Zenith = new("020308"), Horizon = new("05070d"), NightSky = new("020308"), NightGlow = new("05070d"), Dusk = new("fff0dc"), Stars = 1, Clouds = 0, Sight = 90000, Bodies = [new("jupiter", 28, 338, 9, 0, .05f), new("ganymede", 70, 24, -21, 0)], ViewAz = 0, ViewDown = 10, ViewAway = 900, SunAz = 205 },
            Lore.Ganymede => rim with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("125a6c"), Size = 900, Tall = 1.1f, Lush = 1, Green = new("2f7a58"), Soil = new("5f6650"), HighWalls = [new("d2ece6"), new("bfe0dc"), new("e6f2ee")], MiddleWalls = [new("a6c8c4"), new("b9d2c8"), new("8fb8b4")], LowWalls = [new("7f9a90"), new("8aa39a")], Trim = new("b9c6cc"), Zenith = new("1d4468"), Horizon = new("9cc3cc"), Bodies = [new("jupiter", 34, 24, 12, .16f, .05f)], ViewAz = 4, Hour = 9.4f, Lamp = new("9fe6ff"), Weight = .3f },
            Lore.Io => rim with { Size = 700, Lush = 0, Soil = new("c79f38"), Rock = new("7a5a3a"), Green = new("5f8f45"), Paving = new("cfc3a6"), Street = new("a88f58"), HighWalls = [new("f6f2e8"), new("efe8da")], MiddleWalls = [new("ece5d6"), new("e2d9c6")], LowWalls = [new("d8cdb8"), new("cdbf9f")], Trim = new("d08a3a"), Zenith = new("2f4c68"), Horizon = new("8fa9b8"), Light = .95f, Bodies = [new("jupiter", 64, 16, 21, .10f, .05f)], ViewAz = 2, Hour = 9.6f, SunAz = 300, Clouds = .05f, Stars = .25f, Sight = 17000, Weight = .3f },
            Lore.Europa => rim with { Site = Site.Platforms, Fluid = Fluid.Sea, Water = new("0a141c"), Swell = 10, Size = 760, Lush = 0, Rock = new("5f625f"), Soil = new("4c4f4e"), Zenith = new("26323e"), Horizon = new("75858f"), Clouds = .8f, Bodies = [new("jupiter", 30, 24, 17, .3f, .05f)], ViewAz = 6, Hour = 9.4f, Sight = 6500, Trim = new("c98a3c"), Weight = .4f },
            Lore.Callisto => rim with { Size = 780, Lush = 0, Soil = new("5d554c"), Rock = new("494239"), Street = new("6a6258"), Paving = new("7d766b"), Zenith = new("10141f"), Horizon = new("5b5c62"), Stars = .8f, Bodies = [new("jupiter", 15, 14, 12, .1f, .05f)], ViewAz = 0, Hour = 8.2f, LowWalls = [new("5f5a54"), new("504c48")], MiddleWalls = [new("8e887e"), new("7d766c")], Weight = .3f },

            Lore.Titan => rim with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("140c06"), Size = 950, High = .34f, Middle = .72f, Lush = 0, Green = new("6e6a34"), Soil = new("9a6a34"), Rock = new("70491f"), Paving = new("a88256"), Street = new("55402c"), HighWalls = [new("e0b878"), new("c99e62")], MiddleWalls = [new("a87c4c"), new("956c42")], LowWalls = [new("7a5836"), new("66492f")], Trim = new("e2a83e"), Zenith = new("b8701e"), Horizon = new("e8a548"), Sun = new("ffc070"), Dusk = new("ff8a2a"), NightSky = new("2a1606"), NightGlow = new("5a3410"), Light = .5f, SunSize = .1f, Stars = 0, Clouds = .5f, Sight = 2900, Weight = .25f, Bodies = [new("saturn", 15, 16, 10, .72f, .3f)], ViewAz = 6, Hour = 9 },
            Lore.Iapetus => rim with { Size = 720, High = .22f, Middle = .55f, Round = false, Weight = .2f, Lush = 0, Soil = new("dcd8d0"), Rock = new("28231f"), Paving = new("8f8b86"), HighWalls = [new("f0ece4"), new("2c2a2a")], MiddleWalls = [new("d8d4cc"), new("3a3736")], LowWalls = [new("9a958e"), new("45413e")], Zenith = new("04060c"), Horizon = new("2c2c32"), Stars = 1, Clouds = 0, Bodies = [new("saturn", 9, 10, 10, .04f, .42f)], ViewAz = 2, Hour = 8.8f, Sight = 40000 },
            _ => rim with { Site = Site.Ice, Fluid = Fluid.Ice, Water = new("9fd6ea"), Size = 760, Tall = .9f, Weight = .15f, Lush = 0, Soil = new("e6f1f6"), Rock = new("b4d3e2"), Paving = new("a9bfcb"), Street = new("5b7283"), HighWalls = [new("f2f9fc"), new("d9ebf2")], MiddleWalls = [new("b7ced9"), new("a5bfcc")], LowWalls = [new("7e97a5"), new("6d8594")], Zenith = new("060d1c"), Horizon = new("7fa6bd"), Stars = .9f, Bodies = [new("saturn", 21, 12, 11, .06f, .22f)], ViewAz = 4, Hour = 9, Drift = Drift.Snow, Sight = 12000, Lamp = new("ffd9a0") },
        };
    }
}
