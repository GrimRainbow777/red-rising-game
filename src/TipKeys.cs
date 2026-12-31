using Godot;
namespace RedRising;

/// <summary>
/// The engine lets Escape close a tooltip and do nothing else, and the mouse nearly always rests on something that has one. The key goes on
/// from here to whatever it was meant for, so that nobody has to press it twice.
/// </summary>
public partial class TipKeys : Node
{
    bool through;
    /// <summary>Has to stand behind the game in the tree, because then the engine asks here first.</summary>
    public static void Attach(Node game) => game.GetTree().Root.CallDeferred(Node.MethodName.AddChild, new TipKeys());

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } k || GetViewport().GuiGetFocusOwner() is LineEdit || Shown() is not { } tip) return;
        // If the tooltip is still there afterwards, somebody else has used the key.
        through = false; var copy = (InputEventKey)k.Duplicate(); Callable.From(() => { if (!through && (!IsInstanceValid(tip) || tip.IsQueuedForDeletion())) Input.ParseInputEvent(copy); }).CallDeferred();
    }
    public override void _UnhandledKeyInput(InputEvent e) { if (e.IsPressed()) through = true; }

    /// <summary>The tooltip hangs from the control that it belongs to, which is the one under the mouse or one that holds it.</summary>
    PopupPanel? Shown()
    {
        for (Node? c = GetViewport().GuiGetHoveredControl(); c != null; c = c.GetParent()) if (c.GetChildren(true).OfType<PopupPanel>().FirstOrDefault(p => p.Visible && p.ThemeTypeVariation == "TooltipPanel") is { } tip) return tip;
        return null;
    }
}
