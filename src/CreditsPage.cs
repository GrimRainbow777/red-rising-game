using Godot;

namespace RedRising;

/// <summary>Who made what. CREDITS.md says the same for people who read the source.</summary>
public partial class CreditsPage : MenuPage
{
    static readonly (string Icon, string Title, string[] Lines)[] parts =
    [
        ("influence", "The world", ["Based on the Red Rising trilogy by Pierce Brown.", "A private, non-commercial fan project. It is not affiliated with or endorsed by the author or the publisher.", "None of the people in the game are characters from the books."]),
        ("minor", "Icons", ["game-icons.net, licensed under CC BY 3.0 (creativecommons.org/licenses/by/3.0). The icons were made white and given a new size.", "Icons made by Lorc, Delapouite, Skoll, DarkZaitzev, Willdabeast, Sbed and Guard13007.", "The crests, the Sigils and the portraits were drawn for this game."]),
        ("copper", "Fonts", ["Aureate, our own cut of Montserrat, © 2024 The Montserrat.Git Project Authors.", "Archivo, © 2020 The Archivo Project Authors.", "Libre Baskerville, © 2012 The Libre Baskerville Project Authors.", "Covered By Your Grace, © 2010 Kimberly Geswein.", "All four are licensed under the SIL Open Font License 1.1."]),
        ("globe", "Worlds", ["The coasts of Earth come from Natural Earth, which is in the public domain.", "Every other surface was painted by a program written for this game.", "The ships, stations, buildings and people were modeled for this game with Blender."]),
        ("menu", "Engine", ["Made with Godot Engine, © 2014 to present Godot Engine contributors, © 2007 to 2014 Juan Linietsky and Ariel Manzur, under the MIT License.", "Runs on .NET, © .NET Foundation and contributors, under the MIT License."]),
    ];

    bool license;
    public override void _Ready() => Show(false);
    public override void Back() { if (license) Show(false); else base.Back(); }
    void Show(bool full)
    {
        license = full; this.Clear(); var col = Frame(license ? "License of Godot Engine" : "Credits");
        var body = Plate(col, 28); body.AddThemeConstantOverride("separation", 22); var panel = body.GetParent<Control>().Min(Wide); panel.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        if (license) { body.Add(Kit.Label(Engine.GetLicenseText().Trim(), 16, Ui.Dim, wrap: true)); return; }
        foreach (var (icon, title, lines) in parts)
        {
            var row = body.Add(Kit.Row(16)); row.Add(Kit.Icon(icon, 24, Ui.Accent)).SizeFlagsVertical = SizeFlags.ShrinkBegin; row.Add(Kit.Label(title, 20, Ui.Text, Ui.Semi)).Min(130).SizeFlagsVertical = SizeFlags.ShrinkBegin;
            var text = row.Add(Kit.Col(4)).Grow(); foreach (var l in lines) text.Add(Kit.Label(l, 16, new("cdd6e4"), wrap: true));
        }
        body.Add(Kit.Button("Read the license of Godot Engine", () => Show(true))).SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
    }
}
