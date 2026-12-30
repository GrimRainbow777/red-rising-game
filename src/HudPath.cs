using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Where the player is: the Solar System, a world, and a province or its city. A click leads back up, or down to the city.</summary>
public partial class HudPath : GamePanel
{
    (World? World, int Region, int City, int Diving, int Seat)? shown;

    public override void Refresh()
    {
        var here = Game.Map.Current; int city = Game.City, dive = Game.Map.Diving, region = city >= 0 ? city : dive >= 0 ? dive : here != null && Game.Selected >= 0 && Lore.Regions[Game.Selected].World == here ? Game.Selected : -1;
        if (shown == (here, region, city, dive, Game.Seat)) return; shown = (here, region, city, dive, Game.Seat); this.Clear();
        AddThemeStyleboxOverride("panel", none); var row = this.Add(Kit.Pad(56, 0, 56, 0)).Add(Kit.Row(2)).Min(0, 28);
        Step(row, "solar", "Solar System", here == null, () => Game.Visit(null), "The Solar System\nAll worlds of this match and the lanes between them.\nKey: 0"); if (here is not { } w) return;
        Next(row); Step(row, null, Lore.Of(w).Name, region < 0, () => Game.Visit(w), $"{Lore.Of(w).Name}\nBack to the whole world.\nKey: {(int)w + 1}"); if (region < 0) return;
        bool down = city >= 0 || dive >= 0; Next(row); Step(row, "city", GameScreen.Place(region), down, () => Game.EnterCity(region), $"Visit\nFly down and see {Lore.InText(region)} from close by.\nKey: V");
    }
    static readonly StyleBoxEmpty none = new();
    /// <summary>The words stand free over the map, on the same dark ribbon as the goal at the top.</summary>
    public override void _Draw() => Hud.Band(this, new(default, Size), Ui.Faint, .86f, 70);
    static void Next(Container row) => row.Add(new Wedge()).Mid();
    /// <param name="on">The place where the player is now. It is no button.</param>
    static void Step(Container row, string? icon, string name, bool on, Action go, string tip)
    {
        Container into; if (on) into = row.Add(Kit.Pad(8, 0, 8, 0)); else into = row.Add(new Tile(go, tip, 8, 0)).Body;
        var line = into.Add(Kit.Row(6)); if (icon != null) line.Add(Kit.Icon(icon, 17, on ? Ui.Text : Ui.Dim)).Mid(); line.Add(Kit.Label(name, 13, on ? Ui.Text : new Color("c3c5c9"), Ui.Head)).Mid();
    }
    /// <summary>A small triangle between two places. It points down to the nearer one.</summary>
    partial class Wedge : Control
    {
        public Wedge() { CustomMinimumSize = new(7, 9); MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw() { DrawColoredPolygon([new(0, 0), new(6, 4.5f), new(0, 9)], Ui.Mute); }
    }
}
