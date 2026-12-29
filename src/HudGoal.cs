using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The pill under the top bar: how close anyone is to the prize of this match. It opens into every way this match can end.</summary>
public partial class HudGoal : GamePanel
{
    Popover? ways; Tile pill = null!;

    public override void Refresh()
    {
        this.Clear(); AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); var v = Game.V; var row = this.Add(Kit.Row(8)); var claim = Game.Orders.Find(o => o.Kind == OrderKind.PressClaim);
        if (v.Over) Over(row);
        else if (v.Rivals.FirstOrDefault(r => r.Claiming) is { } rival) Alarm(row, rival);
        else if (v.Me.Claiming) Reign(row);
        else if (claim != null) { Say(row, Ui.Accent, "Your claim goes out when the turn ends", true); Loose(row.Add(Kit.Button("Take it back", () => Game.Cancel(claim), icon: "undo"))); }
        else if (Checker.ClaimProblem(v) == null) { Say(row, Ui.Accent, $"{GameScreen.Upper(v.Prize)} is within your reach"); Now(row); }
        else Progress(row);
        if (ways.Showing()) ways!.Rebuild();
    }

    // ------------------------------------------------------------ the pill in its different states

    Tile Pill(Container row, Color? line = null, bool glow = false)
    {
        pill = row.Add(new Tile(() => { if (Game.V.Over) Dialogs.End(Game); else ways = Popover.Toggle(ways, Game, 480, () => IsInstanceValid(pill) ? pill : null, Ways); }, "", 16, 7)).Mid(); pill.Min(0, 44);
        foreach (var s in new[] { "normal", "hover", "pressed" })
        {
            var b = Kit.Glass(0); b.SetCornerRadiusAll(22); if (line is { } c) { b.BorderColor = c; b.SetBorderWidthAll(2); b.BgColor = new Color("0b1120").Lerp(c, .16f); }
            if (s != "normal") b.BgColor = b.BgColor.Blend(new(1, 1, 1, .06f)); pill.AddThemeStyleboxOverride(s, b); if (glow && s == "normal") pill.Pulse(b, line!.Value);
        }
        return pill;
    }
    /// <summary>Gives a button that is already on the panel the round shape of the pill beside it.</summary>
    static RichButton Loose(RichButton b) { b.FocusMode = FocusModeEnum.None; b.Mid().Min(0, 44); foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) { var x = (StyleBoxFlat)b.GetThemeStylebox(s).Duplicate(); x.SetCornerRadiusAll(22); x.ContentMarginLeft = x.ContentMarginRight = 18; b.AddThemeStyleboxOverride(s, x); } return b; }
    static void Chevron(Control row) => row.Add(new Arrow()).Mid();

    void Say(Container row, Color tone, string text, bool glow = false)
    {
        var r = Pill(row, tone, glow).Body.Add(Kit.Row(10)); r.Add(Kit.Icon("claim", 24, tone)); r.Add(Kit.Label(text, 17, Ui.Text, Ui.Semi)); Chevron(r);
    }
    void Over(Container row)
    {
        var v = Game.V; string who = v.Winner < 0 ? "" : Game.HouseName(v.Winner); var tone = v.Winner < 0 ? Hud.Rebel : Ui.Ink(Game.HouseOf(v.Winner));
        Say(row, tone, v.Outcome switch { Outcome.Claim => $"{who} takes {v.Prize}", Outcome.Conquest => $"{who} has no rivals left", Outcome.Standing => $"The Senate names {who} first", _ => "The Rising has won" });
    }
    void Progress(Container row)
    {
        var v = Game.V; int n = v.Mine.Count(); var gold = v.Me.Mood(Caste.Gold).Obedience; var r = Pill(row).Body.Add(Kit.Row(18)); r.Add(Kit.Icon("claim", 24, Ui.Accent));
        void Need(bool met, string big, string small) { var x = r.Add(Kit.Row(5)); x.Add(Mark(met)); if (big != "") x.Add(Kit.Label(big, 19, met ? Ui.Good : Ui.Text, Ui.CondBold)); x.Add(Kit.Label(small, 15, met ? Ui.Good : Ui.Dim)); }
        Need(n >= v.ClaimRegions, n >= v.ClaimRegions ? $"{n}" : $"{n} of {v.ClaimRegions}", "provinces"); Need(v.IsMine(v.Throne), "", v.IsMine(v.Throne) ? GameScreen.Place(v.Throne) : $"Take {Lore.InText(v.Throne)}"); Need(v.Me.Standing >= Balance.ClaimStanding, v.Me.Standing >= Balance.ClaimStanding ? $"{v.Me.Standing:0}" : $"{v.Me.Standing:0} of {Balance.ClaimStanding:0}", "standing"); Need(gold == Obedience.Willing, "", "Willing Golds"); Chevron(r);
    }
    /// <summary>The claim is within reach. If only its price is missing, the button says what.</summary>
    void Now(Container row)
    {
        var o = new Order(OrderKind.PressClaim); bool ready = Game.Why(o) == null; var b = Loose(row.Add(Kit.Button($"Claim {Game.V.Prize}", () => Game.Give(o), Game.Why(o), Terms(), Look.Primary, "claim"))); b.AddThemeFontSizeOverride("font_size", 18); b.AddThemeConstantOverride("icon_max_width", 24);
        if (ready) { b.Pulse((StyleBoxFlat)b.GetThemeStylebox("normal"), Ui.Accent); return; }
        var cost = Kit.Cost(Balance.PriceOf(Game.V.Me, o), Game, 17); b.Add(cost); cost.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight); cost.GrowHorizontal = GrowDirection.Begin; cost.OffsetRight = -18; cost.OffsetLeft = -18;
        var box = (StyleBoxFlat)b.GetThemeStylebox("disabled"); box.BgColor = Ui.Glass; box.BorderColor = new(Ui.Accent, .6f); box.ContentMarginRight = 34 + cost.GetCombinedMinimumSize().X; foreach (var c in new[] { "font_disabled_color", "icon_disabled_color" }) b.AddThemeColorOverride(c, Ui.Text);
    }
    string Terms() => $"Claim {Game.V.Prize}\nHold {Lore.InText(Game.V.Throne)} and {Game.V.ClaimRegions} provinces for {Game.V.ClaimHold} more turns and the match is yours.\nEvery rival gains a just cause for war against you, and your truces end.\nCost: {Kit.CostText(Balance.PriceOf(Game.V.Me, new Order(OrderKind.PressClaim)))}";

    void Reign(Container row)
    {
        var v = Game.V; int left = Math.Max(0, v.ClaimHold - v.Me.ClaimTurns), spare = v.Mine.Count() - v.ClaimRegions; var r = Pill(row, Ui.Accent, true).Body.Add(Kit.Row(12)); r.Add(Kit.Icon("claim", 26, Ui.Accent));
        r.Add(Kit.Label($"The seat is yours in {Turns(left)}", 18, Ui.Text, Ui.Semi)); r.Add(new Track(v.ClaimHold, Math.Max(0, v.Me.ClaimTurns), Ui.Accent)).Mid();
        if (Balance.GuardOf(v) is { Heir: >= 0 } g && g.Master == v.Seat) r.Add(Kit.Label($"The Praetorians may leave you: {g.Chance * 100:0}%", 16, Ui.Bad, Ui.Semi));
        else r.Add(Kit.Label(spare == 0 ? "You cannot lose a single province" : $"You can lose {spare} {(spare == 1 ? "province" : "provinces")}, but never {Lore.InText(v.Throne)}", 15, spare == 0 ? Ui.Warn : Ui.Dim)); Chevron(r);
    }
    void Alarm(Container row, RivalView who)
    {
        var v = Game.V; int left = Math.Max(0, who.ClaimHold - who.ClaimTurns); var ink = Ui.Ink(who.Id); var r = Pill(row, ink, true).Body.Add(Kit.Row(12)); r.Add(Kit.Badge(who.Id, 30));
        r.Add(Kit.Label($"{Game.HouseName(who.Seat)} takes the seat in {Turns(left)}", 18, ink, Ui.Semi)); r.Add(new Track(who.ClaimHold, Math.Max(0, who.ClaimTurns), ink)).Mid(); r.Add(Balance.GuardOf(v) is { Heir: >= 0 } g ? Kit.Label($"The Praetorians look to {(g.Heir == v.Seat ? "you" : Game.HouseName(g.Heir))}: {g.Chance * 100:0}%", 16, g.Heir == v.Seat ? Ui.Good : Ui.Text) : Kit.Label($"Take {Lore.InText(v.Throne)} to stop it", 16, Ui.Text)); Chevron(r);
    }
    static string Turns(int n) => n == 1 ? "1 turn" : $"{n} turns";

    // ------------------------------------------------------------ every way to win and to lose

    void Ways(VBoxContainer col)
    {
        var v = Game.V; int n = v.Mine.Count(); string throne = Lore.InText(v.Throne); var alive = v.Rivals.Where(r => r.Alive).ToList(); var claimer = v.Rivals.FirstOrDefault(r => r.Claiming);
        VBoxContainer Way(string icon, Color tone, string title, string state, Color shade)
        {
            var r = col.Add(Kit.Row(12)); var i = r.Add(Kit.Icon(icon, 24, tone)); i.SizeFlagsVertical = SizeFlags.ShrinkBegin; var c = r.Add(Kit.Col(2)).Grow(); var h = c.Add(Kit.Row(8)); h.Add(Kit.Label(title, 17, Ui.Text, Ui.Semi)).Grow(); h.Add(Kit.Label(state, 17, shade, Ui.CondSemi)); return c;
        }
        void Say(Container c, string text) => c.Add(Kit.Label(text, 15, Ui.Dim, wrap: true));

        // Whatever is urgent comes first.
        if (claimer != null) { Lose(); Win(); } else { Win(); Lose(); }

        void Win()
        {
            col.Add(Kit.Heading("Ways to win"));
            var seat = Way("claim", Ui.Accent, $"Claim {v.Prize}", v.Me.Claiming ? $"{Turns(Math.Max(0, v.ClaimHold - v.Me.ClaimTurns))} left" : "", Ui.Accent);
            if (v.Me.Claiming) Say(seat, $"Keep {throne} and at least {v.ClaimRegions} provinces until then. You hold {n}.");
            else
            {
                Say(seat, $"When all of this is true, make your claim. Then keep {throne} and the provinces for {v.ClaimHold} turns.");
                var list = seat.Add(new GridContainer { Columns = 2 }).Grow(); list.AddThemeConstantOverride("h_separation", 16); list.AddThemeConstantOverride("v_separation", 1);
                void Need(bool met, string text) { var x = list.Add(Kit.Row(7)).Grow(); x.Add(Mark(met)); x.Add(Kit.Label(text, 15, met ? Ui.Good : Ui.Text)); }
                Need(n >= v.ClaimRegions, $"{v.ClaimRegions} provinces: you hold {n}"); Need(v.IsMine(v.Throne), v.IsMine(v.Throne) ? $"{GameScreen.Place(v.Throne)} is yours" : $"Hold {throne}"); Need(v.Me.Standing >= Balance.ClaimStanding, $"{Balance.ClaimStanding:0} standing: you have {v.Me.Standing:0}"); Need(v.Me.Mood(Caste.Gold).Obedience == Obedience.Willing, "Willing Golds");
                var o = new Order(OrderKind.PressClaim); if (Game.Orders.Any(x => x.Kind == OrderKind.PressClaim)) Say(seat, "Your claim goes out when the turn ends."); else { var act = Kit.Action(Game, "claim", "Make your claim", "Every rival gains a just cause for war", o, $"Your truces end, and you must hold on for {v.ClaimHold} turns."); act.FocusMode = FocusModeEnum.None; seat.Add(Kit.Gap(2)); seat.Add(act); }
            }
            // The Citadel can be won without a battle. Nobody would think of that without being told.
            if (v.Throne == Lore.Citadel && !v.Me.Claiming)
            {
                int quick = Balance.ClaimHold(v.Turns, true); bool open = v.HomeFleet;
                if (v.Scepter == v.Seat) Say(Way("influence", Ui.Accent, "The Dawn Scepter", "yours", Ui.Accent), $"The Senate stands behind you, so your claim is won after {quick} turns instead of {Balance.ClaimHold(v.Turns)}. You keep the Scepter for as long as you hold {throne}.");
                else if (v.Scepter >= 0) Say(Way("influence", Ui.Dim, "The Dawn Scepter", Game.HouseName(v.Scepter), Ui.Of(Game.HouseOf(v.Scepter))), $"The Praetorians chose them, so a claim of theirs is won after {quick} turns. Take {throne} from them, and the Scepter is yours.");
                else if (open) Say(Way("influence", Ui.Dim, "The quiet way into the Citadel", v.Me.Standing >= Balance.SenateStanding ? "open to you" : $"from {Balance.SenateStanding:0} standing", v.Me.Standing >= Balance.SenateStanding ? Ui.Good : Ui.Dim), $"The walls are high and the home fleet guards Luna. But a House of good standing can court the Praetorians. When they open the gates, the Senate hands over the Dawn Scepter, and a claim is won after {quick} turns.");
            }
            if (Balance.GuardOf(v) is { } guard)
            {
                var (word, tone) = GuardText.State(v, guard); var way = Way("fort", guard.Heir < 0 ? Ui.Dim : tone, "The Praetorian Guard", word, tone); Say(way, GuardText.Text(v, guard, Game));
            }
            var best = alive.OrderByDescending(r => r.Regions).ThenByDescending(r => r.Standing).FirstOrDefault(); int turns = v.Turns - v.Turn;
            var senate = Way("standing", Ui.Dim, "Be the strongest before the Senate", v.Over ? "" : turns == 0 ? "this turn" : $"in {Turns(turns)}", turns <= 5 ? Ui.Warn : Ui.Dim);
            Say(senate, $"After turn {v.Turns} the strongest House wins. Provinces count most, then {throne}, whole worlds, standing, loyal Colors and reforms." + (best == null ? "" : $" You hold {n} and have {v.Me.Standing:0} standing. The largest rival, {Game.HouseName(best.Seat)}, holds {best.Regions} and has {best.Standing:0}."));
            Say(Way("attack", Ui.Dim, "Outlast every other House", $"{v.Rivals.Count - alive.Count} of {v.Rivals.Count} fallen", Ui.Dim), "A House falls when it loses its last province.");
        }
        void Lose()
        {
            col.Add(Kit.Heading("Ways to lose"));
            if (claimer != null)
            {
                var c = Way("claim", Ui.Ink(claimer.Id), $"{Game.HouseName(claimer.Seat)} takes the seat", $"{Turns(Math.Max(0, claimer.ClaimHold - claimer.ClaimTurns))} left", Ui.Bad);
                Say(c, $"Take {throne}, or push them below {v.ClaimRegions} provinces. They hold {claimer.Regions}." + (claimer.Relation == Relation.War ? "" : " You need to declare war first, and nobody will blame you for it."));
                var show = c.Add(Kit.Button($"Show me {throne}", () => { ways?.Close(); Game.Select(v.Throne, true); }, icon: "globe")); show.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; show.FocusMode = FocusModeEnum.None;
            }
            else Say(Way("claim", Ui.Dim, "A rival takes the seat", "no claim yet", Ui.Dim), $"Any House can claim it under the same terms. Taking {throne} from them ends their claim.");
            var rising = Way("rising", v.RisingPublic ? Hud.Rebel : Ui.Dim, "The Rising wins", v.RisingPublic ? $"{v.RebelRegions} of {v.RebelLimit}" : "in hiding", v.RisingPublic ? Hud.Rebel : Ui.Dim);
            if (v.RisingPublic) rising.Add(new Meter(100.0 * v.RebelRegions / v.RebelLimit, Hud.Rebel, 5)).Grow(); Say(rising, $"If rebels hold {v.RebelLimit} provinces, every House loses.{Hud.Rumor(v)}");
            Say(Way("exit", Ui.Dim, "Your House falls", n == 1 ? "1 province left" : $"{n} provinces", n <= 2 ? Ui.Bad : Ui.Dim), "It happens the moment you lose your last province.");
        }
    }

    static Control Mark(bool met) => met ? Kit.Icon("check", 15, Ui.Good) : new Ring().Min(15, 15).Mid();
    /// <summary>An empty ring: a condition that is not met yet.</summary>
    partial class Ring : Control
    {
        public Ring() => MouseFilter = MouseFilterEnum.Ignore;
        public override void _Draw() => DrawArc(Size / 2, Size.X / 2 - 2, 0, Mathf.Tau, 24, Ui.Dim, 1.5f, true);
    }
    /// <summary>A small arrow that says there is more below.</summary>
    partial class Arrow : Control
    {
        public Arrow() { CustomMinimumSize = new(12, 8); MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw() => DrawPolyline([new(1, 1), new(6, 6), new(11, 1)], Ui.Dim, 1.8f, true);
    }
    /// <summary>The turns of a claim as short bars. Those that have passed are filled.</summary>
    partial class Track : Control
    {
        readonly int all, done; readonly Color ink;
        public Track() { }
        public Track(int all, int done, Color ink) { (this.all, this.done, this.ink) = (all, done, ink); CustomMinimumSize = new(all * 11 - 3, 12); MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw() { for (int i = 0; i < all; i++) DrawRect(new Rect2(i * 11, 0, 8, Size.Y), i < done ? ink : new Color(ink, .25f)); }
    }
}
