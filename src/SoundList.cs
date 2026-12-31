namespace RedRising;

/// <summary>All sounds in assets/sound. Written by tools/sound/make.py: change the recipes there, not this list.</summary>
public static class SoundList
{
    /// <param name="Group">The folder, and the volume it follows.</param>
    /// <param name="Takes">How many versions there are.</param>
    /// <param name="Loop">Whether it goes on until somebody stops it.</param>
    public sealed record Entry(string Group, int Takes, bool Loop);
    public static readonly Dictionary<string, Entry> All = new()
    {
        ["ui_click"] = new("ui", 3, false),
        ["ui_close"] = new("ui", 1, false),
        ["ui_door"] = new("ui", 1, false),
        ["ui_hover"] = new("ui", 3, false),
        ["ui_open"] = new("ui", 1, false),
        ["ui_order"] = new("ui", 2, false),
        ["ui_page"] = new("ui", 1, false),
        ["ui_refuse"] = new("ui", 1, false),
        ["ui_undo"] = new("ui", 1, false),
    };
}
