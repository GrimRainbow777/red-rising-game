#if DEBUG
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Pictures of the ship models, for whoever works on them: godot --path . res://tools/Ships.tscn -- SCRIPT. One picture per line:
/// look KIND PAINT YAW PITCH LENGTH [X Y] OUT.png (LENGTH in parts of the width of the picture, the middle shifted by X and Y) | line PAINT OUT.png (all classes at their true sizes) | paints KIND YAW PITCH OUT.png (one kind in every paint) | small OUT.png (squadrons as on the map)
/// quality Low|Medium|High
/// war rain|space REGION won|lost OURS FOES FROM TO COUNT OUT (a contact sheet of a scene of war: COUNT moments between two times in one picture, or a single one at full size)
/// </summary>
public partial class ShipSheet : Node3D
{
    readonly Camera3D cam = new() { Current = true }; Fleet fleet = null!; Lens lens; readonly Vector3 sun = new Vector3(-.5f, .62f, .60f).Normalized();
    public override async void _Ready()
    {
        AddChild(cam); AddChild(MapLight.Make()); Settings.Load(GetViewport()); AddChild(fleet = new Fleet()); lens = new Lens { View = GetViewport().GetVisibleRect().Size, Focal = 2600 }; lens.Centre = lens.View / 2; lens.Apply(cam, .1f); fleet.Focal = lens.Focal;
        foreach (var line in System.IO.File.ReadAllLines(OS.GetCmdlineUserArgs()[0]))
        {
            var a = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0) continue; if (a[0] == "quality") { Settings.Level = Enum.Parse<Quality>(a[1]); continue; } if (a[0] == "war") { await Scene(a); continue; } float F(int i) => float.Parse(a[i]); T E<T>(int i) where T : struct => Enum.Parse<T>(a[i], true); fleet.Shine(sun, new Color(.05f, .09f, .16f), Vector3.Down); fleet.Clear(); const float deep = 30; float wide = lens.View.X * deep / lens.Focal;
            (Vector3 Ahead, Vector3 Up) Turn(float yaw, float pitch) { var b = new Basis(Vector3.Right, MapGeo.Rad(pitch)) * new Basis(Vector3.Up, MapGeo.Rad(yaw)); return (-b.Z, b.Y); }
            switch (a[0])
            {
                case "look": { var (ahead, up) = Turn(F(3), F(4)); fleet.Ship(E<ShipKind>(1), new Vector3(a.Length > 7 ? F(6) * wide : 0, a.Length > 7 ? F(7) * wide : 0, -deep), ahead, up, F(5) * wide, E<Paint>(2), .7f); break; }
                case "line":
                {
                    float y = .23f, k = .88f / 80; var (ahead, up) = Turn(-90, 12);
                    foreach (var kind in new[] { ShipKind.Moonbreaker, ShipKind.Dreadnought, ShipKind.Destroyer, ShipKind.Torchship, ShipKind.Corvette }) { float l = Ships.Size(kind) * k; fleet.Ship(kind, new Vector3(-.44f * wide + l * wide / 2, y * wide, -deep), ahead, up, l * wide, E<Paint>(1), .5f); y -= kind == ShipKind.Moonbreaker ? .20f : kind == ShipKind.Dreadnought ? .11f : .055f; } break;
                }
                case "paints": { var (ahead, up) = Turn(F(2), F(3)); int i = 0; foreach (var p in Enum.GetValues<Paint>()) { fleet.Ship(E<ShipKind>(1), new Vector3((i % 4 - 1.5f) * .245f * wide, (1.35f - i / 4) * .145f * wide, -deep), ahead, up, .21f * wide, p, .5f); i++; } break; }
                case "small":
                {
                    int i = 0; foreach (var p in Enum.GetValues<Paint>().Take(9)) { int j = 0; foreach (var (kind, px, at) in new[] { (ShipKind.Dreadnought, 84f, new Vector2(0, 0)), (ShipKind.Destroyer, 58, new(-58, -22)), (ShipKind.Corvette, 30, new(52, -26)), (ShipKind.Corvette, 30, new(-12, -40)) }) { var q = lens.Centre + new Vector2((i % 3 - 1) * 330, (i / 3 - 1) * 200) + at; fleet.Ship(kind, lens.At(q, deep + j++), new Vector3(.93f, .20f, .30f), new(0, .45f, .90f), px * deep / lens.Focal, p, .45f); } i++; } break;
                }
            }
            fleet.Send(); for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var img = GetViewport().GetTexture().GetImage(); img.SavePng(a[^1]); GD.Print(a[^1], " ", Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame), " triangles");
        }
        GetTree().Quit();
    }
    async Task Scene(string[] a)
    {
        fleet.Visible = false; int region = int.Parse(a[2]), n = int.Parse(a[8]); bool rain = a[1] == "rain", won = a[3] == "won"; Paint ours = Enum.Parse<Paint>(a[4], true), foes = Enum.Parse<Paint>(a[5], true); var part = rain ? War.Act.Rain : War.Act.Space; while (!War.Prepare(new(region, part, won, ours, foes, default, default, false, 1))) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var war = new War(); AddChild(war); war.Begin(new(region, part, won, ours, foes, Ui.Of((HouseId)Math.Min((int)ours, 5)), Ui.Of((HouseId)Math.Min((int)foes, 5)), n % 2 == 0, 1)); var layer = new CanvasLayer(); AddChild(layer); var veil = new ColorRect(); layer.AddChild(veil); veil.SetAnchorsPreset(Control.LayoutPreset.FullRect); float from = float.Parse(a[6]), to = float.Parse(a[7]); Image? all = null; int across = Math.Min(n, 4), w = 0, h = 0;
        for (int i = 0; i < n; i++)
        {
            float at = n == 1 ? from : Mathf.Lerp(from, to, i / (n - 1f)); war.Show(at); veil.Color = war.Veil; for (int k = 0; k < 2; k++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var img = GetViewport().GetTexture().GetImage(); img.Convert(Image.Format.Rgb8);
            if (i % 3 == 0) GD.Print($"war {at:0.00}: {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} triangles, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} draw calls"); if (n > 1) img.Resize(640, 360, Image.Interpolation.Lanczos); (w, h) = (img.GetWidth(), img.GetHeight()); all ??= Image.CreateEmpty(w * across, h * ((n + across - 1) / across), false, Image.Format.Rgb8); all.BlitRect(img, new(0, 0, w, h), new(i % across * w, i / across * h));
        }
        all!.SavePng(a[9]); war.End(); war.QueueFree(); layer.QueueFree(); fleet.Visible = true; cam.MakeCurrent();
    }
}
#endif
