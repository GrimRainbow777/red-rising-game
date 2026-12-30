using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>What happened, as the HC tells it, and as it was. The window takes the whole screen: see HcScreen.</summary>
public sealed class NewsWindow : GameWindow
{
    public override string Title => "HC";
    public override string Icon => "news";
    public override bool Full => true;
    /// <summary>The story it opens with. Without one it begins with the heaviest of the last turn.</summary>
    public Story? First; HcScreen? screen;

    // It is built once and then only told that something has changed, or the holoCan would start again after every order.
    public override void Build(Container body)
    {
        if (screen == null) { screen = new HcScreen { Game = Game }; body.Add(screen); } screen.Refresh(First);
    }
}
