using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public partial class MenuScreen : Control
{
    public Main Main = null!;
    HouseId house = HouseId.Augustus; int rivals = 1, turns = 40; Difficulty difficulty = Difficulty.Fair;
    readonly HashSet<HouseId> friends = [];
    Container body = null!;

    public override void _Ready()
    {
        var split = this.Add(Ui.Row(0)).Fill();
        var left = split.Add(new MarginContainer { CustomMinimumSize = new Vector2(560, 0) }).Grow(true, true);
        foreach (var m in new[] { "left", "right", "top", "bottom" }) left.AddThemeConstantOverride("margin_" + m, 56);
        var intro = left.Add(Ui.Col(14)); intro.Alignment = BoxContainer.AlignmentMode.Center;
        intro.Add(new Planet { CustomMinimumSize = new Vector2(0, 300) }).Grow();
        intro.Add(Ui.Label("Red Rising: Mars", 50, Ui.Text, Ui.Title));
        intro.Add(Ui.Label("The ArchGovernor is dead. Take Mars, and the Sovereign's seat is within reach. Lose the people beneath you, and there will be no seat left to take.", 19, Ui.Dim, wrap: true));
        var buttons = intro.Add(Ui.Row(10));
        if (LocalMatch.Exists(LocalMatch.AutoSave)) buttons.Add(Ui.Button("Continue last match", () => Load(LocalMatch.AutoSave)));
        if (LocalMatch.Exists("save")) buttons.Add(Ui.Button("Load saved match", () => Load("save")));
        buttons.Add(Ui.Button("Quit", () => GetTree().Quit()));
        intro.Add(problem = Ui.Label("", 16, Ui.Bad, wrap: true));

        var right = split.Add(new PanelContainer { CustomMinimumSize = new Vector2(700, 0) }).Grow(true, true);
        right.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, 36, null, 0, 0));
        body = right.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Add(Ui.Col(12)).Grow(true, true);
        Build();
    }
    Label problem = null!;
    void Load(string name)
    {
        try { Main.Start(LocalMatch.Load(name)); }
        catch (Exception e) { GD.PushWarning(e.ToString()); problem.Text = "That save could not be opened. It may come from another version of the game."; }
    }

    void Choices<T>(string title, IEnumerable<(T Value, string Name)> items, Func<T, bool> chosen, Action<T> pick)
    {
        body.Add(Ui.Label(title, 17, Ui.Gold, Ui.Head)); var row = body.Add(Ui.Flow(8));
        foreach (var (value, name) in items)
        {
            var b = row.Add(Ui.Button(name, () => { pick(value); Build(); }));
            if (chosen(value)) Mark(b);
        }
    }
    static void Mark(Button b) { foreach (var s in new[] { "normal", "hover" }) { var x = Ui.Box(new Color("4a2a1c"), 0, Ui.Gold, 2); x.ContentMarginLeft = x.ContentMarginRight = 12; x.ContentMarginTop = x.ContentMarginBottom = 6; b.AddThemeStyleboxOverride(s, x); } }

    void Build()
    {
        body.Clear();
        body.Add(Ui.Label("New match", 30, Ui.Text, Ui.Title));
        body.Add(Ui.Label("Your House", 17, Ui.Gold, Ui.Head));
        var grid = body.Add(new GridContainer { Columns = 2 }).Grow(); grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var h in Lore.Houses)
        {
            var b = grid.Add(new Button { CustomMinimumSize = new Vector2(300, 132), ClipContents = true }).Grow();
            if (house == h.Id) Mark(b);
            b.Pressed += () => { house = h.Id; friends.Remove(h.Id); Build(); };
            var pad = b.Add(new MarginContainer { MouseFilter = MouseFilterEnum.Ignore }).Fill(); foreach (var m in new[] { "left", "right", "top", "bottom" }) pad.AddThemeConstantOverride("margin_" + m, 12);
            var row = pad.Add(Ui.Row(14)); row.MouseFilter = MouseFilterEnum.Ignore; row.Add(new Sigil(h.Id, 58));
            var col = row.Add(Ui.Col(2)).Grow(); col.MouseFilter = MouseFilterEnum.Ignore; col.Alignment = BoxContainer.AlignmentMode.Center;
            foreach (var l in new[] { Ui.Label(h.Name, 21, Ui.Of(h.Id), Ui.Title), Ui.Label(h.Strength, 14, Ui.Text, wrap: true), Ui.Label(h.Problem, 14, Ui.Dim, wrap: true) }) { l.MouseFilter = MouseFilterEnum.Ignore; col.Add(l); }
        }
        Choices("Rival Houses", new[] { (1, "One"), (2, "Two"), (3, "Three") }, v => v == rivals, v => { rivals = v; while (friends.Count > rivals) friends.Remove(friends.First()); });

        body.Add(Ui.Label("Match length", 17, Ui.Gold, Ui.Head));
        var presets = body.Add(Ui.Flow(8));
        foreach (var (n, name) in new[] { (20, "Short"), (40, "Standard"), (80, "Long"), (150, "Epic") }) { var b = presets.Add(Ui.Button($"{name}, {n} turns", () => { turns = n; Build(); })); if (turns == n) Mark(b); }
        var line = body.Add(Ui.Row(12)); var count = Ui.Label($"{turns} turns", 16, Ui.Text, Ui.Semi); count.CustomMinimumSize = new Vector2(84, 0);
        var slide = line.Add(new HSlider { MinValue = 15, MaxValue = 200, Step = 5, Value = turns, SizeFlagsVertical = SizeFlags.ShrinkCenter }).Grow(); line.Add(count);
        slide.ValueChanged += v => { turns = (int)v; count.Text = $"{turns} turns"; };
        slide.DragEnded += _ => Build();

        Choices("Computer Houses", new[] { (Difficulty.Gentle, "Gentle"), (Difficulty.Fair, "Fair"), (Difficulty.Harsh, "Harsh") }, v => v == difficulty, v => difficulty = v);

        body.Add(Ui.Label("Friends at this computer", 17, Ui.Gold, Ui.Head));
        body.Add(Ui.Label("They play a rival House and take turns at the same screen. Online play comes later.", 15, Ui.Dim, wrap: true));
        var who = body.Add(Ui.Flow(8));
        foreach (var h in Lore.Houses.Where(h => h.Id != house))
        {
            var b = who.Add(Ui.Button(h.Name, () => { if (!friends.Remove(h.Id)) friends.Add(h.Id); rivals = Math.Max(rivals, friends.Count); Build(); }));
            if (friends.Contains(h.Id)) Mark(b);
        }
        body.Add(Ui.Gap(4));
        body.Add(Ui.Button("Begin", Begin, main: true)).AddThemeFontSizeOverride("font_size", 20);
    }

    void Begin()
    {
        ulong seed = (ulong)Random.Shared.NextInt64();
        var others = Lore.Houses.Select(h => h.Id).Where(h => h != house && !friends.Contains(h)).ToList(); new Rng(seed).Shuffle(others);
        var seats = new List<Seat> { new(house, true) };
        seats.AddRange(friends.Select(f => new Seat(f, true))); seats.AddRange(others.Take(rivals - friends.Count).Select(o => new Seat(o, false)));
        Main.Start(LocalMatch.New(new MatchConfig { Seed = seed, Turns = turns, Difficulty = difficulty, Seats = seats }));
    }

    partial class Planet : Control
    {
        const string Code = """
            shader_type canvas_item;
            float h(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
            float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f); return mix(mix(h(i), h(i+vec2(1,0)), f.x), mix(h(i+vec2(0,1)), h(i+vec2(1,1)), f.x), f.y); }
            float fbm(vec2 p) { float a = 0.5, s = 0.0; for (int i = 0; i < 6; i++) { s += a*n(p); p = p*2.03 + 7.1; a *= 0.5; } return s; }
            void fragment() {
                vec2 p = UV * 2.0 - 1.0; float r = length(p);
                vec3 q = vec3(p, sqrt(max(0.0, 1.0 - r*r)));
                vec2 s = vec2(atan(q.x, q.z) * 1.6 + TIME * 0.012, q.y * 2.2);
                float t = fbm(s * 2.4 + fbm(s * 3.0));
                vec3 land = mix(vec3(0.32, 0.12, 0.07), vec3(0.80, 0.42, 0.24), smoothstep(0.3, 0.75, t));
                vec3 c = mix(vec3(0.09, 0.20, 0.23), land, smoothstep(0.42, 0.45, t));
                float light = clamp(dot(q, normalize(vec3(-0.6, -0.45, 0.62))), 0.0, 1.0);
                c *= 0.04 + 1.15 * light;
                c += vec3(0.75, 0.38, 0.22) * pow(clamp(r, 0.0, 1.0), 7.0) * light * 0.5;
                COLOR = vec4(c, 1.0 - smoothstep(0.985, 1.0, r));
            }
            """;
        public override void _Ready()
        {
            var c = this.Add(new ColorRect { Material = new ShaderMaterial { Shader = new Shader { Code = Code } }, MouseFilter = MouseFilterEnum.Ignore });
            void Place() { float d = Math.Min(Size.X, Size.Y); c.Size = new Vector2(d, d); c.Position = new Vector2(0, (Size.Y - d) / 2); }
            Resized += Place; Place();
        }
    }
}
