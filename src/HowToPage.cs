using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>The whole game in a few sentences. The help inside a match explains the details.</summary>
public partial class HowToPage : MenuPage
{
    static readonly (string Icon, string Title, string Text)[] points =
    [
        ("claim", "The goal", "On Mars alone, become its ArchGovernor by claiming the seat in Agea. In a larger match, claim the Sovereign's seat in the Citadel on Luna. Either way you need enough provinces first. Then defend your claim until it is done. You also win as the last House left. If the turns run out first, the Senate names the strongest House."),
        ("endturn", "A turn", "All Houses plan at the same time. You have a few commands each turn, and an order usually takes one. Nothing happens until you end the turn. Then every plan is carried out at once, yours and theirs."),
        ("loyalty", "Six Colors", "Golds lead, Silvers earn, Coppers administer, Blues fly, Grays fight and Reds dig. Each Color works for you out of loyalty or out of fear. When both run low they slow down, then strike, then defy you."),
        ("rising", "The Rising", "In every province a rebellion grows where you cannot see it. Informants show how strong it is, relief calms it, and a crackdown breaks it. If the Rising holds nearly half of the map, every House loses."),
        ("war", "War", "March on your neighbors, or let the Iron Rain fall from orbit, thousands of soldiers in starShells. You see the chance to win before you commit. A rival House can only be attacked after you declare war, and that costs standing when you have no just cause."),
        ("circle", "Your inner circle", "An Imperator leads your troops, a Politico runs your informants, and an Heir takes up the white glove and fights your duels. They want offices and rewards. A rival House can bribe the ones you neglect."),
    ];
    static readonly (string Key, string What)[] keys = [("Enter", "End the turn"), ("Mouse wheel", "From the Solar System down to a city"), ("0 to 7", "The Solar System or a world"), ("Q, E", "Next world"), ("WASD", "Turn the view"), ("Home", "Your home province"), ("V", "Visit the city"), ("M", "Globe or flat map"), ("C", "Inner circle"), ("R", "Rival Houses"), ("F", "Reforms"), ("N", "News"), ("Esc", "One level up, or the menu"), ("F11", "Full screen")];

    public override void _Ready()
    {
        var col = Frame("How to play"); var grid = col.Add(new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }).Min(Wide); grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 12);
        foreach (var (icon, title, text) in points)
        {
            var body = Plate(grid, 18); body.GetParent<Control>().Min((Wide - 12) / 2);
            var head = body.Add(Kit.Row(10)); head.Add(Kit.Icon(icon, 24, Ui.Accent)); head.Add(Kit.Label(title, 20, Ui.Text, Ui.Semi)); body.Add(Kit.Label(text, 16, new("cdd6e4"), wrap: true));
        }
        var strip = Plate(col, 18).Add(Kit.Flow(10)).Min(Wide - 36); strip.AddThemeConstantOverride("h_separation", 24); strip.GetParent().GetParent<Control>().SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        foreach (var (key, what) in keys)
        {
            var r = strip.Add(Kit.Row(8)); var cap = r.Add(new PanelContainer()); var box = Ui.Box(Ui.Raised, 0, Ui.Line, 1, 4); box.ContentMarginLeft = box.ContentMarginRight = 8; box.ContentMarginTop = box.ContentMarginBottom = 2; cap.AddThemeStyleboxOverride("panel", box);
            cap.Add(Kit.Label(key, 14, Ui.Text, Ui.CondSemi)); r.Add(Kit.Label(what, 15, Ui.Dim));
        }
    }
}
