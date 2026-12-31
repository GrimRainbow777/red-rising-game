using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Draws every building, tree and lamp of a city. Copies of one model share one draw call: near ones with all details, far ones in their simple form,
/// and those outside the picture not at all. The choice is made again whenever the camera has moved a little.
/// </summary>
public partial class CityField : Node3D
{
    sealed class Kind { public string Name = ""; public byte[]? Room; public Piece Piece = null!; public float[] All = []; public Vector3[] At = []; public float[] Size = []; public MultiMeshInstance3D Near = null!, Far = null!; public int NearSum, FarSum, Count; public float[] Scratch = []; public float Reach; public bool Small, Growth; }
    readonly List<Kind> kinds = []; const int Stride = 20; Vector3 was, looked; float wasFov; bool stale;
    /// <summary>Tells in which room of the city a thing stands, see Stop. Null when there is only one.</summary>
    public Func<Vector3, int>? Rooms; public int Room;
    public bool Low; public float Shadows = 700; public int Shown, Triangles;
    static readonly Aabb Huge = new(new(-60000, -20000, -60000), new(120000, 40000, 120000));

    /// <summary>Every model of this field with its matrix, tint, seed and harm. See Footage4Test.Dump.</summary>
    public IEnumerable<(string Name, float[] Row)> List4Test(int room) => kinds.SelectMany(k => Enumerable.Range(0, k.Count).Where(i => k.Room == null || k.Room[i] == room).Select(i => (k.Name, (float[])[.. k.All.AsSpan(i * Stride, 12), .. k.All.AsSpan(i * Stride + 16, 4)])));
    public void Fill(Dictionary<string, List<Thing>> things) { foreach (var (name, list) in things) Add(name, list); }
    public void Add(string name, List<Thing> list)
    {
        if (list.Count == 0) return; var p = CityParts.Get(name); float big = Math.Max(p.Size.Y, Math.Max(p.Size.X, p.Size.Z)); bool tree = name.StartsWith("tree") || name is "palm" or "cypress" or "shrub", rock = name.StartsWith("rock");
        var k = new Kind { Name = name, Piece = p, Count = list.Count, All = new float[list.Count * Stride], At = new Vector3[list.Count], Size = new float[list.Count], Growth = tree, Small = big < 9 && !tree, Reach = tree ? 260 : rock ? 420 : big < 9 ? 130 : 190 };
        for (int i = 0; i < list.Count; i++)
        {
            var t = list[i]; var (s, c) = MathF.SinCos(t.Yaw); int o = i * Stride; var q = t.Scale; var a = k.All;
            (a[o], a[o + 1], a[o + 2], a[o + 3]) = (c * q.X, 0, s * q.Z, t.At.X); (a[o + 4], a[o + 5], a[o + 6], a[o + 7]) = (0, q.Y, 0, t.At.Y); (a[o + 8], a[o + 9], a[o + 10], a[o + 11]) = (-s * q.X, 0, c * q.Z, t.At.Z);
            (a[o + 12], a[o + 13], a[o + 14], a[o + 15]) = (1, 1, 1, 1); (a[o + 16], a[o + 17], a[o + 18], a[o + 19]) = (t.Tint.R, t.Tint.G, t.Tint.B, Math.Min(t.Seed, .98f) + MathF.Floor(t.Harm)); if (t.Lean is { } b) for (int r = 0; r < 3; r++) (a[o + r * 4], a[o + r * 4 + 1], a[o + r * 4 + 2]) = (b.X[r] * q.X, b.Y[r] * q.Y, b.Z[r] * q.Z);
            k.At[i] = t.At + (t.Lean ?? Basis.Identity).Y * (p.Size.Y * q.Y / 2); k.Size[i] = big * Math.Max(q.X, Math.Max(q.Y, q.Z)) * .5f;
        }
        if (Rooms != null) k.Room = [.. list.Select(t => (byte)Rooms(t.At))]; k.Scratch = new float[k.All.Length]; k.Near = Make(p.Near, !Low || !k.Small); k.Far = Make(p.Far, !k.Small && !tree && !rock); kinds.Add(k); stale = true;
        MultiMeshInstance3D Make(Mesh mesh, bool shade)
        {
            // Without colors of their own the copies would get random ones in the Compatibility renderer.
            var m = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, UseColors = true, Mesh = mesh, InstanceCount = list.Count, VisibleInstanceCount = 0 }; return this.Add(new MultiMeshInstance3D { Multimesh = m, CustomAabb = Huge, CastShadow = shade ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        }
    }

    /// <summary>Says whether the camera has moved enough for a new choice.</summary>
    public bool Look(Camera3D cam, bool force = false)
    {
        if (cam is CityCamera { At.Room: var r } && r != Room) (Room, stale) = (r, true);
        var eye = cam.GlobalPosition; var ahead = -cam.GlobalBasis.Z; if (!force && !stale && eye.DistanceTo(was) < Math.Clamp(eye.Y * .05f, 2, 40) && ahead.Dot(looked) > .9985f && Math.Abs(wasFov - cam.Fov) < 2) return false;
        (was, looked, wasFov, stale) = (eye, ahead, cam.Fov, false); var planes = cam.GetFrustum().Cast<Plane>().ToArray(); Shown = Triangles = 0;
        foreach (var k in kinds)
        {
            // Every pixel counts: what would be smaller than about two of them is left out.
            int near = 0, sum = 17; for (int pass = 0; pass < 2; pass++)
            {
                int n = 0, hash = 17; for (int i = 0; i < k.Count; i++)
                {
                    if (k.Room != null && k.Room[i] != Room) continue;
                    float size = k.Size[i], d = k.At[i].DistanceTo(eye), close = (size * (k.Growth ? 7 : 5) + 50) * (Low ? .45f : 1); bool inNear = d < close; if (inNear != (pass == 0) || d > size * k.Reach * (Low ? .55f : 1)) continue;
                    // Things out of sight can still throw a shadow into it.
                    float slack = size * 1.2f + (d < Shadows && !k.Small ? size * 1.6f + 20 : 6) + d * .03f; bool seen = true; foreach (var p in planes) if (p.DistanceTo(k.At[i]) > slack) { seen = false; break; } if (!seen) continue;
                    Array.Copy(k.All, i * Stride, k.Scratch, n * Stride, Stride); hash = hash * 31 + i; n++;
                }
                var show = pass == 0 ? k.Near : k.Far; if (hash != (pass == 0 ? k.NearSum : k.FarSum) || n != show.Multimesh.VisibleInstanceCount) { if (n > 0) show.Multimesh.Buffer = k.Scratch; show.Multimesh.VisibleInstanceCount = n; show.Visible = n > 0; } if (pass == 0) { near = n; sum = hash; k.NearSum = hash; } else k.FarSum = hash;
                Shown += n; Triangles += n * (pass == 0 ? k.Piece.Triangles : k.Piece.FarTriangles);
            }
        }
        return true;
    }
    /// <summary>Marks what has burned: 0 for untouched, up to 3 for ruins.</summary>
    public void Burn(Func<Vector3, int> harm) { foreach (var k in kinds) for (int i = 0; i < k.Count; i++) { int o = i * Stride + 19; k.All[o] = k.All[o] % 1 + (k.Growth ? 0 : harm(k.At[i])); } stale = true; }
}
