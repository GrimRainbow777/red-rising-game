#if DEBUG
using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// Commands for pictures of the HC, called by Dev as "hc ..". hc match TURNS HOUSES SEED [buy|black|steal] [Mars|Luna|Core|System] [HOUSE] (a match in which the screens belong to somebody) | hc next|back|right|left|space | hc channel 0..3 | hc story N (of the turn) | hc turn N
/// hc run off|on | hc steal (the Rising breaks in now) | hc reports (all reports, or back) | hc speaker KEY (somebody else tells this story) | hc words HEADLINE | LEAD (other words for this story) | hc open (like the key N, and what it costs) | hc cpu (what the pieces cost this thread, on a busy machine too) | hc list (prints the program) | hc now (which story, and whether it runs) | hc wait (until all pictures have been read) | hc pics FOLDER (pictures that are not part of the game yet, KEY.webp, small/KEY.webp, near/KEY.webp)
/// </summary>
public static class HcTest4Test
{
    public static async Task Run(string[] a, Main main, Func<int, Task> frames)
    {
        var g = main.Screen as GameScreen; HcScreen? s = g?.FindChildren("*", "", true, false).OfType<HcScreen>().FirstOrDefault();
        switch (a[1])
        {
            case "match":
            {
                int turns = int.Parse(a[2]), n = int.Parse(a[3]); var map = a.Skip(5).Select(x => Enum.TryParse<MapSize>(x, out var m) ? m : (MapSize?)null).FirstOrDefault(m => m != null) ?? MapSize.Core; var me = a.Skip(5).Select(x => Enum.TryParse<HouseId>(x, out var h) ? h : (HouseId?)null).FirstOrDefault(h => h != null) ?? HouseId.Augustus;
                var e = Rules.Engine.NewMatch(new MatchConfig { Map = map, Seed = ulong.Parse(a[4]), Turns = Math.Max(40, turns * 2), Seats = [new(me, true), .. Enum.GetValues<HouseId>().Where(h => h != me).Take(n - 1).Select(h => new Seat(h, false))] });
                for (int t = 0; t < turns && !e.S.Over; t++) { if (t == turns - 1 && a.Contains("steal")) e.S.RisingPublic = true; e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)(h.Alive ? Ai.Decide(e.View(h.Seat), e.S.Config.Seed) : []))]); }
                var mine = e.S.Houses[0]; (mine.Credits, mine.Influence) = (300, 120); if (a.Contains("buy") || a.Contains("black")) { mine.Screens = a.Contains("buy") ? Balance.Buy : Balance.Black; mine.ScreensUntil = e.S.Turn + 2; }
                if (a.Contains("steal")) mine.News.Add(new News(e.S.Turn - 1, NewsKind.Rising, "The Rising has stolen the signal. For a whole evening every holoCan in your lands spoke with another voice, and the Rising grew by 6 in 4 provinces.") { Tale = new Tale("screens") { By = Region.Rebels, On = 0, Detail = "steal", Won = true, Open = true } });
                main.Start(new LocalMatch(e)); break;
            }
            // The first match in which such a story is the news of the last turn: hc find KEY TURNS HOUSES [first seed]
            case "find":
            {
                string key = a[2].Replace('_', ' '); int turns = int.Parse(a[3]), n = int.Parse(a[4]);
                for (ulong seed = a.Length > 5 ? ulong.Parse(a[5]) : 1; seed < 400; seed++)
                {
                    var e = Rules.Engine.NewMatch(new MatchConfig { Map = MapSize.Core, Seed = seed, Turns = 60, Seats = [.. Enum.GetValues<HouseId>().Take(n).Select((h, i) => new Seat(h, i == 0))] });
                    for (int t = 0; t < turns && !e.S.Over; t++)
                    {
                        e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)(h.Alive ? Ai.Decide(e.View(h.Seat), e.S.Config.Seed) : []))]); if (t < 3 || Broadcast.Of(e.View(0), Broadcast.Last(e.View(0))).ToList().FindIndex(s => s.Key.StartsWith(key)) is not (>= 0 and var at)) continue;
                        GD.Print($"found {key}: seed {seed}, turn {e.S.Turn}, story {at}"); main.Start(new LocalMatch(e)); return;
                    }
                }
                GD.Print($"no {key}"); break;
            }
            // How often two stories of one turn share a picture, over many matches: hc doubles MATCHES TURNS
            case "doubles":
            {
                int n = int.Parse(a[2]), turns = int.Parse(a[3]), programs = 0, before = 0, after = 0; var left = new Dictionary<string, int>();
                for (int seed = 1; seed <= n; seed++)
                {
                    var e = Rules.Engine.NewMatch(new MatchConfig { Map = seed % 2 == 0 ? MapSize.System : MapSize.Core, Seed = (ulong)seed, Turns = 60, Seats = [.. Enum.GetValues<HouseId>().Take(4).Select((h, i) => new Seat(h, i == 0))] });
                    for (int t = 0; t < turns && !e.S.Over; t++)
                    {
                        e.Resolve([.. e.S.Houses.Select(h => (IReadOnlyList<Order>)(h.Alive ? Ai.Decide(e.View(h.Seat), e.S.Config.Seed) : []))]); var v = e.View(0); var all = Broadcast.Of(v, Broadcast.Last(v)); if (all.Count == 0) continue; programs++; if (all.Select(Footage.Of).Distinct().Count() < all.Count) before++;
                        var now = Hc.Program(v, Broadcast.Last(v)); var twice = now.GroupBy(Footage.Of).Where(g => g.Count() > 1).ToList(); if (twice.Count > 0) after++; foreach (var two in twice) { string k = $"{two.Key} for {string.Join(" + ", two.Select(s => $"{s.Footage}@{s.Region}"))}"; left[k] = left.GetValueOrDefault(k) + 1; }
                    }
                }
                GD.Print($"programs {programs}, with a picture twice: before {before}, now {after}\n", string.Join("\n", left.OrderByDescending(x => x.Value).Take(12).Select(x => $"{x.Value} {x.Key}"))); break;
            }
            case "next": s!.Step4Test(1); break; case "back": s!.Step4Test(-1); break; case "right": s!.Turn4Test(1); break; case "left": s!.Turn4Test(-1); break;
            case "channel": s!.Channel4Test((Channel)int.Parse(a[2])); break; case "story": s!.Story4Test(int.Parse(a[2])); break; case "turn": s!.Day4Test(int.Parse(a[2])); break; case "run": s!.Run4Test(a[2] == "on"); break; case "steal": s!.Steal4Test(); break; case "reports": s!.Reports4Test(); break; case "speaker": s!.Speaker4Test(a[2]); break; case "words": { var w = string.Join(" ", a.Skip(2)).Split(" | "); s!.Words4Test(w[0], w[1]); break; } case "open": { double t = HcScreen.At(); g!.Toggle(new NewsWindow()); double own = HcScreen.At() - t; string after = ""; for (int i = 0; i < 6; i++) { t = HcScreen.At(); await frames(1); after += $" {HcScreen.At() - t:0.0}"; } GD.Print($"open {own:0.0} ms, frames after it{after}"); break; } case "cpu": GD.Print(s!.Cpu4Test()); break;
            case "pics": foreach (var f in System.IO.Directory.GetFiles(a[2], "*.*", System.IO.SearchOption.AllDirectories).Where(f => f.EndsWith("webp") || f.EndsWith("jpg") || f.EndsWith("png"))) { var i = Image.LoadFromFile(f); i.GenerateMipmaps(); Footage.Put4Test(System.IO.Path.ChangeExtension(System.IO.Path.GetRelativePath(a[2], f), null).Replace('\\', '/'), ImageTexture.CreateFromImage(i)); } break;
            case "list": GD.Print(s!.List4Test()); break; case "now": GD.Print(s?.Now4Test() ?? "the HC is closed"); break;
            case "wait": for (int i = 0; i < 400 && !s!.Ready4Test; i++) { await frames(1); System.Threading.Thread.Sleep(10); } GD.Print($"ready {s!.Ready4Test}"); break;
        }
    }
}
#endif
