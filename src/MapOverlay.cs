using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Everything drawn over the 3D map: province markers and names, roads, planned orders, and the names in the Solar System.
/// Lines of one kind are one mesh, all plates and icons come from one picture, and all words are written last, so the whole overlay is a handful of draw calls.
/// </summary>
public partial class MapStage
{
    /// <summary>One flat drawing. Roads and arrows are ribbons whose dashes and flow are made in a shader, so they only have to be drawn again when the view moves.</summary>
    sealed partial class Layer : Control
    {
        public Action<Layer>? Paint; readonly List<Vector2> p = [], uv = []; readonly List<Color> c = []; readonly List<int> ix = []; readonly List<Word> words = [];
        readonly record struct Word(Font Font, Vector2 At, float Scale, string Text, int Size, Color Tint, float Dark);
        public override void _Draw()
        {
            p.Clear(); uv.Clear(); c.Clear(); ix.Clear(); words.Clear(); Paint?.Invoke(this); if (ix.Count > 0) RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), ix.ToArray(), p.ToArray(), c.ToArray(), uv.ToArray());
            if (words.Count == 0) return; words.Sort((a, b) => a.Font.GetInstanceId().CompareTo(b.Font.GetInstanceId()) is var f && f != 0 ? f : a.Size - b.Size);
            for (int pass = 0; pass < 3; pass++) foreach (var w in words)
            {
                if (pass < 2 && w.Dark <= 0) continue; DrawSetTransform(w.At, 0, new(w.Scale, w.Scale));
                if (pass == 2) DrawString(w.Font, default, w.Text, HorizontalAlignment.Left, -1, w.Size, w.Tint); else DrawStringOutline(w.Font, default, w.Text, HorizontalAlignment.Left, -1, w.Size, pass == 0 ? 10 : 5, Night.Alpha((pass == 0 ? .30f : .75f) * w.Dark * w.Tint.A));
            }
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
        /// <summary>Writes a word once everything else is drawn. At is the left end of its baseline, and dark the strength of the shadow around it.</summary>
        public void Write(Font f, Vector2 at, string s, int size, Color tint, float scale = 1, float dark = 0) { if (tint.A > .01f) words.Add(new(f, at, scale, s, size, tint, dark)); }
        /// <summary>Draws a shape or an icon from the sheet, so that the shape itself has this radius.</summary>
        public void Stamp(string name, Vector2 mid, float radius, Color tint) { float k = radius * MapSheet.Bleed; DrawTextureRectRegion(MapSheet.Picture, new Rect2(mid - new Vector2(k, k), new(2 * k, 2 * k)), MapSheet.At(name), tint); }
        /// <summary>A plate with round ends.</summary>
        public void Pill(Rect2 at, Color tint)
        {
            var cell = MapSheet.At("disc"); float high = at.Size.Y * MapSheet.Bleed, cap = high / 2, top = at.Position.Y - (high - at.Size.Y) / 2, left = at.Position.X + at.Size.Y / 2, right = at.End.X - at.Size.Y / 2; var half = cell.Size / 2;
            DrawTextureRectRegion(MapSheet.Picture, new Rect2(left - cap, top, cap, high), new Rect2(cell.Position, half.X, cell.Size.Y), tint); DrawTextureRectRegion(MapSheet.Picture, new Rect2(left, top, right - left, high), new Rect2(cell.Position + new Vector2(half.X - 1, 0), 2, cell.Size.Y), tint);
            DrawTextureRectRegion(MapSheet.Picture, new Rect2(right, top, cap, high), new Rect2(cell.Position + new Vector2(half.X, 0), half.X, cell.Size.Y), tint);
        }
        /// <summary>A dark pill with a thin border.</summary>
        public void Plate(Rect2 at, Color border, float a, float solid = .94f) { Pill(at, border.Alpha(a)); Pill(at.Grow(-1.3f), new Color(.030f, .044f, .078f, solid * a)); }
        /// <param name="half">Half the width of the ribbon in pixels, including its soft edge.</param>
        /// <param name="kind">What the shader learns about the way along: pixels for dashes, nothing for a plain line, or 0 to 1 for an arrow.</param>
        public void Ribbon(ReadOnlySpan<Vector2> at, ReadOnlySpan<float> alpha, float half, Color tint, Line kind)
        {
            float total = 0; for (int i = 1; i < at.Length; i++) total += at[i].DistanceTo(at[i - 1]); if (total < 2) return; float run = 0; int start = p.Count; if (kind == Line.Arrow) tint.B = total / 2000;
            for (int i = 0; i < at.Length; i++)
            {
                if (i > 0) run += at[i].DistanceTo(at[i - 1]);
                var d = (at[Math.Min(i + 1, at.Length - 1)] - at[Math.Max(i - 1, 0)]).Normalized(); var n = new Vector2(-d.Y, d.X) * half; float u = kind switch { Line.Dashed => run, Line.Plain => -1, _ => run / total }; var k = tint; k.A *= alpha[i];
                p.Add(at[i] + n); p.Add(at[i] - n); uv.Add(new(u, half)); uv.Add(new(u, -half)); c.Add(k); c.Add(k);
                if (i > 0) { int a = start + i * 2 - 2; ix.Add(a); ix.Add(a + 1); ix.Add(a + 2); ix.Add(a + 1); ix.Add(a + 3); ix.Add(a + 2); }
            }
        }
        public void Stroke(Vector2 a, Vector2 b, Color tint, Line kind = Line.Plain) => Ribbon([a, b], [1, 1], 4, tint, kind);
        /// <param name="mark">Added to the UVs, which run from -1 to 1, to tell the shader more about this square.</param>
        public void Quad(Vector2 mid, Vector2 x, Vector2 y, Color tint, Vector2 mark = default)
        {
            int a = p.Count; p.Add(mid - x - y); p.Add(mid + x - y); p.Add(mid + x + y); p.Add(mid - x + y); uv.Add(mark + new Vector2(-1, -1)); uv.Add(mark + new Vector2(1, -1)); uv.Add(mark + new Vector2(1, 1)); uv.Add(mark + new Vector2(-1, 1)); for (int i = 0; i < 4; i++) c.Add(tint);
            ix.Add(a); ix.Add(a + 1); ix.Add(a + 2); ix.Add(a); ix.Add(a + 2); ix.Add(a + 3);
        }
        /// <summary>The same along a curve.</summary>
        public void Strip(ReadOnlySpan<Vector2> at, float half, Color tint, float markX, float markY)
        {
            int start = p.Count; for (int i = 0; i < at.Length; i++)
            {
                var d = (at[Math.Min(i + 1, at.Length - 1)] - at[Math.Max(i - 1, 0)]).Normalized(); var n = new Vector2(-d.Y, d.X) * half; float u = i * 2f / (at.Length - 1) - 1 + markX; p.Add(at[i] + n); p.Add(at[i] - n); uv.Add(new(u, 1 + markY)); uv.Add(new(u, -1 + markY)); c.Add(tint); c.Add(tint);
                if (i > 0) { int a = start + i * 2 - 2; ix.Add(a); ix.Add(a + 1); ix.Add(a + 2); ix.Add(a + 1); ix.Add(a + 3); ix.Add(a + 2); }
            }
        }
    }
    enum Line { Plain, Dashed, Arrow }
    /// <summary>The marker of one province. Spot is where the province is, and At is where the marker ended up after making room for its neighbors.</summary>
    sealed class Mark { public int Region; public Vector2 Spot, At; public float Vis, Half, Top, Low; public bool Fixed; }

    Layer roads = null!, arrows = null!, tokens = null!; Layer[] layers = []; readonly List<Mark> marks = [], markPool = []; readonly List<(Rect2 Area, Hot What)> zones = [];
    float ink; bool dirty = true; ulong lastView;
    readonly Vector2[] way = new Vector2[40]; readonly float[] fade = new float[40];

    void MakeLayers()
    {
        Layer Make(Action<Layer> paint, string? shader)
        {
            var l = new Layer { Paint = paint, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps, TopLevel = false }; AddChild(l); l.SetAnchorsPreset(LayoutPreset.FullRect);
            if (shader != null) l.Material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://assets/shaders/{shader}.gdshader") }; return l;
        }
        roads = Make(l => { DrawOrbits(l); DrawRoads(l); }, "road"); arrows = Make(DrawArrows, "arrow"); tokens = Make(l => { if (face == null) DrawSystem(l); else DrawTokens(l); }, null); layers = [roads, arrows, tokens]; MakeStage();
    }

    /// <summary>
    /// The names, roads and markers belong to one place at a time: a world, or null for the Solar System. They stay on their place while they fade away, and those of the next place appear when the camera has nearly come to rest.
    /// </summary>
    World? face;
    void UpdateOverlay(float dt)
    {
        bool late = trip == null || trip.T > .70f, ready = Current == null ? late : late && built == Current && hold > .6f && diving < 0; if (face != Current && ink == 0 && ready) { face = Current; hover = Hot.None; }
        float to = face == Current && ready && !showcase ? 1 : 0; ink = to >= ink ? Math.Min(to, ink + dt * 3.2f) : Math.Max(0, ink - dt * 6);
        bool solarView = face == null; foreach (var l in new[] { sparks, crests }) if (l.Visible = act != null && arrived && !Flying) { l.Position = -Origin; l.QueueRedraw(); }
        foreach (var p in solar.Planets) p.Hover = MapGeo.Damp(p.Hover, solarView && p.World is { } on && Current == null && (hover.World == on || hinted == on) ? 1 : 0, 12, dt);
        var h = new HashCode(); h.Add(lens.Focal); h.Add(lens.Centre); h.Add(lens.View); h.Add(turn.Lon); h.Add(turn.Lat); h.Add(turn.Bend); h.Add(turn.Tall); h.Add(ink); h.Add(room.Position); h.Add(room.Size); if (trip != null) h.Add(ball); ulong view = (ulong)h.ToHashCode();
        bool popping = false; foreach (var s in sats) popping |= s.Pop < 1;
        if (view != lastView || popping) dirty = true; lastView = view;
        // The planets of the Solar System always move a little.
        if (!dirty && !(solarView && ink > 0)) return;
        dirty = false; if (face != null && face == built) { PlaceMarks(); PlaceChips(); } else { marks.Clear(); chips.Clear(); if (solarView) PlaceNames(); }
        // The layers work in canvas coordinates.
        foreach (var l in layers) { l.Position = -Origin; l.Modulate = new(1, 1, 1, MapGeo.Smooth(0, 1, ink)); l.Visible = ink > 0; if (l.Visible) l.QueueRedraw(); }
        if (ink <= 0) zones.Clear();
    }

    // ------------------------------------------------------------ places

    bool Project(double la, double lo, double lift, out Vector2 at, out float vis)
    {
        turn.Place(la, lo, lift, out var pos, out var up); at = lens.Screen(Seen(pos));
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
            m.Region = i; float name = Width(Ui.Title, r.Name, NameSize); bool rising = View?.Regions[i].Rising != null; bool tall = View != null && (i == View.Throne || Plans(i).Any()); m.Half = Math.Max(name / 2 + 11, 44); m.Top = tall ? 36 : 22; m.Low = rising ? 59 : 47; m.Fixed = r.Satellite;
            if (r.Satellite)
            {
                int k = sats.FindIndex(s => s.Region == i); if (k < 0) { markPool.Add(m); continue; } var s = sats[k]; float size = s.Extent * s.Unit;
                // The marker of the Dockyards goes above their ring, because the one of Ganymede is below it.
                m.Spot = s.At; m.Vis = MapGeo.Ease(s.Pop * 1.4f - .4f); float under = i == GanymedeMoon ? s.Unit * 2.35f : s.Works != null ? size * 1.05f : size * 1.24f; m.At = i == Dockyards ? s.At - new Vector2(0, size * 1.05f + (rising ? 66 : 54)) : s.At + new Vector2(0, under + 26); if (surface && stacked) m.At = m.At.Lerp(s.At - new Vector2(size * 1.05f + m.Half + 14, 27), MapGeo.Ease(Unrolled));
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
        // On the flat map a name stays inside the frame, also at the poles.
        if (surface && Unrolled > 0) { var box = FlatBox.Grow(-6); float flat = MapGeo.Smooth(.6f, 1, Unrolled); foreach (var m in marks) if (!m.Fixed) { float k = Size01(m); m.At = m.At.Lerp(m.At.Clamp(box.Position + new Vector2(m.Half, m.Top) * k, box.End - new Vector2(m.Half, m.Low) * k), flat); } }
    }
    const int NameSize = 16;
    static float Size01(Mark m) => .72f + .28f * m.Vis;
    Mark? MarkOf(int region) { foreach (var m in marks) if (m.Region == region) return m; return null; }

    static readonly Dictionary<(Font, string, int), float> widths = [];
    static float Width(Font f, string s, int size) => widths.TryGetValue((f, s, size), out var w) ? w : widths[(f, s, size)] = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;
    static readonly string[] digits = Enumerable.Range(0, 200).Select(i => i.ToString()).ToArray();
    static string Number(int n) => n >= 0 && n < digits.Length ? digits[n] : n.ToString();

    static readonly Color Night = new("03050b"), Crown = new("ffd873"), Sky = new("9fc0ff"), Strike = new("ff8a4c"), Calm = new("dfe8f7");
    /// <summary>Writes centred words with a soft shadow, for names that stand on the bare sky.</summary>
    static void Words(Layer l, Font f, Vector2 middle, string s, int size, Color c, float dark = 1) => l.Write(f, new(middle.X - Width(f, s, size) / 2, middle.Y), s, size, c, dark: dark);

    // ------------------------------------------------------------ chips to other worlds

    /// <summary>A button beside a province that has a lane to another world. A click on it flies there.</summary>
    readonly record struct Chip(Rect2 Box, World To, Mark Mark);
    readonly List<Chip> chips = []; readonly List<Rect2> taken = [], marches = [], row = []; readonly Dictionary<int, int> chipSide = []; const float ChipHigh = 24;

    /// <summary>Finds a place for the chips of every province that covers no marker, no moon, no other chip and as little of the roads as possible.</summary>
    void PlaceChips()
    {
        chips.Clear(); taken.Clear(); marches.Clear(); if (showcase) return; int count = View?.Regions.Count ?? Lore.Regions.Length; Span<int> to = stackalloc int[7];
        foreach (var m in marks) if (m.Vis > .3f) { float s = Size01(m); taken.Add(new Rect2(m.At - new Vector2(20, m.Top) * s, new Vector2(76, m.Top + 14) * s)); taken.Add(new Rect2(m.At + new Vector2(-m.Half, 22) * s, new Vector2(m.Half * 2, m.Low - 22) * s)); }
        foreach (var s in sats) { float k = s.Unit * s.Extent * .92f; taken.Add(new Rect2(s.At - new Vector2(k, k), new(2 * k, 2 * k))); }
        void Busy(int from, int to) { if (MarkOf(from) is { Vis: > .3f } a && MarkOf(to) is { Vis: > .3f } b) for (float t = .3f; t < .8f; t += .2f) marches.Add(new Rect2(a.At.Lerp(b.At, t) - new Vector2(24, 12), new(48, 24))); }
        foreach (var o in Orders) if (o.Kind == OrderKind.March) Busy(o.From, o.Region);
        foreach (var m in marks) foreach (int j in Lore.Regions[m.Region].Links) if (j > m.Region && j < count) Busy(m.Region, j);
        for (int region = 0; region < count; region++)
        {
            if (MarkOf(region) is not { Vis: > .3f } m) continue; var info = Lore.Regions[region]; int n = 0; foreach (int j in info.Links) if (j < count && Lore.Regions[j].World != info.World && !to[..n].Contains((int)Lore.Regions[j].World)) to[n++] = (int)Lore.Regions[j].World;
            if (n == 0) continue; float total = -8, widest = 0; for (int i = 0; i < n; i++) { float w = ChipWide(to[i]); total += w + 8; widest = Math.Max(widest, w); }
            var sat = m.Fixed ? sats.Find(s => s.Region == region) : null; float ring = sat != null ? sat.Unit * sat.Extent * 1.15f : 0, low = m.At.Y + m.Low + 6, high = Math.Min(m.At.Y - m.Top, sat != null ? sat.At.Y - ring : 1e9f) - 8, out1 = Math.Max(m.Half, 56) + 10; bool right = m.At.X >= Disc.X, above = region == Dockyards;
            int best = 0; float least = 1e9f; int last = chipSide.GetValueOrDefault(region, -1);
            for (int way = 0; way < 8; way++)
            {
                // A row that would have to slide away from its marker loses against a column beside it.
                Lay(way, to[..n]); float cost = way * 90 - (way == last ? 260 : 0) + (way < 2 ? Math.Max(0, Math.Abs((row[0].Position.X + row[^1].End.X) / 2 - m.At.X) - total / 4) * 200 : 0); foreach (var box in row) { cost += (box.Area - box.Intersection(room).Area) * 4; foreach (var t in taken) cost += box.Grow(3).Intersection(t).Area; foreach (var t in marches) cost += box.Intersection(t).Area * .6f; }
                if (cost < least) { least = cost; best = way; }
            }
            chipSide[region] = best; Lay(best, to[..n]); for (int i = 0; i < n; i++) { chips.Add(new(row[i], (World)to[i], m)); taken.Add(row[i]); }

            // Below or above in a row, or beside the marker or the moon in a column.
            void Lay(int way, ReadOnlySpan<int> worlds)
            {
                row.Clear(); if (sat == null) way = way switch { 0 => right ? 2 : 3, 1 => right ? 3 : 2, 2 => 0, 3 => 1, _ => way }; else if (above) way = way switch { 0 => 2, 1 => 3, 2 => 1, 3 => 0, _ => way };
                if (way < 2) { float x = Math.Clamp(m.At.X - total / 2, room.Position.X, Math.Max(room.Position.X, room.End.X - total)); foreach (int w in worlds) { row.Add(new Rect2(x, way == 0 ? low : high - ChipHigh, ChipWide(w), ChipHigh)); x += ChipWide(w) + 8; } return; }
                float tall = worlds.Length * (ChipHigh + 6) - 6; bool east = way % 2 == 0; var mid = way < 4 ? m.At + new Vector2(0, sat == null ? -22 : 8) : way < 6 && sat != null ? sat.At : m.At + new Vector2(0, 40); float gap = way is 4 or 5 && sat != null ? ring + 10 : out1, y = mid.Y - tall / 2;
                foreach (int w in worlds) { row.Add(new Rect2(east ? mid.X + gap : mid.X - gap - ChipWide(w), y, ChipWide(w), ChipHigh)); y += ChipHigh + 6; }
            }
        }
    }
    static float ChipWide(int world) => Width(Ui.CondSemi, toWorld[world], 16) + 34;

    // ------------------------------------------------------------ orbits and roads

    void DrawOrbits(Layer l)
    {
        if (face == null || built is not { } w || w != face) return; if (surface && Unrolled > .9f) Frame(l, MapGeo.Smooth(.9f, 1, Unrolled)); if (sats.Count == 0 || Hollow(w)) return; var c = Disc; float R = DiscSize, flat = MapGeo.Ease(Unrolled), a = (surface ? 1 - MapGeo.Smooth(.05f, .5f, (float)zoom.X) : 1) * .34f; if (a <= 0) return; const int n = 120; Span<Vector2> at = stackalloc Vector2[n + 1]; Span<float> fades = stackalloc float[n + 1];
        foreach (var s in sats)
        {
            if (s.Region == Dockyards) continue; var d = s.At - c;
            if (flat < 1)
            {
                // A circle seen at a slant that passes through the satellite. Its far half goes behind the planet.
                bool one = surface; float slant = one ? -.42f : 0, q = one ? .24f : .52f; var u = d.Rotated(-slant); float rad = MathF.Sqrt(u.X * u.X + u.Y / q * (u.Y / q));
                for (int i = 0; i <= n; i++)
                {
                    float t = i * MathF.Tau / n; var e = new Vector2(MathF.Cos(t) * rad, MathF.Sin(t) * rad * q); var p = c + e.Rotated(slant); bool behind = e.Y < 0;
                    at[i] = p; fades[i] = behind && p.DistanceTo(c) < R * 1.01f ? 0 : Beside(p) * (behind ? .5f : p.DistanceTo(c) < R ? .4f : 1);
                }
                l.Ribbon(at, fades, 4, Ui.Neutral.Alpha(a * (1 - flat)), Line.Plain);
            }
            if (flat > 0 && !surface)
            {
                float rad = s.At.X - c.X, half = .42f, gap = s.Region == GanymedeMoon ? s.Unit * 2.5f : s.Unit * 1.35f;
                for (int i = 0; i <= n; i++) { float t = -half + i * half * 2 / n; at[i] = c + new Vector2(MathF.Cos(t), MathF.Sin(t)) * rad; fades[i] = at[i].DistanceTo(s.At) > gap ? 1 - MathF.Abs(t) / half : 0; }
                l.Ribbon(at, fades, 4, Ui.Neutral.Alpha(a * flat * 1.3f), Line.Plain);
            }
        }
    }

    Rect2 FlatBox { get { float per = Per, x = MathF.PI * per, high = per * (float)turn.Stretch, y = MapGeo.Rad(Projection.FlatEdge) * high; var mid = Disc + new Vector2(0, (float)turn.Lat * high); return new Rect2(mid - new Vector2(x, y), new Vector2(x, y) * 2).Grow(3); } }
    /// <summary>A thin frame with stronger corners around the flat map.</summary>
    void Frame(Layer l, float a)
    {
        var box = FlatBox;
        var c = new Color("7f97c8");
        for (int i = 0; i < 4; i++)
        {
            var p = box.Position + new Vector2(i % 2 * box.Size.X, i / 2 * box.Size.Y); var d = new Vector2(i % 2 == 0 ? 1 : -1, i / 2 == 0 ? 1 : -1); l.Stroke(p, p + new Vector2(d.X * 26, 0), c.Alpha(.95f * a)); l.Stroke(p, p + new Vector2(0, d.Y * 26), c.Alpha(.95f * a));
            if (i % 2 == 0) l.Stroke(p, p + new Vector2(box.Size.X, 0), c.Alpha(.36f * a)); if (i / 2 == 0) l.Stroke(p, p + new Vector2(0, box.Size.Y), c.Alpha(.36f * a));
        }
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
        if (bulge == 0) return n; var d = way[n - 1] - way[0]; var side = new Vector2(d.Y, -d.X); if (side.Y > 0) side = -side;
        if (!surface)
        {
            // Between two moons the way leads around the planet, if there is a way around it at all.
            if (side.Dot((way[0] + way[n - 1]) / 2 - Disc) < 0) side = -side; for (int k = 0; k < 5 && Crossing(); k++) bulge += .09f;
            bool Crossing() { for (int i = 0; i < n; i++) { var p = Bent(i); if (p.DistanceTo(way[0]) > gapA + 9 && p.DistanceTo(way[n - 1]) > gapB + 9 && Shown(p) < 1) return true; } return false; }
        }
        for (int i = 0; i < n; i++) way[i] = Bent(i);
        return n;
        Vector2 Bent(int i) { float t = i / (n - 1f); return way[i] + side * (bulge * 4 * t * (1 - t)); }
    }
    /// <summary>0 on a moon or station and 1 next to it, for lines that pass behind them.</summary>
    float Beside(Vector2 p) { float seen = 1; foreach (var s in sats) { float r = s.Unit * s.Extent * (s.Works != null ? 1.05f : 1.24f); seen = Math.Min(seen, MapGeo.Smooth(r, r + 8, p.DistanceTo(s.At))); } return seen; }
    /// <summary>How much can be seen of a line in the space behind a gas giant: nothing behind the planet, and a little through its rings.</summary>
    float Shown(Vector2 p)
    {
        if (surface) return 1; if (Hollow(face)) return Beside(p); var q = (p - Disc).Rotated(body?.Look.Roll ?? 0); float R = DiscSize, seen = Math.Min(MapGeo.Smooth(R, R + 14, q.Length()), Beside(p));
        if (face == World.Saturn) seen = Math.Min(seen, .25f + .75f * MapGeo.Smooth(2.27f, 2.36f, new Vector2(q.X, q.Y / Math.Max(MathF.Sin(Math.Abs((float)turn.Lat)), .05f)).Length() / R)); return seen;
    }
    /// <summary>Makes a path one even curve through its middle. Near the edge of the globe the points crowd together, and the head of an arrow would fold up there.</summary>
    void Curve(int n)
    {
        if (n < 3) return; float limit = Per * .88f; if (turn.Bend < .9) for (int i = 1; i < n; i++) if (way[i].DistanceTo(way[i - 1]) > limit) return;   // it goes around the edge of the flat map
        Vector2 a = way[0], b = way[n - 1], c = (way[(n - 1) / 2] + way[n / 2]) - (a + b) / 2; for (int i = 0; i < n; i++) { float t = i / (n - 1f); way[i] = a * ((1 - t) * (1 - t)) + c * (2 * t * (1 - t)) + b * (t * t); }
    }
    /// <summary>Cuts the ends off a path so that it stops at the edge of the markers.</summary>
    static int Trim(Vector2[] w, float[] f, int n, float start, float end)
    {
        if (n < 2) return 0; int a = 0, b = n - 1; Vector2 p0 = w[0], p1 = w[n - 1]; while (a < b && w[a].DistanceTo(p0) < start) a++; while (b > a && w[b].DistanceTo(p1) < end) b--; if (b - a < 2) return 0;
        for (int i = a; i <= b; i++) { w[i - a] = w[i]; f[i - a] = f[i]; } return b - a + 1;
    }
    /// <summary>Draws a path, split where the flat map ends at its left and right edge.</summary>
    void Ribbon(Layer l, int n, float half, Color tint, Line kind)
    {
        int from = 0; float limit = Per * .88f; for (int i = 1; i <= n; i++) if (i == n || turn.Bend < .9 && way[i].DistanceTo(way[i - 1]) > limit) { if (i - from > 1) l.Ribbon(way.AsSpan(from, i - from), fade.AsSpan(from, i - from), half, tint, kind); from = i; }
    }

    void DrawRoads(Layer l)
    {
        int count = View?.Regions.Count ?? Lore.Regions.Length; if (showcase) return;
        if (face == null)
        {
            foreach (var (a, b) in Lanes())
            {
                int k = Lane(a, b); bool hot = hover.From is { } from ? (hover.World, from) == (a, b) || (hover.World, from) == (b, a) : (hover.World ?? hinted) is { } on && (on == a || on == b); for (int i = 0; i < k; i++) fade[i] = Clearance(way[i], 7); if (k > 0) l.Ribbon(way.AsSpan(0, k), fade.AsSpan(0, k), 4, Sky.Alpha(hot ? .95f : .42f), Line.Dashed);
            }
            return;
        }
        if (built is not { } w) return;
        foreach (var m in marks) if (!m.Fixed && m.At.DistanceTo(m.Spot) > 24) l.Stroke(m.Spot, m.At, OwnerColor(OwnerOf(m.Region)).Lerp(Colors.White, .3f).Alpha(.9f * m.Vis));
        for (int i = 0; i < count; i++) if (Lore.Regions[i].World == w) foreach (int j in Lore.Regions[i].Links)
        {
            if (j < i || j >= count || Lore.Regions[j].World != w || i == Dockyards && j == GanymedeMoon) continue;
            // The roads out of the selected province tell what its legions could do there.
            int other = Selected == i ? j : Selected == j ? i : -1; bool hot = other >= 0; float to = hot ? targets[other] : 0; var tint = to > 1.5f ? Strike : to > .5f ? Colors.White : new Color("d5def0");
            int n = Path(i, j, .02f, 0); n = Trim(way, fade, n, gapA, gapB); if (!surface) for (int k = 0; k < n; k++) fade[k] *= Shown(way[k]); if (n > 0) Ribbon(l, n, 4, tint.Alpha(to > 0 ? .95f : hot ? .65f : .44f), Line.Dashed);
        }
        Mark? done = null; foreach (var c in chips) if (!c.Mark.Fixed && c.Mark != done)
        {
            done = c.Mark; var to = new Vector2(c.Mark.At.X < c.Box.Position.X ? c.Box.Position.X : c.Mark.At.X > c.Box.End.X ? c.Box.End.X : c.Mark.At.X, Math.Clamp(c.Mark.At.Y, c.Box.Position.Y, c.Box.End.Y)); l.Stroke(c.Mark.At + (to - c.Mark.At).Normalized() * 20, to, Sky.Alpha(.7f * c.Mark.Vis), Line.Dashed);
        }
    }
    IEnumerable<(World A, World B)> Lanes() { foreach (var a in Lore.Worlds) foreach (var b in Lore.Worlds) if (a.Id < b.Id && Open(a.Id) && Open(b.Id) && Lore.Lane(a.Id, b.Id)) yield return (a.Id, b.Id); }
    readonly Dictionary<(World, World), float> bows = []; static readonly float[] bends = [.16f, -.16f, .28f, -.28f, .05f, .42f, -.42f];
    /// <summary>The fleet lane between two worlds in the Solar System view, as a curve in way. It bends to the side where it meets the fewest planets and names.</summary>
    int Lane(World a, World b)
    {
        var p = solar.Of(a); var q = solar.Of(b); var d = q.Screen - p.Screen; float len = d.Length(), r0 = p.Px + 9, r1 = q.Px + 9; if (len < r0 + r1 + 8) return 0; var side = new Vector2(d.Y, -d.X) / len; if (side.Y > 0) side = -side; const int n = 40;
        float best = .16f, least = 1e9f, last = bows.GetValueOrDefault((a, b), 9); foreach (float bow in bends) { float cost = MathF.Abs(bow) * 6 - (bow == last ? 3 : 0); for (int i = 0; i < n; i++) cost += 1 - Clearance(At(i, bow), 34, p, q); if (cost < least) { least = cost; best = bow; } }
        bows[(a, b)] = best; for (int i = 0; i < n; i++) { way[i] = At(i, best); fade[i] = 1; } return n;
        Vector2 At(int i, float bow) { float at = (r0 + (len - r0 - r1) * i / (n - 1)) / len; return p.Screen + d * at + side * (Math.Clamp(len * bow, -170, 170) * 4 * at * (1 - at)); }
    }
    /// <summary>How much can be seen of a lane at a point: nothing behind a planet or the Sun, little behind a name.</summary>
    /// <param name="room">Over how many pixels beside a planet the lane fades in.</param>
    float Clearance(Vector2 p, float room, MapSolar.Planet? a = null, MapSolar.Planet? b = null)
    {
        float seen = MapGeo.Smooth(1.05f, 1.35f, p.DistanceTo(solar.SunAt) / solar.SunPx);
        foreach (var x in solar.Planets)
        {
            if (x == a || x == b) continue; var q = p - x.Screen; seen = Math.Min(seen, MapGeo.Smooth(x.Px * 1.02f, x.Px * 1.02f + room, q.Length())); if (x.World != World.Saturn) continue;
            q = q.Rotated(x.Body.Look.Roll); seen = Math.Min(seen, MapGeo.Smooth(1, 1.08f, new Vector2(q.X / 2.27f, q.Y / .75f).Length() / x.Px));
        }
        foreach (var x in names) if (x.Box.HasPoint(p)) seen = Math.Min(seen, .12f); return seen;
    }

    // ------------------------------------------------------------ orders

    /// <summary>A small plate on an arrow: how many legions march, or where they come from.</summary>
    readonly record struct Tag(Vector2 At, string Icon, string Text, bool Attack, float Vis) { public Rect2 Box { get { float w = Width(Ui.CondBold, Text, 18) + (Icon == "" ? 20 : 44); return new(At.X - w / 2, At.Y - 13, w, 26); } } }
    readonly List<Tag> notes = []; readonly List<Rect2> flown = [];   // flown: the arrows drawn so far, so that later plates keep off them
    /// <summary>How much a box would hide or be hidden, in square pixels.</summary>
    float Crowd(Rect2 box)
    {
        float sum = (box.Area - box.Intersection(room).Area) * 3; foreach (var n in notes) sum += n.Box.Intersection(box).Area; foreach (var f in flown) sum += f.Intersection(box).Area; if (face == null) foreach (var n in names) sum += n.Box.Intersection(box).Area; else foreach (var t in taken) sum += t.Intersection(box).Area; return sum;
    }
    /// <summary>Puts the plate of an arrow where it hides the least, as close to the middle of its way as possible.</summary>
    void Mid(int n, string icon, string text, bool attack)
    {
        Tag best = default; float least = 1e9f; for (int i = 0; i < 9; i++) { int k = Math.Clamp((int)((.5f + (i + 1) / 2 * (i % 2 == 0 ? .075f : -.075f)) * n), 0, n - 1); var t = new Tag(way[k], icon, text, attack, fade[k]); float cost = Crowd(t.Box) + i * 12; if (cost < least) { least = cost; best = t; } }
        notes.Add(best);
    }

    void DrawArrows(Layer l)
    {
        notes.Clear(); flown.Clear(); sailing.Clear(); if (showcase || View == null || act != null) return;
        // The short arrows to places out of sight come last, because they can go anywhere.
        bool Shown(int region) => MarkOf(region) is { Vis: > .1f };
        foreach (var o in Orders.OrderBy(o => Shown(o.From) && Shown(o.Region) ? 0 : 1))
        {
            if (o.Kind is not (OrderKind.March or OrderKind.IronRain) || o.From < 0 || o.Region < 0 || o.From >= View.Regions.Count || o.Region >= View.Regions.Count) continue;
            bool attack = !View.IsMine(o.Region), rain = o.Kind == OrderKind.IronRain; World wa = Lore.Regions[o.From].World, wb = Lore.Regions[o.Region].World; var tint = new Color(attack ? .25f : 0, 0, 0, 1); string icon = rain ? "rain" : attack ? "attack" : "march";
            if (face == null)
            {
                if (wa == wb) continue; int k = Lane(wa, wb); if (k == 0) continue; l.Ribbon(way.AsSpan(0, k), fade.AsSpan(0, k), 14, tint, Line.Arrow); Sail(way.AsSpan(0, k), o.Amount, false); Mid(k, icon, Number(o.Amount), attack); continue;
            }
            if (rain && wb == face) { Rain(l, o); continue; }
            bool seen = Shown(o.From), there = Shown(o.Region), near = wa == face && wb == face;
            if (near && seen && there)
            {
                int n = Arc(o.From, o.Region); if (n == 0) continue; Ribbon(l, n, 14, tint, Line.Arrow); Mid(n, icon, Number(o.Amount), attack); for (int i = 0; i < n; i += 2) flown.Add(new Rect2(way[i], default).Grow(9));
            }
            else if (wa == face || wb == face)
            {
                // The other end is on another world or behind this one, so the arrow is short and its plate names that province.
                bool leaving = near ? seen : wa == face; var m = MarkOf(leaving ? o.From : o.Region); if (m == null) continue; var at = m.At; float gap = 23;
                foreach (var s in sats) if (s.Region == m.Region) { at = m.Spot; gap = s.Unit * s.Extent * (s.Works != null ? 1.03f : 1.22f) + 5; }
                string where = Number(o.Amount) + (leaving ? " to " : " from ") + Lore.InText(leaving ? o.Region : o.From); var outer = Outside(at, gap, new(default, icon, where, attack, m.Vis), near ? Toward(m, leaving ? o.Region : o.From) : at - Disc, near ? 1200 : 260); Vector2 a = leaving ? at : outer, b = leaving ? outer : at, d = b - a; var side = new Vector2(d.Y, -d.X) * .08f; if (side.Y > 0) side = -side;
                for (int i = 0; i < 24; i++) { float t = i / 23f; way[i] = a.Lerp(b, t) + side * (4 * t * (1 - t)); fade[i] = m.Vis; }
                float end = Reach(new Tag(outer, icon, where, attack, 1).Box, d.Normalized()) + 2; int n = Trim(way, fade, 24, leaving ? gap : end, leaving ? end : gap); if (n > 0) l.Ribbon(way.AsSpan(0, n), fade.AsSpan(0, n), 14, tint, Line.Arrow); if (n > 1 && leaving && !near) Sail(way.AsSpan(0, n), o.Amount, rain: false);
                notes.Add(new(outer, icon, where, attack, m.Vis));
            }
        }
    }
    static readonly float[] bulges = [.16f, .34f, -.36f];
    /// <summary>The way of an arrow inside this world. It bows to the side where it runs over the fewest markers and does not go behind the panels.</summary>
    int Arc(int from, int to)
    {
        int best = 0, least = int.MaxValue;
        for (int i = 0; i < bulges.Length; i++) { int n = Lay(i), cost = i * 2; for (int k = 0; k < n; k++) { if (!room.HasPoint(way[k])) cost += 2; foreach (var t in taken) if (t.HasPoint(way[k])) cost++; } if (cost < least) { least = cost; best = i; } }
        return Lay(best);
        int Lay(int i) { int n = Path(from, to, .15f, bulges[i]); Curve(n); return Trim(way, fade, n, gapA - 3, gapB + 1); }
    }
    /// <summary>The icon of an order that is carried out inside a province, or null for all others.</summary>
    static string? PlanIcon(Order o) => o.Kind switch
    {
        OrderKind.Build => o.Works switch { Works.Forts => "fort", Works.Mines => "mine", _ => "market" }, OrderKind.PressClaim => "claim",
        OrderKind.Recruit => "recruit", OrderKind.Informants => "informants", OrderKind.Crackdown => "crackdown", OrderKind.Relief => "relief", OrderKind.Court => "court", OrderKind.Parley => "parley", _ => null,
    };
    IEnumerable<Order> Plans(int region) => showcase || View == null ? [] : Orders.Where(o => PlanIcon(o) != null && (o.Kind == OrderKind.PressClaim ? View.Throne : o.Region) == region);
    /// <summary>How far it is from the middle of a box to its edge in a direction.</summary>
    static float Reach(Rect2 box, Vector2 d) => Math.Min(box.Size.X / 2 / Math.Max(Math.Abs(d.X), .001f), box.Size.Y / 2 / Math.Max(Math.Abs(d.Y), .001f));
    /// <summary>The direction on the screen in which the way to a province behind the planet begins.</summary>
    Vector2 Toward(Mark from, int to)
    {
        var a = Lore.Regions[from.Region]; var b = Lore.Regions[to]; double la = MapGeo.Rad(b.Lat), lo = MapGeo.Rad(b.Lon); if (!a.Satellite && !b.Satellite) MapGeo.Along(MapGeo.Rad(a.Lat), MapGeo.Rad(a.Lon), la, lo, .15f, turn.Bend, out la, out lo);
        Project(la, lo, 0, out var p, out _); return p - from.Spot;
    }
    /// <summary>A free spot around a marker or station where an arrow to a place out of sight can end: in the direction of away if possible (firm says how much that matters), inside the free part of the screen, and not on top of anything.</summary>
    Vector2 Outside(Vector2 from, float gap, Tag tag, Vector2 away, float firm)
    {
        away = away.Length() < 40 ? new(.8f, -.6f) : away.Normalized(); var best = from + away * (gap + 100); float least = 1e9f;
        for (int i = 0; i < 32; i++) for (int far = 66; far <= 126; far += 30)
        {
            var d = Vector2.FromAngle(i * MathF.Tau / 32); var p = from + d * (gap + far + Reach(tag.Box, d)); float cost = (1 - d.Dot(away)) * firm + (far - 66) * 4 + Crowd((tag with { At = p }).Box.Grow(4));
            for (float t = .35f; t < 1; t += .2f) cost += Crowd(new Rect2(from + d * (gap + far * t) - new Vector2(11, 11), new Vector2(22, 22))) * 2.5f; foreach (var s in sats) cost += Math.Max(0, s.Unit * s.Extent + 40 - s.At.DistanceTo(p)) * 30;
            if (cost < least) { least = cost; best = p; }
        }
        return best;
    }
    /// <summary>An Iron Rain falls steeply out of the sky, in several streaks, and hits the ground in rings.</summary>
    void Rain(Layer l, Order o)
    {
        var m = MarkOf(o.Region); if (m == null || m.Vis < .05f) return; var info = Lore.Regions[o.Region]; var hit = m.At; float squash = 1; Vector2 ax = new(86, 0), ay = new(0, 86);
        if (!info.Satellite) { turn.Place(MapGeo.Rad(info.Lat), MapGeo.Rad(info.Lon), 0, out _, out var up); squash = Math.Max(up.Z, .3f); var lean = new Vector2(up.X, -up.Y); lean = lean.Length() < .05f ? Vector2.Down : lean.Normalized(); ay = lean * 86 * squash; ax = new Vector2(-lean.Y, lean.X) * 86; }
        l.Quad(hit, ax, ay, new Color(.75f, 0, 0, m.Vis)); Sail([hit + new Vector2(-74, -292)], o.Amount, true);
        for (int s = 0; s < 5; s++)
        {
            float k = s - 2; var end = hit + new Vector2(k * 15, MathF.Abs(k) * -5 + 2); var start = end + new Vector2(-74 + k * 12, -285 + MathF.Abs(k) * 26); const int n = 18;
            for (int i = 0; i < n; i++) { float t = i / (n - 1f); way[i] = start.Lerp(end, t) + new Vector2(34 * t * (1 - t), 0); fade[i] = m.Vis * (s == 2 ? 1 : .72f); }
            l.Ribbon(way.AsSpan(0, n), fade.AsSpan(0, n), 14, new Color(.5f, 0, 0, 1), Line.Arrow);
        }
        // Its number stands beside the streaks, or beside the marker when there is no room above it.
        Tag best = default; float least = 1e9f; foreach (var off in stackalloc Vector2[] { new(-50, -150), new(-44, -100), new(74, -70), new(-88, -58), new(94, -4), new(-94, -4) }) { var t = new Tag(hit + off, "rain", Number(o.Amount), true, m.Vis); float cost = Crowd(t.Box); if (cost < least) { least = cost; best = t; } }
        notes.Add(best);
    }

    // ------------------------------------------------------------ markers

    void DrawTokens(Layer l)
    {
        zones.Clear(); if (showcase) return; int count = View?.Regions.Count ?? 0;
        // The far ones first, so that the near ones cover them.
        marks.Sort((a, b) => Rank(a) - Rank(b) is var top && top != 0 ? top : a.Vis != b.Vis ? a.Vis.CompareTo(b.Vis) : a.Region.CompareTo(b.Region)); int Rank(Mark m) => m.Region == Selected ? 2 : m.Region == hover.Region ? 1 : 0;
        foreach (var c in chips)
        {
            var what = new Hot(-1, c.To); bool hot = hover == what; float a = c.Mark.Vis * Loud(-1); l.Plate(c.Box, hot ? Sky : Sky.Lerp(Night, .5f), a); var mid = c.Box.GetCenter(); l.Write(Ui.CondSemi, new(c.Box.Position.X + 11, mid.Y + 5.5f), toWorld[(int)c.To], 16, (hot ? Colors.White : Sky.Lerp(Colors.White, .45f)).Alpha(a));
            l.Write(Ui.CondBold, new(c.Box.End.X - 16, mid.Y + 5), "›", 18, Sky.Alpha(a)); zones.Add((c.Box, what));
        }
        DrawHavens(l); foreach (var m in marks) Token(l, m, View != null && m.Region < count ? View.Regions[m.Region] : null);
        foreach (var n in notes) Note(l, n);
    }
    static void Note(Layer l, Tag n)
    {
        if (n.Vis < .1f) return; var c = n.Attack ? Strike : Calm; var box = n.Box; float text = Width(Ui.CondBold, n.Text, 18); l.Plate(box, c.Lerp(Night, .2f), n.Vis);
        if (n.Icon != "") l.Stamp(n.Icon, new(box.Position.X + 18, n.At.Y), 8.5f, c.Alpha(n.Vis)); l.Write(Ui.CondBold, new(box.End.X - text - 10, n.At.Y + 6.5f), n.Text, 18, c.Lerp(Colors.White, .5f).Alpha(n.Vis));
    }

    void Token(Layer l, Mark m, RegionView? v)
    {
        var info = Lore.Regions[m.Region]; bool hot = hover.Region == m.Region, sel = Selected == m.Region; int owner = OwnerOf(m.Region); float a = m.Vis * Loud(m.Region), s = Size01(m) * (hot ? 1.06f : 1); var c = OwnerColor(owner); Vector2 P(float x, float y) => m.At + new Vector2(x, y) * s;
        if (m.At.DistanceTo(m.Spot) > 24 && !m.Fixed) l.Stamp("disc", m.Spot, 3.5f, c.Lerp(Colors.White, .3f).Alpha(a));
        l.Stamp("glow", P(0, 2), 34 * s, Night.Alpha(.75f * a)); if (sel) l.Stamp("glow", m.At, 42 * s, Chosen.Alpha(.8f * a));
        // The garrison: its plate starts under the disc. Nobody counts legions while the battle for them is still being shown.
        if (v != null && !was.ContainsKey(m.Region))
        {
            string n = v.Troops is { } t ? Number(t) : "?"; float w = Width(Ui.CondBold, n, 20), on = sel || targets[m.Region] > 0 ? 4.5f : 0; l.Plate(new Rect2(P(-2, -12.5f), new Vector2(35 + on + w, 25) * s), c.Lerp(Night, .35f), a); l.Write(Ui.CondBold, P(22.5f + on, 7), n, 20, (v.Troops == null ? Ui.Dim : Colors.White).Alpha(a), s);
        }
        // Great Houses carry a shield, everybody else a disc.
        bool shield = owner >= 0; string form = shield ? "shield" : "disc"; float wide = shield ? 3.5f : 0;
        if (sel) { l.Stamp(form, m.At, (23 + wide) * s, Night.Alpha(.7f * a)); l.Stamp(form, m.At, (21.5f + wide) * s, Chosen.Alpha(a)); }
        else if (targets[m.Region] > 0) { l.Stamp("disc", m.At, 23 * s, Night.Alpha(.6f * a)); l.Stamp("dashes", m.At, 23 * s, (targets[m.Region] > 1.5f ? Strike : Calm).Alpha(.95f * a)); }
        if (shield)
        {
            var h = HouseOf(owner); l.Stamp("shield", m.At, 21.5f * s, Night.Alpha(a)); l.Stamp("shield", m.At, 20 * s, c.Lerp(Colors.White, hot ? .7f : .4f).Alpha(a)); l.Stamp("shield", m.At, 18 * s, c.Alpha(a)); l.Stamp(MapSheet.Crest(h), P(0, -1.2f), 13.2f * s, Ui.Charge(h).Alpha(a));
        }
        else
        {
            bool rebels = owner == Region.Rebels; l.Stamp("disc", m.At, 18 * s, c.Alpha(a)); l.Stamp("disc", m.At, 15.4f * s, new Color("0a0f1b").Lerp(c, hot ? .30f : .13f).Alpha(a)); l.Stamp(rebels ? "rising" : "minor", m.At, (rebels ? 14 : 11.5f) * s, c.Lerp(Colors.White, rebels ? .5f : .45f).Alpha(a));
        }
        float x = 0; if (View != null && m.Region == View.Throne) { l.Stamp("disc", P(0, -26), 12 * s, Night.Alpha(.7f * a)); l.Stamp("claim", P(0, -26), 9.5f * s, Crown.Alpha(a)); x = 25; }
        foreach (var o in Plans(m.Region))
        {
            // What the player has ordered here. New legions show their number.
            string n = o.Kind == OrderKind.Recruit ? "+" + Number(o.Amount) : ""; float w = n == "" ? 24 : 32 + Width(Ui.CondBold, n, 16); l.Plate(new Rect2(P(x - 12, -38), new Vector2(w, 24) * s), Ui.Accent.Lerp(Night, .15f), a); l.Stamp(PlanIcon(o)!, P(x, -26), 7.8f * s, Ui.Accent.Lerp(Colors.White, .35f).Alpha(a)); if (n != "") l.Write(Ui.CondBold, P(x + 11, -20.5f), n, 16, Colors.White.Alpha(a), s); x += w + 3;
        }
        float half = Width(Ui.Title, info.Name, NameSize) / 2; var plate = new Rect2(P(-half - 10, 22), new Vector2(half * 2 + 20, 23) * s); if (sel) l.Plate(plate, Chosen, a); else if (hot) l.Plate(plate, c, a); else l.Pill(plate, new Color(.030f, .044f, .078f, .74f * a));
        l.Write(Ui.Title, P(-half, 39.5f), info.Name, NameSize, (owner == Region.Minor ? new Color("d3dae8") : View != null && owner == View.Seat || sel ? Colors.White : c.Lerp(Colors.White, .62f)).Alpha(a), s);
        if (v?.Rising is { } rise)
        {
            string p = Percent(rise); float w = Width(Ui.CondBold, p, 15); l.Pill(new Rect2(P(-31 - w / 2, 46), new Vector2(62 + w, 17) * s), new Color(.030f, .044f, .078f, .80f * a)); l.Pill(new Rect2(P(-24 - w / 2, 52), new Vector2(44, 5) * s), Ui.RebelRed.Darkened(.65f).Alpha(a)); l.Pill(new Rect2(P(-24 - w / 2, 52), new Vector2(Math.Max(5, 44 * (float)Math.Clamp(rise / 100, 0, 1)), 5) * s), Ui.RebelRed.Lightened(.1f).Alpha(a));
            l.Write(Ui.CondBold, P(25 - w / 2, 59.5f), p, 15, Ui.RebelRed.Lightened(.45f).Alpha(a), s);
        }
        if (a > .35f) { zones.Add((new Rect2(P(-20, -20), new Vector2(v == null ? 40 : 60, 40) * s), new(m.Region, null))); zones.Add((plate, new(m.Region, null))); }
    }
    static readonly Color Chosen = new("fff3d0");
    static string Percent(double x) { int i = (int)Math.Floor(x); return percents[Math.Clamp(i, 0, 100)]; }
    static readonly string[] percents = Enumerable.Range(0, 101).Select(i => i + "%").ToArray(), toWorld = Lore.Worlds.Select(w => "to " + w.InText).ToArray();
    HouseId HouseOf(int owner) => owner == View!.Seat ? View.Me.Id : View.Rival(owner)!.Id;

    // ------------------------------------------------------------ the Solar System

    /// <summary>The name of a planet with the row of its provinces, and where they stand.</summary>
    readonly record struct Caption(MapSolar.Planet Planet, Rect2 Box, int Provinces);
    readonly List<Caption> names = []; readonly Dictionary<MapSolar.Planet, int> nameSide = []; const float Dot = 13;

    /// <summary>Puts every name below its planet, or on another side when something is in the way there.</summary>
    void PlaceNames()
    {
        names.Clear(); if (showcase) return;
        foreach (var p in solar.Planets.OrderBy(p => p.World == null))
        {
            int n = p.World is { } w && Open(w) && View != null ? View.Regions.Count(r => Lore.Regions[r.Id].World == w) : 0; float wide = Math.Max(Width(p.World == null ? Ui.Head : Ui.Title, p.Name, p.World == null ? 14 : 20), n * Dot + (n > 0 && View!.Throne is var t && Lore.Regions[t].World == p.World ? 44 : 0)) + 8, high = n > 0 ? 42 : 24;
            float side = p.Px * (p.World == World.Saturn ? 2.2f : 1.05f) + 8, up = p.Px * (p.World == World.Saturn ? 1.2f : 1.02f) + 5; int best = 0, last = nameSide.GetValueOrDefault(p, -1); float least = 1e9f; Rect2 spot = default;
            for (int way = 0; way < 4; way++)
            {
                var at = p.Screen + way switch { 0 => new Vector2(-wide / 2, up), 1 => new(-wide / 2, -up - high), 2 => new(side, -high / 2), _ => new(-side - wide, -high / 2) }; var box = new Rect2(at, wide, high);
                float cost = way * 120 - (way == last ? 400 : 0) + (box.Area - box.Intersection(room).Area) * 2 + Cover(solar.SunAt, solar.SunPx * 1.05f); foreach (var x in names) cost += box.Grow(6).Intersection(x.Box).Area * 2; foreach (var q in solar.Planets) if (q != p) cost += Cover(q.Screen, q.Px * (q.World == World.Saturn ? 1.6f : 1.1f));
                if (cost < least) { least = cost; best = way; spot = box; }
                float Cover(Vector2 c, float r) => box.Intersection(new Rect2(c - new Vector2(r, r), new(2 * r, 2 * r))).Area * 2;
            }
            nameSide[p] = best; if (n > 0 || room.Grow(6).Encloses(spot)) names.Add(new(p, spot, n));   // no half names beside the panels
        }
    }

    void DrawSystem(Layer l)
    {
        zones.Clear(); if (showcase) return;
        foreach (var (p, box, n) in names)
        {
            float mid = box.GetCenter().X; if (p.World is not { } w) { Words(l, Ui.Head, new(mid, box.Position.Y + 16), p.Name, 14, Ui.Dim.Alpha(.7f), .6f); continue; }
            bool open = Open(w), hot = hover.World == w || hinted == w;
            if (hot) { float r = p.Px * (w == World.Saturn ? 1.75f : 1.22f) + 5; for (int i = 0; i < 4; i++) l.DrawArc(p.Screen, r, i * MathF.PI / 2 + .35f, i * MathF.PI / 2 + 1.22f, 20, Ui.Accent.Lerp(Colors.White, .4f).Alpha(p.Hover), 2, true); }
            Words(l, Ui.Title, new(mid, box.Position.Y + 19), p.Name, 20, open ? hot ? Colors.White : Ui.Text : Ui.Mute.Alpha(.8f)); zones.Add((box, new(-1, w))); if (n == 0) continue;
            float x = mid - (n - 1) * Dot / 2, y = box.Position.Y + 32; l.Pill(new Rect2(x - 9, y - 8, (n - 1) * Dot + 18, 16), Night.Alpha(.6f));
            if (Lore.Regions[View!.Throne].World == w) l.Stamp("claim", new(x - 20, y - 1), 8, Crown);
            foreach (var r in View.Regions)
            {
                if (Lore.Regions[r.Id].World != w) continue; int owner = OwnerOf(r.Id); var c = OwnerColor(owner); if (owner == Region.Minor) { l.Stamp("disc", new(x, y), 4, c.Alpha(.8f)); l.Stamp("disc", new(x, y), 2.6f, Night); } else l.Stamp("disc", new(x, y), 4.8f, c); x += Dot;
            }
        }
        DrawFarHavens(l); foreach (var n in notes) Note(l, n);
        if (hover is not { From: { } from, World: { } end }) return;
        // A lane under the pointer says where a click on it leads.
        int k = Lane(from, end); if (k == 0) return; string to = toWorld[(int)end]; float wide = ChipWide((int)end); var at = way[k * 2 / 3]; var plate = new Rect2(at - new Vector2(wide, ChipHigh) / 2, new(wide, ChipHigh)); l.Plate(plate, Sky, 1); l.Write(Ui.CondSemi, new(plate.Position.X + 11, at.Y + 5.5f), to, 16, Colors.White); l.Write(Ui.CondBold, new(plate.End.X - 16, at.Y + 5), "›", 18, Sky);
    }
}
