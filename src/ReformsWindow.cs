using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>The nine reforms as tablets of stone, sorted by whom they serve. Together they say what kind of ruler the player is becoming.</summary>
public sealed class ReformsWindow : GameWindow
{
    public override string Title => "Reforms";
    public override string Icon => "reform";
    public override string Note => V.Me.Reforms.Count == Lore.Reforms.Length ? "" : "Each one is permanent. You can proclaim one each turn.";
    public override Vector2 Size => new(1480, 860);
    PlayerView V => Game.V;

    static readonly (string Name, string Icon, string[] Keys, string First, string Known)[] Paths =
    [
        ("For those who dig", "red", ["laurel", "lungs", "sky"], "The mines have begun to hope in you.", "The lowborn call you a friend."),
        ("For order and trade", "copper", ["charter", "census", "quality"], "Clerks and merchants speak well of you.", "Your House is run like a ledger."),
        ("For fleets and legions", "gray", ["sect", "pension", "merit"], "Soldiers have begun to drink to your name.", "You rule with the legions at your back."),
    ];
    static readonly string[] numerals = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX"];
    int Passed(string[] keys) => keys.Count(V.Me.Has);
    readonly List<Estate> estates = [];

    /// <summary>Beside the card of the tutorial there is less room.</summary>
    bool narrow;
    /// <summary>The reform that the Politico would proclaim next, and why.</summary>
    (string Key, CounselLine Line)? advice;
    public override void Build(Container body)
    {
        narrow = Game.Aside > 0; advice = Game.Politico.Law() is { } law ? (law.Key, new(Game, law.Said)) : null;
        var col = body.Add(Kit.Col(12)); Ruler(col);
        var grid = col.Add(new GridContainer { Columns = 3 }).Grow(true, true); grid.AddThemeConstantOverride("h_separation", narrow ? 10 : 16); grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var p in Paths)
        {
            var head = grid.Add(Kit.Row(10)).Grow(); head.Add(Kit.Icon(p.Icon, 18, Ui.Text)); head.Add(Kit.Label(p.Name, 14, Ui.Text, Ui.Head)); head.Add(Kit.Spring()); int n = Passed(p.Keys);
            for (int i = 0; i < p.Keys.Length; i++) head.Add(new Capstone { On = i < n }).Quiet().Min(17, 16).Mid();
        }
        for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) Tablet(grid, Lore.Reform(Paths[k].Keys[i]), k * 3 + i);
    }

    // ------------------------------------------------------------ the ruler

    string Reputation()
    {
        var by = Paths.OrderByDescending(p => Passed(p.Keys)).ToList(); int most = Passed(by[0].Keys);
        return most == 0 ? "You rule as your ancestors did. No law bears your name." : V.Me.Reforms.Count == Lore.Reforms.Length ? "You have remade the Society. No law in it is older than your rule."
            : most == Passed(by[1].Keys) ? "You give something to everyone, and nobody is sure of you yet." : most == 1 ? by[0].First : by[0].Known;
    }
    void Ruler(Container c)
    {
        var row = c.Add(Kit.Row(narrow ? 18 : 36)); var words = row.Add(Kit.Col(4)).Grow().Mid(); words.Add(Prose(Reputation(), narrow ? 18 : 20, air: 2));
        // How many are in force can be seen from the signs above the tablets, so the Politico may have that line.
        if (advice is { } view) words.Add(view.Line); else words.Add(Kit.Label(V.Me.Reforms.Count == Lore.Reforms.Length ? $"All {Lore.Reforms.Length} reforms are in force." : $"{V.Me.Reforms.Count} of {Lore.Reforms.Length} reforms {(V.Me.Reforms.Count == 1 ? "is" : "are")} in force." + (narrow ? " Each one is permanent, and you can proclaim one each turn." : ""), 15, Ui.Dim, wrap: true));
        var colors = row.Add(Kit.Row(narrow ? 8 : 14)).Mid(); estates.Clear();
        foreach (var k in Enum.GetValues<Caste>())
        {
            double loyalty = V.Me.Mood(k).Loyalty; int given = V.Me.Reforms.Sum(r => Shift(Lore.Reform(r), k));
            var e = new Estate(k, loyalty); estates.Add(e); colors.Add(e).Tip($"{k}s\nLoyalty {Hud.Points(loyalty)}. They are {V.Me.Mood(k).Obedience.ToString().ToLowerInvariant()}.\n" + (given == 0 ? "Your reforms have not touched them so far." : $"Your reforms changed their loyalty by {given:+0;−0} in all."));
        }
    }
    static int Shift(ReformInfo r, Caste k) => r.Effects.Where(e => e.Color == k).Sum(e => e.Loyalty);
    /// <summary>While the pointer rests on a tablet, the six Colors at the top show what it would do to them.</summary>
    void Foresee(ReformInfo? r) { foreach (var e in estates) if (GodotObject.IsInstanceValid(e)) { var m = V.Me.Mood(e.Who).Copy(); if (r != null) m.AddLoyalty(Shift(r, e.Who)); e.Show(m.Loyalty); } }

    // ------------------------------------------------------------ one reform

    /// <summary>The stone of every tablet, made once. The one of a law in force has its veins and its frame in the metal of the House.</summary>
    static readonly Dictionary<(int, bool, Color), ShaderMaterial> stones = [];
    static void Stone(PanelContainer p, int n, bool law, string sign)
    {
        if (!stones.TryGetValue((n, law, Ui.Accent), out var m)) { stones[(n, law, Ui.Accent)] = m = new() { Shader = GD.Load<Shader>("res://assets/shaders/tablet.gdshader") }; m.SetShaderParameter("seed", (float)n); m.SetShaderParameter("gild", law ? Ui.Accent : Colors.Transparent); m.SetShaderParameter("relief", Ui.Icon(sign)); }
        p.Material = m; p.Resized += () => m.SetShaderParameter("size", p.Size);
    }

    void Tablet(Container grid, ReformInfo r, int n)
    {
        bool law = V.Me.Has(r.Key); var p = grid.Add(new PanelContainer { MouseFilter = Control.MouseFilterEnum.Pass }).Grow(true, true); p.AddThemeStyleboxOverride("panel", Kit.Shared($"tablet {narrow}", () => { var s = Ui.Box(Ui.Raised, 12); s.ContentMarginLeft = s.ContentMarginRight = narrow ? 13 : 18; return s; })); Stone(p, n, law, IconOf(r) is var sign && sign != "reform" ? sign : Paths[n / 3].Icon);
        if (!law) { p.MouseEntered += () => Foresee(r); p.MouseExited += () => Foresee(null); }
        var c = p.Add(Kit.Col(4)); var head = c.Add(Kit.Row(8)); if (!narrow) head.Add(Kit.Icon("law_" + r.Key, 20, law ? Ui.Accent : Ui.Text)).Mid(); head.Add(Carved(r.Name, 17, law ? Ui.Accent : Ui.Text)); if (advice?.Key == r.Key) head.Add(CounselLine.Mark()).Tip($"{Game.Politico.Called} would proclaim this."); head.Add(Kit.Spring()); head.Add(Carved(numerals[n], 15, law ? Ui.Accent : Ui.Mute));
        var text = c.Add(Prose(Lore.Paced(r.Text, V.Pace), 14, new("d4d5d8"), 1)); text.Resized += () => ((ShaderMaterial)p.Material).SetShaderParameter("words", 12 + 28 + text.Size.Y); if (!law) Forecast(c, r);
        c.Add(Kit.Spring()).Grow(false, true); var foot = c.Add(Kit.Row(6)).Min(0, 44); foreach (var (k, by) in r.Effects) foot.Add(Feeling(k, by, law)).Mid(); foot.Add(Kit.Spring());
        if (law) { foot.Add(Carved("In force", 14, Ui.Accent)); foot.Add(new Seal(Ui.Accent, 42)); return; }
        var o = new Order(OrderKind.Reform) { Key = r.Key }; string tip = "In force from the end of this turn.\n" + Lore.Paced(r.Text, V.Pace); 
        foot.Add(Game.Slim("reform", "Proclaim", "", o, tip, narrow ? 184 : 236, true)).Mid().Min(narrow ? 184 : 236, 42);
    }
    /// <summary>Letters cut into stone: the edge towards the light is dark, the one below catches it.</summary>
    static Label Carved(string text, int size, Color color) { var l = Kit.Label(text, size, color, Ui.Title); l.AddThemeColorOverride("font_shadow_color", new(0, 0, 0, .9f)); l.AddThemeConstantOverride("shadow_offset_x", 0); l.AddThemeConstantOverride("shadow_offset_y", -1); return l; }

    /// <summary>One Color that likes or resents a reform, and what that would do to its mood.</summary>
    Control Feeling(Caste k, int n, bool law)
    {
        var now = V.Me.Mood(k); var then = now.Copy(); then.AddLoyalty(n); string tip = $"{k}s {(n > 0 ? "like this" : "resent this")}\n" + (law ? $"It changed their loyalty by {n:+0;−0}." : $"Their loyalty goes from {Hud.Points(now.Loyalty)} to {Hud.Points(then.Loyalty)}." + (then.Obedience == now.Obedience ? "" : $"\nThey go from {now.Obedience.ToString().ToLowerInvariant()} to {then.Obedience.ToString().ToLowerInvariant()}."));
        var box = new RichBox().Tip(tip); var row = box.Add(Kit.Row(narrow ? 3 : 5)).Quiet(); row.Add(Kit.Icon(k.ToString().ToLowerInvariant(), narrow ? 18 : 20, Ui.Of(k))); row.Add(Kit.Label($"{n:+0;−0}", narrow ? 17 : 18, n > 0 ? Ui.Good : Ui.Bad, Ui.CondBold)).Quiet(); return box;
    }

    /// <summary>Two things happen to the troops at once: the law makes them better, and the mood of those who lead them may take that away again. Both are said one after the other.</summary>
    void Merit(Container c, House then)
    {
        var law = Hud.Copy(V.Me); law.Reforms.Add("merit"); double now = Balance.TroopQuality(V.Me), pure = Balance.TroopQuality(law), real = Balance.TroopQuality(then); c.Add(Line("legion", $"Troop strength goes from {Percent(now)} to {Percent(pure)}", Ui.Text, Ui.Text)); if (Percent(pure) == Percent(real)) return;
        var who = new[] { Caste.Gold, Caste.Gray }.Where(k => real < pure ? then.Mood(k).Output < law.Mood(k).Output : then.Mood(k).Output > law.Mood(k).Output).ToList(); string names = string.Join(" and ", who.Select(k => k + "s")); bool less = real < pure; var tone = real < now ? Ui.Warn : Ui.Text;
        c.Add(Line(who.Count == 1 ? who[0].ToString().ToLowerInvariant() : "legion", less ? $"Then your {names} hold back. That leaves {Percent(real)}" : $"Then your {names} do more. That makes {Percent(real)}", tone, tone, tip: less ? $"The mood of those who lead\nThis law makes every legion 10% better. It also costs you {-Shift(Lore.Reform("merit"), Caste.Gold)} loyalty with your Golds, and below {Mood.Willing} they no longer give their best.\nRaise their loyalty first, and you keep the whole gain." : ""));
    }
    /// <summary>What a reform would mean for this House today, worked out by comparing it with a copy that already has the reform.</summary>
    void Forecast(Container c, ReformInfo r)
    {
        var me = V.Me; var then = Hud.Ahead(V, [new(OrderKind.Reform) { Key = r.Key }]).Me;
        string Was(Order o, Func<Price, double> part) => $"{part(Balance.PriceOf(then, o)):0}, not {part(Balance.PriceOf(me, o)):0}";
        (string Icon, string Text)? change = r.Key switch
        {
            "pension" => ("legion", $"A legion costs {Was(new Order(OrderKind.Recruit) { Amount = 1 }, p => p.Credits)} credits"),
            "sect" => ("rain", $"An Iron Rain of 5 legions burns {Was(new Order(OrderKind.IronRain) { Amount = 5 }, p => p.Helium)} helium-3"),
            "census" => ("informants", $"Informants cost {Was(new Order(OrderKind.Informants), p => p.Influence)} influence"),
            "quality" => ("crackdown", $"A crackdown weakens the Rising by {Balance.CrackdownPower(then):0}, not {Balance.CrackdownPower(me):0}"),
            "lungs" => ("rising", $"The Rising drops by {Balance.LungsRelief:0}, and then grows slower"),
            "sky" => ("rising", $"The Rising loses {Percent(1 - Balance.SkyShare)} of its strength, and then grows far slower"),
            _ => null,
        };
        if (change is { } x) c.Add(Line(x.Icon, x.Text, Ui.Text, Ui.Text)); if (r.Key == "merit") Merit(c, then);
        var land = V.Mine.Select(p => (p.Id, p.Mines, p.Markets, p.Troops ?? 0)).ToList(); Income a = Balance.IncomeOf(Hud.Paying(V, me), land, V.Pace), b = Balance.IncomeOf(Hud.Paying(V, then), land, V.Pace);
        var gains = new[] { ("credits", b.Credits - a.Credits, "credits"), ("helium", b.Helium - a.Helium, "helium-3"), ("influence", b.Influence - a.Influence, "influence") }.Where(g => Math.Abs(g.Item2) >= .1).ToList(); if (gains.Count == 0) return;
        var row = c.Add(new RichBox()).Tip("Your income\nWhat this reform would change today, with the new mood of every Color counted in.").Add(Kit.Row(8)).Quiet();
        foreach (var (icon, d, name) in gains) { row.Add(Kit.Icon(icon, 16, Ui.Text)); row.Add(Kit.Label($"{d:+0.#;−0.#}", 17, d > 0 ? Ui.Good : Ui.Bad, Ui.CondSemi)).Quiet(); row.Add(Kit.Label(name + (icon == gains[^1].Item1 ? " each turn" : ""), 15, new("cbccd0"))).Quiet(); }
    }
}

/// <summary>One of the six Colors with its loyalty, in its cell of the pyramid. It can show beside it what the loyalty would become.</summary>
public partial class Estate : RichBox
{
    public Caste Who; readonly double now; double then; readonly Texture2D? sigil;
    public Estate() { }
    public Estate(Caste who, double loyalty) { Who = who; now = then = loyalty; sigil = Ui.Icon(who.ToString().ToLowerInvariant()); MouseFilter = MouseFilterEnum.Pass; TextureFilter = TextureFilterEnum.LinearWithMipmaps; CustomMinimumSize = new(124, 62); }
    public void Show(double loyalty) { if (Math.Abs(then - loyalty) < .01) return; then = loyalty; QueueRedraw(); }
    public override void _Draw()
    {
        if (sigil == null) return; var hue = Ui.Of(Who); DrawColoredPolygon([new(22, 2), new(44, 40), new(0, 40)], hue); DrawTextureRect(sigil, new Rect2(12, 17, 20, 20), false, Ui.Onyx);
        DrawString(Ui.Cond, new(52, 14), Who + "s", fontSize: 15, modulate: Ui.Dim); string a = Hud.Points(now); DrawString(Ui.CondBold, new(52, 38), a, fontSize: 24, modulate: Ui.Text); float x = 52 + Ui.CondBold.GetStringSize(a, fontSize: 24).X + 7; bool moves = Math.Abs(then - now) >= .5; var tone = then > now ? Ui.Good : Ui.Bad;
        if (moves) { DrawString(Ui.CondSemi, new(x, 37), $"{then - now:+0;−0}", fontSize: 18, modulate: tone); }
        float w = Size.X, low = (float)Math.Min(now, then) / 100 * w, high = (float)Math.Max(now, then) / 100 * w; DrawRect(new(0, 50, w, 5), new(1, 1, 1, .13f)); DrawRect(new(0, 50, low, 5), hue); if (moves) DrawRect(new(low, 50, high - low, 5), tone);
    }
}

/// <summary>A small pyramid for each law of a path. It is filled once the law is in force.</summary>
public partial class Capstone : Control
{
    public bool On;
    public override void _Draw() { float w = Size.X, h = Size.Y; Vector2[] p = [new(w / 2, 1), new(w - 1, h - 1), new(1, h - 1)]; if (On) DrawColoredPolygon(p, Ui.Accent); DrawPolyline([.. p, p[0], new(w / 2 + .3f, 1.5f)], On ? Ui.Accent : new(1, 1, 1, .4f), 1.3f, true); }
}
