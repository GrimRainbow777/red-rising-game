using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What the camera falls through on its way to a city: clouds where there is air, dust where there is none, and the hull of a station.</summary>
public partial class CloudCover : ColorRect
{
    static readonly StringName Fill = "amount", Height = "height", Middle = "middle", Lit = "lit", Shade = "shade", Kind = "kind", Fine = "fine", Drift = "drift", Shape = "shape";
    readonly ShaderMaterial skin = MapArt.Material("dive"); int dressed = -1; float drift;
    /// <summary>How much of the map is hidden, from 0 to 1.</summary>
    public float Amount { get; private set; }
    public CloudCover() { Material = skin; MouseFilter = MouseFilterEnum.Ignore; Visible = false; Color = Colors.White; }

    /// <summary>The color of the clouds when nothing else can be seen, for whoever takes over from here.</summary>
    public static (Color Lit, Color Shade, int Kind) Look(int region)
    {
        // The way to Lykos leads down a shaft and into its dust.
        var r = Lore.Regions[region]; if (region == Lore.Lykos) return (new("a2715a"), new("4a2b20"), 1); if (r.Satellite) return MapArt.Moon(region) is { } moon && region != Lore.Phobos ? moon.Halo >= .5f ? (moon.Air.Lerp(Colors.White, .62f), moon.Air.Lerp(new Color("5a6478"), .55f), 0) : (moon.Air.Lerp(Colors.White, .25f), moon.Air.Darkened(.5f), 1) : (new("8c97a8"), new("1a212e"), 2);
        return r.World switch { World.Mars => (new("fbe9da"), new("c99a7c"), 0), World.Venus => (new("fff3da"), new("d8b98c"), 0), World.Mercury => (new("e3cdb2"), new("8f745c"), 1), _ => (new("f6f8fc"), new("9fb0c9"), 0) };
    }
    public void Dress(int region)
    {
        if (dressed == region) return; dressed = region; var (lit, shade, kind) = Look(region); skin.SetShaderParameter(Lit, lit); skin.SetShaderParameter(Shade, shade); skin.SetShaderParameter(Kind, kind);
    }
    /// <param name="high">Logarithm of the height above the city. The clouds grow with it as the camera falls.</param>
    public void Show(float amount, float high, Vector2 middle, float dt = 0)
    {
        Amount = amount; Visible = amount > 0; if (!Visible) return; drift += dt;
        skin.SetShaderParameter(Fill, amount); skin.SetShaderParameter(Height, high); skin.SetShaderParameter(Middle, middle / Size); skin.SetShaderParameter(Shape, Size.X / Math.Max(Size.Y, 1)); skin.SetShaderParameter(Fine, Settings.LowGraphics ? 0 : 1); skin.SetShaderParameter(Drift, drift);
    }
}
