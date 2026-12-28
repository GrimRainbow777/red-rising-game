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
        var glass = Kit.Glass(0); glass.SetCornerRadiusAll(14); glass.ContentMarginLeft = glass.ContentMarginRight = 6; AddThemeStyleboxOverride("panel", glass); var row = this.Add(Kit.Row(0)).Min(0, 28);
        Step(row, "solar", "Solar System", here == null, () => Game.Visit(null), "The Solar System\nAll worlds of this match and the lanes between them.\nKey: 0"); if (here is not { } w) return;
        Slash(row); Step(row, null, Lore.Of(w).Name, region < 0, () => Game.Visit(w), $"{Lore.Of(w).Name}\nBack to the whole world.\nKey: {(int)w + 1}"); if (region < 0) return;
        bool down = city >= 0 || dive >= 0; Slash(row); Step(row, "city", GameScreen.Place(region), down, () => Game.EnterCity(region), $"Visit\nFly down and see {Lore.InText(region)} from close by.\nKey: V");
    }
    static void Slash(Container row) => row.Add(Kit.Label("/", 15, Ui.Mute, Ui.Cond)).Mid();
    /// <param name="on">The place where the player is now. It is no button.</param>
    static void Step(Container row, string? icon, string name, bool on, Action go, string tip)
    {
        Container into; if (on) into = row.Add(Kit.Pad(8, 0, 8, 0)); else into = row.Add(new Tile(go, tip, 8, 0)).Body;
        var line = into.Add(Kit.Row(6)); if (icon != null) line.Add(Kit.Icon(icon, 16, on ? Ui.Accent : Ui.Dim)).Mid(); line.Add(Kit.Label(name, 15, on ? Ui.Text : Ui.Dim, Ui.CondSemi)).Mid();
    }
}
