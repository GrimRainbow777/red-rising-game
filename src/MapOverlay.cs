using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Everything drawn over the 3D map: province markers and names, roads, planned orders, and the names in the Solar System.</summary>
public partial class MapStage
{
    /// <summary>One flat drawing. Roads and arrows are ribbons whose dashes and flow are made in a shader, so they only have to be drawn again when the view moves.</summary>
    sealed partial class Layer : Control
    {
        public Action<Layer>? Paint; readonly List<Vector2> p = [], uv = []; readonly List<Color> c = []; readonly List<int> ix = [];
        public override void _Draw() { p.Clear(); uv.Clear(); c.Clear(); ix.Clear(); Paint?.Invoke(this); if (ix.Count > 0) RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), ix.ToArray(), p.ToArray(), c.ToArray(), uv.ToArray()); }
        /// <param name="half">Half the width of the ribbon in pixels, including its soft edge.</param>
        /// <param name="pixels">True to give the way along in pixels, false for 0 to 1.</param>
        public void Ribbon(ReadOnlySpan<Vector2> at, ReadOnlySpan<float> alpha, float half, Color tint, bool pixels)
        {
            float total = 0; for (int i = 1; i < at.Length; i++) total += at[i].DistanceTo(at[i - 1]); if (total < 2) return; float run = 0; int start = p.Count; if (!pixels) tint.B = total / 2000;
            for (int i = 0; i < at.Length; i++)
            {
                if (i > 0) run += at[i].DistanceTo(at[i - 1]);
                var d = (at[Math.Min(i + 1, at.Length - 1)] - at[Math.Max(i - 1, 0)]).Normalized(); var n = new Vector2(-d.Y, d.X) * half; float u = pixels ? run : run / total; var k = tint; k.A *= alpha[i];
                p.Add(at[i] + n); p.Add(at[i] - n); uv.Add(new(u, half)); uv.Add(new(u, -half)); c.Add(k); c.Add(k);
                if (i > 0) { int a = start + i * 2 - 2; ix.Add(a); ix.Add(a + 1); ix.Add(a + 2); ix.Add(a + 1); ix.Add(a + 3); ix.Add(a + 2); }
            }
        }
        public void Quad(Vector2 mid, Vector2 x, Vector2 y, Color tint)
        {
            int a = p.Count; p.Add(mid - x - y); p.Add(mid + x - y); p.Add(mid + x + y); p.Add(mid - x + y); uv.Add(new(-1, -1)); uv.Add(new(1, -1)); uv.Add(new(1, 1)); uv.Add(new(-1, 1)); for (int i = 0; i < 4; i++) c.Add(tint);
            ix.Add(a); ix.Add(a + 1); ix.Add(a + 2); ix.Add(a); ix.Add(a + 2); ix.Add(a + 3);
        }
    }
    /// <summary>The marker of one province. Spot is where the province is, and At is where the marker ended up after making room for its neighbors.</summary>
    sealed class Mark { public int Region; public Vector2 Spot, At; public float Vis, Half, Top, Low; public bool Fixed; }

    Layer orbits = null!, roads = null!, arrows = null!, tokens = null!; Layer[] layers = []; readonly List<Mark> marks = [], markPool = []; readonly List<(Rect2 Area, Hot What)> zones = [];
    float ink; bool dirty = true; int drawn; ulong lastView;
    readonly Vector2[] way = new Vector2[40]; readonly float[] fade = new float[40];

    void MakeLayers()
    {
        Layer Make(Action<Layer> paint, string? shader)
        {
            var l = new Layer { Paint = paint, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps, TopLevel = false }; AddChild(l); l.SetAnchorsPreset(LayoutPreset.FullRect);
            if (shader != null) l.Material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://assets/shaders/{shader}.gdshader") }; return l;
        }
        orbits = Make(DrawOrbits, null); roads = Make(DrawRoads, "road"); arrows = Make(DrawArrows, "arrow"); tokens = Make(l => { if (Current == null || leg != null) DrawSystem(l); else DrawTokens(l); }, null); layers = [orbits, roads, arrows, tokens];
    }

    void UpdateOverlay(float dt, bool inWorld)
    {
        float to = leg == null && !showcase ? 1 : 0; ink = to >= ink ? Math.Min(to, ink + dt * 3.2f) : Math.Max(0, ink - dt * 9);
        bool solarView = Current == null && leg == null;
        if (solarView) foreach (var p in solar.Planets) p.Hover = MapGeo.Damp(p.Hover, p.World != null && hover.World == p.World ? 1 : 0, 12, dt);
        var h = new HashCode(); h.Add(lens.Focal); h.Add(lens.Centre); h.Add(lens.View); h.Add(turn.Lon); h.Add(turn.Lat); h.Add(turn.Bend); h.Add(turn.Tall); h.Add(ink); h.Add(room.Position); h.Add(room.Size); ulong view = (ulong)h.ToHashCode();
        bool popping = false; foreach (var s in sats) popping |= s.Pop < 1;
        if (view != lastView || popping) dirty = true; lastView = view;
        // The planets of the Solar System always move a little.
        if (!dirty && !(solarView && ink > 0)) return;
        dirty = false; drawn++; if (inWorld) PlaceMarks(); else marks.Clear();
        // The layers work in canvas coordinates.
        foreach (var l in layers) { l.Position = -Origin; l.Modulate = new(1, 1, 1, ink); l.Visible = ink > 0; if (l.Visible) l.QueueRedraw(); }
        if (ink <= 0) zones.Clear();
    }

    // ------------------------------------------------------------ places

    bool Project(double la, double lo, double lift, out Vector2 at, out float vis)
    {
        turn.Place(la, lo, lift, out var pos, out var up); var p = pos - new Vector3(0, 0, MapGeo.Away - 1); at = lens.Screen(p);
        float facing = up.Dot((Eye - pos).Normalized()); vis = MapGeo.Smooth(.02f, .26f, facing);
        if (lift > 0 && vis < 1)
        {
            // A point above the ground can still be seen behind the edge of the disc.
            var c = pos + new Vector3(0, 0, 1 / (float)turn.Bend); float r = 1 / (float)turn.Bend; var ray = (pos - Eye).Normalized(); var mid = new Vector3(0, 0, -r) - Eye; float along = mid.Dot(ray), miss = (mid - ray * along).Length() / r; float past = MapGeo.Smooth(.99f, 1.03f, miss);
            vis = Math.Max(vis, c.Length() > r && along < (pos - Eye).Length() ? past * .9f : 0);
        }
        return vis > 0;
    }

    void PlaceMarks()
    {
        markPool.AddRange(marks); marks.Clear(); if (built is not { } w || showcase) return; int count = View?.Regions.Count ?? Lore.Regions.Length;
        for (int i = 0; i < count; i++)
        {
            var r = Lore.Regions[i]; if (r.World != w) continue; Mark m; if (markPool.Count > 0) { m = markPool[^1]; markPool.RemoveAt(markPool.Count - 1); } else m = new();
            m.Region = i; float name = Width(Ui.Title, r.Name, NameSize); bool rising = View?.Regions[i].Rising != null; m.Half = Math.Max(name / 2 + 3, 40); m.Top = 21; m.Low = rising ? 50 : 38; m.Fixed = r.Satellite;
            if (r.Satellite)
            {
                int k = sats.FindIndex(s => s.Region == i); if (k < 0) { markPool.Add(m); continue; } var s = sats[k]; float size = s.Extent * s.Unit;
                // The marker of the Dockyards goes above their ring, because the one of Ganymede is below it.
                m.Spot = s.At; m.Vis = MapGeo.Ease(s.Pop * 1.4f - .4f); float under = i == GanymedeMoon ? s.Unit * 2.35f : s.Works != null ? size * 1.05f : size * 1.24f; m.At = i == Dockyards ? s.At - new Vector2(0, size * 1.05f + (rising ? 58 : 46)) : s.At + new Vector2(0, under + 22);
            }
            else { Project(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon), 0, out m.Spot, out m.Vis); m.At = m.Spot; if (m.Vis <= .01f) { markPool.Add(m); continue; } }
            marks.Add(m);
        }
        // Push markers that overlap apart. It depends only on where they are, so they glide while the globe turns.
        for (int round = 0; round < 10; round++) for (int i = 0; i < marks.Count; i++) for (int j = i + 1; j < marks.Count; j++)
        {
            Mark a = marks[i], b = marks[j]; float sa = Size01(a), sb = Size01(b); float ox = Math.Min(a.At.X + a.Half * sa, b.At.X + b.Half * sb) - Math.Max(a.At.X - a.Half * sa, b.At.X - b.Half * sb), oy = Math.Min(a.At.Y + a.Low * sa, b.At.Y + b.Low * sb) - Math.Max(a.At.Y - a.Top * sa, b.At.Y - b.Top * sb);
            if (ox <= 0 || oy <= 0 || a.Fixed && b.Fixed) continue; var push = ox < oy * 1.2f ? new Vector2(a.At.X < b.At.X ? -ox : ox, 0) : new Vector2(0, a.At.Y < b.At.Y ? -oy : oy); float share = a.Fixed ? 0 : b.Fixed ? 1 : .5f;
            float soft = Math.Min(a.Vis, b.Vis); a.At += push * (share * soft * .7f); b.At -= push * ((1 - share) * soft * .7f);
        }
        foreach (var m in marks) if (!m.Fixed) m.At = m.Spot + (m.At - m.Spot).LimitLength(64);
    }
    const int NameSize = 15;
    static float Size01(Mark m) => .55f + .45f * m.Vis;
    Mark? MarkOf(int region) { foreach (var m in marks) if (m.Region == region) return m; return null; }

    static readonly Dictionary<(Font, string, int), float> widths = [];
    static float Width(Font f, string s, int size) => widths.TryGetValue((f, s, size), out var w) ? w : widths[(f, s, size)] = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;
    static readonly string[] digits = Enumerable.Range(0, 200).Select(i => i.ToString()).ToArray();
    static string Number(int n) => n >= 0 && n < digits.Length ? digits[n] : n.ToString();

    static void Words(Layer l, Font f, Vector2 middle, string s, int size, Color c, float dark = 1)
    {
        var at = new Vector2(middle.X - Width(f, s, size) / 2, middle.Y); if (dark > 0) { l.DrawStringOutline(f, at, s, HorizontalAlignment.Left, -1, size, 10, Night.Alpha(.30f * dark * c.A)); l.DrawStringOutline(f, at, s, HorizontalAlignment.Left, -1, size, 5, Night.Alpha(.75f * dark * c.A)); }
        l.DrawString(f, at, s, HorizontalAlignment.Left, -1, size, c);
    }
    static readonly Color Night = new("03050b"), Crown = new("ffd873");
    static readonly Texture2D round4 = Round(4), round10 = Round(10);
    static Texture2D Round(int r)
    {
        int n = r * 2 + 4; var i = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var q = new Vector2(Math.Max(Math.Abs(x + .5f - n / 2f) - 2, 0), Math.Max(Math.Abs(y + .5f - n / 2f) - 2, 0)); i.SetPixel(x, y, new Color(1, 1, 1, Math.Clamp(r - q.Length() + .5f, 0, 1))); }
        return ImageTexture.CreateFromImage(i);
    }
    /// <summary>A dark plate with a thin border.</summary>
    static void Plate(Layer l, Rect2 at, Color border, float a, bool pill = false)
    {
        var t = pill ? round10 : round4; int m = pill ? 11 : 5; var src = new Rect2(0, 0, t.GetWidth(), t.GetHeight()); var c = new Vector2(m, m);
        RenderingServer.CanvasItemAddNinePatch(l.GetCanvasItem(), at, src, t.GetRid(), c, c, modulate: border.Lerp(Night, .15f).Alpha(a)); RenderingServer.CanvasItemAddNinePatch(l.GetCanvasItem(), at.Grow(-1.2f), src, t.GetRid(), c, c, modulate: new Color(.030f, .044f, .078f, .96f * a));
    }

    // ------------------------------------------------------------ orbits and roads

    void DrawOrbits(Layer l)
    {
        if (Current == null || leg != null || built is not { } w) return; if (surface && unroll > .9f) Frame(l, MapGeo.Smooth(.9f, 1, unroll)); if (sats.Count == 0) return; var c = lens.Centre; float R = lens.Focal * MapGeo.LimbScale; float flat = MapGeo.Ease(unroll), a = MapGeo.Smooth(1.35f, 1.05f, zoom);
        a = Math.Clamp(1 - (zoom - 1) / .25f, 0, 1) * .30f; if (a <= 0) return; Span<Vector2> seg = stackalloc Vector2[2];
        foreach (var s in sats)
        {
            if (s.Region == Dockyards) continue; var d = s.At - c; const int n = 120;
            if (flat < 1)
            {
                // A circle seen at a slant that passes through the satellite. Its far half goes behind the planet.
                bool one = surface; float slant = one ? -.42f : 0, q = one ? .24f : .52f; var u = d.Rotated(-slant); float rad = MathF.Sqrt(u.X * u.X + u.Y / q * (u.Y / q)); Vector2 last = default;
                for (int i = 0; i <= n; i++)
                {
                    float t = i * MathF.Tau / n; var e = new Vector2(MathF.Cos(t) * rad, MathF.Sin(t) * rad * q); var p = c + e.Rotated(slant); bool behind = e.Y < 0;
                    float dim = behind && p.DistanceTo(c) < R * 1.01f ? 0 : p.DistanceTo(s.At) < s.Unit * s.Extent * 1.25f ? 0 : behind ? .5f : p.DistanceTo(c) < R ? .4f : 1; if (i > 0 && dim > 0) l.DrawLine(last, p, Ui.Neutral.Alpha(a * dim * (1 - flat)), 1.2f, true); last = p;
                }
            }
            if (flat > 0 && !surface)
            {
                float rad = s.At.X - c.X, half = .42f; Vector2 last = default; float gap = s.Region == GanymedeMoon ? s.Unit * 2.5f : s.Unit * 1.35f;
                for (int i = 0; i <= 60; i++) { float t = -half + i * half / 30; var p = c + new Vector2(MathF.Cos(t), MathF.Sin(t)) * rad; if (i > 0 && p.DistanceTo(s.At) > gap) l.DrawLine(last, p, Ui.Neutral.Alpha(a * flat * (1 - MathF.Abs(t) / half) * 1.3f), 1.2f, true); last = p; }
            }
        }
    }

    /// <summary>A thin frame with stronger corners around the flat map.</summary>
    void Frame(Layer l, float a)
    {
        float per = lens.Focal / (MapGeo.Away - 1), x = MathF.PI * per, high = per * (float)turn.Stretch, y = MapGeo.Rad(Projection.FlatEdge) * high; var mid = lens.Centre + new Vector2(0, (float)lat * high); var box = new Rect2(mid - new Vector2(x, y), new Vector2(x, y) * 2).Grow(3);
        var c = new Color("7f97c8"); l.DrawRect(box, c.Alpha(.32f * a), false, 1.2f, true); for (int i = 0; i < 4; i++) { var p = box.Position + new Vector2(i % 2 * box.Size.X, i / 2 * box.Size.Y); var d = new Vector2(i % 2 == 0 ? 1 : -1, i / 2 == 0 ? 1 : -1); l.DrawLine(p, p + new Vector2(d.X * 26, 0), c.Alpha(.95f * a), 2, true); l.DrawLine(p, p + new Vector2(0, d.Y * 26), c.Alpha(.95f * a), 2, true); }
    }

    /// <summary>Fills way and fade with a path between two provinces of this world. High is how far it rises above the ground, and bulge how far it bows to the side on the screen.</summary>
    float gapA, gapB;
    int Path(int from, int to, float high, float bulge, int n = 28)
    {
        var a = Lore.Regions[from]; var b = Lore.Regions[to]; var ma = MarkOf(from); var mb = MarkOf(to); bool nested = from is Dockyards or GanymedeMoon && to is Dockyards or GanymedeMoon; gapA = gapB = 24;
        if (!a.Satellite && !b.Satellite)
        {
            float far = MathF.Acos(Math.Clamp(Projection.Unit(MapGeo.Rad(a.Lat), MapGeo.Rad(a.Lon)).Dot(Projection.Unit(MapGeo.Rad(b.Lat), MapGeo.Rad(b.Lon))), -1, 1)); Vector2 sa = ma != null ? ma.At - ma.Spot : default, sb = mb != null ? mb.At - mb.Spot : default;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f); MapGeo.Along(MapGeo.Rad(a.Lat), MapGeo.Rad(a.Lon), MapGeo.Rad(b.Lat), MapGeo.Rad(b.Lon), t, turn.Bend, out var la, out var lo);
                Project(la, lo, high * far * 4 * t * (1 - t) + .004, out way[i], out fade[i]); way[i] += sa.Lerp(sb, t);
            }
        }
        else
        {
            // Lanes end at the ring around a moon or station. Ganymede sits inside its Dockyards, so its lanes end at its marker, below both.
            Vector2 End(RegionInfo r, Mark? m, ref float gap, out float vis)
            {
                if (m == null) { Project(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon), 0, out var p, out vis); return p; }
                vis = m.Vis; if (!m.Fixed || m.Region == GanymedeMoon || nested) return m.At; foreach (var s in sats) if (s.Region == m.Region) gap = s.Unit * s.Extent * (s.Works != null ? 1.03f : 1.22f) + 7; return m.Spot;
            }
            var p0 = End(a, ma, ref gapA, out var va); var p1 = End(b, mb, ref gapB, out var vb); if (va <= 0 || vb <= 0) return 0; bulge += .10f;
            for (int i = 0; i < n; i++) { float t = i / (n - 1f); way[i] = p0.Lerp(p1, t); fade[i] = va + (vb - va) * t; }
        }
        if (bulge != 0) { var d = way[n - 1] - way[0]; var side = new Vector2(d.Y, -d.X); if (side.Y > 0) side = -side; for (int i = 0; i < n; i++) { float t = i / (n - 1f); way[i] += side * (bulge * 4 * t * (1 - t)); } }
        return n;
    }
    /// <summary>Makes a path one even curve through its middle. Near the edge of the globe the points crowd together, and the head of an arrow would fold up there.</summary>
    void Curve(int n)
    {
        if (n < 3) return; float limit = lens.Focal * .22f; if (turn.Bend < .9) for (int i = 1; i < n; i++) if (way[i].DistanceTo(way[i - 1]) > limit) return;   // it goes around the edge of the flat map
        Vector2 a = way[0], b = way[n - 1], c = (way[(n - 1) / 2] + way[n / 2]) - (a + b) / 2; for (int i = 0; i < n; i++) { float t = i / (n - 1f); way[i] = a * ((1 - t) * (1 - t)) + c * (2 * t * (1 - t)) + b * (t * t); }
    }
    /// <summary>Cuts the ends off a path so that it stops at the edge of the markers.</summary>
    static int Trim(Vector2[] w, float[] f, int n, float start, float end)
    {
        if (n < 2) return 0; int a = 0, b = n - 1; Vector2 p0 = w[0], p1 = w[n - 1]; while (a < b && w[a].DistanceTo(p0) < start) a++; while (b > a && w[b].DistanceTo(p1) < end) b--; if (b - a < 2) return 0;
        for (int i = a; i <= b; i++) { w[i - a] = w[i]; f[i - a] = f[i]; } return b - a + 1;
    }
    /// <summary>Draws a path, split where the flat map ends at its left and right edge.</summary>
    void Ribbon(Layer l, int n, float half, Color tint, bool pixels)
    {
        int from = 0; float limit = lens.Focal * .22f; for (int i = 1; i <= n; i++) if (i == n || turn.Bend < .9 && way[i].DistanceTo(way[i - 1]) > limit) { if (i - from > 1) l.Ribbon(way.AsSpan(from, i - from), fade.AsSpan(from, i - from), half, tint, pixels); from = i; }
    }

    void DrawRoads(Layer l)
    {
        int count = View?.Regions.Count ?? Lore.Regions.Length;
        if (Current == null)
        {
            if (leg != null) return;
            foreach (var a in Lore.Worlds) foreach (var b in Lore.Worlds) if (a.Id < b.Id && Open(a.Id) && Open(b.Id) && Lore.Lane(a.Id, b.Id)) { int k = Lane(a.Id, b.Id); bool hot = hover.World == a.Id || hover.World == b.Id; if (k > 0) l.Ribbon(way.AsSpan(0, k), fade.AsSpan(0, k), 4, new Color("9fc0ff").Alpha(hot ? .85f : .36f), true); }
            return;
        }
        if (built is not { } w || leg != null) return;
        for (int i = 0; i < count; i++) if (Lore.Regions[i].World == w) foreach (int j in Lore.Regions[i].Links)
        {
            if (j < i || j >= count || Lore.Regions[j].World != w) continue; bool hot = Selected == i || Selected == j; if (i == Dockyards && j == GanymedeMoon) continue;
            int n = Path(i, j, .02f, 0); n = Trim(way, fade, n, gapA, gapB); if (n > 0) Ribbon(l, n, 4, (hot ? Ui.Accent.Lerp(Colors.White, .35f) : new Color("d5def0")).Alpha(hot ? .95f : .34f), true);
        }
    }
    /// <summary>The fleet lane between two worlds in the Solar System view, as a curve in way.</summary>
    int Lane(World a, World b)
    {
        var p = solar.Of(a); var q = solar.Of(b); var d = q.Screen - p.Screen; float len = d.Length(); if (len < 10) return 0; var side = new Vector2(d.Y, -d.X) / len; if (side.Y > 0) side = -side; float bow = Math.Min(len * .16f, 90); const int n = 28; float r0 = p.Px + 9, r1 = q.Px + 9; if (len < r0 + r1 + 8) return 0;
        for (int i = 0; i < n; i++) { float t = i / (n - 1f), at = (r0 + (len - r0 - r1) * t) / len; way[i] = p.Screen + d * at + side * (bow * 4 * at * (1 - at)); fade[i] = 1; } return n;
    }

    // ------------------------------------------------------------ orders

    readonly List<(Vector2 At, string Text, bool Attack, float Vis)> notes = [];

    void DrawArrows(Layer l)
    {
        notes.Clear(); if (showcase || View == null || leg != null) return;
        foreach (var o in Orders)
        {
            if (o.Kind is not (OrderKind.March or OrderKind.IronRain) || o.From < 0 || o.Region < 0 || o.From >= View.Regions.Count || o.Region >= View.Regions.Count) continue;
            bool attack = View.Regions[o.Region].Owner != View.Seat, rain = o.Kind == OrderKind.IronRain; World wa = Lore.Regions[o.From].World, wb = Lore.Regions[o.Region].World; var tint = new Color(attack ? .25f : 0, 0, 0, 1);
            if (Current == null)
            {
                if (wa == wb) continue; int k = Lane(wa, wb); if (k == 0) continue; l.Ribbon(way.AsSpan(0, k), fade.AsSpan(0, k), 14, tint, false); notes.Add((way[k / 2], Number(o.Amount), attack, 1)); continue;
            }
            if (rain && wb == Current) { Rain(l, o); continue; }
            if (wa == Current && wb == Current)
            {
                int n = Path(o.From, o.Region, .15f, .16f); Curve(n); n = Trim(way, fade, n, gapA - 3, gapB + 1); if (n == 0) continue; Ribbon(l, n, 14, tint, false); notes.Add((way[n / 2], Number(o.Amount), attack, fade[n / 2]));
            }
            else if (wa == Current || wb == Current)
            {
                // The other end is on another world, so the arrow comes from outside the picture or leaves it.
                bool leaving = wa == Current; var m = MarkOf(leaving ? o.From : o.Region); if (m == null) continue; var outer = Outside(m);
                Vector2 a = leaving ? m.At : outer, b = leaving ? outer : m.At, d = b - a; var side = new Vector2(d.Y, -d.X) * .12f; if (side.Y > 0) side = -side;
                for (int i = 0; i < 24; i++) { float t = i / 23f; way[i] = a.Lerp(b, t) + side * (4 * t * (1 - t)); fade[i] = m.Vis; }
                int n = Trim(way, fade, 24, leaving ? 21 : 2, leaving ? 2 : 25); if (n > 0) l.Ribbon(way.AsSpan(0, n), fade.AsSpan(0, n), 14, tint, false); notes.Add((way[n / 2], Number(o.Amount), attack, m.Vis)); notes.Add((outer + new Vector2(0, (outer.Y < m.At.Y ? -1 : 1) * 16), (leaving ? "to " : "from ") + Lore.Regions[leaving ? o.Region : o.From].Name, attack, m.Vis));
            }
        }
    }
    /// <summary>A free spot near a marker where an arrow to another world can end: away from the planet if possible, inside the free part of the screen, and not on top of anything.</summary>
    Vector2 Outside(Mark m)
    {
        var away = m.At - lens.Centre; away = away.Length() < 40 ? new(.8f, -.6f) : away.Normalized(); var best = m.At + away * 120; float least = 1e9f;
        for (int i = 0; i < 24; i++) for (int far = 118; far <= 160; far += 42)
        {
            var d = Vector2.FromAngle(i * MathF.Tau / 24); var p = m.At + new Vector2(d.X * far * 1.15f, d.Y * far); var box = new Rect2(p - new Vector2(80, 26), new Vector2(160, 52)); float cost = (1 - d.Dot(away)) * 40 + (far - 118) * .1f;
            var over = box.Intersection(room); cost += (1 - over.Area / box.Area) * 900; var mid = (p + m.At) / 2;
            foreach (var s in sats) { float r = s.Unit * s.Extent; cost += Math.Max(0, r + 30 - s.At.DistanceTo(p)) * 5 + Math.Max(0, r + 4 - s.At.DistanceTo(mid)) * 5; }
            foreach (var k in marks) if (k.Vis > .3f) { var body = new Rect2(k.At - new Vector2(k.Half + 4, 26), new Vector2(k.Half * 2 + 8, k.Low + (k.Fixed ? 56 : 30))); if (k != m) cost += body.Intersection(box).Area * .12f; if (body.HasPoint(mid)) cost += 160; if (k == m) cost += body.Intersection(box).Area * .12f; }
            if (m.Fixed && (m.Region == Dockyards ? d.X > .3f : d.Y > .3f)) cost += 300;   // its links to other worlds are there
            if (cost < least) { least = cost; best = p; }
        }
        return best;
    }
    /// <summary>An Iron Rain falls steeply out of the sky, in several streaks, and hits the ground in rings.</summary>
    void Rain(Layer l, Order o)
    {
        var m = MarkOf(o.Region); if (m == null || m.Vis < .05f) return; var info = Lore.Regions[o.Region]; var hit = m.At; float squash = 1; Vector2 ax = new(86, 0), ay = new(0, 86);
        if (!info.Satellite) { turn.Place(MapGeo.Rad(info.Lat), MapGeo.Rad(info.Lon), 0, out _, out var up); squash = Math.Max(up.Z, .3f); var lean = new Vector2(up.X, -up.Y); lean = lean.Length() < .05f ? Vector2.Down : lean.Normalized(); ay = lean * 86 * squash; ax = new Vector2(-lean.Y, lean.X) * 86; }
        l.Quad(hit, ax, ay, new Color(.75f, 0, 0, m.Vis));
        for (int s = 0; s < 5; s++)
        {
            float k = s - 2; var end = hit + new Vector2(k * 15, MathF.Abs(k) * -5 + 2); var start = end + new Vector2(-74 + k * 12, -285 + MathF.Abs(k) * 26); const int n = 18;
            for (int i = 0; i < n; i++) { float t = i / (n - 1f); way[i] = start.Lerp(end, t) + new Vector2(34 * t * (1 - t), 0); fade[i] = m.Vis * (s == 2 ? 1 : .72f); }
            l.Ribbon(way.AsSpan(0, n), fade.AsSpan(0, n), 14, new Color(.5f, 0, 0, 1), false);
        }
        notes.Add((hit + new Vector2(-50, -150), Number(o.Amount), true, m.Vis));
    }

    // ------------------------------------------------------------ markers

    void DrawTokens(Layer l)
    {
        zones.Clear(); if (showcase) return; int count = View?.Regions.Count ?? 0;
        // The far ones first, so that the near ones cover them.
        marks.Sort((a, b) => (a.Region == Selected ? 2 : a.Region == hover.Region ? 1 : 0) - (b.Region == Selected ? 2 : b.Region == hover.Region ? 1 : 0) is var top && top != 0 ? top : a.Vis != b.Vis ? a.Vis.CompareTo(b.Vis) : a.Region.CompareTo(b.Region));
        foreach (var m in marks) Token(l, m, View != null && m.Region < count ? View.Regions[m.Region] : null);
        foreach (var n in notes) Note(l, n.At, n.Text, n.Attack ? new Color("ff8a4c") : new Color("dfe8f7"), n.Vis);
    }
    static void Note(Layer l, Vector2 at, string text, Color c, float vis)
    {
        if (vis < .1f) return; float w = Width(Ui.CondBold, text, 16) + 14; Plate(l, new Rect2(at.X - w / 2, at.Y - 11, w, 22), c.Lerp(Night, .2f), vis, true); Words(l, Ui.CondBold, at + new Vector2(0, 5.5f), text, 16, c.Lerp(Colors.White, .4f).Alpha(vis), 0);
    }

    void Token(Layer l, Mark m, RegionView? v)
    {
        var info = Lore.Regions[m.Region]; float a = m.Vis, s = Size01(m); int owner = v?.Owner ?? Region.Minor; var c = OwnerColor(owner); bool hot = hover.Region == m.Region, sel = Selected == m.Region; if (hot) s *= 1.07f;
        if ((m.At - m.Spot).Length() is var off && off > 22 && !m.Fixed) { l.DrawLine(m.Spot, m.At, Night.Alpha(.6f * a), 3, true); l.DrawLine(m.Spot, m.At, c.Alpha(.8f * a), 1.2f, true); l.DrawCircle(m.Spot, 3, c.Alpha(a), true, -1, true); }
        l.DrawSetTransform(m.At, 0, new(s, s));
        l.DrawCircle(new(0, 2), 20, Night.Alpha(.30f * a), true, -1, true);
        // Garrison: the plate starts under the disc.
        if (v != null)
        {
            string n = v.Troops is { } t ? Number(t) : "?"; float w = Width(Ui.CondBold, n, 17); Plate(l, new Rect2(4, -10.5f, 20 + w, 21), c.Lerp(Night, .35f), a); l.DrawString(Ui.CondBold, new(18, 6), n, HorizontalAlignment.Left, -1, 17, (v.Troops == null ? Ui.Dim : Colors.White).Alpha(a));
        }
        if (sel) { l.DrawCircle(Vector2.Zero, 21.5f, Night.Alpha(.6f * a), true, -1, true); l.DrawCircle(Vector2.Zero, 20.2f, new Color("fff3d0").Alpha(a), false, 1.6f, true); }
        l.DrawCircle(Vector2.Zero, 17, c.Alpha(a), true, -1, true); l.DrawCircle(Vector2.Zero, 14.6f, new Color("0a0f1b").Lerp(c, hot ? .28f : .13f).Alpha(a), true, -1, true);
        var icon = MapArt.Smooth(owner switch { Region.Minor => Ui.Icon("minor"), Region.Rebels => Ui.Icon("rising"), _ => Ui.Sigil(HouseOf(owner)) }); l.DrawTextureRect(icon, new Rect2(-11, -11, 22, 22), false, c.Lerp(Colors.White, owner == Region.Minor ? .1f : .38f).Alpha(a));
        if (v != null && m.Region == View!.Throne) { var crown = MapArt.Smooth(Ui.Icon("claim")); l.DrawCircle(new(0, -24), 11, Night.Alpha(.55f * a), true, -1, true); l.DrawTextureRect(crown, new Rect2(-10, -34, 20, 20), false, Crown.Alpha(a)); }
        bool mine = View != null && owner == View.Seat; Words(l, Ui.Title, new(0, 32), info.Name, NameSize, (owner == Region.Minor ? new Color("d3dae8") : mine ? Colors.White : c.Lerp(Colors.White, .62f)).Alpha(a));
        if (v?.Rising is { } rise)
        {
            string p = Percent(rise); float w = Width(Ui.CondBold, p, 13); l.DrawRect(new Rect2(-24 - w / 2, 38, 44, 5), Night.Alpha(.85f * a)); l.DrawRect(new Rect2(-23 - w / 2, 39, 42 * (float)Math.Clamp(rise / 100, 0, 1), 3), Ui.RebelRed.Alpha(a)); l.DrawStringOutline(Ui.CondBold, new(24 - w / 2, 46), p, HorizontalAlignment.Left, -1, 13, 5, Night.Alpha(.8f * a)); l.DrawString(Ui.CondBold, new(24 - w / 2, 46), p, HorizontalAlignment.Left, -1, 13, Ui.RebelRed.Lightened(.35f).Alpha(a));
        }
        l.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        if (a > .35f)
        {
            zones.Add((new Rect2(m.At + new Vector2(-20, -20) * s, new Vector2(v == null ? 40 : 56, 40) * s), new(m.Region, null))); float w = Width(Ui.Title, info.Name, NameSize) * s; zones.Add((new Rect2(m.At.X - w / 2 - 3, m.At.Y + 18 * s, w + 6, 18 * s), new(m.Region, null)));
        }
        Stubs(l, m, info, a);
    }
    static string Percent(double x) { int i = (int)Math.Round(x); return percents[Math.Clamp(i, 0, 100)]; }
    static readonly string[] percents = Enumerable.Range(0, 101).Select(i => i + "%").ToArray(), toWorld = Lore.Worlds.Select(w => "to " + w.Name).ToArray();
    HouseId HouseOf(int owner) => owner == View!.Seat ? View.Me.Id : View.Rival(owner)!.Id;

    /// <summary>Short lanes to other worlds. A click on one flies there.</summary>
    void Stubs(Layer l, Mark m, RegionInfo info, float a)
    {
        if (a < .3f) return; int count = View?.Regions.Count ?? Lore.Regions.Length, seen = 0, all = 0; foreach (int j in info.Links) if (j < count && Lore.Regions[j].World != info.World && (seen & 1 << (int)Lore.Regions[j].World) == 0) { seen |= 1 << (int)Lore.Regions[j].World; all++; }
        if (all == 0) return; float x = 0, y = m.At.Y + (m.Low + 12); if (info.Satellite) { float total = -8; for (int k = 0; k < 7; k++) if ((seen & 1 << k) != 0) total += Width(Ui.CondSemi, toWorld[k], 15) + 40; x = Math.Max(Math.Min(m.At.X - total / 2, room.End.X - total - 8), room.Position.X + 8); if (m.Region == Dockyards) { x = m.At.X + 54; y = m.At.Y; } }
        for (int k = 0; k < 7; k++)
        {
            if ((seen & 1 << k) == 0) continue; float w = Width(Ui.CondSemi, toWorld[k], 15) + 32; Vector2 at;
            if (info.Satellite) { at = new(x + w / 2, y); x += w + 8; } else { float side = m.At.X >= lens.Centre.X ? 1 : -1; at = m.At + new Vector2(side * (m.Half + 28 + w / 2), -30); }
            var box = new Rect2(at.X - w / 2, at.Y - 11, w, 22); var what = new Hot(-1, (World)k); bool hot = hover == what; var blue = new Color("9fc0ff");
            Plate(l, box, hot ? blue : blue.Lerp(Night, .5f), a, true); l.DrawString(Ui.CondSemi, new(box.Position.X + 10, at.Y + 5), toWorld[k], HorizontalAlignment.Left, -1, 15, (hot ? Colors.White : blue.Lerp(Colors.White, .35f)).Alpha(a));
            var tip = new Vector2(box.End.X - 10, at.Y); l.DrawLine(tip + new Vector2(-4, -4), tip, blue.Alpha(a), 1.6f, true); l.DrawLine(tip, tip + new Vector2(-4, 4), blue.Alpha(a), 1.6f, true); zones.Add((box, what));
            if (!info.Satellite) { var to = new Vector2(m.At.X < at.X ? box.Position.X : box.End.X, at.Y); l.DrawDashedLine(m.At + (to - m.At).Normalized() * 23, to, blue.Alpha(.8f * a), 1.5f, 5, true, true); }
        }
    }

    // ------------------------------------------------------------ the Solar System

    void DrawSystem(Layer l)
    {
        zones.Clear(); if (showcase || leg != null) return;
        foreach (var p in solar.Planets)
        {
            float low = p.Screen.Y + p.Px * (p.World == World.Saturn ? 1.25f : 1.0f);
            if (p.World is not { } w) { Words(l, Ui.Head, new(p.Screen.X, low + 18), p.Name, 13, Ui.Mute.Alpha(.75f), .6f); continue; }
            bool open = Open(w), hot = hover.World == w; int size = 19; var name = p.Name; var at = new Vector2(p.Screen.X, w == World.Luna ? p.Screen.Y - p.Px - 27 : low + 25);
            if (hot) { float r = p.Px * (w == World.Saturn ? 1.75f : 1.22f) + 5; for (int i = 0; i < 4; i++) l.DrawArc(p.Screen, r, i * MathF.PI / 2 + .35f, i * MathF.PI / 2 + 1.22f, 20, Ui.Accent.Lerp(Colors.White, .4f).Alpha(p.Hover), 2, true); }
            Words(l, Ui.Title, at, name, size, open ? hot ? Colors.White : Ui.Text : Ui.Mute.Alpha(.8f)); float wide = Width(Ui.Title, name, size); zones.Add((new Rect2(at.X - wide / 2 - 6, at.Y - 18, wide + 12, 38), new(-1, w)));
            if (!open || View == null) continue; int n = 0; foreach (var r in View.Regions) if (Lore.Regions[r.Id].World == w) n++; float gap = 11, x = at.X - (n - 1) * gap / 2;
            foreach (var r in View.Regions)
            {
                if (Lore.Regions[r.Id].World != w) continue; var c = OwnerColor(r.Owner); var q = new Vector2(x, at.Y + 12); x += gap; l.DrawCircle(q, 5, Night.Alpha(.75f), true, -1, true);
                if (r.Owner == Region.Minor) l.DrawCircle(q, 3, c.Alpha(.8f), false, 1.2f, true); else l.DrawCircle(q, 3.7f, c, true, -1, true);
                if (r.Id == View.Throne) l.DrawTextureRect(MapArt.Smooth(Ui.Icon("claim")), new Rect2(at.X - (n - 1) * gap / 2 - 23, q.Y - 8, 15, 15), false, Crown);   // in front of the row
            }
        }
        foreach (var n in notes) Note(l, n.At, n.Text, n.Attack ? new Color("ff8a4c") : new Color("dfe8f7"), n.Vis);
    }
}
