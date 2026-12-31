using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>Mouse and keys on the map. Left turns what is grabbed, right and middle move the picture, and the wheel leads all the way from the Solar System down to a city and back.</summary>
public partial class MapStage
{
    /// <summary>What lies under the pointer. A fleet lane is a way to a world too, and From is its other end.</summary>
    readonly record struct Hot(int Region, World? World, World? From = null) { public static readonly Hot None = new(-1, null); public bool Any => Region >= 0 || World != null; }
    enum Grip { None, Turn, Move }
    Vector2 mouse, pressed, steer; bool mouseIn, dragging; Grip grip; int chosenBefore = -1; (double Lat, double Lon)? held;   // held: the ground that the player has grabbed
    Hot hover = Hot.None; double wheelAt = -9; float over; bool spent;   // over: how far the wheel has turned beyond the end of the zoom. Spent: this turn of the wheel has already led somewhere

    public override void _GuiInput(InputEvent e)
    {
        if (showcase || Playing) return;
        if (e is InputEventMouse m) { mouse = m.Position + Origin; mouseIn = true; }
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle, Pressed: true } b:
                GetViewport().GuiReleaseFocus(); if (grip != Grip.None) break; bool left = b.ButtonIndex == MouseButton.Left; Halt();
                if (left && b.DoubleClick && HotAt(mouse) is { Region: >= 0 } h) { Enter(h.Region); break; }
                grip = left || Current is { } c && zoom.X < .02 && HasSurface(c) ? Grip.Turn : Grip.Move; dragging = false; pressed = mouse; chosenBefore = Selected; Grab(); AcceptEvent(); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } b:
                if (grip == Grip.None) break; bool clicked = !dragging && b.ButtonIndex == MouseButton.Left; grip = Grip.None; dragging = false; dirty = true; if (clicked) Click(HotAt(mouse)); else Hover(); AcceptEvent(); break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } b: Wheel(b.ButtonIndex == MouseButton.WheelUp ? 1 : -1, b.Factor > 0 ? b.Factor : 1); AcceptEvent(); break;
            case InputEventMagnifyGesture g: Wheel(g.Factor > 1 ? 1 : -1, Math.Abs(MathF.Log(Math.Max(g.Factor, .1f))) / Notch); AcceptEvent(); break;
            case InputEventMouseMotion mm:
                if (grip != Grip.None && !dragging && mouse.DistanceTo(pressed) > 5) { dragging = true; Drag(mouse - pressed); } else if (dragging) Drag(mm.Relative); else if (grip == Grip.None) Hover();
                break;
        }
    }
    /// <summary>A second click on a province moves nearer, and from there on, or on its marker, it leads into the city.</summary>
    void Enter(int region)
    {
        bool marker = zones.Any(z => z.What.Region == region && z.Area.HasPoint(mouse)); if (chosenBefore == region && (marker || zoom.To > .6)) Visit?.Invoke(region); else { Focus(region, true); Sfx.Play("map_turn", 0, 1.1f, gap: .3f); } chosenBefore = region;
    }
    /// <summary>A hand on the map stops every movement of its own.</summary>
    void Halt()
    {
        aiming = panning = false; lon.V = lat.V = panX.V = panY.V = swing.V = tilt.V = 0; lon.To = lon.X; lat.To = lat.X; panX.To = panX.X; panY.To = panY.X;
    }
    /// <summary>The keys that are held down.</summary>
    void Listen(float dt)
    {
        steer = default; if (!Steering || showcase || Playing || Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Alt)) return;
        static float On(Key a, Key b) => Input.IsKeyPressed(a) || Input.IsKeyPressed(b) ? 1 : 0;
        steer = new Vector2(On(Key.D, Key.Right) - On(Key.A, Key.Left), On(Key.W, Key.Up) - On(Key.S, Key.Down)).LimitLength(1); if (steer != default && diving < 0) aiming = panning = false; else steer = default;
    }

    // ------------------------------------------------------------ the wheel

    const float Notch = .157f; const int Beyond = 3;   // one notch in the logarithm of the zoom, and how many it takes to go on beyond the end
    void Wheel(int way, float by)
    {
        if (clock - wheelAt > .32) { over = 0; spent = false; } wheelAt = clock; if (panning) panning = false;
        if (trip != null || diving >= 0)
        {
            // On the way: along with the flight it gets faster, against it the camera turns back.
            bool inward = diving >= 0 || Current != null; if (inward == way > 0) { haste.To = Math.Min(haste.To + .25 * by, 2); return; }
            if (spent && over * way > 0) return; over = way; spent = true;
            if (diving >= 0 || way < 0) Up(); else if ((WorldNear(mouse, 200) ?? left) is { } back) Go(back); return;
        }
        if (spent) return; double most = Math.Log(Most), to = zoom.To + way * by * Notch; pin = mouseIn ? mouse : null;
        if (Current == null)
        {
            if (way < 0 && to < 0) { over += by; to = Math.Max(-.12, -.05 * over); }
            if (way > 0)
            {
                // Towards a world the wheel soon turns into a flight. Between the worlds it takes a little longer until the nearest one draws the camera in.
                var goal = HotAt(mouse) is { World: { } on, From: null } ? on : (World?)null; if (goal == null && to >= most) goal = WorldNear(mouse, 420); if (goal is { } w && Open(w) && (to > Notch * 1.5 || to >= most)) { spent = true; over = way; Go(w); return; }
                to = Math.Min(to, most);
            }
        }
        else if (way < 0 && to < 0) { over += by; if (over >= Beyond) { spent = true; over = way; Go(null); return; } to = -.07 * over; }
        else if (way > 0 && to > most)
        {
            int at = HotAt(mouse).Region; if (at < 0 && Selected >= 0 && Lore.Regions[Selected].World == Current) at = Selected; if (zoom.To >= most) over += by;
            if (over >= Beyond && at >= 0) { spent = true; over = way; Visit?.Invoke(at); return; } to = most + .05 * Math.Min(over, 3);
        }
        else over = 0;
        if (Math.Abs(to - zoom.To) > .02) Sfx.Play("map_zoom", pitch: way > 0 ? 1.06f : .94f, gap: .07f); zoom.To = to;
    }
    /// <summary>The world in play that stands nearest to a canvas point.</summary>
    World? WorldNear(Vector2 at, float most) => solar.Planets.Where(p => p.World is { } w && Open(w)).Select(p => (p.World, Far: at.DistanceTo(p.Screen) - p.Px)).Where(p => p.Far < most).OrderBy(p => p.Far).FirstOrDefault().World;

    // ------------------------------------------------------------ dragging

    void Grab() { held = grip == Grip.Turn && face != null && face == Current && surface && Firm(mouse) && PointAt(mouse, out var la, out var lo) ? (la, lo) : null; }
    /// <summary>Whether the ground at a point is steep enough towards the player to hold on to.</summary>
    bool Firm(Vector2 at) => unroll.X > .5 || at.DistanceTo(Disc) < DiscSize * .88f;
    void Drag(Vector2 by)
    {
        dirty = true;
        if (grip == Grip.Move) { panX.X += by.X; panY.X += by.Y; return; }
        if (Current == null) { float slow = MathF.Exp((float)-zoom.X); swing.X -= by.X * .0026 * slow; tilt.X += by.Y * .0020 * slow; return; }
        if (held is { } g && Firm(mouse))
        {
            // What was grabbed goes back under the pointer. A few rounds are enough, because turning the globe up or down also moves the ground a little sideways.
            for (int i = 0; i < 5; i++) { if (!PointAt(mouse, out var la, out var lo)) break; lon.X += Math.Clamp(Projection.Wrap(g.Lon - lo), -.8, .8); lat.X += Math.Clamp(g.Lat - la, -.5, .5); SetTurn(); }
        }
        else { double k = 1.25 / DiscSize; if (unroll.X > .5) k = 1 / Per; lon.X -= by.X * k; lat.X += by.Y * k; SetTurn(); Grab(); }
        lon.To = lon.X; lat.To = lat.X; moved = true;
    }

    // ------------------------------------------------------------ pointing

    void Click(Hot h)
    {
        if (h.World is { } w) { if (Open(w)) { if (w == Current) ShowWorld(w); else Go(w); } }
        else if (h.Region >= 0) Picked?.Invoke(h.Region);
    }
    Vector2 rested;   // where the pointer was the last time. If the map moves below it, nobody has touched anything, and nothing is heard
    void Hover()
    {
        var h = mouseIn ? HotAt(mouse) : Hot.None; if (h.World is { } w && !Open(w)) h = Hot.None;
        if (h != hover) { if (h.Any && !Playing && !showcase && trip == null && steer == default && mouse != rested) Sfx.Play("ui_hover", -4, h.World != null ? .8f : 1, gap: .08f); hover = h; hovering = 0; tip.Visible = false; dirty = true; } rested = mouse; var sight = mouseIn ? SightAt(mouse) : null; if (sight != watched) { watched = sight; hovering = 0; tip.Visible = false; } MouseDefaultCursorShape = h.Any ? CursorShape.PointingHand : CursorShape.Arrow;
    }
    /// <summary>Lights up a world as if the pointer were on it, for its picture in the bar below.</summary>
    public void Hint(World? w) { hinted = w; dirty = true; if (w is { } x) Preload(x); }
    World? hinted;
    /// <summary>After a moment over the same thing, a card beside the pointer tells more about it. The pictures of a world are fetched as soon as somebody shows interest in it.</summary>
    void Point(float dt)
    {
        // The panel at the side already tells everything about the selected province.
        if (watched is { } sight && grip == Grip.None && mouseIn && trip == null && !Playing && !showcase)
        {
            if (hovering < Patience && (hovering += dt) >= Patience) tip.ShowSight(sight.Info.Name, sight.Info.Kind, sight.Info.Text, new Rect2(room.Position - Origin, room.Size), mouse - Origin); return;
        }
        if (!hover.Any || hover.From != null || grip != Grip.None || !mouseIn || trip != null || Playing || showcase || hover.Region >= 0 && hover.Region == Selected) { hovering = 0; tip.Visible = false; return; }
        if (hovering >= Patience) return; hovering += dt; if (hover.World is { } near && hovering > .12f) Preload(near); if (hovering < Patience) return; var all = new Rect2(room.Position - Origin, room.Size);
        if (hover.World is { } w)
        {
            var p = solar.Of(w); var keep = face == null ? new Rect2(p.Screen, default).Grow(p.Px) : new Rect2(mouse, default).Grow(30); foreach (var n in names) if (face == null && n.Planet == p) keep = keep.Merge(n.Box); keep.Position -= Origin; tip.ShowWorld(this, w, all, keep);
        } else tip.ShowRegion(this, hover.Region, OwnerOf(hover.Region), View != null && hover.Region < View.Regions.Count ? View.Regions[hover.Region] : null, all, mouse - Origin, MarkOf(hover.Region) is { Vis: > .3f } m ? new Rect2(m.At - Origin - new Vector2(m.Half, m.Top), new Vector2(m.Half * 2, m.Top + m.Low)).Grow(6) : default);
    }
    const float Patience = .4f; float hovering; MapTip tip = null!;
    /// <summary>The province or world at a canvas point: first what is drawn on top, then moons and stations, then the ground. During a flight every world in sight can be clicked.</summary>
    Hot HotAt(Vector2 at)
    {
        if (Playing || diving >= 0) return Hot.None;
        if (ink > .5f) for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].Area.HasPoint(at)) return zones[i].What;
        if (face != null && face == Current && Current == built)
        {
            if (FleetAt(at) is >= 0 and var land) return new(land, null);
            foreach (var s in sats) { float d = at.DistanceTo(s.At) / s.Unit; if (s.Pop > .5f && (s.Region == Dockyards ? d < s.Extent && d > 1.35f : d < Math.Max(s.Extent, 14 / s.Unit))) return new(s.Region, null); }
            if (PointAt(at, out var la, out var lo)) return new(Ground(la, lo), null);
        }
        if (Current != null && trip == null) return Hot.None;
        MapSolar.Planet? best = null; float near = 1e9f;
        foreach (var p in solar.Planets) if (p.World is { } w && w != Current && p.Px > 0) { float d = at.DistanceTo(p.Screen) - Math.Max(p.Px * 1.1f, 14); if (d < 0 && p.Px < near) { near = p.Px; best = p; } }
        if (best is { World: { } on }) return new(-1, on);
        return face == null && Current == null && ink > .5f ? LaneAt(at) : Hot.None;
    }
    /// <summary>The fleet lane at a point of the Solar System. A click leads along it to the end that is farther away.</summary>
    Hot LaneAt(Vector2 at)
    {
        float near = 9; var hot = Hot.None;
        foreach (var (a, b) in Lanes()) { int n = Lane(a, b); for (int i = 1; i < n; i++) { float d = at.DistanceTo(Geometry2D.GetClosestPointToSegment(at, way[i - 1], way[i])); if (d < near) { near = d; hot = i < n / 2 ? new(-1, b, a) : new(-1, a, b); } } }
        return hot;
    }
}
