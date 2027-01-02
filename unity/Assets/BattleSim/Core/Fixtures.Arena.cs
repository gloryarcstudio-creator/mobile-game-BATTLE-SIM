using System;

namespace BattleSim.Core
{
    public sealed partial class Fixtures
    {
        /* ---- the floor of the arena: a worn mosaic in the middle, a ring of stones let into the sand, a paved walk along the wall, the sand raked between them, and what was left lying after other fights ---- */

        static readonly int[] Setts = { 0xb9ae9d, 0xa89c8b, 0xc8beae };

        void Floor(double r)
        {
            int sand = look.Strewn, rake = sand == 0xd9c18c ? 0xcbb07a : Look.Times(sand, .9); Patch(0, 0, r - .35, sand, 0, .02, 0);
            // the sand lies over the stones here and there
            double Lies(double x, double z) => Math.Max(0, Math.Min(1, .5 + .5 * Math.Sin(x * .9 + 1.3) * Math.Sin(z * .8 - .6) + .35 * Math.Sin(x * 2.1 - z * 1.7)));
            int Worn(int rgb, double x, double z, double most = .75) => Look.Mix(look.Fit(rgb), sand, most * Lies(x, z));
            void Sett(double r0, double r1, double from, double span, int i, double y) { double a = from + span / 2, m = (r0 + r1) / 2, x = Math.Cos(a) * m, z = Math.Sin(a) * m; if (Lies(x, z) > .93) return; Arc(Flat, 0, y, 0, r0, r1, from, span, 1, Look.Times(Worn(Setts[(int)(H(i, 41) * 2.99)], x, z), .95 + .1 * H(i, 42))); }
            void Tri(double ax, double az, double bx, double bz, double cx, double cz, double y, int rgb)
            {
                int c = Look.Mix(Look.Mix(look.Fit(rgb), rgb, .7), sand, .45 * Lies((ax + bx + cx) / 3, (az + bz + cz) / 3)), v = Flat.Vertex(ax, y, az, 0, 1, 0, c, 1, 0); Flat.Vertex(bx, y, bz, 0, 1, 0, c, 1, 0); Flat.Vertex(cx, y, cz, 0, 1, 0, c, 1, 0);
                if ((bx - ax) * (cz - az) - (bz - az) * (cx - ax) < 0) Flat.Tri(v, v + 1, v + 2); else Flat.Tri(v, v + 2, v + 1);
            }
            // along the wall: two rows of slabs, their joints apart, the inner edge broken
            for (int row = 0; row < 2; row++) { int n = 58 + row * 6; double o = r - .35 - (1 - row) * .95, d = .9; for (int i = 0; i < n; i++) if (row == 1 || H(i, 43) > .16) Sett(o - d + (row == 0 ? .22 * H(i, 44) : 0), o, (i + row * .5) * Tau / n + .006, Tau / n - .012, i + row * 97, .03); }
            // the inlaid ring where the fight begins, with a longer stone at every eighth
            { double q = r * .42; const int n = 48; for (int i = 0; i < n; i++) { bool big = i % 6 == 0; Sett(q - (big ? .3 : 0), q + (big ? .62 : .32), i * Tau / n + .012, Tau / n - .024, i + 211, .03); } }
            // the rake went round: three teeth, lifted now and then
            foreach (double q in new[] { r * .24, r * .33, r * .55, r * .66, r * .77 }) for (int part = 0; part < 5; part++) { double from = part * Tau / 5 + q, span = Tau / 5 * (.55 + .35 * H(part, (int)(q * 10))); for (int k = 0; k < 3; k++) Arc(Flat, 0, .026, 0, q + k * .2, q + k * .2 + .07, from + .03 * k, span, 14, rake); }
            // the mosaic: a border of small stones, a dark band, an eight-pointed star with a lit and a shaded half to each ray
            {
                const int n = 36; for (int i = 0; i < n; i++) Sett(2.16, 2.5, i * Tau / n + .012, Tau / n - .024, i + 331, .032); Arc(Flat, 0, .03, 0, 0, 2.12, 0, Tau, 40, Look.Mix(look.Fit(0x6e5a4a), sand, .2));
                for (int row = 0; row < 3; row++) { double r0 = new[] { .5, 1.06, 1.58 }[row], r1 = new[] { 1.03, 1.55, 2.1 }[row]; int m = 12 + row * 6; for (int i = 0; i < m; i++) { double a = (i + row * .5) * Tau / m, c = a + Tau / m / 2, q = (r0 + r1) / 2; Arc(Flat, 0, .032, 0, r0, r1, a + .01, Tau / m - .02, 2, Worn(H(i + row * 31, 47) > .5 ? 0x8f7a68 : row == 2 ? 0x7f6a5e : 0x9a8572, Math.Cos(c) * q, Math.Sin(c) * q, .5)); } } // small stones, laid in rounds
                for (int i = 0; i < 8; i++)
                {
                    bool big = i % 2 == 0; double a = i * Tau / 8, far = big ? 2.02 : 1.35, va = a - Tau / 16, vb = a + Tau / 16, v = .72, x = Math.Cos(a) * far, z = Math.Sin(a) * far; int lit = big ? 0xf0e2c0 : 0xd98a52, low = big ? 0xcdb88e : 0xb0643a; double y = big ? .036 : .034;
                    Tri(0, 0, x, z, Math.Cos(va) * v, Math.Sin(va) * v, y, lit); Tri(0, 0, x, z, Math.Cos(vb) * v, Math.Sin(vb) * v, y, low);
                }
                Arc(Flat, 0, .04, 0, 0, .3, 0, Tau, 8, Worn(0x8a7462, 0, 0, .4));
            }
            // forgotten by the wall
            for (int i = 0; i < Lost.Length; i++) { double a = (i + .2 + .6 * H(i, 51)) * Tau / Lost.Length, q = r - 1.5 - 1.1 * H(i, 52); if (Math.Abs(Math.Sin(a)) > .97) continue; Set(Lost[i], Math.Cos(a) * q, Math.Sin(a) * q, H(i, 53) * Tau); }
        }
        static readonly string[] Lost = { "lostshield", "lostspear", "losthelm", "lostsword", "lostshield", "lostspear", "lostsword" };
    }
}
