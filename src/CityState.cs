using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using Caste = RedRising.Rules.Color;

namespace RedRising;

/// <summary>What the match adds to a city: its owner, mines, markets and forts, the legions, the mood of the people, building sites, and the marks of war.</summary>
public partial class CityState : Node3D
{
    readonly CityScene city; readonly CityPlan plan; CityField? field; MeshInstance3D? works, paints; Random rng = new(1); readonly Dictionary<string, List<Thing>> things = []; CityMesh mesh = new(); public CityMesh Mesh => mesh; public CityScene City => city; CityPeople people = null!; string shown = "";
    public readonly List<(Vector2 At, Vector2 Front, float W, float D, float Top)> Roofs = [];
    public CityState(CityScene city) { this.city = city; plan = city.Plan; }

    /// <summary>What the player may know about this province, in the words of the scene.</summary>
    public sealed record Facts(int Owner, Color Tint, Texture2D? Emblem, int Forts, int Mines, int Markets, int? Troops, Obedience Mood, float Anger, bool Rebels, IReadOnlyList<Works> Sites, int Recruits, HappeningKind? War)
    {
        /// <summary>For the banners and the news screens: the House that rules here, the color of its emblem, and what the city talks about.</summary>
        public HouseId? House { get; init; } public Color Charge { get; init; } = Colors.White; public IReadOnlyList<string> News { get; init; } = [];
            /// <summary>The stories behind the first of these lines, one story for each side of a holoCan, and who owns the screens here.</summary>
            public IReadOnlyList<Story> Program { get; init; } = []; public IReadOnlyList<Story?> Channels { get; init; } = []; public RedRising.Rules.Signal Signal { get; init; }
        public static Facts Of(PlayerView v, IReadOnlyList<Order> orders, int region)
        {
            var r = v.Regions[region]; HouseId? house = r.Owner == v.Seat ? v.Me.Id : v.Rival(r.Owner)?.Id; bool rebels = r.Owner == Region.Rebels; var here = orders.Where(o => o.Region == region).ToList();
            // The Reds dig, build and haul, so they decide how busy a city is. How the people of a rival feel is not known.
            var mood = r.Owner == v.Seat ? v.Me.Mood(Caste.Red).Obedience : Obedience.Willing;
            // Nor is it known how far the Rising has come there. But once it is no longer a secret, its slogans stand on walls everywhere.
            float anger = rebels ? 1 : r.Rising is { } x ? MapGeo.Smooth(18, 85, (float)x) : v.RisingPublic && r.Owner != v.Seat ? .24f : 0;
            return new(r.Owner, house is { } h ? Ui.Of(h) : rebels ? Ui.RebelRed : Ui.Neutral, house is { } s ? Ui.Mark(s) : rebels ? Ui.Mark("rising") : Ui.Icon(Ui.Holder(region)), r.Forts, r.Mines, r.Markets, r.Troops, mood, anger, rebels,
                [.. here.Where(o => o.Kind == OrderKind.Build).Select(o => o.Works)], here.Where(o => o.Kind == OrderKind.Recruit).Sum(o => o.Amount), v.Happenings.LastOrDefault(x => x.Region == region && x.Kind is HappeningKind.Battle or HappeningKind.IronRain or HappeningKind.Uprising)?.Kind)
                { House = house, Charge = house is { } c ? Ui.Charge(c) : Colors.White, News = Broadcast.Headlines(v, region), Program = Broadcast.Streets(v, region) is var told ? told : [], // The holoNet is forbidden: unless its signal has won, the fourth holoCan shows a second story of the others.
                  Channels = [.. Hc.Channels.Select(c => c == Channel.Net && Broadcast.ScreensAt(v, region) != RedRising.Rules.Signal.Stolen ? told.FirstOrDefault(s => told.First(o => o.Channel == s.Channel) != s) ?? Broadcast.Fillers(v, Math.Max(1, Broadcast.Last(v) - 1), Channel.Society).FirstOrDefault() : told.FirstOrDefault(s => s.Channel == c) ?? Broadcast.Fillers(v, Broadcast.Last(v), c).FirstOrDefault())], Signal = Broadcast.ScreensAt(v, region) };
        }
        public string Key => $"{Owner} {Forts} {Mines} {Markets} {Troops} {Mood} {Anger:0.0} {string.Join(',', Sites)} {Recruits} {War}";
    }
    public Facts Now { get; private set; } = null!;

    /// <summary>Brings the scene up to date. Nothing happens when nothing changed. Says whether it did.</summary>
    public bool Show(Facts f)
    {
        city.Screens.Show(plan.Info, f); if (f.Key == shown) return false; shown = f.Key; Now = f; rng = new Random(plan.Root * 131 + 9); things.Clear(); mesh = new(); Roofs.Clear(); city.Life.Clear(); people = new CityPeople(plan, city.Life);
        CityParts.Tell("owner", f.Tint); CityParts.Tell("anger", f.Anger);
        (city.Life.Crowds, city.Life.Traffic) = f.Rebels ? (.55f, .22f) : f.Mood switch { Obedience.Willing => (1, 1), Obedience.Slowing => (.68f, .6f), Obedience.Striking => (.4f, .14f), _ => (.3f, .08f) }; if (f.War != null) { city.Life.Crowds *= .6f; city.Life.Traffic *= .5f; }
        foreach (var b in plan.Blocks) { if (plan.Kind.Work(this, b, f)) continue; if (b.Zone == Zone.Mine) Mine(plan.YardOf(b)); else if (b.Zone == Zone.Market) Market(plan.YardOf(b)); }
        Forts(f.Forts, f.Sites.Contains(Works.Forts)); foreach (var y in plan.Drills) Parade(y); Unrest(); War(); CitySigns.Hang(this, plan, f); plan.Kind.State(this, f, city.Life); people.Crews(things, true);
        field?.QueueFree(); field = this.Add(new CityField { Low = city.Low, Shadows = city.Low ? 380 : 900, Rooms = city.Rooms }); field.Fill(things); works?.QueueFree(); works = mesh.Triangles == 0 ? null : this.Add(new MeshInstance3D { Mesh = mesh.Done(), MaterialOverride = null }); var painted = CitySigns.Paint(plan, f); paints?.QueueFree(); paints = painted == null ? null : this.Add(new MeshInstance3D { Mesh = painted, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); city.Life.Raise(plan.Look); return true;
    }
#if DEBUG
    public List<Thing> Things4Test(string piece) => things.GetValueOrDefault(piece, []);
#endif
    public void Look(Camera3D cam, bool moved) => field?.Look(cam, moved);

    // ------------------------------------------------------------ building

    float Rand(float a = 0, float b = 1) => a + (float)rng.NextDouble() * (b - a);
    static Vector2 Side(Vector2 d) => new(-d.Y, d.X);
    public void Put(string piece, Vector2 at, Vector2 front, Vector3 scale, Color tint, float? y = null) => (things.TryGetValue(piece, out var l) ? l : things[piece] = []).Add(new(new(at.X, y ?? plan.Y(at), at.Y), CityPlan.Face(front), scale, tint, Rand()));
    public void Put(string piece, Vector2 at, Vector2 front, float scale = 1, Color? tint = null, bool solid = true) { var s = CityParts.Size(piece) * scale; Put(piece, at, front, Vector3.One * scale, tint ?? plan.Look.LowWalls[0].Lightened(.2f)); if (solid) Roofs.Add((at, front, s.X, s.Z, plan.Y(at) + s.Y)); }

    /// <summary>The pit head, and for every mine that was built another shaft with its tanks.</summary>
    void Mine(Yard y)
    {
        var look = plan.Look; bool idle = Now.Rebels || Now.Mood >= Obedience.Striking, digs = plan.Info.Helium > 0 || Now.Mines > 0; int works = Now.Mines; float w = y.W / 2, d = y.D / 2; int slots = Math.Max(2, (int)(y.W / 52));
        Vector2 Slot(int i) => y.In((i - (slots - 1) / 2f) * (y.W / slots), i % 2 == 0 ? -d * .42f : -d * .30f);
        if (look.Under) { Put("tunnel_mouth", y.At(0, -.62f), y.Z, .9f); for (int i = 0; i < works; i++) Put(i == 0 ? "drill_rig" : "headframe", y.At(-.62f + i * .62f, .12f), y.Z, .8f); }
        else { if (digs) Put("headframe", Slot(0), y.Z, .95f); else Put("tunnel_mouth", Slot(0), y.Z, .7f); for (int i = 0; i < works; i++) Put(i % 2 == 0 ? "drill_rig" : "headframe", Slot(i + 1), y.Z, .95f); }
        if (works >= 2 && y.D > 100) Put("refinery", y.In(w * .52f, d * .42f), y.X * -1, .8f); for (int i = 0; i < 1 + works; i++) Put("helium_tank", y.In(-w + 20 + i * 27, d - 20), y.Z, .78f, Colors.White);
        if (y.W > 110) { Put("conveyor", y.In(-w * .30f, d * .20f), y.X, .9f); Put("slag_heap", y.In(w * .78f, -d * .55f), y.Z, .7f, look.Rock.Lightened(.15f)); }
        if (!idle && digs) { var top = plan.At(Slot(0)); city.Life.Smoke(top + new Vector3(0, 40, 0), 3.4f, 60, 16, new(.85f, .85f, .88f, .30f), 16); Trucks(y); } else if (idle) Crowd(y.At(.1f, .55f), 26, 110, ["Red", "Red", "Red", "Orange"], .55f);
        if (Now.Sites.Contains(Works.Mines)) Site(y.In(w * .10f, d * .55f), y.Z, 26);
    }
    void Trucks(Yard y)
    {
        Vector3[] way = [.. new[] { (-.85f, .72f), (.45f, .72f), (.45f, -.02f), (-.85f, -.02f) }.Select(p => plan.At(y.At(p.Item1, p.Item2)) + new Vector3(0, .5f, 0))]; int n = 3 + Now.Mines * 2; city.Life.Move("hauler", city.Life.Path(way), [.. Enumerable.Range(0, n).Select(i => new Mover(i / (float)n, 6, Colors.White, 0, 0, 1, true))], CityLife.Part.Traffic, 1400, true);
    }
    /// <summary>Rows of stalls, and a great hall for every market that was built.</summary>
    void Market(Yard y)
    {
        int halls = Now.Markets; float room = y.W - 12; if (halls > 0) { float k = Math.Min(1.1f, Math.Min(room / halls / 68, y.D * .42f / 41)); for (int i = 0; i < halls; i++) Put("market_hall", y.In((i - (halls - 1) / 2f) * 68 * k, -y.D * .24f), y.Z, k, plan.Look.MiddleWalls[0]); }
        int n = Math.Max(1, (int)(room / 26)); Color[] cloth = [new("b5402f"), new("d9a441"), new("3f7a76"), new("e6ddc8"), new("7a4a86")]; foreach (float z in halls > 0 ? new[] { .30f } : [-.26f, .30f]) for (int i = 0; i < n; i++) Put("arcade", y.In((i - (n - 1) / 2f) * 25.6f, y.D * z), y.Z, 1, cloth[rng.Next(5)].Lightened(.25f));
        if (Now.Sites.Contains(Works.Markets)) Site(y.In(0, y.D * .02f), y.Z, 22);
    }

    /// <summary>One fort: towers around the city. Two: walls between them. Three: guns on the walls and a shield generator.</summary>
    void Forts(int level, bool building)
    {
        var line = plan.Rampart; if (line.Count == 0) { if (building && plan.Drills.Count > 0) Site(plan.Drills[0].At(.7f, .6f), plan.Drills[0].Z, 22); return; }
        var stone = plan.Look.LowWalls[0].Lerp(new Color("8f8a84"), .5f); for (int i = 0; i < line.Count && level > 0; i++)
        {
            var (at, o, gate) = line[i]; if (gate && level > 1) { Put("fort_gate", at, o, 1, stone, false); continue; } bool nearGate = line[(i + 1) % line.Count].Gate || line[(i + line.Count - 1) % line.Count].Gate; if (nearGate && level > 1) { Put("fort_tower", at + Side(o) * (line[(i + 1) % line.Count].Gate ? 6 : -6), o, 1.1f, stone); continue; }
            if (i % 8 == 4) Put("fort_tower", at, o, level == 3 ? 1.2f : 1, stone); else if (level > 1) { Put("fort_wall", at, o, new Vector3(1.02f, 1, .8f), stone); Roofs.Add((at, o, 24, 14, plan.Y(at) + 18)); } if (level == 3 && i % 8 == 0) Put("gun_tower", at - o * 26, o, 1, stone);
        }
        if (level == 3 && plan.Drills.Count > 0) { var y = plan.Drills[0]; Put("shield_generator", y.At(.62f, .30f), y.Z, .8f, stone); }
        if (building) { int k = line.FindIndex(l => l.Gate); var (at, o, _) = line[(Math.Max(0, k) + 3) % line.Count]; Site(at - o * 30, -o, 24); }
    }

    /// <summary>A building site: a frame of posts and floors, a crane that turns above it, and people at work.</summary>
    public void Site(Vector2 at, Vector2 front, float size)
    {
        var s = Side(front); float y = plan.Y(at); Vector3 P(float x, float h, float z) { var p = at + s * x + front * z; return new(p.X, y + h, p.Y); } float w = size / 2;
        mesh.Mark = new(1, .5f, 0, 0); for (int f = 0; f < 3; f++) { mesh.Box(P(0, f * 6 + 5.8f, 0), new(size - f * 3, .5f, size - f * 3), front, "concrete", "concrete", true); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) mesh.Bar(P(i * (w - 2), f * 6, j * (w - 2)), P(i * (w - 2), f * 6 + 5.6f, j * (w - 2)), .8f, .8f, "concrete"); }
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) mesh.Bar(P(i * (w - 3), 18, j * (w - 3)), P(i * (w - 3), 20.5f, j * (w - 3)), .16f, .16f, "rust");
        float h = 46; var foot = P(w + 5, 0, 0); mesh.Mark = new(1, .2f, 0, 1); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) mesh.Bar(foot + new Vector3(a, 0, b), foot + new Vector3(a, h, b), .3f, .3f, "paint"); for (int i = 0; i < 15; i++) { int e = i % 2 * 2 - 1; mesh.Bar(foot + new Vector3(-e, i * 3, -1), foot + new Vector3(e, i * 3 + 3, -1), .18f, .18f, "paint"); mesh.Bar(foot + new Vector3(1, i * 3, e), foot + new Vector3(1, i * 3 + 3, -e), .18f, .18f, "paint"); }
        var arm = new Vector3(-s.X, 0, -s.Y).Rotated(Vector3.Up, .5f); var top = foot + new Vector3(0, h, 0); mesh.Bar(top - arm * 12, top + arm * 34, 1, 1.4f, "paint"); mesh.Bar(top + new Vector3(0, 8, 0), top + arm * 32, .2f, .2f, "steel"); mesh.Bar(top + new Vector3(0, 8, 0), top - arm * 11, .2f, .2f, "steel"); mesh.Bar(top, top + new Vector3(0, 8, 0), .5f, .5f, "paint"); mesh.Mark = new(1, .6f, 0, 0); mesh.Box(top - arm * 10 + new Vector3(0, -2, 0), new(3, 3, 4), new(arm.X, arm.Z), "concrete"); mesh.Bar(top + arm * 22, top + arm * 22 - new Vector3(0, 20, 0), .12f, .12f, "steel"); mesh.Box(top + arm * 22 - new Vector3(0, 21, 0), new(4, 1.2f, 2), front, "steel", null, true); city.Life.Stand("docker_m", [(top + new Vector3(0, .75f, 0) - arm * .2f, MathF.Atan2(arm.X, arm.Z), new("c2662a"), Stance.Works), (foot + new Vector3(3, 0, 3) , 2.5f, new("c2662a"), Stance.Cheers)], CityLife.Part.Always, true);
        for (int i = 0; i < 9; i++) Put("crate", at - s * (w + 5 + i % 3 * 3.2f) + front * (i / 3 * 7 - 7), front, new Vector3(1, i % 4 == 0 ? 2 : 1, 1), new Color("a8763c")); for (int i = 0; i < 4; i++) city.Life.Shine(P(i % 2 * size - w, 19, i / 2 * size - w), 4, new(1, .75f, .4f, .25f)); Crowd(at + front * (w + 6), 9, 26, ["Orange", "Orange", "Red"], 0);
        Roofs.Add((at, front, size, size, y + 20)); city.Life.Smoke(P(0, 2, w), 5, 9, 8, plan.Look.Soil with { A = .22f }, 6, 0, 1.4f);
    }

    // ------------------------------------------------------------ people

    /// <summary>A crowd that stands close together. Raised is the share of raised fists.</summary>
    public void Crowd(Vector2 at, float radius, int count, string[] who, float raised, float? towards = null)
    {
        foreach (var g in Enumerable.Range(0, count).Select(_ => { var p = at + Vector2.FromAngle(Rand(0, MathF.Tau)) * radius * MathF.Sqrt(Rand()); var (f, paint) = people.Dress(who[rng.Next(who.Length)]); return (f, (plan.At(p) + new Vector3(0, .05f, 0), (towards ?? Rand(0, 6)) + Rand(-.5f, .5f), paint, Rand() < raised ? Stance.Cheers : Stance.Stands)); }).GroupBy(x => x.f)) city.Life.Stand(g.Key, [.. g.Select(x => x.Item2)], CityLife.Part.Always, true);
    }
    Color Uniform => new Color("63676e").Lerp(Now.Tint, .38f);
    /// <summary>Who stands guard here. The palace guard serves whoever comes from Luna's old ruling House, and the Citadel itself.</summary>
    string Trooper => !Now.Rebels && (plan.Region == Lore.Citadel || Now.Tint == Ui.Of(HouseId.Lune)) ? "palace_guard" : "trooper";
    static readonly string[] Risen = ["trooper", "red_man", "mine_guard", "trooper_f", "miner_m", "mine_guard", "trooper", "red_wife", "miner_f"];
    /// <summary>The nth soldier in the ranks: at the Citadel every other company is one of the palace guard, and the Rising fights in whatever it has.</summary>
    string Soldier(int n) => Now.Rebels ? Risen[(n * 5 + n / 9) % Risen.Length] : Trooper == "palace_guard" && n / 30 % 2 == 0 ? "palace_guard" : n % 7 == 3 ? "trooper_f" : "trooper";
    /// <summary>Rebels have no uniform but what they worked in.</summary>
    Color Coat(string figure, int n) => Now.Rebels && !figure.StartsWith("trooper") ? Wardrobe.Of("Red", Zone.Mine, n).Paint : Uniform;
    /// <summary>Legions in ranks on the drill yard, one company for each, and squads on patrol. Recruits stand beside them in what they came in.</summary>
    void Parade(Yard y)
    {
        int legions = Math.Clamp(Now.Troops ?? 1, 0, 12); var ranks = new List<(Vector3, float, Color, Stance)>(); float yaw = CityPlan.Face(y.Z); void Company(int i, int all, Color c, List<(Vector3, float, Color, Stance)> to) { float x = (i % 6 - (Math.Min(all, 6) - 1) / 2f) * 9.5f, z = y.D * .12f + 8 - i / 6 * 14; for (int a = 0; a < 5; a++) for (int b = 0; b < 6; b++) to.Add((plan.At(y.In(x + (a - 2) * 1.35f, z - b * 1.5f)) + new Vector3(0, .32f, 0), yaw, c, Stance.Stands)); Put("standard", y.In(x, z + 2), y.Z, new Vector3(1, 1, 1), Colors.White); }
        for (int i = 0; i < legions; i++) Company(i, legions, Uniform, ranks);
        // Every rank has some women in it. A Gold stands in front of each company, and a pair of giants behind.
        foreach (var g in ranks.Select((r, i) => (r, i)).GroupBy(x => Soldier(x.i))) city.Life.Stand(g.Key, [.. g.Select(x => x.r with { Item3 = Coat(g.Key, x.i) })], CityLife.Part.Always, true); var lead = new List<(Vector3, float, Color, Stance)>(); var heavy = new List<(Vector3, float, Color, Stance)>();
        for (int i = 0; i < legions; i++) { float x = (i % 6 - (Math.Min(legions, 6) - 1) / 2f) * 9.5f, z = y.D * .12f + 8 - i / 6 * 14; lead.Add((plan.At(y.In(x + 1.4f, z + 2.4f)) + new Vector3(0, .32f, 0), yaw + .2f, Wardrobe.Plate(i + plan.Region), Stance.Waits)); foreach (int e in new[] { -1, 1 }) heavy.Add((plan.At(y.In(x + e * 1.8f, z - 9.2f)) + new Vector3(0, .32f, 0), yaw, Uniform, Stance.Stands)); } city.Life.Stand(Now.Rebels ? "mine_guard" : "gold_knight", lead, CityLife.Part.Always, true); city.Life.Stand("giant_helm", heavy, CityLife.Part.Always, true);
        if (Now.Recruits > 0) { Crowd(y.At(-.55f, .55f), 13, 20 + Now.Recruits * 14, ["Gray", "Gray", "Brown", "Red"], 0, yaw); if (plan.Pads.Count == 0) return; }
        // Patrols: two files that walk around the blocks near the barracks, the palace and the main square.
        if (Now.Troops is 0) return; int squads = Math.Clamp(2 + legions / 2 + (Now.Anger > .3f ? 2 : 0), 2, 8); foreach (var b in plan.Blocks.Where(b => b.Zone is not (Zone.Fields or Zone.Works)).OrderBy(b => Math.Min(b.Mid.DistanceTo(y.Mid) * .8f, Math.Min(b.Mid.DistanceTo(plan.Centre), b.Zone == Zone.Palace ? 0 : 1e9f))).Where(b => people.Around(b, 5.2f) != null).Take(squads)) March(b, i => Now.Rebels ? new(Soldier(i), Coat(Soldier(i), i)) : new(Trooper, Uniform), 12, 5.2f);
    }
    /// <summary>Two files of people who walk around a block, on the street and not on the pavement.</summary>
    public void March(Block b, string figure, Func<int, Color> paint, int count, float off, bool torches = false) => March(b, i => new Dressed(figure, paint(i)), count, off, torches);
    public void March(Block b, Func<int, Dressed> who, int count, float off, bool torches = false)
    {
        if (people.Around(b, off) is not { } ring) return; float len = 0; for (int i = 0; i < ring.Length; i++) len += ring[i].DistanceTo(ring[(i + 1) % ring.Length]); int path = city.Life.Path(ring); float start = Rand(); Mover At(int i, float gap, Color c) => new(start - i / 2 * gap / len, 1.25f, c, i % 2 * 1.5f - .75f); foreach (var g in Enumerable.Range(0, count).Select(i => (i, Who: who(i))).GroupBy(x => x.Who.Figure)) city.Life.Move(g.Key, path, [.. g.Select(x => At(x.i, torches ? 1.5f : 1.7f, x.Who.Paint) with { Stance = !torches ? Stance.Marches : x.i % 3 == 0 || x.i % 4 == 1 ? Stance.Cheers : Stance.Stands })], CityLife.Part.Always, 620, true);
        if (torches) city.Life.Move("torch", path, [.. Enumerable.Range(0, count / 3).Select(i => At(i * 3, 1.5f, Colors.White) with { Side = i * 3 % 2 * 1.5f - 1.02f, Lift = 1.55f })], CityLife.Part.Always, 1600, true);
    }

    /// <summary>Strikes, the anger of the Rising, and what a city looks like that rebels hold.</summary>
    void Unrest()
    {
        var f = Now; var squares = plan.Blocks.Where(b => b.Zone is Zone.Plaza or Zone.Market).OrderBy(b => b.Mid.DistanceTo(plan.Centre)).ToList(); string[] reds = ["Red", "Red", "Red", "Red", "Orange", "Brown"];
        if (f.Mood >= Obedience.Striking || f.Rebels) foreach (var b in squares.Take(3)) Crowd(b.Mid + (plan.Centre - plan.Ahead * plan.R - b.Mid).Normalized() * Math.Min(b.Wide, b.Deep) * .24f, Math.Min(24, Math.Min(b.Wide, b.Deep) * .12f), city.Low ? 110 : 260, reds, .55f, CityPlan.Face(plan.Ahead));
        if (f.Anger < .25f) return;
        // Torches in the streets of the low town. Where the rebels rule, they march through the middle.
        int marches = f.Rebels ? 6 : (int)(f.Anger * 5); foreach (var b in plan.Blocks.Where(b => f.Rebels ? b.Zone is Zone.Middle or Zone.High or Zone.Plaza : b.Zone == Zone.Low).OrderBy(b => b.Mid.DistanceTo(plan.Centre)).Where(b => people.Around(b, 6.5f) != null).Take(marches)) March(b, _ => people.Dress(reds[rng.Next(6)]), 48, 6.5f, true);
        // Seen from far away, smoke over the roofs tells of a city that has risen.
        if (f.Rebels) foreach (var b in plan.Blocks.Where((b, i) => i % 5 == 2 && b.Zone is Zone.Middle or Zone.High or Zone.Low).OrderBy(b => b.Mid.DistanceTo(plan.Centre)).Where((_, i) => i % 3 == 1).Take(5)) { Fire(b.Corners[0], 1.8f, 50); city.Life.Smoke(plan.At(b.Corners[0]), Rand(6, 10), Rand(100, 180), 24, new(.12f, .10f, .10f, .75f), 18, 0, .7f); }
        if (f.Anger < .55f) return; int bars = f.Rebels ? 7 : 3;
        foreach (var s in plan.Streets.Where(s => s.Width >= 19).OrderBy(s => s.Line[0].DistanceTo(plan.Centre)).Take(bars * 2).Where((_, i) => i % 2 == 0))
        {
            // A heap of crates, beams and scrap from one side of the street to the other, with fires behind it.
            float t = Math.Min(40, s.Line[0].DistanceTo(s.Line[^1]) * .4f); var (p, d) = CityPlan.Along(s.Line, t); var n = Side(d); float w = s.Width / 2 - 1; for (float x = -w; x < w; x += 2.6f) if (Rand() < .9f) Put("crate", p + n * x + d * Rand(-1.2f, 1.2f), Vector2.FromAngle(Rand(0, 6)), new Vector3(Rand(.7f, 1.1f), Rand(.5f, .95f), Rand(.35f, .7f)), new Color("6b4a35").Lerp(new("8a8078"), Rand())); mesh.Mark = new(.8f, .8f, 0, 0);
            for (int i = 0; i < 14; i++) { var q = p + n * Rand(-w, w); float y = plan.Y(q); var a = Vector2.FromAngle(Rand(0, MathF.Tau)); mesh.Bar(new(q.X - a.X * 1.6f, y + Rand(0, .6f), q.Y - a.Y * 1.6f), new(q.X + a.X * 1.4f, y + Rand(1.4f, 3.1f), q.Y + a.Y * 1.4f), .22f, .22f, "rust"); }
            foreach (int e in new[] { -1, 1 }) Fire(p + n * e * w * .5f + d * 5, 1.1f, 26); Crowd(p + d * 9, 7, 24, reds, .3f, CityPlan.Face(-d));
        }
    }
    public void Fire(Vector2 at, float size, float rise) { var p = plan.At(at); city.Life.Smoke(p + new Vector3(0, .4f, 0), size, size * 4, 1.6f, new(.4f, .16f, .05f, .85f), 5, 1, .5f); city.Life.Smoke(p + new Vector3(0, 2, 0), size * 2.6f, rise, 10, new(.09f, .08f, .08f, .75f), 16, 0, .6f); city.Life.Shine(p + new Vector3(0, 1.6f, 0), size * 5, new(1, .42f, .12f, .3f)); }

    // ------------------------------------------------------------ war

    /// <summary>After a battle some streets lie in ruins, after an Iron Rain whole quarters.</summary>
    void War()
    {
        const int n = 256; var scars = new byte[n * n]; var hits = new List<(Vector2 At, float Size)>(); if (Now.War is { } war)
        {
            var from = plan.Blocks.Where(b => b.Zone is Zone.Middle or Zone.Low or Zone.High or Zone.Barracks or Zone.Port).OrderBy(b => b.Mid.DistanceTo(plan.Centre)).ToList(); int count = war == HappeningKind.IronRain ? 8 : war == HappeningKind.Battle ? 5 : 3;
            for (int i = 0; i < count && from.Count > 0; i++) hits.Add((from[Math.Min(from.Count - 1, (int)(MathF.Pow(Rand(), 1.4f) * from.Count))].Mid, (war == HappeningKind.IronRain ? Rand(55, 105) : Rand(28, 48)) * Math.Min(1, plan.R / 480)));   // a mine is a small place
            foreach (var (at, size) in hits)
            {
                for (int i = 0; i < (int)(size / 17) + 1; i++) { var p = at + Vector2.FromAngle(Rand(0, MathF.Tau)) * size * Rand(.1f, .8f); if (i < 2) Fire(p, Rand(1.6f, 3), Rand(60, 120)); else city.Life.Smoke(plan.At(p), Rand(8, 14), Rand(110, 210), Rand(20, 30), new(.10f, .09f, .09f, .8f), 24, 0, .7f); }
                if (war == HappeningKind.IronRain) { Put("rock_b", at, Vector2.Down, 1.2f, new Color("2a2523"), false); Crowd(at + Vector2.Right * size, 12, 20, ["Gray", "White", "Orange"], 0); }
            }
            Parallel.For(0, n, j => { for (int i = 0; i < n; i++) { var p = new Vector2((i + .5f) / n * 2 - 1, (j + .5f) / n * 2 - 1) * plan.Half; float s = 0; foreach (var (at, size) in hits) { float d = p.DistanceTo(at) / size + .16f * MathF.Sin(MathF.Atan2(p.Y - at.Y, p.X - at.X) * 7 + at.X); s = Math.Max(s, MapGeo.Smooth(1.15f, .15f, d)); } scars[j * n + i] = (byte)(s * 255); } });
        }
        var texture = ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.L8, scars)); foreach (var m in city.Floors) m.SetShaderParameter("scars", texture); city.Field.Burn(p => { foreach (var (at, size) in hits) { float d = new Vector2(p.X, p.Z).DistanceTo(at) / size; if (d < 1.05f) return d < .4f ? 3 : d < .75f ? 2 : 1; } return 0; });
    }
}
