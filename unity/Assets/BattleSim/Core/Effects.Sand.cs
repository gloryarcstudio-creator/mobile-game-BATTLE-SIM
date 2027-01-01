using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class Effects
    {
        /* ---- the sand a great worm has thrown up: its heap is a part of the worm, round it the sand thins out into the grass ---- */

        readonly List<(double x, double z, double face)> heaps = new List<(double, double, double)>();
        static readonly (double far, double high, double thick, int rgb)[] strewn = { (.3, .02, .96, 0xe4c58a), (.78, .03, .96, 0xe4c58a), (.88, .085, .95, 0xe8ca90), (1, .05, .96, 0xe4c58a), (1.12, .025, .62, 0xdcbb80), (1.3, .02, .24, 0xd4b47a), (1.62, .02, 0, 0xd0b078) };

        void Heaps()
        {
            const int n = 30; var s = Mist; int m = strewn.Length;
            foreach (var (x, z, face) in heaps)
            {
                int at = s.Count; double sin = Math.Sin(face), cos = Math.Cos(face);
                for (int i = 0; i < n; i++)
                {
                    double a = i * 2 * Math.PI / n, edge = 1 + .11 * Math.Sin(a * 3 + 1) + .06 * Math.Sin(a * 5), tongue = .11 * Math.Sin(a * 7 + 2) + .07 * Math.Sin(a * 11);
                    foreach (var (far, high, thick, rgb) in strewn) { double w = far * edge + (far > 1.05 ? tongue * (far - .9) * 1.6 : 0), lx = Math.Sin(a) * w * 1.95, lz = -2.5 + Math.Cos(a) * w * 1.75, px = x + lx * cos + lz * sin, pz = z - lx * sin + lz * cos; s.Vertex(px, high, pz, 0, 1, 0, rgb, Battle.OnGround(px, pz) ? thick : 0, 8); }
                }
                for (int i = 0; i < n; i++) for (int j = 0; j + 1 < m; j++) { int a = at + i * m + j, b = at + (i + 1) % n * m + j; s.Tri(a, b, a + 1); s.Tri(b, b + 1, a + 1); }
            }
        }
    }
}
