using System;

namespace BattleSim.Core
{
    /// <summary>What drifts and flutters: a mote (snow, pollen, a spark), a leaf, a petal, a scrap of paper, a feather, a star cut out of foil.</summary>
    enum Scrap { Mote, Leaf, Petal, Paper, Feather, Star }

    /// <summary>Strokes the live drawings share (Fixtures, Conjured): rings, cords, tongues of flame, lightning, bees. All of them are solid shapes put into a Shape.</summary>
    static class Sketch
    {
        /// <summary>A number of its own for each i, 0 to 1, always the same.</summary>
        public static double H(int i, int k = 0) { double v = Math.Sin(i * 127.1 + k * 311.7) * 43758.5453; return v - Math.Floor(v); }

        /// <summary>A flat band on the ground from r0 to r1, from one bearing over so much of the circle.</summary>
        public static void Arc(Shape s, double x, double y, double z, double r0, double r1, double from, double span, int n, int rgb, int kind = 0)
        {
            int at = s.Count; for (int i = 0; i <= n; i++) { double a = from + span * i / n, c = Math.Cos(a), e = Math.Sin(a); s.Vertex(x + c * r0, y, z + e * r0, 0, 1, 0, rgb, 1, kind); s.Vertex(x + c * r1, y, z + e * r1, 0, 1, 0, rgb, 1, kind); }
            for (int i = 0; i < n; i++) { int a = at + i * 2; s.Tri(a, a + 2, a + 1); s.Tri(a + 2, a + 3, a + 1); }
        }

        /// <summary>A round patch on the ground, one colour in the middle and another at the edge.</summary>
        public static void Disc(Shape s, double x, double y, double z, double r, int n, int core, int edge, int kind = 0)
        {
            int m = s.Vertex(x, y, z, 0, 1, 0, core, 1, kind); for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n; s.Vertex(x + Math.Cos(a) * r, y, z + Math.Sin(a) * r, 0, 1, 0, edge, 1, kind); }
            for (int i = 0; i < n; i++) s.Tri(m, m + 1 + (i + 1) % n, m + 1 + i);
        }
        /// <summary>A crescent lying on the ground, pointed at both ends and fullest near the front one: r is its outer rim, w how wide it is there, edge and core its colours. It may rise to a crest and tremble (waver, so many lobes along it).</summary>
        public static void Sickle(Shape s, double x, double y, double z, double r, double w, double from, double span, int n, int edge, int core, int kind = 2, double rise = 0, double waver = 0, double lobes = 0, double phase = 0)
        {
            int at = s.Count;
            for (int i = 0; i <= n; i++)
            {
                double t = (double)i / n, f = Math.Pow(Math.Max(0, Math.Sin(Math.PI * Math.Pow(t, 1.5))), .7), a = from + span * t, c = Math.Cos(a), e = Math.Sin(a), o = Math.Max(0, r + waver * f * Math.Sin(lobes * 2 * Math.PI * t + phase)), m = Math.Max(0, o - w * f * .42), q = Math.Max(0, o - w * f);
                s.Vertex(x + c * q, y, z + e * q, 0, 1, 0, edge, 1, kind); s.Vertex(x + c * m, y + rise * f, z + e * m, 0, 1, 0, core, 1, kind); s.Vertex(x + c * o, y, z + e * o, 0, 1, 0, edge, 1, kind);
            }
            for (int i = 0; i < n; i++) for (int k = 0; k < 2; k++) { int a = at + i * 3 + k; s.Tri(a, a + 3, a + 1); s.Tri(a + 3, a + 4, a + 1); }
        }
        /// <summary>The rim of a place under a spell: crescents that chase one another round it.</summary>
        public static void Rim(Shape s, double x, double y, double z, double r, double w, int rgb, double turn, int kind = 2)
        {
            if (r < .05) return; int m = (int)Math.Max(3, Math.Min(16, Math.Round(r * 4.2))); double step = 2 * Math.PI / m; for (int i = 0; i < m; i++) Sickle(s, x, y, z, r, w * 1.7, turn + i * step, step * 1.22, 7, Look.Times(rgb, .82), Look.Mix(rgb, 0xffffff, .45), kind);
        }

        /// <summary>A round cord through n + 1 places (at: how far along, 0 to 1), as thick as wide says there.</summary>
        public static void Cord(Shape s, Func<double, (double x, double y, double z)> at, int n, Func<double, double> wide, int rgb, int kind = 0, int sides = 5)
        {
            int from = s.Count; for (int i = 0; i <= n; i++)
            {
                double u = i / (double)n; var p = at(u); var a = at(Math.Max(0, u - .5 / n)); var b = at(Math.Min(1, u + .5 / n)); double dx = b.x - a.x, dy = b.y - a.y, dz = b.z - a.z, l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9; dx /= l; dy /= l; dz /= l;
                double rx, ry, rz; if (Math.Abs(dy) > .93) { rx = 0; ry = -dz; rz = dy; } else { rx = dz; ry = 0; rz = -dx; } double q = Math.Sqrt(rx * rx + ry * ry + rz * rz) + 1e-9; rx /= q; ry /= q; rz /= q; double ux = dy * rz - dz * ry, uy = dz * rx - dx * rz, uz = dx * ry - dy * rx, w = wide(u);
                for (int k = 0; k < sides; k++) { double c = Math.Cos(k * 2 * Math.PI / sides), e = Math.Sin(k * 2 * Math.PI / sides), nx = rx * c + ux * e, ny = ry * c + uy * e, nz = rz * c + uz * e; s.Vertex(p.x + nx * w, p.y + ny * w, p.z + nz * w, nx, ny, nz, rgb, ny < -.3 ? .8 : 1, kind); }
            }
            for (int i = 0; i < n; i++) for (int k = 0; k < sides; k++) { int a = from + i * sides + k, b = from + i * sides + (k + 1) % sides; s.Tri(a, b, a + sides); s.Tri(b, b + sides, a + sides); }
        }
        /// <summary>A cord from one place to another that hangs by so much in the middle.</summary>
        public static void Rope(Shape s, double x0, double y0, double z0, double x1, double y1, double z1, double sag, double w, int rgb, int n = 6, int kind = 0, int sides = 4) =>
            Cord(s, u => (x0 + (x1 - x0) * u, y0 + (y1 - y0) * u - sag * 4 * u * (1 - u), z0 + (z1 - z0) * u), n, u => w, rgb, kind, sides);
        /// <summary>A ring of cord lying about (x, y, z).</summary>
        public static void Hoop(Shape s, double x, double y, double z, double r, double w, int rgb, int n = 14, int kind = 0, double tall = 0, double turn = 0) =>
            Cord(s, u => (x + Math.Cos(u * 2 * Math.PI) * r, y + tall * Math.Sin(u * 2 * Math.PI + turn), z + Math.Sin(u * 2 * Math.PI) * r), n, u => w, rgb, kind, 4);

        /// <summary>A bubble that swells on something thick: a smooth dome, bright on top, darker towards the brim it rises from.</summary>
        public static void Bubble(Shape s, double x, double y, double z, double r, double h, int top, int brim)
        {
            if (r < .02) return; const int n = 12, rows = 4; int at = s.Count;
            for (int k = 0; k < rows; k++) { double u = k / (double)rows, a = u * Math.PI / 2, w = Math.Cos(a) * r * (k == 0 ? 1.25 : 1), up = Math.Sin(a) * h; int col = Look.Mix(brim, top, u * u * 1.4 > 1 ? 1 : u * u * 1.4); for (int i = 0; i < n; i++) { double q = i * 2 * Math.PI / n; s.Vertex(x + Math.Cos(q) * w, y + up, z + Math.Sin(q) * w, Math.Cos(q) * Math.Cos(a), Math.Sin(a) + .1, Math.Sin(q) * Math.Cos(a), col, 1, 2); } }
            int tip = s.Vertex(x, y + h, z, 0, 1, 0, top, 1, 2); for (int k = 0; k < rows; k++) for (int i = 0; i < n; i++) { int a = at + k * n + i, b = at + k * n + (i + 1) % n; if (k == rows - 1) s.Tri(a, tip, b); else { s.Tri(a, a + n, b); s.Tri(b, a + n, b + n); } }
        }

        static readonly double[] Lick = { .6, .96, 1, .78, .5, .24, 0 };
        /// <summary>One tongue of flame, bright at the foot, darker towards the tip: it winds as it climbs, has edges like a blown leaf, and shreds tear off its tip.</summary>
        public static void Tongue(Shape s, double now, double x, double y, double z, double r, double h, int outer, int inner, double id)
        {
            const int n = 6; int at = s.Count; double seed = Math.Abs(Math.Sin(id * 12.9898) * 437.585), far = Math.Min(.8, .3 + h * .4) * r, tx = 0, tz = 0; seed -= Math.Floor(seed); for (int k = 0; k < Lick.Length; k++)
            {
                double u = k / (Lick.Length - 1.0), v = u * Math.Sqrt(u), w = Lick[k] * r; tx = Math.Sin(now * 7 - u * 4.6 + id) * far * v + (seed - .5) * r * v; tz = Math.Cos(now * 6.1 - u * 4.2 + id * 1.7) * far * v; int col = Look.Mix(inner, outer, Math.Max(0, Math.Min(1, u * 1.7 - .25)));
                for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n + u * 1.5 + now * .6 + id, e = w * (i % 3 == 0 ? 1.22 : .84); s.Vertex(x + tx + Math.Cos(a) * e, y + h * u, z + tz + Math.Sin(a) * e, Math.Cos(a), .3, Math.Sin(a), col, 1, 2); }
            }
            for (int k = 0; k + 1 < Lick.Length; k++) for (int i = 0; i < n; i++) { int a = at + k * n + i, b = at + k * n + (i + 1) % n; s.Tri(a, a + n, b); s.Tri(b, a + n, b + n); }
            double t = now * (1.5 + seed) + seed * 7; t -= Math.Floor(t); if (h > .45) Effects.Dart(s, x + tx * (1 + t), y + h * (.9 + .5 * t), z + tz * (1 + t), tx * .3, 1, tz * .3, r * .62 * (1 - t), r * .3 * (1 - t), Look.Mix(outer, inner, .35 * (1 - t)), 2);
        }

        /// <summary>A jagged bolt from one place to another.</summary>
        public static void Bolt(Shape s, double x0, double y0, double z0, double x1, double y1, double z1, int n, double wild, double w, int rgb, int seed)
        {
            double px = x0, py = y0, pz = z0; for (int i = 1; i <= n; i++)
            {
                double k = i / (double)n, q = i == n ? 0 : wild, x = x0 + (x1 - x0) * k + (H(seed, i) - .5) * 2 * q, y = y0 + (y1 - y0) * k + (H(seed, i + 20) - .5) * q * .6, z = z0 + (z1 - z0) * k + (H(seed, i + 40) - .5) * 2 * q, dx = x - px + 1e-6, dy = y - py, dz = z - pz, l = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                Effects.Dart(s, (x + px) / 2, (y + py) / 2, (z + pz) / 2, dx / l, dy / l, dz / l, l * .62, w, rgb, 2); px = x; py = y; pz = z;
            }
        }

        /// <summary>The j-th bee of a swarm, circling (x, z) at height y and r metres out.</summary>
        public static void Bee(Shape s, double now, double x, double y, double z, double r, int j, double size)
        {
            double way = j % 2 == 0 ? -1 : 1, a = now * (2 + j % 5 * .6) * way + j * 2.4, px = x + Math.Cos(a) * r, pz = z + Math.Sin(a) * r, dx = -Math.Sin(a) * way, dz = Math.Cos(a) * way; y += Math.Sin(now * 7 + j) * .15;
            Effects.Ball(s, px, y, pz, .085 * size, 0xffcf3a, 0); Effects.Ball(s, px - dx * .08 * size, y, pz - dz * .08 * size, .07 * size, 0x3a2c16, 0); s.Box(px, y + .09 * size, pz, .2 * size, .012, .07 * size, 0xffffff, a, .5 * Math.Sin(now * 60 + j));
        }

        static readonly int[] ends = { 0, 1 }, ups = { 2, 3 }, sides = { 4, 5 }, way = { -1, 1 };
        /// <summary>One of the light things, turned by a about its own x, by b about the upright and by c about its own z.</summary>
        public static void Bit(Shape s, Scrap form, double x, double y, double z, double a, double b, double c, double size, int rgb, bool glow = false)
        {
            double ca = Math.Cos(a), sa = Math.Sin(a), cb = Math.Cos(b), sb = Math.Sin(b), cc = Math.Cos(c), sc = Math.Sin(c); int at = s.Count;
            void V(double px, double py, double pz, double nx, double ny, double nz, int kind, double shade = 1)
            {
                double x1 = px * cc - py * sc, y1 = px * sc + py * cc, y2 = y1 * ca - pz * sa, z2 = y1 * sa + pz * ca, u1 = nx * cc - ny * sc, v1 = nx * sc + ny * cc, v2 = v1 * ca - nz * sa, w2 = v1 * sa + nz * ca;
                s.Vertex(x + (x1 * cb + z2 * sb) * size, y + y2 * size, z + (-x1 * sb + z2 * cb) * size, u1 * cb + w2 * sb, v2, -u1 * sb + w2 * cb, rgb, shade, kind);
            }
            switch (form)
            {
                case Scrap.Mote: { int k = glow ? 2 : 3; V(.5, 0, 0, 1, 0, 0, k); V(-.5, 0, 0, -1, 0, 0, k); V(0, .5, 0, 0, 1, 0, k); V(0, -.5, 0, 0, -1, 0, k); V(0, 0, .5, 0, 0, 1, k); V(0, 0, -.5, 0, 0, -1, k); foreach (int i in ends) foreach (int j in ups) foreach (int l in sides) s.Tri(at + i, at + j, at + l); break; }
                case Scrap.Paper: V(-.5, 0, -.32, 0, 1, 0, 0); V(.5, 0, -.32, 0, 1, 0, 0); V(.5, 0, .32, 0, 1, 0, 0); V(-.5, 0, .32, 0, 1, 0, 0); s.Tri(at, at + 2, at + 1); s.Tri(at, at + 3, at + 2); break;
                case Scrap.Star: { int k = glow ? 2 : 0; V(0, 0, 0, 0, 1, 0, k); for (int i = 0; i < 10; i++) { double q = i * Math.PI / 5, r = i % 2 == 0 ? .55 : .24; V(Math.Sin(q) * r, 0, Math.Cos(q) * r, 0, 1, 0, k); } for (int i = 0; i < 10; i++) s.Tri(at, at + 1 + i, at + 1 + (i + 1) % 10); break; }
                default: // a blade folded along its middle: long for a leaf, round for a petal, narrow for a feather
                    double wide = form == Scrap.Petal ? .4 : form == Scrap.Feather ? .16 : .27, bend = form == Scrap.Petal ? .18 : .1, n = Math.Sqrt(bend * bend + wide * wide);
                    foreach (int side in way) { int f = s.Count; double nx = -side * bend / n, ny = wide / n; V(0, 0, -.5, nx, ny, 0, 0, .86); V(side * wide, bend, -.12, nx, ny, 0, 0); V(side * wide * .8, bend * .8, .2, nx, ny, 0, 0); V(0, 0, .55, nx, ny, 0, 0, .92); s.Tri(f, f + 1, f + 2); s.Tri(f, f + 2, f + 3); }
                    break;
            }
        }
    }
}
