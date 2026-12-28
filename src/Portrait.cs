using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Faceless busts in a stone niche, cut from a few flat tones of the House color. Nothing is stored on disk: every person's number picks
/// hair, clothes, tilt and the side the light comes from, so the same person always looks the same. The busts are written as vector art and
/// painted once, which keeps their edges smooth at every size.
/// </summary>
public static class Portrait
{
    const float Aspect = 1.2f, Detail = 3;
    static readonly Dictionary<(int, HouseId), Texture2D> painted = [];

    /// <summary>The portrait of a person, or an empty niche when there is nobody.</summary>
    public static TextureRect Of(Person? p, HouseId house, int width)
    {
        var key = (p?.Id ?? -1, house); if (!painted.TryGetValue(key, out var t)) painted[key] = t = Paint(Draw(p?.Id, house));
        var r = Kit.Picture(t, width, Colors.White); r.CustomMinimumSize = new(width, width * Aspect); return r;
    }
    static ImageTexture Paint(string svg) { var i = new Image(); i.LoadSvgFromString(svg, Detail); i.GenerateMipmaps(); return ImageTexture.CreateFromImage(i); }

    // Everything is drawn on a sheet of 100 x 120 with the light from the left. Hair has a part behind the neck and a part over the face.
    const string Arch = "M2,121 V50 A48,48 0 0 1 98,50 V121";
    static readonly (string Back, string Front)[] Hair =
    [
        // Cropped.
        ("", "M33.5,44 C31,30 34,17 50,16.5 C66,17 69,30 66.5,45 C66.5,40 65,36 63,33.5 C56,30.5 45,30.5 38,33 C35.5,36 34,40 33.5,44 Z"),
        // Swept back to the nape.
        ("M64,28 C75,32 75,50 71,62 C69,69 66,74 60,77 L56,60 Z", "M34,41 C29,24 38,12 53,12.5 C68,13 74,26 71,44 C70,52 69,56 67,58 C67.5,50 67,42 63,36 C57,30 46,31 40,29 C36,32 35,37 34,41 Z"),
        // Long, with a side parting.
        ("M31,40 C27,58 31,74 24,92 C34,98 66,98 77,92 C69,76 73,56 69,40 C66,20 34,20 31,40 Z", "M43,21 C35,25 33,36 33.5,50 C31,54 30,60 30,64 C25,48 27,14 50,14 C73,14 75,46 70,66 C70,58 68,52 66.5,48 C66,36 58,28 43,21 Z"),
        // Shaved sides and a knot at the back.
        ("M59,24 C59,15 67,12 72,17 C77,22 74,31 67,32 C62,32 59,29 59,24 Z", "M37,27 C40,17 46,14 53,14 C61,14.5 66,21 66.5,29 C60,22 47,21 37,27 Z"),
        // Curls.
        ("", "M33,46 C27,43 27,36 31,33 C27,27 32,19 38,20 C39,12 49,10 52,15 C58,9 67,14 66,21 C73,22 75,30 70,34 C74,39 72,46 67,47 C67,42 66,39 63,37 C60,39 56,37 55,34 C51,37 46,36 44,33 C41,37 37,37 36,37 C34,40 33.5,43 33,46 Z"),
        // Bound up, with one braid over the shoulder.
        ("M62,56 C72,60 72,70 68,78 C72,84 70,92 66,97 C68,103 66,110 62,114 C57,110 57,103 59,97 C55,91 56,84 59,78 C56,70 57,62 62,56 Z", "M33.5,42 C30,25 38,14 50,14 C62,14 70,25 66.5,44 C65,36 60,30 50,27 C41,30 35,36 33.5,42 Z"),
        // Falling over one side of the face.
        ("M60,24 C76,26 75,54 70,72 L58,72 Z", "M34,40 C30,22 40,12 52,13 C68,14 74,28 72,48 C71,58 68,66 62,73 C64,60 64,48 58,38 C54,32 46,28 42,25 C38,30 35,35 34,40 Z"),
        // To the shoulders, with a straight fringe.
        ("M32,36 C28,52 30,66 27,80 C36,86 64,86 73,80 C70,66 72,52 68,36 Z", "M33.5,46 C29,28 36,14 50,14 C64,14 71,28 66.5,46 C66,41 65,38 64,35 C55,37 44,37 36,35 C34.5,38 34,42 33.5,46 Z"),
    ];

    static string Draw(int? person, HouseId house)
    {
        Color c = Ui.Of(house), ink = new("070b14"), ivory = new("f6ead6"); Color Dark(float t) => ink.Lerp(c, t);
        string head = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 120" width="100" height="120"><defs><clipPath id="n"><path d="{Arch} Z"/></clipPath></defs>""" + Shape(Arch + " Z", Dark(person == null ? .12f : .24f));
        string frame = $"""<path d="{Arch}" fill="none" stroke="{Hex(c)}" stroke-opacity="{(person == null ? ".3" : ".55")}" stroke-width="1.6"/></svg>""";
        if (person is not int id) return head + frame;

        // Different steps for each trait, so that the three people of a House, who have numbers in a row, never look alike.
        int h = (int)house, hair = (id * 3 + h) % 8, dress = (id * 2 + h) % 5, tone = (id + h) % 3, tilt = new[] { -5, 3, 0, 5, -3 }[(id + h * 2) % 5]; bool turned = (id / 2 + h) % 2 == 1;
        Color skin = c.Lerp(ivory, .62f), shade = skin.Lerp(Dark(.25f), .46f), neck = skin.Lerp(Dark(.25f), .6f), cloth = Dark(.07f), fold = Dark(.12f), lit = Dark(.24f), silk = c.Lerp(ink, .42f), trim = c.Lerp(ink, .08f),
            strand = new[] { Dark(.04f), c.Lerp(ink, .5f), c.Lerp(ivory, .28f) }[tone], behind = new[] { Dark(.1f), c.Lerp(ink, .64f), c.Lerp(ink, .26f) }[tone];
        string Line(string d, float w = 1.7f) => $"""<path d="{d}" fill="none" stroke="{Hex(trim)}" stroke-width="{w.ToString(System.Globalization.CultureInfo.InvariantCulture)}" stroke-linejoin="round"/>""";
        string Dot(float x, float y, float r, Color fill) => FormattableString.Invariant($"""<circle cx="{x}" cy="{y}" r="{r}" fill="{Hex(fill)}"/>""");
        string Pauldron(Color fill) => Shape("M-6,124 C-4,100 10,90 27,92 C34,97 36,110 32,124 Z", fill) + Line("M27,92 C34,97 36,110 32,124") + Line("M4,124 C5,110 14,102 33.5,103", 1);

        string clothes = dress switch
        {
            // A high open collar.
            0 => Shape("M50,104 L35,74 C31,78 29,86 29,96 L42,124 L50,124 Z", lit) + Shape("M50,104 L65,74 C69,78 71,86 71,96 L58,124 L50,124 Z", fold) + Line("M35,74 L50,104 L65,74") + Line("M50,104 V124"),
            // Armor.
            1 => Shape("M37,85 L50,98 L63,85 L66,95 L50,109 L34,95 Z", fold) + Pauldron(lit) + $"""<g transform="translate(100,0) scale(-1,1)">{Pauldron(fold)}</g>""" + Line("M37,85 L50,98 L63,85", 1.4f),
            // A cape held by a clasp.
            2 => Shape("M37,85 C43,97 56,103 70,99 C64,110 44,118 30,124 L-4,124 C0,105 14,98 30,93 Z", silk) + $"""<path d="M26,95 C32,106 28,116 18,124 M34,90 C42,104 44,110 36,121" fill="none" stroke="{Hex(silk.Lerp(ink, .45f))}" stroke-width="1.2"/>""" + Line("M37,85 C43,97 56,103 70,99") + Dot(69, 99, 5, trim) + Dot(69, 99, 2.3f, cloth),
            // A fur mantle.
            3 => Shape("M37,80 L31,82 L28,87 L22,87 L19,92 L12,93 L10,99 L3,102 L2,108 L-4,112 V124 H34 L50,107 L40,95 Z", Dark(.32f)) + Shape("M63,80 L69,82 L72,87 L78,87 L81,92 L88,93 L90,99 L97,102 L98,108 L104,112 V124 H66 L50,107 L60,95 Z", Dark(.17f)) + Line("M34,124 L50,107 L66,124") + Dot(50, 107, 3.2f, trim),
            // A sash across the chest.
            _ => Shape("M39,87 L66,124 H42 L27,94 Z", silk) + Line("M61,87 L50,102 M39,87 L66,124"),
        };
        string turn = $"""<g transform="rotate({tilt} 50 70)">""", body = "M-4,124 C0,105 14,98 30,93 L39,88 ";
        return head + $"""<g clip-path="url(#n)">{Dot(50, 52, 36, Dark(.32f))}<g transform="translate({(turned ? 109 : -9)},-5.8) scale({(turned ? "-1.18" : "1.18")},1.18)">{turn}{Shape(Hair[hair].Back, behind)}</g><g transform="translate(0,-10)">"""
            + Shape("M41,62 L59,62 C59,76 60,84 64,90 L50,106 L36,90 C40,84 41,76 41,62 Z", skin) + Shape("M41,70 C45,78 53,81 59,74 C59,80 60,84 64,90 L50,106 C50,94 45,84 41,78 Z", neck)
            + Shape(body + "L50,101 L61,88 L70,93 C86,98 100,105 104,124 Z", cloth) + Shape(body + "L44,94 C28,100 16,108 12,124 Z", Dark(.17f)) + clothes + "</g>" + turn
            + Shape("M34,40 C33,24 40,19 50,19 C60,19 67,24 66,40 C66,53 61,62 53.5,67.5 C51.5,69 48.5,69 46.5,67.5 C39,62 34,53 34,40 Z", skin)
            // The far half of the face lies in shadow, and the edge of that shadow is all we see of brow, nose and lips.
            + Shape("M53,19.2 C61,20 66.8,25 66,40 C66,53 61,62 53.5,67.5 C52,68.5 50,68.8 48.5,68.4 C50.5,66 50.5,64 49.5,62 C51,60.5 50.5,59 49,58 C50,56.5 50,55.5 48.5,54.8 C45.5,54 45,52.5 46,50.5 C48,47 49.5,43 49,39 C48.5,36.5 50,35 53,34 Z", shade)
            + (hair == 3 ? Shape("M34,41 C33,24 40,17 50,17 C60,17 67,24 66,41 C65,36 64,33 62,30 C54,25 45,25 38,30 C36,33 35,36 34,41 Z", strand.Lerp(skin, .35f)) : "") + Shape(Hair[hair].Front, strand) + "</g></g></g>" + frame;
    }
    static string Shape(string d, Color fill) => d == "" ? "" : $"""<path d="{d}" fill="{Hex(fill)}"/>""";
    static string Hex(Color c) => "#" + c.ToHtml(false);
}
