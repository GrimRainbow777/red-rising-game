using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// A short film of war with a stage and a camera of its own: an Iron Rain (WarRain.cs) or a battle between fleets (WarSpace.cs). While it runs, the map is not drawn.
/// Like everything in a replay it is worked out from the time alone: Show(t) gives the same picture whenever it is asked for, so a film can be cut off or looked at in any order.
/// One unit is a hundred meters. Up is away from the ground.
/// </summary>
public partial class War : Node3D
{
    /// <summary>What the film is about. Great is true if a moonBreaker leads the attack.</summary>
    public sealed record Cast(int Region, bool Rain, bool Won, Paint Ours, Paint Foes, Color Mine, Color Theirs, bool Great, int Seed);

    readonly Camera3D eye = new() { Near = .05f, Far = 4000, KeepAspect = Camera3D.KeepAspectEnum.Height }; readonly Fleet fleet = new(Settings.LowGraphics ? 1100 : 3600);
    readonly ShaderMaterial orbit = MapArt.Material("war_orbit", -100), sky = MapArt.Material("war_sky", -100), ground = MapArt.Material("war_ground"), dome = MapArt.Material("war_dome", 2);
    readonly MeshInstance3D space, clouds, land, shield; MapStation? station; Cast cast = null!; float t, focal = 1000; Transform3D cam = Transform3D.Identity, back = Transform3D.Identity; Vector3 sun = Vector3.Up; bool low; float glare = 1;   // how much an explosion blinds
    BodyLook world = null!; Color soil = new("8a5a40"), air = Colors.White; bool airless;
    /// <summary>A color that covers the picture for a moment, for example in a cloud. The map draws it, because it lies over everything.</summary>
    public Color Veil { get; private set; }
    /// <summary>Room for a scene before the Rain begins, such as a ceremony on the flagship: its length in seconds, and what draws a moment of it. There is none yet.</summary>
    public static (float Length, Action<War, float> Show)? Opening;
    /// <summary>How long the film runs, in seconds.</summary>
    public static float Length(bool rain, bool won) => rain ? (won ? 11.4f : 10.4f) + (Opening?.Length ?? 0) : won ? 7.6f : 7.2f;

    public War()
    {
        Visible = false; AddChild(eye); AddChild(fleet); MeshInstance3D Make(Node to, Mesh mesh, Material m) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, CustomAabb = new(new(-4000, -4000, -4000), new(8000, 8000, 8000)) }; to.AddChild(n); return n; }
        space = Make(eye, new QuadMesh { Size = new(2, 2) }, orbit); clouds = Make(eye, new QuadMesh { Size = new(2, 2) }, sky); land = Make(this, Land(), ground); shield = Make(this, Cap(), dome);
    }
    /// <summary>Fetches everything that a film about this province needs, in the background.</summary>
    public static bool Prepare(int region)
    {
        Ships.Preload(); var all = Pictures(region).ToList(); foreach (var p in all) MapArt.Get<Texture2D>(p); if (MapStation.Orbital(region)) MapStation.Preload([region]); return Ships.Ready && all.All(MapArt.Settled);
    }
    static bool Moon(int region) => Lore.Regions[region].Satellite && !MapStation.Orbital(region);
    static BodyLook Look(int region) => Moon(region) && MapArt.Moon(region) is { } m ? m : MapArt.Of(Lore.Regions[region].World);
    static string Skin(int region) => Moon(region) ? MapArt.Path(Look(region).Art + "_albedo.webp") : MapArt.SmallPath(Look(region).Art);
    static IEnumerable<string> Pictures(int region)
    {
        yield return Skin(region); yield return MapArt.Path("stars.webp"); if (Look(region).Clouds > 0) yield return MapArt.Path(Look(region).Art + "_clouds.webp"); if (Moon(region)) yield return MapArt.SmallPath(MapArt.Of(Lore.Regions[region].World).Art);
    }

    /// <summary>Sets the stage. Show has to be called in every frame from now on, and End at the end.</summary>
    public void Begin(Cast what)
    {
        cast = what; low = Settings.LowGraphics; int r = what.Region; var info = Lore.Regions[r]; world = Look(r); Visible = true; eye.MakeCurrent(); Veil = default; air = world.Air; airless = world.Halo < .5f; bool gas = world.Gas > 0;
        // The large picture of the world is there if the map has shown it.
        var skin = !Moon(r) ? MapArt.Have<Texture2D>(MapArt.Path(world.Art + "_albedo.webp")) ?? MapArt.Now<Texture2D>(Skin(r)) : MapArt.Now<Texture2D>(Skin(r)); soil = Under(MapArt.Now<Texture2D>(Skin(r)), info);
        orbit.SetShaderParameter("albedo", skin ?? MapArt.Plain(world.Air.Darkened(.4f))); orbit.SetShaderParameter(Param.Stars, MapArt.Now<Texture2D>(MapArt.Path("stars.webp")) ?? MapArt.Plain(Colors.Black)); orbit.SetShaderParameter("veil", MapArt.Have<Texture2D>(MapArt.Path(world.Art + "_clouds.webp")) ?? MapArt.Plain(new(.4f, .4f, .4f)));
        float lat = info.Satellite ? .35f : MapGeo.Rad(info.Lat), lon = info.Satellite ? r * 1.7f : MapGeo.Rad(info.Lon); var up = Projection.Unit(lat, lon); var east = Projection.Unit(0, lon + MathF.PI / 2); var north = up.Cross(east); orbit.SetShaderParameter(Param.Turn, new Basis(east, up, -north));
        orbit.SetShaderParameter("air", Tone(gas ? air : air.Lerp(new Color("7fb0ff"), .45f))); orbit.SetShaderParameter("dense", airless ? 0f : gas ? .8f : .95f); orbit.SetShaderParameter("lamps", gas ? 0f : info.World == World.Luna && !info.Satellite ? 1.4f : .55f); orbit.SetShaderParameter(Param.Gas, gas ? 1f : 0f); orbit.SetShaderParameter("fine", low ? 0 : 1);
        orbit.SetShaderParameter("giant", Moon(r) ? MapArt.Now<Texture2D>(MapArt.SmallPath(MapArt.Of(info.World).Art)) ?? MapArt.Plain(Colors.Black) : MapArt.Plain(Colors.Black)); orbit.SetShaderParameter("far_body", default(Vector4)); orbit.SetShaderParameter("burn", 0f); orbit.SetShaderParameter("dome", default(Vector4));
        if (MapStation.Orbital(r)) AddChild(station = MapStation.Of(r)); if (what.Rain) RainStage(); else SpaceStage();
    }
    public void End() { Visible = false; Veil = default; station?.QueueFree(); station = null; space.Visible = clouds.Visible = land.Visible = shield.Visible = false; fleet.Clear(); fleet.Send(); }

    /// <summary>The picture of a moment.</summary>
    public void Show(float at)
    {
        if (cast.Rain && Opening is { } first) { if (at < first.Length) { first.Show(this, at); fleet.Send(); return; } at -= first.Length; }
        t = at; Veil = default; glare = 1; if (cast.Rain) RainShow(); else SpaceShow(); fleet.Send();
    }

    // ------------------------------------------------------------ the camera

    /// <summary>Points the camera. Everything that is drawn afterwards is seen from there.</summary>
    /// <param name="wide">The angle from the top of the picture to its bottom, in degrees.</param>
    /// <param name="shake">How much the hand that holds it trembles.</param>
    void Film(Vector3 from, Vector3 at, float wide, float roll = 0, float shake = 0)
    {
        var way = (at - from).Normalized(); way = (way + new Vector3(Drift(t * 1.3f), Drift(t * 1.1f + 40), Drift(t * 1.2f + 80)) * .006f + new Vector3(Drift(t * 23), Drift(t * 27 + 9), Drift(t * 25 + 17)) * (.022f * shake)).Normalized(); var side = way.Cross(Vector3.Up).Normalized();
        var b = new Basis(side, side.Cross(way), -way) * new Basis(Vector3.Back, roll + Drift(t * 19 + 5) * .010f * shake); cam = new(b, from); back = cam.AffineInverse(); eye.Transform = cam; eye.Fov = wide; var view = GetViewport().GetVisibleRect().Size; focal = view.Y / 2 / MathF.Tan(MapGeo.Rad(wide) / 2); fleet.Transform = cam; fleet.Clear(); fleet.Focal = focal;
        float tall = MathF.Tan(MapGeo.Rad(wide) / 2); var span = new Vector2(tall * view.X / view.Y, tall); foreach (var n in new[] { space, clouds }) { n.Position = new(0, 0, -3600); n.Scale = new(span.X * 3600, span.Y * 3600, 1); } foreach (var m in new[] { orbit, sky }) { m.SetShaderParameter("look", b); m.SetShaderParameter(Param.Span, span); }
    }
    /// <summary>Soft noise from -1 to 1.</summary>
    static float Drift(float x) { float i = MathF.Floor(x), f = x - i; f = f * f * (3 - 2 * f); return Mathf.Lerp(Dice((int)i, 3), Dice((int)i + 1, 3), f) * 2 - 1; }
    static float Dice(int a, int b = 0) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffffff) / 16777216f; }
    static Vector3 Dice3(int a, int b) => new(Dice(a, b) * 2 - 1, Dice(a, b + 1) * 2 - 1, Dice(a, b + 2) * 2 - 1);
    /// <summary>A curve from a to c that bends towards b.</summary>
    static Vector3 Bow(Vector3 a, Vector3 b, Vector3 c, float u) => a.Lerp(b, u).Lerp(b.Lerp(c, u), u);
    static float Part(float t, float from, float length) => (t - from) / length;
    /// <summary>From 0 to 1 at an even speed, but with a soft start and a soft end.</summary>
    static float Ride(float u, float soft = .3f) { u = Math.Clamp(u, 0, 1); return Mathf.Lerp(u, MapGeo.Smooth(0, 1, u), soft); }

    // ------------------------------------------------------------ the stage

    static Vector3 Tone(Color c) { c = c.SrgbToLinear(); return new(c.R, c.G, c.B); }
    static Color Bright(Color c, float white = .25f) => c.SrgbToLinear().Lerp(Colors.White, white).Alpha(0);
    /// <summary>The color of the ground where the province lies.</summary>
    static Color Under(Texture2D? map, RegionInfo at)
    {
        if (map?.GetImage() is not { } i || i.IsEmpty()) return new("8a5a40"); if (i.IsCompressed()) i.Decompress(); int w = i.GetWidth(), h = i.GetHeight(), x = (int)((at.Lon / 360f + .5f) * w), y = (int)((.5f - at.Lat / 180f) * h); var sum = new Vector3();
        for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) { var c = i.GetPixel(((x + a * w / 180) % w + w) % w, Math.Clamp(y + b * h / 90, 0, h - 1)); sum += new Vector3(c.R, c.G, c.B); } sum /= 25; return new(sum.X, sum.Y, sum.Z);
    }
    /// <summary>A square of land that is finer in the middle.</summary>
    static ArrayMesh Land()
    {
        const int n = 150; var v = new Vector3[(n + 1) * (n + 1)]; var ix = new int[n * n * 6]; float Wide(int i) { float u = i * 2f / n - 1; return (u * .35f + u * u * u * .65f) * 170; }
        for (int y = 0, i = 0; y <= n; y++) for (int x = 0; x <= n; x++, i++) v[i] = new(Wide(x), 0, Wide(y));
        for (int y = 0, i = 0; y < n; y++) for (int x = 0; x < n; x++) { int a = y * (n + 1) + x, b = a + n + 1; ix[i++] = a; ix[i++] = a + 1; ix[i++] = b; ix[i++] = a + 1; ix[i++] = b + 1; ix[i++] = b; }
        return Mesh(v, null, ix);
    }
    /// <summary>The shield: a flat bubble with a radius of 1 whose edge is at height 0.</summary>
    static ArrayMesh Cap()
    {
        const int n = 96, h = 24; var v = new Vector3[(n + 1) * (h + 1)]; var nor = new Vector3[v.Length]; var ix = new int[n * h * 6];
        for (int y = 0, i = 0; y <= h; y++) for (int x = 0; x <= n; x++, i++) { float a = x * MathF.Tau / n, b = MathF.PI / 2 * y / h; var (s, c) = MathF.SinCos(a); var (sb, cb) = MathF.SinCos(b); float r = MathF.Pow(Math.Max(cb, 0), .82f); v[i] = new(s * r, sb * Tall, c * r); nor[i] = new Vector3(s * cb, sb / Tall, c * cb).Normalized(); }
        for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < n; x++) { int a = y * (n + 1) + x, b = a + n + 1; ix[i++] = a; ix[i++] = a + 1; ix[i++] = b; ix[i++] = a + 1; ix[i++] = b + 1; ix[i++] = b; }
        return Mesh(v, nor, ix);
    }
    const float Tall = .52f;
    static ArrayMesh Mesh(Vector3[] v, Vector3[]? n, int[] ix) { var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = v; if (n != null) a[(int)Godot.Mesh.ArrayType.Normal] = n; a[(int)Godot.Mesh.ArrayType.Index] = ix; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a); return m; }

    /// <summary>The light on ships, in the space of the scene.</summary>
    void Shine(Vector3 from, Color tint, Color below, Color haze = default) { sun = from.Normalized(); fleet.Shine(back.Basis * sun, below, back.Basis * Vector3.Down, tint, haze); }
    void Orbit(float radius, float high, float covered) { space.Visible = true; clouds.Visible = land.Visible = shield.Visible = false; orbit.SetShaderParameter(Param.Eye, (cam.Origin + new Vector3(0, radius + high, 0)) / radius); orbit.SetShaderParameter(Param.Sun, sun); orbit.SetShaderParameter("covered", airless ? 0 : covered); }

    // ------------------------------------------------------------ what moves

    /// <param name="scale">Compared with its true size.</param>
    void Ship(ShipKind k, Vector3 at, Vector3 ahead, Paint paint, float power = .5f, float scale = 1, float bank = 0, float lit = 1, int seed = 0, Paint? taken = null, float over = 0)
    {
        var up = Vector3.Up; if (Math.Abs(ahead.Normalized().Y) > .97f) up = Vector3.Forward; if (bank != 0) up = up.Rotated(ahead.Normalized(), bank);
        fleet.Ship(k, back * at, back.Basis * ahead, back.Basis * up, Ships.Size(k) * scale, paint, power, lit, taken, over, .1f + .8f * Dice(seed, 77));
    }
    /// <summary>Something that stands on the ground and is so many units high or wide.</summary>
    void Stand(ShipKind k, Vector3 at, float yaw, float size, Paint paint, float lit = 1, int seed = 0) => fleet.Ship(k, back * at, back.Basis * new Vector3(-MathF.Sin(yaw), 0, -MathF.Cos(yaw)), back.Basis * Vector3.Up, size, paint, 0, lit, seed: .1f + .8f * Dice(seed, 77));
    void Glow(Fleet.Glow kind, Vector3 a, Vector3 b, float wide, Color tint, float life = 0, float seed = 0) => fleet.Light(kind, back * a, back * b, wide, tint, life, seed);
    void Spot(Vector3 at, float wide, Color tint) => Glow(Fleet.Glow.Star, at, at, wide, tint);
    /// <summary>A shot that runs from a to b and is a part of the way long.</summary>
    void Shot(Vector3 a, Vector3 b, float life, float part, float wide, Color tint) { if (life is > 0 and < 1) Glow(Fleet.Glow.Beam, a.Lerp(b, Math.Max(0, life * (1 + part) - part)), a.Lerp(b, Math.Min(1, life * (1 + part))), wide, tint); }
    static readonly Color Flame = new(1, .50f, .16f), Ember = new(1, .36f, .08f, 0), Cold = new(.50f, .74f, 1, 0), Smoke = new(.075f, .062f, .056f, .85f), Flak = new(.34f, .33f, .33f, .55f);
    /// <summary>An explosion with its flash. Age is in seconds.</summary>
    void Blast(Vector3 at, float size, float age, int seed, float length = .9f)
    {
        // One that goes off in the face of the player must not blind them.
        float life = age / length, clear = MapGeo.Smooth(size * 1.2f, size * 6.5f, at.DistanceTo(cam.Origin)); if (life is <= 0 or >= 1 || clear <= .02f) return; Glow(Fleet.Glow.Blast, at, at, size, Flame * (clear * glare), life, seed); if (life < .35f) Spot(at, size * 2.6f, new Color(1, .60f, .28f, 0) * (1.3f * glare * clear * clear * MathF.Pow(1 - life / .35f, 2)));
    }
    /// <summary>A column of smoke that climbs and leans with the wind.</summary>
    void Plume(Vector3 at, float size, float age, int seed, float fire = 1, float length = 4)
    {
        if (age <= 0) return; int n = low ? 2 : 5; for (int i = 0; i < n; i++) { float life = (age / length + i / (float)n) % 1; if (age < life * length) continue; var c = at + new Vector3(life * life * 1.4f, life * 3.2f + .2f, life * .4f) * size; Glow(Fleet.Glow.Smoke, c, c, size * (.45f + 1.5f * life), Smoke, .1f + life * .85f, seed + i * 3); }
        if (fire > 0) Spot(at + new Vector3(0, size * .25f, 0), size * 1.1f, new Color(1, .36f, .08f, 0) * (fire * (.75f + .25f * MathF.Sin(t * 17 + seed)) * MapGeo.Smooth(0, .2f, age)));
    }
}
