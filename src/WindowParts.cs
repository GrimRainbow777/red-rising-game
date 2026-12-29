using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Small parts the large windows share.</summary>
public static class WindowParts
{
    /// <summary>The cards of the large windows. They are darker than order rows, so that whatever can be pressed stands out.</summary>
    public static PanelContainer Sheet(out VBoxContainer body, int pad, Color? edge = null, bool lit = false, int gap = 6) => Kit.Card(out body, pad, edge, lit ? Page.Lerp(Ui.Accent, .1f) : Page, gap);
    static readonly Color Page = new("111a2c");

    /// <summary>The standard order row. Once the order is planned the row lights up, and pressing it again takes the order back.</summary>
    public static Control Order(this GameScreen g, string icon, string title, string effect, Order o, string tip = "", Color? tint = null)
    {
        if (!g.Orders.Contains(o)) return Kit.Action(g, icon, title, effect, o, tip, tint);
        var row = new ActionRow("undo", title, "Planned. Click to undo.", default, null, "", () => g.Cancel(o), null) { TooltipText = title + "\nThis happens when you end the turn. Click to take the order back." };
        Light(row, 0); return row;
    }
    /// <summary>The same as a button, for places too narrow for a row.</summary>
    public static Control OrderButton(this GameScreen g, string icon, string title, Order o, string tip)
    {
        var price = Balance.PriceOf(g.V.Me, o); bool planned = g.Orders.Contains(o);
        var b = planned ? Kit.Button(title + " planned", () => g.Cancel(o), tip: title + "\nThis happens when you end the turn. Click to take the order back.", icon: "undo") : Kit.Button(title, () => g.Give(o), g.Why(o), title + "\n" + tip + "\nCost: " + Kit.CostText(price), icon: icon);
        b.Alignment = HorizontalAlignment.Left; if (planned) Light(b, 14); else b.Add(Kit.Pad(0, 0, 12, 0).Quiet()).Fill().Add(Kit.Cost(price, g)).SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd; return b;
    }
    static void Light(Button b, int pad)
    {
        foreach (var s in new[] { "normal", "hover", "pressed" }) { var x = Ui.Box(new Color(Ui.Accent, s == "hover" ? .24f : .15f), 0, Ui.Accent, 1, 5); x.ContentMarginLeft = x.ContentMarginRight = pad; x.ContentMarginTop = x.ContentMarginBottom = pad / 2; b.AddThemeStyleboxOverride(s, x); }
    }

    /// <summary>A small rounded tag with an icon.</summary>
    public static Control Chip(string icon, string text, Color tint, string tip = "", int size = 15)
    {
        var box = new RichBox { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }.Tip(tip); var s = Ui.Box(new Color(tint, .13f), 0, null, 0, 12); s.ContentMarginLeft = 8; s.ContentMarginRight = 10; s.ContentMarginTop = s.ContentMarginBottom = 2;
        var p = box.Add(new PanelContainer()).Quiet(); p.AddThemeStyleboxOverride("panel", s); var row = p.Add(Kit.Row(6)).Quiet(); row.Add(Kit.Icon(icon, size, tint)); row.Add(Kit.Label(text, size, tint, Ui.Medium)).Quiet(); return box;
    }
    /// <summary>An icon and a sentence that may take several lines.</summary>
    public static Control Line(string icon, string text, Color? tint = null, Color? color = null, int size = 15, string tip = "")
    {
        var box = new RichBox().Tip(tip).Grow(); var row = box.Add(Kit.Row(8)).Quiet(); var i = row.Add(Kit.Icon(icon, 16, tint)); i.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; i.CustomMinimumSize = new(16, size + 6); row.Add(Kit.Label(text, size, color ?? Ui.Dim, wrap: true)).Quiet(); return box;
    }

    /// <summary>What somebody says, in their own words, with a line in their color beside it. Nothing when they are silent.</summary>
    public static void Said(this Container to, string? line, Color tint, string who = "", int size = 16)
    {
        if (line == null) return; var row = to.Add(Kit.Row(10)).Quiet().Grow(); row.Add(new ColorRect { Color = new(tint, .75f) }.Quiet()).Min(3); var col = row.Add(Kit.Col(0)).Quiet().Grow(); if (who != "") col.Add(Kit.Label(who, 14, tint, Ui.Medium, true)).Quiet(); col.Add(Kit.Label($"“{Teach.Speak(line)}”", size, Ui.Text, wrap: true)).Quiet();
    }

    public static readonly (string Name, string Icon, Office Office, Func<Person, int> Of)[] Skills =
        [("Command", "command", Office.Imperator, p => p.Command), ("Cunning", "cunning", Office.Politico, p => p.Cunning), ("Blade", "blade", Office.Heir, p => p.Blade)];
    public static string IconOf(Office o) => o.ToString().ToLowerInvariant();
    public static string FirstName(Person p) => p.Name.Split(' ')[0];
    public static string Percent(double p) => $"{Math.Round(p * 100)}%";
    public static string Count(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";
}
