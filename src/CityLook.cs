using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The form of the ground under a city.</summary>
public enum Site { Plain, Canyon, Cavern, Slope, Layers, Garden, Coast, Islands, Crater, Volcano, Cliff, Platforms, Ice, Moon, Deck }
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
    public SkyBody[] Bodies { get; init; } = [];
    /// <summary>Under rock or in a windowless hall: lamps burn all day, and no sun is seen.</summary>
    public bool Under { get; init; }
    /// <summary>Glass vaults over the town.</summary>
    public bool Glass { get; init; }

    /// <summary>The first view: compass direction, degrees down, and distance. Hour is the time of day at arrival, SunAz the side on which the sun stands at noon.</summary>
    public float ViewAz { get; init; } public float ViewDown { get; init; } = 9.5f; public float ViewAway { get; init; } = 900; public float Hour { get; init; } = 9.2f; public float SunAz { get; init; } = 180; public float SunHigh { get; init; } = 58;

    public static CityLook Of(int region)
    {
        var mars = new CityLook { Drift = Drift.Dust };
        var luna = new CityLook
        {
            Soil = new("8d8f94"), Rock = new("6e7178"), Green = new("5f7f5a"), Paving = new("b9bcc4"), Street = new("4d525d"), Trim = new("d8b04e"), Tall = 1.5f, Lamp = new("ffd9a0"),
            HighWalls = [new("f3f1ec"), new("e4e6ec"), new("f7f3e6")], MiddleWalls = [new("b8c0cc"), new("a5adbb"), new("ccd0d6")], LowWalls = [new("6f7683"), new("5b616e"), new("7d7a80")],
            Zenith = new("24406e"), Horizon = new("9db4d2"), Sun = new("fff7ea"), Dusk = new("ffb27a"), NightSky = new("050812"), NightGlow = new("1c2338"), Stars = .25f, Clouds = .18f, Sight = 13000,
            Bodies = [new("earth", 13, 14, 9, .22f)], SunAz = 120,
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
            0 => mars with { Site = Site.Slope, Size = 1000, Soil = new("8a6a45"), High = .62f, Middle = .85f, Lush = .92f, Green = new("5f7a3e"), Zenith = new("3f6aa0"), Horizon = new("e6cdb0"), Clouds = .75f, ViewAz = 330, ViewDown = 11, ViewAway = 1050, Hour = 8.1f, SunAz = 210, Sight = 15000, Bodies = [new("phobos", 2.2f, 350, 12, .3f)] },
            1 => mars with { Size = 820, High = .16f, Middle = .45f, Lush = .95f, Green = new("6f8a3c"), Soil = new("94603f"), Horizon = new("e3cba6"), ViewAz = 20, Hour = 8.6f },
            2 => mars with { Site = Site.Crater, Size = 760, High = .12f, Middle = .38f, Lush = .1f, Rock = new("5d352a"), Soil = new("7d4632"), Horizon = new("dba67c"), Zenith = new("7b7e92"), Round = false, ViewAz = 40, Hour = 16.6f, Sight = 7000 },
            3 => mars with
            {
                Site = Site.Cavern, Under = true, Size = 200, Light = 0, High = 0, Middle = .18f, Lush = 0, Soil = new("5e3b2f"), Rock = new("4b2e26"), Paving = new("7a5a4a"), Street = new("4a3530"), Lamp = new("ffa348"), Trim = new("a8683c"), Tall = .55f,
                HighWalls = [new("8a6a55")], MiddleWalls = [new("7a5a49"), new("6d5247")], LowWalls = [new("6e4c3e"), new("5b4038"), new("7d5a45")],
                Zenith = new("341c13"), Horizon = new("4e2b1d"), NightSky = new("0c0706"), NightGlow = new("2a1811"), Sight = 1900, ViewAz = 25, ViewDown = 15, ViewAway = 520, Clouds = 0, Drift = Drift.Dust,
            },
            4 => mars with
            {
                Site = Site.Canyon, Size = 1250, Tall = 1.35f, High = .42f, Middle = .74f, Lush = .95f, Green = new("587c3a"), Soil = new("6d6344"), Rock = new("75503f"), Fluid = Fluid.Sea, Water = new("2a6f7c"), Horizon = new("b4c6d2"), Zenith = new("3a6cae"), NightGlow = new("1a2238"), NightSky = new("060b1c"), Clouds = .5f, ViewAz = 82, ViewDown = 8, ViewAway = 2050, Hour = 8.4f, SunAz = 285, Sight = 25000, Drift = Drift.Petals,
                HighWalls = [new("f3efe6"), new("e9e2d4"), new("f7f4ee")], MiddleWalls = [new("d8cdb9"), new("c7baa4"), new("dfd6c6")], Bodies = [new("phobos", 2, 90, 21, .35f)],
            },
            5 => mars with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("2b5f66"), Size = 950, High = .22f, Middle = .62f, Tall = 1.1f, ViewAz = 340, Hour = 9f, Bodies = [new("phobos", 2, 350, 11, .35f)] },
            6 => mars with { Size = 900, High = .14f, Middle = .5f, Round = false, Soil = new("85604c"), Zenith = new("6b86a4"), Horizon = new("d3c0ab"), Lush = .3f, ViewAz = 315, Hour = 16.9f, SunAz = 190 },
            7 => mars with { Site = Site.Crater, Size = 880, High = .15f, Middle = .42f, Round = false, Lush = .2f, LowWalls = [new("8b8580"), new("77706b"), new("9b8e80")], MiddleWalls = [new("a9a097"), new("b7a892")], ViewAz = 200, Hour = 8.8f, SunAz = 120 },
            8 => mars with { Size = 760, High = .1f, Middle = .34f, Lush = .08f, Soil = new("553c36"), Rock = new("41302d"), Paving = new("7e6c64"), Horizon = new("b98d74"), Zenith = new("5c6478"), Round = false, ViewAz = 70, Hour = 17.4f, Sight = 6500, Clouds = .6f },
            9 => mars with { Site = Site.Crater, Size = 920, High = .1f, Middle = .4f, Lush = .05f, Soil = new("6b4334"), Horizon = new("c98a5c"), Zenith = new("5a4c52"), Dusk = new("ff6a2c"), Round = false, ViewAz = 10, Hour = 18.5f, Sight = 6000, Clouds = .8f, NightGlow = new("4a2618") },
            10 => mars with { Site = Site.Slope, Size = 950, High = .55f, Middle = .85f, Tall = 1.25f, Lush = .8f, HighWalls = [new("fbf8f2"), new("f3eee4"), new("ffffff")], MiddleWalls = [new("ebe3d6"), new("e0d3c0")], ViewAz = 60, Hour = 7.6f, SunAz = 140, Sight = 13000, Clouds = .5f },
            11 => mars with { Size = 780, High = .1f, Middle = .36f, Lush = .35f, Green = new("7a7a42"), Horizon = new("dfc09c"), ViewAz = 140, Hour = 15.8f, SunAz = 220 },
            12 => mars with
            {
                Site = Site.Moon, Size = 760, Tall = 1.9f, High = .4f, Middle = .72f, Lush = .03f, Glass = true, Soil = new("6a5c52"), Rock = new("594d45"), Paving = new("9a948e"), Street = new("46444a"), Trim = new("d3a550"),
                MiddleWalls = [new("a8a09a"), new("958d88"), new("b8aea2")], LowWalls = [new("7c6a60"), new("6a5b54"), new("8c7668")], Zenith = new("05070d"), Horizon = new("161318"), NightSky = new("030408"), NightGlow = new("141016"), Dusk = new("ffd9b0"), Stars = 1, Clouds = 0, Sight = 60000, Drift = Drift.None,
                Bodies = [new("mars", 44, 22, 9, 0)], ViewAz = 6, ViewDown = 8, Hour = 9.6f, SunAz = 250,
            },

            13 => luna with
            {
                Site = Site.Garden, Size = 1100, Lush = .95f, Green = new("4a7440"), Soil = new("66704a"), Paving = new("e2ddd2"), Street = new("b9b09c"), Fluid = Fluid.Sea, Water = new("2a5d7c"), Zenith = new("35528c"), Horizon = new("d2c4b0"), Dusk = new("e89a4c"), Clouds = .3f, Sight = 26000, Drift = Drift.Petals,
                ViewAz = 5, ViewDown = 2, ViewAway = 2600, Hour = 17.2f, SunAz = 145, Bodies = [new("earth", 15, 24, 17, .1f)],
            },
            14 => luna with
            {
                Site = Site.Platforms, Size = 1150, Lush = .4f, Lamp = new("ffcf90"), Zenith = new("2c4c94"), Horizon = new("a9b2cc"), Dusk = new("ff9560"), NightGlow = new("1f1b36"), Clouds = .25f, Sight = 10000,
                ViewAz = 14, ViewDown = 10, ViewAway = 1500, Hour = 16.6f, SunAz = 140, Bodies = [new("earth", 13, 33, 11, .15f)],
            },
            15 => luna with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("2f6f8f"), Size = 850, Tall = .8f, High = .7f, Middle = .9f, Lush = .95f, Green = new("5b8a4a"), ViewAz = 348, Hour = 8, SunAz = 140, Zenith = new("2d5590"), Horizon = new("bcd0e4"), Drift = Drift.Petals },
            16 => luna with { Size = 900, Tall = 1.3f, High = .1f, Middle = .4f, Lush = .03f, Round = false, Zenith = new("333c50"), Horizon = new("8d8c92"), ViewAz = 20, Hour = 16.8f, SunAz = 220, Sight = 6000, Clouds = .5f },
            // Earth never rises over the far side.
            17 => luna with { Site = Site.Crater, Size = 860, Tall = 1.2f, High = .08f, Middle = .36f, Lush = .02f, Round = false, Zenith = new("0d1424"), Horizon = new("4d566a"), Stars = .8f, Bodies = [], ViewAz = 30, Hour = 18.2f, SunAz = 200, Sight = 8000 },
            18 => luna with { Site = Site.Deck, Size = 620, Tall = 1.1f, High = .36f, Middle = .7f, Lush = .12f, Glass = true, Zenith = new("020308"), Horizon = new("05070d"), NightSky = new("020308"), NightGlow = new("05070d"), Dusk = new("fff0dc"), Stars = 1, Sight = 90000, Clouds = 0, Bodies = [new("luna", 62, 18, -13, 0), new("earth", 12, 345, 10, 0)], ViewAz = 5, ViewDown = 11, ViewAway = 820, SunAz = 250 },

            19 => earth with { Size = 950, Tall = 1.1f, High = .2f, Middle = .6f, Fluid = Fluid.None, Soil = new("b48552"), Green = new("7d8a42"), Lush = .5f, Horizon = new("f0dcb8"), ViewAz = 25, Hour = 8.2f, SunAz = 140, Clouds = .4f },
            20 => earth with { Site = Site.Coast, Size = 1250, Tall = 2f, High = .36f, Middle = .7f, Round = false, Horizon = new("cfcdc9"), Zenith = new("4d7bb4"), Lush = .4f, ViewAz = 350, ViewAway = 1250, Hour = 17.3f, SunAz = 215, Sight = 8000 },
            21 => earth with { Size = 800, High = .14f, Middle = .5f, Fluid = Fluid.None, Round = false, Lush = 1, Green = new("8f9a3c"), Soil = new("8f7040"), ViewAz = 300, Hour = 17, SunAz = 225, Clouds = .7f },
            22 => earth with { Site = Site.Islands, Size = 950, High = .25f, Middle = .65f, Lush = .8f, Green = new("3f7c44"), Soil = new("d9c69c"), Water = new("0f6c86"), ViewAz = 330, ViewDown = 15, ViewAway = 1350, Hour = 9, Clouds = .65f, Sight = 16000 },
            23 => earth with { Site = Site.Coast, Size = 1000, Tall = .85f, High = .34f, Middle = .74f, Lush = .65f, Water = new("35606a"), Horizon = new("d2dbe0"), Zenith = new("5c86b8"), HighWalls = [new("e6dcc6"), new("d9ccb2"), new("efe8d8")], MiddleWalls = [new("cbb797"), new("d6c6a8"), new("bda88c")], ViewAz = 35, Hour = 8, SunAz = 130 },

            24 => venus with { Site = Site.Slope, Size = 920, High = .7f, Middle = .92f, Lush = .85f, ViewAz = 340, Hour = 8.3f, SunAz = 200, Sight = 15000 },
            25 => venus with { Site = Site.Islands, Size = 1050, High = .4f, Middle = .85f, ViewAz = 25, ViewDown = 15, ViewAway = 1500, Hour = 9.5f, SunAz = 130 },
            26 => venus with { Site = Site.Islands, Size = 820, High = .08f, Middle = .5f, Lush = .55f, Water = new("148c86"), ViewAz = 310, ViewDown = 13, ViewAway = 1150, Hour = 16.8f, SunAz = 240 },
            27 => venus with
            {
                Site = Site.Deck, Size = 700, Tall = .9f, High = .16f, Middle = .5f, Lush = .1f, Glass = true, Paving = new("cfc9be"), Street = new("7a7772"), Zenith = new("020308"), Horizon = new("06070c"), NightSky = new("020308"), NightGlow = new("06070c"), Dusk = new("fff0dc"), Stars = 1, Clouds = 0, Sight = 90000, Drift = Drift.None,
                Bodies = [new("venus", 74, 350, -16, 0)], ViewAz = 0, ViewDown = 11, ViewAway = 900, SunAz = 205,
            },

            28 => mercury with { Site = Site.Crater, Size = 860, Tall = 1.5f, High = .45f, Middle = .8f, Lush = .35f, Glass = true, HighWalls = [new("dce6e8"), new("ecd9ae"), new("cfe0e0")], ViewAz = 300, Hour = 7.8f, SunAz = 160 },
            29 => mercury with { Size = 760, High = .14f, Middle = .5f, Round = false, Horizon = new("b58d68"), Zenith = new("1d1a28"), ViewAz = 80, Hour = 6.9f, SunAz = 160, SunHigh = 22, Stars = .5f },
            30 => mercury with { Site = Site.Cliff, Size = 820, High = .1f, Middle = .42f, Round = false, Rock = new("7d5b45"), ViewAz = 60, Hour = 16.4f, SunAz = 250 },

            31 => rim with { Site = Site.Deck, Size = 720, Tall = 1.1f, High = .16f, Middle = .5f, Glass = true, Zenith = new("020308"), Horizon = new("05070d"), NightSky = new("020308"), NightGlow = new("05070d"), Dusk = new("fff0dc"), Stars = 1, Clouds = 0, Sight = 90000, Bodies = [new("jupiter", 28, 338, 9, 0, .05f), new("ganymede", 70, 24, -21, 0)], ViewAz = 0, ViewDown = 10, ViewAway = 900, SunAz = 205 },
            32 => rim with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("155f78"), Size = 1000, Tall = 1.35f, High = .34f, Middle = .72f, Lush = .95f, Green = new("2f7350"), Soil = new("6f6d58"), HighWalls = [new("e6f0ee"), new("cfe2e2"), new("f2f0e8")], MiddleWalls = [new("a6c0c4"), new("b9ccc8"), new("93adb4")], Trim = new("b9c6cc"), Zenith = new("1d4468"), Horizon = new("9cc3cc"), Bodies = [jupiter], ViewAz = 4, Hour = 9.4f, Lamp = new("9fe6ff") },
            33 => rim with { Site = Site.Volcano, Glass = true, Fluid = Fluid.Lava, Water = new("ff5a14"), Size = 700, Tall = .8f, High = .25f, Middle = .55f, Lush = 0, Soil = new("c4a748"), Rock = new("2f2a28"), Paving = new("5d5650"), Street = new("2e2b2b"), HighWalls = [new("4b4644"), new("5b534c")], MiddleWalls = [new("3f3b3a"), new("4d4742")], LowWalls = [new("35312f"), new("453d36")], Trim = new("d08a3a"), Zenith = new("2c2a2a"), Horizon = new("a58c4a"), Bodies = [new("jupiter", 40, 16, 12, .14f, .05f)], ViewAz = 2, Hour = 16.8f, Drift = Drift.Ash, Sight = 9000 },
            34 => rim with { Site = Site.Platforms, Fluid = Fluid.Sea, Water = new("17344a"), Size = 760, High = .24f, Middle = .6f, Lush = .1f, Zenith = new("2a3a4c"), Horizon = new("8296a4"), Clouds = .95f, Bodies = [new("jupiter", 26, 16, 10, .4f, .05f)], ViewAz = 6, Hour = 9.4f, Drift = Drift.Rain, Sight = 5000, Trim = new("c98a3c") },
            35 => rim with { Site = Site.Crater, Size = 820, Tall = .85f, High = .14f, Middle = .4f, Lush = .02f, Soil = new("5d554c"), Rock = new("494239"), Zenith = new("10141f"), Horizon = new("5b5c62"), Stars = .8f, Bodies = [new("jupiter", 15, 12, 10, .1f, .05f)], ViewAz = 0, Hour = 8.6f, LowWalls = [new("5f5a54"), new("504c48")], MiddleWalls = [new("86807a"), new("787069")] },

            36 => rim with { Site = Site.Coast, Fluid = Fluid.Sea, Water = new("3a2210"), Size = 950, Tall = 1.2f, High = .3f, Middle = .7f, Lush = .1f, Green = new("6e6a34"), Soil = new("9a6a34"), Rock = new("70491f"), Paving = new("a88256"), Street = new("55402c"), HighWalls = [new("e0b878"), new("c99e62")], MiddleWalls = [new("a87c4c"), new("956c42")], LowWalls = [new("7a5836"), new("66492f")], Trim = new("e2a83e"), Zenith = new("b8701e"), Horizon = new("e8a548"), Sun = new("ffc070"), Dusk = new("ff8a2a"), NightSky = new("2a1606"), NightGlow = new("5a3410"), Light = .5f, SunSize = .1f, Stars = 0, Clouds = .5f, Sight = 2600, Bodies = [new("saturn", 15, 16, 10, .72f, .3f)], ViewAz = 6, Hour = 9 },
            37 => rim with { Size = 720, High = .12f, Middle = .4f, Lush = 0, Soil = new("dcd8d0"), Rock = new("28231f"), Paving = new("8f8b86"), HighWalls = [new("f0ece4"), new("2c2a2a")], MiddleWalls = [new("d8d4cc"), new("3a3736")], LowWalls = [new("9a958e"), new("45413e")], Zenith = new("04060c"), Horizon = new("2c2c32"), Stars = 1, Clouds = 0, Bodies = [new("saturn", 9, 10, 10, .04f, .42f)], ViewAz = 2, Hour = 8.8f, Sight = 40000 },
            _ => rim with { Site = Site.Ice, Fluid = Fluid.Ice, Water = new("9fd6ea"), Size = 700, Tall = .9f, High = .2f, Middle = .6f, Lush = 0, Soil = new("e6f1f6"), Rock = new("b4d3e2"), Paving = new("a9bfcb"), Street = new("5b7283"), HighWalls = [new("f2f9fc"), new("d9ebf2")], MiddleWalls = [new("b7ced9"), new("a5bfcc")], LowWalls = [new("7e97a5"), new("6d8594")], Zenith = new("060d1c"), Horizon = new("7fa6bd"), Stars = .9f, Bodies = [new("saturn", 21, 12, 11, .06f, .22f)], ViewAz = 4, Hour = 9, Drift = Drift.Snow, Sight = 12000, Lamp = new("ffd9a0") },
        };
    }
}
