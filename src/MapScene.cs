using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The world on the screen in 3D: where the planet, its moons and its stations stand, and their pictures.</summary>
public partial class MapStage
{
    public const int Dockyards = 31, GanymedeMoon = 32;
    sealed class Sat
    {
        public int Region; public Node3D Node = null!; public MapBody? Moon; public MeshInstance3D? Works; public ShaderMaterial? Metal; public MeshInstance3D Ring = null!; public ShaderMaterial Aura = null!;
        /// <summary>Canvas position, canvas pixels per unit, and the size of the whole thing in units.</summary>
        public Vector2 At; public float Unit, Extent, Pop, Hover, Chosen, Spin, Flash; public Color Tint;
    }
    Node3D? stage; MapBody? body; World? built; bool surface; readonly List<Sat> sats = []; float detail, reveal, chosen; byte[]? ids; int idsWide; Task<(Image Ids, Image Fields)>? standIn;
    readonly float[] glowing = new float[40]; readonly List<World> recent = [];

    static readonly string[] BigFiles = ["_albedo.webp", "_normal.webp", "_ids.png", "_fields.png", "_clouds.webp"];
    static IEnumerable<string> Files(World w) => BigFiles.Select(f => MapArt.Path(MapArt.Of(w).Art + f));
    static bool HasSurface(World w) => Lore.Regions.Any(r => r.World == w && !r.Satellite);
    static void Preload(World w) { if (HasSurface(w)) foreach (var f in Files(w)) if (f.EndsWith("ids.png")) MapArt.Get<Image>(f); else MapArt.Get<Texture2D>(f); }

    /// <summary>Makes the 3D objects of a world. They stay hidden until the flight there ends.</summary>
    void Build(World w)
    {
        if (built == w) return; Unbuild(); built = w; surface = HasSurface(w);
        space.AddChild(stage = new Node3D { Visible = false }); stage.AddChild(body = new MapBody(MapArt.Of(w), surface ? "globe" : "body", true) { Position = new(0, 0, -(MapGeo.Away - 1)) });
        body.Skin.SetShaderParameter(Param.Relief, surface ? MapArt.Of(w).Relief : 0f); detail = reveal = chosen = 0; Preload(w);
        recent.Remove(w); recent.Add(w); while (recent.Count > 2) { foreach (var f in Files(recent[0])) MapArt.Drop(f); recent.RemoveAt(0); }
        if (surface)
        {
            body.Skin.SetShaderParameter(Param.Lamp, w == World.Luna ? new Color("ffe2b0") : new Color("ffb861")); body.Skin.SetShaderParameter(Param.AlbedoBig, MapArt.Plain(Colors.Black)); body.Skin.SetShaderParameter(Param.Clouds, MapArt.Plain(Colors.Black));
            body.Skin.SetShaderParameter(Param.NormalBig, MapArt.Plain(new Color(.5f, .5f, 1))); body.Skin.SetShaderParameter(Param.Ids, MapArt.Plain(Colors.White)); body.Skin.SetShaderParameter(Param.Realm, MapArt.Plain(Colors.White)); body.Skin.SetShaderParameter(Param.RealmWas, MapArt.Plain(Colors.White)); body.Skin.SetShaderParameter(Param.Fields, MapArt.Plain(new Color(1, 1, .5f, 0)));
        }
        foreach (var r in Lore.Regions.Where(r => r.World == w && r.Satellite && (View == null || r.Id < View.Regions.Count)))
        {
            var s = new Sat { Region = r.Id, Node = new Node3D(), Aura = MapArt.Material("aura", -1), Spin = r.Id * 1.7f, Extent = r.Id switch { 12 => 1.88f, 18 => 1.12f, 27 => 1.40f, Dockyards => 2.24f, _ => 1 } };
            stage.AddChild(s.Node); s.Node.AddChild(s.Ring = new MeshInstance3D { Mesh = new QuadMesh { Size = new(3.2f, 3.2f) }, MaterialOverride = s.Aura });
            if (MapArt.Moon(r.Id) is { } look) { s.Node.AddChild(s.Moon = new MapBody(look, moon: true) { }); s.Moon.Skin.SetShaderParameter(Param.Lump, r.Id == 12 ? 1f : 0f); }
            if (MapStation.Of(r.Id) is { } mesh) { s.Metal = MapArt.Material("station"); s.Metal.SetShaderParameter(Param.Sun, MapGeo.Sun); s.Node.AddChild(s.Works = new MeshInstance3D { Mesh = mesh, MaterialOverride = s.Metal }); }
            sats.Add(s);
        }
    }
    void Unbuild() { stage?.QueueFree(); stage = null; body = null; built = null; sats.Clear(); ids = null; standIn = null; realm = coming = null; spreading = -1; fresh = true; }

    void Enter(World w, Leg? l)
    {
        Build(w); (lon, lat) = l != null ? (l.Lon1, l.Lat1) : Facing(w); toLon = toLat = null; spin = Vector2.Zero; zoom = toZoom = 1; unroll = 0; ink = 0; outward = 0; turn = new() { Bend = 1, Lon = lon, Lat = lat }; stage!.Visible = true; solar.Visible = false;
        if (l == null) { foreach (var s in sats) s.Pop = 1; if (Flat && !showcase) { unroll = 1; lon = MapGeo.Rad(MapArt.Of(w).FlatLon); lat = 0; } }
        else skyFrom = skyFrom * pose.Facing * Basis.FromEuler(new((float)-lat * .13f, (float)-lon * .13f, 0)).Transposed();
        dirty = true;
    }
    void Leave(World w) { if (!Flat) kept[w] = (Projection.Wrap(lon), lat); if (stage != null) stage.Visible = false; solar.Visible = true; ink = 0; hover = Hot.None; }

    // ------------------------------------------------------------ who owns what

    /// <summary>Provinces that still show an earlier owner, because the change has not been played back yet.</summary>
    readonly Dictionary<int, int> was = [];
    Realm? realm, coming; float turnover = 1, spread, spreadTo; int spreading = -1; readonly float[] targets = new float[40]; bool fresh = true;

    /// <summary>The owner that the map shows for a province.</summary>
    int OwnerOf(int region) => was.TryGetValue(region, out int o) ? o : View != null && region < View.Regions.Count ? View.Regions[region].Owner : Region.Minor;

    /// <summary>Asks for a new political map if any province of this world has changed hands. ShowOwners puts it on the globe once it is ready.</summary>
    void PaintOwners()
    {
        if (ids == null || built is not { } w) return; var want = new int[40]; for (int i = 0; i < 40; i++) want[i] = i < Lore.Regions.Length && Lore.Regions[i].World == w ? OwnerOf(i) : Region.Minor;
        if (!(coming ?? realm)?.Owner.SequenceEqual(want) ?? true) coming = new Realm(ids, idsWide, want);
    }
    /// <summary>Finds the provinces that the legions of the selected one could move to or attack.</summary>
    void MarkTargets()
    {
        Array.Clear(targets); if (View == null || showcase || !View.IsMine(Selected)) { fresh = true; return; }
        // Asking for a single legion, with nothing else ordered but wars, tells whether the way itself is open.
        var wars = Orders.Where(o => o.Kind == OrderKind.DeclareWar).ToList(); foreach (int j in View.Links(Selected)) if (Checker.Problem(View, wars, new Order(OrderKind.March) { From = Selected, Region = j, Amount = 1 }) == null) targets[j] = View.IsMine(j) ? 1 : 2;
        fresh = true;
    }
    void ShowOwners(ShaderMaterial skin, float dt)
    {
        if (coming?.Picture is { } map)
        {
            var old = realm ?? coming; Color[] Tints(int[] owner) => owner.Select(o => o == Region.Minor ? Ui.Neutral.Alpha(0) : OwnerColor(o)).ToArray(); turnover = realm == null ? 1 : 0; spread = 0; realm = coming; coming = null;
            skin.SetShaderParameter(Param.RealmWas, old.Picture!); skin.SetShaderParameter(Param.OwnersWas, Tints(old.Owner)); skin.SetShaderParameter(Param.Realm, map); skin.SetShaderParameter(Param.Owners, Tints(realm.Owner));
        }
        else if (coming != null) return;
        var front = new Vector4(0, 0, 1, -1);
        if (spreading >= 0)
        {
            // The new color runs outwards from the middle of the province, a little further than its border to reach the bands of its neighbors.
            spread += dt / .75f; var at = Lore.Regions[spreading]; var u = Projection.Unit(MapGeo.Rad(at.Lat), MapGeo.Rad(at.Lon)); front = new(u.X, u.Y, u.Z, (1 - MathF.Pow(1 - Math.Min(spread, 1), 1.6f)) * spreadTo); skin.SetShaderParameter(Param.FrontAt, spreading); if (spread >= 1) { spreading = -1; turnover = 1; front.W = -1; }
        }
        else turnover = Math.Min(1, turnover + dt / .5f);
        skin.SetShaderParameter(Param.Turnover, turnover); skin.SetShaderParameter(Param.Front, front);
    }
    /// <summary>How far the land of a province reaches from its middle, in radians.</summary>
    float ReachOf(int region)
    {
        if (ids == null) return 1; var r = Lore.Regions[region]; var u = Projection.Unit(MapGeo.Rad(r.Lat), MapGeo.Rad(r.Lon)); float least = 1; int tall = ids.Length / idsWide, step = Math.Max(1, idsWide / 256);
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
        if (showcase || sats.Count == 0) { if (w == World.Saturn) p.R = Math.Min(W * .205f, H * .36f); return p; }
        if (HasSurface(w))
        {
            // One station beside the globe. Try some directions and keep the one that leaves the most room for the planet.
            var s = sats[0]; float best = 0; const float size = .29f, gap = .06f;
            for (float a = 12; a <= 56; a += 4)
            {
                float d = 1 + gap + size, x = d * MathF.Cos(MapGeo.Rad(a)), y = d * MathF.Sin(MapGeo.Rad(a)), right = Math.Max(1, x + size + .03f), top = Math.Max(1, y + size + .03f), r = Math.Min(W * .965f / (1 + right), H * .955f / (1 + top));
                if (r <= best) continue; best = r; p.R = r; p.Globe = mid + new Vector2(-(right - 1) / 2, (top - 1) / 2) * r; spotsGlobe[0] = new(p.Globe.X + x * r, p.Globe.Y - y * r, size * r / s.Extent);
            }
            // The flat map: the station stands above its right end, or beside it on a wide screen.
            // Above the map its marker stands to the left of it, so that all the height is left for the map.
            float v = Math.Clamp(S * .10f, 42, 90), label = 26, above = Math.Min(W * .97f, (H - 2 * v - label - 14) * Shape), beside = Math.Min((W - 2 * Math.Max(v, 62) - 34) * .985f, H * .95f * Shape);
            stacked = above >= beside; if (stacked) { p.Wide = above; p.Tall = Stretch(H - 2 * v - label - 14, above); float high = above / Shape * p.Tall, tall = 2 * v + label + high; p.Map = new(mid.X, mid.Y - tall / 2 + 2 * v + label + high / 2); spotsMap[0] = new(mid.X + above / 2 - Math.Max(v, 62) - 6, mid.Y - tall / 2 + v, v / s.Extent); }
            else { p.Wide = beside; p.Tall = Stretch(H * .95f, beside); float side = 2 * Math.Max(v, 62) + 34; p.Map = new(mid.X - side / 2, mid.Y); spotsMap[0] = new(p.Map.X + beside / 2 + side / 2 + 4, mid.Y - 34, v / s.Extent); }
            return p;
        }
        // Moons around a gas giant, as fractions of the free space. The last number is the radius of the moon.
        (int Id, float X, float Y, float R)[] at = w == World.Jupiter
            ? [(Dockyards, .315f, -.205f, .062f), (GanymedeMoon, .315f, -.205f, .062f), (33, -.385f, .235f, .064f), (34, -.02f, .315f, .056f), (35, .345f, .255f, .066f)]
            : [(36, .335f, .235f, .088f), (37, -.37f, .275f, .060f), (38, .315f, -.30f, .052f)];
        float spare = Math.Clamp(W / H, 1, 1.9f);
        if (w == World.Jupiter) { p.Globe = mid + new Vector2(-.13f * W, -.10f * H); p.R = .315f * S; } else { p.Globe = mid + new Vector2(-.07f * W, -.09f * H); p.R = Math.Min(.172f * W, .235f * S); }
        // The flat arrangement is a plain row, in the order of their orbits.
        int[] row = w == World.Jupiter ? [33, 34, GanymedeMoon, 35] : [38, 36, 37]; float step = W / (row.Length + 1.35f), size2 = Math.Min(step * (w == World.Jupiter ? .225f : .27f), H * .13f);
        p.Map = mid + new Vector2(-W / 2 + step * .20f, -H * .03f); p.Wide = Math.Min(step * .62f, H * .34f) * MathF.Tau;
        for (int i = 0; i < sats.Count; i++)
        {
            var a = at.First(x => x.Id == sats[i].Region); spotsGlobe[i] = new(mid.X + a.X * W * (spare > 1.3f ? 1.3f / spare + .12f : 1), mid.Y + a.Y * H, a.R * S);
            int k = Array.IndexOf(row, sats[i].Region == Dockyards ? GanymedeMoon : sats[i].Region); spotsMap[i] = new(mid.X - W / 2 + step * (k + 1.32f), mid.Y - H * .03f, size2);
        }
        return p;
    }

    Lens WorldLens(World w, float unrolled, float zoomed)
    {
        var p = Arrange(w); float e = MapGeo.Ease(unrolled), globe = p.R / MapGeo.LimbScale;
        // Gas giants have no map to unroll. They only move aside.
        float flat = HasSurface(w) ? p.Wide / MathF.Tau * (MapGeo.Away - 1) : p.Wide / MathF.Tau / MapGeo.LimbScale;
        return new Lens { View = GetViewportRect().Size, Centre = p.Globe.Lerp(p.Map, e), Focal = MapGeo.LogMix(globe, flat, e) * zoomed };
    }

    void ShowStage(World w, float dt)
    {
        if (stage == null || body == null) return; float e = MapGeo.Ease(unroll); LoadGlobe(w);
        detail = MapGeo.Damp(detail, loadedAll ? 1 : 0, 6, dt); reveal = MapGeo.Damp(reveal, showcase || View == null ? 0 : 1, 7, dt); chosen = MapGeo.Damp(chosen, showcase ? 0 : 1, 6, dt);
        body.Turn = surface ? turn : new Projection { Bend = 1, Lon = lon, Lat = lat }; var sun = MapGeo.Sun; if (!surface) lon -= dt * .02;
        body.Basis = new Basis(Vector3.Back, body.Look.Roll);
        if (surface)
        {
            ShowOwners(body.Skin, dt); bool lit = fresh; for (int i = 0; i < 40; i++) { float to = hover.Region == i ? 1 : 0; if (glowing[i] != to) { glowing[i] = MapGeo.Damp(glowing[i], to, 14, dt); lit = true; } }
            if (lit) body.Skin.SetShaderParameter(Param.Lift, glowing); if (fresh) body.Skin.SetShaderParameter(Param.Reach, targets); fresh = false; body.Skin.SetShaderParameter(Param.Blaze, blaze); body.Skin.SetShaderParameter(Param.Dusk, dusk);
            body.Skin.SetShaderParameter(Param.Detail, detail); body.Skin.SetShaderParameter(Param.Reveal, reveal);
            var sel = Selected >= 0 && Selected < Lore.Regions.Length ? Lore.Regions[Selected] : null; body.Skin.SetShaderParameter(Param.Selected, sel != null && sel.World == w && !sel.Satellite ? Selected : -1); body.Skin.SetShaderParameter(Param.SelectedOn, chosen);
        }
        body.Show(sun, dt, surface ? e : 0);

        Arrange(w); const float depth = 2.3f; var even = sun.Lerp(new Vector3(-.25f, .3f, .92f), e * .7f).Normalized();
        for (int i = 0; i < sats.Count; i++)
        {
            var s = sats[i]; s.Pop = Math.Min(1, s.Pop + dt * (2.6f - i * .15f)); float pop = MapGeo.Ease(s.Pop) * (1 + .12f * MathF.Sin(MathF.PI * s.Pop)); s.Hover = MapGeo.Damp(s.Hover, hover.Region == s.Region ? 1 : 0, 14, dt); s.Chosen = MapGeo.Damp(s.Chosen, Selected == s.Region && !showcase ? 1 : 0, 10, dt);
            var spot = spotsGlobe[i].Lerp(spotsMap[i], e); s.At = new(spot.X, spot.Y); s.Unit = Math.Max(spot.Z, 1); s.Node.Visible = !showcase; if (showcase) continue;
            var centre = lens.At(s.At, depth); float scale = s.Unit * depth / lens.Focal * Math.Max(pop, .01f); s.Spin += dt * (s.Works != null ? .05f : .09f);
            if (s.Moon is { } m)
            {
                m.Turn = new Projection { Bend = 1, Lon = -s.Spin * .6, Lat = .22 }; m.Hover = s.Hover * .6f; m.Stand(centre, scale, Transform3D.Identity); m.Show(even, dt);
            }
            if (s.Works is { } works)
            {
                // The yards at Venus are long, so they only sway. The round ones keep turning.
                var tilt = s.Region switch { 12 => new Vector3(.36f, 0, -.30f), 18 => new Vector3(.40f, 0, .20f), 27 => new Vector3(.62f, 0, .22f), _ => new Vector3(.42f, 0, .32f) }; float a = s.Region == 27 ? .40f + .35f * MathF.Sin(s.Spin * 1.4f) : s.Spin;
                var turned = Basis.FromEuler(tilt, EulerOrder.Zxy) * new Basis(Vector3.Up, a); works.Basis = MapBody.Unstretched(centre) * turned * Basis.FromScale(Vector3.One * scale); works.Position = centre; s.Metal!.SetShaderParameter(Param.Hover, s.Hover); s.Metal.SetShaderParameter(Param.Turn, turned);
            }
            // The ring of its owner stands a little behind it.
            float push = 1 + s.Extent * scale * 1.1f / depth, ring = (s.Works != null ? s.Extent * 1.05f : 1.24f) * scale * push; s.Ring.Basis = Basis.FromScale(Vector3.One * ring); s.Ring.Position = centre * push;
            s.Flash = MapGeo.Damp(s.Flash, 0, 3.5f, dt); int own = OwnerOf(s.Region); var tint = OwnerColor(own); s.Tint = s.Tint.A == 0 ? tint : s.Tint.Lerp(tint, 1 - MathF.Exp(-6 * dt));
            s.Aura.SetShaderParameter(Param.Owner, s.Tint); s.Aura.SetShaderParameter(Param.Strength, ((own == Region.Minor ? .55f : 1.25f) + s.Flash * 2.5f) * pop); s.Aura.SetShaderParameter(Param.Hover, s.Hover); s.Aura.SetShaderParameter(Param.Selected, s.Chosen); s.Aura.SetShaderParameter(Param.Pixel, 1f / Math.Max(ring / depth * lens.Focal / push, 1));
        }
    }
    bool loadedAll; Vector4 blaze = new(0, 0, 1, 0); float dusk;

    /// <summary>Hands the large pictures to the globe once all of them are there.</summary>
    void LoadGlobe(World w)
    {
        if (!surface) { loadedAll = true; return; }
        if (ids != null) return; loadedAll = false; string art = MapArt.Of(w).Art; string P(string f) => MapArt.Path(art + f);
        var albedo = MapArt.Get<Texture2D>(P("_albedo.webp")); var normal = MapArt.Get<Texture2D>(P("_normal.webp")); var picture = MapArt.Get<Resource>(P("_ids.png")); var fields = MapArt.Get<Texture2D>(P("_fields.png"));
        foreach (var f in BigFiles) if (!f.StartsWith("_clouds") && !MapArt.Settled(P(f))) return;
        var map = picture as Image ?? (picture as Texture2D)?.GetImage(); var field = fields;
        if (map == null || field == null)
        {
            standIn ??= Task.Run(() => MapArt.StandIn(w)); if (!standIn.IsCompleted) return;
            if (standIn.IsFaulted) map ??= Image.CreateEmpty(8, 4, false, Image.Format.L8); else { map ??= standIn.Result.Ids; field ??= ImageTexture.CreateFromImage(standIn.Result.Fields); }
        }
        if (map.GetFormat() != Image.Format.L8) { map = (Image)map.Duplicate(); map.Convert(Image.Format.L8); }
        ids = map.GetData(); idsWide = map.GetWidth(); var skin = body!.Skin; skin.SetShaderParameter(Param.Ids, ImageTexture.CreateFromImage(map)); if (field != null) skin.SetShaderParameter(Param.Fields, field);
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
