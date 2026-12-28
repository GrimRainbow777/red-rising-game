using Godot;
using RedRising.Rules;
namespace RedRising;
/// <summary>SAMPLE that shows the kit in use. To be replaced by the province panel.</summary>
public partial class SidePanel : GamePanel
{
    public override void Refresh()
    {
        this.Clear(); Visible = Game.Selected >= 0; if (!Visible) return; var r = Lore.Regions[Game.Selected];
        var col = this.Add(Kit.Col(10)); var head = col.Add(Kit.Row(12)); head.Add(Kit.Badge(Game.V.Me.Id, 44)); var t = head.Add(Kit.Col(-2)).Grow().Mid(); t.Add(Kit.Label(r.Name, 24, Ui.Text, Ui.Title)); t.Add(Kit.Label(Lore.Of(r.World).Name + "  ·  " + r.Kind, 15, Ui.Dim)); head.Add(Kit.IconButton("close", () => Game.Select(-1), "Close\nEsc"));
        var stats = col.Add(Kit.Row(20)); stats.Add(Kit.Stat("legion", "12", "legions")); stats.Add(Kit.Stat("fort", "2", "forts")); stats.Add(Kit.Stat("credits", "+14", "credits")); stats.Add(Kit.Stat("helium", "+3", "helium-3"));
        col.Add(Kit.Heading("Orders", "command")); foreach (var k in new[] { OrderKind.Informants, OrderKind.Relief, OrderKind.Crackdown }) col.Add(Kit.Action(Game, k.ToString().ToLower(), k.ToString(), "What this does in a few words", new Order(k) { Region = r.Id }, "Longer explanation of what this does, in one or two full sentences."));
        col.Add(Kit.Choice([(1, "Forts", ""), (2, "Mines", ""), (3, "Market", "")], 2, _ => { })); col.Add(new Meter(62, Ui.Good, 8, 35)); var row = col.Add(Kit.Row()); row.Add(Kit.Button("Primary", () => { }, look: Look.Primary, icon: "check")).Grow(); row.Add(Kit.Button("Normal", () => { })).Grow(); row.Add(Kit.Button("Danger", () => { }, look: Look.Danger)).Grow(); col.Add(Kit.Button("Refused", () => { }, "You need 3 more influence"));
        col.Add(Kit.Card(out var b, edge: Ui.Accent)); b.Add(Kit.Label("A card with an edge", 16, Ui.Text, Ui.Semi)); b.Add(Kit.Label("Dim text that wraps over more than one line when there is a lot to say about a thing.", 15, Ui.Dim, wrap: true));
    }
}
