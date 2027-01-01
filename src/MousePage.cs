using Godot;

namespace RedRising;

/// <summary>How the map and the cities answer to the hand, for the page of the title screen and for the menu inside a match.</summary>
public static class Handling
{
    public static void Fill(Container into)
    {
        var col = into.Add(Kit.Col(10)); Write(); void Write()
        {
            col.Clear(); void Row<T>(string name, T now, Action<T> set, params (T, string, string)[] choices) { var r = col.Add(Kit.Row(12)); r.Add(Kit.Label(name, 16, Ui.Text)).Grow(); r.Add(Kit.Choice(choices, now, to => { set(to); Write(); })).Min(306); }
            float[] speeds = [.6f, 1, 1.6f];
            Row("Wheel speed", speeds.MinBy(x => Math.Abs(x - Settings.Wheel)), x => Settings.Wheel = x, (speeds[0], "Slow", "A slow wheel\nEach notch leads a short way. Good for a touchpad."), (speeds[1], "Normal", "The usual wheel\nAbout eight notches lead from a whole globe down to its ground."), (speeds[2], "Fast", "A fast wheel\nFive notches lead from a whole globe down to its ground."));
            Row("Wheel direction", Settings.Backwards, x => Settings.Backwards = x, (false, "Normal", "Forward is nearer\nTurn the wheel away from you to come nearer."), (true, "Reversed", "Forward is farther away\nTurn the wheel towards you to come nearer."));
            Row("Turning the view", Settings.Mirrored, x => Settings.Mirrored = x, (false, "Normal", "The view follows your hand\nHold the right button and drag, in the Solar System or in a city. What is near you goes where your hand goes."), (true, "Reversed", "The view turns against your hand\nHold the right button and drag, in the Solar System or in a city. What is near you goes the other way."));
            Row("Rolling on", Settings.Rolls, x => Settings.Rolls = x, (true, "On", "What you throw rolls on\nLet go while your hand is still moving, and the world rolls on for a moment. A click stops it."), (false, "Off", "Everything stops with your hand\nNothing moves any more once you let go."));
            Row("Flights between worlds", Settings.Flights, x => Settings.Flights = x, (Trips.Full, "Full", "The whole way\nThe camera flies from world to world in about a second."), (Trips.Quick, "Quick", "A short way\nYour flights take half as long. A replay keeps its own pace."), (Trips.None, "None", "No flights\nThe next world is there at once."));
            Row("Camera in a replay", Settings.Steady, x => Settings.Steady = x, (false, "Follows the news", "The camera follows\nWhile a turn is played back, it turns the globe to each province in the news, and flies to other worlds. Once you move the map yourself, it leaves it to you until the replay ends."), (true, "Stays", "The camera stays\nWhile a turn is played back, the map does not turn and does not fly to other worlds. The HC still tells you everything that happened, and marks it wherever you can see it."));
        }
    }
}

/// <summary>The page of the title screen for the mouse and the view.</summary>
public partial class MousePage : MenuPage
{
    const int Span = 760;
    public override Rect2 Sky(Vector2 size) { float d = size.Y * 1.5f; return new(Math.Max(size.X * .61f, Left + 860), (size.Y - d) * .40f, d, d); }
    public override void _Ready() => Handling.Fill(Plate(Frame("Mouse and view", Span), 28));
}
