using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class Effects
    {
        /* ---- tongues of fire that light shines through ---- */

        struct Lick { public double X, Y, Z, R, H, Now, Id, DX, DY, DZ; public int Outer, Inner; }
        readonly List<Lick> licks = new List<Lick>(); const int Licks = 96; bool great; // the kind of haze it is; so many burn that each is drawn more simply
        static readonly double[] lickU = { -.08, .1, .3, .55, .8, 1.06 }, lickW = { .6, .95, 1, .66, .32, .02 }, heartU = { -.05, .12, .36, .68, 1 }, heartW = { .6, 1, .9, .42, .03 };

        /// <summary>A tongue of fire in this frame: soft at its edges, red at the tip, with a bright heart. r: how wide, h: how high, id: each licks in its own way. To be said anew for each.</summary>
        public void Blaze(double now, double x, double y, double z, double r, double h, int outer, int inner, double id) { if (licks.Count < 220 && h > .03) licks.Add(new Lick { X = x, Y = y, Z = z, R = r, H = h, Now = now, Id = id, Outer = outer, Inner = inner }); }

        /// <summary>The same, burning that way (any length) instead of straight up.</summary>
        public void Blaze(double now, double x, double y, double z, double r, double h, int outer, int inner, double id, double dx, double dy, double dz)
        {
            double l = Math.Sqrt(dx * dx + dy * dy + dz * dz); if (licks.Count < 260 && h > .03 && l > 1e-6) licks.Add(new Lick { X = x, Y = y, Z = z, R = r, H = h, Now = now, Id = id, Outer = outer, Inner = inner, DX = dx / l, DY = dy / l, DZ = dz / l });
        }

        double lux, luy, luz, lrx, lry, lrz; // which way the tongue at hand burns, and which way is across it
        /// <summary>A tongue that stands leans a little back from the eye, for it is seen from above; one that flies lies along its way.</summary>
        void Lean(in Lick q)
        {
            double dx = q.DX, dy = q.DY, dz = q.DZ; if (dx == 0 && dy == 0 && dz == 0) dy = 1; double back = .55 * Math.Max(0, dy), keep = 1 - .55 * Math.Max(0, dy);
            lux = dx * keep + cux * back; luy = dy * keep + cuy * back; luz = dz * keep + cuz * back; if (dy == 1) { lux = cux * .55; luy = .45 + .55 * cuy; luz = cuz * .55; }
            double l = Math.Sqrt(lux * lux + luy * luy + luz * luz) + 1e-9; lux /= l; luy /= l; luz /= l; lrx = luy * cfz - luz * cfy; lry = luz * cfx - lux * cfz; lrz = lux * cfy - luy * cfx; l = Math.Sqrt(lrx * lrx + lry * lry + lrz * lrz);
            if (l < .2) { lrx = crx; lry = 0; lrz = crz; } else { lrx /= l; lry /= l; lrz /= l; }
        }

        void Blazes(double ex, double ey, double ez)
        {
            great = licks.Count > (great ? 28 : 44); for (int i = 0; i < licks.Count; i++) { var q = licks[i]; double X = q.X - ex, Y = q.Y + q.H * .4 - ey, Z = q.Z - ez; puffs.Add(new Haze { Kind = Licks, R = i, Far = X * X + Y * Y + Z * Z }); }
        }

        void Blaze(Lick q)
        {
            double seed = Math.Abs(Math.Sin(q.Id * 12.9898) * 437.585); seed -= Math.Floor(seed); double far = Math.Min(.8, .3 + q.H * .4) * q.R; int deep = Look.Mix(q.Outer, 0xd02a10, .4), hot = Look.Mix(q.Inner, 0xfffbe0, .65); Card(q.X, q.Y, q.Z); Lean(q);
            if (q.H < (great ? .6 : .34)) { Sheet(q, heartU, heartW, 1.25, 1.1, far, seed, hot, Look.Mix(q.Inner, q.Outer, .5), deep, 1); return; } // the smallest, and the small ones of a great fire: the heart shows by colour alone
            Sheet(q, lickU, lickW, 1.5, 1.12, far, seed, Look.Mix(q.Inner, q.Outer, .45), q.Outer, deep, .9); Sheet(q, heartU, heartW, .92, .74, far, seed, hot, q.Inner, Look.Mix(q.Inner, q.Outer, .5), 1); // one before the other
            double t = q.Now * (1.5 + seed) + seed * 7; t -= Math.Floor(t); if (q.H > .45 && (!great || seed > .5)) { double sway = Math.Sin(q.Now * 7 - 4.6 + q.Id) * far; double up = q.H * (1 + .6 * t), sx = sway * (1 + t); Mote(q.X + lrx * sx + lux * up, q.Y + lry * sx + luy * up, q.Z + lrz * sx + luz * up, Look.Mix(q.Outer, q.Inner, .6 * (1 - t)), q.R * .34 * (1 - t), .05); } // a spark that flies off
        }

        static readonly double[] across = { -1, -.62, 0, .62, 1 }, edged = { 0, .8, 1, .8, 0 }, across3 = { -.9, 0, .9 }, edged3 = { 0, 1, 0 }; // a small flame needs fewer, and so does each of a great fire
        /// <summary>One sheet of a tongue: it stands on the ground and leans a little back from the eye, and melts away at its edges.</summary>
        void Sheet(in Lick q, double[] up, double[] wide, double fat, double tall, double far, double seed, int low, int mid, int tip, double thick)
        {
            bool small = q.H < .5 || great; double[] across = small ? across3 : Effects.across, edged = small ? edged3 : Effects.edged; var s = Mist; int at = s.Count, rows = wide.Length, n = across.Length;
            for (int k = 0; k < rows; k++)
            {
                double u = up[k], v = Math.Max(0, u) * Math.Sqrt(Math.Max(0, u)), w = wide[k] * q.R * fat, mine = (Math.Sin(q.Now * 7 - u * 4.6 + q.Id) * far + (seed - .5) * q.R) * v, h = q.H * tall * u; int col = u < .4 ? Look.Mix(low, mid, Math.Max(0, u) / .4) : Look.Mix(mid, tip, Math.Min(1, (u - .4) / .6)); double seen = thick * (k == 0 ? 0 : k == rows - 1 ? .25 : 1);
                for (int i = 0; i < n; i++) { double a = mine + across[i] * w * (1 + .16 * Math.Sin(q.Now * 9 - u * 7 + q.Id * 3 + i)), b = h + (1 - across[i] * across[i]) * q.R * (k == 0 ? -.35 : .1); s.Vertex(q.X + lrx * a + lux * b, Math.Max(.01, q.Y + lry * a + luy * b), q.Z + lrz * a + luz * b, cfx, cfy, cfz, col, seen * edged[i], 9); }
            }
            for (int k = 0; k + 1 < rows; k++) for (int i = 0; i + 1 < n; i++) { int a = at + k * n + i, b = a + 1; s.Tri(a, b, a + n); s.Tri(b, b + n, a + n); }
        }
    }
}
