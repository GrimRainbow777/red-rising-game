using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The signs of power in a city: the golden pyramid of the Society on its halls and squares, its white banners beside those of the House that rules here, and the news screens on their masts.
/// Where rebels hold the city, the pyramids are gone and every banner carries the helmet. What the Rising paints on walls is the work of town_wall.gdshaderinc.
/// </summary>
public static class CitySigns
{
    static readonly Color white = new("e9e4d8"), bronze = new("a8741c");

    /// <summary>Models that are made from others of the kit: the pyramid in its ring, 10 meters high, and the banners of the Society.</summary>
    public static IEnumerable<(string Name, Piece Piece)> Pieces(IReadOnlyDictionary<string, Mesh> kit)
    {
        Piece Of(int sides) { var m = Pyramid(sides); var mesh = m.Done(); return new(mesh, mesh, new(10, 10, 1.6f), m.Triangles, m.Triangles); }
        var near = Of(28); var far = Of(10); yield return ("order", near with { Far = far.Near, FarTriangles = far.Triangles });
        foreach (var name in new[] { "banner_long", "flag_pole" }) if (kit.TryGetValue(name, out var of))
        {
            var mesh = (Mesh)of.Duplicate(); for (int i = 0; i < mesh.GetSurfaceCount(); i++) if (mesh.SurfaceGetMaterial(i) == CityParts.Look("flag")) mesh.SurfaceSetMaterial(i, CityParts.Look("order")); var p = CityParts.Get(name); yield return ("order_" + name, p with { Near = mesh, Far = mesh, FarTriangles = p.Triangles });
        }
    }

    /// <summary>A pyramid with an edge toward the viewer, on three long steps, in a ring. Both sides are the same.</summary>
    static CityMesh Pyramid(int sides)
    {
        const float r = 5, deep = .32f; var m = new CityMesh { Mark = new(1, 0, .3f, 0) }; Vector3 At(float x, float y, float z) => new(x, r + y, z); Vector3 Rim(int i, float q, float z) { var (x, y) = MathF.SinCos(i * MathF.Tau / sides); return At(x * q, y * q, z); }
        foreach (int e in new[] { 1, -1 })
        {
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { if (e > 0) m.Quad(a, b, c, d, "gold"); else m.Quad(d, c, b, a, "gold"); }
            for (int i = 0; i < sides; i++) { Face(Rim(i + 1, r - .8f, e * deep), Rim(i, r - .8f, e * deep), Rim(i, r, e * deep), Rim(i + 1, r, e * deep)); if (e < 0) continue; m.Quad(Rim(i + 1, r, deep), Rim(i, r, deep), Rim(i, r, -deep), Rim(i + 1, r, -deep), "gold"); m.Quad(Rim(i, r - .8f, deep), Rim(i + 1, r - .8f, deep), Rim(i + 1, r - .8f, -deep), Rim(i, r - .8f, -deep), "gold"); }
            Vector3 top = At(0, 3.5f, 0), left = At(-3, -2.1f, 0), right = At(3, -2.1f, 0), edge = At(.7f * e, -2.1f, e * 1.3f); var (first, last) = e > 0 ? (right, left) : (left, right); m.Quad(first, edge, top, top, "gold"); m.Quad(edge, last, top, top, "gold");
        }
        foreach (int e in new[] { 1, -1 }) for (int k = 0; k < 3; k++) { float y = 1.05f - k * 1.15f, inner = (3.5f - y) / 5.6f * 3 + .45f; m.Bar(At(e * inner, y, 0), At(e * (MathF.Sqrt(r * r - y * y) - .5f), y, 0), .5f, .6f, "gold"); }
        return m;
    }

    /// <summary>Dyes the cloth for whoever holds the city now.</summary>
    static void Dye(CityState.Facts f)
    {
        var flag = CityParts.Look("flag"); var order = CityParts.Look("order"); flag.SetShaderParameter("charge", f.Charge); if (f.Emblem != null) flag.SetShaderParameter("emblem", f.Emblem);
        order.SetShaderParameter("cloth_of", f.Rebels ? Colors.Transparent : white); order.SetShaderParameter("charge", f.Rebels ? f.Charge : bronze); order.SetShaderParameter("emblem", Ui.Mark(f.Rebels ? "rising" : "society"));
    }

    /// <summary>Hangs everything that depends on who rules. CityState calls it whenever something has changed.</summary>
    public static void Hang(CityState s, CityPlan p, CityState.Facts f)
    {
        Dye(f); foreach (var b in p.Boards) Screen(s.Mesh, b);
        if (!f.Rebels)
        {
            foreach (var t in p.Things.GetValueOrDefault("dome", [])) Order(s, t, CityParts.Size("dome").Y - 2.5f, 0, 1.1f);
            foreach (var t in p.Things.GetValueOrDefault("parade_ground", [])) Order(s, t, 11, -19.5f, .62f);
            foreach (var t in p.Things.GetValueOrDefault("statue", [])) Order(s, t, 3.6f, 2.98f, .2f);
            foreach (var t in p.Things.GetValueOrDefault("palace_a", [])) foreach (int e in new[] { -1, 1 }) Order(s, t, 16.2f, 19.5f, .95f, e * 34);
            foreach (var t in p.Things.GetValueOrDefault("palace_b", [])) Order(s, t, 27, 31.5f, 1.1f);
        }
        if (!p.Plain) return;
        // The common town has no places of its own for screens. They stand on its largest squares and look at whoever arrives, with a banner on either side.
        foreach (var b in p.Blocks.Where(b => b.Zone is Zone.Plaza or Zone.Market && Math.Min(b.Wide, b.Deep) > 60).OrderBy(b => b.Mid.DistanceTo(p.Centre)).Take(4))
        {
            float k = b.Zone == Zone.Market ? .8f : 1, off = Math.Min(b.Wide, b.Deep) * .41f; var at = b.Mid + p.Ahead * off; var front = -p.Ahead; var side = new Vector2(-front.Y, front.X); float y = p.Y(at); Vector3 Up(float x, float up) { var q = at + side * x; return new(q.X, y + up, q.Y); }
            var m = s.Mesh; Screen(m, new(Up(0, 16 * k), CityPlan.Face(front), 24 * k, 12 * k)); m.Mark = new(.95f, .4f, 0, 0);
            foreach (int e in new[] { -1, 1 }) { m.Box(Up(e * 9 * k, 4.6f * k), new(1.5f * k, 9.6f * k, 1.5f * k), front, "ashlar"); m.Box(Up(e * 18.5f * k, .7f), new(2.4f, 1.4f, 2.4f), front, "marble"); m.Bar(Up(e * 18.5f * k, 0), Up(e * 18.5f * k, 27.4f * k), .5f, .5f, "steel"); m.Bar(Up(e * 14.8f * k, 27.4f * k), Up(e * 22.2f * k, 27.4f * k), .4f, .4f, "gold"); s.Put(e < 0 ? "banner_long" : "order_banner_long", at + side * e * 18.5f * k + front * .5f, front, Vector3.One * k, Colors.White, y + 27.2f * k); }
            if (!f.Rebels) s.Put("order", at, front, Vector3.One * .8f * k, Colors.White, y + 22.6f * k);
        }
        foreach (var b in p.Blocks.Where(b => b.Zone == Zone.Plaza && !p.Look.Under)) for (int i = 0; i < 4; i++) { var at = b.Corners[i].Lerp(b.Mid, .17f); s.Put(i % 2 == 0 ? "flag_pole" : "order_flag_pole", at, p.Right, Vector3.One * 1.35f, Colors.White); }
    }
    /// <summary>The signs of the Rising in the places that a layout has set aside for them: the angrier the city, the more of them.</summary>
    public static Mesh? Paint(CityPlan p, CityState.Facts f)
    {
        int n = (int)MathF.Ceiling(p.Paints.Count * f.Anger - .01f); if (n <= 0) return null; var t = new SurfaceTool(); t.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < n; i++)
        {
            var b = p.Paints[i]; int kind = i * 7 % 5 % 4; Vector3 z = new(MathF.Sin(b.Yaw), 0, MathF.Cos(b.Yaw)), x = Vector3.Up.Cross(z) * b.Wide / 2, y = new(0, b.High / 2, 0), o = b.At + z * .04f; t.SetNormal(z);
            foreach (var (h, v) in new[] { (-1, 1), (-1, -1), (1, -1), (-1, 1), (1, -1), (1, 1) }) { t.SetUV(new((kind + .5f + h * .5f) / 4, .5f + v * .5f)); t.AddVertex(o + x * h - y * v); }
        }
        var m = t.Commit(); m.SurfaceSetMaterial(0, CityParts.Look("mark")); return m;
    }

    /// <summary>The golden pyramid on a building. All lengths are those of the model: how high it stands, how far in front of the middle and how far to the side.</summary>
    static void Order(CityState s, Thing on, float up, float ahead, float size, float aside = 0) { var front = new Vector2(MathF.Sin(on.Yaw), MathF.Cos(on.Yaw)); s.Put("order", new Vector2(on.At.X, on.At.Z) + front * ahead * on.Scale.Z + new Vector2(front.Y, -front.X) * aside * on.Scale.X, front, Vector3.One * size * on.Scale.X, Colors.White, on.At.Y + up * on.Scale.Y); }

    /// <summary>One news screen in a frame of steel.</summary>
    static void Screen(CityMesh m, Board b)
    {
        var f = new Vector2(MathF.Sin(b.Yaw), MathF.Cos(b.Yaw)); Vector3 z = new(f.X, 0, f.Y), x = Vector3.Up.Cross(z) * b.Wide / 2, y = new(0, b.High / 2, 0); m.Mark = new(.8f, .4f, 0, 0); m.Box(b.At - z * .55f, new(b.Wide + 1.1f, b.High + 1.1f, 1), f, "steel", null, true);
        m.Mark = Colors.White with { G = 0, B = 0, A = 0 }; var o = b.At + z * .02f; m.Quad(o + x - y, o - x - y, o - x + y, o + x + y, "news");
    }
    /// <summary>A holoCan: a screen with four sides that hangs from above, with another channel on each. The origin is the middle of its top, where the chains end.</summary>
    public static Node3D Cube(float side, float high)
    {
        var m = new CityMesh(); float top = -high * .06f, low = top - high, a = side / 2, b = a * .93f; Vector3 P(int i, float r, float y) { var (s, c) = MathF.SinCos(i * MathF.PI / 2 + MathF.PI / 4); return new(s * r * 1.41421f, y, c * r * 1.41421f); }
        for (int i = 0; i < 4; i++)
        {
            m.Mark = new(1, 0, 0, 0); m.Quad(P(i, b, low), P(i + 3, b, low), P(i + 3, a, top), P(i, a, top), "news", part: CityScreens.Part(i)); m.Mark = new(.8f, .5f, 0, 0); float t = side * .035f;
            m.Bar(P(i, a, top), P(i + 1, a, top), t, t, "steel"); m.Bar(P(i, b, low), P(i + 1, b, low), t, t, "steel"); m.Bar(P(i, b, low), P(i, a, top), t, t, "steel"); m.Bar(P(i, a * .9f, top), P(i, a * .9f, 0), t * .7f, t * .7f, "rust");
        }
        m.Quad(P(1, a, top), P(0, a, top), P(3, a, top), P(2, a, top), "rust"); m.Mark = new(1, 0, .5f, 0); m.Quad(P(0, b, low), P(1, b, low), P(2, b, low), P(3, b, low), "vent"); return new MeshInstance3D { Mesh = m.Done() };
    }
}
