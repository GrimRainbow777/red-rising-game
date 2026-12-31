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
    /// <summary>What it is made of, for FilmWarm.</summary>
    public virtual FilmWarm.Kind Made => FilmWarm.Kind.Hall;
    /// <summary>A color that lies over the whole picture for a moment.</summary>
    public virtual Color Veil => default;
    /// <summary>What stands below the picture: a few words of title, and a sentence.</summary>
    public virtual (string Head, string Text) Words(float t) => default;
    /// <summary>The province where it happens, for the bar above the picture, or -1 when that bar has something else to say.</summary>
    public virtual int Where => -1;
    /// <summary>Who acts here, and against whom. Their badges hang at the two ends of the bar above the picture.</summary>
    public virtual (Paint? By, Paint? On) Sides => default;
    /// <summary>What a reel writes into the picture itself.</summary>
    public virtual void Draw(FilmFrame f, float t) { }
    /// <summary>What is heard in it (FilmSound.cs), and which music lies below. A film of several reels with the same mood has one piece of music for all of them.</summary>
    public virtual IReadOnlyList<Cue> Cues => []; public virtual string Mood => "silence";
    /// <summary>Whether what it shows ends well for the player. Null if it is about others.</summary>
    public virtual bool? Glad { get; set; }
}

/// <summary>Another reel, told faster, and without its beginning when what came before it has already shown that.</summary>
public sealed class Brisk(Reel whole, float pace, float from = 0) : Reel
{
    public override float Length => (whole.Length - from) / pace; float Then(float t) => from + t * pace;
    public override bool Ready() => whole.Ready(); public override void Begin(Node host) => whole.Begin(host); public override void Show(float t) => whole.Show(Then(t)); public override void End() => whole.End(); public override FilmWarm.Kind Made => whole.Made;
    public override Color Veil => whole.Veil; public override (string, string) Words(float t) => whole.Words(Then(t)); public override int Where => whole.Where; public override (Paint?, Paint?) Sides => whole.Sides; public override void Draw(FilmFrame f, float t) => whole.Draw(f, Then(t));
    public override IReadOnlyList<Cue> Cues => whole.Cues.Where(c => c.At >= from || c.Until > from).Select(c => c with { At = Math.Max(0, (c.At - from) / pace), Until = c.Until > 0 ? (c.Until - from) / pace : 0 }).ToList(); public override string Mood => whole.Mood; public override bool? Glad { get => whole.Glad; set => whole.Glad = value; }
}

/// <summary>A piece of War: a battle between fleets, an Iron Rain, or the gathering of the fleet before it.</summary>
public sealed class WarReel(War.Cast cast, string head = "", string text = "") : Reel
{
    War? war; public override float Length => War.Length(cast); public override bool Ready() => War.Prepare(cast); public override FilmWarm.Kind Made => FilmWarm.Kind.War;
    public override void Begin(Node host) { host.AddChild(war = new War()); war.Begin(cast); }
    public override void Show(float t) => war!.Show(t);
    public override void End() { war?.End(); war?.QueueFree(); war = null; }
    public override Color Veil => war?.Veil ?? default; public override (string, string) Words(float t) => (head, text); public override int Where => cast.Region; public override (Paint?, Paint?) Sides => (cast.Ours, cast.Foes);
    public override IReadOnlyList<Cue> Cues => FilmSound.War(cast, Glad); public override string Mood => cast.Part switch { War.Act.Call => "rite", War.Act.Rain => "rain", _ => "battle" };
}

/// <summary>
/// The frame of a film: a thin black bar above and one below the picture. The lower one carries a small title and one line in the voice of the book,
/// the upper one says who acts, where, and against whom, or whatever a reel writes there. The hairline over the lower bar fills up while the film runs, one part for each reel.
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
    /// <summary>The size of the badges, which hang from the upper bar into the picture.</summary>
    public const int Badge = 86;
    /// <summary>The white ships of the Sovereign are those of House Lune, which has one name and one crest.</summary>
    static Paint Flag(Paint p) => p == Paint.Sovereign ? Ships.Of(HouseId.Lune) : p;
    static string NameOf(Paint p, int region) => (p = Flag(p)) == Paint.Rising ? "The Rising" : (int)p < 6 ? "House " + (HouseId)(int)p : p == Paint.Minor ? GameScreen.Upper(Rules.Lore.Holder(region)) : p.ToString();
    /// <summary>One of the two sides: the badge, the name in the letters of the Golds, and a small word below it. K is 0 for the left end of the bar and 1 for the right one. Returns where the words begin.</summary>
    public float Party(int k, Paint paint, string name, string under, float alpha)
    {
        paint = Flag(paint); float w = Size.X, h = Edge, side = k == 0 ? 1 : -1, x = k == 0 ? 24 : w - 24, inner = x + side * (Badge + 14); var box = new Rect2(k == 0 ? x : x - Badge, 9, Badge, Badge); int size = Aloft.Fit(Ui.Title, name, w / 2 - Badge - 120, 24, 16);
        if ((int)paint < 6 || paint == Paint.Rising) DrawTextureRect(paint == Paint.Rising ? Ui.Crest("rising") : Ui.Crest((HouseId)(int)paint), box, false, Colors.White.Alpha(alpha));
        else { var c = box.GetCenter(); Vector2[] p = [c + new Vector2(-38, -33), c + new Vector2(38, -33), c + new Vector2(0, 38)]; DrawColoredPolygon(p, new Color(Ui.Panel, alpha)); DrawPolyline([.. p, p[0], p[1]], Ui.Neutral.Alpha(alpha), 2, true); DrawTextureRect(Ui.Icon("minor"), new(c - new Vector2(15, 27), new(30, 30)), false, Ui.Text.Alpha(alpha)); }
        Say(Ui.Title, size, name, under == "" ? h / 2 + 9 : h / 2 + 1, Ui.Text); if (under != "") Say(Ui.Body, 15, under, h / 2 + 22, Ui.Dim); return inner;
        void Say(Font font, int high, string text, float y, Color c) => DrawString(font, new(MathF.Round(inner - (k == 0 ? 0 : font.GetStringSize(text, fontSize: high).X)), y), text, fontSize: high, modulate: c.Alpha(alpha));
    }
    public override void _Draw()
    {
        if (Reel == null || Aired && Reel.Where >= 0) return; float w = Size.X, k = MapGeo.Smooth(0, 1, open), h = Edge * k, low = Size.Y - h; DrawRect(new(0, 0, w, h), Bar); if (Aired) { DrawRect(new(0, h - 1, w, 1), Ui.Line.Alpha(.26f * k)); Reel.Draw(this, At); return; } DrawRect(new(0, low, w, h + 1), Bar); DrawRect(new(0, h - 1, w, 1), Ui.Line.Alpha(.26f * k)); Reel.Draw(this, At);
        // How far the film is. What has passed is bright, and a small gap parts one reel from the next.
        float whole = all.Sum(r => r.Length), x = 0; bool past = all.Contains(Reel); foreach (var r in all) { float wide = r.Length / whole * w, done = r == Reel ? Math.Clamp(At / r.Length, 0, 1) : past ? 1 : 0; if (r == Reel) past = false; DrawRect(new(x, low, wide - 3, 1), Ui.Line.Alpha(.26f * k)); if (done > 0) DrawRect(new(x, low - 1, (wide - 3) * done, 2), Ui.Silver.Alpha(.9f * k)); x += wide; }
        if (Reel.Where is >= 0 and var place)
        {
            var at = Rules.Lore.Regions[place]; float wide = Ui.Head.GetStringSize(at.Name, fontSize: 16).X; string world = Rules.Lore.Of(at.World).Name; DrawString(Ui.Head, new(MathF.Round((w - wide) / 2), h / 2 + 1), at.Name, fontSize: 16, modulate: Ui.Text.Alpha(k)); DrawString(Ui.Body, new(MathF.Round((w - Ui.Body.GetStringSize(world, fontSize: 15).X) / 2), h / 2 + 22), world, fontSize: 15, modulate: Ui.Dim.Alpha(k));
            // A reel that does not know who is in it, such as the one in the tubes, asks the others of its film.
            var (by, on) = Reel.Sides.By != null ? Reel.Sides : all.Select(r => r.Sides).FirstOrDefault(x => x.By != null); bool war = on != null; if (by is { } one) Party(0, one, NameOf(one, place), war ? "attacks" : "", k); if (on is { } two) Party(1, two, NameOf(two, place), "defends", k);
        }
        const string skip = "Click to go on"; float right = Ui.Body.GetStringSize(skip, fontSize: 15).X; DrawString(Ui.Body, new(w - 28 - right, low + h / 2 + 5), skip, fontSize: 15, modulate: Ui.Dim.Alpha(k)); DrawTextureRect(Ui.Icon("click"), new(w - 28 - right - 26, low + h / 2 - 9, 18, 18), false, Ui.Dim.Alpha(k));
        if (said.Head is null or "") return; float a = MapGeo.Smooth(.05f, .45f, age), most = w - 2 * (right + 80), head = Ui.Head.GetStringSize(said.Head, fontSize: 15).X; int size = Aloft.Fit(Ui.Serif, said.Text, most, 18, 13); float text = Math.Min(most, Ui.Serif.GetStringSize(said.Text, fontSize: size).X), y = low + h / 2;
        // Two short bands of ticks close in on the title, like the wings on the sign of the Society.
        for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 9; i++) DrawRect(new(MathF.Round(w / 2 + side * (head / 2 + 16 + i * 4 + 14 * (1 - a))), y - 17, 1, 6), Colors.White.Alpha(.6f * a * (1 - i / 9f)));
        DrawString(Ui.Head, new(MathF.Round((w - head) / 2), y - 8), said.Head, fontSize: 15, modulate: Ui.Text.Alpha(a)); DrawString(Ui.Serif, new(MathF.Round((w - text) / 2), y + 18), said.Text, fontSize: size, width: most, modulate: new Color("e2e2de").Alpha(a));
    }
}
