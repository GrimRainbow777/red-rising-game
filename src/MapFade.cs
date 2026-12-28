using Godot;

namespace RedRising;

/// <summary>A planet that fades in and out. Its shaders draw solid ground, so a see-through copy of the shader is made from its text and used only while it is needed.</summary>
public partial class MapBody
{
    static readonly Dictionary<Shader, Shader> sheer = [];
    public static readonly StringName Presence = "presence";
    Shader? solid;

    /// <summary>The see-through copy of a shader. Its uniform "presence" runs from 0 to 1.</summary>
    public static Shader Sheer(Shader from)
    {
        if (sheer.TryGetValue(from, out var made)) return made;
        string code = from.Code.Replace("#include \"planet", "#include \"res://assets/shaders/planet"); int at = code.IndexOf("void fragment()"), open = code.IndexOf('{', at), deep = 0, end = open; for (; end < code.Length; end++) if (code[end] == '{') deep++; else if (code[end] == '}' && --deep == 0) break;
        return sheer[from] = new Shader { Code = code.Insert(end, "\tALPHA = presence;\n").Insert(at, "uniform float presence = 1.0;\n") };
    }
    /// <summary>Prepares the see-through copy, so that the first fade does not have to wait for it.</summary>
    public void Warm() => Sheer(Skin.Shader);

    /// <param name="amount">1 for a solid planet, 0 for nothing.</param>
    /// <param name="bare">Leaves out its air, clouds and rings, because another picture of the same planet already shows them.</param>
    public void Fade(float amount, bool bare)
    {
        solid ??= Skin.Shader; var want = amount < .999f ? Sheer(solid) : solid; if (Skin.Shader != want) Skin.Shader = want;
        if (amount < .999f) Skin.SetShaderParameter(Presence, amount); if (glowMesh != null) { if (bare) glowMesh.Visible = false; else glow!.SetShaderParameter(Param.Amount, Look.Halo * Halo * Dim * (1 + Hover * .8f) * amount); }
        if (veilMesh != null) { if (bare) veilMesh.Visible = false; else veil!.SetShaderParameter(Param.Amount, Look.Clouds * cloudsIn * Dim * amount); } if (rings != null) { rings.Visible = !bare && amount > .5f; }
    }
    /// <summary>Takes over the clouds from another picture of the same planet.</summary>
    public void Follow(MapBody other) => cloudsIn = other.cloudsIn;
}
