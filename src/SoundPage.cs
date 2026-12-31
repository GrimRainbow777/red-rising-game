using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The four volumes, for the page of the title screen and for the menu inside a match.</summary>
public static class Volumes
{
    static readonly (string Bus, string Icon, string Name, string Tip)[] all =
    [
        (Sfx.Master, "sound", "Everything", "The volume of the whole game."),
        (Sfx.Songs, "song", "Music", "The music of the title page, of a match and of the films."),
        (Sfx.Effects, "rain", "Effects", "Battles, films, the HC, and the clicks of the buttons."),
        (Sfx.World, "city", "Ambience", "What you hear in a city and out in space: wind, water, machines and people."),
    ];
    public static void Fill(Container into)
    {
        var col = into.Add(Kit.Col(10));
        foreach (var (bus, icon, name, tip) in all)
        {
            var r = col.Add(Kit.Row(14)).Min(0, 38).Tip(name + "\n" + tip); r.Add(Kit.Icon(icon, 22, bus == Sfx.Master ? Ui.Text : Ui.Dim)); r.Add(Kit.Label(name, 17, Ui.Text)).Min(112);
            var ruler = r.Add(new Ruler { MinValue = 0, MaxValue = 20, FocusMode = Control.FocusModeEnum.All }).Grow().Min(200, 32); ruler.Value = Math.Round(Settings.Volume(bus) * 20); var number = r.Add(Kit.Label("", 19, Ui.Text, Ui.CondBold)).Min(46); number.HorizontalAlignment = HorizontalAlignment.Right; Say();
            // The music and a city can be heard while they change. For the rest a click tells how loud it is now.
            ruler.ValueChanged += v => { Settings.Volume(bus, (float)v / 20); Say(); if (bus is Sfx.Master or Sfx.Effects) Sfx.Play("ui_click", gap: .09f); };
            void Say() => number.Text = ruler.Value <= 0 ? "Off" : $"{ruler.Value * 5:0}";
        }
    }
}

/// <summary>The page of the title screen on which the volumes are set.</summary>
public partial class SoundPage : MenuPage
{
    const int Span = 760;
    public override Rect2 Sky(Vector2 size) { float d = size.Y * 1.5f; return new(Math.Max(size.X * .61f, Left + 860), (size.Y - d) * .40f, d, d); }
    public override void _Ready() { var box = Plate(Frame("Sound", Span), 28); Volumes.Fill(box); }
}
