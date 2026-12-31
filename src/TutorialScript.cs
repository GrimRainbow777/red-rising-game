using Godot;
using RedRising.Rules;
using static RedRising.Rules.Tutorial;
using Caste = RedRising.Rules.Color;
using Engine = RedRising.Rules.Engine;

namespace RedRising;

/// <summary>The lessons, in the order in which they are taught. One idea for each step, and never more words than fit into one breath.</summary>
public partial class Guide
{
    public static readonly (string Name, string Icon, string Goal, string Learned)[] Chapters =
    [
        ("Look around", "globe", "Turn the globe, and find your way between the worlds.", "Drag, zoom, and the way to other worlds."),
        ("Take a province", "attack", "Read a province, attack it, and end your first turn.", "Attacks show their odds. Orders wait until the turn ends."),
        ("Fill the vaults", "credits", "Earn credits and helium-3, and make them grow.", "Sell for today, build mines and markets for tomorrow."),
        ("The six Colors", "loyalty", "Keep the people working who carry your House.", "Loyalty lasts, fear is quick. Together they need 60."),
        ("The Rising", "rising", "Find the rebels before they find you.", "Informants see it, relief calms it, a crackdown breaks it."),
        ("Win friends", "influence", "Win land and laws without a single shot.", "Influence wins minor Houses and makes laws."),
        ("Your inner circle", "circle", "Keep three gifted people loyal, or at least busy.", "The right office and a reward prevent a betrayal."),
        ("The rival", "rivals", "Duel, declare war, call the Iron Rain, and make peace.", "A just cause, a fort, the Iron Rain, and a truce in time."),
        ("The claim", "claim", "Take Agea, claim the ArchGovernor's seat, and hold it.", "Land, Agea, standing and willing Golds. Then hold on."),
    ];
    /// <summary>What the end of a chapter brings. It pays for what the next one asks for.</summary>
    static readonly Dictionary<int, Price> Gifts = new() { [1] = new(0, 15), [2] = new(0, 10, 5), [3] = new(0, 10), [4] = new(0, 0, 0, 15), [5] = new(0, 0, 0, 10), [6] = new(0, 0, 5, 10), [7] = new(0, 20, 0, 15) };

    // ------------------------------------------------------------ what the steps are made of

    int making; Node Panel => g.Get<SidePanel>();
    Step Put(Step s) { s.Chapter = making; steps.Add(s); return s; }
    /// <summary>Something that is only told, with a frame around what it is about.</summary>
    Step Tell(string id, Func<string> say, params Way[] at) => Put(new() { Id = id, Say = say, Ways = () => at });
    Step Tell(string id, string say, params Way[] at) => Tell(id, () => say, at);
    /// <summary>Something that the player does on the screen, without giving an order.</summary>
    Step Try(string id, string say, Func<bool> done, params Way[] ways) => Put(new() { Id = id, Say = () => say, Done = done, Ways = () => ways });
    /// <summary>An order. It is done when one like it stands among the plans.</summary>
    Step Give(string id, Func<string> say, Func<Order?> plan, Func<Order, bool> like, Func<IEnumerable<Way>> ways) => Put(new() { Id = id, Say = say, Plan = plan, Done = () => g.Orders.Any(like), Skip = () => plan() == null, Ways = ways, Panel = true, Remark = () => null });
    /// <summary>The end of a turn. When a plan it builds on is taken back, the guide returns to the step that made it.</summary>
    Step End(string id, string say, params string[] needs) => Put(new()
    {
        Id = id, Say = () => say, EndsTurn = true, Done = () => V.Turn > L.Since, Ways = () => [Leave(), Question(), new("Press End turn.", () => EndButton)],
        Back = () => V.Turn > L.Since ? null : needs.FirstOrDefault(n => steps.Find(s => s.Id == n) is { } s && s.At == V.Turn && !s.Done!() && s.Skip?.Invoke() != true),
    });
    /// <summary>The last word of a chapter.</summary>
    void Close(string id, string say, string gift = "") => Put(new() { Id = id, Say = () => say, Title = Chapters[making].Name + ": done", Gift = gift, Next = making == Chapters.Length - 1 ? "Finish" : "Go on" });

    /// <summary>A question that was put aside comes back before the turn can end.</summary>
    Way Question() => new("Go back to the question.", () => Press("Return to the decision"), () => Press("Return to the decision") != null);
    /// <summary>A window that covers the map has to be closed first.</summary>
    Way Leave() => new("Close this window.", () => Press("Close"), () => g.Window != null);
    Way On(int region) => new($"Click {Lore.InText(region)}.", When: () => g.Selected != region, Province: region);
    /// <summary>An order on the panel of a province: go there, open the tab, press the button.</summary>
    IEnumerable<Way> At(int region, string tab, string button, string say) => [Leave(), On(region), new(say, () => Press(button, Panel), () => Press(button, Panel) != null), new(g.Get<SidePanel>().Marching && tab == "Army" ? "The march you opened is in the way. Click Army to put it aside." : $"Open the {tab} tab.", () => Press(tab, Panel))];
    bool Mine(int r) => V.IsMine(r);
    /// <summary>The province a lesson is about when the player holds it, or else another one of theirs.</summary>
    int Own(int wish, Func<RegionInfo, double>? best = null) => Mine(wish) ? wish : V.Mine.Select(r => Lore.Regions[r.Id]).OrderByDescending(best ?? (r => V.Regions[r.Id].Troops ?? 0)).First().Id;
    RivalView Rival => V.Rivals[0]; string Them => Game.HouseName(Rival.Seat); GameScreen Game => g;
    static string First(Person? p) => p == null ? "someone" : WindowParts.FirstName(p);
    RedRising.Rules.Mood Mood(Caste c) => V.Me.Mood(c);

    // ------------------------------------------------------------ attacks

    static bool Army(Order o) => o.Kind is OrderKind.March or OrderKind.IronRain;
    /// <summary>The odds of everything that is already on its way to a province.</summary>
    double Odds(int target) => g.Orders.Any(o => Army(o) && o.Region == target) ? Balance.Forecast(V, new(OrderKind.March) { Region = target }, g.Orders, Hud.Ahead(V, g.Orders).Me) ?? 0 : 0;
    IEnumerable<int> Doors(int target) => V.Links(target).Where(Mine).OrderByDescending(r => Checker.Free(V, g.Orders, r));
    /// <summary>Makes sure that the legions next door are enough: fresh ones join them, and the guard over there is smaller than people say.</summary>
    bool Muster(GameState s, int target, int least)
    {
        var doors = s.Links(target).Select(r => s.Regions[r]).Where(r => r.Owner == V.Seat).ToList(); if (doors.Count == 0) return false; var (from, more, thinner) = Tutorial.Muster(s, target, least); if (more > 0) gift = Helpers(more, from);
        // The march may burn helium-3, and nobody should fail for want of it.
        var me = s.Houses[V.Seat]; double fuel = doors.Sum(r => Balance.PriceOf(me, new(OrderKind.March) { From = r.Id, Region = target, Amount = r.Troops }).Helium), left = Checker.Left(V, g.Orders).Helium; if (fuel > left) me.Helium += Math.Ceiling(fuel - left);
        return thinner || more > 0 || fuel > left;
    }
    static string InWords(int n) => n < 7 ? new[] { "No", "One", "Two", "Three", "Four", "Five", "Six" }[n] : $"{n}";
    static string Helpers(int n, int region) => $"{InWords(n)} {(n == 1 ? "legion has" : "legions have")} come to {Lore.InText(region)} to help.";
    void Send(int target) { foreach (int r in Doors(target).ToList()) if (Odds(target) < .9 && Checker.Free(V, g.Orders, r) is > 0 and var n) g.Give(new(OrderKind.March) { From = r, Region = target, Amount = n }); }
    /// <summary>Everybody who can go is on the way. More cannot be asked for, whatever the odds are.</summary>
    bool Sent(int target) => g.Orders.Any(o => Army(o) && o.Region == target) && Doors(target).All(r => Checker.Free(V, g.Orders, r) < 1);
    bool Won(int target) => Mine(target);
    Step Attack(string id, Func<string> say, Func<int> target, int least) => Put(new()
    {
        Id = id, Say = say, Panel = true, Skip = () => target() < 0 || Won(target()), Done = () => target() < 0 || Won(target()) || Odds(target()) >= .9 || Sent(target()), Set = s => target() >= 0 && Muster(s, target(), least), Help = () => Send(target()),
        Ways = () => target() is var t && t < 0 ? [] : [Leave(), On(t), new(Striking is Button b ? $"Press “{Words(b)}”." : "", () => Striking, () => Striking != null), new("Choose where to march from.", () => Press("Attack from", Panel) ?? Press("Attack", Panel))],
        Remark = () => g.Orders.Any(o => o.Region == target()) && Odds(target()) is var p && p < .9 && remarkLeft <= 0 ? $"{p * 100:0}% is brave, dominus. I prefer dull and certain. Send more legions along." : null,
    });
    /// <summary>Raises legions in a province, a few of them for the asking.</summary>
    Step Raise(string id, Func<string> say, Func<int> where, int most = 5) => Give(id, say, () => Enumerable.Range(1, most).Reverse().Select(n => new Order(OrderKind.Recruit) { Region = where(), Amount = n }).FirstOrDefault(o => g.Why(o) == null, new(OrderKind.Recruit) { Region = where(), Amount = 1 }), o => o.Kind == OrderKind.Recruit && o.Region == where(), () => At(where(), "Army", "Raise ", "Press the button to raise legions."));

    // ------------------------------------------------------------ places

    bool InCity => g.City >= 0; Control? VisitButton => Find(Panel, c => Named(c, "Visit"));
    /// <summary>A name in the line under the map that says where the player is.</summary>
    Control? Path(string name) => Press(name, g.Get<HudPath>());

    // ------------------------------------------------------------ the lessons

    void Write()
    {
        void Chapter(int n) => making = n;

        Chapter(0);
        Tell("hello", "Welcome home, dominus. I am Festus, the Copper who keeps the keys, the books and the secrets of this House. I have served three generations of Golds and buried two. Let us try to keep you.").Next = "Let us try";
        Tell("goal", "The ArchGovernor of Mars is dead, and his city has no master. Whoever holds Agea and enough land may claim his seat. I have already dusted it for you.", new Way("", Province: Lore.Agea));
        Try("turn", "This is Mars, dominus. It turns for you, which is more than it did for most people.", () => Dragged > 160, new Way("Hold the left mouse button and drag the globe.")).Globe = true;
        Try("zoom", "Come closer. The view goes wherever the pointer is. The number under a name counts the legions on guard there.", () => Wheeled > 2, new Way("Point at Mars and turn the mouse wheel.")).Globe = true;
        Try("worlds", "There are other worlds, and people fight over all of them. Take one look, so that you know what you are missing.", () => g.Map.Current == null && !g.Map.Flying, new Way("Click All worlds. Turning the wheel back far enough does it too.", () => Press("The Solar System", g.Get<HudWorlds>()), () => g.Map.Current != null), new Way("")).Help = () => g.Map.ShowWorld(null);
        var red = Try("back", "Large, is it not? Drag it about, and hold the right button to go around the Sun. A click on a world flies you there. In this match we only need the red one.", () => g.Map.Current == World.Mars && !g.Map.Flying, new Way("Click Mars, down here or in the sky.", () => Press("Mars", g.Get<HudWorlds>()), () => g.Map.Current != World.Mars), new Way("")); red.Globe = true; red.Help = () => g.Map.ShowWorld(World.Mars);
        Close("look-done", "You can find your way around, dominus. Half of the Golds I know keep a Blue for that.");

        Chapter(1);
        Try("own", "The golden lion marks your land. You hold two provinces, and that is not many. Look at one of them.", () => g.Selected == Argyre, On(Argyre)).Help = () => g.Select(Argyre, true);
        Tell("card", "This panel tells you everything about a province. The first number counts its legions. Legions hold land, and legions take land.", new Way("", () => Find(Panel, c => c is RichBox && c.TooltipText.StartsWith("Legions"))?.GetParent<Control>())).Panel = true;
        var visit = Try("visit", "Numbers are dull, dominus. People live here, and most of them work for you. Go down and see them.", () => InCity, On(Argyre), new Way("Press this button. The V key does it too, and so does a double click on the city once you are close.", () => VisitButton, () => g.Map.Diving < 0), new Way("")); visit.Skip = () => g.Selected != Argyre || VisitButton == null; visit.Help = () => g.EnterCity(Argyre); visit.Panel = true;
        var home = Try("visited", "This is your city. Drag to walk through it, hold the right button to look around, and turn the wheel to come closer. Stay as long as you like. This line shows where you are, and every name in it leads back there.", () => !InCity && g.Map.Diving < 0, new Way("When you have seen enough, click Mars here or press Backspace.", () => Path("Mars"), () => InCity), new Way("")); home.Skip = () => !InCity; home.Bright = true; home.Help = () => g.LeaveCity();
        Try("target", () => $"West of it lies Lykos: rich in helium-3, the fuel of every fleet, and guarded by {(V.Regions[Lykos].Troops == 1 ? "one tired legion" : $"{InWords(V.Regions[Lykos].Troops ?? 2).ToLower()} tired legions")}.", () => g.Selected == Lykos, On(Lykos)).Help = () => g.Select(Lykos, true);
        Attack("odds", () => "You always see the odds before you attack. The slider sends more legions, and more legions make better odds. 100% is my favorite number.", () => Lykos, 5);
        Tell("plans", () => $"Nothing has happened yet. This is only a plan, and the small round arrow takes it back. Most orders use one command, and you have {InWords(Balance.Commands(V)).ToLower()} each turn.", new Way("", () => g.Get<HudOrders>()));
        End("first-end", "When a turn ends, all Houses act at the same moment. Then you see what came of it.", "odds");
        var taken = Tell("taken", "Lykos is yours. Force cost us a few legions and some standing, which is our good name. There are kinder ways. I will come to them.", new Way("", Province: Lykos)); taken.Back = () => Won(Lykos) ? null : "odds";
        Raise("raise", () => "All your legions left Argyre. An empty province is an invitation, and people here accept invitations.", () => Own(Argyre));
        End("raise-end", "Raised legions cost credits and helium-3. They stand guard as soon as the turn ends.", "raise");
        Close("take-done", "Your first province, dominus. They will mention it in Agea, over dinner, with raised eyebrows.", "The MineMagistrate of Lykos sends greetings: 15 credits.");

        Chapter(2);
        Try("credits", "Credits pay for almost everything. The small green number is what the next turn brings. Every number up here explains itself when you rest the pointer on it.", () => Rested(Find(g.Get<HudTop>(), c => c.Name == "credits")), new Way("Rest the pointer here for a moment, and read.", () => Find(g.Get<HudTop>(), c => c.Name == "credits"))).Hover = true;
        var sell = Give("sell", () => "Reds dig helium-3, and ships burn it. You have more than you need. Luna always buys, and it sells too, at twice the price.", () => new(OrderKind.Sell) { Amount = 10 }, o => o.Kind == OrderKind.Sell, () => [new("Press the button to sell some.", () => Press("Sell for"), () => Press("Sell for") != null), new("Click helium-3.", () => Find(g.Get<HudTop>(), c => c.Name == "helium"))]); sell.Panel = false;
        Give("mine", () => "Selling helps today. A mine digs more helium-3 on every turn from now on, so early is better than late.", () => new(OrderKind.Build) { Region = Own(Lykos), Works = Works.Mines }, o => o is { Kind: OrderKind.Build, Works: Works.Mines }, () => At(Own(Lykos), "Build", "Mines", "Press Mines."));
        Give("market", () => "A market does the same for credits. Hellas has furnaces that burn all night, and workers with nowhere to spend their pay.", () => new(OrderKind.Build) { Region = Own(Hellas), Works = Works.Markets }, o => o is { Kind: OrderKind.Build, Works: Works.Markets }, () => At(Own(Hellas), "Build", "Markets", "Press Markets."));
        End("vault-end", "One building each turn in a province, and three of a kind at most. That is enough for today.", "sell", "mine", "market");
        Close("vault-done", "The vaults are filling, dominus. I can hear the difference when I knock.", "The merchants of Hellas send 10 credits and 5 helium-3.");

        Chapter(3);
        Tell("hc", "This small screen is new to you, but not to anybody else: the HC. It repeats what all of Mars has seen, and a click on it opens the whole broadcast. Believe half of it, dominus. Finding out which half is my work.", Leave(), new Way("", () => g.Get<HudCast>())).Skip = () => V.Turn < 2;
        Tell("colors", "Everyone is born into a Color, dominus, and mine is Copper. Golds lead, Silvers earn, Coppers file, Blues fly, Grays fight, Reds dig. If one of them stops, so does its work.", new Way("", () => g.Get<HudColors>()));
        var silver = Try("silver", "Your Silvers are slowing down, and your credits slow down with them.", () => g.Get<HudColors>().Open == Caste.Silver, new Way("Click Silver.", () => Press("Silver: "))); silver.Set = s => Sour(s, Caste.Silver); silver.Help = () => g.Get<HudColors>().Show(Caste.Silver);
        Tell("hold", $"The solid part is loyalty, and the thin lines behind it are fear. Together they are your hold on a Color. Below {RedRising.Rules.Mood.Willing}, the last mark on the bar, they work less. Far below it they stop.", new Way("", () => Find(g.Get<HudColors>(), c => c.TooltipText.StartsWith("What holds them")) ?? Press("Silver: ")));
        Give("favor", () => "A favor buys loyalty, and loyalty lasts. But every favor annoys another Color, and it says which one.", () => new(OrderKind.Favor) { Color = Caste.Silver }, o => o.Kind == OrderKind.Favor, () => Person(Caste.Silver, "Favor", "Press Favor.")).Panel = false;
        var frighten = Give("fear", () => "The other way is fear. It is quick and costs no credits. It also fades, and one lost battle can break it overnight.", () => new(OrderKind.Intimidate) { Color = Caste.Blue }, o => o.Kind == OrderKind.Intimidate, () => Person(Caste.Blue, "Intimidate", "Press Intimidate.")); frighten.Panel = false; frighten.Set = s => Sour(s, Caste.Blue);
        var quota = Give("quota", () => "Reds dig your helium-3, and the quota says how hard. A merciful one brings less of it, and fewer Reds who whisper at night.", () => new(OrderKind.SetQuota) { Quota = Quota.Merciful }, o => o.Kind == OrderKind.SetQuota && o.Quota == Quota.Merciful, () => Person(Caste.Red, "Merciful", "Choose Merciful.")); quota.Panel = false; quota.Skip = () => V.Me.Quota == Quota.Merciful; quota.Remark = () => g.Orders.Any(o => o is { Kind: OrderKind.SetQuota, Quota: Quota.Brutal }) && remarkLeft <= 0 ? "Brutal? They will dig faster, and they will remember who asked. Merciful, for now." : null;
        End(AfterColors, "The bars already show what your orders will change. Now let it happen.", "favor", "fear", "quota");
        var tunnel = Try("event", "Some matters do not wait. Every answer says what it costs and what it brings. No answer is free, and none is wrong.", () => V.Me.Decisions.All(d => g.Orders.Any(o => o.Kind == OrderKind.Answer && o.Decision == d.Id)), Question(), new Way("Choose an answer.")); tunnel.OnDialog = true; tunnel.Help = () => { if (V.Me.Decisions.FirstOrDefault() is { } d) { g.Give(new(OrderKind.Answer) { Decision = d.Id, Choice = Events.Of(d.Key).Options.Length - 1 }); g.NextDecision(); } };
        Put(new() { Id = "colors-done", Say = () => (g.Orders.Any(o => o is { Kind: OrderKind.Answer, Choice: 0 }) ? "They are digging. I will have soup sent down." : "As you wish, dominus. They will remember it, and so shall I.") + " From here on every button is open to you. I will only point.", Title = Chapters[3].Name + ": done", Gift = "The Coppers have found 10 credits in the wrong drawer.", Next = "Go on" });

        Chapter(4);
        Give("spies", () => "Reds who are treated badly stop singing and start planning. We call it the Rising. It hides, and only informants find it.", () => new(OrderKind.Informants) { Region = Bread }, o => o.Kind == OrderKind.Informants, () => At(Bread, "People", "Informants", "Press Informants."));
        End(AfterInformants, "They listen here and in the provinces next door. Tomorrow we know more.", "spies");
        var seen = Tell("seen", () => $"The Rising stands at {V.Regions[Bread].Rising ?? 48:0}%. From {Balance.UprisingFrom:0}%, the second mark, it can rise against you: a strike if you are lucky, masked raiders if you are not, and at worst a massacre that takes the province. Two things prevent that.", On(Bread), new Way("", () => Find(Panel, c => c is RichBox && c.TooltipText.StartsWith("The Rising")))); seen.Panel = true; seen.Set = s => { bool more = Unrest(s); if (V.Me.Watched[Bread] >= V.Turn) return more; s.Houses[V.Seat].Watched[Bread] = V.Turn + 5; if (Boots >= 0) s.Houses[V.Seat].Watched[Boots] = V.Turn + 5; return true; };
        Give("relief", () => "The first way is bread. Relief calms a province, and people remember who sent it.", () => new(OrderKind.Relief) { Region = Bread }, o => o.Kind == OrderKind.Relief, () => At(Bread, "People", "Relief", "Press Relief."));
        Give("crackdown", () => $"The second way is boots. A crackdown does more, but below {Balance.CrackdownFrom:0}% it punishes the innocent, and that makes rebels.", () => Boots < 0 || g.Orders.Any(o => o.Kind == OrderKind.Relief && o.Region == Boots) ? null : new(OrderKind.Crackdown) { Region = Boots }, o => o.Kind == OrderKind.Crackdown, () => At(Boots, "People", "Crackdown", "Press Crackdown."));
        End(AfterUnrest, "Bread and boots, both on their way. Other rulers were less careful, as you may see.", "relief", "crackdown");
        var revolt = Tell("revolt", () => $"That was Tharsis. Nobody sent bread there. If rebels ever hold {V.RebelLimit} provinces, every House loses. Including ours.", new Way("", Province: Tharsis)); revolt.Skip = () => V.Regions[Tharsis].Owner != Region.Rebels;
        Attack("retake", () => "Nobody blames you for fighting rebels. Winning a province back even raises your standing.", () => V.Regions[Tharsis].Owner is Region.Rebels or Region.Minor ? Tharsis : -1, 5);
        var flags = End("retake-end", "I will have the good flags brought down from the attic.", "retake"); var again = flags.Back!; flags.Back = () => V.Turn > L.Since && V.Regions[Tharsis].Owner == Region.Rebels ? "retake" : again();
        Close("rising-done", "Look early, feed them early, and you will seldom need the boots. They have a hidden base, too, somewhere under a mine. Good informants may find the door one day.", "Three frightened Houses send you their regards: 15 influence.");

        Chapter(5);
        Tell("influence", "Influence is what others owe you. It buys what credits cannot: informants, friends, laws, and in the end the seat itself.", Leave(), new Way("", () => Find(g.Get<HudTop>(), c => c.Name == "influence")));
        var court = Give("court", () => $"{Lore.Holder(Friend)} is tired of standing alone {Lore.Where(Friend)}. I have known their steward for thirty years. One visit will do.", () => Friend < 0 ? null : new(OrderKind.Court) { Region = Friend }, o => o.Kind == OrderKind.Court, () => At(Friend, "Win over", $"Court {Lore.Holder(Friend)}", $"Press Court {Lore.Holder(Friend)}.")); court.Set = s => { if (Friend < 0) return false; var f = s.Regions[Friend].Favor; double want = Balance.CourtGoal - Balance.CourtGain(s.Houses[V.Seat], Friend) + 6; if (f[V.Seat] >= want) return false; f[V.Seat] = want; return true; };
        Give("reform", () => "Influence also makes laws. Each reform lasts for the whole match. It pleases some Colors and offends others.", () => Lore.Reforms.FirstOrDefault(r => r.Key == "laurel" && !V.Me.Has(r.Key)) is { } law ? new(OrderKind.Reform) { Key = law.Key } : null, o => o.Kind == OrderKind.Reform,
            () => [new("Press Reforms in the top bar.", () => Press("Reforms", g.Get<HudTop>()), () => g.Window == null), Wrong<ReformsWindow>(), new($"Proclaim the {Lore.Reform("laurel").Name}. It suits a House with mines.", () => Find(g, c => c is ActionRow && c.TooltipText.Contains(Lore.Reform("laurel").Text)))]).Panel = false;
        End("friends-end", "A friend and a law, and nobody had to bleed for either.", "court", "reform");
        Close("friends-done", "A minor House kneels to you, dominus, and brings its garrison along. This was the kinder way I spoke of.", "New friends bring gifts: 10 influence.");

        Chapter(6);
        // The Politico is unhappy from the first look at the three.
        bool Neglect(GameState s) { if (s.Houses[V.Seat].Holder(Office.Politico) is not { } p || !L.Once("neglected")) return false; p.Loyalty = Math.Min(p.Loyalty, 31); return true; }
        var three = Try("circle", "You rule through three people. They are gifted, well dressed and armed. Let us have a look at them.", () => g.Window is CircleWindow, Wrong<CircleWindow>(), new Way("Press Circle in the top bar.", () => Press("Inner circle", g.Get<HudTop>()))); three.Set = Neglect; three.Help = () => g.Open(new CircleWindow());
        Tell("offices", "Each office needs one skill, and it is the bright dial: Command for the Imperator, who leads your legions, Cunning for the Politico, Blade for the Heir, who fights your duels.", Circle(new Way("", () => Find(g, c => c is RichBox && c.TooltipText.StartsWith("Imperator")))));
        Give("offices-swap", () => $"{First(V.Me.Holder(Office.Imperator))} is a duelist who leads your legions. {First(V.Me.Holder(Office.Heir))} is a commander who fights your duels. Each wants the other's office.", () => Swap is { } p ? new(OrderKind.Appoint) { Person = p.Id, Office = Office.Imperator } : null, o => o.Kind == OrderKind.Appoint,
            () => Circle(new Way($"Make {First(Swap)} your Imperator.", () => Find(g, c => c is ActionRow && c.TooltipText.StartsWith("Make Imperator") && Swap is { } p && c.TooltipText.Contains(p.Name + " and"))))).Panel = false;
        var reward = Give("reward", () => $"{Sad?.Name} feels forgotten: loyalty {Hud.Points(Sad?.Loyalty ?? 0)}. Below {Balance.Breaking:0}, people in this room begin to sell things. A reward helps, and the others notice it.", () => Sad is { } p ? new(OrderKind.Reward) { Person = p.Id } : null, o => o.Kind == OrderKind.Reward,
            () => Circle(new Way($"Reward {First(Sad)}.", () => Find(g, c => c is ActionRow && c.TooltipText.Contains("A public honor for " + Sad?.Name))))); reward.Panel = false; reward.Set = Neglect;
        End(AfterCircle, "Our people are happy, or polite enough to pretend. Not every House takes such care.", "offices-swap", "reward");
        var sold = Tell("betrayal", () => $"There it is. The Politico of {Them} has sold every secret to us. We now see all their garrisons, and they see an empty chair.", Leave(), new Way("", Province: Their)); sold.Skip = () => Their < 0;
        Close("circle-done", "That is what a neglected Politico does, dominus. A lancer of another family takes the empty chair. They always do. Look in on yours now and then.", "The secrets sell well: 5 helium-3 and 10 influence.");

        Chapter(7);
        Try("rivals", () => $"{Them} wants what you want, dominus, and one of you will be disappointed. Know them first.", () => g.Window is RivalsWindow, Wrong<RivalsWindow>(), new Way("Press Rivals in the top bar.", () => Press("Rival Houses", g.Get<HudTop>()))).Help = () => g.Open(new RivalsWindow());
        Tell("standing", $"Standing is your good name. Victories raise it, scandals and unjust wars lower it. Without {Balance.ClaimStanding:0} of it, nobody takes a claim seriously.", Rivals(new Way("", () => Find(g, c => c is RichBox && c.TooltipText.StartsWith("Standing\nHow")))));
        var duel = Give("duel", () => $"Their champion has a Blade of {Champion?.Blade}, and yours has {V.Me.Holder(Office.Heir)?.Blade}. You choose the terms. To the death, more is at stake. Until one yields, everybody goes home. Let us be civilized.", () => Rival.Alive && Champion != null && Rival.Relation != Relation.Truce && V.Me.DuelReady <= V.Turn ? new(OrderKind.Duel) { House = Rival.Seat, Choice = Balance.ToAYield } : null, o => o.Kind == OrderKind.Duel, () => Rivals(new Way($"Press {RedRising.Odds.DuelName(Balance.ToAYield)}.", () => Press(RedRising.Odds.DuelName(Balance.ToAYield))))); duel.Panel = false;
        duel.Set = s => { var mine = s.Houses[V.Seat].Holder(Office.Heir); var theirs = s.Houses[1].Holder(Office.Heir); if (mine == null || theirs == null || mine.Blade >= theirs.Blade + 6) return false; mine.Blade = Math.Max(mine.Blade, 9); theirs.Blade = Math.Min(theirs.Blade, 3); return true; };
        Give("bribe", () => $"Their people can be bought. Below {Balance.Breaking:0} loyalty they may turn on their House. If your agents are caught, it costs standing and gives {Them} a just cause for war.", () => Rival.Alive && Rival.Circle.Count > 0 ? new(OrderKind.Suborn) { House = Rival.Seat, Person = Rival.Circle[0].Id } : null, o => o.Kind == OrderKind.Suborn, () => Rivals(new Way("Bribe one of them.", () => Press("Bribe")))).Panel = false;
        Give("fort", () => "They live next door. A fort makes defenders stronger, and the time to build one is before it is needed.", () => Fort < 0 ? null : new(OrderKind.Build) { Region = Fort, Works = Works.Forts }, o => o is { Kind: OrderKind.Build, Works: Works.Forts }, () => At(Fort, "Build", "Forts", "Press Forts."));
        End(AfterRivals, "A challenge, a bribe and a wall. My mother would have called that a good day.", "duel", "bribe", "fort");
        var war = Give("war", () => Rival.HasCause ? "Look at that: we caught them bribing one of ours. That is a just cause. War now costs you nothing, and nobody will blame you." : "You can only attack a House you are at war with. Without a just cause a war costs influence, standing and the good will of your Golds.", () => Rival.Alive && Rival.Relation == Relation.Peace ? new(OrderKind.DeclareWar) { House = Rival.Seat } : null, o => o.Kind == OrderKind.DeclareWar,
            () => Rivals(new Way("Press Declare war.", () => Press("Declare war")))); war.Panel = false; war.Set = s => { if (!L.Once("cause")) return false; s.Houses[V.Seat].Cause[1] = true; return true; };
        Raise("guard", () => $"They will come to {Lore.InText(Border)} first. Put more legions behind your walls.", () => Border);
        End("war-end", "War tires your people a little every turn. Start it when you are ready, and end it when you have what you wanted.", "war", "guard");
        var fought = Tell("duelled", () => V.Happenings.FirstOrDefault(h => h.Kind == HappeningKind.Duel) is { } h ? (h.Success == (h.Attacker == V.Seat) ? "Your champion has won, and all of Mars has watched. That is what an Heir is for." : "Your champion has lost. It happens to the best, and apparently to ours. Standing returns with time.") : "", Leave()); fought.Skip = () => V.Happenings.All(h => h.Kind != HappeningKind.Duel);
        var rain = Put(new() { Id = "rain", Panel = true, Say = () => $"No road leads to {Lore.InText(Prey)}. The Iron Rain needs none. Your legions fall from orbit and fight {(Balance.RainBonus - 1) * 100:0}% better. It burns helium-3, and the fleet must rest afterwards. In larger matches the fleet has to lie over that world first.",
            Plan = () => Prey >= 0 && Rival.Relation == Relation.War && V.Me.RainReady <= V.Turn && Launch() is { Amount: > 0 } o ? o : null, Ways = () => [Leave(), On(Prey), new(Falling is { } b ? $"Press “{Words(b)}”." : "", () => Falling, () => Falling != null), new("Open the Iron Rain.", () => Press("Iron Rain", Panel), () => Press("Iron Rain", Panel) != null), new("Open the Attack tab.", () => Press("Attack", Panel))] });
        rain.Skip = () => rain.Plan!() == null; rain.Done = () => g.Orders.Any(o => o.Kind == OrderKind.IronRain); rain.Set = s => { if (Prey < 0 || g.Orders.Any(o => o.Kind == OrderKind.IronRain)) return false; var (from, more) = Cloud(s, Prey, Border); if (more > 0) gift = Helpers(more, from); return true; };
        End(AfterRain, $"The sky will be loud tonight. {Lore.InText(Tharsis)} should expect visitors as well.", "rain");
        var fended = Tell("fended", () => V.Happenings.Any(h => h.Kind == HappeningKind.Battle && h.Defender == V.Seat && !h.Success) ? "They came for us, and the walls held. Whoever attacks a fort counts twice, and buries the difference." : "They thought better of it. That is the other thing a fort is for.", Leave()); fended.Skip = () => Rival.Relation != Relation.War;
        Give("truce", () => "You have what you wanted, and your people are tired. The best moment to offer a truce is right after a victory.", () => Rival.Alive && Rival.Relation == Relation.War && !V.Me.Claiming && !Rival.Claiming ? new(OrderKind.OfferTruce) { House = Rival.Seat } : null, o => o.Kind == OrderKind.OfferTruce, () => Rivals(new Way("Press Offer a truce.", () => Press("Offer a truce")))).Panel = false;
        End("truce-end", "They answer on the next turn. I expect them to be gracious. It is so much cheaper.", "truce");
        Close("rival-done", "You have fought a war, dominus, and stopped in time. Most of the portraits upstairs managed only the first part.", "The spoils: 20 credits and 15 influence.");

        Chapter(8);
        Tell("four", () => $"A claim needs four things: {V.ClaimRegions} provinces, Agea among them, {Balance.ClaimStanding:0} standing, and willing Golds. This line keeps count. Click it later for every way to win or lose.", Leave(), new Way("", () => g.Get<HudGoal>()));
        Tell("ends", "A match can end in other ways. When the last turn is over, the Senate names the strongest House. And whoever takes the last province of every rival has nobody left to argue with.", new Way("", () => Find(g.Get<HudTop>(), c => c is RichBox && c.TooltipText.StartsWith("Turn "))));
        var golds = Give("golds", () => "Golds decide who stands up when you enter a room. They are hard to keep, so do them a favor first.", () => new(OrderKind.Favor) { Color = Caste.Gold }, o => o.Kind == OrderKind.Favor && o.Color == Caste.Gold, () => Person(Caste.Gold, "Favor", "Press Favor.")); golds.Panel = false; golds.Skip = () => Mood(Caste.Gold).Hold >= 70;
        var muster = Raise("muster", () => "Agea's guard has not been paid for months, and half of it has gone home. Gather your legions next to the city.", () => Own(Lykos)); muster.Skip = () => Won(Lore.Agea); muster.Set = s => { var a = s.Regions[Lore.Agea]; if (a.Owner != Region.Minor || a.Troops <= 5) return false; (a.Troops, a.Forts) = (5, Math.Min(a.Forts, 1)); return true; };
        var second = Raise("muster-two", () => "Columns from several provinces fight as one army. Argyre lies next to Agea as well.", () => Own(Argyre)); second.Skip = () => Won(Lore.Agea) || !Mine(Argyre) || g.Orders.Any(o => o.Kind == OrderKind.Recruit && o.Region == Own(Argyre));
        End("muster-end", "Tomorrow, then. I will have the banners pressed.", "muster").Skip = () => Won(Lore.Agea);
        Attack("agea", () => "It is time, dominus. One column may not be enough, so send them from every side. The odds count all of them together.", () => Won(Lore.Agea) ? -1 : Lore.Agea, 9);
        var storm = End("agea-end", "Twelve gates in that wall, and nobody left who is paid to close them.", "agea"); storm.Skip = () => Won(Lore.Agea);
        var land = Attack("land", () => $"Agea is yours. A claim needs {V.ClaimRegions} provinces, and you hold {V.Mine.Count()}. {(Next1 >= 0 ? $"{Lore.InText(Next1)} is the easiest one from here." : "")}", () => V.Mine.Count() >= V.ClaimRegions ? -1 : Next1, 5); land.Back = () => Won(Lore.Agea) ? null : "agea";
        var landEnd = End("land-end", "One more flag. I am running out of poles.", "land"); landEnd.Skip = () => V.Mine.Count() >= V.ClaimRegions; landEnd.Done = () => V.Turn > L.Since && V.Mine.Count() >= V.ClaimRegions; var back = landEnd.Back!; landEnd.Back = () => V.Turn > L.Since && V.Mine.Count() < V.ClaimRegions ? "land" : back();
        var claim = Give("claim", () => "Everything is there: the land, the city, the name, and the Golds. Say it aloud. Every rival may attack you for it, and every truce with you ends.", () => V.Me.Claiming ? null : new(OrderKind.PressClaim), o => o.Kind == OrderKind.PressClaim, () => [Leave(), new($"Claim {V.Prize}.", () => Press($"Claim {V.Prize}", g.Get<HudGoal>()) ?? g.Get<HudGoal>())]); claim.Panel = false;
        claim.Back = () => V.Me.Claiming ? null : !Won(Lore.Agea) ? "agea" : V.Mine.Count() < V.ClaimRegions ? "land" : null; claim.Set = s => { var me = s.Houses[V.Seat]; if (Checker.ClaimProblem(V) == null) return false; me.Standing = Math.Max(me.Standing, Balance.ClaimStanding + 3); var m = me.Mood(Caste.Gold); while (m.Obedience != Obedience.Willing) m.AddLoyalty(1); gift = "I have had a quiet word with the Golds."; return true; };
        End("claim-end", "Stand up straight. They are all looking.", "claim").Skip = () => V.Me.Claiming;
        var walls = Give("walls", () => $"Now hold Agea and {V.ClaimRegions} provinces for {Math.Max(1, V.ClaimHold - V.Me.ClaimTurns)} more turns. Everybody will want the city, so make it stronger.", () => !Won(Lore.Agea) || V.Regions[Lore.Agea].Forts >= Balance.MaxWorks ? null : new(OrderKind.Build) { Region = Lore.Agea, Works = Works.Forts }, o => o is { Kind: OrderKind.Build, Works: Works.Forts } or { Kind: OrderKind.Recruit }, () => At(Lore.Agea, "Build", "Forts", "Press Forts.")); walls.Back = () => V.Me.Claiming ? null : "claim";
        Put(new() { Id = WhileClaiming, EndsTurn = true, Done = () => false, Back = () => V.Me.Claiming ? null : "claim", Ways = () => [Leave(), Question(), new("Press End turn.", () => EndButton)],
            Say = () => Math.Max(0, V.ClaimHold - V.Me.ClaimTurns) switch { <= 1 => "This is the last turn. Whatever happens tonight, dominus, it was an honor to carry your coat.", 2 => "Two more turns. Use your commands as you see fit: legions, forts, a favor. I will only watch, and worry.", var n => $"{InWords(n)} turns. " + (V.Mine.Count() > V.ClaimRegions ? "Do not empty your provinces now, and do not lose Agea. Everything else can be mended." : "We have no province to spare, so leave legions in every one of them. Agea matters most.") } });
    }

    // ------------------------------------------------------------ who and where

    int Bread => Troubled([.. V.Mine.Select(r => r.Id)]).Bread; int Boots => Troubled([.. V.Mine.Select(r => r.Id)]).Boots;
    /// <summary>A minor House next door that may be courted.</summary>
    int Friend => V.Regions[Elysium].Owner == Region.Minor && V.Borders(Elysium) ? Elysium : V.Regions.Where(r => r.Owner == Region.Minor && r.Id != V.Throne && V.Borders(r.Id)).Select(r => r.Id).FirstOrDefault(-1);
    /// <summary>Whoever would rather be Imperator, and leads better than the one who is.</summary>
    Person? Swap => V.Me.Holder(Office.Heir) is { } h && V.Me.Holder(Office.Imperator) is { } p && h.Command > p.Command ? h : null;
    Person? Sad => V.Me.Holder(Office.Politico) ?? V.Me.Circle.MinBy(p => p.Loyalty);
    Person? Champion => Rival.Circle.FirstOrDefault(p => p.Office == Office.Heir);
    int Their => V.Regions.Where(r => r.Owner == Rival.Seat).OrderByDescending(r => r.Id == Acidalia).Select(r => r.Id).FirstOrDefault(-1);
    /// <summary>The province of the player that the rival can reach.</summary>
    int Border => V.Mine.Where(r => V.Links(r.Id).Any(l => V.Regions[l].Owner == Rival.Seat)).OrderByDescending(r => r.Id == Tharsis).Select(r => r.Id).FirstOrDefault(Own(Argyre));
    int Fort => V.Regions[Border].Forts < Balance.MaxWorks ? Border : -1;
    /// <summary>A province of the rival that no road leads to, or else any of them. The last one is spared, because the match would end with it.</summary>
    int Prey => Rival.Regions < 2 ? -1 : V.Regions.Where(r => r.Owner == Rival.Seat).OrderBy(r => V.Borders(r.Id)).ThenByDescending(r => r.Id == Acidalia).Select(r => r.Id).FirstOrDefault(-1);
    /// <summary>The Iron Rain with as many legions as it takes, or with all that can go.</summary>
    Order Launch()
    {
        int from = V.Mine.OrderByDescending(r => Checker.Free(V, g.Orders, r.Id)).First().Id, free = Checker.Free(V, g.Orders, from); Order Of(int n) => new(OrderKind.IronRain) { From = from, Region = Prey, Amount = n }; var me = Hud.Ahead(V, g.Orders).Me;
        return Enumerable.Range(1, Math.Max(0, free)).Select(Of).FirstOrDefault(o => Balance.Forecast(V, o, g.Orders, me) >= .99, Of(free));
    }
    /// <summary>The next province to take when land is missing: rebels first, then the smallest guard.</summary>
    int Next1 => V.Regions.Where(r => r.Owner is Region.Minor or Region.Rebels && V.Borders(r.Id)).OrderBy(r => r.Owner != Region.Rebels).ThenBy(r => (r.Troops ?? 9) + 2 * r.Forts).Select(r => r.Id).FirstOrDefault(-1);
    /// <summary>Lets a Color slow down a little, so that there is something to mend.</summary>
    static bool Sour(GameState s, Caste c) { var m = s.Houses[Me].Mood(c); if (m.Obedience != Obedience.Willing) return false; while (m.Hold >= RedRising.Rules.Mood.Willing - 3) { m.AddLoyalty(-1); m.AddFear(-1); } return true; }

    Step Try(string id, Func<string> say, Func<bool> done, params Way[] ways) { var s = Try(id, "", done, ways); s.Say = say; return s; }
    /// <summary>The row of a Color, and a button in it.</summary>
    /// <summary>What stands on a button. The rows of the panels carry it as the first line of their tooltip.</summary>
    static string Words(Control c) => c is Button { Text: not "" } b ? b.Text : c.TooltipText.Split('\n')[0];
    /// <summary>The button that sends an attack off. It says where the legions go and how many of them.</summary>
    Control? Striking => Find(Panel, c => c is ActionRow && Words(c) is var w && w.StartsWith("Attack ") && w.Contains(" with "));
    /// <summary>The button that lets the Iron Rain fall. The ones that choose where it comes from begin with the same word.</summary>
    Control? Falling => Find(Panel, c => c is ActionRow && Words(c).StartsWith("Launch "));
    IEnumerable<Way> Person(Caste c, string button, string say) => [Leave(), new(say, () => Press(button, g.Get<HudColors>()), () => g.Get<HudColors>().Open == c), new($"Click {c}.", () => Press($"{c}: "))];
    /// <summary>Another window than the one that is needed stands open.</summary>
    Way Wrong<T>() where T : GameWindow => new("Close this window.", () => Press("Close"), () => g.Window is not (null or T));
    Way[] Circle(params Way[] then) => [Wrong<CircleWindow>(), new("Press Circle in the top bar.", () => Press("Inner circle", g.Get<HudTop>()), () => g.Window == null), .. then];
    Way[] Rivals(params Way[] then) => [Wrong<RivalsWindow>(), new("Press Rivals in the top bar.", () => Press("Rival Houses", g.Get<HudTop>()), () => g.Window == null), .. then];
}
