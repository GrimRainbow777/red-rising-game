using Godot;

namespace RedRising;

/// <summary>
/// A picture from the footage of the HC in a window or on a page, over the whole room it is given. It is read in the background and appears softly, so that no window waits for it.
/// While it is on the screen the footage stays in memory, and a window that is built again after a click finds its picture at once.
/// </summary>
public partial class Still : TextureRect
{
    readonly string key = "";
    public Still() { }
    public Still(string key) { this.key = key; ExpandMode = ExpandModeEnum.IgnoreSize; StretchMode = StretchModeEnum.KeepAspectCovered; ClipContents = true; MouseFilter = MouseFilterEnum.Ignore; Texture = Footage.Take(key); }
    public override void _EnterTree() { Footage.Hold(); SetProcess(Texture == null); }
    public override void _ExitTree() => Footage.Release();
    public override void _Process(double delta)
    {
        if (Texture == null) { if (Footage.Take(key) is { } t) { Texture = t; SelfModulate = new(1, 1, 1, 0); } else if (Footage.Settled(key)) SetProcess(false); return; }
        float a = Math.Min(1, SelfModulate.A + (float)delta * 6); SelfModulate = new(1, 1, 1, a); if (a >= 1) SetProcess(false);
    }
}
