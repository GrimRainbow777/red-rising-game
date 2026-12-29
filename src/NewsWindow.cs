using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>What happened, newest turn first. Rows that name a province lead to it.</summary>
public sealed class NewsWindow : GameWindow
{
    public override string Title => "News";
    public override string Icon => "news";
    public override bool Spends => false;
    // As tall as the news needs, so that the first turns do not leave an empty page.
    public override Vector2 Size => new(1040, Math.Clamp(180 + 34 * Game.V.Me.News.Count + 24 * Game.V.Me.News.GroupBy(n => n.Turn).Count(), 340, 800));

    enum Topic { All, War, Politics, Rising }
    Topic topic; int shown;
    List<IGrouping<int, News>> turns = []; Container list = null!;

    static bool About(News n, Topic t) => t switch { Topic.All => true, Topic.War => n.Kind == NewsKind.War, Topic.Politics => n.Kind == NewsKind.Politics, _ => n.Kind == NewsKind.Rising };

    public override void Build(Container body)
    {
        var col = body.Add(Kit.Col(18)); var all = Game.V.Me.News; (Topic, string, string) Tab(Topic t, string name) => (t, $"{name}  {all.Count(n => About(n, t))}", "");
        col.Add(Kit.Choice([Tab(Topic.All, "All"), Tab(Topic.War, "War"), Tab(Topic.Politics, "Politics"), Tab(Topic.Rising, "The Rising")], topic, t => { topic = t; shown = 0; body.Clear(); Build(body); }));
        list = col.Add(Kit.Col(20)).Grow(true, true);
        // News reaches the player at the start of the next turn, so the last turn is the new one. What a turn begins with, such as the end of a truce, belongs to it as well.
        turns = all.Where(n => About(n, topic)).GroupBy(n => Math.Max(1, Math.Min(n.Turn, Game.V.Turn - 1))).OrderByDescending(g => g.Key).ToList();
        if (turns.Count == 0) list.Add(Kit.Label(topic switch { Topic.War => "No blood has been spilled so far.", Topic.Rising => "Nobody has spoken of the Rising yet.", _ => "Nothing has happened yet." }, 16, Ui.Dim)).HorizontalAlignment = HorizontalAlignment.Center;
        int before = shown; shown = 0; do More(); while (shown < before);
    }
    /// <summary>Adds the next few turns to the list. A long history is not built before the player asks for it.</summary>
    void More()
    {
        for (int rows = 0; shown < turns.Count && rows < 50; shown++) { Turn(turns[shown].Key, turns[shown]); rows += turns[shown].Count(); }
        if (shown == turns.Count) return; Button more = null!; more = list.Add(Kit.Button("Show earlier turns", () => { more.QueueFree(); list.RemoveChild(more); More(); }, look: Look.Ghost)); more.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
    }
    void Turn(int turn, IEnumerable<News> news)
    {
        bool fresh = turn >= Game.V.Turn - 1; var row = list.Add(Kit.Row(16)); var side = row.Add(Kit.Col(-4)).Min(64); var a = side.Add(Kit.Label(fresh ? "New, turn" : "Turn", 15, fresh ? Ui.Accent : Ui.Dim, Ui.Cond)); a.HorizontalAlignment = HorizontalAlignment.Right; var b = side.Add(Kit.Label($"{turn}", 28, fresh ? Ui.Accent : Ui.Dim, Ui.CondBold)); b.HorizontalAlignment = HorizontalAlignment.Right;
        row.Add(new ColorRect { Color = fresh ? Ui.Accent : Ui.Line, CustomMinimumSize = new(2, 0) }).Quiet(); var rows = row.Add(Kit.Col(2)).Grow(); foreach (var n in news) Item(rows, n, fresh);
    }
    void Item(Container c, News n, bool fresh)
    {
        var (icon, tone) = GameScreen.Tone(n.Kind); bool leads = n.Region >= 0 && n.Region < Game.V.Regions.Count;
        c.Add(new NewsRow(icon, tone, n.Text, fresh ? Ui.Text : Ui.Text.Lerp(Ui.Dim, .5f), leads ? GameScreen.Place(n.Region) : "", () => { Game.CloseWindow(); Game.Select(n.Region, true); }));
        // The duels of the last turn can be read round by round.
        if (n.Kind == NewsKind.Politics && fresh && Game.V.Happenings.FirstOrDefault(h => h.Kind == HappeningKind.Duel && h.Text == n.Text) is { } duel && DuelStrip.Of(Game, duel) is { } strip) c.Add(Kit.Pad(40, 0, 10, 6)).Add(strip);
    }
}

/// <summary>One piece of news. When it names a province the whole row is a button.</summary>
public partial class NewsRow : RichButton
{
    readonly Control? inside;
    public NewsRow() { }
    public NewsRow(string icon, Color tone, string text, Color color, string place, Action go)
    {
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared("news " + s, () => Ui.Box(s is "hover" or "pressed" ? Ui.Raised : Colors.Transparent, 0, null, 0, 5)));
        var pad = this.Add(Kit.Pad(10, 6, 10, 6).Quiet()).Fill(); var row = pad.Add(Kit.Row(12).Quiet()); row.Add(Kit.Icon(icon, 18, tone)); row.Add(Kit.Label(text, 16, color, wrap: true)).Quiet();
        if (place != "") { var to = row.Add(Kit.Row(5).Quiet()); to.Add(Kit.Icon("map", 15, Ui.Dim)); to.Add(Kit.Label(place, 14, Ui.Dim)).Quiet(); Pressed += go; TooltipText = "Show it on the map"; } else { Disabled = true; FocusMode = FocusModeEnum.None; }
        inside = pad; pad.MinimumSizeChanged += Fit; Fit();
    }
    void Fit() { if (inside != null) CustomMinimumSize = new(0, inside.GetCombinedMinimumSize().Y); }
}
