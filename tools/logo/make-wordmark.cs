// The wordmark, drawn rather than set: every letter is the same 13-unit band
// as the mark, so the lockup owes nothing to an installed font and there is
// no question about whose outlines these are.
//
// One grid for all four letters. Centre lines: x-height top at y 26, baseline
// at y 74, so with a 13 band the outer letter runs 19.5 to 80.5.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;

static class Band {
    const float W = 13;

    // Each letter's strokes, drawn from its own x origin.
    static string[] S() {
        return new[] {
            "M 60 26 L 30 26 C 18 26 18 50 30 50 L 44 50",
            "M 30 50 L 44 50 C 56 50 56 74 44 74 L 14 74",
        };
    }
    // A circle with a stem down its right edge: the roundest letter, so it
    // carries the x-height the others are measured against.
    static string[] A() {
        const float cx = 24, cy = 50, r = 24, k = r * 0.5523f;
        return new[] {
            string.Format(CultureInfo.InvariantCulture,
                "M {0} {1} C {2} {3} {4} {5} {6} {7} C {8} {9} {10} {11} {12} {13} " +
                "C {14} {15} {16} {17} {18} {19} C {20} {21} {22} {23} {24} {25}",
                cx + r, cy,  cx + r, cy + k,  cx + k, cy + r,  cx, cy + r,
                             cx - k, cy + r,  cx - r, cy + k,  cx - r, cy,
                             cx - r, cy - k,  cx - k, cy - r,  cx, cy - r,
                             cx + k, cy - r,  cx + r, cy - k,  cx + r, cy),
            "M 48 26 L 48 74",
        };
    }
    // A stem with a shoulder arching off it. The control points put the top
    // of the arch on the x-height line rather than near it.
    static string[] H() {
        return new[] {
            "M 0 6.5 L 0 74",
            "M 0 46 C 0 19.33 34 19.33 34 46 L 34 74",
        };
    }

    static GraphicsPath Parse(string d, float s, float dx, float dy) {
        var p = new GraphicsPath();
        var t = d.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        PointF cur = PointF.Empty; int i = 0;
        Func<float> X = () => float.Parse(t[i++], CultureInfo.InvariantCulture) * s + dx;
        Func<float> Y = () => float.Parse(t[i++], CultureInfo.InvariantCulture) * s + dy;
        while (i < t.Length) {
            switch (t[i++]) {
                case "M": cur = new PointF(X(), Y()); break;
                case "L": { var q = new PointF(X(), Y()); p.AddLine(cur, q); cur = q; break; }
                case "C": { var a = new PointF(X(), Y()); var b = new PointF(X(), Y()); var q = new PointF(X(), Y());
                            p.AddBezier(cur, a, b, q); cur = q; break; }
            }
        }
        return p;
    }

    static RectangleF Bounds(IEnumerable<string> ds) {
        var all = new GraphicsPath();
        using (var pen = new Pen(Color.Black, W)) {
            pen.LineJoin = LineJoin.Round; pen.StartCap = pen.EndCap = LineCap.Flat;
            foreach (var d in ds) { var p = Parse(d, 1, 0, 0); p.Widen(pen); all.AddPath(p, false); }
        }
        return all.GetBounds();
    }

    static void Main(string[] args) {
        string o = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(o);

        var letters = new List<string[]> { S(), A(), S(), H() };
        const float track = 13;                 // space between letters
        const float pad = 6;

        // Place each letter by its own drawn edges, so the spacing is even
        // whatever shape the letter is.
        var placed = new List<string>();
        float pen_ = pad, top = float.MaxValue, bottom = float.MinValue;
        foreach (var letter in letters) {
            RectangleF b = Bounds(letter);
            float dx = pen_ - b.Left;
            foreach (var d in letter) placed.Add(Shift(d, dx));
            pen_ += b.Width + track;
            top = Math.Min(top, b.Top); bottom = Math.Max(bottom, b.Bottom);
        }
        float width = pen_ - track + pad;
        float height = bottom - top + pad * 2;
        float dy = pad - top;

        foreach (var v in new[] { new { F = "wordmark", Ink = "#111111", C = Color.FromArgb(0x11,0x11,0x11) },
                                  new { F = "wordmark-dark", Ink = "#FFFFFF", C = Color.White } }) {
            var sb = new StringBuilder();
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {0} {1}\" width=\"{2}\" height=\"{3}\" role=\"img\" aria-label=\"sash\">",
                N(width), N(height), (int)(width * 3), (int)(height * 3)));
            sb.AppendLine("  <title>sash</title>");
            foreach (var d in placed)
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  <path d=\"{0}\" fill=\"none\" stroke=\"{1}\" stroke-width=\"{2}\" stroke-linecap=\"butt\" stroke-linejoin=\"round\" transform=\"translate(0 {3})\"/>",
                    d, v.Ink, N(W), N(dy)));
            sb.AppendLine("</svg>");
            File.WriteAllText(Path.Combine(o, v.F + ".svg"), sb.ToString());

            int PW = (int)Math.Ceiling(width * 6), PH = (int)Math.Ceiling(height * 6);
            using (var bmp = new Bitmap(PW, PH))
            using (var g = Graphics.FromImage(bmp)) {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var pen = new Pen(v.C, W * 6)) {
                    pen.LineJoin = LineJoin.Round; pen.StartCap = pen.EndCap = LineCap.Flat;
                    foreach (var d in placed)
                        using (var p = Parse(d, 6, 0, dy * 6)) g.DrawPath(pen, p);
                }
                bmp.Save(Path.Combine(o, v.F + ".png"), ImageFormat.Png);
            }
            Console.WriteLine("  " + v.F + "  " + N(width) + "x" + N(height));
        }
    }

    // Shifts a path's x coordinates; every command here is absolute.
    static string Shift(string d, float dx) {
        var t = d.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var sb = new StringBuilder(); int i = 0;
        while (i < t.Length) {
            string op = t[i++];
            int pairs = op == "C" ? 3 : 1;
            sb.Append(op + " ");
            for (int k = 0; k < pairs; k++) {
                float x = float.Parse(t[i++], CultureInfo.InvariantCulture) + dx;
                string y = t[i++];
                sb.Append(N(x) + " " + y + " ");
            }
        }
        return sb.ToString().Trim();
    }
    static string N(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
}
