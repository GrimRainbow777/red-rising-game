namespace RedRising.Rules;

/// <summary>What could be done about it: proposals that can be ordered with one click, everything together for the council, and a word before an order.</summary>
public static partial class Counsel
{
    sealed partial class Desk
    {
        // ---------------------------------------------------------------- the pieces of a plan

        string? Fits(IEnumerable<Order> given, IEnumerable<Order> wanted) { var l = given.ToList(); foreach (var o in wanted) { if ((Checker.Problem(v, l, o) ?? Checker.Signing(v, l, o)) is { } no) return no; l.Add(o); } return null; }
        /// <summary>Orders that can wait a turn, those that are missed least first.</summary>
        static readonly OrderKind[] small = [OrderKind.Informants, OrderKind.Screens, OrderKind.Suborn, OrderKind.Build, OrderKind.Duel, OrderKind.Recruit, OrderKind.Intimidate, OrderKind.Favor, OrderKind.Reform, OrderKind.Reward, OrderKind.Relief, OrderKind.Crackdown, OrderKind.Court];
        /// <param name="dear">So important that small orders which are planned already may have to give way for it, and that it is worth knowing when it cannot be paid.</param>
        Proposal? Propose(string key, Matter m, string text, string why, List<Order> wanted, double before = double.NaN, double after = double.NaN, int region = -1, int house = -1, bool dear = false)
        {
            if (wanted.Count == 0 || why == "") return null; var gone = new List<Order>(); string? problem = Fits(plan, wanted);
            if (problem != null && dear)
            {
                var rest = plan.ToList(); foreach (var o in plan.Where(o => small.Contains(o.Kind)).OrderBy(o => Array.IndexOf(small, o.Kind))) { rest.Remove(o); gone.Add(o); if (Fits(rest, wanted) == null) { problem = null; break; } }
                if (problem != null) gone.Clear(); foreach (var o in gone.ToList()) if (Fits(rest.Append(o), wanted) == null) { rest.Add(o); gone.Remove(o); }
            }
            used.Add(chosen); return problem != null && !dear ? null : new(key, m, text, why, wanted, gone, before, after, problem) { Region = region, House = house, Line = chosen };
        }
        static string List(IEnumerable<string> names) { var l = names.ToList(); return l.Count < 2 ? string.Concat(l) : string.Join(", ", l.Take(l.Count - 1)) + " and " + l[^1]; }
        string Marching(string verb, int to, IReadOnlyList<Order> columns) => $"{verb} {(verb == "March" ? "" : Lore.InText(to) + " with ")}{Legions(columns.Sum(o => o.Amount))} from {List(columns.Select(o => Lore.InText(o.From)))}{(verb == "March" ? " to " + Lore.InText(to) : "")}";
        static List<Order> Columns(IEnumerable<(int Id, int N)> from, int to, int need) { var l = new List<Order>(); foreach (var (id, n) in from) { int k = Math.Min(n, need); if (k <= 0) break; l.Add(new(OrderKind.March) { From = id, Region = to, Amount = k }); need -= k; } return l; }

        /// <summary>The chance that a province falls by land with that many legions in it, to all enemies together, or half of what the worst neighbor at peace could do.</summary>
        double Risk(int region, int legions, bool quiet = true)
        {
            var all = Look(region).All; var r = v.Regions[region]; double open = Threats.Together(v, r, legions, Ready(), all.Where(d => d.Open), false), walls = quiet ? Threats.Walls(v, Ready(), r, legions) : 0;
            return quiet ? Math.Max(open, .5 * all.Where(d => !d.Open && d.Near > 0).Select(d => Balance.WinChance(d.Power, walls)).DefaultIfEmpty(0).Max()) : open;
        }
        readonly Dictionary<int, int> needs = [];
        /// <summary>Legions that a province needs to be safe. Where there are fewer all of them should stay, because every one that leaves makes it worse. The seat is what everybody wants, so there those who are still at peace with us count as well. Where the Rising is about to break out, an empty garrison is the end of it.</summary>
        int Needs(int region)
        {
            if (needs.TryGetValue(region, out int k)) return k; double limit = v.Me.Claiming && ClaimPlan.Spare(v) <= 0 ? .1 : .3; if (region == v.Throne && v.Me.Claiming) return needs[region] = 99;
            k = v.Regions[region].Rising is >= Balance.UprisingFrom - 7 and var hot && Balance.UprisingMood(hot, v.Me.Mood(Color.Red).Loyalty) == Rules.Uprising.Massacre ? (int)(hot / 11) + 3 : 1; while (k < 60 && (Risk(region, k) > limit || region == v.Throne && Threats.To(v, v.Regions[region], k, Ready()).Any(d => d.Foe.Relation == Relation.Peace && d.Chance > .5))) k++; return needs[region] = k;
        }
        int Spare(int region) => Math.Min(Checker.Free(v, plan, region), Threats.Garrison(v, plan, region) - Needs(region));

        // ---------------------------------------------------------------- what they propose

        Proposal? Cover(int region, bool dear = false)
        {
            // Legions that are sent and do not save the province are only lost with it.
            var now = Look(region); double before = now.Land; if (before < (dear ? .25 : .5)) return null;
            var from = v.Links(region).Where(v.IsMine).Select(i => (Id: i, N: Spare(i))).Where(x => x.N > 0).OrderByDescending(x => x.N).Take(3).ToList(); int all = from.Sum(x => x.N); if (all == 0) return null;
            int need = 1; while (need < all && Risk(region, now.Troops + need, false) > (dear ? .15 : .35)) need++; double after = Risk(region, now.Troops + need, false); if (after > (dear ? before - .15 : Math.Min(.6, before - .25))) return null;
            var orders = Columns(from, region, need); return Propose($"cover {region}", Matter.Cover, Marching("March", region, orders), Say("why cover", Words(("P", Lore.InText(region)), ("Host", Legions(orders.Sum(o => o.Amount))), ("B", Percent(before)), ("C", Percent(after))), region == v.Throne && v.Me.Claiming ? "claiming" : ""), orders, before, after, region, dear: dear);
        }
        /// <summary>New legions for a province. They are ready only when the next turn begins, so this is for a danger that will still be there.</summary>
        /// <param name="foe">A House that is not at war with us yet. Without one it is about all open enemies.</param>
        /// <param name="sky">It is about an Iron Rain.</param>
        Proposal? Raise(int region, RivalView? foe = null, bool sky = false)
        {
            if (v.Turn == v.Turns || Planned(OrderKind.Recruit, region)) return null; int here = Threats.Garrison(v, plan, region), most = 0; while (most < Balance.MostRecruits && Checker.Problem(v, plan, new(OrderKind.Recruit) { Region = region, Amount = most + 1 }) == null) most++; if (most == 0) return null;
            var d = foe == null ? null : Threats.To(v, v.Regions[region], here, Ready()).Find(x => x.Foe.Seat == foe.Seat); if (foe != null && d == null) return null; double Odds(int more) => sky ? Threats.Together(v, v.Regions[region], here + more, Ready(), Look(region).All.Where(x => x.Open), true) : d == null ? Risk(region, here + more, false) : Balance.WinChance(d.Power, Threats.Walls(v, Ready(), v.Regions[region], here + more));
            int n = 1; while (n < most && Odds(n) > .3) n++; double before = Odds(0), after = Odds(n); if (after > before - .25 || foe == null && before >= .5 && after > .5) return null; var o = new Order(OrderKind.Recruit) { Region = region, Amount = n };
            // Why nobody marches there instead: because nobody is there, because they are needed where they are, or because it would not be enough.
            var next = v.Links(region).Where(v.IsMine).ToList(); string state = foe == null ? "war" : "peace", now = foe != null || sky || before < .5 || Cover(region) != null ? "" : next.Sum(l => Checker.Free(v, plan, l)) == 0 ? " alone" : next.All(l => Spare(l) <= 0) ? " needed" : " few";
            return Propose($"raise {region}", Matter.Cover, $"Raise {Legions(n)} in {Lore.InText(region)}", Say("why raise", Words(("P", Lore.InText(region)), ("A", foe == null ? "" : NameOf(foe.Id)), ("Host", Legions(n)), ("B", Percent(before)), ("C", Percent(after))), state + now, state), [o], before, after, region, foe?.Seat ?? -1);
        }
        /// <summary>What could be taken next if there were more legions beside it: the province, the one from which to march, the legions that can be spared there, and how many more it takes.</summary>
        IEnumerable<(RegionView To, int Home, int Free, int Lack, Func<int, double> Odds)> Next(int seat = -1)
        {
            foreach (var t in v.Regions.Where(t => !v.IsMine(t.Id) && t.Troops != null && v.Borders(t.Id) && !Attacked(t.Id) && !Signing(t.Owner) && !Dear(t) && (seat < 0 || t.Owner == seat) && v.Rival(t.Owner) is null or { Relation: Relation.War }).OrderByDescending(t => Worth(t.Id) - t.Troops!.Value))
            {
                double P(int n) => Balance.Forecast(v, new(OrderKind.March) { Region = t.Id, Amount = n }, [], Ready()) ?? 0; double odds = t.Owner >= 0 ? .9 : .75; var (home, free) = v.Links(t.Id).Where(v.IsMine).Select(i => (i, Threats.Garrison(v, plan, i) - Needs(i))).MaxBy(x => x.Item2);
                int n = Math.Max(1, 1 - free); while (n < 3 * Balance.MostRecruits && P(free + n) < odds) n++; if (n < 3 * Balance.MostRecruits) yield return (t, home, free, n, P);
            }
        }
        /// <summary>Legions raised today for an attack on the next turn, where a garrison next door is only a little too strong, as long as there is helium-3 left for that march.</summary>
        Proposal? Muster(int seat = -1)
        {
            if (v.Turn == v.Turns || Planned(OrderKind.Recruit)) return null; double fuel = Checker.Left(v, plan).Helium + Soon.Coming(v, plan).Helium;
            foreach (var (t, home, free, lack, odds) in Next(seat))
            {
                Order Raise(int n) => new(OrderKind.Recruit) { Region = home, Amount = n }; bool Pays(int n) => Checker.Problem(v, plan, Raise(n)) == null && Balance.PriceOf(v.Me, Raise(n)).Helium + Balance.PriceOf(v.Me, new(OrderKind.March) { From = home, Region = t.Id, Amount = free + n }).Helium <= fuel;
                if (!Pays(lack)) continue; int n = Pays(lack + 1) ? lack + 1 : lack;
                return Propose($"raise {home}", Matter.Strike, $"Raise {Legions(n)} in {Lore.InText(home)}", Say("why muster", Words(("P", Lore.InText(t.Id)), ("Guard", Legions(t.Troops!.Value)), ("Host", Legions(n)), ("C", Percent(odds(free + n))))), [Raise(n)], region: home, house: t.Owner) is { } p ? p with { Aim = t.Id } : null;
            }
            return null;
        }
        /// <summary>Whether a truce is offered to this House, or about to be. Nobody asks for peace and attacks on the same turn.</summary>
        bool Signing(int seat) => seat >= 0 && plan.Any(o => o.Kind is OrderKind.OfferTruce or OrderKind.Hostage && o.House == seat);
        /// <summary>The best attacks on provinces whose garrison is known, with the legions that can be spared next door.</summary>
        /// <param name="house">The least chance against a great House, and other the same against minor Houses and rebels.</param>
        /// <param name="made">Orders that go out together with these.</param>
        /// <param name="everything">Also legions that would be missed at home.</param>
        List<(double Score, RegionView To, double Chance, List<Order> Orders)> Strikes(double house, double other, IReadOnlyList<Order>? made = null, bool everything = false, int seat = -1, int region = -1)
        {
            var list = new List<(double, RegionView, double, List<Order>)>(); IReadOnlyList<Order> given = made == null ? plan : [.. plan, .. made];
            foreach (var t in v.Regions.Where(t => !v.IsMine(t.Id) && t.Troops != null && v.Borders(t.Id) && (region < 0 || t.Id == region) && (seat < 0 || t.Owner == seat) && given.All(o => !(o.Kind is OrderKind.March or OrderKind.IronRain or OrderKind.Court && o.Region == t.Id))))
            {
                var foe = v.Rival(t.Owner); if (Signing(t.Owner) || foe != null && foe.Relation != Relation.War && !given.Any(o => o.Kind == OrderKind.DeclareWar && o.House == foe.Seat && o.Choice != Balance.BreakTruce)) continue;
                var from = v.Links(t.Id).Where(v.IsMine).Select(i => (Id: i, N: everything ? Checker.Free(v, given, i) : Spare(i))).Where(x => x.N > 0).OrderByDescending(x => x.N).Take(2).ToList(); int all = from.Sum(x => x.N); if (all == 0) continue;
                double P(int n) => Balance.Forecast(v, new(OrderKind.March) { Region = t.Id, Amount = n }, [], Ready())!.Value; double odds = foe != null ? house : other; if (P(all) < odds) continue;
                int need = 1; while (P(need) < odds) need++; need = Math.Min(all, need + 1 + need / 4); double p = P(need), worth = Worth(t.Id) - .25 * need; if (foe != null) worth += 4 + (sight == 3 && Lacks(foe).Land <= 1 ? 5 : 0);
                var orders = Columns(from, t.Id, need); if (Fits(given, orders) == null) list.Add((worth * (p + Least(t, orders, p)) / 2, t, p, orders));
            }
            return [.. list.OrderByDescending(x => x.Item1)];
        }
        /// <summary>The chance of an attack if the enemy brings in everything that could still reach the province in time.</summary>
        double Least(RegionView to, List<Order> orders, double chance) => Balance.Forecast(v, new(OrderKind.March) { Region = to.Id, Amount = orders.Sum(o => o.Amount) }, [], Ready(), Balance.Reinforcements(v, to)) ?? chance;
        /// <summary>Force against a minor House costs standing. That is a bad trade when two visits win it as well, or when a claim is near and the standing would be missing for it.</summary>
        bool Dear(RegionView t) => t.Owner == Region.Minor && (Talks.Court(v, t.Id) is { Visits: <= 2 } c && c.Joins <= v.Turns || v.Mine.Count() >= v.ClaimRegions - 2 && v.Me.Standing >= Balance.ClaimStanding && v.Me.Standing - Balance.Shame(v.Me.Id, Balance.MinorShame) < Balance.ClaimStanding);
        /// <param name="due">Legions were raised for it a moment ago.</param>
        Proposal? Strike((double Score, RegionView To, double Chance, List<Order> Orders) x, bool due = false)
        {
            var (_, t, p, orders) = x; var foe = v.Rival(t.Owner); var world = Lore.Regions[t.Id].World; bool whole = v.On(world).Count(r => !v.IsMine(r.Id)) == 1, near = foe != null && Lacks(foe) is { Land: <= 1 } && v.Mine.Count() < v.ClaimRegions;
            var words = Words(("P", Lore.InText(t.Id)), ("C", Percent(p)), ("A", foe == null ? "" : NameOf(foe.Id)), ("W", Lore.Of(world).InText), ("Guard", Legions(t.Troops!.Value)), ("M", foe == null ? "" : $"{foe.Regions}"));
            // What the enemy could still bring in is worth a word when it changes much. In 257 such attacks that could have been stopped, one of five was (see "counsel strikes" in the tests).
            double least = Least(t, orders, p); string help = least < .25 ? "gamble" : least < p - .15 ? "help" : ""; words["L"] = help == "" ? "" : Percent(least); bool minor = t.Owner == Region.Minor; (words["Shame"], words["Gold"]) = ($"{Balance.Shame(v.Me.Id, Balance.MinorShame):0.#}", $"{Balance.MinorGold:0}");
            return Propose($"strike {t.Id}", Matter.Strike, Marching("Attack", t.Id, orders), Say(minor ? "why force" : "why strike", words, (whole ? "world " : "") + (near ? "rival " : "") + (t.Owner == Region.Rebels ? "rebels " : "") + (t.Id == v.Throne ? "throne " : "") + (due && !minor && help == "" ? "due" : help), due && !minor && help == "" ? "due" : help), orders, after: p, region: t.Id, house: foe?.Seat ?? -1);
        }
        Proposal? Strike(double house, double other, int seat = -1, int region = -1) => Strikes(house, other, null, false, seat, region).Where(x => !Dear(x.To)).Select(x => Strike(x)).FirstOrDefault();

        /// <summary>What was taken from us a moment ago, with legions that can be spared.</summary>
        List<(double Score, RegionView To, double Chance, List<Order> Orders)> Back(int region) => Strikes(.9, .9, region: region) is { Count: > 0 } sure ? sure : Strikes(.6, .6, region: region);

        /// <summary>Everything against a claim: a war if there is none yet, and all free legions against the seat, or against enough of the other land.</summary>
        Proposal? Break(RivalView r)
        {
            double before = Broken(r); if (before >= .8) return null; var made = new List<Order>(); if (r.Relation != Relation.War && plan.All(o => o.Kind != OrderKind.DeclareWar || o.House != r.Seat)) made.Add(new(OrderKind.DeclareWar) { House = r.Seat, Choice = r.Relation == Relation.Truce ? Balance.BreakTruce : 0 });
            if (r.Relation == Relation.Truce) return null; int many = ClaimPlan.Excess(v, r); bool any = many == 1, rain = false; var hit = new List<int>(); double Odds(int region) => Balance.Forecast(v, new(OrderKind.March) { Region = region }, [.. plan, .. made], Ready()) ?? 0;
            foreach (var t in v.Regions.Where(t => t.Owner == r.Seat && t.Troops != null && v.Borders(t.Id) && !Attacked(t.Id)).Select(t => (T: t, P: Reach(t.Id) ?? 0)).Where(x => x.P >= .25).OrderByDescending(x => x.P * (x.T.Id == v.Throne || any ? 3 : 1)).Take(Math.Clamp(many, 2, 3)))
            {
                var from = v.Links(t.T.Id).Where(v.IsMine).Select(i => (Id: i, N: Checker.Free(v, [.. plan, .. made], i))).Where(x => x.N > 0).OrderByDescending(x => x.N).Take(3).ToList(); var orders = Columns(from, t.T.Id, from.Sum(x => x.N)); if (orders.Count == 0 || hit.Count > 0 && Fits([.. plan, .. made], orders) != null) continue; made.AddRange(orders); hit.Add(t.T.Id); if (t.T.Id == v.Throne || any) break;
            }
            // The seat itself can also be taken from the sky.
            if (v.Regions[v.Throne].Owner == r.Seat && !Attacked(v.Throne) && (hit.Count == 0 || Odds(v.Throne) < .8) && Rain(v.Throne, made) is { } drop) { if (!hit.Contains(v.Throne)) { made.RemoveAll(o => o.Kind == OrderKind.March); hit.Clear(); hit.Add(v.Throne); } made.Add(drop); rain = true; }
            double after = hit.Count == 0 ? 0 : new Desk(v, memory, [.. plan, .. made]).Broken(r); bool war = made.Any(o => o.Kind == OrderKind.DeclareWar), begin = after <= before + .02, enough = true;
            if (begin)
            {
                // What cannot be broken today can be begun, as long as the rest may still follow in time.
                made.RemoveAll(o => o.Kind != OrderKind.DeclareWar); hit.Clear(); rain = false; after = 1;
                // When that is too much for us alone it is still better than to watch. Others are after them as well, and nobody can say what they take.
                enough = Left(r) > 1 && many <= 2 * Left(r); while (hit.Count < 3 && Strikes(enough ? .75 : .5, 2, made, true, r.Seat).FirstOrDefault() is { To: { } next } x) { made.AddRange(x.Orders); hit.Add(next.Id); after *= x.Chance; }
                if (hit.Count == 0) return null;
            }
            string state = !enough ? "alone" : begin ? "begin" : rain ? "rain" : ""; var others = v.Pacts.Where(p => p.Relation == Relation.War && (p.A == r.Seat || p.B == r.Seat)).Select(p => v.Rival(p.A == r.Seat ? p.B : p.A)).OfType<RivalView>().Where(x => x.Alive).Select(x => NameOf(x.Id)).Take(2).ToList();
            string text = (war ? $"Declare war on {NameOf(r.Id)}, and " : "") + (rain ? $"let an Iron Rain fall on {Lore.InText(v.Throne)}" : "attack " + List(hit.Select(Lore.InText)) + $" with {Legions(made.Sum(o => o.Amount))}");
            return Propose($"break {r.Seat}", Matter.ClaimMade, char.ToUpperInvariant(text[0]) + text[1..], Say("why break", Words(("A", NameOf(r.Id)), ("Left", Count(Left(r), "turn")), ("Many", ClaimPlan.Many(v, r)), ("N", $"{hit.Count}"), ("D", List(others)), ("C", Percent(after))), state, state), made, begin ? double.NaN : before, after, hit[0], r.Seat, dear: true);
        }
        /// <summary>The best Iron Rain that can fall on a province this turn, or null when none can, or when it would probably fail.</summary>
        Order? Rain(int region, IReadOnlyList<Order> made)
        {
            if (v.Regions[region].Troops == null || Balance.RainNeeds(v, region, 1).Any(n => !n.Met)) return null; List<Order> given = [.. plan, .. made]; (Order? Best, double P) best = (null, .25);
            foreach (int from in v.Mine.Select(m => m.Id).OrderByDescending(m => Checker.Free(v, given, m)).Take(3)) for (int n = Checker.Free(v, given, from); n > 0; n--) { var o = new Order(OrderKind.IronRain) { From = from, Region = region, Amount = n }; if (Fits(given, [o]) != null) continue; if ((Balance.Forecast(v, o, given, Ready()) ?? 0) is var p && p > best.P) best = (o, p); break; }
            return best.Best;
        }
        /// <summary>On the last turn nothing has to stay at home.</summary>
        Proposal? Final()
        {
            if (v.Turn != v.Turns) return null; var made = new List<Order>(); var hit = new List<(int Region, double P)>(); int room = Math.Max(Checker.Left(v, plan).Command, Balance.Commands(v) - plan.Count(o => !small.Contains(o.Kind) && Balance.PriceOf(v.Me, o).Command > 0));
            while (hit.Count < 6 && Strikes(.5, .5, made, true).Where(x => made.Count + x.Orders.Count <= room).Select(x => ((int, double, List<Order>)?)(x.To.Id, x.Chance, x.Orders)).FirstOrDefault() is { } best) { made.AddRange(best.Item3); hit.Add((best.Item1, best.Item2)); }
            return hit.Count == 0 ? null : Propose("last turn", Matter.LastTurn, "Attack " + List(hit.Select(h => Lore.InText(h.Region))), Say("why last", Words(("N", $"{Balance.ScoreProvince}"), ("P", Lore.InText(hit[0].Region)), ("C", Percent(hit[0].P)))), made, after: hit[0].P, region: hit[0].Region, dear: true);
        }
        /// <summary>When the match is almost over and the Senate would choose somebody else, a war with a just cause costs nothing, and nobody has the time to strike back.</summary>
        Proposal? War()
        {
            if (v.Turn < v.Turns - 2 || v.Me.Claiming || Ahead() is not { Lead: > -6 }) return null; (double Worth, RivalView Foe, RegionView To, double P, List<Order> Orders) best = default;
            foreach (var r in Rivals.Where(r => r.Relation == Relation.Peace && !r.Claiming && v.Me.Entitled(r.Seat) && !Signing(r.Seat)))
            {
                var made = new List<Order> { new(OrderKind.DeclareWar) { House = r.Seat } }; if (Fits(plan, made) != null) continue; double sum = 0, first = 0; RegionView? to = null;
                for (int i = 0; i < 3 && Strikes(.85, 2, made, v.Turn == v.Turns, r.Seat).FirstOrDefault() is { To: { } at } x; i++) { made.AddRange(x.Orders); sum += x.Chance; if (to == null) (to, first) = (at, x.Chance); } if (to != null && sum > best.Worth) best = (sum, r, to, first, made);
            }
            if (best is not { To: { } to1, Foe: { } foe, Orders: { } orders }) return null; var hit = orders.Where(o => o.Kind == OrderKind.March).Select(o => Lore.InText(o.Region)).Distinct();
            return Propose($"war {foe.Seat}", Matter.LastTurn, $"Declare war on {NameOf(foe.Id)}, and attack {List(hit)}", Say("why war", Words(("A", NameOf(foe.Id)), ("P", Lore.InText(to1.Id)), ("C", Percent(best.P)), ("N", $"{Balance.ScoreProvince}"))), orders, after: best.P, region: to1.Id, house: foe.Seat, dear: true);
        }
        Proposal? Claim()
        {
            var o = new Order(OrderKind.PressClaim); if (v.Me.Claiming || Planned(OrderKind.PressClaim) || Checker.Problem(v, [], o) != null) return null; var (why, at, p) = Doubt();
            return why != "" ? null : Propose("claim", Matter.Claim, $"Claim {v.Prize}", Say("why claim", Words(("P", Lore.InText(at)), ("C", p < .05 ? "" : Percent(p)), ("Left", Count(v.ClaimHold, "turn")), ("Few", Count(ClaimPlan.Spare(v), "province"))), (p < .05 ? "safe" : ClaimPlan.Spare(v) > 0 ? "spare " : "tight ") + Falls(at), p < .05 ? "safe" : ClaimPlan.Spare(v) > 0 ? "spare" : "tight"), [o], region: v.Throne, dear: true);
        }
        Proposal? Visit(int region)
        {
            if (v.Regions[region].Owner != Region.Minor) return null; var c = Talks.Court(v, region); if (c.Joins > v.Turns) return null;
            return Propose($"visit {region}", Matter.Visit, $"Visit {Lore.Holder(region)} {Lore.Where(region)}", Say("why visit", Words(("P", Lore.InText(region)), ("D", Lore.Holder(region)), ("Visits", Count(c.Visits, "visit")), ("N", $"{Math.Floor(c.Trust):0}")), c.Visits == 1 ? "last" : "more", c.Visits == 1 ? "last" : "more"), [new(OrderKind.Court) { Region = region }], region: region);
        }
        Proposal? Duel()
        {
            if (v.Me.Holder(Office.Heir) is not { } own) return null;
            var best = Rivals.Where(r => r.Relation != Relation.Truce).Select(r => (R: r, Foe: r.Circle.Serving(Office.Heir))).Where(x => x.Foe != null).Select(x => { string way = new(Duels.Counter(Duels.Habit(x.Foe!)), Duels.Rounds); return (x.R, Foe: x.Foe!, Way: way, P: Balance.DuelChance(v, x.R, way)!.Value); }).OrderByDescending(x => x.P).FirstOrDefault(); if (best.R == null || best.P < .6) return null;
            return Propose("duel", Matter.Duel, $"Challenge {NameOf(best.R.Id)} to a duel to a yield", Say("why duel", Words(("who", First(own.Name)), ("Foe", First(best.Foe.Name)), ("C", Percent(best.P)), ("Way", Duels.Name(best.Way[0])), ("How", Duels.HabitText(best.Foe)))), [new(OrderKind.Duel) { House = best.R.Seat, Choice = Balance.ToAYield, Stances = best.Way }], after: best.P, house: best.R.Seat);
        }
        /// <summary>A claim of somebody else that ends the match in a few turns.</summary>
        bool Crisis => Claimants.Any(r => Left(r) <= 3);
        /// <summary>What a law is worth over the rest of the match: the early ones of these three pay for themselves.</summary>
        Proposal? Law()
        {
            if (v.Turn > .4 * v.Turns || Planned(OrderKind.Reform) || new[] { "census", "charter", "laurel" }.FirstOrDefault(k => !v.Me.Has(k)) is not { } key) return null; var law = Lore.Reform(key);
            return Propose($"law {key}", Matter.Law, $"Proclaim a reform: {law.Name}", Say("why law", Words(("Law", law.Name), ("N", $"{v.Turns - v.Turn}"), ("Gift", key switch { "census" => $"{2 * v.Pace:0.#} more influence every turn", "charter" => "15% more credits", _ => "25% more helium-3" }))), [new(OrderKind.Reform) { Key = key }]);
        }
        Proposal? Reward(Person p)
        {
            if (p.GuestOf >= 0 || p == person) return null;
            return Propose($"reward {p.Id}", Matter.Reward, $"Reward {p.Name}", Say("why reward", new(About(p)) { ["N"] = $"{Math.Floor(Pleased(p)):0}" }), [new(OrderKind.Reward) { Person = p.Id }]);
        }
        Proposal? Favor(Color c)
        {
            var m = v.Me.Mood(c); int step = Edge(c); var words = Moody(c, step); words["N"] = $"{Math.Floor(Math.Min(100, m.Loyalty + Balance.FavorGain(m))):0}"; return Propose($"favor {c}", Matter.Favor, $"Do your {Many(c)} a favor", Say("why favor", words, step > 0 ? "edge" : "low", step > 0 ? "edge" : "low"), [new(OrderKind.Favor) { Color = c }]);
        }
        Proposal? Calm(int region, OrderKind how)
        {
            if (!v.IsMine(region) || Planned(OrderKind.Relief, region) || Planned(OrderKind.Crackdown, region)) return null; bool hard = how == OrderKind.Crackdown, strike = v.Me.Strikes(region); double? n = v.Regions[region].Rising; if (hard && (strike || n is null or < Balance.CrackdownFrom)) return null;
            return Propose($"{(hard ? "crackdown" : "relief")} {region}", Matter.Relief, hard ? $"Order a crackdown {Lore.Where(region)}" : $"Send relief to {Lore.InText(region)}", Say("why calm", Words(("N", n is { } x ? $"{Math.Floor(x):0}" : ""), ("R", $"{(hard ? Balance.CrackdownPower(v.Me) : Balance.ReliefPower):0}"), ("at", Lore.Where(region))), strike ? "strike" : hard ? "hard" : "soft", strike ? "strike" : hard ? "hard" : "soft"), [new(how) { Region = region }], region: region);
        }
        Proposal? Sell()
        {
            double missing = -(Checker.Left(v, plan).Credits + Soon.Coming(v, plan).Credits); if (missing < 1) return null; int n = (int)Math.Ceiling(missing / Balance.SellPrice(v.Me)); if (n > Checker.Left(v, plan).Helium) return null;
            return Propose("sell", Matter.Pay, $"Sell {n} helium-3", Say("why sell", Words(("N", $"{Math.Ceiling(missing):0}"), ("M", $"{Checker.Left(v, plan).Helium - n:0}"))), [new(OrderKind.Sell) { Amount = n }]);
        }
        /// <summary>Full tanks next to an empty treasury: what no fleet and no Iron Rain will need soon is worth more as credits.</summary>
        Proposal? Trade()
        {
            var left = Checker.Left(v, plan); int keep = v.Worlds.Count() > 1 ? 90 : 60, n = (int)Math.Min(120, left.Helium - keep); if (n < 30 || left.Credits >= 60 || v.Turns - v.Turn < 4 || Balance.SellPrice(v.Me) < .9 || plan.Any(o => o.Kind is OrderKind.Sell or OrderKind.Buy)) return null;
            return Propose("trade", Matter.Build, $"Sell {n} helium-3", Say("why trade", Words(("H", $"{Math.Floor(left.Helium):0}"), ("N", $"{Math.Floor(left.Credits):0}"), ("M", $"{Math.Floor(left.Helium - n):0}"), ("Gift", $"{Math.Floor(n * Balance.SellPrice(v.Me)):0}"))), [new(OrderKind.Sell) { Amount = n }]);
        }
        /// <summary>Credits that lie still earn nothing. A mine or a market pays for itself in a few turns, where no enemy stands ready to take it.</summary>
        Proposal? Build()
        {
            var left = Checker.Left(v, plan); int turns = v.Turns - v.Turn; if (turns < 8 || left.Credits < 60 || Planned(OrderKind.Build)) return null; var now = Soon.Coming(v, plan); double Gain((double Credits, double Helium) x) => x.Credits + x.Helium * (left.Helium < 25 ? 1.5 : 1);
            var best = v.Mine.Where(r => Look(r.Id).Land < .3).OrderByDescending(r => Worth(r.Id)).Take(5).SelectMany(r => new[] { Works.Mines, Works.Markets }.Select(w => new Order(OrderKind.Build) { Region = r.Id, Works = w })).Where(o => Checker.Problem(v, plan, o) == null)
                .Select(o => { List<Order> all = [.. plan, o]; var then = Outlook.Of(v, all).Coming(v, all); return (O: o, More: (Credits: then.Credits - now.Credits, Helium: then.Helium - now.Helium)); }).OrderByDescending(x => Gain(x.More)).FirstOrDefault(); if (best.O == null || Gain(best.More) < 1) return null;
            string gift = List(new[] { best.More.Helium > .04 ? $"{best.More.Helium:0.#} helium-3" : "", best.More.Credits > .04 ? $"{best.More.Credits:0.#} credits" : "" }.Where(x => x != "")), name = best.O.Works == Works.Mines ? "mine" : "market";
            return Propose($"build {best.O.Region}", Matter.Build, $"Build a {name} {Lore.Where(best.O.Region)}", Say("why build", Words(("N", $"{Math.Floor(left.Credits):0}"), ("Works", name), ("at", Lore.Where(best.O.Region)), ("Gift", gift), ("Left", Count(turns, "turn")))), [best.O], region: best.O.Region);
        }
        /// <summary>A truce helps when two wars burn at the border, and then the one with the smaller House is the one to end.</summary>
        Proposal? Truce(int seat = -1) => Willing().Where(r => seat < 0 ? Wars > 1 : r.Seat == seat).OrderBy(r => r.Regions).Select(r => Propose($"truce {r.Seat}", Matter.Peace, $"Offer {NameOf(r.Id)} a truce", Say("why truce", Words(("A", NameOf(r.Id)), ("Wars", Count(Wars, "House")), ("N", $"{r.Regions}"), ("Host", Legions(Host(v, r))), ("Turn", $"{v.Turn + Balance.TruceTurns(v.Turns)}")), Wars > 1 ? "two" : "one", Wars > 1 ? "two" : "one"), [new(OrderKind.OfferTruce) { House = r.Seat }], house: r.Seat)).FirstOrDefault();

        /// <summary>
        /// Everything worth doing, the best first. The order and the limits come from thousands of matches in which a player of the computer followed one kind of advice and nothing else:
        /// a claim that is broken, the last turn, the last visit, an early law, an attack that nearly always succeeds and a garrison that holds are worth the most. Truces and relief bring little, so they come last.
        /// </summary>
        IEnumerable<Proposal> Candidates()
        {
            IEnumerable<Proposal?> All()
            {
                foreach (var r in Claimants.OrderBy(Left)) yield return Break(r);
                if (v.Turn == v.Turns) { yield return Final(); yield return War(); yield break; }
                // When somebody is about to win, nothing helps that does not help against them.
                if (Crisis) { foreach (var r in Claimants.OrderBy(Left)) { yield return Strike(.6, 2, r.Seat); yield return Muster(r.Seat); } yield return Truce(); yield break; }
                yield return War();
                if (v.Me.Claiming) { yield return Cover(v.Throne, true); if (ClaimPlan.Spare(v) <= 0) foreach (var r in v.Mine.OrderByDescending(r => Look(r.Id).Land).Take(2)) yield return Cover(r.Id, true); }
                var bare = v.Mine.Where(r => Look(r.Id).Land >= .5).OrderByDescending(r => Look(r.Id).Land * Worth(r.Id)).ToList(); var weak = bare.Take(3).Select(r => Cover(r.Id)).OfType<Proposal>().ToList();
                yield return Claim(); yield return Sell(); foreach (var x in Strikes(.75, .75).Where(x => memory.Aims.GetValueOrDefault(x.To.Id, -9) is var turn && turn < v.Turn && turn >= v.Turn - 2 && !Dear(x.To)).Take(1)) yield return Strike(x, true); if (weak.Count > 0) yield return weak[0]; foreach (var r in v.Regions.Where(r => r.Owner == Region.Minor && v.Borders(r.Id) && !Planned(OrderKind.Court, r.Id) && Talks.Court(v, r.Id).Visits == 1).OrderByDescending(r => Worth(r.Id))) yield return Visit(r.Id);
                if (Saving == 0 && !v.Me.Claiming) yield return Law();
                var strikes = Strikes(.9, .75).Where(x => !Dear(x.To)).ToList(); if (strikes.Count > 0) yield return Strike(strikes[0]); if (weak.Count == 0 && bare.Count > 0) yield return Raise(bare[0].Id);
                for (int i = 1; i < Math.Max(strikes.Count, 3); i++) { if (i < weak.Count) yield return weak[i]; if (i < strikes.Count) yield return Strike(strikes[i]); if (i == 1 && !v.Me.Claiming) yield return Duel(); }
                foreach (var r in v.Mine.Where(r => r.Rising >= Balance.UprisingFrom).OrderByDescending(r => r.Rising)) yield return Calm(r.Id, OrderKind.Relief);
                foreach (var p in v.Me.Circle.Where(p => p.Trait != Trait.Devoted && p.Loyalty - Bribe(p) < Balance.Breaking && !Planned(OrderKind.Reward, person: p.Id)).OrderBy(p => p.Loyalty)) yield return Reward(p);
                foreach (var c in Enum.GetValues<Color>().Where(c => (Edge(c) > 0 || v.Me.Mood(c).Obedience >= Obedience.Striking) && plan.All(o => o.Kind != OrderKind.Favor || o.Color != c)).OrderBy(c => v.Me.Mood(c).Hold)) yield return Favor(c);
                yield return Truce(); foreach (var r in v.Mine.Where(r => v.Me.Strikes(r.Id))) yield return Calm(r.Id, OrderKind.Relief);
                // On a quiet turn there is still something to begin: friends that take a few visits more, and legions for the next attack.
                foreach (var r in v.Regions.Where(r => r.Owner == Region.Minor && v.Borders(r.Id) && !Planned(OrderKind.Court, r.Id)).Select(r => (r.Id, Talks.Court(v, r.Id).Visits)).Where(x => x.Visits is 2 or 3).OrderBy(x => x.Visits).ThenByDescending(x => Worth(x.Id)).Take(1)) yield return Visit(r.Id); yield return Muster(); yield return Trade(); yield return Build();
                // When nothing else can be done, the border that is nearest to falling gets stronger.
                foreach (var r in v.Mine.Where(r => Look(r.Id).Land is >= .3 and < .5).OrderByDescending(r => Look(r.Id).Land * Worth(r.Id)).Take(1)) yield return Raise(r.Id);
                foreach (var r in v.Mine.Where(r => Rained(Look(r.Id).All)).OrderByDescending(r => Look(r.Id).Fall * Worth(r.Id)).Take(1)) yield return Raise(r.Id, sky: true);
            }
            if (v.Over || !v.Me.Alive || Voice != Voice.Full) yield break; var later = new List<Proposal>();
            foreach (var p in All().OfType<Proposal>().DistinctBy(p => p.Key)) if (Stale(v, memory, p)) later.Add(p); else yield return p; foreach (var p in later) yield return p;
        }
        /// <summary>The best of them that go together. They take half of the commands at the most, because the rest belongs to the player, unless the match is at stake.</summary>
        public List<Proposal> Proposals(int most)
        {
            var list = new List<Proposal>(); var given = plan.ToList(); int room = Math.Max(2, Balance.Commands(v) / 2);
            foreach (var p in Candidates())
            {
                // Nobody asks a House for peace and attacks it on the same turn.
                if (list.Count >= Math.Min(most, sight)) break; if (p.House >= 0 && list.Any(x => x.House == p.House && (x.Matter == Matter.Peace && p.Matter == Matter.Strike || x.Matter == Matter.Strike && p.Matter == Matter.Peace))) continue; int cost = p.Orders.Sum(o => Balance.PriceOf(v.Me, o).Command); if (cost > room && !v.Me.Claiming && p.Matter is not (Matter.ClaimMade or Matter.LastTurn or Matter.Claim)) continue;
                if (p.Problem == null) { var rest = given.ToList(); foreach (var o in p.Instead) rest.Remove(o); if (Fits(rest, p.Orders) != null) continue; given = [.. rest, .. p.Orders]; } list.Add(p); room -= cost;
            }
            return list;
        }
        /// <summary>What can be done about a matter, for the buttons below it.</summary>
        IEnumerable<Proposal?> Answers(Alert a)
        {
            var r = v.Rival(a.House); switch (a.Matter)
            {
                case Matter.ClaimMade: yield return Break(r!); break;
                case Matter.ClaimNear: yield return Strike(.6, .75, a.House); break;
                // Where land is in danger only what helps that land is an answer. An attack does when it meets the legions that threaten it.
                case Matter.WarOnUs: if (a.Region < 0 || a.Chance is not >= .25) { yield return Strike(.75, .75, a.House); break; } yield return Cover(a.Region); yield return Raise(a.Region); foreach (int l in v.Links(a.Region).Where(l => v.Regions[l].Owner == a.House)) yield return Strike(.75, .75, a.House, l); break;
                case Matter.LandWeak: yield return Cover(a.Region); yield return Raise(a.Region); break;
                case Matter.WarLikely: yield return Raise(a.Region, r); break; case Matter.Peace: yield return Truce(a.House); break;
                case Matter.SeatWeak: yield return Cover(a.Region, true); break;
                case Matter.LandLost: foreach (var x in Back(a.Region)) yield return Strike(x); break;
                case Matter.WorldNear or Matter.Fleet: if (v.IsMine(a.Region)) yield return Cover(a.Region) ?? Raise(a.Region) ?? (a.Matter == Matter.Fleet ? Raise(a.Region, sky: true) : null); break;
                case Matter.Rising: yield return Calm(a.Region, OrderKind.Relief); yield return Calm(a.Region, OrderKind.Crackdown); break;
                case Matter.Uprising: if (v.Me.Strikes(a.Region)) yield return Calm(a.Region, OrderKind.Relief); break;
                case Matter.Bribed or Matter.Betrayal or Matter.Reward: if (v.Me.Circle.Find(p => p.Id == a.Person) is { } who) yield return Reward(who); break;
                case Matter.Mood: yield return Favor((Color)(a.Person - 100)); break;
                case Matter.Pay: yield return Sell(); break;
                case Matter.Courted: yield return Visit(a.Region); break;
                case Matter.Claim: yield return Claim() ?? Early(); break;
                case Matter.LastTurn: yield return Final(); yield return War(); break;
                case Matter.Strike: yield return Strike(.9, .75, region: a.Region); break;
                case Matter.Senate: yield return War(); yield return Strike(.75, .75, a.House); break; case Matter.Guard: yield return Strike(.75, .75, a.House); break;
                case Matter.Leader: yield return Strike(.9, .9, a.House); break;
            }
        }
        /// <summary>What the seat still needs before a claim: more legions in it.</summary>
        Proposal? Early()
        {
            int here = Threats.Garrison(v, plan, v.Throne, true), n = Math.Min(Balance.MostRecruits, 2 + here / 2); double before = Look(v.Throne, claim: true).Fall; if (before < .35 || Planned(OrderKind.Recruit, v.Throne)) return null; var o = new Order(OrderKind.Recruit) { Region = v.Throne, Amount = n };
            double after = Threats.Planned(v, [.. plan, o], Ready(), v.Throne, true).Fall; return after > before - .25 ? null : Propose($"raise {v.Throne}", Matter.Cover, $"Raise {Legions(n)} in {Lore.InText(v.Throne)}", Say("why cover", Words(("P", Lore.InText(v.Throne)), ("Host", Legions(n)), ("B", Percent(before)), ("C", Percent(after))), "next", "next"), [o], before, after, v.Throne);
        }

        // ---------------------------------------------------------------- the council

        public Council Hold()
        {
            var alerts = Alerts(); if (v.Over || !v.Me.Alive) return new(Voice, person, "", [], [], alerts, []); var points = new List<(string, string, Weight)>(); var said = new HashSet<int>(alerts.Select(a => a.Line));
            void Point(string topic, string section, string state, Weight w, params (string, string)[] words) { if (Pick(Voice == Voice.Full ? section : "plain " + section, Words(words), state, state, 0) is { } text) { points.Add((topic, text, w)); said.Add(chosen); } }
            int n = v.Mine.Count(), left = v.Turns - v.Turn; var rivals = Rivals.ToList(); var big = rivals.MaxBy(r => r.Regions)!; var lack = Lack();
            string place = v.Me.Claiming ? "claiming" : left < 6 ? "late" : v.ClaimRegions - n <= 2 && lack.Count > 0 ? "close" : n > big.Regions ? "first" : n == big.Regions ? "even" : rivals.Count > 1 && rivals.All(r => r.Regions > n) ? "small" : "behind";
            Point("Where we stand", "council place", place, Weight.Note, ("N", $"{n}"), ("S", $"{Math.Floor(v.Me.Standing):0}"), ("Lack", List(lack)), ("A", NameOf(big.Id)), ("M", $"{big.Regions}"), ("Left", v.Me.Claiming ? Count(Math.Max(1, v.ClaimHold - v.Me.ClaimTurns), "turn") : left == 0 ? "only this one" : Count(left + 1, "turn")));
            if (Voice != Voice.Evasive) { Danger(Point); Home(Point); }
            var lines = Voice == Voice.Evasive ? [] : rivals.OrderByDescending(r => r.Regions).Select(r => { string text = About(r, out var w); used.Add(chosen); said.Add(chosen); return (r.Seat, Text: text, Weight: w); }).OrderByDescending(x => x.Weight).ToList();
            var proposals = Proposals(3); said.UnionWith(proposals.Select(p => p.Line)); var worst = alerts.Find(a => a.Weight > Weight.Note && !a.Handled); var aim = proposals.Count > 0 || v.Turn == v.Turns ? default : Next().Where(x => x.Lack <= 1.5 * Balance.MostRecruits).OrderBy(x => x.Lack).FirstOrDefault();
            if (proposals.Count == 0 && Voice == Voice.Full) Point("What I would do", "council wait", Crisis ? "crisis" : Saving > 0 ? "saving" : worst != null ? "open" : aim.To != null ? "step" : "calm", Weight.Note, ("P", aim.To == null ? "" : Lore.InText(aim.To.Id)), ("Guard", aim.To == null ? "" : Legions(aim.To.Troops!.Value)), ("N", Legions(aim.Lack)), ("A", Claimants.MinBy(Left) is { } crown ? NameOf(crown.Id) : ""));
            string opening = Opening(); said.Add(chosen); return new(Voice, person, opening, points, lines, alerts, proposals) { Lines = said };
        }
        string Opening()
        {
            if (Voice == Voice.Evasive) return Pick("evasive", Words(), "", "", 0) ?? ""; if (Voice == Voice.Cool) return Pick("council open", Words(), "low", "low", 0)!;
            if (Voice == Voice.Steward) return v.Me.Circle.Find(p => p.Office == Office.Politico) is { GuestOf: >= 0 } away && v.Rival(away.GuestOf) is { } host ? Pick("plain away", Words(("A", NameOf(host.Id)), ("Turn", $"{host.TruceEnds}")), "", "", 0)! : Pick("plain empty", Words(), "", "", 0)!;
            var won = v.Happenings.FirstOrDefault(h => h.Success && h.Attacker == v.Seat && h.Kind is HappeningKind.Battle or HappeningKind.Joined && v.IsMine(h.Region) && memory.Advised.GetValueOrDefault(h.Region) == v.Turn - 1);
            return (won == null ? null : Pick("heeded", Words(("P", Lore.InText(won.Region))), "", "", 0)) ?? Pick("council open", Words(), "", "", 0)!;
        }
        delegate void Pointing(string topic, string section, string state, Weight w, params (string, string)[] words);
        /// <summary>Whoever has dropped an Iron Rain once will do it again.</summary>
        bool Rained(List<Danger> all) => all.Any(d => d.Open && d.RainChance >= .5 && memory.Rained.Contains(d.Foe.Seat));
        void Danger(Pointing point)
        {
            const string topic = "What threatens us"; if (Claimants.MinBy(Left) is { } crown) { point(topic, "council danger", "claim", Weight.Critical, ("A", NameOf(crown.Id)), ("Left", Count(Left(crown), "turn"))); return; }
            var land = v.Mine.Select(r => (r.Id, D: Look(r.Id))).ToList(); var worst = land.OrderByDescending(x => x.D.Land * Worth(x.Id)).First(); var sky = land.OrderByDescending(x => x.D.Fall * Worth(x.Id)).First();
            // That comes before a border that will probably hold.
            bool rained = Rained(sky.D.All); if (worst.D.Land >= (rained ? .5 : .25)) { var near = worst.D.All.Where(d => d.Open && d.Near > 0).ToList(); var top = near.MaxBy(d => d.Chance)!; bool all = worst.D.Land > top.Chance + .1; point(topic, "council danger", all ? "several" : "land", worst.D.Land >= .5 ? Weight.Warning : Weight.Note, ("P", Lore.InText(worst.Id)), ("A", NameOf(top.Foe.Id)), ("Wars", Count(near.Count, "House")), ("C", Percent(all ? worst.D.Land : top.Chance))); return; }
            if (sky.D.Fall >= .25) { var top = sky.D.All.Where(d => d.Open).MaxBy(d => d.RainChance)!; bool all = sky.D.Fall > top.RainChance + .1; point(topic, "council danger", all ? "storm" : "sky", sky.D.Fall >= .5 ? Weight.Warning : Weight.Note, ("P", Lore.InText(sky.Id)), ("A", NameOf(top.Foe.Id)), ("C", Percent(all ? sky.D.Fall : top.RainChance)), ("Guard", Legions(sky.D.Troops))); return; }
            // To be out of reach is more than to be too strong for them.
            string far = land.Any(x => x.D.All.Any(d => d.Open)) ? "" : " far"; if (Rivals.Where(r => r.Relation == Relation.Peace && Beside(r)).Select(r => (R: r, Aim: Aim(r))).Where(x => !x.Aim.Sky && x.Aim.Chance >= .5).OrderByDescending(x => x.Aim.Chance * Worth(x.Aim.Region)).FirstOrDefault() is { R: not null } calm) point(topic, "council danger", "peace" + far, Weight.Note, ("P", Lore.InText(calm.Aim.Region)), ("A", NameOf(calm.R.Id)), ("C", Percent(calm.Aim.Chance)));
            else if (Rivals.Where(r => r.Relation == Relation.Truce && r.TruceEnds <= v.Turns && Beside(r)).MinBy(r => r.TruceEnds) is { } next) point(topic, "council danger", "truce" + far, Weight.Note, ("A", NameOf(next.Id)), ("Left", Count(Math.Max(1, next.TruceEnds - v.Turn), "turn")));
            else point(topic, "council danger", "none" + far, Weight.Note);
        }
        void Home(Pointing point)
        {
            const string topic = "At home"; var strike = Enum.GetValues<Color>().Where(c => v.Me.Mood(c).Obedience >= Obedience.Striking).OrderBy(c => v.Me.Mood(c).Hold).ToList(); var slow = Enum.GetValues<Color>().Where(c => v.Me.Mood(c).Obedience == Obedience.Slowing).OrderBy(c => v.Me.Mood(c).Hold).ToList();
            var hot = v.Mine.Where(r => r.Rising >= Balance.UprisingFrom - 10).MaxBy(r => r.Rising); var low = v.Me.Circle.Where(p => p.GuestOf < 0 && (p != person || Voice == Voice.Cool) && p.Loyalty < Frank).MinBy(p => p.Loyalty); var left = Checker.Left(v, plan);
            if (strike.Count > 0) point(topic, "council home", "strike", Weight.Warning, ("Colors", Many(strike[0]))); else if (v.IsMine(v.Throne) && slow.Contains(Color.Gold)) point(topic, "council home", "golds", Weight.Warning);
            else if (hot != null) point(topic, "council home", "rising", hot.Rising >= Balance.UprisingFrom ? Weight.Warning : Weight.Note, ("at", Lore.Where(hot.Id)), ("N", $"{Math.Floor(hot.Rising!.Value):0}"), ("Hot", $"{Balance.UprisingFrom:0}"));
            else if (low != null) point(topic, "council home", low == person ? "self" : "circle", low.Loyalty < 34 ? Weight.Warning : Weight.Note, ("Who", low.Name), ("Office", $"{low.Office}"), ("L", $"{Math.Floor(low.Loyalty):0}")); else if (slow.Count > 0) point(topic, "council home", "slow", Weight.Note, ("Colors", Many(slow[0])), ("L", $"{Math.Floor(v.Me.Mood(slow[0]).Loyalty):0}"));
            else if (left.Helium < 8) point(topic, "council home", "fuel", Weight.Note, ("N", $"{Math.Floor(left.Helium):0}")); else if (left.Credits > 90) point(topic, "council home", "rich", Weight.Note, ("N", $"{Math.Floor(left.Credits):0}"));
            else point(topic, "council home", found.Any(x => !x.Alert.Handled && x.Alert.Matter is Matter.Bribed or Matter.Betrayal or Matter.Reward or Matter.Mood or Matter.Pay or Matter.Uprising or Matter.Rising) ? "open" : "calm", Weight.Note);
        }
        /// <summary>One line about a rival: a claim comes before a feud, and a feud before a war or a truce.</summary>
        string About(RivalView r, out Weight weight)
        {
            var lacks = Lacks(r); bool near = lacks is { Seat: false, Land: <= 1, Fame: 0 } or { Seat: true, Land: 0, Fame: 0 }, ready = lacks == (false, 0, 0); string state = r.Feud ? "feud" : r.Relation switch { Relation.War => "war", Relation.Truce => "truce", _ => "any" };
            bool claims = r.Claiming && !Late(r); weight = claims ? Weight.Critical : ready || r.Relation == Relation.War ? Weight.Warning : Weight.Note; var words = Words(("A", NameOf(r.Id)), ("N", $"{r.Regions}"), ("S", $"{Math.Floor(r.Standing):0}"), ("Turn", $"{r.TruceEnds}"), ("Left", Count(Left(r), "turn")), ("Lack", LackText(r)));
            // On two turns of three it is about what they are doing now, and on the third about what they are like.
            var wars = v.Pacts.Where(p => p.Relation == Relation.War && (p.A == r.Seat || p.B == r.Seat)).Select(p => v.Rival(p.A == r.Seat ? p.B : p.A)).OfType<RivalView>().Where(x => x.Alive).Select(x => NameOf(x.Id)).Take(2).ToList(); var (soft, p) = Softest(r); int host = Host(v, r); string now = r.Relation.ToString().ToLowerInvariant();
            (words["D"], words["P"], words["C"], words["Host"]) = (List(wars), soft < 0 ? "" : Lore.InText(soft), Percent(p), host > 0 ? Legions(host) : "");
            // Nobody hears the same sentence about two Houses.
            string? Now() => (v.Turn + r.Seat) % 3 == 0 || Pick("rival now", words, now + (wars.Count > 0 ? " busy" : "") + (p >= .6 ? " soft" : "") + (host > Facing(r) ? " massed" : "") + (Beside(r) ? " near" : " far"), now, r.Seat) is not { } text || used.Contains(chosen) ? null : text;
            return (Voice != Voice.Full && !claims ? Pick("plain rival", words, state, state, r.Seat) : claims ? Pick("rival claim", words, "", "", r.Seat) : r.Human ? Pick("rival human", words, "", "", r.Seat) : near && sight > 0 ? Pick("rival soon", words, "", "", r.Seat) : Now() ?? Pick("rival " + r.Id.ToString().ToLowerInvariant(), words, state, state, r.Seat)) ?? "";
        }

        // ---------------------------------------------------------------- a word before an order

        public Aside? Before(Order o)
        {
            if (v.Over || !v.Me.Alive || Voice == Voice.Evasive) return null; var r = v.Rival(o.House); if (r is { Alive: false }) return null; var price = Balance.PriceOf(v.Me, o);
            Aside? Word(string section, string state, Weight w, Dictionary<string, string> words) { string text = Say(section, words, state, state, o.House); return text == "" ? null : new(w, Title(section, words, state), text); }
            switch (o.Kind)
            {
                case OrderKind.DeclareWar when r != null:
                {
                    var (at, p, _) = Aim(r); var (soft, hit) = Softest(r); int wars = Rivals.Count(x => x.Relation == Relation.War); double shame = Balance.Shame(v.Me.Id, o.Choice == Balance.BreakTruce ? Balance.BreakShame(v.Me.Id, Checker.Pledged(v, r)) : v.Me.Entitled(r.Seat) ? 0 : Balance.WarShame);
                    var words = Words(("A", NameOf(r.Id)), ("P", soft >= 0 ? Lore.InText(soft) : ""), ("C", soft >= 0 ? Percent(hit) : ""), ("F", at >= 0 ? Lore.InText(at) : ""), ("B", Percent(p)), ("Price", $"{price.Influence:0}"), ("Shame", $"{Math.Round(shame):0}"), ("Turn", $"{r.TruceEnds}"), ("Left", Count(Left(r), "turn")), ("Wars", Count(wars, "House")));
                    if (o.Choice == Balance.BreakTruce) return Word("before breaking", "any", Weight.Warning, words); if (r.Claiming && !Late(r)) return Word("before war", "claim", Weight.Note, words); if (!Beside(r)) return Word("before war", "far", Weight.Warning, words);
                    if (p >= .6 && p > hit) return Word("before war", "open", Weight.Warning, words); if (wars > 0) return Word("before war", "wars", Weight.Warning, words); return Word("before war", hit >= .6 ? "first" : v.Me.Entitled(r.Seat) ? "just" : "greed", Weight.Note, words);
                }
                case OrderKind.OfferTruce when r != null: { var (mood, _) = Talks.Truce(v, r); return Word("before truce", r.Human ? "human" : mood.ToString().ToLowerInvariant(), mood == Openness.Closed ? Weight.Warning : Weight.Note, Words(("A", NameOf(r.Id)), ("Price", $"{price.Influence:0}"), ("Turn", $"{v.Turn + Balance.TruceTurns(v.Turns)}"))); }
                case OrderKind.Suborn when r?.Circle.FirstOrDefault(p => p.Id == o.Person) is { } mark:
                {
                    int guard = Balance.Cunning(r.Circle), mine = Balance.Cunning(v.Me.Circle); double caught = Math.Min(1, Balance.BribeCaught(v.Me.Id, mine, guard, r.Reforms.Contains("quality"))), takes = -mark.Feels(-Balance.BribePower(mine, guard));
                    return Word("before bribe", mark.Trait == Trait.Devoted ? "devoted" : caught >= .5 ? "risky" : mark.Wants != mark.Office ? "office" : "plain", caught >= .5 || mark.Trait == Trait.Devoted ? Weight.Warning : Weight.Note, new(About(mark)) { ["A"] = NameOf(r.Id), ["C"] = Percent(caught), ["N"] = $"{takes:0}", ["L"] = "", ["Shame"] = $"{Math.Round(Balance.Shame(v.Me.Id, Balance.BribeShame)):0}" });
                }
                case OrderKind.PressClaim:
                {
                    if (Lack() is { Count: > 0 } lack && Saving == 0)
                    {
                        if (Claimants.MinBy(Left) is { } first) return Word("claim missing", "rival", Weight.Warning, Words(("A", NameOf(first.Id)), ("Left", Count(Left(first), "turn")))); var next = v.Mine.Count() < v.ClaimRegions ? Strikes(.6, .6).FirstOrDefault() : default;
                        return Word("claim missing", lack.Count > 2 ? "far" : next.To != null ? "reach" : "near", Weight.Note, Words(("Lack", List(lack)), ("P", next.To == null ? "" : Lore.InText(next.To.Id)), ("C", next.To == null ? "" : Percent(next.Chance))));
                    }
                    found.Clear(); Seat(); return found.Select(x => new Aside(x.Alert.Matter == Matter.Claim && Doubt().Why != "" ? Weight.Warning : Weight.Note, x.Alert.Title, x.Alert.Text)).FirstOrDefault();
                }
                case OrderKind.Reform when Lore.Reforms.FirstOrDefault(x => x.Key == o.Key) is { } law:
                {
                    int turns = v.Turns - v.Turn; var hurt = law.Effects.Where(e => e.Loyalty < 0 && v.Me.Mood(e.Color) is { } m && 100 - (100 - Math.Max(0, m.Loyalty + e.Loyalty)) * (100 - m.Fear) / 100 is var after && new[] { Mood.Willing, Mood.Slowing, Mood.Striking }.Any(k => m.Hold >= k && after < k)).OrderBy(e => e.Color).ToList(); var up = law.Effects.MaxBy(e => e.Loyalty);
                    var words = Words(("Law", law.Name), ("Colors", hurt.Count > 0 ? Many(hurt[0].Color) : Many(up.Color)), ("N", $"{(hurt.Count > 0 ? -hurt[0].Loyalty : up.Loyalty)}"), ("L", $"{Math.Floor(v.Me.Mood(hurt.Count > 0 ? hurt[0].Color : up.Color).Loyalty):0}"), ("Left", turns == 0 ? "only this turn" : Count(turns, "turn")), ("Each", $"{Balance.ScoreReform}"));
                    return Word("before reform", hurt.Count > 0 ? "hurt" : turns <= .25 * v.Turns ? "late" : v.Me.Mood(up.Color).Hold < Mood.Willing + 5 ? "cure" : "early", hurt.Count > 0 ? Weight.Warning : Weight.Note, words);
                }
                case OrderKind.Hostage when r != null && v.Me.Circle.Find(p => p.Id == o.Person) is { } guest:
                {
                    var (mood, _) = Talks.Guest(v, r); var words = new Dictionary<string, string>(About(guest)) { ["A"] = NameOf(r.Id), ["Turn"] = $"{Math.Max(r.Relation == Relation.Truce ? r.TruceEnds : 0, v.Turn + Balance.GuestTruce(v.Turns, r.Id))}" };
                    return Word("before guest", guest == person ? "me" : mood <= Openness.Doubtful ? "doubtful" : guest.Office.ToString().ToLowerInvariant(), mood <= Openness.Doubtful ? Weight.Warning : Weight.Note, words);
                }
                case OrderKind.Duel when r?.Circle.Serving(Office.Heir) is { } foe && v.Me.Holder(Office.Heir) is { } own:
                {
                    double p = Balance.DuelChance(v, r, o.Stances)!.Value; var words = Words(("A", NameOf(r.Id)), ("who", First(own.Name)), ("Foe", First(foe.Name)), ("C", Percent(p)), ("Way", Duels.Name(Duels.Counter(Duels.Habit(foe)))), ("How", Duels.HabitText(foe))); bool plain = o.Stances == "" || o.Stances.All(s => Duels.Edge(s, Duels.Habit(foe)) < 0);
                    return Word("before duel", p < .5 ? "low" : plain && p < .9 ? "way" : o.Choice == Balance.ToTheDeath ? "death" : "good", p < .5 || o.Choice == Balance.ToTheDeath && p < .75 ? Weight.Warning : Weight.Note, words);
                }
                case OrderKind.March or OrderKind.IronRain when v.IsMine(o.From):
                {
                    var with = new Desk(v, memory, [.. plan, o]); double was = Look(o.From).Land, now = with.Look(o.From).Land; if (now < .5 || was >= .5) return null;
                    return Word("before march", "any", Weight.Warning, Words(("P", Lore.InText(o.From)), ("C", Percent(now)), ("Guard", Legions(with.Look(o.From).Troops))));
                }
                default: return null;
            }
        }
    }
}
