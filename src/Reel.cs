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
    /// <summary>What a reel writes into the picture itself.</summary>
    public virtual void Draw(FilmFrame f, float t) { }
}

/// <summary>Another reel, told faster, and without its beginning when what came before it has already shown that.</summary>
public sealed class Brisk(Reel whole, float pace, float from = 0) : Reel
{
    public override float Length => (whole.Length - from) / pace; float Then(float t) => from + t * pace;
    public override bool Ready() => whole.Ready(); public override void Begin(Node host) => whole.Begin(host); public override void Show(float t) => whole.Show(Then(t)); public override void End() => whole.End();
    public override Color Veil => whole.Veil; public override (string, string) Words(float t) => whole.Words(Then(t)); public override void Draw(FilmFrame f, float t) => whole.Draw(f, Then(t));
}

/// <summary>A piece of War: a battle between fleets, an Iron Rain, or the gathering of the fleet before it.</summary>
public sealed class WarReel(War.Cast cast, string head = "", string text = "") : Reel
{
    War? war; public override float Length => War.Length(cast); public override bool Ready() => War.Prepare(cast);
    public override void Begin(Node host) { host.AddChild(war = new War()); war.Begin(cast); }
    public override void Show(float t) => war!.Show(t);
    public override void End() { war?.End(); war?.QueueFree(); war = null; }
    public override Color Veil => war?.Veil ?? default; public override (string, string) Words(float t) => (head, text);
}

/// <summary>The black bars above and below a film, with its words in the lower one, and whatever a reel writes into the picture.</summary>
public partial class FilmFrame : Control
{
    float open, age; (string Head, string Text) said; public Reel? Reel; public float At; bool more; static readonly Color Bar = new(0, 0, 0);
    public FilmFrame() { MouseFilter = MouseFilterEnum.Ignore; Visible = false; ZIndex = 1; }
    /// <summary>The height of one bar.</summary>
    public float Edge => MathF.Round(Math.Max(76, Size.Y * .088f));
    /// <param name="more">Whether another reel follows, so that a click does not end the film.</param>
    public void Show(Reel reel, float t, bool more, float dt) { if (Reel == null) open = age = 0; (Reel, At, this.more) = (reel, t, more); Visible = true; open = Math.Min(1, open + dt * 3); var words = reel.Words(t); if (words != said) { said = words; age = 0; } age += dt; QueueRedraw(); }
    public void Leave() { Reel = null; Visible = false; said = default; }
    public override void _Draw()
    {
        if (Reel == null) return; float h = Edge * MapGeo.Smooth(0, 1, open); DrawRect(new(0, 0, Size.X, h), Bar); DrawRect(new(0, Size.Y - h, Size.X, h + 1), Bar); Reel.Draw(this, At); float a = MapGeo.Smooth(.05f, .45f, age), y = Size.Y - Edge / 2;
        const string skip = "Click to go on"; float right = Ui.Cond.GetStringSize(skip, fontSize: 16).X; DrawString(Ui.Cond, new(Size.X - 28 - right, y + 6), skip, fontSize: 16, modulate: Ui.Dim.Alpha(.75f * open));
        if (said.Head is null or "") return; float most = Size.X - 2 * right - 120, head = Ui.Title.GetStringSize(said.Head, fontSize: 24).X; int size = 17; while (size > 14 && Ui.Medium.GetStringSize(said.Text, fontSize: size).X > most) size--; float text = Math.Min(most, Ui.Medium.GetStringSize(said.Text, fontSize: size).X);
        DrawString(Ui.Title, new((Size.X - head) / 2, y - 5), said.Head, fontSize: 24, modulate: Ui.Accent.Lightened(.1f).Alpha(a)); DrawString(Ui.Medium, new((Size.X - text) / 2, y + 21), said.Text, fontSize: size, width: most, modulate: Ui.Text.Alpha(a * .92f));
    }
    /// <summary>One line of writing with a dark edge, so that it can be read on any picture. Anchor is 0 for left, .5 for the middle and 1 for right.</summary>
    public void Write(Font font, int size, string text, Vector2 at, Color tint, float anchor = .5f) { at.X -= font.GetStringSize(text, fontSize: size).X * anchor; DrawStringOutline(font, at, text, fontSize: size, size: Math.Max(4, size / 4), modulate: Colors.Black.Alpha(.75f * tint.A)); DrawString(font, at, text, fontSize: size, modulate: tint); }
}
