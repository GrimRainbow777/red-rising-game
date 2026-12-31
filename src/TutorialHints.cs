using Godot;
using RedRising.Rules;
using Caste = RedRising.Rules.Color;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Festus's notes in the first real match: one short line when something is seen for the first time. A note never stops anything, comes one at a time, and is never repeated.
/// They end with the first match, or when somebody switches them off in the menu.
/// </summary>
public partial class Hints : Control
{
    sealed record Note(string Key, Func<GameScreen, bool> When, string Text);
    static readonly Note[] notes =
    [
        new("begin", g => g.V.Turn == 1 && g.Orders.Count == 0, "If you do not know where to begin, look at the line below me. A click on it leads you to what matters most."),
        // What can end the match comes before everything that merely helps.
        new("claimant", g => g.V.Rivals.Any(r => r.Claiming), "A rival has claimed the seat. Take the province it was claimed from, or enough of their land, or this match ends without you."),
        new("war", g => g.V.Rivals.Any(r => r.Relation == Relation.War), "You are at war, dominus. Put legions and a fort next to their border, and remember that you can always offer a truce."),
        new("neighbor", g => g.Selected >= 0 && g.V.Regions[g.Selected].Owner == Region.Minor && g.V.Borders(g.Selected), "Two tabs, two ways: “Attack” is quick, and “Win over” is polite. Where rebels rule, a third one is called “Parley”."),
        new("lanes", g => g.V.Turn > 1 && g.V.Worlds.Count() > 1, "The other worlds are open to you. Fleets follow the dotted lanes between them, and they burn helium-3 on the way."),
        new("empty", g => g.V.Turn > 1 && g.V.Mine.Any(r => r.Troops == 0), "A province without legions is easy to take, dominus. Leave at least one in each."),
        new("throne", g => g.Selected == g.V.Throne && !g.V.IsMine(g.V.Throne) && g.V.Regions[g.V.Throne].Forts > 0, "The seat can only be claimed from here. The walls are high, so bring legions from more than one side."),
        new("hc", g => g.V.Turn > 1, "The small screen beside End turn is the HC. A click on it opens the whole broadcast, and for a price it says what you want to hear."),
        new("citadel", g => g.Selected == Lore.Citadel && g.V.HomeFleet, "There is a quieter way in, dominus. Praetorians can be courted like anybody else, if your name is good enough."),
        new("triumph", g => g.V.Me.TriumphAt >= 0 && g.V.Turn <= g.V.Me.TriumphUntil && !Balance.Plain(g.V.Me.Id), "A great city has fallen to you, and its people are waiting to see who took it. The panel on the right lists it. You can ride through it in Triumph, but look at the mood of the Reds first."),
        new("phobos", g => g.V.IsMine(Lore.Phobos), "Phobos is ours, dominus, and so are its docks. You may take a toll, or close them. The second one makes no friends."),
        new("ice", g => g.V.IsMine(Lore.SouthernIce), "The clans of the ice believe that you are a god. It is a useful thing to be believed. They will fight for you as long as it lasts."),
        new("idle", g => g.V.Mine.Any(r => g.V.Me.Strikes(r.Id)), "The people of one of your provinces have put down their tools. Relief ends a strike at once, and so do boots."),
        new("docks", g => g.V.Me.DocksShut, "The docks of Phobos are closed to us. Until that changes, everything we earn on Mars is worth less."),
        new("fuel", g => g.V.Turn > 1 && Left(g) is { Helium: < 10, Credits: > 40 }, "We are low on helium-3. Click it at the top: whoever sells it to Luna also sells it to us, at twice the price."),
        new("fleet", g => g.V.Turn > 3 && g.V.Worlds.Count() > 1, "The small ship below marks the world where your fleet lies. An Iron Rain falls only there, so think ahead."),
        new("slow", g => Any(g, Obedience.Slowing), "A Color is slowing down. A favor lasts longer than a threat."),
        new("strike", g => Any(g, Obedience.Striking), "One of your Colors is on strike and does nothing at all. Settle that before you think of war."),
        new("rising", g => g.V.Mine.Any(r => r.Rising >= Balance.NoticedFrom), "The Rising is growing in one of your provinces. Relief calms it. A crackdown is faster, but the Reds will remember it."),
        new("blind", g => g.V.Turn >= 4 && g.V.Mine.All(r => r.Rising == null) && g.Orders.All(o => o.Kind != OrderKind.Informants), "You cannot see the Rising anywhere. Send informants where you have the most mines."),
        new("disloyal", g => g.V.Me.Circle.Any(p => p.Loyalty < 35 && p.GuestOf < 0), "One of your inner circle is counting the silver. Reward them, or give them the office they want."),
        new("rich", g => g.V.Turn >= 3 && Left(g).Credits > 90, "The vaults are full, dominus, and gold does not grow in the dark. A mine or a market pays you back every turn."),
        new("lancer", g => g.V.Me.Lancer != null, "Somebody brilliant is waiting in your hall without an office. Click Circle at the top. People like that do not wait for long."),
        new("rumor", g => g.V.BaseStands && g.V.Rumor >= 1, "They whisper about a hidden place under Mars where the frightened go. Every cruelty sends it more people, so be careful whom you frighten."),
        new("reforms", g => Left(g).Influence > 45 && g.V.Me.Reforms.Count == 0 && g.Orders.All(o => o.Kind != OrderKind.Reform), "You have influence to spare. A reform is a law that works for you until the match ends."),
        new("cause", g => g.V.Rivals.Any(r => r.Alive && r.HasCause && r.Relation == Relation.Peace), "You have a just cause against a rival. War would cost no standing now, but the cause does not last forever."),
        new("ships", g => g.V.Worlds.Count() > 1 && g.V.Me.RainReady <= g.V.Turn && g.V.Rivals.Any(r => r.Alive && r.Relation == Relation.War && r.Orbit == g.V.Me.Orbit), "Their fleet lies over the same world as ours. Pick one of their provinces there, and choose between guns, boarding and words."),
        new("guard", g => Balance.GuardOf(g.V) is { Heir: >= 0 } guard && guard.Master == g.V.Seat, "The Praetorians guard the office, dominus, not you. They have begun to look at somebody with a better name. Raise your standing before they decide."),
        new("goal", g => g.V.Mine.Count() >= g.V.ClaimRegions - 1, "You are close, dominus. Click the line at the top, right below the number of the turn, to see what a claim still needs."),
        new("claim", g => Checker.ClaimProblem(g.V) == null && !g.V.Me.Claiming, "Everything is ready for your claim. Fill your garrisons first, because everybody will come."),
    ];
    /// <summary>What the orders of this turn have not spent yet. The numbers at the top say the same.</summary>
    static (int Command, double Credits, double Helium, double Influence) Left(GameScreen g) => Checker.Left(g.V, g.Orders);
    static bool Any(GameScreen g, Obedience o) => Enum.GetValues<Caste>().Any(c => g.V.Me.Mood(c).Obedience == o);
    const float Stay = 16; const int Wide = GameScreen.OrdersWidth, Face = 78;

    readonly GameScreen g = null!; readonly PanelContainer card = new(); double left, rest = 1.5; Note? now; (int Turn, int Orders) told;
    public Hints() { }
    public Hints(GameScreen game) { g = game; MouseFilter = MouseFilterEnum.Ignore; }
    /// <summary>Where the note lies just now. The markers of a city stand clear of it.</summary>
    public Rect2 Lies => card.Visible ? card.GetGlobalRect() : default;
    /// <summary>Notes are for one player alone. Several people at one screen can ask each other.</summary>
    public static bool Wanted(GameScreen g) => Teach.Hints && g.Match.Lesson == null && !g.V.Over && g.Match.HumanSeats.Count == 1;
    public override void _Ready() { this.Fill(); this.Add(card).Visible = false; var s = Kit.Slab(12); s.ShadowSize = 18; card.AddThemeStyleboxOverride("panel", s); }

    public override void _ExitTree() { if (IsInstanceValid(g) && IsInstanceValid(g.Map)) g.Map.Aside = default; }
    public override void _Process(double delta)
    {
        if (!IsInstanceValid(g) || g.V.Over) { card.Visible = false; if (IsInstanceValid(g) && g.V.Over) { Teach.Hints = false; QueueFree(); } return; }
        if (!Teach.Hints) { QueueFree(); return; }
        bool calm = !g.Busy && !g.Map.Playing; card.Visible = calm && left > 0; g.Map.Aside = card.Visible ? card.GetGlobalRect() : default; if (!calm) { rest = Math.Max(rest, 1.5); return; }
        // Once a new turn has begun or an order was given, an old note can be wrong.
        if (left > 0 && now != null && told != Moment) { told = Moment; if (!now.When(g)) { left = 0; rest = 1.5; card.Visible = false; } }
        if (left > 0) { if (!card.GetGlobalRect().HasPoint(GetGlobalMousePosition())) left -= delta; if (left <= 0) rest = 7; Place(); return; }
        if ((rest -= delta) > 0) return; rest = .5; var seen = Teach.Seen; if (notes.FirstOrDefault(n => !seen.Contains(n.Key) && n.When(g)) is not { } note) return;
        Teach.Seen = [.. seen, note.Key]; (now, told) = (note, Moment); Say(note.Text);
    }
#if DEBUG
    public void Show4Test(string key) { now = notes.First(n => n.Key == key); told = Moment; Say(now.Text); }
#endif
    (int, int) Moment => (g.V.Turn, g.Orders.Count);
    void Say(string text)
    {
        card.Clear(); left = Stay; var row = card.Add(Kit.Row(14)); row.Add(Steward.Portrait(Face)).SizeFlagsVertical = SizeFlags.ShrinkBegin; var col = row.Add(Kit.Col(5)); const int room = Wide - 24 - 14 - Face; col.CustomMinimumSize = new(room, 0); var head = col.Add(Kit.Row(8)); head.Add(Steward.Plate()); head.Add(Kit.Spring());
        var x = head.Add(Kit.IconButton("close", () => { left = 0; rest = 7; card.Visible = false; }, "Thank you, Festus\nYou can switch his notes off in the menu.", 30)); x.FocusMode = FocusModeEnum.None; col.Add(Kit.Ticks());
        var say = col.Add(Kit.Label(Teach.Speak(text), 15, new("e6e6e2"), Ui.Serif, true)).Min(room); say.Size = new(room, 0); say.AddThemeConstantOverride("line_spacing", 3); card.Appear(.25f); Place();
    }
    /// <summary>In the corner below the Colors, where it hides nothing of a world. Without room there it goes below what the panel on the right shows, and only then beside the Colors, where it hides the least of the globe, above a question that was put aside.</summary>
    void Place()
    {
        card.ResetSize(); var c = g.Map.Clear; var colors = g.Get<HudColors>(); float y = Math.Min(c.End.Y + 34, g.Get<HudOrders>().GetGlobalRect().Position.Y - 12) - card.Size.Y; const int air = 7; bool corner = !colors.IsVisibleInTree() || colors.GetGlobalRect().End.Y + air < y; var side = g.Get<SidePanel>().Lies;
        card.Position = corner ? new(GameScreen.Edge, y) : side.End.Y + air < y ? new(side.End.X - card.Size.X, y) : new(c.Position.X, g.Folded is { } bar ? Math.Min(y, bar.Position.Y - 10 - card.Size.Y) : y);
    }
}
