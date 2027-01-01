using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>Mouse and keys on the map. Left holds what is under the pointer, right and middle turn the view where there is one to turn (MapHand.cs), and the wheel leads all the way from the Solar System down to a city and back.</summary>
public partial class MapStage
{
    /// <summary>What lies under the pointer. A fleet lane is a way to a world too, and From is its other end.</summary>
    readonly record struct Hot(int Region, World? World, World? From = null) { public static readonly Hot None = new(-1, null); public bool Any => Region >= 0 || World != null; }
    Vector2 mouse, steer; bool mouseIn; Hot hover = Hot.None; double went = -9;   // went: when the last click has sent the camera to another world

    public override void _GuiInput(InputEvent e)
    {
        if (showcase || Playing) return;
        if (e is InputEventMouse m) { mouse = m.Position + Origin; mouseIn = true; }
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle, Pressed: true } b:
                GetViewport().GuiReleaseFocus(); AcceptEvent(); if (grip != Grip.None) { Press(b.ButtonIndex); break; } bool twice = b.DoubleClick && b.ButtonIndex == MouseButton.Left && !far;   // a drag and a quick press after it are no double click
                if (twice && clock - went < .6) break;   // the second half of a double click on a world, which is already on its way
                var under = twice ? HotAt(mouse) : Hot.None; if (under.Region >= 0) Enter(under.Region); else if (twice && Current == null && !under.Any) ShowWorld(null); else Press(b.ButtonIndex); break;
            case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle } b: if (!down.Contains(b.ButtonIndex)) break; if (Release(b.ButtonIndex) && b.ButtonIndex == MouseButton.Left) Click(HotAt(mouse)); else if (grip == Grip.None) Hover(); AcceptEvent(); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } b: Wheel(b); AcceptEvent(); break;
            case InputEventMagnifyGesture g: Wheel(g.Factor > 1 ? 1 : -1, Math.Abs(MathF.Log(Math.Max(g.Factor, .1f))) / Notch); AcceptEvent(); break;
            case InputEventPanGesture g: Wheel(g.Delta.Y < 0 != Settings.Backwards ? 1 : -1, Math.Abs(g.Delta.Y) * .3f); AcceptEvent(); break;
            case InputEventMouseMotion: Move(); break;
        }
    }
    void Move() { if (grip == Grip.None) Hover(); else far |= mouse.DistanceTo(pressed) > 5; if (mouse.DistanceTo(lay) >= 4) stirred = true; }
    /// <summary>A second click goes one step nearer: from the whole world to the province, and from there into its city.</summary>
    void Enter(int region) { if (zoom.To > .55) Visit?.Invoke(region); else { Focus(region, true); Sfx.Play("map_turn", 0, 1.1f, gap: .3f); } }

    /// <summary>How many pixels the player has moved the map since the match began, by hand or with the keys, and by how many notches the zoom. The lessons want to know, and any way of doing it counts.</summary>
    public float Strokes { get; private set; } public float Notches { get; private set; }
    /// <summary>Whether the player is moving the map right now.</summary>
    public bool InHand => grip != Grip.None || steer != default;
    /// <summary>The keys that are held down. They wait until a flight has arrived.</summary>
    void Listen(float dt)
    {
        steer = default; if (!Steering || showcase || filming || trip != null || diving >= 0 || Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Alt)) { pushed = 0; return; }
        static float On(params ReadOnlySpan<Key> keys) { foreach (var k in keys) if (Input.IsKeyPressed(k)) return 1; return 0; }
        steer = new Vector2(On(Key.D, Key.Right) - On(Key.A, Key.Left), On(Key.W, Key.Up) - On(Key.S, Key.Down)).LimitLength(1); if (steer != default) { Strokes += 400 * dt; if (!Dragging) Yield(); }
        // Whoever holds plus or minus goes on, as far as this place reaches.
        float near = On(Key.Plus, Key.Equal, Key.KpAdd) - On(Key.Minus, Key.KpSubtract); if (near == 0) pushed = 0; else if ((pushed += dt) > .25f) { float by = 1.8f / Notch * dt; zoom.To += near * by * Notch; Notches += by; other = null; }
    }
    float pushed;   // for how long plus or minus has been held
    public override void _UnhandledKeyInput(InputEvent e) { if (e is InputEventKey { Pressed: true, Echo: false, CtrlPressed: false, AltPressed: false } k && Steering && !showcase && IsVisibleInTree()) Tap(k.Keycode); }
    /// <summary>A short press of plus or minus is a good step around the middle, and at the end of the zoom it leads on like a notch of the wheel.</summary>
    void Tap(Key k) { int way = k is Key.Plus or Key.Equal or Key.KpAdd ? 1 : k is Key.Minus or Key.KpSubtract ? -1 : 0; if (way != 0 && trip == null && !filming) Wheel(way, 1.5f, true); }
    static bool Steers(Key k) => k is Key.W or Key.A or Key.S or Key.D or Key.Up or Key.Down or Key.Left or Key.Right or Key.Plus or Key.Equal or Key.KpAdd or Key.Minus or Key.KpSubtract;

    // ------------------------------------------------------------ the wheel

    float Notch => Current == null ? .20f : .157f; Border edge; World? toward; Stay whence; int drift; double deaf = -9;   // one notch in the logarithm of the zoom; the world that the wheel is being turned towards, and the Solar System before that began; the turn of the wheel that goes along with the flight; and until when the wheel does nothing after an arrival
    const double Pause = .35; int spun; double spunAt = -9; bool spent; float ticked;   // one turn of the wheel: which way it goes and when its last notch came. It ends when the wheel rests for a moment or turns round. Spent: it has already led to this place
    void Wheel(InputEventMouseButton b) => Wheel(b.ButtonIndex == MouseButton.WheelUp != Settings.Backwards ? 1 : -1, b.Factor > 0 ? b.Factor : 1);
    /// <param name="by">In notches. How far one of them leads is a matter of taste, but at the borders everybody needs the same number.</param>
    /// <param name="keys">Plus and minus do the same without a pointer: around the middle, and to the selected city.</param>
    void Wheel(int way, float by, bool keys = false)
    {
        // However long one turn of the wheel is, it leads to one place. There it may go on to the end of the zoom, but not through the next border.
        if (way != spun || clock - spunAt > Pause) spent = false; (spun, spunAt) = (way, clock);
        if (clock < deaf && !keys || diving >= 0 && trip == null) return; if (Playing) seized = true; Notches += by; float step = Notch * (keys ? 1 : Settings.Wheel);
        if (trip != null)
        {
            // Along with the flight it gets faster. Against it the first notch brakes, and the second turns the camera back.
            if (way == drift) { if (!rising) haste.To = Math.Min(haste.To + .25 * by, 2); return; }
            if (Playing) return; if (!edge.Push(way, by, Full)) { haste.To = .35; return; }
            var was = Current; if (diving >= 0) Up(); else if (rising) Visit?.Invoke(shroud); else { Go(way > 0 && HotAt(mouse).World is { } on && Open(on) ? on : left); left = was; } drift = way; return;
        }
        // The Solar System has no way out, and it leads only to the world under the pointer, at the third notch towards it. A world leads out to the Solar System, and in to the city under the pointer or to the selected one.
        var hot = keys ? Hot.None : HotAt(mouse); double most = Math.Log(Most), to = zoom.To + way * by * step, beyond = way > 0 ? to - most : -to; var goal = Current == null && way > 0 && hot is { World: { } w, From: null } && Open(w) ? w : (World?)null; int town = -1;
        if (Current != null && way > 0) { town = hot.Region; if (town < 0 && Selected >= 0 && Lore.Regions[Selected].World == Current) town = Selected; }
        if (goal != toward) { toward = goal; edge.Clear(); } if (goal != null && edge.Over == 0) whence = Here; if (goal != null) Preload(goal.Value); else if (beyond <= 1e-6) edge.Clear();
        // Nobody can want to go beyond an end that the picture has not come near to.
        bool seen = way < 0 ? zoom.X < .2 : zoom.X > most - .2, shut = Playing || spent || !seen || (way < 0 ? Current == null : town < 0);
        if (goal != null ? edge.Push(way, by, Full + 1) : beyond > 1e-6 && edge.Push(way, (float)Math.Min(by, beyond / step), shut: shut, notches: Full)) { if (goal != null) { Go(goal); kept[Page(null)] = whence; } else if (way < 0) Go(null); else Visit?.Invoke(town); return; }
        // What lies under the pointer stays there, also where the picture only gives way.
        void Hold() { Yield(); toward = goal; if (steer == default) Stop(); pin = keys || !mouseIn ? null : Current == null ? (Hub(mouse), true) : (mouse, Skies(mouse)); }
        to = Math.Clamp(to, 0, most); if (to == zoom.To) { if (way > 0 && zoom.X < most + .002) Hold(); else if (Current == null && way < 0 && Off != default && edge.Over > .9f) { panning = true; offX.To = offZ.To = 0; } return; }
        if ((ticked += (float)Math.Abs(to - zoom.To)) >= (by < .5f ? .1f : .02f)) { ticked = 0; Sfx.Play("map_zoom", pitch: way > 0 ? 1.06f : .94f, gap: .07f); }   // a touchpad ticks like a wheel, and not with every small step
        zoom.To = to; other = null; if (!keys || !aiming && !panning) Hold();
    }
    const float Full = Border.Notches - .25f;   // a last bit of zoom before the end does not cost a whole notch

    // ------------------------------------------------------------ pointing

    void Click(Hot h)
    {
        if (h.World is { } w) { if (Open(w)) { went = clock; if (w == Current) ShowWorld(w); else Go(w); } }
        else if (h.Region >= 0) Picked?.Invoke(h.Region);
    }
    Vector2 rested, lay; bool stirred;   // where the pointer was the last time, where it was when the map last moved below it, and whether somebody has really moved it since. If only the map moves, nothing is heard and no card opens
    void Calm() { lay = mouse; stirred = false; }
    void Hover()
    {
        var h = mouseIn ? HotAt(mouse) : Hot.None; if (h.World is { } w && !Open(w)) h = Hot.None;
        if (h != hover) { if (h.Any && !Playing && !showcase && trip == null && steer == default && mouse != rested) Sfx.Play("ui_hover", -4, h.World != null ? .8f : 1, gap: .08f); hover = h; hovering = 0; tip.Visible = false; dirty = true; if (mouse == rested) Calm(); } rested = mouse; var sight = mouseIn ? SightAt(mouse) : null; if (sight != watched) { watched = sight; hovering = 0; tip.Visible = false; } MouseDefaultCursorShape = h.Any ? CursorShape.PointingHand : CursorShape.Arrow;
    }
    /// <summary>Lights up a world as if the pointer were on it, for its picture in the bar below.</summary>
    public void Hint(World? w) { hinted = w; dirty = true; if (w is { } x) Preload(x); }
    World? hinted;
    /// <summary>After a moment over the same thing, a card beside the pointer tells more about it. The pictures of a world are fetched as soon as somebody shows interest in it.</summary>
    void Point(float dt)
    {
        // The panel at the side already tells everything about the selected province.
        if (watched is { } sight && grip == Grip.None && stirred && mouseIn && trip == null && !Playing && !showcase)
        {
            if (hovering < Patience && (hovering += dt) >= Patience) tip.ShowSight(sight.Info.Name, sight.Info.Kind, sight.Info.Text, new Rect2(room.Position - Origin, room.Size), mouse - Origin); return;
        }
        if (!hover.Any || hover.From != null || grip != Grip.None || !stirred || !mouseIn || trip != null || Playing || showcase || hover.Region >= 0 && hover.Region == Selected) { hovering = 0; tip.Visible = false; return; }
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
        if (ink > .3f) for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].Area.HasPoint(at)) return zones[i].What;
        if (face != null && face == Current && Current == built)
        {
            if (FleetAt(at) is >= 0 and var land) return new(land, null);
            foreach (var s in sats) { float d = at.DistanceTo(s.At) / s.Unit; if (s.Pop > .5f && (s.Region == Dockyards ? d < s.Extent && d > 1.35f : d < Math.Max(s.Extent, 14 / s.Unit))) return new(s.Region, null); }
            if (PointAt(at, out var la, out var lo)) return new(Ground(la, lo), null);
        }
        if (Current != null && trip == null) return Hot.None;
        // Of the planets that lie behind each other here, the pointer is on the nearest one. Only beside all of them it counts for a small one that is easy to miss.
        MapSolar.Planet? best = null; float near = 1e9f;
        foreach (var p in solar.Planets) if (p.World is { } w && w != Current && p.Px > 0 && at.DistanceTo(p.Screen) is var d && d < Math.Max(p.Px * 1.1f, 14)) { float rank = d < p.Px && !p.Hollow ? p.Seen.Length() - 1e6f : p.Px; if (rank < near) { near = rank; best = p; } }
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
