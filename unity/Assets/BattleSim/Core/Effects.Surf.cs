using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class Effects
    {
        /* ---- a wave that rolls over the land: clear water with a hollow face, a lip that curls over, foam that runs down its back ---- */

        const int Surfs = 95; struct Roller { public double X, Z, DX, DZ, Wide, High, Gone, Thick, Age; }
        readonly List<Roller> rollers = new List<Roller>();

        /// <summary>A wave whose crest is at (x, z) in this frame and rolls along (dx, dz): half so wide, so high, gone so far from where it rose. To be said anew for each.</summary>
        public void Surf(double x, double z, double dx, double dz, double wide, double high, double gone, double thick, double age)
        {
            if (rollers.Count >= 12 || thick < .03) return; rollers.Add(new Roller { X = x, Z = z, DX = dx, DZ = dz, Wide = wide, High = high, Gone = gone, Thick = Math.Min(1, thick), Age = age });
        }
        void Surfing(double ex, double ey, double ez) { for (int i = 0; i < rollers.Count; i++) { var q = rollers[i]; double x = q.X - ex, y = q.High * .5 - ey, z = q.Z - ez; puffs.Add(new Haze { Kind = Surfs, R = i, Far = x * x + y * y + z * z }); } }

        // from the thin water it drags behind it, up its back, over the lip and down the hollow face: how far before the crest, how high, how thick, its colour, how much of the foam's streaks it shows
        static readonly (double on, double up, double thick, int rgb, double lace)[] roll = {
            (-3.4, .02, 0, 0x8fdcf0, .2), (-2, .035, .42, 0x6fcbe8, .5), (-1.3, .13, .6, 0x3fa8dc, .55), (-.8, .4, .74, 0x3a9ed8, .5), (-.38, .76, .8, 0x48b0e2, .5), (-.04, .98, .84, 0x74ccee, .55),
            (.2, 1, .95, 0xf6fdff, 0), (.36, .88, .95, 0xffffff, 0), (.37, .76, .9, 0xa8e2f4, .3), (.22, .5, .88, 0x3a9fd6, .3), (.12, .24, .88, 0x1f78b8, .25), (.24, .05, .88, 0x58b4de, .5), (.42, .02, .6, 0xffffff, 0), (.62, .02, 0, 0xffffff, 0) };

        void Roll(Roller q)
        {
            const int n = 18; var s = Mist; int at = s.Count, m = roll.Length; double nx = q.DZ, nz = -q.DX;
            for (int i = 0; i <= n; i++)
            {
                double o = i * 2.0 / n - 1, end = Math.Min(1, (1 - Math.Abs(o)) * 3.2), crest = (1 - .5 * o * o) * (.3 + .7 * end) * (1 + .09 * Math.Sin(i * 1.05 + q.Age * 11) + .04 * Math.Sin(i * 2.2 - q.Age * 15)), bow = -.75 * o * o + .08 * Math.Sin(i * 1.3 + q.Age * 9), side = o * q.Wide, white = Sketch.H(i, 5), run = .5 + .5 * Math.Sin(i * 2.7 + q.Age * 6);
                for (int k = 0; k < m; k++)
                {
                    var (on, up, thick, rgb, lace) = roll[k]; if (k < 3) on = Math.Max(on, -q.Gone * (1 - .12 * k)) ; double y = .03 + up * q.High * crest, a = on * (.55 + .45 * q.High) + bow, ny = k < 6 ? .85 : k < 8 ? 1 : .35, nf = k < 6 ? -.5 : k < 8 ? .2 : .9, l = Math.Sqrt(ny * ny + nf * nf);
                    s.Vertex(q.X + q.DX * a + nx * side, y, q.Z + q.DZ * a + nz * side, q.DX * nf / l, ny / l, q.DZ * nf / l, Look.Mix(rgb, 0xffffff, lace * (white > .5 ? run : .1)), thick * q.Thick * end, 8);
                }
            }
            for (int i = 0; i < n; i++) for (int k = 0; k + 1 < m; k++) { int p = at + i * m + k; s.Tri(p, p + m, p + 1); s.Tri(p + 1, p + m, p + m + 1); }
        }

        /// <summary>What a wave throws up on its way: drops flung ahead of the lip, a breath of spray, foam left on the ground. u: where along the crest, -1 to 1.</summary>
        internal void Surge(double x, double z, double dx, double dz, double wide, double high)
        {
            for (int i = 0; i < 4; i++) { double o = R(-.9, .9), s = o * wide, a = .25 - .75 * o * o, v = R(1.4, 3.6); Put(Form.Ball, x + dx * a + dz * s, high * R(.75, 1.05), z + dz * a - dx * s, dx * v + R(-.7, .7), R(.8, 2.8), dz * v + R(-.7, .7), R(.4, .7), R(.04, .08), .02, 0xffffff, 0xa8e2f2, 9); }
            if (R(0, 1) < .8) { double o = R(-.8, .8), s = o * wide, a = .1 - .75 * o * o; Put(Form.Cloud, x + dx * a + dz * s, high * .8, z + dz * a - dx * s, dx * 1.6, R(.5, 1.2), dz * 1.6, R(.35, .6), .1, R(.22, .36), 0xffffff, 0xd8f2f8, -.5, 3); }
            { double o = R(-.8, .8), s = o * wide, a = R(-1.6, -.6), px = x + dx * a + dz * s, pz = z + dz * a - dx * s; if (Battle.OnGround(px, pz)) Put(Form.Ripple, px, .05, pz, 0, 0, 0, R(.9, 1.4), .15, R(.5, .9), 0xf4fcfd, 0xbfe8f0); }
        }
    }
}
