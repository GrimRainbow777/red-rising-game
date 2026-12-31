using Godot;
using RedRising.Rules;
using Remark = RedRising.Rules.Aside;
using Color = Godot.Color;
using Signal = RedRising.Rules.Signal;

namespace RedRising;

/// <summary>
/// The HC while a turn is played back. The living map is the picture, and this lays the broadcast around it: a thin frame, "Live" and the place, the sign of the channel, whoever speaks, the headline on silver and the line of news below.
/// The HC tells what everybody may see, and it flatters whoever is loved. Beside it, over the frame and without any of its glass, lies the note of the player's Politico: that is the truth, with the numbers.
/// What only the player knows never comes on the HC. Then the screen goes dark, its frame is gone, and the note stands alone. While the screens are blacked out the frame hangs there with nothing but the pyramid, and the Politico tells everything.
/// When the Rising has stolen the signal, it breaks in.
/// MapPlay.cs runs the program. Nothing here takes the mouse.
/// </summary>
public partial class HcLive : Control
{
    /// <summary>The body of the holoCan around the picture, and the height of the line below it.</summary>
    public const float Rim = 12; const float Foot = 38, Room = 236;
    /// <summary>How long the sign stands on the screen before the first story.</summary>
    public const float Opening = 1.25f, Breaking = 1.1f;
    enum Form { Off, Live, Own }

    readonly ColorRect glass = new() { Material = MapArt.Material("live_glass"), MouseFilter = MouseFilterEnum.Ignore }, tear = new() { Material = MapArt.Material("live_tear"), MouseFilter = MouseFilterEnum.Ignore, Visible = false }, night = new() { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore, Visible = false };
    readonly HcFilm reel = new() { Visible = false }; readonly Control stage = new() { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
    readonly HcSheet body, front; readonly HcStand person = new(); readonly HcThird third = new(); readonly HcTicker ticker = new(); readonly HcNote note = new(); readonly HcPyramid still = new() { Black = false, Scale1 = .9f, Size = new(200, 150), Visible = false };
    PlayerView? v; Signal signal; Form form, wanted; float ident, cut, power, age, shut; bool open, taken, film, first; int step, steps; float share; Channel channel; string place = "", lost = ""; Rect2 home; (Happening What, Story Story, Remark? Word)? now, next;

    public HcLive()
    {
        MouseFilter = MouseFilterEnum.Ignore; Visible = false; this.Fill(); AddChild(stage); stage.Fill(); stage.AddChild(reel); foreach (var c in new Control[] { night, glass }) { AddChild(c); c.Fill(); } AddChild(body = new HcSheet { Paint = Frame }); body.Fill(); AddChild(person); AddChild(third); AddChild(ticker); AddChild(tear); tear.Fill(); AddChild(front = new HcSheet { Paint = Sign }); front.Fill(); AddChild(still); AddChild(note);
    }
    /// <summary>True while the HC lies over the map.</summary>
    public bool On => open;

    // ------------------------------------------------------------ what MapPlay calls

    /// <summary>The program begins with the sign of the HC. Steps is how many stories will follow.</summary>
    public void Begin(PlayerView view, int steps)
    {
        v = view; signal = Broadcast.SignalOf(v); Rolls(true); (open, taken, film, first, this.steps, step, share, ident, cut, shut, power, age) = (true, false, false, true, steps, 0, 0, 0, 0, 0, 0, 0); now = next = null; form = wanted = Form.Live; var told = v.Happenings.Select(h => Find(v, h)).ToList(); Footage.Cast(Hc.Program(v, Broadcast.Last(v)).Concat(told.Where(s => s.Region < 0)).DistinctBy(s => (s.Key, s.Region, s.Headline))); foreach (var s in told) HcPresenter.Presenter(HcStand.Face(s.Speaker), HcStand.Fine);   // faces are painted in the background
        Visible = true; Modulate = Colors.White; person.Visible = third.Visible = note.Visible = reel.Visible = false; channel = Channel.Society; place = shot = "";   // or the last picture of the turn before would shine through the sign
        Tune();
        ticker.Visible = signal != Signal.Black; Run(); Lay(); Look();
    }
    void Run() => ticker.Say($"Turn {Broadcast.Last(v!)}", taken ? Hc.Live : Ui.Accent, Broadcast.Ticker(v!, Broadcast.Last(v!)));

    /// <summary>The next story. While the sign still stands it waits for its turn.</summary>
    /// <param name="word">What it means for the player, if the Politico has something to say about it.</param>
    public void Tell(Happening h, bool film, Remark? word = null)
    {
        var s = Find(v!, h); next = (h, s, word); this.film = film; if (!first) { cut = .34f; Turn(); }
    }
    /// <summary>During a film nothing is said but what the film says itself. Bar is the height of the bar above the picture, if the film needs one for itself. Then the place and the sign make room.</summary>
    public void Caption(string head, string text, float bar)
    {
        if (bar != this.bar) { this.bar = bar; body.QueueRedraw(); front.QueueRedraw(); } if (now is not { } n || form == Form.Off) return; note.Leave(); if (head == "" || form == Form.Own) { Quiet(); said = ""; return; } if (said == head + text) return; bool fresh = said == "" || !said.StartsWith(head); said = head + text; if (fresh) Sfx.Play("hc_caption", gap: .4f); Say(null, head, text, fresh);
    }
    string said = ""; float bar;
    /// <summary>The film is over and the map is back: now the story may be told to its end. No footage comes after it: that of a duel would show both fighters on their feet again.</summary>
    public void Outcome() { if (!film) return; film = false; said = ""; bar = 0; cut = .34f; Speak(); Look(); }
    /// <summary>How far the program has come: the number of the story, and how much of it is over.</summary>
    public void Clock(int step, float share) { if (step != this.step || Math.Abs(share - this.share) > .004f) { (this.step, this.share) = (step, share); body.QueueRedraw(); } }
    /// <summary>The program is over. The frame draws together to the place where the small HC hangs, or is gone at once.</summary>
    public void End(bool at, Rect2? small = null)
    {
        if (!open) return; open = false; Rolls(false); Quiet(); note.Leave(); Hang(at, small != null && form != Form.Own); if (at || small == null || form == Form.Own) { Visible = false; return; } home = small.Value; shut = .0001f; still.Visible = reel.Visible = night.Visible = tear.Visible = ticker.Visible = false; glass.Visible = third.Visible = person.Visible = false; body.QueueRedraw(); front.QueueRedraw();
    }
    public void Hush() { if (!open) Visible = false; }
    /// <summary>While the program runs its footage stays in memory, and no longer.</summary>
    void Rolls(bool on) { if (on != rolls) { rolls = on; if (on) Footage.Hold(); else Footage.Release(); } }
    bool rolls; public override void _ExitTree() { Rolls(false); Still(.2f); Quit(); Music.Back(this); }

    // ------------------------------------------------------------ the truth

    /// <summary>The program that the HC made of a happening. If it made none, the plain text has to do.</summary>
    public static Story Find(PlayerView v, Happening h)
    {
        var all = Broadcast.Of(v, h.Turn); var own = h.Attacker == v.Seat || h.Defender == v.Seat || h.Only == v.Seat; if (all.FirstOrDefault(s => s.Facts.Contains(h.Text)) is { } s) return s with { Yours = s.Yours && own || own };
        string text = h.Text.Split(". ")[0].TrimEnd('.'); if (text.IndexOf(": ", StringComparison.Ordinal) is > 0 and var k) text = text[..k]; if (text.Length > Broadcast.LongestHeadline) { text = text[..text[..Broadcast.LongestHeadline].LastIndexOf(' ')]; while (text.LastIndexOf(' ') is > 12 and var cutAt && Dangling.Contains(text[(cutAt + 1)..])) text = text[..cutAt]; }
        var c = h.Kind switch { HappeningKind.Battle or HappeningKind.IronRain or HappeningKind.Fleet or HappeningKind.Docks => Channel.Legions, HappeningKind.Duel or HappeningKind.Hostage or HappeningKind.Oath => Channel.Circuit, HappeningKind.Uprising or HappeningKind.Base or HappeningKind.Truth or HappeningKind.Mines => Channel.Net, _ => Channel.Society };
        string shot = h.Region >= 0 ? "place" : h.Kind switch { HappeningKind.WarDeclared or HappeningKind.Battle or HappeningKind.IronRain => "legions", HappeningKind.Fleet or HappeningKind.Docks => "fleet", HappeningKind.Duel => "circuit", HappeningKind.Oath => "oath", HappeningKind.Truce or HappeningKind.Hostage => "treaty", HappeningKind.Betrayal => "bribe", HappeningKind.Uprising => "uprising", HappeningKind.Base => "base", _ => "senate" };
        return new(h.Turn, c, h.Kind.ToString(), text, "", h.Text, h.Region, shot, c switch { Channel.Legions => "harrow", Channel.Circuit => "flamma", Channel.Net => "table", _ => "amarant" }, 50, own);
    }
    /// <summary>Words that a headline cannot end on.</summary>
    static readonly string[] Dangling = ["House", "the", "a", "an", "of", "on", "in", "at", "to", "from", "for", "and", "with", "by", "about", "over", "against", "his", "her", "their", "its"];
    /// <summary>How a battle of the player ended. The channels speak of it in their own way, and the numbers alone do not say who won.</summary>
    static string Outcome(PlayerView v, Happening h) { if (h.Kind is not (HappeningKind.Battle or HappeningKind.IronRain)) return ""; string at = GameScreen.Upper(Lore.InText(h.Region)); bool many = Broadcast.Many(at); return h.Attacker == v.Seat ? h.Success ? $"{at} {(many ? "are" : "is")} yours. " : $"{at} {(many ? "were" : "was")} not taken. " : h.Success ? $"{at} {(many ? "are" : "is")} lost. " : $"{at} {(many ? "hold" : "holds")}. "; }
    /// <summary>What the Politico adds to a story: the numbers that nobody else gets, or else the plain fact without the varnish. When nothing else speaks, all of it.</summary>
    static string Truth(PlayerView v, Happening h, Story s, bool alone)
    {
        string own = s.Facts.Replace(h.Text, "").Trim(), text = alone ? h.Text + (own == "" ? "" : " " + own) : own != "" ? Outcome(v, h) + own : h.Text; int most = alone ? 330 : 190; if (text.Length <= most) return text;
        // Whole sentences only.
        int end = -1; for (int i = 0; (i = text.IndexOf(". ", i, StringComparison.Ordinal)) >= 0 && i < most; i++) end = i; return end > 0 ? text[..(end + 1)] : text;
    }
    /// <summary>The whole note beside a story. What it means for the player goes before the numbers, because there is no time to read both, and the numbers also stand in the panel with the provinces. When nothing else speaks, there is time for all of it.</summary>
    static string Note(PlayerView v, Happening h, Story s, bool alone, Remark? word) => (word == null ? alone || s.Yours : alone) ? Truth(v, h, s, alone) + (word == null ? "" : "\n" + Adviser.Words(word.Text)) : word == null ? "" : Adviser.Words(word.Text);
    /// <summary>Only the first sentence of what is said goes on the air here. The great HC has time for all of it.</summary>
    static string Short(string lead) { int i = lead.IndexOf(". ", StringComparison.Ordinal); return i > 40 ? lead[..(i + 1)] : i > 0 && lead.IndexOf(". ", i + 2, StringComparison.Ordinal) is > 0 and var j ? lead[..(j + 1)] : lead; }
    static bool Steals(Happening h) => h.Kind == HappeningKind.Screens && h.Attacker == Region.Rebels;
    /// <summary>How long the first story has to wait: for the sign of the HC, and for the Rising, if it breaks in at once.</summary>
    public float Before => Opening + (signal == Signal.Stolen && !v!.Happenings.Any(Steals) ? Breaking : 0);
    /// <summary>How long somebody needs to take in this story, in seconds.</summary>
    public static float Reading(PlayerView v, Happening h, Remark? word = null)
    {
        var s = Find(v, h); bool alone = h.Only >= 0 || Broadcast.SignalOf(v) == Signal.Black; int n = Note(v, h, s, alone, word).Length + (alone ? 0 : s.Headline.Length + Short(s.Lead).Length); return Math.Clamp(1.0f + n * .0135f, 1.7f, (s.Yours || alone ? 4.4f : 2.7f) + (word != null ? .9f : 0)) + (Steals(h) && Broadcast.SignalOf(v) == Signal.Stolen ? Breaking : 0);
    }

    // ------------------------------------------------------------ the run

    void Turn(bool opens = false)
    {
        if (next is not { } n) return; next = null; now = n; said = ""; bar = 0; var (h, s, _) = n; var before = channel; bool free = !taken; if (!taken && signal == Signal.Stolen && (Steals(h) || !v!.Happenings.Any(Steals))) { taken = true; cut = Breaking; Run(); }
        channel = taken ? Channel.Net : s.Channel; if (channel != before || first || step == 0) sworn = 0; place = h.Region >= 0 ? Hc.Place(s with { Region = h.Region, Key = h.Kind.ToString() }) : ""; wanted = h.Only >= 0 || signal == Signal.Black ? Form.Own : Form.Live; Switch(opens, taken && free, before);
        Roll(); if (!film) Speak(); else { Quiet(); note.Leave(); } Look();
    }
    string shot = ""; float grown, sworn; bool saying;
    /// <summary>What has no place on the map is shown as footage. A film of it comes first and has the whole screen.</summary>
    void Roll() { reel.Visible = false; shot = ""; if (film || now is not { } n || n.What.Region >= 0 || wanted == Form.Own) return; var s = n.Story; shot = Footage.Of(s); if (HcSound.View(shot) is var air && air != "") shows = Sfx.Loop(air, 4, .3f); reel.Show(shot, s.Footage, channel, s.Turn + s.Headline.Length); reel.Soft = signal == Signal.Bought ? 1 : 0; }
    /// <summary>Puts the words on the plate of the channel. Fresh ones come in with it, others only change on it.</summary>
    void Say(string? who, string head, string lead, bool fresh = true) { var s = Hc.Voice(who ?? "", channel); saying = true; third.Say(channel, who == null ? new("", "", "", s.Color) : s, head, lead); (this.head, this.lead, third.Visible) = (head, lead, true); if (fresh) held = 0; third.Modulate = person.Modulate = Colors.White; if (fresh) third.Grown = grown = 0; person.Show(who ?? "", new Color(s.Color)); Lay(); }
    string head = "", lead = ""; void Quiet() => saying = false;
    void Speak()
    {
        if (now is not { } n) return; var (h, s, word) = n; bool alone = wanted == Form.Own; age = 0; Announce(h, s, alone, word != null); string text = Note(v!, h, s, alone, word);
        if (alone) { Quiet(); note.Say(v!, text, true, signal == Signal.Black ? "The screens are black. Your Politico tells you" : "Not on the HC. Only your Politico tells you"); } else { Say(taken ? "helm" : s.Speaker, s.Headline, Short(s.Lead)); if (text != "") note.Say(v!, text, false, word == null ? "What your Politico knows" : Adviser.Words(word.Title), Math.Max(0, cut - .34f), word?.Weight); else note.Leave(); } Lay();
    }
    public override void _Process(double delta)
    {
        if (!Visible) return; float dt = Math.Min((float)delta, .05f); age += dt; if (!open) { Closing(dt); return; } Listen(); if (sworn < 1) { sworn = Math.Min(1, sworn + dt / .7f); front.QueueRedraw(); }
        if (first) { ident += dt; front.QueueRedraw(); if (ident > Opening) { first = false; cut = .34f; Turn(true); front.QueueRedraw(); Look(); } }
        if (form != wanted) { power += dt * 6; if (power >= 1) { form = wanted; power = 1; Look(); } } else if (power > 0) power = Math.Max(0, power - dt * 5); if (power > 0) body.QueueRedraw();
        cut = Math.Max(0, cut - dt); float level = first ? ident > Opening - .22f ? 1 - (Opening - ident) / .22f : 0 : cut > .34f ? .82f : MapGeo.Smooth(0, .34f, cut); if (taken && !first) { front.QueueRedraw(); float beat = age % 2.7f; level = Math.Max(level, beat > 2.52f ? .5f : .05f); }
        if (form == Form.Own) level = 0; tear.Visible = level > .01f; if (tear.Visible) { var m = (ShaderMaterial)tear.Material; m.SetShaderParameter("amount", level); m.SetShaderParameter("red", taken ? 1f : 0); }
        person.Light = reel.Visible ? reel.Now : null; if (shot != "") { reel.Step(dt); if (reel.Visible != (!reel.Waits && !reel.Empty)) { reel.Visible = !reel.Visible; Look(); } }
        if (saying) { if (grown < 1) third.Grown = grown = Math.Min(1, grown + dt / .75f); } else if (third.Visible) { third.Modulate = person.Modulate = Colors.White with { A = third.Modulate.A - dt * 7 }; if (third.Modulate.A <= 0) third.Visible = person.Visible = false; }
        night.Visible = first; night.Color = Colors.Black with { A = .94f * MapGeo.Smooth(0, .18f, ident) };
    }
    /// <summary>The frame draws together and hangs on the wall again as the small HC.</summary>
    void Closing(float dt) { shut += dt; body.QueueRedraw(); if (shut > .46f) Visible = false; }

    void Look() { bool live = form == Form.Live; var m = (ShaderMaterial)glass.Material; m.SetShaderParameter("strength", 1f); m.SetShaderParameter("red", taken ? 1f : 0); glass.Visible = live && open; still.Visible = open && !first && form == Form.Own && signal == Signal.Black; ticker.Visible = live && open && signal != Signal.Black; body.QueueRedraw(); front.QueueRedraw(); }
    /// <summary>The plate is only as wide as its words need, so that it covers little of what it speaks about. While only the text on it changes, it does not shrink.</summary>
    float Plate(float most, bool slab, bool alone)
    {
        if (channel == Channel.Net) return most; float air = slab ? 72 : channel == Channel.Circuit ? 88 : 96, said = lead == "" ? 0 : Ui.Body.GetStringSize(lead, fontSize: 18).X, need = Math.Max(Ui.Title.GetStringSize(head, fontSize: slab ? 36 : 32).X, said + air <= most ? said : said * .56f) + air; return held = MathF.Ceiling(Math.Min(most, Math.Max(held, Math.Max(need, alone ? 420 : slab ? 640 : 480))));
    }
    float held;
    /// <summary>The Society stands behind its slab of marble. On the other channels whoever speaks stands beside the plate.</summary>
    public void Lay()
    {
        float foot = Size.Y - Rim - Foot, left = Rim + 24, side = note.Alone || !note.Visible ? 0 : HcNote.Wide + 34; ticker.Position = new(Rim, foot); ticker.Size = new(Size.X - 2 * Rim - Room, Foot); note.Lay(Size, Rim + Foot + 22); reel.Size = Size.X / Size.Y > 16f / 9 ? new(Size.X, Size.X * 9 / 16) : new(Size.Y * 16 / 9, Size.Y); reel.Position = (Size - reel.Size) / 2; still.Position = new(Size.X - Rim - 208, Rim + 2);
        bool slab = channel == Channel.Society, alone = !person.Visible; float tall = slab ? 286 : 296, x = alone || slab ? left : left + 206, w = Plate(Math.Min(slab ? 780 : 700, Size.X - x - side - 40), slab, alone), lines = lead == "" ? 0 : MathF.Ceiling(Ui.Body.GetStringSize(lead, fontSize: 18).X / (w - 84) * 1.06f), h = (channel == Channel.Net ? 100 : slab ? 112 : 98) + (channel == Channel.Net ? 29 : 23) * lines;
        third.Size = new(w, h); third.Position = new(x, foot - 22 - h); third.NameAt = slab && !alone ? 274 : 0; third.QueueRedraw(); if (third.Visible) third.Grown = grown; var box = new Vector2(tall, tall / HcPresenter.Aspect); person.Lay(slab ? new(left + 8, foot - 22 - h + 56 - box.Y) : new(left - 34, foot + 8 - box.Y), box);
    }
    /// <summary>What hides the map: the plate, whoever speaks, and the note of the Politico. The map takes its names out from behind them. An empty one hides nothing.</summary>
    public (Rect2 Plate, Rect2 Person, Rect2 Note) Covers
    {
        get
        {
            bool on = open && !first && saying; var p = new Rect2(person.Position, person.Size); float thin = p.Size.X * .16f;   // there is only air beside the head
            return (on ? new(third.Position, third.Size) : default, on && person.Visible ? new(p.Position + new Vector2(thin, p.Size.Y * .08f), p.Size - new Vector2(2 * thin, p.Size.Y * .08f)) : default, open && note.Visible ? new(note.Position, note.Size) : default);
        }
    }
    public override void _Notification(int what) { if (what == NotificationResized && IsInsideTree()) { Lay(); body.QueueRedraw(); } }

    // ------------------------------------------------------------ the frame

    static readonly Color White = new(1, 1, 1, .55f);
    void Frame(Control on)
    {
        var all = new Rect2(default, Size); var p = all.Grow(-Rim); if (!open) { if (shut <= 0) return; float t = MapGeo.Smooth(0, .40f, shut), a = 1 - MapGeo.Smooth(.34f, .46f, shut); var r = new Rect2(p.Position.Lerp(home.Position, t), p.Size.Lerp(home.Size, t)); on.DrawRect(r, new Color(1, 1, 1, .10f * a)); on.DrawRect(r, Colors.White with { A = .8f * a }, false, 1.5f); return; }
        bool own = form == Form.Own, gone = own && signal != Signal.Black; float dark = form == Form.Own ? 1 - power : power;   // the picture tube falls together to a line and is gone
        if (!gone)
        {
            var line = taken ? Hc.Live with { A = .85f } : signal == Signal.Bought && !own ? Ui.Accent with { A = .8f } : White; Bezel(on, all, p); on.DrawRect(p, line, false, Ui.Hair); var o = p.Grow(5); foreach (int x in new[] { 0, 1 }) foreach (int y in new[] { 0, 1 }) { const float l = 22, t = 2; var c = o.Position + o.Size * new Vector2(x, y); on.DrawRect(new(x == 0 ? c.X : c.X - l, y == 0 ? c.Y : c.Y - t, l, t), Colors.White); on.DrawRect(new(x == 0 ? c.X : c.X - t, y == 0 ? c.Y : c.Y - l, t, l), Colors.White); }   // the corners of the holoCan stand on its black rim
            // A little shade under the words at the top.
            ((ShaderMaterial)glass.Material).SetShaderParameter("words", bar / Size.Y); if (!own) { if (bar == 0) Shade(on, new(p.Position, new(p.Size.X, 92)), .50f, 0); Shade(on, new(p.Position.X, p.End.Y - Foot - 150, p.Size.X, 150), 0, .55f); if (!first) Head(on, p); }
        }
        Steps(on, p); if (!first && !own && signal == Signal.Bought && !taken && channel != Channel.Net && bar == 0) Gift(on, p.End.X - 24, p.Position.Y + 92);
        if (power > 0) { float h = p.Size.Y * (1 - dark) * .5f; on.DrawRect(new(0, 0, Size.X, p.GetCenter().Y - h), Colors.Black with { A = Math.Min(1, dark * 1.4f) * (form == Form.Own ? .0f : 1) }); on.DrawRect(new(0, p.GetCenter().Y + h, Size.X, Size.Y), Colors.Black with { A = Math.Min(1, dark * 1.4f) * (form == Form.Own ? .0f : 1) }); }
    }
    static void Bezel(Control on, Rect2 all, Rect2 p)
    {
        on.DrawRect(new(0, 0, all.Size.X, p.Position.Y), Colors.Black); on.DrawRect(new(0, p.End.Y, all.Size.X, all.End.Y - p.End.Y), Colors.Black); on.DrawRect(new(0, 0, p.Position.X, all.Size.Y), Colors.Black); on.DrawRect(new(p.End.X, 0, all.End.X - p.End.X, all.Size.Y), Colors.Black);
    }
    static void Shade(Control on, Rect2 r, float top, float low) { Color a = new(0, 0, 0, top), b = new(0, 0, 0, low); on.DrawPolygon([r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y)], [a, a, b, b]); }
    void Head(Control on, Rect2 p)
    {
        float x = p.Position.X + 24, y = p.Position.Y + 22; string live = taken ? "Unknown sender" : !film && now?.What.Region < 0 ? "Today" : "Live"; float w = Wide(Ui.Semi, live, 15) + 20; if (bar > 0) (x, y) = (MathF.Round(p.GetCenter().X - w / 2), p.Position.Y + bar);   // under a bar that the film needs for itself hangs only the tag
        on.DrawRect(new(x, y, w, 26), Hc.Live); on.DrawString(Ui.Semi, new(x + 10, y + 18.5f), live, fontSize: 15, modulate: Colors.White); if (bar > 0) return;
        // The place, and whoever has a part in it, the one who acts first. All of it on one dark strip, so that it can be read on any sky.
        string at = place == "" ? Hc.Name(channel) : place; var (sides, icon) = now is { } n ? Sides(n.What) : ([], ""); const float badge = 34, sign = 20; float px = Wide(Ui.Medium, at, 16) + 24, all = px + sides.Sum(i => badge + 8 + Wide(Ui.CondSemi, Called(i), 17)) + 16 + (sides.Length > 1 ? 24 + sign : 0) + (sides.Length > 0 ? 8 : -16); x += w; on.DrawRect(new(x, y, all, 26), new(0, 0, 0, .56f)); on.DrawString(Ui.Medium, new(x + 12, y + 18.7f), at, fontSize: 16, modulate: Ui.Text); if (sides.Length == 0) return;
        x += px; on.DrawRect(new(x, y + 5, Ui.Hair, 16), new(1, 1, 1, .3f)); x += 12; for (int i = 0; i < sides.Length; i++) { if (i > 0) { x += 12; on.DrawTextureRect(Ui.Icon(icon), new(x, y + 3, sign, sign), false, Ui.Text); x += sign + 12; } Side(on, sides[i], new(x + badge / 2, y + 13), badge); x += badge + 8; on.DrawString(Ui.CondSemi, new(x, y + 19), Called(sides[i]), fontSize: 17, modulate: Ui.Text); x += Wide(Ui.CondSemi, Called(sides[i]), 17); }
    }
    static float Wide(Font f, string s, int size) => MathF.Ceiling(f.GetStringSize(s, fontSize: size).X);
    /// <summary>What a side is called up there: short, without "House".</summary>
    string Called(int side)
    {
        if (side == Region.Rebels) return "The Rising"; if (side != Region.Minor) return Lore.Of(side == v!.Seat ? v.Me.Id : v.Rival(side)!.Id).Name; string s = now is { What.Region: >= 0 and var r } ? Lore.Holder(r) : "House of the province"; s = s.StartsWith("House ") ? s[6..] : s; return char.ToUpper(s[0]) + s[1..];
    }
    /// <summary>Whoever pays for the program wants it to be seen: a tag of silver below the sign of the channel, as on the great HC.</summary>
    void Gift(Control on, float right, float top)
    {
        var id = v!.Me.Id; string gift = $"A gift of House {Lore.Of(id).Name}"; float w = Wide(Ui.Semi, gift, 14) + 58; on.DrawRect(new(right - w, top, w, 30), Ui.Silver); on.DrawRect(new(right - w, top + 28, w, 2), Ui.Of(id)); on.DrawString(Ui.Semi, new(right - w + 12, top + 20), gift, fontSize: 14, modulate: Ui.Onyx); RedRising.Shield.Paint(on, id, new(right - 20, top + 15), 40);
    }
    void Side(Control on, int side, Vector2 mid, float size) { if (side is Region.Minor or Region.Rebels) on.DrawTextureRect(side == Region.Minor ? Ui.Icon(now?.What is { Region: >= 0 } h ? Ui.Holder(h.Region) : "minor") : Ui.Mark("rising"), new(mid - new Vector2(size, size) * .4f, new(size * .8f, size * .8f)), false, side == Region.Minor ? Ui.Neutral : Ui.RebelRed); else RedRising.Shield.Paint(on, side == v!.Seat ? v.Me.Id : v.Rival(side)!.Id, mid, size); }
    /// <summary>The sides of an event and the sign of the deed. A minor House has the same number as "nobody", so it depends on the kind.</summary>
    static (int[] Sides, string Icon) Sides(Happening h)
    {
        int[] both = [h.Attacker, h.Defender], one = [h.Attacker], some = h.Defender < 0 ? one : both; return h.Kind switch
        {
            HappeningKind.Battle => (both, "attack"), HappeningKind.Uprising => (both, h.Mood switch { Uprising.Strike => "strike", Uprising.Raid => "raid", _ => "uprising" }), HappeningKind.IronRain => (both, "rain"), HappeningKind.Joined => (both, "court"), HappeningKind.Claimed => (one, "claim"), HappeningKind.Duel => (both, "duel"),
            HappeningKind.Betrayal => (h.Attacker < 0 ? [h.Defender] : [h.Defender, h.Attacker], "betray"), HappeningKind.WarDeclared => (both, "war"), HappeningKind.Truce => (both, "truce"), HappeningKind.Hostage => (both, "guest"), HappeningKind.WorldTaken => (one, "world"), HappeningKind.Fleet => (some, "ship"),
            HappeningKind.Base => (both, h.Detail.StartsWith("terms") ? "parley" : "hideout"), HappeningKind.Docks => (some, GameScreen.Docks(Enum.TryParse(h.Detail, true, out DockRule rule) ? rule : h.Success ? DockRule.Open : DockRule.Closed)), HappeningKind.Triumph => (one, "triumph"), HappeningKind.Praetorians => (both, "praetorian"), HappeningKind.Screens => (some, h.Detail == "steal" ? "signal" : GameScreen.Screens(h.Detail)),
            HappeningKind.Mines => (h.Attacker < 0 ? [h.Defender] : both, GameScreen.Means(h.Detail)), HappeningKind.Truth => (h.Defender == h.Attacker || h.Defender == -1 ? one : both, "truth"), HappeningKind.Oath => (one, "oath"), _ => ([h.Defender], "fallen"),
        };
    }
    /// <summary>What is still to come: one short bar for every story, at the end of the line below.</summary>
    void Steps(Control on, Rect2 p)
    {
        const float room = Room; float x = p.End.X - room, y = p.End.Y - Foot; on.DrawRect(new(x, y, room, Foot), new("0a0b0d")); on.DrawRect(new(x, y, room, Ui.Hair), Ui.Faint); string skip = film ? "Click to go on" : "Click to skip"; float s = Ui.Cond.GetStringSize(skip, fontSize: 15).X; on.DrawString(Ui.Cond, new(p.End.X - 16 - s, y + 24), skip, fontSize: 15, modulate: Ui.Dim);
        float from = x + 16, wide = room - 48 - s, gap = steps > 10 ? 2 : 4, one = (wide - gap * (steps - 1)) / Math.Max(1, steps); for (int i = 0; i < steps; i++) { var r = new Rect2(from + i * (one + gap), y + Foot / 2 - 1.5f, one, 3); on.DrawRect(r, new(1, 1, 1, .24f)); float full = i < step ? 1 : i == step ? Math.Clamp(share, 0, 1) : 0; if (full > 0) on.DrawRect(new(r.Position, new(one * full, 3)), taken ? Hc.Live : Ui.Text); }
    }
    /// <summary>The sign of the channel in the corner, and at the beginning the one of the HC in the middle.</summary>
    void Sign(Control on)
    {
        if (!open) return;
        // The break-in: the helm comes up out of the static, larger than the picture, and is gone again.
        if (taken && cut > 0 && form == Form.Live) { float k = 1 - cut / Breaking, up = MapGeo.Smooth(.06f, .30f, k) * MapGeo.Smooth(1, .72f, k), w = Size.Y * 1.02f, jump = MathF.Sin(cut * 97) > .75f ? 34 : 0; if (HcPresenter.Presenter("helm", HcStand.Fine) is { } helm) { var at = new Rect2((Size.X - w) / 2 + jump, Size.Y - w / HcPresenter.Aspect + 40 - 30 * k, w, w / HcPresenter.Aspect); HcPresenter.Paint(on, helm, at with { Position = at.Position + new Vector2(14, 0) }, new(1, .12f, .10f, .4f * up)); HcPresenter.Paint(on, helm, at, new(1.7f, 1.3f, 1.25f, up)); } if (cut > .34f) return; }
        if (!first) { if (form == Form.Live && wanted == Form.Live && signal != Signal.Black && bar == 0) HcSign.Paint(on, channel, new(Size.X - Rim - 24 - 68, Rim + 18 + 31), 27, Ui.Text, sworn, channel == Channel.Net ? age + 1 : 0, true); return; }
        float t = ident, a = MapGeo.Smooth(.08f, .28f, t); var mid = new Vector2(Size.X / 2, Size.Y * .40f); HcSign.Paint(on, Channel.Society, mid, 78, Colors.White with { A = a }, Math.Clamp((t - .06f) / .62f, 0, 1)); if (signal == Signal.Stolen && t > Opening - .35f) return;
        void Mid(Font f, string s, int size, float y, Color c) => on.DrawString(f, new(Size.X / 2 - f.GetStringSize(s, fontSize: size).X / 2, y), s, fontSize: size, modulate: c); float b = MapGeo.Smooth(.26f, .50f, t), wide = 330 * MapGeo.Smooth(.24f, .7f, t); Mid(Ui.Title, "The HC", 58, mid.Y + 170, Colors.White with { A = b });
        for (float x = -wide; x <= wide; x += 5) on.DrawRect(new(MathF.Round(Size.X / 2 + x), mid.Y + 190, Ui.Hair, 7), new(1, 1, 1, .5f * b)); Mid(Ui.Medium, signal == Signal.Black ? "The screens in your lands are black" : $"Turn {Broadcast.Last(v!)}", 21, mid.Y + 230, Ui.Text with { A = b * .85f });
    }
}

/// <summary>What the player's Politico knows. It lies in front of the HC and not on it: a plate of the player's own, a face, and plain words in the letters of the book.</summary>
public partial class HcNote : PanelContainer
{
    public const float Wide = 404; Vector2 screen; float foot; float age; bool leaving; Vector2 at; public bool Alone { get; private set; }
    public HcNote() { MouseFilter = MouseFilterEnum.Ignore; Visible = false; }
    /// <param name="wait">So long it holds back, while something else is on the screen.</param>
    /// <param name="weight">How heavy it is for the player, if the title is a word of the Politico. Without one the steward says it.</param>
    public void Say(PlayerView v, string text, bool alone, string title, float wait = 0, Weight? weight = null)
    {
        Alone = alone; age = -wait; leaving = false; this.Clear(); var s = Ui.Box(new Color(Ui.Panel, .97f), alone ? 20 : 14, new Color(1, 1, 1, .42f)); s.ShadowColor = new(0, 0, 0, .55f); s.ShadowSize = 18; AddThemeStyleboxOverride("panel", s); var row = this.Add(Kit.Row(alone ? 20 : 14)); var who = v.Me.Circle.Serving(Office.Politico);
        row.Add(who == null && weight != null ? Steward.Portrait(62) : Portrait.Of(who, v.Me.Id, alone ? 96 : 62)).SizeFlagsVertical = SizeFlags.ShrinkBegin; var col = row.Add(Kit.Col(5)).Grow(); if (alone) col.Mid(); col.Add(Kit.Label(who == null ? title.Replace("your Politico knows", "your own people know").Replace("your Politico tells", "your own people tell").Replace("Your Politico tells", "Your own people tell") : title, alone ? 15 : 14, weight is > Weight.Note and var w ? Adviser.Tone(w) : Ui.Accent, Ui.Semi)); var l = col.Add(Kit.Label(text, alone ? 18 : 15, Ui.Text, Ui.Serif, true)); l.AddThemeConstantOverride("line_spacing", alone ? 7 : 5); float wide = (alone ? 720 : Wide) - (alone ? 160 : 106); int size = alone ? 18 : 15, gap = alone ? 7 : 5; l.CustomMinimumSize = new(wide, Ui.Serif.GetMultilineStringSize(text, HorizontalAlignment.Left, wide - 2, size).Y + gap * MathF.Round(Ui.Serif.GetMultilineStringSize(text, HorizontalAlignment.Left, wide - 2, size).Y / Ui.Serif.GetHeight(size)));
        foreach (var c in FindChildren("*", "Control", true, false)) ((Control)c).MouseFilter = MouseFilterEnum.Ignore; Visible = true; Move();
    }
    public void Leave() => leaving = true;
    public void Lay(Vector2 screen, float foot) { (this.screen, this.foot) = (screen, foot); if (!Visible) return; Size = default; var s = GetCombinedMinimumSize(); s.X = Alone ? 720 : Wide; Size = s; at = Alone ? new((screen.X - s.X) / 2, screen.Y - s.Y - 44) : new(screen.X - s.X - HcLive.Rim - 24, screen.Y - s.Y - foot); at = at.Round(); Move(); }
    void Move() { float t = MapGeo.Smooth(Alone ? .12f : .42f, Alone ? .42f : .74f, age); Position = at + (Alone ? new Vector2(0, 26) : new Vector2(56, 0)) * (1 - t); Modulate = Colors.White with { A = t }; }
    public override void _Process(double d) { if (!Visible) return; if (leaving) { Modulate = Modulate with { A = Modulate.A - (float)d * 7 }; if (Modulate.A <= 0) Visible = false; return; } age += (float)d; if (age < 1) Lay(screen, foot); }
}

/// <summary>Whoever speaks, cut out in front of the picture. They breathe, and the head goes a little with the words. The Sovereign stays an outline.</summary>
public partial class HcStand : TextureRect
{
    public const int Fine = 700; string key = ""; float clock; Vector2 at; readonly ShaderMaterial look = MapArt.Material("hc_cutout");
    public HcStand() { MouseFilter = MouseFilterEnum.Ignore; ExpandMode = ExpandModeEnum.IgnoreSize; StretchMode = StretchModeEnum.Scale; TextureFilter = TextureFilterEnum.LinearWithMipmaps; Material = look; Visible = false; }
    /// <summary>One of the four guests speaks for the Evening Table.</summary>
    public static string Face(string key) => key == "table" ? HcPresenter.Table[1] : key;
    public void Show(string who, Color hue) { string face = Face(who); if (face != key) { key = face; Texture = null; clock = key.Length; } Visible = HcPresenter.Exists(key); look.SetShaderParameter("rim", hue.Lerp(Colors.White, .45f) with { A = key == "helm" ? .5f : key == "throne" ? .8f : .42f }); look.SetShaderParameter("dark", key == "throne" ? .82f : 0f); look.SetShaderParameter("foot", .4f); }
    /// <summary>The footage behind them, whose light falls on them. Over the map there is none, only the dark of space.</summary>
    public Texture2D? Light { set { if (value == light) return; light = value; look.SetShaderParameter("lit", value == null ? 0f : .7f); if (value != null) look.SetShaderParameter("behind", value); } } Texture2D? light;
    public void Lay(Vector2 at, Vector2 size) { at.Y += HcPresenter.Level(key, size.Y); this.at = at; Size = size; PivotOffset = new(size.X / 2, size.Y); Position = at; }
    public override void _Process(double d) { if (!Visible) return; clock += (float)d; Texture ??= HcPresenter.Presenter(key, Fine); Scale = new(1, 1 + .0048f * MathF.Sin(clock * 1.5f)); RotationDegrees = .3f * MathF.Sin(clock * .61f) + .13f * MathF.Sin(clock * 3.1f) * MathF.Max(0, MathF.Sin(clock * .9f)); Position = at + new Vector2(1.6f * MathF.Sin(clock * .43f), 0); }
}

/// <summary>A layer that somebody else draws on.</summary>
public partial class HcSheet : Control
{
    public Action<Control>? Paint; public HcSheet() { MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }   // the badges of the Houses are drawn far smaller than their pictures
    public override void _Draw() => Paint?.Invoke(this);
}
