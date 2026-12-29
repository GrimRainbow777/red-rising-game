using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>A planet or moon in 3D: its surface, the glow of its air, and rings or clouds if it has them. Its origin is the point that faces the camera.</summary>
public partial class MapBody : Node3D
{
    public readonly BodyLook Look; public readonly ShaderMaterial Skin;
    readonly ShaderMaterial? glow, veil, disc; readonly MeshInstance3D? glowMesh, veilMesh; readonly MeshInstance3D? rings; readonly MapSwarm? swarm;
    readonly string art; bool hasArt, hasNormal, lived; readonly bool moon, globe;
    public float Light = 1, Dim = 1, Hover, Halo = 1;
    /// <summary>Turns the globe under the camera, in radians. Bend is explained in Projection.</summary>
    public Projection Turn = new() { Bend = 1 };

    /// <param name="skin">The surface shader. "globe" is the map itself, "body" is for everything else.</param>
    public MapBody(BodyLook look, string skin = "body", bool fine = false, bool moon = false)
    {
        Look = look; this.moon = moon; globe = skin == "globe"; Skin = MapArt.Material(skin); art = moon ? MapArt.Path(look.Art + "_albedo.webp") : MapArt.SmallPath(look.Art);
        AddChild(new MeshInstance3D { Mesh = Grid(fine), MaterialOverride = Skin, CustomAabb = Huge, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Breathe(Skin); Skin.SetShaderParameter(globe ? "albedo_small" : "albedo", MapArt.Plain(look.Air.Darkened(.45f)));
        if (globe) { Skin.SetShaderParameter(Param.Coarse, look.Coarse); foreach (var (slot, file) in new[] { ("coat_bare", look.Coat), ("coat_green", "flora"), ("coat_sea", "sea"), ("coat_city", "streets") }) Skin.SetShaderParameter(slot, MapArt.Now<Texture2D>(MapArt.Path($"detail/{file}.webp")) ?? MapArt.Plain(new(.5f, .5f, .5f, .5f))); }
        else { Skin.SetShaderParameter(Param.Gas, look.Gas); Skin.SetShaderParameter(Param.Ice, look.Ice); if (look.Art == "jupiter") Skin.SetShaderParameter("storm", new Vector4(62f / 360 + .5f, (90 + 22.3f) / 180, 9.4f / 360 / MathF.Cos(MapGeo.Rad(22.3f)), 5.6f / 180)); }
        Skin.SetShaderParameter(Param.LampDay, globe || look.Lamps > .5f ? look.Lamps : 0);
        if (globe && look.Domes.Length > 0) { Skin.SetShaderParameter(Param.DomeCount, look.Domes.Length); Skin.SetShaderParameter(Param.Domes, look.Domes.Select(d => { var u = Projection.Unit(MapGeo.Rad(d.Lat), MapGeo.Rad(d.Lon)); return new Vector4(u.X, u.Y, u.Z, MapGeo.Rad(d.Size)); }).ToArray()); }
        if (globe && look.Swarm > 0) AddChild(swarm = new MapSwarm(look.Swarm));
        if (look.Halo > 0)
        {
            glow = MapArt.Material("halo", -1); Breathe(glow);
            AddChild(glowMesh = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * (2 + 15 * look.High) }, MaterialOverride = glow, Position = new(0, 0, -1), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        if (look.Clouds > 0)
        {
            veil = MapArt.Material("clouds", 1); Breathe(veil); if (look.Art == "venus") veil.SetShaderParameter(Param.Tint, new Color("fff0d8")); if (look.Art == "mars") veil.SetShaderParameter(Param.Tint, new Color("fff2e8"));
            AddChild(veilMesh = new MeshInstance3D { Mesh = Grid(fine), MaterialOverride = veil, CustomAabb = Huge, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        if (look.Art == "saturn")
        {
            disc = MapArt.Material("rings", 1); AddChild(rings = new MeshInstance3D { Mesh = Annulus(), MaterialOverride = disc, Position = new(0, 0, -1), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            Skin.SetShaderParameter(Param.RingSize, RingSize);
        }
    }
    void Breathe(ShaderMaterial m) { m.SetShaderParameter(Param.AirFine, Look.Fine); m.SetShaderParameter(Param.AirDust, Look.Dust); m.SetShaderParameter(Param.AirHigh, Look.High); }
    static readonly Vector2 RingSize = new(1.24f, 2.27f);
    static readonly Aabb Huge = new(new(-8, -8, -8), new(16, 16, 16));

    /// <summary>Stands the planet at a point seen by the camera. It is slanted a little to cancel the stretch that perspective gives to everything away from the middle, so it always looks round.</summary>
    public void Stand(Vector3 centre, float scale, Transform3D cam)
    {
        var slant = Unstretched(centre); Basis = cam.Basis * slant * new Basis(Vector3.Back, Look.Roll) * Basis.FromScale(Vector3.One * scale); Position = cam * (centre + slant.Z * scale); away = -centre.Z / scale;
    }
    public static Basis Unstretched(Vector3 c) => new(Vector3.Right, Vector3.Up, new(c.X / c.Z, c.Y / c.Z, 1));
    float away = MapGeo.Away;

    float cloudsIn;
    /// <summary>Sends everything to the shaders. The sun is given in the space of the camera.</summary>
    /// <param name="flat">0 for a globe, 1 for a flat map.</param>
    public void Show(Vector3 sun, float dt, float flat = 0, float clouds = 1)
    {
        if (!hasArt && MapArt.Get<Texture2D>(art) is { } a) { hasArt = true; Skin.SetShaderParameter(globe ? "albedo_small" : "albedo", a); if (disc != null && MapArt.Now<Texture2D>(MapArt.Path("saturn_rings.png")) is { } r) { disc.SetShaderParameter(Param.RingTex, r); Skin.SetShaderParameter(Param.RingTex, r); } }
        if (moon && !hasNormal && MapArt.Get<Texture2D>(MapArt.Path(Look.Art + "_normal.webp")) is { } n) { hasNormal = true; Skin.SetShaderParameter(Param.Normals, n); Skin.SetShaderParameter(Param.Relief, Look.Relief); }
        // The seas and cities of a distant world show once somebody has loaded their picture.
        if (!globe && !moon && !lived && Look.Gas == 0 && MapArt.Have<Texture2D>(MapArt.Path(Look.Art + "_fields.png")) is { } f) { lived = true; Skin.SetShaderParameter(Param.Fields, f); Skin.SetShaderParameter(Param.Lived, 1f); }
        var e = new Vector3(0, 0, away - 1); var s = new Basis(Vector3.Back, -Look.Roll) * sun;
        Skin.SetShaderParameter(Param.Bend, (float)Turn.Bend); Skin.SetShaderParameter(Param.CentreLon, (float)(Turn.Lon / Math.Tau) + .5f + Look.Face / 360); Skin.SetShaderParameter(Param.CentreLat, (float)Turn.Lat);
        Skin.SetShaderParameter(Param.Tall, (float)Math.Max(Turn.Tall, 1)); Skin.SetShaderParameter(Param.Eye, e); Skin.SetShaderParameter(Param.Sun, s);
        if (!globe) { Skin.SetShaderParameter(Param.Light, Light); Skin.SetShaderParameter(Param.Dim, Dim); Skin.SetShaderParameter(Param.Hover, Hover); }
        swarm?.Show(Turn, s, Dim * (1 - flat));
        if (glow != null)
        {
            glow.SetShaderParameter(Param.Eye, e); glow.SetShaderParameter(Param.Sun, s);
            glow.SetShaderParameter(Param.Amount, Look.Halo * Halo * Dim * (1 - flat) * (1 + Hover * .8f)); glowMesh!.Visible = flat < .98f;
        }
        if (veil != null)
        {
            if (!hasClouds && MapArt.Get<Texture2D>(MapArt.Path(Look.Art + "_clouds.webp")) is { } c) { hasClouds = true; veil.SetShaderParameter(Param.Clouds, c); if (globe) Skin.SetShaderParameter(Param.Clouds, c); }
            cloudsIn = MapGeo.Damp(cloudsIn, hasClouds ? 1 : 0, 3, dt); float amount = Look.Clouds * cloudsIn * clouds * (1 - flat) * Dim, shift = (float)(Time.GetTicksMsec() % 2400000 / 2400000.0);
            veilMesh!.Visible = amount > .003f; veil.SetShaderParameter(Param.Amount, amount); veil.SetShaderParameter(Param.Shift, shift);
            veil.SetShaderParameter(Param.Bend, (float)Turn.Bend); veil.SetShaderParameter(Param.CentreLon, (float)(Turn.Lon / Math.Tau) + .5f); veil.SetShaderParameter(Param.CentreLat, (float)Turn.Lat); veil.SetShaderParameter(Param.Tall, (float)Math.Max(Turn.Tall, 1)); veil.SetShaderParameter(Param.Eye, e); veil.SetShaderParameter(Param.Sun, s);
            if (globe) { Skin.SetShaderParameter(Param.CloudAmount, amount); Skin.SetShaderParameter(Param.CloudShift, shift); }
        }
        if (disc != null)
        {
            var tilt = Basis.FromEuler(new Vector3((float)Turn.Lat, 0, 0)); rings!.Basis = tilt;
            Skin.SetShaderParameter(Param.RingUp, tilt.Y); disc.SetShaderParameter(Param.Sun, tilt.Transposed() * s); disc.SetShaderParameter(Param.Eye, tilt.Transposed() * (e + Vector3.Back)); disc.SetShaderParameter(Param.Light, Light); disc.SetShaderParameter(Param.Dim, Dim);
        }
    }
    bool hasClouds;

    static ArrayMesh? gridFine, gridCoarse, annulus;
    /// <summary>A grid over longitude and latitude. Only its UVs matter, because the shader places every point.</summary>
    static ArrayMesh Grid(bool fine)
    {
        ref var kept = ref fine ? ref gridFine : ref gridCoarse; if (kept != null) return kept;
        int w = fine ? 224 : 96, h = fine ? 112 : 48; var v = new Vector3[(w + 1) * (h + 1)]; var uv = new Vector2[v.Length]; var ix = new int[w * h * 6];
        for (int y = 0, i = 0; y <= h; y++) for (int x = 0; x <= w; x++, i++) { uv[i] = new((float)x / w, (float)y / h); v[i] = new(uv[i].X - .5f, .5f - uv[i].Y, 0); }
        for (int y = 0, i = 0; y < h; y++) for (int x = 0; x < w; x++) { int a = y * (w + 1) + x, b = a + w + 1; ix[i++] = a; ix[i++] = a + 1; ix[i++] = b; ix[i++] = a + 1; ix[i++] = b + 1; ix[i++] = b; }
        return kept = Build(v, uv, ix);
    }
    static ArrayMesh Annulus()
    {
        if (annulus != null) return annulus;
        const int n = 360; var v = new Vector3[(n + 1) * 2]; var uv = new Vector2[v.Length]; var ix = new int[n * 6];
        for (int i = 0; i <= n; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / n); v[i * 2] = new Vector3(s, 0, c) * (RingSize.X * .995f); v[i * 2 + 1] = new Vector3(s, 0, c) * (RingSize.Y * 1.005f); }
        for (int i = 0, k = 0; i < n; i++) { int a = i * 2; ix[k++] = a; ix[k++] = a + 1; ix[k++] = a + 2; ix[k++] = a + 1; ix[k++] = a + 3; ix[k++] = a + 2; }
        return annulus = Build(v, uv, ix);
    }
    static ArrayMesh Build(Vector3[] v, Vector2[] uv, int[] ix)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v; a[(int)Mesh.ArrayType.TexUV] = uv; a[(int)Mesh.ArrayType.Index] = ix;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
    }
}
