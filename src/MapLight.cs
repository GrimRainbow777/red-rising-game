using Godot;

namespace RedRising;

/// <summary>
/// The environment of the map. It is the same for the globe, the Solar System and the menu, so nothing jumps between them.
/// Planets bring their light to the screen in their own shaders (see tone.gdshaderinc), and the environment leaves every color alone. It only adds a soft glow around what is brighter than white:
/// the Sun, the glint of the sea and city lights. Words, panels and markers lie on top of the picture and never glow.
/// </summary>
public static class MapLight
{
    static readonly Godot.Environment air = new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Linear,
        GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive, GlowHdrThreshold = 1.02f, GlowHdrScale = 1.6f, GlowIntensity = .55f, GlowStrength = 1.05f, GlowBloom = 0, GlowHdrLuminanceCap = 6,
    };
    static MapLight() { for (int i = 0; i < 7; i++) air.SetGlowLevel(i, i switch { 1 => .5f, 2 => .8f, 3 => 1, 4 => .7f, 5 => .35f, _ => 0 }); Apply(); }
    public static WorldEnvironment Make() => new() { Environment = air };
    public static void Apply() => air.GlowEnabled = Settings.Level != Quality.Low;
}
