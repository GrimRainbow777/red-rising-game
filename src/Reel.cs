using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// One piece of a film that is shown while a turn is played back. A film is a row of them, and a click goes on to the next one.
/// Every picture depends on the time alone, so a reel can be entered anywhere and left at any moment.
/// </summary>
public abstract class Reel
{
    /// <summary>In seconds.</summary>
    public abstract float Length { get; }
    /// <summary>Asks for everything it needs, in the background, and says whether all of it is there. Called again and again until it is.</summary>
    public abstract bool Ready();
    public abstract void Begin(Node host);
    public abstract void Show(float t);
    public abstract void End();
    /// <summary>A color that lies over the whole picture for a moment.</summary>
    public virtual Color Veil => default;
    /// <summary>What stands below the picture: a few words of title, and a sentence.</summary>
    public virtual (string Head, string Text) Words(float t) => default;
    /// <summary>The province where it happens, for the bar above the picture, or -1 when that bar has something else to say.</summary>
    public virtual int Where => -1;
    /// <summary>What a reel writes into the picture itself.</summary>
    public virtual void Draw(FilmFrame f, float t) { }
}

/// <summary>Another reel, told faster, and without its beginning when what came before it has already shown that.</summary>
public sealed class Brisk(Reel whole, float pace, float from = 0) : Reel
{
    public override float Length => (whole.Length - from) / pace; float Then(float t) => from + t * pace;
    public override bool Ready() => whole.Ready(); public override void Begin(Node host) => whole.Begin(host); public override void Show(float t) => whole.Show(Then(t)); public override void End() => whole.End();
    public override Color Veil => whole.Veil; public override (string, string) Words(float t) => whole.Words(Then(t)); public override int Where => whole.Where; public override void Draw(FilmFrame f, float t) => whole.Draw(f, Then(t));
}

/// <summary>A piece of War: a battle between fleets, an Iron Rain, or the gathering of the fleet before it.</summary>
public sealed class WarReel(War.Cast cast, string head = "", string text = "") : Reel
{
    War? war; public override float Length => War.Length(cast); public override bool Ready() => War.Prepare(cast);
    public override void Begin(Node host) { host.AddChild(war = new War()); war.Begin(cast); }
    public override void Show(float t) => war!.Show(t);
    public override void End() { war?.End(); war?.QueueFree(); war = null; }
    public override Color Veil => war?.Veil ?? default; public override (string, string) Words(float t) => (head, text); public override int Where => cast.Region;
}

/// <summary>
/// The frame of a film: a thin black bar above and one below the picture. The lower one carries a small title and one line in the voice of the book,
/// the upper one says where it happens, or whatever a reel writes there. The hairline over the lower bar fills up while the film runs, one part for each reel.
/// </summary>
public partial class FilmFrame : Control
{
    float open, age; (string Head, string Text) said; public Reel? Reel; public float At; bool more; static readonly Color Bar = new(0, 0, 0); IReadOnlyList<Reel> all = [];
    public FilmFrame() { MouseFilter = MouseFilterEnum.Ignore; Visible = false; ZIndex = 1; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
    /// <summary>During a replay the film runs on the HC, which has a frame and words of its own. Then only the upper bar is left, and only if a reel writes in it.</summary>
    public bool Aired { get; init; }
    /// <summary>The height of one bar.</summary>
    public float Edge => MathF.Round(Math.Max(68, Size.Y * .076f));
    /// <param name="more">Whether another reel follows, so that a click does not end the film.</param>
    /// <param name="film">All reels of the film that this one belongs to.</param>
    public void Show(Reel reel, float t, bool more, float dt, IReadOnlyList<Reel>? film = null) { if (Reel == null) open = age = 0; (Reel, At, this.more, all) = (reel, t, more, film ?? [reel]); Visible = true; open = Math.Min(1, open + dt * 3); var words = reel.Words(t); if (words != said) { said = words; age = 0; } age += dt; QueueRedraw(); }
    public void Leave() { Reel = null; Visible = false; said = default; }
    public override void _Draw()
    {
        if (Reel == null || Aired && Reel.Where >= 0) return; float w = Size.X, k = MapGeo.Smooth(0, 1, open), h = Edge * k, low = Size.Y - h; DrawRect(new(0, 0, w, h), Bar); if (Aired) { DrawRect(new(0, h - 1, w, 1), Ui.Line.Alpha(.26f * k)); Reel.Draw(this, At); return; } DrawRect(new(0, low, w, h + 1), Bar); DrawRect(new(0, h - 1, w, 1), Ui.Line.Alpha(.26f * k)); Reel.Draw(this, At);
        // How far the film is. What has passed is bright, and a small gap parts one reel from the next.
        float whole = all.Sum(r => r.Length), x = 0; bool past = all.Contains(Reel); foreach (var r in all) { float wide = r.Length / whole * w, done = r == Reel ? Math.Clamp(At / r.Length, 0, 1) : past ? 1 : 0; if (r == Reel) past = false; DrawRect(new(x, low, wide - 3, 1), Ui.Line.Alpha(.26f * k)); if (done > 0) DrawRect(new(x, low - 1, (wide - 3) * done, 2), Ui.Silver.Alpha(.9f * k)); x += wide; }
        if (Reel.Where is >= 0 and var place) { var at = Rules.Lore.Regions[place]; DrawString(Ui.Head, new(28, h / 2 + 5), at.Name, fontSize: 14, modulate: Ui.Text.Alpha(k)); float past1 = 28 + Ui.Head.GetStringSize(at.Name, fontSize: 14).X + 13; DrawRect(new(past1, h / 2 - 7, 1, 14), Ui.Line.Alpha(.5f * k)); DrawString(Ui.Body, new(past1 + 13, h / 2 + 5), Rules.Lore.Of(at.World).Name, fontSize: 15, modulate: Ui.Dim.Alpha(k)); }
        const string skip = "Click to go on"; float right = Ui.Body.GetStringSize(skip, fontSize: 15).X; DrawString(Ui.Body, new(w - 28 - right, low + h / 2 + 5), skip, fontSize: 15, modulate: Ui.Dim.Alpha(k)); DrawTextureRect(Ui.Icon("click"), new(w - 28 - right - 26, low + h / 2 - 9, 18, 18), false, Ui.Dim.Alpha(k));
        if (said.Head is null or "") return; float a = MapGeo.Smooth(.05f, .45f, age), most = w - 2 * (right + 80), head = Ui.Head.GetStringSize(said.Head, fontSize: 15).X; int size = Aloft.Fit(Ui.Serif, said.Text, most, 18, 13); float text = Math.Min(most, Ui.Serif.GetStringSize(said.Text, fontSize: size).X), y = low + h / 2;
        // Two short bands of ticks close in on the title, like the wings on the sign of the Society.
        for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 9; i++) DrawRect(new(MathF.Round(w / 2 + side * (head / 2 + 16 + i * 4 + 14 * (1 - a))), y - 17, 1, 6), Colors.White.Alpha(.6f * a * (1 - i / 9f)));
        DrawString(Ui.Head, new(MathF.Round((w - head) / 2), y - 8), said.Head, fontSize: 15, modulate: Ui.Text.Alpha(a)); DrawString(Ui.Serif, new(MathF.Round((w - text) / 2), y + 18), said.Text, fontSize: size, width: most, modulate: new Color("e2e2de").Alpha(a));
    }
}
