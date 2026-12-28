using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Builds the four orbital docks out of rings, trusses, piers and hulls. Each comes out as one mesh, so each costs one draw call.</summary>
public static class MapStation
{
    static readonly Dictionary<int, ArrayMesh> built = [];
    /// <summary>The structure of a satellite province, or null for a plain moon. One unit is the radius of the moon in the middle, or of the station when there is none.</summary>
    public static ArrayMesh? Of(int region)
    {
        if (built.TryGetValue(region, out var m)) return m;
        Kit k = new();
        switch (region) { case 12: Phobos(k); break; case 18: Flaminius(k); break; case 27: Venus(k); break; case 31: Ganymede(k); break; default: return null; }
        return built[region] = k.Done();
    }

    static readonly Color Steel = new("8c97a8"), Dark = new("3d4656"), Pale = new("d9dbe0"), Ivory = new("efe6d2"), Gold = new("d8a544"), Rust = new("9a6248"), Bone = new("c9b9a0"),
        WarmLamp = new("ffb35c"), ColdLamp = new("9fd4ff"), RedLamp = new("ff5a48"), WorkLamp = new("ffd890");

    /// <summary>A hollow moon with a trade ring around its waist, and towers where the helium leaves.</summary>
    static void Phobos(Kit k)
    {
        k.Paint(Steel, .35f); k.Ring(1.52f, .10f, .15f, 72); k.Paint(Dark, .5f); k.Ring(1.60f, .05f, .07f, 72);
        k.Paint(Rust); k.Ring(1.36f, .03f, .035f, 72);
        k.Glow(WarmLamp, 1.5f); k.Ring(1.462f, .012f, .03f, 72); k.Ring(1.575f, .012f, .018f, 72, lift: .07f);
        for (int i = 0; i < 8; i++)
        {
            var t = Kit.Turn(i * MathF.Tau / 8);
            k.Paint(Steel, .2f); k.Tube(t * new Vector3(0, 0, .9f), t * new Vector3(0, 0, 1.5f), .035f, .022f, 8);
            k.Paint(Pale, .3f); k.Box(t * new Transform3D(Basis.Identity, new(0, 0, 1.53f)), new(.20f, .22f, .15f));
            k.Paint(Gold); k.Box(t * new Transform3D(Basis.Identity, new(0, .125f, 1.53f)), new(.10f, .03f, .09f));
        }
        for (int i = 0; i < 24; i++)
        {
            if (i % 3 == 0) continue; var t = Kit.Turn(i * MathF.Tau / 24); float len = i % 3 == 1 ? .26f : .18f;
            k.Paint(Dark, .2f); k.Box(t * new Transform3D(Basis.Identity, new(0, 0, 1.6f + len / 2)), new(.035f, .03f, len));
            if (i % 2 == 0) k.Ship(t * new Transform3D(Basis.Identity, new(.065f, 0, 1.63f + len / 2)), .22f, i % 4 == 0 ? Pale : Bone);
            if (i % 5 < 3) k.Ship(t * new Transform3D(Basis.Identity, new(-.065f, .01f, 1.62f + len / 2)), .18f, Steel);
            k.Glow(i % 2 == 0 ? RedLamp : ColdLamp, 2.2f); k.Box(t * new Transform3D(Basis.Identity, new(0, .02f, 1.61f + len)), new(.022f, .022f, .022f));
        }
        for (int s = -1; s <= 1; s += 2)
        {
            k.Paint(Steel, .5f); k.Tube(new(0, s * .82f, 0), new(0, s * 1.28f, 0), .17f, .09f, 12); k.Paint(Pale, .6f); k.Tube(new(0, s * 1.28f, 0), new(0, s * 1.36f, 0), .15f, .15f, 16);
            k.Paint(Dark); k.Tube(new(0, s * 1.36f, 0), new(0, s * 1.74f, 0), .03f, .008f, 8); k.Glow(RedLamp, 2.6f); k.Tube(new(0, s * 1.74f, 0), new(0, s * 1.78f, 0), .02f, .02f, 6);
            for (int i = 0; i < 3; i++) { var t = Kit.Turn(i * MathF.Tau / 3 + .4f); var foot = t * new Vector3(0, s * .72f, .62f); k.Paint(Steel, .5f); k.Tube(foot, foot * 1.38f, .06f, .035f, 8); k.Glow(WarmLamp, 1.8f); k.Tube(foot * 1.38f, foot * 1.41f, .03f, .03f, 6); }
        }
    }

    /// <summary>The front door of the capital: ivory and gold, one tall spindle through two wheels.</summary>
    static void Flaminius(Kit k)
    {
        // Spindle.
        k.Paint(Ivory, .55f); k.Tube(new(0, -.42f, 0), new(0, .30f, 0), .115f, .135f, 20); k.Tube(new(0, .30f, 0), new(0, .62f, 0), .135f, .055f, 20);
        k.Paint(Gold); k.Tube(new(0, .28f, 0), new(0, .32f, 0), .165f, .165f, 24); k.Tube(new(0, .62f, 0), new(0, .66f, 0), .075f, .075f, 16); k.Tube(new(0, .66f, 0), new(0, 1.12f, 0), .022f, .004f, 8);
        k.Paint(Steel, .5f); k.Tube(new(0, -.42f, 0), new(0, -.60f, 0), .155f, .10f, 20); k.Paint(Dark, .3f); k.Tube(new(0, -.60f, 0), new(0, -.92f, 0), .05f, .035f, 12);
        k.Glow(ColdLamp, 2f); k.Tube(new(0, -.435f, 0), new(0, -.415f, 0), .162f, .162f, 24); k.Tube(new(0, -.95f, 0), new(0, -.92f, 0), .045f, .045f, 10);
        // The wheel where people live.
        k.Paint(Ivory, .75f); k.Ring(.56f, .10f, .11f, 64, lift: .14f); k.Paint(Gold); k.Ring(.56f, .115f, .018f, 64, lift: .205f); k.Ring(.56f, .115f, .018f, 64, lift: .075f);
        k.Glow(WarmLamp, 1.6f); k.Ring(.503f, .008f, .035f, 64, lift: .14f);
        for (int i = 0; i < 6; i++) { var t = Kit.Turn(i * MathF.Tau / 6); k.Paint(Ivory, .3f); k.Tube(t * new Vector3(0, .14f, .11f), t * new Vector3(0, .14f, .52f), .026f, .026f, 8); k.Paint(Steel); k.Tube(t * new Vector3(0, .30f, .12f), t * new Vector3(0, .19f, .53f), .008f, .008f, 5); }
        // The dock wheel below it.
        k.Paint(Steel, .4f); k.Ring(.80f, .055f, .07f, 80, lift: -.24f); k.Paint(Dark); k.Ring(.72f, .02f, .025f, 80, lift: -.24f);
        k.Glow(ColdLamp, 1.7f); k.Ring(.832f, .008f, .018f, 80, lift: -.24f);
        for (int i = 0; i < 4; i++) { var t = Kit.Turn(i * MathF.Tau / 4 + .5f); k.Truss(t * new Vector3(0, -.24f, .12f), t * new Vector3(0, -.24f, .78f), .045f, 7, Steel); }
        for (int i = 0; i < 20; i++)
        {
            var t = Kit.Turn(i * MathF.Tau / 20); k.Paint(Pale, .3f); k.Box(t * new Transform3D(Basis.Identity, new(0, -.24f, .90f)), new(.03f, .025f, .17f));
            if (i % 5 != 3) k.Ship(t * new Transform3D(Basis.Identity, new(.05f, -.24f, .93f)), i % 4 == 0 ? .24f : .16f, i % 3 == 0 ? Ivory : i % 3 == 1 ? Pale : Steel);
            k.Glow(i % 2 == 0 ? RedLamp : ColdLamp, 2.4f); k.Box(t * new Transform3D(Basis.Identity, new(0, -.22f, .985f)), new(.016f, .016f, .016f));
        }
    }

    /// <summary>A long spine with open berths on both sides, like the bones of a fish. Some hulls are finished, and others still show their ribs.</summary>
    static void Venus(Kit k)
    {
        // Spine and hub.
        k.Paint(Ivory, .5f); k.Tube(new(-1.18f, 0, 0), new(1.18f, 0, 0), .062f, .062f, 14); k.Truss(new(-1.18f, .10f, 0), new(1.18f, .10f, 0), .07f, 22, Bone);
        k.Glow(WorkLamp, 1.4f); k.Box(new(Basis.Identity, new(0, -.066f, 0)), new(2.3f, .012f, .02f));
        k.Paint(Ivory, .75f); k.Tube(new(0, -.20f, 0), new(0, .22f, 0), .17f, .19f, 24); k.Tube(new(0, .22f, 0), new(0, .34f, 0), .19f, .10f, 24); k.Tube(new(0, .34f, 0), new(0, .52f, 0), .055f, .04f, 14);
        k.Paint(Gold); k.Tube(new(0, .20f, 0), new(0, .235f, 0), .215f, .215f, 28); k.Tube(new(0, .335f, 0), new(0, .355f, 0), .115f, .115f, 20); k.Tube(new(0, .52f, 0), new(0, .54f, 0), .075f, .075f, 16); k.Tube(new(0, .54f, 0), new(0, .86f, 0), .014f, .003f, 6);
        k.Paint(Steel, .4f); k.Tube(new(0, -.20f, 0), new(0, -.34f, 0), .17f, .07f, 24); k.Tube(new(0, -.34f, 0), new(0, -.62f, 0), .03f, .012f, 8); k.Glow(WarmLamp, 1.6f); k.Tube(new(0, -.212f, 0), new(0, -.195f, 0), .178f, .178f, 24); k.Glow(RedLamp, 2.4f); k.Tube(new(0, .86f, 0), new(0, .885f, 0), .014f, .014f, 6);
        // Arms between the berths, with a rail along their ends.
        float[] arms = [-1.12f, -.70f, -.27f, .27f, .70f, 1.12f];
        foreach (float x in arms) for (int z = -1; z <= 1; z += 2)
        {
            k.Paint(Bone, .35f); k.Box(new(Basis.Identity, new(x, .03f, z * .46f)), new(.045f, .06f, .84f)); k.Paint(Gold); k.Box(new(Basis.Identity, new(x, .065f, z * .46f)), new(.02f, .014f, .84f));
            k.Paint(Pale, .6f); k.Box(new(Basis.Identity, new(x, .05f, z * .90f)), new(.085f, .15f, .075f)); k.Glow(RedLamp, 2.4f); k.Box(new(Basis.Identity, new(x, .145f, z * .90f)), new(.02f, .03f, .02f));
            k.Glow(WorkLamp, 1.8f); k.Box(new(Basis.Identity, new(x, -.004f, z * .50f)), new(.05f, .010f, .60f));
        }
        for (int z = -1; z <= 1; z += 2) { k.Paint(Steel); k.Box(new(Basis.Identity, new(-.695f, .03f, z * .93f)), new(.85f, .022f, .022f)); k.Box(new(Basis.Identity, new(.695f, .03f, z * .93f)), new(.85f, .022f, .022f)); }
        // Eight berths. The number is how far the ship in it is finished.
        (float X, int Z, float Done)[] berths = [(-.91f, 1, 1), (-.485f, 1, .35f), (.485f, 1, 1), (.91f, 1, .6f), (-.91f, -1, .5f), (-.485f, -1, 1), (.485f, -1, .2f), (.91f, -1, 1)];
        foreach (var (x, z, done) in berths)
        {
            var out1 = new Transform3D(z > 0 ? Basis.Identity : new Basis(Vector3.Up, MathF.PI), new(x, .0f, z * .50f)); const float len = .70f;
            if (done < 1)
            {
                k.Paint(Steel); k.Box(out1 * new Transform3D(Basis.Identity, new(0, -.075f, .02f)), new(.028f, .02f, len * .96f));
                for (int r = 0; r < 11; r++) { float u = r / 10f; if (u < done - .06f) continue; float w = .098f * MathF.Pow(MathF.Sin(MathF.PI * (.28f + u * .66f)), .8f) + .008f; k.Paint(r % 2 == 0 ? Rust : Bone); k.Hoop(out1 * new Vector3(0, 0, (u - .5f) * len), w, w * .82f, .0085f, 12, Vector3.Back); }
                if (done > .3f) k.Hull(out1 * new Transform3D(Basis.Identity, new(0, 0, (done - 1) * len / 2)), len * done, .20f, .165f, Pale);
                k.Glow(WorkLamp, 2.4f); k.Box(out1 * new Transform3D(Basis.Identity, new(.12f, .12f, (done - .5f) * len)), new(.02f, .014f, .05f)); k.Box(out1 * new Transform3D(Basis.Identity, new(-.12f, .12f, (done - .3f) * len)), new(.02f, .014f, .05f));
                k.Paint(Gold); k.Tube(out1 * new Vector3(.17f, .04f, (done - .5f) * len), out1 * new Vector3(.12f, .13f, (done - .5f) * len), .009f, .007f, 5); k.Tube(out1 * new Vector3(.12f, .13f, (done - .5f) * len), out1 * new Vector3(.03f, .085f, (done - .45f) * len), .007f, .005f, 5);
            }
            else k.Ship(out1, len, x * z > 0 ? Ivory : new Color("c7a56a"));
        }
        // Heat fins at both ends.
        for (int e = -1; e <= 1; e += 2)
        {
            k.Paint(Steel); k.Tube(new(e * 1.18f, 0, 0), new(e * 1.40f, 0, 0), .035f, .02f, 8);
            for (int f = 0; f < 6; f++) { var t = new Transform3D(new Basis(Vector3.Right, f * MathF.Tau / 6), new(e * 1.30f, 0, 0)); k.Paint(new("4a5f8f")); k.Box(t * new Transform3D(Basis.Identity, new(0, .15f, 0)), new(.13f, .22f, .010f)); k.Paint(Bone); k.Box(t * new Transform3D(Basis.Identity, new(0, .265f, 0)), new(.14f, .014f, .016f)); }
        }
    }

    /// <summary>A ring of docks around a whole moon, with four gate towers and fleets under construction along the outside.</summary>
    static void Ganymede(Kit k)
    {
        const float R = 1.72f;
        k.Paint(Steel, .55f); k.Ring(R, .10f, .17f, 144); k.Paint(Dark, .2f); k.Ring(R + .075f, .05f, .09f, 144); k.Paint(Pale, .3f); k.Ring(R, .115f, .022f, 144, lift: .095f); k.Ring(R, .115f, .022f, 144, lift: -.095f);
        k.Glow(ColdLamp, 1.6f); k.Ring(R - .052f, .008f, .028f, 144); k.Glow(WarmLamp, 1.3f); k.Ring(R + .102f, .008f, .014f, 144, lift: .03f);
        k.Paint(Steel); k.Ring(R + .30f, .022f, .03f, 144); k.Ring(R - .17f, .018f, .022f, 144, lift: .10f); k.Ring(R - .17f, .018f, .022f, 144, lift: -.10f);
        for (int i = 0; i < 48; i++)
        {
            var t = Kit.Turn(i * MathF.Tau / 48); bool big = i % 4 == 0;
            k.Paint(big ? Pale : Steel, .3f); k.Box(t * new Transform3D(Basis.Identity, new(0, 0, R + .18f)), new(big ? .05f : .022f, big ? .06f : .025f, .26f));
            k.Paint(Dark); k.Tube(t * new Vector3(0, .10f, R - .17f), t * new Vector3(0, .07f, R - .04f), .008f, .008f, 5); k.Tube(t * new Vector3(0, -.10f, R - .17f), t * new Vector3(0, -.07f, R - .04f), .008f, .008f, 5);
            if (i % 12 == 0) continue;
            if (i % 2 == 1) k.Ship(t * new Transform3D(Basis.FromEuler(new(0, MathF.PI / 2, 0)), new(0, .06f, R + .22f)), .17f, i % 3 == 0 ? Ivory : Steel);
            if (i % 3 == 1) k.Hull(t * new Transform3D(Basis.Identity, new(.04f, 0, R + .44f)), .24f, .05f, .05f, i % 2 == 0 ? Pale : Steel);
            if (i % 3 == 2) for (int r = 0; r < 5; r++) { k.Paint(Rust); var c = t * new Vector3(0, 0, R + .36f + r * .05f); k.Hoop(c, .035f, .035f, .007f, 7, t.Basis * new Vector3(0, 0, 1)); }
            if (big) { k.Glow(i % 8 == 0 ? RedLamp : ColdLamp, 2.6f); k.Box(t * new Transform3D(Basis.Identity, new(0, .05f, R + .32f)), new(.028f, .028f, .028f)); }
        }
        for (int i = 0; i < 4; i++)
        {
            var t = Kit.Turn(i * MathF.Tau / 4); var c = new Vector3(0, 0, R + .02f);
            k.Paint(Ivory, .75f); k.Box(t * new Transform3D(Basis.Identity, c), new(.34f, .34f, .20f)); k.Paint(Steel, .6f); k.Box(t * new Transform3D(Basis.Identity, c + new Vector3(0, 0, .13f)), new(.22f, .22f, .12f));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Paint(Ivory, .7f); k.Tube(t * (c + new Vector3(0, s * .17f, 0)), t * (c + new Vector3(0, s * .46f, 0)), .075f, .035f, 10); k.Paint(Gold); k.Tube(t * (c + new Vector3(0, s * .17f, 0)), t * (c + new Vector3(0, s * .195f, 0)), .10f, .10f, 14);
                k.Paint(Steel); k.Tube(t * (c + new Vector3(0, s * .46f, 0)), t * (c + new Vector3(0, s * .66f, 0)), .012f, .003f, 6); k.Glow(RedLamp, 2.6f); k.Tube(t * (c + new Vector3(0, s * .66f, 0)), t * (c + new Vector3(0, s * .685f, 0)), .016f, .016f, 6);
            }
            k.Glow(WarmLamp, 1.8f); k.Box(t * new Transform3D(Basis.Identity, c + new Vector3(0, 0, .195f)), new(.12f, .05f, .012f)); k.Box(t * new Transform3D(Basis.Identity, c - new Vector3(0, 0, .105f)), new(.22f, .05f, .012f));
        }
    }

    /// <summary>Collects triangles. Paint and Glow set the material of what follows.</summary>
    sealed class Kit
    {
        readonly List<Vector3> v = [], n = []; readonly List<Vector2> uv = [], glow = []; readonly List<Color> tint = []; readonly List<int> ix = [];
        Color paint; float shine, phase;
        public static Transform3D Turn(float a) => new(Basis.FromEuler(new(0, a, 0)), Vector3.Zero);
        public void Paint(Color c, float windows = 0) { paint = c.SrgbToLinear(); paint.A = windows * .55f; shine = 0; }
        public void Glow(Color c, float power) { paint = c.SrgbToLinear(); paint.A = 0; shine = power; phase += 1.7f; }

        void Add(Vector3 p, Vector3 normal, float u, float w) { v.Add(p); n.Add(normal); uv.Add(new(u, w)); glow.Add(new(shine, phase)); tint.Add(paint); }
        /// <summary>Four corners, clockwise as seen from outside.</summary>
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, float u0, float u1, float w)
        {
            int i = v.Count; Add(a, na, u0, w); Add(b, nb, u1, w); Add(c, nc, u1, 0); Add(d, nd, u0, 0);
            // The winding is worked out from the normal, so no caller can get it wrong.
            bool flip = (b - a).Cross(c - a).Dot(na + nb + nc) > 0; int[] order = flip ? [0, 2, 1, 0, 3, 2] : [0, 1, 2, 0, 2, 3]; foreach (int o in order) ix.Add(i + o);
        }
        void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward) => Quad(a, b, c, d, outward, outward, outward, outward, 0, (b - a).Length(), (c - b).Length());

        public void Box(Transform3D t, Vector3 size)
        {
            var h = size / 2;
            for (int axis = 0; axis < 3; axis++) for (int s = -1; s <= 1; s += 2)
            {
                Vector3 o = Vector3.Zero, p = Vector3.Zero, q = Vector3.Zero; o[axis] = h[axis] * s; int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3; if (size[a1] < size[a2]) (a1, a2) = (a2, a1); p[a1] = h[a1]; q[a2] = h[a2];
                var normal = Vector3.Zero; normal[axis] = s; Flat(t * (o - p + q), t * (o + p + q), t * (o + p - q), t * (o - p - q), (t.Basis * normal).Normalized());
            }
        }
        /// <summary>A hoop around the y axis with a square section: wide outwards, high along the axis.</summary>
        public void Ring(float r, float wide, float high, int parts, float lift = 0)
        {
            float a = r - wide / 2, b = r + wide / 2, h = high / 2; Vector3 up = new(0, lift + h, 0), down = new(0, lift - h, 0);
            for (int i = 0; i < parts; i++)
            {
                var (s0, c0) = MathF.SinCos(i * MathF.Tau / parts); var (s1, c1) = MathF.SinCos((i + 1) * MathF.Tau / parts); Vector3 d0 = new(s0, 0, c0), d1 = new(s1, 0, c1); float u0 = i * MathF.Tau * r / parts, u1 = (i + 1) * MathF.Tau * r / parts;
                Quad(d0 * b + up, d1 * b + up, d1 * b + down, d0 * b + down, d0, d1, d1, d0, u0, u1, high); Quad(d0 * a + up, d1 * a + up, d1 * a + down, d0 * a + down, -d0, -d1, -d1, -d0, u0, u1, high);
                Quad(d0 * b + up, d1 * b + up, d1 * a + up, d0 * a + up, Vector3.Up, Vector3.Up, Vector3.Up, Vector3.Up, u0, u1, wide); Quad(d0 * b + down, d1 * b + down, d1 * a + down, d0 * a + down, Vector3.Down, Vector3.Down, Vector3.Down, Vector3.Down, u0, u1, wide);
            }
        }
        public void Tube(Vector3 a, Vector3 b, float ra, float rb, int parts)
        {
            var axis = (b - a).Normalized(); var x = axis.Cross(Math.Abs(axis.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized(); var y = axis.Cross(x); float len = (b - a).Length(), slope = (ra - rb) / Math.Max(len, 1e-4f);
            for (int i = 0; i < parts; i++)
            {
                var (s0, c0) = MathF.SinCos(i * MathF.Tau / parts); var (s1, c1) = MathF.SinCos((i + 1) * MathF.Tau / parts); Vector3 d0 = x * c0 + y * s0, d1 = x * c1 + y * s1, n0 = (d0 + axis * slope).Normalized(), n1 = (d1 + axis * slope).Normalized(); float per = MathF.Tau * Math.Max(ra, rb) / parts;
                Quad(b + d0 * rb, b + d1 * rb, a + d1 * ra, a + d0 * ra, n0, n1, n1, n0, i * per, (i + 1) * per, len);
                int j = v.Count; Add(b, axis, 0, 0); Add(b + d0 * rb, axis, 0, 0); Add(b + d1 * rb, axis, 0, 0); Tri(j, axis); j = v.Count; Add(a, -axis, 0, 0); Add(a + d0 * ra, -axis, 0, 0); Add(a + d1 * ra, -axis, 0, 0); Tri(j, -axis);
            }
        }
        void Tri(int j, Vector3 outward) { bool flip = (v[j + 1] - v[j]).Cross(v[j + 2] - v[j]).Dot(outward) > 0; ix.Add(j); ix.Add(flip ? j + 2 : j + 1); ix.Add(flip ? j + 1 : j + 2); }
        /// <summary>A thin oval rib around an axis.</summary>
        public void Hoop(Vector3 c, float rx, float ry, float thick, int parts, Vector3? along = null)
        {
            var axis = along ?? Vector3.Right; var x = axis.Cross(Vector3.Up).Normalized(); var y = x.Cross(axis);
            for (int i = 0; i < parts; i++) { var (s0, c0) = MathF.SinCos(i * MathF.Tau / parts); var (s1, c1) = MathF.SinCos((i + 1) * MathF.Tau / parts); Tube(c + x * c0 * rx + y * s0 * ry, c + x * c1 * rx + y * s1 * ry, thick, thick, 4); }
        }
        public void Truss(Vector3 a, Vector3 b, float wide, int bays, Color c)
        {
            var axis = (b - a).Normalized(); var x = axis.Cross(Vector3.Up).Normalized() * wide / 2; var y = Vector3.Up * wide / 2; Paint(c);
            Vector3[] corner = [x + y, x - y, -x - y, -x + y]; foreach (var o in corner) Tube(a + o, b + o, wide * .09f, wide * .09f, 4);
            for (int i = 0; i < bays; i++) for (int s = 0; s < 4; s++) Tube(a.Lerp(b, (float)i / bays) + corner[s], a.Lerp(b, (i + 1f) / bays) + corner[(s + 1) % 4], wide * .06f, wide * .06f, 4);
        }
        /// <summary>A long hull with its bow towards +z.</summary>
        public void Hull(Transform3D t, float len, float wide, float high, Color c)
        {
            // Cross sections from stern to bow.
            (float z, float w, float h)[] cut = [(-.5f, .55f, .60f), (-.38f, .95f, .95f), (-.05f, 1f, 1f), (.22f, .72f, .74f), (.42f, .34f, .42f), (.5f, .10f, .14f)]; Paint(c, .3f);
            for (int i = 0; i + 1 < cut.Length; i++)
            {
                var p = cut[i]; var q = cut[i + 1]; const int m = 6;
                for (int s = 0; s < m; s++)
                {
                    float a0 = (s + .5f) * MathF.Tau / m, a1 = (s + 1.5f) * MathF.Tau / m; Vector3 P((float z, float w, float h) k, float a) => t * new Vector3(MathF.Cos(a) * k.w * wide / 2, MathF.Sin(a) * k.h * high / 2, k.z * len);
                    Vector3 A = P(p, a0), B = P(p, a1), C = P(q, a1), D = P(q, a0), nn = (t.Basis * new Vector3(MathF.Cos((a0 + a1) / 2) / wide, MathF.Sin((a0 + a1) / 2) / high, 0)).Normalized(); Quad(A, D, C, B, nn, nn, nn, nn, p.z * len, q.z * len, wide * .5f);
                }
            }
            Glow(ColdLamp, 2.4f); Box(t * new Transform3D(Basis.Identity, new(0, 0, -.505f * len)), new(wide * .42f, high * .30f, len * .02f));
        }
        public void Ship(Transform3D t, float len, Color c)
        {
            Hull(t, len, len * .20f, len * .16f, c); Paint(c); Box(t * new Transform3D(Basis.Identity, new(0, len * .09f, -len * .22f)), new(len * .06f, len * .07f, len * .18f));
        }
        public ArrayMesh Done()
        {
            var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Normal] = n.ToArray(); a[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); a[(int)Mesh.ArrayType.TexUV2] = glow.ToArray(); a[(int)Mesh.ArrayType.Color] = tint.ToArray(); a[(int)Mesh.ArrayType.Index] = ix.ToArray();
            var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
        }
    }
}
