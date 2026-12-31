using Godot;
using System.Text.RegularExpressions;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The films inside a replay. The camera flies to the province first and the picture goes dark, then the reels run one after another (Reel.cs), and then the map shows what came of it.
/// Which happenings become films is decided in Script.
/// </summary>
public partial class MapStage
{
    /// <summary>The reels of one film. The first of them can be an opening, such as the blessing before an Iron Rain, that one click skips as a whole.</summary>
    sealed record Film(IReadOnlyList<Reel> Reels, int Opening = 0) { public float Length => Reels.Sum(r => r.Length); public FilmWarm.Kind Made(int from) => Reels.Skip(from).Aggregate(default(FilmWarm.Kind), (all, r) => all | r.Made); }

    int reel = -1; bool filming, cutting; float waited; ColorRect dark = null!; FilmFrame frame = null!; readonly List<CanvasItem> hidden = []; Reel? Running => filming && act?.Reels is { } f && reel >= 0 && reel < f.Reels.Count ? f.Reels[reel] : null;

    /// <summary>The players who have already seen the ceremony before an Iron Rain in this match.</summary>
    readonly HashSet<int> blessed = [];
    /// <summary>True after a match was opened. The films of its last turn have been seen before, so that this turn is told on the map alone.</summary>
    public bool Retold;
    /// <summary>The film about a happening, or null if it is shown on the map alone.</summary>
    Film? Script(Happening h)
    {
        var v = View!; bool mine = h.Attacker == v.Seat, orbital = h.Region >= 0 && MapStation.Orbital(h.Region); Paint ours = OwnerPaint(h.Attacker), theirs = OwnerPaint(h.Defender); Color us = SideColor(h.Attacker), them = SideColor(h.Defender); string house = NameOf(h.Attacker), foe = NameOf(h.Defender), leader = Lead0(h.Attacker, Office.Imperator); var charge = Ui.Charge(IdOf(h.Attacker)); var mark = Ui.Mark(IdOf(h.Attacker));
        switch (h.Kind)
        {
            case HappeningKind.IronRain:
                var fall = new WarReel(Stage(h) with { Part = orbital ? War.Act.Space : War.Act.Rain }, "The Iron Rain", $"It falls on {Lore.InText(h.Region)}."); if (!mine || Settings.Rite == Ceremony.Never || Settings.Rite == Ceremony.First && !blessed.Add(v.Seat)) return new([fall]);
                // All of it together has to stay under half a minute: the shot of the fleet is enough once, and the Rain begins with the second one.
                Reel[] rite = [new Brisk(new WarReel(Stage(h) with { Part = War.Act.Call }, "The call", $"House {house} calls an Iron Rain on {Lore.InText(h.Region)}. The volunteers come in their own ships."), 1.5f), new Brisk(new Rite(h.Region, house, leader, ours, us, charge, mark), 1.25f), new Brisk(new Tubes(h.Region, us, Props.Plate(ours), charge, mark), 1.2f)]; return new([.. rite, new Brisk(fall, 1, 1.75f)], rite.Length);
            case HappeningKind.Fleet when h.Defender >= 0 && h.Detail.Split(' ') is [var way and ("board" or "speak"), .. var rest]:
                bool prize = rest.Contains("ship"); string told = Told(h.Text);
                return new([way == "board" ? new Boarding(h.Region, house, ours, theirs, them, Ui.Charge(IdOf(h.Defender)), Ui.Mark(IdOf(h.Defender)), h.Success, prize, told) : new Loudspeaker(h.Region, house, foe, leader, ours, theirs, us, charge, mark, h.Success, prize, told)]);
            case HappeningKind.Battle when h.Region >= 0: return new([new WarReel(Stage(h), "The attack", $"House {house} comes for {Lore.InText(h.Region)}.")]);
            case HappeningKind.Fleet when h.Region >= 0: return new([new WarReel(Stage(h), "Fleet against fleet", $"There is only one sky over {Lore.Of(Lore.Regions[h.Region].World).Name}.")]);
            case HappeningKind.Triumph when mine: return new([new Triumph(h.Region, h.Success, h.Detail == "chains", house, leader, ours, us, charge, mark, Told(h.Text, true))]);
            case HappeningKind.Duel when Duels.Read(h.Detail) is { } story && Regex.Match(h.Text, @"^(.+?) (?:kills|defeats) (.+?) in a duel") is { Success: true } names:
                string winner = names.Groups[1].Value, loser = names.Groups[2].Value; var duel = new DuelFilm(new(h.Success ? winner : loser, house, ours, us), new(h.Success ? loser : winner, foe, theirs, them), story);
                return new([story.Won.Length > 2 ? new Brisk(duel, 1.15f) : duel]);   // three rounds take little more time than two
            default: return null;
        }
    }
    HouseId IdOf(int seat) => View!.Rival(seat)?.Id ?? View.Me.Id; string NameOf(int seat) => Lore.Of(IdOf(seat)).Name;
    /// <summary>The full name of whoever holds an office in a House. If nobody does, the lord of the House goes in person.</summary>
    string Lead0(int seat, Office office) => (seat == View!.Seat ? View.Me.Circle : View.Rival(seat)?.Circle)?.Serving(office)?.Name ?? $"the lord of House {NameOf(seat)}";
    /// <summary>The first sentence of the news, or the last one.</summary>
    static string Told(string text, bool last = false) { var all = text.Split(". "); return (last ? all[^1] : all[0]).TrimEnd('.') + "."; }
    War.Cast Stage(Happening h) => new(h.Region, War.Act.Space, h.Success, OwnerPaint(h.Attacker), OwnerPaint(h.Defender), SideColor(h.Attacker), SideColor(h.Defender), Great(h.Attacker), h.Turn * 31 + h.Region);
    /// <summary>A House that holds a quarter of all provinces leads its attack with a moonBreaker.</summary>
    bool Great(int side) => side >= 0 && View!.Regions.Count(r => r.Owner == side) * 4 >= View.Regions.Count;

    /// <summary>Called in every frame of an act that is a film.</summary>
    void RunFilm(float dt)
    {
        var film = act!.Reels!; float t = actTime - Lead, start = 0; int now = 0; while (now < film.Reels.Count && t >= start + film.Reels[now].Length) start += film.Reels[now++].Length;
        if (!filming && t >= Dusk && now < film.Reels.Count && (film.Reels[now].Ready(), FilmWarm.Knows(film.Made(now))) is var (there, known) && !(there && known))
        {
            // The map stays in the picture until the film can begin. If that takes more than a moment, the title comes first. Nobody has to wait for ever, except for a graphics card that meets its first film.
            waited = known ? waited + dt : Math.Min(waited + dt, 1); Dim(0); actTime = Lead + (now == 0 ? Dusk : start); if (waited > 9) { waited = 0; actTime = Lead + start + film.Reels[now].Length; frame.Leave(); } else if (waited > .3f) { MoveChild(frame, -1); MoveChild(live, -1); frame.Show(film.Reels[now], 0, false, dt, film.Reels); } return;
        }
        if (t < 0) { Dim(MapGeo.Smooth(Dusk + .02f, -.04f, t)); return; }
        if (now == film.Reels.Count) { if (reel != now) { if (!filming) actTime += Dawn; EndFilm(); reel = now; live.Outcome(); } Dim(MapGeo.Smooth(Dawn, 0, actTime - Lead - start)); return; }   // if the film was skipped on the way, the map never went dark
        var r = film.Reels[now]; if (now + 1 < film.Reels.Count) film.Reels[now + 1].Ready();
        if (now != reel)
        {
            // Everything is nearly always there by now. A reel that keeps the player waiting is left out.
            bool jumped = cutting; cutting = false; if (Running is { } old) { old.End(); scene?.Stop(jumped ? .15f : .3f, !jumped); scene = null; } reel = -1; Dim(1); if (!r.Ready()) { actTime = Lead + start; waited += dt; if (waited > 9) { waited = 0; actTime += r.Length; } if (filming) frame.Show(r, 0, false, dt, film.Reels); return; }
            waited = 0; if (!filming) { filming = true; space.Visible = false; hidden.Clear(); foreach (var c in GetChildren().OfType<CanvasItem>()) if (c != dark && c != frame && c != live && c.Visible) { hidden.Add(c); c.Visible = false; } }
            r.Begin(this); reel = now; actTime = Lead + start; t = start; Sound(r, jumped);
        }
        float at = t - start, end = r.Length; r.Show(at); scene?.Go(at); var veil = r.Veil; float gone = MapGeo.Smooth(end - .35f, end - .02f, at); dark.Color = gone > 0 ? Colors.Black.Alpha(gone) : veil; dark.Visible = dark.Color.A > 0; MoveChild(dark, -1); MoveChild(frame, -1); MoveChild(live, -1); frame.Show(r, at, now + 1 < film.Reels.Count, dt, film.Reels); live.Caption(r.Words(at).Head ?? "", r.Words(at).Text ?? "", r.Where < 0 ? frame.Edge : 0);
    }
    /// <summary>When the map begins to go dark, in seconds before the film.</summary>
    const float Dusk = -.34f;
    /// <summary>How long the map needs to come back after it.</summary>
    const float Dawn = .40f;
    void Dim(float a) { dark.Color = Colors.Black.Alpha(a); dark.Visible = a > 0; }
    /// <summary>A click in a film ends the reel that runs, or the whole opening, so that the player still sees what follows, and at last on the map what came of it.</summary>
    void NextReel()
    {
        // On the way to the film no reel runs yet. Then the clock says which one would come first, because the opening can be skipped already.
        var all = act!.Reels!.Reels; float start = 0; int at = 0; while (reel < 0 && at < all.Count - 1 && actTime - Lead > start + all[at].Length - .01f) start += all[at++].Length;
        at = Math.Max(reel, at); if (at < act.Reels.Opening) at = act.Reels.Opening - 1; actTime = Lead + all.Take(at + 1).Sum(r => r.Length); cutting = true;
    }

    /// <summary>Gives the picture back to the map. Calling it twice does no harm.</summary>
    void EndFilm(bool cut = false)
    {
        if (dark != null) Dim(0); frame?.Leave(); if (!filming) return; Quiet(cut || cutting); cutting = false; Running?.End(); filming = false; reel = -1;
        foreach (var c in hidden) if (IsInstanceValid(c)) c.Visible = true; hidden.Clear(); space.Visible = IsVisibleInTree(); if (space.Visible) cam.MakeCurrent(); dirty = true;
    }
}
