using Godot;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Festus, the old steward of the House, cut from flat tones like the people of the inner circle. He is a Copper: his niche, his hair and the buttons of his coat say so, and only the seam has the color of the House.</summary>
public static class Steward
{
    public const string Name = "Festus";
    static readonly Dictionary<Color, Texture2D> painted = [];

    public static TextureRect Portrait(int width)
    {
        if (!painted.TryGetValue(Ui.Accent, out var t)) { var i = new Image(); i.LoadSvgFromString(Draw("#" + Ui.Accent.ToHtml(false)), 4); i.GenerateMipmaps(); painted[Ui.Accent] = t = ImageTexture.CreateFromImage(i); }
        var r = Kit.Picture(t, width, Colors.White); r.CustomMinimumSize = new(width, width * 1.2f); return r;
    }

    // The same sheet of 100 x 120 as in Portrait.cs, with the light from the left.
    static string Draw(string trim) => $"""
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 120" width="100" height="120">
        <defs><clipPath id="n"><path d="M2,121 V50 A48,48 0 0 1 98,50 V121 Z"/></clipPath></defs>
        <path d="M2,121 V50 A48,48 0 0 1 98,50 V121 Z" fill="#33201a"/>
        <g clip-path="url(#n)"><circle cx="50" cy="52" r="36" fill="#54301f"/><g transform="translate(-8,-7) scale(1.16)">
          <g transform="translate(0,-8)">
            <path d="M41,62 L59,62 C59,76 60,84 64,90 L50,106 L36,90 C40,84 41,76 41,62 Z" fill="#d3ae8c"/>
            <path d="M41,70 C45,78 53,81 59,74 C59,80 60,84 64,90 L50,106 C50,94 45,84 41,78 Z" fill="#9b765a"/>
            <path d="M-2,130 C2,106 17,99 33,94 L39,86 L50,102 L61,86 L67,94 C83,99 98,106 102,130 Z" fill="#17110d"/>
            <path d="M-2,130 C2,106 17,99 33,94 L39,88 L46,130 Z" fill="#33261c"/>
            <path d="M39,82 L33,88 L42,106 L50,102 Z" fill="#4a382a"/><path d="M61,82 L67,88 L58,106 L50,102 Z" fill="#241a13"/>
            <path d="M39,82 L50,102 L61,82" fill="none" stroke="{trim}" stroke-width="1.8" stroke-linejoin="round"/><path d="M50,102 V130" stroke="{trim}" stroke-width="1.4"/>
            <circle cx="46.4" cy="112" r="1.7" fill="#d98a55"/><circle cx="46.4" cy="121" r="1.7" fill="#d98a55"/>
            <path d="M22,108 l7,-3 l1,5 l-7,3 Z" fill="{trim}"/>
          </g>
          <g transform="rotate(-4 50 70)">
            <path d="M33,36 C28,42 29,52 33,57 L36,44 Z" fill="#c98f6c"/><path d="M67,36 C73,41 72,53 67,58 L64,44 Z" fill="#8a5740"/>
            <path d="M34,40 C33,24 40,18 50,18 C60,18 67,24 66,40 C66,53 61,62 53.5,67.5 C51.5,69 48.5,69 46.5,67.5 C39,62 34,53 34,40 Z" fill="#dcb896"/>
            <path d="M53,18.2 C61,19 66.8,25 66,40 C66,53 61,62 53.5,67.5 C52,68.5 50,68.8 48.5,68.4 C50.5,66 50.5,64 49.5,62 C51,60.5 50.5,59 49,58 C50,56.5 50,55.5 48.5,54.8 C45.5,54 45,52.5 46,50.5 C48,47 49.5,43 49,39 C48.5,36.5 50,35 53,34 Z" fill="#a37f62"/>
            <path d="M34,44 C35,53 39,57 44,56.6 C47,55.2 52,55.2 55,56.4 C60,57 64,52 66,43 C68.5,58 63,71 56,76.5 C52,79.5 47,79.5 43.5,76.5 C37,71 32.5,58 34,44 Z" fill="#d9a684"/>
            <path d="M55,56.4 C60,57 64,52 66,43 C68.5,58 63,71 56,76.5 C53.4,78.4 50.6,79 48,78.6 C53,72 52.6,63 50,58.4 C51.6,57.6 53.6,57 55,56.4 Z" fill="#9c6a4e"/>
            <path d="M45.4,60.6 C48,59.8 51,59.8 53.4,60.6 C51,62.4 48,62.4 45.4,60.6 Z" fill="#6d4a38"/>
            <path d="M37,37.5 C40,34.5 44,34.4 47,36.4 L46.6,38.6 C43.6,37 40.4,37.2 37.6,39.4 Z" fill="#e0b190"/><path d="M53,36.4 C56,34.4 60,34.6 63,37.6 L62.4,39.4 C59.6,37.4 56.4,37 53.4,38.4 Z" fill="#a87459"/>
            <path d="M39,25.5 C44,23.4 48,23.6 51,24.6 M38,29.4 C42,27.8 46,27.8 49,28.4" fill="none" stroke="#b98f70" stroke-width=".9" stroke-linecap="round"/>
          </g></g>
        </g>
        <path d="M2,121 V50 A48,48 0 0 1 98,50 V121" fill="none" stroke="{trim}" stroke-opacity=".55" stroke-width="1.6"/></svg>
        """;
}
