using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// What is written over a city: its name in the free sky with what goes on there, the places to visit, small markers on the places that matter in the game,
/// and a card for the place under the pointer or the chosen one. Nothing but the cards has a plate, because the city is there to be looked at.
/// </summary>
public partial class CityHud : Control
{
    /// <summary>A place that can be pointed at. Those with an icon carry a marker. Fact is a plain line below the text. Works counts what is built there and Tally what stands there, or both stay out.</summary>
    sealed record Mark(string Icon, string Name, string Text, Vector3 At, float Radius, Zone Zone, bool Orders, int Room = 0, string Fact = "", int Works = -1, string Tally = "")
    {
        /// <summary>What stands beside the marker. Only short names fit there.</summary>
        public string Tag => Name.Length > 14 ? "Palace" : Name;
        /// <summary>How far the marker reaches to the right of its middle.</summary>
        public float Reach => 26 + Math.Max(Ui.Head.GetStringSize(Tag, fontSize: 13).X, Math.Max(Works >= 0 ? 48 : 0, Ui.CondSemi.GetStringSize(Tally, fontSize: 16).X));
    }
    readonly CityStage stage; readonly List<Mark> marks = []; Mark? hot, open; PanelContainer card = null!, menu = null!; VBoxContainer title = null!; PanelContainer hint = null!; readonly List<Label> name = []; float most; Control? band, bar; Shade shade = null!; Label? sky; Vector2 mouse; readonly Dictionary<Mark, (Vector2 At, float Alpha)> spots = []; float shown, hinted, came;
    readonly Dictionary<Mark, float> lifts = []; readonly List<Rect2> stood = [];   // how much longer the pole of a marker is just now, and the room that the signs in front of it take
    GameScreen? game; PlayerView v = null!; int region; CityPlan? plan;
    public CityHud(CityStage stage) { this.stage = stage; MouseFilter = MouseFilterEnum.Ignore; }

    public override void _Ready()
    {
        // The shadow lies below the markers, which this control draws itself.
        shade = this.Add(new Shade { ShowBehindParent = true }).Fill(); title = this.Add(Kit.Col(0)).Quiet(); hint = this.Add(new Ribbon()).Quiet(); card = this.Add(Plate(16, 13).Quiet()); menu = this.Add(Plate(16, 14)); bubble = this.Add(new PanelContainer()).Quiet(); bubble.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Silver)); menu.MouseFilter = MouseFilterEnum.Stop; bubble.Visible = card.Visible = menu.Visible = title.Visible = hint.Visible = false;
        var ways = hint.Add(Kit.Pad(36, 0, 36, 0).Quiet()).Add(Kit.Row(6)).Quiet().Min(0, 30); foreach (var (how, what) in new[] { ("Drag", "to turn"), ("Right button or WASD", "to move"), ("Wheel", "down to the streets"), ("Point at people", "to hear them") }) { if (ways.GetChildCount() > 0) ways.Add(Kit.Pad(8, 0, 8, 0).Quiet()).Add(new ColorRect { Color = Ui.Line }.Min(1, 13).Mid().Quiet()); ways.Add(Kit.Label(how, 14, Ui.Text, Ui.Semi)).Quiet(); ways.Add(Kit.Label(what, 14, new("c3c5c9"))).Quiet(); }
    }
    /// <summary>How to move about is told on arrival, on the same dark ribbon that says where one is, right above it.</summary>
    partial class Ribbon : PanelContainer { public Ribbon() => AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); public override void _Draw() => Hud.Band(this, new(default, Size), Ui.Faint, .86f, 36); }
    static PanelContainer Plate(int x, int y) { var p = new PanelContainer(); var s = Kit.Glass(0); s.BgColor = new(s.BgColor, .94f); s.ContentMarginLeft = s.ContentMarginRight = x; s.ContentMarginTop = s.ContentMarginBottom = y; p.AddThemeStyleboxOverride("panel", s); return p; }

    /// <summary>Called when a city opens and after every order, and with null when it closes.</summary>
    public void Set(CityPlan? plan, PlayerView view, int id)
    {
        bool again = id == region && plan != null && marks.Count > 0; (v, region) = (view, id); marks.Clear(); this.plan = plan; if (!again) { heard.Clear(); lifts.Clear(); } Hush(); if (plan == null) { open = hot = null; card.Visible = menu.Visible = title.Visible = shade.Visible = hint.Visible = false; spots.Clear(); QueueRedraw(); return; }
        for (Node? n = this; n != null && game == null; n = n.GetParent()) game = n as GameScreen;
        var r = v.Regions[id]; bool mine = v.IsMine(id); string land = Lore.InText(id); int most = Balance.MaxWorks; string Built(int n, string one, string more) => $"{(n == 0 ? $"No {more} yet" : n == 1 ? $"1 {one}" : $"{n} {more}")}, and room for {most}.";
        foreach (var g in plan.Spots.GroupBy(s => s.Zone)) foreach (var (s, i) in g.Select((s, i) => (s, i)))
        {
            bool first = i == 0; var (icon, name, text, fact, works) = s.Zone switch
            {
                _ when s.Name != "" => ("", s.Name, s.Text, "", -1),
                Zone.Mine => ("mine", plan.Look.Under ? "Mine shafts" : "Mines", "Reds dig for helium-3 here.", $"{Built(r.Mines, "mine", "mines")} Each one gives {Balance.MineText(id, v.Pace)} more a turn, before bonuses.", r.Mines),
                Zone.Market => ("market", "Market", "Coppers count the money.", $"{Built(r.Markets, "market", "markets")} Each one earns {Balance.MarketYield * v.Pace:0.#} more credits a turn, before bonuses.", r.Markets),
                Zone.Barracks => ("legion", "Barracks", r.Troops is not int t ? "Nobody can say how many legions stand here." : t == 0 ? "The yard is empty. No legion guards this province." : $"{WindowParts.Count(t, "legion", "legions")} of Grays, ready to defend {land}.", r.Troops == null ? "Send informants to find out." : "", -1),
                Zone.Port => id == Lore.Africa && s.Height > 100 ? ("", "The launch tower", "It takes all morning to lift one ship out of the air of Earth, so most cargo goes by way of Luna.", "", -1) : (first ? "port" : "", plan.Look.Site == Site.Deck ? "Docks" : "Port", "Shuttles carry goods and legions up to the fleet. Blues fly them.", "", -1),
                Zone.Palace => (id == v.Throne ? "citadel" : "", id == Lore.Citadel ? "The Citadel" : id == Lore.Agea ? "The ArchGovernor's palace" : "Palace", id == v.Throne ? GameScreen.Upper($"{v.Prize} can be claimed from here.") : "The Golds who rule this province live and judge here.", "", -1),
                Zone.Plaza when plan.Look.Under && first => ("", Places.Of("common")!.Name, Places.Of("common")!.Text, "", -1), Zone.Plaza => ("", first ? "Main square" : "Square", "People meet here when all is well. When the Reds go on strike, they gather here too.", "", -1),
                Zone.Works => ("", "Workshops", "Oranges and Reds build and mend whatever the city needs.", "", -1), Zone.Park => ("", plan.Look.Lush < .13f ? "Greenhouses" : "Gardens", plan.Look.Lush < .13f ? "Nothing grows outside, so food and flowers grow under glass." : "Laid out for the Golds. On quiet days others may walk here too.", "", -1), _ => ("", "", "", "", -1),
            };
            if (name != "") marks.Add(new(first ? icon : "", name, text, s.At + new Vector3(0, s.Height, 0), s.Radius, s.Zone, mine && s.Name == "" && s.Zone is Zone.Mine or Zone.Market or Zone.Barracks, plan.Kind.RoomOf(s.At), fact, first ? works : -1, first && icon == "legion" ? r.Troops is int n ? WindowParts.Count(n, "legion", "legions") : "? legions" : ""));
        }
        var wall = plan.Rampart.FirstOrDefault(x => x.Gate); if (wall == default && plan.Rampart.Count > 0) wall = plan.Rampart[0]; var at = plan.Rampart.Count > 0 ? plan.At(wall.At) : plan.Drills.Count > 0 ? plan.At(plan.Drills[0].At(.7f, .7f)) : plan.At(plan.Centre);
        marks.Add(new("fort", "Forts", "", at + new Vector3(0, 30, 0), 40, Zone.Fields, mine, 0, $"{Built(r.Forts, "fort", "forts")} Each one makes defenders fight {Balance.FortBonus * 100:0}% better.", r.Forts));
        if (open != null) open = marks.FirstOrDefault(m => m.Zone == open.Zone && m.Icon != ""); if (open != null) Menu(open); else menu.Visible = false; Head(plan, again); if (again) return; Houses(plan); shown = came = 0; hot = null; hinted = game?.Match.Lesson is { Paused: false } ? 0 : 14; hint.Visible = hinted > 0;   // in the lessons Festus says how to move about
    }

    // ------------------------------------------------------------ the name of the city

    /// <summary>The name, the kind of place and its sky, what goes on there, and the places to visit.</summary>
    void Head(CityPlan plan, bool again)
    {
        var info = Lore.Regions[region]; title.Clear(); title.Visible = true; if (!again) came = 0;
        // A long name stands in two lines rather than in small letters.
        string[] lines = [info.Name]; most = Breadth(); int size = Aloft.Fit(Ui.Title, info.Name, most, 60, 38); if (size < 46 && info.Name.LastIndexOf(' ') is > 0 and var cut) { lines = [info.Name[..cut], info.Name[(cut + 1)..]]; size = lines.Min(l => Aloft.Fit(Ui.Title, l, most, 50, 34)); }
        // Round and straight letters begin a little inside of their place.
        name.Clear(); var tall = title.Add(Kit.Pad("AVTJ".Contains(info.Name[0]) ? 0 : -size / 15, 0, 0, 0).Quiet()).Add(Kit.Col(-size / 4)).Quiet(); foreach (var l in lines) name.Add(tall.Add(Aloft.Say(l, Ui.Title, size))); title.Add(Kit.Gap(3)); var under = title.Add(Kit.Row(11)).Quiet(); under.Add(Aloft.Say(info.Kind, Ui.SerifItalic, 17)); bar = under.Add(new ColorRect { Color = new(1, 1, 1, .7f) }.Min(1, 15).Mid().Quiet()); sky = under.Add(Aloft.Say(Sky(), Ui.SerifItalic, 17)); bar.Visible = sky.Visible = sky.Text != "";
        title.Add(Kit.Gap(9)); band = title.Add(Kit.Ticks(6, new(1, 1, 1, .85f))); band.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; Unroll(); title.Add(Kit.Gap(9));
        foreach (var (icon, text, tone) in News().Take(2)) { var r = title.Add(Kit.Row(9)).Quiet(); r.Add(Kit.Icon(icon, 19, tone)); r.Add(Aloft.Say(text, Ui.Semi, 16, tone.Lerp(Colors.White, .25f))); title.Add(Kit.Gap(3)); }
        if (plan.Stops.Count > 1) { title.Add(Kit.Gap(10)); title.Add(halts = new Halts(stage, plan.Stops, halts)); } else halts = null;
        title.Add(Kit.Gap(plan.Stops.Count > 1 ? 8 : 6)); title.Add(new Rise(Lore.Of(info.World).Name, () => game?.Rise()));
    }
    /// <summary>On arrival the name is written letter by letter, and the band of ticks runs out below it.</summary>
    void Unroll() { foreach (var l in name) l.VisibleRatio = MapGeo.Smooth(0, .8f, came); if (band != null) band.CustomMinimumSize = new(MathF.Round(85 * MapGeo.Smooth(.15f, 1, came)) * 4, 6); }
    /// <summary>The room for the name. While somebody claims the seat, the plate that says so reaches down beside it.</summary>
    float Breadth() => game?.Get<HudGoal>() is { } g && g.IsVisibleInTree() && g.GetGlobalRect() is var r && r.End.Y > stage.Clear.Position.Y + 30 ? Math.Clamp(r.Position.X - stage.Clear.Position.X - 44, 260, 470) : 470;
    /// <summary>What everybody in the streets talks about, the gravest first. The view knows all of it.</summary>
    IEnumerable<(string Icon, string Text, Color Tone)> News()
    {
        var r = v.Regions[region]; bool mine = v.IsMine(region); var last = v.Happenings.LastOrDefault(h => h.Region == region && h.Kind is HappeningKind.Battle or HappeningKind.IronRain or HappeningKind.Uprising); var plans = game?.Orders.Where(o => o.Region == region).ToList() ?? [];
        if (r.Owner == Region.Rebels) yield return ("rising", "The Rising holds this city", Hud.Rebel);
        if (plans.Any(o => o.Kind is OrderKind.March or OrderKind.IronRain) && !mine) yield return ("attack", "Your legions attack when the turn ends", Ui.Warn);
        if (last != null) yield return last.Kind switch { HappeningKind.IronRain => ("rain", "An Iron Rain fell here last turn", Ui.Bad), HappeningKind.Uprising => ("rising", "The people rose up here last turn", Hud.Rebel), _ => ("attack", "There was a battle here last turn", Ui.Bad) };
        if (r.StrikeEnds >= v.Turn) yield return ("red", $"On strike until turn {r.StrikeEnds + 1}", Ui.Bad);
        if (mine && r.CrueltyEnds >= v.Turn && Balance.CrueltyOf(r.Cruelty) is { } m) yield return (m.Key, $"{m.Name}, until turn {r.CrueltyEnds}", Ui.Warn);
        if (plans.Any(o => o.Kind == OrderKind.Triumph)) yield return ("triumph", "You ride through it in Triumph this turn", Ui.Accent); else if (v.Me.TriumphAt == region && v.Turn <= v.Me.TriumphUntil) yield return ("triumph", $"It waits for your Triumph until turn {v.Me.TriumphUntil}", Ui.Accent);
    }
    /// <summary>The weather and the time of day, as somebody there would say it. Empty below ground.</summary>
    string Sky()
    {
        if (stage.Air is not { } air) return ""; var (when, day) = air.Hour switch { < 5 => ("at night", "night"), < 8 => ("at dawn", "dawn"), < 11.5f => ("in the morning", "morning"), < 13.5f => ("at noon", "noon"), < 17 => ("in the afternoon", "afternoon"), < 20.5f => ("in the evening", "evening"), _ => ("at night", "night") };
        return air.Kind switch { Weather.Mist => "Mist " + when, Weather.Rain => "Rain " + when, Weather.Storm => "A storm " + when, Weather.Snow => "Snow " + when, Weather.Dust => "A dust storm " + when, Weather.Ash => "Ash falls " + when, Weather.Sulfur => "Sulfur in the air " + when, null => GameScreen.Upper(day), _ => "A clear " + day };
    }

    Halts? halts;
    public void Lit() => halts?.QueueRedraw();
    /// <summary>The places in this city where the camera can go, from top to bottom on one line. A marker glides to the one where it is.</summary>
    partial class Halts : Control
    {
        const int High = 32, Text = 28; readonly CityStage stage = null!; readonly IReadOnlyList<Stop> stops = []; float at; int hot = -1;
        public Halts() { }
        public Halts(CityStage stage, IReadOnlyList<Stop> stops, Halts? was)
        {
            (this.stage, this.stops) = (stage, stops); at = was != null && was.stops == stops ? was.at : stage.Stop; float wide = stops.Max(s => Ui.Semi.GetStringSize(s.Name, fontSize: 17).X) + Text + 14; CustomMinimumSize = new(wide, High * stops.Count); SizeFlagsHorizontal = SizeFlags.ShrinkBegin; this.Quiet();
            for (int i = 0; i < stops.Count; i++)
            {
                int n = i; var b = this.Add(new RichButton { TooltipText = $"{stops[i].Name}\n{stops[i].Text}\nPage up and page down go from one place to the next.", Position = new(0, i * High), Size = new(wide, High), FocusMode = FocusModeEnum.None }); foreach (var s in Kit.States) b.AddThemeStyleboxOverride(s, nothing); b.Pressed += () => stage.Go(n); b.MouseEntered += () => { hot = n; QueueRedraw(); }; b.MouseExited += () => { if (hot == n) hot = -1; QueueRedraw(); };
            }
        }
        static readonly StyleBoxEmpty nothing = new();
        public override void _Process(double delta) { if (MathF.Abs(at - stage.Stop) < .002f) { at = stage.Stop; return; } at = MapGeo.Damp(at, stage.Stop, 7, Math.Min((float)delta, .1f)); QueueRedraw(); }
        public override void _Draw()
        {
            const float x = 4; float Y(float n) => MathF.Round((n + .5f) * High); this.Thread(new(x, Y(0)), new(x, Y(stops.Count - 1)), new(1, 1, 1, .8f));
            for (int i = 0; i < stops.Count; i++)
            {
                bool on = i == stage.Stop, lit = i == hot; this.Thread(new(x - 4, Y(i)), new(x + (lit ? 12 : 5), Y(i)), new(1, 1, 1, on || lit ? 1 : .8f)); this.Write(on ? Ui.Semi : Ui.Medium, 17, stops[i].Name, new(Text, Y(i) + 6), on || lit ? Ui.Text : new(1, 1, 1, .8f));
            }
            var m = new Vector2(x + 1, Y(at)); Vector2[] p = [m + new Vector2(0, -7), m + new Vector2(13, 0), m + new Vector2(0, 7)]; DrawPolyline([.. p, p[0], p[1]], new(0, 0, 0, .7f), 4, true); DrawColoredPolygon(p, Ui.Accent); DrawPolyline([.. p, p[0]], Ui.Accent, 1, true);
        }
    }

    /// <summary>The way back up to the globe, below the places.</summary>
    partial class Rise : RichButton
    {
        readonly string text = "";
        public Rise() { }
        public Rise(string world, Action go)
        {
            text = "Back to " + (world.StartsWith("The ") ? "the" + world[3..] : world); TooltipText = $"{text}\nThe line at the bottom leads there too, and so does the wheel when you turn it away from the city.\nKey: Backspace"; FocusMode = FocusModeEnum.None; foreach (var s in Kit.States) AddThemeStyleboxOverride(s, new StyleBoxEmpty());
            CustomMinimumSize = new(28 + Ui.Medium.GetStringSize(text, fontSize: 16).X + 12, 32); SizeFlagsHorizontal = SizeFlags.ShrinkBegin; Pressed += go; MouseEntered += QueueRedraw; MouseExited += QueueRedraw;
        }
        public override void _Draw()
        {
            bool lit = IsHovered(); var tint = lit ? Ui.Text : new Color(1, 1, 1, .8f); float up = lit ? 2 : 0; Vector2[] p = [new(-1, 20 - up), new(4, 12 - up), new(9, 20 - up)]; DrawPolyline(p, new(0, 0, 0, .5f), 4.5f, true); DrawPolyline(p, tint, 1.8f, true); this.Write(Ui.Medium, 16, text, new(28, 22), tint);
        }
    }

    // ------------------------------------------------------------ every frame

    /// <summary>Puts the markers where their places are in the picture. Those behind houses or far away fade.</summary>
    public void Follow(CityCamera cam, float dt, float ready, Vector2 pixels)
    {
        shown = MapGeo.Damp(shown, ready, 5, dt); title.Modulate = new(1, 1, 1, shown); var room = stage.Clear; title.Size = title.GetCombinedMinimumSize(); title.Position = room.Position + new Vector2(18, -8); if (title.Visible) shade.Lie(title.GetRect(), 190, .56f * shown);
        if (Math.Abs(Breadth() - most) > 2 && plan != null) Head(plan, true);
        if (came < 1 && ready > .4f) { came = Math.Min(1, came + dt / 1.1f); Unroll(); }
        if (open != null || talker != null && held) hinted = Math.Min(hinted, .6f);   // whoever has found out needs no more help
        if (hint.Visible) { hint.Size = hint.GetCombinedMinimumSize(); var path = game?.Get<HudPath>().GetGlobalRect() ?? new(room.GetCenter().X, room.End.Y + 30, 0, 0); hint.Position = new Vector2(Math.Max(room.Position.X, Math.Min(path.GetCenter().X - hint.Size.X / 2, room.End.X - hint.Size.X)), path.Position.Y - 10 - hint.Size.Y).Round(); hint.Modulate = new(1, 1, 1, Math.Clamp(hinted, 0, 1) * shown); if ((hinted -= dt) <= 0) hint.Visible = false; } if (sky != null && Sky() is var air && air != sky.Text) { sky.Text = air; bar!.Visible = sky.Visible = air != ""; }
        // Text that wraps knows its height only after a frame.
        if (card.Visible) { card.Size = card.GetCombinedMinimumSize(); card.Position = Beside(mouse, card.Size, room, 22); }
        // A house speaks only when the pointer rests on it.
        rest += dt; if (hot != null && single.Contains(hot) && rest > .4f && !card.Visible) card.Visible = true;
        spots.Clear(); stood.Clear(); Rect2[] plates = [.. Plates()]; foreach (var m in marks.OrderBy(m => cam.GlobalPosition.DistanceSquaredTo(m.At)))
        {
            if (m.Room != cam.At.Room) continue;
            if (m.Icon == "" || cam.IsPositionBehind(m.At)) continue; float d = cam.GlobalPosition.DistanceTo(m.At); var p = cam.UnprojectPosition(m.At) / pixels; if (!new Rect2(room.Position, room.Size).Grow(-6).HasPoint(p) || title.Visible && title.GetRect().Grow(20).HasPoint(p)) continue;
            // Where a note or a card lies, the marker stands on a longer pole and looks over it.
            float over = 0; foreach (var c in plates) if (new Rect2(p.X - (Turned(m, p) ? m.Reach : 20), p.Y - 20, m.Reach + 20, 54).Intersects(c)) over = Math.Max(over, p.Y + 44 - c.Position.Y); if (over > 110) over = 0;
            // Two places close to each other: the sign of the one further back looks over the one in front.
            Rect2 Sign(float up) => new(p.X - (Turned(m, p) ? m.Reach + 10 : 18), p.Y - up - 18, m.Reach + 28, 36); float high = over; foreach (var s in stood) if (Sign(high).Intersects(s)) high = p.Y + 20 - s.Position.Y; if (high < 130) over = high; stood.Add(Sign(over));
            lifts[m] = over = lifts.TryGetValue(m, out float was) ? MapGeo.Damp(was, over, 9, dt) : over; spots[m] = (p - new Vector2(0, over), shown * MapGeo.Smooth(26, 90, d) * (m == hot || m == open ? 1 : .9f));
        }
        if (open != null) { if (spots.TryGetValue(open, out var s)) { menu.Visible = true; menu.Size = menu.GetCombinedMinimumSize(); menu.Position = Beside(s.At, menu.Size, room, open.Reach + 34, Turned(open, s.At) ? open.Reach + 34 : 46); } else menu.Visible = false; }
        Chat(cam, dt, ready, pixels); QueueRedraw();
    }
    /// <summary>What lies over the picture for a while: the ribbon and what Festus says.</summary>
    IEnumerable<Rect2> Plates()
    {
        if (hint.Visible && hinted > .5f) yield return hint.GetRect(); if (game?.Guide is { Visible: true } g && g.Card.IsVisibleInTree()) yield return g.CardAt; else if (game?.GetChildren().OfType<NoteCard>().Select(n => n.Lies).FirstOrDefault(r => r.Size.Y > 0) is { Size.Y: > 0 } note) yield return note;
    }
    static Vector2 Beside(Vector2 p, Vector2 size, Rect2 room, float off, float back = 0) { var q = p + new Vector2(off, -size.Y / 2); if (q.X + size.X > room.End.X) q.X = p.X - (back > 0 ? back : off) - size.X; return q.Clamp(room.Position, (room.End - size).Max(room.Position)).Round(); }

    bool Turned(Mark m, Vector2 pin) => pin.X + m.Reach + 14 > stage.Clear.End.X;
    bool Hits(Mark m, Vector2 pin, Vector2 at) => new Rect2(pin - new Vector2(Turned(m, pin) ? m.Reach + 4 : 20, 20), new(m.Reach + 24, 40)).HasPoint(at);
    /// <summary>The pointer is over the city. The ground below it is where the ray of the camera meets the land.</summary>
    public void Point(Vector2 at, Vector3? ground, (Vector3 From, Vector3 Way) ray)
    {
        if (Meet(at, ground, ray)) return;
        mouse = at; rest = 0; var m = spots.Where(s => s.Value.Alpha > .2f && Hits(s.Key, s.Value.At, at)).OrderBy(s => s.Value.At.DistanceTo(at)).Select(s => s.Key).FirstOrDefault() ?? (ground is { } g ? marks.Where(k => k.Room == stage.Room && new Vector2(k.At.X - g.X, k.At.Z - g.Z).Length() < k.Radius).MinBy(k => k.Radius) : null);
        // A single building says what it is, unless a place that matters more lies there.
        if (m is not { Orders: true } && !(m != null && spots.TryGetValue(m, out var dot) && Hits(m, dot.At, at)) && House(ray, ground) is { } house) m = house; bool same = m == hot;
        if (m != hot) { if (m is { Orders: true } || m is { Icon: not "" }) Sfx.Play("city_point", m.Orders ? 0 : -4, m.Orders ? .92f : 1, gap: .12f); hot = m; card.Clear(); if (m != null) Tell(m); stage.MouseDefaultCursorShape = m?.Orders == true ? CursorShape.PointingHand : CursorShape.Arrow; }
        card.Visible = hot != null && hot != open && (!single.Contains(hot) || same && card.Visible); if (hot != null) { card.Size = card.GetCombinedMinimumSize(); card.Position = Beside(at, card.Size, stage.Clear, 22); }
    }
    /// <summary>The card of a place: its name, what the book would say about it, and the plain facts below.</summary>
    void Tell(Mark m)
    {
        var col = card.Add(Kit.Col(7)); col.Add(Kit.Label(m.Name, 15, Ui.Text, Ui.Head)); col.Add(Kit.Ticks()).Min(300, 5); if (m.Text != "") { var l = col.Add(Kit.Label(m.Text, 15, new("dcdcd8"), Ui.Serif, true)).Min(300); l.AddThemeConstantOverride("line_spacing", 4); }
        if (m.Fact != "") col.Add(Kit.Label(m.Fact, 15, m.Text == "" ? Ui.Text : Ui.Dim, wrap: true)).Min(300); if (m.Orders) { var r = col.Add(Kit.Row(8)); r.Add(Kit.Icon("click", 17, Ui.Accent)); r.Add(Kit.Label("Click to give an order", 15, Ui.Accent, Ui.Medium)); }
        foreach (var c in card.FindChildren("*", "Control", true, false)) ((Control)c).MouseFilter = MouseFilterEnum.Ignore;
    }
    /// <summary>The building that a ray meets first.</summary>
    Mark? House((Vector3 From, Vector3 Way) ray, Vector3? ground)
    {
        float best = ground is { } g ? g.DistanceTo(ray.From) + 1 : 6000; int found = -1; for (int i = 0; i < houses.Count; i++)
        {
            if (Hit(i, ray.From, ray.Way, best) is { } near) (best, found) = (near, i);
        }
        return found < 0 ? null : houses[found].Mark;
    }
    /// <summary>How far away a ray enters the box of a building, when it does so before a distance.</summary>
    float? Hit(int i, Vector3 from, Vector3 way, float best)
    {
        var (at, half, turn, _) = houses[i]; var o = from - at; float along = -o.Dot(way); if (along < 0 || along - half.Length() > best || (o + way * along).LengthSquared() > half.LengthSquared()) return null;
        Vector3 p = new(o.X * turn.X - o.Z * turn.Y, o.Y, o.X * turn.Y + o.Z * turn.X), d = new(way.X * turn.X - way.Z * turn.Y, way.Y, way.X * turn.Y + way.Z * turn.X); float near = 0, far = best;
        for (int k = 0; k < 3; k++) { float v = Math.Abs(d[k]) < 1e-6f ? 1e-6f : d[k], a = (-half[k] - p[k]) / v, b = (half[k] - p[k]) / v; near = Math.Max(near, Math.Min(a, b)); far = Math.Min(far, Math.Max(a, b)); } return near < far && near > 0 ? near : null;
    }
    /// <summary>Whether a building stands between the eye and a point. One that the point itself lies in is open, such as an arcade, or it is only a large box.</summary>
    bool Screened(Vector3 from, Vector3 to)
    {
        float far = from.DistanceTo(to); var way = (to - from) / far; for (int i = 0; i < houses.Count; i++) { if (Hit(i, from, way, far - .5f) == null) continue; var (at, half, turn, _) = houses[i]; var o = to - at; if (Math.Abs(o.X * turn.X - o.Z * turn.Y) > half.X || Math.Abs(o.X * turn.Y + o.Z * turn.X) > half.Z || o.Y > half.Y) return true; } return false;
    }
    readonly List<(Vector3 At, Vector3 Half, Vector2 Turn, Mark Mark)> houses = []; readonly HashSet<Mark> single = []; float rest;
    void Houses(CityPlan plan)
    {
        houses.Clear(); single.Clear(); foreach (var (key, list) in plan.Things) if (!plan.Kind.Mute(key) && (plan.Kind.Tell(key) ?? (Places.Of(key) is { } b ? (b.Name, b.Text) : null)) is { } what)
        {
            // One mark for all of a kind keeps the card still while the pointer goes from one of them to the next.
            var size = CityParts.Size(key); var mark = new Mark("", what.Name, what.Text, default, 0, Zone.Low, false); single.Add(mark); foreach (var t in list) { var (s, c) = MathF.SinCos(t.Yaw); var half = size * t.Scale / 2; houses.Add((t.At + new Vector3(0, half.Y, 0), half, new(c, s), mark)); }
        }
    }
    public void Gone() { hot = null; card.Visible = false; stage.MouseDefaultCursorShape = CursorShape.Arrow; }
    /// <summary>A click on the city: opens the orders of the place below it, or closes them.</summary>
    public void Click() { if (Ask()) return; var last = open; var m = hot?.Orders == true ? marks.FirstOrDefault(k => k.Zone == hot.Zone && k.Icon != "") : null; open = m == open ? null : m; menu.Visible = false; if (open != null) { card.Visible = false; Menu(open); Sfx.Play(open.Zone switch { Zone.Mine => "card_mine", Zone.Market => "card_market", Zone.Barracks => "card_barracks", _ => "card_forts" }); } else if (last != null) Sfx.Play("ui_close", -4); }

    /// <summary>Escape closes the card with the orders before it leads out of the city.</summary>
    public override void _UnhandledKeyInput(InputEvent e) { if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } && open != null && menu.Visible && game is { Busy: false }) { open = null; menu.Visible = false; Sfx.Play("ui_close", -4); GetViewport().SetInputAsHandled(); } }
    void Menu(Mark m)
    {
        if (game == null) { open = null; return; } menu.Clear(); var col = menu.Add(Kit.Col(7)).Min(404); var head = col.Add(Kit.Row(10)); head.Add(Kit.Icon(m.Icon, 22, Ui.Text)); head.Add(Kit.Label(m.Name, 16, Ui.Text, Ui.Head)).Grow(); head.Add(Kit.IconButton("close", () => { open = null; menu.Visible = false; }, "Close", 30)); col.Add(Kit.Ticks()); if (m.Fact + m.Text is not "") col.Add(Kit.Label(m.Fact != "" ? m.Fact : m.Text, 15, Ui.Dim, wrap: true)).Min(404); var r = v.Regions[region];
        if (m.Zone == Zone.Barracks)
        {
            Order Make(int n) => new(OrderKind.Recruit) { Region = region, Amount = n }; if (game.Orders.FirstOrDefault(o => o.Kind == OrderKind.Recruit && o.Region == region) is { } planned) { Row("recruit", $"Raise {WindowParts.Count(planned.Amount, "legion", "legions")}", "", planned, ""); return; }
            int can = Enumerable.Range(1, Balance.MostRecruits).LastOrDefault(n => game.Why(Make(n)) == null); foreach (int n in new[] { 1, 5, can }.Where(n => n > 0 && n <= Math.Max(1, can)).Distinct().Order()) Row("recruit", $"Raise {WindowParts.Count(n, "legion", "legions")}", "Ready next turn", Make(n), "They are ready after this turn's battles, and can march next turn.");
        }
        else
        {
            var (works, icon, name, have, effect) = m.Zone switch { Zone.Mine => (Works.Mines, "mine", "Build a mine", r.Mines, $"+{Balance.MineText(region, game.V.Pace)} each turn, before bonuses"), Zone.Market => (Works.Markets, "market", "Build a market", r.Markets, $"+{Balance.MarketYield * game.V.Pace:0.#} credits each turn, before bonuses"), _ => (Works.Forts, "fort", "Build a fort", r.Forts, $"Defenders fight {Balance.FortBonus * 100:0}% better") };
            Row(icon, name, effect, new Order(OrderKind.Build) { Region = region, Works = works }, $"It stands after this turn's battles. A province has room for {Balance.MaxWorks}, and this one has {have}.");
        }
        void Row(string icon, string name, string effect, Order o, string tip) => col.Add(game.Order(icon, name, effect, o, tip));
    }

#if DEBUG
    /// <summary>Where the marker with this sign is in the picture.</summary>
    public Vector2? Mark4Test(string icon) => spots.Where(s => s.Key.Icon == icon).Select(s => (Vector2?)s.Value.At).FirstOrDefault();
#endif
    public override void _Draw()
    {
        // From the place whose orders are open a line leads to them.
        if (open != null && menu.Visible && spots.TryGetValue(open, out var from)) { var r = menu.GetRect(); bool right = r.Position.X > from.At.X; bool turned = Turned(open, from.At); float past = right ? turned ? 20 : open.Reach + 14 : turned ? -open.Reach - 14 : -20; this.Thread(from.At + new Vector2(past, 0), new(right ? r.Position.X : r.End.X, Math.Clamp(from.At.Y, r.Position.Y + 8, r.End.Y - 8)), new(Ui.Silver, from.Alpha)); }
        var over = open != null && menu.Visible ? menu.GetRect().Grow(8) : default; Leash(); foreach (var (m, (at, a)) in spots) if (m != hot && m != open && !over.HasPoint(at)) Pin(m, at.Round(), a, false); foreach (var (m, (at, a)) in spots) if (m == hot || m == open) Pin(m, at.Round(), a, true);
    }
    /// <summary>A small plate with the sign of the place, on a pole that stands on its roof, and beside it the name in the lettering of a chart, over what is there. A line in the metal of the House means that orders can be given.</summary>
    void Pin(Mark m, Vector2 at, float a, bool lit)
    {
        float s = lit ? 18 : 16; Color White(float k) => new(1, 1, 1, k * a); float pole = s + 17 + lifts.GetValueOrDefault(m); this.Thread(at + new Vector2(0, s), at + new Vector2(0, pole), White(.9f)); DrawCircle(at + new Vector2(0, pole + 1), 3.4f, new(0, 0, 0, .5f * a), true, -1, true); DrawCircle(at + new Vector2(0, pole + 1), 2.1f, White(1), true, -1, true);
        var box = new Rect2(at - new Vector2(s, s), new(2 * s, 2 * s)); DrawRect(box.Grow(1), new(0, 0, 0, .35f * a)); DrawRect(box, lit ? new(Ui.Silver, a) : new(.045f, .048f, .056f, .88f * a)); if (!lit) DrawRect(box.Grow(-.5f), White(m.Orders ? .62f : .34f), false, Ui.Hair);
        if (m.Orders) DrawRect(new(at.X - s, at.Y + s - 3, 2 * s, 3), new(Ui.Accent, a)); float k = lit ? 25 : 22; DrawTextureRect(Ui.Icon(m.Icon), new Rect2(at - new Vector2(k, k + (m.Orders ? 2 : 0)) / 2, new(k, k)), false, lit ? new(Ui.Onyx, a) : White(1));
        // The name lies on a strip of the same plate, which fades out behind it. At the edge of the picture it stands on the left. Three pieces of a line count the works, as they do on the panel of the province.
        bool left = Turned(m, at); float side = left ? -1 : 1, near = at.X + side * s, end = at.X + side * m.Reach, soft = end + side * 22; var dark = new Color(.045f, .048f, .056f, .80f * a); var none = dark with { A = 0 }; DrawRect(new Rect2(near, at.Y - 16, end - near, 32).Abs(), dark); DrawPolygon([new(end, at.Y - 16), new(soft, at.Y - 16), new(soft, at.Y + 16), new(end, at.Y + 16)], [dark, none, none, dark]);
        void Say(Font f, int size, string text, float y) => this.Write(f, size, text, new(MathF.Round(left ? near - 7 - f.GetStringSize(text, fontSize: size).X : near + 7), y), White(1));
        Say(Ui.Head, 13, m.Tag, at.Y + (m.Works >= 0 || m.Tally != "" ? -1 : 5)); if (m.Tally != "") Say(Ui.CondSemi, 16, m.Tally, at.Y + 14);
        if (m.Works >= 0) for (int i = 0; i < Balance.MaxWorks; i++) DrawRect(new(left ? near - 7 - 48 + i * 17 : near + 7 + i * 17, at.Y + 7, 14, 3), i < m.Works ? White(1) : White(.34f));
    }
}
