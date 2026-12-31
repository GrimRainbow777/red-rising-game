using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// A stage for films with people in them, such as the blessing before an Iron Rain, a Triumph or a duel. It has a world, a sky and a camera of its own, and everything on it comes from the city kit.
/// One unit is a meter. A scene (Tableau) builds on it once, and then sets every moment from the time alone.
/// </summary>
public partial class Pageant : Control
{
#if DEBUG
    public SubViewport Picture4Test => view;
#endif
    readonly SubViewport view = new() { OwnWorld3D = true, HandleInputLocally = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; readonly Camera3D eye = new() { Near = .08f, Far = 6000, KeepAspect = Camera3D.KeepAspectEnum.Height };
    public CitySky Sky = null!; public CityLife Life = null!; public CityField Field = null!; public Fleet Fleet = null!; public readonly Dictionary<string, List<Thing>> Things = []; readonly List<Actor> actors = []; public readonly bool Low = Settings.LowGraphics; OrbitView? space;
    public Transform3D Cam { get; private set; } = Transform3D.Identity; Transform3D back = Transform3D.Identity; public float T;
    /// <summary>The simple renderer adds up only a few lamps, and shows them darker.</summary>
    public static readonly bool Simple = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
    internal static readonly StringName[] Shared = ["night", "gloom", "sky_high", "sky_low", "land", "sun_at", "beam_at", "moon", "sun_tint", "sun_power", "lamp_tint", "shine", "clock", "wet", "frost", "gale", "flash", "fill", "low_glow", "dusk", "bronze", "airless", "sight", "mist", "mist_top", "owner"];

    public Pageant(CityLook look, int region)
    {
        MouseFilter = MouseFilterEnum.Ignore; AddChild(view); view.AddChild(eye);
        foreach (var name in new[] { "wall", "built", "ground", "water", "leaf", "flag", "pool", "glass", "vault", "figure", "move", "smoke", "glow", "drift", "order", "screen", "mark" }) CityParts.Look(name);
        foreach (var (k, v) in new (string, Variant)[] { ("wet", 0f), ("frost", 0f), ("gale", 1f), ("flash", 0f), ("anger", 0f), ("larger", 1f), ("clearing", 0f) }) CityParts.Tell(k, v);
        view.AddChild(Sky = new CitySky(look, region, Low)); Sky.Nearby(Low ? 120 : 220); view.AddChild(Life = new CityLife { Low = Low }); view.AddChild(Field = new CityField { Low = Low, Shadows = 160 }); view.AddChild(Fleet = new Fleet(Low ? 700 : 2600));
        CityParts.Look("figure").SetShaderParameter("larger", 1f); foreach (var n in new[] { "move", "figure" }) CityParts.Look(n).SetShaderParameter("clearing", 0f); Fit(); Resized += Fit;
    }
    public override void _Ready() { this.Fill(); var picture = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = view.GetTexture(), MouseFilter = MouseFilterEnum.Ignore }; AddChild(picture); picture.Fill(); Fit(); eye.MakeCurrent(); }
    void Fit() { if (!IsInsideTree()) return; var root = GetViewport(); var s = Size * root.GetFinalTransform().Scale; view.Size = new(Math.Max(8, (int)s.X), Math.Max(8, (int)s.Y)); view.Msaa3D = root.Msaa3D; view.Scaling3DScale = root.Scaling3DScale; view.MeshLodThreshold = root.MeshLodThreshold; }

    // ------------------------------------------------------------ building

    /// <summary>Colors and signs of whoever this scene belongs to.</summary>
    public void Livery(Color cloth, Color charge, Texture2D sign) { CityParts.Tell("owner", cloth); var f = CityParts.Look("flag"); f.SetShaderParameter("charge", charge); f.SetShaderParameter("emblem", sign); }
    public T Add<T>(T n) where T : Node { view.AddChild(n); return n; }
    public MeshInstance3D Build(CityMesh m, bool shade = true) => Add(new MeshInstance3D { Mesh = m.Done(), CastShadow = shade ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
    public void Put(string piece, Vector3 at, float yaw = 0, float scale = 1, Color? tint = null, Vector3? stretch = null) { var c = tint ?? new Color("d8d0c2"); (Things.TryGetValue(piece, out var l) ? l : Things[piece] = []).Add(new(at, yaw, stretch ?? Vector3.One * scale, c, War.Roll(Things[piece].Count, piece.Length))); }
    public Actor Play(string figure, Color paint, float own = .5f, bool armed = false) { var a = Add(new Actor(figure, paint, own, armed)); actors.Add(a); return a; }
    /// <summary>People who stay in their places, sorted by figure.</summary>
    public void Stand(IEnumerable<(string Figure, Vector3 At, float Yaw, Color Paint, Stance Does)> who, float size = 1) { foreach (var g in who.GroupBy(w => w.Figure)) Life.Stand(g.Key, [.. g.Select(w => (w.At, w.Yaw, w.Paint, w.Does))], CityLife.Part.Always, size: size); }
    public OmniLight3D Lamp(Vector3 at, Color tint, float power, float range, bool shadow = false) => Add(new OmniLight3D { Position = at, LightColor = tint, LightEnergy = power, OmniRange = range, ShadowEnabled = shadow && !Low, OmniAttenuation = 1.1f });
    public SpotLight3D Beam(Vector3 at, Vector3 to, Color tint, float power, float range, float angle, bool shadow = true) { var s = Add(new SpotLight3D { LightColor = tint, LightEnergy = power, SpotRange = range, SpotAngle = angle, SpotAttenuation = .8f, SpotAngleAttenuation = .7f, ShadowEnabled = shadow, ShadowBias = .04f, ShadowBlur = 1.5f }); s.LookAtFromPosition(at, to, Math.Abs((to - at).Normalized().Y) > .98f ? Vector3.Right : Vector3.Up); return s; }
    /// <summary>The world below, seen through an open side of the set.</summary>
    public OrbitView Space(int region) { eye.AddChild(space = new OrbitView(5200)); space.Over(region); return space; }
    /// <summary>Ends the building. Everything that was put on the stage appears.</summary>
    public void Raise() { Field.Fill(Things); Life.Seal(); Life.Raise(Sky.Of); }

    // ------------------------------------------------------------ the camera and the light

    /// <summary>Points the camera, and starts to collect what is drawn from there. Wide is the angle from the top of the picture to its bottom.</summary>
    public void Film(Vector3 from, Vector3 at, float wide, float roll = 0, float shake = 0)
    {
#if DEBUG
        if (Footage4Test.Eye is { } own) { (from, at, wide, roll) = own; shake = 0; }
#endif
        var way = (at - from).Normalized(); way = (way + new Vector3(War.Drift(T * .5f), War.Drift(T * .4f + 40), War.Drift(T * .45f + 80)) * .006f + new Vector3(War.Drift(T * 23), War.Drift(T * 27 + 9), War.Drift(T * 25 + 17)) * (.02f * shake)).Normalized(); var side = way.Cross(Math.Abs(way.Y) > .98f ? Vector3.Forward : Vector3.Up).Normalized();
        var b = new Basis(side, side.Cross(way), -way) * new Basis(Vector3.Back, roll); Cam = new(b, from); back = Cam.AffineInverse(); eye.Transform = Cam; eye.Fov = wide; float tall = MathF.Tan(MapGeo.Rad(wide) / 2); space?.Aim(b, new(tall * view.Size.X / view.Size.Y, tall)); Fleet.Transform = Cam; Fleet.Focal = view.Size.Y / 2f / tall; Fleet.Clear();
    }
    /// <summary>Focus: what is nearer or farther than this becomes soft. Zero switches it off.</summary>
    public void Focus(float near, float far, float amount = .06f) => eye.Attributes = near <= 0 && far <= 0 || Low || Simple ? null : new CameraAttributesPractical { DofBlurFarEnabled = far > 0, DofBlurFarDistance = far, DofBlurFarTransition = far * .8f, DofBlurNearEnabled = near > 0, DofBlurNearDistance = near, DofBlurNearTransition = near * .5f, DofBlurAmount = amount };
    /// <summary>The end of a moment: light, crowds and everything that shines are brought up to date.</summary>
    public void Send(Air weather = default) { Sky.Show(T, weather); Field.Look(eye); Life.Look(eye, true, Sky.Night, 0, T); foreach (var a in actors) if (a.Visible) a.Light(Shared); Props.Light(Shared); Fleet.Send(); }

    // ------------------------------------------------------------ what shines, in the space of the scene

    public void Glow(Fleet.Glow kind, Vector3 a, Vector3 b, float wide, Color tint, float life = 0, float seed = 0) => Fleet.Light(kind, back * a, back * b, wide, tint, life, seed);
    public void Spot(Vector3 at, float wide, Color tint) => Glow(Fleet.Glow.Star, at, at, wide, tint);
    public void Ship(ShipKind k, Vector3 at, Vector3 ahead, Vector3 up, float length, Paint paint, float power = .5f, float lit = 1, float seed = .5f) => Fleet.Ship(k, back * at, back.Basis * ahead, back.Basis * up, length, paint, power, lit, seed: seed);
    /// <summary>The light on ships in this scene.</summary>
    public void Shine(Vector3 from, Color tint, Color below) => Fleet.Shine(back.Basis * from.Normalized(), below, back.Basis * Vector3.Down, tint);
}

/// <summary>A reel that is played on a Pageant.</summary>
public abstract class Tableau(int region) : Reel
{
    protected Pageant P = null!; protected readonly int Region = region; protected abstract CityLook Look { get; } public override int Where => Region;
    /// <summary>Puts everything on the stage that does not change.</summary>
    protected abstract void Build();
    protected abstract void Play(float t);
    protected virtual Air Weather => default;
#if DEBUG
    public SubViewport Picture4Test => P.Picture4Test;
#endif
    public override bool Ready() => CityStage.Kit() & Pictures.Aggregate(true, (all, p) => { MapArt.Get<Texture2D>(p); return all & MapArt.Settled(p); });
    protected virtual IEnumerable<string> Pictures => [];
    public override void Begin(Node host) { P = new Pageant(Look, Region); host.AddChild(P); Build(); P.Raise(); }
    public override void Show(float t) { P.T = t; Play(t); P.Send(Weather); }
    public override void End() { P.QueueFree(); }
    protected static float Part(float t, float from, float length) => Math.Clamp((t - from) / length, 0, 1); protected static float Ease(float t, float from, float to) => MapGeo.Smooth(from, to, t); protected static Vector3 V(float x, float y, float z) => new(x, y, z);
    /// <summary>The hall of a warship: no sun, cold light from strips, and warm lamps where people are.</summary>
    protected static CityLook Hall(string ambient = "39424f", string lamp = "ffc98a") => new() { Under = true, Zenith = new(ambient), Horizon = new Color(ambient).Darkened(.25f), Soil = new("22252b"), Rock = new("22252b"), Lamp = new(lamp), Sight = 25000, Light = 0, Stars = 0, Drift = Drift.None, Weight = 1 };
}
