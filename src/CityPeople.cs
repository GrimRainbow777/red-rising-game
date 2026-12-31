using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Fills a city with people, traffic, ships, smoke and lamps. Runs on the thread that makes the plan.</summary>
public sealed partial class CityPeople(CityPlan plan, CityLife life)
{
    readonly Random rng = new(plan.Root * 97 + 5); readonly CityLook look = plan.Look;
    float Rand(float a = 0, float b = 1) => a + (float)rng.NextDouble() * (b - a);
    T Pick<T>(IReadOnlyList<T> l) => l[rng.Next(l.Count)];
    static Vector2 Side(Vector2 d) => new(-d.Y, d.X);
    Vector3 Ground(Vector3 p) => Math.Max(plan.Y(new(p.X, p.Z)), plan.Water - .3f) + .04f is var y && Math.Abs(y - p.Y) < 9 ? p with { Y = y } : p;
    /// <summary>The way around a block makes a bow around a house that stands in it, and keeps out of the water.</summary>
    bool Wet(Vector3 p) => look.Fluid != default && p.Y < plan.Water + .1f && plan.Y(new(p.X, p.Z)) < plan.Water - .1f && !plan.Kind.Drained(new(p.X, p.Z));
    Vector3 Clear(Vector3 p, Vector2 mid) { bool wet = Wet(p); if (!wet && !Walled(p)) return Ground(p); var o = (new Vector2(p.X, p.Z) - mid).Normalized(); foreach (float off in wet ? new[] { -3f, -6, -10, -15, -22, -30 } : [2.5f, 5, 8, 12, -3, -6, 17]) if (Ground(p + new Vector3(o.X, 0, o.Y) * off) is var q && Math.Abs(q.Y - p.Y) < (wet ? 8 : 3) && !Walled(q) && !Wet(q)) return q; return Ground(p); }
    Vector3 On(Vector2 p, float up = .04f) => plan.At(p) + new Vector3(0, up, 0);

    /// <summary>Who walks in one kind of place. Golds are few and live high, Reds are many and live low.</summary>
    sealed record Folks(Zone Zone, string[] Who);
    static readonly string[] High = "Gold Gold Gold Silver Silver White Copper Violet Pink Pink Pink Brown Brown Obsidian Gray".Split(' '), Middle = "Copper Copper Copper Silver Green Green Blue Blue Yellow Yellow Orange Violet White Brown Brown Gray Pink Child".Split(' '), Low = "Red Red Red Red Red Orange Orange Brown Brown Child Child Gray".Split(' '),
        Yards = "Red Red Red Orange Orange Orange Brown Gray".Split(' '), Port = "Orange Orange Orange Orange Red Red Brown Blue Copper Gray".Split(' '), Pit = "Red Red Red Red Red Orange Gray".Split(' '), Drill = "Gray Gray Gray Gray Gold Obsidian Brown".Split(' '), Court = "Gold Gold Gold Gold White White Pink Pink Brown Gray Gray Obsidian Copper".Split(' ');
    /// <summary>Down in the mines nobody lives but the clans and their guards, whatever a place is called.</summary>
    static readonly string[] Clans = "Red Red Red Red Red Red Red Red Child Child Orange Brown Gray".Split(' ');
    /// <summary>Nor does anybody else live in the southern ice, except around the ships of the Society.</summary>
    static readonly string[] Tribe = ["Obsidian"];
    Folks Folk(Zone z) => plan.Region == Lore.SouthernIce && z is not (Zone.Port or Zone.Barracks or Zone.Mine) ? new(Zone.Low, Tribe) : look.Under ? new(z is Zone.Mine or Zone.Works or Zone.Port ? Zone.Mine : Zone.Low, z is Zone.Mine or Zone.Works or Zone.Port ? Pit : Clans) : new(z, z switch { Zone.High => High, Zone.Palace => Court, Zone.Low or Zone.Fields => Low, Zone.Works => Yards, Zone.Mine => Pit, Zone.Port => Port, Zone.Barracks => Drill, Zone.Plaza => [.. Middle, .. High], _ => Middle });
    /// <summary>The figure and the clothes of somebody of a Color, as they are seen in a zone of this province.</summary>
    public Dressed Dress(string color, Zone zone) => Wardrobe.Of(color, zone, rng.Next(1 << 24), plan.Region);
    public Dressed Dress(string color) => Dress(color, plan.Region == Lore.Lykos ? Zone.Mine : color is "Gold" ? Zone.High : Zone.Low);
    string dressed = ""; Dressed Dress(Folks f) { string who = dressed = Pick(f.Who); return Dress(who, look.Under && (who == "Gray" || Rand() < .25f) ? Zone.Mine : f.Zone); }
    void Walk(int path, float length, Folks who, float perHundred, float side, float lift = 0, bool kerb = false)
    {
        int n = Math.Max(2, (int)(length / 100 * perHundred * 3f)); List<(string Figure, Mover Who)> all = [], loads = [];
        while (n-- > 0)
        {
            var (f, p) = Dress(who); float at = Rand(), speed = Rand(1.0f, 1.6f) * (Rand() < .5f ? 1 : -1), off = kerb ? Ribbon(speed) : Rand(-side, side); float roll = Rand(); if (f.StartsWith("child")) speed *= 1.1f;
            // Porters and workers carry loads, and one in four people is not alone.
            if (roll < .16f && f is "brown_m" or "brown_f" or "docker_m" or "docker_f" or "red_man" or "orange_m") { var m = new Mover(at, speed * .8f, p, off, lift, 1, false, Stance.Carries); loads.Add((f, m)); continue; }
            all.Add((f, new(at, speed, p, off, lift))); if (roll > .75f) { var (g, q) = f.StartsWith("child") || roll < .80f && who.Zone is Zone.Low or Zone.Middle ? Dress("Child", who.Zone) : Dress(who); all.Add((g, kerb ? new(at + Rand(.8f, 1.1f) / length, speed, q, Ribbon(speed), lift) : new(at + Rand(-.2f, .2f) / length, speed, q, off + (off > 0 ? -.72f : .72f), lift))); n--; }
        }
        foreach (var g in all.GroupBy(x => x.Figure)) life.Move(g.Key, path, [.. g.Select(x => x.Who)], CityLife.Part.People, 620);
        // Porters and their loads are two groups of the same size, so that empty streets never leave a crate without its porter.
        foreach (var g in loads.GroupBy(x => x.Figure)) { life.Move(g.Key, path, [.. g.Select(x => x.Who)], CityLife.Part.People, 620); life.Move("load_crate", path, [.. g.Select(x => x.Who with { Paint = Colors.White })], CityLife.Part.People, 620); }
    }

    /// <summary>The side on which the one who was dressed last walks on a pavement, whose middle is 1.35 meters from the houses. Whoever goes the other way around has the houses on the other hand.</summary>
    float Ribbon(float speed) => (CityPlan.Kerb(dressed) - 1.35f + Rand(-.1f, .1f)) * Math.Sign(speed);

    public void Fill() { plan.Kind.People(this, life); life.Seal(); }
    /// <summary>The life of a common town.</summary>
    public void Town()
    {
        foreach (var b in plan.Blocks) Around(b); Avenues(); foreach (var s in plan.Streets) if (s.Width >= 19) Avenue(s); foreach (var b in plan.Bridges) Over(b);
        Rails(); Air(); Ships(); Fires(); Lamps(); Flyers(); Crews(plan.Things);
    }

    // ------------------------------------------------------------ on foot

    /// <summary>People walk around every block on its pavement, in both directions. In squares and markets others stand together.</summary>
    public void Around(Block b)
    {
        var c = b.Corners; Vector3[] Ring(float off) => [.. Enumerable.Range(0, 4).Select(i => { Vector2 Out(Vector2 a, Vector2 e) { var d = (e - a).Normalized(); return new(d.Y, -d.X); } var m = c[i] + (Out(c[(i + 3) % 4], c[i]) + Out(c[i], c[(i + 1) % 4])) * off; return On(m); })];
        var ring = Ring(1.35f); float len = 0; for (int i = 0; i < 4; i++) len += ring[i].DistanceTo(ring[(i + 1) % 4]); if (ring.Max(p => p.Y) - ring.Min(p => p.Y) > 14 || Wet(On(b.Mid)) && ring.Count(Wet) > 1) return;
        float many = b.Zone switch { Zone.Plaza => 26, Zone.Market => 26, Zone.High => 9, Zone.Middle => 13, Zone.Low => 14, Zone.Port => 8, Zone.Mine => 9, Zone.Barracks => 5, Zone.Palace => 9, Zone.Park => 9, Zone.Works => 7, _ => 2 }; Stroll(ring, true, p => Clear(p, b.Mid), Folk(b.Zone), many, .95f, plan.Sorted, plan.Avenues.Count == 0 ? null : p => plan.OnAvenue(new(p.X, p.Z), -.4f));
        if (b.Zone is Zone.Plaza or Zone.Market or Zone.Palace)
        {
            float s = Math.Min(b.Wide, b.Deep); foreach (float at in new[] { -s * .10f, -s * .19f }) if (s > 60) { Stroll(Ring(at), true, p => Clear(p, b.Mid), Folk(b.Zone), 10, 2.6f); }
            Gather(b, Folk(b.Zone), (int)Math.Min(260, s * s * .02f), s * .22f, s * .40f);
        }
        // In the evening, and in a mine it is always evening, the clans dance in two rings that turn against each other.
        if (plan.Common == b.Mid) foreach (var (r, way, n) in new[] { (7f, 1.5f, 20), (10.5f, -1.4f, 28), (14f, 1.2f, 36) }) Dance(b.Mid, r, way, n);
        if (b.Zone == Zone.Park) Gather(b, Folk(Zone.Park), 34, 6, Math.Min(b.Wide, b.Deep) * .3f);
    }
    /// <summary>A ring of dancers who hold their arms out to each other. A negative speed turns it the other way.</summary>
    public void Dance(Vector2 mid, float radius, float speed, int count, float up = 0)
    {
        int path = life.Path([.. Enumerable.Range(0, 64).Select(i => On(mid + Vector2.FromAngle(i * MathF.Tau / 64) * radius) + new Vector3(0, up, 0))]); string[] who = ["red_woman", "red_man", "red_woman", "red_man", "red_wife", "child_f"];
        foreach (var g in Enumerable.Range(0, count).Select(i => (i, Figure: who[i % 2 == 1 ? 1 : rng.Next(who.Length)])).GroupBy(x => x.Figure)) life.Move(g.Key, path, [.. g.Select(x => new Mover((x.i + Rand(-.12f, .12f)) / count, speed, Dress("Red").Paint, 0, 0, 1, false, Stance.Dances))], CityLife.Part.People, 620);
    }
    /// <summary>Small groups who stand and talk.</summary>
    void Gather(Block b, Folks who, int count, float inner, float outer)
    {
        var all = new List<(string Figure, (Vector3, float, Color, Stance) Who)>(); int tries = 0; while (all.Count < count && tries++ < count * 3)
        {
            var mid = b.Mid + Vector2.FromAngle(Rand(0, MathF.Tau)) * Rand(inner, outer); if (Walled(On(mid)) || Wet(On(mid))) continue; int n = rng.Next(2, 6); float turn = Rand(0, 6); for (int i = 0; i < n; i++) { var o = Vector2.FromAngle(turn + i * MathF.Tau / n); var (f, p) = Dress(who); all.Add((f, (On(mid + o * Rand(.7f, 1.0f)), CityPlan.Face(-o) + Rand(-.3f, .3f), p, Stance.Stands))); }
        }
        foreach (var g in all.GroupBy(x => x.Figure)) life.Stand(g.Key, [.. g.Select(x => x.Who)], CityLife.Part.People);
    }

    // ------------------------------------------------------------ on the avenues

    static readonly Color[] Paints = [new("d8d4ca"), new("23262c"), new("7a1f1c"), new("1f3350"), new("8a8578"), new("b07c2e"), new("2d4a40"), new("5b6068")];
    /// <summary>A line there on one side and back on the other.</summary>
    Vector3[] Loop(Vector2[] line, float off, float up, bool level = false)
    {
        float len = 0; for (int i = 0; i + 1 < line.Length; i++) len += line[i].DistanceTo(line[i + 1]); var a = new List<Vector3>(); float top = level ? line.Max(p => plan.Y(p)) : 0; foreach (int way in new[] { 1, -1 }) for (int i = 0; i < 32; i++) { float t = (i + .5f) / 32 * len; var (p, d) = CityPlan.Along(line, way > 0 ? t : len - t); a.Add(On(p + Side(d) * off, up) with { Y = (level ? top : plan.Y(p)) + up }); } return [.. a];
    }
    /// <summary>Where a street crosses a great avenue its cars rise over the heads of the walkers. The points of the way that lie nearest move to the crossing.</summary>
    void Hop(Vector3[] way, Vector2[] line)
    {
        foreach (var a in plan.Avenues) for (int half = 0; half < 2; half++) for (int i = 0; i < 31; i++)
        {
            int k = half * 32 + i; Vector2 p = new(way[k].X, way[k].Z), q = new(way[k + 1].X, way[k + 1].Z); if (p.DistanceTo(q) < 1) continue; for (int j = 0; j + 1 < a.Line.Length; j++) if (Geometry2D.SegmentIntersectsSegment(p, q, a.Line[j], a.Line[j + 1]) is { VariantType: Variant.Type.Vector2 } x)
            {
                var at = x.AsVector2(); var d = (q - p).Normalized(); float w = a.Width / 2; int first = Math.Clamp(k - 1, half * 32, half * 32 + 28); foreach (var (n, off, up) in new[] { (0, -w - 16, .35f), (1, -w + 1, 6.4f), (2, w - 1, 6.4f), (3, w + 16, .35f) }) way[first + n] = On(at + d * off, up); i += 3; break;
            }
        }
    }
    static float Length(Vector3[] a) { float l = 0; for (int i = 0; i < a.Length; i++) l += a[i].DistanceTo(a[(i + 1) % a.Length]); return l; }
    public void Avenue(Street s)
    {
        float len = 0; for (int i = 0; i + 1 < s.Line.Length; i++) len += s.Line[i].DistanceTo(s.Line[i + 1]); if (len < 60) return; bool wide = s.Width > 30;
        if (!plan.Kind.Cars) return; int path; float all = len * 2; bool sorted = plan.Sorted && plan.Kind.Great(s); if (!sorted)
        {
            var way = Loop(s.Line, s.Width * (wide ? .25f : .2f), .35f); Hop(way, s.Line); for (int i = 0; i < way.Length; i++) { var p = way[i] = Beside(way[i], 40); float land = Math.Max(plan.Y(new(p.X, p.Z)), look.Fluid == default ? -1e6f : plan.Water) + .35f; if (land > p.Y && land < p.Y + 12) way[i] = p with { Y = land }; } path = life.Path(way); all = Length(way); int cars = Math.Max(2, (int)(all / (wide ? 15 : 22) * (look.Under ? .4f : 1)));
            // Cars on one lane keep their speed, so that nobody drives through anybody.
            foreach (float lane in wide ? new[] { -2.7f, 2.3f } : new[] { 0f }) { float speed = lane < 0 ? Rand(9, 11) : Rand(13, 17); int n = cars / (wide ? 2 : 1); foreach (var g in Enumerable.Range(0, n).GroupBy(_ => Rand() switch { < .14f => "hauler", < .30f => "open_car", _ => "hover_car" })) life.Move(g.Key, path, [.. g.Select(i => new Mover((i + Rand(.1f, .55f)) / n, speed, Pick(Paints), lane))], CityLife.Part.Traffic, 2100); }
        }
        if (look.Under || len < 160 || s.Line.Length > 12) return;
        // Above the avenues the air is free: two more levels of traffic.
        foreach (var (up, speed, gap) in new[] { (38f, 26f, 60f), (74f, 38f, 90f) }) { if (up > 60 && !wide) continue; path = life.Path(Loop(s.Line, 7, up, true)); int n = (int)(all / gap); life.Move("hover_car", path, [.. Enumerable.Range(0, n).Select(i => new Mover((i + Rand(.1f, .7f)) / n, speed, Pick(Paints), Rand(-2, 2), Rand(-3, 3), 1.15f))], CityLife.Part.Traffic, 2600); }
    }
    public void Over((Vector2 From, Vector2 To, float Width, float YFrom, float YTo) b)
    {
        // The same arch as the bridge itself, see CityScene.Span.
        var d = (b.To - b.From).Normalized(); var u = b.From - d * 3; float len = b.From.DistanceTo(b.To) + 6, rise = Math.Min(len * .035f, 9) * (Math.Abs(b.YFrom - b.YTo) > 12 ? .2f : 1), edge = b.Width / 2 - 1.6f; Vector3 At(float t, float off) { var p = u + d * len * t + Side(d) * off; return new(p.X, Mathf.Lerp(b.YFrom, b.YTo, t) + rise * 4 * t * (1 - t) + .1f, p.Y); }
        // Where a bridge ends in a house or under the water, those who cross it turn around before.
        bool Free(float t) => new[] { -edge, 0, edge }.All(o => At(t, o) is var p && !Walled(p, .8f) && !Under(p) && !(look.Fluid != default && p.Y < plan.Water && !plan.Kind.Drained(new(p.X, p.Z)))); float from = .5f, to = .5f, step = 2 / len; while (from > 0 && Free(from - step)) from -= step; while (to < 1 && Free(to + step)) to += step; (from, to) = (Math.Max(from, 0), Math.Min(to, 1)); float free = len * (to - from); if (free < 12) return;
        Vector3[] Way(float off) => [.. Enumerable.Range(0, 64).Select(i => At(Mathf.Lerp(from, to, (i < 32 ? i + .5f : 63.5f - i) / 32), off * (i < 32 ? 1 : -1)))];
        Walk(life.Path(Way(edge)), free * 2, Folk(Zone.Middle), 12, .5f); if (!plan.Kind.Cars) return; var w = Way(b.Width * .2f); int path = life.Path(w), n = Math.Max(1, (int)(free / 26)); life.Move("hover_car", path, [.. Enumerable.Range(0, n).Select(i => new Mover((i + Rand(0, .5f)) / n, 10, Pick(Paints), 0, .35f))], CityLife.Part.Traffic, 2100);
    }

    // ------------------------------------------------------------ rails, air and water

    /// <summary>One ring or cross street carries an elevated track with trams.</summary>
    public void Rails()
    {
        if (!plan.Kind.Trams) return; float Long(Street s) { float l = 0; for (int i = 0; i + 1 < s.Line.Length; i++) l += s.Line[i].DistanceTo(s.Line[i + 1]); return l; }
        var line = plan.Streets.Where(s => s.Width is >= 20 and < 30 && s.Line.Length > 20 && s.Line.All(p => plan.Bare(p) > plan.Water + 1 || plan.Y(p) > plan.Bare(p) + 3)).OrderByDescending(Long).FirstOrDefault(); if (line == null) return; float len = Long(line), step = 24, up = 10.3f; int n = (int)(len / step);
        // Between two houses of different height the track rises slowly.
        var y = Enumerable.Range(0, n + 1).Select(i => plan.Y(CityPlan.Along(line.Line, i * step).At)).ToArray(); if (y.Max() - y.Min() > 60) return; for (int k = 0; k < 4; k++) for (int i = 1; i < n; i++) y[i] = Math.Max(y[i], (y[i - 1] + y[i + 1]) / 2);
        for (int i = 0; i < n; i++) { var (p, _) = CityPlan.Along(line.Line, i * step); var (q, _) = CityPlan.Along(line.Line, (i + 1) * step); var d = q - p; if (Math.Abs(y[i + 1] - y[i]) > 2.5f) continue; plan.Put("elevated_track", (p + q) / 2, CityPlan.Face(Side(d.Normalized())), new Vector3(d.Length() / 24 + .01f, 1, 1), Colors.White, (y[i] + y[i + 1]) / 2); }
        bool round = line.Line[0].DistanceTo(line.Line[^1]) < 30; var way = new List<Vector3>(); Vector3 Rail(float t) { var (p, d) = CityPlan.Along(line.Line, t); int i = Math.Clamp((int)(t / step), 0, n - 1); return new(p.X, Mathf.Lerp(y[i], y[i + 1], Math.Clamp(t / step - i, 0, 1)) + up, p.Y); }
        if (round) for (int i = 0; i < 64; i++) way.Add(Rail(i / 64f * len)); else foreach (int back in new[] { 0, 1 }) for (int i = 0; i < 32; i++) { float t = (i + .5f) / 32; way.Add(Rail((back == 0 ? t : 1 - t) * n * step)); }
        int path = life.Path(way), trams = Math.Clamp((int)(Length([.. way]) / 420), 2, 8); for (int i = 0; i < trams; i++) for (int k = 0; k < 3; k++) life.Move("tram", path, [new Mover((i + .5f) / trams + k * 22.6f / Length([.. way]), 15, Colors.White, 0, 0, 1, true)], CityLife.Part.Traffic, 2600);
    }
    public void Air()
    {
        float top = plan.Roofs.Count > 0 ? plan.Roofs.Max(r => r.Top) : 60, r = plan.R; if (!plan.Kind.Air) return;
        // Shuttles come out of the sky, stand on a pad for a while and leave again.
        foreach (var (pad, i) in plan.Pads.Take(6).Select((p, i) => (p, i)))
        {
            var o = new Vector2(pad.X, pad.Z) - plan.Centre; var a = Vector2.FromAngle(MathF.Atan2(o.Y, o.X) + (i % 3 - 1) * .5f); Vector3 P(float d, float y) => pad + new Vector3(a.X * d, y, a.Y * d); var way = new List<Vector3>();
            foreach (var (d, y) in new[] { (2600f, 900f), (1900f, 640f), (1300f, 430f), (850f, 270f), (520f, 165f), (300f, 100f), (170f, 66f), (90f, 44f), (45f, 30f), (20f, 20f), (9f, 12f), (3f, 6f), (1f, 2f) }) way.Add(P(d, y)); for (int k = 0; k < 24; k++) way.Add(P(-.02f * k, 0)); foreach (var (d, y) in new[] { (-1f, 3f), (-4f, 9f), (-12f, 18f), (-30f, 30f), (-75f, 52f), (-160f, 90f), (-320f, 160f), (-600f, 280f), (-1000f, 430f), (-1500f, 620f), (-2100f, 860f) }) way.Add(P(d, y));
            while (way.Count < 64) { float t = (way.Count - 47) / 17f; way.Add(P(-2100, 860).Lerp(P(2600, 900), t) + new Vector3(0, 700 * t * (1 - t), 0) + new Vector3(-a.Y, 0, a.X) * 5200 * t * (1 - t)); }
            // The path counts points and not meters: the speed here is rounds.
            int path = life.Path(way); float len = Length([.. way]); int n = i % 2 + 1; life.Move("shuttle", path, [.. Enumerable.Range(0, n).Select(k => new Mover((k + i * .37f) / n, len / 95, Colors.White, 0, 0, 1.15f, true))], CityLife.Part.Traffic, 5000);
        }
        // Ships that pass high over the roofs, and patrols that circle the palace.
        foreach (var (at, up, n, piece, speed) in new[] { (.72f, 70f, 7, "shuttle", 48f), (1.25f, 150f, 6, "shuttle", 62f), (.45f, 36f, 4, "patrol_craft", 40f) })
        {
            float turn = Rand(0, 6); var way = Enumerable.Range(0, 64).Select(i => { float a = turn + i * MathF.Tau / 64; var p = plan.Centre + Vector2.FromAngle(a) * r * at * (1 + .16f * MathF.Sin(a * 3 + turn)); return new Vector3(p.X, Math.Max(top, plan.Water) + up + 22 * MathF.Sin(a * 2), p.Y); }).ToArray(); life.Move(piece, life.Path(way), [.. Enumerable.Range(0, n).Select(i => new Mover((i + Rand(0, .5f)) / n, speed, Pick(Paints), 0, 0, 1.3f, piece != "shuttle" || i % 2 == 0))], piece == "shuttle" ? CityLife.Part.Traffic : CityLife.Part.Always, 5000);
        }
    }
    public void Ships()
    {
        if (look.Fluid != Fluid.Sea) return; float r = plan.R; int found = 0; for (int tries = 0; tries < 220 && found < (look.Site == Site.Islands ? 9 : 6); tries++)
        {
            // An oval that lies in deep water all the way around.
            var mid = plan.Centre + Vector2.FromAngle(Rand(0, MathF.Tau)) * r * Rand(.2f, 1.7f); var d = look.Site == Site.Canyon ? plan.Ahead : Vector2.FromAngle(Rand(0, MathF.Tau)); float a = Rand(60, 420), b = look.Site == Site.Canyon ? 9 : Rand(30, 160); var way = Enumerable.Range(0, 64).Select(i => mid + d * a * MathF.Cos(i * MathF.Tau / 64) + Side(d) * b * MathF.Sin(i * MathF.Tau / 64)).ToArray();
            if (way.Any(p => plan.Bare(p) > plan.Water - 2.2f || plan.Plates.Any(k => k.Has(p, -20)))) continue; found++; string piece = Rand() < .65f ? "sail_barge" : "ferry"; life.Move(piece, life.Path(CityLife.Even([.. way.Select(p => new Vector3(p.X, plan.Water, p.Y))])), [.. Enumerable.Range(0, a > 200 ? 2 : 1).Select(i => new Mover(i / 2f + Rand(0, .3f), piece == "ferry" ? 7 : 4, Pick(Paints), 0, 0, 1.2f, Rand() < .4f))], CityLife.Part.Always, 3000);
        }
    }

    // ------------------------------------------------------------ smoke and lamps

    public void Fires()
    {
        var gray = new Color(.55f, .52f, .50f, .42f); var steam = new Color(.95f, .96f, 1, .30f); int n = 0;
        foreach (var name in new[] { "refinery", "workshop_c", "stacks", "volcano_hold" }) if (plan.Things.TryGetValue(name, out var l)) foreach (var t in l) if (n < 34 && Rand() < .6f) { n++; var top = t.At + new Vector3(0, CityParts.Size(name).Y * t.Scale.Y * .96f, 0); life.Smoke(top, Rand(3, 5), Rand(45, 90), Rand(14, 22), Rand() < .4f ? steam : gray, 16, 0, .5f, rng); }
        foreach (var (at, size, _) in plan.Vents)
        {
            float y = Math.Max(plan.Bare(at), plan.Water); if (look.Site == Site.Volcano) { life.Smoke(new(at.X, y + 8, at.Y), size * .16f, size * 1.5f, 60, new Color(.20f, .17f, .15f, .8f), 22, .9f, .7f, rng); life.Smoke(new(at.X, y, at.Y), size * .05f, size * .38f, 9, new Color(.5f, .2f, .08f, .8f), 10, 1, 1.2f, rng); life.Shine(new(at.X, y + 20, at.Y), size * .5f, new(1, .32f, .06f, .55f)); }
            else life.Smoke(new(at.X, y, at.Y), 16 * size, 620 * size, 15, new Color(1, 1, 1, .62f), 20, 0, .8f, rng);
        }
    }
    public void Lamps()
    {
        var warm = look.Lamp; foreach (var t in plan.Things.GetValueOrDefault("lamp") ?? []) { var (s, c) = MathF.SinCos(t.Yaw); life.Shine(t.At + new Vector3(s * 1.7f, 6.5f, c * 1.7f) * t.Scale.Y, 2.6f, warm with { A = 0 }); }
        foreach (var r in plan.Roofs) if (r.Top - plan.Y(r.At) > 120) life.Shine(new(r.At.X, r.Top + 1, r.At.Y), 3.4f, new(1, .16f, .10f, .15f));
    }
}
