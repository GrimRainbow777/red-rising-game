using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The menu inside a match, with its pages for saving and leaving.</summary>
public static class PauseDialog
{
    /// <param name="saved">What the last save said, shown under the buttons.</param>
    public static void Show(GameScreen g, string saved = "")
    {
        if (!g.Busy) g.Say("ui_open", 1, -2); var v = g.V; var c = Page(g, "Paused", $"{g.HouseName(v.Seat)}, turn {v.Turn} of {v.Turns}", 540); void Again() => Show(g, saved);
        Button Item(Container to, string text, string icon, Action press, Look look = Look.Normal, string tip = "")
        {
            var b = to.Add(Kit.Button(text, press, tip: tip == "" ? "" : text + "\n" + tip, look: look, icon: icon)).Grow().Min(0, 46); b.Alignment = HorizontalAlignment.Left; b.AddThemeConstantOverride("h_separation", 13); b.AddThemeConstantOverride("icon_max_width", 20); b.AddThemeFontSizeOverride("font_size", 17); return b;
        }
        var top = Item(c, "Resume", "", g.CloseModal, Look.Primary, "Esc"); top.Min(0, 54); top.AddThemeFontSizeOverride("font_size", 20); top.Alignment = HorizontalAlignment.Center;
        if (g.Guide != null) Item(c, "Lessons", "lesson", () => LessonDialog.Show(g), tip: "What you have learned and what is still to come.");
        var pair = c.Add(Kit.Row(10)); Item(pair, "Save game", "save", () => Save(g)); Item(pair, "How to play", "help", () => Dialogs.Help(g, false, Again)); Item(pair, "Sound", "sound", () => Sounds(g));
        // The choices of this computer stand in one table, so that their buttons line up.
        c.Add(Kit.Gap(2)); c.Add(Kit.Heading("Settings")); var set = c.Add(Kit.Col(8)); void Setting(string icon, string text, Control choice) { var r = set.Add(Kit.Row(12)); r.Add(Kit.Icon(icon, 20, Ui.Dim)); r.Add(Kit.Label(text, 16, Ui.Text)).Grow(); r.Add(choice).Min(306); }
        bool full = Settings.Full; Setting("fullscreen", "Screen", Kit.Choice([(true, "Full screen", "Full screen\nF11"), (false, "Window", "In a window\nF11")], full, on => { Settings.Full = on; Again(); }));
        Setting("graphics", "Graphics", Kit.Choice(Settings.Graphics, Settings.Level, level => { Settings.Level = level; Again(); }));
        Setting("map", "Map", Kit.Choice([(false, "Globe", "The globe\nThe worlds as they hang in the sky. Key: M"), (true, "Flat map", "The flat map\nAll provinces of a world in sight at once. Every match opens with it until you change it back. Key: M")], g.Guide == null ? Settings.Flat : g.Map.Flat, flat => { if (g.Map.Unrolls) { if (g.Map.Flat != flat) g.Unroll(); } else g.Map.Flat = flat; if (g.Guide == null) Settings.Flat = flat; Again(); }));
        Setting("globe", "Camera", Kit.Choice([(false, "Follows the news", "The camera follows\nWhile a turn is played back, it turns the globe to each province in the news, and flies to other worlds."), (true, "Stays", "The camera stays\nThe map never turns or moves by itself. The HC still tells you everything that happened, and marks it wherever you can see it.")], Settings.Steady, on => { Settings.Steady = on; Again(); }));
        Setting("live", "Films", Kit.Choice([(Films.Always, "Every turn", "A film every turn\nThe greatest battle, duel or Triumph of every turn becomes a film. A click skips it."), (Films.New, "New scenes", "Only new scenes\nEach kind of scene is filmed once in a match. Only an Iron Rain that takes the throne and the death of your champion are filmed every time. Everything else is told on the map."), (Films.Never, "Never", "No films\nEverything is told on the map.")], Settings.Show, when => { Settings.Show = when; Again(); }));
        if (Settings.Show != Films.Never) Setting("rain", "Rain ceremony", Kit.Choice([(Ceremony.Always, "Always", "Always show it\nThe call, the volunteers, the blessing and the tubes come before every Iron Rain of yours. A click skips them."), (Ceremony.First, "Once", "Show it once\nThe ceremony comes before your first Iron Rain in a match. The others fall at once."), (Ceremony.Never, "Never", "Never show it\nEvery Iron Rain falls at once.")], Settings.Rite, when => { Settings.Rite = when; Again(); }));
        if (g.Politico.Here) Setting("politico", "Your Politico", Kit.Choice([(Speaking.Always, "Speaks up", "Speaks up\nBrings you one matter a turn, if there is one that you should know of, and says during the news what a move of others means for you."), (Speaking.Urgent, "If urgent", "Only when it is urgent\nSpeaks up only when the match or your seat is at stake."), (Speaking.Asked, "If asked", "Only when asked\nNever speaks first. A click on the portrait above your orders, or the key P, asks for counsel at any time.")], Settings.Politico, when => { Settings.Politico = when; Again(); }));
        if (g.Notes && !v.Over) Setting("lesson", "Festus's notes", Kit.Choice([(true, "On", "Notes on\nA short note when you see something for the first time. They end with your first match."), (false, "Off", "Notes off\nFestus keeps his thoughts to himself.")], Teach.Hints, on => { if (on && !Teach.Hints) g.Add(new Hints(g)); Teach.Hints = on; Again(); }));
        void Out() => Leave(g, "Leave the match?", "Leave", () => g.Main.ShowMenu()); void End() => Leave(g, "Quit the game?", "Quit", Main.Quit);
        c.Add(Kit.Gap(2)); var way = c.Add(Kit.Row(10)); Item(way, "Main menu", "menu", Out); Item(way, "Quit game", "exit", End);
        if (saved != "") Note(c, "check", Ui.Good, saved);
        else if (!v.Over && v.Turn > 1 && g.Match.Kept < v.Turn) Note(c, "warning", Ui.Bad, "The match could not save itself after the last turn. Try to save it under a name of your own.");
        else if (!v.Over) Note(c, "save", Ui.Dim, g.Guide != null ? "The tutorial saves itself all the time, with everything you have planned." : "The match saves itself after every turn. Orders you have only planned are not part of any save.");
        // The switch above has to follow the key, or the next click on it would do the opposite of what it says.
        c.Add(new Keys(k => { if (k == Key.Escape) g.CloseModal(); else if (k == Key.F11) { Settings.Full = !Settings.Full; Again(); } else return false; return true; }));
    }

    static VBoxContainer Page(GameScreen g, string title, string text, int width = 500)
    {
        var c = g.Dialog(width); c.AddThemeConstantOverride("separation", 10); c.Hang(Kit.Badge(g.V.Me.Id, 124), 124);
        var words = c.Add(Kit.Col(0)); words.Add(Kit.Label(title, 30, Ui.Text, Ui.Title, true)).Centred(); if (width > 500) words.Add(Kit.Label(text, 16, Ui.Dim, wrap: true)).Centred();
        c.Add(Kit.Ticks(6)); if (width <= 500) c.Add(Kit.Label(text, 17, Ui.Text, wrap: true)).Centred(); c.Add(Kit.Gap(2)); return c;
    }
    static void Note(VBoxContainer c, string icon, Color tint, string text) { c.Add(Kit.Gap(2)); var r = c.Add(Kit.Row(10)); r.Add(Kit.Icon(icon, 18, tint)); r.Add(Kit.Label(text, 15, icon == "check" ? Ui.Text : Ui.Dim, wrap: true)); }

    static void Sounds(GameScreen g)
    {
        var c = Page(g, "Sound", "How loud each part of the game is. The game remembers it for every match.", 540); Volumes.Fill(c); c.Add(Kit.Gap(4)); c.Add(Kit.Button("Back", () => Show(g), look: Look.Primary)).Grow().Min(0, 44);
        c.Add(new Keys(k => { if (k == Key.Escape) { Show(g); return true; } return false; }));
    }
    static void Save(GameScreen g)
    {
        var v = g.V; var c = Page(g, "Save game", "Give it a name you will recognize next week.");
        var name = c.Add(new LineEdit { Text = $"{Lore.Of(v.Me.Id).Name}, turn {v.Turn}", MaxLength = 48, SelectAllOnFocus = true, CaretBlink = true }).Min(0, 46); SetupPage.Field(name, 18);
        var note = c.Add(Kit.Label("", 15, Ui.Dim, wrap: true)); var row = c.Add(Kit.Row(10)); row.Add(Kit.Button("Back", () => Show(g))).Grow().Min(0, 44); var save = row.Add(Kit.Button("Save", () => { }, look: Look.Primary)).Grow().Min(0, 44); save.Pressed += Write;
        void Check()
        {
            string n = name.Text.Trim(); bool taken = n != "" && LocalMatch.Exists(n), own = LocalMatch.Own(n); save.Disabled = n == "" || own; save.Text = taken ? "Replace" : "Save"; save.TooltipText = n == "" ? "!A save needs a name." : "";
            note.Text = n == "" ? "A save needs a name." : own ? "The game keeps this name for itself." : taken ? "There is a save with this name. It will be replaced." : g.Match.Halfway ? "The save holds the start of this turn. Orders given since are not part of it, also those of your friends." : g.Orders.Count > 0 && !v.Over ? "The orders you have planned this turn are not part of the save." : "You will find it in the main menu.";
        }
        void Write()
        {
            if (save.Disabled) return; string n = name.Text.Trim();
            if (g.Match.SaveAs(n) is { } problem) { g.Say("ui_fail", 5); note.Text = problem; note.AddThemeColorOverride("font_color", Ui.Bad); } else { g.Say("ui_saved", 5); Show(g, $"Saved as “{LocalMatch.SafeName(n)}”."); }
        }
        // The field would keep the first Esc for itself.
        name.GuiInput += e => { if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { name.AcceptEvent(); Show(g); } };
        name.TextChanged += _ => Check(); name.TextSubmitted += _ => Write(); Check(); name.GrabFocus(); c.Add(new Keys(k => { if (k == Key.Escape) { Show(g); return true; } return false; }));
    }

    /// <summary>Asks once more when leaving now would lose something.</summary>
    static void Leave(GameScreen g, string question, string answer, Action go)
    {
        // The tutorial keeps the plans of the turn as well.
        if (g.Guide?.Keep() == null && g.Guide != null) { go(); return; }
        var v = g.V; bool unsaved = g.Match.Kept < v.Turn, others = g.Match.Halfway; int orders = g.Orders.Count; if (v.Over || !unsaved && !others && orders == 0) { go(); return; }
        g.Say("ui_ask", 5); var c = Page(g, question, unsaved ? v.Turn == 1 ? "This is the first turn, and the match has not been saved yet. If you go now, it is gone." : "This turn could not be saved. If you go now, it is lost." : $"The match is saved as it stood at the start of turn {v.Turn}. " + (others ? "Every order given since, also by the other players, will be lost." : orders == 1 ? "The order you have given since will be lost." : $"The {orders} orders you have given since will be lost."));
        var row = c.Add(Kit.Row(10)); row.Add(Kit.Button("Stay", () => Show(g), look: Look.Primary)).Grow().Min(0, 44); if (unsaved) row.Add(Kit.Button("Save first", () => Save(g))).Grow().Min(0, 44); row.Add(Kit.Button(answer, go, look: Look.Danger)).Grow().Min(0, 44);
        c.Add(new Keys(k => { if (k == Key.Escape) { Show(g); return true; } return false; }));
    }
}
