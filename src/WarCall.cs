using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The call before an Iron Rain: the fleet lies in long lines over the world that it will fall on, and whoever wants a name comes in a ship of their own, in whatever colors they have.
/// </summary>
public partial class War
{
    static readonly Paint[] guests = [Paint.Minor, Paint.Pearl, Paint.Civil, Paint.Crimson, Paint.Minor, Paint.Trade];
    void CallShow()
    {
        var flag = cast.Great ? ShipKind.Moonbreaker : ShipKind.Dreadnought; float k = Ships.Size(flag) / 40, u = Ride(t / 5.4f, .4f); docks = false;
        Film(Bow(new Vector3(-30, 9, 34), new(-22, 5, 22), new(-15, 2.5f, 9), u) * k, Bow(new Vector3(6, -3, -30), new(8, -5, -34), new(12, -8, -40), u) * k, 50, .08f - .10f * u, .05f);
        var glow = Tone(air); /* The sun stands behind the camera, on the side of the ships that it sees: from ahead it left the ships and the world as dark shapes. */ Shine(new Vector3(-.66f, .52f, .10f), new(1.15f, 1.08f, .98f), new Color(glow.X * .34f + .05f, glow.Y * .34f + .05f, glow.Z * .36f + .07f)); Orbit(World0, 150, .5f);
        Ship(flag, new Vector3(2, 0, -26) * k, Sail, cast.Ours, .3f, seed: 1); for (int i = 0; i < 22; i++)
        {
            int row = i / 2; float side = i % 2 * 2 - 1; var at = new Vector3(2 + side * (15 + 13 * (row % 3)) * k, -3 - 5 * (row % 4) + 9 * Dice(i, 202), (-6 - row * 26 - 12 * Dice(i, 201)) * Math.Max(1, k * .7f)); var kind = i % 5 == 2 ? ShipKind.Dreadnought : i % 3 == 1 ? ShipKind.Corvette : ShipKind.Destroyer; Ship(kind, at, Sail, cast.Ours, .3f, seed: i + 3);
        }
        // The volunteers. They come from behind and slow down when they reach the line.
        int n = low ? 40 : 110; for (int i = 0; i < n; i++)
        {
            float late = 3.4f * Dice(i, 211), g = (t + 1.6f - late) / (3.0f + 1.4f * Dice(i, 212)); if (g <= 0) continue; float e = 1 - MathF.Pow(1 - Math.Min(g, 1), 2.2f), lane = Dice(i, 213) * 2 - 1; var kind = (i % 7) switch { 0 => ShipKind.Corvette, 1 => ShipKind.Racer, 2 or 3 => ShipKind.Yacht, 4 => ShipKind.Shuttle, 5 => ShipKind.Torchship, _ => ShipKind.Assault };
            Vector3 On(float s) => Bow(new Vector3(lane * 60 - 20, 16 + 16 * Dice(i, 214), 95), new(lane * 30, 4 + 14 * (Dice(i, 215) - .3f), 30), new(lane * 26, -11 + 20 * Dice(i, 216), -14 - 120 * Dice(i, 217)), s) * k; var p = On(e); var d = On(Math.Min(1, e + .02f)) - On(Math.Max(0, e - .02f)); d = d.Lerp(Sail, .15f + .5f * e);
            Ship(kind, p, d, guests[i % guests.Length], .3f + 1.5f * (1 - e), kind is ShipKind.Yacht or ShipKind.Racer ? 1.5f : 1.1f, lane * .3f * (1 - e), seed: i); if (e < .97f && Ships.Size(kind) < 2) Glow(Fleet.Glow.Jet, p, On(Math.Max(0, e - .05f)), .10f, new Color(.45f, .7f, 1, 0) * (.9f * (1 - e)), 0, i);
        }
        Veil = Colors.Black.Alpha(MapGeo.Smooth(.5f, 0, t));
    }
}
