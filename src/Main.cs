using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>Root of the game. Shows either the menu or a match.</summary>
public partial class Main : Control
{
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore; Theme = Kit.MakeTheme(); GetWindow().MinSize = new Vector2I(1100, 680);
#if DEBUG
        // Developers can drive the game from a script: godot --path . -- script.txt. See Dev.cs.
        if (OS.GetCmdlineUserArgs() is [var file, ..]) { this.Add(new Dev { Main = this, File = file }); return; }
#endif
        ShowMenu();
    }
    public Control? Screen { get; private set; }
    void Show(Control next) { Screen?.QueueFree(); Screen = this.Add(next).Fill(); }
    public void ShowMenu(bool setup = false) => Show(new MenuScreen { Main = this, Setup = setup });
    public void Start(LocalMatch m) => Show(new GameScreen { Main = this, Match = m });
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 }) ToggleFullScreen();
    }
    public static void ToggleFullScreen() => DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen);
}
