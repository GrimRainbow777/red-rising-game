using Godot;

namespace RedRising;

/// <summary>Oswin, the old steward of the House, who leads a new player through the game.</summary>
public static class Oswin
{
    public const string Name = "Oswin";
    public static TextureRect Portrait(int width) => RedRising.Portrait.Steward(width);
}
