using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The first thing the player sees.</summary>
public partial class TitlePage : MenuPage
{
    const int Left = 104;
    SaveInfo? last; readonly bool fresh = Teach.Fresh;

    /// <summary>The planet is larger than the window and runs off its edge.</summary>
    public override Rect2 Sky(Vector2 size) { float d = size.Y * 1.16f; return new(Math.Max(size.X * .74f - d / 2, 640), size.Y * .52f - d / 2, d, d); }
    public override void Back() { }
    public override void Enter() { if (last != null) Continue(); else if (fresh) Learn(); else New(); }

    static Label Spaced(string text, int size, int gap, Color color, Font font) => Kit.Label(text, size, color, new FontVariation { BaseFont = font, SpacingGlyph = gap });

    public override void _Ready()
    {
        // A finished match has nothing left to continue.
        last = LocalMatch.Saves().Find(s => s.Problem == null && !s.Over);
        var col = this.Add(Kit.Pad(Left, 0, 0, 0)).Fill().Quiet().Add(Kit.Col(0)).Quiet(); col.Alignment = BoxContainer.AlignmentMode.Center; col.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        // Capitals leave empty space above and below themselves, which would pull the two lines apart.
        var name = col.Add(Kit.Col(-52)).Quiet(); name.Add(Spaced("RED", 124, 10, Ui.Text, Ui.Title)); name.Add(Spaced("RISING", 124, 10, Ui.Text, Ui.Title));
        col.Add(Kit.Gap(-18)); col.Add(Spaced("SOVEREIGN", 40, 33, Ui.Accent, Ui.Head));
        col.Add(Kit.Gap(36));
        var lines = col.Add(Kit.Col(2)).Quiet();
        if (last is { } s) { lines.Add(Resume(s)); lines.Add(Kit.Gap(10)); }
        if (fresh) { lines.Add(First()); lines.Add(Kit.Gap(10)); } else lines.Add(new MenuLine("Tutorial", Learn));
        lines.Add(new MenuLine("New match", New));
        lines.Add(new MenuLine("Load", () => Menu.Go(new LoadPage())));
        lines.Add(new MenuLine("How to play", () => Menu.Go(new HowToPage())));
        lines.Add(new MenuLine("Credits", () => Menu.Go(new CreditsPage())));
        lines.Add(new MenuLine("Full screen", Main.ToggleFullScreen, "F11"));
        MenuLine graphics = null!; graphics = lines.Add(new MenuLine("Graphics", () => { Settings.Level = Settings.Level == Quality.Low ? Quality.High : Settings.Level - 1; Say(); })); Say();
        void Say() { var now = Settings.Graphics.First(x => x.Level == Settings.Level); graphics.Note = now.Name; graphics.TooltipText = now.Tip; }
        lines.Add(new MenuLine("Quit", () => GetTree().Quit()));

        var foot = this.Add(Kit.Label($"Version {ProjectSettings.GetSetting("application/config/version")}  ·  A private fan project", 14, Ui.Dim)); foot.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.Minsize, 24);
    }
    void New() => Menu.Go(!Teach.Offered && !Teach.Done && fresh ? new OfferPage() : new SetupPage());
    void Learn() { if (Teach.Done || LessonsPage.Kept() != null) Menu.Go(new LessonsPage()); else Menu.Main.Start(Teach.Lesson()); }
    void Continue() { if (Menu.Open(last!.Name) is { } problem) Menu.Go(new LoadPage { Broken = last with { Config = null, Problem = problem } }); }

    /// <summary>For somebody who has never played, the tutorial stands above everything else.</summary>
    MenuCard First()
    {
        var tile = new MenuCard(Learn, on: true).Min(452); var row = tile.Body.Add(Kit.Row(16)); row.Add(Steward.Portrait(60)); var col = row.Add(Kit.Col(0)).Grow().Mid();
        var top = col.Add(Kit.Row(8)); top.Add(Kit.Label("Tutorial", 22, Ui.Text, Ui.Semi)).Grow(); top.Add(Kit.Label("Start here", 15, Ui.Accent, Ui.Semi)).Mid(); col.Add(Kit.Label("A small match with a patient old Copper beside you.", 15, Ui.Dim)); return tile;
    }

    /// <summary>The card that leads back into the last match.</summary>
    MenuCard Resume(SaveInfo s)
    {
        var h = Player(s.Config!); var tile = new MenuCard(Continue, on: true, tint: Ui.Ink(h)).Min(452); var row = tile.Body.Add(Kit.Row(16)); row.Add(Kit.Badge(h, 54)); var col = row.Add(Kit.Col(0)).Grow().Mid();
        var top = col.Add(Kit.Row(8)); top.Add(Kit.Label("Continue", 22, Ui.Text, Ui.Semi)).Grow(); top.Add(Kit.Label(When(s.When), 14, Ui.Dim)).Mid();
        col.Add(Kit.Label($"House {Lore.Of(h).Name}, {(s.Lesson != null ? "tutorial, " : "")}{TurnOf(s)}, {Lore.NameOf(s.Config!.Map)}", 15, Ui.Dim)); return tile;
    }

    /// <summary>The arrow keys also work before anything has the focus.</summary>
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Keycode: Key.Down or Key.Up } && GetViewport().GuiGetFocusOwner() == null) { FindNextValidFocus()?.GrabFocus(); GetViewport().SetInputAsHandled(); }
    }
}

/// <summary>A line of the main menu. A gold bar slides in beside the line under the pointer.</summary>
public partial class MenuLine : Button
{
    readonly string say = ""; string key = ""; float lit; Tween? tween;
    /// <summary>The small word behind the line: a key, or the choice that is made now.</summary>
    public string Note { set { key = value; QueueRedraw(); } }
    public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text);
    public MenuLine() { }
    public MenuLine(string text, Action press, string shortcut = "")
    {
        say = text; key = shortcut; Pressed += press; this.Min(452, 42); Flat = true; AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        MouseEntered += () => Light(true); MouseExited += () => Light(HasFocus()); FocusEntered += () => Light(true); FocusExited += () => Light(false);
    }
    void Light(bool on) { tween?.Kill(); tween = CreateTween(); tween.TweenMethod(Callable.From<float>(v => { lit = v; QueueRedraw(); }), lit, on ? 1f : 0f, .14f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic); }
    public override void _Draw()
    {
        const int size = 23; float y = (Size.Y + Ui.Medium.GetAscent(size) - Ui.Medium.GetDescent(size)) / 2; var c = new Color(.80f, .85f, .92f).Lerp(Colors.White, lit);
        DrawRect(new Rect2(0, Size.Y * (.5f - .30f * lit), 3, Size.Y * .60f * lit), Ui.Accent); DrawString(Ui.Medium, new(16 * lit, y), say, fontSize: size, modulate: c);
        if (key != "") DrawString(Ui.Cond, new(16 * lit + Ui.Medium.GetStringSize(say, fontSize: size).X + 12, y), key, fontSize: 15, modulate: Ui.Dim);
    }
}
