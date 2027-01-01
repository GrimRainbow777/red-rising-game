using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The city of a province, seen from close by. It lies over the map while it is open and draws its own 3D world.
/// GameScreen opens it when the dive of the map has reached the clouds, and the map rises again after Left.
/// </summary>
public partial class CityStage : Control
{
    /// <summary>The player wants to go back up. The city has hidden itself behind clouds by then.</summary>
    public event Action? Left;
    public int Region { get; private set; } = -1;
    /// <summary>The part of this control that no panel covers.</summary>
    public Rect2 Clear { get; set; }

    SubViewport view = null!; TextureRect screen = null!; ColorRect clouds = null!; CityHud hud = null!; readonly ShaderMaterial mist = new(); CityScene? city; CityCamera? cam; Task? work; IEnumerator<string>? steps; PlayerView seen = null!;
    float cover, rush, clock, arrive = -1; double now, begun; bool leaving, raised; public static bool Fast4Test, Still4Test; public bool Ready4Test => arrive >= 1; public string State4Test => city?.Field == null ? "no city" : $"{city.Times4Test}{city.Field.Shown} models, {city.Field.Triangles} triangles of models, {city.Life.Shown} movers, {city.Life.Triangles} of theirs";

    /// <summary>What the graphics card has to do for one picture of the city.</summary>
    public async Task<string> Cost4Test()
    {
        var id = view.GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(id, true); var all = new List<double>(); for (int i = 0; i < 40; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (i > 9) all.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(id)); } RenderingServer.ViewportSetMeasureRenderTime(id, false);
        int Of(RenderingServer.ViewportRenderInfoType t, RenderingServer.ViewportRenderInfo i) => RenderingServer.ViewportGetRenderInfo(id, t, i); const RenderingServer.ViewportRenderInfo tris = RenderingServer.ViewportRenderInfo.PrimitivesInFrame, calls = RenderingServer.ViewportRenderInfo.DrawCallsInFrame;
        return $"{Of(RenderingServer.ViewportRenderInfoType.Visible, tris)} triangles in {Of(RenderingServer.ViewportRenderInfoType.Visible, calls)} calls, {Of(RenderingServer.ViewportRenderInfoType.Shadow, tris)} for shadows, middle {all.Order().ElementAt(all.Count / 2):0.00} ms on the card";
    }

    public override void _Ready()
    {
        view = this.Add(new SubViewport { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = false }); screen = this.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = view.GetTexture() }.Quiet()).Fill();
        mist.Shader = GD.Load<Shader>("res://assets/shaders/town_clouds.gdshader"); hud = this.Add(new CityHud(this)).Fill(); clouds = this.Add(new ColorRect { Material = mist }.Quiet()).Fill(); mist.SetShaderParameter("noise", GD.Load<Texture2D>("res://assets/cityview/noise.png")); Resized += Fit; Settings.Changed += Smooth; Visible = false;
    }
    /// <summary>The city has the same number of pixels, smoothness and detail as the map, also when the player changes the graphics while looking at it.</summary>
    void Smooth() { var root = GetViewport(); Settings.Like(view, root); }
    void Fit()
    {
        // As many pixels as the window really has, not as many as the interface counts.
        scale = GetViewport().GetFinalTransform().Scale; var s = Size * scale; view.Size = new(Math.Max(8, (int)s.X), Math.Max(8, (int)s.Y)); mist.SetShaderParameter("aspect", Size.X / Math.Max(1, Size.Y));
    }

    // ------------------------------------------------------------ coming and going

    /// <summary>Starts to build a city before it is seen, in small steps. The dive of the map takes longer than that, so the city is ready when the clouds part.</summary>
    public void Prepare(PlayerView v, IReadOnlyList<Order> orders, int region)
    {
        Close(); Region = region; seen = v; Feast(v, orders); end.Clear(); leaving = open = false; arrive = -1; cover = 1; Fit(); Smooth();
        var (lit, shade, kind) = CloudCover.Look(region); if (kind == 2) lit = shade.Lerp(lit, .3f); mist.SetShaderParameter("light", lit); mist.SetShaderParameter("dark", shade); mist.SetShaderParameter("cover", 1f);
        var made = city = new CityScene { Facts = CityState.Facts.Of(v, orders, region), Turn = v.Turn }; bool low = Settings.LowGraphics; Warm(); warm?.Dive(true); work = Behind.Run(() => made.Prepare(region, low));
    }
    /// <summary>Behind something that covers the whole screen the city is not drawn, but it stays where it is.</summary>
    public void Cover(bool on) { covered = on; sound.Cover(on); if (!open) return; Visible = !on; if (cam != null) view.RenderTargetUpdateMode = on ? SubViewport.UpdateMode.Disabled : SubViewport.UpdateMode.Always; }
    bool covered;
    /// <summary>Shows the city, which comes out of the clouds as soon as it is ready.</summary>
    public void Open(PlayerView v, IReadOnlyList<Order> orders, int region) { if (Region != region || city == null || open) Prepare(v, orders, region); else Refresh(v, orders); open = Visible = true; clouds.Visible = true; sound.Clouds(region); }
    readonly CitySound sound = new(); public CitySound Sound => sound; float feast;
    /// <summary>A Triumph rides through the city this turn (1), or it waits for one (.5).</summary>
    void Feast(PlayerView v, IReadOnlyList<Order> orders) => feast = orders.Any(o => o.Kind == OrderKind.Triumph && o.Region == Region) ? 1 : v.Me.TriumphAt == Region && v.Turn <= v.Me.TriumphUntil ? .5f : 0;
    bool open;
    /// <summary>Shows what the player has ordered or learned since. Called after every change, like the panels.</summary>
    public void Refresh(PlayerView v, IReadOnlyList<Order> orders)
    {
        seen = v; if (Region < 0 || city == null) return; Feast(v, orders); city.Facts = CityState.Facts.Of(v, orders, Region); if (cam != null && city.State.Show(city.Facts)) cam.Learn(city.Plan, city.State.Roofs); if (cam != null) hud.Set(city.Plan, v, Region);
    }
    /// <summary>Starts the way back up: clouds close in, then Left is raised.</summary>
    public void Leave() { if (Region < 0) return; if (!leaving && open) sound.Leave(); leaving = true; }
    /// <summary>Closes at once, for the end of a turn or of the screen.</summary>
    public void Close()
    {
        if (Region < 0) return; sound.Stop(.15f); Visible = open = raised = false; Region = -1; steps = null; view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; warm?.Dive(false); var old = city; city = null; cam?.QueueFree(); cam = null; LetGo(true); hud.Set(null, seen, -1);
        // The other thread may still be drawing up the plan. It is never left with half a city.
        if (work is { IsCompleted: false }) Behind.After(work, () => old?.CallDeferred(GodotObject.MethodName.Free)); else if (old?.IsInsideTree() == false) old.Free(); else old?.QueueFree(); work = null;
    }
    public override void _ExitTree() { Settings.Changed -= Smooth; Close(); }
    /// <summary>Lets go of the kit when the game ends. It stays from one match to the next: whoever reads it again while the engine still puts the old one away gets models that are half gone.</summary>
    public static void Drop() { if (Behind.Busy) return; early = null; drawn = default; WarTown.Drop(); CityParts.Drop(); }

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, .1f); now += dt; if (Region < 0) { if (quiet <= 4 && (quiet += dt) > 4) { early ??= Behind.Run(CityParts.Load); if (!CityWarm.Simple) Warm(); } return; } if (!Still4Test) clock += dt; rush += dt * (leaving ? -.35f : .22f + .5f * cover);
        if (work is { IsCompleted: true } && (!CityWarm.Simple || warm is not { Done: false }) && steps == null && !raised && cam == null && city != null) { if (work.Exception is { } e) { GD.PushError(e.GetBaseException().ToString()); bool was = open; Close(); if (was) Left?.Invoke(); return; } view.AddChild(city); steps = city.Raise().GetEnumerator(); }
        if (steps != null) { var w = System.Diagnostics.Stopwatch.StartNew(); while (w.ElapsedMilliseconds < (open ? 9 : 3)) { var one = w.Elapsed.TotalMilliseconds; bool more = steps.MoveNext(); one = w.Elapsed.TotalMilliseconds - one; if (one > 6) city!.Times4Test += $"{(more ? steps.Current : "end")} {one:0}, "; if (!more) { steps = null; raised = true; break; } } }
        if (open && raised) { raised = false; Begin(); }
        end.Step(frame = dt); if (cam != null) { if (Flying) { if (!Muffled()) Steer(dt); Hand(dt); } if (arrive < 1) { arrive = Math.Min(1, arrive + dt / 3.4f); Glide(arrive); } else Through(dt); cam.Follow(dt, arrive < 1 ? 9 : calm > 0 ? 2.4f : Quick, arrive < 1 || calm > 0); city!.Show(cam, dt, clock); if (!leaving) sound.Step(dt, city, cam, Stop, feast, !Muffled()); hud.Follow(cam, dt, leaving || arrive < .55f || next >= 0 ? 0 : 1, scale); }
        cover = leaving || next >= 0 ? cover + dt / .55f : cam != null ? Math.Max(0, cover - dt / 1.5f) : 1; near = MapGeo.Damp(near, end.Give, 10, dt); mist.SetShaderParameter("cover", Math.Clamp(Math.Max(cover, near * .34f), 0, 1)); mist.SetShaderParameter("rush", rush); clouds.Visible = cover > 0 || near > .02f;
        if (leaving && cover >= 1.05f) { leaving = false; cover = 1; Left?.Invoke(); }
    }
    /// <summary>The models of the kit are read while the player looks at the map, so that the first city does not take longer than the others.</summary>
    static Task? early; float quiet;
    CityWarm? warm; void Warm() { Smooth(); warm ??= CityWarm.First(view, Settings.LowGraphics); }
    static (int Region, Task<CityPlan>? Work) drawn;
    /// <summary>The plan of a city for the films, drawn in the background. Null until it is ready.</summary>
    public static CityPlan? Drawn(int region)
    {
        if (!Kit()) return null; if (drawn.Work is not { IsCompleted: false } && drawn.Region != region || drawn.Work == null) drawn = (region, Behind.Run(() => new CityPlan(region)));
        if (drawn.Work!.Exception is { } e) { GD.PushError(e.GetBaseException().ToString()); drawn = default; return null; } return drawn.Region == region && drawn.Work.IsCompleted ? drawn.Work.Result : null;
    }
    /// <summary>The films use the same models. This asks for them and says whether they are there.</summary>
    public static bool Kit() { early ??= Behind.Run(CityParts.Load); if (early.Exception is { } e) { GD.PushError(e.GetBaseException().ToString()); early = null; return false; } return early.IsCompleted; }
    void Begin() { cam = new CityCamera(); view.AddChild(cam); cam.Plan = city!.Plan; cam.Learn(city.Plan, city.State.Roofs); cam.Enter(city.Plan.Stops[0]); Stop = 0; next = -1; hud.Set(city.Plan, seen, Region); cam.Current = true; arrive = Fast4Test ? 1 : 0; begun = now; end.Clear(); near = 0; view.RenderTargetUpdateMode = covered ? SubViewport.UpdateMode.Disabled : SubViewport.UpdateMode.Always; Glide(arrive); cam.Snap(); if (Fast4Test) cover = 0; city.Rings = name => sound.Launch(); sound.Begin(); }
    /// <summary>The way down: out of the clouds from high up, turning a little, to the first view.</summary>
    void Glide(float t)
    {
        var s = city!.Plan.Stops[0]; bool under = city.Plan.Kind.Roofed; float e = 1 - MathF.Pow(1 - t, 3); cam!.Az = s.Az - 38 * (1 - e); cam.Down = Mathf.Lerp(under ? 40 : 58, s.Down, e); cam.Away = s.Away * Mathf.Lerp(under ? 1.2f : 2.3f, 1, e); cam.On = s.On; cam.Touch();
    }

    // ------------------------------------------------------------ levels and other places of one city

    /// <summary>The place in the city where the camera is, as a number in the list of the plan.</summary>
    public int Stop { get; private set; } public int Room => cam?.At.Room ?? 0; int next = -1; float calm;
    public void Go(int stop)
    {
        if (!Flying || stop < 0 || stop >= city!.Plan.Stops.Count) return; arrive = 1; LetGo(true); hud.Gone(); stood = mouse; if (city.Plan.Stops[stop].Room != cam!.At.Room) { next = stop; sound.Go(true, 0); return; }
        Stop = stop; var s = city.Plan.Stops[stop]; sound.Go(false, cam.On.DistanceTo(s.On)); cam.Enter(s); cam.Let(); (cam.On, cam.Down, cam.Away) = (s.On, s.Down, s.Away); cam.Az += Mathf.Wrap(s.Az - cam.Az, -180, 180); calm = 2.2f; hud.Lit();
    }
    /// <summary>Changes the place when the mist has closed.</summary>
    void Through(float dt)
    {
        calm = Math.Max(0, calm - dt); if (next < 0 || cover < 1.02f) return; cover = 1; Jump(next);
    }
    void Jump(int to)
    {
        Stop = to; next = -1; var s = city!.Plan.Stops[Stop]; city.Under(s.Look); cam!.Enter(s); cam.Jump(s.Az, s.Down, s.Away, s.On); hud.Lit();
    }
    /// <summary>Page up and page down go from one place of a city to the next. Plus and minus are notches of the wheel, around the middle. Q and E turn the view here instead of going to another world, see Steer.</summary>
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (!open || !Visible || Muffled() || e is not InputEventKey { Pressed: true } k) return; if (k.Keycode is Key.Q or Key.E) { AcceptEvent(); return; } if (!Flying) return;
        if (k.Keycode is Key.Pageup or Key.Pagedown && city!.Plan.Stops.Count > 1) Go(Stop + (k.Keycode == Key.Pageup ? -1 : 1)); else if (More(k.Keycode) || Less(k.Keycode)) { if (!k.Echo) { Zoom(More(k.Keycode) ? 1 : -1, null); pushed = 0; } } else return; AcceptEvent();
    }
    static bool More(Key k) => k is Key.Plus or Key.Equal or Key.KpAdd; static bool Less(Key k) => k is Key.Minus or Key.KpSubtract;

    // ------------------------------------------------------------ the mouse

    // Left holds the ground, right and middle turn the view. The button that was pressed last counts, and the one before it goes on when that is let go.
    enum Grip { None, Hold, Turn } Grip grip, rolls; readonly List<MouseButton> down = []; bool dragged, spent, moved; Vector2 mouse, pressed, at, scale = Vector2.One; Vector2? stood; Throw thrown; double vx, vy; Border end; float near, pushed, frame;
    /// <summary>How fast the camera goes to where the wheel and the keys want it.</summary>
    const float Quick = 10;
    /// <summary>A dialog lies over the city, which stays in sight and only steps back a little.</summary>
    public Func<bool> Muffled { private get; set; } = () => false;
    bool Flying => cam != null && !leaving && next < 0;
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion { Device: < 0 }) return;   // Godot makes one up without any button whenever something changes under the pointer
        if (e is InputEventMouse p && p.Position != mouse) (mouse, moved) = (p.Position, true);
        if (e is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } up) { Release(up.ButtonIndex); AcceptEvent(); return; }
        // Nobody has to wait for a city that they did not want to see.
        if (cam == null && Region >= 0 && !leaving && e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } w) { if (w.ButtonIndex == MouseButton.WheelDown != Settings.Backwards && end.Push(-1, w.Factor > 0 ? w.Factor : 1)) Leave(); AcceptEvent(); return; }
        if (!Flying) return; switch (e)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } b: Press(b.ButtonIndex); break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } b: Wheel((b.ButtonIndex == MouseButton.WheelUp ? 1 : -1) * (b.Factor > 0 ? b.Factor : 1)); break;
            case InputEventMagnifyGesture g: Zoom(MathF.Log(Math.Max(g.Factor, .1f)) / Notch, mouse); break; case InputEventPanGesture g: Wheel(-g.Delta.Y * .3f); break;
            case InputEventMouseMotion m:
                var held = MouseButtonMask.Left | MouseButtonMask.Right | MouseButtonMask.Middle; if (grip == Grip.None) { if ((m.ButtonMask & held) == 0) Hover(); break; } if ((m.ButtonMask & held) == 0) { LetGo(true); break; }   // the button was let go where nobody could see it
                if (!dragged && mouse.DistanceTo(pressed) >= 5) { dragged = true; Take(); } break;
            default: return;
        }
        AcceptEvent();
    }
    static Grip Of(MouseButton b) => b == MouseButton.Left ? Grip.Hold : Grip.Turn;
    /// <summary>A press alone changes nothing. It only stops what still rolls on, and then it is no click.</summary>
    void Press(MouseButton b) { spent = down.Count > 0 || rolls != Grip.None; down.Remove(b); down.Add(b); Still(); grip = Of(b); pressed = mouse; if (dragged) Take(); }
    void Release(MouseButton b)
    {
        if (!down.Remove(b)) return; if (down.Count > 0) { grip = Of(down[^1]); pressed = mouse; if (dragged) Take(); return; }
        bool click = !dragged && !spent && b == MouseButton.Left && Flying; var was = grip; if (dragged && Settings.Rolls && Flying) { if (mouse != at) thrown.Note(now + frame, mouse.X, mouse.Y, true); (vx, vy) = thrown.Speed(now + frame, 1, 160, was == Grip.Hold ? 1400 : 900); if (vx != 0 || vy != 0) rolls = was; } LetGo(); if (click) { Own(); Point(mouse); hud.Click(); }
    }
    /// <summary>Nothing is held any more. What was thrown rolls on, unless everything has to stop.</summary>
    void LetGo(bool still = false) { if (still) Still(); if (dragged) { stood = mouse; MouseDefaultCursorShape = CursorShape.Arrow; if (rolls != Grip.Hold) cam?.Let(); } down.Clear(); grip = Grip.None; dragged = spent = false; }
    void Still() { if (rolls == Grip.Hold) cam?.Let(); rolls = Grip.None; vx = vy = 0; }
    /// <summary>A drag begins, or goes on with another button.</summary>
    void Take() { Own(); hud.Gone(); at = pressed; cam!.Let(); if (grip == Grip.Hold) cam.Take(In(at)); thrown.Clear(now, at.X, at.Y); MouseDefaultCursorShape = grip == Grip.Hold ? CursorShape.Drag : CursorShape.Move; }
    /// <summary>The camera belongs to the player now. The arrival, or the way to another place of the city, comes to rest softly.</summary>
    void Own() { if (arrive < 1) { arrive = 1; cam!.Halt(9 / Quick); } else if (calm > 0) cam!.Halt(2.4f / Quick); calm = 0; cam!.Touch(true); stood = mouse; }
    /// <summary>Moves the ground or the view as far as the hand has moved since the last picture, and lets it roll on afterwards.</summary>
    void Hand(float dt)
    {
        var to = at; if (dragged) { thrown.Note(now, mouse.X, mouse.Y, moved); moved = false; to = mouse; } else if (rolls != Grip.None) { double x = at.X, y = at.Y; Throw.Roll(ref x, ref y, ref vx, ref vy, dt, 1); to = new((float)x, (float)y); } else { if (grip != Grip.None) cam!.Touch(); return; }
        if ((dragged ? grip : rolls) == Grip.Hold) cam!.Pull(In(to), dragged ? 1e6f : Pace * 3 * dt); else { var by = (to - at) * (Settings.Mirrored ? -1 : 1); cam!.Turn(by.X * .22f, by.Y * .16f); } at = to; if (!dragged && (vx == 0 && vy == 0 || cam.Stuck)) Still();
    }
    /// <summary>A place in this control for the camera, see CityCamera.See.</summary>
    Vector2 In(Vector2 p) => new((p.X / Size.X * 2 - 1) * view.Size.X / view.Size.Y, 1 - p.Y / Size.Y * 2);
    /// <summary>Nothing lights up because the city has moved below the pointer, only after the pointer itself has moved.</summary>
    void Hover() { cam!.Touch(); if (stood is { } s && mouse.DistanceTo(s) < 4) return; stood = null; Point(mouse); }

    // ------------------------------------------------------------ nearer and farther

    const float Notch = .17f;
    /// <summary>The wheel goes towards the place under the pointer. Whoever comes down to a city with it may still be turning it, and that does not count.</summary>
    void Wheel(float notches) { if (now - begun > .2) Zoom(Settings.Backwards ? -notches : notches, mouse); }
    /// <summary>Out past the widest view, after the two notches of the border, it leaves the city. Without a pointer it goes around the middle.</summary>
    void Zoom(float notches, Vector2? to, bool push = true)
    {
        Own(); hud.Gone(); Still(); if (notches < 0 && cam!.Away >= cam.Widest * .985f) { if (!push) return; Sfx.Play("map_zoom", -5, .8f, gap: .07f); if (end.Push(-1, -notches)) Leave(); return; }
        end.Clear(); cam!.Notches(notches * Settings.Wheel * Notch); if (to is { } p) cam.Aim(In(p)); else if (grip != Grip.Hold) cam.Let();
    }
    /// <summary>For the words of the people: who is out there, and the time that moves them.</summary>
    public CityLife? Life => cam == null ? null : city?.Life; public float Clock => clock; public CityCamera? Eye => cam;
    /// <summary>The weather and the hour outside, or null in caverns and halls, where nobody sees the sky.</summary>
    public (Weather? Kind, float Hour)? Air => cam == null || city is not { Sky: { } s } || cam.At.Hall || (cam.At.Look ?? city.Plan.Look).Under && !city.Weather.Below ? null : (city.Weather.Called, s.Hour);
    void Point(Vector2 at) => hud.Point(at, Ground(at), (cam!.ProjectRayOrigin(at * scale), cam.ProjectRayNormal(at * scale)));
    /// <summary>The land or floor under a point of the picture.</summary>
    Vector3? Ground(Vector2 at)
    {
        var from = cam!.ProjectRayOrigin(at * scale); var d = cam.ProjectRayNormal(at * scale); float step = Math.Max(1.5f, cam.Away * .012f); for (float t = 2; t < cam.Away * 4 + 300; t += step) { var q = from + d * t; if (q.Y < cam.Floor(new(q.X, q.Z))) return q; } return null;
    }
    /// <summary>Meters in a second for the keys.</summary>
    float Pace => Math.Clamp(cam!.Away * .75f, 9, 700);
    /// <summary>WASD and the arrow keys move over the city while no dialog has the keyboard, Q and E turn the view, and plus and minus go on for as long as they are held.</summary>
    void Steer(float dt)
    {
        float far = cam!.Widest * (1 + .07f * end.Give); if (arrive >= 1 && (end.Give > 0 || cam.Away > far)) cam.Away = Math.Max(far, MapGeo.Damp(cam.Away, far, 4, dt));
        if (GetViewport().GuiGetFocusOwner() is LineEdit || Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Alt) || !Input.IsAnythingPressed()) return; float On(Key a, Key b) => Input.IsKeyPressed(a) || Input.IsKeyPressed(b) ? 1 : 0;
        var way = new Vector2(On(Key.D, Key.Right) - On(Key.A, Key.Left), On(Key.W, Key.Up) - On(Key.S, Key.Down)); float turn = On(Key.E, Key.E) - On(Key.Q, Key.Q), zoom = On(Key.Plus, Key.Equal) + On(Key.KpAdd, Key.KpAdd) - On(Key.Minus, Key.KpSubtract); if (zoom != 0 && (pushed += dt) > .3f) Zoom(Math.Sign(zoom) * 7 * dt, null, false); if (way == default && turn == 0) return;
        Own(); hud.Gone(); if (turn != 0 && grip != Grip.Hold) cam!.Let(); cam!.Az += turn * 90 * dt; if (way == default || grip == Grip.Hold && dragged) return; Still(); var (right, ahead) = cam.Axes; way = way.LimitLength(1) * Pace * dt; cam.Move(right * way.X + ahead * way.Y);
    }
    public override void _Notification(int what) { if (what == NotificationMouseExit && hud != null) hud.Gone(); }

    public void View4Test(float az, float down, float away, float x, float z) { arrive = 1; cover = 0; cam!.Jump(az, down, away, new(x, z)); }
#if DEBUG
    public bool Leaving4Test { get => leaving; set => leaving = value; } public bool Rests4Test => stood != null; public void Arrive4Test() { cam!.QueueFree(); bool fast = Fast4Test; Fast4Test = false; Begin(); Fast4Test = fast; }
    /// <summary>Keeps one picture of the city on the screen and draws it no more, so that the words over it can be looked at again and again. It may also come from a file.</summary>
    public void Freeze4Test(Image? picture) { Still4Test = picture != null; screen.Texture = picture == null ? view.GetTexture() : ImageTexture.CreateFromImage(picture); view.RenderTargetUpdateMode = picture == null ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; }
    public Image View4Test() => view.GetTexture().GetImage();
    public SubViewport Picture4Test => view; public CityCamera? Cam4Test => cam; public CityScene? City4Test => cam == null ? null : city;
    public List<Thing> Things4Test(string piece) => [.. city!.State.Things4Test(piece), .. city.Plan.Things.GetValueOrDefault(piece, [])];
#endif
    public void Facts4Test(Func<CityState.Facts, CityState.Facts> change) { if (city!.State.Show(change(city.State.Now))) cam!.Learn(city.Plan, city.State.Roofs); }
    public void Hour4Test(float h) => city!.Sky.Hour = h; public void Weather4Test(Weather w) => city!.Weather.Hold(w); public void Stop4Test(int n) { arrive = 1; cover = 0; Jump(n); }
    public CityPlan? Plan4Test => city?.Plan;
    public string Check4Test => city == null ? "" : $"{city.Life.Check4Test(city.Plan)}; weather {city.Weather.State4Test}";
    public string People4Test => city == null ? "" : $"{city.Life.Shown} copies move, {city.Life.Triangles} triangles";
    public void Watch4Test(string name, int n, float down, float away, float turn) { Vector3 to = Vector3.Back; cam!.Watch4Test = n < 0 ? null : () => city?.Life.Find4Test(name, n, clock) is { } f ? (f.At, to = f.Toward.LengthSquared() > .1f ? f.Toward : to) : null; if (city!.Life.Find4Test(name, n, clock) is { } at) cam.Jump(turn, down, away, new(at.At.X, at.At.Z)); else GD.Print($"city watch: no {name} {n}"); }
}
