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
        if (game.Busy || at() is not { } from) { Close(); return; }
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
    public static House Copy(House h) => new()
    {
        Seat = h.Seat, Id = h.Id, Realm = h.Realm, Standing = h.Standing, Quota = h.Quota, Claiming = h.Claiming, Moods = [.. h.Moods.Select(m => m.Copy())], Circle = [.. h.Circle.Select(p => p.Copy())], Lancer = h.Lancer?.Copy(), Reforms = [.. h.Reforms], Worlds = h.Worlds, Idle = h.Idle,
        Orbit = h.Orbit, Prizes = h.Prizes, DocksShut = h.DocksShut, Rest = h.Rest, PaysToll = h.PaysToll, TollFrom = h.TollFrom, SellsAlone = h.SellsAlone, LongMatch = h.LongMatch, Relations = [.. h.Relations], Obsidians = h.Obsidians, Freed = h.Freed, Bombed = h.Bombed, Cruel = new(h.Cruel), Screens = h.Screens, ScreensUntil = h.ScreensUntil,
    };
    /// <summary>The same House if one Color were at full strength.</summary>
    public static House Loyal(House h, Caste c) { var x = Copy(h); x.Mood(c).Loyalty = 100; return x; }
    /// <summary>
    /// What the House and its land will be like when the income is counted, if every planned order with a certain result is carried out.
    /// The credits and influence of this House are only what answers bring in.
    /// </summary>
    public static (House Me, List<(int Id, int Mines, int Markets, int Troops)> Land) Ahead(PlayerView v, IEnumerable<Order> orders)
    {
        // Every row of every panel asks for the same plan, so the last answer is kept. Nobody may change it: whoever wants to play with it takes a Copy.
        if (known.V == v && known.Orders.SequenceEqual(orders)) return known.Then; List<Order> plan = [.. orders]; var then = Foresee(v, plan, out var most); known = (v, plan, then, most); return then;
    }
    /// <summary>
    /// The highest loyalty that a Color can have when the income is counted. The orders of a turn are carried out in random order, and loyalty ends at 0 and at 100, so near those ends it matters which one comes first:
    /// what is given to people who are content already is lost, and what they are hurt by afterwards is not. A crackdown in a province without informants hurts more or less, too. The House that Ahead returns has the lowest value. Nearly always both are the same.
    /// </summary>
    public static double Most(PlayerView v, IEnumerable<Order> orders, Caste c) { Ahead(v, orders); return known.Most[(int)c]; }
    static (PlayerView? V, List<Order> Orders, (House, List<(int, int, int, int)>) Then, double[] Most) known = (null, [], (null!, []), []);
    /// <summary>The match has moved on, or something in it is different now.</summary>
    public static void Forget() => known = (null, [], (null!, []), []);
    static (House Me, List<(int Id, int Mines, int Markets, int Troops)> Land) Foresee(PlayerView v, List<Order> orders, out double[] most)
    {
        var h = Copy(v.Me); var land = v.Mine.ToDictionary(r => r.Id, r => (r.Id, r.Mines, r.Markets, Troops: r.Troops ?? 0));
        // Answers come first, then the declarations of war, then everything else in random order, and the war band when the battles are over. For the random part, gains and losses are added up apart.
        double spare = 0; static int Part(Order o) => o.Kind switch { OrderKind.Answer => 0, OrderKind.DeclareWar => 1, OrderKind.Recruit => 3, _ => 2 }; foreach (var o in orders.Where(o => Part(o) < 2).OrderBy(Part)) Do(o);
        var start = h.Moods.Select(m => m.Loyalty).ToArray(); var up = new double[start.Length]; var down = new double[start.Length];
        foreach (var o in orders.Where(o => Part(o) == 2)) { foreach (var m in h.Moods) m.Loyalty = 50; Do(o); for (int i = 0; i < up.Length; i++) { double by = h.Moods[i].Loyalty - 50; if (by > 0) up[i] += by; else down[i] -= by; } }
        var top = new double[start.Length]; for (int i = 0; i < top.Length; i++) { h.Moods[i].Loyalty = Math.Max(0, Math.Min(100, start[i] + up[i]) - down[i]); top[i] = Math.Min(100, Math.Max(0, start[i] - down[i] + (i == (int)Caste.Red ? spare : 0)) + up[i]) - h.Moods[i].Loyalty; }
        foreach (var o in orders.Where(o => Part(o) == 3)) Do(o); most = [.. h.Moods.Select((m, i) => Math.Min(100, m.Loyalty + top[i]))]; return (h, [.. land.Values]);
        void Do(Order o) { switch (o.Kind)
        {
            case OrderKind.Favor: { var m = h.Mood(o.Color); m.AddLoyalty(Balance.FavorGain(m)); m.Spoiled += Balance.Spoiling; h.Mood(Balance.Resents(o.Color)).AddLoyalty(-Balance.Resentment); break; }
            case OrderKind.Intimidate: h.Mood(o.Color).AddFear(Balance.ThreatFear); h.Mood(o.Color).AddLoyalty(-Balance.ThreatHurt); break;
            case OrderKind.Appoint when h.Lancer?.Id == o.Person: { var (up, down) = (h.Lancer!, h.Holder(o.Office)); if (down != null) h.Circle.Remove(down); up.Office = o.Office; h.Circle.Add(up); h.Lancer = down; break; }
            case OrderKind.Appoint when h.Circle.Find(p => p.Id == o.Person) is { } p: if (h.Circle.Find(x => x.Office == o.Office) is { } old) old.Office = p.Office; p.Office = o.Office; break;
            case OrderKind.SetQuota: h.Quota = o.Quota; break;
            case OrderKind.SendHome when o.Choice == Balance.GuestDead: h.Standing = Math.Max(0, h.Standing - Balance.Shame(h.Id, Balance.MurderShame)); h.Mood(Caste.Gold).AddLoyalty(-Balance.MurderGold); h.Mood(Caste.Gold).AddFear(Balance.MurderFear); foreach (var x in v.Guests.Where(g => g.Who.Id == o.Person)) h.Relations[x.From.Seat] = Relation.War; break;
            case OrderKind.SendHome: if (v.Guests.Any(g => g.Who.Id == o.Person && g.From.Relation != Relation.Truce)) { h.Standing = Math.Min(100, h.Standing + Balance.GuestFame); h.Mood(Caste.Gold).AddLoyalty(Balance.GuestGold); } break;
            case OrderKind.Truth when v.IsMine(o.Region): h.Mood(Caste.Gold).AddLoyalty(-Balance.TruthOwnGold); h.Mood(Caste.Red).AddLoyalty(Balance.TruthRed); break;
            case OrderKind.DeclareWar when o.Choice == Balance.BreakTruce: { bool guest = v.Rival(o.House) is { } r && Checker.Pledged(v, r); h.Relations[o.House] = Relation.War; h.Standing = Math.Max(0, h.Standing - Balance.Shame(h.Id, Balance.BreakShame(h.Id, guest))); h.Mood(Caste.Gold).AddLoyalty(-Balance.BreakGold(guest)); break; }
            case OrderKind.DeclareWar: h.Relations[o.House] = Relation.War; if (!v.Me.Entitled(o.House)) { h.Standing = Math.Max(0, h.Standing - Balance.Shame(h.Id, Balance.WarShame)); h.Mood(Caste.Gold).AddLoyalty(-Balance.WarGold); } break;
            case OrderKind.Relief: h.Idle &= ~(1UL << o.Region); h.Mood(Caste.Red).AddLoyalty(Balance.ReliefLoyalty); break;
            case OrderKind.Crackdown: h.Idle &= ~(1UL << o.Region); h.Mood(Caste.Red).AddFear(Balance.CrackdownFear); h.Mood(Caste.Red).AddLoyalty(-(v.Regions[o.Region].Rising >= Balance.CrackdownFrom ? Balance.CrackdownHurt : Balance.BackfireHurt)); if (v.Regions[o.Region].Rising == null) spare += Balance.BackfireHurt - Balance.CrackdownHurt; break; // without informants nobody knows which of the two
            case OrderKind.Answer when v.Me.Decisions.Find(d => d.Id == o.Decision) is { } d: Answered(h, d, o.Choice); break;
            case OrderKind.Triumph: h.Mood(Caste.Red).AddLoyalty(o.Choice == Balance.WithChains ? -Balance.ChainsRed : Balance.BreadRed); break; // the rest is not certain
            case OrderKind.Docks when o.Choice == (int)DockRule.Closed: h.Mood(Caste.Silver).AddLoyalty(-Balance.ClosedSilver); break; // what the new rule costs every turn stands in Drift
            case OrderKind.Screens when o.Key == Balance.Bend: h.Mood(Caste.Copper).AddLoyalty(-Balance.BendCopper); break;
            case OrderKind.Screens: h.Screens = o.Key; if (o.Key == Balance.Black) foreach (var m in h.Moods) m.AddLoyalty(-Balance.BlackHurt); else h.Mood(Caste.Gold).AddLoyalty(-Balance.BoughtGold); break;
            case OrderKind.Reform: h.Reforms.Add(o.Key); foreach (var (c, l) in Lore.Reform(o.Key).Effects) h.Mood(c).AddLoyalty(l); break;
            case OrderKind.Cruelty: h.Cruel[o.Region] = o.Key; if (Balance.CrueltyOf(o.Key)?.Relief > 0) h.Idle &= ~(1UL << o.Region); break;
            case OrderKind.Recruit when o.Key == "obsidians": h.Mood(Caste.Red).AddFear(Balance.BandFear); h.Mood(Caste.Gray).AddLoyalty(-Balance.BandGray); break; // the band itself fights from the next turn on
            case OrderKind.Recruit when o.Key == "": { var r = land[o.Region]; land[o.Region] = r with { Troops = r.Troops + o.Amount }; break; }
            case OrderKind.Build: { var r = land[o.Region]; land[o.Region] = o.Works switch { Works.Mines => r with { Mines = r.Mines + 1 }, Works.Markets => r with { Markets = r.Markets + 1 }, _ => r }; break; }
        } }
    }
    static void Answered(House h, Decision d, int choice)
    {
        if (Events.IsDuel(d.Key) && choice > 0) h.Standing = Math.Max(0, h.Standing - Odds.Refusal(h.Id));
        if (d.Key is "truce" or "guest" && choice == 0) h.Relations[d.FromHouse] = Relation.Truce;
        foreach (var e in DecideDialog.Effects(Events.Of(d.Key).Options[choice], h))
            if (e.Who is { } c) { if (e.Name.EndsWith("fear")) h.Mood(c).AddFear(e.By); else h.Mood(c).AddLoyalty(e.By); }
            else if (e.Name == "Credits") h.Credits += e.By; else if (e.Name == "Helium-3") h.Helium += e.By; else if (e.Name == "Influence") h.Influence += e.By; else if (e.Name == "Standing") h.Standing = Math.Clamp(h.Standing + e.By, 0, 100);
    }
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
    public static Mood Next(PlayerView v, House then, Caste c, double? from = null)
    {
        var m = then.Mood(c).Copy(); if (from is { } x) m.Loyalty = x; foreach (var (fear, by, _) in Drift(v, then, c, from).ToList()) if (fear) m.AddFear(by); else m.AddLoyalty(by); return m;
    }
    static readonly House Plain = new();
    /// <summary>What the screens and the docks cost every turn. The rules take it before they count the income, and everything else in Drift after it.</summary>
    static IEnumerable<(double By, string Why)> Mornings(PlayerView v, House h, Caste c)
    {
        if (h.Screens == Balance.Black) yield return (Balance.CrownMood(h, DockRule.Open, false, c, v.Pace), "Black screens");
        var docks = ReferenceEquals(known.Then.Item1, h) && known.Orders.Find(o => o.Kind == OrderKind.Docks) is { } o ? (DockRule)o.Choice : v.DockRule;   // a new rule already counts at the end of this turn
        if (c == Caste.Silver && v.IsMine(Lore.Phobos) && docks != DockRule.Open) yield return (Balance.CrownMood(Plain, docks, true, c, v.Pace), docks == DockRule.Toll ? "The toll at Phobos" : "The closed docks of Phobos");
    }
    /// <summary>The House that Ahead returns, in the very moment when the income is counted: a Color on the edge of slowing down may have crossed it by then. The best case is the one with the highest loyalty, see Most.</summary>
    public static House Paying(PlayerView v, House then, bool best = false)
    {
        var h = Copy(then); best &= ReferenceEquals(known.Then.Item1, then);
        foreach (var c in Enum.GetValues<Caste>()) { var m = h.Mood(c); if (best) m.Loyalty = known.Most[(int)c]; foreach (var (by, _) in Mornings(v, then, c)) m.AddLoyalty(by); } return h;
    }
    /// <summary>What the end of this turn brings with the orders given so far: income, trade, answers and the drift of your name. Battles, news and whatever the rivals do come on top of it.</summary>
    public static (double Credits, double Helium, double Influence, double Standing) Coming(PlayerView v, IReadOnlyList<Order> orders)
    {
        var (then, land) = Ahead(v, orders); var next = Balance.IncomeOf(Paying(v, then), land, v.Pace); double Traded(OrderKind k, double each) => orders.Where(o => o.Kind == k).Sum(o => o.Amount * each);
        return (next.Credits - next.Upkeep + Traded(OrderKind.Sell, Balance.SellPrice(v.Me)) + then.Credits, next.Helium + Traded(OrderKind.Buy, 1) + then.Helium, next.Influence + then.Influence, then.Standing - v.Me.Standing + Balance.StandingDrift(then, v.IsMine(v.Throne), v.Pace));
    }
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
        if (g.Get<SidePanel>().Threat() is { } risk && risk.Foe != v.Seat) col.Add(Kit.Label($"{GameScreen.Upper(Lore.InText(risk.Id))} could fall to {g.HouseName(risk.Foe)}{(risk.Sky ? " in an Iron Rain" : "")}: {risk.Odds * 100:0}% if they come with everything.", 15, Ui.Warn, wrap: true)).Min(372);
        col.Add(Kit.Label("This counts your orders so far. Battles, answers to later questions, and what your rivals do can still change it.", 14, Ui.Dim, wrap: true)).Min(372); return col;
    }
    /// <summary>What moves the mood of a Color at the end of every turn.</summary>
    public static IEnumerable<(bool Fear, double By, string Why)> Drift(PlayerView v, House h, Caste c, double? from = null)
    {
        // In the order in which the rules count them, because at 0 and at 100 that makes a difference.
        var m = h.Mood(c).Copy(); if (from is { } x) m.Loyalty = x; foreach (var (by, why) in Mornings(v, h, c)) { m.AddLoyalty(by); yield return (false, by, why); }
        double old = Balance.LoyaltyDrift(h, m, v.Pace); if (old != 0) yield return (false, old, old < 0 ? "Old favors are forgotten" : "Old anger cools");
        if (c == Caste.Red) yield return (false, Balance.QuotaMood(h.Quota, v.Pace), $"{h.Quota} mine quota");
        if (Balance.TiresOfWar(c) && h.Relations.Contains(Relation.War)) yield return (false, -Balance.WarWeariness(v.Pace), "War wears them down");
        if (m.Fear > 0) yield return (true, -Math.Min(m.Fear, Balance.FearFade(v.Pace)), "Fear fades");
    }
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
