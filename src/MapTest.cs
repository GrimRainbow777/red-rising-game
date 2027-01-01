using Godot;
using RedRising.Rules;

namespace RedRising;

public partial class MapStage
{
    /// <summary>True once the pictures of the world on the screen are loaded and shown.</summary>
    public bool Ready4Test => Current == null || built == Current && hold == 1 && (!surface || detail > .98f);

    /// <summary>What the map shows, in one line for the test log.</summary>
    public string State4Test => $"at {Current?.ToString() ?? "the Sun"}, {(Flat ? "flat" : "globe")}, {(Playing ? "playing" : "idle")}{(Flying ? ", flying" : "")}, {was.Count} old owners, zoom {ZoomTo:0.00}";
    /// <summary>Which reel of a film runs, and how far it is.</summary>
    public string Reel4Test => Running is { } r ? $"reel {reel} at {frame.At:0.0} s" : act is { Film: true } f ? $"{actTime - Lead:0.0} s from its film" : act != null ? $"{act.What.Kind} on the map" : "no film";
    /// <summary>Projects every province to the screen and picks it again, on the globe from all sides and on the flat map.</summary>
    public string PickTest()
    {
        if (built is not { } w || Current == null) return "no world"; int good = 0, bad = 0; double worst = 0; var keep = turn; string wrong = "";
        for (double la = -1.2; la <= 1.21; la += .3) for (double lo = -3; lo < 3.2; lo += .37)
        {
            if (Unrolled < 1) turn = new Projection { Bend = turn.Bend, Lon = lo, Lat = la, Tall = turn.Tall };
            foreach (var r in Lore.Regions.Where(r => r.World == w && !r.Satellite))
            {
                Project(MapGeo.Rad(r.Lat), Meridian(r), 0, out var at, out var vis); if (vis < .05f) continue;
                if (!PointAt(at, out var a, out var b)) { bad++; wrong += r.Name + " missed; "; continue; }
                worst = Math.Max(worst, Math.Max(Math.Abs(a - MapGeo.Rad(r.Lat)), Math.Abs(Projection.Wrap(b - Meridian(r))))); if (Ground(a, b) == r.Id) good++; else { bad++; wrong += $"{r.Name} gave {Ground(a, b)}; "; }
            }
        }
        turn = keep; PlaceMarks(); int hits = 0, all = 0;
        foreach (var m in marks) if (m.Vis > .5f) { all++; if (HotAt(m.At).Region == m.Region) hits++; else wrong += $"marker {m.Region} gave {HotAt(m.At)}; "; }
        foreach (var s in sats) { all++; var at = s.At + (s.Region == Dockyards ? new Vector2(s.Unit * 1.8f, 0) : default); if (HotAt(at).Region == s.Region) hits++; else wrong += $"satellite {s.Region} gave {HotAt(at)}; "; }
        return $"pick {w} flat={Unrolled} good={good} bad={bad} worst error {worst * 180 / Math.PI:0.0000} deg, markers {hits}/{all} {wrong}";
    }

    // ------------------------------------------------------------ the camera, frame by frame

    System.IO.StreamWriter? track;
    /// <summary>Writes where the camera is in every frame, to prove that nothing jumps. An empty name ends the file.</summary>
    public void Track4Test(string file) { track?.Dispose(); track = file == "" ? null : new(file); track?.WriteLine("clock dt x y z fx fy fz ux uy uz rise zoom cx cy lon lat unroll trip ink hold cover light wx wy wr mx my mr who dragging px py panx pany flight steer give swing tilt offx offz"); }
    void Note4Test(float dt)
    {
#if DEBUG
        Hold4Test();
#endif
        if (track == null) return; var b = here.Basis; var c = Current is { } w ? solar.Of(w) : solar.Planets[4]; var m = solar.Of(World.Mars); float near = solar.Planets.Min(p => p.Seen.Length() - p.Radius); if (shroud >= 0 && Below(shroud) is var town) near = Math.Min(near, (here.Origin - town.At).Length() - town.Solid);
        double[] all = [clock, dt, here.Origin.X, here.Origin.Y, here.Origin.Z, -b.Z.X, -b.Z.Y, -b.Z.Z, b.Y.X, b.Y.Y, b.Y.Z, Math.Log(near), now.Zoom, now.Centre.X, now.Centre.Y, lon.X, lat.X, unroll.X, trip?.T ?? -1, ink, hold, cover.Amount, light, c.Screen.X, c.Screen.Y, c.Px, m.Screen.X, m.Screen.Y, m.Px, Current is { } on ? (int)on : -1, Dragging ? 1 : 0, mouse.X, mouse.Y, panX.X, panY.X, trip?.Length ?? 0, steer.Length(), edge.Lean, swing.X, tilt.X, offX.X, offZ.X]; track.WriteLine(string.Join(' ', all.Select(x => x.ToString("G9", System.Globalization.CultureInfo.InvariantCulture))));
    }
    /// <summary>Turns the globe to a place at once, and zooms.</summary>
    public void Look4Test(float la, float lo, float near) { AimAt(MapGeo.Rad(lo), MapGeo.Rad(la)); lon.Set(lon.To); lat.Set(lat.To); zoom.Set(Math.Log(near)); panX.Set(0); panY.Set(0); framed = -1; other = null; }
    /// <summary>The ground under a canvas point, in degrees.</summary>
    public string Under4Test(Vector2 at) => PointAt(at, out var a, out var b) ? $"{a * 180 / Math.PI:0.000} {b * 180 / Math.PI:0.000}" : "sky";
#if DEBUG

    // ------------------------------------------------------------ the hand, for HandTest.cs

    /// <summary>Shows the Solar System at once from another side: degrees round the Sun and downwards, the zoom, and the place in the middle.</summary>
    public void Around4Test(float round, float down, float near, float x, float z) { Compose(); Stand(new(MapGeo.Rad(round), MapGeo.Rad(down) - wide.Tilt, Math.Log(near), new(x, z))); }
    /// <summary>What the hand holds and how it lies. Slip: how many pixels the thing that was grabbed is away from the pointer in this frame, and Edge: how far the pointer is from the middle of the globe, in radii.</summary>
    public (string Holds, float Slip, float Edge) Hand4Test { get; private set; }
    public (World? World, double Lon, double Lat, double Zoom, Vector2 Pan, float Flat) View4Test => Current == null ? (null, Projection.Wrap(swing.X), tilt.X, Math.Exp(zoom.X), Off, 0) : (Current, Projection.Wrap(lon.X), lat.X, Math.Exp(zoom.X), Pan, Unrolled);
    public string Speeds4Test => $"seen {IsVisibleInTree()}, ready {Ready4Test}, grip {grip}, aiming {aiming}, panning {panning}, lon {lon.V} lat {lat.V} swing {swing.V} tilt {tilt.V} off {offX.V} {offZ.V} pan {panX.V} {panY.V} {panX.X} {panY.X} zoom {zoom.X - zoom.To}, framed {framed}";
    public bool Rests4Test => IsVisibleInTree() && trip == null && !aiming && !panning && (!Unrolls || lon.V == 0 && lat.V == 0) && swing.V == 0 && tilt.V == 0 && offX.V == 0 && offZ.V == 0 && panX.V == 0 && panY.V == 0 && Math.Abs(zoom.X - zoom.To) < 1e-4 && (unroll.X == unroll.To) && Ready4Test;
    public (float Length, float T, int Diving) Trip4Test => (trip?.Length ?? 0, trip?.T ?? 1, diving);
    /// <summary>Holds the Solar System at a moment, so that two versions of the game show the same picture, and says where every world stands on it.</summary>
    public string Stop4Test(float t) { Godot.Engine.TimeScale = 0; clock = 100 + t; axis = -1; solar.Stop4Test(t); return ""; }
    public string Chart4Test => $"lens {now.Zoom:G9} {now.Centre.X:G9} {now.Centre.Y:G9}\n" + string.Join("\n", solar.Planets.Select(p => $"  {p.Name} {p.Screen.X:0.0000} {p.Screen.Y:0.0000} {p.Px:0.0000}"));
    public string Shape4Test => MouseDefaultCursorShape.ToString(); public bool Card4Test => tip.Visible; public Vector2 Mid4Test => Disc; public float Sphere4Test => DiscSize; public Rect2 Room4Test => room;
    /// <summary>Where a province stands on the canvas now, whether it can be seen or not.</summary>
    public Vector2 Stands4Test(int region) { var r = Lore.Regions[region]; if (r.Satellite) return sats.Find(s => s.Region == region)?.At ?? new(-9999, -9999); Project(MapGeo.Rad(r.Lat), Meridian(r), 0, out var at, out _); return at; }
    public Vector2 Under4Test(Vector2 at, out bool ground) { ground = PointAt(at, out var a, out var b); return new((float)a, (float)b); }
    public Vector2 Seen4Test(Vector2 ground) { Project(ground.X, ground.Y, 0, out var at, out _); return at; }
    /// <summary>What stands at a point of the Solar System, where a place on the plane of the orbits is on the canvas, and the other way round. Worked out from the camera of this frame, and not by the hand itself.</summary>
    public float Far4Test(World w) => solar.Of(w).Seen.Length();
    public World? World4Test(Vector2 at) => HotAt(at).World;
    /// <summary>A free place in the sky, as near as there is one to a point, with some air around it.</summary>
    public Vector2 Sky4Test(Vector2 near) { for (float r = 120; r < 900; r += 20) for (int i = 0; i < 24; i++) if (Vector2.FromAngle(i * MathF.Tau / 24) is var d && near + d * r is var p && room.Grow(-20).HasPoint(p) && !HotAt(p).Any && !HotAt(p - d * 50).Any && !HotAt(p + d * 50).Any) return p; return near; }
    public Vector2 Shown4Test(Vector2 place) => lens.Screen(here.AffineInverse() * new Vector3(place.X, 0, place.Y));
    public Vector2 Floor4Test(Vector2 at) { var d = here.Basis * lens.Ray(at); if (d.Y > -.02f) return new(999, 999); var p = here.Origin - d * (here.Origin.Y / d.Y); return new(p.X, p.Z); }
    /// <summary>How the camera stands: how steeply it looks down, its distance from the place in the middle, its focal length, and how near it is to the surface of the nearest planet or the Sun, in radii of that one, without the worlds between which it flies.</summary>
    public (float Down, float Far, float Focal, float Near) Stance4Test => (wide.Tilt + (float)tilt.X, now.High, lens.Focal, Math.Min(here.Origin.Length() / MapSolar.SunSize, solar.Planets.Where(p => p.World is not { } w || w != Current && w != built).Min(p => (here.Origin - p.Centre).Length() / p.Radius)) - 1);
    /// <summary>The names of the worlds of this match with the room that they take, how much of them is seen, and the disc of their planet.</summary>
    public IEnumerable<(World World, Rect2 Box, float Seen, Vector2 At, float Px)> Names4Test => names.Where(n => n.Planet.World is { } w && Open(w)).Select(n => (n.Planet.World!.Value, n.Box, n.Seen, n.Planet.Screen, n.Planet.Px));
    Vector2 heldGround; Grip held4Test;
    void Hold4Test()
    {
        if (!Dragging) { held4Test = Grip.None; Hand4Test = ("", 0, 0); return; } float edge = grip == Grip.Globe ? mouse.DistanceTo(Disc) / DiscSize : 0;
        if (held4Test != grip) { held4Test = grip;  heldGround = Under4Test(mouse, out bool on); if (!on) heldGround = new(9, 9); if (grip == Grip.Plane) heldGround = Floor4Test(mouse); }
        float slip = grip switch { Grip.Globe or Grip.Flat => heldGround.X > 8 ? -1 : Seen4Test(heldGround).DistanceTo(mouse), Grip.Plane => heldGround.X > 900 ? -1 : Shown4Test(heldGround).DistanceTo(mouse), _ => 0 }; Hand4Test = (grip.ToString(), slip, edge);
    }
#endif
}
