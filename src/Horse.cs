using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// A white horse before a chariot, see tools/city/horse.py. It looks along its +z and stands on its origin. One mesh serves all four, and the shader bends it with the bones that are worked out here.
/// The hoofs lead: each keeps to its place on the ground while it carries, and shoulder, knee and hock follow from where it stands, so no foot ever slides.
/// </summary>
public partial class Horse : Node3D
{
    /// <summary>How far it gets with one step of every leg, in meters.</summary>
    public const float Stride = 1.50f; const float Size = 1.08f, Carries = .62f;
    const int Bones = 23, Neck = 1, Crest = 2, Head = 3, Dock = 4, Tail = 5, Bar = 22; readonly ShaderMaterial skin; readonly Vector4[] rows = new Vector4[Bones * 3]; readonly float self; Transform3D spine = Transform3D.Identity;
    /// <summary>Horses are in a layer of their own, so that a lamp can leave them out.</summary>
    public const uint Layer = 2;
    static readonly Vector3 Hip = V(0, 1.22f, -.50f); static Vector3 V(float x, float y, float z) => new(x, y, z);
    // The joints of a front leg and of a hind leg from top to bottom, and the tip of the hoof.
    static readonly Vector3[] Front = [V(.160f, 1.42f, .44f), V(.165f, .915f, .43f), V(.150f, .485f, .462f), V(.150f, .215f, .462f), V(.150f, 0, .625f)], Hind = [V(.150f, 1.22f, -.50f), V(.175f, .93f, -.29f), V(.152f, .575f, -.69f), V(.150f, .225f, -.68f), V(.150f, 0, -.52f)];

    public Horse(Color plume, float self)
    {
        this.self = self; Scale = Vector3.One * Size; skin = new ShaderMaterial { Shader = CityParts.Look("horse").Shader }; skin.SetShaderParameter("noise", GD.Load<Texture2D>("res://assets/cityview/noise.png")); skin.SetShaderParameter("plume", plume); skin.SetShaderParameter("coat", .93f + .09f * (self * 7.3f % 1));
        AddChild(new MeshInstance3D { Mesh = CityParts.Get("horse").Near, MaterialOverride = skin, CustomAabb = new(V(-1, -.3f, -2), V(2, 4, 4)), Layers = Layer }); Set(Bar, Transform3D.Identity); Walk(0);   // the ends of the traces stay at the bar of the chariot, whatever the horse does
    }
    /// <summary>The light of this moment, once the sky has it.</summary>
    public void Light() => Props.Lit(skin);
    /// <summary>One of the two rings on its back through which the reins run, in the space of the scene. The side is 1 or -1.</summary>
    public Vector3 Ring(int side) => Transform * (spine * V(side * .085f, 1.665f, .20f));
    static Transform3D About(Vector3 joint, Basis turn, Vector3? to = null) => new(turn, (to ?? joint) - turn * joint);
    static Basis Rx(float a) => new(Vector3.Right, a); static float Angle(Vector3 v) => MathF.Atan2(v.Z, v.Y);
    void Set(int bone, Transform3D m) { for (int r = 0; r < 3; r++) rows[bone * 3 + r] = new(m.Basis.X[r], m.Basis.Y[r], m.Basis.Z[r], m.Origin[r]); }

    /// <summary>Phase counts the steps, far is how wide they are. Fear lifts the front of the horse off the ground.</summary>
    public void Walk(float phase, float far = 1, float fear = 0)
    {
        float turn = phase * MathF.Tau, wide = Stride / Size * Carries / 2 * far, calm = 1 - fear;
        // The withers sink when a front hoof comes down, the croup when a hind one does. In between the body rises over the leg that carries it.
        float fore = (-.038f + .022f * MathF.Cos(2 * turn - .25f)) * far * calm, back = (-.020f + .016f * MathF.Cos(2 * turn - 3.5f)) * far * calm, pitch = -(fore - back) / .94f - .52f * fear; var sway = V(.018f * far * calm * MathF.Sin(turn - .6f), 0, 0);
        var trunk = About(Hip, new Basis(Vector3.Up, .018f * MathF.Sin(turn + .4f) * far + .05f * fear * MathF.Sin(phase * 9)) * Rx(pitch) * new Basis(Vector3.Back, .016f * far * MathF.Sin(turn - .8f)), Hip + sway + V(0, back + .02f * fear, -.10f * fear)); Set(0, spine = trunk);
        // The head balances the walk: down with every front step. Each looks somewhere else for a moment.
        float nod = .050f * far * calm * MathF.Cos(2 * turn + 2.5f), look = .09f * MathF.Sin(turn * .11f + self * 40) + .05f * MathF.Sin(turn * .23f + self * 17), toss = .10f * MathF.Pow(Math.Max(0, MathF.Sin(turn * .13f + self * 25)), 12);
        var neck = trunk * About(V(0, 1.36f, .52f), Rx(-.02f + nod * .6f - pitch * .5f - toss - .22f * fear) * new Basis(Vector3.Up, look)); var crest = neck * About(V(0, 1.72f, .80f), Rx(.03f + nod * .4f + .05f * fear) * new Basis(Vector3.Up, look)); var head = crest * About(V(0, 1.96f, 1), Rx(.06f - nod * .5f + toss * 1.5f + (.30f + .10f * MathF.Sin(phase * 13)) * fear) * new Basis(Vector3.Up, look * .7f));
        Set(Neck, neck); Set(Crest, crest); Set(Head, head); var dock = trunk * About(V(0, 1.44f, -.80f), Rx(-.06f - .25f * fear + .03f * MathF.Sin(2 * turn)) * new Basis(Vector3.Back, .10f * MathF.Sin(turn + .8f))); Set(Dock, dock); Set(Tail, dock * About(V(0, 1.10f, -1.02f), Rx(.05f * MathF.Sin(2 * turn - .9f)) * new Basis(Vector3.Back, .14f * MathF.Sin(turn - .1f))));
        for (int i = 0; i < 4; i++)
        {
            // Left hind, left front, right hind, right front: four beats of a walk.
            bool front = i < 2; int side = i % 2 * -2 + 1; var j = front ? Front : Hind; float q = phase - (front ? .25f : 0) - (side < 0 ? .5f : 0); q -= MathF.Floor(q); float u = Math.Max(0, (q - Carries) / (1 - Carries)), go = u <= 0 ? Mathf.Lerp(wide, -wide, q / Carries) : Mathf.Lerp(-wide, wide, MapGeo.Smooth(-.06f, .94f, u) * 1.004f), lift = u <= 0 ? 0 : MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(u, .85f)), 1.5f) * (front ? .21f : .115f) * far;
            float tip = u <= 0 ? .80f * MapGeo.Smooth(.44f, Carries, q) : u < .32f ? Mathf.Lerp(.80f, front ? 1.45f : 1.15f, MapGeo.Smooth(0, .32f, u)) : Mathf.Lerp(front ? 1.45f : 1.15f, -.10f, MapGeo.Smooth(.32f, .90f, u)) + .10f * MapGeo.Smooth(.90f, 1, u); tip *= far; if (!front) { go *= calm; lift *= calm; tip *= calm; }
            var top = trunk * (j[0] * V(side, 1, 1)); top = V(j[0].X * side + sway.X, top.Y, top.Z + (front ? go * .24f * calm : 0));   // the shoulder blade glides along the ribs, so a front leg reaches further than its bones
            var foot = j[4] + V(0, lift, go) + Rx(tip) * (j[3] - j[4]); float a, b, c; Vector3 knee;
            if (front)
            {
                // A leg that carries has a straight knee, and only the elbow gives way, to the back. In the air the knee bends and the arm swings ahead.
                float r = Long(j[1] - j[0]), l1 = Long(j[2] - j[1]), l2 = Long(j[3] - j[2]), pole = (l1 + l2) * .9992f, reach = Math.Min(Long(foot - top), (r + pole) * .9998f), firm = Near(Angle(foot - top) + MathF.Acos(Math.Clamp((r * r + reach * reach - pole * pole) / (2 * r * reach), -1, 1)) - Angle(j[1] - j[0]));
                a = Mathf.Lerp(Mathf.Lerp(-MathF.Asin(Math.Clamp(go * .40f / r, -.6f, .6f)) - .10f * lift / .17f, firm, q < Carries + .02f ? 1 - MapGeo.Smooth(.50f, Carries + .02f, q) : MapGeo.Smooth(.62f, 1, u)), -.75f - .16f * MathF.Sin(phase * 14 + side), fear);
                var elbow = top + Rx(a) * (j[1] - j[0]); var to = foot - elbow; float d = Math.Min(Long(to), (l1 + l2) * .9996f), bend = MathF.Acos(Math.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1)), way = Angle(to);
                // The knee gives way to the front: turning from down to ahead means a smaller angle.
                b = way - bend - Angle(j[2] - j[1]); var k = elbow + Rx(b) * (j[2] - j[1]); c = Angle(elbow + Flat(to) * d - k) - Angle(j[3] - j[2]); b = Near(b); c = Near(c); if (fear > 0) { b = Mathf.Lerp(b, -1.45f - .2f * MathF.Sin(phase * 17 + side * 2), fear); c = Mathf.Lerp(c, .55f + .3f * MathF.Sin(phase * 19 + side), fear); tip = Mathf.Lerp(tip, 1.3f, fear); }
            }
            else
            {
                // Stifle and hock bend together, as the sinews of a horse want it: so the thigh and the shank stay parallel.
                Vector3 l = j[1] - j[0] + j[3] - j[2], m = j[2] - j[1], to = foot - top; float ll = Long(l), ml = Long(m), d = Math.Min(Long(to), (ll + ml) * .998f), open = MathF.Acos(Math.Clamp((d * d - ll * ll - ml * ml) / (2 * ll * ml), -1, 1)), rest = Near(Angle(m) - Angle(l)); float more = open - rest; a = Near(Angle(to) - Angle(l + Rx(more) * m)); b = a + more; c = a;
            }
            var j1 = top + Rx(a) * (j[1] - j[0]) * V(0, 1, 1); j1 = j1 with { X = side * j[1].X + sway.X * .8f }; knee = (j1 + Rx(b) * (j[2] - j[1])) with { X = side * j[2].X + sway.X * .4f }; var low = (knee + Rx(c) * (j[3] - j[2])) with { X = side * j[3].X };
            int o = 6 + (front ? 0 : 8) + (side < 0 ? 4 : 0); Vector3 At(int n) => j[n] * V(side, 1, 1); Set(o, About(At(0), Rx(a), top)); Set(o + 1, About(At(1), Rx(b), j1)); Set(o + 2, About(At(2), Rx(c), knee)); Set(o + 3, About(At(3), Rx(tip), low));
        }
        skin.SetShaderParameter("bones", rows);
        static float Long(Vector3 v) => MathF.Sqrt(v.Y * v.Y + v.Z * v.Z); static Vector3 Flat(Vector3 v) => V(0, v.Y, v.Z) / Long(v); static float Near(float a) => a > MathF.PI ? a - MathF.Tau : a < -MathF.PI ? a + MathF.Tau : a;
    }
}
