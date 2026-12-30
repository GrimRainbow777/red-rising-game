using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Names and small helpers that every part of the HC shares: the large screen, the small one and the frame over the map.</summary>
public static class Hc
{
    public static readonly Channel[] Channels = [Channel.Society, Channel.Legions, Channel.Circuit, Channel.Net];
    public static string Name(Channel c) => c switch { Channel.Society => "The Society Channel", Channel.Legions => "The Legions", Channel.Circuit => "The Circuit", _ => "The holoNet" };
    public static string Short(Channel c) => c switch { Channel.Society => "Society", Channel.Legions => "Legions", Channel.Circuit => "Circuit", _ => "holoNet" };
    /// <summary>"Agea, Mars", or the name of the channel for what happened nowhere.</summary>
    public static string Place(Story s) => s.Region < 0 ? Name(s.Channel) : Lore.Regions[s.Region] is var r && r.Name == Lore.Of(r.World).Name ? r.Name : $"{r.Name}, {Lore.Of(r.World).InText}";
    /// <summary>The red of what is live, and of a stolen signal.</summary>
    public static readonly Color Live = new("d93a2b"), Gold = new("e2b54a");
    static Font? hand;
    /// <summary>Written by hand. Only those who break into the signal write like that.</summary>
    public static Font Hand => hand ??= GD.Load<Font>("res://assets/fonts/grace-400.woff2");
    static bool warm;
    /// <summary>
    /// The first time the HC opens it must not stutter. So while a match begins, its shaders are read and its code is compiled in the background, which would otherwise take a quarter of a second at the first press of N.
    /// </summary>
    public static void Warm()
    {
        if (warm) return; warm = true; foreach (var s in new[] { "hc_side", "hc_room", "hc_film", "hc_marble", "hc_cutout" }) MapArt.Material(s); _ = Hand;
        const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        new System.Threading.Thread(() =>
        {
            foreach (var t in typeof(Hc).Assembly.GetTypes()) if ((t.FullName ?? "").StartsWith("RedRising.Hc") && !t.ContainsGenericParameters) foreach (var m in t.GetMethods(own).Cast<System.Reflection.MethodBase>().Concat(t.GetConstructors(own)))
                if (!m.IsAbstract && !m.ContainsGenericParameters && m.GetMethodBody() != null) System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle);
        }) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "HC" }.Start();
    }
    /// <summary>The largest size at which the words fit into one line.</summary>
    public static int Fit(Font f, string text, float wide, int most, int least = 12) { int s = most; float w = f.GetStringSize(text, fontSize: s).X; if (w > wide) s = Math.Max(least, (int)(s * wide / w)); while (s > least && f.GetStringSize(text, fontSize: s).X > wide) s--; return s; }
    /// <summary>How far a part of a movement has come, when the whole has come to t. It begins fast and ends softly.</summary>
    public static float Part(float t, float from, float to) { float x = Math.Clamp((t - from) / (to - from), 0, 1); return 1 - (1 - x) * (1 - x) * (1 - x); }
    public static float Dice(int seed, int n) { uint x = (uint)(seed * 374761393 + n * 668265263); x = (x ^ x >> 13) * 1274126177; return ((x ^ x >> 16) & 0xffff) / 65536f; }
}

/// <summary>
/// The signs of the four channels, drawn with a few lines so that they stay sharp at every size: the winged pyramid of the Society, the eagle that the legions carry in front of them,
/// the white circle of the Bleeding Place with two razors over it, and the sign of the Society as the holoNet wears it, cut to pieces and crossed out.
/// </summary>
public partial class HcSign : Control
{
    public Channel Channel; public Color Ink = Ui.Text; public float Radius = 27, Grown = 1, Clock; public bool Backed;
    public HcSign() { MouseFilter = MouseFilterEnum.Ignore; }
    public HcSign(Channel c, float radius, Color ink) : this() { (Channel, Radius, Ink) = (c, radius, ink); CustomMinimumSize = new(radius * 5.1f, radius * 2.3f); }
    public override void _Draw() => Paint(this, Channel, Size / 2, Radius, Ink, Grown, Clock, Backed);

    /// <summary>Grown goes from 0 to 1 while the sign draws itself.</summary>
    public static void Paint(CanvasItem on, Channel c, Vector2 mid, float r, Color ink, float grown = 1, float clock = 0, bool backed = false)
    {
        float w = Math.Max(1.15f, r * .088f); if (backed) on.DrawCircle(mid, r, new(0, 0, 0, .5f * Math.Min(1, grown * 2)), true, -1, true);
        void Line(float from, float to, float thick, Color tint, params Vector2[] p) => Stroke(on, [.. p.Select(x => mid + x * r)], tint, w * thick, Hc.Part(grown, from, to));
        switch (c)
        {
            case Channel.Society:
                Line(0, .5f, 1, ink, Ring(1)); Line(.25f, .75f, 1, ink, Pyramid);
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Line(.45f + i * .1f, .8f + i * .1f, 1, ink, new(s * (1.13f - i * .045f), -.41f + i * .335f), new(s * (2.48f - i * .37f), -.41f + i * .335f));
                break;
            case Channel.Legions:
                // An eagle with raised wings on its staff, and the triangle of a House below.
                Line(0, .5f, 1.1f, ink, new(0, 1.08f), new(0, -.42f)); Line(.2f, .5f, 1.1f, ink, new(0, -1.08f), new(.17f, -.72f), new(0, -.36f), new(-.17f, -.72f), new(0, -1.08f), new(.05f, -.97f));
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Line(.3f + i * .12f, .75f + i * .12f, 1.05f, ink, new(s * .19f, -.10f + i * .29f), new(s * (.98f - i * .20f), -.34f + i * .25f), new(s * (1.72f - i * .32f), -1.02f + i * .33f));
                Line(.6f, 1, 1, ink, new(-.30f, .62f), new(.30f, .62f), new(0, 1.12f), new(-.30f, .62f), new(-.22f, .62f)); break;
            case Channel.Circuit:
                Line(0, .6f, 1.9f, ink, Ring(.92f)); Line(.3f, .8f, .55f, new(ink, ink.A * .7f), Ring(.66f));
                foreach (int s in new[] { -1, 1 }) { Line(.4f, 1, .9f, ink, new(s * 1.62f, -1.02f), new(s * -1.18f, .80f)); Line(.7f, 1, 1.7f, ink, new(s * -1.18f, .80f), new(s * -1.56f, 1.05f)); Line(.8f, 1, 1, ink, new(s * -1.05f, .98f), new(s * -1.30f, .62f)); }
                break;
            default:
                Vector2 Slip(Vector2 p) { int band = (int)MathF.Floor((p.Y + 1.1f) * 4.6f); float now = MathF.Floor(clock * 2.2f), still = band switch { 2 => .30f, 4 => -.17f, 7 => .20f, _ => 0 }; if (clock > 0 && Hc.Dice(band, (int)now) > .82f) still += (Hc.Dice(band + 31, (int)now) - .5f) * .9f; return p + new Vector2(still, 0); }
                void Torn(float from, float to, params Vector2[] p) { float part = Hc.Part(grown, from, to); if (part <= 0) return; var all = new List<Vector2>(); foreach (var (a, b) in p.Zip(p.Skip(1))) { int n = Math.Max(1, (int)(a.DistanceTo(b) / .11f)); for (int i = 0; i < n * part; i++) { all.Add(mid + (Slip(a.Lerp(b, (i + .5f) / n)) + (b - a) / n * -.56f) * r); all.Add(mid + (Slip(a.Lerp(b, (i + .5f) / n)) + (b - a) / n * .56f) * r); } } if (all.Count > 1) on.DrawMultiline([.. all], ink, w); }
                Torn(0, .5f, Ring(1, 60)); Torn(.2f, .7f, Pyramid); for (int i = 0; i < 3; i++) Torn(.4f, .9f, new(-(1.13f - i * .045f), -.41f + i * .335f), new(-(2.48f - i * .37f), -.41f + i * .335f)); Torn(.5f, .9f, new(1.13f, -.41f), new(1.72f, -.52f)); Torn(.6f, 1, new(1.25f, .02f), new(2.02f, .34f)); Torn(.7f, 1, new(1.02f, .30f), new(1.46f, .92f));
                if (Hc.Part(grown, .7f, 1) is > 0 and var x) Slash(on, mid + new Vector2(-1.30f, .98f) * r, mid + new Vector2(1.42f, -1.10f) * r, x, Ui.RebelRed with { A = ink.A }, w * 2.1f); break;
        }
    }
    static readonly Vector2[] Pyramid = [new(0, -.82f), new(.74f, .44f), new(-.74f, .44f), new(0, -.82f), new(.03f, -.77f)];
    static Vector2[] Ring(float r, int n = 72) => [.. Enumerable.Range(0, n + 2).Select(i => new Vector2(MathF.Sin(i * MathF.Tau / n), -MathF.Cos(i * MathF.Tau / n)) * r)];
    /// <summary>Draws a part of a line, measured from its beginning.</summary>
    static void Stroke(CanvasItem on, Vector2[] p, Color c, float w, float part)
    {
        if (part <= 0) return;
        if (part < 1) { float left = part * p.Zip(p.Skip(1), (a, b) => a.DistanceTo(b)).Sum(); var cut = new List<Vector2> { p[0] }; for (int i = 1; i < p.Length; i++) { float d = p[i - 1].DistanceTo(p[i]); if (d >= left) { cut.Add(p[i - 1].Lerp(p[i], left / Math.Max(d, 1e-4f))); break; } cut.Add(p[i]); left -= d; } p = [.. cut]; }
        on.DrawPolyline(p, c, w, true);
    }
    /// <summary>One quick stroke of a brush.</summary>
    public static void Slash(CanvasItem on, Vector2 a, Vector2 b, float part, Color c, float w)
    {
        var way = (b - a) * part; var side = new Vector2(-way.Y, way.X).Normalized(); int n = 14; var up = new List<Vector2>(); var low = new List<Vector2>();
        for (int i = 0; i <= n; i++) { float t = i / (float)n, half = w * (.35f + .65f * MathF.Sin(MathF.PI * Math.Clamp(t * .8f + .16f, 0, 1))) * .5f, bend = MathF.Sin(t * MathF.PI) * w * .5f; var p = a + way * t + side * bend; up.Add(p + side * half * (.8f + .4f * Hc.Dice(i, 3))); low.Add(p - side * half * (.8f + .4f * Hc.Dice(i, 7))); }
        low.Reverse(); on.DrawColoredPolygon([.. up, .. low], c); on.DrawPolyline([.. up], c, 1, true); on.DrawPolyline([.. low], c, 1, true);
    }
}

/// <summary>
/// The pyramid of the Society, turning slowly on black. It is what the HC shows when there is nothing to show: black screens, a picture that is missing, the moment before one arrives.
/// </summary>
public partial class HcPyramid : Control
{
    public string Text = ""; public float Clock, Scale1 = 1; public bool Black = true;
    public HcPyramid() { MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double delta) { if (!IsVisibleInTree()) return; Clock += (float)delta; QueueRedraw(); }
    public override void _Draw()
    {
        if (Black) DrawRect(new(default, Size), new("020203")); var o = new Vector2(Size.X / 2, Size.Y * (Text == "" ? .47f : .41f)); float r = Size.Y * .165f * Scale1, turn = Clock * .32f + .5f; var white = new Color("e9e9e6");
        // Seen a little from above: a square foot, four edges that meet at the top, and three bars on every face.
        Vector2 On(float x, float y, float z) { float c = MathF.Cos(turn), s = MathF.Sin(turn), a = x * c - z * s, d = x * s + z * c; float near = 5.4f / (5.4f - d); return o + new Vector2(a, -y * .94f + d * .20f) * r * near; }
        Vector3[] foot = [new(-1, -.72f, -1), new(1, -.72f, -1), new(1, -.72f, 1), new(-1, -.72f, 1)]; Vector2 At(Vector3 p) => On(p.X, p.Y, p.Z); var top = At(new(0, 1.05f, 0)); var peak = new Vector3(0, 1.05f, 0);
        var sides = Enumerable.Range(0, 4).Select(i => (A: foot[i], B: foot[(i + 1) % 4])).ToList();
        foreach (var (a, b) in sides)
        {
            Vector2 p = At(a), q = At(b); bool front = (q - p).Cross(top - p) > 0; if (!front) { DrawLine(p, q, new(white, .16f), 1, true); continue; }
            var m = (a + b) / 2; float c = MathF.Cos(turn), s = MathF.Sin(turn), nx = m.X * c - m.Z * s, lit = Math.Clamp(.5f - nx * .55f, 0, 1); DrawColoredPolygon([p, q, top], new Color(white, .03f + .13f * lit));
            for (int i = 1; i <= 3; i++) { float k = i * .235f; DrawLine(At(a.Lerp(peak, k)), At(b.Lerp(peak, k)), new(white, .20f + .35f * lit), 1.4f * Scale1, true); }
            DrawPolyline([p, q, top, p], new(white, .55f + .45f * lit), 1.8f * Scale1, true);
        }
        float ring = r * 1.92f; var mid = o + new Vector2(0, -r * .02f); DrawArc(mid, ring, 0, MathF.Tau, 128, new(white, .85f), 2 * Scale1, true);
        for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 3; i++) { float y = mid.Y + (i - 1) * ring * .30f, x = MathF.Sqrt(Math.Max(0, ring * ring - (y - mid.Y) * (y - mid.Y))) + ring * .13f; DrawLine(new(mid.X + side * x, y), new(mid.X + side * (ring * (2.15f - i * .30f)), y), new(white, .85f), 2 * Scale1, true); }
        if (Text == "") return; float words = Ui.SerifItalic.GetStringSize(Text, fontSize: 21).X, most = Size.X * .7f, wide = words <= most ? most : Math.Min(most, words / 2 * 1.14f + 40);   // Two lines of about the same length, never one word alone.
        DrawMultilineString(Ui.SerifItalic, new((Size.X - wide) / 2, mid.Y + ring + 52), Text, HorizontalAlignment.Center, wide, 21, 2, new(white, .82f));
    }
}

/// <summary>The line of short news that runs below every picture. It is written once and then only moved.</summary>
public partial class HcTicker : Control
{
    string tag = "", said = ""; Color metal; readonly Strip strip = new(); readonly HcSheet veil; readonly Control window = new() { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }; float x;
    public float Speed = 58; public int FontSize = 16; public Color Back = new("0a0b0d");
    /// <summary>For one headline alone: it stands still if there is room for it, and if not it can be read from the beginning before it moves on.</summary>
    public bool Rests; float rest;
    public HcTicker() { MouseFilter = MouseFilterEnum.Ignore; veil = new() { Paint = Veil }; window.AddChild(strip); AddChild(window); window.AddChild(veil); veil.Fill(); Resized += Fit; }
    /// <summary>The tag stands still on the left, on a plate of its own color.</summary>
    public void Say(string tag, Color metal, IEnumerable<string> lines)
    {
        var list = lines.ToList(); string all = tag + metal + "|" + string.Join("|", list); if (all == said) return; said = all; (this.tag, this.metal) = (tag, metal); strip.Lines = list; strip.Ink = Ui.Text; if (Rests) { (x, rest) = (Strip.Air + FontSize * .96f - 8, 1.8f); veil.QueueRedraw(); } Fit(); QueueRedraw();
    }
    /// <summary>The words come out of the dark and go back into it. No letter is cut by the edge.</summary>
    void Veil(Control on) { float w = FontSize * 1.6f, h = on.Size.Y; Color a = Back, b = new(Back, 0); if (rest <= 0) on.DrawPolygon([new(0, 1), new(w, 1), new(w, h), new(0, h)], [a, b, b, a]); on.DrawPolygon([new(on.Size.X - w, 1), new(on.Size.X, 1), new(on.Size.X, h), new(on.Size.X - w, h)], [b, a, a, b]); }
    float Plate => tag == "" ? 0 : Ui.Semi.GetStringSize(tag, fontSize: FontSize).X + FontSize * 2;
    void Fit() { window.Position = new(Plate, 0); window.Size = new(Math.Max(0, Size.X - Plate), Size.Y); strip.High = Size.Y; strip.FontSize = FontSize; strip.Measure(); strip.Still = Rests && strip.Alone <= window.Size.X - 8 ? window.Size.X : 0; veil.Visible = strip.Still == 0; strip.Size = new(strip.Round * 2 + Strip.Widest, Size.Y); strip.QueueRedraw(); }
    public override void _Process(double delta) { if (!IsVisibleInTree() || strip.Round <= 0) return; if (strip.Still > 0) { strip.Position = default; return; } if (rest > 0) { rest -= (float)delta; strip.Position = new(-x, 0); if (rest <= 0) veil.QueueRedraw(); return; } x = (x + (float)delta * Speed) % strip.Round; strip.Position = new(-x, 0); }
    public override void _Draw() { DrawRect(new(default, Size), Back); DrawRect(new(0, 0, Size.X, 1), Ui.Faint); if (tag == "") return; DrawRect(new(0, 0, Plate, Size.Y), metal); DrawString(Ui.Semi, new(0, Size.Y / 2 + FontSize * .36f), tag, HorizontalAlignment.Center, Plate, FontSize, Ui.Onyx); }

    sealed partial class Strip : Control
    {
        public const float Widest = 2400; public List<string> Lines = []; public Color Ink; public float High, Round, Still; public int FontSize = 16; public float Alone => Lines.Count == 1 ? Ui.Medium.GetStringSize(Lines[0], fontSize: FontSize).X : 9999; public const float Air = 26; readonly List<float> starts = [];
        public Strip() { MouseFilter = MouseFilterEnum.Ignore; }
        /// <summary>A short program is repeated until it is wider than any screen. Its size must say so, because nothing is drawn of a control that has left the screen.</summary>
        public void Measure() { starts.Clear(); Round = 0; foreach (var l in Lines) { starts.Add(Round); Round += Ui.Medium.GetStringSize(l, fontSize: FontSize).X + Air * 2 + FontSize * .7f; } }
        public override void _Draw()
        {
            if (Round <= 0) return; float y = MathF.Round(High / 2 + FontSize * .36f), s = FontSize * .32f; if (Still > 0) { DrawString(Ui.Medium, new(MathF.Round((Still - Alone) / 2), y), Lines[0], fontSize: FontSize, modulate: Ink); return; }
            for (float o = 0; o < Round + Widest; o += Round) for (int i = 0; i < Lines.Count; i++) { float x = o + starts[i] + Air + s * 2; DrawColoredPolygon([new(x - Air, High / 2 + s * .9f), new(x - Air + s, High / 2 - s * .9f), new(x - Air + s * 2, High / 2 + s * .9f)], new(Ink, .42f)); DrawString(Ui.Medium, new(x + s, y), Lines[i], fontSize: FontSize, modulate: Ink); }
        }
    }
}

/// <summary>
/// The lower third: the plate with the name of whoever speaks, in the hue of their Color, the headline and the lead. Each channel has its own: a slab of marble for the Society, a hard plate with a cut edge for the Legions,
/// silver with a double line of gold for the Circuit, and strips of black tape for the holoNet, on which somebody has written by hand.
/// </summary>
public partial class HcThird : Control
{
    Channel style; Speaker who = new("", "", "", "808890"); string head = "", lead = ""; Color hue; ColorRect? marble; float shown; int seed;
    /// <summary>From 0 to 1 while the plates come in and the words appear.</summary>
    public float Grown { get => shown; set { shown = value; QueueRedraw(); if (marble != null) { marble.Visible = style == Channel.Society && value > 0; float w = Size.X * Hc.Part(value, .05f, .45f); marble.Position = new((Size.X - w) / 2, Tag); marble.Size = new(w, Size.Y - Tag); ((ShaderMaterial)marble.Material).SetShaderParameter("size", marble.Size); } } }
    const float Tag = 30;
    public HcThird() { MouseFilter = MouseFilterEnum.Ignore; marble = this.Add(new ColorRect { Material = MapArt.Material("hc_marble"), ShowBehindParent = true }.Quiet()); marble.Visible = false; }
    public void Say(Channel style, Speaker who, string head, string lead) { (this.style, this.who, this.head, this.lead) = (style, who, head, lead); hue = new Color(who.Color); seed = head.Length * 7 + lead.Length; Grown = Grown; }
    /// <summary>Where the plate with the name begins, so that it stands clear of the presenter.</summary>
    public float NameAt = 0; public const float Middle = -1;
    /// <summary>The size of the lead. It may become smaller when a story has much to say.</summary>
    const int Said = 20;
    /// <summary>By how much the plate can be lower, because its lead is only one line long.</summary>
    public static float Spare(Channel c, string lead, float w) => c == Channel.Net ? Ui.Cond.GetStringSize(lead, fontSize: 21).X <= w - 60 ? 31 : 0 : Ui.Body.GetStringSize(lead, fontSize: Said).X <= w - (c switch { Channel.Society => 64, Channel.Legions => 92, _ => 76 }) ? 22 : 0;

    public override void _Draw()
    {
        if (shown <= 0 || head == "") return; float w = Size.X, h = Size.Y, tag = Hc.Part(shown, 0, .3f), plate = Hc.Part(shown, .05f, .45f), words = Math.Clamp((shown - .35f) / .35f, 0, 1), rest = Hc.Part(shown, .6f, 1); var ink = Ui.Onyx;
        switch (style)
        {
            case Channel.Society:
            {
                if (plate >= 1) { DrawRect(new(7, Tag + 7, w - 14, h - Tag - 14), new(ink, .30f), false, 1); }
                int size = Hc.Fit(Ui.Title, head, w - 64, 36, 20); float y = Tag + 24 + size * .84f; Letters(Ui.Title, head, new(32, y), size, ink, words); Lead(lead, new(34, y + 14), w - 66, Said, new("1d1f23"), rest); Plate(NameAt < 0 ? w / 2 : NameAt, NameAt < 0 ? 1 : 0, tag, false); break;
            }
            case Channel.Legions:
            {
                float cut = 22, x = w * (1 - plate); DrawColoredPolygon([new(x + cut, Tag), new(w, Tag), new(w, h), new(x, h)], Ui.Silver); DrawColoredPolygon([new(x + cut, Tag), new(x + cut + 9, Tag), new(x + 9, h), new(x, h)], hue.Darkened(.25f)); for (int i = 0; i < 3; i++) DrawColoredPolygon([new(w - 26 - i * 13, h), new(w - 20 - i * 13, h), new(w - 16 - i * 13, h - 8), new(w - 22 - i * 13, h - 8)], new(ink, .55f));
                int size = Hc.Fit(Ui.Title, head, w - 92, 32, 19); float y = Tag + 18 + size * .84f; Letters(Ui.Title, head, new(46, y), size, ink, words); Lead(lead, new(48, y + 11), w - 94, Said, new("1d1f23"), rest); Plate(cut, 0, tag, true); break;
            }
            case Channel.Circuit:
            {
                float half = w / 2 * plate; var box = new Rect2(w / 2 - half, Tag, half * 2, h - Tag); DrawRect(box, Ui.Silver); if (plate > .6f) { DrawRect(box.Grow(-3), Hc.Gold.Darkened(.22f), false, 3); DrawRect(box.Grow(-8), Hc.Gold.Darkened(.30f), false, 1); foreach (float x in new[] { box.Position.X, box.End.X }) { var m = new Vector2(x, box.GetCenter().Y); DrawColoredPolygon([m - new Vector2(0, 13), m + new Vector2(13, 0), m + new Vector2(0, 13), m - new Vector2(13, 0)], Hc.Gold); DrawPolyline([m - new Vector2(0, 7), m + new Vector2(7, 0), m + new Vector2(0, 7), m - new Vector2(7, 0), m - new Vector2(0, 7)], ink, 1.4f, true); } }
                int size = Hc.Fit(Ui.Title, head, w - 76, 32, 19); float y = Tag + 21 + size * .84f; Letters(Ui.Title, head, new(38, y), size, ink, words, w - 76); Lead(lead, new(38, y + 11), w - 76, Said, new("1d1f23"), rest, HorizontalAlignment.Center, 15); Plate(w / 2, 1, tag, false); break;
            }
            default:
            {
                // Tape that somebody has stuck over the picture, and a hand that was in a hurry.
                var f = Hc.Hand; int size = Hc.Fit(f, head, w - 70, 52, 28); float wide = f.GetStringSize(head, fontSize: size).X + 44, high = size * 1.12f, y = Tag + 6; DrawSetTransform(new(0, y), -.012f); Tape(0, 0, wide * plate, high, 1); int n = (int)MathF.Ceiling(head.Length * words); DrawString(f, new(20, size * .86f), head[..n], fontSize: size, modulate: new("f4f2ec"));
                if (words >= 1) HcSign.Slash(this, new(20, high - 3), new(wide * .72f, high + 1), Hc.Part(shown, .72f, .95f), Ui.RebelRed, 5); DrawSetTransform(default); y += high + 9; int at = 0; int seen = (int)(lead.Length * Math.Clamp((shown - .55f) / .45f, 0, 1));
                foreach (var line in Even(Ui.Cond, lead, w - 60, 21)) { float lw = Ui.Cond.GetStringSize(line, fontSize: 21).X + 24, dx = Hc.Dice(seed, at) * 14; if (seen <= at) break; string part = line[..Math.Min(line.Length, seen - at)]; Tape(dx, y, Ui.Cond.GetStringSize(part, fontSize: 21).X + 24, 29, at + 2); DrawString(Ui.Cond, new(dx + 12, y + 21.5f), part, fontSize: 21, modulate: new("e9e9e4")); if (part.Length < line.Length) DrawRect(new(dx + 14 + Ui.Cond.GetStringSize(part, fontSize: 21).X, y + 6, 9, 18), Ui.RebelRed); at += line.Length + 1; y += 31; }
                Plate(0, 0, tag, false); break;
            }
        }
    }
    /// <summary>A strip with torn ends.</summary>
    void Tape(float x, float y, float w, float h, int n) { if (w < 8) return; float D(int i) => (Hc.Dice(seed + n, i) - .5f) * 7; DrawColoredPolygon([new(x + D(1), y), new(x + w + D(2), y + D(3) * .3f), new(x + w + 3 + D(4), y + h * .5f), new(x + w + D(5), y + h), new(x + D(6), y + h + D(7) * .3f), new(x - 3 + D(8), y + h * .45f)], new(.025f, .025f, .03f, .93f)); }
    /// <summary>The same, but no line has only a word or two.</summary>
    static List<string> Even(Font f, string text, float wide, int size) { var all = Lines(f, text, wide, size); for (float less = wide * .96f; all.Count > 1 && less > wide * .7f; less -= wide * .04f) if (Lines(f, text, less, size) is var next && next.Count == all.Count) all = next; else break; return all; }
    static List<string> Lines(Font f, string text, float wide, int size) { var all = new List<string>(); string line = ""; foreach (var word in text.Split(' ')) { string next = line == "" ? word : line + " " + word; if (line != "" && f.GetStringSize(next, fontSize: size).X > wide) { all.Add(line); line = word; } else line = next; } all.Add(line); return all; }
    void Letters(Font f, string text, Vector2 at, int size, Color c, float part, float centre = 0)
    {
        if (part <= 0) return; if (centre > 0) at.X += (centre - f.GetStringSize(text, fontSize: size).X) / 2;
        // The last few letters are still coming up, the ones before them stand.
        float n = part * (text.Length + 6); int solid = Math.Clamp((int)n - 6, 0, text.Length); DrawString(f, at, text[..solid], fontSize: size, modulate: c); for (int i = solid; i < Math.Min(text.Length, n); i++) DrawString(f, at + new Vector2(f.GetStringSize(text[..i], fontSize: size).X, 0), text[i..(i + 1)], fontSize: size, modulate: c with { A = Math.Clamp((n - i) / 6, 0, 1) });
    }
    /// <summary>The narrowest width at which the text takes no more lines than now, so that no word is left alone in the last one.</summary>
    float Even(string text, float wide, int size)
    {
        if (evened == (text, wide, size)) return even; evened = (text, wide, size); float High(float w) => Ui.Body.GetMultilineStringSize(text, HorizontalAlignment.Left, w, size).Y; float now = High(wide); even = wide; if (now < Ui.Body.GetHeight(size) * 1.5f) return even; while (even > wide * .45f && High(even - 10) <= now + 1) even -= 10; return even;
    }
    (string, float, int) evened; float even;
    void Lead(string text, Vector2 at, float wide, int size, Color c, float part, HorizontalAlignment how = HorizontalAlignment.Left, float foot = 9)
    {
        if (part <= 0) return; while (size > 13 && Ui.Body.GetMultilineStringSize(text, how, wide, size).Y > Size.Y - at.Y - foot) size--; float even = Even(text, wide, size); if (how == HorizontalAlignment.Center) at.X += (wide - even) / 2; DrawMultilineString(Ui.Body, at + new Vector2(0, size), text, how, even, size, -1, c with { A = part });
    }
    /// <summary>The plate with the name. Black or white words, whatever can be read on that hue.</summary>
    void Plate(float x, float anchor, float part, bool cut)
    {
        if (who.Name == "" || part <= 0) return; string role = who.Role; float a = Ui.Semi.GetStringSize(who.Name, fontSize: 15).X, b = Ui.Body.GetStringSize(role, fontSize: 15).X, w = (a + b + 40) * part; x -= anchor * w / 2; var back = hue; var ink = back.Luminance > .42f ? Ui.Onyx : Colors.White; if (back.Luminance is > .26f and <= .42f) { back = back.Darkened(.28f); ink = Colors.White; }
        if (cut) DrawColoredPolygon([new(x + 6, 0), new(x + w + 6, 0), new(x + w, Tag), new(x, Tag)], back); else DrawRect(new(x, 0, w, Tag), back); if (part < .85f) return; DrawString(Ui.Semi, new(x + 13, 20.5f), who.Name, fontSize: 15, modulate: ink); DrawString(Ui.Body, new(x + 25 + a, 20.5f), role, fontSize: 15, modulate: ink with { A = .86f });
    }
}
