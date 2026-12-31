using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Small parts the large windows share. What has to be drawn stands in WindowArt.cs.</summary>
public static class WindowParts
{
    /// <summary>The plates inside the large windows. They are darker than order rows, so that whatever can be pressed stands out.</summary>
    public static PanelContainer Sheet(out VBoxContainer body, int pad, Color? edge = null, bool lit = false, int gap = 6) => Kit.Card(out body, pad, edge, lit ? Page.Lerp(Ui.Accent, .1f) : Page, gap);
    static readonly Color Page = new("17181c");

    // ------------------------------------------------------------ orders

    /// <summary>The standard order row. Once the order is planned the row lights up, and pressing it again takes the order back.</summary>
    public static Control Order(this GameScreen g, string icon, string title, string effect, Order o, string tip = "", Color? tint = null)
    {
        if (!g.Orders.Contains(o)) return Kit.Action(g, icon, title, effect, o, tip + CounselLine.Tip(g.V, g.Before(o)), tint);
        var row = new ActionRow("undo", title, "Planned. Click to undo.", default, null, "", () => g.Cancel(o), null) { TooltipText = title + "\nThis happens when you end the turn. Click to take the order back." };
        Light(row, 0); RichTip.Etch(row); return row;
    }
    /// <summary>The same order in the way the side panel writes it: on a hairline, the price at the right edge, and on silver once it is planned.</summary>
    public static OrderRow Row(this GameScreen g, string icon, string title, string effect, Order o, string tip = "", Color? tint = null, OrderRow.Kind kind = OrderRow.Kind.Plain) => g.Dressed(g.Order(icon, title, effect, o, tip, tint), kind);
    public static OrderRow Dressed(this GameScreen g, Control row, OrderRow.Kind kind = OrderRow.Kind.Plain)
    {
        var a = (ActionRow)row; var m = a.Made; var r = new OrderRow(m.Icon, m.Title, m.Effect, m.Price, m.Problem, "", m.Press ?? (() => { }), g, m.Icon == "undo" ? OrderRow.Kind.Planned : kind, m.Tint) { TooltipText = a.TooltipText }; a.Free();
        // A duel has no room for the sign, and its chance is a warning in itself.
        if (m.Problem == null && m.Icon != "duel" && r.GetChild(0).GetChild(0).GetChildren()[^1] is HBoxContainer bill) CounselLine.Warn(bill, r.TooltipText); return r;
    }
    /// <summary>The same order in a single line, for lists in which every row does nearly the same. With a frame it stands alone, and only the tooltip says why it cannot be given.</summary>
    /// <param name="room">The width that the row will have.</param>
    public static SlimRow Slim(this GameScreen g, string icon, string title, string effect, Order o, string tip, float room, bool framed = false)
    {
        // A single line often has to leave words out, so here the tooltip names the effect also when the order can be given.
        var a = (ActionRow)g.Order(icon, title, effect, o, tip); var m = a.Made; if (m.Problem == null && m.Icon != "undo" && effect != "") a.TooltipText = $"{title}\n{effect}.{a.TooltipText[title.Length..]}"; var r = new SlimRow(m.Icon, title, m.Icon != "undo" ? effect : framed || room < 300 ? "Planned" : "Planned. Click to undo.", m.Price, m.Problem, a.TooltipText, m.Press!, g, room, framed); a.Free(); return r;
    }
    /// <summary>The same as a button, for places too narrow for a row.</summary>
    public static Control OrderButton(this GameScreen g, string icon, string title, Order o, string tip)
    {
        var price = Balance.PriceOf(g.V.Me, o); bool planned = g.Orders.Contains(o);
        var b = planned ? Kit.Button("Planned", () => g.Cancel(o), tip: title + "\nThis happens when you end the turn. Click to take the order back.", icon: "undo") : Kit.Button(title, () => g.Give(o), g.Why(o), title + "\n" + tip + CounselLine.Tip(g.V, g.Before(o)) + "\nCost: " + Kit.CostText(price), icon: icon);
        b.Alignment = HorizontalAlignment.Left; if (planned) Light(b, 14); else { var bill = b.Add(Kit.Pad(0, 0, 12, 0).Quiet()).Fill().Add(OrderRow.Bill(price, g, b.Disabled)); bill.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd; if (!b.Disabled) CounselLine.Warn(bill, b.TooltipText); } return b;
    }
    static void Light(Button b, int pad)
    {
        foreach (var s in new[] { "normal", "hover", "pressed" }) b.AddThemeStyleboxOverride(s, Kit.Shared($"planned {s} {pad}", () => { var x = Ui.Box(s == "hover" ? Colors.White : Ui.Silver); x.ContentMarginLeft = x.ContentMarginRight = pad; x.ContentMarginTop = x.ContentMarginBottom = pad / 2; return x; }));
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color" }) b.AddThemeColorOverride(c, Ui.Onyx);
    }

    // ------------------------------------------------------------ words

    /// <summary>A small tag with an icon in a thin frame.</summary>
    public static Control Chip(string icon, string text, Color tint, string tip = "", int size = 15)
    {
        var box = new RichBox { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }.Tip(tip); var p = box.Add(new PanelContainer()).Quiet();
        p.AddThemeStyleboxOverride("panel", Kit.Shared($"chip {tint.ToRgba32()}", () => { var s = Ui.Box(new Color(tint, .07f), 0, new Color(tint, tint.S < .12f ? .22f : .5f)); s.ContentMarginLeft = 8; s.ContentMarginRight = 10; s.ContentMarginTop = s.ContentMarginBottom = 3; return s; }));
        var row = p.Add(Kit.Row(6)).Quiet(); row.Add(Kit.Icon(icon, size + 1, tint)); row.Add(Kit.Label(text, size, tint, Ui.Medium)).Quiet(); return box;
    }
    /// <summary>An icon and a sentence that may take several lines.</summary>
    public static Control Line(string icon, string text, Color? tint = null, Color? color = null, int size = 15, string tip = "")
    {
        var box = new RichBox().Tip(tip).Grow(); var row = box.Add(Kit.Row(8)).Quiet(); var i = row.Add(Kit.Icon(icon, 16, tint)); i.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; i.CustomMinimumSize = new(16, size + 6); row.Add(Kit.Label(text, size, color ?? Ui.Dim, wrap: true)).Quiet(); return box;
    }

    /// <summary>What somebody says, in their own words, with a line in their color beside it. Nothing when they are silent.</summary>
    public static void Said(this Container to, string? line, Color tint, string who = "", int size = 16)
    {
        if (line == null) return; var row = to.Add(Kit.Row(12)).Quiet().Grow(); row.Add(new ColorRect { Color = new(tint, .75f) }.Quiet()).Min(2); var col = row.Add(Kit.Col(0)).Quiet().Grow(); if (who != "") col.Add(Kit.Label(who, 14, tint, Ui.Medium, true)).Quiet(); col.Add(Voice(line, size - 1)).Quiet();
    }
    /// <summary>Words that somebody speaks, in the slanted letters of the book.</summary>
    public static Label Voice(string line, int size, Color? color = null) { var l = Kit.Label($"“{Teach.Speak(line)}”", size, color ?? Ui.Text, Ui.SerifItalic, true); l.AddThemeConstantOverride("line_spacing", 1); return l; }
    /// <summary>Words on a picture that is already dark behind them: a thin shadow, not the thick one that a bright picture needs.</summary>
    public static Label Soft(this Label l) { l.AddThemeColorOverride("font_shadow_color", new(0, 0, 0, .75f)); l.AddThemeConstantOverride("shadow_outline_size", 3); l.AddThemeConstantOverride("shadow_offset_x", 0); l.AddThemeConstantOverride("shadow_offset_y", 1); return l; }
    /// <summary>A longer text in the letters of the book.</summary>
    public static Label Prose(string text, int size, Color? color = null, int air = 5) { var l = Kit.Label(text, size, color ?? Ui.Text, Ui.Serif, true); l.AddThemeConstantOverride("line_spacing", air); return l; }
    /// <summary>A sentence that begins with a word that counts.</summary>
    public static RichTextLabel Lead(string lead, string rest, int size = 15, Color? tone = null, Color? color = null)
    {
        var l = new RichTextLabel { FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart }.Quiet().Grow().Min(60); l.AddThemeFontOverride("normal_font", Ui.Body); l.AddThemeFontSizeOverride("normal_font_size", size); l.AddThemeColorOverride("default_color", color ?? Ui.Dim);
        if (lead != "") { l.PushFont(Ui.Semi, size); l.PushColor(tone ?? Ui.Text); l.AddText(lead + " "); l.Pop(); l.Pop(); } l.AddText(Kit.Tied(rest)); return l;
    }
    public static T Right<T>(this T l) where T : Label { l.HorizontalAlignment = HorizontalAlignment.Right; l.Quiet(); return l; }
    /// <summary>Makes letters smaller until the words fit into this width.</summary>
    public static Label Within(this Label l, float width, int least = 12)
    {
        var f = l.GetThemeFont("font"); int size = l.GetThemeFontSize("font_size"); while (size > least && f.GetStringSize(l.Text, fontSize: size).X > width) size--; l.AddThemeFontSizeOverride("font_size", size); return l;
    }

    // ------------------------------------------------------------ people and places

    /// <summary>The silver plate under a picture, with a name on it. A bare one has only a frame, for a place that nobody has taken.</summary>
    public static PanelContainer Nameplate(string name, float width, int size = 17, bool bare = false)
    {
        var p = new PanelContainer().Quiet(); p.AddThemeStyleboxOverride("panel", Kit.Shared($"nameplate {bare}", () => { var s = bare ? Ui.Box(Ui.Panel, 0, Ui.Line) : Ui.Box(Ui.Silver); s.ContentMarginLeft = s.ContentMarginRight = 8; s.ContentMarginTop = 5; s.ContentMarginBottom = 5; return s; }));
        p.CustomMinimumSize = new(width, size + 17); p.Add(Kit.Label(name, size, bare ? Ui.Dim : Ui.Onyx, Ui.Title).Centred().Within(width - 17)).Quiet(); return p;
    }
    /// <summary>
    /// Turns a portrait towards the words or the enemy beside it. Which way somebody looks stands in the meta value "looks" of the picture:
    /// −1 for left, 0 for straight ahead, 1 for right. Without it they look to the right.
    /// </summary>
    public static T Facing<T>(this T portrait, bool right) where T : TextureRect { int looks = portrait.HasMeta("looks") ? (int)portrait.GetMeta("looks") : 1; portrait.FlipH = looks != 0 && looks > 0 != right; return portrait; }
    /// <summary>The picture of a province as its people see it, over the whole room it is given, or null while nobody has painted it.</summary>
    public static TextureRect? Sight(int region) => region < 0 ? null : Film($"place_{region}");
    /// <summary>A picture that the cameras of the HC have taken, over the whole room it is given, or null when there is none.</summary>
    public static TextureRect? Film(string name) => name != "" && Footage.Has(name) ? new Still(name) : null;
    /// <summary>The picture of a province that melts out of the dark from the left to the right, so that words can stand before it.</summary>
    /// <param name="begin">Where it begins and where it is whole, as parts of the width.</param>
    public static TextureRect? Melting(int region, float begin, float whole)
    {
        if (Sight(region) is not { } sight) return null; Melt(sight, begin, whole, .45f, false); return sight;
    }
    /// <param name="rises">True for a picture that is whole at the top and melts towards its foot.</param>
    public static void Melt(TextureRect picture, float begin, float whole, float foot, bool rises)
    {
        var m = MapArt.Material("melt"); m.SetShaderParameter("begin", begin); m.SetShaderParameter("whole", whole); m.SetShaderParameter("foot", foot); m.SetShaderParameter("rises", rises); picture.Material = m; picture.Resized += () => m.SetShaderParameter("size", picture.Size);
    }
    /// <summary>Where a House is at home: its first city if it still holds it, otherwise the most telling place that it has left, and the seat of the Sovereign when the player knows of none.</summary>
    public static int Seat(PlayerView v, RivalView r) => Lore.HomeOf(r.Id, v.Map)?.Cast<int?>().FirstOrDefault(x => v.Regions[x!.Value].Owner == r.Seat) ?? v.Regions.Where(x => x.Owner == r.Seat).OrderBy(x => Lore.Regions[x.Id].Satellite).ThenByDescending(x => Lore.Regions[x.Id].Influence).FirstOrDefault()?.Id ?? v.Throne;
    static readonly Dictionary<(Color, Color, bool), GradientTexture2D> shades = [];
    /// <summary>A shade that lets words stand on a picture. It runs from the left to the right, or from the top down.</summary>
    public static TextureRect Shade(Color from, Color to, bool down)
    {
        if (!shades.TryGetValue((from, to, down), out var t)) shades[(from, to, down)] = t = new() { Gradient = new() { Offsets = [0, 1], Colors = [from, to] }, Width = down ? 4 : 128, Height = down ? 128 : 4, FillFrom = Vector2.Zero, FillTo = down ? Vector2.Down : Vector2.Right };
        return new TextureRect { Texture = t, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale }.Quiet();
    }

    public static readonly (string Name, string Icon, Office Office, Func<Person, int> Of)[] Skills =
        [("Command", "lead", Office.Imperator, p => p.Command), ("Cunning", "cunning", Office.Politico, p => p.Cunning), ("Blade", "blade", Office.Heir, p => p.Blade)];
    /// <summary>The tint of somebody's loyalty: safe, worth a look, or low enough for a betrayal.</summary>
    public static Color Trust(Person p) => p.Loyalty < Balance.Breaking ? Ui.Bad : p.Loyalty < 40 ? Ui.Warn : Ui.Good;
    /// <summary>The picture of one reform, and the scroll that stands for all of them as long as nobody has drawn it.</summary>
    public static string IconOf(ReformInfo r) => "law_" + r.Key;
    public static string IconOf(Office o) => o.ToString().ToLowerInvariant();
    public static string FirstName(Person p) => p.Name.Split(' ')[0];
    public static string Percent(double p) => $"{Math.Round(p * 100)}%";
    public static string Count(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";
}
