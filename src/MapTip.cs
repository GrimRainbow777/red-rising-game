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
        this.Clear(); return this.Add(Named(name, kind, badge, holder, tint));
    }
    static VBoxContainer Named(string name, string kind, Control? badge = null, string holder = "", Color? tint = null)
    {
        var col = Kit.Col(9); var head = col.Add(Kit.Row(14)); if (badge != null) head.Add(badge); var names = head.Add(Kit.Col(-1)).Mid();
        names.Add(Kit.Label(name, 20, Ui.Text, Ui.Title)); if (holder != "") names.Add(Kit.Label(holder, 16, tint, Ui.Semi)); names.Add(Kit.Label(kind, 15, Ui.Dim)); col.Add(Kit.Ticks(5, Ui.Onyx.Alpha(.55f))); return col;
    }
    const float Broad = 310;
    /// <summary>A sentence that wraps. The height has to be known before the plate looks for a place, so the lines are counted here, in the letters of the game: a tooltip that is not on the screen yet has no theme to ask.</summary>
    public static Label Tell(Control col, string text, Color? tint = null)
    {
        var words = col.Add(Kit.Label(text, 15, tint, Ui.Body)); words.AutowrapMode = TextServer.AutowrapMode.WordSmart; words.Grow(); int lines = 0; float used = 0, room = Broad - (col is HBoxContainer ? 26 : 0); var font = Ui.Body; const int big = 15;
        foreach (string w in text.Split(' ')) { float wide = font.GetStringSize(w, fontSize: big).X; if (lines == 0 || used + wide > room) { lines++; used = 0; } used += wide + font.GetStringSize(" ", fontSize: big).X; }
        words.CustomMinimumSize = new(room, lines * font.GetHeight(big) + 2); return words;
    }
    static void Line(Control col, string icon, string text, Color? tint = null) { var r = col.Add(Kit.Row(8)); r.Add(Kit.Icon(icon, 18, tint)).SizeFlagsVertical = SizeFlags.ShrinkBegin; Tell(r, text, tint); }
    /// <summary>A number with its word behind it.</summary>
    static void Count(Control row, string n, string word) { var r = row.Add(Kit.Row(5)); r.Add(Kit.Label(n, 20, Ui.Text, Ui.CondBold)); r.Add(Kit.Label(word, 15, Ui.Dim)); }

    public void ShowRegion(MapStage map, int region, int owner, RegionView? now, Rect2 room, Vector2 at, Rect2 mark)
    {
        var info = Lore.Regions[region]; var v = map.View; var c = map.OwnerColor(owner); var col = Begin(info.Name, info.Kind, owner switch { Region.Minor => Kit.Badge(Ui.Holder(region), Ui.Text, 52), Region.Rebels => Kit.Badge("rising", c, 52), _ => Kit.Badge(owner == v!.Seat ? v.Me.Id : v.Rival(owner)!.Id, 64) }, Holder(v, owner, region), owner == Region.Minor ? Ui.Text : c);
        if (v != null && now != null)
        {
            var guard = col.Add(Kit.Row(20)); if (now.Troops is { } n) Count(guard, $"{n}", n == 1 ? "legion" : "legions"); else Count(guard, "?", "legions, nobody knows"); if (now.Forts > 0) Count(guard, $"{now.Forts}", now.Forts == 1 ? "fort" : "forts");
            // Worth to this player: what the House would earn with this province alone, less what it earns with none.
            var with = Balance.IncomeOf(v.Me, [(region, now.Mines, now.Markets, 0)], v.Pace); var none = Balance.IncomeOf(v.Me, [], v.Pace); var worth = col.Add(Kit.Row(6)); worth.Add(Kit.Label(v.IsMine(region) ? "Gives you" : "Would give you", 15, Ui.Dim));
            void Gain(string icon, double x) { if (x < .05) return; worth.Add(Kit.Icon(icon, 18, Ui.Text)); worth.Add(Kit.Label(x.ToString(x < 9.95 ? "0.#" : "0", System.Globalization.CultureInfo.InvariantCulture), 17, Ui.Text, Ui.CondBold)); }
            Gain("credits", with.Credits - none.Credits); Gain("helium", with.Helium - none.Helium); Gain("influence", with.Influence - none.Influence); worth.Add(Kit.Label("each turn", 15, Ui.Dim));
            if (now.Rising is { } rise && owner != Region.Rebels) { var r = col.Add(Kit.Row(8)); r.Add(Kit.Icon("rising", 18, Ui.RebelRed)); r.Add(Kit.Label("Rising", 15)); r.Add(new Meter(rise, Ui.RebelRed.Darkened(.1f), 5, Balance.CrackdownFrom, Balance.UprisingFrom)).Grow(); r.Add(Kit.Label($"{Math.Floor(rise):0}%", 17, Ui.RebelRed, Ui.CondBold)); }
            if (region == v.Throne) Line(col, "citadel", $"Whoever holds it can claim {v.Prize}.");
            else if (Balance.Perk(v, region) is { } perk) { if (perk.StartsWith(info.Kind, StringComparison.OrdinalIgnoreCase) && perk.IndexOf(". ", StringComparison.Ordinal) is > 0 and var dot) perk = perk[(dot + 2)..]; int end = perk.IndexOf(". ", StringComparison.Ordinal); Line(col, "world", end < 0 ? perk : perk[..(end + 1)]); }   // the first sentence often only says again what the place is
            if (now.StrikeEnds >= v.Turn) Line(col, "red", $"On strike until turn {now.StrikeEnds + 1}", Ui.Bad);
        }
        RichTip.Etch(col); Place(room, at, 0, mark);
    }
    /// <summary>A landmark: something to look at that nobody can take.</summary>
    public void ShowSight(string name, string kind, string text, Rect2 room, Vector2 at) { var col = Begin(name, kind); Tell(col, text); RichTip.Etch(col); Place(room, at); }
    /// <param name="keep">The planet with its name and the owners below it, which the card must not cover.</param>
    public void ShowWorld(MapStage map, World world, Rect2 room, Rect2 keep)
    {
        this.Clear(); var col = this.Add(About(map.View, world)); RichTip.Etch(col); Place(room, keep.GetCenter(), keep.Size.X / 2 + 14);
    }
    /// <summary>What a world is, who holds how much of it, and what all of it is worth. The bar with the worlds shows the same plate.</summary>
    public static VBoxContainer About(PlayerView? v, World world)
    {
        var info = Lore.Of(world); var col = Named(info.Name, info.Title);
        if (v != null && v.On(world).Count() is > 0 and var all)
        {
            // The parts of every House, in the order of the row under the name of the planet.
            int mine = v.On(world).Count(r => r.Owner == v.Seat); var held = col.Add(new GridContainer { Columns = 2 }); held.AddThemeConstantOverride("h_separation", 26); held.AddThemeConstantOverride("v_separation", 4); foreach (var g in v.On(world).GroupBy(r => r.Owner).OrderBy(g => g.Key == v.Seat ? 0 : g.Key == Region.Minor ? 3 : g.Key == Region.Rebels ? 2 : 1).ThenByDescending(g => g.Count()))
            {
                var r = held.Add(Kit.Row(5)); r.Add(g.Key switch { Region.Minor => Kit.Icon("minor", 17), Region.Rebels => Kit.Icon("rising", 18, Ui.RebelRed), _ => Kit.Badge(g.Key == v.Seat ? v.Me.Id : v.Rival(g.Key)!.Id, 22) }); r.Add(Kit.Label($"{g.Count()}", 18, Ui.Text, Ui.CondBold)); r.Add(Kit.Label(g.Key switch { Region.Minor => g.Count() == 1 ? "minor House" : "minor Houses", Region.Rebels => "the Rising", _ => g.Key == v.Seat ? "yours" : Lore.Of(v.Rival(g.Key)!.Id).Name }, 15, Ui.Dim));
            }
            col.Add(Kit.Label(mine == all ? "You hold every province." : mine == 0 ? $"You hold none of its {all} provinces." : $"You hold {mine} of its {all} provinces.", 15, null, Ui.Semi)); Tell(col, mine == all ? Lore.Paced(info.BonusText, v.Pace) : Hud.Whole(world, v.Pace)); if (Hud.Orbit(v, world) is { } fleets) Line(col, "ship", fleets);
        }
        return col;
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
