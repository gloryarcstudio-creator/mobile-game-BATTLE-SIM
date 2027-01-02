using System;

namespace BattleSim.Core
{
    /// <summary>What the rock below an island is made of: layers of sandstone, cracks that glow, ice and snow, cake with cream, boards and tyres, shelves of fungi. Everything is laid on the slabs that Cliff puts up.</summary>
    public sealed partial class Scenery
    {
        /// <summary>Corners of Ground that dress the rock: how many there are.</summary>
        public int Scarps { get; private set; }

        /* one slab: four rows of four corners from the top down, the middle it faces away from, its own stone and dice */
        sealed class Slab
        {
            public double[][][] P; public double MidX, MidZ, Tone; public int Stone, Own, Id, Kind; public bool Far; public bool Low => P[2][1][1] < -10.6; /* its lower half stands in the water */ public Scenery S; // far: on the side that is seen only when the field is turned
            public double H(int q) => Hash(Id * 7 + q, Own + q * 13 + 200);

            /* a point of the face: row k, side q, across u, down v, lifted outward by o */
            public double[] On(int k, int q, double u, double v, double o)
            {
                double[] a = P[k][q], b = P[k][q + 1], c = P[k + 1][q + 1], d = P[k + 1][q], r = new double[3]; for (int i = 0; i < 3; i++) r[i] = u >= v ? a[i] + u * (b[i] - a[i]) + v * (c[i] - b[i]) : a[i] + v * (d[i] - a[i]) + u * (c[i] - d[i]);
                double x = r[0] - MidX, z = r[2] - MidZ, l = Math.Max(.01, Math.Sqrt(x * x + z * z)); r[0] += x / l * o; r[2] += z / l * o; return r;
            }
            public double Wide(int k, int q) => Math.Max(.2, Dist(P[k][q], P[k][q + 1]));
            public double High(int k) => Math.Max(.2, P[k][1][1] - P[k + 1][1][1]);
            static double Dist(double[] a, double[] b) => Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]) + (a[2] - b[2]) * (a[2] - b[2]));
            /* s metres down the front from the upper edge: in which row, and how far down it */
            public double[] Fall(double u, double s, double o)
            {
                int k = 0; while (k < 2 && s > High(k)) { s -= High(k); k++; } return On(k, 1, u, Math.Min(1, s / High(k)), k == 0 ? o + .09 : o);
            }
            public int Wet(int rgb, double y)
            {
                if (y >= -11) return rgb; return S.look.Sea == 3 ? Look.Mix(rgb, 0xff6a1a, .38) : S.look.Sea == 4 ? Look.Mix(rgb, 0xf4f7ff, .55) : Look.Mix(rgb, Look.Times(S.look.Water, .55), .3);
            }
            public void Face(double[] a, double[] b, double[] c, int rgb, double sa, double sb, double sc, int kind = 0) { double y = (a[1] + b[1] + c[1]) / 3; S.Ground.Facet(a, b, c, kind == 2 ? rgb : Wet(rgb, y), sa, sb, sc, MidX, y, MidZ, kind); }
            public void Quad(double[] a, double[] b, double[] c, double[] d, int rgb, double top, double low, int kind = 0) { Face(a, b, c, rgb, top, top, low, kind); Face(a, c, d, rgb, top, low, low, kind); }
            /* a part that stands out of the face: it turns away from a middle of its own */
            public void Out(double[] a, double[] b, double[] c, int rgb, double[] o, double sa, double sb, double sc, int kind) => S.Ground.Facet(a, b, c, kind == 2 ? rgb : Wet(rgb, a[1]), sa, sb, sc, o[0], o[1], o[2], kind);

            static readonly (int q, double u)[] along = { (0, .45), (1, 0), (1, .34), (1, .67), (1, 1), (2, .55) };
            /* a layer right across the slab, from v0 to v1 of row k; with a thickness it has an upper side and throws a shade below */
            public void Layer(int k, double v0, double v1, int rgb, double thick, double wave = .03, int kind = 0)
            {
                if (k == 2 && Low) return;
                double[][] t = new double[6][], b = new double[6][], i = new double[6][], j = new double[6][]; double o = Math.Max(.035, thick);
                for (int n = 0; n < 6; n++) { var (q, u) = along[n]; double a = (H(n + k * 9) - .5) * 2 * wave, c = (H(n + 40 + k * 9) - .5) * 2 * wave; t[n] = On(k, q, u, Clamp(v0 + a), o); b[n] = On(k, q, u, Clamp(v1 + c), o * .8); i[n] = On(k, q, u, Clamp(v0 + a), -.05); j[n] = On(k, q, u, Clamp(v1 + c), -.05); }
                for (int n = 0; n < 5; n++)
                {
                    double side = n == 0 || n == 4 ? .78 : 1; Quad(t[n], t[n + 1], b[n + 1], b[n], rgb, side, side * .86, kind); if (thick < .06) continue;
                    var under = new[] { (t[n][0] + i[n][0]) / 2, t[n][1] - 9, (t[n][2] + i[n][2]) / 2 }; int lit = Look.Mix(rgb, 0xffffff, .16); Out(i[n], i[n + 1], t[n + 1], lit, under, .8, .8, 1, kind); Out(i[n], t[n + 1], t[n], lit, under, .8, 1, 1, kind);
                }
            }
            static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
            /* a crack that runs down from the edge, or from s0 metres below it */
            public void Crack(double u, double s0, double len, double w, int rgb, int kind = 0, int seed = 0)
            {
                int n = Math.Max(3, (int)Math.Round(len / .78)); double[] l0 = null, r0 = null;
                for (int i = 0; i <= n; i++)
                {
                    double t = i / (double)n, half = w * (i == n ? .08 : (1 - .7 * t) * (.7 + .6 * H(seed + i + 60))) / Wide(1, 1) / 2; if (i > 0) u += ((i % 2 == 0 ? 1 : -1) * (.05 + .11 * H(seed + i + 80))) * 1.4 / Wide(1, 1); u = Math.Max(.08, Math.Min(.92, u));
                    double[] l = Fall(u - half, s0 + t * len, .06), r = Fall(u + half, s0 + t * len, .06); if (l0 != null) Quad(l0, r0, r, l, rgb, 1, 1, kind); l0 = l; r0 = r;
                }
            }
            /* an upright joint between two blocks, from v0 to v1 of row k */
            public void Joint(int k, double v0, double v1, double u, double o, int rgb)
            {
                if (k == 2 && Low) return; double w = .075 / Wide(k, 1), u1 = Clamp(u + (H(k + 95) - .5) * .12); double[] a = On(k, 1, u - w, v0 - .02 < 0 ? 0 : v0 - .02, o), b = On(k, 1, u + w * .6, v0 - .02 < 0 ? 0 : v0 - .02, o), c = On(k, 1, Math.Min(.98, u1 + w * .5), Math.Min(1, v1 + .02), o), d = On(k, 1, Math.Max(.02, u1 - w * .5), Math.Min(1, v1 + .02), o); Quad(a, b, c, d, rgb, 1, 1);
            }
            /* something that hangs over the edge and runs down: snow, icing, moss, a root */
            public void Drip(double u, double w, double len, int rgb, double thick, int kind = 0, double tip = .5)
            {
                double half = w / Wide(1, 1) / 2; if (u - half < .02) u = .02 + half; if (u + half > .98) u = .98 - half; double[] a = null, b = null, c = null; int n = len > 1.4 ? 5 : w < .3 || Low ? 3 : 4;
                for (int i = -1; i <= n; i++) // it begins on the ledge, turns over the edge and runs down
                {
                    double t = Math.Max(0, i / (double)n), g = half * (i == n ? .12 : i == n - 1 ? tip : 1 - (1 - tip) * .5 * t), s = len * t; double[] l = Fall(u - g, s, .02), m = Fall(u, s + (i == n ? .05 : 0), thick * (i < 1 ? .5 : i == n ? .7 : 1)), r = Fall(u + g, s, .02);
                    if (i < 1) foreach (var q in new[] { l, m, r }) { double x = MidX - q[0], z = MidZ - q[2], d = i < 0 ? .5 / Math.Max(.01, Math.Sqrt(x * x + z * z)) : 0; q[0] += x * d; q[2] += z * d; q[1] += i < 0 ? .03 : .09; }
                    if (a != null) { double lo = i == n ? .8 : .96; Quad(a, b, m, l, Look.Mix(rgb, 0xffffff, .1), 1, lo, kind); Quad(b, c, r, m, Look.Times(rgb, .9), .95, lo * .95, kind); } a = l; b = m; c = r;
                }
            }
            /* a round thing on the face: a hole, a bubble, a shell; rise lifts its middle */
            public void Disc(int k, int q, double u, double v, double r, int rgb, double o = .04, double rise = 0, int kind = 0, int n = 7, double tall = 1, double edge = 1)
            {
                double U(double d) => u + d / Wide(k, q); double V(double d) => v + d / High(k); var mid = On(k, q, u, v, o + rise); double a0 = H(33) * 6;
                double[] At(int i) { double a = a0 + i * 2 * Math.PI / n; return On(k, q, U(Math.Cos(a) * r), V(Math.Sin(a) * r * tall), o); }
                for (int i = 0; i < n; i++) Face(mid, At(i), At(i + 1), rgb, 1, edge, edge, kind);
            }
            /* a board, a plate, a brick: w by h, turned by rot in the face */
            public void Plate(int k, int q, double u, double v, double w, double h, double rot, int rgb, double thick, int kind = 0)
            {
                double c = Math.Cos(rot), s = Math.Sin(rot), W = Wide(k, q), T = High(k); double[] At(double x, double y, double o) => On(k, q, u + (x * c - y * s) / W, v + (x * s + y * c) / T, o);
                var f = new[] { At(-w / 2, -h / 2, thick), At(w / 2, -h / 2, thick), At(w / 2, h / 2, thick), At(-w / 2, h / 2, thick) }; var b = new[] { At(-w / 2, -h / 2, -.06), At(w / 2, -h / 2, -.06), At(w / 2, h / 2, -.06), At(-w / 2, h / 2, -.06) }; Quad(f[0], f[1], f[2], f[3], rgb, 1, .92, kind);
                var o1 = new[] { (f[0][0] + b[2][0]) / 2, (f[0][1] + b[2][1]) / 2, (f[0][2] + b[2][2]) / 2 }; for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; double sh = (f[i][1] + f[j][1]) / 2 > o1[1] + .02 ? 1.05 : .62; Out(f[i], f[j], b[j], rgb, o1, sh, sh, sh, kind); Out(f[i], b[j], b[i], rgb, o1, sh, sh, sh, kind); }
            }
            /* a spike or a crystal: it points outward and up (or down) */
            public void Spike(int k, int q, double u, double v, double rad, double len, double lift, int rgb, int kind = 0, int n = 5)
            {
                var root = On(k, q, u, v, -.05); var tip = On(k, q, u, v, len); tip[1] += lift; double[] At(int i) { double a = i * 2 * Math.PI / n + H(5); return On(k, q, u + Math.Cos(a) * rad / Wide(k, q), v + Math.Sin(a) * rad / High(k), -.02); }
                var inside = new[] { (root[0] * 2 + tip[0]) / 3, (root[1] * 2 + tip[1]) / 3, (root[2] * 2 + tip[2]) / 3 }; for (int i = 0; i < n; i++) Out(At(i), At(i + 1), tip, Look.Times(rgb, .92 + .12 * (i % 2)), inside, .8, .8, 1.05, kind);
            }
            /* a shelf that grows out of the face: a fungus */
            public void Shelf(int k, int q, double u, double v, double w, int rgb, int under)
            {
                const int n = 6; double W = Wide(k, q), T = High(k); var root = On(k, q, u, v, -.05); double[] At(int i, double size, double drop) { double a = Math.PI * i / n; return On(k, q, u - Math.Cos(a) * w * size / 2 / W, v + drop / T, Math.Sin(a) * w * .55 * size); }
                var low = new[] { root[0], root[1] - 3, root[2] }; var high = new[] { root[0], root[1] + 3, root[2] }; root[1] += w * .16; var stem = On(k, q, u, v + w * .3 / T, .02);
                for (int i = 0; i < n; i++)
                {
                    Out(root, At(i, .7, 0), At(i + 1, .7, 0), rgb, low, .85, 1, 1, 0); int rim = Look.Mix(rgb, 0xfff4dc, .55); Out(At(i, .7, 0), At(i, 1, w * .1), At(i + 1, 1, w * .1), rim, low, 1, 1, 1, 0); Out(At(i, .7, 0), At(i + 1, 1, w * .1), At(i + 1, .7, 0), rim, low, 1, 1, 1, 0);
                    Out(stem, At(i, 1, w * .1), At(i + 1, 1, w * .1), under, high, .6, .8, .8, 0);
                }
            }
        }

        /* what hangs over the edge of an island: a shoot with leaves, a chain, a string of paper flags, gumdrops, seaweed ... a = which way it looks */
        void Vine(double x, double y, double z, double a, double len, int leaf, double tone, int id)
        {
            double cx = Math.Cos(a), cz = Math.Sin(a); Shape g = Ground; double[] At(double side, double down, double o) => new[] { x + cx * o - cz * side, y - down, z + cz * o + cx * side }; double Sway(double t) => Math.Sin(t * 1.5 + id) * .13 * Math.Min(1, t);
            void Quad(double[] p, double[] q, double[] r, double[] s, int c, double up, double low, int kind = 0) { double ox = x - cx * 3, oz = z - cz * 3; g.Facet(p, q, r, c, up, up, low, ox, p[1], oz, kind); g.Facet(p, r, s, c, up, low, low, ox, p[1], oz, kind); }
            void Stem(int c, double w, int kind = 0) { int n = Math.Max(2, (int)(len / .7)); for (int k = 0; k < n; k++) { double t0 = len * k / n, t1 = len * (k + 1) / n, w0 = w * (1 - .6 * k / n), w1 = w * (1 - .6 * (k + 1) / n); Quad(At(Sway(t0) - w0, t0, .01), At(Sway(t0) + w0, t0, .01), At(Sway(t1) + w1, t1, .01), At(Sway(t1) - w1, t1, .01), c, 1, .9, kind); } }
            /* a leaf from its stalk: two halves with a ridge between them */
            void Leaf(double side, double down, double dx, double dy, double l, double w, int c) { double d = Math.Sqrt(dx * dx + dy * dy); dx /= d; dy /= d; double mx = side + dx * l * .42, my = down + dy * l * .42; double[] root = At(side, down, .03), tip = At(side + dx * l, down + dy * l, .09), e = At(mx - dy * w, my + dx * w, .02), f = At(mx + dy * w, my - dx * w, .02); double ox = x - cx * 3, oz = z - cz * 3; g.Facet(root, e, tip, c, .85, 1, 1, ox, e[1], oz); g.Facet(root, tip, f, Look.Times(c, .84), .85, 1, .95, ox, f[1], oz); }
            void Leaves(double gap, double l, double w, int[] hues, double droop) { int k = 0; for (double t = .12; t < len; t += gap, k++) { double s = 1 - .45 * t / len, sg = k % 2 == 0 ? 1 : -1, v = Hash(id * 31 + k, 411); Leaf(Sway(t), t, sg * (.9 - droop * .5), .35 + droop * v, l * s * (.85 + .3 * v), w * s, Look.Times(Of(hues, Hash(id + k * 7, 412)), tone * (.9 + .25 * v))); } Leaf(Sway(len), len - .05, .05, 1, l * .55, w * .5, Look.Times(hues[0], tone)); }
            int stalk = Look.Mix(leaf, look.Trunk, .6);
            switch (look.Id)
            {
                case "clockwork": case "junk": { int c = look.Id == "junk" ? 0x8a6a52 : 0xc8963c; int k = 0; for (double t = 0; t < len; t += .24, k++) { bool flat = k % 2 == 0; double w = flat ? .085 : .03, s = Sway(t) * .4; Quad(At(s, t, .05), At(s + w, t + .1, flat ? .05 : .11), At(s, t + .3, .05), At(s - w, t + .1, flat ? .05 : .0), Look.Times(c, flat ? 1.08 : .8), 1, .9, 1); } double e = len + .1; if (id % 3 == 0) { Quad(At(-.16, e, .05), At(.16, e, .05), At(.1, e + .34, .07), At(-.1, e + .34, .07), Look.Times(c, .8), 1, .8, 1); } break; } // a chain, now and then with a weight
                case "paper": { Stem(0xb8a080, .018); int k = 0; for (double t = .05; t < len; t += .34, k++) { double s = Sway(t), w = .15 * (1 - .3 * t / len); int c = Of(new[] { 0xe05a48, 0x4f86d0, 0xf2c24a, 0x58a870, 0xf8f0e0 }, Hash(id + k * 5, 413)); var tip = At(s + (k % 2 == 0 ? .3 : -.3), t + .17, .06); g.Facet(At(s, t, .03), At(s, t + .3, .03), tip, c, 1, .9, 1, x - cx * 3, y - t, z - cz * 3); } break; } // flags on a thread
                case "candy": { Stem(0xffffff, .016); int k = 0; for (double t = .1; t < len; t += .36, k++) Tuft(g, x + cx * .05 - cz * Sway(t), y - t, z + cz * .05 + cx * Sway(t), .13, .15, Of(new[] { 0xff5f8f, 0xffc83a, 0x5ad0c0, 0xb07af0, 0xfff4f0 }, Hash(id + k * 5, 413))); break; }
                case "jelly": { int k = 0; for (double t = 0; t < len; t += .3, k++) { double w = .07 + .1 * t / len; Tuft(g, x - cz * Sway(t), y - t, z + cx * Sway(t), w, w * 1.5, Look.Mix(leaf, 0xffffff, .2 + .1 * (k % 2))); } break; }
                case "reef": Leaves(.26, .5, .07, new[] { leaf, 0x3fa88a, 0x8ab84a }, 1.2); Stem(stalk, .03); break;
                case "desert": case "crags": case "volcano": Stem(Look.Times(look.Trunk, .9), .035); Leaves(.5, .26, .05, new[] { leaf }, .9); break; // dry, with few leaves
                case "frost": case "glacier": case "peaks": Stem(stalk, .025); Leaves(.3, .34, .085, new[] { leaf, leaf, 0xeaf4fb }, .7); break;
                case "crystal": case "starfall": { Stem(stalk, .02); int k = 0; for (double t = .15; t < len; t += .4, k++) { double s = Sway(t), w = .09 * (1 - .4 * t / len); int c = Of(new[] { 0xc8a8ff, 0x9fdcff, 0xffc4ec }, Hash(id + k * 5, 413)); Quad(At(s, t - .14, .04), At(s + w, t, .09), At(s, t + .2, .04), At(s - w, t, .02), c, 1.1, .9, 6); } break; }
                case "roses": case "bloom": case "fae": { Stem(stalk, .025); Leaves(.3, .32, .09, new[] { leaf, Look.Times(leaf, 1.12) }, .6); int c = look.Id == "roses" ? 0xe04a62 : look.Id == "fae" ? 0xf2c4ff : 0xffb4d0; for (double t = .45; t < len; t += .9) Tuft(g, x + cx * .07 - cz * Sway(t), y - t, z + cz * .07 + cx * Sway(t), .11, .1, c); break; }
                default: Stem(stalk, .025); Leaves(.27, .36, .1, new[] { leaf, Look.Times(leaf, 1.14), Look.Times(leaf, .86) }, .7); break;
            }
        }

        static int Of(int[] set, double p) => set[Math.Min(set.Length - 1, (int)(p * set.Length))];

        /* the layers of a layered rock, from the top down */
        static void Strata(Slab s, int[] set, double thick)
        {
            int first = (int)(s.H(1) * 3); double v = .1 + .16 * s.H(2); for (int i = 0; i < 2 && v < .85; i++) { double t = .14 + .16 * s.H(3 + i); s.Layer(1, v, Math.Min(.97, v + t), Look.Times(set[(first + i) % set.Length], s.Tone), i == 0 ? thick : .035, .045); v += t + .12 + .16 * s.H(6 + i); }
            v = .06 + .1 * s.H(9); for (int i = 0; i < 2; i++) { double t = .12 + .12 * s.H(10 + i); s.Layer(2, v, v + t, Look.Times(set[(first + i + 2) % set.Length], s.Tone * .95), i == 1 ? thick : .035, .03); v += t + .1 + .12 * s.H(12 + i); }
        }
/* solid rock: beds of a slightly different tone, and upright joints that break them into blocks */
        static void Blocks(Slab s, double thick = .12)
        {
            int cold = Look.Mix(s.Stone, 0x5a6a90, .2), warm = Look.Mix(s.Stone, 0xffffff, .26), dark = Look.Times(s.Stone, s.Tone * .6); double v = .1 + .2 * s.H(2), t = .2 + .16 * s.H(3), w = v + t + .16 + .12 * s.H(4);
            s.Layer(1, v, v + t, Look.Times(warm, s.Tone), thick, .06); s.Layer(1, w, w + .2, Look.Times(cold, s.Tone * .94), .035, .05); s.Layer(2, .1 + .1 * s.H(5), .3 + .1 * s.H(6), Look.Times(warm, s.Tone * .96), thick, .03);
            s.Joint(1, v, v + t, .15 + .6 * s.H(7), thick + .012, dark); s.Joint(1, v + t, w, .25 + .6 * s.H(8), .03, dark); s.Joint(2, .05, .4, .2 + .6 * s.H(9), thick + .012, dark);
        }
        static void Hang(Slab s, int n, double w, double len, int rgb, double thick, int kind = 0, double tip = .5) { for (int i = 0; i < n; i++) s.Drip((i + .5 + (s.H(24 + i) - .5) * .5) / n, w * (.7 + .6 * s.H(28 + i)), len * (.45 + .8 * s.H(32 + i)), Look.Times(rgb, .95 + .1 * s.H(36 + i)), thick, kind, tip); }

        /// <summary>Dresses one slab in what its world is made of; tier 0 stands close under the turf, tier 1 near the water.</summary>
        void Dress(double[][][] p, double midX, double midZ, int stone, double tone, int own, int id, int tier, int kind, double f0x, double f0z)
        {
            int before = Ground.Count; var s = new Slab { P = p, MidX = midX, MidZ = midZ, Stone = stone, Tone = tone, Own = own, Id = id, Kind = kind, S = this, Far = p[1][1][2] - f0z + p[1][2][2] - f0z < 0 }; int darker = Look.Times(stone, tone * .58), turf = Look.Mix(look.Grass, look.Grass2, .45); double a = s.H(0), b = s.H(50), u = .25 + .5 * s.H(51); bool up = tier == 0;
            if (s.Far) { s.Layer(1, .15 + .2 * a, .42 + .22 * a, Look.Times(Look.Mix(stone, 0xffffff, .22), tone), 0, .05, kind); Scarps += Ground.Count - before; return; } // nobody looks there unless he turns the field
            switch (look.Id)
            {
                case "meadow": Blocks(s); if (a > .35) s.Crack(u, .6, 1.6 + 1.8 * b, .15, darker); if (b > .3) Hang(s, 2, .5, .9, turf, .1); break;
                case "giants": Blocks(s); if (a > .3) s.Crack(u, .6, 2.6 + 2 * b, .24, darker); Hang(s, 2, .7, 1.1, turf, .14); break;
                case "bloom": Blocks(s, up ? .12 : .035); if (a > .7) s.Crack(u, .6, 2.6, .12, Look.Mix(stone, 0xffe2f0, .75)); if (b > .55) Hang(s, 2, .55, 1, b > .78 ? 0xf0a4c4 : turf, .1); break;
                case "peaks": Blocks(s); if (a > .5) s.Crack(u, .6, 2.2, .14, darker); if (b > .25) Hang(s, 3, .55, .7, 0xf6f9ff, .14); break;
                case "autumn": Strata(s, new[] { 0xb39a86, 0x7d706e, 0xa88468 }, .1); if (b > .4) Hang(s, 2, .5, .8, a > .5 ? 0xc8642c : 0xd89a34, .1); break;
                case "roses": Strata(s, new[] { 0xb8a68a, 0x83745e }, .09); if (b > .3) { s.Drip(u, .16, 2.6 + a, 0x4f8a3a, .1, 0, .8); for (int i = 0; i < 4; i++) { double v = .12 + .2 * i; s.Disc(1, 1, u + (i % 2 == 0 ? .12 : -.12), v, .17, Of(new[] { 0xd8344a, 0xf06a8a, 0xfff0e8 }, s.H(70 + i)), .1, .1, 0, 6, 1, .78); } } break;
                case "dusk": Strata(s, new[] { 0xd08a62, 0x8a4a40, 0xe2ae7e }, .14); break;
                case "desert": Strata(s, new[] { 0xe8b878, 0xb06a42, 0xf0d09a, 0xc07c4c }, .15); break;
                case "crags": Strata(s, new[] { 0xc47a54, 0x6e3a34, 0xd8a078 }, .15); if (a > .6) s.Crack(u, .6, 2, .13, darker); break;
                case "frost": case "glacier":
                    bool ice = kind == 6; if (look.Id == "glacier") { s.Layer(1, .3 + .2 * a, .42 + .22 * a, Look.Times(ice ? 0x5aa4d8 : 0xb4d4e8, tone), .035, .05, kind); s.Layer(2, .1, .2 + .1 * b, Look.Times(ice ? 0xc8ecfb : 0x6f9cc0, tone), .035, .04, kind); }
                    if (ice) { s.Crack(u, .5, 1.8, .1, 0xeafaff); if (b > .4) s.Crack(1 - u, 1, 1.5, .08, 0xeafaff, 0, 9); } else { Blocks(s); if (a > .5) s.Crack(u, .6, 1.8, .13, darker); }
                    Hang(s, 3, .6, .55, 0xf8fbff, .15); if (b > .25) for (int i = 0; i < 3; i++) s.Drip(.12 + .36 * i + .1 * s.H(60 + i), .17, 1 + 1.3 * s.H(63 + i), 0xa6dcf6, .13, 6, .35); break;
                case "volcano": Blocks(s, .035); if (a > .3) { s.Crack(u, .6, 3 + 1.6 * b, .2, 0xff8a24, 2); if (b > .45) s.Crack(1 - u, 1.2, 1.9, .13, 0xffb03a, 2, 9); } else s.Crack(u, .6, 2.2, .15, 0x2a2430); break;
                case "gloom":
                    Blocks(s); if (a > .4) s.Crack(u, .6, 2.6, .17, 0x3a3546); if (b > .55) Hang(s, 2, .5, .9, 0x6f8a58, .1);
                    if (up && b < .5) { const int bone = 0xe8e0ca; double v = .5 + .15 * a, w = s.Wide(1, 1), h = s.High(1); s.Disc(1, 1, u, v, .4, bone, .07, .16, 0, 8, .9, .9); s.Plate(1, 1, u, v + .42 / h, .4, .26, 0, bone, .1); for (int i = -1; i < 2; i += 2) s.Disc(1, 1, u + i * .16 / w, v + .06 / h, .1, 0x2c2836, .2, 0, 0, 6, 1.1); s.Disc(1, 1, u, v + .23 / h, .045, 0x2c2836, .19, 0, 0, 4, 1.3); for (int i = -1; i < 2; i++) s.Plate(1, 1, u + i * .11 / w, v + .47 / h, .025, .15, 0, 0x6a6272, .115); } break; // a skull in the rock
                case "bog": Blocks(s, .035); Hang(s, 3, .6, 1.3, 0x5f8a3a, .13); for (int i = 0; i < 2; i++) s.Drip(.2 + .5 * i + .15 * s.H(60 + i), .2, 2.2 + 1.6 * s.H(63 + i), 0x6a5038, .17, 0, .6); break;
                case "taiga": Blocks(s); if (a > .5) s.Crack(u, .6, 2.2, .14, darker); Hang(s, 2, .7, .9, 0x56803e, .13); for (int i = 0; i < 2; i++) if (s.H(68 + i) > .35) s.Drip(.25 + .45 * i, .18, 1.8 + 1.5 * s.H(63 + i), 0x7a5638, .16, 0, .5); break;
                case "fae": Hang(s, 2, .6, 1.1, 0x58b898, .12); if (a > .3) { double v = .5, x = u, r = .09; for (int i = 0; i < 7; i++) { double g = i * 1.05; s.Disc(1, 1, x + Math.Cos(g) * r * 1.1 / s.Wide(1, 1), v + Math.Sin(g) * r * 1.1 / s.High(1), .055 + .012 * i, b > .5 ? 0x8ff4e0 : 0xf0b8ff, .125, 0, 2, 4); r += .09; } } Blocks(s); break; // a curl of light
                case "insects":
                    s.Layer(1, .18 + .2 * a, .3 + .22 * a, Look.Times(0xb8925e, tone), .035, .05); for (int i = 0; i < 3; i++) { double x = .2 + .3 * i, v = .2 + .6 * s.H(71 + i), r = .16 + .14 * s.H(75 + i); s.Disc(1, 1, x, v, r * 1.4, Look.Times(0xc8a470, tone), .04, 0, 0, 8); s.Disc(1, 1, x, v, r, 0x3a2a1c, .065, 0, 0, 8); } if (b > .5) Hang(s, 1, .6, 1, turf, .1); break; // tunnels
                case "shrooms": Hang(s, 2, .55, 1, 0x5f9448, .11); for (int i = 0; i < 3; i++) s.Shelf(1, 1, u + (i % 2 == 0 ? .1 : -.14), .22 + .25 * i, .95 - .18 * i, Of(new[] { 0xd8703a, 0xc84a52, 0xe0a84a, 0x8a6ac8 }, b), 0xf0e0c4); break;
                case "reef":
                    Strata(s, new[] { 0xe2c88c, 0xb08e58 }, .1); for (int i = 0; i < 4; i++) { double x = .12 + .25 * i, v = .2 + .65 * s.H(71 + i); int c = Of(new[] { 0xf0705a, 0xf09ab8, 0xfff0dc, 0x9a6ad0, 0xf0b040 }, s.H(75 + i)); if (i % 2 == 0) s.Spike(1, 1, x, v, .34, .36, .05, c, 0, 7); else for (int j = -1; j < 2; j++) s.Spike(1, 1, x + j * .085, v, .14, .42, .55 + .25 * s.H(j + 90) - .2 * Math.Abs(j), c, 0, 4); } break; // shells and coral
                case "junk":
                    Strata(s, new[] { 0xa07e54, 0x5e4a38, 0x7c6a58 }, .08); if (up) { s.Plate(1, 1, .3, .3 + .3 * a, .8, .46, (a - .5) * 1.1, Of(new[] { 0x4f8f9a, 0xb8553a, 0xd8a83a, 0x8a949c }, b), .1); double v = .3 + .4 * b; s.Disc(1, 1, .74, v, .4, 0x2c2a2e, .09, 0, 0, 9); s.Disc(1, 1, .74, v, .2, 0x9aa2a8, .12, .03, 0, 7); } break; // tin and tyres
                case "starfall": Blocks(s, .035); s.Crack(u, .6, 3, .12, 0x9fd0ff, 2); if (b > .4) s.Crack(1 - u, .8, 1.8, .08, 0xe8c8ff, 2, 9); for (int i = 0; i < 2; i++) s.Spike(1, 1, .2 + .55 * i, .25 + .5 * s.H(72 + i), .16, .5, .3, i == 0 ? 0xc8b8ff : 0x9fe0ff, 6); break;
                case "crystal": Blocks(s); for (int i = 0; i < 5; i++) s.Spike(i > 3 ? 2 : 1, 1, .5 + (i - 2) * .11, .35 + .25 * a + .05 * (i % 2), .15 + .05 * (i % 3), .35 + .4 * s.H(72 + i), .25 + (i - 2) * (i - 2) * -.08, Of(new[] { 0xe09af8, 0x8fc4ff, 0xa6f0e4, 0xffb8dc }, b), 6); if (a > .5) s.Crack(u, .6, 1.4, .1, 0xf0dcff); break;
                case "clockwork":
                    if (up && a > .35) { double v = .45; s.Plate(1, 1, .5, v, s.Wide(1, 1) * .78, s.High(1) * .62, 0, Look.Times(a > .7 ? 0xb8863a : 0x8f6a44, tone), .08); for (int i = 0; i < 4; i++) s.Disc(1, 1, .5 + (i % 2 == 0 ? -.33 : .33), v + (i < 2 ? -.25 : .25), .07, 0xe8c878, .1, .05, 0, 5); if (b > .4) { for (int i = 0; i < 8; i++) s.Plate(1, 1, .5 + Math.Cos(i * .785) * .42 / s.Wide(1, 1), v + Math.Sin(i * .785) * .42 / s.High(1), .17, .15, i * .785, 0xe0b04a, .15); s.Disc(1, 1, .5, v, .4, 0xd8a440, .17, 0, 0, 10); s.Disc(1, 1, .5, v, .13, 0x4a382a, .2, 0, 0, 7); } }
                    else Strata(s, new[] { 0xa88a68, 0x6a5440 }, .12); break;
                case "jelly": s.Layer(1, .38, .66, Look.Mix(stone, 0xffffff, .3), .035, .05, 5); s.Layer(2, .1, .3, Look.Mix(stone, 0xffffff, .22), .035, .03, 5); Hang(s, 2, .8, 1.1, a > .5 ? 0xffc4e0 : 0xa8f0e0, .2, 5, .8); for (int i = 0; i < 4; i++) s.Disc(1, 1, .15 + .23 * i, .25 + .6 * s.H(72 + i), .1 + .14 * s.H(76 + i), 0xfff2ff, .04, .07, 0, 7, 1, .88); break;
                case "paper": // the edge of a pile of card: sheets, and the wave between them
                    for (int i = 0; i < 3; i++) { double v = .14 + .3 * i; s.Layer(1, v, v + .05, Look.Times(0xb8935e, tone), .035, 0); } s.Layer(2, .1, .14, Look.Times(0xb8935e, tone), .035, 0); s.Layer(2, .3, .34, Look.Times(0xb8935e, tone), .035, 0);
                    if (up && a > .3) { int ink = Of(new[] { 0x4a7ac8, 0xd8503c, 0x4a4a58 }, b); for (int i = 0; i < 9; i++) { double x = .08 + .093 * i; s.Plate(1, 1, x + .046, .315, .34, .05, i % 2 == 0 ? .75 : -.75, ink, .045); } } break;
                case "candy": // a cake: cream and jam between the layers, icing over the edge
                    s.Layer(1, .36, .5, Look.Times(0xfff2e2, tone), .1, .02); s.Layer(1, .5, .56, b > .5 ? 0xe0405a : 0xf09a3a, .05, .02); s.Layer(2, .18, .25, Look.Times(0xfff2e2, tone), .09, .012); Hang(s, 3, s.Wide(1, 1) * .36, .85, Of(new[] { 0xff9ec8, 0xfff8f2, 0x8fe0d0 }, a), .2, 0, .85);
                    for (int i = 0; i < 5; i++) s.Plate(i > 2 ? 2 : 1, 1, .12 + .19 * i, i > 2 ? .5 + .3 * s.H(72 + i) : .66 + .25 * s.H(72 + i), .24, .09, s.H(77 + i) * 3, Of(new[] { 0xffd23f, 0x5ad0f0, 0xff5f8f, 0xffffff }, s.H(82 + i)), .05); break;
                default: Blocks(s); if (a > .4) s.Crack(u, .6, 2, .14, darker); break;
            }
            Scarps += Ground.Count - before;
        }
    }
}
