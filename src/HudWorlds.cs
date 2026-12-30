using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The way around the Solar System, drawn like the charts of the books: the Sun at the left edge, one thin line, and on it every world of the match in true order.
/// Under each stands who holds how much of it, one tick for a province. Where the match has only few worlds, their provinces hang on the rest of the line like standards, each with its name.
/// </summary>
public partial class HudWorlds : GamePanel
{
    /// <summary>The height of the line, of the names and of the ticks below them, and the widths of the Sun, of the switch at the end and of the least that the provinces need.</summary>
    const int Axis = 43, Names = 79, Ticks = 83, Sun = 100, Switch = 60, Least = 250;
    /// <summary>All eight names have to stand beside each other, also in a small window.</summary>
    static int Lettering => Hud.Tight ? 14 : 13;
    readonly HashSet<(int Turn, int Seat, World World)> seen = [];   // the warnings that have already caught the eye

    public override void _Ready() { Game.Resized += Refresh; AddThemeStyleboxOverride("panel", Kit.Shared("worlds", () => Kit.Glass(0))); }
    public override void Refresh()
    {
        this.Clear(); var v = Game.V; var here = Game.Map.Current; var worlds = Hud.Chart.Where(v.Worlds.Contains).ToList(); var on = this.Add(new Control { ClipContents = true }).Quiet(); const int wide = GameScreen.WorldsWidth - 2;
        T Put<T>(T c, float x, float w) where T : Control { c.Position = new(x, 0); c.CustomMinimumSize = c.Size = new(w, GameScreen.BottomHeight - 2); return on.Add(c); }
        var line = on.Add(new ColorRect { Color = new(1, 1, 1, .34f) }).Quiet(); (line.Position, line.Size) = (new(36, Axis), new(wide - Switch - 36, 1));
        Put(new Star(here == null, () => Game.Map.ShowWorld(null)), 0, Sun);

        // Every world gets as much room as its name. What is left goes to the provinces, or is spread between the worlds.
        var room = worlds.Select(w => Math.Max(Hud.Tight ? 45 : 54, Ui.Head.GetStringSize(Short(w), fontSize: Lettering).X + 9)).ToList(); float spare = wide - Sun - Switch - room.Sum(); bool land = spare >= Least; float air = land ? worlds.Count < 3 ? 26 : 10 : spare / worlds.Count, x = Sun;
        // A planet in the sky lights up together with its picture down here.
        for (int i = 0; i < worlds.Count; i++) { var w = worlds[i]; var p = Put(Make(w, here == w), x, room[i] + air); p.MouseEntered += () => Game.Map.Hint(w); p.MouseExited += () => Game.Map.Hint(null); x += room[i] + air; }
        if (land) Put(new Provinces(Game, here), x + 14, wide - Switch - x - 22);

        // The Solar System has nothing to unroll, so the switch waits until a world is on the screen.
        bool open = Game.Map.Flat, none = here == null; var flat = Put(new Tile(Game.Unroll, (open ? "Show globes\nRolls the maps up again." : "Show flat maps\nUnrolls the globe, so that you see all of a world at once.") + (none ? "\n!Go to a world first." : "") + "\nKey: M", 0, 0), wide - Switch, Switch); flat.Disabled = none;
        var face = flat.Body.Add(new Control()).Quiet(); var icon = face.Add(Kit.Icon(open ? "globe" : "map", 26, none ? Ui.Mute : Ui.Text)); (icon.Position, icon.Size) = (new(Switch / 2 - 13, Axis - 13), new(26, 26)); var name = face.Add(Hud.Label(open ? "Globe" : "Flat map", 14, none ? Ui.Mute : Ui.Dim, Ui.CondSemi)); name.HorizontalAlignment = HorizontalAlignment.Center; (name.Position, name.Size) = (new(0, Names - 14), new(Switch, 18));
        var wall = on.Add(new ColorRect { Color = Ui.Faint }).Quiet(); (wall.Position, wall.Size) = (new(wide - Switch, 0), new(1, GameScreen.BottomHeight));
    }
    static string Short(World w) => w == World.Belt ? "Belt" : Lore.Of(w).Name;

    Planet Make(World w, bool on)
    {
        var v = Game.V; var info = Lore.Of(w); var land = v.On(w).ToList(); int mine = land.Count(r => r.Owner == v.Seat); var threats = Threats(land).ToList(); var prey = Prey(w); bool throne = Lore.Regions[v.Throne].World == w;
        string held = mine == 0 ? $"You hold none of its {land.Count} provinces." : mine == land.Count ? $"All {land.Count} provinces are yours. {info.BonusText}" : $"You hold {mine} of {land.Count} provinces.";
        var others = land.Where(r => r.Owner != v.Seat).GroupBy(r => r.Owner).OrderByDescending(g => g.Count()).Select(g => $"{(g.Key == Region.Minor ? "minor Houses" : g.Key == Region.Rebels ? "the Rising" : Game.HouseName(g.Key))} {g.Count()}").ToList();
        string tip = $"{info.Name}\n{held}" + (others.Count > 0 ? $"\nOthers: {string.Join(", ", others)}." : "") + (throne ? $"\n{GameScreen.Upper(v.Prize)} can only be claimed from {Lore.InText(v.Throne)}." : "") + (mine == land.Count ? "" : "\n" + Hud.Whole(w)) + (Hud.Orbit(v, w) is { } fleets ? "\n" + fleets : "") + $"{(prey.Count > 0 ? $"\nYou could take {Few(prey)} this turn." : "")}\nKey: {(int)w + 1}{string.Concat(threats.Select(x => "\n!" + x))}";
        var p = new Planet(w, Short(w), on, mine > 0, v.Worlds.Skip(1).Any() ? [.. Sorted(v, land).Select(r => Game.Map.OwnerColor(r.Owner))] : [], () => Game.Map.ShowWorld(w), tip); List<Mark> marks = [];
        if (throne) marks.Add(new("citadel", Ui.Silver)); if (v.Worlds.Skip(1).Any() && v.Me.Orbit == w && v.Me.Alive) marks.Add(new("ship", Ui.Accent)); if (prey.Count > 0) marks.Add(new("attack", Ui.Text)); if (threats.Count > 0) { var k = new Mark("warning", Ui.Bad); marks.Add(k); if (seen.Add((v.Turn, v.Seat, w))) k.Beat(); }
        p.Marks = marks; p.Ledger = () =>
        {
            var col = MapTip.About(v, w); if (throne) MapTip.Tell(col, $"{GameScreen.Upper(v.Prize)} can only be claimed from {Lore.InText(v.Throne)}."); if (prey.Count > 0) MapTip.Tell(col, $"You could take {Few(prey)} this turn.");
            foreach (string x in threats) MapTip.Tell(col, x, Ui.Bad); var foot = col.Add(Kit.Row(8)); foot.Add(Kit.Label("Key", 14, Ui.Dim)); foot.Add(Kit.Label($"{(int)w + 1}", 16, Ui.Text, Ui.CondBold)); return col;
        };
        return p;
    }
    List<RegionView> Prey(World? w) => Game.V.Over ? [] : [.. Game.Get<SidePanel>().Reach().Where(r => w == null || Lore.Regions[r.Id].World == w).Select(r => Game.V.Regions[r.Id])];
    /// <summary>The player first, then the rivals, the Rising and the minor Houses.</summary>
    static IEnumerable<RegionView> Sorted(PlayerView v, IEnumerable<RegionView> land) => land.OrderBy(r => r.Owner == v.Seat ? -9 : r.Owner == Region.Minor ? 99 : r.Owner == Region.Rebels ? 98 : r.Owner);
    /// <summary>What may soon cost the player something on these provinces, as far as they can know.</summary>
    IEnumerable<string> Threats(List<RegionView> land)
    {
        var v = Game.V; var mine = land.Where(r => r.Owner == v.Seat).ToList(); var angry = mine.Where(r => r.Rising >= Balance.NoticedFrom).OrderByDescending(r => r.Rising).ToList();
        if (angry.Count > 0) yield return $"The Rising is strong in {Few(angry)}.";
        foreach (var foe in v.Rivals.Where(r => r.Relation == Relation.War).Select(r => r.Seat).Prepend(Region.Rebels))
            if (mine.Where(r => v.Links(r.Id).Any(l => v.Regions[l].Owner == foe)).ToList() is { Count: > 0 } edge) yield return foe == Region.Rebels ? $"Rebels hold land next to {Few(edge)}." : $"You are at war with {Game.HouseName(foe)}, next to {Few(edge)}.";
    }
    public static string Few(List<RegionView> list)
    {
        var names = list.Take(3).Select(r => Lore.InText(r.Id)).ToList(); if (list.Count > 3) names.Add($"{list.Count - 3} more");
        return names.Count == 1 ? names[0] : string.Join(", ", names.SkipLast(1)) + " and " + names[^1];
    }


    static readonly StyleBoxEmpty bare = new();
    static T Bare<T>(T t) where T : Button { foreach (var s in Kit.States) t.AddThemeStyleboxOverride(s, bare); return t; }

    /// <summary>The Sun, cut by the edge of the chart. It leads to all worlds.</summary>
    partial class Star : Tile
    {
        static readonly Shader look = new() { Code = """
            shader_type canvas_item;
            float dot2(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5); }
            float grain(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(dot2(i), dot2(i + vec2(1, 0)), f.x), mix(dot2(i + vec2(0, 1)), dot2(i + 1.0), f.x), f.y); }
            void fragment() {
                vec2 p = (UV - 0.5) * 2.7; float r = length(p), px = fwidth(p.x); vec2 q = p * (1.0 + 0.35 * r * r) * 7.0; float g = grain(q + vec2(TIME * 0.05, 0.0)) * 0.6 + grain(q * 2.3 - vec2(0.0, TIME * 0.07)) * 0.4;
                vec3 c = mix(vec3(1.0, 0.965, 0.84), vec3(0.98, 0.70, 0.30), smoothstep(0.35, 1.0, r)) * (0.90 + 0.18 * g); float disc = 1.0 - smoothstep(1.0 - px, 1.0 + px, r);
                float glow = exp(-max(0.0, r - 1.0) * 9.0) * 0.38 * smoothstep(1.35, 1.1, r); COLOR = vec4(mix(vec3(1.0, 0.72, 0.36), c, disc), max(disc, glow));
            }
            """ };
        static readonly ShaderMaterial skin = new() { Shader = look }; const float R = 50; static readonly Vector2 at = new(-14, Axis);
        readonly bool on;
        public Star() { }
        public Star(bool on, Action go) : base(go, "The Solar System\nAll worlds of this match and the lanes between them.\nKey: 0", 0, 0) { this.on = on; Bare(this); var ball = this.Add(new ColorRect { Material = skin }).Quiet(); float s = R * 2.7f; (ball.Position, ball.Size) = (at - new Vector2(s, s) / 2, new(s, s)); }
        public override void _Draw()
        {
            if (Kind is { } ring) DrawArc(at, R + 6, -1.2f, 1.2f, 40, ring, on ? 2 : 1.2f, true); DrawString(Ui.CondSemi, new(33, Names), "All worlds", fontSize: Hud.Fine(14), modulate: on || IsHovered() ? Ui.Text : Ui.Dim);
        }
        Color? Kind => on ? Ui.Accent : IsHovered() ? new(1, 1, 1, .7f) : null;
    }

    /// <summary>One world on the line: its picture, its name, a tick for every province in the color of its owner, and small marks above it. The one on the screen has a ring in the metal of the House.</summary>
    partial class Planet : Tile
    {
        /// <summary>Not to scale, or nobody would see Luna beside Jupiter. But the great ones are the great ones.</summary>
        static float Radius(World w) => w switch { World.Jupiter => 16, World.Saturn => 12.5f, World.Earth => 13, World.Venus => 12.5f, World.Mars => 12, World.Belt => 7, _ => 9 };
        readonly World w; readonly string name = ""; readonly bool on, mine; readonly List<Color> owners = [];
        public List<Mark> Marks = [];
        public Planet() { }
        public Planet(World w, string name, bool on, bool mine, List<Color> owners, Action go, string tip) : base(go, tip, 0, 0) { (this.w, this.name, this.on, this.mine, this.owners) = (w, name, on, mine, owners); Bare(this); }
        public override void _Ready()
        {
            float x = Size.X / 2, d = Radius(w) * 2 * (w == World.Saturn ? 1.55f : 1.04f); var ball = this.Add(new Globe(w)); (ball.Position, ball.Size) = (new(x - d / 2, Axis + .5f - d / 2), new(d, d));
            for (int i = 0; i < Marks.Count; i++) { this.Add(Marks[i]).Position = new(MathF.Round(x - Marks.Count * 8 + i * 16), 4); }
        }
        public override void _Draw()
        {
            float x = Size.X / 2, r = Radius(w) + (w == World.Saturn ? 8 : 5.5f); var at = new Vector2(x, Axis + .5f); bool hot = IsHovered();
            // The Belt is a border, so its stones lie across the line.
            if (w == World.Belt) { var dice = new Random(4); for (int i = 0; i < 46; i++) { float y = (dice.NextSingle() * 2 - 1) * 23, far = (dice.NextSingle() + dice.NextSingle() - 1) * 13 + y * y * .012f; DrawCircle(at + new Vector2(far, y), .5f + dice.NextSingle() * .9f, new(.86f, .84f, .80f, .25f + dice.NextSingle() * .5f), true, -1, true); } r = 13; }
            if (on || hot) DrawArc(at, r, 0, Mathf.Tau, 64, on ? Ui.Accent : new(1, 1, 1, .7f), on ? 2 : 1.2f, true);
            float wide = Ui.Head.GetStringSize(name, fontSize: Lettering).X; DrawString(Ui.Head, new(MathF.Round(x - wide / 2), Names), name, fontSize: Lettering, modulate: on || hot ? Ui.Text : mine ? new("c9cbcf") : new("93969d"));
            float step = Math.Clamp(MathF.Floor((Size.X - 8) / Math.Max(1, owners.Count)), 3, 5), left = MathF.Round(x - (step * owners.Count - 1) / 2); for (int i = 0; i < owners.Count; i++) DrawRect(new Rect2(left + i * step, Ticks, step - 1, 5), owners[i]);
        }
    }

    /// <summary>The provinces of the world on the screen as standards on the line, sorted by who holds them. Those of the player are in full color. Where there are too many for their names, they are plain bars. A click goes to one of them.</summary>
    partial class Provinces : Control
    {
        const int Apart = 12; const float Room = 17; int Top => named ? Axis - 25 : Axis - 14; int Tall => named ? 47 : 29;
        readonly GameScreen g = null!; readonly List<(RegionView Land, float X)> beads = []; readonly List<(int Owner, int Count, float From, float To)> groups = []; readonly List<RegionView> prey = []; int over = -1; float step; bool named;
        public Provinces() { }
        public Provinces(GameScreen g, World? here)
        {
            this.g = g; TextureFilter = TextureFilterEnum.LinearWithMipmaps; prey = g.V.Over ? [] : [.. g.Get<SidePanel>().Reach().Select(r => g.V.Regions[r.Id])]; land = [.. Sorted(g.V, here is { } w ? g.V.On(w) : g.V.Regions)]; MouseExited += () => Point(-1);
        }
        public override void _Ready() => Lay();
        readonly List<RegionView> land = [];
        void Lay()
        {
            beads.Clear(); groups.Clear(); var all = land.GroupBy(r => r.Owner).ToList(); step = Math.Min(30, (Size.X - Apart * (all.Count - 1)) / land.Count); if (step >= Room) step = MathF.Floor(step); named = step >= Room; float x = (Size.X - step * land.Count - Apart * (all.Count - 1)) / 2;
            x = MathF.Round(x); foreach (var part in all) { float from = x; foreach (var r in part) { beads.Add((r, x)); x += step; } groups.Add((part.Key, part.Count(), from, x)); x += Apart; }
        }
        Rect2 Box(int i) { float wide = named ? step - 4 : Math.Clamp(MathF.Round(step * .45f), 4, 11); return new(MathF.Round(beads[i].X + (step - wide) / 2), Top, wide, Tall); }
        int At(Vector2 p) => beads.FindIndex(b => p.X >= b.X && p.X < b.X + step && p.Y >= Top - 18 && p.Y <= Top + Tall + 3);
        void Point(int i) { if (i == over) return; over = i; MouseDefaultCursorShape = i < 0 ? CursorShape.Arrow : CursorShape.PointingHand; QueueRedraw(); }
        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouseMotion m) Point(At(m.Position)); else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b && At(b.Position) is >= 0 and var i) { AcceptEvent(); g.Select(beads[i].Land.Id, true); }
        }
        public override string _GetTooltip(Vector2 p)
        {
            if (At(p) is >= 0 and var i) { var r = beads[i].Land; return $"^{GameScreen.Place(r.Id)}\n{g.OwnerName(r.Id)}. {(r.Troops is { } n ? n == 1 ? "1 legion." : $"{n} legions." : "Nobody can say how many legions stand there.")}" + (r.Id == g.V.Throne ? $"\n{GameScreen.Upper(g.V.Prize)} can only be claimed from here." : "") + (prey.Contains(r) ? "\nYou could take it this turn." : "") + (Angry(r) ? "\n!The Rising is strong here." : ""); }
            var part = groups.Find(x => p.X >= x.From - 4 && p.X <= x.To + 4 && p.Y > Top + Tall); return part.Count == 0 ? "" : $"^{Who(part.Owner)}\nHolds {part.Count} of {land.Count} provinces.";
        }
        public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text);
        string Who(int owner) => owner switch { Region.Minor => "Minor Houses", Region.Rebels => "The Rising", _ => g.HouseName(owner) };
        bool Angry(RegionView r) => r.Owner == g.V.Seat && r.Rising >= Balance.NoticedFrom;
        /// <summary>The name of a province as it fits on a standard: only the word that nobody could confuse.</summary>
        static string Spine(int id) => id switch { Lore.SouthernIce => "The Ice", Lore.Serenity => "Serenity", Lore.Flaminius => "Docks", _ => GameScreen.Place(id) is var n && n.StartsWith("The ") ? n[4..] : n.StartsWith("Mare ") ? n[5..] : n.Split(' ') is [var one, "Mons" or "Station" or "Shipyards" or "Dockyards"] ? one : n };
        public override void _Draw()
        {
            void Icon(string name, Vector2 at, float size, Color ink) => DrawTextureRect(Ui.Icon(name), new Rect2(at - new Vector2(size, size) / 2, size, size), false, ink);
            for (int i = 0; i < beads.Count; i++)
            {
                var r = beads[i].Land; var box = Box(i); var hue = g.Map.OwnerColor(r.Owner); bool picked = g.Selected == r.Id, hot = over == i, mine = r.Owner == g.V.Seat;
                if (named)
                {
                    var cloth = mine ? hue : Ui.Raised.Lerp(hue, .22f); if (hot) cloth = cloth.Lightened(.2f); if (picked) DrawRect(box.Grow(1.5f), Ui.Text, false, 1); DrawRect(box, cloth); DrawRect(new Rect2(box.Position, box.Size.X, 3), mine ? hue.Lightened(.35f) : hue);
                    string name = Spine(r.Id); int size = Hud.Tight ? 14 : 13; float words = Ui.CondSemi.GetStringSize(name, fontSize: size).X, tight = Math.Min(1, (Tall - 9) / words); words *= tight; DrawSetTransform(new(MathF.Round(box.GetCenter().X - 4.5f), MathF.Round(box.Position.Y + 3 + (Tall - 3 - words) / 2)), MathF.PI / 2, new(tight, 1)); DrawString(Ui.CondSemi, default, name, fontSize: size, modulate: mine ? Hud.On(cloth) : Ui.Text); DrawSetTransform(default);
                }
                else { DrawRect(box, hot ? hue.Lightened(.25f) : hue); if (picked || hot) DrawRect(box.Grow(2.5f), picked ? Ui.Text : new(1, 1, 1, .6f), false, 1); }
                List<(string, Color)> marks = []; if (r.Id == g.V.Throne) marks.Add(("citadel", Ui.Silver)); if (Angry(r)) marks.Add(("warning", Ui.Bad)); else if (prey.Contains(r)) marks.Add(("attack", Ui.Text)); for (int k = 0; k < marks.Count; k++) Icon(marks[k].Item1, new(box.GetCenter().X + (k - (marks.Count - 1) / 2f) * 14, named ? 9 : Top - 11), 15, marks[k].Item2);
            }
            foreach (var (owner, n, from, to) in groups)
            {
                // Whose they are, how many, and the name where there is room for it.
                string who = owner switch { Region.Minor => "Minor", Region.Rebels => "Rising", _ => Lore.Of(g.HouseOf(owner)).Name }; int size = Hud.Fine(14); float W(string t) => Ui.CondSemi.GetStringSize(t, fontSize: size).X; float mid = (from + to) / 2; bool fits = 26 + W($"{n}") + W(who) <= to - from + Apart - 4; float all = 22 + W($"{n}") + (fits ? 4 + W(who) : 0), x = MathF.Round(mid - all / 2); var at = new Vector2(x + 9, Names - 5); var ink = owner == g.V.Seat ? Ui.Text : Ui.Dim;
                if (owner >= 0) Shield.Paint(this, g.HouseOf(owner), at + new Vector2(0, 1), 22); else Icon(owner == Region.Rebels ? "rising" : "minor", at, 17, g.Map.OwnerColor(owner)); DrawString(Ui.CondBold, new(x + 22, Names), $"{n}", fontSize: size, modulate: Ui.Text); if (fits) DrawString(Ui.CondSemi, new(x + 26 + W($"{n}"), Names), who, fontSize: size, modulate: ink);
            }
        }
    }

    /// <summary>A small mark above a world.</summary>
    partial class Mark : Control
    {
        readonly Texture2D? icon; readonly Color ink;
        public Mark() { }
        public Mark(string icon, Color ink) { this.icon = Ui.Icon(icon); this.ink = ink; Size = new(15, 15); MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
        /// <summary>Swells a few times when it appears, to catch the eye, and then keeps still.</summary>
        public void Beat() => Ready += () => { PivotOffset = Size / 2; var t = CreateTween().SetLoops(3); t.TweenProperty(this, "scale", Vector2.One * 1.4f, .22f).SetTrans(Tween.TransitionType.Sine); t.TweenProperty(this, "scale", Vector2.One, .3f).SetTrans(Tween.TransitionType.Sine); };
        public override void _Draw() { if (icon != null) DrawTextureRect(icon, new Rect2(default, Size), false, ink); }
    }

    /// <summary>A little lit globe, turned slowly by its shader.</summary>
    partial class Globe : Control
    {
        static readonly Shader look = new() { Code = """
            shader_type canvas_item;
            uniform sampler2D map : source_color, repeat_enable, filter_linear_mipmap;
            uniform vec3 air : source_color; uniform float turn; uniform float ringed; uniform float fine;
            void fragment() {
                vec2 p = (UV * 2.0 - 1.0) * (ringed > 0.5 ? 1.55 : 1.04);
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
        public Globe() { }
        public Globe(World w)
        {
            MouseFilter = MouseFilterEnum.Ignore;
            if (!skins.TryGetValue(w, out var skin))
            {
                var art = MapArt.Of(w); skins[w] = skin = new ShaderMaterial { Shader = look }; skin.SetShaderParameter("map", MapArt.Now<Texture2D>(MapArt.SmallPath(art.Art))!); skin.SetShaderParameter("air", art.Air);
                skin.SetShaderParameter("turn", MapGeo.Rad(art.FlatLon)); skin.SetShaderParameter("ringed", w == World.Saturn ? 1f : 0f); skin.SetShaderParameter("fine", 2.6f);
            }
            this.Add(new ColorRect { Material = skin }).Fill().Quiet();
        }
    }
}
