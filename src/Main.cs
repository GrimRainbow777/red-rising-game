using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>Root of the game. Shows either the menu or a match.</summary>
public partial class Main : Control
{
    public override void _Ready()
    {
        Theme = Ui.MakeTheme();
        this.Add(new ColorRect { Color = Ui.Ink, MouseFilter = MouseFilterEnum.Ignore }).Fill();
        GetWindow().MinSize = new Vector2I(1100, 680);
        ShowMenu();
    }
    Control? screen;
    void Show(Control next) { screen?.QueueFree(); screen = this.Add(next).Fill(); }
    public void ShowMenu() => Show(new MenuScreen { Main = this });
    public void Start(LocalMatch m) => Show(new GameScreen { Main = this, Match = m });
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 })
            DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen);
    }
}
