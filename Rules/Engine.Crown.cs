namespace RedRising.Rules;

// The Triumph, the choice of the Praetorians, the screens, and the docks of Phobos.
public sealed partial class Engine
{
    /// <summary>Seats that bend the story of this turn.</summary>
    readonly HashSet<int> bent = [];

    /// <summary>The orders of this file. They come with all other politics, before the fleets and the legions move.</summary>
    void Crown(House h, Order o)
    {
        if (o.Kind == OrderKind.Triumph) Triumph(h, S.Regions[o.Region], o.Choice);
        else if (o.Kind == OrderKind.Docks) SetDocks(h, (DockRule)o.Choice);
        else if (o.Key == Balance.Bend) { bent.Add(h.Seat); h.Mood(Color.Copper).AddLoyalty(-Balance.BendCopper); }
        else
        {
            bool black = o.Key == Balance.Black; h.Screens = o.Key; h.ScreensUntil = S.Turn + (black ? Balance.BlackTurns : Balance.BoughtTurns) - 1;
            if (black) foreach (var m in h.Moods) m.AddLoyalty(-Balance.BlackHurt); else h.Mood(Color.Gold).AddLoyalty(-Balance.BoughtGold);
            Show(HappeningKind.Screens, NewsKind.Politics, black ? $"Every screen in the lands of {NameOf(h)} goes black. Officials speak of a fault in the network." : $"The channels have a new owner, and they have discovered how much they admire {NameOf(h)}.", attacker: h.Seat, detail: o.Key);
        }
    }

    // ---------------------------------------------------------------- the Triumph

    /// <summary>A capital that was taken in battle waits some turns for its victor. Nobody rides twice through the same city.</summary>
    void Victorious(House h, Region r)
    {
        if (S.Lesson != null || !Balance.Capital(r.Id) || h.Triumphs.Contains(r.Id) || Balance.TriumphFame(h.Id) <= 0) return;
        h.TriumphAt = r.Id; h.TriumphUntil = S.Turn + Balance.TriumphTurns;
        Tell(h, NewsKind.Good, $"{Upper(Place(r.Id))} has fallen to you, and custom allows its victor a Triumph. The city will wait for it until turn {h.TriumphUntil}.", r.Id, new("city waits") { Sum = h.TriumphUntil });
    }

    void Triumph(House h, Region r, int way)
    {
        h.TriumphAt = -1; h.Triumphs.Add(r.Id); bool chains = way == Balance.WithChains; string detail = chains ? "chains" : "bread";
        if (rng.Chance(Balance.TriumphRisk(h, r.Troops, S.RisingPublic, way)))
        {
            Shame(h, Balance.TriumphShame); h.Mood(Color.Gold).AddLoyalty(-Balance.TriumphScorn); r.Rising = Math.Min(100, r.Rising + Balance.TriumphRising);
            Show(HappeningKind.Triumph, NewsKind.Politics, $"The Triumph of {NameOf(h)} {Lore.Where(r.Id)} ends in smoke and running feet. The petals were still falling when somebody on a roof opened fire.", r.Id, attacker: h.Seat, success: false, detail: detail); return;
        }
        Honor(h, Balance.TriumphFame(h.Id)); h.Mood(Color.Gold).AddLoyalty(Balance.TriumphGold); h.Mood(Color.Gray).AddLoyalty(Balance.TriumphGray);
        if (chains) { foreach (var m in h.Moods) m.AddFear(Balance.ChainsFear); h.Mood(Color.Red).AddLoyalty(-Balance.ChainsRed); } else h.Mood(Color.Red).AddLoyalty(Balance.BreadRed);
        Show(HappeningKind.Triumph, NewsKind.Politics, $"{NameOf(h)} holds a Triumph {Lore.Where(r.Id)}. Four white horses draw the victor through a rain of red petals, " + (chains ? "and those who lost the city walk behind the chariot in chains." : "and there is bread on every corner."), r.Id, attacker: h.Seat, detail: detail);
    }

    // ---------------------------------------------------------------- the end of the turn

    /// <summary>What the screens and the docks do to the mood of the people, and the thieves of the signal. It comes after the battles, so whoever has lost Phobos no longer makes the rules there.</summary>
    void Mornings()
    {
        var phobos = S.Regions[Lore.Phobos]; if (S.DockMaster != phobos.Owner) { S.DockRule = DockRule.Open; S.DockMaster = -1; }
        foreach (var h in Alive) for (int c = 0; c < h.Moods.Length; c++) h.Moods[c].AddLoyalty(Balance.CrownMood(h, S.DockRule, phobos.Owner == h.Seat, (Color)c, pace));
        foreach (var h in S.Houses) if (h.TriumphAt >= 0 && (S.Regions[h.TriumphAt].Owner != h.Seat || S.Turn >= h.TriumphUntil)) h.TriumphAt = -1;
        Steal();
    }
    /// <summary>Screens that were bought or switched off go back to what they were.</summary>
    void ScreensEnd() { foreach (var h in S.Houses) { if (h.Screens == "" || S.Turn < h.ScreensUntil) continue; if (h.Alive) Tell(h, NewsKind.Info, h.Screens == Balance.Black ? "Your screens are lit again. Everybody pretends that they never went dark." : "Your contract with the channels has ended. They will be themselves again tomorrow.", tale: new("screens end") { Detail = h.Screens }); h.Screens = ""; } }

    /// <summary>Once the Rising is public it sometimes takes the screens of a House for a minute or two.</summary>
    void Steal()
    {
        if (!S.RisingPublic || S.Lesson != null || !rng.Chance(Balance.StealChance(pace)) || Alive.Where(h => Held(h).Any()).ToList() is not { Count: > 0 } all) return;
        var h = rng.Pick(all); if (h.Screens == Balance.Black) return;
        bool cut = h.Screens == Balance.Buy && rng.Chance(Balance.StealCut); string lands = $"every screen in the lands of {NameOf(h)}";
        if (!cut) { foreach (var r in Held(h)) r.Rising = Math.Min(100, r.Rising + Balance.StealRising); h.Mood(Color.Red).AddLoyalty(-Balance.StealRed); }
        Show(HappeningKind.Screens, NewsKind.Rising, cut ? $"A burning helmet appears on {lands}, and is gone after a second. The channels cut the signal." : $"The Rising steals the signal. For two minutes {lands} shows a mine, and the people who never leave it.", attacker: Region.Rebels, defender: h.Seat, success: !cut, detail: "steal");
        if (!cut) Tell(h, NewsKind.Bad, $"The stolen broadcast costs you {Balance.StealRed:0} Red loyalty, and the Rising grows by {Balance.StealRising:0} in all your provinces. Channels that you own would have cut it off sooner.", tale: Own);
    }

    /// <summary>A House that bends the story of the turn gets a part of its setbacks back, unless the true pictures come out. No story helps against what everybody saw: see Infamy.</summary>
    void BendNews()
    {
        foreach (var h in Alive.Where(h => bent.Contains(h.Seat)))
        {
            double fame = shamed.GetValueOrDefault(h.Seat) - infamy.GetValueOrDefault(h.Seat), fear = shaken.GetValueOrDefault(h.Seat);
            if (fame < 1 && fear < 1) { double paid = Balance.PriceOf(h, new Order(OrderKind.Screens) { Key = Balance.Bend }).Influence; h.Influence += paid; Tell(h, NewsKind.Info, $"There was nothing this turn that your writers had to improve. The {paid:0} influence you had set aside for them is yours again.", tale: new("nothing bent")); continue; }
            if (rng.Chance(Balance.BendRisk(h, S.RisingPublic)))
            {
                Shame(h, Balance.BendShame);
                Show(HappeningKind.Screens, NewsKind.Politics, $"The screens of {NameOf(h)} report a quiet day. The true pictures are already on every datapad, and all of the Society is laughing.", attacker: h.Seat, success: false, detail: Balance.Bend); continue;
            }
            fame *= Balance.BendShare; fear *= Balance.BendShare; Honor(h, fame); foreach (var m in h.Moods) m.AddFear(fear); shamed[h.Seat] = shamed.GetValueOrDefault(h.Seat) - fame; if (fear > 0) shaken[h.Seat] -= fear;
            Show(HappeningKind.Screens, NewsKind.Politics, $"On the screens of {NameOf(h)}, " + (S.Happenings.Any(x => x.Kind is HappeningKind.Battle or HappeningKind.IronRain && (x.Success ? x.Defender : x.Attacker) == h.Seat) ? "a lost battle is a planned withdrawal, carried out in perfect order." : "every order of this turn was wise, and most of them were kind."), attacker: h.Seat, detail: Balance.Bend);
            Tell(h, NewsKind.Good, $"People believe your version of this turn. It saves you {fame:0} standing" + (fear >= 1 ? $" and {fear:0} of the fear you live on." : "."), tale: Own);
        }
        bent.Clear();
    }

    // ---------------------------------------------------------------- the docks of Phobos

    void SetDocks(House h, DockRule rule)
    {
        if (S.Regions[Lore.Phobos].Owner != h.Seat) return; S.DockRule = rule; S.DockMaster = h.Seat;
        if (rule == DockRule.Closed) h.Mood(Color.Silver).AddLoyalty(-Balance.ClosedSilver);
        Show(HappeningKind.Docks, NewsKind.Politics, rule switch
        {
            DockRule.Toll => $"{NameOf(h)} puts a toll on the docks of Phobos. Whoever trades on Mars pays.",
            DockRule.Closed => $"{NameOf(h)} closes the docks of Phobos to every other House. No helium-3 leaves Mars without its permission, and all of them have a just cause for war.",
            _ => $"{NameOf(h)} opens the docks of Phobos to everybody who comes in peace.",
        }, Lore.Phobos, attacker: h.Seat, success: rule != DockRule.Closed, detail: rule.ToString().ToLowerInvariant());
    }

    /// <summary>The docks close to everyone who is at war with the master of Phobos, to every other House if that master says so, and to all when the Rising holds them.</summary>
    void Docks()
    {
        var phobos = S.Regions[Lore.Phobos]; int master = phobos.Owner; if (S.DockMaster != master) { S.DockRule = DockRule.Open; S.DockMaster = -1; } bool all = S.DockRule == DockRule.Closed;
        bool Shut(House h) => master == Region.Rebels || master >= 0 && h.Seat != master && (all || h.Relations[master] == Relation.War);
        var changed = Alive.Where(h => h.DocksShut != Shut(h)).ToList(); foreach (var h in changed) h.DocksShut = !h.DocksShut;
        Tale Dock() => new("dock toll") { Event = S.Happenings.FindIndex(x => x.Kind == HappeningKind.Docks) };
        void Say(bool shut, string whom, int seat) => Show(HappeningKind.Docks, NewsKind.War, shut ? $"{Upper(Lore.OwnerName(S, master, phobos.Id))} closes the docks of Phobos to {whom}{(master >= 0 && !all ? ", because they are at war" : "")}." : $"The docks of Phobos are open again to {whom}.", phobos.Id, attacker: master, defender: seat, success: !shut);
        // When the master has just spoken for everybody, nobody needs to hear it again House by House.
        if (master == Region.Rebels && changed.Count > 0) Say(true, "every ship of the Society", -1); else if (!S.Happenings.Any(x => x.Kind == HappeningKind.Docks)) foreach (var h in changed) Say(h.DocksShut, $"the ships of {NameOf(h)}", h.Seat);
        else if (all) foreach (var h in changed) Tell(h, NewsKind.Bad, $"{NameOf(S.Houses[master])} has closed the docks of Phobos to you and everybody else. Your provinces on Mars earn {(1 - Balance.DocksShare) * 100:0}% fewer credits, and helium-3 is hard to sell. You have a just cause for war.", phobos.Id, Dock());
        if (all) foreach (var h in Alive.Where(h => h.Seat != master && h.Relations[master] != Relation.War)) h.Cause[master] = true;
        bool toll = S.DockRule == DockRule.Toll; int paying = toll ? S.Regions.Count(r => Lore.Regions[r.Id].World == World.Mars && r.Owner != master && r.Owner != Region.Rebels && (r.Owner < 0 || !S.Houses[r.Owner].DocksShut)) : 0;
        int Trading(House h) => Held(h).Count(r => Lore.Regions[r.Id].World == World.Mars);
        if (toll) foreach (var h in Alive.Where(h => h.Seat != master && !h.DocksShut && !h.PaysToll && Trading(h) > 0)) Tell(h, NewsKind.Bad, $"{NameOf(S.Houses[master])} takes a toll at the docks of Phobos. It costs you {Balance.TollPrice * Trading(h) * pace:0.#} credits each turn.", phobos.Id, Dock() with { By = master });
        foreach (var h in S.Houses) (h.PaysToll, h.TollFrom, h.SellsAlone) = (toll && h.Seat != master && !h.DocksShut, h.Seat == master ? paying : 0, all && h.Seat == master);
    }

    // ---------------------------------------------------------------- the Praetorian Guard

    /// <summary>While somebody claims the seat, and on the last turns, the Guard and the Senate look for the House they would rather serve. Both sides hear of it before it happens.</summary>
    void Praetorians()
    {
        if (Balance.GuardOf(S) is not { Heir: >= 0 } g) return; var r = S.Regions[Lore.Citadel]; House old = S.Houses[g.Master], heir = S.Houses[g.Heir];
        if (!rng.Chance(g.Chance))
        {
            if (!g.Season) return;
            Tell(old, NewsKind.Bad, $"The Praetorians {Lore.Where(r.Id)} salute you a little late. They respect {NameOf(heir)} more, and they will not wait much longer.", r.Id, new("guard waits") { By = heir.Seat, On = old.Seat });
            Tell(heir, NewsKind.Politics, $"A captain of the Praetorians has asked, very politely, what you would change {Lore.Where(r.Id)}.", r.Id, new("guard waits") { By = heir.Seat }); return;
        }
        int gone = r.Troops / 2; r.Owner = heir.Seat; r.Troops -= gone; r.StrikeEnds = 0; Array.Clear(r.Favor); S.Scepter = heir.Seat; if (gone > 0 && Nearest(old, r.Id) is { } home) home.Troops += gone;
        heir.Cause[old.Seat] = old.Cause[heir.Seat] = true; FearBreaks(old, 2 * Balance.LossFear);
        Show(HappeningKind.Praetorians, NewsKind.Politics, $"The Praetorian Guard turns its back on {NameOf(old)}. Before dawn {Place(r.Id)} opens its gates to {NameOf(heir)}, and the Senate hands them the Dawn Scepter.", r.Id, attacker: heir.Seat, defender: old.Seat);
    }
}
