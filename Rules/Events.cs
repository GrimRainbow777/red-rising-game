using System.Text.RegularExpressions;
namespace RedRising.Rules;

public sealed record EventOption(string Label, string Hint, Action<Engine, House, Decision> Apply)
{
    /// <summary>What this answer costs. A House that cannot pay cannot choose it. The last option of every event is free.</summary>
    public Price Price { get; init; }
    /// <summary>The event with which this answer may come back some turns later, or empty.</summary>
    public string Echo { get; init; } = "";
}
/// <summary>One thing that an answer changes. By is the amount, Who the Color it is about, or null, and Rest what stands behind the number. A part of the hint that names no amount comes as a whole, with By at 0.</summary>
public sealed record Change(string Name, double By, string Rest = "", Color? Who = null);
public sealed record EventInfo(string Key, string Title, string Text, Func<GameState, House, bool>? When, EventOption[] Options);

/// <summary>Moments that ask a player to choose. If a player gives no answer, the last option happens.</summary>
public static partial class Events
{
    static EventOption Opt(string label, string hint, Action<Engine, House> f, double credits = 0, double helium = 0, double influence = 0, string echo = "") =>
        new(label, hint, (e, h, _) => f(e, h)) { Price = new(0, credits, helium, influence), Echo = echo };
    static void Rising(Engine e, House h, double d) { foreach (var r in e.S.Regions.Where(r => r.Owner == h.Seat)) r.Rising = Math.Clamp(r.Rising + d, 0, 100); }

    [GeneratedRegex(@"^(?:(?<name>[A-Za-z ]+?) (?<n>[+-]\d+(\.\d+)?)(?<rest> .+)?|(?<n>[+-]\d+) (?<name>[a-z0-9-]+))$")] private static partial Regex Amount();
    /// <summary>
    /// Splits a hint such as "Red loyalty +7, Gold loyalty -5" into its parts. The price is left out, because it stands apart from them. A hint in full sentences comes back empty.
    /// Losses are those of this House, because some Houses and people take them harder.
    /// </summary>
    public static IEnumerable<Change> Changes(EventOption o, House me)
    {
        if (o.Hint.EndsWith('.')) yield break; (string, double)[] paid = [("credits", o.Price.Credits), ("helium-3", o.Price.Helium), ("influence", o.Price.Influence)];
        foreach (var part in o.Hint.Split(", "))
        {
            var m = Amount().Match(part); if (!m.Success) { yield return new(part, 0); continue; }
            string name = m.Groups["name"].Value, n = m.Groups["n"].Value; if (paid.Any(p => p.Item1 == name && p.Item2 > 0 && n == $"-{p.Item2:0}")) continue;
            double by = double.Parse(n, System.Globalization.CultureInfo.InvariantCulture); if (by < 0 && name == "standing") by = -Balance.Shame(me.Id, -by); if (name == "Their loyalty") by = me.Circle.MinBy(p => p.Loyalty)?.Feels(by) ?? by;
            yield return new(name, by, m.Groups["rest"].Value, Enum.GetValues<Color>().Cast<Color?>().FirstOrDefault(c => name.StartsWith(c + " ")));
        }
    }

    static string Stakes(int terms) { var s = Balance.Stakes(terms); return $"The winner gains {s.Fame:0} standing, {s.Influence:0} influence and {s.Gold:0} Gold loyalty. The loser drops {s.Shame:0} standing."; }
    /// <summary>True for a challenge to a duel, on either terms.</summary>
    public static bool IsDuel(string key) => key is "duel" or "yield";
    /// <summary>What a bombed city means for the rest of the match, and what an open ear is worth.</summary>
    const string Never = "never forgiven: the Rising grows faster in your land and no rebel makes terms with you";
    static readonly string Listen = $"see the Rising in all your provinces for {Balance.ListenTurns} turns while it grows";
    /// <summary>True for what another House or a discovery brings to the table. It has news of its own, so nobody is told twice.</summary>
    public static bool Brought(string key) => IsDuel(key) || key is "truce" or "guest" or "base" or "refuge" or "oath";
    /// <summary>True for every moment that never comes up by chance, because something has to happen before it.</summary>
    public static bool Special(string key) => Brought(key) || late.Contains(key);
    static readonly EventInfo[] later = Later();
    static readonly HashSet<string> late = [.. later.Select(e => e.Key)];
    /// <summary>True for a House with helium-3 to dig.</summary>
    static bool Digs(GameState s, House h) => s.Regions.Any(r => r.Owner == h.Seat && Lore.Regions[r.Id].Helium + r.Mines > 0);

    public static readonly EventInfo[] All =
    [
        new("duel", "A white glove", "A white glove lies on the marble in front of you. {house} has challenged your House to a duel to the death, before everyone who matters. The guests are already making room for the Bleeding Place, and a White has been sent for to bless it.", null,
        [
            new("Send our champion", Stakes(Balance.ToTheDeath) + " The loser dies, unless the winner shows mercy.", (e, h, d) => e.AnswerDuel(h, d, Balance.ToTheDeath)),
            new("Refuse", "You lose standing, and they gain a just cause for war.", (e, h, d) => e.RefuseDuel(d.FromHouse, h.Seat)),
        ]),
        new("yield", "A white glove", "A white glove lies on the marble in front of you. {house} has challenged your House to a duel, but only until one side yields. A White will bless the Bleeding Place, and a Yellow has been told to bring bandages.", null,
        [
            new("Send our champion", Stakes(Balance.ToAYield) + " Nobody dies.", (e, h, d) => e.AnswerDuel(h, d, Balance.ToAYield)),
            new("Refuse", "You lose standing, and they gain a just cause for war.", (e, h, d) => e.RefuseDuel(d.FromHouse, h.Seat)),
        ]),
        new("oath", "On both knees", "The music stops. Somebody whom nobody has invited walks through the middle of your hall and goes down on both knees in front of your chair. {lancer} has no land, no family that anyone here has heard of, and {talent}. The offer is a blade and a whole life. All it asks for is your hands on a bowed head, and one word. The old families have put down their glasses.", null,
        [
            new("Lay your hands on their head, and say: rise", $"A lancer in waiting, Gold loyalty -{Balance.OathGold:0}, loyalty -{Balance.OathProud:0} among the proud in your circle", (e, h, d) => e.TakeOath(h, d)),
            new("Say that this hall has blades enough", $"Gold loyalty +{Balance.OathRefused:0}, they may kneel to a rival", (e, h, d) => e.RefuseOath(h, d)),
        ]),
        new("base", "A door in the rock", "Your informants have followed a food cart that nobody would sign for. Behind a pump room {place} there is a door that is on no map, and behind the door are bunks, radios and a printing press. This is where the Rising is led from. They do not know yet that they have been found.", null,
        [
            Opt("Storm it tonight", $"-{Balance.StormPrice:0} credits, +{Balance.StormFame:0} standing, the Rising -{Balance.StormRelief:0} in every province and slower from now on, Red loyalty -{Balance.StormHurt:0}", (e, h) => e.StormBase(h, false), credits: Balance.StormPrice),
            Opt("One bomb from orbit", $"-{Balance.BombPrice:0} credits, the Rising -{Balance.BombRelief:0} in every province, -{Balance.BombShame:0} standing, Red loyalty -{Balance.BombRed:0}, {Never}", (e, h) => e.BombBase(h, false), credits: Balance.BombPrice),
            Opt("Knock, and offer terms", $"The Rising -{Balance.PactRelief:0} in your provinces, Red loyalty +{Balance.PactLoyalty:0}, Gold loyalty -{Balance.PactGold:0}, it moves and lives on", (e, h) => e.BargainWithBase(h, false)),
            Opt("Close the door, and listen", Listen, (e, h) => e.ListenAtBase(h)),
        ]),
        new("refuge", "The city that is on no map", "The lift goes down for eleven minutes. Then the rock {place} opens, and there is a sky of stone with lamps in it. Below it lie streets, washing lines, a market without money, and more people than your informants could count: whole townships that were struck from the lists. The maps say that this mine was emptied three hundred years ago. Nobody down there has looked up yet.", null,
        [
            Opt("Send the legions in", $"-{Balance.TownStormPrice:0} credits, -{Balance.TownStormLegions} legions, +{Balance.TownStormFame:0} standing, the Rising -{Balance.TownStormRelief:0} in every province and slower from now on, Red loyalty -{Balance.TownStormHurt:0}", (e, h) => e.StormBase(h, true), credits: Balance.TownStormPrice),
            Opt("Bring the rock down on it from orbit", $"-{Balance.TownBombPrice:0} credits, the Rising -{Balance.TownBombRelief:0} in every province, -{Balance.TownBombShame:0} standing, Gold loyalty +{Balance.TownBombGold:0}, Red loyalty -{Balance.TownBombRed:0}, {Never}", (e, h) => e.BombBase(h, true), credits: Balance.TownBombPrice),
            Opt("Walk down alone, and ask for terms", $"The Rising -{Balance.TownPactRelief:0} in your provinces, Red loyalty +{Balance.TownPactLoyalty:0}, Gold loyalty -{Balance.TownPactGold:0}, they move and live on", (e, h) => e.BargainWithBase(h, true)),
            Opt("Go back up, and say nothing", Listen, (e, h) => e.ListenAtBase(h)),
        ]),
        new("guest", "A guest at the door", "{house} offers more than a promise. They would send {guest} to live in your house, eat at your table, and be the first to pay if their word is broken. While the guest is with you, neither side could attack the other {until}.", null,
        [
            new("Open the door", "The fighting stops for longer than any other truce would hold. Whoever breaks it pays twice.", (e, h, d) => e.AcceptGuest(d.FromHouse, h.Seat, d.Person)),
            new("Send the guest back", "There is no truce, and nobody is offended for long.", (e, h, d) => e.RefuseGuest(d.FromHouse, h.Seat, d.Person)),
        ]),
        new("truce", "An offer of truce", "{house} offers a truce. Neither side could attack the other for some time.", null,
        [
            new("Accept", "The fighting stops, and the war no longer wears your people down. When the truce runs out you are at peace, not at war. A claim to the seat ends it at once.", (e, h, d) => e.AcceptTruce(d.FromHouse, h.Seat)),
            new("Refuse", "The war goes on, and both sides can attack.", (e, h, d) => e.RefuseTruce(d.FromHouse, h.Seat)),
        ]),
        new("collapse", "The tunnel at the ninth level", "A clawDrill struck a gas pocket, and forty miners are behind the rubble. The overseers say that digging them out will cost a week of quota.", Digs,
        [
            Opt("Dig them out", "-10 helium-3, Red loyalty +9", (e, h) => h.Mood(Color.Red).AddLoyalty(9), helium: 10, echo: "collapse_gift"),
            Opt("Seal the tunnel", "Red loyalty -6, the Rising +3 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(-6); Rising(e, h, 3); }, echo: "collapse_knock"),
        ]),
        new("song", "The forbidden song", "A young Red was heard singing the forbidden song in the Common, and the whole shift stood still. Nobody joined in, and nobody stopped it. The law of the Society demands a rope.", null,
        [
            Opt("Let the song be forgotten", "Red loyalty +7, Gold loyalty -5", (e, h) => { h.Mood(Color.Red).AddLoyalty(7); h.Mood(Color.Gold).AddLoyalty(-5); }, echo: "song_spreads"),
            Opt("Follow the law", "Red fear +18, Red loyalty -5, the Rising +3 in your provinces, Gold loyalty +4", (e, h) => { h.Mood(Color.Red).AddFear(18); h.Mood(Color.Red).AddLoyalty(-5); Rising(e, h, 3); h.Mood(Color.Gold).AddLoyalty(4); }, echo: "song_place"),
        ]),
        new("ledger", "Two sets of books", "Your Coppers have found that a Silver banking family has been cheating you for years. The family offers a generous settlement.", null,
        [
            Opt("Take the settlement", "+30 credits, Copper loyalty -8", (e, h) => { h.Credits += 30; h.Mood(Color.Copper).AddLoyalty(-8); }, echo: "ledger_again"),
            Opt("Prosecute them", "Copper loyalty +12, +6 influence, Silver loyalty -6", (e, h) => { h.Mood(Color.Copper).AddLoyalty(12); h.Influence += 6; h.Mood(Color.Silver).AddLoyalty(-6); }, echo: "ledger_verdict"),
        ]),
        new("captain", "The captain who said no", "A Blue captain refused to fire on a crowded dock. The dock was saved, and so were the smugglers hiding there.", null,
        [
            Opt("Honor the captain", "Blue loyalty +12, Gray loyalty -5", (e, h) => { h.Mood(Color.Blue).AddLoyalty(12); h.Mood(Color.Gray).AddLoyalty(-5); }, echo: "captain_sails"),
            Opt("Strip the captain's rank", "Blue fear +15, Blue loyalty -8", (e, h) => { h.Mood(Color.Blue).AddFear(15); h.Mood(Color.Blue).AddLoyalty(-8); }, echo: "captain_flies"),
        ]),
        new("barracks", "Empty mess halls", "Grays in three barracks have gone unpaid for a month. A centurion has come to ask, politely, where the money went.", null,
        [
            Opt("Pay every one of them", "-15 credits, Gray loyalty +12", (e, h) => h.Mood(Color.Gray).AddLoyalty(12), credits: 15, echo: "barracks_watch"),
            Opt("Remind them of their oath", "Gray loyalty -8, Gray fear +12", (e, h) => { h.Mood(Color.Gray).AddLoyalty(-8); h.Mood(Color.Gray).AddFear(12); }, echo: "barracks_rifles"),
        ]),
        new("gala", "An invitation to a gala", "The oldest families of the Society are gathering for a night of music and hidden knives. Everyone will notice who comes, and who does not.", (s, h) => !Balance.Plain(h.Id),
        [
            Opt("Arrive in splendor", "-25 credits, +10 influence, Gold loyalty +5", (e, h) => { h.Influence += 10; h.Mood(Color.Gold).AddLoyalty(5); }, credits: 25),
            Opt("Stay with your troops", "Gray loyalty +8, -3 standing", (e, h) => { h.Mood(Color.Gray).AddLoyalty(8); e.Shame(h, 3); }),
        ]),
        new("heirloom", "A quarrel over precedence", "Two of your bannermen claim the same seat at your right hand. Neither will sit until you choose.", null,
        [
            Opt("Seat the older family", "Gold loyalty +7, Silver loyalty -4", (e, h) => { h.Mood(Color.Gold).AddLoyalty(7); h.Mood(Color.Silver).AddLoyalty(-4); }),
            Opt("Make them duel for it", "+5 standing, Gold loyalty -5", (e, h) => { h.Standing = Math.Min(100, h.Standing + 5); h.Mood(Color.Gold).AddLoyalty(-5); }),
        ]),
        new("pirate", "The voice in the static", "For eleven seconds a pirate broadcast filled every screen in your cities. It asked one question: who digs, and who eats?", (s, h) => s.Turn > s.Config.Turns / 5,
        [
            Opt("Answer it with bread", "-18 credits, Red loyalty +7, the Rising -6 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(7); Rising(e, h, -6); }, credits: 18),
            Opt("Hunt the broadcasters", "-8 influence, the Rising -6 in your provinces", (e, h) => Rising(e, h, -6), influence: 8),
            Opt("Pretend it never happened", "The Rising +6 in your provinces", (e, h) => Rising(e, h, 6)),
        ]),
        new("quarterly", "Luna wants more", "A Copper from Luna arrives with a sealed letter. Sovereigns come and go, but the old fleets still burn helium-3, and your House is expected to provide it.", (s, h) => s.Regions.Count <= Lore.Citadel || s.Regions[Lore.Citadel].Owner is var o && o != h.Seat && o != Region.Rebels,
        [
            Opt("Pay in full", "-14 helium-3, +7 standing", (e, h) => h.Standing = Math.Min(100, h.Standing + 7), helium: 14),
            Opt("Send excuses", "-6 standing, Copper loyalty +4", (e, h) => { e.Shame(h, 6); h.Mood(Color.Copper).AddLoyalty(4); }, echo: "quarterly_interest"),
        ]),
        new("ambition", "A private word", "Your {ambitious} asks for a moment alone. The words are courteous. The meaning is that others are paying better.", (s, h) => h.Circle.Any(p => p.Loyalty < 50),
        [
            Opt("Give generously", "-15 credits, their loyalty +20", (e, h) => h.Circle.MinBy(p => p.Loyalty)?.AddLoyalty(20), credits: 15),
            Opt("Remind them who they serve", "Their loyalty -6, Gold fear +10", (e, h) => { h.Circle.MinBy(p => p.Loyalty)?.AddLoyalty(-6); h.Mood(Color.Gold).AddFear(10); }),
        ]),
        new("dockstrike", "The docks go quiet", "Nobody has lifted a crate since morning. The dockers want bread at the price of last year, and somebody has painted a scythe on the largest crane. The Silvers who own the cargo would like to know what you are waiting for.", null,
        [
            Opt("Give them the price of last year", "Red loyalty +8, Silver loyalty -6", (e, h) => { h.Mood(Color.Red).AddLoyalty(8); h.Mood(Color.Silver).AddLoyalty(-6); }),
            Opt("Have the Grays walk them back to work", "+15 credits, Red fear +15, Red loyalty -8", (e, h) => { h.Credits += 15; h.Mood(Color.Red).AddFear(15); h.Mood(Color.Red).AddLoyalty(-8); }, echo: "dockstrike_fire"),
        ]),
        new("deserter", "A name in exchange for a life", "A captured courier of the Sons of Ares offers to talk. In return, they want their family moved far away from here.", (s, h) => s.Regions.Any(r => r.Owner == h.Seat && r.Rising > 25),
        [
            Opt("Make the bargain", "-10 credits, see the Rising in all your provinces for 5 turns", (e, h) => { foreach (var r in e.S.Regions.Where(r => r.Owner == h.Seat)) h.Watched[r.Id] = Math.Max(h.Watched[r.Id], e.S.Turn + 5); }, credits: 10),
            Opt("No bargains with rebels", "Gold loyalty +4, Red loyalty -5", (e, h) => { h.Mood(Color.Gold).AddLoyalty(4); h.Mood(Color.Red).AddLoyalty(-5); }),
        ]),
        new("laurel", "The same clan again", "One clan has won the Laurel every quarter that anyone can remember, and the food that comes with it. This time the others weighed their own helium-3 before they handed it in.", (s, h) => !h.Has("laurel") && Digs(s, h),
        [
            Opt("Give it to the clan that earned it", "Red loyalty +8, Copper loyalty -5", (e, h) => { h.Mood(Color.Red).AddLoyalty(8); h.Mood(Color.Copper).AddLoyalty(-5); }),
            Opt("Announce the usual winner", "Red loyalty -6, Copper loyalty +4, the Rising +3 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(-6); h.Mood(Color.Copper).AddLoyalty(4); Rising(e, h, 3); }),
        ]),
        new("pitvipers", "Pitvipers in the new tunnel", "The heat of a new tunnel has drawn a nest of pitvipers. The Helldivers will go in anyway if they are told to. They always do.", Digs,
        [
            Opt("Smoke out the nest first", "-8 helium-3, Red loyalty +8", (e, h) => h.Mood(Color.Red).AddLoyalty(8), helium: 8),
            Opt("Keep the drills turning", "+8 helium-3, Red loyalty -7, Red fear +5", (e, h) => { h.Helium += 8; h.Mood(Color.Red).AddLoyalty(-7); h.Mood(Color.Red).AddFear(5); }),
        ]),
        new("carver", "The carver downstairs", "Your Grays have found a Violet who carves more than statues. People go in with one Sigil on their hands and come out with another. It fools a tired clerk and no scanner, for nobody can truly turn one Color into another. The Board of Quality Control wants a name by morning.", null,
        [
            Opt("Let the carver vanish", "-6 influence, Red loyalty +7, Gray loyalty +3", (e, h) => { h.Mood(Color.Red).AddLoyalty(7); h.Mood(Color.Gray).AddLoyalty(3); }, influence: 6),
            Opt("Give the Board its name", "Copper loyalty +6, Red loyalty -5, Red fear +6", (e, h) => { h.Mood(Color.Copper).AddLoyalty(6); h.Mood(Color.Red).AddLoyalty(-5); h.Mood(Color.Red).AddFear(6); }),
        ]),
        new("institute", "A child too many", "One of your bannermen has gone down on both knees, in private, which they never do. The youngest child of the family has been admitted to the Institute with a miserable score. Everyone knows why the weak ones are let in, and that they do not live through the first night. A word from you would keep the child at home.", null,
        [
            Opt("Have the name taken off the list", "-18 credits, Gold loyalty +9", (e, h) => h.Mood(Color.Gold).AddLoyalty(9), credits: 18),
            Opt("Tell them that nobody is excused", "+4 standing, Gold loyalty -6", (e, h) => { h.Standing = Math.Min(100, h.Standing + 4); h.Mood(Color.Gold).AddLoyalty(-6); }),
        ]),
        new("obsidians", "Snow on their boots", "A ship from the pole has brought Obsidians who have never seen a city. They have been taught that Golds are gods, and they are waiting for one to speak. The trader who brought them has a warm coat, a permit from the Board of Quality Control, and a price.", (s, h) => !s.TruthTold,
        [
            Opt("Take them as your guard", "-22 credits, Gold loyalty +7, Red fear +10", (e, h) => { h.Mood(Color.Gold).AddLoyalty(7); h.Mood(Color.Red).AddFear(10); }, credits: 22),
            Opt("Send the ship back", "Gray loyalty +6, Gold loyalty -4", (e, h) => { h.Mood(Color.Gray).AddLoyalty(6); h.Mood(Color.Gold).AddLoyalty(-4); }),
        ]),
        new("luxury", "Crates from the Core", "A Silver from Luna has sent you furniture with gold leaf, forty Pinks to polish it, and a card that says a House of your rank should live like one. Your children have never seen so much of anything. They are waiting to hear what you will call it.", (s, h) => h.Id == HouseId.Raa,
        [
            Opt("Sell all of it, and send the people home free", "+18 credits, Red loyalty +4, Silver loyalty -6", (e, h) => { h.Credits += 18; h.Mood(Color.Red).AddLoyalty(4); h.Mood(Color.Silver).AddLoyalty(-6); }),
            Opt("Send it back unopened", "+4 standing, Gold loyalty +4, Silver loyalty -4", (e, h) => { h.Standing = Math.Min(100, h.Standing + 4); h.Mood(Color.Gold).AddLoyalty(4); h.Mood(Color.Silver).AddLoyalty(-4); }),
        ]),
        new("stranger", "Boots at the door", "Somebody took off a pair of wet boots at your door and asked for shelter, and your youngest said yes before anyone could ask for a name. The name is on a list from Luna. Nobody touches a guest under your roof, and the ship that wants this one is already in orbit.", (s, h) => h.Id == HouseId.Raa,
        [
            Opt("A guest is a guest", "Gold loyalty +8, -10 influence", (e, h) => h.Mood(Color.Gold).AddLoyalty(8), influence: 10),
            Opt("Give them a ship and a head start", "Gold loyalty +4, Blue loyalty +4, Copper loyalty -5", (e, h) => { h.Mood(Color.Gold).AddLoyalty(4); h.Mood(Color.Blue).AddLoyalty(4); h.Mood(Color.Copper).AddLoyalty(-5); }),
        ]),
        new("bloodprice", "A debt of blood", "A young Gold of your House has killed a guest in a duel that was meant to end with a yield. The mother of the guest did not ask for money. She spat blood on your doorstep, which is how a feud is declared, and a feud outlives everybody who is in it.", null,
        [
            Opt("Kneel at the funeral, and pay for it", "-20 credits, +6 standing", (e, h) => h.Standing = Math.Min(100, h.Standing + 6), credits: 20),
            Opt("Say that the duel was fair", "Gold loyalty +6, -5 standing", (e, h) => { h.Mood(Color.Gold).AddLoyalty(6); e.Shame(h, 5); }, echo: "bloodprice_child"),
        ]),
        new("shortweight", "Light cargo", "Every hauler that leaves your docks is a little lighter than its papers. The captains, the clerks and the Silvers who insure the cargo all seem to know why.", null,
        [
            Opt("Weigh everything twice", "+10 helium-3, Silver loyalty -7, Copper loyalty -3", (e, h) => { h.Helium += 10; h.Mood(Color.Silver).AddLoyalty(-7); h.Mood(Color.Copper).AddLoyalty(-3); }),
            Opt("Ask for a share", "+16 credits, Copper loyalty -7", (e, h) => { h.Credits += 16; h.Mood(Color.Copper).AddLoyalty(-7); }),
        ]),
        new("sect", "Raised together", "A crew of young Blues has finished its schooling. They grew up in one sect, they finish each other's sentences, and your officers want to split them between nine ships.", null,
        [
            Opt("Give them a ship of their own", "Blue loyalty +10, Gold loyalty -4", (e, h) => { h.Mood(Color.Blue).AddLoyalty(10); h.Mood(Color.Gold).AddLoyalty(-4); }),
            Opt("Send them where they are needed", "Blue loyalty -7, Gray loyalty +4", (e, h) => { h.Mood(Color.Blue).AddLoyalty(-7); h.Mood(Color.Gray).AddLoyalty(4); }),
        ]),
        new("opera", "An opera about nobody", "The new opera tells of a House that burned its own city to keep it. Its Violet composer swears that it is about nobody. The tenor wears your colors.", (s, h) => !Balance.Plain(h.Id),
        [
            Opt("Attend, and applaud", "+10 influence, Gold loyalty -5", (e, h) => { h.Influence += 10; h.Mood(Color.Gold).AddLoyalty(-5); }),
            Opt("Close the opera house", "Gold loyalty +4, Silver loyalty -5", (e, h) => { h.Mood(Color.Gold).AddLoyalty(4); h.Mood(Color.Silver).AddLoyalty(-5); }),
        ]),
        new("fever", "A fever below", "A fever is climbing up from the lowest level. The Yellows have enough medicine for everyone who matters, and they would like to know who that is.", null,
        [
            Opt("Buy enough for all of them", "-22 credits, Red loyalty +8, the Rising -4 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(8); Rising(e, h, -4); }, credits: 22),
            Opt("Start at the top", "Silver loyalty +5, Red loyalty -7, the Rising +4 in your provinces", (e, h) => { h.Mood(Color.Silver).AddLoyalty(5); h.Mood(Color.Red).AddLoyalty(-7); Rising(e, h, 4); }, echo: "fever_list"),
        ]),
        new("slingblades", "Forty wet walls", "The same mark appeared on forty walls in one night: a slingBlade, the curved knife of the mines, in red paint. By dawn people were walking past it very slowly.", (s, h) => s.Turn > s.Config.Turns / 4,
        [
            Opt("Paint over it before breakfast", "-10 credits, the Rising -3 in your provinces", (e, h) => Rising(e, h, -3), credits: 10),
            Opt("Put a Gray at every wall", "Red fear +12, Red loyalty -4, Gray loyalty -3", (e, h) => { h.Mood(Color.Red).AddFear(12); h.Mood(Color.Red).AddLoyalty(-4); h.Mood(Color.Gray).AddLoyalty(-3); }),
        ]),
        .. later,
    ];
    static readonly Dictionary<string, EventInfo> named = All.ToDictionary(e => e.Key);
    public static EventInfo Of(string key) => named[key];
}
