using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The Iron Rain in three parts: the fleet over the province with its tubes firing, the fall through cloud and flak, and the fight at the edge of the shield.
/// It ends when the generators fail and the shield breaks, or when the attack breaks on it. The city lies at the origin.
/// </summary>
public partial class War
{
    const float Fall = 3.3f, Below = 5.2f, Edge = 7.0f, Hem = 2.0f, Wide = 15, World0 = 1200, High = 80, Burst = 9.25f;   // when each part begins, the gap below the shield, its radius, the size of the world and the height of the fleet, and when the generators blow up or the last charge fails
    Vector3 horizon, zenith; float lush; readonly Vector4[] scars = new Vector4[32], blows = new Vector4[24]; int struck; Vector3 dusk;
    /// <summary>One capsule: from where it falls, where it comes down, when, and whether it hits the shield.</summary>
    readonly record struct Bolt(Vector3 From, Vector3 To, float At, float Fall, bool Shield, float Size);
    readonly Bolt[] bolts = new Bolt[420];
    /// <summary>The houses of the city that is attacked. Null where there is no plan of it.</summary>
    WarTown? town;

    /// <summary>The height of the shield over a point on the ground, or 0 outside of it.</summary>
    static float Roof(float x, float z) { float r = MathF.Sqrt(x * x + z * z) / Wide; return r >= 1 ? 0 : Hem + Wide * Tall * MathF.Sin(MathF.Acos(MathF.Pow(r, 1 / .82f))); }

    void RainStage()
    {
        if (CityStage.Drawn(cast.Region) is { } plan) AddChild(town = new WarTown(plan, cast.Theirs, 12.4f, Roof));
        dusk = new Vector3(-.62f, .30f, -.74f).Normalized(); var a = Tone(air); bool thin = airless; lush = world.Art is "earth" or "venus" or "ganymede" or "europa" ? .85f : world.Art is "mars" or "luna" ? .45f : world.Art is "io" ? .25f : 0;
        horizon = thin ? new(.035f, .032f, .036f) : a * .34f + new Vector3(.17f, .115f, .085f); zenith = thin ? new(.004f, .004f, .007f) : a * new Vector3(.05f, .07f, .10f) + new Vector3(.018f, .026f, .050f); float covered = thin ? 0 : Math.Clamp(.45f + world.Clouds * .5f, 0, .8f);
        // Under snow the map is too coarse: there the ground, and at the pole the sky of a night without end, are those of the city.
        if (cast.Region == Lore.Lykos) { soil = new("a9adb0"); lush = 0; }
        if (CityLook.Of(cast.Region) is { Frost: >= .5f } cold) { soil = cold.Soil; lush = 0; if (cold.Frost > .8f) (horizon, zenith) = (Tone(cold.Horizon) + new Vector3(.03f, .018f, .012f), Tone(cold.Zenith)); }
        sky.SetShaderParameter("zenith", zenith); sky.SetShaderParameter("horizon", horizon); sky.SetShaderParameter("covered", covered); sky.SetShaderParameter("fine", low ? 0 : 1); sky.SetShaderParameter("shield", Bubble); sky.SetShaderParameter(Param.Sun, dusk);
        ground.SetShaderParameter("soil", soil.Lerp(Colors.White, .10f)); ground.SetShaderParameter("green", new Color("3c4a2a").Lerp(soil, .25f)); ground.SetShaderParameter("lush", lush); ground.SetShaderParameter("horizon", horizon); ground.SetShaderParameter("haze", thin ? .0012f : .0065f); ground.SetShaderParameter("dome", Wide); ground.SetShaderParameter("paved", town?.Dense ?? 1); ground.SetShaderParameter("meadow", town?.Meadow ?? 0); ground.SetShaderParameter("shield", Bubble); ground.SetShaderParameter("fine", low ? 0 : 1); ground.SetShaderParameter(Param.Sun, dusk);
        dome.SetShaderParameter("tint", Bubble); dome.SetShaderParameter("fine", low ? 0 : 1); shield.Position = new(0, Hem, 0); shield.Scale = Vector3.One * Wide;
        for (int i = 0; i < bolts.Length; i++)
        {
            float r = Dice(i, 1), round = Dice(i, 2) * MathF.Tau; bool on = i % 9 == 0; r = on ? Wide * MathF.Sqrt(r) * .97f : 17 + 40 * r * r; if (i % 3 == 0 && !on) round = MathF.PI / 2 + (Dice(i, 3) - .5f) * 1.1f;
            var to = new Vector3(MathF.Sin(round) * r, 0, MathF.Cos(round) * r); if (on) to.Y = Roof(to.X, to.Z); float at = Below - .3f + 5.6f * Dice(i, 4); bolts[i] = new(to + new Vector3(9 + 5 * Dice(i, 5), 36, -5 + 4 * Dice(i, 6)), to, at, .75f + .35f * Dice(i, 7), on, i % 7 == 0 ? 1.5f : .5f + .6f * Dice(i, 8));
        }
    }
    static readonly Vector3 Bubble = new(.30f, .62f, 1);
    static readonly Color Low = new(1, .74f, .50f);

    void RainShow()
    {
        if (town != null) town.Visible = false; if (t < Fall) Tubes(); else if (t < Below) Plunge(); else { glare = .4f; Beneath(); if (t < Edge) City(); else Gate(); Siege(); }
        // Cuts go through the light of the fire, and the first picture comes out of the dark.
        float white = Math.Max(MapGeo.Smooth(Below - .60f, Below - .10f, t) * MapGeo.Smooth(Below + .30f, Below - .02f, t), 0); if (white > 0 && !airless) Veil = new Color(horizon.X * .8f + .02f, horizon.Y * .75f + .015f, horizon.Z * .75f + .015f).LinearToSrgb().Alpha(white * .97f);
    }

    // ------------------------------------------------------------ first part: the fleet

    static readonly (ShipKind Kind, Vector3 At)[] line =
    [
        (ShipKind.Dreadnought, new(-52, 9, -74)), (ShipKind.Destroyer, new(-22, -5, -46)), (ShipKind.Dreadnought, new(58, 4, -104)), (ShipKind.Destroyer, new(36, 8, -58)), (ShipKind.Destroyer, new(-64, -7, -26)), (ShipKind.Corvette, new(18, -9, -26)), (ShipKind.Corvette, new(25, -8, -33)), (ShipKind.Destroyer, new(4, 14, -128)), (ShipKind.Dreadnought, new(-96, 16, -150)),
        (ShipKind.Destroyer, new(84, 12, -60)), (ShipKind.Corvette, new(-36, 4, -30)), (ShipKind.Torchship, new(44, -4, -38)), (ShipKind.Corvette, new(-14, 7, -70)), (ShipKind.Destroyer, new(-120, 4, -92)), (ShipKind.Destroyer, new(112, 14, -148)),
    ];
    static readonly Vector3 Sail = new(0, 0, -1);

    void Tubes()
    {
        // The camera slides along under the flagship, while row after row of its tubes wakes up in red. Then it looks down on what they have sent.
        var flag = cast.Great ? ShipKind.Moonbreaker : ShipKind.Dreadnought; float full = Ships.Size(flag), k = full / 80; bool second = t > 1.75f;
        if (!second) { float u = Ride(t / 1.95f); Film(Bow(new Vector3(31, -9, 38), new(28, -11, 16), new(23, -12, -8), u) * k, Bow(new Vector3(2, -13, -14), new(0, -18, -30), new(-5, -28, -44), u) * k, 54, .10f - .16f * u); }
        else { float u = Ride((t - 1.75f) / 1.6f); Film(Bow(new Vector3(26, 21, -88), new(16, 14, -72), new(9, 5, -54), u) * k, Bow(new Vector3(0, -6, 0), new(0, -24, 4), new(0, -60, 10), u) * k, 54, -.06f + .12f * u, .25f); }
        var glow = Tone(air); Shine(dusk, Low.Lerp(Colors.White, .45f), new Color(glow.X * .30f + .05f, glow.Y * .30f + .05f, glow.Z * .32f + .07f)); Orbit(World0, High, .5f); orbit.SetShaderParameter("burn", MapGeo.Smooth(1.2f, 3.2f, t) * (airless ? 0 : 1.3f)); orbit.SetShaderParameter("dome", new Vector4(Bubble.X, Bubble.Y, Bubble.Z, .020f));
        Ship(flag, new(0, 0, 0), Sail, cast.Ours, .55f, seed: 1); foreach (var (kind, at) in line) Ship(kind, at * Math.Max(k, .72f), Sail + new Vector3(.02f * MathF.Sin(at.X), 0, 0), cast.Ours, .5f, seed: (int)at.X);
        for (int i = 0; i < 26; i++) { float a = Dice(i, 11) * 260 - 130, run = (t * 26 + Dice(i, 12) * 190) % 190; var p = new Vector3(a * .55f, -6 - 20 * Dice(i, 13), 70 - run) * Math.Max(k, .72f); Ship(ShipKind.Ripwing, p, new(0, -.10f, -1), cast.Ours, 1.3f, 1.4f, seed: i); }
        // Tubes: rows of short red lights along the belly, and out of each a capsule every moment.
        int n = low ? 420 : 1500; for (int i = 0; i < n; i++)
        {
            bool own = i % 5 < 3; var (kind, at) = own ? (flag, Vector3.Zero) : line[i % line.Length]; if (!own) at *= Math.Max(k, .72f); float l = Ships.Size(kind); if (l < 10) { kind = flag; at = Vector3.Zero; l = full; } int row = (int)(Dice(i, 15) * 22); float z = (row / 22f - .5f) * .62f; var from = at + new Vector3((i % 2 * 2 - 1) * l * (.030f + .022f * Dice(i, 16)), -l * .062f, z * l);
            float wake = .22f + .022f * row + (own ? 0 : .25f), when = wake + .55f + Dice(i, 17) * 2.5f, age = t - when;
            if (i < (low ? 90 : 260)) { float on = MapGeo.Smooth(wake, wake + .12f, t); if (on > 0) Spot(from, l * .0085f, new Color(1, .13f, .06f, 0) * (on * (1.1f + .5f * MathF.Sin(t * 9 + row)))); }
            if (age <= 0) continue; if (age < .10f) Spot(from, l * .016f, new Color(1, .80f, .55f, 0) * (1.6f * (1 - age / .10f)));
            // It leaves the tube like a shot, and the air below sets it on fire.
            float down = 9 * age + 11 * age * age, side = (Dice(i, 18) - .5f) * 7 * age; Vector3 On(float s) => from + new Vector3((Dice(i, 18) - .5f) * 7 * s, -(9 * s + 11 * s * s), 3 * s); var p = On(age); float heat = airless ? .25f : MapGeo.Smooth(22, 62, down); var back0 = On(Math.Max(0, age - .11f - .12f * heat));
            Glow(Fleet.Glow.Fire, back0, p, .16f + .50f * heat, new Color(.62f, .78f, 1, 0).Lerp(Ember, heat) * (.9f + .7f * heat), 0, i); if (down < 26 && i % 2 == 0) Shell(p, p - back0, 1, i);
        }
        Veil = Colors.Black.Alpha(MapGeo.Smooth(.35f, 0, t));
    }
    void Shell(Vector3 at, Vector3 way, float scale, int seed) => Ship(seed % 6 == 0 ? ShipKind.Droppod : ShipKind.Starshell, at, way, cast.Ours, 0, scale * 2.2f, seed: seed);

    // ------------------------------------------------------------ second part: the fall

    void Plunge()
    {
        // Beside a few falling soldiers. The black sky turns to color, their heat shells burn and tear off, and the clouds come up.
        float u = (t - Fall) / (Below - Fall), high = Mathf.Lerp(96, 30, u * (.6f + .4f * u)), shake = MapGeo.Smooth(.05f, .5f, u); var down = new Vector3(.22f, -1, -.30f).Normalized();
        Film(new Vector3(.10f * MathF.Sin(t * 1.9f), 0, 0), Bow(new Vector3(-.35f, -.46f, -1), new(-.2f, -.62f, -1), new(.05f, -1.05f, -1), Ride(u)), 58, -.22f + .30f * u, airless ? .3f : .35f + .9f * shake);
        // Here the world is larger, so that the ground rushes by.
        var glow = Tone(air); Shine(dusk, Low.Lerp(Colors.White, .3f), new Color(1, .40f, .13f) * (.05f + (airless ? 0 : .30f) * shake) + new Color(glow.X, glow.Y, glow.Z) * .05f); Orbit(World0, high, .5f); orbit.SetShaderParameter("burn", airless ? 0 : 2f * u); orbit.SetShaderParameter("dome", new Vector4(Bubble.X, Bubble.Y, Bubble.Z, .020f));
        float heat = airless ? .15f : MapGeo.Smooth(.10f, .42f, u) * (1 - .5f * MapGeo.Smooth(.75f, 1, u)); int n = low ? 160 : 1100;
        for (int i = 0; i < n; i++)
        {
            // The near ones drift against each other, the far ones are a field of sparks.
            float deep = i < 9 ? .55f + i * .34f : 4 + 95 * MathF.Pow(Dice(i, 21), 2), across = (Dice(i, 22) * 2 - 1) * deep * 1.1f, lift = (Dice(i, 23) * 2 - 1) * deep * .72f - deep * .42f; if (i < 9) { across = (i % 2 * 2 - 1) * (.22f + .40f * Dice(i, 24)) * deep; lift = (-.34f + .46f * Dice(i, 25)) * deep; }
            var at = new Vector3(across + .10f * MathF.Sin(t * (1 + Dice(i, 26)) + i), lift + (Dice(i, 27) - .5f) * (t - Fall) * deep * .30f, -deep); var way = (down + new Vector3(Drift(t * 2 + i * 7), 0, Drift(t * 2 + i * 9)) * .05f).Normalized(); float own = heat * (.7f + .5f * Dice(i, 28));
            if (i < 40) { float size = i % 6 == 0 ? .16f : .14f; Shell(at, way, i % 6 == 0 ? .6f : .95f, i); if (own > .02f) { Glow(Fleet.Glow.Fire, at - way * size * (3 + 9 * own), at + way * size * .62f, size * 1.05f, new Color(1, .44f, .13f, 0) * (own * 1.15f), 0, i); Spot(at + way * size * .5f, size * 1.6f, new Color(1, .62f, .30f, 0) * (own * .7f)); } }
            else Glow(Fleet.Glow.Fire, at - way * (.6f + 2.6f * own) * (.4f + deep * .02f), at, .05f + deep * .0045f * (.7f + own), new Color(.7f, .82f, 1, 0).Lerp(Ember, Math.Min(1, own * 1.4f)) * (.5f + 1.1f * own), 0, i);
            // Burnt pieces of the heat shell fly up past the camera like feathers.
            if (i < 9 && !airless) for (int f = 0; f < (low ? 3 : 9); f++) { float off = Part(u, .50f + .035f * f + .03f * Dice(i, f), .20f); if (off is <= 0 or >= 1) continue; var p = at + (Dice3(i * 31 + f, 29) * .30f * off - way * (1.5f * off * off + .05f)) * (1 + deep * .3f); Glow(Fleet.Glow.Beam, p, p + Dice3(f, i + 30) * .035f, .012f, new Color(1, .42f, .12f, 0) * (1.8f * (1 - off))); }
        }
        // The first shots from below, slow balls of light that come up between them.
        for (int i = 0; i < (low ? 16 : 46); i++) { float life = Part(t, Fall + .5f + 1.35f * Dice(i, 33), .50f); if (life is <= 0 or >= 1) continue; var to = new Vector3((Dice(i, 34) * 2 - 1) * 22, 10 + 12 * Dice(i, 35), -9 - 24 * Dice(i, 36)); Shot(new(to.X * .4f, -90, -74), to, life, .06f, .20f, Bright(cast.Theirs) * 1.8f); if (life > .86f && i % 3 == 0) Burstlet(to * .8f, 2.2f, Part(life, .86f, .14f), i); }
        if (!airless && u > .42f) for (int i = 0; i < (low ? 8 : 24); i++) { float g = (t * 2.6f + Dice(i, 37)) % 1, near = 2 + 5 * Dice(i, 38); var at = new Vector3((Dice(i, 39) * 2 - 1) * near * 1.3f, Mathf.Lerp(-near * 1.5f, near * 1.5f, g), -near); Glow(Fleet.Glow.Smoke, at, at, near * .8f, new Color(horizon.X * 1.3f, horizon.Y * 1.3f, horizon.Z * 1.3f, .55f) * MapGeo.Smooth(.42f, .75f, u), .3f, i); }
    }
    /// <summary>A shell that bursts in the sky and leaves a puff like torn cotton. Life runs from 0 to 1.</summary>
    void Burstlet(Vector3 at, float size, float life, int seed) { if (life is <= 0 or >= 1) return; if (life < .25f) Spot(at, size * 1.5f, new Color(1, .72f, .42f, 0) * (1.8f * (1 - life / .25f))); Glow(Fleet.Glow.Smoke, at, at, size * (.35f + .65f * MathF.Sqrt(life)), Flak, .05f + life * .95f, seed); }

    // ------------------------------------------------------------ over the city

    /// <summary>Everything on the ground: the land, the city, the shield with its generators, and the light on it. The camera is already set later, so this only prepares the shaders.</summary>
    void Beneath()
    {
        space.Visible = airless; clouds.Visible = !airless; land.Visible = true; int n = 0; struck = 0; float now = t;
        for (int i = 0; i < bolts.Length; i++)
        {
            var b = bolts[i]; float age = now - b.At; if (age is < 0) continue; if (b.Shield) { if (age < 1.3f && struck < 24 && Whole(b.To)) blows[struck++] = new((b.To.X) / Wide, (b.To.Y - Hem) / Wide, b.To.Z / Wide, age); } else if (i % 3 == 0 || b.Size > 1.3f) scars[n++ % 32] = new(b.To.X, b.To.Z, age, .5f + .8f * b.Size);
        }
        ground.SetShaderParameter("scars", scars); ground.SetShaderParameter("scarred", Math.Min(n, 32)); float gone = Failing; ground.SetShaderParameter("shine", 1 - gone + Flare * .8f); ground.SetShaderParameter("burn", .5f + .3f * MathF.Sin(t * 13) * MathF.Sin(t * 7)); sky.SetShaderParameter("burn", .9f + .2f * MathF.Sin(t * 11)); sky.SetShaderParameter("clock", t); sky.SetShaderParameter("shine", 1 - gone + Flare);
        shield.Visible = gone < 1; dome.SetShaderParameter("blows", blows); dome.SetShaderParameter("struck", struck); dome.SetShaderParameter("clock", t); dome.SetShaderParameter("power", .80f + Flare * .55f); dome.SetShaderParameter("fails", gone); dome.SetShaderParameter("first", .75f); dome.SetShaderParameter("radius", Wide);
    }
    /// <summary>How much of the shield is gone.</summary>
    float Failing => cast.Won ? Math.Clamp((t - Burst - .10f) / 1.25f, 0, 1) : 0;
    /// <summary>The shield grows brighter before it breaks, and when it has thrown the attack back.</summary>
    float Flare => cast.Won ? MapGeo.Smooth(Burst - .5f, Burst, t) * (1 - Failing) * .8f : MapGeo.Smooth(Burst - .15f, Burst + .1f, t) * MapGeo.Smooth(Burst + 1.1f, Burst + .2f, t);
    bool Whole(Vector3 _) => Failing <= .25f;

    void City()
    {
        // Out of the clouds, over burning land, towards the shield.
        float u = (t - Below) / (Edge - Below); Film(Bow(new Vector3(44, 33, 34), new(38, 21, 30), new(33, 9, 15), Ride(u, .15f)), Bow(new Vector3(4, 0, 2), new(2, 3, 0), new(-2, 5, -3), u), 50, .16f - .20f * u, .35f);
        for (int i = 0; i < (low ? 7 : 16); i++) { float deep = 2.2f + 9 * Dice(i, 61); var way = new Vector3(-.26f, -1, .12f).Normalized(); var at = cam * new Vector3((Dice(i, 62) * 2 - 1) * deep * .75f, ((Dice(i, 63) * 1.7f - .5f) - .55f * u) * deep, -deep); Shell(at, way, .9f, i); if (!airless) Glow(Fleet.Glow.Fire, at - way * 1.3f, at + way * .08f, .11f, Ember * 1.2f, 0, i); }
    }

    /// <summary>What goes on all around while the camera is below the clouds: the rain, the guns that answer it, and the shield.</summary>
    void Siege()
    {
        var hazy = airless ? default : new Color(horizon.X * .8f, horizon.Y * .8f, horizon.Z * .8f, .010f); Shine(dusk, Low, new Color(soil.R, soil.G, soil.B) * .22f + new Color(.30f, .19f, .14f), hazy); ground.SetShaderParameter(Param.Eye, cam.Origin); sky.SetShaderParameter(Param.Eye, cam.Origin); if (airless) { Orbit(World0, cam.Origin.Y, 0); land.Visible = true; shield.Visible = Failing < 1; }
        float dark = cast.Won ? MapGeo.Smooth(Burst + .4f, Burst + 1.4f, t) : 0; if (town == null) fleet.Ship(ShipKind.Skyline, back * new Vector3(0, -.05f, 0), back.Basis * Vector3.Forward, back.Basis * Vector3.Up, 22, cast.Foes, 0, 1 - .75f * dark, seed: .4f); else { town.Visible = true; town.Show(cam.Origin, dusk, horizon, airless ? .0012f : .0065f, Bubble, 1 - Failing + Flare, .9f + .2f * MathF.Sin(t * 11), 1 - .85f * dark); }
        for (int i = 0; i < 22; i++) { float a = i * 2.4f, r = 10.5f * MathF.Sqrt(i / 22f); Spot(new(MathF.Sin(a) * r, .5f, MathF.Cos(a) * r), 3.4f, new Color(1, .62f, .30f, 0) * (.17f * (1 - .8f * dark))); }
        for (int i = 0; i < 8; i++)
        {
            // Generators stand below the edge, one for each eighth of the shield.
            float a = MathF.Tau * (i / 8f + .25f); var at = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * (Wide - .35f); bool first = i == 0, dead = cast.Won && t > Burst + (first ? 0 : .16f * Math.Min(i, 8 - i)); Stand(ShipKind.Pylon, at, -a, Hem * 1.05f, cast.Foes, dead ? 0 : 1, i);
            if (!dead) { float beat = .75f + .25f * MathF.Sin(t * 21 + i * 2); Spot(at + new Vector3(0, Hem * .96f, 0), 1.1f + Flare, new Color(Bubble.X, Bubble.Y, Bubble.Z, 0) * (.75f * beat * (1 + Flare))); }
            else { float age = t - Burst - (first ? 0 : .16f * Math.Min(i, 8 - i)); Blast(at + new Vector3(0, 1, 0), first ? 2.4f : 1.5f, age, i, 1.2f); if (first) { Blast(at + new Vector3(.1f, .4f, .2f), 1.5f, age - .1f, 31, 1.1f); Spot(at + new Vector3(0, 1, 0), 6.5f * MapGeo.Smooth(.6f, 0, age), new Color(.62f, .82f, 1, 0) * (.95f * MapGeo.Smooth(.5f, 0, age))); } Plume(at + new Vector3(0, .6f, 0), 1.0f, age - .2f, i * 5, .8f, 2.6f); }
            for (int g = 0; g < 2; g++) { float b = a + (g * 2 - 1) * .13f; var gun = new Vector3(MathF.Sin(b), 0, MathF.Cos(b)) * (Wide + .2f); Stand(ShipKind.Cannon, gun, -b + MathF.PI, .5f, cast.Foes, 1, i * 2 + g); Guns(gun + new Vector3(0, .32f, 0), i * 2 + g); }
        }
        float ends = cast.Won ? 99 : Burst + .7f; int n = low ? 150 : bolts.Length;
        for (int i = 0; i < n; i++)
        {
            // The rain. After a lost battle it thins out.
            var b = bolts[i]; if (b.At > ends || t < b.At - b.Fall) continue; var way = (b.To - b.From).Normalized(); float g = (t - b.At + b.Fall) / b.Fall;
            if (g < 1) { var p = b.From.Lerp(b.To, g); var tail = b.From.Lerp(b.To, Math.Max(0, g - .13f)); Glow(Fleet.Glow.Fire, tail, p, .10f + .13f * b.Size, (airless ? new Color(.65f, .78f, 1, 0) : Ember) * 1.25f, 0, i); if (i % 3 == 0) Shell(p, way, .9f, i); continue; }
            float age = t - b.At; if (b.Shield && Whole(b.To)) { if (age < .5f) { Blast(b.To, .55f + .5f * b.Size, age, i, .5f); Spot(b.To, 2.1f * b.Size, new Color(.45f, .72f, 1, 0) * (1.3f * MathF.Exp(-age * 9))); } }
            else { Blast(b.To + new Vector3(0, .25f, 0), .45f + .6f * b.Size, age, i, .75f); if (i % 4 == 0) Plume(b.To, .45f + .3f * b.Size, age, i, .9f, 2.4f); }
        }
        // Torn cotton all over the sky.
        for (int i = 0; i < (low ? 26 : 90); i++) { float when = Below - .5f + 5.4f * Dice(i, 41), life = Part(t, when, 1.5f); if (when > ends) continue; float a = Dice(i, 42) * MathF.Tau, r = 6 + 34 * Dice(i, 43); Burstlet(new(MathF.Sin(a) * r + 6, 11 + 15 * Dice(i, 44), MathF.Cos(a) * r), 1.0f + .9f * Dice(i, 45), life, i); }
        // Ripwings sweep over the edge and strafe the guns.
        for (int i = 0; i < (low ? 6 : 14); i++)
        {
            int pass = i / 3; float g = Part(t, Below + .4f + pass * 1.25f + (i % 3) * .07f, 2.3f); if (g is <= 0 or >= 1 || !cast.Won && t > Burst + .4f && pass % 2 == 0) continue; float side = pass % 2 * 2 - 1; Vector3 Over(float s) => new(Mathf.Lerp(30, 16.5f, MathF.Sin(MathF.PI * s)) + (i % 3) * .8f, 3.2f + 9 * MathF.Pow(2 * s - 1, 2) + (i % 3) * .3f, side * Mathf.Lerp(-34, 34, s)); var p = Over(g); var way = Over(g + .01f) - p;
            Ship(ShipKind.Ripwing, p, way, pass == 2 ? cast.Foes : cast.Ours, 1.5f, 1.5f, side * .7f, seed: i); if (g is > .25f and < .52f && (int)(t * 26 + i) % 2 == 0) { var hit = new Vector3(Wide + .5f + Dice((int)(t * 26), i) * 2, 0, p.Z + side * 5); Shot(p, hit, (t * 26 + i) % 1, .4f, .06f, Bright(cast.Mine) * 2); }
        }
    }
    /// <summary>One gun of the defenders. It throws strings of shells into the sky, and stops when the shield has failed.</summary>
    void Guns(Vector3 at, int seed)
    {
        if (cast.Won && t > Burst + .5f) return; for (int k = 0; k < (low ? 3 : 7); k++)
        {
            float every = .62f, own = t + Dice(seed, 51) * every + k * every / 7, age = own % every; int turn = (int)(own / every); float a = Dice(seed, 52 + turn / 2) * 1.6f - .8f, round = MathF.Atan2(at.X, at.Z) + a; var way = new Vector3(MathF.Sin(round) * .55f, .75f + .4f * Dice(seed, 90 + turn), MathF.Cos(round) * .55f).Normalized();
            Shot(at + way * .4f, at + way * 34, age / every, .035f, .075f, Bright(cast.Theirs) * 2.2f); if (age < .07f) Spot(at + way * .4f, .6f, new Color(1, .76f, .45f, 0) * (1.4f * (1 - age / .07f)));
        }
    }

    // ------------------------------------------------------------ third part: the edge of the shield

    void Gate()
    {
        // First low over the ground, where they land. Then with them, in long leaps, to the gap below the shield. At the end the camera climbs, to see the whole of it.
        bool rise = t > Burst - .05f; float u = Ride((t - Edge) / (Burst - Edge), .5f), v = MapGeo.Smooth(0, 1, (t - Burst + .05f) / 2.2f); var from = Bow(new Vector3(21.2f, .34f, 2.6f), new(19.6f, .62f, 3.1f), new(17.6f, .55f, 1.9f), u); var at = Bow(new Vector3(15, 2.1f, -1.2f), new(14.7f, 1.5f, -.6f), new(14.5f, 1.25f, 0), u);
        if (rise) { from = Bow(from, cast.Won ? new(21, 2.4f, 5) : new(19.5f, 1.1f, 4), cast.Won ? new(29, 7.5f, 13) : new(23, 2.2f, 7), v); at = at.Lerp(cast.Won ? new(7, 5.5f, -1) : new(13, 2.6f, -1), v); }
        float shake = .25f; foreach (float hit in slams) shake += MathF.Exp(-Math.Abs(t - hit) * 7) * (t > hit ? .9f : 0); shake += t > Burst ? MathF.Exp(-(t - Burst) * 2.4f) * 1.6f : 0; Film(from, at, Mathf.Lerp(48, cast.Won ? 52 : 50, v), .05f * MathF.Sin(t * .8f), shake);
        Slams(); Charge(); if (cast.Won) Second(); else Broken();
    }
    static readonly float[] slams = [Edge + .18f, Edge + .46f, Edge + .70f, Edge + 1.05f, Edge + 1.5f]; static readonly Vector3[] craters = [new(17.6f, 0, .4f), new(18.6f, 0, -1.7f), new(16.8f, 0, 2.5f), new(17.2f, 0, -3.2f), new(19.4f, 0, -.4f)];
    /// <summary>Drop pods that come down before the camera.</summary>
    void Slams()
    {
        for (int i = 0; i < slams.Length; i++)
        {
            float age = t - slams[i]; var to = craters[i]; var way = new Vector3(-.22f, -1, .1f).Normalized(); if (age < 0) { if (age > -.55f) { var p = to + way * (age * 34); Glow(Fleet.Glow.Fire, p - way * 3.2f, p + way * .1f, .22f, Ember * 1.4f, 0, i); Ship(ShipKind.Droppod, p, way, cast.Ours, 0, 2.6f, seed: i); } continue; }
            Ship(ShipKind.Droppod, to + new Vector3(0, .10f, 0), way, cast.Ours, 0, 2.6f, seed: i); Blast(to + new Vector3(0, .12f, 0), .75f, age, i, .6f); for (int k = 0; k < (low ? 5 : 14); k++) { float fly = age / .9f; if (fly >= 1) break; float a = k * 2.4f; var p = to + new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * (.2f + 1.5f * fly * (.4f + .6f * Dice(k, i))) + Vector3.Up * (1.5f * fly * (1 - fly) * (.4f + Dice(k, i + 9))); Glow(Fleet.Glow.Smoke, p, p, .14f + .3f * fly, new Color(soil.R * .20f, soil.G * .18f, soil.B * .17f, .75f), .1f + .85f * fly, k + i); }
        }
    }
    /// <summary>The soldiers. Their boots carry them fifty meters with every leap.</summary>
    void Charge()
    {
        int n = low ? 60 : 170; for (int i = 0; i < n; i++)
        {
            float lane = (Dice(i, 71) - .5f) * (i % 3 == 0 ? 3.6f : 12), start = 18.2f + 3.8f * Dice(i, 72), born = Edge - .9f + 1.7f * Dice(i, 73), age = t - born; if (age < 0) continue; float beat = .62f + .16f * Dice(i, 74), hop = .58f + .25f * Dice(i, 75); var at = Leap(age); float step = age / beat % 1; bool air0 = step < .82f; Vector3 Leap(float s) { float k = s / beat, whole = MathF.Floor(k), f = Math.Min((k - whole) / .82f, 1); return new(start - (whole + f) * hop, 1.15f * hop * f * (1 - f), lane * (1 - .30f * Math.Min(s / 3, 1)) + (Dice(i, 76 + (int)whole) - .5f) * .25f * f); }
            // Where the last of them stop: at the generators, or before them where the volleys reach them.
            float stop = cast.Won ? 13.6f + 1.0f * Dice(i, 77) : 15.2f + 1.9f * Dice(i, 77); bool fallen = false; if (!cast.Won) { float dies = Edge + 1.5f + 2.1f * Dice(i, 78); fallen = i % 5 != 0 && t > dies; if (fallen) { float since = t - dies; at = Leap(dies - born); at.X = Math.Max(at.X, stop); at.Y = Math.Max(0, at.Y - since * since * 2.4f); Blast(at + new Vector3(0, .1f, 0), .34f, since, i, .5f); if (since > .4f) continue; } else if (t > Burst + .35f) { float away = t - Burst - .35f; at.X += away * away * 1.6f; at.Y += MathF.Abs(MathF.Sin(away * 4 + i)) * .3f; } }
            if (at.X < stop) { at.X = stop; at.Y = 0; air0 = false; } bool flee = !cast.Won && !fallen && t > Burst + .35f; var way = new Vector3(flee ? 1 : -1, 0, (Dice(i, 79) - .5f) * .3f); const float size = 1.45f; Ship(ShipKind.Trooper, at, way, cast.Ours, 0, size, 0, seed: i);
            if (air0 && step < .5f && !fallen) Glow(Fleet.Glow.Fire, at + new Vector3(.12f, -.10f, 0), at + new Vector3(.01f, .005f, 0), .035f, new Color(.45f, .75f, 1, 0) * (1.5f * (1 - step * 2)), 0, i);
            // Fists of light towards the generators.
            float every = .42f, own = t + Dice(i, 81) * every, life = own % every / .16f; int shot = (int)(own / every); if (!fallen && !flee && life < 1 && t < Burst + .8f) Shot(at + new Vector3(-.05f, .07f, 0), new(13.9f, .2f + 1.6f * Dice(i, 82 + shot), lane * .4f + (Dice(i, 83 + shot) - .5f) * 2), life, .30f, .022f, Bright(cast.Mine) * 2.2f);
        }
        // The defenders stand in the gap.
        int m = low ? 22 : 56; for (int i = 0; i < m; i++)
        {
            var at = new Vector3(14.0f - .9f * Dice(i, 91), 0, (Dice(i, 92) - .5f) * 11); float dies = cast.Won ? Burst - 1.4f + 1.9f * Dice(i, 93) : 99; if (t > dies) { Blast(at + new Vector3(0, .08f, 0), .3f, t - dies, i, .5f); continue; }
            Ship(ShipKind.Trooper, at, Vector3.Right, cast.Foes, 0, 1.45f, seed: i); float every = .34f, own = t + Dice(i, 94) * every, life = own % every / .15f; int shot = (int)(own / every); if (life < 1) Shot(at + new Vector3(.05f, .07f, 0), new(17.5f + 2.5f * Dice(i, 95 + shot), .05f + .35f * Dice(i, 96 + shot), at.Z * .9f + (Dice(i, 97 + shot) - .5f) * 2), life, .30f, .024f, Bright(cast.Theirs) * (cast.Won ? 2f : 2.6f));
        }
        // Shells of the big guns between the leaping men.
        for (int i = 0; i < (low ? 9 : 24); i++) { float when = Edge + .3f + 3.2f * Dice(i, 101); if (cast.Won && when > Burst) continue; var at = new Vector3(16.2f + 4 * Dice(i, 102), .12f, (Dice(i, 103) - .5f) * 9); Shot(new(14.4f, 1.2f, at.Z * .3f), at, Part(t, when - .16f, .16f), .4f, .05f, Bright(cast.Theirs) * 2.6f); Blast(at, .45f + .4f * Dice(i, 104), t - when, i, .7f); if (i % 3 == 0) Plume(at, .30f, t - when, i, .5f, 2); }
    }
    /// <summary>The shield is down. Shuttles with the second wave come through where it was.</summary>
    void Second()
    {
        for (int i = 0; i < (low ? 8 : 20); i++)
        {
            float g = Part(t, Burst + .35f + 1.0f * Dice(i, 111), 2.6f); if (g <= 0) continue; float a = MathF.PI / 2 + (Dice(i, 112) - .5f) * 1.5f; var to = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * (5 + 8 * Dice(i, 113)); Vector3 On(float s) => new Vector3(24 + 10 * Dice(i, 114), 26, -16 + 26 * Dice(i, 115)).Lerp(to + new Vector3(0, 1.4f, 0), 1 - (1 - s) * (1 - s)); var p = On(g); var way = On(g + .02f) - p; way.Y *= .55f; Ship(i % 4 == 0 ? ShipKind.Shuttle : ShipKind.Assault, p, way, cast.Ours, 1.2f, 1.7f, seed: i);
        }
        Ship(ShipKind.Destroyer, new Vector3(-6, 30, -30).Lerp(new(4, 21, -20), MapGeo.Smooth(Burst, Burst + 2.4f, t)), new(.72f, -.10f, .55f), cast.Ours, .9f, .9f, seed: 8);
    }
    /// <summary>The attack is broken. A shuttle that came to fetch the last of them burns.</summary>
    void Broken()
    {
        float g = Part(t, Burst - .55f, 1.35f); if (g > 0 && g < 1) { Vector3 On(float s) => new(Mathf.Lerp(27, 17.4f, s), 10.5f * (1 - s * s) + .15f, Mathf.Lerp(-10, -2.2f, s)); var p = On(g); var way = On(g + .02f) - p; Ship(ShipKind.Assault, p, way, cast.Ours, .8f, 1.8f, 2.4f * g * g, .3f, 3); Glow(Fleet.Glow.Fire, p - way.Normalized() * 3.4f, p, .55f, Ember * 1.5f, 0, 5); for (int k = 0; k < 8; k++) { float s = g - k * .035f; if (s > 0) Glow(Fleet.Glow.Smoke, On(s) + new Vector3(0, .1f * k, 0), On(s) + new Vector3(0, .1f * k, 0), .35f + .12f * k, Smoke, .15f + .08f * k, k); } }
        var down = new Vector3(17.4f, .2f, -2.2f); Blast(down, 2.0f, t - Burst - .8f, 9, 1.1f); Plume(down, .8f, t - Burst - .9f, 9, 1, 2.6f);
    }
}
