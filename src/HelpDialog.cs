using Godot;
using RedRising.Rules;
using static RedRising.WindowParts;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;
using Mood = RedRising.Rules.Mood;

namespace RedRising;

/// <summary>How to play: a short introduction on the first turn, and the full reference at any time. Numbers come from the rules wherever the rules can be asked.</summary>
public static partial class HelpDialog
{
    // ------------------------------------------------------------ the introduction

    /// <param name="Film">The picture of the HC behind the words, and what kind of picture it is (see Move.Of).</param>
    sealed record Step(string Over, string Title, string Text, Func<Control> Badge, string Film, string Kind, Channel Channel, Action<VBoxContainer> Fill);

    /// <summary>The introduction is shown as everything is shown in the Society: on the HC. A living picture fills the window, and the words stand below it on the silver plate of a broadcast.</summary>
    public static void Introduce(GameScreen g, Action then, int at = 0)
    {
        var v = g.V; var me = Lore.Of(v.Me.Id); int home = v.Mine.First().Id; bool wide = v.Regions.Count > Lore.Citadel;
        Step[] steps =
        [
            new("You lead", "House " + me.Name, (wide ? "The Sovereign is dead and no heir is accepted. On every world" : "The ArchGovernor of Mars is dead, and Agea, the capital, has no master. In every city") + " the Houses are counting their legions and remembering old insults. So should you.",
                () => Kit.Badge(v.Me.Id, 150), $"place_{home}", "place", Channel.Society, c =>
                {
                    var r = c.Add(Tiles()); Tile(r, "good", "Your strength", Lore.Paced(me.Strength, v.Pace), Ui.Good); Tile(r, "bad", "Your burden", me.Problem, Ui.Warn); Tile(r, "land", "Your lands", GameScreen.Upper(Listed(v.Mine.Select(x => Lore.InText(x.Id)))) + ".");
                }),
            new("What you want", GameScreen.Upper(v.Prize), $"Meet these four conditions, then claim it in front of everyone and hold on for {v.ClaimHold} turns. If nobody has won by the end of turn {v.Turns}, the strongest House takes the prize.", () => Sign("claim"), $"place_{v.Throne}", "place", Channel.Society, c => Conditions(c, v)),
            new("Your turn", "Give your orders", $"You have {Balance.Commands(v)} commands this turn, and most orders take one. Nothing happens until you end the turn. Then every House moves at once.", () => Sign("command"), "legions_1", "legions", Channel.Society, c =>
                {
                    var r = c.Add(Tiles()); Tile(r, "land", "Pick a province", "Raise legions, build, march, attack, or win over the neighbors."); Tile(r, "loyalty", "Pick a Color in the pyramid", "Favor them or frighten them. Your House runs on their work."); Tile(r, "endturn", "End the turn", "The map and the news on the HC show what happened. The match saves itself.");
                }),
            new("Your people", "Fear and loyalty", "Everyone is born into a Color, and every Color has its work. It obeys while it is loyal, afraid, or enough of both. Fear is quick, but it fades, and every province you lose breaks a piece of it. Loyalty is slow, and it lasts.", () => Sign("loyalty"), "mine_1", "mine", Channel.Society, c =>
                {
                    var r = c.Add(Tiles()); People(r, v, Caste.Red); People(r, v, Caste.Gold);
                }),
            new("What waits below", "The Rising", $"Rebels gather in secret, fastest where Reds dig and are treated badly. If they ever hold {v.RebelLimit} provinces, every House loses. Yours too.", () => Sign("rising", Blood), "pirate", "pirate", Channel.Net, c =>
                {
                    var r = c.Add(Tiles()); Tile(r, "informants", "Find them", "Only informants can tell you how strong the Rising is in a province.", Rebel); Tile(r, "relief", "Feed them", "Relief calms a province, and the Reds remember who sent it.", Rebel); Tile(r, "crackdown", "Break them", "A crackdown works where rebels are many. Where they are few, it makes more of them.", Rebel);
                }),
        ];
        // The film goes on while the pages turn, so only the words are made again.
        g.Dialog(0, true).Bare(); var page = new Control { ClipContents = true }.Quiet(); g.Backdrop(page); var sky = page.Add(new AspectRatioContainer { Ratio = 16f / 9, StretchMode = AspectRatioContainer.StretchModeEnum.Cover }).Fill().Quiet(); var film = sky.Add(new Reel()); foreach (var s in steps) Footage.Take(s.Film);
        // The words cover the lower half of the window, so the picture moves up until its middle stands above them.
        (sky.AnchorTop, sky.AnchorBottom) = (-.19f, .81f); var dusk = page.Add(new TextureRect { Texture = Night, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize }.Quiet()).Fill(); (dusk.AnchorTop, dusk.AnchorBottom) = (.36f, .81f); page.Add(new ColorRect { Color = Godot.Colors.Black }.Quiet()).Fill().AnchorTop = .81f; var low = page.Add(Kit.Pad(0, 0, 0, 44)); low.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide); low.GrowVertical = Control.GrowDirection.Begin; var words = low.Add(Kit.Col(0)).Min(1392); words.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        void Done() { g.CloseModal(); then(); }
        void Go(int i) { if (i >= steps.Length) Done(); else if (i >= 0) { if (i != at) { Ears.Instead(); Sfx.Play("hc_sting_" + steps[i].Channel.ToString().ToLowerInvariant(), -4); } at = i; Write(); } }
        void Write()
        {
            var s = steps[at]; bool last = at == steps.Length - 1; film.Show(s.Film, s.Kind, s.Channel, at + 1); words.Clear();
            var tag = words.Add(new PanelContainer()); tag.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; tag.AddThemeStyleboxOverride("panel", Plate(last ? Blood : Ui.Accent, 16, 5)); tag.Add(Kit.Label(s.Over, 17, last ? Godot.Colors.White : Ui.Onyx, Ui.Semi));
            var plate = words.Add(new PanelContainer()); plate.AddThemeStyleboxOverride("panel", Plate(Ui.Silver, 28, 8)); var row = plate.Add(Kit.Row(28)); var sign = row.Add(new CenterContainer().Quiet()).Min(150, 134); sign.Add(s.Badge());
            var says = row.Add(Kit.Col(2)).Grow().Mid(); says.Add(Kit.Label(s.Title, 44, last ? Blood : Ui.Onyx, Ui.Title)); var text = says.Add(Kit.Label(s.Text, 18, new("1d1f24"), Ui.Serif, true)).Min(60, 58); text.VerticalAlignment = VerticalAlignment.Top; text.AddThemeConstantOverride("line_spacing", 6);
            // The pages differ in length, but the buttons stay where they are.
            var below = words.Add(new PanelContainer()); below.AddThemeStyleboxOverride("panel", Plate(new Color(Ui.Panel, .97f), 28, 18)); var body = below.Add(Kit.Col(14)); s.Fill(body.Add(Kit.Col(0)).Min(0, 104));
            var foot = body.Add(Kit.Row(8)); var skip = foot.Add(Kit.Row()).Grow(); if (!last) skip.Add(Kit.Button("Skip the introduction", Done, tip: "Skip the introduction\nHelp at the top right explains all of this, and more.\nEsc")).Min(0, 44);
            var dots = foot.Add(Kit.Row(4)); for (int i = 0; i < steps.Length; i++) { int n = i; var dot = dots.Add(new Dot { On = i == at }).Min(30, 30).Mid(); dot.Pressed += () => Go(n); dot.TooltipText = steps[i].Title; }
            var way = foot.Add(Kit.Row()).Grow(); way.Alignment = BoxContainer.AlignmentMode.End; if (at > 0) way.Add(Kit.Button("Back", () => Go(at - 1))).Min(120, 44); way.Add(Kit.Button(last ? "Begin" : "Next", () => Go(at + 1), look: Look.Primary)).Min(180, 44);
        }
        Write(); page.Add(new Keys(k => { if (k == Key.Escape) Done(); else if (k is Key.Enter or Key.KpEnter or Key.Space or Key.Right) Go(at + 1); else if (k == Key.Left) Go(at - 1); else return false; return true; }));
    }
    static StyleBoxFlat Plate(Color c, int wide, int high) { var s = Ui.Box(c); s.ContentMarginLeft = s.ContentMarginRight = wide; s.ContentMarginTop = s.ContentMarginBottom = high; return s; }
    static GradientTexture2D? night;
    /// <summary>The picture of the introduction ends inside the window, so it has to be quite black before its lower edge.</summary>
    static Texture2D Night => night ??= new GradientTexture2D { Width = 4, Height = 256, FillTo = new(0, 1), Gradient = new Gradient { Colors = [new(0, 0, 0, 0), new(0, 0, 0, .22f), new(0, 0, 0, .72f), new(0, 0, 0, .96f), Godot.Colors.Black], Offsets = [0, .34f, .68f, .88f, .98f] } };
    /// <summary>A film that rolls by itself, and keeps its pictures in memory only while somebody can see it.</summary>
    sealed partial class Reel : HcFilm
    {
        public override void _EnterTree() => Footage.Hold();
        public override void _ExitTree() => Footage.Release();
        public override void _Process(double delta) => Step((float)delta);
    }
    /// <summary>The red of the Rising on silver.</summary>
    static readonly Color Blood = new("c4281a");
    static Color Rebel => Dialogs.Blood;
    /// <summary>The large sign of a step, on silver.</summary>
    static Control Sign(string icon, Color? tint = null) => Kit.Picture(Ui.Icon(icon), 100, tint ?? Ui.Onyx);
    /// <summary>A few short texts side by side, with thin lines between them.</summary>
    static HBoxContainer Tiles() => Kit.Row(0).Grow();
    static VBoxContainer Space(HBoxContainer row) { if (row.GetChildCount() > 0) row.Add(new ColorRect { Color = Ui.Line }.Quiet()).Min(1); var m = row.Add(Kit.Pad(row.GetChildCount() > 0 ? 20 : 0, 0, 20, 0)).Grow().Min(100); return m.Add(Kit.Col(6)); }
    static void Tile(HBoxContainer row, string icon, string title, string text, Color? tint = null) { var c = Space(row); var head = c.Add(Kit.Row(10)); head.Add(Kit.Icon(icon, 26, tint ?? Ui.Text)); head.Add(Kit.Label(title, 17, Ui.Text, Ui.Semi, true)); c.Add(Words(text)); }
    static Label Words(string text, Color? color = null, int size = 15) => Kit.Label(text, size, color ?? new Color("bfc1c5"), wrap: true);
    static string Listed(IEnumerable<string> names) { var n = names.ToList(); return n.Count < 2 ? string.Concat(n) : string.Join(", ", n.SkipLast(1)) + " and " + n[^1]; }

    /// <summary>The province of the claim, in the middle of a sentence.</summary>
    static string Seat(PlayerView v) => Lore.InText(v.Throne);

    static void Conditions(VBoxContainer c, PlayerView v)
    {
        var r = c.Add(Tiles()); Tile(r, "citadel", GameScreen.Place(v.Throne), "Hold it. It also gives you 1 more command each turn."); Tile(r, "land", $"{v.ClaimRegions} provinces", $"Of the {v.Regions.Count} in this match.");
        Tile(r, "standing", $"{Balance.ClaimStanding:0} standing", "How the Society sees you, from 0 to 100."); Tile(r, "gold", "Willing Golds", $"Loyalty and fear together at {From(Obedience.Willing)} or more.");
    }
    /// <summary>One of the player's own Colors, with the reason why it obeys.</summary>
    static void People(HBoxContainer row, PlayerView v, Caste c)
    {
        var m = v.Me.Mood(c); bool afraid = m.Fear > m.Loyalty; var col = Space(row); col.AddThemeConstantOverride("separation", 9);
        var head = col.Add(Kit.Row(10)); head.Add(Kit.Icon(c.ToString().ToLowerInvariant(), 28, Ui.Of(c))); head.Add(Kit.Label($"Your {c}s", 17, Ui.Text, Ui.Semi)).Grow(); head.Add(Kit.Label(Hud.State(m.Obedience).Word, 16, Hud.State(m.Obedience).Tone, Ui.Semi));
        foreach (var (icon, name, n, tint) in new[] { ("loyalty", "Loyalty", m.Loyalty, HudColors.Love), ("fear", "Fear", m.Fear, HudColors.Dread) }) { var r = col.Add(Kit.Row(8)); r.Add(Kit.Icon(icon, 16, tint)); r.Add(Kit.Label(name, 15, Ui.Dim)).Min(64); r.Add(new Meter(n, tint, 5)).Grow(); r.Add(Kit.Label(Hud.Points(n), 17, Ui.Text, Ui.CondSemi)).Min(26).HorizontalAlignment = HorizontalAlignment.Right; }
        col.Add(Words(m.Obedience != Obedience.Willing ? "They need your attention." : afraid ? "They obey because they are afraid." : "They obey because they believe in you."));
    }
    /// <summary>The lowest hold at which people still behave like this.</summary>
    static int From(Obedience o) => o switch { Obedience.Willing => Mood.Willing, Obedience.Slowing => Mood.Slowing, Obedience.Striking => Mood.Striking, _ => 0 };

    // ------------------------------------------------------------ the reference

    /// <summary>The chapters. Film is the picture of the HC that opens one, and nothing where the page begins with pictures of its own.</summary>
    public static readonly (string Name, string Icon, string Film, Action<VBoxContainer, GameScreen> Fill)[] Pages =
    [
        ("Goal", "claim", "throne", Goal), ("What you see", "globe", "", See), ("Your turn", "endturn", "senate_1", Turn), ("The Colors", "loyalty", "market_1", Colors), ("Your circle", "circle", "ceremony", Circle), ("The HC", "hc", "address", Screens), ("War", "attack", "battle_1", War), ("The Rising", "rising", "base", Rising), ("Worlds and lanes", "solar", "fleet_1", Worlds), ("Mouse and keys", "click", "", Controls),
    ];

    /// <summary>The manual: the chapters stand on the left like a table of contents, and the open one is set like the page of a book, with signs in its margin.</summary>
    public static void Reference(GameScreen g, Action then, int page = 0)
    {
        var col = g.Dialog(1300); col.AddThemeConstantOverride("separation", 0); ((Control)col.GetParent()).AddThemeStyleboxOverride("panel", Kit.Slab(1)); void Done() { g.CloseModal(); then(); }
        Dialogs.Lintel(col, "help", "How to play", Done);
        var row = col.Add(Kit.Row(0)); var side = row.Add(Kit.Pad(28, 22, 22, 22)).Add(Kit.Col(4)).Min(216); var rail = side.Add(Kit.Col(4)); side.Add(Kit.Spring()).Grow(false, true); var hint = side.Add(Kit.Row(8)); hint.Add(HowToPage.Cap("Up", 14)); hint.Add(HowToPage.Cap("Down", 14)); hint.Add(Kit.Label("Turn the page", 14, Ui.Dim)); row.Add(new ColorRect { Color = Ui.Faint }.Quiet()).Min(1);
        var scroll = row.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Grow().Min(0, 740); var all = scroll.Add(Kit.Col(0)).Grow(true, true); var plate = all.Add(Kit.Pad(0, 0, 0, 0)); var body = all.Add(Kit.Pad(40, 14, 44, 36)).Grow(true, true);
        void Open(int n)
        {
            Ears.Instead(); Sfx.Play("ui_leaf", gap: .08f); page = (n + Pages.Length) % Pages.Length; rail.Clear(); body.Clear(); plate.Clear(); scroll.ScrollVertical = 0;
            for (int i = 0; i < Pages.Length; i++)
            {
                int k = i; bool on = i == page; var b = rail.Add(Kit.Button(Pages[i].Name, () => Open(k), look: Look.Ghost)).Grow().Min(0, 44); b.Alignment = HorizontalAlignment.Left; b.AddThemeFontSizeOverride("font_size", 17);
                foreach (var s in Kit.States) b.AddThemeStyleboxOverride(s, Kit.Shared($"chapter {s} {on}", () => { var x = Ui.Box(on ? Ui.Silver : new Color(1, 1, 1, s == "hover" ? .1f : 0)); x.ContentMarginLeft = 52; return x; }));
                var numeral = b.Add(Kit.Label(HowToPage.Numerals[i], 13, on ? Ui.Onyx : Ui.Mute, Ui.Head)).Quiet(); numeral.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.LeftWide); numeral.OffsetLeft = 12; numeral.VerticalAlignment = VerticalAlignment.Center;
                if (on) { b.AddThemeFontOverride("font", Ui.Semi); foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, Ui.Onyx); }
            }
            // A chapter opens like one of a picture book: its number and name stand on a living picture that runs from edge to edge.
            string film = Pages[page].Film; Container line = film == "" ? plate.Add(Kit.Pad(40, 24, 44, 0)) : Film(plate, 196, film, Channel.Society, page + 3).Add(Kit.Pad(40, 0, 44, 12)).Fill(); var head = line.Add(Kit.Row(18)); head.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
            head.Add(Kit.Label(HowToPage.Numerals[page], 38, film == "" ? Ui.Mute : new(1, 1, 1, .62f), Ui.Title).Shadowed()); head.Add(Kit.Label(Pages[page].Name, 38, Ui.Text, Ui.Title).Shadowed()).Grow(); head.Add(Kit.Icon(Pages[page].Icon, 40, film == "" ? Ui.Dim : Ui.Text));
            var text = body.Add(Kit.Col(16)).Grow(); text.Add(Kit.Ticks(7)); Pages[page].Fill(text, g);
        }
        Open(page); col.Add(new Keys(k => { if (k == Key.Escape) Done(); else if (k is Key.Down or Key.Right) Open(page + 1); else if (k is Key.Up or Key.Left) Open(page - 1); else return false; return true; }));
    }

    /// <summary>A strip with a living picture. Its middle shows, and its foot is dark enough for a title. Returns the strip.</summary>
    static Control Film(Container into, int high, string film, Channel channel, int seed)
    {
        var strip = into.Add(new Control { ClipContents = true }.Quiet()).Grow().Min(0, high); var roll = strip.Add(new AspectRatioContainer { Ratio = 16f / 9, StretchMode = AspectRatioContainer.StretchModeEnum.Cover }).Fill().Quiet().Add(new Reel()); roll.Show(film, film, channel, seed);
        strip.Add(new TextureRect { Texture = Dialogs.Dusk, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize }.Quiet()).Fill(); return strip;
    }
    static void Part(VBoxContainer c, string text, string icon) { var m = c.Add(Kit.Pad(0, 16, 0, 0)); m.Add(Kit.Heading(text, icon)); }
    static void Lead(VBoxContainer c, string text) { c.Add(Kit.Label(text, 20, Ui.Text, Ui.Serif, true)).AddThemeConstantOverride("line_spacing", 9); c.Add(Kit.Gap(2)); }
    /// <summary>Two columns of facts.</summary>
    static GridContainer Facts(VBoxContainer c) { var g = c.Add(new GridContainer { Columns = 2, MouseFilter = Control.MouseFilterEnum.Pass }).Grow(); g.AddThemeConstantOverride("h_separation", 44); g.AddThemeConstantOverride("v_separation", 22); return g; }
    static void Fact(Container g, string icon, string title, string text, Color? tint = null)
    {
        var r = g.Add(Kit.Row(16)).Grow(); r.SizeFlagsStretchRatio = 1; if (icon == "") r.Add(new Control().Min(28, 0)); else r.Add(Kit.Icon(icon, 28, tint ?? Ui.Text)).SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; var c = r.Add(Kit.Col(3)).Grow(); c.Add(Kit.Label(title, 17, Ui.Text, Ui.Semi, true)); c.Add(Prose(text));
    }
    /// <summary>The running text of the manual, set like a book.</summary>
    static Label Prose(string text, Color? color = null) { var l = Kit.Label(text, 15, color ?? new Color("c9cbce"), Ui.Serif, true); l.AddThemeConstantOverride("line_spacing", 6); return l; }
    static string Cost(PlayerView v, Order o) => Kit.CostText(Balance.PriceOf(v.Me, o)).Replace("1 command", "a command");
    static string Money(PlayerView v, Order o) => Kit.CostText(Balance.PriceOf(v.Me, o) with { Command = 0 }).Replace(", ", " and ");
    /// <summary>What a loss of standing comes to for this House.</summary>
    static string Shame(PlayerView v, double loss) => $"{Balance.Shame(v.Me.Id, loss):0.#}";

    static void Goal(VBoxContainer c, GameScreen g)
    {
        var v = g.V; string throne = Seat(v); Lead(c, $"Take {v.Prize} before anyone else does. Four things must be true on the day you claim it.");
        Conditions(c, v); Part(c, "The claim", "claim"); var f = Facts(c);
        Fact(f, "claim", "Say it aloud", $"The claim costs {Money(v, new Order(OrderKind.PressClaim))}. All your truces end, and every rival gains a just cause for war against you.");
        Fact(f, "endturn", $"Hold on for {v.ClaimHold} turns", $"Keep {throne} and {v.ClaimRegions} provinces, and the seat is yours. Standing and Golds no longer count. Lose the land, and the claim collapses and takes {Shame(v, Balance.ClaimFall(0))} of your standing with it, or less if you have held on for a turn or two.");
        Fact(f, "time", "Which turns count", $"The turn of the claim itself does not. Your rivals answer on the next one, and that is the first of the {v.ClaimHold} turns.");
        Fact(f, "war", "What the others do", $"Nobody signs a truce with you while the claim stands. Rivals settle their own wars and come for {throne}, and for whatever you cannot spare.");
        Fact(f, "warning", "Plan it first", "Click the line below the pyramid. It shows every rival who can reach you, with and without an Iron Rain, and where you are weak. If it looks bad, build forts and wait for a turn.");
        if (v.Throne == Lore.Citadel)
        {
            Part(c, "Two ways into the Citadel", "citadel"); f = Facts(c);
            Fact(f, "attack", "By force", "The Praetorians are many, and their walls are the best there are. While they hold it, the Sovereign's home fleet also keeps every other fleet and every Iron Rain away from Luna.");
            Fact(f, "scepter", "By consent", $"From {Balance.SenateStanding:0} standing you can court the Praetorians like a minor House. When they open the gates, the Senate gives you the Dawn Scepter, and your claim is won after {Balance.ClaimHold(v.Turns, true)} turns instead of {Balance.ClaimHold(v.Turns)}. Whoever takes the Citadel from you takes the Scepter too.");
            Fact(f, "praetorian", "The Guard can choose again", $"The Praetorians serve the office and not the House. While somebody claims the seat, and on the last {Balance.GuardTurns(v.Turns)} turns, they may leave a master with less than {Balance.GuardPatience(false):0} standing for a House with at least {Balance.GuardLead:0} more. The list of what you still need shows how firm they stand.");
        }
        Part(c, "Other endings", "time"); f = Facts(c);
        Fact(f, "fallen", "Conquest", "Be the only House that still holds a province.");
        Fact(f, "standing", $"The last turn is {v.Turns}", "The House with the highest score takes the prize.");
        Fact(f, "rising", "The Rising", $"If rebels hold {v.RebelLimit} provinces, every House loses.", Rebel);
        Fact(f, "", "How the score is counted", $"{Balance.ScoreProvince} for each province, {Balance.ScoreThrone} for {throne}, {Balance.ScoreWorld} for each whole world, {Balance.ScoreReform} for each reform, up to {Balance.ScoreStanding * 100:0} for standing and up to {Balance.ScoreLoyalty * 100:0} for loyal Colors.");
    }
    /// <summary>The screen of the match, part by part, and every mark on the map with its meaning.</summary>
    static void See(VBoxContainer c, GameScreen g)
    {
        var v = g.V; var me = v.Me.Id; Lead(c, "The world hangs in the middle. On the map a triangle on its point is a House and its land.");
        var marks = c.Add(new GridContainer { Columns = 3, MouseFilter = Control.MouseFilterEnum.Pass }).Grow(); marks.AddThemeConstantOverride("h_separation", 14); marks.AddThemeConstantOverride("v_separation", 12);
        void Mark(MapStage.Legend sign, HouseId h, string title, string text) { var r = marks.Add(Kit.Row(8)).Grow(); r.SizeFlagsStretchRatio = 1; r.Add(MapStage.Example(sign, h)).SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; var x = r.Add(Kit.Pad(0, 18, 0, 0)).Grow().Add(Kit.Col(2)); x.Add(Kit.Label(title, 16, Ui.Text, Ui.Semi, true)); x.Add(Words(text)); }
        var foe = v.Rivals.FirstOrDefault(r => r.Alive)?.Id ?? v.Rivals[0].Id;
        Mark(MapStage.Legend.House, me, "Your province", "Every House has its color. The number counts the legions."); Mark(MapStage.Legend.Forts, foe, "Forts", "The wall behind the triangle has one tower for each fort."); Mark(MapStage.Legend.Seat, foe, "The seat", $"Wings stand beside {Seat(v)}, which everybody wants.");
        Mark(MapStage.Legend.Minor, me, "A minor House", "It plays for nothing but its land. Win it or take it."); Mark(MapStage.Legend.Rebels, me, "The Rising", "Land that the rebels have taken."); Mark(MapStage.Legend.Unrest, me, "Trouble", "Nobody works in a strike. The red bar shows how strong the Rising is there.");
        Mark(MapStage.Legend.March, me, "You can march there", "White corners mark your land within reach."); Mark(MapStage.Legend.Fight, foe, "You can attack it", "Red corners mean a fight. A question mark stands for what you cannot count."); Mark(MapStage.Legend.Orders, me, "Your order", "What you have planned here for this turn.");
        Part(c, "Around the map", "map"); var f = Facts(c);
        Fact(f, "credits", "What you own", "The numbers at the top show your stores, and beside each what the next turn brings. Point at one to see where it comes from.");
        Fact(f, "check", "The forecast", "Click Forecast above your Colors. It adds up what the end of the turn will bring as things stand now: loyalty, standing, goods and people, each with its reasons. What your rivals plan is not in it.");
        Fact(f, "endturn", "The turn", "Its number stands in the pyramid at the top. The bars beside it fill up while the match runs out.");
        Fact(f, "claim", "The way to the seat", "The line below the pyramid lists the four conditions of a claim, and which of them you meet.");
        Fact(f, "loyalty", "The Colors", "The pyramid at the left is your House. A loyal Color shines, one that slows down has a crack, and one on strike breaks apart. Click a Color to favor or to frighten it.");
        Fact(f, "land", "Your provinces", "The panel at the right begins with those that need you. Pick a province, and it shows everything you can do there.");
        Fact(f, "command", "Your orders", "At the bottom left stands what you have planned, and how many commands are left. Take an order back with its arrow.");
        Fact(f, "solar", v.Worlds.Count() > 1 ? "The worlds" : "Mars", (v.Worlds.Count() > 1 ? "The strip at the bottom flies you to any world. Below each you see who holds how much of it." : "The strip at the bottom shows every province in the color of its master.") + " Beside it you change between the globe and the flat map.");
        Fact(f, "hc", "The HC", "The small screen shows the latest story. Click it to watch.");
    }
    static void Turn(VBoxContainer c, GameScreen g)
    {
        var v = g.V; string throne = Seat(v); Lead(c, "Give your orders in any order, take back what you regret, and end the turn. All Houses move at the same time.");
        var f = Facts(c); int usual = Balance.Commands(new House { Moods = [.. Enum.GetValues<Caste>().Select(_ => new Mood { Loyalty = 100 })] }, false, 0);
        Fact(f, "command", "Commands", $"What you can do in one turn. You have {usual}, 1 more for {throne} and 1 more for every {Balance.ProvincesPerCommand} provinces. Striking Coppers cost you 1.");
        Fact(f, "credits", "Credits", $"One credit stands for a million. Your provinces earn them, as long as the Silvers are willing. Three legions for each province serve for free, and the rest want pay. Everything costs {Balance.PerProvince * 100:0}% more credits for each province you hold.");
        Fact(f, "helium", "Helium-3", $"Dug by Reds, and burned by everyone else. It raises legions, pays for buildings, and burns in every attack and every flight. Only Mars has rich seams of it. You can always sell some for {Balance.SellPrice(v.Me):0.##} {(Balance.SellPrice(v.Me) == 1 ? "credit" : "credits")} each, or buy more for {Balance.BuyPrice(v.Me):0.##}. What you give leaves at once. What you get comes when the turn ends, so you can spend it from the next turn on.");
        Fact(f, "influence", "Influence", "What others owe you. Great cities, standing and willing Coppers bring it. It pays for informants, courting minor Houses, reforms, bribes and claims.");
        Fact(f, "standing", "Standing", $"How the Society sees you. Victories raise it. Defeats, scandals and unjust wars lower it. Left alone, it drifts toward {Balance.NaturalStanding(new House(), false):0}.");
        Fact(f, "command", "Orders without a command", "Changing the mine quota, selling or buying helium-3, declaring war, offering a truce or a guest, and answering messages.", Ui.Mute);
        Part(c, "When the turn ends", "endturn"); var line = c.Add(Kit.Row(6)); int n = 0;
        foreach (var (icon, what) in new[] { ("letter", "Answers to messages"), ("war", "Declaring war"), ("influence", "Politics"), ("attack", "Marches and battles"), ("recruit", "New legions and buildings"), ("rising", "The Rising"), ("credits", "Income and wages"), ("claim", "Claims and betrayals") })
        {
            if (n++ > 0) { var arrow = line.Add(new Chevron()); arrow.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin; arrow.CustomMinimumSize = new(12, 26); }
            var x = line.Add(Kit.Col(4)).Grow(); var i = x.Add(Kit.Icon(icon, 28, icon == "rising" ? Rebel : Ui.Text)); i.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; x.Add(Words(what, Ui.Text).Centred());
        }
    }
    static void Colors(VBoxContainer c, GameScreen g)
    {
        var v = g.V; Lead(c, "Six Colors carry your House. Each one works while it is loyal, afraid, or enough of both.");
        var f = Facts(c); foreach (var x in Enum.GetValues<Caste>()) Fact(f, x.ToString().ToLowerInvariant(), $"{x}s", $"{Lore.ColorJob(x)} {Balance.Resents(x)}s resent any favor to them.", Ui.Of(x));
        Fact(f, "city", "Listen to them", "Visit a city, go down to its streets and point at somebody. What people say there tells you how their Color feels, and what the province has been through.");
        Part(c, "Your hold on them", "fear"); c.Add(Prose($"Loyalty and fear add up, but they overlap: 50 of each make a hold of {new Mood { Loyalty = 50, Fear = 50 }.Hold:0}, not of 100.")); var row = c.Add(Kit.Row(16));
        foreach (var (o, tint) in new[] { (Obedience.Willing, Ui.Good), (Obedience.Slowing, Ui.Warn), (Obedience.Striking, Ui.Bad), (Obedience.Defiant, Ui.RebelRed) })
        {
            int from = From(o); double work = new Mood { Loyalty = from }.Output; var x = row.Add(Kit.Col(4)).Grow(); x.Min(100); x.Add(new ColorRect { Color = tint }.Quiet()).Min(0, 3); x.Add(Kit.Label(Hud.State(o).Word, 18, Ui.Text, Ui.Semi)); x.Add(Kit.Label(from == 0 ? "Below that" : from + " and more", 15, Ui.Dim)); x.Add(Kit.Label(work > 0 ? Percent(work) + " of the work" : "No work at all", 15, Ui.Dim));
        }
        Part(c, "What you can do", "command"); f = Facts(c); double gain = Balance.FavorGain(new Mood());
        Fact(f, "favor", "Favor", $"+{gain:0} loyalty for {Money(v, new Order(OrderKind.Favor))}. Repeated soon, it is worth less. Another Color takes offense and loses {Balance.Resentment:0}.");
        Fact(f, "intimidate", "Intimidate", $"+{Balance.ThreatFear:0} fear and −{Balance.ThreatHurt:0} loyalty, and it costs nothing but a command. Frighten the Reds, and it feeds the Rising in all your provinces.");
        Fact(f, "uprising", "Fear breaks", $"It fades a little every turn. Whenever you lose a province or a claim, every Color fears you {Balance.LossFear:0} less, and twice as much when you lose the throne.");
        Fact(f, "quota", "The mine quota", $"A merciful quota digs {Percent(Balance.QuotaYield(Quota.Merciful))} of the helium-3, slowly wins the Reds and slows the Rising. A brutal one digs {Percent(Balance.QuotaYield(Quota.Brutal))}, sours them quickly and feeds the Rising.");
        Fact(f, "cruelty", "Cruel means", $"A false plague, planted vipers or gas bring {Span(Balance.Cruelties.Select(m => m.More))} more helium-3 from one province for a few turns. Every turn it may come out, and then Reds, standing and the Rising make you pay for it.");
    }
    /// <summary>The first and the last value of a row of numbers, as in "7% to 22%".</summary>
    static string Span(IEnumerable<double> n) { var all = n.Order().ToList(); return $"{Percent(all[0])} to {Percent(all[^1])}"; }
    static void Circle(VBoxContainer c, GameScreen g)
    {
        var v = g.V; Lead(c, "You rule through three people. They are very good at their work, and that is exactly the danger.");
        var f = Facts(c); foreach (var o in Enum.GetValues<Office>()) Fact(f, o.ToString().ToLowerInvariant(), o.ToString(), Lore.OfficeText(o));
        Fact(f, "betray", "Betrayal", $"Below {Balance.Breaking:0} loyalty, anybody who is not devoted may turn. An Imperator leaves with legions, a Politico sells your secrets, an Heir denounces you in public.", Ui.Bad);
        Part(c, "What your Politico tells you", "politico"); f = Facts(c);
        Fact(f, "warning", "They warn you", "When the news of a turn is over, your Politico brings you one matter, if there is a serious one: a claim, a weak province, a fleet over your world, a bribe in your circle. In the menu you choose when they speak up.");
        Fact(f, "cunning", "Ask for counsel", "Press P, or click the portrait above your orders. You hear where you stand, what threatens you and what every rival is up to, and then what your Politico would do now. One click gives those orders.");
        Fact(f, "politico", "A word beside it", "In questions and windows their portrait stands beside a line or two, and this sign marks the answer that they would give. You are the one who decides.");
        Fact(f, "loyalty", "Their loyalty counts", "They know what your House can see, and nothing more. The less loyal they are, the less they tell you. While the office is empty, your steward tells you what everybody knows.");
        Part(c, "Keeping them, and taking theirs", "circle"); f = Facts(c); var a = new Order(OrderKind.Reward);
        Fact(f, "reward", "Reward", $"+{Balance.RewardMood(new Person(), true):0} loyalty for {Money(v, a)}. The others notice, and the proud ones mind.");
        Fact(f, "appoint", "Offices", "Whoever holds the office they want grows more loyal. Whoever does not drifts away, and an Heir in waiting drifts fastest.");
        Fact(f, "circle", "What lies between them", $"They also have opinions about each other. The same dream, a reward for somebody else or a lost office makes bad blood, and won duels bring them together. Two who quarrel lose {Balance.RiftDrift * v.Pace:0.##} loyalty each turn and may ask you to choose. Friends gain {Balance.FriendDrift * v.Pace:0.##}, and mourn when one falls.");
        Fact(f, "letter", "Answers come back", "Some answers have a second chapter. Where you read \"May come back to you\", the same people may stand before you again a few turns later, and they remember what you said.");
        Fact(f, "lancer", "Lancers", "Whoever falls or leaves is replaced by a lancer, a young Gold who has sworn an oath to your House and keeps the name of their own family. Now and then somebody without any name kneels in public. Accept, and you have a brilliant lancer in waiting, who steps in when somebody falls. The old families take offense. Whoever is sent away may kneel to a rival.");
        Fact(f, "bribe", "Bribes", $"For {Money(v, new Order(OrderKind.Suborn))} your Politico works on someone else's circle. If they are caught, you lose {Shame(v, Balance.BribeShame)} standing and hand that House a just cause for war.");
        Fact(f, "duel", "Duels", $"A white glove is thrown, a White blesses the circle, and two champions step into the Bleeding Place with razors, which only Golds may touch. A challenge costs {Money(v, new Order(OrderKind.Duel))}, and you set the terms. To the death, the winner gains {Balance.Stakes(Balance.ToTheDeath).Fame:0} standing and {Balance.Stakes(Balance.ToTheDeath).Influence:0} influence, and the loser never leaves the circle. If it ends when one yields, about half as much is at stake and nobody dies. If you refuse a challenge, you lose {Odds.Refusal(v.Me.Id):0.#}.");
        Fact(f, "blade", "Three rounds", $"Whoever wins two rounds wins the duel. You can leave the stances to your champion or choose them: High beats Bind, Bind beats Low, Low beats High. Every champion has a favorite, and everybody knows it. In a duel to the death you can also order mercy.");
        Fact(f, "reform", "Reforms", $"Lasting laws, bought with influence. Each one wins some Colors, offends others, changes how your House works, and makes the next one {Balance.NextReform:0} influence dearer.");
        Fact(f, "court", "Minor Houses", $"Court them with influence. At {Balance.CourtGoal:0} trust a province joins you with its garrison, and nobody has to die. Each visit also costs your rivals {Balance.CourtRivalry:0} trust there. The panel of the province counts how many visits are still missing, and who else comes to visit.");
    }
    static void Screens(VBoxContainer c, GameScreen g)
    {
        var v = g.V; Lead(c, "A holoCan hangs in every home, every street and every mine. What runs on it is the HC, and whoever owns the channels decides what it says.");
        var f = Facts(c);
        Fact(f, "live", "What is on", "After every turn the HC shows what happened, with one picture for each story. Click a story to watch it. Below it your Politico tells you what the screens leave out: the numbers, and what they mean for you.");
        Fact(f, "map", "Show on the map", "Takes you from a story to the province where it happened. The small screen beside End turn opens the HC with the latest story.");
        Fact(f, "hc_society", "The Society Channel", "It praises. A defeat is a brave stand here, and a purge is a cure. The same battle looks different on every channel.");
        Fact(f, "hc_legions", "The Legions", "They count: who marched, who fell, and what it won.");
        Fact(f, "hc_circuit", "The Dueling Circuit", "It bets. Champions, feuds and the circle in the Bleeding Place.");
        Fact(f, "hc_net", "The holoNet", "It whispers what the others leave out. Once the Rising is out in the open, it sometimes steals the signal and shows its own pictures. Channels that you have bought cut it off sooner.", Rebel);
        Part(c, "Who owns the screens", "command"); f = Facts(c);
        Fact(f, "screens_buy", "Buy the channels", $"For {Money(v, new Order(OrderKind.Screens) { Key = Balance.Buy })} the HC admires you for {Balance.BoughtTurns} turns. Your standing rises by {Balance.BoughtFame * v.Pace:0.#} each turn, and your Golds lose {Balance.BoughtGold:0} loyalty, because they think nobody should have to pay for it.");
        Fact(f, "screens_bend", "Bend this turn's story", $"Order it before a risky turn, for {Money(v, new Order(OrderKind.Screens) { Key = Balance.Bend })}. Whatever costs you standing and fear when the turn ends costs {Percent(Balance.BendShare)} less. Coppers hate to write it. If the true pictures come out, you lose everything and {Shame(v, Balance.BendShame)} standing more.");
        Fact(f, "screens_black", "Black out the screens", $"Every screen in your lands goes dark. For {Balance.BlackTurns} turns the Rising grows more slowly there, and every Color holds it against you.", Rebel);
    }
    static string Meeting => $"If the fleet of a House you are at war with lies over the same world, a province of theirs there offers three ways to attack it. Guns are safest. Boarding is harder and brings you one of their ships. Voices ask the Reds and Blues on board to turn on their masters, which works best where they are miserable, and always offends your Golds.";
    static void War(VBoxContainer c, GameScreen g)
    {
        var v = g.V; Lead(c, "Every attack shows the chance to win before you order it. What it does not show is what the war will cost at home.");
        var f = Facts(c);
        Fact(f, "war", "Declare it first", $"You can only attack a House you are at war with. With a just cause that is free. Without one it costs {Money(v, new Order(OrderKind.DeclareWar) { House = -1 })}, {Shame(v, Balance.WarShame)} standing and {Balance.WarGold:0} Gold loyalty.");
        Fact(f, "minor", "Minor Houses", $"They need no declaration. Taking one by force costs {Shame(v, Balance.MinorShame)} standing and {Balance.MinorGold:0} Gold loyalty, and its people start to listen to the Rising.");
        Fact(f, "legion", "Strength", $"Every legion you count stands for a hundred. A good Imperator and willing Golds and Grays make them better. Columns sent to one province from several sides fight as one army. Each legion that attacks burns {Balance.Fuel:0} helium-3.");
        Fact(f, "fort", "Defense", $"Each fort makes the defenders {Percent(Balance.FortBonus)} stronger, up to {Balance.MaxWorks} forts. A province that is taken loses one.");
        Fact(f, "death", "After the battle", $"Winners bury people too. A failed attack costs {Shame(v, Balance.DefeatShame)} standing and {Balance.DefeatGray:0} Gray loyalty, and brings back about a third of the legions.");
        Fact(f, "triumph", "A Triumph", $"Take the capital of a world in battle, and the city waits {Balance.TriumphTurns} turns for you to ride through it as its victor. For {Money(v, new Order(OrderKind.Triumph))} it brings " + (Balance.TriumphFame(v.Me.Id) > 0 ? $"{Balance.TriumphFame(v.Me.Id):0} standing and the love of your Golds and Grays. Angry people can turn it into a disaster." : "standing to other Houses. Yours has no use for petals."));
        Fact(f, "land", "The last stand", $"A House with few provinces fights harder. Down to its last one, its troops are {Percent(Balance.LastStand(1) - 1)} stronger.");
        Fact(f, "rain", "The Iron Rain", $"Legions fall from orbit in starShells, on any province of the world where your fleet lies. They fight {Percent(Balance.RainBonus - 1)} better. Blues must be willing to fly, and the fleet then refits for {Balance.RestTurns(v.Pace)} turns. With {Balance.GrandRain} legions it costs {Money(v, new Order(OrderKind.IronRain) { Amount = Balance.GrandRain })}." + (v.Me.LongMatch ? $" A match this long is history in the making: at least {Balance.GrandRain} legions have to fall together, and the Whites bless it only for a House with {Balance.BlessingStanding:0} standing." : ""));
        Fact(f, "warning", "What the staff can tell you", "Each of your provinces shows how likely it is to fall this turn, by land and with an Iron Rain. The staff counts every rival within reach as if they all came with everything. Where nobody has reported, it guesses the garrison and says \"about\".");
        Fact(f, "rain", "The blessing before the Rain", "Before an Iron Rain of yours you see the call, the volunteers and the blessing. The menu decides whether that happens always, once in a match, or never. A click skips it.");
        Fact(f, "truce", "Truce", $"Either side can offer one for {Money(v, new Order(OrderKind.OfferTruce))}. It holds for {Balance.TruceTurns(v.Turns)} turns. While either of you makes a claim, there is none. You can break it, but that costs at least {Shame(v, Balance.BreakShame(v.Me.Id, false))} standing.");
        Fact(f, "ship", "Fleet against fleet", Meeting);
        Fact(f, "prize", "Captured ships", $"Each one adds {Percent(Balance.PrizeEdge)} to your chance in the next battle of fleets, and an Iron Rain burns {Percent(Balance.PrizeFuel)} less helium-3. You can crew up to {Balance.MostPrizes}. Below {Balance.CrewLoyalty:0} Blue loyalty a crew may fly home at night.");
        Fact(f, "grudge", "Blood feuds", $"Houses remember dead champions, lost cities and broken words. From {Balance.BloodFeud:0} bad blood on it is a feud: that House likes a war with you more, and a truce less. Peace cools it slowly, and mercy, truces and guests cool it faster. Now and then an old White comes to talk about the price.");
        Fact(f, "guest", "Guests", $"One of your circle can live with a rival as a pledge. Such a truce holds for {Balance.GuestTruce(v.Turns, HouseId.Bellona)} turns, and breaking it costs far more. Your guest's office stands empty, and a guest may slip away.");
        if (v.Me.Id == HouseId.Raa || v.Rivals.Any(r => r.Id == HouseId.Raa)) Fact(f, "standing", "The manners of House Raa", $"The dragons of the Rim waste nothing. Triumphs and galas bring them no standing, and their legions cost {Percent(1 - Balance.Thrift(HouseId.Raa))} less pay. A guest is sacred to them. If they break their own word, it costs them {Balance.BreakShame(HouseId.Raa, false):0} standing instead of {Balance.BreakShame(HouseId.Bellona, false):0}. Whoever breaks a truce with them never gets another one.", Ui.Ink(HouseId.Raa));
        Fact(f, "warband", "Obsidians", $"Whoever holds the Southern Ice can raise up to {Balance.MostBands} war bands there. Each makes all troops of the House {Percent(Balance.BandStrength)} stronger, for as long as the clans believe that Golds are gods.");
        if (!v.TruthTold) Fact(f, "truth", "The truth on the ice", $"Their own master can take off the helmet and show them a human face. The bands then follow by choice and fight better, but the Golds of that House lose {Balance.TruthOwnGold:0} loyalty. A stranger needs informants there{(v.IsMine(Lore.SouthernIce) ? "" : " and " + Money(v, new Order(OrderKind.Truth) { Region = Lore.SouthernIce }))}. If the clans believe it, they leave their master. They follow whoever told them if that House has at least {Balance.TruthTrust:0} Red loyalty, and otherwise they join the Rising.");
    }
    static void Rising(VBoxContainer c, GameScreen g)
    {
        var v = g.V; Lead(c, $"Under every province there is another one. If the Rising takes {v.RebelLimit} of the {v.Regions.Count}, every House loses."); var f = Facts(c);
        Fact(f, "hidden", "You cannot see it", $"Its strength in a province runs from 0% to 100%, and only informants can tell you. Once the Rising is out in the open, your own provinces also show it from {Balance.NoticedFrom:0}% on.", Rebel);
        Fact(f, "red", "What feeds it", "Rich mines, unhappy Reds, a brutal quota, too many provinces for one House, rebels next door, and time.", Rebel);
        Fact(f, "hideout", "It has a hidden base", v.BaseStands ? $"Somewhere under a mine on Mars it prints, trains and plans, and feeds the Rising everywhere. Informants who report from the right province can find the door. Then you choose: storm it, bomb it, bargain, or listen." : "It had one. Somebody has burned it out, and the Rising grows more slowly since.", Rebel);
        if (v.BaseStands) Fact(f, "hidden_city", "The base can become a city", "Whoever is treated cruelly on Mars flees there: from brutal quotas, crackdowns, black screens and cruel means. The more people it has, the more it helps the Rising, and the easier it is to find. Rumors tell how large it is. A great city that nobody finds comes up into the light near the end.", Rebel);
        Part(c, $"From {Balance.UprisingFrom:0}% on, it rises up", "rising"); f = Facts(c);
        Fact(f, "strike", "A strike", $"The Reds are tired, not yet furious. Nobody works in the province for {Balance.StrikeTurns} turns. Relief or a crackdown ends it at once.", Rebel);
        Fact(f, "raid", "A raid", $"Masked people come for your stores. If the garrison is too weak, they take up to {Balance.RaidHelium:0} helium-3 and {Balance.RaidCredits:0} credits.", Rebel);
        Fact(f, "uprising", "A massacre", "The worse the Reds feel and the stronger the Rising, the sooner it comes to this. If legions, forts and willing Grays do not hold, the province is lost, and it spreads from there.", Rebel);
        Fact(f, "bad", "What it costs", $"A lost province takes {Shame(v, Balance.UprisingShame)} standing, {Balance.MassacreHurt:0} loyalty of your Golds and Silvers, and a good part of the fear you live on. An uprising that is put down leaves the Reds frightened and bitter.", Rebel);
        Part(c, "What you can do", "command"); f = Facts(c); var here = new Order(OrderKind.Relief) { Region = v.Mine.FirstOrDefault()?.Id ?? 0 };
        Fact(f, "informants", "Informants", $"For {Money(v, here with { Kind = OrderKind.Informants })} they report on a province for {Balance.InformantTurns(v.Me)} turns, and on its neighbors for {Balance.InformantTurns(v.Me) - 2}. A more cunning Politico keeps them there longer.");
        Fact(f, "relief", "Relief", $"The Rising falls by {Balance.ReliefPower:0} in one province, and the Reds gain {Balance.ReliefLoyalty:0} loyalty, for {Money(v, here)}.");
        Fact(f, "crackdown", "Crackdown", $"The Rising falls by {Balance.CrackdownPower(v.Me):0} where it is at {Balance.CrackdownFrom:0}% or more, for {Money(v, here with { Kind = OrderKind.Crackdown })}. Where it is weaker you punish the innocent, and it grows by {Balance.CrackdownBackfire:0}.");
        Fact(f, "screens_black", "The screens", $"On the HC you can make every screen in your lands go black. For {Balance.BlackTurns} turns the Rising grows more slowly there, and every Color holds it against you. Once the Rising is out in the open, it sometimes steals the signal. Channels that you have bought cut it off sooner.");
        Fact(f, "parley", "Parley", $"Rebel provinces next to yours may join you without a fight, if your Reds are above {Balance.ParleyLoyalty:0} loyalty. The more loyal they are, the better the chance. The Golds will not like it.");
    }
    static void Worlds(VBoxContainer c, GameScreen g)
    {
        var v = g.V; var worlds = v.Worlds.ToList(); Lead(c, worlds.Count == 1 ? "This match is fought over Mars alone. Hold every province of it and you gain its bonus." : $"Hold every province of a world and you gain its bonus, more respect, and {Balance.ScoreWorld} points at the end.");
        var list = Facts(c);
        foreach (var w in worlds)
        {
            var info = Lore.Of(w); var all = v.On(w).ToList(); var r = list.Add(Kit.Row(16)).Grow(); r.Add<Control>(w is World.Belt or World.Saturn ? new WorldIcon(w, w == World.Belt ? 62 : 36).Min(68, 68) : new Vista(w, 68)); var words = r.Add(Kit.Col(0)).Grow().Mid();
            var name = words.Add(Kit.Row(10)); name.Add(Kit.Label(info.Name, 20, Ui.Text, Ui.Head)); name.Add(Kit.Label($"{all.Count(x => x.Owner == v.Seat)} of {all.Count} yours", 16, Ui.Dim)); words.Add(Words(Lore.Paced(info.BonusText, v.Pace), Ui.Text));
            var lanes = worlds.Where(o => o != w && Lore.Lane(w, o)).Select(o => Lore.Of(o).InText).ToList(); if (lanes.Count > 0) words.Add(Words("Lanes to " + Listed(lanes)));
        }
        if (worlds.Count == 1)
        {
            // One world has room for all its provinces: what they are, who holds them, and where their roads lead.
            Part(c, "Its provinces", "land"); var land = Facts(c); string Holder(int region) => v.Regions[region].Owner is var owner && owner == v.Seat ? "you" : owner switch { Region.Minor => Lore.Holder(region), Region.Rebels => "the Rising", _ => g.HouseName(owner) };
            foreach (var r in v.Regions) { var info = Lore.Regions[r.Id]; Fact(land, r.Owner == Region.Minor ? Ui.Holder(r.Id) : info.Satellite ? "station" : "land", info.Name, $"{info.Kind}, held by {Holder(r.Id)}. Next to {Listed(v.Links(r.Id).Select(Lore.InText))}.", g.Map.OwnerColor(r.Owner)); }
            Part(c, "The road to Luna", "dock"); Docks(v, Facts(c)); return;
        }
        Part(c, "Fleet lanes", "lane"); var f = Facts(c); var hop = v.Regions.SelectMany(r => v.Links(r.Id).Select(l => (r.Id, l))).First(x => Lore.Crosses(x.Id, x.l));
        Fact(f, "lane", "Between worlds", $"Legions cross where a lane joins two provinces. Each one burns {Balance.FlightShare(v.Me, Lore.Regions[hop.Id].World, Lore.Regions[hop.l].World):0.##} helium-3, and striking Blues do not fly.");
        Fact(f, "ship", "Your fleet", $"It lies over one world, and an Iron Rain falls only there. Sending it one lane further costs {Money(v, new Order(OrderKind.Fleet))}. If an enemy fleet is already there, the two fight. The page about war tells you how.");
        Fact(f, "praetorian", "The home fleet", "Until somebody takes the Citadel, the Sovereign's own ships guard Luna. No other fleet can lie there.");
        Docks(v, f);
        if (worlds.Contains(World.Belt)) Fact(f, "station", "The stations of the Belt", Balance.Perk(Lore.Hildas)!);
    }
    static void Docks(PlayerView v, Container f)
    {
        Fact(f, "dock", "The docks of Phobos", Balance.Perk(Lore.Phobos)!);
        Fact(f, "dock_toll", "Open, toll or closed", $"The master of Phobos decides with one command. A toll brings {Balance.TollText(v.Pace)} a turn for each province on Mars that belongs to somebody else. While the docks are closed, only the master can deliver, and sells helium-3 for {Balance.ClosedPrice:0.#} credits. That hands every other House a just cause for war. Silvers dislike a toll, and closed docks even more.");
    }
    static void Controls(VBoxContainer c, GameScreen g)
    {
        Lead(c, "The left button takes hold, the right button turns the view, and the wheel goes nearer."); int worlds = g.V.Worlds.Count(); Part(c, "The mouse on the map", "map"); var f = Facts(c);
        Fact(f, "click", "Click", "Selects a province, or flies to a world or along a lane. It also stops a world that still rolls.");
        Fact(f, "city", "Double click", "Goes one step nearer: to a world, to a province, and from there down into the city. On empty space between the worlds it brings back the usual view.");
        Fact(f, "land", "Drag", "Whatever you take hold of stays under the pointer: the ground of a world, the space between the worlds, or a street in a city. Let go while your hand is moving, and it rolls on.");
        Fact(f, "globe", "Drag with the right button", "Leads you around the Sun, or around a place in a city. Up and down change how steeply you look at it. A globe turns with either button.");
        Fact(f, "solar", "Mouse wheel", "Moves towards the pointer or away, from the Solar System to a world and down to a city, and all the way back. In the Solar System the third notch on a world takes you there. At the end of a world or a city it takes two notches more, so that nobody falls out by accident.");
        Fact(f, "play", "In a replay", "A click skips it. If you move the map instead, the replay goes on, and the map stays where you put it.");
        Part(c, "Keys", "click"); c.Add(Words("Everything can be done with the mouse. The keys are for people in a hurry.")); var grid = Facts(c); grid.AddThemeConstantOverride("v_separation", 14);
        void K(string what, params string[] keys) { var r = grid.Add(Kit.Row(6)).Grow().Min(0, 32); var caps = r.Add(Kit.Row(5)).Min(150); foreach (var k in keys) caps.Add(k is "to" or "or" ? Kit.Label(k, 15, Ui.Dim) : HowToPage.Cap(k, 16)); r.Add(Kit.Label(what, 16, Ui.Text)).Grow(); }
        K("End the turn", "Enter"); K("Close, one level up, or pause", "Esc"); K("One level up", "Backspace"); K("Globe or flat map", "M"); K("Move the view", "W", "A", "S", "D"); K("Nearer or farther", "+", "or", "-"); K("Turn the view in a city", "Q", "or", "E"); K("Next part of a city", "PgUp", "PgDn");
        if (worlds > 1) { K("Next world", "Q", "E", "or", "Tab"); K("The Solar System", "0"); K("Go to a world", "1", "to", $"{worlds}"); } K("Your home province", "Home"); K("Visit the city", "V"); K("Answer a question", "1", "to", "4"); K("Inner circle", "C"); K("Rival Houses", "R"); K("Reforms", "F"); K("The HC", "N"); K("Ask your Politico", "P"); K("Full screen", "F11");
        c.Add(Kit.Gap(2)); c.Add(Words("How fast the wheel is, which way it turns and how long a flight takes can be changed in the menu, under Mouse and view."));
    }
    /// <summary>A step of the introduction, to click on: a small pyramid.</summary>
    sealed partial class Dot : RichButton
    {
        public bool On; public Dot() { Flat = true; FocusMode = FocusModeEnum.None; foreach (var s in new[] { "normal", "hover", "pressed" }) AddThemeStyleboxOverride(s, new StyleBoxEmpty()); }
        public override void _Draw() { float r = On ? 8 : 6; var c = Size / 2 + new Vector2(0, 1); Vector2[] p = [new(c.X, c.Y - r), new(c.X + r, c.Y + r * .74f), new(c.X - r, c.Y + r * .74f)]; if (On) DrawColoredPolygon(p, Ui.Text); else DrawPolyline([.. p, p[0], new(p[0].X + .1f, p[0].Y)], IsHovered() ? Ui.Text : Ui.Mute, 1.4f, true); }
    }
}
