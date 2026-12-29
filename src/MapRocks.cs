using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The rocks of the Belt around its two stations. There is no planet here, so they give the picture its depth: a few large ones close by, and a long band of them that runs away into the dark.
/// One unit is the smaller side of the free space at the distance of the stations.
/// </summary>
public partial class MapRocks : Node3D
{
    readonly ShaderMaterial skin = MapArt.Material("boulder"); double clock;

    /// <summary>The large ones, placed by hand so that they frame the stations and stay clear of the names: right, up, towards the player, and radius.</summary>
    static readonly (float X, float Y, float Z, float R)[] great =
    [
        (-.06f, .285f, -.55f, .050f), (.115f, .055f, -.30f, .021f), (-.66f, -.13f, .20f, .040f), (.66f, .33f, -.40f, .044f), (.60f, -.30f, .30f, .062f), (-.55f, .30f, -.60f, .036f),
        (.05f, -.31f, .10f, .030f), (-.105f, -.045f, -.20f, .013f), (.02f, .125f, -.15f, .010f), (.44f, .36f, -.20f, .014f), (.17f, -.17f, .05f, .012f), (-.40f, .40f, -.30f, .012f), (.27f, -.40f, .15f, .017f), (-.78f, .16f, -.10f, .019f), (.84f, .02f, -.10f, .024f),
    ];

    public MapRocks()
    {
        bool low = Settings.LowGraphics; var rng = new Random(29); float N() => (float)rng.NextDouble(); var sets = new List<(Transform3D At, Color Spin, Color Tint)>[4]; for (int i = 0; i < sets.Length; i++) sets[i] = [];
        void Add(int shape, Vector3 at, float r, bool fine)
        {
            var b = Basis.FromEuler(new(N() * 6, N() * 6, N() * 6)) * Basis.FromScale(new Vector3(1, .72f + .28f * N(), .62f + .3f * N()) * r); float t = .30f + .24f * N(); var tint = N() < .3f ? new Color(t * 1.10f, t * .92f, t * .78f) : new Color(t, t * .97f, t * .95f); tint.A = fine && !low ? 1 : 0;
            sets[shape].Add((new Transform3D(b, at), new Color(N(), N(), N(), N()), tint));
        }
        for (int i = 0; i < great.Length; i++) { var (x, y, z, r) = great[i]; Add(i % 3, new(x, y, z), r, true); }
        // The band rises from the lower left, close by, to the upper right, far away.
        for (int i = 0; i < (low ? 420 : 1500); i++)
        {
            float t = MathF.Pow(N(), .55f), wide = (N() + N() + N()) / 1.5f - 1, z = Mathf.Lerp(.1f, -9, t); var at = new Vector3(Mathf.Lerp(-1.15f, 2.4f, t) + wide * .20f + (N() - .5f) * 1.5f * (1 + t), Mathf.Lerp(-.62f, 1.05f, t) + wide * Mathf.Lerp(.20f, .34f, t) - .30f, z);
            Add(3, at, .0016f + .0085f * MathF.Pow(N(), 5), false);
        }
        for (int i = 0; i < sets.Length; i++) if (sets[i].Count > 0)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = Stone(i, i == 3 ? 1 : low ? 3 : 5), InstanceCount = sets[i].Count };
            for (int k = 0; k < sets[i].Count; k++) { mm.SetInstanceTransform(k, sets[i][k].At); mm.SetInstanceCustomData(k, sets[i][k].Spin); mm.SetInstanceColor(k, sets[i][k].Tint); }
            AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = skin, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-20, -20, -20), new(40, 40, 40)) });
        }
    }
    /// <param name="unit">The size of one unit at the place where this node stands.</param>
    public void Show(Vector3 at, float unit, Vector3 sun, float light, float dt)
    {
        Visible = light > .01f; if (!Visible) return; clock += dt; Position = at; Basis = MapBody.Unstretched(at) * Basis.FromScale(Vector3.One * unit); skin.SetShaderParameter(Param.Sun, sun); skin.SetShaderParameter(Param.Light, light); skin.SetShaderParameter("clock", (float)(clock % 4000));
    }

    static readonly ArrayMesh?[] made = new ArrayMesh?[4];
    /// <summary>A ball made of an even net of triangles, dented and stretched like a stone that was hit many times.</summary>
    static ArrayMesh Stone(int shape, int fine)
    {
        if (made[shape] is { } kept) return kept; var noise = new FastNoiseLite { Seed = 40 + shape, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = .75f, FractalOctaves = 3 }; var rng = new Random(shape * 7 + 3); Vector3 Any() => new Vector3((float)rng.NextDouble() - .5f, (float)rng.NextDouble() - .5f, (float)rng.NextDouble() - .5f).Normalized();
        var cuts = Enumerable.Range(0, 9).Select(_ => (Way: Any(), At: .74f + .18f * (float)rng.NextDouble())).ToArray(); var holes = Enumerable.Range(0, 7).Select(_ => (Way: Any(), Size: .22f + .34f * (float)rng.NextDouble())).ToArray();
        Vector3 Dent(Vector3 d)
        {
            // Flat sides where pieces broke off, bowls where something struck.
            float r = 1; foreach (var (way, at) in cuts) if (d.Dot(way) * r > at) r = Mathf.Lerp(r, at / d.Dot(way), .82f); foreach (var (way, size) in holes) { float q = d.DistanceTo(way) / size; if (q < 1.4f) r += size * (.20f * MathF.Exp(-(q - 1) * (q - 1) * 40) - .34f * MapGeo.Smooth(1, .2f, q)); }
            return d * (r + .16f * noise.GetNoise3Dv(d * 1.5f));
        }
        float g = (1 + MathF.Sqrt(5)) / 2; List<Vector3> v = [.. new Vector3[] { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) }.Select(p => p.Normalized())];
        int[] ix = [0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1];
        for (int k = 0; k < fine; k++)
        {
            var half = new Dictionary<(int, int), int>(); int Mid(int a, int b) { var key = a < b ? (a, b) : (b, a); if (!half.TryGetValue(key, out int m)) { half[key] = m = v.Count; v.Add(((v[a] + v[b]) / 2).Normalized()); } return m; }
            var next = new List<int>(ix.Length * 4); for (int i = 0; i < ix.Length; i += 3) { int a = ix[i], b = ix[i + 1], c = ix[i + 2], x = Mid(a, b), y = Mid(b, c), z = Mid(c, a); next.AddRange([a, x, z, b, y, x, c, z, y, x, y, z]); } ix = [.. next];
        }
        var at3 = v.Select(Dent).ToArray(); var n = new Vector3[at3.Length]; for (int i = 0; i < ix.Length; i += 3) { var f = (at3[ix[i + 1]] - at3[ix[i]]).Cross(at3[ix[i + 2]] - at3[ix[i]]); n[ix[i]] += f; n[ix[i + 1]] += f; n[ix[i + 2]] += f; } for (int i = 0; i < n.Length; i++) { n[i] = n[i].Normalized(); if (n[i].Dot(v[i]) < 0) n[i] = -n[i]; }
        // Godot draws the side on which the corners run clockwise.
        for (int i = 0; i < ix.Length; i += 3) (ix[i + 1], ix[i + 2]) = (ix[i + 2], ix[i + 1]);
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = at3; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Index] = ix; var m2 = new ArrayMesh(); m2.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return made[shape] = m2;
    }
}
