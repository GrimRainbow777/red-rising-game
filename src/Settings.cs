using Godot;

namespace RedRising;

/// <summary>What the player has chosen for this computer. It lies in a small file next to the saves.</summary>
public static class Settings
{
    const string Path = "user://settings.cfg"; static Viewport? screen; static bool low;

    /// <summary>For computers without a strong graphics card. The 3D map has fewer pixels, its edges are not smoothed, and it is drawn no more than 60 times a second. Words and panels stay as sharp as ever.</summary>
    public static bool LowGraphics
    {
        get => low;
        set { low = value; Apply(); var file = new ConfigFile(); file.Load(Path); file.SetValue("graphics", "quality", low ? "low" : "high"); if (file.Save(Path) is var e && e != Error.Ok) GD.PushWarning("The settings could not be written: " + e); }
    }
    /// <summary>Reads the file, if there is one, and sets up the window.</summary>
    public static void Load(Viewport window) { screen = window; var file = new ConfigFile(); low = file.Load(Path) == Error.Ok && file.GetValue("graphics", "quality", "high").AsString() == "low"; Apply(); }
    static void Apply()
    {
        if (screen == null) return; screen.Msaa3D = low ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa4X; screen.Scaling3DScale = low ? .6f : 1; Engine.MaxFps = low ? 60 : 0;
    }

    /// <summary>The two choices with their names and tooltips.</summary>
    public static readonly (bool Low, string Name, string Tip)[] Graphics =
    [
        (false, "High", "High graphics\nEvery pixel of the map, with smooth edges."),
        (true, "Low", "Low graphics\nFor computers without a strong graphics card. The planets look a little softer. Words and panels stay sharp."),
    ];
}
