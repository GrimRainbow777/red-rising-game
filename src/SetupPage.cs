using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>New match. Six banners hang side by side, the chosen one opens wide, and below them the terms of the match stand in one table of four columns.</summary>
public partial class SetupPage : MenuPage
{
    readonly MatchSetup m = MatchSetup.Last(); Label length = null!, hours = null!, summary = null!; Container presets = null!; LineEdit? seed; HouseId? before;
    const int Span = 1392, Terms = 392;

    public override Color Tint => Ui.Ink(m.House);
    public override World World => m.HomeOf(m.House);
    /// <summary>The home of the chosen House rises behind the banners. A wide window has room beside them, and there it stands free.</summary>
    public override Rect2 Sky(Vector2 size)
    {
        float d = size.Y * 1.05f, wide = Mathf.SmoothStep(0, 1, (size.X - 1600) / 400), big = size.Y * 1.7f; var behind = new Rect2(size.X / 2 - d * .1f, -d * .42f, d, d); var beside = new Rect2(Left + Span + 70, (size.Y - big) * .3f, big, big);
        return new(behind.Position.Lerp(beside.Position, wide), behind.Size.Lerp(beside.Size, wide));
    }
    public override float Silver => .35f;

    public override void _Ready() => Build();
    Voice? motif;
    /// <summary>A choice of its own sound. The melody of one House gives way to that of the next, and the music makes room for it.</summary>
    void Hear(string name) { Ears.Instead(); if (!name.StartsWith("house_")) { Sfx.Play(name); return; } motif?.Stop(.25f); Music.Aside(4.5f); Sfx.Play("ui_door", -4); motif = Sfx.Play(name, wait: .12f); }
    /// <summary>Applies a choice and shows the page again.</summary>
    void Set(Action change) { before = m.House; change(); Menu.Paint(Tint); Menu.Room(); Build(); }

    void Build()
    {
        var keys = Focused(); this.Clear(); var col = Frame("New match", Span, 18); col.Add(Houses()).Grow(true, true);
        var table = col.Add(new PanelContainer()).Min(0, Terms); table.AddThemeStyleboxOverride("panel", Kit.Slab()); var row = table.Add(Kit.Row(0));
        Maps(Column(row, 376, true)); Rivals(Column(row, 400, true)); Settings(Column(row, 344, true)); Begin(Column(row, 0, false)); Length(); Focus(keys);
    }
    static VBoxContainer Column(Container row, int wide, bool wall)
    {
        var pad = row.Add(Kit.Pad(22, 18, 22, 18)); if (wide > 0) pad.Min(wide); else pad.Grow(); if (wall) row.Add(new ColorRect { Color = Ui.Faint }.Quiet()).Min(1); return pad.Add(Kit.Col(8));
    }
    /// <summary>The place that the player reached with the keyboard, as child numbers, because building the page again replaces every control.</summary>
    int[] Focused()
    {
        var at = new Stack<int>(); if (GetViewport().GuiGetFocusOwner() is { } f && f.HasFocus(true) && IsAncestorOf(f)) for (Node n = f; n != this; n = n.GetParent()) at.Push(n.GetIndex());
        return [.. at];
    }
    void Focus(int[] at) { Node? n = this; foreach (int i in at) n = i < n?.GetChildCount() ? n.GetChild(i) : null; if (n is Control { FocusMode: FocusModeEnum.All } c) c.GrabFocus(); }
    /// <summary>The heading of a column, with room for a number or a button at its end.</summary>
    static HBoxContainer Head(Container into, string text)
    {
        var c = into.Add(Kit.Col(5)); var r = c.Add(Kit.Row(8)).Min(0, 28); r.Add(Kit.Label(text, 14, Ui.Text, Ui.Head)).Grow(); c.Add(Kit.Ticks()); return r;
    }

    /// <summary>The upper half of a column with two headings. It has one height everywhere, so that the lower headings stand on one line.</summary>
    static VBoxContainer Upper(Container column) => column.Add(Kit.Col(8)).Min(0, 134);

    // ------------------------------------------------------------ the banners

    Control Houses()
    {
        var all = new Banners(); foreach (var h in Lore.Houses) { var b = new Banner(h, m.HomeOf(h.Id), h.Id == m.House, Start(h), () => { if (m.House != h.Id) { Hear(GameScreen.Motif(h.Id)); Set(() => m.Play(h.Id)); } }); all.Add(b); }
        all.Open(m.House, before); before = null; return all;
    }
    string Start(HouseInfo h) => !m.HomeStarts ? "You start at a random place." : Lore.HomeOf(h.Id, m.Map) is { } home ? $"You start with {And(home.Select(Lore.InText))}." : $"{Lore.Of(m.HomeOf(h.Id)).Name} is not on this map, so you start {(m.Map == MapSize.Core ? Lore.Where(Lore.Landing) + " on Mercury" : "at a random place")}.";
    static string And(IEnumerable<string> names) { var n = names.ToList(); return n.Count == 1 ? n[0] : string.Join(", ", n.SkipLast(1)) + " and " + n[^1]; }

    // ------------------------------------------------------------ the terms

    void Maps(Container into)
    {
        Head(into, "Map"); var list = into.Add(Kit.Col(6)).Grow(true, true);
        foreach (var map in Enum.GetValues<MapSize>())
        {
            int count = Lore.Count(map); var worlds = Lore.WorldsIn(count).ToList(); bool on = m.Map == map; var tile = list.Add(new MenuCard(() => { if (m.Map != map) Hear("ui_gears"); Set(() => m.PlayOn(map)); }, $"{Lore.NameOf(map)}\n{(worlds.Count > 1 ? GameScreen.Upper(string.Join(", ", worlds.Select(w => Lore.Of(w).InText))) + ".\n" : "")}{GameScreen.Upper(Lore.Prize(count))} is claimed from {Lore.InText(Lore.Throne(count))}.", on, pad: 12, silver: true)).Grow(true, true);
            var row = tile.Body.Add(Kit.Row(10)); var words = row.Add(Kit.Col(-2)).Grow().Mid(); words.Add(Kit.Label(Lore.NameOf(map), 17, on ? Ui.Onyx : Ui.Text, Ui.Semi)); words.Add(Kit.Label($"{count} provinces, {Lore.MaxHouses(map)} Houses", 14, on ? new("3c3e43") : Ui.Dim));
            var sky = row.Add(Kit.Row(4)).Mid(); foreach (var w in worlds) sky.Add(new WorldIcon(w, (map == MapSize.System ? .73f : 1.1f) * w switch { World.Mars => 22, World.Luna => 11, World.Earth => 24, World.Venus => 22, World.Mercury => 13, World.Jupiter => 32, World.Saturn => 18, _ => 14 }));
        }
    }

    void Rivals(Container into)
    {
        int most = Lore.MaxHouses(m.Map) - 1; var head = Head(into, "Rival Houses"); head.Add(Kit.Label($"{m.Rivals.Count} of up to {most}", 15, Ui.Dim, Ui.CondSemi)); head.Add(Kit.IconButton("dice", () => { Hear("ui_dice"); Set(m.Shuffle); }, "Deal other rivals\nPicks new computer Houses at random. Friends keep theirs.", 28));
        var list = into.Add(Kit.Col(0)).Grow(true, true);
        foreach (var h in Lore.Houses.Where(h => h.Id != m.House))
        {
            var seat = m.Rival(h.Id); var row = list.Add(Kit.Row(10)).Grow(true, true); var badge = row.Add(Kit.Badge(h.Id, 30)); row.Add(Kit.Label(h.Name, 15, seat == null ? Ui.Mute : Ui.Text, Ui.Head)).Grow(); if (seat == null) badge.Modulate = new(1, 1, 1, .4f);
            var pick = row.Add(Kit.Choice<bool?>([(null, "Out", $"Not playing\nHouse {h.Name} stays out of this match."), (false, "Computer", $"Computer\nThe computer plays House {h.Name}."), (true, "Friend", $"Friend\nSomeone plays House {h.Name} at this computer. You take turns at the screen, and your plans stay hidden from each other.")],
                seat?.Human, x => { Hear(x == null ? "ui_undo" : "ui_pennant"); Set(() => m.SetRival(h.Id, x)); }, seat == null && m.Full ? $"{Lore.NameOf(m.Map)} has room for {most + 1} Houses. Take out another rival first, or choose a larger map." : null, 14)).Min(192).Mid(); if (seat == null) pick.Modulate = new(1, 1, 1, .62f);
        }
    }

    void Settings(Container into)
    {
        var all = into; into = Upper(all); length = Head(into, "Length").Add(Kit.Label("", 16, Ui.Text, Ui.CondBold)); length.Tip("Match length\n"); presets = into.Add(Kit.Col(0));
        var slide = into.Add(new HSlider { MinValue = MatchSetup.Shortest, MaxValue = MatchSetup.Longest, Step = 5, Value = m.Turns }).Grow().Min(0, 18); slide.ValueChanged += v => { Sfx.Play("ui_tick", pitch: .85f + .4f * (float)v / MatchSetup.Longest, gap: .045f); m.Turns = (int)v; Length(); };
        hours = into.Add(Kit.Label("", 14, Ui.Dim)); into = all;
        Head(into, "Computer Houses"); into.Add(Kit.Choice(Level.All.Select(l => (l.Difficulty, l.Name, $"{l.Name}\n{About(l, m.Map, m.Turns)}")), m.Difficulty, d => Set(() => m.Difficulty = d), font: 14));
        Note(into, Short(Level.Of(m.Difficulty))); Opening(into);
    }
    /// <summary>Festus's plan for the first turns. It is only for somebody who plays alone.</summary>
    void Opening(Container into)
    {
        bool alone = m.People == 1; Head(into, "Opening"); into.Add(Kit.Choice([(true, "Guided", "Guided opening\nFestus gives you a short plan for the first turns, one step at a time: where to grow, what to build, whom to fear, and how a claim works. You can send him away at any time."), (false, "On your own", "On your own\nThe match begins without a plan.")], alone && Teach.Opening, on => { Teach.Opening = on; Build(); }, alone ? null : "The guided opening is for a match with one player at this computer."));
    }
    /// <summary>A note under a choice. It keeps room for two lines, so that nothing moves when the choice changes.</summary>
    static void Note(Container into, string text) { var l = into.Add(Kit.Label(text, 14, Ui.Dim, wrap: true)).Min(60, 38); l.VerticalAlignment = VerticalAlignment.Top; l.AddThemeConstantOverride("line_spacing", 0); }
    /// <summary>A level in two lines: whom it is for, what they earn, and for how long they leave the player alone.</summary>
    string Short(Level l)
    {
        int quiet = l.Quiet(m.Map, m.Turns); string calm = quiet == 0 ? "" : l.Patient ? $" and leave you alone for {quiet} turns" : $" and start no war for {quiet} turns";
        return l.For + (l.Purse == null ? $" They earn what you earn, {l.Difficulty switch { Difficulty.Stern => "make mistakes, and spare nobody", Difficulty.Harsh => "and weigh several plans before they act", _ => "see what you see, and test every plan before they act" }}." : l.Edge() < .5 ? $" They earn far less than you{calm}." : $" They keep pace with you{(calm == "" ? ", and misjudge a thing now and then" : calm)}.");
    }
    /// <summary>A level in full: whom it is for, how they think, what they earn, and for how long they leave the player alone.</summary>
    public static string About(Level l, MapSize map, int turns)
    {
        string earn = l.Purse == null ? "They earn what you earn and see what you see." : $"A House with as much land as you earns {(1 - l.Edge()) * 100:0}% less than you do. One that is larger earns even less, and one that has fallen behind you earns more.";
        return $"{l.For} {l.Mind}\n{earn}\n" + (l.Quiet(map, turns) is > 0 and var quiet ? $"For the first {quiet} turns no House starts a war with you, unless you claim the seat{(l.Patient ? "" : " or have more land than they do")}." : "They may start a war with you on any turn.");
    }

    void Begin(Container into)
    {
        var all = into; into = Upper(all); Head(into, "Starting places"); into.Add(Kit.Choice([(true, "Home", "Home worlds\nHouses start where they come from, if the map has it. Those that share a world begin with more buildings in their provinces."), (false, "Random", "Random\nEvery House is dealt a place by chance.")], m.HomeStarts, x => Set(() => m.HomeStarts = x)));
        Note(into, m.HomeStarts ? "Every House begins in the place it comes from." : "Every House is dealt a place by chance."); into = all; Head(into, "Seed"); seed = into.Add(new LineEdit { Text = m.Seed, PlaceholderText = "New every time", MaxLength = 40 }).Grow().Min(0, 34).Tip("The same seed with the same choices gives the same start and the same luck."); Field(seed);
        seed.TextChanged += t => m.Seed = t; seed.TextSubmitted += _ => Enter(); into.Add(Kit.Spring()).Grow(false, true);
        summary = into.Add(Kit.Label("", 15, Ui.Dim, wrap: true)).Min(0, 42); summary.VerticalAlignment = VerticalAlignment.Bottom; into.Add(Kit.Gap(2));
        var begin = into.Add(Kit.Button("Begin", Enter, m.Problem, look: Look.Primary)).Min(0, 60); begin.AddThemeFontSizeOverride("font_size", 22);
    }
    public static void Field(LineEdit e, int size = 15)
    {
        foreach (var (s, line) in new[] { ("normal", Ui.Line), ("focus", Ui.Accent) }) { var box = Ui.Box(new Color(0, 0, 0, .45f), 0, line); box.ContentMarginLeft = box.ContentMarginRight = 12; box.ContentMarginTop = box.ContentMarginBottom = 5; e.AddThemeStyleboxOverride(s, box); }
        e.AddThemeColorOverride("font_color", Ui.Text); e.AddThemeColorOverride("font_placeholder_color", Ui.Dim); e.AddThemeColorOverride("caret_color", Ui.Accent); e.AddThemeColorOverride("selection_color", new Color(Ui.Accent, .35f)); e.AddThemeFontSizeOverride("font_size", size);
    }

    /// <summary>Shows a new length without making the page again, because the player may still be holding the slider.</summary>
    void Length()
    {
        length.Text = $"{m.Turns} turns"; hours.Text = GameScreen.Upper(m.Time); length.TooltipText = $"Match length\nCounted at {m.Minutes.ToString(System.Globalization.CultureInfo.InvariantCulture)} minutes for a turn on this map{(m.People > 1 ? $", for each of the {m.People} players" : "")}.\nA House that wins its claim ends the match sooner.";
        presets.Clear(); presets.Add(Kit.Choice(m.Lengths.Select(l => (l.Turns, l.Name, $"{l.Name}\n{l.Turns} turns.")), m.Turns, t => Set(() => m.Turns = t), font: 14));
        int friends = m.People - 1, computers = m.Rivals.Count - friends; string C(int n, string one, string many) => n == 0 ? "" : n == 1 ? "1 " + one : $"{n} {many}";
        summary.Text = m.Problem ?? $"{Lore.NameOf(m.Map)}, against {string.Join(" and ", new[] { C(friends, "friend", "friends"), C(computers, "computer House", "computer Houses") }.Where(s => s != ""))}.";
        summary.AddThemeColorOverride("font_color", m.Problem == null ? Ui.Dim : Ui.Warn);
    }

    public override void Enter()
    {
        if (m.Problem != null) return;
        m.Remember(); motif?.Stop(.2f); Menu.Main.Enter(LocalMatch.New(m.Config()));
    }
}

/// <summary>The six banners in a row. All are narrow but one, and when another is chosen the first one closes while the second one opens.</summary>
public partial class Banners : Control
{
    const int Narrow = 134, Gap = 10; readonly List<Banner> all = []; HouseId open; HouseId? was; float share = 1;
    public Banners() => this.Quiet().Min(0, 330);
    public void Add(Banner b) { all.Add(b); Kit.Add(this, b); }
    public void Open(HouseId h, HouseId? from)
    {
        open = h; if (from is { } f && f != h) { was = f; share = 0; } Ready += Lay; Resized += Lay;
        if (share < 1) Ready += () => CreateTween().TweenMethod(Callable.From<float>(t => { share = t; Lay(); }), 0f, 1f, .34f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
    }
    void Lay()
    {
        float x = 0, wide = Size.X - (Narrow + Gap) * (all.Count - 1);
        foreach (var b in all) { float t = b.House == open ? share : b.House == was ? 1 - share : 0, w = Mathf.Round(Mathf.Lerp(Narrow, wide, t)); b.Position = new(x, 0); b.Size = new(w, Size.Y); b.Spread(t, wide); x += w + Gap; }
    }
}

/// <summary>
/// The banner of a House, with a point at its lower end like the triangle that stands for a House on every map. Closed it shows the badge and the name, and its city lies in the dark of its foot.
/// Open it shows the city it rules from, its people, and what it is good and bad at.
/// </summary>
public partial class Banner : RichButton
{
    public const int Tail = 30, Half = 67; public readonly HouseId House; readonly bool chosen; readonly Control shut = new(), wide = new() { ClipContents = true }; Control? inside; readonly Texture2D? city;
    public Banner() { }
    public Banner(HouseInfo h, World home, bool on, string start, Action press)
    {
        House = h.Id; chosen = on; Pressed += press; TooltipText = on ? "" : $"House {h.Name}\n{h.Words}.\n{h.Strength}\n{h.Problem}\n{start}"; foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "focus", "disabled" }) AddThemeStyleboxOverride(s, new StyleBoxEmpty());
        string view = $"res://assets/footage/small/place_{Lore.HomeOf(h.Id, MapSize.System)![0]}.webp"; if (ResourceLoader.Exists(view)) city = GD.Load<Texture2D>(view);
        this.Add(shut).Fill().Quiet(); var col = shut.Add(Kit.Pad(6, 24, 6, 14)).Fill().Quiet().Add(Kit.Col(0)).Quiet(); var badge = col.Add(Kit.Badge(h.Id, 118)); badge.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; col.Add(Kit.Gap(12)).Quiet();
        var name = col.Add(Kit.Label(h.Name, h.Name.Length > 8 ? 15 : 17, Ui.Ink(h.Id), Ui.Title)).Quiet().Centred().Min(0, 24); name.VerticalAlignment = VerticalAlignment.Center; var words = col.Add(Kit.Label(h.Words, 14, new("c9cbce"), Ui.SerifItalic, true)).Quiet().Centred(); words.AddThemeConstantOverride("line_spacing", 2);
        // The world it comes from hangs in the point of the banner.
        col.Add(Kit.Spring()).Quiet().Grow(false, true); var globe = col.Add(new WorldIcon(home, 26)); globe.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; col.Add(Kit.Label(Lore.Of(home).Name, 14, Ui.Dim)).Quiet().Centred();
        this.Add(wide).Fill().Quiet(); wide.OffsetBottom = -Tail; if (on) wide.Add(inside = Inside(h, home, start));
        MouseEntered += QueueRedraw; MouseExited += QueueRedraw; FocusEntered += QueueRedraw; FocusExited += QueueRedraw;
    }
    /// <summary>The words of the open banner keep their width while it opens, so that no line breaks anew on the way.</summary>
    public void Spread(float t, float full)
    {
        shut.Modulate = new(1, 1, 1, chosen ? Mathf.SmoothStep(.35f, 0, t) : Mathf.SmoothStep(.6f, .1f, t)); shut.Visible = shut.Modulate.A > 0; wide.Modulate = new(1, 1, 1, Mathf.SmoothStep(.25f, .9f, t)); if (inside != null) inside.Size = new(full, Math.Max(1, Size.Y - Tail)); QueueRedraw();
    }
    Control Inside(HouseInfo h, World home, string start)
    {
        var c = new Control().Quiet(); string film = $"place_{Lore.HomeOf(h.Id, MapSize.System)![0]}";
        var view = c.Add(new Control { ClipContents = true }).Quiet(); view.SetAnchorsPreset(LayoutPreset.FullRect); view.OffsetLeft = view.OffsetTop = 2; view.OffsetRight = -2;   // the frame of the banner lies around it
        if (Footage.Has(film)) { view.Add(new Still(film)).Fill(); view.Add(Shade()).Fill(); }
        var pad = c.Add(Kit.Pad(24, 14, 28, 0)).Fill().Quiet(); var row = pad.Add(Kit.Row(28)).Quiet(); var left = row.Add(Kit.Col(10)).Quiet().Mid(); left.Add(Kit.Badge(h.Id, 212)).SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var people = left.Add(Kit.Row(8)); people.Alignment = BoxContainer.AlignmentMode.Center; people.Tip($"The people of House {h.Name}\nYou rule through an Imperator, a Politico and an Heir. Every match brings others."); int n = 0;
        foreach (var o in Enum.GetValues<Office>()) { var face = Portrait.Of(new Person { Id = (int)h.Id * 3 + n, Name = Lore.Strangers[((int)h.Id * 2 + n++) % Lore.Strangers.Length], Office = o, Wants = o, Command = 5, Cunning = 5, Blade = 4, Loyalty = 80 }, h.Id, 62, Temper.Loyal); people.Add(face).MouseFilter = MouseFilterEnum.Ignore; }
        var words = row.Add(Kit.Col(0)).Quiet().Grow().Mid(); words.Add(Kit.Label("House", 17, Ui.Text, Ui.Head)).Quiet().Shadowed(); words.Add(Kit.Label(h.Name, h.Name.Length > 8 ? 42 : 48, Ui.Ink(h.Id), Ui.Title)).Quiet().Shadowed(); words.Add(Kit.Label(h.Words + ".", 18, Ui.Text, Ui.SerifItalic)).Quiet().Shadowed();
        words.Add(Kit.Gap(16)); words.Add(Kit.Ticks()); words.Add(Kit.Gap(14));
        void Line(string icon, Color tint, string text) { var r = words.Add(Kit.Row(12)).Quiet(); var i = r.Add(Kit.Icon(icon, 20, tint)); i.SizeFlagsVertical = SizeFlags.ShrinkBegin; r.Add(Kit.Label(text, 16, Ui.Text, wrap: true)).Quiet().Shadowed(); words.Add(Kit.Gap(8)); }
        Line("good", Ui.Good, h.Strength); Line("bad", Ui.Bad, h.Problem); Line("land", Ui.Dim, start); return c;
    }
    /// <summary>Darkens a picture toward the side where the words stand and toward its foot.</summary>
    static TextureRect Shade() => new TextureRect { Texture = shade ??= new GradientTexture2D { Width = 256, Height = 64, FillFrom = new(1, 0), FillTo = new(.25f, 1), Gradient = new Gradient { Colors = [new(.03f, .03f, .035f, .30f), new(.04f, .04f, .045f, .72f), new(.05f, .05f, .055f, .94f)], Offsets = [0, .5f, 1] } }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize }.Quiet();
    static GradientTexture2D? shade;

    public override void _Draw()
    {
        float w = Size.X, h = Size.Y - Tail, x = w / 2; bool hot = IsHovered() || HasFocus(); Vector2[] shape = [new(1, 1), new(w - 1, 1), new(w - 1, h), new(x + Half - 1, h), new(x, h + Tail - 1), new(x - Half + 1, h), new(1, h)];
        DrawColoredPolygon(w <= Half * 2 + 2 ? [shape[0], shape[1], new(w - 1, h), shape[4], new(1, h)] : shape, chosen ? new(Ui.Panel, .97f) : hot ? new(.13f, .133f, .145f, .95f) : new(Ui.Panel, .90f));
        // The picture comes up out of the dark toward the point of the banner.
        if (city != null && shut.Visible)
        {
            float top = h * .42f, high = h + Tail - top, u = high * 16 / 9; Vector2[] foot = [new(1, top), new(w - 1, top), new(w - 1, h), .. w <= Half * 2 + 2 ? new[] { new Vector2(x, h + Tail - 1) } : [new(x + Half - 1, h), new(x, h + Tail - 1), new(x - Half + 1, h)], new(1, h)];
            var lit = new Color(1, 1, 1, (hot ? .62f : .40f) * shut.Modulate.A); DrawPolygon(foot, foot.Select(p => p.Y > top ? lit : lit with { A = 0 }).ToArray(), foot.Select(p => new Vector2(.5f + (p.X - x) / u, (p.Y - top) / high)).ToArray(), city);
        }
        Vector2[] edge = [.. shape, shape[0]];
        DrawPolyline(edge, chosen ? Ui.Ink(House) : hot ? new(1, 1, 1, .75f) : Ui.Line, chosen ? 2 : 1, true); if (!chosen) DrawRect(new Rect2(1, 1, w - 2, 3), Ui.Of(House));
    }
}
