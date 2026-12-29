using Godot;

namespace RedRising;

/// <summary>The background: the Milky Way, and sharp single stars in front of it. It has its own wide view, so it does not grow when the player zooms in on a planet.</summary>
public partial class MapSky : Node3D
{
    const float Depth = 380, Wide = .78f;
    readonly MeshInstance3D back, points; readonly ShaderMaterial far = MapArt.Material("sky", -100), near = MapArt.Material("starpoints", -99); bool loaded;
    public MapSky()
    {
        far.SetShaderParameter(Param.Stars, MapArt.Plain(new("04060c")));
        AddChild(back = new MeshInstance3D { Mesh = new QuadMesh { Size = new(2, 2) }, MaterialOverride = far, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(points = new MeshInstance3D { Mesh = Stars(1700), MaterialOverride = near, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-2, -2, -2), new(4, 4, 4)) });
    }
    /// <summary>Turns the sky so that the Milky Way crosses the picture behind the worlds, with its bright middle at the upper left.</summary>
    static readonly Basis Hang = Hanging();
    static Basis Hanging()
    {
        static Vector3 Sky(float lat, float lon) => Projection.Unit(MapGeo.Rad(lat), MapGeo.Rad(lon)); var pole = Sky(38, -62); var core = pole.Cross(Sky(10, 20)).Normalized(); var along = pole.Cross(core);
        // What the camera of the menu looks at, and the line on which the band shall lie there.
        var cam = Basis.FromEuler(new(.25f, .7f, 0)); var line = (cam * new Vector3(-.86f, .50f, 0)).Normalized(); var ahead = cam * new Vector3(0, 0, -1);
        var far = core * MathF.Cos(.72f) - along * MathF.Sin(.72f); var way = core * MathF.Sin(.72f) + along * MathF.Cos(.72f);
        return new Basis(far, way, far.Cross(way)) * new Basis(ahead, line, ahead.Cross(line)).Transposed();
    }
    /// <param name="turn">From the camera to the sky.</param>
    public void Show(Lens lens, Basis turn, float light)
    {
        turn = Hang * turn;
        if (!loaded && MapArt.Get<Texture2D>(MapArt.Path("stars.webp")) is { } t) { loaded = true; far.SetShaderParameter(Param.Stars, t); }
        var half = lens.View / 2 / lens.Focal * Depth; var mid = lens.At(lens.View / 2, Depth); back.Position = points.Position = mid; back.Scale = new(half.X, half.Y, 1);
        // The points are placed by their shader, which gets the size of the far plane instead of a scale.
        points.Scale = Vector3.One; points.CustomAabb = new(new(-half.X, -half.Y, -1), new(half.X * 2, half.Y * 2, 2));
        var span = new Vector2(lens.View.X / lens.View.Y * Wide, Wide);
        far.SetShaderParameter(Param.Turn, turn); far.SetShaderParameter(Param.Span, span); far.SetShaderParameter(Param.Light, light); far.SetShaderParameter(Param.Grain, 2f / GetViewport().GetVisibleRect().Size.Y);
        near.SetShaderParameter(Param.Turn, turn.Transposed()); near.SetShaderParameter(Param.Span, span); near.SetShaderParameter(Param.Square, half); near.SetShaderParameter(Param.Grain, 2f / GetViewport().GetVisibleRect().Size.Y); near.SetShaderParameter(Param.Light, light);
    }
    static ArrayMesh Stars(int count)
    {
        var rng = new Random(7); var v = new Vector3[count * 4]; var uv = new Vector2[v.Length]; var c = new Color[v.Length]; var ix = new int[count * 6];
        Color[] tints = [new("ffffff"), new("dbe7ff"), new("b9d0ff"), new("a4c2ff"), new("fff0d6"), new("ffdcb4"), new("ffbe8c")];
        for (int i = 0; i < count; i++)
        {
            float y = (float)rng.NextDouble() * 2 - 1, a = (float)rng.NextDouble() * MathF.Tau, r = MathF.Sqrt(1 - y * y); var d = new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a));
            // As in the real sky, each step fainter has more than twice as many stars, so only a handful are truly bright.
            var tint = tints[rng.Next(tints.Length)]; tint.A = Math.Min(1, .13f * MathF.Pow(1 - (float)rng.NextDouble() * .9985f, -.33f));
            for (int k = 0; k < 4; k++) { v[i * 4 + k] = d; uv[i * 4 + k] = new(k is 1 or 2 ? 1 : 0, k > 1 ? 1 : 0); c[i * 4 + k] = tint; }
            int o = i * 4, j = i * 6; ix[j] = o; ix[j + 1] = o + 1; ix[j + 2] = o + 2; ix[j + 3] = o; ix[j + 4] = o + 2; ix[j + 5] = o + 3;
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.Color] = c; arr[(int)Mesh.ArrayType.Index] = ix;
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }
}
