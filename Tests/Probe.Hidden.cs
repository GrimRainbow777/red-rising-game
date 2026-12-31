using RedRising.Rules;

static partial class Probe
{
    /// <summary>What a House cannot see of its rivals, as tables: one of the Houses and one of the provinces. The guesses in Rules/Belief.cs come from here.</summary>
    public static void Hidden(string folder, int count, int threads, Leaning lean)
    {
        using var a = new StreamWriter(Path.Combine(folder, "houses.csv")); using var b = new StreamWriter(Path.Combine(folder, "lands.csv"));
        a.WriteLine("match,map,houses,turns,turn,land,credits,helium,influence,standing,quota,gold,silver,copper,blue,gray,red,fgold,fsilver,fcopper,fblue,fgray,fred,circle,lancer,wars,legions,income,upkeep,rich"); b.WriteLine("match,map,houses,turns,turn,id,owner,troops,forts,guard,rising,front,foes,land,throne,claiming,favor,near,mean,hidden,rich,public");
        Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = threads }, i =>
        {
            var (map, t, h) = Mix[i % Mix.Length]; var c = Sim.Config((ulong)(8000000 + i), t, h, Difficulty.Harsh, map); c.Seats = [.. c.Seats.Select(x => x with { Human = true })]; var e = new Engine(Engine.NewMatch(c).S, true); var all = new List<Order>[h]; var s = e.S; var ha = new List<string>(); var la = new List<string>(); int next = 1 + i % 3;
            while (!s.Over)
            {
                if (s.Turn == next)
                {
                    next += 3; int[] land = [.. s.Houses.Select(x => s.Regions.Count(r => r.Owner == x.Seat))], legions = [.. s.Houses.Select(x => s.Regions.Where(r => r.Owner == x.Seat).Sum(r => r.Troops))]; var v = PlayerView.Light(s, 0);
                    foreach (var x in s.Houses.Where(x => x.Alive))
                    {
                        var inc = Balance.IncomeOf(x, s.Regions.Where(r => r.Owner == x.Seat).Select(r => (r.Id, r.Mines, r.Markets, r.Troops)), Balance.Pace(c)); int rich = s.Regions.Where(r => r.Owner == x.Seat).Sum(r => Lore.Regions[r.Id].Credits + 3 * r.Markets);
                        ha.Add(FormattableString.Invariant($"{i},{(int)map},{h},{t},{s.Turn},{land[x.Seat]},{x.Credits:0.0},{x.Helium:0.0},{x.Influence:0.0},{x.Standing:0.0},{(int)x.Quota},{string.Join(",", x.Moods.Select(m => $"{m.Loyalty:0}"))},{string.Join(",", x.Moods.Select(m => $"{m.Fear:0}"))},{x.Circle.Average(p => p.Loyalty):0.0},{(x.Lancer == null ? 0 : 1)},{x.Relations.Count(r => r == Relation.War)},{legions[x.Seat]},{inc.Credits:0.0},{inc.Upkeep:0.0},{rich}"));
                    }
                    foreach (var r in s.Regions)
                    {
                        int own = r.Owner; var links = s.Links(r.Id); int front = own < 0 ? 0 : links.Count(l => s.Regions[l].Owner != own), foes = own < 0 ? links.Count(l => s.Regions[l].Owner >= 0) : links.Count(l => s.Regions[l].Owner >= 0 && s.Regions[l].Owner != own && s.Houses[own].Relations[s.Regions[l].Owner] == Relation.War);
                        double favor = own == Region.Minor ? s.Houses.Where(x => links.Any(l => s.Regions[l].Owner == x.Seat)).Select(x => r.Favor[x.Seat]).DefaultIfEmpty(-1).Average() : -1;
                        la.Add(FormattableString.Invariant($"{i},{(int)map},{h},{t},{s.Turn},{r.Id},{own},{r.Troops},{r.Forts},{Lore.Regions[r.Id].Guard},{r.Rising:0.0},{front},{foes},{(own < 0 ? 0 : land[own])},{(r.Id == Lore.Throne(s.Regions.Count) ? 1 : 0)},{(own >= 0 && s.Houses[own].Claiming ? 1 : 0)},{favor:0.0},{(own < 0 ? 0 : links.Count(l => s.Regions[l].Owner >= 0 && s.Regions[l].Owner != own))},{(own < 0 ? 0 : (double)legions[own] / land[own]):0.0},{(v.Regions[r.Id].Troops == null ? 1 : 0)},{Lore.Regions[r.Id].Helium},{(s.RisingPublic ? 1 : 0)}"));
                    }
                }
                for (int k = 0; k < h; k++) all[k] = Ai.Decide(PlayerView.Light(s, k), c.Seed, Difficulty.Harsh, lean); e.Resolve(all);
            }
            lock (a) { foreach (var x in ha) a.WriteLine(x); foreach (var x in la) b.WriteLine(x); }
        });
    }
}
