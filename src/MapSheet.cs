using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// One picture with every icon and soft shape that the marks on the map are made of. The renderer draws everything that comes from the same picture
/// in one go, so a map full of marks costs one draw call. Hard shapes are triangles that take their white from the cell "solid".
/// </summary>
public static class MapSheet
{
    const int Cell = 128, Across = 8;
    static readonly Dictionary<string, Rect2> places = []; static ImageTexture? picture;
    static readonly string[] icons = ["minor", .. Enumerable.Range(0, Lore.Regions.Length).Select(Ui.Holder), "rising", "claim", "recruit", "warband", "fort", "mine", "market", "informants", "crackdown", "relief", "court", "parley", "attack", "march", "rain"];

    /// <summary>The texture. It is made on first use, on the main thread.</summary>
    public static Texture2D Picture => picture ??= Make();
    /// <summary>Where a shape ("solid", "disc", "glow", "shade") or an icon stands in the picture.</summary>
    public static Rect2 At(string name) { _ = Picture; return places[name]; }
    /// <summary>The length of one side of the picture.</summary>
    public const float Side = Cell * Across;
    public static string Crest(HouseId h) => crests[(int)h];
    static readonly string[] crests = Enum.GetNames<HouseId>().Select(h => h.ToLowerInvariant()).ToArray();

    static ImageTexture Make()
    {
        // Only the alpha differs: clear pixels are white as well, so that no icon gets a dark fringe.
        const int side = Cell * Across; var data = new byte[side * side * 4]; Array.Fill(data, (byte)255); for (int i = 3; i < data.Length; i += 4) data[i] = 0; int next = 0;
        int Take(string name) { int x = next % Across * Cell, y = next / Across * Cell; next++; places[name] = new Rect2(x, y, Cell, Cell); return (y * side + x) * 4 + 3; }
        void Shape(string name, Func<Vector2, float> alpha)
        {
            int at = Take(name); for (int y = 0; y < Cell; y++) for (int x = 0; x < Cell; x++) data[at + (y * side + x) * 4] = (byte)(Math.Clamp(alpha(new(x + .5f - Cell / 2f, y + .5f - Cell / 2f)), 0, 1) * 255);
        }
        // Shapes fill their cell up to the rim, which keeps neighbors apart at small sizes.
        const float R = Cell / 2f - Rim;
        Shape("solid", _ => 1); Shape("disc", p => R - p.Length() + .5f); Shape("glow", p => MathF.Pow(Math.Max(0, 1 - p.Length() / R), 2));
        // The soft shade of a triangle on its point, as wide as half the cell, for whatever stands on busy ground.
        Shape("shade", p => { float r = R * .5f, d = Math.Max(-p.Y - r / 2, Math.Max(p.X * .866f + p.Y * .5f, -p.X * .866f + p.Y * .5f) - r / 2); return MathF.Pow(1 - MapGeo.Smooth(-R * .12f, R * .42f, d), 1.4f); });
        const int size = Cell - 2 * Rim;
        foreach (var name in icons.Concat(crests).Distinct())
        {
            int at = Take(name); if (Ui.Icon(name).GetImage() is not { } i) continue; if (i.IsCompressed()) i.Decompress(); i.ClearMipmaps(); i.Convert(Image.Format.Rgba8);
            if (i.GetWidth() != size || i.GetHeight() != size) i.Resize(size, size, Image.Interpolation.Lanczos); var from = i.GetData(); for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) data[at + ((y + Rim) * side + x + Rim) * 4] = from[(y * size + x) * 4 + 3];
        }
        var sheet = Image.CreateFromData(side, side, false, Image.Format.Rgba8, data); sheet.GenerateMipmaps(); return ImageTexture.CreateFromImage(sheet);
    }
    public const int Rim = 6;
    /// <summary>How much larger a cell is than the shape in it.</summary>
    public const float Bleed = Cell / (Cell - 2f * Rim);
}
