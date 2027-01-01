using Godot;
using RedRising.Rules;
using Signal = RedRising.Rules.Signal;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The HC over the whole screen. On the left hangs the holoCan and shows the stories of a turn, one after the other, the heaviest first. Below it the Politico of the House says what really happened, with every number.
/// On the right are the four channels, the stories, the turns before, and the question of who owns the screens.
/// </summary>
public partial class HcScreen : Control
{
    /// <summary>So long a story stays before the next one comes, in seconds.</summary>
    const float Stay = 13; const int Column = 354, Gap = 46, Top = 76, Foot = 26;
    public GameScreen Game = null!; HcFacts facts = null!; int day; List<Story> program = []; Story now = null!; bool runs = true; float clock; PlayerView? seen;
    readonly HcBox box = new(); readonly Clockwork bar = new(); readonly Label name = Kit.Label("HC", 27, Ui.Text, Ui.Title), motto = Kit.Label("", 15, Ui.Dim), keys = Hud.Label("Arrow keys change channel and story", 13, Ui.Mute); readonly Control close; readonly HBoxContainer tabs = Kit.Row(0), days = Kit.Row(2); readonly VBoxContainer side = Kit.Col(10), feed = Kit.Col(6), orders = Kit.Col(0); readonly ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; readonly PanelContainer truth = new();
    PlayerView V => facts.V;

    public HcScreen() { close = Kit.IconButton("close", () => Game.CloseWindow(), "Close\nEsc", 36); MouseFilter = MouseFilterEnum.Stop; }
    public override void _Ready()
    {
        this.Add(box); foreach (var c in new Control[] { name, motto, keys, close, tabs, side, truth, bar }) this.Add(c); side.Add(scroll).Grow(true, true); scroll.Add(feed).Grow(); side.Add(days); side.Add(orders); truth.AddThemeStyleboxOverride("panel", Kit.Glass(0)); scroll.GetVScrollBar().CustomMinimumSize = new(6, 0); scroll.GetVScrollBar().Modulate = new(1, 1, 1, .5f);
        keys.HorizontalAlignment = HorizontalAlignment.Right; Wake(); box.Beside += () => Turn(1); Resized += Arrange; bar.MouseFilter = MouseFilterEnum.Ignore;
    }

    // ------------------------------------------------------------ layout

    void Arrange()
    {
        float w = Size.X, h = Size.Y, edge = w < 1400 ? 24 : 40, wide = MathF.Floor(Math.Min(w - edge * 2 - Gap - Column, (h - Top - 24 - 144 - Foot) * 16 / 9)), high = wide * 9 / 16, left = MathF.Round(Math.Max(edge, (w - wide - Gap - Column) / 2)), spare = h - Top - 24 - 144 - Foot - high, low = 144 + Math.Min(spare, 28), top = Top + MathF.Round(Math.Max(0, spare - 28) * .4f), right = left + wide + Gap, end = top + high + 24 + low;
        Put(box, left, top, wide, high); Put(name, left, top - 53, 60, 36); Put(motto, left + 66, top - 50, wide - 66, 34); Put(keys, left + wide - 240, top - 31, 240, 20); Put(bar, left, top + high + 5, wide, 16); bool other = truth.Size != new Vector2(wide, low); Put(truth, left, top + high + 24, wide, low); if (other && now != null) Callable.From(Truth).CallDeferred();   // its letters are as large as the plate allows
        Put(tabs, right, top - 60, Column - 42, 52); Put(close, right + Column - 36, top - 60, 36, 36); Put(side, right, top + 2, Column, end - top - 2); if (reports != null) Put(reports, left, top, wide, high + 12);
    }
    static void Put(Control c, float x, float y, float w, float h) { c.Position = new(x, y); c.Size = new(w, h); }

    // ------------------------------------------------------------ which story

    /// <summary>Called when it opens and after every order. The box only starts again when the match has moved on.</summary>
    public void Refresh(Story? first)
    {
        facts = HcFacts.Of(Game.V); if (day > 0) facts = facts.At(day); bool fresh = seen == null || seen.Turn != V.Turn || seen.Seat != V.Seat; seen = V; if (fresh) { Arrange(); Open(first?.Turn ?? facts.Last, first); }
        Tabs(); Orders(); Truth();
    }
    bool News(Story s) => Broadcast.Of(V, day).Contains(s);
    void Open(int turn, Story? first = null)
    {
        day = turn; facts = facts.At(turn); program = Hc.Program(V, turn); now = program.FirstOrDefault(s => first != null && s.Key == first.Key && s.Headline == first.Headline) ?? program[0]; var pictures = program.Select(s => Footage.Of(s)).ToList(); Footage.Trim([.. pictures, .. pictures.Select(Footage.Small), .. pictures.Select(Footage.Near)]); foreach (var p in pictures.Take(9)) { Footage.Take(p); Footage.Take(Footage.Near(p)); } foreach (var s in program) HcPresenter.Presenter(s.Speaker, 700);
        foreach (var c in Hc.Channels) if (c != now.Channel && program.FirstOrDefault(s => s.Channel == c) is { } other) box.Prepare(other, facts); Feed(); Days(); Show(now);
    }
    void Show(Story s) { if (reports != null) Reports(); now = s; clock = 0; Tune(); box.Show(s, facts); foreach (var r in feed.GetChildren().OfType<HcRow>()) r.Set(r.Story == s, r.Story.Channel == s.Channel, runs); motto.Text = Motto(s.Channel); Tabs(); Truth(); if (feed.GetChildren().OfType<HcRow>().FirstOrDefault(r => r.Story == s) is { } row) Callable.From(() => { if (IsInstanceValid(row) && scroll.IsAncestorOf(row)) scroll.EnsureControlVisible(row); }).CallDeferred(); }
    /// <summary>What a channel says about itself, or, if somebody has laid hands on the screens in that turn, who it was.</summary>
    string Motto(Channel c) => facts.Signal switch
    {
        Signal.Black => "The screens are black. Nobody else reads what stands here.", Signal.Stolen => "The Rising has stolen the signal. It breaks into the news whenever it likes.", Signal.Bought when c != Channel.Net => "You have bought this channel. It says what you like to hear.",
        _ => V.Me.News.Any(n => n.Turn == day && n.Tale is { Tag: "screens", Detail: Balance.Bend, Won: true } t && t.By == V.Seat) && c != Channel.Net ? "You have bent the story of this turn. The people see a better day than you had." : Broadcast.Ident(c),
    };
    /// <summary>The player has chosen something, so the box waits for them from now on.</summary>
    void Pick(Story s) { Run(false); if (s != now) Show(s); }
    void Pick(Channel c) { Run(false); if (c != now.Channel) Show(program.First(s => s.Channel == c)); }
    void Turn(int way) => Pick((Channel)(((int)now.Channel + way + 4) % 4));
    /// <summary>The story above or below. Behind the last one lies the turn before.</summary>
    void Step(int way)
    {
        int at = program.IndexOf(now) + way; Run(false); if (at >= 0 && at < program.Count) { Show(program[at]); return; }
        int other = day - way; if (other < First || other > facts.Last) { Sfx.Play("hc_stop", gap: .3f); return; } Sfx.Play(way > 0 ? "hc_archive#1" : "hc_archive#2", gap: .15f); Open(other); if (way < 0) Show(program[^1]);
    }
    void Run(bool on) { runs = on; if (on) clock = 0; foreach (var r in feed.GetChildren().OfType<HcRow>()) r.Set(r.Story == now, r.Story.Channel == now.Channel, runs); }
    int First => Math.Max(1, V.Me.News.Count == 0 ? facts.Last : Math.Min(facts.Last, V.Me.News.Min(n => n.Turn)));

    /// <summary>The window has become so small, or so large again, that the small words change their size.</summary>
    void Reset() { tight = Hud.Tight; keys.AddThemeFontSizeOverride("font_size", Hud.Fine(13)); bar.QueueRedraw(); Tabs(); Feed(); Days(); Orders(); foreach (var r in feed.GetChildren().OfType<HcRow>()) r.Set(r.Story == now, r.Story.Channel == now.Channel, runs); }
    bool tight = Hud.Tight;

    public override void _Process(double delta)
    {
        if (tight != Hud.Tight && now != null) Reset(); Listen((float)delta);
        if (runs && !box.Turning && now != null) { clock += (float)delta; if (clock > Stay) { clock = 0; Show(program[(program.IndexOf(now) + 1) % program.Count]); } } bar.Set(runs ? clock / Stay : 0, runs); side.Modulate = new(1, 1, 1, 1 - .72f * box.Swing);
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true } k) return;
        // While all reports lie over the box, the arrows and the space bar move the page and not the stories behind it.
        if (reports != null && k.Keycode switch { Key.Up => -80, Key.Down => 80, Key.Pageup => -560, Key.Pagedown or Key.Space => 560, Key.Left or Key.Right => 0, _ => (int?)null } is { } way) { reports.Roll(way); GetViewport().SetInputAsHandled(); return; }
        if (k.Echo && k.Keycode is Key.Space or Key.T) return;
        switch (k.Keycode) { case Key.Left: Turn(-1); break; case Key.Right: Turn(1); break; case Key.Up: Step(-1); break; case Key.Down: Step(1); break; case Key.Space: Catch(); break; case Key.T: Reports(); break; case Key.Escape when reports != null: Reports(); break; default: return; }
        GetViewport().SetInputAsHandled();
    }

    // ------------------------------------------------------------ the right side

    void Tabs() { tabs.Clear(); foreach (var c in Hc.Channels) tabs.Add(new HcTab(c, c == now.Channel, Broadcast.Of(V, day).Count(s => s.Channel == c), () => Pick(c))).Grow(); }
    void Feed()
    {
        feed.Clear(); scroll.ScrollVertical = 0; var news = Broadcast.Of(V, day); bool last = day == facts.Last; var head = feed.Add(Kit.Row(8)); head.Add(Hud.Label($"Turn {day}", 14, Ui.Text, Ui.Head)); head.Add(Hud.Label(news.Count == 0 ? "Nothing happened that anybody would show." : V.Over && last ? "How it ended" : last ? "New" : $"{facts.Last - day} {(facts.Last - day == 1 ? "turn" : "turns")} before", 14, Ui.Dim)).Grow(); feed.Add(Kit.Ticks(4)); bool between = false;
        foreach (var s in program) { if (!between && !news.Contains(s)) { between = true; if (news.Count > 0) { feed.Add(Hud.Label("Between the news", 14, Ui.Dim)); } } feed.Add(new HcRow(s, news.Contains(s), () => Pick(s))); }
    }
    /// <summary>One column for every turn that is still remembered, as high as its news weighed.</summary>
    void Days()
    {
        days.Clear(); int from = Math.Min(First, Math.Max(1, facts.Last - 12)); var loads = Enumerable.Range(from, facts.Last - from + 1).Select(t => (Turn: t, Stories: Broadcast.Of(V, t))).ToList(); double most = Math.Max(1, loads.Max(l => l.Stories.Sum(s => s.Weight)));
        foreach (var (t, stories) in loads) days.Add(new HcDay(t, (float)(stories.Sum(s => s.Weight) / most), t == day, stories.Count == 0 ? $"Turn {t}\nNo news." : $"Turn {t}\n{stories[0].Headline}" + (stories.Count > 1 ? $"\n{stories.Count - 1} more" : ""), () => { Run(false); if (t == day) return; Ears.Instead(); Sfx.Play(t < day ? "hc_archive#1" : "hc_archive#2"); Open(t); })).Min(loads.Count < 9 ? 38 : 18, 46).Grow(loads.Count >= 9); days.Visible = loads.Count > 1;
    }

    // ------------------------------------------------------------ who owns the screens

    /// <summary>The tutorial leaves the screens to others, and after the match nobody watches.</summary>
    bool Tells => !V.Over && V.Me.Alive && Game.Guide == null;
    /// <summary>Who tells the story: three things that a House can do with the screens in its lands.</summary>
    void Orders()
    {
        orders.Clear(); orders.Visible = Tells; if (!Tells) return; var v = V; var me = v.Me; var soon = Hud.Ahead(v, Game.Orders.Where(o => o.Kind != OrderKind.Screens)).Me; double risk = Balance.BendRisk(soon, v.RisingPublic), shame = Balance.Shame(me.Id, Balance.BendShame); string daily(double x) => $"{x * v.Pace:0.#}";
        var frame = orders.Add(new PanelContainer()); frame.AddThemeStyleboxOverride("panel", Kit.Shared("hc orders", () => { var g = Kit.Glass(12); g.ContentMarginTop = 11; return g; })); var col = frame.Add(Kit.Col(6)); var head = col.Add(Kit.Row(8)); head.Add(Kit.Label("Who owns the screens", 13, Ui.Text, Ui.Head)).Grow();
        var left = Checker.Left(v, Game.Orders); foreach (var (icon, n) in new[] { ("credits", left.Credits), ("influence", left.Influence), ("command", left.Command) }) { var x = head.Add(Kit.Row(3)).Tip($"You have {Math.Floor(n + 1e-6):0} {(icon == "command" ? n == 1 ? "command" : "commands" : icon)} left"); x.Add(Kit.Icon(icon, 15)); x.Add(Kit.Label($"{Math.Floor(n + 1e-6):0}", 15, Ui.Dim, Ui.CondSemi)).Quiet(); }
        var (state, tone) = Broadcast.SignalOf(v) == Signal.Stolen ? ("The Rising has stolen the signal.", Ui.Bad) : me.Screens == "" ? ("Nobody. Each channel shows what sells.", Ui.Dim) : me.Screens == Balance.Black ? ($"Black until turn {me.ScreensUntil}.", Ui.Warn) : ($"Yours until turn {me.ScreensUntil}.", Ui.Good); col.Add(Hud.Label(state, 14, tone, Ui.Medium)).SizeFlagsVertical = SizeFlags.ShrinkBegin;
        void Act(string title, string effect, string key, string tip, Color? tint = null) => col.Add(new HcOrder(Game, title, effect, new Order(OrderKind.Screens) { Key = key }, tip, tint));
        Act("Buy the channels", $"Standing +{daily(Balance.BoughtFame)} a turn for {Balance.BoughtTurns} turns\nGolds −{Balance.BoughtGold:0}", Balance.Buy, $"The news will admire you. Golds think that nobody should have to pay for it.\nIt also makes a bent story safer, and when the Rising steals the signal, your channels cut it off {Balance.StealCut * 100:0}% of the time.");
        Act("Bend this turn's story", $"Setbacks −{Balance.BendShare * 100:0}%, Coppers −{Balance.BendCopper:0}\n{risk * 100:0}% to be found out", Balance.Bend, $"Give this order before a risky turn. Whatever costs you standing and fear when the turn ends, an unjust war as much as a lost battle, costs {Balance.BendShare * 100:0}% less.\nWith a chance of {risk * 100:0}% the true pictures come out. Then you lose everything, and {shame:0.#} standing more. A cunning Politico and channels of your own make that less likely.\nIf nothing goes wrong this turn, you get the influence back.");
        Act("Black out the screens", $"Rising −{daily(Balance.BlackCalm)} a turn for {Balance.BlackTurns} turns\nColors −{Balance.BlackHurt:0}", Balance.Black, $"Without pictures and songs the Rising grows by {daily(Balance.BlackCalm)} less each turn in all your provinces, and it cannot steal the signal. Everybody is angry with you: each Color loses {Balance.BlackHurt:0} loyalty now and {daily(Balance.BlackDaily)} more each turn.", Ui.Bad);
    }

    // ------------------------------------------------------------ what is true

    /// <summary>The Politico of the House, who does not work for any channel.</summary>
    void Truth()
    {
        truth.Clear(); if (now == null) return; var me = V.Me; var who = me.Holder(Office.Politico); var row = truth.Add(Kit.Pad(16, 14, 18, 14)).Add(Kit.Row(18)); var face = Portrait.Of(who, me.Id, 94); face.SizeFlagsVertical = SizeFlags.ShrinkBegin; row.Add(face);
        var col = row.Add(Kit.Col(4)).Grow(true, true); var head = col.Add(Kit.Row(8)); head.Add(Kit.Label("What your Politico knows", 15, Ui.Accent, Ui.Semi)); head.Add(Kit.Label(who?.Name ?? $"{(me.Circle.Find(p => p.Office == Office.Politico) is { } away ? $"{away.Name} is a guest of {Game.HouseName(away.GuestOf)}" : "The chair is empty")}. These are the bare reports.", 15, Ui.Dim)).Grow();
        // What it means for the player stands below the report, as it was said during the replay. Then the name of the report moves up into the first line, so that both of them fit.
        var word = now.Turn < facts.Last ? null : V.Happenings.FirstOrDefault(h => now.Facts.Contains(h.Text)) is { } happened ? Game.Politico.Means(happened) : V.Me.News.FirstOrDefault(n => n.Turn == V.Turn - 1 && now.Facts.Contains(n.Text)) is { } report ? Game.Politico.Means(report) : null; if (word != null && now.Plain != "") head.Add(Kit.Label(now.Plain, 15, word.Weight > Weight.Note ? Adviser.Tone(word.Weight) : Ui.Text, Ui.Semi));
        // The duels of the last turn can be read round by round. The row of rounds stands in the place of the short line, which says no more than the report does, so that the whole report fits below it.
        var rounds = V.Happenings.FirstOrDefault(h => h.Kind == HappeningKind.Duel && now.Facts.Contains(h.Text) && now.Turn >= facts.Last) is { } duel ? DuelStrip.Of(Game, duel) : null;
        // First what it was, in a few words, and then every number. A short report is set larger, so that the truth is never smaller than the picture.
        // The report begins with what the line above it already says. Of the reforms of others only the name is known, and one's own is explained.
        string said = rounds != null ? now.Facts.Replace(" " + Duels.Course, "\n" + Duels.Course) : now.Facts == "" ? "This runs every evening. There is nothing in it that you have to know." : now.Key.StartsWith("reform") ? now.Yours ? Lore.Reform(now.Key[7..]).Text : now.Facts : now.Plain != "" && now.Facts.IndexOf(": ", StringComparison.Ordinal) is > 0 and < 48 and var k && !now.Facts[..k].Contains('.') ? now.Facts[(k + 2)..] : now.Facts; if (word != null) said += "\n" + Adviser.Words(word.Text); bool named = rounds == null && word == null && now.Plain != "" && now.Facts != ""; if (rounds != null) col.Add(rounds); if (named) col.Add(Kit.Label(now.Plain, 19, Ui.Text, Ui.Semi)).ClipText = true;
        float room = truth.Size.Y - 28 - 24 - (rounds != null ? rounds.GetCombinedMinimumSize().Y + 4 : named ? 29 : 0), wide = truth.Size.X - 322; int size = 20; while (size > 14 && Ui.Serif.GetMultilineStringSize(said, HorizontalAlignment.Left, wide, size) is var all && all.Y + size / 4 * (MathF.Round(all.Y / Ui.Serif.GetHeight(size)) - 1) > room) size--;
        if (size > 18 && Ui.Serif.GetMultilineStringSize(said, HorizontalAlignment.Left, wide, 18).Y / Ui.Serif.GetHeight(18) < Ui.Serif.GetMultilineStringSize(said, HorizontalAlignment.Left, wide, size).Y / Ui.Serif.GetHeight(size) - .5f) size = 18;   // no line for one word alone
        var read = col.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Grow(true, true); read.GetVScrollBar().CustomMinimumSize = new(6, 0); var words = read.Add(Kit.Col(8)).Grow(); var l = words.Add(Kit.Label(said, size, now.Facts == "" ? Ui.Dim : Ui.Text, Ui.Serif, true)); l.AddThemeConstantOverride("line_spacing", size / 4); l.VerticalAlignment = VerticalAlignment.Top;
        var go = row.Add(Kit.Col(6)).Min(154).Mid(); int there = now.Region;
        if (there >= 0 && there < V.Regions.Count) { World? all = Hc.Whole(now.Key) ? Lore.Regions[there].World : null; var b = go.Add(Kit.Button("Show on the map", () => { Game.CloseWindow(); if (all != null) Game.Visit(all); else Game.Select(there, true); }, tip: $"{(all is { } w ? Lore.Of(w).Name : GameScreen.Place(there))}\nCloses the HC and turns the map to it.", icon: "map")).Min(0, 40); Silver(b); }
        if (V.Me.News.Count > 0) go.Add(Kit.Button("All reports", Reports, tip: "Every piece of news of the match, without the pictures.\nT", icon: "archive")).Min(0, 36);
    }
#if DEBUG
    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "clock_gettime")] static extern int Now4Test(int which, long[] time);
    /// <summary>The time that this thread has really worked, in milliseconds, whatever else the machine does.</summary>
    public static double At() { if (!OperatingSystem.IsLinux()) return System.Diagnostics.Stopwatch.GetElapsedTime(0).TotalMilliseconds; var t = new long[2]; Now4Test(3, t); return t[0] * 1e3 + t[1] / 1e6; }
    public string Cpu4Test()
    {
        string all = ""; void Of(string name, Action a) { double t = At(); a(); double one = At() - t; t = At(); a(); all += $"{name} {one:0.0}/{At() - t:0.0} ms, "; }
        Of("tabs", Tabs); Of("orders", Orders); Of("truth", Truth); Of("feed", Feed); Of("days", Days); Of("show", () => Show(now)); Of("refresh", () => Refresh(null)); Of("open", () => Open(day)); return all;
    }
    public void Speaker4Test(string key) { program[program.IndexOf(now)] = now = now with { Speaker = key }; HcPresenter.Presenter(key, 700); foreach (var k in HcPresenter.Table) HcPresenter.Presenter(k, 700); Show(now); }
    public void Words4Test(string head, string lead) { program[program.IndexOf(now)] = now = now with { Headline = head, Lead = lead }; Show(now); }
    public void Reports4Test() => Reports(); public void Step4Test(int way) => Step(way); public void Turn4Test(int way) => Turn(way); public void Channel4Test(Channel c) => Pick(c); public void Story4Test(int n) => Pick(program[n % program.Count]); public void Day4Test(int turn) { Run(false); Open(turn); } public void Run4Test(bool on) => Run(on); public void Steal4Test() => box.Face(now.Channel).Steal();
    public string Now4Test() => $"day {day} of {facts.Last}, story {program.IndexOf(now) + 1} of {program.Count}, {now.Channel}: {now.Headline}, {(runs ? "runs" : "stopped")}{(reports != null ? ", all reports" : "")}";
    public string List4Test() => string.Join("\n", program.Select((s, i) => $"{i} {s.Channel} [{s.Key}] {s.Headline} | {s.Lead} | {s.Facts} | {Hc.Place(s)} {Footage.Of(s)} {s.Speaker} {s.Weight} {s.Yours} PLAIN {s.Plain}")); public bool Ready4Test => program.All(s => Footage.Settled(Footage.Of(s)) && (s.Speaker == "" || s.Speaker == "table" || HcPresenter.Presenter(s.Speaker, 700) != null));
#endif
    HcReports? reports;
    /// <summary>Lays all reports of the match over the box, or takes them away.</summary>
    void Reports()
    {
        if (reports != null) { Desk(false); reports.QueueFree(); reports = null; box.Visible = bar.Visible = keys.Visible = true; return; }
        if (V.Me.News.Count == 0) return; Run(false); Desk(true); reports = this.Add(new HcReports(Game, Reports)); box.Visible = bar.Visible = keys.Visible = false; Arrange(); reports.Appear();
    }
    static void Silver(Button b) { foreach (var s in Kit.States) b.AddThemeStyleboxOverride(s, Kit.Shared("silver " + s, () => { var x = Ui.Box(s switch { "hover" => Colors.White, "pressed" => Ui.Silver.Darkened(.15f), _ => Ui.Silver }); x.ContentMarginLeft = x.ContentMarginRight = 16; return x; })); foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color" }) b.AddThemeColorOverride(c, Ui.Onyx); b.AddThemeFontOverride("font", Ui.Semi); }

    /// <summary>The thin line below the box that shows how long the story will stay, and what the space bar does.</summary>
    sealed partial class Clockwork : Control
    {
        public Action? Toggle; float part; bool runs;
        public void Set(float part, bool runs) { if (Math.Abs(part - this.part) < .0004f && runs == this.runs) return; (this.part, this.runs) = (part, runs); QueueRedraw(); }
        public override void _Draw()
        {
            string say = runs ? "Space stops here" : "Stopped. Space goes on"; int size = Hud.Fine(13); float w = Ui.Body.GetStringSize(say, fontSize: size).X, end = Size.X - w - 26, y = Size.Y / 2; DrawString(Ui.Body, new(Size.X - w, y + 4.5f), say, fontSize: size, modulate: Ui.Mute); float x = Size.X - w - 14;
            if (runs) { DrawRect(new(x, y - 4, 2.5f, 8), Ui.Dim); DrawRect(new(x + 5, y - 4, 2.5f, 8), Ui.Dim); } else DrawColoredPolygon([new(x, y - 4.5f), new(x + 8, y), new(x, y + 4.5f)], Ui.Dim); DrawRect(new(0, y - .5f, end, Ui.Hair), Ui.Faint); DrawRect(new(0, y - 1, end * part, 2), Ui.Silver);
        }
    }
}

/// <summary>One of the four channels at the top: its sign, its name, and how many stories it has.</summary>
public partial class HcTab : RichButton
{
    readonly Channel channel; readonly bool on; readonly int count; float clock;
    public HcTab() { }
    public HcTab(Channel c, bool on, int count, Action pick)
    {
        (channel, this.on, this.count) = (c, on, count); Pressed += pick; FocusMode = FocusModeEnum.None; TooltipText = $"{Hc.Name(c)}\n" + c switch { Channel.Society => "Power and politics, as the Society wants them seen.", Channel.Legions => "War and fleets.", Channel.Circuit => "Duels, high families and gossip.", _ => "What was not meant to be seen, and the Rising." } + (count == 0 ? "\nNo news in this turn." : $"\n{WindowParts.Count(count, "story", "stories")} in this turn.");
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"hctab {s} {on}", () => { var x = Ui.Box(on ? Ui.Silver : s == "hover" ? new Color(1, 1, 1, .1f) : new(0, 0, 0, .35f), 0, Ui.Line); x.BorderWidthRight = 0; return x; })); if (c == Channel.Net) foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"hctab last {s} {on}", () => Ui.Box(on ? Ui.Silver : s == "hover" ? new Color(1, 1, 1, .1f) : new(0, 0, 0, .35f), 0, Ui.Line)));
    }
    public override void _Draw()
    {
        var ink = on ? Ui.Onyx : IsHovered() ? Ui.Text : new Color(Ui.Text, .82f); HcSign.Paint(this, channel, new(Size.X / 2, 17), channel == Channel.Circuit ? 10.5f : 10, ink); string s = Hc.Short(channel), n = count > 0 ? $"{count}" : ""; float a = Ui.Medium.GetStringSize(s, fontSize: 14).X, b = n == "" ? 0 : Ui.CondBold.GetStringSize(n, fontSize: 15).X + 5, x = (Size.X - a - b) / 2;
        DrawString(on ? Ui.Semi : Ui.Medium, new(x, 45), s, fontSize: 14, modulate: ink); if (n != "") DrawString(Ui.CondBold, new(x + a + 5, 45), n, fontSize: 15, modulate: on ? Ui.Onyx : Ui.Accent);
    }
}

/// <summary>One story in the list: a small picture with the sign of its channel, the headline, and below it in plain words what really happened, so that a whole turn can be read at one look. A line on the left marks what concerns the player's own House.</summary>
public partial class HcRow : RichButton
{
    public readonly Story Story = null!; readonly Thumb thumb = null!; readonly MarginContainer? inside; readonly Label head = null!, place = null!;
    public HcRow() { }
    public HcRow(Story s, bool news, Action pick)
    {
        Story = s; Pressed += pick; FocusMode = FocusModeEnum.None; CustomMinimumSize = new(0, 84); var pad = inside = this.Add(Kit.Pad(8, 8, 10, 8).Quiet()).Fill(); var row = pad.Add(Kit.Row(12).Quiet()); thumb = row.Add(new Thumb(s)).Quiet().Min(121, 68); thumb.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        var col = row.Add(Kit.Col(1).Quiet()).Grow(); head = col.Add(Hud.Label(s.Headline, 15, Ui.Text, Ui.Semi, true)).Quiet(); head.MaxLinesVisible = 3; head.AddThemeConstantOverride("line_spacing", 0); bool plain = s.Plain != "" && !s.Headline.EndsWith(s.Plain); place = col.Add(Hud.Label(plain ? s.Plain : Hc.Place(s), 14, Ui.Dim, wrap: true)).Quiet(); place.MaxLinesVisible = 2; place.AddThemeConstantOverride("line_spacing", 0); place.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        if (s.Yours && news) { var mark = this.Add(new ColorRect { Color = Ui.Accent }.Quiet()); mark.Position = default; mark.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide); mark.CustomMinimumSize = new(3, 0); mark.OffsetRight = 3; TooltipText = "This is about your House or your lands."; }
        pad.MinimumSizeChanged += Fit; Fit(); Set(false, true, true);
    }
    void Fit() { if (inside != null) CustomMinimumSize = new(0, Math.Max(84, inside.GetCombinedMinimumSize().Y)); }
    /// <summary>On is the story on the box now. Those of other channels step back a little.</summary>
    public void Set(bool on, bool near, bool runs)
    {
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"hcrow {s} {on}", () => Ui.Box(on ? new Color(1, 1, 1, .10f) : s is "hover" or "pressed" ? new Color(1, 1, 1, .07f) : Colors.Transparent, 0, on ? Ui.Text : null))); head.AddThemeColorOverride("font_color", on || near ? Ui.Text : Ui.Dim); thumb.Modulate = new(1, 1, 1, on || near ? 1 : .62f);
    }

    /// <summary>The picture of a story, small. It comes when it has been read from the disk.</summary>
    public sealed partial class Thumb : Control
    {
        readonly Story? s; readonly string key = ""; Texture2D? t;
        public Thumb() { }
        public Thumb(Story s) { this.s = s; key = Footage.Small(Footage.Of(s)); TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
        public override void _Process(double delta) { if (t != null || s == null) return; t = Footage.Take(key); if (t != null || Footage.Settled(key)) { QueueRedraw(); SetProcess(false); } }
        public override void _Draw()
        {
            if (s == null) return; var all = new Rect2(default, Size); DrawRect(all, new("050507")); if (t != null) DrawTextureRect(t, all, false, new(1.08f, 1.08f, 1.08f)); else HcSign.Paint(this, Channel.Society, Size / 2, 15, new(1, 1, 1, .6f)); for (float y = 1; y < Size.Y; y += 3) DrawRect(new(0, y, Size.X, 1), new(0, 0, 0, .16f));
            DrawRect(new(0, Size.Y - 19, 45, 19), new(0, 0, 0, .72f)); HcSign.Paint(this, s.Channel, new(22.5f, Size.Y - 9.5f), 7.4f, Ui.Text); DrawRect(new(.5f, .5f, Size.X - 1, Size.Y - 1), new(1, 1, 1, .28f), false, Ui.Hair);
        }
    }
}

/// <summary>One turn on the line of the match.</summary>
public partial class HcDay : RichButton
{
    readonly int turn; readonly float load; readonly bool on;
    public HcDay() { }
    public HcDay(int turn, float load, bool on, string tip, Action pick) { (this.turn, this.load, this.on) = (turn, load, on); TooltipText = tip; Pressed += pick; FocusMode = FocusModeEnum.None; CustomMinimumSize = new(18, 46); foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"hcday {s} {on}", () => Ui.Box(on ? Ui.Silver : s is "hover" or "pressed" ? new Color(1, 1, 1, .12f) : Colors.Transparent))); }
    public override void _Draw() { float h = 3 + 20 * MathF.Sqrt(load), y = 26, x = Size.X / 2; var ink = on ? Ui.Onyx : Ui.Text; if (load > 0) DrawRect(new(x - 4, y - h, 8, h), on ? ink : new(ink, .62f)); DrawRect(new(on ? 3 : 0, y, Size.X - (on ? 6 : 0), Ui.Hair), new(ink, .35f)); DrawString(on ? Ui.CondBold : Ui.CondSemi, new(0, 41), $"{turn}", HorizontalAlignment.Center, Size.X, Hud.Fine(13), on ? ink : Ui.Dim); }
}

/// <summary>An order about the screens on one plate: what it is called and costs, and below it what it does, or why it cannot be given now.</summary>
public partial class HcOrder : RichButton
{
    readonly MarginContainer? inside;
    public HcOrder() { }
    public HcOrder(GameScreen g, string title, string effect, Order o, string tip, Color? tint)
    {
        bool planned = g.Orders.Contains(o); var price = Balance.PriceOf(g.V.Me, o); string? no = planned ? null : g.Why(o); Disabled = no != null; Pressed += () => { if (planned) g.Cancel(o); else g.Give(o); };
        TooltipText = planned ? title + "\nThis happens when you end the turn. Click to take the order back." : title + "\n" + effect.Replace("\n", ", ").TrimEnd('.') + ".\n" + tip + "\nCost: " + Kit.CostText(price) + (no == null ? "" : "\n!" + no); var line = tint ?? Colors.White;
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"hcorder {s} {planned} {tint}", () => planned ? Ui.Box(new Color(Ui.Accent, s == "hover" ? .26f : .16f), 0, Ui.Accent) : Ui.Box(new Color(1, 1, 1, s switch { "hover" => .1f, "pressed" => .16f, "disabled" => 0, _ => .03f }), 0, new Color(line, s switch { "hover" or "pressed" => .9f, "disabled" => .10f, _ => tint == null ? .26f : .45f }))));
        var pad = inside = this.Add(Kit.Pad(11, 5, 11, 6).Quiet()).Fill(); var col = pad.Add(Kit.Col(-1).Quiet()); var top = col.Add(Kit.Row(8).Quiet()); top.Add(Hud.Label(title, 15, no != null ? Ui.Dim : planned ? Ui.Text : tint?.Lightened(.2f) ?? Ui.Text, Ui.Semi)).Quiet().Grow(); if (planned) top.Add(Kit.Icon("undo", 16, Ui.Accent)); else top.Add(Kit.Cost(price, g)).Mid();
        col.Add(Hud.Label(planned ? "Planned. Click to undo." : no ?? effect.Replace("\n", ", "), 14, planned ? Ui.Accent : Ui.Dim, Ui.Cond, true)).Quiet(); pad.MinimumSizeChanged += Fit; Fit();
    }
    void Fit() { if (inside != null) CustomMinimumSize = new(0, inside.GetCombinedMinimumSize().Y); }
}
