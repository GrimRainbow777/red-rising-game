using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Portraits of the people of the game. Nothing is stored on disk: the number and the name of a person pick face, hair and clothes, so the same
/// person always looks the same, while the mood of the face follows their loyalty. PortraitArt draws, and every picture is painted once,
/// with the crest of the House and the Sigil of the Color on the breast.
/// </summary>
public static class Portrait
{
    const float Aspect = 1.2f, Detail = 4;
    static readonly Dictionary<string, Texture2D> painted = [];

    // ------------------------------------------------------------ people of the great Houses

    /// <summary>Cloth, lining and trim of a House as its people wear them, and the wall behind them.</summary>
    static (string Cloth, string Lining, string Trim, string Wall) Wardrobe(HouseId h) => h switch
    {
        HouseId.Augustus => ("#1a1512", "#94191c", "#e3b544", "#523a12"), HouseId.Bellona => ("#16244a", "#2c62b8", "#cfd9ea", "#1c3766"), HouseId.Julii => ("#141214", "#d9600f", "#f3a34a", "#53290c"),
        HouseId.Lune => ("#dcd5c6", "#a87a24", "#e0b040", "#3a2a66"), HouseId.Telemanus => ("#33211a", "#8a1f1d", "#cf9a62", "#4a1a16"), _ => ("#8995a0", "#3b4854", "#dfe8ee", "#2f3f4d"),
    };
    // Many shades of gold, from ash to bronze. The oldest turn pale.
    static readonly string[] golds = ["#e7c15c", "#c98d34", "#f0dca4", "#d9a441", "#b0742c", "#f2cd68", "#d3b06a", "#a86a2a"], skins = ["#e8c19b", "#dba77c", "#f0d2b2", "#c98f63", "#e2b48c"], irises = ["#e8b32e", "#f0c14c", "#d39a1e", "#f3cf6a"];

    /// <summary>How somebody feels about you, as far as it shows.</summary>
    public static Temper Mood(double loyalty) => loyalty >= 50 ? Temper.Loyal : loyalty >= Balance.Breaking ? Temper.Doubtful : Temper.Hostile;

    /// <summary>The portrait of a person, or an empty niche when there is nobody.</summary>
    public static TextureRect Of(Person? p, HouseId house, int width, Temper? temper = null)
    {
        var ink = "#" + Ui.Ink(house).ToHtml(false); if (p == null) return Show($"empty {house}", width, () => PortraitArt.Draw(null, Wardrobe(house).Wall, ink), null, null, default);
        var f = Gold(p, house) with { Temper = temper ?? Mood(p.Loyalty), Frame = ink }; return Show($"{p.Id} {p.Name} {house} {p.Office} {f.Temper}", width, () => PortraitArt.Draw(f, f.Wall, f.Frame), house, "gold", Color.FromHtml(f.Trim), f.Mirror);
    }
    static Face Gold(Person p, HouseId house)
    {
        // Different steps for each trait, so that the three people of a House, who have numbers in a row, never look alike.
        int h = (int)house, n = p.Id * 7 + h * 3 + p.Name.Sum(c => c), a = p.Id + h; bool woman = p.Name.Split(' ')[0][^1] is 'a' or 'e'; var (cloth, lining, trim, wall) = Wardrobe(house);
        int age = (n / 3 + a) % 3, hair = (a * 3 + n) % 8, beard = woman ? 0 : new[] { 0, 0, 1, 0, 2, 0 }[(a * 5 + n) % 6];
        // The families have their ways: curls in House Bellona, shaved heads and great red beards in House Telemanus.
        if (house == HouseId.Bellona && a % 2 == 0) hair = woman ? 6 : 2; if (!woman && hair == 5 && house != HouseId.Telemanus) hair = 0; string locks = golds[(a * 5 + n / 2) % golds.Length];
        if (house == HouseId.Telemanus) { locks = new[] { "#c8622a", "#d98a3a", "#b4501f" }[a % 3]; if (!woman) (hair, beard) = (5, a % 3 == 0 ? 3 : 2); } if (age == 2) locks = PortraitArt.Mix(locks, "#efe6d2", .5);
        int dress = house == HouseId.Raa ? p.Office == Office.Imperator ? 1 : 0 : p.Office switch { Office.Imperator => a % 3 == 0 ? 2 : 1, Office.Politico => woman && a % 2 == 0 ? 4 : 0, _ => house is HouseId.Telemanus or HouseId.Bellona ? 3 : 2 };
        return new Face
        {
            Woman = woman, Age = age, Hair = hair, Beard = beard, Jaw = (a + n) % 3, Dress = dress, Tilt = new[] { -3, 2, 0, 3, -2 }[(a + n / 5) % 5], Mirror = a % 2 == 1, Ornate = house is HouseId.Augustus or HouseId.Lune, Scar = p.Blade >= 5 || p.Command >= 7,
            Skin = skins[(a * 2 + n) % skins.Length], Locks = locks, Eyes = irises[(a + n) % irises.Length], Cloth = cloth, Lining = lining, Trim = trim, Wall = wall,
        };
    }

    // ------------------------------------------------------------ everybody else

    /// <summary>Somebody of a Color, for messages and events: "red", "silver", "obsidian" and so on. The number picks one of several.</summary>
    public static TextureRect Of(string color, int number, int width, Temper temper = Temper.Doubtful)
    {
        var f = Folk(color, number) with { Temper = temper }; return Show($"{color} {number} {temper}", width, () => PortraitArt.Draw(f, f.Wall, f.Frame), null, color, Color.FromHtml(f.Trim), f.Mirror);
    }
    static Face Folk(string color, int n)
    {
        n = Math.Abs(n); bool woman = n % 2 == 1; int age = (n / 2 + 1) % 3, hair = new[] { 0, 6, 1, 4 }[n / 2 % 4]; string skin = skins[n * 3 % skins.Length]; if (woman) hair = new[] { 4, 2, 5, 7 }[n / 2 % 4];
        var f = new Face { Woman = woman, Age = age, Hair = hair, Skin = skin, Jaw = n % 3, Tilt = new[] { -2, 2, 0 }[n % 3], Mirror = n / 2 % 2 == 1 };
        return color switch
        {
            // Small, weathered, with hair and eyes like rust.
            "red" => f with { Skin = PortraitArt.Mix(skin, "#b0603c", .28), Locks = "#a8431f", Eyes = "#b5512a", Beard = woman ? 0 : n % 4 == 0 ? 1 : 2, Dress = 6, Cloth = "#5c2a20", Lining = "#7d3a2a", Trim = "#c96a4a", Wall = "#46201a", Frame = "#e2503f" },
            "gray" => f with { Skin = PortraitArt.Mix(skin, "#8a7a70", .18), Locks = "#6d665f", Eyes = "#8d9aa8", Hair = woman ? 5 : 6, Dress = 8, Cloth = "#2c3036", Lining = "#4a5058", Trim = "#98a0ab", Wall = "#30363f", Frame = "#98a0ab", Scar = n % 3 == 0, Beard = woman ? 0 : 1 },
            "blue" => f with { Hair = woman ? 8 : 5, Skin = PortraitArt.Mix(skin, "#cfd6e0", .42), Locks = "#7d8ea6", Eyes = "#4fb4ff", Marks = "#7cc8ff", Jaw = 2, Beard = 0, Dress = 5, Cloth = "#152a4a", Lining = "#2a5590", Trim = "#5aa6f2", Wall = "#16305a", Frame = "#5aa6f2" },
            "copper" => f with { Locks = "#a65a2c", Eyes = "#c4743a", Dress = 0, Cloth = "#4a2c1c", Lining = "#8a4f2c", Trim = "#d99a62", Wall = "#4a2a1a", Frame = "#d08a55", Beard = 0 },
            "silver" => f with { Locks = "#c3cad4", Eyes = "#b9c6d6", Dress = woman ? 4 : 0, Cloth = "#39404c", Lining = "#7c8898", Trim = "#dbe2ec", Wall = "#38414f", Frame = "#d5dce6", Beard = woman ? 0 : n % 4 == 0 ? 2 : 0 },
            "white" => f with { Locks = "#f0eee8", Eyes = "#dfe4e8", Skin = PortraitArt.Mix(skin, "#f4efe8", .5), Hair = woman ? 0 : 7, Dress = 7, Cloth = "#e4e1da", Lining = "#c9c4b8", Trim = "#fffdf6", Wall = "#4b4a50", Frame = "#e8e6e0" },
            "yellow" => f with { Locks = "#8a6a2c", Eyes = "#d8c23a", Dress = 7, Cloth = "#c9a93c", Lining = "#8a6f1e", Trim = "#f4e08a", Wall = "#4c4218", Frame = "#e4cf5a" },
            "green" => f with { Locks = "#2c2a26", Eyes = "#4fd07a", Hair = 5, Skin = PortraitArt.Mix(skin, "#d8dccb", .2), Dress = 8, Cloth = "#1c3428", Lining = "#2f6a48", Trim = "#62d08c", Wall = "#18382a", Frame = "#62d08c", Beard = 0 },
            "violet" => f with { Locks = "#7a56a8", Eyes = "#a774e8", Dress = woman ? 4 : 2, Cloth = "#3a2458", Lining = "#6a44a0", Trim = "#cdb2f0", Wall = "#33204e", Frame = "#b48ae8" },
            "orange" => f with { Skin = PortraitArt.Mix(skin, "#b87848", .2), Locks = "#c8691e", Eyes = "#e08a2a", Dress = 6, Cloth = "#8a4a16", Lining = "#5a3a22", Trim = "#f0a24a", Wall = "#4a2a10", Frame = "#f0953a", Beard = woman ? 0 : 1 },
            "brown" => f with { Skin = PortraitArt.Mix(skin, "#8a5a3a", .35), Locks = "#4e3220", Eyes = "#7a5232", Dress = 5, Jaw = 1, Cloth = "#3c2a1e", Lining = "#5e4430", Trim = "#a87f58", Wall = "#38281c", Frame = "#a87f58" },
            "obsidian" => f with { Skin = "#e6ddd6", Locks = "#f2f0ea", Eyes = "#17151a", Marks = "#39506e", Jaw = 1, Hair = woman ? 4 : 7, Beard = woman ? 0 : 3, Dress = 3, Cloth = "#1c1c22", Lining = "#5a5450", Trim = "#8f8a86", Wall = "#2a2c34", Frame = "#aeb2bc", Scar = true },
            "pink" => f with { Skin = PortraitArt.Mix(skin, "#f4d0c4", .4), Locks = woman ? "#d98fa4" : "#e2c6b4", Eyes = "#e88aa6", Lips = "#cf6a78", Jaw = 2, Age = 0, Hair = woman ? 0 : 1, Dress = woman ? 4 : 0, Cloth = "#4a2436", Lining = "#a8506e", Trim = "#f0b4c4", Wall = "#4a2234", Frame = "#e88aa6" },
            _ => f with { Locks = golds[n % golds.Length], Eyes = irises[n % irises.Length], Dress = woman ? 4 : 2, Cloth = "#1c1a18", Lining = "#7a5a1c", Trim = "#e3b544", Wall = "#46371a", Frame = "#e9c04c", Scar = n % 3 == 0 },
        };
    }

    /// <summary>The steward of the House, who teaches new players: an old Copper with an exact mind, or a Pink who has seen three generations of Golds. Only the seam has the color of the House.</summary>
    public static TextureRect Steward(int width, bool pink = false)
    {
        string seam = "#" + Ui.Accent.ToHtml(false); var f = pink ? Folk("pink", 0) with { Age = 2, Hair = 0, Locks = "#e9dcd6", Dress = 5, Jaw = 0, Trim = seam, Tilt = -3 } : Folk("copper", 0) with { Age = 2, Hair = 0, Beard = 2, Locks = "#c98a5c", Dress = 5, Jaw = 0, Cloth = "#3f2417", Trim = seam, Tilt = -3 };
        return Show($"steward {pink} {seam}", width, () => PortraitArt.Draw(f with { Temper = Temper.Loyal, Mirror = false }, f.Wall, f.Frame), null, pink ? "pink" : "copper", Color.FromHtml(f.Frame));
    }

    // ------------------------------------------------------------ painting

    static TextureRect Show(string key, int width, Func<string> draw, HouseId? crest, string? sigil, Color metal, bool mirror = false)
    {
        // Each takes about a megabyte, and a long match knows many people. Those on the screen keep theirs.
        if (painted.Count > 90) painted.Clear();
        if (!painted.TryGetValue(key, out var t)) painted[key] = t = Paint(draw(), crest, sigil, metal, mirror);
        var r = Kit.Picture(t, width, Colors.White); r.CustomMinimumSize = new(width, width * Aspect); return r;
    }
    static ImageTexture Paint(string svg, HouseId? crest, string? sigil, Color metal, bool mirror)
    {
        var i = new Image(); i.LoadSvgFromString(svg, Detail); i.Convert(Image.Format.Rgba8);
        // The crest is pinned to the shoulder that lies in the light of the room, the Sigil to the other one.
        if (crest is { } h) Pin(i, Ui.Crest(h), mirror ? 20 : 80, 105, 19, null); if (sigil != null) Pin(i, Ui.Icon(sigil), crest == null ? mirror ? 22 : 78 : mirror ? 79 : 21, crest == null ? 106 : 107, crest == null ? 13 : 14, metal.Lightened(.25f));
        i.GenerateMipmaps(); return ImageTexture.CreateFromImage(i);
    }
    static void Pin(Image on, Texture2D what, float x, float y, float size, Color? tint)
    {
        var p = (Image)what.GetImage().Duplicate(); if (p.IsCompressed()) p.Decompress(); p.ClearMipmaps(); p.Convert(Image.Format.Rgba8); int n = (int)(size * Detail); while (p.GetWidth() >= n * 2) p.ShrinkX2(); p.Resize(n, n, Image.Interpolation.Bilinear);
        void Put(Color? c, float dx, float dy) { var q = p; if (c is { } ink) { var b = p.GetData(); for (int k = 0; k < b.Length; k += 4) { b[k] = (byte)ink.R8; b[k + 1] = (byte)ink.G8; b[k + 2] = (byte)ink.B8; b[k + 3] = (byte)(b[k + 3] * ink.A); } q = Image.CreateFromData(n, n, false, Image.Format.Rgba8, b); } on.BlendRect(q, new Rect2I(0, 0, n, n), new Vector2I((int)(x * Detail - n / 2f + dx), (int)(y * Detail - n / 2f + dy))); }
        Put(new Color(0, 0, 0, .55f), 2, 3); Put(tint, 0, 0);
    }
#if DEBUG
    /// <summary>One sheet with many portraits, to judge them side by side.</summary>
    public static Control Sheet4Test(int page)
    {
        var grid = new GridContainer { Columns = page == 1 ? 13 : 12 }; grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8);
        if (page == 1) for (int n = 0; n < 5; n++) foreach (var c in new[] { "gold", "silver", "white", "copper", "blue", "yellow", "green", "violet", "orange", "gray", "brown", "obsidian", "pink" }) grid.Add(Of(c, n, 110, (Temper)(n % 3)));
        else if (page == 2) { grid.Columns = 5; grid.Add(Steward(280)); grid.Add(Steward(280, true)); foreach (var t in Enum.GetValues<Temper>()) grid.Add(Of(new Person { Id = 3, Name = "Domitia", Office = Office.Imperator, Blade = 7 }, HouseId.Augustus, 280, t)); foreach (var h in new[] { HouseId.Bellona, HouseId.Telemanus, HouseId.Julii, HouseId.Lune, HouseId.Raa }) grid.Add(Of(new Person { Id = (int)h * 3, Name = Lore.Names(h)[0], Office = Office.Heir, Blade = 7 }, h, 280, Temper.Loyal)); }
        else foreach (var h in Enum.GetValues<HouseId>()) for (int k = 0; k < 12; k++) grid.Add(Of(new Person { Id = (int)h * 3 + k % 3 + k / 3 * 18, Name = Lore.Names(h)[k], Office = (Office)(k % 3), Loyalty = 20 + k * 27 % 80, Blade = 3 + k % 5 }, h, 116));
        return grid;
    }
#endif
}
