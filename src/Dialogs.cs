using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The questions and announcements that stop the game until they are answered.</summary>
public static class Dialogs
{
    /// <summary>Between two people at one computer: hides everything until the next one is sitting down.</summary>
    public static void Handover(GameScreen g, int seat, Action ready)
    {
        // This player's own screen still lies underneath. The picture shows the seat everybody wants, because it gives nothing away.
        var v = g.Match.View(seat); var tone = Ui.Accent = Ui.Ink(v.Me.Id); var c = g.Dialog(700, solid: true); c.Bare(); c.AddThemeConstantOverride("separation", 0);
        var badge = c.Add(Kit.Badge(v.Me.Id, 168)); badge.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; c.Add(Kit.Gap(18));
        // The lights of the city stay beside the words.
        var throne = Scene.Over(v.Throne, Scene.Eclipse); g.Backdrop(new Vista(throne with { Lat = throne.Lat + 9, Lon = throne.Lon - 30, Dawn = 1, Lamps = 2.6f, Wash = new(tone, .3f), Radius = 900 }).Behind(badge, c.GetParent<Control>()));
        c.Add(Kit.Label("The screen belongs to", 20, tone, Ui.Semi).Centred().Shadowed()); c.Add(Kit.Label("House " + Lore.Of(v.Me.Id).Name, 60, Ui.Text, Ui.Title).Centred().Shadowed());
        c.Add(Kit.Gap(6)); c.Add(Kit.Label($"Turn {v.Turn} of {v.Turns}. Everyone else, find something to look at that is not this.", 19, Ui.Text).Centred().Shadowed()); c.Add(Kit.Gap(34));
        // No key for this one: the Enter that ended the last turn must not open the next player's screen as well.
        var go = c.Add(Kit.Button("Ready", ready, look: Look.Primary)).Min(220, 52); go.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; go.AddThemeFontSizeOverride("font_size", 20);
    }
    /// <summary>Tells the people at the table that one of them has lost the last province. It holds nothing that the news does not tell everyone.</summary>
    public static void Fallen(GameScreen g, int seat, Action then)
    {
        var v = g.Match.View(seat); var tone = Ui.Accent = Ui.Ink(v.Me.Id); var c = g.Dialog(760, solid: true); c.Bare(); c.AddThemeConstantOverride("separation", 0);
        var badge = c.Add(Kit.Badge(v.Me.Id, 132)); badge.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; c.Add(Kit.Gap(18));
        var throne = Scene.Over(v.Throne, Scene.Eclipse); g.Backdrop(new Vista(throne with { Lat = throne.Lat + 9, Lon = throne.Lon - 30, Dawn = .35f, Wash = new(tone, .3f), Radius = 900 }).Behind(badge, c.GetParent<Control>()));
        c.Add(Kit.Label($"Turn {v.Turn} of {v.Turns}", 20, tone, Ui.Semi).Centred().Shadowed()); c.Add(Kit.Label($"House {Lore.Of(v.Me.Id).Name} has fallen", 50, Ui.Text, Ui.Title).Centred().Shadowed()); c.Add(Kit.Gap(6));
        c.Add(Kit.Label("Its last province is gone, and its banners come down. The others play on without it. Nobody minds if you stay and watch, as long as you keep their secrets.", 19, Ui.Text, wrap: true).Centred().Shadowed()); c.Add(Kit.Gap(34));
        // No key here either, for the same reason.
        var go = c.Add(Kit.Button("Continue", then, look: Look.Primary)).Min(220, 52); go.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; go.AddThemeFontSizeOverride("font_size", 20);
    }
    /// <summary>With first the introduction to a new match, otherwise the full reference. Calls then once it is closed.</summary>
    public static void Help(GameScreen g, bool first, Action then) { if (first) HelpDialog.Introduce(g, then); else HelpDialog.Reference(g, then); }
    public static void Pause(GameScreen g) => PauseDialog.Show(g);
    public static void End(GameScreen g) => EndDialog.Show(g);
    public static void Decide(GameScreen g, Decision d) => DecideDialog.Show(g, d);

    // ------------------------------------------------------------ shared by the dialogs

    /// <summary>Opens a dialog with a picture over its whole width. Returns the space over the picture and the column below it.</summary>
    public static (MarginContainer Head, VBoxContainer Body) Sheet(GameScreen g, int width, int height, Scene picture, int gap = 14)
    {
        var col = g.Dialog(width); col.AddThemeConstantOverride("separation", 0); ((Control)col.GetParent()).AddThemeStyleboxOverride("panel", Kit.Glass(1));
        var top = col.Add(new Control().Quiet()).Min(0, height); top.Add(new Vista(picture, 7, .55f)).Fill();
        return (top.Add(Kit.Pad(32, 20, 24, 0)).Fill(), col.Add(Kit.Pad(32, 12, 32, 22)).Add(Kit.Col(gap)));
    }
    /// <summary>Takes the glass away from around a dialog, so that its words stand on the picture behind it.</summary>
    public static void Bare(this VBoxContainer col) => ((Control)col.GetParent()).AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
    public static Label Centred(this Label l) { l.HorizontalAlignment = HorizontalAlignment.Center; return l; }
    /// <summary>Text that stays readable on top of a picture.</summary>
    public static Label Shadowed(this Label l) { l.AddThemeColorOverride("font_shadow_color", new(0, 0, 0, .7f)); l.AddThemeConstantOverride("shadow_outline_size", 8); l.AddThemeConstantOverride("shadow_offset_x", 0); l.AddThemeConstantOverride("shadow_offset_y", 1); return l; }
}

/// <summary>The keys of a dialog. It sits inside the dialog, so it hears them before the match screen does. The function returns true when it used the key.</summary>
public partial class Keys : Node
{
    readonly Func<Key, bool>? use;
    public Keys() { }
    public Keys(Func<Key, bool> use) => this.use = use;
    public override void _UnhandledKeyInput(InputEvent e)
    {
        // A key often closes the dialog, and this node with it, so ask for the window first.
        var window = GetViewport(); if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        if (use?.Invoke(k.Keycode) == true) window.SetInputAsHandled();
        else if (k.Keycode is Key.Tab or Key.Down && window.GuiGetFocusOwner() == null && GetParent<Control>().FindNextValidFocus() is { } b) { b.GrabFocus(); window.SetInputAsHandled(); }
    }
}
