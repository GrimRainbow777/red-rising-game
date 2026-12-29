using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The bar at the top: who you are, what you have, how far the match is, and the way to every window.</summary>
public partial class HudTop : GamePanel
{
    Tile? helium; Popover? sale; int amount = 10; readonly Dictionary<string, double> before = []; (int Seat, int Turn) read; int seat = -1;

    public override void Refresh()
    {
        this.Clear(); var v = Game.V; var me = v.Me; if (seat != v.Seat) { seat = v.Seat; before.Clear(); amount = 10; } var glass = Kit.Glass(0); glass.ContentMarginLeft = 8; glass.ContentMarginRight = 10; AddThemeStyleboxOverride("panel", glass);
        var row = this.Add(Kit.Row(4)); var info = Lore.Of(me.Id);

        var who = row.Add(new RichBox()).Mid().Tip($"House {info.Name}\n{info.Strength}\n{info.Problem}"); var name = who.Add(Kit.Row(10)); name.Add(Kit.Badge(me.Id, 42)); var title = name.Add(Kit.Col(-4)).Mid();
        title.Add(Kit.Label("House " + info.Name, 20, Ui.Accent, Ui.Title)); title.Add(Kit.Label(info.Words, 14, Ui.Dim)); Cut(row, 10);

        var left = Checker.Left(v, Game.Orders); var (then, land) = Hud.Ahead(v, Game.Orders); var next = Balance.IncomeOf(then, land, v.Pace);
        Credits(row, left.Credits, next, then, land); Helium(row, left.Helium, next, then, land); Influence(row, left.Influence, next, then, land); Standing(row, then); if (!v.Over) Commands(row, left.Command);

        row.Add(Kit.Spring()); Turn(row); Cut(row, 6); Windows(row); Cut(row, 6);
        row.Add(Kit.IconButton("help", () => Dialogs.Help(Game, false, () => { Game.CloseModal(); Game.Refresh(); }), "How to play", 40)).Mid().FocusMode = FocusModeEnum.None;
        row.Add(Kit.IconButton("menu", () => Dialogs.Pause(Game), "Menu\nSave, load, or leave the match.\nEsc", 40)).Mid().FocusMode = FocusModeEnum.None;
        if (sale.Showing()) sale!.Rebuild();
    }
    static void Cut(Control row, int air) { var m = row.Add(Kit.Pad(air, 12, air, 12)); m.Add(new ColorRect { Color = Ui.Line, CustomMinimumSize = new(1, 0) }.Quiet()); }

    // ------------------------------------------------------------ what you have

    /// <summary>One resource: icon, amount, and the change that the next turn brings.</summary>
    Tile Item(Control row, string key, string icon, string caption, string number, string of, double? change, Func<Control> ledger, bool alarm = false, Action? press = null)
    {
        var t = row.Add(new Tile(press ?? (() => { }), " ", 10, 4, alarm ? new Color(Ui.Bad, .16f) : null) { Ledger = ledger, Name = key }).Mid(); if (press == null) t.MouseDefaultCursorShape = CursorShape.Help;
        var r = t.Body.Add(Kit.Row(9)); r.Add(Kit.Icon(alarm ? "fear" : icon, 24, alarm ? Ui.Bad : Ui.Dim)); var col = r.Add(Kit.Col(-6)).Mid(); var top = col.Add(Kit.Row(5));
        var big = top.Add(Kit.Label(number, 25, alarm ? Ui.Bad : Ui.Text, Ui.CondBold)); if (of != "") top.Add(Kit.Label(of, 17, Ui.Dim, Ui.CondSemi)); if (change is { } c && Math.Abs(c) >= .05 && !Game.V.Over) top.Add(Kit.Label(Hud.Signed(c), 17, Hud.Shade(c), Ui.CondSemi));
        col.Add(Kit.Label(caption, 14, Ui.Dim, Ui.Cond));
        // A number that has just changed lights up for a moment.
        double now = double.Parse(number); if (before.TryGetValue(key, out var old) && old != now) { big.Modulate = now > old ? Ui.Good : Ui.Warn; big.CreateTween().TweenProperty(big, "modulate", Colors.White, .7f); }
        before[key] = now; return t;
    }
    static string Whole(double x) => $"{Math.Floor(x + 1e-6):0}";
    /// <summary>The income if one Color worked at full strength.</summary>
    Income Full(House h, List<(int, int, int, int)> land, Caste c) => Balance.IncomeOf(Hud.Loyal(h, c), land, Game.V.Pace);
    static string Slack(House h, Caste c) => $"because the {c}s are {Hud.State(h.Mood(c).Obedience).Word.ToLower()}";

    void Credits(Control row, double have, Income next, House then, List<(int, int, int, int)> land)
    {
        var v = Game.V; var free = Hud.Copy(then); (free.PaysToll, free.TollFrom) = (false, 0); double full = Full(then, land, Caste.Silver).Credits, toll = full - Full(free, land, Caste.Silver).Credits, sold = Game.Orders.Where(o => o.Kind == OrderKind.Sell).Sum(o => o.Amount * Balance.SellPrice(v.Me)), change = next.Credits - next.Upkeep + sold + then.Credits; bool broke = have + change < 0 && !v.Over;
        Item(row, "credits", "credits", "credits", Whole(have), "", change, () => Hud.Ledger("Credits",
            [(full - toll, "earned by your provinces"), (toll, toll > 0 ? "from the toll at Phobos" : "for the toll at Phobos"), (next.Credits - full, Slack(then, Caste.Silver)), (sold, "for the helium-3 you sell"), (then.Credits, "from your answers"), (-next.Upkeep, "to pay your legions")],
            Whole(Math.Max(0, have + change)), $"Pays for legions, buildings, favors and rewards.\nThe first {Balance.FreeLegions} legions for each province are free. Everything costs {Balance.PerProvince * 100:0}% more credits for each province you hold, and the pay rises with it.", broke ? $"You cannot pay everyone next turn. Legions will go home, and the Grays will lose {Balance.UnpaidHurt} loyalty." : null), broke);
    }
    void Helium(Control row, double have, Income next, House then, List<(int, int, int, int)> land)
    {
        var plain = Hud.Copy(then); plain.Quota = Quota.Standard; double bought = Game.Orders.Where(o => o.Kind == OrderKind.Buy).Sum(o => o.Amount), full = Full(plain, land, Caste.Red).Helium, usual = Full(then, land, Caste.Red).Helium;
        helium = Item(row, "helium", "helium", "helium-3", Whole(have), "", next.Helium + bought, () => Hud.Ledger("Helium-3",
            [(full, "dug by your Reds"), (usual - full, $"from the {then.Quota.ToString().ToLower()} quota"), (next.Helium - usual, Slack(then, Caste.Red)), (bought, "bought by way of Phobos")],
            Whole(have + next.Helium + bought), "Needed to raise legions, to build, to attack, and to move fleets between worlds.\nClick to sell some of it, or to buy more."), press: Game.V.Over ? null : () => sale = Popover.Toggle(sale, Game, 340, () => IsInstanceValid(helium) ? helium : null, Sale));
        if (!Game.V.Over) ((HBoxContainer)helium.Body.GetChild(0)).Add(Hud.Key("Trade", sale.Showing() ? Ui.Accent : Ui.Dim));
    }
    void Influence(Control row, double have, Income next, House then, List<(int, int, int, int)> land)
    {
        double full = Full(then, land, Caste.Copper).Influence, fame = Balance.FameInfluence(then) * Game.V.Pace, change = next.Influence + then.Influence;
        Item(row, "influence", "influence", "influence", Whole(have), "", change, () => Hud.Ledger("Influence",
            [(full - fame, "earned by your House and provinces"), (fame, $"for your standing of {then.Standing:0}"), (then.Influence, "from your answers"), (next.Influence - full, Slack(then, Caste.Copper))],
            Whole(have + change), $"Pays for informants, courting minor Houses, reforms, bribes, and the claim to {Game.V.Prize}."));
    }
    void Standing(Control row, House then)
    {
        var v = Game.V; var me = v.Me; double rest = Balance.NaturalStanding(then, v.IsMine(v.Throne)), chosen = then.Standing - me.Standing, drift = Balance.StandingDrift(then, v.IsMine(v.Throne), v.Pace), praise = then.Screens == Balance.Buy ? Balance.BoughtFame * v.Pace : 0;
        Item(row, "standing", "standing", "standing", $"{me.Standing:0}", "", chosen + drift, () => Hud.Ledger("Standing",
            [(chosen, "from your choices this turn"), (drift - praise, $"as it drifts toward {rest:0}"), (praise, "from the channels you bought")], "", $"How the Society sees you, from 0 to 100. A claim needs {Balance.ClaimStanding:0}.\nVictories over rivals and rebels raise it. Defeats, scandals, unjust wars and force against minor Houses lower it.\nHolding {Lore.InText(v.Throne)} or a whole world raises the value it drifts to."));
    }
    void Commands(Control row, int left)
    {
        var v = Game.V; int all = Balance.Commands(v), n = v.Mine.Count(), plain = Balance.Commands(v.Me, false, 0), copper = v.Me.Mood(Caste.Copper).Obedience >= Obedience.Striking ? -1 : 0; bool throne = v.IsMine(v.Throne);
        Item(row, "commands", "command", all - left == 0 ? "commands" : "commands left", $"{left}", $"of {all}", null, () => Hud.Ledger("Commands",
            [(plain - copper, "for every House"), (throne ? 1 : 0, "for holding " + Lore.InText(v.Throne)), (Balance.Commands(v.Me, false, n) - plain, $"for every {Balance.ProvincesPerCommand} provinces"), (copper, "because the Coppers do not work")],
            "", "What you can do in one turn. Most orders take one command. Commands you do not use are lost."));
    }

    bool buying;
    /// <summary>The market for helium-3.</summary>
    void Sale(VBoxContainer col)
    {
        var me = Game.V.Me; double rate = buying ? Balance.BuyPrice(me) : Balance.SellPrice(me); var head = col.Add(Kit.Row(10)); head.Add(Kit.Icon("helium", 22, Ui.Accent)); head.Add(Kit.Label("Helium-3", 18, Ui.Text, Ui.Semi)).Grow(); head.Add(Kit.Label($"1 for {rate:0.##} {(rate == 1 ? "credit" : "credits")}", 15, Ui.Dim, Ui.Cond));
        if (me.DocksShut) col.Add(Kit.Label("The docks of Phobos are closed to you, so all prices are worse.", 15, Ui.Warn, wrap: true));
        if (me.SellsAlone) col.Add(Kit.Label("You hold the docks shut, and nobody else can deliver. Your helium-3 sells for more.", 15, Ui.Good, wrap: true));
        if (Game.Orders.Find(o => o.Kind is OrderKind.Sell or OrderKind.Buy) is { } sold)
        {
            col.Add(Kit.Label(sold.Kind == OrderKind.Sell ? $"{sold.Amount} helium-3 for {sold.Amount * Balance.SellPrice(me):0.##} credits. The credits arrive when the turn ends." : $"{sold.Amount} helium-3 bought for {Math.Ceiling(sold.Amount * Balance.BuyPrice(me)):0} credits. It arrives when the turn ends.", 15, Ui.Dim, wrap: true)); col.Add(Kit.Button("Take it back", () => Game.Cancel(sold), icon: "undo")); return;
        }
        col.Add(Kit.Choice([(false, "Sell", "Luna buys as much as you like."), (true, "Buy", "What you buy arrives with the new turn.")], buying, b => { buying = b; sale!.Rebuild(); }));
        var left = Checker.Left(Game.V, Game.Orders); int most = Math.Clamp((int)(buying ? left.Credits / rate : left.Helium), 1, Checker.MaxSale); amount = Math.Clamp(amount, 1, most);
        var pick = col.Add(Kit.Row(10)); var slide = new HSlider { MinValue = 1, MaxValue = Math.Max(2, most), Editable = most > 1, Step = 1, Value = amount }.Grow().Mid(); RichButton go = null!; var count = Kit.Label("", 20, Ui.Text, Ui.CondBold).Min(28); count.HorizontalAlignment = HorizontalAlignment.Right;
        pick.Add(Step("−", -1)); pick.Add(slide); pick.Add(Step("+", 1)); pick.Add(count); Order Make() => new(buying ? OrderKind.Buy : OrderKind.Sell) { Amount = amount };
        go = col.Add(Kit.Button("", () => Game.Give(Make()), Game.Why(Make()), buying ? "Buy helium-3\nIt comes from Phobos and arrives with the new turn. It takes no command." : "Sell helium-3\nLuna buys as much as you like. It takes no command.", Look.Primary)); slide.ValueChanged += x => { amount = (int)x; Show(); }; Show();
        void Show() { count.Text = $"{amount}"; go.Text = buying ? $"Buy for {Math.Ceiling(amount * rate):0} credits" : $"Sell for {amount * rate:0.##} credits"; }
        Button Step(string sign, int by) { var b = Kit.Button(sign, () => slide.Value += by, look: Look.Ghost).Min(32, 32); b.FocusMode = FocusModeEnum.None; b.AddThemeFontSizeOverride("font_size", 20); return b; }
    }

    // ------------------------------------------------------------ the match and its windows

    void Turn(Control row)
    {
        var v = Game.V; int left = v.Turns - v.Turn; var t = row.Add(new RichBox()).Mid().Tip($"Turn {v.Turn} of {v.Turns}\n" + (v.Over ? "The match is over." : $"If nobody has won when turn {v.Turns} ends, the Senate names the strongest House."));
        var r = t.Add(Kit.Row(9)); r.Add(Kit.Icon("endturn", 22, left <= 5 ? Ui.Warn : Ui.Dim)); var col = r.Add(Kit.Col(-6)).Mid(); var top = col.Add(Kit.Row(5)); top.Add(Kit.Label($"{v.Turn}", 25, Ui.Text, Ui.CondBold)); top.Add(Kit.Label($"of {v.Turns}", 17, Ui.Dim, Ui.CondSemi)); col.Add(Kit.Label("turn", 14, Ui.Dim, Ui.Cond));
    }
    void Windows(Control row)
    {
        var v = Game.V; if (Game.Window is NewsWindow) read = (v.Seat, v.Turn);
        var shaky = v.Me.Circle.Where(p => p.Loyalty < 35).ToList(); var empty = Enum.GetValues<Office>().Where(o => v.Me.Holder(o) == null).ToList(); var claims = v.Rivals.Where(r => r.Claiming).ToList();
        int fresh = read == (v.Seat, v.Turn) ? 0 : v.Me.News.Count(n => n.Turn == v.Turn - 1); int passed = v.Me.Reforms.Count;
        Open("circle", "C", "Inner circle", "The three people you rule through." + string.Concat(empty.Select(o => $"\n!{(v.Me.Circle.Find(p => p.Office == o) is { } away ? $"{away.Name}, your {o}, is a guest of {Game.HouseName(away.GuestOf)}." : $"Nobody is your {o}.")}")) + string.Concat(shaky.Select(p => $"\n!{p.Name} may soon betray you.")), empty.Count + shaky.Count, Ui.Bad, () => new CircleWindow());
        Open("rivals", "R", "Rival Houses", "Their strength, and what you can do with or against them." + string.Concat(claims.Select(r => $"\n!{Game.HouseName(r.Seat)} claims {v.Prize}.")), claims.Count, Ui.Bad, () => new RivalsWindow());
        Open("reform", "F", "Reforms", $"Lasting laws, bought with influence. {passed} of {Lore.Reforms.Length} have passed.", 0, Ui.Bad, () => new ReformsWindow());
        Open("news", "N", "News", fresh > 0 ? $"{fresh} new since your last turn." : "What has happened in the last turns.", fresh, Ui.Accent, () => new NewsWindow());
        void Open(string icon, string key, string name, string tip, int count, Color tone, Func<GameWindow> make)
        {
            if (Game.Guide?.Shows(icon) == false) return; var w = make(); bool on = Game.Window?.GetType() == w.GetType(); var t = row.Add(new Tile(() => Game.Toggle(make()), $"{name}\n{tip}", 9, 7, lit: on)).Mid(); var r = t.Body.Add(Kit.Row(7)); r.Add(Kit.Icon(icon, 26, on ? Ui.Accent : count > 0 ? Ui.Text : Ui.Dim)); r.Add(Hud.Key(key));
            if (count == 0) return;
            var b = t.Add(Hud.Count($"{count}", tone)); b.Position = new(22, -3);
        }
    }
}
