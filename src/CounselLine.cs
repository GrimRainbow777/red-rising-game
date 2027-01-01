using Godot;
using RedRising.Rules;
using Remark = RedRising.Rules.Aside;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What the Politico says, the same in every window and dialog: a small portrait, a thin line in the color of its weight, and one or two sentences in the letters of the book. While the office is empty the steward speaks.</summary>
public partial class CounselLine : RichBox
{
    /// <summary>The portrait with the line beside it, and the air before the words.</summary>
    public const int Face = 34, Side = Face + 2 + 2 * Air; const int Air = 11, Letters = 15; static readonly Color ink = new("dcdcda");
    public CounselLine() { }
    public CounselLine(GameScreen g, Remark said)
    {
        var p = g.Politico; var row = this.Grow().Mid().Add(Kit.Row(Air)).Quiet(); row.Add(p.Face(Face)); row.Add(new ColorRect { Color = Adviser.Tone(said.Weight) }.Quiet()).Min(2);
        row.Add(Words(said.Text, ink)).Mid(); TooltipText = (said.Title == "" ? "" : said.Title + "\n") + $"{p.Name}\n{p.Rank}\n{p.Manner}";
    }
    static Label Words(string text, Color color) { var l = Kit.Label(Adviser.Words(text), Letters, color, Ui.Serif, true).Quiet(); l.AddThemeConstantOverride("line_spacing", 1); return l; }
    /// <summary>So high the words become in this width, for a window that has to share out its room beforehand.</summary>
    public static float High(string text, float room) { var s = Ui.Serif.GetMultilineStringSize(Kit.Tied(Adviser.Words(text)), width: room - Side, fontSize: Letters); return Math.Max(Face * 1.2f, s.Y + s.Y / Ui.Serif.GetHeight(Letters)); }

    /// <summary>The sign on something that the Politico has a view on. It is only a sign, and nothing that could be pressed or chosen.</summary>
    public static Control Mark(Weight w = Weight.Note, int size = 15) => Kit.Icon("politico", size, w == Weight.Note ? Ui.Dim : Adviser.Tone(w)).Quiet().Mid();

    // ------------------------------------------------------------ in a tooltip

    const char Sign = '~';
    /// <summary>The same words as a line for a tooltip, which RichTip sets apart from the others.</summary>
    public static string Tip(string who, Remark said) => $"\n{Sign}{(int)said.Weight}{who}{Sign}{said.Text}";
    /// <summary>That line on its silver ground, or null when the line is an ordinary one.</summary>
    public static Control? Tipped(string line)
    {
        if (line[0] != Sign) return null; var part = line[2..].Split(Sign, 2); var tone = Adviser.Tone((Weight)(line[1] - '0')); var row = Kit.Row(9); row.Add(new ColorRect { Color = tone }).Min(2); var col = row.Add(Kit.Col(0)); col.Add(Kit.Label(part[0], 14, tone == Ui.Mute ? Ui.Dim : tone, Ui.Semi)); col.Add(Words(part[1], Ui.Text)).CustomMinimumSize = new(319, 0); return row;
    }
    /// <summary>Puts the sign before the price of an order when its tooltip holds a warning.</summary>
    public static void Warn(HBoxContainer bill, string tip) { if (tip.IndexOf("\n" + Sign) is >= 0 and var i && (Weight)(tip[i + 2] - '0') is > Weight.Note and var w) bill.MoveChild(bill.Add(Mark(w, 18)), 0); }
}
