using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The orders planned for this turn, each in its own chip. The panel grows upward with them.</summary>
public partial class HudOrders : GamePanel
{
    const int Chip = 30, Gap = 5, Rows = 4; ScrollContainer? scroll; int last;

    public override void Refresh()
    {
        int at = IsInstanceValid(scroll) ? scroll!.ScrollVertical : 0; this.Clear(); scroll = null; var v = Game.V; var orders = Game.Orders; var glass = Kit.Glass(12); AddThemeStyleboxOverride("panel", glass); GrowVertical = GrowDirection.Begin;
        var col = this.Add(Kit.Col(8)); int all = Balance.Commands(v), used = all - Checker.Left(v, orders).Command;
        var head = col.Add(Kit.Row(8)).Min(0, 22); head.Add(Kit.Label("Orders", 16, Ui.Accent, Ui.Semi)); if (!v.Over) head.Add(Kit.Label(used == all ? "all commands used" : $"{used} of {all} commands used", 15, Ui.Dim)); if (!v.Over) head.Add(new Pips(all, used)).Mid(); head.Add(Kit.Spring());
        var mine = orders.Where(o => o.Kind != OrderKind.Answer).ToList();
        if (mine.Count > 1) { var b = head.Add(Kit.IconButton("undo", () => { orders.RemoveAll(mine.Contains); Game.Refresh(); }, "Take back every order", 24)); b.FocusMode = FocusModeEnum.None; }
        if (v.Over || orders.Count == 0) { last = 0; if (v.Over) col.Add(Kit.Label("The match is over. You can still look around.", 16, Ui.Text)).Grow(true, true); else Hint(col); return; }

        scroll = col.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Grow(true, true); var flow = scroll.Add(Kit.Flow(Gap)).Grow();
        foreach (var o in orders) flow.Add(Make(o)); if (mine.Count == 0) Hint(col);
        // As high as the chips need, up to a few rows. After that it scrolls, and shows the newest order.
        var s = scroll; bool more = orders.Count > last; last = orders.Count;
        flow.Resized += () =>
        {
            if (!IsInstanceValid(s)) return; s.CustomMinimumSize = new(0, Math.Min(flow.GetCombinedMinimumSize().Y, Rows * (Chip + Gap) - Gap));
            Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = more ? 9999 : at; }).CallDeferred();
        };
    }

    /// <summary>With nothing planned yet: what is worth a look first. A click goes there.</summary>
    void Hint(Container col)
    {
        if (Game.Guide?.Shows("hint") == false) { col.Add(Kit.Label("What you plan for this turn stands here.", 16, Ui.Dim)).Grow(true, true); return; }
        var v = Game.V; var worst = Enum.GetValues<Caste>().MinBy(c => v.Me.Mood(c).Hold); var state = v.Me.Mood(worst).Obedience; (string Icon, Color Ink, string Text, Action Go)? hint = null;
        // Slow Golds stand in the way of the claim. The others can wait until they strike.
        void People(Caste c, string how) => hint = (c.ToString().ToLower(), Ui.Of(c), $"Your {c}s {how}. Pick them on the left to win them back.", () => Game.Get<HudColors>().Show(c));
        if (state >= Obedience.Striking) People(worst, state == Obedience.Striking ? "are on strike" : "defy you");
        else if (v.Mine.FirstOrDefault(r => v.Me.Strikes(r.Id)) is { } idle) hint = ("relief", Ui.Warn, $"Nobody works {Lore.Where(idle.Id)}. Relief ends a strike at once.", () => Game.Select(idle.Id, true));
        else if (v.Me.TriumphAt >= 0) hint = ("triumph", Ui.Warn, $"{GameScreen.Place(v.Me.TriumphAt)} waits for your Triumph. It would raise your standing.", () => Game.Select(v.Me.TriumphAt, true));
        else if (Game.Get<SidePanel>().Reach() is [var weak, ..]) hint = ("attack", Ui.Accent, $"{GameScreen.Place(weak.Id)} can be taken this turn. Pick it on the map to attack.", () => Game.Select(weak.Id, true));
        else if (v.Me.Mood(Caste.Gold).Obedience != Obedience.Willing) People(Caste.Gold, "are slowing down");
        else if (v.Mine.OrderByDescending(r => r.Troops).FirstOrDefault(r => Game.Why(new Order(OrderKind.Recruit) { Region = r.Id, Amount = 3 }) == null) is { } home) hint = ("recruit", Ui.Accent, "No neighbor is weak enough to attack yet. Raise legions first.", () => Game.Select(home.Id, true));
        if (hint is not { } h) { col.Add(Kit.Label("Pick a province on the map or a Color on the left to give an order.", 16, Ui.Text)).Grow(true, true); return; }
        var t = col.Add(new Tile(h.Go, "Show me", 8, 0, Ui.Raised)); t.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; var row = t.Body.Min(0, Chip).Add(Kit.Row(8)); row.Add(Kit.Icon(h.Icon, 18, h.Ink)); row.Add(Kit.Label(h.Text, 16, Ui.Text)).Mid();
    }

    Tile Make(Order o)
    {
        bool answer = o.Kind == OrderKind.Answer; var price = Balance.PriceOf(Game.V.Me, o);
        var t = new Tile(() => Look(o), $"{Game.About(o)}\nCost: {Kit.CostText(price)}", 8, 0, Ui.Raised); t.Body.Min(0, Chip); var r = t.Body.Add(Kit.Row(7)); r.Add(Kit.Icon(Game.IconOf(o), 17, Ink(o)));
        var text = r.Add(Kit.Label(Game.Describe(o), 16, Ui.Text, Ui.Cond)).Mid(); float wide = Ui.Cond.GetStringSize(text.Text, fontSize: 16).X; if (wide > 250) { text.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; text.Min(250); }
        var x = r.Add(Kit.IconButton(answer ? "undo" : "close", () => { if (answer) { Game.Orders.Remove(o); Game.NextDecision(); } else Game.Cancel(o); }, answer ? "Answer differently" : "Take this order back", 22)).Mid(); x.FocusMode = FocusModeEnum.None; x.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Enabled;
        return t;
    }
    Color Ink(Order o) => o.Kind switch
    {
        OrderKind.Favor or OrderKind.Intimidate => Ui.Of(o.Color), OrderKind.SetQuota => Ui.Of(Caste.Red), OrderKind.Suborn or OrderKind.Duel or OrderKind.DeclareWar or OrderKind.OfferTruce when o.House >= 0 => Ui.Ink(Game.HouseOf(o.House)),
        OrderKind.March or OrderKind.IronRain when !Game.V.IsMine(o.Region) => Ui.Warn, OrderKind.PressClaim => Ui.Accent, _ => Ui.Dim,
    };
    /// <summary>Goes to the place where this order was given.</summary>
    void Look(Order o)
    {
        if (o.Region >= 0) Game.Select(o.Region, true);
        else if (o.Kind is OrderKind.Favor or OrderKind.Intimidate) Game.Get<HudColors>().Show(o.Color);
        else if (o.Kind == OrderKind.SetQuota) Game.Get<HudColors>().Show(Caste.Red);
        else if (o.Kind is OrderKind.Appoint or OrderKind.Reward) Game.Open(new CircleWindow());
        else if (o.Kind is OrderKind.Suborn or OrderKind.Duel or OrderKind.DeclareWar or OrderKind.OfferTruce) Game.Open(new RivalsWindow());
        else if (o.Kind == OrderKind.Screens) Game.Open(new NewsWindow());
        else if (o.Kind == OrderKind.Reform) Game.Open(new ReformsWindow());
    }

    /// <summary>One mark for each command, filled once it is used.</summary>
    partial class Pips : Control
    {
        readonly int all, used;
        public Pips() { }
        public Pips(int all, int used) { (this.all, this.used) = (all, used); CustomMinimumSize = new(all * 14 - 4, 10); MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw()
        {
            for (int i = 0; i < all; i++) { var c = new Vector2(i * 14 + 5, Size.Y / 2); if (i < used) DrawCircle(c, 5, Ui.Accent, true, -1, true); else DrawArc(c, 4.2f, 0, Mathf.Tau, 24, Ui.Accent, 1.5f, true); }
        }
    }
}

/// <summary>The way around the Solar System: every world of the match, who holds it, and where trouble is near.</summary>
public partial class HudWorlds : GamePanel
{
    const int Ball = 44; readonly HashSet<(int Turn, int Seat, World World)> seen = [];   // the warnings that have already caught the eye

    public override void _Ready() => Game.Resized += Refresh;
    public override void Refresh()
    {
        this.Clear(); var v = Game.V; var worlds = v.Worlds.ToList(); var glass = Kit.Glass(5); AddThemeStyleboxOverride("panel", glass); var row = this.Add(Kit.Row(2)); var here = Game.Map.Current;
        var all = row.Add(new Tile(() => Game.Map.ShowWorld(null), "The Solar System\nAll worlds of this match and the lanes between them.\nKey: 0", 6, 3, lit: here == null)); Title(Stack(all, Kit.Icon("solar", 32, here == null ? Ui.Accent : Ui.Dim)), "All worlds", here == null);
        foreach (var w in worlds) Planet(row, w, w == here);
        // The Solar System has nothing to unroll, so the switch waits until a world is on the screen.
        bool open = Game.Map.Flat, none = here == null; var flat = row.Add(new Tile(Game.Unroll, (open ? "Show globes\nRolls the maps up again." : "Show flat maps\nUnrolls the globe, so that you see all of a world at once.") + (none ? "\n!Go to a world first." : "") + "\nKey: M", 6, 3)); flat.Disabled = none;
        Title(Stack(flat, Kit.Icon(open ? "globe" : "map", 30, none ? Ui.Mute : Ui.Dim)), open ? "Globe" : "Flat map", false, none);
        if (Game.Size.X - GameScreen.OrdersWidth - GameScreen.EndWidth - GameScreen.Edge * 4 > 76 * (worlds.Count + 2) + 300) Legend(row);
    }
    static VBoxContainer Stack(Tile t, Control picture)
    {
        t.Min(70); var c = t.Body.Add(Kit.Col(1)); c.Alignment = BoxContainer.AlignmentMode.Center; var hold = c.Add(new CenterContainer().Min(58, Ball + 4)); hold.Add(picture); return c;
    }
    static void Title(VBoxContainer c, string text, bool on, bool off = false) { var l = c.Add(Kit.Label(text, 15, on ? Ui.Text : off ? Ui.Mute : Ui.Dim, Ui.CondSemi)); l.HorizontalAlignment = HorizontalAlignment.Center; }

    void Planet(Container row, World w, bool on)
    {
        var v = Game.V; var info = Lore.Of(w); var land = v.On(w).ToList(); int mine = land.Count(r => r.Owner == v.Seat); var threats = Threats(land).ToList(); List<RegionView> prey = v.Over ? [] : Game.Get<SidePanel>().Reach().Where(r => Lore.Regions[r.Id].World == w).Select(r => v.Regions[r.Id]).ToList(); bool throne = Lore.Regions[v.Throne].World == w;
        string held = mine == 0 ? $"You hold none of its {land.Count} provinces." : mine == land.Count ? $"All {land.Count} provinces are yours. {info.BonusText}" : $"You hold {mine} of {land.Count} provinces.";
        var others = land.Where(r => r.Owner != v.Seat).GroupBy(r => r.Owner).OrderByDescending(g => g.Count()).Select(g => $"{(g.Key == Region.Minor ? "minor Houses" : g.Key == Region.Rebels ? "the Rising" : Game.HouseName(g.Key))} {g.Count()}").ToList();
        var t = row.Add(new Tile(() => Game.Map.ShowWorld(w), $"{info.Name}\n{held}" + (others.Count > 0 ? $"\nOthers: {string.Join(", ", others)}." : "") + (throne ? $"\n{GameScreen.Upper(v.Prize)} can only be claimed from {Lore.InText(v.Throne)}." : "") + (mine == land.Count ? "" : "\n" + Hud.Whole(w)) + (Hud.Orbit(v, w) is { } fleets ? "\n" + fleets : "") + $"{(prey.Count > 0 ? $"\nYou could take {Few(prey)} this turn." : "")}\nKey: {(int)w + 1}{string.Concat(threats.Select(x => "\n!" + x))}", 6, 3, lit: on));
        var c = Stack(t, new Globe(w, Ball, on)); Title(c, info.Name, on || mine > 0); var bar = c.Add(new Shares(land.OrderBy(r => r.Owner == v.Seat ? -9 : r.Owner == Region.Minor ? 99 : r.Owner == Region.Rebels ? 98 : r.Owner).Select(r => Game.Map.OwnerColor(r.Owner)).ToList()));
        if (throne) { var k = t.Add(new Mark("claim", Ui.Warn)); k.Position = new(4, 2); }
        if (v.Worlds.Skip(1).Any() && v.Me.Orbit == w && v.Me.Alive) { var k = t.Add(new Mark("ship", Ui.Accent)); k.Position = new(4, throne ? 24 : 2); }
        if (threats.Count > 0) { var k = t.Add(new Mark("warning", Ui.Bad)); k.Position = new(50, 2); if (seen.Add((v.Turn, v.Seat, w))) k.Beat(); } if (prey.Count > 0) { var k = t.Add(new Mark("attack", Ui.Accent)); k.Position = new(50, threats.Count > 0 ? 24 : 2); }
        // A planet in the sky lights up together with its picture down here.
        t.MouseEntered += () => Game.Map.Hint(w); t.MouseExited += () => Game.Map.Hint(null);
    }
    /// <summary>What may soon cost the player something on these provinces, as far as they can know.</summary>
    IEnumerable<string> Threats(List<RegionView> land)
    {
        var v = Game.V; var mine = land.Where(r => r.Owner == v.Seat).ToList(); var angry = mine.Where(r => r.Rising >= Balance.NoticedFrom).OrderByDescending(r => r.Rising).ToList();
        if (angry.Count > 0) yield return $"The Rising is strong in {Few(angry)}.";
        foreach (var foe in v.Rivals.Where(r => r.Relation == Relation.War).Select(r => r.Seat).Prepend(Region.Rebels))
            if (mine.Where(r => v.Links(r.Id).Any(l => v.Regions[l].Owner == foe)).ToList() is { Count: > 0 } edge) yield return foe == Region.Rebels ? $"Rebels hold land next to {Few(edge)}." : $"You are at war with {Game.HouseName(foe)}, next to {Few(edge)}.";
    }
    static string Few(List<RegionView> list)
    {
        var names = list.Take(3).Select(r => Lore.InText(r.Id)).ToList(); if (list.Count > 3) names.Add($"{list.Count - 3} more");
        return names.Count == 1 ? names[0] : string.Join(", ", names.SkipLast(1)) + " and " + names[^1];
    }

    void Legend(Container row)
    {
        var v = Game.V; row.Add(Kit.Pad(8, 6, 8, 6)).Add(new ColorRect { Color = Ui.Line, CustomMinimumSize = new(1, 0) }.Quiet()); var grid = row.Add(new GridContainer { Columns = 2 }).Mid(); grid.AddThemeConstantOverride("h_separation", 14); grid.AddThemeConstantOverride("v_separation", 0);
        void One(string name, Color c, bool gone = false) { var x = grid.Add(Kit.Row(6)); x.Add(new Dot(c)).Mid(); x.Add(Kit.Label(name, 14, gone ? Ui.Mute : Ui.Text, Ui.Cond)); }
        One(Lore.Of(v.Me.Id).Name + " (you)", Ui.Accent); foreach (var r in v.Rivals.Where(r => r.Alive)) One(Lore.Of(r.Id).Name, Ui.Of(r.Id)); One("Minor Houses", Ui.Neutral); if (v.RisingPublic) One("The Rising", Ui.RebelRed);
        row.Add(Kit.Pad(4, 0, 4, 0));
    }

    /// <summary>The provinces of a world as one row of short bars in the colors of their owners.</summary>
    partial class Shares : Control
    {
        readonly List<Color> owners = [];
        public Shares() { }
        public Shares(List<Color> owners) { this.owners = owners; CustomMinimumSize = new(58, 6); }
        public override void _Draw() { float gap = owners.Count > 8 ? 1 : 2, w = Math.Min(10, (Size.X + gap) / owners.Count - gap), x = (Size.X - (w + gap) * owners.Count + gap) / 2; foreach (var c in owners) { DrawRect(new Rect2(x, 0, w, Size.Y), c); x += w + gap; } }
    }
    partial class Dot : Control
    {
        readonly Color ink;
        public Dot() { }
        public Dot(Color ink) { this.ink = ink; CustomMinimumSize = new(10, 10); }
        public override void _Draw() => DrawCircle(Size / 2, 5, ink, true, -1, true);
    }
    /// <summary>A small round mark on the corner of a world.</summary>
    partial class Mark : Control
    {
        readonly Texture2D? icon; readonly Color ink;
        public Mark() { }
        public Mark(string icon, Color ink) { this.icon = Ui.Icon(icon); this.ink = ink; Size = new(18, 18); MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
        /// <summary>Swells a few times when it appears, to catch the eye, and then keeps still.</summary>
        public void Beat() { PivotOffset = Size / 2; var t = CreateTween().SetLoops(3); t.TweenProperty(this, "scale", Vector2.One * 1.25f, .22f).SetTrans(Tween.TransitionType.Sine); t.TweenProperty(this, "scale", Vector2.One, .3f).SetTrans(Tween.TransitionType.Sine); }
        public override void _Draw() { DrawCircle(Size / 2, 10, new("0a101c"), true, -1, true); if (icon != null) DrawTextureRect(icon, new Rect2(2, 2, 14, 14), false, ink); }
    }

    /// <summary>A little lit globe, turned slowly by its shader, with a ring in the accent color around the world on the screen.</summary>
    partial class Globe : Control
    {
        static readonly Shader look = new() { Code = """
            shader_type canvas_item;
            uniform sampler2D map : source_color, repeat_enable, filter_linear_mipmap;
            uniform vec3 air : source_color; uniform float turn; uniform float ringed; uniform float rocks; uniform float fine;
            // Place and size of the stones around Ceres in the picture of the Belt.
            const vec3 STONES[6] = { vec3(0.66, 0.62, 0.23), vec3(-0.76, 0.46, 0.17), vec3(0.82, -0.20, 0.15), vec3(-0.56, -0.72, 0.21), vec3(0.32, -0.84, 0.13), vec3(-0.10, 0.86, 0.12) };
            void fragment() {
                vec2 p = (UV * 2.0 - 1.0) * (ringed > 0.5 ? 1.55 : 1.04);
                if (rocks > 0.5) { vec3 one = vec3(0.0, 0.0, 0.52); for (int i = 0; i < 6; i++) if (distance(p, STONES[i].xy) < STONES[i].z * 1.25) one = STONES[i]; p = (p - one.xy) / one.z; float a = atan(p.y, p.x) + one.x * 9.0; if (one.x != 0.0) p *= 1.0 + 0.13 * sin(a * 3.0) + 0.09 * sin(a * 5.0 + 1.0); }
                float r = length(p), px = fwidth(p.x);
                vec3 n = vec3(p.x, -p.y, sqrt(max(0.0, 1.0 - r * r))); float tilt = 0.32; vec3 m = vec3(n.x, n.y * cos(tilt) + n.z * sin(tilt), n.z * cos(tilt) - n.y * sin(tilt));
                float lon = atan(m.x, m.z) + turn + TIME * 0.06, lat = asin(clamp(m.y, -1.0, 1.0)); vec3 c = textureLod(map, vec2(lon / TAU + 0.5, 0.5 - lat / PI), fine).rgb;
                float sun = smoothstep(-0.25, 0.95, dot(n, normalize(vec3(-0.55, 0.55, 0.62)))); c = c * (0.10 + 1.45 * sun) + air * pow(1.0 - n.z, 3.0) * (0.15 + sun) * 0.9;
                COLOR = vec4(c, smoothstep(1.0, 1.0 - px * 1.5, r));
                if (ringed > 0.5) {
                    vec2 q = vec2(p.x * 0.94 + p.y * 0.34, (p.y * 0.94 - p.x * 0.34) / 0.30); float d = length(q), band = smoothstep(1.18, 1.24, d) * smoothstep(1.52, 1.46, d) * (0.55 + 0.45 * smoothstep(0.0, 0.03, abs(d - 1.37)));
                    band *= q.y > 0.0 || r > 1.0 ? 1.0 : 0.0; COLOR = vec4(mix(COLOR.rgb, vec3(0.86, 0.78, 0.62), band), max(COLOR.a, band));
                }
            }
            """ };
        static readonly Dictionary<World, ShaderMaterial> skins = [];
        readonly bool on;
        public Globe() { }
        public Globe(World w, int size, bool on)
        {
            this.on = on; CustomMinimumSize = new(size, size); MouseFilter = MouseFilterEnum.Ignore;
            if (!skins.TryGetValue(w, out var skin))
            {
                var art = MapArt.Of(w); skins[w] = skin = new ShaderMaterial { Shader = look }; skin.SetShaderParameter("map", MapArt.Now<Texture2D>(MapArt.SmallPath(art.Art))!); skin.SetShaderParameter("air", art.Air);
                skin.SetShaderParameter("turn", MapGeo.Rad(art.FlatLon)); skin.SetShaderParameter("ringed", w == World.Saturn ? 1f : 0f); skin.SetShaderParameter("rocks", w == World.Belt ? 1f : 0f); skin.SetShaderParameter("fine", 2.2f);
            }
            this.Add(new ColorRect { Material = skin }).Fill().Quiet();
        }
        public override void _Draw() { if (on) DrawArc(Size / 2, Size.X / 2 + 3, 0, Mathf.Tau, 48, Ui.Accent, 2, true); }
    }
}

/// <summary>The one button that moves time forward.</summary>
public partial class HudEndTurn : GamePanel
{
    public override void Refresh()
    {
        this.Clear(); AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); var v = Game.V; int left = Checker.Left(v, Game.Orders).Command; bool soft = left > 0 && !v.Over; var ink = soft ? Ui.Accent : new Color("0a0f1a");
        var tip = v.Over ? "Final result\nShows who won, and how every House did." : "End turn\nEvery House carries out its orders at the same time." + (soft ? $"\nYou have {left} {(left == 1 ? "command" : "commands")} left. Commands you do not use are lost." : "") + (Checker.ClaimProblem(v) == null && !v.Me.Claiming && Game.Orders.All(o => o.Kind != OrderKind.PressClaim) ? $"\nYou could claim {v.Prize} now." : "");
        var t = this.Add(new Tile(() => { if (v.Over) Dialogs.End(Game); else Game.EndTurn(); }, tip, 14, 8));
        foreach (var s in new[] { "normal", "hover", "pressed" })
        {
            var b = Kit.Glass(0); b.BgColor = soft ? s == "normal" ? Ui.Glass : s == "hover" ? Ui.Raised : Ui.Panel : s == "normal" ? Ui.Accent : s == "hover" ? Ui.Accent.Lightened(.18f) : Ui.Accent.Darkened(.15f); b.BorderColor = Ui.Accent; b.SetBorderWidthAll(soft ? 2 : 0); t.AddThemeStyleboxOverride(s, b);
        }
        var row = t.Body.Add(Kit.Row(12)); row.Alignment = BoxContainer.AlignmentMode.Center; row.Add(Kit.Icon(v.Over ? "claim" : "endturn", 28, ink)); var col = row.Add(Kit.Col(-2)).Mid();
        col.Add(Kit.Label(v.Over ? "Final result" : "End turn", 24, soft ? Ui.Text : ink, Ui.Semi)); if (soft) col.Add(Kit.Label($"{left} {(left == 1 ? "command" : "commands")} left", 15, Ui.Accent, Ui.Medium)); if (!v.Over) row.Add(Hud.Key("Enter", ink));
    }
}
