using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Small things that the films need and no city has: a laurel, the golden standards of the Whites, and the colors in which each House goes to war.</summary>
public static class Props
{
    static readonly Dictionary<(string, float, float, float), ShaderMaterial> paints = [];
    /// <summary>A plain color that takes the light of the scene.</summary>
    public static ShaderMaterial Plain(string color, float rough = .7f, float metal = 0, float glow = 0)
    {
        if (paints.TryGetValue((color, rough, metal, glow), out var m)) return m; m = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shaders/town_plain.gdshader") }; foreach (var (k, v) in new (string, Variant)[] { ("tint", new Color(color)), ("rough", rough), ("metal", metal), ("glow", glow) }) m.SetShaderParameter(k, v); return paints[(color, rough, metal, glow)] = m;
    }
    public static ShaderMaterial Metal(string color, float rough = .3f, float glow = 0) => Plain(color, rough, .85f, .05f + glow);
    /// <summary>The light of the scene goes to every material of the kit, and from there to these.</summary>
    public static void Light(IEnumerable<StringName> shared) { var of = CityParts.Look("figure"); foreach (var k in shared) if (of.GetShaderParameter(k) is { VariantType: not Variant.Type.Nil } v) foreach (var m in paints.Values) m.SetShaderParameter(k, v); }
    /// <summary>The same for a material that somebody keeps for himself.</summary>
    public static void Lit(ShaderMaterial m) { var of = CityParts.Look("figure"); foreach (var k in Pageant.Shared) if (of.GetShaderParameter(k) is { VariantType: not Variant.Type.Nil } v) m.SetShaderParameter(k, v); }
    static readonly Dictionary<string, Mesh> made = [];
    static Mesh Once(string name, Func<Mesh> make) => made.TryGetValue(name, out var m) ? m : made[name] = make();
    /// <summary>A wreath of golden leaves that is open at the front, for a head at its middle.</summary>
    public static MeshInstance3D Laurel() => new()
    {
        MaterialOverride = Metal("e8b84a", .28f, .25f), Mesh = Once("laurel", () =>
        {
            var t = new SurfaceTool(); t.Begin(Mesh.PrimitiveType.Triangles); for (int i = 0; i < 44; i++)
            {
                int side = i % 2 * 2 - 1; float u = (i / 2 + .5f) / 22, a = side * (1 - u) * MathF.PI * .90f; Vector3 On(float b, float up) => new(MathF.Sin(b) * .102f, up, MathF.Cos(b) * .122f); var at = On(a + MathF.PI * 0, .012f * MathF.Sin(i * 2.4f)); var ahead = (On(a - side * .1f, 0) - On(a, 0)).Normalized(); var o = new Vector3(at.X, 0, at.Z).Normalized();
                foreach (int k in new[] { -1, 1 }) { var way = (ahead * .8f + new Vector3(0, .62f * k, 0) + o * .35f).Normalized(); var wide = way.Cross(o).Normalized() * .011f; var tip = at + way * .056f; var mid = at + way * .024f + o * .007f; foreach (var (p, q, r) in new[] { (at, mid + wide, mid), (at, mid, mid - wide), (mid + wide, tip, mid), (mid, tip, mid - wide) }) { var n = (q - p).Cross(r - p).Normalized(); if (n.Dot(o) < 0) n = -n; foreach (var v in new[] { p, q, r }) { t.SetNormal(n); t.AddVertex(v); } } }
            }
            return t.Commit();
        }),
    };
    /// <summary>A chain of real links along the z axis that hangs through a little in the middle.</summary>
    public static Mesh Chain(float length) => Once($"chain{length}", () =>
    {
        const float pitch = .046f, wire = .0062f; const int round = 12, thick = 5; int all = (int)(length / pitch); var t = new SurfaceTool(); t.Begin(Mesh.PrimitiveType.Triangles); for (int i = 0; i < all; i++)
        {
            // Every link is an oval that stands across the one before it.
            float z = (i + .5f) * pitch - all * pitch / 2, u = 2 * z / length; var way = new Vector3(0, .32f * u, 1).Normalized(); var wide = i % 2 == 0 ? Vector3.Right : way.Cross(Vector3.Right); var o = new Vector3(0, -.08f * length * (1 - u * u), z); var axis = way.Cross(wide);
            (Vector3 At, Vector3 Out) On(int j, int k) { float a = j * MathF.Tau / round, b = k * MathF.Tau / thick; var way0 = (way * MathF.Cos(a) + wide * MathF.Sin(a)).Normalized(); var n = way0 * MathF.Cos(b) + axis * MathF.Sin(b); return (o + way * (.030f * MathF.Cos(a)) + wide * (.018f * MathF.Sin(a)) + n * wire, n); }
            for (int j = 0; j < round; j++) for (int k = 0; k < thick; k++) foreach (var (x, y) in new[] { (0, 0), (0, 1), (1, 1), (0, 0), (1, 1), (1, 0) }) { var (at, n) = On(j + x, k + y); t.SetNormal(n); t.AddVertex(at); }
        }
        return t.Commit();
    });
    /// <summary>A tall golden standard: a triangle on a pole, and in it a scepter, a sword, or a scroll with a laurel.</summary>
    public static MeshInstance3D Standard(int kind) => new()
    {
        MaterialOverride = Metal("dda83e", .30f, .15f), Mesh = Once("standard" + kind, () =>
        {
            var m = new CityMesh(); m.Bar(new(0, 0, 0), new(0, 2.35f, 0), .035f, .035f, "gold"); Vector3 a = new(-.42f, 2.35f, 0), b = new(.42f, 2.35f, 0), c = new(0, 3.12f, 0); foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) }) m.Bar(p, q, .05f, .05f, "gold");
            switch (kind)
            {
                case 0: m.Bar(new(0, 2.40f, 0), new(0, 2.86f, 0), .03f, .03f, "gold"); m.Box(new(0, 2.88f, 0), new(.09f, .09f, .09f), new(1, 1), "gold", under: true); m.Bar(new(-.07f, 2.80f, 0), new(.07f, 2.80f, 0), .03f, .03f, "gold"); break;
                case 1: m.Bar(new(0, 2.52f, 0), new(0, 2.94f, 0), .055f, .015f, "gold"); m.Bar(new(-.12f, 2.52f, 0), new(.12f, 2.52f, 0), .03f, .03f, "gold"); m.Bar(new(0, 2.41f, 0), new(0, 2.52f, 0), .03f, .03f, "gold"); break;
                default: m.Box(new(0, 2.53f, 0), new(.30f, .15f, .03f), Vector2.Down, "gold", under: true); foreach (int e in new[] { -1, 1 }) { m.Bar(new(e * .16f, 2.44f, 0), new(e * .16f, 2.62f, 0), .045f, .045f, "gold"); for (int i = 0; i < 4; i++) m.Bar(new(e * (.05f + .035f * i), 2.66f + .035f * i, 0), new(e * (.02f + .03f * i), 2.72f + .045f * i, 0), .03f, .015f, "gold"); } break;
            }
            var mesh = m.Done(); return mesh;
        }),
    };
    /// <summary>A flat basket full of loaves, for two hands that are held out. Its middle is where the hands hold it.</summary>
    public static Node3D Bread()
    {
        var all = new Node3D(); all.AddChild(new MeshInstance3D { MaterialOverride = Plain("7a5632", .9f), Mesh = Once("basket", () => new CylinderMesh { TopRadius = .225f, BottomRadius = .165f, Height = .14f, RadialSegments = 18, Rings = 1 }) });
        all.AddChild(new MeshInstance3D { MaterialOverride = Plain("c98a45", .75f), Mesh = Once("loaves", () =>
        {
            var t = new SurfaceTool(); var loaf = new SphereMesh { Radius = .062f, Height = .10f, RadialSegments = 10, Rings = 5 }; for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .052f * MathF.Sqrt(i); t.AppendFrom(loaf, 0, new Transform3D(new Basis(Vector3.Up, a * 1.7f).Scaled(new(1.35f, 1, 1)), new(MathF.Cos(a) * r, .085f + .045f * (1 - i / 9f), MathF.Sin(a) * r))); } return t.Commit();
        }) }); return all;
    }
    /// <summary>The chariot of a victor: a floor on two high wheels, and a curved front with golden edges. Its middle is over the axle, and it looks along +z.</summary>
    public static (Node3D Car, Node3D[] Wheels) Chariot()
    {
        var car = new Node3D(); var m = new CityMesh { Mark = new(1, .1f, 0, 0) }; m.Box(new(0, .74f, 0), new(1.5f, .10f, 1.5f), Vector2.Down, "rust", "rust", true); const int n = 12; for (int i = 0; i < n; i++)
        {
            float a = MathF.PI * (i / (float)n - .5f) * 1.12f, b = MathF.PI * ((i + 1) / (float)n - .5f) * 1.12f; Vector3 On(float g, float y, float r = 1) => new(MathF.Sin(g) * .78f * r, y, .02f + MathF.Cos(g) * .74f * r); float High(float g) => 1.52f + .24f * MathF.Cos(g);
            m.Quad(On(a, .78f), On(b, .78f), On(b, High(b)), On(a, High(a)), "marble"); m.Quad(On(b, .78f, .97f), On(a, .78f, .97f), On(a, High(a), .97f), On(b, High(b), .97f), "rust"); m.Bar(On(a, High(a)), On(b, High(b)), .07f, .07f, "gold"); m.Bar(On(a, .80f), On(b, .80f), .06f, .09f, "gold"); m.Bar(On(a, 1.15f, 1.01f), On(b, 1.15f, 1.01f), .03f, .05f, "gold"); if (i % 3 == 0) m.Bar(On(a, .8f, 1.01f), On(a, High(a), 1.01f), .05f, .03f, "gold");
        }
        m.Bar(new(-1.02f, .66f, 0), new(1.02f, .66f, 0), .09f, .09f, "steel"); m.Bar(new(0, .70f, .7f), new(0, 1.02f, 4.5f), .08f, .08f, "rust"); m.Bar(new(0, 1.02f, 4.5f), new(0, 1.10f, 4.72f), .11f, .11f, "gold"); m.Bar(new(-2.05f, 1.02f, 2.14f), new(2.05f, 1.02f, 2.14f), .06f, .06f, "rust"); foreach (int e in new[] { -1, 1 }) { m.Bar(new(e * 2.03f, 1.02f, 2.14f), new(e * 2.10f, 1.02f, 2.14f), .075f, .075f, "gold"); m.Bar(new(e * .50f, .84f, .70f), new(e * 1.1f, 1.02f, 2.12f), .05f, .05f, "rust"); } car.AddChild(new MeshInstance3D { Mesh = m.Done() });
        var w = new CityMesh { Mark = new(1, .1f, 0, 0) }; for (int i = 0; i < 20; i++) { float a = i * MathF.Tau / 20, b = (i + 1) * MathF.Tau / 20; Vector3 On(float g, float r) => new(0, MathF.Cos(g) * r, MathF.Sin(g) * r); w.Bar(On(a, .62f), On(b, .62f), .09f, .07f, "gold"); if (i % 2 == 0) w.Bar(On(a, .06f), On(a, .60f), .045f, .045f, "rust"); } w.Bar(new(-.10f, 0, 0), new(.10f, 0, 0), .20f, .20f, "gold"); var round = w.Done();
        return (car, [.. new[] { -1, 1 }.Select(e => { var wheel = new MeshInstance3D { Mesh = round, Position = new(e * .93f, .66f, 0) }; car.AddChild(wheel); return (Node3D)wheel; })]);
    }
    /// <summary>The armor in which the leaders of a House are seen, and their dress on a feast day.</summary>
    public static Color Plate(Paint p) => new(p switch { Paint.Augustus => "d8ab4e", Paint.Bellona => "5f7fae", Paint.Julii => "2f2a2c", Paint.Lune => "d9d6cf", Paint.Telemanus => "7a1c20", Paint.Raa => "a88a5c", Paint.Rising => "6e1c22", _ => "8b8478" });
    /// <summary>Whether a name belongs to a woman, by the same rule as the portraits.</summary>
    public static bool Woman(string name) => name.Split(' ')[0] is { Length: > 0 } n && n[^1] is 'a' or 'e';
}
