using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The small plate beside the pointer: what a province or a world is, whose it is, and what it is worth. It is silver like every tooltip.</summary>
public partial class MapTip : PanelContainer
{
    public MapTip()
    {
        MouseFilter = MouseFilterEnum.Ignore; Visible = false; var s = Ui.Box(Ui.Silver); s.ContentMarginLeft = s.ContentMarginRight = 16; s.ContentMarginTop = 13; s.ContentMarginBottom = 14; s.ShadowColor = new(0, 0, 0, .55f); s.ShadowSize = 14; AddThemeStyleboxOverride("panel", s);
    }
    /// <summary>Begins a plate with a name in the lettering of the Golds, what it is, and a band of ticks.</summary>
    VBoxContainer Begin(string name, string kind, Control? badge = null, string holder = "", Color? tint = null)
    {
        this.Clear(); var col = this.Add(Kit.Col(9)); var head = col.Add(Kit.Row(14)); if (badge != null) head.Add(badge); var names = head.Add(Kit.Col(-1)).Mid();
        names.Add(Kit.Label(name, 20, Ui.Text, Ui.Title)); if (holder != "") names.Add(Kit.Label(holder, 16, tint, Ui.Semi)); names.Add(Kit.Label(kind, 15, Ui.Dim)); col.Add(Kit.Ticks(5, Ui.Onyx.Alpha(.55f))); return col;
    }
    const float Broad = 310;
    /// <summary>A sentence that wraps. The height has to be known before the plate looks for a place, so the lines are counted here.</summary>
    static Label Tell(Control col, string text, Color? tint = null)
    {
        var words = col.Add(Kit.Label(text, 15, tint)); words.AutowrapMode = TextServer.AutowrapMode.WordSmart; words.Grow(); int lines = 0; float used = 0, room = Broad - (col is HBoxContainer ? 26 : 0); var font = words.GetThemeFont("font"); int big = words.GetThemeFontSize("font_size");
        foreach (string w in text.Split(' ')) { float wide = font.GetStringSize(w + " ", fontSize: big).X; if (lines == 0 || used + wide > room) { lines++; used = 0; } used += wide; }
        words.CustomMinimumSize = new(room, lines * (words.GetLineHeight() + words.GetThemeConstant("line_spacing")) + 2); return words;
    }
    static void Line(Control col, string icon, string text, Color? tint = null) { var r = col.Add(Kit.Row(8)); r.Add(Kit.Icon(icon, 18, tint)).SizeFlagsVertical = SizeFlags.ShrinkBegin; Tell(r, text, tint); }
    /// <summary>A number with its word behind it.</summary>
    static void Count(Control row, string n, string word) { var r = row.Add(Kit.Row(5)); r.Add(Kit.Label(n, 20, Ui.Text, Ui.CondBold)); r.Add(Kit.Label(word, 15, Ui.Dim)); }

    public void ShowRegion(MapStage map, int region, int owner, RegionView? now, Rect2 room, Vector2 at, Rect2 mark)
    {
        var info = Lore.Regions[region]; var v = map.View; var c = map.OwnerColor(owner); var col = Begin(info.Name, info.Kind, owner switch { Region.Minor => Kit.Badge("minor", Ui.Text, 52), Region.Rebels => Kit.Badge("rising", c, 52), _ => Kit.Badge(owner == v!.Seat ? v.Me.Id : v.Rival(owner)!.Id, 64) }, Holder(v, owner, region), owner == Region.Minor ? Ui.Text : c);
        if (v != null && now != null)
        {
            var guard = col.Add(Kit.Row(20)); if (now.Troops is { } n) Count(guard, $"{n}", n == 1 ? "legion" : "legions"); else Count(guard, "?", "legions, nobody knows"); if (now.Forts > 0) Count(guard, $"{now.Forts}", now.Forts == 1 ? "fort" : "forts");
            // Worth to this player: what the House would earn with this province alone, less what it earns with none.
            var with = Balance.IncomeOf(v.Me, [(region, now.Mines, now.Markets, 0)], v.Pace); var none = Balance.IncomeOf(v.Me, [], v.Pace); var worth = col.Add(Kit.Row(6)); worth.Add(Kit.Label(v.IsMine(region) ? "Gives you" : "Would give you", 15, Ui.Dim));
            void Gain(string icon, double x) { if (x < .05) return; worth.Add(Kit.Icon(icon, 18, Ui.Text)); worth.Add(Kit.Label(x.ToString(x < 9.95 ? "0.#" : "0", System.Globalization.CultureInfo.InvariantCulture), 17, Ui.Text, Ui.CondBold)); }
            Gain("credits", with.Credits - none.Credits); Gain("helium", with.Helium - none.Helium); Gain("influence", with.Influence - none.Influence); worth.Add(Kit.Label("each turn", 15, Ui.Dim));
            if (now.Rising is { } rise && owner != Region.Rebels) { var r = col.Add(Kit.Row(8)); r.Add(Kit.Icon("rising", 18, Ui.RebelRed)); r.Add(Kit.Label("Rising", 15)); r.Add(new Meter(rise, Ui.RebelRed.Darkened(.1f), 5, Balance.CrackdownFrom, Balance.UprisingFrom)).Grow(); r.Add(Kit.Label($"{Math.Floor(rise):0}%", 17, Ui.RebelRed, Ui.CondBold)); }
            if (region == v.Throne) Line(col, "claim", $"Whoever holds it can claim {v.Prize}.");
            else if (Balance.Perk(region, v.IsMine(region)) is { } perk) { if (perk.StartsWith(info.Kind, StringComparison.OrdinalIgnoreCase) && perk.IndexOf(". ", StringComparison.Ordinal) is > 0 and var dot) perk = perk[(dot + 2)..]; int end = perk.IndexOf(". ", StringComparison.Ordinal); Line(col, "world", end < 0 ? perk : perk[..(end + 1)]); }   // the first sentence often only says again what the place is
            if (now.StrikeEnds >= v.Turn) Line(col, "red", $"On strike until turn {now.StrikeEnds + 1}", Ui.Bad);
        }
        RichTip.Etch(col); Place(room, at, 0, mark);
    }
    /// <summary>A landmark: something to look at that nobody can take.</summary>
    public void ShowSight(string name, string kind, string text, Rect2 room, Vector2 at) { var col = Begin(name, kind); Tell(col, text); RichTip.Etch(col); Place(room, at); }
    /// <param name="keep">The planet with its name and the owners below it, which the card must not cover.</param>
    public void ShowWorld(MapStage map, World world, Rect2 room, Rect2 keep)
    {
        var info = Lore.Of(world); var v = map.View; var col = Begin(info.Name, info.Title);
        if (v != null && v.On(world).Count() is > 0 and var all)
        {
            // The parts of every House, in the order of the row under the name of the planet.
            int mine = v.On(world).Count(r => r.Owner == v.Seat); var held = col.Add(new GridContainer { Columns = 2 }); held.AddThemeConstantOverride("h_separation", 26); held.AddThemeConstantOverride("v_separation", 4); foreach (var g in v.On(world).GroupBy(r => r.Owner).OrderBy(g => g.Key == v.Seat ? 0 : g.Key == Region.Minor ? 3 : g.Key == Region.Rebels ? 2 : 1).ThenByDescending(g => g.Count()))
            {
                var r = held.Add(Kit.Row(5)); r.Add(g.Key switch { Region.Minor => Kit.Icon("minor", 17), Region.Rebels => Kit.Icon("rising", 18, Ui.RebelRed), _ => Kit.Badge(g.Key == v.Seat ? v.Me.Id : v.Rival(g.Key)!.Id, 22) }); r.Add(Kit.Label($"{g.Count()}", 18, Ui.Text, Ui.CondBold)); r.Add(Kit.Label(g.Key switch { Region.Minor => g.Count() == 1 ? "minor House" : "minor Houses", Region.Rebels => "the Rising", _ => g.Key == v.Seat ? "yours" : Lore.Of(v.Rival(g.Key)!.Id).Name }, 15, Ui.Dim));
            }
            col.Add(Kit.Label(mine == all ? "You hold every province." : mine == 0 ? $"You hold none of its {all} provinces." : $"You hold {mine} of its {all} provinces.", 15, null, Ui.Semi)); Tell(col, mine == all ? info.BonusText : Hud.Whole(world)); if (Hud.Orbit(v, world) is { } fleets) Line(col, "ship", fleets);
        }
        RichTip.Etch(col); Place(room, keep.GetCenter(), keep.Size.X / 2 + 14);
    }
    static string Holder(PlayerView? v, int owner, int region) => owner switch { Region.Minor => GameScreen.Minor(region), Region.Rebels => "The Rising", _ => owner == v?.Seat ? "Yours" : "House " + Lore.Of(v!.Rival(owner)!.Id).Name };

    /// <summary>Stands beside the pointer, or level with a world at some distance, on the side where there is room.</summary>
    void Place(Rect2 room, Vector2 at, float off = 0, Rect2 mark = default)
    {
        foreach (var c in FindChildren("*", "Control", true, false)) ((Control)c).MouseFilter = MouseFilterEnum.Ignore; Size = default; var size = GetCombinedMinimumSize(); var p = at + (off > 0 ? new Vector2(off, -size.Y / 2) : new Vector2(22, 20));
        if (p.X + size.X > room.End.X) p.X = at.X - size.X - (off > 0 ? off : 18); if (p.Y + size.Y > room.End.Y) p.Y = at.Y - size.Y - 14;
        // Of the four corners around the pointer, the first one that leaves the marker of the province free.
        if (off == 0) { var spot = p; p = new[] { spot, new Vector2(at.X - size.X - 18, spot.Y), new Vector2(spot.X, at.Y - size.Y - 14), new Vector2(at.X - size.X - 18, at.Y - size.Y - 14) }.MinBy(x => new Rect2(x, size).Intersection(mark).Area + (room.Encloses(new Rect2(x, size)) ? 0 : 1e6f)); }
        Position = p.Clamp(room.Position, (room.End - size).Max(room.Position)); Visible = true; Modulate = new(1, 1, 1, 0); CreateTween().TweenProperty(this, "modulate:a", 1f, .12f);
    }
}

/// <summary>The line at the top of the free part of the map that says what is being shown.</summary>
public partial class MapBanner : VBoxContainer
{
    Tween? fade; Rect2 room; readonly PanelContainer plate, hint; Control? words;
    public MapBanner()
    {
        Visible = false; AddThemeConstantOverride("separation", 4); plate = this.Add(new PanelContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter }); hint = this.Add(new PanelContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter }); hint.Add(Kit.Label("Click to skip", 15, Ui.Dim, Ui.Cond));
        var s = Dark(Ui.Faint, 12); s.ContentMarginLeft = s.ContentMarginRight = 11; s.ContentMarginTop = s.ContentMarginBottom = 1; hint.AddThemeStyleboxOverride("panel", s);
    }
    static StyleBoxFlat Dark(Color edge, int round) { var s = Kit.Glass(0); s.BgColor = new(.045f, .047f, .055f, .94f); s.BorderColor = edge; s.SetCornerRadiusAll(round); return s; }

    public void Show(Happening h, MapStage map)
    {
        // Which sides are part of it, attacker first. A minor House has the same number as "nobody", so it depends on the kind.
        (int[] sides, string icon) = h.Kind switch
        {
            HappeningKind.Battle => (new[] { h.Attacker, h.Defender }, "attack"), HappeningKind.IronRain => ([h.Attacker, h.Defender], "rain"), HappeningKind.Uprising => ([h.Attacker, h.Defender], "attack"), HappeningKind.Joined => ([h.Attacker, h.Defender], "court"),
            HappeningKind.Claimed => ([h.Attacker], "claim"), HappeningKind.Duel => ([h.Attacker, h.Defender], "duel"), HappeningKind.Betrayal => (h.Attacker < 0 ? [h.Defender] : [h.Defender, h.Attacker], "blade"), HappeningKind.WarDeclared => ([h.Attacker, h.Defender], "war"),
            HappeningKind.Truce => ([h.Attacker, h.Defender], "parley"), HappeningKind.WorldTaken => ([h.Attacker], "world"), HappeningKind.Fleet => (h.Defender < 0 ? [h.Attacker] : [h.Attacker, h.Defender], "ship"), HappeningKind.Base => ([h.Attacker, h.Defender], h.Detail.StartsWith("terms") ? "parley" : "rising"), HappeningKind.Docks => (h.Defender < 0 ? [h.Attacker] : [h.Attacker, h.Defender], "dock"),
            HappeningKind.Triumph => ([h.Attacker], "triumph"), HappeningKind.Praetorians => ([h.Attacker, h.Defender], "claim"), HappeningKind.Screens => (h.Defender < 0 ? [h.Attacker] : [h.Attacker, h.Defender], "screens"), HappeningKind.Mines => (h.Attacker < 0 ? [h.Defender] : [h.Attacker, h.Defender], "mine"), HappeningKind.Hostage => ([h.Attacker, h.Defender], "parley"),
            HappeningKind.Truth => (h.Defender == h.Attacker || h.Defender == -1 ? [h.Attacker] : [h.Attacker, h.Defender], "signal"), HappeningKind.Oath => ([h.Attacker], "loyalty"), _ => ([h.Defender], "fear"),
        };
        var row = Begin(map.OwnerColor(sides[0])); row.Add(Side(map, sides[0])); row.Add(Kit.Picture(MapArt.Smooth(Ui.Icon(icon)), 26, Ui.Text)); if (sides.Length > 1) row.Add(Side(map, sides[1]));
        // The first sentence is the news. Whatever follows explains it.
        int cut = h.Text.IndexOf(". ", StringComparison.Ordinal); Say(row, cut < 0 ? h.Text : h.Text[..(cut + 1)], cut < 0 ? Numbers(h, map.View!.Me.News) : h.Text[(cut + 2)..]); hint.Visible = true; Come();
    }
    /// <summary>What a battle cost the player. Their own report follows the public one in the news, and nobody else gets it.</summary>
    static string Numbers(Happening h, List<News> news)
    {
        int i = news.FindLastIndex(n => n.Turn == h.Turn && n.Text == h.Text); return i >= 0 && i + 1 < news.Count && news[i + 1] is { Kind: NewsKind.Good or NewsKind.Bad } own && own.Region == h.Region && h.Region >= 0 ? own.Text : "";
    }
    /// <summary>The last line: how much is left for the player to read. It goes away by itself.</summary>
    public void Rest(int n) { var row = Begin(Ui.Line); row.Add(Kit.Icon("news", 24, Ui.Accent)); Say(row, n == 1 ? "1 more report in the news" : $"{n} more reports in the news", ""); hint.Visible = false; Come(); fade!.TweenInterval(2.6); fade.TweenProperty(this, "modulate:a", 0f, .5f); fade.TweenCallback(Callable.From(Hide)); }
    public void Leave() { if (!Visible) return; words = null; fade?.Kill(); fade = CreateTween(); fade.TweenProperty(this, "modulate:a", 0f, .15f); fade.TweenCallback(Callable.From(Hide)); }

    HBoxContainer Begin(Color edge)
    {
        plate.Clear(); words = null; var s = Dark(edge.Lerp(new Color("03050b"), .35f), 28); s.ContentMarginLeft = 9; s.ContentMarginRight = 24; s.ContentMarginTop = s.ContentMarginBottom = 7; plate.AddThemeStyleboxOverride("panel", s); return plate.Add(Kit.Row(10));
    }
    static Control Side(MapStage map, int side) => side switch { Region.Minor => Kit.Badge("minor", Ui.Neutral, 40), Region.Rebels => Kit.Badge("rising", Ui.RebelRed, 40), _ => Kit.Badge(side == map.View!.Seat ? map.View.Me.Id : map.View.Rival(side)!.Id, 40) };
    void Say(HBoxContainer row, string main, string more) { row.Add(Kit.Gap(40)); var col = row.Add(Kit.Col(-3)).Mid(); words = col; col.Add(Kit.Label(main, 18, Ui.Text, Ui.Semi)); if (more != "") col.Add(Kit.Label(more, 15, Ui.Dim)); }
    void Come() { foreach (var c in FindChildren("*", "Control", true, false).Append(this)) ((Control)c).MouseFilter = MouseFilterEnum.Ignore; Visible = true; fade?.Kill(); Modulate = new(1, 1, 1, .15f); Fit(room, true); fade = CreateTween(); fade.TweenProperty(this, "modulate:a", 1f, .16f); }

    /// <summary>Stays centred at the top of the free part of the map. A long sentence gets a little smaller first, and wraps if that is not enough.</summary>
    public void Fit(Rect2 to, bool anew = false)
    {
        if (to == room && !anew) return; room = to; if (!Visible || words == null) return; float most = to.Size.X - 8; var lines = words.GetChildren().OfType<Label>().ToList(); foreach (var l in lines) { l.AutowrapMode = TextServer.AutowrapMode.Off; l.CustomMinimumSize = default; }
        lines[0].AddThemeFontSizeOverride("font_size", 18); if (Over() > 0) lines[0].AddThemeFontSizeOverride("font_size", 16);
        if (Over() is > 0 and var over) { float wide = words.GetCombinedMinimumSize().X - over; foreach (var l in lines) if (l.GetCombinedMinimumSize().X > wide) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(Math.Max(120, wide), 0); } }
        var size = GetCombinedMinimumSize(); Position = new Vector2(to.GetCenter().X - size.X / 2, to.Position.Y).Round(); Size = size;
        float Over() => plate.GetCombinedMinimumSize().X - most;
    }
}
