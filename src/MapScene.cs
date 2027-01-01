using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The world on the screen in 3D: where the planet, its moons and its stations stand, and their pictures.</summary>
public partial class MapStage
{
    public const int Dockyards = Lore.Dockyards, GanymedeMoon = Lore.Ganymede;
    /// <summary>Room for provinces in the shader of the globe.</summary>
    const int Slots = 48;
    sealed class Sat
    {
        public int Region; public Node3D Node = null!; public MapBody? Moon; public MapStation? Works, Towns; public MapSwarm? Traffic; public MeshInstance3D Ring = null!; public ShaderMaterial Aura = null!;
        /// <summary>Canvas position, canvas pixels per unit, and the size of the whole thing in units.</summary>
        public Vector2 At; public float Unit, Extent, Pop, Hover, Chosen, Spin, Flash; public Color Tint;
    }
    // The globe stands before the camera. Its moons and stations keep their places in front of the camera at rest, so that the camera flies in between them.
    readonly Node3D stage = new() { Visible = false }, moons = new() { Visible = false }; MapBody? body; World? built; bool surface; readonly List<Sat> sats = []; float hold, detail, reveal, chosen; byte[]? ids; int idsWide;
    readonly float[] glowing = new float[Slots]; readonly List<World> recent = []; double nextLoad = 3;
    const float MoonDepth = 2.3f;   // how far before the camera at rest the moons stand, where the middle of the globe is at 5

    /// <summary>The pictures of a world that are not simple textures: who owns which pixel, for the shader and for the mouse, and how far it is to the next border.</summary>
    sealed record Land(byte[] Ids, int Wide, Texture2D Picture, Texture2D? Fields);
    static readonly Dictionary<World, Task<Land>> lands = [];
    static readonly string[] BigFiles = ["_albedo.webp", "_normal.webp", "_ids.png", "_fields.png", "_clouds.webp"];
    static IEnumerable<string> Files(World w) => BigFiles.Select(f => MapArt.Path(MapArt.Of(w).Art + f));
    /// <summary>In the Belt there is no planet, only rocks between the stations.</summary>
    static bool Hollow(World? w) => w == World.Belt; MapRocks? rocks;
    static bool HasSurface(World w) => Lore.Regions.Any(r => r.World == w && !r.Satellite);
    /// <summary>Whether the world on the screen has land, so that its globe can be unrolled into a map.</summary>
    public bool Unrolls => Current is { } w && HasSurface(w);
    int[] MoonsOf(World w) => [.. Lore.Regions.Where(r => r.World == w && r.Satellite && (View == null || r.Id < View.Regions.Count)).Select(r => r.Id)];
    /// <summary>The size of a whole station with its arms, compared with its body.</summary>
    static float ExtentOf(int region) => region switch { Lore.Phobos => 1.88f, Lore.Flaminius => 1.12f, Lore.VenusYards => 1.40f, Lore.Hildas => 1.30f, Dockyards => 2.24f, _ => 1 };

    /// <summary>Fetches the pictures of a world in the background. Those of all worlds stay in memory, unless the graphics card is a weak one.</summary>
    void Preload(World w)
    {
        MapStation.Preload(MoonsOf(w)); if (!HasSurface(w)) return; if (recent.Count == 0 || recent[^1] != w) { recent.Remove(w); recent.Add(w); while (recent.Count > (Settings.LowGraphics ? 2 : 5) && recent[0] != built) { foreach (var f in Files(recent[0])) MapArt.Drop(f); lands.Remove(recent[0]); recent.RemoveAt(0); } }
        string P(string f) => MapArt.Path(MapArt.Of(w).Art + f); foreach (var f in Files(w)) if (f.EndsWith("ids.png")) MapArt.Get<Resource>(f); else MapArt.Get<Texture2D>(f);
        if (lands.ContainsKey(w) || !MapArt.Settled(P("_ids.png")) || !MapArt.Settled(P("_fields.png"))) return;
        var map = MapArt.Get<Resource>(P("_ids.png")) is { } r ? r as Image ?? (r as Texture2D)?.GetImage() : null; var fields = MapArt.Get<Texture2D>(P("_fields.png"));
        lands[w] = Behind.Run(() =>
        {
            if (map == null || fields == null) { var own = MapArt.StandIn(w); map ??= own.Ids; fields ??= ImageTexture.CreateFromImage(own.Fields); }
            if (map.GetFormat() != Image.Format.L8) { map = (Image)map.Duplicate(); map.Convert(Image.Format.L8); }
            return new Land(map.GetData(), map.GetWidth(), ImageTexture.CreateFromImage(map), fields);
        });
    }
    /// <summary>While nothing happens, the pictures of the other worlds of the match are fetched one after another. Then no flight has to wait.</summary>
    void PreloadNext()
    {
        if (clock < nextLoad || trip != null || Playing || View == null || showcase || Settings.LowGraphics) return; nextLoad = clock + .7;
        foreach (var w in Enum.GetValues<World>()) if (HasSurface(w) && Open(w) && w != Current && !lands.ContainsKey(w)) { Preload(w); if (Current is { } here && HasSurface(here)) { recent.Remove(here); recent.Add(here); } return; }
    }

    /// <summary>Makes the 3D objects of a world.</summary>
    void Build(World w)
    {
        if (built == w) return; Unbuild(); built = w; surface = HasSurface(w); hold = 0; unroll.Set(0); var p = solar.Of(w);
        stage.AddChild(body = new MapBody(MapArt.Of(w), surface ? "globe" : "body", true)); body.Follow(p.Body);
        body.Skin.SetShaderParameter(Param.Relief, surface ? MapArt.Of(w).Relief : 0f); if (showcase) body.Skin.SetShaderParameter(Param.DomeCount, 0); // The shields over the cities look like bubbles behind the title.
        detail = reveal = chosen = 0; Preload(w);
        if (surface)
        {
            body.Skin.SetShaderParameter(Param.Lamp, w == World.Luna ? new Color("ffc981") : new Color("ffb861")); body.Skin.SetShaderParameter(Param.AlbedoBig, MapArt.Plain(Colors.Black)); body.Skin.SetShaderParameter(Param.Clouds, MapArt.Plain(Colors.Black));
            body.Skin.SetShaderParameter(Param.NormalBig, MapArt.Plain(new Color(.5f, .5f, 1))); body.Skin.SetShaderParameter(Param.Ids, MapArt.Plain(Colors.White)); body.Skin.SetShaderParameter(Param.Realm, MapArt.Plain(Colors.White)); body.Skin.SetShaderParameter(Param.RealmWas, MapArt.Plain(Colors.White)); body.Skin.SetShaderParameter(Param.Fields, MapArt.Plain(new Color(1, 1, .5f, 0)));
        }
        if (Hollow(w)) { body.Visible = false; moons.AddChild(rocks = new MapRocks()); }
        foreach (int id in MoonsOf(w))
        {
            var s = new Sat { Region = id, Node = new Node3D(), Aura = MapArt.Material("aura", -1), Spin = id * 1.7f, Extent = ExtentOf(id) };
            moons.AddChild(s.Node); s.Node.AddChild(s.Ring = new MeshInstance3D { Mesh = new QuadMesh { Size = new(3.2f, 3.2f) }, MaterialOverride = s.Aura });
            if (id != Lore.Phobos && MapArt.Moon(id) is { } look) { s.Node.AddChild(s.Moon = new MapBody(look, moon: true) { }); }
            if (MapStation.Of(id) is { } model) { s.Node.AddChild(model); if (MapStation.Orbital(id)) s.Works = model; else s.Towns = model; }
            sats.Add(s);
        }
        SetTurn(); dirty = true;
    }
    /// <summary>The boats that come and go around a station.</summary>
    static MapSwarm Busy(Sat s) { var t = new MapSwarm(s.Region switch { Lore.Phobos => 90, Lore.Flaminius => 60, _ => 48 }, s.Extent * .92f); s.Node.AddChild(t); return t; }
    void Unbuild() { DropSights(); body?.QueueFree(); foreach (var s in sats) s.Node.QueueFree(); rocks?.QueueFree(); rocks = null; body = null; built = null; sats.Clear(); ids = null; realm = coming = null; spreading = -1; fresh = true; }

    /// <summary>
    /// Decides how the worlds are drawn. From far away a world is a simple planet. The one that the camera goes to turns into a detailed globe on the way, and back again once it is left.
    /// Everything here follows from where the camera is and fades by itself, so that it is right however often the flight turns around.
    /// </summary>
    void Stages(float dt)
    {
        foreach (var p in solar.Planets) if (p.World is { } w) p.Rest = WorldLens(w, w == built ? Unrolled : 0).Focal * MapGeo.LimbScale; solar.Look(here, lens, Current, trip != null ? built : null, dt);
        if (built is { } b && b != Current)
        {
            // It stays detailed for as long as it is large, unless another one needs its place.
            if (Unrolled < .02f && (Current != null || trip == null || solar.Of(b).Close < .34f)) hold = Math.Max(0, hold - dt / .26f); if (hold == 0 && Current is { } next) Build(next);
        }
        else if (Current is { } w) { Build(w); if (hold > 0 || trip == null || solar.Of(w).Ahead == 1) hold = Math.Min(1, hold + dt / .3f); }   // a flight can begin right beside its goal
        PreloadNext(); Sight(); SetTurn();

        float close = built is { } k && (k == Current || trip != null) ? solar.Of(k).Close : 0; float want = 1 - MapGeo.Smooth(.62f, .95f, close); light = MapGeo.Damp(light, want, 14, dt); if (Math.Abs(light - want) < .004f) light = want; float seen = MapGeo.Ease(hold);
        solar.Show(dt, here, lens, built, seen, surface, light, want); solar.Visible = light > 0 || want > 0 || seen < 1; stage.Visible = moons.Visible = seen > 0; stage.Transform = here;
        if (seen > 0 && built is { } on) { var rest = Front(on, true); parked = new(new Basis(rest.Turn), rest.Camera); moons.Transform = parked; ShowStage(on, close, dt); }
        ShowBelt(dt); NameSights(dt);
    }
    float light = 1;

    // ------------------------------------------------------------ who owns what

    /// <summary>Provinces that still show an earlier owner, because the change has not been played back yet.</summary>
    readonly Dictionary<int, int> was = [];
    Realm? realm, coming; float turnover = 1, spread, spreadTo; int spreading = -1; readonly float[] targets = new float[Slots]; bool fresh = true;

    /// <summary>The owner that the map shows for a province.</summary>
    int OwnerOf(int region) => was.TryGetValue(region, out int o) ? o : View != null && region < View.Regions.Count ? View.Regions[region].Owner : Region.Minor;

    /// <summary>Asks for a new political map if any province of this world has changed hands. ShowOwners puts it on the globe once it is ready.</summary>
    void PaintOwners()
    {
        if (ids == null || built is not { } w) return; var want = new int[Slots]; for (int i = 0; i < Slots; i++) want[i] = i < Lore.Regions.Length && Lore.Regions[i].World == w ? OwnerOf(i) : Region.Minor;
        if (!(coming ?? realm)?.Owner.SequenceEqual(want) ?? true) coming = new Realm(ids, idsWide, want);
    }
    /// <summary>Finds the provinces that the legions of the selected one could move to or attack.</summary>
    void MarkTargets()
    {
        Array.Clear(targets); if (View == null || showcase || !View.IsMine(Selected)) { fresh = true; return; }
        // Asking for a single legion, with nothing else ordered but war and peace, tells whether the way itself is open.
        var wars = Orders.Where(o => o.Kind is OrderKind.DeclareWar or OrderKind.Answer or OrderKind.PressClaim).ToList(); foreach (int j in View.Links(Selected)) if (new Order(OrderKind.March) { From = Selected, Region = j, Amount = 1 } is var o && Checker.Problem(View, wars, o) == null && Checker.Signing(View, wars, o) == null) targets[j] = View.IsMine(j) ? 1 : 2;
        fresh = true;
    }
    void ShowOwners(ShaderMaterial skin, float dt)
    {
        if (coming?.Picture is { } map)
        {
            var old = realm ?? coming; Color[] Tints(int[] owner) => owner.Select(o => o == Region.Minor ? Ui.Neutral.Alpha(0) : OwnerColor(o).Alpha(o == Region.Rebels ? .92f : o == View?.Seat ? .96f : 1)).ToArray();   // the alpha also says who it is, because not every eye tells red from gold
            turnover = realm == null ? 1 : 0; spread = 0; realm = coming; coming = null;
            skin.SetShaderParameter(Param.RealmWas, old.Picture!); skin.SetShaderParameter(Param.OwnersWas, Tints(old.Owner)); skin.SetShaderParameter(Param.Realm, map); skin.SetShaderParameter(Param.Owners, Tints(realm.Owner));
        }
        else if (coming != null) return;
        var front = new Vector4(0, 0, 1, -1);
        if (spreading >= 0)
        {
            // The new color runs outwards from the middle of the province, a little further than its border to reach the bands of its neighbors.
            spread += dt / .75f; var at = Lore.Regions[spreading]; var u = Projection.Unit(MapGeo.Rad(at.Lat), Meridian(at)); front = new(u.X, u.Y, u.Z, (1 - MathF.Pow(1 - Math.Min(spread, 1), 1.6f)) * spreadTo); skin.SetShaderParameter(Param.FrontAt, spreading); if (spread >= 1) { spreading = -1; turnover = 1; front.W = -1; }
        }
        else turnover = Math.Min(1, turnover + dt / .5f);
        skin.SetShaderParameter(Param.Turnover, turnover); skin.SetShaderParameter(Param.Front, front);
    }
    /// <summary>How far the land of a province reaches from its middle, in radians.</summary>
    float ReachOf(int region)
    {
        if (ids == null) return 1; var r = Lore.Regions[region]; var u = Projection.Unit(MapGeo.Rad(r.Lat), Meridian(r)); float least = 1; int tall = ids.Length / idsWide, step = Math.Max(1, idsWide / 256);
        for (int y = step / 2; y < tall; y += step) for (int x = step / 2; x < idsWide; x += step) if (ids[y * idsWide + x] == region) least = Math.Min(least, u.Dot(Projection.Unit(Math.PI * (.5 - (double)y / tall), Math.Tau * ((double)x / idsWide - .5))));
        return MathF.Acos(Math.Clamp(least, -1, 1));
    }

    // ------------------------------------------------------------ where things stand

    /// <summary>Everything about the arrangement of one world: the centre and radius of the globe, the centre and width of the flat map, and a place for each satellite in both.</summary>
    struct Plan { public Vector2 Globe, Map; public float R, Wide, Tall; }
    bool stacked;   // the station stands above the flat map, not beside it
    readonly Vector3[] spotsGlobe = new Vector3[8], spotsMap = new Vector3[8];   // x, y and pixels per unit

    /// <summary>Width of the flat map divided by its height.</summary>
    const float Shape = 180 / Projection.FlatEdge;

    /// <summary>In a narrow space the flat map may grow a third higher than it should be. Every world map does that somewhere.</summary>
    static float Stretch(float room, float wide) => Math.Clamp(room * .98f / (wide / Shape), 1, 1.34f);

    Plan Arrange(World w)
    {
        var c = room; var mid = c.GetCenter(); float W = c.Size.X, H = c.Size.Y, S = Math.Min(W, H); var p = new Plan { Globe = mid, Map = mid, R = S * .455f, Wide = Math.Min(W * .97f, H * .95f * Shape) }; p.Tall = Stretch(H * .95f, p.Wide);
        var here = MoonsOf(w); if (showcase || here.Length == 0) { if (w == World.Saturn) p.R = Math.Min(W * .205f, H * .36f); return p; }
        if (HasSurface(w))
        {
            // One station beside the globe. Try some directions and keep the one that leaves the most room for the planet.
            float extent = ExtentOf(here[0]), best = 0; const float size = .29f, gap = .06f;
            for (float a = 12; a <= 56; a += 4)
            {
                float d = 1 + gap + size, x = d * MathF.Cos(MapGeo.Rad(a)), y = d * MathF.Sin(MapGeo.Rad(a)), right = Math.Max(1, x + size + .03f), top = Math.Max(1, y + size + .03f), r = Math.Min(W * .965f / (1 + right), H * .955f / (1 + top));
                if (r <= best) continue; best = r; p.R = r; p.Globe = mid + new Vector2(-(right - 1) / 2, (top - 1) / 2) * r; spotsGlobe[0] = new(p.Globe.X + x * r, p.Globe.Y - y * r, size * r / extent);
            }
            // The flat map: the station stands above its right end, or beside it on a wide screen.
            // Above the map its marker stands to the left of it, and the station itself hangs over the empty corner, so that all the height is left for the map.
            float v = Math.Clamp(S * .10f, 42, 90), label = -.62f * v, above = Math.Min(W * .97f, (H - 2 * v - label - 14) * Shape), beside = Math.Min((W - 2 * Math.Max(v, 62) - 34) * .985f, H * .95f * Shape);
            stacked = above >= beside; if (stacked) { p.Wide = above; p.Tall = Stretch(H - 2 * v - label - 14, above); float high = above / Shape * p.Tall, tall = 2 * v + label + high; p.Map = new(mid.X, mid.Y - tall / 2 + 2 * v + label + high / 2); spotsMap[0] = new(mid.X + above / 2 - Math.Max(v, 62) - 6, mid.Y - tall / 2 + v, v / extent); }
            else { p.Wide = beside; p.Tall = Stretch(H * .95f, beside); float side = 2 * Math.Max(v, 62) + 34; p.Map = new(mid.X - side / 2, mid.Y); spotsMap[0] = new(p.Map.X + beside / 2 + side / 2 + 4, mid.Y - 34, v / extent); }
            return p;
        }
        // Moons around a gas giant, as fractions of the free space. The last number is the radius of the moon.
        (int Id, float X, float Y, float R)[] at = w == World.Belt ? [(Lore.Hildas, .240f, -.120f, .185f), (Lore.Ceres, -.250f, .085f, .185f)] : w == World.Jupiter
            ? [(Dockyards, .315f, -.200f, .067f), (GanymedeMoon, .315f, -.200f, .067f), (Lore.Io, -.305f, .250f, .080f), (Lore.Europa, -.02f, .262f, .066f), (Lore.Callisto, .345f, .245f, .080f)]
            : [(Lore.Titan, .335f, .225f, .100f), (Lore.Iapetus, -.315f, .245f, .078f), (Lore.Enceladus, .315f, -.30f, .068f)];
        float spare = Math.Clamp(W / H, 1, 1.9f);
        if (Hollow(w)) p.R = .30f * S; else if (w == World.Jupiter) { p.Globe = mid + new Vector2(-.13f * W, -.13f * H); p.R = .305f * S; } else { p.Globe = mid + new Vector2(-.07f * W, -.09f * H); p.R = Math.Min(.172f * W, .235f * S); }
        // The flat arrangement is a plain row, in the order of their orbits.
        int[] row = w == World.Belt ? [Lore.Ceres, Lore.Hildas] : w == World.Jupiter ? [Lore.Io, Lore.Europa, GanymedeMoon, Lore.Callisto] : [Lore.Enceladus, Lore.Titan, Lore.Iapetus]; float step = W / (row.Length + 1.35f), size2 = Math.Min(step * (w == World.Jupiter ? .225f : .27f), H * .13f); if (w == World.Belt) size2 *= .72f;
        p.Map = mid + new Vector2(-W / 2 + step * .20f, -H * .03f); p.Wide = Math.Min(step * .62f, H * .34f) * MathF.Tau;
        // A moon in the lower left corner stays beside the list of orders, with all of its name.
        float corner = LowLeft > 0 ? c.Position.X + LowLeft - clear.Position.X + 60 : 0;
        for (int i = 0; i < here.Length; i++)
        {
            var a = at.First(x => x.Id == here[i]); float x = mid.X + a.X * W * (spare > 1.3f ? 1.3f / spare + .12f : 1); spotsGlobe[i] = new(a.Y > .15f ? Math.Max(x, corner) : x, mid.Y + a.Y * H, a.R * S);
            int k = Array.IndexOf(row, here[i] == Dockyards ? GanymedeMoon : here[i]); spotsMap[i] = new(mid.X - W / 2 + step * (k + 1.32f), mid.Y - H * .03f, size2);
        }
        return p;
    }

    Lens WorldLens(World w, float unrolled)
    {
        var p = Arrange(w); float e = MapGeo.Ease(unrolled), globe = p.R / MapGeo.LimbScale;
        // Gas giants have no map to unroll. They only move aside.
        float flat = HasSurface(w) ? p.Wide / MathF.Tau * (MapGeo.Away - 1) : p.Wide / MathF.Tau / MapGeo.LimbScale;
        return new Lens { View = GetViewportRect().Size, Centre = p.Globe.Lerp(p.Map, e), Focal = MapGeo.LogMix(globe, flat, e) };
    }

    /// <param name="close">How near the camera is, where 1 is its place before this world.</param>
    void ShowStage(World w, float close, float dt)
    {
        if (body == null) return; float e = MapGeo.Ease(Unrolled); LoadGlobe(w); bool stays = w == Current;
        detail = MapGeo.Damp(detail, loadedAll ? 1 : 0, 6, dt); reveal = MapGeo.Damp(reveal, showcase || View == null || !stays || close < .4f ? 0 : 1, stays ? 5 : 9, dt); chosen = MapGeo.Damp(chosen, showcase || !stays || act != null ? 0 : 1, 6, dt);
        body.Turn = turn; var planet = solar.Of(w); body.Hover = planet.Hover; body.Stand(ball, ballSize, Transform3D.Identity); var sun = Sun;
        if (surface)
        {
            ShowOwners(body.Skin, dt); bool lit = fresh; for (int i = 0; i < Slots; i++) { float to = hover.Region == i ? 1 : 0; if (glowing[i] != to) { glowing[i] = MapGeo.Damp(glowing[i], to, 14, dt); lit = true; } }
            if (lit) body.Skin.SetShaderParameter(Param.Lift, glowing); if (fresh) body.Skin.SetShaderParameter(Param.Reach, targets); fresh = false; body.Skin.SetShaderParameter(Param.Blaze, blaze); body.Skin.SetShaderParameter(Param.Dusk, dusk);
            body.Skin.SetShaderParameter(Param.Detail, detail); body.Skin.SetShaderParameter(Param.Reveal, reveal);
            var sel = Selected >= 0 && Selected < Lore.Regions.Length ? Lore.Regions[Selected] : null; body.Skin.SetShaderParameter(Param.Selected, sel != null && sel.World == w && !sel.Satellite ? Selected : -1); body.Skin.SetShaderParameter(Param.SelectedOn, chosen);
            if (sel != null)
            {
                // The grid stands on its point, like the marks, and its dots are always about seven pixels apart.
                double la = MapGeo.Rad(sel.Lat), lo = Meridian(sel); Vector3 east = new((float)Math.Cos(lo), 0, (float)-Math.Sin(lo)), north = new((float)(-Math.Sin(la) * Math.Sin(lo)), (float)Math.Cos(la), (float)(-Math.Sin(la) * Math.Cos(lo))), a = (east + north).Normalized();
                body.Skin.SetShaderParameter(Param.GridA, new Vector4(a.X, a.Y, a.Z, MathF.Pow(2, MathF.Round(MathF.Log2(Math.Max(Per * MathF.PI / 180, .1f) / 7))))); body.Skin.SetShaderParameter(Param.GridB, (north - east).Normalized());
            }
        }
        body.Show(showcase ? planet.Sun.Slerp(Sun, MapGeo.Smooth(.15f, .8f, close)) : planet.Sun, dt, surface ? e : 0);

        Arrange(w); var rest = WorldLens(w, Unrolled); float depth = MoonDepth * planet.Radius; var back = here.AffineInverse() * parked; var even = sun.Lerp(new Vector3(-.25f, .3f, .92f), e * .7f).Normalized();
        ShowSights(w, close, even, dt); var plan = Arrange(w); rocks?.Show(rest.At(plan.Globe, depth), Math.Min(room.Size.X, room.Size.Y) * depth / rest.Focal, sun, MapGeo.Smooth(.45f, .95f, close) * hold * (1 - .75f * e), dt);
        for (int i = 0; i < sats.Count; i++)
        {
            var s = sats[i]; s.Pop = stays && close > .3f ? Math.Min(1, s.Pop + dt * (2.0f - i * .15f)) : Math.Max(0, s.Pop - dt * 2.6f); float pop = MapGeo.Ease(s.Pop) * (1 + .12f * MathF.Sin(MathF.PI * s.Pop)); s.Hover = MapGeo.Damp(s.Hover, hover.Region == s.Region ? 1 : 0, 14, dt); s.Chosen = MapGeo.Damp(s.Chosen, Selected == s.Region && !showcase ? 1 : 0, 10, dt);
            var spot = spotsGlobe[i].Lerp(spotsMap[i], e); s.Node.Visible = !showcase && s.Pop > 0; if (showcase) continue;
            var centre = rest.At(new(spot.X, spot.Y), depth); float size = Math.Max(spot.Z, 1) * depth / rest.Focal, scale = size * Math.Max(pop, .01f); var seen = back * centre; s.At = lens.Screen(seen); s.Unit = size * lens.Focal / Math.Max(-seen.Z, .01f); s.Spin += dt * (s.Works != null ? .05f : .09f);
            if (s.Moon is { } m)
            {
                m.Turn = new Projection { Bend = 1, Lon = -s.Spin * .6, Lat = .22 }; m.Hover = s.Hover * .6f; m.Stand(centre, scale, Transform3D.Identity); m.Show(even, dt);
                s.Towns?.Stand(centre, new Basis(Vector3.Back, m.Look.Roll) * new Basis(Vector3.Right, (float)m.Turn.Lat) * new Basis(Vector3.Up, -(float)m.Turn.Lon), scale, even, s.Hover * .5f, dt);
            }
            if (s.Works is { } works)
            {
                // The yards at Venus and Ganymede are long, so they only sway. The round ones keep turning.
                var tilt = s.Region switch { Lore.Phobos => new Vector3(.36f, 0, -.30f), Lore.Flaminius => new Vector3(.40f, 0, .20f), Lore.VenusYards => new Vector3(.62f, 0, .22f), _ => new Vector3(.42f, 0, .32f) }; float a = s.Region switch { Lore.VenusYards => .40f + .35f * MathF.Sin(s.Spin * 1.4f), Dockyards => -.95f + .45f * MathF.Sin(s.Spin * 1.2f), _ => s.Spin };
                works.Stand(centre, Basis.FromEuler(tilt, EulerOrder.Zxy) * new Basis(Vector3.Up, a), scale, even, s.Hover, dt); s.Traffic ??= Busy(s); s.Traffic.Fly(centre, scale, even, pop, s.Spin * .3f);
            }
            // The ring of its owner stands a little behind it. It is a mark on the map, so it goes when the camera flies up close.
            float push = 1 + s.Extent * scale * 1.1f / depth, ring = (s.Works != null ? s.Extent * 1.05f : 1.24f) * scale * push; s.Ring.Basis = Basis.FromScale(Vector3.One * ring); s.Ring.Position = centre * push;
            s.Flash = MapGeo.Damp(s.Flash, 0, 3.5f, dt); int own = OwnerOf(s.Region); var tint = OwnerColor(own); s.Tint = s.Tint.A == 0 ? tint : s.Tint.Lerp(tint, 1 - MathF.Exp(-6 * dt));
            float far = 1 - MapGeo.Smooth(1.5f, 2.6f, s.Unit / Math.Max(spot.Z, 1) / MathF.Exp((float)zoom.X)); s.Aura.SetShaderParameter(Param.Owner, s.Tint); s.Aura.SetShaderParameter(Param.Strength, ((own == Region.Minor ? .55f : 1.25f) + s.Flash * 2.5f) * pop * far); s.Aura.SetShaderParameter(Param.Hover, s.Hover); s.Aura.SetShaderParameter(Param.Selected, s.Chosen * far); s.Aura.SetShaderParameter(Param.Pixel, 1f / Math.Max(ring / depth * rest.Focal * MathF.Exp((float)zoom.X) / push, 1));
        }
    }
    bool loadedAll; Vector4 blaze = new(0, 0, 1, 0); float dusk;

    /// <summary>Hands the large pictures to the globe once all of them are there.</summary>
    void LoadGlobe(World w)
    {
        if (!surface) { loadedAll = true; return; }
        if (ids != null) return; loadedAll = false; Preload(w); string art = MapArt.Of(w).Art; string P(string f) => MapArt.Path(art + f);
        var albedo = MapArt.Get<Texture2D>(P("_albedo.webp")); var normal = MapArt.Get<Texture2D>(P("_normal.webp")); if (!MapArt.Settled(P("_albedo.webp")) || !MapArt.Settled(P("_normal.webp"))) return;
        if (!lands.TryGetValue(w, out var work) || !work.IsCompleted) return; if (work.IsFaulted) { GD.PushWarning(work.Exception!.ToString()); lands[w] = Task.FromResult(new Land(new byte[32], 8, MapArt.Plain(Colors.White), null)); return; }
        var land = work.Result; ids = land.Ids; idsWide = land.Wide; var skin = body!.Skin; skin.SetShaderParameter(Param.Ids, land.Picture); if (land.Fields != null) skin.SetShaderParameter(Param.Fields, land.Fields);
        skin.SetShaderParameter(Param.AlbedoBig, albedo ?? MapArt.Get<Texture2D>(MapArt.SmallPath(art)) ?? MapArt.Plain(body.Look.Air.Darkened(.45f))); if (normal != null) skin.SetShaderParameter(Param.NormalBig, normal); loadedAll = dirty = true; PaintOwners();
    }

    /// <summary>The province at a point on the ground.</summary>
    int Ground(double la, double lo)
    {
        if (!surface || built is not { } w) return -1; int count = View?.Regions.Count ?? Lore.Regions.Length;
        if (ids != null)
        {
            int iw = idsWide, ih = ids.Length / iw, x = (int)Math.Floor((Projection.Wrap(lo) / Math.Tau + .5) * iw), y = (int)Math.Floor((.5 - la / Math.PI) * ih); int id = ids[Math.Clamp(y, 0, ih - 1) * iw + Math.Clamp(x, 0, iw - 1)];
            return id < count && Lore.Regions[id].World == w ? id : -1;
        }
        var u = Projection.Unit(la, lo); return Lore.Regions.Take(count).Where(r => r.World == w && !r.Satellite).MaxBy(r => u.Dot(Projection.Unit(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon))))?.Id ?? -1;
    }
}
