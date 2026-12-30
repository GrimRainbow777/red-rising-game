using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>Festus, the old steward of the House and a Copper, who leads a new player through the game.</summary>
public static class Steward
{
    public const string Name = "Festus";
    public static TextureRect Portrait(int width) => RedRising.Portrait.Steward(width);
    /// <summary>His name with the Sigil of his Color, as it stands under his picture.</summary>
    public static Control Plate(int size = 13) { var r = Kit.Row(7); r.Alignment = BoxContainer.AlignmentMode.Center; r.Add(Kit.Icon("copper", size + 2, Ui.Of(Rules.Color.Copper))); r.Add(Kit.Label(Name, size, Ui.Text, Ui.Head)); return r; }
}
