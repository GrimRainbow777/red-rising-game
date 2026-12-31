using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// Landmarks: places that can be looked at but never held. They have a small name and a card for the pointer, and they take no part in clicks, flights or the rules.
/// Some stand beside a world like its moons, and one floats above the ice of Mars.
/// </summary>
public partial class MapStage
{
    /// <param name="Spot">Beside a globe with a surface: radii to the right and up from its middle. Beside a gas giant: fractions of the free space from its middle.</param>
    /// <param name="Size">Compared with the globe, or with the smaller side of the free space.</param>
    /// <param name="Over">Latitude and longitude, for a place that floats above the ground.</param>
    sealed record LandmarkInfo(string Art, World Home, string Name, string Kind, string Text, Vector2 Spot, float Size, Vector2? Over = null);
    static readonly LandmarkInfo[] landmarks =
    [
        new("deimos", World.Mars, "Deimos", "Base of the Martian Navy", "The small moon of Mars is a fortress with an anchorage. Its guns answer to the ArchGovernor's fleet, and they stay silent while the Houses quarrel over the ground below.", new(1.23f, -.72f), .080f),
        new("hold", World.Mars, "Asgard", "Black station above the southern ice", "The Obsidian clans in the stone Spires below look up and believe that gods live here. It belongs to the Society, and no House may land.", default, .058f, new(-58, 112)),
        new("rhea", World.Saturn, "Rhea", "A dead moon", "Fifty million people lived here until the fleets of Luna burned it. Nothing can be taken from it now, and every city of Saturn still has it in its sky.", new(-.035f, .355f), .046f),
    ];
    sealed class Landmark { public LandmarkInfo Info = null!; public Node3D? Node; public MapStation? Works; public MapBody? Moon; public Label Name = null!; public Vector2 At; public float Below = 1.25f, Px, Pop, Hover, Spin; }
    readonly List<Landmark> sights = []; Landmark? watched;

    void MakeSights()
    {
        foreach (var info in landmarks)
        {
            // Quieter than the name of a province: nobody can hold it.
            var name = Kit.Label(info.Name, 13, White, Ui.Head); name.MouseFilter = MouseFilterEnum.Ignore; name.Visible = false; name.AddThemeColorOverride("font_outline_color", Night.Alpha(.75f)); name.AddThemeConstantOverride("outline_size", 6); AddChild(name); sights.Add(new Landmark { Info = info, Name = name, Spin = sights.Count * 1.3f });
        }
    }
    /// <summary>Makes the model the first time it is needed. Until its files are loaded there is nothing to see.</summary>
    Node3D? Stand(Landmark s, Node3D parent)
    {
        if (s.Node == null)
        {
            if (s.Info.Art == "rhea") { if (MapArt.Get<Texture2D>(MapArt.Path("rhea_albedo.webp")) == null) return null; s.Node = s.Moon = new MapBody(MapArt.Rhea, moon: true); }
            else if (MapStation.Named(s.Info.Art) is { } works) s.Node = s.Works = works;
            if (s.Node == null) return null; parent.AddChild(s.Node);
        }
        else if (s.Node.GetParent() != parent) s.Node.Reparent(parent, false);
        return s.Node;
    }
    /// <summary>The landmarks of a world leave together with its globe. The next one has a new globe to stand on.</summary>
    void DropSights() { foreach (var s in sights) { s.Node?.QueueFree(); s.Node = s.Works = null; s.Moon = null; s.Pop = 0; s.Px = 0; } }

    void ShowSights(World w, float close, Vector3 sun, float dt)
    {
        var plan = Arrange(w); float e = MapGeo.Ease(Unrolled), depth = MoonDepth * solar.Of(w).Radius; var rest = WorldLens(w, 0); var back = here.AffineInverse() * parked;
        foreach (var s in sights)
        {
            if (s.Info.Home != w) continue; var info = s.Info; bool on = w == Current && close > .3f && !showcase && e < .5f; s.Pop = Math.Clamp(s.Pop + (on ? dt * 1.8f : -dt * 2.6f), 0, 1); float pop = MapGeo.Ease(s.Pop);
            if (Stand(s, info.Over != null ? body! : moons) is not { } node) continue; node.Visible = pop > .01f; s.Px = 0; if (!node.Visible) continue; s.Spin += dt * .05f;
            if (info.Over is { } at)
            {
                turn.Place(MapGeo.Rad(at.X), MapGeo.Rad(at.Y), .115, out var pos, out var up); var spin = Basis.Identity.Rotated(Vector3.Up, s.Spin); var side = up.Cross(Vector3.Back).Normalized();
                // From straight above a tower is only a dot. So its uprights lean, as on an old map, and its floors stay level.
                float push = Math.Min((.95f - up.Y) * MapGeo.Smooth(.25f, .6f, up.Z) / Math.Max(1 - up.Y * up.Y, .1f), 2.2f); var lean = up + (Vector3.Up - up * up.Y) * push;
                s.Works!.Perch(pos, new Basis(side, lean, side.Cross(up)) * spin, info.Size * pop * MapGeo.Smooth(.0f, .12f, up.Z), sun, s.Hover, dt); node.Visible = up.Z > .01f; var eye = here.AffineInverse() * node.GlobalPosition; s.At = lens.Screen(eye); s.Below = 1.1f + 1.1f * up.Z; s.Px = up.Z > .12f ? info.Size * ballSize * lens.Focal / Math.Max(-eye.Z, .01f) : 0;
            }
            else
            {
                var spot = surface ? plan.Globe + new Vector2(info.Spot.X, -info.Spot.Y) * plan.R : room.GetCenter() + info.Spot * room.Size; float px = info.Size * (surface ? plan.R : Math.Min(room.Size.X, room.Size.Y));
                var centre = rest.At(spot, depth); float size = px * depth / rest.Focal; var seen = back * centre; s.At = lens.Screen(seen); s.Px = size * lens.Focal / Math.Max(-seen.Z, .01f);
                if (s.Moon is { } m) { m.Turn = new Projection { Bend = 1, Lon = -s.Spin * .6, Lat = .2 }; m.Hover = s.Hover; m.Stand(centre, size * pop, Transform3D.Identity); m.Show(sun, dt); }
                else s.Works!.Stand(centre, Basis.FromEuler(new Vector3(.38f, 0, .24f), EulerOrder.Zxy) * new Basis(Vector3.Up, s.Spin), size * pop, sun, s.Hover, dt);
            }
        }
    }
    /// <summary>The two stations of the Belt in the view of the Solar System: degrees from the middle of their world, distance from the Sun, and size.</summary>
    sealed class Post(int region, float off, float orbit, float size) { public readonly int Region = region; public readonly float Off = off, Orbit = orbit, Size = size; public MapBody? Moon; public MapStation? Works; public float Spin = region; }
    readonly Post[] posts = [new(Lore.Hildas, 4.6f, 11.75f, .30f), new(Lore.Ceres, -3.4f, 11.0f, .25f)];
    void ShowBelt(float dt)
    {
        var belt = solar.Of(World.Belt); var back = here.AffineInverse(); float shine = Hollow(Current) && stage.Visible ? 0 : light * belt.Here;   // from close by, the stage shows both itself
        foreach (var s in posts)
        {
            if (shine > .02f && s.Moon == null && s.Works == null) { if (MapArt.Moon(s.Region) is { } look) moonsFar.AddChild(s.Moon = new MapBody(look, moon: true)); else if (MapStation.Orbital(s.Region) && MapStation.Named("hilda") is { } works) moonsFar.AddChild(s.Works = works); }
            if (((Node3D?)s.Moon ?? s.Works) is not { } node) continue; float a = MathF.Atan2(belt.Centre.Z, belt.Centre.X) + MapGeo.Rad(s.Off); var centre = new Vector3(MathF.Cos(a), .02f, MathF.Sin(a)) * s.Orbit; var seen = back * centre; float size = s.Size * belt.Radius / belt.Size, clear = shine * MapSolar.InFront(seen, size); node.Visible = clear > .02f; if (!node.Visible) continue; s.Spin += dt * .12f;
            moonsFar.Transform = here; float dim = belt.InMatch ? 1 : .34f; var toSun = (here.Basis.Inverse() * -centre.Normalized() + new Vector3(0, .25f, .85f)).Normalized();
            if (s.Moon is { } m) { m.Turn = new Projection { Bend = 1, Lon = -s.Spin * .6, Lat = .2 }; m.Hover = belt.Hover; m.Dim = dim; m.Light = clear; m.Stand(seen, size, Transform3D.Identity); m.Show(toSun, dt); }
            else s.Works!.Stand(seen, Basis.FromEuler(new Vector3(.45f, 0, .35f), EulerOrder.Zxy) * new Basis(Vector3.Up, s.Spin), size, toSun, belt.Hover, dt, clear * dim);
        }
    }
    readonly Node3D moonsFar = new();

    /// <summary>Puts the names in their places. Names of landmarks give way to everything else on the map.</summary>
    void NameSights(float dt)
    {
        foreach (var s in sights)
        {
            // Far from its world a landmark is not drawn any more, so its name must go as well.
            if ((s.Info.Home != Current || !stage.Visible)) { s.Px = 0; if (!stage.Visible) s.Pop = 0; }
            float a = s.Px > 0 && ink > 0 ? MapGeo.Ease(s.Pop) * ink * (trip == null ? 1 : 0) : 0; s.Hover = MapGeo.Damp(s.Hover, watched == s ? 1 : 0, 14, dt); s.Name.Visible = a > .02f; if (!s.Name.Visible) continue;
            // Below the place, or beside it when a province has written its own name there, and clear of the long gun and the ships that turn with it.
            var big = s.Name.Size; float gap = s.Px * 1.45f + 7; var below = new Vector2(-big.X / 2, s.Px * s.Below + 3); var off = Hidden(below) == 0 ? below : new[] { below, new Vector2(gap, -big.Y / 2), new Vector2(-gap - big.X, -big.Y / 2), new Vector2(-big.X / 2, -gap - big.Y) }.MinBy(Hidden);
            float Hidden(Vector2 o) { var box = new Rect2(s.At + o, big); float sum = (box.Area - box.Intersection(room.Grow(8)).Area) * 2; foreach (var m in marks) if (m.Vis > .3f) { var (badge, words) = Boxes(m); sum += box.Intersection(badge).Area + box.Intersection(words).Area; } foreach (var c in chips) sum += box.Intersection(c.Box).Area; foreach (var c in aired) sum += box.Intersection(c).Area * 2; return sum + box.Intersection(aside).Area; }
            var at = s.At - Origin + off; if (s.Info.Over != null) at.Y = Math.Min(at.Y, room.End.Y - 6 - Origin.Y); s.Name.Modulate = new(1, 1, 1, a * (.80f + .20f * s.Hover)); s.Name.Position = at.Round();   // never under the panels below
        }
    }
    /// <summary>The landmark under a canvas point. Whatever can be clicked goes first, except the ground below a floating place.</summary>
    Landmark? SightAt(Vector2 at) => trip != null || showcase || Playing ? null : sights.FirstOrDefault(s => s.Px > 0 && s.Pop > .6f && at.DistanceTo(s.At) < Math.Max(s.Px * 1.15f, 13) && (s.Info.Over != null || !hover.Any));
}
