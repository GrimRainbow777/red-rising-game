using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The map: globes that unroll into flat maps, moons and stations beside them, and the Solar System around them.
/// It only shows things and reports clicks. The screen around it sets View, Orders and Selected and calls Refresh.
/// The 3D part lives in the main viewport and is drawn under every Control, so nothing opaque may lie behind this one.
/// This file holds the public side, the camera and the input. MapScene.cs places the 3D objects, and MapOverlay.cs draws what lies on top.
/// </summary>
public partial class MapStage : Control
{
    /// <summary>A province was clicked.</summary>
    public event Action<int>? Picked;
    /// <summary>Current has changed. It is raised when the flight begins.</summary>
    public event Action? WorldChanged;

    public PlayerView? View; public IReadOnlyList<Order> Orders = []; public int Selected = -1;
    /// <summary>The world on the screen, or null for the Solar System.</summary>
    public World? Current { get; private set; }
    /// <summary>Unrolls the globe into a flat map.</summary>
    public bool Flat { get; set; }
    /// <summary>The part of this control that no panel covers. The planet is centred and sized to fit in it.</summary>
    public Rect2 Clear { get => clear; set => clear = value; }
    /// <summary>Menu mode: a slowly turning planet and nothing else.</summary>
    public bool Showcase { get => showcase; set { showcase = value; MouseDefaultCursorShape = CursorShape.Arrow; hover = Hot.None; if (value && Current == null && !everShown) Callable.From(() => { if (showcase && Current == null && !everShown) ShowWorld(World.Mars, true); }).CallDeferred(); Refresh(); } }
    Rect2 clear; bool showcase, everShown;

    public Color OwnerColor(int owner) => owner switch
    {
        Region.Minor => Ui.Neutral, Region.Rebels => Ui.RebelRed,
        _ => View is not { } v ? Ui.Neutral : owner == v.Seat ? Ui.Of(v.Me.Id) : v.Rival(owner) is { } r ? Ui.Of(r.Id) : Ui.Neutral,
    };
    /// <summary>Where the marker of a province is on this control, or null when it is not on the screen.</summary>
    public Vector2? Where(int region) => marks.FirstOrDefault(m => m.Region == region && m.Vis > .3f) is { } k && Current != null && leg == null ? k.At - Origin : null;
    /// <summary>True while the camera flies between worlds.</summary>
    public bool Flying => leg != null;

    // ------------------------------------------------------------ what is on the screen

    readonly Node3D space = new(); readonly Camera3D cam = new() { Current = true }; readonly MapSky sky = new(); readonly MapSolar solar = new();
    Rect2 room; bool placed;                                    // Clear, on its way to its new value, in canvas coordinates
    double lon, lat; double? toLon, toLat; Vector2 spin;         // the globe: where it points, where it should point, and its inertia in radians per second
    float zoom = 1, toZoom = 1, unroll;                          // unroll runs from 0, a globe, to 1, a flat map
    float turnX, turnY, near = 1, toNear = 1;                    // the player's changes to the Solar System view
    Basis skyFrom = Basis.FromEuler(new(.25f, .7f, 0)); Lens lens; Pose pose;
    readonly Dictionary<World, (double Lon, double Lat)> kept = [];

    public override void _Ready()
    {
        ClipContents = false; MouseFilter = MouseFilterEnum.Stop; FocusMode = FocusModeEnum.None;
        AddChild(space); space.AddChild(cam); cam.AddChild(sky); space.AddChild(solar);
        space.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Disabled } });
        MakeLayers(); VisibilityChanged += OnVisible; MouseExited += () => { mouseIn = false; dirty = true; }; MouseEntered += () => mouseIn = true;
        foreach (var p in solar.Planets) MapArt.Get<Texture2D>(MapArt.SmallPath(p.Body.Look.Art));
        Refresh();
    }
    void OnVisible() { space.Visible = IsVisibleInTree(); if (space.Visible) cam.MakeCurrent(); else Skip(); }
    Vector2 Origin => GetGlobalTransformWithCanvas().Origin;

    public void Refresh()
    {
        if (!IsInsideTree()) return;
        foreach (var p in solar.Planets) p.InMatch = p.World is not { } w || Open(w);
        PaintOwners(); MarkTargets(); dirty = true;
    }
    /// <summary>True for a world that is part of this match.</summary>
    bool Open(World w) => showcase || View == null || Lore.Regions.Take(View.Regions.Count).Any(r => r.World == w);

    // ------------------------------------------------------------ flights

    enum Move { Roll, Out, In }
    sealed class Leg { public Move Kind; public World World; public float T, Length; public Pose From; public double Lon0, Lat0, Lon1, Lat1; public bool Begun; }
    Leg? leg; readonly Queue<Leg> legs = [];

    /// <summary>Flies to a world, or out to the Solar System when w is null.</summary>
    public void ShowWorld(World? w, bool instant = false) { Skip(); Go(w, instant); }
    void Go(World? w, bool instant = false)
    {
        if (w is { } x && !Open(x)) return;
        everShown = true; Land(); if (w == Current) return;
        var from = Current; Current = w; hover = Hot.None; dirty = true;
        if (instant || !IsInsideTree() || !placed)
        {
            if (from != null) Leave(from.Value); if (w is { } to) Enter(to, null);
        }
        else
        {
            if (from is { } old) { if (unroll > .02f) legs.Enqueue(new() { Kind = Move.Roll, World = old, Length = .28f * unroll + .02f }); legs.Enqueue(new() { Kind = Move.Out, World = old, Length = w == null ? .70f : .46f }); }
            if (w is { } to) { legs.Enqueue(new() { Kind = Move.In, World = to, Length = from == null ? .72f : .56f }); Preload(to); }
            leg = legs.Dequeue();
        }
        WorldChanged?.Invoke();
    }
    /// <summary>Gives the map to a player. People who share the screen each come back to where they were looking, and never see what the one before them was looking at.</summary>
    public void Watch(int seat, World? start)
    {
        if (watcher == seat) return; Skip(); Land(); if (watcher >= 0) looks[watcher] = (Current, new(kept)); watcher = seat;
        var (at, old) = looks.GetValueOrDefault(seat, (start, [])); ShowWorld(null, true); kept.Clear(); foreach (var (w, look) in old) kept[w] = look; ShowWorld(at, true); turnX = turnY = 0; near = toNear = 1;
    }
    int watcher = -1; readonly Dictionary<int, (World? At, Dictionary<World, (double Lon, double Lat)> Kept)> looks = [];
    /// <summary>Ends a running flight at once.</summary>
    void Land() { while (leg != null) { Begin(leg); End(leg); leg = legs.Count > 0 ? legs.Dequeue() : null; } }

    void Begin(Leg l)
    {
        if (l.Begun) return; l.Begun = true; var p = solar.Of(l.World);
        if (l.Kind == Move.Out)
        {
            float z = zoom; var end = WorldLens(l.World, 0, z); solar.Fit(Standing()); l.From = solar.Arrival(l.World, Standing().At, end); (l.Lon0, l.Lat0, l.Lon1, l.Lat1) = (lon, lat, lon, .32);
            p.Lon = lon; p.Lat = (float)lat; Leave(l.World); solar.Visible = true; skyFrom = SkyTurn() * l.From.Facing.Transposed(); pose = l.From;
        }
        else if (l.Kind == Move.In)
        {
            Build(l.World); var (a, b) = Facing(l.World); l.From = pose; (l.Lon0, l.Lat0) = (p.Lon, p.Lat); (l.Lon1, l.Lat1) = (p.Lon + Projection.Wrap(a - p.Lon), b);
        }
    }
    void End(Leg l)
    {
        if (l.Kind == Move.In) Enter(l.World, l); else if (l.Kind == Move.Out) { solar.Of(l.World).Lat = .32f; pose = Standing(); }
        else unroll = 0;
    }
    void Fly(float dt)
    {
        var l = leg!; Begin(l); l.T += dt / (l.Length * (Playing ? Hurry : 1)); float t = Math.Clamp(l.T, 0, 1);
        if (l.Kind == Move.Roll) { unroll = Math.Min(unroll, 1 - t); if (t >= 1) Next(); return; }
        bool through = l.Kind == Move.Out ? Current != null : legs.Count == 0 && l.Length < .6f;   // between two worlds the camera does not stop halfway
        float e = l.Kind == Move.Out ? through ? t * t : MapGeo.Ease(t) * .6f + MapGeo.Smooth(0, 1, t) * .4f : through ? 1 - (1 - t) * (1 - t) : MapGeo.Ease(t) * .6f + MapGeo.Smooth(0, 1, t) * .4f;
        var p = solar.Of(l.World); p.Lon = l.Lon0 + (l.Lon1 - l.Lon0) * e; p.Lat = (float)(l.Lat0 + (l.Lat1 - l.Lat0) * e);
        var end = l.Kind == Move.In ? solar.Arrival(l.World, l.From.At, WorldLens(l.World, 0, 1)) : Standing();
        Vector3 a = l.From.At - p.Centre, b = end.At - p.Centre; float dist = MapGeo.LogMix(a.Length(), b.Length(), e);
        pose = new Pose { At = p.Centre + a.Normalized().Slerp(b.Normalized(), e) * dist, Facing = new Basis(l.From.Facing.GetRotationQuaternion().Slerp(end.Facing.GetRotationQuaternion(), e)), Lens = Lens.Mix(l.From.Lens, end.Lens, e) };
        flightSun = l.Kind == Move.In ? e : 1 - e; if (t >= 1) Next();
        void Next() { End(l); leg = legs.Count > 0 ? legs.Dequeue() : null; if (leg != null) Begin(leg); }
    }
    float flightSun;
    Pose Standing() => solar.View(GetViewportRect().Size, room, turnX, turnY, near);

    /// <summary>Which way the globe of a world should face when it is entered: as it was left, or towards the player's own land.</summary>
    (double Lon, double Lat) Facing(World w)
    {
        if (kept.TryGetValue(w, out var k)) return k;
        var here = Lore.Regions.Where(r => r.World == w && !r.Satellite).ToList(); if (here.Count == 0) return (0, w == World.Saturn ? .36 : .16);
        List<RegionInfo> next = [];
        // The land next door counts too, because it is where the first orders go.
        if (View != null && !showcase) { var mine = here.Where(r => View.IsMine(r.Id)).ToList(); if (mine.Count > 0) { next = here.Where(r => !View.IsMine(r.Id) && r.Links.Any(View.IsMine)).ToList(); here = mine; } else if (here.FirstOrDefault(r => r.Id == View.Throne) is { } t) here = [t]; }
        var sum = Vector3.Zero; foreach (var r in here) sum += Projection.Unit(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon)) * (1 + r.Forts + r.Credits * .1f); foreach (var r in next) sum += Projection.Unit(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon)) * .8f; if (sum.Length() < .3f) sum = Projection.Unit(.2, MapGeo.Rad(here[0].Lon)); sum = sum.Normalized();
        return (Math.Atan2(sum.X, sum.Z), Math.Clamp(Math.Asin(sum.Y) * .7, -.6, .6));
    }

    /// <summary>Turns the globe so that a province faces the player, flying to its world first if needed.</summary>
    public void Focus(int region) { Skip(); Aim(region); }
    void Aim(int region)
    {
        if (region < 0 || region >= Lore.Regions.Length || (View != null && region >= View.Regions.Count)) return;
        var r = Lore.Regions[region]; double a = MapGeo.Rad(r.Lon), b = Math.Clamp(MapGeo.Rad(r.Lat) * (lean > 0 ? 1 : .85) + lean, -1.0, lean > 0 ? 1.25 : 1.0);
        if (Current != r.World) { if (!r.Satellite) kept[r.World] = (a, b); Go(r.World); return; }
        if (r.Satellite) return;
        if (leg is { Kind: Move.In } l && l.Begun) { l.Lon1 = l.Lon0 + Projection.Wrap(a - l.Lon0); l.Lat1 = b; return; }
        if (leg != null) { kept[r.World] = (a, b); return; }
        toLon = lon + Projection.Wrap(a - lon); toLat = b; spin = Vector2.Zero;
    }

    // ------------------------------------------------------------ every frame

    public override void _Process(double delta)
    {
        if (!space.Visible || Size.X < 2 || Size.Y < 2) return;
        // A slow frame must not make a flight jump.
        float dt = Math.Min((float)delta, .05f); clock += dt;
        var o = Origin; var want = clear.Size.X > 40 && clear.Size.Y > 40 ? new Rect2(clear.Position + o, clear.Size) : new Rect2(o, Size); if (Playing) want = want.GrowSide(Side.Top, -40); var half = want.Size / 2;   // the banner needs a little of the sky above the planet
        if (!placed) { room = want; placed = true; pose = Standing(); solar.Fit(pose); }
        else { var c = room.GetCenter(); var h = room.Size / 2; c = new(MapGeo.Damp(c.X, want.GetCenter().X, 9, dt), MapGeo.Damp(c.Y, want.GetCenter().Y, 9, dt)); h = new(MapGeo.Damp(h.X, half.X, 9, dt), MapGeo.Damp(h.Y, half.Y, 9, dt)); room = new(c - h, h * 2); }

        Direct(Math.Min((float)delta, .1f)); if (leg != null) Fly(dt);
        bool inWorld = Current != null && leg == null || leg?.Kind == Move.Roll;
        if (inWorld) TurnGlobe(dt);
        else if (leg == null) { near = MapGeo.Damp(near, toNear, 10, dt); if (!dragging) { turnX = MapGeo.Damp(turnX, 0, .5f, dt); turnY = MapGeo.Damp(turnY, 0, .5f, dt); } pose = Standing(); solar.Fit(pose); }

        solar.Visible = !inWorld; if (stage != null) stage.Visible = inWorld;
        if (inWorld) { var w = leg?.World ?? Current!.Value; lens = WorldLens(w, unroll, zoom); lens.Centre += Shaken; cam.Transform = Transform3D.Identity; ShowStage(w, dt); }
        else { lens = pose.Lens; cam.Transform = new(pose.Facing, pose.At); solar.Show(leg == null ? dt : 0, dt, pose, leg?.World, flightSun); }
        lens.View = GetViewportRect().Size; ShowFleet(dt, inWorld); lens.Apply(cam); sky.Show(lens, SkyTurn(), 1);
        if (mouseIn && leg == null && !dragging && !showcase && !Playing && (dirty || Current == null || moved)) Hover();
        UpdateOverlay(dt, inWorld); Point(dt); if (banner.Visible) banner.Fit(Head());
    }
    /// <summary>Where the banner stands. While a turn is played back the panels are away, so it has the whole width and stands higher.</summary>
    Rect2 Head()
    {
        var free = clear.Size.X > 40 && clear.Size.Y > 40 ? clear : new Rect2(default, Size); if (!Playing) return free;
        float mid = free.GetCenter().X, half = Math.Min(mid, Size.X - mid) - 24; return new(mid - half, 40, half * 2, free.Size.Y);
    }
    double clock; bool moved;
    Basis SkyTurn() => solar.Visible || stage == null ? skyFrom * pose.Facing : skyFrom * Basis.FromEuler(new((float)-lat * .13f, (float)-lon * .13f, 0));

    void TurnGlobe(float dt)
    {
        float was = unroll; double lon0 = lon, lat0 = lat; float z0 = zoom;
        if (leg == null) unroll = Math.Clamp(unroll + (Flat && !showcase ? 1 : -1) * dt / .95f, 0, 1);
        if (was == 0 && unroll > 0 || was > 0 && unroll == was + dt / .95f && toLon == null && was < .05f) { toLon = lon + Projection.Wrap(MapGeo.Rad(MapArt.Of(Current!.Value).FlatLon) - lon); toLat = 0; toZoom = Math.Min(toZoom, 1.3f); }
        if (showcase) { lon -= dt * .045; lat = MapGeo.Damp(lat, Current == World.Saturn ? .34 : .20, 2, dt); }
        else if (dragging) { }
        else if (toLon is { } a)
        {
            lon = MapGeo.Damp(lon, a, 7, dt); lat = MapGeo.Damp(lat, toLat ?? lat, 7, dt); if (Math.Abs(lon - a) < 1e-4 && Math.Abs(lat - (toLat ?? lat)) < 1e-4) toLon = toLat = null;
        }
        else if (spin != Vector2.Zero) { lon += spin.X * dt; lat += spin.Y * dt; spin *= MathF.Exp(-4.5f * dt); if (spin.Length() < .004f) spin = Vector2.Zero; }

        // Zoom towards the pointer: whatever lies under it stays there.
        bool zooming = Math.Abs(zoom - toZoom) > .0005f; double hLat = 0, hLon = 0; bool held = false; var w = Current ?? leg!.World;
        if (zooming && !showcase && !Playing && mouseIn && toLon == null) { lens = WorldLens(w, unroll, zoom); held = PointAt(mouse, out hLat, out hLon); }
        zoom = MapGeo.Damp(zoom, showcase ? 1 : toZoom, 12, dt);
        if (held) { lens = WorldLens(w, unroll, zoom); if (PointAt(mouse, out var nLat, out var nLon)) { lon += Projection.Wrap(hLon - nLon); lat += hLat - nLat; } }

        float e = MapGeo.Ease(unroll); double most = MapGeo.Rad(75), tall = HasSurface(w) ? Arrange(w).Tall : 1, per = WorldLens(w, 1, zoom).Focal / (MapGeo.Away - 1) * tall, open = Math.Max(0, MapGeo.Rad(Projection.FlatEdge + 2) - room.Size.Y / 2 / per); double limit = Math.Max(0, most + (open - most) * e); lat = Math.Clamp(lat, -limit, limit);
        turn = new Projection { Bend = Math.Max(1 - e, Projection.Flattest), Lon = lon, Lat = lat, Tall = tall };
        moved = lon != lon0 || lat != lat0 || z0 != zoom || was != unroll;
        if (Current is { } c && !Flat && !showcase) kept[c] = (Projection.Wrap(lon), lat);
    }
    Projection turn = new() { Bend = 1 };
    static readonly Vector3 Eye = new(0, 0, MapGeo.Away - 1);
    bool PointAt(Vector2 at, out double la, out double lo) => turn.Hit(Eye, lens.Ray(at), out la, out lo);

    // ------------------------------------------------------------ input

    Vector2 mouse, pressed; bool mouseIn, down, dragging; ulong lastMotion; int outward;
    readonly record struct Hot(int Region, World? World) { public static readonly Hot None = new(-1, null); public bool Any => Region >= 0 || World != null; }
    Hot hover = Hot.None;

    public override void _GuiInput(InputEvent e)
    {
        if (showcase || Playing) return;
        if (e is InputEventMouse m) { mouse = m.Position + Origin; mouseIn = true; }
        if (leg != null) { down = dragging = false; return; }
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } b:
                if (b.Pressed)
                {
                    spin = Vector2.Zero; toLon = toLat = null;
                    if (b.DoubleClick && HotAt(mouse) is { Region: >= 0 } h && Current != null) { Focus(h.Region); down = false; break; }
                    down = true; dragging = false; pressed = mouse;
                }
                else if (down)
                {
                    down = false;
                    if (dragging) { dragging = false; if (Time.GetTicksMsec() - lastMotion > 70) spin = Vector2.Zero; Hover(); break; }
                    Click(HotAt(mouse));
                }
                AcceptEvent(); break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } b:
                Wheel(b.ButtonIndex == MouseButton.WheelUp ? 1 : -1, b.Factor > 0 ? b.Factor : 1); AcceptEvent(); break;
            case InputEventMouseMotion mm:
                if (down && !dragging && mouse.DistanceTo(pressed) > 5) dragging = true;
                if (dragging) Drag(mm.Relative); else Hover();
                break;
        }
    }
    void Wheel(int way, float by)
    {
        if (Current == null) { toNear = Math.Clamp(toNear * MathF.Pow(1.12f, way * by), .85f, 1.7f); return; }
        // Three more notches at the widest view lead out to the Solar System.
        if (way < 0 && toZoom <= 1.001f) { if (zoom < 1.02f && ++outward >= 4) { outward = 0; Go(null); } return; }
        outward = 0; toZoom = Math.Clamp(toZoom * MathF.Pow(1.17f, way * by), 1, Flat ? 5 : 3.6f); toLon = toLat = null;
    }
    void Drag(Vector2 by)
    {
        if (Current == null) { turnX = Math.Clamp(turnX - by.X * .0022f, -.55f, .55f); turnY = Math.Clamp(turnY + by.Y * .0018f, -.30f, .35f); return; }
        float per = lens.Focal / (MapGeo.Away - 1), wide = Mathf.Lerp(MathF.Max(MathF.Cos((float)lat), .35f), 1, unroll); var d = new Vector2(-by.X / per / wide, by.Y / per / (float)turn.Stretch); lon += d.X; lat += d.Y;
        ulong now = Time.GetTicksMsec(); float dt = Math.Clamp((now - lastMotion) / 1000f, .004f, .1f); lastMotion = now; spin = spin.Lerp((d / dt).LimitLength(5), .45f); moved = dirty = true;
    }
    void Click(Hot h)
    {
        if (h.World is { } w) { if (Open(w)) Go(w); }
        else if (h.Region >= 0) Picked?.Invoke(h.Region);
    }
    void Hover()
    {
        var h = HotAt(mouse); if (h.World is { } w && !Open(w)) h = Hot.None;
        if (h != hover) { hover = h; hovering = 0; tip.Visible = false; dirty = true; } MouseDefaultCursorShape = h.Any ? CursorShape.PointingHand : CursorShape.Arrow;
    }
    /// <summary>After a moment over the same thing, a card beside the pointer tells more about it.</summary>
    void Point(float dt)
    {
        // The panel at the side already tells everything about the selected province.
        if (!hover.Any || down || !mouseIn || leg != null || Playing || showcase || hover.Region >= 0 && hover.Region == Selected) { hovering = 0; tip.Visible = false; return; }
        if (hovering >= Patience) return; hovering += dt; if (hovering < Patience) return; var all = new Rect2(room.Position - Origin, room.Size);
        if (hover.World is { } w)
        {
            var p = solar.Of(w); var keep = new Rect2(p.Screen, default).Grow(p.Px); foreach (var n in names) if (n.Planet == p) keep = keep.Merge(n.Box); keep.Position -= Origin; tip.ShowWorld(this, w, all, keep);
        } else tip.ShowRegion(this, hover.Region, OwnerOf(hover.Region), View != null && hover.Region < View.Regions.Count ? View.Regions[hover.Region] : null, all, mouse - Origin);
    }
    const float Patience = .4f; float hovering; MapTip tip = null!;
    /// <summary>The province or world at a canvas point: first what is drawn on top, then moons and stations, then the ground.</summary>
    Hot HotAt(Vector2 at)
    {
        if (leg != null || Playing) return Hot.None;
        for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].Area.HasPoint(at)) return zones[i].What;
        if (Current == null)
        {
            MapSolar.Planet? best = null; float near = 1e9f;
            foreach (var p in solar.Planets) if (p.World != null) { float d = at.DistanceTo(p.Screen) - Math.Max(p.Px * 1.1f, 12); if (d < 0 && p.Px < near) { near = p.Px; best = p; } }
            return best is { World: { } w } ? new(-1, w) : Hot.None;
        }
        foreach (var s in sats) { float d = at.DistanceTo(s.At) / s.Unit; if (s.Pop > .5f && (s.Region == Dockyards ? d < s.Extent && d > 1.35f : d < Math.Max(s.Extent, 14 / s.Unit))) return new(s.Region, null); }
        return PointAt(at, out var la, out var lo) ? new(Ground(la, lo), null) : Hot.None;
    }
}
