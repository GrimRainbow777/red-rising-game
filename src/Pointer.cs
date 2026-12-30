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
        Set(Input.CursorShape.Arrow, "#17181c", ""); Set(Input.CursorShape.PointingHand, "#f1f1ee", ""); Set(Input.CursorShape.Help, "#17181c", "M21.5 24.6 A3.6 3.6 0 1 1 26.6 27.4 Q25.1 28.2 25.1 30.2 M25.1 32.9 V35");
        void Set(Input.CursorShape shape, string fill, string sign)
        {
            const string Dart = "M5 5 L25.5 13.4 L15.4 15.4 L13.4 25.5 Z"; string more = sign == "" ? "" : $"<path d=\"{sign}\" fill=\"none\" stroke=\"#000\" stroke-opacity=\".8\" stroke-width=\"5\"/><path d=\"{sign}\" fill=\"none\" stroke=\"#f1f1ee\" stroke-width=\"2.2\"/>";
            var i = new Image(); if (i.LoadSvgFromString($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"40\" height=\"40\" viewBox=\"0 0 40 40\"><path d=\"{Dart}\" fill=\"#000\" fill-opacity=\".75\" stroke=\"#000\" stroke-opacity=\".75\" stroke-width=\"4.4\"/><path d=\"{Dart}\" fill=\"{fill}\" stroke=\"#fbfbf8\" stroke-width=\"1.5\"/>{more}</svg>", scale) != Error.Ok) return;
            Input.SetCustomMouseCursor(ImageTexture.CreateFromImage(i), shape, new Vector2(4.4f, 4.4f) * scale);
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
