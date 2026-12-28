using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What a Vista shows. Lat and Lon are the place in the middle of the picture, and Sun is the direction of the light: right, up, towards the player.</summary>
/// <param name="Rise">How much of the picture the planet fills, from its lower edge.</param>
/// <param name="Shift">Moves the top of the planet sideways, as a part of the width.</param>
/// <param name="Wash">Tints the ground. Its alpha is the strength.</param>
public sealed record Scene(BodyLook Body, float Lat, float Lon, Vector3 Sun, float Rise = .74f, float Shift = 0, Color Wash = default, float Lamps = 0, float Dawn = 0, float Radius = 560)
{
    /// <summary>The land of a province, or the moon it is. A station shows its planet.</summary>
    public static Scene Over(int region, Vector3 sun) { var r = Lore.Regions[region]; return new(MapArt.Moon(region) ?? MapArt.Of(r.World), r.Satellite ? 10 : r.Lat, r.Satellite ? 0 : r.Lon, sun); }
    public static readonly Vector3 Day = new(-.45f, .5f, .74f), Low = new(-.85f, .4f, .12f), Night = new(.8f, .24f, -.46f), Behind = new(-.3f, .62f, -.5f), Eclipse = new(0, .62f, -1.05f);
}

/// <summary>A planet seen from close by, for the top of a dialog or for a whole screen.</summary>
public partial class Vista : ColorRect
{
    readonly ShaderMaterial look = MapArt.Material("vista"); readonly Scene? scene; Control? crest;
    /// <summary>The pictures of the last two bodies stay in memory. Otherwise the same planet would be read from the disk again for every question and every change of players.</summary>
    static readonly List<(string Art, List<Texture2D> Pictures)> lately = [];
    public Vista() { }
    public Vista(Scene s, float corner = 0, float fade = 0) : this(s.Body)
    {
        scene = s; look.SetShaderParameter("stars", GD.Load<Texture2D>(MapArt.Path("stars.webp")));
        foreach (var (k, v) in new (string, Variant)[] { ("sun", s.Sun.Normalized()), ("wash", s.Wash), ("lamps", s.Lamps), ("dawn", s.Dawn), ("corner", corner), ("fade", fade) }) look.SetShaderParameter(k, v);
    }
    /// <summary>A small globe without a sky around it. A whole list of them needs less memory than the large pictures of one world.</summary>
    public Vista(World w, int size) : this(MapArt.Of(w), false) { this.Min(size, size).Mid(); look.SetShaderParameter("space", 0f); look.SetShaderParameter("sun", new Vector3(-.5f, .45f, .74f).Normalized()); }
    Vista(BodyLook body, bool large = true)
    {
        this.Quiet(); Material = look; var held = new List<Texture2D>(); string Art(string part) => MapArt.Path($"{body.Art}_{part}");
        // Gas giants have no hills and no cities.
        void Load(string name, string path, Color plain) { var t = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : MapArt.Plain(plain); held.Add(t); look.SetShaderParameter(name, t); }
        Load("albedo", large ? Art("albedo.webp") : MapArt.SmallPath(body.Art), Colors.Gray); Load("normals", large ? Art("normal.webp") : "", new(.5f, .5f, 1)); Load("fields", large ? Art("fields.png") : "", Colors.Transparent);
        if (large) { lately.RemoveAll(l => l.Art == body.Art); lately.Add((body.Art, held)); if (lately.Count > 2) lately.RemoveAt(0); }
        look.SetShaderParameter("air", body.Air); look.SetShaderParameter("haze", body.Haze); look.SetShaderParameter("relief", body.Relief); Resized += Place;
    }
    /// <summary>Raises the planet, wherever the layout puts this control, until the sun comes up from behind it.</summary>
    public Vista Behind(Control emblem, Control card) { crest = emblem; card.ItemRectChanged += Place; return this; }
    void Place()
    {
        look.SetShaderParameter("size", Size);
        if (scene is not { } s) { look.SetShaderParameter("at", Size / 2); look.SetShaderParameter("radius", Size.Y * .43f); return; }
        float rise = crest == null ? s.Rise : 1 - (crest.GlobalPosition.Y + crest.Size.Y * .2f - GlobalPosition.Y) / Math.Max(1, Size.Y);
        // The middle of the planet lies below the picture, so turn it until the wanted place is in view.
        float r = s.Radius * Math.Max(1, Size.X / 1000); var at = new Vector2(Size.X * (.5f + s.Shift), Size.Y * (1 - rise) + r); float up = Mathf.Clamp((at.Y - Size.Y * (1 - rise * .55f)) / r, -1, 1);
        look.SetShaderParameter("at", at); look.SetShaderParameter("radius", r); look.SetShaderParameter("look", new Vector2(s.Lon / 360, Mathf.DegToRad(s.Lat) - Mathf.Asin(up)));
    }
}
