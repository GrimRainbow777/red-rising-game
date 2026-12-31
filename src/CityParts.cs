using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>One model of the city kit: its full form, a simple one for far away, and its size in meters.</summary>
public sealed record Piece(Mesh Near, Mesh Far, Vector3 Size, int Triangles, int FarTriangles)
{
    /// <summary>People have a third form between the two, and their own shader.</summary>
    public Mesh? Mid { get; init; } public int MidTriangles { get; init; }
}

/// <summary>
/// The models that cities are made of. They come from assets/city/*.glb, where every name is one mesh and NAME_far its simple form. KIT.md lists them.
/// Loading happens on the thread that plans the city. Materials are shared by all models, so the hour and the owner are set in one place.
/// </summary>
public static class CityParts
{
    static readonly Dictionary<string, Piece> pieces = []; static readonly Lock gate = new(); static bool loaded;
    static readonly Dictionary<string, ShaderMaterial> looks = [];

    /// <summary>What the plan asks for, and the models that can serve. A name that is not listed here is a model itself.</summary>
    static readonly Dictionary<string, string[]> roles = new()
    {
        ["high_tower"] = ["spire_a", "spire_b", "spire_c", "spire_d"], ["high_hall"] = ["dome", "garden_terrace"], ["high_house"] = ["villa_a", "villa_b", "villa_c"], ["palace"] = ["palace_a", "palace_b"],
        ["mid_tower"] = ["tower_a", "tower_b", "tower_c", "tower_d", "tower_e", "tower_f"], ["mid_house"] = ["block_a", "block_b", "block_c", "block_d", "block_e", "block_f"],
        ["low_tower"] = ["stacks", "tenement_a", "tenement_b"], ["low_house"] = ["tenement_a", "tenement_b", "tenement_c", "tenement_d", "workshop_a"], ["works"] = ["workshop_a", "workshop_b", "workshop_c", "refinery"],
        ["clutter"] = ["pipes", "water_tank"], ["crops"] = ["farm_field"], ["tree_palm"] = ["palm"], ["tree_neat"] = ["cypress"], ["tree_tall"] = ["cypress", "tree_d"], ["tree_round"] = ["tree_a", "tree_b", "tree_c"], ["rock"] = ["rock_a", "rock_b", "rock_c", "rock_d"], ["boulder"] = ["rock_a", "rock_b", "rock_c"],
    };
    static string[] Serving(string role) => roles.TryGetValue(role, out var l) ? l : [role];
    public static string Any(string role, Random rng) { var l = Serving(role); return l[rng.Next(l.Length)]; }
    /// <summary>The model that covers a lot of this size best. The second best is taken now and then, so that no street repeats itself.</summary>
    public static string Fit(string role, float w, float d, Random rng)
    {
        string best = "", second = ""; float a = -1, b = -1;
        foreach (var n in Serving(role)) { var s = Size(n); float k = Math.Min(w / s.X, d / s.Z), sx = Math.Min(w / s.X, k * 1.3f), sz = Math.Min(d / s.Z, k * 1.3f), fill = sx * s.X * sz * s.Z / (w * d) - Math.Abs(MathF.Log(k)) * .35f + (float)rng.NextDouble() * .28f; if (fill > a) { (second, b) = (best, a); (best, a) = (n, fill); } else if (fill > b) (second, b) = (n, fill); }
        return second != "" && rng.NextDouble() < .35 ? second : best;
    }
    public static Vector3 Size(string piece) => Get(piece).Size;
    public static Piece Get(string piece) => pieces.TryGetValue(piece, out var p) ? p : pieces[""];
    public static bool Has(string piece) => pieces.ContainsKey(piece);

    // ------------------------------------------------------------ loading

    /// <summary>Reads all models, once. May run on any thread.</summary>
    public static void Load()
    {
        lock (gate)
        {
            if (loaded) return;
            var found = new Dictionary<string, Mesh>(); const string dir = "res://assets/city/";
            foreach (var file in ResourceLoader.ListDirectory(dir).Where(f => f.EndsWith(".glb")))
            {
                var root = ResourceLoader.Load<PackedScene>(dir + file).Instantiate(); foreach (var m in root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) found[m.Name] = m.Mesh; root.Free();
            }
            var sizes = Json.ParseString(Godot.FileAccess.GetFileAsString("res://assets/cityview/sizes.json")).AsGodotDictionary<string, Variant>();
            // Something plain stands in for a model that is missing.
            var plain = new CityMesh(); plain.Box(new(0, 9, 0), new(18, 18, 18), Vector2.Down, "grid", "roof"); var stand = plain.Done(); pieces[""] = new(stand, stand, new(18, 18, 18), 12, 12);
            var box = new CityMesh { Mark = new(1, .4f, 0, 0) }; box.Box(new(0, 1.3f, 0), new(2.4f, 2.6f, 6), Vector2.Down, "corrugated"); var crate = box.Done(); pieces["crate"] = new(crate, crate, new(2.4f, 2.6f, 6), 12, 12);
            var stick = new CityMesh(); stick.Bar(new(0, 0, 0), new(0, .75f, 0), .05f, .05f, "rust"); stick.Mark = new(1, 0, 3, 0); stick.Box(new(0, .85f, 0), new(.14f, .26f, .14f), Vector2.Down, "lampred"); var torch = stick.Done(); pieces["torch"] = new(torch, torch, new(.2f, 1, .2f), 40, 40);
            foreach (var (name, mesh) in found)
            {
                // The light that lamps throw on the ground reaches past the walls, so the sizes come from a list that leaves it out.
                for (int i = 0; i < mesh.GetSurfaceCount(); i++) mesh.SurfaceSetMaterial(i, Look(mesh.SurfaceGetMaterial(i)?.ResourceName is not { } of ? "wall" : of == "glow" ? "pool" : of));
                if (name.EndsWith("_far") || name.EndsWith("_mid")) continue; var mid = found.GetValueOrDefault(name + "_mid"); var far = found.GetValueOrDefault(name + "_far", mesh); var size = sizes.TryGetValue(name, out var v) ? v.AsFloat32Array() : null; pieces[name] = new(mesh, far, size == null ? mesh.GetAabb().Size : new(size[0], size[1], size[2]), Count(mesh), Count(far)) { Mid = mid, MidTriangles = mid == null ? 0 : Count(mid) };
            }
            foreach (var (name, piece) in CitySigns.Pieces(found)) pieces[name] = piece; loaded = true;
        }
    }
    static int Count(Mesh m) { int n = 0; for (int i = 0; i < m.GetSurfaceCount(); i++) n += m is ArrayMesh a ? (a.SurfaceGetArrayIndexLen(i) is > 0 and var k ? k : a.SurfaceGetArrayLen(i)) / 3 : 0; return n; }

    // ------------------------------------------------------------ materials

    public static ShaderMaterial Look(string name)
    {
        lock (looks)
        {
            if (looks.TryGetValue(name, out var m)) return m;
            // The name stays on it: after Drop the engine may still hold a model with these materials, and the next Load must know them.
            m = looks[name] = new ShaderMaterial { ResourceName = name, Shader = GD.Load<Shader>($"res://assets/shaders/town_{name switch { "built" => "wall", "vault" => "glass", "fall" => "drift", "order" => "flag", _ => name }}.gdshader") };
            if (name is "wall" or "built" or "move") { m.SetShaderParameter("sheet", Sheet("city_color")); m.SetShaderParameter("sheet_data", Sheet("city_data")); m.SetShaderParameter("marks", GD.Load<Texture2D>("res://assets/cityview/marks.png")); }
            // The banners of the Society are the same everywhere: its golden pyramid on white.
            if (name == "order") { m.SetShaderParameter("cloth_of", new Color("e9e4d8")); m.SetShaderParameter("charge", new Color("a8741c")); m.SetShaderParameter("emblem", Ui.Mark("society")); }
            if (name == "mark") m.SetShaderParameter("marks", GD.Load<Texture2D>("res://assets/cityview/marks.png"));
            if (name == "leaf") m.SetShaderParameter("leaves", GD.Load<Texture2D>("res://assets/city/leaves.webp")); m.SetShaderParameter("noise", GD.Load<Texture2D>("res://assets/cityview/noise.png"));
            if (name is "figure" or "lanes") m.SetShaderParameter("sigils", GD.Load<Texture2D>("res://assets/city/sigils.png")); if (name == "built") m.SetShaderParameter("single", 1f); if (name == "vault") m.SetShaderParameter("vault", 1f);
            return m;
        }
    }
    static TextureLayered Sheet(string name)
    {
#if DEBUG
        // Without a graphics card, reading packed pictures takes most of the time of every frame. See "soft" in Dev.cs.
        if (MapArt.Soft) { var all = Image.LoadFromFile(ProjectSettings.GlobalizePath($"res://assets/city/{name}.webp")); all.Resize(2048, 1024, Image.Interpolation.Bilinear); var l = new Godot.Collections.Array<Image>(); for (int i = 0; i < 32; i++) { var x = all.GetRegion(new(i % 8 * 256, i / 8 * 256, 256, 256)); x.GenerateMipmaps(); l.Add(x); } var a = new Texture2DArray(); a.CreateFromImages(l); return a; }
#endif
        return GD.Load<TextureLayered>($"res://assets/city/{name}.webp");
    }
    /// <summary>Tells every material the same thing.</summary>
    public static void Tell(StringName what, Variant value) { lock (looks) foreach (var m in looks.Values) m.SetShaderParameter(what, value); }
#if DEBUG
    /// <summary>Reads the shaders again from their files, so that they can be changed while the game runs.</summary>
    public static void Again4Test()
    {
        string Read(string res) => string.Join('\n', File.ReadAllLines(ProjectSettings.GlobalizePath(res)).Select(l => l.StartsWith("#include") ? Read(l.Split('"')[1]) : l)); lock (looks) foreach (var s in looks.Values.Select(m => m.Shader).Distinct()) s.Code = Read(s.ResourcePath);
    }
#endif
    /// <summary>Lets go of all models and pictures.</summary>
    public static void Drop() { lock (gate) { pieces.Clear(); lock (looks) looks.Clear(); loaded = false; } }

    /// <summary>The number, size in meters and windows of every surface in the sheet. The same list as in tools/city/layers.py.</summary>
    public static readonly Dictionary<string, (int Layer, float W, float H, int Columns, int Rows)> Surfaces = new()
    {
        ["marble"] = (0, 8, 8, 0, 0), ["ashlar"] = (1, 6, 6, 0, 0), ["gold"] = (2, 4, 4, 0, 0), ["palace"] = (3, 9, 11.2f, 2, 2), ["curtain"] = (4, 14, 16, 8, 4), ["grid"] = (5, 14, 15, 4, 4), ["strip"] = (6, 16, 15, 4, 4), ["panel"] = (7, 14, 15, 4, 4),
        ["roof"] = (8, 12, 12, 0, 0), ["steel"] = (9, 8, 8, 0, 0), ["rust"] = (10, 6, 6, 0, 0), ["slum"] = (11, 13, 13, 4, 4), ["patch"] = (12, 13, 13, 4, 4), ["corrugated"] = (13, 4, 4, 0, 0), ["concrete"] = (14, 9, 9, 0, 0), ["shops"] = (15, 15, 4.6f, 3, 1),
        ["armor"] = (16, 12, 12, 0, 0), ["vent"] = (17, 4, 4, 0, 0), ["tiles"] = (18, 5, 5, 0, 0), ["paving"] = (19, 8, 8, 0, 0), ["mosaic"] = (20, 12, 12, 0, 0), ["crops"] = (21, 9, 9, 0, 0), ["rock"] = (22, 14, 14, 0, 0), ["leaf"] = (23, 4, 4, 0, 0),
        ["pad"] = (24, 1, 1, 0, 0), ["lamp"] = (25, 4, 4, 0, 0), ["lampcool"] = (26, 4, 4, 0, 0), ["lampred"] = (27, 4, 4, 0, 0), ["paint"] = (28, 6, 6, 0, 0), ["cloth"] = (29, 4, 4, 0, 0), ["signs"] = (30, 12, 12, 4, 4), ["news"] = (31, 1, 1, 0, 0),
    };
}

/// <summary>Builds one mesh out of boxes, walls and bars, with the surfaces of the kit: for everything that has to fit the land exactly, such as bases, bridges, floors and city walls.</summary>
public sealed class CityMesh
{
    readonly List<Vector3> v = [], n = []; readonly List<Vector2> uv = [], uv2 = []; readonly List<Color> c = []; readonly List<int> ix = [];
    /// <summary>Goes into the colors of all faces that follow: shade, dirt, glow, and the part that takes the color of the owner.</summary>
    public Color Mark = new(1, .3f, 0, 0);
    public int Triangles => ix.Count / 3;

    /// <summary>A flat face, its corners counted clockwise as seen from outside.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, string surface, Vector2? size = null, float shadeBelow = 1, Rect2? part = null)
    {
        var s = CityParts.Surfaces[surface]; var up = (b - a).Cross(d - a) + (d - a).Cross(e - a); if (up.LengthSquared() < 1e-6f) return; up = -up.Normalized(); int k = v.Count; float w = size?.X ?? a.DistanceTo(b), h = size?.Y ?? b.DistanceTo(d);
        // Whole windows only. A news screen always shows one whole picture, or the part that is asked for: see CityScreens.Part.
        if (s.Columns > 0) { w = Math.Max(1, MathF.Round(w / (s.W / s.Columns))) / s.Columns; h = Math.Max(1, MathF.Round(h / (s.H / s.Rows))) / s.Rows; } else { w /= s.W; h /= s.H; }
        v.AddRange([a, b, d, e]); var shown = part ?? new Rect2(0, 0, 1, 1); uv.AddRange(surface == "news" ? [new(shown.End.X, shown.End.Y - 1), new(shown.Position.X, shown.End.Y - 1), new(shown.Position.X, shown.Position.Y - 1), new(shown.End.X, shown.Position.Y - 1)] : [new(0, 0), new(w, 0), new(w, -h), new(0, -h)]); var low = new Color(Mark.R * shadeBelow, Mark.G, Mark.B, Mark.A); c.AddRange([low, low, Mark, Mark]); for (int i = 0; i < 4; i++) { n.Add(up); uv2.Add(new(s.Layer, 0)); } ix.AddRange([k, k + 1, k + 2, k, k + 2, k + 3]);
        if (surface.StartsWith("lamp")) Thin(k);
    }
    /// <summary>Marks a narrow or a small lamp, so that it is never drawn thinner than a pixel and breaks. tools/city/lamps.gd does the same for the models and says how it is written.</summary>
    void Thin(int k)
    {
        Vector3 a = v[k], b = v[k + 1], d = v[k + 2], e = v[k + 3]; float w = (a.DistanceTo(b) + d.DistanceTo(e)) / 2, h = (b.DistanceTo(d) + e.DistanceTo(a)) / 2; bool spot = Math.Max(w, h) < 3 * Math.Min(w, h); if (spot ? Math.Max(w, h) > 3 : Math.Min(w, h) > 4 || Math.Max(w, h) < 5 * Math.Min(w, h)) return;
        for (int i = 0; i < 4; i++)
        {
            var o = v[k + i] - (spot ? (a + b + d + e) / 4 : (v[k + i] + v[k + (w > h ? 3 - i : i ^ 1)]) / 2); float far = o.Length(), sum = Math.Abs(o.X) + Math.Abs(o.Y) + Math.Abs(o.Z); if (sum < 1e-4f) continue; o /= sum;
            uv[k + i] = o.Z >= 0 ? new(o.X, o.Y) : new((1 - Math.Abs(o.Y)) * (o.X < 0 ? -1 : 1), (1 - Math.Abs(o.X)) * (o.Y < 0 ? -1 : 1)); uv2[k + i] = new(uv2[k + i].X, spot ? -2 - far : 2 + far);
        }
    }
    /// <summary>A flat level polygon, counted as in Plate.Rim. Below turns it to face down.</summary>
    public void Level(Vector2[] rim, float y, string surface, bool below = false)
    {
        var s = CityParts.Surfaces[surface]; int k = v.Count; foreach (var p in rim) { v.Add(new(p.X, y, p.Y)); n.Add(below ? Vector3.Down : Vector3.Up); uv.Add(new(p.X / s.W, p.Y / s.H)); uv2.Add(new(s.Layer, 0)); c.Add(Mark); }
        for (int i = 1; i + 1 < rim.Length; i++) ix.AddRange(below ? [k, k + i + 1, k + i] : [k, k + i, k + i + 1]);
    }
    /// <summary>A wall from one ground point to another. It is seen from the right hand of someone who walks from a to b.</summary>
    public void Wall(Vector2 a, Vector2 b, float low, float high, string surface, float lowB = float.NaN, float highB = float.NaN) { if (float.IsNaN(lowB)) lowB = low; if (float.IsNaN(highB)) highB = high; Quad(new(b.X, lowB, b.Y), new(a.X, low, a.Y), new(a.X, high, a.Y), new(b.X, highB, b.Y), surface, new(a.DistanceTo(b), (high - low + highB - lowB) / 2), .55f); }
    /// <summary>A box with its middle at a point. Front is the direction of its depth.</summary>
    public void Box(Vector3 mid, Vector3 size, Vector2 front, string sides, string? top = null, bool under = false)
    {
        var f = front.Normalized(); var r = new Vector2(-f.Y, f.X); Vector2 o = new(mid.X, mid.Z), x = r * size.X / 2, z = f * size.Z / 2; float lo = mid.Y - size.Y / 2, hi = mid.Y + size.Y / 2; Vector2[] q = [o - x - z, o - x + z, o + x + z, o + x - z];
        if ((q[1] - q[0]).Cross(q[2] - q[1]) < 0) Array.Reverse(q);
        for (int i = 0; i < 4; i++) Wall(q[(i + 1) % 4], q[i], lo, hi, sides); Level(q, hi, top ?? sides); if (under) Level(q, lo, sides, true);
    }
    /// <summary>A square bar between two points.</summary>
    public void Bar(Vector3 a, Vector3 b, float wide, float high, string surface)
    {
        var d = (b - a).Normalized(); var s = d.Cross(Math.Abs(d.Y) < .97f ? Vector3.Up : Vector3.Right).Normalized() * wide / 2; var u = s.Cross(d).Normalized() * high / 2; Vector3[] q = [-s - u, s - u, s + u, -s + u];
        for (int i = 0; i < 4; i++) { var p = q[i]; var t = q[(i + 1) % 4]; Quad(a + p, b + p, b + t, a + t, surface); } Quad(a + q[0], a + q[1], a + q[2], a + q[3], surface); Quad(b + q[1], b + q[0], b + q[3], b + q[2], surface);
    }
    /// <summary>An upright tube, open at the bottom.</summary>
    public void Tube(Vector3 foot, float r0, float r1, float height, int sides, string surface, string? cap = null)
    {
        var rim = Enumerable.Range(0, sides).Select(i => Vector2.FromAngle(i * MathF.Tau / sides)).ToArray(); var o = new Vector2(foot.X, foot.Z);
        for (int i = 0; i < sides; i++) { var a = rim[i]; var b = rim[(i + 1) % sides]; Vector2 a0 = o + a * r0, b0 = o + b * r0, a1 = o + a * r1, b1 = o + b * r1; Quad(new(a0.X, foot.Y, a0.Y), new(b0.X, foot.Y, b0.Y), new(b1.X, foot.Y + height, b1.Y), new(a1.X, foot.Y + height, a1.Y), surface); }
        if (cap != null) Level([.. rim.Select(p => o + p * r1)], foot.Y + height, cap);
    }
    public ArrayMesh Done(string look = "built")
    {
        var m = new ArrayMesh(); if (ix.Count == 0) return m; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Normal] = n.ToArray(); a[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); a[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray(); a[(int)Mesh.ArrayType.Color] = c.ToArray(); a[(int)Mesh.ArrayType.Index] = ix.ToArray();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); m.SurfaceSetMaterial(0, CityParts.Look(look)); return m;
    }
}
