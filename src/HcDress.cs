using Godot;
using RedRising.Rules;
using Signal = RedRising.Rules.Signal;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What each channel lays over its pictures: columns for the Society, the sight of a helmet camera for the Legions, the score of a duel for the Circuit, and the marks of a pirate for the holoNet.</summary>
public partial class HcDress : Control
{
    const float High = HcFace.High; readonly Channel channel; Story? s; HcFacts facts = null!; int seed; float clock; Board? board;
    /// <summary>Where a point of the picture is on the screen now.</summary>
    public Func<Vector2, Vector2> On = p => p;
    public HcDress() : this(Channel.Society) { }
    public HcDress(Channel c) { channel = c; MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
    public void Show(Story s, HcFacts facts, int seed)
    {
        (this.s, this.facts, this.seed) = (s, facts, seed); board?.QueueFree(); board = null; if (channel == Channel.Circuit && Board.Of(s, facts) is { } b && (s.Speaker != "table" || b.Fought)) { board = this.Add(b); board.Position = new(Size.X - 28 - b.Size.X, facts.Signal == Signal.Bought ? 156 : 112); } QueueRedraw();
    }
    public void Step(float delta) { clock += delta; if (channel is Channel.Legions or Channel.Net) QueueRedraw(); }

    public override void _Draw()
    {
        // Every picture is a little darker above and below, where the words are.
        void Shade(float y, float h, float from, float to) => DrawPolygon([new(0, y), new(Size.X, y), new(Size.X, y + h), new(0, y + h)], [new(0, 0, 0, from), new(0, 0, 0, from), new(0, 0, 0, to), new(0, 0, 0, to)]);
        Shade(0, 120, channel == Channel.Society ? .62f : .48f, 0); Shade(300, 292, 0, .66f); if (s == null) return;
        switch (channel) { case Channel.Society: Columns(); break; case Channel.Legions: Sight(); break; case Channel.Circuit: Gold(); break; default: Pirate(); break; }
    }

    /// <summary>Two fluted columns and what they carry, in thin lines.</summary>
    void Columns()
    {
        var c = new Color(1, 1, 1, .40f); DrawLine(new(14, 14.5f), new(Size.X - 14, 14.5f), c, 1); DrawLine(new(14, 18.5f), new(Size.X - 14, 18.5f), new(c, .22f), 1);
        for (int side = 0; side < 2; side++)
        {
            float X(float x) => side == 0 ? x : Size.X - x; for (int i = 0; i < 4; i++) DrawRect(new(X(16.5f + i * 5) - 1.5f, 34, 3, 542), new(c, i is 0 or 3 ? .20f : .10f));   // Wide and weak: the glass would pull a thin line apart into its colors.
            DrawLine(new(X(12), 30.5f), new(X(36), 30.5f), c, 1); DrawLine(new(X(10), 26.5f), new(X(38), 26.5f), c, 1); DrawLine(new(X(14), 14.5f), new(X(14), 26), c, 1);
        }
    }

    /// <summary>A helmet camera: brackets, a compass that sways with the head, the coordinates of the place, and a clock.</summary>
    void Sight()
    {
        var c = new Color(1, 1, 1, .62f); var low = new Color(1, 1, 1, .28f); float w = Size.X, foot = 430;
        foreach (int sx in new[] { 0, 1 }) foreach (int sy in new[] { 0, 1 }) { float x = sx == 0 ? 18 : w - 18, y = sy == 0 ? 18 : 582, dx = sx == 0 ? 26 : -26, dy = sy == 0 ? 26 : -26; if (sy == 1 && sx == 1) continue; DrawLine(new(x, y), new(x + dx, y), c, 2); DrawLine(new(x, y), new(x, y + dy), c, 2); }
        // The compass.
        float turn = 40 + seed % 280 + MathF.Sin(clock * .31f) * 7 + clock * .6f, mid = w / 2; for (int d = -34; d <= 34; d++) { float deg = MathF.Floor(turn) + d, x = mid + (deg - turn) * 6.4f; int n = ((int)deg % 360 + 360) % 360; float a = 1 - Math.Abs(x - mid) / 220; if (a <= 0) continue; if (n % 5 == 0) DrawLine(new(x, 24), new(x, n % 15 == 0 ? 36 : 31), new(c, c.A * a), 1); if (n % 15 == 0) { string t = n switch { 0 => "N", 90 => "E", 180 => "S", 270 => "W", _ => $"{n:000}" }; Note(Ui.CondSemi, new(x - 20, 51), t, 13, .8f * a, HorizontalAlignment.Center, 40); } }
        DrawColoredPolygon([new(mid - 5, 15), new(mid + 5, 15), new(mid, 22)], Ui.Text);
        // The sight, a little off, as it is when somebody runs.
        var o = new Vector2(mid + 46 + MathF.Sin(clock * .7f) * 5, 232 + MathF.Sin(clock * .93f) * 4); foreach (var d in new Vector2[] { new(1, 0), new(-1, 0), new(0, 1) }) DrawLine(o + d * 13, o + d * 34, c, 1.2f, true); DrawCircle(o, 1.6f, c, true, -1, true); DrawArc(o, 58, .4f, MathF.PI - .4f, 40, low, 1.2f, true); DrawArc(o, 58, MathF.PI + .4f, MathF.Tau - .4f, 40, low, 1.2f, true); for (int i = 1; i < 4; i++) DrawLine(o + new Vector2(-7 + i, 34 + i * 13), o + new Vector2(7 - i, 34 + i * 13), low, 1);
        // The height on the right edge.
        float up = MathF.Sin(clock * .23f) * 6; for (int i = -9; i <= 9; i++) { float y = 246 + i * 13 + up; DrawLine(new(w - 30 - (i % 3 == 0 ? 14 : 7), y), new(w - 30, y), low, 1); }
        var (first, second) = Where(); Back(60, 45, Math.Max(Ui.CondSemi.GetStringSize(first, fontSize: 15).X, Ui.Cond.GetStringSize(second, fontSize: 14).X)); Note(Ui.CondSemi, new(38, 78), first, 15, .92f); Note(Ui.Cond, new(38, 97), second, 14, .80f);
        bool on = clock % 1.2f < .8f; int sec = (int)clock + seed % 3000; string time = $"{seed % 23:00}:{sec / 60 % 60:00}:{sec % 60:00}:{(int)(clock * 24) % 24:00}"; float tw = Ui.CondSemi.GetStringSize(time, fontSize: 15).X; if (on) DrawCircle(new(w - 56 - tw, foot - 5), 4.5f, Hc.Live, true, -1, true); Note(Ui.CondSemi, new(w - 42 - tw, foot), time, 15, .82f);
    }
    /// <summary>Small words on a living picture have a dark edge, or they would drown in fire and snow.</summary>
    void Back(float y, float high, float wide) => DrawRect(new(28, y, wide + 20, high), new(0, 0, 0, .40f));
    void Note(Font f, Vector2 at, string text, int size, float a, HorizontalAlignment how = HorizontalAlignment.Left, float wide = -1) { DrawStringOutline(f, at, text, how, wide, size, 5, new(0, 0, 0, .55f * a)); DrawString(f, at, text, how, wide, size, new(1, 1, 1, a)); }
    (string, string) Where()
    {
        string cam = $"Helmet {seed % 60 + 3}, {new[] { "second", "fourth", "seventh", "ninth", "eleventh" }[seed % 5]} legion"; if (s!.Region < 0) return ("Position withheld", cam); var r = Lore.Regions[s.Region]; if (r.World == World.Belt) return ($"Belt, sector {seed % 40 + 1}, {380 + seed * 7 % 900} km out", cam); if (r.Satellite || Hc.Whole(s.Key)) return ($"Orbit of {Lore.Of(r.World).InText}, {380 + seed * 7 % 900} km", cam);
        return ($"{Math.Abs(r.Lat):0.0}° {(r.Lat < 0 ? "S" : "N")}   {Math.Abs(r.Lon):0.0}° {(r.Lon < 0 ? "W" : "E")}", cam);
    }

    /// <summary>A frame of gold with fans in the corners. The Circuit does not know the word enough.</summary>
    void Gold()
    {
        var g = Hc.Gold; DrawRect(new(12, 12, Size.X - 24, 572), new(g, .85f), false, 2); DrawRect(new(17.5f, 17.5f, Size.X - 35, 561), new(g, .45f), false, 1);
        foreach (int sx in new[] { 0, 1 }) { var o = new Vector2(sx == 0 ? 12 : Size.X - 12, 584); float dir = sx == 0 ? 1 : -1; for (int i = 0; i <= 6; i++) { float a = i * MathF.PI / 12; DrawLine(o, o + new Vector2(MathF.Cos(a) * dir, -MathF.Sin(a)) * 46, new(g, .8f), 1.4f, true); } DrawArc(o, 46, dir > 0 ? -MathF.PI / 2 : MathF.PI, dir > 0 ? 0 : MathF.PI * 1.5f, 24, new(g, .85f), 1.8f, true); DrawArc(o, 34, dir > 0 ? -MathF.PI / 2 : MathF.PI, dir > 0 ? 0 : MathF.PI * 1.5f, 24, new(g, .5f), 1, true); }
    }

    /// <summary>Whoever sends this has cut the numbers off, and says where the picture comes from. Nothing sits straight.</summary>
    void Pirate()
    {
        var c = new Color("dfe6dc", .72f); float jump = Hc.Dice((int)(clock * 7), 5) > .93f ? 4 : 0; int bits = (int)(clock * 1.4f), strength = 38 + (int)(Hc.Dice(bits, 9) * 22); string[] lines = [$"mirror {seed % 40 + 2} of 41", $"signal {strength}%", "sender unknown"]; Back(60, 65, 145); for (int i = 0; i < 3; i++) { int seen = Math.Clamp((int)(clock * 26) - i * 14, 0, lines[i].Length); Note(Ui.Cond, new(38 + jump, 80 + i * 18), lines[i][..seen], 15, .8f); }
        for (int i = 0; i < 9; i++) DrawRect(new(121 + i * 6, 87, 4, 11), i < strength / 11f ? c : new(c, .18f));
        // Somebody has drawn on the glass: a ring around what matters, three times round and never closed.
        if (s!.Speaker == "table" || Subject(Footage.Of(s)) is not { } p || !Round(p).HasPoint(p * new Vector2(Size.X, High))) return; p = On(p); float grown = Math.Clamp((clock - 1.2f) / .7f, 0, 1); if (grown <= 0) return; const float w = 5; var red = new Color(Ui.RebelRed, .92f);
        var o = Round(p).GetCenter(); var ring = new List<Vector2>(); int n = (int)(110 * grown); for (int i = 0; i < n; i++) { float a = -2.2f + i * .125f, k = 1 + .05f * MathF.Sin(i * .19f + seed) + i * .0007f; ring.Add(o + new Vector2(MathF.Cos(a) * 118 * k, MathF.Sin(a) * 74 * k)); }
        if (ring.Count > 1) DrawPolyline([.. ring], red, 3.6f, true); if (grown < 1) return;
        // The arrow comes from the side on which there is room.
        float side = o.X > 660 ? -1 : 1; var tip = o + new Vector2(124 * side, -30); HcSign.Slash(this, tip + new Vector2(96 * side, -52), tip, Math.Clamp((clock - 2) / .2f, 0, 1), red, w); if (clock <= 2.2f) return;
        HcSign.Slash(this, tip, tip + new Vector2(28 * side, -4), 1, red, w); HcSign.Slash(this, tip, tip + new Vector2(9 * side, -28), 1, red, w);
        string say = new[] { "here", "look", "this one", "not a studio" }[seed % 4]; var at = tip + new Vector2(side > 0 ? 100 : -100 - Hc.Hand.GetStringSize(say, fontSize: 38).X, -56); DrawStringOutline(Hc.Hand, at, say, fontSize: 38, size: 9, modulate: new(0, 0, 0, .7f)); DrawString(Hc.Hand, at, say, fontSize: 38, modulate: Ui.RebelRed);
    }
    /// <summary>What a ring around this point has inside it. Between whoever speaks and the edge, and above the words, there is not room for it everywhere, and a ring that does not reach what it means is not drawn at all.</summary>
    Rect2 Round(Vector2 p) => new(new Vector2(Math.Clamp(p.X * Size.X, 470, 980), Math.Clamp(p.Y * High, 160, 312)) - new Vector2(94, 60), new(188, 120));
    /// <summary>What somebody would point at in a picture. Where nothing stands out nobody draws, and nobody draws on the pictures of the dead.</summary>
    static Vector2? Subject(string footage) => footage switch
    {
        "throne" => new(.50f, .55f), "senate_1" => new(.60f, .40f), "gala" => new(.49f, .24f), "place_33" => new(.455f, .24f), "ships_1" => new(.60f, .46f), "ships_2" => new(.53f, .55f), "ash" => new(.57f, .43f), "mutiny" => new(.53f, .49f), "pirate" => new(.50f, .30f), "bribe" => new(.41f, .27f), "boarding" => new(.45f, .48f), "relief" => new(.56f, .58f), "plague" => new(.35f, .60f), "guest" => new(.53f, .47f), "ice" => new(.54f, .42f), "strike_1" => new(.55f, .48f), "strike_2" => new(.47f, .39f),
        "uprising_1" => new(.62f, .35f), "uprising_2" => new(.50f, .38f), "raid" => new(.72f, .47f), "battle_1" => new(.47f, .47f), "rain_2" => new(.72f, .42f), "docks_1" => new(.84f, .47f), "refuge" => new(.53f, .65f), "mine_1" => new(.565f, .485f), "mine_2" => new(.53f, .65f), "base" => new(.51f, .46f), "duel_1" => new(.565f, .32f), "duel_2" => new(.585f, .29f), "circuit" => new(.545f, .36f), "kneel" => new(.46f, .52f), "ceremony" => new(.49f, .60f), _ => null,
    };

    /// <summary>The score: a duel round by round, or, when nobody fought, the best blades of the season as everybody knows them.</summary>
    sealed partial class Board : Control
    {
        readonly string title = ""; readonly List<(HouseId House, string Name, string Score, bool[]? Won, bool First)> rows = [];
        /// <summary>False when it only shows the best blades of the season.</summary>
        public bool Fought => rows.Exists(r => r.Won != null);
        public Board() { MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
        Board(string title, List<(HouseId, string, string, bool[]?, bool)> rows) : this() { (this.title, this.rows) = (title, rows); Size = new(268, 40 + rows.Count * 34 + 8); }
        public static Board? Of(Story s, HcFacts f)
        {
            var v = f.V; HouseId? House(int seat) => seat == v.Seat ? v.Me.Id : v.Rival(seat)?.Id;
            if (v.Happenings.FirstOrDefault(h => h.Kind == HappeningKind.Duel && h.Turn == s.Turn && s.Facts.Contains(h.Text)) is { } h && Duels.Read(h.Detail) is { } d && House(h.Attacker) is { } a && House(h.Defender) is { } b)
            {
                bool[] one = [.. Enumerable.Range(0, d.Won.Length).Select(d.First)], two = [.. one.Select(x => !x)]; return new(d.End switch { "death" => "To the death", "mercy" => "Spared", _ => "Until one yields" }, [(a, "House " + Lore.Of(a).Name, "", one, one.Count(x => x) > two.Count(x => x)), (b, "House " + Lore.Of(b).Name, "", two, two.Count(x => x) > one.Count(x => x))]);
            }
            var best = v.Rivals.Where(r => r.Alive).Select(r => (r.Id, Who: r.Circle.Serving(Office.Heir))).Append((Id: v.Me.Id, Who: v.Me.Holder(Office.Heir))).Where(x => x.Who != null).OrderByDescending(x => x.Who!.Blade).ThenBy(x => x.Id).Take(4).ToList();
            return best.Count < 2 ? null : new("The best blades", [.. best.Select((x, i) => (x.Id, WindowParts.FirstName(x.Who!), $"{x.Who!.Blade}", (bool[]?)null, i == 0))]);
        }
        public override void _Draw()
        {
            var g = Hc.Gold; DrawRect(new(default, Size), new(.035f, .028f, .015f, .84f)); DrawRect(new(.5f, .5f, Size.X - 1, Size.Y - 1), new(g, .9f), false, 1); DrawRect(new(0, 0, Size.X, 32), g); DrawString(Ui.Title, new(0, 22), title, HorizontalAlignment.Center, Size.X, 15, Ui.Onyx);
            for (int i = 0; i < rows.Count; i++)
            {
                var (house, name, score, won, first) = rows[i]; float y = 40 + i * 34; if (i > 0) DrawRect(new(12, y - 1, Size.X - 24, 1), new(g, .25f)); Shield.Paint(this, house, new(28, y + 16), 24); DrawString(first ? Ui.Semi : Ui.Medium, new(50, y + 22), name, fontSize: 16, modulate: first ? Ui.Text : Ui.Dim);
                if (won == null) DrawString(Ui.CondBold, new(Size.X - 54, y + 23), score, HorizontalAlignment.Right, 38, 21, first ? g.Lightened(.2f) : Ui.Text);
                else for (int k = 0; k < won.Length; k++) { var o = new Vector2(Size.X - 24 - (won.Length - 1 - k) * 22, y + 16); if (won[k]) { DrawColoredPolygon([o - new Vector2(0, 8), o + new Vector2(8, 0), o + new Vector2(0, 8), o - new Vector2(8, 0)], g); } DrawPolyline([o - new Vector2(0, 8), o + new Vector2(8, 0), o + new Vector2(0, 8), o - new Vector2(8, 0), o - new Vector2(0, 8)], new(g, .9f), 1.3f, true); }
            }
        }
    }
}

/// <summary>
/// The sign of a channel on its way in, in less than a second: the pyramid of the Society draws itself and spreads its wings, the eagle of the legions is struck like a seal between two plates of steel,
/// the ring of the Circuit opens like an eye, and the holoNet types its way in.
/// </summary>
public partial class HcIdent : Control
{
    public const float Seconds = .98f; readonly Channel channel; float at;
    public float At { get => at; set { at = value; QueueRedraw(); } }
    public HcIdent() : this(Channel.Society) { }
    public HcIdent(Channel c) { channel = c; MouseFilter = MouseFilterEnum.Ignore; }
    static float Ease(float t, float from, float to) { float x = Math.Clamp((t - from) / (to - from), 0, 1); return x * x * (3 - 2 * x); }
    public override void _Draw()
    {
        float w = Size.X, h = Size.Y, t = at / Seconds, go = Ease(t, .66f, 1), grown = Math.Clamp(t / .58f, 0, 1); var mid = new Vector2(w / 2, h * .44f); var end = HcCorner.SignAt(channel); var o = mid.Lerp(end, go); float r = Mathf.Lerp(118, 27, go), words = Hc.Part(t, .22f, .5f) * (1 - Ease(t, .60f, .76f));
        void Say(Font f, int size, Color c, float y = 200) { string s = Hc.Name(channel); DrawString(f, new(0, mid.Y + y), s, HorizontalAlignment.Center, w, size, c with { A = words }); }
        switch (channel)
        {
            case Channel.Society:
                DrawRect(new(0, 0, w, h), new(.012f, .012f, .014f, 1 - Ease(t, .62f, .95f))); for (int i = 0; i < 3; i++) { float y = o.Y + (-.41f + i * .335f) * r, from = r * (1.13f - i * .045f), to = Mathf.Lerp(from, w * .5f + 40, Hc.Part(t, .18f + i * .05f, .6f + i * .05f)); to = Mathf.Lerp(to, 214 - i * 40, go); foreach (int side in new[] { -1, 1 }) DrawLine(new(o.X + side * from, y), new(o.X + side * to, y), new(1, 1, 1, .9f), Mathf.Lerp(5, 2.4f, go), true); }
                Pyramid(o, r, grown); Say(Ui.Title, 40, Ui.Text); break;
            case Channel.Legions:
            {
                // Two plates close with a blow, the sign is struck, and they open again along the cut.
                float shut = Hc.Part(t, 0, .20f), open = Ease(t, .62f, .92f), gap = (1 - shut + open) * w * .66f; var steel = new Color("15171a"); float lean = h * .22f; if (gap < w * .64f) { DrawColoredPolygon([new(-w, 0), new(w / 2 + lean / 2 - gap, 0), new(w / 2 - lean / 2 - gap, h), new(-w, h)], steel); DrawColoredPolygon([new(w / 2 + lean / 2 + gap, 0), new(w * 2, 0), new(w * 2, h), new(w / 2 - lean / 2 + gap, h)], steel.Lightened(.03f)); }
                DrawLine(new(w / 2 + lean / 2 - gap, 0), new(w / 2 - lean / 2 - gap, h), new(1, 1, 1, .30f), 2, true); DrawLine(new(w / 2 + lean / 2 + gap, 0), new(w / 2 - lean / 2 + gap, h), new(1, 1, 1, .30f), 2, true); float hit = Math.Clamp((t - .16f) / .10f, 0, 1); if (hit <= 0) break; float big = 1 + (1 - hit) * .9f; var shake = new Vector2(MathF.Sin(t * 190), MathF.Cos(t * 170)) * 7 * Math.Max(0, 1 - (t - .24f) / .16f) * (t > .24f ? 1 : 0);
                HcSign.Paint(this, channel, o + shake, r * big, new(1, 1, 1, hit), 1); Say(Ui.Title, 40, Ui.Text); if (t is > .22f and < .30f) DrawRect(new(0, 0, w, h), new(1, 1, 1, .15f * (1 - (t - .22f) / .08f))); break;
            }
            case Channel.Circuit:
            {
                float iris = Ease(t, .58f, .98f), ring = Mathf.Lerp(150, w * .72f, iris), start = Hc.Part(t, 0, .45f); var o2 = mid; if (iris <= 0) DrawRect(new(0, 0, w, h), new("0b0906")); else { int n = 72; var pts = new Vector2[n + 1]; for (int i = 0; i <= n; i++) pts[i] = o2 + new Vector2(MathF.Cos(i * MathF.Tau / n), MathF.Sin(i * MathF.Tau / n)) * ring; for (int i = 0; i < n; i++) { var a = (pts[i] - o2).Normalized() * 1500 + o2; var b = (pts[i + 1] - o2).Normalized() * 1500 + o2; DrawColoredPolygon([pts[i], pts[i + 1], b, a], new Color("0b0906")); } }
                DrawArc(o2, ring, -MathF.PI / 2, -MathF.PI / 2 + MathF.Tau * start, 120, Ui.Text, Mathf.Lerp(11, 4, iris), true); DrawArc(o2, ring + 14, -MathF.PI / 2, -MathF.PI / 2 - MathF.Tau * start, 120, Hc.Gold, 2.5f, true); for (int i = 0; i < 26; i++) { float a = i * MathF.Tau / 26 + .1f, k = Hc.Part(t, .25f + i % 5 * .02f, .6f), far = ring + 26 + 60 * k * (i % 3 + 1) / 2; if (k > 0 && k < 1) DrawLine(o2 + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (far - 18 * (1 - k)), o2 + new Vector2(MathF.Cos(a), MathF.Sin(a)) * far, new(Hc.Gold, 1 - k), 3, true); }
                HcSign.Paint(this, channel, o, Mathf.Lerp(86, 27, go), Ui.Text, Math.Clamp((t - .15f) / .4f, 0, 1)); Say(Ui.Title, 40, Hc.Gold, 218); break;
            }
            default:
            {
                float dark = t < .7f ? 1 : t < .74f ? 0 : t < .80f ? 1 : 0; DrawRect(new(0, 0, w, h), new(.02f, .025f, .02f, dark)); if (dark == 0) { HcSign.Paint(this, channel, end, 27, Ui.Text, 1, at * 9); break; } for (int i = 0; i < 26; i++) { float y = Hc.Dice((int)(at * 40), i) * h; DrawRect(new(0, y, w, 1 + Hc.Dice(i, 4) * 5), new(.7f, .8f, .7f, .10f * Hc.Dice((int)(at * 40), i + 60))); }
                HcSign.Paint(this, channel, mid, 118, Ui.Text, grown, at * 7); string s = "the holoNet"; int n = Math.Clamp((int)((t - .2f) * 32), 0, s.Length); float sw = Hc.Hand.GetStringSize(s, fontSize: 64).X; DrawString(Hc.Hand, new(w / 2 - sw / 2, mid.Y + 214), s[..n], fontSize: 64, modulate: Ui.Text); if ((int)(at * 12) % 2 == 0) DrawRect(new(w / 2 - sw / 2 + Hc.Hand.GetStringSize(s[..n], fontSize: 64).X + 6, mid.Y + 172, 16, 44), Ui.RebelRed); break;
            }
        }
        void Pyramid(Vector2 o, float r, float grown) { HcSign.Paint(this, Channel.Society, o, r, Ui.Text, grown); }
    }
}

/// <summary>What everybody sees when the Rising has stolen the signal: the helmet with the rays of a spiked sun, red on black, and a line that somebody wrote in a hurry.</summary>
public partial class HcHelm : Control
{
    float clock; int words; public float Clock { get => clock; set { if (value < clock) words++; clock = value; QueueRedraw(); } }
    public HcHelm() { MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
    public override void _Draw()
    {
        float w = Size.X, h = Size.Y, beat = .82f + .18f * MathF.Sin(clock * 5.2f); DrawRect(new(0, 0, w, h), new("0d0304")); for (int i = 9; i > 0; i--) DrawCircle(new(w / 2, h * .44f), i * 44, new(.75f, .07f, .06f, .035f * beat));
        // Rays go out from the helmet behind it, and wander slowly.
        var o = new Vector2(w / 2, h * .42f); for (int i = 0; i < 16; i++) { float a = i * MathF.Tau / 16 + clock * .05f, wide = .055f + .03f * (i % 2); Vector2 D(float x) => new(MathF.Cos(x), MathF.Sin(x)); DrawColoredPolygon([o + D(a) * 190, o + D(a - wide) * 900, o + D(a + wide) * 900], new(.55f, .05f, .05f, .20f)); }
        if (HcPresenter.Presenter("helm", 1100) is { } t) { float jump = Hc.Dice((int)(clock * 12), 3) > .86f ? 22 : 0, k = 640 + 14 * MathF.Sin(clock * 1.1f); HcPresenter.Paint(this, t, new(w / 2 - k / 2 + jump, h - k / HcPresenter.Aspect + 26, k, k / HcPresenter.Aspect), new(1.25f, 1.1f, 1.1f)); }
        string s = HcFace.Shouts[words % HcFace.Shouts.Length]; int n = Math.Clamp((int)((clock - .75f) * 22), 0, s.Length); if (n == 0) return; float sw = Hc.Hand.GetStringSize(s, fontSize: 62).X; DrawSetTransform(new(w / 2 - sw / 2, h - 58), -.02f); DrawRect(new(-24, -52, Hc.Hand.GetStringSize(s[..n], fontSize: 62).X + 44, 70), new(.02f, 0, 0, .9f)); DrawString(Hc.Hand, default, s[..n], fontSize: 62, modulate: new("fff2ea")); DrawSetTransform(default);
    }
}
