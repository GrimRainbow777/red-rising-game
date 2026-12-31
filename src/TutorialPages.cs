using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What this computer knows about its player as a pupil. It lies in a small file next to the saves.</summary>
public static partial class Teach
{
    const string Path = "user://tutorial.cfg"; static ConfigFile? file;
    static ConfigFile File { get { if (file == null) { file = new(); file.Load(Path); } return file; } }
    static T Get<[MustBeVariant] T>(string key, T otherwise) => File.GetValue("tutorial", key, Variant.From(otherwise)).As<T>();
    static void Set(string key, Variant value) { File.SetValue("tutorial", key, value); if (File.Save(Path) is var e && e != Error.Ok) GD.PushWarning("The tutorial could not write down how far you are: " + e); }

    /// <summary>Whether the last chapter has been reached once.</summary>
    public static bool Done { get => Get("done", false); set => Set("done", value); }
    /// <summary>The game offers the tutorial once before the first match, and never again.</summary>
    public static bool Offered { get => Get("offered", false); set => Set("offered", value); }
    /// <summary>The quiet notes in the first real match.</summary>
    public static bool Hints { get => Get("hints", true); set => Set("hints", value); }
    /// <summary>The guided opening, a plan for the first turns. It ends for good once it was followed or sent away, until somebody asks for it again.</summary>
    public static bool Opening { get => Get("opening", !Done); set => Set("opening", value); }
    /// <summary>The steps of the guided opening that are done in this match.</summary>
    public static string[] Steps { get => Get("steps", Array.Empty<string>()); set => Set("steps", value); }
    public static string[] Seen { get => Get("seen", Array.Empty<string>()); set => Set("seen", value); }
    /// <summary>True for somebody who has never been here before.</summary>
    public static bool Fresh => !Done && !Godot.FileAccess.FileExists(MatchSetup.File) && LocalMatch.Saves().Count == 0;

    /// <summary>How the steward speaks to the player. His lines are written with "dominus", and Speak turns them round for a domina.</summary>
    public static bool Domina { get => Get("domina", false); set => Set("domina", value); }
    public static string Speak(string text) => (Domina ? text.Replace("ominus", "omina") : text).Replace('\'', '’');
    /// <summary>The question how the steward should speak, for the pages where he introduces himself.</summary>
    public static void Address(Container into, bool wide = true)
    {
        Container row = wide ? into.Add(Kit.Row(14)) : into.Add(Kit.Col(8)); row.Add(Kit.Label("How should he speak to you?", 16, Ui.Dim)).Mid(); var here = row.Add(Kit.Row(0)).Min(260); Show();
        void Show() { here.Clear(); here.Add(Kit.Choice([(false, "Dominus", "The word of the lower Colors for a Gold lord"), (true, "Domina", "The word of the lower Colors for a Gold lady")], Domina, x => { Domina = x; Show(); })).Grow(); }
    }

    /// <summary>The first real match after the lessons: small, gentle, and not too long.</summary>
    public static MatchConfig First => new() { Seed = (ulong)Random.Shared.NextInt64(1, 1_000_000), Turns = 40, Difficulty = Difficulty.Gentle, Map = MapSize.Mars, HomeStarts = true, Seats = [new(HouseId.Augustus, true), new(HouseId.Bellona, false), new(HouseId.Julii, false)] };
    public static LocalMatch Lesson(int chapter = 0) { var m = LocalMatch.NewLesson(); if (chapter > 0) { m.Prepare(s => { Tutorial.CatchUp(s, chapter); return true; }); m.Lesson!.Chapter = chapter; } return m; }

    /// <summary>A page of Festus: he stands in his arch on the left with his words below, and what they are about lies on the right. His column is as wide as the arch. Returns the columns under his words and on the right.</summary>
    public static (VBoxContainer Under, VBoxContainer Beside) Stage(Container into, string title, string text, int left, int size = 23)
    {
        var row = into.Add(Kit.Row(36)); var his = row.Add(Kit.Col(12)); his.CustomMinimumSize = new(left, 0); his.Add(Steward.Portrait(left)); his.Add(Steward.Plate(14)); his.Add(Kit.Gap(0));
        var head = his.Add(Kit.Label(Speak(title), size, Ui.Text, Ui.Title, true)); head.AddThemeConstantOverride("line_spacing", 0); head.Size = new(left, 0); his.Add(Kit.Ticks()); var say = his.Add(Kit.Label(Speak(text), 16, new("dcdcd8"), Ui.Serif, true)); say.AddThemeConstantOverride("line_spacing", 4); say.Size = new(left, 0); return (his, row.Add(Kit.Col(14)).Grow());
    }
    /// <summary>The nine chapters on one line from top to bottom, as the places of a city stand on theirs: what is behind the player, what goes on, and what comes. They share the height of the page. Pick is called with the chapter that the player wants to jump to.</summary>
    public static void Chapters(Container into, ICollection<int> learned, int now, Action<int> pick, string verb)
    {
        var list = into.Add(Kit.Col(0)).Grow(y: true); for (int i = 0; i < Guide.Chapters.Length; i++)
        {
            var c = Guide.Chapters[i]; int n = i; bool here = i == now, done = learned.Contains(i) && !here; var b = list.Add(new Tile(() => pick(n), $"{c.Name}\n{c.Goal}\n{(here ? "You are here." : verb)}", 10, 4, here ? Ui.Silver : null)).Grow(y: true); b.FocusMode = Control.FocusModeEnum.All;
            Line(b.Body, i, c.Name, c.Icon, c.Goal, done ? Bead.Done : here ? Bead.Here : Bead.Open, here ? "You are here" : done ? "Learned" : "Still to come"); if (here) RichTip.Etch(b.Body);
        }
    }
    enum Bead { Done, Here, Open }
    static void Line(Container into, int i, string name, string icon, string text, Bead state, string word)
    {
        var row = into.Add(Kit.Row(12)); row.Add(new Knot(i, state)).Min(16, 42); var number = row.Add(Kit.Label($"{i + 1}", 20, state == Bead.Open ? Ui.Dim : Ui.Text, Ui.CondBold)).Min(14); number.HorizontalAlignment = HorizontalAlignment.Center; row.Add(Kit.Icon(icon, 26, state == Bead.Open ? Ui.Dim : Ui.Text));
        var col = row.Add(Kit.Col(-1)).Grow().Mid(); col.Add(Kit.Label(name, 16, Ui.Text, Ui.Semi)); var l = col.Add(Kit.Label(text, 14, Ui.Dim)); l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.Grow().Min(80); if (word != "") row.Add(Kit.Label(word, 14, state == Bead.Done ? Ui.Good : state == Bead.Here ? Ui.Text : Ui.Dim)).Mid();
    }
    /// <summary>A piece of the line that holds the chapters together, with the mark of one of them.</summary>
    partial class Knot : Control
    {
        readonly int at; readonly Bead state;
        public Knot() { }
        public Knot(int at, Bead state) { (this.at, this.state) = (at, state); this.Quiet(); }
        public override void _Draw()
        {
            var m = (Size / 2).Round(); var line = state == Bead.Here ? new Color(Ui.Onyx, .5f) : new(1, 1, 1, .42f); if (at > 0) DrawRect(new(m.X, -4, Ui.Hair, m.Y - 5), line); if (at < Guide.Chapters.Length - 1) DrawRect(new(m.X, m.Y + 9, Ui.Hair, Size.Y - m.Y - 5), line);
            if (state == Bead.Here) { Vector2[] p = [m + new Vector2(-4, -7), m + new Vector2(9, 0), m + new Vector2(-4, 7)]; DrawColoredPolygon(p, Ui.Onyx); return; } if (state == Bead.Done) DrawCircle(m + new Vector2(.5f, .5f), 5, Ui.Text, true, -1, true); else DrawArc(m + new Vector2(.5f, .5f), 4.5f, 0, Mathf.Tau, 24, new(1, 1, 1, .6f), 1.3f, true);
        }
    }
    /// <summary>What was learned, on the same line, for the last page.</summary>
    public static void Learned(Container into) { var list = into.Add(Kit.Col(0)).Grow(y: true); for (int i = 0; i < Guide.Chapters.Length; i++) Line(list.Add(Kit.Pad(10, 4, 10, 4)).Grow(y: true), i, Guide.Chapters[i].Name, Guide.Chapters[i].Icon, Guide.Chapters[i].Learned, Bead.Done, ""); }
}

/// <summary>The list of lessons inside the tutorial match, and the last page after it.</summary>
public static class LessonDialog
{
    public static void Show(GameScreen g)
    {
        var guide = g.Guide!; var l = g.Match.Lesson!; int now = l.Chapter; bool over = g.V.Over; var c = g.Dialog(960); c.AddThemeConstantOverride("separation", 20);
        void Close() { g.CloseModal(); g.Refresh(); g.NextDecision(); }
        var (_, list) = Teach.Stage(c, "The lessons", "Leave whenever you like, dominus. I keep a list, and I have never lost one. The match and your plans will wait for you.", 250);
        Teach.Chapters(list, l.Learned, now, n => { if (n == now || over) { Close(); return; } g.CloseModal(); guide.SkipTo(n); }, "Click to go there. What you miss on the way is given to you.");
        var row = c.Add(Kit.Row(10)); row.Add(Kit.Button("Go on", () => { if (l.Paused) guide.Pause(false); Close(); }, look: Look.Primary, icon: "play")).Grow().Min(0, 46);
        if (!over && !l.Paused) row.Add(Kit.Button("Pause the lessons", () => { guide.Pause(true); Close(); }, tip: "Pause the lessons\nPlay on alone for a while. Festus waits in a corner until you call him.", icon: "lesson")).Grow().Min(0, 46);
        if (!over && now < Guide.Chapters.Length - 1) row.Add(Kit.Button("I know this, skip it", () => { g.CloseModal(); guide.SkipTo(now + 1); }, tip: "Skip this chapter\nGoes on with the next one. You still get what this one would have brought you.", icon: "check")).Grow().Min(0, 46);
        row.Add(Kit.Button("Main menu", () => { guide.Keep(); g.Main.ShowMenu(); }, tip: "Main menu\nYou can go on from exactly here on another day.", icon: "menu")).Grow().Min(0, 46);
        c.Add(new Keys(k => { if (k == Key.Escape) { Close(); return true; } return false; }));
    }

    /// <summary>What was learned, in one line for each chapter, and the way into a real match.</summary>
    public static void Finish(GameScreen g)
    {
        g.Say("", 9); Sfx.Play("fest_full", wait: .3f); var c = g.Dialog(960); c.AddThemeConstantOverride("separation", 20);
        var (_, list) = Teach.Stage(c, "That is all, dominus", "The rest is practice, luck and good tailoring. If you forget something, Help at the top right knows it. In your first match I will leave you a note now and then.", 264);
        Teach.Learned(list); c.Add(Kit.Rule()); var line = c.Add(Kit.Row(12)); line.Add(Kit.Icon("time", 22, Ui.Text)); line.Add(Kit.Label("A good first match: Mars, 40 turns, two gentle rivals. It takes an evening.", 16, Ui.Text, wrap: true));
        var row = c.Add(Kit.Row(10)); row.Add(Kit.Button("Play that match", () => g.Main.Enter(LocalMatch.New(Teach.First)), look: Look.Primary, icon: "play", tip: "Play that match\nHouse Augustus against House Bellona and House Julii.")).Grow().Min(0, 48);
        row.Add(Kit.Button("Choose for myself", () => g.Main.ShowMenu(true), icon: "solar")).Grow().Min(0, 48); row.Add(Kit.Button("Main menu", () => g.Main.ShowMenu(), icon: "menu")).Grow().Min(0, 48);
        c.Add(new Keys(k => { if (k == Key.Escape) { Dialogs.End(g); return true; } return false; }));
    }
}

/// <summary>Stands once before the first match of a new player.</summary>
public partial class OfferPage : MenuPage
{
    public override void Enter() => Learn();
    void Learn() => Menu.Main.Enter(Teach.Lesson());
    // The match that he offers is played on Mars, and there it lies, near and in its colors.
    public override float Silver => .12f; public override Rect2 Sky(Vector2 size) { float d = size.Y * 1.5f; return new(Math.Max(size.X * .61f, Left + 860), (size.Y - d) * .40f, d, d); }
    public override void _Ready()
    {
        Teach.Offered = true; Sfx.Play("fest_full", wait: .5f); var col = Frame("Before you begin", 900); var box = Plate(col, 32); box.GetParent<Control>().Min(900).SizeFlagsHorizontal = SizeFlags.ShrinkBegin; var row = box.Add(Kit.Row(36));
        var niche = row.Add(Kit.Col(10)); niche.SizeFlagsVertical = SizeFlags.ShrinkBegin; niche.Add(Steward.Portrait(228)); niche.Add(Steward.Plate(15)); var his = row.Add(Kit.Col(16)).Grow(); his.Add(Kit.Label("May I show you around first?", 28, Ui.Text, Ui.Title, true)); his.Add(Kit.Ticks(6));
        var say = his.Add(Kit.Label(Teach.Speak("I am Festus, the Copper who runs your household, dominus. This game has many parts, and they are easier one at a time. We play a small match together, and I stay beside you until you have won it. It takes about 45 minutes, and you can stop at any time."), 18, new("e6e6e2"), Ui.Serif, true)); say.AddThemeConstantOverride("line_spacing", 6); his.Add(Kit.Gap(2)); Teach.Address(his); his.Add(Kit.Gap(4));
        var answers = his.Add(Kit.Row(12)); answers.Add(Kit.Button("Yes, teach me", Learn, look: Look.Primary, icon: "play")).Min(180, 50); void Alone(bool guided) { Teach.Opening = guided; Menu.Go(new SetupPage()); }
        answers.Add(Kit.Button("Only my first turns", () => Alone(true), tip: "Only my first turns\nYou start a real match at once, and Festus gives you a short plan for the first turns.")).Min(190, 50); answers.Add(Kit.Button("No, thank you", () => Alone(false), tip: "No, thank you\nYou start a real match without a plan.")).Min(140, 50);
        his.Add(Kit.Label("You will find the tutorial in the main menu if you change your mind, and the guided opening on the page for a new match.", 15, Ui.Dim, wrap: true));
        // The road ahead: what the match teaches, one sign after the other.
        var road = col.Add(Kit.Col(18)); road.Min(900).SizeFlagsHorizontal = SizeFlags.ShrinkBegin; road.Add(Kit.Heading("Nine chapters, about five minutes each")); var signs = road.Add(Kit.Row(0));
        foreach (var c in Guide.Chapters) { var spot = signs.Add(new RichBox()).Min(100); spot.TooltipText = $"{c.Name}\n{c.Goal}"; var one = spot.Add(Kit.Col(9)); one.Add(Kit.Icon(c.Icon, 34, Ui.Text)).SizeFlagsHorizontal = SizeFlags.ShrinkCenter; var name = one.Add(Kit.Label(c.Name, 14, Ui.Dim, wrap: true)).Centred(); name.VerticalAlignment = VerticalAlignment.Top; name.Min(84, 40).SizeFlagsHorizontal = SizeFlags.ShrinkCenter; name.AddThemeConstantOverride("line_spacing", 1); }
    }
}

/// <summary>The tutorial for somebody who has already begun it: go on, start again, or pick a chapter.</summary>
public partial class LessonsPage : MenuPage
{
    SaveInfo? kept; public override float Silver => .12f; public override void Enter() { if (kept != null) GoOn(); else Start(0); }
    void GoOn() { if (Menu.Open(LocalMatch.LessonSave) is { }) { LocalMatch.Delete(LocalMatch.LessonSave); Menu.Go(new LessonsPage()); } }
    void Start(int chapter) => Menu.Main.Enter(Teach.Lesson(chapter));
    public static SaveInfo? Kept() => LocalMatch.Saves().Find(s => s.Name == LocalMatch.LessonSave && s is { Problem: null, Over: false, Lesson: not null });
    public override void _Ready()
    {
        kept = Kept(); var col = Frame("Tutorial", 980); var box = Plate(col, 28); box.GetParent<Control>().Min(980).SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        var (his, list) = Teach.Stage(box, kept != null ? "There you are, dominus" : "Once more, dominus, with feeling", kept is { Lesson: { } l } ? $"We stopped in chapter {l.Chapter + 1}, “{Guide.Chapters[l.Chapter].Name}”. I have kept your chair warm." : "We can start from the beginning, or you pick the chapter that you want to hear again.", 264);
        his.Add(Kit.Gap(0)); Teach.Address(his, false); box.Add(Kit.Gap(6)); var row = box.Add(Kit.Row(10)); if (kept != null) row.Add(Kit.Button("Go on", GoOn, look: Look.Primary, icon: "play")).Grow().Min(0, 48); row.Add(Kit.Button("Start from the beginning", () => Start(0), look: kept == null ? Look.Primary : Look.Normal, icon: "lesson")).Grow().Min(0, 48);
        list.Add(Kit.Heading("Or start at a chapter")); Teach.Chapters(list, kept?.Lesson!.Learned ?? (Teach.Done ? [.. Enumerable.Range(0, Guide.Chapters.Length)] : []), kept?.Lesson!.Chapter ?? -1, n => { if (n == kept?.Lesson!.Chapter) GoOn(); else Start(n); }, "Click to start a new tutorial match here.");
    }
}
