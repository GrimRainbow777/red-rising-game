using Godot;

namespace RedRising;

/// <summary>Who made what. CREDITS.md says the same for people who read the source.</summary>
public partial class CreditsPage : MenuPage
{
    static readonly (string Title, string[] Lines)[] parts =
    [
        ("The world", ["Based on the Red Rising trilogy by Pierce Brown.", "A private, non-commercial fan project. It is not affiliated with or endorsed by the author or the publisher.", "None of the people in the game are characters from the books."]),
        ("Pictures", ["The icons, the emblems, the Sigils, the portraits and the footage of the HC were made for this game."]),
        ("Fonts", ["Aureate, our own cut of Montserrat, © 2024 The Montserrat.Git Project Authors.", "Archivo, © 2020 The Archivo Project Authors.", "Libre Baskerville, © 2012 The Libre Baskerville Project Authors.", "Covered By Your Grace, © 2010 Kimberly Geswein.", "All four are licensed under the SIL Open Font License 1.1."]),
        ("Worlds", ["The coasts of Earth come from Natural Earth, which is in the public domain.", "Every other surface was painted by a program written for this game.", "The ships, stations and buildings were modeled for this game with Blender."]),
        ("People", ["The heads under the portraits start from the base mesh of MakeHuman and MPFB, which is in the public domain (CC0). Skin, hair, clothes and paint are our own."]),
        ("Engine", ["Made with Godot Engine, © 2014 to present Godot Engine contributors, © 2007 to 2014 Juan Linietsky and Ariel Manzur, under the MIT License.", "Runs on .NET, © .NET Foundation and contributors, under the MIT License."]),
    ];

    bool license;
    public override void _Ready() => Show(false);
    public override void Back() { if (license) Show(false); else base.Back(); }
    void Show(bool full)
    {
        license = full; this.Clear(); var col = Frame(license ? "License of Godot Engine" : "Credits", 1000, 26);
        if (license) { var text = col.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).Grow(true, true).Add(Kit.Pad(0, 0, 20, 0)).Grow().Add(Kit.Label(Engine.GetLicenseText().Trim(), 16, Ui.Dim, Ui.Serif, true)); text.AddThemeConstantOverride("line_spacing", 7); return; }
        // Set like the end of a film: what somebody did on the left of an invisible line, and who it was on the right of it.
        foreach (var (title, lines) in parts)
        {
            var row = col.Add(Kit.Row(36)); var what = row.Add(Kit.Label(title, 17, Ui.Text, Ui.Head)).Min(190); what.HorizontalAlignment = HorizontalAlignment.Right; what.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            var text = row.Add(Kit.Col(6)).Grow(); foreach (var l in lines) text.Add(Kit.Label(l, 16, new("d3d4d6"), Ui.Serif, true)).AddThemeConstantOverride("line_spacing", 6);
        }
        var end = col.Add(Kit.Row(36)); end.Add(Kit.Gap(0)).Min(190); end.Add(Kit.Button("Read the license of Godot Engine", () => Show(true))).Min(0, 42);
    }
}
