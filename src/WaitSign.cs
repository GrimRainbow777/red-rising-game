using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>A small bar while the other Houses still decide. It comes only when that takes longer than a moment, so that it never flickers. The shield of a House lights up as soon as its orders are in.</summary>
public partial class WaitSign : PanelContainer
{
    const float Patience = .3f; readonly IMatch match = null!; readonly List<(int Seat, Control Shield)> shields = [];
    public WaitSign() { }
    public WaitSign(GameScreen g)
    {
        match = g.Match; AddThemeStyleboxOverride("panel", GameScreen.Bar()); (AnchorLeft, AnchorRight, AnchorTop, AnchorBottom) = (.5f, .5f, 1, 1); OffsetTop = OffsetBottom = GameScreen.BarLine; GrowHorizontal = GrowDirection.Both; GrowVertical = GrowDirection.Begin; Modulate = Colors.Transparent;
        var row = this.Add(Kit.Row(10)); row.Add(Kit.Label("The other Houses are deciding", 17, Ui.Text, Ui.Medium)); row.Add(Kit.Gap(2));
        foreach (var r in g.V.Rivals.Where(r => r.Alive)) { var s = row.Add(Kit.Badge(r.Id, 30)); s.Modulate = new(1, 1, 1, .28f); shields.Add((r.Seat, s)); }
    }
    public override void _Ready() { var t = CreateTween(); t.TweenInterval(Patience); t.TweenProperty(this, "modulate:a", 1f, .25f); }
    public override void _Process(double delta)
    {
        if (shields.Count == 0) return; var open = match.Undecided;
        for (int i = shields.Count - 1; i >= 0; i--) if (!open.Contains(shields[i].Seat)) { CreateTween().TweenProperty(shields[i].Shield, "modulate:a", 1f, .2f); shields.RemoveAt(i); }
    }
}
