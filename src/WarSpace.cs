using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// A battle between two fleets above a world, a moon or a station: ripWings and broadsides, then leechCraft that bore into the hulls. Ships are worth more than wrecks, so most of them change their paint instead of blowing up.
/// The attackers come from -x and the defenders from +x, and they meet at the origin. A place that has no ground is the thing they fight for, and stands behind the defenders.
/// </summary>
public partial class War
{
    const float Closer = 2.3f, Bore = 4.3f, Falls = 5.5f;   // the broadsides begin, the leechCraft strike, and the battle is decided
    /// <summary>A ship of the line: its place, the way it leans, and what becomes of it if its side loses. 0: it flees, 1: it is boarded and taken, 2: it breaks up.</summary>
    readonly record struct Hull(ShipKind Kind, Vector3 At, float Roll, int Fate);
    static readonly Hull[] west =
    [
        new(ShipKind.Dreadnought, new(-17, 0, 6), .10f, 1), new(ShipKind.Destroyer, new(-12, -9, -14), -.2f, 2), new(ShipKind.Destroyer, new(-15, 9, -26), .3f, 0), new(ShipKind.Dreadnought, new(-34, 7, -52), 0, 0), new(ShipKind.Corvette, new(-7, 8, 12), .4f, 2), new(ShipKind.Corvette, new(-9, -7, 18), -.4f, 0), new(ShipKind.Destroyer, new(-24, -13, -40), .1f, 1), new(ShipKind.Corvette, new(-10, 5, -44), 0, 0), new(ShipKind.Torchship, new(-20, -12, 2), 0, 0),
    ], east =
    [
        new(ShipKind.Dreadnought, new(17, 1, -6), -.10f, 1), new(ShipKind.Destroyer, new(13, 10, -22), .3f, 1), new(ShipKind.Destroyer, new(12, -10, -10), -.2f, 2), new(ShipKind.Dreadnought, new(36, -6, -60), 0, 0), new(ShipKind.Corvette, new(8, -7, 13), .4f, 2), new(ShipKind.Corvette, new(9, 9, 5), 0, 0), new(ShipKind.Destroyer, new(26, 13, -44), .1f, 0), new(ShipKind.Corvette, new(12, -4, -40), 0, 1),
    ];
    Vector3 noon; bool docks;
    /// <summary>Where leechCraft and soldiers land on the hull of the flagship: the place and the way out of the wall, in units of the model.</summary>
    static (Vector3 At, Vector3 Out)[]? landings;
    static (Vector3 At, Vector3 Out)[] Landings()
    {
        if (landings != null) return landings; var hull = Ships.Of(ShipKind.Dreadnought, 1).GenerateTriangleMesh(); var all = new List<(Vector3, Vector3)>();
        for (int i = 0; i < 90 && all.Count < 60; i++) { var from = new Vector3(.5f, -.045f + .085f * Dice(i, 74), .30f - .40f * Dice(i, 73)); var hit = hull.IntersectRay(from, Vector3.Left); if (hit.Count == 0) continue; var way = hit["normal"].AsVector3(); if (way.X < 0) way = -way; if (way.X > .35f) all.Add((hit["position"].AsVector3(), way)); }
        return landings = [.. all];
    }

    void SpaceStage() { noon = new Vector3(-.50f, .46f, .73f).Normalized(); docks = station != null; Landings(); if (docks) orbit.SetShaderParameter("far_body", default(Vector4)); }

    /// <summary>Where a ship is and where its bow points. They come towards each other, and then slide past side by side.</summary>
    (Vector3 At, Vector3 Ahead, float Roll, float Power) Stands(int team, int i, float s)
    {
        var h = (team == 0 ? west : east)[i]; float dir = team == 0 ? 1 : -1, come = MathF.Pow(1 - Math.Clamp(s / (Closer + .5f), 0, 1), 2.2f); var at = h.At + new Vector3(-dir * 46 * come, 5 * come * MathF.Sin(i * 2f), dir * (26 * come - 2.4f * s + 5)); var ahead = new Vector3(dir * (.9f * MapGeo.Smooth(Closer + .4f, .3f, s) + .10f), .03f * MathF.Sin(i), -dir);
        float roll = h.Roll + dir * (.35f + .25f * Dice(i, team + 5)) * MapGeo.Smooth(Closer - .5f, Bore + .8f, s) * (h.Kind == ShipKind.Dreadnought ? .5f : 1.4f), power = .4f + 1.4f * come; bool lost = cast.Won == (team == 1);
        if (lost && h.Fate == 0) { float go = Math.Max(0, s - Falls + .3f); at += new Vector3(-dir * 5, 1.5f, -dir * 4) * go * go; ahead = ahead.Lerp(new Vector3(-dir, .2f, -dir), MapGeo.Smooth(0, .9f, go)); power += 1.6f * MapGeo.Smooth(0, .3f, go); }
        return (at, ahead.Normalized(), roll, power);
    }
    /// <summary>When a ship of the losing side breaks up or is taken.</summary>
    static float Ends(int i) => Falls - .9f + .28f * (i % 5);

    void SpaceShow()
    {
        // From behind the attackers into the space between the fleets, along the broadsides, and with the leechCraft to the hull that they board.
        var foe = Stands(1, 0, t); var side = foe.At + new Vector3(-3.4f, .8f, 1);
        if (t < Closer) { float u = Ride(t / Closer); Film(Bow(new Vector3(-44, 13, 52), new(-26, 8, 44), new(-9, 3.5f, 40), u), Bow(new Vector3(4, 1, -8), new(6, 0, -10), new(3, 0, -12), u), 46, .12f - .10f * u, .1f); }
        else if (t < Bore) { float u = Ride((t - Closer) / (Bore - Closer)); Film(Bow(new Vector3(-1, -5.5f, 30), new(1.5f, -2, 24), new(0, 3, 19), u), Bow(new Vector3(3, 1.5f, -10), new(1, 1, -12), new(-1, 0, -14), u), 58, -.14f + .22f * u, .5f); }
        else if (t < Falls + .25f) { float u = Ride((t - Bore) / (Falls + .25f - Bore)); Film(Bow(side + new Vector3(-5.5f, 3.6f, 7.5f), side + new Vector3(-4.6f, 2.4f, 5), side + new Vector3(-4.2f, 1.6f, 2.4f), u), side + new Vector3(1.5f, -.1f, -3.5f + 1.5f * u), 50, .10f * u, .35f); }
        else { float u = Ride((t - Falls - .25f) / 1.9f, .6f); Film(Bow(new Vector3(-13, 7, 30), new(-19, 11, 38), new(-24, 14, 45), u), Bow(new Vector3(9, 0, -8), new(7, 0, -12), new(5, 0, -14), u), 48, -.05f, .15f * (1 - u)); }
        var glow = Tone(air); Shine(noon, new(1, .96f, .90f), new Color(glow.X * .20f + .03f, glow.Y * .20f + .03f, glow.Z * .22f + .04f)); Orbit(World0, docks ? 160 : 120, .55f);
        if (station != null) { station.Stand(new Vector3(96, -8, -150), new Basis(Vector3.Right, .35f) * new Basis(Vector3.Up, .5f), 44, noon, 0, 0); }
        for (int team = 0; team < 2; team++) Line(team); Salvos(); Wings(); Boarding();
        Veil = Colors.Black.Alpha(MapGeo.Smooth(.3f, 0, t));
    }
    void Line(int team)
    {
        var all = team == 0 ? west : east; bool lost = cast.Won == (team == 1); var own = team == 0 ? cast.Ours : cast.Foes; var other = team == 0 ? cast.Foes : cast.Ours;
        for (int i = 0; i < all.Length; i++)
        {
            var h = all[i]; var (at, ahead, roll, power) = Stands(team, i, t); float l = Ships.Size(h.Kind), when = Ends(i), age = t - when; int seed = i + team * 20; var kind = i == 0 && team == 0 && cast.Great ? ShipKind.Moonbreaker : h.Kind; float scale = kind == h.Kind ? 1 : .62f;
            if (!lost || h.Fate == 0) { Ship(kind, at, ahead, own, power, scale, roll, seed: seed); if (lost) for (int k = 0; k < 3; k++) Fires(at, ahead, l, seed + k * 7, MapGeo.Smooth(Closer + 1, Falls, t)); continue; }
            if (h.Fate == 1)
            {
                // Its lights go out from bow to stern. Then the captors light it again, and it wears their colors.
                float dark = MapGeo.Smooth(when - .5f, when, t), again = MapGeo.Smooth(when + .45f, when + 1.0f, t), flick = dark > 0 && dark < 1 && (int)(t * 22) % 2 == 0 ? .4f : 1; Ship(h.Kind, at, ahead, own, power * (1 - dark) + .5f * again, 1, roll + .10f * dark, Math.Max((1 - dark) * flick, again), seed, other, MapGeo.Smooth(when + .35f, when + 1.5f, t)); Fires(at, ahead, l, seed, MapGeo.Smooth(Closer + .8f, Bore, t) * (1 - .7f * again)); continue;
            }
            // Fire runs along the hull, then it breaks in two.
            if (age < -.8f) { Ship(h.Kind, at, ahead, own, power, 1, roll, seed: seed); continue; }
            float part = Math.Max(age, 0); if (part < 1.5f) { var up = Vector3.Up; Ship(h.Kind, at + (up * -1.2f - ahead * .6f) * part, ahead.Rotated(ahead.Cross(up).Normalized(), -.30f * part), own, 0, 1 - .12f * part, roll + part * .9f, .25f * (1 - Math.Min(part * 2, 1)), seed); }
            for (int k = 0; k < 8; k++) Blast(at + ahead * ((Dice(seed, k + 3) - .5f) * l * .85f) + Dice3(seed, k + 60) * (l * .05f), l * (.09f + .10f * Dice(k, seed)), t - when + .75f - k * .11f, seed + k, .8f);
            Blast(at, l * .52f, age, seed, 1.5f); if (age is > 0 and < .5f) Spot(at, l * 2.2f, new Color(1, .74f, .46f, 0) * (1.7f * MathF.Pow(1 - age / .5f, 2)));
            if (age > 0) for (int k = 0; k < (low ? 9 : 26); k++) { float fly = age / 2.4f; if (fly >= 1) break; var way = Dice3(k * 7 + seed, 64); var p = at + way * (l * 1.1f * (1 - (1 - fly) * (1 - fly))); Glow(Fleet.Glow.Beam, p, p - way * (l * .10f * (1 - fly)), l * .010f, new Color(1, .46f, .15f, 0) * (1.5f * (1 - fly))); }
        }
    }
    /// <summary>Fires that show through holes in a hull.</summary>
    void Fires(Vector3 at, Vector3 ahead, float l, int seed, float amount) { if (amount <= 0) return; for (int k = 0; k < 4; k++) { var p = at + ahead * ((Dice(seed, k + 31) - .5f) * l * .7f) + new Vector3((Dice(seed, k + 35) - .5f) * l * .10f, l * .035f, 0); Spot(p, l * .055f, new Color(1, .40f, .10f, 0) * (amount * (.7f + .3f * MathF.Sin(t * 15 + k + seed)))); } }

    /// <summary>The guns. Whole decks fire one after the other, and the shields of the ships shimmer where they are hit.</summary>
    void Salvos()
    {
        int n = low ? 130 : 420; for (int i = 0; i < n; i++)
        {
            int team = i % 2, from = i % 4 < 2 ? 0 : (int)(Dice(i, 41) * (team == 0 ? west : east).Length), to = i % 5 < 2 ? 0 : (int)(Dice(i, 42) * (team == 0 ? east : west).Length); float when = .9f + 5.4f * MathF.Pow(Dice(i, 43), .85f), life = (t - when) / .34f; if (life is <= 0 or > 2.4f || when > Falls + (cast.Won == (team == 0) ? .8f : -.5f)) continue;
            var a = Stands(team, from, when); var b = Stands(1 - team, to, when + .3f); float la = Ships.Size((team == 0 ? west : east)[from].Kind), lb = Ships.Size((team == 0 ? east : west)[to].Kind); float dir = team == 0 ? 1 : -1; bool heavy = i % 11 == 0;
            var muzzle = a.At + a.Ahead * ((Dice(i, 44) - .5f) * la * .75f) + new Vector3(dir * la * .055f, (Dice(i, 45) - .4f) * la * .06f, 0); var hit = b.At + b.Ahead * ((Dice(i, 46) - .5f) * lb * .8f) + new Vector3(-dir * lb * .065f, (Dice(i, 47) - .4f) * lb * .08f, 0); var tint = Bright(team == 0 ? cast.Mine : cast.Theirs, .3f);
            if (life < .3f) Spot(muzzle, .9f, new Color(1, .80f, .55f, 0) * (1.5f * (1 - life / .3f))); if (heavy) { if (life < 1) Glow(Fleet.Glow.Beam, muzzle, hit, .34f * (1 - life), tint * (2.4f * (1 - life * life))); } else Shot(muzzle, hit, life, .10f, .10f, tint * 2.2f);
            float strike = (life - (heavy ? .1f : 1)) * .34f; if (strike <= 0) continue; bool wall = when < Bore && i % 3 != 0; if (wall && strike < .45f) Glow(Fleet.Glow.Star, hit - new Vector3(dir, 0, 0), hit - new Vector3(dir, 0, 0), (1.4f + 5 * strike) * (heavy ? 1.8f : 1), new Color(.32f, .66f, 1, 0) * (.9f * (1 - strike / .45f))); else if (!wall) Blast(hit, heavy ? 1.9f : .85f, strike, i, .6f);
        }
        for (int i = 0; i < (low ? 16 : 60); i++) { float life = Part(t, 1.2f + 4.6f * Dice(i, 51), .9f); Burstlet(new((Dice(i, 52) - .5f) * 30, (Dice(i, 53) - .5f) * 22, 20 - 60 * Dice(i, 54)), .7f + .9f * Dice(i, 55), life, i); }
    }
    /// <summary>RipWings chase each other through the space between the lines.</summary>
    void Wings()
    {
        int n = low ? 26 : 90; for (int i = 0; i < n; i++)
        {
            bool ours = i % 2 == 0; if (cast.Won != ours && t > Falls - .8f + 1.2f * Dice(i, 61)) { Blast(Path0(i, Falls - .8f + 1.2f * Dice(i, 61)), .8f, t - (Falls - .8f + 1.2f * Dice(i, 61)), i, .6f); continue; }
            var p = Path0(i, t); var q = Path0(i, t + .03f); Ship(ShipKind.Ripwing, p, q - p, ours ? cast.Ours : cast.Foes, 1.5f, 2.0f, MathF.Sin(t * 2 + i), seed: i); Glow(Fleet.Glow.Jet, p, Path0(i, t - .10f), .16f, new Color(.45f, .7f, 1, 0) * .8f, 0, i); if ((int)(t * 9 + i * 3) % 7 == 0) Shot(p, p + (q - p).Normalized() * 9, t * 9 % 1, .4f, .05f, Bright(ours ? cast.Mine : cast.Theirs) * 2);
        }
        Vector3 Path0(int i, float s)
        {
            float a = Dice(i / 2, 62) * MathF.Tau, w = .9f + .8f * Dice(i / 2, 63), late = i % 2 * .22f, k = s - late, come = MathF.Pow(1 - Math.Clamp(s / 2.4f, 0, 1), 2); var mid = new Vector3((Dice(i / 2, 64) - .5f) * 20, (Dice(i / 2, 65) - .5f) * 16, 14 - 46 * Dice(i / 2, 66));
            return mid + new Vector3(MathF.Sin(a + w * k) * 9 + (i % 2 == 0 ? -1 : 1) * 42 * come, MathF.Sin(a * 1.7f + w * 1.4f * k) * 5, MathF.Cos(a + w * k) * 12);
        }
    }
    /// <summary>LeechCraft cross over to the flagship that the camera follows, clamp down on its flank and burn their way in with a ring of molten metal. If the attack fails, most of them never arrive.</summary>
    void Boarding()
    {
        int n = low ? 12 : 24; var big = Stands(1, 0, t); var spots = Landings(); if (spots.Length == 0) return; var above = Vector3.Up.Rotated(big.Ahead, big.Roll); var frame = new Basis(above.Cross(-big.Ahead).Normalized(), above, -big.Ahead); const float hull = 40; for (int i = 0; i < n; i++)
        {
            float land = Bore + .05f + .9f * Dice(i, 71), dies = !cast.Won && i % 3 != 0 ? land - .15f - .45f * Dice(i, 72) : 99; float g = Part(t, land - 1.7f, 1.7f); if (g <= 0) continue; var (place, wall) = spots[i % spots.Length]; var spot = frame * place * hull; var way0 = frame * wall;
            Vector3 On(float s) => (new Vector3(-13 - 6 * Dice(i, 75), -3 + 7 * Dice(i, 76), 10 - 14 * Dice(i, 77)) + new Vector3(0, MathF.Sin(s * 5 + i) * .8f * (1 - s), 0)).Lerp(big.At + spot, 1 - MathF.Pow(1 - s, 1.7f)); if (t > dies) { Blast(On(Part(dies, land - 1.7f, 1.7f)), .75f, t - dies, i, .7f); continue; }
            if (g < 1) { var p = On(g); Ship(ShipKind.Leechcraft, p, On(g + .01f) - p, cast.Ours, 1.3f, 2.3f, seed: i); continue; }
            float burn = t - land; var at = big.At + spot; Ship(ShipKind.Leechcraft, at + way0 * .38f, -way0, cast.Ours, .1f, 2.3f, seed: i); float hot = MapGeo.Smooth(0, .25f, burn) * MapGeo.Smooth(2.2f, 1.0f, burn); Spot(at, 1.25f, new Color(1, .46f, .12f, 0) * (1.6f * hot));
            for (int k = 0; k < (low ? 4 : 10); k++) { float life = (t * 2.6f + Dice(i, k + 80)) % 1; var way = (way0 * (.4f + Dice(k, i)) + Dice3(k, i + 9)).Normalized(); Glow(Fleet.Glow.Beam, at + way * (.3f + 1.0f * life), at + way * (.36f + 1.2f * life), .018f, new Color(1, .56f, .20f, 0) * (2 * hot * (1 - life))); }
        }
        // Soldiers cross the last stretch on their own.
        for (int i = 0; i < (low ? 14 : 44); i++) { float g = Part(t, Bore - .3f + 1.0f * Dice(i, 91), 1.2f); if (g is <= 0 or >= 1) continue; var to = big.At + frame * spots[(i * 7 + 3) % spots.Length].At * hull; var from = to + new Vector3(-9 - 3 * Dice(i, 94), 3 * Dice(i, 95) - 1, 5 * Dice(i, 96)); var p = from.Lerp(to, g); Ship(ShipKind.Starshell, p, to - from, cast.Ours, 0, 2.2f, seed: i); Glow(Fleet.Glow.Jet, p, p - (to - from).Normalized() * .7f, .05f, new Color(.5f, .75f, 1, 0) * 1.4f, 0, i); }
    }
}
