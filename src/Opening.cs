using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>A card on which Festus says something beside the map without stopping anything. It keeps clear of the panels, and the marks on the map keep clear of it.</summary>
public abstract partial class NoteCard : Control
{
    protected const int Wide = GameScreen.OrdersWidth, Face = 78, Room = Wide - 24 - 14 - Face;
    protected GameScreen g = null!; protected readonly PanelContainer card = new();
    /// <summary>Where the card lies just now. The markers of a city stand clear of it.</summary>
    public Rect2 Lies => card.Visible ? card.GetGlobalRect() : default;
    public override void _Ready() { this.Fill(); this.Add(card).Visible = false; var s = Kit.Slab(12); s.ShadowSize = 18; card.AddThemeStyleboxOverride("panel", s); }
    public override void _ExitTree() { if (IsInstanceValid(g) && IsInstanceValid(g.Map)) g.Map.Aside = default; }
    /// <summary>The map makes room for one card at a time, so a hidden one leaves it alone.</summary>
    protected void Show(bool on) { if (!on && !card.Visible) return; card.Visible = on; g.Map.Aside = on ? card.GetGlobalRect() : default; }

    /// <summary>Festus on the left, and beside him his name, a cross that sends him away, and his words. Returns the column of the words and the row with his name.</summary>
    protected (VBoxContainer Words, HBoxContainer Head) Say(string text, Action close, string tip)
    {
        card.Clear(); var row = card.Add(Kit.Row(14)); row.Add(Steward.Portrait(Face)).SizeFlagsVertical = SizeFlags.ShrinkBegin; var col = row.Add(Kit.Col(5)); col.CustomMinimumSize = new(Room, 0); var head = col.Add(Kit.Row(8)); head.Add(Steward.Plate()); head.Add(Kit.Spring());
        var x = head.Add(Kit.IconButton("close", close, tip, 30)); x.FocusMode = FocusModeEnum.None; col.Add(Kit.Ticks()); Broad(col.Add(Kit.Label(Teach.Speak(text), 15, new("e6e6e2"), Ui.Serif, true))).AddThemeConstantOverride("line_spacing", 3); return (col, head);
    }
    /// <summary>Until the first layout a wrapped line believes that it has no width at all, so it is told how wide it will be.</summary>
    protected static Label Broad(Label l, int wide = Room) { l.CustomMinimumSize = new(wide, 0); l.Size = new(wide, 0); return l; }

    const int Air = 7;
    float Foot => Math.Min(g.Map.Clear.End.Y + 34, g.Get<HudOrders>().GetGlobalRect().Position.Y - 12);
    float Ceiling => g.Get<HudColors>() is var colors && colors.IsVisibleInTree() ? colors.GetGlobalRect().End.Y + Air : 0;
    /// <summary>Whether a card of this height fits into the corner below the Colors.</summary>
    protected bool Corner(float high) => Ceiling < Foot - high;
    /// <summary>Whether a card of this height finds a place where it hides nothing of a world.</summary>
    protected bool Fits(float high) => Math.Min(Ceiling, g.Get<SidePanel>().Lies.End.Y + Air) < Foot - high;
    /// <summary>In the corner below the Colors, where it hides nothing of a world. Without room there it goes below what the panel on the right shows, and only then beside the Colors, where it hides the least of the globe, above a question that was put aside.</summary>
    protected void Place()
    {
        card.ResetSize(); var c = g.Map.Clear; var side = g.Get<SidePanel>().Lies; float y = Foot - card.Size.Y; bool corner = Corner(card.Size.Y);
        card.Position = corner ? new(GameScreen.Edge, y) : side.End.Y + Air < y ? new(side.End.X - card.Size.X, y) : new(c.Position.X, g.Folded is { } bar ? Math.Min(y, bar.Position.Y - 10 - card.Size.Y) : y);
    }
}

/// <summary>
/// The guided opening: a short plan for the first turns of a real match, one step at a time. A step is done as soon as the player has done it, wherever they did it, and a button leads there.
/// It never stops anything and forbids nothing. Whoever wants every rule explained plays the tutorial instead.
/// </summary>
public partial class Opening : NoteCard
{
    /// <summary>One step of the plan. From is the turn on which it comes up, and Done tells whether the player has seen to it.</summary>
    sealed record Step(string Key, int From, string Title, Func<GameScreen, string> Text, string Show, Action<GameScreen> Go, Func<GameScreen, bool> Done);
    /// <summary>After this turn the opening is over, whatever is still undone, and nobody waits longer than this many turns for one step.</summary>
    const int Last = 8, Patience = 3;

    static readonly Step[] plan =
    [
        new("land", 1, "Look at your land", g => $"{GameScreen.Upper(Lore.InText(Home(g)))} is the heart of your House, dominus. Select it, and the panel on the right shows what it earns, who guards it, and who could take it.", "Show me",
            g => g.Select(Home(g), true), g => g.V.IsMine(g.Selected)),
        new("grow", 1, "Take land first", g => "Land pays for everything, and a claim needs a lot of it. Begin with the minor Houses next door. " + (Checker.Left(g.V, g.Orders).Command < 1 ? "Your commands are spent for now. Take back an order, or begin with this next turn." : Prey(g) is { } p ? $"{GameScreen.Upper(Lore.InText(p.Id))} falls to your legions with a chance of {WindowParts.Percent(p.Odds)}." : "No attack is safe yet, so court one of them, or raise legions."), "Show me",
            g => { if (Prey(g) is { } p) g.Get<SidePanel>().Aim(p.Id); else if (Neighbor(g) is { } n) g.Get<SidePanel>().Call(n); }, g => Given(g, o => o.Kind is OrderKind.Court or OrderKind.IronRain || o.Kind == OrderKind.March && !g.V.IsMine(o.Region))),
        new("work", 1, "Use every command", g => $"An order costs a command, and {Commands(g)}. What you do not use is lost when the turn ends. A mine or a market pays you back every turn.", "Build something",
            g => g.Get<SidePanel>().Raise(Home(g)), g => Given(g, o => o.Kind is OrderKind.Build or OrderKind.Recruit) || Checker.Left(g.V, g.Orders).Command < 1),
        new("end", 1, "Look ahead, then end the turn", g => "The forecast shows what your Colors will think, and what you will earn. Until you end the turn, you can take back every order.", "Open the forecast",
            g => g.LeaveCity(() => g.Get<HudColors>().Foresee()), g => g.V.Turn > 1),
        new("danger", 2, "Guard your border", g => Weak(g) is { } w ? Border(g, w) : "Nobody can reach you yet, dominus. When that changes, the number beside Danger says where. A fort is cheap, and it stays.", "Show me",
            g => g.Get<SidePanel>().Tend(Weak(g)?.Id ?? Home(g), true), g => Given(g, o => o.Kind is OrderKind.Recruit or OrderKind.OfferTruce or OrderKind.Hostage || o.Kind == OrderKind.Build && o.Works == Works.Forts || o.Kind == OrderKind.March && g.V.IsMine(o.Region))),
        new("rivals", 2, "Know your rivals", g => "You cannot fight everybody at once. Under Rivals you see what each House holds, how it looks at a truce, and why.", "Open Rivals", g => g.Open(new RivalsWindow()), g => g.Window is RivalsWindow),
        new("colors", 3, "Keep the Colors with you", g => $"A Color works for you while it is loyal or afraid. Your {Least(g)}s have the least reason to obey. A favor lasts longer than a threat.", "Show me",
            g => g.LeaveCity(() => g.Get<HudColors>().Show(Least(g))), g => Given(g, o => o.Kind is OrderKind.Favor or OrderKind.Intimidate or OrderKind.SetQuota or OrderKind.Relief)),
        new("laws", 3, "Choose a reform", g => "A reform is a law that lasts until the match ends, so an early one is worth the most. Every law pleases some Colors and angers others.", "Open Reforms", g => g.Open(new ReformsWindow()), g => g.Window is ReformsWindow),
        new("claim", 4, "Plan your claim early", g => $"You win when your claim stands for {WindowParts.Count(g.V.ClaimHold, "turn", "turns")}, and every rival will come to break it. The plan shows what you need, and who could reach you.", "Open the plan", g => g.Open(new ClaimWindow()), g => g.Window is ClaimWindow),
    ];

    // ------------------------------------------------------------ what the words are about

    static int Home(GameScreen g) => g.V.Mine.OrderByDescending(r => r.Troops ?? 0).ThenBy(r => r.Id).FirstOrDefault()?.Id ?? g.V.Throne;
    /// <summary>What could be taken now without leaving a province bare, minor Houses before anybody else.</summary>
    static (int Id, double Odds)? Prey(GameScreen g) { var side = g.Get<SidePanel>(); return side.Reach().Where(x => side.Spares(x.Id)).OrderByDescending(x => g.V.Regions[x.Id].Owner == Region.Minor).ThenByDescending(x => x.Odds).Select(x => ((int, double)?)(x.Id, x.Odds)).FirstOrDefault(); }
    static int? Neighbor(GameScreen g) => g.V.Regions.Where(r => r.Owner == Region.Minor && g.V.Borders(r.Id)).OrderByDescending(r => r.Favor).Select(r => (int?)r.Id).FirstOrDefault();
    /// <summary>The province that is most likely to fall this turn, and to whom. Null while nobody could take one.</summary>
    static (int Id, int Foe, double Odds)? Weak(GameScreen g) => g.V.Mine.Select(r => (r.Id, Peril.To(g, r.Id).All)).Where(x => x.All.Count > 0).Select(x => (x.Id, Worst: x.All.MaxBy(d => Math.Max(d.Chance, d.RainChance))!)).Select(x => (x.Id, Foe: x.Worst.Foe.Seat, Odds: Math.Max(x.Worst.Chance, x.Worst.RainChance)))
        .Where(x => x.Odds >= .01).OrderByDescending(x => x.Odds).Select(x => ((int, int, double)?)x).FirstOrDefault();
    static string Border(GameScreen g, (int Id, int Foe, double Odds) w)
    {
        bool war = g.V.Rival(w.Foe)?.Relation == Relation.War; return $"If {(war ? "" : "peace ends and ")}{g.HouseName(w.Foe)} comes with everything, {Lore.InText(w.Id)} falls with a chance of {WindowParts.Percent(w.Odds)}. A fort, more legions or {(war ? "a truce" : "a guest at their table")} helps.";
    }
    static Caste Least(GameScreen g) => Enum.GetValues<Caste>().MinBy(c => g.V.Me.Mood(c).Hold);
    static bool Given(GameScreen g, Func<Order, bool> such) => g.Orders.Any(such);
    static string Commands(GameScreen g) => Checker.Left(g.V, g.Orders).Command is var n && n == 1 ? "one is left" : $"{n} are left";

    // ------------------------------------------------------------ the card

    Step? now; (int Turn, int Orders) told; double rest = 1.2; bool over;
    public Opening() { }
    public Opening(GameScreen game) { g = game; MouseFilter = MouseFilterEnum.Ignore; if (g.V.Turn == 1 && g.Match.Kept == 0) Teach.Steps = []; }
    /// <summary>Only for one player alone, in the first turns of a real match.</summary>
    public static bool Wanted(GameScreen g) => Teach.Opening && g.Match.Lesson == null && !g.V.Over && g.Match.HumanSeats.Count == 1 && g.V.Turn <= Last;

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(g)) return; if (g.V.Over || !Teach.Opening) { End(); return; }
        // What the player does counts at once, also with a window open or in another order than the plan has.
        var done = Teach.Steps; var fresh = plan.Where(s => s.From <= g.V.Turn && !done.Contains(s.Key) && (s.Done(g) || g.V.Turn >= s.From + Patience)).Select(s => s.Key).ToArray(); if (fresh.Length > 0) { Teach.Steps = done = [.. done, .. fresh]; if (now != null && fresh.Contains(now.Key) && now.Done(g)) Sfx.Play("fest_done", wait: .3f); }
        bool calm = !g.Busy && !g.Map.Playing && !g.Card.Speaks; var next = plan.FirstOrDefault(s => !done.Contains(s.Key)); if (next == null || g.V.Turn > Last) over = true;
        if (!calm) { Show(false); rest = Math.Max(rest, .5); return; }
        if (over) { if (now != null || !card.Visible) Farewell(); Show(true); Place(); return; }
        if (next!.From > g.V.Turn) { Show(false); now = null; return; }
        if ((rest -= delta) > 0 && next != now) { Show(now != null); if (now != null) { brief?.Invoke(); Place(); } return; }
        if (next != now || told != (g.V.Turn, g.Orders.Count)) Ask(next, next != now); brief?.Invoke(); Show(true); Place();
    }
    /// <summary>The words of the step, and the height of the card with them. Where they would hide the map, only the title and the buttons stay.</summary>
    Label? words; float whole;
    void Ask(Step s, bool other)
    {
        (now, told, rest) = (s, (g.V.Turn, g.Orders.Count), .35); int at = Array.IndexOf(plan, s); card.Clear(); var row = card.Add(Kit.Row(14)); var face = row.Add(Steward.Portrait(Face)); face.SizeFlagsVertical = SizeFlags.ShrinkBegin; var col = row.Add(Kit.Col(5)); col.CustomMinimumSize = new(Room, 0);
        var head = col.Add(Kit.Row(8)); head.Add(Kit.Label(s.Title, 17, Ui.Text, Ui.Semi)).Grow(); head.Add(Kit.Label($"{at + 1} of {plan.Length}", 14, Ui.Dim, Ui.CondSemi)).Mid(); var x = head.Add(Kit.IconButton("close", Leave, "I know the way, Festus\nThis ends the guided opening. You can switch it on again when you set up a match.", 28)); x.FocusMode = FocusModeEnum.None;
        var band = col.Add(new GuideCard.Steps(at, plan.Length, Room)); string text = Teach.Speak(s.Text(g)); words = Broad(col.Add(Kit.Label(text, 15, new("e6e6e2"), Ui.Serif, true))); words.AddThemeConstantOverride("line_spacing", 2);
        var foot = col.Add(Kit.Row(8)); var go = foot.Add(Kit.Button(s.Show, () => s.Go(g), look: Look.Primary)).Min(150, 32); go.FocusMode = FocusModeEnum.None; foot.Add(Kit.Spring());
        var skip = foot.Add(Kit.Button("Skip", () => Teach.Steps = [.. Teach.Steps, s.Key], tip: "Skip this step", look: Look.Ghost)).Min(70, 32); skip.FocusMode = FocusModeEnum.None; card.ResetSize(); whole = card.Size.Y; brief = () => { bool less = !Fits(whole); if (words.Visible != less) return; words.Visible = band.Visible = face.Visible = !less; go.TooltipText = less ? $"{s.Title}\n{text}" : ""; }; if (other) { card.Appear(.25f); Sfx.Play("fest_note", wait: .15f); }
    }
    Action? brief; bool parted;
    void Farewell()
    {
        (now, brief) = (null, null); if (!parted) Sfx.Play("fest_full"); parted = true; var (col, _) = Say((g.V.Mine.Count() > 1 ? "That is a sound beginning, dominus." : "That was a hard beginning, dominus, and Houses have come back from less.") + " At the start of each turn, the line above your orders names what matters most" + (Hints.Wanted(g) ? ", and I will leave you a note when something is new." : "."), Leave, "Thank you, Festus");
        col.Add(Kit.Gap(3)); var b = col.Add(Kit.Button("Thank you, Festus", Leave, look: Look.Primary)).Min(190, 34); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; b.FocusMode = FocusModeEnum.None; card.Appear(.25f); card.Visible = true;
    }
    void Leave() { Teach.Opening = false; End(); }
    /// <summary>From here on his notes take over.</summary>
    void End() { Show(false); SetProcess(false); g.Annotate(); QueueFree(); }
}
