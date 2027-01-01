using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>A button made of other controls. It is as large as what lies in Body, and nothing in there takes the mouse from it.</summary>
public partial class Tile : RichButton
{
    public readonly MarginContainer Body = null!; public Func<Control>? Ledger;
    public Tile() { }
    /// <param name="back">What fills the tile at rest. A lit one is the chosen item: a silver plate, on which everything has to be black.</param>
    public Tile(Action press, string tip = "", int x = 8, int y = 6, Color? back = null, bool lit = false)
    {
        // Enter always ends the turn, so nothing on the panels may keep the keyboard after a click.
        TooltipText = tip; FocusMode = FocusModeEnum.None; Pressed += press; var rest = back ?? Colors.Transparent;
        void Paint(string state, Color c) => AddThemeStyleboxOverride(state, Kit.Shared($"tile {c.ToRgba32()} {lit}", () => Ui.Box(c)));
        Paint("normal", lit ? Ui.Silver : rest); Paint("disabled", rest); Paint("hover", lit ? Colors.White : rest.Blend(new(1, 1, 1, .09f))); Paint("pressed", lit ? Ui.Silver.Darkened(.1f) : rest.Blend(new(1, 1, 1, .16f)));
        Body = this.Add(Kit.Pad(x, y, x, y)).Fill(); Body.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Disabled; Body.MinimumSizeChanged += () => CustomMinimumSize = Body.GetCombinedMinimumSize();
    }
    /// <summary>For a tile that only explains itself. Whoever clicks on it instead of resting on it gets the same sum on a card that stays open.</summary>
    public Tile Explains(GameScreen g) { MouseDefaultCursorShape = CursorShape.Help; Pressed += () => card = Popover.Toggle(card, g, 336, () => IsInstanceValid(this) && IsInsideTree() ? this : null, c => c.Add(Ledger!())); return this; } static Popover? card;
    /// <summary>What is explained by an open card needs no tooltip that lies on top of it. The engine shows nothing at all for words that are only a space, so a ledger needs a sign that nobody sees.</summary>
    public override string _GetTooltip(Vector2 atPosition) => Popover.Of(this) ? "" : Ledger != null ? "=" : TooltipText;
    public override GodotObject _MakeCustomTooltip(string text) => text == "" ? null! : Ledger is { } l ? RichTip.Etch(l()) : base._MakeCustomTooltip(text);
}

/// <summary>A card that hangs from something on a panel, above every other panel, and points at it with a small corner. A click elsewhere or any key closes it.</summary>
public partial class Popover : PanelContainer
{
    readonly GameScreen game = null!; readonly Func<Control?> at = null!; readonly Action<VBoxContainer> fill = null!; readonly VBoxContainer col = null!; const int Air = 13; float nose; bool above;
    public Popover() { }
    Popover(GameScreen g, int width, Func<Control?> at, Action<VBoxContainer> fill)
    {
        (game, this.at, this.fill) = (g, at, fill); AddThemeStyleboxOverride("panel", Kit.Shared("popover", () => { var s = Kit.Slab(18); s.ShadowSize = 20; return s; })); col = this.Add(Kit.Col(12)); col.CustomMinimumSize = new(width - 36, 0);
    }
    /// <summary>Opens the card, or closes it when it is already open. At finds the control it hangs from, which panels may rebuild at any time.</summary>
    public static Popover? Toggle(Popover? was, GameScreen g, int width, Func<Control?> at, Action<VBoxContainer> fill)
    {
        if (was.Showing()) { was!.Close(); return null; }
        var p = new Popover(g, width, at, fill); g.Add(p); p.Appear(); p.Rebuild(); g.Say("ui_card", 2); return open = p;
    }
    static Popover? open;
    /// <summary>True while a card hangs from this control.</summary>
    public static bool Of(Control c) => open.Showing() && open!.at() == c;
    public void Rebuild() { if (game.Busy) { Close(); return; } col.Clear(); fill(col); }
    public void Close() { Visible = false; QueueFree(); }
    /// <summary>The key that has opened the card, if there is one. It also closes it.</summary>
    public Key Opener;

    public override void _Process(double delta)
    {
        if (game.Busy || game.Map.Playing || at() is not { } from) { Close(); return; }
        var r = from.GetGlobalRect(); Size = GetCombinedMinimumSize(); float edge = GameScreen.Edge, below = r.End.Y + Air, y = below + Size.Y > game.Size.Y - edge && r.Position.Y - Air - Size.Y > edge ? r.Position.Y - Air - Size.Y : below;
        Position = new Vector2(Math.Clamp(r.GetCenter().X - Size.X / 2, edge, game.Size.X - edge - Size.X), y).Round(); float corner = Math.Clamp(r.GetCenter().X - Position.X, 20, Size.X - 20); if (corner != nose || above != y < r.Position.Y) { (nose, above) = (corner, y < r.Position.Y); QueueRedraw(); }
    }
    public override void _Draw()
    {
        if (nose <= 0) return; float y = above ? Size.Y - 1 : 1, tip = above ? 9 : -9; DrawColoredPolygon([new(nose - 9, y), new(nose, y + tip), new(nose + 9, y)], Ui.Panel); DrawPolyline([new(nose - 9, y), new(nose, y + tip), new(nose + 9, y)], new(1, 1, 1, .42f), 1, true);
    }
    public override void _Input(InputEvent e)
    {
        // The button it hangs from closes it by itself.
        if (e is InputEventMouseButton { Pressed: true } m && !GetGlobalRect().HasPoint(m.Position) && at()?.GetGlobalRect().HasPoint(m.Position) != true) Close();
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true } k) return;
        // A key that is held down repeats itself, and the one that has opened the card must not close it again at once.
        if (k.Echo) { if (k.Keycode == Opener) GetViewport().SetInputAsHandled(); return; }
        // Escape and Enter only close the card. Every other key also does what it always does.
        Close(); if (k.Keycode is Key.Escape or Key.Enter or Key.KpEnter || k.Keycode == Opener) GetViewport().SetInputAsHandled();
    }
}

/// <summary>Small pieces that several of the panels around the map share.</summary>
public static class Hud
{
    public static bool Showing(this Popover? p) => GodotObject.IsInstanceValid(p) && p!.Visible;

    /// <summary>The worlds in their true order, from the Sun outward, as every chart shows them.</summary>
    public static readonly World[] Chart = [World.Mercury, World.Venus, World.Earth, World.Luna, World.Mars, World.Belt, World.Jupiter, World.Saturn];
    /// <summary>The number key that leads to a world: the first world on the chart has 1, and so on.</summary>
    public static int KeyOf(PlayerView v, World w) => Chart.Where(v.Worlds.Contains).ToList().IndexOf(w) + 1;
    /// <summary>The letter of a key in a small frame.</summary>
    public static Control Key(string key, Color? ink = null)
    {
        var c = ink ?? Ui.Dim; var p = new PanelContainer().Quiet().Mid(); var s = Ui.Box(new(c, .06f), 0, new(c, .45f)); s.ContentMarginLeft = s.ContentMarginRight = 5; p.AddThemeStyleboxOverride("panel", s);
        p.Add(Kit.Label(key, 14, c, Ui.CondSemi)).Quiet(); return p;
    }
    /// <summary>A number on a small plate, for the corner of a button.</summary>
    public static Control Count(string text, Color back)
    {
        var p = new PanelContainer().Quiet(); p.AddThemeStyleboxOverride("panel", Kit.Shared("count " + back.ToRgba32(), () => { var s = Ui.Box(back); s.ContentMarginLeft = s.ContentMarginRight = 4; return s; }));
        var l = p.Add(Kit.Label(text, 14, Ui.Onyx, Ui.CondBold)).Quiet(); l.HorizontalAlignment = HorizontalAlignment.Center; l.Min(8, 17); return p;
    }
    /// <summary>The ground of a line of words that stands free over the map: dark in the middle, gone at both ends, between two hairlines.</summary>
    public static void Band(CanvasItem on, Rect2 r, Color? line = null, float dark = .84f, float fade = 110)
    {
        fade = Math.Min(fade, r.Size.X / 2); void Strip(float y, float high, Color c)
        {
            var z = c with { A = 0 }; float a = r.Position.X, b = a + fade, d = r.End.X, e = d - fade; void Part(float from, float to, Color l, Color m) => on.DrawPolygon([new(from, y), new(to, y), new(to, y + high), new(from, y + high)], [l, m, m, l]);
            Part(a, b, z, c); if (e > b) Part(b, e, c, c); Part(e, d, c, z);
        }
        Strip(r.Position.Y, r.Size.Y, new(Ui.Glass, dark)); var ink = line ?? Ui.Line; Strip(r.Position.Y, 1, ink); Strip(r.End.Y - 1, 1, ink);
    }
    /// <summary>Black or cream, whichever can be read better on a plate of this color.</summary>
    public static Color On(Color plate) { float L(float x) => x <= .04045f ? x / 12.92f : MathF.Pow((x + .055f) / 1.055f, 2.4f); return .2126f * L(plate.R) + .7152f * L(plate.G) + .0722f * L(plate.B) > .18f ? Ui.Onyx : new("fff1da"); }
    /// <summary>The metal of a plate brightens and calms down again, for the few things nobody may miss.</summary>
    public static T Pulse<T>(this T c, StyleBoxFlat box, Color bright) where T : Control
    {
        var rest = box.BgColor; var t = c.CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine); t.TweenProperty(box, "bg_color", bright, .9f); t.TweenProperty(box, "bg_color", rest, .9f); t.TweenInterval(.5f); return c;
    }
    /// <summary>In a small window the whole interface shrinks with it. The smallest words of the frame then get a size larger, so that they can still be read.</summary>
    public static int Fine(int size) => Tight && size < 16 ? size + 2 : size;
    public static bool Tight { get; set; }
    /// <summary>A label of the frame.</summary>
    public static Label Label(string text, int size = 16, Color? color = null, Font? font = null, bool wrap = false) => Kit.Label(text, Fine(size), color, font, wrap);
    /// <summary>The bonus for ruling a whole world, as one sentence.</summary>
    public static string Whole(World w, double pace) => Lore.Paced(Lore.Of(w).BonusText, pace) is var t ? $"Hold all of it and {char.ToLower(t[0])}{t[1..]}" : "";
    /// <summary>One word for how a Color behaves, with its color.</summary>
    public static (string Word, Color Tone) State(Obedience o) => o switch { Obedience.Willing => ("Willing", Ui.Good), Obedience.Slowing => ("Slowing", Ui.Warn), Obedience.Striking => ("Striking", Ui.Bad), _ => ("Defiant", Ui.RebelRed.Lightened(.2f)) };
    public static readonly Color Rebel = Ui.RebelRed.Lightened(.25f);
    /// <summary>Loyalty, fear or standing in whole points, always rounded down. Every rule asks whether a number has been reached, so 34.8 must not read as 35.</summary>
    public static string Points(double x) => $"{Math.Floor(x + 1e-6):0}";
    public static string Signed(double x) { double r = Math.Abs(x) < 9.95 ? Math.Round(x, 1) : Math.Round(x); return r == 0 ? "0" : $"{(r > 0 ? "+" : "−")}{Math.Abs(r):0.#}"; }
    public static Color Shade(double x) => Math.Abs(x) < .05 ? Ui.Dim : x > 0 ? Ui.Good : Ui.Bad;

    /// <summary>A tooltip that adds up: a name, amounts with their reasons, what there will be next turn, and a few plain sentences.</summary>
    public static Control Ledger(string name, IEnumerable<(double By, string Why)> rows, string total, string text, string? problem = null)
    {
        var col = Kit.Col(5); col.CustomMinimumSize = new(300, 0); col.Add(Kit.Label(name, 14, Ui.Text, Ui.Head)); col.Add(Kit.Ticks(4));
        var grid = col.Add(new GridContainer { Columns = 2 }); grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 1);
        void Line(string left, Color c, string right, Color d) { var n = grid.Add(Kit.Label(left, 17, c, Ui.CondSemi)).Min(36); n.HorizontalAlignment = HorizontalAlignment.Right; grid.Add(Kit.Label(right, 15, d)); }
        // With one digit behind the point, so that whoever adds the lines up gets the same number as the last one.
        foreach (var (by, why) in rows.Where(r => Math.Abs(r.By) >= .05)) Line($"{(by > 0 ? "+" : "−")}{Math.Abs(by):0.#}", Shade(by), why, Ui.Dim);
        if (total != "") { grid.Add(Kit.Rule(Ui.Line)); grid.Add(Kit.Rule(Ui.Line)).Grow(); Line(total, Ui.Text, "next turn", Ui.Text); }
        foreach (var t in text.Split('\n').Where(t => t != "")) col.Add(Kit.Label(t, 15, Ui.Dim, wrap: true)).Min(300);
        if (problem != null) col.Add(Kit.Label(problem, 15, Ui.Bad, wrap: true)).Min(300);
        return col;
    }

    /// <summary>A copy of a House, with everything its income and its troops depend on, for asking "what if".</summary>
    public static House Copy(House h) => Outlook.Copy(h);
    /// <summary>The same House if one Color were at full strength.</summary>
    public static House Loyal(House h, Caste c) { var x = Copy(h); x.Mood(c).Loyalty = 100; return x; }
    /// <summary>What the House and its land will be like when the income is counted, see Outlook. Every row of every panel asks for the same plan, so the last answer is kept. Nobody may change it: whoever wants to play with it takes a Copy.</summary>
    public static (House Me, List<(int Id, int Mines, int Markets, int Troops)> Land) Ahead(PlayerView v, IEnumerable<Order> orders) { var o = Look(v, orders); return (o.Me, o.Land); }
    static Outlook Look(PlayerView v, IEnumerable<Order> orders) { if (known.V != v || !known.Orders.SequenceEqual(orders)) { List<Order> plan = [.. orders]; known = (v, plan, Outlook.Of(v, plan)); } return known.Then!; }
    /// <summary>The highest loyalty that a Color can have when the income is counted.</summary>
    public static double Most(PlayerView v, IEnumerable<Order> orders, Caste c) => Look(v, orders).Most[(int)c];
    static (PlayerView? V, List<Order> Orders, Outlook? Then) known = (null, [], null);
    /// <summary>The match has moved on, or something in it is different now.</summary>
    public static void Forget() => known = (null, [], null);
    static DockRule Docks(PlayerView v, House h) => ReferenceEquals(known.Then?.Me, h) ? known.Then!.Docks : v.DockRule;
    /// <summary>What everybody hears about the hidden city, or nothing.</summary>
    public static string Rumor(PlayerView v) => !v.BaseStands || v.Rumor == 0 ? "" : $" Rumors tell of {v.Rumor switch { 1 => "a village of refugees", Balance.Town => "a whole town of refugees", Balance.Great => "a city of refugees", _ => "a great city of refugees" }} under Mars.{(v.Rumor >= Balance.Great ? " Near the end of the match it will come up into the light, if nobody finds it first." : "")}";
    /// <summary>Whose fleets lie over a world, in one or two sentences, or null.</summary>
    public static string? Orbit(PlayerView v, World w)
    {
        if (!v.Worlds.Skip(1).Any()) return null; var said = new List<string>(); if (w == World.Luna && v.HomeFleet) said.Add("The Sovereign's home fleet lies here.");
        var names = v.Rivals.Where(r => r.Alive && r.Orbit == w).Select(r => "House " + Lore.Of(r.Id).Name).ToList(); if (v.Me.Alive && v.Me.Orbit == w) said.Add("Your fleet lies here.");
        if (names.Count > 0) said.Add($"{(names.Count == 1 ? "The fleet" : "The fleets")} of {(names.Count == 1 ? names[0] : string.Join(", ", names.SkipLast(1)) + " and " + names[^1])} {(names.Count == 1 ? "lies" : "lie")} here.");
        return said.Count == 0 ? null : string.Join(" ", said);
    }
    /// <summary>The mood in which a Color will begin the next turn, if nothing unforeseen happens. From is its loyalty before that, when it is not the one of the House: see Most.</summary>
    public static Mood Next(PlayerView v, House then, Caste c, double? from = null) => Outlook.Next(v, then, Docks(v, then), c, from);
    /// <summary>The House that Ahead returns, in the very moment when the income is counted. The best case is the one with the highest loyalty, see Most.</summary>
    public static House Paying(PlayerView v, House then, bool best = false) => Outlook.Paying(v, then, Docks(v, then), best && ReferenceEquals(known.Then?.Me, then) ? known.Then!.Most : null);
    /// <summary>What the end of this turn brings with the orders given so far.</summary>
    public static (double Credits, double Helium, double Influence, double Standing) Coming(PlayerView v, IReadOnlyList<Order> orders) => Look(v, orders).Coming(v, orders);
    /// <summary>The whole House at the end of this turn on one sheet: what is there now, what the turn adds or takes, and what will be there.</summary>
    public static Control Forecast(GameScreen g)
    {
        var v = g.V; var left = Checker.Left(v, g.Orders); var by = Coming(v, g.Orders); var (then, _) = Ahead(v, g.Orders); var col = Kit.Col(5); col.CustomMinimumSize = new(372, 0); col.Add(Kit.Label("When this turn ends", 14, Ui.Text, Ui.Head)); col.Add(Kit.Ticks(4));
        GridContainer Table(params string[] heads) { var t = col.Add(new GridContainer { Columns = heads.Length }); t.AddThemeConstantOverride("h_separation", 12); t.AddThemeConstantOverride("v_separation", 1); foreach (var h in heads) { var l = t.Add(Kit.Label(h, 14, Ui.Dim, Ui.Cond)); if (h == heads[0]) l.Min(104); else l.HorizontalAlignment = HorizontalAlignment.Right; } return t; }
        void Cell(GridContainer t, string text, Color ink, int wide, int size = 17) => t.Add(Kit.Label(text, size, ink, Ui.CondSemi)).Min(wide).HorizontalAlignment = HorizontalAlignment.Right;
        void Name(GridContainer t, string icon, string name) { var r = t.Add(Kit.Row(8)); r.Add(Kit.Icon(icon, 17, Ui.Text)); r.Add(Kit.Label(name, 15, Ui.Text)); }
        // What the orders cost has gone already, as in the bar at the top.
        var goods = Table("", "Now", "Change", "Then"); foreach (var (icon, name, now, change) in new[] { ("credits", "Credits", left.Credits, by.Credits), ("helium", "Helium-3", left.Helium, by.Helium), ("influence", "Influence", left.Influence, by.Influence), ("standing", "Standing", v.Me.Standing, by.Standing) })
        { double end = icon == "standing" ? Math.Clamp(now + change, 0, 100) : now + change; Name(goods, icon, name); Cell(goods, Points(now), Ui.Dim, 62); Cell(goods, Signed(change), Shade(change), 70); Cell(goods, Points(Math.Max(0, end)), end < 0 ? Ui.Bad : Ui.Text, 62); }
        col.Add(Kit.Rule(Ui.Line)); var moods = Table("", "Loyalty", "Fear", "They will be");
        foreach (var c in Enum.GetValues<Caste>())
        {
            var now = v.Me.Mood(c); var next = Next(v, then, c); var high = Next(v, then, c, Most(v, g.Orders, c)); var (word, tone) = State(next.Obedience); Name(moods, c.ToString().ToLower(), c.ToString());
            void Way(double a, double b, bool good = true) { var r = moods.Add(Kit.Row(4)).Min(70); r.Alignment = BoxContainer.AlignmentMode.End; r.Add(Kit.Label(Points(a), 17, Ui.Dim, Ui.CondSemi)); r.Add(Kit.Label("to", 14, Ui.Dim, Ui.Cond)).Mid(); r.Add(Kit.Label(Points(b), 17, !good || Math.Abs(b - a) < .05 ? Ui.Text : Shade(b - a), Ui.CondSemi)); }
            Way(now.Loyalty, next.Loyalty); Way(now.Fear, next.Fear, false); Cell(moods, next.Obedience == high.Obedience ? word : $"{word} or {State(high.Obedience).Word.ToLower()}", next.Obedience == Obedience.Willing ? Ui.Dim : tone, 88, 15);
        }
        col.Add(Kit.Rule(Ui.Line)); if (left.Credits + by.Credits < 0) col.Add(Kit.Label($"You cannot pay everyone. Legions will go home, and the Grays will lose {Balance.UnpaidHurt} loyalty.", 15, Ui.Bad, wrap: true)).Min(372);
        if (g.Get<SidePanel>().Threat() is { } risk && risk.Foe != v.Seat) col.Add(Kit.Label($"{GameScreen.Upper(Lore.InText(risk.Id))} could fall to {(risk.Many ? "your enemies" : g.HouseName(risk.Foe))}{(risk.Sky ? " in an Iron Rain" : "")}: {risk.Odds * 100:0}% if they come with everything.", 15, Ui.Warn, wrap: true)).Min(372);
        col.Add(Kit.Label("This counts your orders so far. Battles, answers to later questions, and what your rivals do can still change it.", 14, Ui.Dim, wrap: true)).Min(372); return col;
    }
    /// <summary>What moves the mood of a Color at the end of every turn.</summary>
    public static IEnumerable<(bool Fear, double By, string Why)> Drift(PlayerView v, House h, Caste c, double? from = null) => Outlook.Drift(v, h, Docks(v, h), c, from);
}

/// <summary>Steps as short upright bars. Those that count are bright, the others are dim.</summary>
public partial class Bars : Control
{
    readonly int all, done; readonly Color full, rest; readonly float wide, gap;
    public Bars() { }
    public Bars(int all, int done, Color full, Color rest, float wide = 5, float gap = 4, float high = 15) { (this.all, this.done, this.full, this.rest, this.wide, this.gap) = (all, done, full, rest, wide, gap); CustomMinimumSize = new(all * (wide + gap) - gap, high); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw() { for (int i = 0; i < all; i++) { DrawRect(new Rect2(i * (wide + gap), 0, wide, Size.Y), i < done ? full : rest); } }
}
/// <summary>An empty ring: a condition that is not met yet.</summary>
public partial class Unmet : Control
{
    public Unmet() { CustomMinimumSize = new(15, 15); SizeFlagsVertical = SizeFlags.ShrinkCenter; MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw() => DrawArc(Size / 2, 5.2f, 0, Mathf.Tau, 24, Ui.Dim, 1.4f, true);
}
