// Turns a simple SVG into a multi-size Windows .ico, and checks existing ones.
//
//   make-ico app.svg app.ico [-small app-small.svg] [-smallupto 24] [-preview sheet.png]
//   make-ico -check app.ico
//
// A .txt input is pixel art instead: colour lines such as "b = #4169E1", then a
// square grid of those letters, where "." is transparent.
//
// Reads a small part of SVG on purpose: path, rect, circle, ellipse, line,
// polyline, polygon and plain g, with solid fills and strokes. Anything else is
// an error, because an icon drawn with a piece missing is worse than no icon.
// C# 5, so the csc that ships with Windows can build it.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml.Linq;

static class MakeIco {
    static readonly int[] Sizes = { 256, 128, 64, 48, 32, 24, 16 };

    static int Main(string[] args) {
        try {
            if (args.Length == 2 && args[0] == "-check") return Check(args[1]) ? 0 : 1;
            if (args.Length < 2 || args[0].StartsWith("-")) {
                Console.Error.WriteLine("make-ico app.svg app.ico [-small s.svg] [-smallupto 24] [-preview p.png]\nmake-ico -check app.ico");
                return 2;
            }
            string small = null, preview = null; int upTo = 24;
            for (int i = 2; i < args.Length; i += 2) {
                if (i + 1 >= args.Length) throw new Exception(args[i] + " needs a value");
                if (args[i] == "-small") small = args[i + 1];
                else if (args[i] == "-smallupto") upTo = int.Parse(args[i + 1]);
                else if (args[i] == "-preview") preview = args[i + 1];
                else throw new Exception("unknown option " + args[i]);
            }
            var main = Svg.Load(args[0]);
            var tiny = small == null ? main : Svg.Load(small);
            var images = Sizes.Select(n => (n <= upTo ? tiny : main).Render(n)).ToList();
            Write(args[1], images);
            bool ok = Check(args[1]);
            if (preview != null) { Preview(preview, Read(args[1])); Console.WriteLine("preview " + preview); }
            return ok ? 0 : 1;
        } catch (Exception e) {
            Console.Error.WriteLine("error: " + e.Message);
            return 1;
        }
    }

    // ---- .ico ----

    static void Write(string file, List<Bitmap> images) {
        var blobs = images.Select(Dib).ToList();
        using (var w = new BinaryWriter(File.Create(file))) {
            w.Write((short)0); w.Write((short)1); w.Write((short)images.Count);
            int offset = 6 + 16 * images.Count;
            for (int i = 0; i < images.Count; i++) {
                byte side = (byte)(images[i].Width == 256 ? 0 : images[i].Width); // 0 means 256
                w.Write(side); w.Write(side); w.Write((short)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(blobs[i].Length); w.Write(offset);
                offset += blobs[i].Length;
            }
            foreach (var b in blobs) w.Write(b);
        }
    }

    // A bottom-up 32-bit DIB, then a 1-bit mask that is set where nothing is drawn.
    static byte[] Dib(Bitmap bmp) {
        int n = bmp.Width, stride = (n + 31) / 32 * 4;
        byte[] px = Pixels(bmp);
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(40); w.Write(n); w.Write(n * 2);
        w.Write((short)1); w.Write((short)32); w.Write(0);
        w.Write(n * n * 4 + stride * n);
        w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        for (int y = n - 1; y >= 0; y--) w.Write(px, y * n * 4, n * 4);
        for (int y = n - 1; y >= 0; y--) {
            var row = new byte[stride];
            for (int x = 0; x < n; x++)
                if (px[(y * n + x) * 4 + 3] == 0) row[x / 8] |= (byte)(0x80 >> (x % 8));
            w.Write(row);
        }
        return ms.ToArray();
    }

    class Entry { public int Size, Bits; public bool Png; public Bitmap Image; }

    static List<Entry> Read(string file) {
        byte[] d = File.ReadAllBytes(file);
        if (d.Length < 6 || BitConverter.ToInt16(d, 0) != 0 || BitConverter.ToInt16(d, 2) != 1)
            throw new Exception(file + " is not an .ico");
        var list = new List<Entry>();
        for (int i = 0; i < BitConverter.ToInt16(d, 4); i++) {
            int at = 6 + i * 16, off = BitConverter.ToInt32(d, at + 12), len = BitConverter.ToInt32(d, at + 8);
            var e = new Entry { Size = d[at] == 0 ? 256 : d[at], Bits = BitConverter.ToInt16(d, at + 6) };
            if (off < 0 || len < 40 || (long)off + len > d.Length) throw new Exception("entry " + i + " points outside the file");
            e.Png = d[off] == 0x89 && d[off + 1] == 'P';
            if (e.Png) {
                using (var ms = new MemoryStream(d, off, len)) using (var b = new Bitmap(ms)) e.Image = new Bitmap(b);
            } else if (e.Bits == 32) {
                int n = e.Size; var px = new byte[n * n * 4];
                if (len < 40 + px.Length) throw new Exception("entry " + i + " is cut short");
                for (int y = 0; y < n; y++) Array.Copy(d, off + 40 + (n - 1 - y) * n * 4, px, y * n * 4, n * 4);
                e.Image = FromPixels(px, n);
            }
            list.Add(e);
        }
        return list;
    }

    static bool Check(string file) {
        bool ok = true;
        var entries = Read(file);
        foreach (var e in entries) {
            string note = e.Png ? "PNG" : "DIB";
            if (e.Image != null) {
                byte[] px = Pixels(e.Image); int drawn = 0;
                for (int i = 3; i < px.Length; i += 4) if (px[i] > 0) drawn++;
                note += ", " + (100 * drawn / (px.Length / 4)) + "% covered";
                if (drawn == 0) { note += "  EMPTY"; ok = false; }
            }
            if (e.Png && e.Size < 256) { note += "  use a DIB below 256"; ok = false; }
            if (e.Bits != 32) { note += "  not 32-bit"; ok = false; }
            Console.WriteLine("{0,4} px  {1}", e.Size, note);
        }
        var missing = Sizes.Where(n => entries.All(e => e.Size != n)).ToList();
        if (missing.Count > 0) { Console.WriteLine("missing: " + string.Join(", ", missing)); ok = false; }
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + file);
        return ok;
    }

    // Every size at 1:1 on light and dark, then the small ones enlarged with hard pixels.
    static void Preview(string file, List<Entry> entries) {
        int width = entries.Sum(e => e.Size + 16) + 16, zoomTop = 2 * 288;
        using (var sheet = new Bitmap(width, zoomTop + 288))
        using (var g = Graphics.FromImage(sheet)) {
            g.Clear(Color.White);
            using (var light = new SolidBrush(Color.FromArgb(0xF3, 0xF3, 0xF3)))
            using (var dark = new SolidBrush(Color.FromArgb(0x20, 0x20, 0x20))) {
                g.FillRectangle(light, 0, 0, width, 288);
                g.FillRectangle(dark, 0, 288, width, 288);
            }
            for (int row = 0; row < 2; row++) {
                int x = 16;
                foreach (var e in entries) { g.DrawImage(e.Image, x, row * 288 + 272 - e.Size, e.Size, e.Size); x += e.Size + 16; }
            }
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            int left = 16;
            foreach (var e in entries.Where(e => e.Size <= 32).OrderBy(e => e.Size)) {
                int zoom = 192 / e.Size * e.Size;
                g.DrawImage(e.Image, left, zoomTop + 48, zoom, zoom); left += zoom + 24;
            }
            sheet.Save(file, ImageFormat.Png);
        }
    }

    // ---- pixels, as BGRA rows from the top ----

    public static byte[] Pixels(Bitmap b) {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var px = new byte[b.Width * b.Height * 4];
        Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d);
        return px;
    }

    public static Bitmap FromPixels(byte[] px, int n) {
        var b = new Bitmap(n, n, PixelFormat.Format32bppArgb);
        var d = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d);
        return b;
    }
}

class Shape { public GraphicsPath Path; public Color? Fill, Stroke; public float Width; public LineCap Cap; public LineJoin Join; }

class Svg {
    float x0, y0, side;
    bool pixels;
    readonly List<Shape> shapes = new List<Shape>();

    static readonly string[] Paint = { "fill", "stroke", "stroke-width", "stroke-linecap", "stroke-linejoin", "fill-rule" };
    static readonly Dictionary<string, string[]> Geometry = new Dictionary<string, string[]> {
        { "g", new string[0] }, { "path", new[] { "d" } }, { "rect", new[] { "x", "y", "width", "height", "rx", "ry" } },
        { "circle", new[] { "cx", "cy", "r" } }, { "ellipse", new[] { "cx", "cy", "rx", "ry" } },
        { "line", new[] { "x1", "y1", "x2", "y2" } }, { "polyline", new[] { "points" } }, { "polygon", new[] { "points" } } };

    static Svg LoadPixels(string file) {
        var colours = new Dictionary<char, Color>(); var rows = new List<string>();
        foreach (var raw in File.ReadAllLines(file)) {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("//")) continue;
            if (line.Contains("=")) {
                string key = line.Substring(0, line.IndexOf('=')).Trim();
                if (key.Length != 1 || key == ".") throw new Exception("bad colour line: " + line);
                var c = Colour(line.Substring(line.IndexOf('=') + 1).Trim());
                if (c.HasValue) colours[key[0]] = c.Value;
            } else rows.Add(line);
        }
        if (rows.Count == 0) throw new Exception(file + " has no grid");
        var svg = new Svg { side = rows.Count, pixels = true };
        for (int y = 0; y < rows.Count; y++) {
            if (rows[y].Length != rows.Count) throw new Exception("row " + (y + 1) + " is " + rows[y].Length + " wide, but there are " + rows.Count + " rows");
            for (int x = 0; x < rows.Count; x++) {
                char k = rows[y][x];
                if (k == '.') continue;
                if (!colours.ContainsKey(k)) throw new Exception("row " + (y + 1) + " uses " + k + ", which has no colour line");
                var p = new GraphicsPath(); p.AddRectangle(new RectangleF(x, y, 1, 1));
                svg.shapes.Add(new Shape { Path = p, Fill = colours[k] });
            }
        }
        return svg;
    }

    public static Svg Load(string file) {
        if (file.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) return LoadPixels(file);
        var root = XDocument.Load(file).Root;
        if (root.Name.LocalName != "svg") throw new Exception(file + " is not an SVG");
        string box = (string)root.Attribute("viewBox");
        if (box == null) throw new Exception(file + " needs a viewBox");
        var v = box.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(F).ToArray();
        if (v.Length != 4 || v[2] <= 0 || v[2] != v[3]) throw new Exception(file + " needs a square viewBox");
        var svg = new Svg { x0 = v[0], y0 = v[1], side = v[2] };
        var style = new Dictionary<string, string> { { "fill", "black" }, { "stroke", "none" }, { "stroke-width", "1" },
            { "stroke-linecap", "butt" }, { "stroke-linejoin", "miter" }, { "fill-rule", "nonzero" } };
        svg.Walk(root, Merge(root, style));
        if (svg.shapes.Count == 0) throw new Exception(file + " draws nothing");
        return svg;
    }

    static Dictionary<string, string> Merge(XElement e, Dictionary<string, string> from) {
        var s = new Dictionary<string, string>(from);
        foreach (var k in Paint) { var a = e.Attribute(k); if (a != null) s[k] = a.Value.Trim(); }
        return s;
    }

    void Walk(XElement parent, Dictionary<string, string> inherited) {
        foreach (var e in parent.Elements()) {
            string kind = e.Name.LocalName;
            if (kind == "title" || kind == "desc") continue;
            if (!Geometry.ContainsKey(kind)) throw new Exception("<" + kind + "> is not supported");
            foreach (var a in e.Attributes())
                if (!a.IsNamespaceDeclaration && a.Name.LocalName != "id" && !Paint.Contains(a.Name.LocalName) && !Geometry[kind].Contains(a.Name.LocalName))
                    throw new Exception("<" + kind + "> attribute " + a.Name.LocalName + " is not supported");
            var s = Merge(e, inherited);
            if (kind == "g") { Walk(e, s); continue; }
            var path = Outline(kind, e);
            path.FillMode = s["fill-rule"] == "evenodd" ? FillMode.Alternate : FillMode.Winding;
            shapes.Add(new Shape { Path = path, Fill = kind == "line" ? null : Colour(s["fill"]), Stroke = Colour(s["stroke"]), Width = F(s["stroke-width"]),
                Cap = s["stroke-linecap"] == "round" ? LineCap.Round : s["stroke-linecap"] == "square" ? LineCap.Square : LineCap.Flat,
                Join = s["stroke-linejoin"] == "round" ? LineJoin.Round : s["stroke-linejoin"] == "bevel" ? LineJoin.Bevel : LineJoin.Miter });
        }
    }

    static Color? Colour(string s) {
        if (s == "none") return null;
        try { return ColorTranslator.FromHtml(s); } catch (Exception) { throw new Exception("colour " + s + " is not supported"); }
    }

    static float F(string s) {
        float f;
        if (!float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f)) throw new Exception("bad number " + s);
        return f;
    }

    static GraphicsPath Outline(string kind, XElement e) {
        Func<string, float> n = k => e.Attribute(k) == null ? 0 : F(e.Attribute(k).Value);
        var p = new GraphicsPath();
        if (kind == "path") return PathReader.Read((string)e.Attribute("d") ?? "");
        if (kind == "circle") p.AddEllipse(n("cx") - n("r"), n("cy") - n("r"), n("r") * 2, n("r") * 2);
        else if (kind == "ellipse") p.AddEllipse(n("cx") - n("rx"), n("cy") - n("ry"), n("rx") * 2, n("ry") * 2);
        else if (kind == "line") p.AddLine(n("x1"), n("y1"), n("x2"), n("y2"));
        else if (kind == "rect") {
            float x = n("x"), y = n("y"), w = n("width"), h = n("height");
            float rx = e.Attribute("rx") != null ? n("rx") : n("ry"), ry = e.Attribute("ry") != null ? n("ry") : rx;
            rx = Math.Min(rx, w / 2); ry = Math.Min(ry, h / 2);
            if (rx <= 0 || ry <= 0) p.AddRectangle(new RectangleF(x, y, w, h));
            else {
                p.AddArc(x, y, rx * 2, ry * 2, 180, 90); p.AddArc(x + w - rx * 2, y, rx * 2, ry * 2, 270, 90);
                p.AddArc(x + w - rx * 2, y + h - ry * 2, rx * 2, ry * 2, 0, 90); p.AddArc(x, y + h - ry * 2, rx * 2, ry * 2, 90, 90);
                p.CloseFigure();
            }
        } else {
            var v = ((string)e.Attribute("points") ?? "").Split(new[] { ' ', ',', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Select(F).ToArray();
            if (v.Length < 4 || v.Length % 2 != 0) throw new Exception("<" + kind + "> has bad points");
            p.AddLines(Enumerable.Range(0, v.Length / 2).Select(i => new PointF(v[i * 2], v[i * 2 + 1])).ToArray());
            if (kind == "polygon") p.CloseFigure();
        }
        return p;
    }

    // Drawn several times too large, then averaged down with alpha weighting, so
    // edges are smooth and transparent pixels do not leave a dark fringe.
    public Bitmap Render(int n) {
        int k = n >= 128 ? 4 : 8, big = n * k;
        byte[] src;
        using (var b = new Bitmap(big, big, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(b)) {
            g.SmoothingMode = pixels ? SmoothingMode.None : SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.ScaleTransform(big / side, big / side); g.TranslateTransform(-x0, -y0);
            foreach (var s in shapes) {
                if (s.Fill.HasValue) using (var br = new SolidBrush(s.Fill.Value)) g.FillPath(br, s.Path);
                if (s.Stroke.HasValue && s.Width > 0)
                    using (var pen = new Pen(s.Stroke.Value, s.Width) { StartCap = s.Cap, EndCap = s.Cap, LineJoin = s.Join, MiterLimit = 4 }) g.DrawPath(pen, s.Path);
            }
            g.Flush(); src = MakeIco.Pixels(b);
        }
        var dst = new byte[n * n * 4];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) {
            long a = 0; var c = new long[3];
            for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) {
                int at = ((y * k + j) * big + x * k + i) * 4, al = src[at + 3];
                a += al; for (int q = 0; q < 3; q++) c[q] += src[at + q] * al;
            }
            int o = (y * n + x) * 4;
            if (a > 0) for (int q = 0; q < 3; q++) dst[o + q] = (byte)((c[q] + a / 2) / a);
            dst[o + 3] = (byte)((a + k * k / 2) / (k * k));
        }
        return MakeIco.FromPixels(dst, n);
    }
}

class PathReader {
    readonly string s; int i;
    PathReader(string d) { s = d; }

    void Skip() { while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == ',')) i++; }

    float Num() {
        Skip(); int from = i; bool dot = false;
        if (i < s.Length && (s[i] == '-' || s[i] == '+')) i++;
        while (i < s.Length && (char.IsDigit(s[i]) || (s[i] == '.' && !dot))) { if (s[i] == '.') dot = true; i++; }
        if (i < s.Length && (s[i] == 'e' || s[i] == 'E')) { i++; if (i < s.Length && (s[i] == '-' || s[i] == '+')) i++; while (i < s.Length && char.IsDigit(s[i])) i++; }
        float f;
        if (!float.TryParse(s.Substring(from, i - from), NumberStyles.Float, CultureInfo.InvariantCulture, out f)) throw new Exception("bad path data at " + from + ": " + s);
        return f;
    }

    // Arc flags may be packed together, as in "a1 1 0 01.5.5", so read one character.
    bool Flag() { Skip(); if (i >= s.Length || (s[i] != '0' && s[i] != '1')) throw new Exception("bad arc flag at " + i); return s[i++] == '1'; }

    public static GraphicsPath Read(string d) { return new PathReader(d).Run(); }

    GraphicsPath Run() {
        var p = new GraphicsPath(); PointF cur = PointF.Empty, start = cur, ctrl = cur; char op = '\0', last = '\0';
        for (Skip(); i < s.Length; Skip()) {
            if (char.IsLetter(s[i])) op = s[i++];
            else if (op == '\0' || op == 'Z' || op == 'z') throw new Exception("bad path data at " + i + ": " + s);
            bool rel = char.IsLower(op); char o = char.ToUpperInvariant(op);
            PointF b = cur;
            Func<PointF> pt = () => { float x = Num(), y = Num(); return rel ? new PointF(b.X + x, b.Y + y) : new PointF(x, y); };
            PointF mirror = new PointF(2 * cur.X - ctrl.X, 2 * cur.Y - ctrl.Y), c1, c2, to;
            switch (o) {
                case 'M': cur = start = pt(); p.StartFigure(); op = rel ? 'l' : 'L'; break;
                case 'L': to = pt(); p.AddLine(cur, to); cur = to; break;
                case 'H': to = new PointF(Num() + (rel ? cur.X : 0), cur.Y); p.AddLine(cur, to); cur = to; break;
                case 'V': to = new PointF(cur.X, Num() + (rel ? cur.Y : 0)); p.AddLine(cur, to); cur = to; break;
                case 'C': c1 = pt(); c2 = pt(); to = pt(); p.AddBezier(cur, c1, c2, to); ctrl = c2; cur = to; break;
                case 'S': c1 = last == 'C' || last == 'S' ? mirror : cur; c2 = pt(); to = pt(); p.AddBezier(cur, c1, c2, to); ctrl = c2; cur = to; break;
                case 'Q': c1 = pt(); to = pt(); Quad(p, cur, c1, to); ctrl = c1; cur = to; break;
                case 'T': c1 = last == 'Q' || last == 'T' ? mirror : cur; to = pt(); Quad(p, cur, c1, to); ctrl = c1; cur = to; break;
                case 'A': { float rx = Num(), ry = Num(), rot = Num(); bool large = Flag(), sweep = Flag(); to = pt(); Arc(p, cur, rx, ry, rot, large, sweep, to); cur = to; break; }
                case 'Z': p.CloseFigure(); p.StartFigure(); cur = start; break;
                default: throw new Exception("path command " + op + " is not supported");
            }
            last = o;
        }
        return p;
    }

    static void Quad(GraphicsPath p, PointF a, PointF c, PointF b) {
        p.AddBezier(a, new PointF(a.X + (c.X - a.X) * 2 / 3, a.Y + (c.Y - a.Y) * 2 / 3), new PointF(b.X + (c.X - b.X) * 2 / 3, b.Y + (c.Y - b.Y) * 2 / 3), b);
    }

    // SVG 1.1 appendix F.6: endpoints to centre, then one bezier per quarter turn at most.
    static void Arc(GraphicsPath p, PointF a, double rx, double ry, double rot, bool large, bool sweep, PointF b) {
        if (a == b) return;
        rx = Math.Abs(rx); ry = Math.Abs(ry);
        if (rx == 0 || ry == 0) { p.AddLine(a, b); return; }
        double f = rot * Math.PI / 180, cos = Math.Cos(f), sin = Math.Sin(f), hx = (a.X - b.X) / 2.0, hy = (a.Y - b.Y) / 2.0;
        double x = cos * hx + sin * hy, y = -sin * hx + cos * hy, l = x * x / (rx * rx) + y * y / (ry * ry);
        if (l > 1) { rx *= Math.Sqrt(l); ry *= Math.Sqrt(l); }
        double den = rx * rx * y * y + ry * ry * x * x;
        double q = Math.Sqrt(Math.Max(0, (rx * rx * ry * ry - den) / den)) * (large == sweep ? -1 : 1);
        double cx = q * rx * y / ry, cy = -q * ry * x / rx;
        double mx = cos * cx - sin * cy + (a.X + b.X) / 2.0, my = sin * cx + cos * cy + (a.Y + b.Y) / 2.0;
        double t0 = Math.Atan2((y - cy) / ry, (x - cx) / rx), dt = Math.Atan2((-y - cy) / ry, (-x - cx) / rx) - t0;
        if (sweep && dt < 0) dt += 2 * Math.PI; else if (!sweep && dt > 0) dt -= 2 * Math.PI;
        int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(dt) / (Math.PI / 2) - 1e-6));
        double st = dt / n, h = 4.0 / 3 * Math.Tan(st / 4);
        Func<double, double, PointF> at = (u, v) => new PointF((float)(mx + rx * u * cos - ry * v * sin), (float)(my + rx * u * sin + ry * v * cos));
        for (int k = 0; k < n; k++, t0 += st) {
            double t1 = t0 + st, c0 = Math.Cos(t0), s0 = Math.Sin(t0), c1 = Math.Cos(t1), s1 = Math.Sin(t1);
            p.AddBezier(k == 0 ? a : at(c0, s0), at(c0 - h * s0, s0 + h * c0), at(c1 + h * s1, s1 - h * c1), k == n - 1 ? b : at(c1, s1));
        }
    }
}
