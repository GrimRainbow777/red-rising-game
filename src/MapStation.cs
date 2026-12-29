using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// A model that stands in the sky beside a planet: one of the four orbital places, or the settlements that cover a moon. One unit is the radius of the moon in the middle, or of the station when there is none.
/// tools/make_stations.py makes the models. Parts that turn on their own are separate meshes in them.
/// </summary>
public partial class MapStation : Node3D
{
    static string? File(int region) => region switch { Lore.Phobos => "phobos", Lore.Flaminius => "flaminius", Lore.VenusYards => "venus", Lore.Hildas => "hilda", Lore.Ceres => "ceres", MapStage.Dockyards => "dockyards", MapStage.GanymedeMoon => "ganymede", Lore.Io => "io", Lore.Europa => "europa", Lore.Callisto => "callisto", Lore.Titan => "titan", Lore.Iapetus => "iapetus", Lore.Enceladus => "enceladus", _ => null };
    static string Path(string file) => $"res://assets/stations/{file}.glb";
    /// <summary>Starts to load the models of these provinces in the background.</summary>
    public static void Preload(IEnumerable<int> regions) { foreach (int r in regions) if (File(r) is { } f) MapArt.Get<PackedScene>(Path(f)); }
    public static MapStation? Of(int region) => File(region) is { } f && MapArt.Now<PackedScene>(Path(f)) is { } scene ? new MapStation(scene, region) : null;
    /// <summary>The model of a landmark, or null while it is still loading.</summary>
    public static MapStation? Named(string file) => MapArt.Get<PackedScene>(Path(file)) is { } scene ? new MapStation(scene, Lore.Phobos) : null;
    /// <summary>True for a place that is a structure of its own, and not towns on the ground of a moon.</summary>
    public static bool Orbital(int region) => region is Lore.Phobos or Lore.Flaminius or Lore.VenusYards or Lore.Hildas or Lore.Ceres or MapStage.Dockyards;

    readonly ShaderMaterial skin = MapArt.Material("hull"); readonly List<(Node3D Part, float Speed)> turning = []; double time;
    MapStation(PackedScene scene, int region)
    {
        var model = scene.Instantiate<Node3D>(); AddChild(model); skin.SetShaderParameter(Param.Grain, Orbital(region) ? 40f : 60f); skin.SetShaderParameter("house", new Vector3(.79f, .81f, .85f));
        foreach (var part in model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            part.MaterialOverride = skin; part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; float speed = part.Name.ToString() switch { "ring" => -.055f, "halls" => .22f, "docks" => -.06f, "wheel" => .25f, _ => 0 }; if (speed != 0) turning.Add((part, speed));
        }
    }
    /// <summary>Places the model at a point seen by the camera. Slant cancels the stretch that perspective gives to everything away from the middle.</summary>
    public void Stand(Vector3 centre, Basis turned, float scale, Vector3 sun, float hover, float dt, float light = 1)
    {
        var slant = MapBody.Unstretched(centre); Basis = slant * turned * Basis.FromScale(Vector3.One * scale); Position = centre; time += dt; foreach (var (part, speed) in turning) part.Rotation = new(0, (float)(time * speed % MathF.Tau), 0);
        skin.SetShaderParameter(Param.Sun, sun); skin.SetShaderParameter("upright", slant.Inverse()); skin.SetShaderParameter(Param.Hover, hover); skin.SetShaderParameter(Param.Light, light);
    }
    /// <summary>Places the model on a globe whose node is its parent, and which is slanted already.</summary>
    public void Perch(Vector3 at, Basis turned, float scale, Vector3 sun, float hover, float dt)
    {
        Basis = turned * Basis.FromScale(Vector3.One * scale); Position = at; time += dt; skin.SetShaderParameter(Param.Sun, sun); skin.SetShaderParameter("upright", Basis.Identity); skin.SetShaderParameter(Param.Hover, hover);
    }
}
