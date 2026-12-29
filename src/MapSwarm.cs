using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The satellites, ferries and small stations that circle a busy world, as points of light. The planet hides those behind it. They move in the shader and cost one draw call.</summary>
public partial class MapSwarm : MeshInstance3D
{
    readonly ShaderMaterial skin = MapArt.Material("swarm", 2);
    /// <param name="span">For the boats around a station: how far out the innermost ones fly.</param>
    public MapSwarm(int count, float span = 0)
    {
        if (span > 0) { skin.SetShaderParameter(Param.Span, span); skin.SetShaderParameter("middle", Vector3.Zero); }
       
        Mesh = Make(count); MaterialOverride = skin; CastShadow = ShadowCastingSetting.Off; CustomAabb = new(new(-3, -3, -4), new(6, 6, 6));
    }
    /// <param name="amount">0 hides them, for the flat map.</param>
    public void Show(in Projection turn, Vector3 sun, float amount)
    {
        Visible = amount > .02f && !Settings.LowGraphics; if (!Visible) return;
        skin.SetShaderParameter(Param.CentreLon, (float)turn.Lon); skin.SetShaderParameter(Param.CentreLat, (float)turn.Lat); skin.SetShaderParameter(Param.Sun, sun); skin.SetShaderParameter(Param.Amount, amount);
    }

    public void Fly(Vector3 centre, float scale, Vector3 sun, float amount, float turned)
    {
        Visible = amount > .02f && !Settings.LowGraphics; Basis = MapBody.Unstretched(centre) * Basis.FromScale(Vector3.One * scale); Position = centre; skin.SetShaderParameter(Param.CentreLon, turned); skin.SetShaderParameter(Param.CentreLat, .3f); skin.SetShaderParameter(Param.Sun, sun); skin.SetShaderParameter(Param.Amount, amount);
    }

    static readonly Dictionary<int, ArrayMesh> made = [];
    /// <summary>One small square for each. Its corner is in the UV, its orbit in the vertex and the normal, its color and size in the color.</summary>
    static ArrayMesh Make(int count)
    {
        if (made.TryGetValue(count, out var kept)) return kept;
        var rng = new Random(count); float N() => (float)rng.NextDouble(); var v = new Vector3[count * 4]; var orbit = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var c = new Color[v.Length]; var ix = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            // Most follow a few busy lanes, and the rest go their own way.
            int lane = rng.Next(9); float high = lane < 6 ? 1.055f + .032f * lane + .006f * N() : 1.04f + .30f * N() * N(), lean = lane < 6 ? new[] { .10f, .62f, 1.15f, -.45f, -.95f, 1.52f }[lane] + .03f * (N() - .5f) : MathF.PI * (N() - .5f), node = lane < 6 ? lane * 1.9f : N() * MathF.Tau;
            var at = new Vector3(high, N() * MathF.Tau, (lane % 2 == 0 ? 1 : -1) * (.010f + .016f * N())); var way = new Vector3(lean, node, N());
            var tint = N() < .62f ? new Color(1, .80f, .52f) : N() < .7f ? new Color(.72f, .88f, 1) : new Color(1, .42f, .34f); tint.A = N() < .06f ? 1 : .25f + .35f * N();
            for (int k = 0; k < 4; k++) { v[i * 4 + k] = at; orbit[i * 4 + k] = way; uv[i * 4 + k] = new(k is 1 or 2 ? 1 : -1, k > 1 ? 1 : -1); c[i * 4 + k] = tint; }
            int o = i * 4, j = i * 6; ix[j] = o; ix[j + 1] = o + 1; ix[j + 2] = o + 2; ix[j + 3] = o; ix[j + 4] = o + 2; ix[j + 5] = o + 3;
        }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v; a[(int)Mesh.ArrayType.TexUV] = uv; a[(int)Mesh.ArrayType.Color] = c; a[(int)Mesh.ArrayType.Index] = ix;
        a[(int)Mesh.ArrayType.Custom0] = orbit.SelectMany(o => new[] { o.X, o.Y, o.Z }).ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); return made[count] = m;
    }
}
