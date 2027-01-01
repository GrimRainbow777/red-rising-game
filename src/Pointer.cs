using Godot;

namespace RedRising;

/// <summary>
/// The pointer: a slim dart, cut like the triangles of the Society. It is dark with a white edge, and fills with silver over everything that can be pressed.
/// Over something that only explains itself a small question mark hangs beside it. Whatever is held and dragged is held by a fist (Drag), and two arrows run round a small world while the view turns (Move).
/// It grows with the window, as the interface does.
/// </summary>
public static class Pointer
{
    static float shown;
    /// <param name="scale">How many pixels of the screen one pixel of the interface has.</param>
    public static void Fit(float scale)
    {
        // Steps of a quarter, so that pulling at the edge of a window does not draw a new one for every pixel.
        scale = Math.Clamp(MathF.Round(scale * 4) / 4, 1, 4); if (scale == shown) return; shown = scale;
        const string Dart = "M5 5 L25.5 13.4 L15.4 15.4 L13.4 25.5 Z", Ask = "M21.5 24.6 A3.6 3.6 0 1 1 26.6 27.4 Q25.1 28.2 25.1 30.2 M25.1 32.9 V35", Dark = "#17181c", Silver = "#f1f1ee";
        // The fist: four knuckles, the thumb across them, and a cut wrist. The turning sign: two arrows on their way round a small world.
        const string Fist = "M10.2 14.6 L12.4 11.4 L15.6 11.2 L17.2 9.8 L20.4 9.8 L21.8 11 L24.8 11.2 L26 12.8 L28.8 13.8 L30 16.8 L29.2 23.2 L26.2 27.4 V31 H14.4 V27.8 L8.6 21.8 L7.8 17.6 Z", Folds = "M16 11.8 V17.2 M21.3 11.6 V17.2 M25.9 13.4 V17.4 M10.6 15.6 L12.2 19.6 H17.6";
        const string Round = "M9.13 14.93 A12 12 0 0 1 30.39 14 M30.87 25.07 A12 12 0 0 1 9.61 26", Heads = "M32.6 18.6 L25.4 15.6 L32.2 10.9 Z M7.4 21.4 L14.6 24.4 L7.8 29.1 Z", World = "M20 16.4 L23.6 20 L20 23.6 L16.4 20 Z";
        Set(Input.CursorShape.Arrow, Plate(Dart, Dark), 4.4f); Set(Input.CursorShape.PointingHand, Plate(Dart, Silver), 4.4f); Set(Input.CursorShape.Help, Plate(Dart, Dark) + Line(Ask), 4.4f);
        Set(Input.CursorShape.Drag, Plate(Fist, Dark) + $"<path d=\"{Folds}\" fill=\"none\" stroke=\"{Silver}\" stroke-width=\"1.3\"/>", 19); Set(Input.CursorShape.Move, $"<path d=\"{Heads}\" stroke=\"#000\" stroke-opacity=\".8\" stroke-width=\"3\"/>" + Line(Round) + $"<path d=\"{Heads}\" fill=\"{Silver}\"/>" + Plate(World, Silver), 20);
        static string Plate(string way, string fill) => $"<path d=\"{way}\" fill=\"#000\" fill-opacity=\".75\" stroke=\"#000\" stroke-opacity=\".75\" stroke-width=\"4.4\"/><path d=\"{way}\" fill=\"{fill}\" stroke=\"#fbfbf8\" stroke-width=\"1.5\"/>";
        static string Line(string way) => $"<path d=\"{way}\" fill=\"none\" stroke=\"#000\" stroke-opacity=\".8\" stroke-width=\"5\"/><path d=\"{way}\" fill=\"none\" stroke=\"{Silver}\" stroke-width=\"2.2\"/>";
        void Set(Input.CursorShape shape, string drawing, float tip)
        {
            var i = new Image(); if (i.LoadSvgFromString($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"40\" height=\"40\" viewBox=\"0 0 40 40\">{drawing}</svg>", scale) != Error.Ok) return;
            Input.SetCustomMouseCursor(ImageTexture.CreateFromImage(i), shape, new Vector2(tip, tip) * scale);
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
