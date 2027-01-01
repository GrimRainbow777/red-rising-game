namespace RedRising.Rules;

/// <summary>What to answer when a decision lies on the table.</summary>
public static partial class Counsel
{
    sealed partial class Desk
    {
        /// <summary>The option, and words that are true about it. The first number is -1 when there is nothing to choose, but something to say. Null when both ways are about as good, or when the better one cannot be paid.</summary>
        (int Option, string Now)? Verdict(Decision d, Dictionary<string, string> words)
        {
            var me = v.Me; var r = v.Rival(d.FromHouse); if (r != null) words["A"] = NameOf(r.Id); var (_, credits, helium, influence) = Checker.Left(v, plan); double Hold(Color c) => me.Mood(c).Hold;
            var price = Events.Of(d.Key).Options.Select(o => o.Price).ToArray(); (int, string)? Pick(bool first, bool second = false) => first ? (0, "") : second ? (1, "") : null;
            // Something to spare must be left after a price. When it cannot be paid at all, the other way is the only one, and in between it is for the player to weigh.
            (int, string)? Pay(double have, double cost, double spare) => Pick(have >= cost + spare, have < cost);
            switch (d.Key)
            {
                case "duel" or "yield":
                {
                    if (r?.Circle.Serving(Office.Heir) is not { } foe || me.Holder(Office.Heir) is not { } own) return null; char way = Duels.Counter(Duels.Habit(foe)); double p = Balance.DuelChance(v, r, new(way, Duels.Rounds))!.Value, refused = Balance.Shame(me.Id, Balance.RefusalShame(me.Id));
                    (words["who"], words["C"], words["Shame"], words["Way"]) = (First(own.Name), Percent(p), $"{Math.Round(refused):0}", Duels.Name(way)); if (d.Key == "yield") { var s = Balance.Stakes(Balance.ToAYield); return Pick(p * s.Fame - (1 - p) * s.Shame >= -refused); }
                    return p >= .45 ? (0, "") : me.Id == HouseId.Bellona ? (0, "glove") : p < .35 ? (1, "") : null;
                }
                case "truce" when r != null:
                {
                    var lacks = Lacks(r); int wars = Rivals.Count(x => x.Relation == Relation.War), host = Host(v, r), guard = Facing(r); var (soft, p) = Softest(r);
                    (words["Turn"], words["Wars"], words["Host"], words["Guard"], words["P"], words["C"], words["Lack"]) = ($"{v.Turn + Balance.TruceTurns(v.Turns)}", Count(wars, "House"), Legions(host), Legions(guard), soft >= 0 ? Lore.InText(soft) : "", Percent(p), LackText(r));
                    if (me.Claiming) return (-1, "claiming"); if (r.Claiming) return null; if (lacks is { Seat: false, Land: <= 1 } or { Seat: true, Land: 0, Fame: 0 }) return (1, "close"); if (wars > 1) return (0, "two"); if (host > guard) return (0, "losing"); return p >= .6 ? (1, "winning") : (0, "");
                }
                case "guest" when r != null:
                {
                    var lacks = Lacks(r); int wars = Rivals.Count(x => x.Relation == Relation.War), host = Host(v, r), guard = Facing(r); (words["Turn"], words["Lack"], words["Wars"], words["Host"], words["Guard"]) = ($"{Math.Max(r.Relation == Relation.Truce ? r.TruceEnds : 0, v.Turn + Balance.GuestTruce(v.Turns, me.Id))}", LackText(r), Count(wars, "House"), Legions(host), Legions(guard));
                    return me.Claiming || r.Claiming ? null : lacks is { Seat: false, Land: <= 1 } ? (1, "") : (0, host > guard ? "losing" : wars > 1 && r.Relation == Relation.War ? "two" : "");
                }
                case "base" or "refuge":
                {
                    // A bomb is never advised: what it costs is not in any number that a Politico would want to name.
                    bool town = d.Key == "refuge"; double storm = price[0].Credits; var hot = v.Mine.Where(x => x.Rising != null).MaxBy(x => x.Rising); (words["N"], words["at"]) = hot == null ? ("", "") : ($"{Math.Floor(hot.Rising!.Value):0}", Lore.Where(hot.Id));
                    if (hot?.Rising > 50 && Hold(Color.Gold) - (town ? Balance.TownPactGold : Balance.PactGold) >= Mood.Willing) return (2, ""); return credits >= storm + 10 ? (0, "") : credits < storm ? (3, "") : null;
                }
                case "oath" when d.Someone is { } l: (words["lancer"], words["Com"], words["Cun"], words["Bla"], words["Willing"]) = (First(l.Name), $"{l.Command}", $"{l.Cunning}", $"{l.Blade}", $"{Mood.Willing:0}"); return me.Mood(Color.Gold).Loyalty - Balance.OathGold >= Mood.Willing ? (0, "") : (1, "");
                case "quarrel":
                {
                    if (me.Circle.Find(p => p.Id == d.Person) is not { } a || me.Circle.Find(p => p.Id == d.Other) is not { } b) return null; (words["first"], words["second"], words["L"], words["M"]) = (First(a.Name), First(b.Name), $"{Math.Floor(a.Loyalty):0}", $"{Math.Floor(b.Loyalty):0}");
                    if (a == person || b == person) return (-1, "self"); double cost = price[2].Influence; return influence >= cost + 10 ? (2, "") : Math.Abs(a.Loyalty - b.Loyalty) > 20 ? (a.Loyalty < b.Loyalty ? 0 : 1, "") : influence < cost ? (3, "") : null;
                }
                case "feud" when r != null:
                    (words["Cool"], words["Heat"]) = ($"{Balance.BloodPaid:0}", $"{Math.Floor(r.Heat):0}"); if (me.Id == HouseId.Bellona && !me.Claiming) return (1, "");
                    return credits >= price[0].Credits + 25 && (me.Claiming || Rivals.Any(x => x != r && x.Relation == Relation.War)) ? (0, "") : r.Relation != Relation.War && credits < price[0].Credits + 25 ? (2, "") : null;
                case "ambition": return me.Circle.MinBy(p => p.Loyalty) == person ? (-1, "self") : Pay(credits, 15, 9);
                case "pirate": return Pay(credits, 18, 10) is (0, _) ? (0, "") : influence >= price[1].Influence + 5 ? (1, "") : credits < price[0].Credits && influence < price[1].Influence ? (2, "") : null;
                case "song": return Pick(Hold(Color.Gold) >= 62 || me.Mood(Color.Red).Loyalty <= 55, true);
                case "song_spreads": return Pick(Hold(Color.Gold) >= 62 || Hold(Color.Red) <= 65, true);
                case "ledger": return Pick(Hold(Color.Copper) > 70 && credits < 60, true);
                case "ledger_again": return (1, ""); case "ledger_verdict": return Pick(credits < 30 && Hold(Color.Silver) > 70, true);
                case "captain": return Pick(Hold(Color.Gray) >= 55 || Hold(Color.Blue) <= 70, true); case "captain_sails": return Pick(Hold(Color.Blue) <= 75, true);
                case "heirloom": return Pick(Hold(Color.Gold) <= 68 || me.Standing >= Balance.ClaimStanding && Hold(Color.Gold) < 75, me.Standing < Balance.ClaimStanding && Hold(Color.Gold) > 68);
                case "dockstrike": return Pick(credits >= 40 || Hold(Color.Red) < 70, true);
                case "institute": return Pick(credits > 40 && Hold(Color.Gold) < 75, Hold(Color.Gold) >= 75); case "obsidians": return Pick(credits > 60 && Hold(Color.Gold) < 70, credits < 35 || Hold(Color.Gold) > 75);
                case "luxury": return Pick(credits < 40, credits >= 60); case "gala": return Pay(credits, 25, 25); case "bloodprice": return Pick(credits > 40 && Hold(Color.Gold) > 65, Hold(Color.Gold) <= 62);
                case "sect": return Pick(Hold(Color.Gold) >= 64, Hold(Color.Gold) < 64 && Hold(Color.Blue) > 72); case "opera": return Pick(Hold(Color.Gold) >= 66, true); case "shortweight": return Pick(Hold(Color.Silver) >= Mood.Willing + 7);
                case "fever_list": return me.Standing >= Balance.ClaimStanding && me.Standing - Balance.Shame(me.Id, 5) < Balance.ClaimStanding && Hold(Color.Red) > 67 ? (1, "") : (0, "");
                case "laurel": return (0, ""); case "collapse_gift": return Pick(helium < 30 && Hold(Color.Red) > 60, true);
                case "carver": return Pay(influence, price[0].Influence, 12); case "stranger": return Pay(influence, price[0].Influence, 18);
                case "collapse" or "pitvipers" or "collapse_knock" or "song_place": return Pick(helium >= price[0].Helium + 8); case "quarterly": return Pay(helium, price[0].Helium, 10); case "quarterly_interest": return Pay(helium, price[0].Helium, 14);
                case "barracks" or "barracks_watch": return Pick(credits >= price[0].Credits + 8); case "bloodprice_child": return Pay(credits, price[0].Credits, 18);
                case "deserter" or "fever" or "slingblades" or "captain_flies" or "barracks_rifles" or "dockstrike_fire": return Pay(credits, price[0].Credits, 10);
                default: return null;
            }
        }
        public (int Option, string Text)? On(Decision d)
        {
            if (Voice != Voice.Full || v.Over || !v.Me.Alive) return null; var me = v.Me; var options = Events.Of(d.Key).Options; var left = Checker.Left(v, plan); bool Pays(int n) => options[n].Price is var p && p.Credits <= left.Credits && p.Helium <= left.Helium && p.Influence <= left.Influence;
            var words = Words(("Credits", $"{Math.Floor(left.Credits):0}"), ("Helium", $"{Math.Floor(left.Helium):0}"), ("N", $"{Math.Floor(left.Influence):0}"), ("S", $"{Math.Floor(me.Standing):0}")); foreach (var c in Enum.GetValues<Color>()) words[$"{c}"] = $"{Math.Floor(me.Mood(c).Loyalty):0}";
            // What the orders of this turn have spent cannot pay for an answer. Whoever would have given it otherwise should know that.
            if (Verdict(d, words) is not var (n, now) || n >= 0 && !Pays(n)) return plan.Count > 0 && new Desk(v, memory, []).On(d) is { Option: >= 0 } best && !Pays(best.Option) ? (-1, Pick("spent", Words(("Answer", options[best.Option].Label)), "", "", d.Id)!) : null;
            var cost = d.Key is "quarrel" ? options[2].Price : options[0].Price; words["Price"] = $"{(cost.Credits > 0 ? cost.Credits : cost.Helium > 0 ? cost.Helium : cost.Influence):0}";
            string must = now != "" ? now : $"{n}"; return Pick("advice " + d.Key, words, $"{n} {now}", must, d.Id) is { } text ? (n, text) : null;
        }
    }

    // ------------------------------------------------------------ the texts: @ and the number of the option

    const string Advice = """
[advice duel]
@0
Accept, and choose {Way} for every round. {who} then wins with a chance of {C}, and refusing costs {Shame} standing for certain.
@1
Refuse. Even with {Way} in every round {who} wins only with a chance of {C}, and {Shame} standing is easier to replace than an Heir.
@glove
Accept, with {Way} in every round. {who} then wins only with a chance of {C}, but no Bellona has ever sent back a glove, and that shame would cost {Shame} standing.
[spent]
I would choose “{Answer}”, but the orders of this turn have already spent what it costs.
[advice yield]
@0
Accept, and choose {Way} for every round. {who} then wins with a chance of {C}, and nobody dies if I am wrong.
@1
Refuse. Even with {Way} in every round {who} wins only with a chance of {C}, and we would lose in front of everybody.
[advice truce]
@0
Accept. It holds until {Until}, and those legions have better things to do than to stand at a border.
@0 two
Accept. We are fighting {Wars} at once, and this ends one of them until {Until}.
@0 losing
Accept. They have {Host} on our border and we have {Guard}, and that will not be better next turn.
@1 close
Refuse. {A} is close to a claim and lacks {Lack}, and this truce would protect them until {Until}.
@1 winning
Refuse. We can take {P} from them with a chance of {C}, and a truce would save it until {Until}.
@claiming
It makes no difference. A claim ends every truce, so do not count on this one.
[advice guest]
@0
Open the door. A guest is worth more than a signature, and until {Until} our legions can stand where we need them more.
@0 losing
Open the door. They have {Host} on our border and we have {Guard}, and until {Until} that does not matter.
@0 two
Open the door. We are fighting {Wars} at once, and this ends one of these wars until {Until}.
@1
Send them back. {A} is close to a claim and lacks {Lack}, and this truce would tie our hands until {Until}.
[advice oath]
@0
Accept. {lancer} has Command {Com}, Cunning {Cun} and Blade {Bla}, and your Golds can bear it: they stand at {Gold}.
@1
Send them away. Your Golds stand at {Gold}, and this would push them too close to {Willing}.
[advice base]
@0
Storm it. They have built it in secret, and every province of ours is calmer once it is gone.
@2
Offer terms. The Rising is at {N}% {at}, and terms calm more than a victory would.
@3
Listen to them for now. The storm costs {Price} credits and we have {Credits}, and knowing where they are is worth something.
[advice refuge]
@0
Storm it, if {Price} credits do not hurt us. It takes strength from the Rising everywhere, and standing comes with it.
@2
Offer terms. The Rising is at {N}% {at}, and nothing else we can do calms it as much as this.
@3
Listen to them for now. The storm costs {Price} credits and we have {Credits}.
[advice collapse]
@0
Dig them out. It costs {Price} helium-3, we have {Helium}, and your Reds work better for a House that digs.
[advice song]
@0
Let it be forgotten. Your Reds stand at {Red}, and one song is cheaper than one martyr.
@1
Follow the law. Your Golds stand at {Gold}, and they are watching this closer than the Reds are.
[advice ledger]
@0
Take the settlement. We have {Credits} credits, and your Coppers, at {Copper}, will forgive you.
@1
Prosecute them. Your Coppers stand at {Copper}, and they found this for you.
[advice captain]
@0
Honor the captain. Your Blues stand at {Blue}, and good pilots are harder to find than smugglers.
@1
Strip the captain's rank. Your Grays stand at {Gray}, and they would hate to see a refused order honored.
[advice barracks]
@0
Pay them. It costs {Price} credits, and unpaid soldiers are the most expensive kind.
[advice gala]
@0
Go. It costs {Price} credits, and influence is hard to buy anywhere else.
@1
Stay with your troops. We have {Credits} credits, and they are needed for things that last longer than one night.
[advice heirloom]
@0
Seat the older family. Your Golds stand at {Gold}, and we need them content more than we need a spectacle.
@1
Make them duel for it. We have {S} standing, a claim needs {Fame}, and your Golds can bear it.
[advice pirate]
@0
Answer it with bread. It costs {Price} credits, and it calms the Rising and the Reds at once.
@1
Hunt the broadcasters. We have {Credits} credits, and influence can do this work as well.
@2
Let it pass this once. We cannot pay for either answer without missing it elsewhere.
[advice quarterly]
@0
Pay it. We have {Helium} helium-3, and the good name is worth more to us than {Price} of it.
@1
Send excuses. We have {Helium} helium-3, and without it no legion attacks anybody.
[advice ambition]
@0
Give generously. For {Price} credits that chair is safe for a while, and a new face in it would cost us more.
@1
Say no. We have {Credits} credits, and whoever is paid for a threat learns to threaten.
@self
I am the one who asked, my liege, so do not take my advice on this. The answer is yours.
[advice dockstrike]
@0
Give them their price. Your Reds stand at {Red}, and docks that work are worth a few angry Silvers.
@1
Walk them back to work. We have {Credits} credits and this brings more, and your Reds, at {Red}, can bear it.
[advice deserter]
@0
Make the bargain. For {Price} credits we see the Rising in all our provinces for a while.
@1
Refuse. We have {Credits} credits, and your Golds will like the answer.
[advice laurel]
@0
Give it to those who earned it. Your Reds stand at {Red}, and it costs us nothing but a few offended Coppers.
[advice pitvipers]
@0
Smoke them out first. It costs {Price} helium-3, and a Helldiver takes years to replace.
[advice carver]
@0
Let the carver vanish. It costs {Price} influence, and both your Reds and your Grays will like it.
@1
Give the Board its name. We have {N} influence, and none of it to spare for this.
[advice institute]
@0
Help the family. It costs {Price} credits, and your Golds, at {Gold}, need a reason to thank you.
@1
Stay out of it. Your Golds stand at {Gold}, and we gain standing by making no exceptions.
[advice obsidians]
@0
Take them as your guard. It costs {Price} credits, and your Golds, at {Gold}, will be proud of it.
@1
Send the ship back. Your Grays will be glad, and we keep the {Price} credits.
[advice luxury]
@0
Sell all of it. We have {Credits} credits, and nobody ever won a war with furniture.
@1
Send it back. We do not need the credits, and people will hear that you said no.
[advice stranger]
@0
A guest is a guest. It costs {Price} influence, we have {N}, and your Golds will honor you for it.
@1
Give them a ship and a head start. We have {N} influence, and we may need all of it.
[advice bloodprice]
@0
Kneel, and pay for it. It costs {Price} credits and brings standing, and your Golds, at {Gold}, need no flattery today.
@1
Say that the duel was fair. Your Golds stand at {Gold}, and they want to see whom you protect.
[advice shortweight]
@0
Weigh every cargo. We get the helium-3 that is ours, and the Silvers will grumble and then stop.
[advice sect]
@0
Give them a ship of their own. Your Blues will love you for it, and your Golds, at {Gold}, will get over it.
@1
Send them where they are needed. Your Golds stand at {Gold} and your Blues at {Blue}, so it is the Golds whom we must not offend.
[advice opera]
@0
Go and applaud. It brings influence, and nobody can mock a House that laughs first.
@1
Close it. Your Golds stand at {Gold}, and they did not find it funny.
[advice fever]
@0
Buy enough for everybody. It costs {Price} credits, and it calms the Rising as well as the fever.
@1
We cannot pay for everybody. Expect the Reds, at {Red}, to take it badly.
[advice slingblades]
@0
Paint over it. It costs {Price} credits, and a wall that says nothing recruits nobody.
@1
Put a Gray at every wall. We have {Credits} credits, and fear is all that we can afford today.
[advice quarrel]
@0
Take the side of {first}. {first} has {L} loyalty and {second} has {M}, so {second} can bear to be disappointed.
@1
Take the side of {second}. {second} has {M} loyalty and {first} has {L}, so {first} can bear to be disappointed.
@2
Make them shake hands. It costs {Price} influence, and it is the only answer that ends it.
@3
Send them both back to work. We lack the influence to end it, and a side taken is an enemy made.
@self
I am one of the two, my liege. Whatever I say here, half of it is about me.
@self
I am part of this quarrel, my liege, so I will say nothing about it. That is harder for me than you think.
You will understand that I have an opinion on this, my liege, and that you should not ask me for it.
[advice feud]
@0
Pay it. {Price} credits take {Cool} off the feud, and we have enough enemies who cost more.
@1
Swear it. We are Bellona, and at {Heat} this feud is not a thing to be sold for silver.
@2
Thank the White and wait. We have {Credits} credits, and in peace a feud cools without them.
[advice captain_sails]
@0
Let them keep their share. The Blues love that squadron, and we still get helium-3 from it.
@1
Take back all of it. Your Blues stand at {Blue}, and can bear it.
[advice captain_flies]
@0
Offer the rank back. It costs {Price} credits, and a pilot like that should be flying for us.
@1
Put a price on that ship. We have {Credits} credits, too few to buy back a pilot, and this brings a little standing.
[advice collapse_gift]
@0
Accept the shift. We have {Helium} helium-3, and they want to give it.
@1
Give them a holiday instead. Your Reds stand at {Red}, and that answer will be worth more than the helium-3.
[advice collapse_knock]
@0
Open the tunnel. It costs {Price} helium-3, and every Red in our mines is listening to the same sound.
[advice ledger_again]
@1
Send both books to the Whites. We have {Credits} credits without theirs, and your Coppers have waited for this.
[advice ledger_verdict]
@0
Sell everything. We have {Credits} credits, and your Silvers, at {Silver}, can bear it.
@1
Pay the savers first. The Silvers are afraid that they are next, and this tells them that they are not.
[advice song_spreads]
@0
Let them sing. Your Reds stand at {Red}, and a song is the cheapest thing they could ask for.
@1
Forbid it after all. Your Golds stand at {Gold}, and they hear this verse as a question about you.
[advice song_place]
@0
Leave the place empty. It costs {Price} helium-3, and it calms your Reds more than any speech.
[advice barracks_watch]
@0
Accept, and pay them for it. It costs {Price} credits, and it calms the streets and the Grays.
[advice barracks_rifles]
@0
Buy them back. It costs {Price} credits, and I would like to know where they are.
@1
Have the quartermasters punished. We have {Credits} credits, so fear must do what money cannot.
[advice bloodprice_child]
@0
Pay what should have been paid. It costs {Price} credits, and people will hear how this ended.
@1
Close the gate. We have {Credits} credits, and I cannot make that a larger number.
[advice quarterly_interest]
@0
Pay both pages. We have {Helium} helium-3, and a refusal costs us more standing this time.
@1
Show them the way out. We have {Helium} helium-3, and our legions need it more than their old fleets.
[advice dockstrike_fire]
@0
Rebuild it. It costs {Price} credits, and it pleases the Reds and the Silvers at once.
@1
Fetch their speakers. We have {Credits} credits, and we cannot build with what we do not have.
[advice fever_list]
@0
Read the names yourself. It costs some standing, and your Reds, at {Red}, know the list by heart already.
@1
Have it taken down. We have {S} standing, and a claim needs {Fame}.
""";
}
