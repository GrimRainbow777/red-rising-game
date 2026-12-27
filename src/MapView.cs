using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The map of Mars. Terrain is generated from the province positions in Lore, so moving or adding a province needs no artwork.</summary>
public partial class MapView : Control
{
    public event Action<int>? Picked;
    public PlayerView? View; public IReadOnlyList<Order> Orders = [];
    public int Selected = -1; int hover = -1;

    // The drawn world reaches past the provinces on every side, so the sea never ends inside the window.
    const int W = 1330, H = 910; const float WorldX = -150, WorldY = -200, WorldW = 1900, WorldH = 1300;
    static byte[]? ids; static ImageTexture? idTex, landTex;
    ShaderMaterial mat = null!; ColorRect ground = null!; Overlay overlay = null!;

    const string Code = """
        shader_type canvas_item;
        uniform sampler2D ids : filter_nearest;
        uniform sampler2D land : filter_linear;
        uniform vec4 owner[12];
        uniform int selected = -1;
        uniform int hovered = -1;
        void fragment() {
            int id = int(texture(ids, UV).r * 255.0 + 0.5);
            vec4 l = texture(land, UV);
            vec2 px = vec2(1.0/1330.0, 1.0/910.0);
            float slope = (texture(land, UV + px*1.5).b - texture(land, UV - px*1.5).b) * 5.0;
            float coast = (l.g - 0.5) * 80.0;
            vec3 low = vec3(0.36, 0.17, 0.11), high = vec3(0.68, 0.38, 0.24);
            vec3 ground = mix(low, high, l.b) + slope * 0.35;
            vec4 o = owner[id];
            ground = mix(ground, o.rgb * (0.55 + l.b * 0.55) + slope * 0.2, o.a);
            float edge = l.r * 40.0;
            ground *= mix(0.32, 1.0, smoothstep(0.8, 3.6, edge));
            if (id == hovered) ground *= 1.16;
            if (id == selected) ground = mix(vec3(1.0, 0.9, 0.66), ground, smoothstep(3.0, 6.0, min(edge, coast * 0.8 + 2.0)));
            vec3 sea = mix(vec3(0.055, 0.12, 0.15), vec3(0.13, 0.26, 0.29), smoothstep(-34.0, 0.0, coast)) + slope * 0.04;
            COLOR = vec4(mix(sea, ground, smoothstep(-0.8, 0.8, coast)), 1.0);
        }
        """;

    public override void _Ready()
    {
        ClipContents = true;
        if (idTex == null) Generate();
        mat = new ShaderMaterial { Shader = new Shader { Code = Code } };
        mat.SetShaderParameter("ids", idTex!); mat.SetShaderParameter("land", landTex!);
        ground = this.Add(new ColorRect { Material = mat, MouseFilter = MouseFilterEnum.Ignore });
        overlay = this.Add(new Overlay { Map = this, MouseFilter = MouseFilterEnum.Ignore }).Fill();
        MouseExited += () => { hover = -1; Update(); };
        Resized += Place; Place();
    }

    float scale = 1; Vector2 stretch, origin;
    void Place()
    {
        // Keep every province in sight, and let the map grow a little taller than drawn when there is room.
        scale = Math.Min(Size.X / 1500f, Size.Y / 860f);
        stretch = new Vector2(scale, Math.Clamp(Size.Y / 860f, scale, scale * 1.28f));
        origin = Size / 2 - new Vector2(800, 440) * stretch;
        ground.Position = origin + new Vector2(WorldX, WorldY) * stretch; ground.Size = new Vector2(WorldW, WorldH) * stretch;
        overlay.QueueRedraw();
    }
    Vector2 ToScreen(float x, float y) => origin + new Vector2(x, y) * stretch;
    public override void _Draw() => DrawRect(new Rect2(Vector2.Zero, Size), new Color(.055f, .12f, .15f));

    int At(Vector2 p)
    {
        var w = (p - origin) / stretch - new Vector2(WorldX, WorldY); int x = (int)Math.Floor(w.X / WorldW * W), y = (int)Math.Floor(w.Y / WorldH * H);
        return x < 0 || y < 0 || x >= W || y >= H ? -1 : ids![y * W + x] is var i && i < 200 ? i : -1;
    }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m) { int h = At(m.Position); if (h != hover) { hover = h; MouseDefaultCursorShape = h >= 0 ? CursorShape.PointingHand : CursorShape.Arrow; Update(); } }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b && At(b.Position) is >= 0 and var hit) { AcceptEvent(); Picked?.Invoke(hit); }
    }

    public Color OwnerColor(int owner) => owner == Region.Minor || View == null ? Ui.MinorTan : owner == Region.Rebels ? Ui.RebelRed
        : Ui.Of(owner == View.Seat ? View.Me.Id : View.Rival(owner)!.Id);

    public void Update()
    {
        if (View == null || mat == null) return;
        mat.SetShaderParameter("owner", new Godot.Collections.Array(View.Regions.Select(r => { var c = OwnerColor(r.Owner); c.A = r.Owner == Region.Minor ? .42f : .66f; return (Variant)c; })));
        mat.SetShaderParameter("selected", Selected); mat.SetShaderParameter("hovered", hover);
        overlay.QueueRedraw();
    }

    static void Generate()
    {
        var warp = new FastNoiseLite { Seed = 4, Frequency = .006f, FractalOctaves = 4 };
        var relief = new FastNoiseLite { Seed = 9, Frequency = .009f, FractalOctaves = 5, FractalType = FastNoiseLite.FractalTypeEnum.Ridged };
        ids = new byte[W * H]; var shown = new byte[W * H]; var land = new byte[W * H * 4];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            float wx = WorldX + x * WorldW / W, wy = WorldY + y * WorldH / H;
            float dx = warp.GetNoise2D(wx, wy) * 70, dy = warp.GetNoise2D(wx + 4000, wy) * 70;
            float d1 = float.MaxValue, d2 = float.MaxValue; int best = 0;
            foreach (var r in Lore.Regions)
            {
                float a = wx + dx - r.X, b = (wy + dy - r.Y) * 1.08f, d = MathF.Sqrt(a * a + b * b);
                if (d < d1) { d2 = d1; d1 = d; best = r.Id; } else if (d < d2) d2 = d;
            }
            float coast = 158 + warp.GetNoise2D(wx * 1.7f + 900, wy * 1.7f + 900) * 46 - d1;
            int i = y * W + x; ids[i] = coast > 0 ? (byte)best : (byte)255; shown[i] = (byte)best;
            land[i * 4] = (byte)Math.Clamp((d2 - d1) / 40 * 255, 0, 255); land[i * 4 + 1] = (byte)Math.Clamp((.5f + coast / 80) * 255, 0, 255);
            land[i * 4 + 2] = (byte)Math.Clamp((.5f + relief.GetNoise2D(wx, wy) * .5f) * 255, 0, 255); land[i * 4 + 3] = 255;
        }
        idTex = ImageTexture.CreateFromImage(Image.CreateFromData(W, H, false, Image.Format.R8, shown));
        landTex = ImageTexture.CreateFromImage(Image.CreateFromData(W, H, false, Image.Format.Rgba8, land));
    }

    /// <summary>Roads, names, garrisons and planned moves, drawn above the terrain.</summary>
    partial class Overlay : Control
    {
        public MapView Map = null!;
        public override void _Draw()
        {
            if (Map.View is not { } v) return;
            float k = Math.Clamp(Map.scale * 1.4f, .7f, 1.5f);
            Vector2 C(int r) => Map.ToScreen(Lore.Regions[r].X, Lore.Regions[r].Y);
            foreach (var a in Lore.Regions) foreach (int b in a.Links.Where(b => b > a.Id))
                DrawDashedLine(C(a.Id), C(b), Map.Selected == a.Id || Map.Selected == b ? new Color(1, .92f, .75f, .85f) : new Color(1, .92f, .8f, .5f), 2 * k, 7 * k, true, true);

            foreach (var o in Map.Orders.Where(o => o.Kind is OrderKind.March or OrderKind.IronRain))
            {
                Vector2 from = C(o.From), to = C(o.Region), dir = (to - from).Normalized(); from += dir * 26 * k; to -= dir * 30 * k;
                var col = v.IsMine(o.Region) ? new Color("f3ead9") : new Color("ff6a4a"); var side = dir.Orthogonal();
                DrawLine(from, to, new Color(0, 0, 0, .6f), 9 * k, true); DrawLine(from, to, col, 5 * k, true);
                DrawColoredPolygon([to + dir * 14 * k, to + side * 10 * k, to - side * 10 * k], col);
            }

            foreach (var r in v.Regions)
            {
                var info = Lore.Regions[r.Id]; var at = C(r.Id); var col = Map.OwnerColor(r.Owner); float rad = 21 * k;
                DrawCircle(at, rad + 3 * k, new Color(0, 0, 0, .55f), true, -1, true); DrawCircle(at, rad, new Color("17100d"), true, -1, true); DrawArc(at, rad, 0, Mathf.Tau, 40, col, 3 * k, true);
                if (r.Owner >= 0) Ui.DrawSigil(this, r.Owner == v.Seat ? v.Me.Id : v.Rival(r.Owner)!.Id, at, rad * .68f, col);
                else if (r.Owner == Region.Rebels) { DrawArc(at, rad * .55f, -2.6f, .9f, 20, col, 4 * k, true); DrawLine(at + new Vector2(.35f, .42f) * rad, at + new Vector2(-.1f, .75f) * rad, col, 4 * k, true); }
                else DrawColoredPolygon([at + new Vector2(0, -rad * .5f), at + new Vector2(rad * .5f, 0), at + new Vector2(0, rad * .5f), at + new Vector2(-rad * .5f, 0)], new Color(col, .75f));

                // Garrison plate
                string n = r.Troops?.ToString() ?? "?"; int fs = (int)(17 * k); float w = Math.Max(24 * k, Ui.Bold.GetStringSize(n, fontSize: fs).X + 12 * k);
                var plate = new Rect2(at + new Vector2(rad * .55f, rad * .25f), new Vector2(w, 21 * k));
                DrawStyleBox(Ui.Box(new Color("0f0a08"), 0, col, 1, 3), plate);
                DrawString(Ui.Bold, plate.Position + new Vector2(0, 16.5f * k), n, HorizontalAlignment.Center, w, fs, Ui.Text);

                int ns = (int)((r.Id == Lore.Agea ? 21 : 17) * k); float nw = 240 * k; var np = at + new Vector2(-nw / 2, -rad - 9 * k);
                DrawStringOutline(Ui.Title, np, info.Name, HorizontalAlignment.Center, nw, ns, (int)(6 * k), new Color("17100d")); DrawString(Ui.Title, np, info.Name, HorizontalAlignment.Center, nw, ns, new Color("fbf2e2"));

                if (r.Rising is double rise && r.Owner != Region.Rebels)
                {
                    var b = new Rect2(at + new Vector2(-32 * k, rad + 10 * k), new Vector2(64 * k, 7 * k));
                    DrawRect(b.Grow(1.5f), new Color(0, 0, 0, .75f)); DrawRect(new Rect2(b.Position, new Vector2(b.Size.X * (float)rise / 100, b.Size.Y)), rise >= 65 ? new Color("ff4a2e") : new Color("c8553a"));
                }
            }
        }
    }
}
