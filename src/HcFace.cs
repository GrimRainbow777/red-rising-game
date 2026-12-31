using Godot;
using RedRising.Rules;
using Signal = RedRising.Rules.Signal;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What a side of the holoCan has to know about the match: who watches, which turn is the new one, and who owns the screens.</summary>
public sealed record HcFacts(PlayerView V, Signal Signal, int Last)
{
    public static HcFacts Of(PlayerView v) => new(v, Broadcast.SignalOf(v), Broadcast.Last(v));
    /// <summary>The same for the programs of an earlier turn. Screens that were black then are black in the memory too.</summary>
    public HcFacts At(int turn) => this with { Signal = Broadcast.SignalAt(V, turn) };
}

/// <summary>
/// One side of the holoCan: a small screen of its own, always 1120 x 630 units large whatever its size in pixels. It cuts from story to story, and shows the sign of its channel when the box has turned to it.
/// The Society is symmetrical and calm, with a slab of marble in front of the speaker. The Legions look through a helmet camera. The Circuit has gold and a score board. The holoNet is held together with tape.
/// </summary>
public sealed partial class HcFace : SubViewport
{
    public const int Wide = 1120, High = 630, Foot = 38;
    public readonly Channel Channel; public Story? Now { get; private set; } public HcFacts Facts { get; private set; } = null!;
    readonly Control root = new() { MouseFilter = Control.MouseFilterEnum.Ignore }; readonly HcFilm film = new(); readonly HcDress dress; readonly HcCast cast; readonly HcThird third = new(); readonly HcCorner corner; readonly HcTicker ticker = new(); readonly HcIdent ident; readonly HcPyramid dark = new(); readonly HcHelm helm = new();
    /// <summary>What the glass in front of it has to spoil: static, tears, a weak signal, and the red of the Rising.</summary>
    public float Grain { get; private set; } public float Tear { get; private set; } public float Weak { get; private set; } public float Red { get; private set; } public float Clock { get; private set; }

    public HcFace() : this(Channel.Society) { }
    public HcFace(Channel c)
    {
        Channel = c; Disable3D = true; HandleInputLocally = false; GuiDisableInput = true; Size = new(Wide, High); Size2DOverride = new(Wide, High); Size2DOverrideStretch = true; RenderTargetUpdateMode = UpdateMode.Disabled; RenderTargetClearMode = ClearMode.Always;
        this.Add(root); root.Position = default; root.Size = new(Wide, High); root.ClipContents = true; Put(film, 0, 0, Wide, High); dress = new(c) { On = film.On }; Put(dress, 0, 0, Wide, High); cast = new(c) { Film = film }; Put(cast, 0, 0, Wide, High); root.Add(third); corner = new(c); Put(corner, 0, 0, Wide, High);
        Put(ticker, 0, High - Foot, Wide, Foot); ident = new(c); Put(ident, 0, 0, Wide, High); Put(dark, 0, 0, Wide, High); Put(helm, 0, 0, Wide, High); dark.Visible = ident.Visible = helm.Visible = false;
    }
    void Put(Control c, float x, float y, float w, float h) { root.Add(c); c.Position = new(x, y); c.Size = new(w, h); }

    // ------------------------------------------------------------ what is on

    Story? next; float cut = 9, opens = 9, shown = 9;
    /// <summary>Cuts to a story through a moment of static, or, when the box is just turning to this side, through the sign of the channel.</summary>
    public void Say(Story s, HcFacts facts, bool arrives, bool atOnce = false)
    {
        Facts = facts; next = s; if (Stolen) steal = Math.Max(steal, 3.95f); if (facts.Signal == Signal.Black || atOnce) { Apply(); cut = opens = 9; shown = atOnce ? 9 : 0; return; }
        if (arrives) { Apply(); (opens, shown) = (0, -.62f); ident.Visible = true; ident.At = 0; } else if (Now != s) { cut = 0; shown = -.30f; }
    }
    void Apply()
    {
        if (next is not { } s) return; next = null; bool same = Now == s; Now = s; int seed = s.Turn * 31 + s.Key.Sum(c => c) + Math.Max(0, s.Region) * 7; bool black = Facts.Signal == Signal.Black; dark.Visible = black; dark.Text = s.Lead; if (black) return;
        film.Soft = Facts.Signal == Signal.Bought ? 1 : 0; film.Show(Footage.Of(s), s.Footage, Channel, seed); var who = Hc.Voice(s.Speaker, Channel); cast.Show(who, Facts); var (box, name) = HcCast.Third(Channel, cast.Kind); float spare = HcThird.Spare(Channel, s.Lead, box.Size.X); third.Position = box.Position + new Vector2(0, spare); third.Size = box.Size - new Vector2(0, spare); cast.Drop = spare; third.NameAt = name; third.Say(Channel, who, s.Headline, s.Lead); third.Grown = 0;
        dress.Show(s, Facts, seed); corner.Show(s, Facts); ticker.Say($"Turn {s.Turn}", Ui.Accent, Broadcast.Ticker(Facts.V, s.Turn)); if (!same) shown = Math.Min(shown, 0);
    }
    /// <summary>The Rising breaks in. It stays for a few seconds, and then the pyramid gets its screens back.</summary>
    public void Steal() { if (steal >= Stay) steal = 0; }
    float steal = 99; const float Stay = 4.6f; public bool Stolen => steal < Stay;

    /// <summary>For the sound: the sign of the channel begins, the headline comes in, and the Rising breaks in (true) or is cut off (false).</summary>
    public Action? Signs, Plates; public Action<bool>? Breaks;
    /// <summary>Moves everything on. The box calls it for the sides that can be seen.</summary>
    public void Step(float delta)
    {
        if (opens == 0) Signs?.Invoke(); if (shown < 0 && shown + delta >= 0) Plates?.Invoke(); if (Stolen && Facts?.Signal != Signal.Black && (steal == 0 || steal < 4 && steal + delta >= 4)) Breaks?.Invoke(steal == 0); Clock += delta; cut += delta; shown += delta; steal += delta; if (cut is >= .13f && next != null) Apply();
        if (opens < 9) { opens += delta; ident.At = opens; if (opens > HcIdent.Seconds) { ident.Visible = false; opens = 9; } }
        film.Step(delta); cast.Step(delta, shown); dress.Step(delta); corner.Step(delta, opens < HcIdent.Seconds); if (third.Grown < 1 || shown < 1) third.Grown = Math.Clamp(shown / .85f, 0, 1);
        float burst = cut < .13f ? cut / .13f : Math.Max(0, 1 - (cut - .13f) / .30f), pirate = Channel == Channel.Net ? 1 : 0; float gust = pirate * MathF.Pow(Math.Max(0, MathF.Sin(Clock * .9f + 1) * MathF.Sin(Clock * .37f)), 5);
        Grain = Math.Clamp(burst * (Channel == Channel.Net ? 1.15f : .95f), 0, 1) * .92f + pirate * .035f; Tear = burst * (Channel == Channel.Net ? .55f : .22f) + gust * .5f; Weak = pirate * (.34f + gust * .6f); Red = 0; helm.Visible = false;
        if (Stolen && Facts?.Signal != Signal.Black)
        {
            // It comes in jerks: a tear, the helmet for a blink, the picture again, and then the helmet stays until somebody finds the right switch.
            float t = steal, on = t is > .22f and < .34f or > .62f and < 3.9f or > 4.08f and < 4.2f ? 1 : 0; helm.Visible = on > 0; helm.Clock = t; Red = on > 0 ? .85f : t is > .1f and < 4.4f ? .35f : 0; float edge = Math.Max(Math.Max(0, 1 - Math.Abs(t - .45f) / .5f), Math.Max(0, 1 - Math.Abs(t - 4.0f) / .5f)); Tear = Math.Max(Tear, .12f + .85f * edge); Grain = Math.Max(Grain, .10f + .45f * edge); Weak = Math.Max(.62f, edge);
        }
    }
    /// <summary>The words that belong to a stolen signal. They are ours, and nobody on the HC may say them twice.</summary>
    public static readonly string[] Shouts = ["Look up. The surface is green.", "You dig. They fly.", "Count the lamps that went dark.", "Nobody here voted for a pyramid.", "They need your hands. You do not need theirs.", "Sing it tonight, all of you."];

    /// <summary>Where the player looks from, -1 to 1. Whoever speaks stands closer than the picture behind them.</summary>
    public Vector2 Look { set { film.Lean = value; cast.Position = -value * new Vector2(5, 2.4f); } }

    // Its size in pixels follows the window, so that words stay sharp.
    /// <summary>On Low it is not painted finer than the films are.</summary>
    public void Fit(Vector2I pixels) { if (Settings.LowGraphics && pixels.X > 1280) pixels = new(1280, 1280 * pixels.Y / pixels.X); if (Size != pixels) Size = pixels; }
}

/// <summary>Whoever speaks, in front of the picture: one figure at the left, the Sovereign in the middle, or the four guests of the Evening Table in their frames.</summary>
public partial class HcCast : Control
{
    public enum Kinds { Nobody, One, Throne, Table }
    public Kinds Kind { get; private set; } /// <summary>The plate in front is so much lower than usual, because it has little to say. Whoever stands behind it follows.</summary>
    public float Drop; readonly Channel channel; readonly List<(Frame Frame, float Y)> frames = []; readonly List<(TextureRect Rect, string Key, Vector2 At, ShaderMaterial Look)> people = []; float clock; Speaker who = null!; /// <summary>The picture in whose light they stand.</summary>
    public HcFilm? Film; Texture2D? light;
    public HcCast() : this(Channel.Society) { }
    public HcCast(Channel c) { channel = c; MouseFilter = MouseFilterEnum.Ignore; }

    /// <summary>Where the lower third lies on a channel, and where the plate with the name begins on it.</summary>
    public static (Rect2 Box, float Name) Third(Channel c, Kinds k) => (c, k) switch
    {
        (Channel.Society, Kinds.One) => (new(36, 414, 1048, 162), 322), (Channel.Society, Kinds.Throne) => (new(36, 414, 1048, 162), 640), (Channel.Society, Kinds.Table) => (new(36, 414, 1048, 162), HcThird.Middle), (Channel.Society, _) => (new(36, 414, 1048, 162), 0),
        (Channel.Legions, Kinds.One) => (new(330, 434, 790, 146), 0), (Channel.Legions, _) => (new(40, 434, 1080, 146), 0), (Channel.Circuit, Kinds.One) => (new(336, 428, 748, 150), 0), (Channel.Circuit, _) => (new(90, 428, 940, 150), 0),
        (_, Kinds.One) => (new(322, 408, 770, 170), 0), _ => (new(60, 408, 1000, 170), 0),
    };
    public void Show(Speaker s, HcFacts facts)
    {
        if (who?.Key == s.Key) return; who = s; this.Clear(); people.Clear(); frames.Clear(); clock = s.Key.Length; Kind = s.Key == "table" ? Kinds.Table : s.Key == "throne" ? Kinds.Throne : HcPresenter.Exists(s.Key) ? Kinds.One : Kinds.Nobody; var hue = new Color(s.Color);
        void Figure(string key, Rect2 at, Color rim, float dark, float foot, Control into)
        {
            at.Position += new Vector2(0, HcPresenter.Level(key, at.Size.Y)); var look = MapArt.Material("hc_cutout"); look.SetShaderParameter("rim", rim); look.SetShaderParameter("dark", dark); look.SetShaderParameter("foot", foot); if (into == this) look.SetShaderParameter("lit", channel == Channel.Society ? .55f : .8f); light = null;
            var r = into.Add(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, Material = look, TextureFilter = TextureFilterEnum.LinearWithMipmaps, Position = at.Position, Size = at.Size, PivotOffset = new(at.Size.X / 2, at.Size.Y) }.Quiet()); people.Add((r, key, at.Position, look));
        }
        Rect2 Standing(float x, float foot, float w) => new(x, foot - w / HcPresenter.Aspect, w, w / HcPresenter.Aspect);
        switch (Kind)
        {
            case Kinds.One: { var at = channel switch { Channel.Society => Standing(16, 448, 384), Channel.Legions => Standing(-22, 603, 404), Channel.Circuit => Standing(-14, 603, 396), _ => Standing(-34, 603, 424) }; Figure(s.Key, at, hue.Lerp(Colors.White, .45f) with { A = .30f }, 0, channel == Channel.Society ? .12f : .5f, this); break; }
            case Kinds.Throne: Figure(s.Key, Standing(360, 450, 400), hue.Lerp(Colors.White, .25f), .82f, .5f, this); break;
            case Kinds.Table:
                float left = channel switch { Channel.Legions => 64, Channel.Net => 66, Channel.Circuit => 90, _ => 212 }, foot = Third(channel, Kind).Box.Position.Y - 12;
                for (int i = 0; i < 4; i++)
                {
                    // Four small pictures in the picture, as every such evening looks.
                    var frame = this.Add(new Frame { ClipContents = true, Position = new(left + i * 176, foot - 170), Size = new(168, 170), Hue = new[] { Ui.Of(Rules.Color.Gold), Ui.Of(Rules.Color.Copper), new Color("e8e6e0"), new Color("4fae78") }[i] }.Quiet()); frames.Add((frame, frame.Position.Y)); Figure(HcPresenter.Table[i], new(-24, 1, 216, 216 / HcPresenter.Aspect), frame.Hue.Lerp(Colors.White, .5f) with { A = .26f }, 0, .3f, frame);
                }
                break;
        }
    }
    sealed partial class Frame : Control
    {
        public Color Hue; public override void _Draw() { DrawRect(new(default, Size), Hue.Darkened(.80f)); for (int i = 0; i < 5; i++) DrawRect(new(i * 40 - 10, 0, 18, Size.Y), new(Hue, .05f)); }
        public override void _Ready() => this.Add(new Over { Hue = Hue }).Fill().Quiet(); public override void _Process(double delta) => GetChild<Control>(0).MoveToFront();
        sealed partial class Over : Control { public Color Hue; public override void _Draw() { DrawRect(new(.5f, .5f, Size.X - 1, Size.Y - 1), new(1, 1, 1, .75f), false, 1); DrawRect(new(0, Size.Y - 5, Size.X, 5), Hue); } }
    }
    public void Step(float delta, float shown)
    {
        clock += delta; int i = 0; if (Film?.Now is { } now && now != light) { light = now; foreach (var p in people) p.Look.SetShaderParameter("behind", now); } foreach (var (f, y) in frames) f.Position = new(f.Position.X, y + Drop); float drop = channel == Channel.Society && Kind != Kinds.Table ? Drop : 0;
        foreach (var (r, key, at, look) in people)
        {
            r.Texture ??= HcPresenter.Presenter(key, 700); float t = clock + i * 2.3f, says = Kind == Kinds.Table ? ((int)(clock / 2.6f) % 4 == i ? 1 : .15f) : .8f; float come = Hc.Part(shown, .10f + i * .08f, .55f + i * .08f); i++;
            // They breathe, shift their weight, and the head goes with the words. No more than somebody who stands still for a camera.
            r.Scale = new(1 + .0016f * MathF.Sin(t * 1.5f + 1), 1 + .0048f * MathF.Sin(t * 1.5f)); r.RotationDegrees = .30f * MathF.Sin(t * .61f) + .16f * says * MathF.Sin(t * 3.1f) * MathF.Max(0, MathF.Sin(t * .9f)); r.Position = at + new Vector2(1.8f * MathF.Sin(t * .43f) - (1 - come) * 26, drop); r.Modulate = new(1, 1, 1, r.Texture == null ? 0 : come);
        }
    }
}

/// <summary>What lies in the corners: "Live" or the turn, the place, the sign of the channel, and the crest of whoever paid for the program.</summary>
public partial class HcCorner : Control
{
    readonly Channel channel; Story? s; HcFacts facts = null!; float clock; bool hidden;
    public HcCorner() : this(Channel.Society) { }
    public HcCorner(Channel c) { channel = c; MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
    public void Show(Story s, HcFacts facts) { (this.s, this.facts) = (s, facts); QueueRedraw(); }
    public static Vector2 SignAt(Channel c) => c switch { Channel.Society => new(560, 48), Channel.Circuit => new(1042, 56), Channel.Legions => new(1040, 58), _ => new(1026, 58) };
    /// <summary>While the sign is still on its way to the corner, the corner is empty.</summary>
    public void Step(float delta, bool ident) { clock += delta; if (hidden != ident) { hidden = ident; QueueRedraw(); } if (channel == Channel.Net) QueueRedraw(); }
    public override void _Draw()
    {
        if (s == null) return; bool filler = !Broadcast.Of(facts.V, s.Turn).Contains(s), live = s.Turn >= facts.Last; var at = SignAt(channel); string tag = filler ? "" : live ? "Live" : $"Turn {s.Turn}", place = Hc.Place(s); float x = channel == Channel.Society ? 40 : 28, y = channel == Channel.Society ? 34 : 28, w = tag == "" ? 0 : Ui.Semi.GetStringSize(tag, fontSize: 15).X + 20;
        if (tag != "") { DrawRect(new(x, y, w, 26), live ? Hc.Live : Ui.Silver); DrawString(Ui.Semi, new(x + 10, y + 18.5f), tag, fontSize: 15, modulate: live ? Colors.White : Ui.Onyx); x += w; }
        // The place is typed over a dark strip, so that it can be read on any sky.
        float pw = Ui.Medium.GetStringSize(place, fontSize: 16).X + 22; DrawRect(new(x, y, pw, 26), new(0, 0, 0, .52f)); DrawString(Ui.Medium, new(x + 11, y + 18.7f), place, fontSize: 16, modulate: Ui.Text);
        if (!hidden) Sign(at);
        if (facts.Signal == Signal.Bought && channel != Channel.Net)
        {
            // Whoever pays wants it to be seen. Pirates take no money.
            var id = facts.V.Me.Id; string gift = $"A gift of House {Lore.Of(id).Name}"; float gw = Ui.Semi.GetStringSize(gift, fontSize: 14).X, right = Size.X - 28, top = channel == Channel.Society ? 34 : 104; DrawRect(new(right - gw - 58, top, gw + 58, 30), Ui.Silver); DrawRect(new(right - gw - 58, top + 28, gw + 58, 2), Ui.Of(id)); DrawString(Ui.Semi, new(right - gw - 48, top + 20), gift, fontSize: 14, modulate: Ui.Onyx); DrawTextureRect(Ui.Crest(id), new(right - 42, top - 10, 50, 50), false);
        }
    }
    void Sign(Vector2 at)
    {
        if (channel == Channel.Society)
        {
            // The wings of the pyramid are the upper frame of the whole picture.
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 3; i++) DrawLine(new(at.X + side * (31 - i * 1.2f), at.Y - 11 + i * 9), new(at.X + side * (214 - i * 40), at.Y - 11 + i * 9), new(1, 1, 1, .92f), 2.4f, true);
            DrawCircle(at, 27, new(0, 0, 0, .5f), true, -1, true); DrawArc(at, 27, 0, MathF.Tau, 96, Ui.Text, 2.4f, true); DrawPolyline([at + new Vector2(0, -22), at + new Vector2(20, 12), at + new Vector2(-20, 12), at + new Vector2(0, -22), at + new Vector2(.8f, -20.8f)], Ui.Text, 2.4f, true);
        }
        else HcSign.Paint(this, channel, at, 27, Ui.Text, 1, channel == Channel.Net ? clock : 0, true);
    }
}
