using System.Text.RegularExpressions;
using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The news of the match on the screens of a city. One picture is painted a few times in a second, and every screen shows it, so their number costs nothing.
/// The texture reaches the materials "screen", "wall" and "built" of CityParts as "news". See town_news.gdshaderinc.
/// </summary>
public sealed partial class CityScreens : SubViewport
{
    const float Wide = 1024, High = 512, Foot = 76; readonly bool low; readonly Paper paper; float since;
    public CityScreens() : this(false) { }
    public CityScreens(bool low)
    {
        this.low = low; Size = low ? new(512, 256) : new(1024, 512); Size2DOverride = new((int)Wide, (int)High); Size2DOverrideStretch = true; Disable3D = true; HandleInputLocally = false; RenderTargetUpdateMode = UpdateMode.Once; paper = this.Add(new Paper()); paper.Size = new(Wide, High);
    }
    public override void _Ready() { var picture = GetTexture(); foreach (var name in new[] { "screen", "wall", "built" }) CityParts.Look(name).SetShaderParameter("news", picture); }
    public override void _Process(double delta) { since += (float)delta; if (since < (low ? .22f : .08f)) return; paper.Clock += since; since = 0; paper.QueueRedraw(); RenderTargetUpdateMode = UpdateMode.Once; }
    /// <summary>The hour of the city, for the clock in the corner.</summary>
    public float Hour { set => paper.Hour = value; }
    public void Show(RegionInfo place, CityState.Facts f) => paper.Learn(place, f);
    public static Node3D Cube(float side, float high) => CitySigns.Cube(side, high);
#if DEBUG
    public void Slide4Test(int n) => paper.Clock = n * Paper.Stay + 1;
#endif

    [GeneratedRegex(@"\b[Yy]ou(rs?)?\b|\bInformants\b")] private static partial Regex Private();
    /// <summary>What everybody may know, the latest first and events of this world before others. News that speaks to the player is not for the street.</summary>
    public static List<string> Headlines(PlayerView v, int region)
    {
        var world = Lore.Regions[region].World; return [.. v.Me.News.Where(n => n.Turn >= v.Turn - 5 && !Private().IsMatch(n.Text)).Reverse().OrderBy(n => n.Region == region ? 0 : n.Turn < v.Turn - 1 ? 2 : n.Region >= 0 && Lore.Regions[n.Region].World == world ? 0 : 1).Select(n => n.Text.Split(". ")[0].TrimEnd('.') + ".").Where(t => t.Length < 120).Distinct().Take(8)];
    }

    /// <summary>The picture itself: slides that take turns, and a line of news that runs below them.</summary>
    sealed partial class Paper : Control
    {
        public const float Stay = 8; public float Clock, Hour; readonly Random dice = new(7);
        CityState.Facts f = null!; RegionInfo place = null!; List<string> news = []; readonly List<Action> slides = []; string line = ""; Color ground, deep, mid, ink;
        static Font Head => Ui.Title; static Font Body => Ui.Semi;

        public void Learn(RegionInfo info, CityState.Facts facts)
        {
            (f, place) = (facts, info); var c = f.Rebels ? Ui.RebelRed : f.Tint; ink = c.Lightened(.12f); ground = new Color("060a14").Lerp(c, .13f); deep = new Color("060a14").Lerp(c, .07f); mid = new Color("0a0f1c").Lerp(c, .36f);
            news = f.News.Count > 0 ? [.. f.News] : [$"Another day of order in {info.Name}."]; line = string.Join("     +     ", news.Append($"{info.Name}, {Lore.Of(info.World).Name}")); slides.Clear();
            string ruler = f.House is { } h ? "House " + Lore.Of(h).Name : "The House of this city";
            if (f.Rebels) slides.AddRange([Helmet, () => Speaker(0), Helmet, () => Big("rising", $"{info.Name} is free", "Nobody digs for others today."), () => Speaker(1)]);
            else
            {
                if (f.War != null) slides.Add(() => Warning("Stay inside", "There was fighting in this city. Wait for the Grays."));
                slides.Add(() => Speaker(0)); slides.Add(() => Big(f.House?.ToString().ToLowerInvariant() ?? "", ruler, f.House == null ? "It watches over your work." : "keeps the peace here.")); if (news.Count > 1) slides.Add(() => Speaker(1));
                if (f.Mood >= Obedience.Striking) slides.Add(() => Warning("Go back to work", "The shops open again when the shift begins."));
                else if (info.Helium > 0) slides.Add(() => Big("society", "The Laurel", "Dig more than the others, and the feast is yours."));
                slides.Add(() => Big("society", "The Society", "Every Color in its place.")); if (news.Count > 2) slides.Add(() => Speaker(2));
            }
        }

        public override void _Draw()
        {
            if (f == null) return; float at = Clock % (Stay * slides.Count); int n = (int)(at / Stay); float t = at % Stay;
            // Where the Rising is strong, it breaks into the program for a moment.
            bool stolen = !f.Rebels && f.Anger > .4f && Clock % 23 > 23 - 1.6f * f.Anger; if (stolen) { Helmet(); return; }
            slides[n](); if (t < .35f) { float x = Wide * (t / .35f); Rect(x, 0, Wide - x, High - Foot, ink); } Ticker(); if (f.Rebels && dice.NextDouble() < .35) Noise(9, .5f);
        }

        // ---- pieces of a picture

        void Rect(float x, float y, float w, float h, Color c) => DrawRect(new(x, y, w, h), c);
        void Words(Font font, string text, float x, float y, float wide, int size, Color c, HorizontalAlignment how = HorizontalAlignment.Left) => DrawString(font, new(x, y), text, how, wide, size, c);
        /// <summary>Text in lines, as large as fits into the space. Hang is its place in what is left: 0 at the top, 1 at the bottom.</summary>
        void Fill(Font font, string text, Rect2 into, int size, Color c, HorizontalAlignment how = HorizontalAlignment.Left, float hang = .5f)
        {
            Vector2 s; while ((s = font.GetMultilineStringSize(text, how, into.Size.X, size)).Y > into.Size.Y && size > 20) size -= 4; DrawMultilineString(font, into.Position + new Vector2(0, (into.Size.Y - s.Y) * hang + font.GetAscent(size)), text, how, into.Size.X, size, -1, c);
        }
        void Ticker()
        {
            float y = High - Foot; Rect(0, y, Wide, Foot, ink); float wide = Body.GetStringSize(line, HorizontalAlignment.Left, -1, 40).X + 260, x = Wide - Clock * 95 % wide; var dark = new Color("0a0d14"); for (; x < Wide; x += wide) DrawString(Body, new(x, y + 52), line, HorizontalAlignment.Left, -1, 40, dark); if (x - wide > 0) DrawString(Body, new(x - 2 * wide, y + 52), line, HorizontalAlignment.Left, -1, 40, dark);
            Rect(0, y, 128, Foot, deep); int h = (int)Hour, m = (int)(Hour % 1 * 60); Words(Ui.CondBold, $"{h:00}:{m:00}", 0, y + 53, 128, 44, Ui.Text, HorizontalAlignment.Center);
        }
        void Sign(string name, float x, float y, float size, Color c) => DrawTextureRect(Ui.Mark(name), new(x - size / 2, y - size / 2, size, size), false, c);

        // ---- slides

        /// <summary>Somebody reads the news: a dark figure in front of a turning ring, and the words beside it.</summary>
        void Speaker(int n)
        {
            Rect(0, 0, Wide, High, ground); Rect(0, 0, 372, High, deep); Vector2 o = new(186, 214); DrawCircle(o, 158, mid); for (int i = 0; i < 6; i++) DrawArc(o, 172, i * MathF.Tau / 6 + Clock * .25f, i * MathF.Tau / 6 + Clock * .25f + .7f, 12, ink with { A = .7f }, 6);
            // Words come in bursts: the head nods and the bars below move, then both rest.
            float says = MathF.Max(0, MathF.Sin(Clock * 1.7f) + .75f), nod = MathF.Sin(Clock * 5.3f) * 2.4f * says; var dark = new Color("04060c"); var c = o + new Vector2(MathF.Sin(Clock * .8f) * 4, nod); var rim = ink with { A = .85f };
            if (f.Rebels) { Bust(new(o.X, 0), dark, rim); Sign("rising", c.X, c.Y - 24, 206, dark); }
            else { Bust(new(o.X, 0), dark, rim); foreach (var (grow, tone) in new[] { (4f, rim), (0f, dark) }) { DrawColoredPolygon(Oval(c + new Vector2(0, -30), 44 + grow, 58 + grow), tone); DrawColoredPolygon(Oval(c + new Vector2(4, -80), 47 + grow, 34 + grow), tone); DrawColoredPolygon(Oval(c + new Vector2(20, -118), 21 + grow, 18 + grow), tone); } Rect(c.X - 20, c.Y + 8, 40, 60, dark); }
            for (int i = 0; i < 11; i++) { float h = 5 + 34 * says * MathF.Abs(MathF.Sin(Clock * (6 + i % 4) + i * 1.9f)); Rect(186 - 88 + i * 16, High - Foot - 34 - h / 2, 9, h, ink); }
            Rect(412, 48, 60, 8, ink); Words(Ui.CondBold, f.Rebels ? "Free " + place.Name : place.Name, 412, 100, 560, 38, ink); Fill(Body, news[n % news.Count], new(412, 118, 576, 300), 58, Ui.Text);
        }
        void Bust(Vector2 o, Color dark, Color rim)
        {
            Vector2[] p = [new(-30, 262), new(30, 262), new(44, 288), new(104, 312), new(128, 350), new(136, 437), new(-136, 437), new(-128, 350), new(-104, 312), new(-44, 288)]; var q = p.Select(x => x + o).ToArray(); DrawColoredPolygon(q, dark); DrawPolyline(q[6..].Concat(q[..6]).ToArray(), rim, 5);
        }
        static Vector2[] Oval(Vector2 o, float a, float b) => [.. Enumerable.Range(0, 28).Select(i => o + new Vector2(MathF.Cos(i * MathF.Tau / 28) * a, MathF.Sin(i * MathF.Tau / 28) * b))];

        /// <summary>A great sign with two lines of words, on stripes that wander.</summary>
        void Big(string sign, string head, string words)
        {
            Rect(0, 0, Wide, High, deep); for (int i = -2; i < 9; i++) { float x = i * 170 + Clock * 14 % 170; DrawColoredPolygon([new(x, 0), new(x + 80, 0), new(x - 60, High), new(x - 140, High)], ground); }
            var gold = new Color("f0c050"); if (sign == "society") Sign(sign, 214, 216, 330, gold); else if (sign == "rising") Sign(sign, 214, 216, 350, ink); else if (sign == "") DrawTextureRect(Ui.Icon("minor"), new(74, 76, 280, 280), false, ink); else DrawTextureRect(Ui.Crest(sign), new(44, 46, 340, 340), false);
            Fill(Head, head, new(420, 40, 580, 180), 84, sign == "society" ? gold : ink, hang: 1); Fill(Body, words, new(422, 232, 570, 150), 48, Ui.Text, hang: 0);
        }
        void Warning(string head, string words)
        {
            var c = f.War != null ? new Color("ff4a3a") : new Color("ffb02e"); bool on = Clock % 1.2f < .8f; Rect(0, 0, Wide, High, new("0c0a0c")); for (int e = 0; e < 2; e++) for (int i = -1; i < 14; i++) { float x = i * 84 + (e == 0 ? 1 : -1) * Clock * 30 % 84, y = e * (High - Foot - 44); DrawColoredPolygon([new(x, y), new(x + 42, y), new(x + 14, y + 44), new(x - 28, y + 44)], on ? c : c.Darkened(.45f)); }
            Fill(Head, head, new(60, 66, Wide - 120, 170), 118, c, HorizontalAlignment.Center); Fill(Body, words, new(110, 236, Wide - 220, 130), 48, Ui.Text, HorizontalAlignment.Center);
        }
        /// <summary>The helmet of the Rising in a disturbed picture.</summary>
        void Helmet()
        {
            var red = new Color("ff2a2a"); float beat = .75f + .25f * MathF.Sin(Clock * 6), jump = dice.NextDouble() < .3 ? dice.Next(-26, 26) : 0; Rect(0, 0, Wide, High, new("120204")); DrawCircle(new(Wide / 2, High / 2), 232, new("3a060a")); Sign("rising", Wide / 2 + jump * .4f + 7, High / 2, 430, red with { A = .25f }); Sign("rising", Wide / 2 + jump, High / 2, 430, red.Darkened(1 - beat)); Noise(34, 1);
        }
        void Noise(int lines, float strong) { for (int i = 0; i < lines; i++) { float y = dice.Next((int)High), h = dice.Next(2, 12), g = (float)dice.NextDouble(); Rect(dice.Next(3) == 0 ? dice.Next((int)Wide) : 0, y, Wide, h, new Color(g, g * .55f, g * .55f, strong * .28f)); } }
    }
}
