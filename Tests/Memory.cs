using RedRising.Rules;
using static RedRising.Rules.Lore;

/// <summary>Tests of what people and Houses remember, and of everything that the screens foresee: threats, claims, pacts and the count of the Senate.</summary>
static class MemoryTests
{
    /// <summary>Three Houses on Mars that hold only what they are given, with people whom nothing upsets.</summary>
    static Engine Set(int turns = 40, HouseId first = HouseId.Augustus, HouseId second = HouseId.Bellona, ulong seed = 77)
    {
        HouseId[] ids = [first, second, .. Enum.GetValues<HouseId>().Where(h => h != first && h != second && h != HouseId.Raa).Take(1)];
        var e = Engine.NewMatch(new MatchConfig { Seed = seed, Turns = turns, Map = MapSize.Mars, Seats = ids.Select(h => new Seat(h, true)).ToList() }); var s = e.S;
        foreach (var r in s.Regions) (r.Owner, r.Troops, r.Rising) = (Region.Minor, 6, 0);
        foreach (int r in new[] { Lykos, Agea, Tharsis }) (s.Regions[r].Owner, s.Regions[r].Troops) = (0, 10); foreach (int r in new[] { Syrtis, Hellas }) (s.Regions[r].Owner, s.Regions[r].Troops) = (1, 10); (s.Regions[Utopia].Owner, s.Regions[Utopia].Troops) = (2, 10);
        foreach (var h in s.Houses) { h.Credits = h.Helium = h.Influence = 200; h.Standing = 60; h.Decisions.Clear(); foreach (var m in h.Moods) (m.Loyalty, m.Fear) = (80, 20); foreach (var p in h.Circle) { (p.Loyalty, p.Trait, p.Wants) = (60, Trait.Devoted, p.Office); } foreach (var t in h.Ties) (t.Value, t.Why, t.Quiet) = (0, "", 0); }
        return e;
    }
    static void Must(bool ok, string what) { if (!ok) throw new Exception(what); }
    static void Near(double a, double b, string what) { if (Math.Abs(a - b) > .01) throw new Exception($"{what}: {a:0.###} instead of {b:0.###}"); }
    static void Turn(Engine e, params Order[] mine) => Both(e, mine, []);
    static void Both(Engine e, Order[] mine, Order[] theirs)
    {
        foreach (var (seat, list) in new[] { (0, mine), (1, theirs) }) for (int i = 0; i < list.Length; i++) if (Checker.Problem(e.View(seat), list[..i], list[i]) is { } no) throw new Exception($"{list[i].Kind}: {no}");
        e.Resolve([mine, theirs, []]);
    }
    static Person At(House h, Office o) => h.Holder(o)!;
    static Order Ask(House h, string key, int choice, Action<Decision>? more = null) { var d = new Decision { Id = 900 + h.Seat, Key = key }; more?.Invoke(d); h.Decisions.Add(d); return new(OrderKind.Answer) { Decision = d.Id, Choice = choice }; }
    static void War(Engine e, int a, int b) => e.S.Houses[a].Relations[b] = e.S.Houses[b].Relations[a] = Relation.War;

    public static void Run(Action<string, Func<bool>> check)
    {
        check("Every two people of a circle have a tie, whoever comes and goes, and it stays between -100 and 100", () =>
        {
            Parallel.For(1, 9, Sim.Threads, i =>
            {
                var e = Engine.NewMatch(i % 2 == 0 ? Sim.Config((ulong)i, 60, 4, map: MapSize.Mars) : Sim.Config((ulong)i, 60, 6, map: MapSize.System));
                while (!e.S.Over)
                {
                    foreach (var h in e.S.Houses.Where(h => h.Alive))
                    {
                        int n = h.Circle.Count; Must(h.Ties.Count == n * (n - 1) / 2 && h.Ties.All(t => t.A != t.B && h.Circle.Any(p => p.Id == t.A) && h.Circle.Any(p => p.Id == t.B) && t.Value is >= -100 and <= 100), $"ties of House {h.Id} on turn {e.S.Turn}");
                        Must(h.Feuds.Length == e.S.Houses.Count && h.Heat(h.Seat) == 0 && e.S.Houses.All(o => o.Heat(h.Seat) == h.Heat(o.Seat) && h.Heat(o.Seat) is >= 0 and <= 100), "a feud that only one side knows of");
                    }
                    e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), (ulong)i))]);
                }
            });
            return true;
        });
        check("Envy eats at a tie, contentment mends it, and a quarrel or a friendship moves loyalty as the window says", () =>
        {
            var e = Set(); var h = e.S.Houses[0]; var (sword, pen, heir) = (At(h, Office.Imperator), At(h, Office.Politico), At(h, Office.Heir)); double pace = e.View(0).Pace;
            sword.Wants = Office.Heir; h.Tie(sword.Id, heir.Id)!.Value = -60; h.Tie(pen.Id, heir.Id)!.Value = 55; double was = h.Tie(sword.Id, pen.Id)!.Value; double[] before = [sword.Loyalty, pen.Loyalty, heir.Loyalty];
            Must(Balance.TieWhy(sword, heir, h.Tie(sword.Id, heir.Id)!).Contains("wants to be Heir in place of"), "why"); Turn(e);
            Near(h.Tie(sword.Id, heir.Id)!.Value, -60 - 1.5 * pace, "envy"); Near(h.Tie(sword.Id, pen.Id)!.Value, was + pace, "time together");
            Near(sword.Loyalty - before[0], Balance.OfficeDrift(h.Id, sword, pace) - Balance.RiftDrift * pace, "the one who envies"); Near(pen.Loyalty - before[1], Balance.OfficeDrift(h.Id, pen, pace) + Balance.FriendDrift * pace, "the friend"); Near(heir.Loyalty - before[2], Balance.OfficeDrift(h.Id, heir, pace) + (Balance.FriendDrift - Balance.RiftDrift) * pace, "the one in between");
            return Balance.TieDrift(HouseId.Telemanus, h.Ties, sword.Id, 1) == 0 && Balance.TieDrift(HouseId.Telemanus, h.Ties, pen.Id, 1) > 0;
        });
        check("Giving two people the offices they want ends the envy, and taking one away begins it", () =>
        {
            var e = Set(); var h = e.S.Houses[0]; var (sword, heir) = (At(h, Office.Imperator), At(h, Office.Heir)); (sword.Wants, heir.Wants) = (Office.Heir, Office.Imperator); Must(!Balance.Rivals(sword, heir), "they would both like to change places");
            Turn(e, new Order(OrderKind.Appoint) { Person = sword.Id, Office = Office.Heir }); Must(h.Tie(sword.Id, heir.Id)!.Value > 29, "both are glad"); var f = Set(); h = f.S.Houses[0]; (sword, heir) = (At(h, Office.Imperator), At(h, Office.Heir)); sword.Wants = Office.Heir;
            Turn(f, new Order(OrderKind.Appoint) { Person = sword.Id, Office = Office.Heir }); return h.Tie(sword.Id, heir.Id)!.Value < -29 && Balance.TieWhy(sword, heir, h.Tie(sword.Id, heir.Id)!).Contains("in place of");
        });
        check("Two people who hate each other bring it before the House, each answer does what it says, and then there is quiet for a while", () =>
        {
            var e = Set(); var h = e.S.Houses[0]; var (a, b) = (At(h, Office.Imperator), At(h, Office.Politico)); int turns = 0; while (h.Decisions.All(d => d.Key != "quarrel")) { Must(turns++ < 30, "they never quarrel"); h.Tie(a.Id, b.Id)!.Value = -80; h.Decisions.Clear(); Turn(e); }
            var d = h.Decisions.Single(); Must(d.Person == a.Id && d.Other == b.Id || d.Person == b.Id && d.Other == a.Id, "who is it"); Must(h.Tie(a.Id, b.Id)!.Quiet >= e.S.Turn + 4, "no rest");
            string said = Events.Fill(Events.Of("quarrel").Text, d, h, _ => "?"); Must(!said.Contains('{') && said.Contains(a.Name.Split(' ')[0]) && said.Contains(b.Name.Split(' ')[0]), said);
            for (int choice = 0; choice < 4; choice++)
            {
                double[] After(int how)
                {
                    var x = Set(); var me = x.S.Houses[0]; var (one, two) = (At(me, Office.Imperator), At(me, Office.Politico)); me.Tie(one.Id, two.Id)!.Value = -60; double gold = me.Influence;
                    if (how >= 0) Turn(x, Ask(me, "quarrel", how, q => (q.Person, q.Other) = (one.Id, two.Id))); else Turn(x); return [one.Loyalty, two.Loyalty, me.Tie(one.Id, two.Id)!.Value, me.Influence];
                }
                var (plain, now) = (After(-1), After(choice)); double drift = choice == 2 ? Balance.RiftDrift * e.View(0).Pace : 0;
                var (first, second, tie) = choice switch { 0 => (Balance.QuarrelChosen, -Balance.QuarrelPassed, -Balance.QuarrelHurt), 1 => (-Balance.QuarrelPassed, Balance.QuarrelChosen, -Balance.QuarrelHurt), 2 => (Balance.QuarrelPeace, Balance.QuarrelPeace, 60), _ => (-Balance.QuarrelIgnored, -Balance.QuarrelIgnored, 0) };
                Near(now[0] - plain[0], first + drift, $"answer {choice}, first"); Near(now[1] - plain[1], second + drift, $"answer {choice}, second"); Near(now[2] - plain[2], tie, $"answer {choice}, tie"); Near(now[3] - plain[3], choice == 2 ? -Balance.QuarrelPrice : 0, $"answer {choice}, price");
            }
            return true;
        });
        check("Whoever loses a friend loses loyalty, and a stranger does not", () =>
        {
            for (ulong seed = 1; seed < 60; seed++)
            {
                var e = Set(seed: seed); var h = e.S.Houses[0]; var (friend, other, heir) = (At(h, Office.Imperator), At(h, Office.Politico), At(h, Office.Heir)); heir.Blade = 1; At(e.S.Houses[1], Office.Heir).Blade = 10; h.Tie(friend.Id, heir.Id)!.Value = 70; double was = friend.Loyalty, cold = other.Loyalty;
                Turn(e, Ask(h, "duel", 0, d => d.FromHouse = 1)); if (h.Circle.Contains(heir)) continue; double pace = e.View(0).Pace;
                Near(friend.Loyalty - was, .5 * pace - Balance.MournsDeath, "the friend"); Near(other.Loyalty - cold, .5 * pace, "the other one"); Must(h.News.Any(n => n.Text.Contains("has buried a friend")), "nobody says so");
                Must(h.Heat(1) == Balance.BloodDeath - Balance.BloodCools(pace) && e.View(0).Rival(1)!.BloodWhy.StartsWith("Their ") && e.View(1).Rival(0)!.BloodWhy.StartsWith("Your "), "the feud"); return true;
            }
            return false;
        });
        check("Blood between two Houses becomes a feud: everybody hears of it, war needs no other reason, and peace lets it cool", () =>
        {
            var e = Set(); var (a, b) = (e.S.Houses[0], e.S.Houses[1]); a.Relations[1] = b.Relations[0] = Relation.Truce; a.TruceEnds[1] = b.TruceEnds[0] = 30;
            Turn(e, new Order(OrderKind.DeclareWar) { House = 1, Choice = Balance.BreakTruce }); Must(a.Heat(1) == Balance.BloodBreak && b.Heat(0) == Balance.BloodBreak && !e.View(0).Rival(1)!.Feud, "a broken word");
            int seat = Hellas; e.S.Regions[Argyre].Owner = 0; e.S.Regions[Argyre].Troops = 60; foreach (int at in new[] { Hellas, Syrtis }) if (e.View(0).Borders(at)) seat = at; int from = e.S.Links(seat).First(l => e.S.Regions[l].Owner == 0); e.S.Regions[from].Troops = 60; e.S.Regions[seat].Troops = 1;
            Turn(e, new Order(OrderKind.March) { From = from, Region = seat, Amount = 40 }); double heat = Balance.BloodBreak + (Balance.Capital(seat) ? Balance.BloodCity : Balance.BloodLand); Near(b.Heat(0), heat, "a lost province"); a.Feuds[1].Heat = b.Feuds[0].Heat = 48; e.S.Regions[from].Troops = 60;
            int next = e.S.Regions.First(r => r.Owner == 1).Id; e.S.Regions[next].Troops = 1; int start = e.S.Links(next).First(); e.S.Regions[start].Owner = 0; e.S.Regions[start].Troops = 60; e.S.Regions[Phobos].Owner = 1; Turn(e, new Order(OrderKind.March) { From = start, Region = next, Amount = 40 });
            Must(e.S.Houses.All(h => h.News.Any(n => n.Tale?.Tag == "feud")) && e.View(0).Rival(1)!.Feud && e.View(2).Rival(1)!.Feuds!.Contains(0), "nobody hears of the feud"); a.Relations[1] = b.Relations[0] = Relation.Peace; a.Cause[1] = b.Cause[0] = false; a.Feuds[1].Heat = b.Feuds[0].Heat = 51; Must(a.Entitled(1) && b.Entitled(0) && e.View(0).Rival(1)!.HasCause && Balance.PriceOf(a, new Order(OrderKind.DeclareWar) { House = 1 }).Influence == 0, "no just cause");
            Turn(e); Must(e.S.Houses[0].Heat(1) < 51, "it does not cool"); for (int i = 0; i < 6; i++) { foreach (var h in e.S.Houses) h.Decisions.Clear(); Turn(e); } Must(!a.Entitled(1) && !b.Entitled(0) && Balance.PriceOf(a, new Order(OrderKind.DeclareWar) { House = 1 }).Influence > 0, "the just cause outlives the feud"); return a.Heat(1) < 50 && a.News.Any(n => n.Tale?.Tag == "feud over");
        });
        check("Changing places means the same to both, whichever of the two the order names", () =>
        {
            foreach (var (one, two, want) in new[] { (Office.Heir, Office.Heir, -30.0), (Office.Heir, Office.Imperator, 30), (Office.Politico, Office.Politico, -8), (Office.Heir, Office.Politico, -8), (Office.Imperator, Office.Imperator, -30) }) foreach (bool other in new[] { false, true })
            {
                var e = Set(); var h = e.S.Houses[0]; var (sword, heir) = (At(h, Office.Imperator), At(h, Office.Heir)); (sword.Wants, heir.Wants) = (one, two); double told = Balance.Swapped(sword, heir); Near(told, want, $"{one} and {two}"); Near(Balance.Swapped(heir, sword), want, $"{two} and {one}");
                Turn(e, other ? new Order(OrderKind.Appoint) { Person = heir.Id, Office = Office.Imperator } : new Order(OrderKind.Appoint) { Person = sword.Id, Office = Office.Heir }); Must(sword.Office == Office.Heir && heir.Office == Office.Imperator, "they stayed"); double now = h.Tie(sword.Id, heir.Id)!.Value;
                Near(now, want + Balance.TieGrowth(sword, heir, want, e.View(0).Pace), $"{one} and {two}, {other}"); Must(h.Tie(sword.Id, heir.Id)!.Why.Contains("both are glad") == want > 0, h.Tie(sword.Id, heir.Id)!.Why);
            }
            return true;
        });
        check("The answers to a quarrel name the loss that each of the two will really feel", () =>
        {
            var e = Set(); var h = e.S.Houses[0]; var (a, b) = (At(h, Office.Imperator), At(h, Office.Politico)); b.Trait = Trait.Proud; h.Tie(a.Id, b.Id)!.Value = 0; double was = b.Loyalty, drift = Balance.OfficeDrift(h.Id, b, e.View(0).Pace); var order = Ask(h, "quarrel", 0, q => (q.Person, q.Other) = (a.Id, b.Id)); var d = h.Decisions.Single();
            string hint = Events.Fill(Events.Of("quarrel").Options[0].Hint, d, h, _ => "?"); double loss = -b.Feels(-Balance.QuarrelPassed); Must(loss > Balance.QuarrelPassed && hint.Contains(FormattableString.Invariant($"loyalty -{loss:0.#}, the quarrel")) && !hint.Contains('{'), hint);
            foreach (var o in Events.Of("quarrel").Options) Must(!Events.Fill(o.Hint, d, h, _ => "?").Contains('{'), o.Hint); Turn(e, order); Near(b.Loyalty, was - loss + b.Feels(drift), "the proud one"); return h.News.Any(n => n.Text.Contains(FormattableString.Invariant($"−{loss:0.#}")));
        });
        check("A quarrel ends with the death of one of the two, and an answer that came too late costs nothing", () =>
        {
            int late = 0; for (ulong seed = 1; seed < 80 && late < 3; seed++)
            {
                var e = Set(seed: seed); var h = e.S.Houses[0]; var foe = e.S.Houses[1]; var (heir, pen) = (At(h, Office.Heir), At(h, Office.Politico)); heir.Blade = 1; At(foe, Office.Heir).Blade = 10; double gold = h.Influence, calm = pen.Loyalty;
                var mine = Ask(h, "quarrel", 2, q => (q.Person, q.Other) = (heir.Id, pen.Id)); var theirs = Ask(foe, "duel", 0, q => q.FromHouse = 0); double income = Balance.IncomeOf(e.View(0)).Influence; Both(e, [mine], [theirs]);
                bool gone = h.News.Any(n => n.Text.Contains("one of the two is gone")); Must(!h.News.Any(n => n.Text.Contains("somebody")), "somebody"); if (!gone) continue; late++; Must(!h.Circle.Contains(heir) && !h.News.Any(n => n.Text.Contains("shake hands")), "it was answered all the same"); Must(h.News.Any(n => n.Text.Contains("What you paid has been returned")), "the price");
            }
            return late == 3;
        });
        check("A kind deed cools a feud, but it is never told as the reason for it, and the price of blood reaches the other House", () =>
        {
            var e = Set(); var (a, b) = (e.S.Houses[0], e.S.Houses[1]); foreach (var (x, y, why) in new[] { (a, 1, "You took Hellas from them."), (b, 0, "They took Hellas from you.") }) (x.Feuds[y].Heat, x.Feuds[y].Why) = (99, why); var twin = new Engine(Save.Read(Save.Write(e.S))); Turn(twin, Ask(twin.S.Houses[0], "feud", 2, d => d.FromHouse = 1)); Turn(e, Ask(a, "feud", 0, d => d.FromHouse = 1));
            Near(b.Credits - twin.S.Houses[1].Credits, Balance.FeudPrice, "the silver"); return a.Heat(1) < 99 && a.Feuds[1].Why == "You took Hellas from them." && b.Feuds[0].Why == "They took Hellas from you.";
        });
        check("The price of blood cools a feud for both sides, an oath feeds it, and silence costs nothing", () =>
        {
            foreach (int choice in new[] { 0, 1, 2 })
            {
                var e = Set(); var (a, b) = (e.S.Houses[0], e.S.Houses[1]); a.Feuds[1].Heat = b.Feuds[0].Heat = 70; double pace = e.View(0).Pace, gold = a.Credits; var income = Balance.IncomeOf(e.View(0)); Turn(e, Ask(a, "feud", choice, d => d.FromHouse = 1));
                Near(a.Heat(1), 70 - Balance.BloodCools(pace) + (choice == 0 ? -Balance.BloodPaid : choice == 1 ? Balance.FeudOath : 0), $"answer {choice}"); Must(a.Heat(1) == b.Heat(0), "both sides"); Must(choice != 0 || b.News.Any(n => n.Text.Contains("price of blood")), "they were not told");
            }
            return true;
        });
        check("An answer comes back some turns later with what became of it, and the House does not know in advance", () =>
        {
            int came = 0, all = 0; var echoes = Events.All.SelectMany(x => x.Options.Select((o, i) => (x.Key, i, o.Echo))).Where(x => x.Echo != "").ToList(); Must(echoes.Count == 14 && echoes.All(x => Events.All.Any(e => e.Key == x.Echo) && Events.Special(x.Echo)), "an echo without an event");
            Must(Events.All.Where(x => Events.Special(x.Key) && !Events.Brought(x.Key) && x.Key is not ("quarrel" or "feud")).All(x => echoes.Any(y => y.Echo == x.Key)), "an event that nothing leads to");
            foreach (var (key, choice, echo) in echoes) for (ulong seed = 1; seed < 5; seed++)
            {
                var e = Set(seed: seed); var h = e.S.Houses[0]; int asked = e.S.Turn; all++; Turn(e, Ask(h, key, choice)); Must(e.View(0).Me.Echoes.Count == 0, "the player can see the future"); if (h.Echoes.Count == 0) continue; came++; int due = h.Echoes.Single().Due; Must(due - asked is >= 2 and <= 6, $"after {due - asked} turns");
                // An oath or a challenge comes first, and then the House hears of it one turn later.
                if (seed == 1) { while (e.S.Turn < due || h.Echoes.Any(x => x.Key == echo)) { Must(e.S.Turn < due + 4 && h.Decisions.All(d => d.Key != echo), $"{echo} was due on turn {due}"); h.Decisions.Clear(); Turn(e); } Must(h.Decisions.Any(d => d.Key == echo), $"{echo} never came"); }
            }
            return (double)came / all is > .55 and < .92;
        });
        check("A match from version 0.6, which knows no ties and no feuds, goes on", () =>
        {
            var e = Engine.NewMatch(Sim.Config(5, 40, 4)); for (int i = 0; i < 8; i++) e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), 5))]);
            string old = System.Text.RegularExpressions.Regex.Replace(Save.Write(e.S), "\"(Ties|Echoes|Feuds)\":\\s*\\[(?:[^\\[\\]]|\\[[^\\[\\]]*\\])*\\],?", ""); Must(!old.Contains("\"Ties\"") && !old.Contains("\"Feuds\""), "the old save knows them"); var s = Save.Read(old); Must(s.Houses.All(h => h.Ties.Count == 0 && h.Feuds.Length == 0), "not empty"); _ = PlayerView.For(s, 0);
            var on = new Engine(s); Must(on.View(0).Me.Ties.Count == 3, "no ties"); while (!on.S.Over) on.Resolve([.. on.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(on.View(h.Seat), 5))]); return true;
        });

        // ------------------------------------------------------------ what the screens foresee

        check("The count of the Senate adds up to the score of every House, and stays secret until the end", () =>
        {
            foreach (ulong seed in new ulong[] { 3, 4, 5, 6 })
            {
                var e = Engine.NewMatch(Sim.Config(seed, 20, 4)); while (!e.S.Over) { Must(e.View(0).Tallies.Count == 0, "told too soon"); e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), seed))]); }
                var v = e.View(0); Must(v.Tallies.Count == 4, "no count"); for (int i = 0; i < 4; i++) { var p = v.Tallies[i].Points; Must(p.Provinces + p.Worlds + p.Seat + p.Standing + p.Colors + p.Reforms == (int)v.Scores[i], $"seat {i} on seed {seed}"); }
            }
            return true;
        });
        check("The claim window counts the turns as the match does, for a claim that holds", () =>
        {
            var e = Set(); foreach (var r in e.S.Regions.Where(r => r.Owner == Region.Minor).Take(9)) (r.Owner, r.Troops) = (0, 40); foreach (var r in e.S.Regions.Where(r => r.Owner == 0)) r.Troops = 60; var v = e.View(0); Must(ClaimPlan.Needs(v).All(x => x.Met) && Checker.ClaimProblem(v) == null, "the terms");
            var (first, last) = ClaimPlan.Span(v); Must(first == e.S.Turn + 1 && last == e.S.Turn + v.ClaimHold && !ClaimPlan.TooLate(v), "the plan"); Turn(e, new Order(OrderKind.PressClaim)); while (!e.S.Over) { Must(ClaimPlan.Span(e.View(0)).Last == last, $"another end on turn {e.S.Turn}"); Turn(e); } Must(e.S.Outcome == Outcome.Claim && e.S.Turn == last, $"won on turn {e.S.Turn}, not {last}");
            var late = Set(20); late.S.Turn = 18; Must(ClaimPlan.TooLate(late.View(0)), "too late"); late.S.Turn = 20 - late.View(0).ClaimHold; return !ClaimPlan.TooLate(late.View(0));
        });
        check("The longer a claim has been held, the less its fall costs, and the window knows how much", () =>
        {
            double Falls(int turns)
            {
                var e = Set(); foreach (var r in e.S.Regions.Where(r => r.Owner == Region.Minor).Take(9)) (r.Owner, r.Troops) = (0, 60); foreach (var r in e.S.Regions.Where(r => r.Owner == 0)) r.Troops = 60; Turn(e, new Order(OrderKind.PressClaim)); for (int i = 0; i < turns; i++) Turn(e);
                Must(e.S.Houses[0].Claiming && e.S.Houses[0].ClaimTurns == turns, $"{e.S.Houses[0].ClaimTurns} turns instead of {turns}"); var twin = new Engine(Save.Read(Save.Write(e.S))); Turn(twin); e.S.Regions[Agea].Owner = 1; Turn(e); Must(!e.S.Houses[0].Claiming, "it stands"); return twin.S.Houses[0].Standing - e.S.Houses[0].Standing;
            }
            double[] fell = [Falls(0), Falls(1)]; Must(Math.Abs(fell[0] - fell[1] - 3) < 1.6, $"{fell[0]:0.0} and {fell[1]:0.0}"); return Balance.ClaimFall(0) == Balance.ClaimShame && Balance.ClaimFall(1) == 9 && Balance.ClaimFall(2) == 6 && Balance.ClaimFall(9) == 6 && Balance.ClaimFall(-1) == Balance.ClaimShame;
        });
        check("The staff's estimate of a threat is the chance with which the province falls", () =>
        {
            Engine Field() { var e = Set(); War(e, 0, 1); int near = e.S.Links(Agea).First(l => e.S.Regions[l].Owner != 0); e.S.Regions[near].Owner = 1; e.S.Regions[near].Troops = 14; e.S.Regions[Agea].Troops = 9; e.S.Houses[1].Helium = 500; return e; }
            var f = Field(); var v = f.View(0); var d = Threats.To(v, v.Regions[Agea], 9, v.Me).First(x => x.Foe.Seat == 1); int from = f.S.Links(Agea).First(l => f.S.Regions[l].Owner == 1); Must(d.Near >= 14 && d.Open, "who stands there"); int falls = 0, n = 900;
            for (int i = 0; i < n; i++) { var e = Field(); var again = new Engine(Save.Read(Save.Write(e.S))); again.S.RngState = (ulong)i * 7919 + 11; again = new Engine(again.S); again.Resolve([[], [new Order(OrderKind.March) { From = from, Region = Agea, Amount = 13 }], []]); if (again.S.Regions[Agea].Owner == 1) falls++; }
            double chance = Balance.WinChance(13 * Balance.KnownQuality(d.Foe), Threats.Walls(v, v.Me, v.Regions[Agea], 9)); Must(Math.Abs((double)falls / n - chance) < .12, $"{(double)falls / n:0.00} instead of {chance:0.00}");
            // A rain is only foretold where it could fall, and a truce keeps a House off the list until a claim ends it.
            f.S.Houses[1].RainReady = f.S.Turn + 3; Must(Threats.To(f.View(0), f.View(0).Regions[Agea], 9, f.View(0).Me).First(x => x.Foe.Seat == 1).Rain == null, "a fleet in the docks"); foreach (var (x, y) in new[] { (0, 1), (1, 0) }) (f.S.Houses[x].Relations[y], f.S.Houses[x].TruceEnds[y]) = (Relation.Truce, 30);
            // A truce that was accepted this very turn holds before anybody marches.
            var g = Field(); var soon = g.View(0); var me = soon.Me; Must(Threats.To(soon, soon.Regions[Agea], 9, me).Any(x => x.Foe.Seat == 1), "a war is no danger"); me.Relations[1] = Relation.Truce; Must(Threats.To(soon, soon.Regions[Agea], 9, me).All(x => x.Foe.Seat != 1), "the new truce does not count");
            // A fleet that is ready on the turn after a claim counts for the claim, and not for today.
            g.S.Houses[1].RainReady = g.S.Turn + 1; var next = g.View(0); Must(Threats.To(next, next.Regions[Agea], 9, next.Me).First(x => x.Foe.Seat == 1).Rain == null && Threats.To(next, next.Regions[Agea], 9, next.Me, claim: true).First(x => x.Foe.Seat == 1).Rain != null, "the turn after the claim");
            var calm = f.View(0); return Threats.To(calm, calm.Regions[Agea], 9, calm.Me).All(x => x.Foe.Seat != 1) && Threats.To(calm, calm.Regions[Agea], 9, calm.Me, claim: true).Any(x => x.Foe.Seat == 1);
        });
        check("A courtship lasts as many visits as the window says", () =>
        {
            var e = Set(); int at = e.S.Regions.First(r => r.Owner == Region.Minor && e.View(0).Borders(r.Id) && r.Id != SouthernIce).Id; var plan = Talks.Court(e.View(0), at); int visits = 0; while (e.S.Regions[at].Owner == Region.Minor) { Must(visits++ < 20, "never"); e.S.Houses[0].Influence = 200; e.S.Houses[0].Decisions.Clear(); Turn(e, new Order(OrderKind.Court) { Region = at }); }
            return visits == plan.Visits && e.S.Turn - 1 == plan.Joins;
        });
        check("The rivals sign and refuse a truce about as often as the window suggests, and one broken word is not forgotten", () =>
        {
            var e0 = Set(); War(e0, 0, 1); var v0 = e0.View(0); var r0 = v0.Rival(1)! with { Human = false }; Must(Talks.Truce(v0, r0 with { Broken = 1 }).Mood <= Openness.Doubtful && Talks.Truce(v0, r0 with { Broken = 2 }).Mood == Openness.Closed && Talks.Guest(v0, r0 with { Broken = 2 }).Mood == Openness.Closed, "a broken word");
            e0.S.Houses[1].Broken.Add(0); Must(e0.View(0).Rival(1)!.Broken == 1 && e0.View(1).Rival(0)!.Broken == 0, "who broke it");
            var signed = new Dictionary<Openness, (int Yes, int All)>();
            Parallel.For(1, 40, Sim.Threads, i =>
            {
                var e = Engine.NewMatch(Sim.Config((ulong)i, 40, 4)); while (!e.S.Over)
                {
                    foreach (var h in e.S.Houses.Where(h => h.Alive)) { var v = e.View(h.Seat); foreach (var r in v.Rivals.Where(r => r.Alive && r.Relation == Relation.War))
                    {
                        var (mood, _) = Talks.Truce(v, r with { Human = false }); var s = Save.Read(Save.Write(e.S)); s.Houses[r.Seat].Decisions.Add(new Decision { Id = 9999, Key = "truce", FromHouse = h.Seat });
                        bool yes = Ai.Decide(PlayerView.For(s, r.Seat), (ulong)i).Any(o => o.Kind == OrderKind.Answer && o.Decision == 9999 && o.Choice == 0); lock (signed) { var (a, b) = signed.GetValueOrDefault(mood); signed[mood] = (a + (yes ? 1 : 0), b + 1); }
                    } }
                    e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)Ai.Decide(e.View(h.Seat), (ulong)i))]);
                }
            });
            double Share(Openness o) => signed.TryGetValue(o, out var x) ? (double)x.Yes / x.All : double.NaN; string all = string.Join(", ", signed.OrderBy(x => x.Key).Select(x => $"{x.Key} {x.Value.Yes} of {x.Value.All}")); Console.WriteLine("      " + all);
            Must(!(Share(Openness.Eager) < .85) && !(Share(Openness.Closed) > .1) && !(Share(Openness.Doubtful) > .35) && !(Share(Openness.Open) < .5), all); return true;
        });
    }
}
