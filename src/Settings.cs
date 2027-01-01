using Godot;

namespace RedRising;

public enum Quality { Low, Medium, High }
/// <summary>When the ceremony before an Iron Rain is shown.</summary>
public enum Ceremony { Always, First, Never }
/// <summary>When the replay of a turn stops for a film. New: only for the first scene of its kind in a match, and for the few that nobody should miss.</summary>
public enum Films { Always, New, Never }
/// <summary>When the player's Politico says something without being asked.</summary>
public enum Speaking { Always, Urgent, Asked }
/// <summary>How the camera gets from one world to another: on its whole way, on a quick one, or at once.</summary>
public enum Trips { Full, Quick, None }

/// <summary>What the player has chosen for this computer. It lies in a small file next to the saves.</summary>
public static class Settings
{
    const string Path = "user://settings.cfg"; static Viewport? screen; static Quality level = Quality.High;

    /// <summary>
    /// How much work the graphics card gets. High: every close-up layer, smooth edges and a soft glow. Medium: fewer layers and slightly fewer pixels.
    /// Low is for computers without a strong graphics card: the 3D map has far fewer pixels and none of the expensive parts. Words and panels stay as sharp as ever.
    /// </summary>
    public static Quality Level
    {
        get => level;
        set { level = value; Apply(); Keep("graphics", "quality", level); }
    }
    static void Keep(string section, string key, object value) { var file = new ConfigFile(); file.Load(Path); file.SetValue(section, key, value.ToString()!.ToLowerInvariant()); if (file.Save(Path) is var e && e != Error.Ok) GD.PushWarning($"The settings could not be saved: {e}."); }
    /// <summary>Whether the game fills the whole screen. It starts the next time as it was left.</summary>
    public static bool Full
    {
        get => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
        set { if (value != Full) { if (value) before = DisplayServer.WindowGetMode(); DisplayServer.WindowSetMode(value ? DisplayServer.WindowMode.Fullscreen : before); } Keep("window", "full", value); }
    }
    /// <summary>What the window was before it filled the screen, so that it comes back as the player left it.</summary>
    static DisplayServer.WindowMode before = DisplayServer.WindowMode.Maximized;
    static Ceremony rite = Ceremony.First;
    public static Ceremony Rite { get => rite; set { rite = value; Keep("films", "ceremony", value); } }
    static Speaking politico = Speaking.Always;
    /// <summary>When the player's Politico speaks up. What can be asked for at any time does not depend on it.</summary>
    public static Speaking Politico { get => politico; set { politico = value; Keep("match", "politico", value); } }
    static Films films = Films.New; static bool flat, steady;
    /// <summary>When the replay of a turn shows a film. Everything else is told on the map.</summary>
    public static Films Show { get => films; set { films = value; Keep("films", "show", value); } }
    /// <summary>The scenes that have already been films in this match, so that they do not begin anew whenever it is loaded. Only the last match is remembered.</summary>
    public static HashSet<string> Filmed(string match) { var file = new ConfigFile(); return file.Load(Path) == Error.Ok && file.GetValue("films", "seen", "").AsString().Split('|') is [var of, .. var scenes] && of == match ? [.. scenes] : []; }
    public static void Filmed(string match, IEnumerable<string> scenes) => Keep("films", "seen", string.Join('|', [match, .. scenes]));
    /// <summary>Whether a match opens with the flat map, on which all provinces of a world are in sight at once. It is kept as the player left it.</summary>
    public static bool Flat { get => flat; set { if (value == flat) return; flat = value; Keep("map", "flat", value); } }
    /// <summary>Whether the map stays where the player has turned it while a turn is played back. Otherwise the camera goes to each province in the news.</summary>
    public static bool Steady { get => steady; set { steady = value; Keep("map", "steady", value); } }
    static float notch = 1; static bool backwards, mirrored, rolls = true; static Trips trips = Trips.Full;
    /// <summary>How far one notch of the wheel leads: 1 is normal.</summary>
    public static float Wheel { get => notch; set { notch = Math.Clamp(value, .4f, 2.5f); Keep("mouse", "wheel", (int)MathF.Round(notch * 100)); } }
    /// <summary>Whether the wheel works the other way round.</summary>
    public static bool Backwards { get => backwards; set { backwards = value; Keep("mouse", "backwards", value); } }
    /// <summary>Whether the view turns the other way round when the right button is held.</summary>
    public static bool Mirrored { get => mirrored; set { mirrored = value; Keep("mouse", "mirrored", value); } }
    /// <summary>Whether a globe or a map rolls on when it is let go in motion.</summary>
    public static bool Rolls { get => rolls; set { rolls = value; Keep("mouse", "rolls", value); } }
    /// <summary>How the camera flies from world to world.</summary>
    public static Trips Flights { get => trips; set { trips = value; Keep("mouse", "flights", value); } }
    static void Mouse(ConfigFile file)
    {
        notch = int.TryParse(file.GetValue("mouse", "wheel", "").AsString(), out int w) ? Math.Clamp(w / 100f, .4f, 2.5f) : 1; backwards = file.GetValue("mouse", "backwards", "").AsString() == "true"; mirrored = file.GetValue("mouse", "mirrored", "").AsString() == "true"; rolls = file.GetValue("mouse", "rolls", "").AsString() != "false"; if (!Enum.TryParse(file.GetValue("mouse", "flights", "full").AsString(), true, out trips)) trips = Trips.Full;
    }
    /// <summary>How loud something is, from 0 to 1: everything (Sfx.Master), the music, the effects, or the ambience.</summary>
    public static float Volume(string bus) => volumes.GetValueOrDefault(bus, 1); static readonly Dictionary<string, float> volumes = new() { [Sfx.Master] = .8f, [Sfx.Songs] = .75f, [Sfx.Effects] = .85f, [Sfx.World] = .8f };
    public static void Volume(string bus, float to, bool keep = true) { volumes[bus] = Math.Clamp(to, 0, 1); Loud(bus); if (keep) Keep("sound", bus.ToLowerInvariant(), (int)MathF.Round(volumes[bus] * 100)); }
    /// <summary>The ear hears twice as loud where a machine measures ten times as much, so the middle of the slider lies at about a quarter. The volume of the music belongs to Music, which lowers it now and then.</summary>
    static void Loud(string bus) { if (AudioServer.GetBusIndex(bus == Sfx.Songs ? Sfx.Themes : bus) is >= 0 and var i) { AudioServer.SetBusVolumeDb(i, Mathf.LinearToDb(Math.Max(1e-5f, volumes[bus] * volumes[bus]))); AudioServer.SetBusMute(i, volumes[bus] <= 0); } }
    public static bool LowGraphics { get => level == Quality.Low; set => Level = value ? Quality.Low : Quality.High; }
    /// <summary>Raised after the level has changed, for everything that has expensive parts of its own.</summary>
    public static event Action? Changed;

    /// <summary>Reads the file, if there is one, and sets up the window.</summary>
    public static void Load(Viewport window) { screen = window; var file = new ConfigFile(); if (file.Load(Path) != Error.Ok || !Enum.TryParse(file.GetValue("graphics", "quality", "high").AsString(), true, out level)) level = Quality.High; if (!Enum.TryParse(file.GetValue("films", "ceremony", "first").AsString(), true, out rite)) rite = Ceremony.First; if (!Enum.TryParse(file.GetValue("films", "show", "new").AsString(), true, out films)) films = Films.New; if (!Enum.TryParse(file.GetValue("match", "politico", "always").AsString(), true, out politico)) politico = Speaking.Always; flat = file.GetValue("map", "flat", "").AsString() == "true"; steady = file.GetValue("map", "steady", "").AsString() == "true"; Mouse(file); foreach (var bus in volumes.Keys.ToList()) { if (int.TryParse(file.GetValue("sound", bus.ToLowerInvariant(), "").AsString(), out int v)) volumes[bus] = Math.Clamp(v / 100f, 0, 1); Loud(bus); } if (file.GetValue("window", "full", "").AsString() == "true") DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen); Apply(); }
    /// <summary>The test driver counts its waits in frames, so there a second always has 60 of them. 0 in the game: as many as the screen shows.</summary>
    public static int Frames4Test;
    static void Apply()
    {
        if (screen == null) return; bool low = level == Quality.Low;
        screen.Msaa3D = level switch { Quality.High => Viewport.Msaa.Msaa4X, Quality.Medium => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Disabled };
        screen.Scaling3DScale = level switch { Quality.High => 1, Quality.Medium => .85f, _ => .6f }; screen.UseDebanding = !low; screen.MeshLodThreshold = level switch { Quality.High => 1, Quality.Medium => 1.5f, _ => 3 }; Engine.MaxFps = low ? 60 : Frames4Test;
        RenderingServer.GlobalShaderParameterSet("map_quality", (float)level); MapLight.Apply(); Fit(); Changed?.Invoke();
    }
    /// <summary>
    /// Gives a view of its own, such as a city or a film, the same number of pixels, smoothness and detail as the map.
    /// Leaves are cut out of a picture, and there Msaa does nothing. So a filter softens what is still hard afterwards. The simple renderer has none.
    /// </summary>
    public static void Like(Viewport view, Viewport root) { view.Msaa3D = root.Msaa3D; view.Scaling3DScale = root.Scaling3DScale; view.MeshLodThreshold = root.MeshLodThreshold; if (!simple) view.ScreenSpaceAA = level == Quality.Low ? Viewport.ScreenSpaceAAEnum.Disabled : Viewport.ScreenSpaceAAEnum.Smaa; }
    static readonly bool simple = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
    /// <summary>
    /// The interface is drawn for 1600 x 900. In a window of another size a line of one pixel becomes one of 0.7 or 1.2, and would be gone in one place and twice as thick in the next.
    /// Smooth edges for flat things keep all of them alike. Where a pixel stays a pixel, nothing needs them. Low graphics only pay for them in a small window, where a line would be gone.
    /// The renderer for weak computers has none. There a line gets twice its width in a small window.
    /// </summary>
    public static void Fit()
    {
        if (screen == null) return; float k = screen.GetFinalTransform().Scale.X; Pointer.Fit(k); Ui.Airy(k < .99f); Letters((int)(k * 64)); bool even = Math.Abs(k - MathF.Round(k)) <= .01f; if (simple) { Ui.Widen(k); return; }
        var want = even ? Viewport.Msaa.Disabled : level != Quality.Low ? Viewport.Msaa.Msaa4X : k < 1 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; if (screen.Msaa2D != want) screen.Msaa2D = want;
    }
    /// <summary>
    /// The engine keeps the letters of one window size together and throws them away with it. A 27 in a window of 1100 has as many pixels as a 22 in one of 1366, so the new words may take a letter from the old sheet, and a moment later white boxes stand in their place.
    /// Once the size has settled, everything is drawn again from the new sheet.
    /// </summary>
    static void Letters(int now)
    {
        if (now == sheet) return; bool first = sheet == 0; sheet = now; if (first || screen!.GetTree() is not { } tree) return; tree.CreateTimer(.1).Timeout += () => { if (sheet == now) Again(tree.Root); };
        static void Again(Node n) { if (n is CanvasItem c) c.QueueRedraw(); foreach (var x in n.GetChildren(true)) Again(x); }
    }
    static int sheet;

    /// <summary>The choices with their names and tooltips.</summary>
    public static readonly (Quality Level, string Name, string Tip)[] Graphics =
    [
        (Quality.High, "High", "High graphics\nEvery pixel of the map, the finest ground, smooth edges and a soft glow. Made for a good graphics card."),
        (Quality.Medium, "Medium", "Medium graphics\nA little less detail from close by. For a graphics card that is a few years old."),
        (Quality.Low, "Low", "Low graphics\nFor computers without a strong graphics card. The planets look softer and plainer. Words and panels stay sharp."),
    ];
}
