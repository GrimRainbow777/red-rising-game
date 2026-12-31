namespace RedRising.Rules;

/// <summary>What happens when fleets meet, in a duel, and when a lancer without a name kneels.</summary>
public sealed partial class Engine
{
    // ---------------------------------------------------------------- fleets

    /// <summary>A fleet attacks another one over the world where both lie.</summary>
    void Ambush(House h, Order o)
    {
        var foe = S.Houses[o.House];
        if (h.Relations[foe.Seat] != Relation.War) Refund(h, o, $"Your fleet holds its fire, because you are not at war with {NameOf(foe)}.");
        else if (foe.Orbit != h.Orbit || foe.RainReady > S.Turn) Refund(h, o, $"The ships of {NameOf(foe)} were gone before your fleet reached them.");
        else Clash(h, foe, o);
    }

    /// <summary>Two fleets meet. The beaten one needs time to refit, and a beaten defender leaves the world if its House has land on another one.</summary>
    bool Clash(House h, House foe, Order o)
    {
        int to = Lore.Regions.First(r => r.World == o.World).Id, from = Lore.Regions.First(r => r.World == h.Orbit).Id; string world = Lore.Of(o.World).InText, us = NameOf(h), them = NameOf(foe);
        double guns = Balance.FleetChance(h.Circle, foe.Circle, h.Prizes - foe.Prizes);
        bool won = rng.Chance(o.Choice switch { Balance.Board => Balance.BoardChance(guns), Balance.Speak => Balance.SpeakChance(Balance.Crew(h), Balance.Crew(foe)), _ => guns });
        bool ship = won && o.Choice != Balance.Shell && h.Prizes < Balance.MostPrizes; if (ship) { h.Prizes++; foe.Prizes = Math.Max(0, foe.Prizes - 1); }
        (won ? foe : h).RainReady = S.Turn + Balance.RestTurns(pace);
        if (won && Held(foe).Select(r => Lore.Regions[r.Id].World).Where(w => w != o.World).OrderBy(w => !Lore.Lane(w, o.World)).Cast<World?>().FirstOrDefault() is { } refuge) foe.Orbit = refuge;
        string prize = ship ? " One of their ships flies the colors of " + us + " now." : "";
        Show(HappeningKind.Fleet, NewsKind.War, o.Choice switch
        {
            Balance.Board => won ? $"Boarding craft of {us} cut into the hulls of {them} over {world} and take the sky there.{prize}" : $"The boarding parties of {us} are thrown out of the ships of {them} over {world}.",
            Balance.Speak => won ? $"{us} speaks to the lowColors on the ships of {them} over {world}, through every loudspeaker on board. The crews turn on their officers, and the fleet falls apart.{prize}" : $"{us} speaks to the lowColors on the ships of {them} over {world}. Nobody answers, and then the guns do.",
            _ => won ? $"The fleet of {us} beats the ships of {them} over {world} and holds the sky there." : $"The fleet of {us} reaches the ships of {them} over {world} and is beaten back.",
        }, to, from, h.Seat, foe.Seat, won, detail: (o.Choice switch { Balance.Board => "board", Balance.Speak => "speak", _ => "shell" }) + (ship ? " ship" : ""));
        Tell(won ? foe : h, NewsKind.Bad, $"Your fleet has to refit {((won ? foe : h).RainReady > S.Config.Turns ? "until the match ends" : $"until turn {(won ? foe : h).RainReady}")}. Until then it drops no Iron Rain.", tale: Own);
        if (o.Choice == Balance.Board && !won) { h.Mood(Color.Gray).AddLoyalty(-Balance.BoardHurt); Tell(h, NewsKind.Bad, $"Few of the boarding parties came back. Your Grays lose {Balance.BoardHurt:0} loyalty.", tale: Own); }
        if (o.Choice == Balance.Speak)
        {
            h.Mood(Color.Gold).AddLoyalty(-Balance.SpeakGold);
            if (won)
            {
                h.Mood(Color.Red).AddLoyalty(Balance.SpeakPride); h.Mood(Color.Blue).AddLoyalty(Balance.SpeakPride); foe.Mood(Color.Blue).AddLoyalty(-Balance.SpeakBlue);
                foreach (var r in Held(h).Concat(Held(foe))) r.Rising = Math.Min(100, r.Rising + Balance.SpeakRising);
            }
            Tell(h, won ? NewsKind.Good : NewsKind.Bad, $"Your Golds lose {Balance.SpeakGold:0} loyalty, because nobody of their rank asks a stoker for help." + (won ? $" Your Reds and Blues gain {Balance.SpeakPride:0}. The Rising grows a little in your lands and in theirs, because others were listening." : ""), tale: Own);
        }
        return won;
    }

    /// <summary>A captured ship is only as loyal as the Blues who fly it.</summary>
    void Crews(House h)
    {
        if (h.Prizes == 0 || h.Mood(Color.Blue).Loyalty >= Balance.CrewLoyalty || !rng.Chance(Balance.CrewLeaves(pace))) return;
        h.Prizes--; Tell(h, NewsKind.Bad, $"The Blues on one of your captured ships put out its lights and flew home. Below {Balance.CrewLoyalty:0} Blue loyalty that can happen again.", tale: new("crew gone"));
    }

    // ---------------------------------------------------------------- duels

    /// <summary>The answer that is being carried out. The defender's plan for a duel is in it.</summary>
    Order? reply;
    public void AnswerDuel(House h, Decision d, int terms) => FightDuel(d.FromHouse, h.Seat, terms, reply?.Stances ?? "", reply?.Mercy ?? false);

    /// <summary>Best of three rounds. In each one the stances count, then the Blade of both champions, and then luck. The answer is the plan of the defender, and that of the challenger waits in their House.</summary>
    public void FightDuel(int challenger, int defender, int terms = Balance.ToTheDeath, string answer = "", bool spare = false)
    {
        House a = S.Houses[challenger], b = S.Houses[defender]; if (!a.Alive || !b.Alive) return;
        Person? pa = a.Holder(Office.Heir), pb = b.Holder(Office.Heir); if (pb == null) RefuseDuel(challenger, defender); if (pa == null || pb == null) { (a.Stances, a.Mercy) = ("", false); return; } // a champion who lives elsewhere as a guest cannot fight
        string Stances(string plan, Person p) => plan != "" ? plan : string.Concat(Enumerable.Range(0, Duels.Rounds).Select(_ => rng.Chance(Balance.Habit) ? Duels.Habit(p) : rng.Pick(Duels.All.Where(s => s != Duels.Habit(p)).ToList())));
        string first = Stances(a.Stances, pa), second = Stances(answer, pb), won = ""; bool spares = a.Mercy; (a.Stances, a.Mercy) = ("", false);
        string na = pa.Name.Split(' ')[0], nb = pb.Name.Split(' ')[0], story = "";
        while (won.Count(c => c == '1') < 2 && won.Count(c => c == '0') < 2)
        {
            char x = first[won.Length], y = second[won.Length]; string count = won.Length switch { 0 => Duels.Course, 1 => " Second round: ", _ => " Third round: " };
            bool mine = Balance.DuelSkill(a.Id, pa) + Balance.StanceEdge * Duels.Edge(x, y) + rng.Range(0, Balance.DuelLuck) > Balance.DuelSkill(b.Id, pb) + rng.Range(0, Balance.DuelLuck);
            won += mine ? '1' : '0'; string told = mine ? Duels.Round(na, x, nb, y) : Duels.Round(nb, y, na, x);
            story += count + (story.Contains(told) ? $"{(mine ? nb : na)} tries the same again, and {(mine ? na : nb)} has the same answer." : told);
        }
        bool aWins = won.Count(c => c == '1') == 2, toDeath = terms == Balance.ToTheDeath, mercy = toDeath && (aWins ? spares : spare), dies = toDeath && !mercy;
        var (w, pw, l, pl) = aWins ? (a, pa, b, pb) : (b, pb, a, pa); var stakes = Balance.Stakes(terms); string when = won.Length == 2 ? "after two rounds" : "in the third round"; double up = w.Standing, down = l.Standing;
        Honor(w, stakes.Fame + (mercy ? Balance.MercyFame : 0)); w.Influence += stakes.Influence; w.Mood(Color.Gold).AddLoyalty(mercy ? -Balance.MercyGold : stakes.Gold); pw.AddLoyalty(5);
        Shame(l, stakes.Shame);
        Show(HappeningKind.Duel, NewsKind.Politics, dies ? $"{pw.Name} kills {pl.Name} in a duel {when}. The Bleeding Place was well named." : mercy ? $"{pw.Name} defeats {pl.Name} in a duel to the death {when}, and shows mercy. The crowd does not know whether to cheer." : $"{pw.Name} defeats {pl.Name} in a duel {when}. The loser yields.", attacker: a.Seat, defender: b.Seat, success: aWins, detail: $"{first} {second} {won} {(dies ? "death" : mercy ? "mercy" : "yield")}", tale: new("") { Detail = dies ? "death" : mercy ? "mercy" : "yield", Who = pw.Name, Whom = pl.Name, Sum = won.Length });
        foreach (var h in new[] { a, b }) Tell(h, h == w ? NewsKind.Good : NewsKind.Bad, $"You {(h == w ? $"gain {w.Standing - up:0} standing and {stakes.Influence:0} influence" : $"lose {down - l.Standing:0} standing")}. {story}", tale: Own);
        foreach (var x in w.Circle) if (x != pw) Bind(w, x.Id, pw.Id, Balance.DuelPride);
        Blood(w, l, dies ? Balance.BloodDeath : mercy ? -Balance.BloodMercy : Balance.BloodYield, dies ? $"Your {pw.Name} killed their {pl.Name} in a duel." : mercy ? $"Your {pw.Name} spared their {pl.Name}." : $"Your {pw.Name} beat their {pl.Name} in a duel.", dies ? $"Their {pw.Name} killed your {pl.Name} in a duel." : mercy ? $"Their {pw.Name} spared your {pl.Name}." : $"Their {pw.Name} beat your {pl.Name} in a duel.");
        if (mercy) { pl.AddLoyalty(-Balance.MercyDebt); Tell(l, NewsKind.Bad, $"{pl.Name} is alive because {NameOf(w)} allowed it, and has {Math.Abs(pl.Feels(-Balance.MercyDebt)):0} less loyalty to you.", tale: Own); }
        if (!dies) return;
        if (l.Relations[w.Seat] != Relation.War) { l.Cause[w.Seat] = true; Tell(l, NewsKind.Politics, $"The blood of {pl.Name} is a debt. You have a just cause for war against {NameOf(w)}.", tale: Own); }
        Replace(l, pl);
    }

    // ---------------------------------------------------------------- lancers without a name

    /// <summary>Those who were sent away this turn, and the House that did it.</summary>
    readonly List<(Person Who, House From)> strangers = [];

    /// <summary>Now and then somebody whom nobody knows kneels to a House that still has a place for a lancer. The question is answered the turn after.</summary>
    void Oaths()
    {
        foreach (var (who, from) in strangers)
        {
            var other = Alive.Where(h => h != from && h.Lancer == null && h.Decisions.All(d => d.Key != "oath") && h.Circle.All(p => p.Name != who.Name)).MaxBy(h => h.Standing); if (other == null) continue;
            other.Decisions.Add(new Decision { Id = S.NextId++, Key = "oath", FromHouse = from.Seat, Someone = who }); other.OathReady = S.Turn + Balance.OathRest(pace);
        }
        strangers.Clear(); if (S.Lesson != null) return;
        foreach (var h in Alive)
        {
            if (S.Turn < Balance.OathFrom || S.Turn < h.OathReady || h.Lancer != null || h.Decisions.Any(d => d.Key == "oath") || !rng.Chance(Balance.OathChance(pace))) continue;
            var o = (Office)rng.Int(3); int Talent(Office x) => x == o ? 8 + rng.Int(2) : 3 + rng.Int(4);
            var who = new Person { Id = S.NextId++, Name = $"{rng.Pick(Lore.Strangers.Where(n => h.Circle.All(p => p.Name.Split(' ')[0] != n)).ToList())} au {rng.Pick(Lore.Nobodies)}", Office = o, Wants = o, Trait = (Trait)rng.Int(5), Command = Talent(Office.Imperator), Cunning = Talent(Office.Politico), Blade = Talent(Office.Heir), Loyalty = 65, Sworn = true };
            h.Decisions.Add(new Decision { Id = S.NextId++, Key = "oath", Someone = who }); h.OathReady = S.Turn + Balance.OathRest(pace);
        }
    }
    public void TakeOath(House h, Decision d)
    {
        if (d.Someone is not { } p) return; h.Lancer = p; h.Mood(Color.Gold).AddLoyalty(-Balance.OathGold); foreach (var x in h.Circle.Where(x => x.Trait == Trait.Proud)) x.AddLoyalty(-Balance.OathProud);
        Show(HappeningKind.Oath, NewsKind.Politics, $"{p.Name}, whom nobody had heard of yesterday, kneels in front of everybody and rises as a lancer of {NameOf(h)}. The old families count the insult.", attacker: h.Seat, tale: new("") { Who = p.Name });
    }
    public void RefuseOath(House h, Decision d)
    {
        h.Mood(Color.Gold).AddLoyalty(Balance.OathRefused); if (d.Someone is not { } p) return; bool goes = d.FromHouse < 0 && rng.Chance(Balance.OathPasses); if (goes) strangers.Add((p, h));
        TellAll(NewsKind.Politics, $"{p.Name}, a lancer without a name, knelt to {NameOf(h)} and was sent away. " + (goes ? "Somebody will be glad of it." : "Nobody has seen them since."), tale: new("oath refused") { By = h.Seat, Who = p.Name });
    }

    /// <summary>A lancer in waiting takes an office. Whoever held it waits from now on, and does not like it.</summary>
    void Raise(House h, Person lancer, Office office)
    {
        var old = h.Circle.Find(p => p.Office == office); if (old is { GuestOf: >= 0 }) { Tell(h, NewsKind.Politics, $"{old.Name} left as a guest this turn and keeps the office. {lancer.Name} still waits.", tale: new("appoint") { Won = false, Who = lancer.Name, Whom = old.Name, Detail = office.ToString().ToLowerInvariant() }); return; }
        h.Lancer = old; if (old != null) { h.Circle.Remove(old); old.AddLoyalty(Balance.BenchedMood(old, office)); }
        lancer.Office = office; lancer.AddLoyalty(Balance.RaisedMood); h.Circle.Add(lancer); Remember(h);
        Tell(h, NewsKind.Politics, $"{lancer.Name} is now your {office}." + (old != null ? $" {old.Name} has to wait for another office." : ""), tale: new("appoint") { Who = lancer.Name, Whom = old?.Name ?? "", Detail = office.ToString().ToLowerInvariant() });
    }
    /// <summary>The lancer in waiting takes the place of somebody who has fallen or left.</summary>
    void StepIn(House h, Person lancer, Person gone)
    {
        h.Lancer = null; h.Circle.Remove(gone); lancer.Office = gone.Office; lancer.AddLoyalty(Balance.RaisedMood); h.Circle.Add(lancer);
        Tell(h, NewsKind.Politics, $"{lancer.Name}, your lancer in waiting, takes the place at once and is your {lancer.Office} now.", tale: Own);
    }
    /// <summary>Nobody with talent waits for ever.</summary>
    void Lancers()
    {
        foreach (var h in Alive)
        {
            Crews(h); if (h.Lancer is not { } p) continue; p.AddLoyalty(Balance.WaitingDrift(pace)); if (p.Loyalty >= Balance.Breaking) continue;
            h.Lancer = null; h.OathReady = S.Turn + Balance.OathRest(pace); Tell(h, NewsKind.Bad, $"{p.Name} is tired of waiting for an office. This morning the room was empty.", tale: new("lancer gone") { Who = p.Name });
        }
    }
}
