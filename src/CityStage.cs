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
    float cover, rush, clock, arrive = -1; bool leaving, raised; public static bool Fast4Test, Still4Test; public bool Ready4Test => arrive >= 1; public string State4Test => city?.Field == null ? "no city" : $"{city.Times4Test}{city.Field.Shown} models, {city.Field.Triangles} triangles of models, {city.Life.Shown} movers, {city.Life.Triangles} of theirs";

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
        Close(); Region = region; seen = v; Feast(v, orders); leaving = open = false; arrive = -1; cover = 1; Fit(); Smooth();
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
        if (Region < 0) return; sound.Stop(.15f); Visible = open = raised = false; Region = -1; steps = null; view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; warm?.Dive(false); var old = city; city = null; cam?.QueueFree(); cam = null; grip = Grip.None; hud.Set(null, seen, -1);
        // The other thread may still be drawing up the plan. It is never left with half a city.
        if (work is { IsCompleted: false }) Behind.After(work, () => old?.CallDeferred(GodotObject.MethodName.Free)); else if (old?.IsInsideTree() == false) old.Free(); else old?.QueueFree(); work = null;
    }
    public override void _ExitTree() { Settings.Changed -= Smooth; Close(); }
    /// <summary>Lets go of the kit when the game ends. It stays from one match to the next: whoever reads it again while the engine still puts the old one away gets models that are half gone.</summary>
    public static void Drop() { if (Behind.Busy) return; early = null; drawn = default; WarTown.Drop(); CityParts.Drop(); }

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, .1f); if (Region < 0) { if (quiet <= 4 && (quiet += dt) > 4) { early ??= Behind.Run(CityParts.Load); if (!CityWarm.Simple) Warm(); } return; } if (!Still4Test) clock += dt; rush += dt * (leaving ? -.35f : .22f + .5f * cover);
        if (work is { IsCompleted: true } && (!CityWarm.Simple || warm is not { Done: false }) && steps == null && !raised && cam == null && city != null) { if (work.Exception is { } e) { GD.PushError(e.GetBaseException().ToString()); bool was = open; Close(); if (was) Left?.Invoke(); return; } view.AddChild(city); steps = city.Raise().GetEnumerator(); }
        if (steps != null) { var w = System.Diagnostics.Stopwatch.StartNew(); while (w.ElapsedMilliseconds < (open ? 9 : 3)) { var one = w.Elapsed.TotalMilliseconds; bool more = steps.MoveNext(); one = w.Elapsed.TotalMilliseconds - one; if (one > 6) city!.Times4Test += $"{(more ? steps.Current : "end")} {one:0}, "; if (!more) { steps = null; raised = true; break; } } }
        if (open && raised) { raised = false; Begin(); }
        if (cam != null) { if (arrive < 1) { arrive = Math.Min(1, arrive + dt / 3.4f); Glide(arrive); cam.Follow(dt, 9); } else { if (Flying && !Muffled()) Steer(dt); Through(dt); cam.Follow(dt, calm > 0 ? 2.4f : 7); } city!.Show(cam, dt, clock); if (!leaving) sound.Step(dt, city, cam, Stop, feast, !Muffled()); hud.Follow(cam, dt, leaving || arrive < .55f || next >= 0 ? 0 : 1, scale); }
        cover = leaving || next >= 0 ? cover + dt / .55f : cam != null ? Math.Max(0, cover - dt / 1.5f) : 1; mist.SetShaderParameter("cover", Math.Clamp(cover, 0, 1)); mist.SetShaderParameter("rush", rush); clouds.Visible = cover > 0;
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
    void Begin() { cam = new CityCamera(); view.AddChild(cam); cam.Plan = city!.Plan; cam.Learn(city.Plan, city.State.Roofs); cam.Enter(city.Plan.Stops[0]); Stop = 0; next = -1; hud.Set(city.Plan, seen, Region); cam.Current = true; arrive = Fast4Test ? 1 : 0; view.RenderTargetUpdateMode = covered ? SubViewport.UpdateMode.Disabled : SubViewport.UpdateMode.Always; Glide(arrive); cam.Snap(); if (Fast4Test) cover = 0; city.Rings = name => sound.Launch(); sound.Begin(); }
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
        if (!Flying || stop < 0 || stop >= city!.Plan.Stops.Count) return; hud.Gone(); cam!.Touch(); if (city.Plan.Stops[stop].Room != cam.At.Room) { next = stop; sound.Go(true, 0); return; }
        Stop = stop; var s = city.Plan.Stops[stop]; sound.Go(false, cam.On.DistanceTo(s.On)); cam.Enter(s); (cam.On, cam.Down, cam.Away) = (s.On, s.Down, s.Away); cam.Az += Mathf.Wrap(s.Az - cam.Az, -180, 180); calm = 2.2f; hud.Lit();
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
    /// <summary>Page up and page down go from one place of a city to the next.</summary>
    public override void _UnhandledKeyInput(InputEvent e) { if (Flying && !Muffled() && e is InputEventKey { Pressed: true, Keycode: Key.Pageup or Key.Pagedown } k && city!.Plan.Stops.Count > 1) { Go(Stop + (k.Keycode == Key.Pageup ? -1 : 1)); AcceptEvent(); } }

    // ------------------------------------------------------------ the mouse

    enum Grip { None, Turn, Move } Grip grip; bool dragged; Vector2 pressed, scale = Vector2.One;
    /// <summary>A dialog lies over the city, which stays in sight and only steps back a little.</summary>
    public Func<bool> Muffled { private get; set; } = () => false;
    bool Flying => cam != null && arrive >= 1 && !leaving && next < 0;
    public override void _GuiInput(InputEvent e)
    {
        if (!Flying) return; switch (e)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } b: grip = b.ButtonIndex == MouseButton.Left ? Grip.Turn : Grip.Move; dragged = false; pressed = b.Position; cam!.Touch(); break;
            case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } b: if (!dragged && grip == Grip.Turn) { Point(b.Position); hud.Click(); } grip = Grip.None; break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } b: Zoom(Math.Max(b.Factor, .25f), b.Position); break; case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } b: Zoom(-Math.Max(b.Factor, .25f), b.Position); break;
            case InputEventMagnifyGesture g: Zoom(MathF.Log(Math.Max(g.Factor, .1f)) / Notch, g.Position); break; case InputEventPanGesture g: Zoom(-g.Delta.Y * .3f, g.Position); break;
            case InputEventMouseMotion m:
                if (grip == Grip.None) { Point(m.Position); return; } if (!dragged && m.Position.DistanceTo(pressed) < 5) return; if (!dragged) hud.Gone(); dragged = true; cam!.Touch();
                if (grip == Grip.Turn) { cam.Az += m.Relative.X * .22f; cam.Down += m.Relative.Y * .16f; } else { var (right, ahead) = cam.Axes; float k = Math.Max(cam.Away, 14) * 1.25f / Size.Y; cam.Move(right * -m.Relative.X * k + ahead * m.Relative.Y * k); } break;
            default: return;
        }
        AcceptEvent();
    }
    const float Notch = .17f;
    /// <summary>The wheel goes towards the place under the pointer. Out past the widest view it leaves the city.</summary>
    void Zoom(float steps, Vector2 at)
    {
        cam!.Touch(); hud.Gone(); float was = cam.Away; if (steps < 0 && was >= cam.Widest * .985f) { Leave(); return; }
        cam.Away = Math.Clamp(was * MathF.Exp(-steps * Notch), cam.Nearest, cam.Widest); if (steps > 0 && Ground(at) is { } g) { var to = new Vector2(g.X, g.Z) - cam.On; cam.Move((to * (1 - cam.Away / was)).LimitLength(was * .4f)); }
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
    /// <summary>WASD and the arrow keys move over the city while no dialog has the keyboard.</summary>
    void Steer(float dt)
    {
        if (GetViewport().GuiGetFocusOwner() is LineEdit || Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Alt) || !Input.IsAnythingPressed()) return; float On(Key a, Key b) => Input.IsKeyPressed(a) || Input.IsKeyPressed(b) ? 1 : 0;
        var way = new Vector2(On(Key.D, Key.Right) - On(Key.A, Key.Left), On(Key.W, Key.Up) - On(Key.S, Key.Down)); if (way == default) return; var (right, ahead) = cam!.Axes; way = way.LimitLength(1) * Math.Clamp(cam.Away * .75f, 9, 700) * dt; cam.Touch(); cam.Move(right * way.X + ahead * way.Y);
    }
    public override void _Notification(int what) { if (what == NotificationMouseExit && hud != null) hud.Gone(); }

    public void View4Test(float az, float down, float away, float x, float z) { arrive = 1; cover = 0; cam!.Jump(az, down, away, new(x, z)); }
#if DEBUG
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
