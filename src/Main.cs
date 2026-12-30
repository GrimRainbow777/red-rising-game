using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>Root of the game. Shows either the menu or a match.</summary>
public partial class Main : Control
{
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore; Theme = Kit.MakeTheme(); GetWindow().MinSize = new Vector2I(1100, 680); Settings.Load(GetViewport()); GetWindow().SizeChanged += Settings.Fit; GetTree().AutoAcceptQuit = false;
#if DEBUG
        // Developers can drive the game from a script: godot --path . -- script.txt. See Dev.cs.
        if (OS.GetCmdlineUserArgs() is [var file, ..]) { this.Add(new Dev { Main = this, File = file }); return; }
#endif
        ShowMenu();
    }
    /// <summary>Lets go of everything the panels have thrown away. If the engine has to do that itself while it shuts down, it sometimes crashes.</summary>
    public override void _ExitTree() { CityStage.Drop(); Ui.Collect(true); GC.Collect(); GC.WaitForPendingFinalizers(); }
    /// <summary>Ends the game as soon as no other thread needs it any more.</summary>
    public static async void Quit() { Behind.Shut(); var tree = (SceneTree)Godot.Engine.GetMainLoop(); while (Behind.Busy) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame); tree.Quit(); }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) Quit(); }
    public Control? Screen { get; private set; }
    void Show(Control next) { Screen?.QueueFree(); Screen = this.Add(next).Fill(); }
    public void ShowMenu(bool setup = false) => Show(new MenuScreen { Main = this, Setup = setup });
    /// <summary>The way into a match for a player: a veil closes over the menu, and opens again when everything stands.</summary>
    public void Enter(LocalMatch m) { if (GetChildren().OfType<Veil>().Any()) return; this.Add(new Veil(m, () => Start(m))); }
    public void Start(LocalMatch m) => Show(new GameScreen { Main = this, Match = m });
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 }) ToggleFullScreen();
    }
    public static void ToggleFullScreen() => DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen);
}
