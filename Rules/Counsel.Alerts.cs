namespace RedRising.Rules;

/// <summary>What matters now, and how much. Every matter has a heat: from 80 on it is Critical, from 40 on a Warning, and below that a Note that waits in the council.</summary>
public static partial class Counsel
{
    /// <summary>One look at the table: the view, the orders planned so far and what is remembered. Whatever is asked twice is worked out once.</summary>
    sealed partial class Desk
    {
        readonly PlayerView v; readonly CounselMemory memory; readonly IReadOnlyList<Order> plan; readonly Person? person; public readonly Voice Voice;
        /// <summary>Words about whoever speaks, for the choice of a line.</summary>
        readonly HashSet<string> speaker = [];
        /// <summary>How far they look ahead, from 0 to 3, which follows from their Cunning. The steward only sees what is there today.</summary>
        readonly int sight;
        readonly List<(double Heat, Alert Alert)> found = [];
        House? ready, bare; Outlook? outlook; readonly Dictionary<(int, bool, bool), (List<Danger> All, int Troops, double Land, double Fall)> looks = [];

        public Desk(PlayerView v, CounselMemory memory, IReadOnlyList<Order> plan)
        {
            (this.v, this.memory, this.plan, person, Voice) = (v, memory, plan, Speaker(v), VoiceOf(v)); used = [.. memory.Aired.Keys]; sight = person == null ? 0 : person.Cunning <= 5 ? 1 : person.Cunning <= 7 ? 2 : 3;
            if (person != null) { speaker.Add(person.Trait.ToString().ToLowerInvariant()); speaker.Add(v.Me.Id.ToString().ToLowerInvariant()); if (person.Cunning >= 8) speaker.Add("sly"); }
        }
        House Ready(bool planned = true) => planned || plan.Count == 0 ? ready ??= Threats.Ready(v, plan) : bare ??= Threats.Ready(v, []);
        /// <summary>Who could come for a province, with the planned orders or without them, or on the turn after a claim.</summary>
        (List<Danger> All, int Troops, double Land, double Fall) Look(int region, bool planned = true, bool claim = false)
        {
            planned |= plan.Count == 0; if (looks.TryGetValue((region, planned, claim), out var x)) return x; return looks[(region, planned, claim)] = Threats.Planned(v, planned ? plan : [], Ready(planned), region, claim);
        }
        Outlook Soon => outlook ??= Outlook.Of(v, plan);
        IEnumerable<RivalView> Rivals => v.Rivals.Where(r => r.Alive);
        bool Beside(RivalView r) => v.Mine.Any(m => v.Links(m.Id).Any(l => v.Regions[l].Owner == r.Seat));
        /// <summary>The chance to take a province with every legion next door that a whole turn can send there, or null when nobody knows its garrison. A war may have to be declared first.</summary>
        double? Reach(int region)
        {
            int all = Checker.Columns(v, [], region).Sum(o => o.Amount); return all == 0 ? 0 : Balance.Forecast(v, new(OrderKind.March) { Region = region, Amount = all }, [], Ready(false));
        }
        /// <summary>What a province is worth to whoever holds it.</summary>
        double Worth(int region)
        {
            var info = Lore.Regions[region]; return 6 + .25 * info.Credits + .25 * info.Helium + .4 * info.Influence + (region == v.Throne ? 20 : 0) + (v.On(info.World).Count(x => !v.IsMine(x.Id) && x.Id != region) == 0 ? 8 : 0);
        }
        bool Planned(OrderKind kind, int region = -1, int person = -1) => plan.Any(o => o.Kind == kind && (region < 0 || o.Region == region) && (person < 0 || o.Person == person));
        bool Attacked(int region) => plan.Any(o => o.Kind is OrderKind.March or OrderKind.IronRain && o.Region == region);
        IEnumerable<News> Told(string tag) => v.Me.News.Where(n => n.Turn == v.Turn - 1 && n.Tale?.Tag == tag);

        void Put(Matter m, double heat, string section, Dictionary<string, string> words, string now = "", string must = "", RivalView? foe = null, int region = -1, double chance = double.NaN, IReadOnlyList<int>? regions = null, int who = -1, bool handled = false, bool here = true)
        {
            if (v.Turn == v.Turns && (m is Matter.Bribed or Matter.Reward or Matter.WorldNear or Matter.TruceEnds or Matter.Docks or Matter.Feud || m == Matter.Mood && heat < 40)) return;   // nothing that is paid for or paid back later
            string text = Say(section, words, now + " " + must, must, (int)m * 1009 + (foe?.Seat ?? 0) * 31 + region * 7 + who); if (text == "") return; used.Add(chosen);
            found.Add((handled ? Math.Min(heat, 39) : heat, new(m, handled ? Weight.Note : Loud(heat), foe?.Seat ?? -1, region, chance, Title(section, words, now + " " + must), text, regions ?? (region >= 0 && here ? [region] : []), []) { Person = who, Handled = handled, Line = chosen }));
        }
        static Weight Loud(double heat) => heat >= 80 ? Weight.Critical : heat >= 40 ? Weight.Warning : Weight.Note;

        public List<Alert> Alerts()
        {
            if (v.Over || !v.Me.Alive) return []; Claims(); Declared(); Land(); Lost(); Fleets(); Rising(); People(); Colors(); Senate(); Pacts(); Seat(); Laws(); Openings();
            if (Voice != Voice.Evasive) return [.. found.OrderByDescending(x => x.Heat).Select(x => Voice == Voice.Full ? x.Alert with { Answers = [.. Answers(x.Alert).OfType<Proposal>().DistinctBy(p => p.Key).Take(2)] } : x.Alert)];
            // Whoever is about to turn keeps back everything that will not be on every screen within the hour, and only lets it be felt that there was something.
            var open = found.Where(x => x.Alert.Matter is Matter.ClaimMade or Matter.WarOnUs || x.Alert.Matter == Matter.ClaimNear && x.Heat >= 70).ToList(); bool more = found.Any(x => x.Heat >= 40 && !open.Contains(x)); found.Clear();
            if (more && Pick("evasive", Words(), "", "", 0) is { } hint && used.Add(chosen)) found.Add((41, new(Matter.Betrayal, Weight.Warning, -1, -1, double.NaN, Title("evasive", Words()), hint, [], []) { Person = person!.Id, Line = chosen }));
            return [.. open.Concat(found).OrderByDescending(x => x.Heat).Select(x => x.Alert)];
        }

        // ---------------------------------------------------------------- the seat, in the hands of others

        /// <summary>What a rival still lacks for a claim, as far as anybody can see. Whether their Golds are willing and what their influence is, nobody knows.</summary>
        (bool Seat, int Land, int Fame) Lacks(RivalView r) => (v.Regions[v.Throne].Owner != r.Seat, Math.Max(0, v.ClaimRegions - r.Regions), (int)Math.Max(0, Balance.ClaimStanding - Math.Floor(r.Standing)));
        string LackText(RivalView r) { var (seat, land, fame) = Lacks(r); return seat ? Lore.InText(v.Throne) : land > 0 ? Count(land, "province") : fame > 0 ? $"{fame} standing" : "nothing that we can see"; }
        /// <summary>The province of a rival that would fall most easily to what stands next to it, or -1.</summary>
        (int Region, double Chance) Softest(RivalView r) => v.Regions.Where(t => t.Owner == r.Seat && v.Borders(t.Id)).Select(t => (t.Id, P: Reach(t.Id) ?? 0)).Where(x => x.P >= .05).OrderByDescending(x => x.P).Append((-1, 0)).First();
        /// <summary>How likely the planned attacks are to break a claim: by taking the seat, or enough of the other land.</summary>
        double Broken(RivalView r)
        {
            var hits = v.Regions.Where(t => t.Owner == r.Seat && Attacked(t.Id)).Select(t => (t.Id, P: Balance.Forecast(v, new(OrderKind.March) { Region = t.Id }, plan, Ready()) ?? 0)).ToList(); int many = ClaimPlan.Excess(v, r);
            return Math.Max(hits.Find(x => x.Id == v.Throne).P, hits.Count < many ? 0 : hits.Select(x => x.P).OrderDescending().Take(many).Aggregate(1.0, (a, b) => a * b));
        }
        static int Left(RivalView r) => Math.Max(1, r.ClaimHold - Math.Max(0, r.ClaimTurns));
        /// <summary>A claim that the end of the match comes before changes nothing any more.</summary>
        bool Late(RivalView r) => v.Turn + Left(r) - 1 > v.Turns;
        IEnumerable<RivalView> Claimants => Rivals.Where(r => r.Claiming && !Late(r));
        Dictionary<string, string> Claimed(RivalView r) { var (soft, p) = Softest(r); return Words(("A", NameOf(r.Id)), ("Left", Count(Left(r), "turn")), ("Many", ClaimPlan.Many(v, r)), ("P", soft >= 0 ? Lore.InText(soft) : ""), ("C", Percent(p))); }
        string ClaimTags(RivalView r) => Late(r) ? "" : (Softest(r).Region >= 0 ? "reach" : "far") + (r.Relation == Relation.Peace ? " peace" : "");
        void Claims()
        {
            foreach (var r in Rivals.Where(r => r.Claiming)) Put(Matter.ClaimMade, Late(r) ? 30 : 98 - Left(r), "claim made", Claimed(r), ClaimTags(r), Late(r) ? "late" : "", r, v.Throne, handled: Broken(r) >= .6);
            if (Claimants.Any()) return;
            foreach (var r in Rivals.Where(r => !r.Claiming && v.Turn + r.ClaimHold <= v.Turns))
            {
                var (seat, land, fame) = Lacks(r); int open = (seat ? 1 : 0) + (land > 0 ? 1 : 0) + (fame > 0 ? 1 : 0); if (open > 1 || land > (sight < 2 ? 1 : 2) || open > 0 && sight == 0) continue;
                var (soft, p) = Softest(r); string state = open == 0 ? "ready" : seat ? "seat" : land > 0 ? "short" : "name";
                var words = Words(("A", NameOf(r.Id)), ("N", $"{r.Regions}"), ("S", $"{Math.Floor(r.Standing):0}"), ("Lack", LackText(r)), ("P", soft >= 0 ? Lore.InText(soft) : ""), ("C", Percent(p)));
                Put(Matter.ClaimNear, open == 0 ? v.Difficulty switch { Difficulty.Harsh => 90, Difficulty.Fair => 78, _ => 70 } : land == 1 ? 46 : land > 1 || seat ? 36 : 42, "claim soon", words, state + (soft >= 0 ? " reach" : ""), open == 0 ? "ready" : "", r, v.Throne);
            }
        }

        // ---------------------------------------------------------------- war

        /// <summary>Where a rival could hurt us most this turn: the province, the chance, and whether only an Iron Rain reaches it.</summary>
        (int Region, double Chance, bool Sky) Aim(RivalView r)
        {
            var all = v.Mine.SelectMany(m => Look(m.Id).All.Where(d => d.Foe.Seat == r.Seat).Select(d => (m.Id, d.Chance, d.RainChance))).ToList(); if (all.Count == 0) return (-1, 0, false);
            var land = all.MaxBy(x => (Math.Round(x.Chance * 20), Worth(x.Id))); var sky = all.MaxBy(x => x.RainChance * Worth(x.Id)); return land.Chance < .05 && sky.RainChance > land.Chance ? (sky.Id, sky.RainChance, true) : (land.Id, land.Chance, false);
        }
        (Dictionary<string, string> Words, string Must, string Now, int Region, double Chance) Attack(RivalView r, string how)
        {
            var (at, p, sky) = Aim(r); int host = Host(v, r); string must = at < 0 || host == 0 && (!sky || p < .05) ? "far" : p < .05 ? "idle" : p < .25 ? "safe" : sky ? "sky" : "near";
            return (Words(("A", NameOf(r.Id)), ("P", at >= 0 ? Lore.InText(at) : ""), ("C", must is "far" or "idle" ? "" : Percent(p)), ("Lands", Count(v.Mine.Count(), "province")), ("Host", Legions(host)), ("Left", v.Me.Claiming ? Count(Math.Max(1, v.ClaimHold - v.Me.ClaimTurns), "turn") : "")), must, how, at, must is "far" or "idle" ? double.NaN : p);
        }
        /// <summary>How the war was declared: broken, both, claim, cause or greed.</summary>
        string How(Happening h) => v.Me.News.FirstOrDefault(n => n.Turn == h.Turn && n.Tale?.Event >= 0 && n.Tale.Event == Place(h))?.Tale!.Detail ?? "";
        int Place(Happening h) { for (int i = 0; i < v.Happenings.Count; i++) if (v.Happenings[i] == h) return i; return -1; }
        void Declared()
        {
            foreach (var h in v.Happenings.Where(h => h.Kind == HappeningKind.WarDeclared && h.Defender == v.Seat)) if (v.Rival(h.Attacker) is { Alive: true, Relation: Relation.War } r)
            {
                var (words, must, now, at, p) = Attack(r, How(h)); Put(Matter.WarOnUs, must == "near" ? 92 : must == "sky" ? 88 : 62, "war on us", words, now, must, r, at, p);
            }
            foreach (var h in v.Happenings.Where(h => h is { Kind: HappeningKind.Hostage, Detail: "killed" } && h.Attacker == v.Seat)) if (v.Rival(h.Defender) is { } r) Put(Matter.Guest, 88, "guest", Words(("A", NameOf(r.Id)), ("Who", Whom(h))), "", "killed", r);
            if (sight > 0) foreach (var r in Rivals.Where(r => !r.Human && r.Relation == Relation.Peace && Beside(r)))
            {
                double p = Forecast(v, memory, r); if (p < .35 || p < .5 && sight < 2) continue; var (at, c, _) = Aim(r); if (at < 0) continue;
                Put(Matter.WarLikely, p >= .5 ? 44 : 34, "war likely", Words(("A", NameOf(r.Id)), ("Host", Legions(Host(v, r))), ("P", Lore.InText(at)), ("at", Lore.Where(at)), ("C", Percent(c))), p >= .5 ? "sure" : "maybe", "", r, at);
            }
        }
        string Whom(Happening h) => v.Me.News.FirstOrDefault(n => n.Turn == h.Turn && n.Tale?.Event == Place(h))?.Tale!.Who ?? "";

        // ---------------------------------------------------------------- our land

        void Land()
        {
            bool dear = v.Me.Claiming && ClaimPlan.Spare(v) <= 0; int n = v.Mine.Count(); var weak = new List<(RegionView R, double P)>(); string left = v.Me.Claiming ? "claiming" : "";
            foreach (var r in v.Mine)
            {
                var now = Look(r.Id); bool seat = r.Id == v.Throne; double p = now.Land >= .5 || !(seat && v.Me.Claiming) ? now.Land : now.Fall;
                if (p < .5) { var before = Look(r.Id, false); if (before.Land >= .5) Put(seat ? Matter.SeatWeak : Matter.LandWeak, 20, "in hand", Words(("P", Lore.InText(r.Id)), ("C", Percent(now.Land))), region: r.Id, chance: now.Land, handled: true); continue; }
                if (!seat) { weak.Add((r, p)); continue; }
                var open = now.All.Where(d => d.Open).ToList(); var foe = open.MaxBy(d => d.Worst)!; bool all = p > foe.Worst + .1, more = Planned(OrderKind.Recruit, r.Id); string state = more ? "raised" : left;
                Put(Matter.SeatWeak, v.Me.Claiming ? 95 : 50 + 25 * p, "seat weak", Words(("A", all ? "" : NameOf(foe.Foe.Id)), ("Wars", all ? Count(open.Count, "House") : ""), ("New", Coming(r.Id)), ("C", Percent(p)), ("Guard", Legions(now.Troops))), state, state, foe.Foe, r.Id, p);
            }
            if (weak.Count > 0)
            {
                var (r, p) = weak.MaxBy(x => x.P * Worth(x.R.Id)); var now = Look(r.Id); var foes = now.All.Where(d => d.Open && d.Near > 0).ToList(); var foe = foes.MaxBy(d => d.Chance)!;
                var words = Words(("A", NameOf(foe.Foe.Id)), ("Host", Legions(foe.Near)), ("P", Lore.InText(r.Id)), ("at", Lore.Where(r.Id)), ("Guard", Legions(now.Troops)), ("C", Percent(p)), ("N", $"{(dear ? n : weak.Count)}"), ("Wars", Count(foes.Count, "House")), ("New", Coming(r.Id)));
                // Whoever asks for legions should hear when they are on their way, and when none could come in time.
                string state = dear ? "" : Planned(OrderKind.Recruit, r.Id) ? "raised" : Risk(r.Id, now.Troops + v.Links(r.Id).Where(v.IsMine).Sum(l => Checker.Free(v, plan, l)), false) >= .5 ? "lost" : foes.Count > 1 ? "several" : "";
                Put(Matter.LandWeak, dear ? 90 : n == 1 ? 86 : 15 + 30 * p + Math.Min(20, Worth(r.Id) / 3), dear ? "claim land" : "massed", words, (weak.Count > 1 ? "many " : "") + state, state, foe.Foe, r.Id, p, [.. weak.OrderByDescending(x => x.P * Worth(x.R.Id)).Take(3).Select(x => x.R.Id)]);
            }
            if (sight == 0) return;
            // Of those who are at peace with us only the worst one counts, and only when they look at land that is not in danger already. It is worth a card when there are other signs as well.
            foreach (var (r, at, p, near) in Rivals.Where(r => r.Relation == Relation.Peace && !v.Me.Claiming && found.All(x => x.Alert.Matter != Matter.WarLikely || x.Alert.House != r.Seat)).Select(r => (R: r, Aim: Aim(r))).Where(x => x.Aim.Region >= 0 && !x.Aim.Sky && x.Aim.Chance >= .7 && weak.All(w => w.R.Id != x.Aim.Region))
                .Select(x => (x.R, x.Aim.Region, x.Aim.Chance, Look(x.Aim.Region).All.Find(d => d.Foe.Seat == x.R.Seat)!.Near)).Where(x => x.Near >= 3).OrderByDescending(x => x.Chance * Worth(x.Region)).Take(1))
            {
                // They are not at war with us yet, so legions that are ready on the next turn are in time.
                if (Planned(OrderKind.Recruit, at) && Look(at).All.Find(d => d.Foe.Seat == r.Seat)!.Power is var power && Balance.WinChance(power, Threats.Walls(v, Ready(), v.Regions[at], Look(at).Troops + plan.Where(o => o.Kind == OrderKind.Recruit && o.Region == at).Sum(o => o.Amount))) is var then and < .5) { Put(Matter.WarLikely, 20, "in hand", Words(("P", Lore.InText(at)), ("C", Percent(then))), "later", "later", r, at, then, handled: true); continue; }
                Put(Matter.WarLikely, p > .8 && (r.Human || Forecast(v, memory, r) >= .28) || p >= .9 && memory.HostsBefore.TryGetValue(r.Seat, out int was) && Host(v, r) >= was + 2 ? 41 : 28, "massed", Words(("A", NameOf(r.Id)), ("Host", Legions(near)), ("P", Lore.InText(at)), ("at", Lore.Where(at)), ("Guard", Legions(Look(at).Troops)), ("C", Percent(p))), "peace", "peace", r, at, p);
            }
        }
        /// <summary>Legions that are raised in a province on this turn, and will stand there on the next one.</summary>
        string Coming(int region) => plan.Where(o => o.Kind == OrderKind.Recruit && o.Region == region).Sum(o => o.Amount) is > 0 and var n ? Legions(n) : "";
        void Lost()
        {
            foreach (var h in v.Happenings.Where(h => h.Defender == v.Seat && h.Success && h.Kind is HappeningKind.Battle or HappeningKind.IronRain && !v.IsMine(h.Region)).OrderByDescending(h => Worth(h.Region)).Take(1)) if (v.Rival(v.Regions[h.Region].Owner) is { } r)
            {
                var (words, now, must, p) = Fallen(h.Region, r); Put(Matter.LandLost, h.Region == v.Throne ? 86 : must == "back" && p >= .6 ? 47 : 36, "land lost", words, now, must, r, h.Region, p, handled: must == "coming");
            }
            foreach (var h in v.Happenings.Where(h => h.Kind == HappeningKind.Uprising && h.Defender == v.Seat))
                if (h.Mood == Uprising.Massacre && h.Success && v.Regions[h.Region].Owner == Region.Rebels) Put(Matter.LandLost, 44, "land lost", Fallen(h.Region, null).Words, "", "rebels", null, h.Region);
                else if (h.Mood != Uprising.Strike && v.IsMine(h.Region)) Put(Matter.Uprising, 26, "uprising", Fallen(h.Region, null).Words, "", h.Mood == Uprising.Raid ? "raid" : "held", null, h.Region);
            foreach (var r in v.Mine.Where(r => v.Me.Strikes(r.Id)).OrderByDescending(r => Worth(r.Id)).Take(1)) Put(Matter.Uprising, 35, "strike", Words(("P", Lore.InText(r.Id)), ("at", Lore.Where(r.Id)), ("Turn", $"{r.StrikeEnds + 1}")), region: r.Id, handled: Planned(OrderKind.Relief, r.Id) || Planned(OrderKind.Crackdown, r.Id));
        }
        /// <summary>A province that fell, and the way back: our attack is on its way, we could take it with legions that can be spared, only by leaving our own walls bare, or not at all.</summary>
        (Dictionary<string, string> Words, string Now, string Must, double Chance) Fallen(int region, RivalView? by)
        {
            double sent = Attacked(region) ? Balance.Forecast(v, new(OrderKind.March) { Region = region }, plan, Ready()) ?? 0 : 0, spare = Back(region).Select(x => x.Chance).FirstOrDefault(), all = Reach(region) ?? 0; var (must, p) = sent >= .5 ? ("coming", sent) : spare >= .5 ? ("back", spare) : all >= .5 ? ("bare", all) : ("gone", all);
            return (Words(("A", by == null ? "" : NameOf(by.Id)), ("P", Lore.InText(region)), ("at", Lore.Where(region)), ("Guard", v.Regions[region].Troops is int t ? Legions(t) : ""), ("C", Percent(p))), memory.Feared.TryGetValue(region, out var f) && f.Turn >= v.Turn - 2 ? "feared" : "", must, p);
        }

        void Fleets()
        {
            // Where there is only one world all fleets lie over it from the beginning, so they are not news, but an Iron Rain can still fall.
            bool far = v.Worlds.Count() > 1; foreach (var r in Rivals.OrderByDescending(r => r.Relation == Relation.War ? Storm(r, []).Chance : 0))
            {
                var w = r.Orbit; int lands = v.On(w).Count(x => v.IsMine(x.Id)); bool came = v.Happenings.Any(h => h.Kind == HappeningKind.Fleet && h.Attacker == r.Seat && h.Success), war = r.Relation == Relation.War;
                var words = Words(("A", NameOf(r.Id)), ("W", far ? Lore.Of(w).InText : ""), ("Lands", far ? Count(lands, "province") : ""));
                // Most Houses never let one fall, so a fleet that could is only worth a card when they have done it before, or when the claim hangs on it.
                if (war && lands > 0) { if (Storm(r, words) is ({ } now, var at, >= .5 and var p) && !now.StartsWith("ground") && found.All(x => x.Alert.Matter != Matter.Fleet || x.Alert.Region != at)) Put(Matter.Fleet, memory.Rained.Contains(r.Seat) || at == v.Throne && v.Me.Claiming ? 44 : 34, "fleet", words, now, "", r, at, p); }
                else if (came && lands > 0 && r.Relation == Relation.Peace) Put(Matter.Fleet, 30, "fleet", words, "peace", "", r, v.On(w).First(x => v.IsMine(x.Id)).Id);
                else if (war && far && sight >= 2 && v.Mine.Select(m => Lore.Regions[m.Id].World).Distinct().Where(to => Threats.Sails(v, r, to)).Select(to => (World: to, N: v.On(to).Count(x => v.IsMine(x.Id)))).OrderByDescending(x => x.N).FirstOrDefault() is { N: > 1 } next)
                {
                    (words["W"], words["Lands"]) = (Lore.Of(next.World).InText, Count(next.N, "province")); Put(Matter.Fleet, 28, "fleet", words, "coming", "coming", r, v.On(next.World).First(x => v.IsMine(x.Id)).Id);
                }
            }
        }

        /// <summary>Where an Iron Rain of an enemy would be worst this turn, in words, and the province with the chance: "war" when it could take what their legions next door could not, "ground" when those are dangerous enough without it, and null when everything would hold.</summary>
        (string? Now, int Region, double Chance) Storm(RivalView r, Dictionary<string, string> words)
        {
            var all = v.Mine.Select(m => (m.Id, D: Look(m.Id).All.Find(d => d.Foe.Seat == r.Seat && d.Rain != null))).Where(x => x.D is { RainChance: >= .25 }).OrderByDescending(x => x.D!.RainChance > x.D.Chance + .15).ThenByDescending(x => x.D!.RainChance * Worth(x.Id)).ToList(); if (all is not [var worst, ..]) return (null, -1, 0);
            var d = worst.D!; bool ground = d.RainChance <= d.Chance + .15; (words["P"], words["C"], words["Host"]) = (Lore.InText(worst.Id), Percent(ground ? d.Chance : d.RainChance), Legions(d.Rain!.Legions)); return (ground ? "ground" : (d.Rain.Known ? "war" : "war unseen") + (Look(worst.Id).Land < .1 ? " safe" : ""), worst.Id, ground ? d.Chance : d.RainChance);
        }

        // ---------------------------------------------------------------- at home

        void Rising()
        {
            double hot = Balance.UprisingFrom; if (v.Mine.Where(r => r.Rising >= hot - 7).OrderByDescending(r => r.Rising + Worth(r.Id) / 2).FirstOrDefault() is not { } r) return; double n = r.Rising!.Value, p = Math.Min(1, (n - 50) / 90 * v.Pace); bool now = n >= hot; if (!now && sight == 0) return;
            double relief = Balance.ReliefPower, hard = Balance.CrackdownPower(v.Me); bool done = Planned(OrderKind.Relief, r.Id) && n - relief < hot || Planned(OrderKind.Crackdown, r.Id) && n - hard < hot;
            Put(Matter.Rising, !now ? 33 : (n >= 80 ? 58 : 39) + (r.Id == v.Throne ? 6 : 0), "rising", Words(("P", Lore.InText(r.Id)), ("at", Lore.Where(r.Id)), ("N", $"{Math.Floor(n):0}"), ("Hot", $"{hot:0}"), ("C", Percent(p)), ("R", $"{relief:0}"), ("K", $"{hard:0}"), ("Guard", Legions(r.Troops ?? 0))), now ? "hot" : "soon", "", null, r.Id, now ? p : double.NaN, handled: done);
        }
        Dictionary<string, string> About(Person p) => Words(("Who", p.Name), ("who", First(p.Name)), ("Office", $"{p.Office}"), ("Wish", $"{p.Wants}"), ("L", $"{Math.Floor(p.Loyalty):0}"), ("Shame", $"{Math.Round(Balance.Shame(v.Me.Id, Balance.HeirShame)):0}"));
        /// <summary>What one bribe of a rival could take from somebody of ours at the most.</summary>
        double Bribe(Person p) => -p.Feels(-Rivals.Select(r => Balance.BribePower(Balance.Cunning(r.Circle), Balance.Cunning(v.Me.Circle))).DefaultIfEmpty(0).Max());
        /// <summary>Their loyalty after a reward.</summary>
        static double Pleased(Person p) => Math.Min(100, p.Loyalty + p.Feels(Balance.RewardMood(p, true)));
        void People()
        {
            var home = v.Me.Circle.Where(p => p.GuestOf < 0).ToList();
            foreach (var n in Told("bribed")) if (home.Find(p => p.Name == n.Tale!.Who) is { } p)
            {
                var by = v.Rival(n.Tale!.By); var words = About(p); if (by != null) words["A"] = NameOf(by.Id); string must = by != null ? by.Relation == Relation.Peace ? "caught peace" : "caught" : p == person ? "me" : "";
                Put(Matter.Bribed, by != null ? 33 : p.Loyalty < 45 ? 53 : 37, "bribed", words, must, must == "" ? "" : must.Split(' ')[0], by, who: p.Id, handled: Planned(OrderKind.Reward, person: p.Id));
            }
            // Whoever speaks says nothing about their own loyalty, until it has cost the House their advice. Then it is one of the facts.
            if (Voice == Voice.Cool) Put(Matter.Reward, 41, "cool", new(About(person!)) { ["N"] = $"{Math.Floor(Pleased(person!)):0}" }, who: person!.Id, handled: Planned(OrderKind.Reward, person: person.Id));
            foreach (var p in home.Where(p => p != person && Balance.MayBetray(p)).OrderBy(p => p.Loyalty).Take(1)) Put(Matter.Betrayal, 66, "betrayal", About(p), p.Office.ToString().ToLowerInvariant(), "", who: p.Id, chance: Balance.BetrayalChance(v.Pace), handled: Planned(OrderKind.Reward, person: p.Id) && p.Loyalty + Balance.RewardMood(p, true) >= Balance.Breaking);
            if (sight > 0) foreach (var p in home.Where(p => p != person && p.Trait != Trait.Devoted && !Balance.MayBetray(p) && p.Loyalty - Bribe(p) < Balance.Breaking && found.All(x => x.Alert.Person != p.Id)).OrderBy(p => p.Loyalty).Take(1))
            {
                var words = About(p); words["N"] = $"{Bribe(p):0}"; Put(Matter.Reward, p.Loyalty < 34 ? 41 : 32, "buyable", words, (p.Wants != p.Office ? "office" : "") + (v.Me.Tie(person!.Id, p.Id) is { } tie && Balance.Between(tie.Value) == Bond.Rift ? " rift" : ""), "", who: p.Id, handled: Planned(OrderKind.Reward, person: p.Id) || Planned(OrderKind.Appoint, person: p.Id));
            }
            foreach (var h in v.Happenings.Where(h => h is { Kind: HappeningKind.Hostage, Detail: "escaped" } && h.Defender == v.Seat)) if (v.Rival(h.Attacker) is { Alive: true, Relation: Relation.Truce } r) Put(Matter.Guest, 42, "guest", Words(("A", NameOf(r.Id)), ("Who", Whom(h)), ("Turn", $"{r.TruceEnds}")), "", "escaped", r);
        }
        static string Many(Color c) => $"{c}s";
        void Colors()
        {
            foreach (var c in Enum.GetValues<Color>()) { var m = v.Me.Mood(c); if (m.Obedience >= Obedience.Striking) Put(Matter.Mood, 45, "mood", Moody(c), "", "striking", who: 100 + (int)c, handled: plan.Any(o => o.Kind == OrderKind.Favor && o.Color == c)); }
            var gold = v.Me.Mood(Color.Gold); if (gold.Obedience == Obedience.Slowing && !v.Me.Claiming && v.IsMine(v.Throne) && v.Mine.Count() >= v.ClaimRegions - 1) Put(Matter.Mood, 41, "mood", Moody(Color.Gold), "", "golds", who: 100, handled: plan.Any(o => o.Kind == OrderKind.Favor && o.Color == Color.Gold));
            else if (sight > 0)
            {
                // The Colors that the next turn could push over an edge, the worst edge first.
                var near = Enum.GetValues<Color>().Select(c => (c, Step: Edge(c))).Where(x => x.Step > 0).OrderBy(x => x.Step).ThenBy(x => x.c is Color.Red or Color.Gold or Color.Gray ? 0 : 1).FirstOrDefault();
                if (near.Step > 0) Put(Matter.Mood, near.Step == Mood.Willing ? 31 : 38, "mood", Moody(near.c, near.Step), "edge", "edge", who: 100 + (int)near.c, handled: plan.Any(o => o.Kind == OrderKind.Favor && o.Color == near.c));
            }
            var next = Soon.Coming(v, plan); double missing = -(Checker.Left(v, plan).Credits + next.Credits); if (missing < 1) return;
            int go = Math.Min(Balance.Deserters(missing), v.Mine.Sum(r => Math.Max(0, (r.Troops ?? 0) - 1))); Put(Matter.Pay, 56, "pay", Words(("N", $"{Math.Ceiling(missing):0}"), ("Host", go > 0 ? Legions(go) : "")));
        }
        Dictionary<string, string> Moody(Color c, int step = 0) => Words(("Colors", Many(c)), ("L", $"{Math.Floor(v.Me.Mood(c).Loyalty):0}"), ("Fall", step switch { Mood.Willing => "slowing down", Mood.Slowing => "a strike", _ => "open defiance" }));
        /// <summary>The step that a Color stands close above, or that it will fall below when this turn ends, and 0 when it stands firm.</summary>
        int Edge(Color c)
        {
            var m = v.Me.Mood(c); int step = new[] { Mood.Willing, Mood.Slowing, Mood.Striking }.FirstOrDefault(k => m.Hold >= k); return step > 0 && (m.Hold < step + 3 || Outlook.Next(v, Soon.Me, Soon.Docks, c).Hold < step) ? step : 0;
        }

        // ---------------------------------------------------------------- the end of the match

        /// <summary>The House that the Senate would choose today if it is not ours, or the next one after us, and how many points it is ahead. Nobody knows how loyal the Colors of a rival are, and the average is a good guess.</summary>
        (RivalView Best, double Ours, double Theirs, double Lead)? Ahead()
        {
            if (Rivals.MaxBy(r => Tally.Seen(v, r).Total) is not { } best) return null; double ours = Tally.Of(v).Total, theirs = Tally.Seen(v, best).Total; return (best, ours, theirs, theirs + 55 * Balance.ScoreLoyalty - ours);
        }
        void Senate()
        {
            if (Balance.GuardOf(v) is { Heir: >= 0 } guard && (guard.Master == v.Seat || guard.Heir == v.Seat && guard.Season))
            {
                bool own = guard.Master == v.Seat; var other = v.Rival(own ? guard.Heir : guard.Master)!;
                Put(Matter.Guard, own ? guard.Season ? 84 : v.Turns - v.Turn <= 10 || Lack().Count < 2 ? 42 : 30 : 38, "guard", Words(("A", NameOf(other.Id)), ("S", $"{Math.Floor(other.Standing):0}"), ("N", $"{Math.Floor(v.Me.Standing):0}"), ("C", Percent(guard.Chance))), "", own ? guard.Season ? "ours" : "waiting" : "heir", other, v.Throne, guard.Season ? guard.Chance : double.NaN);
            }
            int left = v.Turns - v.Turn; if (sight > 0 && left < 8 && !v.Me.Claiming && !Claimants.Any() && Ahead() is var (best, ours, theirs, lead))
            {
                string state = lead >= 6 ? "behind" : lead > -6 ? "close" : "ahead";
                Put(Matter.Senate, lead >= 6 ? left < 4 ? 81 : 60 : lead > -6 ? 46 : 20, "senate", Words(("A", NameOf(best.Id)), ("M", $"{theirs:0}"), ("N", $"{ours:0}"), ("Each", $"{Balance.ScoreProvince}"), ("Left", left == 0 ? "only this turn" : Count(left + 1, "turn"))), state, state, best);
            }
            if (sight > 0 && Rivals.MaxBy(r => r.Regions) is { } big && Rivals.Where(r => r != big).Select(r => r.Regions).Append(v.Mine.Count()).Max() is var second && big.Regions >= 1.4 * second && big.Regions >= second + 3 && Rivals.Count() > 1)
                Put(Matter.Leader, 30, "leader", Words(("A", NameOf(big.Id)), ("N", $"{big.Regions}"), ("M", $"{second}")), foe: big);
        }

        // ---------------------------------------------------------------- what others agree on

        void Pacts()
        {
            foreach (var r in Rivals.Where(r => r.Relation == Relation.Truce && r.TruceEnds <= v.Turns))
            {
                int left = r.TruceEnds - v.Turn; if (left != 1 && (left != 3 || sight < 2)) continue; bool near = Beside(r);
                Put(Matter.TruceEnds, !near ? 24 : left == 1 ? 45 : 35, "truce ends", Words(("A", NameOf(r.Id)), ("Left", Count(left, "turn")), ("Turn", $"{r.TruceEnds}"), ("Host", near ? Legions(Host(v, r)) : "")), Checker.Pledged(v, r) ? "guest" : "", "", r);
            }
            foreach (var h in v.Happenings) if (Abroad(h) is { } x && x.Heat > 0) Put(x.Matter, x.Heat, x.Section, x.Words, x.Now, x.Must, x.Foe);
            // A truce that has run out makes no noise. It is only missing from the list.
            foreach (var p in memory.Seen == v.Turn ? memory.TrucesBefore.Where(p => p.Ends <= v.Turn && v.Rival(p.A) is { Alive: true } && v.Rival(p.B) is { Alive: true } && v.Pacts.All(q => (q.A, q.B) != (p.A, p.B))) : [])
            {
                var (a, b) = Nearer(p.A, p.B); Put(Matter.TruceElsewhere, 25, "truce over elsewhere", Words(("A", NameOf(a.Id)), ("D", NameOf(b.Id)), ("Turn", $"{p.Ends}")), Beside(a) && Touch(a, b) ? "near" : "", "", a);
            }
            if (sight == 3) foreach (var p in v.Pacts.Where(p => p.Relation == Relation.Truce && p.Ends - v.Turn is 1 or 2 && p.Ends <= v.Turns))
            {
                var (a, b) = Nearer(p.A, p.B); if (Beside(a)) Put(Matter.TruceElsewhere, 22, "truce over elsewhere", Words(("A", NameOf(a.Id)), ("D", NameOf(b.Id)), ("Left", Count(p.Ends - v.Turn, "turn"))), "soon", "soon", a);
            }
            foreach (var n in Told("envoys")) if (v.Regions[n.Region].Owner == Region.Minor)
            {
                var c = Talks.Court(v, n.Region); if (c.Trust < 1) continue;
                Put(Matter.Courted, c.Visits <= 2 ? 38 : 32, "courted", Words(("D", Lore.Holder(n.Region)), ("P", Lore.InText(n.Region)), ("at", Lore.Where(n.Region)), ("N", $"{Math.Floor(c.Trust):0}"), ("Visits", Count(c.Visits, "visit"))), "envoys" + (c.Visits == 1 ? " last" : ""), "", null, n.Region, handled: Planned(OrderKind.Court, n.Region));
            }
            foreach (var n in Told("feud")) if (v.Rival(n.Tale!.By == v.Seat ? n.Tale.On : n.Tale.On == v.Seat ? n.Tale.By : -1) is { Alive: true } r) { string how = r.Relation.ToString().ToLowerInvariant(); Put(Matter.Feud, how == "peace" ? 47 : 25, "feud", Words(("A", NameOf(r.Id)), ("N", $"{r.Regions}"), ("Turn", how == "truce" ? $"{r.TruceEnds}" : "")), how, how, r); }
            // A truce that would be signed is worth knowing of when two wars burn, or when the one that there is goes badly.
            if (sight >= 2 && !v.Me.Claiming && Rivals.All(r => !r.Claiming) && Willing().OrderByDescending(r => Host(v, r)).FirstOrDefault(r => Wars > 1 || Host(v, r) > Facing(r)) is { } tired) Put(Matter.Peace, 29, "truce open", Words(("A", NameOf(tired.Id)), ("Host", Legions(Host(v, tired))), ("Turn", $"{v.Turn + Balance.TruceTurns(v.Turns)}"), ("Price", $"{Balance.PriceOf(v.Me, new(OrderKind.OfferTruce)).Influence:0}")), foe: tired, handled: plan.Any(o => o.Kind == OrderKind.OfferTruce && o.House == tired.Seat));
        }
        /// <summary>Enemies at our border, and those of them who would probably sign a truce.</summary>
        int Wars => Rivals.Count(r => r.Relation == Relation.War && Beside(r));
        IEnumerable<RivalView> Willing() => Rivals.Where(r => r.Relation == Relation.War && Beside(r) && !r.Human && Talks.Truce(v, r).Mood >= Openness.Open);
        /// <summary>Our legions in the provinces next to a rival.</summary>
        int Facing(RivalView r) => v.Mine.Where(m => v.Links(m.Id).Any(l => v.Regions[l].Owner == r.Seat)).Sum(m => m.Troops ?? 0);
        bool Touch(RivalView a, RivalView b) => v.Regions.Any(x => x.Owner == a.Seat && v.Links(x.Id).Any(l => v.Regions[l].Owner == b.Seat));
        /// <summary>Of two rivals first the one who matters more: the enemy, then the neighbor, then the larger one.</summary>
        (RivalView A, RivalView B) Nearer(int a, int b) { var two = new[] { v.Rival(a)!, v.Rival(b)! }.OrderByDescending(r => r.Relation == Relation.War).ThenByDescending(Beside).ThenByDescending(r => r.Regions).ToArray(); return (two[0], two[1]); }

        /// <summary>A war or a truce between two others, and what it means here.</summary>
        (Matter Matter, double Heat, string Section, Dictionary<string, string> Words, string Now, string Must, RivalView Foe)? Abroad(Happening h)
        {
            if (h.Attacker < 0 || h.Defender < 0 || h.Attacker == v.Seat || h.Defender == v.Seat || v.Rival(h.Attacker) is not { Alive: true } one || v.Rival(h.Defender) is not { Alive: true } two) return null;
            if (h.Kind == HappeningKind.WarDeclared) return (Matter.WarElsewhere, Beside(one) || Beside(two) ? 27 : 18, "war elsewhere", Words(("A", NameOf(one.Id)), ("D", NameOf(two.Id)), ("N", $"{one.Regions}"), ("M", $"{two.Regions}")), Beside(two) && !Beside(one) && Touch(one, two) ? "near" : "", two.Claiming ? "claim" : (one.Relation, two.Relation) switch { (Relation.War, Relation.War) => "both", (Relation.War, _) => "war", (_, Relation.War) => "same", _ => "" }, one);
            if (h.Kind != HappeningKind.Truce && h is not { Kind: HappeningKind.Hostage, Detail: "sent" } || v.Pacts.FirstOrDefault(p => p.Relation == Relation.Truce && (p.A, p.B) == (Math.Min(one.Seat, two.Seat), Math.Max(one.Seat, two.Seat))) is not { } pact) return null;
            var (a, b) = Nearer(one.Seat, two.Seat); bool war = a.Relation == Relation.War && Beside(a), both = war && b.Relation == Relation.War; string state = both ? "both" : war ? "war" : a.Relation == Relation.Peace && Beside(a) ? "peace" : ""; if (state == "") return null;
            return (Matter.TruceElsewhere, both ? 46 : war ? 41 : 28, "foes truce", Words(("A", NameOf(a.Id)), ("D", NameOf(b.Id)), ("Turn", $"{pact.Ends}"), ("Price", $"{Balance.PriceOf(v.Me, new(OrderKind.OfferTruce)).Influence:0}")), state, "", a);
        }

        void Laws()
        {
            // Of all new laws only the one that changes the most for us.
            foreach (var (n, r) in Told("reform").Select(n => (N: n, R: v.Rival(n.Tale!.By))).Where(x => x.R is { Alive: true }).OrderByDescending(x => x.N.Tale!.Detail == "merit" ? Host(v, x.R!) : 0).ThenByDescending(x => x.R!.Reforms.Count).Take(1)) if (r != null)
                Put(Matter.Reform, 24, "reform", Words(("A", NameOf(r.Id)), ("Law", Lore.Reform(n.Tale!.Detail).Name), ("N", r.Reforms.Count > 1 ? $"{r.Reforms.Count}" : ""), ("Host", Host(v, r) is > 0 and var host ? Legions(host) : "")), n.Tale.Detail + (r.Reforms.Count == 1 ? " first" : ""), n.Tale.Detail is "merit" && Host(v, r) > 0 || n.Tale.Detail == "quality" ? n.Tale.Detail : "", r);
            if (v.Me.DocksShut) Put(Matter.Docks, v.Happenings.Any(h => h.Kind == HappeningKind.Docks && h.Defender == v.Seat && !h.Success) ? 41 : 22, "docks", Words(("N", $"{Balance.BuyPrice(v.Me):0}")), region: Lore.Phobos);
            if (sight > 0) foreach (var r in Rivals) foreach (var w in v.Worlds)
            {
                var all = v.On(w).ToList(); if (all.Count < 2 || all.Count(x => x.Owner != r.Seat) != 1) continue; var last = all.First(x => x.Owner != r.Seat); bool ours = v.IsMine(last.Id); if (!ours && !Beside(r)) continue;
                Put(Matter.WorldNear, ours ? 38 : 26, "world near", Words(("A", NameOf(r.Id)), ("W", Lore.Of(w).InText), ("P", Lore.InText(last.Id)), ("N", $"{all.Count - 1}"), ("M", $"{all.Count}"), ("Guard", Legions(last.Troops ?? 0))), ours ? "ours" : "theirs", "", r, last.Id);
            }
        }

        /// <summary>Land that could be ours: everything that can still be taken on the last turn, and before that the best target.</summary>
        void Openings()
        {
            if (sight == 0) return; bool last = v.Turn == v.Turns;
            if (last) { if (Strikes(.5, .5, null, true) is [var x, ..]) Put(Matter.LastTurn, 60, "last turn", Words(("N", $"{Balance.ScoreProvince}"), ("P", Lore.InText(x.To.Id)), ("C", Percent(x.Chance))), region: x.To.Id, here: false, handled: plan.Any(o => o.Kind == OrderKind.March)); return; }
            if (sight == 1 || Claimants.Any()) return;
            if (Strikes(.9, .75).Where(x => !Dear(x.To) && Least(x.To, x.Orders, x.Chance) >= .25).ToList() is [var best, ..])
            {
                var (_, t, p, orders) = best; var foe = v.Rival(t.Owner); bool whole = v.On(Lore.Regions[t.Id].World).Count(r => !v.IsMine(r.Id)) == 1; var open = v.Links(t.Id).Where(l => !v.IsMine(l) && !v.Borders(l)).Select(l => Lore.InText(l)).FirstOrDefault() ?? ""; string kind = foe != null ? "war" : t.Owner == Region.Minor ? "minor" : "rebels";
                Put(Matter.Strike, whole || t.Id == v.Throne ? 42 : 33, "weak", Words(("A", foe == null ? "" : NameOf(foe.Id)), ("P", Lore.InText(t.Id)), ("Guard", Legions(t.Troops!.Value)), ("Host", Legions(orders.Sum(o => o.Amount))), ("C", Percent(p)), ("F", open), ("Shame", $"{Balance.Shame(v.Me.Id, Balance.MinorShame):0.#}"), ("Gold", $"{Balance.MinorGold:0}")), kind + " reach", kind == "minor" ? kind : "", foe, t.Id, here: false);
            }
            else if (!v.Me.Claiming && Rivals.Where(r => r.Relation == Relation.Peace).Select(r => (R: r, S: Softest(r))).Where(x => x.S.Chance >= .9 && (sight == 3 || v.Me.Entitled(x.R.Seat))).OrderByDescending(x => v.Me.Entitled(x.R.Seat)).ThenByDescending(x => Worth(x.S.Region)).FirstOrDefault() is { R: not null } y)
            {
                bool just = v.Me.Entitled(y.R.Seat); Put(Matter.Strike, 30, "weak", Words(("A", NameOf(y.R.Id)), ("P", Lore.InText(y.S.Region)), ("Guard", Legions(v.Regions[y.S.Region].Troops ?? 0)), ("C", Percent(y.S.Chance)), ("Price", just ? "" : $"{Balance.PriceOf(v.Me, new(OrderKind.DeclareWar) { House = y.R.Seat }).Influence:0}"), ("Shame", just ? "" : $"{Math.Round(Balance.Shame(v.Me.Id, Balance.WarShame)):0}")), just ? "cause" : "peace", just ? "cause" : "peace", y.R, y.S.Region, here: false);
            }
        }

        // ---------------------------------------------------------------- the seat, for us

        /// <summary>What speaks against a claim that could be made this turn: late, throne, spare, or nothing. With the province where it would break first, and the chance of that on the next turn.</summary>
        (string Why, int Region, double Chance) Doubt()
        {
            if (ClaimPlan.TooLate(v)) return ("late", v.Throne, double.NaN); double seat = Look(v.Throne, claim: true).Fall; if (seat >= .35) return ("throne", v.Throne, seat);
            // Many can fall to an Iron Rain with the same chance. The weakest of them is the one that falls without it, as in the window of the claim.
            var (at, p) = v.Mine.Select(r => (r.Id, L: Look(r.Id, claim: true))).OrderByDescending(x => Math.Round(x.L.Fall, 2)).ThenByDescending(x => x.L.Land).ThenByDescending(x => Worth(x.Id)).Select(x => (x.Id, x.L.Fall)).First(); return (ClaimPlan.Spare(v) <= 0 && p >= .5 ? "spare" : "", at, p);
        }
        /// <summary>How a province could fall on the turn after a claim: whether it takes an Iron Rain, and whether more legions there would change much.</summary>
        string Falls(int at)
        {
            var now = Look(at, claim: true); var with = Threats.Planned(v, [.. plan, new(OrderKind.Recruit) { Region = at, Amount = Balance.MostRecruits / 2 }], Ready(), at, true); return (now.Land < now.Fall - .15 ? "sky" : "ground") + (with.Fall < now.Fall - .2 ? " fill" : "");
        }
        /// <summary>The influence that is missing for a claim when everything else is there, or 0.</summary>
        double Saving => v.Me.Claiming || Checker.ClaimProblem(v) != null ? 0 : Math.Max(0, Math.Ceiling(Balance.PriceOf(v.Me, new(OrderKind.PressClaim)).Influence - v.Me.Influence));
        void Save()
        {
            double soon = Checker.Left(v, plan).Influence, each = Soon.Coming(v, plan).Influence, price = Balance.PriceOf(v.Me, new(OrderKind.PressClaim)).Influence; if (each < .5) return;
            int turns = Math.Max(1, (int)Math.Ceiling((price - soon) / each)); if (v.Turn + turns + v.ClaimHold > v.Turns) return;
            Put(Matter.Claim, turns <= 4 ? 43 : 32, "claim saving", Words(("Price", $"{Saving:0}"), ("Left", Count(turns, "turn")), ("N", $"{v.Mine.Count()}"), ("S", $"{Math.Floor(v.Me.Standing):0}")), region: v.Throne);
        }
        /// <summary>What is still missing for a claim, in words, the most important first.</summary>
        List<string> Lack()
        {
            int n = v.Mine.Count(); return [.. new[] { v.IsMine(v.Throne) ? "" : Lore.InText(v.Throne), n >= v.ClaimRegions ? "" : Count(v.ClaimRegions - n, "province"), v.Me.Standing >= Balance.ClaimStanding ? "" : $"{Math.Ceiling(Balance.ClaimStanding - v.Me.Standing):0} standing", v.Me.Mood(Color.Gold).Obedience == Obedience.Willing ? "" : "the will of your Golds", Balance.PriceOf(v.Me, new(OrderKind.PressClaim)).Influence - v.Me.Influence is > 0 and var x ? $"{Math.Ceiling(x):0} influence" : "" }.Where(x => x != "")];
        }
        void Seat()
        {
            if (v.Me.Claiming) return; if (Saving > 0) { Save(); return; } if (Checker.Problem(v, [], new(OrderKind.PressClaim)) != null) return; var (why, at, p) = Doubt(); bool now = why == ""; var near = Rivals.Where(r => { var x = Lacks(r); return x.Land <= 2 && !x.Seat || x.Land == 0; }).MaxBy(r => r.Regions);
            var words = Words(("P", Lore.InText(at)), ("C", double.IsNaN(p) ? "" : Percent(p)), ("N", $"{v.Mine.Count()}"), ("S", $"{Math.Floor(v.Me.Standing):0}"), ("Left", Count(v.ClaimHold, "turn")), ("Guard", Legions(Look(v.Throne, claim: true).Troops)), ("Turn", $"{ClaimPlan.Span(v).Last}"), ("Shame", $"{Math.Round(Balance.Shame(v.Me.Id, Balance.ClaimShame)):0}"), ("A", near == null ? "" : NameOf(near.Id)), ("M", near == null ? "" : $"{near.Regions}")); string how = double.IsNaN(p) ? "" : Falls(at);
            Put(Matter.Claim, now ? 82 : why == "late" ? 30 : 42, now ? "claim now" : "claim early", words, now ? (near != null ? "rival " : "") + (ClaimPlan.Spare(v) > 0 ? "spare " : "") + how : why + (near == null ? " alone " : " ") + how, why == "late" ? "late" : "", null, at, p, handled: Planned(OrderKind.PressClaim));
        }

        // ---------------------------------------------------------------- beside the HC

        /// <summary>A word about each story of the HC. No sentence comes twice, and two guests who pass each other on the way are one truce.</summary>
        public Dictionary<Happening, Aside> OnAir()
        {
            var all = new Dictionary<Happening, Aside>(); if (v.Over || !v.Me.Alive) return all; used.Clear(); var pacts = new HashSet<(int, int)>();
            foreach (var h in v.Happenings.Where(h => Voice != Voice.Evasive || h.Kind == HappeningKind.Claimed && h.Success || h.Kind == HappeningKind.WarDeclared && h.Defender == v.Seat))
            {
                if (Aloud(h) is not { } x || h.Kind is HappeningKind.Truce or HappeningKind.Hostage && !pacts.Add((Math.Min(h.Attacker, h.Defender), Math.Max(h.Attacker, h.Defender)))) continue;
                string text = Say(x.Section, x.Words, x.Now + " " + x.Must, x.Must, (int)h.Kind * 131 + h.Region); if (text == "") continue; used.Add(chosen);
                all[h] = new(Loud(x.Heat), Title(x.Section, x.Words, x.Now + " " + x.Must), text) { Line = chosen, Matter = x.Section switch { "war on us" => Matter.WarOnUs, "claim made" => Matter.ClaimMade, "land lost" => Matter.LandLost, "foes truce" => Matter.TruceElsewhere, "war elsewhere" => Matter.WarElsewhere, "fleet" => Matter.Fleet, "docks" => Matter.Docks, "uprising" => Matter.Uprising, "guest" => Matter.Guest, _ => null } };
            }
            return all;
        }
        public Aside? OnAir(News n)
        {
            Matter? about = n.Turn != v.Turn - 1 ? null : n.Tale?.Tag switch { "reform" => Matter.Reform, "feud" => Matter.Feud, "bribed" => Matter.Bribed, "envoys" => Matter.Courted, _ => null };
            return about != null && Alerts().Find(a => a.Matter == about && (a.House < 0 ? n.Region < 0 || a.Region == n.Region : a.House == n.Tale!.By || a.House == n.Tale.On)) is { } a ? new(a.Weight, a.Title, a.Text) { Line = a.Line, Matter = about } : null;
        }
        (double Heat, string Section, Dictionary<string, string> Words, string Now, string Must)? Aloud(Happening h)
        {
            var by = v.Rival(h.Attacker); var on = v.Rival(h.Defender); bool ours = h.Defender == v.Seat; string a = by == null ? "" : NameOf(by.Id), w = h.Region < 0 ? "" : Lore.Of(Lore.Regions[h.Region].World).InText, p = h.Region < 0 ? "" : Lore.InText(h.Region);
            if (Abroad(h) is { } far) return (far.Heat, far.Section, far.Words, far.Now, far.Must);
            switch (h.Kind)
            {
                case HappeningKind.WarDeclared when ours && by is { Alive: true }: { var (words, must, now, _, _) = Attack(by, How(h)); return (must == "near" ? 92 : must == "sky" ? 88 : 62, "war on us", words, now, must); }
                case HappeningKind.Claimed when by is { Alive: true }: return h.Success ? by.Claiming ? (Late(by) ? 30 : 95, "claim made", Claimed(by), ClaimTags(by), Late(by) ? "late" : "") : null : (30, "claim broken", Words(("A", a), ("N", $"{by.Regions}")), "", "");
                case HappeningKind.Truce or HappeningKind.Hostage when h.Kind == HappeningKind.Truce || h.Detail == "sent": return (by ?? on) is { Relation: Relation.Truce } r && (h.Attacker == v.Seat || ours) ? (22, "our truce", Words(("A", NameOf(r.Id)), ("Turn", $"{r.TruceEnds}")), r.TruceEnds > v.Turns ? "forever" : "", r.TruceEnds > v.Turns ? "forever" : "") : null;
                case HappeningKind.Hostage when h.Detail == "killed" && h.Attacker == v.Seat && on != null: return (88, "guest", Words(("A", NameOf(on.Id)), ("Who", Whom(h))), "", "killed");
                case HappeningKind.Battle or HappeningKind.IronRain when h.Success && by is { Alive: true } && v.Regions[h.Region].Owner == by.Seat:
                    if (ours) { var (words, now, must, _) = Fallen(h.Region, by); return (h.Region == v.Throne ? 86 : 45, "land lost", words, now, must); }
                    return Next(by, h.Region);
                case HappeningKind.Joined when by is { Alive: true } && v.Regions[h.Region].Owner == by.Seat: return h.Defender == Region.Minor && memory.Seen == v.Turn && memory.TrustBefore.GetValueOrDefault(h.Region) is >= 20 and var trust ? (32, "lost to words", Words(("A", a), ("D", Lore.Holder(h.Region)), ("N", $"{Math.Floor(trust):0}")), "", "") : Next(by, h.Region);
                case HappeningKind.Uprising when h.Mood == Uprising.Massacre && h.Success && v.Regions[h.Region].Owner == Region.Rebels: return ours ? (44, "land lost", Fallen(h.Region, null).Words, "", "rebels") : v.Borders(h.Region) ? (32, "uprising", Fallen(h.Region, null).Words, "", "near") : null;
                case HappeningKind.Uprising when ours && h.Mood != Uprising.Strike && v.IsMine(h.Region): return (26, "uprising", Fallen(h.Region, null).Words, "", h.Mood == Uprising.Raid ? "raid" : "held");
                case HappeningKind.WorldTaken when by is { Alive: true } && by.Worlds.Contains(Lore.Regions[h.Region].World): return (36, "world taken", Words(("A", a), ("W", w), ("Gift", Gift(Lore.Regions[h.Region].World))), "", "");
                case HappeningKind.Fleet when h.Success && v.Worlds.Count() > 1 && by is { Alive: true, Relation: not Relation.Truce } && v.On(by.Orbit).Count(x => v.IsMine(x.Id)) is > 0 and var lands: { var words = Words(("A", a), ("W", Lore.Of(by.Orbit).InText), ("Lands", Count(lands, "province"))); string now = by.Relation == Relation.Peace ? "peace" : Storm(by, words).Now ?? "calm"; return (now is "peace" or "calm" ? 30 : 44, "fleet", words, now, now is "peace" or "calm" ? now : ""); }
                case HappeningKind.Triumph when by is { Alive: true, Claiming: false } && by.Standing >= Balance.ClaimStanding - 10 && by.Regions >= v.ClaimRegions - 3: return (30, "triumph", Words(("A", a), ("N", $"{by.Regions}"), ("S", $"{Math.Floor(by.Standing):0}")), "", "");
                case HappeningKind.Fallen when on != null: return (24, "fallen", Words(("A", NameOf(on.Id)), ("N", $"{Rivals.Count() + 1}")), "", "");
                case HappeningKind.Docks when ours && !h.Success && v.Me.DocksShut: return (41, "docks", Words(("N", $"{Balance.BuyPrice(v.Me):0}")), "", "");
                case HappeningKind.Praetorians when by is { Alive: true } && v.Regions[h.Region].Owner == by.Seat: return (ours ? 86 : 41, "guard moved", Words(("A", a), ("N", $"{by.Regions}")), "", "");
                default: return null;
            }
        }
        /// <summary>A House that has just come to stand next to our land.</summary>
        (double, string, Dictionary<string, string>, string, string)? Next(RivalView by, int region)
        {
            if (by.Relation == Relation.Truce) return null; bool war = by.Relation == Relation.War; int legions = v.Regions[region].Troops ?? 0;
            var most = v.Links(region).Where(v.IsMine).Select(l => (Id: l, P: Look(l).All.Find(d => d.Foe.Seat == by.Seat)?.Chance ?? 0)).OrderByDescending(x => x.P).Append((-1, 0)).First(); if (most.Id < 0) return null;
            return (war && most.P >= .5 ? 48 : 30, "neighbor", Words(("A", NameOf(by.Id)), ("P", Lore.InText(region)), ("F", Lore.InText(most.Id)), ("C", Percent(most.P)), ("Host", Legions(legions))), "", !war ? "peace" : most.P < .05 ? "quiet" : "war");
        }
        string Gift(World w) => Lore.Paced(Lore.Of(w).BonusText, v.Pace).Replace("Your ", "Their ").Replace("your ", "their ").Replace("You ", "They ").Replace("you ", "they ");
    }

    // ---------------------------------------------------------------- will there be war

    /// <summary>What announces a declaration of war, as far as the player can see it, for a House next door that is at peace with them.</summary>
    public static double[] Signs(PlayerView v, CounselMemory memory, RivalView r)
    {
        double best = v.Mine.SelectMany(m => Threats.To(v, m, m.Troops ?? 0, v.Me)).Where(d => d.Foe == r && d.Near > 0).Select(d => d.Chance).DefaultIfEmpty(0).Max(); int mine = v.Mine.Count(), all = v.Regions.Count(x => x.Owner >= 0), houses = 1 + v.Rivals.Count(x => x.Alive);
        double massed = memory.HostsBefore.TryGetValue(r.Seat, out int before) ? Math.Clamp((Host(v, r) - before) / 10.0, -1, 1) : 0; static double Yes(bool b) => b ? 1 : 0;
        return [1, r.Heat / 100, Yes(r.Broken > 0), best, Yes(best >= .9), massed, Math.Min(2, v.Pacts.Count(p => p.Relation == Relation.War && (p.A == r.Seat || p.B == r.Seat))), Yes(v.Rivals.Any(o => o.Alive && o != r && o.Claiming)), Yes(v.Me.Claiming), Math.Min(3, r.Regions / (double)Math.Max(1, mine)),
            Yes(mine * houses > 1.3 * all), Yes(v.Regions.Any(t => t.Owner == Region.Minor && v.Links(t.Id).Any(l => v.Regions[l].Owner == r.Seat))), Yes(v.IsMine(v.Throne)), Yes(v.Turn < .12 * v.Turns)];
    }
    public static readonly string[] SignNames = ["always", "blood between us", "we broke our word", "their best chance", "it is above 90%", "legions gathered", "their other wars", "another claims", "we claim", "their size", "we lead by far", "easy land beside them", "we hold the seat", "the first turns"];
    /// <summary>
    /// The weight of each sign, for a war within three turns. The numbers come from matches of the computer against itself: "dotnet run -c Release -- counsel fit 150" in Tests counts them again and prints this line.
    /// Do that whenever the computer Houses have learned something new.
    /// </summary>
    static readonly double[] signs = [-1.96, 1.72, .23, .78, .47, .37, -.39, -1.26, 3.6, -.54, .13, -.55, .79, -.05];
    /// <summary>How likely it is that a computer House declares war within three turns. It is only good enough for words such as "I expect", and is never shown as a number.</summary>
    public static double Forecast(PlayerView v, CounselMemory memory, RivalView r) => 1 / (1 + Math.Exp(-Signs(v, memory, r).Zip(signs, (a, b) => a * b).Sum()));
}
