using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The mark of a province, as on the map of the Institute: a triangle on its point in the color of the House with its charge, a wall with one tower for every fort,
/// the name below it and the legions below the name. Everything here is drawn into the layer "tokens" of MapOverlay.cs.
/// </summary>
public partial class MapStage
{
    /// <summary>The mark of one province. Spot is where the province is, and At, the middle of the triangle, is where the mark ended up after making room for its neighbors. Half, Top and Low tell how far it reaches, Side how wide it is above the name: more than its triangle with the wings of the seat or a row of plans, and Hid how far it falls back because the HC covers it.</summary>
    sealed class Mark { public int Region; public Vector2 Spot, At; public float Vis, Half, Top, Low, Side, Hid; public bool Fixed; }

    // Distances from the middle of the triangle, in pixels. The triangle reaches half its radius up and all of it down.
    const float Radius = 29, NameLine = 46.5f, TroopLine = 64, StateLine = 69, RingSize = 47; const int NameSize = 16;
    static readonly Color Night = new("050608"), Graphite = new("121317"), Crown = new("ffd873"), Danger = new("ff4f3e"), White = Ui.Text;
    /// <summary>Marks near the edge of the globe are smaller, and so are all of them on the flat map, where many provinces are close together.</summary>
    static float Size01(Mark m) => (.72f + .28f * m.Vis) * snug;
    static float snug = 1;
    Mark? MarkOf(int region) { foreach (var m in marks) if (m.Region == region) return m; return null; }

    /// <summary>What a province tells about its people, in one line below the legions: a strike, or how strong the Rising is. The bar shows up long before it is dangerous, and the percent from the point where a crackdown would work. Under the pointer both are always there.</summary>
    bool OnStrike(RegionView? v) => v != null && View != null && v.StrikeEnds >= View.Turn && v.Owner != Region.Rebels;
    static bool Restless(RegionView? v) => v?.Rising is >= 1 && v.Owner != Region.Rebels;

    /// <summary>Works out how much room the mark of a province needs.</summary>
    void Measure(Mark m, RegionInfo info, RegionView? v)
    {
        bool seat = View != null && m.Region == View.Throne; m.Half = Math.Max(Width(Ui.Title, info.Name, NameSize) / 2 + 9, Math.Max(seat ? 62 : 35, State(v, false).Wide / 2 + 3));
        float plans = PlanWide(m.Region); m.Side = Math.Max(seat ? 62 : 30, plans / 2); m.Top = 19 + (v?.Forts > 0 ? 12 : 0) + (plans > 0 ? 28 : 0); m.Low = OnStrike(v) || Restless(v) ? StateLine + 15 : TroopLine + 4;
    }
    /// <summary>The triangle with its wall, and the words below it: the two boxes that nothing else shall cover.</summary>
    static (Rect2 Badge, Rect2 Words) Boxes(Mark m) { float s = Size01(m); return (new(m.At - new Vector2(m.Side, m.Top) * s, new Vector2(m.Side * 2, m.Top + 31) * s), new(m.At + new Vector2(-m.Half, 32) * s, new Vector2(m.Half * 2, m.Low - 32) * s)); }

    static readonly Dictionary<(Font, string, int), float> widths = [];
    static float Width(Font f, string s, int size) => widths.TryGetValue((f, s, size), out var w) ? w : widths[(f, s, size)] = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;
    static readonly string[] digits = Enumerable.Range(0, 200).Select(i => i.ToString()).ToArray(), percents = Enumerable.Range(0, 101).Select(i => i + "%").ToArray();
    static string Number(int n) => n >= 0 && n < digits.Length ? digits[n] : n.ToString();
    static string Percent(double x) => percents[Math.Clamp((int)Math.Floor(x), 0, 100)];
    /// <summary>Writes centred words with a soft shadow, for names that stand on the bare sky.</summary>
    static void Words(Layer l, Font f, Vector2 middle, string s, int size, Color c, float dark = 1, float scale = 1) => l.Write(f, new(middle.X - Width(f, s, size) / 2 * scale, middle.Y), s, size, c, scale, dark);

    void DrawTokens(Layer l)
    {
        zones.Clear(); if (showcase) return; int count = View?.Regions.Count ?? 0;
        // The far ones first, so that the near ones cover them.
        marks.Sort((a, b) => Rank(a) - Rank(b) is var top && top != 0 ? top : a.Vis != b.Vis ? a.Vis.CompareTo(b.Vis) : a.Region.CompareTo(b.Region)); int Rank(Mark m) => m.Region == Selected ? 2 : m.Region == hover.Region ? 1 : 0;
        if (posted > .01f) foreach (var c in chips) { var what = new Hot(-1, c.To); Signpost(l, c.Box, toWorld[(int)c.To], hover == what, c.Mark.Vis * posted * (1 - c.Mark.Hid)); zones.Add((c.Box.Grow(3), what)); }
        DrawHavens(l); foreach (var m in marks) Token(l, m, View != null && m.Region < count ? View.Regions[m.Region] : null);
        foreach (var n in notes) Note(l, n);
    }
    /// <summary>A plate that leads to another world.</summary>
    static void Signpost(Layer l, Rect2 at, string text, bool hot, float a)
    {
        at.Position = Still(at.Position); l.Plate(at, hot ? Ui.Silver : Graphite.Alpha(.9f), hot ? Colors.Transparent : White.Alpha(.38f), a); var ink = hot ? Ui.Onyx : White; float mid = at.GetCenter().Y, x = at.End.X - 15;
        l.Write(Ui.CondSemi, new(at.Position.X + 10, mid + 5.5f), text, 16, ink.Alpha(a)); l.Fill([new(x, mid - 4.5f), new(x + 7, mid), new(x, mid + 4.5f)], ink.Alpha((hot ? 1 : .8f) * a));
    }

    /// <summary>The charge of a House in its triangle, which has the radius r.</summary>
    static void Charge(Layer l, HouseId h, Vector2 mid, float r, float a = 1) { var (wide, drop) = Shield.Fit(h); float side = r * 1.732f; l.Stamp(MapSheet.Crest(h), mid + new Vector2(0, side * drop - r / 2), side * wide / 2, Ui.Charge(h).Alpha(a)); }

    void Token(Layer l, Mark m, RegionView? v)
    {
        var info = Lore.Regions[m.Region]; bool hot = hover.Region == m.Region, sel = Selected == m.Region && act == null, seat = View != null && m.Region == View.Throne; int owner = OwnerOf(m.Region), forts = v?.Forts ?? 0; float a = MapGeo.Smooth(.06f, sel || hot ? .16f : .42f, m.Vis) * Loud(m.Region) * (1 - m.Hid), s = Size01(m); if (a < .01f) return;   // at the edge of the globe marks fade, but whoever has chosen or found one wants to read it
        var c = OwnerColor(owner); var at = Still(m.At); Vector2 P(float x, float y) => at + new Vector2(x, y) * s; Rect2 R(float x, float y, float w, float h) => new(P(x, y), new Vector2(w, h) * s);
        // A mark that had to step aside keeps a fine line to its land.
        if (m.At.DistanceTo(m.Spot) > 24 && !m.Fixed) { l.Stamp("disc", m.Spot, 4.6f, Night.Alpha(.7f * a)); l.Stamp("disc", m.Spot, 3.2f, White.Alpha(a)); }
        l.Stamp("shade", P(0, 1), Radius * 2 * s, Night.Alpha(.85f * a)); l.Stamp("glow", P(0, 52), 40 * s, Night.Alpha(.45f * a));
        if (sel) Dial(l, P(0, 1), RingSize * s, a, seat); if (seat) Wings(l, P, s, a); if (forts > 0) Wall(l, R, s, forts, a);
        var edge = OnStrike(v) ? Danger : White;
        if (owner == Region.Rebels) Burst(l, P(0, 1), s, a, hot);
        else
        {
            var mid = P(0, 0); float r = Radius * s; bool minor = owner == Region.Minor; l.Tri(mid, r, Night.Alpha(.92f * a), 3.1f * s); l.Tri(mid, r, edge.Alpha((minor && !hot ? .62f : 1) * a), (hot ? 1.9f : 1.25f) * s); l.Tri(mid, r, (minor ? new Color("24262b") : c).Alpha(a));
            if (minor) l.Stamp(Ui.Holder(m.Region), P(0, -2.2f), 12.4f * s, White.Alpha(.85f * a)); else Charge(l, HouseOf(owner), mid, r, a);
        }
        float roof = forts > 0 ? 32 : 20; if (targets[m.Region] > 0 && !sel && act == null) Corners(l, at, s, targets[m.Region] > 1.5f ? Danger : White, a, owner == Region.Rebels);
        Planned(l, m.Region, P, R, s, sel ? RingSize + 9 : roof + 5, a);

        float half = Width(Ui.Title, info.Name, NameSize) / 2; var plate = R(-half - 9, NameLine - 15, half * 2 + 18, 19);
        if (sel) { l.Box(plate, Night.Alpha(.5f * a), 2.5f); l.Box(plate, Ui.Silver.Alpha(a)); } else if (hot) l.Plate(plate, Graphite, White, a);
        l.Write(Ui.Title, P(-half, NameLine), info.Name, NameSize, (sel ? Ui.Onyx : View != null && owner == View.Seat || hot ? Colors.White : White.Darkened(.06f)).Alpha(a), s, sel || hot ? 0 : 1);
        // Nobody counts legions while the battle for them is still being shown.
        if (v != null && !was.ContainsKey(m.Region))
        {
            string n = v.Troops is { } t ? Number(t) : "?", word = brief ? "" : v.Troops == 1 ? " legion" : " legions"; float w1 = Width(Ui.CondBold, n, 19), w2 = Width(Ui.CondSemi, word, 15), x = -(w1 + w2) / 2; var ink = v.Troops == null ? White.Darkened(.25f) : Colors.White;
            l.Write(Ui.CondBold, P(x, TroopLine), n, 19, ink.Alpha(a), s, 1); l.Write(Ui.CondSemi, P(x + w1, TroopLine), word, 15, White.Alpha(.92f * a), s, 1);
        }
        People(l, v, R, P, s, hot || sel, a);
        if (a > .35f) { zones.Add((new Rect2(P(-34, -20), new Vector2(68, 52) * s), new(m.Region, null))); zones.Add((R(-Math.Max(half + 9, 34), NameLine - 15, Math.Max(half + 9, 34) * 2, m.Low - NameLine + 15), new(m.Region, null))); }
    }
    const float Bar = 44;
    /// <summary>How wide the line below the legions gets: its plate, its percent, and all of it. It can be much wider than the name, and the neighbors have to know.</summary>
    (float Plate, float Tail, float Wide, string Percent) State(RegionView? v, bool close)
    {
        bool strike = OnStrike(v), rising = Restless(v) && (close || v!.Rising >= Balance.CrackdownFrom / 2); double rise = v?.Rising ?? 0; string p = rising && (close || rise >= Balance.CrackdownFrom) ? Percent(rise) : "";
        float w1 = strike ? Width(Ui.CondBold, "Strike", 15) + 12 : 0, w3 = p == "" ? 0 : Width(Ui.CondBold, p, 15) + (rise >= Balance.UprisingFrom ? 14 : 6); return (w1, w3, w1 + (strike && rising ? 7 : 0) + (rising ? Bar : 0) + w3, p);
    }
    /// <summary>The line below the legions: a red plate for a strike, a thin red bar for the Rising.</summary>
    void People(Layer l, RegionView? v, Func<float, float, float, float, Rect2> R, Func<float, float, Vector2> P, float s, bool close, float a)
    {
        var (w1, w3, wide, p) = State(v, close); if (wide == 0) return; bool strike = w1 > 0, rising = wide > w1; double rise = v!.Rising ?? 0; bool hot = rise >= Balance.UprisingFrom; float gap = strike && rising ? 7 : 0, x = -wide / 2, y = StateLine;
        if (strike) { l.Box(R(x, y, w1, 16), Night.Alpha(.6f * a), 1.6f); l.Box(R(x, y, w1, 16), Danger.Alpha(a)); l.Write(Ui.CondBold, P(x + 6, y + 13), "Strike", 15, Ui.Onyx.Alpha(a), s); x += w1 + gap; }
        if (!rising) return; var red = Ui.RebelRed.Lightened(.12f); float full = Bar * (float)Math.Clamp(rise / 100, .03, 1); l.Box(R(x, y + 6, Bar, 4), Night.Alpha(.85f * a), 1.6f); l.Box(R(x, y + 6, Bar, 4), White.Alpha(.2f * a)); l.Box(R(x, y + 6, full, 4), red.Alpha(a)); l.Box(R(x + full - .8f, y + 4, 1.6f, 8), Colors.White.Alpha(a)); x += Bar;   // the white tick shows the end of the red to every eye
        if (p == "") return; if (hot) { l.Box(R(x + 3, y, w3 - 3, 16), Night.Alpha(.6f * a), 1.6f); l.Box(R(x + 3, y, w3 - 3, 16), red.Darkened(.12f).Alpha(a)); }
        l.Write(Ui.CondBold, P(x + (hot ? 8.5f : 6), y + 13), p, 15, (hot ? Colors.White : Ui.RebelRed.Lightened(.74f)).Alpha(a), s, hot ? 0 : 1);   // light enough for the pink land of Mars
    }

    /// <summary>The wall behind the triangle, with a tower for every fort.</summary>
    static void Wall(Layer l, Func<float, float, float, float, Rect2> R, float s, int forts, float a)
    {
        foreach (var (tint, grow) in new[] { (Night.Alpha(.92f * a), 1.9f), (White.Alpha(a), 0f) })
        {
            l.Box(R(-21.5f, -20, 43, 7), tint, grow * s); const float wide = 11.5f, tooth = 4;
            for (int i = 0; i < forts; i++) { float x = (i - (forts - 1) / 2f) * 15.75f - wide / 2; l.Box(R(x, -25.5f, wide, 11), tint, grow * s); l.Box(R(x, -30, tooth, 6), tint, grow * s); l.Box(R(x + wide - tooth, -30, tooth, 6), tint, grow * s); }
        }
    }
    /// <summary>The stepped bars that the Society puts beside its pyramid, for the seat that everybody wants.</summary>
    static void Wings(Layer l, Func<float, float, Vector2> P, float s, float a)
    {
        foreach (var (tint, wide) in new[] { (Night.Alpha(.88f * a), 5.6f), (White.Alpha(a), 2.3f) })
            for (int i = 0; i < 3; i++) { float y = -12.5f + i * 7, from = (Radius + 3 - y) * .577f + 5, to = 61 - i * 10; for (int side = -1; side <= 1; side += 2) { float out1 = wide > 3 ? 1.6f : 0; l.Bar(P(side * (from - out1), y), P(side * (to + out1), y), wide * s, tint); } }
    }
    /// <summary>Land of the Rising wears no triangle: a helm among spikes, red as an alarm.</summary>
    static void Burst(Layer l, Vector2 mid, float s, float a, bool hot)
    {
        Span<Vector2> spike = stackalloc Vector2[3];
        foreach (var (tint, grow) in new[] { (Night.Alpha(.92f * a), 3.2f), (White.Alpha(a), hot ? 1.9f : 1.25f), (Ui.RebelRed.Alpha(a), 0f) })
        {
            for (int i = 0; i < 12; i++) { var d = Vector2.FromAngle(i * MathF.Tau / 12 + MathF.PI / 12); var n = new Vector2(-d.Y, d.X) * 4.8f * s; spike[0] = mid + d * 16 * s - n; spike[1] = mid + d * 27 * s; spike[2] = mid + d * 16 * s + n; l.Fill(spike, tint, grow * s); }
            l.Stamp("disc", mid, (18.8f + grow) * s, tint);
        }
        l.Stamp("rising", mid, 15.6f * s, Colors.White.Alpha(a));
    }
    /// <summary>Two corners around the triangle, as if a gun sight were closing on it: white where the chosen legions may go, red where they would have to fight. The round mark of the Rising has two arcs instead.</summary>
    static void Corners(Layer l, Vector2 mid, float s, Color tint, float a, bool round)
    {
        float r = (Radius + 16) * s; foreach (var (ink, wide) in new[] { (Night.Alpha(.7f * a), 4.2f), (tint.Alpha(a), 1.9f) }) for (int side = -1; side <= 1; side += 2)
        {
            if (round) { float to = side < 0 ? MathF.PI : 0; l.Arc(mid + new Vector2(0, s), 33 * s, wide * s, ink, to - .62f, to + .62f); continue; }
            var at = mid + new Vector2(side * r * .866f, -r / 2); l.Bar(at + new Vector2(side * .5f * wide * s, 0), at - new Vector2(side * 10 * s, 0), wide * s, ink); l.Bar(at, at + new Vector2(-side * .5f, .866f) * 24 * s, wide * s, ink);
        }
    }
    /// <summary>The ring of an instrument above the name of the chosen province: a scale of degrees, broken at the quarters. The name on its silver plate closes it. The seat puts its wings through the gaps, as on the sign of the Society.</summary>
    static void Dial(Layer l, Vector2 mid, float r, float a, bool seat)
    {
        const float deg = MathF.PI / 180; float low = 38, east = seat ? -23 : -5, west = seat ? 5 : 5; Span<(float From, float To)> parts = stackalloc (float, float)[4] { (180 - low, 180 - west), (180 - east, 265), (275, 360 + east), (360 + west, 360 + low) };
        foreach (var (from, to) in parts) l.Arc(mid, r, 4.4f, Night.Alpha(.55f * a), from * deg, to * deg); foreach (var (from, to) in parts) l.Arc(mid, r, 1.6f, Colors.White.Alpha(a), from * deg, to * deg);
        for (int i = 145; i <= 395; i += 5)
        {
            bool free = false; foreach (var (from, to) in parts) free |= i >= from && i <= to; if (!free) continue; var d = Vector2.FromAngle(i * deg); bool big = i % 15 == 0; l.Bar(mid + d * (r + 1), mid + d * (r + (big ? 6 : 3.5f)), big ? 1.3f : 1, Colors.White.Alpha((big ? .95f : .6f) * a));
        }
        for (int i = seat ? 1 : 0; i < (seat ? 2 : 3); i++) { var d = Vector2.FromAngle((i + 2) * MathF.PI / 2); l.Bar(mid + d * (r - 5), mid + d * (r + 8), 3.6f, Night.Alpha(.5f * a)); l.Bar(mid + d * (r - 5), mid + d * (r + 8), 1.6f, Colors.White.Alpha(a)); }
    }
    /// <summary>What the player has ordered here, on small silver plates above the mark, like the list of orders. New legions show their number.</summary>
    void Planned(Layer l, int region, Func<float, float, Vector2> P, Func<float, float, float, float, Rect2> R, float s, float roof, float a)
    {
        const float high = 22; float total = PlanWide(region); if (total == 0) return; float x = -total / 2;
        foreach (var o in Plans(region))
        {
            string n = Extra(o); float w = PlanWide(o); l.Plate(R(x, -roof - high, w, high), Ui.Silver, Colors.Transparent, a); l.Stamp(PlanIcon(o)!, P(x + 11.5f, -roof - high / 2), 7.8f * s, Ui.Onyx.Alpha(a)); if (n != "") l.Write(Ui.CondBold, P(x + 22, -roof - 5.5f), n, 16, Ui.Onyx.Alpha(a), s); x += w + 3;
        }
    }
    static string Extra(Order o) => o.Kind == OrderKind.Recruit ? "+" + Number(o.Amount) : ""; static float PlanWide(Order o) => Extra(o) is var n && n == "" ? 23 : 29 + Width(Ui.CondBold, n, 16);
    float PlanWide(int region) { float all = 0; foreach (var o in Plans(region)) all += PlanWide(o) + 3; return Math.Max(0, all - 3); }
    HouseId HouseOf(int owner) => owner == View!.Seat ? View.Me.Id : View.Rival(owner)!.Id;

    /// <summary>A point on whole pixels while the picture stands still, so that lines and words are sharp. While it moves, nothing may jump from pixel to pixel.</summary>
    static Vector2 Still(Vector2 at) => resting ? (at / Layer.Pixel).Round() * Layer.Pixel : at;
    static bool resting; bool brief;

    // ------------------------------------------------------------ plates on arrows

    /// <summary>A small plate on an arrow: how many legions march, or where they come from, and what chance they have.</summary>
    readonly record struct Tag(Vector2 At, string Icon, string Text, bool Attack, float Vis, string Chance = "")
    {
        public Rect2 Box { get { float w = Width(Ui.CondBold, Text, 17) + 35 + (Chance == "" ? 0 : 15 + Width(Ui.CondBold, Chance, 17)); return new(At.X - w / 2, At.Y - 12, w, 24); } }
    }
    static void Note(Layer l, Tag n)
    {
        if (n.Vis < .1f) return; var box = n.Box; box.Position = Still(box.Position); float y = box.GetCenter().Y, x = box.Position.X; var ink = Ui.Onyx; l.Plate(box, Ui.Silver, Colors.Transparent, n.Vis);
        if (n.Attack) l.Box(new(x, box.Position.Y, 3, box.Size.Y), Danger.Darkened(.15f).Alpha(n.Vis)); l.Stamp(n.Icon, new(x + 16, y), 8, ink.Alpha(n.Vis)); l.Write(Ui.CondBold, new(x + 27, y + 6), n.Text, 17, ink.Alpha(n.Vis)); if (n.Chance == "") return;
        x += 27 + Width(Ui.CondBold, n.Text, 17) + 7; l.Box(new(x, box.Position.Y + 5, 1, box.Size.Y - 10), Ui.Onyx.Alpha(.4f * n.Vis)); l.Write(Ui.CondBold, new(x + 8, y + 6), n.Chance, 17, ink.Alpha(n.Vis));
    }
}
