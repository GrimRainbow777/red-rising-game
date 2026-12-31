using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The bar at the top, one hairline over the whole width. The crest of the House hangs out of it on the left and the winged pyramid with the turn on the axis of the window.
/// On either side of the pyramid stands what the House has: goods on the left, its name on the right. The windows are at the far end.
/// </summary>
public partial class HudTop : GamePanel
{
    /// <summary>The middle of the ring, its radius, and the width of one resource and of one button.</summary>
    const int Axis = 41, Ring = 38, Item = 134, Slot = 58;
    /// <summary>The width at the right end where help and menu are. They can always be reached, also in the first lessons.</summary>
    public const int Always = 2 * Slot + 12;
    Tile? helium; Popover? sale; int amount = 10; readonly Dictionary<string, double> before = []; (int Seat, int Turn) read; int seat = -1;
    readonly Control on = new(), doors = new(); (PlayerView?, Type?, string) lit; readonly RichBox clock = new(); readonly Wings wings = new() { Radius = Ring }; readonly StyleBoxFlat plate = Ui.Box(new Color(Ui.Glass, .96f));

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", plate); this.Add(on).Quiet(); this.Add(doors).Quiet(); var hold = this.Add(new Control()).Quiet(); hold.Add(clock).Add(wings).Quiet(); clock.MouseDefaultCursorShape = CursorShape.Help;
        (clock.AnchorLeft, clock.AnchorRight) = (.5f, .5f); (clock.OffsetLeft, clock.OffsetRight, clock.OffsetTop, clock.OffsetBottom) = (-Ring - 2, Ring + 2, Axis - Ring - 2, Axis + Ring + 2);
    }
    /// <summary>Puts something on the bar. Part is where across the window it is measured from.</summary>
    T Put<T>(T c, float part, float x, float wide, float y = 0, float high = GameScreen.TopHeight, Control? into = null) where T : Control { (into ?? on).Add(c); (c.AnchorLeft, c.AnchorRight) = (part, part); (c.OffsetLeft, c.OffsetRight, c.OffsetTop, c.OffsetBottom) = (x, x + wide, y, y + high); return c; }

    public override void Refresh()
    {
        on.Clear(); var v = Game.V; var me = v.Me; if (seat != v.Seat) { seat = v.Seat; before.Clear(); amount = 10; } var info = Lore.Of(me.Id); var alarm = v.Rivals.FirstOrDefault(r => r.Claiming) is { } foe && !v.Over ? Ui.Ink(foe.Id) : (Color?)null;
        plate.BorderWidthBottom = alarm == null ? 1 : 2; plate.BorderColor = alarm ?? Ui.Line; string about = $"^House {info.Name}\n{Lore.Paced(info.Strength, v.Pace)}\n{info.Problem}";
        var name = Put(new RichBox().Tip(about), 0, 114, 0).Add(Kit.Col(-3)); name.Alignment = BoxContainer.AlignmentMode.Center; name.Add(Hud.Label("House " + info.Name, 20, Ui.Accent, Ui.Title)); name.Add(Hud.Label(info.Words, 14, Ui.Dim));
        Put(new Crest { House = me.Id }.Tip(about), 0, 9, 98, 1, 98);

        var left = Checker.Left(v, Game.Orders); var (then, land) = Hud.Ahead(v, Game.Orders); best = Balance.IncomeOf(Hud.Paying(v, then, true), land, v.Pace); then = Hud.Paying(v, then); var next = Balance.IncomeOf(then, land, v.Pace);
        coming = Hud.Coming(v, Game.Orders); Credits(left.Credits, next, then, land); Helium(left.Helium, next, then, land); Influence(left.Influence, next, then, land); Standing(then);
        foreach (int side in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Put(new ColorRect { Color = Ui.Faint }.Quiet(), .5f, side * (Beside + Item * (i + 1)), 1, 12, 36);
        Turn(alarm); Windows(); if (sale.Showing()) sale!.Rebuild();
    }

    // ------------------------------------------------------------ what you have

    /// <summary>Where the first resource begins, seen from the axis. The wings end just before.</summary>
    static readonly int Beside = (int)Wings.Span(Ring) + 24;
    /// <summary>One resource: icon, amount, the change that the next turn brings, and its name. Every one has its place, so nothing moves when a number grows.</summary>
    Tile Show(int place, string key, string icon, string caption, string number, double? change, Func<Control> ledger, bool alarm = false, Action? press = null)
    {
        var t = Put(new Tile(press ?? (() => { }), " ", 0, 0, alarm ? new Color(Ui.Bad, .16f) : null) { Ledger = ledger, Name = key }, .5f, place < 0 ? -Beside + Item * place : Beside + Item * (place - 1), Item, high: GameScreen.TopHeight - 1); if (press == null) t.Explains(Game);
        var row = t.Body.Add(Kit.Pad(13, 0, 2, 1)).Add(Kit.Row(10)); row.Add(Kit.Icon(alarm ? "warning" : icon, 25, alarm ? Ui.Bad : Ui.Text)); var col = row.Add(Kit.Col(-5)).Mid(); var top = col.Add(Kit.Row(5));
        // Four digits and a big change beside them would touch the line to the next resource.
        bool full = change is { } more && number.Length + Hud.Signed(more).Length > 7;
        var big = top.Add(Hud.Label(number, full ? 22 : 25, alarm ? Ui.Bad : Ui.Text, Ui.CondBold)); if (change is { } c && Math.Abs(c) >= .05 && !Game.V.Over) top.Add(Hud.Label(Hud.Signed(c), full ? 15 : 17, Hud.Shade(c), Ui.CondSemi)); var foot = col.Add(Kit.Row(6)); foot.Add(Hud.Label(caption, 14, Ui.Dim, Ui.Cond));
        if (press != null) { if (!Hud.Tight) foot.Add(Hud.Label("Trade", 14, Ui.Text, Ui.CondSemi)); foot.Add(new Chevron { Down = true }).Mid(); }
        // A number that has just changed lights up for a moment.
        double now = double.Parse(number); if (before.TryGetValue(key, out var old) && old != now) { big.Modulate = now > old ? Ui.Good : Ui.Warn; big.CreateTween().TweenProperty(big, "modulate", Colors.White, .7f); }
        before[key] = now; return t;
    }
    int broken = -1;   // 1 while the House cannot pay its legions, and -1 before the first look
    Income best; (double Credits, double Helium, double Influence, double Standing) coming;
    /// <summary>The bar shows what is certain. When it depends on luck whether a Color works more than that, the sum below it says so.</summary>
    static string Luck(double sure, double most, Caste c) => most - sure < .05 ? "" : $"\nUp to {most - sure:0.#} more if the {c}s take your orders well.";
    /// <summary>The income if one Color worked at full strength.</summary>
    Income Full(House h, List<(int, int, int, int)> land, Caste c) => Balance.IncomeOf(Hud.Loyal(h, c), land, Game.V.Pace);
    static string Slack(House h, Caste c) => $"because the {c}s are {Hud.State(h.Mood(c).Obedience).Word.ToLower()}";

    void Credits(double have, Income next, House then, List<(int, int, int, int)> land)
    {
        var v = Game.V; var free = Hud.Copy(then); (free.PaysToll, free.TollFrom) = (false, 0); double full = Full(then, land, Caste.Silver).Credits, toll = full - Full(free, land, Caste.Silver).Credits, sold = Game.Orders.Where(o => o.Kind == OrderKind.Sell).Sum(o => o.Amount * Balance.SellPrice(v.Me)), change = coming.Credits; bool broke = have + change < 0 && !v.Over; if (broke && broken == 0) Sfx.Play("ui_broke", wait: .5f); broken = broke ? 1 : 0;
        Show(-2, "credits", "credits", "credits", Hud.Points(have), change, () => Hud.Ledger("Credits",
            [(full - toll, "earned by your provinces"), (toll, toll > 0 ? "from the toll at Phobos" : "for the toll at Phobos"), (next.Credits - full, Slack(then, Caste.Silver)), (sold, "for the helium-3 you sell, when the turn ends"), (then.Credits, "from your answers"), (-next.Upkeep, "to pay your legions")],
            Hud.Points(Math.Max(0, have + change)), $"Pays for legions, buildings, favors and rewards.\nThe first {Balance.FreeLegions} legions for each province are free. Everything costs {Balance.PerProvince * 100:0}% more credits for each province you hold, and the pay rises with it." + Luck(next.Credits, best.Credits, Caste.Silver), broke ? $"You cannot pay everyone next turn. Legions will go home, and the Grays will lose {Balance.UnpaidHurt} loyalty." : null), broke);
    }
    void Helium(double have, Income next, House then, List<(int, int, int, int)> land)
    {
        var plain = Hud.Copy(then); plain.Quota = Quota.Standard; double bought = Game.Orders.Where(o => o.Kind == OrderKind.Buy).Sum(o => o.Amount), change = coming.Helium, full = Full(plain, land, Caste.Red).Helium, usual = Full(then, land, Caste.Red).Helium;
        helium = Show(-1, "helium", "helium", "helium-3", Hud.Points(have), change, () => Hud.Ledger("Helium-3",
            [(full, "dug by your Reds"), (usual - full, $"from the {then.Quota.ToString().ToLower()} quota"), (next.Helium - usual, Slack(then, Caste.Red)), (bought, "bought by way of Phobos, when the turn ends"), (then.Helium, "from your answers")],
            Hud.Points(have + change), "Needed to raise legions, to build, to attack, and to move fleets between worlds.\nClick to sell some of it, or to buy more." + Luck(next.Helium, best.Helium, Caste.Red)), press: Game.V.Over ? null : Trade);
    }
    void Influence(double have, Income next, House then, List<(int, int, int, int)> land)
    {
        double full = Full(then, land, Caste.Copper).Influence, fame = Balance.FameInfluence(then) * Game.V.Pace, change = coming.Influence;
        Show(1, "influence", "influence", "influence", Hud.Points(have), change, () => Hud.Ledger("Influence",
            [(full - fame, "earned by your House and provinces"), (fame, $"for your standing of {Hud.Points(then.Standing)}"), (then.Influence, "from your answers"), (next.Influence - full, Slack(then, Caste.Copper))],
            Hud.Points(have + change), $"Pays for informants, courting minor Houses, reforms, bribes, and the claim to {Game.V.Prize}." + Luck(next.Influence, best.Influence, Caste.Copper)));
    }
    void Standing(House then)
    {
        var v = Game.V; var me = v.Me; double rest = Balance.NaturalStanding(then, v.IsMine(v.Throne)), chosen = then.Standing - me.Standing, drift = Balance.StandingDrift(then, v.IsMine(v.Throne), v.Pace), praise = then.Screens == Balance.Buy ? Balance.BoughtFame * v.Pace : 0;
        Show(2, "standing", "standing", "standing", Hud.Points(me.Standing), coming.Standing, () => Hud.Ledger("Standing",
            [(chosen, "from your choices this turn"), (drift - praise, $"as it drifts toward {rest:0}"), (praise, "from the channels you bought")], "", $"How the Society sees you, from 0 to 100. A claim needs {Balance.ClaimStanding:0}.\nVictories over rivals and rebels raise it. Defeats, scandals, unjust wars and force against minor Houses lower it.\nHolding {Lore.InText(v.Throne)} or a whole world raises the value it drifts to."));
    }

    bool buying;
    public void Trade() => sale = Popover.Toggle(sale, Game, 400, () => IsInstanceValid(helium) ? helium : null, Sale);
    /// <summary>When the other half of a trade arrives, and from when on it can be spent.</summary>
    string When(bool bought) => Game.V.Turn >= Game.V.Turns ? "This is the last turn, so what comes in when it ends can no longer be spent." : bought ? $"The helium-3 arrives when this turn ends. You can use it from turn {Game.V.Turn + 1} on." : $"The credits arrive when this turn ends. They help to pay your legions then, and you can spend them from turn {Game.V.Turn + 1} on.";
    /// <summary>The market for helium-3.</summary>
    void Sale(VBoxContainer col)
    {
        var me = Game.V.Me; double rate = buying ? Balance.BuyPrice(me) : Balance.SellPrice(me); var head = col.Add(Kit.Row(10)); head.Add(Kit.Icon("helium", 22, Ui.Accent)); head.Add(Hud.Label("Helium-3", 16, Ui.Text, Ui.Head)).Grow(); head.Add(Hud.Label($"1 for {rate:0.##} {(rate == 1 ? "credit" : "credits")}", 16, Ui.Dim, Ui.Cond)); col.Add(Kit.Ticks());
        if (me.DocksShut) col.Add(Hud.Label("The docks of Phobos are closed to you, so all prices are worse.", 15, Ui.Warn, wrap: true));
        if (me.SellsAlone) col.Add(Hud.Label("You hold the docks shut, and nobody else can deliver. Your helium-3 sells for more.", 15, Ui.Good, wrap: true));
        if (Game.Orders.Find(o => o.Kind is OrderKind.Sell or OrderKind.Buy) is { } sold)
        {
            col.Add(Hud.Label(sold.Kind == OrderKind.Sell ? $"{sold.Amount} helium-3 for {sold.Amount * Balance.SellPrice(me):0.##} credits. {When(false)}" : $"{sold.Amount} helium-3 bought for {Math.Ceiling(sold.Amount * Balance.BuyPrice(me)):0} credits. {When(true)}", 15, Ui.Dim, wrap: true)); col.Add(Kit.Button("Take it back", () => Game.Cancel(sold), icon: "undo")); return;
        }
        col.Add(Kit.Choice([(false, "Sell", "Luna buys as much as you like. The helium-3 leaves now, and the credits come when the turn ends."), (true, "Buy", "You pay now, and the helium-3 comes when the turn ends.")], buying, b => { buying = b; sale!.Rebuild(); }));
        var left = Checker.Left(Game.V, Game.Orders); int most = Math.Clamp((int)(buying ? left.Credits / rate : left.Helium), 1, Checker.MaxSale); amount = Math.Clamp(amount, 1, most);
        var pick = col.Add(new Amount(amount, most)); RichButton go = null!; Order Make() => new(buying ? OrderKind.Buy : OrderKind.Sell) { Amount = amount };
        // The two halves of a trade happen at different times, and that decides what can be paid for this turn.
        var now = col.Add(Kit.Row(8)); now.Add(Kit.Icon(buying ? "credits" : "helium", 17, Ui.Dim)); var gone = now.Add(Hud.Label("", 15, Ui.Text)); var later = col.Add(Kit.Row(8)); later.Add(Kit.Icon(buying ? "helium" : "credits", 17, Ui.Accent)); var got = later.Add(Hud.Label("", 15, Ui.Text));
        go = col.Add(Kit.Button("", () => Game.Give(Make()), Game.Why(Make()), (buying ? "Buy helium-3\nIt comes from Phobos. " : "Sell helium-3\nLuna buys as much as you like. ") + When(buying) + " It takes no command.", Look.Primary)); col.Add(Hud.Label(When(buying), 14, Ui.Dim, wrap: true)); pick.Changed += x => { amount = x; Show(); }; Show();
        void Show() { go.Text = Words(); gone.Text = buying ? $"{Math.Ceiling(amount * rate):0} credits leave now" : $"{amount} helium-3 leaves now"; got.Text = buying ? $"{amount} helium-3 comes when turn {Game.V.Turn} ends" : $"{amount * rate:0.##} {(amount * rate == 1 ? "credit comes" : "credits come")} when turn {Game.V.Turn} ends"; }
        string Words() => buying ? $"Buy for {Math.Ceiling(amount * rate):0} credits" : $"Sell for {amount * rate:0.##} {(amount * rate == 1 ? "credit" : "credits")}";
    }

    // ------------------------------------------------------------ the match and its windows

    /// <summary>The turn stands in the pyramid, and its wings fill from left to right until the match ends. When a rival claims the seat, the ring takes their color.</summary>
    void Turn(Color? alarm)
    {
        var v = Game.V; int left = v.Turns - v.Turn; clock.Tip($"Turn {v.Turn} of {v.Turns}\n" + (v.Over ? "The match is over." : $"If nobody has won when turn {v.Turns} ends, the Senate names the strongest House."));
        (wings.Text, wings.Under, wings.Share, wings.Steps, wings.Lit, wings.Ink, wings.Tone) = ($"{v.Turn}", $"of {v.Turns}", (float)v.Turn / v.Turns, v.Turns, alarm ?? Ui.Accent, alarm ?? Ui.Text, left <= 5 && !v.Over ? Ui.Warn : Ui.Dim); wings.Paint();
    }
    /// <summary>The doors to the windows. They stay as they are until another window is open, or the turn is.</summary>
    public void Windows()
    {
        var v = Game.V; if (Game.Window is NewsWindow) read = (v.Seat, v.Turn);
        var now = (v, Game.Window?.GetType(), string.Concat(new[] { "circle", "rivals", "reform", "news" }.Select(p => Game.Guide?.Shows(p) == false ? '0' : '1')) + read + Hud.Tight); if (now == lit) return; lit = now; doors.Clear();
        var shaky = v.Me.Circle.Where(p => p.GuestOf < 0 && (Balance.MayBetray(p) || p.Trait != Trait.Devoted && p.Loyalty < 35)).ToList(); var empty = Enum.GetValues<Office>().Where(o => v.Me.Holder(o) == null).ToList(); var claims = v.Rivals.Where(r => r.Claiming).ToList();
        int fresh = read == (v.Seat, v.Turn) ? 0 : Broadcast.Of(v, Broadcast.Last(v)).Count, passed = v.Me.Reforms.Count;
        Open(5, "circle", "circle", "C", "Circle", "Inner circle\nThe three people you rule through." + string.Concat(empty.Select(o => $"\n!{(v.Me.Circle.Find(p => p.Office == o) is { } away ? $"{away.Name}, your {o}, is a guest of {Game.HouseName(away.GuestOf)}." : $"Nobody is your {o}.")}")) + string.Concat(shaky.Select(p => $"\n!{p.Name} may {(Balance.MayBetray(p) ? "betray you on any turn" : "soon betray you")}.")), empty.Count + shaky.Count, Ui.Bad, () => new CircleWindow());
        Open(4, "rivals", "rivals", "R", "Rivals", "Rival Houses\nTheir strength, and what you can do with or against them." + string.Concat(claims.Select(r => $"\n!{Game.HouseName(r.Seat)} claims {v.Prize}.")), claims.Count, Ui.Bad, () => new RivalsWindow());
        Open(3, "reform", "reform", "F", "Reforms", $"Reforms\nLasting laws, bought with influence. {passed} of {Lore.Reforms.Length} have passed.", 0, Ui.Bad, () => new ReformsWindow());
        Open(2, "news", "hc", "N", "HC", "HC\nWhat the holoCans in your lands are showing. " + (fresh > 0 ? $"{fresh} new since your last turn." : "What has happened in the last turns."), fresh, Ui.Silver, () => new NewsWindow());
        Door(1, "help", "Help", "How to play\nEvery rule and every key.", false, () => Dialogs.Help(Game, false, () => { Game.CloseModal(); Game.Refresh(); }));
        Door(0, "menu", "Menu", "Menu\nSave, load, or leave the match.\nKey: Esc", false, () => Dialogs.Pause(Game));
        void Open(int slot, string part, string icon, string key, string name, string tip, int count, Color tone, Func<GameWindow> make)
        {
            if (Game.Guide?.Shows(part) == false) return; var t = Door(slot, icon, name, $"{tip}\nKey: {key}", Game.Window?.GetType() == make().GetType(), () => Game.Toggle(make()), count > 0);
            if (count > 0) { var b = t.Add(Hud.Count($"{count}", tone)); b.Position = new(Slot / 2 + 9, 6); }
        }
    }
    /// <summary>A quiet button with its word below. Slots are counted from the right.</summary>
    Tile Door(int slot, string icon, string name, string tip, bool lit, Action press, bool fresh = false)
    {
        var t = Put(new Tile(press, tip, 0, 0, lit: lit), 1, -6 - Slot * (slot + 1), Slot, high: GameScreen.TopHeight - 1, into: doors); var col = t.Body.Add(Kit.Col(1)); col.Alignment = BoxContainer.AlignmentMode.Center; var ink = lit ? Ui.Onyx : fresh ? Ui.Text : Ui.Dim;
        var i = col.Add(Kit.Icon(icon, 26, lit ? Ui.Onyx : Ui.Text)); i.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; col.Add(Hud.Label(name, 14, ink, Ui.Medium)).HorizontalAlignment = HorizontalAlignment.Center;
        // Under the pointer the words light up, not only the ground.
        t.MouseEntered += () => { if (!lit) col.Modulate = new(1.45f, 1.45f, 1.45f); }; t.MouseExited += () => col.Modulate = Colors.White; return t;
    }

    /// <summary>The crest of the House. It hangs out of the bar over the map, so it casts a soft shadow.</summary>
    partial class Crest : Control
    {
        public HouseId House;
        public Crest() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text);
        public override void _Draw()
        {
            var art = Ui.Crest(House); for (int i = 3; i >= 1; i--) DrawTextureRect(art, new Rect2(-i * 1.5f, i * 1.6f, Size.X + i * 3, Size.Y + i * 2), false, new(0, 0, 0, .28f)); DrawTextureRect(art, new Rect2(default, Size), false);
        }
    }
}
