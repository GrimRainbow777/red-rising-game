using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// The camera of the map. There is one space and one camera: a world on the screen is the planet of the Solar System seen from close by, and a city lies right above its ground.
/// Every frame knows where the camera belongs (Goal). At rest it is there, and after a change a Flight leads it there from wherever it is, so any flight can be turned around at any time.
/// </summary>
public partial class MapStage
{
    Spring roomX, roomY, roomW, roomH; Rect2 room;               // Clear, on its way to its new value, in canvas coordinates
    Spring berthL, berthR;                                       // what a note beside the map takes from the Solar System on the left and on the right
    Spring lon, lat; bool aiming; double lonWas, latWas;          // where the globe on the screen points, in radians, and whether it turns to a goal by itself
    Spring zoom, panX, panY; bool panning; (Vector2 At, bool Sky)? pin;   // the lens: logarithm of the zoom, a shift in pixels, and what stays in place while zooming: a canvas point, with or without ground below it, or a place on the plane of the orbits
    Spring swing, tilt, offX, offZ;                               // the Solar System: how far the camera has gone round the Sun and up or down, and the place on the plane of the orbits that it looks at, measured from the Sun
    Spring unroll; float Unrolled => (float)unroll.X;             // from 0, a globe, to 1, a flat map
    Shot now, before; float lastDt; Flight? trip; Spring haste = new() { X = 1, To = 1 }; World? left; bool rising; double set = -9;   // haste: the wheel drives a flight on or brakes it. Left: the last place where the camera really was. Rising: it comes up from a city. Set: when it has set out for another place
    int diving = -1, shroud = -1; Action? landed;                 // the province whose city the camera is going to, and the one whose clouds are on the screen
    Lens lens; Vector3 ball; float ballSize = 1; Transform3D here = Transform3D.Identity, parked = Transform3D.Identity;   // the world on the screen as the camera sees it; the camera now; and the camera at rest before this world
    Basis skyBase = Basis.FromEuler(new(.25f, .7f, 0)), skyDrift = Basis.Identity;
    const float Closest = 3.6f, ClosestFlat = 5, SolarClosest = 3.16f, TownHigh = .45f;

    Vector2 Pan => new((float)panX.X, (float)panY.X); Vector2 Off => new((float)offX.X, (float)offZ.X); Pose wide;   // wide: the Solar System as it is composed, before the player has changed anything
    float Most => Current == null ? SolarClosest : Flat ? ClosestFlat : Closest;
    /// <summary>How far the player has zoomed in, where 1 is the widest view of a world.</summary>
    float ZoomTo { get => (float)Math.Exp(zoom.To); set { zoom.To = Math.Log(value); pin = null; } }

    // ------------------------------------------------------------ where the camera belongs

    /// <summary>The camera at rest before a world. Plain leaves out what the player has changed by zooming.</summary>
    Shot Front(World w, bool plain = false)
    {
        var p = solar.Of(w); var l = WorldLens(w, w == built ? Unrolled : 0); var s = new Shot { At = p.Centre, Solid = p.Radius, Rise = MathF.Log(p.Radius * (MapGeo.Away - 1)), Zoom = MathF.Log(l.Focal), Centre = l.Centre, Turn = Slant(p) };
        if (!plain) { s.Zoom += (float)zoom.X; s.Centre += Pan; } return s;
    }
    /// <summary>The camera looks down on every world so steeply that no other planet stands behind it, and a little from the side of the Sun. It comes from where the player has looked at the Solar System, so that no flight has to go round half of it.</summary>
    static Quaternion Slant(MapSolar.Planet p) { var (sin, cos) = MathF.SinCos(p.Side); return Quaternion.FromEuler(new(-.98f, p.Side + Math.Clamp(-(p.Centre.X * cos - p.Centre.Z * sin) * .035f, -.4f, .4f), 0)); }
    /// <summary>Elsewhere: the player has moved away from the composed view. Names and fleets keep their usual places there, and only from other sides they need more care. Turning: he is moving it right now, or has a moment ago.</summary>
    bool elsewhere, turning; double lastMove = -9;
    void Notice(bool moves) { if (moved = moves) lastMove = clock; elsewhere = Math.Abs(Projection.Wrap(swing.X)) + Math.Abs(tilt.X) + Math.Abs(zoom.X) + Off.Length() > 1e-3; turning = elsewhere && clock - lastMove < .3; }
    /// <summary>Composes the Solar System for the room that there is now.</summary>
    void Compose() => solar.Fit(wide = solar.View(GetViewportRect().Size, room, (float)berthL.X, (float)berthR.X));
    /// <summary>The camera at rest over the Solar System. The composed lens stays, and the camera itself moves: over the plane of the orbits, round the Sun, up and down, and nearer.</summary>
    Shot Whole() => new()
    {
        At = new((float)offX.X, 0, (float)offZ.X), Rise = MathF.Log(wide.At.Length()) - (float)zoom.X, Zoom = MathF.Log(wide.Lens.Focal), Centre = wide.Lens.Centre, Turn = Basis.FromEuler(new(-(wide.Tilt + (float)tilt.X), (float)swing.X, 0)).GetRotationQuaternion(),
    };
    /// <summary>Close above the city of a province, on the ground or on a moon or station.</summary>
    Shot Below(int region)
    {
        var r = Lore.Regions[region]; var s = Front(r.World, true); s.Centre = room.GetCenter(); if (r.Satellite) { var (at, size) = Moon(region); s.At = s.Camera + s.Turn * at; s.Solid = size * .6f; }
        s.Rise = MathF.Log(TownSize(region) * TownHigh); return s;
    }
    /// <summary>How high the clouds reach over a province.</summary>
    float TownSize(int region) => Lore.Regions[region] is { Satellite: true } ? Moon(region).Size * .8f : solar.Of(Lore.Regions[region].World).Radius * .35f;
    /// <summary>Where a moon or station stands, as the camera at rest sees it, and its size.</summary>
    (Vector3 At, float Size) Moon(int region)
    {
        var w = Lore.Regions[region].World; Arrange(w); int k = Array.IndexOf(MoonsOf(w), region); var l = WorldLens(w, w == built ? Unrolled : 0); var spot = spotsGlobe[k].Lerp(spotsMap[k], w == built ? MapGeo.Ease(Unrolled) : 0); float depth = MoonDepth * solar.Of(w).Radius;
        return (l.At(new(spot.X, spot.Y), depth), spot.Z * ExtentOf(region) * depth / l.Focal);
    }
    Shot Goal => diving >= 0 ? Below(diving) : Current is { } w ? Front(w) : Whole();

    // ------------------------------------------------------------ going there

    /// <summary>How a world looks from a place before it: the ground in the middle, the logarithm of the zoom, and the shift of the picture. For the Solar System: how far round the Sun and how high, the zoom, and the place in the middle.</summary>
    readonly record struct Stay(double Lon, double Lat, double Near = 0, Vector2 Shift = default);
    readonly Dictionary<(World? World, bool Flat), Stay> kept = []; (World?, bool) Page(World? w) => (w, w != null && Flat);   // how each globe, each map and the Solar System were left
    /// <summary>What is on the screen, or will be once it has come to rest.</summary>
    Stay Here => Current != null ? new(Projection.Wrap(lon.To), lat.To, zoom.To, new((float)panX.To, (float)panY.To)) : new(Projection.Wrap(swing.To), tilt.To, zoom.To, panning ? new((float)offX.To, (float)offZ.To) : Nearer(zoom.X, zoom.To));
    /// <summary>Remembers how the player leaves a place. What a flight or a replay has shown on the way does not count.</summary>
    void Keep() { if (trip == null && diving < 0 && !showcase && !Playing) kept[Page(Current)] = Here; }
    void Go(World? w, bool instant = false, Stay? to = null)
    {
        if (w is { } x && !Open(x)) return;
        everShown = true; if (w == Current && diving < 0) return;
        Keep(); LetGo(); if (trip == null || rising) left = Current; if (!instant) set = clock; diving = -1; landed = null; Current = w; hover = Hot.None; tip.Visible = false; dirty = true; edge.Clear(); toward = null; other = null; framed = -1; pin = null; panning = aiming = rising = false; Stop();
        var stay = w is { } on ? to ?? Facing(on) : kept.GetValueOrDefault(Page(null)); zoom.Set(stay.Near); panX.Set(stay.Shift.X); panY.Set(stay.Shift.Y); if (w == null) Stand(stay);
        if (w is { } next)
        {
            // The globe turns to its place while the camera is still on the way.
            Preload(next); var p = solar.Of(next); if (next != built || hold == 0) p.Side = (float)swing.X; lon = new() { X = p.Lon, V = -p.Drift }; lat = new() { X = p.Lat }; AimAt(stay.Lon, stay.Lat); (lonWas, latWas) = (lon.X, lat.X);
        }
        if (instant || !IsInsideTree() || !placed) Snap(); else Launch();
        WorldChanged?.Invoke();
    }
    void Launch(Flight.Pace pace = Flight.Pace.Glide)
    {
        drift = rising || Current == null ? -1 : 1; haste.Set(1); if (Settings.Flights == Trips.None && !showcase) { Snap(); blink.Color = Night; return; }
        // The replay and the menu keep their own calm pace.
        var time = showcase ? new Flight.Time(.50f, .27f, .80f, 1.60f) : Playing ? new(.50f, .27f, .64f, .95f) : Settings.Flights == Trips.Quick ? new(.15f, .095f, .25f, .55f) : new(.30f, .19f, .50f, 1.10f); trip = placed ? new Flight(now, before, lastDt, Goal, built == Current, pace, time) : null; SoundFlight(pace);
    }
    readonly ColorRect blink = new() { Color = Colors.Transparent, MouseFilter = MouseFilterEnum.Ignore };   // covers the cut from one place to the next for a moment, when the player wants no flights
    /// <summary>Puts everything where it belongs at once.</summary>
    void Snap()
    {
        trip = null; deaf = clock + .2; spent = true; if (face != Current) ink = 0;   // without a flight the names of the last place have no time to fade
        if (Current is { } w) { Build(w); hold = 1; lon.Set(lon.To); lat.Set(lat.To); (lonWas, latWas) = (lon.X, lat.X); aiming = false; unroll.Set(Flat && !showcase && surface ? 1 : 0); foreach (var s in sats) s.Pop = 1; }
        else { hold = 0; unroll.Set(0); }
        if (placed) { Compose(); now = before = Goal; }
    }
    /// <summary>Puts the camera into a place over the Solar System at once.</summary>
    void Stand(Stay to) { swing.Set(to.Lon); tilt.Set(to.Lat); zoom.Set(to.Near); offX.Set(to.Shift.X); offZ.Set(to.Shift.Y); }
    void AimAt(double a, double b) { aiming = true; lon.To = lon.X + Projection.Wrap(a - lon.X); lat.To = b; }
    /// <summary>Brings a province to the middle of the picture, on whatever world it is. A moon or a station needs the camera a little nearer for that.</summary>
    /// <param name="close">Moves nearer too, at least to a middle distance.</param>
    /// <param name="told">For the replay: the camera stays as far away as it is, shows a province a little below the middle, and leaves moons where they stand.</param>
    void Aim(int region, bool close = false, bool told = false)
    {
        if (region < 0 || region >= Lore.Regions.Length || (View != null && region >= View.Regions.Count)) return;
        var r = Lore.Regions[region]; bool here = Current == r.World; double near = Math.Max(here ? zoom.To : 0, told ? 0 : close ? Math.Log(2.2) : r.Satellite ? Math.Log(1.6) : 0), b = told ? Math.Clamp(MapGeo.Rad(r.Lat) * (lean > 0 ? 1 : .85) + lean, -1.0, lean > 0 ? 1.25 : 1.0) : MapGeo.Rad(r.Lat);
        if (!here) Go(r.World, to: r.Satellite ? Facing(r.World) with { Near = near, Shift = default } : new(Meridian(r), b, near)); if (Current != r.World) return;
        if (!r.Satellite) { double most = Tilts(near, Flat ? 1 : 0); AimAt(Meridian(r), Math.Clamp(b, -most, most)); } if (told) return;
        other = null; pin = null; zoom.To = near; framed = r.Satellite ? region : -1; var shift = r.Satellite ? Framed(region, near) : default; if (here) { panning = true; (panX.To, panY.To) = (shift.X, shift.Y); } else { panX.Set(shift.X); panY.Set(shift.Y); }
    }
    /// <summary>Goes back to a view of the place on the screen.</summary>
    void Return(Stay to)
    {
        zoom.To = to.Near; pin = null; framed = -1; panning = true; if (Current != null) { AimAt(to.Lon, to.Lat); (panX.To, panY.To) = (to.Shift.X, to.Shift.Y); return; }
        aiming = true; swing.To = swing.X + Projection.Wrap(to.Lon - swing.X); tilt.To = to.Lat; (offX.To, offZ.To) = (to.Shift.X, to.Shift.Y);
    }
    (double Lat, double Near, Vector2 Shift)? other;   // how the world on the screen looked in its other shape, as long as nobody has moved anything since
    /// <summary>The globe has become a flat map, or the other way round. The same ground stays in the middle, as near as before, and doing it twice changes nothing.</summary>
    void Reshape()
    {
        if (!Unrolls || showcase) return; var was = (lat.To, zoom.To, new Vector2((float)panX.To, (float)panY.To)); var to = other ?? (lat.To, zoom.To, default); LetGo();
        double near = Math.Min(to.Near, Math.Log(Most)), most = Tilts(near, Flat ? 1 : 0); int moon = framed; Return(new(lon.To, Math.Clamp(to.Lat, -most, most), near, to.Shift)); framed = moon; other = was;
    }
    /// <summary>Turns the globe so that a city lies right under the camera.</summary>
    void FaceTown(int region)
    {
        framed = -1; other = null; pin = null; panning = true; panX.To = panY.To = 0; var r = Lore.Regions[region]; if (!r.Satellite) AimAt(MapGeo.Rad(r.Lon), MapGeo.Rad(r.Lat));
    }

    /// <summary>How a world looks when it is entered: as it was left, or turned towards the player's own land.</summary>
    Stay Facing(World w)
    {
        if (kept.TryGetValue((w, Flat), out var k)) return k; if (Flat && HasSurface(w)) return new(MapGeo.Rad(MapArt.Of(w).FlatLon), 0);
        var here = Lore.Regions.Where(r => r.World == w && !r.Satellite).ToList(); if (here.Count == 0) return new(0, w == World.Saturn ? .36 : .16);
        List<RegionInfo> next = [];
        // The land next door counts too, because it is where the first orders go.
        if (View != null && !showcase) { var mine = here.Where(r => View.IsMine(r.Id)).ToList(); if (mine.Count > 0) { next = here.Where(r => !View.IsMine(r.Id) && r.Links.Any(View.IsMine)).ToList(); here = mine; } else if (here.FirstOrDefault(r => r.Id == View.Throne) is { } t) here = [t]; }
        var sum = Vector3.Zero; foreach (var r in here) sum += Projection.Unit(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon)) * (1 + r.Forts + r.Credits * .1f); foreach (var r in next) sum += Projection.Unit(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon)) * .8f; if (sum.Length() < .3f) sum = Projection.Unit(.2, MapGeo.Rad(here[0].Lon)); sum = sum.Normalized();
        return new(Math.Atan2(sum.X, sum.Z), Math.Clamp(Math.Asin(sum.Y) * .7, -.6, .6));
    }

    // ------------------------------------------------------------ every frame

    public override void _Process(double delta)
    {
        if (filming && IsVisibleInTree()) { Direct(Math.Min((float)delta, .1f)); if (filming) return; }
        if (!space.Visible || Size.X < 2 || Size.Y < 2) return;
        // A slow frame must not make a flight jump.
        float dt = Math.Min((float)delta, .05f); clock += dt; Room(dt); Direct(Math.Min((float)delta, .1f)); if (filming) return;
        solar.Advance(dt, trip == null); Compose(); if (!placed) { placed = true; now = before = Goal; }
        var (ground, picture) = ((lon.X, lat.X), Picture); Listen(dt); Unroll(dt); Zoom(dt); Handle(); Roll(dt); SetTurn(); solar.Turn((float)(swing.X - picture.Swing), (float)tilt.X); Notice(ground != (lon.X, lat.X) || picture != Picture);
        if (trip != null || grip != Grip.None || moved && (Unrolls || picture != Picture)) Calm(); if (blink.Color.A > 0) blink.Color = blink.Color with { A = MapGeo.Damp(blink.Color.A, 0, 14, dt) };   // a gas giant that turns by itself is no reason to close a card

        var goal = Goal; before = now; lastDt = dt; if (trip == null) now = goal; else { haste.To = 1 + (haste.To - 1) * Math.Exp(-1.5 * dt); haste.Step(10, dt); trip.Step(dt * (float)haste.X); now = trip.Show(goal); if (trip.T >= 1) { trip = null; rising = false; deaf = clock + .2; spent = true; before = before.Onto(goal); } }
        lens = now.Lens(GetViewportRect().Size); here = new(new Basis(now.Turn), now.Camera); cam.Transform = here; Sight(); if (act != null) lens.Centre += Shaken;
        lens.Apply(cam, Math.Min(.02f, now.High * .2f)); Stages(dt); Clouds(dt);

        var goes = Current ?? built; if (goes is { } w)
        {
            // The stars drift a little against the globe that turns in front of them.
            var p = solar.Of(w); float close = MapGeo.Smooth(.2f, .9f, p.Close); skyDrift = (skyDrift * Basis.FromEuler(new((float)(latWas - lat.X) * .13f * close, (float)(lonWas - lon.X) * .13f * close, 0))).Orthonormalized();
        }
        (lonWas, latWas) = (lon.X, lat.X); sky.Show(lens, skyBase * here.Basis * skyDrift, 1);
        if (mouseIn && !Dragging && !showcase && !Playing && (dirty || face == null || moved || trip != null)) Hover();
        UpdateOverlay(dt); ShowFleet(dt); Point(dt); Hear();
#if DEBUG
        Note4Test(dt);
#endif
        if (diving >= 0 && cover.Amount >= .999f && landed is { } there) { landed = null; trip = null; there(); }
    }
    bool moved; (double Zoom, double X, double Y, double Unroll, double Swing, double Tilt, double OffX, double OffZ) Picture => (zoom.X, panX.X, panY.X, unroll.X, swing.X, tilt.X, offX.X, offZ.X);
    void Room(float dt)
    {
        var o = Origin; var want = clear.Size.X > 40 && clear.Size.Y > 40 ? new Rect2(clear.Position + o, clear.Size) : new Rect2(o, Size); if (Playing) want = new Rect2(o + new Vector2(60, 74), Size - new Vector2(120, 74 + 196));   // the panels are away, and the plate of the HC needs the foot of the picture
        var c = want.GetCenter(); if (!placed) { roomX.Set(c.X); roomY.Set(c.Y); roomW.Set(want.Size.X); roomH.Set(want.Size.Y); }
        (roomX.To, roomY.To, roomW.To, roomH.To) = (c.X, c.Y, want.Size.X, want.Size.Y); roomX.Step(9, dt, .01); roomY.Step(9, dt, .01); roomW.Step(9, dt, .01); roomH.Step(9, dt, .01);
        var size = new Vector2((float)roomW.X, (float)roomH.X); room = new(new Vector2((float)roomX.X, (float)roomY.X) - size / 2, size);
        // No world may lie hidden under a note. That is settled before the camera comes to the Solar System, and there the picture stands still, whatever notes come and go.
        if (Current != null || !placed) { var n = Aside; bool left = n.GetCenter().X < c.X; float takes = n.Size.X < 2 || Playing ? 0 : Math.Min((left ? n.End.X - want.Position.X : want.End.X - n.Position.X) - 30, want.Size.X * .3f); berthL.To = left ? Math.Max(0, takes) : 0; berthR.To = left ? 0 : Math.Max(0, takes); if (!placed) { berthL.Set(berthL.To); berthR.Set(berthR.To); } }
        berthL.Step(9, dt, .01); berthR.Step(9, dt, .01);
    }
    /// <summary>Works out how the camera sees the world on the screen.</summary>
    void Sight()
    {
        if ((built ?? Current) is not { } w) return; var p = solar.Of(w); ball = here.AffineInverse() * p.Centre; ballSize = p.Radius;
    }

    /// <summary>The map unrolls once the camera has nearly arrived, and rolls up while it leaves.</summary>
    void Unroll(float dt)
    {
        bool open = Flat && !showcase && Unrolls && built == Current && hold > .5f && (trip == null || trip.T > .5f);
        if ((unroll.To > 0) != open && !showcase && placed && trip == null) Sfx.Play(open ? "ui_unroll" : "ui_roll", gap: .4f); unroll.To = open ? 1 : 0; unroll.Step(open ? 8 : trip != null ? 16 : 7, dt, 4e-3);
    }
    void SetTurn()
    {
        if (built is not { } w) return; var p = solar.Of(w); if (Current == w) { p.Lon = lon.X; p.Lat = (float)lat.X; }
        turn = new Projection { Bend = Math.Max(1 - MapGeo.Ease(Unrolled), Projection.Flattest), Lon = p.Lon, Lat = p.Lat, Tall = surface ? Arrange(w).Tall : 1 };
    }
    Projection turn = new() { Bend = 1 };

    /// <summary>The lens moves towards the wanted zoom, and what lies under the pointer stays there. At both ends the picture gives way a little to the wheel.</summary>
    void Zoom(float dt)
    {
        edge.Step(dt); double most = Math.Log(Most), top = Current == null ? most : most + .1, was = Math.Clamp(zoom.X, 0, top), to = zoom.To = Math.Clamp(zoom.To, 0, most); if (edge.Lean < 0 && to == 0 || edge.Lean > 0 && to == most) zoom.To += .1 * edge.Lean;
        zoom.Step(showcase ? 6 : 19, dt); zoom.To = to; double now = Math.Clamp(zoom.X, 0, top); if (now == was || trip != null) return;
        if (Current == null) { if (!panning && grip != Grip.Plane) { var off = Nearer(was, now); offX.X = offX.To = off.X; offZ.X = offZ.To = off.Y; } } else if (pin is { } p && !Dragging) Near(p.At, p.Sky, (float)Math.Exp(now - was));
    }

    /// <summary>The way down through the clouds. They depend only on how high the camera is, so they open again when the player turns back.</summary>
    void Clouds(float dt)
    {
        if (shroud < 0) { cover.Show(0, 0, default); return; }
        var town = Below(shroud); float high = MathF.Log(Math.Max(now.Camera.DistanceTo(town.At) - town.Solid, 1e-4f) / TownSize(shroud)), amount = MapGeo.Smooth(MathF.Log(3.4f), MathF.Log(.95f), high); cover.Dress(shroud); cover.Show(amount, high, room.GetCenter() - Origin, dt); if (amount <= 0 && diving < 0 && trip == null) shroud = -1;
    }

    // ------------------------------------------------------------ between the canvas and the ground

    /// <summary>Distance from the camera to the middle of the world on the screen, in radii.</summary>
    float Away => -ball.Z / ballSize;
    Vector3 Eye => new(0, 0, Away - 1);
    /// <summary>The middle of the world on the canvas, and its radius there.</summary>
    Vector2 Disc => lens.Screen(ball);
    float DiscSize => lens.Focal / MathF.Sqrt(Math.Max(Away * Away - 1, .01f));
    /// <summary>Canvas pixels for one radius on the ground that faces the camera.</summary>
    float Per => lens.Focal / Math.Max(Away - 1, .01f);
    /// <summary>From the space of the globe, where its nearest point is the origin, to the camera. It leans like MapBody.Stand.</summary>
    Vector3 Seen(Vector3 p) { var lean = new Vector3(ball.X / ball.Z, ball.Y / ball.Z, 1); return ball + (new Vector3(p.X, p.Y, 0) + lean * (p.Z + 1)) * ballSize; }
    bool PointAt(Vector2 at, out double la, out double lo) { var d = lens.Ray(at); d.X += ball.X / ball.Z; d.Y += ball.Y / ball.Z; return turn.Hit(Eye, d, out la, out lo); }
}
