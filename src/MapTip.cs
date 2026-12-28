using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The small card beside the pointer: what a province or a world is, whose it is, and what it is worth.</summary>
public partial class MapTip : PanelContainer
{
    public MapTip() { MouseFilter = MouseFilterEnum.Ignore; Visible = false; var s = Kit.Glass(0); s.BgColor = new(.030f, .044f, .078f, .95f); s.BorderColor = Ui.Line; s.ContentMarginLeft = s.ContentMarginRight = 14; s.ContentMarginTop = s.ContentMarginBottom = 10; AddThemeStyleboxOverride("panel", s); }

    public void ShowRegion(MapStage map, int region, int owner, RegionView? now, Rect2 room, Vector2 at)
    {
        var info = Lore.Regions[region]; var v = map.View; this.Clear(); var col = this.Add(Kit.Col(8)); var c = map.OwnerColor(owner);
        var head = col.Add(Kit.Row(10)); head.Add(owner switch { Region.Minor => Kit.Badge("minor", c, 38), Region.Rebels => Kit.Badge("rising", c, 38), _ => Kit.Badge(owner == v!.Seat ? v.Me.Id : v.Rival(owner)!.Id, 38) });
        var names = head.Add(Kit.Col(-3)).Mid(); names.Add(Kit.Label(info.Name, 19, Ui.Text, Ui.Title)); names.Add(Kit.Label(Holder(v, owner), 15, owner == Region.Minor ? Ui.Dim : c.Lerp(Colors.White, .35f), Ui.Medium));
        if (v != null && now != null)
        {
            var guard = col.Add(Kit.Row(6)); guard.Add(Kit.Icon("legion", 18)); guard.Add(Kit.Label(now.Troops is not { } n ? "Unknown garrison" : n == 1 ? "1 legion" : $"{n} legions", 15)); if (now.Forts > 0) { guard.Add(Kit.Gap(0)); guard.Add(Kit.Icon("fort", 17)); guard.Add(Kit.Label(now.Forts == 1 ? "1 fort" : $"{now.Forts} forts", 15)); }
            // Worth to this player: what the House would earn with this province alone, less what it earns with none.
            var with = Balance.IncomeOf(v.Me, [(region, now.Mines, now.Markets, 0)], v.Pace); var none = Balance.IncomeOf(v.Me, [], v.Pace); var worth = col.Add(Kit.Row(6)); worth.Add(Kit.Label(v.IsMine(region) ? "Gives you" : "Would give you", 15, Ui.Dim));
            void Gain(string icon, double x) { if (x < .05) return; worth.Add(Kit.Icon(icon, 17, Ui.Accent)); worth.Add(Kit.Label(x.ToString(x < 9.95 ? "0.#" : "0", System.Globalization.CultureInfo.InvariantCulture), 16, Ui.Text, Ui.CondBold)); }
            Gain("credits", with.Credits - none.Credits); Gain("helium", with.Helium - none.Helium); Gain("influence", with.Influence - none.Influence); worth.Add(Kit.Label("each turn", 15, Ui.Dim));
            if (region == v.Throne) { var seat = col.Add(Kit.Row(6)); seat.Add(Kit.Icon("claim", 17, new Color("ffd873"))); seat.Add(Kit.Label("Whoever holds it can claim the Sovereign's seat.", 15)); }
        }
        Place(room, at);
    }
    public void ShowWorld(MapStage map, World world, Rect2 room, Vector2 at)
    {
        var info = Lore.Of(world); var v = map.View; this.Clear(); var col = this.Add(Kit.Col(6)); var names = col.Add(Kit.Col(-3)); names.Add(Kit.Label(info.Name, 20, Ui.Text, Ui.Title)); names.Add(Kit.Label(info.Title, 15, Ui.Dim));
        if (v != null && v.On(world).Count() is > 0 and var all) { int mine = v.On(world).Count(r => r.Owner == v.Seat); col.Add(Kit.Label(mine == all ? "You hold every province." : $"You hold {mine} of {all} provinces.", 15, mine > 0 ? Ui.Accent.Lerp(Colors.White, .25f) : Ui.Text, Ui.Medium)); col.Add(Kit.Label("All of them: " + info.BonusText, 15)); }
        Place(room, at);
    }
    static string Holder(PlayerView? v, int owner) => owner switch { Region.Minor => "A minor House", Region.Rebels => "The Rising", _ => owner == v?.Seat ? "Yours" : "House " + Lore.Of(v!.Rival(owner)!.Id).Name };

    /// <summary>Stands beside the pointer, on the side where there is room.</summary>
    void Place(Rect2 room, Vector2 at)
    {
        foreach (var c in FindChildren("*", "Control", true, false)) ((Control)c).MouseFilter = MouseFilterEnum.Ignore; Size = default; var size = GetCombinedMinimumSize(); var p = at + new Vector2(22, 20);
        if (p.X + size.X > room.End.X) p.X = at.X - size.X - 18; if (p.Y + size.Y > room.End.Y) p.Y = at.Y - size.Y - 14; Position = p.Clamp(room.Position, (room.End - size).Max(room.Position)); Visible = true; Modulate = new(1, 1, 1, 0); CreateTween().TweenProperty(this, "modulate:a", 1f, .12f);
    }
}

/// <summary>The line at the top of the free part of the map that says what is being shown.</summary>
public partial class MapBanner : PanelContainer
{
    public const int High = 60; Tween? fade; Rect2 room; Control? words;
    public MapBanner() { MouseFilter = MouseFilterEnum.Ignore; Visible = false; }

    public void Show(Happening h, MapStage map)
    {
        // Which sides are part of it, attacker first. A minor House has the same number as "nobody", so it depends on the kind.
        (int[] sides, string icon) = h.Kind switch
        {
            HappeningKind.Battle => (new[] { h.Attacker, h.Defender }, "attack"), HappeningKind.IronRain => ([h.Attacker, h.Defender], "rain"), HappeningKind.Uprising => ([h.Attacker, h.Defender], "attack"), HappeningKind.Joined => ([h.Attacker, h.Defender], "court"),
            HappeningKind.Claimed => ([h.Attacker], "claim"), HappeningKind.Duel => ([h.Attacker, h.Defender], "duel"), HappeningKind.Betrayal => (h.Attacker < 0 ? [h.Defender] : [h.Defender, h.Attacker], "blade"), HappeningKind.WarDeclared => ([h.Attacker, h.Defender], "war"),
            HappeningKind.Truce => ([h.Attacker, h.Defender], "parley"), HappeningKind.WorldTaken => ([h.Attacker], "world"), _ => ([h.Defender], "fear"),
        };
        var row = Begin(map.OwnerColor(sides[0])); row.Add(Side(map, sides[0])); row.Add(Kit.Icon(icon, 26, Ui.Text)); if (sides.Length > 1) row.Add(Side(map, sides[1]));
        // The first sentence is the news. Whatever follows explains it.
        int cut = h.Text.IndexOf(". ", StringComparison.Ordinal); Say(row, cut < 0 ? h.Text : h.Text[..(cut + 1)], cut < 0 ? "" : h.Text[(cut + 2)..], "Click to skip"); Come();
    }
    /// <summary>The last line: how much is left for the player to read. It goes away by itself.</summary>
    public void Rest(int n) { var row = Begin(Ui.Line); row.Add(Kit.Icon("news", 24, Ui.Accent)); Say(row, n == 1 ? "1 more report in the news" : $"{n} more reports in the news", "", ""); Come(); fade!.TweenInterval(2.6); fade.TweenProperty(this, "modulate:a", 0f, .5f); fade.TweenCallback(Callable.From(Hide)); }
    public void Leave() { if (!Visible) return; fade?.Kill(); fade = CreateTween(); fade.TweenProperty(this, "modulate:a", 0f, .15f); fade.TweenCallback(Callable.From(Hide)); }

    HBoxContainer Begin(Color edge)
    {
        this.Clear(); words = null; var s = Kit.Glass(0); s.BgColor = new(.030f, .044f, .078f, .94f); s.BorderColor = edge.Lerp(new Color("03050b"), .35f); s.SetCornerRadiusAll(High / 2); s.ContentMarginLeft = 12; s.ContentMarginRight = 26; s.ContentMarginTop = s.ContentMarginBottom = 8; AddThemeStyleboxOverride("panel", s); return this.Add(Kit.Row(12));
    }
    static Control Side(MapStage map, int side) => side switch { Region.Minor => Kit.Badge("minor", Ui.Neutral, 42), Region.Rebels => Kit.Badge("rising", Ui.RebelRed, 42), _ => Kit.Badge(side == map.View!.Seat ? map.View.Me.Id : map.View.Rival(side)!.Id, 42) };
    void Say(HBoxContainer row, string main, string more, string hint)
    {
        var col = row.Add(Kit.Col(-2)).Mid(); words = col; col.Add(Kit.Label(main, 18, Ui.Text, Ui.Semi)); if (more != "") col.Add(Kit.Label(more, 15, Ui.Dim)); if (hint != "") row.Add(Kit.Label(hint, 14, Ui.Dim, Ui.Cond));
    }
    void Come() { foreach (var c in FindChildren("*", "Control", true, false)) ((Control)c).MouseFilter = MouseFilterEnum.Ignore; Visible = true; fade?.Kill(); Modulate = new(1, 1, 1, .15f); Fit(room); fade = CreateTween(); fade.TweenProperty(this, "modulate:a", 1f, .16f); }

    /// <summary>Stays centred at the top of the free part of the map. Long sentences wrap when they do not fit.</summary>
    public void Fit(Rect2 to)
    {
        room = to; if (!Visible || words == null) return; float most = to.Size.X - 16; var lines = words.GetChildren().OfType<Label>().ToList(); foreach (var l in lines) { l.AutowrapMode = TextServer.AutowrapMode.Off; l.CustomMinimumSize = default; }
        float over = GetCombinedMinimumSize().X - most; if (over > 0) { float wide = words.GetCombinedMinimumSize().X - over; foreach (var l in lines) if (l.GetCombinedMinimumSize().X > wide) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(Math.Max(120, wide), 0); } }
        Size = default; var size = GetCombinedMinimumSize(); Position = new Vector2(to.GetCenter().X - size.X / 2, to.Position.Y).Round(); Size = size;
    }
}
