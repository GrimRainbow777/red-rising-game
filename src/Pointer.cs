using Godot;

namespace RedRising;

/// <summary>
/// The pointer: a slim dart, cut like the triangles of the Society. It is dark with a white edge, and fills with silver over everything that can be pressed.
/// Over something that only explains itself a small question mark hangs beside it. It grows with the window, as the interface does.
/// </summary>
public static class Pointer
{
    static float shown;
    /// <param name="scale">How many pixels of the screen one pixel of the interface has.</param>
    public static void Fit(float scale)
    {
        // Steps of a quarter, so that pulling at the edge of a window does not draw a new one for every pixel.
        scale = Math.Clamp(MathF.Round(scale * 4) / 4, 1, 4); if (scale == shown) return; shown = scale;
        Set(Input.CursorShape.Arrow, "#17181c", ""); Set(Input.CursorShape.PointingHand, "#f1f1ee", ""); Set(Input.CursorShape.Help, "#17181c", "M20.5 23.6 A3.6 3.6 0 1 1 25.6 26.4 Q24.1 27.2 24.1 29.2 M24.1 31.9 V33.2");
        void Set(Input.CursorShape shape, string fill, string sign)
        {
            const string Dart = "M3 3 L23.5 11.4 L13.4 13.4 L11.4 23.5 Z"; string more = sign == "" ? "" : $"<path d=\"{sign}\" fill=\"none\" stroke=\"#000\" stroke-opacity=\".8\" stroke-width=\"5\"/><path d=\"{sign}\" fill=\"none\" stroke=\"#f1f1ee\" stroke-width=\"2.2\"/>";
            var i = new Image(); if (i.LoadSvgFromString($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"36\" height=\"36\" viewBox=\"0 0 36 36\"><path d=\"{Dart}\" fill=\"#000\" fill-opacity=\".75\" stroke=\"#000\" stroke-opacity=\".75\" stroke-width=\"4.4\"/><path d=\"{Dart}\" fill=\"{fill}\" stroke=\"#fbfbf8\" stroke-width=\"1.5\"/>{more}</svg>", scale) != Error.Ok) return;
            Input.SetCustomMouseCursor(ImageTexture.CreateFromImage(i), shape, new Vector2(2.4f, 2.4f) * scale);
#if DEBUG
            if (Look4Test != "") i.SavePng($"{Look4Test}_{shape}.png");
#endif
        }
    }
#if DEBUG
    /// <summary>Where the pictures go for looking at them, because a screenshot never shows the pointer.</summary>
    public static string Look4Test = "";
    public static void Show4Test(string path, float scale) { Look4Test = path; shown = 0; Fit(scale); Look4Test = ""; }
#endif
}
