using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>A small picture made by the game itself: red, green, blue and alpha for each pixel, rows from the bottom up.</summary>
    public sealed class Picture
    {
        public readonly int W, H; public readonly byte[] Px; public Picture(int w, int h) { W = w; H = h; Px = new byte[w * h * 4]; }
        /// <summary>Lays a colour over the pixel (y counted from the top).</summary>
        internal void Over(int x, int y, double r, double g, double b, double a)
        {
            if (a <= 0) return; if (a > 1) a = 1; int i = ((H - 1 - y) * W + x) * 4; double under = Px[i + 3] / 255.0, all = a + under * (1 - a);
            void Mix(int k, double v) { Px[i + k] = (byte)Math.Round((v * a + Px[i + k] * under * (1 - a)) / all); } Mix(0, r); Mix(1, g); Mix(2, b); Px[i + 3] = (byte)Math.Round(all * 255);
        }
        internal void Over(int x, int y, int rgb, double a) => Over(x, y, rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255, a);
        /// <summary>Clear pixels take the colour of what is beside them, so that no dark rim shows when the picture is drawn larger or smaller.</summary>
        internal Picture Bleed()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var was = (byte[])Px.Clone(); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    {
                        int i = (y * W + x) * 4; if (was[i + 3] > 0 || (was[i] | was[i + 1] | was[i + 2]) != 0) continue; int r = 0, g = 0, b = 0, n = 0;
                        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; int j = (Y * W + X) * 4; if ((was[j] | was[j + 1] | was[j + 2] | was[j + 3]) == 0) continue; r += was[j]; g += was[j + 1]; b += was[j + 2]; n++; }
                        if (n > 0) { Px[i] = (byte)(r / n); Px[i + 1] = (byte)(g / n); Px[i + 2] = (byte)(b / n); }
                    }
            }
            return this;
        }
    }

    /// <summary>Paints the plates that buttons, cards and windows are made of, and the icons on them, for any size of screen: nothing is kept as a file.</summary>
    public static class Paintbox
    {
        public const int Navy = 0x16264a;

        /// <summary>A plate with a dark edge, a lip along its foot and light running down its face. All lengths in pixels.</summary>
        public sealed class Plate
        {
            public double Round = 14, Edge = 2, Lip = 4, Ring; public int Top = 0xffffff, Bottom = 0xe8eef8, Foot = 0xb9c6de, EdgeRgb = Navy, RingRgb = 0xffc93c; public double Shine = .35, Clear = 1; public bool Down, Hollow; // hollow: the edge alone
            /// <summary>How many pixels at each side keep their shape when it is stretched.</summary>
            public int Side => (int)Math.Ceiling(Ring + Edge + Round) + 1; public int Above => Side; public int Below => Side + (int)Math.Ceiling(Lip);
        }
        static double Box(double x, double y, double w, double h, double r) { double qx = Math.Abs(x - w / 2) - w / 2 + r, qy = Math.Abs(y - h / 2) - h / 2 + r; return Math.Sqrt(Math.Max(qx, 0) * Math.Max(qx, 0) + Math.Max(qy, 0) * Math.Max(qy, 0)) + Math.Min(Math.Max(qx, qy), 0) - r; }
        static double In(double d) => Math.Max(0, Math.Min(1, .5 - d));

        public static Picture Paint(Plate p)
        {
            int w = p.Side * 2 + 4, h = p.Above + p.Below + (int)Math.Max(24, p.Round * 2); var o = new Picture(w, h); double sink = p.Down ? p.Lip * .75 : 0, e = p.Ring + p.Edge, bw = w - 2 * e, bh = h - 2 * e - sink, lip = p.Lip - sink;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    double X = x + .5, Y = y + .5 - sink; if (p.Ring > 0) o.Over(x, y, p.RingRgb, In(Box(X, Y, w, h - sink, p.Round + e)) * p.Clear); if (p.Edge > 0) o.Over(x, y, p.EdgeRgb, In(Box(X - p.Ring, Y - p.Ring, w - 2 * p.Ring, h - sink - 2 * p.Ring, p.Round + p.Edge)) * p.Clear);
                    double body = In(Box(X - e, Y - e, bw, bh, p.Round)); if (body <= 0) continue; if (p.Hollow) { int at = ((h - 1 - y) * w + x) * 4 + 3; o.Px[at] = (byte)Math.Round(o.Px[at] * (1 - body)); continue; } o.Over(x, y, p.Foot, body * p.Clear); double fh = bh - lip, face = In(Box(X - e, Y - e, bw, fh, p.Round)), t = Math.Max(0, Math.Min(1, (Y - e) / fh));
                    int rgb = Look.Mix(p.Top, p.Bottom, t); o.Over(x, y, rgb, face * p.Clear); double rim = Math.Max(1, p.Round * .11); // the light that catches the upper edge
                    if (p.Shine > 0) { double inner = Box(X - e - rim, Y - e - rim * 1.6, bw - 2 * rim, fh - rim * 1.6, Math.Max(1, p.Round - rim)); o.Over(x, y, 0xffffff, face * (1 - In(inner)) * p.Shine * p.Clear * Math.Max(0, 1 - t * 1.6)); }
                }
            return o.Bleed();
        }

        /* ---- icons, drawn in a square of 24 by 24 ---- */
        sealed class Mark
        {
            readonly Picture o; readonly double k; public Mark(int size) { o = new Picture(size, size); k = size / 24.0; } public Picture Done => o.Bleed();
            void Fill(Func<double, double, double> d, int rgb, double a = 1, double grow = 0) { for (int y = 0; y < o.H; y++) for (int x = 0; x < o.W; x++) { double c = In((d((x + .5) / k, (y + .5) / k) - grow) * k); if (c > 0) o.Over(x, y, rgb, c * a); } }
            static double Seg(double x, double y, double ax, double ay, double bx, double by) { double dx = bx - ax, dy = by - ay, t = Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / Math.Max(1e-9, dx * dx + dy * dy))), px = ax + dx * t - x, py = ay + dy * t - y; return Math.Sqrt(px * px + py * py); }
            static double Poly(double x, double y, double[] p) { double d = 1e9; bool inside = false; int n = p.Length / 2; for (int i = 0, j = n - 1; i < n; j = i++) { double ax = p[i * 2], ay = p[i * 2 + 1], bx = p[j * 2], by = p[j * 2 + 1]; d = Math.Min(d, Seg(x, y, ax, ay, bx, by)); if (ay > y != by > y && x < (bx - ax) * (y - ay) / (by - ay) + ax) inside = !inside; } return inside ? -d : d; }
            /// <summary>A shape with a dark edge of the given width round it (0: none).</summary>
            Mark Put(Func<double, double, double> d, int rgb, double edge) { if (edge > 0) Fill(d, Navy, 1, edge); Fill(d, rgb); return this; }
            public Mark Shape(int rgb, double edge, double soft, params double[] p) => Put((x, y) => Poly(x, y, p) - soft, rgb, edge);
            public Mark Disc(int rgb, double edge, double cx, double cy, double r) => Put((x, y) => Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r, rgb, edge);
            public Mark Loop(int rgb, double edge, double cx, double cy, double r, double w, double from = 0, double to = 360) => Put((x, y) =>
            {
                double a = Math.Atan2(x - cx, cy - y) * 180 / Math.PI; while (a < from) a += 360; double r1 = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); if (a <= to) return Math.Abs(r1 - r) - w / 2; double End(double q) { q *= Math.PI / 180; double ex = cx + Math.Sin(q) * r - x, ey = cy - Math.Cos(q) * r - y; return Math.Sqrt(ex * ex + ey * ey); } return Math.Min(End(from), End(to)) - w / 2;
            }, rgb, edge);
            public Mark Line(int rgb, double edge, double w, params double[] p) => Put((x, y) => { double d = 1e9; for (int i = 0; i + 3 < p.Length; i += 2) d = Math.Min(d, Seg(x, y, p[i], p[i + 1], p[i + 2], p[i + 3])); return d - w / 2; }, rgb, edge);
            public Mark Tile(int rgb, double edge, double x0, double y0, double w, double h, double r) => Put((x, y) => Box(x - x0, y - y0, w, h, r), rgb, edge);
        }
        static double[] Star(double cx, double cy, double r, double inner, int n = 5, double turn = 0) { var p = new double[n * 4]; for (int i = 0; i < n * 2; i++) { double a = turn + i * Math.PI / n, q = i % 2 == 0 ? r : r * inner; p[i * 2] = cx + Math.Sin(a) * q; p[i * 2 + 1] = cy - Math.Cos(a) * q; } return p; }

        public static readonly string[] Icons = { "star", "nostar", "coin", "back", "erase", "flag", "undo", "bin", "swords", "lock", "book", "medal", "bag", "spark", "gift", "white", "slow", "fast", "fastest", "snail", "pause", "camera", "eye", "sun", "flame", "crown", "swap", "map", "film", "gear", "sound", "note", "buzz", "leaf", "speech", "shade", "dial", "check", "heart", "next", "list", "again", "hand", "finger", "ring", "dot", "pip" };

        /// <summary>One of Icons, so many pixels wide and high.</summary>
        public static Picture Icon(string name, int size)
        {
            const int white = 0xffffff, gold = 0xffc93c, red = 0xe8505b, blue = 0x4a86ea, green = 0x4cb84f, steel = 0xe6edf7, wood = 0x9a6a3c; const double e = 1.35; var m = new Mark(size);
            switch (name)
            {
                case "star": m.Shape(gold, e, .9, Star(12, 12.9, 8.6, .5)); m.Shape(0xffe48a, 0, .3, Star(12, 12.4, 5.6, .5)); break;
                case "nostar": m.Shape(0x2c4170, e, .9, Star(12, 12.9, 8.6, .5)); break;
                case "coin": m.Disc(0xf2a81d, e, 12, 12, 9.4); m.Disc(0xffd454, 0, 12, 11.4, 7.9); m.Disc(0xf2b02a, 0, 12, 11.8, 5.6); m.Disc(0xffe48a, 0, 11.6, 11.2, 4.7); break;
                case "back": m.Line(white, 0, 3.4, 14.6, 5.4, 8, 12, 14.6, 18.6); break;
                case "next": m.Line(white, 0, 3.4, 9.4, 5.4, 16, 12, 9.4, 18.6); break;
                case "erase": m.Shape(0xff8fa8, e, 1, 3.6, 14.6, 10.8, 7.4, 16.2, 12.8, 9, 20, 6.4, 20); m.Shape(steel, e, 1, 12.4, 5.8, 15.2, 3.4, 20.8, 9, 17.6, 11.6); m.Line(Navy, 0, 1.6, 11, 21.6, 21, 21.6); break;
                case "flag": m.Line(wood, e, 1.9, 6, 3.4, 6, 21.4); m.Shape(red, e, .7, 7.4, 4.2, 19.4, 5.6, 15.8, 9, 19.4, 13, 7.4, 13.4); break;
                case "white": m.Line(wood, e, 1.9, 6, 3.4, 6, 21.4); m.Shape(white, e, .7, 7.4, 4.2, 19.4, 5.6, 15.8, 9, 19.4, 13, 7.4, 13.4); break;
                case "undo": m.Loop(Navy, 0, 12.6, 13, 6.6, 2.8, 290, 520); m.Shape(Navy, 0, .8, 2.8, 9.4, 9.8, 5, 10.2, 12.4); break;
                case "again": m.Loop(white, 0, 12, 12.6, 6.6, 2.8, 50, 330); m.Shape(white, 0, .8, 11.8, 2.8, 18.6, 5.8, 12.6, 10.4); break;
                case "bin": m.Shape(steel, e, .8, 6, 8.4, 18, 8.4, 16.8, 20.4, 7.2, 20.4); m.Tile(steel, e, 4, 4.8, 16, 2.6, 1.2); m.Tile(steel, e, 9.6, 2.8, 4.8, 1.6, .8); m.Line(Navy, 0, 1.5, 10, 11.4, 10.3, 17.6); m.Line(Navy, 0, 1.5, 14, 11.4, 13.7, 17.6); break;
                case "swords":
                    foreach (int s in new[] { 1, -1 }) { double X(double x) => 12 + s * (x - 12); m.Shape(steel, e, .3, X(3.4), 3, X(6.6), 3.6, X(16.6), 13.8, X(14), 16.4, X(3.8), 6.4); m.Line(gold, e, 2.2, X(12.4), 18, X(18), 12.4); m.Line(wood, e, 2.4, X(16.4), 16.4, X(20), 20); }
                    break;
                case "lock": m.Loop(steel, e, 12, 9, 4.2, 2.4, 270, 450); m.Line(steel, 0, 2.4, 7.8, 9, 7.8, 12); m.Line(steel, 0, 2.4, 16.2, 9, 16.2, 12); m.Tile(gold, e, 5, 10.4, 14, 10.4, 2.6); m.Disc(Navy, 0, 12, 14.4, 1.7); m.Line(Navy, 0, 1.7, 12, 14.6, 12, 17.6); break;
                case "book": m.Shape(blue, e, .9, 3, 5.4, 11, 5.4, 12, 6.4, 13, 5.4, 21, 5.4, 21, 19.6, 3, 19.6); m.Shape(white, 0, .5, 4.8, 4.8, 10.4, 5, 11.5, 6.4, 11.5, 17.8, 4.8, 17); m.Shape(white, 0, .5, 19.2, 4.8, 13.6, 5, 12.5, 6.4, 12.5, 17.8, 19.2, 17); foreach (double y in new[] { 8.4, 11.2, 14 }) { m.Line(0xa8b6d4, 0, 1.2, 6.4, y, 9.8, y + .3); m.Line(0xa8b6d4, 0, 1.2, 14.2, y + .3, 17.6, y); } break;
                case "medal": m.Shape(red, e, .4, 5, 2.6, 10, 2.6, 13.4, 10, 9, 12); m.Shape(blue, e, .4, 19, 2.6, 14, 2.6, 10.6, 10, 15, 12); m.Disc(gold, e, 12, 15.2, 6); m.Shape(white, 0, .3, Star(12, 15.5, 3.6, .48)); break;
                case "bag": m.Loop(gold, e, 12, 8.4, 3.8, 1.9, 270, 450); m.Shape(gold, e, 1.2, 5, 8.6, 19, 8.6, 19.8, 20, 4.2, 20); m.Disc(Navy, 0, 9, 11.4, 1); m.Disc(Navy, 0, 15, 11.4, 1); m.Loop(Navy, 0, 12, 12.4, 3, 1.4, 90, 270); break;
                case "spark": m.Shape(gold, e, .4, Star(11, 12.6, 9, .32, 4)); m.Shape(0xfff1b8, 0, .2, Star(11, 12.6, 5.4, .34, 4)); m.Shape(white, e, .2, Star(18.6, 5.2, 3.1, .34, 4)); break;
                case "gift": m.Tile(red, e, 4.4, 11, 15.2, 10, 1.4); m.Tile(0xff7a85, e, 3, 7.4, 18, 4, 1.2); m.Tile(gold, 0, 10.4, 7.4, 3.2, 13.6, 0); m.Loop(gold, e, 8.6, 5.2, 2.4, 1.8); m.Loop(gold, e, 15.4, 5.2, 2.4, 1.8); break;
                case "gear": m.Shape(steel, e, .8, Star(12, 12, 9.4, .74, 8)); m.Disc(Navy, 0, 12, 12, 3.3); break;
                case "sound": m.Shape(steel, e, .8, 3.6, 9.6, 7.4, 9.6, 12, 5.4, 12, 18.6, 7.4, 14.4, 3.6, 14.4); m.Loop(gold, e, 12.4, 12, 4.2, 1.9, 50, 130); m.Loop(gold, e, 12.4, 12, 8, 1.9, 50, 130); break;
                case "note": m.Line(blue, e, 2.1, 9, 17, 9, 6.4, 18.6, 4.6, 18.6, 15); m.Line(blue, 0, 3, 9.4, 7.4, 18.2, 5.7); m.Disc(blue, e, 6.9, 17.4, 2.7); m.Disc(blue, e, 16.5, 15.4, 2.7); break;
                case "buzz": m.Tile(steel, e, 8, 3.4, 8, 17.2, 2.2); m.Tile(blue, 0, 9.4, 6, 5.2, 10.6, .6); m.Disc(Navy, 0, 12, 18.7, .9); foreach (int s in new[] { 1, -1 }) { m.Line(gold, e, 1.8, 12 + s * 6.7, 8.6, 12 + s * 6.7, 15.4); m.Line(gold, e, 1.8, 12 + s * 9.3, 10.4, 12 + s * 9.3, 13.6); } break;
                case "leaf": m.Line(wood, e, 1.7, 4, 20.4, 8.4, 15.8); m.Shape(0xf08a3a, e, 1, 20.4, 3.6, 20, 11, 16.4, 16.4, 11, 18, 7, 16.8, 6, 12.6, 8.2, 7.8, 13, 4.6); m.Line(0xffc27a, 0, 1.3, 8.4, 15.8, 17.6, 6.4); m.Line(0xffc27a, 0, 1.1, 12, 12, 11.8, 8.2); m.Line(0xffc27a, 0, 1.1, 12, 12, 16, 12.4); break;
                case "speech": m.Shape(white, e, .8, 7, 15, 13, 15, 7.4, 21); m.Tile(white, e, 2.8, 4, 18.4, 12.6, 4); m.Shape(white, 0, .4, 8, 14, 12, 14, 8.4, 19); m.Line(red, 0, 2.6, 12, 6.8, 12, 10.8); m.Disc(red, 0, 12, 13.8, 1.35); break;
                case "shade": m.Shape(0x2c4170, 0, .6, 4, 20.4, 8, 16.8, 21.6, 16.8, 20, 20.4); m.Disc(gold, e, 6.2, 6.2, 3.2); m.Shape(green, e, .8, 14.6, 3.2, 19.6, 10, 17.4, 10.4, 20.4, 15, 8.8, 15, 11.8, 10.4, 9.6, 10); m.Line(wood, e, 2.2, 14.6, 16.2, 14.6, 18.6); break;
                case "dial": m.Disc(white, e, 12, 13, 8.6); m.Line(green, 0, 2.4, 5.9, 14.6, 6.6, 10.2, 9.4, 7.5); m.Line(gold, 0, 2.4, 10.6, 7, 13.4, 7, 14.8, 7.5); m.Line(red, 0, 2.4, 16.2, 8.6, 17.8, 11, 18.1, 14.6); m.Line(0x2c4170, 0, 1.8, 12, 14.4, 8.6, 10.4); m.Disc(0x2c4170, 0, 12, 14.4, 1.9); break;
                case "slow": m.Shape(white, 0, 1, 8, 5.6, 18.4, 12, 8, 18.4); break;
                case "fast": m.Shape(white, 0, 1, 4, 5.8, 12, 12, 4, 18.2); m.Shape(white, 0, 1, 12.4, 5.8, 20.6, 12, 12.4, 18.2); break;
                case "fastest": for (int i = 0; i < 3; i++) { double x = 2 + i * 6.8; m.Shape(white, 0, .9, x, 6.4, x + 6.6, 12, x, 17.6); } break;
                case "snail": m.Shape(white, 0, 1.2, 2.8, 18.6, 17.4, 18.6, 18.2, 9.4, 21, 9.4, 20.6, 17, 19, 20, 4, 20); m.Line(white, 0, 1.3, 18.8, 9.6, 17.6, 5.6); m.Line(white, 0, 1.3, 20.4, 9.6, 21, 5.8); m.Disc(gold, e, 10.2, 12, 6.1); m.Loop(Navy, 0, 10.4, 12.2, 3, 1.5, 0, 300); break;
                case "pause": m.Tile(white, 0, 5.6, 5, 4.6, 14, 1.4); m.Tile(white, 0, 13.8, 5, 4.6, 14, 1.4); break;
                case "camera": m.Tile(white, 0, 8.2, 4.4, 7.6, 5, 1.4); m.Tile(white, 0, 2.8, 7, 18.4, 12.6, 2.6); m.Disc(Navy, 0, 12, 13.2, 4.3); m.Disc(blue, 0, 12, 13.2, 2.9); m.Disc(white, 0, 13, 12.2, .9); break;
                case "eye": m.Shape(white, 0, 1, 2.6, 12, 7, 7.4, 12, 5.8, 17, 7.4, 21.4, 12, 17, 16.6, 12, 18.2, 7, 16.6); m.Disc(Navy, 0, 12, 12, 4.2); m.Disc(white, 0, 13.4, 10.6, 1.3); break;
                case "sun": m.Shape(gold, e, .3, Star(12, 12, 10, .66, 10)); m.Disc(0xffe48a, 0, 12, 12, 5); break;
                case "flame": m.Shape(0xf4622a, e, .8, 12, 2.6, 17.4, 8.6, 18.6, 13.6, 16.8, 18.8, 12, 21, 7.2, 18.8, 5.4, 13.6, 7.4, 9.6, 9.4, 11.2); m.Shape(gold, 0, .6, 12.2, 10, 15, 14.4, 14.4, 18, 12, 19.4, 9.6, 18, 9.2, 14.8); break;
                case "crown": m.Shape(gold, e, .8, 3.4, 7.6, 8, 11.6, 12, 5, 16, 11.6, 20.6, 7.6, 18.8, 18.6, 5.2, 18.6); m.Disc(red, 0, 12, 15, 1.6); m.Disc(blue, 0, 7.8, 15.4, 1.2); m.Disc(blue, 0, 16.2, 15.4, 1.2); break;
                case "swap": m.Line(white, 0, 2.6, 4, 8.4, 18, 8.4); m.Line(white, 0, 2.6, 14.4, 4.6, 18.4, 8.4, 14.4, 12.2); m.Line(white, 0, 2.6, 20, 16.4, 6, 16.4); m.Line(white, 0, 2.6, 9.6, 12.6, 5.6, 16.4, 9.6, 20.2); break;
                case "map": m.Shape(green, e, .8, 3.4, 6, 8.8, 4, 15.2, 6, 20.6, 4, 20.6, 18, 15.2, 20, 8.8, 18, 3.4, 20); m.Line(0x2f8a3a, 0, 1.3, 8.8, 4.4, 8.8, 17.6); m.Line(0x2f8a3a, 0, 1.3, 15.2, 6.4, 15.2, 19.6); m.Line(red, 0, 1.6, 10.6, 9.6, 13.4, 13); m.Line(red, 0, 1.6, 13.4, 9.6, 10.6, 13); break;
                case "film": m.Tile(steel, e, 3, 5.4, 18, 13.4, 3); m.Shape(red, 0, .8, 10, 9, 15.4, 12.1, 10, 15.2); break;
                case "check": m.Line(green, e, 3.2, 5.4, 12.6, 10, 17.4, 18.8, 6.8); break;
                case "heart": m.Shape(red, e, 1.4, 12, 19.4, 4.8, 12, 4.4, 8.2, 7, 5.8, 10, 6.2, 12, 8.6, 14, 6.2, 17, 5.8, 19.6, 8.2, 19.2, 12); break;
                case "list": foreach (double y in new[] { 6.4, 12, 17.6 }) { m.Disc(white, 0, 5.4, y, 1.7); m.Line(white, 0, 2.6, 10, y, 19.4, y); } break;
                case "finger": // it points up; the fingertip stands at (7, 1.6)
                    m.Tile(blue, e, 6.2, 17.6, 11.6, 4.6, 1.2); m.Shape(0xfffaf0, e, .8, 7, 17.4, 6.2, 14.6, 3.9, 12.4, 4.6, 11.4, 6.2, 11.8, 6.2, 3, 7.9, 3, 7.9, 9.4, 11, 9, 14, 9.6, 16.6, 10.6, 16.6, 15.6, 15.8, 17.6); m.Line(0xcdb9a0, 0, .8, 10.9, 9.6, 10.9, 11.6); m.Line(0xcdb9a0, 0, .8, 13.8, 10.2, 13.8, 12.2); break;
                case "pip": m.Disc(0xb9c4dc, 0, 12, 12, 9); break;
                case "ring": m.Loop(white, .9, 12, 12, 9.6, 1.6); break;
                case "dot": m.Disc(white, 0, 12, 12, 10); break;
                case "hand": m.Tile(steel, e, 8, 3.4, 3.2, 12, 1.6); m.Tile(steel, e, 11, 8.6, 3, 7, 1.5); m.Tile(steel, e, 13.8, 9.4, 3, 7, 1.5); m.Tile(steel, e, 8, 11.4, 9.6, 8.8, 3); m.Tile(steel, 0, 8.4, 9, 8.8, 9, 1); break;
                default: throw new ArgumentException("no such icon: " + name);
            }
            return m.Done;
        }
    }
}
