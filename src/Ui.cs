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

    public static readonly Color RebelRed = new("f7304f"), Neutral = new("7d8497");
    /// <summary>
    /// The colors of the Houses on the map. They are the ones of the books as far as six colors, the Rising, the gray of the minor Houses
    /// and the warnings can be told apart, which was measured for the three kinds of color blindness too: the Rising is always lighter than Telemanus.
    /// </summary>
    public static Color Of(HouseId h) => h switch
    {
        HouseId.Augustus => new("fbcf4f"), HouseId.Bellona => new("2490ff"), HouseId.Julii => new("f5801c"), HouseId.Lune => new("cda8ff"), HouseId.Telemanus => new("aa372b"), _ => new("e7f3f1"),
    };
    /// <summary>The color of a House for words and thin lines on dark glass. The dark red of Telemanus needs a lighter one there.</summary>
    public static Color Ink(HouseId h) => h switch { HouseId.Telemanus => new("dc7a63"), HouseId.Bellona => new("4ba3ff"), _ => Of(h) };
    /// <summary>The color of the charge on a field in the color of the House.</summary>
    public static Color Charge(HouseId h) => h switch { HouseId.Augustus => new("5a0a10"), HouseId.Bellona => Colors.White, HouseId.Julii => new("1a0906"), HouseId.Lune => new("24103f"), HouseId.Telemanus => new("fff1da"), _ => new("1c2b3a") };
    public static Color Of(Caste c) => c switch
    {
        Caste.Gold => new("e9c04c"), Caste.Silver => new("d5dce6"), Caste.Copper => new("d08a55"), Caste.Blue => new("5aa6f2"), Caste.Gray => new("98a0ab"), _ => new("e2503f"),
    };

    static Font F(string n) => GD.Load<Font>($"res://assets/fonts/{n}-normal.woff2");
    /// <summary>Title is for the names of Houses, worlds and provinces. Everything else uses the plain faces, and Cond is for numbers and labels.</summary>
    public static readonly Font Title = F("cinzel-latin-700"), Head = F("cinzel-latin-600"), Body = F("barlow-latin-400"), Medium = F("barlow-latin-500"), Semi = F("barlow-latin-600"), Bold = F("barlow-latin-700"),
        Cond = F("barlow-condensed-latin-500"), CondSemi = F("barlow-condensed-latin-600"), CondBold = F("barlow-condensed-latin-700");

    static readonly Dictionary<string, Texture2D> icons = [];
    static Texture2D Take(string file) => icons.TryGetValue(file, out var t) ? t : icons[file] = MapArt.Smooth(GD.Load<Texture2D>($"res://assets/{file}"));
    /// <summary>A white picture meant to be tinted: a Sigil for the name of a Color, a small crest for a House, the Society or the Rising, and an icon from assets/icons for everything else. It has mipmaps, so it stays clean at small sizes.</summary>
    public static Texture2D Icon(string name) => Take(sigils.Contains(name) ? $"sigils/{name}.svg" : crests.Contains(name) ? $"crests/{name}_small.png" : $"icons/{name}.svg");
    static readonly HashSet<string> sigils = ["gold", "silver", "white", "copper", "blue", "yellow", "green", "violet", "orange", "gray", "brown", "obsidian", "pink", "red"], crests = ["augustus", "bellona", "julii", "lune", "telemanus", "raa", "society", "rising"];
    static string Name(HouseId h) => h.ToString().ToLowerInvariant();
    /// <summary>The crest in full color, for 40 pixels and more. The Society and the Rising have one too.</summary>
    public static Texture2D Crest(HouseId h) => Crest(Name(h));
    public static Texture2D Crest(string name) => Take($"crests/{name}.png");
    /// <summary>The charge of a crest alone, white: a detailed one for flags and hulls, and a plain one for small sizes.</summary>
    public static Texture2D Mark(HouseId h) => Mark(Name(h));
    public static Texture2D Mark(string name) => Take($"crests/{name}_mark.png");
    public static Texture2D Small(HouseId h) => Icon(Name(h));
    /// <summary>The empty shield, white, that carries a small charge.</summary>
    public static Texture2D Shield => Take("crests/shield.png");

    public static StyleBoxFlat Box(Color bg, int pad = 0, Color? border = null, int width = 1, int radius = 4)
    {
        var s = new StyleBoxFlat { BgColor = bg };
        s.SetContentMarginAll(pad); s.SetCornerRadiusAll(radius);
        if (border is { } b) { s.BorderColor = b; s.SetBorderWidthAll(width); }
        return s;
    }
}
