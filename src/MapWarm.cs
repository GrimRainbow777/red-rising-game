using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// A graphics card prepares every shader the first time something is drawn with it, and the picture stands still while it does. So this draws each of them once, smaller than a pixel,
/// behind the title page: ships, engines, see-through planets, battle effects, the clouds of a dive, and everything flat of the panels, the windows and the HC. Later nothing has to wait. It works through one group in each frame and then removes itself.
/// </summary>
public partial class MapWarm : Node3D
{
    static bool done;
    /// <summary>Hangs a new one before the camera, unless that has been done since the game started.</summary>
    public static void Up(Camera3D cam) { if (!done) { done = true; cam.AddChild(new MapWarm()); Ui.Warm(); Behind.Compile(); FilmWarm.Up(cam); } }

    const float Far = 60, Tiny = .0004f; int step; readonly Node flat = new CanvasLayer { Layer = -9 };
    public override void _Ready() { Ships.Preload(); AddChild(flat); }
    public override void _Process(double delta)
    {
        if (step == 0 && !Ships.Ready) return;
        switch (step++)
        {
            case 0: Convoy(1e6f); break;
            case 1: Convoy(0); break;
            case 2: AddChild(Ships.One(ShipKind.Shuttle, Ui.Neutral, Vector3.Up).At(Far, Tiny)); Quad("aura"); break;
            case 3: Ghost("body"); break;
            case 4: Ghost("globe"); break;
            case 5: AddChild(new MeshInstance3D { Mesh = new SphereMesh(), MaterialOverride = new ShaderMaterial { Shader = MapBody.Sheer(MapArt.Material("sun").Shader) } }.At(Far, Tiny)); break;
            case 6: foreach (var s in new[] { "effect", "dive", "road", "arrow" }) Dot(s); break;
            case 7: Dot("vista"); break;
            case 8: Quad("war_orbit"); Quad("war_sky"); break;
            case 9: Quad("war_ground"); Quad("war_dome"); break;
            case 10: foreach (var x in new[] { "portrait", "worldicon", "hud_sun", "hud_globe", "hud_wings", "photograph" }) Dot(x); break;
            case 11: foreach (var x in new[] { "hc_side", "hc_room", "hc_film" }) Dot(x); break;
            case 12: foreach (var x in new[] { "hc_marble", "hc_cutout", "live_glass", "live_tear" }) Dot(x); break;
            case 13: foreach (var x in new[] { "tablet", "pane_shade", "guide_shade" }) Dot(x); break;
            case 60: Ui.Collect(); QueueFree(); break;
        }
    }
    /// <summary>One ship of each kind with its engines. The focal length decides whether they are the full models or the simple ones.</summary>
    void Convoy(float focal)
    {
        var fleet = new Fleet(40) { Focal = focal }; AddChild(fleet); fleet.Clear(); foreach (var k in Enum.GetValues<ShipKind>()) fleet.Ship(k, new(0, 0, -Far), Vector3.Forward, Vector3.Up, Tiny, Paint.Minor, 1); fleet.Send();
    }
    void Ghost(string skin) { var b = new MapBody(MapArt.Of(World.Mars), skin, skin == "globe"); AddChild(b); b.Stand(new(0, 0, -Far), Tiny, GlobalTransform); b.Show(MapGeo.Sun, 0); b.Fade(.5f, true); }
    void Quad(string shader) => AddChild(new MeshInstance3D { Mesh = new QuadMesh(), MaterialOverride = MapArt.Material(shader) }.At(Far, Tiny));
    /// <summary>Shaders of the flat pictures: a single pixel under everything else, almost clear.</summary>
    void Dot(string shader) => flat.AddChild(new ColorRect { Size = new(1, 1), Material = MapArt.Material(shader), Modulate = new(1, 1, 1, .02f), MouseFilter = Control.MouseFilterEnum.Ignore });
}

static class WarmPlace { public static MeshInstance3D At(this MeshInstance3D m, float away, float size) { m.Position = new(0, 0, -away); m.Scale = Vector3.One * size; return m; } }
