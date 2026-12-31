using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// What lies over the 3D map: which marks stand where, the ways to other worlds, roads, orbits and planned orders.
/// Every layer is one batch of triangles with its words on top, so the whole overlay is a handful of draw calls. MapMarks.cs draws the marks, MapChart.cs the Solar System and MapLayer.cs the triangles.
/// </summary>
public partial class MapStage
{
    Layer roads = null!, arrows = null!, tokens = null!; Layer[] layers = []; readonly List<Mark> marks = [], markPool = []; readonly List<(Rect2 Area, Hot What)> zones = [];
    float ink; bool dirty = true; ulong lastView;
    readonly Vector2[] way = new Vector2[40]; readonly float[] fade = new float[40];

    void MakeLayers()
    {
        Layer Make(Action<Layer> paint, string? shader)
        {
            var l = new Layer { Paint = paint, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps, TopLevel = false, Sheet = shader == null }; AddChild(l); l.SetAnchorsPreset(LayoutPreset.FullRect);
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
        bool late = trip == null || trip.T > .55f, ready = Current == null ? late : late && built == Current && hold > .6f && diving < 0; if (face != Current && ink == 0 && ready) { face = Current; hover = Hot.None; if (Current is { } at && !Playing && !showcase && MoonsOf(at).Length > 0) Sfx.Play("map_moons"); }
        float to = face == Current && ready && !showcase ? 1 : 0; ink = to >= ink ? Math.Min(to, ink + dt * 4.5f) : Math.Max(0, ink - dt * 6);
        bool solarView = face == null; foreach (var l in new[] { sparks, crests }) if (l.Visible = act != null && arrived && !Flying) { l.Position = -Origin; l.QueueRedraw(); }
        foreach (var p in solar.Planets) p.Hover = MapGeo.Damp(p.Hover, solarView && p.World is { } on && Current == null && (hover.World == on || hinted == on) ? 1 : 0, 12, dt);
        var h = new HashCode(); h.Add(lens.Focal); h.Add(lens.Centre); h.Add(lens.View); h.Add(turn.Lon); h.Add(turn.Lat); h.Add(turn.Bend); h.Add(turn.Tall); h.Add(ink); h.Add(room.Position); h.Add(room.Size); if (trip != null) h.Add(ball); ulong view = (ulong)h.ToHashCode();
        Dodge(dt); Air(dt); bool popping = Kindle(dt); foreach (var s in sats) popping |= s.Pop < 1;
        bool still = view == lastView && !popping; if (!still || !resting) dirty = true; resting = still; lastView = view; Layer.Pixel = 1 / Math.Max(GetScreenTransform().Scale.X, .1f); brief = Layer.Pixel > 1.3f;
        // The planets of the Solar System always move a little.
        if (!dirty && !(solarView && ink > 0)) return;
        dirty = false; if (face != null && face == built) { PlaceMarks(); PlaceChips(); } else { marks.Clear(); chips.Clear(); if (solarView) PlaceNames(dt); }
        // The layers work in canvas coordinates.
        foreach (var l in layers) { l.Position = -Origin; l.Modulate = new(1, 1, 1, MapGeo.Smooth(0, 1, ink)); l.Visible = ink > 0; if (l.Visible) l.QueueRedraw(); }
        if (ink <= 0) zones.Clear();
    }

    /// <summary>How far the mark of each province is lit. At the edge of the globe a mark is either there or not: it lights up and goes out in a moment, so that none stays half faded where the globe comes to rest. True while one is changing.</summary>
    readonly float[] lit = new float[Lore.Regions.Length];
    bool Kindle(float dt)
    {
        bool busy = false; for (int i = 0; i < lit.Length; i++) { var m = MarkOf(i); float from = Selected == i && act == null || hover.Region == i ? .10f : .24f, goal = m != null && (m.Fixed || m.Vis > (lit[i] > .5f ? from - .04f : from)) ? 1 : 0; if (lit[i] == goal) continue; lit[i] = m == null || m.Fixed ? goal : Mathf.MoveToward(lit[i], goal, dt * 6); busy = true; }
        return busy;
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

    /// <summary>
    /// The longitude at which the mark of a province stands, in radians. Its latitude is always that of Lore.Regions.
    /// The ice of Mars runs along the whole foot of the flat map. There its mark slides east, to where the land above it is empty, and not between Attica, Argyre and Hellas, which need all the room for themselves.
    /// </summary>
    double Meridian(RegionInfo r) => MapGeo.Rad(r.Lon + (r.Id == Lore.SouthernIce ? 86 * MapGeo.Ease(Unrolled) : 0));
    void PlaceMarks()
    {
        snug = 1 - .11f * (surface ? MapGeo.Ease(Unrolled) : 0); markPool.AddRange(marks); marks.Clear(); if (built is not { } w || showcase) return; int count = View?.Regions.Count ?? Lore.Regions.Length;
        for (int i = 0; i < count; i++)
        {
            var r = Lore.Regions[i]; if (r.World != w) continue; Mark m; if (markPool.Count > 0) { m = markPool[^1]; markPool.RemoveAt(markPool.Count - 1); } else m = new();
            m.Region = i; Measure(m, r, View?.Regions[i]); m.Fixed = r.Satellite;
            if (r.Satellite)
            {
                int k = sats.FindIndex(s => s.Region == i); if (k < 0) { markPool.Add(m); continue; } var s = sats[k]; float size = s.Extent * s.Unit;
                m.Spot = s.At; m.Vis = MapGeo.Ease(s.Pop * 1.4f - .4f); float under = i == GanymedeMoon ? s.Unit * 2.35f : s.Works != null ? size * 1.05f : size * 1.24f; m.At = i == Dockyards ? Above(s, size * 1.05f, m) : s.At + new Vector2(0, under + (View?.Regions[i].Forts > 0 ? 38 : 26));
                if (surface && stacked)
                {
                    m.At = m.At.Lerp(s.At - new Vector2(size * 1.05f + m.Half + 14, 41), MapGeo.Ease(Unrolled));
                    // Above the flat map the line of its people would lie on the frame, so it stands a little higher, up to the line of the goals. Not where the map is so large that it lies under the whole mark.
                    if (m.At.Y + m.Low * Size01(m) + 5 - FlatBox.Position.Y is > 0 and var deep) m.At.Y = Math.Max(m.At.Y - deep * MapGeo.Smooth(40, 24, deep) * MapGeo.Smooth(.6f, 1, Unrolled), Math.Min(m.At.Y, room.Position.Y + m.Top * Size01(m) - 10));
                }
                // Where a note covers its place below the moon, it stands beside it.
                else if (i != Dockyards && Boxes(m) is var (badge, words) && lids.Where(x => x.On > 0 && badge.Merge(words).Intersects(x.Full)).Select(x => x.On).DefaultIfEmpty().Max() is > 0 and var on) m.At = m.At.Lerp(s.At + new Vector2(under + m.Side + 4, -8), MapGeo.Ease(on));
            }
            else { Project(MapGeo.Rad(r.Lat), Meridian(r), 0, out m.Spot, out m.Vis); m.At = m.Spot; if (m.Vis <= .01f) { markPool.Add(m); continue; } }
            marks.Add(m);
        }
        // The mark of the Dockyards goes above their ring, because the one of Ganymede is below it. It stands a little to the left, where the ring falls away and leaves room for the words.
        Vector2 Above(Sat s, float r, Mark m)
        {
            float x = r * .5f, y = Math.Max(s.At.Y - MathF.Sqrt(r * r - x * x) - 6 - m.Low, room.Position.Y + m.Top + 2), low = Math.Clamp((s.At.Y - y - m.Low - 6) / r, 0, 1); return new(s.At.X - r * MathF.Sqrt(1 - low * low) - m.Half, y);
        }
        // Push marks that overlap apart. It depends only on where they are, so they glide while the globe turns. The badges of the fleets stay where they are.
        MoorBoxes(); bool flat = surface && Unrolled > 0; float frame = flat ? MapGeo.Smooth(.6f, 1, Unrolled) : 0; var edge = flat ? FlatBox.Grow(-6) : default;
        int over = lids.Count(x => x.Now.Size.X > 0); float far = 72 + 92 * MapGeo.Ease(lids.Max(x => x.On)), gap = flat ? 2 + 6 * MapGeo.Ease(Unrolled) : 2;   // on the flat map all of them stand side by side, and need a little air between them
        for (int round = 0; round < 16; round++)
        {
            foreach (var m in marks) if (!m.Fixed) for (int i = 0; i < moorings.Count; i++) { var (badge, words) = Boxes(m); var all = badge.Merge(words); var way = Inland(i, all.GetCenter().Y) ? new Vector2(Math.Max(0, all.Grow(gap).Intersection(moorings[i]).Size.X), 0) : Apart(all, moorings[i]); if (Walled(i, all, way)) way = new(0, moorings[i].Position.Y - all.End.Y - gap); else if (Sunk(i, all, way)) way = Beside(all, moorings[i]); m.At += way * (m.Vis * .6f); }
            for (int i = 0; i < marks.Count; i++) for (int j = i + 1; j < marks.Count; j++)
            {
                // The triangle of one may stand beside the words of the other, so all four pairs of boxes count, and the one that covers the most decides.
                Mark a = marks[i], b = marks[j]; if (a.Fixed && b.Fixed || Math.Abs(a.At.X - b.At.X) > a.Half + b.Half || Math.Abs(a.At.Y - b.At.Y) > 145) continue; var (a1, a2) = Boxes(a); var (b1, b2) = Boxes(b); Vector2 push = default; float most = 0;
                void Try(Rect2 x, Rect2 y) { float area = x.Grow(gap - 2).Intersection(y).Area; if (area > most) { most = area; push = Apart(x, y); } } Try(a1, b1); Try(a1, b2); Try(a2, b1); Try(a2, b2); if (most == 0) continue;
                float share = a.Fixed ? 0 : b.Fixed ? 1 : .5f, soft = Math.Min(a.Vis, b.Vis) * .8f; a.At += push * (share * soft); b.At -= push * ((1 - share) * soft);
            }
            // It does not go far from its land, a little further to get out from under a note, and on the flat map it stays inside the frame, also at the poles.
            foreach (var m in marks) if (!m.Fixed)
            {
                // At the foot of the globe a mark lifts its words out of the panels, unless the camera is so close that its land lies far below them.
                float need = m.Spot.Y + m.Low * Size01(m) - room.End.Y - 4; if (need > 0) m.At.Y = Math.Min(m.At.Y, m.Spot.Y - need * MapGeo.Smooth(64, 40, need) * MapGeo.Smooth(.3f, 0, Unrolled));
                m.At = m.Spot + (m.At - m.Spot).LimitLength(far); if (!flat) continue; float k = Size01(m); var low = edge.Position + new Vector2(m.Half, m.Top) * k; m.At = m.At.Lerp(m.At.Clamp(low, low.Max(edge.End - new Vector2(m.Half, m.Low) * k)), frame); }   // a map that the camera leaves gets smaller than a mark
        }
        foreach (var m in marks) m.Hid = Covered(m);
        // Between two fleets of the column there is no room above or below, so a mark can only get out to the side of the land.
        bool Inland(int i, float y) => i >= column && !(i == column && y < moorings[i].GetCenter().Y) && !(i == moorings.Count - 1 && y > moorings[i].GetCenter().Y);
        // On the flat map the frame may close the way to the side of a note or a bar, and then a mark can only get out upwards.
        bool Walled(int i, Rect2 all, Vector2 way) => i < over && frame > .5f && way.X != 0 && (all.Position.X + way.X < edge.Position.X || all.End.X + way.X > edge.End.X);
        // On the globe the way down from under a note can end below the bars at the foot. Then the shortest of the other three ways counts.
        bool Sunk(int i, Rect2 all, Vector2 way) => i < over && !flat && way.Y > 0 && all.End.Y + way.Y > room.End.Y;
        Vector2 Beside(Rect2 a, Rect2 b) { float left = b.Position.X - a.End.X - gap, right = b.End.X - a.Position.X + gap, up = b.Position.Y - a.End.Y - gap, side = right < -left ? right : left; return -up < Math.Abs(side) ? new(0, up) : new(side, 0); }
        // The shortest way for the first box out of the second one. Sideways is a little better than up or down, because land lies beside land.
        Vector2 Apart(Rect2 a, Rect2 b)
        {
            var over = a.Grow(gap).Intersection(b); if (over.Area <= 0) return default; Vector2 from = a.GetCenter(), to = b.GetCenter(); return over.Size.X < over.Size.Y * 1.2f ? new(from.X < to.X ? -over.Size.X : over.Size.X, 0) : new(0, from.Y < to.Y ? -over.Size.Y : over.Size.Y);
        }
    }
    // ------------------------------------------------------------ chips to other worlds

    /// <summary>A button beside a province that has a lane to another world. A click on it flies there.</summary>
    readonly record struct Chip(Rect2 Box, World To, Mark Mark);
    readonly List<Chip> chips = []; readonly List<Rect2> taken = [], marches = [], row = []; readonly Dictionary<int, int> chipSide = []; const float ChipHigh = 26;

    /// <summary>Finds a place for the chips of every province that covers no marker, no moon, no other chip and as little of the roads as possible.</summary>
    void PlaceChips()
    {
        chips.Clear(); taken.Clear(); marches.Clear(); if (showcase) return; int count = View?.Regions.Count ?? Lore.Regions.Length; Span<int> to = stackalloc int[7];
        foreach (var m in marks) if (m.Vis > .3f) { var (badge, words) = Boxes(m); taken.Add(badge); taken.Add(words); }
        foreach (var s in sats) { float k = s.Unit * s.Extent * .92f; taken.Add(new Rect2(s.At - new Vector2(k, k), new(2 * k, 2 * k))); } taken.AddRange(moorings);
        void Busy(int from, int to) { if (MarkOf(from) is { Vis: > .3f } a && MarkOf(to) is { Vis: > .3f } b) for (float t = .3f; t < .8f; t += .2f) marches.Add(new Rect2(a.At.Lerp(b.At, t) - new Vector2(24, 12), new(48, 24))); }
        foreach (var o in Orders) if (o.Kind == OrderKind.March) Busy(o.From, o.Region);
        foreach (var m in marks) foreach (int j in Lore.Regions[m.Region].Links) if (j > m.Region && j < count) Busy(m.Region, j);
        for (int region = 0; region < count; region++)
        {
            if (MarkOf(region) is not { Vis: > .3f } m) continue; var info = Lore.Regions[region]; int n = 0; foreach (int j in info.Links) if (j < count && Lore.Regions[j].World != info.World && !to[..n].Contains((int)Lore.Regions[j].World)) to[n++] = (int)Lore.Regions[j].World;
            if (n == 0) continue; float total = -8, widest = 0; for (int i = 0; i < n; i++) { float w = ChipWide(to[i]); total += w + 8; widest = Math.Max(widest, w); }
            var sat = m.Fixed ? sats.Find(s => s.Region == region) : null; float ring = sat != null ? sat.Unit * sat.Extent * (sat.Works != null ? 1.08f : 1.26f) : 0, low = m.At.Y + m.Low + 6, high = Math.Min(m.At.Y - (region == Selected && act == null ? Math.Max(m.Top, RingSize + 3) : m.Top), sat != null ? sat.At.Y - ring : 1e9f) - 8, out1 = Math.Max(m.Half, 56) + 10; bool right = m.At.X >= Disc.X, above = region == Dockyards;
            int best = 0; float least = 1e9f; int last = chipSide.GetValueOrDefault(region, -1);
            for (int way = 0; way < 8; way++)
            {
                // A row that would have to slide away from its marker loses against a column beside it. Two chips on each other hide both, so that counts the most.
                Lay(way, to[..n]); float cost = way * 90 - (way == last ? 260 : 0) + (Side(way) < 2 ? Math.Max(0, Math.Abs((row[0].Position.X + row[^1].End.X) / 2 - m.At.X) - total / 4) * 200 : 0); foreach (var box in row) { cost += (box.Area - box.Intersection(room).Area) * 4; foreach (var t in taken) cost += box.Grow(3).Intersection(t).Area; foreach (var t in marches) cost += box.Intersection(t).Area * .6f; foreach (var c in chips) cost += box.Grow(3).Intersection(c.Box).Area * 4; }
                if (cost < least) { least = cost; best = way; }
            }
            chipSide[region] = best; Lay(best, to[..n]); for (int i = 0; i < n; i++) { chips.Add(new(row[i], (World)to[i], m)); taken.Add(row[i]); }

            // The order in which the places are tried: below the marker first, or beside it when the marker itself stands above its moon.
            int Side(int i) => above ? i switch { 0 => 2, 1 => 3, 2 => 6, 3 => 7, 4 => 5, 5 => 4, 6 => 1, _ => 0 } : sat == null && !right && i is >= 2 and < 6 ? i ^ 1 : i;
            // Below or above in a row, or beside the marker or the moon in a column.
            void Lay(int way, ReadOnlySpan<int> worlds)
            {
                row.Clear(); way = Side(way);
                if (way < 2)
                {
                    // What a row would only touch at one end, like the words of the next mark, it makes room for.
                    float x = Math.Clamp(m.At.X - total / 2, room.Position.X, Math.Max(room.Position.X, room.End.X - total)), aside = 0; var strip = new Rect2(x, way == 0 ? low : high - ChipHigh, total, ChipHigh).Grow(4);
                    foreach (var t in taken) if (strip.Intersection(t) is { Area: > 0 } o && o.Size.X < total / 4) aside = t.GetCenter().X < strip.GetCenter().X ? Math.Max(aside, o.Size.X) : Math.Min(aside, -o.Size.X);
                    x = Math.Clamp(x + aside, room.Position.X, Math.Max(room.Position.X, room.End.X - total)); foreach (int w in worlds) { row.Add(new Rect2(x, way == 0 ? low : high - ChipHigh, ChipWide(w), ChipHigh)); x += ChipWide(w) + 8; } return;
                }
                float tall = worlds.Length * (ChipHigh + 6) - 6; bool east = way % 2 == 0; var mid = way < 4 ? m.At + new Vector2(0, sat == null ? -6 : 8) : way < 6 && sat != null ? sat.At : m.At + new Vector2(0, 48); float gap = way is 4 or 5 && sat != null ? ring + 10 : out1, y = mid.Y - tall / 2;
                foreach (int w in worlds) { row.Add(new Rect2(east ? mid.X + gap : mid.X - gap - ChipWide(w), y, ChipWide(w), ChipHigh)); y += ChipHigh + 6; }
            }
        }
    }
    static float ChipWide(int world) => Width(Ui.CondSemi, toWorld[world], 16) + 36; static readonly string[] toWorld = Lore.Worlds.Select(w => "to " + w.InText).ToArray();

    // ------------------------------------------------------------ orbits and roads

    void DrawOrbits(Layer l)
    {
        if (face == null || built is not { } w || w != face) return; if (surface && Unrolled > .9f) Frame(l, MapGeo.Smooth(.9f, 1, Unrolled)); if (surface && Unrolled < .1f) Bezel(l, MapGeo.Smooth(.1f, 0, Unrolled) * (1 - MapGeo.Smooth(.05f, .4f, (float)zoom.X))); if (sats.Count == 0 || Hollow(w)) return; var c = Disc; float R = DiscSize, flat = MapGeo.Ease(Unrolled), a = (surface ? 1 - MapGeo.Smooth(.05f, .5f, (float)zoom.X) : 1) * .34f; if (a <= 0) return; const int n = 120; Span<Vector2> at = stackalloc Vector2[n + 1]; Span<float> fades = stackalloc float[n + 1];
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
                l.Ribbon(at, fades, 4, White.Alpha(a * (1 - flat)), Line.Plain); Ticks(l, at, fades, White.Alpha(a * 1.5f * (1 - flat)));
            }
            if (flat > 0 && !surface)
            {
                float rad = s.At.X - c.X, half = .42f, gap = s.Region == GanymedeMoon ? s.Unit * 2.5f : s.Unit * 1.35f;
                for (int i = 0; i <= n; i++) { float t = -half + i * half * 2 / n; at[i] = c + new Vector2(MathF.Cos(t), MathF.Sin(t)) * rad; fades[i] = at[i].DistanceTo(s.At) > gap ? 1 - MathF.Abs(t) / half : 0; }
                l.Ribbon(at, fades, 4, White.Alpha(a * flat * 1.2f), Line.Plain); Ticks(l, at, fades, White.Alpha(a * 1.6f * flat));
            }
        }
    }

    /// <summary>A scale of degrees around the globe, as on the ring of an instrument. It turns with the globe, so one sees how far it has been turned.</summary>
    void Bezel(Layer l, float a)
    {
        if (a <= 0) return; float r = DiscSize * 1.035f; const int n = 120; Span<Vector2> ring = stackalloc Vector2[n + 1]; Span<float> seen = stackalloc float[n + 1]; for (int i = 0; i <= n; i++) { ring[i] = Disc + Vector2.FromAngle(i * MathF.Tau / n) * r; seen[i] = Beside(ring[i]); } l.Ribbon(ring, seen, 4, White.Alpha(.26f * a), Line.Plain);
        int most = (int)Math.Floor(turn.Lon * 36 / Math.PI); float rest = (float)(turn.Lon * 36 / Math.PI - most);
        for (int i = 0; i < 72; i++) { var d = Vector2.FromAngle((i + rest) * MathF.Tau / 72); int mark = ((i - most) % 72 + 72) % 72; bool big = mark % 6 == 0; var at = Disc + d * r; l.Stroke(at, at + d * (big ? 9 : 4), White.Alpha((big ? .62f : .34f) * a * Beside(at))); }
    }
    /// <summary>The ticks across an orbit, a longer one now and then.</summary>
    static void Ticks(Layer l, ReadOnlySpan<Vector2> at, ReadOnlySpan<float> seen, Color tint)
    {
        for (int i = 2; i < at.Length - 1; i += 2) { var d = (at[i + 1] - at[i - 1]).Normalized(); var n = new Vector2(-d.Y, d.X) * (i % 10 == 0 ? 5 : 2.4f); l.Stroke(at[i] - n, at[i] + n, tint.Alpha(seen[i])); }
    }

    Rect2 FlatBox { get { float per = Per, x = MathF.PI * per, high = per * (float)turn.Stretch, y = MapGeo.Rad(Projection.FlatEdge) * high; var mid = Disc + new Vector2(0, (float)turn.Lat * high); return new Rect2(mid - new Vector2(x, y), new Vector2(x, y) * 2).Grow(3); } }
    /// <summary>The frame of the flat map, with a scale of degrees along its sides like the edge of a chart.</summary>
    void Frame(Layer l, float a)
    {
        var box = FlatBox; float per = Per * MathF.PI / 180, high = per * (float)turn.Stretch, middle = Disc.Y + (float)turn.Lat * Per * (float)turn.Stretch;
        void Side(Vector2 from, Vector2 to) => l.Stroke(from, to, White.Alpha(.42f * a)); Side(box.Position, new(box.End.X, box.Position.Y)); Side(new(box.Position.X, box.End.Y), box.End); Side(box.Position, new(box.Position.X, box.End.Y)); Side(new(box.End.X, box.Position.Y), box.End);
        for (int i = -18; i <= 18; i++) { float x = box.GetCenter().X + i * 10 * per, len = i % 3 == 0 ? 9 : 4.5f; var tint = White.Alpha((i % 3 == 0 ? .75f : .42f) * a); if (Math.Abs(i) == 18) continue; l.Stroke(new(x, box.Position.Y), new(x, box.Position.Y + len), tint); l.Stroke(new(x, box.End.Y), new(x, box.End.Y - len), tint); }
        for (int i = -7; i <= 7; i++) { float y = middle - i * 10 * high, len = i % 3 == 0 ? 9 : 4.5f; if (y < box.Position.Y + 6 || y > box.End.Y - 6) continue; var tint = White.Alpha((i % 3 == 0 ? .75f : .42f) * a); l.Stroke(new(box.Position.X, y), new(box.Position.X + len, y), tint); l.Stroke(new(box.End.X, y), new(box.End.X - len, y), tint); }
    }

    /// <summary>Fills way and fade with a path between two provinces of this world. High is how far it rises above the ground, and bulge how far it bows to the side on the screen.</summary>
    float gapA, gapB;
    int Path(int from, int to, float high, float bulge, int n = 28)
    {
        var a = Lore.Regions[from]; var b = Lore.Regions[to]; var ma = MarkOf(from); var mb = MarkOf(to); bool nested = from is Dockyards or GanymedeMoon && to is Dockyards or GanymedeMoon; gapA = gapB = 26;
        if (!a.Satellite && !b.Satellite)
        {
            float far = MathF.Acos(Math.Clamp(Projection.Unit(MapGeo.Rad(a.Lat), Meridian(a)).Dot(Projection.Unit(MapGeo.Rad(b.Lat), Meridian(b))), -1, 1)); Vector2 sa = ma != null ? ma.At - ma.Spot : default, sb = mb != null ? mb.At - mb.Spot : default;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f); MapGeo.Along(MapGeo.Rad(a.Lat), Meridian(a), MapGeo.Rad(b.Lat), Meridian(b), t, turn.Bend, out var la, out var lo);
                Project(la, lo, high * far * 4 * t * (1 - t) + .004, out way[i], out fade[i]); way[i] += sa.Lerp(sb, t);
            }
        }
        else
        {
            // Lanes end at the ring around a moon or station. Ganymede sits inside its Dockyards, so its lanes end at its marker, below both.
            Vector2 End(RegionInfo r, Mark? m, ref float gap, out float vis)
            {
                if (m == null) { Project(MapGeo.Rad(r.Lat), Meridian(r), 0, out var p, out vis); return p; }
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
    /// <summary>Cuts the ends off a path, so that it stops exactly this far from where it began and from where it leads.</summary>
    static int Trim(Vector2[] w, float[] f, int n, float start, float end) { if (n < 2) return 0; Vector2 a = w[0], b = w[n - 1]; return Cut(w, f, n, p => p.DistanceTo(a) < start, p => p.DistanceTo(b) < end); }
    static int Cut(Vector2[] w, float[] f, int n, Func<Vector2, bool> near, Func<Vector2, bool> far)
    {
        int a = 0, b = n - 1; while (a < b && near(w[a])) a++; while (b > a && far(w[b])) b--; if (b - a < 1) return 0;
        // The cut lies between two points of the path. Finding it exactly keeps the end from jumping while the globe turns.
        if (a > 0) { w[a - 1] = Edge(w[a - 1], w[a], near); a--; } if (b < n - 1) { w[b + 1] = Edge(w[b + 1], w[b], far); b++; }
        for (int i = a; i <= b; i++) { w[i - a] = w[i]; f[i - a] = f[i]; } return b - a + 1;
        static Vector2 Edge(Vector2 inside, Vector2 outside, Func<Vector2, bool> hit) { for (int i = 0; i < 7; i++) { var mid = (inside + outside) / 2; if (hit(mid)) inside = mid; else outside = mid; } return outside; }
    }
    /// <summary>The same for a path between two provinces: it keeps off their triangles and their words, and off the ring around a moon.</summary>
    int Free(int n, int from, int to, float room)
    {
        if (n < 2) return 0; Vector2 a = way[0], b = way[n - 1]; var ma = MarkOf(from); var mb = MarkOf(to); float ga = gapA + room - 3, gb = gapB + room - 3; return Cut(way, fade, n, p => p.DistanceTo(a) < ga || On(ma, p, room), p => p.DistanceTo(b) < gb || On(mb, p, room));
    }
    static bool On(Mark? m, Vector2 p, float room) { if (m is not { Vis: > .1f }) return false; var (badge, words) = Boxes(m); return badge.Grow(room - 2).HasPoint(p) || words.Grow(room).HasPoint(p); }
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
                int k = Lane(a, b); bool hot = hover.From is { } from ? (hover.World, from) == (a, b) || (hover.World, from) == (b, a) : (hover.World ?? hinted) is { } on && (on == a || on == b); for (int i = 0; i < k; i++) fade[i] = Clearance(way[i], 7); if (k > 0) l.Ribbon(way.AsSpan(0, k), fade.AsSpan(0, k), 4, White.Alpha(hot ? .95f : .42f), Line.Dashed);
            }
            return;
        }
        if (built is not { } w) return;
        foreach (var m in marks) if (!m.Fixed && m.At.DistanceTo(m.Spot) > 24) l.Stroke(m.Spot, m.At, White.Alpha(.85f * m.Vis * (1 - m.Hid)));
        // The words of the Dockyards stand away from their ring, so a line leads there.
        if (MarkOf(Dockyards) is { Vis: > .1f } yard && sats.Find(s => s.Region == Dockyards) is { } ring && Boxes(yard).Words is var said && ring.At.X > said.End.X)
        {
            var end = ring.At + Vector2.FromAngle(MapGeo.Rad(218)) * (ring.Unit * ring.Extent * 1.05f); var bend = new Vector2(Math.Min(end.X - 14, said.End.X + 26), said.GetCenter().Y); if (bend.X > said.End.X) { l.Stroke(new(said.End.X - 2, bend.Y), bend, White.Alpha(.7f * yard.Vis)); l.Stroke(bend, end, White.Alpha(.7f * yard.Vis)); }
            else { float r = ring.Unit * ring.Extent * 1.05f, x = Math.Max(said.End.X - 14, ring.At.X - r * .96f), y = ring.At.Y - MathF.Sqrt(Math.Max(0, r * r - (x - ring.At.X) * (x - ring.At.X))); float under = yard.At.Y + (NameLine + 7) * Size01(yard); if (y > under + 8) l.Stroke(new(x, under), new(x, y), White.Alpha(.7f * yard.Vis)); }
        }
        for (int i = 0; i < count; i++) if (Lore.Regions[i].World == w) foreach (int j in Lore.Regions[i].Links)
        {
            if (j < i || j >= count || Lore.Regions[j].World != w || i == Dockyards && j == GanymedeMoon || Marched(i, j)) continue;
            // The roads out of the selected province tell what its legions could do there.
            int other = act != null ? -1 : Selected == i ? j : Selected == j ? i : -1; bool hot = other >= 0; float to = hot ? targets[other] : 0; var tint = to > 1.5f ? Danger : White;
            int n = Path(i, j, .02f, 0); n = Free(n, i, j, 3); for (int k = 0; k < n; k++) fade[k] *= (surface ? 1 : Shown(way[k])) * Open(way[k], i, j); if (n > 0) Ribbon(l, n, 6, tint.Alpha((to > 0 ? .95f : hot ? .7f : .46f) * Loud(-1)), Line.Dashed);
        }
        Mark? done = null; foreach (var c in chips) if (!c.Mark.Fixed && c.Mark != done)
        {
            done = c.Mark; var to = new Vector2(c.Mark.At.X < c.Box.Position.X ? c.Box.Position.X : c.Mark.At.X > c.Box.End.X ? c.Box.End.X : c.Mark.At.X, Math.Clamp(c.Mark.At.Y, c.Box.Position.Y, c.Box.End.Y)); var d = to - c.Mark.At; var (badge, words) = Boxes(c.Mark); float from = 0; while (from < 1 && (badge.HasPoint(c.Mark.At + d * from) || words.HasPoint(c.Mark.At + d * from))) from += .03f; if (from < 1) l.Stroke(c.Mark.At + d * from, to, White.Alpha(.6f * c.Mark.Vis * posted * (1 - c.Mark.Hid)));
        }
        // An order that follows a road takes its place, so that two lines never run beside each other.
        bool Marched(int a, int b) { foreach (var o in Orders) if (o.Kind == OrderKind.March && (o.From == a && o.Region == b || o.From == b && o.Region == a) && act == null) return true; return false; }
        // A road that passes another province goes out behind its words, or neither could be read.
        float Open(Vector2 p, int from, int to) { float seen = 1; foreach (var m in marks) if (m.Region != from && m.Region != to && m.Vis > .2f) { var (badge, words) = Boxes(m); if (words.Grow(5).HasPoint(p) || badge.HasPoint(p)) seen = Math.Min(seen, 1 - m.Vis * (1 - m.Hid)); } return seen; }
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

    readonly List<Tag> notes = []; readonly List<Rect2> flown = [];   // flown: the arrows drawn so far, so that later plates keep off them
    /// <summary>How much a box would hide or be hidden, in square pixels.</summary>
    float Crowd(Rect2 box)
    {
        float sum = (box.Area - box.Intersection(room).Area + Under(box)) * 3; foreach (var n in notes) sum += n.Box.Intersection(box).Area; foreach (var f in flown) sum += f.Intersection(box).Area; if (face == null) foreach (var n in names) sum += n.Box.Intersection(box).Area; else foreach (var t in taken) sum += t.Intersection(box).Area; return sum;
    }
    /// <summary>Puts the plate of an arrow where it hides the least, as close to the middle of its way as possible.</summary>
    void Mid(int n, string icon, string text, bool attack, string chance)
    {
        Tag best = default; float least = 1e9f, len = 0; for (int i = 1; i < n; i++) len += way[i].DistanceTo(way[i - 1]);
        for (int i = 0; i < 9; i++)
        {
            int k = Math.Clamp((int)((.5f + (i + 1) / 2 * (i % 2 == 0 ? .075f : -.075f)) * n), 0, n - 1); var d = (way[Math.Min(k + 1, n - 1)] - way[Math.Max(k - 1, 0)]).Normalized(); var side = new Vector2(-d.Y, d.X); var on = new Tag(way[k], icon, text, attack, fade[k], chance);
            // On a short arrow the plate would hide the arrow itself, so there it stands beside it. It never covers the head.
            for (int s = -1; s <= 1; s++) { var t = on with { At = on.At + side * (s * (Reach(on.Box, side) + 12)) }; float cost = Crowd(t.Box.Grow(3)) + i * 12 + (s == 0 ? Math.Max(0, 2 * Reach(on.Box, d) + 52 - len) * 40 + Math.Max(0, Reach(on.Box, d) + 26 - way[k].DistanceTo(way[n - 1])) * 150 : 150); if (cost < least) { least = cost; best = t; } }
        }
        notes.Add(best);
    }

    readonly Dictionary<int, string> chances = [];
    /// <summary>The odds of an attack, as the player's own staff sees them. All columns to one place fight together, so only the largest of them carries the number.</summary>
    string Chance(Order o)
    {
        if (View is not { } v || v.IsMine(o.Region) || Orders.Where(q => q.Kind is OrderKind.March or OrderKind.IronRain && q.Region == o.Region).MaxBy(q => q.Amount) != o) return "";
        if (!chances.TryGetValue(o.Region, out string? s)) chances[o.Region] = s = Balance.Forecast(v, new(OrderKind.March) { Region = o.Region }, Orders, Hud.Ahead(v, Orders).Me) is double x ? $"{x * 100:0}%" : "?"; return s;
    }

    void DrawArrows(Layer l)
    {
        notes.Clear(); flown.Clear(); sailing.Clear(); if (showcase || View == null || act != null) return;
        // The short arrows to places out of sight come last, because they can go anywhere.
        bool Shown(int region) => MarkOf(region) is { Vis: > .1f };
        foreach (var o in Orders.OrderBy(o => Shown(o.From) && Shown(o.Region) ? 0 : 1))
        {
            if (o.Kind is not (OrderKind.March or OrderKind.IronRain) || o.From < 0 || o.Region < 0 || o.From >= View.Regions.Count || o.Region >= View.Regions.Count) continue;
            bool attack = !View.IsMine(o.Region), rain = o.Kind == OrderKind.IronRain; World wa = Lore.Regions[o.From].World, wb = Lore.Regions[o.Region].World; var tint = new Color(attack ? .25f : 0, 0, 0, 1); string icon = rain ? "rain" : attack ? "attack" : "march", chance = Chance(o);
            if (face == null)
            {
                if (wa == wb) continue; int k = Lane(wa, wb); if (k == 0) continue; l.Ribbon(way.AsSpan(0, k), fade.AsSpan(0, k), 14, tint, Line.Arrow); Sail(way.AsSpan(0, k), o.Amount, false); Mid(k, icon, Number(o.Amount), attack, chance); continue;
            }
            if (rain && wb == face) { Rain(l, o); continue; }
            bool seen = Shown(o.From), there = Shown(o.Region), near = wa == face && wb == face;
            if (near && seen && there)
            {
                int n = Arc(o.From, o.Region); if (n == 0) continue; Ribbon(l, n, 14, tint, Line.Arrow); Mid(n, icon, Number(o.Amount), attack, chance); for (int i = 0; i < n; i += 2) flown.Add(new Rect2(way[i], default).Grow(9));
            }
            else if (wa == face || wb == face)
            {
                // The other end is on another world or behind this one, so the arrow is short and its plate names that province.
                bool leaving = near ? seen : wa == face; var m = MarkOf(leaving ? o.From : o.Region); if (m == null) continue; var at = m.At; float gap = 30;
                foreach (var s in sats) if (s.Region == m.Region) { at = m.Spot; gap = s.Unit * s.Extent * (s.Works != null ? 1.03f : 1.22f) + 5; }
                string where = Number(o.Amount) + (leaving ? " to " : " from ") + Lore.InText(leaving ? o.Region : o.From); var outer = Outside(at, gap, new(default, icon, where, attack, m.Vis, chance), near ? Toward(m, leaving ? o.Region : o.From) : at - Disc, near ? 1200 : 260); Vector2 a = leaving ? at : outer, b = leaving ? outer : at, d = b - a; var side = new Vector2(d.Y, -d.X) * .08f; if (side.Y > 0) side = -side;
                for (int i = 0; i < 24; i++) { float t = i / 23f; way[i] = a.Lerp(b, t) + side * (4 * t * (1 - t)); fade[i] = m.Vis; }
                float end = Reach(new Tag(outer, icon, where, attack, 1, chance).Box, d.Normalized()) + 2; int n = Trim(way, fade, 24, leaving ? gap : end, leaving ? end : gap); if (n > 0) l.Ribbon(way.AsSpan(0, n), fade.AsSpan(0, n), 14, tint, Line.Arrow); if (n > 1 && leaving && !near) Sail(way.AsSpan(0, n), o.Amount, rain: false);
                notes.Add(new(outer, icon, where, attack, m.Vis, chance));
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
        int Lay(int i) { int n = Path(from, to, .15f, bulges[i]); Curve(n); return Free(n, from, to, 5); }
    }
    /// <summary>The icon of an order that is carried out inside a province, or null for all others.</summary>
    static string? PlanIcon(Order o) => o.Kind switch
    {
        OrderKind.Build => o.Works switch { Works.Forts => "fort", Works.Mines => "mine", _ => "market" }, OrderKind.PressClaim => "claim",
        OrderKind.Recruit => o.Key == "obsidians" ? "warband" : "recruit", OrderKind.Informants => "informants", OrderKind.Crackdown => "crackdown", OrderKind.Relief => "relief", OrderKind.Court => "court", OrderKind.Parley => "parley", _ => null,
    };
    IEnumerable<Order> Plans(int region) => showcase || View == null ? [] : Orders.Where(o => PlanIcon(o) != null && (o.Kind == OrderKind.PressClaim ? View.Throne : o.Region) == region);
    /// <summary>How far it is from the middle of a box to its edge in a direction.</summary>
    static float Reach(Rect2 box, Vector2 d) => Math.Min(box.Size.X / 2 / Math.Max(Math.Abs(d.X), .001f), box.Size.Y / 2 / Math.Max(Math.Abs(d.Y), .001f));
    /// <summary>The direction on the screen in which the way to a province behind the planet begins.</summary>
    Vector2 Toward(Mark from, int to)
    {
        var a = Lore.Regions[from.Region]; var b = Lore.Regions[to]; double la = MapGeo.Rad(b.Lat), lo = Meridian(b); if (!a.Satellite && !b.Satellite) MapGeo.Along(MapGeo.Rad(a.Lat), Meridian(a), la, lo, .15f, turn.Bend, out la, out lo);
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
        if (!info.Satellite) { turn.Place(MapGeo.Rad(info.Lat), Meridian(info), 0, out _, out var up); squash = Math.Max(up.Z, .3f); var lean = new Vector2(up.X, -up.Y); lean = lean.Length() < .05f ? Vector2.Down : lean.Normalized(); ay = lean * 86 * squash; ax = new Vector2(-lean.Y, lean.X) * 86; }
        l.Quad(hit, ax, ay, new Color(.75f, 0, 0, m.Vis)); Sail([hit + new Vector2(-74, -292)], o.Amount, true);
        for (int s = 0; s < 5; s++)
        {
            float k = s - 2; var end = hit + new Vector2(k * 15, MathF.Abs(k) * -5 + 2); var start = end + new Vector2(-74 + k * 12, -285 + MathF.Abs(k) * 26); const int n = 18;
            for (int i = 0; i < n; i++) { float t = i / (n - 1f); way[i] = start.Lerp(end, t) + new Vector2(34 * t * (1 - t), 0); fade[i] = m.Vis * (s == 2 ? 1 : .72f); }
            l.Ribbon(way.AsSpan(0, n), fade.AsSpan(0, n), 14, new Color(.5f, 0, 0, 1), Line.Arrow);
        }
        // Its number stands beside the streaks, or beside the marker when there is no room above it.
        Tag best = default; float least = 1e9f; foreach (var off in stackalloc Vector2[] { new(-50, -150), new(-44, -100), new(82, -70), new(-96, -58), new(102, -4), new(-102, -4), new(128, -44), new(-140, -30), new(0, 104), new(-150, 40), new(150, 40) }) { var t = new Tag(hit + off, "rain", Number(o.Amount), true, m.Vis, Chance(o)); float cost = Crowd(t.Box); if (cost < least) { least = cost; best = t; } }
        notes.Add(best);
    }
}
