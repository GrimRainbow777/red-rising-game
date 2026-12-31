using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Shared look: palette, fonts, icons and small building blocks for every screen.</summary>
public static class Ui
{
    // In the Society a color is a rank, so the interface itself has none: black space, graphite plates, white hairlines, silver plates with black words.
    // A hue means a Color, a House, a danger or a living picture. The one exception is the metal of the House being played.
    public static readonly Color Space = new("050608"), Glass = new(.060f, .063f, .073f, .92f), Panel = new("101115"), Raised = new("1a1b1f"), Hover = new("292a2f"), Line = new(1, 1, 1, .26f), Faint = new(1, 1, 1, .13f),
        Text = new("f1f1ee"), Dim = new("abadb2"), Mute = new("777a81"), Good = new("86cda4"), Warn = new("edbd63"), Bad = new("ff7a68"), Silver = new("cfd0d2"), Onyx = new("0c0d0f");
    public static Color Accent = new("e8bd57");

    public static readonly Color RebelRed = new("f7304f"), Neutral = new("85878b");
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

    static Font F(string n) => GD.Load<Font>($"res://assets/fonts/{n}.woff2");
    /// <summary>Archivo has a space so narrow that words run into each other where a letter can only stand on a whole pixel. So its space is a little wider here, and that of the condensed cut even more.</summary>
    static Font Spaced(string cut, int more = 1) => new FontVariation { BaseFont = F(cut), SpacingSpace = more };
    /// <summary>The space of the book face is wide enough, except in a window smaller than 1600 x 900.</summary>
    public static void Airy(bool small) { foreach (var f in new[] { (FontVariation)Serif, (FontVariation)SerifItalic }) if (f.SpacingSpace != (small ? 1 : 0)) f.SpacingSpace = small ? 1 : 0; }
    /// <summary>
    /// Title and Head are the lettering of the Golds, for names, windows, sections and headlines. It only has capitals. Everything else uses the plain faces,
    /// Cond is for numbers and tight labels, and Serif is the voice of the book: descriptions and what people say.
    /// </summary>
    public static readonly Font Title = F("aureate-700"), Head = F("aureate-600"), Body = Spaced("archivo-400"), Medium = Spaced("archivo-500"), Semi = Spaced("archivo-600"), Bold = Spaced("archivo-700"),
        Cond = Spaced("archivo-condensed-500", 2), CondSemi = Spaced("archivo-condensed-600", 2), CondBold = Spaced("archivo-condensed-700", 2), Serif = Spaced("baskerville-400", 0), SerifItalic = Spaced("baskerville-400-italic", 0);

    static readonly Dictionary<string, Texture2D> icons = [];
    static Texture2D Take(string file) => icons.TryGetValue(file, out var t) ? t : icons[file] = coming.Remove(file) ? (Texture2D)ResourceLoader.LoadThreadedGet(Asset + file) : GD.Load<Texture2D>(Asset + file);
    const string Asset = "res://assets/"; static readonly HashSet<string> coming = [];
    /// <summary>Reads every icon and crest in the background while the title page stands, so that no panel ever has to wait for one. All of them have mipmaps from the import, so they stay clean at small sizes.</summary>
    public static void Warm()
    {
        foreach (var dir in new[] { "icons", "sigils", "crests" }) foreach (var f in ResourceLoader.ListDirectory(Asset + dir)) Ask($"{dir}/{f}"); Ask(places);
        static void Ask(string file) { if (!file.Contains("_charge") && !icons.ContainsKey(file) && !coming.Contains(file) && ResourceLoader.LoadThreadedRequest(Asset + file, "Texture2D") == Error.Ok) coming.Add(file); }
    }
    /// <summary>Takes in whatever has arrived, or with "all" waits for the rest. The engine never frees a picture that was asked for and not picked up.</summary>
    public static void Collect(bool all = false) { foreach (string file in coming.Where(f => all || ResourceLoader.LoadThreadedGetStatus(Asset + f) == ResourceLoader.ThreadLoadStatus.Loaded).ToList()) Take(file); }
    /// <summary>A white picture meant to be tinted: a Sigil for the name of a Color, a small crest for a House, the Society or the Rising, and an icon from assets/icons for everything else.</summary>
    public static Texture2D Icon(string name) => Take(sigils.Contains(name) ? $"sigils/{name}.svg" : crests.Contains(name) ? $"crests/{name}_small.png" : $"icons/{name}.svg");
    static readonly HashSet<string> sigils = ["gold", "silver", "white", "copper", "blue", "yellow", "green", "violet", "orange", "gray", "brown", "obsidian", "pink", "red"], crests = ["augustus", "bellona", "julii", "lune", "telemanus", "raa", "society", "rising"];
    /// <summary>The name of the sign of whoever holds a province that belongs to no great House: the animal or the thing of a family, the shield of the Praetorians, or the helmet of the Obsidians.</summary>
    public static string Holder(int region) => region == Lore.Citadel ? "praetorian" : region == Lore.SouthernIce ? "warband" : "minor_" + Lore.Holder(region)["House ".Length..].ToLowerInvariant();
    static string Name(HouseId h) => h.ToString().ToLowerInvariant();
    /// <summary>The crest in full color, for 40 pixels and more. The Society and the Rising have one too.</summary>
    public static Texture2D Crest(HouseId h) => Crest(Name(h));
    public static Texture2D Crest(string name) => Take($"crests/{name}.png");
    /// <summary>The charge of a crest alone, white: a detailed one for flags and hulls, and a plain one for small sizes.</summary>
    public static Texture2D Mark(HouseId h) => Mark(Name(h));
    public static Texture2D Mark(string name) => Take($"crests/{name}_mark.png");
    /// <summary>The same charge cut in metal, without its shield, for the few places where it stands alone and large.</summary>
    public static Texture2D Statue(string name) => Take($"crests/{name}_charge.png");
    public static Texture2D Small(HouseId h) => Icon(Name(h));
    /// <summary>Small prints of all provinces, side by side.</summary>
    public static Texture2D Places => Take(places); const string places = "footage/contact.webp";
    /// <summary>The empty shield, white, that carries a small charge.</summary>
    public static Texture2D Shield => Take("crests/shield.png");

    public static StyleBoxFlat Box(Color bg, int pad = 0, Color? border = null, int width = 1, int radius = 0)
    {
        var s = new StyleBoxFlat { BgColor = bg };
        s.SetContentMarginAll(pad); s.SetCornerRadiusAll(radius);
        if (border is { } b) { s.BorderColor = b; s.SetBorderWidthAll(width); }
        if (thin) { Keep(s); if (Wide) Callable.From(() => Widen(s)).CallDeferred(); }   // whoever made it may still give it a line of its own
        return s;
    }
    /// <summary>
    /// Whether lines of one pixel are drawn with two. In a window smaller than 1600 x 900 a line of one is thinner than a pixel, and without smooth edges it falls between two of them now and then. A frame would stand open.
    /// </summary>
    public static bool Wide { get; private set; }
    /// <summary>How thick a line has to be that a control draws by itself, so that it always meets a pixel and never more than one or two.</summary>
    public static float Hair { get; private set; } = 1;
    public static void Widen(float k) { bool on = k < .99f; Hair = on ? 1.02f / k : 1; if (on == Wide) return; Wide = on; foreach (var l in lines.ToArray()) if (l.TryGetTarget(out var o)) Widen(o); }
    /// <summary>A line that is a control of its own.</summary>
    public static T Thin<T>(T c) where T : Control { if (thin && c is ColorRect && (c.CustomMinimumSize.X == 1 || c.CustomMinimumSize.Y == 1)) { Keep(c); if (Wide) Widen(c); } return c; }
    static readonly bool thin = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility"; static readonly List<WeakReference<GodotObject>> lines = [];
    static void Keep(GodotObject o) { if (lines.Count % 2000 == 1999) lines.RemoveAll(l => !l.TryGetTarget(out var x) || !GodotObject.IsInstanceValid(x)); lines.Add(new(o)); }
    static void Widen(GodotObject o)
    {
        if (!GodotObject.IsInstanceValid(o)) return; int done = o.GetMeta("wide", 0).AsInt32(), now = 0; int Put(int i, float w) { if (Wide ? w == 1 : w == 2 && (done >> i & 1) == 1) { now |= Wide ? 1 << i : 0; return Wide ? 2 : 1; } now |= done & 1 << i; return (int)w; }
        if (o is StyleBoxFlat s) for (int i = 0; i < 4; i++) s.SetBorderWidth((Side)i, Put(i, s.GetBorderWidth((Side)i))); else if (o is ColorRect c) { var m = c.CustomMinimumSize; c.CustomMinimumSize = new(m.X is 1 or 2 ? Put(0, m.X) : m.X, m.Y is 1 or 2 ? Put(1, m.Y) : m.Y); }
        o.SetMeta("wide", now);
    }
}
