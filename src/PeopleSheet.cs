#if DEBUG
using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Pictures of the people for those who work on them, run with tools/city/People.tscn. Not part of the game.
///   godot --path . res://tools/city/People.tscn -- OUT.png DISTANCE TURN near|mid|far|auto STANCE|own|walk NAME|all.. [hour=H] [zone=Low] [up=M] [region=N]    side by side, seen from so many meters
/// Several pictures in one run are divided by the word "and".
/// </summary>
public partial class PeopleSheet : Node3D
{
    public override async void _Ready()
    {
        CityParts.Load(); var a = OS.GetCmdlineUserArgs(); int from = 0; while (from < a.Length) { int to = Array.IndexOf(a, "and", from); if (to < 0) to = a.Length; await Picture(a[from..to]); from = to + 1; } GetTree().Quit();
    }
    async Task Picture(string[] a)
    {
        string? Of(string key) => a.FirstOrDefault(x => x.StartsWith(key + "="))?.Split('=')[1]; float N(string key, float or) => Of(key) is { } v ? float.Parse(v) : or; var names = a[5..].Where(x => !x.Contains('=')).ToList();
        if (names.Contains("all")) { var root = ResourceLoader.Load<PackedScene>("res://assets/city/people.glb").Instantiate(); names = [.. root.FindChildren("*", "MeshInstance3D", true, false).Select(m => m.Name.ToString()).Where(n => !n.EndsWith("_far") && !n.EndsWith("_mid") && n is not ("load_crate" or "bench_seat" or "console"))]; root.Free(); }
        var look = CityLook.Of((int)N("region", 0)); var room = this.Add(new Node3D()); var sky = room.Add(new CitySky(look, 0, false)); sky.Hour = N("hour", 10); float dist = float.Parse(a[1]), turn = Mathf.DegToRad(float.Parse(a[2])), gap = N("gap", 1.05f), up = N("up", 1.05f);
        room.Add(new MeshInstance3D { Mesh = new PlaneMesh { Size = new(400, 400), Material = new StandardMaterial3D { AlbedoColor = new("8c8578"), Roughness = .95f } } }); int rows = (int)N("rows", 1), per = (names.Count + rows - 1) / rows; var life = room.Add(new CityLife()); int path = -1; bool walks = a[4] == "walk" || Of("path") != null; var spin = Basis.FromEuler(new(0, turn, 0));
        for (int i = 0; i < names.Count; i++)
        {
            string name = names[i]; var zone = Of("zone") is { } z ? Enum.Parse<Zone>(z) : Zone.High; string color = char.ToUpper(name[0]) + name.Split('_')[0][1..]; color = color switch { "Giant" => "Obsidian", "Trooper" or "Mine" or "Palace" => "Gray", "Miner" => "Red", "Docker" => "Orange", _ => color }; var paint = Wardrobe.Of(color, zone, i * 13 + (int)N("seed", 1)).Paint;
            var at = new Vector3((i % per - (per - 1) / 2f) * gap, 0, -(i / per) * N("deep", 1.6f)); var stance = a[4] is "own" or "walk" ? Stance.Stands : Enum.Parse<Stance>(a[4]);
            if (walks) { path = life.Path([at + new Vector3(0, 0, -20), at + new Vector3(0, 0, 20), at + new Vector3(900, 0, 20), at + new Vector3(900, 0, -20)]); life.Move(name, path, [new Mover(17f / life.Length(path), 1.3f, paint, 0, stance == Stance.Flies ? 2 : 0, 1, false, stance)], CityLife.Part.Always, 900); }
            else life.Stand(name, [(at, -turn * 0, paint, stance)], CityLife.Part.Always);
        }
        life.Raise(look); life.Form4Test = a[3] switch { "near" => 0, "mid" => 1, "far" => 2, _ => -1 }; var eye = room.Add(new Camera3D { Fov = N("fov", 40), Near = .1f, Far = 5000 }); eye.Position = spin * new Vector3(0, up + dist * N("down", .08f), dist); eye.LookAt(new(0, up, 0)); eye.Current = true;
        float clock = N("clock", 2); for (int i = 0; i < 5; i++) { sky.Show(clock); life.Look(eye, true, sky.Night, eye.Position.Y, clock); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(a[0]); GD.Print($"{a[0]}: {life.Shown} people, {life.Triangles} triangles"); room.QueueFree(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
}
#endif
