using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>Root of the game. Shows either the menu or a match.</summary>
public partial class Main : Control
{
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore; Theme = Kit.MakeTheme(); GetWindow().MinSize = new Vector2I(1100, 680); Sfx.Begin(this); Settings.Load(GetViewport()); GetWindow().SizeChanged += Settings.Fit; GetTree().AutoAcceptQuit = false; TipKeys.Attach(this);
#if DEBUG
        // Developers can drive the game from a script: godot --path . -- script.txt. See Dev.cs.
        if (OS.GetCmdlineUserArgs() is [var file, ..]) { this.Add(new Dev { Main = this, File = file }); return; }
#endif
        ShowMenu();
    }
    /// <summary>Lets go of everything the panels have thrown away. If the engine has to do that itself while it shuts down, it sometimes crashes.</summary>
    public override void _ExitTree() { CityStage.Drop(); Sfx.Drop(); Ui.Collect(true); GC.Collect(); GC.WaitForPendingFinalizers(); }
    /// <summary>Ends the game as soon as no other thread needs it any more. The one that mixes the sounds needs a few frames to let go of them.</summary>
    public static async void Quit() { Behind.Shut(); Sfx.Drop(); var tree = (SceneTree)Godot.Engine.GetMainLoop(); ulong began = Time.GetTicksMsec(); for (int i = 0; i < 8 || Behind.Busy || Time.GetTicksMsec() - began < 200; i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame); tree.Quit(); }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) Quit(); }
    public Control? Screen { get; private set; }
    void Show(Control next) { Music.Clear(); Screen?.QueueFree(); Screen = this.Add(next).Fill(); }
    public void ShowMenu(bool setup = false) => Show(new MenuScreen { Main = this, Setup = setup });
    /// <summary>The way into a match for a player: a veil closes over the menu, and opens again when everything stands.</summary>
    public void Enter(LocalMatch m) { if (GetChildren().OfType<Veil>().Any()) return; this.Add(new Veil(m, () => Start(m))); }
    public void Start(LocalMatch m) => Show(new GameScreen { Main = this, Match = m });
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 }) ToggleFullScreen();
    }
    public static void ToggleFullScreen() => Settings.Full = !Settings.Full;
}
