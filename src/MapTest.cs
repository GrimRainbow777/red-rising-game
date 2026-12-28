using Godot;
using RedRising.Rules;

namespace RedRising;

public partial class MapStage
{
    /// <summary>True once the pictures of the world on the screen are loaded and shown.</summary>
    public bool Ready4Test => Current == null || !surface || detail > .98f;

    /// <summary>What the map shows, in one line for the test log.</summary>
    public string State4Test => $"at {Current?.ToString() ?? "the Sun"}, {(Flat ? "flat" : "globe")}, {(Playing ? "playing" : "idle")}{(Flying ? ", flying" : "")}, {was.Count} old owners, zoom {toZoom:0.00}";
    /// <summary>Projects every province to the screen and picks it again, on the globe from all sides and on the flat map.</summary>
    public string PickTest()
    {
        if (built is not { } w || Current == null) return "no world"; int good = 0, bad = 0; double worst = 0; var keep = turn; string wrong = "";
        for (double la = -1.2; la <= 1.21; la += .3) for (double lo = -3; lo < 3.2; lo += .37)
        {
            if (unroll < 1) turn = new Projection { Bend = turn.Bend, Lon = lo, Lat = la, Tall = turn.Tall };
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
        return $"pick {w} flat={unroll} good={good} bad={bad} worst error {worst * 180 / Math.PI:0.0000} deg, markers {hits}/{all} {wrong}";
    }
}
