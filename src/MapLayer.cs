using System.Runtime.InteropServices;
using Godot;
using Color = Godot.Color;

namespace RedRising;

public partial class MapStage
{
    /// <summary>
    /// One flat drawing over the map: a single list of triangles, and then the words. Lines and shapes carry their own soft edge, exactly one pixel wide, so they are sharp in every window.
    /// Roads and arrows are ribbons whose dashes and flow are made in a shader, so they only have to be drawn again when the view moves.
    /// </summary>
    sealed partial class Layer : Control
    {
        public Action<Layer>? Paint;
        /// <summary>True for layers of marks, whose triangles take their picture from MapSheet. The others have a shader of their own.</summary>
        public bool Sheet;
        /// <summary>The size of one pixel of the window on the canvas.</summary>
        public static float Pixel = 1;
        readonly List<Vector2> p = [], uv = []; readonly List<Color> c = []; readonly List<int> ix = []; readonly List<Word> words = [];
        readonly record struct Word(Font Font, Vector2 At, float Scale, string Text, int Size, Color Tint, float Dark);
        public override void _Draw()
        {
            p.Clear(); uv.Clear(); c.Clear(); ix.Clear(); words.Clear(); Paint?.Invoke(this);
            if (ix.Count > 0) RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), CollectionsMarshal.AsSpan(ix), CollectionsMarshal.AsSpan(p), CollectionsMarshal.AsSpan(c), CollectionsMarshal.AsSpan(uv), ReadOnlySpan<int>.Empty, ReadOnlySpan<float>.Empty, Sheet ? MapSheet.Picture.GetRid() : default, -1);
            if (words.Count == 0) return; words.Sort((a, b) => a.Font.GetInstanceId().CompareTo(b.Font.GetInstanceId()) is var f && f != 0 ? f : a.Size - b.Size);
            for (int pass = 0; pass < 3; pass++) foreach (var w in words)
            {
                if (pass < 2 && w.Dark <= 0) continue; DrawSetTransform(w.At, 0, new(w.Scale, w.Scale));
                if (pass == 2) DrawString(w.Font, default, w.Text, HorizontalAlignment.Left, -1, w.Size, w.Tint); else DrawStringOutline(w.Font, default, w.Text, HorizontalAlignment.Left, -1, w.Size, pass == 0 ? 11 : 5, Night.Alpha((pass == 0 ? .34f : .80f) * w.Dark * w.Tint.A));
            }
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }

        /// <summary>How much is drawn so far, and a way to make everything since then fainter.</summary>
        public (int Shapes, int Words) Here => (c.Count, words.Count);
        public void Fade((int Shapes, int Words) from, float a) { for (int i = from.Shapes; i < c.Count; i++) c[i] = c[i].Alpha(c[i].A * a); for (int i = from.Words; i < words.Count; i++) words[i] = words[i] with { Tint = words[i].Tint.Alpha(words[i].Tint.A * a), Dark = words[i].Dark * a }; }

        // ------------------------------------------------------------ words

        /// <summary>Writes a word once everything else is drawn. At is the left end of its baseline, and dark the strength of the shadow around it.</summary>
        public void Write(Font f, Vector2 at, string s, int size, Color tint, float scale = 1, float dark = 0)
        {
            if (tint.A < .01f || s == "") return;
            // While nothing moves, letters come in a whole size of their own instead of a stretched one, so they are sharp.
            if (resting && scale != 1) { int real = Math.Max(1, (int)MathF.Round(size * scale)); scale = size * scale / real; size = real; } words.Add(new(f, at, scale, s, size, tint, dark));
        }

        // ------------------------------------------------------------ pictures and shapes from the sheet

        static Vector2? white; static Vector2 White => white ??= MapSheet.At("solid").GetCenter() / MapSheet.Side;
        /// <summary>Draws a soft shape or an icon from the sheet, so that the shape itself has this radius.</summary>
        public void Stamp(string name, Vector2 mid, float radius, Color tint)
        {
            if (tint.A < .004f) return; float k = radius * MapSheet.Bleed; var cell = MapSheet.At(name); int a = p.Count; p.Add(mid + new Vector2(-k, -k)); p.Add(mid + new Vector2(k, -k)); p.Add(mid + new Vector2(k, k)); p.Add(mid + new Vector2(-k, k));
            Vector2 from = cell.Position / MapSheet.Side, to = cell.End / MapSheet.Side; uv.Add(from); uv.Add(new(to.X, from.Y)); uv.Add(to); uv.Add(new(from.X, to.Y)); for (int i = 0; i < 4; i++) c.Add(tint); Two(a, a + 1, a + 2, a + 3);
        }
        void Two(int a, int b, int d, int e) { ix.Add(a); ix.Add(b); ix.Add(d); ix.Add(a); ix.Add(d); ix.Add(e); }
        /// <summary>Fills a shape without dents, whose corners are given clockwise. Grow makes it larger on every side.</summary>
        public void Fill(ReadOnlySpan<Vector2> at, Color tint, float grow = 0)
        {
            if (tint.A < .004f) return; int n = at.Length, first = p.Count; var clear = tint.Alpha(0); float half = Pixel / 2;
            for (int i = 0; i < n; i++)
            {
                Vector2 d0 = (at[i] - at[(i + n - 1) % n]).Normalized(), d1 = (at[(i + 1) % n] - at[i]).Normalized(), n0 = new(d0.Y, -d0.X), n1 = new(d1.Y, -d1.X), m = (n0 + n1).Normalized(); m /= Math.Max(m.Dot(n0), .25f);
                p.Add(at[i] + m * (grow - half)); p.Add(at[i] + m * (grow + half)); uv.Add(White); uv.Add(White); c.Add(tint); c.Add(clear);
            }
            for (int i = 2; i < n; i++) { ix.Add(first); ix.Add(first + i * 2 - 2); ix.Add(first + i * 2); }
            for (int i = 0; i < n; i++) { int a = first + i * 2, b = first + (i + 1) % n * 2; Two(a, a + 1, b + 1, b); }
        }
        public void Box(Rect2 r, Color tint, float grow = 0) => Fill([r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y)], tint, grow);
        /// <summary>A straight line in any direction.</summary>
        public void Bar(Vector2 a, Vector2 b, float wide, Color tint)
        {
            if (wide < Pixel) { tint.A *= wide / Pixel; wide = Pixel; } var d = (b - a).Normalized(); var side = new Vector2(-d.Y, d.X) * (wide / 2); Fill([a - side, b - side, b + side, a + side], tint);
        }
        /// <summary>A triangle that stands on its point, the sign of a House and its land. Mid is its middle, and radius how far the corners are from there.</summary>
        public void Tri(Vector2 mid, float radius, Color tint, float grow = 0) { float w = radius * .8660254f, h = radius / 2; Fill([mid + new Vector2(-w, -h), mid + new Vector2(w, -h), mid + new Vector2(0, radius)], tint, grow); }
        /// <summary>A part of a circle, or all of it.</summary>
        public void Arc(Vector2 mid, float radius, float wide, Color tint, float from = 0, float to = MathF.Tau)
        {
            if (tint.A < .004f) return; if (wide < Pixel) { tint.A *= wide / Pixel; wide = Pixel; } int n = Math.Clamp((int)(MathF.Sqrt(radius) * 7 * (to - from) / MathF.Tau), 4, 160), first = p.Count; var clear = tint.Alpha(0); float half = wide / 2, soft = Pixel / 2;
            for (int i = 0; i <= n; i++)
            {
                var (sin, cos) = MathF.SinCos(from + (to - from) * i / n); var d = new Vector2(cos, sin); p.Add(mid + d * (radius - half - soft)); p.Add(mid + d * (radius - half + soft)); p.Add(mid + d * (radius + half - soft)); p.Add(mid + d * (radius + half + soft));
                for (int k = 0; k < 4; k++) uv.Add(White); c.Add(clear); c.Add(tint); c.Add(tint); c.Add(clear); if (i > 0) for (int k = 0; k < 3; k++) { int a = first + i * 4 - 4 + k; Two(a, a + 1, a + 5, a + 4); }
            }
        }
        /// <summary>A plate with square corners in a thin frame.</summary>
        public void Plate(Rect2 at, Color fill, Color line, float a)
        {
            Box(at, Night.Alpha(.35f * a), 2.5f); Box(at, fill.Alpha(a)); if (line.A <= 0) return; line.A *= a; const float w = 1; Vector2 o = at.Position, e = at.End;
            Box(new(o, new(at.Size.X, w)), line); Box(new(o.X, e.Y - w, at.Size.X, w), line); Box(new(o.X, o.Y + w, w, at.Size.Y - 2 * w), line); Box(new(e.X - w, o.Y + w, w, at.Size.Y - 2 * w), line);
        }

        // ------------------------------------------------------------ ribbons and squares for shaders

        /// <param name="half">Half the width of the ribbon in pixels, including its soft edge.</param>
        /// <param name="kind">What the shader learns about the way along: pixels for dashes, nothing for a plain line, or 0 to 1 for an arrow.</param>
        public void Ribbon(ReadOnlySpan<Vector2> at, ReadOnlySpan<float> alpha, float half, Color tint, Line kind)
        {
            float total = 0; for (int i = 1; i < at.Length; i++) total += at[i].DistanceTo(at[i - 1]); if (total < 2) return; float run = 0; int start = p.Count; if (kind == Line.Arrow) tint.B = total / 2000;
            for (int i = 0; i < at.Length; i++)
            {
                if (i > 0) run += at[i].DistanceTo(at[i - 1]);
                var d = (at[Math.Min(i + 1, at.Length - 1)] - at[Math.Max(i - 1, 0)]).Normalized(); var n = new Vector2(-d.Y, d.X) * half; float u = kind switch { Line.Dashed => run, Line.Plain => -1, _ => run / total }; var k = tint; k.A *= alpha[i];
                p.Add(at[i] + n); p.Add(at[i] - n); uv.Add(new(u, half)); uv.Add(new(u, -half)); c.Add(k); c.Add(k);
                if (i > 0) { int a = start + i * 2 - 2; ix.Add(a); ix.Add(a + 1); ix.Add(a + 2); ix.Add(a + 1); ix.Add(a + 3); ix.Add(a + 2); }
            }
        }
        public void Stroke(Vector2 a, Vector2 b, Color tint, Line kind = Line.Plain) => Ribbon([a, b], [1, 1], 4, tint, kind);
        /// <param name="mark">Added to the UVs, which run from -1 to 1, to tell the shader more about this square.</param>
        public void Quad(Vector2 mid, Vector2 x, Vector2 y, Color tint, Vector2 mark = default)
        {
            int a = p.Count; p.Add(mid - x - y); p.Add(mid + x - y); p.Add(mid + x + y); p.Add(mid - x + y); uv.Add(mark + new Vector2(-1, -1)); uv.Add(mark + new Vector2(1, -1)); uv.Add(mark + new Vector2(1, 1)); uv.Add(mark + new Vector2(-1, 1)); for (int i = 0; i < 4; i++) c.Add(tint); Two(a, a + 1, a + 2, a + 3);
        }
        /// <summary>The same along a curve.</summary>
        public void Strip(ReadOnlySpan<Vector2> at, float half, Color tint, float markX, float markY)
        {
            int start = p.Count; for (int i = 0; i < at.Length; i++)
            {
                var d = (at[Math.Min(i + 1, at.Length - 1)] - at[Math.Max(i - 1, 0)]).Normalized(); var n = new Vector2(-d.Y, d.X) * half; float u = i * 2f / (at.Length - 1) - 1 + markX; p.Add(at[i] + n); p.Add(at[i] - n); uv.Add(new(u, 1 + markY)); uv.Add(new(u, -1 + markY)); c.Add(tint); c.Add(tint);
                if (i > 0) { int a = start + i * 2 - 2; ix.Add(a); ix.Add(a + 1); ix.Add(a + 2); ix.Add(a + 1); ix.Add(a + 3); ix.Add(a + 2); }
            }
        }
    }
    enum Line { Plain, Dashed, Arrow }
}
