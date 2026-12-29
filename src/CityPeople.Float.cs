using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>People where nothing has weight: they fly along ropes, and sit on edges with their legs over the void.</summary>
public sealed partial class CityPeople
{
    /// <summary>People who pull themselves along a rope and back on its other side.</summary>
    public void Rope(Vector3 a, Vector3 b, Zone zone, int count, float speed = 1.6f)
    {
        var side = (b - a).Cross(Vector3.Up).Normalized() * .9f; int path = life.Path([a + side, b + side, b - side, a - side]);
        foreach (var g in Enumerable.Range(0, count).Select(i => (i, Who: Dress(Folk(zone)))).GroupBy(x => x.Who.Figure)) life.Move(g.Key, path, [.. g.Select(x => new Mover((x.i + Rand(0, .8f)) / count, speed * Rand(.8f, 1.1f), x.Who.Paint, Rand(-.4f, .4f), Rand(-.6f, .6f), 1, false, Stance.Flies))], CityLife.Part.People, 420);
    }
    /// <summary>People who sit, each looking one way.</summary>
    public void Seats(IReadOnlyList<(Vector3 At, float Yaw)> seats, Zone zone) { foreach (var g in seats.Select(s => (s, Who: Dress(Folk(zone)))).GroupBy(x => x.Who.Figure)) life.Stand(g.Key, [.. g.Select(x => (x.s.At, x.s.Yaw, x.Who.Paint, Stance.Sits))], CityLife.Part.People); }
}
