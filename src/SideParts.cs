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
    public RowButton(Action press, string tip, bool lit = false, int height = 34, bool bare = false)
    {
        TooltipText = tip; Pressed += press; FocusMode = FocusModeEnum.None; this.height = height;
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"row {s} {lit} {bare}", () => Line(lit ? s == "hover" ? Colors.White : Ui.Silver : s switch { "hover" => new(1, 1, 1, .08f), "pressed" => new(1, 1, 1, .14f), _ => Colors.Transparent }, bare || lit ? Colors.Transparent : Ui.Faint)));
        int side = bare ? 0 : Air; pad = this.Add(Kit.Pad(side, 0, side, 0).Quiet()).Fill(); pad.Add(Row); pad.MinimumSizeChanged += Fit;
    }
    public static StyleBoxFlat Line(Color back, Color under) { var b = Ui.Box(back); b.BorderColor = under; b.BorderWidthBottom = 1; return b; }
    public override void _Ready() => Fit();
    void Fit() { if (pad != null) CustomMinimumSize = new(pad.GetCombinedMinimumSize().X, Math.Max(height, pad.GetCombinedMinimumSize().Y)); }
}

/// <summary>The row of a road or lane. The hairline below it fills up with the chance to win, so that several of them can be compared at a glance.</summary>
public partial class RoadRow : RowButton
{
    readonly double? odds; readonly Color tone;
    public RoadRow() { }
    public RoadRow(Action press, string tip, bool lit, double? odds, Color tone) : base(press, tip, lit, 38) { this.odds = odds; this.tone = tone; }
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
    public enum Kind { Plain, Lead, Danger, Planned }
    readonly MarginContainer? pad; readonly HBoxContainer row = null!; readonly GameScreen? game;
    public OrderRow() { }
    /// <summary>An empty row that Set fills, for one whose words change with an amount.</summary>
    public OrderRow(GameScreen? g, Action press)
    {
        game = g; Pressed += press; FocusMode = FocusModeEnum.None; pad = this.Add(Kit.Pad(RowButton.Air, 7, RowButton.Air, 7).Quiet()).Fill(); row = pad.Add(Kit.Row(10).Quiet()); pad.MinimumSizeChanged += Fit;
    }
    public OrderRow(string icon, string title, string effect, Price price, string? problem, string tip, Action press, GameScreen? g, Kind kind = Kind.Plain, Color? tint = null) : this(g, press) => Set(icon, title, effect, price, problem, tip, kind, tint);
    public void Set(string icon, string title, string effect, Price price, string? problem, string tip, Kind kind, Color? tint = null, bool warn = false)
    {
        // The reason why not takes the place of the effect on the row, so the tooltip has to name the effect.
        bool planned = kind == Kind.Planned; Disabled = problem != null; if (Disabled) kind = Kind.Plain;
        TooltipText = planned ? title + "\nThis happens when you end the turn. Click to take the order back." : title + (problem == null || effect == "" ? "" : "\n" + effect.Replace("\n", ", ").TrimEnd('.') + ".") + (tip == "" ? "" : "\n" + tip) + "\nCost: " + Kit.CostText(price) + (problem == null ? "" : "\n!" + problem);
        var metal = kind == Kind.Danger ? Ui.Bad : Ui.Accent;
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"order {s} {kind}", () => kind switch
        {
            Kind.Planned => Ui.Box(s == "hover" ? Colors.White : Ui.Silver), Kind.Plain => RowButton.Line(new(1, 1, 1, s switch { "hover" => .08f, "pressed" => .14f, _ => 0 }), Ui.Faint),
            _ => Ui.Box(new(metal, s switch { "hover" => .28f, "pressed" => .36f, _ => .13f }), 0, metal),
        }));
        row.Clear(); row.Add(Kit.Icon(planned ? "undo" : icon, 24, Disabled ? Ui.Mute : tint ?? (kind == Kind.Plain || planned ? Ui.Text : metal))); var col = row.Add(Kit.Col(-1).Quiet()).Grow().Mid();
        col.Add(Kit.Label(title, 16, Disabled ? Ui.Dim : Ui.Text, kind == Kind.Plain ? Ui.Medium : Ui.Semi)).Quiet(); string sub = planned ? "Planned. Click to undo." : problem ?? effect;
        if (sub != "") { var l = col.Add(Kit.Label(sub, 14, warn && problem == null ? Ui.Warn : Ui.Dim, wrap: true)).Quiet(); l.AddThemeConstantOverride("line_spacing", 0); }
        if (planned) RichTip.Etch(row); else row.Add(Bill(price, game, Disabled)); Fit();
    }
    /// <summary>The same row for one that somebody else has put together.</summary>
    public static OrderRow From(ActionRow a, GameScreen g)
    {
        var m = a.Made; var r = new OrderRow(m.Icon, m.Title, m.Effect, m.Price, m.Problem, "", m.Press ?? (() => { }), g, m.Icon == "undo" ? Kind.Planned : Kind.Plain, m.Tint) { TooltipText = a.TooltipText }; a.QueueFree(); return r;
    }
    void Fit() { if (pad != null) CustomMinimumSize = new(0, Math.Max(48, pad.GetCombinedMinimumSize().Y)); }

    /// <summary>A price: every number with its icon behind it, so that they end at the same edge in all rows. What the player cannot pay is red.</summary>
    public static HBoxContainer Bill(Price p, GameScreen? g, bool quiet = false)
    {
        var r = Kit.Row(9).Quiet(); r.SizeFlagsVertical = SizeFlags.ShrinkCenter; var left = g == null ? default : Checker.Left(g.V, g.Orders);
        void One(string icon, double n, double have) { if (n <= 0) return; bool poor = g != null && n > have + 1e-6; var x = r.Add(Kit.Row(4).Quiet()); x.Add(Kit.Label($"{n:0}", 17, poor ? Ui.Bad : quiet ? Ui.Dim : Ui.Text, Ui.CondSemi)).Quiet(); x.Add(Kit.Icon(icon, 16, poor ? Ui.Bad : quiet ? Ui.Mute : Ui.Dim)); }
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
        if (of == 0) { DrawRect(new Rect2(0, 28, w, 1), Ui.Line); return; }
        float one = (w - 3 * (of - 1)) / of; for (int i = 0; i < of; i++) DrawRect(new Rect2(i * (one + 3), i < have ? 27 : 28, one, i < have ? 2 : 1), i < have ? Ui.Silver : Ui.Line);
    }
}

/// <summary>A slim bar from 0 to 100 on a scale of fine ticks. The long ones are where something changes.</summary>
public partial class Gauge : Control
{
    readonly double value; readonly Color fill; readonly double[] marks = [];
    public Gauge() { }
    public Gauge(double value, Color fill, params double[] marks) { (this.value, this.fill, this.marks) = (value, fill, marks); CustomMinimumSize = new(40, 16); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Pass; }
    public override void _Draw()
    {
        float w = Size.X - 1, y = 7; for (int i = 0; i <= 20; i++) DrawRect(new Rect2(MathF.Round(w * i / 20), y + 3, 1, i % 5 == 0 ? 5 : 3), new(1, 1, 1, .3f));
        DrawRect(new Rect2(0, y - 2, Size.X, 4), new(1, 1, 1, .16f)); float at = w * (float)Math.Clamp(value / 100, 0, 1); if (at > .5f) DrawRect(new Rect2(0, y - 2, at, 4), fill);
        foreach (var m in marks) DrawRect(new Rect2(MathF.Round(w * (float)m / 100), y - 6, 1, 14), new(1, 1, 1, .9f));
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
        float from = Half, wide = Size.X - Half * 2, y = Size.Y - 5; int n = (int)(MaxValue - MinValue); float At(double v) => from + wide * (float)((v - MinValue) / Math.Max(1, n)); int skip = wide / Math.Max(1, n) < 4 ? 5 : 1; var lit = Editable ? Ui.Accent : Ui.Mute;
        DrawRect(new Rect2(from, y, wide, 1), Ui.Line); DrawRect(new Rect2(from, y - 1, At(Value) - from, 2), lit);
        for (int v = (int)MinValue; v <= (int)MaxValue; v++)
        {
            bool tall = v % 5 == 0 || v == (int)MinValue || v == (int)MaxValue; if (!tall && v % skip != 0) continue; float high = tall ? 10 : 6; DrawRect(new Rect2(MathF.Round(At(v)), y - high, 1, high), v <= Value ? lit : new(1, 1, 1, tall ? .5f : .3f));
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
        Small("−", () => ruler.Value = Math.Max(1, Value - 1), 30); var number = this.Add(Kit.Label($"{value}", 23, Ui.Text, Ui.CondBold)).Min(30); number.HorizontalAlignment = HorizontalAlignment.Center; Small("+", () => ruler.Value = Math.Min(max, Value + 1), 30);
        this.Add(ruler).Grow().Min(60, 32); if (max > 2) Small("Half", () => ruler.Value = (max + 1) / 2, 43); if (max > 1) Small("All", () => ruler.Value = max, 35);
        ruler.ValueChanged += x => { number.Text = $"{x:0}"; Changed?.Invoke((int)x); };
        void Small(string text, Action press, int wide)
        {
            var b = this.Add(Kit.Button(text, press, max > 1 ? null : "Only one is possible.")).Mid(); b.FocusMode = FocusModeEnum.None; b.CustomMinimumSize = new(wide, 30); b.AddThemeFontSizeOverride("font_size", text.Length == 1 ? 19 : 14);
            foreach (var s in Kit.States) b.AddThemeStyleboxOverride(s, Kit.Shared($"small {s}", () => Ui.Box(new(1, 1, 1, s switch { "hover" => .14f, "pressed" => .22f, "normal" => .05f, _ => 0 }), 0, s == "hover" ? new(1, 1, 1, .75f) : s == "disabled" ? Ui.Faint : Ui.Line)));
        }
    }
}

/// <summary>The badge of whoever holds land without being a House of the first rank: an inverted triangle like all the others, in one plain color.</summary>
public partial class Pennon : Control
{
    readonly string icon = "minor"; readonly Color field;
    public Pennon() { }
    public Pennon(string icon, Color field, int size) { (this.icon, this.field) = (icon, field); TextureFilter = TextureFilterEnum.LinearWithMipmaps; CustomMinimumSize = new(size, size); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw()
    {
        float size = Math.Min(Size.X, Size.Y); void Put(Texture2D t, float s, float up, Color c) => DrawTextureRect(t, new Rect2(Size / 2 - new Vector2(s, s) / 2 - new Vector2(0, up), new(s, s)), false, c);
        Put(Ui.Shield, size, 0, Ui.Onyx); Put(Ui.Shield, size * .92f, size * .012f, Colors.White); Put(Ui.Shield, size * .84f, size * .02f, field); Put(Ui.Icon(icon), size * .40f, size * .17f, Ui.Onyx);
    }
}
