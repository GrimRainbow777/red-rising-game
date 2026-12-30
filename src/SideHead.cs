using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The view at the top of the province panel: a picture of its city from edge to edge, which sinks into the plate below. While a province has no picture yet,
/// a piece of a star chart takes its place, with its world rising from the lower edge and the province marked on it.
/// </summary>
public partial class Prospect : Control
{
    public const int High = 130;
    static readonly Shader view = new() { Code = """
        shader_type canvas_item;
        uniform sampler2D map : source_color, filter_linear, repeat_disable;
        uniform vec3 ground : source_color; uniform float aspect = 2.94;
        void fragment() {
            // Only a strip of the picture fits, a little above its middle, where cities have their towers. It breathes so slowly that nobody sees it move.
            float share = 1.7778 / aspect, near = 1.0 - 0.018 * (1.0 - cos(TIME * 0.06)); vec2 p = (UV - vec2(0.5, 0.5)) * near + vec2(0.5, 0.5), uv = vec2(p.x, 0.10 + p.y * share);
            // The picture is several times larger than its place, so every pixel is an average.
            vec2 d = vec2(dFdx(uv.x), dFdy(uv.y)) / 4.0; vec3 c = vec3(0.0); for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) c += textureLod(map, uv + (vec2(float(i), float(j)) - 1.5) * d, 0.0).rgb; c /= 16.0;
            float low = smoothstep(0.10, 1.0, UV.y); COLOR = vec4(mix(c, ground, 0.05 + 0.88 * pow(low, 1.25)), 1.0);
        }
        """ }, chart = new() { Code = """
        shader_type canvas_item;
        uniform sampler2D map : source_color, filter_linear_mipmap, repeat_enable;
        uniform vec3 ground : source_color; uniform vec2 size; uniform vec2 mid; uniform float big; uniform float tilt; uniform float lon0; uniform float ring;
        const float STEP = TAU / 36.0;
        float line(float px) { return 1.0 - smoothstep(0.35, 1.15, px); }
        void fragment() {
            vec2 q = (UV * size - mid) / big; float r = length(q); vec3 c = ground * 0.55;
            // Fine circles around the world, for its moons and the roads between them.
            for (int i = 0; i < 4; i++) c += 0.10 * line(abs(r - 1.10 - 0.17 * float(i)) * big);
            if (ring > 0.0) c += 0.45 * line(abs(r - ring) * big) * step(0.5, fract(atan(q.x, q.y) * 60.0));
            if (r < 1.0) {
                vec3 n = vec3(q.x, -q.y, sqrt(max(0.0, 1.0 - r * r))), m = vec3(n.x, n.y * cos(tilt) + n.z * sin(tilt), n.z * cos(tilt) - n.y * sin(tilt)); float lon = atan(m.x, m.z) + lon0, lat = asin(clamp(m.y, -1.0, 1.0));
                vec3 land = textureLod(map, vec2(lon / TAU + 0.5, 0.5 - lat / PI), 0.0).rgb; float grey = dot(land, vec3(0.3, 0.6, 0.1)); land = mix(vec3(grey), land, 0.45) * (0.10 + 0.55 * smoothstep(-0.1, 1.0, dot(n, normalize(vec3(-0.45, 0.70, 0.55)))));
                float a = abs(fract(lon / STEP + 0.5) - 0.5) * STEP * cos(lat), b = abs(fract(lat / STEP + 0.5) - 0.5) * STEP; c = land + vec3(0.15) * (line(a * big) * smoothstep(0.05, 0.25, cos(lat)) + line(b * big));
            }
            c += 0.55 * line(abs(r - 1.0) * big); float low = smoothstep(0.35, 1.0, UV.y); COLOR = vec4(mix(c, ground, 0.95 * low), 1.0);
        }
        """ };
    /// <summary>The pictures that were seen last, or null for a province without one. They are this panel's own copies, because each takes a few megabytes and the old ones have to go again.</summary>
    static readonly Dictionary<string, Texture2D?> views = []; static readonly List<string> recent = []; static readonly HashSet<string> asked = [];

    readonly int region; readonly string path = ""; Vector2? mark; readonly ColorRect back = null!;
    public Prospect() { }
    public Prospect(int region)
    {
        this.region = region; path = $"res://assets/footage/place_{region}.webp"; CustomMinimumSize = new(0, High); ClipContents = true; MouseFilter = MouseFilterEnum.Ignore;
        back = this.Add(new ColorRect { Color = new(Ui.Glass, 1) }).Fill().Quiet(); SetProcess(!Look(0));
    }
    public override void _Process(double delta) { if (Look(.3f)) SetProcess(false); }

    /// <summary>Puts the picture or the chart up as soon as it is clear which of them it will be. False while the picture is still being loaded.</summary>
    bool Look(float fade)
    {
        if (!views.TryGetValue(path, out var t))
        {
            if (!asked.Contains(path)) { if (ResourceLoader.Exists(path) && ResourceLoader.LoadThreadedRequest(path, "Texture2D", false, ResourceLoader.CacheMode.Ignore) == Error.Ok) { asked.Add(path); return false; } }
            else { var s = ResourceLoader.LoadThreadedGetStatus(path); if (s == ResourceLoader.ThreadLoadStatus.InProgress) return false; if (s == ResourceLoader.ThreadLoadStatus.Loaded) t = ResourceLoader.LoadThreadedGet(path) as Texture2D; asked.Remove(path); }
            views[path] = t;
        }
        if (t == null) { Chart(fade); return true; }
        recent.Remove(path); recent.Add(path); if (recent.Count > 12) { views.Remove(recent[0]); recent.RemoveAt(0); }
        Put(view, fade).SetShaderParameter("map", t); return true;
    }
    ShaderMaterial Put(Shader s, float fade)
    {
        var skin = new ShaderMaterial { Shader = s }; skin.SetShaderParameter("ground", new Color(Ui.Glass, 1)); var r = this.Add(new ColorRect { Material = skin }).Fill().Quiet(); MoveChild(r, 1);
        r.Resized += () => { skin.SetShaderParameter("aspect", r.Size.X / r.Size.Y); skin.SetShaderParameter("size", r.Size); }; if (fade > 0) r.Appear(fade); return skin;
    }
    void Chart(float fade)
    {
        var info = Lore.Regions[region]; var art = MapArt.Of(info.World); if (MapArt.Now<Texture2D>(MapArt.SmallPath(art.Art)) is not { } map) return; const float rise = .9f; bool aloft = info.Satellite && region != Lore.Ceres;
        // The province lies a good way up on the face of its world. What circles above it is marked on its road.
        float big = aloft ? 150 : 185; var mid = new Vector2(264, aloft ? 208 : 196); var skin = Put(chart, fade); skin.SetShaderParameter("map", map); skin.SetShaderParameter("mid", mid); skin.SetShaderParameter("big", big); skin.SetShaderParameter("ring", aloft ? 1.18f : 0);
        skin.SetShaderParameter("tilt", aloft ? -.6f : MapGeo.Rad(info.Lat) - rise); skin.SetShaderParameter("lon0", aloft ? MapGeo.Rad(art.FlatLon) : MapGeo.Rad(info.Lon)); mark = mid - new Vector2(0, aloft ? big * 1.18f : big * MathF.Sin(rise));
        var pin = this.Add(new Control()).Fill().Quiet(); MoveChild(pin, 2); pin.Draw += () =>
        {
            var at = mark.Value; pin.DrawArc(at, 6, 0, Mathf.Tau, 24, Ui.Text, 1.2f, true); foreach (var d in new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right }) pin.DrawLine(at + d * 6, at + d * 12, Ui.Text, 1.2f);
            if (info.Satellite) return; string where = $"{Math.Abs(info.Lat):0}° {(info.Lat < 0 ? "S" : "N")}   {Math.Abs(info.Lon):0}° {(info.Lon < 0 ? "W" : "E")}"; var from = at + new Vector2(-18 - Ui.Cond.GetStringSize(where, fontSize: 13).X, 5);
            pin.DrawStringOutline(Ui.Cond, from, where, fontSize: 13, size: 5, modulate: new(Ui.Onyx, .7f)); pin.DrawString(Ui.Cond, from, where, fontSize: 13, modulate: new(1, 1, 1, .85f));
        };
        if (fade > 0) pin.Appear(fade);
    }

    /// <summary>Where a badge begins and ends in its square picture, from 0 to 1, so that its tip can stand on a line.</summary>
    public static (float Crown, float Tip) Span(Texture2D t)
    {
        if (spans.TryGetValue(t, out var f)) return f; if (t.GetImage() is not { } i) return spans[t] = Pennon.Span; if (i.IsCompressed()) { i = (Image)i.Duplicate(); i.Decompress(); }
        var used = i.GetUsedRect(); return spans[t] = used.Size.Y == 0 ? (0, 1) : ((float)used.Position.Y / i.GetHeight(), (float)used.End.Y / i.GetHeight());
    }
    static readonly Dictionary<Texture2D, (float, float)> spans = [];
}
