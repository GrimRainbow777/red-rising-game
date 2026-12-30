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
    /// <summary>The mark of one province. Spot is where the province is, and At, the middle of the triangle, is where the mark ended up after making room for its neighbors. Half, Top and Low tell how far it reaches.</summary>
    sealed class Mark { public int Region; public Vector2 Spot, At; public float Vis, Half, Top, Low; public bool Fixed; }

    // Distances from the middle of the triangle, in pixels. The triangle reaches half its radius up and all of it down.
    const float Radius = 26, NameLine = 43.5f, TroopLine = 61, StateLine = 66; const int NameSize = 16;
    static readonly Color Night = new("050608"), Graphite = new("121317"), Crown = new("ffd873"), Danger = new("ff4f3e"), White = Ui.Text;
    static float Size01(Mark m) => .72f + .28f * m.Vis;
    Mark? MarkOf(int region) { foreach (var m in marks) if (m.Region == region) return m; return null; }

    /// <summary>What a province tells about its people, in one line below the legions: a strike, or how strong the Rising is. The percent stands there from the point where a crackdown would work.</summary>
    bool OnStrike(RegionView? v) => v != null && View != null && v.StrikeEnds >= View.Turn && v.Owner != Region.Rebels;
    static bool Restless(RegionView? v) => v?.Rising is >= 1 && v.Owner != Region.Rebels;

    /// <summary>Works out how much room the mark of a province needs.</summary>
    void Measure(Mark m, RegionInfo info, RegionView? v)
    {
        bool seat = View != null && m.Region == View.Throne; m.Half = Math.Max(Width(Ui.Title, info.Name, NameSize) / 2 + 9, seat ? 58 : 32);
        m.Top = 18 + (v?.Forts > 0 ? 11 : 0) + (View != null && Plans(m.Region).Any() ? 28 : 0); m.Low = OnStrike(v) || Restless(v) ? StateLine + 15 : TroopLine + 4;
    }
    /// <summary>The triangle with its wall, and the words below it: the two boxes that nothing else shall cover.</summary>
    static (Rect2 Badge, Rect2 Words) Boxes(Mark m) { float s = Size01(m); return (new(m.At - new Vector2(28, m.Top) * s, new Vector2(56, m.Top + 28) * s), new(m.At + new Vector2(-m.Half, 29) * s, new Vector2(m.Half * 2, m.Low - 29) * s)); }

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
        foreach (var c in chips) { var what = new Hot(-1, c.To); Signpost(l, c.Box, toWorld[(int)c.To], hover == what, c.Mark.Vis * Loud(-1)); zones.Add((c.Box.Grow(3), what)); }
        DrawHavens(l); foreach (var m in marks) Token(l, m, View != null && m.Region < count ? View.Regions[m.Region] : null);
        foreach (var n in notes) Note(l, n);
    }
    /// <summary>A plate that leads to another world.</summary>
    static void Signpost(Layer l, Rect2 at, string text, bool hot, float a)
    {
        at.Position = Still(at.Position); l.Plate(at, hot ? Ui.Silver : Graphite.Alpha(.9f), hot ? Colors.Transparent : White.Alpha(.38f), a); var ink = hot ? Ui.Onyx : White; float mid = at.GetCenter().Y, x = at.End.X - 15;
        l.Write(Ui.CondSemi, new(at.Position.X + 10, mid + 5.5f), text, 16, ink.Alpha(a)); l.Fill([new(x, mid - 4.5f), new(x + 7, mid), new(x, mid + 4.5f)], ink.Alpha((hot ? 1 : .8f) * a));
    }

    void Token(Layer l, Mark m, RegionView? v)
    {
        var info = Lore.Regions[m.Region]; bool hot = hover.Region == m.Region, sel = Selected == m.Region && act == null, seat = View != null && m.Region == View.Throne; int owner = OwnerOf(m.Region), forts = v?.Forts ?? 0; float a = m.Vis * Loud(m.Region), s = Size01(m); if (a < .01f) return;
        var c = OwnerColor(owner); var at = Still(m.At); Vector2 P(float x, float y) => at + new Vector2(x, y) * s; Rect2 R(float x, float y, float w, float h) => new(P(x, y), new Vector2(w, h) * s);
        // A mark that had to step aside keeps a fine line to its land.
        if (m.At.DistanceTo(m.Spot) > 24 && !m.Fixed) { l.Stamp("disc", m.Spot, 4.6f, Night.Alpha(.7f * a)); l.Stamp("disc", m.Spot, 3.2f, White.Alpha(a)); }
        l.Stamp("shade", P(0, 1), Radius * 2 * s, Night.Alpha(.85f * a)); l.Stamp("glow", P(0, 49), 40 * s, Night.Alpha(.45f * a));
        if (seat) Wings(l, P, s, a); if (forts > 0) Wall(l, R, s, forts, a);
        var edge = OnStrike(v) ? Danger : White;
        if (owner == Region.Rebels) Burst(l, P(0, 1), s, a, hot);
        else
        {
            var mid = P(0, 0); float r = Radius * s; bool minor = owner == Region.Minor; l.Tri(mid, r, Night.Alpha(.92f * a), 3.1f * s); l.Tri(mid, r, edge.Alpha((minor && !hot ? .62f : 1) * a), (hot ? 1.9f : 1.25f) * s); l.Tri(mid, r, (minor ? new Color("24262b") : c).Alpha(a));
            if (minor) l.Stamp("minor", P(0, -1.5f), 9.5f * s, White.Alpha(.62f * a)); else l.Stamp(MapSheet.Crest(HouseOf(owner)), P(0, -1.4f), 13.6f * s, Ui.Charge(HouseOf(owner)).Alpha(a));
        }
        float roof = forts > 0 ? 29 : 18; if (targets[m.Region] > 0 && !sel && act == null) Corners(l, at, s, targets[m.Region] > 1.5f ? Danger : White, a);
        if (sel) Sight(l, R, s, seat ? 60 : 36, roof + 7, a);
        Planned(l, m.Region, P, R, s, roof + (sel ? 12 : 5), a);

        float half = Width(Ui.Title, info.Name, NameSize) / 2; var plate = R(-half - 9, NameLine - 15, half * 2 + 18, 19);
        if (sel) { l.Box(plate, Night.Alpha(.5f * a), 2.5f); l.Box(plate, Ui.Silver.Alpha(a)); } else if (hot) l.Plate(plate, Graphite, White, a);
        l.Write(Ui.Title, P(-half, NameLine), info.Name, NameSize, (sel ? Ui.Onyx : View != null && owner == View.Seat || hot ? Colors.White : White.Darkened(.06f)).Alpha(a), s, sel || hot ? 0 : 1);
        // Nobody counts legions while the battle for them is still being shown.
        if (v != null && !was.ContainsKey(m.Region))
        {
            string n = v.Troops is { } t ? Number(t) : "?", word = brief || v.Troops == null ? "" : v.Troops == 1 ? " legion" : " legions"; float w1 = Width(Ui.CondBold, n, 19), w2 = Width(Ui.CondSemi, word, 15), x = -(w1 + w2) / 2; var ink = v.Troops == null ? White.Darkened(.25f) : Colors.White;
            l.Write(Ui.CondBold, P(x, TroopLine), n, 19, ink.Alpha(a), s, 1); l.Write(Ui.CondSemi, P(x + w1, TroopLine), word, 15, White.Alpha(.92f * a), s, 1);
        }
        People(l, v, R, P, s, hot || sel, a);
        if (a > .35f) { zones.Add((new Rect2(P(-31, -17), new Vector2(62, 46) * s), new(m.Region, null))); zones.Add((R(-Math.Max(half + 9, 34), NameLine - 15, Math.Max(half + 9, 34) * 2, m.Low - NameLine + 15), new(m.Region, null))); }
    }
    /// <summary>The line below the legions: a red plate for a strike, a thin red bar for the Rising.</summary>
    void People(Layer l, RegionView? v, Func<float, float, float, float, Rect2> R, Func<float, float, Vector2> P, float s, bool close, float a)
    {
        bool strike = OnStrike(v), rising = Restless(v); if (!strike && !rising) return; double rise = v!.Rising ?? 0; string p = rising && (close || rise >= Balance.CrackdownFrom) ? Percent(rise) : ""; bool hot = rise >= Balance.UprisingFrom;
        const float bar = 44; float w1 = strike ? Width(Ui.CondBold, "Strike", 15) + 12 : 0, w2 = rising ? bar : 0, w3 = p == "" ? 0 : Width(Ui.CondBold, p, 15) + (hot ? 14 : 6), gap = strike && rising ? 7 : 0, x = -(w1 + gap + w2 + w3) / 2, y = StateLine;
        if (strike) { l.Box(R(x, y, w1, 16), Night.Alpha(.6f * a), 1.6f); l.Box(R(x, y, w1, 16), Danger.Alpha(a)); l.Write(Ui.CondBold, P(x + 6, y + 13), "Strike", 15, Ui.Onyx.Alpha(a), s); x += w1 + gap; }
        if (!rising) return; var red = Ui.RebelRed.Lightened(.12f); float full = bar * (float)Math.Clamp(rise / 100, .03, 1); l.Box(R(x, y + 6, bar, 4), Night.Alpha(.85f * a), 1.6f); l.Box(R(x, y + 6, bar, 4), White.Alpha(.2f * a)); l.Box(R(x, y + 6, full, 4), red.Alpha(a)); l.Box(R(x + full - .8f, y + 4, 1.6f, 8), Colors.White.Alpha(a)); x += bar;   // the white tick shows the end of the red to every eye
        if (p == "") return; if (hot) { l.Box(R(x + 3, y, w3 - 3, 16), Night.Alpha(.6f * a), 1.6f); l.Box(R(x + 3, y, w3 - 3, 16), red.Darkened(.12f).Alpha(a)); }
        l.Write(Ui.CondBold, P(x + (hot ? 8.5f : 6), y + 13), p, 15, (hot ? Colors.White : Ui.RebelRed.Lightened(.52f)).Alpha(a), s, hot ? 0 : 1);
    }

    /// <summary>The wall behind the triangle, with a tower for every fort.</summary>
    static void Wall(Layer l, Func<float, float, float, float, Rect2> R, float s, int forts, float a)
    {
        foreach (var (tint, grow) in new[] { (Night.Alpha(.92f * a), 1.9f), (White.Alpha(a), 0f) })
        {
            l.Box(R(-19, -18, 38, 7), tint, grow * s); const float wide = 10.5f, tooth = 3.5f;
            for (int i = 0; i < forts; i++) { float x = (i - (forts - 1) / 2f) * 14.5f - wide / 2; l.Box(R(x, -23, wide, 11), tint, grow * s); l.Box(R(x, -27, tooth, 6), tint, grow * s); l.Box(R(x + wide - tooth, -27, tooth, 6), tint, grow * s); }
        }
    }
    /// <summary>The stepped bars that the Society puts beside its pyramid, for the seat that everybody wants.</summary>
    static void Wings(Layer l, Func<float, float, Vector2> P, float s, float a)
    {
        foreach (var (tint, wide) in new[] { (Night.Alpha(.88f * a), 5.6f), (White.Alpha(a), 2.3f) })
            for (int i = 0; i < 3; i++) { float y = -11.5f + i * 6.6f, from = (Radius + 3 - y) * .577f + 5, to = 56 - i * 10; for (int side = -1; side <= 1; side += 2) { float out1 = wide > 3 ? 1.6f : 0; l.Bar(P(side * (from - out1), y), P(side * (to + out1), y), wide * s, tint); } }
    }
    /// <summary>Land of the Rising wears no triangle: a helm among spikes, red as an alarm.</summary>
    static void Burst(Layer l, Vector2 mid, float s, float a, bool hot)
    {
        Span<Vector2> spike = stackalloc Vector2[3];
        foreach (var (tint, grow) in new[] { (Night.Alpha(.92f * a), 3.2f), (White.Alpha(a), hot ? 1.9f : 1.25f), (Ui.RebelRed.Alpha(a), 0f) })
        {
            for (int i = 0; i < 12; i++) { var d = Vector2.FromAngle(i * MathF.Tau / 12 + MathF.PI / 12); var n = new Vector2(-d.Y, d.X) * 4.4f * s; spike[0] = mid + d * 15 * s - n; spike[1] = mid + d * 25 * s; spike[2] = mid + d * 15 * s + n; l.Fill(spike, tint, grow * s); }
            l.Stamp("disc", mid, (17.5f + grow) * s, tint);
        }
        l.Stamp("rising", mid, 14.5f * s, Colors.White.Alpha(a));
    }
    /// <summary>Two corners around the triangle, as if a gun sight were closing on it: white where the chosen legions may go, red where they would have to fight.</summary>
    static void Corners(Layer l, Vector2 mid, float s, Color tint, float a)
    {
        float r = (Radius + 14) * s; foreach (var (ink, wide) in new[] { (Night.Alpha(.75f * a), 4.8f), (tint.Alpha(a), 2.2f) }) for (int side = -1; side <= 1; side += 2) { var at = mid + new Vector2(side * r * .866f, -r / 2); l.Bar(at, at - new Vector2(side * 12 * s, 0), wide * s, ink); l.Bar(at, at + new Vector2(-side * .5f, .866f) * 26 * s, wide * s, ink); }
    }
    /// <summary>The frame of the chosen province: four corners and a short scale, like the sight of an instrument. The name below it lies on silver.</summary>
    static void Sight(Layer l, Func<float, float, float, float, Rect2> R, float s, float half, float top, float a)
    {
        const float low = 25, arm = 9, w = 1.5f;
        for (int pass = 0; pass < 2; pass++)
        {
            var ink = pass == 0 ? Night.Alpha(.7f * a) : Colors.White.Alpha(a); float grow = pass == 0 ? 1.5f * s : 0; void B(float x, float y, float wide, float high) => l.Box(R(x, y, wide, high), ink, grow);
            for (int side = 0; side < 2; side++) { float x = side == 0 ? -half : half - w, h = side == 0 ? -half : half - arm; B(h, -top, arm, w); B(x, -top, w, arm); B(h, low, arm, w); B(x, low - arm + w, w, arm); B(side == 0 ? -half - 4 : half - 1, (low - top) / 2, 5, w); }
            for (int i = -2; i <= 2; i++) B(i * 5 - .5f, -top - (i == 0 ? 4 : 2), 1, i == 0 ? 5.5f : 3.5f);
        }
    }
    /// <summary>What the player has ordered here, on small plates above the mark. New legions show their number.</summary>
    void Planned(Layer l, int region, Func<float, float, Vector2> P, Func<float, float, float, float, Rect2> R, float s, float roof, float a)
    {
        const float high = 22; float total = -3; foreach (var o in Plans(region)) total += Wide(o) + 3; if (total < 0) return; float x = -total / 2;
        foreach (var o in Plans(region))
        {
            string n = Note(o); float w = Wide(o); l.Plate(R(x, -roof - high, w, high), Graphite, Ui.Accent, a); l.Stamp(PlanIcon(o)!, P(x + 11.5f, -roof - high / 2), 7.6f * s, Ui.Accent.Lerp(Colors.White, .25f).Alpha(a)); if (n != "") l.Write(Ui.CondBold, P(x + 22, -roof - 5.5f), n, 16, Colors.White.Alpha(a), s); x += w + 3;
        }
        static string Note(Order o) => o.Kind == OrderKind.Recruit ? "+" + Number(o.Amount) : ""; static float Wide(Order o) => Note(o) is var n && n == "" ? 23 : 29 + Width(Ui.CondBold, n, 16);
    }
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
        if (n.Vis < .1f) return; var box = n.Box; box.Position = Still(box.Position); float y = box.GetCenter().Y, x = box.Position.X; var ink = n.Attack ? Ui.Onyx : Colors.White; l.Plate(box, n.Attack ? Ui.Silver : Graphite, n.Attack ? Colors.Transparent : White.Alpha(.75f), n.Vis);
        if (n.Attack) l.Box(new(x, box.Position.Y, 3, box.Size.Y), Danger.Darkened(.15f).Alpha(n.Vis)); l.Stamp(n.Icon, new(x + 16, y), 8, ink.Alpha(n.Vis)); l.Write(Ui.CondBold, new(x + 27, y + 6), n.Text, 17, ink.Alpha(n.Vis)); if (n.Chance == "") return;
        x += 27 + Width(Ui.CondBold, n.Text, 17) + 7; l.Box(new(x, box.Position.Y + 5, 1, box.Size.Y - 10), Ui.Onyx.Alpha(.4f * n.Vis)); l.Write(Ui.CondBold, new(x + 8, y + 6), n.Chance, 17, ink.Alpha(n.Vis));
    }
}
