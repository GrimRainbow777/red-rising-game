using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The spectacle of a replayed turn: fleets that fight, an Iron Rain, gunships over a battlefield, fires in the streets.
/// Everything is worked out from the time of the running act alone, without particles that would have to live from frame to frame. So it looks the same on every computer, costs a few draw calls, and can end at any moment.
/// Lengths and offsets are canvas pixels of a window 900 high.
/// </summary>
public partial class MapStage
{
    float field, tall = 1;   // the depth in which the battle is placed, and the scale of its pixels
    static readonly Color Ember = new(1, .36f, .08f), Flame = new(1, .50f, .16f), Bolt = new(1, .62f, .30f), Dust = new(.10f, .075f, .06f, .8f);

    /// <summary>A canvas point, some pixels in front of the battle. The flat map is seen from close by, so things grow less there.</summary>
    Vector3 Spot(Vector2 px, float near = 0) => lens.At(px, field / (1 + near * tall / lens.Focal * (1 - .4f * Unrolled)));
    float Long(float px) => Units(px * tall, field);

    void ShowBattle()
    {
        if (act == null || !arrived || !act.Placed || act.Film) return; if (act.What.Kind == HappeningKind.Fleet) { Arrive(); return; } if (!Target(act.What.Region, out var at, out float size, out var x, out var y)) return; var r = Lore.Regions[act.What.Region]; tall = lens.View.Y / 900;
        if (r.Satellite) field = SatDepth - .15f; else { turn.Place(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon), 0, out var ground, out _); field = Math.Max(Deep(ground), 1.5f); }
        switch (act.What.Kind)
        {
            case HappeningKind.IronRain: IronRain(at, size, r.Satellite); break;
            case HappeningKind.Battle when act.Space: if (!r.Satellite) field -= .35f; SpaceBattle(at, r.Satellite); break;
            case HappeningKind.Battle: GroundBattle(at, size, x, y); break;
            case HappeningKind.Uprising when act.What.Mood == Uprising.Strike: Strikers(at, size, x, y); break;
            case HappeningKind.Uprising when act.What.Mood == Uprising.Raid: Raid(at, size, act.What.Success); break;
            case HappeningKind.Uprising: Riot(at, size * (act.What.Mood == Uprising.Massacre ? 1.35f : 1), x, y, act.What.Mood == Uprising.Massacre ? 74 : 34); break;
            case HappeningKind.Base when act.What.Detail.StartsWith("terms"): Terms(at, size, x, y); break;
            case HappeningKind.Base when act.What.Detail.EndsWith("city") || act.What.Detail == "bomb": HiddenCity(at, size, x, y); break;
            case HappeningKind.Base: BurnBase(at, size); break;
            case >= HappeningKind.Triumph: Deed(at, size, x, y); break;
            case HappeningKind.Docks: DockGate(at, size / 1.7f); break;
        }
    }

    // ------------------------------------------------------------ fleets against each other

    /// <summary>One warship of a battle: its kind, its place beside the middle, its length, and when it dies if its side loses.</summary>
    readonly record struct Rank(ShipKind Kind, float X, float Y, float Near, float Long, float Dies);
    static readonly Rank[] strike =
    [
        new(ShipKind.Dreadnought, -245, -62, 0, 250, 1.95f), new(ShipKind.Destroyer, -165, 48, 60, 132, 1.25f), new(ShipKind.Destroyer, -300, 34, -40, 118, 9), new(ShipKind.Corvette, -140, -138, -20, 58, 1.60f), new(ShipKind.Corvette, -205, -152, 20, 54, 9), new(ShipKind.Torchship, -330, -142, 30, 84, 9), new(ShipKind.Corvette, -110, 92, 70, 56, 1.35f), new(ShipKind.Destroyer, -395, -38, -90, 104, 9),
    ], guard =
    [
        new(ShipKind.Dreadnought, 215, -38, 10, 230, 1.95f), new(ShipKind.Destroyer, 150, 66, 50, 126, 1.10f), new(ShipKind.Destroyer, 275, 62, -30, 108, 1.65f), new(ShipKind.Corvette, 130, -128, -20, 56, 1.40f), new(ShipKind.Corvette, 190, -146, 20, 52, 9), new(ShipKind.Torchship, 300, -124, 20, 80, 9),
    ];

    void SpaceBattle(Vector2 at, bool moon)
    {
        var h = act!.What; float t = actTime, end = act.Turn, fade = MapGeo.Smooth(0, .15f, act.Length - t); var mine = SideColor(h.Attacker); var theirs = SideColor(h.Defender); Paint ours = OwnerPaint(h.Attacker), foes = OwnerPaint(h.Defender); var mid = at + new Vector2(0, moon ? -10 : -70) * tall; float side = mid.X < lens.View.X * .5f ? 1 : -1; mid.X = Math.Clamp(mid.X, 400 * tall, lens.View.X - 400 * tall);
        // The attackers come from the side where there is more room.
        Vector2 Off(Rank s) => new Vector2(s.X * -side, s.Y) * tall; float sway = MathF.Sin((float)clock * .9f) * 3;
        (Vector2 At, float Near, bool Alive) Place(int team, int i)
        {
            var s = (team == 0 ? strike : guard)[i]; bool lost = h.Success == (team == 1); var p = mid + Off(s) + new Vector2(0, sway * (i % 2 * 2 - 1)); float dir = team == 0 ? side : -side, enter = MathF.Pow(1 - Math.Clamp(Part(t, -.08f - i * .02f, .72f + i * .05f), 0, 1), 3);
            if (team == 0) p += new Vector2(side, -.28f) * (720 * tall * enter); else p.X += side * 26 * tall * (1 - MapGeo.Smooth(0, 1, t));
            // The survivors of the losing side turn their engines up and leave.
            if (lost && s.Dies > 8 && t > end - .2f) { float go = t - end + .2f; p += new Vector2(dir, -.35f) * (260 * go * go * tall); }
            else if (!lost) p.X -= dir * 34 * tall * MapGeo.Smooth(end - .1f, end + .9f, t);
            return (p, s.Near, !lost || t < s.Dies);
        }
        for (int team = 0; team < 2; team++)
        {
            var ships = team == 0 ? strike : guard; var tint = team == 0 ? ours : foes; bool lost = h.Success == (team == 1); float dir = team == 0 ? -side : side;
            for (int i = 0; i < ships.Length; i++)
            {
                var s = ships[i]; var (p, near, alive) = Place(team, i); var ahead = new Vector3(dir, -.05f + .05f * (i % 3), .30f - .10f * (i % 2)); var up = new Vector3(0, .92f, .40f); float grown = team == 0 ? 1 : MapGeo.Smooth(0, .22f, t), power = team == 0 ? Mathf.Lerp(2, .5f, MapGeo.Smooth(.3f, .9f, t)) : .5f, length = Long(s.Long) * grown * fade;
                if (lost && s.Dies > 8 && t > end - .2f) { float back = MapGeo.Smooth(end - .2f, end + .3f, t); ahead = ahead.Rotated(Vector3.Up, MathF.PI * back * .8f); power = 2; }
                if (lost && s.Dies < 8 && t > s.Dies - .45f)
                {
                    // A dying ship rolls over, breaks into flame from end to end, and leaves a cloud of glowing wreckage.
                    float k = Part(t, s.Dies - .45f, .45f); ahead = ahead.Rotated(new Vector3(.3f, 0, 1).Normalized(), -dir * .22f * k * k); up = up.Rotated(ahead.Normalized(), .7f * k * k); power = .5f * (1 - Math.Min(k, 1)); var hull = new Vector2(ahead.X, -ahead.Y).Normalized() * s.Long * tall;
                    for (int b = 0; b < 6; b++) { float when = s.Dies - .40f + b * .085f, life = Part(t, when, .62f); if (life is > 0 and < 1) fleet!.Light(Fleet.Glow.Blast, Spot(p + hull * (Dice(i, b) - .5f) * .8f, near + 16), Spot(p + hull * (Dice(i, b) - .5f) * .8f, near + 16), Long(s.Long * (.12f + .12f * Dice(b, i))), Flame, life, b + i * 7); }
                    float boom = Part(t, s.Dies - .02f, .95f); if (boom is > 0 and < 1) { var c = Spot(p, near + 26); fleet!.Light(Fleet.Glow.Blast, c, c, Long(s.Long * .62f), new(1, .56f, .22f), boom, i + 3); fleet.Light(Fleet.Glow.Star, c, c, Long(s.Long * 1.5f), new Color(1, .72f, .42f, 0) * (MathF.Pow(1 - boom, 5) * 1.6f)); }
                    for (int d = 0; d < 16; d++)
                    {
                        float fly = Part(t, s.Dies - .05f, 1.3f); if (fly is <= 0 or >= 1) break; var way = Vector2.FromAngle(Dice(d, i + 9) * MathF.Tau) * s.Long * (.25f + .9f * Dice(d, i)) * tall; float ease = 1 - (1 - fly) * (1 - fly); var a = p + hull * (Dice(d) - .5f) * .5f + way * ease;
                        fleet!.Light(Fleet.Glow.Beam, Spot(a, near), Spot(a - way * .10f * (1 - fly), near), Long(1.6f + 2 * Dice(d, 4)), new Color(1, .45f, .14f, 0) * ((1 - fly) * 1.3f));
                    }
                }
                if (alive || t < s.Dies) fleet!.Ship(s.Kind, Spot(p, near), ahead, up, length, tint, power);
            }
        }
        // Guns. Heavy beams cut from ship to ship, and swarms of slower shots fill the space between them.
        for (int n = 0; n < 150; n++)
        {
            float when = .42f + 2.0f * Dice(n, 1); int team = n % 2; bool lost = h.Success == (team == 1); if (when > act.Length - .3f || lost && when > end - .25f || t < when) continue; bool heavy = n % 7 == 0; float life = Part(t, when, heavy ? .20f : .34f); var a = Place(team, (int)(Dice(n, 2) * (team == 0 ? strike : guard).Length)); var b = Place(1 - team, (int)(Dice(n, 3) * (team == 0 ? guard : strike).Length)); if (!a.Alive || !b.Alive) continue;
            var miss = new Vector2(Dice(n, 4) - .5f, Dice(n, 5) - .5f); Vector2 from = a.At + new Vector2((Dice(n, 6) - .5f) * 90, 0) * tall, to = b.At + miss * new Vector2(120, 34) * tall; var c = (team == 0 ? mine : theirs).SrgbToLinear(); var hot = c.Lerp(Colors.White, .25f).Alpha(0);
            if (life < 1)
            {
                if (heavy) fleet!.Light(Fleet.Glow.Beam, Spot(from, a.Near + 8), Spot(to, b.Near + 8), Long(5.5f * (1 - life)), hot * (2.2f * (1 - life * life)));
                else { float head = life, tail = Math.Max(0, head - .16f); fleet!.Light(Fleet.Glow.Beam, Spot(from.Lerp(to, tail), a.Near), Spot(from.Lerp(to, head), b.Near), Long(2.2f), hot * 1.5f); }
            }
            float hit = Part(t, when + (heavy ? .03f : .34f), .30f); if (hit is > 0 and < 1) { var q = Spot(to, b.Near + 14); if (heavy) fleet!.Light(Fleet.Glow.Blast, q, q, Long(24), Flame, hit, n); fleet!.Light(Fleet.Glow.Star, q, q, Long(heavy ? 34 : 13), new Color(1, .70f, .40f, 0) * (1.3f * (1 - hit))); }
        }
        // Fighters weave through all of it.
        for (int n = 0; n < 22; n++)
        {
            float a = Dice(n, 21) * MathF.Tau, w = 1.5f + 1.3f * Dice(n, 22), rx = 110 + 170 * Dice(n, 23), ry = 40 + 70 * Dice(n, 24), near = 90 * Dice(n, 25) - 20; bool lost = h.Success == (n % 2 == 1); if (t < .35f + .3f * Dice(n) || lost && t > end - .5f + Dice(n, 26)) continue;
            Vector2 On(float s) => mid + new Vector2(MathF.Cos(a + w * s) * rx, MathF.Sin(a * 1.7f + w * 1.31f * s) * ry - 20) * tall; var p = On(t); var q = On(t + .02f); var fly = q - p; fleet!.Ship(ShipKind.Ripwing, Spot(p, near), new Vector3(fly.X, -fly.Y, .2f * fly.Length()), new Vector3(0, .8f, .6f), Long(15) * fade, n % 2 == 0 ? ours : foes, 1);
            fleet.Light(Fleet.Glow.Jet, Spot(p, near), Spot(On(t - .16f), near), Long(2.6f), new Color(.45f, .7f, 1, 0) * .8f * fade, 0, n);
        }
    }

    // ------------------------------------------------------------ the Iron Rain

    static readonly Rank[] armada =
    [
        new(ShipKind.Moonbreaker, -215, 0, 140, 430, 0), new(ShipKind.Dreadnought, 265, -34, 20, 270, 0), new(ShipKind.Destroyer, 60, 26, 90, 150, 0), new(ShipKind.Destroyer, -455, -30, 0, 140, 0), new(ShipKind.Destroyer, 480, 14, 60, 146, 0), new(ShipKind.Corvette, 130, -66, -60, 62, 0), new(ShipKind.Corvette, -50, -70, -80, 58, 0), new(ShipKind.Torchship, 610, -52, -40, 90, 0),
    ];
    /// <summary>Where a ship of the invasion stands at a time. They come in over the horizon and then hold their line.</summary>
    Vector2 Deck(int i, float t, Vector2 at)
    {
        var s = armada[i]; float top = Math.Max(at.Y - 385 * tall, 150 * tall), come = MathF.Pow(1 - Math.Clamp(Part(t, -.25f, 1.25f + i * .06f), 0, 1), 2); return new(at.X + (s.X + 420 * come + 16 * t) * tall, top + (s.Y - 90 * come) * tall);
    }

    /// <summary>The sky full of falling fire: warships stand in orbit, thousands leave their bellies, catch fire in the air and come down on the province.</summary>
    void IronRain(Vector2 at, float size, bool moon)
    {
        var h = act!.What; float t = actTime, gone = MapGeo.Smooth(0, .35f, act.Length - t); var mine = OwnerPaint(h.Attacker); var theirs = SideColor(h.Defender).SrgbToLinear().Lerp(Colors.White, .2f).Alpha(0); float ground = field; const float high = 230;
        // The air glows where they come through.
        float burn = MapGeo.Smooth(.7f, 1.9f, t) * gone; if (!moon) for (int i = 0; i < 5; i++) { var c = Spot(at + new Vector2((i - 2) * 130, -175 - 30 * (i % 2)) * tall, high * .5f); fleet!.Light(Fleet.Glow.Star, c, c, Long(230), new Color(1, .30f, .07f, 0) * (.13f * burn * (.85f + .15f * MathF.Sin(t * 9 + i * 2)))); }
        for (int i = 0; i < armada.Length; i++)
        {
            var s = armada[i]; var p = Deck(i, t, at); float power = Mathf.Lerp(1.8f, .45f, MapGeo.Smooth(.2f, 1.1f, t)); fleet!.Ship(s.Kind, Spot(p, high + s.Near), new Vector3(-.95f, -.07f, .30f), new Vector3(0, .95f, .32f), Long(s.Long) * (.4f + .6f * gone), mine, power);
            // Light in the open bays while the tubes fire.
            float open = MapGeo.Smooth(.35f, .6f, t) * MapGeo.Smooth(2.9f, 2.5f, t); if (open > 0) for (int k = 0; k < 4; k++) { var q = Spot(p + new Vector2((k - 1.5f) * s.Long * .15f, s.Long * .055f) * tall, high + s.Near + 12); float beat = .5f + .5f * MathF.Sin(t * (31 + k * 3) + i * 5 + k * 2); fleet.Light(Fleet.Glow.Star, q, q, Long(s.Long * .075f), new Color(1, .74f, .45f, 0) * (open * (.35f + .9f * beat * beat))); }
        }
        foreach (var d in drops)
        {
            Vector2 to = at + d.Spot * size * .42f; if (!moon && !Project(d.Lat, d.Lon, 0, out to, out _)) continue; int ship = d.Seed % armada.Length; if (d.Seed % 3 == 0) ship = 0; float leave = d.At - d.Fall, g = Part(t, leave, d.Fall); if (g <= 0) continue; float hit = Part(t, d.At, .5f + .25f * d.Size), near = high + armada[ship].Near;
            var from = Deck(ship, leave, at) + new Vector2((Dice(d.Seed, 1) - .5f) * armada[ship].Long * .75f, armada[ship].Long * .05f) * tall; var bend = new Vector2((Dice(d.Seed, 2) - .5f) * 130, 0) * tall;
            Vector2 On(float u) { float e = u * u * (1.55f - .55f * u); return from.Lerp(to, e) + bend * MathF.Sin(MathF.PI * e); } float Near(float u) => near * (1 - u * u);
            if (g < 1)
            {
                // First a cold spark that drops out of the ship, then a torch.
                var p = On(g); float heat = moon ? .25f : MapGeo.Smooth(.30f, .55f, g), tail = Math.Max(0, g - .05f - .15f * heat); var a = Spot(On(tail), Near(tail)); var b = Spot(p, Near(g)); var tint = new Color(.55f, .75f, 1, 0).Lerp(Ember.Alpha(0), heat); fleet!.Light(Fleet.Glow.Fire, a, b, Long(2.2f + (3 + 6.5f * d.Size) * heat), tint * (.75f + .55f * d.Size * heat), 0, d.Seed);
                if (g < .5f || d.Size > 1.1f) { var ahead = Spot(On(Math.Min(g + .02f, 1)), Near(Math.Min(g + .02f, 1))) - b; if (ahead != default) fleet.Ship(d.Seed % 4 == 0 ? ShipKind.Droppod : ShipKind.Starshell, b, ahead, Vector3.Back, Long(d.Size > 1.1f ? 15 : 9), mine, 0); }
            }
            else
            {
                if (hit < 1) { var c = Spot(to - new Vector2(0, 4 + 9 * d.Size) * tall, 6); fleet!.Light(Fleet.Glow.Blast, c, c, Long(9 + 21 * d.Size), Flame, hit, d.Seed); if (hit < .3f) fleet.Light(Fleet.Glow.Star, c, c, Long(26 + 40 * d.Size), new Color(1, .62f, .30f, 0) * (1.5f * (1 - hit / .3f))); }
                var e = Spot(to, 3); fleet!.Light(Fleet.Glow.Star, e, e, Long(5 + 6 * d.Size), new Color(1, .33f, .07f, 0) * (.8f * gone * (.7f + .3f * MathF.Sin(t * 11 + d.Seed))));
                if (d.Seed % 9 == 0) { float up = Part(t, d.At, 1.9f); if (up < 1) { var c = to - new Vector2(-10 * up, 14 + 46 * up) * tall; fleet.Light(Fleet.Glow.Smoke, Spot(c, 12), Spot(c, 12), Long(16 + 34 * up), Dust * gone, up, d.Seed); } }
            }
        }
        // The defenders shoot back into the sky.
        for (int n = 0; n < 90; n++)
        {
            float when = .75f + 2.1f * Dice(n, 31), life = Part(t, when, .42f); if (life is <= 0 or >= 1 || h.Success && when > act.Turn - .1f) continue; var a = at + new Vector2((Dice(n % 9, 32) - .5f) * size * .9f, (Dice(n % 9, 33) - .5f) * size * .35f); var to = at + new Vector2((Dice(n, 34) - .5f) * 900, -300 - 160 * Dice(n, 35)) * tall; float tail = Math.Max(0, life - .10f);
            fleet!.Light(Fleet.Glow.Beam, Spot(a.Lerp(to, tail), high * tail), Spot(a.Lerp(to, life), high * life), Long(2.1f), theirs * (1.5f * (1 - life * .6f)));
            if (n % 6 == 0 && life > .85f) { var c = Spot(to, high); fleet.Light(Fleet.Glow.Star, c, c, Long(22), new Color(1, .7f, .4f, 0)); }
        }
        // Some fall so close to the player that the armor can be seen inside its fire.
        for (int n = 0; n < 9; n++)
        {
            float g = Part(t, .95f + n * .24f, .62f); if (g is <= 0 or >= 1) continue; bool left = n % 2 == 0; var from = new Vector2(lens.View.X * (left ? .10f + .22f * Dice(n, 41) : .66f + .24f * Dice(n, 41)), -90 * tall); var to = from + new Vector2((left ? 1 : -1) * (150 + 130 * Dice(n, 42)) * tall, lens.View.Y + 220 * tall); float e = g * (.55f + .45f * g); var p = from.Lerp(to, e); var b = Spot(p, 620); float px = 62 + 44 * Dice(n, 43); var way = (to - from).Normalized(); var ahead = new Vector3(way.X, -way.Y, -.35f);
            fleet!.Ship(n % 4 == 3 ? ShipKind.Droppod : ShipKind.Starshell, b, ahead, new Vector3(left ? -.5f : .5f, .2f, 1), Units(px * tall, -b.Z), mine, 0); fleet.Light(Fleet.Glow.Fire, Spot(p - way * px * 5.2f * tall, 560), Spot(p + way * px * .22f * tall, 612), Units(px * .66f * tall, -b.Z), (moon ? new Color(.16f, .22f, .32f, 0) : new Color(1, .40f, .10f, 0)) * .95f, 0, n);
        }
    }

    // ------------------------------------------------------------ on the ground

    /// <summary>Gunships sweep over the columns, shells fall between them, and smoke stays behind.</summary>
    void GroundBattle(Vector2 at, float size, Vector2 x, Vector2 y)
    {
        var h = act!.What; float t = actTime, gone = MapGeo.Smooth(0, .25f, act.Length - t); var mine = SideColor(h.Attacker); var theirs = SideColor(h.Defender); Vector2 On(int n, float far) { float a = Dice(n, 51) * MathF.Tau, r = MathF.Sqrt(Dice(n, 52)) * far * size; return at + x * (MathF.Cos(a) * r) + y * (MathF.Sin(a) * r); }
        for (int n = 0; n < 26; n++)
        {
            float when = .40f + .95f * Dice(n, 53), life = Part(t, when, .45f); var p = On(n, .42f); if (life is > 0 and < 1) { var c = Spot(p - new Vector2(0, 8) * tall, 8); fleet!.Light(Fleet.Glow.Blast, c, c, Long(13 + 17 * Dice(n, 54)), Flame, life, n); if (life < .35f) fleet.Light(Fleet.Glow.Star, c, c, Long(48), new Color(1, .6f, .3f, 0) * (1.2f - life * 3.4f)); }
            float up = Part(t, when + .1f, 1.3f); if (n % 3 == 0 && up is > 0 and < 1) { var c = Spot(p - new Vector2(-8 * up, 10 + 40 * up) * tall, 10); fleet!.Light(Fleet.Glow.Smoke, c, c, Long(14 + 26 * up), Dust * gone, up, n); }
        }
        for (int n = 0; n < 60; n++)
        {
            float when = .30f + 1.0f * Dice(n, 55), life = Part(t, when, .20f); if (life is <= 0 or >= 1) continue; bool ours = n % 2 == 0; Vector2 a = On(n % 11 + 40, .55f), b = On(n + 80, .35f); var c = (ours ? mine : theirs).SrgbToLinear().Lerp(Colors.White, .25f).Alpha(0); fleet!.Light(Fleet.Glow.Beam, Spot(a.Lerp(b, Math.Max(0, life - .3f)), 6), Spot(a.Lerp(b, life), 6), Long(2), c * 1.4f);
        }
        // Two flights of three cross over the field.
        for (int f = 0; f < 2; f++) for (int i = 0; i < 3; i++)
        {
            float g = Part(t, .22f + f * .42f + Math.Abs(i - 1) * .04f, .80f); if (g is <= 0 or >= 1) continue; var way = new Vector2(f == 0 ? 1 : -1, f == 0 ? -.35f : -.22f).Normalized(); var side = new Vector2(-way.Y, way.X); Vector2 Over(float s) => at + way * ((s - .5f) * 900 * tall) + side * ((i - 1) * 44 * tall) + new Vector2(0, -34 + 90 * (s - .5f) * (s - .5f)) * tall;
            var p = Over(g); var q = Over(g + .01f) - p; fleet!.Ship(ShipKind.Ripwing, Spot(p, 60), new Vector3(q.X, -q.Y, .05f), new Vector3(0, .55f, .85f), Long(36), OwnerPaint(h.Attacker), 1.4f);
            for (int k = 0; k < 2; k++) if (g is > .22f and < .52f && (int)(t * 34 + i + k) % 2 == 0) { var hit = On((int)(t * 30) + i * 5 + k, .3f); fleet.Light(Fleet.Glow.Beam, Spot(p + q.Normalized() * 14 * tall, 58), Spot(hit, 6), Long(2), new Color(Bolt, 0) * 1.5f); }
        }
    }

    /// <summary>Fires in the streets, and smoke that rises from them.</summary>
    void Riot(Vector2 at, float size, Vector2 x, Vector2 y, int fires)
    {
        float t = actTime, gone = MapGeo.Smooth(0, .3f, act!.Length - t); bool won = act.What.Success;
        for (int n = 0; n < fires; n++)
        {
            float a = Dice(n, 61) * MathF.Tau, r = MathF.Sqrt(Dice(n, 62)) * size * .40f, when = r / size * 1.5f + .12f * Dice(n, 63), age = t - when; if (age <= 0) continue; var p = at + x * (MathF.Cos(a) * r) + y * (MathF.Sin(a) * r); float hold = gone * MapGeo.Smooth(0, .12f, age) * (won ? 1 : MapGeo.Smooth(1.25f, .7f, t - .2f * Dice(n, 64)));
            float flick = .75f + .25f * MathF.Sin(t * 23 + n * 3); var c = Spot(p, 4); fleet!.Light(Fleet.Glow.Star, c, c, Long(10 + 11 * Dice(n, 65)), new Color(1, .28f, .06f, 0) * (1.1f * hold * flick)); fleet.Light(Fleet.Glow.Fire, Spot(p + new Vector2(0, 3) * tall, 4), Spot(p - new Vector2(0, 15 + 9 * Dice(n, 66)) * tall, 4), Long(5), Ember.Alpha(0) * (.55f * hold * flick), 0, n);
            float up = age / 1.5f; if (n % 3 == 0 && up < 1) { var s = Spot(p - new Vector2(-9 * up, 16 + 44 * up) * tall, 9); fleet.Light(Fleet.Glow.Smoke, s, s, Long(13 + 24 * up), Dust * hold, up, n); }
            float boom = Part(age, .1f, .4f); if (n % 5 == 0 && boom is > 0 and < 1) { var s = Spot(p - new Vector2(0, 7) * tall, 8); fleet.Light(Fleet.Glow.Blast, s, s, Long(20), Flame, boom, n); }
        }
    }
}
