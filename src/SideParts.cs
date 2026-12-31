using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

// The small pieces of the panel on the right. All rows share one grid: a picture in the first 34 pixels, words, and numbers that end at the same edge.

/// <summary>A line of a list that can be pressed. A hairline ends it, and once it is chosen it lies on silver.</summary>
public partial class RowButton : RichButton
{
    public const int Air = 10;
    public readonly HBoxContainer Row = Kit.Row(10).Quiet(); readonly MarginContainer? pad; readonly int height;
    public RowButton() { }
    public RowButton(Action press, string tip, bool lit = false, int height = 32, bool bare = false)
    {
        TooltipText = tip; Pressed += press; FocusMode = FocusModeEnum.None; this.height = height;
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"row {s} {lit} {bare}", () => Line(lit ? s == "hover" ? Colors.White : Ui.Silver : s switch { "hover" => new(1, 1, 1, .08f), "pressed" => new(1, 1, 1, .14f), _ => Colors.Transparent }, bare || lit ? Colors.Transparent : Ui.Faint)));
        int side = bare ? 0 : Air, air = height > 40 ? 5 : 0; pad = this.Add(Kit.Pad(side, air, side, air).Quiet()).Fill(); pad.Add(Row); pad.MinimumSizeChanged += Fit;
    }
    public static StyleBoxFlat Line(Color back, Color under) { var b = Ui.Box(back); b.BorderColor = under; b.BorderWidthBottom = 1; return b; }
    public override void _Ready() => Fit();
    /// <summary>Lets the picture at the beginning of the row stand on the same edge as the headings.</summary>
    /// <summary>The width that the row may take. In a window there is more than in the panel at the side.</summary>
    public float Room = SidePanel.Wide;
    public RowButton Flush() { pad?.AddThemeConstantOverride("margin_left", 0); return this; }
    /// <summary>A row never makes the panel wider: where its words need more room, the longest ones are set narrower first and then cut.</summary>
    void Fit()
    {
        if (pad == null) return;
        for (int i = 0; i < 6 && pad.GetCombinedMinimumSize().X > Room; i++)
        {
            var whole = Row.GetChildren().OfType<Label>().Where(l => l.TextOverrunBehavior == TextServer.OverrunBehavior.NoTrimming).OrderByDescending(l => l.GetCombinedMinimumSize().X).ToList(); if (whole.Count == 0) break;
            if (whole.Find(l => l.GetThemeFont("font") != Ui.Cond) is { } l) { l.AddThemeFontOverride("font", Ui.Cond); continue; }
            // Words that may be cut ask for no room at all, and a neighbor that grows would take everything. So they keep what there is.
            float left = whole[0].GetCombinedMinimumSize().X - (pad.GetCombinedMinimumSize().X - Room); whole[0].TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; whole[0].CustomMinimumSize = new(Math.Max(24, left), whole[0].CustomMinimumSize.Y);
        }
        CustomMinimumSize = new(Math.Min(Room, pad.GetCombinedMinimumSize().X), Math.Max(height, pad.GetCombinedMinimumSize().Y));
    }
}

/// <summary>The row of a road or lane. The hairline below it fills up with the chance to win, so that several of them can be compared at a glance.</summary>
public partial class RoadRow : RowButton
{
    readonly double? odds; readonly Color tone;
    public RoadRow() { }
    public RoadRow(Action press, string tip, bool lit, double? odds, Color tone, int height) : base(press, tip, lit, height) { this.odds = odds; this.tone = tone; }
    public override void _Draw() { if (odds is > .005 and var p) DrawRect(new Rect2(0, Size.Y - 2, Size.X * (float)p, 2), tone); }
}

/// <summary>A small plate with a few words in it. A chosen one is silver.</summary>
public partial class Chip : RowButton
{
    public Chip() { }
    public Chip(Action press, string tip, bool lit = false) : base(press, tip, lit, 30)
    {
        Row.AddThemeConstantOverride("separation", 6);
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"chip {s} {lit}", () => Ui.Box(lit ? s == "hover" ? Colors.White : Ui.Silver : new(1, 1, 1, s switch { "hover" => .13f, "pressed" => .2f, _ => .05f }), 0, lit ? null : s == "hover" ? new(1, 1, 1, .75f) : Ui.Line)));
    }
}

/// <summary>A small inverted triangle in front of news that belongs to no place. It takes the same room as the print of a place.</summary>
public partial class NewsMark : Control
{
    public Color Ink = Ui.Dim;
    public NewsMark() { CustomMinimumSize = new(56, 20); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw() => DrawColoredPolygon([new(22, 6), new(34, 6), new(28, 15)], Ink);
}

/// <summary>A thin arrow that points right, or down.</summary>
public partial class Chevron : Control
{
    public bool Down; public Color Ink = Ui.Dim;
    public Chevron() { CustomMinimumSize = new(12, 12); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw() => DrawPolyline(Down ? [new(1, 3.5f), new(6, 8.5f), new(11, 3.5f)] : [new(3.5f, 1), new(8.5f, 6), new(3.5f, 11)], Ink, 1.5f, true);
}

/// <summary>
/// One thing the player can order: icon, name, what it does or why it cannot be done, and its price at the right edge. The first and most sensible one of a tab carries the metal of the House.
/// What is already planned lies on silver, and a click takes it back.
/// </summary>
public partial class OrderRow : ActionRow
{
    /// <summary>Calm is an order below an instrument that nobody recommends, and Done one that cannot be given any more, whatever is paid.</summary>
    public enum Kind { Plain, Lead, Danger, Calm, Planned, Done }
    readonly MarginContainer? pad; readonly HBoxContainer row = null!; readonly GameScreen? game;
    public OrderRow() { }
    /// <summary>An empty row that Set fills, for one whose words change with an amount.</summary>
    public OrderRow(GameScreen? g, Action press)
    {
        game = g; Pressed += press; pad = this.Add(Kit.Pad(RowButton.Air, 5, RowButton.Air, 5).Quiet()).Fill(); row = pad.Add(Kit.Row(10).Quiet()); pad.MinimumSizeChanged += Fit;
    }
    public OrderRow(string icon, string title, string effect, Price price, string? problem, string tip, Action press, GameScreen? g, Kind kind = Kind.Plain, Color? tint = null) : this(g, press) => Set(icon, title, effect, price, problem, tip, kind, tint);
    public void Set(string icon, string title, string effect, Price price, string? problem, string tip, Kind kind, Color? tint = null, bool warn = false, bool tall = false)
    {
        // The reason why not takes the place of the effect on the row, so the tooltip has to name the effect.
        bool planned = kind == Kind.Planned, done = kind == Kind.Done; Disabled = problem != null; if (Disabled || done) kind = kind is Kind.Calm ? kind : Kind.Plain;
        TooltipText = planned ? title + "\nThis happens when you end the turn. Click to take the order back." : title + (problem == null || effect == "" ? "" : "\n" + effect.Replace("\n", ", ").TrimEnd('.') + ".") + (tip == "" ? "" : "\n" + tip) + "\nCost: " + Kit.CostText(price) + (problem == null ? "" : "\n!" + problem);
        var metal = kind == Kind.Danger ? Ui.Bad : Ui.Accent;
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"order {s} {kind}", () => kind switch
        {
            Kind.Planned => Ui.Box(s == "hover" ? Colors.White : Ui.Silver), Kind.Calm => Ui.Box(new(1, 1, 1, s switch { "hover" => .13f, "pressed" => .2f, "disabled" => 0, _ => .05f }), 0, s == "hover" ? new(1, 1, 1, .75f) : Ui.Line), Kind.Plain => RowButton.Line(new(1, 1, 1, s switch { "hover" => .08f, "pressed" => .14f, _ => 0 }), Ui.Faint),
            _ => Ui.Box(new(metal, s switch { "hover" => .28f, "pressed" => .36f, _ => .13f }), 0, metal),
        }));
        row.Clear(); row.Add(Kit.Icon(planned ? "undo" : icon, 24, Disabled ? Ui.Mute : tint ?? (kind is Kind.Plain or Kind.Calm || planned ? Ui.Text : metal))); var col = row.Add(Kit.Col(-1).Quiet()).Grow().Mid();
        // A name that has no room beside the price is set in the condensed letters.
        var bill = planned || done ? null : Bill(price, game, Disabled); var font = kind == Kind.Plain ? Ui.Medium : Ui.Semi; if (font.GetStringSize(title, fontSize: 16).X > SidePanel.Wide - RowButton.Air * 2 - 24 - 20 - (bill?.GetCombinedMinimumSize().X ?? 0)) font = Ui.CondSemi;
        // A whole sentence takes two lines before it is set narrower.
        if (tall) { var said = col.Add(Kit.Label(title, 16, Disabled ? Ui.Dim : Ui.Text, Ui.Semi, true)).Quiet(); said.AddThemeConstantOverride("line_spacing", -1); }
        else col.Add(Kit.Label(title, font == Ui.CondSemi ? 17 : 16, Disabled ? Ui.Dim : Ui.Text, font)).Quiet(); string sub = planned ? "Planned. Click to undo." : problem ?? effect;
        if (sub != "") { var l = col.Add(Kit.Label(sub, 14, warn && problem == null ? Ui.Warn : Ui.Dim, wrap: true)).Quiet(); l.AddThemeConstantOverride("line_spacing", 0); }
        if (planned) RichTip.Etch(row); if (bill != null) row.Add(bill); Fit();
    }
    /// <summary>The same row for one that somebody else has put together.</summary>
    public static OrderRow From(ActionRow a, GameScreen g)
    {
        var m = a.Made; var r = new OrderRow(m.Icon, m.Title, m.Effect, m.Price, m.Problem, "", m.Press ?? (() => { }), g, m.Icon == "undo" ? Kind.Planned : Kind.Plain, m.Tint) { TooltipText = a.TooltipText }; a.QueueFree(); return r;
    }
    void Fit() { if (pad != null) CustomMinimumSize = new(0, Math.Max(46, pad.GetCombinedMinimumSize().Y)); }

    /// <summary>A price: every number with its icon behind it, so that they end at the same edge in all rows. What the player cannot pay is red.</summary>
    public static HBoxContainer Bill(Price p, GameScreen? g, bool quiet = false)
    {
        var r = Kit.Row(9).Quiet(); r.SizeFlagsVertical = SizeFlags.ShrinkCenter; var left = g == null ? default : Checker.Left(g.V, g.Orders);
        void One(string icon, double n, double have) { if (n <= 0) return; bool poor = g != null && n > have + 1e-6; var x = r.Add(Kit.Row(4).Quiet()); var l = x.Add(Kit.Label($"{n:0}", 17, poor ? Ui.Bad : quiet ? Ui.Dim : Ui.Text, Ui.CondSemi)).Quiet(); if (icon != "command") l.Min(17).HorizontalAlignment = HorizontalAlignment.Right; x.Add(Kit.Icon(icon, 16, poor ? Ui.Bad : quiet ? Ui.Mute : Ui.Dim)); }
        One("credits", p.Credits, left.Credits); One("helium", p.Helium, left.Helium); One("influence", p.Influence, left.Influence); One("command", p.Command, left.Command); return r;
    }
}

/// <summary>A number with its name, and a line below that is cut into as many pieces as can be built. The finished ones are lit.</summary>
public partial class Figure : RichBox
{
    readonly string number = "", name = ""; readonly int have, of; readonly bool last;
    public Figure() { }
    public Figure(string number, string name, string tip, int have = 0, int of = 0, bool last = false) { (this.number, this.name, this.have, this.of, this.last) = (number, name, have, of, last); TooltipText = tip; MouseFilter = MouseFilterEnum.Pass; CustomMinimumSize = new(0, 32); }
    public override void _Draw()
    {
        bool none = number == "0"; float w = Size.X - (last ? 0 : 12), x = Ui.CondBold.GetStringSize(number, fontSize: 23).X; DrawString(Ui.CondBold, new(0, 20), number, fontSize: 23, modulate: none ? Ui.Dim : Ui.Text); DrawString(Ui.Cond, new(x + 5, 20), name, fontSize: 15, modulate: Ui.Dim);
        if (of == 0) { DrawRect(new Rect2(0, 28, w, Ui.Hair), Ui.Line); return; }
        float one = (w - 3 * (of - 1)) / of; for (int i = 0; i < of; i++) DrawRect(new Rect2(i * (one + 3), i < have ? 27 : 28, one, i < have ? 2 : Ui.Hair), i < have ? Ui.Silver : Ui.Line);
    }
}

/// <summary>A slim bar from 0 to 100 on a scale of fine ticks. The long ones are where something changes. Without a value the bar itself is missing, and only its scale is left.</summary>
public partial class TickBar : Control
{
    readonly double? value; readonly Color fill; readonly double[] marks = [];
    public TickBar() { }
    public TickBar(double? value, Color fill, params double[] marks) { (this.value, this.fill, this.marks) = (value, fill, marks); CustomMinimumSize = new(40, 16); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Pass; }
    public override void _Draw()
    {
        float w = Size.X - 1, y = 7; for (int i = 0; i <= 20; i++) DrawRect(new Rect2(MathF.Round(w * i / 20), y + 3, Ui.Hair, i % 5 == 0 ? 5 : 3), new(1, 1, 1, .3f));
        if (value is double v) { DrawRect(new Rect2(0, y - 2, Size.X, 4), new(1, 1, 1, .16f)); float at = w * (float)Math.Clamp(v / 100, 0, 1); if (at > .5f) DrawRect(new Rect2(0, y - 2, at, 4), fill); }
        else for (int i = 0; i < Size.X; i += 6) DrawRect(new Rect2(i, y, 3, Ui.Hair), new(1, 1, 1, .4f));
        foreach (var m in marks) DrawRect(new Rect2(MathF.Round(w * (float)m / 100), y - 6, Ui.Hair, 14), new(1, 1, 1, .9f));
    }
}

/// <summary>A ruler with one tick for every legion. The ones that go are lit, and a pointer stands over the last of them.</summary>
public partial class Ruler : HSlider
{
    const int Half = 8; static Texture2D? blank; bool over;
    public Ruler()
    {
        blank ??= ImageTexture.CreateFromImage(Image.CreateEmpty(Half * 2, 32, false, Image.Format.Rgba8)); foreach (var s in new[] { "slider", "grabber_area", "grabber_area_highlight" }) AddThemeStyleboxOverride(s, new StyleBoxEmpty()); foreach (var i in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) AddThemeIconOverride(i, blank);
        FocusMode = FocusModeEnum.None; Step = 1; ValueChanged += _ => QueueRedraw(); MouseEntered += () => { over = true; QueueRedraw(); }; MouseExited += () => { over = false; QueueRedraw(); };
    }
    public override void _Draw()
    {
        float from = Half, wide = Size.X - Half * 2, y = Size.Y - 5; int n = (int)(MaxValue - MinValue); float At(double v) => from + wide * (float)((v - MinValue) / Math.Max(1, n)); float each = wide / Math.Max(1, n); int skip = each < 4 ? each * 5 < 4 ? 10 : 5 : 1, big = each * 5 < 6 ? 50 : 5; var lit = Editable ? Ui.Accent : Ui.Mute;
        DrawRect(new Rect2(from, y, wide, Ui.Hair), Ui.Line); DrawRect(new Rect2(from, y - 1, At(Value) - from, 2), lit);
        for (int v = (int)MinValue; v <= (int)MaxValue; v++)
        {
            bool tall = v % big == 0 || v == (int)MinValue || v == (int)MaxValue; if (!tall && v % skip != 0) continue; float high = tall ? 10 : 6; DrawRect(new Rect2(MathF.Round(At(v)), y - high, Ui.Hair, high), v <= Value ? lit : new(1, 1, 1, tall ? .5f : .3f));
        }
        float x = At(Value) + .5f, tip = y - 10; DrawColoredPolygon([new(x - Half + 1, tip - 11), new(x + Half - 1, tip - 11), new(x, tip)], over && Editable ? Colors.White : Editable ? Ui.Text : Ui.Mute);
    }
}

/// <summary>A number of legions between minus and plus, the ruler, and quick picks. It reports every change and never rebuilds itself.</summary>
public partial class Amount : HBoxContainer
{
    public event Action<int>? Changed;
    public int Value => (int)ruler.Value;
    readonly Ruler ruler = new();
    public Amount() { }
    public Amount(int value, int max)
    {
        AddThemeConstantOverride("separation", 4); ruler.MinValue = 1; ruler.MaxValue = Math.Max(2, max); ruler.Value = value; ruler.Editable = max > 1;
        // There is room for the largest number from the beginning, so that no button slips away from under the pointer.
        Small("−", () => ruler.Value = Math.Max(1, Value - 1), 30); var number = this.Add(Kit.Label($"{value}", 23, Ui.Text, Ui.CondBold)).Min(Math.Max(30, MathF.Ceiling(Ui.CondBold.GetStringSize(new string('8', $"{max}".Length), fontSize: 23).X) + 2)); number.HorizontalAlignment = HorizontalAlignment.Center; Small("+", () => ruler.Value = Math.Min(max, Value + 1), 30);
        this.Add(ruler).Grow().Min(60, 32); if (max > 2) Small("Half", () => ruler.Value = (max + 1) / 2, 43); if (max > 1) Small("All", () => ruler.Value = max, 35);
        ruler.ValueChanged += x => { Sfx.Play("ui_tick", pitch: .85f + .4f * (float)(x / Math.Max(1, ruler.MaxValue)), gap: .045f); number.Text = $"{x:0}"; Changed?.Invoke((int)x); };
        void Small(string text, Action press, int wide)
        {
            var b = this.Add(Kit.Button(text, press, max > 1 ? null : "Only one is possible.")).Mid(); b.FocusMode = FocusModeEnum.None; b.CustomMinimumSize = new(wide, 30); b.AddThemeFontSizeOverride("font_size", text.Length == 1 ? 19 : 14);
            foreach (var s in Kit.States) b.AddThemeStyleboxOverride(s, Kit.Shared($"small {s}", () => Ui.Box(new(1, 1, 1, s switch { "hover" => .14f, "pressed" => .22f, "normal" => .05f, _ => 0 }), 0, s == "hover" ? new(1, 1, 1, .75f) : s == "disabled" ? Ui.Faint : Ui.Line)));
        }
    }
}

/// <summary>The badge of whoever holds land without being a House of the first rank: an inverted triangle like all the others, in one plain color. A large one is a plate of dark steel in a frame that catches the light.</summary>
public partial class Pennon : Control
{
    readonly string icon = "minor"; readonly Color field;
    public Pennon() { }
    public Pennon(string icon, Color field, int size) { (this.icon, this.field) = (icon, field); TextureFilter = TextureFilterEnum.LinearWithMipmaps; CustomMinimumSize = new(size, size); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw()
    {
        float size = Math.Min(Size.X, Size.Y); if (size >= 38) { Steel(size); return; } void Put(Texture2D t, float s, float up, Color c) => DrawTextureRect(t, new Rect2(Size / 2 - new Vector2(s, s) / 2 - new Vector2(0, up), new(s, s)), false, c);
        // In a line of text the triangle would leave eight pixels for the sign of a minor House, so there it stands on its own.
        if (icon != "rising") { Put(Ui.Icon(icon), size * .92f, 0, Ui.Silver); return; }
        Put(Ui.Shield, size, 0, Ui.Onyx); Put(Ui.Shield, size * .92f, size * .012f, Colors.White); Put(Ui.Shield, size * .84f, size * .02f, field); Put(Ui.Icon(icon), size * .40f, size * .17f, Ui.Onyx);
    }
    /// <summary>Where the triangle begins and ends in its square, the same as in the pictures of the great Houses.</summary>
    public static readonly (float Crown, float Tip) Span = (.098f, .917f);
    void Steel(float size)
    {
        var o = (Size - new Vector2(size, size)) / 2; Vector2 a = new(.033f, Span.Crown), b = new(.967f, Span.Crown), c = new(.5f, Span.Tip); float la = b.DistanceTo(c), lb = a.DistanceTo(c), lc = a.DistanceTo(b), round = la + lb + lc; var heart = (a * la + b * lb + c * lc) / round; float inner = heart.Y - a.Y;
        Vector2[] In(float d) { float k = 1 - d / inner; return [.. new[] { a, b, c }.Select(p => o + (heart + (p - heart) * k) * size)]; } Color G(float v, float blue = .012f) => new(v, v + blue * .5f, v + blue * 1.6f);
        void Fill(Vector2[] t, Color top, Color low) => DrawPolygon(t, [top, top, low]); void Edge(Vector2[] t, Color ink, float wide = 1) => DrawPolyline([.. t, t[0], t[0].Lerp(t[1], .02f)], ink, wide, true);
        // The frame: three slopes in different light, and a groove inside it.
        void Rim(float from, float to, float top, float left, float right) { var (x, y) = (In(from), In(to)); DrawPolygon([x[0], x[1], y[1], y[0]], [G(top)]); DrawPolygon([x[1], x[2], y[2], y[1]], [G(right)]); DrawPolygon([x[2], x[0], y[0], y[2]], [G(left)]); }
        Fill(In(0), Ui.Onyx, Ui.Onyx); Edge(In(.004f), Ui.Onyx, 1.6f); Rim(.010f, .034f, .80f, .56f, .40f); Rim(.034f, .058f, .34f, .28f, .62f); Edge(In(.010f), G(.86f), .9f); Edge(In(.058f), Ui.Onyx, 1.4f);
        Fill(In(.064f), G(.31f), G(.13f)); Edge(In(.092f), new(1, 1, 1, .22f), .9f);
        var t = Ui.Icon(icon); float s = size * .37f; var mid = o + new Vector2(.5f, .345f) * size; void Put(float dx, float dy, Color ink) => DrawTextureRect(t, new Rect2(mid - new Vector2(s, s) / 2 + new Vector2(dx, dy), new(s, s)), false, ink); Put(1.2f, 1.6f, new(0, 0, 0, .75f)); Put(-.5f, -.6f, Colors.White); Put(0, 0, G(.76f));
    }
}

/// <summary>Thin streaks that fall from the upper right, for the Iron Rain. They hang still until the mouse is over the order.</summary>
public partial class Streaks : Control
{
    float time; bool falling;
    public Streaks() { ClipContents = true; MouseFilter = MouseFilterEnum.Ignore; SetProcess(false); }
    public void Fall(bool on) { falling = on; if (on) SetProcess(true); }
    public override void _Process(double delta) { if (!falling) { SetProcess(false); return; } time += (float)delta; QueueRedraw(); }
    public override void _Draw()
    {
        // Every streak has its own place, length and speed, always the same ones, so that nothing jumps when the panel is built again.
        var dice = new Random(7); float R() => (float)dice.NextDouble(); var way = new Vector2(-.42f, 1).Normalized(); float high = Size.Y + 90;
        for (int i = 0; i < 34; i++)
        {
            float x = R() * (Size.X + 60), y = (R() * high + time * (90 + R() * 120)) % high - 45, far = 14 + R() * 30, bright = .10f + R() * .26f; var head = new Vector2(x - y * .42f + 20, y); var tail = head - way * far;
            DrawPolylineColors([tail, head], [new(Ui.Bad, 0), new(Ui.Bad, bright)], 1.3f, true); DrawRect(new Rect2(head - new Vector2(.8f, .8f), new(1.6f, 1.6f)), new(Ui.Bad.Lightened(.4f), bright * 1.6f));
        }
    }
}

/// <summary>Where a list is cut off at the lower edge of the panel, it sinks into the plate, so that everybody sees that it goes on.</summary>
public partial class Sink : Control
{
    readonly ScrollContainer scroll = null!; bool more;
    const int High = 34;
    public Sink() { }
    public Sink(ScrollContainer scroll) { this.scroll = scroll; MouseFilter = MouseFilterEnum.Ignore; var bar = scroll.GetVScrollBar(); bar.ValueChanged += _ => Look(); bar.Changed += Look; }
    void Look() { var bar = scroll.GetVScrollBar(); bool now = bar.Value + bar.Page < bar.MaxValue - 6; if (now != more) { more = now; QueueRedraw(); } }
    public override void _Draw() { if (!more) return; Color to = new(Ui.Glass, 1), from = new(to, 0); float y = Size.Y - High; DrawPolygon([new(-8, y), new(Size.X - 10, y), new(Size.X - 10, Size.Y), new(-8, Size.Y)], [from, from, to, to]); }
}
