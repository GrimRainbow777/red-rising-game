using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;
using static RedRising.WindowParts;

namespace RedRising;

/// <summary>The nine reforms, sorted by whom they serve. Together they say what kind of ruler the player is becoming.</summary>
public sealed class ReformsWindow : GameWindow
{
    public override string Title => "Reforms";
    public override string Icon => "reform";
    public override Vector2 Size => new(1260, 860);
    PlayerView V => Game.V;

    static readonly (string Name, string Icon, string[] Keys, string First, string Known)[] Paths =
    [
        ("For those who dig", "red", ["laurel", "lungs", "sky"], "The mines have begun to hope in you.", "The lowborn call you a friend."),
        ("For order and trade", "copper", ["charter", "census", "quality"], "Clerks and merchants speak well of you.", "Your House is run like a ledger."),
        ("For fleets and legions", "gray", ["sect", "pension", "merit"], "Soldiers have begun to drink to your name.", "You rule with the legions at your back."),
    ];
    int Passed(string[] keys) => keys.Count(V.Me.Has);

    public override void Build(Container body)
    {
        var col = body.Add(Kit.Col(16)); Ruler(col);
        var grid = col.Add(new GridContainer { Columns = 3 }).Grow(true, true); grid.AddThemeConstantOverride("h_separation", 16); grid.AddThemeConstantOverride("v_separation", 12);
        foreach (var p in Paths)
        {
            var head = grid.Add(Kit.Row(8)).Grow(); head.Add(Kit.Icon(p.Icon, 18, Ui.Accent)); head.Add(Kit.Label(p.Name, 17, Ui.Text, Ui.Semi)); head.Add(Kit.Spring());
            foreach (var k in p.Keys) head.Add(Kit.Icon(V.Me.Has(k) ? "check" : "reform", 15, V.Me.Has(k) ? Ui.Accent : Ui.Mute));
        }
        for (int i = 0; i < 3; i++) foreach (var p in Paths) Reform(grid, Lore.Reform(p.Keys[i]));
    }

    // ------------------------------------------------------------ the ruler

    string Reputation()
    {
        var by = Paths.OrderByDescending(p => Passed(p.Keys)).ToList(); int most = Passed(by[0].Keys);
        return most == 0 ? "You rule as your ancestors did. No law bears your name yet." : V.Me.Reforms.Count == Lore.Reforms.Length ? "You have remade the Society. No law in it is older than your rule."
            : most == Passed(by[1].Keys) ? "You give something to everyone, and nobody is sure of you yet." : most == 1 ? by[0].First : by[0].Known;
    }
    void Ruler(Container c)
    {
        var row = c.Add(Kit.Row(32)); var words = row.Add(Kit.Col(2)).Grow().Mid(); words.Add(Kit.Label(Reputation(), 21, Ui.Text, Ui.Medium, wrap: true));
        words.Add(Kit.Label(V.Me.Reforms.Count == Lore.Reforms.Length ? $"All {Lore.Reforms.Length} reforms are in force." : $"{V.Me.Reforms.Count} of {Lore.Reforms.Length} reforms in force. Each one is permanent, and you can proclaim one each turn.", 15, Ui.Dim, wrap: true));
        var colors = row.Add(Kit.Row(18)).Mid();
        foreach (var k in Enum.GetValues<Caste>())
        {
            double loyalty = V.Me.Mood(k).Loyalty; int given = V.Me.Reforms.Sum(r => Shift(Lore.Reform(r), k));
            var box = colors.Add(new RichBox()).Tip($"{k}s\nLoyalty {loyalty:0}. They are {V.Me.Mood(k).Obedience.ToString().ToLowerInvariant()}.\n" + (given == 0 ? "Your reforms have not touched them so far." : $"Your reforms changed their loyalty by {given:+0;-0} in all.")).Add(Kit.Col(2)).Quiet().Min(52);
            var top = box.Add(Kit.Row(5)).Quiet(); top.Add(Kit.Icon(k.ToString().ToLowerInvariant(), 18, Ui.Of(k))); top.Add(Kit.Label($"{loyalty:0}", 18, Ui.Text, Ui.CondBold)).Quiet(); box.Add(new Meter(loyalty, Ui.Of(k), 4)).Quiet(); box.Add(Kit.Label(k + "s", 14, Ui.Dim, Ui.Cond)).Quiet();
        }
    }
    static int Shift(ReformInfo r, Caste k) => r.Effects.Where(e => e.Color == k).Sum(e => e.Loyalty);

    // ------------------------------------------------------------ one reform

    void Reform(Container grid, ReformInfo r)
    {
        bool law = V.Me.Has(r.Key); grid.Add(Sheet(out var c, 14, law ? Ui.Accent : null, law, 6)).Grow(true, true);
        var head = c.Add(Kit.Row(8)); head.Add(Kit.Label(r.Name, 18, Ui.Text, Ui.Semi)).Grow(); foreach (var (k, n) in r.Effects) head.Add(Feeling(k, n, law));
        c.Add(Kit.Label(r.Text, 15, Ui.Dim, wrap: true));
        if (!law) Forecast(c, r);
        c.Add(Kit.Spring()).Grow(false, true); if (law) { c.Add(Line("check", "In force", Ui.Accent, Ui.Accent)); return; } c.Add(Game.Order("reform", "Proclaim", "In force from the end of this turn", new Order(OrderKind.Reform) { Key = r.Key }, r.Text));
    }
    /// <summary>One Color that likes or resents a reform, and what that would do to its mood.</summary>
    Control Feeling(Caste k, int n, bool law)
    {
        var now = V.Me.Mood(k); var then = now.Copy(); then.AddLoyalty(n); string tip = $"{k}s {(n > 0 ? "like this" : "resent this")}\n" + (law ? $"It changed their loyalty by {n:+0;-0}." : $"Their loyalty goes from {now.Loyalty:0} to {then.Loyalty:0}." + (then.Obedience == now.Obedience ? "" : $"\nThey go from {now.Obedience.ToString().ToLowerInvariant()} to {then.Obedience.ToString().ToLowerInvariant()}."));
        var row = new RichBox().Tip(tip).Add(Kit.Row(4)).Quiet(); row.Add(Kit.Icon(k.ToString().ToLowerInvariant(), 17, Ui.Of(k))); row.Add(Kit.Label($"{n:+0;-0}", 16, n > 0 ? Ui.Good : Ui.Bad, Ui.CondBold)).Quiet(); return (Control)row.GetParent();
    }

    /// <summary>What a reform would mean for this House today, worked out by comparing it with a copy that already has the reform.</summary>
    void Forecast(Container c, ReformInfo r)
    {
        var me = V.Me; var then = new House { Seat = me.Seat, Id = me.Id, Standing = me.Standing, Quota = me.Quota, Circle = me.Circle, Worlds = me.Worlds, Reforms = [.. me.Reforms, r.Key], Moods = me.Moods.Select(m => m.Copy()).ToArray() };
        foreach (var (k, n) in r.Effects) then.Mood(k).AddLoyalty(n);
        string Was(Order o, Func<Price, double> part) => $"{part(Balance.PriceOf(then, o)):0}, not {part(Balance.PriceOf(me, o)):0}";
        (string Icon, string Text)? change = r.Key switch
        {
            "pension" => ("legion", $"A legion costs {Was(new Order(OrderKind.Recruit) { Amount = 1 }, p => p.Credits)} credits"),
            "sect" => ("rain", $"An Iron Rain of 5 legions burns {Was(new Order(OrderKind.IronRain) { Amount = 5 }, p => p.Helium)} helium-3"),
            "census" => ("informants", $"Informants cost {Was(new Order(OrderKind.Informants), p => p.Influence)} influence"),
            "merit" => ("attack", $"Troop strength goes from {Percent(Balance.TroopQuality(me))} to {Percent(Balance.TroopQuality(then))}"),
            "quality" => ("crackdown", $"A crackdown weakens the Rising by {Balance.CrackdownPower(then):0}, not {Balance.CrackdownPower(me):0}"),
            "lungs" => ("rising", $"The Rising drops by {Balance.LungsRelief:0}, and then grows slower"),
            "sky" => ("rising", $"The Rising drops by {Percent(1 - Balance.SkyShare)}, and then grows far slower"),
            _ => null,
        };
        if (change is { } x) c.Add(Line(x.Icon, x.Text, Ui.Accent, Ui.Text));
        var land = V.Mine.Select(p => (p.Id, p.Mines, p.Markets, p.Troops ?? 0)).ToList(); Income a = Balance.IncomeOf(me, land, V.Pace), b = Balance.IncomeOf(then, land, V.Pace);
        var gains = new[] { ("credits", b.Credits - a.Credits, "credits"), ("helium", b.Helium - a.Helium, "helium-3"), ("influence", b.Influence - a.Influence, "influence") }.Where(g => Math.Abs(g.Item2) >= .1).ToList(); if (gains.Count == 0) return;
        var row = c.Add(new RichBox()).Tip("Your income\nWhat this reform would change today, with the new mood of every Color counted in.").Add(Kit.Row(8)).Quiet();
        foreach (var (icon, d, name) in gains) { row.Add(Kit.Icon(icon, 16, Ui.Accent)); row.Add(Kit.Label($"{d:+0.#;-0.#} {name}", 15, d > 0 ? Ui.Good : Ui.Bad)).Quiet(); }
        row.Add(Kit.Label("each turn", 15)).Quiet();
    }
}
