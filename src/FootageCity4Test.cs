#if DEBUG
using System.Text;
using System.Text.Json;
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// city dump DIR: writes down everything that one city consists of, so that tools/footage/places.py can build it again in Blender and give it real light.
/// DIR/city.json has the look, the camera, all models with their places and everybody who is out, DIR/city.bin the surfaces that were made for this city alone, and DIR/plan.png the picture of its streets.
/// </summary>
public static partial class Footage4Test
{
    static float[] L(Vector3 v) => [v.X, v.Y, v.Z]; static float[] L(Color c) => [c.R, c.G, c.B, c.A];
    static float[] L(Transform3D t) => [t.Basis.X.X, t.Basis.Y.X, t.Basis.Z.X, t.Origin.X, t.Basis.X.Y, t.Basis.Y.Y, t.Basis.Z.Y, t.Origin.Y, t.Basis.X.Z, t.Basis.Y.Z, t.Basis.Z.Z, t.Origin.Z];
    static void Dump(string dir, CityPlan p, CityScene city, CityCamera cam)
    {
        System.IO.Directory.CreateDirectory(dir); using var bin = new System.IO.BinaryWriter(System.IO.File.Create($"{dir}/city.bin")); var l = city.Sky.Of; int room = city.Field.Room;
        long[] Put<T>(T[] a) where T : unmanaged { var b = System.Runtime.InteropServices.MemoryMarshal.AsBytes<T>(a); long at = bin.BaseStream.Position; bin.Write(b); return [at, a.Length]; }
        Dictionary<string, object> Paint(Material? m)
        {
            var r = new Dictionary<string, object>(); if (m is not ShaderMaterial s) { r["shader"] = m?.GetType().Name ?? "none"; if (m is StandardMaterial3D d) { r["tint"] = L(d.AlbedoColor); r["shine"] = L(d.Emission); } return r; }
            r["shader"] = s.Shader.ResourcePath.GetFile().GetBaseName(); r["name"] = s.ResourceName; foreach (var u in s.Shader.GetShaderUniformList().Select(u => u.AsGodotDictionary()["name"].AsString())) { var v = s.GetShaderParameter(u); object? o = v.VariantType switch { Variant.Type.Float or Variant.Type.Int => v.AsSingle(), Variant.Type.Color => L(v.AsColor()), Variant.Type.Vector3 => L(v.AsVector3()), Variant.Type.PackedVector3Array => v.AsVector3Array().Select(L).ToArray(), Variant.Type.Vector4 => L(new Color(v.AsVector4().X, v.AsVector4().Y, v.AsVector4().Z, v.AsVector4().W)), _ => null }; if (o != null) r[u] = o; } return r;
        }
        var faces = new List<object>(); var lamps = new List<object>(); var rows = new List<(string Name, float[] Row)>();
        void Mesh_(Mesh mesh, Material? over, Transform3D at, string of)
        {
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                var a = mesh.SurfaceGetArrays(i); T[] Get<[MustBeVariant] T>(Mesh.ArrayType k, Func<Variant, T[]> f) => a[(int)k].VariantType == Variant.Type.Nil ? [] : f(a[(int)k]); var v = Get(Mesh.ArrayType.Vertex, x => x.AsVector3Array()); if (v.Length == 0) continue; var ix = Get(Mesh.ArrayType.Index, x => x.AsInt32Array()); if (ix.Length == 0) ix = [.. Enumerable.Range(0, v.Length)];
                faces.Add(new { of, at = L(at), v = Put(v), n = Put(Get(Mesh.ArrayType.Normal, x => x.AsVector3Array())), uv = Put(Get(Mesh.ArrayType.TexUV, x => x.AsVector2Array())), uv2 = Put(Get(Mesh.ArrayType.TexUV2, x => x.AsVector2Array())), c = Put(Get(Mesh.ArrayType.Color, x => x.AsColorArray())), ix = Put(ix), look = Paint(over ?? mesh.SurfaceGetMaterial(i)) });
            }
        }
        // What the models, the living and the air are made of is written down below. Everything else in the scene is a surface of this city alone.
        void Walk(Node n)
        {
            if (n is CityField field) rows.AddRange(field.List4Test(room)); if (n is CityField or CityLife or CitySky or CityWeather or Fleet || n is Node3D { Visible: false }) return;
            if (n is MeshInstance3D m && m.Mesh != null) Mesh_(m.Mesh, m.MaterialOverride, m.GlobalTransform, m.Name);
            if (n is Light3D g) lamps.Add(new { at = L(g.GlobalTransform), tint = L(g.LightColor), power = g.LightEnergy, range = g is OmniLight3D o ? o.OmniRange : g is SpotLight3D s ? s.SpotRange : 0, angle = g is SpotLight3D t ? t.SpotAngle : 0 });
            foreach (var c in n.GetChildren()) Walk(c);
        }
        Walk(city);
        var things = rows.GroupBy(r => r.Name).ToDictionary(r => r.Key, r => r.Select(q => q.Row).ToArray()); var people = city.Life.List4Test((float)Time.GetTicksMsec() / 1000, room);
        // Models that the game makes itself, such as crates and signs, are in no file.
        int own = faces.Count; foreach (var name in things.Keys.Concat(people.Keys).Distinct().Where(CityParts.Has)) if (CityParts.Get(name).Near is { ResourcePath: "" } made) Mesh_(made, null, Transform3D.Identity, "model:" + name);
        var plan = Image.CreateFromData(CityPlan.Pixels, CityPlan.Pixels, false, Image.Format.Rgba8, p.Paint()); plan.SavePng($"{dir}/plan.png");
        var (from, to) = (cam.GlobalPosition, -cam.GlobalBasis.Z); var ground = CityParts.Look("ground"); var props = typeof(CityLook).GetProperties().Where(q => q.PropertyType == typeof(float) || q.PropertyType == typeof(bool) || q.PropertyType.IsEnum || q.PropertyType == typeof(Color)).ToDictionary(q => q.Name, q => q.GetValue(l) switch { Color c => (object)L(c), Enum e => e.ToString(), var o => o! });
        var all = new { name = p.Info.Name, region = p.Region, room, r = p.R, half = p.Half, centre = new[] { p.Centre.X, p.Centre.Y }, ahead = new[] { p.Ahead.X, p.Ahead.Y }, right = new[] { p.Right.X, p.Right.Y }, water = p.Water, hour = city.Sky.Hour, night = city.Sky.Night, look = props, bodies = l.Bodies.Select(b => new { art = b.Art, size = b.Size, az = b.Az, el = b.El, veil = b.Veil, tilt = b.Tilt, at = L(CitySky.Toward(b.Az, b.El)) }), ground = Paint(ground), camera = new { from = L(from), way = L(to), up = L(cam.GlobalBasis.Y), wide = cam.Fov },
            ships = p.Moored.Select(m => new { kind = m.Kind.ToString(), at = L(m.At), yaw = m.Yaw, length = m.Length }), faces, lamps, things, people, smokes = city.Life.Smokes4Test };
        System.IO.File.WriteAllText($"{dir}/city.json", JsonSerializer.Serialize(all, new JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals })); GD.Print($"dumped {p.Info.Name}: {things.Sum(t => t.Value.Length)} models, {own} surfaces, {faces.Count - own} own models");
    }
}
#endif
