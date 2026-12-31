namespace RedRising.Rules;

/// <summary>What grows in the dark: the hidden city, cruel means in the mines, guests who are pledges, and the truth on the Southern Ice.</summary>
public sealed partial class Engine
{
    /// <summary>The orders of this file. All of them are politics, so they come before the armies.</summary>
    void Realm(House h, Order o)
    {
        switch (o.Kind)
        {
            case OrderKind.Cruelty: Drive(h, S.Regions[o.Region], Balance.CrueltyOf(o.Key)!); break;
            case OrderKind.Hostage: S.Houses[o.House].Decisions.Add(new Decision { Id = S.NextId++, Key = "guest", FromHouse = h.Seat, Person = o.Person }); Tell(h, NewsKind.Politics, $"Your offer of a guest has reached {NameOf(S.Houses[o.House])}.", tale: new("truce sent") { On = o.House }); break;
            case OrderKind.SendHome: if (Guests(h).FirstOrDefault(g => g.Who.Id == o.Person) is { Who: not null } x) { if (o.Choice == Balance.GuestDead) Murder(h, x.From, x.Who); else Release(h, x.From, x.Who, kindly: true); } break;
            case OrderKind.Truth: TellTruth(h, o); break;
        }
    }

    // ---------------------------------------------------------------- the hidden city

    /// <summary>People who had to flee this turn, on top of those who go every turn.</summary>
    double fled;
    void Flee(int region, double people) { if (Lore.Regions[region].World == World.Mars) fled += people; }
    static bool Mines(Region r) => Lore.Regions[r.Id] is { World: World.Mars } info && info.Helium + r.Mines > 0;

    /// <summary>Legions that fell under Mars this turn, by seat. They are missing after the battles above, because those had their orders already.</summary>
    readonly Dictionary<int, int> graves = [];
    void Bury()
    {
        foreach (var (seat, n) in graves) for (int i = 0; i < n; i++) if (Held(S.Houses[seat]).MaxBy(r => r.Troops) is { Troops: > 1 } big) big.Troops--; graves.Clear();
    }

    /// <summary>Whoever can no longer bear it goes underground. Nobody sees where, but everybody hears how many they are.</summary>
    void HiddenCity()
    {
        double come = Balance.CityDrift;
        foreach (var r in S.Regions.Where(r => r.Owner >= 0 && Mines(r)))
        {
            if (S.Houses[r.Owner].Quota == Quota.Brutal) come += Balance.CityQuota; if (r.Cruelty != "" && r.CrueltyEnds >= S.Turn) come += Balance.CityCruelty;
        }
        foreach (var h in Alive) if (h.Screens == Balance.Black && Held(h).Any(r => Lore.Regions[r.Id].World == World.Mars)) come += Balance.CityBlack;
        come += fled; fled = 0; if (S.Base < 0) return;
        // A match of any length has the same story to tell, so the city grows with the share of the match.
        S.Refugees = Math.Clamp(S.Refugees + come * 40 / S.Config.Turns, 0, 100); int level = Balance.CityLevel(S.Refugees);
        if (level > S.Rumor) TellAll(NewsKind.Rising, level switch
        {
            1 => "In the mines of Mars they whisper about a place where nobody asks for your number. A few thousand are said to live there.",
            2 => "There is a town under Mars, people say, with lamps and a school. Nobody will say where, and everybody knows somebody who went.",
            3 => "Whole mines on Mars stand empty overnight. The rumors no longer speak of a town under the rock, but of a city.",
            _ => "Half a million people, the rumors say, live in a city under Mars that is on no map. It will not stay below forever.",
        }, tale: new("rumor") { Detail = $"{level}" });
        S.Rumor = level; if (level >= Balance.Great && S.Turn >= S.Config.Turns * Balance.CityWakes) Surface(level);
    }
    /// <summary>Left alone until the end, the city comes up into the light.</summary>
    void Surface(int level)
    {
        var r = S.Regions[S.Base]; int force = Balance.CityForce(level) + rng.Int(4), owner = r.Owner; S.Base = -1; S.Refugees = 0; S.RisingPublic = true;
        foreach (var x in S.Regions.Where(x => x != r && x.Owner != Region.Rebels && Lore.Regions[x.Id].World == World.Mars)) x.Rising = Math.Min(100, x.Rising + Balance.CityExample);
        bool held = owner != Region.Rebels && (r.Troops + .5) * (1 + .1 * r.Forts) > force;
        if (held) { r.Troops -= Math.Min(r.Troops - 1, force / 3); r.Rising = Balance.UprisingFrom - 20; }
        else { r.Troops = owner == Region.Rebels ? r.Troops + force : force; r.Owner = Region.Rebels; r.Rising = 100; r.StrikeEnds = 0; Array.Clear(r.Favor); if (owner >= 0) FearBreaks(S.Houses[owner], Balance.LossFear); }
        Show(HappeningKind.Base, NewsKind.Rising, held ? $"The gates open {Lore.Where(r.Id)}, and the hidden city comes up into the light. The garrison holds the square, and most of them scatter over Mars." : $"The gates open {Lore.Where(r.Id)}, and the hidden city comes up into the light. {Upper(Place(r.Id))} belongs to the Rising before the garrison has counted them.", r.Id, attacker: Region.Rebels, defender: owner == Region.Rebels ? -1 : owner, success: !held, detail: "rise city");
    }

    void Calm(IEnumerable<Region> where, double by) { foreach (var r in where.Where(r => r.Owner != Region.Rebels)) r.Rising = Math.Max(0, r.Rising - by); }
    /// <summary>Somebody else was faster. True when there is nothing left to find.</summary>
    bool Late(House h, double paid)
    {
        if (S.Base >= 0) return false; h.Credits += paid; Tell(h, NewsKind.Info, "The hidden place was already empty when your people got there." + (paid > 0 ? " What you paid has been returned." : ""), tale: new("empty base")); return true;
    }
    /// <summary>The whole Rising loses its head, wherever it is, and everybody profits from it.</summary>
    public void StormBase(House h, bool town)
    {
        if (Late(h, town ? Balance.TownStormPrice : Balance.StormPrice)) return; int at = S.Base; S.Base = -1; S.Refugees = 0;
        Honor(h, town ? Balance.TownStormFame : Balance.StormFame); h.Mood(Color.Red).AddLoyalty(-(town ? Balance.TownStormHurt : Balance.StormHurt)); Calm(S.Regions, town ? Balance.TownStormRelief : Balance.StormRelief);
        if (town) graves[h.Seat] = Balance.TownStormLegions;
        Show(HappeningKind.Base, NewsKind.Rising, town ? $"{NameOf(h)} storms the hidden city {Lore.Where(at)}. They fight for it street by street, and then the lamps go out." : $"{NameOf(h)} storms the hidden base of the Rising {Lore.Where(at)} and burns it out.", at, attacker: h.Seat, defender: Region.Rebels, detail: town ? "storm city" : "storm");
    }
    /// <summary>One bomb from orbit. It is cheap, and no Red ever forgives it.</summary>
    public void BombBase(House h, bool town)
    {
        if (Late(h, town ? Balance.TownBombPrice : Balance.BombPrice)) return; int at = S.Base; S.Base = -1; S.Refugees = 0; h.Bombed = true;
        Calm(S.Regions, town ? Balance.TownBombRelief : Balance.BombRelief); Infamy(h, town ? Balance.TownBombShame : Balance.BombShame); h.Mood(Color.Red).AddLoyalty(-(town ? Balance.TownBombRed : Balance.BombRed)); if (town) h.Mood(Color.Gold).AddLoyalty(Balance.TownBombGold);
        Show(HappeningKind.Base, NewsKind.Rising, town ? $"A light falls from orbit {Lore.Where(at)}, and the ground sinks where the hidden city was. {NameOf(h)} calls it an accident. Nobody else does." : $"{NameOf(h)} drops a single bomb on the hidden base of the Rising {Lore.Where(at)}. No Red will ever forget who gave the order.", at, attacker: h.Seat, defender: Region.Rebels, detail: town ? "bomb city" : "bomb");
    }
    /// <summary>The Rising leaves this House alone for a while, and moves its base to another place.</summary>
    public void BargainWithBase(House h, bool town)
    {
        if (Late(h, 0)) return; int at = S.Base; Calm(Held(h), town ? Balance.TownPactRelief : Balance.PactRelief);
        h.Mood(Color.Red).AddLoyalty(town ? Balance.TownPactLoyalty : Balance.PactLoyalty); h.Mood(Color.Gold).AddLoyalty(-(town ? Balance.TownPactGold : Balance.PactGold));
        S.Base = rng.Pick(S.Regions.Where(r => r.Id != S.Base && Lore.Regions[r.Id] is { World: World.Mars, Helium: > 1 }).ToList()).Id;
        string text = town ? "Terms were agreed at a long table, and children watched from the stairs. By morning a whole town had moved on, and left the floor swept." : "Terms were agreed with people who gave no names. By morning the bunks behind the pump room were empty.";
        Tell(h, NewsKind.Rising, text, tale: new("base") { By = h.Seat, On = Region.Rebels, Detail = town ? "terms city" : "terms", Event = S.Happenings.Count }); S.Happenings.Add(new(S.Turn, HappeningKind.Base, at, -1, h.Seat, Region.Rebels, true, text) { Detail = town ? "terms city" : "terms", Only = h.Seat });
    }
    /// <summary>The door stays shut, and somebody listens behind it.</summary>
    public void ListenAtBase(House h)
    {
        if (Late(h, 0)) return; foreach (var r in Held(h).Append(S.Regions[S.Base])) h.Watched[r.Id] = Math.Max(h.Watched[r.Id], S.Turn + Balance.ListenTurns);
        Tell(h, NewsKind.Rising, "Your informants let the door fall shut and stay beside it. From what they hear, you will know the Rising in your own provinces for some time.", tale: new("listen"));
    }

    // ---------------------------------------------------------------- cruel means in the mines

    void Drive(House h, Region r, Balance.Means m)
    {
        if (r.Owner != h.Seat) return; r.Cruelty = h.Cruel[r.Id] = m.Key; r.CrueltyEnds = S.Turn + m.Turns - 1;
        if (m.Relief > 0) { r.Rising = Math.Max(0, r.Rising - m.Relief); if (h.Strikes(r.Id)) { r.StrikeEnds = 0; h.Idle &= ~(1UL << r.Id); } }
        Tell(h, NewsKind.Info, $"{m.Name} {Lore.Where(r.Id)}. The mines will dig {m.More * 100:0}% more until turn {r.CrueltyEnds}, for as long as nobody talks.", r.Id, new("cruelty") { Detail = m.Key, Sum = r.CrueltyEnds });
    }
    /// <summary>Every turn somebody could talk. When a province changes hands the new master puts an end to it.</summary>
    void MineScandals()
    {
        foreach (var r in S.Regions.Where(r => r.Cruelty != ""))
        {
            var h = r.Owner >= 0 ? S.Houses[r.Owner] : null; if (h == null || !h.Cruel.ContainsKey(r.Id) || Balance.CrueltyOf(r.Cruelty) is not { } m) { r.Cruelty = ""; continue; }
            var spy = Alive.FirstOrDefault(x => x != h && x.Watched[r.Id] >= S.Turn); bool last = r.CrueltyEnds <= S.Turn;
            if (rng.Chance(Balance.CrueltyRisk(h, m) * (spy == null ? 1 : 1.5))) Scandal(h, r, spy); else if (last) { string key = r.Cruelty; r.Cruelty = ""; Tell(h, NewsKind.Info, $"The mines {Lore.Where(r.Id)} dig as they always did. Nobody has talked.", r.Id, new("cruelty over") { Detail = key }); }
        }
    }
    void Scandal(House h, Region r, House? spy)
    {
        string what = r.Cruelty switch { "plague" => "The fever {0} was never real. The cure was, and it was given only for the quota.", "vipers" => "The nest {0} came in a crate with a seal on it. Somebody has found the crate.", _ => "A whole township {0} was put to sleep, and strangers live in its homes." };
        string means = r.Cruelty; r.Cruelty = ""; h.Mood(Color.Red).AddLoyalty(-Balance.ScandalRed); Shame(h, Balance.ScandalShame); Flee(r.Id, Balance.CityScandal); if (spy != null) spy.Cause[h.Seat] = true;
        foreach (var x in Held(h)) x.Rising = Math.Min(100, x.Rising + (x == r ? Balance.ScandalHere : Balance.ScandalElsewhere));
        Show(HappeningKind.Mines, NewsKind.Rising, string.Format(what, Lore.Where(r.Id)) + (spy == null ? $" All of Mars knows what {NameOf(h)} did.".Replace("Mars", Lore.Of(Lore.Regions[r.Id].World).Name) : $" {NameOf(spy)} has the papers, and shows them to everyone. They have a just cause against {NameOf(h)}."), r.Id, attacker: spy?.Seat ?? -1, defender: h.Seat, tale: new("") { Detail = means });
        Tell(h, NewsKind.Bad, $"What was done in your mines {Lore.Where(r.Id)} is known. It costs you {Balance.Shame(h.Id, Balance.ScandalShame):0.#} standing and {Balance.ScandalRed:0} Red loyalty, and the Rising grows in all your provinces.", r.Id, Own);
    }

    // ---------------------------------------------------------------- guests

    /// <summary>The people from other circles who live with this House.</summary>
    IEnumerable<(House From, Person Who)> Guests(House host) => S.Houses.Where(x => x != host).SelectMany(x => x.Circle.Where(p => p.GuestOf == host.Seat).Select(p => (x, p)));
    static string Title(House from, Person p) => $"{p.Name}, {p.Office} of {NameOf(from)},";

    public void AcceptGuest(int from, int to, int person)
    {
        House a = S.Houses[from], b = S.Houses[to]; if (!a.Alive || !b.Alive) return;
        if (a.Claiming || b.Claiming) { NoTruce(a, b); return; }
        if (a.Circle.Find(p => p.Id == person) is not { GuestOf: < 0 } g) { Tell(a, NewsKind.War, $"{NameOf(b)} would have opened the door, but the guest you promised is no longer with you.", tale: new("guest refused") { On = to }); return; }
        int ends = Math.Max(a.Relations[to] == Relation.Truce ? a.TruceEnds[to] : 0, S.Turn + Balance.GuestTruce(S.Config.Turns, b.Id));
        a.Relations[to] = b.Relations[from] = Relation.Truce; a.TruceEnds[to] = b.TruceEnds[from] = ends; g.GuestOf = to; Blood(a, b, -Balance.BloodTable, $"Your {g.Name} went to live with them as a guest.", $"Their {g.Name} came to live with you as a guest.");
        Show(HappeningKind.Hostage, NewsKind.Politics, $"{Title(a, g)} goes to live with {NameOf(b)} as a guest. {(b.Id == HouseId.Raa ? "They eat fruit from the garden and are given a word, which is worth more there than a treaty. " : "")}The two Houses agree to a truce {(ends > S.Config.Turns ? "for the rest of the match" : $"until turn {ends}")}.", attacker: from, defender: to, detail: "sent", tale: new("") { Who = g.Name, Sum = ends });
    }
    public void RefuseGuest(int from, int to, int person) => Tell(S.Houses[from], NewsKind.War, $"{NameOf(S.Houses[to])} sends {S.Houses[from].Circle.Find(p => p.Id == person)?.Name ?? "your guest"} back from the door. There is no truce.", tale: new("guest refused") { On = to, Who = S.Houses[from].Circle.Find(p => p.Id == person)?.Name ?? "" });

    void Release(House host, House from, Person p, bool kindly)
    {
        p.GuestOf = -1; p.AddLoyalty(Balance.GuestReturn);
        // Nobody praises a House for giving back what a truce already covers.
        if (kindly && host.Relations[from.Seat] != Relation.Truce) { Honor(host, Balance.GuestFame); host.Mood(Color.Gold).AddLoyalty(Balance.GuestGold); }
        if (kindly) Blood(host, from, -Balance.BloodHome, $"You sent {p.Name} home with an escort.", $"They sent {p.Name} home with an escort.");
        if (kindly) Show(HappeningKind.Hostage, NewsKind.Politics, $"{NameOf(host)} sends {p.Name} home to {NameOf(from)} before anybody had asked, with an escort and a gift.", attacker: from.Seat, defender: host.Seat, detail: "home", tale: new("") { Who = p.Name });
        else { Tell(from, NewsKind.Politics, $"{p.Name}, your {p.Office}, comes home from {NameOf(host)}.", tale: new("guest leaves") { On = host.Seat, Who = p.Name }); Tell(host, NewsKind.Politics, $"{Title(from, p)} leaves your house as they came, a guest and a stranger.", tale: new("guest leaves") { By = from.Seat, Won = false, Who = p.Name }); }
    }
    /// <summary>It can be done. Nobody forgets it.</summary>
    void Murder(House host, House from, Person p)
    {
        Infamy(host, Balance.MurderShame); host.Mood(Color.Gold).AddLoyalty(-Balance.MurderGold); host.Mood(Color.Gold).AddFear(Balance.MurderFear); foreach (var x in host.Circle) x.AddLoyalty(-Balance.MurderCircle);
        foreach (var x in Alive.Where(x => x != host)) x.Cause[host.Seat] = true; Offend(from, host); from.Broken.Add(host.Seat);
        if (from.Relations[host.Seat] != Relation.War) { from.Relations[host.Seat] = host.Relations[from.Seat] = Relation.War; from.Cause[host.Seat] = false; }
        Blood(host, from, Balance.BloodGuest, $"You killed {p.Name}, who was your guest.", $"They killed {p.Name}, who was their guest.");
        Show(HappeningKind.Hostage, NewsKind.War, $"{p.Name} ate at the table of {NameOf(host)} as a guest, and will not be coming home. {NameOf(from)} is at war with them, and every House in the Society has a just cause.", attacker: from.Seat, defender: host.Seat, detail: "killed", tale: new("") { Who = p.Name });
        Replace(from, p);
    }
    /// <summary>Whoever broke their word stands once in the list. A murderer stands there twice.</summary>
    static void Offend(House who, House by) { if (!who.Broken.Contains(by.Seat)) who.Broken.Add(by.Seat); }

    /// <summary>Breaks a truce for a new war. Whoever does it pays with their name.</summary>
    void BreakWord(House a, House b)
    {
        bool guest = Guests(a).Any(g => g.From == b) || Guests(b).Any(g => g.From == a);
        Infamy(a, Balance.BreakShame(a.Id, guest)); a.Mood(Color.Gold).AddLoyalty(-Balance.BreakGold(guest)); Offend(b, a); Blood(a, b, Balance.BloodBreak, "You broke your word to them.", "They broke their word to you.");
    }

    /// <summary>Guests grow tired of being guests, and House Raa never tires of remembering.</summary>
    void GuestsAndGrudges()
    {
        foreach (var host in S.Houses) foreach (var (from, p) in Guests(host).ToList())
        {
            if (!host.Alive || !from.Alive) { p.GuestOf = -1; continue; }
            p.AddLoyalty(-Balance.GuestDrift * pace); bool truce = host.Relations[from.Seat] == Relation.Truce;
            if (!rng.Chance(Balance.GuestEscape(host.Id, host.Relations[from.Seat] == Relation.War, pace))) continue;
            p.GuestOf = -1; p.AddLoyalty(Balance.GuestReturn); host.Cause[from.Seat] = host.Relations[from.Seat] != Relation.War;
            if (truce) host.TruceEnds[from.Seat] = from.TruceEnds[host.Seat] = Math.Min(host.TruceEnds[from.Seat], S.Turn + Balance.AfterEscape + 1);
            Show(HappeningKind.Hostage, NewsKind.Politics, $"{Title(from, p)} has left the house of {NameOf(host)} by night, without a word." + (truce ? $" The truce between the two Houses ends on turn {host.TruceEnds[from.Seat]}, and {NameOf(host)} has a just cause." : ""), attacker: from.Seat, defender: host.Seat, detail: "escaped", tale: new("") { Who = p.Name, Sum = truce ? 1 : 0 });
        }
        foreach (var h in Alive.Where(h => h.Id == HouseId.Raa)) foreach (int b in h.Broken) if (S.Houses[b].Alive && h.Relations[b] != Relation.War) h.Cause[b] = true;
    }
    /// <summary>When a truce has run out, its guests are free to go.</summary>
    void GuestsGoHome(House host, House from) { foreach (var (_, p) in Guests(host).Where(g => g.From == from).ToList()) Release(host, from, p, kindly: false); }

    // ---------------------------------------------------------------- the Southern Ice

    void RaiseObsidians(House h)
    {
        h.Obsidians++; h.Mood(Color.Red).AddFear(Balance.BandFear); h.Mood(Color.Gray).AddLoyalty(-Balance.BandGray);
        Tell(h, NewsKind.Good, h.Freed ? "Another war band has come down from the ice. They know what you are, and they came anyway." : "Another war band has come down from the ice. They kneel when they see gold, and they are taller kneeling than most of your Grays.", Lore.SouthernIce, new("war band") { Detail = h.Freed ? "free" : "" });
    }
    void TellTruth(House h, Order o)
    {
        var r = S.Regions[o.Region]; if (S.TruthTold || r.Owner == Region.Rebels) { Refund(h, o, "Somebody else has told the Obsidians before you."); return; }
        string where = Lore.Where(r.Id);
        if (r.Owner == h.Seat)
        {
            S.TruthTold = h.Freed = true; h.Mood(Color.Gold).AddLoyalty(-Balance.TruthOwnGold); h.Mood(Color.Red).AddLoyalty(Balance.TruthRed); Desert(h);
            Show(HappeningKind.Truth, NewsKind.Politics, $"{NameOf(h)} takes off the helmet before the clans {where} and lets them see a tired human face. Those who follow this House now do it by choice, and every Gold in the Society is furious.", r.Id, attacker: h.Seat, defender: h.Seat, tale: new("") { Detail = "own" }); return;
        }
        var master = r.Owner >= 0 ? S.Houses[r.Owner] : null;
        if (!rng.Chance(Balance.TruthChance(h)))
        {
            if (master != null) master.Cause[h.Seat] = true;
            Show(HappeningKind.Truth, NewsKind.Politics, $"Somebody has told the clans {where} that Golds bleed. The shamans laughed, and the voice was traced to {NameOf(h)}." + (master == null ? "" : $" {NameOf(master)} has a just cause against them."), r.Id, attacker: h.Seat, defender: r.Owner, success: false, tale: new("") { Detail = "laughed" }); return;
        }
        S.TruthTold = true; h.Mood(Color.Gold).AddLoyalty(-Balance.TruthGold); h.Mood(Color.Red).AddLoyalty(Balance.TruthRed); int bands = Desert(h); bool ours = h.Mood(Color.Red).Loyalty >= Balance.TruthTrust;
        int left = Math.Max(4, r.Troops / 2); Array.Clear(r.Favor); r.StrikeEnds = 0; r.Cruelty = "";
        if (master != null) FearBreaks(master, Balance.LossFear);
        if (ours) { r.Owner = h.Seat; r.Troops = left; r.Rising = 10; h.Freed = true; h.Obsidians = Math.Min(Balance.MostBands, h.Obsidians + (bands + 1) / 2 + 1); }
        else { r.Owner = Region.Rebels; r.Troops = left + 3 + 2 * bands; r.Rising = 100; }
        Show(HappeningKind.Truth, NewsKind.Politics, $"The clans {where} have seen a Gold bleed. They leave {(master == null ? Lore.Holder(r.Id) : NameOf(master))} in one night, and " + (ours ? $"follow {NameOf(h)}, who told them." : $"ask {NameOf(h)}, who told them, about the Reds. They do not like the answer, and join the Rising."), r.Id, attacker: h.Seat, defender: master?.Seat ?? Region.Minor, tale: new("") { Detail = ours ? "ours" : "rising" });
    }
    /// <summary>War bands that have been lied to go home, wherever they serve. Returns how many. Those of the House that told them the truth stay.</summary>
    int Desert(House teller)
    {
        int gone = 0; foreach (var h in S.Houses.Where(h => h != teller && h.Obsidians > 0)) { gone += h.Obsidians; Tell(h, NewsKind.Bad, $"Your Obsidians have heard that Golds are no gods. {(h.Obsidians == 1 ? "The war band that followed" : $"All {h.Obsidians} war bands that followed")} you left in the night.", tale: Own with { Event = S.Happenings.Count }); h.Obsidians = 0; }
        return gone;
    }
}
