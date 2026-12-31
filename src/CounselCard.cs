using Godot;
using RedRising.Rules;
using Remark = RedRising.Rules.Aside;
using Color = Godot.Color;
using Manner = RedRising.Rules.Voice;

namespace RedRising;

/// <summary>
/// The Politico of whoever plays at this screen just now. Every place that shows counsel asks here: the replay, the card, the line above the orders and the council.
/// It asks Rules/Counsel.cs once for each new view or order, gives the orders of a proposal, and leads to the place that a matter is about.
/// </summary>
public class Adviser(GameScreen game)
{
    protected readonly GameScreen g = game; PlayerView? seen; List<Alert>? alerts; (bool Known, Proposal? Best) first; Council? council; Popover? sheet;
    protected List<Order> plan = []; CounselMemory Memory => g.Match.Memory(g.Seat);
    /// <summary>The tutorial teaches everything by itself, and when the match is over there is nothing left to advise.</summary>
    public bool Here => g.Guide == null && !g.V.Over && g.V.Me.Alive;

    // ------------------------------------------------------------ what there is to say

    protected virtual List<Alert> Find() => Counsel.Alerts(g.V, Memory, plan);
    protected virtual Alert? Pick(bool urgent) => Counsel.Card(g.V, Memory, Alerts, urgent);
    protected virtual Proposal? Best() => Counsel.First(g.V, Memory, plan);
    protected virtual Council Meet() => Counsel.Hold(g.V, Memory, plan);
    protected virtual Remark? Mean(Happening h) => Counsel.OnAir(g.V, Memory, h);

    void Look() { if (seen == g.V && plan.SequenceEqual(g.Orders)) return; (seen, plan, alerts, first, council) = (g.V, [.. g.Orders], null, default, null); }
    public IReadOnlyList<Alert> Alerts { get { Look(); return alerts ??= Here ? Find() : []; } }
    /// <summary>What should not wait, and is not taken care of by the orders of this turn.</summary>
    public IEnumerable<Alert> Open => Alerts.Where(a => a.Weight > Weight.Note && !a.Handled);
    /// <summary>The first thing to do, for the line above the orders.</summary>
    public Proposal? First { get { Look(); if (!first.Known) first = (true, Here ? Best() : null); return first.Best; } }
    public Council Hold() { Look(); return council ??= Meet(); }
    /// <summary>The one matter worth speaking up for on this turn, or null. It is said once Shown is called.</summary>
    public Alert? Card() => Here && Settings.Politico != Speaking.Asked ? Pick(Settings.Politico == Speaking.Urgent) : null;
    public void Shown(Alert a) => Counsel.Shown(g.V, Memory, a);
    /// <summary>What a story of the HC means for this player.</summary>
    public Remark? Means(Happening h) => Here ? Mean(h) : null;
    /// <summary>The same during the replay, where nobody has asked for it.</summary>
    public Remark? OnAir(Happening h) => Settings.Politico != Speaking.Asked && Means(h) is { } a && (Settings.Politico != Speaking.Urgent || a.Weight == Weight.Critical) ? a : null;
    /// <summary>A new turn has begun.</summary>
    public void Turn() { if (Here) Counsel.Turn(g.V, Memory); }

    // ------------------------------------------------------------ who says it

    /// <summary>The face of whoever speaks. Without a Politico in the house it is the steward.</summary>
    public TextureRect Face(int width) => Counsel.Speaker(g.V) is { } p && Counsel.VoiceOf(g.V) != Manner.Steward ? Portrait.Of(p, g.V.Me.Id, width) : Steward.Portrait(width);
    public string Name => Counsel.Speaker(g.V) is { } p && Counsel.VoiceOf(g.V) != Manner.Steward ? p.Name : Steward.Name;
    /// <summary>The color of a matter: a danger that cannot wait, one that should not, and news.</summary>
    public static Color Tone(Weight w) => w switch { Weight.Critical => Ui.Bad, Weight.Warning => Ui.Warn, _ => Ui.Accent };

    // ------------------------------------------------------------ what can be done with it

    public const string Hint = "Your Politico\nWhat stands against you, what every rival is up to, and what could be done this turn.\nKey: P";
    /// <summary>Holds the council, or ends it. It hangs from the panel with the orders, so that everything that is planned meanwhile stays in sight.</summary>
    public void Council()
    {
        if (!Here || g.Map.Playing) return; if (g.Window != null) g.CloseWindow(); if (g.Busy) return;
        sheet = Popover.Toggle(sheet, g, CounselSheet.Wide, () => g.Get<HudOrders>(), col => CounselSheet.Fill(g, this, col)); if (sheet != null) sheet.Opener = Key.P;
    }
    public bool Sits => sheet.Showing();
    /// <summary>An order was given or taken back, so the council has to think again.</summary>
    public void Again() { if (Sits) sheet!.Rebuild(); }

    /// <summary>Leads to the place where a matter can be looked at, or null when there is none.</summary>
    public Action? Way(Alert a) => Way(a.Matter, a.Region, a.House, a.Person, a.Answers.SelectMany(p => p.Orders));
    public Action? Way(Proposal p) => Way(p.Matter, p.Region, p.House, p.Orders.Select(o => o.Person).FirstOrDefault(x => x >= 0, -1), p.Orders);
    Action? Way(Matter m, int region, int house, int person, IEnumerable<Order> orders)
    {
        var side = g.Get<SidePanel>(); Action To(Action go) => () => { sheet?.Close(); go(); };
        if (m is Matter.Mood or Matter.Favor && orders.FirstOrDefault(o => o.Kind is OrderKind.Favor or OrderKind.Intimidate) is { } o) return To(() => g.LeaveCity(() => g.Get<HudColors>().Show(o.Color)));
        if (region >= 0) return To(g.V.IsMine(region) ? () => side.Tend(region, m is not (Matter.Rising or Matter.Uprising or Matter.Relief)) : m is Matter.Visit or Matter.Courted ? () => side.Call(region) : g.V.Borders(region) ? () => side.Aim(region) : () => g.Select(region, true));
        if (person >= 0 || m is Matter.Reward or Matter.Bribed or Matter.Betrayal) return To(() => g.Open(new CircleWindow()));
        if (house >= 0 && house != g.Seat) return To(() => g.Open(new RivalsWindow(house)));
        return m switch { Matter.Claim => To(() => g.LeaveCity(() => g.Get<HudGoal>().Open())), Matter.Law or Matter.Reform => To(() => g.Open(new ReformsWindow())), Matter.Pay or Matter.Mood => To(() => g.LeaveCity(() => g.Get<HudColors>().Foresee())), _ => null };
    }

    /// <summary>One proposal as a row: what to do, how much better it makes things, and what it costs. A click plans all of it.</summary>
    /// <param name="wide">The width of the row.</param>
    /// <param name="why">Whether the reason stands below, or only in the tooltip.</param>
    public Tile Row(Proposal p, int wide, bool why)
    {
        string? problem = g.Hurdle(p); var price = p.Orders.Aggregate(default(Price), (sum, o) => Balance.PriceOf(g.V.Me, o) is var x ? new(sum.Command + x.Command, sum.Credits + x.Credits, sum.Helium + x.Helium, sum.Influence + x.Influence) : sum); bool odds = !double.IsNaN(p.After);
        var t = new Tile(() => g.Follow(p), $"{Words(p.Text)}\n{Words(p.Why)}{(Odds(p) is var change && change != "" ? "\n" + change : "")}{(p.Instead.Count > 0 ? $"\nInstead of: {string.Join(", ", p.Instead.Select(g.Describe))}" : "")}\nCost: {Kit.CostText(price)}{(problem != null ? "\n!" + problem : "")}", 9, why ? 6 : 3, new(1, 1, 1, .07f)) { Disabled = problem != null };
        if (problem != null) t.Body.Modulate = new(1, 1, 1, .5f); var row = t.Body.Min(wide, 30).Add(Kit.Row(9)); row.Add(Kit.Icon(Icon(p), 18, Ui.Accent)).Mid(); var cost = Kit.Cost(price); var gain = odds ? Hud.Label((double.IsNaN(p.Before) ? "" : $"{Math.Round(p.Before * 100)} ") + $"→ {WindowParts.Percent(p.After)}", 15, Ui.Good, Ui.CondSemi) : null; float Broad(Control? c) => c == null ? 0 : c.GetCombinedMinimumSize().X + 9; float room = wide - 18 - 18 - 9 - Broad(cost) - Broad(gain);
        var say = row.Add(Kit.Col(-2)).Grow().Mid(); say.Add(Trim(Hud.Label(Words(p.Text), 15, Ui.Text, Ui.Medium), room)); if (why) { var l = say.Add(Hud.Label(Words(p.Why), 14, Ui.Dim, wrap: true)); (l.CustomMinimumSize, l.Size) = (new(room, 0), new(room, 0)); l.MaxLinesVisible = 2; }
        if (gain != null) row.Add(gain).Mid(); row.Add(cost).Mid(); return t;
    }
    /// <summary>What a proposal does to the chance that it is about, or nothing.</summary>
    public static string Odds(Proposal p) => double.IsNaN(p.Before) || double.IsNaN(p.After) ? "" : $"The chance goes from {WindowParts.Percent(p.Before)} to {WindowParts.Percent(p.After)}.";
    /// <summary>The reason in a few words: the change of the chance, or else the name of the matter that it answers.</summary>
    public string Brief(Proposal p) => Odds(p) is var odds && odds != "" ? odds : Alerts.FirstOrDefault(a => a.Answers.Any(x => x.Key == p.Key)) is { } a ? Words(a.Title) : "";
    public string Icon(Proposal p) => p.Orders.Count > 0 ? g.IconOf(p.Orders[0]) : "check";
    /// <summary>A line that never makes its row wider. What does not fit stands in the tooltip.</summary>
    public static Label Trim(Label l, float room) { l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.CustomMinimumSize = new(room, 0); return l; }
    public static string Words(string text) => Teach.Speak(text);
}

/// <summary>
/// The Politico speaks up: one matter, at most once in a turn, after the replay and after the first question. It lies beside the globe and stops nothing.
/// Up to two answers can be given with one click. The card goes as soon as the orders take care of the matter, and whatever it said also stands in the council.
/// </summary>
public partial class CounselCard : NoteCard
{
    const int Small = 68, Text = Wide - 24 - 12 - Small; Alert? now; PlayerView? view; int orders; double rest, shown; bool asked; readonly List<Control> less = []; Control? second; readonly float[] highs = new float[Forms]; int form;
    /// <summary>With everything, without the second answer, and only the title with the first answer.</summary>
    const int Forms = 3;
    public CounselCard() { }
    public CounselCard(GameScreen game) { g = game; MouseFilter = MouseFilterEnum.Ignore; }
    /// <summary>While the Politico has the floor, Festus waits.</summary>
    public bool Speaks => now != null && card.Visible;

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(g)) return; var a = g.Politico; if (view != g.V) { (view, now, asked, rest) = (g.V, null, false, .8); Show(false); }
        if (g.Busy || g.Map.Playing || !a.Here) { if (now != null && g.Window != null && shown > 4) now = null; Show(false); rest = Math.Max(rest, .8); return; }
        if (a.Sits) { asked = true; now = null; Show(false); return; }   // whoever has asked hears everything there
        if (now == null) { if (!asked && (rest -= delta) <= 0) Ask(a); return; }
        if (orders != g.Orders.Count) { orders = g.Orders.Count; if (a.Alerts.FirstOrDefault(x => x.Key == now.Key) is not { Handled: false } still) { Leave(); return; } Build(now = still); }
        shown += delta; int f = Form(); if (f < 0) { Show(false); return; } if (f != form) Take(f); Show(true); Place();
    }
    void Ask(Adviser a)
    {
        if (a.Card() is not { } x) { asked = true; return; }
        // In the first match Festus goes first, unless the matter cannot wait. He takes a moment to begin.
        if (x.Weight != Weight.Critical && (g.Notes && rest > -1.6 || g.GetChildren().OfType<NoteCard>().Any(n => n != this && n.Lies.Size != default))) return;
        (now, asked, orders, shown) = (x, true, g.Orders.Count, 0); a.Shown(x); Build(x); card.Appear(.25f); Sfx.Play("hc_politico", x.Weight == Weight.Critical ? -3 : -7);
        // What the Politico has said Festus does not have to say again.
        if (x.Matter switch { Matter.ClaimMade => "claimant", Matter.WarOnUs => "war", Matter.Rising or Matter.Uprising => "rising", Matter.Bribed or Matter.Betrayal => "disloyal", _ => "" } is var key && key != "" && Teach.Seen is var seen && !seen.Contains(key)) Teach.Seen = [.. seen, key];
    }
    void Leave() { now = null; Show(false); }
#if DEBUG
    public void Again4Test() => (view, orders) = (null, -1);
#endif

    void Build(Alert a)
    {
        var p = g.Politico; card.Clear(); less.Clear(); var col = card.Add(Kit.Col(7)); var row = col.Add(Kit.Row(12)); var left = row.Add(Kit.Col(3)); left.SizeFlagsVertical = SizeFlags.ShrinkBegin; less.Add(left); var face = left.Add(new Tile(p.Council, Adviser.Hint, 0, 0)); face.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; face.Body.Add(p.Face(Small)); Sized(face);
        int more = p.Open.Count(x => x.Key != a.Key); if (more > 0) { var b = Sized(left.Add(Word($"+{more} more", p.Council, "Hear everything\nKey: P"))); b.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; }
        var side = row.Add(Kit.Col(4)); side.CustomMinimumSize = new(Text, 0); var head = side.Add(Kit.Row(4)); string name = Adviser.Words(a.Title);
        if (p.Way(a) is { } go) Sized(head.Add(Word("Show me", go, "Show me\nGoes to the place that this is about.", Ui.Text))); Sized(head.Add(Word("Later", Leave, "Later\nYour Politico keeps it in mind. You find it above your orders.")));
        // A long title gets a second line sooner than small letters.
        int room = Text - 4 - (int)head.GetCombinedMinimumSize().X; int size = Aloft.Fit(Ui.Semi, name, room, 17, 15); var title = head.Add(Broad(Kit.Label(name, size, Adviser.Tone(a.Weight), Ui.Semi, Ui.Semi.GetStringSize(name, fontSize: size).X > room), room)); head.MoveChild(title, 0);
        side.Add(Kit.Ticks()); var words = Broad(side.Add(Kit.Label(Adviser.Words(a.Text), 15, new("e6e6e2"), Ui.Serif, true)), Text); words.AddThemeConstantOverride("line_spacing", Ui.Serif.GetMultilineStringSize(words.Text, width: Text, fontSize: 15).Y > 4.5f * Ui.Serif.GetHeight(15) ? 0 : 2); less.Add(words); title.TooltipText = $"{a.Title}\n{a.Text}"; title.MouseFilter = MouseFilterEnum.Pass;
        var answers = a.Answers.Take(2).Select(x => Sized(col.Add(p.Row(x, Wide - 24, false)))).ToList(); second = answers.Count > 1 ? answers[1] : null; for (int f = Forms - 1; f >= 0; f--) { Take(f); card.ResetSize(); highs[f] = card.Size.Y; }
    }
    /// <summary>A quiet button that is only a word.</summary>
    static Tile Word(string text, Action press, string tip, Color? ink = null) { var t = new Tile(press, tip, 5, 1); t.Body.Add(Hud.Label(text, 14, ink ?? Ui.Dim, Ui.Medium)); return t.Mid(); }
    /// <summary>A tile learns its size a moment after it was made, but the card has to know at once how high it is.</summary>
    static Tile Sized(Tile t) { t.CustomMinimumSize = t.Body.GetCombinedMinimumSize(); return t; }
    void Take(int f) { form = f; second?.Visible = f == 0; foreach (var c in less) c.Visible = f < 2; }
    /// <summary>The largest form that finds a place, or -1. The corner below the Colors comes first, because a card that jumps from side to side is worse than a short one.</summary>
    int Form() { for (int f = 0; f < 2; f++) if (Corner(highs[f])) return f; for (int f = 0; f < Forms; f++) if (Fits(highs[f])) return f; return -1; }
}
