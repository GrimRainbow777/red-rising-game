using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using Signal = RedRising.Rules.Signal;

namespace RedRising;

/// <summary>
/// The small HC at the foot of the main screen, as one hangs in every room of the Society: always on, a box with a picture on each of its four sides, one for each channel, that turns by a quarter every few seconds.
/// It shows the heaviest story of each channel, with the headline running below, and a click opens the great HC there. It goes black, belongs to somebody, or is stolen, exactly as the great one.
/// Only the side in front is painted, ten times a second into a picture of 260 x 148 pixels. The glass, the turn and the static are the shader of the great HC.
/// </summary>
public partial class HudCast : GamePanel
{
    const float Wide = 146, Tall = 72, Low = 20, Stay = 7.5f, New = 5, Quarter = MathF.PI / 2, Often = .1f;
    readonly Side[] sides = [new(), new()]; readonly ColorRect[] panes = new ColorRect[2]; readonly HcSheet words, rim, news; readonly Control stage = new() { MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
    List<Story> program = []; int at, front; float stay, turned = 1, due, clock, proud; bool over; int fresh; Signal signal; Story? seen;

    public HudCast()
    {
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); MouseFilter = MouseFilterEnum.Stop; MouseDefaultCursorShape = CursorShape.PointingHand; CustomMinimumSize = new(Wide, Tall + Low);
        var all = this.Add(new Control().Quiet()); all.Add(new ColorRect { Color = Colors.Black }.Quiet()).Fill(); all.Add(stage); stage.Size = new(Wide, Tall); foreach (var s in sides) AddChild(s);
        for (int i = 0; i < 2; i++)
        {
            var m = MapArt.Material("hc_side"); m.SetShaderParameter("picture", sides[i].GetTexture()); m.SetShaderParameter("area", new Vector2(Wide, Tall)); m.SetShaderParameter("mid", new Vector2(67, Tall / 2)); m.SetShaderParameter("side", new Vector2(124, 70)); m.SetShaderParameter("eye", new Vector2(62 + 44, 330));
            panes[i] = stage.Add(new ColorRect { Material = m, Size = new(Wide, Tall) }.Quiet());
        }
        words = all.Add(new HcSheet { Paint = Words }).Fill(); news = all.Add(new HcSheet { Paint = News, Visible = false }); news.Position = new(1, Tall); news.Size = new(Wide - 2, Low - 1); rim = all.Add(new HcSheet { Paint = Rim }).Fill(); MouseEntered += () => { over = true; rim.QueueRedraw(); }; MouseExited += () => { over = false; rim.QueueRedraw(); };
    }
    void Rim(Control on) { bool stolen = signal == Signal.Stolen; on.DrawRect(new(.5f, .5f, Wide - 1, Tall + Low - 1), over ? new(1, 1, 1, .85f) : stolen ? Hc.Live : Ui.Line, false, Ui.Hair); }
    /// <summary>The headline of the story, whole and at once: one line or two of about the same length, on the lower third of the little box.</summary>
    void Words(Control on)
    {
        // While the plate still grows, the second line waits. It would hang out of it.
        float h = high; on.DrawRect(new(0, Tall + Low - h, Wide, h), Ui.Onyx); on.DrawRect(new(1, Tall + Low - h, Wide - 2, Ui.Hair), Ui.Line); for (int i = 0; i < lines.Count && h > 18 + i * Line; i++) on.DrawString(Ui.CondSemi, new(0, Tall + Low - h + 15.5f + i * Line), lines[i], HorizontalAlignment.Center, Wide, size, Ui.Text);
    }
    const float Line = 14.5f; List<string> lines = []; int size = 14; float high = Low;

    /// <summary>After a replay, for a moment: how many stories it has left out. The plate hides the whole headline, because half of one says something else.</summary>
    void News(Control on) { (on.Position, on.Size) = (new(1, Tall + Low - high + 1), new(Wide - 2, high - 2)); on.DrawRect(new(default, on.Size), Ui.Silver); string s = fresh == 1 ? "1 more story" : $"{fresh} more stories"; on.DrawString(Ui.Semi, new(0, on.Size.Y / 2 + 5), s, HorizontalAlignment.Center, on.Size.X, 13, Ui.Onyx); }

    // ------------------------------------------------------------ what is on

    public override void Refresh()
    {
        Visible = Game.Guide?.Shows("news") != false; Game.Map.Small = Visible ? GetGlobalRect() : null; var v = Game.V; var before = signal; signal = Broadcast.SignalOf(v); fresh = Game.Map.Unseen; var all = Hc.Program(v, Broadcast.Last(v));
        // One story for each channel, the one that opens the evening first. A channel without one shows what it always shows.
        List<Story> now = [.. Hc.Channels.Select(c => all.FirstOrDefault(s => s.Channel == c)).OfType<Story>()]; if (now.Count == 0) return; int first = (int)all[0].Channel; now = [.. now.OrderBy(s => ((int)s.Channel - first + 4) % 4)];
        if (now.SequenceEqual(program) && seen != null && signal == before) return; if (signal != before && seen != null && Visible && signal != Signal.Bought) Sfx.Play(signal switch { Signal.Black => "hc_small_black", Signal.Stolen => "hc_small_taken", _ => "hc_small" }, wait: .6f); else if (fresh > 0 && Visible && !v.Over) Sfx.Play("hc_small", wait: .6f); (program, at, stay, turned) = (now, 0, 0, 1); HcSmall.Keep(now); proud = 0; Put(front, program[0]); Put(1 - front, program[1 % program.Count]); Say(); rim.QueueRedraw(); due = 9;
    }
    void Put(int side, Story s) { sides[side].Show(s, signal, Game.V.Me.Id); if (side == front) seen = s; }
    void Say()
    {
        var s = program[at]; TooltipText = signal == Signal.Black ? "The HC\nThe screens in your lands are black. Your Politico still knows what happened." : $"{Hc.Name(s.Channel)}\n{s.Headline}\nClick to watch the HC."; bool more = fresh > 0 && proud < New && signal != Signal.Black; news.Visible = more; if (more) news.QueueRedraw();
        string said = signal == Signal.Black ? "The screens are black" : s.Headline; size = 14; while (size > 12 && !Break(said, size)) size--; if (words.IsInsideTree()) words.QueueRedraw();
    }
    /// <summary>Two lines at most, and the break where both come out nearly alike. False if even that is too wide.</summary>
    bool Break(string text, int size)
    {
        float Of(string s) => Ui.CondSemi.GetStringSize(s, fontSize: size).X; const float most = Wide - 10; if (Of(text) <= most) { lines = [text]; return true; }
        var cuts = Enumerable.Range(1, Math.Max(1, text.Length - 1)).Where(i => i < text.Length && text[i] == ' ').Select(i => (A: text[..i], B: text[(i + 1)..])).ToList(); if (cuts.Count == 0) { lines = [text]; return false; } var best = cuts.MinBy(c => Math.Max(Of(c.A), Of(c.B))); lines = [best.A, best.B]; return Math.Max(Of(best.A), Of(best.B)) <= most;
    }
    public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text);
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { AcceptEvent(); fresh = 0; Open(); } }
    /// <summary>Opens the great HC at the story that runs here now.</summary>
    void Open() => Game.Toggle(new NewsWindow { First = program.Count > 0 ? program[at] : null });

#if DEBUG
    /// <summary>What the code of the small HC has cost since the last question, in milliseconds a frame.</summary>
    public string Cost4Test { get { double ms = clock4Test.Elapsed.TotalMilliseconds / Math.Max(1, frames4Test); (int n, frames4Test) = (frames4Test, 0); clock4Test.Reset(); return $"{ms:0.000} ms a frame over {n} frames"; } }
    readonly System.Diagnostics.Stopwatch clock4Test = new(); int frames4Test;
    public override void _Process(double delta) { clock4Test.Start(); Run(delta); clock4Test.Stop(); frames4Test++; }
#else
    public override void _Process(double delta) => Run(delta);
#endif
    void Run(double delta)
    {
        if (!IsVisibleInTree() || program.Count == 0) return; float d = Math.Min((float)delta, .1f); clock += d; due += d; stay += d; if (fresh > 0 && proud < New && (proud += d) >= New) Say();
        float goal = lines.Count > 1 ? Low + Line : Low; if (high != goal) { high = Mathf.MoveToward(high, goal, d * 90); words.QueueRedraw(); news.QueueRedraw(); } if (turned < 1) { turned = Math.Min(1, turned + d / .7f); if (turned >= 1) { front = 1 - front; seen = program[at]; Say(); } } else if (stay > Stay && !over && program.Count > 1 && signal != Signal.Black) { stay = 0; at = (at + 1) % program.Count; Put(1 - front, program[at]); turned = 0; due = 9; }
        bool paint = due > Often; if (paint) { sides[front].Step(due > 1 ? 0 : due); if (turned < 1 || due > 1) sides[1 - front].Step(0); due = 0; } else if (turned >= 1) return;
        // Between two pictures there is static now and then, and more of it when somebody else has the signal.
        float x = turned < .5f ? 4 * turned * turned * turned : 1 - MathF.Pow(-2 * turned + 2, 3) / 2, spin = turned < 1 ? x : 0, half = 62, back = (MathF.Cos(spin * Quarter) + MathF.Sin(spin * Quarter) - 1) * half * 1.75f, gust = MathF.Max(0, MathF.Sin(clock * .83f) * MathF.Sin(clock * .31f)); bool stolen = signal == Signal.Stolen;
        for (int i = 0; i < 2; i++)
        {
            float a = i == front ? -spin * Quarter : (1 - spin) * Quarter; panes[i].Visible = MathF.Cos(a) > -.2f; var m = (ShaderMaterial)panes[i].Material; m.SetShaderParameter("turned", a); m.SetShaderParameter("back", back); m.SetShaderParameter("still", clock % 600);
            float net = sides[i].Pirate ? 1 : 0; m.SetShaderParameter("weak", stolen ? 1 : net * (.3f + gust * .5f)); m.SetShaderParameter("tear", stolen ? .22f + .5f * gust : net * gust * .4f); m.SetShaderParameter("grain", stolen ? .10f : net * .05f); m.SetShaderParameter("red", stolen ? .55f : 0);
        }
    }

    /// <summary>One side of the box: the footage of a story, with a slow move of the camera, and the sign of its channel.</summary>
    sealed partial class Side : SubViewport
    {
        readonly HcSheet page; Story? s; Signal signal; HouseId id; float t; string shot = ""; readonly HcPyramid pyramid = new() { Black = false, ProcessMode = ProcessModeEnum.Disabled }; public bool Pirate => s?.Channel == Channel.Net && signal != Signal.Black;
        public Side() { Size = new(260, 148); Size2DOverride = new(260, 148); Size2DOverrideStretch = true; Disable3D = true; HandleInputLocally = false; GuiDisableInput = true; RenderTargetUpdateMode = UpdateMode.Once; page = this.Add(new HcSheet { Paint = Draw, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps }); page.Size = new(260, 148); page.Add(pyramid); pyramid.Size = page.Size; }
        public void Show(Story story, Signal now, HouseId id) { if (s != story) t = 0; (s, signal, this.id) = (story, now, id); shot = now == Signal.Black ? "" : HcSmall.Of(story); HcSmall.Take(shot); }
        public void Step(float d) { t += d; pyramid.Visible = signal == Signal.Black || HcSmall.Take(shot) == null; if (pyramid.Visible) { pyramid.Clock += d; pyramid.QueueRedraw(); } page.QueueRedraw(); RenderTargetUpdateMode = UpdateMode.Once; }
        void Draw(Control on)
        {
            var all = new Rect2(0, 0, 260, 148); on.DrawRect(all, Colors.Black); if (s == null || signal == Signal.Black) return;
            if (signal == Signal.Stolen && t % 3.4f > 1.1f) { on.DrawRect(all, new("1a0304")); if (HcPresenter.Presenter("helm", 700) is { } helm) { float w = 190; HcPresenter.Paint(on, helm, new(130 - w / 2 + 3 * MathF.Sin(t * 9), 10, w, w / HcPresenter.Aspect), new(1.6f, 1.2f, 1.2f)); } return; }
            if (HcSmall.Take(shot) is { } p) { var (view, _) = Move.Of(s.Footage, s.Channel, s.Turn + (int)s.Channel).At(t, s.Turn); var size = p.GetSize(); float w = size.X / view.Z, h = w * 148 / 260; on.DrawTextureRectRegion(p, all, new(new Vector2(Math.Clamp(view.X * size.X - w / 2, 0, size.X - w), Math.Clamp(view.Y * size.Y - h / 2, 0, size.Y - h)), new(w, h))); }
            on.DrawPolygon([new(0, 0), new(260, 0), new(260, 60), new(0, 60)], [new(0, 0, 0, .6f), new(0, 0, 0, .6f), new(0, 0, 0, 0), new(0, 0, 0, 0)]); HcSign.Paint(on, s.Channel, new(s.Channel == Channel.Circuit ? 226 : 208, 25), 15, Colors.White, 1, t + 1);
            if (signal == Signal.Bought) on.DrawTextureRect(Ui.Crest(id), new(8, 6, 40, 40), false); else if (t % 1.4f < .9f) on.DrawCircle(new(17, 19), 6, Hc.Live, true, -1, true);
        }
    }
}

/// <summary>Small copies of the footage, 480 pixels wide, for the small HC and the screens in the cities. Where one is missing, the large picture serves.</summary>
public static class HcSmall
{
    const string Root = "res://assets/footage/"; static readonly Dictionary<string, string> paths = [];
    /// <summary>The file for a story, or "" when nobody has filmed it.</summary>
    public static string Of(Story s) => Path(Footage.Of(s));
    public static string Path(string key) => key == "" ? "" : paths.TryGetValue(key, out var p) ? p : paths[key] = new[] { $"{Root}small/{key}.webp", $"{Root}{key}.webp" }.FirstOrDefault(f => ResourceLoader.Exists(f)) ?? "";
    /// <summary>The picture, or null while it is on its way or when there is none.</summary>
    public static Texture2D? Take(string path) { if (path == "") return null; taken.Add(path); return MapArt.Get<Texture2D>(path); }
    static readonly HashSet<string> taken = [];
    /// <summary>A long match does not collect every picture there is. Those that are not shown any more go once there are many.</summary>
    public static void Keep(IEnumerable<Story> shown) { if (taken.Count < 40) return; var keep = shown.Select(Of).ToHashSet(); foreach (var p in taken.Where(p => !keep.Contains(p)).ToList()) { taken.Remove(p); MapArt.Drop(p); } }
}
