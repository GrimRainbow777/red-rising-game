using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using Manner = RedRising.Rules.Voice;

namespace RedRising;

/// <summary>
/// The council: everything that the Politico has to say at once, for the player who asks. On the left where the House stands and one line for every rival, on the right what could be done and what is still open.
/// It is written anew after every order, so whoever takes a proposal sees at once what is left.
/// </summary>
public static class CounselSheet
{
    public const int Wide = 880; const int Half = (Wide - 36 - 37 - 8) / 2;

    public static void Fill(GameScreen g, Adviser p, VBoxContainer on)
    {
        // The panel with the orders grows upward while the council sits on it, so there has to be room for its largest size. What does not fit there scrolls.
        var c = p.Hold(); float most = g.Size.Y - 268 - 36; var scroll = on.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }); scroll.GetVScrollBar().CustomMinimumSize = new(6, 0); var row = scroll.Add(Kit.Row(18)); void Fit() { var need = row.GetCombinedMinimumSize(); scroll.CustomMinimumSize = new(Wide - 36, Math.Min(need.Y, most)); } row.MinimumSizeChanged += Fit; Callable.From(() => { if (GodotObject.IsInstanceValid(row)) Fit(); }).CallDeferred();
        var left = row.Add(Kit.Col(9)); left.CustomMinimumSize = new(Half, 0); row.Add(new ColorRect { Color = Ui.Faint }.Quiet()).Min(1); var right = row.Add(Kit.Col(9)); right.CustomMinimumSize = new(Half, 0);

        var top = left.Add(Kit.Row(14)); top.Add(p.Face(78)).SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; var say = top.Add(Kit.Col(3)).Grow().Mid(); bool steward = c.Voice == Manner.Steward; say.Add(Kit.Label(p.Name, 18, Ui.Text, Ui.Semi)); say.Add(Hud.Label(steward ? c.Speaker == null ? "Your steward. You have no Politico." : $"Your steward, while {c.Speaker.Name} is away" : "Your Politico", 14, Ui.Dim)); if (c.Opening != "") say.Add(Prose(c.Opening, 16, Half - 92, Ui.Serif));
        foreach (var (topic, text, weight) in c.Points) { var x = left.Add(Kit.Col(2)); var h = x.Add(Kit.Row(7)); if (weight > Weight.Note) h.Add(Mark(weight)); h.Add(Hud.Label(topic, 13, weight > Weight.Note ? Adviser.Tone(weight) : Ui.Text, Ui.Head)); x.Add(Kit.Ticks(4)); x.Add(Prose(text, 15, Half)); }
        if (c.Rivals.Count > 0)
        {
            left.Add(Head("The rivals")); var all = left.Add(Kit.Col(4));
            foreach (var (seat, text, weight) in c.Rivals) { var t = all.Add(new Tile(() => { p.Council(); g.Open(new RivalsWindow(seat)); }, $"{g.HouseName(seat)}\nShows everything that is known about them.", 6, 3)); var r = t.Body.Min(Half).Add(Kit.Row(9)); r.Add(Kit.Badge(g.HouseOf(seat), 24)); r.Add(Prose(text, 14, Half - 45, null, weight > Weight.Note ? Adviser.Tone(weight).Lerp(Ui.Text, .35f) : Ui.Dim)).Mid(); }
        }

        if (c.Proposals.Count > 0) { right.Add(Head(steward || c.Voice == Manner.Cool ? "What can be done" : "What I would do")); var all = right.Add(Kit.Col(6)); foreach (var x in c.Proposals.Take(3)) all.Add(p.Row(x, Half, true)); }
        var open = c.Alerts.Where(a => !a.Handled).ToList(); var done = c.Alerts.Where(a => a.Handled).ToList(); right.Add(Head(open.Count == 0 ? "Nothing is open" : "What is open")); if (open.Count == 0) right.Add(Prose(done.Count > 0 ? "Your orders take care of everything that could wait for you." : "There is nothing that should worry you this turn.", 15, Half));
        var list = right.Add(Kit.Col(4)); foreach (var a in open) list.Add(Matter(g, p, a, false)); foreach (var a in done) list.Add(Matter(g, p, a, true));
    }
    static Control Head(string text) { var c = Kit.Col(4); c.Add(Kit.Label(text, 13, Ui.Text, Ui.Head)); c.Add(Kit.Ticks(4)); return c; }
    /// <summary>One matter with its title and its words. A click goes to the place, if there is one.</summary>
    static Control Matter(GameScreen g, Adviser p, Alert a, bool done)
    {
        var go = p.Way(a); const int room = Half - 14; var t = new Tile(() => go?.Invoke(), go == null ? "" : "Show me", 7, 4) { Disabled = go == null }; if (go == null) t.MouseFilter = Control.MouseFilterEnum.Pass; var r = t.Body.Min(room).Add(Kit.Row(9)); r.Add(done ? Kit.Icon("check", 13, Ui.Good) : Mark(a.Weight)).SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        var say = r.Add(Kit.Col(0)).Grow(); say.Add(Hud.Label(Adviser.Words(a.Title), 15, done ? Ui.Dim : a.Weight > Weight.Note ? Adviser.Tone(a.Weight) : Ui.Text, Ui.Medium)); if (done) say.Add(Hud.Label("Your orders take care of it.", 14, Ui.Dim)); else say.Add(Prose(a.Text, 14, room - 14 - 22 - (go == null ? 0 : 21), null, Ui.Dim)); if (go != null) r.Add(new Chevron()).Mid(); return t;
    }
    /// <summary>A small square in the color of the weight, level with the first line beside it.</summary>
    static Control Mark(Weight w) { var m = Kit.Pad(0, 6, 0, 0); m.Add(new ColorRect { Color = w == Weight.Note ? Ui.Mute : Adviser.Tone(w) }.Quiet()).Min(9, 9); return m; }
    static Label Prose(string text, int size, float wide, Font? font = null, Color? ink = null) { var l = Hud.Label(Adviser.Words(text), size, ink ?? new("e6e6e2"), font, true); (l.CustomMinimumSize, l.Size) = (new(wide, 0), new(wide, 0)); return l; }
}
