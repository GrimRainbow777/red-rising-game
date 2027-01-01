using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// The hand on the map. What it takes stays under the pointer, what it throws rolls on, and the wheel brings nearer what lies under the pointer.
/// It can hold a globe, its flat map, the whole picture or the plane of the orbits, and it can turn the view. For each of these there is one place below that takes, pulls, rolls and zooms.
/// Everything is measured with the camera at rest, so that a hand can take hold while a flight comes to its end.
/// </summary>
public partial class MapStage
{
    /// <summary>What the hand does. Waits: a button is down, but nothing has been dragged yet. Plane: the plane of the orbits. Orbit: the view goes round the middle of the picture, and nothing is held.</summary>
    enum Grip { None, Waits, Globe, Flat, Picture, Plane, Orbit }
    Grip grip; readonly List<MouseButton> down = []; Vector2 pressed, carried; bool far, caught; double stood; Throw thrown;   // down: the button that was pressed last counts, and the one before it goes on when that comes up. Far: the pointer has left the place where the button went down, and stood says until when it was there. Caught: this press is no click, because it has stopped something that was rolling or is not the only one
    bool Dragging => grip > Grip.Waits;
    /// <summary>A flight cannot be steered by hand until it has nearly arrived, and a dive leads to its city.</summary>
    bool Steerable => diving < 0 && (trip == null || trip.T >= .6f);

    /// <summary>A button goes down. That alone changes nothing, except that a hand on something that rolls stops it.</summary>
    void Press(MouseButton b)
    {
        down.Remove(b); down.Add(b); if (grip != Grip.None) { caught = true; if (Dragging) Take(mouse); return; }
        grip = Grip.Waits; pressed = mouse; stood = clock; far = caught = false; if (trip != null || aiming || panning) return;
        double fast = Current == null ? Math.Sqrt(offX.V * offX.V + offZ.V * offZ.V) * PerUnit + Math.Sqrt(swing.V * swing.V + tilt.V * tilt.V) / Round : Math.Sqrt(panX.V * panX.V + panY.V * panY.V); if (Unrolls) fast += Math.Sqrt(lon.V * lon.V + lat.V * lat.V) * PerTurn; if (fast > 0) { caught = fast > 40; Stop(); }
    }
    /// <summary>The button comes up. True if that was a click: the pointer has stayed where it was, and nothing was caught.</summary>
    bool Release(MouseButton b)
    {
        // What the hand has done since the last frame counts too. A short flick may be over before there was a frame at all.
        bool click = !far && !caught, last = down[^1] == b; if (grip == Grip.Waits && far && last && Steerable) Take(trip == null ? pressed : mouse); down.Remove(b); if (down.Count > 0) { if (last && Dragging) Take(mouse); return false; }
        if (Dragging) { double end = clock + lastDt; if (mouse != carried) { Pull(); thrown.Note(end, Held.X, Held.Y, true); } if (Settings.Rolls) Speed = thrown.Speed(end, PerHeld, most: grip == Grip.Orbit ? 420 : 2400); } LetGo(); return click;
    }
    void LetGo() { down.Clear(); if (grip == Grip.None) return; grip = Grip.None; dirty = true; MouseDefaultCursorShape = CursorShape.Arrow; }
    void Stop() => lon.V = lat.V = panX.V = panY.V = swing.V = tilt.V = offX.V = offZ.V = 0;
    /// <summary>The player moves the map. Whatever it was still doing by itself ends here.</summary>
    void Yield() { aiming = panning = false; framed = -1; other = null; pin = null; toward = null; lon.To = lon.X; lat.To = lat.X; panX.To = panX.X; panY.To = panY.X; swing.To = swing.X; tilt.To = tilt.X; offX.To = offX.X; offZ.To = offZ.X; if (Playing) seized = true; }

    /// <summary>Called in every frame. The hand takes hold as soon as the pointer has really moved, and from then on everything follows it.</summary>
    void Handle()
    {
        for (int i = down.Count - 1; i >= 0; i--) if (!Input.IsMouseButtonPressed(down[i])) Release(down[i]); if (grip == Grip.None) return;   // a button came up where nobody has seen it
        if (grip == Grip.Waits) { if (!far || !Steerable) { stood = clock; return; } Take(trip == null ? pressed : mouse); }
        bool moves = mouse != carried; Strokes += mouse.DistanceTo(carried); Pull(); thrown.Note(clock, Held.X, Held.Y, moves);
    }
    void Take(Vector2 at)
    {
        double from = grip == Grip.Waits ? stood : clock; Yield(); Stop(); tip.Visible = false; dirty = true; carried = at;
        grip = Current == null ? down[^1] == MouseButton.Left ? Grip.Plane : Grip.Orbit : !Unrolls || (zoom.X > .05 || Pan.Length() > 4) && Skies(at) ? Grip.Picture : unroll.X > .5 ? Grip.Flat : Grip.Globe;
        switch (grip) { case Grip.Globe: TakeGlobe(at); break; case Grip.Flat: TakeFlat(at); break; case Grip.Picture: TakePicture(at); break; case Grip.Plane: hook = Floor(at); break; }
        thrown.Clear(from, Held.X, Held.Y); MouseDefaultCursorShape = grip == Grip.Orbit ? CursorShape.Move : CursorShape.Drag;
    }
    void Pull() { switch (grip) { case Grip.Globe: PullGlobe(); break; case Grip.Flat: PullFlat(); break; case Grip.Picture: PullPicture(); break; case Grip.Plane: PullPlane(); break; case Grip.Orbit: PullOrbit(mouse - carried); break; } carried = mouse; }
    /// <summary>One frame without a hand: things go where they are aimed, follow the keys, or roll on.</summary>
    void Roll(float dt)
    {
        if (Current == null) { if (grip != Grip.Plane) RollPlane(dt); if (grip != Grip.Orbit) RollOrbit(dt); return; } if (grip is not (Grip.Globe or Grip.Flat)) RollGround(dt); if (grip != Grip.Picture) RollPicture(dt);
    }
    /// <summary>The picture has become larger by a factor. What lies under a point of the canvas stays there.</summary>
    void Near(Vector2 at, bool sky, float by) { if (sky) NearPicture(at, by); else if (unroll.X > .5) NearFlat(at, by); else NearGlobe(at, by); }

    /// <summary>The two numbers that the hand changes, how many pixels one of them has, and the speed that they keep when it lets go.</summary>
    (double X, double Y) Held => grip switch { Grip.Globe or Grip.Flat => (lon.X, lat.X), Grip.Orbit => (swing.X, tilt.X), Grip.Plane => (offX.X, offZ.X), _ => (panX.X, panY.X) };
    double PerHeld => grip switch { Grip.Globe or Grip.Flat => PerTurn, Grip.Orbit => 1 / Round, Grip.Plane => PerUnit, _ => 1 };
    (double X, double Y) Speed { set { switch (grip) { case Grip.Globe or Grip.Flat: (lon.V, lat.V) = value; break; case Grip.Orbit: (swing.V, tilt.V) = value; break; case Grip.Plane: (offX.V, offZ.V) = value; break; default: (panX.V, panY.V) = value; break; } } }

    static void Fade(ref Spring x, ref Spring y, float dt, double per) { if (Settings.Rolls) Throw.Roll(ref x.X, ref y.X, ref x.V, ref y.V, dt, per); else { x.Coast(0, 14, dt); y.Coast(0, 14, dt); } x.To = x.X; y.To = y.X; }
    /// <summary>Holds a number between two limits, but lets a hand pull it a little beyond them.</summary>
    static double Elastic(double x, double lo, double hi, double give) => x > hi ? hi + give * (1 - Math.Exp((hi - x) / give)) : x < lo ? lo - give * (1 - Math.Exp((x - lo) / give)) : x;

    /// <summary>The lens before a world as it is when no flight is on its way, and the pixels that one radian of ground has in front of it.</summary>
    Lens Resting { get { var w = Current!.Value; var l = WorldLens(w, w == built ? Unrolled : 0); l.Centre += Pan; l.Focal *= (float)Math.Exp(zoom.X); return l; } }
    double PerTurn => Resting.Focal / (MapGeo.Away - 1);
    /// <summary>Whether there is no ground at a point of the canvas, but the sky, a moon or a station.</summary>
    bool Skies(Vector2 at) => !Unrolls || HotAt(at).Region is >= 0 and var r && Lore.Regions[r].Satellite || !PointAt(at, out _, out _);

    // ------------------------------------------------------------ the globe

    static readonly double Steepest = MapGeo.Rad(75);   // how far north or south the globe can be turned
    Hand hand; Vector2 OnDisc(Vector2 at) { var l = Resting; return (at - l.Centre) / (l.Focal * MapGeo.LimbScale); }
    void TakeGlobe(Vector2 at) => hand.Take(OnDisc(at), lon.X, lat.X);
    void PullGlobe() { hand.Pull(OnDisc(mouse), ref lon.X, ref lat.X, Steepest); lon.To = lon.X; lat.To = lat.X; }
    void NearGlobe(Vector2 at, float by) { var q = OnDisc(at); var h = new Hand(); h.Take(q * by, lon.X, lat.X, true); h.Pull(q, ref lon.X, ref lat.X, Steepest); lon.To = lon.X; lat.To = lat.X; }
    void RollGround(float dt)
    {
        if (showcase) { if (aiming && Math.Abs(lat.X - lat.To) < .01) aiming = false; lon.Coast(-.045, 2, dt); lat.To = Unrolls ? .20 : .34; lat.Step(2, dt); return; }
        if (aiming) { double rate = diving >= 0 ? 9 : 5.5; lon.Step(rate, dt); lat.Step(rate, dt); aiming = lon.V != 0 || lat.V != 0 || lon.X != lon.To || lat.X != lat.To; return; }
        if (!Unrolls) { lon.Coast(-.02, 4.2, dt); return; }   // a gas giant always turns a little
        if (steer != default) { var way = steer * (1.15f / MathF.Exp((float)zoom.X * .8f)); lon.Coast(way.X, 6, dt); lat.Coast(way.Y, 6, dt); } else if (lon.V != 0 || lat.V != 0) Fade(ref lon, ref lat, dt, PerTurn);
        if (shroud < 0) { double most = Tilts(zoom.X, Unrolled); lat.Keep(-most, most, dt); }
    }

    // ------------------------------------------------------------ the flat map

    (double Lon, double Lat) ground;   // what the hand holds there
    /// <summary>How far north or south the middle of the picture may be. On the flat map there is nothing to see beyond its upper and lower edge.</summary>
    double Tilts(double near, float flat) { var w = Current!.Value; double per = WorldLens(w, 1).Focal * Math.Exp(near) / (MapGeo.Away - 1) * Arrange(w).Tall, free = Math.Max(0, MapGeo.Rad(Projection.FlatEdge + 2) - room.Size.Y / 2 / per); return Steepest + (free - Steepest) * MapGeo.Ease(flat); }
    void TakeFlat(Vector2 at) { var d = at - Resting.Centre; double per = PerTurn; ground = (lon.X + d.X / per, lat.X - d.Y / per / turn.Stretch); }
    void PullFlat()
    {
        var d = mouse - Resting.Centre; double per = PerTurn, tall = per * turn.Stretch, most = Tilts(zoom.X, Unrolled); lon.X = lon.To = ground.Lon - d.X / per; lat.X = lat.To = Elastic(ground.Lat + d.Y / tall, -most, most, 60 / tall);
    }
    void NearFlat(Vector2 at, float by) { var d = (at - Resting.Centre) * (by - 1); double per = PerTurn; lon.X += d.X / per; lat.X -= d.Y / per / turn.Stretch; lon.To = lon.X; lat.To = lat.X; }

    // ------------------------------------------------------------ the picture: moons and stations, and a world without ground

    Vector2 hook; int framed = -1;   // the point of the unshifted picture, or of the plane of the orbits, that the hand holds, and the moon or station that stays in the middle until the player moves the map
    void TakePicture(Vector2 at) => hook = (at - Resting.Centre) * (float)Math.Exp(-zoom.X);
    void PullPicture()
    {
        var to = mouse - (Resting.Centre - Pan) - hook * (float)Math.Exp(zoom.X); var (lo, hi) = Shifts(); panX.X = panX.To = Elastic(to.X, lo.X, hi.X, 60); panY.X = panY.To = Elastic(to.Y, lo.Y, hi.Y, 60);
    }
    void NearPicture(Vector2 at, float by) { var d = (at - Resting.Centre) * (1 - by); panX.X += d.X; panY.X += d.Y; panX.To = panX.X; panY.To = panY.X; }
    void RollPicture(float dt)
    {
        if (framed >= 0 && zoom.To < .4) { framed = -1; panning = true; panX.To = panY.To = 0; }   // from farther away the whole world is shown again
        if (framed >= 0 && Framed(framed, zoom.To) is var to && to.DistanceTo(Pan) > .5f) { panning = true; (panX.To, panY.To) = (to.X, to.Y); }
        if (panning) { panX.Step(7, dt, .01); panY.Step(7, dt, .01); panning = panX.X != panX.To || panY.X != panY.To; return; }
        if (steer != default && !Unrolls) { panX.Coast(steer.X * -640, 6, dt); panY.Coast(steer.Y * 640, 6, dt); } else if (Pan == default) return; else Fade(ref panX, ref panY, dt, 1);
        if (trip != null || unroll.X != unroll.To) return; var (lo, hi) = Shifts(); panX.Keep(lo.X, hi.X, dt); panY.Keep(lo.Y, hi.Y, dt);
    }
    /// <summary>How far the picture may be shifted: as far as it is larger than its frame, a little more where there is no globe to turn, and far enough to bring every moon to the middle and to look around there, once the camera is near.</summary>
    (Vector2 Lo, Vector2 Hi) Shifts()
    {
        var mid = Resting.Centre - Pan; float n = Math.Max(0, (float)Math.Exp(zoom.X) - 1), k = MapGeo.Smooth(0, .4f, (float)zoom.X); var more = Vector2.One * (Unrolls ? 0 : 110); Vector2 lo = (mid - room.End) * n - more, hi = (mid - room.Position) * n + more;
        if (k > 0 && Current is { } w) foreach (int r in MoonsOf(w)) { var p = Framed(r, zoom.X) * k; var around = room.Size * (.3f * k); lo = lo.Min(p - around); hi = hi.Max(p + around); } return (lo, hi);
    }
    /// <summary>The shift that brings a moon or station to the middle of the free picture.</summary>
    Vector2 Framed(int region, double near)
    {
        var w = Lore.Regions[region].World; var mid = Resting.Centre - Pan; int k = Array.IndexOf(MoonsOf(w), region); var spot = spotsGlobe[k].Lerp(spotsMap[k], w == built ? MapGeo.Ease(Unrolled) : 0); return room.GetCenter() - mid - (new Vector2(spot.X, spot.Y) - mid) * (float)Math.Exp(near);
    }

    // ------------------------------------------------------------ the Solar System: the plane of the orbits, and the way round it

    const float Widest = 17, Lowest = .42f, Highest = 1.25f; const double Round = .0045, Rising = .0035;   // how far from the Sun the middle of the picture may be: as far as Saturn. How steeply the camera looks down, and the radians for one pixel, sideways and up
    /// <summary>Pixels for one unit of the plane in the middle of the picture.</summary>
    double PerUnit => wide.Lens.Focal / wide.At.Length() * Math.Exp(zoom.X);
    /// <summary>The place on the plane of the orbits under a point of the canvas. Behind the last orbit, towards the horizon, it goes away only as fast as it does there, or a small stroke of the hand would throw the whole picture about.</summary>
    Vector2 Floor(Vector2 at)
    {
        var s = Whole(); var c = s.Camera; var d = s.Turn * s.Lens(default).Ray(at); var way = new Vector2(d.X, d.Z); float run = Math.Max(way.Length(), 1e-6f), far = MathF.Sqrt(Math.Max(s.High * s.High - c.Y * c.Y, 0)) + 26, fall = -d.Y / run, least = c.Y / far;
        return new Vector2(c.X, c.Z) + way / run * (fall > least ? c.Y / fall : far * (2 - fall / least));
    }
    void PullPlane() { var by = hook - Floor(mouse); offX.X += by.X; offZ.X += by.Y; if (Bound()) hook = Floor(mouse); offX.To = offX.X; offZ.To = offZ.X; }
    /// <summary>Holds the middle of the picture inside the orbits. True when it was about to leave them.</summary>
    bool Bound()
    {
        double far = Math.Sqrt(offX.X * offX.X + offZ.X * offZ.X); if (far <= Widest) return false; double x = offX.X / far, z = offZ.X / far, v = Math.Max(0, offX.V * x + offZ.V * z);
        offX.X = offX.To = x * Widest; offZ.X = offZ.To = z * Widest; offX.V -= v * x; offZ.V -= v * z; return true;
    }
    void RollPlane(float dt)
    {
        if (panning) { offX.Step(7, dt, 4e-4); offZ.Step(7, dt, 4e-4); panning = offX.X != offX.To || offZ.X != offZ.To; return; }
        if (steer != default)
        {
            // The keys move the picture as fast up and down as sideways, although the plane lies at a slant.
            var (sin, cos) = Math.SinCos(swing.X); double k = 620 / PerUnit, right = steer.X * k, ahead = steer.Y * k / Math.Sin(wide.Tilt + tilt.X); offX.Coast(cos * right - sin * ahead, 6, dt); offZ.Coast(-sin * right - cos * ahead, 6, dt);
        }
        else if (offX.V == 0 && offZ.V == 0) return; else Fade(ref offX, ref offZ, dt, PerUnit); Bound();
    }
    /// <summary>The middle of the picture once the zoom has changed. On the way in, the place that the wheel was turned towards stays where it is on the screen. On the way out everything runs back towards the Sun, which is in the middle again when nothing is left to zoom out.</summary>
    Vector2 Nearer(double from, double to)
    {
        if (to <= from) return from <= 0 || to == from ? Off : Off * (float)((1 - Math.Exp(-to)) / (1 - Math.Exp(-from))); var hub = pin?.At ?? Off; return (hub + (Off - hub) * (float)Math.Exp(from - to)).LimitLength(Widest);
    }
    /// <summary>What the wheel brings nearer: the place under the pointer, or a world very near to it.</summary>
    Vector2 Hub(Vector2 at)
    {
        const float close = 48; float least = close; MapSolar.Planet? best = null; foreach (var p in solar.Planets) if (p.World is { } w && Open(w) && p.Px > 0 && at.DistanceTo(p.Screen) - p.Px is var d && d < least) (least, best) = (d, p);
        return best == null ? Floor(at) : Floor(at).Lerp(Floor(best.Screen), MapGeo.Smooth(close, 4, least));
    }

    void PullOrbit(Vector2 by) { double way = Settings.Mirrored ? -1 : 1; swing.X = swing.To = swing.X - by.X * Round * way; tilt.X = tilt.To = Math.Clamp(tilt.X + by.Y * Rising * way, Lowest - wide.Tilt, Highest - wide.Tilt); }
    void RollOrbit(float dt)
    {
        if (aiming) { swing.Step(6, dt); tilt.Step(6, dt); aiming = swing.X != swing.To || tilt.X != tilt.To; return; }
        if (swing.V == 0 && tilt.V == 0) return; Fade(ref swing, ref tilt, dt, 1 / Round); double to = Math.Clamp(tilt.X, Lowest - wide.Tilt, Highest - wide.Tilt); if (to != tilt.X) { tilt.X = tilt.To = to; tilt.V = 0; }
    }
}
