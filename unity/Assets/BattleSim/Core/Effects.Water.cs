using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class Effects
    {
        /* ---- whoever stands in water: foam about his legs that trails behind him, dark water under him, soft rings that run out ---- */

        const int MostFoams = 48;
        readonly List<(double x, double y, double z, double r, double vx, double vz, double thick, int seed)> foams = new List<(double, double, double, double, double, double, double, int)>(); double foamT;

        void Foam(Fighter f, double top, double wide, double vx, double vz)
        {
            if (foams.Count >= MostFoams) return; double v = Math.Sqrt(vx * vx + vz * vz), k = v > 4 ? 4 / v : 1;
            foams.Add((f.X, top, f.Z, f.Dead ? wide * 1.15 + .2 : wide * .7 + .1, vx * k, vz * k, f.Dead ? .4 : Math.Min(.85, .55 + v * .1), f.Seed % 97));
        }
        void Foams()
        {
            const int n = 14, m = 4; var s = Mist;
            foreach (var f in foams)
            {
                int at = s.Count; for (int i = 0; i < n; i++)
                {
                    double a = i * 2 * Math.PI / n, c = Math.Cos(a), e = Math.Sin(a), wob = 1 + .09 * Math.Sin(3 * a + foamT * 4 + f.seed) + .06 * Math.Sin(5 * a - foamT * 3), behind = Math.Max(0, -(c * f.vx + e * f.vz)) * .2;
                    for (int j = 0; j < m; j++) { double r = f.r * wob * (j == 0 ? .1 : j == 1 ? .8 : j == 2 ? 1.05 + behind * .4 : 1.45 + behind); s.Vertex(f.x + c * r, f.y + .018, f.z + e * r, 0, 1, 0, j < 2 ? 0x17454f : 0xeefafa, j == 0 ? .4 : j == 1 ? .3 : j == 2 ? f.thick : 0, 8); }
                }
                for (int i = 0; i < n; i++) for (int j = 0; j + 1 < m; j++) { int a = at + i * m + j, b = at + (i + 1) % n * m + j; s.Tri(a, b, a + 1); s.Tri(b, b + 1, a + 1); }
            }
        }
        /// <summary>One soft ring on the water, wider and fainter as it goes.</summary>
        void Ripple(in Bit q, double r, int rgb, double thick)
        {
            const int n = 18; var s = Mist; int at = s.Count; double w = .05 + r * .1;
            for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n, c = Math.Cos(a), e = Math.Sin(a); for (int j = -1; j < 2; j++) { double d = Math.Max(0, r + j * w); s.Vertex(q.X + c * d, q.Y, q.Z + e * d, 0, 1, 0, rgb, j == 0 ? thick : 0, 8); } }
            for (int i = 0; i < n; i++) for (int j = 0; j < 2; j++) { int a = at + i * 3 + j, b = at + (i + 1) % n * 3 + j; s.Tri(a, b, a + 1); s.Tri(b, b + 1, a + 1); }
        }
    }
}
