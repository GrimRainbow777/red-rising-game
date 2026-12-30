using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>A white horse before a chariot. The body is one piece, and every leg has a joint at the shoulder and one at the knee. It looks along its +z and stands on its origin.</summary>
public partial class Horse : Node3D
{
    static ArrayMesh? body, hair, thigh, shin; static ShaderMaterial Coat => Props.Plain("c4beb2", .75f); static ShaderMaterial Mane => Props.Plain("a89f90", .85f); static ShaderMaterial Hoof => Props.Plain("3a322c", .5f); readonly Node3D[] hips = new Node3D[4], knees = new Node3D[4]; readonly Node3D trunk = new();
    static Vector3 V(float x, float y, float z) => new(x, y, z);

    public Horse()
    {
        body ??= Loft([(V(0, 1.18f, -.98f), .05f, .06f), (V(0, 1.22f, -.92f), .19f, .22f), (V(0, 1.20f, -.70f), .27f, .30f), (V(0, 1.16f, -.35f), .27f, .30f), (V(0, 1.12f, 0), .29f, .32f), (V(0, 1.15f, .35f), .27f, .33f), (V(0, 1.22f, .62f), .22f, .31f), (V(0, 1.36f, .84f), .18f, .28f), (V(0, 1.50f, 1.01f), .145f, .24f), (V(0, 1.63f, 1.14f), .12f, .19f), (V(0, 1.70f, 1.25f), .115f, .155f), (V(0, 1.64f, 1.40f), .10f, .13f), (V(0, 1.50f, 1.57f), .07f, .09f), (V(0, 1.41f, 1.67f), .066f, .078f), (V(0, 1.365f, 1.725f), .058f, .064f), (V(0, 1.345f, 1.755f), .036f, .040f), (V(0, 1.338f, 1.765f), .004f, .004f)], [(V(.06f, 1.81f, 1.22f), V(.075f, 1.96f, 1.23f), .035f), (V(-.06f, 1.81f, 1.22f), V(-.075f, 1.96f, 1.23f), .035f)], 20);
        hair ??= Loft([(V(0, 1.42f, .60f), .02f, .02f), (V(0, 1.57f, .80f), .04f, .12f), (V(0, 1.74f, .96f), .04f, .12f), (V(0, 1.83f, 1.12f), .035f, .07f), (V(0, 1.82f, 1.26f), .045f, .035f), (V(0, 1.76f, 1.40f), .035f, .02f), (V(0, 1.70f, 1.45f), .01f, .01f)], [(V(0, 1.36f, -.96f), V(0, .95f, -1.20f), .07f), (V(0, .98f, -1.19f), V(0, .52f, -1.22f), .09f)]);
        thigh ??= Loft([(V(0, .10f, 0), .10f, .14f), (V(0, -.10f, 0), .105f, .15f), (V(0, -.35f, .01f), .07f, .09f), (V(0, -.60f, 0), .055f, .062f)], []); shin ??= Loft([(V(0, .03f, 0), .056f, .064f), (V(0, -.10f, 0), .045f, .05f), (V(0, -.38f, -.01f), .036f, .042f), (V(0, -.48f, .01f), .048f, .055f), (V(0, -.56f, .04f), .055f, .07f), (V(0, -.60f, .05f), .06f, .08f)], []);
        Scale = Vector3.One * 1.1f; AddChild(trunk); trunk.AddChild(new MeshInstance3D { Mesh = body, MaterialOverride = Coat }); trunk.AddChild(new MeshInstance3D { Mesh = hair, MaterialOverride = Mane }); var gold = Props.Metal("d9a63c", .3f, .1f);
        // The collar, the band over the back, the bridle, eyes and nostrils, and a plume.
        for (int i = 0; i < 14; i++) { float a = i * MathF.Tau / 14, b = (i + 1) * MathF.Tau / 14; void Hoop(float y, float z, float rx, float ry, float lean, float wide = 1) { Vector3 On(float g) => V(MathF.Cos(g) * rx, y + MathF.Sin(g) * ry, z - MathF.Sin(g) * lean); var p = On(a); var q = On(b); var bar = new MeshInstance3D { Mesh = strap ??= new BoxMesh { Size = new(.055f, .02f, 1) }, MaterialOverride = gold }; trunk.AddChild(bar); bar.LookAtFromPosition((p + q) / 2, q, V(MathF.Cos(a), MathF.Sin(a), 0)); bar.Scale = new(wide, 1, p.DistanceTo(q) * 1.05f); } Hoop(1.24f, .60f, .245f, .335f, .12f); Hoop(1.14f, .16f, .295f, .335f, 0); Hoop(1.52f, 1.545f, .080f, .086f, -.062f, .4f); Hoop(1.685f, 1.32f, .117f, .126f, -.09f, .4f); }
        foreach (int e in new[] { -1, 1 }) foreach (var (at, size) in new[] { (V(e * .094f, 1.715f, 1.385f), V(.7f, 1, 1.15f)), (V(e * .034f, 1.400f, 1.768f), V(.42f, .62f, .42f)) }) trunk.AddChild(new MeshInstance3D { Mesh = eye ??= new SphereMesh { Radius = .026f, Height = .052f, RadialSegments = 12, Rings = 6 }, MaterialOverride = Hoof, Position = at, Scale = size });
        trunk.AddChild(new MeshInstance3D { Mesh = plume ??= Loft([(V(0, 1.80f, 1.22f), .01f, .012f), (V(0, 1.96f, 1.19f), .035f, .07f), (V(0, 2.10f, 1.10f), .035f, .08f), (V(0, 2.14f, .98f), .012f, .02f)], []), MaterialOverride = Props.Plain("9a1a22", .7f) });
        trunk.AddChild(new MeshInstance3D { Mesh = nose ??= Loft([(V(0, 1.425f, 1.654f), .066f, .078f), (V(0, 1.408f, 1.672f), .069f, .081f), (V(0, 1.363f, 1.727f), .061f, .067f), (V(0, 1.343f, 1.758f), .039f, .043f), (V(0, 1.335f, 1.770f), .004f, .004f)], [], 20), MaterialOverride = Props.Plain("85776d", .85f) });
        Join(trunk);
        for (int i = 0; i < 4; i++) { bool front = i < 2; hips[i] = new() { Position = V((i % 2 * 2 - 1) * .155f, 1.18f, front ? .52f : -.70f) }; trunk.AddChild(hips[i]); hips[i].AddChild(new MeshInstance3D { Mesh = thigh, MaterialOverride = Coat }); knees[i] = new() { Position = V(0, -.58f, 0) }; hips[i].AddChild(knees[i]); knees[i].AddChild(new MeshInstance3D { Mesh = shin, MaterialOverride = Coat }); knees[i].AddChild(new MeshInstance3D { Mesh = foot ??= new CylinderMesh { TopRadius = .058f, BottomRadius = .07f, Height = .08f, RadialSegments = 10 }, MaterialOverride = Hoof, Position = V(0, -.57f, .045f) }); }
    }
    static BoxMesh? strap; static SphereMesh? eye; static CylinderMesh? foot; static ArrayMesh? plume, nose;

    static List<(ArrayMesh Mesh, Material Skin)>? joined;
    /// <summary>Everything on the trunk that has the same skin becomes one piece, because a bridle of sixty straps would be drawn sixty times.</summary>
    static void Join(Node3D trunk)
    {
        var all = trunk.GetChildren().OfType<MeshInstance3D>().ToList(); joined ??= [.. all.GroupBy(m => m.MaterialOverride).Select(g => { var t = new SurfaceTool(); foreach (var m in g) t.AppendFrom(m.Mesh, 0, m.Transform); return (t.Commit(), g.Key); })];
        foreach (var m in all) { trunk.RemoveChild(m); m.Free(); } foreach (var (mesh, skin) in joined) trunk.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = skin });
    }

    /// <summary>Phase counts the steps, far is how wide they are. Fear lifts the front of the horse off the ground.</summary>
    public void Walk(float phase, float far = 1, float fear = 0)
    {
        trunk.Rotation = new(-.50f * fear + .012f * far * MathF.Sin(phase * MathF.Tau * 2), .05f * fear * MathF.Sin(phase * 9), 0); trunk.Position = V(0, .02f * far * MathF.Sin(phase * MathF.Tau * 2) + .10f * fear, -.10f * fear);
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2; float p = phase + i switch { 0 => 0, 1 => .5f, 2 => .75f, _ => .25f }; p -= MathF.Floor(p); float swing = p < .62f ? Mathf.Lerp(.36f, -.36f, p / .62f) : Mathf.Lerp(-.36f, .36f, MapGeo.Smooth(0, 1, (p - .62f) / .38f)), lift = p > .55f ? MathF.Pow(MathF.Sin((p - .55f) / .45f * MathF.PI), 2) : 0;
            float hip = -swing * far - (front ? .35f * lift * far : 0), knee = (front ? 1.05f : .85f) * lift * far * (front ? 1 : 1); if (fear > 0) { hip = Mathf.Lerp(hip, front ? -.95f - .25f * MathF.Sin(phase * 14 + i * 2) : .50f, fear); knee = Mathf.Lerp(knee, front ? 1.45f + .3f * MathF.Sin(phase * 17 + i) : 0, fear); }
            hips[i].Rotation = new(hip, 0, 0); knees[i].Rotation = new(knee, 0, 0);
        }
    }

    /// <summary>A round body along a line of rings, wide and high at each. Tufts are flat pieces between two points: ears, or the strands of a tail.</summary>
    public static ArrayMesh Loft((Vector3 At, float Wide, float High)[] rings, (Vector3 A, Vector3 B, float Wide)[] tufts, int sides = 12)
    {
        var t = new SurfaceTool(); t.Begin(Mesh.PrimitiveType.Triangles); t.SetSmoothGroup(0); int n = rings.Length; for (int i = 0; i < n; i++)
        {
            var way = (rings[Math.Min(i + 1, n - 1)].At - rings[Math.Max(i - 1, 0)].At).Normalized(); var side = Vector3.Right; var up = way.Cross(side).Normalized(); if (Math.Abs(way.Dot(side)) > .9f) up = Vector3.Up; for (int k = 0; k < sides; k++) { float a = k * MathF.Tau / sides; var o = side * (MathF.Cos(a) * rings[i].Wide) + up * (MathF.Sin(a) * rings[i].High); t.AddVertex(rings[i].At + o); }
        }
        for (int i = 0; i + 1 < n; i++) for (int k = 0; k < sides; k++) { int a = i * sides + k, b = i * sides + (k + 1) % sides, c = a + sides, d = b + sides; foreach (int q in new[] { a, b, c, b, d, c }) t.AddIndex(q); }
        int at = n * sides; foreach (var (a, b, wide) in tufts) { var x = Vector3.Right * wide; var z = Vector3.Back * wide * .6f; foreach (var p in new[] { a - x, a + x, a - z, a + z, b }) t.AddVertex(p); foreach (int q in new[] { 0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4 }) t.AddIndex(at + q); at += 5; }
        t.GenerateNormals(); return t.Commit();
    }
}
