using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The city under the shield in the film of an Iron Rain: every house of the province that is really attacked, where it stands in the city view, one hundredth of its size.
/// The land around it is that of the film, so the houses stand on level ground. Its own floors, such as platforms at sea, come with it.
/// </summary>
public sealed partial class WarTown : Node3D
{
    readonly ShaderMaterial walls = MapArt.Material("war_town"), floors = MapArt.Material("war_town"); IEnumerable<ShaderMaterial> Both => [walls, floors];
    /// <summary>How much of the ground below the shield is a real town: 0 for a lonely hall in the woods, 1 where house stands beside house.</summary>
    public readonly float Dense;
    /// <summary>How much grass there is between the trees, for a place that is no town.</summary>
    public readonly float Meadow;
    /// <param name="wide">The radius of the free ground below the shield.</param>
    /// <param name="roof">How much room there is over a point of it.</param>
    public WarTown(CityPlan plan, Color owner, float wide, Func<float, float, float> roof)
    {
        foreach (var m in Both) { m.SetShaderParameter("sheet", CityParts.Look("wall").GetShaderParameter("sheet")); m.SetShaderParameter("sheet_data", CityParts.Look("wall").GetShaderParameter("sheet_data")); m.SetShaderParameter("owner", owner); m.SetShaderParameter("lamp", plan.Look.Lamp); } floors.SetShaderParameter("plain", true); floors.SetShaderParameter("stone", plan.Look.Paving);
        // Most of the city fills the ground. What lies far outside, such as farms and lonely masts, is left out.
        // Of a city under the rock only what stands above the shafts is there, small and therefore seen from closer by.
        bool deep = plan.Look.Under; float level = deep ? plan.Things["pit_head"][0].At.Y : 0; var all = plan.Things.Where(t => !Green(t.Key)).SelectMany(t => t.Value.Select(x => (Name: t.Key, It: x))).Where(t => !deep || t.It.At.Y > level - 60).ToList(); var big = all.Where(t => CityParts.Size(t.Name).Y * t.It.Scale.Y > 9).ToList(); if (big.Count == 0) return; float reach = big.Select(t => new Vector2(t.It.At.X, t.It.At.Z).DistanceTo(plan.Centre)).Order().ElementAt(big.Count * 86 / 100), k = Math.Clamp(wide / Math.Min(reach, plan.R), .0065f, deep ? .09f : .021f);
        // Low houses would look like a pattern on the ground from so high above. There the shield covers only the middle of the town, and that is larger.
        float high = big.Select(t => CityParts.Size(t.Name).Y * t.It.Scale.Y).Order().ElementAt(big.Count * 9 / 10); if (!deep) k = Math.Max(k, Math.Min(1.3f / high, k * 1.5f));
        // Its main street points away from the camera, as on the first view of a visit.
        float turn = MathF.Atan2(plan.Ahead.X, -plan.Ahead.Y) + 1.15f; var spin = new Basis(Vector3.Up, turn); Vector3 On(Vector3 p) => spin * new Vector3(p.X - plan.Centre.X, p.Y, p.Z - plan.Centre.Y) * k;
        float ground = plan.Plates.Count > 0 ? plan.Plates.Min(p => p.Y) : 0, built = 0; foreach (var group in all.GroupBy(t => t.Name))
        {
            var piece = CityParts.Get(group.Key); var stand = new List<(Transform3D At, Color Own)>(); foreach (var (_, t) in group)
            {
                float land = deep ? level : plan.Y(new(t.At.X, t.At.Z)); bool lifted = !deep && plan.Plates.Any(p => Math.Abs(p.Y - land) < .01f); var at = On(t.At with { Y = Math.Max(0, t.At.Y - (lifted ? ground : land)) }); float tall = piece.Size.Y * t.Scale.Y * k, room = roof(at.X, at.Z) - .35f - at.Y; if (tall < .025f || room < .25f || new Vector2(at.X, at.Z).Length() + Math.Max(piece.Size.X * t.Scale.X, piece.Size.Z * t.Scale.Z) * k * .5f > wide + 1.9f) continue;
                // A tower that would touch the shield is a little lower here than in truth.
                float low = Math.Min(1, room / tall); stand.Add((new(spin * (t.Lean ?? new Basis(Vector3.Up, t.Yaw)) * Basis.FromScale(t.Scale * new Vector3(k, k * low, k)), at), new(t.Tint.R, t.Tint.G, t.Tint.B, Math.Min(t.Seed, .98f)))); built += piece.Size.X * piece.Size.Z * t.Scale.X * t.Scale.Z * k * k;
            }
            if (stand.Count == 0 || Walls(piece.Far) is not { } mesh) continue; var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = stand.Count };
            for (int i = 0; i < stand.Count; i++) { many.SetInstanceTransform(i, stand[i].At); many.SetInstanceColor(i, Colors.White); many.SetInstanceCustomData(i, stand[i].Own); } AddChild(new MultiMeshInstance3D { Multimesh = many, MaterialOverride = walls, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        Dense = MapGeo.Smooth(.06f, .16f, built / (MathF.PI * wide * wide)); Meadow = (1 - Dense) * plan.Look.Lush;
        // The woods and fields between the houses, as plain shapes: from here nobody can tell a leaf, but without them a small place would stand on an empty floor.
        foreach (var kind in plan.Things.Select(t => (Shape: Wood(t.Key), t.Key, t.Value)).Where(t => t.Shape != null).GroupBy(t => t.Shape!))
        {
            var stand = new List<(Transform3D At, Color Own)>(); foreach (var (_, name, value) in kind) foreach (var t in value)
            {
                var size = CityParts.Size(name) * t.Scale * k; float land = deep ? level : plan.Y(new(t.At.X, t.At.Z)); var at = On(t.At with { Y = Math.Max(0, t.At.Y - land) }); if (deep && t.At.Y < level - 60 || size.X < .03f || new Vector2(at.X, at.Z).Length() > wide + 1.5f || roof(at.X, at.Z) < size.Y + .3f) continue;
                var tint = name.StartsWith("lilac") ? new Color("8d6fa8") : name == "farm_field" ? new Color("6f7034") : plan.Look.Green; stand.Add((new(spin * new Basis(Vector3.Up, t.Yaw) * Basis.FromScale(size), at), new(tint.Lightened(.16f).Darkened(.45f * t.Seed) with { A = t.Seed * .98f })));
            }
            if (stand.Count == 0) continue; var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = kind.Key, InstanceCount = stand.Count }; for (int i = 0; i < stand.Count; i++) { many.SetInstanceTransform(i, stand[i].At); many.SetInstanceColor(i, Colors.White with { A = 0 }); many.SetInstanceCustomData(i, stand[i].Own); } AddChild(new MultiMeshInstance3D { Multimesh = many, MaterialOverride = walls, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        var slab = new CityMesh { Mark = new(.9f, 0, 0, 0) }; int floor = 0; if (!deep) foreach (var p in plan.Plates) { float up = (p.Y - ground) * k + .02f; var rim = p.Rim.Select(c => On(new(c.X, 0, c.Y))).ToArray(); if (rim.Any(c => roof(c.X, c.Z) < up + .1f)) continue; var mid = On(new(p.Mid.X, 0, p.Mid.Y)); for (int i = 0; i < rim.Length; i++) { var (a, b) = (rim[i] with { Y = up }, rim[(i + 1) % rim.Length] with { Y = up }); var c = mid with { Y = up }; slab.Quad(c, b, a, c, "ashlar"); slab.Quad(a, b, b with { Y = Math.Max(0, up - .12f) }, a with { Y = Math.Max(0, up - .12f) }, "ashlar"); } floor++; }
        if (floor > 0) AddChild(new MeshInstance3D { Mesh = slab.Done(), MaterialOverride = floors, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    static bool Green(string piece) => piece.StartsWith("tree") || piece.StartsWith("rock") || piece is "acacia" or "ivory_trunk" or "lilac_crown" or "wind_pump" or "palm" or "cypress" or "pine" or "shrub" or "farm_field" or "lamp" or "flag_pole" or "crate" or "torch";
    static Mesh? round, tall, flat;
    /// <summary>What stands for a plant from far away, one unit in size: a round crown, a tall one, or a field. Null for everything else.</summary>
    static Mesh? Wood(string piece) => piece is "cypress" or "pine" ? tall ??= Lifted(new CylinderMesh { TopRadius = 0, BottomRadius = .5f, Height = 1, RadialSegments = 6, Rings = 1, CapBottom = false }, .5f) : piece.StartsWith("tree") || piece is "acacia" or "lilac_crown" or "palm" ? round ??= Crown() : piece == "farm_field" ? flat ??= Lifted(new BoxMesh { Size = new(1, .5f, 1) }, .25f) : null;
    /// <summary>A crown of leaves: an uneven ball with flat faces, dark below.</summary>
    static ArrayMesh Crown()
    {
        const int n = 9, m = 5; var t = new SurfaceTool(); t.Begin(Mesh.PrimitiveType.Triangles); Vector3 On(int i, int j) { i %= n; float a = i * MathF.Tau / n + j * .35f, b = MathF.PI * (j / (float)m - .5f), r = j is 0 or m ? 1 : .84f + .32f * (.5f + .5f * MathF.Sin(i * 2.4f + j * 5.1f)); return new(MathF.Cos(a) * MathF.Cos(b) * .5f * r, .56f + MathF.Sin(b) * .44f * r, MathF.Sin(a) * MathF.Cos(b) * .5f * r); }
        void Face(Vector3 a, Vector3 b, Vector3 c) { var way = (c - a).Cross(b - a); if (way.LengthSquared() < 1e-9f) return; way = way.Normalized(); foreach (var p in new[] { a, b, c }) { float s = .30f + .85f * MapGeo.Smooth(.10f, .85f, p.Y); t.SetNormal((way + (p - new Vector3(0, .5f, 0)) * 1.2f).Normalized()); t.SetColor(new(s, s, s)); t.AddVertex(p); } }
        for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { Face(On(i, j), On(i + 1, j), On(i, j + 1)); Face(On(i + 1, j), On(i + 1, j + 1), On(i, j + 1)); } return t.Commit();
    }
    static ArrayMesh Lifted(PrimitiveMesh of, float up) { var t = new SurfaceTool(); t.AppendFrom(of, 0, new Transform3D(Basis.Identity, new(0, up, 0))); return t.Commit(); }
    static readonly Dictionary<Mesh, Mesh?> cut = [];
    /// <summary>A model without its lights, leaves and cloths, which have materials of another kind.</summary>
    static Mesh? Walls(Mesh of)
    {
        if (cut.TryGetValue(of, out var had)) return had; var own = new ArrayMesh(); var (a, b, c) = (CityParts.Look("wall"), CityParts.Look("built"), CityParts.Look("move")); for (int i = 0; i < of.GetSurfaceCount(); i++) if (of.SurfaceGetMaterial(i) is { } m && (m == a || m == b || m == c)) own.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, of.SurfaceGetArrays(i)); return cut[of] = own.GetSurfaceCount() > 0 ? own : null;
    }
    /// <summary>Called when the kit is dropped, so that nothing holds on to its models.</summary>
    public static void Drop() { cut.Clear(); round = tall = flat = null; }
    /// <summary>The light of this moment.</summary>
    /// <param name="lit">How many of the windows still have power.</param>
    public void Show(Vector3 eye, Vector3 sun, Vector3 horizon, float haze, Vector3 shield, float shine, float burn, float lit) { foreach (var m in Both) { m.SetShaderParameter(Param.Eye, eye); m.SetShaderParameter(Param.Sun, sun); m.SetShaderParameter("horizon", horizon); m.SetShaderParameter("haze", haze); m.SetShaderParameter("shield", shield); m.SetShaderParameter("shine", shine); m.SetShaderParameter("burn", burn); m.SetShaderParameter("lit", lit); } }
}
