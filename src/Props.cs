using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Small things that the films need and no city has: a laurel, the golden standards of the Whites, and the colors in which each House goes to war.</summary>
public static class Props
{
    public static StandardMaterial3D Metal(string color, float rough = .3f, float glow = 0) => new() { AlbedoColor = new(color), Metallic = .85f, Roughness = rough, EmissionEnabled = true, Emission = new(color), EmissionEnergyMultiplier = .10f + glow, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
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
    /// <summary>The armor in which the leaders of a House are seen, and their dress on a feast day.</summary>
    public static Color Plate(Paint p) => new(p switch { Paint.Augustus => "d8ab4e", Paint.Bellona => "5f7fae", Paint.Julii => "2f2a2c", Paint.Lune => "d9d6cf", Paint.Telemanus => "7a1c20", Paint.Raa => "a88a5c", Paint.Rising => "6e1c22", _ => "8b8478" });
    /// <summary>Whether a name belongs to a woman, by the same rule as the portraits.</summary>
    public static bool Woman(string name) => name.Split(' ')[0] is { Length: > 0 } n && n[^1] is 'a' or 'e';
}
