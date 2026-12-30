using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The political map of one moment: who owns each province, and how far every point of the globe is from the edge of its owner's land.
/// The colored bands follow the edge of a whole realm and not of every province, so the distances are worked out again when a province changes hands.
/// </summary>
public sealed class Realm
{
    /// <summary>The distance is kept up to this many degrees. The same number is in globe.gdshader.</summary>
    public const float Deep = 6;
    const int W = 1024, H = 512;
    public readonly int[] Owner; readonly Task<byte[]>? work; Texture2D? picture;

    /// <param name="ids">The province of every point, as in the picture of the provinces, or null while there is none.</param>
    public Realm(byte[]? ids, int wide, int[] owner) { Owner = owner; if (ids != null) work = Behind.Run(() => Measure(ids, wide, owner)); else picture = MapArt.Plain(Colors.White); }
    /// <summary>The distances as a picture, or null while they are being worked out. Only for the main thread.</summary>
    public Texture2D? Picture => picture ??= work is { IsCompletedSuccessfully: true } ? ImageTexture.CreateFromImage(Image.CreateFromData(W, H, false, Image.Format.L8, work.Result)) : work is { IsCompleted: true } ? MapArt.Plain(Colors.White) : null;

    /// <summary>Every point learns from its neighbors which foreign point is nearest, in two sweeps there and back. The second round closes the seam at the date line.</summary>
    static byte[] Measure(byte[] ids, int wide, int[] owner)
    {
        int step = wide / W; var who = new int[W * H]; var near = new int[W * H]; var far = new float[W * H]; var shrink = new float[H];
        for (int y = 0; y < H; y++) { shrink[y] = MathF.Cos((.5f - (y + .5f) / H) * MathF.PI); for (int x = 0; x < W; x++) { int id = ids[(y * step + step / 2) * wide + x * step + step / 2]; who[y * W + x] = id >= owner.Length ? int.MinValue : owner[id] == Region.Minor ? -100 - id : owner[id]; } }
        const float degrees = 180f / H;
        void Learn(int x, int y, int i, int dx, int dy)
        {
            int ny = y + dy; if (ny < 0 || ny >= H) return; int j = ny * W + (x + dx & W - 1), from = who[j] == who[i] ? near[j] : j; if (from < 0) return;
            int fx = from % W - x, fy = from / W; if (fx > W / 2) fx -= W; else if (fx < -W / 2) fx += W; float a = fx * shrink[(y + fy) / 2], b = fy - y, d = MathF.Sqrt(a * a + b * b); if (d < far[i]) { far[i] = d; near[i] = from; }
        }
        Array.Fill(near, -1); Array.Fill(far, 1e9f);
        for (int round = 0; round < 2; round++)
        {
            for (int y = 0; y < H; y++) { for (int x = 0; x < W; x++) { int i = y * W + x; Learn(x, y, i, -1, 0); Learn(x, y, i, 0, -1); Learn(x, y, i, -1, -1); Learn(x, y, i, 1, -1); } for (int x = W - 1; x >= 0; x--) Learn(x, y, y * W + x, 1, 0); }
            for (int y = H - 1; y >= 0; y--) { for (int x = W - 1; x >= 0; x--) { int i = y * W + x; Learn(x, y, i, 1, 0); Learn(x, y, i, 0, 1); Learn(x, y, i, 1, 1); Learn(x, y, i, -1, 1); } for (int x = 0; x < W; x++) Learn(x, y, y * W + x, -1, 0); }
        }
        var all = new byte[W * H]; for (int i = 0; i < all.Length; i++) all[i] = (byte)Math.Clamp((far[i] - .5f) * degrees / Deep * 255, 0, 255); return all;
    }
}
