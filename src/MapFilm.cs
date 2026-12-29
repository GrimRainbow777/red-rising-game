using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The films inside a replay. The camera flies to the province first and the picture goes dark, then the reels run one after another (Reel.cs), and then the map shows what came of it.
/// Which happenings become films is decided in Script.
/// </summary>
public partial class MapStage
{
    /// <summary>The reels of one film.</summary>
    sealed record Film(IReadOnlyList<Reel> Reels) { public float Length => Reels.Sum(r => r.Length); }

    int reel = -1; bool filming; float waited; ColorRect dark = null!; FilmFrame frame = null!; readonly List<CanvasItem> hidden = []; Reel? Running => filming && act?.Reels is { } f && reel >= 0 && reel < f.Reels.Count ? f.Reels[reel] : null;

    /// <summary>The film about a happening, or null if it is shown on the map alone.</summary>
    Film? Script(Happening h)
    {
        var v = View!; bool mine = h.Attacker == v.Seat, orbital = h.Region >= 0 && MapStation.Orbital(h.Region);
        switch (h.Kind)
        {
            case HappeningKind.IronRain when !orbital:
                return new([new WarReel(Stage(h) with { Part = War.Act.Rain })]);
            case HappeningKind.IronRain or HappeningKind.Battle or HappeningKind.Fleet when h.Region >= 0: return new([new WarReel(Stage(h))]);
            default: return null;
        }
    }
    War.Cast Stage(Happening h) => new(h.Region, War.Act.Space, h.Success, OwnerPaint(h.Attacker), OwnerPaint(h.Defender), SideColor(h.Attacker), SideColor(h.Defender), Great(h.Attacker), h.Turn * 31 + h.Region);
    /// <summary>A House that holds a quarter of all provinces leads its attack with a moonBreaker.</summary>
    bool Great(int side) => side >= 0 && View!.Regions.Count(r => r.Owner == side) * 4 >= View.Regions.Count;

    /// <summary>Called in every frame of an act that is a film.</summary>
    void RunFilm(float dt)
    {
        var film = act!.Reels!; float t = actTime - Lead; if (t < 0) { waited = 0; reel = -1; Dim(MapGeo.Smooth(-.32f, -.04f, t)); return; }
        float start = 0; int now = 0; while (now < film.Reels.Count && t >= start + film.Reels[now].Length) start += film.Reels[now++].Length;
        if (now == film.Reels.Count) { float over = t - start; EndFilm(); Dim(MapGeo.Smooth(.40f, 0, over)); return; }
        var r = film.Reels[now]; if (now + 1 < film.Reels.Count) film.Reels[now + 1].Ready();
        if (now != reel)
        {
            // Everything is nearly always there by now. A reel that keeps the player waiting is left out.
            if (Running is { } old) old.End(); reel = -1; Dim(1); if (!r.Ready()) { actTime = Lead + start; waited += dt; if (waited > 9) { waited = 0; actTime += r.Length; } if (filming) frame.Show(r, 0, false, dt); return; }
            waited = 0; if (!filming) { filming = true; space.Visible = false; hidden.Clear(); foreach (var c in GetChildren().OfType<CanvasItem>()) if (c != dark && c != frame && c.Visible) { hidden.Add(c); c.Visible = false; } }
            r.Begin(this); reel = now; actTime = Lead + start; t = start;
        }
        float at = t - start, end = r.Length; r.Show(at); var veil = r.Veil; float gone = MapGeo.Smooth(end - .35f, end - .02f, at); dark.Color = gone > 0 ? Colors.Black.Alpha(gone) : veil; dark.Visible = dark.Color.A > 0; MoveChild(dark, -1); MoveChild(frame, -1); frame.Show(r, at, now + 1 < film.Reels.Count, dt);
    }
    void Dim(float a) { dark.Color = Colors.Black.Alpha(a); dark.Visible = a > 0; }
    /// <summary>A click in a film ends the reel that runs, so that the player still sees what follows, and at last on the map what came of it.</summary>
    void NextReel() { float start = 0; var all = act!.Reels!.Reels; for (int i = 0; i <= reel && i < all.Count; i++) start += all[i].Length; actTime = Lead + start; }

    /// <summary>Gives the picture back to the map. Calling it twice does no harm.</summary>
    void EndFilm()
    {
        if (dark != null) Dim(0); if (!filming) return; Running?.End(); filming = false; reel = -1; frame.Leave();
        foreach (var c in hidden) if (IsInstanceValid(c)) c.Visible = true; hidden.Clear(); space.Visible = IsVisibleInTree(); if (space.Visible) cam.MakeCurrent(); dirty = true;
    }
}
