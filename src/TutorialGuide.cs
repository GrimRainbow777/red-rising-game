using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>One thing the player has to do for a step, in words, and where it is on the screen. The first way that applies is shown.</summary>
/// <param name="Where">Finds the control. It is asked again and again, because panels are built anew after every order.</param>
/// <param name="Province">A province on the globe instead of a control, or -1.</param>
public sealed record Way(string Do, Func<Control?>? Where = null, Func<bool>? When = null, int Province = -1);

/// <summary>One idea of the tutorial. Without Done it is only told, and a button leads on.</summary>
public sealed class Step
{
    public string Id = ""; public int Chapter; public Func<string> Say = () => ""; public Func<IEnumerable<Way>> Ways = () => [];
    /// <summary>True once the player has done it.</summary>
    public Func<bool>? Done;
    /// <summary>True when there is nothing to do here in this match, so that the step is passed over.</summary>
    public Func<bool>? Skip;
    /// <summary>The step to return to when something that this one builds on is gone.</summary>
    public Func<string?>? Back;
    /// <summary>The order that the step asks for. The guide makes sure that it can be paid.</summary>
    public Func<Order?>? Plan;
    /// <summary>Prepares the match for this step, when it begins and at the start of every turn until it is done. Returns whether anything changed.</summary>
    public Func<GameState, bool>? Set;
    /// <summary>An answer to what the player has just done instead, or null.</summary>
    public Func<string?>? Remark;
    /// <summary>Does it for a player who asks for that.</summary>
    public Action? Help;
    public bool EndsTurn, OnDialog; public string Next = "", Title = "", Gift = "";
    /// <summary>Whether the globe and the panel on the right stay bright and open to clicks beside the thing itself.</summary>
    public bool Globe, Panel;
    /// <summary>Leaves the whole screen bright and open.</summary>
    public bool Bright;
    /// <summary>Whether a tooltip will open under the thing, which the card must not cover.</summary>
    public bool Hover;
    /// <summary>The turn on which the player did it, or 0.</summary>
    public int At;
}

/// <summary>
/// Festus, who leads a new player through the whole game. This control lies over the match screen, shows one step after another and watches what the player does.
/// It never changes the rules. What a lesson needs is prepared by Rules/Tutorial.cs, and the lessons themselves are in TutorialScript.cs.
/// </summary>
public partial class Guide : Control
{
    /// <summary>In the first chapters only what a step needs can be clicked. From this one on the player is free.</summary>
    const int Open = 4;
    readonly GameScreen g = null!; readonly List<Step> steps = []; Step? step; Lesson L => g.Match.Lesson!; PlayerView V => g.V;
    readonly GuideShade shade = new(); readonly GuideCard card = new(); readonly GuideFrame ring = new(); readonly PanelContainer waiting = new(), caption = new();
    int turn, selected = -1; double sinceTick, sinceTurn = 9, sinceStep, remarkLeft, lost, away; int slips; string said = "", remark = "", gift = ""; Way? way; Control? target, seen; Vector2 at; bool placed;

    public Guide() { }
    public Guide(GameScreen game) { g = game; MouseFilter = MouseFilterEnum.Ignore; Write(); }
    public override void _Ready()
    {
        this.Fill(); shade.Blocked = Blocked; this.Add(shade).Fill(); shade.GuiInput += Slip; this.Add(ring).Fill().Visible = false; this.Add(card).Visible = false; g.Aside = GuideCard.Slim + 24;
        this.Add(waiting).Visible = false; waiting.AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); this.Add(caption).Quiet().Visible = false; var s = Ui.Box(Ui.Silver); s.ContentMarginLeft = s.ContentMarginRight = 20; s.ContentMarginTop = s.ContentMarginBottom = 9; caption.AddThemeStyleboxOverride("panel", s);
        caption.Add(Kit.Label("The HC shows what happened when the turn ended. Watch, or click to skip it.", 16, Ui.Onyx, Ui.Medium)).Quiet();
        turn = V.Turn; if (L.PlansTurn == V.Turn) foreach (var o in L.Plans.ToList()) if (g.Why(o) == null) g.Orders.Add(o);
        if (g.Orders.Any(o => o.Kind == OrderKind.Answer) && !g.Map.Playing) g.NextDecision();
        Go(Math.Max(0, steps.FindIndex(x => x.Id == L.Step) is >= 0 and var n ? n : steps.FindIndex(x => x.Chapter == L.Chapter)), resumed: L.Step != "");
    }

    // ------------------------------------------------------------ from step to step

    /// <summary>Which parts of the interface the lessons have reached. The others stay out of the way.</summary>
    public bool Shows(string part) => L.Paused || V.Over || part switch { "colors" => L.Chapter >= 3, "goal" => L.Chapter >= 4, "hint" => false, "news" => V.Turn > 1 && L.Chapter >= 3, "reform" => L.Chapter >= 5, "circle" => L.Chapter >= 6, "rivals" => L.Chapter >= 7, _ => true };
    bool Strict => step is { OnDialog: false, Bright: false } && step.Chapter < Open;
    /// <summary>True for a moment after a turn has ended, so that a double click on End turn does not end two of them.</summary>
    public bool Hasty => step != null && !L.Paused && (V.Turn != turn || sinceTurn < .7);
    public Step? Now => step; public Way? NowWay => way; public Rect2? NowAt => Aimed(); public GuideCard Card => card; public Rect2 CardAt => new(at, card.Size);
    public string Chapter(int n) => Chapters[n].Name; public int Count => Chapters.Length;

    /// <summary>His greeting is heard as soon as he is seen, and not during a replay.</summary>
    bool greet;
    void Go(int n, bool resumed = false)
    {
        // Nothing to do here, or already done.
        while (n < steps.Count && !resumed && steps[n].Skip?.Invoke() == true) n++;
        if (n >= steps.Count) { step = null; card.Visible = false; ring.Visible = false; L.Learned = [.. Enumerable.Range(0, Chapters.Length)]; Teach.Done = true; Sfx.Play("fest_chapter", wait: .1f); Keep(); return; }
        bool other = step?.Chapter != steps[n].Chapter; if (step == null) greet = true; else if (n > steps.IndexOf(step)) Sfx.Play(other ? "fest_chapter" : step.Done != null ? "fest_done" : "fest_note", other || step.Done != null ? 0 : -5, wait: .1f); step = steps[n]; L.Step = step.Id; L.Chapter = step.Chapter; if (!resumed) L.Since = V.Turn; for (int i = 0; i < step.Chapter; i++) if (!L.Learned.Contains(i)) L.Learned.Add(i); if (step.Title != "" && !L.Learned.Contains(step.Chapter)) L.Learned.Add(step.Chapter);
        sinceStep = remarkLeft = 0; slips = 0; way = null; target = seen = null; placed &= !other; selected = g.Selected; hovered = 0; dragged = 0; wheeled = 0; gift = "";
        Arrange(); Keep(); if (other) g.Refresh(); if (Ways().FirstOrDefault(w => w.Province >= 0) is { } p && g.Window == null && g.Selected != p.Province) g.Map.Focus(p.Province);
        Tick();
    }
#if DEBUG
    public string Steps4Test => string.Join("\n", steps.GroupBy(s => s.Chapter).Select(c => $"{c.Key + 1}: {string.Join(' ', c.Select(s => s.Id))}"));
    public void Go4Test(string id) { if (steps.FindIndex(s => s.Id == id) is >= 0 and var n) Go(n); }
#endif
    void Next() { if (step != null) Go(steps.IndexOf(step) + 1); }
    void Return(string id) { if (steps.FindIndex(x => x.Id == id) is >= 0 and var n && steps[n] != step) Go(n); }

    /// <summary>Prepares what the step needs. Money that is missing comes from Festus, who says so.</summary>
    void Arrange()
    {
        bool changed = step!.Set is { } set && g.Match.Prepare(set); if (changed) g.Reload();
        if (step.Plan?.Invoke() is { } o && !g.Orders.Contains(o) && !Settled())
        {
            var p = Balance.PriceOf(V.Me, o); var left = Checker.Left(V, g.Orders); double c = Short(p.Credits, left.Credits), h = Short(p.Helium, left.Helium), i = Short(p.Influence, left.Influence);
            if (c + h + i > 0) { g.Match.Prepare(s => { var me = s.Houses[V.Seat]; me.Credits += c; me.Helium += h; me.Influence += i; return true; }); g.Reload(); gift = $"Festus has found {Kit.CostText(new(0, c, h, i))} for this."; }
        }
        if (step.Gift != "" && Gifts.TryGetValue(step.Chapter, out var b) && L.Once("gift " + step.Chapter)) { g.Match.Prepare(s => { var me = s.Houses[V.Seat]; me.Credits += b.Credits; me.Helium += b.Helium; me.Influence += b.Influence; return true; }); g.Reload(); }
        said = step.Say(); static double Short(double price, double have) => price > have + 1e-6 ? Math.Ceiling(price - Math.Max(0, have)) : 0;
    }
    bool Settled() => step!.Done?.Invoke() == true;
    /// <summary>Writes the match to disk with the lesson and the plans of this turn.</summary>
    public string? Keep() { L.Plans = [.. g.Orders]; L.PlansTurn = V.Turn; return g.Match.Keep(); }

    public void Pause(bool on) { L.Paused = on; g.Aside = on ? 0 : GuideCard.Slim + 24; if (!on && step != null) { L.Since = V.Turn; Arrange(); } Keep(); g.Refresh(); }
    /// <summary>Leaves the rest of the chapter out, and everything up to another one. What the player would have won in it is given to them.</summary>
    public void SkipTo(int chapter)
    {
        if (chapter >= Chapters.Length) { Go(steps.Count); return; }
        List<int> won = []; g.Match.Prepare(s => { won = Tutorial.CatchUp(s, chapter); return true; }); g.Reload(); L.Paused = false; g.Aside = GuideCard.Slim + 24; Go(steps.FindIndex(s => s.Chapter == chapter)); g.Refresh();
        if (won.Count > 0) gift = $"I took the liberty: {string.Join(" and ", won.Select(Lore.InText))} {(won.Count == 1 ? "is" : "are")} ours.";
    }

    // ------------------------------------------------------------ watching

    void Tick()
    {
        if (step == null) return;
        if (V.Turn != turn)
        {
            turn = V.Turn; sinceTurn = 0; bool early = !step.EndsTurn && step.Done != null; if (!Settled()) { Arrange(); if (early) Remark("The turn is over, and no harm is done. We simply go on from here."); }
        }
        if (step.Back?.Invoke() is { } id) { Return(id); return; }
        if (Settled()) { step.At = V.Turn; Next(); return; }
        if (step.Remark?.Invoke() is { } r) Remark(r);
        if (g.Selected != selected) { selected = g.Selected; if (selected >= 0 && Ways().FirstOrDefault(w => w.Province >= 0) is { } p && p.Province != selected && Current()?.Province == p.Province) Remark($"That is {Lore.InText(selected)}. Worth a look, but I meant {Lore.InText(p.Province)}."); }
        way = Current(); var was = target; target = way?.Where?.Invoke();
        if (target != null && target != seen) { seen = target; Reveal(target); }
    }
    IEnumerable<Way> Ways() => step?.Ways() ?? [];
    Way? Current()
    {
        // A window that lies over the thing in question goes first, whichever way it was opened.
        var next = Wanted(); return g.Window != null && next != null && (next.Province >= 0 || next.Where?.Invoke() is { } t && OnScreen(t)) ? Leave() : next;
        static bool OnScreen(Node n) { for (Node? x = n; x != null; x = x.GetParent()) if (x is GamePanel) return true; return false; }
    }
    Way? Wanted()
    {
        // An order that cannot be given this turn waits for the next one.
        if (step!.Plan?.Invoke() is { } o && !step.EndsTurn && g.Window == null && g.Why(o) is { } no) { if (V.Turn > L.Since + 1) { Next(); return null; } return new($"{no} Press End turn, and we go on in the next one.", () => EndButton); }
        var next = Ways().FirstOrDefault(w => w.When?.Invoke() != false);
        // The same goes for a button that is closed, as when all commands of this turn are used.
        if (!step.EndsTurn && next?.Where?.Invoke() is Button { Disabled: true } b) return g.Window != null ? Leave() : new($"{b.TooltipText.Split('\n').FirstOrDefault(l => l.StartsWith('!'))?[1..] ?? "There is nothing more to do here this turn."} Press End turn, and we go on in the next one.", () => EndButton);
        // From a city, or from another world, the way leads back to Mars first.
        if (!step.Bright && g.Window == null && next != null && (next.Province >= 0 || next.Where?.Invoke() == null) && !step.OnDialog)
        {
            if (InCity) return new("Go back up to Mars: click it in this line, or press Backspace.", () => Path("Mars"));
            if (g.Map.Current != World.Mars && !g.Map.Flying) return new("Click Mars to go back.", () => Press("Mars", g.Get<HudWorlds>()));
        }
        return next;
    }
    void Remark(string text) { if (remarkLeft <= 0 || remark != text) Sfx.Play("fest_cough", gap: 2); remark = text; remarkLeft = 9; }
    /// <summary>Scrolls a list to the thing that is asked for.</summary>
    static void Reveal(Control c) { for (Node? n = c.GetParent(); n != null; n = n.GetParent()) if (n is ScrollContainer s) { Callable.From(() => { if (IsInstanceValid(s) && IsInstanceValid(c) && s.IsAncestorOf(c)) s.EnsureControlVisible(c); }).CallDeferred(); return; } }

    /// <summary>True for a dialog that has nothing to do with the lesson, such as the pause menu. Then the guide steps aside.</summary>
    bool Aside => g.Busy && g.Window == null && !(step?.OnDialog == true && Find(g, c => c is Button { Text: "Look at the map first" }) != null);

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(g) || g.IsQueuedForDeletion()) return; float dt = (float)Math.Min(delta, .1);
        if (GetIndex() != g.GetChildCount() - 1 && !g.GetChildren().OfType<Popover>().Any()) MoveToFront();
        bool replay = g.Map.Playing; caption.Visible = replay && V.Turn <= 2 && !L.Paused; if (caption.Visible) { caption.ResetSize(); caption.Position = new(MathF.Round((g.Size.X - caption.Size.X) / 2 + 218), 28); }   // between the place of the broadcast and the sign of its channel
        Unfold(g.Get<HudColors>(), "colors"); Unfold(g.Get<HudGoal>(), "goal");
        if (V.Over && !Teach.Done) Teach.Done = true; bool quiet = replay || V.Over || Aside || step == null; Wait(L.Paused && !g.Busy && !replay && !V.Over);
        if (quiet || L.Paused) { card.Visible = false; shade.Hole = shade.Open = null; shade.Dark = 0; shade.Move(dt); ring.Lie(shade.Frame, shade.Ring, side, dt); if (step != null && !replay && !V.Over && !L.Paused && V.Turn != turn) Tick(); return; }
        if (greet) { greet = false; Sfx.Play("fest_full", wait: .15f); }
        sinceStep += delta; sinceTick += delta; sinceTurn += delta; if (remarkLeft > 0 && (remarkLeft -= delta) <= 0) remark = ""; if (remarkLeft <= 0) remark = "";
        if (sinceTick > .1) { sinceTick = 0; Tick(); if (step == null) return; }
        // Whoever has lost sight of a province is shown the way back to it, on the globe if need be, but not while they are turning the globe.
        lost = way is { Province: >= 0 } && g.Window == null && Spot() == null && !g.Map.Flying && !held ? lost + delta : 0; if (lost > 1.4) { lost = 0; if (g.Map.Flat) { g.Map.Flat = false; g.Refresh(); } g.Map.ShowWorld(World.Mars); g.Map.Focus(way!.Province); }
        // The same for a button that was scrolled out of its list.
        away = IsInstanceValid(target) && target.IsVisibleInTree() && Found() == null ? away + delta : 0; if (away > .8) { away = 0; Reveal(target!); }
        Speak(); Point(dt);
    }

    readonly HashSet<string> unfolded = [];
    /// <summary>Keeps a panel out of sight until its chapter has come. After that it belongs to the screen again, which hides it in a city.</summary>
    void Unfold(GamePanel p, string part) { if (!Shows(part)) { p.Visible = false; unfolded.Remove(part); } else if (unfolded.Add(part)) p.Visible = true; }
    void Speak()
    {
        var c = Chapters[step!.Chapter]; var mine = steps.Where(s => s.Chapter == step.Chapter).ToList(); bool late = sinceStep > 25 || slips > 2, stuck = step.Done != null && late;
        string words = way?.Do ?? ""; if (words != "" && way is { Province: >= 0 } p && Spot() == null && !g.Map.Flying) words = $"Drag the globe until you see {Lore.InText(p.Province)}, and click it.";
        card.Show(new(c.Name, mine.IndexOf(step), mine.Count, remark != "" ? remark : said, words, step.Done == null && (words == "" || late) ? step.Next == "" ? "Next" : step.Next : "", step.Title == "" ? null : step.Title, gift != "" ? gift : step.Gift == "" ? null : step.Gift, stuck ? step.Help != null || step.Plan != null || step.EndsTurn ? "Do it for me" : "Go on without it" : null, remark != "", $"{step.Chapter + 1} of {Chapters.Length}", g.Busy), Next, Assist, () => LessonDialog.Show(g));
        card.Visible = true;
    }
    /// <summary>For the tests: as if the player had waited for a long time.</summary>
    public void Hurry() => sinceStep = 99;
    void Assist()
    {
        if (step == null) return; if (step.Help != null) step.Help(); else if (step.EndsTurn) { g.CloseWindow(); g.EndTurn(); } else if (step.Plan?.Invoke() is { } o && g.Why(o) == null) g.Give(o); else { Next(); return; }
        sinceStep = 0; slips = 0;
    }
    /// <summary>While the lessons rest, Festus waits in a corner.</summary>
    void Wait(bool on)
    {
        if (on == waiting.Visible) return; waiting.Visible = on; waiting.Clear(); if (!on) return;
        var b = waiting.Add(new Tile(() => Pause(false), "Go on with the lessons\nFestus is waiting. He is used to it.", 8, 7)); foreach (var s in Kit.States) b.AddThemeStyleboxOverride(s, Kit.Shared("waiting " + s, () => Ui.Box(s is "hover" or "pressed" ? Ui.Hover : Ui.Glass, 0, Ui.Line))); var r = b.Body.Add(Kit.Row(12)); r.Add(Steward.Portrait(62)); var c = r.Add(Kit.Col(4)).Mid(); var name = (BoxContainer)c.Add(Steward.Plate()); name.Alignment = BoxContainer.AlignmentMode.Begin; var go = c.Add(Kit.Row(7)); go.Add(Kit.Icon("play", 15, Ui.Accent)); go.Add(Kit.Label("Go on with the lessons", 15, Ui.Text, Ui.Medium)); r.Add(Kit.Gap(0));
        Callable.From(() => { if (!IsInstanceValid(waiting)) return; waiting.ResetSize(); var orders = g.Get<HudOrders>().GetGlobalRect(); waiting.Position = new(orders.Position.X, orders.Position.Y - GameScreen.Edge - waiting.Size.Y); }).CallDeferred();   // it knows its size only once it has been laid out
    }

    // ------------------------------------------------------------ where things are

    /// <summary>Reads is the room for a tooltip.</summary>
    const float Pin = 46, Tallest = 560, Reads = 290;
    /// <summary>Where the province in question is on the screen, or null when it is behind the globe, behind a panel or out of the picture.</summary>
    Vector2? Spot() => way is { Province: >= 0 } p && g.Window == null && g.Map.Where(p.Province) is { } at && (g.Map.Flat ? new Rect2(default, g.Size).HasPoint(at) && !Covered(at) : g.Map.Clear.Grow(30).HasPoint(at)) ? at : null;
    /// <summary>The flat map reaches under the panels, and a click there would not get through to it.</summary>
    bool Covered(Vector2 at) => Side()?.HasPoint(at) == true || Huds.Any(p => p.IsVisibleInTree() && p.GetGlobalRect().HasPoint(at));
    IEnumerable<GamePanel> Huds => [g.Get<HudTop>(), g.Get<HudColors>(), g.Get<HudOrders>(), g.Get<HudWorlds>(), g.Get<HudEndTurn>(), g.Get<HudGoal>()];
    /// <summary>What to point at. While a card of the interface lies over it there is nothing to see, and so nothing to frame.</summary>
    Rect2? Aimed()
    {
        var at = Found(); return at is { } a && g.GetChildren().OfType<Popover>().Any(p => p.Visible && p.GetGlobalRect().HasPoint(a.GetCenter()) && !(IsInstanceValid(target) && p.IsAncestorOf(target))) ? null : at;
    }
    Rect2? Found()
    {
        // A province is framed with its name, which stands under the emblem.
        if (way is { Province: >= 0 } p) { float half = Math.Max(Pin, Lore.Regions[p.Province].Name.Length * 6.6f + 14); return Spot() is { } m ? new Rect2(m - new Vector2(half, Pin - 14), new(2 * half, 2 * Pin + 8)) : null; }
        if (target == null || !IsInstanceValid(target) || !target.IsVisibleInTree()) return null; var r = target.GetGlobalRect();
        for (Node? n = target.GetParent(); n != null; n = n.GetParent()) if (n is ScrollContainer s) { r = r.Intersection(s.GetGlobalRect()); break; }
        return r.Size.X < 4 || r.Size.Y < 4 ? null : r;
    }
    void Point(float dt)
    {
        var aim = Aimed(); bool pin = way is { Province: >= 0 }, map = step!.Globe || pin; var hole = (aim is { Size.X: < 90 } small && !pin ? small.GrowIndividual(-1, 4, -1, 4) : aim?.Grow(pin ? 0 : 4))?.Intersection(new Rect2(default, g.Size).Grow(-6));   // something at the edge of the screen keeps a whole frame, and a narrow button leaves the words beside it alone
        if (hole is { } h && (shade.Hole == null || shade.Hole.Value.GetCenter().DistanceTo(h.GetCenter()) > 90)) shade.Jump(h);
        shade.Hole = hole; shade.Dark = step.Bright ? 0 : g.Window != null ? hole == null ? 0 : .30f : step.Globe && aim == null ? 0 : Strict ? .58f : .22f;
        shade.Open = pin ? null : step.Globe ? g.Map.Clear.Grow(20) : step.Panel && Side() is { } p ? p : null; shade.Move(dt); Place(hole, dt);
        if (hole is { } f) { sinceSide += dt; if (sinceSide > .3f || f.GetCenter().DistanceTo(aside.GetCenter()) > 60) (sinceSide, aside, side) = (0, f, Free(f)); }
        ring.Lie(shade.Frame, shade.Ring, side, dt);
    }
    Vector2 side; Rect2 aside; float sinceSide;
    /// <summary>The side of the frame where the winged pyramid stands: one where it covers no words and no buttons, and if it can be the one that looks towards the card. Without such a side there is no pyramid.</summary>
    Vector2 Free(Rect2 f)
    {
        var at = card.GetGlobalRect(); var mid = f.GetCenter(); var d = at.GetCenter() - mid; bool wide = (at.Position.X > f.End.X || at.End.X < f.Position.X) && at.Position.Y < f.End.Y && at.End.Y > f.Position.Y; Vector2 x = new(d.X < 0 ? -1 : 1, 0), y = new(0, d.Y < 0 ? -1 : 1);
        var all = (wide ? new[] { x, y, -y, -x } : [y, x, -x, -y]).Select(s => (Side: s, Room: GuideFrame.Sign(f, s))).Where(o => new Rect2(default, g.Size).Encloses(o.Room)).ToList(); if (all.Count == 0) return default;
        var over = new float[all.Count]; Look(g); int best = Array.IndexOf(over, over.Min()); return over[best] < 1 ? all[best].Side : default;   // where all is full, the frame and its corners have to do
        void Look(Node n)
        {
            foreach (var c in n.GetChildren()) if (c is not (MapStage or CityStage or CanvasItem { Visible: false }) && c != this) { if (c is Label { Text: not "" } or BaseButton or Control { MouseFilter: MouseFilterEnum.Stop } && c.GetChildCount() == 0) { var r = ((Control)c).GetGlobalRect(); for (int i = 0; i < over.Length; i++) if (r.Intersects(all[i].Room)) over[i] += 1; } Look(c); }
            if (n == g) for (int i = 0; i < over.Length; i++) if (at.Grow(-2).Intersects(all[i].Room)) over[i] += 20;
        }
    }
    Rect2? Side() { var p = g.Get<SidePanel>(); return p.Visible && p.GetChildCount() > 0 && p.GetChild(0) is Control { Visible: true } f ? f.GetGlobalRect() : null; }

    /// <summary>Finds a place for the card: close to the thing it speaks of, and never over it.</summary>
    void Place(Rect2? aim, float dt)
    {
        // New words may need a frame until they know how they break. Nobody has to see that.
        var size = card.GetCombinedMinimumSize(); bool ready = size.Y < Tallest; card.Modulate = new(1, 1, 1, ready ? 1 : 0); if (!ready) return; card.Size = size; var screen = g.Size; const float edge = GameScreen.Edge; Vector2 want;
        Rect2 Fit(Vector2 p) => new(new Vector2(Math.Clamp(p.X, edge, Math.Max(edge, screen.X - edge - size.X)), Math.Clamp(p.Y, edge, Math.Max(edge, screen.Y - edge - size.Y))), size);
        // A question has its speaker on the left, and the face begins below the upper corner.
        if (g.Busy && g.Window == null) want = new(edge, edge);
        else if (g.Busy) want = Fit(new(edge, (aim?.GetCenter().Y ?? screen.Y / 2) - size.Y / 2)).Position;
        // A city is there to be looked at.
        else if (step!.Bright) want = Fit(new(edge, g.Get<HudOrders>().Position.Y - 12 - size.Y)).Position;
        else
        {
            var clear = g.Map.Clear; var spots = new List<Vector2> { clear.Position, new(clear.End.X - size.X, clear.Position.Y), new(clear.Position.X, clear.End.Y - size.Y), new(clear.End.X - size.X, clear.End.Y - size.Y), new(clear.GetCenter().X - size.X / 2, clear.End.Y - size.Y) }; const float gap = 54;
            if (aim is { } a) spots.AddRange([new(a.End.X + gap, a.GetCenter().Y - size.Y / 2), new(a.Position.X - gap - size.X, a.GetCenter().Y - size.Y / 2), new(a.GetCenter().X - size.X / 2, a.End.Y + gap), new(a.GetCenter().X - size.X / 2, a.Position.Y - gap - size.Y), new(a.Position.X, a.End.Y + gap), new(a.Position.X, a.Position.Y - gap - size.Y), new(a.Position.X - gap - size.X, clear.End.Y - size.Y), new(a.End.X + gap, clear.End.Y - size.Y)]); if (aim is { } b && step!.Hover) spots.Add(new(b.Position.X, b.End.Y + Reads + 14));   // below the tooltip
            var keep = new List<(Rect2 Area, float Weight)>(); if (aim is { } x) keep.Add((x.Grow(22), 30)); if (step!.Hover && aim is { } over) keep.Add((new Rect2(over.Position.X, over.End.Y, 460, Reads), 20)); foreach (var p in g.GetChildren().OfType<Popover>().Where(p => p.Visible)) keep.Add((p.GetGlobalRect(), 14)); if (Side() is { } side) keep.Add((side, step!.Panel || g.Selected >= 0 ? 9 : 4));
            foreach (var (p, w) in new (GamePanel, float)[] { (g.Get<HudTop>(), 4), (g.Get<HudColors>(), step!.Chapter == 3 ? 9 : 3), (g.Get<HudOrders>(), 3), (g.Get<HudWorlds>(), 3), (g.Get<HudEndTurn>(), 5), (g.Get<HudCast>(), 5), (g.Get<HudGoal>(), 5), (g.Get<HudPath>(), 6) }) if (p.IsVisibleInTree()) keep.Add((p.GetGlobalRect(), w));
            // The middle of the globe should stay free, and the card should not wander without need.
            var globe = new Rect2(clear.GetCenter() - new Vector2(1, 1) * clear.Size.Y * .3f, new Vector2(1, 1) * clear.Size.Y * .6f); keep.Add((globe, step!.Globe || way is { Province: >= 0 } ? 2 : .8f)); if (step.Ways().FirstOrDefault()?.Province is >= 0 and var r && g.Map.Where(r) is { } m) keep.Add((new Rect2(m - new Vector2(Pin, Pin), new(2 * Pin, 2 * Pin)), 8)); if (step.Globe && g.Map.Sphere(World.Mars) is { } disc) keep.Add((disc.Grow(40), 12));
            float Cost(Rect2 c) => keep.Sum(k => { var o = k.Area.Intersection(c); return o.Size.X * o.Size.Y * k.Weight / 100; }) + (aim is { } t ? Between(c, t) * .55f : 0) + (placed ? c.Position.DistanceTo(at) * .12f : 0);
            // There is always room above the bars at the bottom, so the card never lies over their edge.
            float low = g.Get<HudOrders>().Position.Y - 12 - size.Y; Rect2 Set(Vector2 p) => Fit(new(p.X, Math.Min(p.Y, low)));
            var best = spots.Select(Set).MinBy(Cost); want = placed && Cost(Set(at)) <= Cost(best) + 40 ? Set(at).Position : best.Position;
        }
        if (!placed) { card.Position = want; placed = true; } at = want; card.Position = card.Position.DistanceTo(want) < .5f ? want : card.Position.Lerp(want, 1 - MathF.Exp(-14 * dt));
        static float Between(Rect2 a, Rect2 b) => new Vector2(Math.Max(0, Math.Max(b.Position.X - a.End.X, a.Position.X - b.End.X)), Math.Max(0, Math.Max(b.Position.Y - a.End.Y, a.Position.Y - b.End.Y))).Length();
    }

    // ------------------------------------------------------------ clicks and keys

    /// <summary>Whether a point of the screen is closed to the player at this moment.</summary>
    bool Blocked(Vector2 p)
    {
        if (!card.Visible) return false; if (card.GetGlobalRect().HasPoint(p)) return false;
        // A lesson that points nowhere closes nothing, so that nobody can be stuck.
        if (!Strict || g.Busy || step!.Done != null && Aimed() == null) return false;
        if (Aimed()?.Grow(10).HasPoint(p) == true || g.GetChildren().OfType<Popover>().Any(o => o.Visible && o.GetGlobalRect().HasPoint(p))) return false;
        if (step.Panel && Side()?.HasPoint(p) == true) return false; var top = g.Get<HudTop>().GetGlobalRect(); if (top.HasPoint(p)) return p.X < top.End.X - HudTop.Always;   // help and menu are always open
        return g.Get<HudTop>().GetParent().GetChildren().OfType<Control>().Any(c => c.Visible && (c is SidePanel ? Side()?.HasPoint(p) == true : c.GetGlobalRect().HasPoint(p)));
    }
    void Slip(InputEvent e)
    {
        if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return; Sfx.Play("fest_no", gap: .15f); slips++; shade.Nudge = 1; if (step!.Done == null && way is not { Do: not "" }) Remark(slips > 1 ? "I am not finished. I am old, so I speak slowly. Press Next when you are ready." : said); else if (slips == 2) Remark("All in good time. First the thing in the bright frame.");
    }
    int dragged, wheeled; double hovered; bool held;
    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false }) held = false; if (step == null || g.Map.Playing || g.Busy) return;
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b) held = b.Pressed && !card.GetGlobalRect().HasPoint(b.Position); else if (e is InputEventMouseMotion m && held) dragged += (int)m.Relative.Length();
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } or InputEventPanGesture or InputEventMagnifyGesture) wheeled++;
    }
    /// <summary>True once the pointer has rested on a control for long enough to read its tooltip, and has left it again.</summary>
    bool Rested(Control? c) { if (c?.GetGlobalRect().HasPoint(GetGlobalMousePosition()) == true) { hovered += .1; return hovered > 12; } if (hovered > 1.3) return true; hovered = 0; return false; }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k || !card.Visible || g.Busy && step?.OnDialog != false) return; bool enter = k.Keycode is Key.Enter or Key.KpEnter;
        if (enter && step!.Done == null && way is not { Do: not "" }) { Next(); GetViewport().SetInputAsHandled(); return; }
        if (!Strict || g.Busy) return; if (enter && step!.EndsTurn || k.Keycode is not (Key.Enter or Key.KpEnter or Key.C or Key.R or Key.F or Key.N)) return;
        Sfx.Play("fest_no", gap: .15f); slips++; shade.Nudge = 1; GetViewport().SetInputAsHandled();
    }

    // ------------------------------------------------------------ finding controls

    /// <summary>The last control under a node, and so the one on top, that is on the screen and fits.</summary>
    Control? Find(Node root, Func<Control, bool> fits)
    {
        Control? found = null; if (root is not CanvasItem { Visible: false }) Look(root); return found;
        void Look(Node n) { foreach (var x in n.GetChildren()) { if (x == this || x is CanvasItem { Visible: false } || x is MapStage) continue; if (x is Control c && fits(c)) found = c; Look(x); } }
    }
    /// <summary>By its words, or by its tooltip where it has none: the tooltip of a tab may begin like a button inside it.</summary>
    static bool Named(Control c, string name) => c is Button b && (b.Text == "" ? b.TooltipText : b.Text).StartsWith(name);
    Control? Press(string name, Node? root = null) => Find(root ?? g, c => Named(c, name));
    Control? EndButton => g.Get<HudEndTurn>();
}
