using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What somebody thinks of you, as their face shows it.</summary>
public enum Temper { Loyal, Doubtful, Hostile }

/// <summary>
/// The people of the game. Everybody is a painted picture in assets/people, cut out, in up to three moods (see tools/portraits). Here it is decided who has which face,
/// and Niche puts them into the arch of the design. A picture that is missing is replaced by another mood of the same person, and then by a relative.
/// </summary>
public static class Portrait
{
    // ------------------------------------------------------------ people of the great Houses

    /// <summary>How somebody feels about you, as far as it shows.</summary>
    public static Temper Mood(double loyalty) => loyalty >= 50 ? Temper.Loyal : loyalty >= Balance.Breaking ? Temper.Doubtful : Temper.Hostile;

    /// <summary>The portrait of a person, or an empty chair when there is nobody.</summary>
    public static TextureRect Of(Person? p, HouseId house, int width, Temper? temper = null) => new Niche(p == null ? [Chair] : Pictures(Key(p, house), temper ?? Mood(p.Loyalty)), width, Ui.Of(house), Ui.Ink(house), p == null ? 0 : Looks(Key(p, house)));
    /// <summary>What stands in the arch while nobody holds the office (see tools/portraits/chair.py).</summary>
    public const string Chair = "res://assets/rooms/chair.webp";

    static string Key(Person p, HouseId house) => Has(p) ? p.Face! : Own(p, house)[0];
    static bool Has(Person p) => p.Face is { Length: > 2 } f && char.IsDigit(f[^1]);
    /// <summary>
    /// Gives everybody in a match a face as soon as they are known. It is kept with the person, in every save too, so it stays for the whole match, whatever office they hold and whoever comes or goes around them.
    /// No two people of one House share a face.
    /// </summary>
    public static void Cast(GameState s)
    {
        foreach (var h in s.Houses) foreach (var p in h.Everyone.Where(p => !Has(p)).OrderBy(p => p.Id).ToList()) p.Face = Free(Own(p, h.Id), h.Everyone) ?? Own(p, h.Id)[0];
        // Whoever kneels to somebody at this screen has no House yet, and wears the plain black and gold of any Gold. If they are sent away, the next House sees the same person.
        // There are only two such men and two such women. The rare third one in a House comes in its dress.
        var asked = s.Houses.Where(h => h.Human).SelectMany(h => h.Decisions, (h, d) => (House: h, Who: d.Someone!)).Where(a => a.Who != null).ToList();
        foreach (var (h, p) in asked.Where(a => !Has(a.Who)))
        {
            int n = p.Id % 2 * 2 + (Props.Woman(p.Name) ? 1 : 2); string[] plain = [Any("gold", n), Any("gold", n + 2)];
            p.Face = Free(plain, s.Houses.SelectMany(x => x.Everyone).Concat(asked.Select(a => a.Who))) ?? Free(plain, h.Everyone) ?? Free(Own(p, h.Id), h.Everyone) ?? plain[0];
        }
    }
    static string? Free(string[] faces, IEnumerable<Person> others) { var taken = others.Select(p => p.Face).ToHashSet(); return faces.FirstOrDefault(f => !taken.Contains(f)); }
    /// <summary>
    /// The faces that suit a person of a House, the best one first: the House, the name (which tells man from woman) and the number choose them.
    /// Those who lead better than they scheme wear armor (1 to 3), the others court dress (4 to 6). First the three of their own kind, then the other three.
    /// </summary>
    static string[] Own(Person p, HouseId house)
    {
        string sex = $"{house.ToString().ToLowerInvariant()}_{(Props.Woman(p.Name) ? "f" : "m")}"; int first = p.Command > p.Cunning ? 1 : 4;
        return [.. Enumerable.Range(0, 6).Select(i => sex + ((i < 3 ? first : 5 - first) + (Math.Abs(p.Id) + i) % 3))];
    }
    /// <summary>Somebody who kneels and belongs to no House yet.</summary>
    public static TextureRect Stranger(Person p, int width) { string k = Key(p, HouseId.Augustus); return new Niche(Pictures(k, Temper.Loyal), width, Tint("gold"), Tint("gold"), Looks(k)); }

    // ------------------------------------------------------------ everybody else

    /// <summary>Somebody of a Color, for messages and events: "red", "silver", "obsidian" and so on. The number picks one of four, odd numbers are women.</summary>
    public static TextureRect Of(string color, int number, int width, Temper temper = Temper.Doubtful) { string k = Any(color, number); return new Niche(Pictures(k, temper), width, Tint(color), Tint(color), Looks(k)); }
    public static string Any(string color, int number) => $"{color}_{(Math.Abs(number) + 3) % 4 + 1}";
    static Color Tint(string color) => color switch
    {
        "gold" => new("e9c04c"), "silver" => new("d5dce6"), "white" => new("e8e6e0"), "copper" => new("d08a55"), "blue" => new("5aa6f2"), "yellow" => new("e4cf5a"), "green" => new("62d08c"), "violet" => new("b48ae8"), "orange" => new("f0953a"),
        "gray" => new("98a0ab"), "brown" => new("a87f58"), "obsidian" => new("a9a29c"), "pink" => new("f08cb4"), _ => new("e2503f"),
    };
    /// <summary>The steward of the House, who teaches new players: an old Copper with an exact mind, or a Pink. Only the frame has the metal of the House.</summary>
    public static TextureRect Steward(int width, bool pink = false) { string k = pink ? "steward_pink" : "steward_copper"; return new Niche(Pictures(k, Temper.Loyal), width, Tint(pink ? "pink" : "copper"), Ui.Accent, Looks(k)); }
    /// <summary>Somebody of the HC without any ground, or null while the picture is loading.</summary>
    public static Texture2D? Cutout(string speaker) => Take($"{Folder}speaker_{speaker}_loyal.webp");
    public static bool HasCutout(string speaker) => There($"speaker_{speaker}_loyal");

    // ------------------------------------------------------------ pictures

    const string Folder = "res://assets/people/";
    static readonly Dictionary<string, bool> there = []; static readonly Dictionary<string, (Texture2D? Picture, int Used)> loaded = []; static int uses; static readonly HashSet<string> asked = [];
    static bool There(string name) => there.TryGetValue(name, out bool b) ? b : there[name] = ResourceLoader.Exists($"{Folder}{name}.webp");
    static string Word(Temper t) => t switch { Temper.Loyal => "loyal", Temper.Doubtful => "doubtful", _ => "hostile" };
    /// <summary>The best picture there is for this face in this mood: another mood if it must be, then somebody who could be a relative.</summary>
    static string[] Pictures(string key, Temper t)
    {
        Temper[] moods = t == Temper.Doubtful ? [t, Temper.Loyal, Temper.Hostile] : [t, Temper.Doubtful, t == Temper.Loyal ? Temper.Hostile : Temper.Loyal]; string stem = key[..^1]; int n = key[^1] - '0';
        string other = stem[..^1] + (stem[^1] == 'm' ? 'f' : 'm');
        IEnumerable<string> kin = char.IsDigit(key[^1]) ? [key, .. Enumerable.Range(1, 5).Select(i => stem + ((n - 1 + i) % 6 + 1)), .. Enumerable.Range(1, 6).Select(i => other + i)] : key.StartsWith("steward_") ? [key, .. Enumerable.Range(1, 4).Select(i => $"{key[8..]}_{i}")] : [key];
        return kin.SelectMany(_ => moods, (k, m) => $"{k}_{Word(m)}").Where(There).Take(1).Select(f => $"{Folder}{f}.webp").ToArray();
    }
    /// <summary>Which way a face looks: 1 to the right, −1 to the left (see the poses in tools/portraits/cast.py).</summary>
    static int Looks(string key) => key switch { "steward_copper" => 1, "steward_pink" => -1, _ when !char.IsDigit(key[^1]) => 0, _ => (key[^1] - '0') % 2 == 1 != (key[^2] == 'f') ? 1 : -1 };
    /// <summary>A picture out of the cache, or null while it is read in the background. Everybody asks again until it is there.</summary>
    public static Texture2D? Take(string path)
    {
        if (loaded.TryGetValue(path, out var t)) { loaded[path] = (t.Picture, ++uses); return t.Picture; }
        if (!asked.Contains(path)) { if (!ResourceLoader.Exists(path) || ResourceLoader.LoadThreadedRequest(path, "Texture2D") != Error.Ok) { loaded[path] = (null, ++uses); return null; } asked.Add(path); return null; }
        var s = ResourceLoader.LoadThreadedGetStatus(path); if (s == ResourceLoader.ThreadLoadStatus.InProgress) return null; asked.Remove(path);
        // Each takes some megabytes, and a long match knows many people. Those that nobody has asked for the longest go first, and whoever is on the screen keeps theirs.
        if (loaded.Count >= 40) foreach (string old in loaded.OrderBy(l => l.Value.Used).Take(10).Select(l => l.Key).ToList()) loaded.Remove(old);
        var got = s == ResourceLoader.ThreadLoadStatus.Loaded ? ResourceLoader.LoadThreadedGet(path) as Texture2D : null; loaded[path] = (got, ++uses); return got;
    }
#if DEBUG
    /// <summary>One sheet with many portraits, to judge them side by side: 0 the Houses, 1 the Colors, 2 a few large ones, 3 small ones.</summary>
    public static Control Sheet4Test(int page)
    {
        var grid = new GridContainer { Columns = page == 1 ? 14 : 12 }; grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8); string[] colors = ["gold", "silver", "white", "copper", "blue", "yellow", "green", "violet", "orange", "gray", "brown", "obsidian", "pink", "red"];
        if (page == 1) for (int n = 1; n < 5; n++) foreach (var c in colors) grid.Add(Of(c, n, 104, (Temper)(n % 3)));
        else if (page == 2) { grid.Columns = 5; grid.Add(Steward(280)); grid.Add(Steward(280, true)); foreach (var t in Enum.GetValues<Temper>()) grid.Add(Of(new Person { Id = 3, Name = "Domitia", Command = 7 }, HouseId.Augustus, 280, t)); foreach (var c in new[] { "red", "blue", "obsidian", "gray", "pink" }) grid.Add(Of(c, 2, 280)); }
        else foreach (var h in Enum.GetValues<HouseId>()) for (int k = 0; k < 12; k++) { string key = $"{h.ToString().ToLowerInvariant()}_{(k < 6 ? "m" : "f")}{k % 6 + 1}"; grid.Add(new Niche(Pictures(key, Temper.Loyal), page == 3 ? 62 : 116, Ui.Of(h), Ui.Ink(h), Looks(key))); }
        return grid;
    }
#endif
}

/// <summary>
/// The arch in which somebody stands: a dark ground with a breath of their color, a thin frame in the metal of the House. Small ones come closer to the face, so that it fills the arch.
/// The picture is read in the background and appears softly, so that no window waits for it.
/// </summary>
public partial class Niche : TextureRect
{
    /// <summary>True while nobody has painted this person.</summary>
    public bool Bare => path == "";
    static ImageTexture? blank; readonly string path = ""; readonly ShaderMaterial? look; float shown;
    public Niche() { }
    public Niche(string[] picture, int width, Color hue, Color metal, int looks)
    {
        if (blank == null) { var i = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8); i.Fill(Colors.White); blank = ImageTexture.CreateFromImage(i); }
        Texture = blank; ExpandMode = ExpandModeEnum.IgnoreSize; StretchMode = StretchModeEnum.Scale; CustomMinimumSize = new(width, width * 1.2f); this.Quiet().Mid(); SetMeta("looks", looks); path = picture.FirstOrDefault() ?? "";
        look = MapArt.Material("portrait"); look.SetShaderParameter("wide", (float)width); look.SetShaderParameter("hue", hue); look.SetShaderParameter("metal", metal); look.SetShaderParameter("thin", width < 100 ? 1.2f : 1.6f); look.SetShaderParameter("light", width < 100 ? 1.16f : 1.05f); Material = look;
        look.SetShaderParameter("part", path == Portrait.Chair ? new Vector4(0, -.02f, 1, 1) : Part(path.GetFile().GetBaseName(), Math.Clamp((width - 90) / 130f, 0, 1))); if (path == Portrait.Chair) look.SetShaderParameter("light", 1.3f); SetProcess(path != ""); if (path != "") Try(true);
    }
    /// <summary>The piece of a picture that is seen: the whole breast at 220 and more, head and collar at 90 and less. All eyes lie on one line, all heads have one size, and there is air above the hair.</summary>
    static Vector4 Part(string who, float k)
    {
        const float eyes = .325f; var (right, down, grow) = PortraitEyes.Of(who); float all = Mathf.Lerp(.70f, .94f, k), top = Mathf.Lerp(-.004f, -.02f, k), size = Math.Min(all / Math.Clamp(grow, .95f, 1.08f), 1);
        // Somebody who looks aside keeps a part of the way that the head has turned, and no picture shows its edge.
        return new(Math.Clamp(.5f + right * .6f - size / 2, 0, 1 - size), Math.Min(eyes + down + (top - eyes) * size / all, 1 - size), size, size);
    }
    void Try(bool now) { if (Portrait.Take(path) is not { } t) { if (!now && !ResourceLoader.Exists(path)) SetProcess(false); return; } if (now) shown = 1; look!.SetShaderParameter("face", t); look.SetShaderParameter("shown", shown); got = true; if (now) SetProcess(false); }
    bool got;
    public override void _Process(double d) { if (!got) { Try(false); return; } shown = Math.Min(1, shown + (float)d * 6); look!.SetShaderParameter("shown", shown); if (shown >= 1) SetProcess(false); }
}
