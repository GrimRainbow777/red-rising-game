using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>The saved matches, newest first.</summary>
public partial class LoadPage : MenuPage
{
    List<SaveInfo> saves = []; string? doomed; VBoxContainer list = null!;

    public override void _Ready()
    {
        saves = LocalMatch.Saves(); var col = Frame("Load a match"); list = Kit.Col(8).Grow();
        if (saves.Count == 0) { Nothing(col); return; }
        var scroll = col.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }).Min(Wide + 16); scroll.SizeFlagsVertical = SizeFlags.ExpandFill;
        var pad = scroll.Add(Kit.Pad(0, 0, 16, 0)).Grow(); pad.Add(list); Build();
    }
    void Nothing(Container col)
    {
        col.Add(Kit.Label("There are no saved matches yet.", 18)); col.Add(Kit.Label("A match saves itself after every turn, and you can save it under a name of your own from the menu in the match.", 16, Ui.Dim));
        col.Add(Kit.Button("New match", () => Menu.Go(new SetupPage()), look: Look.Primary)).SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
    }

    void Build() { list.Clear(); foreach (var s in saves) list.Add(s.Name == doomed ? Sure(s) : Row(s)); }
    static string NameOf(SaveInfo s) => s.Name == LocalMatch.AutoSave ? "Automatic save" : s.Name;

    Control Row(SaveInfo s)
    {
        var tile = new Tile(() => Open(s), tint: s.Config is { } k ? Ui.Of(Player(k)) : null) { Disabled = s.Problem != null }; var row = tile.Body.Add(Kit.Row(16));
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
        var tile = new Tile { Disabled = true }; var row = tile.Body.Add(Kit.Row(10)); row.Add(Kit.Badge("trash", Ui.Bad, 48)); row.Add(Kit.Gap(0)).Min(-4);
        var col = row.Add(Kit.Col(0)).Grow().Mid(); var name = col.Add(Kit.Label($"Delete “{NameOf(s)}”?", 18, Ui.Text, Ui.Semi)); name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; col.Add(Kit.Label("It cannot be brought back.", 15, Ui.Dim));
        row.Add(Kit.Button("Keep it", () => { doomed = null; Build(); })).Mid(); row.Add(Kit.Button("Delete", () => { LocalMatch.Delete(s.Name); Menu.Go(new LoadPage()); }, look: Look.Danger, icon: "trash")).Mid(); return tile;
    }
    void Open(SaveInfo s) { if (Menu.Open(s.Name) is { } problem) { saves[saves.IndexOf(s)] = s with { Config = null, Problem = problem }; Build(); } }

    public override void Back() { if (doomed == null) base.Back(); else { doomed = null; Build(); } }
}
