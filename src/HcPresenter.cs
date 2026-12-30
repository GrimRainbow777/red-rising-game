using System.Text.RegularExpressions;
using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// Those who stand in front of the pictures of the HC, cut out along their outline. This is the only place that knows where their portraits come from:
/// a file assets/people/speaker_KEY_loyal.webp wins over the painted face. They are made in the background, so that nobody waits for a face.
/// </summary>
public static partial class HcPresenter
{
    /// <summary>The picture is this much wider than high, with the head in the middle, room above it for tall hair, and the shoulders whole.</summary>
    public const float Aspect = 140f / 137;
    static readonly Dictionary<string, Task<Image>> work = []; static readonly Dictionary<string, Texture2D?> done = []; static readonly Dictionary<string, bool> shot = [];
    /// <summary>A rendered portrait, 640 x 768, cut out. As soon as the file is there it is used instead of the painted face.</summary>
    static string Shot(string key) => $"res://assets/people/speaker_{key}_loyal.webp";
    /// <summary>True when somebody has rendered this face.</summary>
    public static bool Rendered(string key) => key != "" && (shot.TryGetValue(key, out bool has) ? has : shot[key] = ResourceLoader.Exists(Shot(key)));

    /// <summary>The figure for a key of Broadcast.Who, without any ground behind it, or null while it is being painted and for a key that has no face.</summary>
    public static Texture2D? Presenter(string key, int width)
    {
        string name = $"{key} {width}"; if (done.TryGetValue(name, out var t)) return t; if (!Exists(key)) return null;
        if (!work.TryGetValue(name, out var w)) { bool real = Rendered(key); work[name] = Task.Run(() => real ? Frame(key, width) : Paint(key, width)); return null; }
        if (!w.IsCompleted) return null; work.Remove(name); return done[name] = w.IsCompletedSuccessfully ? ImageTexture.CreateFromImage(w.Result) : null;
    }
    public static bool Exists(string key) => key == "helm" || faces.ContainsKey(key) || Rendered(key);
    /// <summary>Those who sit around the Evening Table. Everybody else speaks alone.</summary>
    public static readonly string[] Table = ["guest1", "guest2", "guest3", "guest4"];

    static readonly Dictionary<string, Face> faces = new()
    {
        ["amarant"] = new() { Woman = true, Hair = 3, Jaw = 2, Dress = 4, Skin = "#ecd2c2", Locks = "#cbb8e0", Eyes = "#9a68e0", Lips = "#9a4a68", Cloth = "#3b2160", Lining = "#7e58b8", Trim = "#dcc6f4", Temper = Temper.Loyal },
        ["pell"] = new() { Hair = 1, Jaw = 2, Dress = 2, Tilt = 3, Skin = "#e6c2a4", Locks = "#5e3a8e", Eyes = "#a774e8", Cloth = "#241638", Lining = "#7340a8", Trim = "#d9b45a", Temper = Temper.Loyal },
        ["harrow"] = new() { Hair = 6, Jaw = 1, Dress = 8, Age = 1, Beard = 1, Scar = true, Skin = "#c9a288", Locks = "#6d665f", Eyes = "#8d9aa8", Cloth = "#30353c", Lining = "#565d66", Trim = "#a7afb9", Temper = Temper.Doubtful },
        ["flamma"] = new() { Hair = 0, Jaw = 2, Dress = 0, Tilt = -3, Skin = "#f0cdbb", Locks = "#e8a0b4", Eyes = "#e88aa6", Lips = "#cf6a78", Cloth = "#5a1f38", Lining = "#c0587e", Trim = "#f3cf8a", Temper = Temper.Loyal },
        ["lorne"] = new() { Woman = true, Hair = 1, Age = 1, Dress = 4, Skin = "#e2c6b0", Locks = "#c3cad4", Eyes = "#b9c6d6", Cloth = "#333a46", Lining = "#8894a6", Trim = "#e6ecf4", Temper = Temper.Doubtful },
        ["throne"] = new() { Woman = true, Hair = 6, Jaw = 1, Dress = 7, Age = 1, Skin = "#d9b48a", Locks = "#d9b04a", Eyes = "#e8b32e", Cloth = "#1d1a16", Lining = "#6a5120", Trim = "#e6b84a", Temper = Temper.Hostile },
        ["guest1"] = new() { Hair = 0, Age = 2, Dress = 0, Beard = 2, Skin = "#dcb698", Locks = "#c3cad4", Eyes = "#b9c6d6", Cloth = "#39404c", Lining = "#7c8898", Trim = "#dbe2ec" },
        ["guest2"] = new() { Woman = true, Hair = 7, Jaw = 1, Dress = 4, Skin = "#caa084", Locks = "#8a5cc0", Eyes = "#a774e8", Cloth = "#3a2458", Lining = "#6a44a0", Trim = "#cdb2f0", Temper = Temper.Hostile },
        ["guest3"] = new() { Hair = 5, Dress = 8, Skin = "#d9c4a8", Locks = "#2c2a26", Eyes = "#4fd07a", Cloth = "#1c3428", Lining = "#2f6a48", Trim = "#62d08c" },
        ["guest4"] = new() { Woman = true, Hair = 2, Age = 1, Dress = 0, Skin = "#e0b896", Locks = "#a65a2c", Eyes = "#c4743a", Cloth = "#4a2c1c", Lining = "#8a4f2c", Trim = "#d99a62", Temper = Temper.Loyal },
    };

    /// <summary>
    /// Puts a rendered portrait into the same picture that the painted ones have, as high as it is. Its shoulders end at the edges of the photograph, and nobody may see a straight cut in a room without a frame,
    /// so they fade out there. The head never reaches that far.
    /// </summary>
    static Image Frame(string key, int width)
    {
        var i = ResourceLoader.Load<Texture2D>(Shot(key)).GetImage(); if (i.IsCompressed()) i.Decompress(); i.ClearMipmaps(); i.Convert(Image.Format.Rgba8); int high = (int)MathF.Round(width / Aspect), wide = high * i.GetWidth() / i.GetHeight(), soft = wide / 7; if (i.GetHeight() != high) i.Resize(wide, high, Image.Interpolation.Lanczos);
        var from = i.GetData(); var to = new byte[width * high * 4]; int left = (width - wide) / 2;
        for (int y = 0; y < high; y++)
        {
            float cutLeft = from[(y * wide + 1) * 4 + 3] / 255f, cutRight = from[(y * wide + wide - 2) * 4 + 3] / 255f; static float Fade(float x, float cut) { x = Math.Clamp(x, 0, 1); return 1 - cut * (1 - x * x * (3 - 2 * x)); }
            for (int x = 0; x < wide; x++) { int a = (y * wide + x) * 4, b = (y * width + x + left) * 4; to[b] = from[a]; to[b + 1] = from[a + 1]; to[b + 2] = from[a + 2]; to[b + 3] = (byte)(from[a + 3] * Fade(x / (float)soft, cutLeft) * Fade((wide - 1 - x) / (float)soft, cutRight)); }
        }
        var whole = Image.CreateFromData(width, high, false, Image.Format.Rgba8, to); whole.FixAlphaEdges(); whole.GenerateMipmaps(); return whole;
    }
    static Image Paint(string key, int width)
    {
        string svg = key == "helm" ? Helm : Cut(PortraitArt.Draw(faces[key] with { Temper = faces[key].Temper }, "#000000", "#000000")); var i = new Image(); i.LoadSvgFromString(svg, width / 140f); i.Convert(Image.Format.Rgba8); i.FixAlphaEdges(); i.GenerateMipmaps(); return i;
    }
    /// <summary>Takes the niche away: the wall with its light, the frame, and the edge at which the shoulders end.</summary>
    static string Cut(string svg)
    {
        svg = svg.Replace("""viewBox="0 0 100 120" width="100" height="120" """.TrimEnd(), """viewBox="-20 -16 140 137" width="140" height="137" """.TrimEnd()); int from = svg.IndexOf("</defs>") + 7, to = svg.IndexOf("<g clip-path=\"url(#n)\">"), wall = svg.IndexOf("<g transform=\"translate(-10.5", Math.Max(0, to)); if (from < 7 || to < 0 || wall < 0) return svg; svg = svg[..from] + "<g>" + svg[wall..];
        return Last().Replace(svg, "</svg>");
    }
    [GeneratedRegex("""<path d="M2,121[^>]*/></svg>$""")] private static partial Regex Last();

    /// <summary>The voice of the stolen signal: a hood, a helmet with the rays of a spiked sun, and two burning eyes.</summary>
    static string Helm => """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="-20 -16 140 137" width="140" height="137"><defs>
        <linearGradient id="m" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#6a2620"/><stop offset=".32" stop-color="#2c1718"/><stop offset=".7" stop-color="#160d0f"/><stop offset="1" stop-color="#3a1716"/></linearGradient>
        <linearGradient id="k" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#34201f"/><stop offset="1" stop-color="#0c090a"/></linearGradient>
        <linearGradient id="s" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#2a1415"/><stop offset="1" stop-color="#a8392c"/></linearGradient></defs>
        <path d="M-20,121 C-17,101 2,93 20,87 L36,78 H64 L80,87 C98,93 117,101 120,121 Z" fill="url(#k)"/><path d="M22,86 C30,99 41,105 50,106 C59,105 70,99 78,86 L70,80 H30 Z" fill="#1d1213"/><path d="M22,86 C30,99 41,105 50,106 C59,105 70,99 78,86" fill="none" stroke="#6b2a24" stroke-width="1.2"/><path d="M4,121 C6,110 12,102 20,96 M34,121 C33,115 34,111 37,107 M96,121 C94,110 88,102 80,96" fill="none" stroke="#070506" stroke-width="1.4"/>
        <g fill="url(#s)"><path d="M47,24 L50,-1 L53,24 Z"/><path d="M39.5,25.6 L33.4,4.5 L45,23.6 Z"/><path d="M60.5,25.6 L66.6,4.5 L55,23.6 Z"/><path d="M34,30.4 L18.5,13.4 L38.4,26.4 Z"/><path d="M66,30.4 L81.5,13.4 L61.6,26.4 Z"/><path d="M31,37.4 L9.4,27.8 L33.4,32 Z"/><path d="M69,37.4 L90.6,27.8 L66.6,32 Z"/><path d="M30.2,45 L13.6,42.6 L30.4,39.6 Z"/><path d="M69.8,45 L86.4,42.6 L69.6,39.6 Z"/></g>
        <path d="M30,46 C28,29 37,20 50,20 C63,20 72,29 70,46 L68.6,62 C67.6,71 63,78 58,82 L54.6,74 L53.6,62 L50,58 L46.4,62 L45.4,74 L42,82 C37,78 32.4,71 31.4,62 Z" fill="url(#m)"/><path d="M42.4,64 L46.4,62 L50,58 L53.6,62 L57.6,64 L56,79 L50,84 L44,79 Z" fill="#050304"/>
        <path d="M47.6,20 H52.4 L51.6,56 L50,58.4 L48.4,56 Z" fill="#7a2d25"/><path d="M50,20 H52.4 L51.6,56 L50,58.4 Z" fill="#2c1415"/><path d="M29.6,43.6 C36,39.6 43,40.6 47.8,45.4 L47.8,48.4 C43,44 36,43 30,46.8 Z" fill="#8a3329"/><path d="M70.4,43.6 C64,39.6 57,40.6 52.2,45.4 L52.2,48.4 C57,44 64,43 70,46.8 Z" fill="#4a1d1b"/>
        <path d="M33,48.6 C38,45.6 43.4,46.6 47,50.4 C43,54.6 36.6,54.2 33,48.6 Z M67,48.6 C62,45.6 56.6,46.6 53,50.4 C57,54.6 63.4,54.2 67,48.6 Z" fill="#040203"/><path d="M36.6,49.4 C39.4,48 42.6,48.6 44.8,50.6 C42,52 39,51.8 36.6,49.4 Z M63.4,49.4 C60.6,48 57.4,48.6 55.2,50.6 C58,52 61,51.8 63.4,49.4 Z" fill="#ff5a34"/><path d="M39.6,49.6 L43.4,50.4 M60.4,49.6 L56.6,50.4" stroke="#ffd9a0" stroke-width=".9" stroke-linecap="round"/>
        <path d="M35,59 V69 M38,60 V73 M41,61 V76 M65,59 V69 M62,60 V73 M59,61 V76" stroke="#090506" stroke-width="1.1"/><path d="M30.2,46 L31.6,62 C32.6,71 37.2,78 42,82" fill="none" stroke="#b9473a" stroke-width=".8"/></svg>
        """;
}
