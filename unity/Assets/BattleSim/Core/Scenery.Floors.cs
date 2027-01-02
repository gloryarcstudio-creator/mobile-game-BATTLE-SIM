using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>What the ground of the made-up worlds is made of: cogs let into paving, sheets with drawings on card, glowing veins, fairy rings, ruts and oil, puddles of jelly and icing.</summary>
    public sealed partial class Scenery
    {
        /// <summary>Corners of Cover that are such a ground of its own: first, and one past the last.</summary>
        public (int from, int to) Floor;
        readonly List<(double x, double z, double r)> laid = new List<(double x, double z, double r)>();
        bool Room(double x, double z, double r, double apart = .4)
        {
            if (!Plain(x, z) || f.HillY(x, z) > 0) return false;
            for (int k = 0; k < 8; k++) { double a = k * .7854, px = x + Math.Cos(a) * r, pz = z + Math.Sin(a) * r; if (!Plain(px, pz) || f.HillY(px, pz) > 0) return false; }
            foreach (var q in laid) if (Near(x, z, q.x, q.z, q.r + r + apart)) return false;
            return true;
        }

        void Floors(Circle c, double area)
        {
            bool Find(double r, double apart, double about, out double x, out double z) { for (int i = 0; i < 24; i++) { double a = Rnd(0, 6.2832), d = Math.Pow(Rnd(), .68) * about * Math.Max(0, c.R - r - 1); x = c.X + Math.Cos(a) * d; z = c.Z + Math.Sin(a) * d; if (!Room(x, z, r, apart)) continue; laid.Add((x, z, r)); return true; } x = z = 0; return false; }
            void Many(double n, double r0, double r1, double apart, Action<double, double, double, int> lay) { for (int i = 0; i < n * area + .5; i++) { double r = i == 0 ? r1 : Rnd(r0, r1); if (Find(r, apart, i == 0 ? .35 : 1, out double x, out double z)) lay(x, z, r, i); } }
            int from = Cover.Count; var kept = dice; dice = dice * 69069 + 12345 | 1; /* trees and stones stay where they would stand without all this */ switch (look.Id)
            {
                case "clockwork": Many(9, 1.3, 2.5, .5, (x, z, r, i) => Cogs(x, z, r)); Many(12, 1.2, 2.4, .1, (x, z, r, i) => Pave(x, z, r)); break;
                case "paper": Many(7, 4, 7, -4, (x, z, r, i) => Fold(x, z, r)); laid.Clear(); Many(20, 1.1, 1.9, .2, (x, z, r, i) => Sheet(x, z, r, i)); break;
                case "crystal": Many(20, 1.2, 1.9, 1.2, (x, z, r, i) => Crack(x, z, Rnd(0, 6.283), Rnd(.07, .12), 7 + (int)(Rnd() * 4), true, 2, veins[i % veins.Length])); Many(13, .9, 1.8, .2, (x, z, r, i) => Columns(x, z, r)); break;
                case "fae": Many(8, 1.1, 2.1, .8, (x, z, r, i) => FairyRing(x, z, r, i)); break;
                case "junk": Many(5, 4, 6, -5, (x, z, r, i) => Ruts(x, z, r)); laid.Clear(); Many(12, .6, 1.3, .8, (x, z, r, i) => Oil(x, z, r)); Many(12, .8, 1.3, .6, (x, z, r, i) => Plate(x, z, r)); break;
                case "jelly": Many(24, .7, 1.9, .6, (x, z, r, i) => Puddle(x, z, r, jellies[i % jellies.Length], .05 + .035 * r, 5)); break;
                case "candy": Many(10, 1, 1.8, .8, (x, z, r, i) => Pinwheel(x, z, r, i)); Many(14, .9, 2, .6, (x, z, r, i) => Puddle(x, z, r, i % 3 == 0 ? 0x7a4028 : i % 3 == 1 ? 0xfff6ee : 0xff9cc4, .07, 0)); break;
            }
            Floor = (Floor.to == 0 ? from : Floor.from, Cover.Count); dice = kept;
        }
        static readonly int[][] veins = { new[] { 0x6a4ae0, 0xb18cff, 0xf4e8ff }, new[] { 0x2f7ad8, 0x7ad0ff, 0xecfcff }, new[] { 0xc84ab8, 0xff9ce4, 0xfff0fa } };
        static readonly int[] jellies = { 0xff7eb6, 0x6ad8b0, 0xff9a4a, 0x9a8cff, 0x7acb4a };

        /* ---- clockwork ---- */
        /// <summary>One or two brass cogs let into the ground, their teeth in each other.</summary>
        void Cogs(double x, double z, double r)
        {
            bool two = r > 1.6; double a = Rnd(0, 6.283), R = two ? r * .6 : r * .92, q = r - R, d = R + q - .1; if (!two) { Cog(x, z, R, (int)(R * 7), a); return; }
            x -= Math.Cos(a) * q; z -= Math.Sin(a) * q; Cog(x, z, R, (int)Math.Round(R * 7), a); Cog(x + Math.Cos(a) * d, z + Math.Sin(a) * d, q, (int)Math.Round(q * 7), a + Math.PI + Math.PI / Math.Round(q * 7));
        }
        void Cog(double x, double z, double R, int teeth, double turn)
        {
            int g = GroundAt(x, z), brass = Look.Mix(Rnd() < .5 ? 0xd0a050 : 0xb87a48, g, .22), lit = Look.Mix(brass, 0xfff0c0, .4), side = Look.Mix(brass, 0x2a1c10, .6), pit = Look.Mix(g, 0x3a2a1c, .5); const double y = .045; var s = Cover; int n = teeth * 4;
            int P(double rr, double a, double h, int rgb, double lean = 0) => s.Vertex(x + Math.Cos(a) * rr, h, z + Math.Sin(a) * rr, Math.Cos(a) * lean, Math.Sqrt(1 - lean * lean), Math.Sin(a) * lean, rgb);
            int mid = s.Vertex(x, .016, z, 0, 1, 0, pit), at = s.Count;
            for (int i = 0; i < n; i++)
            {
                double a = turn + (i - 1.5) * 2 * Math.PI / n, o = i % 4 == 1 || i % 4 == 2 ? R : R - .17; // two corners out, two in
                P(o + .03, a, .009, side); P(o, a, y, lit, .4); P((R - .17) * .74, a, y, brass); P((R - .17) * .7, a, .016, pit);
            }
            for (int i = 0; i < n; i++) { int p = at + i * 4, q = at + (i + 1) % n * 4; for (int k = 0; k < 3; k++) { s.Tri(p + k, p + k + 1, q + k); s.Tri(q + k, p + k + 1, q + k + 1); } if (i % 2 == 0) s.Tri(mid, at + (i + 2) % n * 4 + 3, p + 3); }
            int arms = R > 1.1 ? 6 : 4; for (int i = 0; i < arms; i++) { double a = turn + i * 2 * Math.PI / arms, w = .09 * R, co = Math.Cos(a), si = Math.Sin(a), l = (R - .17) * .75; int V(double u, double v, double h, int rgb) => s.Vertex(x + co * u - si * v, h, z + si * u + co * v, 0, 1, 0, rgb); int b = V(.1, -w, y - .002, brass); V(l, -w * .7, y - .002, brass); V(.1, w, y - .002, lit); V(l, w * .7, y - .002, lit); s.Tri(b, b + 2, b + 1); s.Tri(b + 1, b + 2, b + 3); }
            Disc(x, z, R * .24, y + .004, lit, brass); Disc(x, z, R * .09, y + .007, pit, pit);
        }
        void Disc(double x, double z, double r, double y, int inner, int outer, int n = 10, int kind = 0) { int m = Cover.Vertex(x, y, z, 0, 1, 0, inner, 1, kind); for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n; Cover.Vertex(x + Math.Cos(a) * r, y, z + Math.Sin(a) * r, 0, 1, 0, outer, 1, kind); } for (int i = 0; i < n; i++) Cover.Tri(m, m + 1 + (i + 1) % n, m + 1 + i); }

        /// <summary>A flat stone with worn corners: a top of any outline and a dark seam about it.</summary>
        void Flag((double x, double z)[] o, double y, int rgb, double seam = .05, double worn = .03)
        {
            double mx = 0, mz = 0; foreach (var q in o) { mx += q.x; mz += q.z; } mx /= o.Length; mz /= o.Length; int dark = Look.Mix(GroundAt(mx, mz), 0x2a2018, .45), n = o.Length, m = Cover.Count, lit = Look.Mix(rgb, 0xffffff, .2), dim = Look.Times(rgb, .86);
            foreach (var q in o) { double dx = q.x - mx, dz = q.z - mz, l = Math.Sqrt(dx * dx + dz * dz) + 1e-9, sun = (-dx + dz) / l; Cover.Vertex(mx + dx * (1 - worn / l), y, mz + dz * (1 - worn / l), 0, 1, 0, sun > .5 ? lit : sun < -.5 ? dim : rgb); Cover.Vertex(mx + dx * (1 + seam / l), .007, mz + dz * (1 + seam / l), dx / l * .5, .87, dz / l * .5, dark); }
            for (int i = 0; i < n; i++) { int a = m + i * 2, b = m + (i + 1) % n * 2; if (i > 0 && i + 1 < n) Cover.Tri(m, b, a); Cover.Tri(a, b, a + 1); Cover.Tri(b, b + 1, a + 1); }
        }
        /// <summary>What is left of a paved yard: rows of setts, broken off at the rim.</summary>
        void Pave(double x, double z, double r)
        {
            double turn = .2 + Rnd(-.1, .1), co = Math.Cos(turn), si = Math.Sin(turn), w = 1.0, h = .6; int rows = (int)(r / h) + 1;
            for (int j = -rows; j <= rows; j++) for (int i = -3; i <= 3; i++)
            {
                double u = (i + (j & 1) * .5) * w, v = j * h; if (Math.Sqrt(u * u + v * v) + Rnd(-.1, .5) > r) continue; double a = w * .46, b = h * .44, k = .12; int stone = Look.Mix(Rnd() < .3 ? 0xc89a78 : Look.Mix(0xa39c98, 0xd6c8ae, Rnd()), GroundAt(x, z), .12);
                (double, double) At(double p, double q) => (x + (u + p) * co - (v + q) * si, z + (u + p) * si + (v + q) * co);
                Flag(new[] { At(-a + k, -b), At(a - k, -b), At(a, -b + k), At(a, b - k), At(a - k, b), At(-a + k, b), At(-a, b - k), At(-a, -b + k) }, Rnd(.018, .034), stone, .04);
            }
        }

        /* ---- paper ---- */
        /// <summary>A crease in the card, bright on the side of the sun.</summary>
        void Fold(double x, double z, double r)
        {
            double a = Rnd(0, 6.283); var path = new List<(double, double, double)>(); for (int i = 0; i <= 12; i++) { double t = i / 12.0 * 2 - 1, px = x + Math.Cos(a) * t * r, pz = z + Math.Sin(a) * t * r; if (!Plain(px, pz) || f.HillY(px, pz) > 0) { if (path.Count > 2) break; path.Clear(); continue; } path.Add((px, pz, .16 * Math.Pow(1 - t * t, .5) + .01)); }
            int g = GroundAt(x, z); Strip(path, new (double, double, int, double)[] { (-1.6, 0, -1, 0), (-.25, .02, Look.Mix(g, 0xffffff, .34), 0), (.05, .02, Look.Times(g, .66), 0), (1.5, 0.0, -1, 0) }, 0, .009);
        }
        /// <summary>A sheet that lies about, a corner of it curled up, ruled, squared or drawn upon.</summary>
        void Sheet(double x, double z, double r, int no)
        {
            double turn = Rnd(-.5, .5) + (no % 4 == 0 && Rnd() < .5 ? 1.57 : 0), co = Math.Cos(turn), si = Math.Sin(turn), w = r * .62, h = r * .78, curl = Rnd(.1, .26) * r, curl2 = Rnd() < .5 ? Rnd(.05, .12) * r : 0; int style = no % 4, paper = no % 5 == 3 ? 0xf7d3da : no % 5 == 1 ? 0xd3e8f5 : no % 7 == 6 ? 0xf8eeb4 : 0xfbf8ee;
            (double x, double y, double z) At(double u, double v, double up) { double c1 = Math.Max(0, u + v - 1.15), c2 = Math.Max(0, -u - v - 1.3), y = .022 + up + curl * c1 * c1 * 1.3 + curl2 * c2 * c2 * 1.6; u -= c1 * c1 * .22; v -= c1 * c1 * .22; return (x + u * w * co - v * h * si, y, z + u * w * si + v * h * co); }
            int V(double u, double v, double up, int rgb, double shade = 1) { var p = At(u, v, up); double c1 = Math.Max(0, u + v - 1.15), lean = -Math.Min(.7, c1 * 1.1); return Cover.Vertex(p.x, p.y, p.z, lean * .7 * (co - si), Math.Sqrt(1 - lean * lean), lean * .7 * (si + co), rgb, shade); }
            int at = Cover.Count, g = GroundAt(x, z), dim = Look.Times(g, .62); foreach (var (k, rgb) in new[] { (.9, dim), (1.13, g) }) for (int i = 0; i < 4; i++) { double u = i == 0 || i == 3 ? -k : k, v = i < 2 ? -k : k; Cover.Vertex(x + u * w * co - v * h * si + .05, .012, z + u * w * si + v * h * co - .05, 0, 1, 0, rgb); } // its shadow
            Cover.Tri(at, at + 2, at + 1); Cover.Tri(at, at + 3, at + 2); for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Cover.Tri(at + i, at + j, at + 4 + i); Cover.Tri(at + j, at + 4 + j, at + 4 + i); }
            const int m = 6; at = Cover.Count; for (int j = 0; j <= m; j++) for (int i = 0; i <= m; i++) V(i * 2.0 / m - 1, j * 2.0 / m - 1, 0, (i + j) % 2 == 0 ? paper : Look.Times(paper, .975)); for (int j = 0; j < m; j++) for (int i = 0; i < m; i++) { int a = at + j * (m + 1) + i, b = a + m + 1; Cover.Tri(a, b, a + 1); Cover.Tri(a + 1, b, b + 1); }
            void Ink(double wide, int rgb, params (double u, double v)[] p) { for (int i = 0; i + 1 < p.Length; i++) { double du = (p[i + 1].u - p[i].u) * w, dv = (p[i + 1].v - p[i].v) * h, l = Math.Sqrt(du * du + dv * dv) + 1e-9, nu = dv / l * wide / w, nv = -du / l * wide / h, eu = du / l * wide * .6 / w, ev = dv / l * wide * .6 / h; int b = V(p[i].u - nu - eu, p[i].v - nv - ev, .006, rgb); V(p[i].u + nu - eu, p[i].v + nv - ev, .006, rgb); V(p[i + 1].u - nu + eu, p[i + 1].v - nv + ev, .006, rgb); V(p[i + 1].u + nu + eu, p[i + 1].v + nv + ev, .006, rgb); Cover.Tri(b, b + 2, b + 1); Cover.Tri(b + 2, b + 3, b + 1); } }
            (double, double)[] Arc(double cu, double cv, double ru, double a0, double a1, int n, double grow = 0) { var o = new (double, double)[n + 1]; for (int i = 0; i <= n; i++) { double t = i / (double)n, a = a0 + (a1 - a0) * t, q = ru * (1 - grow * t); o[i] = (cu + Math.Cos(a) * q, cv + Math.Sin(a) * q * w / h); } return o; }
            const int blue = 0x8fb8e0, red = 0xe0607a, pen = 0x4a5a9a;
            if (style == 0) { for (int i = 0; i < 7; i++) { double v = -.68 + i * .22; Ink(.014, blue, (-.94, v), (0, v), (.94 - Math.Max(0, v) * .5, v)); } Ink(.014, red, (-.66, -.94), (-.66, 0), (-.66, .94)); } // ruled, for writing
            else if (style == 1) { for (int i = 0; i < 6; i++) { double q = -.75 + i * .3; Ink(.01, blue, (q, -.94), (q, 0), (q, .94 - Math.Max(0, q) * .7)); Ink(.01, blue, (-.94, q), (0, q), (.94 - Math.Max(0, q) * .7, q)); } }
            if (style == 1 || style == 2) switch ((no / 2) % 4) // drawn by a child with crayons
            {
                case 0: Ink(.035, 0xf2a53a, Arc(0, .1, .36, 0, 6.283, 12)); for (int i = 0; i < 8; i++) { double a = i * .785, k = w / h; Ink(.035, 0xf2a53a, (Math.Cos(a) * .5, .1 + Math.Sin(a) * .5 * k), (Math.Cos(a) * .7, .1 + Math.Sin(a) * .7 * k)); } Ink(.03, pen, Arc(0, .1, .2, .5, 2.64, 5)); Ink(.035, pen, (-.12, -.02), (-.12, .03)); Ink(.035, pen, (.12, -.02), (.12, .03)); break;
                case 1: Ink(.035, red, (-.45, .5), (-.45, -.05), (.45, -.05), (.45, .5), (-.45, .5)); Ink(.035, pen, (-.58, -.05), (0, -.55), (.58, -.05)); Ink(.03, pen, (-.1, .5), (-.1, .2), (.14, .2), (.14, .5)); break;
                case 2: Ink(.035, 0x5ab06a, Arc(0, 0, .62, 0, 17, 30, .9)); break;
                default: Ink(.035, red, (0, .55), (-.5, .02), (-.5, -.25), (-.25, -.42), (0, -.2), (.25, -.42), (.5, -.25), (.5, .02), (0, .55)); break;
            }
        }

        /* ---- crystal ---- */
        /// <summary>Six-sided columns of stone that end level with the ground, as if laid by a mason.</summary>
        void Columns(double x, double z, double r)
        {
            const double q = .44; double turn = Rnd(0, 1); int n = (int)(r / q); int g = GroundAt(x, z);
            for (int j = -n; j <= n; j++) for (int i = -n; i <= n; i++) { double u = (i + (j & 1) * .5) * q * 1.76, v = j * q * 1.52; if (Math.Sqrt(u * u + v * v) + Rnd(-.1, .55) > r) continue; double cx = x + u * Math.Cos(turn) - v * Math.Sin(turn), cz = z + u * Math.Sin(turn) + v * Math.Cos(turn); var o = new (double, double)[6]; for (int k = 0; k < 6; k++) { double a = turn + .5236 + k * 1.0472; o[k] = (cx + Math.Cos(a) * q * .95, cz + Math.Sin(a) * q * .95); } Flag(o, Rnd(.02, .07), Look.Mix(Look.Mix(0x8a7cc0, 0xcfc4ee, Rnd()), g, .3), .04); }
        }

        /* ---- fairies ---- */
        /// <summary>A ring of rich grass with small caps in it, sparks between them: here they danced.</summary>
        void FairyRing(double x, double z, double r, int no)
        {
            var path = new List<(double, double, double)>(); int g = GroundAt(x, z), deep = Look.Mix(g, 0x1f8a68, .6), pale = Look.Mix(g, 0xf4ffd0, .5); double p = Rnd(0, 6.283); for (int i = 0; i <= 22; i++) { double a = i * 2 * Math.PI / 22; double w = r * (1 + .05 * Math.Sin(3 * a + p)); path.Add((x + Math.Cos(a) * w, z + Math.Sin(a) * w, .3)); }
            Strip(path, new (double, double, int, double)[] { (-1.5, 0, -1, 0), (-.5, 0, pale, 0), (.15, 0, deep, 0), (1.3, 0.0, -1, 0) }, Shape.Turf, .012); int[] caps = { 0xff8ac8, 0xa98cff, 0xffb060, 0x7ad8ff };
            int many = (int)(r * 6.5); for (int i = 0; i < many; i++)
            {
                double a = (i + Rnd(-.25, .25)) * 2 * Math.PI / many + p, w = r * (1 + .05 * Math.Sin(3 * a + p)) + Rnd(-.1, .1), px = x + Math.Cos(a) * w, pz = z + Math.Sin(a) * w; if (i % 4 == 3) { Spark(px, pz, .035, 0xfff6b0); continue; }
                double h = Rnd(.1, .22), k = h * Rnd(.55, .8); int cap = caps[(no + i % 2) % 4], s = Cover.Count; for (int e = 0; e < 3; e++) { double b = e * 2.0944; Cover.Vertex(px + Math.Cos(b) * .022, 0, pz + Math.Sin(b) * .022, Math.Cos(b), 0, Math.Sin(b), 0xd8cfb8); Cover.Vertex(px + Math.Cos(b) * .016, h, pz + Math.Sin(b) * .016, Math.Cos(b), 0, Math.Sin(b), 0xfbf4e0); }
                for (int e = 0; e < 3; e++) { int u = s + e * 2, v = s + (e + 1) % 3 * 2; Cover.Tri(u, u + 1, v); Cover.Tri(v, u + 1, v + 1); }
                int top = Cover.Vertex(px, h + k * .62, pz, 0, 1, 0, Look.Mix(cap, 0xffffff, .35)); for (int e = 0; e < 6; e++) { double b = e * 1.0472; Cover.Vertex(px + Math.Cos(b) * k * .62, h + k * .38, pz + Math.Sin(b) * k * .62, Math.Cos(b) * .6, .8, Math.Sin(b) * .6, cap); Cover.Vertex(px + Math.Cos(b) * k, h - k * .05, pz + Math.Sin(b) * k, Math.Cos(b) * .9, .43, Math.Sin(b) * .9, Look.Times(cap, .82)); }
                for (int e = 0; e < 6; e++) { int u = top + 1 + e * 2, v = top + 1 + (e + 1) % 6 * 2; Cover.Tri(top, v, u); Cover.Tri(u, v, u + 1); Cover.Tri(v, v + 1, u + 1); }
            }
        }
        void Spark(double x, double z, double r, int rgb) { int a = Cover.Count; double y = Rnd(.06, .16); Cover.Vertex(x, y + r, z, 0, 1, 0, rgb, 1, 2); Cover.Vertex(x, y - r, z, 0, -1, 0, rgb, 1, 2); for (int i = 0; i < 4; i++) { double b = i * 1.5708; Cover.Vertex(x + Math.Cos(b) * r, y, z + Math.Sin(b) * r, Math.Cos(b), 0, Math.Sin(b), rgb, 1, 2); } for (int i = 0; i < 4; i++) { int u = a + 2 + i, v = a + 2 + (i + 1) % 4; Cover.Tri(a, v, u); Cover.Tri(a + 1, u, v); } }

        /* ---- the scrap yard ---- */
        /// <summary>Where a lorry went: two ruts with the print of its tyres.</summary>
        void Ruts(double x, double z, double r)
        {
            double a = Rnd(0, 6.283), bend = Rnd(-.09, .09), px = x - Math.Cos(a) * r, pz = z - Math.Sin(a) * r; var left = new List<(double x, double z, double w)>(); var right = new List<(double x, double z, double w)>(); int n = (int)(r * 2 / .5);
            void Rut(List<(double x, double z, double w)> p) { if (p.Count < 4) { p.Clear(); return; } int g = GroundAt(p[0].x, p[0].z), mud = Look.Mix(g, 0x4a3520, .5), rim = Look.Mix(g, 0xfff0d0, .22); p[0] = (p[0].x, p[0].z, .01); p[p.Count - 1] = (p[p.Count - 1].x, p[p.Count - 1].z, .01); Strip(p, new (double, double, int, double)[] { (-1.7, 0, -1, 0), (-1.05, .04, rim, -.2), (-.85, 0, mud, 0), (.85, 0, mud, 0), (1.05, .04, rim, .2), (1.7, 0.0, -1, 0) }, 0, .01);
                for (int i = 1; i + 2 < p.Count; i++) { double dx = p[i + 1].x - p[i].x, dz = p[i + 1].z - p[i].z; for (int e = 0; e < 2; e++) foreach (int sg in new[] { -1, 1 }) { double t = e * .5, bx = p[i].x + dx * t, bz = p[i].z + dz * t, l = Math.Sqrt(dx * dx + dz * dz), ux = dx / l, uz = dz / l, q = p[i].w; int b = Cover.Count, c = Look.Mix(g, 0x2e2014, .62); foreach (var (v, u) in new[] { (.06, .0), (.78, .13), (.06, .11), (.78, .24) }) Cover.Vertex(bx + ux * u - uz * v * sg * q, .0125, bz + uz * u + ux * v * sg * q, 0, 1, 0, c); if (sg > 0) { Cover.Tri(b, b + 1, b + 2); Cover.Tri(b + 2, b + 1, b + 3); } else { Cover.Tri(b, b + 2, b + 1); Cover.Tri(b + 2, b + 3, b + 1); } } } p.Clear(); }
            for (int i = 0; i <= n; i++) { foreach (var (p, sg) in new[] { (left, -1), (right, 1) }) { double qx = px - Math.Sin(a) * .8 * sg, qz = pz + Math.Cos(a) * .8 * sg; if (Plain(qx, qz) && f.HillY(qx, qz) <= 0) p.Add((qx, qz, .24)); else Rut(p); } px += Math.Cos(a) * .5; pz += Math.Sin(a) * .5; a += bend; } Rut(left); Rut(right);
        }
        /// <summary>Spilt oil: black, with the colours of the rainbow at the rim.</summary>
        void Oil(double x, double z, double r)
        {
            int g = GroundAt(x, z); var rings = new (double k, int rgb)[] { (.5, 0x2a2836), (.66, 0x54407a), (.75, 0x3a7a8a), (.83, 0x8a9a50), (.9, 0x8a5a48), (1.06, g) }; Rings(x, z, r, rings, 0x1e1c26, .014, null, 0);
        }
        /// <summary>Rings of colour round a spot, all of one uneven outline; high gives the height of each, if it is not flat.</summary>
        void Rings(double x, double z, double r, (double k, int rgb)[] rings, int middle, double y, double[] high, int kind)
        {
            const int n = 18; double p = Rnd(0, 6.283), q = Rnd(0, 6.283), e = Rnd(.06, .14); int m = Cover.Vertex(x, high == null ? y : high[0], z, 0, 1, 0, middle, 1, kind);
            for (int j = 0; j < rings.Length; j++) for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n, w = r * rings[j].k * (.9 + e * Math.Sin(2 * a + p) + .07 * Math.Sin(3 * a + q) + .03 * Math.Sin(5 * a)), lean = high == null ? 0 : Math.Min(.85, Math.Max(0, (high[j] - high[j + 1]) / (r * (rings[j].k - (j == 0 ? 0 : rings[j - 1].k))) * .9)); bool last = j == rings.Length - 1; Cover.Vertex(x + Math.Cos(a) * w, high == null ? last ? .008 : y : high[j + 1], z + Math.Sin(a) * w, Math.Cos(a) * lean, Math.Sqrt(1 - lean * lean), Math.Sin(a) * lean, rings[j].rgb, 1, last && kind != 0 ? 0 : kind); }
            for (int j = 0; j < rings.Length; j++) for (int i = 0; i < n; i++) { int k = (i + 1) % n, a = m + 1 + j * n; if (j == 0) Cover.Tri(m, a + k, a + i); else { Cover.Tri(a - n + i, a - n + k, a + i); Cover.Tri(a - n + k, a + k, a + i); } }
        }
        /// <summary>A rusty plate with a bolt in each corner.</summary>
        void Plate(double x, double z, double r)
        {
            double turn = Rnd(0, 3.14), co = Math.Cos(turn), si = Math.Sin(turn), a = r * .74, b = r * Rnd(.42, .62), k = .12; int iron = Look.Mix(Rnd() < .5 ? 0x8f97a0 : 0xa86a42, GroundAt(x, z), .15); (double x, double z) At(double p, double q) => (x + p * co - q * si, z + p * si + q * co);
            Flag(new[] { At(-a + k, -b), At(a - k, -b), At(a, -b + k), At(a, b - k), At(a - k, b), At(-a + k, b), At(-a, b - k), At(-a, -b + k) }, .05, iron, .08); foreach (var (p, q) in new[] { (-a + .16, -b + .16), (a - .16, -b + .16), (a - .16, b - .16), (-a + .16, b - .16) }) { var t = At(p, q); Disc(t.x, t.z, .055, .056, Look.Mix(iron, 0xffffff, .4), Look.Times(iron, .55), 6); }
            for (int i = 0; i < 2; i++) { var t = At(Rnd(-a * .5, a * .5), Rnd(-b * .4, b * .4)); Disc(t.x, t.z, Rnd(.12, .26), .053 + i * .002, Look.Mix(iron, 0x7a3a1c, .65), Look.Mix(iron, 0x7a3a1c, .2), 7); } // rust
        }

        /* ---- jelly and sweets ---- */
        /// <summary>A thick puddle with a round rim and a gleam.</summary>
        void Puddle(double x, double z, double r, int rgb, double h, int kind)
        {
            int g = GroundAt(x, z), lit = Look.Mix(rgb, 0xffffff, .3), low = Look.Times(rgb, .88); Rings(x, z, r, new[] { (.55, rgb), (.8, lit), (.92, rgb), (.98, low), (1.08, Look.Times(g, .87)), (1.2, g) }, Look.Mix(rgb, 0xffffff, .08), 0, new[] { h * .8, h * .84, h, h * .7, .012, .01, .007 }, kind);
            double a = 2.9; var path = new List<(double, double, double)>(); for (int i = 0; i <= 8; i++) { double b = a - .62 + i * .155; path.Add((x + Math.Cos(b) * r * .6, z + Math.Sin(b) * r * .6, .034 * r * Math.Sin(Math.PI * (i + .1) / 8.2) + .003)); } Strip(path, new (double, double, int, double)[] { (-1.0, 0, Look.Mix(rgb, 0xffffff, .75), 0), (1, 0.0, Look.Mix(rgb, 0xffffff, .75), 0) }, 0, h * .9 + .012);
        }
        static readonly (int a, int b)[] sweets = { (0xff5f8e, 0xfff6f2), (0x58b8f0, 0xfff6f2), (0xffb52e, 0xfff0c8), (0x8a5ad8, 0xf0d8ff), (0x50c080, 0xf2fff0) };
        /// <summary>A flat round sweet with a whirl in two colours, trodden into the ground.</summary>
        void Pinwheel(double x, double z, double r, int no)
        {
            r *= .8; var (c0, c1) = sweets[no % sweets.Length]; const int arms = 7, per = 2; int n = arms * 2 * per; double turn = Rnd(0, 6.283); double[] k = { .12, .36, .6, .82, .95 }, h = { .09, .088, .08, .066, .04 }; int g = GroundAt(x, z); Disc(x, z, r * .125, .092, c1, c1, 8);
            int at = Cover.Count; for (int e = 0; e < 2; e++) for (int j = 0; j < k.Length; j++) for (int i = 0; i <= n; i++) { double a = turn + i * 2 * Math.PI / n + k[j] * 1.9, lean = j < 3 ? .06 : j == 3 ? .3 : .7; Cover.Vertex(x + Math.Cos(a) * r * k[j], h[j], z + Math.Sin(a) * r * k[j], Math.Cos(a) * lean, Math.Sqrt(1 - lean * lean), Math.Sin(a) * lean, e == 0 ? c0 : c1); }
            for (int j = 0; j + 1 < k.Length; j++) for (int i = 0; i < n; i++) { int a = at + (i / per % 2) * k.Length * (n + 1) + j * (n + 1) + i, b = a + n + 1; Cover.Tri(a, a + 1, b); Cover.Tri(a + 1, b + 1, b); }
            at = Cover.Count; for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n; Cover.Vertex(x + Math.Cos(a) * r * .95, .04, z + Math.Sin(a) * r * .95, Math.Cos(a) * .9, .43, Math.Sin(a) * .9, c1); Cover.Vertex(x + Math.Cos(a) * r, .012, z + Math.Sin(a) * r, Math.Cos(a) * .9, .43, Math.Sin(a) * .9, Look.Times(g, .7)); Cover.Vertex(x + Math.Cos(a) * r * 1.16, .008, z + Math.Sin(a) * r * 1.16, 0, 1, 0, g); }
            for (int i = 0; i < n; i++) { int a = at + i * 3, b = at + (i + 1) % n * 3; for (int j = 0; j < 2; j++) { Cover.Tri(a + j, b + j, a + j + 1); Cover.Tri(b + j, b + j + 1, a + j + 1); } }
        }
    }
}
