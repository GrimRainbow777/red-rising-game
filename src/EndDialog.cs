using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The end of a match: who won and how, the final table, and the course of the match.</summary>
public static class EndDialog
{
    sealed record Row(int Seat, HouseId Id, bool Human, bool Alive, double Standing, int Provinces, int Worlds, double Score);

    public static void Show(GameScreen g)
    {
        var v = g.V; bool rising = v.Winner < 0, won = v.Winner == v.Seat, shared = v.Rivals.Any(r => r.Human);
        // Everything on this screen wears the winner's color, buttons included. The player's own color returns with the map.
        var mine = Ui.Accent; var tone = Ui.Accent = rising ? Dialogs.Blood : Ui.Ink(g.HouseOf(v.Winner)); var (title, text) = Words(v, rising ? "" : g.HouseName(v.Winner), won, shared); g.Unfold();
        var badge = rising ? Kit.Picture(Ui.Crest("rising"), 210, Colors.White) : Kit.Badge(g.HouseOf(v.Winner), 210); var c = Dialogs.Monument(g, 1180, badge, v.Throne, won || rising ? tone : Ui.Dim, rising ? .5f : won ? 1.3f : .7f, rising ? 5 : 3, rising ? .8f : .35f, false, .7f);
        c.Add(Kit.Label((shared ? "The match is over" : won ? "Victory" : "Defeat") + $", turn {v.Turn} of {v.Turns}", 21, Ui.Text, Ui.SerifItalic).Centred().Shadowed());
        int fits = Math.Clamp((int)(50 * 1168 / Ui.Title.GetStringSize(title, fontSize: 50).X), 40, 50); c.Add(Kit.Label(title, fits, won || rising || shared ? tone : Ui.Text, Ui.Title, true).Centred().Shadowed()); c.Add(Kit.Gap(6));
        var says = c.Add(Kit.Label(text, 17, Ui.Text, Ui.Serif, true).Centred().Shadowed()); says.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; says.CustomMinimumSize = new(900, 0); says.AddThemeConstantOverride("line_spacing", 7); c.Add(Kit.Gap(22));

        var panel = c.Add(new PanelContainer()); panel.AddThemeStyleboxOverride("panel", Kit.Slab()); var halves = panel.Add(Kit.Row(0)); Table(halves.Add(Kit.Pad(22, 18, 22, 18)).Grow().Add(Kit.Col(0)), g); halves.Add(new ColorRect { Color = Ui.Faint }.Quiet()).Min(1); Story(halves.Add(Kit.Pad(22, 18, 22, 18)).Add(Kit.Col(10)).Min(440), g); c.Add(Kit.Gap(18));

        // The large button in the corner and the pill at the top both lead back here.
        void Aside() => g.CloseModal();
        var row = c.Add(Kit.Row(12)); row.Alignment = BoxContainer.AlignmentMode.Center;
        foreach (var b in new[] { Kit.Button("Look at the map", Aside, tip: "Look at the map\nNothing is hidden any more: every garrison and the whole Rising are open to see.\nEsc"), g.Guide != null ? Kit.Button("What you have learned", () => LessonDialog.Finish(g), look: Look.Primary) : Kit.Button("New match", () => g.Main.ShowMenu(true), look: Look.Primary), Kit.Button("Main menu", () => g.Main.ShowMenu()) }) row.Add(b).Min(200, 48);
        c.Add(new Keys(k => { if (k == Key.Escape) { Aside(); return true; } return false; })); Ui.Accent = mine;
    }

    /// <summary>Headline and text. When several people share the screen nobody is "you".</summary>
    static (string Title, string Text) Words(PlayerView v, string winner, bool won, bool shared)
    {
        bool mars = v.Map == MapSize.Mars; string fallen = v.Me.Alive || shared && v.Rivals.Any(r => r.Human && r.Alive) ? "" : shared ? " No House of this table lived to see it." : $" Your own House {Fell(v, v.Seat)} and did not live to see it.";
        return v.Outcome switch
        {
            Outcome.Claim when won && !shared => ("The seat is yours", mars ? "You held Agea against everyone who came for it. The Senate sends the seal of the ArchGovernor by the next ship, and in the great hall nobody sits down before you do." : "You held the Citadel against everyone who came for it. The Society has a new Sovereign, and this morning every world is learning your name."),
            Outcome.Claim => ($"{winner} takes the seat", $"They said it aloud, and then they held on until it was true. {(mars ? "Mars has a new ArchGovernor" : "The Society has a new Sovereign")}." + (fallen != "" ? fallen : shared ? "" : " You will be expected to kneel, and to look as if you meant it.")),
            Outcome.Conquest when won && !shared => ("No one is left to object", $"The last rival banner has come down. What remains is a very long table, set for one, and an open road to {v.Prize}."),
            Outcome.Conquest => ($"{winner} stands alone", "Every other banner has come down. The history of these years will be short, and they will write it." + fallen),
            Outcome.Standing when won && !shared => ("First among the Houses", "The Senate would wait no longer. It weighed land, names and loyalty, and it chose you. Smile. They will all want to be thanked."),
            Outcome.Standing => ($"The Senate names {winner}", "It would wait no longer. It weighed land, names and loyalty, and made its choice." + (fallen != "" ? fallen : shared ? "" : " The others may applaud. It is noted who does it slowly.")),
            _ => ("The chains are broken", (mars ? "Mars belongs to the people who dug it." : "World after world belongs to the people who built it.") + $" There will be no {(mars ? "ArchGovernor" : "Sovereign")} this year. Down in the tunnels they are singing the forbidden song, and nobody is left to forbid it."),
        };
    }

    /// <summary>When a House lost its last province. An early save may not know.</summary>
    static string Fell(PlayerView v, int seat) => v.History.LastOrDefault(c => c.Held[seat] > 0) is { } last ? $"fell in turn {last.Turn}" : "fell";

    static void Table(VBoxContainer c, GameScreen g)
    {
        var v = g.V; bool shared = v.Rivals.Any(r => r.Human);
        var rows = v.Rivals.Select(r => new Row(r.Seat, r.Id, r.Human, r.Alive, r.Standing, r.Regions, r.Worlds.Count, v.Scores.ElementAtOrDefault(r.Seat))).Append(new(v.Seat, v.Me.Id, true, v.Me.Alive, v.Me.Standing, v.Mine.Count(), v.Me.Worlds.Count, v.Scores.ElementAtOrDefault(v.Seat)))
            .OrderByDescending(r => r.Seat == v.Winner).ThenByDescending(r => r.Score).ThenByDescending(r => r.Alive).ToList();
        bool many = v.Worlds.Count() > 1; Label Number(Container to, string text, int size, Color color, Font font, int wide = 84) { var l = to.Add(Kit.Label(text, size, color, font)).Quiet().Min(wide); l.HorizontalAlignment = HorizontalAlignment.Right; return l; }
        c.Add(Kit.Heading("The Houses", "")); var head = c.Add(Kit.Pad(12, 6, 14, 6)).Add(Kit.Row(0)); head.Add(Kit.Label("House", 14, Ui.Dim, Ui.Cond)).Grow(); foreach (var h in many ? new[] { "Provinces", "Worlds", "Standing", "Score" } : ["Provinces", "Standing", "Score"]) Number(head, h, 14, Ui.Dim, Ui.Cond);
        int place = 0, crest = rows.Count > 4 ? 38 : 50;   // few Houses get larger rows, so that the table is as high as the chart beside it
        foreach (var r in rows)
        {
            c.Add(Kit.Rule()); bool first = r.Seat == v.Winner; var box = c.Add(new RichBox()); box.TooltipText = $"House {Lore.Of(r.Id).Name}\n{Lore.Of(r.Id).Words}." + (r.Alive ? "" : $"\nIt {Fell(v, r.Seat)}.") + (r.Worlds > 0 ? $"\nHeld {(r.Worlds == 1 ? "a whole world" : r.Worlds + " whole worlds")} at the end." : "") + "\nThe score counts provinces, whole worlds, the seat, standing, loyal Colors and reforms.";
            var card = box.Add(new PanelContainer().Quiet()); var s = Ui.Box(first ? new Color(Ui.Ink(r.Id), .13f) : Colors.Transparent, 5); s.ContentMarginLeft = 12; s.ContentMarginRight = 14; if (first) { s.BorderColor = Ui.Ink(r.Id); s.BorderWidthLeft = 3; s.ContentMarginLeft = 12; } card.AddThemeStyleboxOverride("panel", s);
            var row = card.Add(Kit.Row(0).Quiet()); var ink = r.Alive ? Ui.Text : Ui.Mute; row.Add(Kit.Label(HowToPage.Numerals[place++], 13, r.Alive ? Ui.Dim : Ui.Mute, Ui.Head)).Quiet().Min(28); var sign = row.Add(Kit.Badge(r.Id, crest)); if (!r.Alive) sign.Modulate = new(.5f, .5f, .54f); row.Add(new Control().Quiet()).Min(12);
            var name = row.Add(Kit.Row(9).Quiet()).Grow(); name.Add(Kit.Label(Lore.Of(r.Id).Name, 17, ink, Ui.Head)).Quiet(); string note = shared && r.Human ? "at this table" : !r.Alive ? "fallen" : r.Seat == v.Seat && !shared ? "you" : ""; if (v.Regions[v.Throne].Owner == r.Seat) note += note == "" ? "in the seat" : ", in the seat"; if (note != "") name.Add(Kit.Label(note, 15, Ui.Dim)).Quiet();
            Number(row, r.Alive ? $"{r.Provinces}" : "0", 19, ink, Ui.CondSemi); if (many) Number(row, $"{r.Worlds}", 19, r.Worlds > 0 ? ink : Ui.Mute, Ui.CondSemi); Number(row, r.Alive ? Hud.Points(r.Standing) : "0", 19, ink, Ui.CondSemi); Number(row, $"{r.Score:0}", 23, ink, Ui.CondBold);
        }
        c.Add(Kit.Rule());
        c.Add(Kit.Pad(12, 4, 0, 0)).Add(Kit.Label((v.Winner >= 0 && rows[0].Score < rows.Max(r => r.Score) ? "The seat decided this match, not the score. " : "") + "The score also counts the seat, loyal Colors and reforms.", 15, Ui.Dim, wrap: true));
    }

    static void Story(VBoxContainer c, GameScreen g)
    {
        var v = g.V; bool told = v.History.Count > 3; c.Add(Kit.Heading(told ? "Provinces, turn by turn" : "How the provinces ended"));
        if (told) c.Add(new Course(g)).Grow(true, true).Min(0, 216);
        // Without a history, as in an early save, show who held what at the end.
        var parts = Enumerable.Range(0, v.Rivals.Count + 1).Select(s => (Name: g.HouseName(s), Tint: Ui.Ink(g.HouseOf(s)), N: v.Regions.Count(r => r.Owner == s))).OrderByDescending(p => p.N)
            .Append((Name: "Minor Houses", Tint: Ui.Neutral, N: v.Regions.Count(r => r.Owner == Region.Minor))).Append((Name: "The Rising", Tint: Ui.RebelRed.Lightened(.15f), N: v.RebelRegions)).Where(p => p.N > 0).ToList();
        var bar = c.Add(Kit.Row(2)).Min(0, told ? 10 : 30);
        foreach (var p in parts)
        {
            var part = bar.Add(new RichBox()).Grow(); part.SizeFlagsStretchRatio = p.N; part.TooltipText = $"{p.Name}\n{p.N} of {v.Regions.Count} provinces at the end."; part.Add(new ColorRect { Color = p.Tint }.Quiet());
            if (!told && p.N * 12 >= v.Regions.Count) part.Add(Kit.Label($"{p.N}", 17, Ui.Onyx, Ui.CondBold).Centred()).Quiet();
        }
        if (told) return;
        var legend = c.Add(Kit.Flow(16)); foreach (var p in parts) { var x = legend.Add(Kit.Row(6)); x.Add(new ColorRect { Color = p.Tint }.Quiet()).Min(12, 12).Mid(); x.Add(Kit.Label(p.Name, 15, Ui.Dim)); }
    }
}

/// <summary>A line for each House and one for the Rising: provinces held, turn by turn.</summary>
public partial class Course : Control
{
    const float Right = 34, Low = 22, Left = 24;
    readonly GameScreen? game; int at = -1;
    public Course() { }
    public Course(GameScreen g) { game = g; MouseFilter = MouseFilterEnum.Stop; TextureFilter = TextureFilterEnum.LinearWithMipmaps; MouseExited += () => { at = -1; QueueRedraw(); }; }

    IReadOnlyList<Census> Past => game!.V.History;
    (string Name, Color Tint, Texture2D Icon) Who(int s) => s < Past[0].Held.Length - 1 ? (game!.HouseName(s), Ui.Ink(game.HouseOf(s)), Ui.Small(game.HouseOf(s))) : ("The Rising", Ui.RebelRed.Lightened(.15f), Ui.Icon("rising"));
    /// <summary>Turns can be missing: once the last human House has fallen, the others play on without the screen.</summary>
    float X(int i) => Left + (Size.X - Left - Right) * (When(i) - Past[0].Turn) / Math.Max(1, When(Past.Count - 1) - Past[0].Turn);
    /// <summary>Each entry counts the start of its turn. The one after the last turn has the same number, and stands one step further.</summary>
    int When(int i) => Past[i].Turn + (Last(i) ? 1 : 0);
    bool Last(int i) => i > 0 && Past[i].Turn == Past[i - 1].Turn;

    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseMotion m) { int now = Enumerable.Range(0, Past.Count).MinBy(i => Math.Abs(X(i) - m.Position.X)); if (now != at) { at = now; QueueRedraw(); } } }
    public override string _GetTooltip(Vector2 p) => at < 0 ? "" : (Last(at) ? "At the end" : $"Turn {Past[at].Turn}") + "\n" + string.Join('\n', Past[at].Held.Select((n, s) => (n, s)).Where(x => x.n > 0).OrderByDescending(x => x.n).Select(x => $"{Who(x.s).Name}: {x.n}"));
    public override GodotObject _MakeCustomTooltip(string text) => RichTip.Make(text);

    public override void _Draw()
    {
        int seats = Past[0].Held.Length, top = Math.Max(4, Past.Max(p => p.Held.Max())), step = top <= 6 ? 2 : top <= 15 ? 5 : 10; top = (top + step - 1) / step * step; float deep = Size.Y - Low; float Y(double n) => 6 + (deep - 6) * (1 - (float)n / top);
        for (int n = 0; n <= top; n += step) { DrawLine(new(Left, Y(n)), new(Size.X - Right, Y(n)), Ui.Faint, Ui.Hair); DrawString(Ui.Cond, new(0, Y(n) + 5), $"{n}", HorizontalAlignment.Right, Left - 8, 14, Ui.Dim); }
        DrawString(Ui.Cond, new(Left, Size.Y - 3), $"Turn {Past[0].Turn}", HorizontalAlignment.Left, -1, 14, Ui.Dim); DrawString(Ui.Cond, new(Size.X - Right - 100, Size.Y - 3), $"Turn {Past[^1].Turn}", HorizontalAlignment.Right, 100, 14, Ui.Dim);
        if (at >= 0) DrawLine(new(X(at), 6), new(X(at), deep), new(Ui.Dim, .5f), Ui.Hair);
        // The winner's line lies on top.
        var order = Enumerable.Range(0, seats).OrderBy(s => s == game!.V.Winner || game.V.Winner < 0 && s == seats - 1).ToList(); var ends = new List<(int Seat, float Y)>();
        foreach (int s in order)
        {
            if (Past.All(p => p.Held[s] == 0)) continue; bool winner = s == order[^1]; var tint = Who(s).Tint;
            DrawPolyline([.. Past.Select((p, i) => new Vector2(X(i), Y(p.Held[s])))], winner ? tint : new(tint, .85f), winner ? 3.5f : 2, true); ends.Add((s, Y(Past[^1].Held[s])));
            if (at >= 0) { DrawCircle(new(X(at), Y(Past[at].Held[s])), 6, Ui.Onyx, true, -1, true); DrawCircle(new(X(at), Y(Past[at].Held[s])), 4, tint, true, -1, true); }
        }
        // Emblems name the lines at their ends. They push each other apart where lines end close together.
        const float Gap = 23; ends = [.. ends.OrderBy(e => e.Y)]; for (int i = 1; i < ends.Count; i++) ends[i] = (ends[i].Seat, Math.Max(ends[i].Y, ends[i - 1].Y + Gap));
        float over = ends.Count > 0 ? Math.Max(0, ends[^1].Y - deep) : 0; for (int i = ends.Count - 1; i >= 0 && over > 0; i--) ends[i] = (ends[i].Seat, Math.Min(ends[i].Y, deep - (ends.Count - 1 - i) * Gap));
        foreach (var (s, y) in ends) { var (_, tint, icon) = Who(s); DrawTextureRect(icon, new Rect2(Size.X - Right + 10, y - 10, 20, 20), false, tint); }
    }
}
