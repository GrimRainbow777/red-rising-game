using System.Text.RegularExpressions;
using RedRising.Rules;

/// <summary>Tests of the HC: every line of news becomes a story, the stories do not repeat themselves, and nobody hears a secret.</summary>
static class BroadcastTests
{
    static readonly HashSet<string> pictures = ["place", "battle", "rain", "uprising", "strike", "raid", "massacre", "duel", "triumph", "senate", "throne", "docks", "fleet", "boarding", "mutiny", "gala", "mine", "mine_1", "plague", "base", "refuge", "ice", "pirate", "black", "gallows", "market", "terraform", "address", "circuit", "drama", "praetorians", "guest", "oath", "kneel", "treaty", "bribe", "reform", "legions", "relief", "ceremony", "advert", "weather", "ships", "ash", "place_22", "place_33", "docks_1", "senate_1"];
    static readonly Channel[] channels = Enum.GetValues<Channel>();
    static void Must(bool ok, string what) { if (!ok) throw new Exception(what); }

    /// <summary>Plays a match in which half of the Houses do whatever comes into their heads, so that rare things happen, and shows every view of every turn.</summary>
    static void Play(ulong seed, Action<Engine, PlayerView> each)
    {
        var (map, turns, houses) = (seed % 6) switch { 0 => (MapSize.Mars, 40, 4), 1 => (MapSize.Luna, 40, 3), 2 => (MapSize.System, 80, 6), 3 => (MapSize.Core, 60, 5), 4 => (MapSize.Mars, 20, 2), _ => (MapSize.System, 60, 4) };
        var e = Engine.NewMatch(Sim.Config(seed, turns, houses, map: map, home: seed % 2 == 0)); void Show() { foreach (var h in e.S.Houses.Where(h => h.Alive || e.S.Over)) each(e, e.View(h.Seat)); }
        Show();
        while (!e.S.Over) { e.Resolve(e.S.Houses.Select(h => (IReadOnlyList<Order>)((h.Seat + (int)seed) % 2 == 0 && seed % 3 > 0 ? Players.Decide(Player.Random, e.View(h.Seat), seed) : Ai.Decide(e.View(h.Seat), seed))).ToList()); Show(); }
    }
    /// <summary>The Houses that the map shows as the two sides of an event, also where the sentence names only one of them.</summary>
    static IEnumerable<string> Seen(PlayerView v, string facts) => v.Happenings.Where(h => facts.Contains(h.Text)).SelectMany(h => new[] { h.Attacker, h.Defender }).Where(s => s >= 0).Select(s => "House " + Lore.Of(s == v.Seat ? v.Me.Id : v.Rival(s)!.Id).Name);
    static void Many(int matches, Action<Engine, PlayerView> each) => Parallel.For(1, matches + 1, Sim.Threads, i => Play((ulong)i, each));

    static void Sound(Story s)
    {
        string all = $"{s.Headline} / {s.Lead}"; Must(s.Headline.Length is > 2 and <= Broadcast.LongestHeadline, $"headline of {s.Headline.Length}: {all}"); Must(s.Lead.Length is > 20 and <= Broadcast.LongestLead, $"lead of {s.Lead.Length}: {all}"); Must(s.Facts.Trim() != "", "no facts: " + all);
        Must(!all.Contains('{') && !all.Contains('}') && !all.Contains("  ") && !all.Contains(" ."), "not filled: " + all); Must(char.IsUpper(s.Headline[0]) || char.IsDigit(s.Headline[0]), "small letter: " + all); Must(!Regex.IsMatch(all, @"[;—–]| - |\bthe the\b|House (the|House)\b|(?<!\b(at|of|on|in|from|to|for|over) the (\w+ )?\w*)(Docks|yards|Americas|clans)( of the ice)? (still |now |never |only )?(is|has|was|does|holds|keeps|rules|belongs)\b|[.?!] [a-z]"), "bad writing: " + all);
        Must(pictures.Contains(s.Footage), "no such picture: " + s.Footage); Must(s.Footage != "place" || s.Region >= 0, "a picture of nowhere: " + all); Must(s.Speaker == "" ? s.Footage == "black" : Broadcast.Cast.Any(c => c.Key == s.Speaker), "nobody speaks: " + all);
    }

    public static void Run(Action<string, Func<bool>> check)
    {
        check("The lines of the HC are well written, short enough, and use only pictures and people that exist", () =>
        {
            foreach (var x in Broadcast.Script)
            {
                string all = $"[{x.Key}] {x.Headline} | {x.Lead}"; Must(!Regex.IsMatch(all, @"[;—–]| - |  "), "bad writing: " + all); Must(pictures.Contains(x.Footage), "no such picture: " + x.Footage); foreach (var w in x.Speaker.Split(',')) Must(Broadcast.Who(w).Key == w, "who is " + w);
                // With names of usual length every line has to fit.
                string Usual(string s) => Regex.Replace(s, @"\{(\w+)\}", m => m.Groups[1].Value switch { "A" or "D" or "Me" or "Fav" => "House Bellona", "a" or "d" or "me" or "fav" => "Bellona", "P" or "F" => "Elysium", "at" => "in Elysium", "Who" or "Whom" => "Corvin au Bellona", "who" or "whom" => "Corvin", "Seat" => "the Sovereign's seat", "Crown" => "the Morning Throne", "N" => "12", "W" => "Mars", "on" => "on Mars", "B" or "E" or "Mine" => "the crescent", _ => throw new Exception("no slot " + m.Value) });
                Must(Usual(x.Headline).Length <= Broadcast.LongestHeadline, $"headline of {Usual(x.Headline).Length}: {all}"); Must(Usual(x.Lead).Length <= Broadcast.LongestLead, $"lead of {Usual(x.Lead).Length}: {all}");
            }
            // The masked voice belongs to the Rising. It only speaks where the signal is stolen or the Rising says something itself.
            foreach (var x in Broadcast.Script) Must(!x.Speaker.Contains("helm") || x.When.Contains("stolen") || x.Key is "screens steal" or "public" or "end rising", $"the helm speaks for the Society: [{x.Key}] {x.Headline}");
            var twice = Broadcast.Script.GroupBy(x => x.Lead).FirstOrDefault(g => g.Count() > 1); Must(twice == null, "written twice: " + twice?.Key); return true;
        });
        check("Every line of news is in exactly one story, every story is sound, and no headline comes back within 6 turns", () =>
        {
            Many(36, (e, v) =>
            {
                var turns = Enumerable.Range(0, v.Turn + 2).Select(t => Broadcast.Of(v, t)).ToList(); int last = Broadcast.Last(v); Must(turns[last].Count > 0 || v.Me.News.All(n => n.Turn < last), "an empty turn");
                foreach (var n in v.Me.News)
                {
                    Must(n.Tale != null, "no tale: " + n.Text); var at = turns[Math.Clamp(n.Turn, 1, last)]; int found = at.Count(s => s.Facts.Contains(n.Text)), told = v.Me.News.Count(x => x.Turn == n.Turn && x.Text.Contains(n.Text)); Must(found >= 1 && found <= told, $"{found} stories with: {n.Text}");
                }
                Must(turns.Sum(t => t.Count) <= v.Me.News.Count, "more stories than news");
                for (int t = 0; t < turns.Count; t++)
                {
                    foreach (var s in turns[t]) { Sound(s); Must(!Regex.IsMatch($"{s.Headline} / {s.Lead}", "[Aa] minor House"), "who is that: " + s.Headline); Must(s.Turn == t && s.Weight is > 0 and <= 100, "weight"); Must(!s.Key.StartsWith("old"), "no words for: " + s.Facts); } Must(turns[t].SequenceEqual(turns[t].OrderByDescending(s => s.Weight)), "the heaviest comes first");
                    var near = turns.Skip(Math.Max(0, t - Broadcast.Memory)).Take(Math.Min(t, Broadcast.Memory) + 1).SelectMany(x => x).GroupBy(s => s.Headline).FirstOrDefault(g => g.Count() > 1); Must(near == null, "twice: " + near?.Key);
                }
            });
            return true;
        });
        check("Every line of the HC has its moment, and it is well written with every name and in every place", () =>
        {
            var silent = Broadcast.Script.Select(x => (x.Key, Lead: new Regex("^" + Regex.Replace(Regex.Escape(x.Lead), @"\\\{\w+}", ".+") + "$"), x.Headline)).ToList();
            var bad = new HashSet<string>(); var rng = new Rng(7); const int Eagle = 99; (int, int)[] sides = [(0, 1), (1, 0), (1, 2), (2, 1), (2, Region.Minor), (0, 0), (0, Region.Minor), (1, Region.Minor), (0, Region.Rebels), (1, Region.Rebels), (Region.Rebels, 0), (Region.Rebels, 1), (Region.Minor, 0), (Region.Minor, 1), (Eagle, 1), (1, Eagle)];
            foreach (var map in new[] { MapSize.System, MapSize.Mars }) foreach (int state in Enumerable.Range(0, 5))
            {
                var e = Engine.NewMatch(Sim.Config(5, 60, map == MapSize.Mars ? 4 : 6, map: map)); var s = e.S; s.Turn = 20; s.RisingPublic = state % 2 == 1; foreach (var h in s.Houses) h.Standing = 20 + 10 * h.Seat; s.Houses[0].Standing = state is 0 or 3 ? 90 : 25; s.Houses[1].Standing = state == 1 ? 90 : 50; s.Houses[2].Standing = 25; int eagle = s.Houses.FindIndex(h => h.Id == HouseId.Bellona); if (state == 2) (s.Houses[0].Screens, s.Houses[0].ScreensUntil) = (Balance.Buy, 30);
                foreach (var key in Broadcast.Script.Select(x => x.Key).Distinct())
                {
                    var words = key.Replace(" failed", "").Split(' '); int head = key.StartsWith("screens end") ? 2 : words[0] is "uprising" or "duel" or "hostage" or "betrayal" or "triumph" or "reform" or "truth" or "docks" or "screens" or "base" or "mines" or "rumor" or "end" or "choice" or "fleet" || key.StartsWith("cruelty ") && key != "cruelty over" ? 1 : words.Length;
                    var details = key switch { "wardeclared" => ["", "broken", "both", "claim", "cause", "greed", "league", "word"], "claimed" or "appoint" => ["", "imperator", "politico", "heir"], "war band" => ["", "free"], _ when words[0] == "fleet" => [string.Join(' ', words[head..]), string.Join(' ', words[head..]) + " ship"], _ when words[0] == "base" => [words[1], words[1] + " city"], _ => new[] { string.Join(' ', words[head..]) } };
                    int[] places = key is "claimed" or "wardeclared" or "truce" or "duel refused" ? [-1] : key.StartsWith("docks") ? [Lore.Phobos] : [Lore.Lykos, Lore.Phobos, Lore.Agea, Lore.SouthernIce, Lore.Citadel, Lore.VenusYards, Lore.Americas, Lore.Ceres];
                    for (int i = 0; i < (key.StartsWith("battle") || key.StartsWith("ironrain") || key is "joined" or "wardeclared" ? 900 : words[0] is "duel" or "fleet" ? 300 : 100); i++)
                    {
                        T Any<T>(T[] of) => of[rng.Int(of.Length)]; int region = Any(places); if (region >= s.Regions.Count) continue; var (by, on) = Any(sides); if (by == Eagle) by = eagle; if (on == Eagle) on = eagle; bool names = words[0] is "duel" or "hostage" or "betrayal" or "oath" or "guest" or "appoint" or "bribe" or "bribed" or "lancer", choice = words[0] == "choice";
                        var tale = new Tale(string.Join(' ', words[..head])) { By = by, On = on, Won = !key.EndsWith(" failed"), Detail = Any(details), From = Any([-1, Lore.Agea]), Who = names ? "Corvin au Bellona" : "", Whom = names && (i % 3 > 0 || words[0] != "appoint") ? "Sabina au Telemanus" : "", Open = !choice && i % 4 > 0, Sum = choice ? i % 5 % 4 : Any([0, 2, 12, 400]) };
                        var news = s.Houses[0].News; news.Clear(); news.Add(new(s.Turn - 1, NewsKind.Info, "It happened.", region) { Tale = tale, Nth = i }); if (state > 2) news.Add(new(s.Turn - 1, NewsKind.Info, "The screens.", -1) { Tale = new("screens") { Detail = state == 3 ? Balance.Bend : "steal", By = state == 3 ? 0 : Region.Rebels, On = state == 3 ? -1 : 0, Open = true } });
                        var story = Broadcast.Of(e.View(0), s.Turn - 1).First(x => x.Facts == "It happened."); Must(story.Key == key, $"{story.Key} instead of {key}"); try { Sound(story); } catch (Exception x) { bad.Add($"[{key}] {x.Message}"); } silent.RemoveAll(x => x.Key == key && x.Lead.IsMatch(story.Lead));
                    }
                }
            }
            Must(bad.Count == 0, $"{bad.Count} bad lines: " + string.Join("\n", bad.Take(60)));
            Must(silent.Count == 0, $"{silent.Count} lines are never said: " + string.Join(" / ", silent.Select(x => $"[{x.Key}] {x.Headline}"))); return true;
        });
        check("The HC tells no secret: a House is only named where the news names it, and open lines were told to everybody", () =>
        {
            Many(24, (e, v) =>
            {
                string best = "House " + Lore.Of(v.Rivals.Where(r => r.Alive).Select(r => (r.Id, r.Standing)).Append((v.Me.Id, v.Me.Standing)).MaxBy(x => x.Item2).Item1).Name, mine = "House " + Lore.Of(v.Me.Id).Name;
                foreach (var s in Broadcast.Of(v, Broadcast.Last(v))) foreach (Match m in Regex.Matches($"{s.Headline} / {s.Lead}", @"House [A-Z]\w+")) Must(s.Facts.Contains(m.Value[6..]) || m.Value == mine || m.Value == best || Seen(v, s.Facts).Contains(m.Value) || s.Region >= 0 && Lore.Holder(s.Region) == m.Value || s.Key == "bribe", // The House chose the lancer, so it knows where the lancer serves.
                        $"{m.Value} is not in the news: {s.Headline} / {s.Lead} / {s.Facts}");
                foreach (var n in v.Me.News.Where(n => n.Turn == Broadcast.Last(v)))
                {
                    if (n.Tale!.Open) Must(e.S.Houses.All(h => h.News.Any(x => x.Turn == n.Turn && x.Text == n.Text)), "not everybody was told: " + n.Text);
                    var facts = string.Join(' ', v.Me.News.Where(x => x == n || n.Tale.Event >= 0 && x.Turn == n.Turn && x.Tale!.Event == n.Tale.Event).Select(x => x.Text)); foreach (int seat in new[] { n.Tale.By, n.Tale.On }) if (seat >= 0 && seat != v.Seat) Must(facts.Contains(Lore.Of(e.S.Houses[seat].Id).Name) || n.Tale.Tag == "bribe" || Seen(v, facts).Contains("House " + Lore.Of(e.S.Houses[seat].Id).Name), $"the tale names House {e.S.Houses[seat].Id}, the news does not: {n.Text}");
                    foreach (string who in new[] { n.Tale.Who, n.Tale.Whom }) Must(who == "" || facts.Contains(who), $"the tale names {who}: {n.Text}");
                }
            });
            return true;
        });
        check("Quiet turns have enough to show, and the ticker and the city screens always have something to say", () =>
        {
            Many(12, (e, v) =>
            {
                int t = Broadcast.Last(v); foreach (var c in channels) { var some = Broadcast.Fillers(v, t, c); Must(some.Count > 0, "nothing on " + c); foreach (var s in some) Sound(s); }
                var line = Broadcast.Ticker(v, t); Must(line.Count >= 3 && line.All(x => x.Length is > 3 and < 90 && !x.Contains('{') && !char.IsLower(x[0])) && line.Distinct().Count() == line.Count, "ticker: " + string.Join(" / ", line));
                foreach (var r in v.Regions.Where(r => (r.Id + v.Turn) % 5 == 0)) { var big = Broadcast.Headlines(v, r.Id); Must(big.Length >= 3 && big.All(x => x.Length is > 3 and < 60 && !x.Contains('{')), $"{Lore.Regions[r.Id].Name}: " + string.Join(" / ", big));
                    // The stories behind them: only what everybody has heard, and plainly told where the Rising owns the screens.
                    var told = Broadcast.Streets(v, r.Id); Must(told.Count <= 6 && (Broadcast.ScreensAt(v, r.Id) != Signal.Black || told.Count == 0) && told.All(s => (s.Channel != Channel.Net || Broadcast.ScreensAt(v, r.Id) == Signal.Stolen) && s.Headline.Length is > 3 and < 80 && !s.Headline.Contains('{') && v.Me.News.Where(n => n.Tale is not { Open: true }).All(n => !s.Facts.Contains(n.Text) || v.Me.News.Any(o => o.Tale is { Open: true } && o.Text == n.Text))), $"{Lore.Regions[r.Id].Name} shows: " + string.Join(" / ", told.Select(s => s.Headline))); }
            });
            foreach (var c in channels) foreach (bool empire in new[] { false, true })
            {
                var v = Engine.NewMatch(Sim.Config(5, map: empire ? MapSize.System : MapSize.Mars)).View(0); var last = new Dictionary<string, int>(); for (int t = 1; t < 60; t++) foreach (var s in Broadcast.Fillers(v, t, c)) { if (last.TryGetValue(s.Lead, out int before)) Must(t - before >= Broadcast.Memory, $"{c}: {s.Headline} after {t - before} turns"); last[s.Lead] = t; }
            }
            return true;
        });
        check("Bought screens flatter, bent stories lie, black screens show nothing, and a stolen signal speaks for itself", () =>
        {
            var e = Engine.NewMatch(new() { Seed = 5, Turns = 40, Seats = [new(HouseId.Augustus, true), new(HouseId.Bellona, true)] }); var (s, me, foe) = (e.S, e.S.Houses[0], e.S.Houses[1]); foreach (var h in s.Houses) { h.Credits = h.Helium = h.Influence = 900; h.Standing = 60; foreach (var m in h.Moods) (m.Loyalty, m.Fear) = (80, 20); }
            void Turn(params Order[] mine) { foreach (var r in s.Regions) r.Rising = 0; foreach (var h in s.Houses) h.Decisions.Clear(); e.Resolve([mine, []]); } Signal Now() => Broadcast.SignalOf(e.View(0)); Order Screens(string key) => new(OrderKind.Screens) { Key = key };
            Turn(); Must(Now() == Signal.Clear, "clear"); Turn(Screens(Balance.Buy)); Must(Now() == Signal.Bought && Broadcast.SignalOf(e.View(1)) == Signal.Clear, "bought"); var bought = Broadcast.Of(e.View(0), s.Turn - 1).Single(x => x.Key == "screens buy"); var seen = Broadcast.Of(e.View(1), s.Turn - 1).Single(x => x.Key == "screens buy"); Must(bought.Headline != seen.Headline && bought.Facts == seen.Facts, "both see the same");
            for (int i = 1; i < Balance.BoughtTurns; i++) { Must(Now() == Signal.Bought, "still bought"); Turn(); } Must(Now() == Signal.Clear && Broadcast.Of(e.View(0), s.Turn - 1).Any(x => x.Key == "screens end buy"), "free again");
            Turn(Screens(Balance.Black)); Must(Now() == Signal.Black, "black"); foreach (var x in Broadcast.Of(e.View(0), s.Turn - 1)) Must(x.Footage == "black" && x.Speaker == "" && x.Facts != "", "a picture on a black screen"); Must(Broadcast.Fillers(e.View(0), s.Turn - 1, Channel.Net) is [{ Footage: "black" }], "a program on a black screen");
            for (int i = 1; i < Balance.BlackTurns; i++) { Must(Now() == Signal.Black, "still black"); Turn(); } Must(Now() == Signal.Clear, "lit again"); Must(Broadcast.Of(e.View(0), s.Turn - 2).All(x => x.Footage == "black"), "the past was black and stays so");
            // Nobody can order a theft, so the turns are played until it happens.
            s.RisingPublic = true; for (int i = 0; i < 400 && Now() != Signal.Stolen; i++) { s.Turn = 20; foreach (var h in s.Houses) h.News.Clear(); Turn(); } var theft = Broadcast.Of(e.View(0), s.Turn - 1).Single(x => x.Key == "screens steal"); return theft is { Speaker: "helm", Channel: Channel.Net, Yours: true } ? true : throw new Exception($"{theft}");
        });
        check("Matches of version 0.5 can still be read, and their news has a place on the HC", () =>
        {
            Many(6, (e, v) =>
            {
                if (v.Turn % 9 != 0 || v.Seat > 0) return; string json = Save.Write(e.S), old = Regex.Replace(json, @",""Tale"":\{[^}]*\}|,""Nth"":\d+|,""Standing"":\[[^\]]*\]", ""); Must(old.Length < json.Length && !old.Contains("Tale"), "nothing was taken out"); var view = new Engine(Save.Read(old)).View(0);
                Must(new Engine(Save.Read(json)).View(0) is var same && Broadcast.Of(same, Broadcast.Last(same)).SequenceEqual(Broadcast.Of(v, Broadcast.Last(v))), "a save changes the program");
                foreach (var n in view.Me.News) Must(Broadcast.Of(view, Math.Clamp(n.Turn, 1, Broadcast.Last(view))).Any(s => s.Facts.Contains(n.Text)), "lost: " + n.Text); foreach (var s in Broadcast.Of(view, Broadcast.Last(view))) Sound(s);
            });
            return true;
        });
    }

    /// <summary>Every evening of one match as the player of a House sees it, and at the end what came too often.</summary>
    public static void Watch(string[] a)
    {
        var me = Enum.Parse<HouseId>(a[4]); int turns = int.Parse(a[1]), houses = int.Parse(a[2]); ulong seed = ulong.Parse(a[3]); bool leads = a.Contains("leads"), quiet = a.Contains("sums"); var first = new Dictionary<int, string[]>(); int changed = 0, kept = 0; var all = new List<(int Turn, int Place, Story S)>();
        var e = Engine.NewMatch(new MatchConfig { Map = Enum.Parse<MapSize>(a[0]), Seed = seed, Turns = turns, Seats = [new(me, true), .. Enum.GetValues<HouseId>().Where(h => h != me).Take(houses - 1).Select(h => new Seat(h, false))] });
        void Evening()
        {
            var v = e.View(0); int t = Broadcast.Last(v); var some = Broadcast.Evening(v, t); all.AddRange(some.Select((s, i) => (t, i, s)));
            // An old evening has to look tomorrow as it looks today.
            for (int d = Math.Max(1, t - 11); d <= t; d++) { string[] now = [.. Broadcast.Of(v, d).Select(s => s.Headline)]; if (!first.TryAdd(d, now) && d > 1) foreach (var h in first[d].Except(now)) { changed++; if (leads) Console.WriteLine($"   turn {d} said {h}"); } kept += now.Length; }
            if (quiet) return; Console.WriteLine($"== Turn {t}, {Broadcast.SignalOf(v)}, {some.Count(s => s.Key != "filler")} news");
            foreach (var s in some) Console.WriteLine($"{s.Channel.ToString()[0]} {s.Weight}{(s.Yours ? "*" : "")} {s.Speaker} [{s.Key}] {s.Headline} ({s.Plain}){(leads ? $"\n     {s.Lead}\n     = {s.Facts}" : "")}");
        }
        Evening(); while (!e.S.Over && e.S.Houses[0].Alive) { e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)(h.Alive ? Ai.Decide(e.View(h.Seat), seed) : []))]); Evening(); }
        string Top<T>(IEnumerable<T> x, int n = 14) => string.Join(", ", x.GroupBy(y => y).OrderByDescending(g => g.Count()).Take(n).Select(g => $"{g.Key} {g.Count()}"));
        var tops = all.Where(x => x.Place == 0).Select(x => x.S).ToList(); Console.WriteLine($"\nOVER {e.S.Over} on turn {e.S.Turn}. First stories by channel: {Top(tops.Select(s => s.Channel))}. By speaker: {Top(tops.Select(s => s.Speaker))}. By key: {Top(tops.Select(s => s.Key), 30)}\nAll by channel: {Top(all.Select(x => x.S.Channel))}. By speaker: {Top(all.Select(x => x.S.Speaker))}\nNews by key: {Top(all.Where(x => x.S.Key != "filler").Select(x => x.S.Key), 40)}\nStories a turn: {all.GroupBy(x => x.Turn).Average(g => g.Count(x => x.S.Key != "filler")):0.0}. Old headlines that have changed: {changed} of {kept}\nHeadlines twice: {Top(all.Where(x => all.Count(y => y.S.Headline == x.S.Headline) > 1).Select(x => x.S.Headline), 30)}\nLeads twice: {Top(all.Where(x => all.Count(y => y.S.Lead == x.S.Lead) > 1).Select(x => x.S.Lead[..Math.Min(50, x.S.Lead.Length)]), 30)}");
    }

    /// <summary>Stories from random matches, to be read by a person.</summary>
    public static void Print(int n, string kind)
    {
        if (kind == "cost")
        {
            double most = 0, sum = 0; int views = 0; var clock = new System.Diagnostics.Stopwatch(); Play(2, (e, v) => { clock.Restart(); Broadcast.Of(v, Broadcast.Last(v)); Broadcast.Ticker(v, Broadcast.Last(v)); Broadcast.Headlines(v, 0); double ms = clock.Elapsed.TotalMilliseconds; if (v.Turn == 40 && v.Seat == e.S.Houses.First(h => h.Alive).Seat) Console.WriteLine($"A save on turn 40: {Save.Write(e.S).Length / 1024} KB, {Regex.Replace(Save.Write(e.S), @",""Tale"":\{[^}]*\}|,""Nth"":\d+|,""Standing"":\[[^\]]*\]", "").Length / 1024} KB without what the HC needs"); if (v.Turn > 3) { most = Math.Max(most, ms); sum += ms; views++; } });
            Console.WriteLine($"All programs, the ticker and one city: {sum / views:0.00} ms for a view, at most {most:0.0} ms"); return;
        }
        if (kind is "ticker" or "city" or "filler")
        {
            var some = new List<string>(); Many(12, (e, v) => { if ((v.Turn * 7 + v.Seat * 3 + (int)(e.S.Config.Seed % 11)) % 40 != 0) return; int r = v.Mine.FirstOrDefault()?.Id ?? 0, other = v.Regions.FirstOrDefault(r => r.Owner == Region.Rebels)?.Id ?? v.Regions.FirstOrDefault(r => r.Owner >= 0 && r.Owner != v.Seat)?.Id ?? 0; var text = kind == "ticker" ? $"{Lore.Of(v.Me.Id).Name}, turn {v.Turn}:\n  " + string.Join("\n  ", Broadcast.Ticker(v, Broadcast.Last(v))) : kind == "city" ? string.Join("\n", new[] { r, other }.Select(x => $"{Lore.Regions[x].Name} under {Lore.OwnerName(e.S, v.Regions[x].Owner, x)}:\n  " + string.Join("\n  ", Broadcast.Headlines(v, x)))) : string.Join("\n", channels.SelectMany(c => Broadcast.Fillers(v, v.Turn, c)).Select(s => $"[{s.Channel}, {s.Footage}, {s.Speaker}] {s.Headline}\n  {s.Lead}\n  Politico: {s.Facts}")); lock (some) some.Add(text); });
            var dice = new Rng((ulong)Environment.TickCount64); dice.Shuffle(some); foreach (var x in some.Take(n)) Console.WriteLine(x + "\n"); return;
        }
        var all = new List<(PlayerView V, Story S)>(); Many(kind == "" ? 12 : 36, (_, v) => { var some = Broadcast.Of(v, Broadcast.Last(v)); lock (all) all.AddRange(some.Where(s => kind == "" || s.Key.StartsWith(kind)).Select(s => (v, s))); });
        if (kind == "")
        {
            var used = all.GroupBy(x => x.S.Key).OrderByDescending(g => g.Count()).ToList(); Console.WriteLine($"{all.Count} stories. By kind: {string.Join(", ", used.Select(g => $"{g.Key} {g.Count()}"))}");
            Console.WriteLine($"Never seen: {string.Join(", ", Broadcast.Script.Select(x => x.Key).Distinct().Except(used.Select(g => g.Key)))}"); var plain = all.Where(x => x.S.Footage != "black" && (x.S.Headline == x.S.Plain || x.S.Headline.EndsWith(": " + x.S.Plain))).ToList();
            var often = all.GroupBy(x => (x.S.Key, Regex.Replace(x.S.Lead, @"\b(the |au |House )?[A-Z][\w']*|\d+", "").Replace(" ", ""))).OrderByDescending(g => g.Count()).Take(45).Select(g => $"{g.Count() / (double)all.Select(x => (x.V.Salt, x.V.Seat)).Distinct().Count():0.0} {g.Key.Key}: {g.First().S.Lead[..30]}");
            Console.WriteLine($"Without a line of their own: {plain.Count}: {string.Join(", ", plain.GroupBy(x => x.S.Key).OrderByDescending(g => g.Count()).Take(12).Select(g => $"{g.Key} {g.Count()}"))}\nSeen most often by one House in one match: {string.Join(" / ", often)}\nPer turn and House: {all.GroupBy(x => x.V).Average(g => g.Count()):0.0}, at most {all.GroupBy(x => x.V).Max(g => g.Count())}\n");
        }
        all = [.. all.OrderBy(x => x.S.Headline, StringComparer.Ordinal).ThenBy(x => x.S.Turn).ThenBy(x => x.V.Me.Id)]; var rng = new Rng((ulong)Environment.TickCount64); rng.Shuffle(all);
        foreach (var (v, s) in all.Take(n)) Console.WriteLine($"[{s.Channel}, {s.Footage}, {s.Speaker}, {s.Weight}{(s.Yours ? ", yours" : "")}] {Lore.Of(v.Me.Id).Name}, turn {s.Turn}, {Broadcast.SignalOf(v)}\n  {s.Headline.ToUpperInvariant()}\n  {s.Lead}\n  Politico: {s.Facts}\n");
    }
}
