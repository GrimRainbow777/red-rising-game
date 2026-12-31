using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;
using Mood = RedRising.Rules.Mood;

namespace RedRising;

/// <summary>
/// The great pyramid of the Colors, in the order of the charts: Gold alone at the tip, Red carrying everything. The six that play a part in the match are lit in their hue.
/// How they feel can be seen in the stones themselves. Loyalty makes them bright, a Color that slows down has the first crack, one on strike breaks apart, and one that defies its House lies in pieces.
/// Once the Rising is known, a red line climbs the sides from the base.
/// </summary>
public partial class Pyramid : Control
{
    /// <summary>What the pyramid knows of one of the six.</summary>
    public readonly record struct Stone(float Loyalty, Obedience State, string Tip);
    /// <summary>Those who play no part of their own in the match, and who they are.</summary>
    static readonly (string Name, string Text)[] silent =
    [
        ("White", "They bless wars and duels, speak the sentence at trials, and keep the rites of the Society."), ("Yellow", "They heal bodies and minds, and they search for whatever is still unknown."), ("Green", "They write the code that every city, ship and screen runs on."),
        ("Violet", "They paint, act, sing and carve. Everything beautiful in the Society went through their hands."), ("Orange", "They mend everything that turns, burns or flies."), ("Brown", "They cook, clean and carry in every great house, and nobody asks them what they hear."),
        ("Obsidian", "They are raised on the ice for war, and believe that the Golds are gods."), ("Pink", "They are trained from childhood to please, and belong to somebody all their lives."),
    ];
    const float Gap = 1.5f;
    sealed record Cell(string Name, Vector2[] Shape, Vector2 Mid, float Sign, Vector2[][] Shards);
    static readonly Dictionary<Vector2I, Cell[]> plans = [];

    readonly Dictionary<Caste, Stone> stones = [], old = []; readonly float rising; readonly Caste? chosen; readonly Action<Caste> pick = null!; string over = ""; float change = 1;
    Cell[] cells = [];
    public Pyramid() { }
    /// <param name="was">How the stones looked before, so that a crack can be seen while it opens.</param>
    /// <param name="rising">How far the Rising has come, from 0 to 1.</param>
    public Pyramid(float width, Dictionary<Caste, Stone> stones, Dictionary<Caste, Stone>? was, float rising, Caste? chosen, Action<Caste> pick)
    {
        (this.stones, old, this.rising, this.chosen, this.pick) = (stones, was ?? stones, rising, chosen, pick); var size = new Vector2(width, MathF.Round(width * MathF.Sqrt(3) / 2)); CustomMinimumSize = size; MouseFilter = MouseFilterEnum.Pass; TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        var key = (Vector2I)size; if (!plans.TryGetValue(key, out var plan)) plan = plans[key] = Plan(size); cells = plan;
        foreach (var c in cells)
        {
            if (Enum.TryParse<Caste>(c.Name, true, out var caste)) { var b = this.Add(new Face(c.Shape, () => pick(caste)) { TooltipText = stones[caste].Tip }); b.MouseEntered += () => Point(c.Name); b.MouseExited += () => Point(""); }
            else { var b = this.Add(new Face(c.Shape, null) { TooltipText = $"{c.Name}\n{silent.First(s => s.Name == c.Name).Text}" }); b.MouseEntered += () => Point(c.Name); b.MouseExited += () => Point(""); }
        }
    }
    public override void _Ready() { if (stones.Any(s => old[s.Key].State != s.Value.State)) { Crack(); change = 0; var t = CreateTween(); t.TweenInterval(.15f); t.TweenMethod(Callable.From((float x) => { change = x; QueueRedraw(); }), 0f, 1f, .7f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out); } }
    /// <summary>The worst of what happens to the stones is heard, as deep as the crack is.</summary>
    void Crack() { int worst = stones.Max(s => (int)s.Value.State - (int)old[s.Key].State), state = stones.Where(s => (int)s.Value.State > (int)old[s.Key].State).Select(s => (int)s.Value.State).DefaultIfEmpty(0).Max(); Sfx.Play(worst > 0 ? $"ui_crack_{Math.Clamp(state, 1, 3)}" : "ui_heal", wait: .15f, gap: 1); }
    /// <summary>Lights up one stone, or none. The lines below the pyramid do it too.</summary>
    public void Point(string name) { over = name; QueueRedraw(); }

    // ------------------------------------------------------------ the plan, made once

    static Cell[] Plan(Vector2 size)
    {
        // Three rows of triangles and three bands. Equal rows make every triangle equal too.
        float k = 1 / MathF.Sqrt(3), top = MathF.Round(size.Y * .182f), band = (size.Y - 3 * top) / 3, x = size.X / 2; var all = new List<Cell>();
        void Put(string name, Vector2[] shape, Vector2 mid, float sign) { var s = Inset(shape, Gap); all.Add(new(name, s, mid, sign, Break(s, name))); }
        void Row(int row, params string[] names)
        {
            float y = row * top, half = top * k;
            for (int i = 0; i < names.Length; i++) { float cx = x + (i - names.Length / 2) * half; bool up = i % 2 == 0; Put(names[i], up ? [new(cx, y), new(cx + half, y + top), new(cx - half, y + top)] : [new(cx - half, y), new(cx + half, y), new(cx, y + top)], new(cx, y + top * (up ? .665f : .345f)), top * .47f); }
        }
        void Band(int row, params string[] names)
        {
            float y = 3 * top + row * band, low = y + band, a = y * k, b = low * k, step = 2 * a / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                bool first = i == 0, last = i == names.Length - 1; float l = x - a + i * step, r = l + step;
                Put(names[i], [new(l, y), new(r, y), new(last ? x + b : r, low), new(first ? x - b : l, low)], new((l + r) / 2 + (names.Length == 1 ? 0 : first ? -band * k / 3 : last ? band * k / 3 : 0), y + band / 2), band * .62f);
            }
        }
        Row(0, "Gold"); Row(1, "Silver", "White", "Copper"); Row(2, "Blue", "Yellow", "Green", "Violet", "Orange"); Band(0, "Gray"); Band(1, "Brown", "Obsidian", "Pink"); Band(2, "Red"); return [.. all];
    }
    /// <summary>A convex shape with every side moved inward.</summary>
    static Vector2[] Inset(Vector2[] p, float by)
    {
        var mid = p.Aggregate(Vector2.Zero, (a, b) => a + b) / p.Length; var q = new Vector2[p.Length];
        (Vector2 At, Vector2 Way) Side(int i) { Vector2 a = p[i], d = (p[(i + 1) % p.Length] - a).Normalized(), n = new(-d.Y, d.X); if (n.Dot(mid - a) < 0) n = -n; return (a + n * by, d); }
        for (int i = 0; i < p.Length; i++) { var (a, u) = Side((i + p.Length - 1) % p.Length); var (b, w) = Side(i); q[i] = Geometry2D.LineIntersectsLine(a, u, b, w) is { VariantType: Variant.Type.Vector2 } hit ? hit.AsVector2() : p[i]; }
        return q;
    }
    /// <summary>The pieces that a stone breaks into. Wide ones break in more places.</summary>
    static Vector2[][] Break(Vector2[] shape, string name)
    {
        if (!Enum.TryParse<Caste>(name, true, out _)) return []; var dice = new Random(name.Sum(c => c * 7)); float l = shape.Min(p => p.X), r = shape.Max(p => p.X), t = shape.Min(p => p.Y), b = shape.Max(p => p.Y); bool wide = r - l > 2.4f * (b - t); List<Vector2[]> all = [shape];
        void Cut(Vector2 at, float angle) { var n = Vector2.FromAngle(angle); all = [.. all.SelectMany(s => new[] { Half(s, at, n), Half(s, at, -n) }).Where(s => s.Length > 2)]; }
        if (wide) { int n = (int)((r - l) / 42); for (int i = 1; i <= n; i++) Cut(new(l + (r - l) * (i + (dice.NextSingle() - .5f) * .5f) / (n + 1), (t + b) / 2), (dice.NextSingle() - .5f) * 1.7f); }
        else { var c = new Vector2((l + r) / 2, t + (b - t) * .6f); float a = dice.NextSingle() * 3; for (int i = 0; i < 3; i++) Cut(c + new Vector2(dice.NextSingle() - .5f, dice.NextSingle() - .5f) * 7, a + i * 1.05f); }
        return [.. all];
        static Vector2[] Half(Vector2[] p, Vector2 at, Vector2 n)
        {
            var q = new List<Vector2>(); for (int i = 0; i < p.Length; i++) { Vector2 a = p[i], b = p[(i + 1) % p.Length]; float u = (a - at).Dot(n), w = (b - at).Dot(n); if (u >= 0) q.Add(a); if (u * w < 0) q.Add(a.Lerp(b, u / (u - w))); }
            return [.. q];
        }
    }

    // ------------------------------------------------------------ drawing

    static (float Light, float Open, float Apart) Look(Stone s) => s.State switch { Obedience.Willing => (.86f + .14f * Math.Clamp((s.Loyalty - 45) / 40, 0, 1), 0, 0), Obedience.Slowing => (.66f, .7f, 0), Obedience.Striking => (.52f, 1.5f, 1.2f), _ => (.36f, 2.1f, 2.6f) };
    public override void _Draw()
    {
        foreach (var c in cells) if (Enum.TryParse<Caste>(c.Name, true, out var caste)) Lit(c, caste); else Silent(c);
        if (cells.FirstOrDefault(c => c.Name == chosen?.ToString()) is { } open) { var frame = Inset(open.Shape, -2.2f); DrawPolyline([.. frame, frame[0]], Ui.Onyx, 4, true); DrawPolyline([.. frame, frame[0]], Ui.Text, 1.6f, true); }
        // The line of the Rising runs around the whole, a little outside.
        if (rising <= 0) return; const float out_ = 5; float k = 1 / MathF.Sqrt(3), x = Size.X / 2; float low = Size.Y + out_ - 1.5f, all = low + out_ * 2, wide = all * k, climb = all * Math.Clamp(rising, .04f, 1), high = low - climb;
        Vector2 a = new(x - wide, low), b = new(x + wide, low), s = new(climb * k, -climb); var ink = Hud.Rebel; DrawPolyline([a, new(x, low - all), b], Ui.Faint, 1, true); DrawPolyline([a + s, a, b, b + new Vector2(-s.X, s.Y)], ink, 2, true); foreach (int side in new[] { -1, 1 }) DrawCircle(new Vector2(x + side * (wide - climb * k), high), 2.6f, ink, true, -1, true);
    }
    /// <summary>A thin splinter can turn inside out while the cracks open. Then its line alone is drawn.</summary>
    void Fill(Vector2[] p, Color c) { if (Geometry2D.TriangulatePolygon(p).Length > 0) DrawColoredPolygon(p, c); DrawPolyline([.. p, p[0]], c, .8f, true); }
    /// <summary>The upper sides of a stone catch a little light, so that the pyramid looks cut and not printed.</summary>
    void Edge(Vector2[] p)
    {
        var mid = p.Aggregate(Vector2.Zero, (a, b) => a + b) / p.Length; for (int i = 0; i < p.Length; i++) { Vector2 a = p[i], b = p[(i + 1) % p.Length], n = (b - a).Orthogonal().Normalized(); if (n.Dot((a + b) / 2 - mid) < 0) n = -n; float lit = n.Dot(new(-.5f, -.86f)); if (lit > .2f) DrawLine(a - n, b - n, new(1, 1, 1, .34f * lit), 1, true); }
    }
    void Sign(Cell c, Color ink) { var s = new Vector2(c.Sign, c.Sign); DrawTextureRect(Ui.Icon(c.Name.ToLower()), new Rect2(c.Mid - s / 2, s), false, ink); }
    void Silent(Cell c) { bool hot = over == c.Name; Fill(c.Shape, new(.8f, .81f, .83f, hot ? .24f : .13f)); Sign(c, new(Ui.Silver, hot ? .95f : .5f)); }
    void Lit(Cell c, Caste caste)
    {
        var s = stones[caste]; var (light, open, apart) = Look(s); var (l0, o0, a0) = Look(old[caste]); (light, open, apart) = (Mathf.Lerp(l0, light, change), Mathf.Lerp(o0, open, change), Mathf.Lerp(a0, apart, change)); bool hot = over == c.Name; if (hot) light = Math.Min(1.12f, light + .14f);
        var hue = Ui.Of(caste); Color Shade(float by) => new(hue.R * by, hue.G * by, hue.B * by);
        if (open < .05f) { Fill(c.Shape, Shade(light)); Edge(c.Shape); }
        else for (int i = 0; i < c.Shards.Length; i++)
        {
            var piece = Inset(c.Shards[i], open / 2); var mid = piece.Aggregate(Vector2.Zero, (a, b) => a + b) / piece.Length; var push = (mid - c.Mid).Normalized() * apart * (.5f + .5f * (i % 3)); float turn = apart * .018f * (i % 2 == 0 ? 1 : -1);
            Vector2[] lies = [.. piece.Select(p => (p - mid).Rotated(turn) + mid + push)]; Fill(lies, Shade(light * (.88f + .12f * (i % 3)))); Edge(lies);
        }
        Sign(c, s.State >= Obedience.Striking ? Ui.Text : Ui.Onyx); if (s.State == Obedience.Defiant) DrawPolyline([.. c.Shape, c.Shape[0]], new(Ui.Bad, .9f * change), 1.2f, true);
    }

    /// <summary>A stone takes the mouse only within its own shape.</summary>
    partial class Face : RichButton
    {
        readonly Vector2[] shape = [];
        public Face() { }
        public Face(Vector2[] shape, Action? press)
        {
            var at = new Vector2(shape.Min(p => p.X), shape.Min(p => p.Y)); this.shape = [.. shape.Select(p => p - at)]; Position = at; Size = new(shape.Max(p => p.X) - at.X, shape.Max(p => p.Y) - at.Y); FocusMode = FocusModeEnum.None; Flat = true;
            foreach (var s in Kit.States) AddThemeStyleboxOverride(s, none); if (press != null) Pressed += press; else { MouseFilter = MouseFilterEnum.Pass; MouseDefaultCursorShape = CursorShape.Help; }
        }
        static readonly StyleBoxEmpty none = new();
        public override bool _HasPoint(Vector2 p) => Geometry2D.IsPointInPolygon(p, shape);
    }
}
