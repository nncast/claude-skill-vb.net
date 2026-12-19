// The wordmark: the banded s, then "ash" set beside it, so the mark is the
// first letter rather than an ornament in front of the word.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;

static class Word {
    const double BAND = 13;
    static readonly string[] MARK = {
        "M 60 26 L 30 26 C 18 26 18 50 30 50 L 44 50",
        "M 30 50 L 44 50 C 56 50 56 74 44 74 L 14 74",
    };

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

    // The outline of the mark as drawn, band width included.
    static RectangleF MarkBounds() {
        var all = new GraphicsPath();
        using (var pen = new Pen(Color.Black, (float)BAND)) {
            pen.LineJoin = LineJoin.Round; pen.StartCap = pen.EndCap = LineCap.Flat;
            foreach (var d in MARK) {
                var p = Parse(d, 1, 0, 0);
                p.Widen(pen);
                all.AddPath(p, false);
            }
        }
        return all.GetBounds();
    }

    static GraphicsPath Text(string s, float em) {
        var p = new GraphicsPath();
        p.AddString(s, new FontFamily("Segoe UI"), (int)FontStyle.Bold, em,
                    new PointF(0, 0), StringFormat.GenericTypographic);
        return p;
    }

    // Emits a GraphicsPath as SVG path data.
    static string ToData(GraphicsPath path, float dx, float dy) {
        if (path.PointCount == 0) return "";
        var pts = path.PathPoints; var ty = path.PathTypes;
        var sb = new StringBuilder();
        for (int i = 0; i < pts.Length; ) {
            byte kind = (byte)(ty[i] & 0x07);
            if (kind == 0) { sb.Append("M " + F(pts[i].X + dx) + " " + F(pts[i].Y + dy) + " "); CloseIf(sb, ty[i]); i++; }
            else if (kind == 1) { sb.Append("L " + F(pts[i].X + dx) + " " + F(pts[i].Y + dy) + " "); CloseIf(sb, ty[i]); i++; }
            else { // cubic, three points at a time
                sb.Append("C " + F(pts[i].X + dx) + " " + F(pts[i].Y + dy) + " "
                               + F(pts[i + 1].X + dx) + " " + F(pts[i + 1].Y + dy) + " "
                               + F(pts[i + 2].X + dx) + " " + F(pts[i + 2].Y + dy) + " ");
                CloseIf(sb, ty[i + 2]); i += 3;
            }
        }
        return sb.ToString().Trim();
    }
    static void CloseIf(StringBuilder sb, byte t) { if ((t & 0x80) != 0) sb.Append("Z "); }
    static string F(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

    static void Main(string[] args) {
        string o = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(o);

        float em = 200;
        var ash = Text("ash", em);
        var a = Text("a", em);
        RectangleF ab = a.GetBounds();              // the x-height, measured not guessed
        RectangleF wb = ash.GetBounds();

        RectangleF mb = MarkBounds();
        float scale = ab.Height / mb.Height;        // mark as tall as a lowercase a
        float bandPx = (float)BAND * scale;
        float markW = mb.Width * scale, markH = ab.Height;
        float gap = markH * 0.08f;                  // a letter space, not a word space

        // Lay out with the mark's baseline on the text's baseline.
        float padL = bandPx * 0.5f, padT = bandPx * 0.5f;
        float textTop = wb.Top, textBottom = ab.Bottom;
        float markTop = textBottom - markH;
        float top = Math.Min(textTop, markTop);
        float height = textBottom - top + padT * 2;
        float width = markW + gap + wb.Width + padL * 2;

        float markDx = padL - mb.Left * scale, markDy = (markTop - top + padT) - mb.Top * scale;
        float textDx = padL + markW + gap - wb.Left, textDy = padT - top;

        foreach (var variant in new[] { new { File = "wordmark", Ink = "#111111", C = Color.FromArgb(0x11,0x11,0x11) },
                                        new { File = "wordmark-dark", Ink = "#FFFFFF", C = Color.White } }) {
            // SVG
            var sb = new StringBuilder();
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {0} {1}\" width=\"{0}\" height=\"{1}\" role=\"img\" aria-label=\"sash\">", F(width), F(height)));
            sb.AppendLine("  <title>sash</title>");
            foreach (var d in MARK)
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  <path d=\"{0}\" fill=\"none\" stroke=\"{1}\" stroke-width=\"{2}\" stroke-linecap=\"butt\" stroke-linejoin=\"round\" transform=\"translate({3} {4}) scale({5})\"/>",
                    d, variant.Ink, F((float)BAND), F(markDx), F(markDy), F(scale)));
            sb.AppendLine("  <path d=\"" + ToData(ash, textDx, textDy) + "\" fill=\"" + variant.Ink + "\"/>");
            sb.AppendLine("</svg>");
            File.WriteAllText(Path.Combine(o, variant.File + ".svg"), sb.ToString());

            // PNG at 4x, transparent.
            int W = (int)Math.Ceiling(width * 4), H = (int)Math.Ceiling(height * 4);
            using (var bmp = new Bitmap(W, H))
            using (var g = Graphics.FromImage(bmp)) {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.ScaleTransform(4, 4);
                using (var pen = new Pen(variant.C, bandPx)) {
                    pen.LineJoin = LineJoin.Round; pen.StartCap = pen.EndCap = LineCap.Flat;
                    foreach (var d in MARK)
                        using (var p = Parse(d, scale, markDx, markDy)) g.DrawPath(pen, p);
                }
                using (var br = new SolidBrush(variant.C)) {
                    var t = (GraphicsPath)ash.Clone();
                    var mx = new Matrix(); mx.Translate(textDx, textDy); t.Transform(mx);
                    g.FillPath(br, t);
                }
                bmp.Save(Path.Combine(o, variant.File + ".png"), ImageFormat.Png);
            }
            Console.WriteLine("  " + variant.File + ".svg / .png   " + F(width) + "x" + F(height));
        }
    }
}
