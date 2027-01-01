using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The saved matches, newest first.</summary>
public partial class LoadPage : MenuPage
{
    /// <summary>A save that has just turned out to be damaged, which its first lines do not show.</summary>
    public SaveInfo? Broken; List<SaveInfo> saves = []; string? doomed; VBoxContainer list = null!;

    const int Span = 1240;
    readonly bool empty = LocalMatch.Saves().Count == 0;
    public override Rect2 Sky(Vector2 size) { if (!empty) return Rim(size, Left + Span + 24); float d = size.Y * 1.5f; return new(Math.Max(size.X * .61f, Left + 860), (size.Y - d) * .40f, d, d); }
    public override float Silver => empty ? .12f : base.Silver;
    public override void Enter() { if (empty) New(); else base.Enter(); }
    /// <summary>The columns of the register, from the turn to the day. The name takes what is left.</summary>
    const int Turns = 150, Maps = 136, Others = 148, Days = 160;

    public override void _Ready()
    {
        saves = LocalMatch.Saves(); if (Broken is { } b) saves = [.. saves.Select(s => s.Name == b.Name ? b : s)]; var col = Frame("Load a match", empty ? 900 : Span, empty ? 28 : 14); list = Kit.Col(0).Grow();
        if (empty) { Nothing(col); return; }
        var edge = col.Add(Kit.Pad(106, 6, 74, 0)); var head = edge.Add(Kit.Row(20)); void H(string text, int wide) { var l = head.Add(Kit.Label(text, 14, Ui.Dim, Ui.Cond)); if (wide == 0) l.Grow(); else l.Min(wide); if (wide == Days) l.HorizontalAlignment = HorizontalAlignment.Right; }
        H("Match", 0); H("Progress", Turns); H("Map", Maps); H("Rivals", Others); H("Saved", Days);
        var scroll = col.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Grow(true, true); scroll.Add(list); Build();
        // The scroll bar takes room from the rows, so the heads of the columns step aside as well.
        var bar = scroll.GetVScrollBar(); bar.VisibilityChanged += () => edge.AddThemeConstantOverride("margin_right", 74 + (bar.Visible ? (int)bar.GetCombinedMinimumSize().X : 0));
        // A question must not slide out of the list when the window gets lower. The bar knows the new height of the list last.
        bar.Changed += () => Callable.From(() => { if (doomed != null && IsInstanceValid(sure) && IsInstanceValid(scroll)) scroll.EnsureControlVisible(sure); }).CallDeferred();
    }
    /// <summary>Before the first match nothing is kept here. Festus says what will be, and where to begin.</summary>
    void Nothing(Container col)
    {
        var box = Plate(col, 32); box.GetParent<Control>().Min(900).SizeFlagsHorizontal = SizeFlags.ShrinkBegin; var row = box.Add(Kit.Row(36)); var niche = row.Add(Kit.Col(10)); niche.SizeFlagsVertical = SizeFlags.ShrinkBegin; niche.Add(Steward.Portrait(228)); niche.Add(Steward.Plate(15));
        var his = row.Add(Kit.Col(16)).Grow(); his.Add(Kit.Label("Nothing to load yet", 28, Ui.Text, Ui.Title, true)); his.Add(Kit.Ticks(6)); var say = his.Add(Kit.Label(Teach.Speak("Every match that you play is kept here, dominus. It saves itself after each turn, and from the menu in the match you can keep it under a name of your own. I dust them myself."), 18, new("e6e6e2"), Ui.Serif, true)); say.AddThemeConstantOverride("line_spacing", 6); his.Add(Kit.Gap(8));
        var ways = his.Add(Kit.Row(12)); ways.Add(Kit.Button("New match", New, look: Look.Primary, icon: "play")).Min(230, 50); if (!Teach.Done) ways.Add(Kit.Button("Tutorial", () => Menu.Main.Enter(Teach.Lesson()), icon: "lesson")).Min(200, 50);
    }
    /// <summary>As on the title page, whoever has never played is offered the tutorial first.</summary>
    void New() => Menu.Go(!Teach.Offered && !Teach.Done ? new OfferPage() : new SetupPage());

    void Build() { list.Clear(); list.Add(Kit.Rule(Ui.Line)); foreach (var s in saves) { list.Add(s.Name == doomed ? Sure(s) : Row(s)); list.Add(Kit.Rule(Ui.Faint)); } }
    /// <summary>The full name, which may be too long for the row, and who takes part.</summary>
    static string Tip(SaveInfo s)
    {
        string All(bool human) => string.Join(", ", s.Config!.Seats.Where(x => x.Human == human).Select(x => Lore.Of(x.House).Name)); if (s.Config is not { } c) return "";
        return $"{NameOf(s)}\nPlayed by you{(c.Seats.Count(x => x.Human) > 1 ? " and friends" : "")}: {All(true)}.{(c.Seats.All(x => x.Human) ? "" : $"\nPlayed by the computer: {All(false)}.")}\n\nComputer Houses: {Level.Of(c.Difficulty).Name}\n{SetupPage.About(Level.Of(c.Difficulty), c.Map, c.Turns)}";
    }
    static string NameOf(SaveInfo s) => s.Name switch { LocalMatch.AutoSave => "Automatic save", LocalMatch.LessonSave => "Tutorial", _ => s.Name };

    /// <summary>A line of the register. It has no frame of its own, and lights up under the pointer.</summary>
    static MenuCard Entry(Action press, string tip, bool off)
    {
        var c = new MenuCard(press, tip, pad: 18) { Disabled = off }; foreach (var s in Kit.States) c.AddThemeStyleboxOverride(s, Kit.Shared("entry " + s, () => { var b = Ui.Box(new Color(1, 1, 1, s switch { "hover" => .09f, "pressed" => .15f, _ => 0 })); if (s != "hover") b.BgColor = s == "pressed" ? b.BgColor : new(Ui.Space, .55f); return b; })); return c;
    }
    static Label Trimmed(Label l) { l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; return l; }
    Control Row(SaveInfo s)
    {
        var tile = Entry(() => Open(s), Tip(s), s.Problem != null); var row = tile.Body.Add(Kit.Row(20)); var c = s.Config; row.Add(c != null ? Kit.Badge(Player(c), 68) : Kit.Badge("warning", Ui.Mute, 68));
        var col = row.Add(Kit.Col(0)).Grow().Mid(); Trimmed(col.Add(Kit.Label(NameOf(s), 20, s.Problem == null ? Ui.Text : Ui.Dim, Ui.Semi)));
        if (c == null) col.Add(Kit.Label(s.Problem ?? "", 15, Ui.Bad));
        else
        {
            col.Add(Kit.Label($"House {Lore.Of(Player(c)).Name}", 15, Ui.Ink(Player(c)), Ui.Medium));
            var (now, all, words) = s is { Over: false, Lesson: { } l } ? (l.Chapter + 1, Guide.Chapters.Length, "Chapter ") : (s.Turn, c.Turns, s.Over ? "Ended, turn" : ""); var far = row.Add(Kit.Col(5)).Mid().Min(Turns); var n = far.Add(Kit.Row(6)); if (words != "") n.Add(Kit.Label(words.Trim(), 15, Ui.Dim)); n.Add(Kit.Label($"{now}", 21, Ui.Text, Ui.CondBold)); if (!s.Over) n.Add(Kit.Label($"of {all}", 15, Ui.Dim)); far.Add(new Meter(100.0 * now / Math.Max(1, all), s.Over ? Ui.Mute : Ui.Text, 3)).Grow(false).Min(110, 3);
            Trimmed(row.Add(Kit.Label(Lore.NameOf(c.Map), 16, Ui.Text)).Min(Maps)).Mid(); var others = row.Add(Kit.Row(4)).Min(Others); foreach (var o in c.Seats.Where(o => o.House != Player(c))) others.Add(Kit.Badge(o.House, 26));
        }
        row.Add(Kit.Label(When(s.When), 15, Ui.Dim)).Mid().Min(Days).HorizontalAlignment = HorizontalAlignment.Right;
        row.Add(Kit.IconButton("trash", () => { Ears.Instead(); Sfx.Play("ui_ask"); doomed = s.Name; Build(); }, "Delete this save")).Mid(); return tile;
    }
    Control? sure;
    /// <summary>The same row, asking for a second click before the file is gone.</summary>
    Control Sure(SaveInfo s)
    {
        var tile = Entry(() => { }, "", true); tile.AddThemeStyleboxOverride("disabled", Kit.Shared("entry doomed", () => Ui.Box(new Color(Ui.Bad, .12f)))); sure = tile; var row = tile.Body.Add(Kit.Row(20)); row.Add(Kit.Badge("trash", Ui.Bad, 68));
        var col = row.Add(Kit.Col(0)).Grow().Mid(); Trimmed(col.Add(Kit.Label($"Delete “{NameOf(s)}”?", 20, Ui.Text, Ui.Semi))); col.Add(Kit.Label("It cannot be brought back.", 15, Ui.Dim));
        // The safe answer lies under the pointer, so a double click on the trash can deletes nothing.
        var answers = row.Add(Kit.Row(8)).Mid(); answers.Add(Kit.Button("Delete", () => Gone(s), look: Look.Danger)).Min(110, 40); answers.Add(Kit.Button("Keep it", () => { doomed = null; Build(); })).Min(110, 40); return tile;
    }
    /// <summary>Only the one row goes. A new page would jump back to the top of a long list.</summary>
    void Gone(SaveInfo s) { Ears.Instead(); LocalMatch.Delete(s.Name); doomed = null; if (LocalMatch.Exists(s.Name)) { Sfx.Play("ui_fail"); Build(); return; } Sfx.Play("ui_torn"); saves.Remove(s); if (saves.Count == 0) Menu.Go(new LoadPage()); else Build(); }
    void Open(SaveInfo s) { if (Menu.Open(s.Name) is { } problem) { Ears.Instead(); Sfx.Play("ui_fail"); saves[saves.IndexOf(s)] = s with { Config = null, Problem = problem }; Build(); } }

    public override void Back() { if (doomed == null) base.Back(); else { doomed = null; Build(); } }
}
