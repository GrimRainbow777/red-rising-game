using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// One picture with every shape and icon that markers are made of. The renderer draws everything that comes from the same picture
/// in one go, so a map full of markers costs one draw call instead of ten for each marker.
/// </summary>
public static class MapSheet
{
    const int Cell = 96, Across = 6;
    static readonly Dictionary<string, Rect2> places = []; static ImageTexture? picture;
    static readonly string[] icons = ["minor", "rising", "claim", "recruit", "fort", "mine", "market", "informants", "crackdown", "relief", "court", "parley", "attack", "march", "rain", "legion", "world", "blade"];

    /// <summary>The texture. It is made on first use, on the main thread.</summary>
    public static Texture2D Picture => picture ??= Make();
    /// <summary>Where a shape ("disc", "glow", "dashes") or an icon stands in the picture.</summary>
    public static Rect2 At(string name) { _ = Picture; return places[name]; }
    public static string Crest(HouseId h) => crests[(int)h];
    static readonly string[] crests = Enum.GetNames<HouseId>().Select(h => h.ToLowerInvariant()).ToArray();

    static ImageTexture Make()
    {
        // Only the alpha differs: clear pixels are white as well, so that no icon gets a dark fringe.
        const int side = Cell * Across; var data = new byte[side * side * 4]; Array.Fill(data, (byte)255); for (int i = 3; i < data.Length; i += 4) data[i] = 0; int next = 0;
        int Take(string name) { int x = next % Across * Cell, y = next / Across * Cell; next++; places[name] = new Rect2(x, y, Cell, Cell); return (y * side + x) * 4 + 3; }
        void Shape(string name, Func<float, float, float> alpha)
        {
            int at = Take(name); for (int y = 0; y < Cell; y++) for (int x = 0; x < Cell; x++) { var p = new Vector2(x + .5f - Cell / 2f, y + .5f - Cell / 2f); data[at + (y * side + x) * 4] = (byte)(Math.Clamp(alpha(p.Length(), p.Angle() / MathF.Tau * 12), 0, 1) * 255); }
        }
        // Shapes fill their cell up to the rim, which keeps neighbors apart at small sizes.
        const float R = Cell / 2f - Rim;
        Shape("disc", (r, _) => R - r + .5f); Shape("glow", (r, _) => MathF.Pow(Math.Max(0, 1 - r / R), 2)); Shape("dashes", (r, a) => Math.Min(3.2f - Math.Abs(r - R + 3.5f), (.29f - Math.Abs(a - MathF.Round(a))) * R / 2));
        const int size = Cell - 2 * Rim;
        foreach (var name in icons.Concat(crests).Append("shield"))
        {
            int at = Take(name); if ((name == "shield" ? Ui.Shield : Ui.Icon(name)).GetImage() is not { } i) continue; if (i.IsCompressed()) i.Decompress(); i.ClearMipmaps(); i.Convert(Image.Format.Rgba8);
            if (i.GetWidth() != size || i.GetHeight() != size) i.Resize(size, size, Image.Interpolation.Lanczos); var from = i.GetData(); for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) data[at + ((y + Rim) * side + x + Rim) * 4] = from[(y * size + x) * 4 + 3];
        }
        var sheet = Image.CreateFromData(side, side, false, Image.Format.Rgba8, data); sheet.GenerateMipmaps(); return ImageTexture.CreateFromImage(sheet);
    }
    public const int Rim = 4;
    /// <summary>How much larger a cell is than the shape in it.</summary>
    public const float Bleed = Cell / (Cell - 2f * Rim);
}
