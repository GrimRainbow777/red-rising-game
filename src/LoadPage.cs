using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>The saved matches, newest first.</summary>
public partial class LoadPage : MenuPage
{
    /// <summary>A save that has just turned out to be damaged, which its first lines do not show.</summary>
    public SaveInfo? Broken; List<SaveInfo> saves = []; string? doomed; VBoxContainer list = null!;

    public override void _Ready()
    {
        saves = LocalMatch.Saves(); if (Broken is { } b) saves = [.. saves.Select(s => s.Name == b.Name ? b : s)]; var col = Frame("Load a match"); list = Kit.Col(8).Grow();
        if (saves.Count == 0) { Nothing(col); return; }
        var scroll = col.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }).Min(Wide + 16); scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        var pad = scroll.Add(Kit.Pad(0, 0, 16, 0)).Grow(); pad.Add(list); Build();
    }
    void Nothing(Container col)
    {
        var box = Plate(col, 24); box.GetParent<Control>().Min(620).SizeFlagsHorizontal = SizeFlags.ShrinkBegin; box.Add(Kit.Label("There are no saved matches yet.", 20, Ui.Text, Ui.Semi));
        box.Add(Kit.Label("A match saves itself after every turn, and you can save it under a name of your own from the menu in the match.", 16, Ui.Dim, wrap: true)); box.Add(Kit.Gap(4));
        box.Add(Kit.Button("New match", () => Menu.Go(new SetupPage()), look: Look.Primary)).SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
    }

    void Build() { list.Clear(); foreach (var s in saves) list.Add(s.Name == doomed ? Sure(s) : Row(s)); }
    /// <summary>The full name, which may be too long for the row, and who takes part.</summary>
    static string Tip(SaveInfo s)
    {
        string All(bool human) => string.Join(", ", s.Config!.Seats.Where(x => x.Human == human).Select(x => Lore.Of(x.House).Name)); if (s.Config is not { } c) return "";
        return $"{NameOf(s)}\nPlayed by you{(c.Seats.Count(x => x.Human) > 1 ? " and friends" : "")}: {All(true)}.{(c.Seats.All(x => x.Human) ? "" : $"\nPlayed by the computer: {All(false)}.")}\nComputer Houses: {c.Difficulty}.";
    }
    static string NameOf(SaveInfo s) => s.Name switch { LocalMatch.AutoSave => "Automatic save", LocalMatch.LessonSave => "Tutorial", _ => s.Name };

    Control Row(SaveInfo s)
    {
        var tile = new MenuCard(() => Open(s), Tip(s), tint: s.Config is { } k ? Ui.Ink(Player(k)) : null) { Disabled = s.Problem != null }; var row = tile.Body.Add(Kit.Row(16));
        row.Add(s.Config is { } c ? Kit.Badge(Player(c), 48) : Kit.Badge("lock", Ui.Mute, 48));
        var col = row.Add(Kit.Col(0)).Grow().Mid(); var name = col.Add(Kit.Label(NameOf(s), 18, s.Problem == null ? Ui.Text : Ui.Dim, Ui.Semi)); name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        col.Add(Kit.Label(s.Problem ?? $"House {Lore.Of(Player(s.Config!)).Name}, {TurnOf(s)}, {Lore.NameOf(s.Config!.Map)}", 15, s.Problem == null ? Ui.Dim : Ui.Bad));
        if (s.Config is { } all) { var others = row.Add(Kit.Row(4)); foreach (var o in all.Seats.Where(o => o.House != Player(all))) others.Add(Kit.Badge(o.House, 24)); }
        var when = row.Add(Kit.Label(When(s.When), 15, Ui.Dim)).Mid().Min(150); when.HorizontalAlignment = HorizontalAlignment.Right;
        row.Add(Kit.IconButton("trash", () => { doomed = s.Name; Build(); }, "Delete this save")).Mid(); return tile;
    }
    /// <summary>The same row, asking for a second click before the file is gone.</summary>
    Control Sure(SaveInfo s)
    {
        var tile = new MenuCard { Disabled = true }; var row = tile.Body.Add(Kit.Row(16)); row.Add(Kit.Badge("trash", Ui.Bad, 48));
        var col = row.Add(Kit.Col(0)).Grow().Mid(); var name = col.Add(Kit.Label($"Delete “{NameOf(s)}”?", 18, Ui.Text, Ui.Semi)); name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; col.Add(Kit.Label("It cannot be brought back.", 15, Ui.Dim));
        // The safe answer lies under the pointer, so a double click on the trash can deletes nothing.
        var answers = row.Add(Kit.Row(8)).Mid(); answers.Add(Kit.Button("Delete", () => { LocalMatch.Delete(s.Name); Menu.Go(new LoadPage()); }, look: Look.Danger, icon: "trash")); answers.Add(Kit.Button("Keep it", () => { doomed = null; Build(); })); return tile;
    }
    void Open(SaveInfo s) { if (Menu.Open(s.Name) is { } problem) { saves[saves.IndexOf(s)] = s with { Config = null, Problem = problem }; Build(); } }

    public override void Back() { if (doomed == null) base.Back(); else { doomed = null; Build(); } }
}
