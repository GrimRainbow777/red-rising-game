using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What this computer knows about its player as a pupil. It lies in a small file next to the saves.</summary>
public static class Teach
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
    public static string[] Seen { get => Get("seen", Array.Empty<string>()); set => Set("seen", value); }
    /// <summary>True for somebody who has never been here before.</summary>
    public static bool Fresh => !Done && !Godot.FileAccess.FileExists(MatchSetup.File) && LocalMatch.Saves().Count == 0;

    /// <summary>How the steward speaks to the player. His lines are written with "dominus", and Speak turns them round for a domina.</summary>
    public static bool Domina { get => Get("domina", false); set => Set("domina", value); }
    public static string Speak(string text) => Domina ? text.Replace("ominus", "omina") : text;
    /// <summary>The question how the steward should speak, for the pages where he introduces himself.</summary>
    public static void Address(Container into)
    {
        var row = into.Add(Kit.Row(14)); row.Add(Kit.Label("How should he speak to you?", 16, Ui.Dim)).Mid(); var here = row.Add(Kit.Row(0)).Min(260); Show();
        void Show() { here.Clear(); here.Add(Kit.Choice([(false, "Dominus", "The word of the lower Colors for a Gold lord"), (true, "Domina", "The word of the lower Colors for a Gold lady")], Domina, x => { Domina = x; Show(); })).Grow(); }
    }

    /// <summary>The first real match after the lessons: small, gentle, and not too long.</summary>
    public static MatchConfig First => new() { Seed = (ulong)Random.Shared.NextInt64(1, 1_000_000), Turns = 40, Difficulty = Difficulty.Gentle, Map = MapSize.Mars, HomeStarts = true, Seats = [new(HouseId.Augustus, true), new(HouseId.Bellona, false), new(HouseId.Julii, false)] };
    public static LocalMatch Lesson(int chapter = 0) { var m = LocalMatch.NewLesson(); if (chapter > 0) { m.Prepare(s => { Tutorial.CatchUp(s, chapter); return true; }); m.Lesson!.Chapter = chapter; } return m; }

    /// <summary>The nine chapters with what is behind the player, what is going on and what comes. Pick is called with a chapter that the player wants to jump to.</summary>
    public static void Chapters(Container into, ICollection<int> learned, int now, Action<int> pick, string verb)
    {
        var grid = into.Add(new GridContainer { Columns = 3 }); grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8);
        for (int i = 0; i < Guide.Chapters.Length; i++)
        {
            var c = Guide.Chapters[i]; int n = i; bool here = i == now, done = learned.Contains(i) && !here; var card = grid.Add(new MenuCard(() => pick(n), $"{c.Name}\n{c.Goal}\n{(here ? "You are here." : verb)}", here, pad: 12)).Grow(); card.Min(232);
            var row = card.Body.Add(Kit.Row(10)); row.Add(done ? Kit.Badge("check", Ui.Good, 34) : Kit.Badge(c.Icon, here ? Ui.Accent : Ui.Dim, 34)); var col = row.Add(Kit.Col(-1)).Grow().Mid();
            col.Add(Kit.Label($"{i + 1}. {c.Name}", 16, done ? Ui.Dim : Ui.Text, Ui.Semi)); col.Add(Kit.Label(here ? "You are here" : done ? "Learned" : "Still to come", 14, here ? Ui.Accent : done ? Ui.Good : Ui.Dim));
        }
    }
    /// <summary>Festus, and what he has to say, for the top of a page or a dialog.</summary>
    public static VBoxContainer Says(Container into, string title, string text, int face = 96, int size = 26)
    {
        var row = into.Add(Kit.Row(20)); row.Add(Steward.Portrait(face)); var col = row.Add(Kit.Col(4)).Grow().Mid(); col.Add(Kit.Label(Speak(title), size, Ui.Text, Ui.Title, true)); col.Add(Kit.Label(Speak(text), 17, new Color("cdd6e4"), wrap: true)); return col;
    }
}

/// <summary>The list of lessons inside the tutorial match, and the last page after it.</summary>
public static class LessonDialog
{
    public static void Show(GameScreen g)
    {
        var guide = g.Guide!; var l = g.Match.Lesson!; int now = l.Chapter; bool over = g.V.Over; var c = g.Dialog(840); c.AddThemeConstantOverride("separation", 16);
        void Close() { g.CloseModal(); g.Refresh(); g.NextDecision(); }
        Teach.Says(c, "The lessons", "Leave whenever you like, dominus. I keep a list, and I have never lost one. The match and your plans will wait for you.", 76);
        Teach.Chapters(c, l.Learned, now, n => { if (n == now || over) { Close(); return; } g.CloseModal(); guide.SkipTo(n); }, "Click to go there. What you miss on the way is given to you.");
        var row = c.Add(Kit.Row(10)); row.Add(Kit.Button("Go on", () => { if (l.Paused) guide.Pause(false); Close(); }, look: Look.Primary, icon: "play")).Grow().Min(0, 46);
        if (!over && !l.Paused) row.Add(Kit.Button("Pause the lessons", () => { guide.Pause(true); Close(); }, tip: "Pause the lessons\nPlay on alone for a while. Festus waits in a corner until you call him.", icon: "endturn")).Grow().Min(0, 46);
        if (!over && now < Guide.Chapters.Length - 1) row.Add(Kit.Button("I know this, skip it", () => { g.CloseModal(); guide.SkipTo(now + 1); }, tip: "Skip this chapter\nGoes on with the next one. You still get what this one would have brought you.", icon: "check")).Grow().Min(0, 46);
        row.Add(Kit.Button("Leave to menu", () => { guide.Keep(); g.Main.ShowMenu(); }, tip: "Leave to menu\nYou can go on from exactly here on another day.", icon: "menu")).Grow().Min(0, 46);
        c.Add(new Keys(k => { if (k == Key.Escape) { Close(); return true; } return false; }));
    }

    /// <summary>What was learned, in one line for each chapter, and the way into a real match.</summary>
    public static void Finish(GameScreen g)
    {
        var c = g.Dialog(860); c.AddThemeConstantOverride("separation", 14);
        Teach.Says(c, "That is all I can teach you, dominus", "The rest is practice, luck and good tailoring. If you forget something, the question mark at the top knows it. In your first match I will leave you a note now and then.", 96);
        var grid = c.Add(new GridContainer { Columns = 2 }); grid.AddThemeConstantOverride("h_separation", 28); grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var x in Guide.Chapters) { var r = grid.Add(Kit.Row(11)).Grow(); r.Min(388); r.Add(Kit.Icon(x.Icon, 24, Ui.Accent)); var col = r.Add(Kit.Col(-1)).Grow(); col.Add(Kit.Label(x.Name, 16, Ui.Text, Ui.Semi)); col.Add(Kit.Label(x.Learned, 15, Ui.Dim, wrap: true)); }
        c.Add(Kit.Rule()); var line = c.Add(Kit.Row(10)); line.Add(Kit.Icon("globe", 22, Ui.Accent)); line.Add(Kit.Label("A good first match: Mars, 40 turns, two gentle rivals. It takes an evening.", 16, Ui.Text, wrap: true));
        var row = c.Add(Kit.Row(10)); row.Add(Kit.Button("Play that match", () => g.Main.Start(LocalMatch.New(Teach.First)), look: Look.Primary, icon: "play", tip: "Play that match\nHouse Augustus against House Bellona and House Julii.")).Grow().Min(0, 48);
        row.Add(Kit.Button("Choose for myself", () => g.Main.ShowMenu(true), icon: "claim")).Grow().Min(0, 48); row.Add(Kit.Button("Main menu", () => g.Main.ShowMenu(), icon: "menu")).Grow().Min(0, 48);
        c.Add(new Keys(k => { if (k == Key.Escape) { Dialogs.End(g); return true; } return false; }));
    }
}

/// <summary>Stands once before the first match of a new player.</summary>
public partial class OfferPage : MenuPage
{
    public override void Enter() => Learn();
    void Learn() => Menu.Main.Start(Teach.Lesson());
    public override void _Ready()
    {
        Teach.Offered = true; var col = Frame("Before you begin"); var box = Plate(col, 26); box.GetParent<Control>().Min(760).SizeFlagsHorizontal = SizeFlags.ShrinkBegin; box.AddThemeConstantOverride("separation", 18);
        Teach.Says(box, "May I show you around first?", "I am Festus, the Copper who runs your household, dominus. This game has many parts, and they are easier one at a time. We play a small match together, and I stay beside you until you have won it. It takes about 45 minutes, and you can stop at any time.", 132); Teach.Address(box);
        var row = box.Add(Kit.Row(12)); row.Add(Kit.Button("Yes, teach me", Learn, look: Look.Primary, icon: "play")).Min(230, 50); row.Add(Kit.Button("No, I will find my own way", () => Menu.Go(new SetupPage()))).Min(250, 50);
        box.Add(Kit.Label("You will find the tutorial at the top of the main menu if you change your mind.", 15, Ui.Dim, wrap: true));
    }
}

/// <summary>The tutorial for somebody who has already begun it: go on, start again, or pick a chapter.</summary>
public partial class LessonsPage : MenuPage
{
    SaveInfo? kept; public override void Enter() { if (kept != null) GoOn(); else Start(0); }
    void GoOn() { if (Menu.Open(LocalMatch.LessonSave) is { }) { LocalMatch.Delete(LocalMatch.LessonSave); Menu.Go(new LessonsPage()); } }
    void Start(int chapter) => Menu.Main.Start(Teach.Lesson(chapter));
    public static SaveInfo? Kept() => LocalMatch.Saves().Find(s => s.Name == LocalMatch.LessonSave && s is { Problem: null, Over: false, Lesson: not null });
    public override void _Ready()
    {
        kept = Kept(); var col = Frame("Tutorial"); var box = Plate(col, 26); box.GetParent<Control>().Min(860).SizeFlagsHorizontal = SizeFlags.ShrinkBegin; box.AddThemeConstantOverride("separation", 18);
        Teach.Says(box, kept != null ? "There you are, dominus" : "Once more, dominus, with feeling", kept is { Lesson: { } l } ? $"We stopped in chapter {l.Chapter + 1}, “{Guide.Chapters[l.Chapter].Name}”. I have kept your chair warm." : "We can start from the beginning, or you pick the chapter that you want to hear again.", 110); Teach.Address(box);
        var row = box.Add(Kit.Row(12)); if (kept != null) row.Add(Kit.Button("Go on", GoOn, look: Look.Primary, icon: "play")).Min(200, 48); row.Add(Kit.Button("Start from the beginning", () => Start(0), look: kept == null ? Look.Primary : Look.Normal, icon: "undo")).Min(250, 48);
        box.Add(Kit.Heading("Or start at a chapter")); Teach.Chapters(box, kept?.Lesson!.Learned ?? (Teach.Done ? [.. Enumerable.Range(0, Guide.Chapters.Length)] : []), kept?.Lesson!.Chapter ?? -1, n => { if (n == kept?.Lesson!.Chapter) GoOn(); else Start(n); }, "Click to start a new tutorial match here.");
    }
}
