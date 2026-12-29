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
    float cover, rush, clock, arrive = -1; bool leaving, raised; public static bool Fast4Test; public bool Ready4Test => arrive >= 1; public string State4Test => city?.Field == null ? "no city" : $"{city.Times4Test}{city.Field.Shown} models, {city.Field.Triangles} triangles of models, {city.Life.Shown} movers, {city.Life.Triangles} of theirs";

    public override void _Ready()
    {
        view = this.Add(new SubViewport { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = false }); screen = this.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = view.GetTexture() }.Quiet()).Fill();
        mist.Shader = GD.Load<Shader>("res://assets/shaders/town_clouds.gdshader"); hud = this.Add(new CityHud(this)).Fill(); clouds = this.Add(new ColorRect { Material = mist }.Quiet()).Fill(); mist.SetShaderParameter("noise", GD.Load<Texture2D>("res://assets/cityview/noise.png")); Resized += Fit; Visible = false;
    }
    void Fit()
    {
        // As many pixels as the window really has, not as many as the interface counts.
        scale = GetViewport().GetFinalTransform().Scale; var s = Size * scale; view.Size = new(Math.Max(8, (int)s.X), Math.Max(8, (int)s.Y)); mist.SetShaderParameter("aspect", Size.X / Math.Max(1, Size.Y));
    }

    // ------------------------------------------------------------ coming and going

    /// <summary>Starts to build a city before it is seen, in small steps. The dive of the map takes longer than that, so the city is ready when the clouds part.</summary>
    public void Prepare(PlayerView v, IReadOnlyList<Order> orders, int region)
    {
        Close(); Region = region; seen = v; leaving = open = false; arrive = -1; cover = 1; Fit(); var root = GetViewport(); view.Msaa3D = root.Msaa3D; view.Scaling3DScale = root.Scaling3DScale;
        var (lit, shade, kind) = CloudCover.Look(region); if (kind == 2) lit = shade.Lerp(lit, .3f); mist.SetShaderParameter("light", lit); mist.SetShaderParameter("dark", shade); mist.SetShaderParameter("cover", 1f);
        var made = city = new CityScene { Facts = CityState.Facts.Of(v, orders, region) }; bool low = Settings.LowGraphics; plan = work = Task.Run(() => made.Prepare(region, low));
    }
    /// <summary>Shows the city, which comes out of the clouds as soon as it is ready.</summary>
    public void Open(PlayerView v, IReadOnlyList<Order> orders, int region) { if (Region != region || city == null || open) Prepare(v, orders, region); else Refresh(v, orders); open = Visible = true; clouds.Visible = true; }
    bool open;
    /// <summary>Shows what the player has ordered or learned since. Called after every change, like the panels.</summary>
    public void Refresh(PlayerView v, IReadOnlyList<Order> orders)
    {
        seen = v; if (Region < 0 || city == null) return; city.Facts = CityState.Facts.Of(v, orders, Region); if (cam != null && city.State.Show(city.Facts)) cam.Learn(city.Plan, city.State.Roofs); if (cam != null) hud.Set(city.Plan, v, Region);
    }
    /// <summary>Starts the way back up: clouds close in, then Left is raised.</summary>
    public void Leave() { if (Region >= 0) leaving = true; }
    /// <summary>Closes at once, for the end of a turn or of the screen.</summary>
    public void Close()
    {
        if (Region < 0) return; Visible = open = raised = false; Region = -1; steps = null; view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; var old = city; city = null; cam = null; grip = Grip.None; hud.Set(null, seen, -1);
        // The other thread may still be drawing up the plan. It is never left with half a city.
        if (work is { IsCompleted: false }) work.ContinueWith(_ => old?.CallDeferred(GodotObject.MethodName.Free)); else old?.QueueFree(); work = null;
    }
    /// <summary>Another thread is still reading or planning. It needs frames to finish, so nobody may stand and wait for it: the game would freeze for good. Main.Quit lets the frames run on.</summary>
    public static bool Busy => early is { IsCompleted: false } || plan is { IsCompleted: false };
    public override void _ExitTree() { Close(); if (Busy) return; early = null; CityParts.Drop(); }

    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, .1f); if (Region < 0) { if (early == null && (quiet += dt) > 4) early = Task.Run(CityParts.Load); return; } clock += dt; rush += dt * (leaving ? -.35f : .22f + .5f * cover);
        if (work is { IsCompleted: true } && steps == null && !raised && cam == null && city != null) { if (work.Exception is { } e) { GD.PushError(e.GetBaseException().ToString()); bool was = open; Close(); if (was) Left?.Invoke(); return; } view.AddChild(city); steps = city.Raise().GetEnumerator(); }
        if (steps != null) { var w = System.Diagnostics.Stopwatch.StartNew(); while (w.ElapsedMilliseconds < (open ? 9 : 3)) { var one = w.Elapsed.TotalMilliseconds; bool more = steps.MoveNext(); one = w.Elapsed.TotalMilliseconds - one; if (one > 6) city!.Times4Test += $"{(more ? steps.Current : "end")} {one:0}, "; if (!more) { steps = null; raised = true; break; } } }
        if (open && raised) { raised = false; Begin(); }
        if (cam != null) { if (arrive < 1) { arrive = Math.Min(1, arrive + dt / 3.4f); Glide(arrive); cam.Follow(dt, 9); } else { if (Flying) Steer(dt); cam.Follow(dt, 7); } city!.Show(cam, dt, clock); hud.Follow(cam, dt, leaving || arrive < .55f ? 0 : 1, scale); }
        cover = leaving ? cover + dt / .55f : cam != null ? Math.Max(0, cover - dt / 1.5f) : 1; mist.SetShaderParameter("cover", Math.Clamp(cover, 0, 1)); mist.SetShaderParameter("rush", rush); clouds.Visible = cover > 0;
        if (leaving && cover >= 1.05f) { leaving = false; cover = 1; Left?.Invoke(); }
    }
    /// <summary>The models of the kit are read while the player looks at the map, so that the first city does not take longer than the others.</summary>
    static Task? early, plan; float quiet;
    void Begin() { cam = new CityCamera(); view.AddChild(cam); cam.Learn(city!.Plan, city.State.Roofs); hud.Set(city.Plan, seen, Region); cam.Current = true; arrive = Fast4Test ? 1 : 0; view.RenderTargetUpdateMode = SubViewport.UpdateMode.Always; Glide(arrive); cam.Snap(); if (Fast4Test) cover = 0; }
    /// <summary>The way down: out of the clouds from high up, turning a little, to the first view.</summary>
    void Glide(float t)
    {
        var p = city!.Plan; var l = p.Look; float e = 1 - MathF.Pow(1 - t, 3); cam!.Az = l.ViewAz - 38 * (1 - e); cam.Down = Mathf.Lerp(l.Under ? 40 : 58, l.ViewDown, e); cam.Away = l.ViewAway * Mathf.Lerp(l.Under ? 1.2f : 2.3f, 1, e); cam.On = p.Local(0, p.R * (l.Under ? .1f : .12f)); cam.Touch();
    }

    // ------------------------------------------------------------ the mouse

    enum Grip { None, Turn, Move } Grip grip; bool dragged; Vector2 pressed, scale = Vector2.One;
    bool Flying => cam != null && arrive >= 1 && !leaving;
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
    void Point(Vector2 at) => hud.Point(at, Ground(at), (cam!.ProjectRayOrigin(at * scale), cam.ProjectRayNormal(at * scale)));
    /// <summary>The land or floor under a point of the picture.</summary>
    Vector3? Ground(Vector2 at)
    {
        var p = city!.Plan; var from = cam!.ProjectRayOrigin(at * scale); var d = cam.ProjectRayNormal(at * scale); float step = Math.Max(1.5f, cam.Away * .012f); for (float t = 2; t < cam.Away * 4 + 300; t += step) { var q = from + d * t; if (q.Y < Math.Max(p.Y(new(q.X, q.Z)), p.Water)) return q; } return null;
    }
    /// <summary>WASD and the arrow keys move over the city while no dialog has the keyboard.</summary>
    void Steer(float dt)
    {
        if (GetViewport().GuiGetFocusOwner() is LineEdit || Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Alt) || !Input.IsAnythingPressed()) return; float On(Key a, Key b) => Input.IsKeyPressed(a) || Input.IsKeyPressed(b) ? 1 : 0;
        var way = new Vector2(On(Key.D, Key.Right) - On(Key.A, Key.Left), On(Key.W, Key.Up) - On(Key.S, Key.Down)); if (way == default) return; var (right, ahead) = cam!.Axes; way = way.LimitLength(1) * Math.Clamp(cam.Away * .75f, 9, 700) * dt; cam.Touch(); cam.Move(right * way.X + ahead * way.Y);
    }
    public override void _Notification(int what) { if (what == NotificationMouseExit && hud != null) hud.Gone(); }

    public void View4Test(float az, float down, float away, float x, float z) { arrive = 1; cover = 0; cam!.Jump(az, down, away, new(x, z)); }
    public void Facts4Test(Func<CityState.Facts, CityState.Facts> change) { if (city!.State.Show(change(city.State.Now))) cam!.Learn(city.Plan, city.State.Roofs); }
    public void Hour4Test(float h) => city!.Sky.Hour = h;
    public CityPlan? Plan4Test => city?.Plan;
}
