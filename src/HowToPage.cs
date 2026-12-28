using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>The whole game in a few sentences. The help inside a match explains the details.</summary>
public partial class HowToPage : MenuPage
{
    static readonly (string Icon, string Title, string Text)[] points =
    [
        ("claim", "The goal", $"Take the throne: {Lore.Regions[Lore.Agea].Name} when you play on Mars, {Lore.Regions[Lore.Citadel].Name} on Luna otherwise. Hold it together with enough provinces, press your claim, and defend it until the claim is done. If nobody manages that before the last turn, the Summit chooses the strongest House."),
        ("endturn", "A turn", "All Houses plan at the same time. You have a few commands each turn, and an order usually takes one. Nothing happens until you end the turn. Then every plan is carried out at once, yours and theirs."),
        ("loyalty", "Six Colors", "Golds lead, Silvers earn, Coppers administer, Blues fly, Grays fight and Reds dig. Each Color works for you out of loyalty or out of fear. When both run low they slow down, then strike, then refuse."),
        ("rising", "The Rising", "In every province a rebellion grows where you cannot see it. Informants show how strong it is, relief calms it, and a crackdown strikes at it. If the Rising holds nearly half of the map, every House has lost."),
        ("war", "War", "March on your neighbors, or send the Iron Rain from orbit. A forecast shows your chances before you commit. Attacking a House without a declaration of war costs standing."),
        ("circle", "Your inner circle", "A Praetor leads your troops, a Spymaster guards your secrets, and an heir fights your duels. They want offices and rewards. A rival House can buy the ones you neglect."),
    ];
    static readonly (string Key, string What)[] keys = [("Enter", "End the turn"), ("1 to 7", "Fly to a world"), ("S", "Solar System"), ("M", "Flat map or globe"), ("C", "Inner circle"), ("R", "Rival Houses"), ("F", "Reforms"), ("N", "News"), ("Esc", "Close, or open the menu"), ("F11", "Full screen")];

    public override void _Ready()
    {
        var col = Frame("How to play"); var grid = col.Add(new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }).Min(Wide); grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 12);
        foreach (var (icon, title, text) in points)
        {
            var card = grid.Add(Kit.Card(out var body, 18, bg: Ui.Glass, gap: 8)).Min((Wide - 12) / 2); card.SizeFlagsVertical = SizeFlags.Fill;
            var head = body.Add(Kit.Row(10)); head.Add(Kit.Icon(icon, 24, Ui.Accent)); head.Add(Kit.Label(title, 20, Ui.Text, Ui.Semi)); body.Add(Kit.Label(text, 16, new("cdd6e4"), wrap: true));
        }
        var strip = col.Add(Kit.Flow(10)).Min(Wide); strip.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; strip.AddThemeConstantOverride("h_separation", 22);
        foreach (var (key, what) in keys)
        {
            var r = strip.Add(Kit.Row(8)); var cap = r.Add(new PanelContainer()); var box = Ui.Box(Ui.Raised, 0, Ui.Line, 1, 4); box.ContentMarginLeft = box.ContentMarginRight = 8; box.ContentMarginTop = box.ContentMarginBottom = 2; cap.AddThemeStyleboxOverride("panel", box);
            cap.Add(Kit.Label(key, 14, Ui.Text, Ui.CondSemi)); r.Add(Kit.Label(what, 15, Ui.Dim));
        }
    }
}
