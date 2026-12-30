using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The marks of the map as pictures for the manual. They are drawn by the same hands as on the map itself (see MapMarks.cs), so the two can never differ.</summary>
public partial class MapStage
{
    public enum Legend { House, Forts, Seat, Minor, Rebels, Unrest, March, Fight, Orders }
    /// <param name="h">The House whose land it is.</param>
    public static Control Example(Legend sign, HouseId h)
    {
        var l = new Layer { Sheet = true, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps }; l.Paint = l => DrawExample(l, sign, h); return l.Min(140, 112);
    }
    static void DrawExample(Layer l, Legend sign, HouseId h)
    {
        const float s = 1.12f; var at = new Vector2(l.Size.X / 2, sign == Legend.Orders ? 56 : 48); Vector2 P(float x, float y) => at + new Vector2(x, y) * s; Rect2 R(float x, float y, float w, float h) => new(P(x, y), new Vector2(w, h) * s);
        if (sign == Legend.Seat) Wings(l, P, s, 1); int forts = sign == Legend.Forts ? 2 : sign == Legend.Seat ? 1 : 0; if (forts > 0) Wall(l, R, s, forts, 1);
        if (sign == Legend.Rebels) Burst(l, P(0, 1), s, 1, false);
        else
        {
            var mid = P(0, 0); float r = Radius * s; bool minor = sign == Legend.Minor; l.Tri(mid, r, Night.Alpha(.92f), 3.1f * s); l.Tri(mid, r, (sign == Legend.Unrest ? Danger : White).Alpha(minor ? .62f : 1), 1.25f * s); l.Tri(mid, r, minor ? new Color("24262b") : Ui.Of(h));
            if (minor) l.Stamp("minor", P(0, -1.8f), 10.6f * s, White.Alpha(.62f)); else l.Stamp(MapSheet.Crest(h), P(0, -1.7f), 15.2f * s, Ui.Charge(h));
        }
        if (sign == Legend.Orders) { const string n = "+10"; float w = 29 + Width(Ui.CondBold, n, 16); l.Plate(R(-w / 2, -46, w, 22), Ui.Silver, Colors.Transparent, 1); l.Stamp("recruit", P(11.5f - w / 2, -35), 7.8f * s, Ui.Onyx); l.Write(Ui.CondBold, P(22 - w / 2, -29.5f), n, 16, Ui.Onyx, s); }
        if (sign is Legend.March or Legend.Fight) Corners(l, at, s, sign == Legend.Fight ? Danger : White, 1, false);
        void Say(string n, string word, float y) { float w1 = Width(Ui.CondBold, n, 19), w2 = Width(Ui.CondSemi, word, 15), x = -(w1 + w2) / 2; l.Write(Ui.CondBold, P(x, y), n, 19, Colors.White, s); l.Write(Ui.CondSemi, P(x + w1, y), word, 15, White.Alpha(.92f), s); }
        if (sign == Legend.Unrest)
        {
            float w = Width(Ui.CondBold, "Strike", 15) + 12, x = -(w + 7 + 44) / 2, y = 34; l.Box(R(x, y, w, 16), Danger); l.Write(Ui.CondBold, P(x + 6, y + 13), "Strike", 15, Ui.Onyx, s); x += w + 7; l.Box(R(x, y + 6, 44, 4), White.Alpha(.2f)); l.Box(R(x, y + 6, 24, 4), Ui.RebelRed.Lightened(.12f)); l.Box(R(x + 23.2f, y + 4, 1.6f, 8), Colors.White);
        }
        else Say(sign == Legend.Fight ? "?" : sign == Legend.Forts ? "12" : "6", " legions", 47);
    }
}
