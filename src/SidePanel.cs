using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// The panel on the right. With nothing selected it lists the player's provinces, those that need care first. With a province selected
/// it shows the facts and every order that makes sense there. This file holds the frame and the facts. SideList.cs holds the list, SideOrders.cs the orders,
/// SideHead.cs the picture at the top and SideParts.cs the rows and instruments.
/// </summary>
public partial class SidePanel : GamePanel
{
    enum Kind { Mine, Minor, Rebels, Peace, Foe }
    enum Tab { Army, Build, People, Attack, Talk }
    /// <summary>The space on either side of everything but the picture, how wide the rest is, and how wide the first of the four columns.</summary>
    public const int Side = 18, Wide = GameScreen.RightWidth - 2 - Side * 2, First = 97, Other = (Wide - First) / 3;

    PlayerView? seen; int region = -2, before = -1; List<Order> planned = [];                       // what the panel shows now
    readonly Dictionary<Kind, Tab> tabs = []; bool folded;                                           // kept from one province to the next, the tabs for one turn
    (int From, int To)? march; bool rain; int rainFrom = -1;                                        // the attack or move being planned
    readonly VBoxContainer head = Kit.Col(0), top = Kit.Col(10), body = Kit.Col(Foot), last = Kit.Col(10); readonly MarginContainer lid = Kit.Pad(Side, High, Side, 0), hold = Kit.Pad(Side, Low, 4, 0), sill = Kit.Pad(Side, 0, Side, Foot), under = Kit.Pad(0, 0, Side - 10, Foot);
    readonly ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Reserve }; PanelContainer frame = null!;

    PlayerView V => Game.V;
    RegionView Here => V.Regions[region];
    int Free(int r) => Checker.Free(V, Game.Orders, r);
    static World WorldOf(int r) => Lore.Regions[r].World;
    static string Place(int r) => GameScreen.Place(r);

    public override void _Ready()
    {
        // The glass is only as tall as what it shows, and the map can be clicked below it.
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); MouseFilter = MouseFilterEnum.Ignore;
        frame = this.Add(new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin }); frame.AddThemeStyleboxOverride("panel", Kit.Glass(1));
        // The scroll bar has its place in the margin, whether it is needed or not, so that no number ever moves.
        var col = frame.Add(Kit.Col(0)); col.Add(head); col.Add(lid).Add(top); col.Add(hold).Add(scroll).Add(under).Grow().Add(body); hold.Add(new Sink(scroll)); col.Add(sill).Add(last);
        // Words that wrap are very tall until they know their width, and now and then a part keeps that height. Nobody sees it, but it lay over End turn and took the clicks.
        foreach (var c in new Control[] { lid, top, sill, last }) c.MouseFilter = MouseFilterEnum.Ignore;
        // A full list holds the panel open when the window shrinks, so its own size does not tell. The screen does.
        head.MinimumSizeChanged += Fit; last.MinimumSizeChanged += Fit; top.MinimumSizeChanged += Fit; body.MinimumSizeChanged += Fit; Resized += Fit; Game.Resized += () => { full.Clear(); Callable.From(Fit).CallDeferred(); };
    }
    bool tight; readonly HashSet<(int Region, bool March)> full = [];   // the order at the foot leaves too little of the list above it, and where that was so
    const int High = 8, Low = 10, Foot = 14;
    /// <summary>The panel grows with its content until the space between the bars is used up. Only then the middle part scrolls, while the order at the foot stays in sight.</summary>
    void Fit()
    {
        float need = body.GetCombinedMinimumSize().Y + Foot, room = GetParentAreaSize().Y + OffsetBottom - OffsetTop - 2 - High - Low - head.GetCombinedMinimumSize().Y - top.GetCombinedMinimumSize().Y, low = sill.Visible ? last.GetCombinedMinimumSize().Y + Foot : 0;
        scroll.CustomMinimumSize = new(0, MathF.Ceiling(Math.Max(0, Math.Min(need, room - low)))); tight = low > 0 && need + low > room && room - low < 96;
        // A few pixels too many come out of the air below the list, before anybody has to scroll for them.
#if DEBUG
        if (frame.GetCombinedMinimumSize().X > GameScreen.RightWidth + 1 || body.GetCombinedMinimumSize().X > Wide + 1) GD.Print($"the panel is too wide: {frame.GetCombinedMinimumSize().X:0} and {body.GetCombinedMinimumSize().X:0}, province {region}");
#endif
        float over = need + low - room; under.AddThemeConstantOverride("margin_bottom", (int)(over is > 0 and <= Foot - 4 ? Foot - MathF.Ceiling(over) : Foot));
    }

    public override void Refresh()
    {
        // Without news nothing is rebuilt, because that would end a drag on the slider.
        bool moved = seen != V || region != Game.Selected; if (!moved && planned.SequenceEqual(Game.Orders)) return;
        if (seen != V) tabs.Clear();
        if (moved) { before = seen == V ? region : -1; region = Game.Selected; brief = -1; }
        (seen, planned) = (V, [.. Game.Orders]); if (moved) Suggest();
        Rebuild(moved);
    }
#if DEBUG
    /// <summary>Makes the next Refresh rebuild the panel even without news, to see how long that takes.</summary>
    public void Forget4Test() => seen = null;
#endif
    /// <summary>Where the glass lies. The panel itself always reaches down to the bottom row.</summary>
    public Rect2 Lies => frame.GetGlobalRect();
    /// <summary>True while a march is being put together, which takes the place of the recruiting.</summary>
    public bool Marching => march != null;
    void Rebuild(bool moved = false)
    {
        int y = moved ? 0 : scroll.ScrollVertical; shown = lit = null; pinned = false; head.Clear(); top.Clear(); body.Clear(); last.Clear(); Visible = region >= 0 || V.Mine.Any(); if (!Visible) return;
        if (region < 0) Overview(); else Province();
        hold.Visible = body.GetChildCount() > 0; sill.Visible = last.GetChildCount() > 0; lid.AddThemeConstantOverride("margin_bottom", hold.Visible ? 0 : Foot); Fit(); Callable.From(() => { if (!IsInstanceValid(scroll) || !IsInstanceValid(sill)) return; scroll.ScrollVertical = y; if (sill.Visible || shown != null) Settle(shown, moved); }).CallDeferred();
        if (moved) { head.Appear(); top.Appear(); body.Appear(); last.Appear(); }
    }

    /// <summary>What was just unfolded, or is suggested for a province that was just picked. It has to be seen, even where the list above it is long.</summary>
    Control? shown;
    /// <summary>The road that was picked. The list has to show it, even where its order stays at the foot.</summary>
    Control? lit;
    /// <summary>The words about the place, and the province where they had to make room for the order.</summary>
    Control? words; int brief = -1;
    async void Settle(Control? c, bool moved)
    {
        // Words that run over several lines know their height only after a frame, and the list its length only after another one.
        async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        await Frames(1); if (tight && sill.Visible) { full.Add((region, march != null)); sill.Visible = false; foreach (var x in last.GetChildren()) x.Reparent(body, false); Fit(); await Frames(1); } await Frames(1);
        // A line that would be cut through goes out of sight as a whole, and the few pixels for it are added below the list. What has nothing in it, like the band under a heading, is no line.
        async Task<float> Whole(float to, float most)
        {
            to = body.GetChildren().OfType<Control>().SelectMany(x => x is VBoxContainer ? x.GetChildren().OfType<Control>().Prepend(x) : [x]).Where(x => x is Label || x.GetChildCount() > 0).Select(x => x.GlobalPosition.Y - body.GlobalPosition.Y).Where(y => y >= to && y <= Math.Min(most, to + 36)).DefaultIfEmpty(to).Min();
            int foot = under.GetThemeConstant("margin_bottom"); float end = body.Size.Y + foot - scroll.Size.Y; if (to > end) { under.AddThemeConstantOverride("margin_bottom", foot + (int)MathF.Ceiling(to - end)); await Frames(2); }
            return to;
        }
        if (sill.Visible)
        {
            if (lit is not { } road || !IsInstanceValid(road) || !road.IsInsideTree()) return; float over = road.GlobalPosition.Y - body.GlobalPosition.Y, hides = over + road.Size.Y - scroll.Size.Y; if (hides <= scroll.ScrollVertical) return;
            hides = await Whole(hides, over); if (IsInstanceValid(road)) CreateTween().TweenProperty(scroll, "scroll_vertical", (int)hides, .16f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out); return;
        }
        // Of something taller than the list, the lower end counts, because the button is there.
        bool Gone() => c == null || !IsInstanceValid(c) || !c.IsInsideTree() || c != shown || c.GetParent() != body; if (Gone()) return;
        // Nobody should have to look for the button of an attack. The words about the place go first, and only what still does not fit is scrolled.
        if (moved && Low() > scroll.Size.Y && IsInstanceValid(words) && words is { Visible: true }) { brief = region; words.Visible = false; Fit(); await Frames(2); if (Gone()) return; }
        float Top() => c!.GlobalPosition.Y - body.GlobalPosition.Y; float Low() => Top() + c!.Size.Y + Foot; float top = Top(), low = Low(), at = scroll.ScrollVertical;
        // Where only the empty foot is out of sight, nothing moves, because that would cut the first line.
        float to = low - scroll.Size.Y; if (to <= Foot + 1) to = 0; if (low - top <= scroll.Size.Y) to = Math.Min(top, Math.Max(at, to));
        if (to > at) { to = await Whole(to, top); if (Gone()) return; }
        if (moved) scroll.ScrollVertical = (int)Math.Max(at, to); else if (to > at + 1) CreateTween().TweenProperty(scroll, "scroll_vertical", (int)to, .16f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    /// <summary>Whether what comes next stays at the foot of the panel, below the list that scrolls.</summary>
    bool pinned;
    VBoxContainer Spot => pinned ? last : body;

    // ------------------------------------------------------------ a province

    Kind KindOf(int r) => V.Regions[r].Owner switch
    {
        Region.Minor => Kind.Minor, Region.Rebels => Kind.Rebels, var o when o == V.Seat => Kind.Mine,
        var o => V.Rival(o)!.Relation == Relation.War || Game.Orders.Any(q => q.Kind == OrderKind.DeclareWar && q.House == o) ? Kind.Foe : Kind.Peace,
    };
    /// <param name="region">The province it stands for. A large badge of a minor House then carries the sign of the family.</param>
    Control OwnerBadge(int owner, int size, int region = -1) => owner switch
    {
        Region.Minor => new Pennon(region >= 0 ? Ui.Holder(region) : "minor", Ui.Neutral, size), Region.Rebels => size < 38 ? new Pennon("rising", Ui.RebelRed, size) : Kit.Picture(Ui.Crest("rising"), size, Colors.White), _ => Kit.Badge(Game.HouseOf(owner), size),
    };

    void Province()
    {
        var kind = KindOf(region); Header(kind); Words(); Notes(); Laurels(); Facts(kind); Harbor(); if (V.Over) return;
        (Tab Value, string Name, string Tip)[] all = kind == Kind.Mine
            ? [(Tab.Army, "Army", "Raise legions, move them or attack"), (Tab.Build, "Build", "Mines, markets and forts"), (Tab.People, "People", "Informants, relief and crackdowns")]
            : [(Tab.Attack, "Attack", "March on it, or call down the Iron Rain"), kind switch { Kind.Minor => (Tab.Talk, "Win over", $"Court {Lore.Holder(region)} until it joins you"), Kind.Rebels => (Tab.Talk, "Parley", "Offer the rebels terms"), _ => (Tab.Talk, "Diplomacy", "War, truces and duels") }];
        var tab = tabs.GetValueOrDefault(kind, kind == Kind.Peace ? Tab.Talk : all[0].Value); top.Add(Kit.Choice(all, tab, t => { tabs[kind] = t; if (kind == Kind.Mine) march = null; scroll.ScrollVertical = 0; Rebuild(); })).Min(0, 34);
        switch (tab) { case Tab.Army: Army(); break; case Tab.Build: Build(); break; case Tab.People: People(); break; case Tab.Attack: Attack(kind); break; default: Talk(kind); break; }
    }

    /// <summary>The photograph of the place, the badge of its owner hung over the lower corner, the name, and in one line whose it is and what it is.</summary>
    void Header(Kind kind)
    {
        var info = Lore.Regions[region]; var world = Lore.Of(info.World); int owner = Here.Owner, photo = Photo, low = Prospect.Air + photo; const int left = 111, air = Prospect.Air; var view = head.Add(new Prospect(region, photo));
        // How you stand with them, on which world this is, and a crown where the highest seat of this match is claimed.
        var strip = view.Add(Kit.Row(0)); strip.Position = new(air, air); if (State(kind) is var (word, tone)) strip.Add(Plate(word, tone, tone == Blood ? Colors.White : Ui.Onyx));
        var land = V.On(info.World).ToList(); var home = V.Rivals.Select(r => r.Id).Append(V.Me.Id).Where(h => Lore.HomeOf(h, V.Map)?.Contains(region) == true).Select(h => $"House {Lore.Of(h).Name} comes from here."); string about = $"^{world.Name}, {char.ToLower(world.Title[0])}{world.Title[1..]}\n{world.Text}\nYou hold {land.Count(r => V.IsMine(r.Id))} of its {land.Count} provinces. {Hud.Whole(info.World, V.Pace)}{string.Concat(home.Select(h => "\n" + h))}";
        strip.Add(Rich(Plate(world.Name, new(Ui.Onyx, .8f), Ui.Text), about));
        if (region == V.Throne) { var seat = new PanelContainer { MouseFilter = MouseFilterEnum.Pass }; seat.AddThemeStyleboxOverride("panel", Kit.Shared("seat", () => { var b = Ui.Box(new(Ui.Onyx, .8f)); b.ContentMarginRight = 9; return b; })); seat.Add(Kit.Icon("citadel", 18, Ui.Warn)); strip.Add(Rich(seat, $"{GameScreen.Upper(V.Prize)}\nIt is claimed from here. Hold this province and {V.ClaimRegions} in all, with {Balance.ClaimStanding:0} standing and willing Golds. Then keep them for {V.ClaimHold} turns.")); }
        var doors = view.Add(Kit.Row(0)); if (region != Game.City) doors.Add(Door("city", () => Game.EnterCity(region), $"Visit\nFly down and see {Lore.InText(region)} from close by.\nKey: V")); doors.Add(Door("close", () => Game.Select(-1), "Close\nEsc")); doors.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, air); doors.GrowHorizontal = GrowDirection.Begin;
        if (!info.Satellite) { var spot = view.Add(Plate($"{Math.Abs(info.Lat):0}° {(info.Lat < 0 ? "S" : "N")}   {Math.Abs(info.Lon):0}° {(info.Lon < 0 ? "W" : "E")}", new(Ui.Onyx, .8f), new(1, 1, 1, .75f), true)).Quiet(); spot.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, air); spot.OffsetTop = spot.OffsetBottom = low; (spot.GrowHorizontal, spot.GrowVertical) = (GrowDirection.Begin, GrowDirection.Begin); }

        // The badge hangs over the frame. What can be seen of it has always the same height, whatever air its own picture leaves around it.
        const int hang = 80, over = 30; var crest = OwnerBadge(owner, 90, region); var (crown, tip) = crest is TextureRect t ? Prospect.Span(t.Texture) : Pennon.Span; float badge = Math.Min(98, hang / (tip - crown)); var pin = view.Add(new Control { Size = new(badge, badge), Position = new(62 - badge / 2, low - over - badge * crown) }.Quiet()); pin.Add(crest).Fill();
        // Long names get a smaller size, so that they end where the words below them end.
        float room = GameScreen.RightWidth - 2 - left - 18; int size = 28; while (size > 18 && Ui.Title.GetStringSize(info.Name, fontSize: size).X > room) size--;
        var name = view.Add(Kit.Label(info.Name, size, Ui.Text, Ui.Title)); name.Position = new(left - 1, low + 4); name.Size = new(room, 32);
        string whose = owner == V.Seat ? "Yours." : (owner == Region.Minor ? GameScreen.Upper(Lore.Holder(region)) : Game.OwnerName(region)) + "."; bool tight = Ui.Semi.GetStringSize(whose + info.Kind, fontSize: 15).X > room - 8;
        var line = Kit.Row(5); line.Add(Kit.Label(whose, 15, owner >= 0 ? Ui.Ink(Game.HouseOf(owner)) : owner == Region.Rebels ? Hud.Rebel : Ui.Text, tight ? Ui.CondSemi : Ui.Semi)); line.Add(Kit.Label(info.Kind, 15, Ui.Dim, tight ? Ui.Cond : Ui.Body)).Grow().TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var under = view.Add(Rich(line, about)); under.Position = new(left, low + 33); under.Size = new(room, 20);

        RichButton Door(string icon, Action press, string tip)
        {
            var b = Kit.IconButton(icon, press, tip, 32); foreach (var s in Kit.States) b.AddThemeStyleboxOverride(s, Kit.Shared($"door {s}", () => Ui.Box(s is "hover" or "pressed" ? Ui.Silver : new(Ui.Onyx, .8f), 2)));
            b.AddThemeColorOverride("icon_normal_color", Ui.Text); b.AddThemeColorOverride("icon_hover_color", Ui.Onyx); b.AddThemeColorOverride("icon_pressed_color", Ui.Onyx); return b;
        }
    }
    /// <summary>
    /// How tall the photograph is. Where a place has many roads or needs many words it gives way to them, so that the orders below can be seen without scrolling.
    /// It depends on the place alone, so that nothing moves from one tab to the next.
    /// </summary>
    int Photo
    {
        get
        {
            bool mine = V.IsMine(region); int more = (V.Me.TriumphAt == region && !V.Over ? 134 : Lines(Lore.Regions[region].Text) * 20) + (region == Lore.Phobos && mine ? 70 : 0) + (region == Lore.SouthernIce ? 44 : region != Lore.Phobos && Balance.Perk(V, region) != null ? 28 : 0);
            // Where two or more columns can march, each has its line in the list, and one more line tells what they can do together. The button below must not sink out of sight.
            int near = mine ? 0 : V.Links(region).Count(V.IsMine); if (near > 1) more += near * 32;
            return Math.Clamp((mine ? 282 - V.Links(region).Count() * 32 : Here.Owner == Region.Minor ? 126 : 146) - more, Prospect.Low, Prospect.Tall);
        }
    }
    static readonly Color Blood = new("cf3a2d");
    static PanelContainer Plate(string text, Color back, Color ink, bool small = false)
    {
        var p = new PanelContainer { MouseFilter = MouseFilterEnum.Pass }; p.AddThemeStyleboxOverride("panel", Kit.Shared($"plate {back.ToRgba32()}", () => { var b = Ui.Box(back); b.ContentMarginLeft = b.ContentMarginRight = 9; b.ContentMarginTop = b.ContentMarginBottom = 2; return b; })); p.Add(Kit.Label(text, small ? 13 : 14, ink, small ? Ui.Cond : Ui.Semi)); return p;
    }
    /// <summary>How things stand between the player and whoever holds this province, in two words on a plate.</summary>
    (string Word, Color Tone)? State(Kind kind) => kind switch
    {
        Kind.Mine => Here.StrikeEnds >= V.Turn ? ("On strike", Blood) : null, Kind.Rebels => ("In revolt", Blood), Kind.Minor => region is Lore.Citadel or Lore.SouthernIce ? null : ("Minor House", Ui.Silver),
        _ => V.Rival(Here.Owner)! is var r && r.Relation == Relation.War ? ("At war", Blood) : kind == Kind.Foe ? ("War is planned", Ui.Warn) : r.Relation == Relation.Truce ? ($"Truce until turn {r.TruceEnds}", Ui.Silver) : ("At peace", Ui.Silver),
    };

    /// <summary>What kind of place this is. Orders take the place of the text as soon as there are some, and both get the same room, so that the buttons below stay where they are.</summary>
    void Words()
    {
        // A city that waits for a Triumph needs the room for something else.
        bool waits = V.Me.TriumphAt == region && !V.Over; var plans = Plans(); if (plans == null && (waits || brief == region)) return; string text = Lore.Regions[region].Text; var place = top.Add(Kit.Pad(0, 0, 0, 0)).Min(0, waits || brief == region ? 0 : Lines(text) * 20 - 2); words = plans == null ? place : null;
        if (plans != null) { place.Add(plans); return; }
        var l = place.Add(Kit.Label(text, 14, new("c9cacd"), Ui.Serif, true)); l.AddThemeConstantOverride("line_spacing", 20 - (int)MathF.Round(Ui.Serif.GetHeight(14))); l.VerticalAlignment = VerticalAlignment.Top;
    }
    static int Lines(string text) => (int)MathF.Round(Ui.Serif.GetMultilineStringSize(text, HorizontalAlignment.Left, Wide, 14).Y / Ui.Serif.GetHeight(14));

    /// <summary>What is special about this place at the moment, one line each.</summary>
    void Notes()
    {
        var list = Kit.Col(4); void Note(string icon, string text, string tip, Color tone) => list.Add(Fact(icon, text, tip, tone));
        if (region == Lore.Citadel && V.HomeFleet) Note("praetorian", "The Sovereign's home fleet guards Luna.", "The home fleet\nWhile the Praetorians hold the Citadel, no other fleet may lie over Luna, and no Iron Rain can fall on any of its provinces. Legions still land where a fleet lane ends.", Ui.Text);
        if (WorldOf(region) == World.Belt && V.Me.Rest == Region.Rebels) Note("station", "The stations are closed to your ships.", $"Closed stations\nYour ships burn {Balance.NoStation:0} times the usual helium-3 on every flight to the Belt and away from it, until you take a station or make peace with whoever keeps one.", Ui.Bad);
        else if ((region != Lore.Phobos || !V.IsMine(region)) && Balance.Perk(V, region) is { } perk) { int dot = perk.IndexOf(". ", StringComparison.Ordinal); Note(region switch { Lore.Phobos => "dock", Lore.Hildas or Lore.Ceres => "station", Lore.Citadel => "scepter", Lore.Callisto => "recruit", Lore.SouthernIce => "warband", _ => "credits" }, perk[..(dot + 1)], $"{Place(region)}\n{perk[(dot + 2)..]}", Ui.Text); }
        Shut(Note); Dug(Note); if (Here.StrikeEnds >= V.Turn) Note("red", $"On strike until turn {Here.StrikeEnds + 1}", "A strike\nNobody works here, so the province earns nothing, and nobody can build or raise legions." + (V.IsMine(region) ? "\nRelief ends it at once, and so does a crackdown." : ""), Ui.Bad);
        if (list.GetChildCount() > 0) top.Add(list); else list.Free();
    }
    static Control Fact(string icon, string text, string tip, Color tone) { var x = Kit.Row(9); x.Add(Kit.Icon(icon, 18, tone)); x.Add(Kit.Label(text, 15, tone, Ui.Medium, true)); return Rich(x, tip); }

    /// <summary>Four columns, the first a little wider than the others. All numbers of the panel stand in them.</summary>
    static HBoxContainer Columns(Container to) => to.Add(Kit.Row(0));
    static void Column(HBoxContainer row, Control c) { if (row.GetChildCount() == 0) c.CustomMinimumSize = new(First, c.CustomMinimumSize.Y); else c.Grow(); row.Add(c); }

    void Facts(Kind kind)
    {
        var r = Here; var me = V.Me; bool mine = kind == Kind.Mine; int count = V.Mine.Count(); var facts = top.Add(Kit.Col(4)); var stats = Columns(facts);
        void Stat(string n, string name, string tip, int have = 0, bool last = false) => Column(stats, new Figure(n, name, tip, have, name.StartsWith("legion") ? 0 : Balance.MaxWorks, last));
        Stat(r.Troops?.ToString() ?? "?", r.Troops == 1 ? "legion" : "legions", r.Troops is not int t ? "Legions\nNobody knows how many. Send informants, or hold a province next to it."
            : $"Legions\nWith its forts, the garrison defends like {Balance.DefensePower(t, r.Forts, Stand(r)) / (mine ? 1 : Balance.TroopQuality(me)):0} of your legions in the open.");
        Stat($"{r.Forts}", r.Forts == 1 ? "fort" : "forts", $"Forts\nEach one makes defenders fight {Balance.FortBonus * 100:0}% better. A province can hold {Balance.MaxWorks}. One falls when the province is taken.", r.Forts);
        Stat($"{r.Mines}", r.Mines == 1 ? "mine" : "mines", $"Mines\nEach one here brings {Balance.MineText(region, V.Pace)} more a turn, before bonuses. Only Mars has rich seams of helium-3. A province can hold {Balance.MaxWorks}.", r.Mines);
        Stat($"{r.Markets}", r.Markets == 1 ? "market" : "markets", $"Markets\nEach one earns {Balance.MarketYield * V.Pace:0.#} more credits a turn, before bonuses. A province can hold {Balance.MaxWorks}.", r.Markets, true);

        var with = mine ? IncomeOf(V.Mine) : IncomeOf(V.Mine.Append(r with { Troops = 0 })); var without = IncomeOf(V.Mine.Where(x => x.Id != region));
        var income = Kit.Row(0).Min(0, 24); Column(income, Kit.Label(mine ? "Income" : "Would bring", 15, Ui.Dim, Ui.Cond));
        foreach (var (icon, n) in new[] { ("credits", with.Credits - without.Credits), ("helium", with.Helium - without.Helium), ("influence", with.Influence - without.Influence) })
        { var x = Kit.Row(6); x.Add(Kit.Icon(icon, 17, n > .04 ? Ui.Text.Lerp(Ui.Dim, .4f) : Ui.Mute)); x.Add(Kit.Label($"{n:+0.#;−0.#;0}", 18, n > .04 ? Ui.Text : Ui.Dim, Ui.CondSemi)); Column(income, x); }
        facts.Add(Rich(income, (mine ? "Income\nWhat this province adds each turn" : "Income\nWhat this province would add each turn") + ", with your bonuses and the mood of your Colors."));

        if (mine && !V.Over) Danger(facts);
        if (kind == Kind.Minor) Bar(facts, "Trust", r.Favor, Ui.Accent, $"{Math.Floor(r.Favor):0}", Ui.Text, $"Trust\nHow far you have won {Lore.Holder(region)} over. At {Balance.CourtGoal:0} it joins you and brings its garrison. Each time a rival courts it, you lose {Balance.CourtRivalry:0}.", 22);
        var (word, tone, tip) = kind == Kind.Rebels ? ("In control", Hud.Rebel, "The rebels rule here. They gather legions slowly, and spread to the provinces next to them.")
            : r.Rising is double x1 ? ($"{Math.Floor(x1):0}%", Heat(x1), x1 >= Balance.UprisingFrom ? "It can rise up on any turn now." : x1 >= Balance.CrackdownFrom ? "Relief calms it. A crackdown breaks it." : "All is quiet.")
            : mine && V.RisingPublic ? ($"< {Balance.NoticedFrom:0}%", Ui.Dim, $"It is below {Balance.NoticedFrom:0}%. Nobody knows exactly, but informants would.") : ("?", Ui.Dim, "Nobody knows how strong it is here. Rebels gather in secret. Informants can find out.");
        if (mine)
        {
            // The player knows every reason, even while nobody can say how strong the Rising already is.
            var soon = Hud.Ahead(V, planned).Me; var calm = Hud.Copy(soon); calm.Mood(RedRising.Rules.Color.Red).Loyalty = Hud.Most(V, planned, RedRising.Rules.Color.Red); var why = Grows(soon); string least = Hud.Signed(Grows(calm).Sum(x => x.By) * V.Pace), most = Hud.Signed(why.Sum(x => x.By) * V.Pace);
            List<(double By, string Why)> Grows(House h) => Balance.RisingGrowth(h, region, count, Balance.EasyRule(V.Regions.Count, V.Rivals.Count + 1), (double)V.Turn / V.Turns, V.RisingPublic, me.Claiming || V.Rivals.Any(x => x.Claiming), V.Links(region).Count(x => V.Regions[x].Owner == Region.Rebels), V.BaseStands, V.Rumor);
            tip += $"\nEach turn {(least == most ? most : $"{least} to {most}")}%: {string.Join(", ", why.Where(x => Math.Abs(x.By * V.Pace) >= .05).OrderByDescending(x => Math.Abs(x.By)).Select(x => $"{x.Why} {Hud.Signed(x.By * V.Pace)}"))}.";
        }
        var bar = Bar(facts, "Rising", kind == Kind.Rebels ? r.Rising ?? 100 : r.Rising, tone, word, tone, $"The Rising\n{tip}{(kind == Kind.Rebels ? "" : $"\nFrom {Balance.CrackdownFrom:0}% a crackdown works. Below that it makes rebels of the innocent.\nFrom {Balance.UprisingFrom:0}% the province can rise up.")}", 30, Balance.CrackdownFrom, Balance.UprisingFrom);
        var spy = new Order(OrderKind.Informants) { Region = region }; string? no = Game.Why(spy);
        if (me.Watched[region] >= V.Turn) bar.Add(Rich(Kit.Icon("informants", 20, Ui.Accent), $"Informants\nThey report from here until turn {me.Watched[region]}."));
        else if (kind != Kind.Rebels || r.Troops == null)
        {
            var b = bar.Add(Kit.IconButton("informants", () => Game.Give(spy), $"Send informants\nThey show the Rising and the garrison, here and next door.\nCost: {Kit.CostText(Balance.PriceOf(me, spy))}", 30, no));
            foreach (var s in Kit.States) b.AddThemeStyleboxOverride(s, Kit.Shared($"spy {s}", () => Ui.Box(new(1, 1, 1, s switch { "hover" => .14f, "pressed" => .22f, "normal" => .05f, _ => 0 }), 2, s == "hover" ? new(1, 1, 1, .75f) : s == "disabled" ? Ui.Faint : Ui.Line))); b.AddThemeColorOverride("icon_normal_color", Ui.Text);
        }
    }
    /// <summary>How likely an enemy takes this province before the turn is over, and whether an Iron Rain could make it worse. The tooltip tells who can come, with what, and what of it is only a guess.</summary>
    void Danger(Container facts)
    {
        var (all, troops, land, fall) = Peril.To(Game, region); var open = all.Where(d => d.Open).ToList(); var quiet = all.Where(d => !d.Open && d.Near > 0).ToList(); bool sky = open.Any(d => d.RainChance >= .005);
        // Whoever stands next door under a truce is no danger today, but the map shows their legions, so the tooltip says why.
        var bound = V.Links(region).Select(l => V.Rival(V.Regions[l].Owner)).OfType<RivalView>().DistinctBy(x => x.Seat).Where(x => all.All(d => d.Foe.Seat != x.Seat)).Select(x => $"The legions of {Game.HouseName(x.Seat)} next door stay where they are, because of your truce{(x.Relation == Relation.Truce ? $" until turn {x.TruceEnds}" : "")}.").ToList();
        string tip = all.Count == 0 ? $"Danger\n{(bound.Count > 0 ? "Nobody else stands next door" : "No legion of another House stands next door")}, and no fleet can let an Iron Rain fall on {Lore.InText(region)} this turn." : Peril.All(Game, all, region, troops, fall); if (bound.Count > 0) tip += "\n" + string.Join('\n', bound);
        string word = land >= .005 ? WindowParts.Percent(land) : sky ? "from orbit" : open.Any(d => d.Near > 0) ? "0%" : quiet.Count > 0 ? "at peace" : "none"; var end = Bar(facts, "Danger", land * 100, Peril.Tone(land), word, land >= .005 ? Peril.Tone(land) : sky ? Peril.Tone(open.Max(d => d.RainChance)) : Ui.Dim, tip, 24);
        if (open.OrderByDescending(d => d.RainChance).FirstOrDefault(d => d.Rain != null) is { } storm) end.Add(Rich(Kit.Icon("rain", 20, Peril.Tone(storm.RainChance)), Peril.Why(Game, storm, region, troops)));
    }
    /// <summary>Income with the moods, reforms and quota that this turn's orders lead to, as in the bar at the top. The advice at the foot asks before this panel has seen the new turn, so only the orders of the game count, not the ones shown here.</summary>
    Income IncomeOf(IEnumerable<RegionView> land) => Balance.IncomeOf(Hud.Paying(V, Hud.Ahead(V, Game.Orders).Me), land.Select(r => (r.Id, r.Mines, r.Markets, r.Troops ?? 0)), V.Pace);
    /// <summary>Extra strength of the defenders, as far as the player can know, the same as in Balance.Forecast.</summary>
    double Stand(RegionView r) => r.Owner == V.Seat ? Balance.LastStand(V.Mine.Count()) * Balance.HomeGround(V.Me.Id) : Balance.KnownDefense(V, r);
    static Color Heat(double rising) => rising >= Balance.UprisingFrom ? Ui.Bad : rising >= Balance.CrackdownFrom ? Ui.Warn : Ui.Good;

    /// <summary>A named bar below the two columns in the middle, with its value at the beginning of the last one, so that all bars have the same length and nothing moves when more is known. Returns the last 30 pixels, for a button.</summary>
    static Container Bar(Container to, string name, double? value, Color fill, string word, Color tone, string tip, int high, params double[] marks)
    {
        var row = Kit.Row(0); row.Add(Kit.Label(name, 15, Ui.Dim, Ui.Cond)).Min(First); row.Add(new TickBar(value, fill, marks)).Min(Other * 2 - 12, 16); row.Add(Kit.Gap(0).Min(12)); bool number = word[^1] is '%' or '?' || char.IsDigit(word[^1]);
        row.Add(Kit.Label(word, number ? 18 : 14, tone, number ? Ui.CondSemi : Ui.Cond)).Grow(); var end = row.Add(Kit.Row(0)).Min(30, high); end.Alignment = BoxContainer.AlignmentMode.End; to.Add(Rich(row, tip)); return end;
    }
    static RichBox Rich(Control inside, string tip) { var b = new RichBox { TooltipText = tip, MouseFilter = MouseFilterEnum.Pass }; b.Add(inside); return b; }

    /// <summary>A group of rows: its name over a band of ticks, a few words beside it, and what the columns below it hold at the right.</summary>
    VBoxContainer Group(string name, Control? note = null, int end = RowButton.Air, params (string Name, int Wide)[] columns)
    {
        var g = Spot.Add(Kit.Col(0)); var line = g.Add(Kit.Row(0)).Min(0, 20); line.Add(Kit.Label(name, 13, Ui.Text, Ui.Head)); if (note != null) { line.Add(Kit.Gap(0).Min(9)); line.Add(note); }
        line.Add(Kit.Spring()); foreach (var (text, wide) in columns) line.Add(Kit.Label(text, 14, Ui.Dim, Ui.Cond)).Min(wide).HorizontalAlignment = HorizontalAlignment.Right;
        if (columns.Length > 0) line.Add(Kit.Gap(0).Min(end)); g.Add(Kit.Gap(3)); g.Add(Kit.Ticks()); g.Add(Kit.Gap(3)); return g;
    }
    static Label Note(string text, Color? tone = null) => Kit.Label(text, 14, tone ?? Ui.Dim, Ui.Cond);
}
