using Godot;

namespace RedRising;

/// <summary>
/// The models that cities are built from, by name, with the materials they share. assets/city/KIT.md lists the names, sizes and masks.
/// Every model is one mesh in meters, with its origin on the ground and its front to +Z, made for MultiMesh.
/// </summary>
public static class CityKit
{
    static readonly string[] Groups = ["highborn", "midtown", "lowtown", "mines", "military", "worlds", "nature", "vehicles", "people", "banners", "famous1", "famous2", "famous3"];
    static readonly Dictionary<string, Mesh> meshes = []; static readonly Lock gate = new();
    public static ShaderMaterial Wall { get; } = Make("city_wall"); public static ShaderMaterial Traffic { get; } = Make("city_traffic");
    public static ShaderMaterial Glass { get; } = Make("city_glass"); public static ShaderMaterial Leaf { get; } = Make("city_leaf");
    public static ShaderMaterial Figure { get; } = Make("city_figure"); public static ShaderMaterial Flag { get; } = Make("city_flag");
    public static ShaderMaterial Glow { get; } = Make("city_glow");
    static ShaderMaterial[] All => [Wall, Traffic, Glass, Leaf, Figure, Flag, Glow];
    static ShaderMaterial Make(string name)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://assets/shaders/{name}.gdshader") };
        if (name is "city_wall" or "city_traffic") { m.SetShaderParameter("color_tex", GD.Load("res://assets/city/city_color.webp")); m.SetShaderParameter("data_tex", GD.Load("res://assets/city/city_data.webp")); }
        if (name == "city_leaf") m.SetShaderParameter("leaves", GD.Load("res://assets/city/leaves.webp"));
        if (name == "city_flag") m.SetShaderParameter("emblem", GD.Load("res://assets/city/emblem.png"));
        return m;
    }

    /// <summary>Loads every model. The first Get does it too, but this may run on another thread before the city opens.</summary>
    public static void Load()
    {
        lock (gate)
        {
            if (meshes.Count > 0) return;
            foreach (var group in Groups)
            {
                var root = GD.Load<PackedScene>($"res://assets/city/{group}.glb").Instantiate();
                foreach (var n in root.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
                {
                    for (int i = 0; i < n.Mesh.GetSurfaceCount(); i++) n.Mesh.SurfaceSetMaterial(i, n.Mesh.SurfaceGetMaterial(i).ResourceName switch { "glass" => Glass, "leaf" => Leaf, "flag" => Flag, "figure" => Figure, "glow" => Glow, _ => group == "vehicles" ? Traffic : Wall });
                    meshes[n.Name] = n.Mesh;
                }
                root.Free();
            }
        }
    }
    public static IEnumerable<string> Names { get { Load(); return meshes.Keys; } }
    public static Mesh Get(string name) { Load(); return meshes[name]; }
    /// <summary>The simple version for far away, or the model itself where it is simple already.</summary>
    public static Mesh Far(string name) { Load(); return meshes.GetValueOrDefault(name + "_far") ?? meshes[name]; }

    /// <summary>One draw call for each material of the model. custom and color are explained in KIT.md. reach is how far the shader may move an instance, for walkers and traffic.</summary>
    public static MultiMeshInstance3D Many(Mesh mesh, IReadOnlyList<Transform3D> at, Func<int, Godot.Color>? custom = null, Func<int, Godot.Color>? color = null, float reach = 0)
    {
        var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = custom != null, UseColors = color != null, Mesh = mesh, InstanceCount = at.Count };
        for (int i = 0; i < at.Count; i++) { m.SetInstanceTransform(i, at[i]); if (custom != null) m.SetInstanceCustomData(i, custom(i)); if (color != null) m.SetInstanceColor(i, color(i)); }
        var node = new MultiMeshInstance3D { Multimesh = m };
        if (reach > 0 && at.Count > 0) { var box = at[0] * mesh.GetAabb(); foreach (var t in at) box = box.Merge(t * mesh.GetAabb()); node.CustomAabb = box.Grow(reach); }
        return node;
    }

    static void Set(string name, Variant value) { foreach (var m in All) m.SetShaderParameter(name, value); }
    /// <summary>The color of whoever holds the city, and the emblem on the flags: white with alpha.</summary>
    public static void Owner(Godot.Color color, Texture2D? emblem = null) { Set("owner_color", color); if (emblem != null) Flag.SetShaderParameter("emblem", emblem); }
    /// <summary>0 by day, 1 by night. lit is the share of the windows with light.</summary>
    public static void Night(float night, float lit = .42f) { Set("night", night); Set("lit", lit); }
    /// <summary>How strongly lamps and shops light the ground and the lower floors by night. 1 is a normal street, 2 a market, 0 a blackout.</summary>
    public static void Street(float strength) => Set("street", strength);
    /// <summary>0 still air, 1 a breeze, 3 a storm.</summary>
    public static void Wind(float wind) => Set("wind", wind);
    /// <summary>Rooms behind the windows cost a little on every near wall. The Low graphics setting leaves them out.</summary>
    public static void Rooms(bool on) => Set("rooms", on ? 1f : 0f);

    static readonly Dictionary<string, Godot.Color[]> clothes = new()
    {
        ["Gold"] = [new("e2b548"), new("f3ead2"), new("7a1f1a")], ["Silver"] = [new("b9bfc8"), new("5d6673"), new("e3e6ea")], ["Copper"] = [new("b0693a"), new("7c4a2c"), new("d2a47c")],
        ["Blue"] = [new("2f5fa8"), new("1f3a66"), new("6d9ad2")], ["Gray"] = [new("6c7076"), new("4b4f55"), new("8a8e94")], ["Red"] = [new("a5402c"), new("6e2c22"), new("5b4a40")],
        ["Orange"] = [new("d0762c"), new("8a5a34"), new("5a4a3c")], ["Brown"] = [new("7a5638"), new("a08058"), new("4c3828")], ["White"] = [new("efece4"), new("dcd8cc"), new("f7f5f0")],
        ["Violet"] = [new("7a4aa0"), new("b07fc8"), new("49306a")], ["Pink"] = [new("d88aa4"), new("e8c0cc"), new("a85676")], ["Obsidian"] = [new("26282c"), new("3a3634"), new("55504a")],
    };
    /// <summary>Clothes for one person of a Color. n picks the piece, so that a crowd is not all alike.</summary>
    public static Godot.Color Clothes(string color, int n)
    {
        var set = clothes[color]; uint h = (uint)n * 2654435761u; var c = set[(h >> 8) % 5 is var k && k < 3 ? 0 : (int)k - 2]; float v = .82f + .36f * ((h >> 16) % 100) / 100f; return new(c.R * v, c.G * v, c.B * v);
    }
    /// <summary>Custom data of a walker: where on the way (0 to 1), how long the way is, and how fast. Speed 0 stands and looks around.</summary>
    public static Godot.Color Walk(float phase, float length, float speed, bool waves = false) => new(phase, length, speed, waves ? 1 : 0);
    /// <summary>Custom data of a vehicle: where on the lane (0 to 1), its length and the speed. paint 0 is the color of the owner, 1 to 7 are those of the street.</summary>
    public static Godot.Color Drive(float phase, float length, float speed, int paint = 0) => new(phase, length, speed, paint);
}
