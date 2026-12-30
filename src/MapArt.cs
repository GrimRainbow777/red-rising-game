using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>How one planet or moon is drawn.</summary>
/// <param name="Haze">Strength of the air over the disc. Halo is the glow around it.</param>
/// <param name="FlatLon">Longitude in the middle of the flat map, chosen so that no province is cut in two.</param>
public sealed record BodyLook(string Art, Color Air, float Haze, float Halo, float Clouds = 0, float Relief = 1, float Gas = 0, float Roll = 0, float FlatLon = 0)
{
    /// <summary>What light goes through on its way straight down: how much of the red, green and blue the gas scatters, how much its dust does, and how high the air reaches, in radii. It is a few times higher than in truth, or nobody would see it.</summary>
    public Vector3 Fine { get; init; } public Vector3 Dust { get; init; } public float High { get; init; } = .008f;
    /// <summary>The close-up picture of bare ground, how strongly it shows, and how much frozen ground shines.</summary>
    public string Coat { get; init; } = "rock"; public float Coarse { get; init; } = 1; public float Ice { get; init; }
    /// <summary>Longitude of the picture that lies at 0 degrees. It brings the Great Red Spot into view.</summary>
    public float Face { get; init; }
    /// <summary>How much of the city lights can be seen at noon, how many satellites and ships circle the world, and the shields over its great cities: latitude, longitude and radius in degrees.</summary>
    public float Lamps { get; init; } = .10f; public int Swarm { get; init; } public (float Lat, float Lon, float Size)[] Domes { get; init; } = [];
}

/// <summary>Pictures for the map. They load in the background, and everything here can cope with a picture that is not there yet, or not there at all.</summary>
public static class MapArt
{
    public static readonly BodyLook Uranus = new("uranus", new("9fe6ee"), .8f, .5f, Gas: .4f, Roll: 1.4f) { Fine = new(.05f, .12f, .14f), Dust = new(.05f, .07f, .07f) }, Neptune = new("neptune", new("5c8dff"), .9f, .6f, Gas: .7f, Roll: -.4f) { Fine = new(.04f, .09f, .22f), Dust = new(.03f, .04f, .06f) };
    /// <summary>The one round body of the Belt. It stands for its world wherever a single picture is needed.</summary>
    static readonly BodyLook Ceres = new("ceres", new("a9b2c0"), .08f, 0, Relief: 1.35f);
    static readonly BodyLook[] worlds =
    [
        new("mars", new("ff9a68"), .55f, 1, .42f, 1f, FlatLon: 0) { Fine = new(.017f, .036f, .078f), Dust = new(.052f, .042f, .034f), High = .0078f, Swarm = 170, Domes = [(0, -19, 3.0f), (20, -131, 2.3f), (2, 131, 2.4f), (25, 13, 2.1f), (12, 64, 1.7f), (-31, 74, 2.0f), (46, -88, 1.7f), (9, 3, 1.3f), (14, -58, 1.4f)] },
        new("luna", new("a9c4ff"), .50f, 1, .30f, 1.1f, FlatLon: 72) { Fine = new(.017f, .038f, .092f), Dust = new(.012f, .013f, .015f), High = .0060f, Coat = "regolith", Lamps = 2.4f, Swarm = 900, Domes = [(8, -8, 3.2f), (-16, 38, 3.0f), (40, 14, 2.1f), (22, 74, 2.1f), (10, 160, 2.2f), (-12, -40, 1.7f), (-36, 10, 1.5f), (0, 112, 1.6f)] },
        new("earth", new("5fa8ff"), .85f, 1, .55f, 1.05f, FlatLon: 22) { Fine = new(.022f, .054f, .140f), Dust = new(.011f, .011f, .011f), High = .0080f, Swarm = 220 },
        new("venus", new("ffd9a0"), .75f, 1, .48f, 1f, FlatLon: 25) { Fine = new(.022f, .044f, .082f), Dust = new(.058f, .046f, .030f), High = .0085f, Swarm = 200 },
        new("mercury", new("ffc98f"), .22f, 1, 0, 1.2f, FlatLon: 5) { Fine = new(.004f, .005f, .008f), Dust = new(.020f, .015f, .010f), High = .0050f, Coat = "regolith", Coarse = 1.25f, Swarm = 90, Lamps = .30f },
        Ceres,
        new("jupiter", new("ffd2a4"), .55f, 1, Gas: 1, Roll: -.10f) { Fine = new(.014f, .018f, .028f), Dust = new(.040f, .032f, .024f), High = .004f, Face = 44 },
        new("saturn", new("ffe3ae"), .55f, 1, Gas: .6f, Roll: -.20f) { Fine = new(.014f, .020f, .028f), Dust = new(.045f, .038f, .026f), High = .005f },
    ];
    /// <summary>A moon of Saturn that burned. It stands on the map, but nobody can take it.</summary>
    public static readonly BodyLook Rhea = new("rhea", new("8a7f78"), .10f, 0, Relief: 1.4f);
    public static BodyLook Of(World w) => worlds[(int)w];
    static readonly Dictionary<int, BodyLook> moons = new()
    {
        [Lore.Phobos] = new("phobos", new("c9b3a0"), .10f, 0, Relief: 1.4f), [Lore.Ganymede] = new("ganymede", new("8fd0ff"), .65f, 1) { Fine = new(.040f, .095f, .230f), Dust = new(.02f, .02f, .02f), High = .010f }, [Lore.Io] = new("io", new("ffe27a"), .40f, 1, Relief: 1.2f) { Fine = new(.010f, .012f, .012f), Dust = new(.040f, .034f, .016f), High = .010f },
        [Lore.Europa] = new("europa", new("a8dcff"), .60f, 1) { Fine = new(.022f, .050f, .110f), Dust = new(.012f, .013f, .015f), High = .012f, Ice = .5f }, [Lore.Callisto] = new("callisto", new("c6b7a4"), .20f, 1, Relief: 1.3f) { Dust = new(.014f, .012f, .010f) }, [Lore.Ceres] = Ceres, [Lore.Titan] = new("titan", new("ffae42"), 1.15f, 1f, Relief: .5f) { Fine = new(.030f, .040f, .110f), Dust = new(.330f, .210f, .075f), High = .020f },
        [Lore.Iapetus] = new("iapetus", new("d8d0c4"), .15f, 0, Relief: 1.3f) { Ice = .2f }, [Lore.Enceladus] = new("enceladus", new("d4f2ff"), .55f, 1) { Fine = new(.014f, .026f, .046f), Dust = new(.012f, .013f, .014f), High = .012f, Ice = .6f },
    };
    public static BodyLook? Moon(int region) => moons.GetValueOrDefault(region);

#if DEBUG
    /// <summary>Unpacks pictures while they load. Without a graphics card, reading the packed ones takes most of the time of every frame. See "soft" in Dev.cs. Large ones lose half their size, unless Whole is set.</summary>
    public static bool Soft, Whole;
    static Resource Taken(Resource r) { if (!Soft || r is not Texture2D t || t.GetImage() is not { } i || !i.IsCompressed()) return r; i.Decompress(); if (i.GetWidth() > 2048 && !Whole) i.ShrinkX2(); return ImageTexture.CreateFromImage(i); }
#else
    public static bool Soft => false;
    static Resource Taken(Resource r) => r;
#endif
    static readonly Dictionary<string, Resource?> loaded = []; static readonly HashSet<string> asked = [];

    /// <summary>The resource, or null while it is still loading or when it does not exist. Call it again later.</summary>
    public static T? Get<T>(string path) where T : Resource
    {
        if (loaded.TryGetValue(path, out var r)) return r as T;
        if (asked.Add(path))
        {
            if (!ResourceLoader.Exists(path) || ResourceLoader.LoadThreadedRequest(path) != Error.Ok) { loaded[path] = null; return null; }
            return null;
        }
        switch (ResourceLoader.LoadThreadedGetStatus(path))
        {
            case ResourceLoader.ThreadLoadStatus.InProgress: return null;
            case ResourceLoader.ThreadLoadStatus.Loaded: return (loaded[path] = Taken(ResourceLoader.LoadThreadedGet(path))) as T;
            default: loaded[path] = null; return null;
        }
    }
    /// <summary>The resource if somebody else has loaded it already. It never starts to load anything.</summary>
    public static T? Have<T>(string path) where T : Resource => loaded.GetValueOrDefault(path) as T;
    /// <summary>True once Get will not change its answer any more.</summary>
    public static bool Settled(string path) => loaded.ContainsKey(path);
    public static T? Now<T>(string path) where T : Resource
    {
        if (loaded.TryGetValue(path, out var r)) return r as T;
        if (asked.Contains(path) && ResourceLoader.LoadThreadedGetStatus(path) is ResourceLoader.ThreadLoadStatus.InProgress or ResourceLoader.ThreadLoadStatus.Loaded) return (loaded[path] = Taken(ResourceLoader.LoadThreadedGet(path))) as T;
        return (loaded[path] = ResourceLoader.Exists(path) ? Taken(ResourceLoader.Load(path)) : null) as T;
    }
    public static void Drop(string path) { if (loaded.Remove(path, out var r)) { asked.Remove(path); r?.Dispose(); } }

    /// <summary>Takes in everything that is still being loaded. The engine never frees a picture that was asked for and not picked up.</summary>
    public static void Collect() { foreach (var path in asked) if (!loaded.ContainsKey(path)) loaded[path] = Taken(ResourceLoader.LoadThreadedGet(path)); }

    public static string Path(string file) => "res://assets/worlds/" + file;
    /// <summary>The planet at low resolution, for the Solar System view and for the moment before the large picture is there.</summary>
    public static string SmallPath(string art) => ResourceLoader.Exists(Path($"small/{art}.webp")) ? Path($"small/{art}.webp") : Path($"{art}_albedo.webp");

    static readonly Dictionary<string, Shader> shaders = [];
    public static ShaderMaterial Material(string shader, int priority = 0) => new() { Shader = shaders.TryGetValue(shader, out var s) ? s : shaders[shader] = GD.Load<Shader>($"res://assets/shaders/{shader}.gdshader"), RenderPriority = priority };

    static readonly Dictionary<Color, Texture2D> plain = [];
    public static Texture2D Plain(Color c)
    {
        if (plain.TryGetValue(c, out var t)) return t;
        var i = Image.CreateEmpty(2, 2, false, Image.Format.Rgba8); i.Fill(c); return plain[c] = ImageTexture.CreateFromImage(i);
    }

    static readonly Dictionary<Texture2D, Texture2D> smooth = [];
    /// <summary>A copy of an icon with mipmaps, so that it stays clean at small sizes.</summary>
    public static Texture2D Smooth(Texture2D t)
    {
        if (smooth.TryGetValue(t, out var s)) return s;
        if (t.GetImage() is not { } i) return smooth[t] = t;
        if (i.IsCompressed()) i.Decompress();
        if (!i.HasMipmaps()) i.GenerateMipmaps();
        return smooth[t] = ImageTexture.CreateFromImage(i);
    }

    /// <summary>Simple province borders halfway between the towns, for a world whose pictures are missing. Runs outside the main thread.</summary>
    public static (Image Ids, Image Fields) StandIn(World w)
    {
        const int W = 1024, H = 512; var here = Lore.Regions.Where(r => r.World == w && !r.Satellite).ToArray();
        var seeds = here.Select(r => Projection.Unit(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon))).ToArray(); var ids = new byte[W * H]; var fields = new byte[W * H * 4];
        for (int y = 0, i = 0; y < H; y++) for (int x = 0; x < W; x++, i++)
        {
            var p = Projection.Unit(Math.PI * (.5 - (y + .5) / H), Math.Tau * ((x + .5) / W - .5)); float a = -2, b = -2; int best = 0;
            for (int s = 0; s < seeds.Length; s++) { float d = p.Dot(seeds[s]); if (d > a) { b = a; a = d; best = s; } else if (d > b) b = d; }
            ids[i] = (byte)(here.Length > 0 ? here[best].Id : 255);
            float gap = (MathF.Acos(Math.Clamp(b, -1, 1)) - MathF.Acos(Math.Clamp(a, -1, 1))) * 90 / MathF.PI;
            fields[i * 4] = (byte)Math.Clamp(gap * 85, 0, 255); fields[i * 4 + 1] = 255; fields[i * 4 + 2] = 128;
        }
        return (Image.CreateFromData(W, H, false, Image.Format.L8, ids), Image.CreateFromData(W, H, false, Image.Format.Rgba8, fields));
    }
}

/// <summary>Names of shader parameters, made once. Writing them as text would create a new object in every frame.</summary>
public static class Param
{
    public static readonly StringName AirDust = "air_dust", AirFine = "air_fine", AirHigh = "air_high", AlbedoBig = "albedo_big", Amount = "amount", Bend = "bend", Blaze = "blaze",
        CentreLat = "centre_lat", CentreLon = "centre_lon", CloudAmount = "cloud_amount", CloudShift = "cloud_shift", Clouds = "clouds", Coarse = "coarse",
        Detail = "detail", Dim = "dim", Dusk = "dusk", DomeCount = "dome_count", Domes = "domes", Eye = "eye", Fields = "fields", Front = "front", FrontAt = "front_at", Gap = "gap", Gas = "gas", Grain = "grain", GridA = "grid_a", GridB = "grid_b", Head = "head", Hover = "hover", Ice = "ice",
        Ids = "ids", Lamp = "lamp", LampDay = "lamp_day", Lift = "lift", Light = "light", Lived = "lived", Lump = "lump", NormalBig = "normal_big", Normals = "normals",
        Owner = "owner", Owners = "owners", OwnersWas = "owners_was", Pixel = "pixel", Reach = "reach", Realm = "realm", RealmWas = "realm_was", Relief = "relief", Reveal = "reveal", RingSize = "ring_size", RingTex = "ring_tex",
        RingUp = "ring_up", Selected = "selected", SelectedOn = "selected_on", Shift = "shift", Span = "span",
        Square = "square", Stars = "stars", Strength = "strength", Sun = "sun", Tall = "tall", Tint = "tint", Turn = "turn", Turnover = "turnover";
}
