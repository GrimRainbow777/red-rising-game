using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Sun, air and planets above a city, and what the hour does to all of them. It also tells every material of the city how light it is.</summary>
public partial class CitySky : Node3D
{
    readonly CityLook look; readonly ShaderMaterial air; readonly DirectionalLight3D sun; readonly Godot.Environment env; readonly bool airless, low;
    /// <summary>The simple renderer lets only a few lamps shine on one surface, so caverns get more light from nowhere.</summary>
    static readonly bool simple = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
    /// <summary>Time of day from 0 to 24.</summary>
    public float Hour; public float Night { get; private set; }
    static readonly StringName NightName = "night", Gloom = "gloom", High = "sky_high", Horizon = "sky_low", Land = "land", SunAt = "sun_at", SunTint = "sun_tint", Power = "sun_power", LampTint = "lamp_tint", Clock = "clock", FillName = "fill", Dusk = "dusk", StarAmount = "star_amount", SightName = "sight", BronzeName = "bronze", Overcast = "overcast", Clouds = "cloud_amount", Beam = "beam_at", Moonlit = "moon";

    /// <summary>Low graphics take the small pictures. That of Luna is amber, as she shines from afar. In the sky of a city she would look like a desert.</summary>
    static string Art(string body, bool low) => low && body != "luna" && ResourceLoader.Exists(MapArt.SmallPath(body)) ? MapArt.SmallPath(body) : MapArt.Path($"{body}_albedo.webp");
    /// <summary>Reads the large pictures of a sky. May run on any thread, and spares the picture on the screen a pause. Whoever keeps the result keeps them in memory.</summary>
    public static Resource[] Read(CityLook l, bool low) => MapArt.Soft ? [] : [.. l.Bodies.Take(2).Select(b => Art(b.Art, low)).Concat(l.Bodies.Any(b => b.Art == "saturn") ? [MapArt.Path("saturn_rings.png")] : []).Append(MapArt.Path("stars.webp")).Select(p => GD.Load(p))];

    public CitySky(CityLook l, int region, bool low)
    {
        look = l; this.low = low; Hour = l.Hour; airless = l.Sight > 30000; air = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shaders/town_sky.gdshader") };
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(2, 2) }, MaterialOverride = air, CustomAabb = new(new(-1e5f, -1e5f, -1e5f), new(2e5f, 2e5f, 2e5f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = !l.Under, SortingOffset = -1e6f });
        AddChild(sun = Lamp(low)); sun.LightAngularDistance = Math.Min(l.SunSize, 1.2f);
        air.SetShaderParameter("noise", GD.Load<Texture2D>("res://assets/cityview/noise.png")); air.SetShaderParameter("stars", MapArt.Now<Texture2D>(MapArt.Path("stars.webp"))!); air.SetShaderParameter("cloud_amount", l.Clouds); air.SetShaderParameter("sun_size", MapGeo.Rad(l.SunSize) * .5f);
        for (int i = 0; i < Math.Min(2, l.Bodies.Length); i++)
        {
            var b = l.Bodies[i]; string n = i == 0 ? "a" : "b"; var d = Toward(b.Az, b.El); bool ringed = b.Art == "saturn"; air.SetShaderParameter("at_" + n, new Vector4(d.X, d.Y, d.Z, MapGeo.Rad(b.Size) / 2)); air.SetShaderParameter("of_" + n, new Vector4(b.Veil, b.Tilt, ringed ? 1 : 0, b.Art is "jupiter" or "saturn" ? 1 : 0));
            air.SetShaderParameter("body_" + n, MapArt.Now<Texture2D>(Art(b.Art, low))!); if (ringed) air.SetShaderParameter("ring", GD.Load<Texture2D>(MapArt.Path("saturn_rings.png")));
        }
        // The simple renderer darkens corners after the haze, not before it. In air as thick as that of Titan every far hill would get a dotted edge.
        env = Air(!low && (!simple || l.Sight > 4000));
        AddChild(new WorldEnvironment { Environment = env });
        foreach (var (k, v) in new (StringName, Variant)[] { ("airless", airless ? 1f : 0f), ("low_glow", l.Dusk), ("sight", l.Sight), ("mist", l.Mist), ("mist_top", l.MistTop) }) { CityParts.Tell(k, v); air.SetShaderParameter(k, v); }
        CityParts.Tell("shine", !airless ? Colors.Black : l.Bodies.Length > 0 && l.Bodies[0].Art is "mars" or "jupiter" ? new Color(.40f, .34f, .29f) : new Color(.34f, .36f, .39f)); CityParts.Tell(LampTint, l.Lamp); CityParts.Tell(Gloom, l.Under ? 1f : 0f); CityParts.Tell(Land, l.Soil); air.SetShaderParameter(LampTint, l.Lamp); air.SetShaderParameter(Land, l.Soil);
    }
    /// <summary>The sun and the air as every city has them. CityWarm uses them too.</summary>
    public static DirectionalLight3D Lamp(bool low) => new DirectionalLight3D { ShadowEnabled = true, DirectionalShadowMode = low ? DirectionalLight3D.ShadowMode.Orthogonal : DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = low ? 380 : 900, DirectionalShadowBlendSplits = !low, ShadowBias = Pageant.Simple ? .60f : .06f, ShadowNormalBias = Pageant.Simple ? 4 : 1.6f, ShadowBlur = 1.2f, DirectionalShadowPancakeSize = Pageant.Simple ? 300 : 20, DirectionalShadowFadeStart = .85f };
    public static Godot.Environment Air(bool corners)
    {
        var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 1, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.15f, TonemapWhite = 6, FogEnabled = false,
            GlowEnabled = true, GlowIntensity = .55f, GlowStrength = 1, GlowBloom = .02f, GlowHdrThreshold = 1.15f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight };
        env.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive; env.SetGlowLevel(0, 0); env.SetGlowLevel(1, .4f); env.SetGlowLevel(2, 1); env.SetGlowLevel(3, 1); env.SetGlowLevel(4, .8f); env.SetGlowLevel(5, .5f);
        if (corners) { env.SsaoEnabled = true; env.SsaoRadius = 3.5f; env.SsaoIntensity = 2.2f; env.SsaoPower = 1.4f; env.SsaoLightAffect = .12f; }
        env.AdjustmentEnabled = true; env.AdjustmentSaturation = 1.2f; env.AdjustmentContrast = 1.13f; return env;
    }
    public CityLook Of => look;
    /// <summary>How far away things still throw shadows.</summary>
    public void Reach(float meters) { if (Math.Abs(sun.DirectionalShadowMaxDistance - meters) > meters * .06f) sun.DirectionalShadowMaxDistance = meters; }
    /// <summary>For a film about people: shadows only near them, with half of the work.</summary>
    public void Nearby(float meters) { sun.DirectionalShadowMaxDistance = meters; sun.ShadowNormalBias = 2.4f; sun.LightAngularDistance = 0; if (!low) { sun.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits; sun.DirectionalShadowSplit1 = .16f; } }
    public static Vector3 Toward(float az, float el) { var c = CityPlan.Compass(az) * MathF.Cos(MapGeo.Rad(el)); return new(c.X, MathF.Sin(MapGeo.Rad(el)), c.Y); }

    /// <summary>Time goes on. Where the evening is long, the sun hangs low for many times as long as elsewhere.</summary>
    public void Pass(float hours) => Hour = (Hour + hours / (Hour is > 16.2f and < 19.2f ? look.Evening : 1)) % 24;

    public void Show(float clock, Air weather = default)
    {
        // The sun climbs from one side to the other. At night a planet or moon gives a cold light from the opposite side.
        float turn = (Hour - 6) / 12 * MathF.PI, high = look.SunHigh * (look.SunHigh < 0 ? 1 : MathF.Sin(turn)), day = MapGeo.Smooth(-5, 13, high), glow = MapGeo.Smooth(-9, 1, high) * MapGeo.Smooth(24, 5, high); var at = Toward(look.SunAz - 82 * MathF.Cos(turn), Math.Max(high, -20)); if (look.Under) { day = 0; glow = 0; }
        Night = look.Under ? 1 : 1 - MapGeo.Smooth(-3, 9, high); if (look.Site == Site.Deck) Night = Math.Max(Night, .55f);   // on a station the lamps never go out
        float power = look.Light * MapGeo.Smooth(-1.5f, 8, high) * (look.Under ? 0 : 1), moon = (1 - MapGeo.Smooth(-6, -1, high)) * (look.Bodies.Length > 0 ? 1 : .6f);
        var tint = look.Sun.Lerp(look.Dusk, airless ? 0 : glow * .75f); var zenith = look.NightSky.Lerp(look.Zenith, day); var rim = look.NightGlow.Lerp(look.Horizon, day); if (!airless) rim = rim.Lerp(look.Dusk, glow * .22f);
        if (look.Under) { zenith = look.Zenith; rim = look.Horizon; }
        // Clouds, rain and dust take the color out of the sky, and the sun behind them throws no more shadows.
        float cover = weather.Cover, veil = Math.Max(weather.Veil, cover * .4f); float gray = rim.R * .3f + rim.G * .59f + rim.B * .11f; var dull = rim.Lerp(new Color(gray * .92f, gray * .97f, gray * 1.04f), .55f) * (weather.Grit > .3f ? .95f : .80f - .22f * weather.Storm); if (weather.Grit > .02f) dull = dull.Lerp(look.Soil.Lightened(.2f) * Math.Max(day, .08f), .55f * weather.Grit * (cover > .4f ? .2f : 1));
        zenith = zenith.Lerp(dull * .72f, cover * .85f); rim = rim.Lerp(dull, Math.Max(cover, veil) * .8f); power *= 1 - .86f * cover;
        // The simple renderer adds light with shadows only after it has made the colors for the screen, and there a weak light counts for much more.
        bool byMoon = power < .02f && high < 0; var from = byMoon ? Toward(look.Bodies.Length > 0 ? look.Bodies[0].Az + 55 : 40, 42) : at.Y < .05f ? new Vector3(at.X, .05f, at.Z).Normalized() : at; sun.LookAtFromPosition(Vector3.Zero, -from, Math.Abs(from.Y) > .98f ? Vector3.Right : Vector3.Up); sun.LightColor = byMoon ? new Color("9db8e8") : tint; sun.LightEnergy = byMoon ? (simple ? .08f : .26f) * moon * (1 - .8f * cover) : 2.15f * power; sun.Visible = sun.LightEnergy > .005f;
        CityParts.Tell(Beam, from); CityParts.Tell(Moonlit, look.Under ? 0 : Night * (1 - MapGeo.Smooth(-6, 1, high)) * (airless ? .35f : 1) * (1 - .35f * cover));
        foreach (var (k, v) in new (StringName, Variant)[] { (NightName, Night), (High, zenith), (Horizon, rim), (SunAt, at), (SunTint, tint), (Power, power), (Clock, clock), (Dusk, glow * (1 - cover * .75f)), (SightName, look.Sight * (1 - (look.Site == Site.Canyon ? .35f : .72f) * veil)), (BronzeName, look.Bronze), (Overcast, cover), (FillName, look.Under ? simple ? 3.8f : .75f : airless ? Mathf.Lerp(1.6f, 1.9f, day) : Mathf.Lerp(1.5f, .70f, day)) }) { CityParts.Tell(k, v); air.SetShaderParameter(k, v); }
        air.SetShaderParameter(StarAmount, Mathf.Lerp(1, look.Stars, day) * (1 - cover)); air.SetShaderParameter(Clouds, Mathf.Lerp(look.Clouds, .98f, cover));
        env.TonemapExposure = Mathf.Lerp(1.15f, 1.5f, look.Under ? 1 : Night) * (simple && look.Under ? 1.14f : 1);
        // Contrast turns everything that is darker than a twentieth into plain black. By day nobody sees it, but by night that would be every cliff, wood and sea.
        env.AdjustmentContrast = look.Under ? 1.13f : Mathf.Lerp(1.13f, 1.01f, Night);
    }
}
