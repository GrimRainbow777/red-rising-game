using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public enum Look { Normal, Primary, Ghost, Danger }

/// <summary>
/// The building blocks every panel and window is made of. Spacing follows steps of 4. Panels are graphite plates with a thin white frame and square corners,
/// a band of ticks runs under every heading, whatever is chosen lies on a silver plate, and only one Primary button is shown at a time in any panel.
/// </summary>
public static class Kit
{
    // ------------------------------------------------------------ theme

    static readonly Dictionary<Color, Theme> themes = []; static readonly Dictionary<(string, Color), StyleBox> shared = []; static readonly Dictionary<(Look, Color), (List<(string Name, StyleBox Box)> Boxes, List<(string Name, Color Tint)> Colors)> looks = [];
    /// <summary>A box that all buttons of one kind use together, made once for each accent. The panels are rebuilt after every click, and making hundreds of boxes each time costs a good part of that. Nobody may change one of them.</summary>
    public static StyleBox Shared(string name, Func<StyleBox> make) => shared.TryGetValue((name, Ui.Accent), out var s) ? s : shared[(name, Ui.Accent)] = make();

    /// <summary>The theme for the accent of the moment.</summary>
    public static Theme MakeTheme()
    {
        if (themes.TryGetValue(Ui.Accent, out var t)) return t; t = themes[Ui.Accent] = new Theme { DefaultFont = Ui.Body, DefaultFontSize = 16 };
        t.SetColor("font_color", "Label", Ui.Text);
        foreach (var cls in new[] { "Button", "OptionButton" })
        {
            Paint(Look.Normal, (n, s) => t.SetStylebox(n, cls, s), (n, c) => t.SetColor(n, cls, c)); t.SetFont("font", cls, Ui.Medium); t.SetConstant("h_separation", cls, 8);
        }
        t.SetStylebox("panel", "PanelContainer", Glass());
        // The shadow is part of the tooltip's window. It has to stay smaller than the 10 pixels between a tooltip and the mouse, or the tooltip swallows the next click.
        var tip = Ui.Box(Ui.Silver); tip.ContentMarginLeft = tip.ContentMarginRight = 14; tip.ContentMarginTop = tip.ContentMarginBottom = 10; tip.ShadowColor = new(0, 0, 0, .5f); tip.ShadowSize = 8;
        t.SetStylebox("panel", "TooltipPanel", tip); t.SetColor("font_color", "TooltipLabel", Ui.Onyx); t.SetFontSize("font_size", "TooltipLabel", 15);
        foreach (var (n, c, h) in new[] { ("slider", Ui.Line, 1), ("grabber_area", Ui.Accent, 1), ("grabber_area_highlight", Ui.Accent, 1) }) { var s = Ui.Box(c); s.ContentMarginTop = s.ContentMarginBottom = h; t.SetStylebox(n, "HSlider", s); }
        foreach (var bar in new[] { "VScrollBar", "HScrollBar" })
        {
            var track = Ui.Box(Colors.Transparent); track.ContentMarginLeft = track.ContentMarginRight = 3; t.SetStylebox("scroll", bar, track);
            t.SetStylebox("grabber", bar, Ui.Box(Ui.Line)); t.SetStylebox("grabber_highlight", bar, Ui.Box(Ui.Mute)); t.SetStylebox("grabber_pressed", bar, Ui.Box(Ui.Silver));
        }
        t.SetConstant("separation", "VBoxContainer", 8); t.SetConstant("separation", "HBoxContainer", 8);
        return t;
    }

    /// <summary>The graphite plate that floats over the map, in its thin white frame.</summary>
    public static StyleBoxFlat Glass(int pad = 16) => Ui.Box(Ui.Glass, pad, Ui.Line);
    /// <summary>The plate of windows and dialogs. Nothing shines through it, and it lifts off whatever lies below.</summary>
    public static StyleBoxFlat Slab(int pad = 0) { var s = Ui.Box(Ui.Panel, pad, new Color(1, 1, 1, .42f)); s.ShadowColor = new(0, 0, 0, .55f); s.ShadowSize = 28; return s; }

    static void Paint(Look look, Action<string, StyleBox> box, Action<string, Color> color)
    {
        StyleBoxFlat B(Color bg, Color? line) { var s = Ui.Box(bg, 0, line); s.ContentMarginLeft = s.ContentMarginRight = 14; s.ContentMarginTop = s.ContentMarginBottom = 7; return s; }
        var clear = Colors.Transparent; var a = Ui.Accent; static Color White(float alpha) => new(1, 1, 1, alpha);
        var (n, h, p, line, over, text) = look switch
        {
            Look.Primary => (a, a.Lightened(.22f), a.Darkened(.15f), (Color?)null, (Color?)null, Ui.Onyx),
            Look.Ghost => (clear, White(.09f), White(.16f), null, null, Ui.Dim),
            Look.Danger => (new Color(Ui.Bad, .08f), new Color(Ui.Bad, .22f), new Color(Ui.Bad, .32f), new Color(Ui.Bad, .5f), Ui.Bad, new Color("ffb9ad")),
            _ => (White(.04f), White(.13f), White(.2f), Ui.Line, White(.75f), Ui.Text),
        };
        box("normal", B(n, line)); box("hover", B(h, over)); box("pressed", B(p, over)); box("hover_pressed", B(p, over));
        box("disabled", B(clear, look == Look.Ghost ? null : Ui.Faint)); var f = Ui.Box(clear, 0, Ui.Text); f.DrawCenter = false; f.SetExpandMarginAll(3); box("focus", f);
        color("font_color", text); color("font_hover_color", look == Look.Ghost ? Ui.Text : text); color("font_pressed_color", text); color("font_focus_color", text); color("font_hover_pressed_color", text); color("font_disabled_color", Ui.Mute);
        color("icon_normal_color", text); color("icon_hover_color", look == Look.Ghost ? Ui.Text : text); color("icon_pressed_color", text); color("icon_focus_color", text); color("icon_hover_pressed_color", text); color("icon_disabled_color", Ui.Mute);
    }

    // ------------------------------------------------------------ text and layout

    public static T Add<T>(this Node parent, T child) where T : Node { parent.AddChild(child); return child; }
    public static T Grow<T>(this T c, bool x = true, bool y = false) where T : Control { if (x) c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; if (y) c.SizeFlagsVertical = Control.SizeFlags.ExpandFill; return c; }
    public static T Mid<T>(this T c) where T : Control { c.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; return c; }
    public static T Fill<T>(this T c) where T : Control { c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); return c; }
    /// <summary>Lets the mouse through, so that a decoration never swallows a click meant for the map or a button behind it.</summary>
    public static T Quiet<T>(this T c) where T : Control { c.MouseFilter = Control.MouseFilterEnum.Ignore; return c; }
    public static T Tip<T>(this T c, string tip) where T : Control { c.TooltipText = tip; if (c.MouseFilter == Control.MouseFilterEnum.Ignore) c.MouseFilter = Control.MouseFilterEnum.Pass; return c; }
    public static T Min<T>(this T c, float w, float h = 0) where T : Control { c.CustomMinimumSize = new(w, h); return c; }
    public static void Clear(this Node n) { foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); } }
    public static VBoxContainer Col(int gap = 8) { var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", gap); return v.Pass(); }
    public static HBoxContainer Row(int gap = 8) { var v = new HBoxContainer(); v.AddThemeConstantOverride("separation", gap); return v.Pass(); }
    public static HFlowContainer Flow(int gap = 6) { var v = new HFlowContainer(); v.AddThemeConstantOverride("h_separation", gap); v.AddThemeConstantOverride("v_separation", gap); return v.Pass(); }
    static T Pass<T>(this T c) where T : Control { c.MouseFilter = Control.MouseFilterEnum.Pass; return c; }
    public static MarginContainer Pad(int l, int t, int r, int b) { var m = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Pass }; m.AddThemeConstantOverride("margin_left", l); m.AddThemeConstantOverride("margin_top", t); m.AddThemeConstantOverride("margin_right", r); m.AddThemeConstantOverride("margin_bottom", b); return m; }
    public static Control Gap(int h) => new Control { CustomMinimumSize = new(0, h) }.Quiet();
    public static Control Spring() => new Control().Quiet().Grow();
    public static Control Rule(Color? c = null) => new ColorRect { Color = c ?? Ui.Faint, CustomMinimumSize = new(0, 1) }.Quiet();

    public static Label Label(string text, int size = 16, Color? color = null, Font? font = null, bool wrap = false)
    {
        var l = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Pass, VerticalAlignment = VerticalAlignment.Center };
        l.AddThemeFontSizeOverride("font_size", size); if (color is { } c) l.AddThemeColorOverride("font_color", c); if (font != null) l.AddThemeFontOverride("font", font);
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.Grow().Min(60); }
        return l;
    }
    /// <summary>The heading of a group, in the lettering of the Golds, over a band of ticks that runs to the edge.</summary>
    public static Control Heading(string text, string icon = "")
    {
        var c = Col(6); var r = c.Add(Row(8)); if (icon != "") r.Add(Icon(icon, 16)); r.Add(Label(text, 13, Ui.Text, Ui.Head)); c.Add(Ticks()); return c.Grow();
    }
    static ImageTexture? comb;
    /// <summary>The band of short upright ticks that runs under the titles of the books.</summary>
    public static Control Ticks(int high = 5, Color? tint = null)
    {
        if (comb == null) { var i = Image.CreateEmpty(4, 1, false, Image.Format.Rgba8); i.Fill(new(1, 1, 1, 0)); i.SetPixel(0, 0, Colors.White); comb = ImageTexture.CreateFromImage(i); }
        return new TextureRect { Texture = comb, StretchMode = TextureRect.StretchModeEnum.Tile, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, SelfModulate = tint ?? new(1, 1, 1, .42f), CustomMinimumSize = new(0, high) }.Quiet().Grow();
    }
    public static TextureRect Icon(string name, int size = 18, Color? tint = null) => Picture(Ui.Icon(name), size, tint);
    public static TextureRect Picture(Texture2D t, int size, Color? tint = null) => new TextureRect
    {
        Texture = t, SelfModulate = tint ?? Ui.Dim, CustomMinimumSize = new(size, size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
    }.Quiet().Mid();

    /// <summary>A flat card on a panel. An accent color draws a thin line along its left edge.</summary>
    public static PanelContainer Card(out VBoxContainer body, int pad = 12, Color? edge = null, Color? bg = null, int gap = 6)
    {
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Pass };
        p.AddThemeStyleboxOverride("panel", Shared($"card {bg?.ToRgba32()} {edge?.ToRgba32()} {pad}", () => { var s = Ui.Box(bg ?? Ui.Raised, pad); if (edge is { } e) { s.BorderColor = e; s.BorderWidthLeft = 3; } return s; })); body = p.Add(Col(gap)); return p;
    }
    /// <summary>The crest of a House. Small ones are a plain shield in its color.</summary>
    public static Control Badge(HouseId h, int size) => size < 38 ? new Shield { House = h }.Min(size, size).Mid().Quiet() : Picture(Ui.Crest(h), size, Colors.White);
    public static Control Badge(string icon, Color tint, int size) => new Disc { Picture = Ui.Icon(icon), Tint = tint }.Min(size, size).Mid().Quiet();

    // ------------------------------------------------------------ buttons

    /// <summary>A button that explains itself: when <paramref name="problem"/> is set it is disabled and says why on hover.</summary>
    public static RichButton Button(string text, Action press, string? problem = null, string tip = "", Look look = Look.Normal, string icon = "")
    {
        var b = new RichButton { Text = text, Disabled = problem != null, TooltipText = Explain(tip, problem) };
        if (icon != "") { b.Icon = Ui.Icon(icon); b.AddThemeConstantOverride("icon_max_width", 18); }
        b.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps; b.Pressed += press; Style(b, look);
        return b;
    }
    /// <summary>Whoever wants to change a box of such a button takes a Duplicate of it first.</summary>
    public static void Style(Button b, Look look)
    {
        if (look == Look.Normal) return; if (!looks.TryGetValue((look, Ui.Accent), out var l)) { l = looks[(look, Ui.Accent)] = ([], []); Paint(look, (n, s) => l.Boxes.Add((n, s)), (n, c) => l.Colors.Add((n, c))); }
        foreach (var (n, s) in l.Boxes) b.AddThemeStyleboxOverride(n, s); foreach (var (n, c) in l.Colors) b.AddThemeColorOverride(n, c); if (look == Look.Primary) b.AddThemeFontOverride("font", Ui.Semi);
    }
    static string Explain(string tip, string? problem) => problem == null ? tip : (tip == "" ? "" : tip + "\n") + "!" + problem;
    public static RichButton IconButton(string icon, Action press, string tip, int size = 36, string? problem = null, bool lit = false)
    {
        var b = Button("", press, problem, tip, Look.Ghost, icon); b.CustomMinimumSize = new(size, size); b.IconAlignment = HorizontalAlignment.Center; b.AddThemeConstantOverride("icon_max_width", size * 6 / 10);
        foreach (var s in States) b.AddThemeStyleboxOverride(s, Shared($"icon {s} {lit}", () => { var x = (StyleBoxFlat)b.GetThemeStylebox(s).Duplicate(); x.SetContentMarginAll(2); if (lit && s != "disabled") { x.BgColor = Ui.Silver; } return x; }));
        if (lit) { b.AddThemeColorOverride("icon_normal_color", Ui.Onyx); b.AddThemeColorOverride("icon_hover_color", Ui.Onyx); }
        return b;
    }
    public static readonly string[] States = ["normal", "hover", "pressed", "disabled"];
    /// <summary>A row of buttons of which one is chosen.</summary>
    public static Control Choice<T>(IEnumerable<(T Value, string Name, string Tip)> items, T chosen, Action<T> pick, string? problem = null, int font = 15)
    {
        var frame = new PanelContainer(); frame.AddThemeStyleboxOverride("panel", Shared("choice", () => Ui.Box(new Color(0, 0, 0, .35f), 1, Ui.Line))); var row = frame.Add(Row(0)); bool first = true;
        foreach (var (value, name, tip) in items)
        {
            bool on = EqualityComparer<T>.Default.Equals(value, chosen), wall = !first; first = false; var b = row.Add(Button(name, () => pick(value), problem, tip, Look.Ghost)).Grow(); b.AddThemeFontSizeOverride("font_size", font);
            foreach (var s in States) b.AddThemeStyleboxOverride(s, Shared($"choice {s} {on} {wall}", () => { var x = Ui.Box(on ? Ui.Silver : s == "hover" ? new Color(1, 1, 1, .1f) : Colors.Transparent, 0, Ui.Line, 0); x.BorderWidthLeft = wall && !on ? 1 : 0; x.ContentMarginLeft = x.ContentMarginRight = 8; x.ContentMarginTop = x.ContentMarginBottom = 6; return x; }));
            if (on) { b.AddThemeFontOverride("font", Ui.Semi); foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_disabled_color" }) b.AddThemeColorOverride(c, Ui.Onyx); }
        }
        return frame;
    }

    /// <summary>
    /// The standard row for one thing a player can order: icon, name, what it does, and its price as chips on the right.
    /// It is disabled with the reason written on it whenever the rules refuse the order.
    /// </summary>
    public static ActionRow Action(GameScreen g, string icon, string title, string effect, Order o, string tip = "", Color? tint = null) => new(icon, title, effect, Balance.PriceOf(g.V.Me, o), g.Why(o), tip, () => g.Give(o), g, tint);

    /// <summary>Prices as small icon and number pairs. What the player cannot pay is red.</summary>
    public static Control Cost(Price p, GameScreen? g = null, int size = 15)
    {
        var r = Row(8).Quiet(); var left = g == null ? default : Checker.Left(g.V, g.Orders);
        void C(string icon, double n, double have, string name) { if (n <= 0) return; bool poor = g != null && n > have + 1e-6; var x = r.Add(Row(3).Quiet()); x.Add(Icon(icon, size, poor ? Ui.Bad : Ui.Dim)); x.Add(Label($"{n:0}", size, poor ? Ui.Bad : Ui.Text, Ui.CondSemi)).Quiet(); }
        C("credits", p.Credits, left.Credits, "credits"); C("helium", p.Helium, left.Helium, "helium-3"); C("influence", p.Influence, left.Influence, "influence"); C("command", p.Command, left.Command, "command");
        return r;
    }
    public static string CostText(Price p)
    {
        var parts = new List<string>(); void P(double n, string one, string many) { if (n > 0) parts.Add($"{n:0} {(n == 1 ? one : many)}"); }
        P(p.Credits, "credit", "credits"); P(p.Helium, "helium-3", "helium-3"); P(p.Influence, "influence", "influence"); P(p.Command, "command", "commands"); return parts.Count == 0 ? "Free" : string.Join(", ", parts);
    }

    /// <summary>A number with an icon and a small caption.</summary>
    public static Control Stat(string icon, string value, string caption, string tip = "", Color? tint = null)
    {
        var r = Row(8).Tip(tip); r.Add(Icon(icon, 20, tint)); var c = r.Add(Col(-3)); c.Add(Label(value, 19, Ui.Text, Ui.CondBold)); c.Add(Label(caption, 13, Ui.Dim, Ui.Cond)); return r;
    }

    /// <summary>Fades and slides a control into place.</summary>
    public static T Appear<T>(this T c, float seconds = .16f) where T : Control { c.Modulate = new(1, 1, 1, 0); c.TreeEntered += Go; if (c.IsInsideTree()) Go(); return c; void Go() { c.TreeEntered -= Go; c.CreateTween().TweenProperty(c, "modulate:a", 1f, seconds).SetEase(Tween.EaseType.Out); } }
}

/// <summary>A button whose tooltip has a bright first line, plain text below it, and lines starting with "!" as reasons why not.</summary>
public partial class RichButton : Button
{
    public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text);
    /// <summary>A click leaves no keyboard focus behind, so that Enter afterwards still means "end the turn" and not "press this again". A second click that has already begun keeps it, or it would be lost.</summary>
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: false }) Callable.From(() => { if (IsInstanceValid(this) && HasFocus() && !IsPressed()) ReleaseFocus(); }).CallDeferred(); }
}
/// <summary>Any row or panel that needs the same tooltip as the buttons.</summary>
public partial class RichBox : MarginContainer { public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text); }
public static class RichTip
{
    public static Control Make(string text)
    {
        // Godot asks even where there is nothing to say, and would show an empty box.
        if (text == "") return null!;
        var col = Kit.Col(4); bool first = true;
        // A name of the books stands in the letters of its charts, over a band of ticks.
        if (text[0] == '^') { int end = text.IndexOf('\n'); if (end < 0) end = text.Length; col.Add(Kit.Label(text[1..end], 16, Ui.Text, Ui.Title)); col.Add(Kit.Ticks(5, new(Ui.Onyx, .55f))); text = text[end..]; first = false; }
        foreach (var line in text.Split('\n').Where(l => l.Trim() != ""))
        {
            bool no = line.StartsWith('!'); var l = Kit.Label(no ? line[1..] : line, first && !no ? 16 : 15, no ? Ui.Bad : first ? Ui.Text : Ui.Dim, first && !no ? Ui.Semi : Ui.Body);
            float w = l.GetThemeFont("font").GetStringSize(l.Text, fontSize: 16).X; if (w > 330) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(330, 0); }
            col.Add(l); first = false;
        }
        return Etch(col);
    }
    /// <summary>Tooltips lie on silver. Whatever was made for a dark plate gets its words, lines and icons in black or in a dark tone of its hue.</summary>
    public static T Etch<T>(T on) where T : Control
    {
        switch (on as Control)
        {
            case Label l: l.AddThemeColorOverride("font_color", l.HasThemeColorOverride("font_color") ? Dark(l.GetThemeColor("font_color")) : Ui.Onyx); break;
            case TextureRect t when t.SelfModulate != Colors.White: t.SelfModulate = Dark(t.SelfModulate); break;   // pure white is a picture in its own colors
            case ColorRect r: r.Color = Dark(r.Color); break;
        }
        foreach (var c in on.GetChildren().OfType<Control>()) Etch(c); return on;
    }
    static Color Dark(Color c)
    {
        float l = c.Luminance; if (c.S < .12f) return l > .8f ? new(Ui.Onyx, c.A) : new(new Color("3c3e43"), c.A);
        var d = Color.FromHsv(c.H, Math.Min(1, c.S * 1.35f + .1f), c.V, c.A); float k = Math.Min(1, .3f / Math.Max(.01f, d.Luminance)); return new(d.R * k, d.G * k, d.B * k, c.A);
    }
}

/// <summary>See Kit.Action.</summary>
public partial class ActionRow : RichButton
{
    public ActionRow() { }
    /// <summary>What the row was made of, for a panel that sets its rows in another way.</summary>
    public readonly (string Icon, string Title, string Effect, Price Price, string? Problem, Color? Tint, Action? Press) Made;
    public ActionRow(string icon, string title, string effect, Price price, string? problem, string tip, Action press, GameScreen? g, Color? tint = null)
    {
        // The reason why not takes the place of the effect on the row, so the tooltip has to name the effect.
        Disabled = problem != null; TooltipText = title + (problem == null || effect == "" ? "" : "\n" + effect.Replace("\n", ", ").TrimEnd('.') + ".") + (tip == "" ? "" : "\n" + tip) + "\nCost: " + Kit.CostText(price) + (problem == null ? "" : "\n!" + problem); Pressed += press; Made = (icon, title, effect, price, problem, tint, press);
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared("action " + s, () => Ui.Box(new Color(1, 1, 1, s switch { "hover" => .1f, "pressed" => .16f, "disabled" => 0, _ => .045f }), 0, s is "hover" or "pressed" ? Ui.Accent : s == "disabled" ? new(1, 1, 1, .07f) : Ui.Faint)));
        var pad = this.Add(Kit.Pad(10, 6, 10, 6).Quiet()).Fill(); var row = pad.Add(Kit.Row(10).Quiet());
        row.Add(Kit.Icon(icon, 22, problem != null ? Ui.Mute : tint ?? Ui.Accent)); var col = row.Add(Kit.Col(-2).Quiet()).Grow().Mid();
        col.Add(Kit.Label(title, 16, problem != null ? Ui.Dim : Ui.Text, Ui.Medium)).Quiet(); string sub = problem ?? effect;
        if (sub != "") { var l = col.Add(Kit.Label(sub, 14, Ui.Dim, wrap: true)).Quiet(); l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.MaxLinesVisible = 2; }
        row.Add(Kit.Cost(price, g)).Mid(); this.pad = pad; pad.MinimumSizeChanged += Fit; Fit();
    }
    readonly MarginContainer? pad;
    void Fit() { if (pad != null) CustomMinimumSize = new(0, Math.Max(44, pad.GetCombinedMinimumSize().Y)); }
}

/// <summary>A dark disc with a ring and a picture in one color.</summary>
public partial class Disc : Control
{
    public Texture2D? Picture; public Color Tint = Colors.White;
    public Disc() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    public override void _Draw()
    {
        float r = Math.Min(Size.X, Size.Y) / 2; var c = Size / 2; DrawCircle(c, r, Ui.Onyx, true, -1, true); DrawArc(c, r - 1, 0, Mathf.Tau, 48, Tint, Math.Max(1.3f, r * .06f), true);
        if (Picture != null) { float s = r * 1.24f; DrawTextureRect(Picture, new Rect2(c - new Vector2(s, s) / 2, new(s, s)), false, Tint); }
    }
}

/// <summary>
/// The sign under which the Society speaks: a pyramid in a double ring, with three stepped bars on either side for wings. The tip of the pyramid is the metal of whoever is shown.
/// The wings can count something from the tip of the left one to the tip of the right one: what has passed is a solid bar, and what is to come is one upright tick for each step.
/// It is drawn around the middle of the control, however small that is, and nothing of it takes the mouse.
/// </summary>
public partial class Wings : Control
{
    // One shader draws all of it, so that every slanted edge is clean at any size. Lengths are in units of which the ring has 36.
    static readonly Shader look = new() { Code = """
        shader_type canvas_item;
        uniform vec2 room; uniform float unit; uniform vec4 ink : source_color; uniform vec4 lit : source_color; uniform vec4 back : source_color; uniform float share; uniform float steps; uniform float dim;
        uniform float reach; const float R = 36.0, GAP = 6.0;
        float in_(float far, float px) { return 1.0 - smoothstep(-px, px, far); }
        float seg(vec2 p, vec2 a, vec2 b) { vec2 n = normalize(vec2(b.y - a.y, a.x - b.x)); return dot(p - a, n); }
        void fragment() {
            vec2 p = (UV - 0.5) * room / unit; float px = 0.55 * fwidth(p.x), d = length(p), x = abs(p.x); vec4 c = vec4(ink.rgb, 0.0);
            // The wings: three bars whose inner ends follow the ring and whose outer ends are cut like feathers.
            float root = R + GAP, span = reach, t = p.x < 0.0 ? 0.5 - 0.5 * (x - root) / span : 0.5 + 0.5 * (x - root) / span; float wing = 0.0;
            for (int i = 0; i < 3; i++) { float y = p.y + 16.2 - 9.8 * float(i), tip = root + span * (1.0 - 0.2 * float(i)) - y * 1.15; wing = max(wing, min(min(smoothstep(-px, px, y), smoothstep(-px, px, 3.4 - y)), smoothstep(-px, px, tip - x))); }
            wing *= smoothstep(-px, px, d - root);
            if (wing > 0.0) {
                float past = in_((t - share) * 2.0 * span, px), tick = dim * 0.62;
                if (steps > 0.5) { float w = 2.0 * span / steps, near = abs(fract(t * steps) - 0.5) * w; tick = dim * (0.30 + 0.70 * in_(near - 0.55, px)); }
                c = vec4(mix(ink.rgb, lit.rgb, past), wing * max(past * lit.a, tick * (1.0 - past)));
            }
            // The disc, a strong ring and a fine one inside it.
            float disc = in_(d - R, px); c = mix(c, vec4(back.rgb, 1.0), disc * back.a); if (back.a < 0.01 && disc > 0.0) c = mix(c, vec4(ink.rgb, 0.0), disc);
            float line = max(in_(abs(d - R + 1.15) - 1.15, px), 0.42 * in_(abs(d - R + 4.6) - 0.38, px));
            // The pyramid. Its uppermost stone stands apart.
            vec2 q = vec2(x, p.y); float edge = max(seg(q, vec2(0.0, -27.6), vec2(24.4, 14.8)), p.y - 14.8), cap = -14.6, wide = 2.15;
            float body = max(in_(abs(edge + wide * 0.5) - wide * 0.5, px) * smoothstep(-px, px, p.y - cap - 1.3), in_(max(edge, abs(p.y - cap - 2.2) - 0.9), px));
            float tip = in_(max(edge, p.y - cap + 1.3), px); line = max(line, body);
            c = mix(c, vec4(ink.rgb, 1.0), line * ink.a); c = mix(c, vec4(lit.rgb, 1.0), tip * lit.a); COLOR = c;
        }
        """ };
    public Color Ink = Ui.Text, Lit = Ui.Accent, Back = Ui.Onyx, Tone = Ui.Dim; public string Text = "", Under = "";
    /// <summary>How much of the wings is lit, from 0 to 1. With Steps the rest is that many ticks, and without it a dim bar. Faint is how much of the rest is seen.</summary>
    public float Share = 1; public int Steps; public float Faint = .5f; public float Radius = 36, Reach = 94;
    /// <summary>How far the longest bars reach from the middle, for a radius.</summary>
    public static float Span(float radius, float reach = 94) => radius / 36 * (42 + reach);
    ShaderMaterial? skin; ColorRect? face;
    public override void _Ready() { skin = new() { Shader = look }; face = this.Add(new ColorRect { Material = skin, ShowBehindParent = true }).Quiet(); Resized += Fit; Fit(); }
    void Fit() { float k = Radius / 36; var room = new Vector2(2 * (44 + Reach), 76) * k; (face!.Size, face.Position) = (room, (Size - room) / 2); skin!.SetShaderParameter("room", room); skin.SetShaderParameter("unit", k); skin.SetShaderParameter("reach", Reach); Paint(); }
    /// <summary>Takes over colors and numbers that have changed.</summary>
    public void Paint()
    {
        if (skin == null) return; skin.SetShaderParameter("ink", Ink); skin.SetShaderParameter("lit", Lit); skin.SetShaderParameter("back", Back); skin.SetShaderParameter("share", Share); skin.SetShaderParameter("dim", Faint);
        int n = Steps; while (n > 0 && Radius / 36 * 2 * Reach / n < 3.6f) n /= 2; skin.SetShaderParameter("steps", (float)n); QueueRedraw();   // in a long match one tick stands for several turns
    }
    public override void _Draw()
    {
        float k = Radius / 36; var c = Size / 2;
        void Say(string s, Font f, float size, float y, Color tint) { int n = (int)MathF.Round(size * k); if (s != "") DrawString(f, new(c.X - f.GetStringSize(s, fontSize: n).X / 2, c.Y + y * k), s, fontSize: n, modulate: tint); }
        Say(Text, Ui.CondBold, Text.Length > 2 ? 16.5f : 20, 10.4f, Ink); Say(Under, Ui.CondSemi, 12, 27.2f, Tone);
    }
}

/// <summary>A small shield in the color of a House with its charge.</summary>
public partial class Shield : Control
{
    public HouseId House;
    public Shield() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    public override void _Draw() => Paint(this, House, Size / 2, Math.Min(Size.X, Size.Y));
    /// <summary>Draws it anywhere, as high as size, with a thin dark edge that lifts it from any ground.</summary>
    public static void Paint(CanvasItem on, HouseId h, Vector2 mid, float size, float alpha = 1)
    {
        void Put(Texture2D t, float s, float up, Color c) => on.DrawTextureRect(t, new Rect2(mid - new Vector2(s, s) / 2 - new Vector2(0, up), new(s, s)), false, c with { A = c.A * alpha });
        var (wide, drop) = Fit(h); const float field = .85f, side = field * .934f, top = field * .402f + .02f;
        Put(Ui.Shield, size, 0, Ui.Onyx); Put(Ui.Shield, size * .92f, size * .012f, Colors.White); Put(Ui.Shield, size * field, size * .02f, Ui.Of(h)); Put(Ui.Small(h), size * side * wide, size * (top - side * drop), Ui.Charge(h));
    }
    /// <summary>The largest place for each charge in a triangle on its point, measured for each of them because wings, rays and horns end at different heights: how wide it is and how far its middle lies below the upper edge, both as parts of that edge.</summary>
    public static (float Wide, float Drop) Fit(HouseId h) => h switch { HouseId.Augustus => (.65f, .338f), HouseId.Bellona => (.73f, .350f), HouseId.Julii => (.625f, .335f), HouseId.Lune => (.60f, .322f), HouseId.Telemanus => (.59f, .318f), _ => (.56f, .300f) };
}

/// <summary>A slim bar from 0 to 100, with optional marks where something changes.</summary>
public partial class Meter : Control
{
    public double Value; public Color Fill = Colors.White; public double[] Marks = [];
    public Meter() { }
    public Meter(double value, Color fill, int height = 6, params double[] marks) { Value = value; Fill = fill; Marks = marks; CustomMinimumSize = new(30, height); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Pass; }
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new(.55f, .56f, .58f, .3f)); float w = Size.X * (float)Math.Clamp(Value / 100, 0, 1); if (w > .5f) DrawRect(new Rect2(0, 0, w, Size.Y), Fill);
        foreach (var m in Marks) DrawRect(new Rect2(Size.X * (float)m / 100, 0, 1, Size.Y), new(1, 1, 1, .55f));
    }
}
