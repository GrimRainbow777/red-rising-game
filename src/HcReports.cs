using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Every report of the match as the Politico files it, without any picture: one plain line for each piece of news, the newest turn first, to be read in one go or searched by subject.
/// It lies over the box, and whatever names a province leads to it on the map.
/// </summary>
public partial class HcReports : PanelContainer
{
    enum Topic { All, War, Politics, Rising }
    readonly GameScreen game = null!; readonly Action back = () => { }; Topic topic; int shown; List<IGrouping<int, News>> turns = []; readonly VBoxContainer page = Kit.Col(12); Container list = null!; ScrollContainer? scroll;
    public HcReports() { }
    public HcReports(GameScreen g, Action back) { (game, this.back) = (g, back); AddThemeStyleboxOverride("panel", Kit.Shared("hc reports", () => Ui.Box(new Color(.034f, .036f, .043f, .985f), 0, Ui.Line))); this.Add(Kit.Pad(24, 18, 14, 14)).Add(page); Build(); }

    static bool About(News n, Topic t) => t switch { Topic.All => true, Topic.War => n.Kind == NewsKind.War, Topic.Politics => n.Kind == NewsKind.Politics, _ => n.Kind == NewsKind.Rising };
    public void Roll(int by) { if (scroll != null) scroll.ScrollVertical += by; }
    void Build()
    {
        page.Clear(); var all = game.V.Me.News; int last = Broadcast.Last(game.V); (Topic, string, string) Tab(Topic t, string name) => (t, $"{name}  {all.Count(n => About(n, t))}", "");
        var head = page.Add(Kit.Row(14)); head.Add(Kit.Label("All reports", 22, Ui.Text, Ui.Title)); var say = head.Add(Kit.Label("What happened, without the pictures.", 15, Ui.Dim)).Grow(); say.ClipText = true;
        head.Add(Kit.Choice([Tab(Topic.All, "All"), Tab(Topic.War, "War"), Tab(Topic.Politics, "Politics"), Tab(Topic.Rising, "The Rising")], topic, t => { topic = t; shown = 0; Build(); })); head.Add(Kit.IconButton("close", back, "Back to the HC\nEsc", 36)); page.Add(Kit.Ticks());
        scroll = page.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Grow(true, true); scroll.GetVScrollBar().CustomMinimumSize = new(6, 0); list = scroll.Add(Kit.Pad(0, 2, 10, 6)).Grow(true, true).Add(Kit.Col(16)).Grow();
        // News reaches the player at the start of the next turn. What a turn begins with, such as the end of a truce, belongs to the turn before as well.
        turns = [.. all.Where(n => About(n, topic)).GroupBy(n => Math.Clamp(n.Turn, 1, last)).OrderByDescending(g => g.Key)]; More();
        if (turns.Count == 0) list.Add(Kit.Label(topic switch { Topic.War => "No blood has been spilled so far.", Topic.Rising => "Nobody has spoken of the Rising yet.", _ => "Nothing has happened yet." }, 16, Ui.Dim));
    }
    /// <summary>Adds the next few turns. A long history is not built before somebody asks for it.</summary>
    void More()
    {
        for (int rows = 0; shown < turns.Count && rows < 40; shown++) { Turn(turns[shown].Key, turns[shown]); rows += turns[shown].Count(); }
        if (shown == turns.Count) return; Button more = null!; more = list.Add(Kit.Button("Show earlier turns", () => { more.QueueFree(); list.RemoveChild(more); More(); }, look: Look.Ghost)); more.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
    }
    void Turn(int turn, IEnumerable<News> news)
    {
        bool fresh = turn == Broadcast.Last(game.V); var row = list.Add(Kit.Row(16)); var side = row.Add(Kit.Col(-5)).Min(52); foreach (var (text, size, font) in new[] { ("Turn", 14, Ui.Cond), ($"{turn}", 28, Ui.CondBold) }) side.Add(Kit.Label(text, size, fresh ? Ui.Text : Ui.Dim, font)).HorizontalAlignment = HorizontalAlignment.Right;
        row.Add(new ColorRect { Color = fresh ? Ui.Text : Ui.Line, CustomMinimumSize = new(1, 0) }.Quiet()); var rows = row.Add(Kit.Col(0)).Grow();
        foreach (var n in news) { var (icon, tone) = GameScreen.Tone(n.Kind); int at = n.Region; World? all = at >= 0 && n.Tale is { } t && Hc.Whole(t.Tag) ? Lore.Regions[at].World : null; rows.Add(new HcReport(icon, tone, n.Text, fresh ? Ui.Text : Ui.Text.Lerp(Ui.Dim, .5f), at < 0 || at >= game.V.Regions.Count ? "" : all is { } w ? Lore.Of(w).Name : GameScreen.Place(at), () => { game.CloseWindow(); if (all != null) game.Visit(all); else game.Select(at, true); })); }
    }
}

/// <summary>One report. When it names a province the whole row is a button.</summary>
public partial class HcReport : RichButton
{
    readonly Control? inside;
    public HcReport() { }
    public HcReport(string icon, Color tone, string text, Color ink, string place, Action go)
    {
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared("hc report " + s, () => Ui.Box(s is "hover" or "pressed" ? new Color(1, 1, 1, .08f) : Colors.Transparent))); FocusMode = FocusModeEnum.None;
        var pad = this.Add(Kit.Pad(8, 5, 8, 6).Quiet()).Fill(); var row = pad.Add(Kit.Row(12).Quiet()); var i = row.Add(Kit.Icon(icon, 17, tone)).Min(17, 22); i.SizeFlagsVertical = SizeFlags.ShrinkBegin; row.Add(Kit.Label(text, 16, ink, wrap: true)).Quiet();
        var to = row.Add(Kit.Label(place, 14, Ui.Dim)).Quiet().Min(136, 22); to.HorizontalAlignment = HorizontalAlignment.Right; to.SizeFlagsVertical = SizeFlags.ShrinkBegin; to.ClipText = true; to.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        if (place != "") { Pressed += go; TooltipText = $"Show {place} on the map"; } else Disabled = true; inside = pad; pad.MinimumSizeChanged += Fit; Fit();
    }
    void Fit() { if (inside != null) CustomMinimumSize = new(0, Math.Max(32, inside.GetCombinedMinimumSize().Y)); }
}
