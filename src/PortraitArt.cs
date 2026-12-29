using static System.FormattableString;

namespace RedRising;

public enum Temper { Loyal, Doubtful, Hostile }

/// <summary>Everything a face is made of. Colors are written as "#rrggbb".</summary>
public sealed record Face
{
    public bool Woman; public int Age, Hair, Beard, Jaw, Dress, Tilt; public bool Scar, Mirror, Ornate; public Temper Temper;
    public string Skin = "#e2b48c", Locks = "#d9a441", Eyes = "#e0a92e", Lips = "";
    /// <summary>Cloth, lining, trim, and the wall of the niche behind.</summary>
    public string Cloth = "#14161d", Lining = "#2a2d38", Trim = "#d8a83c", Wall = "#20283a", Frame = "#8a93a8";
    /// <summary>Lines of light on the skin of a Blue, and the paint on an Obsidian.</summary>
    public string Marks = "";
}

/// <summary>
/// Draws busts in a stone niche as vector art, on a sheet of 100 x 120 with the light from the left. Nothing here knows Godot:
/// a face goes in, an SVG comes out. Portrait.cs chooses the faces and paints them.
/// </summary>
public static class PortraitArt
{
    const string Arch = "M2,121 V50 A48,48 0 0 1 98,50 V121";

    // ------------------------------------------------------------ colors

    static (int R, int G, int B) Rgb(string c) => (Convert.ToInt32(c[1..3], 16), Convert.ToInt32(c[3..5], 16), Convert.ToInt32(c[5..7], 16));
    public static string Mix(string a, string b, double t) { var (x, y) = (Rgb(a), Rgb(b)); int M(int p, int q) => Math.Clamp((int)Math.Round(p + (q - p) * t), 0, 255); return $"#{M(x.R, y.R):x2}{M(x.G, y.G):x2}{M(x.B, y.B):x2}"; }
    static string Dark(string c, double t) => Mix(c, "#0b0a12", t);
    /// <summary>Hair darkens towards brown. Towards black it would turn green.</summary>
    static string Deep(string c, double t) => Mix(c, "#4a2208", t);
    static string Light(string c, double t) => Mix(c, "#fff3dc", t);

    // ------------------------------------------------------------ pen

    static string Fill(string d, string color, double a = 1) => d == "" ? "" : a >= 1 ? $"""<path d="{d}" fill="{color}"/>""" : Invariant($"""<path d="{d}" fill="{color}" fill-opacity="{a}"/>""");
    static string Line(string d, string color, double w, double a = 1) => Invariant($"""<path d="{d}" fill="none" stroke="{color}" stroke-width="{w}" stroke-opacity="{a}" stroke-linecap="round" stroke-linejoin="round"/>""");
    static string Dot(double x, double y, double r, string color) => Invariant($"""<circle cx="{x}" cy="{y}" r="{r}" fill="{color}"/>""");
    static string Oval(double x, double y, double rx, double ry, string color, double a) => Invariant($"""<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{color}" fill-opacity="{a}"/>""");
    static string Flip(string what) => $"""<g transform="translate(100,0) scale(-1,1)">{what}</g>""";

    public static string Draw(Face? f, string wall, string frame)
    {
        string head = $"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 120" width="100" height="120"><defs><clipPath id="n"><path d="{Arch} Z"/></clipPath></defs>""" + Fill(Arch + " Z", Dark(wall, f == null ? .55 : .25)), end = Line(Arch, frame, 1.8, f == null ? .35 : .8) + "</svg>";
        if (f == null) return head + end;
        // The niche: a lit disc behind the head, and shade that comes in from the right.
        string back = Dot(47, 48, 38, wall) + Dot(44, 44, 28, Light(wall, .07)) + Fill("M98,20 V121 H52 C78,104 88,60 80,14 Z", "#05070d", .22);
        string face = $"""<g transform="rotate({f.Tilt} 50 74)">{Head(f)}</g>""", person = $"""{HairBack(f)}{Neck(f)}<g transform="translate({(f.Woman ? "3,-7.5) scale(.94,1" : "-1.5,-9) scale(1.03,1")})">{Clothes(f)}</g>{face}"""; if (f.Mirror) person = Flip(person);
        return head + $"""<g clip-path="url(#n)">{back}<g transform="translate(-10.5,-4.5) scale(1.21)">{person}</g></g>""" + end;
    }

    // ------------------------------------------------------------ head

    static string Outline(Face f) => f.Woman
        ? f.Jaw switch
        {
            1 => "M33.6,37 C33.2,46 34.4,53.4 37.6,59.4 C41,65.4 45.6,69.8 50,69.8 C54.4,69.8 59,65.4 62.4,59.4 C65.6,53.4 66.8,46 66.4,37 C66,24.4 59.6,18 50,18 C40.4,18 34,24.4 33.6,37 Z",
            2 => "M33.8,37 C33.4,45 34,52 36.6,57.6 C39,63 44.6,69.2 50,69.2 C55.4,69.2 61,63 63.4,57.6 C66,52 66.6,45 66.2,37 C65.8,24.4 59.6,18 50,18 C40.4,18 34.2,24.4 33.8,37 Z",
            _ => "M34,37 C33.6,46 35.2,53.6 39,60 C42.4,65.8 46.4,70.6 50,70.6 C53.6,70.6 57.6,65.8 61,60 C64.8,53.6 66.4,46 66,37 C65.6,24.4 59.4,18 50,18 C40.6,18 34.4,24.4 34,37 Z",
        }
        : f.Jaw switch
        {
            1 => "M32.8,37 C32.4,46 32.8,53 35,59.6 C36.8,64.6 43.4,72.4 50,72.4 C56.6,72.4 63.2,64.6 65,59.6 C67.2,53 67.6,46 67.2,37 C66.8,24 60.4,17.6 50,17.6 C39.6,17.6 33.2,24 32.8,37 Z",
            2 => "M33.2,37 C32.8,46 34.2,54 37.4,60.4 C40.6,66.6 45.4,72.8 50,72.8 C54.6,72.8 59.4,66.6 62.6,60.4 C65.8,54 67.2,46 66.8,37 C66.4,24 60,17.6 50,17.6 C40,17.6 33.6,24 33.2,37 Z",
            _ => "M33,37 C32.6,46 33.4,54 36,60 C38.6,65.8 44.6,72 50,72 C55.4,72 61.4,65.8 64,60 C66.6,54 67.4,46 67,37 C66.6,24 60.2,17.6 50,17.6 C39.8,17.6 33.4,24 33,37 Z",
        };

    static string Head(Face f)
    {
        string skin = f.Skin, shade = Mix(Dark(skin, .30), "#8a3a2a", .16), deep = Mix(Dark(skin, .52), "#6a2418", .22), lit = Light(skin, .34), hair = f.Locks; bool old = f.Age > 1; var s = new System.Text.StringBuilder();
        // Ears.
        string ear = Fill("M33.6,42.6 C30.4,40.8 29.2,44.4 30.2,48.2 C31,51.4 33,53.6 34.6,52.4 Z", skin) + Line("M32.8,44.6 C31.4,44.4 31.2,47 32.2,49.4", shade, .7); string ears = ear + Flip(ear) + Fill("M66.4,42.6 C69.6,40.8 70.8,44.4 69.8,48.2 C69,51.4 67,53.6 65.4,52.4 Z", shade, .6); s.Append(f.Woman ? $"""<g transform="translate(5.5,3) scale(.89,.94)">{ears}</g>""" : ears);
        s.Append(Fill(Outline(f), skin));
        // Light on brow and cheek, shadow on the far side: under the cheekbone it runs in towards the mouth.
        s.Append(Fill("M37,33 C38,25 44,21 51,20.6 C47,24 45,29 45.6,34.6 C42,33.4 39,33.6 37,37 Z", lit, .55)).Append(Fill("M35.6,49 C38,47.6 42,48.6 44.4,51.2 C42.6,55.4 38.6,56.6 36.4,54.4 Z", lit, .5));
        string far = f.Woman ? "M58,19.6 C63.8,22.6 65.7,29 66,37 C66.4,46 64.8,53.6 61,60 C57.6,65.8 53.6,70.6 50,70.6 C52.8,67.6 56.4,64.4 57.6,60.6 C58.6,57 61.4,54 62.2,50 C62.8,46 61.4,43 61.6,39 C61.8,32 61,25 58,19.6 Z"
            : "M58,18.8 C64.6,22 66.7,29 67,37 C67.4,46 66.6,54 64,60 C61.4,65.8 55.4,72 50,72 C53.4,69 57,65.6 58,61 C58.6,57.2 62,54.6 62.6,50 C63,46 61.6,43 61.8,39 C62,32 61.4,24.6 58,18.8 Z";
        s.Append(Fill(far, shade, .55));
        if (!f.Woman && f.Beard == 0) s.Append(Fill("M35.6,58 C38,62 42,62.6 44.6,60.4 C47.6,59 52.4,59 55.4,60.4 C58,62.6 62,62 64.4,58 C61.6,65.6 55.4,72 50,72 C44.6,72 38.4,65.6 35.6,58 Z", Mix(shade, hair, .25), .16));
        // Eye sockets, nose and the shadow below it.
        s.Append(Oval(41.8, 43.6, 6, 3.6, shade, .38)).Append(Oval(58.2, 43.6, 6, 3.6, deep, .30));
        s.Append(Fill(f.Woman ? "M50.4,42 C51,47.4 52.8,51.4 53.2,54 C53.2,55.9 51.6,56.4 50,56.4 C48.8,56.4 47.6,56.2 47,55.6 C49.4,55.4 50.6,53.6 50.2,50.6 Z" : "M50.6,41 C51.2,47 53.4,51.4 54,54.4 C54,56.6 52,57.2 50,57.2 C48.4,57.2 47,57 46.2,56.2 C49.2,56 50.8,53.8 50.4,50.4 Z", shade, .75)).Append(Line(f.Woman ? "M48.8,43.6 C48.6,47.6 48.4,50.6 48,53.2" : "M48.4,43 C48.2,47.4 47.8,51 47.4,53.6", lit, 1.1, .7));
        double w = f.Woman ? 0 : .5; s.Append(Line(Invariant($"M{46.9 - w},{55.6 + w} C{47.2 - w},{56.5 + w} 48.4,{56.4 + w} 48.9,{56.1 + w}"), deep, .8)).Append(Line(Invariant($"M{53.1 + w},{55.6 + w} C{52.8 + w},{56.5 + w} 51.6,{56.4 + w} 51.1,{56.1 + w}"), deep, .8));
        s.Append(Mouth(f, shade, deep));
        // Age draws its lines, at first beside the mouth, then on the brow and under the eyes.
        if (f.Age > 0) s.Append(Line("M44.6,56.6 C42.6,58.6 41.6,60.6 41.6,62.6", shade, .75, .8)).Append(Line("M55.4,56.6 C57.4,58.6 58.4,60.6 58.4,62.6", deep, .75, .55));
        if (old) s.Append(Line("M40.6,28.6 C45,27.2 54,27.2 59,28.8 M41.6,32.2 C46,31 54,31 58.4,32.4", shade, .7, .75)).Append(Line("M38.4,49.2 C40.4,50.8 43.4,50.8 45,49.6 M55,49.6 C56.6,50.8 59.6,50.8 61.6,49.2", shade, .75, .9)).Append(Line("M36.4,46 L34.6,45 M36.4,47.4 L34.8,47.8 M63.6,46 L65.4,45 M63.6,47.4 L65.2,47.8", shade, .6, .8)).Append(Fill("M37.6,53 C39.6,56.6 41,60 40.6,64 C38,61 36.6,57 36.6,53.6 Z", shade, .35));
        if (f.Marks != "") s.Append(Marks(f));
        s.Append(Eye(f, false, shade, deep)).Append(Eye(f, true, shade, deep)); s.Append(Beards(f));
        // The scar of the Peerless runs from the cheekbone to the corner of the mouth.
        if (f.Scar) s.Append(Line("M37.6,49.8 C38.4,54.4 40.2,58.4 43.6,61.4", deep, 1.7, .55)).Append(Line("M37.8,49.6 C38.7,54.2 40.5,58.1 43.8,61", Light(Mix(skin, "#e08a78", .45), .25), 1));
        return s.Append(HairFront(f)).ToString();
    }

    static string Eye(Face f, bool right, string shade, string deep)
    {
        // Drawn for the left eye; the right one is its mirror image, apart from the gaze and the light.
        double up = f.Temper switch { Temper.Loyal => 2.15, Temper.Doubtful => right ? 1.7 : 2.2, _ => 1.4 } - (f.Age > 1 ? .4 : 0), down = f.Temper == Temper.Hostile ? 1.2 : 1.4, gaze = f.Temper == Temper.Doubtful ? .9 : 0, y = 45; if (right) gaze = -gaze; string line = Mix(deep, "#160a08", .55);
        string shape = Invariant($"M37.2,{y + .1} C38.6,{y - up * .9} 40.6,{y - up * 1.12} 42.4,{y - up * .95} C44.2,{y - up * .7} 45.6,{y + .1} 46.4,{y + .9} C44.4,{y + down * .95} 40,{y + down * 1.25} 37.2,{y + .1} Z");
        string lid = Invariant($"M36.6,{y - .2} C38.4,{y - up * 1.05} 40.6,{y - up * 1.3} 42.6,{y - up * 1.1} C44.6,{y - up * .8} 45.8,{y} 46.6,{y + .9}"), clip = right ? "e2" : "e1";
        var s = new System.Text.StringBuilder($"""<clipPath id="{clip}"><path d="{shape}"/></clipPath>"""); s.Append(Fill(shape, right ? "#c4b6a8" : "#e6dace"));
        s.Append($"""<g clip-path="url(#{clip})">""").Append(Dot(42 + gaze, y - .1, 2.75, Dark(f.Eyes, .5))).Append(Dot(42 + gaze, y - .1, 2.25, f.Eyes)).Append(Dot(42 + gaze, y + .7, 1.35, Light(f.Eyes, .4))).Append(Dot(42 + gaze, y - .1, 1.1, "#120a08")).Append(Dot(41.2 + (right ? 1.6 : 0) + gaze, y - .9, .55, "#ffffff")).Append(Line(lid, line, 1.6, .35)).Append("</g>");
        s.Append(Line(lid, line, f.Woman ? 1.25 : .95)); if (f.Woman) s.Append(Line(Invariant($"M37,{y - .3} L35.4,{y - 1.7}"), line, .8)); s.Append(Line(Invariant($"M38.2,{y - up - 1.2} C40.6,{y - up - 2.1} 43.6,{y - up - 1.7} 45.4,{y - up * .4 - 1.1}"), deep, .55, .8)); s.Append(Line(Invariant($"M38.8,{y + down * 1.02} C41,{y + down * 1.25} 43.6,{y + down * 1.1} 45.2,{y + down * .75}"), deep, .4, .7));
        // The brow says most about the mood.
        double inner = f.Temper switch { Temper.Hostile => 2.5, Temper.Doubtful => right ? 1.2 : -1.2, _ => 0 }, outer = f.Temper switch { Temper.Hostile => -.6, Temper.Doubtful => right ? .2 : -1.6, _ => 0 }, thick = f.Woman ? 1.15 : 1.9; string brow = (f.Woman ? f.Hair == 8 : f.Hair == 5 && f.Beard == 0) ? Dark(f.Skin, .35) : Deep(f.Locks, .55);
        s.Append(Fill(Invariant($"M46.8,{40.2 + inner} C44,{38.6 + inner * .55 + outer * .3} 40,{37.4 + outer} 35.4,{40 + outer} C39.6,{38.9 + outer + thick * .3} 43.6,{39.6 + inner * .6 + thick * .75} 46.6,{40.6 + inner + thick * .8} Z"), brow));
        if (f.Temper == Temper.Hostile) s.Append(Line("M48.6,38.6 L48.2,42.2", deep, .6, .8));
        return right ? Flip(s.ToString()) : s.ToString();
    }

    static string Mouth(Face f, string shade, string deep)
    {
        double c = f.Temper switch { Temper.Loyal => -.9, Temper.Doubtful => .25, _ => 1.1 }, w = f.Woman ? 5 : 5.8, y = 62, far = f.Temper == Temper.Doubtful ? 1 : 0; string lips = f.Lips != "" ? f.Lips : Mix(f.Skin, "#a4483a", f.Woman ? .55 : .30), line = Mix(deep, "#2a0c0a", .45);
        string mid = Invariant($"M{50 - w},{y + c} C{47.4},{y + .2 - c * .1} {52.6},{y + .2 - c * .1} {50 + w},{y + c - far}");
        return Fill(Invariant($"M{50 - w},{y + c} C{50 - w * .5},{y - 1.1} 48.8,{y - 1.8} 50,{y - 1.2} C51.2,{y - 1.8} {50 + w * .5},{y - 1.1} {50 + w},{y + c - far} C52.6,{y + .4} 47.4,{y + .4} {50 - w},{y + c} Z"), Dark(lips, .22)) + Fill(Invariant($"M{50 - w * .8},{y + .4 + c * .7} C48,{y + .3} 52,{y + .3} {50 + w * .8},{y + .4 + c * .7 - far * .7} C{53},{y + 3.2} {47},{y + 3.2} {50 - w * .8},{y + .4 + c * .7} Z"), lips)
            + Line(Invariant($"M48,{y + 1.5} C49.4,{y + 1.9} 50.6,{y + 1.9} 51.6,{y + 1.6}"), Light(lips, .5), .6, .7) + Line(mid, line, .75) + Line(Invariant($"M47.4,{y + 4.2} C49,{y + 4.9} 51,{y + 4.9} 52.6,{y + 4.2}"), shade, .9, .8);
    }

    static string Marks(Face f)
    {
        // Lines of light run over the bald head of a Blue. An Obsidian carries dark signs.
        bool glow = f.Marks[0] == '#' && Rgb(f.Marks).B > 170; string d = glow ? "M50,18.4 V30 M50,24 L45,28 V34 M50,24 L55,28 V34 M41,20.6 C38,25 37.4,30 38.6,35.6 M59,20.6 C62,25 62.6,30 61.4,35.6 M35,40 C34.6,48 36,54 39,58.6 L42,59 M65,40 C65.4,48 64,54 61,58.6 L58,59" : "M36,51 L44,54 M35.8,54 L42.6,57 M64,51 L56,54 M64.2,54 L57.4,57 M50,20 V34 M46,24 L50,28 L54,24 M46,29 L50,33 L54,29";
        return (glow ? Line(d, f.Marks, 1.9, .28) : "") + Line(d, f.Marks, glow ? .75 : 1.3, glow ? 1 : .75) + (glow ? Dot(50, 31, 1, f.Marks) + Dot(45, 34.6, .8, f.Marks) + Dot(55, 34.6, .8, f.Marks) + Dot(42.6, 59, .8, f.Marks) + Dot(57.4, 59, .8, f.Marks) : "");
    }

    // ------------------------------------------------------------ hair

    static string Strands(string d, Face f, double w = .8) => Line(d, Light(f.Locks, .45), w, .75);
    static string HairBack(Face f)
    {
        string c = Deep(f.Locks, .5), d = Deep(f.Locks, .72);
        return (f.Woman, f.Hair) switch
        {
            (true, 0) => Fill("M30,40 C25,58 28,78 22,100 C34,108 66,108 78,100 C72,78 75,58 70,40 C66,18 34,18 30,40 Z", c) + Line("M30,60 C29,76 28,88 27,98 M70,60 C71,76 72,88 73,98 M34,66 C33,80 33,90 32,100", d, 1.1, .8),
            (true, 1) => Fill("M32,36 C28,50 32,62 38,70 L62,70 C68,62 72,50 68,36 Z", c),
            (true, 2) => Fill("M31,36 C26,50 27,64 30,73 C36,77 64,77 70,73 C73,64 74,50 69,36 C66,18 34,18 31,36 Z", c),
            (true, 3) => Fill("M40,14 C39,5 45,1 51,1.4 C58,1.8 62,7 60,14.6 Z", c) + Line("M44,12 C43,7 47,4 51,4 M50,13 C50,8 54,6 57,8", Light(f.Locks, .1), .8),
            (true, 4) => Fill("M32,36 C28,50 28,60 31,69 L62,68 C70,58 72,48 68,36 Z", c),
            (true, 6) => Fill("M33,28 C24,30 22,42 26,50 C21,56 22,66 28,70 C28,78 36,82 42,78 L60,78 C66,82 74,78 73,70 C79,65 79,56 74,50 C78,42 76,30 67,28 Z", c),
            (true, 7) => Fill("M33,34 C27,44 30,62 37,68 L63,68 C70,62 73,44 67,34 Z", c),
            (false, 4) => Fill("M33,38 C29,52 31,68 36,80 L64,80 C69,68 71,52 67,38 Z", c) + Line("M34,60 C34,68 36,74 38,79 M66,60 C66,68 64,74 62,79", d, 1, .8),
            (false, 7) => Fill("M32,34 C27,48 28,66 27,82 C34,88 66,88 73,82 C72,66 73,48 68,34 Z", c) + Line("M31,56 C31,66 31,74 30,82 M69,56 C69,66 69,74 70,82", d, 1, .8),
            _ => "",
        };
    }
    static string HairFront(Face f)
    {
        string c = f.Locks, d = Deep(f.Locks, .34), e = Deep(f.Locks, .58);
        // Each cut has its shape, a darker far side, parting lines and a few strands in the light.
        string Cut(string shape, string far, string part, string lit) => Fill(shape, c) + Fill(far, d, .85) + (part == "" ? "" : Line(part, e, .8, .8)) + (lit == "" ? "" : Strands(lit, f));
        return (f.Woman, f.Hair) switch
        {
            (true, 0) => Cut("M32,58 C28,40 30,15 51,13.4 C71,14 73,38 68.6,58 C68,50 67.4,42 64.6,35 C61,28 55,23.4 48,20.6 C42,25 36,31 35,40 C34.4,46 33.4,52 32,58 Z", "M58,15.4 C72,20 72.6,40 68.6,58 C68,50 67.4,42 64.6,35 C62.4,30.6 59.4,27.2 56,24.6 C58.6,22 59,18.6 58,15.4 Z", "M48,20.6 C54,21.6 60,25.6 63.6,31 M48,20.6 C42,22 37,27 34.4,34", "M46,16.4 C39,18.6 34.4,25 33.2,33 M50.6,16 C57,17.4 62.6,21.6 65.4,28 M43.6,18.2 C38,21.6 35,27 33.8,33.6"),
            (true, 1) => Cut("M33,44 C29.4,26 37,13.6 50,13.6 C63,13.6 70.6,26 67,44 C66.2,36 63,30 58,27 C53,24.8 47,24.8 42,27 C37,30 33.8,36 33,44 Z", "M56,14.6 C66,17 69.8,28.6 67,44 C66.2,36 63,30 58,27 C59.4,22.6 58.6,18 56,14.6 Z", "M42,27 C39,24 38,21 39,18 M50,25.4 C48,21.6 48,18 49.4,14.4 M58,27 C60,23.6 60,20 58.4,16.4", "M36,31 C36,26 38.6,21.6 42.6,19 M44.4,24.6 C43.4,21.4 44,18.4 46,16")
                + Fill("M31.6,27 C30.6,16.6 39.6,9 50,9 C60.4,9 69.4,16.6 68.4,27 C66,19.6 58.6,15.4 50,15.4 C41.4,15.4 34,19.6 31.6,27 Z", c) + Line("M34,21 L39,17.6 M38.4,15.6 L43,14.6 M43.6,12 L47.6,14 M50,11 L53,14.4 M56,11.6 L57.6,15.6 M61,14 L61.6,17.8 M65,17.6 L64.6,21.6", e, 1, .85) + Strands("M35.6,18 L38.6,14.4 M41.4,13 L45,11", f),
            (true, 2) => Cut("M31.6,63 C27.4,44 29,14.4 50.4,13.4 C71.6,14.4 72.8,44 68.4,63 C67.4,65 65,65 64.6,63 C66.4,54 66.4,45 64.6,37.6 C56,39.4 44,39.4 35.4,37.6 C33.6,45 33.6,54 35.4,63 C35,65 32.6,65 31.6,63 Z", "M57,14.8 C71.6,18 72.4,46 68.4,63 C67.4,65 65,65 64.6,63 C66.4,54 66.4,45 64.6,37.6 C62.4,38.2 60,38.5 57.6,38.7 C59.8,31 60,22 57,14.8 Z", "M42,38.6 C41,31 43,22 48,15 M52,38.9 C52.4,30 52,22 50.6,14.6", "M37,35.6 C36.6,28 39,21 43.4,17 M47.6,37 C46.6,30 47,23.6 49,18"),
            (true, 3) => Cut("M33.2,41 C30,25 37,13.4 50,13.4 C63,13.4 70,25 66.8,41 C65.6,34 62.4,28.6 57,25 C52,23.4 47,23.6 42.6,25.4 C37.4,28.8 34.4,34.4 33.2,41 Z", "M57,14.6 C66,17.4 69.4,28 66.8,41 C65.6,34 62.4,28.6 57,25 C58.6,21.6 58.6,18 57,14.6 Z", "M42.6,25.4 C43,21 45.6,17 49,14.6 M52,23.8 C53,20 53,17 52,14 M36.4,31.6 C36.4,26 39,20.6 43,17.4", "M34.8,33.6 C34.8,27.6 37.4,22 41.4,18.6 M46.4,22.6 C46.8,19.4 48.4,16.6 50.4,15"),
            (true, 4) => Cut("M32.8,46 C28.8,27 36,13.4 50,13.4 C64,13.4 71.2,27 67.2,46 C66.4,38 64.6,32 60,27.4 C54,29.6 43,28 39.4,24.6 C36,30 34,38 32.8,46 Z", "M57,14.6 C67.6,18 70.8,30 67.2,46 C66.4,38 64.6,32 60,27.4 C60.6,22.6 59.6,18 57,14.6 Z", "M39.4,24.6 C42,20 46,16.6 51,15 M47,27.6 C50,24 52,20 52.6,15.4", "M35,34 C35.6,27.6 38.6,21 43.4,17.6 M42.4,23.8 C44.6,20.6 47.6,18.2 51,17")
                // The braid lies over the near shoulder.
                + string.Concat(Enumerable.Range(0, 6).Select(i => { double y = 64 + i * 7.4, x = 34.2 - i * .9 + (i % 2) * .8, w = 4.8 - i * .35; return Fill(Invariant($"M{x},{y - 5} C{x + w + 1},{y - 3} {x + w},{y + 3.6} {x},{y + 5} C{x - w},{y + 3.6} {x - w - 1},{y - 3} {x},{y - 5} Z"), i % 2 == 0 ? c : Light(c, .12)) + Line(Invariant($"M{x - w * .6},{y - 1.6} C{x - 1},{y + 1} {x + 1},{y + 1} {x + w * .6},{y - 1.6}"), e, .7, .8); })) + Fill("M27,105 L32,105 L31.6,114 L29.4,111 L27.2,114 Z", d),
            (true, 5) => Cut("M33.4,47 C28,30 34,12.4 52,12.6 C69,13 73.6,30 67.6,47 C68,38 66,31 60,26 C55,32 43,34.6 35.4,33.6 C34.4,38 34,42.6 33.4,47 Z", "M59,13.8 C71,18 72.6,33 67.6,47 C68,38 66,31 60,26 C61.8,22 61.4,17.4 59,13.8 Z", "M60,26 C58,21 55,17 51,14.6 M52,30.6 C54,26 54,20 51.6,15.6 M42.6,33.6 C46.4,29.6 49,23 49.6,16.4", "M35.8,31 C36.6,25 40,19 45,16 M39.4,32 C42.6,28 45,22 46,17"),
            (true, 6) => Cut("M32,60 C27,56 27.6,50 31,47 C26.6,42 28,35 33,33.4 C31,26 36,19.6 42,20 C44,13.6 52,12 56,16 C62,13.6 68.4,19 67.6,25.6 C73,28.6 73.4,36 69.6,39.6 C73.4,44 72.4,51 68.4,53.4 C69,57 68.4,59.4 67.6,60 C67.6,52 66.6,44 63.4,38 C59,40 55,37.6 54,34 C50,37.4 44,37 41.6,33.4 C37,37 34.4,42 34,48 C33.4,52 33,56 32,60 Z", "M56,16 C62,13.6 68.4,19 67.6,25.6 C73,28.6 73.4,36 69.6,39.6 C73.4,44 72.4,51 68.4,53.4 C69,57 68.4,59.4 67.6,60 C67.6,52 66.6,44 63.4,38 C64.6,31 61,24 56,24 Z", "M33,33.4 C36,31 39,31.6 41.6,33.4 M42,20 C41,24 42.6,27 46,27.6 M56,16 C53,19 53,23 55.6,25 M67.6,25.6 C64,25.6 62,28 62.4,31 M31,47 C34,45.6 35,43 34.6,40", "M36,25 C37.6,22.6 40,22 42,22.6 M46,18 C48,15.8 51,15.8 53,17.4 M31.4,38.4 C32,36.4 33.4,35.4 35.4,35.2"),
            (true, 8) => Fill("M40.6,21 C43,19.2 47,18.8 50,19.4 C46.6,21.4 43.6,24.4 42,28 C39.8,26.4 39.4,23.4 40.6,21 Z", "#ffffff", .22),
            (true, _) => Cut("M33.4,45 C28.6,26 36,13 50,13 C64,13 71.4,26 66.6,45 C66,36.6 63.6,30 58.6,26 C53,22.6 47,22.6 41.4,26 C36.4,30 34,36.6 33.4,45 Z", "M57,14 C67.6,17.6 70.6,30 66.6,45 C66,36.6 63.6,30 58.6,26 C59.6,22 59,17.6 57,14 Z", "M41.4,26 C40,21.6 41.6,17.4 45,14.4 M47.4,23.6 C46.4,20 47,16.6 49,13.8 M53.4,23.8 C54.4,20 54,17 52.6,14", "M36,31 C35.4,25 38,19 42,16.2 M44.4,24.4 C43.6,20.8 45,17.6 47.4,15.4"),
            (false, 0) => Cut("M32.8,43 C29.4,26 36,12 52,11.8 C67.4,12 71,27 67.2,43 C67.2,38 66.4,34 64.8,31.4 C63.6,29 62.6,26 60.4,23.6 C57.4,23.4 54.6,25.6 50.4,26.2 C46.4,25.4 43.6,23 40.4,23.4 C38.4,26 37.2,29 35.6,31.6 C34.2,34.6 33.4,38.6 32.8,43 Z", "M58,12.8 C69.4,16 70.6,30 67.2,43 C67.2,38 66.4,34 64.8,31.4 C63.6,29 62.6,26 60.4,23.6 C60.8,19.6 60,15.8 58,12.8 Z", "M40.4,23.4 C41.6,19.6 43.6,16.4 46.6,14 M46.4,25 C46.8,20.6 48.2,16.6 50.8,13.2 M52.6,25.4 C54.2,21 54.8,16.6 54,12.8 M59.4,23.8 C60.4,20.6 60.2,17 58.8,14", "M35.4,33 C35.4,26.6 38,20.4 42.4,16.6 M41.6,26 C42.2,21.8 44.6,17.6 48,14.6 M49.2,24.8 C50,21 51,17.4 52.4,14"),
            (false, 1) => Cut("M33,42 C28,27 34,11.6 51,11.4 C69.4,11.2 72.6,28 67.2,42 C66.8,36.6 65.4,32 62.4,28.6 C55,30.6 46,28.6 40.6,23.6 C37.4,28.6 34.6,35 33,42 Z", "M58,12.4 C71,16 71.4,31 67.2,42 C66.8,36.6 65.4,32 62.4,28.6 C62.8,23 61.6,17 58,12.4 Z", "M40.6,23.6 C43.4,19 48,15.4 53.4,13.8 M48.6,27.2 C52.4,23.6 55,19 56,14 M56.6,29 C59.4,25.6 60.6,21 60.2,16.4", "M34.6,33 C35,26 38,19 43,15.4 M43.6,22.6 C46.2,19 50,16.4 54,15.2 M51.4,27.4 C54.4,24.4 56.6,20.6 57.4,17"),
            (false, 2) => Cut("M32.6,46 C28,43 28.6,37 32,34.6 C28.6,28.6 32.6,21 38.6,21 C39,13.6 47.6,10 52.6,14.4 C58.4,9.8 67,14.6 66,21.4 C72.4,23.4 73.4,31 69.6,34.6 C73,39 71.4,45 67.4,46 C67.4,41 66.4,37 63.6,34.6 C60.4,37 56.6,35.4 55.4,32 C51.6,35.4 46.4,34.4 44.6,31.2 C41.4,35 37,35 36.4,34.6 C34,38 33,42 32.6,46 Z", "M52.6,14.4 C58.4,9.8 67,14.6 66,21.4 C72.4,23.4 73.4,31 69.6,34.6 C73,39 71.4,45 67.4,46 C67.4,41 66.4,37 63.6,34.6 C64.6,28 61,22 56,21.6 Z", "M38.6,21 C38,25 40.4,28 44,27.6 M52.6,14.4 C50,18 51.4,22.4 55,23 M66,21.4 C62,21.6 60,25 61,28 M32,34.6 C35,34 36.4,31 35.4,28 M44.6,31.2 C44.2,28.4 46,26 48.8,26", "M33.4,28 C33.6,25 35.6,23.2 38.4,23.2 M41,18.4 C42.4,15.4 46,14 49.4,15 M46.8,23.4 C47.4,21 49.4,19.6 51.6,20"),
            (false, 3) => Fill("M34,41 C31.6,27 38,17.8 50,17.4 C62,17.8 68.4,27 66,41 C65.6,35 64.4,31 62,28.4 C55,26 45,26 38,28.4 C35.6,31 34.4,35 34,41 Z", Mix(c, f.Skin, .5), .8) + Cut("M37.6,29 C38,17 44,9.6 51,9.4 C58.6,9.6 63.6,17 62.8,29 C56,25 45,25 37.6,29 Z", "M56,10.8 C62,14 63.6,21 62.8,29 C60.6,27.6 58.2,26.8 55.8,26.4 C57.6,21 57.8,15.4 56,10.8 Z", "M42.6,26.8 C43.4,20 46,14 49.6,10.6 M50,25.8 C51,20 51.6,14.6 51.4,10.2", "M39.8,26.8 C40.8,20.6 43.4,15 46.8,11.8 M46.4,25.6 C47.2,20.4 48.8,15.6 50.4,12.4"),
            (false, 4) => Cut("M33,44 C29.4,27 36,12.8 50,12.8 C64,12.8 70.6,27 67,44 C66.6,37 65.4,32.4 63,29 C62,26.6 60.6,24.4 58.8,22.8 C56,23.2 53.4,24.8 50,25 C46.6,24.8 44,23.2 41.2,22.8 C39.4,24.4 38,26.6 37,29 C34.6,32.4 33.4,37 33,44 Z", "M57,14 C67.4,17.6 70.2,30 67,44 C66.6,37 65.4,32.4 63,29 C62,26.6 60.6,24.4 58.8,22.8 C59.4,19.4 58.8,16.4 57,14 Z", "M41.2,22.8 C41.6,19 43.4,16 46,14 M47,24.4 C47,20 48.2,16.6 50,13.8 M53.4,24.4 C54.6,20 54.6,17 53.4,14", "M35.6,32 C35.4,26 38,20 42.4,16.4 M43.2,24.8 C43.4,20.8 45.4,17.4 48,15"),
            (false, 5) => Fill("M40,20.6 C43,18.8 47,18.4 50,19 C46.6,21 43.6,24 42,27.6 C39.6,26 39,23 40,20.6 Z", "#ffffff", .22),
            (false, 6) => Fill("M33.4,42 C31,27 38,16.6 50,16.4 C62,16.6 69,27 66.6,42 C66.2,37 65.4,33.6 63.8,31.4 C62.6,29 61.6,27 59.6,25.4 C56.6,25.4 54,27 50,27 C46,27 43.4,25.4 40.4,25.4 C38.4,27 37.4,29 36.2,31.4 C34.6,33.6 33.8,37 33.4,42 Z", c) + Fill("M57,17.6 C66.4,21 68.8,31 66.6,42 C66.2,37 65.4,33.6 63.8,31.4 C62.6,29 61.6,27 59.6,25.4 C59.6,22.6 58.8,20 57,17.6 Z", d, .85) + Strands("M37,30 C37.4,25 40.4,21 44.4,18.8 M41.6,27.4 C42.4,23.6 44.6,20.8 47.6,19", f),
            (false, _) => Cut("M31.8,58 C28,40 30,14 50.6,12.6 C71.6,14 72.4,40 68.2,58 C67.8,48 67.4,39 63.6,32.6 C60.4,28 56,24.8 51,22.8 C45.4,25 40,28.6 36.8,33.6 C33.4,40 32.6,49 31.8,58 Z", "M58,14.6 C71.6,19 71.8,41 68.2,58 C67.8,48 67.4,39 63.6,32.6 C61.6,29.8 59.2,27.4 56.4,25.6 C59,22.4 59.4,18.4 58,14.6 Z", "M51,22.8 C56,23 61,26 64.6,31 M51,22.8 C45,23 39.6,26.6 35.8,32", "M46.6,16 C39.6,18.6 35,25 33.6,33 M54,15.8 C60,17.6 64.4,22 66.4,28.4 M48,19.4 C42.4,21 38,24.6 35.4,29.6"),
        };
    }
    static string Beards(Face f)
    {
        if (f.Woman || f.Beard == 0) return ""; string c = f.Locks, d = Deep(c, .34), e = Deep(c, .55);
        string lip = Fill("M43,61.4 C45,58.6 48.4,57.8 50,58.8 C51.6,57.8 55,58.6 57,61.4 C54.6,61 52,60.6 50,61 C48,60.6 45.4,61 43,61.4 Z", c);
        return f.Beard switch
        {
            1 => Fill("M34.4,52 C36,58.4 39.4,60 42.4,59.4 C44.6,57.4 55.4,57.4 57.6,59.4 C60.6,60 64,58.4 65.6,52 C66,62 60,73.4 50,73.6 C40,73.4 34,62 34.4,52 Z", Mix(c, f.Skin, .25), .55),
            2 => Fill("M33.4,48 C35,56 39,60.6 42.6,60 C44.4,57.6 55.6,57.6 57.4,60 C61,60.6 65,56 66.6,48 C68,62 62,77.6 50,78 C38,77.6 32,62 33.4,48 Z M45.6,63.6 C47,66.4 53,66.4 54.4,63.6 C52,65.2 48,65.2 45.6,63.6 Z", c) + Fill("M57.4,60 C61,60.6 65,56 66.6,48 C68,62 62,77.6 50,78 C57,73 59.4,66 57.4,60 Z", d, .8) + Line("M38,60 C39,67 42,72.6 46,75.6 M44,67 C45,71 47,74.6 49.6,77 M55,67.6 C54.6,71.6 53,75 51,77", e, .8, .7) + lip,
            // Long and forked, as some old warriors wear it.
            _ => Fill("M33.4,48 C35,56 39,60.6 42.6,60 C44.4,57.6 55.6,57.6 57.4,60 C61,60.6 65,56 66.6,48 C68.6,64 65,82 59.6,94 C57.6,88 54,83 50,81 C46,83 42.4,88 40.4,94 C35,82 31.4,64 33.4,48 Z", c) + Fill("M57.4,60 C61,60.6 65,56 66.6,48 C68.6,64 65,82 59.6,94 C57.6,88 54,83 50,81 C57,75 59.6,67 57.4,60 Z", d, .8) + Line("M37,60 C37,70 38.6,80 41,88 M42,66 C41.6,73 42.6,79 44,83.6 M47,68 C46.6,73 47,77 48,80.6 M58.6,66 C59,74 58.4,82 57.6,87", e, .9, .7) + lip,
        };
    }

    // ------------------------------------------------------------ neck and clothes

    static string Neck(Face f)
    {
        string skin = Dark(f.Skin, .08), shade = Mix(Dark(f.Skin, .38), "#8a3a2a", .16); double w = f.Woman ? 7.6 : 9.8 + f.Jaw % 2; string S(double k) => Invariant($"{50 + k * w}");
        return Fill($"M{S(-1)},58 L{S(1)},58 C{S(1)},76 {S(1.1)},84 {S(1.9)},92 L50,108 L{S(-1.9)},92 C{S(-1.1)},84 {S(-1)},76 {S(-1)},58 Z", skin) + Fill($"M{S(-1)},62 L{S(1)},62 C{S(1)},76 {S(1.1)},84 {S(1.9)},92 L{S(.9)},100 C{S(.5)},90 {S(.5)},82 {S(.1)},79 C{S(-.5)},77 {S(-.9)},73 {S(-1)},68 Z", shade, .8);
    }

    static string Clothes(Face f)
    {
        string c = f.Cloth, d = Dark(c, .45), l = Light(c, .10), t = f.Trim, td = Dark(t, .4), lin = f.Lining;
        string body = Fill("M-6,126 C-3,106 12,98 29,93.4 L38,88 L50,103 L62,88 L71,93.4 C88,98 103,106 106,126 Z", c) + Fill("M50,103 L62,88 L71,93.4 C88,98 103,106 106,126 H50 Z", d, .7) + Fill("M-6,126 C-3,106 12,98 29,93.4 C20,100 10,108 7,126 Z", l, .9);
        // The high collar that every officer of a House wears: two stiff wings, lined and edged.
        string collar = Fill("M37.4,74 C35.6,82 33,89 29.4,94 L45.6,106 L50,101 C44,95 40.6,85 40,75 Z", c) + Fill("M40,75 C40.6,85 44,95 50,101 L48.4,103 C41.6,97 38,86 37.4,74 Z", lin) + Line("M37.4,74 C35.6,82 33,89 29.4,94", t, 1.1) + Line("M37.4,74 L40,75 C40.6,85 44,95 50,101", t, 1.2)
            + Fill("M62.6,74 C64.4,82 67,89 70.6,94 L54.4,106 L50,101 C56,95 59.4,85 60,75 Z", d) + Fill("M60,75 C59.4,85 56,95 50,101 L51.6,103 C58.4,97 62,86 62.6,74 Z", Dark(lin, .4)) + Line("M62.6,74 C64.4,82 67,89 70.6,94", td, 1.1) + Line("M62.6,74 L60,75 C59.4,85 56,95 50,101", t, 1.2);
        string Buttons(double x, int n) => string.Concat(Enumerable.Range(0, n).Select(i => Dot(x, 109 + i * 6.5, 1.35, t) + Dot(x - .35, 108.6 + i * 6.5, .5, Light(t, .6))));
        string Board(bool far) { string p = Fill("M12,100.4 C17,96.4 24,94 30,93 L31.6,97.4 C25,99 18.6,101.4 14,105 Z", far ? Dark(lin, .4) : lin) + Line("M12,100.4 C17,96.4 24,94 30,93 L31.6,97.4 C25,99 18.6,101.4 14,105 Z", far ? td : t, 1); return far ? Flip(p) : p; }
        switch (f.Dress)
        {
            case 0: // Uniform with shoulder boards and two rows of buttons.
                return body + Fill("M43,106 L50,101 L60,106.6 L61,126 H42 Z", l, .5) + Line("M43.4,105.6 L42,126", td, .9) + Line("M58.6,105.6 L61,126", td, .9) + Buttons(45.4, 3) + Buttons(57, 3) + Board(false) + Board(true) + collar;
            case 1: // Armor: a gorget round the neck, plates on the shoulders with a ridge of metal.
            {
                string p = Mix(c, f.Ornate ? t : "#8a92a4", f.Ornate ? .55 : .35), pl = Light(p, .28), pd = Dark(p, .5);
                string shoulder = Fill("M-10,128 C-12,104 6,90 27,91 C35,96 37,108 33,126 Z", p) + Fill("M-10,128 C-12,104 6,90 27,91 C14,96 3,106 1,128 Z", pl, .8) + Fill("M33,126 C36,112 35,98 27,91 C30,102 28,114 22,126 Z", pd, .7) + Line("M27,91 C35,96 37,108 33,126", t, 1.3) + Line("M3,122 C6,109 16,101.6 34.6,102.6 M9,127 C12,116 20,111 35,111.4", t, .9) + Dot(28.6, 97, 1.3, t);
                return body + Fill("M30,96 L50,110 L70,96 L74,126 H26 Z", p) + Fill("M50,110 L70,96 L74,126 H50 Z", pd, .75) + Fill("M30,96 L50,110 L50,114 L29.6,100 Z", pl) + Line("M50,110 V126", td, 1) + shoulder + $"""<g opacity="1">{Flip(shoulder)}</g>""" + Fill("M66,91 C88,88 112,104 110,128 H66 Z", "#05060c", .30) + Fill("M36,78 C36,86 40,96 50,101 C60,96 64,86 64,78 C68,84 69,92 68,98 C62,106 55,109 50,110.4 C45,109 38,106 32,98 C31,92 32,84 36,78 Z", p) + Fill("M64,78 C68,84 69,92 68,98 C62,106 55,109 50,110.4 V101 C60,96 64,86 64,78 Z", pd, .75) + Fill("M36,78 C32,84 31,92 32,98 L36,100.4 C35,94 35,88 37,84 Z", pl) + Line("M36,78 C36,86 40,96 50,101 C60,96 64,86 64,78", t, 1.5) + Line("M32,98 C38,106 45,109 50,110.4 C55,109 62,106 68,98", t, 1);
            }
            case 2: // A cape over the uniform, thrown over one shoulder and held by a clasp.
            {
                string k = f.Lining, kd = Dark(k, .42), kl = Light(k, .14);
                return body + collar + Fill("M32,90 C40,101 56,106 73,100 C66,112 48,120 36,126 L-8,126 C-6,104 12,95 32,90 Z", k) + Fill("M32,90 C24,97 12,106 6,126 H-8 C-6,104 12,95 32,90 Z", kl, .9) + Line("M27,95 C34,107 30,118 20,126 M36,97 C43,108 42,116 34,125 M48,103 C52,109 50,114 45,121", kd, 1.4, .9) + Line("M32,90 C40,101 56,106 73,100", t, 1.4) + Fill("M73,100 C82,103 96,110 104,126 H84 C80,116 76,108 70,102 Z", kd);
            }
            case 3: // A mantle of fur.
            {
                string fur = Mix(f.Lining, "#d8c6a4", .55), fd = Dark(fur, .4), fl = Light(fur, .5); string tufts(string a) => Fill("M37,77 L31,80 L28.6,86 L22,86 L19.6,92 L12,92 L10,99 L3,101 L2,108 L-6,111 V128 H33 L50,110 C42,102 38,90 37,77 Z", a);
                return body + collar + tufts(fur) + Line("M30,86 L33,92 M23,92 L27,98 M34,95 L38,101 M15,99 L20,105 M26,104 L31,109 M7,108 L13,113 M18,111 L24,117 M34,107 L38,113 M10,119 L15,124 M26,118 L30,124", fd, 1.1, .9) + Line("M32,84 L34,88 M24,89 L27,94 M13,96 L17,101 M5,105 L9,110", fl, 1, .9) + Flip(tufts(fd) + Line("M30,86 L33,92 M23,92 L27,98 M34,95 L38,101 M15,99 L20,105 M26,104 L31,109 M7,108 L13,113 M18,111 L24,117 M34,107 L38,113", Dark(fd, .4), 1.1, .9)) + Line("M37,77 C38,90 42,102 50,110 C58,102 62,90 63,77", t, 1);
            }
            case 4: // Evening dress: bare neck and shoulders of cloth, a chain, a sash.
                return Fill("M12,106 C18,98 30,94 38,90 L50,104 L62,90 C70,94 82,98 88,106 L84,126 H16 Z", Dark(f.Skin, .06)) + Fill("M62,90 C70,94 82,98 88,106 L84,126 H56 C62,114 66,102 62,90 Z", Dark(f.Skin, .34), .8) + Fill("M-6,126 C-4,110 4,103 14,101 C22,103 36,111 50,114 C64,111 78,103 86,101 C96,103 104,110 106,126 Z", c) + Fill("M50,114 C64,111 78,103 86,101 C96,103 104,110 106,126 H50 Z", d, .7) + Line("M14,101 C22,103 36,111 50,114 C64,111 78,103 86,101", t, 1.5) + Line("M36,92 C39,101 45,106.4 50,107.4 C55,106.4 61,101 64,92", t, 1.1) + Dot(50, 108.8, 2.4, t) + Dot(50, 108.8, 1.3, lin) + Dot(43.6, 104, .9, Light(t, .4)) + Dot(56.4, 104, .9, Light(t, .4));
            case 5: // A coat with a stand-up collar and a seam in the color of the House, for those who serve.
                return body + Fill("M39,79 C37.6,86 36,91 33,95 L47,107 L50,102 C44.6,96 41.4,88 41,80 Z", l) + Fill("M61,79 C62.4,86 64,91 67,95 L53,107 L50,102 C55.4,96 58.6,88 59,80 Z", d) + Line("M39,79 L41,80 C41.4,88 44.6,96 50,102 C55.4,96 58.6,88 59,80 L61,79", t, 1.2) + Line("M50,102 V126", t, 1.1) + Dot(46.6, 110, 1.2, t) + Dot(46.6, 117.5, 1.2, t);
            case 6: // Work clothes with a broad strap and a patch.
                return body + Fill("M36,87 C40,95 46,99 50,99.6 C54,99 60,95 64,87 L69,92 C64,101 56,107 50,107.6 C44,107 36,101 31,92 Z", l) + Fill("M50,99.6 C54,99 60,95 64,87 L69,92 C64,101 56,107 50,107.6 Z", d, .8) + Fill("M16,98 L25,94.6 L33,126 H22 Z", Dark(lin, .1)) + Fill("M75,94.6 L84,98 L78,126 H67 Z", Dark(lin, .4)) + Line("M20,108 H27 M22,116 H29", t, 1);
            case 7: // A robe that falls in quiet folds.
                return body + Fill("M37,84 C40,96 46,104 53,112 L48,126 H20 C24,112 30,96 37,84 Z", l) + Fill("M63,84 C62,96 56,106 45,120 L42,126 H78 C76,112 70,96 63,84 Z", d) + Line("M37,84 C40,96 46,104 53,112 M63,84 C62,96 56,106 42,126", t, 1.3) + Line("M22,102 C22,112 18,120 16,126 M31,98 C31,110 28,120 27,126 M72,100 C75,110 76,118 76,126", Dark(c, .5), 1, .8);
            default: // Combat gear: dark plates over a tight collar, with straps.
                return body + Fill("M39,74 C38,84 36,90 32,95 C40,103 60,103 68,95 C64,90 62,84 61,74 C56,81 44,81 39,74 Z", Dark(c, .35)) + Line("M37.6,84 C44,90 56,90 62.4,84 M35.6,90 C44,96.4 56,96.4 64.4,90", Dark(c, .65), 1) + Fill("M22,103 L36,100 L48,105 V126 H20 Z", l) + Fill("M78,103 L64,100 L52,105 V126 H80 Z", d) + Line("M22,103 L36,100 L48,105 V126 M78,103 L64,100 L52,105 V126", t, .9) + Fill("M-2,112 C2,102 12,97.6 22,96 L24,110 C16,112 8,116 2,124 Z", lin) + Flip(Fill("M-2,112 C2,102 12,97.6 22,96 L24,110 C16,112 8,116 2,124 Z", Dark(lin, .4)));
        }
    }
}
