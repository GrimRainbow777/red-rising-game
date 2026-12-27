using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The match screen. It keeps a list of planned orders and redraws itself from the player's view.
/// Nothing here changes the match: only ending the turn does, by handing the orders to IMatch.
/// </summary>
public partial class GameScreen : Control
{
    public Main Main = null!; public LocalMatch Match = null!;
    enum Tab { Province, Circle, Rivals, Reforms, News }

    PlayerView v = null!; int seat; readonly List<Order> orders = []; Tab tab = Tab.Province; int selected = -1;
    readonly HashSet<int> done = [];
    MapView map = null!; Container top = null!, colors = null!, goal = null!, tabs = null!, side = null!, plan = null!, report = null!; ScrollContainer sideScroll = null!; Control modal = null!;

    public override void _Ready()
    {
        var root = this.Add(Ui.Col(0)).Fill();
        top = root.Add(Strip(Ui.Panel, 10)).Add(Ui.Row(22));
        var mid = root.Add(Ui.Row(0)).Grow(true, true);

        var left = mid.Add(new PanelContainer { CustomMinimumSize = new Vector2(286, 0) }); left.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, 12, null, 0, 0));
        colors = left.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Add(Ui.Col(5)).Grow(true, true);

        var centre = mid.Add(Ui.Col(0)).Grow(true, true);
        goal = centre.Add(Strip(new Color("17100d"), 8)).Add(Ui.Row(16));
        var stage = centre.Add(new Control { ClipContents = true }).Grow(true, true);
        map = stage.Add(new MapView()).Fill(); map.Picked += r => { selected = r; tab = Tab.Province; Refresh(true); };
        var corner = stage.Add(new MarginContainer { MouseFilter = MouseFilterEnum.Ignore, GrowVertical = GrowDirection.Begin }); corner.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        corner.AddThemeConstantOverride("margin_left", 12); corner.AddThemeConstantOverride("margin_bottom", 12);
        report = corner.Add(Ui.Col(4)); report.MouseFilter = MouseFilterEnum.Ignore;

        var right = mid.Add(new PanelContainer { CustomMinimumSize = new Vector2(388, 0) }); right.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Panel, 12, null, 0, 0));
        var rcol = right.Add(Ui.Col(10)); tabs = rcol.Add(Ui.Row(4));
        sideScroll = rcol.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Grow(true, true); side = sideScroll.Add(Ui.Col(10)).Grow(true, true);

        plan = root.Add(Strip(Ui.Panel, 10)).Add(Ui.Row(10));
        modal = this.Add(new Control { Visible = false }).Fill();

        var humans = Match.HumanSeats; seat = humans.Count > 0 ? humans[0] : 0;
        if (humans.Count > 1) Hand(seat); else BeginTurn(seat);
    }
    PanelContainer Strip(Color bg, int pad) { var p = new PanelContainer(); var s = Ui.Box(bg, pad, null, 0, 0); s.ContentMarginLeft = s.ContentMarginRight = 16; p.AddThemeStyleboxOverride("panel", s); return p; }

    // ------------------------------------------------------------ turn flow

    void BeginTurn(int who)
    {
        bool changed = seat != who; seat = who; orders.Clear(); v = Match.View(seat); modal.Visible = false;
        if (selected < 0 || v.Turn == 1 || changed) selected = v.Mine.FirstOrDefault()?.Id ?? Lore.Agea;
        Refresh(true);
        if (v.Over) ShowEnd(); else if (v.Turn == 1) ShowHelp(true); else NextDecision();
    }

    void EndTurn()
    {
        int before = v.Turn;
        if (!Match.Submit(seat, orders.ToList())) { done.Add(seat); Hand(Match.HumanSeats.First(s => !done.Contains(s))); return; }
        done.Clear(); var humans = Match.HumanSeats;
        if (humans.Count == 0) { BeginTurn(seat); return; }
        if (humans.Count > 1) Hand(humans[0]); else BeginTurn(humans[0]);
    }

    /// <summary>Between two people at one computer, hide the screen until the next one is sitting down.</summary>
    void Hand(int next)
    {
        var view = Match.View(next); if (view.Over) { BeginTurn(next); return; }
        var c = Dialog(480, solid: true); c.Add(new Sigil(view.Me.Id, 90) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter });
        var l = c.Add(Ui.Label("House " + Lore.Of(view.Me.Id).Name, 28, Ui.Of(view.Me.Id), Ui.Title)); l.HorizontalAlignment = HorizontalAlignment.Center;
        l = c.Add(Ui.Label("Everyone else, look away.", 17, Ui.Dim)); l.HorizontalAlignment = HorizontalAlignment.Center;
        c.Add(Ui.Button("I am ready", () => BeginTurn(next), main: true)).GrabFocus();
    }

    void NextDecision()
    {
        var d = v.Me.Decisions.FirstOrDefault(d => orders.All(o => o.Kind != OrderKind.Answer || o.Decision != d.Id));
        if (d == null) { modal.Visible = false; Refresh(); return; }
        var ev = Events.Of(d.Key); var c = Dialog(620);
        string text = ev.Text.Replace("{house}", d.FromHouse >= 0 && v.Rival(d.FromHouse) is { } r ? "House " + Lore.Of(r.Id).Name : "A rival")
            .Replace("{ambitious}", v.Me.Circle.MinBy(p => p.Loyalty) is { } p ? $"{p.Office}, {p.Name}," : "adviser");
        c.Add(Ui.Label(ev.Title, 28, Ui.Text, Ui.Title, true)); c.Add(Ui.Label(text, 18, Ui.Text, wrap: true));
        if (d.Key == "duel" && v.Me.Holder(Office.Heir) is { } mine && v.Rival(d.FromHouse)?.Circle.FirstOrDefault(x => x.Office == Office.Heir) is { } his)
            c.Add(Ui.Label($"Your champion is {mine.Name}, Blade {mine.Blade}. Theirs is {his.Name}, Blade {his.Blade}.", 16, Ui.Gold, wrap: true));
        c.Add(Ui.Gap(4));
        for (int i = 0; i < ev.Options.Length; i++)
        {
            int choice = i; var o = ev.Options[i]; var card = c.Add(Ui.Col(2));
            card.Add(Ui.Button(o.Label, () => { orders.Add(new Order(OrderKind.Answer) { Decision = d.Id, Choice = choice }); NextDecision(); })).Grow();
            card.Add(Ui.Label(o.Hint, 15, Ui.Dim, wrap: true));
        }
    }

    Container Dialog(int width, bool solid = false)
    {
        modal.Clear(); modal.Visible = true;
        modal.Add(new ColorRect { Color = solid ? Ui.Ink : new Color(0, 0, 0, .62f) }).Fill();
        var card = modal.Add(new CenterContainer()).Fill().Add(Ui.Card(Ui.Panel, 28, Ui.Gold)); card.CustomMinimumSize = new Vector2(width, 0);
        return card.Add(Ui.Col(12));
    }

    void ShowHelp(bool first)
    {
        var c = Dialog(760);
        c.Add(Ui.Label("Ruling Mars", 30, Ui.Text, Ui.Title));
        void P(string h, string t) { c.Add(Ui.Label(h, 18, Ui.Gold, Ui.Head)); c.Add(Ui.Label(t, 17, Ui.Text, wrap: true)); }
        P("The goal", $"Hold Agea and {v.ClaimRegions} provinces with {Balance.ClaimStanding:0} standing and willing Golds, then press your claim to the Sovereign's seat and keep that land for {v.ClaimHold} turns. If nobody manages it by turn {v.Turns}, the strongest House wins.");
        P("Your turn", "Commands are what you can do each turn. Pick a province on the map to act there, or a Color on the left to win its loyalty or frighten it. Orders wait at the bottom, and every House's orders happen together when you end the turn.");
        P("Fear and loyalty", "A Color works for you if it is loyal or afraid. Fear is free and quick, but it fades, and one public defeat can break it everywhere at once. Loyalty is slow and lasts. A Color with neither slows down, then strikes.");
        P("The Rising", $"Rebels gather in secret, fastest in mining provinces where Reds have been treated badly. You cannot see them without informants. If they hold {v.RebelLimit} provinces, every House loses.");
        c.Add(Ui.Gap(2)); c.Add(Ui.Button(first ? "Begin" : "Back to Mars", () => { modal.Visible = false; if (v.Over) ShowEnd(); else if (first) NextDecision(); }, main: true)).GrabFocus();
    }

    void ShowMenu()
    {
        var c = Dialog(420); c.Add(Ui.Label("Paused", 28, Ui.Text, Ui.Title)); var note = Ui.Label("The match also saves itself after every turn.", 15, Ui.Dim, wrap: true);
        c.Add(Ui.Button("Back to Mars", () => { modal.Visible = false; if (v.Over) ShowEnd(); }, main: true)).GrabFocus();
        c.Add(Ui.Button("Save match", () => note.Text = Match.SaveAs("save") ?? (orders.Count > 0 ? "Saved. Orders you have planned this turn are not part of the save." : "Saved.")));
        c.Add(Ui.Button("How to play", () => ShowHelp(false)));
        c.Add(Ui.Button("Leave to main menu", () => Main.ShowMenu()));
        c.Add(note);
    }

    void ShowEnd()
    {
        var c = Dialog(660); bool won = v.Winner == seat;
        var id = v.Winner < 0 ? (HouseId?)null : won ? v.Me.Id : v.Rival(v.Winner)!.Id;
        if (id is { } h) c.Add(new Sigil(h, 96) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter });
        c.Add(Ui.Label(v.Outcome == Outcome.Rising ? "The chains are broken" : won ? "Mars is yours" : $"House {Lore.Of(id!.Value).Name} takes Mars", 32, Ui.Text, Ui.Title, true)).HorizontalAlignment = HorizontalAlignment.Center;
        c.Add(Ui.Label(v.Me.News.LastOrDefault()?.Text ?? "", 18, Ui.Text, wrap: true)).HorizontalAlignment = HorizontalAlignment.Center;
        var all = v.Rivals.Select(r => (r.Seat, r.Id, r.Regions)).Append((v.Seat, v.Me.Id, v.Mine.Count())).OrderByDescending(x => v.Scores[x.Item1]);
        foreach (var (s, hid, n) in all)
        {
            var row = c.Add(Ui.Row(12)); row.Add(new Sigil(hid, 28)); row.Add(Ui.Label("House " + Lore.Of(hid).Name + (s == seat ? " (you)" : ""), 18, Ui.Of(hid), Ui.Semi)).Grow();
            row.Add(Ui.Label($"{n} provinces", 16, Ui.Dim)); row.Add(Ui.Label($"{v.Scores[s]:0} points", 18, Ui.Text, Ui.Semi));
        }
        c.Add(Ui.Gap(4)); var bs = c.Add(Ui.Row(10)); bs.Alignment = BoxContainer.AlignmentMode.Center;
        bs.Add(Ui.Button("Look at the map", () => modal.Visible = false)); bs.Add(Ui.Button("Main menu", () => Main.ShowMenu(), main: true));
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k || modal.Visible) return;
        if (k.Keycode == Key.Escape) { ShowMenu(); GetViewport().SetInputAsHandled(); }
    }

    // ------------------------------------------------------------ orders

    string? Why(Order o) => Checker.Problem(v, orders, o);
    void Give(Order o) { if (Why(o) != null) return; orders.Add(o); Refresh(); }
    void Cancel(Order o)
    {
        // Taking one order back can make a later one impossible, so check the rest again.
        orders.Remove(o); var rest = orders.ToList(); orders.Clear();
        foreach (var x in rest) if (Why(x) == null) orders.Add(x);
        Refresh();
    }
    Button Act(string text, Order o, string tip = "", bool main = false, bool showPrice = true)
    {
        var p = Balance.PriceOf(v.Me, o); string cost = Ui.Cost(p) + (p.Command == 0 ? ", takes no command" : "");
        return Ui.Button(showPrice && cost != "free" && p.Command > 0 ? $"{text}  ({Ui.Cost(p)})" : text, () => Give(o), Why(o), (tip == "" ? "" : tip + "\n") + "Cost: " + cost, main);
    }
    static string Place(int r) => Lore.Regions[r].Name;
    string HouseName(int s) => "House " + Lore.Of(s == seat ? v.Me.Id : v.Rival(s)!.Id).Name;
    string PersonName(int id) => v.Me.Circle.Concat(v.Rivals.SelectMany(r => r.Circle)).FirstOrDefault(p => p.Id == id)?.Name ?? "someone";
    string Describe(Order o) => o.Kind switch
    {
        OrderKind.Favor => $"Favor {o.Color}", OrderKind.Intimidate => $"Intimidate {o.Color}", OrderKind.SetQuota => $"{o.Quota} quota",
        OrderKind.Recruit => $"Recruit {o.Amount} in {Place(o.Region)}", OrderKind.March => (v.IsMine(o.Region) ? "March " : "Attack: ") + $"{o.Amount} from {Place(o.From)} to {Place(o.Region)}",
        OrderKind.IronRain => $"Iron Rain on {Place(o.Region)} with {o.Amount}", OrderKind.Build => $"Build {o.Works.ToString().ToLower()} in {Place(o.Region)}",
        OrderKind.Informants => $"Informants to {Place(o.Region)}", OrderKind.Crackdown => $"Crackdown in {Place(o.Region)}", OrderKind.Relief => $"Relief for {Place(o.Region)}",
        OrderKind.Court => $"Court {Place(o.Region)}", OrderKind.Parley => $"Parley in {Place(o.Region)}", OrderKind.Appoint => $"{PersonName(o.Person)} as {o.Office}",
        OrderKind.Reward => $"Reward {PersonName(o.Person)}", OrderKind.Suborn => $"Bribe {PersonName(o.Person)}", OrderKind.Duel => $"Challenge {HouseName(o.House)}",
        OrderKind.DeclareWar => $"War on {HouseName(o.House)}", OrderKind.OfferTruce => $"Offer truce to {HouseName(o.House)}", OrderKind.Sell => $"Sell {o.Amount} helium-3",
        OrderKind.Reform => Lore.Reform(o.Key).Name, OrderKind.PressClaim => "Claim the Sovereign's seat",
        OrderKind.Answer => v.Me.Decisions.Find(d => d.Id == o.Decision) is { } d ? Events.Of(d.Key).Options[o.Choice].Label : "Answer", _ => o.Kind.ToString(),
    };

    // ------------------------------------------------------------ drawing the panels

    void Refresh(bool resetScroll = false)
    {
        int scroll = resetScroll ? 0 : sideScroll.ScrollVertical;
        map.View = v; map.Orders = orders; map.Selected = selected; map.Update();
        Top(); Colors(); Goal(); Report(); Plan();
        tabs.Clear();
        foreach (var t in Enum.GetValues<Tab>())
        {
            var b = tabs.Add(Ui.Button(t.ToString(), () => { tab = t; Refresh(true); })).Grow(); b.AddThemeFontSizeOverride("font_size", 15);
            foreach (var s in new[] { "normal", "hover" }) { var x = Ui.Box(t == tab ? Ui.Raised : Ui.Panel, 5); if (t == tab) { x.BorderColor = Ui.Gold; x.BorderWidthBottom = 2; } b.AddThemeStyleboxOverride(s, x); }
        }
        side.Clear();
        switch (tab) { case Tab.Province: Province(); break; case Tab.Circle: Circle(); break; case Tab.Rivals: Rivals(); break; case Tab.Reforms: Reforms(); break; default: News(); break; }
        Callable.From(() => sideScroll.ScrollVertical = scroll).CallDeferred();
    }

    void Top()
    {
        top.Clear(); var me = v.Me; var left = Checker.Left(v, orders); var inc = Balance.IncomeOf(v);
        top.Add(new Sigil(me.Id, 34)); top.Add(Ui.Label("House " + Lore.Of(me.Id).Name, 22, Ui.Of(me.Id), Ui.Title));
        top.Add(Ui.Label($"Turn {v.Turn} of {v.Turns}", 17, Ui.Dim)); top.Add(new Control()).Grow();
        void Res(string name, double have, double change, string tip)
        {
            var r = top.Add(Ui.Row(6)); r.MouseFilter = MouseFilterEnum.Stop; r.TooltipText = tip;
            r.Add(Ui.Label(name, 15, Ui.Dim)); r.Add(Ui.Label($"{Math.Floor(have + 1e-6):0}", 21, Ui.Text, Ui.Semi)); r.Add(Ui.Label($"{(change >= 0 ? "+" : "")}{change:0.#}", 15, change >= 0 ? Ui.Good : Ui.Bad));
        }
        Res("Credits", left.Credits, inc.Credits - inc.Upkeep, $"Earned by provinces and Silvers: +{inc.Credits:0.#} each turn.\nLegion pay: -{inc.Upkeep:0.#} each turn. The first 3 legions per province are free.");
        Res("Helium-3", left.Helium, inc.Helium, "Dug by Reds. Needed for legions, building and the Iron Rain.");
        Res("Influence", left.Influence, inc.Influence, "Favors owed to you. Kept flowing by Coppers and by your standing.\nBuys spies, courtship, reforms and claims.");
        var st = top.Add(Ui.Row(6)); st.MouseFilter = MouseFilterEnum.Stop; st.TooltipText = "How the Society sees you, from 0 to 100. Victories and duels raise it. Defeats, scandals and unjust wars lower it.";
        st.Add(Ui.Label("Standing", 15, Ui.Dim)); st.Add(Ui.Label($"{me.Standing:0}", 21, Ui.Text, Ui.Semi));
        if (me.Helium >= 5)
        {
            int n = (int)Math.Min(Checker.MaxSale, Math.Floor(Math.Max(1, left.Helium) / 5) * 5); if (n < 1) n = 1;
            top.Add(Act($"Sell {n} helium-3", new Order(OrderKind.Sell) { Amount = n }, $"Luna pays {n * Balance.HeliumPrice:0} credits, which arrive when the turn ends.", showPrice: false));
        }
        top.Add(Ui.Button("Menu", ShowMenu));
    }

    void Colors()
    {
        colors.Clear(); colors.Add(Ui.Label("Your Colors", 20, Ui.Text, Ui.Head));
        foreach (var c in Enum.GetValues<Caste>())
        {
            var m = v.Me.Mood(c); var card = colors.Add(Ui.Card(Ui.Raised, 6)).Add(Ui.Col(0));
            var head = card.Add(Ui.Row(8)); head.TooltipText = Lore.ColorJob(c); head.MouseFilter = MouseFilterEnum.Stop; head.Add(Ui.Swatch(Ui.Of(c))); head.Add(Ui.Label(c.ToString(), 17, Ui.Text, Ui.Semi)).Grow();
            var (word, col) = m.Obedience switch { Obedience.Willing => ("Working", Ui.Good), Obedience.Slowing => ("Slowing down", Ui.Gold), Obedience.Striking => ("On strike", Ui.Bad), _ => ("Defiant", Ui.RebelRed) };
            head.Add(Ui.Label(word, 15, col, Ui.Semi));
            string tip = $"{Lore.ColorJob(c)}\nHold over them: {m.Hold:0}. They work at 60, slow down below it, and strike below 45.";
            card.Add(Ui.Bar("Loyalty", m.Loyalty, new Color("7fa866"), tip)); card.Add(Ui.Bar("Fear", m.Fear, new Color("a8492f"), tip));
            card.Add(Ui.Gap(3)); var row = card.Add(Ui.Row(6));
            var favor = new Order(OrderKind.Favor) { Color = c }; var threat = new Order(OrderKind.Intimidate) { Color = c };
            var a = row.Add(Act("Favor", favor, $"Loyalty +{Balance.FavorGain(m):0}. {Balance.Resents(c)} loyalty -3.\nRepeating it soon is worth less.", showPrice: false)).Grow();
            var b = row.Add(Act("Intimidate", threat, "Fear +24, loyalty -6.\n" + (c == Caste.Red ? "Feeds the Rising in all your provinces." : "Feeds the Rising a little."), showPrice: false)).Grow();
            a.AddThemeFontSizeOverride("font_size", 14); b.AddThemeFontSizeOverride("font_size", 14);
            foreach (var x in new[] { a, b }) foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) { var box = (StyleBoxFlat)x.GetThemeStylebox(s).Duplicate(); box.ContentMarginTop = box.ContentMarginBottom = 2; x.AddThemeStyleboxOverride(s, box); }
        }
        var q = colors.Add(Ui.Card(Ui.Raised, 6)).Add(Ui.Col(3)); q.Add(Ui.Label("Mine quota", 16, Ui.Text, Ui.Semi));
        var qr = q.Add(Ui.Row(4)); var planned = orders.FirstOrDefault(o => o.Kind == OrderKind.SetQuota)?.Quota ?? v.Me.Quota;
        foreach (var (k, tip) in new[] { (Quota.Merciful, "70% helium-3. Reds slowly warm to you."), (Quota.Standard, "Normal helium-3. Reds slowly sour."), (Quota.Brutal, "140% helium-3. Reds grow to hate you, and the Rising grows.") })
        {
            var b = qr.Add(Ui.Button(k.ToString(), () => { orders.RemoveAll(o => o.Kind == OrderKind.SetQuota); if (k != v.Me.Quota) orders.Add(new Order(OrderKind.SetQuota) { Quota = k }); Refresh(); }, v.Over ? "The match is over." : null, tip + "\nTakes no command.")).Grow();
            b.AddThemeFontSizeOverride("font_size", 13);
            foreach (var s in new[] { "normal", "hover" }) { var x = Ui.Box(k == planned ? new Color("4a2a1c") : Ui.Panel, 5, k == planned ? Ui.Gold : Ui.Line); b.AddThemeStyleboxOverride(s, x); }
        }
    }

    void Goal()
    {
        goal.Clear();
        void Need(string t, bool ok) => goal.Add(Ui.Label((ok ? "✓ " : "○ ") + t, 16, ok ? Ui.Good : Ui.Dim, Ui.Medium));
        var claimant = v.Rivals.FirstOrDefault(r => r.Claiming);
        if (v.Over) goal.Add(Ui.Label("The match is over.", 17, Ui.Gold, Ui.Semi));
        else if (v.Me.Claiming) goal.Add(Ui.Label($"Your fleets sail for Luna. Hold Agea and {v.ClaimRegions} provinces for {Math.Max(0, v.ClaimHold - v.Me.ClaimTurns)} more turns.", 17, Ui.Gold, Ui.Semi));
        else if (claimant != null) goal.Add(Ui.Label($"House {Lore.Of(claimant.Id).Name} claims the Sovereign's seat in {Math.Max(0, v.ClaimHold - claimant.ClaimTurns)} turns. Take Agea to stop it.", 17, Ui.Bad, Ui.Semi));
        else
        {
            goal.Add(Ui.Label("Claim the seat", 16, Ui.Gold, Ui.Head));
            Need("Hold Agea", v.IsMine(Lore.Agea)); Need($"{v.Mine.Count()}/{v.ClaimRegions} provinces", v.Mine.Count() >= v.ClaimRegions);
            Need($"{v.Me.Standing:0}/{Balance.ClaimStanding:0} standing", v.Me.Standing >= Balance.ClaimStanding); Need("Willing Golds", v.Me.Mood(Caste.Gold).Obedience == Obedience.Willing);
        }
        goal.Add(new Control()).Grow();
        if (v.RisingPublic) goal.Add(Ui.Label($"The Rising holds {v.RebelRegions}/{v.RebelLimit}", 16, v.RebelRegions > 0 ? Ui.Bad : Ui.Dim, Ui.Semi));
        if (!v.Me.Claiming && Checker.ClaimProblem(v) == null) goal.Add(Act("Press your claim", new Order(OrderKind.PressClaim), "Every rival gains a just cause for war against you.", true));
    }

    Color Tone(NewsKind k) => k switch { NewsKind.Good => Ui.Good, NewsKind.Bad => Ui.Bad, NewsKind.War => new Color("f0a06a"), NewsKind.Rising => new Color("ff6a52"), NewsKind.Politics => Ui.Gold, _ => Ui.Text };
    void Report()
    {
        report.Clear(); if (v.Over) return;
        foreach (var n in v.Me.News.Where(n => n.Turn == v.Turn - 1).TakeLast(6))
        {
            var p = report.Add(new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin }); var s = Ui.Box(new Color(.06f, .045f, .04f, .88f), 6); s.ContentMarginLeft = s.ContentMarginRight = 10; s.BorderColor = Tone(n.Kind); s.BorderWidthLeft = 3; p.AddThemeStyleboxOverride("panel", s);
            var l = p.Add(Ui.Label(n.Text, 15, Ui.Text)); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(Math.Min(470, Ui.Body.GetStringSize(n.Text, fontSize: 15).X + 4), 0); l.MouseFilter = MouseFilterEnum.Ignore;
        }
    }

    void Plan()
    {
        plan.Clear(); var left = Checker.Left(v, orders);
        plan.Add(Ui.Label($"{left.Command} of {Balance.Commands(v)} commands left", 17, left.Command > 0 ? Ui.Gold : Ui.Dim, Ui.Semi));
        var flow = plan.Add(Ui.Flow(6)).Grow(); flow.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (orders.Count == 0) flow.Add(Ui.Label("No orders yet. Pick a province or a Color.", 16, Ui.Dim));
        foreach (var o in orders)
        {
            bool fixedAnswer = o.Kind == OrderKind.Answer;
            var b = flow.Add(Ui.Button(Describe(o) + (fixedAnswer ? "" : "  ×"), () => { if (fixedAnswer) { orders.Remove(o); NextDecision(); } else Cancel(o); }, null, fixedAnswer ? "Click to answer differently." : "Click to take this order back.")); b.AddThemeFontSizeOverride("font_size", 14);
        }
        if (v.Over) plan.Add(Ui.Button("Main menu", () => Main.ShowMenu(), main: true));
        else { var end = plan.Add(Ui.Button("End turn", EndTurn, main: true)); end.AddThemeFontSizeOverride("font_size", 19); end.CustomMinimumSize = new Vector2(140, 0); }
    }

    // ------------------------------------------------------------ side tabs

    Container Section(string title) { var c = side.Add(Ui.Card(Ui.Raised, 11)).Add(Ui.Col(7)); if (title != "") c.Add(Ui.Label(title, 17, Ui.Gold, Ui.Head)); return c; }
    /// <summary>A slider for an amount with a button whose text, price and odds follow it.</summary>
    void Amount(Container box, int max, int start, Func<int, Order> make, Func<int, Order, string> text, string tip = "", Func<Order, bool>? main = null)
    {
        var row = box.Add(Ui.Row(10)); var holder = Ui.Col(0); int n = Math.Clamp(start, 1, Math.Max(1, max));
        var num = Ui.Label(n.ToString(), 18, Ui.Text, Ui.Semi); num.CustomMinimumSize = new Vector2(28, 0); num.HorizontalAlignment = HorizontalAlignment.Right;
        void Show() { holder.Clear(); var o = make(n); var p = Balance.PriceOf(v.Me, o); holder.Add(Ui.Button(text(n, o), () => Give(o), Why(o), (tip == "" ? "" : tip + "\n") + "Cost: " + Ui.Cost(p), main?.Invoke(o) ?? false)).Grow(); }
        if (max > 1) { var s = row.Add(new HSlider { MinValue = 1, MaxValue = max, Step = 1, Value = n, SizeFlagsVertical = SizeFlags.ShrinkCenter }).Grow(); s.ValueChanged += x => { n = (int)x; num.Text = n.ToString(); Show(); }; row.Add(num); }
        box.Add(holder); Show();
    }

    void Province()
    {
        if (selected < 0) return;
        var r = v.Regions[selected]; var info = Lore.Regions[selected]; bool mine = v.IsMine(selected);
        side.Add(Ui.Label(info.Name, 28, Ui.Text, Ui.Title)); var rival = v.Rival(r.Owner);
        string owner = mine ? "Yours" : r.Owner == Region.Minor ? "Held by a minor House" : r.Owner == Region.Rebels ? "Held by the Rising" : "Held by House " + Lore.Of(rival!.Id).Name;
        side.Add(Ui.Label($"{info.Kind}. {owner}.", 16, r.Owner == Region.Minor ? Ui.Dim : map.OwnerColor(r.Owner), Ui.Semi, true)); side.Add(Ui.Label(info.Text, 16, Ui.Dim, wrap: true));

        var facts = side.Add(new GridContainer { Columns = 3 }).Grow(); facts.AddThemeConstantOverride("h_separation", 8); facts.AddThemeConstantOverride("v_separation", 4);
        void Fact(string k, string val) { var c = facts.Add(Ui.Col(0)).Grow(); c.Add(Ui.Label(k, 14, Ui.Dim)); c.Add(Ui.Label(val, 18, Ui.Text, Ui.Semi)); }
        Fact("Legions", r.Troops?.ToString() ?? "Unknown"); Fact("Forts", r.Forts.ToString()); Fact("Rising", r.Owner == Region.Rebels ? "In control" : r.Rising is double x ? $"{x:0}%" : "Hidden");
        Fact("Credits", (info.Credits + 2 * r.Markets).ToString()); Fact("Helium-3", (info.Helium + 1.5 * r.Mines).ToString("0.#")); Fact("Influence", info.Influence.ToString());

        if (mine)
        {
            var arms = Section("Raise legions"); var pre = new Order(OrderKind.Recruit) { Region = r.Id, Amount = 1 }; var one = Balance.PriceOf(v.Me, pre); var left = Checker.Left(v, orders);
            int can = (int)Math.Clamp(Math.Min(left.Credits / one.Credits, left.Helium / one.Helium), 1, 5);
            Amount(arms, 5, can, n => new Order(OrderKind.Recruit) { Region = r.Id, Amount = n }, (n, o) => $"Recruit {n}  ({Ui.Cost(Balance.PriceOf(v.Me, o))})");
            var ground = Section("Rule the province");
            ground.Add(Act("Send informants", new Order(OrderKind.Informants) { Region = r.Id }, "Shows the Rising and all garrisons here for several turns, and in neighboring provinces for a little less."));
            ground.Add(Act("Relief", new Order(OrderKind.Relief) { Region = r.Id }, "The Rising here -12. Red loyalty +4."));
            ground.Add(Act("Crackdown", new Order(OrderKind.Crackdown) { Region = r.Id }, $"Strong if the Rising is at 20% or more here: -{(v.Me.Has("quality") ? 38 : 26)}, Red fear +8, Red loyalty -3.\nIf it is weaker, you punish the innocent and make it grow."));
            var works = Section("Build");
            foreach (var (w, name, have, tip) in new[] { (Works.Mines, "Mines", r.Mines, "+1.5 helium-3 a turn."), (Works.Markets, "Markets", r.Markets, "+2 credits a turn."), (Works.Forts, "Forts", r.Forts, "Defenders fight 20% better.") })
                works.Add(Act($"{name} {have}/{Balance.MaxWorks}", new Order(OrderKind.Build) { Region = r.Id, Works = w }, tip));
            Marches(Section("Bring legions here"), r, false);
            return;
        }
        if (r.Owner == Region.Minor)
        {
            var c = Section("Win them over"); double need = Math.Max(0, 100 - r.Favor), gain = Balance.CourtGain(v.Me, r.Id);
            c.Add(Ui.Bar("Favor", r.Favor, Ui.Gold, "At 100 this House joins you and brings its garrison.")); c.Add(Ui.Label($"About {Math.Ceiling(need / gain)} more courtships at your present standing.", 15, Ui.Dim, wrap: true));
            c.Add(Act("Court this House", new Order(OrderKind.Court) { Region = r.Id }, $"Favor +{gain:0}. Rivals lose 12 favor here."));
        }
        if (r.Owner == Region.Rebels)
        {
            var c = Section("Talk"); double chance = Math.Clamp((v.Me.Mood(Caste.Red).Loyalty - 30) / 60, 0, 1);
            c.Add(Ui.Label($"Chance they accept: {Math.Round(chance * 100)}%. It rises with Red loyalty.", 15, Ui.Dim, wrap: true)); c.Add(Act("Offer terms", new Order(OrderKind.Parley) { Region = r.Id }, "If they accept, the province joins you peacefully. Gold loyalty -6."));
        }
        if (rival != null && rival.Relation != Relation.War && !orders.Any(o => o.Kind == OrderKind.DeclareWar && o.House == rival.Seat))
        {
            var c = Section(rival.Relation == Relation.Truce ? $"Truce until turn {rival.TruceEnds}" : "At peace"); c.Add(Ui.Label("You can only attack a House you are at war with.", 15, Ui.Dim, wrap: true)); WarButton(c, rival);
        }
        else Marches(Section("Attack"), r, true);
        var spy = Section("Spy"); spy.Add(Act("Send informants", new Order(OrderKind.Informants) { Region = r.Id }, "Shows the Rising and all garrisons here for several turns."));
    }

    void WarButton(Container c, RivalView r) => c.Add(Act("Declare war", new Order(OrderKind.DeclareWar) { House = r.Seat }, r.HasCause ? "You have a just cause. Nobody will blame you." : "You have no just cause: standing -8, Gold loyalty -4."));

    void Marches(Container box, RegionView target, bool attack)
    {
        bool any = false;
        string Odds(Order o) => !attack ? "" : Balance.Forecast(v, o, orders) is double p ? $", {Math.Round(p * 100)}% to win" : ", odds unknown";
        foreach (int f in Lore.Regions[target.Id].Links.Where(v.IsMine))
        {
            int free = Checker.Free(v, orders, f); any = true;
            box.Add(Ui.Label($"From {Place(f)}: {free} legions free", 15, Ui.Text)); if (free < 1) continue;
            Amount(box, free, attack ? Math.Max(1, free - 1) : Math.Max(1, free / 2), n => new Order(OrderKind.March) { From = f, Region = target.Id, Amount = n }, (n, o) => (attack ? $"Attack with {n}" : $"Move {n}") + Odds(o),
                attack ? "The winner still loses legions. A failed attack costs standing and breaks fear at home." + (target.Owner == Region.Minor ? "\nTaking a minor House by force: standing -5, Gold loyalty -3." : "") + "\nColumns sent to the same province fight together." : "", o => attack && Balance.Forecast(v, o, orders) > .5);
        }
        if (!any) box.Add(Ui.Label("You hold no province next to it.", 15, Ui.Dim, wrap: true));
        if (!attack || v.Mine.MaxBy(r => Checker.Free(v, orders, r.Id)) is not { } big || Checker.Free(v, orders, big.Id) is var n0 && n0 < 1) return;
        box.Add(Ui.Label($"Iron Rain from {Place(big.Id)}", 15, Ui.Gold, Ui.Semi)); box.Add(Ui.Label("Drop from orbit onto any province. Attackers fight 25% better.", 15, Ui.Dim, wrap: true));
        Amount(box, n0, Math.Max(1, n0 - 1), n => new Order(OrderKind.IronRain) { From = big.Id, Region = target.Id, Amount = n }, (n, o) => $"Launch {n}{Odds(o)}\n{Ui.Cost(Balance.PriceOf(v.Me, o))}", "Afterwards the fleet needs several turns to refit.", o => Balance.Forecast(v, o, orders) > .5);
    }

    void Circle()
    {
        side.Add(Ui.Label("Inner circle", 26, Ui.Text, Ui.Title)); side.Add(Ui.Label("You rule through three people. Below 25 loyalty, any of them may betray you.", 16, Ui.Dim, wrap: true));
        foreach (var p in v.Me.Circle.OrderBy(p => p.Office))
        {
            var c = Section(""); c.Add(Ui.Label(p.Name, 19, Ui.Text, Ui.Head, true));
            var o = c.Add(Ui.Label($"{p.Office}" + (p.Wants == p.Office ? ", and content with it" : $", but wants to be {p.Wants}"), 16, p.Wants == p.Office ? Ui.Good : Ui.Gold, Ui.Semi, true)); o.TooltipText = Lore.OfficeText(p.Office);
            c.Add(Ui.Label(Lore.OfficeText(p.Office), 15, Ui.Dim, wrap: true)); c.Add(Ui.Label($"{p.Trait}. {Lore.TraitText(p.Trait)}", 15, Ui.Text, wrap: true));
            c.Add(Ui.Label($"Command {p.Command}    Cunning {p.Cunning}    Blade {p.Blade}", 16, Ui.Text, Ui.Semi)); c.Add(Ui.Bar("Loyalty", p.Loyalty, p.Loyalty < 35 ? Ui.Bad : new Color("7fa866"), "Holding the office they want keeps them loyal."));
            var row = c.Add(Ui.Flow(6)); row.Add(Act("Reward", new Order(OrderKind.Reward) { Person = p.Id }, "Loyalty +16. The others notice."));
            foreach (var off in Enum.GetValues<Office>().Where(x => x != p.Office)) row.Add(Act($"Make {off}", new Order(OrderKind.Appoint) { Person = p.Id, Office = off }, $"Swaps places with {v.Me.Holder(off)?.Name}. Whoever loses an office they wanted will resent it.", showPrice: false));
        }
    }

    void Rivals()
    {
        side.Add(Ui.Label("Rival Houses", 26, Ui.Text, Ui.Title));
        foreach (var r in v.Rivals)
        {
            var c = Section(""); var h = c.Add(Ui.Row(10)); h.Add(new Sigil(r.Id, 40)); var t = h.Add(Ui.Col(0)).Grow(); t.Add(Ui.Label("House " + Lore.Of(r.Id).Name, 20, Ui.Of(r.Id), Ui.Title));
            if (!r.Alive) { t.Add(Ui.Label("Fallen", 16, Ui.Dim)); continue; }
            t.Add(Ui.Label($"{r.Regions} provinces, {r.Standing:0} standing", 16, Ui.Text));
            c.Add(Ui.Label(r.Relation switch { Relation.War => "You are at war.", Relation.Truce => $"Truce until turn {r.TruceEnds}.", _ => "An uneasy peace." } + (r.HasCause && r.Relation == Relation.Peace ? " You have a just cause for war." : ""), 16, r.Relation == Relation.War ? Ui.Bad : Ui.Good, Ui.Semi, true));
            c.Add(Ui.Label(Lore.Of(r.Id).Strength + " " + Lore.Of(r.Id).Problem.Replace("your provinces", "their provinces").Replace("Few trust you", "Few trust them"), 15, Ui.Dim, wrap: true));
            var row = c.Add(Ui.Flow(6));
            if (r.Relation == Relation.War) row.Add(Act("Offer truce", new Order(OrderKind.OfferTruce) { House = r.Seat }, "They answer next turn. Takes no command.", showPrice: false)); else WarButton(row, r);
            var mine = v.Me.Holder(Office.Heir); var his = r.Circle.FirstOrDefault(p => p.Office == Office.Heir);
            row.Add(Act("Challenge to a duel", new Order(OrderKind.Duel) { House = r.Seat }, $"{mine?.Name}, Blade {mine?.Blade}, against {his?.Name}, Blade {his?.Blade}.\nThey answer next turn. The winner gains standing and influence. The loser may die."));
            c.Add(Ui.Label("Their inner circle", 15, Ui.Gold, Ui.Semi));
            foreach (var p in r.Circle.OrderBy(p => p.Office))
            {
                c.Add(Ui.Label($"{p.Name}, {p.Office}. {p.Trait}." + (p.Wants != p.Office ? $" Wants to be {p.Wants}." : ""), 15, Ui.Text, wrap: true));
                c.Add(Act("Bribe", new Order(OrderKind.Suborn) { House = r.Seat, Person = p.Id }, "Lowers their loyalty to their House. Several bribes can make them betray it.\nIf you are caught, you lose standing and give a just cause for war.")).SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            }
        }
    }

    void Reforms()
    {
        side.Add(Ui.Label("Reforms", 26, Ui.Text, Ui.Title)); side.Add(Ui.Label("Each one is permanent. Each one pleases some Colors and angers others.", 16, Ui.Dim, wrap: true));
        foreach (var r in Lore.Reforms)
        {
            bool have = v.Me.Has(r.Key); var c = Section(""); c.Add(Ui.Label(r.Name, 18, have ? Ui.Good : Ui.Text, Ui.Head, true)); c.Add(Ui.Label(r.Text, 15, Ui.Text, wrap: true));
            var row = c.Add(Ui.Flow(14)); foreach (var (col, n) in r.Effects) { var x = row.Add(Ui.Row(5)); x.Add(Ui.Swatch(Ui.Of(col), 13)); x.Add(Ui.Label($"{col} {n:+0;-0}", 15, n > 0 ? Ui.Good : Ui.Bad, Ui.Semi)); }
            if (have) c.Add(Ui.Label("This is law.", 15, Ui.Good)); else c.Add(Act("Proclaim", new Order(OrderKind.Reform) { Key = r.Key }));
        }
    }

    void News()
    {
        side.Add(Ui.Label("News", 26, Ui.Text, Ui.Title));
        foreach (var g in v.Me.News.GroupBy(n => n.Turn).OrderByDescending(g => g.Key))
        {
            side.Add(Ui.Label($"Turn {g.Key}", 16, Ui.Gold, Ui.Head));
            foreach (var n in g) side.Add(Ui.Label(n.Text, 16, Tone(n.Kind), wrap: true));
        }
    }
}
