namespace RedRising.Rules;

/// <summary>What becomes of an answer some turns later, a quarrel between two people of the circle, and a feud that somebody would like to end.</summary>
public static partial class Events
{
    static EventInfo[] Later() =>
    [
        new("quarrel", "Two chairs too close", "{first} and {second} have not spoken to each other for weeks. They send notes across the same table, and this morning one of the notes was a glove. {why} Both of them now stand in front of you, and both of them begin with the word honor.", null,
        [
            new("Take the side of {first}", $"{{first}} loyalty +{Balance.QuarrelChosen}, {{second}} loyalty {{second:-{Balance.QuarrelPassed}}}, the quarrel gets worse", (e, h, d) => e.Quarrel(h, d, 0)),
            new("Take the side of {second}", $"{{second}} loyalty +{Balance.QuarrelChosen}, {{first}} loyalty {{first:-{Balance.QuarrelPassed}}}, the quarrel gets worse", (e, h, d) => e.Quarrel(h, d, 1)),
            new("Make them shake hands before the whole House", $"-{Balance.QuarrelPrice} influence, {{first}} loyalty +{Balance.QuarrelPeace}, {{second}} loyalty +{Balance.QuarrelPeace}, the quarrel ends for now", (e, h, d) => e.Quarrel(h, d, 2)) { Price = new(0, 0, 0, Balance.QuarrelPrice) },
            new("Send them both back to work", $"{{first}} loyalty {{first:-{Balance.QuarrelIgnored}}}, {{second}} loyalty {{second:-{Balance.QuarrelIgnored}}}, the quarrel goes on", (e, h, d) => e.Quarrel(h, d, 3)),
        ]),
        new("feud", "The price of blood", "An old White has come on foot, between two Houses that would rather burn the road. {why} It has gone from one hand to the next ever since, and by now {house} teaches it to its children. Golds take no payment for their dead, and the White knows it. Somebody has to offer one all the same, says the White, and that takes more courage than a razor.", null,
        [
            new("Pay the price of blood", $"-{Balance.FeudPrice} credits, +3 standing, the feud with {{house}} cools by {Balance.BloodPaid:0}", (e, h, d) => e.PayBlood(h, d)) { Price = new(0, Balance.FeudPrice) },
            new("Swear that your grandchildren will remember it", $"Gold loyalty +{Balance.FeudGold}, the feud with {{house}} grows by {Balance.FeudOath}", (e, h, d) => e.SwearBlood(h, d)),
            new("Thank the White, and say nothing", "the feud goes on, and time may cool it", (e, h, d) => { }),
        ]),
        new("captain_sails", "Honest smugglers", "The captain whom you honored for not shooting commands a squadron now, and no crew of it has missed a watch since. Last night they stopped a hauler without papers. Its holds were full of your own helium-3. The captain asks whether the crews may keep a share.", null,
        [
            Opt("Let them keep their share", "+6 helium-3, Blue loyalty +8", (e, h) => { h.Helium += 6; h.Mood(Color.Blue).AddLoyalty(8); }),
            Opt("Take back all of it", "+14 helium-3, Blue loyalty -5", (e, h) => { h.Helium += 14; h.Mood(Color.Blue).AddLoyalty(-5); }),
        ]),
        new("captain_flies", "A ship without a name", "The captain whose rank you took has found other work. A smuggler with a very good pilot has slipped past your patrols four times this month, and each time the ship dipped its lights to them. Your Blues have begun to aim rather badly.", null,
        [
            Opt("Offer the rank back", "-14 credits, Blue loyalty +10", (e, h) => h.Mood(Color.Blue).AddLoyalty(10), credits: 14),
            Opt("Put a price on that ship", "+3 standing, Blue loyalty -6, Blue fear +8", (e, h) => { h.Standing = Math.Min(100, h.Standing + 3); h.Mood(Color.Blue).AddLoyalty(-6); h.Mood(Color.Blue).AddFear(8); }),
        ]),
        new("collapse_gift", "A shift without pay", "The forty who came back from the ninth level have asked for something. They want to work one shift together without pay, and the helium-3 from it should go to the House that dug for them. The overseers have looked for the right form, and there is none.", Digs,
        [
            Opt("Accept it, and thank each of them by name", "+12 helium-3, Red loyalty +2", (e, h) => { h.Helium += 12; h.Mood(Color.Red).AddLoyalty(2); }),
            Opt("Give them the shift as a holiday", "Red loyalty +7, the Rising -3 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(7); Rising(e, h, -3); }),
        ]),
        new("collapse_knock", "Knocking behind the rock", "A Helldiver has put an ear to the rubble on the ninth level, and does not want to leave it. Something is knocking back there: three times, and then a pause. Everybody behind that rock was counted as dead when you sealed the tunnel. By now every shift has heard about it.", Digs,
        [
            Opt("Open the tunnel", "-14 helium-3, Red loyalty +8", (e, h) => h.Mood(Color.Red).AddLoyalty(8), helium: 14),
            Opt("Say that it is the rock settling", "Red loyalty -8, the Rising +5 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(-8); Rising(e, h, 5); }),
        ]),
        new("ledger_again", "The same mistake twice", "The banking family that paid for your silence has made the same mistake again, with larger numbers. Either they believe that you cannot count, or they believe that you are for sale. Your Coppers would like to know which of the two it is.", null,
        [
            Opt("Name a higher price", "+26 credits, Copper loyalty -8, -3 standing", (e, h) => { h.Credits += 26; h.Mood(Color.Copper).AddLoyalty(-8); e.Shame(h, 3); }),
            Opt("Send both books to the Whites", "Copper loyalty +10, Silver loyalty -7", (e, h) => { h.Mood(Color.Copper).AddLoyalty(10); h.Mood(Color.Silver).AddLoyalty(-7); }),
        ]),
        new("ledger_verdict", "What is left of a bank", "The Whites have found the banking family guilty on every count. The house, the ships and the good name are yours to dispose of, as far as there is one. The youngest daughter is waiting outside with the keys, and with a list of everybody who kept their savings there.", null,
        [
            Opt("Sell everything", "+24 credits, Silver loyalty -8", (e, h) => { h.Credits += 24; h.Mood(Color.Silver).AddLoyalty(-8); }),
            Opt("Pay the savers first", "Silver loyalty +6, Copper loyalty +3", (e, h) => { h.Mood(Color.Silver).AddLoyalty(6); h.Mood(Color.Copper).AddLoyalty(3); }),
        ]),
        new("song_spreads", "The second verse", "The young Red whom nobody punished has been moved to another shift, and then to a third, and the song has moved along. It has a second verse by now. It tells of a House that was listening, and the overseers cannot agree whether it is meant as praise.", null,
        [
            Opt("Let them sing it", "Red loyalty +7, Gold loyalty -5", (e, h) => { h.Mood(Color.Red).AddLoyalty(7); h.Mood(Color.Gold).AddLoyalty(-5); }),
            Opt("Forbid it after all", "Gold loyalty +5, Red loyalty -7, the Rising +3 in your provinces", (e, h) => { h.Mood(Color.Gold).AddLoyalty(5); h.Mood(Color.Red).AddLoyalty(-7); Rising(e, h, 3); }),
        ]),
        new("song_place", "One drill standing still", "Since the rope, the shift of the young Red leaves one place empty in the lift and one drill standing. Nobody has ordered it, and nobody will explain it. The overseers can count the lost quota, and they ask whether they may fill the place.", Digs,
        [
            Opt("Leave the place empty", "-6 helium-3, Red loyalty +7, the Rising -3 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(7); Rising(e, h, -3); }, helium: 6),
            Opt("Fill it, and count again", "Red fear +8, Red loyalty -6, the Rising +3 in your provinces", (e, h) => { h.Mood(Color.Red).AddFear(8); h.Mood(Color.Red).AddLoyalty(-6); Rising(e, h, 3); }),
        ]),
        new("barracks_watch", "The centurion comes back", "The centurion who once asked you for the pay of three barracks is here again, in a clean uniform. The barracks have talked it over. They would like to stand the night watch in your lower cities. Many of them have cousins down there, and people do not throw stones at a cousin.", null,
        [
            Opt("Accept, and pay them for it", "-10 credits, Gray loyalty +9, the Rising -4 in your provinces", (e, h) => { h.Mood(Color.Gray).AddLoyalty(9); Rising(e, h, -4); }, credits: 10),
            Opt("Accept it as a gift", "Gray loyalty +2, the Rising -4 in your provinces", (e, h) => { h.Mood(Color.Gray).AddLoyalty(2); Rising(e, h, -4); }),
        ]),
        new("barracks_rifles", "Two crates of rifles", "Two crates of rifles are missing from the three barracks that went without pay. They were not stolen. They were sold, one by one, for bread, and nobody in the lower city wants to say who has them now.", null,
        [
            Opt("Buy them back, and ask no names", "-16 credits, Gray loyalty +6, the Rising -3 in your provinces", (e, h) => { h.Mood(Color.Gray).AddLoyalty(6); Rising(e, h, -3); }, credits: 16),
            Opt("Have the quartermasters flogged", "Gray fear +14, Gray loyalty -6, the Rising +4 in your provinces", (e, h) => { h.Mood(Color.Gray).AddFear(14); h.Mood(Color.Gray).AddLoyalty(-6); Rising(e, h, 4); }),
        ]),
        new("bloodprice_child", "The other child", "The mother who spat on your doorstep had a second child, who was away at school when it happened. That child has now come through your gate alone, with a razor and without a cloak. Your guards have not touched anybody. They are looking at you.", null,
        [
            Opt("Pay what should have been paid", "-24 credits, +5 standing, Gold loyalty +2", (e, h) => { h.Standing = Math.Min(100, h.Standing + 5); h.Mood(Color.Gold).AddLoyalty(2); }, credits: 24),
            Opt("Have the razor taken away, and the gate closed", "Gold loyalty -5, -4 standing", (e, h) => { h.Mood(Color.Gold).AddLoyalty(-5); e.Shame(h, 4); }),
        ]),
        new("quarterly_interest", "With interest", "The Copper from Luna is back, with the same letter and a second page. Your excuses were read with interest, it says, and the interest has been added below. This time two officers of the old fleets have come along, and they are admiring your docks.", (s, h) => s.Regions.Count <= Lore.Citadel || s.Regions[Lore.Citadel].Owner is var o && o != h.Seat && o != Region.Rebels,
        [
            Opt("Pay both pages", "-18 helium-3, +8 standing", (e, h) => h.Standing = Math.Min(100, h.Standing + 8), helium: 18),
            Opt("Show them the way out", "-7 standing, Copper loyalty +4, Blue loyalty +3", (e, h) => { e.Shame(h, 7); h.Mood(Color.Copper).AddLoyalty(4); h.Mood(Color.Blue).AddLoyalty(3); }),
        ]),
        new("dockstrike_fire", "Fire on the quay", "The dockers went back to work, as they were told. Last night a warehouse burned down to its last beam, and by some accident the crane with the scythe on it is still standing. Thirty dockers swear that they saw nothing, and all of them use the same words.", null,
        [
            Opt("Rebuild it, and lower the price of bread", "-16 credits, Red loyalty +8, Silver loyalty +3", (e, h) => { h.Mood(Color.Red).AddLoyalty(8); h.Mood(Color.Silver).AddLoyalty(3); }, credits: 16),
            Opt("Fetch their speakers out of bed", "Red fear +12, Red loyalty -7, the Rising +4 in your provinces", (e, h) => { h.Mood(Color.Red).AddFear(12); h.Mood(Color.Red).AddLoyalty(-7); Rising(e, h, 4); }),
        ]),
        new("fever_list", "A list on the gate", "The fever is over. A Yellow who could not sleep has nailed a list to the gate of the lowest level: who was given medicine, in which order, and who died while they were waiting for it. Nobody has taken it down, and everybody who reads it goes to fetch somebody else.", null,
        [
            Opt("Read the names aloud yourself", "Red loyalty +9, -5 standing", (e, h) => { h.Mood(Color.Red).AddLoyalty(9); e.Shame(h, 5); }),
            Opt("Have it taken down before morning", "Red loyalty -7, the Rising +5 in your provinces", (e, h) => { h.Mood(Color.Red).AddLoyalty(-7); Rising(e, h, 5); }),
        ]),
    ];

    /// <summary>Puts the names into the words of an event: {first} and {second} are the two who quarrel, {first:-3} is that loss as the first one feels it, {house} is the other House, and {why} is what made it so.</summary>
    public static string Fill(string text, Decision d, House me, Func<int, string> house)
    {
        if (!text.Contains('{')) return text; string Name(int id) => me.Everyone.FirstOrDefault(p => p.Id == id)?.Name.Split(' ')[0] ?? "somebody"; string why = "";
        if (d.Key == "quarrel") why = me.Everyone.FirstOrDefault(p => p.Id == d.Person) is { } a && me.Everyone.FirstOrDefault(p => p.Id == d.Other) is { } b && me.Tie(a.Id, b.Id) is { } t ? Balance.TieWhy(a, b, t) : ""; else if (d.Key == "feud" && d.FromHouse >= 0 && d.FromHouse < me.Feuds.Length) why = me.Feuds[d.FromHouse].Why;
        foreach (var (mark, id) in new[] { ("{first:-", d.Person), ("{second:-", d.Other) }) for (int at; (at = text.IndexOf(mark)) >= 0;)
        {
            int end = text.IndexOf('}', at); double loss = double.Parse(text[(at + mark.Length)..end], System.Globalization.CultureInfo.InvariantCulture); if (me.Everyone.FirstOrDefault(p => p.Id == id) is { } who) loss = -who.Feels(-loss); text = text[..at] + FormattableString.Invariant($"-{loss:0.#}") + text[(end + 1)..];
        }
        return text.Replace("{first}", Name(d.Person)).Replace("{second}", Name(d.Other)).Replace("{house}", d.FromHouse >= 0 ? house(d.FromHouse) : "another House").Replace("{why} ", why == "" ? "" : why + " ");
    }
}
