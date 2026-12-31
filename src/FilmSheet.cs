#if DEBUG
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Pictures of the films for whoever works on them, without a match: godot --path . res://tools/Films.tscn -- SCRIPT. One film per line:
/// NAME REGION won|lost HOUSE FOE FROM TO COUNT OUT.png [DETAIL ..] (COUNT moments between two times on one sheet, or a single one at full size; a * in OUT gives every moment a file of its own, named after its time in hundredths) | quality Low|Medium|High | eye X Y Z X2 Y2 Z2 ANGLE|off (another camera) | forms (what the films so far were made of, and what FilmWarm does not know) | warm (all that FilmWarm does in the simple renderer)
/// NAME is one of those in Make. Houses are named like Augustus, and Minor or Rising work as well.
/// </summary>
public partial class FilmSheet : Control
{
    static Reel Make(string name, int region, bool won, Paint a, Paint b, string detail)
    {
        Color Of(Paint p) => p == Paint.Rising ? Ui.RebelRed : (int)p < 6 ? Ui.Of((HouseId)(int)p) : Ui.Neutral; var cast = new War.Cast(region, War.Act.Space, won, a, b, Of(a), Of(b), detail.Contains("great"), 1); HouseId House(Paint p) => (HouseId)Math.Min((int)p, 5);
        return name switch
        {
            "call" => new WarReel(cast with { Part = War.Act.Call }, "The call", "House Augustus calls an Iron Rain on Agea."), "rain" => new WarReel(cast with { Part = War.Act.Rain }), "space" => new WarReel(cast),
            "rite" => new Rite(region, a.ToString(), detail == "" ? "Valeria" : detail, a, Of(a), Ui.Charge(House(a)), Ui.Mark(House(a))),
            "tubes" => new Tubes(region, Of(a), Props.Plate(a), Ui.Charge(House(a)), Ui.Mark(House(a))),
            "duel" => new DuelFilm(new("Cassia au Augustus", "Augustus", a, Of(a)), new("Marcellus au Bellona", b.ToString(), b, Of(b)), Duels.Read(detail)!),
            "triumph" => new Triumph(region, won, detail.Contains("chains"), a.ToString(), (detail.Contains("man") ? "Marcus" : "Valeria") + " au " + a, a, Of(a), Ui.Charge(House(a)), Ui.Mark(House(a)), "The petals were still falling when somebody on a roof opened fire."),
            "board" => new Boarding(region, a.ToString(), a, b, Of(b), Ui.Charge(House(b)), Ui.Mark(House(b)), won, detail.Contains("ship"), "What the news says about it."),
            "speak" => new Loudspeaker(region, a.ToString(), b.ToString(), "Valeria au " + a, a, b, Of(a), Ui.Charge(House(a)), Ui.Mark(House(a)), won, detail.Contains("ship"), "What the news says about it."),
            _ => throw new ArgumentException(name),
        };
    }
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    public override async void _Ready()
    {
        this.Fill(); AddChild(MapLight.Make()); Settings.Load(GetViewport()); MapArt.Soft = Pageant.Simple; await Frames(2);
        try { foreach (var line in System.IO.File.ReadAllLines(OS.GetCmdlineUserArgs()[0])) await Sheet(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)); } catch (Exception e) { GD.PushError(e.ToString()); } while (Behind.Busy) await Frames(1); GetTree().Quit();
    }
    async Task Sheet(string[] a)
    {
        if (a.Length == 0 || a[0][0] == '#') return; if (a[0] == "forms") { foreach (var (k, v) in FilmWarm.Seen4Test) GD.Print($"form {k}: {v}"); return; } if (a[0] == "warm") { (var soft, MapArt.Soft) = (MapArt.Soft, false); FilmWarm.Up(this); MapArt.Soft = soft; await Frames(2); while (!FilmWarm.Knows((FilmWarm.Kind)7)) await Frames(1); GD.Print($"warm: {FilmWarm.Took4Test.Count} things in {FilmWarm.Took4Test.Sum(x => x.Ms):0} ms"); return; } if (a[0] == "quality") { Settings.Level = Enum.Parse<Quality>(a[1]); return; } float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture); if (a[0] == "eye") { Footage4Test.Eye = a[1] == "off" ? null : (new(F(1), F(2), F(3)), new(F(4), F(5), F(6)), F(7), 0); return; } int n = int.Parse(a[7]); Ui.Accent = Ui.Ink((HouseId)Math.Min((int)Enum.Parse<Paint>(a[3]), 5));
        var reel = Make(a[0], int.Parse(a[1]), a[2] == "won", Enum.Parse<Paint>(a[3]), Enum.Parse<Paint>(a[4]), string.Join(' ', a.Skip(9))); var clock = System.Diagnostics.Stopwatch.StartNew(); while (!reel.Ready()) await Frames(1); GD.Print($"{a[0]}: ready after {clock.Elapsed.TotalSeconds:0.0} s"); clock.Restart(); reel.Begin(this); double made = clock.Elapsed.TotalMilliseconds;
        var veil = new ColorRect { MouseFilter = MouseFilterEnum.Ignore }; this.Add(veil).Fill(); var frame = new FilmFrame(); this.Add(frame).Fill(); Image? all = null; int across = n > 9 ? 4 : n > 4 ? 3 : 2; if (n == 1) across = 1;
        for (int i = 0; i < n; i++)
        {
            float at = n == 1 ? F(5) : Mathf.Lerp(F(5), F(6), i / (n - 1f)); reel.Show(at); FilmWarm.Look4Test(this, a[0], reel.Made); veil.Color = reel.Veil; frame.Show(reel, at, false, 1); await Frames(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var img = GetViewport().GetTexture().GetImage(); img.Convert(Image.Format.Rgb8); if (a[8].Contains('*')) { img.SavePng(a[8].Replace("*", $"{at * 100:0000}")); continue; } if (n > 1 && img.GetWidth() > 640) img.Resize(640, 640 * img.GetHeight() / img.GetWidth(), Image.Interpolation.Lanczos);
            int w = img.GetWidth(), h = img.GetHeight(); all ??= Image.CreateEmpty(w * across, h * ((n + across - 1) / across), false, Image.Format.Rgb8); all.BlitRect(img, new(0, 0, w, h), new(i % across * w, i / across * h));
        }
        GD.Print($"{a[0]}: made in {made:0} ms, {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} triangles, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} draw calls"); all?.SavePng(a[8]); reel.End(); veil.QueueFree(); frame.QueueFree(); await Frames(2);
    }
}
#endif
