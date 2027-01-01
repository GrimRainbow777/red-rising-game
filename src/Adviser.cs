using Godot;
using RedRising.Rules;
using Remark = RedRising.Rules.Aside;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The Politico of whoever plays at this screen just now. Every place that shows counsel asks here: the replay, the card, the line above the orders and the council.
/// It asks Rules/Counsel.cs once for each new view or order, gives the orders of a proposal, and leads to the place that a matter is about.
/// </summary>
public sealed class Adviser(GameScreen game)
{
    readonly GameScreen g = game; PlayerView? seen, told; List<Alert>? alerts; IReadOnlyDictionary<Happening, Remark> stories = new Dictionary<Happening, Remark>(); (Proposal? Do, Alert? See)? line; Council? council; Popover? sheet;
    List<Order> plan = []; CounselMemory Memory => g.Match.Memory(g.Seat);
    /// <summary>The tutorial teaches everything by itself, and when the match is over there is nothing left to advise.</summary>
    public bool Here => g.Guide == null && !g.V.Over && g.V.Me.Alive;

    // ------------------------------------------------------------ what there is to say

    void Look() { if (seen == g.V && plan.SequenceEqual(g.Orders)) return; (seen, plan, alerts, line, council) = (g.V, [.. g.Orders], null, null, null); }
    public IReadOnlyList<Alert> Alerts { get { Look(); return alerts ??= Here ? Counsel.Alerts(g.V, Memory, plan) : []; } }
    /// <summary>What should not wait, and is not taken care of by the orders of this turn.</summary>
    public IEnumerable<Alert> Open => Alerts.Where(a => a.Weight > Weight.Note && !a.Handled);
    /// <summary>What stands above the orders: something to do, or else a matter to look at. While the card is there it is something that the card does not say.</summary>
    public (Proposal? Do, Alert? See) Line { get { Look(); return line ??= Here ? Counsel.Above(g.V, Memory, plan, Alerts, g.Card.Said) : default; } }
    /// <summary>The card has come or gone.</summary>
    public void Spoken() { line = null; g.Get<HudOrders>().Refresh(); }
    public Council Hold() { Look(); return council ??= Counsel.Hold(g.V, Memory, plan); }
    /// <summary>The council stands open, so all of it has been said.</summary>
    public void Heard(Council c) => Counsel.Heard(g.V, Memory, c);
    /// <summary>The one matter worth speaking up for on this turn, or null. It is said once Shown is called.</summary>
    public Alert? Card() => Here && Settings.Politico != Speaking.Asked ? Counsel.Card(g.V, Memory, Alerts, Settings.Politico == Speaking.Urgent) : null;
    public void Shown(Alert a) => Counsel.Shown(g.V, Memory, a);
    /// <summary>What a story of the HC means for this player.</summary>
    public Remark? Means(Happening h) { if (!Here) return null; if (told != g.V) (told, stories) = (g.V, Counsel.OnAir(g.V, Memory)); return stories.GetValueOrDefault(h); }
    /// <summary>The same for a report that nobody acts out on the map, such as a reform or a feud.</summary>
    public Remark? Means(News n) => Here ? Counsel.OnAir(g.V, Memory, n) : null;
    /// <summary>The same during the replay, where nobody has asked for it.</summary>
    public Remark? OnAir(Happening h) => Settings.Politico != Speaking.Asked && Means(h) is { } a && (Settings.Politico != Speaking.Urgent || a.Weight == Weight.Critical) ? a : null;
    /// <summary>It was heard beside the HC, so nothing else says it again on this turn.</summary>
    public void Heard(Remark said) { Counsel.Heard(Memory, said); seen = null; }
    /// <summary>A new turn has begun.</summary>
    public void Turn() { if (Here) Counsel.Turn(g.V, Memory); }

    // ------------------------------------------------------------ what windows and dialogs ask

    /// <summary>A word before an order that could be given now.</summary>
    public Remark? Before(Order o) => Here ? Counsel.Before(g.V, Memory, o, g.Orders) : null;
    /// <summary>The same as a line for its tooltip.</summary>
    public string Tip(Order o) => Before(o) is { } said ? CounselLine.Tip(Called, said) : "";
    /// <summary>What to answer in a decision. Below 0 there is a word, but none for an answer.</summary>
    public (int Option, Remark Said)? On(Decision d) => Here && Counsel.On(g.V, d, [.. g.Orders.Where(o => o.Kind != OrderKind.Answer || o.Decision != d.Id)]) is var (option, text) ? (option, new(Weight.Note, "", text)) : null;
    /// <summary>One line on a rival House.</summary>
    public Remark? Rival(int seat) => Here ? Hold().Rivals.Where(r => r.Seat == seat && r.Text != "" && !(Alone && r.Weight == Weight.Note)).Select(r => new Remark(r.Weight, "", r.Text)).FirstOrDefault() : null;
    /// <summary>The word on the claim before it is made, and what threatens it most while it stands.</summary>
    public Remark? Claim() => !g.V.Me.Claiming ? Before(new(OrderKind.PressClaim)) : Alerts.FirstOrDefault(a => !a.Handled && a.Matter is Matter.SeatWeak or Matter.LandWeak or Matter.LandLost or Matter.Fleet or Matter.WarOnUs or Matter.Uprising) is { } a ? new(a.Weight, a.Title, a.Text) : null;
    /// <summary>The reform that would help most now, and why.</summary>
    public (string Key, Remark Said)? Law() => Here && Hold().Proposals.FirstOrDefault(p => p.Orders.Any(o => o.Kind == OrderKind.Reform)) is { } p ? (p.Orders.First(o => o.Kind == OrderKind.Reform).Key, new(Weight.Note, p.Text, p.Why)) : null;

    // ------------------------------------------------------------ who says it

    Person? Speaker => Counsel.Speaker(g.V); Person? Away => g.V.Me.Circle.Find(p => p.Office == Office.Politico && p.GuestOf >= 0);
    /// <summary>The face of whoever speaks. Without a Politico in the house it is the steward.</summary>
    public TextureRect Face(int width) => Speaker is { } p ? Portrait.Of(p, g.V.Me.Id, width) : Steward.Portrait(width);
    public string Name => Speaker?.Name ?? Steward.Name;
    public string Called => Speaker is { } p ? WindowParts.FirstName(p) : Steward.Name;
    public bool Alone => Speaker == null;
    public string Rank => Speaker is { } own ? Counsel.VoiceOf(g.V) switch { Rules.Voice.Cool => $"Your Politico. {Hud.Points(own.Loyalty)} loyalty: facts, but no advice", Rules.Voice.Evasive => $"Your Politico. {Hud.Points(own.Loyalty)} loyalty: they hold things back", _ => "Your Politico" } : Away is { } p ? $"Your steward, while {WindowParts.FirstName(p)} is away" : "Your steward. You have no Politico.";
    /// <summary>How much this counsel is worth.</summary>
    public string Manner => Counsel.VoiceOf(g.V) switch
    {
        Rules.Voice.Full => "They know what your House can see, and nothing more.",
        Rules.Voice.Cool => "Their loyalty has worn thin. You still get the facts, but no advice from the heart.",
        Rules.Voice.Evasive => "Their loyalty is almost gone, and they no longer tell you everything.",
        _ => Away is { } p ? $"Your Politico lives with {g.HouseName(p.GuestOf)}. Until they are home you hear only what everybody knows." : "Your House has no Politico, so you hear only what everybody knows.",
    };
    /// <summary>The color of a matter: a danger that cannot wait, one that should not, and news.</summary>
    public static Color Tone(Weight w) => w switch { Weight.Critical => Ui.Bad, Weight.Warning => Ui.Warn, _ => Ui.Mute };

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
        var side = g.Get<SidePanel>(); Action To(Action go) => () => { if (Sits) sheet!.Close(); go(); };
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
        if (problem != null) t.Body.Modulate = new(1, 1, 1, .5f); var all = t.Body.Min(wide, 30).Add(Kit.Col(1)).Mid(); var row = all.Add(Kit.Row(9)); row.Add(Kit.Icon(Icon(p), 18, Ui.Accent)).Mid(); var cost = Kit.Cost(price); var gain = !odds ? null : p.Later ? Hud.Label($"then {WindowParts.Percent(p.After)}", 15, Ui.Dim, Ui.CondSemi) : Hud.Label((double.IsNaN(p.Before) ? "" : $"{Math.Round(p.Before * 100)} ") + $"→ {WindowParts.Percent(p.After)}", 15, Ui.Good, Ui.CondSemi); float Broad(Control? c) => c == null ? 0 : c.GetCombinedMinimumSize().X + 9; float room = wide - 18 - 18 - 9 - Broad(cost) - Broad(gain);
        row.Add(Fold(Hud.Label(Words(p.Text), 15, Ui.Text, Ui.Medium, true), room, 2)).Grow().Mid();
        if (gain != null) row.Add(gain).Mid(); row.Add(cost).Mid(); if (why) all.Add(Kit.Pad(27, 0, 0, 0)).Add(Fold(Hud.Label(Words(p.Why), 14, Ui.Dim, wrap: true), wide - 18 - 27, 4)); return t;
    }
    /// <summary>What a proposal does to the chance that it is about, or nothing.</summary>
    public static string Odds(Proposal p) => double.IsNaN(p.Before) || double.IsNaN(p.After) ? "" : p.Later ? $"Nothing changes this turn. From the next one on the chance is {WindowParts.Percent(p.After)} instead of {WindowParts.Percent(p.Before)}." : $"The chance goes from {WindowParts.Percent(p.Before)} to {WindowParts.Percent(p.After)}.";
    /// <summary>The reason in a few words: the chance, or what comes of it. Empty when only the reason itself can tell it.</summary>
    public string Brief(Proposal p) => p.Later && !double.IsNaN(p.After) ? $"Ready next turn. The chance is then {WindowParts.Percent(p.After)}." : Odds(p) is var odds && odds != "" ? odds : !double.IsNaN(p.After) ? $"It succeeds with a chance of {WindowParts.Percent(p.After)}." : p.Orders[0].Kind switch
    {
        OrderKind.Reform => "The earlier, the longer it works for us.", OrderKind.OfferTruce => "They would probably sign it.", OrderKind.PressClaim => "Everything for it is there.", OrderKind.Recruit => "They are ready when the next turn begins.", OrderKind.Build => "In time it pays for itself.",
        OrderKind.Court => Talks.Court(g.V, p.Region).Visits is > 1 and var n ? $"After {n} visits they join us." : "They join us after this visit.", _ => "",
    };
    public string Icon(Proposal p) => p.Orders.Count > 0 ? g.IconOf(p.Orders[0]) : "check";
    /// <summary>Words that take a few lines at the most, and tell their height at once.</summary>
    static Label Fold(Label l, float room, int lines) { (l.CustomMinimumSize, l.Size, l.MaxLinesVisible, l.TextOverrunBehavior) = (new(room, 0), new(room, 0), lines, TextServer.OverrunBehavior.TrimWordEllipsis); return l; }
    /// <summary>A line that never makes its row wider. What does not fit stands in the tooltip.</summary>
    public static Label Trim(Label l, float room) { l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.CustomMinimumSize = new(room, 0); return l; }
    public static string Words(string text) => Teach.Speak(Full(text));
#if DEBUG
    /// <summary>Makes every sentence as long as the longest that there may ever be, to see whether all of it fits.</summary>
    public static bool Long4Test;
    static string Full(string text)
    {
        if (!Long4Test || text == "") return text; bool said = text[^1] is '.' or '?'; int most = said ? Counsel.LongestText : Counsel.LongestTitle; string more = (said ? ", and I have checked that twice with everybody who could know it, because I would rather trouble you now, my liege, than be sorry for all of us on the day after tomorrow" : " in the Venusian Shipyards and beyond");
        return text.Length >= most - 1 ? text : (said ? text[..^1] : text) + more[..Math.Min(more.Length, most - text.Length)].TrimEnd(' ', ',') + (said ? "." : "");
    }
#else
    static string Full(string text) => text;
#endif
}
