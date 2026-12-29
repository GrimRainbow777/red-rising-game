using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Small pictures on the map for what is neither a battle nor an Iron Rain: a strike, a raid, a massacre, the burning base of the Rising, the docks of Phobos that close or open, and a home fleet that moves.
/// Like the battles (MapBattle.cs) they are worked out from the time of the act alone.
/// </summary>
public partial class MapStage
{
    static readonly Color Amber = new(1, .62f, .28f, 0), Barred = new(1, .10f, .06f, 0), Cleared = new(.20f, 1, .45f, 0);
    void Lamp(Vector2 at, float px, Color tint, float near = 4) { var c = Spot(at, near); fleet!.Light(Fleet.Glow.Star, c, c, Long(px), tint); }
    void Boom(Vector2 at, float px, float life, int seed, float near = 10) { if (life is <= 0 or >= 1) return; var c = Spot(at, near); fleet!.Light(Fleet.Glow.Blast, c, c, Long(px), Flame, life, seed); if (life < .35f) fleet.Light(Fleet.Glow.Star, c, c, Long(px * 2.4f), new Color(1, .6f, .3f, 0) * (1.2f - life * 3.4f)); }
    void Smoulder(Vector2 at, float px, float life, int seed, float gone) { if (life is <= 0 or >= 1) return; var c = Spot(at - new Vector2(-10 * life, 12 + 52 * life) * tall, 12); fleet!.Light(Fleet.Glow.Smoke, c, c, Long(px * (.5f + life)), Dust * gone, life, seed); }

    /// <summary>A strike: the lamps of a whole city leave the mines and the streets, gather in the middle and stay there, while the haulers lie idle. If it is broken up, they scatter again.</summary>
    void Strikers(Vector2 at, float size, Vector2 x, Vector2 y)
    {
        float t = actTime, gone = MapGeo.Smooth(0, .3f, act!.Length - t); bool held = act.What.Success;
        for (int n = 0; n < (Settings.LowGraphics ? 70 : 190); n++)
        {
            float a = Dice(n, 61) * MathF.Tau, far = size * (.34f + .36f * Dice(n, 62)), near = size * (.11f + .21f * MathF.Sqrt(Dice(n, 63))), come = MapGeo.Smooth(.05f + .35f * Dice(n, 64), .85f + .4f * Dice(n, 65), t), r = Mathf.Lerp(far, near, come), b = a + .5f * (1 - come);
            if (!held) { float flee = MapGeo.Smooth(1.2f, 1.9f, t + .15f * Dice(n, 66)); r = Mathf.Lerp(r, far * 1.3f, flee); b += .3f * flee; }
            float beat = come < 1 ? .8f : .82f + .18f * MathF.Sin(t * 5); Lamp(at + x * (MathF.Cos(b) * r) + y * (MathF.Sin(b) * r), 6.0f + 4.0f * Dice(n, 67), Amber * (1.5f * beat * gone * MapGeo.Smooth(0, .25f, t) * (held ? 1 : 1 - .75f * MapGeo.Smooth(1.3f, 1.9f, t))));
        }
        for (int i = 0; i < 3; i++) { var p = at + new Vector2((i - 1) * 78 - 12, -34 - 20 * (i % 2)) * tall; fleet!.Ship(ShipKind.Hauler, Spot(p, 40), new Vector3(.9f, -.10f, .4f), new Vector3(.12f * MathF.Sin(t + i), .7f, .7f), Long(34) * gone * MapGeo.Smooth(0, .2f, t), Trade, 0, .25f, seed: .2f + .2f * i); }
    }

    /// <summary>A raid: stolen shuttles come in low, blow open the depot and are gone again with a hauler full of helium-3, or they run into the ripWings of the garrison.</summary>
    void Raid(Vector2 at, float size, bool won)
    {
        var h = act!.What; float t = actTime, gone = MapGeo.Smooth(0, .3f, act.Length - t); var way = new Vector2(1, .16f).Normalized(); var up = new Vector2(way.Y, -way.X);
        Vector2 On(int i, float s) { float u = (s - .72f) * 1.25f; return at + way * (560 * tall * (u < 0 ? u : u * (.4f + u))) + up * (((i - 1) * 30 + 15 + 150 * u * u * (u < 0 ? .4f : 1)) * tall); }
        for (int i = 0; i < 4; i++)
        {
            float s = t - Math.Abs(i - 1) * .07f, dies = !won && i != 1 ? .98f + .17f * i : 99; if (t > dies) { var q = On(i, dies - Math.Abs(i - 1) * .07f); Boom(q, 26, Part(t, dies, .55f), i, 45); Smoulder(q, 26, Part(t, dies, .9f), i, gone); continue; }
            bool loot = i == 3; if (loot && (!won || t < .72f)) continue; var p = On(i, s); var d = On(i, s + .02f) - p; fleet!.Ship(loot ? ShipKind.Hauler : ShipKind.Shuttle, Spot(p, 45), new Vector3(d.X, -d.Y, .12f * d.Length()), new Vector3(0, .6f, .8f), Long(loot ? 40 : 27) * gone, Paint.Rising, 1.7f, seed: .2f * i + .1f);
            if (!loot && t is > .40f and < .80f && (int)(t * 30 + i) % 2 == 0) { var hit = at + new Vector2(Dice((int)(t * 30), i) - .5f, Dice(i, (int)(t * 30)) - .5f) * size * .22f; fleet.Light(Fleet.Glow.Beam, Spot(p, 44), Spot(hit, 5), Long(2.2f), new Color(1, .22f, .12f, 0) * 1.8f); }
        }
        for (int n = 0; n < 9; n++) { float when = .52f + .07f * n; var p = at + new Vector2(Dice(n, 71) - .5f, (Dice(n, 72) - .5f) * .7f) * size * .30f; Boom(p, n == 4 ? 44 : 20 + 9 * Dice(n, 73), Part(t, when, .5f), n); if (n % 2 == 0) Smoulder(p, 26, Part(t, when + .05f, 1.4f), n, gone); if (t > when) Lamp(p, 9, new Color(1, .33f, .07f, 0) * (.9f * gone * (.75f + .25f * MathF.Sin(t * 19 + n)))); }
        if (!won || t > 1.0f) for (int i = 0; i < 3; i++) { float s = t - .30f - (won ? .45f : 0); var p = On(i, s) + up * (14 * tall); var d = On(i, s + .02f) - On(i, s); if (s < 0) continue; fleet!.Ship(ShipKind.Ripwing, Spot(p, 55), new Vector3(d.X, -d.Y, 0), new Vector3(0, .6f, .8f), Long(21) * gone, OwnerPaint(h.Defender), 1.5f, seed: .3f * i + .1f); if (!won && (int)(t * 26 + i) % 2 == 0) { var c = SideColor(h.Defender).SrgbToLinear().Lerp(Colors.White, .3f).Alpha(0); fleet.Light(Fleet.Glow.Beam, Spot(p + d.Normalized() * 12 * tall, 55), Spot(p + d.Normalized() * 90 * tall, 50), Long(2), c * 1.8f); } }
    }

    /// <summary>The hidden base is found. Assault craft dive on the rock, and what is inside burns through the roof.</summary>
    void BurnBase(Vector2 at, float size)
    {
        var h = act!.What; float t = actTime, gone = MapGeo.Smooth(0, .35f, act.Length - t); var paint = OwnerPaint(h.Attacker); var shot = SideColor(h.Attacker).SrgbToLinear().Lerp(Colors.White, .3f).Alpha(0);
        for (int i = 0; i < 6; i++)
        {
            int side = i % 2 * 2 - 1; float g = Part(t, .04f * i, 1.7f); if (g is <= 0 or >= 1) continue; Vector2 On(float s) => at + new Vector2(side * Mathf.Lerp(430, -470, s) + i * 16, -210 + 640 * s * (1 - s) * (.72f + .05f * i)) * tall; var p = On(g); var d = On(g + .01f) - p;
            fleet!.Ship(i < 2 ? ShipKind.Shuttle : ShipKind.Assault, Spot(p, 60), new Vector3(d.X, -d.Y, 0), new Vector3(0, .6f, .8f), Long(i < 2 ? 34 : 28), paint, 1.5f, seed: .15f * i + .05f); if (g is > .22f and < .52f && (int)(t * 28 + i) % 2 == 0) fleet.Light(Fleet.Glow.Beam, Spot(p, 58), Spot(at + new Vector2(Dice((int)(t * 28), i) - .5f, Dice(i, (int)(t * 28)) - .5f) * 60 * tall, 5), Long(2.6f), shot * 2);
        }
        for (int n = 0; n < 16; n++) { float when = .45f + .055f * n; var p = at + Vector2.FromAngle(n * 2.4f) * MathF.Sqrt(n / 16f) * 72 * tall * new Vector2(1, .6f); Boom(p, 18 + 16 * Dice(n, 75), Part(t, when, .5f), n); if (t > when) Lamp(p, 15, new Color(1, .30f, .06f, 0) * (1.1f * gone * (.75f + .25f * MathF.Sin(t * 21 + n)))); }
        Boom(at - new Vector2(0, 14) * tall, 92, Part(t, 1.02f, .95f), 5, 30); float burn = MapGeo.Smooth(1.05f, 1.35f, t) * gone; if (burn > 0) for (int i = 0; i < 4; i++) { var a = at + new Vector2((i - 1.5f) * 20, 6) * tall; fleet!.Light(Fleet.Glow.Fire, Spot(a, 14), Spot(a - new Vector2(0, 86 + 30 * MathF.Sin(t * 13 + i * 2)) * tall, 14), Long(21), Ember.Alpha(0) * (1.5f * burn), 0, i); }
        for (int n = 0; n < 7; n++) Smoulder(at + new Vector2((n - 3) * 13, -18) * tall, 62, Part(t, 1.05f + .12f * n, 1.6f), n, gone);
    }

    /// <summary>The docks of Phobos: a ring of lamps turns red and the ships of a House have to turn away, or it turns green and they come in.</summary>
    void DockGate(Vector2 at, float radius)
    {
        var h = act!.What; float t = actTime, gone = MapGeo.Smooth(0, .3f, act.Length - t); bool open = h.Success; const int n = 54; var shut = open ? Cleared : Barred; float slant = -.30f;
        for (int i = 0; i < n; i++)
        {
            float a = i * MathF.Tau / n, order = Math.Abs(i / (float)n - .5f) * 2, on = MapGeo.Smooth(.15f + .8f * order, .25f + .8f * order, t); if (on <= 0) continue; var p = new Vector2(MathF.Cos(a), MathF.Sin(a) * .42f).Rotated(slant) * radius * 1.16f; bool behind = MathF.Sin(a) < 0;
            Lamp(at + p, 10, shut * (on * gone * (behind ? .7f : 1.7f) * (.8f + .2f * MathF.Sin(t * 8))), behind ? -radius / tall * .4f : radius / tall * .5f); if (!open && !behind && i % 3 == 0) { var q = new Vector2(MathF.Cos(a + .35f), MathF.Sin(a + .35f) * .42f).Rotated(slant) * radius * 1.16f; fleet!.Light(Fleet.Glow.Beam, Spot(at + p, radius / tall * .5f), Spot(at + q, radius / tall * .5f), Long(2.4f), shut * (1.2f * on * gone)); }
        }
        var paint = h.Defender < 0 ? Trade : OwnerPaint(h.Defender); float side = at.X > Disc.X ? 1 : -1;   // from the open sky
        for (int i = 0; i < 5; i++)
        {
            // Those who are locked out come to a halt before the lamps, swing round and leave.
            float s = t - i * .10f; Vector2 On(float u) { float far = open ? Mathf.Lerp(3.6f, .55f, MapGeo.Smooth(0, 1.75f, u)) : u < .95f ? Mathf.Lerp(3.4f, 1.55f, 1 - (1 - u / .95f) * (1 - u / .95f)) : 1.55f + 2.2f * (u - .95f) * (u - .95f); return at + new Vector2(side * far, (i - 2) * (.20f + .10f * far) + (open ? 0 : .5f * MathF.Max(0, u - .95f))) * Math.Min(radius, 125 * tall); }
            if (s < 0) continue; var p = On(s); var d = On(s + .02f) - p; float px = (i % 2 == 0 ? 70 : 52) * (open ? 1 - .7f * MapGeo.Smooth(1.3f, 1.8f, s) : 1) * MapGeo.Smooth(0, .15f, s) * gone; fleet!.Ship(i % 2 == 0 ? ShipKind.Hauler : ShipKind.Torchship, Spot(p, 70), new Vector3(d.X, -d.Y, .35f * d.Length() + .01f), new Vector3(0, .8f, .6f), Long(px), paint, open ? .8f : s < .95f ? .4f : 1.8f, seed: .17f * i + .1f);
        }
        if (!open) for (int i = 0; i < 2; i++) { var p = at + new Vector2(side * 1.22f, (i * 2 - 1) * (.95f - .55f * MapGeo.Smooth(0, .9f, t))) * Math.Min(radius, 125 * tall); fleet!.Ship(ShipKind.Destroyer, Spot(p, 90), new Vector3(side * .25f, 1 - i * 2, .5f), new Vector3(side, 0, .6f), Long(88) * gone, OwnerPaint(h.Attacker), .8f, seed: .3f + .3f * i); }
    }

    /// <summary>A home fleet comes in from another world and brakes over this one.</summary>
    void Arrive()
    {
        var h = act!.What; int place = built is { } w && Current == w ? FleetsOver(w).IndexOf(h.Attacker) : -1; if (place < 0) return; float t = actTime, u = Math.Clamp(t / 1.35f, 0, 1), left = MathF.Pow(1 - u, 3); var (to, k) = Haven(place, havens.Count); k *= .92f;
        Squad(HomeFleet(h.Attacker), HavenPaint(h.Attacker), to + new Vector2(-560, -290) * (k * left), SatDepth - .1f, k * (1 + .6f * MathF.Pow(1 - u, .6f)), new Vector3(.93f, Mathf.Lerp(.13f, -.40f, Math.Min(1, left * 4)), .34f), .4f + 1.7f * Math.Min(1, left * 5), h.Attacker + 40);
    }
}
