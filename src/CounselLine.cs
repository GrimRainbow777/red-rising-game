using Godot;
using RedRising.Rules;
using Word = RedRising.Rules.Aside;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What the Politico says, the same in every window and dialog: a small portrait, a thin line in the color of its weight, and one or two sentences in the letters of the book. While the office is empty the steward speaks.</summary>
public partial class CounselLine : RichBox
{
    /// <summary>The portrait with the line beside it, and the air before the words.</summary>
    public const int Face = 34, Side = Face + 2 + 2 * Air; const int Air = 11, Letters = 15; static readonly Color ink = new("dcdcda");
    public CounselLine() { }
    public CounselLine(GameScreen g, Word said)
    {
        var v = g.V; var row = this.Grow().Mid().Add(Kit.Row(Air)).Quiet(); row.Add(Counsel.Speaker(v) is { } who ? Portrait.Of(who, v.Me.Id, Face) : Steward.Portrait(Face)); row.Add(new ColorRect { Color = Tone(said.Weight) }.Quiet()).Min(2);
        row.Add(Words(said.Text, ink)).Mid(); TooltipText = (said.Title == "" ? "" : said.Title + "\n") + Rank(g) + "\n" + Manner(g);
    }
    static Label Words(string text, Color color) { var l = Kit.Label(Teach.Speak(text), Letters, color, Ui.Serif, true).Quiet(); l.AddThemeConstantOverride("line_spacing", 1); return l; }
    /// <summary>So high the words become in this width, for a window that has to share out its room beforehand.</summary>
    public static float High(string text, float room) { var s = Ui.Serif.GetMultilineStringSize(Kit.Tied(text), width: room - Side, fontSize: Letters); return Math.Max(Face * 1.2f, s.Y + s.Y / Ui.Serif.GetHeight(Letters)); }
    public static Color Tone(Weight w) => w switch { Weight.Critical => Ui.Bad, Weight.Warning => Ui.Warn, _ => Ui.Mute };

    /// <summary>The sign on something that the Politico has a view on. It is only a sign, and nothing that could be pressed or chosen.</summary>
    public static Control Mark(Weight w = Weight.Note, int size = 15) => Kit.Icon("politico", size, w == Weight.Note ? Ui.Dim : Tone(w)).Quiet().Mid();

    // ------------------------------------------------------------ who speaks

    public static string Called(PlayerView v) => Counsel.Speaker(v) is { } p ? WindowParts.FirstName(p) : Steward.Name;
    static string Rank(GameScreen g) => Counsel.Speaker(g.V) is { } p ? $"{p.Name}, your Politico" : $"{Steward.Name}, your steward";
    /// <summary>How much this counsel is worth.</summary>
    static string Manner(GameScreen g) => Counsel.VoiceOf(g.V) switch
    {
        Rules.Voice.Full => "They know what your House can see, and nothing more.",
        Rules.Voice.Cool => "Their loyalty has worn thin. You still get the facts, but no advice from the heart.",
        Rules.Voice.Evasive => "Their loyalty is almost gone, and they no longer tell you everything.",
        _ => g.V.Me.Circle.Find(p => p.Office == Office.Politico) is { GuestOf: >= 0 } away ? $"Your Politico lives with {g.HouseName(away.GuestOf)}. Until they are home you hear only what everybody knows." : "Your House has no Politico, so you hear only what everybody knows.",
    };

    // ------------------------------------------------------------ in a tooltip

    const char Sign = '~';
    /// <summary>The same words as a line for a tooltip, which RichTip sets apart from the others.</summary>
    public static string Tip(PlayerView v, Word? said) => said == null ? "" : $"\n{Sign}{(int)said.Weight}{Called(v)}{Sign}{said.Text.Replace('\n', ' ')}";
    /// <summary>That line on its silver ground, or null when the line is an ordinary one.</summary>
    public static Control? Tipped(string line)
    {
        if (line[0] != Sign) return null; var part = line[2..].Split(Sign, 2); var tone = Tone((Weight)(line[1] - '0')); var row = Kit.Row(9); row.Add(new ColorRect { Color = tone }).Min(2); var col = row.Add(Kit.Col(0)); col.Add(Kit.Label(part[0], 14, tone == Ui.Mute ? Ui.Dim : tone, Ui.Semi)); col.Add(Words(part[1], Ui.Text)).CustomMinimumSize = new(319, 0); return row;
    }
    /// <summary>Puts the sign before the price of an order when its tooltip holds a warning.</summary>
    public static void Warn(HBoxContainer bill, string tip) { if (tip.IndexOf("\n" + Sign) is >= 0 and var i && (Weight)(tip[i + 2] - '0') is > Weight.Note and var w) bill.MoveChild(bill.Add(Mark(w, 18)), 0); }
}

/// <summary>The one way by which windows and dialogs ask for counsel. During the lessons of the steward nobody else speaks, and nobody after the end.</summary>
public static partial class Advice
{
    static Council Hold(GameScreen g) => Counsel.Hold(g.V, g.Memory, g.Orders);
    public static bool Speaks(GameScreen g) => g.Match.Lesson == null && !g.V.Over && g.V.Me.Alive;
    /// <summary>How many warnings are still open, with the planned orders in mind.</summary>
    public static int Warnings(this GameScreen g) => Hold(g).Alerts.Count(a => a.Weight > Weight.Note && !a.Handled);
    /// <summary>A word before an order that could be given now.</summary>
    public static Word? Before(this GameScreen g, Order o) => Ask(g, o.Kind.ToString(), () => Counsel.Before(g.V, g.Memory, o, g.Orders));
    /// <summary>What to answer in a decision. Below 0 there is a word, but none for an answer.</summary>
    public static (int Option, Word Said)? On(this GameScreen g, Decision d)
    {
        int option = -1; Pretend(ref option); return Ask(g, "Answer", () => { if (Counsel.On(g.V, d) is not { } view) return null; option = view.Option; return new(Weight.Note, "", view.Text); }) is { } said ? (option, said) : null;
    }
    /// <summary>One line on a rival House.</summary>
    public static Word? Rival(this GameScreen g, int seat) => Ask(g, "Rival", () => Hold(g).Rivals.Where(r => r.Seat == seat && r.Text != "").Select(r => new Word(r.Weight, "", r.Text)).FirstOrDefault());
    /// <summary>The word on the claim before it is made, and what threatens it most while it stands.</summary>
    public static Word? Claim(this GameScreen g) => !g.V.Me.Claiming ? g.Before(new(OrderKind.PressClaim)) : Ask(g, "PressClaim", () => Hold(g).Alerts.FirstOrDefault(a => !a.Handled && a.Matter is Matter.SeatWeak or Matter.LandWeak or Matter.LandLost or Matter.Fleet or Matter.WarOnUs or Matter.Guard or Matter.Uprising) is { } a ? new(a.Weight, a.Title, a.Text) : null);
    /// <summary>The reform that would help most now, and why.</summary>
    public static (string Key, Word Said)? Law(this GameScreen g)
    {
        string key = Lore.Reforms.FirstOrDefault(r => !g.V.Me.Has(r.Key))?.Key ?? ""; return Ask(g, "Reform", () =>
        {
            if (Hold(g).Proposals.FirstOrDefault(p => p.Orders.Any(o => o.Kind == OrderKind.Reform)) is not { } p) return null;
            key = p.Orders.First(o => o.Kind == OrderKind.Reform).Key; return new(Weight.Note, p.Text, p.Why);
        }) is { } said ? (key, said) : null;
    }
    static Word? Ask(GameScreen g, string about, Func<Word?> real) { if (!Speaks(g)) return null; Word? said = null; Pretend(g, about, ref said); return said ?? real(); }
    static partial void Pretend(GameScreen g, string about, ref Word? said);
    static partial void Pretend(ref int option);

#if DEBUG
    /// <summary>Made-up counsel, to see how the windows look with it: "short", "long" with the longest lines that there may ever be, "critical", or "" for the real one. Option is the answer that it names in a decision.</summary>
    public static string Made4Test = ""; public static int Option4Test;
    static partial void Pretend(ref int option) => option = Option4Test;
    static partial void Pretend(GameScreen g, string about, ref Word? said)
    {
        if (Made4Test == "") return; bool brief = Made4Test == "short"; var foe = g.V.Rivals.Where(r => r.Alive).MaxBy(r => Lore.Of(r.Id).Name.Length); string house = foe == null ? "House Telemanus" : g.HouseName(foe.Seat), sir = Counsel.Speaker(g.V) == null ? "dominus" : "my liege";
        string text = about switch
        {
            "Answer" => brief ? "Accept. We have 214 credits, and this chair is safe for a while." : $"Accept. We are fighting {house} and two others at once, {sir}, and this ends one of those wars until turn 41. Refusing costs us 12 standing for certain, and that seat costs 35.",
            "Rival" => brief ? $"{house} has 8 provinces and likes to strike first." : $"{house} is bound to us until turn 41, with 12 provinces behind them. They break their word when a truce stops being useful, so keep the border at the Flaminius Docks full, {sir}.",
            "DeclareWar" => brief ? "We have a just cause, and they have 9 legions on our border." : $"{house} has 23 legions beside the Flaminius Docks, and we have 4 there. If this war begins now, {sir}, that province falls with a chance of 87% before our legions can come home.",
            "PressClaim" => brief ? "The Citadel would hold, and we have two provinces to spare." : $"A claim is possible, {sir}, but the Flaminius Docks could fall to {house} with a chance of 87%. We hold 12 provinces and need 12, so losing that one would end the claim at once.",
            "Reform" => brief ? "Your Reds stand at 34, and this law gives them hope." : $"Your Reds stand at 34 and the Rising in the Southern Ice at 71%. This law calms both of them, {sir}, and your Golds, who will hate it, can bear it: they stand at 78 this turn.",
            "Suborn" => brief ? "They would catch us, and the shame costs more than this buys." : $"Their Politico would find this out with a chance of 90%, {sir}. Then {house} has a just cause against us, and we lose 8 standing for a few points of loyalty that grow back in five turns.",
            "OfferTruce" or "Hostage" or "Duel" => brief ? "Accept a weaker word before you ask for a stronger one." : $"{house} would probably accept, {sir}, because we fight three Houses and they fight only us. The truce would hold until turn 41, and the legions at the Flaminius Docks could march at last.",
            _ => "",
        };
        if (text != "") said = new(Made4Test switch { "critical" => Weight.Critical, "long" => Weight.Warning, _ => Weight.Note }, "", text);
    }
#endif
}
