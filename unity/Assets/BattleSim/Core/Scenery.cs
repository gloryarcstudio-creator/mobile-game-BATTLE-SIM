using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// How a battle field looks: islands with soft grass and rocky cliffs, planked bridges, grass, flowers, trees of the look, ruins, rocks in the
    /// sea, clouds. Made of numbers alone (no Unity here), the same every time for the same field and look. Nothing in it changes the battle: the
    /// ground a fighter stands on is still Field.OnGround.
    /// </summary>
    public sealed partial class Scenery
    {
        /// <summary>Island tops, cliffs, bridges: shadows fall on them.</summary>
        public readonly Shape Ground = new Shape();
        /// <summary>Grass, flowers, pebbles: too small to cast shadows.</summary>
        public readonly Shape Cover = new Shape();
        /// <summary>Trees, stones, ruins, rails: they cast shadows.</summary>
        public readonly Shape Stand = new Shape();
        /// <summary>Far scenery behind the red side.</summary>
        public readonly Shape Far = new Shape();
        /// <summary>The sky: the inside of a ball round the camera, pale at the horizon.</summary>
        public readonly Shape Dome = new Shape();
        public const double DomeR = 240;
        /// <summary>Clouds, which drift.</summary>
        public readonly Shape Clouds = new Shape();
        public int Trees;

        /// <summary>How wide an island is at the sea, against its top: where the foam lies.</summary>
        public const double Foot = .95;
        /// <summary>How many triangles of trees and houses a field may bear; from there on only the lightest are put up.</summary>
        const int Weight = 42000;

        readonly Field f; readonly Look look; readonly PropData props; uint dice;
        readonly int lite, dark, soil;
        /// <summary>The ground faces the sun squarely, so its colours are laid on darker than they are named (less so for a pale place's).</summary>
        const double bright = .84;
        double Rnd() { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return dice / 4294967296.0; }
        double Rnd(double a, double b) => a + Rnd() * (b - a);

        /// <summary>open: a place kept clear of trees and stones, if there is one (the menu looks in from there).</summary>
        public Scenery(Field field, Look look, PropData props, Func<double, double, bool> open = null)
        {
            this.open = open;
            f = field; this.look = look; this.props = props; dice = 2166136261;
            foreach (char ch in field.Id + "/" + look.Id) dice = (dice ^ ch) * 16777619; if (dice == 0) dice = 1;
            lite = Look.Mix(look.Grass, 0xfff3b0, .2); dark = Look.Mix(look.Grass2, Look.Times(look.Grass, .8), Far2(look.Grass, look.Grass2) > 70 ? .82 : .5); soil = Look.Times(Look.Mix(look.Trunk, look.Cliff, .35), .82);
            for (int i = 0; i < f.Circles.Length; i++) Island(i);
            foreach (var h in f.Hills) Hill(h.x, h.z, h.rb, h.rm, h.rt, h.h1, h.h);
            foreach (var b in f.Bridges) { int g = Ground.Count, s = Stand.Count; Bridge(b); Ground.Recolour(g, c => look.Fit(c)); Stand.Recolour(s, c => look.Fit(c)); }
            foreach (var r in f.Ruins) if (props.Ruins.Count > 0) Stand.Add(props.Ruins[(int)(Rnd() * props.Ruins.Count)], r.x, 0, r.z, r.yaw, 1);
            foreach (var c in f.Circles) Dress(c);
            if (props.Far != null) Far.Add(props.Far, 0, -.4, 0, 0, 1);
            Sky();
        }

        static double Far2(int a, int b) { double r = (a >> 16 & 255) - (b >> 16 & 255), g = (a >> 8 & 255) - (b >> 8 & 255), l = (a & 255) - (b & 255); return Math.Sqrt(r * r + g * g + l * l); }

        /* ---- soft noise ---- */
        static double Hash(int x, int z) { uint h = (uint)(x * 374761393 + z * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffffff) / 16777216.0; }
        static double Noise(double x, double z)
        {
            int i = (int)Math.Floor(x), k = (int)Math.Floor(z); double u = x - i, v = z - k; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            return (Hash(i, k) * (1 - u) + Hash(i + 1, k) * u) * (1 - v) + (Hash(i, k + 1) * (1 - u) + Hash(i + 1, k + 1) * u) * v;
        }
        static double Step(double a, double b, double x) { x = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x); }

        /// <summary>The colour of the ground at a spot: wide soft patches of lighter and darker grass, bare earth where a bridge lands.</summary>
        public int GroundAt(double x, double z)
        {
            double n = Noise(x * .16 + 40, z * .16 + 11) * .68 + Noise(x * .43 + 7, z * .43 + 90) * .32, m = Noise(x * .9 + 3, z * .9 + 5);
            int c = Look.Mix(look.Grass, dark, Step(.50, .60, n) * .85); c = Look.Mix(c, lite, Step(.44, .34, n) * .8); c = Look.Times(c, bright * (.97 + .06 * m));
            foreach (var b in f.Bridges)
            {
                double dx = Math.Max(0, Math.Max(b.X0 + .4 - x, x - b.X1 + .4)), dz = Math.Max(0, Math.Max(b.Z0 - z, z - b.Z1)), d = Math.Sqrt(dx * dx + dz * dz);
                c = Look.Mix(c, Look.Mix(soil, look.Grass, .35), .75 * Step(3.6, .4, d + m * 1.6));
            }
            return c;
        }

        bool Covered(double x, double z, int me, double pad)
        {
            for (int i = 0; i < f.Circles.Length; i++) { var o = f.Circles[i]; if (i != me && (x - o.X) * (x - o.X) + (z - o.Z) * (z - o.Z) < (o.R - pad) * (o.R - pad)) return true; }
            return false;
        }
        static bool Near(Area a, double x, double z, double pad) => x > a.X0 - pad && x < a.X1 + pad && z > a.Z0 - pad && z < a.Z1 + pad;
        static bool Near(double x, double z, double cx, double cz, double r) => (x - cx) * (x - cx) + (z - cz) * (z - cz) < r * r;

        /* ---- an island ---- */
        void Island(int me)
        {
            var c = f.Circles[me]; double r = c.R, y0 = -.003 * me; int rings = Math.Max(5, (int)Math.Round(r / .85)); var g = Ground;
            double Edge(double a) => r + .06 + .3 * Noise(Math.Cos(a) * r * .5 + 20, Math.Sin(a) * r * .5 + 20 + me * 9); // never inside the ground one can stand on
            /* the top: rings of six more triangles each */
            int start = g.Vertex(c.X, y0, c.Z, 0, 1, 0, GroundAt(c.X, c.Z), 1, Shape.Turf), prev = start, rim = 0; int around = rings * 6;
            for (int k = 1; k <= rings; k++)
            {
                int n = k * 6, row = g.Count;
                for (int i = 0; i < n; i++)
                {
                    double a = i * 2 * Math.PI / n, d = k == rings ? Edge(a) : r * k / rings, x = c.X + Math.Cos(a) * d, z = c.Z + Math.Sin(a) * d; int col = GroundAt(x, z);
                    if (k == rings && !Covered(x, z, me, .3)) col = Look.Mix(col, lite, .55); g.Vertex(x, y0, z, 0, 1, 0, col, 1, Shape.Turf);
                }
                for (int s = 0; s < 6; s++)
                    for (int j = 0; j < k; j++)
                    {
                        int o0 = row + (s * k + j) % n, o1 = row + (s * k + j + 1) % n, i0 = k == 1 ? start : prev + (s * (k - 1) + j) % (n - 6), i1 = k == 1 ? start : prev + (s * (k - 1) + j + 1) % (n - 6);
                        g.Tri(i0, o1, o0); if (j < k - 1) g.Tri(i0, i1, o1);
                    }
                prev = row; if (k == rings) rim = row;
            }
            /* the lip of turf that hangs over the edge */
            double[] hang = new double[around]; bool[] shut = new bool[around];
            for (int i = 0; i < around; i++)
            {
                double a = i * 2 * Math.PI / around, d = Edge(a), x = c.X + Math.Cos(a) * d, z = c.Z + Math.Sin(a) * d; shut[i] = Covered(x, z, me, .9);
                hang[i] = .34 + .5 * Math.Pow(Noise(a * r * .9 + 5, me * 7.7), 1.5) + (Hash(i, me) > .72 ? .28 : 0);
            }
            var lip = new (double d, double y, double ny, double sh)[] { (0, 0, .92, 1), (.13, -.1, .5, 1), (.15, -.5, .05, .85), (.04, -1, -.3, .6) };
            int at = g.Count;
            foreach (var q in lip)
                for (int i = 0; i < around; i++)
                {
                    double a = i * 2 * Math.PI / around, d = Edge(a) + q.d, nr = Math.Sqrt(1 - q.ny * q.ny), x = c.X + Math.Cos(a) * d, z = c.Z + Math.Sin(a) * d; int col = Look.Mix(GroundAt(x, z), lite, .5);
                    g.Vertex(x, y0 + q.y * (q.y < -.2 ? hang[i] : 1), z, Math.Cos(a) * nr, q.ny, Math.Sin(a) * nr, q.y < -.3 ? Look.Mix(col, look.Grass2, .7) : col, q.sh, Shape.Turf);
                }
            for (int k = 0; k + 1 < lip.Length; k++)
                for (int i = 0; i < around; i++)
                {
                    int j = (i + 1) % around; if (shut[i] && shut[j]) continue; int a = at + k * around + i, b = at + k * around + j; g.Tri(a, b, a + around); g.Tri(b, b + around, a + around);
                }
            Cliff(c, me, y0);
        }

        /* the rock below: a dark wall with earth at the top, and slabs of rock that stand before it in two tiers, each with a ledge of its own */
        void Cliff(Circle c, int me, double y0)
        {
            double r = c.R, far = Math.Min(1.2, .45 + r * .035); int n = Math.Max(14, (int)Math.Round(r * 1.7));
            var rows = new (double y, double d, double tone)[] { (-.25, -.12, 0), (-1.3, -.3, 0), (-1.35, -1.2 * far, .66), (-15, -1.3 * far, .5) };
            double[] At(double a, double d, double y) => new[] { c.X + Math.Cos(a) * d, y, c.Z + Math.Sin(a) * d };
            for (int k = 0; k + 1 < rows.Length; k++)
                for (int i = 0; i < n; i++)
                {
                    double a0 = i * 2 * Math.PI / n, a1 = (i + 1) * 2 * Math.PI / n; double[] a = At(a0, r + rows[k].d, rows[k].y), b = At(a1, r + rows[k].d, rows[k].y), d = At(a0, r + rows[k + 1].d, rows[k + 1].y), e = At(a1, r + rows[k + 1].d, rows[k + 1].y);
                    if (Covered(a[0], a[2], me, 1.2) && Covered(b[0], b[2], me, 1.2)) continue; double v = .92 + .16 * Hash(i + 11, k + me * 3), up = k == 0 ? .5 : .8, dn = k == 0 ? .8 : .7; bool fire = k > 1 && look.Id == "volcano" && Hash(i, me + 60) > .45; int col = k == 0 ? Look.Times(soil, v) : fire ? Look.Mix(0xff7a1e, 0xc8321a, Hash(i, k + 5)) : Look.Times(look.Cliff, rows[k + 1].tone * v); int lit = fire ? 2 : 0; // the fire shows between the slabs
                    Ground.Facet(a, b, e, col, up, up, dn, c.X, (a[1] + d[1]) / 2, c.Z, lit); Ground.Facet(a, e, d, col, up, dn, dn, c.X, (a[1] + d[1]) / 2, c.Z, lit);
                }
            for (int tier = 0; tier < 2; tier++)
            {
                double wide = tier == 0 ? 3.3 : 4.9; int m = Math.Max(7, (int)Math.Round(2 * Math.PI * r / wide)), own = me * 97 + tier * 41;
                for (int i = 0; i < m; i++)
                {
                    double A(int q) => (q + tier * .5 + (Hash((q + m) % m, own) - .5) * .55) * 2 * Math.PI / m; double a0 = A(i) - .02, a1 = A(i + 1) + .02, w = a1 - a0, p = Hash(i, own + 1), h = Hash(i, own + 2);
                    double[] g0 = At(a0, r, 0), g1 = At(a1, r, 0); if (Covered(g0[0], g0[2], me, 1.2) && Covered(g1[0], g1[2], me, 1.2)) continue;
                    double top = tier == 0 ? -1.25 - 1.9 * h * h : -4.6 - 4.4 * h, foot = tier == 0 ? -9.8 - 1.5 * p : -15, outer = tier == 0 ? r + .1 - p * .95 * far : r + .4 - p * 1.05 * far, inner = r - 1.9 * far, kink = top + (foot - top) * (.35 + .3 * Hash(i, own + 3));
                    var lay = new (double y, double d)[] { (top, -.3 * far), (top - .42, 0), (kink, .16 * far * (Hash(i, own + 4) - .3)), (foot, (tier == 0 ? -.5 : .25) * far) }; var P = new double[4][][];
                    for (int k = 0; k < 4; k++)
                    {
                        double cut = .17 + .12 * Hash(i, own + 5 + k), cut2 = .17 + .12 * Hash(i, own + 9 + k), slant = (Hash(i, own + 13) - .5) * .5, tilt = k < 2 ? (Hash(i, own + 14) - .5) * .5 : 0, d = outer + lay[k].d, y = lay[k].y;
                        P[k] = new[] { At(a0, inner, y - tilt), At(a0 + w * cut, d + slant * far, y - tilt * .5), At(a1 - w * cut2, d - slant * far, y + tilt * .5), At(a1, inner, y + tilt) };
                    }
                    double[] mid = At((a0 + a1) / 2, inner - 1, (top + foot) / 2); double v = .9 + .2 * Hash(i, own + 15), pick = Hash(i, own + 17); int stone = look.Cliff, kind = 0;
                    switch (look.Id) // what the place is made of shows in its rock
                    {
                        case "candy": if (pick > .55) stone = pick > .78 ? 0xffb9d2 : 0xf3d9b0; break;
                        case "crystal": if (pick > .6) { stone = pick > .8 ? 0xb892f0 : 0x8fb4f4; kind = 6; } break;
                        case "glacier": if (pick > .35) { stone = pick > .7 ? 0xa8e0f8 : 0x7cc4ec; kind = 6; } break;
                        case "frost": if (pick > .75) { stone = 0x9cd4f2; kind = 6; } break;
                        case "jelly": kind = 5; if (pick > .5) stone = pick > .75 ? 0x8ee0b0 : 0xf0a0c8; break;
                        case "paper": if (pick > .6) stone = pick > .8 ? 0xf2c0b4 : 0xc4dcec; break;
                    }
                    for (int k = 0; k < 3; k++)
                        for (int q = 0; q < 3; q++)
                        {
                            double hy = (lay[k].y + lay[k + 1].y) / 2, tone = (1.1 + (hy * .4 + (top + foot) * .3) * .026) * v * (q == 1 ? 1 : .94) * (k == 0 ? 1.12 : k == 2 ? .97 : 1), low = k == 2 ? .72 : 1; int col = Look.Times(stone, tone); if (hy < -11) col = look.Sea == 3 ? Look.Mix(col, 0xff6a1a, .38) : look.Sea == 4 ? Look.Mix(col, 0xf4f7ff, .55) : Look.Mix(col, Look.Times(look.Water, .55), .3); /* wet, or lit by the lava, or in the mist */ double sl = q == 0 ? .6 : 1, sr = q == 2 ? .6 : 1;
                            Ground.Facet(P[k][q], P[k][q + 1], P[k + 1][q + 1], col, sl, sr, sr * low, mid[0], hy, mid[2], kind); Ground.Facet(P[k][q], P[k + 1][q + 1], P[k + 1][q], col, sl, sr * low, sl * low, mid[0], hy, mid[2], kind);
                        }
                    int cap = Look.Mix(look.Grass, look.Grass2, .3 + .5 * Hash(i, own + 16)); foreach (int q in new[] { 1, 2 }) Ground.Facet(P[0][0], P[0][q], P[0][q + 1], cap, .6, q == 1 ? .95 : .95, q == 1 ? .95 : .6, mid[0], top - 9, mid[2]);
                    Dress(P, mid[0], mid[2], stone, v, own, i, tier, kind, c.X, c.Z);
                }
            }
            /* vines from the rim */
            for (int i = 0, m = (int)Math.Round(r * 1.1); i < m; i++)
            {
                double a = Rnd(0, 6.283), x = c.X + Math.Cos(a) * (r + .3), z = c.Z + Math.Sin(a) * (r + .3); if (Covered(x, z, me, -.4) || Crossed(x, z, 2)) continue;
                double len = Rnd(1.2, 4), y = -.5; int leaf = look.Leaves[(int)(Rnd() * look.Leaves.Length)];
                int bead = 0; for (double t = 0; t < len; t += .36) { double w = .26 * (1 - .6 * t / len), sw = Math.Sin(t * 1.7 + i) * .12 + (bead++ % 2 == 0 ? .09 : -.09); Tuft(Ground, x + Math.Cos(a) * .14 - Math.Sin(a) * sw, y - t, z + Math.Sin(a) * .14 + Math.Cos(a) * sw, w, w * .9, Look.Times(leaf, .8 + .25 * Rnd())); }
            }
            /* rocks standing in the sea round about */
            for (int i = 0, m = (int)Math.Max(2, Math.Round(r / 4)), tries = 0; i < m && tries < 40; tries++)
            {
                double a = Rnd(0, 6.283), d = r + Rnd(1.2, 6), x = c.X + Math.Cos(a) * d, z = c.Z + Math.Sin(a) * d; if (Covered(x, z, me, -2.5) || Crossed(x, z, 3)) continue; i++;
                double s = Rnd(.8, 2.2); Rock(Ground, x, Battle.WaterY + s * .1, z, s, s * Rnd(.8, 1.7), s * Rnd(.8, 1.1), Look.Times(look.Cliff, Rnd(.72, .95)), s > 1.5, s < 1.4);
            }
        }
        bool Crossed(double x, double z, double pad) => f.Bridges.Any(b => Near(b, x, z, pad)) || f.Fords.Any(b => Near(b, x, z, pad)) || f.Ice.Any(b => Near(b, x, z, pad)) || f.Lava.Any(b => Near(b, x, z, pad + 2)) || f.Rings.Any(g => x * x + z * z < (g.r1 + pad) * (g.r1 + pad));

        /// <summary>A lump of eight facets with soft normals: a tuft of leaves, a berry.</summary>
        static void Tuft(Shape s, double x, double y, double z, double w, double h, int rgb, double shade = 1)
        {
            int t = s.Vertex(x, y + h, z, 0, 1, 0, Look.Mix(rgb, 0xffffff, .12), shade), b = s.Vertex(x, y - h, z, 0, -1, 0, rgb, shade * .55), m = s.Count;
            for (int i = 0; i < 4; i++) s.Vertex(x + (i == 0 ? w : i == 2 ? -w : 0), y, z + (i == 1 ? w : i == 3 ? -w : 0), i == 0 ? 1 : i == 2 ? -1 : 0, .2, i == 1 ? 1 : i == 3 ? -1 : 0, rgb, shade * .85);
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; s.Tri(t, m + j, m + i); s.Tri(b, m + i, m + j); }
        }

        static readonly double[][] ico = Ico();
        internal static double[][] Ico()
        {
            double p = (1 + Math.Sqrt(5)) / 2; var v = new[] { new[] { -1, p, 0 }, new[] { 1, p, 0 }, new[] { -1, -p, 0 }, new[] { 1, -p, 0 }, new[] { 0, -1, p }, new[] { 0, 1, p }, new[] { 0, -1, -p }, new[] { 0, 1, -p }, new[] { p, 0, -1 }, new[] { p, 0, 1 }, new[] { -p, 0, -1 }, new[] { -p, 0, 1 } };
            foreach (var q in v) { double l = Math.Sqrt(q[0] * q[0] + q[1] * q[1] + q[2] * q[2]); q[0] /= l; q[1] /= l; q[2] /= l; } return v;
        }
        internal static readonly int[] IcoFaces = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };

        /// <summary>A stone of flat facets with worn corners, sunk a little; a big one may wear grass on its crown.</summary>
        void Rock(Shape s, double x, double y, double z, double w, double h, double d, int rgb, bool green = false, bool small = false)
        {
            double yaw = Rnd(0, 6.283), c = Math.Cos(yaw), n = Math.Sin(yaw); int seed = (int)(Rnd() * 9999);
            double[] P(double a, double b, double e)
            {
                double l = Math.Sqrt(a * a + b * b + e * e); a /= l; b /= l; e /= l; double k = .82 + .36 * Hash((int)Math.Round(a * 50) + seed, (int)Math.Round(b * 50) * 57 + (int)Math.Round(e * 50)); if (b > .45) b = .45 + (b - .45) * .45; // a flat crown
                double X = a * k * w, Y = b * k * h, Z = e * k * d; return new[] { x + X * c + Z * n, y + Math.Max(Y, -.25 * h), z - X * n + Z * c };
            }
            for (int i = 0; i < IcoFaces.Length; i += 3)
            {
                double[] A = ico[IcoFaces[i]], B = ico[IcoFaces[i + 1]], C = ico[IcoFaces[i + 2]]; if (A[1] + B[1] + C[1] < -1.4) continue;
                void F(double[] p, double[] q, double[] r)
                {
                    double up = (p[1] + q[1] + r[1]) / 3; int col = Look.Times(rgb, .9 + .2 * Hash(i + seed, (int)Math.Round(up * 90))); if (green && up > .4) col = Look.Mix(col, look.Grass, .8);
                    double S(double[] v) => v[1] < -.2 ? .55 : v[1] < .2 ? .85 : 1; s.Facet(P(p[0], p[1], p[2]), P(q[0], q[1], q[2]), P(r[0], r[1], r[2]), col, S(p), S(q), S(r), x, y, z);
                }
                if (small) { F(A, B, C); continue; }
                double[] M(double[] p, double[] q) { double a = p[0] + q[0], b = p[1] + q[1], e = p[2] + q[2], l = Math.Sqrt(a * a + b * b + e * e); return new[] { a / l, b / l, e / l }; }
                double[] ab = M(A, B), bc = M(B, C), ca = M(C, A); F(A, ab, ca); F(B, bc, ab); F(C, ca, bc); F(ab, bc, ca);
            }
        }

        /* ---- a terraced hill ---- */
        void Hill(double x, double z, double rb, double rm, double rt, double h1, double h)
        {
            const int n = 64; var g = Ground; double p = Hash((int)(x * 10), (int)(z * 10)) * 6.283; // never flat rings: every edge wanders a little
            double Wander(double a, double k) => k * (.55 * Math.Sin(a * 3 + p) + .45 * Math.Sin(a * 5 - p * 2) + .3 * Math.Sin(a * 9 + p * 3));
            var rows = new (double r, double y, double up, double tone, double way)[] { (rb + .95, .006, 1, 1, .05), (rb + .22, .012, .95, .8, .1), (rb - .1, h1 * .16, .56, .74, .08), (rm + .16, h1 * .88, .58, .86, .08), (rm - .06, h1 + .02, .95, 1.16, .08), (rm - .3, h1 + .05, .9, 1, .08), (rt + .24, h * .9, .6, .84, .08), (rt - .06, h, .98, 1.2, .08), (rt * .6, h, 1, 1.08, 0) }; int at = g.Count, earth = Look.Mix(soil, look.Cliff, .35);
            foreach (var q in rows) for (int i = 0; i < n; i++)
            {
                double a = i * 2 * Math.PI / n, w = Math.Sqrt(1 - q.up * q.up), r = q.r + Wander(a, q.way), px = x + Math.Cos(a) * r, pz = z + Math.Sin(a) * r; if (!f.OnGround(px, pz)) { px = x + Math.Cos(a) * rb; pz = z + Math.Sin(a) * rb; }
                double bare = q.up > .8 ? 0 : Step(.5, .64, Noise(Math.Cos(a) * 3.1 + p, Math.Sin(a) * 3.1 + q.y)) * .75; int col = Look.Mix(Look.Times(GroundAt(px, pz), q.tone), earth, bare); g.Vertex(px, q.y, pz, Math.Cos(a) * w, q.up, Math.Sin(a) * w, col, q.up < .8 ? .8 : 1, Shape.Turf);
            }
            int mid = g.Vertex(x, h, z, 0, 1, 0, Look.Times(GroundAt(x, z), 1.05), 1, Shape.Turf);
            for (int k = 0; k + 1 < rows.Length; k++) for (int i = 0; i < n; i++) { int j = (i + 1) % n, a = at + k * n + i, b = at + k * n + j; g.Tri(a, a + n, b); g.Tri(b, a + n, b + n); }
            for (int i = 0; i < n; i++) g.Tri(mid, at + (rows.Length - 1) * n + (i + 1) % n, at + (rows.Length - 1) * n + i);
            /* ribs of rock in both steps, grass hanging over their brows */
            foreach (var (r, many) in new[] { (rb - .34, 17), (rm - .36, 11) }) // sunk so far that they come up to a shin at most
                for (int i = 0; i < many; i++) { double u = Hash(i + many * 7, (int)(p * 99)), a = (i + .75 * u) * 2 * Math.PI / many, w = .2 + .2 * Hash(i, (int)(p * 77) + many), px = x + Math.Cos(a) * r, pz = z + Math.Sin(a) * r; if (u < .2) continue; Rock(Stand, px, f.HillY(px, pz) - .06 - w * .3, pz, w * 1.2, .3, w, Look.Mix(look.Rock, look.Cliff, u), u > .6); }
            for (int i = 0; i < 26; i++) { double u = Hash(i, (int)(p * 55)), a = (i + u) * 2 * Math.PI / 26, r = i % 2 == 0 ? rt - .02 : rm + .02; brows.Add((x + Math.Cos(a) * r, z + Math.Sin(a) * r, .6 + .5 * u)); }
        }
        /// <summary>Where grass hangs over the brow of a hill.</summary>
        readonly List<(double x, double z, double s)> brows = new List<(double, double, double)>();

        /* ---- a bridge of planks on two beams, posts and sagging ropes ---- */
        void Bridge(Area b)
        {
            double w = b.X1 - b.X0, cx = (b.X0 + b.X1) / 2; int wood = 0x9b6a43, boards = (int)Math.Ceiling((b.Z1 - b.Z0 - .05) / .6); double wide = f.Draw ? .6 : (b.Z1 - b.Z0) / boards; // a whole number of boards from bank to bank
            for (int i = 0; i < boards; i++)
            {
                double z = b.Z0 + i * wide; if (f.Draw && Math.Abs(z + .3) < Field.DbGap + .2) continue; // no deck over a drawbridge's gap
                Ground.Box(cx + Rnd(-.06, .06), -.066 + Rnd(-.012, .012), z + wide / 2, w + Rnd(.2, .5), .17, wide - .07, Look.Times(wood, Rnd(.86, 1.12)), Rnd(-.03, .03), 0, Rnd(-.004, .004));
            }
            if (f.Draw)
            {
                foreach (int s in new[] { -1, 1 }) // the landings: dark joists under the boards, a beam at each side and a stone sill where the grass begins
                {
                    double z0 = Field.DbGap - .05, z1 = b.Z1 + .1, z = s * (z0 + z1) / 2; Ground.Box(cx, -.1, z, w + .1, .2, z1 - z0, 0x4a3222); foreach (int q in new[] { -1, 1 }) Ground.Box(cx + q * (w / 2 + .12), .03, z, .24, .2, z1 - z0 + .1, 0x6b4630);
                    for (int k = 0; k < 6; k++) { double l = (w + .7) / 6; Ground.Box(cx - (w + .7) / 2 + (k + .5) * l, .0, s * (z1 + .2), l - .05, .16 + Rnd(-.02, .03), .46, Look.Mix(0x9d9488, 0x7a7166, Rnd(0, 1)), Rnd(-.04, .04)); }
                }
                return;
            }
            foreach (double x in new[] { b.X0 + .3, b.X1 - .3 }) Ground.Box(x, -.32, (b.Z0 + b.Z1) / 2, .26, .3, b.Z1 - b.Z0 + .6, 0x6b4630, 0, 0, 0, .8);
            int posts = Math.Max(1, (int)Math.Round((b.Z1 - b.Z0 - .8) / 2.3)); double gap = (b.Z1 - b.Z0 - .8) / posts;
            foreach (double x in new[] { b.X0 - .12, b.X1 + .12 })
                for (int i = 0; i <= posts; i++)
                {
                    double z = b.Z0 + .4 + i * gap, yaw = Rnd(-.1, .1), roll = Rnd(-.03, .03); bool last = i == 0 || i == posts;
                    Stand.Box(x, last ? .5 : .4, z, last ? .25 : .19, last ? 1.45 : 1.25, last ? .25 : .19, 0x6b4630, yaw, 0, roll);
                    if (last) Lantern(x, 1.2, z, yaw); else Stand.Box(x, 1.05, z, .26, .1, .26, 0x8a5b38);
                    foreach (double y in new[] { .92, .5 }) { Stand.Box(x, y, z, last ? .31 : .25, .11, last ? .31 : .25, 0xb8935f, yaw, 0, roll); if (i < posts) Rope(x, y, z, z + gap, .16); } // each rope is wound round its post
                }
            uint kept = dice; Deck(b, w, cx, boards); dice = kept; // what grows on the islands does not change with what the deck is made of
        }
        /// <summary>A lantern on the corner post of a bridge: a foot, a flame behind glass between four bars, a pointed roof.</summary>
        void Lantern(double x, double y, double z, double yaw)
        {
            const int iron = 0x3b3a40; double c = Math.Cos(yaw), s = Math.Sin(yaw); Stand.Box(x, y + .04, z, .32, .07, .32, iron, yaw); Stand.Box(x, y + .2, z, .17, .26, .17, 0xffc766, yaw, 0, 0, 1, 1, 2);
            foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) { double u = i * .11, v = j * .11; Stand.Box(x + u * c + v * s, y + .2, z - u * s + v * c, .045, .28, .045, iron, yaw); }
            for (int k = 0; k < 4; k++)
            {
                double a = yaw + k * Math.PI / 2 + Math.PI / 4, q = a + Math.PI / 2, r = .25, h = y + .33;
                Stand.Facet(x + Math.Cos(a) * r, h, z + Math.Sin(a) * r, x + Math.Cos(q) * r, h, z + Math.Sin(q) * r, x, h + .2, z, 0x4d4b54, .85, .85, 1.1, x, h, z); Stand.Facet(x + Math.Cos(a) * r, h, z + Math.Sin(a) * r, x + Math.Cos(q) * r, h, z + Math.Sin(q) * r, x, h, z, iron, .6, .6, .6, x, h + 1, z);
            }
        }
        /// <summary>What makes boards a deck: dark joists in the gaps, nails, grain and a mended place here and there, a log along each side, stones where the grass begins.</summary>
        void Deck(Area b, double w, double cx, int boards)
        {
            double mid = (b.Z0 + b.Z1) / 2, top = .032; Ground.Box(cx, -.062, mid, w + .06, .13, b.Z1 - b.Z0 - .02, 0x3f2b1d);
            void Flat(double x, double z, double wide, double deep, double yaw, int rgb)
            {
                double c = Math.Cos(yaw), s = Math.Sin(yaw), a = wide / 2, d = deep / 2, x0 = -a * c - d * s, z0 = a * s - d * c, x1 = a * c - d * s, z1 = -a * s - d * c;
                Ground.Facet(x + x0, top, z + z0, x + x1, top, z + z1, x - x0, top, z - z0, rgb, 1, 1, 1, x, -1, z); Ground.Facet(x + x0, top, z + z0, x - x0, top, z - z0, x - x1, top, z - z1, rgb, 1, 1, 1, x, -1, z);
            }
            for (int i = 0; i < boards; i++)
            {
                double z = b.Z0 + (i + .5) * (b.Z1 - b.Z0) / boards;
                foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) Flat(cx + s * (w / 2 - .3), z + q * .13, .07, .07, .78, 0x3a2a22);
                if (Rnd() < .6) Flat(cx + Rnd(-.3, .3) * w, z + Rnd(-.13, .13), Rnd(.5, 1.3), .028, Rnd(-.02, .02), 0x6f4729);
                if (Rnd() < .35) Flat(cx + Rnd(-.38, .38) * w, z, .035, .5, 0, 0x4a3222); // two boards meet
                if (Rnd() < .25) { double x = cx + Rnd(-.35, .35) * w; Flat(x, z + Rnd(-.1, .1), .13, .09, 0, 0x6f4729); }
            }
            foreach (int s in new[] { -1, 1 })
            {
                double x = cx + s * (w / 2 + .12); Ground.Box(x, .07, mid, .17, .15, b.Z1 - b.Z0 - .3, 0x7d5235);
                int n = (int)Math.Round((w + .9) / .8); double l = (w + .9) / n, z = s * (b.Z1 - mid + .26) + mid;
                for (int k = 0; k < n; k++) Ground.Box(cx - (w + .9) / 2 + (k + .5) * l, -.01, z + Rnd(-.05, .05), l * Rnd(.84, .95), .16 + Rnd(-.02, .03), Rnd(.42, .56), Look.Mix(0xa39a8d, 0x7a7166, Rnd(0, 1)), Rnd(-.08, .08));
            }
        }
        void Rope(double x, double y, double z0, double z1, double sag)
        {
            const int n = 6; int at = Stand.Count; for (int i = 0; i <= n; i++) { double t = i / (double)n, yy = y - sag * 4 * t * (1 - t); for (int k = 0; k < 4; k++) { double a = k * Math.PI / 2; Stand.Vertex(x + Math.Cos(a) * .035, yy + Math.Sin(a) * .035, z0 + (z1 - z0) * t, Math.Cos(a), Math.Sin(a), 0, 0xc9a77a, .9); } }
            for (int i = 0; i < n; i++) for (int k = 0; k < 4; k++) { int a = at + i * 4 + k, b = at + i * 4 + (k + 1) % 4; Stand.Tri(a, b, a + 4); Stand.Tri(b, b + 4, a + 4); }
        }

        /* ---- what grows and lies on an island ---- */
        bool OnRing(double x, double z) { double r = Math.Sqrt(x * x + z * z); return f.Rings.Any(g => r >= g.r0 - .2 && r < g.r1); }
        IEnumerable<(double x, double z)> Solid() => f.RuinBlockers().Concat(f.PropBlockers()).Concat(f.PropBlockers2());
        readonly List<(double x, double z, double r)> taken = new List<(double x, double z, double r)>(); // by trees and rocks: where, and how broad they are at the foot
        /// <summary>Bare firm ground, with no tree, rock or thing of the field's own on it: room for the small folk (Critters).</summary>
        public bool Quiet(double x, double z) { if (!Plain(x, z)) return false; foreach (var q in taken) if (Near(x, z, q.x, q.z, q.r + .4)) return false; return true; }
        bool Plain(double x, double z)
        {
            if (!f.OnGround(x, z) || OnRing(x, z)) return false;
            foreach (var a in f.Fords) if (a.Contains(x, z)) return false; foreach (var a in f.Ice) if (a.Contains(x, z)) return false; foreach (var b in f.Bridges) if (Near(b, x, z, .5)) return false;
            foreach (var l in f.Lakes) if (Near(x, z, l.x, l.z, l.r + .6)) return false; foreach (var p in f.Marsh) if (Near(x, z, p.X, p.Z, p.R + .4)) return false; foreach (var b in f.Bush) if (Near(x, z, b.X, b.Z, b.R + .5)) return false;
            foreach (var g in f.Geysers) if (Near(x, z, g.x, g.z, g.r + 1)) return false; foreach (var a in f.Lava) if (x > a.X0 - 3.5 && x < a.X1 && z > a.Z0 - 1.6 && z < a.Z1 + 1.6) return false;
            foreach (var s in f.Springs) if (Near(x, z, s.X, s.Z, s.R + 1.2)) return false; foreach (var q in f.Quick) if (Near(x, z, q.X, q.Z, q.R + .8)) return false; foreach (var q in f.Pads) if (Near(x, z, q.X, q.Z, q.R + .4)) return false;
            foreach (var q in f.Hills) if (Near(x, z, q.x, q.z, q.rb + .2) && !Near(x, z, q.x, q.z, q.rt - .3)) return false;
            foreach (var r in f.Ruins) if (Near(x, z, r.x, r.z, 1.7)) return false;
            bool Under((double x, double z)[] at, double r) => at.Any(p => Near(x, z, p.x, p.z, r)); // no grass grows through what stands there
            if (Under(f.Traps, 1.4) || f.Altar && Near(x, z, 0, 0, 2.45) || f.Flytrap && Under(Field.FtP, 1.1) || f.Portals && Under(Field.PtP, 2.2) || f.Cages && Under(Field.CgP, 1.15) || f.Cannon && Under(Field.CnP, 1.9) || f.Hives && Under(Field.HvP, .9) || f.Braz && Under(Field.BrP, 1.15) || f.Hglass && Near(x, z, 0, 0, Field.HgR) || f.Turn && Near(x, z, 0, 0, 2.4)) return false;
            if (f.Tide && Math.Abs(z) < Field.TdW + .3 || f.Thin && Math.Abs(z) < 4.6 && Math.Abs(x) < 13.6) return false;
            return true;
        }
        bool Free(double x, double z, double pad, double x0, double x1, double z0, double z1)
        {
            if (!f.OnGround(x, z) || !f.OnGround(x + pad, z) || !f.OnGround(x - pad, z) || !f.OnGround(x, z + pad) || !f.OnGround(x, z - pad) || f.Wall || f.Rings.Length > 0) return false;
            if (x > x0 && x < x1 && z > z0 && z < z1 || z > z1 - 2 && Math.Abs(x) < x1 + 4) return false; // the fighters' ground, and the side the camera looks from
            foreach (var b in f.Bridges) if (Near(b, x, z, 3)) return false; foreach (var a in f.Fords) if (Near(a, x, z, 2)) return false; foreach (var a in f.Ice) if (Near(a, x, z, 2)) return false; foreach (var b in f.Bush) if (Near(x, z, b.X, b.Z, b.R + 1.5)) return false;
            foreach (var g in f.Geysers) if (Near(x, z, g.x, g.z, g.r + 2)) return false; foreach (var a in f.Lava) if (x > a.X0 - 4 && z > a.Z0 - 2.6 && z < a.Z1 + 2.6) return false;
            foreach (var s in f.Springs) if (Near(x, z, s.X, s.Z, s.R + 3)) return false; foreach (var q in f.Quick) if (Near(x, z, q.X, q.Z, q.R + 2.5)) return false; foreach (var l in f.Lakes) if (Near(x, z, l.x, l.z, l.r + 1.2)) return false; foreach (var q in f.Hills) if (Near(x, z, q.x, q.z, q.rb + 1)) return false;
            foreach (var r in f.Ruins) if (Near(x, z, r.x, r.z, 2.6)) return false; if (f.Tide && Math.Abs(z) < Field.TdW + 1 || f.Rocks && Math.Abs(z) < 10 || f.Wind && x > -6) return false;
            foreach (var (bx, bz) in Solid()) if (Near(x, z, bx, bz, 2.2)) return false; foreach (var (kx, kz, r) in Fixtures.KeepClear(f)) if (Near(x, z, kx, kz, r)) return false;
            return true;
        }
        static readonly Dictionary<string, int[]> flowers = new Dictionary<string, int[]> { { "meadow", new[] { 0xffffff, 0xffe066, 0xff8fb1, 0xb9a6ff } }, { "autumn", new[] { 0xfff1c9, 0xd8344a, 0xffd36b } }, { "dusk", new[] { 0xfff1c9, 0xf7c25a, 0xe88a7a } } };

        void Dress(Circle c)
        {
            double area = c.R * c.R / (25.5 * 25.5); (double x, double z) Spot(double rim) { double a = Rnd(0, 6.2832), r = Math.Sqrt(Rnd()) * (c.R - rim); return (c.X + Math.Cos(a) * r, c.Z + Math.Sin(a) * r); }
            var L = look.Leaves; bool bare = f.Wall; trail = (c.X, c.Z, look.Id == "meadow" && !bare && c.R >= 12 ? c.R - 2.2 : 0, Hash((int)(c.X * 9), (int)(c.Z * 9) + f.Id.Length * 31 + f.Id[0]) * 6.283);
            int cr = look.Grass >> 16 & 255, cg = look.Grass >> 8 & 255, cb = look.Grass & 255; lush = cg > Math.Max(cr, cb) || flowers.ContainsKey(look.Id); // sand, ash and snow bear little
            for (int i = 0; i < (bare ? 60 : look.Id == "gloom" || look.Id == "peaks" || look.Id == "giants" ? 510 : lush ? 620 : 380) * area; i++) // tufts of grass, in drifts where the grass is dark
            {
                var (x, z) = Spot(.7); if (!Plain(x, z)) continue; double thick = Noise(x * .16 + 40, z * .16 + 11) * .68 + Noise(x * .43 + 7, z * .43 + 90) * .32; if (thick < .4 && Rnd() < .65 || thick < .52 && Rnd() < .35) continue;
                double tall = Rnd(.6, 1.05) + .35 * Step(.5, .7, thick); Grass(x, z, tall, 4 + (int)(Rnd() * 3), i);
                if (lush) for (int k = (int)(Rnd() * (thick > .52 ? 4.5 : 1.8)); k > 0; k--) { double a = Rnd(0, 6.283), d = Rnd(.28, .85), px = x + Math.Cos(a) * d, pz = z + Math.Sin(a) * d; if (Plain(px, pz)) Grass(px, pz, tall * Rnd(.45, .85), 3 + (int)(Rnd() * 2), i + k); } // smaller ones about it
            }
            foreach (var q in brows) Grass(q.x, q.z, q.s, 4, (int)(q.s * 99)); brows.Clear();
            for (int i = 0; i < 34 * area; i++) { var (x, z) = Spot(1.2); if (!Plain(x, z)) continue; double s = Rnd(.09, .2); Rock(Cover, x, f.HillY(x, z) + s * .1, z, s * 1.3, s * .75, s, Look.Mix(look.Rock, 0xffffff, .1), false, true); } // pebbles
            if (flowers.TryGetValue(look.Id, out var fl)) for (int i = 0; i < 46 * area; i++) { var (x, z) = Spot(1.4); if (!Plain(x, z)) continue; for (int k = 0; k < 4; k++) Flower(x + Rnd(-.55, .55), f.HillY(x, z), z + Rnd(-.55, .55), fl[i % fl.Length], look.Leaves[k % L.Length]); }
            if (!bare) Lie(c, area);
            /* trees and big stones, off the fighters' ground */
            double x0 = Math.Min(f.Zones[0].X0, f.Zones[1].X0) - 1.5, x1 = Math.Max(f.Zones[0].X1, f.Zones[1].X1) + 1.5, z0 = Math.Min(f.Zones[0].Z0, f.Zones[1].Z0) - 1.5, z1 = Math.Max(f.Zones[0].Z1, f.Zones[1].Z1) + 1.5;
            int want = (int)Math.Max(6, 26 * area * (f.Fog ? .65 : 1)); var stand = new List<(double x, double z, double r)>();
            for (int tries = 0; want > 0 && tries < 900 && props.Trees.Count > 0; tries++)
            {
                double a = Rnd(0, 6.2832), r = Rnd(c.R * .35, c.R - 1), x = c.X + Math.Cos(a) * r, z = c.Z + Math.Sin(a) * r; var prop = props.Trees[(int)(Rnd() * props.Trees.Count)]; if (Stand.Triangles + prop.Index.Length / 3 > Weight) prop = props.Trees.OrderBy(t => t.Index.Length).First(); double s = Rnd(.8, 1.35), m = Math.Max(0, Reach(prop) * s - 1.4); if (!Free(x, z, 1, x0 - m, x1 + m, z0 - m, z1 + m) || open != null && open(x, z)) continue; if (stand.Any(o => Near(x, z, o.x, o.z, 1.1 * (s + o.r)))) { if (tries % 4 != 0) continue; }
                want--; Trees++; stand.Add((x, z, s)); woods.Add(Crown(prop, x, z, s)); taken.Add((x, z, Reach(prop) * s)); Stand.Add(prop, x, 0, z, Rnd(0, 6.283), s, Rnd(.94, 1.06), Rnd(.92, 1.12), 0xffffff, .55);
                Pool(x, z, 1.1 * s); Skirt(x, z, .5 * s, 5); // the shade at its foot
            }
            for (int i = 0; i < 16 * area + 2; i++)
            {
                double a = Rnd(0, 6.2832), r = Rnd(c.R * .3, c.R - .8), x = c.X + Math.Cos(a) * r, z = c.Z + Math.Sin(a) * r; if (!Free(x, z, .5, x0 - 1.2, x1 + 1.2, z0 - 1.2, z1) || open != null && open(x, z)) continue; double s = Rnd(.45, 1.2);
                taken.Add((x, z, s * 1.3)); Rock(Stand, x, s * .12, z, s, s * .85, s * 1.05, Look.Mix(look.Rock, 0xffffff, .08)); if (Rnd() < .6) Rock(Stand, x + s * 1.1, s * .05, z + s * Rnd(-.6, .6), s * .45, s * .4, s * .5, look.Rock, false, true); Pool(x, z, s * 1.35); Skirt(x, z, s * 1.05, 4);
            }
        }
        bool lush;
        static readonly Dictionary<string, int> Dew = new Dictionary<string, int> { { "starfall", 0x8fe6ff }, { "crystal", 0xd9a6ff }, { "fae", 0xfff08a }, { "gloom", 0x9dffcf } };
        /// <summary>Where the ground is sand, rock or snow the grass is not fresh: straw, or stalks under rime.</summary>
        static readonly Dictionary<string, int> Parched = new Dictionary<string, int> { { "desert", 0xc9ac54 }, { "reef", 0xbcb660 }, { "crags", 0xbda24c }, { "dusk", 0xbf9c50 }, { "glacier", 0xa9c4c4 } };
        /// <summary>A blade's colour: the leaves' of this place, but where these are blossoms and the ground is green, a fresher green (pink on green made grey grass).</summary>
        internal static int Blade(int leaf, int ground, string id)
        {
            bool Green(int c) => (c >> 8 & 255) > Math.Max(c >> 16 & 255, c & 255) + 6; return Green(ground) && !Green(leaf) ? Look.Mix(ground, 0xe2f59a, .3) : Green(leaf) && Parched.TryGetValue(id, out int straw) ? Look.Mix(Look.Mix(leaf, straw, .58), ground, .14) : Look.Mix(leaf, ground, .2);
        }
        /// <summary>A tuft of curved blades that bend in the wind: dark at the foot as the ground, pale at the tip; on sand, ash and snow, dry stalks.</summary>
        void Grass(double x, double z, double s, int n, int tone)
        {
            if (OnTrail(x, z)) return; // the path is bare
            var L = look.Leaves; double y = f.HillY(x, z); int g = GroundAt(x, z);
            for (int k = 0; k < n; k++)
            {
                double a = k * 6.283 / n + Rnd(-.7, .7), h = Rnd(.3, .62) * s, lean = Rnd(.12, .34) * (.5 + .5 * s), out_ = Rnd(.02, .15) * s, w = Rnd(.042, .062) * (.6 + .4 * s), ca = Math.Cos(a), sa = Math.Sin(a), px = x + ca * out_, pz = z + sa * out_, dx = -sa * w, dz = ca * w;
                int leaf = Blade(L[(tone + k) % L.Length], g, look.Id), foot = Look.Times(g, lush ? .86 : .74), mid = lush ? Look.Mix(Look.Times(g, 1.02), leaf, .3) : leaf, tip = lush ? Look.Mix(Look.Mix(Look.Times(g, 1.16), leaf, k % 3 == 0 ? .35 : .1), 0xfff6c0, k % 2 == 0 ? .26 : .12) : Look.Mix(Look.Times(leaf, .95), 0xfff6c0, k % 3 == 0 ? .3 : .08);
                double m = .52, mx = px + ca * lean * .3, mz = pz + sa * lean * .3, my = y + h * m; int half = Shape.Bent(h * m * m / .8, 4);
                int p = Cover.Vertex(px - dx, y, pz - dz, 0, 1, 0, foot, .85, Shape.Rooted + 4), q = Cover.Vertex(px + dx, y, pz + dz, 0, 1, 0, foot, .85, Shape.Rooted + 4), u = Cover.Vertex(mx - dx * .8, my, mz - dz * .8, 0, 1, 0, mid, .95, half), v = Cover.Vertex(mx + dx * .8, my, mz + dz * .8, 0, 1, 0, mid, .95, half), t = Cover.Vertex(px + ca * lean, y + h, pz + sa * lean, 0, 1, 0, tip, 1, Shape.Bent(h / .8, 4));
                Cover.Tri(p, q, u); Cover.Tri(q, v, u); Cover.Tri(u, v, t);
                if (tone % 2 == 0 && k == tone % n && Dew.TryGetValue(look.Id, out int dew)) // where there is magic in the ground, a drop of light hangs on some blades
                {
                    double X = px + ca * lean, Y = y + h, Z = pz + sa * lean, b = Rnd(.035, .06), bx = dx / w * b, bz = dz / w * b; int bent = Shape.Bent(h / .8, 2), c0 = Cover.Vertex(X, Y - b * 1.3, Z, 0, 1, 0, dew, 1, bent), c1 = Cover.Vertex(X + bx, Y, Z + bz, 0, 1, 0, dew, 1, bent), c2 = Cover.Vertex(X, Y + b * 1.7, Z, 0, 1, 0, 0xffffff, 1, bent), c3 = Cover.Vertex(X - bx, Y, Z - bz, 0, 1, 0, dew, 1, bent); Cover.Tri(c0, c1, c2); Cover.Tri(c0, c2, c3);
                }
            }
        }
        /// <summary>Taller grass at the foot of a tree or a stone, where nobody treads.</summary>
        void Skirt(double x, double z, double r, int n)
        {
            for (int k = 0; k < n; k++) { double a = Rnd(0, 6.283), d = r * Rnd(.8, 1.25), px = x + Math.Cos(a) * d, pz = z + Math.Sin(a) * d; if (Plain(px, pz)) Grass(px, pz, Rnd(1.05, 1.5), 4, k); }
        }
        readonly Func<double, double, bool> open;
        readonly List<(double x, double z, double h, double r)> woods = new List<(double x, double z, double h, double r)>();
        /// <summary>The trees: where each stands, how high it is and how broad its crown.</summary>
        public IReadOnlyList<(double x, double z, double h, double r)> Woods => woods;
        static (double x, double z, double h, double r) Crown(ModelData.Mesh m, double x, double z, double s)
        {
            double h = 0, r = 0; for (int i = 0; i < m.Count; i++) { h = Math.Max(h, m.Pos[i * 3 + 1]); r = Math.Max(r, Math.Sqrt(m.Pos[i * 3] * m.Pos[i * 3] + m.Pos[i * 3 + 2] * m.Pos[i * 3 + 2])); } return (x, z, h * s, r * s * .9);
        }
        /// <summary>How far a thing reaches about its foot, below a fighter's waist.</summary>
        double Reach(ModelData.Mesh m)
        {
            if (reach.TryGetValue(m, out double r)) return r; for (int i = 0; i < m.Count; i++) if (m.Pos[i * 3 + 1] < 1.2) r = Math.Max(r, Math.Sqrt(m.Pos[i * 3] * m.Pos[i * 3] + m.Pos[i * 3 + 2] * m.Pos[i * 3 + 2])); return reach[m] = r;
        }
        readonly Dictionary<ModelData.Mesh, double> reach = new Dictionary<ModelData.Mesh, double>();
        /// <summary>A soft dark ring on the ground where something stands.</summary>
        void Pool(double x, double z, double r)
        {
            const int n = 10; int g = Look.Times(GroundAt(x, z), .62), at = Cover.Vertex(x, .012, z, 0, 1, 0, g, .8, Shape.Turf); for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n, px = x + Math.Cos(a) * r, pz = z + Math.Sin(a) * r; if (!f.OnGround(px, pz)) { px = x; pz = z; } Cover.Vertex(px, .008, pz, 0, 1, 0, GroundAt(px, pz), 1, Shape.Turf); }
            for (int i = 0; i < n; i++) Cover.Tri(at, at + 1 + (i + 1) % n, at + 1 + i);
        }
        void Flower(double x, double y, double z, int col, int leaf)
        {
            if (OnTrail(x, z)) return;
            double h = Rnd(.16, .34), a0 = Rnd(0, 6.283), r = Rnd(.095, .145), tx = Rnd(-.3, .3), tz = Rnd(-.3, .3); var s = Cover; int q = s.Vertex(x - .015, y, z, 0, 1, 0, leaf, .7, Shape.Rooted + 4), w = s.Vertex(x + .015, y, z, 0, 1, 0, leaf, .7, Shape.Rooted + 4), sway = Shape.Bent(h * 1.1), t = s.Vertex(x, y + h, z, 0, 1, 0, leaf, 1, Shape.Bent(h * 1.1, 4)); s.Tri(q, w, t);
            for (int k = 0; k < 5; k++)
            {
                double a = a0 + k * 1.2566, b = a - .5, c = a + .5; double[] P(double g, double d, double u) => new[] { x + Math.Cos(g) * d, y + h + u + (Math.Cos(g) * tx + Math.Sin(g) * tz) * d, z + Math.Sin(g) * d }; double[] m = P(a, 0, 0), e = P(b, r, .02), i = P(c, r, .02);
                int v0 = s.Vertex(m[0], m[1], m[2], 0, 1, 0, Look.Times(col, .85), 1, sway), v1 = s.Vertex(e[0], e[1], e[2], 0, 1, 0, col, 1, sway), v2 = s.Vertex(i[0], i[1], i[2], 0, 1, 0, col, 1, sway); s.Tri(v0, v2, v1);
            }
            double cr = r * .4; int o = s.Vertex(x, y + h + .035, z, 0, 1, 0, 0xffc83a, 1, sway), at = s.Count; for (int k = 0; k < 4; k++) s.Vertex(x + Math.Cos(k * 1.571) * cr, y + h + .02, z + Math.Sin(k * 1.571) * cr, 0, 1, 0, 0xf2a72e, 1, sway); for (int k = 0; k < 4; k++) s.Tri(o, at + (k + 1) % 4, at + k);
        }

        /* ---- clouds: heaps of soft balls, flat below ---- */
        void Sky()
        {
            int skyBot = look.SkyBot, skyTop = look.SkyTop; if (f.Storm) { skyBot = look.Haze(f).rgb; skyTop = 0x3c4458; } else if (f.Blizzard) { skyBot = look.Haze(f).rgb; skyTop = Look.Mix(look.SkyTop, 0x8494ac, .6); } else if (f.Fog) { skyBot = look.Haze(f).rgb; skyTop = Look.Mix(look.SkyTop, 0xb4c0c4, .85); }
            var (lamp, glow, how, big, side, high) = Lamp(); double lx = Math.Sin(side) * Math.Cos(high), ly = Math.Sin(high), lz = -Math.Cos(side) * Math.Cos(high); bool lit = how > 0 && !f.Fog && !f.Blizzard && !f.Storm;
            int At(double x, double y, double z) { int c = Look.Mix(skyBot, skyTop, Step(.0, .42, Math.Asin(y))); if (!lit) return c; double off = Math.Acos(Math.Max(-1, Math.Min(1, x * lx + y * ly + z * lz))); return Look.Mix(c, glow, how * (.55 * Math.Exp(-off * off * 14) + .45 * Math.Exp(-off * 2.6))); }
            const int around = 60, rows = 18; for (int j = 0; j <= rows; j++) for (int i = 0; i < around; i++)
                {
                    double up = j == 0 ? -.5 : (j - 1) / (rows - 1.0), e = j == 0 ? -.35 : up * up * 1.5, a = i * 2 * Math.PI / around, x = Math.Cos(a) * Math.Cos(e), y = Math.Sin(e), z = Math.Sin(a) * Math.Cos(e); // finer near the horizon
                    Dome.Vertex(x * DomeR, y * DomeR, z * DomeR, 0, 1, 0, At(x, y, z), 1, 3);
                }
            for (int j = 0; j < rows; j++) for (int i = 0; i < around; i++) { int a = j * around + i, b = j * around + (i + 1) % around; Dome.Tri(a, a + around, b); Dome.Tri(b, a + around, b + around); }
            if (lit)
            {
                double R = DomeR - 6, rx = lz, rz = -lx, l = Math.Sqrt(rx * rx + rz * rz); rx /= l; rz /= l; double ux = ly * rz, uy = lz * rx - lx * rz, uz = -ly * rx; if (uy < 0) { ux = -ux; uy = -uy; uz = -uz; }
                int Dot(double u, double v, double near, int rgb) => Dome.Vertex(lx * (R - near) + rx * u + ux * v, ly * (R - near) + uy * v, lz * (R - near) + rz * u + uz * v, 0, 1, 0, rgb, 1, 3);
                void Round(double u, double v, double r, double near, int core, int edge) { const int n = 28; int m = Dot(u, v, near, core), at = Dome.Count; for (int k = 0; k < n; k++) Dot(u + Math.Cos(k * 2 * Math.PI / n) * r, v + Math.Sin(k * 2 * Math.PI / n) * r, near, edge); for (int k = 0; k < n; k++) Dome.Tri(m, at + k, at + (k + 1) % n); }
                int about = At(lx, ly, lz); bool moon = big < 0; double size = Math.Abs(big);
                if (!moon) { Round(0, 0, size * 1.28, 0, Look.Mix(about, lamp, .55), Look.Mix(about, lamp, .3)); Round(0, 0, size, 1, Look.Mix(lamp, 0xffffff, .5), lamp); }
                else if (look.Id == "gloom" || look.Id == "shrooms") // full, with its seas
                {
                    Round(0, 0, size * 1.12, 0, about, Look.Mix(about, lamp, .25)); Round(0, 0, size, 1, lamp, Look.Mix(lamp, about, .12)); int sea = Look.Mix(lamp, about, .3); Round(-size * .3, size * .28, size * .27, 2, sea, sea); Round(size * .25, -size * .05, size * .2, 2, sea, sea); Round(-size * .12, -size * .42, size * .17, 2, sea, sea); Round(size * .42, size * .42, size * .1, 2, sea, sea);
                }
                else // a crescent
                {
                    const int n = 24; int at = Dome.Count; for (int k = 0; k <= n; k++) { double a = -1.9 + 3.8 * k / n + .5, w = Math.Cos((k / (double)n - .5) * Math.PI); double c = Math.Cos(a), e = Math.Sin(a); Dot(c * size, e * size, 1, lamp); Dot(c * size * (1 - .42 * w), e * size * (1 - .42 * w), 1, Look.Mix(lamp, 0xffffff, .4)); }
                    for (int k = 0; k < n; k++) { int a = at + k * 2; Dome.Tri(a, a + 2, a + 1); Dome.Tri(a + 1, a + 2, a + 3); }
                }
            }
            int stars = f.Fog || f.Blizzard || f.Storm ? 0 : look.Id == "starfall" ? 420 : look.Id == "glacier" ? 260 : look.Id == "gloom" || look.Id == "shrooms" || look.Id == "fae" || look.Id == "crystal" ? 160 : 0;
            for (int i = 0; i < stars; i++)
            {
                double a = Hash(i, 71) * 2 * Math.PI, e = .16 + 1.2 * Math.Pow(Hash(i, 72), 1.5), x = Math.Cos(a) * Math.Cos(e), y = Math.Sin(e), z = Math.Sin(a) * Math.Cos(e); if (lit && x * lx + y * ly + z * lz > .975) continue; double R = DomeR - 5, r = .55 + 1.9 * Math.Pow(Hash(i, 73), 4), sx = -Math.Sin(a), sz = Math.Cos(a), tx = -Math.Cos(a) * Math.Sin(e), ty = Math.Cos(e), tz = -Math.Sin(a) * Math.Sin(e); int c = Look.Mix(At(x, y, z), Hash(i, 74) < .3 ? 0xffe6b8 : 0xffffff, .35 + .6 * Step(.15, .5, e)), at = Dome.Count;
                for (int k = 0; k < 8; k++) { double q = k * Math.PI / 4, w = k % 2 == 0 ? r : r * .32, u = Math.Cos(q) * w, v = Math.Sin(q) * w; Dome.Vertex(x * R + sx * u + tx * v, y * R + ty * v, z * R + sz * u + tz * v, 0, 1, 0, c, 1, 3); }
                int mid = Dome.Vertex(x * R, y * R, z * R, 0, 1, 0, c, 1, 3); for (int k = 0; k < 8; k++) Dome.Tri(mid, at + k, at + (k + 1) % 8);
            }
            var (tint, low) = Fleece();
            for (int i = 0; i < 9; i++) // a long low bank, two or three heads piled on it, a wisp trailing behind
            {
                double a = Rnd(0, 6.283), r = Rnd(56, 92), x = Math.Cos(a) * r, y = Rnd(-2, 17), z = Math.Sin(a) * r, k = Rnd(.75, 1.3), ux = -Math.Sin(a), uz = Math.Cos(a); int n = 4 + (int)(Rnd() * 2);
                void Puff(double along, double up, double deep, double w) => Ball(Clouds, x + (ux * along + Math.Cos(a) * deep) * k, y + up * k, z + (uz * along + Math.Sin(a) * deep) * k, w * k, w * .8 * k, w * .85 * k, tint, low);
                for (int j = 0; j < n; j++) { double u = (j - (n - 1) / 2.0) / n * 2; Puff(u * n * 1.5, 0, Rnd(-.8, .8), 3.3 - 1.7 * Math.Abs(u) + Rnd(-.3, .3)); }
                for (int j = 0; j < 3; j++) Puff((j - 1) * 2.5 + Rnd(-.6, .6), 1.5 + (j == 1 ? 1.2 : 0), Rnd(-.6, .6), j == 1 ? 2.9 : 2.1);
                Puff(-n * 1.9, .1, 0, 1.1);
            }
        }
        /// <summary>What shines in the sky here: its colour, the glow round it, how strong, how wide (a minus: a moon), where it stands (0 straight ahead, a minus to the left) and how high.</summary>
        (int lamp, int glow, double how, double big, double side, double high) Lamp()
        {
            switch (look.Id)
            {
                case "dusk": return (0xfff0c0, 0xffb070, 1, 15, -.62, .15); case "junk": return (0xfff2c8, 0xffdc90, .9, 11, -.7, .27); case "volcano": return (0xffd08a, 0xff7a48, .85, 12, -.75, .16);
                case "gloom": return (0xf2f0d8, 0xc8c4d8, .75, -14, -.66, .33); case "shrooms": return (0xfff4e0, 0xe0c4e8, .7, -12, -.72, .4); case "starfall": return (0xfff0c0, 0xc89ae8, .8, -14, -.6, .4); case "fae": return (0xfffbe0, 0xf4c8f4, .75, -11, -.66, .38);
                case "glacier": case "crystal": return (0, 0, 0, 0, 0, 0); case "bog": return (0xfafbd8, 0xe6f0b8, .7, 8, -.7, .34); case "clockwork": case "crags": case "desert": return (0xfffbe0, 0xffecb0, .85, 9, -.7, .36);
                case "frost": case "peaks": case "taiga": case "giants": return (0xffffff, 0xf4f8ff, .8, 7.5, -.7, .38); default: return (0xfffdf0, 0xfff6d2, .85, 8.5, -.7, .4);
            }
        }
        /// <summary>The clouds of this sky: where the light falls on them, and below.</summary>
        (int, int) Fleece()
        {
            if (f.Storm) return (0x7c879c, 0x424b60); if (f.Blizzard) return (0xd4deea, 0x93a3ba);
            switch (look.Id)
            {
                case "dusk": return (0xffe2cc, 0xd08e94); case "volcano": return (0xa08480, 0x5c4552); case "gloom": return (0xa8a2bc, 0x625e7c); case "starfall": return (0xdcccf6, 0x7a68b4); case "junk": return (0xf8e2b8, 0xc09464); case "bog": return (0xe2efe0, 0x86a898);
                case "shrooms": return (0xeadff4, 0x9a8abf); case "crystal": return (0xf6e6fa, 0xa894d4); case "fae": return (0xfae8f8, 0xa898dc); case "crags": return (0xfcead6, 0xb8a0b0); case "clockwork": return (0xf4e6ce, 0xb0a294); case "glacier": return (0xe6f0fa, 0x7f9cc8);
                default: return (Look.Mix(0xffffff, look.SkyBot, .2), Look.Mix(0xaebfe0, look.SkyBot, .45));
            }
        }
        void Ball(Shape s, double x, double y, double z, double w, double h, double d, int rgb, int low)
        {
            const int n = 11, m = 6; int at = s.Count;
            for (int j = 0; j <= m; j++) for (int i = 0; i < n; i++)
                {
                    double v = Math.PI * j / m, u = 2 * Math.PI * i / n, ny = Math.Cos(v), q = Math.Sin(v), nx = q * Math.Cos(u), nz = q * Math.Sin(u), yy = ny < -.25 ? -.25 + (ny + .25) * .08 : ny;
                    s.Vertex(x + nx * w, y + yy * h, z + nz * d, nx, ny, nz, Look.Mix(low, rgb, Step(-.8, .5, ny)));
                }
            for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { int a = at + j * n + i, b = at + j * n + (i + 1) % n; s.Tri(a, b, a + n); s.Tri(b, b + n, a + n); }
        }

        /// <summary>The edge of a set-up zone: dashes on the grass in the side's colour, a corner at each corner.</summary>
        public static Shape Dashes(Zone z, int rgb)
        {
            var s = new Shape(); double w = z.X1 - z.X0, d = z.Z1 - z.Z0; const double thick = .13, y = .02;
            void Line(double x0, double z0, double len, bool along) { int n = Math.Max(3, (int)Math.Round(len / 1.1)); double step = len / n; for (int i = 0; i < n; i++) { double c = (i + .5) * step, l = step * .58; if (i == 0 || i == n - 1) { l = step * .8; c += (i == 0 ? -1 : 1) * step * .1; } s.Box(along ? x0 + c : x0, y, along ? z0 : z0 + c, along ? l : thick, .02, along ? thick : l, rgb, 0, 0, 0, 1, 1, 2); } }
            Line(z.X0, z.Z0, w, true); Line(z.X0, z.Z1, w, true); Line(z.X0, z.Z0, d, false); Line(z.X1, z.Z0, d, false);
            return s;
        }
    }
}
