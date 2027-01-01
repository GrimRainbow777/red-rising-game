using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The Politico speaks up: one matter, at most once in a turn, after the replay and after the first question. It lies beside the globe and stops nothing.
/// Up to two answers can be given with one click. The card goes as soon as the orders take care of the matter, and whatever it said also stands in the council.
/// </summary>
public partial class CounselCard : NoteCard
{
    const int Small = 68, Text = Wide - 24 - 12 - Small; Alert? now; PlayerView? view; List<Order> plan = []; double rest, shown; bool asked; readonly List<Control> less = []; Control? second, brief, side; readonly float[] highs = new float[Forms]; int form;
    /// <summary>With everything, without the second answer, and only the title with the first answer.</summary>
    const int Forms = 3;
    public CounselCard() { }
    public CounselCard(GameScreen game) { g = game; MouseFilter = MouseFilterEnum.Ignore; }
    /// <summary>While the Politico has the floor, Festus waits.</summary>
    public bool Speaks => now != null && card.Visible;
    /// <summary>What stands on it just now.</summary>
    public Alert? Said => Speaks ? now : null;

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(g)) return; var was = Said; Step(delta); if (Said?.Key != was?.Key) g.Politico.Spoken();
    }
    void Step(double delta)
    {
        var a = g.Politico; if (view != g.V) { (view, now, asked, rest) = (g.V, null, false, .8); Show(false); }
        if (g.Busy || g.Map.Playing || !a.Here) { if (now != null && g.Window != null && shown > 4) now = null; Show(false); rest = Math.Max(rest, .8); return; }
        if (a.Sits) { if (!asked && a.Card() is { } heard) a.Shown(heard); asked = true; now = null; Show(false); return; }   // whoever has asked hears everything there, and not once more on the next turn
        if (now == null) { if (!asked && (rest -= delta) <= 0) Ask(a); return; }
        if (!plan.SequenceEqual(g.Orders)) { plan = [.. g.Orders]; if (a.Alerts.FirstOrDefault(x => x.Key == now.Key) is not { Handled: false } still) { Leave(); return; } Build(now = still); }
        shown += delta; int f = Form(); if (f < 0) { Show(false); return; } if (f != form) Take(f); Show(true); Place();
    }
    void Ask(Adviser a)
    {
        if (a.Card() is not { } x) { asked = true; return; }
        // In the first match Festus goes first, unless the matter cannot wait. He takes a moment to begin.
        if (x.Weight != Weight.Critical && (g.Notes && rest > -1.6 || g.GetChildren().OfType<NoteCard>().Any(n => n != this && n.Lies.Size != default))) return;
        (now, asked, plan, shown) = (x, true, [.. g.Orders], 0); a.Shown(x); Build(x); card.Appear(.25f); Sfx.Play("hc_politico", x.Weight == Weight.Critical ? -3 : -7);
        // What the Politico has said Festus does not have to say again.
        if (x.Matter switch { Matter.ClaimMade => "claimant", Matter.WarOnUs => "war", Matter.Rising or Matter.Uprising => "rising", Matter.Bribed or Matter.Betrayal => "disloyal", _ => "" } is var key && key != "" && Teach.Seen is var seen && !seen.Contains(key)) Teach.Seen = [.. seen, key];
    }
    void Leave() { now = null; Show(false); }
#if DEBUG
    /// <summary>Brings up an open matter now, whatever was said before.</summary>
    public string? Say4Test(Matter m) { if (g.Politico.Alerts.FirstOrDefault(a => a.Matter == m) is not { } a) return $"nothing about {m} is open"; (view, now, asked, plan, shown) = (g.V, a, true, [.. g.Orders], 0); Build(a); return null; }
#endif

    void Build(Alert a)
    {
        var p = g.Politico; card.Clear(); less.Clear(); var col = card.Add(Kit.Col(7)); var row = col.Add(Kit.Row(12)); var left = row.Add(Kit.Col(3)); left.SizeFlagsVertical = SizeFlags.ShrinkBegin; less.Add(left); var face = left.Add(new Tile(p.Council, Adviser.Hint, 0, 0)); face.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; face.Body.Add(p.Face(Small)); Sized(face);
        int more = p.Open.Count(x => x.Key != a.Key); if (more > 0) { var b = Sized(left.Add(Word($"+{more} more", p.Council, "Hear everything\nKey: P"))); b.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; }
        var side = row.Add(Kit.Col(4)); this.side = side; var head = side.Add(Kit.Row(4)); string name = Adviser.Words(a.Title);
        if (p.Way(a) is { } go) Sized(head.Add(Word("Show me", go, "Show me\nGoes to the place that this is about.", Ui.Text))); Sized(head.Add(Word("Later", Leave, "Later\nYour Politico keeps it in mind. You find it above your orders.")));
        // A long title gets a second line sooner than small letters. The short form has no face beside it, so it has its own title, as wide as the card.
        int beside = (int)head.GetCombinedMinimumSize().X; Label Title(int wide) { int room = wide - 4 - beside, size = Aloft.Fit(Ui.Semi, name, room, 17, 15); var l = head.Add(Broad(Kit.Label(name, size, Adviser.Tone(a.Weight), Ui.Semi, Ui.Semi.GetStringSize(name, fontSize: size).X > room), room)); head.MoveChild(l, 0); l.TooltipText = $"{a.Title}\n{a.Text}"; l.MouseFilter = MouseFilterEnum.Pass; return l; }
        less.Add(Title(Text)); brief = Title(Wide - 24);
        side.Add(Kit.Ticks()); var words = Broad(side.Add(Kit.Label(Adviser.Words(a.Text), 15, new("e6e6e2"), Ui.Serif, true)), Text); words.AddThemeConstantOverride("line_spacing", Ui.Serif.GetMultilineStringSize(words.Text, width: Text, fontSize: 15).Y > 4.5f * Ui.Serif.GetHeight(15) ? 0 : 2); less.Add(words);
        var answers = a.Answers.Take(2).Select(x => Sized(col.Add(p.Row(x, Wide - 24, false)))).ToList(); second = answers.Count > 1 ? answers[1] : null; for (int f = Forms - 1; f >= 0; f--) { Take(f); card.ResetSize(); highs[f] = card.Size.Y; }
    }
    /// <summary>A quiet button that is only a word.</summary>
    static Tile Word(string text, Action press, string tip, Color? ink = null) { var t = new Tile(press, tip, 5, 1); t.Body.Add(Hud.Label(text, 14, ink ?? Ui.Dim, Ui.Medium)); return t.Mid(); }
    /// <summary>A tile learns its size a moment after it was made, but the card has to know at once how high it is.</summary>
    static Tile Sized(Tile t) { t.CustomMinimumSize = t.Body.GetCombinedMinimumSize(); return t; }
    void Take(int f) { form = f; second?.Visible = f == 0; foreach (var c in less) c.Visible = f < 2; brief?.Visible = f == 2; side?.CustomMinimumSize = new(f == 2 ? Wide - 24 : Text, 0); }
    /// <summary>The largest form that finds a place, or -1. The corner below the Colors comes first, because a card that jumps from side to side is worse than a short one.</summary>
    int Form() { for (int f = 0; f < 2; f++) if (Corner(highs[f])) return f; for (int f = 0; f < Forms; f++) if (Fits(highs[f])) return f; return -1; }
}
