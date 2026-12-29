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
    Spring lon, lat; bool aiming; double lonWas, latWas;          // where the globe on the screen points, in radians, and whether it turns to a goal by itself
    Spring zoom, panX, panY; bool panning; Vector2? pin;          // the lens: logarithm of the zoom, a shift in pixels, and the canvas point that stays in place while zooming
    Spring swing, tilt;                                           // the Solar System, turned around the Sun and up or down
    Spring unroll; float Unrolled => (float)unroll.X;             // from 0, a globe, to 1, a flat map
    Shot now, before; float lastDt; Flight? trip; Spring haste = new() { X = 1, To = 1 }; World? left;   // haste: the wheel drives a flight on
    int diving = -1, shroud = -1; Action? landed;                 // the province whose city the camera is going to, and the one whose clouds are on the screen
    Lens lens; Vector3 ball; float ballSize = 1; Transform3D here = Transform3D.Identity, parked = Transform3D.Identity;   // the world on the screen as the camera sees it; the camera now; and the camera at rest before this world
    Basis skyBase = Basis.FromEuler(new(.25f, .7f, 0)), skyDrift = Basis.Identity;
    const float Closest = 3.6f, ClosestFlat = 5, SolarClosest = 2.4f, TownHigh = .45f;

    Vector2 Pan => new((float)panX.X, (float)panY.X);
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
    /// <summary>The camera looks down on every world so steeply that no other planet stands behind it, and a little from the side of the Sun.</summary>
    static Quaternion Slant(MapSolar.Planet p) => Quaternion.FromEuler(new(-.98f, Math.Clamp(-p.Centre.X * .035f, -.4f, .4f), 0));
    Shot Whole()
    {
        var v = solar.View(GetViewportRect().Size, room, (float)swing.X, (float)tilt.X); return new Shot { Rise = MathF.Log(v.At.Length()), Zoom = MathF.Log(v.Lens.Focal) + (float)zoom.X, Centre = v.Lens.Centre + Pan, Turn = v.Facing.GetRotationQuaternion() };
    }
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

    void Go(World? w, bool instant = false)
    {
        if (w is { } x && !Open(x)) return;
        everShown = true; if (w == Current && diving < 0) return;
        if (Current is { } old && !Flat) kept[old] = (Projection.Wrap(lon.X), lat.X); left = Current; diving = -1; landed = null; Current = w; hover = Hot.None; tip.Visible = false; dirty = true;
        zoom.Set(0); panX.Set(0); panY.Set(0); pin = null; panning = aiming = false; if (w == null) { swing.Set(0); tilt.Set(0); }
        if (w is { } to)
        {
            // The globe turns to its place while the camera is still on the way.
            Preload(to); var p = solar.Of(to); var (a, b) = Flat && HasSurface(to) ? (MapGeo.Rad(MapArt.Of(to).FlatLon), 0) : Facing(to); lon = new() { X = p.Lon, V = -p.Drift }; lat = new() { X = p.Lat }; AimAt(a, b); (lonWas, latWas) = (lon.X, lat.X);
        }
        if (instant || !IsInsideTree() || !placed) Snap(); else Launch();
        WorldChanged?.Invoke();
    }
    void Launch(Flight.Pace pace = Flight.Pace.Glide, float least = .8f, float most = 1.6f) { trip = placed ? new Flight(now, before, lastDt, Goal, built == Current, pace, Playing ? least * .8f : least, Playing ? .95f : most) : null; haste.Set(1); }
    /// <summary>Puts everything where it belongs at once.</summary>
    void Snap()
    {
        trip = null; if (Current is { } w) { Build(w); hold = 1; lon.Set(lon.To); lat.Set(lat.To); (lonWas, latWas) = (lon.X, lat.X); aiming = false; unroll.Set(Flat && !showcase && surface ? 1 : 0); foreach (var s in sats) s.Pop = 1; }
        else { hold = 0; unroll.Set(0); }
        if (placed) { solar.Fit(solar.View(GetViewportRect().Size, room, (float)swing.X, (float)tilt.X)); now = before = Goal; }
    }
    void AimAt(double a, double b) { aiming = true; lon.To = lon.X + Projection.Wrap(a - lon.X); lat.To = b; }
    void Aim(int region)
    {
        if (region < 0 || region >= Lore.Regions.Length || (View != null && region >= View.Regions.Count)) return;
        var r = Lore.Regions[region]; double a = MapGeo.Rad(r.Lon), b = Math.Clamp(MapGeo.Rad(r.Lat) * (lean > 0 ? 1 : .85) + lean, -1.0, lean > 0 ? 1.25 : 1.0);
        if (Current != r.World) { if (!r.Satellite) kept[r.World] = (a, b); Go(r.World); if (!Flat || r.Satellite) return; }
        if (!r.Satellite) AimAt(a, b);
    }
    /// <summary>Moves nearer to a province of the world on the screen, at least to a middle distance.</summary>
    void Approach(int region)
    {
        ZoomTo = Math.Max(ZoomTo, 2.2f); if (!Lore.Regions[region].Satellite) return;
        var w = Lore.Regions[region].World; Arrange(w); int k = Array.IndexOf(MoonsOf(w), region); var spot = spotsGlobe[k].Lerp(spotsMap[k], MapGeo.Ease(Unrolled)); var mid = WorldLens(w, Unrolled).Centre; var to = room.GetCenter() - mid - (new Vector2(spot.X, spot.Y) - mid) * ZoomTo; panning = true; (panX.To, panY.To) = (to.X, to.Y);
    }
    /// <summary>Turns the globe so that a city lies right under the camera.</summary>
    void FaceTown(int region)
    {
        panning = true; panX.To = panY.To = 0; var r = Lore.Regions[region]; if (!r.Satellite) AimAt(MapGeo.Rad(r.Lon), MapGeo.Rad(r.Lat));
    }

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

    // ------------------------------------------------------------ every frame

    public override void _Process(double delta)
    {
        if (filming && IsVisibleInTree()) { Direct(Math.Min((float)delta, .1f)); if (banner.Visible) banner.Fit(Head()); if (filming) return; }
        if (!space.Visible || Size.X < 2 || Size.Y < 2) return;
        // A slow frame must not make a flight jump.
        float dt = Math.Min((float)delta, .05f); clock += dt; Room(dt); Direct(Math.Min((float)delta, .1f)); if (filming) return;
        solar.Advance(dt, trip == null); solar.Fit(solar.View(GetViewportRect().Size, room, (float)swing.X, (float)tilt.X)); if (!placed) { placed = true; now = before = Goal; }
        Listen(dt); TurnGlobe(dt); Zoom(dt);

        var goal = Goal; before = now; lastDt = dt; if (trip == null) now = goal; else { haste.To = 1 + (haste.To - 1) * Math.Exp(-1.5 * dt); haste.Step(10, dt); trip.Step(dt * (float)haste.X); now = trip.Show(goal); if (trip.T >= 1) { trip = null; before = before.Onto(goal); } }
        lens = now.Lens(GetViewportRect().Size); here = new(new Basis(now.Turn), now.Camera); cam.Transform = here; Sight(); if (act != null) lens.Centre += Shaken;
        lens.Apply(cam, Math.Min(.02f, now.High * .2f)); Stages(dt); Clouds(dt);

        var goes = Current ?? built; if (goes is { } w)
        {
            // The stars drift a little against the globe that turns in front of them.
            var p = solar.Of(w); float close = MapGeo.Smooth(.2f, .9f, p.Close); skyDrift = (skyDrift * Basis.FromEuler(new((float)(latWas - lat.X) * .13f * close, (float)(lonWas - lon.X) * .13f * close, 0))).Orthonormalized();
        }
        (lonWas, latWas) = (lon.X, lat.X); sky.Show(lens, skyBase * here.Basis * skyDrift, 1);
        if (mouseIn && !dragging && !showcase && !Playing && (dirty || face == null || moved || trip != null)) Hover();
        UpdateOverlay(dt); ShowFleet(dt); Point(dt); if (banner.Visible) banner.Fit(Head());
#if DEBUG
        Note4Test(dt);
#endif
        if (diving >= 0 && cover.Amount >= .999f && landed is { } there) { landed = null; trip = null; there(); }
    }
    bool moved;
    void Room(float dt)
    {
        var o = Origin; var want = clear.Size.X > 40 && clear.Size.Y > 40 ? new Rect2(clear.Position + o, clear.Size) : new Rect2(o, Size); if (Playing) want = want.GrowSide(Side.Top, -40);   // the banner needs a little of the sky above the planet
        var c = want.GetCenter(); if (!placed) { roomX.Set(c.X); roomY.Set(c.Y); roomW.Set(want.Size.X); roomH.Set(want.Size.Y); }
        (roomX.To, roomY.To, roomW.To, roomH.To) = (c.X, c.Y, want.Size.X, want.Size.Y); roomX.Step(9, dt, .01); roomY.Step(9, dt, .01); roomW.Step(9, dt, .01); roomH.Step(9, dt, .01);
        var size = new Vector2((float)roomW.X, (float)roomH.X); room = new(new Vector2((float)roomX.X, (float)roomY.X) - size / 2, size);
    }
    /// <summary>Works out how the camera sees the world on the screen.</summary>
    void Sight()
    {
        if ((built ?? Current) is not { } w) return; var p = solar.Of(w); ball = here.AffineInverse() * p.Centre; ballSize = p.Radius;
    }

    void TurnGlobe(float dt)
    {
        double lon0 = lon.X, lat0 = lat.X, roll = unroll.X; bool map = Current is { } c && HasSurface(c);
        // The map unrolls once the camera has nearly arrived, and rolls up while it leaves.
        bool open = Flat && !showcase && map && built == Current && hold > .5f && (trip == null || trip.T > .5f); if (open && unroll.To == 0) { AimAt(MapGeo.Rad(MapArt.Of(Current!.Value).FlatLon), 0); zoom.To = Math.Min(zoom.To, Math.Log(1.3)); }
        unroll.To = open ? 1 : 0; unroll.Step(open ? 6 : trip != null ? 11 : 6, dt, 4e-3);

        if (Current is { } w)
        {
            bool gas = !map; if (showcase) { if (aiming && Math.Abs(lat.X - lat.To) < .01) aiming = false; lon.Coast(-.045, 2, dt); lat.To = gas ? .34 : .20; lat.Step(2, dt); }
            else if (grip == Grip.Turn && dragging) { double k = 1 - Math.Exp(-18 * dt); lon.V += ((lon.X - dragLon) / dt - lon.V) * k; lat.V += ((lat.X - dragLat) / dt - lat.V) * k; }
            else if (aiming) { double rate = diving >= 0 ? 8 : 5.5; lon.Step(rate, dt); lat.Step(rate, dt); aiming = lon.V != 0 || lat.V != 0 || lon.X != lon.To || lat.X != lat.To; }
            else { var way = gas ? default : steer * (1.15f / MathF.Exp((float)zoom.X * .8f)); float rate = steer != default ? 6 : 4.2f; lon.Coast(way.X - (gas ? .02 : 0), rate, dt); lat.Coast(way.Y, rate, dt); }
            (dragLon, dragLat) = (lon.X, lat.X);
            // On the flat map there is nothing to see beyond its upper and lower edge.
            float e = MapGeo.Ease(Unrolled); double most = MapGeo.Rad(75), tall = map ? Arrange(w).Tall : 1, per = WorldLens(w, 1).Focal * Math.Exp(zoom.X) / (MapGeo.Away - 1) * tall, free = Math.Max(0, MapGeo.Rad(Projection.FlatEdge + 2) - room.Size.Y / 2 / per), limit = Math.Max(0, most + (free - most) * e);
            if (diving < 0 && shroud < 0) lat.Keep(-limit, limit, dt); var p = solar.Of(w); p.Lon = lon.X; p.Lat = (float)lat.X; if (!Flat && !showcase && !aiming) kept[w] = (Projection.Wrap(lon.X), lat.X);
        }
        SetTurn(); moved = lon.X != lon0 || lat.X != lat0 || unroll.X != roll;
    }
    double dragLon, dragLat;
    void SetTurn()
    {
        if (built is not { } w) return; var p = solar.Of(w); if (Current == w) { p.Lon = lon.X; p.Lat = (float)lat.X; }
        turn = new Projection { Bend = Math.Max(1 - MapGeo.Ease(Unrolled), Projection.Flattest), Lon = p.Lon, Lat = p.Lat, Tall = surface ? Arrange(w).Tall : 1 };
    }
    Projection turn = new() { Bend = 1 };

    /// <summary>The lens moves towards the wanted zoom. What lies under the pointer stays there.</summary>
    void Zoom(float dt)
    {
        if (clock - wheelAt > .32) { double most = Math.Log(Most); if (zoom.To > most) zoom.To = most; else if (zoom.To < 0) zoom.To = 0; }
        double was = zoom.X; zoom.Step(showcase ? 6 : 12, dt); float k = (float)Math.Exp(zoom.X - was); moved |= k != 1;
        if (panning) { panX.Step(7, dt, .01); panY.Step(7, dt, .01); if (panX.X == panX.To && panY.X == panY.To) panning = false; }
        else if (grip == Grip.Move && dragging) { double f = 1 - Math.Exp(-18 * dt); panX.V += ((panX.X - dragPan.X) / dt - panX.V) * f; panY.V += ((panY.X - dragPan.Y) / dt - panY.V) * f; }
        else { var way = Current is { } c && HasSurface(c) ? default : steer * new Vector2(-640, 640); float rate = way != default ? 6 : 5; panX.Coast(way.X, rate, dt); panY.Coast(way.Y, rate, dt); }
        if (k != 1 && pin is { } at && trip == null)
        {
            // On a globe the ground is turned back under the pointer, everywhere else the picture is shifted. Near the edge of the globe, where the ground lies steep, it fades out.
            float grab = face != null && Current == face && surface && PointAt(at, out _, out _) ? 1 - MapGeo.Smooth(.62f, .92f, unroll.X > .5 ? 0 : at.DistanceTo(Disc) / DiscSize) : 0; bool sky = !(face != null && surface) || !PointAt(at, out _, out _);
            if (sky) { var shift = (at - now.Centre) * (1 - k); panX.X += shift.X; panY.X += shift.Y; panX.To = panX.X; panY.To = panY.X; }
            else if (grab > 0 && PointAt(at, out var la, out var lo)) { var keep = lens; lens.Focal *= k; if (PointAt(at, out var la2, out var lo2)) { lon.X += Projection.Wrap(lo - lo2) * grab; lat.X += (la - la2) * grab; lon.To = lon.X; lat.To = lat.X; } lens = keep; SetTurn(); }
        }
        // The picture may be shifted as far as it is larger than its frame, and in the Solar System a little more.
        var mid = Current is { } w ? WorldLens(w, Unrolled).Centre : now.Centre - Pan; double n = Math.Max(0, Math.Exp(zoom.X) - 1), more = Current == null ? 110 : 0; if (panning) more += 1e4;
        panX.Keep(-(room.End.X - mid.X) * n - more, (mid.X - room.Position.X) * n + more, dt); panY.Keep(-(room.End.Y - mid.Y) * n - more, (mid.Y - room.Position.Y) * n + more, dt); dragPan = Pan;

        // The Solar System turns under the hand and rolls on a little.
        if (grip == Grip.Turn && dragging && Current == null) { double f = 1 - Math.Exp(-18 * dt); swing.V += ((swing.X - dragSwing.X) / dt - swing.V) * f; tilt.V += ((tilt.X - dragSwing.Y) / dt - tilt.V) * f; }
        else { swing.Coast(0, 4, dt); tilt.Coast(0, 4, dt); }
        swing.Keep(-1.25, 1.25, dt); tilt.Keep(-.34, .36, dt); dragSwing = new((float)swing.X, (float)tilt.X);
    }
    Vector2 dragPan, dragSwing;

    /// <summary>The way down through the clouds. They depend only on how high the camera is, so they open again when the player turns back.</summary>
    void Clouds(float dt)
    {
        if (shroud < 0) { cover.Show(0, 0, default); return; }
        var town = Below(shroud); float high = MathF.Log(Math.Max(now.Camera.DistanceTo(town.At) - town.Solid, 1e-4f) / TownSize(shroud)), amount = MapGeo.Smooth(MathF.Log(3.4f), MathF.Log(.95f), high); cover.Dress(shroud); cover.Show(amount, high, room.GetCenter() - Origin, dt); if (amount <= 0 && diving < 0 && trip == null) shroud = -1;
    }

    /// <summary>Where the banner stands. While a turn is played back the panels are away, so it has the whole width and stands higher.</summary>
    Rect2 Head()
    {
        var free = clear.Size.X > 40 && clear.Size.Y > 40 ? clear : new Rect2(default, Size); if (!Playing) return free;
        float mid = free.GetCenter().X, half = Math.Min(mid, Size.X - mid) - 24; return new(mid - half, 40, half * 2, free.Size.Y);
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
