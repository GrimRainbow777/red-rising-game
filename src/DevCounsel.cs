#if DEBUG
using RedRising.Rules;
using Remark = RedRising.Rules.Aside;

namespace RedRising;

/// <summary>
/// Counsel that is made up for a picture or a test. Everything is about the match on the screen, and its proposals are real orders, but nobody has thought about whether they are wise.
/// The commands are in Dev.cs: "alert KIND" adds a matter, "counsel made" lets it speak instead of Rules/Counsel.cs, and "counsel off" ends it.
/// </summary>
public sealed class MadeCounsel(GameScreen game) : Adviser(game)
{
    public readonly List<(Matter Matter, Weight? Weight)> Kinds = []; public bool Long, Mute, Aired = true;
    PlayerView V => g.V; string Land(int region) => Lore.InText(region); static string One(int region) => GameScreen.Upper(Lore.InText(region));

    protected override List<Alert> Find() => [.. Kinds.Select(k => Of(k.Matter, k.Weight)).OfType<Alert>().Select(a => a with { Handled = a.Answers.Any(p => p.Orders.Count > 0 && p.Orders.All(plan.Contains)) }).OrderByDescending(a => a.Weight)];
    protected override Alert? Pick(bool urgent) => Mute ? null : Alerts.FirstOrDefault(a => !a.Handled && a.Weight >= (urgent ? Weight.Critical : Weight.Warning));
    protected override Proposal? Best() => Meet().Proposals.FirstOrDefault();
    protected override Remark? Mean(Happening h)
    {
        bool own = h.Attacker == V.Seat || h.Defender == V.Seat; string A = h.Attacker >= 0 && h.Attacker != V.Seat ? g.HouseName(h.Attacker) : "House Bellona", D = h.Defender >= 0 && h.Defender != V.Seat ? g.HouseName(h.Defender) : "House Julii";
        return !Aired ? null : h.Kind switch
        {
            HappeningKind.Claimed when h.Attacker != V.Seat => new(Weight.Critical, "They win in 4 turns", $"{A} has claimed {V.Prize}, and wins in 4 turns. To stop them, we take {Land(V.Throne)}, or four provinces."),
            HappeningKind.WarDeclared when h.Defender == V.Seat => new(Weight.Critical, "They are coming for us", $"{A} has declared war on us, and could take {Land(Weak)}: 58%. Make that number small first, and think about revenge afterwards."),
            HappeningKind.WarDeclared when !own => new(Weight.Note, "Not our war", $"{A} has declared war on {D}, 6 provinces against 4. While that lasts, both have less to send against us."),
            HappeningKind.Truce when !own => new(Weight.Warning, "Their hands are free", $"{A} and {D} have made a truce. {A} was busy with them until now, and {Land(Weak)} is the border that they will look at next."),
            HappeningKind.Fleet when h.Attacker != V.Seat => new(Weight.Warning, "A fleet over our land", $"The fleet of {A} lies over Mars, where we hold three provinces. An Iron Rain could take {Land(Weak)}: 41%."),
            HappeningKind.Battle or HappeningKind.IronRain when h.Defender == V.Seat && h.Success => new(Weight.Critical, "We can take it back", $"{One(h.Region)} is lost, and their garrison there is weakest right now. With everything from {Land(Weak)} we would take it back: 76%."),
            HappeningKind.Battle when !own => new(Weight.Note, "A new neighbor", $"{A} stands at our border now, next to {Land(Weak)}. They have to rest their legions first, so use this turn."), HappeningKind.WorldTaken when !own => new(Weight.Warning, "A whole world", $"{A} holds all of it, and earns more on every turn from now on. One province taken there would end that."), _ => null,
        };
    }
    protected override Council Meet()
    {
        int mine = V.Mine.Count(), weak = Weak; var voice = Counsel.VoiceOf(V); var rivals = V.Rivals.Where(r => r.Alive).ToList(); List<Proposal> all = voice is Rules.Voice.Cool or Rules.Voice.Evasive ? [] : [.. Alerts.Where(a => !a.Handled).SelectMany(a => a.Answers.Take(1)).Where(p => g.Hurdle(p) == null).DistinctBy(p => p.Key).Take(3)];
        return new(voice, Counsel.Speaker(V), voice switch { Rules.Voice.Full => "You asked for counsel, my liege, and it is prepared. The order of the points is the order of their weight.", Rules.Voice.Steward => "I am no Politico, dominus, but I can count. These are the bare facts.", _ => "You asked, so I will answer. These are the facts." },
            [("Where we stand", $"You hold {mine} of the {V.ClaimRegions} provinces that a claim needs, and {V.Me.Standing:0} standing. What is missing is {Land(V.Throne)}.", Weight.Note), ("What threatens us", $"The weakest place we have is {Land(weak)}: {g.HouseName(rivals[0].Seat)} could take it with a chance of 44%.", Weight.Warning), ("At home", "At home everything is quiet: every Color works, and your circle is with you. Let us keep it so.", Weight.Note)],
            [.. rivals.Select((r, i) => (r.Seat, (i % 3) switch { 0 => $"{g.HouseName(r.Seat)} has {r.Regions} provinces and likes to strike first. Give them a full garrison to look at, and they will look elsewhere.", 1 => $"{g.HouseName(r.Seat)} is bound to us until turn {V.Turn + 4}. They do not break their word.", _ => $"{g.HouseName(r.Seat)} has {r.Regions} provinces and would rather buy than fight. Watch your inner circle more than your border." }, r.Relation == Relation.War ? Weight.Warning : Weight.Note))], [.. Alerts], all);
    }

    int Weak => V.Mine.OrderBy(r => r.Troops ?? 0).ThenBy(r => r.Id).First().Id;
    Proposal Do(Matter m, string text, string why, double before, double after, params Order[] orders) => new($"{m} {text}", m, text, why, orders, [], before, after) { Region = orders[0].Region, House = orders[0].House };
    /// <summary>One matter of a kind with words like the real ones. Null when the match has nothing that it could be about.</summary>
    Alert? Of(Matter m, Weight? weight)
    {
        int weak = Weak; var foe = V.Rivals.Where(r => r.Alive).OrderByDescending(r => r.Relation == Relation.War).First(); string A = g.HouseName(foe.Seat); var strong = V.Mine.Where(r => r.Id != weak && V.Links(r.Id).Contains(weak)).MaxBy(r => r.Troops ?? 0); int spare = Math.Clamp((strong?.Troops ?? 1) - 1, 1, 4); var person = V.Me.Circle.MinBy(p => p.Loyalty); var sour = Enum.GetValues<Color>().MinBy(c => V.Me.Mood(c).Hold);
        Proposal march = strong != null ? Do(Matter.Cover, $"March {Peril.Legions(spare)} from {Land(strong.Id)} to {Land(weak)}", $"With them the chance of {A} falls below one in five.", .62, .18, new Order(OrderKind.March) { From = strong.Id, Region = weak, Amount = spare }) : raise();
        Proposal raise() => Do(Matter.Cover, $"Raise 3 legions {Lore.Where(weak)}", "They are ready when the next turn begins.", .62, .31, new Order(OrderKind.Recruit) { Region = weak, Amount = 3 }); Proposal truce = Do(Matter.Peace, $"Offer {A} a truce", "They fight on another border, and a truce would suit them.", double.NaN, .7, new Order(OrderKind.OfferTruce) { House = foe.Seat }), war = Do(Matter.Strike, $"Declare war on {A}", "Their claim gives us a just cause, so it costs nothing.", double.NaN, double.NaN, new Order(OrderKind.DeclareWar) { House = foe.Seat });
        Proposal calm(OrderKind k) => Do(Matter.Relief, $"{(k == OrderKind.Relief ? "Send relief to" : "Crack down on")} {Land(weak)}", "It takes 25 off the Rising there.", .3, 0, new Order(k) { Region = weak }); Proposal favor = Do(Matter.Favor, $"A favor for your {sour}s", "One favor now saves us a strike later.", double.NaN, double.NaN, new Order(OrderKind.Favor) { Color = sour }); var minor = V.Regions.FirstOrDefault(r => r.Owner == Region.Minor && V.Borders(r.Id));
        Alert Make(Weight w, string title, string text, int house, int region, double chance, params Proposal[] answers) => new(m, weight ?? w, house, region, chance, Long && title.Length < 17 ? title + ", and nobody there to stop it" : title, Long ? text + " I have checked it twice, and I would rather trouble you now than later." : text, region >= 0 ? [region] : [], answers);
        return m switch
        {
            Matter.ClaimMade => Make(Weight.Critical, $"{A} wins in 4 turns", $"{A} has claimed {V.Prize}, and wins in 4 turns. To stop them, we take {Land(V.Throne)}, or four provinces.", foe.Seat, V.Throne, double.NaN, war),
            Matter.ClaimNear => Make(Weight.Warning, "A claim is near", $"{A} holds {foe.Regions} provinces, and lacks two for a claim to {V.Prize}. Any province we take from them sets them back.", foe.Seat, V.Regions.FirstOrDefault(r => r.Owner == foe.Seat && V.Borders(r.Id))?.Id ?? -1, double.NaN, war),
            Matter.WarOnUs => Make(Weight.Critical, "War on us", $"{A} has declared war on us, and could take {Land(weak)}: 62%. Make that number small first, and think about revenge afterwards.", foe.Seat, weak, .62, march, truce),
            Matter.WarLikely => Make(Weight.Warning, "They look at our border", $"{A} has 9 legions next to {Land(weak)}, and nothing else to do. I expect them within three turns: 38%.", foe.Seat, weak, .38, march, truce),
            Matter.TruceEnds => Make(Weight.Warning, "The truce ends", $"Our truce with {A} ends in 2 turns. After that they could take {Land(weak)} with a chance of 47%.", foe.Seat, weak, .47, raise()),
            Matter.LandWeak or Matter.Cover => Make(Weight.Warning, "A weak border", $"{A} could take {Land(weak)} with a chance of 62%. The road from there leads to everything else that we have.", foe.Seat, weak, .62, march, raise()),
            Matter.SeatWeak => Make(Weight.Critical, "The seat can fall", $"{A} could take {Land(V.Throne)} with a chance of 34%, and our claim would end with it.", foe.Seat, V.Throne, .34, raise()),
            Matter.Rising => Make(Weight.Warning, "The Rising grows", $"The Rising {Lore.Where(weak)} stands at 64%. From 80% on it can break out on any turn.", -1, weak, double.NaN, calm(OrderKind.Relief), calm(OrderKind.Crackdown)),
            Matter.Uprising => Make(Weight.Critical, "It breaks out", $"{One(weak)} may rise up this turn, with a chance of 30%. We have {Peril.Legions(V.Regions[weak].Troops ?? 0)} there to meet it.", -1, weak, .3, calm(OrderKind.Relief), calm(OrderKind.Crackdown)),
            Matter.Bribed or Matter.Betrayal when person != null => Make(Weight.Warning, "Somebody has been bought", $"{person.Name}, your {person.Office}, has {person.Loyalty:0} loyalty left, and a single bribe could take 18 of it. Below 25, people start to listen to other Houses.", -1, -1, double.NaN, Do(Matter.Reward, $"Reward {person.Name}", "A reward is cheaper than a traitor.", double.NaN, double.NaN, new Order(OrderKind.Reward) { Person = person.Id })) with { Person = person.Id },
            Matter.Courted when minor != null => Make(Weight.Warning, "Somebody else is courting", $"Another House is courting {Lore.Holder(minor.Id)}, and our trust fell to 61 of 100. One more visit this turn could still win them.", -1, minor.Id, double.NaN, Do(Matter.Visit, $"Court {Lore.Holder(minor.Id)}", "One more visit wins them over.", double.NaN, .8, new Order(OrderKind.Court) { Region = minor.Id })),
            Matter.Mood => Make(Weight.Warning, $"Your {sour}s slow down", $"Your {sour}s are slowing down, with 31 loyalty. One favor now saves us a strike later.", -1, -1, double.NaN, favor), Matter.Pay => Make(Weight.Critical, "We cannot pay", "Next turn we owe 14 credits more than we have, and unpaid legions go home. Sell helium-3, or raise nobody this turn.", -1, -1, double.NaN, Do(Matter.Pay, "Sell 20 helium-3", "Luna always buys.", double.NaN, double.NaN, new Order(OrderKind.Sell) { Amount = 20 })),
            Matter.WarElsewhere => Make(Weight.Note, "Not our war", $"{A} is at war with another House. While that lasts, both have less to send against us.", foe.Seat, -1, double.NaN), Matter.Reform => Make(Weight.Note, "A new law", $"{A} has passed a reform. Their legions fight a little better from now on.", foe.Seat, -1, double.NaN), Matter.LastTurn => Make(Weight.Critical, "The last turn", "This is the last turn. Whatever we do not spend now is worth nothing, so send everything.", -1, -1, double.NaN),
            Matter.Claim => Make(Weight.Warning, "You can claim now", $"We hold {Land(V.Throne)} and enough provinces, so you can claim {V.Prize} this turn. Every rival will come to break it.", -1, -1, double.NaN, Do(Matter.Claim, $"Claim {V.Prize}", "Nobody else is ready.", double.NaN, double.NaN, new Order(OrderKind.PressClaim))),
            _ => Make(Weight.Note, $"{m}", $"Something about {m} that is worth a line.", foe.Seat, -1, double.NaN),
        };
    }
}
#endif
