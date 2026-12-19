// Final sash assets. One path definition, rendered to every form the repo
// needs: light and dark SVG, light and dark PNG, and a square tile for the
// icon. The mark is two bands crossing once, with horizontal tails.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;

static class Final {
    const double W = 13;
    static readonly string[] PATHS = {
        "M 10 26 L 30 26 C 40 26 44 38 50 50 C 56 62 60 74 70 74 L 90 74",
        "M 10 74 L 30 74 C 40 74 44 62 50 50 C 56 38 60 26 70 26 L 90 26",
    };

    static GraphicsPath Parse(string d, float scale, float dx, float dy) {
        var path = new GraphicsPath();
        var t = d.Replace(",", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        PointF cur = PointF.Empty; int i = 0;
        Func<float> nx = () => float.Parse(t[i++], CultureInfo.InvariantCulture) * scale + dx;
        Func<float> ny = () => float.Parse(t[i++], CultureInfo.InvariantCulture) * scale + dy;
        while (i < t.Length) {
            switch (t[i++]) {
                case "M": cur = new PointF(nx(), ny()); break;
                case "L": { var p = new PointF(nx(), ny()); path.AddLine(cur, p); cur = p; break; }
                case "C": { var c1 = new PointF(nx(), ny()); var c2 = new PointF(nx(), ny());
                            var p = new PointF(nx(), ny());
                            path.AddBezier(cur, c1, c2, p); cur = p; break; }
                default: throw new Exception("bad op");
            }
        }
        return path;
    }

    // inset: how much of the square the mark leaves as margin, 0..1.
    static void Png(string file, int size, Color ink, Color? bg, double inset, bool roundedTile) {
        using (var bmp = new Bitmap(size, size))
        using (var g = Graphics.FromImage(bmp)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            if (bg.HasValue) {
                using (var b = new SolidBrush(bg.Value)) {
                    if (roundedTile) {
                        float r = size * 0.22f;
                        using (var tile = new GraphicsPath()) {
                            tile.AddArc(0, 0, r * 2, r * 2, 180, 90);
                            tile.AddArc(size - r * 2, 0, r * 2, r * 2, 270, 90);
                            tile.AddArc(size - r * 2, size - r * 2, r * 2, r * 2, 0, 90);
                            tile.AddArc(0, size - r * 2, r * 2, r * 2, 90, 90);
                            tile.CloseFigure();
                            g.FillPath(b, tile);
                        }
                    } else g.FillRectangle(b, 0, 0, size, size);
                }
            }
            // The mark spans x 10..90 and y 26..74 in its own 100 grid, so it
            // is centred on the square by hand rather than by its grid.
            float inner = (float)(size * (1 - inset));
            float scale = inner / 80f;                 // 80 wide, edge to edge
            float dx = (size - inner) / 2f - 10 * scale;
            float dy = size / 2f - 50 * scale;
            using (var pen = new Pen(ink, (float)(W * scale))) {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = pen.EndCap = LineCap.Flat;
                foreach (var d in PATHS)
                    using (var p = Parse(d, scale, dx, dy)) g.DrawPath(pen, p);
            }
            bmp.Save(file, ImageFormat.Png);
        }
        Console.WriteLine("  " + Path.GetFileName(file));
    }

    static void Svg(string file, string ink) {
        var sb = new StringBuilder();
        sb.AppendLine("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"4 20 92 60\" width=\"460\" height=\"300\" role=\"img\" aria-label=\"sash\">");
        sb.AppendLine("  <title>sash</title>");
        foreach (var d in PATHS)
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  <path d=\"{0}\" fill=\"none\" stroke=\"{1}\" stroke-width=\"{2}\" stroke-linecap=\"butt\" stroke-linejoin=\"round\"/>", d, ink, W));
        sb.AppendLine("</svg>");
        File.WriteAllText(file, sb.ToString());
        Console.WriteLine("  " + Path.GetFileName(file));
    }

    static void Main(string[] args) {
        string o = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(o);
        Color ink = Color.FromArgb(0x11, 0x11, 0x11);

        Svg(Path.Combine(o, "logo.svg"), "#111111");
        Svg(Path.Combine(o, "logo-dark.svg"), "#FFFFFF");
        Png(Path.Combine(o, "logo.png"), 1200, ink, null, 0.10, false);
        Png(Path.Combine(o, "logo-dark.png"), 1200, Color.White, null, 0.10, false);
        // The icon tile: white on charcoal, so it holds on any taskbar.
        Png(Path.Combine(o, "icon-1024.png"), 1024, Color.White, ink, 0.30, true);
    }
}
