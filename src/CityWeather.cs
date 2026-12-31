using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

public enum Weather { Clear, Mist, Rain, Storm, Snow, Dust, Ash, Sulfur }

/// <summary>What the weather does to a city at one moment, every number from 0 to 1. Wind is 1 for a breeze and 3 for a storm.</summary>
public readonly record struct Air(float Cover, float Veil, float Rain, float Snow, float Grit, float Wind, float Storm)
{
    public static Air Of(Weather w) => w switch
    {
        Weather.Mist => new(.45f, 1, 0, 0, 0, .5f, 0), Weather.Rain => new(.82f, .5f, .7f, 0, 0, 1.4f, 0), Weather.Storm => new(1, .62f, 1, 0, 0, 3, 1), Weather.Snow => new(.72f, .55f, 0, 1, 0, .9f, 0),
        Weather.Dust => new(.12f, .62f, 0, 0, 1, 2.2f, 0), Weather.Ash => new(.6f, .4f, 0, 0, 1, .8f, 0), Weather.Sulfur => new(.1f, .5f, 0, 0, 1, 1.6f, 0), _ => new(0, 0, 0, 0, 0, 1, 0),
    };
    public static Air Mix(Air a, Air b, float t) { float L(float x, float y) => Mathf.Lerp(x, y, t); return new(L(a.Cover, b.Cover), L(a.Veil, b.Veil), L(a.Rain, b.Rain), L(a.Snow, b.Snow), L(a.Grit, b.Grit), L(a.Wind, b.Wind), L(a.Storm, b.Storm)); }
}

/// <summary>
/// The weather over a city. The first spell depends on the province and the turn, and during a visit one spell follows another.
/// It wets and whitens the ground, bends the trees, throws lightning, and lets rain, snow or ash fall around the camera. CitySky reads Now and darkens the day.
/// </summary>
public partial class CityWeather : Node3D
{
    /// <summary>What can happen over each province, and how often. A province that is not listed has no weather, because it has no sky.</summary>
    static readonly Dictionary<int, string> climates = new()
    {
        [Lore.OlympusMons] = "clear 3 snow 3 mist 2", [Lore.Arcadia] = "clear 3 rain 3 mist 2 storm 1", [Lore.Tharsis] = "clear 2 dust 4", [Lore.Agea] = "clear 3 mist 3 rain 2 storm 1 snow 1", [Lore.Chryse] = "clear 3 rain 2 mist 3", [Lore.Acidalia] = "clear 1 rain 3 storm 2 snow 2", [Lore.Argyre] = "clear 2 snow 4 mist 2", [Lore.Syrtis] = "clear 2 dust 5",
        [Lore.Hellas] = "clear 2 rain 2 mist 2 ash 2", [Lore.Elysium] = "clear 4 mist 2 rain 1 snow 1", [Lore.Utopia] = "clear 2 mist 4 rain 2 snow 1",
        [Lore.Attica] = "clear 5 snow 3 mist 1", [Lore.SouthernIce] = "clear 4 snow 3",
        [Lore.Citadel] = "clear 3 rain 3 storm 2 snow 2", [Lore.HighCity] = "clear 2 rain 3 storm 3 mist 2", [Lore.Serenity] = "clear 2 rain 3 storm 2", [Lore.Anguis] = "clear 1 rain 3 mist 3 storm 1", [Lore.FarSide] = "clear 3 snow 4 mist 1",
        [Lore.Africa] = "clear 4 dust 2 storm 1", [Lore.Asia] = "clear 2 rain 3 mist 3", [Lore.Americas] = "clear 3 storm 2 rain 2", [Lore.Pacifica] = "clear 4 rain 2 storm 2", [Lore.Europe] = "clear 2 rain 3 mist 3 snow 1", [Lore.Ishtar] = "clear 4 mist 3 rain 1", [Lore.Aphrodite] = "clear 5 rain 1 storm 1", [Lore.Lada] = "clear 3 rain 2 storm 3",
        [Lore.Caloris] = "clear 4 dust 1", [Lore.Borealis] = "clear 3 dust 2", [Lore.Discovery] = "clear 3 dust 3", [Lore.Ganymede] = "clear 3 mist 3 rain 2", [Lore.Io] = "clear 4 sulfur 3 ash 1", [Lore.Europa] = "storm 6 rain 2", [Lore.Callisto] = "clear 3 dust 2", [Lore.Titan] = "mist 3 rain 2 clear 2", [Lore.Enceladus] = "clear 3 snow 4",
    };
    const float Spell = 75, Change = 14; const int Columns = 20;
    readonly CityLook look; readonly bool low; readonly ulong seed; readonly (Weather Kind, int Weight)[] climate; readonly List<Weather> spells = []; readonly Random rng; MultiMeshInstance3D? fall;
    float age, wet, frost, flash, next = 5, bolt; public Air Now { get; private set; } = Air.Of(Weather.Clear); Weather? held;
    /// <summary>What an onlooker would call it. Null where there is no air to have any weather.</summary>
    public Weather? Called { get; private set; }

    public CityWeather(CityLook look, int region, int turn, bool low)
    {
        this.look = look; this.low = low; seed = (ulong)(CityPlan.RootOf(region) * 7919 + turn * 104729 + 13); rng = new Random((int)seed); climate = climates.TryGetValue(region, out var c) ? [.. c.Split(' ').Chunk(2).Select(p => (Enum.Parse<Weather>(p[0], true), int.Parse(p[1])))] : [];
        // Whoever arrives in the middle of a spell finds the ground already wet or white.
        var first = At(0); (wet, frost) = (Air.Of(first).Rain > 0 ? 1 : 0, Math.Max(look.Frost, first == Weather.Snow ? .8f : 0)); Step(0);
    }
    /// <summary>The spell with this number. The same weather never comes twice in a row, except where there is no other.</summary>
    Weather At(int n)
    {
        if (held is { } h) return h; if (climate.Length == 0) return Weather.Clear;
        while (spells.Count <= n) { var last = spells.Count > 0 ? spells[^1] : (Weather?)null; var open = climate.Where(c => c.Kind != last).DefaultIfEmpty(climate[0]).ToArray(); int k = rng.Next(open.Sum(c => c.Weight)); foreach (var (kind, weight) in open) if ((k -= weight) < 0) { spells.Add(kind); break; } } return spells[n];
    }
    /// <summary>Keeps one kind of weather, for pictures and tests.</summary>
    public void Hold(Weather w) { held = w; age = Spell / 2; var a = Air.Of(w); (wet, frost) = (a.Rain > 0 ? 1 : 0, Math.Max(look.Frost, a.Snow > 0 ? .9f : 0)); }

    static readonly StringName Wet = "wet", Frost = "frost", Gale = "gale", Flash = "flash", Bolt = "bolt", Amount = "amount", Kind = "kind", Pace = "pace", Size = "size", Dust = "dust_tint";
    /// <summary>The camera is in a hall, where nothing falls. Or it is at the bottom of a city of layers, where a slow rain never ends, whatever the sky does.</summary>
    public bool Indoors, Below;
    /// <summary>How often there was lightning so far, and from where the last one came. The thunder follows it.</summary>
    public int Flashes { get; private set; } public float From => bolt;
    public void Step(float dt)
    {
        age += dt; int n = (int)(age / Spell); var kind = At(n); float t = MapGeo.Smooth(Spell - Change, Spell, age % Spell); Now = t > 0 ? Air.Mix(Air.Of(kind), Air.Of(At(n + 1)), t) : Air.Of(kind); if (t > .5f) kind = At(n + 1); Called = Below ? Weather.Rain : climate.Length == 0 ? null : kind;
        wet = Mathf.MoveToward(wet, Math.Max(Now.Rain > .1f ? 1 : 0, Now.Veil * .3f * (Now.Grit > 0 ? 0 : 1)), dt / 25); frost = Mathf.MoveToward(frost, Now.Snow > .3f ? 1 : look.Frost, dt / (Now.Snow > .3f ? 50 : 90));
        // One soft flash every few seconds, never a flicker.
        flash = Math.Max(0, flash - dt * 1.6f); if (Now.Storm > .6f && (next -= dt) < 0) { next = 6 + 9 * (float)rng.NextDouble(); flash = 1; bolt = look.ViewAz + 90 * (float)(rng.NextDouble() - .5); if (!Below) Flashes++; }
        if (climate.Length == 0 && dt > 0) return; if (Below) (wet, frost, flash) = (1, 0, 0); CityParts.Tell(Wet, wet); CityParts.Tell(Frost, frost); CityParts.Tell(Gale, Below ? .4f : Now.Wind); CityParts.Tell(Flash, flash * flash); CityParts.Tell(Bolt, MapGeo.Rad(bolt));
        // A place without weather only wipes away what the last city left behind.
        if (climate.Length == 0) return;
        // The camera carries a box of drops, flakes or grains with it.
        var m = CityParts.Look("fall"); float much = Math.Max(Now.Rain, Math.Max(Now.Snow, Now.Grit)); if (Indoors) much = 0; if (Below) much = .45f; if (fall != null) fall.Visible = much > .02f; if (much <= .02f) return; if (fall == null) Raise();
        m.SetShaderParameter(Kind, (float)(int)(Below || Now.Rain > .01f ? Drift.Rain : Now.Snow > .01f ? Drift.Snow : kind == Weather.Ash ? Drift.Ash : Drift.Dust)); m.SetShaderParameter(Amount, much); m.SetShaderParameter(Pace, look.Weight); m.SetShaderParameter(Size, look.Weight < .7f ? 2.2f : 1); m.SetShaderParameter(Dust, kind == Weather.Sulfur ? new Color("d8b43c") : look.Soil.Lightened(.15f));
    }
    void Raise()
    {
        int n = low ? 900 : 4800; var r = new Random(5); var d = new float[n * Columns]; for (int i = 0; i < n; i++) { int o = i * Columns; d[o] = d[o + 5] = d[o + 10] = 1; for (int k = 12; k < 16; k++) d[o + k] = 1; for (int k = 16; k < 20; k++) d[o + k] = (float)r.NextDouble(); }
        fall = this.Add(new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = new(2, 2) }, InstanceCount = n, Buffer = d }, MaterialOverride = CityParts.Look("fall"), CustomAabb = new(new(-20000, -5000, -20000), new(40000, 10000, 40000)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    public string State4Test => $"{string.Join(' ', spells)}, wet {wet:0.0}, frost {frost:0.0}";
}
