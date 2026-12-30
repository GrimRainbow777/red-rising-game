using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The head of the province panel, set like the first page of a dossier: a photograph of the city in a thin white frame, with room below it for the name.
/// Nothing darkens the photograph. What has to be written on it stands on small plates that are flush with its corners.
/// </summary>
public partial class Prospect : Control
{
    /// <summary>The air around the photograph, how tall it can be and how low where much has to be said, and how much room the name takes below it.</summary>
    public const int Air = 8, Tall = 108, Low = 80, Foot = 55;
    static readonly Shader view = new() { Code = """
        shader_type canvas_item;
        uniform sampler2D map : source_color, filter_linear, repeat_disable; uniform float aspect = 3.4;
        void fragment() {
            // Only a strip of the picture fits, a little above its middle, where cities have their towers. It breathes so slowly that nobody sees it move.
            float share = 1.7778 / aspect, near = 1.0 - 0.018 * (1.0 - cos(TIME * 0.06)); vec2 p = (UV - vec2(0.5, 0.5)) * near + vec2(0.5, 0.5), uv = vec2(p.x, 0.38 - share * 0.5 + p.y * share);
            // The picture is several times larger than its place, so every pixel is an average.
            vec2 d = vec2(dFdx(uv.x), dFdy(uv.y)) / 4.0; vec3 c = vec3(0.0); for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) c += textureLod(map, uv + (vec2(float(i), float(j)) - 1.5) * d, 0.0).rgb; COLOR = vec4(c / 16.0, 1.0);
        }
        """ };
    /// <summary>The pictures that were seen last, or null for a province without one. They are this panel's own copies, because each takes a few megabytes and the old ones have to go again.</summary>
    static readonly Dictionary<string, Texture2D?> views = []; static readonly List<string> recent = []; static readonly HashSet<string> asked = [];

    readonly string path = ""; readonly Control photo = null!;
    public Prospect() { }
    public Prospect(int region, int high)
    {
        path = $"res://assets/footage/place_{region}.webp"; CustomMinimumSize = new(0, Air + high + Foot); MouseFilter = MouseFilterEnum.Ignore;
        photo = this.Add(new Control()).Quiet(); photo.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); (photo.OffsetLeft, photo.OffsetTop, photo.OffsetRight, photo.OffsetBottom) = (Air, Air, -Air, -Foot);
        photo.Add(new ColorRect { Color = Ui.Onyx }).Fill().Quiet(); var frame = photo.Add(new Panel()).Fill().Quiet(); frame.AddThemeStyleboxOverride("panel", Kit.Shared("photograph", () => { var b = Ui.Box(Colors.Transparent, 0, new Color(1, 1, 1, .55f)); b.DrawCenter = false; return b; })); SetProcess(!Look(0));
    }
    public override void _Process(double delta) { if (Look(.3f)) SetProcess(false); }

    /// <summary>Puts the picture up as soon as it is there. False while it is still being loaded.</summary>
    bool Look(float fade)
    {
        if (!views.TryGetValue(path, out var t))
        {
            if (!asked.Contains(path)) { if (ResourceLoader.Exists(path) && ResourceLoader.LoadThreadedRequest(path, "Texture2D", false, ResourceLoader.CacheMode.Ignore) == Error.Ok) { asked.Add(path); return false; } }
            else { var s = ResourceLoader.LoadThreadedGetStatus(path); if (s == ResourceLoader.ThreadLoadStatus.InProgress) return false; if (s == ResourceLoader.ThreadLoadStatus.Loaded) t = ResourceLoader.LoadThreadedGet(path) as Texture2D; asked.Remove(path); }
            views[path] = t;
        }
        if (t == null) return true; recent.Remove(path); recent.Add(path); if (recent.Count > 12) { views.Remove(recent[0]); recent.RemoveAt(0); }
        var skin = new ShaderMaterial { Shader = view }; skin.SetShaderParameter("map", t); var r = photo.Add(new ColorRect { Material = skin }).Fill().Quiet(); photo.MoveChild(r, 1);
        void Shape() { if (r.Size.Y > 0) skin.SetShaderParameter("aspect", r.Size.X / r.Size.Y); } r.Resized += Shape; Shape(); if (fade > 0) r.Appear(fade); return true;
    }

    /// <summary>A small print of the same photograph, for a list. All of them lie on one sheet, which tools/footage/contact.py makes.</summary>
    public static Control Print(int region)
    {
        if (!prints.TryGetValue(region, out var t)) prints[region] = t = new() { Atlas = sheet ??= GD.Load<Texture2D>("res://assets/footage/contact.webp"), Region = new(region % 8 * 104, region / 8 * 56, 104, 56) };
        return new TextureRect { Texture = t, CustomMinimumSize = new(56, 30), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale }.Quiet().Mid();
    }
    static readonly Dictionary<int, AtlasTexture> prints = []; static Texture2D? sheet;

    /// <summary>Where a badge begins and ends in its square picture, from 0 to 1, so that its tip can stand on a line.</summary>
    public static (float Crown, float Tip) Span(Texture2D t)
    {
        if (spans.TryGetValue(t, out var f)) return f; if (t.GetImage() is not { } i) return spans[t] = Pennon.Span; if (i.IsCompressed()) { i = (Image)i.Duplicate(); i.Decompress(); }
        var used = i.GetUsedRect(); return spans[t] = used.Size.Y == 0 ? (0, 1) : ((float)used.Position.Y / i.GetHeight(), (float)used.End.Y / i.GetHeight());
    }
    static readonly Dictionary<Texture2D, (float, float)> spans = [];
}
