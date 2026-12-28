namespace RedRising.Rules;

public sealed record EventOption(string Label, string Hint, Action<Engine, House, Decision> Apply)
{
    /// <summary>What this answer costs. A House that cannot pay cannot choose it. The last option of every event is free.</summary>
    public Price Price { get; init; }
}
public sealed record EventInfo(string Key, string Title, string Text, Func<GameState, House, bool>? When, EventOption[] Options);

/// <summary>Moments that ask a player to choose. If a player gives no answer, the last option happens.</summary>
public static class Events
{
    static EventOption Opt(string label, string hint, Action<Engine, House> f, double credits = 0, double helium = 0, double influence = 0) =>
        new(label, hint, (e, h, _) => f(e, h)) { Price = new(0, credits, helium, influence) };
    static void Rising(Engine e, House h, double d) { foreach (var r in e.S.Regions.Where(r => r.Owner == h.Seat)) r.Rising = Math.Clamp(r.Rising + d, 0, 100); }

    /// <summary>True for a House with helium-3 to dig.</summary>
    static bool Digs(GameState s, House h) => s.Regions.Any(r => r.Owner == h.Seat && Lore.Regions[r.Id].Helium + r.Mines > 0);

    public static readonly EventInfo[] All =
    [
        new("duel", "A razor uncoils", "{house} has challenged your House to a duel with razors, in front of everyone who matters. The guests are already making room.", null,
        [
            new("Send our champion", "The winner gains 9 standing and 8 influence. The loser drops 8 standing, and 1 time in 3 they die.", (e, h, d) => e.FightDuel(d.FromHouse, h.Seat)),
            new("Refuse", "You lose standing, and they gain a just cause for war.", (e, h, d) => e.RefuseDuel(d.FromHouse, h.Seat)),
        ]),
        new("truce", "An offer of truce", "{house} offers a truce. Neither side could attack the other for some time.", null,
        [
            new("Accept", "The fighting stops, and the war no longer wears your people down.", (e, h, d) => e.AcceptTruce(d.FromHouse, h.Seat)),
            new("Refuse", "The war goes on.", (e, h, d) => e.RefuseTruce(d.FromHouse, h.Seat)),
        ]),
        new("collapse", "The tunnel at the ninth level", "A clawDrill struck a gas pocket, and forty miners are behind the rubble. The overseers say that digging them out will cost a week of quota.", Digs,
        [
            Opt("Dig them out", "-10 helium-3, Red loyalty +9", (e, h) => h.Mood(Color.Red).AddLoyalty(9), helium: 10),
            Opt("Seal the tunnel", "Red loyalty -9, the Rising +5 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(-9); Rising(e, h, 5); }),
        ]),
        new("song", "The forbidden song", "A young Red was heard singing the forbidden song in the common, and hundreds joined in. The law of the Society demands a rope.", null,
        [
            Opt("Let the song be forgotten", "Red loyalty +7, Gold loyalty -5", (e, h) => { h.Mood(Color.Red).AddLoyalty(7); h.Mood(Color.Gold).AddLoyalty(-5); }),
            Opt("Follow the law", "Red fear +18, Red loyalty -8, the Rising +7 in your provinces", (e, h) => { h.Mood(Color.Red).AddFear(18); h.Mood(Color.Red).AddLoyalty(-8); Rising(e, h, 7); }),
        ]),
        new("ledger", "Two sets of books", "Your Coppers have found that a Silver banking family has been cheating you for years. The family offers a generous settlement.", null,
        [
            Opt("Take the settlement", "+35 credits, Copper loyalty -8", (e, h) => { h.Credits += 35; h.Mood(Color.Copper).AddLoyalty(-8); }),
            Opt("Prosecute them", "Copper loyalty +10, Silver loyalty -8, Silver fear +10", (e, h) => { h.Mood(Color.Copper).AddLoyalty(10); h.Mood(Color.Silver).AddLoyalty(-8); h.Mood(Color.Silver).AddFear(10); }),
        ]),
        new("captain", "The captain who said no", "A Blue captain refused to fire on a crowded dock. The dock was saved, and so were the smugglers hiding there.", null,
        [
            Opt("Honor the captain", "Blue loyalty +12, Gray loyalty -5", (e, h) => { h.Mood(Color.Blue).AddLoyalty(12); h.Mood(Color.Gray).AddLoyalty(-5); }),
            Opt("Strip the captain's rank", "Blue fear +15, Blue loyalty -8", (e, h) => { h.Mood(Color.Blue).AddFear(15); h.Mood(Color.Blue).AddLoyalty(-8); }),
        ]),
        new("barracks", "Empty mess halls", "Grays in three barracks have gone unpaid for a month. A centurion has come to ask, politely, where the money went.", null,
        [
            Opt("Pay every one of them", "-20 credits, Gray loyalty +12", (e, h) => h.Mood(Color.Gray).AddLoyalty(12), credits: 20),
            Opt("Remind them of their oath", "Gray loyalty -10, Gray fear +8", (e, h) => { h.Mood(Color.Gray).AddLoyalty(-10); h.Mood(Color.Gray).AddFear(8); }),
        ]),
        new("gala", "An invitation to a gala", "The oldest families of the Society are gathering for a night of music and hidden knives. Everyone will notice who comes, and who does not.", null,
        [
            Opt("Arrive in splendor", "-20 credits, +14 influence, Gold loyalty +5", (e, h) => { h.Influence += 14; h.Mood(Color.Gold).AddLoyalty(5); }, credits: 20),
            Opt("Stay with your troops", "Gray loyalty +7, -3 standing", (e, h) => { h.Mood(Color.Gray).AddLoyalty(7); e.Shame(h, 3); }),
        ]),
        new("heirloom", "A quarrel over precedence", "Two of your bannermen claim the same seat at your right hand. Neither will sit until you choose.", null,
        [
            Opt("Seat the older family", "Gold loyalty +7, Silver loyalty -4", (e, h) => { h.Mood(Color.Gold).AddLoyalty(7); h.Mood(Color.Silver).AddLoyalty(-4); }),
            Opt("Make them duel for it", "+5 standing, Gold loyalty -5", (e, h) => { h.Standing = Math.Min(100, h.Standing + 5); h.Mood(Color.Gold).AddLoyalty(-5); }),
        ]),
        new("pirate", "The voice in the static", "For eleven seconds a pirate broadcast filled every screen in your cities. It asked one question: who digs, and who eats?", (s, h) => s.Turn > s.Config.Turns / 5,
        [
            Opt("Answer it with bread", "-18 credits, Red loyalty +7, the Rising -6 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(7); Rising(e, h, -6); }, credits: 18),
            Opt("Hunt the broadcasters", "-8 influence, the Rising -4 in your provinces, Copper loyalty -3", (e, h) => { Rising(e, h, -4); h.Mood(Color.Copper).AddLoyalty(-3); }, influence: 8),
            Opt("Pretend it never happened", "The Rising +6 in your provinces", (e, h) => Rising(e, h, 6)),
        ]),
        new("quarterly", "Luna wants more", "A Copper from Luna arrives with a sealed letter. Sovereigns come and go, but the old fleets still burn helium-3, and your House is expected to provide it.", (s, h) => s.Regions.Count <= Lore.Citadel || s.Regions[Lore.Citadel].Owner is var o && o != h.Seat && o != Region.Rebels,
        [
            Opt("Pay in full", "-14 helium-3, +7 standing", (e, h) => h.Standing = Math.Min(100, h.Standing + 7), helium: 14),
            Opt("Send excuses", "-6 standing, Copper loyalty +4", (e, h) => { e.Shame(h, 6); h.Mood(Color.Copper).AddLoyalty(4); }),
        ]),
        new("ambition", "A private word", "Your {ambitious} asks for a moment alone. The words are courteous. The meaning is that others are paying better.", (s, h) => h.Circle.Any(p => p.Loyalty < 50),
        [
            Opt("Give generously", "-20 credits, their loyalty +20", (e, h) => h.Circle.MinBy(p => p.Loyalty)?.AddLoyalty(20), credits: 20),
            Opt("Remind them who they serve", "Their loyalty -10, Gold fear +10", (e, h) => { h.Circle.MinBy(p => p.Loyalty)?.AddLoyalty(-10); h.Mood(Color.Gold).AddFear(10); }),
        ]),
        new("dockstrike", "The docks go quiet", "Silver merchants have stopped unloading until tariffs are cut. The Coppers who collect those tariffs are watching you.", null,
        [
            Opt("Cut the tariffs", "Silver loyalty +10, Copper loyalty -6", (e, h) => { h.Mood(Color.Silver).AddLoyalty(10); h.Mood(Color.Copper).AddLoyalty(-6); }),
            Opt("Unload the ships by force", "+15 credits, Silver fear +15, Silver loyalty -9", (e, h) => { h.Credits += 15; h.Mood(Color.Silver).AddFear(15); h.Mood(Color.Silver).AddLoyalty(-9); }),
        ]),
        new("deserter", "A name in exchange for a life", "A captured courier of the Sons of Ares offers to talk. In return, they want their family moved far away from here.", (s, h) => s.Regions.Any(r => r.Owner == h.Seat && r.Rising > 25),
        [
            Opt("Make the bargain", "-10 credits, see the Rising in all your provinces for 5 turns", (e, h) => { foreach (var r in e.S.Regions.Where(r => r.Owner == h.Seat)) h.Watched[r.Id] = Math.Max(h.Watched[r.Id], e.S.Turn + 5); }, credits: 10),
            Opt("No bargains with rebels", "Gold loyalty +4, Red loyalty -5", (e, h) => { h.Mood(Color.Gold).AddLoyalty(4); h.Mood(Color.Red).AddLoyalty(-5); }),
        ]),
        new("laurel", "The same clan again", "One clan has won the Laurel every year that anyone can remember, and the food that comes with it. This year the others weighed their own helium-3 before they handed it in.", (s, h) => !h.Has("laurel") && Digs(s, h),
        [
            Opt("Give it to the clan that earned it", "Red loyalty +8, Copper loyalty -5", (e, h) => { h.Mood(Color.Red).AddLoyalty(8); h.Mood(Color.Copper).AddLoyalty(-5); }),
            Opt("Announce the usual winner", "Red loyalty -6, Copper loyalty +4, the Rising +3 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(-6); h.Mood(Color.Copper).AddLoyalty(4); Rising(e, h, 3); }),
        ]),
        new("pitvipers", "Pitvipers in the new tunnel", "The heat of a new tunnel has drawn a nest of pitvipers. The Helldivers will go in anyway if they are told to. They always do.", Digs,
        [
            Opt("Smoke out the nest first", "-8 helium-3, Red loyalty +8", (e, h) => h.Mood(Color.Red).AddLoyalty(8), helium: 8),
            Opt("Keep the drills turning", "+8 helium-3, Red loyalty -7, Red fear +5", (e, h) => { h.Helium += 8; h.Mood(Color.Red).AddLoyalty(-7); h.Mood(Color.Red).AddFear(5); }),
        ]),
        new("carver", "The carver downstairs", "Your Grays have found a Violet who carves more than statues. People go in with one sigil on their hands and come out with another. The Board of Quality Control wants a name by morning.", null,
        [
            Opt("Let the carver vanish", "-6 influence, Red loyalty +7, Gray loyalty +3", (e, h) => { h.Mood(Color.Red).AddLoyalty(7); h.Mood(Color.Gray).AddLoyalty(3); }, influence: 6),
            Opt("Give the Board its name", "Copper loyalty +6, Red loyalty -5, Red fear +6", (e, h) => { h.Mood(Color.Copper).AddLoyalty(6); h.Mood(Color.Red).AddLoyalty(-5); h.Mood(Color.Red).AddFear(6); }),
        ]),
        new("institute", "Letters from the Institute", "The children of your bannermen have sat the entrance exam, and some of them did badly. Their parents are sure that a word from you would be read with interest.", null,
        [
            Opt("Send a gift with the word", "-18 credits, Gold loyalty +9", (e, h) => h.Mood(Color.Gold).AddLoyalty(9), credits: 18),
            Opt("Let the scores stand", "+4 standing, Gold loyalty -6", (e, h) => { h.Standing = Math.Min(100, h.Standing + 4); h.Mood(Color.Gold).AddLoyalty(-6); }),
        ]),
        new("obsidians", "Snow on their boots", "A ship from the pole has brought Obsidians who have never seen a city. They have been taught that Golds are gods, and they are waiting for one to speak. The slaver who brought them is waiting for his money.", null,
        [
            Opt("Take them as your guard", "-22 credits, Gold loyalty +7, Red fear +10", (e, h) => { h.Mood(Color.Gold).AddLoyalty(7); h.Mood(Color.Red).AddFear(10); }, credits: 22),
            Opt("Send the ship back", "Gray loyalty +6, Gold loyalty -4", (e, h) => { h.Mood(Color.Gray).AddLoyalty(6); h.Mood(Color.Gold).AddLoyalty(-4); }),
        ]),
        new("bloodprice", "A debt of blood", "A young Gold of your House has killed a guest in a duel that was meant to end with a scratch. The guest's family will accept an apology if it is heavy enough to need two servants.", null,
        [
            Opt("Pay the blood price", "-20 credits, +6 standing", (e, h) => h.Standing = Math.Min(100, h.Standing + 6), credits: 20),
            Opt("Say that the duel was fair", "Gold loyalty +6, -5 standing", (e, h) => { h.Mood(Color.Gold).AddLoyalty(6); e.Shame(h, 5); }),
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
        new("opera", "An opera about nobody", "The new opera tells of a House that burned its own city to keep it. Its Violet composer swears that it is about nobody. The tenor wears your colors.", null,
        [
            Opt("Attend, and applaud", "+10 influence, Gold loyalty -5", (e, h) => { h.Influence += 10; h.Mood(Color.Gold).AddLoyalty(-5); }),
            Opt("Close the opera house", "Gold loyalty +4, Silver loyalty -5", (e, h) => { h.Mood(Color.Gold).AddLoyalty(4); h.Mood(Color.Silver).AddLoyalty(-5); }),
        ]),
        new("fever", "Enough for everyone who matters", "A fever is climbing up from the lowest level. The Yellows have enough medicine for everyone who matters, and they would like to know who that is.", null,
        [
            Opt("Buy enough for all of them", "-22 credits, Red loyalty +8, the Rising -4 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(8); Rising(e, h, -4); }, credits: 22),
            Opt("Start at the top", "Silver loyalty +5, Red loyalty -7, the Rising +4 in your provinces", (e, h) => { h.Mood(Color.Silver).AddLoyalty(5); h.Mood(Color.Red).AddLoyalty(-7); Rising(e, h, 4); }),
        ]),
        new("slingblades", "Forty wet walls", "The same mark appeared on forty walls in one night: a slingBlade, the curved knife of the mines, in red paint. By dawn people were walking past it very slowly.", (s, h) => s.Turn > s.Config.Turns / 4,
        [
            Opt("Paint over it before breakfast", "-10 credits, the Rising -3 in your provinces", (e, h) => Rising(e, h, -3), credits: 10),
            Opt("Put a Gray at every wall", "Red fear +12, Red loyalty -4, Gray loyalty -3", (e, h) => { h.Mood(Color.Red).AddFear(12); h.Mood(Color.Red).AddLoyalty(-4); h.Mood(Color.Gray).AddLoyalty(-3); }),
        ]),
    ];
    public static EventInfo Of(string key) => All.First(e => e.Key == key);
}
