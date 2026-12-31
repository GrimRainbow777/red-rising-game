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
                Project(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon), 0, out var at, out var vis); if (vis < .05f) continue;
                if (!PointAt(at, out var a, out var b)) { bad++; wrong += r.Name + " missed; "; continue; }
                worst = Math.Max(worst, Math.Max(Math.Abs(a - MapGeo.Rad(r.Lat)), Math.Abs(Projection.Wrap(b - MapGeo.Rad(r.Lon))))); if (Ground(a, b) == r.Id) good++; else { bad++; wrong += $"{r.Name} gave {Ground(a, b)}; "; }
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
    public void Track4Test(string file) { track?.Dispose(); track = file == "" ? null : new(file); track?.WriteLine("clock dt x y z fx fy fz ux uy uz rise zoom cx cy lon lat unroll trip ink hold cover light wx wy wr mx my mr who dragging"); }
    void Note4Test(float dt)
    {
        if (track == null) return; var b = here.Basis; var c = Current is { } w ? solar.Of(w) : solar.Planets[4]; var m = solar.Of(World.Mars); float near = solar.Planets.Min(p => p.Seen.Length() - p.Radius); if (shroud >= 0 && Below(shroud) is var town) near = Math.Min(near, (here.Origin - town.At).Length() - town.Solid);
        double[] all = [clock, dt, here.Origin.X, here.Origin.Y, here.Origin.Z, -b.Z.X, -b.Z.Y, -b.Z.Z, b.Y.X, b.Y.Y, b.Y.Z, Math.Log(near), now.Zoom, now.Centre.X, now.Centre.Y, lon.X, lat.X, unroll.X, trip?.T ?? -1, ink, hold, cover.Amount, light, c.Screen.X, c.Screen.Y, c.Px, m.Screen.X, m.Screen.Y, m.Px, Current is { } on ? (int)on : -1, dragging ? 1 : 0]; track.WriteLine(string.Join(' ', all.Select(x => x.ToString("G9", System.Globalization.CultureInfo.InvariantCulture))));
    }
    /// <summary>Turns the globe to a place at once, and zooms.</summary>
    public void Look4Test(float la, float lo, float near) { AimAt(MapGeo.Rad(lo), MapGeo.Rad(la)); lon.Set(lon.To); lat.Set(lat.To); zoom.Set(Math.Log(near)); panX.Set(0); panY.Set(0); }
    /// <summary>The ground under a canvas point, in degrees.</summary>
    public string Under4Test(Vector2 at) => PointAt(at, out var a, out var b) ? $"{a * 180 / Math.PI:0.000} {b * 180 / Math.PI:0.000}" : "sky";
}
