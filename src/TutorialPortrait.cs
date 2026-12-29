using Godot;

namespace RedRising;

/// <summary>Festus, the old steward of the House and a Copper, who leads a new player through the game.</summary>
public static class Steward
{
    public const string Name = "Festus";
    public static TextureRect Portrait(int width) => RedRising.Portrait.Steward(width);
}
