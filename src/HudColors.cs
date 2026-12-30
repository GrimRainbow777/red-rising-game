using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;
using Mood = RedRising.Rules.Mood;

namespace RedRising;

/// <summary>
/// The Colors of the Society as their great pyramid, and below it the six that carry the House, one line each. When one of them is open, what can be done about it takes the place of the lines,
/// and the pyramid leads to the others.
/// </summary>
public partial class HudColors : GamePanel
{
    /// <summary>Loyalty and fear as plain bars, for other screens. In here loyalty is solid and fear is hatched, both in the hue of the Color.</summary>
    public static readonly Color Love = Ui.Silver, Dread = new("8b8e95");
    const int Inner = GameScreen.LeftWidth - 28;
    /// <summary>The Color that is open.</summary>
    public Caste? Open => open;
    Caste? open; bool opening; int fresh, seat = -1; ScrollContainer scroll = null!; VBoxContainer list = null!; Dictionary<Caste, Pyramid.Stone>? was;

    /// <summary>Opens a Color, for buttons elsewhere.</summary>
    public void Show(Caste c) { open = c; opening = true; Refresh(); }
    void Pick(Caste c) { open = open == c ? null : c; opening = true; Refresh(); }

    public override void Refresh()
    {
        var kept = IsInstanceValid(scroll) ? (scroll.CustomMinimumSize.Y, scroll.ScrollVertical) : (0, 0); this.Clear(); var v = Game.V; AddThemeStyleboxOverride("panel", Kit.Shared("colors", () => { var g = Kit.Glass(0); g.ContentMarginLeft = g.ContentMarginRight = 13; g.ContentMarginTop = 11; g.ContentMarginBottom = 9; return g; }));
        fresh = 2; if (seat != v.Seat) { seat = v.Seat; open = null; was = null; } var (then, _) = Hud.Ahead(v, Game.Orders); var col = this.Add(Kit.Col(0));
        var head = col.Add(new Control()).Quiet().Min(0, 22); if (open is { } chosen) Title(head, chosen, then); else head.Add(new RichBox().Tip("The Colors\nEveryone is born into a Color, and each one carries a part of your House.\nA Color works for you while it is loyal, afraid, or enough of both.")).Fill().Add(Kit.Label("The Colors", 14, Ui.Text, Ui.Head));
        col.Add(Kit.Gap(5)); col.Add(Kit.Ticks()); col.Add(Kit.Gap(12));

        var all = Enum.GetValues<Caste>(); var now = all.ToDictionary(c => c, c => new Pyramid.Stone((float)v.Me.Mood(c).Loyalty, v.Me.Mood(c).Obedience, About(c, then), Planned(c) != null)); const int wide = Inner - 6;
        var stones = new Pyramid(wide, now, was, v.RisingPublic ? (float)v.RebelRegions / v.RebelLimit : 0, open, Pick) { Position = new((Inner - wide) / 2, 0) }; stones.Size = stones.CustomMinimumSize; was = now; var hold = col.Add(new Control()).Quiet().Min(0, stones.Size.Y); hold.Add(stones); col.Add(Kit.Gap(v.RisingPublic ? 14 : 10));
        // Beside the tip is room for the number that the red line stands for.
        if (v.RisingPublic) { var r = hold.Add(new RichBox { AnchorLeft = 1, AnchorRight = 1, GrowHorizontal = GrowDirection.Begin }).Tip(Rebels()); var box = r.Add(Kit.Col(-3)); var top = box.Add(Kit.Row(5)); top.Alignment = BoxContainer.AlignmentMode.End; top.Add(Kit.Icon("rising", 17, Hud.Rebel)); top.Add(Kit.Label($"{v.RebelRegions}", 20, Hud.Rebel, Ui.CondBold)); box.Add(Kit.Label($"of {v.RebelLimit}", 14, Ui.Dim, Ui.Cond)).HorizontalAlignment = HorizontalAlignment.Right; }

        scroll = col.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Min(0, kept.Item1); list = scroll.Add(Kit.Col(0)).Grow();
        if (open is { } one) { var more = list.Add(Kit.Pad(0, 0, 0, 3)); if (opening) more.Appear(); Detail(more.Add(Kit.Col(7)), one, then); } else foreach (var c in all) Line(c, then);
        var s = scroll; bool same = !opening; Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = same ? kept.Item2 : 0; }).CallDeferred(); opening = false;
    }
    /// <summary>The panel is as high as its lines. When many orders lie below it there is less room, and they scroll.</summary>
    public override void _Process(double delta)
    {
        // While the screen is handed to the first player there are no lines yet, and wrapped texts know their height only after one layout.
        if (list == null) return; if (fresh > 0) { fresh--; return; }
        float want = Math.Max(60, Math.Min(list.GetCombinedMinimumSize().Y, Game.Get<HudOrders>().GlobalPosition.Y - scroll.GlobalPosition.Y - GameScreen.Edge - 10)); if (Math.Abs(scroll.CustomMinimumSize.Y - want) > .5f) scroll.CustomMinimumSize = new(0, want);
        // Everything in the panel was taken out and put back within one frame, and then it does not always notice how high it has to be.
        float high = GetCombinedMinimumSize().Y; if (Math.Abs(Size.Y - high) > .5f) Size = new(Size.X, high);
    }
    string Rebels() => $"The Rising holds {Count(Game.V.RebelRegions)}\nRebels gather in secret where Reds are treated badly. If they hold {Game.V.RebelLimit} provinces, every House loses.";
    static string Count(int n) => n == 0 ? "no province" : n == 1 ? "1 province" : $"{n} provinces";

    string About(Caste c, House then)
    {
        var m = Game.V.Me.Mood(c); var next = Hud.Next(Game.V, then, c).Obedience; string turns = next == m.Obedience || Game.V.Over ? "" : $"\nThey will be {Hud.State(next).Word.ToLower()} next turn, unless something changes.";
        return $"{c}: {Hud.State(m.Obedience).Word.ToLower()}\n{Lore.ColorJob(c)}\nLoyalty {m.Loyalty:0}, fear {m.Fear:0}. Together they hold {m.Hold:0} of 100, and it takes {Mood.Willing} to keep them willing.{turns}";
    }
    /// <summary>How a Color behaves now, or how it will behave next turn when that is about to change.</summary>
    (string Word, Color Tone) Behavior(Caste c, House then)
    {
        var now = Game.V.Me.Mood(c).Obedience; var next = Hud.Next(Game.V, then, c).Obedience; return next == now || Game.V.Over ? Hud.State(now) : ("Soon " + Hud.State(next).Word.ToLower(), Hud.State(next).Tone);
    }
    Order? Planned(Caste c) => Game.Orders.Find(o => o.Kind is OrderKind.Favor or OrderKind.Intimidate && o.Color == c);
    /// <summary>One Color in one line: its Sigil, its name, what holds it, and how it behaves.</summary>
    void Line(Caste c, House then)
    {
        var m = Game.V.Me.Mood(c); var (word, tone) = Behavior(c, then); var t = list.Add(new Tile(() => Pick(c), About(c, then), 0, 0)); var row = t.Body.Min(0, 30).Add(Kit.Row(0));
        row.Add(Kit.Icon(c.ToString().ToLower(), 19, Ui.Text)); row.Add(new Control().Quiet()).Min(9); var name = row.Add(Kit.Row(5)).Min(62); name.Add(Kit.Label(c.ToString(), 15, Ui.Text, Ui.Semi)); if (Planned(c) != null) name.Add(Kit.Icon("check", 13, Ui.Accent));
        row.Add(new Hold(m, then.Mood(c), Ui.Of(c))).Grow(); var l = row.Add(Kit.Label(word, 15, tone, word.Length > 9 ? Ui.CondSemi : Ui.Medium)).Min(78); l.HorizontalAlignment = HorizontalAlignment.Right;
    }
    /// <summary>While a Color is open it takes the place of the title. A click on it leads back to all of them.</summary>
    void Title(Control on, Caste c, House then)
    {
        var (word, tone) = Behavior(c, then); var t = on.Add(new Tile(() => Pick(c), About(c, then), 0, 0)).Fill(); (t.OffsetLeft, t.OffsetRight, t.OffsetTop, t.OffsetBottom) = (-6, 6, -3, 3); var row = t.Body.Add(Kit.Pad(6, 0, 5, 0)).Add(Kit.Row(8));
        row.Add(Kit.Icon(c.ToString().ToLower(), 21, Ui.Of(c))); row.Add(Kit.Label(c.ToString(), 17, Ui.Text, Ui.Title)); if (Planned(c) != null) row.Add(Kit.Icon("check", 14, Ui.Accent)); row.Add(Kit.Spring()); row.Add(Kit.Label(word, 15, tone, Ui.Medium)); row.Add(Kit.Icon("close", 14, Ui.Text));
    }

    void Detail(VBoxContainer col, Caste c, House then)
    {
        var v = Game.V; var m = v.Me.Mood(c); var after = then.Mood(c);
        if (Loss(c) is var loss && loss != "") col.Add(Kit.Label(loss, 15, Ui.Text, wrap: true));

        col.Said(Speech.Say("window " + c, Speech.OfColor(v, c), v.Seat, v.Turn), Ui.Of(c), Speech.Speaker(c), 15);

        // Loyalty first, and what fear adds on top of it: the same sum that decides how a Color behaves.
        var hold = col.Add(new RichBox()).Tip($"What holds them\nLoyalty counts in full, and fear fills part of what is missing.\nThey are willing from {Mood.Willing}, slow down below that, strike below {Mood.Slowing}, and defy you below {Mood.Striking}."); var stack = hold.Add(Kit.Col(4)); hold.MouseDefaultCursorShape = CursorShape.Help;
        var words = stack.Add(Kit.Row(5)); words.Add(Kit.Label("Your hold on them", 14, Ui.Dim)).Grow(); words.Add(Kit.Label($"{m.Hold:0}", 18, Hud.State(m.Obedience).Tone, Ui.CondBold)); words.Add(Kit.Label(m.Hold < Mood.Willing - .5 ? $"of {Mood.Willing} needed" : $"{Mood.Willing} is enough", 14, Ui.Dim)); stack.Add(new Hold(m, m, Ui.Of(c), 10, true));
        var key = stack.Add(Kit.Row(6)); foreach (var (fear, name, n) in new[] { (false, "Loyalty", m.Loyalty), (true, "Fear", m.Fear) }) { if (fear) key.Add(Kit.Spring()); key.Add(new Swatch(Ui.Of(c), fear)).Mid(); key.Add(Kit.Label(name, 14, Ui.Dim)); key.Add(Kit.Label($"{n:0}", 16, Ui.Text, Ui.CondBold)); }
        var grid = col.Add(new GridContainer { Columns = 3 }); grid.AddThemeConstantOverride("h_separation", 7); grid.AddThemeConstantOverride("v_separation", 0);
        void Line(bool fear, double by, string why, Color ink) { grid.Add(Kit.Icon(fear ? "fear" : "loyalty", 15, Ui.Dim)); var n = grid.Add(Kit.Label(Hud.Signed(by), 15, ink, Ui.CondSemi)); n.HorizontalAlignment = HorizontalAlignment.Right; grid.Add(Kit.Label(why, 14, Ui.Dim)); }
        if (Math.Abs(after.Loyalty - m.Loyalty) >= .05) Line(false, after.Loyalty - m.Loyalty, "Your choices this turn", Ui.Text); if (Math.Abs(after.Fear - m.Fear) >= .05) Line(true, after.Fear - m.Fear, "Your choices this turn", Ui.Text);
        foreach (var (fear, by, why) in Hud.Drift(v, then, c)) Line(fear, by, why, by > 0 ? Ui.Good : fear ? Ui.Dim : Ui.Bad);

        Choices(col, c, m);
        if (c == Caste.Red) Mines(col, then.Quota);
    }
    void Choices(VBoxContainer col, Caste c, Mood m)
    {
        var other = Balance.Resents(c); double gain = Balance.FavorGain(m);
        col.Add(Game.Order("loyalty", "Favor", $"Loyalty +{gain:0}\n{other}s −{Balance.Resentment:0}", new Order(OrderKind.Favor) { Color = c }, $"Every favor offends another Color. The {other}s resent this one, and lose {Balance.Resentment:0} loyalty.\nRepeating it soon is worth less."));
        col.Add(Game.Order("fear", "Intimidate", $"Fear +{Balance.ThreatFear:0}, loyalty −{Balance.ThreatHurt:0}", new Order(OrderKind.Intimidate) { Color = c }, "Fear is quick, but it fades, and every province you lose breaks a piece of it." + (c == Caste.Red ? $"\nIt adds {Balance.ThreatRising:0} to the Rising in all your provinces." : "")));
    }

    /// <summary>What it costs that a Color holds back, or nothing while it is willing.</summary>
    string Loss(Caste c)
    {
        var v = Game.V; var m = v.Me.Mood(c); if (m.Obedience == Obedience.Willing) return ""; bool strike = m.Obedience >= Obedience.Striking;
        var calm = Hud.Loyal(v.Me, c); var land = v.Mine.Select(r => (r.Id, r.Mines, r.Markets, r.Troops ?? 0)).ToList(); Income now = Balance.IncomeOf(v.Me, land, v.Pace), full = Balance.IncomeOf(calm, land, v.Pace);
        double Short(double a, double b) => b > 0 ? Math.Round((1 - a / b) * 100) : 0; double weaker = Short(Balance.TroopQuality(v.Me), Balance.TroopQuality(calm));
        return c switch
        {
            Caste.Silver => $"You now earn {Short(now.Credits, full.Credits)}% fewer credits.", Caste.Copper => $"You now get {Short(now.Influence, full.Influence)}% less influence" + (strike ? " and one command fewer." : "."), Caste.Red => $"You now get {Short(now.Helium, full.Helium)}% less helium-3.",
            Caste.Blue => strike ? "They refuse to fly." : "They still fly.", Caste.Gray when strike => $"Your troops now fight {weaker}% worse, and nobody enlists.", _ => $"Your troops now fight {weaker}% worse.",
        };
    }

    void Mines(VBoxContainer col, Quota planned)
    {
        var info = new[] { (Quota.Merciful, $"{Balance.QuotaYield(Quota.Merciful) * 100:0}% of the usual helium-3", ", and the Rising grows more slowly"), (Quota.Standard, "The usual helium-3", ""), (Quota.Brutal, $"{Balance.QuotaYield(Quota.Brutal) * 100:0}% of the usual helium-3", ", and the Rising grows faster") };
        var box = col.Add(Kit.Col(4)); box.Add(Kit.Heading("Mine quota", "mine"));
        box.Add(Kit.Choice(info.Select(x => (x.Item1, x.Item1.ToString(), $"{x.Item1} quota\n{x.Item2}. The Reds change by {Hud.Signed(Balance.QuotaMood(x.Item1, Game.V.Pace))} loyalty each turn{x.Item3}.\nIt takes no command and stays until you change it.")), planned, Set, Game.V.Over ? "The match is over." : null));
    }
    void Set(Quota q) { Game.Orders.RemoveAll(o => o.Kind == OrderKind.SetQuota); if (q == Game.V.Me.Quota) Game.Refresh(); else Game.Give(new Order(OrderKind.SetQuota) { Quota = q }); }

    /// <summary>
    /// The hold over a Color in one bar from 0 to 100: loyalty is solid, and what fear adds to it stands behind it as upright ticks. A notch shows where they begin to be willing, and with marks also where they stop working.
    /// What the planned orders will change is drawn pale.
    /// </summary>
    partial class Hold : Control
    {
        readonly Mood now = null!, soon = null!; readonly Color hue; readonly bool marks;
        public Hold() { }
        public Hold(Mood now, Mood soon, Color hue, int high = 6, bool marks = false) { (this.now, this.soon, this.hue, this.marks) = (now, soon, hue, marks); CustomMinimumSize = new(30, high + 6); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Pass; }
        public override void _Draw()
        {
            const float top = 3; float high = Size.Y - 6; float X0(double p) => MathF.Round(Size.X * (float)Math.Clamp(p, 0, 100) / 100); void Bar(double from, double to, Color c) { float a = X0(from), b = X0(to); if (b > a) DrawRect(new Rect2(a, top, b - a, high), c); }
            Bar(0, 100, new(1, 1, 1, .11f)); double low = Math.Min(now.Loyalty, soon.Loyalty); Bar(0, low, hue); if (soon.Loyalty > now.Loyalty + .5) Bar(low, soon.Loyalty, new(hue, .45f)); else if (soon.Loyalty < now.Loyalty - .5) Bar(low, now.Loyalty, new(hue, .3f));
            double most = Math.Max(now.Loyalty, soon.Loyalty), sure = Math.Min(now.Hold, soon.Hold), far = Math.Max(now.Hold, soon.Hold); for (float x = X0(most) + 2; x < X0(far); x += 3) DrawRect(new Rect2(x, top, 1, high), new(hue, x < X0(sure) ? .95f : .45f));
            if (marks) foreach (int at in new[] { Mood.Striking, Mood.Slowing }) DrawRect(new Rect2(X0(at), 0, 1, Size.Y), new(1, 1, 1, .45f)); DrawRect(new Rect2(X0(Mood.Willing), 0, 1, Size.Y), Ui.Text);
        }
    }
    /// <summary>A small piece of the bar beside the word it stands for.</summary>
    partial class Swatch : Control
    {
        readonly Color hue; readonly bool fear;
        public Swatch() { }
        public Swatch(Color hue, bool fear) { (this.hue, this.fear) = (hue, fear); CustomMinimumSize = new(13, 10); MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw() { if (fear) for (int x = 0; x < 13; x += 3) DrawRect(new Rect2(x, 0, 1, Size.Y), hue); else DrawRect(new Rect2(default, Size), hue); }
    }
}
