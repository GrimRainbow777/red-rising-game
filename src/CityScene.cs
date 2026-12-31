using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Everything that one open city consists of. The heavy parts are made on another thread by Prepare, and Raise brings them into the scene over a few frames.</summary>
public partial class CityScene : Node3D
{
    public CityPlan Plan = null!; public CitySky Sky = null!; public CityField Field = null!; public CityLife Life = null!; public CityScreens Screens = null!; public bool Low;
    ArrayMesh[] ground = []; ArrayMesh built = null!; Image plan = null!, depths = null!; ArrayMesh? roof, vaults, sea; Resource[] read = []; Sheet[] sheets = [];

    /// <summary>What the city has to show of the match when it opens.</summary>
    public CityState.Facts Facts = null!; public int Turn; public CityWeather Weather = null!;
    /// <summary>How long each part took, in milliseconds.</summary>
    public string Times4Test = "";

    // ------------------------------------------------------------ on the other thread

    public void Prepare(int region, bool low)
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); void Note(string what) { Times4Test += $"{what} {w.ElapsedMilliseconds}, "; w.Restart(); }
        Low = low; CityParts.Load(); read = CitySky.Read(CityLook.Of(region), low); Note("kit"); Plan = new CityPlan(region); Life = this.Add(new CityLife { Low = low, Rooms = Rooms }); new CityPeople(Plan, Life).Fill(); Note("plan");
        var paint = Task.Run(() => Image.CreateFromData(CityPlan.Pixels, CityPlan.Pixels, false, Image.Format.Rgba8, Plan.Paint()));
        ground = Plan.Ground ? Land() : []; if (Plan.Kind.Covered) roof = Cover(); built = Built(); if (Plan.Look.Glass) vaults = Vaults(); depths = Depths(); sheets = [.. Plan.Kind.Sheets(low), .. Plan.Lanes() is { } lanes ? [new Sheet(lanes, "lanes", m => { m.SetShaderParameter("paving", Plan.Look.Paving); m.SetShaderParameter("street", Plan.Look.Street); })] : Array.Empty<Sheet>()]; sea = Plan.Kind.Sea(low) ?? (Plan.Look.Swell > 0 ? Waves() : null); plan = paint.Result; Note("meshes");
    }

    /// <summary>The land in sixteen pieces, so that those behind the camera cost nothing.</summary>
    ArrayMesh[] Land()
    {
        const int parts = 4; int n = Plan.Lines.Length, step = Low ? 2 : 1; var l = Plan.Lines; var h = Plan.Heights; var made = new ArrayMesh[parts * parts];
        for (int q = 0; q < parts * parts; q++)
        {
            int x0 = q % parts * (n - 1) / parts / 2 * 2, x1 = (q % parts + 1) * (n - 1) / parts / 2 * 2, z0 = q / parts * (n - 1) / parts / 2 * 2, z1 = (q / parts + 1) * (n - 1) / parts / 2 * 2; if (q % parts == parts - 1) x1 = n - 1; if (q / parts == parts - 1) z1 = n - 1; int w = x1 - x0 + 1, d = z1 - z0 + 1;
            var v = new Vector3[w * d]; var nor = new Vector3[v.Length]; var ix = new int[(w - 1) * (d - 1) * 6];
            for (int j = 0, i = 0; j < d; j++) for (int k = 0; k < w; k++, i++)
            {
                int x = x0 + k, z = z0 + j, a = Math.Max(x - 1, 0), b = Math.Min(x + 1, n - 1), c = Math.Max(z - 1, 0), e = Math.Min(z + 1, n - 1); v[i] = new(l[x], h[z * n + x], l[z]);
                nor[i] = new Vector3(-(h[z * n + b] - h[z * n + a]) / (l[b] - l[a]), 1, -(h[e * n + x] - h[c * n + x]) / (l[e] - l[c])).Normalized();
            }
            for (int j = 0, i = 0; j < d - 1; j++) for (int k = 0; k < w - 1; k++) { int a = j * w + k; (ix[i++], ix[i++], ix[i++], ix[i++], ix[i++], ix[i++]) = (a, a + 1, a + w, a + 1, a + w + 1, a + w); }
            made[q] = Mesh(v, nor, ix);
        }
        return made;
    }
    /// <summary>A sea that is fine enough around the city for real waves, and wide at the horizon.</summary>
    ArrayMesh Waves() { int n = Low ? 91 : 181; float At(int i) { float t = i * 2f / (n - 1) - 1; return MathF.Sign(t) * (Math.Abs(t) * 1700 + 28300 * MathF.Pow(Math.Abs(t), 9)); } return CityPlan.Surface(n, n, (i, j) => new(At(i), 0, At(j))); }
    /// <summary>The clear vaults that hold the air in: one over every deck, or one over the whole city. Each follows the edge of its floor and is as high as the towers below it need.</summary>
    ArrayMesh Vaults()
    {
        // A mast may stand through the glass, but a roof stays under it.
        const int levels = 10; var v = new List<Vector3>(); var nor = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>();
        void Over(Vector2[] rim, Vector2 mid, float reach, float foot, int parts)
        {
            float top = Plan.Roofs.Where(r => r.At.DistanceTo(mid) < reach && r.Top - foot < 300).Select(r => r.Top - foot + 30 + 60 * r.At.DistanceTo(mid) / reach).DefaultIfEmpty(60).Max(), high = Math.Max(top, reach * .34f); int first = v.Count, n = rim.Length * parts;
            for (int k = 0; k <= levels; k++) for (int i = 0; i <= n; i++)
            {
                int c = i / parts % rim.Length; var p = rim[c].Lerp(rim[(c + 1) % rim.Length], i % parts / (float)parts) - mid; float a = k * MathF.PI / 2 / levels, wide = MathF.Pow(MathF.Cos(a), .55f); if (k == levels) wide = 0;
                v.Add(new(mid.X + p.X * wide, foot + high * MathF.Sin(a), mid.Y + p.Y * wide)); var o = p.Normalized(); nor.Add(new Vector3(o.X * MathF.Cos(a) / reach, MathF.Sin(a) / high, o.Y * MathF.Cos(a) / reach).Normalized()); uv.Add(new(i, k));
            }
            for (int k = 0; k < levels; k++) for (int i = 0; i < n; i++) { int a = first + k * (n + 1) + i, b = a + n + 1; ix.AddRange([a, b, a + 1, a + 1, b, b + 1]); }
        }
        if (Plan.Plates.Count > 0) foreach (var k in Plan.Plates) Over(k.Rim, k.Mid, k.Reach, k.Y + 1, Math.Max(1, 32 / k.Rim.Length)); else Over([.. Enumerable.Range(0, 48).Select(i => Plan.Centre + Vector2.FromAngle(i * MathF.Tau / 48) * Plan.R * 1.13f)], Plan.Centre, Plan.R * 1.13f, 0, 1);
        var all = new Godot.Collections.Array(); all.Resize((int)Godot.Mesh.ArrayType.Max); all[(int)Godot.Mesh.ArrayType.Vertex] = v.ToArray(); all[(int)Godot.Mesh.ArrayType.Normal] = nor.ToArray(); all[(int)Godot.Mesh.ArrayType.TexUV] = uv.ToArray(); all[(int)Godot.Mesh.ArrayType.TexUV2] = new Vector2[v.Count]; all[(int)Godot.Mesh.ArrayType.Index] = ix.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, all); return m;
    }
    public static ArrayMesh Mesh(Vector3[] v, Vector3[] n, int[] ix) { var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = v; a[(int)Godot.Mesh.ArrayType.Normal] = n; a[(int)Godot.Mesh.ArrayType.Index] = ix; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a); return m; }

    /// <summary>The rock above a cavern, seen from below.</summary>
    ArrayMesh Cover()
    {
        const int n = 141; float reach = Plan.R * 1.5f; var v = new Vector3[n * n]; var nor = new Vector3[v.Length]; var ix = new int[(n - 1) * (n - 1) * 6]; float H(int i, int j) => Plan.Roof(At(i, j)); Vector2 At(int i, int j) => new((i / (n - 1f) * 2 - 1) * reach, (j / (n - 1f) * 2 - 1) * reach);
        for (int j = 0, i = 0; j < n; j++) for (int k = 0; k < n; k++, i++) { var p = At(k, j); v[i] = new(p.X, H(k, j), p.Y); float s = 2 * reach / (n - 1) * 2; nor[i] = new Vector3(Plan.Roof(p + new Vector2(s / 2, 0)) - Plan.Roof(p - new Vector2(s / 2, 0)), -s, Plan.Roof(p + new Vector2(0, s / 2)) - Plan.Roof(p - new Vector2(0, s / 2))).Normalized(); }
        for (int j = 0, i = 0; j < n - 1; j++) for (int k = 0; k < n - 1; k++) { int a = j * n + k; (ix[i++], ix[i++], ix[i++], ix[i++], ix[i++], ix[i++]) = (a, a + n, a + 1, a + 1, a + n, a + n + 1); } return Mesh(v, nor, ix);
    }

    /// <summary>What has to fit the land exactly: bases of houses, floors with their edges, and bridges.</summary>
    ArrayMesh Built()
    {
        var m = new CityMesh(); foreach (var b in Plan.Bases) m.Box(new(b.At.X, (b.Low + b.High) / 2, b.At.Y), new(b.W, b.High - b.Low, b.D), b.Front, "ashlar", "paving");
        foreach (var k in Plan.Plates) Edge(m, k); foreach (var b in Plan.Bridges) Span(m, b.From, b.To, b.Width, b.YFrom, b.YTo);
        if (Plan.Elevator is { } top) foreach (var (x, z) in new[] { (-3f, 0f), (3f, 0f), (0f, 4f) }) { m.Mark = new(1, 0, 0, 0); m.Bar(top + new Vector3(x, -30, z), top + new Vector3(x * .4f, 12000, z * .4f), 1.3f, 1.3f, "steel"); }
        if (Plan.Common is { } common) Commons(m, common);
        foreach (var (at, yaw, length, done) in Plan.Hulls) Frame(m, at, yaw, length, done); Plan.Kind.Shape(m, Low); return m.Done();
    }
    /// <summary>What stands on the common of a mine: the great screen, the gallows, and the lift that nobody from here may take.</summary>
    void Commons(CityMesh m, Vector2 at)
    {
        var (a, r) = (Plan.Ahead, Plan.Right); float y = Plan.Y(at); Vector3 P(float x, float up, float z) { var p = at + r * x + a * z; return new(p.X, y + up, p.Y); }
        m.Mark = new(.9f, .6f, 0, 0); foreach (int e in new[] { -1, 1 }) { m.Bar(P(e * 13, 0, 30), P(e * 13, 23, 30), 1.4f, 1.4f, "steel"); m.Bar(P(e * 13, 0, 36), P(e * 13, 16, 30.5f), .7f, .7f, "rust"); } foreach (float h in new[] { 7.4f, 21.6f }) m.Bar(P(-13, h, 30), P(13, h, 30), 1, 1, "steel");
        m.Mark = new(1, .5f, 0, 0); m.Box(P(0, 14.5f, 30.6f), new(25, 13.6f, .7f), a, "steel"); m.Mark = new(1, 0, 0, .25f); m.Quad(P(12.2f, 8.1f, 30.1f), P(-12.2f, 8.1f, 30.1f), P(-12.2f, 20.9f, 30.1f), P(12.2f, 20.9f, 30.1f), "news");
        m.Mark = new(.8f, .8f, 0, 0); m.Box(P(-17, .9f, 6), new(9, 1.8f, 5), a, "patch", "rust"); foreach (int e in new[] { -1, 1 }) m.Bar(P(-17 + e * 3.4f, 1.8f, 6), P(-17 + e * 3.4f, 8.4f, 6), .4f, .4f, "rust"); m.Bar(P(-21.4f, 8.4f, 6), P(-12.6f, 8.4f, 6), .45f, .45f, "rust");
    }
    void Edge(CityMesh m, Plate k)
    {
        bool space = Plan.Look.Site == Site.Deck;
        for (int i = 0; i < k.Rim.Length; i++)
        {
            var a = k.Rim[i]; var b = k.Rim[(i + 1) % k.Rim.Length]; var o = (b - a).Normalized(); o = new(o.Y, -o.X); m.Mark = new(1, .4f, 0, 0);
            // A parapet with a line of light, and below it the hull of a deck.
            m.Wall(b, a, k.Y - .2f, k.Y + 1.1f, "concrete"); m.Wall(a + o * -.8f, b + o * -.8f, k.Y, k.Y + 1.1f, "concrete"); m.Quad(V(a, 1.1f), V(b, 1.1f), V(b - o * .8f, 1.1f), V(a - o * .8f, 1.1f), "marble");
            m.Wall(b, a, k.Y - 7, k.Y - .2f, space ? "armor" : "steel"); m.Mark = new(1, 0, .8f, 0); m.Wall(b + o * .15f, a + o * .15f, k.Y - 2.6f, k.Y - 2.1f, "lamp"); m.Mark = new(.8f, .5f, 0, 0);
            Vector2 c = k.Mid + (a - k.Mid) * .82f, d = k.Mid + (b - k.Mid) * .82f, e = k.Mid + (a - k.Mid) * .42f, f = k.Mid + (b - k.Mid) * .42f; m.Quad(new(d.X, k.Y - 20, d.Y), new(c.X, k.Y - 20, c.Y), V(a, -7), V(b, -7), space ? "panel" : "rust");
            float deep = space ? k.Reach * .35f : 34; m.Quad(new(f.X, k.Y - deep, f.Y), new(e.X, k.Y - deep, e.Y), new(c.X, k.Y - 20, c.Y), new(d.X, k.Y - 20, d.Y), space ? "armor" : "steel");
            Vector3 V(Vector2 p, float up) => new(p.X, k.Y + up, p.Y);
        }
        if (Plan.Look.Site == Site.Platforms && Plan.Bare(k.Mid) < Plan.Water) for (int i = 0; i < 8; i++) { var p = k.Mid + Vector2.FromAngle(i * MathF.Tau / 8 + .3f) * k.Reach * .62f; m.Mark = new(.8f, .8f, 0, 0); m.Tube(new(p.X, -40, p.Y), 7, 6, k.Y + 26, 10, "concrete"); var q = k.Mid + Vector2.FromAngle((i + 1) * MathF.Tau / 8 + .3f) * k.Reach * .62f; m.Bar(new(p.X, 1, p.Y), new(q.X, k.Y - 20, q.Y), 1.6f, 1.6f, "rust"); }
    }
    void Span(CityMesh m, Vector2 a, Vector2 b, float wide, float ya, float yb)
    {
        var d = (b - a).Normalized(); var s = new Vector2(-d.Y, d.X) * wide / 2; a -= d * 3; b += d * 3; float len = a.DistanceTo(b); int parts = Math.Clamp((int)(len / 14), 3, 26); float rise = Math.Min(len * .035f, 9) * (Math.Abs(ya - yb) > 12 ? .2f : 1);
        Vector3 At(float t, float side, float up) { var p = a + d * len * t + s * side; return new(p.X, Mathf.Lerp(ya, yb, t) + rise * 4 * t * (1 - t) + up + .06f, p.Y); }
        for (int i = 0; i < parts; i++)
        {
            float t = i / (float)parts, u = (i + 1f) / parts; m.Mark = new(.8f, 1.6f, 0, 0); m.Quad(At(t, -1, 0), At(t, 1, 0), At(u, 1, 0), At(u, -1, 0), "concrete"); m.Mark = new(1, .3f, 0, 0); foreach (int e in new[] { -1, 1 }) { m.Bar(At(t, e, .6f), At(u, e, .6f), .5f, 1.2f, "marble"); m.Bar(At(t, e * .96f, -1.4f), At(u, e * .96f, -1.4f), 1, 2.6f, "steel"); m.Mark = new(1, 0, .6f, 0); m.Bar(At(t, e * 1.06f, -.4f), At(u, e * 1.06f, -.4f), .14f, .2f, "lamp"); m.Mark = new(1, .3f, 0, 0); }
            m.Quad(At(u, -1, -2.6f), At(u, 1, -2.6f), At(t, 1, -2.6f), At(t, -1, -2.6f), "steel");
        }
        // Long bridges hang from two pairs of masts, short ones rest on an arch.
        if (len > 150) foreach (float t in new[] { .24f, .76f }) foreach (int e in new[] { -1, 1 }) { var foot = At(t, e * 1.12f, 0); float up = len * .16f; m.Bar(foot with { Y = foot.Y - 40 }, foot + new Vector3(0, up, 0), 2.4f, 2.4f, "marble"); for (int k = 1; k <= 5; k++) foreach (int g in new[] { -1, 1 }) m.Bar(foot + new Vector3(0, up * (.45f + k * .1f), 0), At(Math.Clamp(t + g * k * .045f, 0, 1), e, .6f), .22f, .22f, "steel"); }
        else for (int i = 0; i < 8; i++) { float t = i / 8f, u = (i + 1) / 8f, deep = Math.Min(len * .16f, 16); Vector3 L(float x, float e) => At(x, e, -2.6f - deep * MathF.Pow(2 * x - 1, 2)); foreach (float e in new[] { -.7f, .7f }) m.Bar(L(t, e), L(u, e), 1.6f, 1.2f, "steel"); }
    }
    /// <summary>A ship under construction: keel, ribs, and plates over the part that is done.</summary>
    static void Frame(CityMesh m, Vector3 at, float yaw, float length, float done)
    {
        var turn = new Basis(Vector3.Up, yaw); int ribs = (int)(length / 9); Vector3 P(int i, int k) { float t = i / (float)ribs, w = length * .085f * MathF.Pow(MathF.Sin(MathF.PI * (.10f + .82f * t)), .6f), a = k * MathF.Tau / 10; return at + turn * new Vector3(MathF.Cos(a) * w, MathF.Sin(a) * w * .72f, (t - .5f) * length); }
        for (int i = 0; i <= ribs; i++) for (int k = 0; k < 10; k++)
        {
            m.Mark = new(1, .7f, 0, 0); m.Bar(P(i, k), P(i, k + 1), .9f, .9f, "steel"); if (i == ribs) continue; if (k % 2 == 0) m.Bar(P(i, k), P(i + 1, k), .6f, .6f, "rust");
            if (i < ribs * done && (i * 7 + k * 3) % 11 != 0) { m.Mark = new(1, .3f, 0, 0); m.Quad(P(i + 1, k), P(i, k), P(i, k + 1), P(i + 1, k + 1), "armor"); }
        }
        // A gantry with lights runs above it.
        m.Mark = new(1, .3f, 0, 0); foreach (int e in new[] { -1, 1 }) { var s = turn * new Vector3(e * length * .11f, length * .10f, 0); var z = turn * new Vector3(0, 0, length * .54f); m.Bar(at + s - z, at + s + z, 1.6f, 2.2f, "steel"); m.Mark = new(1, 0, 1, 0); m.Bar(at + s - z - new Vector3(0, 1.4f, 0), at + s + z - new Vector3(0, 1.4f, 0), .5f, .3f, "lampcool"); m.Mark = new(1, .3f, 0, 0); for (int i = 0; i <= 4; i++) { var q = z * (i / 2f - 1); m.Bar(at + s + q, at + s * new Vector3(-1, 1, -1) + q, 1, 1.4f, "steel"); m.Bar(at + s + q, at + s * new Vector3(1.05f, -1, 1.05f) + q, .8f, .8f, "steel"); } }
    }
    /// <summary>The height of the ground around the waterline, for the surf along the shore.</summary>
    Image Depths() { const int n = 512; var b = new byte[n * n]; if (Plan.Water > -1000) Parallel.For(0, n, j => { for (int i = 0; i < n; i++) b[j * n + i] = (byte)Math.Clamp(127.5f + (Plan.Bare(new Vector2((i + .5f) / n * 2 - 1, (j + .5f) / n * 2 - 1) * Plan.R * 2.6f) - Plan.Water) * 9, 0, 255); }); return Image.CreateFromData(n, n, false, Image.Format.L8, b); }

    // ------------------------------------------------------------ in the scene

    /// <summary>Brings the city into the scene, one step for each frame.</summary>
    public IEnumerable<string> Raise()
    {
        // Every material has to be there before the sky tells them all about the air.
        foreach (var name in new[] { "wall", "built", "ground", "water", "leaf", "flag", "pool", "glass", "vault", "figure", "move", "smoke", "glow", "drift", "fall", "order", "screen", "mark", "lanes" }) CityParts.Look(name);
        var l = Plan.Look; Sky = this.Add(new CitySky(l, Plan.Region, Low)); Weather = this.Add(new CityWeather(l, Plan.Region, Turn, Low)); Screens = this.Add(new CityScreens(Low)); yield return "sky";
        var planTexture = ImageTexture.CreateFromImage(plan); foreach (var name in new[] { "ground" }) { var m = CityParts.Look(name); Tint(m, planTexture); }
        foreach (var g in ground) this.Add(new MeshInstance3D { Mesh = g, MaterialOverride = CityParts.Look("ground"), CastShadow = GeometryInstance3D.ShadowCastingSetting.On }); if (roof != null) this.Add(new MeshInstance3D { Mesh = roof, MaterialOverride = Copy("ceiling"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); yield return "land";
        if (Plan.Plates.Count > 0) { var deck = Copy("deck"); foreach (var k in Plan.Plates) { var v = k.Rim.Select(p => new Vector3(p.X, k.Y, p.Y)).ToArray(); this.Add(new MeshInstance3D { Mesh = Mesh(v, [.. v.Select(_ => Vector3.Up)], [.. Enumerable.Range(1, v.Length - 2).SelectMany(i => new[] { 0, i, i + 1 })]), MaterialOverride = deck, CastShadow = GeometryInstance3D.ShadowCastingSetting.On }); } }
        foreach (var (mesh, look, paint, shadow, room) in sheets) { ShaderMaterial m; if (look == "ground") { m = Copy("ceiling"); m.SetShaderParameter("dwellings", 0f); } else m = CityParts.Look(look); if (paint != null) { if (look != "ground") { m = (ShaderMaterial)m.Duplicate(); kin.Add((m, CityParts.Look(look))); } paint(m); } rooms.Add((this.Add(new MeshInstance3D { Mesh = mesh, MaterialOverride = m, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off }), room)); }
        if (Plan.Water > -1000)
        {
            var w = CityParts.Look("water"); w.SetShaderParameter("depths", ImageTexture.CreateFromImage(depths)); w.SetShaderParameter("span", Plan.R * 2.6f); w.SetShaderParameter("water", l.Water); w.SetShaderParameter("hot", l.Fluid == Fluid.Lava ? 1f : 0f); w.SetShaderParameter("ice", l.Fluid == Fluid.Ice ? 1f : 0f); w.SetShaderParameter("storm", l.Swell > 0 ? .9f : .3f); w.SetShaderParameter("swell", l.Swell); w.SetShaderParameter("fires", new Godot.Collections.Array<Vector4>(Enumerable.Range(0, 12).Select(i => i < Plan.Fires.Count ? new Vector4(Plan.Fires[i].At.X, Plan.Fires[i].At.Y, Plan.Fires[i].Length, Plan.Fires[i].Strength) : Vector4.Zero))); w.SetShaderParameter("fire_tint", Plan.Region == Lore.Hellas ? new Color(1, .36f, .08f) : l.Lamp); w.SetShaderParameter("dry", Enumerable.Range(0, 8).Select(i => i < Plan.Dry.Count ? new Vector3(Plan.Dry[i].At.X, Plan.Dry[i].At.Y, Plan.Dry[i].Size) : Vector3.Zero).ToArray());
            this.Add(new MeshInstance3D { Mesh = sea ?? new PlaneMesh { Size = new(60000, 60000) } as Mesh, Position = new(0, Plan.Water, 0), MaterialOverride = w, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        this.Add(new MeshInstance3D { Mesh = built, CastShadow = GeometryInstance3D.ShadowCastingSetting.On }); if (vaults != null) this.Add(new MeshInstance3D { Mesh = vaults, MaterialOverride = CityParts.Look("vault"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, SortingOffset = 4000 }); yield return "bridges";
        CityField.Wild(Plan.Things); Field = this.Add(new CityField { Low = Low, Shadows = Low ? 380 : 900, Rooms = Rooms }); int n = 0; foreach (var (name, list) in Plan.Things) { Field.Add(name, list); if (++n % 12 == 0) yield return "houses"; }
        yield return "houses";
        foreach (var (kind, at, yaw, length) in Plan.Moored) { var ship = this.Add(Ships.One(kind, l.Trim, CitySky.Toward(l.SunAz, 40))); ship.Transform = new(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * length), at); }
        foreach (var step in Plan.Kind.Raise(this)) yield return step;
        State = this.Add(new CityState(this)); State.Show(Facts); yield return "done";
    }
    /// <summary>The material of the ground with one thing changed.</summary>
    ShaderMaterial Copy(string what, float value = 1) { var m = (ShaderMaterial)CityParts.Look("ground").Duplicate(); m.SetShaderParameter(what, value); decks.Add(m); return m; }
    /// <summary>Nodes that are drawn only while the camera is in their room.</summary>
    readonly List<(Node3D Node, int Room)> rooms = []; public void Keep(Node3D node, int room) { AddChild(node); rooms.Add((node, room)); }
    /// <summary>Copies of other materials that belong to one surface, each with the material it was copied from.</summary>
    readonly List<(ShaderMaterial Copy, ShaderMaterial Of)> kin = [];
    readonly List<ShaderMaterial> decks = []; public IEnumerable<ShaderMaterial> Floors => decks.Append(CityParts.Look("ground")); public CityState State = null!;
    void Tint(ShaderMaterial m, Texture2D plan)
    {
        var l = Plan.Look; foreach (var (k, v) in new (string, Variant)[] { ("plan", plan), ("span", Plan.Half), ("soil", l.Soil), ("rock", l.Rock), ("green", l.Green), ("paving", l.Paving), ("street", l.Street), ("lush", l.Lush), ("water", Plan.Water), ("snow", Plan.Region == Lore.Iapetus ? 2f : l.Site == Site.Ice ? 1f : 0f), ("faces", Plan.Right), ("snow_line", Plan.Kind.SnowLine), ("sheer", Plan.Region is Lore.Attica or Lore.SouthernIce ? .74f : .45f), ("dwellings", l.Site is Site.Cavern or Site.Canyon ? 1f : 0f), ("strata", l.Site is Site.Canyon or Site.Cliff ? 1f : .2f), ("sorted", Plan.Sorted ? 1f : 0f), ("exact", Plan.Kerbs.Length > 0 ? 1f : 0f), ("kerbs", Plan.Kerbs.Length > 0 ? ImageTexture.CreateFromImage(Image.CreateFromData(CityPlan.Pixels, CityPlan.Pixels, false, Image.Format.Rh, Plan.Kerbs)) : default(Variant)), ("farms", l.Site == Site.Canyon ? Plan.R * 1.06f : 0f) }) m.SetShaderParameter(k, v);
    }
    /// <summary>In which room a thing stands, for cities that have more than one.</summary>
    public Func<Vector3, int>? Rooms => Plan.Stops.Any(s => s.Room > 0) ? Plan.Kind.RoomOf : null;
    /// <summary>Hours that pass in a second: a whole day takes seven minutes.</summary>
    const float DaySpeed = 24f / 420;
    /// <summary>Puts the city under another sky, or under its own again. The hour stays the same.</summary>
    public void Under(CityLook? other) { var l = other ?? Plan.Look; if (l == Sky.Of) return; float hour = Sky.Hour; Sky.Free(); Sky = new CitySky(l, Plan.Region, Low) { Hour = hour }; AddChild(Sky); MoveChild(Sky, 0); CityParts.Look("drift").SetShaderParameter("kind", (float)(l.Drift == Drift.Rain ? Drift.Dust : l.Drift)); }
    static readonly StringName[] Shared = ["night", "sky_high", "sky_low", "sun_at", "sun_tint", "sun_power", "fill", "lamp_tint", "land", "owner", "clock", "dusk", "low_glow", "gloom", "airless", "sight", "shine", "mist", "mist_top", "wet", "frost", "flash", "bronze"];
    /// <summary>A plan says here that something of its own can be heard now.</summary>
    public Action<string>? Rings;
    public void Show(CityCamera cam, float dt, float clock) { Weather.Indoors = cam.At.Hall && cam.Away < 170; Weather.Below = cam.At.Look?.Drift == Drift.Rain; Weather.Step(dt); Sky.Pass(dt * DaySpeed); Sky.Show(clock, Weather.Now); Screens.Hour = Sky.Hour; Sky.Reach(Low ? 380 : Math.Clamp(cam.Away * 1.7f, 900, Math.Max(900, cam.At.Shade))); foreach (var (d, of) in decks.Select(d => (d, CityParts.Look("ground"))).Concat(kin)) foreach (var k in Shared) if (of.GetShaderParameter(k) is { VariantType: not Variant.Type.Nil } v) d.SetShaderParameter(k, v); Plan.Kind.Show(this, cam, dt, clock); foreach (var (n, r) in rooms) n.Visible = r == cam.At.Room; bool moved = Field.Look(cam); State.Look(cam, moved); Life.Look(cam, moved, Sky.Night, cam.GlobalPosition.Y - cam.Floor(new(cam.GlobalPosition.X, cam.GlobalPosition.Z)), clock); }
}
