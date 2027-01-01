using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The map: globes that unroll into flat maps, moons and stations beside them, and the Solar System around them.
/// It only shows things and reports clicks. The screen around it sets View, Orders and Selected and calls Refresh.
/// The 3D part lives in the main viewport and is drawn under every Control, so nothing opaque may lie behind this one.
/// This file holds the public side. MapCamera.cs moves the camera, MapInput.cs listens to the player, MapScene.cs places the 3D objects, and MapOverlay.cs draws what lies on top.
/// </summary>
public partial class MapStage : Control
{
    /// <summary>A province was clicked.</summary>
    public event Action<int>? Picked;
    /// <summary>Current has changed. It is raised when the flight begins.</summary>
    public event Action? WorldChanged;
    /// <summary>The player wants to see the city of a province from close by.</summary>
    public event Action<int>? Visit;

    public PlayerView? View; public IReadOnlyList<Order> Orders = []; public int Selected = -1;
    /// <summary>The world on the screen, or null for the Solar System.</summary>
    public World? Current { get; private set; }
    /// <summary>Unrolls the globe into a flat map.</summary>
    public bool Flat { get => flat; set { if (value == flat) return; Keep(); flat = value; Reshape(); } } bool flat;
    /// <summary>The part of this control that no panel covers. The planet is centred and sized to fit in it.</summary>
    public Rect2 Clear { get => clear; set => clear = value; }
    /// <summary>How far the orders reach to the right. Their list grows upwards into the free part, so nothing stands in its lower left corner. 0 without such a list.</summary>
    public float LowLeft { get; set; }
    /// <summary>The place of a note that lies over the map for a while, on the canvas. Marks and names step out from under it.</summary>
    public Rect2 Aside { get; set; }
    /// <summary>The same for the bar of a question that waits. Both can lie over the map at the same time, side by side or the note above the bar.</summary>
    public Func<Rect2?>? Shelf { get; init; }
    /// <summary>A note or a bar that lies over the map. It comes and goes, so the room it takes grows and shrinks from below, and the marks glide out of its way and back.</summary>
    sealed class Lid
    {
        public Rect2 Now, Full; public float On;
        /// <summary>True while the marks have to be placed anew.</summary>
        public bool Step(Rect2 lies, float dt, bool dirty)
        {
            float to = lies.Size.X > 0 ? 1 : 0; if (to == 1 && Full != lies) (Full, dirty) = (lies, true); if (On == to && !dirty) return false;
            On = Mathf.MoveToward(On, to, dt * 3.5f); float e = MapGeo.Ease(On); Now = e <= 0 ? default : new(Full.Position + new Vector2(0, Full.Size.Y * (1 - e)), new(Full.Size.X, Full.Size.Y * e)); return true;
        }
    }
    readonly Lid[] lids = [new(), new()];
    /// <summary>How much of a box a note or a bar covers.</summary>
    float Under(Rect2 box) => box.Intersection(lids[0].Now).Area + box.Intersection(lids[1].Now).Area;
    void Dodge(float dt)
    {
        Rect2 note = Aside, bar = Shelf?.Invoke() is { } b ? b.GrowSide(Side.Bottom, 90) : default;   // from below a bar at the foot of the picture every mark gets out upwards
        if (note.Size.X > 0 && bar.Size.X > 0 && note.Position.X < bar.End.X && note.End.X > bar.Position.X) (note, bar) = (note.Merge(bar), default);   // nothing fits between a note and the bar below it
        bool first = lids[0].Step(note, dt, dirty), second = lids[1].Step(bar, dt, dirty); if (first || second) dirty = true;
    }
    /// <summary>Menu mode: a slowly turning planet and nothing else.</summary>
    public bool Showcase { get => showcase; set { showcase = value; MouseDefaultCursorShape = CursorShape.Arrow; hover = Hot.None; if (value && Current == null && !everShown) Callable.From(() => { if (showcase && Current == null && !everShown) ShowWorld(World.Mars, true); }).CallDeferred(); Refresh(); } }
    /// <summary>Where the light of a world comes from, in the space of the camera. Only the title page moves it.</summary>
    public Vector3 Sun = MapGeo.Sun;
    Rect2 clear; bool showcase, everShown;

    public Color OwnerColor(int owner) => owner switch
    {
        Region.Minor => Ui.Neutral, Region.Rebels => Ui.RebelRed,
        _ => View is not { } v ? Ui.Neutral : owner == v.Seat ? Ui.Of(v.Me.Id) : v.Rival(owner) is { } r ? Ui.Of(r.Id) : Ui.Neutral,
    };
    /// <summary>Where the marker of a province is on this control, or null when it is not on the screen.</summary>
    public Vector2? Where(int region) => marks.FirstOrDefault(m => m.Region == region && m.Vis > .3f) is { } k && face != null && ink > .5f ? k.At - Origin : null;
    /// <summary>Where a world stands in the sky of the Solar System, or null when the picture shows something else.</summary>
    public Rect2? Sphere(World world) => Current == null && solar.Planets.Find(p => p.World == world) is { } p ? new Rect2(p.Screen, default).Grow(p.Px) : null;
    /// <summary>True while the camera flies between worlds, or down to a city and back.</summary>
    public bool Flying => trip != null;
    /// <summary>Whether the arrow keys and WASD move the view now.</summary>
    public bool Steering { get; set; }

    // ------------------------------------------------------------ what is on the screen

    readonly Node3D space = new(); readonly Camera3D cam = new() { Current = true }; readonly MapSky sky = new(); readonly MapSolar solar = new();
    readonly CloudCover cover = new(); bool placed; double clock;

    public override void _Ready()
    {
        ClipContents = false; MouseFilter = MouseFilterEnum.Stop; FocusMode = FocusModeEnum.None;
        AddChild(space); space.AddChild(cam); cam.AddChild(sky); space.AddChild(solar); space.AddChild(stage); space.AddChild(moons); space.AddChild(moonsFar);
        space.AddChild(MapLight.Make());
        this.Add(blink).Fill(); MakeSights(); MakeLayers(); this.Add(cover).Fill(); VisibilityChanged += OnVisible; MouseExited += () => { mouseIn = false; if (grip == Grip.None) Hover(); dirty = true; }; MouseEntered += () => mouseIn = true;
        foreach (var p in solar.Planets) { MapArt.Get<Texture2D>(MapArt.SmallPath(p.Body.Look.Art)); p.Body.Warm(); }
        MapWarm.Up(cam); Refresh();
    }
    void OnVisible() { space.Visible = IsVisibleInTree(); HearShown(space.Visible); if (space.Visible) cam.MakeCurrent(); else Skip(); }
    Vector2 Origin => GetGlobalTransformWithCanvas().Origin;

    public void Refresh()
    {
        if (!IsInsideTree()) return;
        foreach (var p in solar.Planets) p.InMatch = p.World is not { } w || Open(w);
        PaintOwners(); MarkTargets(); chances.Clear(); holders.Clear(); dirty = true;
    }
    /// <summary>True for a world that is part of this match.</summary>
    bool Open(World w) => showcase || View == null || Lore.Regions.Take(View.Regions.Count).Any(r => r.World == w);

    // ------------------------------------------------------------ where to look

    /// <summary>Flies to a world, or out to the Solar System when w is null. For the world on the screen it goes back to the widest view, and for the Solar System to the composed one. The second half of a double click does not count for that.</summary>
    public void ShowWorld(World? w, bool instant = false) { Skip(); if (w == Current && diving < 0 && !instant) { if (trip != null && !rising || clock - set < .6) return; other = null; Return(w == null ? default : new(lon.To, lat.To)); } else Go(w, instant); }

    /// <summary>Gives the map to a player. People who share the screen each come back to where they were looking, and never see what the one before them was looking at.</summary>
    public void Watch(int seat, World? start)
    {
        if (watcher == seat) return; Skip(); Keep(); if (watcher >= 0) looks[watcher] = (Current, new(kept)); watcher = seat;
        var (at, old) = looks.GetValueOrDefault(seat, (start, [])); Go(null, true); kept.Clear(); foreach (var (w, look) in old) kept[w] = look; Stand(kept.GetValueOrDefault(Page(null))); if (at != null) Go(at, true); else Snap();
    }
    int watcher = -1; readonly Dictionary<int, (World? At, Dictionary<(World? World, bool Flat), Stay> Kept)> looks = [];

    /// <summary>Brings a province to the middle of the picture, flying to its world first if needed. Close also moves nearer.</summary>
    public void Focus(int region, bool close = false) { Skip(); Aim(region, close); }

    /// <summary>
    /// Dives from wherever the camera is to the city of a province. Once nothing but cloud can be seen, there is called.
    /// If the player turns back before that, it is never called.
    /// </summary>
    public void Dive(int region, Action there)
    {
        Skip(); if (Lore.Regions[region].World is var w && !Open(w)) return; Go(w); Keep(); LetGo(); edge.Clear(); rising = false; diving = shroud = region; landed = there; FaceTown(region); Launch(Flight.Pace.Dive); WorldChanged?.Invoke();
    }
    /// <summary>The way back up. It begins in the clouds over the province.</summary>
    public void Climb(int region)
    {
        var w = Lore.Regions[region].World; if (Current != w) Go(w, true); diving = -1; shroud = region; Compose(); FaceTown(region); lon.Set(lon.To); lat.Set(lat.To);
        // A moon or a station comes back to where it stood in the picture.
        var shift = Lore.Regions[region].Satellite ? Facing(w).Shift : default; panX.Set(shift.X); panY.Set(shift.Y); panning = false;
        now = before = Below(region); edge.Clear(); (spun, spunAt) = (-1, clock + .16); rising = true; Launch(Flight.Pace.Climb);   // the wheel may still be turning, and for a moment the city takes its notches away
        double most = Tilts(zoom.To, Flat ? 1 : 0); AimAt(lon.X, Math.Clamp(lat.X, -most, most)); hover = Hot.None; dirty = true;
    }
    /// <summary>Breaks off a dive, back to the view that it began with, or goes one level up: from a world to the Solar System. Returns false when there is nothing above.</summary>
    public bool Up()
    {
        if (diving >= 0) { diving = -1; landed = null; rising = true; Return(Facing(Current!.Value) with { Near = zoom.To }); Launch(); WorldChanged?.Invoke(); return true; }
        if (Current == null) return false; ShowWorld(null); return true;
    }
    /// <summary>The province the camera is diving to, or -1.</summary>
    public int Diving => diving;
}
