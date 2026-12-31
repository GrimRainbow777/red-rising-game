using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;
using Signal = RedRising.Rules.Signal;

namespace RedRising;

/// <summary>
/// The HC in the streets. One picture is painted a few times in a second, and every screen of the city shows it, so their number costs nothing.
/// Its upper half is the program of the great screens: the stories of the match with their footage, whoever speaks, the daily address, the House that rules here, the slogans, and now and then somebody who breaks in.
/// Its lower half has the four channels side by side, for the holoCans that hang in the mines and show another one on each side.
/// The texture reaches the materials "screen", "wall" and "built" of CityParts as "news". See town_news.gdshaderinc.
/// </summary>
public sealed partial class CityScreens : SubViewport
{
    const float Wide = 1024, High = 512, Foot = 74; readonly bool low; readonly Paper paper; float since;
    public CityScreens() : this(false) { }
    public CityScreens(bool low)
    {
        this.low = low; Size = low ? new(512, 512) : new(1024, 1024); Size2DOverride = new((int)Wide, (int)High * 2); Size2DOverrideStretch = true; Disable3D = true; HandleInputLocally = false; GuiDisableInput = true; RenderTargetUpdateMode = UpdateMode.Once; paper = this.Add(new Paper()); paper.Size = new(Wide, High * 2);
    }
    public override void _Ready() { var picture = GetTexture(); foreach (var name in new[] { "screen", "wall", "built" }) CityParts.Look(name).SetShaderParameter("news", picture); }
    public override void _Process(double delta) { since += (float)delta; if (since < (low ? .22f : .08f)) return; paper.Step(since); since = 0; RenderTargetUpdateMode = UpdateMode.Once; }
    /// <summary>For the sound: the Rising has the screens right now, and a warning to the people stands on them.</summary>
    public bool Broken => paper.Broken; public bool Warns => paper.Warns;
    /// <summary>The hour of the city, for the clock in the corner.</summary>
    public float Hour { set => paper.Hour = value; }
    /// <summary>Whether a holoCan with four sides hangs here. Without one the lower half stays empty.</summary>
    public bool Four { set => paper.Four = value; }
    public void Show(RegionInfo place, CityState.Facts f) => paper.Learn(place, f);
    public static Node3D Cube(float side, float high) => CitySigns.Cube(side, high);
    /// <summary>The part of the picture that belongs to one side of a holoCan. A great screen has 0 to 1, and the channels lie below it.</summary>
    public static Rect2 Part(int channel) => new Rect2(channel % 2 * .5f, 1 + channel / 2 * .5f, .5f, .5f).Grow(-.004f);
#if DEBUG
    public void Slide4Test(int n) { paper.Four = true; paper.Clock = n * Paper.Stay + 1.4f; }
#endif

    /// <summary>The picture itself: slides that take turns, and a line of news that runs below them.</summary>
    sealed partial class Paper : Control
    {
        public const float Stay = 8; public float Clock, Hour; public bool Four; readonly Random dice = new(7); float t;
        CityState.Facts f = null!; RegionInfo place = null!; readonly List<Action> slides = []; string[] line = []; Color ink; Story?[] four = []; readonly HcPyramid pyramid = new() { ProcessMode = ProcessModeEnum.Disabled, Black = false };
        static Font Head => Ui.Title; const string Order = "Every Color in its place";
#if DEBUG
        public int Count4Test => slides.Count;
#endif
        public Paper() { MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; this.Add(pyramid).Visible = false; }
        public void Step(float dt) { Clock += dt; pyramid.Clock += dt; pyramid.Visible = false; if (f == null) return; QueueRedraw(); }

        public void Learn(RegionInfo info, CityState.Facts facts)
        {
            (f, place) = (facts, info); ink = f.Rebels ? Hc.Live : f.Tint; var all = f.Program; slides.Clear(); four = [.. f.Channels]; string[] said = [.. all.Select(s => s.Headline)]; var words = f.News.Where(n => !said.Contains(n) && (f.Rebels || !n.StartsWith(Order))).ToList();   // the pyramid of the Colors says that one already
            line = [.. (f.News.Count > 0 ? f.News : [$"Another day of order in {info.Name}"]).Append($"{info.Name}, {Lore.Of(info.World).Name}")]; Footage.Cast(all.Concat(four.OfType<Story>())); foreach (var s in all.Concat(four.OfType<Story>())) HcSmall.Take(HcSmall.Of(s));
            string ruler = f.House is { } h ? "House " + Lore.Of(h).Name : "The House of this city"; Action Tell(int n) => () => Story(all[n]); Action Word(int n) => () => Slogan(words[n % words.Count]);
            if (f.Rebels) { slides.Add(Helm); if (all.Count > 0) slides.Add(Tell(0)); slides.Add(() => Plain("rising", $"{info.Name} is free", "Nobody digs for others today.")); if (all.Count > 1) slides.Add(Tell(1)); slides.Add(Helm); if (all.Count > 2) slides.Add(Tell(2)); if (words.Count > 2) slides.Add(Word(words.Count - 1)); }
            else if (f.Signal == Signal.Black) slides.Add(() => Address("", ""));
            else
            {
                warning = f.War != null ? slides.Count : -1; if (f.War != null) slides.Add(() => Warning("Stay inside", "There was fighting in this city. Wait for the Grays.")); if (all.Count > 0) slides.Add(Tell(0)); slides.Add(() => Plain(f.House?.ToString().ToLowerInvariant() ?? "", ruler, f.House == null ? "It watches over your work." : f.Signal == Signal.Bought ? "brings you this program." : "keeps the peace here.")); if (all.Count > 1) slides.Add(Tell(1));
                slides.Add(() => Address("The daily address", "The Sovereign speaks to every world at the same hour.")); if (all.Count > 2) slides.Add(Tell(2)); if (f.Mood >= Obedience.Striking) warning = slides.Count; if (f.Mood >= Obedience.Striking) slides.Add(() => Warning("Go back to work", "The shops open again when the shift begins.")); else if (info.Helium > 0) slides.Add(() => Plain("laurel", "The Laurel", "Dig more than the others, and the feast is yours.")); slides.Add(Colors14); if (words.Count > 0) slides.Add(Word(0)); if (all.Count > 3) slides.Add(Tell(3)); if (words.Count > 1) slides.Add(Word(1));
            }
        }

        public bool Broken => f is { Rebels: false } && f.Signal != Signal.Black && (f.Anger > .4f && Clock % 23 > 23 - 1.8f * f.Anger || f.Signal == Signal.Stolen && Clock % 17 > 12);
        public bool Warns => f is { Rebels: false } && f.Signal != Signal.Black && slides.Count > 0 && (int)(Clock % (Stay * slides.Count) / Stay) == warning; int warning = -1;
        public override void _Draw()
        {
            if (f == null) return; float at = Clock % (Stay * slides.Count); int n = (int)(at / Stay); t = at % Stay;
            // Where the Rising is strong, it breaks into the program for a moment.
            bool stolen = Broken; if (stolen) { Helm(); Noise(26, 1); } else { slides[n](); if (t < .30f) Noise((int)(60 * (1 - t / .30f)), 1.6f); Ticker(); if (f.Rebels && dice.NextDouble() < .35) Noise(9, .5f); }
            // The rays of a slide reach below its picture, so the sides of the holoCan come last.
            if (Four) for (int i = 0; i < 4; i++) Side(i); else DrawRect(new(0, High, Wide, High), Colors.Black);
        }

        // ---- pieces of a picture

        void Rect(float x, float y, float w, float h, Color c) => DrawRect(new(x, y, w, h), c);
        void Words(Font font, string text, float x, float y, int size, Color c, float wide = -1, HorizontalAlignment how = HorizontalAlignment.Left) => DrawString(font, new(x, y), text, how, wide, size, c);
        /// <summary>Text in lines, as large as fits into the space. Hang is its place in what is left: 0 at the top, 1 at the bottom. Returns how high it came out.</summary>
        float Fill(Font font, string text, Rect2 into, int size, Color c, HorizontalAlignment how = HorizontalAlignment.Left, float hang = .5f) { var s = Fits(font, text, into.Size, ref size); float wide = Even(font, text, into.Size.X, size); DrawMultilineString(font, into.Position + new Vector2(how == HorizontalAlignment.Center ? (into.Size.X - wide) / 2 : 0, (into.Size.Y - s) * hang + font.GetAscent(size)), text, how, wide, size, -1, c); return s; }
        /// <summary>The narrowest width at which the text takes no more lines, so that no word stands alone in the last one.</summary>
        float Even(Font font, string text, float room, int size)
        {
            if (even.TryGetValue((text, size, room), out float w)) return w; if (even.Count > 200) even.Clear(); float High(float x) => font.GetMultilineStringSize(text, HorizontalAlignment.Left, x, size).Y; float now = High(room), word = text.Split(' ').Max(x => font.GetStringSize(x, fontSize: size).X) + 2; w = room; if (now > font.GetHeight(size) * 1.5f) while (w > room * .4f && w - 16 >= word && High(w - 16) <= now + 1) w -= 16; return even[(text, size, room)] = w;
        }
        readonly Dictionary<(string, int, float), float> even = [];
        static float Fits(Font font, string text, Vector2 room, ref int size) { Vector2 s; while ((s = font.GetMultilineStringSize(text, HorizontalAlignment.Left, room.X, size)).Y > room.Y && size > 20) size -= 3; return s.Y; }
        void Ticks(float x, float y, float w, Color c) { for (float i = 0; i < w; i += 11) Rect(x + i, y, 3, 14, c); }
        void Shade(Rect2 r, float top, float foot) { Color a = new(0, 0, 0, top), b = new(0, 0, 0, foot); DrawPolygon([r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y)], [a, a, b, b]); }
        void Ticker()
        {
            float y = High - Foot; const int size = 38; Rect(0, y, Wide, Foot, f.Rebels ? new("1b0405") : Ui.Onyx); float Step(string s) => Ui.Medium.GetStringSize(s, fontSize: size).X + 92; float wide = line.Sum(Step), x = 150 - Clock * 90 % wide;
            for (int i = 0; x < Wide; i++) { string s = line[i % line.Length]; float step = Step(s); if (x + step > 0) { Words(Ui.Medium, s, x + 46, y + 50, size, Ui.Text); DrawColoredPolygon([new(x + 8, y + 47), new(x + 19, y + 25), new(x + 30, y + 47)], f.Rebels ? Hc.Live : new(1, 1, 1, .5f)); } x += step; }
            Rect(0, y, 142, Foot, f.Rebels ? Hc.Live : ink); int h = (int)Hour, m = (int)(Hour % 1 * 60); Words(Ui.CondBold, $"{h:00}:{m:00}", 0, y + 52, 46, ink.Luminance > .3f && !f.Rebels ? Ui.Onyx : Colors.White, 142, HorizontalAlignment.Center);
        }
        /// <summary>The footage of a story on a part of the picture, with a slow move of the camera. False while there is none.</summary>
        bool Film(Story s, Rect2 on, float time, Color? tint = null)
        {
            if (HcSmall.Take(HcSmall.Of(s)) is not { } p) return false; var (view, _) = Move.Of(s.Footage, s.Channel, s.Turn + s.Headline.Length).At(time, s.Turn); var size = p.GetSize(); float w = size.X / view.Z, h = w * on.Size.Y / on.Size.X; DrawTextureRectRegion(p, on, new(new Vector2(Math.Clamp(view.X * size.X - w / 2, 0, size.X - w), Math.Clamp(view.Y * size.Y - h / 2, 0, size.Y - h)), new(w, h)), tint ?? Colors.White); return true;
        }

        // ---- slides

        /// <summary>A story: its footage, whoever tells it, and the headline on silver, as large as it can be read from across a square. Where the city is free, it is written by hand on black tape.</summary>
        void Story(Story s)
        {
            var all = new Rect2(0, 0, Wide, High - Foot); Rect(0, 0, Wide, High, new("060607")); if (!Film(s, all, t, f.Rebels ? new Color(1, .52f, .46f) : null)) HcSign.Paint(this, s.Channel, new(Wide * .62f, 150), 84, new(1, 1, 1, .5f)); Shade(new(0, 0, Wide, 130), .6f, 0); Shade(new(0, High - Foot - 230, Wide, 230), 0, .7f);
            string at = Hc.Place(s), live = f.Rebels ? "Unknown sender" : "Live"; float lw = Ui.Bold.GetStringSize(live, fontSize: 30).X + 28; Rect(30, 28, lw, 46, Hc.Live); Words(Ui.Bold, live, 44, 61, 30, Colors.White); Words(Ui.Medium, at, 30 + lw + 18, 61, 32, Colors.White); HcSign.Paint(this, s.Channel, new(Wide - 116, 66), 36, Colors.White, 1, Clock + 1, true);
            float foot = High - Foot, come = MapGeo.Smooth(.25f, .7f, t); string who = s.Speaker == "table" ? HcPresenter.Table[1] : f.Rebels ? "helm" : s.Speaker; float x = 40; if (HcPresenter.Exists(who) && who != "throne") { x = 318; if (HcPresenter.Presenter(who, 700) is { } bust) { float bw = who == "helm" ? 356 : 404, bh = bw / HcPresenter.Aspect; HcPresenter.Paint(this, bust, new(162 - bw / 2 + 2 * MathF.Sin(Clock * .8f), foot + 6 - bh + HcPresenter.Level(who, bh) + 2.5f * MathF.Sin(Clock * 1.6f), bw, bh), new(1, 1, 1, come)); } }
            float w = Wide - x - 34; int size = f.Rebels ? 74 : 56; var font = f.Rebels ? Hc.Hand : Head; float high = Fits(font, s.Headline, new(w - 56, f.Rebels ? 150 : 136), ref size); var speaker = Broadcast.Who(s.Speaker); var plate = new Rect2(x, foot - 24 - high - 36, w * come, high + 36);
            if (f.Rebels) { DrawColoredPolygon([plate.Position + new Vector2(-6, 5), plate.Position + new Vector2(plate.Size.X, -4), plate.End + new Vector2(5, -3), plate.Position + new Vector2(3, plate.Size.Y + 5)], new(.03f, .02f, .02f, .94f)); if (come > .9f) { Fill(font, s.Headline, new(x + 28, plate.Position.Y + 14, w - 56, high), size, new("f4f2ec"), hang: 0); HcSign.Slash(this, new(x + 28, plate.End.Y - 8), new(x + 28 + (w - 56) * .7f, plate.End.Y - 4), MapGeo.Smooth(.8f, 1.2f, t), Hc.Live, 9); } return; }
            DrawRect(plate, Ui.Silver); if (come > .9f) Fill(font, s.Headline, new(x + 28, plate.Position.Y + 18, w - 56, high), size, Ui.Onyx, hang: 0);
            if (x > 100 && come > .5f) { var hue = Color.FromHtml(speaker.Color).Darkened(.28f); float nw = Ui.Semi.GetStringSize(speaker.Name, fontSize: 26).X + 36; Rect(x, plate.Position.Y - 40, nw, 40, hue); Words(Ui.Semi, speaker.Name, x + 18, plate.Position.Y - 11, 26, Colors.White); }
        }

        /// <summary>A great sign and two lines of words on black: who rules, the feast for the best miners, or a free city.</summary>
        void Plain(string sign, string head, string words)
        {
            Rect(0, 0, Wide, High, f.Rebels ? new("160304") : new("08090b")); var mid = new Vector2(212, 218); var tone = f.Rebels ? Hc.Live : sign == "laurel" ? Ui.Silver : ink;
            for (int i = 0; i < 22; i++) { float a = i * MathF.Tau / 22 + Clock * .03f; DrawColoredPolygon([mid + Vector2.FromAngle(a) * 176, mid + Vector2.FromAngle(a + .10f) * 900, mid + Vector2.FromAngle(a - .10f) * 900], new(tone, .055f)); } DrawArc(mid, 172, 0, MathF.Tau, 90, new(tone, .9f), 4, true); DrawArc(mid, 160, 0, MathF.Tau, 90, new(tone, .4f), 2, true);
            var pic = sign switch { "" => Ui.Icon("minor"), "laurel" => Ui.Icon("standing"), "rising" => Ui.Mark("rising"), _ => Ui.Crest(sign) }; float s = sign is "" or "laurel" ? 200 : sign == "rising" ? 264 : 262; DrawTextureRect(pic, new(mid - new Vector2(s, s) / 2, new(s, s)), false, sign is "" or "laurel" or "rising" ? tone : Colors.White);
            Fill(Head, head, new(436, 34, 556, 190), 78, Ui.Text, hang: 1); Ticks(438, 240, 540 * MapGeo.Smooth(.2f, .9f, t), new(1, 1, 1, .55f)); Fill(Ui.Medium, words, new(438, 272, 552, 150), 42, Ui.Silver, hang: 0);
        }

        /// <summary>The pyramid on black, as every world sees it at the same hour. With nothing to say it stands alone: that is what black screens look like.</summary>
        void Address(string head, string words)
        {
            Rect(0, 0, Wide, High, Colors.Black); bool alone = head == ""; pyramid.Position = new(alone ? 0 : -258, alone ? 20 : -6); pyramid.Size = new(alone ? Wide : 1024, High - Foot); pyramid.Scale1 = alone ? 1.1f : .77f; pyramid.Visible = true; pyramid.QueueRedraw(); if (alone) return;   // the lines beside the ring end on the screen and before the words
            Fill(Head, head, new(520, 40, 470, 170), 64, Ui.Text, hang: 1); Ticks(522, 228, 452 * MapGeo.Smooth(.2f, .9f, t), new(1, 1, 1, .55f)); Fill(Ui.SerifItalic, words, new(522, 262, 468, 160), 38, Ui.Silver, hang: 0);
        }

        /// <summary>The pyramid of the fourteen Colors. In the whole city this is the only picture in which all of them stand side by side.</summary>
        void Colors14()
        {
            Rect(0, 0, Wide, High, new("08090b")); string[][] rows = [["gold"], ["silver", "white", "copper"], ["blue", "yellow", "green", "violet", "orange"], ["gray"], ["brown", "obsidian", "pink"], ["red"]]; const float top = 24, high = 392, half = 226, x0 = 262; float grown = MapGeo.Smooth(.2f, 1.6f, t) * rows.Length;
            for (int r = 0; r < rows.Length; r++)
            {
                if (r > grown) break; float a = r / 6f, b = (r + 1) / 6f - .012f, y0 = top + high * a, y1 = top + high * b, w0 = half * a, w1 = half * b; int n = rows[r].Length; float alpha = Math.Clamp(grown - r, 0, 1);
                for (int i = 0; i < n; i++)
                {
                    float u0 = i / (float)n, u1 = (i + 1) / (float)n; float X(float u, float w) => x0 - w + 2 * w * u; var tone = Tone(rows[r][i]) with { A = alpha }; const float g = 2.5f; Vector2[] p = r == 0 ? [new(x0, y0), new(X(1, w1), y1), new(X(0, w1), y1)] : [new(X(u0, w0) + g, y0), new(X(u1, w0) - g, y0), new(X(u1, w1) - g, y1), new(X(u0, w1) + g, y1)]; DrawColoredPolygon(p, tone);
                    float s = r == 0 ? 28 : MathF.Min(42, .58f * (w0 + w1) / n); var m = new Vector2((X((u0 + u1) / 2, w0) + X((u0 + u1) / 2, w1)) / 2, r == 0 ? y1 - 21 : (y0 + y1) / 2); DrawTextureRect(Ui.Icon(rows[r][i]), new(m - new Vector2(s, s) / 2, new(s, s)), false, (tone.Luminance > .22f ? Ui.Onyx : Colors.White) with { A = alpha });
                }
            }
            Fill(Head, Order, new(536, 60, 460, 260), 70, Ui.Text, hang: .5f); Ticks(538, 340, 440 * MapGeo.Smooth(.2f, .9f, t), new(1, 1, 1, .55f));
        }
        static Color Tone(string c) => c switch { "gold" => Ui.Of(Caste.Gold), "silver" => Ui.Of(Caste.Silver), "copper" => Ui.Of(Caste.Copper), "blue" => Ui.Of(Caste.Blue), "gray" => Ui.Of(Caste.Gray), "red" => Ui.Of(Caste.Red), "white" => new("f2f0ea"), "yellow" => new("dcc64a"), "green" => new("4fae78"), "violet" => new("9a6bd8"), "orange" => new("e8842c"), "brown" => new("8a6242"), "obsidian" => new("3c3f48"), _ => new("f08cb4") };

        /// <summary>One sentence and nothing else, black on silver, under the point of a pyramid that fills the whole screen.</summary>
        void Slogan(string words)
        {
            var (ground, letters) = f.Rebels ? (new Color("160304"), Hc.Live) : (Ui.Silver, Ui.Onyx); Rect(0, 0, Wide, High, ground); float g = MapGeo.Smooth(0, .8f, t); DrawColoredPolygon([new(Wide / 2, 18), new(Wide / 2 + 760 * g, 18 + 640 * g), new(Wide / 2 - 760 * g, 18 + 640 * g)], f.Rebels ? new(.23f, .02f, .03f) : new(1, 1, 1, .42f)); if (!f.Rebels) HcSign.Paint(this, Channel.Society, new(Wide / 2, 96), 40, Ui.Onyx, Math.Clamp(t / .8f, 0, 1));
            Fill(f.Rebels ? Hc.Hand : Head, words.TrimEnd('.'), new(70, f.Rebels ? 40 : 158, Wide - 140, f.Rebels ? 370 : 250), f.Rebels ? 130 : 84, f.Rebels ? new("f4f2ec") : letters, HorizontalAlignment.Center);
        }

        void Warning(string head, string words)
        {
            bool on = Clock % 1.2f < .8f; Rect(0, 0, Wide, High, new("0b0304")); var c = on ? Hc.Live : Hc.Live.Darkened(.45f); for (int e = 0; e < 2; e++) { float y = e * (High - Foot - 40); for (int i = -1; i < 14; i++) { float x = i * 84 + (e == 0 ? 1 : -1) * Clock * 30 % 84; DrawColoredPolygon([new(x, y), new(x + 42, y), new(x + 14, y + 40), new(x - 28, y + 40)], c); } }
            Fill(Head, head, new(60, 60, Wide - 120, 180), 112, Colors.White, HorizontalAlignment.Center); Fill(Ui.Medium, words, new(110, 246, Wide - 220, 130), 46, new("ffb9ad"), HorizontalAlignment.Center);
        }

        /// <summary>The voice under the helm, in a disturbed picture.</summary>
        void Helm()
        {
            float beat = .82f + .18f * MathF.Sin(Clock * 6), jump = dice.NextDouble() < .3 ? dice.Next(-26, 26) : 0; Rect(0, 0, Wide, High, new("120204")); var mid = new Vector2(Wide / 2, 250); for (int i = 0; i < 18; i++) { float a = i * MathF.Tau / 18 + Clock * .05f; DrawColoredPolygon([mid + Vector2.FromAngle(a) * 150, mid + Vector2.FromAngle(a + .12f) * 900, mid + Vector2.FromAngle(a - .12f) * 900], new(Hc.Live, .11f * beat)); }
            if (HcPresenter.Presenter("helm", 700) is { } helm) { const float w = 560; float h = w / HcPresenter.Aspect; HcPresenter.Paint(this, helm, new(mid.X - w / 2 + jump * .4f + 9, High - h + 10, w, h), new(1, .1f, .1f, .35f)); HcPresenter.Paint(this, helm, new(mid.X - w / 2 + jump, High - h + 10, w, h), new(1.7f * beat, 1.35f * beat, 1.3f * beat)); } Noise(30, 1);
        }
        void Noise(int lines, float strong) { for (int i = 0; i < lines; i++) { float y = dice.Next((int)High), h = dice.Next(2, 12), g = (float)dice.NextDouble(); Rect(dice.Next(3) == 0 ? dice.Next((int)Wide) : 0, y, Wide, h, f.Rebels || f.Anger > .4f && strong == 1 ? new Color(g, g * .45f, g * .45f, strong * .28f) : new Color(g, g, g, strong * .28f)); } }

        // ---- the four sides of a holoCan

        /// <summary>One channel in 512 x 256: the footage of its heaviest story, its sign, and the headline.</summary>
        void Side(int i)
        {
            var r = new Rect2(i % 2 * 512, High + i / 2 * 256, 512, 256); DrawRect(r, new("050506")); var o = r.Position; bool black = f.Signal == Signal.Black, stolen = f.Rebels || i == 3 && f.Anger > .4f && Clock % 11 > 8; var c = (Channel)i; float time = Clock + i * 3.1f; if (black || i >= four.Length || four[i] is not { } s) { HcSign.Paint(this, Channel.Society, o + new Vector2(256, 124), 62, Ui.Silver); return; }
            c = s.Channel;
            if (stolen && Clock % 9 > 5) { DrawRect(r, new("1a0304")); if (HcPresenter.Presenter("helm", 700) is { } helm) { HcPresenter.Paint(this, helm, new(o.X + 86, o.Y + 6, 340, 340 / HcPresenter.Aspect), new(1.6f, 1.2f, 1.2f), .34f); DrawRect(new(o.X, r.End.Y, 512, 80), Colors.Black); } return; }
            if (i == 0 && Clock % 24 > 15) { HcSign.Paint(this, Channel.Society, o + new Vector2(256, 96), 58, Ui.Silver); DrawString(Head, o + new Vector2(0, 216), "The daily address", HorizontalAlignment.Center, 512, 34, Ui.Text); return; }
            if (!Film(s, r, time)) HcSign.Paint(this, c, o + new Vector2(256, 86), 48, new(1, 1, 1, .5f)); int size = 34; float h = Fits(Head, s.Headline, new(470, 84), ref size); DrawRect(new(o.X, r.End.Y - h - 30, 512, h + 30), c == Channel.Net ? new(.03f, .02f, .02f, .94f) : Ui.Silver); Fill(Head, s.Headline, new(o.X + 20, r.End.Y - h - 17, 472, h), size, c == Channel.Net ? Ui.Text : Ui.Onyx, hang: 0); HcSign.Paint(this, c, o + new Vector2(436, 42), 24, Colors.White, 1, Clock + 1, true); float beat = 1 - Clock % 1.3f; DrawCircle(o + new Vector2(32, 34), 11, Hc.Live with { A = .5f + .5f * Math.Max(0, beat) }, true, -1, true);
        }
    }
}
