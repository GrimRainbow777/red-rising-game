#if DEBUG
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Draws the plan of a city from above into a picture, to check its streets without the engine's 3D.</summary>
public static class CityMap4Test
{
    public static Image Draw(CityPlan p)
    {
        const int n = 900; float half = p.R * 1.35f; var img = Image.CreateEmpty(n, n, false, Image.Format.Rgb8); var paint = p.Paint(); int Px(float v) => (int)((v + half) / (2 * half) * n);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            var q = new Vector2((x + .5f) / n * 2 * half - half, (y + .5f) / n * 2 * half - half); float h = p.Y(q); var c = h < p.Water ? p.Look.Water : p.Look.Soil.Darkened(Math.Clamp(.5f - h / 300, 0, .8f)); int i = (int)((q.X + p.Half) / (2 * p.Half) * CityPlan.Pixels), j = (int)((q.Y + p.Half) / (2 * p.Half) * CityPlan.Pixels);
            if (i >= 0 && j >= 0 && i < CityPlan.Pixels && j < CityPlan.Pixels) { int o = (j * CityPlan.Pixels + i) * 4; if (paint[o] > 128) c = new Color(.75f, .72f, .66f).Lerp(p.Look.Green, paint[o + 1] / 255f); else if (paint[o] > 6 || paint[o + 2] > 128) c = new(.25f, .25f, .28f); } img.SetPixel(x, y, c);
        }
        foreach (var r in p.Roofs) { var f = r.Front.Normalized(); var s = new Vector2(-f.Y, f.X); for (float a = -.5f; a <= .5f; a += .04f) for (float b = -.5f; b <= .5f; b += .04f) { var q = r.At + s * r.W * a + f * r.D * b; int x = Px(q.X), y = Px(q.Y); if (x >= 0 && y >= 0 && x < n && y < n) img.SetPixel(x, y, new Color(.55f, .2f, .15f).Lerp(Colors.White, Math.Clamp((r.Top - p.Y(r.At)) / 200, 0, 1))); } }
        foreach (var s in p.Spots) for (int k = 0; k < 200; k++) { var q = new Vector2(s.At.X, s.At.Z) + Vector2.FromAngle(k * MathF.Tau / 200) * s.Radius; int x = Px(q.X), y = Px(q.Y); if (x >= 0 && y >= 0 && x < n && y < n) img.SetPixel(x, y, s.Zone switch { Zone.Port => Colors.Cyan, Zone.Mine => Colors.Orange, Zone.Market => Colors.Yellow, Zone.Barracks => Colors.Red, Zone.Palace => Colors.Magenta, _ => Colors.Lime }); }
        GD.Print($"plan {p.Region} {p.Info.Name}: {p.Blocks.Count} blocks, {p.Streets.Count} streets, {p.Roofs.Count} houses, {p.Things.Sum(t => t.Value.Count)} things, {p.Bridges.Count} bridges, spots {string.Join(' ', p.Spots.Select(s => s.Zone))}"); return img;
    }
}
#endif
