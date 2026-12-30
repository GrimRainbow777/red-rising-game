#if DEBUG
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The scenes that Footage4Test can take pictures of: the films of the game, and stages that exist for one picture alone.</summary>
public static class FootageScenes4Test
{
    static readonly Color Crimson = new("8c1f1f"), Steel = new("3f6fa8");
    public static Reel Make(string key, int region, string[] a) => key switch
    {
        "rain" => new WarReel(new(region, War.Act.Rain, !a.Contains("lost"), Paint.Crimson, Paint.Civil, Crimson, Steel, a.Contains("great"), 3)),
        "space" => new WarReel(new(region, War.Act.Space, !a.Contains("lost"), Paint.Crimson, Paint.Civil, Crimson, Steel, a.Contains("great"), 3)),
        "call" => new WarReel(new(region, War.Act.Call, true, Paint.Crimson, Paint.Civil, Crimson, Steel, a.Contains("great"), 3)),
        _ => throw new ArgumentException("no reel " + key),
    };
}
#endif
