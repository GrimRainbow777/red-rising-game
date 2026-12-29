using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The films inside a replay: the player's Iron Rain or battle between fleets, shown by War with a camera of its own while the map waits.
/// The camera flies to the province first and the picture goes dark, then the film runs, and then the map shows what came of it.
/// </summary>
public partial class MapStage
{
    War? war; bool filming; float waited; ColorRect dark = null!; readonly List<CanvasItem> hidden = [];

    /// <summary>Called in every frame of an act that is a film.</summary>
    void RunFilm(float dt)
    {
        float t = actTime - Lead, end = War.Length(act!.Rain, act.What.Success); int region = act.What.Region; if (t < 0) { waited = 0; Dim(MapGeo.Smooth(-.32f, -.04f, t)); return; }
        if (!filming && t < end)
        {
            // The pictures are nearly always there by now. If they are not, the battle is shown on the map.
            if (!War.Prepare(region)) { actTime = Lead; waited += dt; if (waited > 4) { Dim(0); actTime = 0; act = act with { Film = false }; if (act.What.Kind == HappeningKind.IronRain) Arm(act.What); } return; }
            var h = act.What; AddChild(war ??= new War()); war.Begin(new(region, act.Rain, h.Success, OwnerPaint(h.Attacker), OwnerPaint(h.Defender), SideColor(h.Attacker), SideColor(h.Defender), Great(h.Attacker), h.Turn * 31 + region));
            filming = true; space.Visible = false; hidden.Clear(); foreach (var c in GetChildren().OfType<CanvasItem>()) if (c != dark && c != banner && c.Visible) { hidden.Add(c); c.Visible = false; }
        }
        if (t < end) { war!.Show(t); var veil = war.Veil; float gone = MapGeo.Smooth(end - .35f, end - .02f, t); dark.Color = gone > 0 ? Colors.Black.Alpha(gone) : veil; dark.Visible = dark.Color.A > 0; }
        else { EndFilm(); Dim(MapGeo.Smooth(end + .40f, end, t)); }
    }
    void Dim(float a) { dark.Color = Colors.Black.Alpha(a); dark.Visible = a > 0; }
    /// <summary>A House that holds a quarter of all provinces leads its attack with a moonBreaker.</summary>
    bool Great(int side) => side >= 0 && View!.Regions.Count(r => r.Owner == side) * 4 >= View.Regions.Count;

    /// <summary>Gives the picture back to the map. Calling it twice does no harm.</summary>
    void EndFilm()
    {
        if (dark != null) Dim(0); if (!filming) return; filming = false; war!.End(); war.QueueFree(); war = null;
        foreach (var c in hidden) if (IsInstanceValid(c)) c.Visible = true; hidden.Clear(); space.Visible = IsVisibleInTree(); if (space.Visible) cam.MakeCurrent(); dirty = true;
    }
}
