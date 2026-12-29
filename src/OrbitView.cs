using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What is seen from a ship in orbit: the ground of a province far below, the edge of its world, the stars. A card behind everything else in front of a camera. The films use it, in space and through the open door of a hangar.</summary>
public partial class OrbitView : MeshInstance3D
{
    public readonly ShaderMaterial Face = MapArt.Material("war_orbit", -100); readonly float away;
    /// <param name="away">How far from the camera the card hangs. Everything else has to be nearer.</param>
    public OrbitView(float away = 3600) { this.away = away; Mesh = new QuadMesh { Size = new(2, 2) }; MaterialOverride = Face; CastShadow = ShadowCastingSetting.Off; CustomAabb = new(new(-4000, -4000, -4000), new(8000, 8000, 8000)); Position = new(0, 0, -away); }

    public static bool Moon(int region) => Lore.Regions[region].Satellite && !MapStation.Orbital(region);
    public static BodyLook Look(int region) => Moon(region) && MapArt.Moon(region) is { } m ? m : MapArt.Of(Lore.Regions[region].World);
    static string Small(int region) => Moon(region) ? MapArt.Path(Look(region).Art + "_albedo.webp") : MapArt.SmallPath(Look(region).Art);
    public static IEnumerable<string> Pictures(int region)
    {
        yield return Small(region); yield return MapArt.Path("stars.webp"); if (Look(region).Clouds > 0) yield return MapArt.Path(Look(region).Art + "_clouds.webp"); if (Moon(region)) yield return MapArt.SmallPath(MapArt.Of(Lore.Regions[region].World).Art);
    }
    /// <summary>Goes to a province. Its middle lies straight below, north towards -z.</summary>
    public void Over(int region)
    {
        var info = Lore.Regions[region]; var world = Look(region); bool gas = world.Gas > 0, airless = world.Halo < .5f, moon = Moon(region);
        // The large picture of the world is there if the map has shown it.
        var skin = !moon ? MapArt.Have<Texture2D>(MapArt.Path(world.Art + "_albedo.webp")) ?? MapArt.Now<Texture2D>(Small(region)) : MapArt.Now<Texture2D>(Small(region));
        Face.SetShaderParameter("albedo", skin ?? MapArt.Plain(world.Air.Darkened(.4f))); Face.SetShaderParameter(Param.Stars, MapArt.Now<Texture2D>(MapArt.Path("stars.webp")) ?? MapArt.Plain(Colors.Black)); Face.SetShaderParameter("veil", MapArt.Have<Texture2D>(MapArt.Path(world.Art + "_clouds.webp")) ?? MapArt.Plain(new(.4f, .4f, .4f)));
        float lat = info.Satellite ? .35f : MapGeo.Rad(info.Lat), lon = info.Satellite ? region * 1.7f : MapGeo.Rad(info.Lon); var up = Projection.Unit(lat, lon); var east = Projection.Unit(0, lon + MathF.PI / 2); var north = up.Cross(east); Face.SetShaderParameter(Param.Turn, new Basis(east, up, -north));
        Face.SetShaderParameter("air", Tone(gas ? world.Air : world.Air.Lerp(new Color("7fb0ff"), .45f))); Face.SetShaderParameter("dense", airless ? 0f : gas ? .8f : .95f); Face.SetShaderParameter("lamps", gas ? 0f : info.World == World.Luna && !info.Satellite ? 1.4f : .55f); Face.SetShaderParameter(Param.Gas, gas ? 1f : 0f); Face.SetShaderParameter("fine", Settings.LowGraphics ? 0 : 1);
        Face.SetShaderParameter("giant", moon ? MapArt.Now<Texture2D>(MapArt.SmallPath(MapArt.Of(info.World).Art)) ?? MapArt.Plain(Colors.Black) : MapArt.Plain(Colors.Black)); Face.SetShaderParameter("far_body", default(Vector4)); Face.SetShaderParameter("burn", 0f); Face.SetShaderParameter("dome", default(Vector4));
    }
    public static Vector3 Tone(Color c) { c = c.SrgbToLinear(); return new(c.R, c.G, c.B); }
    /// <summary>The camera, whose child this is, looks along b. Span is half the width and height of the picture at distance 1.</summary>
    public void Aim(Basis b, Vector2 span) { Scale = new(span.X * away, span.Y * away, 1); Face.SetShaderParameter("look", b); Face.SetShaderParameter(Param.Span, span); }
    /// <param name="eye">Where the camera is, measured from the middle of the world, whose radius is 1.</param>
    public void Stand(Vector3 eye, Vector3 sun, float covered) { Visible = true; Face.SetShaderParameter(Param.Eye, eye); Face.SetShaderParameter(Param.Sun, sun); Face.SetShaderParameter("covered", covered); }
}
