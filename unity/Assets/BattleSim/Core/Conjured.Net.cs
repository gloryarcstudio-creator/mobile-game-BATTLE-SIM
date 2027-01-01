using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>The catcher's net: it comes down spread out, lies on head, back and shoulders of whoever is under it, hangs from them to the ground, moves with every tug, and slips off when he is free.</summary>
    public sealed partial class Conjured
    {
        /// <summary>How a fighter stands just now, if somebody knows; without it the net lies on a post of his size.</summary>
        public Func<Fighter, FighterMotion> Motion;

        const int NetRows = 10; const double Steep = 4.8;
        sealed class Cast { public double Lay, Free; public double[] At, To; public double X, Y, Z, Reach; public int Round; public bool Held, Over; }
        readonly Dictionary<Fighter, Cast> casts = new Dictionary<Fighter, Cast>(); readonly List<Fighter> gone = new List<Fighter>(); double[] hull; readonly double[] fall = new double[17], walk = new double[17];

        void Nets()
        {
            int lively = 0; foreach (var u in b.Fighters)
            {
                bool held = u.Net > 0 && !u.Dead && !u.Removed && !u.Under && u.Inside == null; casts.TryGetValue(u, out var c); if (!held && c == null) continue;
                if (held && (c == null || !c.Held)) { int round = u.R > 1 ? 18 : u.R > .7 ? 15 : 12; casts[u] = c = new Cast { Round = round, At = new double[(NetRows + 1) * round * 3], To = new double[(NetRows + 1) * round * 3] }; }
                if (c.Held && !held) c.Over = u.Dead; c.Held = held;
                if (held) { c.Lay = Math.Min(1, c.Lay + tick / .34); lively++; if (c.Lay <= tick / .34 || lively < 6 || ((int)(now * 60) + lively) % 3 == 0) Drape(u, c); Settle(u, c); }
                else { c.Free += tick / (c.Over ? 2.2 : .8); if (c.Free >= 1) { gone.Add(u); continue; } Slip(c); }
                Knot(c, held ? 1 : Clamp((1 - c.Free) * 3.5));
            }
            foreach (var u in gone) casts.Remove(u); gone.Clear();
        }

        /// <summary>Where the meshes want to lie: as high as his body lets them, falling away steeply on all sides; along each of the seams they are equally far apart.</summary>
        void Drape(Fighter u, Cast c)
        {
            int n = Motion?.Invoke(u)?.Hull(u.Face, ref hull) ?? 0;
            if (n == 0) { double h = Fighter.HeadH(u), r = u.R * .6; hull ??= new double[90]; for (int i = 0; i < 24; i++) { double a = i * Tau / 8, y = i < 8 ? h : i < 16 ? h * .75 : h * .4, q = i < 8 ? r * .5 : r; hull[i * 3] = Math.Cos(a) * q; hull[i * 3 + 1] = y; hull[i * 3 + 2] = Math.Sin(a) * q; } n = 24; }
            double x0 = 9, x1 = -9, z0 = 9, z1 = -9, top = 0; for (int i = 0; i < n * 3; i += 3) { x0 = Math.Min(x0, hull[i]); x1 = Math.Max(x1, hull[i]); z0 = Math.Min(z0, hull[i + 2]); z1 = Math.Max(z1, hull[i + 2]); top = Math.Max(top, hull[i + 1]); }
            c.X = (x0 + x1) / 2; c.Z = (z0 + z1) / 2; c.Y = top; double far = Math.Max(x1 - x0, z1 - z0) / 2 + top / Steep * .8 + .16; double pad = .055 + .045 * Math.Min(2, far); int bins = fall.Length; double own = Own(u) * 6; c.Reach = Math.Max(.8, far * 1.1);
            for (int i = 0; i < c.Round; i++)
            {
                for (int row = 0; row < 2; row++) // the odd rows are turned by half a mesh
                {
                    double a = (i + row * .5) * Tau / c.Round, ca = Math.Cos(a), sa = Math.Sin(a), all = 0; int lain = 0;
                    for (int k = 0; k < bins; k++)
                    {
                        double q = far * k / (bins - 1), x = c.X + ca * q, z = c.Z + sa * q, h = .03; for (int j = 0; j < n * 3; j += 3) { double y = hull[j + 1] + pad; if (y <= h) continue; double dx = hull[j] - x, dz = hull[j + 2] - z, d = Math.Sqrt(dx * dx + dz * dz) - pad; y -= d > 0 ? d * Steep : 0; if (y > h) h = y; }
                        fall[k] = h; if (k > 0) all += Math.Sqrt(Sq(far / (bins - 1)) + Sq(fall[k] - fall[k - 1])); walk[k] = all; if (h <= .031 && k > 2 && ++lain > 1) { for (int w = k + 1; w < bins; w++) { fall[w] = .03; walk[w] = 1e9; } break; } // on the ground: the hem lies here
                    }
                    for (int m = row; m <= NetRows; m += 2)
                    {
                        double want = all * m / NetRows; int k = 1; while (k < bins - 1 && walk[k] < want) k++; double s = Clamp((want - walk[k - 1]) / (walk[k] - walk[k - 1] + 1e-9)), q = far * (k - 1 + s) / (bins - 1); int o = (m * c.Round + i) * 3;
                        double low = Sq(m / (double)NetRows), fold = low * (.09 * Math.Sin(a * 4 + own) + .07 * Math.Sin(a * 7 - own * 2)) * (1 + q * .4), side = low * .5 / c.Round * Math.Sin(i * 2.7 + own); q += fold; c.To[o] = c.X + (ca - sa * side) * q; c.To[o + 1] = fall[k - 1] + (fall[k] - fall[k - 1]) * s + (m == NetRows ? 0 : .03 * low * (1 + Math.Sin(i * 1.9 + m * 2.3))); c.To[o + 2] = c.Z + (sa + ca * side) * q; // it hangs in folds
                    }
                }
            }
        }
        static double Sq(double v) => v * v;

        /// <summary>The cord follows a little late; at first it is a wide round that sinks upon him, the weighted rim ahead of the middle.</summary>
        void Settle(Fighter u, Cast c)
        {
            double late = 1 - Math.Exp(-tick * 22);
            for (int m = 0; m <= NetRows; m++)
            {
                double out_ = m / (double)NetRows, k = Soft(Clamp(c.Lay * 1.7 - .7 * (1 - out_))); for (int i = 0; i < c.Round; i++)
                {
                    int o = (m * c.Round + i) * 3; double a = (i + (m % 2) * .5) * Tau / c.Round, x = c.To[o], y = c.To[o + 1], z = c.To[o + 2]; if (c.Lay < 1) { double q = c.Reach * out_, h = c.Y + .5 - .2 * out_ * out_; x = c.X + Math.Cos(a) * q + (x - c.X - Math.Cos(a) * q) * k; z = c.Z + Math.Sin(a) * q + (z - c.Z - Math.Sin(a) * q) * k; y = h + (y - h) * k; }
                    x += u.X; y += Math.Max(0, u.Y); z += u.Z; if (c.Lay < 1) { c.At[o] = x; c.At[o + 1] = y; c.At[o + 2] = z; } else { c.At[o] += (x - c.At[o]) * late; c.At[o + 1] += (y - c.At[o + 1]) * late; c.At[o + 2] += (z - c.At[o + 2]) * late; }
                }
            }
        }
        /// <summary>Nobody under it any more: it sinks to the ground, or on him who fell in it.</summary>
        void Slip(Cast c)
        {
            double late = 1 - Math.Exp(-tick * 7); for (int m = 0; m <= NetRows; m++) { double low = c.Over ? .03 + .24 * (1 - Sq(m / (double)NetRows)) : .03 + .03 * ((m * 7) % 3); for (int i = 0; i < c.Round; i++) { int o = (m * c.Round + i) * 3; if (c.At[o + 1] > low) c.At[o + 1] += (low - c.At[o + 1]) * late; } }
        }

        /// <summary>The cords between the knots, and the lead along the rim.</summary>
        void Knot(Cast c, double k)
        {
            int n = c.Round; double w = .0155 * k; for (int m = 0; m < NetRows; m++) for (int i = 0; i < n; i++) { int a = m * n + i, b0 = (m + 1) * n; if (m % 2 == 0) { Twine(c.At, a, b0 + i, w, 0xf1e4bc); Twine(c.At, a, b0 + (i + n - 1) % n, w, 0xdccb9c); } else { Twine(c.At, a, b0 + i, w, 0xdccb9c); Twine(c.At, a, b0 + (i + 1) % n, w, 0xf1e4bc); } }
            int rim = NetRows * n; for (int i = 0; i < n; i++) { Twine(c.At, rim + i, rim + (i + 1) % n, w * 1.7, 0xb89f6c); int o = (rim + i) * 3; if (i % 2 == 0) Effects.Ball(Solid, c.At[o], Math.Max(.05, c.At[o + 1]), c.At[o + 2], .055 * k, 0x7b828c, 1); }
        }
        /// <summary>A straight piece of cord with three sides.</summary>
        void Twine(double[] p, int i, int j, double w, int rgb)
        {
            i *= 3; j *= 3; double dx = p[j] - p[i], dy = p[j + 1] - p[i + 1], dz = p[j + 2] - p[i + 2], l = Math.Sqrt(dx * dx + dy * dy + dz * dz); if (l < 1e-4) return; dx /= l; dy /= l; dz /= l; double rx = dz, ry = 0, rz = -dx, q = Math.Sqrt(rx * rx + rz * rz); if (q < .05) { rx = 1; rz = 0; q = 1; } rx /= q; rz /= q; double ux = dy * rz - dz * ry, uy = dz * rx - dx * rz, uz = dx * ry - dy * rx; if (uy < 0) { ux = -ux; uy = -uy; uz = -uz; rx = -rx; rz = -rz; }
            int at = Solid.Count; for (int e = 0; e < 2; e++) { int o = e == 0 ? i : j; for (int s = 0; s < 3; s++) { double c = s == 0 ? 0 : s == 1 ? -.866 : .866, g = s == 0 ? 1 : -.5, nx = rx * c + ux * g, ny = uy * g, nz = rz * c + uz * g; Solid.Vertex(p[o] + nx * w, p[o + 1] + ny * w, p[o + 2] + nz * w, nx, ny, nz, rgb, s == 0 ? 1 : .8); } }
            for (int s = 0; s < 3; s++) { int a = at + s, b0 = at + (s + 1) % 3; Solid.Tri(a, b0, a + 3); Solid.Tri(b0, b0 + 3, a + 3); }
        }
    }
}
