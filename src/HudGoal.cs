using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The line under the winged pyramid: how close anyone is to the prize of this match. It stands free over the map like an inscription, and it opens into every way this match can end.
/// When somebody claims the seat it becomes a plate in the color of their House, the loudest thing on the screen.
/// </summary>
public partial class HudGoal : GamePanel
{
    Popover? ways; Tile sign = null!; const int High = 36, Plate = 78;
    /// <summary>Where it ends. The plate of a claim is higher than the line, and the map makes room for it.</summary>
    public int Low { get; private set; }

    public override void Refresh()
    {
        this.Clear(); Low = GameScreen.GoalTop + High; AddThemeStyleboxOverride("panel", none); var v = Game.V; var row = this.Add(Kit.Row(10)); row.Alignment = BoxContainer.AlignmentMode.Center; var claim = Game.Orders.Find(o => o.Kind == OrderKind.PressClaim);
        if (v.Over) Over(row);
        else if (v.Rivals.FirstOrDefault(r => r.Claiming) is { } rival) Alarm(row, rival);
        else if (v.Me.Claiming) Reign(row);
        else if (claim != null) { Say(row, "Your claim goes out when the turn ends"); row.Add(Kit.Button("Take it back", () => Game.Cancel(claim), icon: "undo")).Mid().Min(0, High).FocusMode = FocusModeEnum.None; }
        else if (Checker.ClaimProblem(v) == null) Now(row);
        else Progress(row);
        if (ways.Showing()) ways!.Rebuild();
    }

    // ------------------------------------------------------------ the line and the plate

    static readonly StyleBoxEmpty none = new();
    Tile Make(Container row, int air) => sign = row.Add(new Tile(() => { if (Game.V.Over) Dialogs.End(Game); else Open(); }, "", air, 0)).Mid();
    /// <summary>Shows every way this match can end, or hides them again.</summary>
    public void Open() => ways = Popover.Toggle(ways, Game, 800, () => IsInstanceValid(sign) ? sign : null, Ways);
    /// <summary>Words that stand free between two hairlines. They light up under the pointer.</summary>
    Container Free(Container row, Color? line = null, int air = 64)
    {
        var t = Make(row, air); foreach (var s in Kit.States) t.AddThemeStyleboxOverride(s, none); t.Draw += () => Hud.Band(t, new(default, t.Size), t.IsHovered() ? new(1, 1, 1, .8f) : line, t.IsHovered() ? .97f : .9f, air);
        var r = t.Body.Min(0, High).Add(Kit.Row(12)); r.Alignment = BoxContainer.AlignmentMode.Center; return r;
    }
    static Control More() => new Chevron { Down = true }.Mid();

    void Say(Container row, string text) { var r = Free(row, new(Ui.Accent, .8f)); r.Add(Kit.Icon("claim", 24, Ui.Accent)); r.Add(Hud.Label(text, 17, Ui.Text, Ui.Semi)); r.Add(More()); }
    /// <summary>What a claim still needs, two conditions on either side of the crown, which hangs on the axis right below the pyramid.</summary>
    void Progress(Container row)
    {
        var v = Game.V; int n = v.Mine.Count(); var gold = v.Me.Mood(Caste.Gold).Obedience; var r = Free(row); var left = r.Add(Kit.Row(18)); r.Add(Kit.Icon("claim", 26, Ui.Accent)); var right = r.Add(Kit.Row(18)); left.Alignment = BoxContainer.AlignmentMode.End;
        void Need(Container to, bool met, string big, string small) { var x = to.Add(Kit.Row(6)); x.Add(Mark(met)); if (big != "") x.Add(Hud.Label(big, 18, Ui.Text, Ui.CondBold)); x.Add(Hud.Label(small, 15, met ? Ui.Text : Ui.Dim, Ui.Medium)); }
        Need(left, n >= v.ClaimRegions, n >= v.ClaimRegions ? $"{n}" : $"{n} of {v.ClaimRegions}", "provinces"); Need(left, v.IsMine(v.Throne), "", v.IsMine(v.Throne) ? GameScreen.Place(v.Throne) : $"Take {Lore.InText(v.Throne)}");
        Need(right, v.Me.Standing >= Balance.ClaimStanding, v.Me.Standing >= Balance.ClaimStanding ? $"{Hud.Points(v.Me.Standing)}" : $"{Hud.Points(v.Me.Standing)} of {Balance.ClaimStanding:0}", "standing"); Need(right, gold == Obedience.Willing, "", "Willing Golds"); right.Add(More());
        float wide = Math.Max(left.GetCombinedMinimumSize().X, right.GetCombinedMinimumSize().X); left.Min(wide); right.Min(wide);
    }
    /// <summary>The claim is within reach: the button hangs on the axis, in the middle of the line. If only its price is missing, it says what.</summary>
    void Now(Container row)
    {
        var r = Free(row, new(Ui.Accent, .8f), 40).Quiet(); var left = r.Add(Kit.Row(7)).Quiet(); left.Alignment = BoxContainer.AlignmentMode.End; left.Add(Kit.Icon("check", 15, Ui.Good)).Mid(); left.Add(Hud.Label("Within your reach", 15, Ui.Text, Ui.Medium)); var mid = r.Add(Kit.Row(0)).Quiet(); var right = r.Add(Kit.Row(9)).Quiet(); right.Add(Hud.Label($"Then hold it for {Turns(Game.V.ClaimHold)}", 15, Ui.Text, Ui.Medium)); right.Add(More());
        float wide = Math.Max(left.GetCombinedMinimumSize().X, right.GetCombinedMinimumSize().X); left.Min(wide); right.Min(wide); sign.Body.Quiet().MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Inherited;
        var o = new Order(OrderKind.PressClaim); bool ready = Game.Why(o) == null; var b = mid.Add(Kit.Button($"Claim {Game.V.Prize}", Plan, Game.Why(o), Terms(), Look.Primary, "claim")).Mid().Min(0, High + 6); b.FocusMode = FocusModeEnum.None; b.AddThemeFontSizeOverride("font_size", 17); b.AddThemeConstantOverride("icon_max_width", 24);
        if (ready) { var box = (StyleBoxFlat)b.GetThemeStylebox("normal").Duplicate(); b.AddThemeStyleboxOverride("normal", box); b.Pulse(box, Ui.Accent.Lightened(.4f)); return; }
        var cost = Kit.Cost(Balance.PriceOf(Game.V.Me, o), Game, 17); b.Add(cost); cost.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight); cost.GrowHorizontal = GrowDirection.Begin; cost.OffsetRight = cost.OffsetLeft = -16;
        var off = (StyleBoxFlat)b.GetThemeStylebox("disabled").Duplicate(); off.BgColor = Ui.Glass; off.BorderColor = new(Ui.Accent, .7f); off.ContentMarginRight = 32 + cost.GetCombinedMinimumSize().X; b.AddThemeStyleboxOverride("disabled", off); foreach (var c in new[] { "font_disabled_color", "icon_disabled_color" }) b.AddThemeColorOverride(c, Ui.Text);
    }
    /// <summary>Opens everything that a claim asks for and sets loose, so that nobody claims the seat without knowing what comes next. Festus explains it in his own words, so in the tutorial the order goes out at once.</summary>
    void Plan() { if (Game.Guide != null) Game.Give(new Order(OrderKind.PressClaim)); else { ways?.Close(); Game.Open(new ClaimWindow()); } }
    string Terms() => $"Claim {Game.V.Prize}\nHold {Lore.InText(Game.V.Throne)} and {Game.V.ClaimRegions} provinces for {Game.V.ClaimHold} more turns and the match is yours. The turn of the claim does not count.\nEvery rival gains a just cause for war against you, and your truces end.\nCost: {Kit.CostText(Balance.PriceOf(Game.V.Me, new Order(OrderKind.PressClaim)))}";

    /// <summary>The plate of a claim: whose it is, what can be done about it, and how many turns are left.</summary>
    void Proclaim(Container row, HouseId? who, Color back, string title, string text, int left = 0, int all = 0, bool glow = true)
    {
        Low = GameScreen.GoalTop + Plate; var t = Make(row, 0); var ink = Hud.On(back); foreach (var s in new[] { "normal", "hover", "pressed" }) { var b = Ui.Box(s == "hover" ? back.Lightened(.16f) : s == "pressed" ? back.Darkened(.12f) : back); b.ShadowColor = new(0, 0, 0, .5f); b.ShadowSize = 16; t.AddThemeStyleboxOverride(s, b); if (glow && s == "normal") t.Pulse(b, back.Lightened(.3f)); }
        t.Draw += () => t.DrawRect(new Rect2(new(4.5f, 4.5f), t.Size - new Vector2(9, 9)), new(ink, .55f), false, Ui.Hair);
        var r = t.Body.Min(0, Plate).Add(Kit.Pad(who == null ? 30 : 118, 6, 26, 8)).Add(Kit.Row(34)); var words = r.Add(Kit.Col(1)).Mid(); words.Add(Hud.Label(title, Fit(title, 23, Ui.Title), ink, Ui.Title)); words.Add(Hud.Label(text, Fit(text, 16, Ui.Medium), ink, Ui.Medium));
        // The plate hangs on the axis of the screen and must end before the panel on the right.
        int Fit(string say, int size, Font font) { float room = Math.Max(1600, Game.Size.X) - 2 * (GameScreen.RightWidth + 2 * GameScreen.Edge) - (who == null ? 56 : 144) - (all > 0 ? 136 : 0); while (size > 14 && font.GetStringSize(say, fontSize: size).X > room) size--; return size; }
        if (who is { } h) { var c = t.Add(Kit.Badge(h, 100)).Quiet(); (c.Position, c.Size) = (new(12, -8), new(100, 100)); }
        if (all <= 0) return; var count = r.Add(Kit.Row(10)).Mid(); count.Add(Hud.Label($"{left}", 50, ink, Ui.CondBold)); var side = count.Add(Kit.Col(4)).Mid(); side.Add(Hud.Label(left == 1 ? "turn left" : "turns left", 16, ink, Ui.CondSemi)); side.Add(new Bars(all, all - left, ink, new(ink, .28f), 7, 4, 14));
    }
    void Over(Container row)
    {
        var v = Game.V; string who = v.Winner < 0 ? "" : Game.HouseName(v.Winner); HouseId? house = v.Winner < 0 ? null : Game.HouseOf(v.Winner);
        Proclaim(row, house, house is { } h ? Ui.Of(h) : Ui.RebelRed, v.Outcome switch { Outcome.Claim => $"{who} takes {v.Prize}", Outcome.Conquest => $"{who} has no rivals left", Outcome.Standing => $"The Senate names {who} first", _ => "The Rising has won" }, "The match is over. Click for the final result.", glow: false);
    }
    void Reign(Container row)
    {
        var v = Game.V; int left = Math.Max(0, v.ClaimHold - v.Me.ClaimTurns), spare = v.Mine.Count() - v.ClaimRegions; string text = spare == 0 ? "You cannot lose a single province." : $"You can lose {spare} {(spare == 1 ? "province" : "provinces")}, but never {Lore.InText(v.Throne)}.";
        text = $"Won when turn {ClaimPlan.Span(v).Last} ends. {text}";
        if (Balance.GuardOf(v) is { Heir: >= 0 } g && g.Master == v.Seat) text = $"The Praetorians may leave you: {g.Chance * 100:0}%";
        Proclaim(row, v.Me.Id, Ui.Accent, $"You claim {v.Prize}", text, left, v.ClaimHold);
    }
    void Alarm(Container row, RivalView who)
    {
        var v = Game.V; int left = Math.Max(0, who.ClaimHold - who.ClaimTurns); string text = $"To stop it, take {Lore.InText(v.Throne)}{(Balance.GuardOf(v) is { Heir: >= 0 } ? "" : " or " + Many(v, who))}" + (Balance.GuardOf(v) is { Heir: >= 0 } g ? $". The Praetorians look to {(g.Heir == v.Seat ? "you" : Game.HouseName(g.Heir))}: {g.Chance * 100:0}%" : ".");
        Proclaim(row, who.Id, Ui.Of(who.Id), $"{Game.HouseName(who.Seat)} claims the seat", text, left, who.ClaimHold);
    }
    /// <summary>How many provinces a claimant must lose before the claim falls.</summary>
    public static string Many(PlayerView v, RivalView who) => Math.Max(1, who.Regions - v.ClaimRegions + 1) is 1 ? "1 of their provinces" : $"{who.Regions - v.ClaimRegions + 1} of their provinces";
    static string Turns(int n) => n == 1 ? "1 turn" : $"{n} turns";

    // ------------------------------------------------------------ every way to win and to lose

    /// <summary>What wins on one side and what loses on the other. Whatever is urgent stands on the left.</summary>
    /// <summary>The score of a rival, counted only from what everybody can see. The loyalty of their Colors comes on top.</summary>
    double Seen(RivalView r) => new Tally(r.Regions, r.Worlds.Count, Game.V.Regions[Game.V.Throne].Owner == r.Seat, r.Standing, 0, r.Reforms.Count).Total;
    void Ways(VBoxContainer all)
    {
        var sides = all.Add(Kit.Row(20)); VBoxContainer col = null!; VBoxContainer Side(int wide) => sides.Add(Kit.Col(12)).Min(wide);
        var v = Game.V; int n = v.Mine.Count(); string throne = Lore.InText(v.Throne); var alive = v.Rivals.Where(r => r.Alive).ToList(); var claimer = v.Rivals.FirstOrDefault(r => r.Claiming);
        VBoxContainer Way(string icon, Color tone, string title, string state, Color shade)
        {
            var r = col.Add(Kit.Row(14)); var i = r.Add(Kit.Icon(icon, 26, tone)); i.SizeFlagsVertical = SizeFlags.ShrinkBegin; var c = r.Add(Kit.Col(2)).Grow(); var h = c.Add(Kit.Row(8)); h.Add(Hud.Label(title, 17, Ui.Text, Ui.Semi)).Grow(); h.Add(Hud.Label(state, 17, shade, Ui.CondSemi)); return c;
        }
        void Say(Container c, string text) => c.Add(Hud.Label(text, 15, Ui.Dim, wrap: true));

        // Whatever is urgent comes first.
        void Wall() => sides.Add(new ColorRect { Color = Ui.Faint }.Quiet()).Min(1);
        if (claimer != null) { col = Side(312); Lose(); Wall(); col = Side(411); Win(); } else { col = Side(425); Win(); Wall(); col = Side(298); Lose(); }

        void Win()
        {
            col.Add(Kit.Heading("Ways to win"));
            var seat = Way("claim", Ui.Accent, $"Claim {v.Prize}", v.Me.Claiming ? $"{Turns(Math.Max(0, v.ClaimHold - v.Me.ClaimTurns))} left" : "", Ui.Accent);
            if (v.Me.Claiming) { Say(seat, $"Keep {throne} and at least {v.ClaimRegions} provinces until turn {ClaimPlan.Span(v).Last} ends. You hold {n}."); More(seat, "Who can break it, and where"); }
            else
            {
                Say(seat, $"When all of this is true, make your claim. Then keep {throne} and the provinces for {v.ClaimHold} turns.");
                var list = seat.Add(new GridContainer { Columns = 2 }).Grow(); list.AddThemeConstantOverride("h_separation", 12); list.AddThemeConstantOverride("v_separation", 1);
                void Need(bool met, string text) { var x = list.Add(Kit.Row(7)).Grow(); x.Add(Mark(met)); x.Add(Hud.Label(text, 15, met ? Ui.Good : Ui.Text)); }
                Need(n >= v.ClaimRegions, $"{v.ClaimRegions} provinces: you hold {n}"); Need(v.IsMine(v.Throne), v.IsMine(v.Throne) ? $"{GameScreen.Place(v.Throne)} is yours" : $"Hold {throne}"); Need(v.Me.Standing >= Balance.ClaimStanding, $"{Balance.ClaimStanding:0} standing: you have {Hud.Points(v.Me.Standing)}"); var gold = v.Me.Mood(Caste.Gold).Obedience; Need(gold == Obedience.Willing, gold == Obedience.Willing ? "Your Golds are willing" : $"Willing Golds: now {Hud.State(gold).Word.ToLower()}");
                var o = new Order(OrderKind.PressClaim); if (Game.Guide == null) More(seat, "Plan your claim"); else if (Game.Orders.Any(x => x.Kind == OrderKind.PressClaim)) Say(seat, "Your claim goes out when the turn ends."); else { var act = Kit.Action(Game, "claim", "Make your claim", "Every rival gains a just cause for war", o, $"Your truces end, and you must hold on for {v.ClaimHold} turns."); act.FocusMode = FocusModeEnum.None; seat.Add(Kit.Gap(2)); seat.Add(act); }
            }
            // The Citadel can be won without a battle. Nobody would think of that without being told.
            if (v.Throne == Lore.Citadel && !v.Me.Claiming)
            {
                int quick = Balance.ClaimHold(v.Turns, true); bool open = v.HomeFleet;
                if (v.Scepter == v.Seat) Say(Way("scepter", Ui.Accent, "The Dawn Scepter", "yours", Ui.Accent), $"The Senate stands behind you, so your claim is won after {quick} turns instead of {Balance.ClaimHold(v.Turns)}. You keep the Scepter for as long as you hold {throne}.");
                else if (v.Scepter >= 0) Say(Way("scepter", Ui.Dim, "The Dawn Scepter", Game.HouseName(v.Scepter), Ui.Of(Game.HouseOf(v.Scepter))), $"The Senate stands behind whoever carries it, so a claim of theirs is won after {quick} turns. Take {throne} from them, and the Scepter is yours.");
                else if (open) Say(Way("scepter", Ui.Dim, "The quiet way into the Citadel", v.Me.Standing >= Balance.SenateStanding ? "open to you" : $"from {Balance.SenateStanding:0} standing", v.Me.Standing >= Balance.SenateStanding ? Ui.Good : Ui.Dim), $"The walls are high and the home fleet guards Luna. But a House of good standing can court the Praetorians. When they open the gates, the Senate hands over the Dawn Scepter, and a claim is won after {quick} turns.");
            }
            void More(VBoxContainer c, string text) { c.Add(Kit.Gap(2)); var b = c.Add(Kit.Button(text, () => { ways?.Close(); Game.Open(new ClaimWindow()); }, tip: $"{text}\nWhat the claim asks for, which turns count, what each rival will do, and where you are weak.", icon: "claim")); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; b.FocusMode = FocusModeEnum.None; }
            if (Balance.GuardOf(v) is { } guard)
            {
                var (word, tone) = GuardText.State(v, guard); var way = Way("praetorian", guard.Heir < 0 ? Ui.Dim : tone, "The Praetorian Guard", word, tone); Say(way, GuardText.Text(v, guard, Game));
            }
            var best = alive.OrderByDescending(r => r.Regions).ThenByDescending(r => r.Standing).FirstOrDefault(); int turns = v.Turns - v.Turn;
            var senate = Way("standing", Ui.Dim, "Be the strongest before the Senate", v.Over ? "" : turns == 0 ? "this turn" : $"in {Turns(turns)}", turns <= 5 ? Ui.Warn : Ui.Dim);
            Say(senate, $"After turn {v.Turns} the strongest House wins. Provinces count most, then {throne}, whole worlds, standing, loyal Colors and reforms." + (best == null ? "" : $" You hold {n} and have {Hud.Points(v.Me.Standing)} standing. The largest rival, {Game.HouseName(best.Seat)}, holds {best.Regions} and has {Hud.Points(best.Standing)}."));
            if (!v.Over) { var t = Tally.Of(v); var p = t.Points; var row = senate.Add(new RichBox().Tip($"Your score today\n{Parts()}\nOnly the count after turn {v.Turns} matters. Nobody knows how loyal the Colors of a rival are, so theirs can be higher by up to {100 * Balance.ScoreLoyalty:0}.")).Add(Kit.Row(6)); row.Add(Hud.Label("A count today would give you", 15, Ui.Text)); row.Add(Hud.Label($"{t.Total:0}", 19, Ui.Accent, Ui.CondBold)); row.Add(Hud.Label("points.", 15, Ui.Text)); if (best != null) { row.Add(Hud.Label($"{Lore.Of(best.Id).Name}: at least", 15, Ui.Dim)); row.Add(Hud.Label($"{Seen(best):0}", 17, Ui.Text, Ui.CondSemi)); }
                string Parts() => string.Join("\n", new[] { (p.Provinces, $"for {(t.Provinces == 1 ? "1 province" : $"{t.Provinces} provinces")}, {Balance.ScoreProvince} each"), (p.Worlds, $"for whole worlds, {Balance.ScoreWorld} each"), (p.Seat, $"for {throne}"), (p.Standing, $"for {Hud.Points(t.Standing)} standing"), (p.Colors, $"for the loyalty of your Colors, {Hud.Points(t.Loyalty)} on average"), (p.Reforms, $"for {(t.Reforms == 1 ? "1 reform" : $"{t.Reforms} reforms")}, {Balance.ScoreReform} each") }.Where(x => x.Item1 != 0).Select(x => $"{x.Item1} {x.Item2}")); }
            Say(Way("fallen", Ui.Dim, "Outlast every other House", $"{v.Rivals.Count - alive.Count} of {v.Rivals.Count} fallen", Ui.Dim), "A House falls when it loses its last province.");
        }
        void Lose()
        {
            col.Add(Kit.Heading("Ways to lose"));
            if (claimer != null)
            {
                var c = Way("claim", Ui.Ink(claimer.Id), $"{Lore.Of(claimer.Id).Name} takes the seat", $"{Turns(Math.Max(0, claimer.ClaimHold - claimer.ClaimTurns))} left", Ui.Bad);
                Say(c, $"Take {throne}, or push them below {v.ClaimRegions} provinces. They hold {claimer.Regions}." + (claimer.Relation == Relation.War ? "" : " You need to declare war first, and nobody will blame you for it."));
                var show = c.Add(Kit.Button($"Show me {throne}", () => { ways?.Close(); Game.Select(v.Throne, true); }, icon: "globe")); show.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; show.FocusMode = FocusModeEnum.None;
            }
            else Say(Way("claim", Ui.Dim, "A rival takes the seat", "no claim yet", Ui.Dim), $"Any House can claim it under the same terms. Taking {throne} from them ends their claim.");
            var rising = Way("rising", v.RisingPublic ? Hud.Rebel : Ui.Dim, "The Rising wins", v.RisingPublic ? $"{v.RebelRegions} of {v.RebelLimit}" : "in hiding", v.RisingPublic ? Hud.Rebel : Ui.Dim);
            if (v.RisingPublic) rising.Add(new Meter(100.0 * v.RebelRegions / v.RebelLimit, Hud.Rebel, 5)).Grow(); Say(rising, $"If rebels hold {v.RebelLimit} provinces, every House loses.{Hud.Rumor(v)}");
            Say(Way("fallen", Ui.Dim, "Your House falls", n == 1 ? "1 province left" : $"{n} provinces", n <= 2 ? Ui.Bad : Ui.Dim), "It happens the moment you lose your last province.");
        }
    }

    internal static Control Mark(bool met) => met ? Kit.Icon("check", 15, Ui.Good) : new Unmet();
}
