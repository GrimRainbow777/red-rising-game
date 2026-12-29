using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Shared look: palette, fonts, icons and small building blocks for every screen.</summary>
public static class Ui
{
    // Space and glass. The accent is the color of the House being played, so each House has its own version of the interface.
    public static readonly Color Space = new("04060c"), Glass = new(.043f, .063f, .106f, .93f), Panel = new("0e1524"), Raised = new("18223a"), Hover = new("223050"), Line = new("2b3a59"), Faint = new("1d2942"),
        Text = new("eef2f8"), Dim = new("9fadc6"), Mute = new("65748f"), Good = new("6fd6a0"), Warn = new("f5bd5c"), Bad = new("ff7d6e");
    public static Color Accent = new("e8b23a");

    public static readonly Color RebelRed = new("ea2440"), Neutral = new("a4aec2");
    public static Color Of(HouseId h) => h switch
    {
        HouseId.Augustus => new("f4c33a"), HouseId.Bellona => new("3d8bff"), HouseId.Julii => new("ff7a1f"), HouseId.Lune => new("b184ff"), HouseId.Telemanus => new("b23a35"), _ => new("dfeaf0"),
    };
    public static Color Of(Caste c) => c switch
    {
        Caste.Gold => new("e9c04c"), Caste.Silver => new("ccd3dc"), Caste.Copper => new("cf8450"), Caste.Blue => new("55a0ee"), Caste.Gray => new("98a0ab"), _ => new("e04a3c"),
    };

    static Font F(string n) => GD.Load<Font>($"res://assets/fonts/{n}-normal.woff2");
    /// <summary>Title is for the names of Houses, worlds and provinces. Everything else uses the plain faces, and Cond is for numbers and labels.</summary>
    public static readonly Font Title = F("cinzel-latin-700"), Head = F("cinzel-latin-600"), Body = F("barlow-latin-400"), Medium = F("barlow-latin-500"), Semi = F("barlow-latin-600"), Bold = F("barlow-latin-700"),
        Cond = F("barlow-condensed-latin-500"), CondSemi = F("barlow-condensed-latin-600"), CondBold = F("barlow-condensed-latin-700");

    static readonly Dictionary<string, Texture2D> icons = [];
    /// <summary>A white icon from assets/icons, meant to be tinted. It has mipmaps, so it stays clean at small sizes.</summary>
    public static Texture2D Icon(string name) => icons.TryGetValue(name, out var t) ? t : icons[name] = MapArt.Smooth(GD.Load<Texture2D>($"res://assets/icons/{name}.svg"));
    public static Texture2D Sigil(HouseId h) => Icon("sigil_" + h.ToString().ToLowerInvariant());

    public static StyleBoxFlat Box(Color bg, int pad = 0, Color? border = null, int width = 1, int radius = 4)
    {
        var s = new StyleBoxFlat { BgColor = bg };
        s.SetContentMarginAll(pad); s.SetCornerRadiusAll(radius);
        if (border is { } b) { s.BorderColor = b; s.SetBorderWidthAll(width); }
        return s;
    }
}
