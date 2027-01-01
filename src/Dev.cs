#if DEBUG
using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// Drives the game from a text file, one command per line, for tests and screenshots. Not part of release builds.
/// menu [again] (with the drawing of the first time) | planet Mars|none (in the menu: that world alone) | match Mars|Luna|Core|System TURNS HOUSES SEED [Augustus..] | auto N (computer plays your seat) | select ID | focus ID | world Mars|none | flat on|off
/// window circle|rivals [SEAT]|reforms|news|claim | dialog help|reference|pause|end|handover|fallen [HOUSE]|decide KEY.. | save NAME | load SAVE | saves N (fills the Load page) | ending Claim|Conquest|Standing|Rising [SEAT] | print (turn and orders) | watch (what the replay of this turn shows and how long it takes, then ends it) | orders (computer fills in your orders) | give KIND REGION [FROM [AMOUNT [HOUSE]]] | fake ID [owner=-1] [troops=9] [forts=3] [rising=70] [strike=1] (changes what the map shows, not the match) | endturn [now] (waits until the other Houses have decided, or goes on at once) | close | calm (ends the replay and puts the question of this turn aside)
/// replay [KIND|Strike|Raid|Massacre|Open|Move|Theirs|War|Peace [REGION [FROM]]] (plays a made-up turn back: one happening of every kind, or a single one) | still [PICTURE] (hide the slow 3D map and show /tmp/still.png instead)
/// tie A B VALUE (what lies between two people of the circle, counted from 0) | heat SEAT SEAT VALUE (blood between two Houses) | moods GOLD SILVER COPPER BLUE GRAY RED [REBELS] | moods reach (loyalty of the Colors, provinces of the Rising, or everything that a claim needs)
/// fast [SCALE|off] (3D without smoothing at a part of the size, for quicker tests) | soft [full] (first line only: unpacks the pictures of the map, many times faster without a graphics card. Without "full" the largest ones lose half their size) | stats LABEL (prints the draw calls) | pick (checks that every province can be clicked)
/// new Mars|Luna|Core|System LIMIT HOUSES HUMANS SEED [Augustus..] (a match from its first turn, with friends who share the screen) | play N [fallen] (the computer plays N turns for every person, handovers included, or until one of them has fallen)
/// level Peerless (how the computer plays in every match that "match" and "new" begin after this) | rivals TURNS SECONDS [free] (ends turns that long after they began, and prints how long the other Houses kept the player waiting and what their thinking did to the frames; "free" without a limit of 60 a second) | cores N (the game and the thinking get only the first N threads of the processor)
/// late [House] [claim] [docks] (a long match on all worlds in which everything happens at once: truces with guests, captured ships, lancers, Obsidians, a Triumph, the Guard, the screens; with "docks" an enemy has closed those of Phobos)
/// trouble LIMIT (a match with a strike, closed docks and a war) | crown [guard|claim] (a Triumph, the docks, the screens, the Praetorians) | time COMMAND.. (how long a command and the frame after it take) | cost (what part of the work each part of the picture is) | bench [N] (how long each panel and window takes to build) | mem LABEL (nodes, resources, memory) | ready (presses Ready on the handover screen, and Continue when somebody has fallen)
/// faces N (a sheet of portraits: 0 Houses, 1 Colors, 2 large ones) | screens ID [MOOD] [ANGER] [rebels] [war] (all slides of the news screens of a city)
/// city ID (opens the city view) | city view AZ DOWN AWAY [RIGHT AHEAD] (degrees from the first view, meters, parts of its radius) | city hour H | city weather Rain | city stop N (another place of the same city) | city to MODEL N AWAY DOWN [AZ] (looks at the front of one model) | city hide|show CityLife|CityField|CityState|Mesh | city off | city meet|ask COLOR|any [N] (puts the pointer on the nth nearest person, or clicks there) | city shaders (reads them again) | city people (counts them) | city wait (until it is there) | city freeze [PICTURE] | city still PICTURE | city thaw (one picture of the city that costs nothing to draw) | city check (looks for people in walls, water or air) | city lanes (lists the great avenues and the gates) | city forms (lists kinds of things that CityWarm does not prepare) | city tell NAME VALUE (to all materials) | city state forts=3 mines=2 markets=1 troops=5 mood=2 anger=.8 rebels=1 sites=3 recruits=2 war=1 (0 battle, 1 Iron Rain, 2 uprising)
/// fleets [duel] (a match on the Solar System in which the fleets of two Houses at war lie over Mars, a third one over Luna, with captured ships and a lancer in waiting; with "duel" somebody has just been called out, and "oath" lets somebody kneel)
/// truth N (plays N turns and prints where the top bar promised another number than came) | quiet N [edge [SEED]] (the same for goods, Colors, people and the Rising, on turns without surprises; with "edge" every Color starts each turn near 0 or 100, and the orders are random ones that move them) | repeat N COMMAND.. | tour (opens every window once)
/// counsel (prints what the Politico says now: the card, the line above the orders, the council and every open matter) | counsel open | counsel card | counsel memory [WORD] (prints what they remember, or first puts something into it) | counsel check (saves and loads that memory, and opens saves without one or with a broken one) | alert KIND (the card brings up an open matter, such as WarOnUs or LandWeak, whatever was said before) | politico Always|Urgent|Asked (when they speak up) | notes on|off (Festus)
/// advice long|off (makes every sentence of the Politico as long as the longest that there may be) | faith N N N (loyalty of Imperator, Politico and Heir, -1 for an empty chair)
/// film PATH.png PICTURES EVERY [ACROSS] (one sheet with a picture of every so many frames)
/// quality Low|Medium|High | blind [off] (draws nothing at all, for tests of the camera; best with --fixed-fps)
/// fly World|none|ID (with the whole flight, or down to a city) | track FILE|off (writes the camera of every frame) | wheel NOTCHES [EVERY] (at the pointer) | drag X Y X2 Y2 FRAMES [Right] | double X Y | hold KEY FRAMES | leave (rises from the city) | under X Y (the ground below a point) | look LAT LON ZOOM (turns the globe at once) | bare (hides the panels) | texts [tips] (prints every text on the screen)
/// burn NAME (what a frame costs without a graphics card, to compare shaders) | adds (what it costs to put 400 nodes on the screen) | jank SECONDS (the longest frames of that time, and how many pipelines the graphics card had to learn) | follow FILE (runs every line that is added to the file, to play by hand from outside) | size W H | click X Y | press TEXT (a real click on the button with that text or tooltip) | tap ID (a real click on a province) | hover TEXT (rests the pointer on the control with that text or tooltip) | say (the match in one line) | move X Y | key NAME | type TEXT | wait FRAMES | settle | shot PATH.png | quit
/// shoot | reel | city eye, light, sky, set .. (pictures for the news without any interface: see Footage4Test and tools/footage/takes.py)
/// </summary>
public partial class Dev : Node
{
    public Main Main = null!; public string File = "";
    Vector2 pointer; GameScreen? G => Main.Screen as GameScreen;
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    public override async void _Ready()
    {
        Settings.Frames4Test = Godot.Engine.MaxFps = 60; await Frames(1);
        foreach (var line in System.IO.File.ReadAllLines(File)) await Run(line);
    }
    void Counsel4Test(string[] a)
    {
        var g = G!; if (a[0] == "alert") { if (g.Card.Say4Test(Enum.Parse<Matter>(a[1])) is { } none) GD.PushError("alert: " + none); return; }
        if (a.Length > 1 && a[1] == "open") { g.Politico.Council(); return; }
        if (a.Length > 1 && a[1] == "memory") { var m = g.Match.Memory(g.Seat); if (a.Length > 2) { m.Said[a[2]] = (g.V.Turn, Weight.Warning, double.NaN); m.Said["and " + a[2]] = (g.V.Turn - 1, Weight.Critical, .25); m.Spoke = g.V.Turn; } GD.Print($"counsel: seat {g.Seat}, spoke on turn {m.Spoke}, said {string.Join(", ", m.Said.Select(x => $"[{x.Key}] on turn {x.Value.Turn} as {x.Value.Weight} at {x.Value.Chance:0.00}"))}"); return; }
        if (a.Length > 1 && a[1] == "check")
        {
            const string save = "counsel check", file = $"user://saves/{save}.json", tail = ",\"Counsel\":"; var m = g.Match.Memory(g.Seat); (m.Spoke, m.Said["LandWeak"], m.Said["Rising -1 3 -1"]) = (7, (7, Weight.Warning, .625), (5, Weight.Critical, double.NaN)); string? no = g.Match.SaveAs(save); string whole = Godot.FileAccess.GetFileAsString(file), match = whole[..whole.LastIndexOf(tail)];
            string Again(string? text) { if (text != null) using (var f = Godot.FileAccess.Open(file, Godot.FileAccess.ModeFlags.Write)) f.StoreString(text); try { var x = LocalMatch.Load(save); var n = x.Memory(g.Seat); return x.View(g.Seat).Turn != g.V.Turn ? "another match" : n.Said.Count == 0 && n.Spoke < 0 ? "empty" : n.Spoke == m.Spoke && n.Said.Count == m.Said.Count && n.Said.All(s => m.Said[s.Key].Equals(s.Value)) ? "the same" : "changed"; } catch (Exception e) { return e.Message; } }
            (string What, string Is, string Should)[] results = [("saved and loaded", Again(null), "the same"), ("without a memory", Again(match + "}"), "empty"), ("with a list instead", Again($"{match}{tail}[1,2]}}"), "empty"), ("with nothing in it", Again($"{match}{tail}{{\"{g.Seat}\":{{\"Said\":null}}}}}}"), "empty")]; LocalMatch.Delete(save);
            GD.Print($"counsel check: {(no == null && results.All(r => r.Is == r.Should) ? "good" : "BAD")}{(no == null ? "" : ", " + no)}, {string.Join(", ", results.Select(r => $"{r.What}: {r.Is}"))}"); return;
        }
        var p = g.Politico; var c = p.Hold(); string Of(Proposal x) => $"{x.Text} | {x.Why} | {string.Join(", ", x.Orders.Select(g.Describe))}{(double.IsNaN(x.After) ? "" : $" | {x.Before:0.00} to {x.After:0.00}")}{(g.Hurdle(x) is { } no ? $" | cannot: {no}" : "")}"; GD.Print($"counsel: turn {g.V.Turn}, seat {g.Seat}, {c.Voice}, {p.Name}, card {(g.Card.Speaks ? "on the screen" : p.Card() is { } card ? "to come: " + card.Title : "none")}, line {(p.Line is var (f, see) && f != null ? Of(f) : see != null ? "about: " + see.Title : "none")}"); if (a.Length > 1) return;
        GD.Print("  opening: ", c.Opening); foreach (var (topic, text, w) in c.Points) GD.Print($"  {topic} ({w}): {text}"); foreach (var (seat, text, w) in c.Rivals) GD.Print($"  {g.HouseName(seat)} ({w}): {text}"); foreach (var x in c.Proposals) GD.Print("  do: ", Of(x)); foreach (var x in c.Alerts) { GD.Print($"  {x.Weight}{(x.Handled ? ", handled" : "")} [{x.Key}] {x.Title}: {x.Text}"); foreach (var y in x.Answers) GD.Print("    or: ", Of(y)); }
    }
    async Task Run(string line)
    {
        var a = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0 || a[0][0] == '#') return; GD.Print("> ", line);
        try { await Do(a); } catch (Exception e) { GD.PushError(e.ToString()); }
    }
    static List<IReadOnlyList<Order>> All(RedRising.Rules.Engine e) => e.S.Houses.Select(h => (IReadOnlyList<Order>)(h.Alive ? Ai.Decide(e.View(h.Seat), e.S.Config.Seed) : [])).ToList();
    /// <summary>Happenings that end in the state on the screen, so that whoever owns a province now took it from somebody in this story.</summary>
    void Replay(string[] a)
    {
        var v = G!.V; int me = v.Seat, foe = v.Rivals.First(r => r.Alive).Seat; int Of(int seat, bool moon = false) => v.Regions.FirstOrDefault(r => r.Owner == seat && Lore.Regions[r.Id].Satellite == moon)?.Id ?? v.Throne; string Name(int seat, int region = 0) => seat switch { Region.Minor => Lore.Holder(region), Region.Rebels => "the Rising", _ => G.HouseName(seat) };
        Happening Make(HappeningKind k, int region)
        {
            int owner = v.Regions[region].Owner, other = owner == me ? foe : me, from = a.Length > 3 && int.TryParse(a[3], out int start) ? start : v.Links(region).OrderBy(l => Lore.Crosses(l, region)).First(); string at = Lore.Regions[region].Name; bool won = owner >= 0, held = owner == Region.Rebels;
            return k switch
            {
                HappeningKind.Battle => new(v.Turn, k, region, from, won ? owner : me, won ? other : owner, won, $"Battle at {at}: {Name(won ? owner : me)} attacks from {Lore.Regions[from].Name} and {(won ? "takes it from" : "is thrown back by")} {Name(won ? other : owner, region)}."),
                HappeningKind.IronRain => new(v.Turn, k, region, from, won ? owner : me, won ? other : owner, won, $"An Iron Rain from {Lore.Regions[from].Name} falls on {at}: {Name(won ? owner : me)} {(won ? "takes it from" : "is thrown back by")} {Name(won ? other : owner, region)}."),
                HappeningKind.Uprising => new(v.Turn, k, region, -1, Region.Rebels, held ? me : owner, held, held ? $"{at} rises. The garrison is overrun and the mines fly a rebel banner." : $"An uprising in {at} is put down."),
                HappeningKind.Joined => new(v.Turn, k, region, -1, won ? owner : me, Region.Minor, true, $"{Lore.Holder(region)}, the minor House that holds {at}, kneels to {Name(won ? owner : me)}."),
                HappeningKind.Claimed => new(v.Turn, k, v.Throne, -1, foe, -1, true, $"{Name(foe)} claims the Sovereign's seat. It will be theirs in 4 turns unless someone stops it. Every truce with them is void."),
                HappeningKind.Duel => new(v.Turn, k, -1, -1, me, foe, true, "Calista au Severan kills Corvin au Drance in a duel. The end was quick.") { Detail = "HLB LLH 101 death" }, HappeningKind.Betrayal => new(v.Turn, k, -1, -1, foe, me, true, "Septimus, an Imperator of " + Name(me) + ", has sold the fleet's codes to " + Name(foe) + "."),
                HappeningKind.WarDeclared => new(v.Turn, k, -1, -1, foe, me, true, $"{Name(foe)} has declared war on {Name(me)}."), HappeningKind.Truce => new(v.Turn, k, -1, -1, me, foe, true, $"{Name(me)} and {Name(foe)} agree to a truce until turn {v.Turn + 5}."),
                HappeningKind.Fleet => new(v.Turn, k, v.On(World.Mars).First().Id, v.On(v.Worlds.Last()).First().Id, foe, me, true, $"The fleet of {Name(foe)} beats the ships of {Name(me)} over Mars and holds the sky there."), HappeningKind.Base => new(v.Turn, k, region, -1, me, Region.Rebels, true, $"{Name(me)} storms the hidden base of the Rising {Lore.Where(region)} and burns it out."), HappeningKind.Docks => new(v.Turn, k, Lore.Phobos, -1, foe, me, false, $"{Name(foe)} closes the docks of Phobos to the ships of {Name(me)}."),
                HappeningKind.Triumph => new(v.Turn, k, v.IsMine(region) ? region : Of(me), -1, me, -1, true, $"{Name(me)} rides through the city in Triumph. Its people will talk about this day for years.") { Detail = "chains" }, HappeningKind.Praetorians => new(v.Turn, k, v.Throne, -1, me, foe, true, $"The Praetorians leave {Name(foe)} and follow {Name(me)}."),
                HappeningKind.Screens => new(v.Turn, k, -1, -1, me, foe, true, $"{Name(me)} bends the news about {Name(foe)}.") { Detail = "bend" }, HappeningKind.Mines => new(v.Turn, k, region, -1, foe, me, true, $"{Name(foe)} has papers about the mines of {at}. Every work crew there was cheated."), HappeningKind.Hostage => new(v.Turn, k, -1, -1, foe, me, true, $"A child of {Name(foe)} goes to {Name(me)} as a guest.") { Detail = "sent" },
                HappeningKind.Truth => new(v.Turn, k, region, -1, me, foe, true, $"{Name(me)} tells the clans of {at} the truth about their gods."), HappeningKind.Oath => new(v.Turn, k, -1, -1, me, -1, true, $"A lancer kneels before {Name(me)} and swears."),
                HappeningKind.WorldTaken => new(v.Turn, k, v.On(Lore.Regions[region].World).First().Id, -1, foe, -1, true, $"{Name(foe)} now holds every province of {Lore.Of(Lore.Regions[region].World).InText}."), _ => new(v.Turn, k, -1, -1, -1, foe, true, $"{Name(foe)} has lost its last province and falls."),
            };
        }
        // Strike, Raid, Massacre (with "lost" at the end: in vain), Open (the docks) Move (a fleet without a fight) and Theirs (a battle between two others, which stays on the map), War and Peace (between two others) are special forms: replay Strike [REGION]
        if (a.Length > 1 && a[1] is "Strike" or "Raid" or "Massacre" or "Open" or "Move" or "Theirs" or "Peace" or "War")
        {
            int at = a.Length > 2 ? int.Parse(a[2]) : Of(me); string what = a[1]; bool fled = a.Contains("lost"); var h = what switch { "Open" => Make(HappeningKind.Docks, at) with { Success = true, Text = "The docks of Phobos are open again." }, "Move" => new(v.Turn, HappeningKind.Fleet, v.On(Lore.Regions[at].World).First().Id, v.On(v.Worlds.Last()).First().Id, me, -1, true, $"The fleet of {Name(me)} takes up its place over {Lore.Regions[at].World}."), "War" or "Peace" => new(v.Turn, what == "War" ? HappeningKind.WarDeclared : HappeningKind.Truce, -1, -1, foe, v.Rivals.Last(r => r.Alive).Seat, true, $"{Name(foe)} {(what == "War" ? "has declared war on" : "agrees to a truce with")} {Name(v.Rivals.Last(r => r.Alive).Seat)}."), "Theirs" => new(v.Turn, Lore.Regions[at].Satellite ? HappeningKind.Battle : HappeningKind.IronRain, at, at, foe, Region.Minor, !fled, $"{Name(foe)} attacks {Lore.Regions[at].Name}."), _ => new Happening(v.Turn, HappeningKind.Uprising, at, -1, Region.Rebels, v.Regions[at].Owner, !fled, $"{what} in {Lore.Regions[at].Name}.") { Mood = Enum.Parse<Uprising>(what) } };
            G.Replay([h], () => GD.Print("replay done")); return;
        }
        // KIND/DETAIL, with - for a space, shows one of the forms of a happening, "theirs" what the other House does, and "lost" at the end the one that fails: replay Base/bomb-city 7, replay Triumph/bread 4 lost, replay Fleet/board-ship
        if (a.Length > 1 && a[1].Split('/') is [var kind, var detail]) { var h = Make(Enum.Parse<HappeningKind>(kind), a.Length > 2 && int.TryParse(a[2], out int there) ? there : Of(me)) with { Detail = detail.Replace('-', ' ') }; if (h.Kind == HappeningKind.Fleet) h = h with { Attacker = me, Defender = foe, Text = $"The fleet of {Name(me)} meets the ships of {Name(foe)} over Mars." }; if (detail.StartsWith("rise") || detail == "steal") h = h with { Attacker = Region.Rebels, Defender = me }; if (a.Contains("theirs")) h = h with { Region = a.Length > 2 && int.TryParse(a[2], out int seen) ? seen : h.Region, Attacker = foe, Defender = me, Text = h.Text.Replace(Name(me), Name(foe)) }; G.Replay([h with { Success = !a.Contains("lost") }], () => GD.Print("replay done")); return; }
        var kinds = a.Length > 1 ? [Enum.Parse<HappeningKind>(a[1])] : Enum.GetValues<HappeningKind>();
        G.Replay(kinds.Select(k => Make(k, a.Length > 2 ? int.Parse(a[2]) : k is HappeningKind.IronRain or HappeningKind.WorldTaken ? Of(foe) : k == HappeningKind.Uprising ? Of(Region.Rebels) : Of(me))).ToList(), () => GD.Print("replay done"));
    }
    /// <summary>How long this thread has really worked, in milliseconds. A clock on the wall would also count what other programs do on a busy machine.</summary>
    static double Own { get { if (!OperatingSystem.IsLinux()) return System.Diagnostics.Stopwatch.GetElapsedTime(0).TotalMilliseconds; var t = new long[2]; clock_gettime(3, t); return t[0] * 1e3 + t[1] / 1e6; } }
    [System.Runtime.InteropServices.DllImport("libc")] static extern int clock_gettime(int which, [System.Runtime.InteropServices.Out] long[] time);
    void Fits(string name)
    {
        var screen = GetViewport().GetVisibleRect(); var words = new List<(Rect2 At, string Say, Control C)>(); var cards = Main.FindChildren("*", "", true, false).OfType<Popover>().Where(p => p.Visible).ToList(); int bad = 0; void Say(string what) { if (bad++ < 14) GD.Print($"fits {name}: {what}"); }
        foreach (var c in Main.FindChildren("*", "Control", true, false).OfType<Control>().Where(c => c.IsVisibleInTree() && c is Label or Button or RichTextLabel or LineEdit && !(G is { Busy: true } g && (g.Map.IsAncestorOf(c) || g.Get<HudTop>().GetParent().IsAncestorOf(c)))))
        {
            string say = c is Label l ? l.Text : c is Button b ? b.Text : c is RichTextLabel r ? r.GetParsedText() : ""; if (c is Label or RichTextLabel && say.Trim() == "") continue; if (say.Length > 40) say = say[..40]; if (say == "") say = c.TooltipText.Split('\n')[0]; say = say.Replace('\n', ' ');
            float alpha = 1; for (Node? n = c; n is Control p; n = n.GetParent()) alpha *= p.Modulate.A; if (alpha < .1f) continue;
            var at = c.GetGlobalTransformWithCanvas() * new Rect2(default, c.Size); if (cards.Any(p => !p.IsAncestorOf(c) && p.GetGlobalRect().Intersects(at))) continue; bool scrolls = false; var seen = screen;
            for (var p = c.GetParent() as Control; p != null; p = p.GetParent() as Control) { if (p is ScrollContainer) scrolls = true; if (p.ClipContents || p is ScrollContainer) seen = seen.Intersection(p.GetGlobalTransformWithCanvas() * new Rect2(default, p.Size)); }
            if (scrolls && !seen.Grow(-1).Intersects(at)) continue; if (!scrolls && !seen.Grow(1).Encloses(at)) Say($"sticks out: \"{say}\" {at} of {seen}");
            if (c is Label { TextOverrunBehavior: not TextServer.OverrunBehavior.NoTrimming } t && t.AutowrapMode == TextServer.AutowrapMode.Off && t.GetThemeFont("font").GetStringSize(t.Text, fontSize: t.GetThemeFontSize("font_size")).X > t.Size.X + 1) Say($"cut: \"{say}\" {t.Size.X:0} wide");
            if (c is Label { MaxLinesVisible: > 0 } m && m.GetLineCount() > m.MaxLinesVisible) Say($"lines cut: \"{say}\"");
            if (c is Label or RichTextLabel && (c is Label k ? k.GetGlobalTransformWithCanvas() * Ink(k) : at) is var ink && (!scrolls || ink.Intersects(seen))) words.Add((scrolls ? ink.Intersection(seen) : ink, say, c));
        }
        foreach (var s in Main.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().Where(s => s.IsVisibleInTree() && !(G is { } g && (g.Busy || g.Window != null) && g.Get<SidePanel>().IsAncestorOf(s)))) if (s.GetVScrollBar() is var bar && bar.MaxValue > bar.Page + .5) GD.Print($"fits {name}: scrolls {bar.MaxValue - bar.Page:0} of {bar.MaxValue:0}");
        for (int i = 0; i < words.Count; i++) for (int j = i + 1; j < words.Count; j++) if (words[i].At.Grow(-2).Intersects(words[j].At.Grow(-2)) && !words[i].C.IsAncestorOf(words[j].C)) Say($"over each other: \"{words[i].Say}\" {words[i].At} and \"{words[j].Say}\" {words[j].At}");
        GD.Print($"fits {name}: {words.Count} texts, {bad} problems, screen {screen.Size}, window {GetWindow().Size}");
        static Rect2 Ink(Label l) { var font = l.GetThemeFont("font"); int size = l.GetThemeFontSize("font_size"); if (l.AutowrapMode != TextServer.AutowrapMode.Off) return new(default, l.Size); float w = Math.Min(l.Size.X, font.GetStringSize(l.Text, fontSize: size).X), h = Math.Min(l.Size.Y, size * .8f); return new(l.HorizontalAlignment switch { HorizontalAlignment.Center => (l.Size.X - w) / 2, HorizontalAlignment.Right => l.Size.X - w, _ => 0 }, (l.Size.Y - h) / 2, w, h); }
    }
    /// <summary>Random orders that change the mood of the Colors, instead of whatever the computer has planned. The answers stay.</summary>
    void Edge(Random dice)
    {
        var v = G!.V; var mine = v.Mine.Select(r => r.Id).ToArray(); G.Orders.RemoveAll(o => o.Kind != OrderKind.Answer); Order[] all = [.. Enum.GetValues<RedRising.Rules.Color>().SelectMany(c => new[] { new Order(OrderKind.Favor) { Color = c }, new Order(OrderKind.Intimidate) { Color = c } }), .. dice.GetItems(mine, 4).SelectMany(r => new[] { new Order(OrderKind.Relief) { Region = r }, new Order(OrderKind.Crackdown) { Region = r } }),
            .. dice.GetItems(Lore.Reforms, 4).Select(r => new Order(OrderKind.Reform) { Key = r.Key }), .. new[] { Balance.Buy, Balance.Black, Balance.Bend }.Select(k => new Order(OrderKind.Screens) { Key = k }), .. Enum.GetValues<DockRule>().Select(d => new Order(OrderKind.Docks) { Choice = (int)d }), .. Enum.GetValues<Quota>().Select(q => new Order(OrderKind.SetQuota) { Quota = q })];
        dice.Shuffle(all); foreach (var o in all) if (G.Why(o) == null && !G.Orders.Any(x => x.Kind == o.Kind && o.Kind is OrderKind.SetQuota or OrderKind.Docks or OrderKind.Screens)) G.Give(o);
    }
    /// <summary>Ends the turn, and waits until the other Houses have decided.</summary>
    async Task End() { var g = G!; g.EndTurn(); while (IsInstanceValid(g) && g.Deciding) await Frames(1); }
    Difficulty skill = Difficulty.Fair;
    async Task Do(string[] a)
    {
        switch (a[0])
        {
            case "menu": if (a.Length > 1) MenuSky.Again4Test(); Main.ShowMenu(); break;
            case "planet": { var m = (MenuScreen)Main.Screen!; foreach (var c in m.GetChildren().OfType<Control>().Where(c => c != m.Map)) c.Visible = false; m.Map.Clear = new(default, m.Size); m.Map.ShowWorld(a[1] == "none" ? null : Enum.Parse<World>(a[1]), true); break; }
            case "match":
            {
                var map = Enum.Parse<MapSize>(a[1]); int turns = int.Parse(a[2]), n = int.Parse(a[3]); ulong seed = ulong.Parse(a[4]); var me = a.Length > 5 ? Enum.Parse<HouseId>(a[5]) : HouseId.Augustus;
                var seats = Enum.GetValues<HouseId>().Where(h => h != me).Take(n - 1).Select(h => new Seat(h, false)).Prepend(new Seat(me, true)).ToList();
                var e = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = map, Seed = seed, Turns = Math.Max(40, turns * 2), Difficulty = skill, Seats = seats }); for (int t = 0; t < turns && !e.S.Over; t++) e.Resolve(All(e)); Main.Start(new LocalMatch(e)); break;
            }
            case "new":
            {
                int n = int.Parse(a[3]), people = int.Parse(a[4]); var me = a.Length > 6 ? Enum.Parse<HouseId>(a[6]) : HouseId.Augustus;
                Main.Start(LocalMatch.New(new MatchConfig { Map = Enum.Parse<MapSize>(a[1]), Turns = int.Parse(a[2]), Seed = ulong.Parse(a[5]), Difficulty = skill, Seats = [.. Enum.GetValues<HouseId>().OrderBy(h => h != me).Take(n).Select((h, i) => new Seat(h, i < people))] })); break;
            }
            // trouble LIMIT: a match with a strike at home, closed docks, a war and a fleet that is ready
            case "trouble":
            {
                var e = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = MapSize.System, Turns = int.Parse(a[1]), Seed = 5, HomeStarts = true, Seats = [new(HouseId.Augustus, true), new(HouseId.Bellona, false), new(HouseId.Lune, false)] }); var s = e.S; var h = s.Houses[0];
                s.Regions[Lore.Hellas].StrikeEnds = 3; s.Regions[Lore.Phobos].Owner = 1; h.Relations[1] = s.Houses[1].Relations[0] = Relation.War; h.DocksShut = true; h.Helium = 80; h.Credits = 120; h.Influence = 90; s.Regions[Lore.Argyre].Troops = 14; e.Resolve([[], [], []]); h.Relations[1] = s.Houses[1].Relations[0] = Relation.War; h.DocksShut = true; h.Decisions.Clear(); s.Regions[Lore.Argyre].Owner = 0; Main.Start(new LocalMatch(e)); break;
            }
            // realm [House] [REFUGEES]: a match on Mars with the Southern Ice, a truce with a guest on both sides, a war, and a hidden city of that size that informants have just found
            case "realm":
            {
                var me = a.Length > 1 ? Enum.Parse<HouseId>(a[1]) : HouseId.Augustus; var e = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = MapSize.Mars, Turns = 40, Seed = 5, HomeStarts = true, Seats = [new(me, true), .. new[] { HouseId.Bellona, HouseId.Lune, HouseId.Raa }.Where(x => x != me).Select(x => new Seat(x, false))] }); var s = e.S; var h = s.Houses[0];
                void Now() { h.Credits = 200; h.Helium = 120; h.Influence = 90; h.Decisions.Clear(); } void Bond(int x, Relation r) { h.Relations[x] = s.Houses[x].Relations[0] = r; h.TruceEnds[x] = s.Houses[x].TruceEnds[0] = 12; }
                foreach (int r in new[] { Lore.SouthernIce, Lore.Lykos }) (s.Regions[r].Owner, s.Regions[r].Troops) = (0, 8); s.Regions[Lore.Lykos].Mines = 2; h.Obsidians = 2; s.Refugees = a.Length > 2 ? float.Parse(a[2]) : 40; Bond(1, Relation.Truce); Bond(2, Relation.War); s.Houses[1].Circle[2].GuestOf = 0; h.Circle[1].GuestOf = 1; Now(); e.Resolve([[], [], []]); Now(); if (a.Length > 2) h.Decisions.Add(new Decision { Id = s.NextId++, Key = s.Rumor >= Balance.Town ? "refuge" : "base", Region = s.Base }); Main.Start(new LocalMatch(e)); break;
            }
            case "fleets":
            {
                var e = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = MapSize.System, Turns = 60, Seed = 5, HomeStarts = true, Seats = [new(HouseId.Augustus, true), new(HouseId.Bellona, false), new(HouseId.Lune, false)] }); var s = e.S; var (h, foe, far) = (s.Houses[0], s.Houses[1], s.Houses[2]);
                Person Nobody(string name) => new() { Id = s.NextId++, Name = name, Office = Office.Imperator, Wants = Office.Imperator, Command = 9, Cunning = 4, Blade = 6, Loyalty = 65, Sworn = true };
                for (int t = 0; t < 3; t++) e.Resolve([[], [], []]); foreach (var x in s.Houses) { x.Orbit = x == far ? World.Luna : World.Mars; x.RainReady = 0; x.Decisions.Clear(); } foreach (var x in new[] { foe, far }) h.Relations[x.Seat] = x.Relations[0] = Relation.War;
                (h.Helium, h.Credits, h.Influence, h.Prizes, foe.Prizes) = (200, 500, 200, 2, 1); foe.Lancer = Nobody($"{Lore.Strangers[0]} au {Lore.Nobodies[0]}"); var who = Nobody($"{Lore.Strangers[1]} au {Lore.Nobodies[1]}");
                if (a.Contains("oath")) h.Decisions.Add(new Decision { Id = s.NextId++, Key = "oath", Someone = who }); else h.Lancer = who;
                GD.Print("Bellona holds ", string.Join(" ", s.Regions.Where(r => r.Owner == 1).Select(r => r.Id))); if (a.Contains("duel")) h.Decisions.Add(new Decision { Id = s.NextId++, Key = "duel", FromHouse = 1 }); Main.Start(new LocalMatch(e)); break;
            }
            // crown [guard] [claim]: a match in which Agea has just been taken, Phobos is ours, and the news is worth buying. With guard the Citadel is ours too and the Praetorians look elsewhere, with claim a rival holds it and claims the seat
            case "crown":
            {
                var e = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = MapSize.Luna, Turns = 40, Seed = 5, HomeStarts = true, Seats = [new(HouseId.Augustus, true), new(HouseId.Bellona, false), new(HouseId.Lune, false)] }); var s = e.S; var h = s.Houses[0]; int turn = 12;
                s.Turn = turn; h.Helium = 80; h.Credits = 220; h.Influence = 90; foreach (int r in new[] { Lore.Agea, Lore.Phobos }) { s.Regions[r].Owner = 0; s.Regions[r].Troops = 9; } h.TriumphAt = Lore.Agea; h.TriumphUntil = turn + 5; s.RisingPublic = true; for (int i = 0; i < 6; i++) s.Regions[i].Rising = 55; s.Base = -1;
                if (a.Contains("guard") || a.Contains("claim")) { int who = a.Contains("claim") ? 1 : 0; s.Regions[Lore.Citadel].Owner = who; s.Regions[Lore.Citadel].Troops = 12; s.Houses[who].Standing = 30; s.Houses[who == 1 ? 0 : 2].Standing = 58; if (who == 1) { s.Houses[1].Claiming = true; h.Cause[1] = true; foreach (var r in s.Regions.Where(r => r.Owner == Region.Minor).Take(7)) r.Owner = 1; } else { h.Claiming = true; foreach (var r in s.Regions.Where(r => r.Owner == Region.Minor).Take(7)) r.Owner = 0; } }
                Main.Start(new LocalMatch(new(s))); break;
            }
            // moods GOLD SILVER COPPER BLUE GRAY RED [REBELS]: the loyalty of the six Colors, without any fear, and how many provinces the Rising holds in the open. moods reach: everything a claim needs
            case "tie": G!.Match.Change4Test(s => { var h = s.Houses[G.Seat]; h.Tie(h.Circle[int.Parse(a[1])].Id, h.Circle[int.Parse(a[2])].Id)!.Value = int.Parse(a[3]); }); G.Reload(); break;
            case "heat":
                G!.Match.Change4Test(s =>
                {
                    var (x, y) = (int.Parse(a[1]), int.Parse(a[2])); s.Houses[x].Feuds[y].Heat = s.Houses[y].Feuds[x].Heat = int.Parse(a[3]); (s.Houses[x].Feuds[y].Why, s.Houses[y].Feuds[x].Why) = ($"Your champion killed theirs in a duel.", $"Their champion killed yours in a duel.");
                });
                G.Reload(); break;
            case "moods":
            {
                G!.Match.Change4Test(s =>
                {
                    var h = s.Houses[G.Seat]; if (a[1] == "reach") { int throne = Lore.Throne(s.Regions.Count); s.Regions[throne].Owner = G.Seat; foreach (var r in s.Regions.Where(r => r.Owner == Region.Minor).Take(9)) r.Owner = G.Seat; h.Standing = 60; h.Mood(RedRising.Rules.Color.Gold).Loyalty = 80; return; }
                    for (int i = 0; i < 6; i++) (h.Moods[i].Loyalty, h.Moods[i].Fear) = (double.Parse(a[1 + i]), 0); if (a.Length > 7) { s.RisingPublic = true; foreach (var r in s.Regions.Where(r => r.Owner == Region.Minor).Take(int.Parse(a[7]))) r.Owner = Region.Rebels; }
                }); G.Reload(); break;
            }
            // late [House] [claim]: a long match on all worlds in which everything of version 0.5 happens at once, to see whether the panels bear it
            case "late":
            {
                var me = a.Length > 1 && Enum.TryParse<HouseId>(a[1], out var who) ? who : HouseId.Augustus; var e = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = MapSize.System, Turns = 80, Seed = 11, HomeStarts = true, Seats = [new(me, true), .. new[] { HouseId.Bellona, HouseId.Lune, HouseId.Raa, HouseId.Julii, HouseId.Telemanus }.Where(x => x != me).Take(4).Select(x => new Seat(x, false))] });
                var s = e.S; for (int t = 0; t < 30; t++) e.Resolve(All(e)); var h = s.Houses[0]; var (b, c, d) = (s.Houses[1], s.Houses[2], s.Houses[3]);
                void Give(int seat, params int[] land) { foreach (int r in land) (s.Regions[r].Owner, s.Regions[r].Troops) = (seat, 9); } void Bond(House x, Relation r) { h.Relations[x.Seat] = x.Relations[0] = r; h.TruceEnds[x.Seat] = x.TruceEnds[0] = s.Turn + 9; }
                Person Nobody(int n) => new() { Id = s.NextId++, Name = $"{Lore.Strangers[n]} au {Lore.Nobodies[n]}", Office = Office.Imperator, Wants = Office.Imperator, Command = 9, Cunning = 4, Blade = 6, Loyalty = 65, Sworn = true };
                Give(0, Lore.Agea, Lore.Phobos, Lore.SouthernIce, Lore.Lykos, Lore.Hildas); Give(1, Lore.Hellas, Lore.Syrtis, Lore.Citadel); Give(2, Lore.HighCity, Lore.Attica); s.Regions[Lore.Lykos].Mines = 3; (s.Regions[Lore.Lykos].Cruelty, s.Regions[Lore.Lykos].CrueltyEnds) = ("plague", s.Turn + 3); s.Houses[0].Cruel[Lore.Lykos] = "plague"; s.Regions[Lore.Tharsis].Troops = 12;
                Bond(b, Relation.War); Bond(c, Relation.Truce); Bond(d, Relation.Peace); d.Broken = [0]; d.Cause[0] = false; h.Cause[3] = true; foreach (var x in s.Houses) { x.Alive = true; x.Orbit = World.Mars; x.RainReady = 0; x.Decisions.Clear(); foreach (var p in x.Circle) p.GuestOf = -1; }
                c.Circle[2].GuestOf = 0; h.Circle[1].GuestOf = 2; h.Lancer = Nobody(0); b.Lancer = Nobody(1); (h.Prizes, b.Prizes, h.Obsidians, b.Obsidians) = (2, 3, 3, 2); (h.Helium, h.Credits, h.Influence, h.Standing) = (260, 500, 220, 61); (b.Screens, b.ScreensUntil, h.Screens, h.ScreensUntil) = (Balance.Buy, s.Turn + 3, Balance.Buy, s.Turn + 2);
                (h.TriumphAt, h.TriumphUntil, s.RisingPublic, s.Scepter, b.Standing) = (Lore.Agea, s.Turn + 3, true, 1, 28); (s.DockRule, s.DockMaster) = (DockRule.Toll, 0); b.Reforms = [.. Lore.Reforms.Take(4).Select(r => r.Key)]; if (a.Contains("claim")) { b.Claiming = true; b.ClaimTurns = 1; } if (a.Contains("docks")) { s.Regions[Lore.Phobos].Owner = 1; (s.DockRule, s.DockMaster) = (DockRule.Closed, 1); }
                foreach (var x in s.Houses) (x.DocksShut, x.PaysToll) = (a.Contains("docks") && x != b, !a.Contains("docks") && x != h); s.History[^1] = new(s.Turn, [.. s.Houses.Select(x => x.Seat).Append(Region.Rebels).Select(o => s.Regions.Count(r => r.Owner == o))]) { Standing = [.. s.Houses.Select(x => (int)x.Standing)] };
                h.Watched[Lore.Hellas] = s.Turn + 5; Main.Start(new LocalMatch(new(Save.Read(Save.Write(s))))); break;
            }
            case "ready": while (Main.FindChildren("*", "", true, false).OfType<Button>().FirstOrDefault(b => b.Text is "Ready" or "Continue" && b.IsVisibleInTree()) is { } b) b.EmitSignal(BaseButton.SignalName.Pressed); break;
            case "play":
            {
                var spent = new List<double>(); int end = G!.V.Turn + int.Parse(a[1]);
                while (!G!.V.Over && G.V.Turn < end)
                {
                    await Do(["ready"]); await Do(["orders"]); int turn = G.V.Turn; var w = System.Diagnostics.Stopwatch.StartNew(); await End(); if (a.Length > 2 && G.FindChildren("*", "", true, false).OfType<Button>().Any(b => b.Text == "Continue" && b.IsVisibleInTree())) return; await Do(["ready"]); if (G.V.Turn > turn || G.V.Over) spent.Add(w.Elapsed.TotalMilliseconds);
                    if (G.V.Turn > turn || G.V.Over) await Frames(1); G.Map.Skip();
                }
                if (spent.Count > 0) GD.Print($"played to turn {G.V.Turn}, over {G.V.Over} ({G.V.Outcome}), end of turn: middle {spent.Order().ElementAt(spent.Count / 2):0} ms, worst {spent.Max():0} ms"); break;
            }
            case "time": { double at = Own; await Do(a[1..]); double own = Own - at; await Frames(1); at = Own; await Frames(1); GD.Print($"time {string.Join(' ', a.Skip(1))}: {own:0.0} ms, frame after it {Own - at:0.0} ms"); break; }
            case "cost":
            {
                // Without a graphics card the processor does all the drawing, so its time tells how much work there is in the shaders.
                var me = System.Diagnostics.Process.GetCurrentProcess(); async Task<double> Cost() { await Frames(3); me.Refresh(); var was = me.TotalProcessorTime; await Frames(8); me.Refresh(); return (me.TotalProcessorTime - was).TotalMilliseconds / 8; }
                double all = await Cost(); GD.Print($"cost of everything: {all:0} ms"); var bodies = G!.Map.FindChildren("*", "", true, false).OfType<MapBody>().Where(b => b.IsVisibleInTree()).ToList(); IEnumerable<Node3D> Part(int i) => bodies.SelectMany(b => b.GetChildren().OfType<MeshInstance3D>().Where((m, k) => k == i || i == 2 && k > 2)).Where(m => m.Visible);
                async Task Without(string name, IEnumerable<Node> what) { var list = what.ToList(); void Turn(bool on) { foreach (var n in list) if (n is VisualInstance3D v) v.Layers = on ? 1u : 0; else n.Set("visible", on); } Turn(false); double left = await Cost(); Turn(true); GD.Print($"cost of {name}: {all - left:0} ms, {(all - left) / all * 100:0}%"); }
                await Without("surfaces", Part(0)); await Without("glow of the air", Part(1)); await Without("clouds and rings", Part(2)); await Without("sky and stars", G.Map.FindChildren("*", "", true, false).OfType<MapSky>()); await Without("everything on the map", G.Map.GetChildren().OfType<Control>()); await Without("panels", G.GetChildren().OfType<Control>().Where(c => c != G.Map && c is not CityStage)); await Without("little globes", [G.Get<HudWorlds>()]);
                Settings.LowGraphics = true; GD.Print($"cost with low graphics: {await Cost():0} ms"); Settings.LowGraphics = false; break;
            }
            case "bench":
            {
                int n = a.Length > 1 ? int.Parse(a[1]) : 15; var g = G!;
                // The middle and the best of n tries. The first one is told apart: it reads pictures and compiles code.
                void Take(string name, Action run) { var t = new List<double>(); long was = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < n; i++) { double at = Own; run(); t.Add(Own - at); } GD.Print($"bench {name,-14} {t.Order().ElementAt(n / 2),6:0.00} ms, best {t.Min(),6:0.00}, first {t[0],6:0.0}, {(GC.GetAllocatedBytesForCurrentThread() - was) / 1024 / n,5} KB"); }
                int turn4 = 0; double shut = 0; var land = g.V.Regions.Where(r => r.Owner == g.Seat).Select(r => r.Id).Concat(g.V.Regions.Where(r => r.Owner != g.Seat).Select(r => r.Id)).ToList();
                foreach (var p in g.FindChildren("*", "", true, false).OfType<GamePanel>().ToList()) { if (p is SidePanel side) Take("SidePanel", () => { side.Forget4Test(); side.Refresh(); }); else Take(p.GetType().Name, p.Refresh); }
                Take("map", g.Map.Refresh); Take("theme", () => g.Theme = Kit.MakeTheme()); Take("all", g.Refresh); Take("select", () => g.Select(land[turn4++ % 5])); foreach (var name in new[] { "circle", "rivals", "reforms", "news" }) { Take(name, () => _ = Do(["window", name])); g.CloseModal(); } Take("close", () => { _ = Do(["window", "circle"]); double at = Own; g.CloseWindow(); shut += Own - at; }); GD.Print($"bench closing a window {shut / n:0.00} ms"); foreach (var name in new[] { "help", "reference", "pause" }) { Take(name, () => _ = Do(["dialog", name])); g.CloseModal(); }
                break;
            }
            case "mem":
            {
                await Frames(2); GD.Print($"mem before cleaning up: {Performance.GetMonitor(Performance.Monitor.ObjectCount)} objects, engine {Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1e6:0.0} MB, process {System.Environment.WorkingSet / 1e6:0} MB, collections {GC.CollectionCount(0)} {GC.CollectionCount(1)} {GC.CollectionCount(2)}"); for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); await Frames(1); } if (Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount) > 0) PrintOrphanNodes(); double M(Performance.Monitor m) => Performance.GetMonitor(m);
                GD.Print($"mem {string.Join(' ', a.Skip(1))}: {M(Performance.Monitor.ObjectNodeCount)} nodes, {M(Performance.Monitor.ObjectOrphanNodeCount)} orphans, {M(Performance.Monitor.ObjectResourceCount)} resources, {M(Performance.Monitor.ObjectCount)} objects, engine {M(Performance.Monitor.MemoryStatic) / 1e6:0.0} MB, C# {GC.GetTotalMemory(false) / 1e6:0.0} MB, textures {M(Performance.Monitor.RenderTextureMemUsed) / 1e6:0} MB, buffers {M(Performance.Monitor.RenderBufferMemUsed) / 1e6:0} MB, process {System.Environment.WorkingSet / 1e6:0} MB"); break;
            }
            case "repeat": for (int i = 0; i < int.Parse(a[1]); i++) await Do(a[2..]); break;
            case "tour": foreach (var w in new[] { "circle", "rivals", "reforms", "news" }) { await Do(["window", w]); await Frames(1); G!.CloseWindow(); } break;
            case "auto": for (int i = 0; i < int.Parse(a[1]) && !G!.V.Over; i++) { await Do(["orders"]); await End(); await Frames(2); } break;
            case "orders": G!.CloseModal(); G.Orders.Clear(); foreach (var o in Rivals.Decide(G.V, 5, Level.Of(G.V.Difficulty) with { Deep = null })) G.Give(o); break;
            case "replay": Replay(a); break;
            case "adds": for (int k = 0; k < 6; k++)
            {
                double at = Own; var col = Kit.Col(2); if (k % 2 == 0) G!.Add(col); for (int i = 0; i < 100; i++) { var row = col.Add(Kit.Row(4)); row.Add(Kit.Icon("credits", 20)); row.Add(Kit.Label($"Line {i}", 15)).Grow(); row.Add(Kit.Label($"{i * 7}", 15, Ui.Dim, Ui.CondSemi)); } double made = Own - at; if (k % 2 == 1) G!.Add(col); double all = Own - at; at = Own; await Frames(1); double after = Own - at; at = Own; col.Free(); GD.Print($"adds {(k % 2 == 0 ? "inside" : "outside")} {made:0.0} {all:0.0} frame {after:0.0} free {Own - at:0.0}");
            } break;
            // filmwarm [MS]: what FilmWarm has done since the last time in the simple renderer, and what is still to come. Names everything that took longer than that.
            // stalls SECONDS [MS] LABEL: like jank, but it says when each frame came that held this program up for longer than that, how many pipelines were made in it, and which reel of a film ran.
            // The first number is its own work: the code, and what the engine needed to give the picture to the graphics card, with all shaders that it had to wait for. The one in brackets is the time on the wall, which also counts a card that is busy with something else.
            case "stalls":
            {
                static double Made() => new[] { Performance.Monitor.PipelineCompilationsCanvas, Performance.Monitor.PipelineCompilationsMesh, Performance.Monitor.PipelineCompilationsSurface, Performance.Monitor.PipelineCompilationsDraw, Performance.Monitor.PipelineCompilationsSpecialization }.Sum(m => Performance.GetMonitor(m)); float least = a.Length > 2 ? float.Parse(a[2]) : 45;
                var views = new HashSet<Viewport>(); void Look() { views.RemoveWhere(v => !IsInstanceValid(v)); foreach (var v in GetTree().Root.FindChildren("*", "SubViewport", true, false).OfType<Viewport>().Append(GetTree().Root)) if (views.Add(v)) RenderingServer.ViewportSetMeasureRenderTime(v.GetViewportRid(), true); }
                var w = System.Diagnostics.Stopwatch.StartNew(); double code = 0, drawn = 0; void Before() { code = w.Elapsed.TotalMilliseconds; Look(); } RenderingServer.Singleton.FramePreDraw += Before;
                var all = new List<double>(); var own = new List<double>(); var said = new System.Text.StringBuilder(); double was = 0, had = Made(), first = had; Look(); while (w.Elapsed.TotalSeconds < float.Parse(a[1]))
                {
                    await Frames(1); double now = w.Elapsed.TotalMilliseconds, made = Made(), mine = Math.Max(0, code - was); drawn = RenderingServer.GetFrameSetupTimeCpu() + views.Where(v => IsInstanceValid(v) && (v is not SubViewport x || x.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled)).Sum(v => RenderingServer.ViewportGetMeasuredRenderTimeCpu(v.GetViewportRid()));
                    all.Add(now - was); own.Add(mine + drawn); if (mine + drawn > least || now - was > least) said.Append($"\n   {was / 1000:0.00} s: {mine + drawn:0} ms (code {mine:0}, drawing {drawn:0}, wall {now - was:0}), {made - had} pipelines, {G?.Map.Reel4Test ?? "no match"}"); (was, had) = (now, made);
                }
                RenderingServer.Singleton.FramePreDraw -= Before; GD.Print($"stalls {string.Join(' ', a.Skip(3))}: {all.Count} frames, own work: median {own.Order().ElementAt(own.Count / 2):0.0}, longest {own.Max():0}, together {own.Where(x => x > least).Sum():0} ms above {least} (wall: median {all.Order().ElementAt(all.Count / 2):0}, longest {all.Max():0}, together {all.Where(x => x > least).Sum():0}), {had - first} pipelines{said}"); break;
            }
            case "filmwarm": { var all = FilmWarm.Took4Test; GD.Print($"filmwarm: {FilmWarm.Left4Test}, {all.Count} drawn in {all.Sum(x => x.Ms):0} ms{string.Concat(all.Where(x => x.Ms > (a.Length > 1 ? float.Parse(a[1]) : 40)).Select(x => $"\n   {x.Ms:0} ms: {x.What}"))}"); all.Clear(); break; }
            case "endturn": if (a.Length > 1) G!.EndTurn(); else await End(); break;
            case "level": skill = Enum.Parse<Difficulty>(a[1]); break;
            case "cores": Thinking.Cores = int.Parse(a[1]); if (OperatingSystem.IsWindows()) System.Diagnostics.Process.GetCurrentProcess().ProcessorAffinity = (nint)((1L << Thinking.Cores) - 1); break;
            case "rivals":
            {
                // The frames while the Houses think, but at least those of the first second and a half, and those after it, on the calm map, and how long the person has waited.
                static string Told(List<double> t) => t.Count == 0 ? "none" : $"{t.Count} frames, half below {t.Order().ElementAt(t.Count / 2):0.0} ms, 99% below {t.Order().ElementAt((int)(t.Count * .99)):0.0}, longest {t.Max():0.0}";
                List<double> think = [], rest = [], spent = [], ready = []; double cap = Godot.Engine.MaxFps; if (a.Contains("free")) Godot.Engine.MaxFps = 0; var pause = GC.GetTotalPauseDuration(); int gcs = GC.CollectionCount(0), turns = 0;
                for (; turns < int.Parse(a[1]) && !G!.V.Over; turns++)
                {
                    G.Map.Skip(); await Frames(1); await Do(["orders"]); var w = System.Diagnostics.Stopwatch.StartNew(); double was = 0; bool done = false;
                    while (w.Elapsed.TotalSeconds < float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture)) { await Frames(1); double now = w.Elapsed.TotalMilliseconds; (done && now > 1500 ? rest : think).Add(now - was); was = now; if (!done && G.Match.Undecided.Count <= 1) { done = true; ready.Add(now); } }
                    w.Restart(); await End(); spent.Add(w.Elapsed.TotalMilliseconds);
                }
                Godot.Engine.MaxFps = (int)cap; string Times(List<double> t) => t.Count == 0 ? "never" : $"{t.Average():0} ms (half below {t.Order().ElementAt(t.Count / 2):0}, longest {t.Max():0})";
                GD.Print($"rivals {string.Join(' ', a.Skip(1))}: {turns} turns, waited {Times(spent)}, ready after {Times(ready)}; thinking: {Told(think)}; after it: {Told(rest)}; memory: {(GC.CollectionCount(0) - gcs) / (double)turns:0.0} collections and {(GC.GetTotalPauseDuration() - pause).TotalMilliseconds / turns:0.0} ms of pauses a turn"); break;
            }
            case "give": G!.Give(new Order(Enum.Parse<OrderKind>(a[1])) { Region = int.Parse(a[2]), From = a.Length > 3 ? int.Parse(a[3]) : -1, Amount = a.Length > 4 ? int.Parse(a[4]) : 0, House = a.Length > 5 ? int.Parse(a[5]) : -1, Person = a.Length > 6 ? int.Parse(a[6]) : -1, World = G.Map.Current ?? default }); break;
            case "fake":
            {
                var all = (List<RegionView>)G!.V.Regions; int at = int.Parse(a[1]); foreach (var x in a.Skip(2)) { var (k, n) = (x.Split('=')[0], int.Parse(x.Split('=')[1])); all[at] = k switch { "owner" => all[at] with { Owner = n }, "troops" => all[at] with { Troops = n < 0 ? null : n }, "forts" => all[at] with { Forts = n }, "rising" => all[at] with { Rising = n < 0 ? null : n }, _ => all[at] with { StrikeEnds = G.V.Turn + n } }; }
                G.Refresh(); break;
            }
            case "select": G!.Select(int.Parse(a[1])); break;
            case "focus": G!.Select(int.Parse(a[1]), true); break;
            case "world": G!.Map.ShowWorld(a[1] == "none" ? null : Enum.Parse<World>(a[1]), true); break;
            case "flat": G!.Map.Flat = a[1] == "on"; G.Refresh(); break;
            case "counsel" or "alert": Counsel4Test(a); break;
            case "notes": Teach.Hints = Teach.Opening = a[1] == "on"; break;
            case "politico": Settings.Politico = Enum.Parse<Speaking>(a[1]); break;
            case "window": G!.Open(a[1] switch { "circle" => new CircleWindow(), "rivals" => new RivalsWindow(a.Length > 2 ? int.Parse(a[2]) : -1), "reforms" => new ReformsWindow(), "claim" => new ClaimWindow(), _ => new NewsWindow() }); break;
            case "dialog": switch (a[1])
            {
                case "help": Dialogs.Help(G!, true, () => { }); break;
                case "reference": Dialogs.Help(G!, false, () => { }); break;
                case "pause": Dialogs.Pause(G!); break;
                case "end": Dialogs.End(G!); break;
                case "handover": Dialogs.Handover(G!, G!.V.Rivals[0].Seat, () => GD.Print("ready")); break;
                case "fallen": Dialogs.Fallen(G!, a.Length > 2 ? G!.V.Rivals.First(r => r.Id.ToString() == a[2]).Seat : G!.V.Seat, () => GD.Print("continue")); break;
                case "decide":
                {
                    // More than one key makes them wait in line, as they do in a match. Without a key it is the one that waits already.
                    if (a.Length < 3) { G!.NextDecision(); break; }
                    G!.V.Me.Decisions.Clear(); G.Orders.RemoveAll(o => o.Kind == OrderKind.Answer); foreach (var key in a.Skip(2)) G.V.Me.Decisions.Add(new Decision { Id = 9000 + G.V.Me.Decisions.Count, Key = key, FromHouse = key is "duel" or "yield" or "truce" or "guest" or "feud" ? G.V.Rivals[0].Seat : -1, Person = key == "quarrel" ? G.V.Me.Circle[0].Id : G.V.Rivals[0].Circle[0].Id, Other = key == "quarrel" ? G.V.Me.Circle[1].Id : -1, Region = key is "base" or "refuge" ? Lore.Lykos : -1 });
                    G.NextDecision(); break;
                }
            } break;
            // saves N : a full shelf for the Load page, with matches of every House, a finished one, a very long name, one of an older version and one that was cut off
            case "saves":
            {
                var maps = Enum.GetValues<MapSize>(); var all = Enum.GetValues<HouseId>(); int many = int.Parse(a[1]);
                for (int i = 0; i < many; i++)
                {
                    var me = all[i % all.Length]; int n = 3 + i % 4; var e = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = maps[i % maps.Length], Seed = (ulong)i + 3, Turns = i == 2 ? 4 : 40, Seats = [new(me, true), .. all.Where(h => h != me).Take(n - 1).Select((h, k) => new Seat(h, i == 1 && k == 0))] });
                    for (int t = 0; t < (i == 2 ? 9 : 2 + i * 2) && !e.S.Over; t++) e.Resolve(All(e)); var m = new LocalMatch(e); GD.Print("save ", i == 0 ? m.Keep() : m.SaveAs(i == 3 ? "The night Chryse burned and nobody would say who had given the order" : $"{Lore.Of(me).Name}, turn {e.S.Turn}"));
                }
                string home = ProjectSettings.GlobalizePath("user://saves/"); System.IO.File.WriteAllText(home + "An old war.json", "{\"Version\":3,\"Turn\":4}"); System.IO.File.WriteAllText(home + "Cut off.json", "{\"Version\":"); break;
            }
            // ending Claim|Conquest|Standing|Rising [SEAT] : the match is over like this, and that seat has won
            case "ending": G!.Match.Change4Test(s => { s.Outcome = Enum.Parse<Outcome>(a[1]); s.Winner = a[1] == "Rising" ? -1 : a.Length > 2 ? int.Parse(a[2]) : 0; }); G.Reload(); Dialogs.End(G); break;
            case "pointer": Pointer.Show4Test(a[1], float.Parse(a[2])); break;   // pointer PATH SCALE : its three forms as pictures, which no screenshot shows
            case "save": GD.Print("save ", G!.Match.SaveAs(a[1])); break;
            case "load": Main.Start(LocalMatch.Load(a[1])); break;
            case "print": GD.Print($"turn {G!.V.Turn}, busy {G.Busy}, over {G.V.Over}, city {G.City}, map drawn {G.Map.Visible}, selected {G.Selected}, {G.Map.State4Test}, orders: {string.Join(" | ", G.Orders)}"); if (G.City >= 0) GD.Print("in the city: ", G.GetChildren().OfType<CityStage>().First().State4Test); break;
            case "close": G!.CloseModal(); break;
            case "aside": G!.Aside = int.Parse(a[1]); break;   // the room that the card of the tutorial takes from a window
            case "advice": Adviser.Long4Test = a[1] == "long"; G!.Refresh(); break;
            case "faith": G!.Match.Change4Test(s => { var h = s.Houses[G.Seat]; for (int i = 0; i < 3; i++) if (h.Holder((Office)i) is { } p) { if (a[i + 1] == "-1") h.Circle.Remove(p); else p.Loyalty = double.Parse(a[i + 1]); } }); G.Reload(); break;
            case "calm": G!.Map.Skip(); await Frames(2); G.CloseModal(); await Frames(1); break;
            // What the small HC costs: cast cost (its own code), cast off|on (with "jank" before and after)
            case "cast": { var c = G!.Get<HudCast>(); if (a[1] == "cost") { GD.Print($"small HC: {c.Cost4Test}"); break; } c.Visible = a[1] == "on"; c.ProcessMode = c.Visible ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled; break; }
            // Who owns the screens: signal clear|bought|black|stolen
            case "signal":
            {
                var v = G!.V; v.Me.Screens = a[1] == "bought" ? Balance.Buy : a[1] == "black" ? Balance.Black : ""; v.Me.ScreensUntil = v.Turn + 3; v.Me.News.RemoveAll(n => n.Tale is { Tag: "screens", Detail: "steal" }); if (a[1] == "stolen") v.Me.News.Add(new News(Broadcast.Last(v), NewsKind.Rising, "The Rising steals the signal.") { Tale = new Tale("screens") { Detail = "steal", Won = true, On = v.Seat } }); G.Refresh(); break;
            }
            case "live":
            {
                // The HC of a replay over whatever is on the screen, without the map: live [clear|bought|black|stolen] [private] KIND.. (one story after another, made up like those of "replay")
                var v = G!.V; Teach.Hints = false; await Do(["signal", a.Length > 1 ? a[1] : "clear"]); G.FindChildren("*", "", true, false).OfType<HcLive>().FirstOrDefault(l => l.GetParent() == G)?.QueueFree();
                var all = v.Happenings.Where(h => a.Length < 3 || a.Contains(h.Kind.ToString())).ToList(); if (all.Count == 0) all = v.Happenings.ToList(); if (a.Contains("private")) all = [.. all.Select((h, i) => i % 2 == 1 ? h with { Only = v.Seat } : h)]; var hc = G.Add(new HcLive()); hc.Begin(v, all.Count); G.GetChildren().OfType<Control>().First(c => c.GetChildCount() > 6 && c is not MapStage).Visible = false;
                GD.Print("live: " + string.Join(" | ", all.Select(h => $"{h.Kind} {HcLive.Reading(v, h):0.0}")));
                _ = Run(); break;
                async Task Run() { for (int i = 0; i < all.Count && IsInstanceValid(hc); i++) { hc.Tell(all[i], false); float t = i == 0 ? -hc.Before : 0, end = HcLive.Reading(v, all[i]); while (t < end && IsInstanceValid(hc)) { await Frames(1); t += (float)GetProcessDeltaTime(); if (IsInstanceValid(hc)) hc.Clock(i, t / end); } } if (IsInstanceValid(hc)) hc.End(false, new Rect2(1000, 790, 150, 92)); }
            }
            case "faces":
            {
                var back = Main.Add(new ColorRect { Color = new Godot.Color("0b1220"), ZIndex = 100 }).Fill(); back.Add(Portrait.Sheet4Test(a.Length > 1 ? int.Parse(a[1]) : 0)).Position = new(8, 8); break;
            }
            case "screens":
            {
                // Every slide of the news screens of a province, side by side: screens ID [mood] [anger] [rebels|war]
                var facts = CityState.Facts.Of(G!.V, G.Orders, int.Parse(a[1])) with { Mood = (Obedience)(a.Length > 2 ? int.Parse(a[2]) : 0), Anger = a.Length > 3 ? float.Parse(a[3]) : 0 }; if (a.Contains("war")) facts = facts with { War = HappeningKind.Battle }; if (a.Contains("rebels")) facts = facts with { Rebels = true, Signal = RedRising.Rules.Signal.Stolen, Program = [.. facts.Program.Select(x => x with { Speaker = "helm", Channel = Channel.Net })] };
                var back = Main.Add(new ColorRect { Color = Colors.Black, ZIndex = 100 }).Fill(); var grid = back.Add(new GridContainer { Columns = 4 }); for (int i = 0; i < 12; i++) { var s = back.Add(new CityScreens()); s.Show(Lore.Regions[int.Parse(a[1])], facts); s.Slide4Test(i); grid.Add(Kit.Picture(new AtlasTexture { Atlas = s.GetTexture(), Region = i < 11 ? new(0, 0, 1024, 512) : new(0, 512, 1024, 512) }, 396, Colors.White)).CustomMinimumSize = new(396, 198); } break;
            }
            case "still":
            {
                var s = Main.Screen!; s.GetChildren().OfType<MapStage>().First().Visible = false; var img = Image.LoadFromFile(a.Length > 1 ? a[1] : "/tmp/still.png"); var t = new TextureRect { Texture = ImageTexture.CreateFromImage(img), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered }; s.Add(t); s.MoveChild(t, 0); t.Fill(); break;
            }
            // Pictures for the HC, see Footage4Test.cs
            case "shoot": await Footage4Test.Shoot(a, G?.GetChildren().OfType<CityStage>().FirstOrDefault()); break;
            case "reel": await Footage4Test.Play(a); break;
            case "city" when a.Length > 1 && a[1] is "eye" or "sky" or "light" or "fresh" or "set" or "form" or "clean" or "where" or "spots" or "scout" or "dump" or "things" or "shade" or "crowd": if (!await Footage4Test.City(a, G!.GetChildren().OfType<CityStage>().First())) GD.PushError("no city"); break;
            case "city":
            {
                // city ID (opens it) | city view AZ DOWN AWAY [RIGHT AHEAD] (parts of the radius) | city at X Z AZ DOWN AWAY (places in meters) | city watch FIGURE N DOWN AWAY [TURN] (follows the nth of them; -1 ends it) | city hour H | city weather Rain | city off | city shaders (reads them again) | city people (counts them) | city tell NAME VALUE (to all materials) | city state forts=3 mines=2 markets=1 troops=5 mood=2 anger=.8 rebels=1 sites=3 recruits=2 war=1 (0 battle, 1 Iron Rain, 2 uprising)
                var stage = G!.GetChildren().OfType<CityStage>().FirstOrDefault(); if (stage == null) { stage = G.Add(new CityStage()).Fill(); G.MoveChild(stage, 1); stage.Clear = G.Map.Clear; }
                if (a[1] == "view") { var p = stage.Plan4Test!; var on = p.Local(a.Length > 5 ? float.Parse(a[5]) * p.R : 0, a.Length > 6 ? float.Parse(a[6]) * p.R : 0); stage.View4Test(float.Parse(a[2]) + p.Look.ViewAz, float.Parse(a[3]), float.Parse(a[4]), on.X, on.Y); await Frames(3); }
                else if (a[1] == "watch") { stage.Watch4Test(a[2], int.Parse(a[3]), a.Length > 4 ? float.Parse(a[4]) : 0, a.Length > 5 ? float.Parse(a[5]) : 6, a.Length > 6 ? float.Parse(a[6]) : 0); await Frames(8); }
                else if (a[1] == "at") { stage.View4Test(float.Parse(a[4]), float.Parse(a[5]), float.Parse(a[6]), float.Parse(a[2]), float.Parse(a[3])); await Frames(3); } else if (a[1] == "hour") stage.Hour4Test(float.Parse(a[2])); else if (a[1] == "weather") stage.Weather4Test(Enum.Parse<Weather>(a[2], true)); else if (a[1] == "stop") { stage.Stop4Test(int.Parse(a[2])); await Frames(3); } else if (a[1] is "hide" or "show") { foreach (var n in stage.FindChildren("*", "", true, false).OfType<Node3D>().Where(n => n.GetType().Name == a[2] || n is MeshInstance3D { Mesh: ArrayMesh } && a[2] == "Mesh")) n.Visible = a[1] == "show"; } else if (a[1] == "off") { stage.Close(); G.Map.Visible = true; }
                else if (a[1] == "to") { var t = stage.Things4Test(a[2])[int.Parse(a[3])]; stage.View4Test(-Mathf.RadToDeg(t.Yaw) + (a.Length > 6 ? float.Parse(a[6]) : 0), float.Parse(a[5]), float.Parse(a[4]), t.At.X, t.At.Z); await Frames(3); }
                else if (a[1] == "board")
                {
                    // city board N AWAY [ASIDE] [LOWER]: a free camera in front of the nth news screen, first those of the city itself, then those on the squares of a common town
                    var p = stage.Plan4Test!; var all = p.Boards.Select(b => (b.At, b.Yaw)).Concat(p.Blocks.Where(b => p.Plain && (b.Zone is Zone.Plaza or Zone.Market) && Math.Min(b.Wide, b.Deep) > 60).OrderBy(b => b.Mid.DistanceTo(p.Centre)).Take(4).Select(b => { var q = b.Mid + p.Ahead * Math.Min(b.Wide, b.Deep) * .41f; return (new Vector3(q.X, p.Y(q) + 16, q.Y), CityPlan.Face(-p.Ahead)); })).ToList(); if (all.Count == 0) { GD.Print("no boards"); break; }
                    var (at, yaw) = all[int.Parse(a[2]) % all.Count]; float away = float.Parse(a[3]), aside = a.Length > 4 ? float.Parse(a[4]) : 0, lower = a.Length > 5 ? float.Parse(a[5]) : 0; var from = at + new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)) * away + new Vector3(MathF.Cos(yaw), 0, -MathF.Sin(yaw)) * aside - Vector3.Up * lower; string On(Vector3 w) { var d = new Vector2(w.X, w.Z) - p.Centre; return $"{d.Dot(p.Right):0.0} {w.Y:0.0} {d.Dot(p.Ahead):0.0}"; } string eye = $"city eye {On(from)} {On(at)} 46"; GD.Print($"boards: {all.Count}, {eye}"); await Do(eye.Split(' '));
                }
                else if (a[1] == "tell") CityParts.Tell(a[2], float.Parse(a[3])); else if (a[1] == "shaders") CityParts.Again4Test(); else if (a[1] == "forms")
                {
                    // Every kind of thing that this city is made of and that CityWarm does not know.
                    var kinds = new HashSet<(string, long, bool)>(); foreach (var g in stage.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Where(g => g.GetParent() is not CityWarm))
                    {
                        var one = g as MeshInstance3D; var mesh = one?.Mesh ?? (g as MultiMeshInstance3D)?.Multimesh?.Mesh;
                        for (int i = 0; i < (mesh?.GetSurfaceCount() ?? 0); i++) if ((g.MaterialOverride ?? one?.GetSurfaceOverrideMaterial(i) ?? mesh!.SurfaceGetMaterial(i)) is ShaderMaterial { Shader: { } s }) kinds.Add((s.ResourcePath.GetFile().GetBaseName(), mesh is ArrayMesh x ? (long)x.SurfaceGetFormat(i) & 0xffffffff : 0x1017, one == null));
                    }
                    GD.Print($"forms of {stage.Region}: {kinds.Count}, not known: {string.Join(", ", kinds.Where(k => !CityWarm.Knows4Test(k.Item1, k.Item2, k.Item3)).Select(k => $"{k.Item1} {k.Item2:x} {(k.Item3 ? "many" : "one")}"))}");
                }
                else if (a[1] == "cost") GD.Print($"city cost {string.Join(' ', a.Skip(2))}: {await stage.Cost4Test()}"); else if (a[1] == "people") GD.Print($"people {string.Join(' ', a.Skip(2))}: {stage.People4Test}"); else if (a[1] == "check") GD.Print($"city {stage.Region} check: {stage.Check4Test}");
                else if (a[1] == "state") stage.Facts4Test(f => { foreach (var x in a.Skip(2)) { var (k, n) = (x.Split('=')[0], float.Parse(x.Split('=')[1])); f = k switch { "forts" => f with { Forts = (int)n }, "mines" => f with { Mines = (int)n }, "markets" => f with { Markets = (int)n }, "troops" => f with { Troops = (int)n }, "mood" => f with { Mood = (Obedience)(int)n }, "anger" => f with { Anger = n }, "rebels" => f with { Rebels = n > 0, Owner = n > 0 ? Region.Rebels : f.Owner, Tint = n > 0 ? Ui.RebelRed : f.Tint, Emblem = n > 0 ? Ui.Mark("rising") : f.Emblem, House = n > 0 ? null : f.House, Charge = n > 0 ? Colors.White : f.Charge }, "sites" => f with { Sites = [.. Enum.GetValues<Works>().Take((int)n)] }, "recruits" => f with { Recruits = (int)n }, "war" => f with { War = n < 0 ? null : (HappeningKind)(int)n }, _ => f }; } return f; });
                else if (a[1] == "lanes") { var p = stage.Plan4Test!; foreach (var v in p.Avenues) GD.Print($"avenue {v.Width:0} wide, {v.Length:0} long from {v.Line[0]:0} to {v.Line[^1]:0}, districts {string.Join("", v.Rank.Where((_, i) => i % 5 == 0))}, solid {string.Join(' ', p.Roofs.Where(r => p.OnAvenue(r.At, -2) && CityPlan.Whereabouts(v, r.At).Off < v.Width / 2 - 2).Take(8).Select(r => $"{r.At:0}:{r.W:0}x{r.D:0}"))}"); foreach (var g in p.Gates) GD.Print($"gate at {g.At:0}, {g.Width:0} wide, to {g.Rank}{(g.Great ? ", great" : "")}"); }
                // freeze [PICTURE.png] keeps one picture of the city, which costs nothing to draw from then on, and writes it down. still PICTURE.png shows such a file, thaw ends it
                else if (a[1] == "freeze") { CityStage.Still4Test = true; await Frames(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var img = stage.View4Test(); if (a.Length > 2) img.SavePng(a[2]); stage.Freeze4Test(img); }
                else if (a[1] == "wait") { var w = System.Diagnostics.Stopwatch.StartNew(); while (!stage.Ready4Test && w.Elapsed.TotalSeconds < 70) await Frames(1); }
                else if (a[1] is "still" or "thaw") stage.Freeze4Test(a[1] == "thaw" ? null : Image.LoadFromFile(a[2]));
                else if (a[1] is "mark" or "order") { if (stage.GetChildren().OfType<CityHud>().First().Mark4Test(a[2]) is { } p) await Do([a[1] == "mark" ? "move" : "click", $"{p.X}", $"{p.Y}"]); else GD.Print("no such marker in the picture"); }   // the pointer on the marker with this icon, or a click there
                else if (a[1] is "meet" or "ask")
                {
                    // Time stands still, or on a slow machine whoever walks would be gone before the pointer arrives.
                    var hud = stage.GetChildren().OfType<CityHud>().First(); bool still = CityStage.Still4Test; CityStage.Still4Test = true; if (hud.Face4Test(a[2] == "any" ? "" : a[2], a.Length > 3 ? int.Parse(a[3]) : 0) is { } p) await Do([a[1] == "meet" ? "move" : "click", $"{p.X}", $"{p.Y}"]); else GD.Print("nobody there"); await Frames(2); GD.Print(hud.Words4Test); CityStage.Still4Test = still;
                }
                else if (a[1] == "plan") { CityParts.Load(); var img = CityMap4Test.Draw(new CityPlan(int.Parse(a[2]))); img.SavePng(a[3]); }
                else { G.Map.Visible = false; CityStage.Fast4Test = true; var w = System.Diagnostics.Stopwatch.StartNew(); stage.Open(G.V, G.Orders, int.Parse(a[1])); while (!stage.Ready4Test && w.Elapsed.TotalSeconds < 70 && stage.Region >= 0) await Frames(1); GD.Print($"city {a[1]} after {w.Elapsed.TotalSeconds:0.0} s: {stage.State4Test}"); }
                break;
            }
            case "hud": foreach (var c in G!.GetChildren().OfType<Control>().Where(c => c != G.Map && c is not CityStage)) c.Visible = a[1] == "on" && c.GetChildCount() > 0; break;
            case "fast": { bool off = a.Length > 1 && a[1] == "off"; GetViewport().Msaa3D = off ? Viewport.Msaa.Msaa4X : Viewport.Msaa.Disabled; GetViewport().Scaling3DScale = off ? 1 : a.Length > 1 ? float.Parse(a[1]) : .5f; break; }
            case "soft": MapArt.Soft = true; MapArt.Whole = a.Length > 1; break;
            case "quality": Settings.Level = Enum.Parse<Quality>(a[1]); if (a.Length > 2) GetViewport().MeshLodThreshold = float.Parse(a[2]); break;
            case "blind": RenderingServer.RenderLoopEnabled = a.Length > 1 && a[1] == "off"; break;
            case "stats": await Frames(2); GD.Print($"stats {string.Join(' ', a.Skip(1))}: {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} draw calls, {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} primitives, {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0} ms, {G?.Map.State4Test}"); break;
            case "size": GetWindow().Size = new(int.Parse(a[1]), int.Parse(a[2])); await Frames(4); break;
            case "move": pointer = new(float.Parse(a[1]), float.Parse(a[2])); Input.WarpMouse(new(float.Parse(a[1]), float.Parse(a[2]))); Input.ParseInputEvent(new InputEventMouseMotion { Position = new(float.Parse(a[1]), float.Parse(a[2])), GlobalPosition = new(float.Parse(a[1]), float.Parse(a[2])) }); break;
            case "click":
                // The real pointer has to come along. When the map changes its shape, Godot asks where it is, and a button that is just being pressed would let go.
                pointer = new(float.Parse(a[1]), float.Parse(a[2])); Input.WarpMouse(pointer); await Frames(1); foreach (bool down in new[] { true, false }) { var p = pointer; Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = MouseButton.Left, Pressed = down }); await Frames(2); } break;
            case "press":
            {
                string text = string.Join(' ', a.Skip(1)); var all = Main.FindChildren("*", "", true, false).OfType<Button>().Where(b => b.IsVisibleInTree()).ToList(); if ((all.LastOrDefault(b => b.Text == text || b.TooltipText.Split('\n')[0] == text) ?? all.LastOrDefault(b => (b.Text == "" ? b.TooltipText : b.Text).StartsWith(text))) is not { } b) { GD.PushError("no button " + text); break; }
                for (Node? n = b.GetParent(); n != null; n = n.GetParent()) if (n is ScrollContainer view) { view.EnsureControlVisible(b); await Frames(2); }
                var at = b.GetGlobalTransformWithCanvas() * (b.Size / 2) * GetViewport().GetFinalTransform().Scale; await Do(["click", $"{at.X}", $"{at.Y}"]); break;
            }
            case "tap": if (G!.Map.Where(int.Parse(a[1])) is { } town_) await Do(["click", $"{town_.X * GetViewport().GetFinalTransform().Scale.X}", $"{town_.Y * GetViewport().GetFinalTransform().Scale.Y}"]); else GD.PushError("not in sight " + a[1]); break;
            case "hover":
            {
                string text = string.Join(' ', a.Skip(1)); if (Main.FindChildren("*", "", true, false).OfType<Control>().LastOrDefault(c => c.IsVisibleInTree() && (c.TooltipText.StartsWith(text) || c is Button b && b.Text.StartsWith(text))) is not { } c) { GD.PushError("nothing called " + text); break; }
                var at = c.GetGlobalTransformWithCanvas() * (c.Size / 2) * GetViewport().GetFinalTransform().Scale; await Do(["move", $"{at.X - 3}", $"{at.Y}"]); await Frames(2); await Do(["move", $"{at.X}", $"{at.Y}"]); await Frames(70); break;
            }
            case "say": GD.Print(G?.Match is { } m_ ? $"turn {G.V.Turn} left {Checker.Left(G.V, G.Orders)} selected {G.Selected} mine {string.Join(' ', G.V.Mine.Select(r => $"{r.Id}:{r.Troops}"))} orders {string.Join(" | ", G.Orders)}" : Main.Screen?.GetType().Name); break;
            case "key": foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = Enum.Parse<Key>(a[1]), Pressed = down }); await Frames(2); break;
            case "hold": Input.ParseInputEvent(new InputEventKey { Keycode = Enum.Parse<Key>(a[1]), Pressed = true }); await Frames(int.Parse(a[2])); Input.ParseInputEvent(new InputEventKey { Keycode = Enum.Parse<Key>(a[1]), Pressed = false }); break;
            case "fly": if (int.TryParse(a[1], out int town)) G!.EnterCity(town); else G!.Map.ShowWorld(a[1] == "none" ? null : Enum.Parse<World>(a[1])); break;
            case "leave": G!.LeaveCity(); break;
            case "track": G!.Map.Track4Test(a[1] == "off" ? "" : a[1]); break;
            case "look": { float N(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture); G!.Map.Look4Test(N(1), N(2), N(3)); break; }
            case "texts": foreach (var c in Main.FindChildren("*", "Control", true, false).OfType<Control>().Where(c => c.IsVisibleInTree())) { string say = c is Label l ? l.Text : c is Button b ? b.Text : c is RichTextLabel r ? r.GetParsedText() : "", tip = a.Length > 1 ? c.TooltipText : ""; if (say + tip != "") GD.Print("| ", say, tip == "" ? "" : " {" + tip.Replace("\n", " / ") + "}"); } break;
            case "truth":
            {
                // Plays on and prints every turn after which the top bar had promised another number than the one that came, with the news that may explain it.
                Dictionary<string, (double Now, double Next)> Read() => new[] { "credits", "helium", "influence", "standing" }.ToDictionary(k => k, k => { var t = G!.FindChildren(k, "", true, false).OfType<Tile>().First().FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text.Replace('−', '-')).ToList(); double now = double.Parse(t[0]); return (now, now + (double.TryParse(t[1], out double d) ? d : 0)); });
                for (int i = 0; i < int.Parse(a[1]) && !G!.V.Over; i++)
                {
                    await Do(["orders"]); await Frames(1); var said = Read(); string orders = string.Join(" | ", G.Orders); await End(); await Frames(2); G.Map.Skip(); await Frames(1); if (G.V.Over) break; var now = Read();
                    var wrong = said.Where(x => Math.Abs(Math.Max(0, x.Value.Next) - now[x.Key].Now) > 2).Select(x => $"{x.Key} {x.Value.Now} said {x.Value.Next:0.#}, came {now[x.Key].Now}").ToList(); if (wrong.Count > 0) GD.Print($"turn {G.V.Turn}: {string.Join("; ", wrong)}\n   orders: {orders}\n   news: {string.Join(" / ", G.V.Me.News.Where(n => n.Turn == G.V.Turn - 1).Select(n => n.Text))}");
                }
                break;
            }
            case "quiet":
            {
                // The same for everything that is foreseen exactly, on the turns in which nothing unforeseen happened to this House: goods, standing, Colors, people, and the Rising where it can be seen.
                int calm = 0, all = 0, open = 0, off = 0, rest = 0, bad = 0, wide = 0; double widest = 0; var dice = new Random(a.Length > 3 ? int.Parse(a[3]) : 7); for (int i = 0; i < int.Parse(a[1]) && !G!.V.Over; i++, all++)
                {
                    if (a.Length > 2) G.Match.Change4Test(s => { var h = s.Houses[G.Seat]; foreach (var m in h.Moods) (m.Loyalty, m.Fear, m.Spoiled) = ((dice.Next(2) == 0 ? 0 : 92) + 8 * dice.NextDouble(), dice.Next(60), 0); (h.Credits, h.Helium, h.Influence) = (2000, 900, 900); }); if (a.Length > 2) G.Reload();
                    await Do(["orders"]); if (a.Length > 2) Edge(dice); await Frames(1); var v = G.V; var plan = G.Orders.ToList(); var (then, land) = Hud.Ahead(v, plan); Income pay = Balance.IncomeOf(Hud.Paying(v, then), land, v.Pace), best = Balance.IncomeOf(Hud.Paying(v, then, true), land, v.Pace); var left = Checker.Left(v, plan); bool throne = v.IsMine(v.Throne); double Sum(OrderKind k, Func<Order, double> f) => plan.Where(o => o.Kind == k).Sum(f);
                    var said = new Dictionary<string, double> { ["credits"] = Math.Max(0, left.Credits + pay.Credits - pay.Upkeep + then.Credits + Sum(OrderKind.Sell, o => o.Amount * Balance.SellPrice(v.Me))), ["helium"] = left.Helium + pay.Helium + then.Helium + Sum(OrderKind.Buy, o => o.Amount), ["influence"] = left.Influence + pay.Influence + then.Influence, ["standing"] = then.Standing + Balance.StandingDrift(then, throne, v.Pace) };
                    var most = new Dictionary<string, double>(); foreach (var (k, more) in new[] { ("credits", best.Credits - pay.Credits), ("helium", best.Helium - pay.Helium), ("influence", best.Influence - pay.Influence) }) if (more > .02) most[k] = said[k] + more; foreach (var c in Enum.GetValues<RedRising.Rules.Color>()) { var m = Hud.Next(v, then, c); double top = Hud.Next(v, then, c, Hud.Most(v, plan, c)).Loyalty; if (top > m.Loyalty + .02) { most[$"{c} loyalty"] = top; } (said[$"{c} loyalty"], said[$"{c} fear"]) = (m.Loyalty, m.Fear); }
                    if (!plan.Any(o => o.Kind is OrderKind.Reward or OrderKind.Appoint or OrderKind.Answer or OrderKind.SendHome or OrderKind.Hostage)) foreach (var p in v.Me.Circle) said["loyalty of " + p.Name] = Math.Clamp(p.Loyalty + Odds.Drift(v, p), 0, 100);
                    foreach (var r in v.Mine.Where(r => r.Rising != null && !plan.Any(o => o.Region == r.Id && o.Kind is OrderKind.Relief or OrderKind.Crackdown or OrderKind.Cruelty) && !plan.Any(o => o.Kind is OrderKind.Reform or OrderKind.Intimidate or OrderKind.Answer))) { var glad = Hud.Copy(then); glad.Mood(RedRising.Rules.Color.Red).Loyalty = Hud.Most(v, plan, RedRising.Rules.Color.Red); string k = "Rising in " + Lore.Regions[r.Id].Name; (said[k], double top) = (Grown(glad), Grown(then)); if (top > said[k] + .02) most[k] = top; double Grown(House h) => Math.Clamp(r.Rising!.Value + v.Pace * Balance.RisingGrowth(h, r.Id, v.Mine.Count(), Balance.EasyRule(v.Regions.Count, v.Rivals.Count + 1), (double)v.Turn / v.Turns, v.RisingPublic, v.Me.Claiming || v.Rivals.Any(x => x.Claiming), v.Links(r.Id).Count(x => v.Regions[x].Owner == Region.Rebels), v.BaseStands, v.Rumor).Sum(x => x.By), 0, 100); }
                    await End(); await Frames(2); G.Map.Skip(); await Frames(1); var now = G.V; if (now.Over) break; var news = now.Me.News.Where(n => n.Turn == v.Turn).ToList();
                    if (now.Happenings.Any(h => (h.Attacker == v.Seat || h.Defender == v.Seat) && !(h.Attacker == v.Seat && h.Kind is HappeningKind.WarDeclared or HappeningKind.Screens or HappeningKind.Docks) || h.Kind == HappeningKind.Claimed) || news.Any(n => n.Tale?.Tag is "refund" or "setbacks" or "bribe" or "bribed" or "own" or "toll" or "crew gone" or "nothing bent" or "lancer gone")) continue;
                    bool Mood(string k) => k.EndsWith(" loyalty"); calm++; open += most.Keys.Count(Mood); wide += most.Keys.Count(k => !Mood(k)); rest += said.Keys.Count(k => !Mood(k)); foreach (var (k, top) in most.Where(x => Mood(x.Key))) widest = Math.Max(widest, top - said[k]); double Real(string k) => k switch { "credits" => now.Me.Credits, "helium" => now.Me.Helium, "influence" => now.Me.Influence, "standing" => now.Me.Standing, _ when k.StartsWith("loyalty of ") => now.Me.Circle.Find(p => p.Name == k[11..] && v.Me.Circle.Any(x => x.Id == p.Id && x.GuestOf == p.GuestOf))?.Loyalty ?? -1, _ when k.StartsWith("Rising in ") => now.Regions.First(r => Lore.Regions[r.Id].Name == k[10..]) is { Owner: var o, Rising: { } x } && o == v.Seat ? x : -1, _ => now.Me.Mood(Enum.Parse<RedRising.Rules.Color>(k.Split(' ')[0])) is var m && k.EndsWith("fear") ? m.Fear : m.Loyalty };
                    var wrong = said.Where(x => Real(x.Key) is >= 0 and var r && (r < x.Value - .02 || r > most.GetValueOrDefault(x.Key, x.Value) + .02)).Select(x => $"{x.Key} said {x.Value:0.##}{(most.TryGetValue(x.Key, out double to) ? $" to {to:0.##}" : "")}, came {Real(x.Key):0.##}").ToList(); int moods = wrong.Count(w => w.Contains(" loyalty said")); off += moods; bad += wrong.Count - moods; if (wrong.Count > 0) GD.Print($"turn {v.Turn}: {string.Join("; ", wrong)}\n   orders: {string.Join(" | ", plan.Select(o => G.About(o).Replace("\n", " / ")))}\n   news: {string.Join(" / ", news.Select(n => n.Text))}");
                }
                GD.Print($"{calm} of {all} turns were quiet. Loyalty of the Colors: {calm * 6} promises, {off} wrong, {open} of them from one number to another, the widest {widest:0.#} apart. Everything else: {rest} promises, {bad} wrong, {wide} from one number to another"); break;
            }
            case "bare": foreach (var c in G!.GetChildren().OfType<Control>().Where(c => c != G.Map && c is not CityStage)) c.Visible = false; break;
            case "under": GD.Print($"under {a[1]} {a[2]}: {G!.Map.Under4Test(new(float.Parse(a[1]), float.Parse(a[2])))}"); break;
            case "wheel": { int n = int.Parse(a[1]), every = a.Length > 2 ? int.Parse(a[2]) : 3; for (int i = 0; i < Math.Abs(n); i++) { foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { Position = pointer, GlobalPosition = pointer, ButtonIndex = n > 0 ? MouseButton.WheelUp : MouseButton.WheelDown, Pressed = down, Factor = 1 }); await Frames(every); } break; }
            case "drag":
            {
                Vector2 from = new(float.Parse(a[1]), float.Parse(a[2])), to = new(float.Parse(a[3]), float.Parse(a[4])); int n = int.Parse(a[5]); var button = a.Length > 6 ? Enum.Parse<MouseButton>(a[6]) : MouseButton.Left; var mask = button == MouseButton.Right ? MouseButtonMask.Right : MouseButtonMask.Left;
                void Push(bool down, Vector2 p) => Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = button, Pressed = down, ButtonMask = down ? mask : 0 });
                Push(true, from); await Frames(1); var was = from; for (int i = 1; i <= n; i++) { var p = from.Lerp(to, MapGeo.Smooth(0, n, i)); Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = p - was, ButtonMask = mask }); was = p; await Frames(1); }
                Push(false, to); pointer = to; await Frames(1); break;
            }
            case "double": foreach (int i in new[] { 1, 2, 3, 4 }) { var p = new Vector2(float.Parse(a[1]), float.Parse(a[2])); Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = MouseButton.Left, Pressed = i % 2 == 1, DoubleClick = i == 3 }); await Frames(1); } break;
            // where: what lies on top and which control has the focus | fits: every word that is cut off, sticks out of the screen or lies over another word
            case "where": { var f = GetViewport().GuiGetFocusOwner(); GD.Print($"where: {Main.Screen?.GetType().Name}, window {G?.Window?.Title ?? "none"}, busy {G?.Busy}, seat {G?.Seat}, turn {G?.V.Turn}, focus {(f == null ? "none" : $"{f.GetType().Name} \"{(f is Button b ? b.Text == "" ? b.TooltipText.Replace("\n", " / ") : b.Text : f is LineEdit l ? l.Text : "")}\"")}, scrolled {string.Join(" ", Main.FindChildren("*", "", true, false).OfType<ScrollContainer>().Where(s => s.IsVisibleInTree() && s.GetVScrollBar().Visible).Select(s => s.ScrollVertical))}"); break; }
            case "fits": Fits(string.Join(' ', a.Skip(1))); break;
            // sizes NAME [FOLDER]: the window takes all sizes one after the other while everything stays open, with "fits" for each, and with a folder three pictures: small, high and wide
            case "sizes":
            {
                foreach (var (w, h) in new[] { (1100, 680), (1280, 720), (1366, 768), (1600, 1200), (1920, 1080), (2560, 1440), (3440, 1440), (3840, 2160) }) { await Do(["size", $"{w}", $"{h}"]); await Frames(4); Fits($"{a[1]} {w}x{h}"); }
                if (a.Length > 2) foreach (var (w, h) in new[] { (1100, 680), (1200, 900), (1720, 720) }) { await Do(["size", $"{w}", $"{h}"]); RenderingServer.RenderLoopEnabled = true; await Frames(12); await Do(["shot", $"{a[2]}/{a[1]}_{w}.png"]); RenderingServer.RenderLoopEnabled = false; }
                await Do(["size", "1600", "900"]); break;
            }
            // answer N: answers every question that is on the screen with the key N, as slowly as a person
            case "answer": for (int i = 0; i < 5 && Main.FindChildren("*", "", true, false).OfType<Button>().Where(b => b.GetType().Name == "AnswerRow").Any(b => b.IsVisibleInTree()); i++) { await Do(["jank", "0.4"]); await Do(["key", "Key" + a[1]]); await Frames(4); } break;
            // monkey STEPS SEED: random keys and clicks on whatever can be seen, without waiting. Every 40 steps it looks whether Escape still leads back to a screen that can be played
            case "monkey":
            {
                var dice = new Random(int.Parse(a[2])); var all = new[] { Key.Escape, Key.C, Key.R, Key.F, Key.N, Key.T, Key.M, Key.V, Key.Home, Key.Q, Key.E, Key.Key0, Key.Key1, Key.Key2, Key.Key3, Key.Key4, Key.Enter, Key.Space, Key.Tab, Key.Left, Key.Right, Key.Up, Key.Down, Key.Backspace }; var last = new Queue<string>();
                List<Button> Seen() => [.. Main.FindChildren("*", "", true, false).OfType<Button>().Where(b => b.IsVisibleInTree() && !b.Disabled && !(b.Text + b.TooltipText).StartsWith("Quit") && b.Text != "Full screen" && !(b.Text + b.TooltipText).Contains("Font") && !b.Text.StartsWith("Licen"))];
                for (int i = 1; i <= int.Parse(a[1]); i++)
                {
                    string did; if (dice.Next(5) < 2 && Seen() is { Count: > 0 } some) { var b = some[dice.Next(some.Count)]; did = $"click {(b.Text == "" ? b.TooltipText.Split('\n')[0] : b.Text)}"; var at = b.GetGlobalTransformWithCanvas() * (b.Size / 2) * GetViewport().GetFinalTransform().Scale; await Do(["click", $"{at.X}", $"{at.Y}"]); }
                    else { var k = all[dice.Next(all.Length)]; did = $"key {k}"; foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = k, Pressed = down }); }
                    last.Enqueue(did); if (last.Count > 6) last.Dequeue(); await Frames(dice.Next(3)); if (Last4Test.Take() is { } bad) GD.Print($"monkey {i}: after {string.Join(", ", last)}: {bad}"); if (i % 40 != 0) continue;
                    for (int n = 0; n < 25 && (G is not { } g || g.Busy || g.Map.Playing || g.Map.Diving >= 0 || g.City >= 0); n++)
                    {
                        if (G == null) { if (Main.Screen is MenuScreen) await Do(["new", "Mars", "9", "4", "2", $"{dice.Next(99)}"]); await Frames(4); continue; }
                        var hand = Seen().FirstOrDefault(b => b.Text is "Ready" or "Continue"); if (hand != null) { var at = hand.GetGlobalTransformWithCanvas() * (hand.Size / 2) * GetViewport().GetFinalTransform().Scale; await Do(["click", $"{at.X}", $"{at.Y}"]); } else await Do(["key", "Escape"]); await Frames(30);
                    }
                    if (G is not { Busy: false } now) GD.Print($"monkey {i}: STUCK after {string.Join(", ", last)}"); else { await Do(["jank", "0.3"]); if (now.V.Over) { Main.ShowMenu(); await Frames(5); } else if (!now.Map.Playing && !now.Busy && (now.Get<HudTop>().GetParent<Control>() is var layer && (!layer.Visible || layer.Modulate.A < .9f))) GD.Print($"monkey {i}: the panels are gone after {string.Join(", ", last)}"); }
                }
                await Do(["where"]); break;
            }
            // strip SEAT TO: gives every province of that House to another one, so that it falls when the turn ends
            // settings: what is chosen now, as the game sees it
            case "settings": GD.Print($"settings: full {Settings.Full}, {Settings.Level}, ceremony {Settings.Rite}, notes {Teach.Hints}, {Main.FindChildren("*", "", true, false).OfType<Hints>().Count()} on the screen, window {GetWindow().Mode} {GetWindow().Size}, 3D {GetViewport().Scaling3DScale} {GetViewport().Msaa3D}, at most {Godot.Engine.MaxFps} pictures"); break;
            case "yield": G!.Match.Change4Test(s => { foreach (var r in s.Regions.Where(r => r.Owner == int.Parse(a[1]))) r.Owner = int.Parse(a[2]); }); break;
            case "public": G!.Match.Change4Test(s => s.RisingPublic = a.Length < 2 || a[1] != "no"); break;
            // sit: what a person does who takes the chair, with real clicks and keys: Ready, skips the replay, closes the introduction and answers whatever is asked with 1
            case "sit":
                await Do(["press", "Ready"]); await Frames(20); for (int i = 0; i < 60 && G!.Map.Playing; i++) { await Do(["key", "Space"]); await Frames(6); }
                for (int i = 0; i < 8 && G!.Busy; i++) { var all = Main.FindChildren("*", "", true, false).OfType<Button>().Where(b => b.IsVisibleInTree()).ToList(); if (all.Any(b => b.Text is "Ready" or "Continue")) break; await Do(all.Any(b => b.GetType().Name == "AnswerRow") ? ["answer", "1"] : ["key", "Escape"]); await Frames(4); }
                await Do(["where"]); break;
            case "type": foreach (char c in string.Join(' ', a.Skip(1))) { Input.ParseInputEvent(new InputEventKey { Unicode = c, Pressed = true }); await Frames(1); } break;
            case "follow":
            {
                // While somebody else has the file open it cannot be read. The next frame tries again.
                static string[] Lines(string file) { try { return System.IO.File.Exists(file) ? System.IO.File.ReadAllLines(file) : []; } catch (System.IO.IOException) { return []; } }
                for (int done = 0; ; await Frames(1)) foreach (var line in Lines(a[1]).Skip(done)) { done++; await Run(line); }
            }
            case "wait": await Frames(int.Parse(a[1])); break;
            // "sounds on" prints every sound when it begins, with the time and the frame (a film made with --write-movie runs in frames, and not by the clock), and "sounds" what is heard at this moment.
            case "sounds": if (a.Length > 1) { ulong from = Time.GetTicksMsec(); Ears.Listen4Test = a[1] == "on" ? s => GD.Print($"  sound {(Time.GetTicksMsec() - from) / 1000f:0.00} {s} (frame {Godot.Engine.GetFramesDrawn()})") : null; } else GD.Print($"heard: {string.Join(", ", Ears.Now?.Heard ?? [])}; music {Music.Current}; {Sfx.Read4Test}"); break;
            case "pick": GD.Print(G!.Map.PickTest()); break;
            // watch: waits until the replay is over, and says how long the program of the turn is and what asks for an answer
            case "watch":
            {
                string told = G!.Map.Program4Test; GD.Print($"turn {G.V.Turn}, program: {told}"); G.Map.Skip(); await Frames(3); GD.Print($"waits: {(G.Busy ? string.Join(" | ", G.FindChildren("*", "", true, false).OfType<Label>().Where(l => l.IsVisibleInTree() && l.GetThemeFontSize("font_size") >= 26).Select(l => l.Text).TakeLast(2)) : "nothing")}; decisions {string.Join(" ", G.V.Me.Decisions.Select(d => d.Key))}"); break;
            }
            case "settle": { int n = 0; do { await Frames(3); n += 3; } while (G is { } g && g.Map.Visible && (g.Map.Flying || !g.Map.Ready4Test) && n < 400); await Frames(8); break; }
            case "shot": await Frames(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(a[1]); break;
            case "film":
            {
                int n = int.Parse(a[2]), every = int.Parse(a[3]), across = a.Length > 4 ? int.Parse(a[4]) : 4, wide = 1920 / across; Image? sheet = null;
                for (int i = 0; i < n; i++)
                {
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var p = GetViewport().GetTexture().GetImage(); int high = wide * p.GetHeight() / p.GetWidth(); p.Resize(wide, high, Image.Interpolation.Bilinear); p.Convert(Image.Format.Rgb8);
                    sheet ??= Image.CreateEmpty(1920, high * ((n + across - 1) / across), false, Image.Format.Rgb8); sheet.BlitRect(p, new(0, 0, wide, high), new(i % across * wide, i / across * high)); await Frames(every);
                }
                sheet!.SavePng(a[1]); break;
            }
            // strip PATH PICTURES EVERY [ACROSS] [WIDE]: like film, but nothing is drawn between two pictures, which is many times faster without a graphics card. The time in between is about the real one, so that whatever loads in the background can keep up
            case "strip":
            {
                int n = int.Parse(a[2]), every = int.Parse(a[3]), across = a.Length > 4 ? int.Parse(a[4]) : 4, wide = (a.Length > 5 ? int.Parse(a[5]) : 1920) / across; Image? sheet = null;
                for (int i = 0; i < n; i++)
                {
                    RenderingServer.RenderLoopEnabled = true; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var p = GetViewport().GetTexture().GetImage(); int high = wide * p.GetHeight() / p.GetWidth(); p.Resize(wide, high, Image.Interpolation.Bilinear); p.Convert(Image.Format.Rgb8);
                    sheet ??= Image.CreateEmpty(wide * across, high * ((n + across - 1) / across), false, Image.Format.Rgb8); sheet.BlitRect(p, new(0, 0, wide, high), new(i % across * wide, i / across * high)); RenderingServer.RenderLoopEnabled = false; for (int k = 0; k < every; k++) { await Frames(1); OS.DelayMsec(10); }
                }
                RenderingServer.RenderLoopEnabled = true; sheet!.SavePng(a[1]); break;
            }
            // tales TURNS SEED: plays a match without pictures and prints every happening of the first seat about which the HC has no story
            case "tales":
            {
                var e = RedRising.Rules.Engine.NewMatch(new MatchConfig { Map = MapSize.System, Turns = 200, Seed = ulong.Parse(a[2]), Seats = [.. Enum.GetValues<HouseId>().Take(5).Select((h, i) => new Seat(h, i == 0))] }); int all = 0; var none = new List<string>(); var wide = new List<string>();
                for (int t = 0; t < int.Parse(a[1]) && !e.S.Over; t++)
                {
                    e.Resolve(All(e)); var v = e.View(0); foreach (var h in v.Happenings)
                    {
                        all++; if (!Broadcast.Of(v, h.Turn).Any(s => s.Facts.Contains(h.Text))) none.Add($"{h.Kind} {h.Detail} only {h.Only}: {h.Text}"); var x = HcLive.Find(v, h);
                        float w = Ui.Title.GetStringSize(x.Headline, fontSize: x.Channel == Channel.Society ? 36 : 32).X + 96; if (w > 700 && x.Channel != Channel.Net) wide.Add($"{w:0} {x.Channel} {x.Headline}");
                    }
                }
                GD.Print($"tales: {all} happenings, {none.Count} without a story"); foreach (var x in none.GroupBy(x => x.Split(':')[0]).OrderByDescending(g => g.Count())) GD.Print($"  {x.Count()} x {x.First()}"); foreach (var x in wide.Distinct().OrderDescending().Take(6)) GD.Print($"  wide {x}"); break;
            }
            case "over": { var at = G!.Map.Where(int.Parse(a[1])); if (at is { } p) await Do(["move", $"{p.X}", $"{p.Y}"]); break; }
            case "why": GD.Print($"why not: {G!.Why(new Order(Enum.Parse<OrderKind>(a[1])) { Region = int.Parse(a[2]), From = int.Parse(a[3]), Amount = int.Parse(a[4]), House = a.Length > 5 ? int.Parse(a[5]) : -1 })}"); break;
            case "lands": GD.Print($"you {G!.Seat} {G.V.Me.Id}: " + string.Join(" | ", G.V.Regions.GroupBy(r => r.Owner).OrderBy(g => g.Key).Select(g => $"{g.Key}: {string.Join(" ", g.Select(r => $"{r.Id} {Lore.Regions[r.Id].Name}"))}"))); break;   // who holds what
            // burn NAME: how much the processor works for one frame. Without a graphics card it does all the drawing, so this tells what the shaders cost
            case "burn":
            {
                var me = System.Diagnostics.Process.GetCurrentProcess(); await Frames(4); me.Refresh(); var was = me.TotalProcessorTime; await Frames(30); me.Refresh(); GD.Print($"burn {string.Join(' ', a.Skip(1))}: {(me.TotalProcessorTime - was).TotalMilliseconds / 30:0.0} ms a frame, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} draw calls, textures {Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1e6:0} MB"); break;
            }
            case "jank": { static string Made() => string.Join('/', new[] { Performance.Monitor.PipelineCompilationsCanvas, Performance.Monitor.PipelineCompilationsMesh, Performance.Monitor.PipelineCompilationsSurface, Performance.Monitor.PipelineCompilationsDraw, Performance.Monitor.PipelineCompilationsSpecialization }.Select(m => Performance.GetMonitor(m))); string had = Made(); int drawn = Godot.Engine.GetFramesDrawn(); var all = new List<double>(); var w = System.Diagnostics.Stopwatch.StartNew(); double was = 0; while (w.Elapsed.TotalSeconds < float.Parse(a[1])) { await Frames(1); all.Add(w.Elapsed.TotalMilliseconds - was); was = w.Elapsed.TotalMilliseconds; } GD.Print($"jank: {all.Count} frames, median {all.Order().ElementAt(all.Count / 2):0} ms, longest {string.Join(' ', all.OrderDescending().Take(8).Select(x => $"{x:0}"))} ms, {Godot.Engine.GetFramesDrawn() - drawn} drawn, pipelines {had} to {Made()}"); break; }
            case "hc": await HcTest4Test.Run(a, Main, Frames); break;   // pictures of the HC, see HcTest.cs
            case "quit": Main.Quit(); break;
            // Plays the tutorial: lesson <good|wrong|early|leave|help|sizes> [first chapter, or 0 to go on] [last chapter] [folder for pictures]
            case "lesson": { var t = this.Add(new TutorialTest { Main = Main, Way = a[1], Chapter = a.Length > 2 ? int.Parse(a[2]) - 1 : 0, Shots = a.Length > 4 && a[4] != "talk" ? a[4] : "", Talk = a.Contains("talk") }); await t.Play(a.Length > 3 ? int.Parse(a[3]) : 99); break; }
            // guide STEP [CHAPTER] : the lessons at one step, with everything prepared for it. guide steps : prints the names of all steps. guide finish : the page after the last one. guide note KEY : one of the notes in the first match
            case "guide":
                if (a.Length > 2 && a[1] != "note") { Main.Start(Teach.Lesson(int.Parse(a[2]) - 1)); await Frames(12); }
                if (a[1] == "steps") GD.Print("steps: ", G!.Guide!.Steps4Test); else if (a[1] == "note") { Teach.Hints = true; (G!.GetChildren().OfType<Hints>().FirstOrDefault() ?? G.Add(new Hints(G))).Show4Test(a[2]); } else if (a[1] == "finish") { LessonDialog.Finish(G!); await Frames(3); } else { G!.Guide!.Go4Test(a[1]); await Frames(30); GD.Print($"at {G.Guide.Now?.Id}: {G.Guide.NowWay?.Do}, aim {G.Guide.NowAt}, card {G.Guide.CardAt}"); } break;
            default: GD.PushError("unknown command " + a[0]); break;
        }
    }
}
#endif
#if DEBUG
/// <summary>Remembers the last error that Godot has written, so that a test can say what led to it.</summary>
public partial class Last4Test : Logger
{
    static string? last; static Last4Test? ears; public static string? Take() { if (ears == null) OS.AddLogger(ears = new()); var x = last; last = null; return x; }
    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> backtraces) { if (errorType != (int)ErrorType.Warning) last = (rationale == "" ? code : rationale).Split('\n')[0]; }
}
#endif
