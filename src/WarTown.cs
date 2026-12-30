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
        float ground = plan.Plates.Count > 0 ? plan.Plates.Min(p => p.Y) : 0; foreach (var group in all.GroupBy(t => t.Name))
        {
            var piece = CityParts.Get(group.Key); var stand = new List<(Transform3D At, Color Own)>(); foreach (var (_, t) in group)
            {
                float land = deep ? level : plan.Y(new(t.At.X, t.At.Z)); bool lifted = !deep && plan.Plates.Any(p => Math.Abs(p.Y - land) < .01f); var at = On(t.At with { Y = Math.Max(0, t.At.Y - (lifted ? ground : land)) }); float tall = piece.Size.Y * t.Scale.Y * k, room = roof(at.X, at.Z) - .35f - at.Y; if (tall < .025f || room < .25f || new Vector2(at.X, at.Z).Length() + Math.Max(piece.Size.X * t.Scale.X, piece.Size.Z * t.Scale.Z) * k * .5f > wide + 1.9f) continue;
                // A tower that would touch the shield is a little lower here than in truth.
                float low = Math.Min(1, room / tall); stand.Add((new(spin * (t.Lean ?? new Basis(Vector3.Up, t.Yaw)) * Basis.FromScale(t.Scale * new Vector3(k, k * low, k)), at), new(t.Tint.R, t.Tint.G, t.Tint.B, Math.Min(t.Seed, .98f))));
            }
            if (stand.Count == 0 || Walls(piece.Far) is not { } mesh) continue; var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = stand.Count };
            for (int i = 0; i < stand.Count; i++) { many.SetInstanceTransform(i, stand[i].At); many.SetInstanceColor(i, Colors.White); many.SetInstanceCustomData(i, stand[i].Own); } AddChild(new MultiMeshInstance3D { Multimesh = many, MaterialOverride = walls, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        var slab = new CityMesh { Mark = new(.9f, 0, 0, 0) }; int floor = 0; if (!deep) foreach (var p in plan.Plates) { float up = (p.Y - ground) * k + .02f; var rim = p.Rim.Select(c => On(new(c.X, 0, c.Y))).ToArray(); if (rim.Any(c => roof(c.X, c.Z) < up + .1f)) continue; var mid = On(new(p.Mid.X, 0, p.Mid.Y)); for (int i = 0; i < rim.Length; i++) { var (a, b) = (rim[i] with { Y = up }, rim[(i + 1) % rim.Length] with { Y = up }); var c = mid with { Y = up }; slab.Quad(c, b, a, c, "ashlar"); slab.Quad(a, b, b with { Y = Math.Max(0, up - .12f) }, a with { Y = Math.Max(0, up - .12f) }, "ashlar"); } floor++; }
        if (floor > 0) AddChild(new MeshInstance3D { Mesh = slab.Done(), MaterialOverride = floors, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    static bool Green(string piece) => piece.StartsWith("tree") || piece.StartsWith("rock") || piece is "acacia" or "ivory_trunk" or "lilac_crown" or "wind_pump" or "palm" or "cypress" or "pine" or "shrub" or "farm_field" or "lamp" or "flag_pole" or "crate" or "torch";
    static readonly Dictionary<Mesh, Mesh?> cut = [];
    /// <summary>A model without its lights, leaves and cloths, which have materials of another kind.</summary>
    static Mesh? Walls(Mesh of)
    {
        if (cut.TryGetValue(of, out var had)) return had; var own = new ArrayMesh(); var (a, b, c) = (CityParts.Look("wall"), CityParts.Look("built"), CityParts.Look("move")); for (int i = 0; i < of.GetSurfaceCount(); i++) if (of.SurfaceGetMaterial(i) is { } m && (m == a || m == b || m == c)) own.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, of.SurfaceGetArrays(i)); return cut[of] = own.GetSurfaceCount() > 0 ? own : null;
    }
    /// <summary>Called when the kit is dropped, so that nothing holds on to its models.</summary>
    public static void Drop() => cut.Clear();
    /// <summary>The light of this moment.</summary>
    /// <param name="lit">How many of the windows still have power.</param>
    public void Show(Vector3 eye, Vector3 sun, Vector3 horizon, float haze, Vector3 shield, float shine, float burn, float lit) { foreach (var m in Both) { m.SetShaderParameter(Param.Eye, eye); m.SetShaderParameter(Param.Sun, sun); m.SetShaderParameter("horizon", horizon); m.SetShaderParameter("haze", haze); m.SetShaderParameter("shield", shield); m.SetShaderParameter("shine", shine); m.SetShaderParameter("burn", burn); m.SetShaderParameter("lit", lit); } }
}
