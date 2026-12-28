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
    // As tall as the news needs, so that the first turns do not leave an empty page.
    public override Vector2 Size => new(1040, Math.Clamp(180 + 34 * Game.V.Me.News.Count + 24 * Game.V.Me.News.GroupBy(n => n.Turn).Count(), 340, 800));

    enum Topic { All, War, Politics, Rising }
    Topic topic; int shown = 40;
    Container list = null!;

    static bool About(News n, Topic t) => t switch { Topic.All => true, Topic.War => n.Kind == NewsKind.War, Topic.Politics => n.Kind == NewsKind.Politics, _ => n.Kind == NewsKind.Rising };

    public override void Build(Container body)
    {
        var col = body.Add(Kit.Col(18)); var all = Game.V.Me.News; string Tab(string name, Topic t) => $"{name}  {all.Count(n => About(n, t))}";
        col.Add(Kit.Choice([(Topic.All, Tab("All", Topic.All), ""), (Topic.War, Tab("War", Topic.War), ""), (Topic.Politics, Tab("Politics", Topic.Politics), ""), (Topic.Rising, Tab("The Rising", Topic.Rising), "")], topic, t => { topic = t; shown = 40; Game.Refresh(); }));
        list = col.Add(Kit.Col(20)).Grow(true, true); Fill();
    }

    /// <summary>Adds turns until enough rows are there. A long history is not built before the player asks for it.</summary>
    void Fill()
    {
        list.Clear(); int now = Game.V.Turn, rows = 0; var turns = Game.V.Me.News.Where(n => About(n, topic)).GroupBy(n => Math.Min(n.Turn, now - 1)).OrderByDescending(g => g.Key).ToList();
        if (turns.Count == 0) { var l = list.Add(Kit.Label(topic switch { Topic.War => "No battles so far. It will not last.", Topic.Rising => "Nobody has spoken of the Rising yet.", _ => "Nothing has happened yet." }, 16, Ui.Dim)); l.HorizontalAlignment = HorizontalAlignment.Center; return; }
        foreach (var g in turns)
        {
            if (rows >= shown) { list.Add(Kit.Button("Show earlier turns", () => { shown += 80; Fill(); }, look: Look.Ghost)).SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; return; }
            Turn(g.Key, g.Key == now - 1, g); rows += g.Count();
        }
    }
    void Turn(int turn, bool fresh, IEnumerable<News> news)
    {
        var row = list.Add(Kit.Row(16)); var side = row.Add(Kit.Col(-4)).Min(64); var a = side.Add(Kit.Label(fresh ? "New" : "Turn", 15, fresh ? Ui.Accent : Ui.Dim, Ui.Cond)); a.HorizontalAlignment = HorizontalAlignment.Right; var b = side.Add(Kit.Label($"{Math.Max(1, turn)}", 28, fresh ? Ui.Accent : Ui.Dim, Ui.CondBold)); b.HorizontalAlignment = HorizontalAlignment.Right;
        row.Add(new ColorRect { Color = fresh ? Ui.Accent : Ui.Line, CustomMinimumSize = new(2, 0) }).Quiet(); var rows = row.Add(Kit.Col(2)).Grow(); foreach (var n in news) Item(rows, n, fresh);
    }
    void Item(Container c, News n, bool fresh)
    {
        var (icon, tone) = GameScreen.Tone(n.Kind); bool leads = n.Region >= 0 && n.Region < Game.V.Regions.Count;
        c.Add(new NewsRow(icon, tone, n.Text, fresh ? Ui.Text : Ui.Text.Lerp(Ui.Dim, .5f), leads ? GameScreen.Place(n.Region) : "", () => { Game.CloseWindow(); Game.Select(n.Region, true); }));
    }
}

/// <summary>One piece of news. When it names a province the whole row is a button.</summary>
public partial class NewsRow : RichButton
{
    readonly Control? inside;
    public NewsRow() { }
    public NewsRow(string icon, Color tone, string text, Color color, string place, Action go)
    {
        foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) AddThemeStyleboxOverride(s, Ui.Box(s is "hover" or "pressed" ? Ui.Raised : Colors.Transparent, 0, null, 0, 5));
        var pad = this.Add(Kit.Pad(10, 6, 10, 6).Quiet()).Fill(); var row = pad.Add(Kit.Row(12).Quiet()); row.Add(Kit.Icon(icon, 18, tone)); row.Add(Kit.Label(text, 16, color, wrap: true)).Quiet();
        if (place != "") { var to = row.Add(Kit.Row(5).Quiet()); to.Add(Kit.Icon("map", 15, Ui.Dim)); to.Add(Kit.Label(place, 14, Ui.Dim)).Quiet(); Pressed += go; TooltipText = "Show " + place + " on the map"; } else { Disabled = true; FocusMode = FocusModeEnum.None; }
        inside = pad; pad.MinimumSizeChanged += Fit; Fit();
    }
    void Fit() { if (inside != null) CustomMinimumSize = new(0, inside.GetCombinedMinimumSize().Y); }
}
