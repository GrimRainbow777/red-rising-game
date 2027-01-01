using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>A part of the match screen. It is told when anything changed and rebuilds itself from Game.V and Game.Orders.</summary>
public abstract partial class GamePanel : PanelContainer
{
    public GameScreen Game = null!;
    public abstract void Refresh();
}
/// <summary>A large window over the map. Title and close button are drawn by the screen; Build fills the body and runs again after every change.</summary>
public abstract class GameWindow
{
    public GameScreen Game = null!;
    public abstract string Title { get; }
    public abstract string Icon { get; }
    /// <summary>One quiet sentence beside the title.</summary>
    public virtual string Note => "";
    public virtual Vector2 Size => new(1080, 700);
    /// <summary>Whether orders can be given here. Then the title shows what is left to pay for them, because the window covers the bar at the top.</summary>
    public virtual bool Spends => true;
    /// <summary>Takes the whole screen, without a frame or a title. Such a window keeps what it has built and only looks for changes.</summary>
    public virtual bool Full => false;
    public abstract void Build(Container body);
}

/// <summary>
/// The match screen: it owns the player's view, the planned orders and the selection, and lays out the map, panels, windows and dialogs.
/// Nothing here changes the match. Only ending the turn does, by handing the orders to IMatch.
/// </summary>
public partial class GameScreen : Control
{
    public Main Main = null!; public LocalMatch Match = null!;
    public PlayerView V { get; private set; } = null!; public int Seat { get; private set; } public List<Order> Orders { get; } = []; public int Selected { get; private set; } = -1;
    public MapStage Map = null!; CityStage city = null!;
    readonly HashSet<int> done = []; readonly List<GamePanel> panels = []; Control layer = null!, modal = null!; Control? folded, windowFrame; GameWindow? window; Container? windowBody, purse; ScrollContainer? windowScroll;

    // The layout, in the 1600 x 900 space of the interface.
    // The bar at the top reaches from side to side. Pyramid, goal line and worlds stand on the axis of the window, and the two panels begin below the crest.
    public const int Edge = 14, TopHeight = 60, PanelTop = 104, GoalTop = 87, LeftWidth = 272, RightWidth = 384, BottomHeight = 92, OrdersWidth = 434, WorldsWidth = 676, CastWidth = 146, EndWidth = 274, PathHeight = 30;

    public override void _Ready()
    {
        var humans = Match.HumanSeats; V = Match.View(humans[0]); if (V.Over) V = Match.View(Best(V, humans)); Seat = V.Seat; Ui.Accent = Ui.Ink(V.Me.Id); Theme = Kit.MakeTheme();
        Map = this.Add(new MapStage { Flat = Settings.Flat && Match.Lesson == null, Retold = Match.Kept > 0, Match = Match.Mark, Shelf = () => Folded }).Fill(); Map.Picked += r => Select(r); Map.Visit += EnterCity; Map.WorldChanged += Moved; city = this.Add(new CityStage { Visible = false }).Fill(); city.Left += OnLeft; city.Muffled = () => modal.Visible;
        layer = this.Add(new Control()).Fill().Quiet(); Hc.Warm();
        int foot = Edge * 2 + BottomHeight;
        Place(new HudTop(), 0, 0, 1, 0, 0, 0, 0, TopHeight);
        Place(new HudColors(), 0, 0, 0, 0, Edge, PanelTop, Edge + LeftWidth, PanelTop + 10);
        Place(new HudGoal(), .5f, 0, .5f, 0, -1, GoalTop, 1, GoalTop + 10, GrowDirection.Both);
        Place(new HudOrders(), 0, 1, 0, 1, Edge, -foot + Edge, Edge + OrdersWidth, -Edge);
        Place(new HudWorlds(), .5f, 1, .5f, 1, -WorldsWidth / 2, -foot + Edge, WorldsWidth / 2, -Edge, GrowDirection.Both);
        Place(new HudPath(), .5f, 1, .5f, 1, WorldsWidth / 2 - 1, -foot + Edge + 1 - PathHeight, WorldsWidth / 2, -foot + Edge + 1, GrowDirection.Begin);
        // The place of the small HC screen that is always on: between the worlds and End turn, CastWidth x BottomHeight. In a city, where the worlds step aside, it stays.
        Place(new HudCast(), 1, 1, 1, 1, -Edge * 2 - EndWidth - CastWidth, -foot + Edge, -Edge * 2 - EndWidth, -Edge);
        Place(new HudEndTurn(), 1, 1, 1, 1, -Edge - EndWidth, -foot + Edge, -Edge, -Edge);
        Place(new SidePanel(), 1, 0, 1, 1, -Edge - RightWidth, PanelTop, -Edge, -foot);
        modal = this.Add(new Control { Visible = false }).Fill();
        // Under a window or dialog, Tab must not reach the buttons of the panels.
        modal.VisibilityChanged += () => { layer.FocusBehaviorRecursive = modal.Visible ? FocusBehaviorRecursiveEnum.Disabled : FocusBehaviorRecursiveEnum.Inherited; Steer(); };
        layer.VisibilityChanged += Renew; Resized += Room; Resized += FitWindow; Room(); Get<HudGoal>().Resized += Room;   // the plate of a claim is taller than the line it stands in for
        if (Match.Lesson != null) Guide = new Guide(this); Politico = new(this); Map.Word = Politico.OnAir; Map.Heard = Politico.Heard; Card = this.Add(new CounselCard(this)); Match.Enter();
        if (humans.Count > 1 && !V.Over) Dialogs.Handover(this, Seat, () => BeginTurn(Seat)); else BeginTurn(Seat);
        if (Guide != null) this.Add(Guide); else if (Opening.Wanted(this)) this.Add(new Opening(this)); else Annotate();
    }
    /// <summary>Festus begins with his notes, if they are wanted in this match.</summary>
    public void Annotate() { if (Notes = Hints.Wanted(this)) this.Add(new Hints(this)); }
    void Place(GamePanel p, float al, float at, float ar, float ab, float l, float t, float r, float b, GrowDirection grow = GrowDirection.End)
    {
        p.Game = this; layer.Add(p); (p.AnchorLeft, p.AnchorTop, p.AnchorRight, p.AnchorBottom) = (al, at, ar, ab); (p.OffsetLeft, p.OffsetTop, p.OffsetRight, p.OffsetBottom) = (l, t, r, b); p.GrowHorizontal = grow; panels.Add(p);
    }
    /// <summary>One of the panels, for another one that wants to show something there.</summary>
    public T Get<T>() where T : GamePanel => panels.OfType<T>().First();
    /// <summary>Tells the map and the city which part of the window the panels leave free.</summary>
    void Room()
    {
        float right = RightWidth + Edge * 2, top = Math.Max(PanelTop + 20, Get<HudGoal>().Low + 10), high = Math.Max(200, Size.Y - top - BottomHeight - Edge * 2 - 34);
        Map.Clear = new Rect2(LeftWidth + Edge * 2, top, Math.Max(200, Size.X - LeftWidth - RightWidth - Edge * 4), high); Map.LowLeft = Edge + OrdersWidth; city.Clear = new Rect2(Edge, top, Math.Max(200, Size.X - right - Edge), high);
        bool tight = GetWindow().Size.X < Size.X * .8f; if (tight == Hud.Tight) return; Hud.Tight = tight; stale = true; Renew();
    }
    /// <summary>The words of the panels are larger in a small window. Behind the HC or a film the panels are not built again before they come back.</summary>
    void Renew() { if (!stale || !layer.Visible || panels.Count == 0) return; stale = false; foreach (var p in panels) p.Refresh(); }
    bool stale;

    // ------------------------------------------------------------ down to a city and back

    /// <summary>The province whose city is on the screen, or -1.</summary>
    public int City => inside ? town : -1;
    bool inside; int town = -1; Action? outside; Tween? change;

    /// <summary>Dives to the city of a province, through the clouds. The city opens as soon as nothing else can be seen.</summary>
    public void EnterCity(int region)
    {
        if (region < 0 || region >= V.Regions.Count || inside || modal.Visible || Map.Playing || Map.Diving >= 0) return;
        change?.Kill(); if (Selected != region) Select(region); Map.Dive(region, () => Arrive(region)); if (Map.Diving >= 0) city.Prepare(V, Orders, region);
    }
    void Arrive(int region)
    {
        inside = true; town = region; Music.Hush("city", .5f); city.Open(V, Orders, region); Panels(); Get<HudPath>().Refresh();
        // For a moment the clouds of the map and those of the city lie over each other, so that nobody sees where one ends.
        change?.Kill(); city.Modulate = new(1, 1, 1, 0); change = CreateTween(); change.TweenProperty(city, "modulate:a", 1f, .16f); change.TweenCallback(Callable.From(() => { if (inside) Map.Visible = false; }));
    }
    /// <summary>Rises from the city, or breaks off the dive to it, and then goes on with whatever had to wait for that.</summary>
    public void LeaveCity(Action? then = null)
    {
        if (!inside) { if (Map.Diving >= 0) Map.Up(); then?.Invoke(); return; }
        bool on = outside != null; outside += then; if (!on || then == null) city.Leave();
    }
    void OnLeft()
    {
        if (!inside) return; inside = false; Music.Hush("city", 1); Map.Visible = !curtain; Map.Climb(town); Panels(); Get<HudPath>().Refresh();
        change?.Kill(); change = CreateTween(); change.TweenProperty(city, "modulate:a", 0f, .16f); change.TweenCallback(Callable.From(city.Close)); var then = outside; outside = null; then?.Invoke();
    }
    /// <summary>In a city, the panels that belong to the map step aside.</summary>
    void Panels()
    {
        aside?.Kill(); aside = CreateTween().SetParallel(); Steer();
        foreach (var p in new GamePanel[] { Get<HudColors>(), Get<HudWorlds>() }) { if (!inside) p.Visible = true; aside.TweenProperty(p, "modulate:a", inside ? 0f : 1f, .2f); if (inside) aside.TweenCallback(Callable.From(p.Hide)).SetDelay(.2f); }
    }
    Tween? aside;
    void Steer() => Map.Steering = !inside && !modal.Visible;
    void Moved()
    {
        // Who turns back in the middle of a dive never sees the city that is being built for it.
        if (!inside && Map.Diving < 0 && !city.Visible) city.Close(); if (IsInsideTree()) { Get<HudWorlds>().Refresh(); Get<HudPath>().Refresh(); }
    }

    // ------------------------------------------------------------ turn flow

    void BeginTurn(int who)
    {
        // Behind a hand-over the panels still show what only the player before may know. They fade in again with the numbers of this one.
        if (Seat != who) layer.Modulate = new(1, 1, 1, 0);
        Seat = who; Orders.Clear(); V = Match.View(Seat); Selected = -1; CloseModal(); Unfold(); if (inside) { inside = false; outside = null; Music.Hush("city", 1); city.Close(); Map.Visible = true; Panels(); } Ui.Accent = Ui.Ink(V.Me.Id); Theme = Kit.MakeTheme();
        Politico.Turn(); Map.View = V; Map.Watch(Seat, V.Mine.FirstOrDefault() is { } home ? Lore.Regions[home.Id].World : null); ShowMap();
        // The panels leave thousands of small engine objects behind, which .NET takes for a few bytes each. This is the moment when a few milliseconds go unnoticed.
        GC.Collect(2, GCCollectionMode.Forced, false);
        // The last turn of a match that went on without the player is not theirs to watch.
        Replay(V.Over && !V.Me.Alive ? [] : V.Happenings, () => { Dawn(); if (V.Over) Dialogs.End(this); else if (V.Turn == 1 && Guide == null) Dialogs.Help(this, true, NextDecision); else NextDecision(); });
    }
    /// <summary>Plays a turn back with nothing but the map on the screen. The panels return with the new numbers when it is over, so that they never tell the end first.</summary>
    public void Replay(IReadOnlyList<Happening> what, Action then)
    {
        // The map also calls back when the whole screen is closing. Then there is nothing left to go on with.
        Map.Play(what, () => { if (IsQueuedForDeletion()) return; Veil(false); Refresh(); then(); }); if (Map.Playing) Veil(true);
    }
    void Veil(bool on)
    {
        veil?.Kill(); veil = CreateTween(); layer.Visible = !curtain; veil.TweenProperty(layer, "modulate:a", on ? 0f : 1f, on ? .15f : .25f); if (on) veil.TweenCallback(Callable.From(layer.Hide));
    }
    Tween? veil;

    /// <summary>Hands in the orders. The rest follows at once, or as soon as the other Houses have decided.</summary>
    public async void EndTurn()
    {
        if (V.Over || modal.Visible || Guide?.Hasty == true) return; CloseWindow();
        if (folded != null && Waiting != null) { Say("ui_refuse", 5); NextDecision(); return; }
        if (inside || Map.Diving >= 0) { LeaveCity(EndTurn); return; }
        Say("", 20); Unsay(); Sfx.Play("ui_seal"); var before = Match.HumanSeats; bool all;
        try { var turn = Match.Submit(Seat, Orders.ToList()); if (Deciding = !turn.IsCompleted) Attend(); all = await turn; } catch (OperationCanceledException) { return; } catch { CloseModal(); throw; } finally { Deciding = false; }
        if (!all) { done.Add(Seat); int next = before.First(s => !done.Contains(s)); Dialogs.Handover(this, next, () => BeginTurn(next)); return; }
        done.Clear(); Map.Retold = false; var humans = Match.HumanSeats; var now = Match.View(Seat);
        // Whoever has lost everything first sees how, and only then how it ended without them.
        if (Match.Fall is { } fall)
        {
            CloseModal(); (V, Selected) = (fall, -1); Orders.Clear(); Map.View = V; ShowMap(); var lost = new Queue<int>(before); Replay(V.Happenings, Down); return;
            void Down() { if (lost.TryDequeue(out int f)) Dialogs.Fallen(this, f, Down, before.Count > 1, lost.Count == 0); else BeginTurn(Best(now, humans)); }
        }
        if (now.Over) { BeginTurn(Best(now, humans)); return; }
        // Someone who falls hears of it, and never gets to see the screen of the next player.
        var fallen = new Queue<int>(before.Except(humans)); Next();
        void Next() { if (fallen.TryDequeue(out int f)) Dialogs.Fallen(this, f, Next); else if (humans.Count > 1 || humans[0] != Seat) Dialogs.Handover(this, humans[0], () => BeginTurn(humans[0])); else BeginTurn(Seat); }
    }
    /// <summary>The orders are given, and the other Houses still think about theirs. Until the turn goes on, nothing can be touched.</summary>
    public bool Deciding { get; private set; }
    void Attend() { Map.Hush(); modal.Visible = true; Untip(); modal.Add(new WaitSign(this)); }
    /// <summary>The result is for everyone at the table, so it is shown from the side of whoever did best among them.</summary>
    static int Best(PlayerView v, IReadOnlyList<int> humans) => humans.Contains(v.Winner) ? v.Winner : humans.MaxBy(s => v.Scores[s]);
    Decision? Waiting => V.Me.Decisions.FirstOrDefault(d => Orders.All(o => o.Kind != OrderKind.Answer || o.Decision != d.Id));
    /// <summary>Asks the next open question of this turn, if there is one.</summary>
    public void NextDecision()
    {
        Unfold(); if (!V.Over && Waiting is { } d) Dialogs.Decide(this, d); else if (Busy) { CloseModal(); Refresh(); }
    }

    // ------------------------------------------------------------ selection and orders

    /// <summary>Selects a province, or nothing with -1. With focus the map also turns to it.</summary>
    public void Select(int region, bool focus = false)
    {
        if (region != Selected && !Map.Playing) SaySelect(region); Selected = region; if (focus && region >= 0 && region != City) { if (inside) LeaveCity(() => Map.Focus(region)); else Map.Focus(region); }
        // No other panel cares which province is chosen, and a click must not cost more than it has to.
        ShowMap(); if (Map.Playing) return; Get<SidePanel>().Refresh(); Get<HudWorlds>().Picked(); Get<HudPath>().Refresh(); if (inside) city.Refresh(V, Orders); if (window != null) FillWindow();
    }
    public string? Why(Order o) => Checker.Problem(V, Orders, o) ?? Checker.Signing(V, Orders, o);
    /// <summary>Gives an order. Whoever accepts a truce takes back what was planned against that House, because those legions would only turn around on the way.</summary>
    public void Give(Order o) { if (Why(o) != null) return; if (o.Kind != OrderKind.Answer) Say(SoundOf(o), WeightOf(o)); Orders.Add(o); foreach (var x in Ended(o)) Orders.Remove(x); Refresh(); }
    /// <summary>The planned orders that this one brings to nothing.</summary>
    public List<Order> Ended(Order o) { List<Order> all = [.. Orders, o]; return o.Kind == OrderKind.Answer ? Orders.FindAll(x => Checker.Signing(V, all, x) != null) : []; }
    public void Cancel(Order o) { Say("ui_undo", 2); Drop([o]); Refresh(); }
    /// <summary>Taking one order back can make a later one impossible, so the rest is checked again.</summary>
    void Drop(IReadOnlyList<Order> some) { var rest = Orders.ToList(); foreach (var o in some) rest.Remove(o); Orders.Clear(); foreach (var x in rest) if (Why(x) == null) Orders.Add(x); }
    /// <summary>Plans everything that a proposal asks for, and takes back what has to give way for it. Afterwards these are orders like all others. Returns why it cannot be done, and then nothing has changed.</summary>
    string? Plan(Proposal p)
    {
        if (p.Problem != null) return p.Problem; var was = Orders.ToList(); if (p.Instead.Count > 0) Drop(p.Instead);
        foreach (var o in p.Orders) { if (Why(o) is { } problem) { Orders.Clear(); Orders.AddRange(was); return problem; } Orders.Add(o); foreach (var x in Ended(o)) Orders.Remove(x); }
        return null;
    }
    public string? Hurdle(Proposal p) { var was = Orders.ToList(); var problem = Plan(p); Orders.Clear(); Orders.AddRange(was); return problem; }
    public void Follow(Proposal p) { if (p.Orders.Count == 0 || Plan(p) != null) return; var o = p.Orders.MaxBy(WeightOf)!; Say(SoundOf(o), WeightOf(o)); Refresh(); }

    void ShowMap() { Map.View = V; Map.Orders = Orders; Map.Selected = Selected; Map.Refresh(); }
    public void Refresh()
    {
        Hud.Forget(); ShowMap(); if (Map.Playing) return;
        foreach (var p in panels) p.Refresh(); Room(); if (inside) city.Refresh(V, Orders);
        if (window != null) FillWindow(); Politico.Again();
    }

    // ------------------------------------------------------------ windows and dialogs

    public GameWindow? Window => window;
    public void Toggle(GameWindow w) { if (window?.GetType() == w.GetType()) CloseWindow(); else Open(w); }
    public void Open(GameWindow w)
    {
        CloseModal(); window = w; w.Game = this; modal.Visible = true; Untip(); if (w.Full) { Say("", 1); FullWindow(w); return; } Say("ui_open", 1); Still();
        var shade = modal.Add(new ColorRect { Color = new(0, 0, 0, .66f) }).Fill(); shade.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) CloseWindow(); };
        centre = modal.Add(new CenterContainer { MouseFilter = MouseFilterEnum.Ignore }).Fill(); var frame = windowFrame = centre.Add(new PanelContainer()); FitWindow(); frame.AddThemeStyleboxOverride("panel", Kit.Slab(1));
        var col = frame.Add(Kit.Col(0)); purse = Dialogs.Lintel(col, w.Icon, w.Title, CloseWindow, Aside > 0 ? "" : w.Note);
        windowScroll = col.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Grow(true, true); windowBody = windowScroll.Add(Kit.Pad(28, 18, 28, 24)).Grow(true, true); col.Appear(); Windows();
    }
    /// <summary>A window that is a screen of its own. Once it has faded in, neither the map nor the panels are drawn below it.</summary>
    void FullWindow(GameWindow w)
    {
        modal.Add(new ColorRect { Color = Ui.Space }).Fill(); windowFrame = null; centre = windowBody = modal.Add(new MarginContainer { MouseFilter = MouseFilterEnum.Ignore }).Fill(); FitWindow(); modal.Appear(.18f); Windows(); var t = modal.CreateTween(); t.TweenInterval(.2f); t.TweenCallback(Callable.From(() => { if (window == w) Curtain(); }));
    }
    /// <summary>A window never sticks out of the screen, also when the screen shrinks while it is open.</summary>
    void FitWindow() { if (window == null) return; if (window.Full) { centre!.OffsetLeft = Aside; return; } windowFrame!.CustomMinimumSize = new(Math.Min(window.Size.X, Size.X - Aside - 40), Math.Min(window.Size.Y, Size.Y - 40)); centre!.OffsetLeft = Aside; }
    /// <summary>What is left to spend, in the title bar of every window where something can be bought.</summary>
    void Purse()
    {
        purse!.Clear(); if (!window!.Spends || V.Over) return; var left = Checker.Left(V, Orders);
        foreach (var (icon, n, name) in new[] { ("credits", left.Credits, "credits"), ("helium", left.Helium, "helium-3"), ("influence", left.Influence, "influence"), ("command", left.Command, left.Command == 1 ? "command" : "commands") }) 
        {
            if (purse!.GetChildCount() > 0) purse.Add(new ColorRect { Color = Ui.Faint }.Quiet()).Min(1, 26).Mid(); var x = purse.Add(Kit.Row(7)); x.Add(Kit.Icon(icon, 20)); x.Add(Kit.Label($"{Math.Floor(n + 1e-6):0}", 22, Ui.Text, Ui.CondBold)); x.Add(Kit.Label(name, 15, Ui.Dim, Ui.Cond));
        }
    }
    void FillWindow() { if (window!.Full) { window.Build(windowBody!); return; } Purse(); int y = windowScroll!.ScrollVertical; windowBody!.Clear(); window!.Build(windowBody!); var s = windowScroll; Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = y; }).CallDeferred(); }
    public void CloseWindow() { if (window == null) return; Say(window.Full ? "" : "ui_close", 0); CloseModal(); Windows(); }
    /// <summary>Another window is open now, or none. Of the panels only the bar at the top tells which, and nothing else has to be built again.</summary>
    void Windows() { if (Map.Playing) return; Get<HudTop>().Windows(); if (window != null) FillWindow(); }

    /// <summary>Shows a dialog that must be answered. Returns the column to fill.</summary>
    public VBoxContainer Dialog(int width, bool solid = false)
    {
        CloseModal(); Map.Hush(); if (solid) Curtain(); else Still(); modal.Visible = true; Untip(); modal.Add(new ColorRect { Color = solid ? Ui.Space : new(0, 0, 0, .7f) }).Fill();
        var card = modal.Add(new CenterContainer { MouseFilter = MouseFilterEnum.Ignore }).Fill().Add(new PanelContainer()).Min(width); card.AddThemeStyleboxOverride("panel", Kit.Slab(28)); return card.Add(Kit.Col(14)).Appear();
    }
    /// <summary>The tooltip of the button that opened a window would still come up over it while the pointer rests there. Godot only asks what lies under the pointer when it moves, so it is told that it did.</summary>
    void Untip() => Callable.From(() => { if (!IsInsideTree()) return; var view = GetViewport(); var at = view.GetMousePosition(); view.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true); }).CallDeferred();
    public void CloseModal() { window = null; windowBody = null; windowScroll = null; modal.Clear(); modal.Visible = false; layer.Modulate = Colors.White; if (curtain) { curtain = false; Map.Visible = !inside; layer.Visible = !Map.Playing; city.Cover(false); if (inside) Music.Hush("city", .5f); } }
    /// <summary>Behind a window only the planet stays, dark and far away. The words of the panels would stick out around it like dirt.</summary>
    void Still() { veil?.Kill(); layer.Modulate = new(1, 1, 1, 0); }   // after a replay the panels are still fading in when the first question comes
    /// <summary>Between two players nothing of the match is drawn at all. That keeps every secret, and it spares the graphics card a planet that nobody sees.</summary>
    void Curtain() { if (curtain) return; curtain = true; Map.Visible = layer.Visible = false; city.Cover(true); Music.Hush("city", 1); }
    bool curtain;
    public bool Busy => modal.Visible;
    /// <summary>Puts a picture behind the dialog that is open now, over the map. The map is not drawn any more once the picture has faded in.</summary>
    public void Backdrop(Control c, float fade = 0) { modal.Add(c).Fill(); modal.MoveChild(c, 1); if (fade > 0) { c.Appear(fade); var t = c.CreateTween(); t.TweenInterval(fade); t.TweenCallback(Callable.From(Curtain)); } }
    /// <summary>Folds the dialog away to a small bar over the map, so that the player can look around first. The bar leads back to it.</summary>
    public void Fold(string icon, Color tint, string text, string back, Action open)
    {
        Say("ui_fold", 3); CloseModal(); Unfold(); var bar = new PanelContainer(); bar.AddThemeStyleboxOverride("panel", Bar()); folded = layer.Add(bar);
        (bar.AnchorLeft, bar.AnchorRight, bar.AnchorTop, bar.AnchorBottom) = (.5f, .5f, 1, 1); bar.OffsetTop = bar.OffsetBottom = BarLine; bar.GrowHorizontal = GrowDirection.Both; bar.GrowVertical = GrowDirection.Begin;
        var row = bar.Add(Kit.Row(12)); row.Add(Kit.Badge(icon, tint, 34)); row.Add(Kit.Label(text, 17, Ui.Text, Ui.Medium)); row.Add(Kit.Button(back, () => { Unfold(); open(); }, look: Look.Primary)); bar.Appear();
    }
    /// <summary>The look of a small bar over the map, and the height at which it stands.</summary>
    public static StyleBox Bar() => Kit.Shared("folded", () => { var s = Kit.Slab(8); s.BorderColor = Ui.Accent; s.ContentMarginLeft = 12; s.ShadowSize = 12; return s; });
    public const int BarLine = -Edge * 3 - BottomHeight - 28;
    public void Unfold() { folded?.QueueFree(); folded = null; }
    /// <summary>Where that bar lies, so that nothing is put over it.</summary>
    public Rect2? Folded => folded is { } f && IsInstanceValid(f) ? f.GetGlobalRect() : null;

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        if (window != null) { if (k.Keycode == Key.Escape) CloseWindow(); else if (WindowFor(k.Keycode) is { } other) Toggle(other); else if (k.Keycode == Key.P && Politico.Here) Politico.Council(); else return; }
        else if (modal.Visible) return;
        else if (k.Keycode == Key.Escape) { if (inside || Map.Diving >= 0) LeaveCity(); else if (Selected >= 0) Select(-1); else if (!Map.Up()) Dialogs.Pause(this); }
        else if (k.Keycode == Key.Backspace) Rise();
        else if (k.Keycode is Key.Enter or Key.KpEnter) { if (GetViewport().GuiGetFocusOwner() is not BaseButton) EndTurn(); }
        else if (k.Keycode == Key.V) { if (inside) LeaveCity(); else EnterCity(Selected >= 0 ? Selected : Capital); }
        else if (k.Keycode == Key.Home && Capital >= 0) Select(Capital, true);
        else if (k.Keycode == Key.M && !inside) Unroll();
        else if (k.Keycode is Key.Key0 or Key.Kp0) Visit(null);
        else if (k.Keycode is >= Key.Key1 and <= Key.Key8 or >= Key.Kp1 and <= Key.Kp8) { int n = (int)(k.Keycode - (k.Keycode >= Key.Kp1 ? Key.Kp1 : Key.Key1)) + 1; foreach (var w in V.Worlds) if (Hud.KeyOf(V, w) == n) { Visit(w); break; } }
        else if (k.Keycode is Key.Q or Key.E or Key.Tab) Next(k.Keycode == Key.Q || k.ShiftPressed ? -1 : 1);
        else if (WindowFor(k.Keycode) is { } w) Toggle(w);
        else if (k.Keycode == Key.P) Politico.Council();
        else return;
        GetViewport().SetInputAsHandled();
    }
    /// <summary>Unrolls the globe on the screen into a flat map, or rolls it up again.</summary>
    public void Unroll() { if (!Map.Unrolls) return; Map.Flat = !Map.Flat; if (Guide == null) Settings.Flat = Map.Flat; Refresh(); }
    /// <summary>One level up: from the city to its world, and from there to the Solar System.</summary>
    public void Rise() { if (inside || Map.Diving >= 0) LeaveCity(); else Map.Up(); }
    /// <summary>Shows a world, or the Solar System. From a city it rises first.</summary>
    public void Visit(World? w) => LeaveCity(() => Map.ShowWorld(w));
    /// <summary>The next world on the chart.</summary>
    void Next(int way) { var all = Hud.Chart.Where(V.Worlds.Contains).ToList(); int at = Map.Current is { } w ? all.IndexOf(w) : way > 0 ? -1 : all.Count; Visit(all[(at + way + all.Count) % all.Count]); }
    /// <summary>The province that the player rules from: the first one of the House's home that is still theirs, or else the one with the most legions. -1 without land.</summary>
    public int Capital => Lore.HomeOf(V.Me.Id, V.Map)?.Cast<int?>().FirstOrDefault(r => V.IsMine(r!.Value)) ?? V.Mine.MaxBy(r => r.Troops ?? 0)?.Id ?? -1;
    static GameWindow? WindowFor(Key k) => k switch { Key.C => new CircleWindow(), Key.R => new RivalsWindow(), Key.F => new ReformsWindow(), Key.N => new NewsWindow(), _ => null };

    // ------------------------------------------------------------ words shared by the panels

    public static string Place(int r) => Lore.Regions[r].Name;
    public HouseId HouseOf(int seat) => seat == Seat ? V.Me.Id : V.Rival(seat)!.Id;
    public string HouseName(int seat) => "House " + Lore.Of(HouseOf(seat)).Name;
    /// <summary>"Yours", "House Falthe, a minor House", "The Rising" or a House name.</summary>
    public string OwnerName(int region) => V.Regions[region].Owner is var owner && owner == Seat ? "Yours" : owner switch { Region.Minor => Minor(region), Region.Rebels => "The Rising", _ => HouseName(owner) };
    /// <summary>Who holds a province that belongs to no great House, at the start of a line.</summary>
    public static string Minor(int region) => region switch { Lore.Citadel => "The Praetorian Guard", Lore.SouthernIce => "The clans of the ice", _ => Lore.Holder(region) + ", a minor House" };
    public string PersonName(int id) => V.Me.Everyone.Concat(V.Rivals.SelectMany(r => r.Circle)).FirstOrDefault(p => p.Id == id)?.Name ?? "someone";
    public string Describe(Order o) => o.Kind switch
    {
        OrderKind.Favor => $"Favor {o.Color}", OrderKind.Intimidate => $"Intimidate {o.Color}", OrderKind.SetQuota => $"{o.Quota} quota",
        OrderKind.Recruit when o.Key != "" => "A band of Obsidians", OrderKind.Recruit => $"+{o.Amount} {Lore.Where(o.Region)}", OrderKind.March => $"{Peril.Legions(o.Amount)}: {Place(o.From)} to {Lore.InText(o.Region)}",
        OrderKind.IronRain => $"{Peril.Legions(o.Amount)}: {Place(o.From)} onto {Lore.InText(o.Region)}", OrderKind.Build => $"{char.ToUpper(One(o.Works)[0])}{One(o.Works)[1..]} {Lore.Where(o.Region)}",
        OrderKind.Informants or OrderKind.Crackdown or OrderKind.Relief or OrderKind.Parley or OrderKind.Cruelty => $"{NameOf(o)} {Lore.Where(o.Region)}", OrderKind.Court => $"Court {Lore.Holder(o.Region)}",
        OrderKind.Appoint => $"{PersonName(o.Person)} as {o.Office}", OrderKind.Reward or OrderKind.Suborn => $"{NameOf(o)} {PersonName(o.Person)}",
        OrderKind.Duel => $"Challenge {HouseName(o.House)}{(o.Choice == Balance.ToAYield ? "" : " to the death")}{(o.Stances == "" ? "" : ": " + string.Join(", ", o.Stances.Select(Duels.Name)))}",
        OrderKind.DeclareWar when o.Choice == Balance.BreakTruce => $"Break the truce with {HouseName(o.House)}", OrderKind.DeclareWar => $"War on {HouseName(o.House)}", OrderKind.OfferTruce => $"Truce with {HouseName(o.House)}", OrderKind.Sell => $"Sell {o.Amount} helium-3: +{o.Amount * Balance.SellPrice(V.Me):0.#} credits next turn", OrderKind.Buy => $"Buy {o.Amount} helium-3 for next turn",
        OrderKind.Fleet => (o.House >= 0 ? $"Attack the fleet of {HouseName(o.House)}" : $"Fleet to {Lore.Of(o.World).InText}") + (o.Choice switch { Balance.Board => ", boarding", Balance.Speak => ", voices", _ => "" }),
        OrderKind.Triumph => $"Triumph {Lore.Where(o.Region)}", OrderKind.Docks => (DockRule)o.Choice switch { DockRule.Toll => "Take a toll at Phobos", DockRule.Closed => "Close the docks of Phobos", _ => "Open the docks of Phobos" }, OrderKind.Screens => o.Key switch { Balance.Buy => "Buy the channels", Balance.Bend => "Bend this turn's story", _ => "Black out the screens" },
        OrderKind.Reform => Lore.Reform(o.Key).Name, OrderKind.PressClaim => $"Claim {V.Prize}",
        OrderKind.Answer => V.Me.Decisions.Find(d => d.Id == o.Decision) is { } d ? DecideDialog.Worded(this, d).Options[o.Choice].Label : "Answer",
        OrderKind.Hostage => $"{PersonName(o.Person)} to {HouseName(o.House)}", OrderKind.SendHome => $"{(o.Choice == Balance.GuestDead ? "Kill" : "Send home")} {PersonName(o.Person)}", OrderKind.Truth => "The truth for the clans of the ice", _ => o.Kind.ToString(),
    };
    public static string Upper(string text) => char.ToUpperInvariant(text[0]) + text[1..];
    public static string One(Works w) => w switch { Works.Forts => "fort", Works.Mines => "mine", _ => "market" };
    /// <summary>The first lines of a tooltip about an order. The kind of order gets its own line unless the description already names it.</summary>
    public string About(Order o) => o.Kind is OrderKind.March or OrderKind.IronRain ? $"{NameOf(o)}\n{(o.Kind == OrderKind.IronRain ? "Launch" : V.IsMine(o.Region) ? "Move" : "Attack with")} {Peril.Legions(o.Amount)} from {Lore.InText(o.From)} {(o.Kind == OrderKind.IronRain ? "onto" : V.IsMine(o.Region) ? "to" : "against")} {Lore.InText(o.Region)}." : Describe(o) is var d && d.StartsWith(NameOf(o)) ? d : $"{NameOf(o)}\n{d}";
    /// <summary>What an order is, for tooltips and headings.</summary>
    public string NameOf(Order o) => o.Kind switch
    {
        OrderKind.Recruit => o.Key == "" ? "Raise legions" : "Raise Obsidians", OrderKind.March => V.IsMine(o.Region) ? "Move legions" : "Attack", OrderKind.IronRain => "Iron Rain", OrderKind.Suborn => "Bribe", OrderKind.Duel => "Challenge", OrderKind.DeclareWar => o.Choice == Balance.BreakTruce ? "Break the truce" : "Declare war",
        OrderKind.OfferTruce => "Offer a truce", OrderKind.PressClaim => "Claim", OrderKind.SetQuota => "Mine quota", OrderKind.Answer => "Your answer",
        OrderKind.Cruelty => Balance.CrueltyOf(o.Key)?.Name ?? "Cruel means", OrderKind.Hostage => "Offer a guest", OrderKind.SendHome => o.Choice == Balance.GuestDead ? "Kill a guest" : "Send a guest home", OrderKind.Truth => "Tell the truth", OrderKind.Docks => "The docks", OrderKind.Screens => "The screens", _ => o.Kind.ToString(),
    };
    public string IconOf(Order o) => o.Kind switch
    {
        OrderKind.Favor => "favor", OrderKind.Intimidate => "intimidate", OrderKind.SetQuota => "quota", OrderKind.Recruit => o.Key == "obsidians" ? "warband" : "recruit", OrderKind.March => V.IsMine(o.Region) ? "march" : "attack", OrderKind.IronRain => "rain",
        OrderKind.Build => o.Works switch { Works.Forts => "fort", Works.Mines => "mine", _ => "market" }, OrderKind.Informants => "informants", OrderKind.Crackdown => "crackdown", OrderKind.Relief => "relief", OrderKind.Court => "court", OrderKind.Parley => "parley",
        OrderKind.Appoint => "appoint", OrderKind.Reward => "reward", OrderKind.Suborn => "bribe", OrderKind.Duel => "duel", OrderKind.DeclareWar => "war", OrderKind.OfferTruce => "truce", OrderKind.Sell => "sell", OrderKind.Buy => "buy", OrderKind.Fleet => o.House < 0 ? "ship" : Meeting(o.Choice), OrderKind.Reform => "law_" + o.Key, OrderKind.PressClaim => "claim",
        OrderKind.Cruelty => o.Key, OrderKind.Hostage => "guest", OrderKind.SendHome => o.Choice == Balance.GuestDead ? "guest_dead" : "guest_home", OrderKind.Truth => "truth", OrderKind.Triumph => "triumph", OrderKind.Docks => Docks((DockRule)o.Choice), OrderKind.Screens => Screens(o.Key), _ => "check",
    };
    /// <summary>The cruel means, the ways to meet a fleet, the rules for the docks and the orders about the screens. Each has a sign of its own.</summary>
    public static string Means(string key) => Balance.CrueltyOf(key) != null ? key : "cruelty";
    public static string Meeting(int way) => way switch { Balance.Board => "boarding", Balance.Speak => "voices", _ => "shelling" };
    public static string Docks(DockRule rule) => rule switch { DockRule.Toll => "dock_toll", DockRule.Closed => "dock_closed", _ => "dock" };
    public static string Screens(string key) => key switch { Balance.Buy => "screens_buy", Balance.Bend => "screens_bend", Balance.Black => "screens_black", _ => "screens" };
    public static (string Icon, Color Tone) Tone(NewsKind k) => k switch
    {
        NewsKind.Good => ("good", Ui.Good), NewsKind.Bad => ("bad", Ui.Bad), NewsKind.War => ("attack", new Color("ff9a5c")), NewsKind.Rising => ("rising", Ui.RebelRed.Lightened(.25f)), NewsKind.Politics => ("influence", Ui.Warn), _ => ("informants", Ui.Dim),
    };

    /// <summary>Whoever gives counsel to this player, and the card on which they speak up.</summary>
    public Adviser Politico { get; private set; } = null!; public CounselCard Card { get; private set; } = null!;

    // ------------------------------------------------------------ the tutorial

    /// <summary>Leads through the tutorial match. There is none in any other match.</summary>
    public Guide? Guide { get; private set; }
    /// <summary>Whether the steward leaves his notes in this match. The menu can switch them off and on again.</summary>
    public bool Notes { get; private set; }
    /// <summary>What the guide needs on the left side of a window for itself.</summary>
    public int Aside { get; set { field = value; FitWindow(); } }
    /// <summary>Reads the match again after the tutorial has prepared something in it.</summary>
    public void Reload() { V = Match.View(Seat); var plans = Orders.ToList(); Orders.Clear(); foreach (var o in plans) if (Why(o) == null) Orders.Add(o); Refresh(); }
    Control? centre;
}
