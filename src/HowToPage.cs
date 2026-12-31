using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The whole game in a few sentences, set like a double page of a picture book: beside every chapter hangs a picture of the HC. The help inside a match explains the details.</summary>
public partial class HowToPage : MenuPage
{
    static readonly (string Film, string Title, string Text)[] points =
    [
        ("throne", "The goal", "On Mars alone, become its ArchGovernor by claiming the seat in Agea. In a larger match, claim the Sovereign's seat in the Citadel on Luna. You need enough provinces first, and then you defend your claim until it is done. You also win as the last House left. If the turns run out, the Senate names the strongest House."),
        ("senate_1", "A turn", "All Houses plan at the same time. You have a few commands each turn, and an order usually takes one. Nothing happens until you end the turn. Then every plan is carried out at once, yours and theirs, and the HC shows what came of it."),
        ("market_1", "Six Colors", "Golds lead, Silvers earn, Coppers administer, Blues fly, Grays fight and Reds dig. Each Color works for you out of loyalty or out of fear. When both run low they slow down, then strike, then defy you."),
        ("pirate", "The Rising", "In every province a rebellion grows where you cannot see it. Informants show how strong it is, relief calms it, and a crackdown breaks it. If the Rising holds nearly half of the map, every House loses."),
        ("battle_1", "War", "March on your neighbors, or let the Iron Rain fall from orbit, thousands of soldiers in starShells. You see the chance to win before you commit. A rival House can only be attacked after you declare war, and that costs standing when you have no just cause."),
        ("ceremony", "Your inner circle", "An Imperator leads your troops, a Politico warns you of what others plan, and an Heir takes up the white glove and fights your duels. They want offices and rewards. A rival House can bribe the ones you neglect."),
    ];
    static readonly (string Key, string What)[] keys = [("Enter", "End the turn"), ("C", "Inner circle"), ("R", "Rival Houses"), ("F", "Reforms"), ("Drag", "Move what you take hold of"), ("Right button", "Drag to turn the view"), ("Mouse wheel", "From the Solar System down to a city"), ("WASD", "Move the view"), ("0 to 8", "The Solar System or a world"), ("Q, E", "Next world"), ("M", "Globe or flat map"), ("Home", "Your home province"), ("V", "Visit the city"), ("N", "The HC"), ("P", "Ask your Politico"), ("Esc", "One level up, or the menu"), ("F11", "Full screen")];
    public static readonly string[] Numerals = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X"];
    const int Span = 1392; public override Rect2 Sky(Vector2 size) => Rim(size, Left + Span + 24);

    public override void _Ready()
    {
        var col = Frame("How to play", Span, 24); var grid = col.Add(new GridContainer { Columns = 2 }).Grow(); grid.AddThemeConstantOverride("h_separation", 48); grid.AddThemeConstantOverride("v_separation", 34);
        for (int i = 0; i < points.Length; i++) Chapter(grid, Numerals[i], points[i].Film, points[i].Title, points[i].Text);
        // A high window gives its room to the chapters, all of them alike, so that no hole opens above the keys.
        grid.SizeFlagsVertical = SizeFlags.ExpandFill; var foot = col.Add(Kit.Col(12)); foot.Add(Kit.Heading("Mouse and keys")); var strip = foot.Add(new GridContainer { Columns = 4 }).Grow(); strip.AddThemeConstantOverride("h_separation", 24); strip.AddThemeConstantOverride("v_separation", 6);
        // The keys are read down each column, and the words of a column start on one line.
        int rows = (keys.Length + 3) / 4; int[] caps = [58, 108, 58, 46];
        for (int i = 0; i < rows * 4; i++) { var r = strip.Add(Kit.Row(12)).Grow(); if (i % 4 * rows + i / 4 is var k && k < keys.Length) { r.Add(Kit.Row(0)).Min(caps[i % 4]).Add(Cap(keys[k].Key)); r.Add(Kit.Label(keys[k].What, 15, Ui.Dim)); } }
    }
    static void Chapter(Container into, string numeral, string film, string title, string text)
    {
        var row = into.Add(Kit.Row(20)).Grow(true, true); var frame = row.Add(new PanelContainer().Quiet()).Min(224, 126); frame.SizeFlagsVertical = SizeFlags.ShrinkBegin; frame.AddThemeStyleboxOverride("panel", Kit.Shared("still", () => { var s = Ui.Box(Colors.Black, 1, Ui.Line); return s; }));
        if (Footage.Has("small/" + film)) frame.Add(new Still("small/" + film));
        var body = row.Add(Kit.Col(7)).Grow(); var head = body.Add(Kit.Row(12)); head.Add(Kit.Label(numeral, 18, Ui.Mute, Ui.Title)); head.Add(Kit.Label(title, 18, Ui.Text, Ui.Head)); var l = body.Add(Kit.Label(text, 15, new("dcdddf"), Ui.Serif, true)); l.AddThemeConstantOverride("line_spacing", 7);
    }
    /// <summary>A key of the keyboard.</summary>
    public static Control Cap(string key, int size = 15)
    {
        var p = new PanelContainer().Mid().Quiet(); p.AddThemeStyleboxOverride("panel", Kit.Shared("key", () => { var s = Ui.Box(new Color(0, 0, 0, .35f), 0, Ui.Line); s.ContentMarginLeft = s.ContentMarginRight = 9; s.ContentMarginTop = 2; s.ContentMarginBottom = 3; s.BorderWidthBottom = 3; return s; })); p.Add(Kit.Label(key, size, Ui.Text, Ui.CondSemi).Centred()).Quiet().Min(12); return p;
    }
}
