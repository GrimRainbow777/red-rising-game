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
    /// <param name="back">What fills the tile at rest. Lit adds the frame of the chosen item.</param>
    public Tile(Action press, string tip = "", int x = 8, int y = 6, Color? back = null, bool lit = false, int radius = 6)
    {
        // Enter always ends the turn, so nothing on the panels may keep the keyboard after a click.
        TooltipText = tip; FocusMode = FocusModeEnum.None; Pressed += press; var rest = back ?? Colors.Transparent;
        void Paint(string state, Color c) => AddThemeStyleboxOverride(state, Ui.Box(c, 0, lit ? Ui.Accent : null, 1, radius));
        Paint("normal", lit ? new(Ui.Accent, .16f) : rest); Paint("hover", lit ? new(Ui.Accent, .24f) : rest.Blend(new(1, 1, 1, .07f))); Paint("pressed", lit ? new(Ui.Accent, .3f) : rest.Blend(new(1, 1, 1, .12f)));
        Body = this.Add(Kit.Pad(x, y, x, y)).Fill(); Body.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Disabled; Body.MinimumSizeChanged += () => CustomMinimumSize = Body.GetCombinedMinimumSize();
    }
    public override GodotObject _MakeCustomTooltip(string text) => Ledger?.Invoke() ?? base._MakeCustomTooltip(text);
}

/// <summary>A card that hangs from something on a panel, above every other panel. A click elsewhere or any key closes it.</summary>
public partial class Popover : PanelContainer
{
    readonly GameScreen game = null!; readonly Func<Control?> at = null!; readonly Action<VBoxContainer> fill = null!; readonly VBoxContainer col = null!; const int Air = 8;
    public Popover() { }
    Popover(GameScreen g, int width, Func<Control?> at, Action<VBoxContainer> fill)
    {
        (game, this.at, this.fill) = (g, at, fill); var glass = Kit.Glass(16); glass.BgColor = new(glass.BgColor, .98f); glass.BorderColor = Ui.Line; AddThemeStyleboxOverride("panel", glass); col = this.Add(Kit.Col(12)); col.CustomMinimumSize = new(width - 32, 0);
    }
    /// <summary>Opens the card, or closes it when it is already open. At finds the control it hangs from, which panels may rebuild at any time.</summary>
    public static Popover? Toggle(Popover? was, GameScreen g, int width, Func<Control?> at, Action<VBoxContainer> fill)
    {
        if (was.Showing()) { was!.Close(); return null; }
        var p = new Popover(g, width, at, fill); g.Add(p); p.Appear(); p.Rebuild(); return p;
    }
    public void Rebuild() { if (game.Busy) { Close(); return; } col.Clear(); fill(col); }
    public void Close() { Visible = false; QueueFree(); }

    public override void _Process(double delta)
    {
        if (at() is not { } from) { Close(); return; }
        var r = from.GetGlobalRect(); Size = GetCombinedMinimumSize(); float edge = GameScreen.Edge, below = r.End.Y + Air, y = below + Size.Y > game.Size.Y - edge && r.Position.Y - Air - Size.Y > edge ? r.Position.Y - Air - Size.Y : below;
        Position = new Vector2(Math.Clamp(r.GetCenter().X - Size.X / 2, edge, game.Size.X - edge - Size.X), y).Round();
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
        Close(); if (k.Keycode is Key.Escape or Key.Enter or Key.KpEnter) GetViewport().SetInputAsHandled();
    }
}

/// <summary>Small pieces that several of the panels around the map share.</summary>
public static class Hud
{
    public static bool Showing(this Popover? p) => GodotObject.IsInstanceValid(p) && p!.Visible;

    /// <summary>The letter of a key in a small frame.</summary>
    public static Control Key(string key, Color? ink = null)
    {
        var c = ink ?? Ui.Dim; var p = new PanelContainer().Quiet().Mid(); var s = Ui.Box(new(c, .08f), 0, new(c, .45f), 1, 4); s.ContentMarginLeft = s.ContentMarginRight = 5; p.AddThemeStyleboxOverride("panel", s);
        p.Add(Kit.Label(key, 14, c, Ui.CondSemi)).Quiet(); return p;
    }
    /// <summary>A number in a filled circle, for the corner of a button.</summary>
    public static Control Count(string text, Color back)
    {
        var p = new PanelContainer().Quiet(); var s = Ui.Box(back, 0, new Color("0a101c"), 2, 10); s.ContentMarginLeft = s.ContentMarginRight = 6; p.AddThemeStyleboxOverride("panel", s);
        var l = p.Add(Kit.Label(text, 14, new Color("0a0f1a"), Ui.CondBold)).Quiet(); l.HorizontalAlignment = HorizontalAlignment.Center; l.Min(8, 18); return p;
    }
    /// <summary>A soft glow that comes and goes, for the few things nobody may miss.</summary>
    public static T Pulse<T>(this T c, StyleBoxFlat box, Color glow) where T : Control
    {
        box.ShadowColor = new(glow, .15f); box.ShadowSize = 18;
        var t = c.CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine); t.TweenProperty(box, "shadow_color:a", .75f, .8f); t.TweenProperty(box, "shadow_color:a", .15f, .8f); return c;
    }
    /// <summary>The name of a province inside a sentence: "the Citadel" and not "The Citadel".</summary>
    public static string Place(int region) => Lore.InText(region);
    /// <summary>The bonus for ruling a whole world, as one sentence.</summary>
    public static string Whole(World w) => Lore.Of(w).BonusText is var t ? $"Hold all of it and {char.ToLower(t[0])}{t[1..]}" : "";
    /// <summary>One word for how a Color behaves, with its color.</summary>
    public static (string Word, Color Tone) State(Obedience o) => o switch { Obedience.Willing => ("Willing", Ui.Good), Obedience.Slowing => ("Slowing", Ui.Warn), Obedience.Striking => ("Striking", Ui.Bad), _ => ("Defiant", Ui.RebelRed.Lightened(.2f)) };
    public static readonly Color Rebel = Ui.RebelRed.Lightened(.25f);
    public static string Signed(double x) { double r = Math.Abs(x) < 9.95 ? Math.Round(x, 1) : Math.Round(x); return r == 0 ? "0" : $"{(r > 0 ? "+" : "−")}{Math.Abs(r):0.#}"; }
    public static Color Shade(double x) => Math.Abs(x) < .05 ? Ui.Dim : x > 0 ? Ui.Good : Ui.Bad;

    /// <summary>A tooltip that adds up: a name, amounts with their reasons, what there will be next turn, and a few plain sentences.</summary>
    public static Control Ledger(string name, IEnumerable<(double By, string Why)> rows, string total, string text, string? problem = null)
    {
        var col = Kit.Col(4); col.CustomMinimumSize = new(300, 0); col.Add(Kit.Label(name, 16, Ui.Text, Ui.Semi));
        var grid = col.Add(new GridContainer { Columns = 2 }); grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 1);
        void Line(string left, Color c, string right, Color d) { var n = grid.Add(Kit.Label(left, 17, c, Ui.CondSemi)).Min(36); n.HorizontalAlignment = HorizontalAlignment.Right; grid.Add(Kit.Label(right, 15, d)); }
        foreach (var (by, why) in rows.Where(r => Math.Abs(r.By) >= .05)) Line(Signed(by), Shade(by), why, Ui.Dim);
        if (total != "") { grid.Add(Kit.Rule(Ui.Line)); grid.Add(Kit.Rule(Ui.Line)).Grow(); Line(total, Ui.Text, "next turn", Ui.Text); }
        foreach (var t in text.Split('\n').Where(t => t != "")) col.Add(Kit.Label(t, 15, Ui.Dim, wrap: true)).Min(300);
        if (problem != null) col.Add(Kit.Label(problem, 15, Ui.Bad, wrap: true)).Min(300);
        return col;
    }

    /// <summary>A copy of a House, with everything its income and its troops depend on, for asking "what if".</summary>
    public static House Copy(House h) => new() { Seat = h.Seat, Id = h.Id, Standing = h.Standing, Quota = h.Quota, Claiming = h.Claiming, Moods = [.. h.Moods.Select(m => m.Copy())], Circle = h.Circle, Reforms = [.. h.Reforms], Worlds = h.Worlds, Relations = [.. h.Relations] };
    /// <summary>The same House if one Color were at full strength.</summary>
    public static House Loyal(House h, Caste c) { var x = Copy(h); x.Mood(c).Loyalty = 100; return x; }
    /// <summary>
    /// What the House and its land will be like when the income is counted, if every planned order with a certain result is carried out.
    /// The credits and influence of this House are only what answers bring in.
    /// </summary>
    public static (House Me, List<(int Id, int Mines, int Markets, int Troops)> Land) Ahead(PlayerView v, IEnumerable<Order> orders)
    {
        var h = Copy(v.Me); var land = v.Mine.ToDictionary(r => r.Id, r => (r.Id, r.Mines, r.Markets, Troops: r.Troops ?? 0));
        foreach (var o in orders) switch (o.Kind)
        {
            case OrderKind.Favor: { var m = h.Mood(o.Color); m.AddLoyalty(Balance.FavorGain(m)); m.Spoiled += .5; h.Mood(Balance.Resents(o.Color)).AddLoyalty(-Resentment); break; }
            case OrderKind.Intimidate: h.Mood(o.Color).AddFear(Threat); h.Mood(o.Color).AddLoyalty(-Hurt); break;
            case OrderKind.SetQuota: h.Quota = o.Quota; break;
            case OrderKind.DeclareWar: h.Relations[o.House] = Relation.War; if (!v.Me.Cause[o.House]) { h.Standing = Math.Max(0, h.Standing - Odds.Shame(h.Id, 8)); h.Mood(Caste.Gold).AddLoyalty(-4); } break;
            case OrderKind.Relief: h.Mood(Caste.Red).AddLoyalty(4); break;
            case OrderKind.Crackdown: h.Mood(Caste.Red).AddFear(8); h.Mood(Caste.Red).AddLoyalty(v.Regions[o.Region].Rising < 20 ? -7 : -3); break;
            case OrderKind.Answer when v.Me.Decisions.Find(d => d.Id == o.Decision) is { } d: Answered(h, d, o.Choice); break;
            case OrderKind.Reform: h.Reforms.Add(o.Key); foreach (var (c, l) in Lore.Reform(o.Key).Effects) h.Mood(c).AddLoyalty(l); break;
            case OrderKind.Recruit: { var r = land[o.Region]; land[o.Region] = r with { Troops = r.Troops + o.Amount }; break; }
            case OrderKind.Build: { var r = land[o.Region]; land[o.Region] = o.Works switch { Works.Mines => r with { Mines = r.Mines + 1 }, Works.Markets => r with { Markets = r.Markets + 1 }, _ => r }; break; }
        }
        return (h, [.. land.Values]);
    }
    static void Answered(House h, Decision d, int choice)
    {
        if (d.Key == "duel" && choice > 0) h.Standing = Math.Max(0, h.Standing - Odds.Refusal(h.Id));
        if (d.Key == "truce" && choice == 0) h.Relations[d.FromHouse] = Relation.Truce;
        foreach (var e in DecideDialog.Effects(Events.Of(d.Key).Options[choice], h))
            if (e.Who is { } c) { if (e.Name.EndsWith("fear")) h.Mood(c).AddFear(e.By); else h.Mood(c).AddLoyalty(e.By); }
            else if (e.Name == "Credits") h.Credits += e.By; else if (e.Name == "Influence") h.Influence += e.By; else if (e.Name == "Standing") h.Standing = Math.Clamp(h.Standing + e.By, 0, 100);
    }
    /// <summary>What a favor costs with the Color that resents it, and what a threat does. The engine uses the same numbers.</summary>
    public const double Resentment = 3, Threat = 24, Hurt = 6;

    /// <summary>Red loyalty won or lost each turn by a mine quota, before the pace of the match. The engine uses the same numbers.</summary>
    public static double Mining(Quota q) => q switch { Quota.Merciful => 1.2, Quota.Brutal => -1.8, _ => -.4 };
    /// <summary>The mood in which a Color will begin the next turn, if nothing unforeseen happens.</summary>
    public static Mood Next(PlayerView v, House then, Caste c)
    {
        var m = then.Mood(c).Copy(); foreach (var (fear, by, _) in Drift(v, then, c).ToList()) if (fear) m.AddFear(by); else m.AddLoyalty(by); return m;
    }
    /// <summary>What moves the mood of a Color at the end of every turn, as the engine does it.</summary>
    public static IEnumerable<(bool Fear, double By, string Why)> Drift(PlayerView v, House h, Caste c)
    {
        var m = h.Mood(c);
        if (m.Loyalty > 45) yield return (false, -.6 * v.Pace, "Old favors are forgotten"); else if (m.Loyalty < 25) yield return (false, .4 * v.Pace, "Old anger cools");
        if (c == Caste.Red) yield return (false, Mining(h.Quota) * v.Pace, $"{h.Quota} mine quota");
        if (c is not (Caste.Gold or Caste.Copper) && h.Relations.Contains(Relation.War)) yield return (false, -.45 * v.Pace, "War wears them down");
        if (m.Fear > 0) yield return (true, -Math.Min(m.Fear, 1.5 * v.Pace * (h.Worlds.Contains(World.Saturn) ? .5 : 1)), "Fear fades");
    }
}
