using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The six Colors that carry the House. One row at a time opens in place and shows what can be done about it.</summary>
public partial class HudColors : GamePanel
{
    static readonly Color Love = new("6fd0a4"), Dread = new("c56f94");
    Caste? open; bool opening; int fresh; ScrollContainer scroll = null!; VBoxContainer list = null!;

    /// <summary>Opens the row of a Color, for buttons elsewhere.</summary>
    public void Show(Caste c) { open = c; opening = true; Refresh(); }

    public override void Refresh()
    {
        var was = IsInstanceValid(scroll) ? (scroll.CustomMinimumSize.Y, scroll.ScrollVertical) : (0, 0); this.Clear(); var v = Game.V; AddThemeStyleboxOverride("panel", Kit.Glass(8)); fresh = 2;
        scroll = this.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Min(0, was.Item1); list = scroll.Add(Kit.Col(2)).Grow(); var (then, _) = Hud.Ahead(v, Game.Orders);
        var head = list.Add(Kit.Pad(8, 2, 8, 4)).Add(Kit.Row(8)); head.Add(new RichBox().Tip("The Colors\nEveryone is born into a Color, and each one carries a part of your House.\nA Color works for you while it is loyal, afraid, or enough of both.")).Grow().Add(Kit.Label("The Colors", 16, Ui.Accent, Ui.Semi));
        if (v.RisingPublic) { var r = head.Add(new RichBox()).Mid().Tip(Rebels()); var box = r.Add(Kit.Row(5)); box.Add(Kit.Icon("rising", 16, Hud.Rebel)); box.Add(Kit.Label($"{v.RebelRegions} of {v.RebelLimit}", 16, Hud.Rebel, Ui.CondSemi)); }
        foreach (var c in Enum.GetValues<Caste>()) if (open == null || open == c) Row(c, then); else Slim(c, then);
        var s = scroll; Callable.From(() => { if (IsInstanceValid(s)) s.ScrollVertical = was.Item2; }).CallDeferred(); opening = false;
    }
    /// <summary>The panel is as high as its rows. When many orders lie below it there is less room, and it scrolls.</summary>
    public override void _Process(double delta)
    {
        // Wrapped texts know their height only after one layout.
        if (fresh > 0) { fresh--; return; }
        float want = Math.Min(list.GetCombinedMinimumSize().Y, Game.Get<HudOrders>().Position.Y - Position.Y - GameScreen.Edge - 16); if (Math.Abs(scroll.CustomMinimumSize.Y - want) > .5f) scroll.CustomMinimumSize = new(0, want);
    }
    string Rebels() => $"The Rising holds {Count(Game.V.RebelRegions)}\nRebels gather in secret where Reds are treated badly. If they hold {Game.V.RebelLimit} provinces, every House loses.";
    static string Count(int n) => n == 0 ? "no province" : n == 1 ? "1 province" : $"{n} provinces";

    Tile Head(Container on, Caste c, House then, int air)
    {
        var m = Game.V.Me.Mood(c); var next = Hud.Next(Game.V, then, c).Obedience; string turns = next == m.Obedience || Game.V.Over ? "" : $"\nThey will be {Hud.State(next).Word.ToLower()} next turn, unless something changes.";
        return on.Add(new Tile(() => { open = open == c ? null : c; opening = true; Refresh(); }, $"{c}: {Hud.State(m.Obedience).Word.ToLower()}\n{Lore.ColorJob(c)}\nLoyalty {m.Loyalty:0}, fear {m.Fear:0}. Together they hold {m.Hold:0} of 100, and it takes 60 to keep them willing.{turns}", 8, air));
    }
    /// <summary>How a Color behaves now, or how it will behave next turn when that is about to change.</summary>
    (string Word, Color Tone) Behavior(Caste c, House then)
    {
        var now = Game.V.Me.Mood(c).Obedience; var next = Hud.Next(Game.V, then, c).Obedience; return next == now || Game.V.Over ? Hud.State(now) : ("Soon " + Hud.State(next).Word.ToLower(), Hud.State(next).Tone);
    }
    Order? Planned(Caste c) => Game.Orders.Find(o => o.Kind is OrderKind.Favor or OrderKind.Intimidate && o.Color == c);
    /// <summary>One line for a Color while the row of another one is open.</summary>
    void Slim(Caste c, House then)
    {
        var m = Game.V.Me.Mood(c); var after = then.Mood(c); var (word, tone) = Behavior(c, then); var row = Head(list, c, then, 4).Body.Add(Kit.Row(8)); row.Add(Kit.Icon(c.ToString().ToLower(), 20, Ui.Of(c)));
        row.Add(Kit.Label(c.ToString(), 15, Ui.Text, Ui.Medium)); if (Planned(c) != null) row.Add(Kit.Icon("check", 13, Ui.Accent)); row.Add(Kit.Spring()); var bars = row.Add(Kit.Col(4)).Mid().Min(50); bars.Add(new Change(m.Loyalty, after.Loyalty, Love)); bars.Add(new Change(m.Fear, after.Fear, Dread));
        var l = row.Add(Kit.Label(word, 15, tone)).Min(88); l.HorizontalAlignment = HorizontalAlignment.Right;
    }
    void Row(Caste c, House then)
    {
        var v = Game.V; var m = v.Me.Mood(c); bool on = open == c; var (word, tone) = Behavior(c, then);
        var card = list.Add(new PanelContainer()); card.AddThemeStyleboxOverride("panel", Ui.Box(on ? new Color("121b2e") : Colors.Transparent, 0, null, 0, 6)); var all = card.Add(Kit.Col(0));
        var row = Head(all, c, then, 7).Body.Add(Kit.Row(11)); row.Add(Kit.Icon(c.ToString().ToLower(), 26, Ui.Of(c))); var side = row.Add(Kit.Col(4)).Grow().Mid();
        var top = side.Add(Kit.Row(6)); top.Add(Kit.Label(c.ToString(), 17, Ui.Text, Ui.Semi)); if (Planned(c) != null) top.Add(Kit.Icon("check", 14, Ui.Accent)); top.Add(Kit.Spring()); top.Add(Kit.Label(word, 15, tone, Ui.Medium));
        var after = then.Mood(c); var bars = side.Add(Kit.Row(8));
        foreach (var (icon, now, soon, fill) in new[] { ("loyalty", m.Loyalty, after.Loyalty, Love), ("fear", m.Fear, after.Fear, Dread) }) { var b = bars.Add(Kit.Row(4)).Grow(); b.Add(Kit.Icon(icon, 13, fill)); b.Add(new Change(now, soon, fill)).Grow(); }
        if (c == Caste.Red && v.RisingPublic) { var r = side.Add(Kit.Row(5)); r.Add(Kit.Icon("rising", 14, Hud.Rebel)); r.Add(Kit.Label(v.RebelRegions == 0 ? "The Rising is in the open" : $"The Rising holds {Count(v.RebelRegions)}", 14, Hud.Rebel)); }
        if (!on) return;
        var more = all.Add(Kit.Pad(10, 0, 10, 8)); if (opening) more.Appear(); Detail(more.Add(Kit.Col(6)), c, then);
    }

    void Detail(VBoxContainer col, Caste c, House then)
    {
        var v = Game.V; var m = v.Me.Mood(c); var after = then.Mood(c);
        col.Add(Kit.Label(Lore.ColorJob(c) + (Loss(c) is var loss && loss != "" ? " " + loss : ""), 15, loss == "" ? Ui.Dim : Ui.Text, wrap: true));

        // Loyalty first, and what fear adds on top of it: the same sum that decides how a Color behaves.
        var hold = col.Add(new RichBox()).Tip("What holds them\nLoyalty counts in full, and fear fills part of what is missing.\nThey are willing from 60, slow down below that, strike below 45, and defy you below 30."); var stack = hold.Add(Kit.Col(3)); hold.MouseDefaultCursorShape = CursorShape.Help;
        var words = stack.Add(Kit.Row(5)); words.Add(Kit.Label("Your hold on them", 14, Ui.Dim)).Grow(); words.Add(Kit.Label($"{m.Hold:0}", 16, Hud.State(m.Obedience).Tone, Ui.CondBold)); words.Add(Kit.Label(m.Hold < 59.5 ? "of 60 needed" : "60 is enough", 14, Ui.Dim)); stack.Add(new Grip(m, Love, Dread));
        var grid = col.Add(new GridContainer { Columns = 3 }); grid.AddThemeConstantOverride("h_separation", 7); grid.AddThemeConstantOverride("v_separation", 0);
        void Line(bool fear, double by, string why, Color ink) { grid.Add(Kit.Icon(fear ? "fear" : "loyalty", 14, fear ? Dread : Love)); var n = grid.Add(Kit.Label(Hud.Signed(by), 15, ink, Ui.CondSemi)); n.HorizontalAlignment = HorizontalAlignment.Right; grid.Add(Kit.Label(why, 14, Ui.Dim)); }
        if (Math.Abs(after.Loyalty - m.Loyalty) >= .05) Line(false, after.Loyalty - m.Loyalty, "Your choices this turn", Ui.Text); if (Math.Abs(after.Fear - m.Fear) >= .05) Line(true, after.Fear - m.Fear, "Your choices this turn", Ui.Text);
        foreach (var (fear, by, why) in Hud.Drift(v, then, c)) Line(fear, by, why, by > 0 ? Ui.Good : fear ? Ui.Dim : Ui.Bad);

        if (Planned(c) is { } plan)
        {
            var row = col.Add(Kit.Row(8)); row.Add(Kit.Icon(Game.IconOf(plan), 20, plan.Kind == OrderKind.Favor ? Love : Dread)); row.Add(Kit.Label(plan.Kind == OrderKind.Favor ? "Favor planned" : "Threat planned", 15, Ui.Text, Ui.Medium)).Grow();
            var back = row.Add(Kit.Button("Undo", () => Game.Cancel(plan), icon: "undo")); back.FocusMode = FocusModeEnum.None; back.AddThemeFontSizeOverride("font_size", 15);
        }
        else Choices(col, c, m);
        if (c == Caste.Red) Mines(col, then.Quota);
    }
    void Choices(VBoxContainer col, Caste c, Mood m)
    {
        var other = Balance.Resents(c); double gain = Balance.FavorGain(m);
        col.Add(Kit.Action(Game, "loyalty", "Favor", $"Loyalty +{gain:0}\n{other}s −{Hud.Resentment:0}", new Order(OrderKind.Favor) { Color = c }, $"Every favor offends another Color. The {other}s resent this one, and lose {Hud.Resentment:0} loyalty.\nRepeating it soon is worth less.", Love));
        col.Add(Kit.Action(Game, "fear", "Intimidate", $"Fear +{Hud.Threat:0}, loyalty −{Hud.Hurt:0}", new Order(OrderKind.Intimidate) { Color = c }, "Fear is quick, but it fades, and a public defeat can break it everywhere at once.\n" + (c == Caste.Red ? "It feeds the Rising in all your provinces." : "It feeds the Rising a little."), Dread));
    }

    /// <summary>What it costs that a Color holds back, or nothing while it is willing.</summary>
    string Loss(Caste c)
    {
        var v = Game.V; var m = v.Me.Mood(c); if (m.Obedience == Obedience.Willing) return ""; bool strike = m.Obedience >= Obedience.Striking;
        var calm = Hud.Loyal(v.Me, c); var land = v.Mine.Select(r => (r.Id, r.Mines, r.Markets, r.Troops ?? 0)).ToList(); Income now = Balance.IncomeOf(v.Me, land, v.Pace), full = Balance.IncomeOf(calm, land, v.Pace);
        double Short(double a, double b) => Math.Round((1 - a / b) * 100); double weaker = Short(Balance.TroopQuality(v.Me), Balance.TroopQuality(calm));
        return c switch
        {
            Caste.Silver => $"You now earn {Short(now.Credits, full.Credits)}% fewer credits.", Caste.Copper => $"You now get {Short(now.Influence, full.Influence)}% less influence" + (strike ? " and one command fewer." : "."), Caste.Red => $"You now get {Short(now.Helium, full.Helium)}% less helium-3.",
            Caste.Blue => strike ? "They refuse to fly." : "They still fly.", Caste.Gray when strike => $"Your troops now fight {weaker}% worse, and nobody enlists.", _ => $"Your troops now fight {weaker}% worse.",
        };
    }

    void Mines(VBoxContainer col, Quota planned)
    {
        var info = new[] { (Quota.Merciful, "70% helium-3. Reds slowly warm to you."), (Quota.Standard, "Normal helium-3. Reds slowly sour."), (Quota.Brutal, "140% helium-3. Reds grow to hate you.") };
        var box = col.Add(Kit.Col(4)); box.Add(Kit.Heading("Mine quota", "mine"));
        box.Add(Kit.Choice(info.Select(x => (x.Item1, x.Item1.ToString(), $"{x.Item1} quota\n{x.Item2}" + (x.Item1 == Quota.Brutal ? " The Rising grows faster." : x.Item1 == Quota.Merciful ? " The Rising grows slower." : "") + "\nIt takes no command and stays until you change it.")), planned, Set, Game.V.Over ? "The match is over." : null));
    }
    void Set(Quota q) { Game.Orders.RemoveAll(o => o.Kind == OrderKind.SetQuota); if (q == Game.V.Me.Quota) Game.Refresh(); else Game.Give(new Order(OrderKind.SetQuota) { Quota = q }); }

    /// <summary>A slim bar from 0 to 100 that also shows where the planned orders will take it.</summary>
    partial class Change : Control
    {
        readonly double now, soon; readonly Color fill;
        public Change() { }
        public Change(double now, double soon, Color fill) { (this.now, this.soon, this.fill) = (now, soon, fill); CustomMinimumSize = new(30, 5); SizeFlagsVertical = SizeFlags.ShrinkCenter; }
        public override void _Draw()
        {
            void Bar(double to, Color c) { float w = Size.X * (float)to / 100; if (w >= 1) DrawStyleBox(Ui.Box(c, 0, null, 0, 2), new Rect2(0, 0, Math.Max(w, Size.Y), Size.Y)); }
            Bar(100, new("070b14")); if (soon > now + .5) Bar(soon, new(fill, .4f)); Bar(Math.Min(now, soon), fill); if (soon < now - .5) { float x = Size.X * (float)soon / 100; DrawRect(new(x, 0, Size.X * (float)(now - soon) / 100, Size.Y), new(fill, .4f)); }
        }
    }

    /// <summary>One bar for the hold over a Color: loyalty, then what fear adds, against the marks where their behavior changes.</summary>
    partial class Grip : Control
    {
        readonly Mood m = null!; readonly Color love, dread;
        public Grip() { }
        public Grip(Mood m, Color love, Color dread) { (this.m, this.love, this.dread) = (m, love, dread); CustomMinimumSize = new(0, 14); MouseFilter = MouseFilterEnum.Pass; }
        public override void _Draw()
        {
            const float top = 3, high = 8; float X(double p) => Size.X * (float)p / 100; DrawStyleBox(Ui.Box(new Color("070b14"), 0, null, 0, 4), new Rect2(0, top, Size.X, high));
            if (m.Hold > 1) DrawStyleBox(Ui.Box(dread, 0, null, 0, 4), new Rect2(0, top, Math.Max(high, X(m.Hold)), high)); if (m.Loyalty > 1) DrawStyleBox(Ui.Box(love, 0, null, 0, 4), new Rect2(0, top, Math.Max(high, X(m.Loyalty)), high));
            foreach (int at in new[] { 30, 45, 60 }) DrawRect(new Rect2(X(at), 0, 1, Size.Y), new(1, 1, 1, at == 60 ? .9f : .4f));
        }
    }
}
