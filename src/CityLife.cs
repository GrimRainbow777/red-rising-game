using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Something that follows a path: how far to its side, how high above it, and how fast in meters per second. A negative speed goes the other way around.</summary>
public record struct Mover(float Phase, float Speed, Color Paint, float Side = 0, float Lift = 0, float Size = 1, bool Liveried = false);
public enum Stance { Stands, Cheers }

/// <summary>
/// Everything that moves in a city: people, cars, trams, ships, smoke and lights. Each path is a row of points in one picture, and the graphics card
/// carries the copies along it. The processor only decides which paths are near enough to be seen, and only when the camera has moved.
/// </summary>
public partial class CityLife : Node3D
{
    public const int Points = 64;
    /// <summary>What a group belongs to. Unrest empties the streets of some and fills the squares with others.</summary>
    public enum Part { People, Traffic, Always }
    sealed class Group { public required float[] Data; public required Vector3[] Probe; public Vector3 Mid; public float Reach, Radius; public int Room; public Part Part; public int Count => Data.Length / Stride; }
    sealed class Herd { public readonly List<Group> Fixed = [], Extra = []; public MultiMeshInstance3D? Near, Far; public float Close; public int Room; public float[] Buffer = []; public Piece Piece = null!; }
    const int Stride = 20; readonly Dictionary<string, Herd> herds = []; readonly List<(Vector3[] At, float Length)> rows = []; int fixedRows; readonly List<float> puffs = [], shines = [], drops = [];
    /// <summary>How full the streets are, from 0 to 1.</summary>
    public Func<Vector3, int>? Rooms; int room;
    public float Crowds = 1, Traffic = 1; public bool Low; public int Shown, Triangles; ImageTexture? table; MultiMeshInstance3D? smoke, shine, drift; bool stale = true; static readonly Aabb Huge = new(new(-60000, -20000, -60000), new(120000, 40000, 120000));

    // ------------------------------------------------------------ paths

    /// <summary>Adds a closed path. The corners are kept, and the other points lie evenly between them.</summary>
    public int Path(IReadOnlyList<Vector3> round)
    {
        int n = round.Count; var len = new float[n]; float all = 0; for (int i = 0; i < n; i++) all += len[i] = round[i].DistanceTo(round[(i + 1) % n]);
        var at = new Vector3[Points]; if (n >= Points) for (int i = 0; i < Points; i++) at[i] = round[i * n / Points];
        else
        {
            // Every side gets points by its length. What rounding leaves over goes to the longest one.
            var parts = len.Select(l => Math.Max(1, (int)(l / all * Points))).ToArray(); while (parts.Sum() > Points) parts[Array.IndexOf(parts, parts.Max())]--; while (parts.Sum() < Points) { int best = 0; for (int i = 1; i < n; i++) if (len[i] / parts[i] > len[best] / parts[best]) best = i; parts[best]++; }
            int k = 0; for (int i = 0; i < n; i++) for (int j = 0; j < parts[i]; j++) at[k++] = round[i].Lerp(round[(i + 1) % n], j / (float)parts[i]);
        }
        rows.Add((at, Math.Max(1, all))); return rows.Count - 1;
    }
    public void Move(string piece, int path, IReadOnlyList<Mover> movers, Part part, float reach, bool extra = false)
    {
        if (movers.Count == 0) return; var (at, length) = rows[path]; var d = new float[movers.Count * Stride];
        for (int i = 0, o = 0; i < movers.Count; i++, o += Stride) { var m = movers[i]; (d[o], d[o + 3]) = (m.Side, path); (d[o + 4], d[o + 7]) = (m.Size, m.Phase); (d[o + 8], d[o + 11]) = (m.Lift, m.Speed / length); Dress(d, o, m.Paint, m.Liveried ? 1.5f : 1); }
        Join(piece, d, [.. Enumerable.Range(0, 16).Select(i => at[i * 4])], part, reach, extra);
    }
    static void Dress(float[] d, int o, Color c, float mode) { (d[o + 12], d[o + 13], d[o + 14], d[o + 15]) = (1, 1, 1, 1); (d[o + 16], d[o + 17], d[o + 18], d[o + 19]) = (c.R, c.G, c.B, mode); }
    /// <summary>People who stay where they are.</summary>
    public void Stand(string piece, IReadOnlyList<(Vector3 At, float Yaw, Color Paint, Stance Stance)> people, Part part, bool extra = false, float size = 1)
    {
        if (people.Count == 0) return; var d = new float[people.Count * Stride]; for (int i = 0, o = 0; i < people.Count; i++, o += Stride) { var p = people[i]; var (s, c) = MathF.SinCos(p.Yaw); (d[o], d[o + 2], d[o + 3]) = (c * size, s * size, p.At.X); (d[o + 5], d[o + 7]) = (size, p.At.Y); (d[o + 8], d[o + 10], d[o + 11]) = (-s * size, c * size, p.At.Z); Dress(d, o, p.Paint, p.Stance == Stance.Cheers ? .4f : .2f); }
        Join(piece, d, [.. Enumerable.Range(0, Math.Min(24, people.Count)).Select(i => people[i * people.Count / Math.Min(24, people.Count)].At)], part, 620, extra);
    }
    void Join(string piece, float[] data, Vector3[] probe, Part part, float reach, bool extra)
    {
        var mid = probe.Aggregate((a, b) => a + b) / probe.Length; var g = new Group { Data = data, Probe = probe, Part = part, Reach = reach, Mid = mid, Radius = probe.Max(p => p.DistanceTo(mid)) + 12, Room = Rooms?.Invoke(mid) ?? 0 };
        if (!herds.TryGetValue(piece, out var h)) herds[piece] = h = new(); (extra ? h.Extra : h.Fixed).Add(g); stale = true;
    }

    // ------------------------------------------------------------ smoke and lights

    /// <summary>A column of smoke, steam, ice or fire. Heat of 1 makes flames at its foot.</summary>
    public void Smoke(Vector3 at, float size, float rise, float seconds, Color tint, int count, float heat = 0, float spread = 1, Random? rng = null)
    {
        if (Low) count = Math.Max(3, count / 2); rng ??= Random.Shared; for (int i = 0; i < count; i++) puffs.AddRange([size, 0, 0, at.X, 0, size, 0, at.Y, 0, 0, size, at.Z, tint.R, tint.G, tint.B, tint.A + heat, (i + (float)rng.NextDouble() * .6f) / count, 1 / seconds, rise * (.8f + .4f * (float)rng.NextDouble()), spread]);
    }
    /// <summary>The shine around a lamp. By day it shows only as much as the alpha of its color says.</summary>
    public void Shine(Vector3 at, float size, Color tint) => shines.AddRange([size, 0, 0, at.X, 0, size, 0, at.Y, 0, 0, size, at.Z, tint.R, tint.G, tint.B, tint.A, 0, 0, 0, 0]);
    int fixedPuffs, fixedShines;
    /// <summary>Ends the part that never changes. All that is added later goes away with Clear.</summary>
    public void Seal() => (fixedRows, fixedPuffs, fixedShines) = (rows.Count, puffs.Count, shines.Count);
    public void Clear() { rows.RemoveRange(fixedRows, rows.Count - fixedRows); puffs.RemoveRange(fixedPuffs, puffs.Count - fixedPuffs); shines.RemoveRange(fixedShines, shines.Count - fixedShines); foreach (var h in herds.Values) h.Extra.Clear(); }

    // ------------------------------------------------------------ in the scene

    /// <summary>Hands everything to the graphics card. Called again after the match has changed something.</summary>
    public void Raise(CityLook look)
    {
        var img = new float[Points * Math.Max(1, rows.Count) * 4]; for (int r = 0, o = 0; r < rows.Count; r++) foreach (var p in rows[r].At) { img[o++] = p.X; img[o++] = p.Y; img[o++] = p.Z; img[o++] = 1; }
        var bytes = new byte[img.Length * 4]; Buffer.BlockCopy(img, 0, bytes, 0, bytes.Length); table = ImageTexture.CreateFromImage(Image.CreateFromData(Points, Math.Max(1, rows.Count), false, Image.Format.Rgbaf, bytes)); foreach (var n in new[] { "move", "figure" }) CityParts.Look(n).SetShaderParameter("paths", table);
        foreach (var (name, h) in herds)
        {
            int all = h.Fixed.Sum(g => g.Count) + h.Extra.Sum(g => g.Count); if (h.Near != null && all <= h.Room) continue; h.Room = all + all / 4 + 8; h.Buffer = new float[h.Room * Stride]; bool person = name is "noble" or "soldier" || name.StartsWith("person"); h.Piece = CityParts.Get(name); h.Close = (person ? 60 : 160) * (Low ? .5f : 1);
            h.Near?.QueueFree(); h.Far?.QueueFree(); h.Near = Make(h.Piece.Near, h.Room, person ? "figure" : "move"); h.Far = Make(h.Piece.Far, h.Room, person ? "figure" : "move");
        }
        smoke = Cards(smoke, puffs, "smoke"); shine = Cards(shine, shines, "glow");
        if (drift == null && look.Drift != Drift.None) { int n = Low ? 160 : 520; var r = new Random(3); for (int i = 0; i < n; i++) drops.AddRange([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 1, 1, 1, 1, (float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()]); CityParts.Look("drift").SetShaderParameter("kind", (float)look.Drift); drift = Cards(null, drops, "drift"); }
        stale = true;
    }
    MultiMeshInstance3D Make(Mesh mesh, int room, string? look) => this.Add(new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = room, VisibleInstanceCount = 0 }, MaterialOverride = look == null ? null : CityParts.Look(look), CustomAabb = Huge, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
    MultiMeshInstance3D? Cards(MultiMeshInstance3D? old, List<float> data, string look)
    {
        int n = data.Count / Stride; if (n == 0) { if (old != null) old.Visible = false; return old; } if (old == null || old.Multimesh.InstanceCount != n) { old?.QueueFree(); old = Make(new QuadMesh { Size = new(2, 2) }, n, look); }
        old.Multimesh.Buffer = [.. data]; old.Multimesh.VisibleInstanceCount = n; old.Visible = true; return old;
    }
    public void Refresh() => stale = true;
    static readonly StringName Larger = "larger";

    public void Look(Camera3D cam, bool moved, float night, float above)
    {
        if (shine != null) shine.Visible = shines.Count > 0; CityParts.Look("figure").SetShaderParameter(Larger, 1 + .9f * MapGeo.Smooth(50, 320, above)); if (cam is CityCamera { At.Room: var at } && at != room) (room, stale) = (at, true); if (!moved && !stale) return; stale = false;
        var eye = cam.GlobalPosition; var planes = cam.GetFrustum().Cast<Plane>().ToArray(); Shown = Triangles = 0; float far = Low ? .6f : 1;
        foreach (var h in herds.Values)
        {
            if (h.Near == null) continue; for (int pass = 0; pass < 2; pass++)
            {
                int n = 0; foreach (var g in h.Fixed.Concat(h.Extra))
                {
                    if (Rooms != null && g.Room != room) continue;
                    float d = 1e9f; for (int i = 0; i < g.Probe.Length; i++) d = Math.Min(d, Geometry3D.GetClosestPointToSegment(eye, g.Probe[i], g.Probe[(i + 1) % g.Probe.Length]).DistanceTo(eye)); if (d < h.Close != (pass == 0) || d > g.Reach * far + (g.Part == Part.People ? above * .5f : 0)) continue; bool seen = true; foreach (var p in planes) if (p.DistanceTo(g.Mid) > g.Radius) { seen = false; break; } if (!seen) continue;
                    int show = (int)MathF.Ceiling(g.Count * (g.Part switch { Part.People => Crowds, Part.Traffic => Traffic, _ => 1 }) * (Low && g.Part != Part.Always ? .45f : 1)); Array.Copy(g.Data, 0, h.Buffer, n * Stride, show * Stride); n += show;
                }
                var m = pass == 0 ? h.Near : h.Far!; if (n > 0) m.Multimesh.Buffer = h.Buffer; m.Multimesh.VisibleInstanceCount = n; m.Visible = n > 0; Shown += n; Triangles += n * (pass == 0 ? h.Piece.Triangles : h.Piece.FarTriangles);
            }
        }
    }
}
