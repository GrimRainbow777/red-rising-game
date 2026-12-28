using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// The city of a province, seen from close by. It lies over the map while it is open and draws its own 3D world.
/// GameScreen opens it when the dive of the map has reached the clouds, and the map rises again after Left.
/// </summary>
public partial class CityStage : Control
{
    /// <summary>The player wants to go back up. The city has hidden itself behind clouds by then.</summary>
    public event Action? Left;
    public int Region { get; private set; } = -1;
    /// <summary>The part of this control that no panel covers.</summary>
    public Rect2 Clear { get; set; }
    public void Open(PlayerView v, IReadOnlyList<Order> orders, int region) { Region = region; Visible = true; }
    /// <summary>Shows what the player has ordered or learned since. Called after every change, like the panels.</summary>
    public void Refresh(PlayerView v, IReadOnlyList<Order> orders) { }
    /// <summary>Starts the way back up: clouds close in, then Left is raised.</summary>
    public void Leave() { Left?.Invoke(); }
    /// <summary>Closes at once, for the end of a turn or of the screen.</summary>
    public void Close() { Visible = false; Region = -1; }
}
