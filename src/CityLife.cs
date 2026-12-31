using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Something that follows a path: how far to its side, how high above it, and how fast in meters per second. A negative speed goes the other way around.
/// People also have a stance; the alpha of their paint says how new their clothes are.</summary>
public record struct Mover(float Phase, float Speed, Color Paint, float Side = 0, float Lift = 0, float Size = 1, bool Liveried = false, Stance Stance = Stance.Stands);
/// <summary>What a person does, in the numbers of town_figure.gdshader. Whoever Stands on a path walks. Stands also lets the figure choose what suits it, see Wardrobe.</summary>
public enum Stance { Stands, Marches, Carries, Dances, Flies, Cheers, Bears, Talks, Guards, Works, Sits, Steers, Reads, Waits, Kneels, Salutes }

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
    sealed class Herd { public readonly List<Group> Fixed = [], Extra = []; public readonly MultiMeshInstance3D?[] Forms = new MultiMeshInstance3D?[3]; public readonly float[][] Buffers = [[], [], []]; public readonly int[] Count = new int[3]; public float Close; public int Room; public Piece Piece = null!; public bool Person; public MultiMeshInstance3D? Near => Forms[0]; }
    const int Stride = 20; readonly Dictionary<string, Herd> herds = []; readonly List<(Vector3[] At, float Length)> rows = []; int fixedRows; readonly List<float> puffs = [], shines = [], drops = [];
    /// <summary>How full the streets are, from 0 to 1.</summary>
    public Func<Vector3, int>? Rooms; int room;
    public float Crowds = 1, Traffic = 1; public bool Low; public int Shown, Triangles, Flakes = 1; ImageTexture? table; MultiMeshInstance3D? smoke, shine, drift; bool stale = true; static readonly Aabb Huge = new(new(-60000, -20000, -60000), new(120000, 40000, 120000));

    // ------------------------------------------------------------ paths

    /// <summary>Adds a closed path. The corners are kept, and the other points lie evenly between them, and Place may put them on the ground or beside a house.</summary>
    public int Path(IReadOnlyList<Vector3> round, Func<Vector3, Vector3>? place = null)
    {
        int n = round.Count; var len = new float[n]; float all = 0; for (int i = 0; i < n; i++) all += len[i] = round[i].DistanceTo(round[(i + 1) % n]);
        var at = new Vector3[Points]; if (n >= Points) for (int i = 0; i < Points; i++) at[i] = round[i * n / Points];
        else
        {
            // Every side gets points by its length. What rounding leaves over goes to the longest one.
            var parts = len.Select(l => Math.Max(1, (int)(l / all * Points))).ToArray(); while (parts.Sum() > Points) parts[Array.IndexOf(parts, parts.Max())]--; while (parts.Sum() < Points) { int best = 0; for (int i = 1; i < n; i++) if (len[i] / parts[i] > len[best] / parts[best]) best = i; parts[best]++; }
            int k = 0; for (int i = 0; i < n; i++) for (int j = 0; j < parts[i]; j++) at[k++] = round[i].Lerp(round[(i + 1) % n], j / (float)parts[i]);
        }
        if (place != null) for (int i = 0; i < Points; i++) at[i] = place(at[i]);
        rows.Add((at, Math.Max(1, all))); return rows.Count - 1;
    }
    /// <summary>The same round with its points evenly far apart. A boat needs this: whoever stands on its deck is a certain share of the whole way ahead of its middle, and would else run over the bow where the points lie far apart.</summary>
    public static Vector3[] Even(IReadOnlyList<Vector3> round)
    {
        int n = round.Count, k = 0; float all = 0, behind = 0; for (int i = 0; i < n; i++) all += round[i].DistanceTo(round[(i + 1) % n]); var at = new Vector3[Points];
        for (int i = 0; i < Points; i++) { float want = all * i / Points, side; while (behind + (side = round[k].DistanceTo(round[(k + 1) % n])) < want && k < n - 1) { behind += side; k++; } at[i] = round[k].Lerp(round[(k + 1) % n], side > 0 ? Math.Min(1, (want - behind) / side) : 0); }
        return at;
    }
    public float Length(int path) => rows[path].Length;
    public void Move(string piece, int path, IReadOnlyList<Mover> movers, Part part, float reach, bool extra = false)
    {
        if (movers.Count == 0) return; piece = Wardrobe.Model(piece); var (at, length) = rows[path]; var d = new float[movers.Count * Stride]; bool person = CityParts.Get(piece).Mid != null;
        // The shader of the people wants to know their speed in meters, for the length of their steps.
        for (int i = 0, o = 0; i < movers.Count; i++, o += Stride) { var m = movers[i]; (d[o], d[o + 3]) = (m.Side, path); (d[o + 4], d[o + 7]) = (m.Size, m.Phase); (d[o + 8], d[o + 11]) = (m.Lift, m.Speed / length); if (person) d[o + 1] = MathF.Abs(m.Speed) / m.Size; Dress(d, o, m.Paint, person ? Act(Wardrobe.Walk(piece, m.Stance), m.Paint, 0) : m.Liveried ? 1.5f : 1); }
        Join(piece, d, [.. Enumerable.Range(0, 16).Select(i => at[i * 4])], part, reach, extra); if (person) return;
        // Nothing drives itself: whoever steers it goes along.
        foreach (var (x, up, z, who, does) in Wardrobe.Riders(piece)) { var all = movers.Select((m, i) => (m, i, Who: Wardrobe.Of(who, Zone.Port, i * 7 + (int)(m.Phase * 9999)))); foreach (var g in all.GroupBy(q => q.Who.Figure)) Move(g.Key, path, [.. g.Select(q => q.m with { Phase = q.m.Phase + z * q.m.Size * Math.Sign(q.m.Speed) / length, Side = q.m.Side + x * q.m.Size, Lift = q.m.Lift + up * q.m.Size, Size = 1, Paint = q.Who.Paint, Stance = does })], part, 260, extra); }
    }
    static float Act(Stance s, Color c, int stays) => (int)s + stays + Math.Clamp(1 - c.A, 0, 1) * .9f;
    static void Dress(float[] d, int o, Color c, float mode) { (d[o + 12], d[o + 13], d[o + 14], d[o + 15]) = (1, 1, 1, 1); (d[o + 16], d[o + 17], d[o + 18], d[o + 19]) = (c.R, c.G, c.B, mode); }
    /// <summary>People who stay where they are.</summary>
    public void Stand(string piece, IReadOnlyList<(Vector3 At, float Yaw, Color Paint, Stance Stance)> people, Part part, bool extra = false, float size = 1)
    {
        if (people.Count == 0) return; piece = Wardrobe.Model(piece); var d = new float[people.Count * Stride]; for (int i = 0, o = 0; i < people.Count; i++, o += Stride) { var p = people[i]; var (s, c) = MathF.SinCos(p.Yaw); (d[o], d[o + 2], d[o + 3]) = (c * size, s * size, p.At.X); (d[o + 5], d[o + 7]) = (size, p.At.Y); (d[o + 8], d[o + 10], d[o + 11]) = (-s * size, c * size, p.At.Z); Dress(d, o, p.Paint, Act(Wardrobe.Stay(piece, p.Stance, i), p.Paint, 16)); }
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
            int all = h.Fixed.Sum(g => g.Count) + h.Extra.Sum(g => g.Count); if (h.Near != null && all <= h.Room) continue; h.Room = all + all / 4 + 8; h.Piece = CityParts.Get(name); h.Person = h.Piece.Mid != null; h.Close = 160 * (Low ? .5f : 1);
            for (int i = 0; i < 3; i++) { h.Forms[i]?.QueueFree(); h.Forms[i] = null; if (i == 1 && !h.Person) continue; h.Buffers[i] = new float[h.Room * Stride]; h.Forms[i] = Make(i == 0 ? h.Piece.Near : i == 1 ? h.Piece.Mid! : h.Piece.Far, h.Room, h.Person ? "figure" : "move"); if (h.Person && i < 2 && !Low) h.Forms[i]!.CastShadow = GeometryInstance3D.ShadowCastingSetting.On; }
        }
        smoke = Cards(smoke, puffs, "smoke"); shine = Cards(shine, shines, "glow");
        if (drift == null && look.Drift != Drift.None) { int n = (Low ? 160 : 520) * Flakes; var r = new Random(3); for (int i = 0; i < n; i++) drops.AddRange([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 1, 1, 1, 1, (float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()]); CityParts.Look("drift").SetShaderParameter("kind", (float)look.Drift); drift = Cards(null, drops, "drift"); }
        stale = true;
    }
    MultiMeshInstance3D Make(Mesh mesh, int room, string? look) => this.Add(new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = room, VisibleInstanceCount = 0 }, MaterialOverride = look == null ? null : CityParts.Look(look), CustomAabb = Huge, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
    MultiMeshInstance3D? Cards(MultiMeshInstance3D? old, List<float> data, string look)
    {
        int n = data.Count / Stride; if (n == 0) { if (old != null) old.Visible = false; return old; } if (old == null || old.Multimesh.InstanceCount != n) { old?.QueueFree(); old = Make(new QuadMesh { Size = new(2, 2) }, n, look); }
        old.Multimesh.Buffer = [.. data]; old.Multimesh.VisibleInstanceCount = n; old.Visible = true; return old;
    }
    public void Refresh() => stale = true;
    static readonly StringName Larger = "larger", Clearing = "clearing"; float cleared = -1;

    const float First = 13, Second = 48; float next; public int Form4Test = -1;
    /// <summary>Decides who is seen and in which form. People who are near are told apart one by one, everything else in groups.</summary>
    public void Look(Camera3D cam, bool moved, float night, float above, float clock)
    {
        float larger = Grown = 1 + .9f * MapGeo.Smooth(50, 320, above); if (shine != null) shine.Visible = shines.Count > 0; CityParts.Look("figure").SetShaderParameter(Larger, larger);
        // From high up nothing drives or flies right before the eyes. In the streets it does.
        float clearing = cam is CityCamera c ? 110 * MapGeo.Smooth(130, 260, c.Away) : 0; if (clearing != cleared) { cleared = clearing; foreach (var n in new[] { "move", "figure" }) CityParts.Look(n).SetShaderParameter(Clearing, clearing); }
        if (cam is CityCamera { At.Room: var at0 } && at0 != room) (room, stale) = (at0, true);
        // Walkers come nearer by themselves, so the picture is put in order a few times each second even when nobody turns the camera.
        if (!moved && !stale && (above > Second * 1.5f || Math.Abs(clock - next) < .3f)) return; stale = false; next = clock;
        var eye = cam.GlobalPosition; var planes = cam.GetFrustum().Cast<Plane>().ToArray(); Shown = Triangles = 0; float far = Low ? .6f : 1, first = First * (Low ? .5f : 1), second = Second * (Low ? .5f : 1);
        bool Seen(Vector3 at, float r) { foreach (var p in planes) if (p.DistanceTo(at) > r) return false; return true; }
        foreach (var h in herds.Values)
        {
            if (h.Near == null) continue; h.Count.AsSpan().Clear(); foreach (var g in h.Fixed.Concat(h.Extra))
            {
                if (Rooms != null && g.Room != room) continue;
                float most = g.Reach * far + (g.Part == Part.People ? above * .5f : 0); if (eye.DistanceTo(g.Mid) - g.Radius > most || !Seen(g.Mid, g.Radius)) continue;
                float d = 1e9f; for (int i = 0; i < g.Probe.Length; i++) d = Math.Min(d, Geometry3D.GetClosestPointToSegment(eye, g.Probe[i], g.Probe[(i + 1) % g.Probe.Length]).DistanceTo(eye)); if (d > most) continue;
                int show = (int)MathF.Ceiling(g.Count * (g.Part switch { Part.People => Crowds, Part.Traffic => Traffic, _ => 1 }) * (Low && g.Part != Part.Always ? .45f : 1));
                if (!h.Person || d > second + 6) { Put(h, h.Person || d >= h.Close ? 2 : 0, g.Data, 0, show); continue; }
                for (int i = 0, o = 0; i < show; i++, o += Stride) { var at = Where(g.Data, o, clock); if (!Seen(at, 3)) continue; float e = at.DistanceTo(eye); Put(h, Form4Test >= 0 ? Form4Test : e < first ? 0 : e < second ? 1 : 2, g.Data, o, 1); }
            }
            for (int i = 0; i < 3; i++) if (h.Forms[i] is { } m) { int n = h.Count[i]; if (n > 0) m.Multimesh.Buffer = h.Buffers[i]; m.Multimesh.VisibleInstanceCount = n; m.Visible = n > 0; Shown += n; Triangles += n * (i == 0 ? h.Piece.Triangles : i == 1 ? h.Piece.MidTriangles : h.Piece.FarTriangles); }
        }
    }
    static void Put(Herd h, int form, float[] data, int from, int count) { Array.Copy(data, from, h.Buffers[form], h.Count[form] * Stride, count * Stride); h.Count[form] += count; }
    /// <summary>Where somebody is now. The same sum as in town_path.gdshaderinc, without the turns.</summary>
    Vector3 Where(float[] d, int o, float clock)
    {
        if (d[o + 15 + 4] >= 16) return new(d[o + 3], d[o + 7] + 1, d[o + 11]); var at = rows[(int)(d[o + 3] + .5f)].At; float t = d[o + 7] + clock * d[o + 11]; t = (t - MathF.Floor(t)) * Points; int i = Math.Min((int)t, Points - 1); return at[i].Lerp(at[(i + 1) % Points], t - i) + new Vector3(0, 1 + d[o + 8], 0);
    }
    /// <summary>Counts the people and looks for those who stand or walk in walls, in water, under the ground or in the air.</summary>
    public string Check4Test(CityPlan plan)
    {
        int all = 0, walk = 0; var bad = new Dictionary<string, (int N, Vector3 At)>(); void Ask(Vector3 p, string who, string how, int many) { var q = new Vector2(p.X, p.Z); float land = plan.Y(q); float floor = plan.Plates.Where(k => k.Y < p.Y + 4 && k.Has(q)).Select(k => k.Y).Append(plan.Ground && plan.Kind.RoomOf(p) == 0 ? plan.Bare(q) : -1e6f).Max(); string? why = p.Y < floor - .6f ? "buried" : p.Y < plan.Water - .5f && land < plan.Water && !plan.Kind.Drained(q) ? "drowned" : null; bool on = Math.Abs(p.Y - Math.Max(land, plan.Water)) < 1.2f; foreach (var r in plan.Roofs) { var f = r.Front.Normalized(); var d = q - r.At; if (Math.Abs(d.Dot(f)) < r.D / 2 - 1.2f && Math.Abs(d.Dot(new(-f.Y, f.X))) < r.W / 2 - 1.2f && p.Y < r.Top - 2 && p.Y > land - 1) why ??= "in a house"; if (d.Length() < (r.W + r.D) / 2 + 4 && Math.Abs(p.Y - r.Top) < 2) on = true; } if (!on) why ??= "in the air"; if (why == null) return; var k = $"{how} {why}"; bad[k] = (bad.GetValueOrDefault(k).N + many, bad.TryGetValue(k, out var b) ? b.At : p); }
        foreach (var (key, h) in herds) if (h.Person || CityParts.Get(key).Mid != null) foreach (var g in h.Fixed.Concat(h.Extra)) { all += g.Count; if (g.Data[19] % 16 is >= 4 and < 5) continue; if (g.Data[19] >= 16) for (int i = 0; i < g.Count; i++) Ask(new(g.Data[i * Stride + 3], g.Data[i * Stride + 7], g.Data[i * Stride + 11]), key, "stands", 1); else { walk += g.Count; if (g.Data[8] < .5f) foreach (var p in rows[(int)(g.Data[3] + .5f)].At.Where((_, i) => i % 4 == 0)) Ask(p, key, "walks", 1); } }
        return $"{all} people, {walk} walk; {string.Join("; ", bad.OrderByDescending(b => b.Value.N).Select(b => $"{b.Value.N} {b.Key} e.g. {b.Value.At:0}"))}";
    }
    /// <summary>Everybody and everything that moves, where it is at this moment: the place, the way ahead, the size, the paint and the stance (16 and more for those who stay). See Footage4Test.Dump.</summary>
    public Dictionary<string, float[][]> List4Test(float clock, int room) => herds.ToDictionary(h => h.Key, h => h.Value.Fixed.Concat(h.Value.Extra).Where(g => Rooms == null || g.Room == room).SelectMany(g => Enumerable.Range(0, g.Count).Select(i =>
    {
        var d = g.Data; int o = i * Stride; var at = Where(d, o, clock) - new Vector3(0, 1, 0); if (d[o + 19] >= 16) return (float[])[at.X, at.Y, at.Z, d[o + 2], 0, d[o + 10], new Vector3(d[o], 0, d[o + 8]).Length(), d[o + 16], d[o + 17], d[o + 18], d[o + 19]];
        var to = (Where(d, o, clock + .5f) - at - new Vector3(0, 1, 0)).Normalized(); at += (to with { Y = 0 }).Normalized().Cross(Vector3.Down) * d[o]; return [at.X, at.Y, at.Z, to.X, to.Y, to.Z, d[o + 4], d[o + 16], d[o + 17], d[o + 18], d[o + 19]];
    })).ToArray());
    /// <summary>All columns of smoke: size, place, tint with the heat in its alpha, and how high they rise.</summary>
    public float[][] Smokes4Test => [.. puffs.Chunk(Stride).GroupBy(q => (q[3], q[7], q[11])).Select(g => g.First()).Select(q => new[] { q[0], q[3], q[7], q[11], q[12], q[13], q[14], q[15], q[18], q[17] })];
    /// <summary>The nth of all whose figure begins with this name, wherever they are now.</summary>
    public (Vector3 At, Vector3 Toward)? Find4Test(string name, int n, float clock)
    {
        if (name == "flies") foreach (var g in herds.Values.SelectMany(h => h.Fixed)) if (g.Data[19] is >= 4 and < 5 && g.Data[1] > 0 && n-- == 0) { var a = Where(g.Data, 0, clock); return (a, ((Where(g.Data, 0, clock + .5f) - a) with { Y = 0 }).Normalized()); }
        foreach (var (key, h) in herds.OrderBy(p => p.Key)) if (n >= 0 && key.StartsWith(name)) foreach (var g in h.Extra.Concat(h.Fixed)) if (n < g.Count) { var d = g.Data; int o = n * Stride; if (d[o + 19] >= 16) return (Where(d, o, clock), new(d[o + 2], 0, d[o + 10])); var at = Where(d, o, clock); var to = (Where(d, o, clock + .5f) - at) with { Y = 0 }; return (at + to.Normalized().Cross(Vector3.Down) * d[o], to.Normalized()); } else n -= g.Count;
        return null;
    }
}
