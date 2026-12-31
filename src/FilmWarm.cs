using Godot;

namespace RedRising;

/// <summary>
/// The first time that a graphics card meets the shaders of the films it has to learn them, and the first film after the installation stood still until it had: for up to two seconds, with the simple renderer for seven to eleven.
/// So one triangle of every kind that films are made of goes ahead, in the light of a film, and nobody sees it.
/// The full renderer learns in the background as soon as something new comes into a world, so there all of it happens behind the title page, a little in each frame.
/// The simple renderer learns only by drawing, and holds up the picture for every single thing. So it goes on by one at a time while the title page stands and the player leaves the mouse and the keys alone.
/// What it has not reached when the first film comes is done while the title of that film stands (MapFilm.cs), and only what this film needs.
/// </summary>
public partial class FilmWarm : Node
{
    /// <summary>Halls and ships with lamps, a city under an open sky, and the battles, which have a stage without any light.</summary>
    [Flags] public enum Kind { Hall = 1, Open = 2, War = 4 }

    /// <summary>
    /// What films are made of: the shader, and what the corners of its meshes carry, in the numbers of Mesh.ArrayFormat, for single things and for crowds. The command forms in FilmSheet.cs lists what a film shows and what is missing here.
    /// Lit is for whatever takes light and throws a shadow. MapWarm has drawn most of the battles already.
    /// </summary>
    static readonly (string Look, long[] One, long[] Many, bool Lit, Kind For)[] kinds =
    [
        ("town_wall", [Full, Packed], [Packed, Full], true, Kind.Hall | Kind.Open), ("town_figure", [], [Full, Packed], true, Kind.Hall | Kind.Open), (Lead, [Full], [], true, Kind.Hall | Kind.Open), ("town_flag", [], [Packed, Full], true, Kind.Hall | Kind.Open), ("town_flag", [Packed], [], true, Kind.Open), ("town_plain", [Card, Full, Bare], [], true, Kind.Hall | Kind.Open), (Blade, [Bare], [], true, Kind.Hall),
        ("war_orbit", [Card], [], false, Kind.Hall), ("ship", [], [Packed, Full], false, Kind.Hall), ("glow", [], [Card], false, Kind.Hall | Kind.Open),
        ("town_leaf", [], [Packed], true, Kind.Open), ("town_horse", [Full], [], true, Kind.Open), ("town_glass", [], [Packed], true, Kind.Open), ("town_pool", [], [Packed], false, Kind.Open), ("town_sky", [Card], [], false, Kind.Open), ("town_drift", [], [Card], false, Kind.Open),
        ("war_ground", [Point], [], false, Kind.War), ("war_dome", [Round], [], false, Kind.War), ("war_town", [Full], [Full, Card, Plain], false, Kind.War), ("hull", [Packed], [], false, Kind.War),
    ];
    const long Full = 0x103f, Packed = 0x2000103f, Card = 0x1017, Bare = 0x7, Point = 0x1001, Round = 0x1007, Plain = 0xf; const string Lead = "ACTOR", Blade = "StandardMaterial3D";

    static FilmWarm? only; public static readonly bool Simple = RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility";
    /// <summary>Begins, unless that has been done since the game started. It belongs to no screen, so that it goes on when the player leaves the title page.</summary>
    public static void Up(Node any) { if (only != null || MapArt.Soft) return; only = new FilmWarm(); any.GetTree().Root.CallDeferred(Node.MethodName.AddChild, only); }
    /// <summary>Whether a film of this kind can begin without holding up the picture. If not, what it needs is done now, one thing in each frame. Only the simple renderer ever has to ask.</summary>
    public static bool Knows(Kind kind)
    {
        if (only is not { done: false } w || !Simple || w.view != null && w.last == null && !w.steps.Any(s => (s.For & kind) != 0)) return true; w.need |= kind; return false;
    }

    /// <summary>One thing that the card learns: what comes into the picture for it, and in which light.</summary>
    sealed record Step(Kind For, Func<GeometryInstance3D> Make, Light Lamps, bool OnlyShade = false);
    [Flags] enum Light { None = 0, Lamp = 1, Beam = 2, Second = 4, Sun = 8 }
    readonly List<Step> steps = []; SubViewport? view; Light3D lamp = null!, beam = null!, second = null!, sun = null!; GeometryInstance3D? last; int frames; double still; Kind need; bool done; Quality level;
    /// <summary>The materials stay in memory, or the card would forget what it has learned.</summary>
    readonly List<Material> known = [];

    /// <summary>The same light, air and lens as in Pageant.cs, because they decide what the card has to learn.</summary>
    void Stage()
    {
        level = Settings.Level; bool low = Settings.LowGraphics; AddChild(view = new SubViewport { Size = new(64, 64), OwnWorld3D = true, HandleInputLocally = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }); Settings.Like(view, GetTree().Root);
        view.AddChild(new Camera3D { Position = new(0, 0, 4), Current = true, Attributes = Simple || low ? null : new CameraAttributesPractical { DofBlurFarEnabled = true, DofBlurFarDistance = 9, DofBlurNearEnabled = true, DofBlurNearDistance = 1, DofBlurAmount = .06f } }); view.AddChild(new WorldEnvironment { Environment = CitySky.Air(!low) });
        if (Simple) { var day = CitySky.Lamp(low); if (!low) day.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits; view.AddChild(sun = day); }   // the full renderer learns nothing from the sun, and would keep a large picture for its shadows
        view.AddChild(lamp = new OmniLight3D { Position = new(0, 0, 3), OmniRange = 20 }); SpotLight3D Spot() => new() { Position = new(0, 0, 5), SpotRange = 30, SpotAngle = 40, ShadowEnabled = true }; view.AddChild(beam = Spot()); view.AddChild(second = Spot());
        foreach (var (look, one, many, lit, of) in kinds)
        {
            Material? m = null; Material Skin() { if (m == null) known.Add(m = look switch { Lead => new ShaderMaterial { Shader = Actor.Lead }, Blade => Actor.Steel(), _ => MapArt.Material(look) }); return m; }   // reading them takes time too, so not all at once
            foreach (var (forms, crowd) in new[] { (one, false), (many, true) }) foreach (long form in Simple ? forms.Take(1) : forms)   // what the corners carry makes no difference to the simple renderer
            {
                GeometryInstance3D Make()
                {
                    GeometryInstance3D g; if (crowd) { var all = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = Triangle(form), InstanceCount = 1 }; all.SetInstanceTransform(0, Transform3D.Identity); g = new MultiMeshInstance3D { Multimesh = all }; } else g = new MeshInstance3D { Mesh = Triangle(form) };
                    g.MaterialOverride = Skin(); g.CastShadow = lit ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off; g.ExtraCullMargin = 1000; return g;
                }
                void Learn(Kind kind, Light by, bool shade = false) { if ((of & kind) != 0) steps.Add(new(of & kind, Make, by, shade)); }
                if (!Simple || of == Kind.War) { Learn(of, Light.None); continue; }
                // To the simple renderer every mixture of light is a thing of its own, and so is the shadow. It adds one light with a shadow while it draws the surface, and each further one afterwards.
                // These are the mixtures that films have: some lamp is always near, except in the tubes and far away in a city.
                if (!lit) { Learn(of, Light.Lamp); continue; } Learn(Kind.Hall, Light.Lamp); Learn(of, Light.Beam, true); Learn(Kind.Hall, Light.Lamp | Light.Beam); Learn(Kind.Hall, Light.Lamp | Light.Beam | Light.Second); Learn(Kind.Open, Light.Lamp | Light.Sun); if (!crowd) Learn(Kind.Open, Light.Sun); if (look == "town_wall") Learn(Kind.Hall, Light.None);
            }
        }
    }
    public override void _Ready() => Settings.Changed += Again;
    public override void _ExitTree() => Settings.Changed -= Again;
    /// <summary>In another quality the pictures are of another kind, and the full renderer has to learn everything once more. For the simple one only the sun of low graphics is another.</summary>
    void Again() { if ((Simple ? level == Quality.Low == Settings.LowGraphics : level == Settings.Level) || view == null && !done) return; End(); done = false; SetProcess(true); SetProcessInput(true); }
    public override void _Input(InputEvent e) => still = 0;
    public override void _Process(double delta)
    {
        frames++; if (view == null) { if (need == 0 && (frames < 90 || GetTree().CurrentScene is Main { Screen: MenuScreen { Sheet.Drawn: < 1 } })) return; Stage(); frames = 0; return; }   // the title page draws itself first
        if (!Simple)
        {
            // Three pictures of nothing tell the engine what kind of pictures it will have to draw. From then on it prepares whatever arrives, and draws none of it.
            if (frames == 3) view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; if (frames < 5 || frames % 2 > 0) return; if (steps.Count > 0) view.AddChild(Take(0).Make()); else End(); return;
        }
        still += delta; bool go = need != 0 || still > 1.5 && GetTree().CurrentScene is Main { Screen: MenuScreen { Sheet.Drawn: 1 } }; view.RenderTargetUpdateMode = go ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; if (go) Next(); need = 0;   // a film that still waits asks again, one that was skipped does not
    }
    Step Take(int i) { var s = steps[i]; steps.RemoveAt(i); return s; }
    void Next()
    {
#if DEBUG
        if (last?.MaterialOverride is { } m) Took4Test.Add(($"{(m as ShaderMaterial)?.Shader.ResourcePath.GetFile().GetBaseName() ?? Blade} {(last is MultiMeshInstance3D ? "many" : "one")}{(last.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly ? ", its shadow" : (lamp.Visible ? ", lamp" : "") + (beam.Visible ? ", beam" : "") + (second.Visible ? ", second beam" : "") + (sun.Visible ? ", sun" : ""))}", (Time.GetTicksUsec() - since4Test) / 1000.0)); since4Test = Time.GetTicksUsec();
#endif
        last?.Free(); last = null; if (steps.Count == 0) { End(); return; } int i = need == 0 ? 0 : steps.FindIndex(s => (s.For & need) != 0); if (i < 0) return;
        var s = Take(i); lamp.Visible = (s.Lamps & Light.Lamp) != 0; beam.Visible = (s.Lamps & Light.Beam) != 0; second.Visible = (s.Lamps & Light.Second) != 0; sun.Visible = (s.Lamps & Light.Sun) != 0; last = s.Make(); if (s.OnlyShade) last.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; view!.AddChild(last);
    }
    /// <summary>The stage goes. What has been learned stays.</summary>
    void End() { view?.QueueFree(); view = null; last = null; steps.Clear(); done = true; frames = 0; SetProcess(false); SetProcessInput(false); }

    static ArrayMesh Triangle(long form)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); bool Has(Mesh.ArrayFormat f) => (form & (long)f) != 0; Vector2[] uv = [new(0, 0), new(1, 0), new(0, 1)];
        a[(int)Mesh.ArrayType.Vertex] = new Vector3[] { new(0, 0, 0), new(1, 0, 0), new(0, 1, 0) }; if (Has(Mesh.ArrayFormat.FormatNormal)) a[(int)Mesh.ArrayType.Normal] = new[] { Vector3.Back, Vector3.Back, Vector3.Back }; if (Has(Mesh.ArrayFormat.FormatTangent)) a[(int)Mesh.ArrayType.Tangent] = new float[] { 1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1 };
        if (Has(Mesh.ArrayFormat.FormatColor)) a[(int)Mesh.ArrayType.Color] = new[] { Colors.White, Colors.White, Colors.White }; if (Has(Mesh.ArrayFormat.FormatTexUV)) a[(int)Mesh.ArrayType.TexUV] = uv; if (Has(Mesh.ArrayFormat.FormatTexUV2)) a[(int)Mesh.ArrayType.TexUV2] = uv; if (Has(Mesh.ArrayFormat.FormatIndex)) a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2 };
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, flags: (Mesh.ArrayFormat)form & Mesh.ArrayFormat.FlagCompressAttributes); return m;
    }
#if DEBUG
    /// <summary>How long each thing took the simple renderer, in milliseconds, and what is still to come. The full one learns too well hidden for that.</summary>
    public static readonly List<(string What, double Ms)> Took4Test = []; ulong since4Test; public static string Left4Test => only == null ? "never begun" : only.done ? "all done" : only.view == null ? "not begun" : $"{only.steps.Count} left";
    /// <summary>What the films are made of, see the command forms in FilmSheet.cs.</summary>
    public static readonly SortedDictionary<string, string> Seen4Test = [];
    static bool Knows4Test(string look, long form, bool many) => kinds.Any(k => k.Look == look && (many ? k.Many : k.One).Contains(form));
    public static void Look4Test(Node root, string film, Kind of)
    {
        var all = root.FindChildren("*", "", true, false); var lights = all.OfType<Light3D>().Where(l => l.IsVisibleInTree()).ToList(); bool sun = lights.Any(l => l is DirectionalLight3D);
        foreach (var g in all.OfType<GeometryInstance3D>().Where(g => g.IsVisibleInTree()))
        {
            var one = g as MeshInstance3D; var many = (g as MultiMeshInstance3D)?.Multimesh; var mesh = one?.Mesh ?? many?.Mesh; if (mesh == null) continue; bool empty = many != null && (many.VisibleInstanceCount == 0 || many.InstanceCount == 0); var box = g.GlobalTransform * (g.CustomAabb.HasSurface() ? g.CustomAabb : g.GetAabb());
            string lit = string.Join("", lights.Where(l => l is not DirectionalLight3D && l.LightEnergy > 0 && l.GlobalTransform is var at && box.Intersects(at * l.GetAabb())).Select(l => (l is OmniLight3D ? "o" : "s") + (l.ShadowEnabled ? "+" : "")).Distinct().Order());
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                var m = g.MaterialOverride ?? one?.GetSurfaceOverrideMaterial(i) ?? mesh.SurfaceGetMaterial(i); string name = m is ShaderMaterial { Shader: { } s } ? s.ResourcePath == "" ? "ACTOR" : s.ResourcePath.GetFile().GetBaseName() : m?.GetType().Name ?? "none"; long form = mesh is ArrayMesh x ? (long)x.SurfaceGetFormat(i) & 0xffffffff : 0x1017; bool unlit = m is ShaderMaterial { Shader.Code: var code } && code.Contains("unshaded");
                string key = $"{(empty ? "(empty) " : "")}{(Knows4Test(name, form, many != null) && (unlit || lit == "" || lit == "o" || of == Kind.Hall && lit == "os+") ? "" : "MISSING ")}{name} {form:x} {(many == null ? "one" : "many")} {(g.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off ? "-" : "casts")} {(unlit ? "unlit" : $"{(sun ? "sun " : "")}{lit}")}"; if (!Seen4Test.TryGetValue(key, out var films)) Seen4Test[key] = film; else if (!films.Contains(film)) Seen4Test[key] = films + " " + film;
            }
        }
    }
#endif
}
