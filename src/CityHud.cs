using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>What is written over a city: its name, small markers on the places that matter in the game, and a card for the place under the pointer or the chosen one.</summary>
public partial class CityHud : Control
{
    /// <summary>A place that can be pointed at. Those with an icon carry a marker.</summary>
    sealed record Mark(string Icon, string Name, string Text, Vector3 At, float Radius, Zone Zone, bool Orders, int Room = 0);
    readonly CityStage stage; readonly List<Mark> marks = []; Mark? hot, open; PanelContainer card = null!, title = null!, menu = null!; Vector2 mouse; readonly Dictionary<Mark, (Vector2 At, float Alpha)> spots = []; float shown; Label hint = null!; float hinted;
    GameScreen? game; PlayerView v = null!; int region; CityPlan? plan;
    public CityHud(CityStage stage) { this.stage = stage; MouseFilter = MouseFilterEnum.Ignore; }

    public override void _Ready()
    {
        title = this.Add(Plate(14, 9)); card = this.Add(Plate(13, 9).Quiet()); menu = this.Add(Plate(12, 11)); bubble = this.Add(Plate(12, 8).Quiet()); menu.MouseFilter = MouseFilterEnum.Stop; bubble.Visible = card.Visible = menu.Visible = title.Visible = false;
    }
    static PanelContainer Plate(int x, int y) { var p = new PanelContainer(); var s = Kit.Glass(0); s.BgColor = new(.030f, .044f, .078f, .90f); s.BorderColor = Ui.Line; s.ContentMarginLeft = s.ContentMarginRight = x; s.ContentMarginTop = s.ContentMarginBottom = y; p.AddThemeStyleboxOverride("panel", s); return p; }

    /// <summary>Called when a city opens, and with null when it closes.</summary>
    public void Set(CityPlan? plan, PlayerView view, int id)
    {
        bool again = id == region && plan != null && marks.Count > 0; (v, region) = (view, id); marks.Clear(); this.plan = plan; if (!again) heard.Clear(); Hush(); if (plan == null) { open = hot = null; card.Visible = menu.Visible = title.Visible = false; spots.Clear(); QueueRedraw(); return; }
        for (Node? n = this; n != null && game == null; n = n.GetParent()) game = n as GameScreen;
        var info = Lore.Regions[id]; var r = v.Regions[id]; bool mine = v.IsMine(id); string land = Lore.InText(id); int most = Balance.MaxWorks; string Built(int n, string one, string more) => $"{(n == 0 ? $"No {more} yet" : n == 1 ? $"1 {one}" : $"{n} {more}")}, and room for {most}.";
        foreach (var g in plan.Spots.GroupBy(s => s.Zone)) foreach (var (s, i) in g.Select((s, i) => (s, i)))
        {
            bool first = i == 0; var (icon, name, text) = s.Zone switch
            {
                _ when s.Name != "" => ("", s.Name, s.Text),
                Zone.Mine => ("mine", plan.Look.Under ? "Mine shafts" : "Mines", $"Reds dig for helium-3 here. {Built(r.Mines, "mine", "mines")}\nEach one gives {Balance.MineText(id)} more a turn, before bonuses."),
                Zone.Market => ("market", "Market", $"Coppers count the money. {Built(r.Markets, "market", "markets")}\nEach one earns {Balance.MarketYield:0.#} more credits a turn, before bonuses."),
                Zone.Barracks => ("legion", "Barracks", r.Troops is not int t ? "Nobody can say how many legions stand here. Send informants." : t == 0 ? "The yard is empty. No legion guards this province." : $"{WindowParts.Count(t, "legion", "legions")} of Grays, ready to defend {land}."),
                Zone.Port => id == Lore.Africa && s.Height > 100 ? ("", "The launch tower", "It takes all morning to lift one ship out of the air of Earth, so most cargo goes by way of Luna.") : (first ? "ship" : "", plan.Look.Site == Site.Deck ? "Docks" : "Port", "Shuttles carry goods and legions up to the fleet. Blues fly them."),
                Zone.Palace => (id == v.Throne ? "claim" : "", id == Lore.Citadel ? "The Citadel" : id == Lore.Agea ? "The ArchGovernor's palace" : "Palace", id == v.Throne ? GameScreen.Upper($"{v.Prize} can be claimed from here.") : "The Golds who rule this province live and judge here."),
                Zone.Plaza when plan.Look.Under && first => ("", Places.Of("common")!.Name, Places.Of("common")!.Text), Zone.Plaza => ("", first ? "Main square" : "Square", "People meet here when all is well. When the Reds go on strike, they gather here too."),
                Zone.Works => ("", "Workshops", "Oranges and Reds build and mend whatever the city needs."), Zone.Park => ("", plan.Look.Lush < .13f ? "Greenhouses" : "Gardens", plan.Look.Lush < .13f ? "Nothing grows outside, so food and flowers grow under glass." : "Laid out for the Golds. On quiet days others may walk here too."), _ => ("", "", ""),
            };
            if (name != "") marks.Add(new(first ? icon : "", name, text, s.At + new Vector3(0, s.Height, 0), s.Radius, s.Zone, mine && s.Name == "" && s.Zone is Zone.Mine or Zone.Market or Zone.Barracks, plan.Kind.RoomOf(s.At)));
        }
        var wall = plan.Rampart.FirstOrDefault(x => x.Gate); if (wall == default && plan.Rampart.Count > 0) wall = plan.Rampart[0]; var at = plan.Rampart.Count > 0 ? plan.At(wall.At) : plan.Drills.Count > 0 ? plan.At(plan.Drills[0].At(.7f, .7f)) : plan.At(plan.Centre);
        marks.Add(new("fort", "Forts", $"{Built(r.Forts, "fort", "forts")}\nEach one makes defenders fight {Balance.FortBonus * 100:0}% better.", at + new Vector3(0, 30, 0), 40, Zone.Fields, mine));
        if (open != null) open = marks.FirstOrDefault(m => m.Zone == open.Zone && m.Icon != ""); if (open != null) Menu(open); else menu.Visible = false; if (again) return; Houses(plan);
        title.Clear(); var row = title.Add(Kit.Row(12)); var col = row.Add(Kit.Col(-1)); col.Add(Kit.Label(info.Name, 25, Ui.Text, Ui.Title)); col.Add(Kit.Label($"{Lore.Of(info.World).Name}  ·  {info.Kind}", 14, Ui.Dim, Ui.Cond));
        col.Add(Kit.Gap(5)); hint = col.Add(Kit.Label("Drag to turn, drag with the right button or press WASD to move, and use the wheel to go down to the streets. Point at people there to hear them.", 14, Ui.Dim, wrap: true)).Min(300); hinted = 14; if (plan.Stops.Count > 1) Levels(col, plan); title.Visible = true; shown = 0; hot = null;
    }

    // ------------------------------------------------------------ levels

    readonly List<Button> levels = [];
    /// <summary>A small list of the places in this city where the camera can go, from top to bottom.</summary>
    void Levels(Control to, CityPlan plan)
    {
        levels.Clear(); to.Add(Kit.Gap(6)); for (int i = 0; i < plan.Stops.Count; i++)
        {
            int n = i; var s = plan.Stops[i]; var b = to.Add(new RichButton { Text = s.Name, TooltipText = $"{s.Name}\n{s.Text}\nPage up and page down go from one place to the next.", Flat = true, Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None }); b.AddThemeFontSizeOverride("font_size", 16); b.Pressed += () => stage.Go(n); levels.Add(b);
        }
        Lit();
    }
    public void Lit() { for (int i = 0; i < levels.Count; i++) if (IsInstanceValid(levels[i])) foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color" }) levels[i].AddThemeColorOverride(c, i == stage.Stop ? Ui.Accent : c == "font_color" ? Ui.Dim : Ui.Text); }

    // ------------------------------------------------------------ every frame

    /// <summary>Puts the markers where their places are in the picture. Those behind houses or far away fade.</summary>
    public void Follow(CityCamera cam, float dt, float ready, Vector2 pixels)
    {
        shown = MapGeo.Damp(shown, ready, 5, dt); title.Modulate = new(1, 1, 1, shown); var room = stage.Clear; title.Size = title.GetCombinedMinimumSize(); title.Position = room.Position + new Vector2(0, 2); if (hinted > 0 && (hinted -= dt) <= 0) { hint.Visible = false; }
        // Text that wraps knows its height only after a frame.
        if (card.Visible) { card.Size = card.GetCombinedMinimumSize(); card.Position = Beside(mouse, card.Size, room, 20); }
        // A house speaks only when the pointer rests on it.
        rest += dt; if (hot != null && single.Contains(hot) && rest > .4f && !card.Visible) card.Visible = true;
        spots.Clear(); foreach (var m in marks)
        {
            if (m.Room != cam.At.Room) continue;
            if (m.Icon == "" || cam.IsPositionBehind(m.At)) continue; float d = cam.GlobalPosition.DistanceTo(m.At); var p = cam.UnprojectPosition(m.At) / pixels; if (!new Rect2(room.Position, room.Size).Grow(-6).HasPoint(p) || title.Visible && title.GetRect().Grow(14).HasPoint(p)) continue;
            spots[m] = (p, shown * MapGeo.Smooth(26, 90, d) * (m == hot || m == open ? 1 : .82f));
        }
        if (open != null) { if (spots.TryGetValue(open, out var s)) { menu.Visible = true; menu.Size = menu.GetCombinedMinimumSize(); menu.Position = Beside(s.At, menu.Size, room, 24); } else menu.Visible = false; }
        Chat(cam, dt, ready, pixels); QueueRedraw();
    }
    static Vector2 Beside(Vector2 p, Vector2 size, Rect2 room, float off) { var q = p + new Vector2(off, -size.Y / 2); if (q.X + size.X > room.End.X) q.X = p.X - off - size.X; return q.Clamp(room.Position, (room.End - size).Max(room.Position)); }

    /// <summary>The pointer is over the city. The ground below it is where the ray of the camera meets the land.</summary>
    public void Point(Vector2 at, Vector3? ground, (Vector3 From, Vector3 Way) ray)
    {
        if (Meet(at, ground, ray)) return;
        mouse = at; rest = 0; var m = spots.Where(s => s.Value.Alpha > .2f && s.Value.At.DistanceTo(at) < 19).OrderBy(s => s.Value.At.DistanceTo(at)).Select(s => s.Key).FirstOrDefault() ?? (ground is { } g ? marks.Where(k => k.Room == stage.Room && new Vector2(k.At.X - g.X, k.At.Z - g.Z).Length() < k.Radius).MinBy(k => k.Radius) : null);
        // A single building says what it is, unless a place that matters more lies there.
        if (m is not { Orders: true } && !(m != null && spots.TryGetValue(m, out var dot) && dot.At.DistanceTo(at) < 19) && House(ray, ground) is { } house) m = house; bool same = m == hot;
        if (m != hot) { hot = m; card.Clear(); if (m != null) { var col = card.Add(Kit.Col(2)); col.Add(Kit.Label(m.Name, 17, Ui.Text, Ui.Semi)); col.Add(Kit.Label(m.Text, 15, Ui.Dim, wrap: true)).Min(270); if (m.Orders) col.Add(Kit.Label("Click to give an order.", 15, Ui.Accent, Ui.Medium)); foreach (var c in card.FindChildren("*", "Control", true, false)) ((Control)c).MouseFilter = MouseFilterEnum.Ignore; } stage.MouseDefaultCursorShape = m?.Orders == true ? CursorShape.PointingHand : CursorShape.Arrow; }
        card.Visible = hot != null && hot != open && (!single.Contains(hot) || same && card.Visible); if (hot != null) { card.Size = card.GetCombinedMinimumSize(); card.Position = Beside(at, card.Size, stage.Clear, 20); }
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
    public void Click() { if (Ask()) return; var m = hot?.Orders == true ? marks.FirstOrDefault(k => k.Zone == hot.Zone && k.Icon != "") : null; open = m == open ? null : m; menu.Visible = false; if (open != null) { card.Visible = false; Menu(open); } }

    void Menu(Mark m)
    {
        if (game == null) { open = null; return; } menu.Clear(); var col = menu.Add(Kit.Col(6)).Min(330); var head = col.Add(Kit.Row(8)); head.Add(Kit.Icon(m.Icon, 20, Ui.Accent)); head.Add(Kit.Label(m.Name, 17, Ui.Text, Ui.Semi)).Grow(); head.Add(Kit.IconButton("close", () => { open = null; menu.Visible = false; }, "Close", 26)); var r = v.Regions[region];
        if (m.Zone == Zone.Barracks)
        {
            Order Make(int n) => new(OrderKind.Recruit) { Region = region, Amount = n }; if (game.Orders.FirstOrDefault(o => o.Kind == OrderKind.Recruit && o.Region == region) is { } planned) { Row("recruit", $"Raise {WindowParts.Count(planned.Amount, "legion", "legions")}", "", planned, ""); return; }
            int can = Enumerable.Range(1, 5).LastOrDefault(n => game.Why(Make(n)) == null); foreach (int n in new[] { 1, 3, can }.Where(n => n > 0 && n <= Math.Max(1, can)).Distinct().Order()) Row("recruit", $"Raise {WindowParts.Count(n, "legion", "legions")}", "They defend this province at once", Make(n), "They can march next turn.");
        }
        else
        {
            var (works, icon, name, have, effect) = m.Zone switch { Zone.Mine => (Works.Mines, "mine", "Build a mine", r.Mines, $"+{Balance.MineText(region)} each turn, before bonuses"), Zone.Market => (Works.Markets, "market", "Build a market", r.Markets, $"+{Balance.MarketYield:0.#} credits each turn, before bonuses"), _ => (Works.Forts, "fort", "Build a fort", r.Forts, $"Defenders fight {Balance.FortBonus * 100:0}% better") };
            Row(icon, name, effect, new Order(OrderKind.Build) { Region = region, Works = works }, $"It stands from this turn on. A province has room for {Balance.MaxWorks}, and this one has {have}.");
        }
        void Row(string icon, string name, string effect, Order o, string tip) => col.Add(game.Order(icon, name, effect, o, tip));
    }

    public override void _Draw()
    {
        Arrow();
        foreach (var (m, (at, a)) in spots)
        {
            bool lit = m == hot || m == open; float r = lit ? 17 : 14; var ring = lit ? Ui.Accent : m.Orders ? Ui.Accent with { A = .75f } : new Color(1, 1, 1, .45f);
            // A thin line leads down to the roof, so that it is clear which one is meant.
            DrawLine(at + new Vector2(0, r), at + new Vector2(0, r + 16), new Color(ring, ring.A * a), 1.5f, true); DrawCircle(at, r + 2, new Color(0, 0, 0, .35f * a), true, -1, true); DrawCircle(at, r, new Color(.035f, .05f, .09f, .92f * a), true, -1, true); DrawArc(at, r, 0, MathF.Tau, 40, new Color(ring, ring.A * a), lit ? 2 : 1.4f, true);
            float s = lit ? 20 : 17; DrawTextureRect(Ui.Icon(m.Icon), new Rect2(at - new Vector2(s, s) / 2, new(s, s)), false, new Color(1, 1, 1, a));
        }
    }
}
