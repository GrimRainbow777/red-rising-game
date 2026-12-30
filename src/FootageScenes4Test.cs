#if DEBUG
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The scenes that Footage4Test can take pictures of: the films of the game, and stages that exist for one picture alone.</summary>
public static class FootageScenes4Test
{
    static readonly Color Crimson = new("8c1f1f"), Steel = new("3f6fa8"), Ivory = new("e9e4d8"), Bronze = new("a8741c");
    public static Reel Make(string key, int region, string[] a) => key switch
    {
        "rain" => new WarReel(new(region, War.Act.Rain, !a.Contains("lost"), Paint.Crimson, Paint.Civil, Crimson, Steel, a.Contains("great"), 3)),
        "space" => new WarReel(new(region, War.Act.Space, !a.Contains("lost"), Paint.Crimson, Paint.Civil, Crimson, Steel, a.Contains("great"), 3)),
        "call" => new WarReel(new(region, War.Act.Call, true, Paint.Crimson, Paint.Civil, Crimson, Steel, a.Contains("great"), 3)),
        "duel" => new DuelFilm(new Fighter("Ser Alba", "A", Paint.Civil, new("d9d2c0")), new Fighter("Ser Noct", "B", Paint.Lune, new("2b2f3a")), Duels.Read(a.Length > 0 ? string.Join(" ", a) : "HLB LLH 101 yield")!),
        "triumph" => new Triumph(region, !a.Contains("shots"), a.Contains("chains"), "", "Sera", Paint.Pearl, Ivory, Bronze, Ui.Mark("society"), ""),
        "rite" => new Rite(region, "", "Sera", Paint.Pearl, Ivory, Bronze, Ui.Mark("society")),
        "boarding" => new Boarding(region, "", Paint.Pearl, Paint.Lune, new("5a6478"), Bronze, Ui.Mark("society"), true, false, ""),
        "mutiny" => new Loudspeaker(region, "", "", "", Paint.Pearl, Paint.Lune, Ivory, Bronze, Ui.Mark("society"), true, false, ""),
        "tubes" => new Tubes(region, Ivory, Bronze, Bronze, Ui.Mark("society")),
        "set" => new StageSet(a[0], region),
        _ => throw new ArgumentException("no reel " + key),
    };
}
#endif
