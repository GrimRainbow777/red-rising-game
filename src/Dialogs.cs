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
        var v = g.Match.View(seat); var tone = Ui.Accent = Ui.Ink(v.Me.Id); var c = Monument(g, 1160, Kit.Badge(v.Me.Id, 320), v.Throne, tone, 1, 2.6f);
        // The music tells how things stand for one player, so it ends here, and Dawn begins that of the next.
        g.Say("", 30); Music.Mood("silence", 1); Sfx.Play("hand_over"); Sfx.Play(GameScreen.Motif(v.Me.Id), -4, wait: 1.2f); c.Add(Kit.Label("The screen belongs to", 22, Ui.Text, Ui.SerifItalic).Centred().Shadowed()); c.Add(Kit.Label("House " + Lore.Of(v.Me.Id).Name, 72, tone, Ui.Title).Centred().Shadowed());
        c.Add(Kit.Gap(8)); c.Add(Kit.Label($"Turn {v.Turn} of {v.Turns}. Everyone else, find something to look at that is not this.", 18, Ui.Text, Ui.Serif).Centred().Shadowed()); c.Add(Kit.Gap(38));
        // No key for this one: the Enter that ended the last turn must not open the next player's screen as well.
        Large(c.Add(Kit.Button("Ready", ready, look: Look.Primary)));
    }
    /// <summary>Tells the people at the table that one of them has lost the last province. It holds nothing that the news does not tell everyone.</summary>
    /// <param name="together">Several people have fallen on this turn, and nobody is left. Then each House is named, because “your House” would mean only one of them.</param>
    /// <param name="last">Whether the result comes next.</param>
    public static void Fallen(GameScreen g, int seat, Action then, bool together = false, bool last = true)
    {
        // What the match looked like on the turn of the fall. Later it has already been played to its end.
        var end = g.Match.Fall; bool alone = end != null && !together; g.Say("", 30); Music.Aside(5); Sfx.Play("fallen"); var v = end?.Seat == seat ? end : g.Match.View(seat); var told = end ?? v; var tone = Ui.Accent = Ui.Ink(v.Me.Id); var badge = Kit.Badge(v.Me.Id, 280); badge.Modulate = new(.52f, .53f, .56f); var c = Monument(g, 1160, badge, v.Throne, Ui.Dim, .35f, .6f);
        c.Add(Kit.Label($"Turn {Math.Max(1, told.Turn - 1)} of {told.Turns}", 22, Ui.Text, Ui.SerifItalic).Centred().Shadowed()); c.Add(Kit.Label(alone ? "Your House has fallen" : $"House {Lore.Of(v.Me.Id).Name} has fallen", 54, Ui.Text, Ui.Title).Centred().Shadowed()); c.Add(Kit.Gap(10));
        // Who took the last of it is the first thing that anybody wants to know.
        string taken = told.Happenings.LastOrDefault(h => h.Region >= 0 && h.Defender == seat && h.Success && told.Regions[h.Region].Owner != seat) is { } loss ? $"{GameScreen.Place(loss.Region)} was {(alone ? "your" : "its")} last province, and now it belongs to {(told.Regions[loss.Region].Owner == Region.Rebels ? "the Rising" : g.HouseName(told.Regions[loss.Region].Owner))}." : $"{(alone ? "Your" : "Its")} last province is gone.";
        var says = c.Add(Kit.Label(end != null ? $"{taken} A House without land has no more turns. The others fight on without {(alone ? "you" : "it")}." : "Its last province is gone, and its banners come down. The others play on without it. Nobody minds if you stay and watch, as long as you keep their secrets.", 18, Ui.Text, Ui.Serif, true).Centred().Shadowed()); says.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; says.CustomMinimumSize = new(760, 0); says.AddThemeConstantOverride("line_spacing", 8); c.Add(Kit.Gap(38));
        // No key here either, for the same reason.
        Large(c.Add(Kit.Button(end != null && last ? "See how it ended" : "Continue", then, look: Look.Primary)));
    }
    static void Large(Button b) { b.Min(240, 56).SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; b.AddThemeFontSizeOverride("font_size", 20); }
    /// <summary>
    /// A page of stone for the great moments: the badge of a House hangs from a line that runs through the whole window, before the world where the throne stands. It is the title page turned round, where the pyramid of the Society stands on such a line.
    /// Returns the column for the words below the badge.
    /// </summary>
    public static VBoxContainer Monument(GameScreen g, int width, Control badge, int throne, Color tone, float dawn, float lamps, float wash = .3f, bool solid = true, float fade = 0)
    {
        Sfx.Play("ui_line", wait: .05f); var c = g.Dialog(width, solid); c.Bare(); c.AddThemeConstantOverride("separation", 0); c.Add(badge).SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        // The lights of the city stay beside the words.
        var s = Scene.Over(throne, Scene.Eclipse); var sky = new Control().Quiet(); sky.Add(new Vista(s with { Lat = s.Lat + 9, Lon = s.Lon - 30, Dawn = dawn, Lamps = lamps * .45f, Wash = new(tone, wash), Radius = 900 }).Behind(badge, c.GetParent<Control>())).Fill();
        // Toward the foot of the window the land sinks into the dark, because the city lights are coarse from this close.
        var dusk = sky.Add(new TextureRect { Texture = Deep, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize }.Quiet()); dusk.SetAnchorsPreset(Control.LayoutPreset.FullRect); dusk.AnchorTop = .34f;
        sky.Add(new Beam(badge, c.GetParent<Control>(), tone)).Fill(); g.Backdrop(sky, fade); return c;
    }
    static GradientTexture2D? foot, deep;
    /// <summary>The same for a whole page, where nothing but the words shall be left at the foot.</summary>
    static Texture2D Deep => deep ??= new GradientTexture2D { Width = 4, Height = 256, FillTo = new(0, 1), Gradient = new Gradient { Colors = [new(0, 0, 0, 0), new(0, 0, 0, .62f), new(0, 0, 0, .93f)], Offsets = [0, .45f, 1] } };
    /// <summary>Toward its lower edge a picture sinks into the dark, so that words can stand there.</summary>
    public static Texture2D Dusk => foot ??= new GradientTexture2D { Width = 4, Height = 256, FillTo = new(0, 1), Gradient = new Gradient { Colors = [new(0, 0, 0, 0), new(0, 0, 0, .36f), new(0, 0, 0, .82f)], Offsets = [0, .5f, 1] } };
    /// <summary>The red of the lowest layer on the title page, light enough for letters. The great pages use it for the Rising.</summary>
    public static readonly Color Blood = new("ff5a44");
    /// <summary>With first the introduction to a new match, otherwise the full reference. Calls then once it is closed.</summary>
    public static void Help(GameScreen g, bool first, Action then) { if (first) HelpDialog.Introduce(g, then); else HelpDialog.Reference(g, then); }
    public static void Pause(GameScreen g) => PauseDialog.Show(g);
    public static void End(GameScreen g) => EndDialog.Show(g);
    public static void Decide(GameScreen g, Decision d) => DecideDialog.Show(g, d);

    // ------------------------------------------------------------ shared by the dialogs

    /// <summary>The head of every window and of the large dialogs: a sign, the title in the lettering of the Golds, a note in quiet letters, room for more on the right, the way out, and the band of ticks. Returns that room.</summary>
    public static HBoxContainer Lintel(Container into, string icon, string title, Action close, string note = "")
    {
        var plate = into.Add(new PanelContainer()); plate.AddThemeStyleboxOverride("panel", Kit.Shared("lintel", () => { var s = Ui.Box(new Color("17181c")); s.BorderColor = Ui.Accent; s.BorderWidthTop = 3; return s; }));
        var col = plate.Add(Kit.Col(0)); var row = col.Add(Kit.Pad(28, 13, 14, 11)).Add(Kit.Row(14)); row.Add(Kit.Icon(icon, 30, Ui.Text)); var name = row.Add(Kit.Label(title, 27, Ui.Text, Ui.Title));
        if (note == "") name.Grow(); else { row.Add(new Control().Quiet()).Min(2); var l = row.Add(Kit.Label(note, 15, Ui.Dim)).Grow(); l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; }
        var more = row.Add(Kit.Row(18)); row.Add(Kit.IconButton("close", close, "Close\nEsc", 42)).Mid();
        col.Add(Kit.Pad(28, 0, 28, 0)).Add(Kit.Ticks(6)); return more;
    }
    /// <summary>Opens a dialog with a picture over its whole width. Returns the space over the picture and the column below it.</summary>
    public static (MarginContainer Head, VBoxContainer Body) Sheet(GameScreen g, int width, int height, Scene picture, int gap = 14)
    {
        var col = g.Dialog(width); col.AddThemeConstantOverride("separation", 0); ((Control)col.GetParent()).AddThemeStyleboxOverride("panel", Kit.Slab(1));
        var top = col.Add(new Control().Quiet()).Min(0, height); top.Add(new Vista(picture, 0, .55f)).Fill();
        return (top.Add(Kit.Pad(32, 20, 24, 0)).Fill(), col.Add(Kit.Pad(32, 12, 32, 22)).Add(Kit.Col(gap)));
    }
    /// <summary>The badge of a House hangs from the upper edge of a dialog, as it hangs from the long line on the great pages. The pad is that of the dialog.</summary>
    public static void Hang(this VBoxContainer c, Control badge, int size, int pad = 28)
    {
        float rim = size * Beam.Rim(badge); var room = c.Add(new Control().Quiet()).Min(0, size * .95f - rim - pad); var line = room.Add(new ColorRect { Color = Ui.Accent }.Quiet()); line.SetAnchorsPreset(Control.LayoutPreset.TopWide); (line.OffsetLeft, line.OffsetRight, line.OffsetTop, line.OffsetBottom) = (-pad, pad, -pad, 3 - pad);
        room.Add(badge); badge.SetAnchorsPreset(Control.LayoutPreset.CenterTop); (badge.OffsetLeft, badge.OffsetRight, badge.OffsetTop, badge.OffsetBottom) = (-size / 2, size / 2, -pad - rim, size - pad - rim);
    }
    /// <summary>Takes the glass away from around a dialog, so that its words stand on the picture behind it.</summary>
    public static void Bare(this VBoxContainer col) => ((Control)col.GetParent()).AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
    public static Label Centred(this Label l) { l.HorizontalAlignment = HorizontalAlignment.Center; return l; }
    /// <summary>Text that stays readable on top of a picture.</summary>
    public static Label Shadowed(this Label l) { l.AddThemeColorOverride("font_shadow_color", new(0, 0, 0, .7f)); l.AddThemeConstantOverride("shadow_outline_size", 8); l.AddThemeConstantOverride("shadow_offset_x", 0); l.AddThemeConstantOverride("shadow_offset_y", 1); return l; }
}

/// <summary>The line from which the badge of a House hangs. It draws itself once, from the badge to both edges of the window.</summary>
public partial class Beam : Control
{
    static readonly Dictionary<Texture2D, float> rims = [];
    /// <summary>Where the upper edge of the triangle lies in the square picture of a badge, as a share of its height. The picture itself says so, because the margin differs from one drawing to the next.</summary>
    public static float Rim(Control badge)
    {
        if (badge is not TextureRect { Texture: { } t }) return .1f; if (rims.TryGetValue(t, out float known)) return known; var i = t.GetImage(); if (i.IsCompressed()) i.Decompress();
        // A spear or a crest may stand out above the middle, so the edge is looked for at the side as well. Only signs that are no triangle have nothing there.
        int First(int x) { int y = 0; while (y < i.GetHeight() / 2 && i.GetPixel(x, y).A < .5f) y++; return y; } int mid = First(i.GetWidth() / 2), side = First(i.GetWidth() / 4); return rims[t] = (float)(side - mid < i.GetHeight() / 16 ? side : mid) / i.GetHeight();
    }
    readonly Control? badge; readonly Color tint; float far;
    public Beam() { }
    public Beam(Control badge, Control card, Color tint) { this.badge = badge; this.tint = tint; this.Quiet(); badge.ItemRectChanged += QueueRedraw; card.ItemRectChanged += QueueRedraw; Ready += () => CreateTween().TweenMethod(Callable.From<float>(t => { far = t; QueueRedraw(); }), 0f, 1f, .9f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic); }
    public override void _Draw()
    {
        if (badge == null) return; float y = Mathf.Round(badge.GlobalPosition.Y - GlobalPosition.Y + badge.Size.Y * Rim(badge)), x = badge.GlobalPosition.X - GlobalPosition.X + badge.Size.X / 2; DrawLine(new(x - x * far, y), new(x + (Size.X - x) * far, y), new Color(tint.Lerp(Ui.Text, .5f), .9f), 2);
    }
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
