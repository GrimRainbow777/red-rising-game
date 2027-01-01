using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The first thing the player sees: the sun comes up over a silver world, exactly behind the tip of the pyramid of the fourteen Colors, of which only the lowest one is red.
/// Its base line runs through the whole window. The name of the game stands below it, and under that the ways into the game, one column for each.
/// </summary>
public partial class TitlePage : MenuPage
{
    const int Span = 1116; SaveInfo? last; readonly bool fresh = Teach.Fresh; readonly List<Door> doors = []; Letters name = null!; Control rail = null!, ways = null!; float mark = -1; int at = 0; Tween? slide;

    public override bool Pyramid => true;
    /// <summary>The upper edge of the planet runs through the tip of the pyramid, and its lower half lies below the window.</summary>
    public override Rect2 Sky(Vector2 size) { float d = size.Y * 1.56f; return new((size.X - d) / 2, MenuSky.Tip(size) + d * MenuSky.Globe - d / 2, d, d); }
    public override float Night => 0;
    public override void Back() { }
    public override void Enter() { if (last != null) Continue(); else if (fresh) Learn(); else New(); }

    public override void _Ready()
    {
        // A finished match has nothing left to continue.
        var saves = LocalMatch.Saves(); last = saves.Find(s => s.Problem == null && !s.Over); int kept = saves.Count;
        name = this.Add(new Letters { Sheet = Menu.Sheet }).Fill(); Menu.Sheet.Moved += Follow; TreeExiting += () => Menu.Sheet.Moved -= Follow;
        ways = this.Add(new Control()).Fill().Quiet(); var column = ways.Add(Kit.Col(0)).Quiet(); column.SetAnchorsPreset(LayoutPreset.CenterTop); column.GrowHorizontal = GrowDirection.Both; column.CustomMinimumSize = new(Span, 0);
        rail = column.Add(new Control()).Min(0, 26).Quiet(); rail.Draw += Rail; var row = column.Add(Kit.Row(0)).Quiet();
        if (last is { } s) Way(row, "Continue", Continue, [[($"House {Lore.Of(Player(s.Config!)).Name}", Ui.Ink(Player(s.Config!))), ($"{(s.Lesson != null ? ", tutorial" : "")}, {TurnOf(s)}", Ui.Text)], [($"{Lore.NameOf(s.Config!.Map)}, {When(s.When).Replace("Today", "today").Replace("Yesterday", "yesterday")}", Ui.Dim)]]);
        if (fresh) First(row);
        Way(row, "New match", New, [[("Choose a House, a map and rivals", Ui.Dim)]]);
        Way(row, "Load", () => Menu.Go(new LoadPage()), [[(kept == 0 ? "No saved matches yet" : kept == 1 ? "1 saved match" : $"{kept} saved matches", Ui.Dim)]]);
        if (!fresh) First(row);
        column.Add(Kit.Gap(14)); var side = column.Add(Kit.Row(6)).Quiet(); side.Alignment = BoxContainer.AlignmentMode.Center;
        void Small(string text, Action press, string note = "") => side.Add(new Aside(text, press, note));
        Small("How to play", () => Menu.Go(new HowToPage())); Small("Credits", () => Menu.Go(new CreditsPage()));
        var screen = side.Add(new Aside("Full screen", Main.ToggleFullScreen, "F11")); var window = GetWindow(); void Turn() => screen.Word = Settings.Full ? "Window" : "Full screen"; Turn(); window.SizeChanged += Turn; TreeExiting += () => window.SizeChanged -= Turn;   // the button says what a press brings, as in the menu of the match
        Aside graphics = null!; graphics = side.Add(new Aside("Graphics", () => { Settings.Level = Settings.Level == Quality.Low ? Quality.High : Settings.Level - 1; Say(); }, "Medium")); Say(); Small("Sound", () => Menu.Go(new SoundPage())); Small("Mouse and view", () => Menu.Go(new MousePage())); Small("Quit", Main.Quit);
        void Say() { var now = Settings.Graphics.First(x => x.Level == Settings.Level); graphics.Note = now.Name; graphics.TooltipText = now.Tip; }

        var foot = this.Add(Kit.Label($"Version {ProjectSettings.GetSetting("application/config/version")}. A private fan project.", 14, Ui.Mute)); foot.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.Minsize, 20);
        Resized += Lay; column.Resized += Lay; Lay(); Follow();
        void Lay() { column.OffsetTop = MenuSky.Base(Size) + Air(Size) + 183; }
    }
    /// <summary>In a window that is higher than usual the words below the line get more room.</summary>
    static float Air(Vector2 size) => Math.Clamp((size.Y - 900) * .3f, 0, 60);
    void New() => Menu.Go(!Teach.Offered && !Teach.Done && fresh ? new OfferPage() : new SetupPage());
    void Learn() { if (Teach.Done || LessonsPage.Kept() != null) Menu.Go(new LessonsPage()); else Menu.Main.Enter(Teach.Lesson()); }
    void Continue() { if (Menu.Open(last!.Name) is { } problem) { Sfx.Play("ui_fail"); Menu.Go(new LoadPage { Broken = last with { Config = null, Problem = problem } }); } }
    /// <summary>For somebody who has never played, the tutorial comes before everything else.</summary>
    void First(Container row)
    {
        var kept = LessonsPage.Kept();
        Way(row, "Tutorial", Learn, fresh ? [[("Start here. ", Ui.Text), ("A small match", Ui.Dim)], [("with a patient old Copper beside you", Ui.Dim)]] : [[(kept?.Lesson is { } l ? $"Chapter {l.Chapter + 1} of {Guide.Chapters.Length}" : "A small match with a patient teacher", Ui.Dim)]]);
    }
    void Way(Container row, string text, Action press, (string Text, Color Tint)[][] notes)
    {
        int n = doors.Count; var door = row.Add(new Door(text, press, notes)).Grow(); door.SizeFlagsStretchRatio = 1; doors.Add(door);
        door.MouseEntered += () => Mark(n); door.FocusEntered += () => Mark(n); door.MouseExited += () => Mark(Math.Max(0, doors.FindIndex(d => d.HasFocus()))); door.FocusExited += () => Mark(0);
    }

    // ------------------------------------------------------------ the marker

    /// <summary>Slides the small pyramid on the rail over to another door. Without a pointer it waits at the door that Enter opens.</summary>
    void Mark(int door) { if (door == at) return; at = door; slide?.Kill(); slide = CreateTween(); slide.TweenMethod(Callable.From<float>(x => { mark = x; rail.QueueRedraw(); }), mark < 0 ? 0 : mark, (float)door, .22f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic); }
    void Rail()
    {
        float y = rail.Size.Y - 8, w = rail.Size.X / Math.Max(1, doors.Count), x = (Math.Max(0, mark) + .5f) * w; rail.DrawLine(new(0, y), new(rail.Size.X, y), Ui.Line, Ui.Hair); for (float t = 0; t <= rail.Size.X; t += 4) rail.DrawLine(new(t + .5f, y + 3), new(t + .5f, y + 7), Ui.Faint, Ui.Hair);
        rail.DrawLine(new(x - w * .5f + 14, y), new(x + w * .5f - 14, y), Ui.Text, 2); rail.DrawColoredPolygon([new(x, y - 13), new(x + 8, y), new(x - 8, y)], Ui.Text);
    }
    /// <summary>The menu comes up while the drawing is still going on. It can be used from the first moment.</summary>
    void Follow() { ways.Modulate = new(1, 1, 1, Mathf.SmoothStep(.12f, .34f, Menu.Sheet.Drawn)); name.QueueRedraw(); }

    /// <summary>The arrow keys also work before anything has the focus.</summary>
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Keycode: Key.Down or Key.Up or Key.Left or Key.Right } && GetViewport().GuiGetFocusOwner() == null) { doors[0].GrabFocus(); GetViewport().SetInputAsHandled(); }
    }

    /// <summary>The name of the game in the lettering of the Golds. Each letter lights up when the line above it has come that far.</summary>
    sealed partial class Letters : Control
    {
        public MenuSky Sheet = null!; public Letters() => this.Quiet();
        public override void _Draw() { float y = MenuSky.Base(Size) + Air(Size) * .5f; Write(Ui.Title, "RED RISING", 130, 26, y + 126); Write(Ui.Head, "SOVEREIGN", 24, 35, y + 166); }
        void Write(Font f, string text, int size, int gap, float y)
        {
            // Every letter goes to its own place, so that each can have its own light.
            var wide = text.Select(c => f.GetCharSize(c, size).X + gap).ToList(); float x = (Size.X - wide.Sum() + gap) / 2, reach = Sheet.Line * Size.X / 2;
            for (int i = 0; i < text.Length; x += wide[i++]) if (text[i] != ' ') DrawChar(f, new(Mathf.Round(x), y), text[i..(i + 1)], size, new(Ui.Text, Sheet.Line >= 1 ? 1 : Mathf.SmoothStep(0, 190, reach - Math.Abs(x + wide[i] / 2 - Size.X / 2))));
        }
    }
}

/// <summary>A way into the game: its name in the middle of a column, and below it what waits there.</summary>
public partial class Door : Button
{
    readonly (string Text, Color Tint)[][] notes = []; float lit; Tween? tween; const int Size1 = 23, Size2 = 15;
    public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text);
    public Door() { }
    public Door(string text, Action press, (string Text, Color Tint)[][] notes)
    {
        Text = text; this.notes = notes; Pressed += press; this.Min(200, 82); foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "focus", "disabled" }) AddThemeStyleboxOverride(s, new StyleBoxEmpty { ContentMarginBottom = 44 });
        AddThemeFontOverride("font", Ui.Semi); AddThemeFontSizeOverride("font_size", Size1); foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) AddThemeColorOverride(c, Ui.Text);
        MouseEntered += () => Light(true); MouseExited += () => Light(HasFocus()); FocusEntered += () => Light(true); FocusExited += () => Light(false);
    }
    void Light(bool on) { tween?.Kill(); tween = CreateTween(); tween.TweenMethod(Callable.From<float>(v => { lit = v; QueueRedraw(); }), lit, on ? 1f : 0f, .14f); }
    public override void _Draw()
    {
        if (lit > 0) DrawRect(new Rect2(14, 0, Size.X - 28, Size.Y), new(1, 1, 1, .055f * lit)); float y = 54;
        foreach (var line in notes)
        {
            float x = (Size.X - line.Sum(p => Ui.Body.GetStringSize(p.Text, fontSize: Size2).X)) / 2;
            foreach (var (text, tint) in line) { DrawString(Ui.Body, new(x, y), text, fontSize: Size2, modulate: tint); x += Ui.Body.GetStringSize(text, fontSize: Size2).X; } y += 19;
        }
    }
}

/// <summary>A small entry of the main menu, with a word behind it: a key, or the choice that is made now.</summary>
public partial class Aside : Button
{
    readonly Label note = null!; public string Note { set { note.Text = value; } }
    /// <summary>Another word on the same button. It keeps its width, so that nothing beside it moves under the pointer.</summary>
    public string Word { set { Text = value; note.OffsetLeft = 22 + Ui.Medium.GetStringSize(value, fontSize: 16).X; } }
    public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text);
    public Aside() { }
    public Aside(string text, Action press, string say = "")
    {
        Text = text; Pressed += press; Alignment = HorizontalAlignment.Left; float wide = Ui.Medium.GetStringSize(text, fontSize: 16).X, more = say == "" ? 0 : Ui.Cond.GetStringSize(say, fontSize: 15).X + 8; this.Min(Mathf.Ceil(wide + more) + 28, 34);
        foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" }) { var b = Ui.Box(new(1, 1, 1, s is "normal" or "focus" ? 0 : .09f)); b.ContentMarginLeft = b.ContentMarginRight = 14; if (s == "focus") { b.BorderColor = Ui.Text; b.BorderWidthBottom = 2; b.DrawCenter = false; } AddThemeStyleboxOverride(s, b); }
        AddThemeFontSizeOverride("font_size", 16); AddThemeColorOverride("font_color", Ui.Dim); AddThemeColorOverride("font_hover_color", Ui.Text); AddThemeColorOverride("font_focus_color", Ui.Text);
        note = this.Add(Kit.Label(say, 15, Ui.Mute, Ui.Cond)).Quiet(); note.SetAnchorsPreset(LayoutPreset.LeftWide); note.OffsetLeft = 14 + wide + 8;
    }
}
