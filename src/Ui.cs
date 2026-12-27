using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Shared look: palette, fonts and small building blocks for every screen.</summary>
public static class Ui
{
    public static readonly Color Ink = new("120d0b"), Panel = new("1d1512"), Raised = new("2a1f1a"), Line = new("4a372c"),
        Text = new("efe4d3"), Dim = new("b09c88"), Gold = new("d9b364"), Rust = new("b14a2e"), Good = new("8fb573"), Bad = new("e0705a"), Sea = new("16303a");

    public static readonly Color RebelRed = new("d8321f"), MinorTan = new("9b8468");
    public static Color Of(HouseId h) => h switch { HouseId.Augustus => new("d99a2b"), HouseId.Bellona => new("4d86c6"), HouseId.Julii => new("3fa07a"), _ => new("b9a9e0") };
    public static Color Of(Caste c) => c switch
    {
        Caste.Gold => new("d9b040"), Caste.Silver => new("bfc5cc"), Caste.Copper => new("b87440"), Caste.Blue => new("4d8fd1"), Caste.Gray => new("868686"), _ => new("b8362a"),
    };

    static Font F(string n) => GD.Load<Font>($"res://assets/fonts/{n}-normal.woff2");
    public static readonly Font Title = F("cinzel-latin-700"), Head = F("cinzel-latin-600"), Body = F("barlow-latin-400"), Medium = F("barlow-latin-500"), Semi = F("barlow-latin-600"), Bold = F("barlow-latin-700");

    public static StyleBoxFlat Box(Color bg, int pad = 0, Color? border = null, int width = 1, int radius = 3)
    {
        var s = new StyleBoxFlat { BgColor = bg };
        s.SetContentMarginAll(pad); s.SetCornerRadiusAll(radius);
        if (border is { } b) { s.BorderColor = b; s.SetBorderWidthAll(width); }
        return s;
    }

    public static Theme MakeTheme()
    {
        var t = new Theme { DefaultFont = Body, DefaultFontSize = 16 };
        t.SetColor("font_color", "Label", Text);
        StyleBoxFlat Btn(Color bg, Color br) { var b = Box(bg, 0, br); b.ContentMarginLeft = b.ContentMarginRight = 12; b.ContentMarginTop = b.ContentMarginBottom = 6; return b; }
        foreach (var cls in new[] { "Button", "OptionButton" })
        {
            t.SetStylebox("normal", cls, Btn(Raised, Line)); t.SetStylebox("hover", cls, Btn(new("3a2b23"), Gold)); t.SetStylebox("pressed", cls, Btn(new("4a3325"), Gold));
            t.SetStylebox("disabled", cls, Btn(new("1a1310"), new("2e231d"))); t.SetStylebox("focus", cls, Box(Colors.Transparent, 0, Gold, 2));
            t.SetColor("font_color", cls, Text); t.SetColor("font_hover_color", cls, Colors.White); t.SetColor("font_pressed_color", cls, Gold); t.SetColor("font_disabled_color", cls, new("7d6c5e"));
            t.SetFont("font", cls, Medium);
        }
        t.SetStylebox("panel", "PanelContainer", Box(Panel, 12, Line));
        t.SetStylebox("panel", "TooltipPanel", Box(new("0d0908"), 10, Gold)); t.SetColor("font_color", "TooltipLabel", Text); t.SetFontSize("font_size", "TooltipLabel", 15);
        t.SetStylebox("panel", "PopupMenu", Box(Panel, 6, Line)); t.SetColor("font_color", "PopupMenu", Text);
        t.SetStylebox("slider", "HSlider", new StyleBoxFlat { BgColor = Line, ContentMarginTop = 2, ContentMarginBottom = 2 });
        t.SetStylebox("grabber_area", "HSlider", new StyleBoxFlat { BgColor = Gold, ContentMarginTop = 2, ContentMarginBottom = 2 });
        t.SetStylebox("grabber_area_highlight", "HSlider", new StyleBoxFlat { BgColor = Gold, ContentMarginTop = 2, ContentMarginBottom = 2 });
        t.SetConstant("separation", "VBoxContainer", 8); t.SetConstant("separation", "HBoxContainer", 8);
        return t;
    }

    public static Label Label(string text, int size = 16, Color? color = null, Font? font = null, bool wrap = false)
    {
        var l = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Pass };
        l.AddThemeFontSizeOverride("font_size", size);
        if (color is { } c) l.AddThemeColorOverride("font_color", c);
        if (font != null) l.AddThemeFontOverride("font", font);
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; l.CustomMinimumSize = new Vector2(60, 0); }
        return l;
    }
    /// <summary>A button that explains itself: when <paramref name="problem"/> is set it is disabled and says why on hover.</summary>
    public static Button Button(string text, Action press, string? problem = null, string tip = "", bool main = false)
    {
        var b = new Button { Text = text, Disabled = problem != null, TooltipText = problem == null ? tip : tip == "" ? problem : tip + "\n\n" + problem, FocusMode = Control.FocusModeEnum.All };
        b.Pressed += press;
        if (main && problem == null)
        {
            foreach (var (st, bg) in new[] { ("normal", new Color("8a3a22")), ("hover", new Color("a8482b")), ("pressed", new Color("6d2c19")) })
            { var s = Box(bg, 0, Gold); s.ContentMarginLeft = s.ContentMarginRight = 16; s.ContentMarginTop = s.ContentMarginBottom = 8; b.AddThemeStyleboxOverride(st, s); }
            b.AddThemeFontOverride("font", Semi);
        }
        return b;
    }
    public static T Add<T>(this Node parent, T child) where T : Node { parent.AddChild(child); return child; }
    public static T Grow<T>(this T c, bool x = true, bool y = false) where T : Control { if (x) c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; if (y) c.SizeFlagsVertical = Control.SizeFlags.ExpandFill; return c; }
    public static T Fill<T>(this T c) where T : Control { c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); return c; }
    public static VBoxContainer Col(int gap = 8) { var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", gap); return v; }
    public static HBoxContainer Row(int gap = 8) { var v = new HBoxContainer(); v.AddThemeConstantOverride("separation", gap); return v; }
    public static HFlowContainer Flow(int gap = 6) { var v = new HFlowContainer(); v.AddThemeConstantOverride("h_separation", gap); v.AddThemeConstantOverride("v_separation", gap); return v; }
    public static PanelContainer Card(Color? bg = null, int pad = 12, Color? border = null) { var p = new PanelContainer(); p.AddThemeStyleboxOverride("panel", Box(bg ?? Raised, pad, border ?? Line)); return p; }
    public static void Clear(this Node n) { foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); } }
    public static Control Gap(int h) => new() { CustomMinimumSize = new Vector2(0, h) };
    public static Control Swatch(Color c, int size = 16) { var p = new Panel { CustomMinimumSize = new Vector2(size, size), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddThemeStyleboxOverride("panel", Box(c, 0, new Color(0, 0, 0, .5f), 1, 2)); return p; }

    /// <summary>A labelled 0-100 bar.</summary>
    public static Control Bar(string name, double value, Color fill, string tip)
    {
        var row = Row(6); row.TooltipText = tip; row.MouseFilter = Control.MouseFilterEnum.Stop;
        row.Add(new Label { Text = name, CustomMinimumSize = new Vector2(48, 0) }).AddThemeFontSizeOverride("font_size", 14);
        var bar = row.Add(new ProgressBar { Value = value, ShowPercentage = false, CustomMinimumSize = new Vector2(40, 8), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Pass }).Grow();
        bar.AddThemeStyleboxOverride("background", Box(Ink, 0, null, 0, 2)); bar.AddThemeStyleboxOverride("fill", Box(fill, 0, null, 0, 2));
        var n = row.Add(Label($"{value:0}", 14, Text, Semi)); n.CustomMinimumSize = new Vector2(24, 0); n.HorizontalAlignment = HorizontalAlignment.Right;
        return row;
    }

    public static string Cost(Price p)
    {
        var parts = new List<string>();
        if (p.Credits > 0) parts.Add($"{p.Credits:0} credits"); if (p.Helium > 0) parts.Add($"{p.Helium:0} helium-3"); if (p.Influence > 0) parts.Add($"{p.Influence:0} influence");
        return parts.Count == 0 ? "free" : string.Join(", ", parts);
    }

    /// <summary>Simple placeholder emblems, drawn from shapes so they can be replaced by real art later.</summary>
    public static void DrawSigil(CanvasItem c, HouseId h, Vector2 at, float r, Color color)
    {
        Vector2 P(double a, double d) => at + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (float)d * r;
        void Poly(params (double X, double Y)[] pts) => c.DrawColoredPolygon(pts.Select(p => at + new Vector2((float)p.X, (float)p.Y) * r).ToArray(), color);
        switch (h)
        {
            case HouseId.Augustus:
                for (int i = 0; i < 11; i++) { double a = Math.PI / 2 + (i + .5) * Math.Tau / 11; c.DrawColoredPolygon([P(a - .3, .55), P(a, 1), P(a + .3, .55)], color); }
                c.DrawArc(at, r * .56f, 0, Mathf.Tau, 28, color, r * .13f, true);
                Poly((-.3, -.22), (.3, -.22), (.17, .3), (0, .42), (-.17, .3));
                break;
            case HouseId.Bellona:
                Poly((0, -.75), (.2, -.5), (.16, -.2), (.2, .45), (0, .95), (-.2, .45), (-.16, -.2), (-.2, -.5));
                Poly((.2, -.3), (1, -.75), (.92, -.2), (.7, .12), (.45, .3), (.2, .3)); Poly((-.2, -.3), (-.2, .3), (-.45, .3), (-.7, .12), (-.92, -.2), (-1, -.75));
                break;
            case HouseId.Julii:
                c.DrawCircle(at, r * .42f, color, true, -1, true);
                for (int i = 0; i < 12; i++) { double a = i * Math.Tau / 12, w = .12, len = i % 2 == 0 ? 1 : .8; c.DrawColoredPolygon([P(a - w * 1.5, .54), P(a, len), P(a + w * 1.5, .54)], color); }
                break;
            default:
            {
                var pts = new List<Vector2>();
                for (int i = 0; i <= 20; i++) pts.Add(P(-Math.PI * .72 + i * Math.PI * 1.44 / 20 + Math.PI, .9));
                for (int i = 20; i >= 0; i--) { double a = -Math.PI * .62 + i * Math.PI * 1.24 / 20 + Math.PI; pts.Add(P(a, .72) + new Vector2(r * .3f, 0)); }
                c.DrawPolyline([.. pts, pts[0]], color, Math.Max(1.5f, r * .1f), true);
                c.DrawCircle(at + new Vector2(r * .35f, 0), r * .14f, color, true, -1, true);
                break;
            }
        }
    }
}

public partial class Sigil : Control
{
    public HouseId House; public Color Tint;
    public Sigil() { }
    public Sigil(HouseId h, int size) { House = h; Tint = Ui.Of(h); CustomMinimumSize = new Vector2(size, size); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw() => Ui.DrawSigil(this, House, Size / 2, Math.Min(Size.X, Size.Y) * .46f, Tint);
}
