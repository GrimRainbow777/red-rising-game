using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// How somebody holds every limb. Angles are in radians, and the numbers mean what they mean in town_figure.gdshader.
/// Legs: hip forward, knee bent, foot tilted. Arms: forward, outward, elbow bent, lower arm turned in front of the body. Spine: leaning forward, twisted, head turned, head bowed. Drop is how far the hips sink, in parts of the height of the body.
/// Blade is the way the weapon points in the right hand: 0 lengthens the arm, more tips it up, and its second number swings it across.
/// Palm turns the left and the right hand around the own wrist: with a lower arm held out level, 1.5 shows the palm to the sky, and with a raised one -1.4 shows it to whoever stands before them.
/// </summary>
public readonly record struct Posture(Vector3 LegL, Vector3 LegR, Vector4 ArmL, Vector4 ArmR, Vector4 Spine, float Drop = 0, Vector2 Blade = default, Vector2 Palm = default)
{
    public Posture To(Posture b, float t) => t <= 0 ? this : t >= 1 ? b : new(LegL.Lerp(b.LegL, t), LegR.Lerp(b.LegR, t), ArmL.Lerp(b.ArmL, t), ArmR.Lerp(b.ArmR, t), Spine.Lerp(b.Spine, t), Mathf.Lerp(Drop, b.Drop, t), Blade.Lerp(b.Blade, t), Palm.Lerp(b.Palm, t));
    static Vector3 V(float a, float b, float c = 0) => new(a, b, c); static Vector4 V(float a, float b, float c, float d) => new(a, b, c, d);

    public static readonly Posture
        Stands = new(V(.03f, .05f), V(-.02f, .04f), V(.04f, .10f, .22f, .10f), V(.02f, .10f, .22f, .10f), default, 0, new(1.2f, 0)),
        // On one knee, with a bowed head.
        Kneels = new(V(1.42f, 1.50f), V(-.04f, 1.60f, .9f), V(.55f, .06f, .95f, .35f), V(-.10f, .14f, .30f, 0), V(.14f, 0, 0, .30f), .435f, new(1.2f, 0)),
        // The left hand held out with the palm up.
        Offers = Kneels with { ArmL = V(.66f, 0, 1.02f, .29f), Spine = V(.04f, 0, .10f, .12f), Palm = new(1.6f, 0) },
        // The painted hand on the own cheek, beside the face, and then open next to it, so that everybody sees the palm.
        Marks = Kneels with { ArmL = V(1.0f, -.20f, 2.43f, .60f), Spine = V(.02f, 0, .10f, .02f), Palm = new(-.08f, 0) },
        Shows = Kneels with { ArmL = V(.62f, .20f, 2.20f, 0), Spine = V(0, 0, -.16f, -.02f), Palm = new(-1.42f, 0) },
        Cuts = Stands with { ArmL = V(.16f, -.27f, 1.67f, 0), ArmR = V(.93f, -.22f, .29f, 0), Spine = V(.34f, 0, 0, .34f) },
        // An arm thrown up to the sky.
        Hails = Stands with { ArmR = V(2.75f, .16f, .12f, 0), Spine = V(-.06f, 0, 0, -.16f), Blade = new(.05f, 0) },
        Waves = Stands with { ArmR = V(2.10f, .40f, .55f, .1f), Spine = V(-.02f, .10f, .30f, -.04f) },
        Fist = Stands with { ArmR = V(.30f, .10f, 1.95f, 1.15f), Spine = V(0, 0, 0, .06f) },
        Speaks = Stands with { ArmL = V(-.10f, .30f, .9f, .8f), ArmR = V(.55f, .16f, 1.15f, .25f), Spine = V(.04f, .06f, 0, -.04f) },
        Drives = Stands with { LegL = V(.12f, .16f), LegR = V(-.12f, .10f), ArmL = V(.72f, .08f, .62f, .22f), ArmR = V(.72f, .08f, .62f, .22f), Spine = V(.02f, 0, 0, -.04f) },
        Falls = new(V(.75f, 1.25f, .3f), V(.10f, .75f, .4f), V(-.45f, .85f, .5f, 0), V(.30f, 1.05f, .4f, 0), V(-.28f, .25f, .2f, -.35f), .12f, new(1.2f, -.6f)),
        Lies = new(V(.10f, .30f, .5f), V(-.05f, .12f, .5f), V(.05f, 1.15f, .35f, .2f), V(.15f, .75f, .25f, 0), V(0, .12f, .5f, .05f), 0, new(.2f, .4f));

    /// <summary>One step after another. Phase counts them, two to a round.</summary>
    public static Posture Walks(float phase, float far = .42f, Posture? upper = null)
    {
        Vector3 Leg(float p) { p -= MathF.Floor(p); float hip = p < .6f ? Mathf.Lerp(far, -far, p / .6f) : Mathf.Lerp(-far, far, MapGeo.Smooth(0, .92f, (p - .6f) / .4f)), knee = MathF.Sin(MathF.PI * Math.Clamp((p - .48f) / .46f, 0, 1)); return new(hip, knee * knee * (.35f + 1.75f * far) + .05f, p < .42f ? 0 : p < .64f ? .7f * MapGeo.Smooth(.42f, .64f, p) : .7f * (1 - MapGeo.Smooth(.64f, .92f, p))); }
        var l = Leg(phase); var r = Leg(phase + .5f); var u = upper ?? Stands with { ArmL = V(r.X * .7f, .07f, .28f, .10f), ArmR = V(l.X * .7f, .07f, .28f, .10f), Spine = V(.04f, -.08f * (l.X - r.X), 0, 0) }; return u with { LegL = l, LegR = r, Drop = (1 - MathF.Cos(far * .75f)) * .45f };
    }
}

/// <summary>
/// One of the leads of a film: a figure of the city kit that is drawn alone and takes any Posture. It stands on its origin and looks along its +z.
/// </summary>
public partial class Actor : Node3D
{
    static readonly Dictionary<string, (float K, float Shoulder)> builds = []; static Shader? shader; static ArrayMesh? razor;
    /// <summary>The shader of all leads, and the steel of their razors. FilmWarm prepares both.</summary>
    public static Shader Lead => shader ??= new Shader { Code = "#define ACTOR\n" + GD.Load<Shader>("res://assets/shaders/town_figure.gdshader").Code };
    public static StandardMaterial3D Steel() => new() { AlbedoColor = new("cfd6e2"), Metallic = .9f, Roughness = .18f, EmissionEnabled = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
    readonly ShaderMaterial skin = new(); readonly float tall, shoulder; readonly Node3D hand = new(); readonly StandardMaterial3D steel = Steel();
    /// <summary>The height of the middle of the face, and where the hands are, in the space of the scene.</summary>
    public Vector3 Head => Transform * new Vector3(0, (1.62f - pose.Drop) * tall, .06f); public Vector3 Right => Transform * Hand(-1); public Vector3 Left => Transform * Hand(1); Posture pose = Posture.Stands;
    /// <summary>Where a wreath sits on the head, however the head is held.</summary>
    public Transform3D Brow
    {
        get
        {
            Vector3 At(Vector3 v) { var neck = new Vector3(0, 1.48f * tall, 0); v = X(v, neck, pose.Spine.W); v = Y(v, default, pose.Spine.Z); v = Y(v, default, pose.Spine.Y); return X(v, new(0, .93f * tall, 0), pose.Spine.X) - new Vector3(0, pose.Drop * tall, 0); }
            var o = At(new(0, 1.735f * tall, .005f)); var up = (At(new(0, 2.735f * tall, .005f)) - o).Normalized(); var ahead = (At(new(0, 1.735f * tall, 1.005f)) - o).Normalized(); return Transform * new Transform3D(new Basis(up.Cross(ahead), up, ahead) * new Basis(Vector3.Right, -.20f), o);
        }
    }
    /// <summary>A point on the blade, from the hand at 0 to the tip at 1. The blade is curved, see Razor.</summary>
    public Vector3 Blade(float u) => Transform * (hand.Transform * new Vector3(0, 1.18f * u, .10f * u * u));
    /// <summary>Turns the razor in the hand until it points this way, and how goes from 0 to 1. The next posture forgets it.</summary>
    public void Aim(Vector3 way, float how) => hand.Basis = new Basis(Quaternion.Identity.Slerp(new Quaternion(hand.Basis.Y, (Transform.Basis.Inverse() * way).Normalized()), how)) * hand.Basis;

    /// <param name="own">Tells two people with the same figure apart: hair, and what they wear.</param>
    public Actor(string figure, Color paint, float own = .5f, bool armed = false)
    {
        figure = Wardrobe.Model(figure); var mesh = CityParts.Get(figure).Near; (tall, shoulder) = Build(figure, mesh); skin.Shader = Lead;
        skin.SetShaderParameter("sigils", GD.Load<Texture2D>("res://assets/city/sigils.png")); skin.SetShaderParameter("noise", GD.Load<Texture2D>("res://assets/cityview/noise.png")); skin.SetShaderParameter("paint", paint); skin.SetShaderParameter("self", own);
        AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = skin, CustomAabb = new(new(-3, -1, -3), new(6, 5, 6)) }); if (armed) { AddChild(hand); hand.AddChild(new MeshInstance3D { Mesh = razor ??= Razor(), MaterialOverride = steel }); } Take(Posture.Stands);
    }
    static (float, float) Build(string name, Mesh mesh)
    {
        if (builds.TryGetValue(name, out var b)) return b; for (int s = 0; s < mesh.GetSurfaceCount(); s++) foreach (var u in mesh.SurfaceGetArrays(s)[(int)Mesh.ArrayType.TexUV2].AsVector2Array()) if ((int)u.X == 4) return builds[name] = (u.Y - 2 * MathF.Floor(u.Y / 2), u.X - 4); return builds[name] = (1, .19f);
    }
    /// <summary>A curved blade of a little more than a meter, with its grip below the hand.</summary>
    static ArrayMesh Razor()
    {
        var t = new SurfaceTool(); t.Begin(Mesh.PrimitiveType.Triangles); const int n = 14; Vector3 At(int i, float side) { float u = i / (float)n; return new(0, u * 1.18f, side * .024f * (1 - .55f * u) * (i == n ? 0 : 1) + .10f * u * u); }
        for (int i = 0; i < n; i++) foreach (int face in new[] { 1, -1 }) { Vector3 mid0 = At(i, 0) + new Vector3(face * .005f, 0, 0), mid1 = At(i + 1, 0) + new Vector3(face * .004f, 0, 0); foreach (int e in new[] { 1, -1 }) { Vector3 a = At(i, e), b = At(i + 1, e); var no = new Vector3(face, 0, e * .35f).Normalized(); foreach (var p in new[] { a, mid0, mid1, a, mid1, b }) { t.SetNormal(no); t.AddVertex(p); } } }
        for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6, b = (i + 1) * MathF.Tau / 6; Vector3 P(float g, float y) => new(MathF.Cos(g) * .016f, y, MathF.Sin(g) * .016f); foreach (var (p, g) in new[] { (P(a, -.13f), a), (P(b, -.13f), b), (P(b, .02f), b), (P(a, -.13f), a), (P(b, .02f), b), (P(a, .02f), a) }) { t.SetNormal(new(MathF.Cos(g), 0, MathF.Sin(g))); t.AddVertex(p); } }
        return t.Commit();
    }
    /// <summary>False puts the razor away, or leaves it to whoever draws it as a whip.</summary>
    public bool Armed { set => hand.Visible = value; }
    /// <summary>How brightly the razor shines, for the moment of a blow.</summary>
    public void Shine(Color tint, float power) { steel.Emission = tint; steel.EmissionEnergyMultiplier = power; }
    public void Take(Posture p)
    {
        pose = p; skin.SetShaderParameter("leg_l", p.LegL); skin.SetShaderParameter("leg_r", p.LegR); skin.SetShaderParameter("arm_l", p.ArmL); skin.SetShaderParameter("arm_r", p.ArmR); skin.SetShaderParameter("spine", p.Spine); skin.SetShaderParameter("drop", p.Drop * tall); skin.SetShaderParameter("palm", p.Palm);
        if (hand.GetParent() == null) return; var at = Hand(-1); var back = Bent(-1, new(-(shoulder + .035f) * tall, 1.05f * tall, 0)); var along = (at - back).Normalized(); var ahead = Bent(-1, new(-(shoulder + .035f) * tall, .87f * tall, .1f)) - at; var side = along.Cross(ahead).Normalized(); hand.Transform = new(new Basis(side, along, side.Cross(along)) * new Basis(Vector3.Right, p.Blade.X) * new Basis(Vector3.Back, p.Blade.Y), at);
    }
    /// <summary>
    /// A soldier with a rifle in both hands: across the breast with up at 0, and at the shoulder with 1, the barrel straight ahead and the left side turned to the enemy. Push throws it back at the moment of a shot.
    /// </summary>
    public void Aims(Posture p, float up, float push = 0)
    {
        const float side = .62f; p = p with { Spine = new(p.Spine.X, p.Spine.Y - side * up, p.Spine.Z + side * up, p.Spine.W + .10f * up) }; Vector3 held = new(-.11f, 1.158f, .245f), along = new Vector3(.30f, .19f, 0).Normalized(), ahead = new(MathF.Sin(side), 0, MathF.Cos(side));
        var rest = new Basis(along, new(-along.Y, along.X, 0), Vector3.Back); var turn = Quaternion.Identity.Slerp(new Quaternion(new Basis(ahead, Vector3.Up, ahead.Cross(Vector3.Up)) * rest.Transposed()), up); var grip = held.Lerp(new(-.155f, 1.395f, .255f), up) - turn * along * push;
        skin.SetShaderParameter("gun", new Vector4(turn.X, turn.Y, turn.Z, turn.W)); skin.SetShaderParameter("grip", grip);
        // Places on the rifle as it lies across the breast: the grip, the wood before the magazine, and the end of the barrel.
        Vector3 On(float x, float y) => Transform * (X(Y((turn * (new Vector3(x, y, .245f) - held) + grip) * tall, default, p.Spine.Y), new(0, .93f * tall, 0), p.Spine.X) - new Vector3(0, p.Drop * tall, 0)); Take(Reach(p, On(.085f, 1.262f), On(-.10f, 1.09f))); Muzzle = On(.37f, 1.468f);
    }
    /// <summary>Where the shots of somebody who Aims leave the barrel.</summary>
    public Vector3 Muzzle { get; private set; }
    /// <summary>Red war paint. Palm: up to 1 a line is drawn across the left palm, up to 2 it spreads over all of it. Cheek: what the fingers leave there.</summary>
    public void Smear(float palm, float cheek) => skin.SetShaderParameter("smear", new Vector2(palm, cheek));
    /// <summary>The light of the scene goes to every material of the kit, and from there to this one.</summary>
    public void Light(IEnumerable<StringName> shared) { var of = CityParts.Look("figure"); foreach (var k in shared) if (of.GetShaderParameter(k) is { VariantType: not Variant.Type.Nil } v) skin.SetShaderParameter(k, v); }

    /// <summary>The same posture with both hands at these places of the scene and the elbows below them. What is too far away gets a straight arm.</summary>
    public Posture Reach(Posture p, Vector3? left, Vector3 right) => p with { ArmL = left is { } l ? Arm(p, 1, l) : p.ArmL, ArmR = Arm(p, -1, right) };
    Vector4 Arm(Posture p, int e, Vector3 at)
    {
        at = Transform.AffineInverse() * at + new Vector3(0, p.Drop * tall, 0); at = Y(X(at, new(0, .93f * tall, 0), -p.Spine.X), default, -p.Spine.Y) - new Vector3(e * shoulder, 1.44f, 0) * tall; const float upper = .28f, lower = .30f, off = .035f;
        float bend = MathF.Acos(Math.Clamp((at.LengthSquared() / (tall * tall) - off * off - upper * upper - lower * lower) / (2 * upper * lower), -1, 1)), down = upper + lower * MathF.Cos(bend), ahead = lower * MathF.Sin(bend), far = MathF.Sqrt(off * off + down * down), side = MathF.Asin(Math.Clamp(at.X / tall / far, -1, 1));
        return new(MathF.Atan2(at.Z, -at.Y) - MathF.Atan2(ahead, far * MathF.Cos(side)), e * side - MathF.Atan2(off, down), bend, 0);
    }

    // ------------------------------------------------------------ the same bends as in the shader
    /// <summary>Where the ankle of the left leg is with 1, and that of the right one with -1, in the space of the scene.</summary>
    public Vector3 Ankle(int side) { var leg = side > 0 ? pose.LegL : pose.LegR; return Transform * (X(X(new(side * .10f * tall, .11f * tall, 0), new(0, .49f * tall, 0), leg.Y), new(0, .93f * tall, 0), -leg.X) - new Vector3(0, pose.Drop * tall, 0)); }
    Vector3 Hand(int side) => Bent(side, new(side * (shoulder + .035f) * tall, .86f * tall, .01f));
    Vector3 Bent(int e, Vector3 v)
    {
        var a = e > 0 ? pose.ArmL : pose.ArmR; float low = MapGeo.Smooth(1.215f * tall, 1.105f * tall, v.Y); Vector3 elbow = new(e * (shoulder + .035f) * tall, 1.16f * tall, 0), top = new(e * shoulder * tall, 1.44f * tall, 0), hip = new(0, .93f * tall, 0);
        v = X(v, elbow, -a.Z * low); v = Y(v, elbow, -e * a.W * low); v = Z(v, top, e * a.Y); v = X(v, top, -a.X); v = Y(v, default, pose.Spine.Y); v = X(v, hip, pose.Spine.X); return v - new Vector3(0, pose.Drop * tall, 0);
    }
    static Vector3 X(Vector3 v, Vector3 p, float a) { var (s, c) = MathF.SinCos(a); v -= p; return new Vector3(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c) + p; }
    static Vector3 Y(Vector3 v, Vector3 p, float a) { var (s, c) = MathF.SinCos(a); v -= p; return new Vector3(v.X * c + v.Z * s, v.Y, v.Z * c - v.X * s) + p; }
    static Vector3 Z(Vector3 v, Vector3 p, float a) { var (s, c) = MathF.SinCos(a); v -= p; return new Vector3(v.X * c - v.Y * s, v.X * s + v.Y * c, v.Z) + p; }
}
