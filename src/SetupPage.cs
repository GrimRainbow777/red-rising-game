using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>New match. The planet beside the choices is the home of the chosen House.</summary>
public partial class SetupPage : MenuPage
{
    readonly MatchSetup m = MatchSetup.Last(); bool more;
    Label length = null!, summary = null!; Container presets = null!; MarginContainer beside = null!; LineEdit? seed;
    const int Choices = 1088, Beside = Edge + Choices + 28;

    public override Color Tint => Ui.Ink(m.House);
    public override World World => m.HomeOf(m.House);
    /// <summary>Right of the choices and above the panel with the button.</summary>
    public override Rect2 Sky(Vector2 size) { float d = Math.Min(size.Y * .60f, (size.X - Beside) * 1.22f); return new((Beside + size.X - Edge - d) / 2 + 24, -d * .04f, d, d); }

    public override void _Ready() { Resized += Fit; Build(); }
    /// <summary>Applies a choice and shows the page again.</summary>
    void Set(Action change) { change(); Menu.Paint(Tint); Menu.Room(); Build(); }

    void Build()
    {
        var keys = Focused(); this.Clear(); var left = Frame("New match", 16); left.GetParent<Control>().AnchorRight = 0; left.GetParent<Control>().OffsetRight = Edge * 2 + Choices;
        Houses(left); Maps(left); var row = left.Add(Kit.Row(12)); Rivals(Plate(row)); Settings(Plate(row).Min(536));
        Side(); Focus(keys);
    }
    /// <summary>The place that the player reached with the keyboard, as child numbers, because building the page again replaces every control.</summary>
    int[] Focused()
    {
        var at = new Stack<int>(); if (GetViewport().GuiGetFocusOwner() is { } f && f.HasFocus(true) && IsAncestorOf(f)) for (Node n = f; n != this; n = n.GetParent()) at.Push(n.GetIndex());
        return [.. at];
    }
    void Focus(int[] at) { Node? n = this; foreach (int i in at) n = i < n?.GetChildCount() ? n.GetChild(i) : null; if (n is Control { FocusMode: FocusModeEnum.All } c) c.GrabFocus(); }
    static Container Head(Container into, string text, string icon, int high = 0) { var r = into.Add(Kit.Row(10)).Min(0, high); r.Add(Kit.Heading(text, icon)).Grow().Mid(); return r; }

    // ------------------------------------------------------------ the choices

    void Houses(Container into)
    {
        var box = into.Add(Kit.Col(8)).Grow(true, true); box.SizeFlagsStretchRatio = 2; Head(box, "Your House", "claim");
        var grid = box.Add(new GridContainer { Columns = 3 }).Grow(true, true); grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var h in Lore.Houses)
        {
            var home = m.HomeOf(h.Id); string start = Lore.HomeOf(h.Id, m.Map) == null ? $"{Lore.Of(home).Name} is not on this map." : $"Comes from {Lore.Of(home).Name}.";
            var tile = grid.Add(new MenuCard(() => Set(() => m.Play(h.Id)), $"House {h.Name}\n{h.Strength}\n{h.Problem}\n{start}", m.House == h.Id, Ui.Ink(h.Id))).Grow(true, true);
            var row = tile.Body.Add(Kit.Row(14)); row.Add(Kit.Badge(h.Id, 60)); var col = row.Add(Kit.Col(0)).Grow().Mid().Min(0, 112);   // as high as the longest text, so that the names line up
            var top = col.Add(Kit.Row(6)); top.Add(Kit.Label(h.Name, 22, Ui.Ink(h.Id), Ui.Title)).Grow(); top.Add(new WorldIcon(home, 16)); top.Add(Kit.Label(Lore.Of(home).Name, 14, Ui.Dim)).Mid();
            col.Add(Kit.Label(h.Words, 14, Ui.Dim)); col.Add(Kit.Gap(4)); col.Add(Kit.Label(h.Strength, 15, Ui.Text, wrap: true));
        }
    }

    void Maps(Container into)
    {
        var box = into.Add(Kit.Col(8)).Grow(true, true); Head(box, "Map", "solar"); var row = box.Add(Kit.Row(10)).Grow(true, true);
        foreach (var map in Enum.GetValues<MapSize>())
        {
            int count = Lore.Count(map); var worlds = Lore.WorldsIn(count).ToList();
            var tile = row.Add(new MenuCard(() => Set(() => m.PlayOn(map)), $"{Lore.NameOf(map)}\n{GameScreen.Upper(string.Join(", ", worlds.Select(w => Lore.Of(w).InText)))}.\n{GameScreen.Upper(Lore.Prize(count))} is claimed from {Lore.InText(Lore.Throne(count))}.", m.Map == map)).Grow(true, true); tile.SizeFlagsStretchRatio = map == MapSize.System ? 1.16f : 1;
            var col = tile.Body.Add(Kit.Col(2)); var sky = col.Add(Kit.Row(map == MapSize.System ? 3 : 9)).Grow(true, true); sky.Alignment = BoxContainer.AlignmentMode.Center; float unit = map == MapSize.System ? .68f : map == MapSize.Core ? .92f : 1.1f;
            foreach (var w in worlds) sky.Add(new WorldIcon(w, unit * w switch { World.Mars => 38, World.Luna => 25, World.Earth => 44, World.Venus => 42, World.Mercury => 28, World.Jupiter => 60, _ => 34 }));
            var name = col.Add(Kit.Label(Lore.NameOf(map), 18, Ui.Text, Ui.Title)); name.HorizontalAlignment = HorizontalAlignment.Center; var info = col.Add(Kit.Label($"{count} provinces, up to {Lore.MaxHouses(map)} Houses", 15, Ui.Dim)); info.HorizontalAlignment = HorizontalAlignment.Center;
        }
    }

    void Rivals(Container into)
    {
        int most = Lore.MaxHouses(m.Map) - 1; var head = Head(into, "Rival Houses", "rivals", 28); head.Add(Kit.Label($"{m.Rivals.Count} of up to {most}", 15, Ui.Text, Ui.CondSemi));
        head.Add(Kit.IconButton("dice", () => Set(m.Shuffle), "Deal other rivals\nPicks new computer Houses at random. Friends keep theirs.", 28));
        foreach (var h in Lore.Houses.Where(h => h.Id != m.House))
        {
            var seat = m.Rival(h.Id); var row = into.Add(Kit.Row(10)); var badge = row.Add(Kit.Badge(h.Id, 30)); var name = row.Add(Kit.Label(h.Name, 17, seat == null ? Ui.Dim : Ui.Text, Ui.Head)).Grow(); if (seat == null) badge.Modulate = new(1, 1, 1, .45f);
            var pick = row.Add(Kit.Choice<bool?>([(null, "Not playing", ""), (false, "Computer", $"Computer\nThe computer plays House {h.Name}."), (true, "Friend", $"Friend\nSomeone plays House {h.Name} at this computer. You take turns at the screen, and your plans stay hidden from each other.")],
                seat?.Human, x => Set(() => m.SetRival(h.Id, x)), seat == null && m.Full ? $"{Lore.NameOf(m.Map)} has room for {most + 1} Houses. Take out another rival first, or choose a larger map." : null)).Min(312); if (seat == null) pick.Modulate = new(1, 1, 1, .6f);
        }
    }

    void Settings(Container into)
    {
        length = Head(into, "Match length", "endturn", 28).Add(Kit.Label("", 15, Ui.Text, Ui.CondSemi)); length.Tip("Match length\n"); presets = into.Add(Kit.Col(0));
        var slide = into.Add(new HSlider { MinValue = MatchSetup.Shortest, MaxValue = MatchSetup.Longest, Step = 5, Value = m.Turns }).Grow(); slide.ValueChanged += v => { m.Turns = (int)v; Length(); };
        into.Add(Kit.Gap(2)); var pair = into.Add(Kit.Row(20));
        var a = pair.Add(Kit.Col(8)).Grow(); Head(a, "Computer Houses", "cunning"); a.Add(Kit.Choice([(Difficulty.Gentle, "Gentle", PaceTip(Difficulty.Gentle)), (Difficulty.Fair, "Fair", PaceTip(Difficulty.Fair)), (Difficulty.Harsh, "Harsh", "")], m.Difficulty, d => Set(() => m.Difficulty = d)));
        // Both notes keep room for two lines, so that nothing moves when a choice changes.
        void Note(Container into, string text) { var l = into.Add(Kit.Label(text, 14, Ui.Dim, wrap: true)).Min(60, 40); l.VerticalAlignment = VerticalAlignment.Top; }
        Note(a, m.Difficulty switch { Difficulty.Gentle => $"For a first match. They earn {(1 - Balance.Edge(m.Difficulty, m.Map)) * 100:0}% less and leave you alone for {Math.Floor(m.Turns * Balance.Welcome(m.Difficulty, m.Map)):0} turns.", Difficulty.Harsh => $"They earn {(Balance.Edge(m.Difficulty, m.Map) - 1) * 100:0}% more and miss few chances.", _ => Balance.Welcome(m.Difficulty, m.Map) is > 0 and var calm ? $"They keep pace with you, and start no war with you for {Math.Floor(m.Turns * calm):0} turns while you are small." : "They keep pace with you, and play to win." });
        var b = pair.Add(Kit.Col(8)).Grow(); Head(b, "Starting places", "map"); b.Add(Kit.Choice([(true, "Home worlds", "Home worlds\nHouses that share a world begin with more buildings in their provinces."), (false, "Random", "")], m.HomeStarts, x => Set(() => m.HomeStarts = x)));
        Note(b, m.HomeStarts ? "Houses start where they come from, if the map has it." : "Every House is dealt a place by chance.");
        a.Min(258); b.Min(258);
        var row = into.Add(Kit.Row(10)).Min(0, 34); if (!more) { row.Add(Kit.Button("More", () => { more = true; Build(); seed!.GrabFocus(); }, look: Look.Ghost, icon: "menu", tip: "More\nThe seed of the match.")); row.Add(Kit.Spring()); return; }
        row.Add(Kit.Label("Seed", 15, Ui.Dim)); seed = row.Add(new LineEdit { Text = m.Seed, PlaceholderText = "New every time", MaxLength = 40 }).Grow().Tip("The same seed with the same choices gives the same start and the same luck."); Field(seed);
        seed.TextChanged += t => m.Seed = t; seed.TextSubmitted += _ => Enter();
    }
    string PaceTip(Difficulty d) => $"{d}\nA House with as much land as you earns {(1 - Balance.Edge(d, m.Map)) * 100:0}% less than you do. One that is larger earns even less, and one that has fallen behind you earns more." + (Balance.Welcome(d, m.Map) is > 0 and var calm ? $" For the first {Math.Floor(m.Turns * calm):0} turns no House starts a war with you{(d == Difficulty.Fair ? ", unless you have more land than they do" : "")}." : "");
    static void Field(LineEdit e)
    {
        foreach (var (s, line) in new[] { ("normal", Ui.Line), ("focus", Ui.Accent) }) { var box = Ui.Box(new Color("0a101c"), 0, line, 1, 5); box.ContentMarginLeft = box.ContentMarginRight = 12; box.ContentMarginTop = box.ContentMarginBottom = 5; e.AddThemeStyleboxOverride(s, box); }
        e.AddThemeColorOverride("font_color", Ui.Text); e.AddThemeColorOverride("font_placeholder_color", Ui.Dim); e.AddThemeColorOverride("caret_color", Ui.Accent); e.AddThemeColorOverride("selection_color", new Color(Ui.Accent, .35f)); e.AddThemeFontSizeOverride("font_size", 15);
    }

    // ------------------------------------------------------------ the chosen House and the button

    void Side()
    {
        var h = Lore.Of(m.House); beside = this.Add(Kit.Pad(Beside, 0, Edge, 32)).Fill().Quiet(); Fit(); var side = beside.Add(Kit.Col(16)).Quiet(); side.Alignment = BoxContainer.AlignmentMode.End;
        var name = side.Add(Kit.Label("House " + h.Name, 34, Ui.Text, Ui.Title)); name.HorizontalAlignment = HorizontalAlignment.Center; name.AddThemeColorOverride("font_outline_color", new Color(Ui.Space, .7f)); name.AddThemeConstantOverride("outline_size", 10);
        var panel = side.Add(new PanelContainer()); panel.AddThemeStyleboxOverride("panel", Kit.Glass(22)); var col = panel.Add(Kit.Col(12));
        void Line(string icon, Color tint, string text) { var r = col.Add(Kit.Row(12)); var i = r.Add(Kit.Icon(icon, 20, tint)); i.SizeFlagsVertical = SizeFlags.ShrinkBegin; r.Add(Kit.Label(text, 16, Ui.Text, wrap: true)); }
        Line("fear", Ui.Bad, h.Problem); Line("command", Ui.Dim, StartOf(h)); col.Add(Kit.Rule());
        summary = col.Add(Kit.Label("", 16, Ui.Dim, wrap: true)); Length();
        var begin = col.Add(Kit.Button("Begin", Enter, m.Problem, look: Look.Primary)).Min(0, 58); begin.AddThemeFontSizeOverride("font_size", 22);
    }
    /// <summary>In a very wide window the panel stays narrow and stands under the middle of the planet.</summary>
    void Fit() { int spare = Math.Max(0, (int)(Size.X - Beside - Edge - 480) / 2); beside.AddThemeConstantOverride("margin_left", Beside + spare); beside.AddThemeConstantOverride("margin_right", Edge + spare); }
    string StartOf(HouseInfo h) => !m.HomeStarts ? "You start at a random place." : Lore.HomeOf(h.Id, m.Map) is { } home ? $"You start with {And(home.Select(Lore.InText))}." : $"{Lore.Of(m.HomeOf(h.Id)).Name} is not on this map, so you start {(m.Map == MapSize.Core ? Lore.Where(Lore.Landing) + " on Mercury" : "at a random place")}.";
    static string And(IEnumerable<string> names) { var n = names.ToList(); return n.Count == 1 ? n[0] : string.Join(", ", n.SkipLast(1)) + " and " + n[^1]; }

    /// <summary>Shows a new length without making the page again, because the player may still be holding the slider.</summary>
    void Length()
    {
        length.Text = $"{m.Turns} turns, {m.Time}"; length.TooltipText = $"Match length\nCounted at {m.Minutes.ToString(System.Globalization.CultureInfo.InvariantCulture)} minutes for a turn on this map{(m.People > 1 ? $", for each of the {m.People} players" : "")}.\nA House that wins its claim ends the match sooner.";
        presets.Clear(); presets.Add(Kit.Choice(m.Lengths.Select(l => (l.Turns, l.Name, $"{l.Name}\n{l.Turns} turns.")), m.Turns, t => Set(() => m.Turns = t)));
        int friends = m.People - 1, computers = m.Rivals.Count - friends; string C(int n, string one, string many) => n == 0 ? "" : n == 1 ? "1 " + one : $"{n} {many}";
        summary.Text = m.Problem ?? $"{Lore.NameOf(m.Map)}, against {string.Join(" and ", new[] { C(friends, "friend", "friends"), C(computers, "computer House", "computer Houses") }.Where(s => s != ""))}, for {m.Turns} turns.";
        summary.AddThemeColorOverride("font_color", m.Problem == null ? Ui.Dim : Ui.Warn);
    }

    public override void Enter()
    {
        if (m.Problem != null) return;
        m.Remember(); Menu.Main.Start(LocalMatch.New(m.Config()));
    }
}
