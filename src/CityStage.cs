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

    SubViewport view = null!; TextureRect screen = null!; ColorRect clouds = null!; readonly ShaderMaterial mist = new(); CityScene? city; CityCamera? cam; Task? work; IEnumerator<string>? steps; PlayerView seen = null!; IReadOnlyList<Order> planned = [];
    float cover, rush, clock, arrive = -1; bool leaving; public static bool Fast4Test; public bool Ready4Test => arrive >= 1; public string State4Test => city?.Field == null ? "no city" : $"{city.Times4Test}{city.Field.Shown} models, {city.Field.Triangles} triangles of models, {city.Life.Shown} movers, {city.Life.Triangles} of theirs";

    public override void _Ready()
    {
        view = this.Add(new SubViewport { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = false }); screen = this.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = view.GetTexture() }.Quiet()).Fill();
        mist.Shader = GD.Load<Shader>("res://assets/shaders/town_clouds.gdshader"); clouds = this.Add(new ColorRect { Material = mist }.Quiet()).Fill(); mist.SetShaderParameter("noise", GD.Load<Texture2D>("res://assets/cityview/noise.png")); Resized += Fit; Visible = false;
    }
    void Fit()
    {
        // As many pixels as the window really has, not as many as the interface counts.
        var s = Size * GetViewport().GetFinalTransform().Scale; view.Size = new(Math.Max(8, (int)s.X), Math.Max(8, (int)s.Y)); mist.SetShaderParameter("aspect", Size.X / Math.Max(1, Size.Y));
    }

    // ------------------------------------------------------------ coming and going

    public void Open(PlayerView v, IReadOnlyList<Order> orders, int region)
    {
        if (city != null) Close(); Region = region; (seen, planned) = (v, orders); Visible = true; leaving = false; arrive = -1; cover = 1; Fit(); var root = GetViewport(); view.Msaa3D = root.Msaa3D; view.Scaling3DScale = root.Scaling3DScale;
        var l = CityLook.Of(region); mist.SetShaderParameter("light", l.Under ? l.NightGlow.Lightened(.1f) : l.Horizon.Lightened(.35f)); mist.SetShaderParameter("dark", l.Under ? l.Zenith : l.Horizon.Lerp(l.Zenith, .5f)); mist.SetShaderParameter("cover", 1f);
        var made = city = new CityScene(); bool low = Settings.LowGraphics; work = Task.Run(() => made.Prepare(region, low));
    }
    /// <summary>Shows what the player has ordered or learned since. Called after every change, like the panels.</summary>
    public void Refresh(PlayerView v, IReadOnlyList<Order> orders) { (seen, planned) = (v, orders); }
    /// <summary>Starts the way back up: clouds close in, then Left is raised.</summary>
    public void Leave() { if (Region >= 0) leaving = true; }
    /// <summary>Closes at once, for the end of a turn or of the screen.</summary>
    public void Close()
    {
        if (Region < 0) return; Visible = false; Region = -1; steps = null; view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; var old = city; city = null; cam = null;
        // The other thread may still be drawing up the plan. It is never left with half a city.
        if (work is { IsCompleted: false }) work.ContinueWith(_ => old?.CallDeferred(GodotObject.MethodName.Free)); else old?.QueueFree(); work = null;
    }
    public override void _ExitTree() { if (work is { IsCompleted: false }) work.Wait(); Close(); CityParts.Drop(); }

    public override void _Process(double delta)
    {
        if (Region < 0) return; float dt = Math.Min((float)delta, .1f); clock += dt; rush += dt * (leaving ? -.35f : .22f + .5f * cover);
        if (work is { IsCompleted: true } && steps == null && cam == null && city != null) { GD.Print("prepared " + city.Times4Test); if (work.Exception is { } e) { GD.PushError(e.GetBaseException().ToString()); Close(); Left?.Invoke(); return; } view.AddChild(city); steps = city.Raise().GetEnumerator(); }
        if (steps != null) { var w = System.Diagnostics.Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 7) if (Say(!steps.MoveNext())) { steps = null; Begin(); break; } }
        if (cam != null) { if (arrive < 1) { arrive = Math.Min(1, arrive + dt / 3.4f); Glide(arrive); cam.Follow(dt, 9); } else cam.Follow(dt); city!.Show(cam, dt, clock); }
        cover = leaving ? cover + dt / .55f : cam != null ? Math.Max(0, cover - dt / 1.5f) : 1; mist.SetShaderParameter("cover", Math.Clamp(cover, 0, 1)); mist.SetShaderParameter("rush", rush); clouds.Visible = cover > 0;
        if (leaving && cover >= 1.05f) { leaving = false; cover = 1; Left?.Invoke(); }
    }
    bool Say(bool x) { GD.Print($"step {steps!.Current} {Time.GetTicksMsec()}"); return x; }
    void Begin() { cam = new CityCamera(); view.AddChild(cam); cam.Learn(city!.Plan); cam.Current = true; arrive = Fast4Test ? 1 : 0; view.RenderTargetUpdateMode = SubViewport.UpdateMode.Always; Glide(arrive); cam.Snap(); if (Fast4Test) cover = 0; }
    /// <summary>The way down: out of the clouds from high up, turning a little, to the first view.</summary>
    void Glide(float t)
    {
        var p = city!.Plan; var l = p.Look; float e = 1 - MathF.Pow(1 - t, 3); cam!.Az = l.ViewAz - 38 * (1 - e); cam.Down = Mathf.Lerp(l.Under ? 40 : 58, l.ViewDown, e); cam.Away = l.ViewAway * Mathf.Lerp(l.Under ? 1.2f : 2.3f, 1, e); cam.On = p.Local(0, p.R * (l.Under ? .1f : .12f)); cam.Touch();
    }

    // ------------------------------------------------------------ the mouse

    public override void _GuiInput(InputEvent e) { }

    public void View4Test(float az, float down, float away, float x, float z) { arrive = 1; cover = 0; cam!.Jump(az, down, away, new(x, z)); }
    public void Hour4Test(float h) => city!.Sky.Hour = h;
    public CityPlan? Plan4Test => city?.Plan;
}
