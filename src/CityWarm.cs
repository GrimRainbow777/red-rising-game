using Godot;

namespace RedRising;

/// <summary>
/// The first time that a graphics card meets the shaders of the cities it needs a second or two to learn them, with the simple renderer ten, and whoever draws with them has to wait for that. So one triangle of every kind that cities are made of goes ahead.
/// The full renderer learns in the background: while the player still looks at the map, the triangles are put into the world of the cities, where nobody sees them. The simple renderer learns only by drawing, so there they are drawn behind the clouds of the
/// first dive, one in each frame. That takes as long as before, but the picture never stands still for all of it.
/// </summary>
public partial class CityWarm(SubViewport view, bool low) : Node3D
{
    /// <summary>What cities are made of: the shader, and what the corners of its meshes carry, in the numbers of Mesh.ArrayFormat, for single things and for crowds. "city forms" in Dev.cs says what is missing here.</summary>
    static readonly (string Look, long[] One, long[] Many, bool Casts)[] kinds =
    [
        ("sky", [Card], [], false), ("wall", [Full, Packed], [Packed, Full], true), ("ground", [Bare], [], true), ("pool", [], [Packed], true), ("glass", [0x1037], [Packed], true), ("leaf", [], [Packed], true), ("flag", [], [Packed, Full], true), ("ship", [Packed], [], true),
        ("figure", [], [Full, Packed], false), ("move", [], [Packed, Full], false), ("water", [Card, Bare], [], false), ("glow", [], [Card], false), ("smoke", [], [Card], false), ("drift", [Card], [Card], false),
        ("haze", [Bare], [], false), ("lanes", [0x101f], [], false), ("silk", [0x1037], [], false), ("mark", [0x17], [], false),
    ];
    const long Full = 0x103f, Packed = 0x2000103f, Bare = 0x1007, Card = 0x1017;
    static string File(string look) => look == "ship" ? "ship" : "town_" + look;
    public static bool Knows4Test(string shader, long form, bool many) => kinds.Any(k => shader == File(k.Look) && (many ? k.Many : k.One).Contains(form));

    /// <summary>The materials stay in memory, or the card would forget what it has learned.</summary>
    static readonly List<Material> known = []; static bool begun; public static readonly bool Simple = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
    /// <summary>Only the first world of the game needs it.</summary>
    public static CityWarm? First(SubViewport view, bool low) { if (begun || MapArt.Soft) return null; begun = true; var w = new CityWarm(view, low); view.AddChild(w); return w; }
    readonly Queue<Func<GeometryInstance3D>> next = new(); int frames; public bool Done { get; private set; }

    public override void _Ready()
    {
        foreach (var (look, one, many, casts) in kinds)
        {
            var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://assets/shaders/{File(look)}.gdshader") }; known.Add(m);
            void Put(Func<GeometryInstance3D> make) => next.Enqueue(() => { var g = make(); g.MaterialOverride = m; g.CastShadow = casts ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off; g.ExtraCullMargin = 1000; return g; });
            foreach (var f in one) Put(() => new MeshInstance3D { Mesh = Triangle(f) });
            foreach (var f in many) Put(() => { var all = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = Triangle(f), InstanceCount = 1 }; all.SetInstanceTransform(0, Transform3D.Identity); return new MultiMeshInstance3D { Multimesh = all }; });
        }
        // The same light and air as over the cities, because they decide what the card has to learn.
        AddChild(new Camera3D { Position = new(0, 0, 4), Current = true }); AddChild(CitySky.Lamp(low)); AddChild(new WorldEnvironment { Environment = CitySky.Air(!low) }); view.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
    }
    public override void _Process(double delta)
    {
        if (Done) return; frames++;
        if (Simple) { if (next.TryDequeue(out var one)) AddChild(one()); else { view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; End(); } return; }
        // Three pictures of nothing tell the engine what kind of pictures it will have to draw. From then on it prepares whatever arrives, and draws none of it.
        if (frames == 3) { view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; foreach (var c in GetChildren()) c.QueueFree(); } if (frames < 5 || frames % 3 > 0 && !hurry) return;
        if (next.TryDequeue(out var g)) AddChild(g()); else End();
    }
    /// <summary>The player dives to a city, or breaks that off.</summary>
    public void Dive(bool on) { if (Done) return; hurry = on; if (!Simple) return; SetProcess(on); view.RenderTargetUpdateMode = on ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; } bool hurry;
    /// <summary>A match that ends too early leaves the rest to the next one.</summary>
    public override void _ExitTree() { if (!Done) begun = false; }
    void End() { Done = true; QueueFree(); }

    static ArrayMesh Triangle(long form)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); Vector3[] v = [new(0, 0, 0), new(1, 0, 0), new(0, 1, 0)]; Vector2[] uv = [new(0, 0), new(1, 0), new(0, 1)]; bool Has(Mesh.ArrayFormat f) => (form & (long)f) != 0;
        a[(int)Mesh.ArrayType.Vertex] = v; a[(int)Mesh.ArrayType.Normal] = new Vector3[] { Vector3.Back, Vector3.Back, Vector3.Back }; if (Has(Mesh.ArrayFormat.FormatTangent)) a[(int)Mesh.ArrayType.Tangent] = new float[] { 1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1 };
        if (Has(Mesh.ArrayFormat.FormatColor)) a[(int)Mesh.ArrayType.Color] = new[] { Colors.White, Colors.White, Colors.White }; if (Has(Mesh.ArrayFormat.FormatTexUV)) a[(int)Mesh.ArrayType.TexUV] = uv; if (Has(Mesh.ArrayFormat.FormatTexUV2)) a[(int)Mesh.ArrayType.TexUV2] = uv; if (Has(Mesh.ArrayFormat.FormatIndex)) a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2 };
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, flags: (Mesh.ArrayFormat)form & Mesh.ArrayFormat.FlagCompressAttributes); return m;
    }
}
