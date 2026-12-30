using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The arch in which somebody of the House stands. A halo of ticks runs around it and shows how loyal they are: it grows from both feet of the arch,
/// closes at the top when somebody would die for the House, and leaves a gap for whoever could walk out.
/// </summary>
public partial class Arch : Control
{
    public const int Room = 17;
    readonly float wide; readonly double share, mark; readonly Color tone;
    public Arch() { }
    /// <param name="share">Loyalty from 0 to 1, or less than 0 for an arch without a halo.</param>
    /// <param name="mark">Where the danger begins.</param>
    public Arch(Control picture, int wide, double share = -1, Color? tone = null, double mark = -1)
    {
        this.wide = wide; this.share = share; this.mark = mark; this.tone = tone ?? Ui.Silver; this.Add(picture).Position = new(Room, Room); picture.Size = picture.CustomMinimumSize; picture.Quiet();
        CustomMinimumSize = new(wide + 2 * Room, wide * 1.2f + Room); SizeFlagsVertical = SizeFlags.ShrinkBegin; MouseFilter = MouseFilterEnum.Pass;
    }
    public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text);
    /// <summary>Puts the name on a silver plate over the lower edge of the picture.</summary>
    public Arch Named(string name, int size = 17)
    {
        var p = this.Add(WindowParts.Nameplate(name, wide - 20, size)); float high = p.CustomMinimumSize.Y; p.Size = p.CustomMinimumSize; p.Position = new(Room + 10, Room + wide * 1.2f - high / 2); CustomMinimumSize += new Vector2(0, high / 2); return this;
    }
    public override void _Draw()
    {
        if (wide <= 0) return; float r = wide / 2 + 6, side = wide * .7f, round = MathF.PI * r, whole = 2 * side + round; var c = new Vector2(Room + wide / 2, Room + wide / 2); int n = (int)(whole / 5.2f) / 2 * 2;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n, s = t * whole, up = Math.Min(t, 1 - t) * 2; Vector2 at, way;
            if (s < side) (at, way) = (new(c.X - r, c.Y + side - s), Vector2.Left); else if (s > side + round) (at, way) = (new(c.X + r, c.Y + s - side - round), Vector2.Right); else { float a = MathF.PI + (s - side) / r; way = new(MathF.Cos(a), MathF.Sin(a)); at = c + way * r; }
            bool lit = share >= 0 && up <= share + .001f, danger = mark >= 0 && Math.Abs(up - mark) < 1f / n;
            DrawLine(at, at + way * (danger ? 10 : lit ? 7 : share < 0 ? 4 : 5), danger ? Ui.Text : lit ? tone : new(1, 1, 1, .2f), lit || danger ? 2 : 1.3f, true);
        }
        DrawLine(new(c.X - r - 8, c.Y + side + 1), new(c.X - r + 1, c.Y + side + 1), Ui.Line, 1); DrawLine(new(c.X + r - 1, c.Y + side + 1), new(c.X + r + 8, c.Y + side + 1), Ui.Line, 1);
    }
}

/// <summary>A round instrument with ten parts for a skill: the number in the middle, its icon in the gap below, and its name under it.</summary>
public partial class Dial : RichBox
{
    readonly string icon = "", name = "", note = ""; readonly int value; readonly Color ink; readonly bool key; readonly float r;
    public Dial() { }
    public Dial(string icon, string name, int value, bool key, string tip, float r = 27, string note = "", Color? ink = null)
    {
        (this.icon, this.name, this.value, this.key, this.r, this.note) = (icon, name, value, key, r, note); this.ink = ink ?? (key ? Ui.Accent : new Color("a3a5aa")); TooltipText = tip; MouseFilter = MouseFilterEnum.Pass; TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        CustomMinimumSize = new(Math.Max(2 * r + 6, 62), 2 * r + (name == "" ? 6 : 22) + (note == "" ? 0 : 16)); SizeFlagsVertical = SizeFlags.ShrinkBegin;
    }
    public override void _Draw()
    {
        if (r <= 0) return; var c = new Vector2(Size.X / 2, r + 2); const float from = 135, span = 270, part = span / 10;
        for (int i = 0; i < 10; i++) { float a = Mathf.DegToRad(from + i * part + 2.6f), b = Mathf.DegToRad(from + (i + 1) * part - 2.6f); bool lit = i < value; DrawArc(c, r - 2, a, b, 6, lit ? ink : new(1, 1, 1, .17f), lit ? 4.2f : 2.2f, true); }
        void Say(string s, Font f, int size, float y, Color tint) => DrawString(f, new(c.X - f.GetStringSize(s, fontSize: size).X / 2, y), s, fontSize: size, modulate: tint);
        int n = (int)(r * .92f); Say($"{value}", Ui.CondBold, n, c.Y + n * .35f, key ? Ui.Text : Ui.Dim); float w = r * .62f; DrawTextureRect(Ui.Icon(icon), new Rect2(c + new Vector2(-w / 2, r * .56f), new(w, w)), false, key ? ink : Ui.Mute);
        if (name != "") Say(name, key ? Ui.CondSemi : Ui.Cond, 15, c.Y + r + 15, key ? Ui.Text : Ui.Dim); if (note != "") Say(note, Ui.Cond, 14, c.Y + r + 31, Ui.Dim);
    }
}

/// <summary>The seal of the Society, a pyramid in a ring with stepped wings, as it is pressed onto a law that is in force.</summary>
public partial class Seal : Control
{
    public Color Ink = Ui.Accent; public bool Only;
    public Seal() { }
    /// <param name="only">Just the outline, for a law that is read out at the end of the turn.</param>
    public Seal(Color ink, float size, bool only = false) { Ink = ink; Only = only; CustomMinimumSize = new(size * 1.9f, size); MouseFilter = MouseFilterEnum.Ignore; SizeFlagsVertical = SizeFlags.ShrinkCenter; }
    public override void _Draw() => Press(this, Size / 2, Size.Y / 2 - 1, Ink, Only);
    public static void Press(CanvasItem on, Vector2 c, float r, Color ink, bool only)
    {
        float up = r * .74f, w = r * .66f, low = r * .42f, line = Math.Max(1.2f, r * .06f); var soft = only ? new Color(ink, ink.A * .55f) : ink;
        for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 3; i++) { float y = c.Y + (i - 1) * r * .30f - r * .12f, near = c.X + side * r * (1.14f + (i == 1 ? 0 : .05f)); on.DrawLine(new(near, y), new(near + side * r * (.72f - i * .2f), y), soft, line, true); }
        if (!only) on.DrawCircle(c, r, new(ink, ink.A * .16f), true, -1, true); on.DrawArc(c, r, 0, Mathf.Tau, 64, soft, line, true); Vector2 a = new(c.X, c.Y - up), b = new(c.X + w, c.Y + low), d = new(c.X - w, c.Y + low);
        if (!only) on.DrawColoredPolygon([a, b, d], ink); on.DrawPolyline([a, b, d, a, a + new Vector2(w * .02f, up * .03f)], soft, line, true);
        if (!only) { float k = .42f; var m = new Vector2(c.X, c.Y + low - (up + low) * .36f); on.DrawColoredPolygon([m + (a - m) * k, m + (b - m) * k, m + (d - m) * k], Ui.Onyx); }
    }
}

/// <summary>Two razors, stiff as blades, that cross at a point.</summary>
public partial class Razors : Control
{
    /// <summary>Where the two hilts lie and where the blades meet, as parts of the size.</summary>
    public Vector2 Hilt = new(.02f, .96f), Cross = new(.5f, .3f); public Color Left = Ui.Accent, Right = Ui.Silver; public float Long = 1.55f;
    public override void _Draw()
    {
        Vector2 S(Vector2 v) => new(v.X * Size.X, v.Y * Size.Y); var cross = S(Cross); Blade(this, S(new(1 - Hilt.X, Hilt.Y)), cross, Long, Right, 1); Blade(this, S(Hilt), cross, Long, Left, -1);
    }
    /// <summary>One razor from its hilt through a point. It bends a little, and the joints of the whip that it can become show on the flat of the blade.</summary>
    public static void Blade(CanvasItem on, Vector2 hilt, Vector2 through, float times, Color metal, float bend)
    {
        var tip = hilt + (through - hilt) * times; var dir = (tip - hilt).Normalized(); var across = new Vector2(-dir.Y, dir.X); float length = (tip - hilt).Length(), grip = 34; const int n = 30; var steel = new Color("e4e5e6"); var dark = new Color("83868d");
        Vector2 At(float t) => hilt + dir * (grip + (length - grip) * t) + across * bend * MathF.Sin(t * MathF.PI) * length * .022f; float Half(float t) => 3.4f * (t > .82f ? MathF.Sqrt(Math.Max(0, (1 - t) / .18f)) : 1);
        // A dark edge lifts the blade from whatever lies behind it. The blade is drawn in short pieces, because it bends and grows thin.
        for (int i = 0; i < n; i++) { float t = i / (float)n, u = (i + 1) / (float)n; on.DrawLine(At(t), At(u), new(0, 0, 0, .55f), 2 * Half((t + u) / 2) + 5, true); }
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n, u = (i + 1) / (float)n, h = Half((t + u) / 2); var side = across * h * .5f; on.DrawLine(At(t) - side, At(u) - side, steel, h + .4f, true); on.DrawLine(At(t) + side, At(u) + side, dark, h + .4f, true);
        }
        for (float s = 26; s < (length - grip) * .8f; s += 26) { float t = s / (length - grip); on.DrawLine(At(t) - across * 3.2f, At(t) + across * 3.2f, new(Ui.Onyx, .5f), 1, true); }
        // The hilt: black leather with three rings in the metal of the House.
        on.DrawLine(hilt - dir * 6, At(0), Ui.Onyx, 11, true); on.DrawLine(hilt - dir * 5, At(0), metal.Darkened(.45f), 7.5f, true); foreach (float s in new[] { -5f, 13f, grip - 1 }) on.DrawLine(hilt + dir * s - across * 6, hilt + dir * s + across * 6, metal, 3, true);
    }
}

/// <summary>
/// A note as fencing masters draw them: the circle in which two people stand, the square in it, and the way of each blade. The own blade comes from the left.
/// What an enemy is only expected to do has a broken line.
/// </summary>
public partial class Fence : Control
{
    readonly char mine, theirs; readonly bool sure; readonly Color ours, foe;
    public Fence() { }
    public Fence(char mine, bool sure, char theirs, Color ours, Color foe, float size = 116) { (this.mine, this.sure, this.theirs, this.ours, this.foe) = (mine, sure, theirs, ours, foe); CustomMinimumSize = new(size * 1.36f, size); MouseFilter = MouseFilterEnum.Ignore; SizeFlagsVertical = SizeFlags.ShrinkCenter; }
    public override void _Draw()
    {
        if (Size.Y < 8) return; var c = Size / 2; float r = Size.Y / 2 - 3; var thin = new Color(1, 1, 1, .2f); var faint = new Color(1, 1, 1, .11f); float q = r * .7071f;
        DrawArc(c, r, 0, Mathf.Tau, 72, thin, 1, true); DrawPolyline([c + new Vector2(-q, -q), c + new Vector2(q, -q), c + new Vector2(q, q), c + new Vector2(-q, q), c + new Vector2(-q, -q)], faint, 1, true);
        DrawLine(c + new Vector2(-q, -q), c + new Vector2(q, q), faint, 1, true); DrawLine(c + new Vector2(-q, q), c + new Vector2(q, -q), faint, 1, true); DrawLine(c + new Vector2(-r * 1.3f, 0), c + new Vector2(r * 1.3f, 0), faint, 1); DrawLine(c + new Vector2(0, -r), c + new Vector2(0, r), faint, 1);
        for (int i = 0; i < 36; i++) { var d = Vector2.Right.Rotated(i * Mathf.Tau / 36); DrawLine(c + d * r, c + d * (r - (i % 9 == 0 ? 6 : 3)), thin, 1, true); }
        Way(theirs, 1, foe, false); Way(mine, -1, ours, sure); foreach (int s in new[] { -1, 1 }) { var foot = c + new Vector2(s * r * 1.12f, 0); DrawCircle(foot, 4.5f, Ui.Onyx, true, -1, true); DrawCircle(foot, 3.2f, s < 0 ? ours : foe, true, -1, true); }
        void Way(char stance, int side, Color ink, bool whole)
        {
            // Every way begins at the hand and ends beyond the middle.
            Vector2 P(float t) => c + new Vector2(side * r * (1.02f - 1.42f * t), 0) + stance switch
            {
                Duels.High => new Vector2(0, -r * .92f * MathF.Sin(MathF.Min(1, t * 1.12f) * MathF.PI) * (1 - t * .25f)), Duels.Low => new Vector2(0, r * .92f * MathF.Sin(MathF.Min(1, t * 1.12f) * MathF.PI) * (1 - t * .25f)),
                _ => new Vector2(0, r * .30f * MathF.Sin(t * MathF.PI * 4) * MathF.Sin(MathF.Min(1, t * 1.15f) * MathF.PI)),
            };
            const int n = 44; for (int i = 0; i < n; i++) if (whole || i % 4 < 2) DrawLine(P(i / (float)n), P((i + 1) / (float)n), whole ? ink : new(ink, .8f), whole ? 2.6f : 1.7f, true);
            var end = P(1); var d = (end - P(.93f)).Normalized(); var a = new Vector2(-d.Y, d.X); DrawColoredPolygon([end + d * 7, end - d * 3 + a * 4.5f, end - d * 3 - a * 4.5f], whole ? ink : new(ink, .8f));
        }
    }
}

/// <summary>A number with a bar, and the line it has to reach. The line runs through the whole height, so that it joins with those above and below it.</summary>
public partial class Gauge : Control
{
    public double Value, Full, Need; public Color Ink; public bool Strong, Head; public string Text = "";
    const float Column = 36;
    public override void _Draw()
    {
        float x = Column + 8, w = Size.X - x - 2, y = Size.Y / 2, at = x + w * (float)(Need / Full); var line = new Color(1, 1, 1, .5f);
        if (Head) { DrawString(Ui.Cond, new(Math.Min(at - Ui.Cond.GetStringSize(Text, fontSize: 14).X / 2, Size.X - Ui.Cond.GetStringSize(Text, fontSize: 14).X), Size.Y - 11), Text, fontSize: 14, modulate: Ui.Dim); DrawColoredPolygon([new(at - 4, Size.Y - 7), new(at + 4, Size.Y - 7), new(at, Size.Y)], Ui.Text); return; }
        string n = $"{Value:0}"; DrawString(Ui.CondBold, new(Column - Ui.CondBold.GetStringSize(n, fontSize: 22).X, y + 8), n, fontSize: 22, modulate: Strong ? Ui.Text : new("cfd0d2"));
        DrawRect(new(x, y - 3, w, 6), new(1, 1, 1, .13f)); DrawRect(new(x, y - 3, w * (float)Math.Clamp(Value / Full, 0, 1), 6), Ink); for (float t = 0; t < Size.Y; t += 5) DrawLine(new(at, t), new(at, Math.Min(Size.Y, t + 2.5f)), line, 1);
    }
}

/// <summary>One House in the list of all Houses. The chosen one has a white frame and points at its page.</summary>
public partial class HouseTab : RichButton
{
    readonly bool on;
    public readonly HBoxContainer Row = null!;
    public HouseTab() { }
    public HouseTab(Action press, bool on, string tip, int height)
    {
        this.on = on; TooltipText = tip; Pressed += press; FocusMode = FocusModeEnum.None; CustomMinimumSize = new(0, height);
        foreach (var s in Kit.States) AddThemeStyleboxOverride(s, Kit.Shared($"house {s} {on}", () => Ui.Box(new Color(1, 1, 1, on ? .09f : s == "hover" ? .07f : s == "pressed" ? .11f : 0), 0, on ? Ui.Text : null)));
        Row = this.Add(Kit.Pad(10, 0, 10, 0).Quiet()).Fill().Add(Kit.Row(12).Quiet());
    }
    public override void _Draw() { if (!on) return; float y = Size.Y / 2; DrawColoredPolygon([new(Size.X - 1, y - 9), new(Size.X + 10, y), new(Size.X - 1, y + 9)], Ui.Text); }
}
