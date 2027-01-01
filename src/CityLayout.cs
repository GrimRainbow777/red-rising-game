using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// A place in a city where the camera can be: the first view, and others that the small control under the name of the city leads to.
/// On is the point it looks at, Az a compass direction, Down and Away the angle and the distance. Reach is how far from On it can go, Widest how far away.
/// </summary>
public sealed record Stop(string Name, Vector2 On, float Az, float Down, float Away)
{
    public string Text { get; init; } = "";
    public float Reach { get; init; } = 900; public float Widest { get; init; } = 2000; public float Nearest { get; init; } = 7; public float Fov { get; init; } = 50;
    /// <summary>How far one can see, and how far away things still throw shadows when the camera is far from them.</summary>
    public float Far { get; init; } = 24000; public float Shade { get; init; } = 900;
    /// <summary>Raises the point it looks at above the floor, for places whose life is in their walls and towers. It sinks to the floor as the camera comes near.</summary>
    public float Lift { get; init; }
    /// <summary>The floor of this stop, where it is not the highest floor of the plan. Rooms above and below each other are told apart by it.</summary>
    public Func<Vector2, float>? Floor { get; init; }
    /// <summary>A floor that lies lower than this is none. There is only air or space between the decks, and the camera keeps its height over it.</summary>
    public float Gap { get; init; } = float.MinValue;
    /// <summary>Where the camera cannot be, such as rock. Asked in addition to roofs and floors.</summary>
    public Func<Vector3, bool>? Solid { get; init; }
    /// <summary>Another sky, for a place that is not under the same one, such as the surface above a mine. The camera goes there through mist.</summary>
    public CityLook? Look { get; init; }
    /// <summary>Stops of one room see each other. The way to another room, behind rock or far above, leads through mist. The first view is in room 0.</summary>
    public int Room { get; init; }
    /// <summary>Under a roof, where neither rain nor snow falls.</summary>
    public bool Hall { get; init; }
    /// <summary>Roofs that end higher than this above the floor belong to another level and do not stop the camera.</summary>
    public float Height { get; init; } = 1e6f;
}
/// <summary>A surface that belongs to one city alone, and to one room of it. Look names a material of CityParts.Look. Paint changes a copy of it for this surface.</summary>
public sealed record Sheet(ArrayMesh Mesh, string Look, Action<ShaderMaterial>? Paint = null, bool Shadow = false, int Room = 0);
/// <summary>A place for a screen that shows the news: the middle of its picture, the way it looks (see CityPlan.Face), and its size in meters.</summary>
public sealed record Board(Vector3 At, float Yaw, float Wide, float High);

public sealed partial class CityPlan
{
    /// <summary>Which city gets which layout. All others share the common one.</summary>
    static Layout LayoutOf(CityPlan p) => p.Region switch
    {
        Lore.OlympusMons => new Olympus(p),
        Lore.Arcadia => new Arcadia(p),
        Lore.Tharsis => new Tharsis(p),
        Lore.Lykos => new Cavern(p),
        Lore.Agea => new Canyon(p),
        Lore.Chryse => new Chryse(p),
        Lore.Acidalia => new Acidalia(p),
        Lore.Argyre => new Argyre(p),
        Lore.Syrtis => new Syrtis(p),
        Lore.Hellas => new Hellas(p),
        Lore.Elysium => new Elysium(p),
        Lore.Utopia => new Utopia(p),
        Lore.Phobos => new Phobos(p),
        Lore.Attica => new Attica(p),
        Lore.SouthernIce => new SouthernIce(p),
        Lore.Citadel => new Garden(p),
        Lore.HighCity => new Levels(p),
        Lore.Serenity => new Serenity(p),
        Lore.Anguis => new Serpent(p),
        Lore.FarSide => new FarSide(p),
        Lore.Flaminius => new Flaminius(p),
        Lore.Africa => new Savanna(p),
        Lore.Asia => new Delta(p),
        Lore.Americas => new Plains(p),
        Lore.Pacifica => new Pacifica(p),
        Lore.Europe => new Capital(p),
        Lore.Ishtar => new Ishtar(p),
        Lore.Aphrodite => new Atoll(p),
        Lore.Lada => new Reef(p),
        Lore.VenusYards => new VenusYards(p),
        Lore.Caloris => new Caloris(p),
        Lore.Borealis => new Borealis(p),
        Lore.Discovery => new Scarp(p),
        Lore.Hildas => new Hildas(p),
        Lore.Ceres => new Ceres(p),
        Lore.Dockyards => new GanymedeYards(p),
        Lore.Ganymede => new Ganymede(p),
        Lore.Io => new Io(p),
        Lore.Europa => new Europa(p),
        Lore.Callisto => new Callisto(p),
        Lore.Titan => new Titan(p),
        Lore.Iapetus => new Iapetus(p),
        Lore.Enceladus => new Enceladus(p),
        _ => new Layout(p),
    };

    /// <summary>Places for news screens.</summary>
    public readonly List<Board> Boards = [];
    /// <summary>Places on walls of a layout's own where the Rising paints its signs, the first ones first. The houses of the kit are painted without this.</summary>
    public readonly List<Board> Paints = [];
    /// <summary>Whether this is the common town, which has no layout of its own.</summary>
    public bool Plain => Kind.GetType() == typeof(Layout);

    /// <summary>
    /// The plan behind a city. This one is the common town of avenues, blocks and a palace. A layout of its own overrides what is different, in a file CityPlan.NAME.cs.
    /// Whatever it does, the match works in it as long as it leaves Blocks with zones for mines, markets, barracks and squares.
    /// All of this runs on another thread and must not touch the scene, except Raise and Show.
    /// </summary>
    public class Layout(CityPlan plan)
    {
        protected readonly CityPlan P = plan; protected CityLook Look => P.Look; protected float R => P.R;

        // ---- the land
        /// <summary>Water level, islands, raised floors, holes. Called first.</summary>
        public virtual void Form() => P.Form();
        /// <summary>False where nothing but Plates carries the city.</summary>
        public virtual bool Ground => Look.Site is not (Site.Deck or Site.Platforms);
        /// <summary>The height of the ground at a point. Many threads ask at once.</summary>
        public virtual float Land(Vector2 p) => P.Land(p);
        /// <summary>The grid that carries the ground: size of its cells in the city, how far they stay so small, and where the land ends.</summary>
        public virtual (float Cell, float Core, float Reach) Grid => Look.Under ? (6, R * 1.5f, R * 1.9f) : (10, R * 1.18f + 40, Look.Site is Site.Deck or Site.Platforms ? R * 1.4f : Math.Min(15000, Math.Max(9000, Look.Sight)));
        /// <summary>How much wider each cell of the grid is than the one before it, outside the city.</summary>
        public virtual float Grow => 1.13f;
        /// <summary>Whether rock closes the city above, and how high it is.</summary>
        public virtual bool Roofed => Look.Under;
        /// <summary>Whether the scene makes that rock. A layout with walls of its own makes it in Sheets.</summary>
        public virtual bool Covered => Roofed; public virtual float Roof(Vector2 p) => P.RockOver(p);

        /// <summary>The height above which snow lies all year.</summary>
        public virtual float SnowLine => 1e6f;

        // ---- the town
        public virtual bool Inside(Vector2 p) => P.InTown(p); public virtual Zone ZoneAt(Vector2 p) => P.ZoneOf(p);
        /// <summary>Streets and blocks. A layout without streets adds its blocks with P.Plot.</summary>
        public virtual void Lay() { P.Anchor(); P.Lay(); P.Complete(); }
        /// <summary>What stands on them.</summary>
        public virtual void Build() => P.Build();
        /// <summary>Fills one block. Says false to leave it to the common way.</summary>
        public virtual bool Fill(Block b) => false;
        /// <summary>The kind of house for a lot, or null for the common one.</summary>
        public virtual string? Role(Zone z, float edge) => null;
        /// <summary>The color of the next tree.</summary>
        public virtual Color Leaf => Look.Green;
        /// <summary>The country around.</summary>
        public virtual void Spread() => P.Spread();

        /// <summary>Whether each Color keeps to its own ribbon of the pavement, as in all cities of the Core. The Rim is too small and too poor for it, and in the mines only one Color walks.</summary>
        public virtual bool Sorted => !Look.Under && P.Info.World is World.Mars or World.Luna or World.Earth or World.Venus or World.Mercury && !P.Info.Satellite;
        /// <summary>The avenues that have a ribbon for every Color and no cars.</summary>
        public virtual bool Great(Street s) => s.Width is >= 30 and < 37;
        /// <summary>The stone of a gate between two districts.</summary>
        public virtual Color GateStone(Gate g) => g.Rank == 2 ? Look.HighWalls[0] : Look.MiddleWalls[0];

        // ---- what fits this place alone
        /// <summary>Everything solid that has to be made to measure. Runs after the plan is complete.</summary>
        public virtual void Shape(CityMesh m, bool low) { }
        /// <summary>Surfaces with a material of their own: cliffs, clouds, walls of a cavern.</summary>
        public virtual IEnumerable<Sheet> Sheets(bool low) => [];

        /// <summary>A surface for the sea where the common one does not do, for example because it has holes.</summary>
        public virtual ArrayMesh? Sea(bool low) => null;
        /// <summary>Whether something keeps the sea out here, so that people live under its level.</summary>
        public virtual bool Drained(Vector2 p) => false;

        // ---- life
        /// <summary>Whether cars drive on the avenues, trams on a ring street, and shuttles over the roofs.</summary>
        public virtual bool Cars => true; public virtual bool Trams => Look.Site is not (Site.Deck or Site.Platforms) && !Look.Under; public virtual bool Air => !Look.Under;
        public virtual void People(CityPeople c, CityLife life) => c.Town();
        /// <summary>What a match changes in this place, on top of what CityState does with the blocks.</summary>
        /// <summary>Builds the mines or the market of a match on a block. Says false to leave it to the common way.</summary>
        public virtual bool Work(CityState s, Block b, CityState.Facts f) => false;
        public virtual void State(CityState s, CityState.Facts f, CityLife life) { }

        // ---- on the main thread
        /// <summary>Adds nodes of its own to the scene, such as lights. One step for each frame.</summary>
        public virtual IEnumerable<string> Raise(CityScene scene) => [];
        public virtual void Show(CityScene scene, Camera3D cam, float dt, float clock) { }

        // ---- the camera and the words
        /// <summary>The first of these is the first view.</summary>
        public virtual IReadOnlyList<Stop> Stops() => [First];
        protected Stop First => new("", P.Local(0, R * (Look.Under ? .1f : .12f)), Look.ViewAz, Look.ViewDown, Look.ViewAway) { Reach = R * 1.02f, Widest = R * (Look.Under ? 1.5f : 2.1f), Far = Look.Sight > 30000 ? 20000 : 24000, Solid = Look.Under ? InRock : null };
        /// <summary>Under rock the walls of the cavern are the limit.</summary>
        bool InRock(Vector3 q) { var o = new Vector2(q.X, q.Z); return o.DistanceTo(P.Centre) > R * .98f || P.Bare(o) > 14 && P.Bare(o) > q.Y - 8 || q.Y > P.Roof(o) - 14; }
        /// <summary>The room a point belongs to. Its marker is seen only from the stops of that room.</summary>
        public virtual int RoomOf(Vector3 at) => 0;
        /// <summary>What the pointer says about a model of this place, or null for the words of Places.</summary>
        public virtual (string Name, string Text)? Tell(string model) => null;
        /// <summary>Models that say nothing because a Spot speaks for them.</summary>
        public virtual bool Mute(string model) => model is "lamp" or "crops" or "flag_pole" or "pipes" or "citadel" or "palace_a" or "palace_b";
    }

    // ------------------------------------------------------------ tools for layouts

    /// <summary>Adds a block without asking whether it is level or dry. Its longer side runs across the front.</summary>
    public Block Plot(Zone zone, Vector2 mid, float wide, float deep, Vector2 front)
    {
        var f = front.Normalized() * deep / 2; var s = Side(front.Normalized()) * wide / 2; Vector2[] q = [mid - s - f, mid + s - f, mid + s + f, mid - s + f]; if ((q[1] - q[0]).Cross(q[2] - q[1]) < 0) q = [q[1], q[0], q[3], q[2]];
        var b = new Block { Corners = q, Zone = zone, Mid = mid, Wide = wide, Deep = deep, Y = Y(mid), Seed = Rand() }; Blocks.Add(b); return b;
    }
    /// <summary>A surface of w by d points. It is seen from the side on which going along w and then along d turns clockwise; flip turns it over.</summary>
    public static ArrayMesh Surface(int w, int d, Func<int, int, Vector3> at, bool flip = false)
    {
        var v = new Vector3[w * d]; var n = new Vector3[w * d]; var ix = new int[(w - 1) * (d - 1) * 6]; Parallel.For(0, d, j => { for (int i = 0; i < w; i++) v[j * w + i] = at(i, j); });
        for (int j = 0; j < d; j++) for (int i = 0; i < w; i++) { var a = v[j * w + Math.Min(i + 1, w - 1)] - v[j * w + Math.Max(i - 1, 0)]; var b = v[Math.Min(j + 1, d - 1) * w + i] - v[Math.Max(j - 1, 0) * w + i]; var c = b.Cross(a).Normalized(); n[j * w + i] = flip ? -c : c; }
        for (int j = 0, o = 0; j < d - 1; j++) for (int i = 0; i < w - 1; i++) { int a = j * w + i; (ix[o++], ix[o++], ix[o++], ix[o++], ix[o++], ix[o++]) = flip ? (a, a + w, a + 1, a + 1, a + w, a + w + 1) : (a, a + 1, a + w, a + 1, a + w + 1, a + w); }
        return CityScene.Mesh(v, n, ix);
    }
}
