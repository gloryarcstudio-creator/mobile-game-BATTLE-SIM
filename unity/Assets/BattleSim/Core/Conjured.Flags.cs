using System;

namespace BattleSim.Core
{
    /// <summary>What marks the end of a battle: the victors' banner drops in behind them and sticks in the ground; where the beaten lie leans their torn flag, two of them when nobody has won.</summary>
    public sealed partial class Conjured
    {
        /// <summary>The end of the battle, once it is decided.</summary>
        public Muster End;
        /// <summary>The armies' colours: main, dark and light, blue's first.</summary>
        public int[][] Colours = { new[] { 0x3d6fd6, 0x274a9a, 0x8fb0f0 }, new[] { 0xd6463d, 0x9a2f28, 0xf09a8f } };
        const int Wood = 0x7a5232, WoodDark = 0x5a3a22;

        void Flags()
        {
            if (End == null) return;
            foreach (var g in End.Flags)
            {
                double t = End.Time - (g.Torn ? .1 : Muster.Pause + .35); if (t <= 0) continue; var c = Colours[g.Team]; double y = b == null || Battle.Map == null ? 0 : Battle.Map.HillY(g.X, g.Z);
                if (g.Torn) Rag(g.X, y, g.Z, g.Yaw, t, c); else Gonfalon(g.X, y, g.Z, g.Yaw, t, c);
            }
        }

        /// <summary>A long banner hanging from a crossbar, swallow-tailed, a lozenge and two chevrons on it.</summary>
        void Gonfalon(double x, double y, double z, double yaw, double t, int[] c)
        {
            double fall = Clamp(t / .28), sway = t < .28 ? 0 : .16 * Math.Exp(-(t - .28) * 4.5) * Math.Sin((t - .28) * 21), up = 6 * (1 - fall * fall), open = Clamp((t - .3) / .45); open = 1 - (1 - open) * (1 - open); const double tall = 3.9, half = .78; double cy = Math.Cos(yaw), sy = Math.Sin(yaw);
            double[] At(double a, double h, double d) { double a1 = a * Math.Cos(sway) + h * Math.Sin(sway), h1 = h * Math.Cos(sway) - a * Math.Sin(sway); return new[] { x + a1 * cy + d * sy, y + up + h1, z - a1 * sy + d * cy }; } // across, up, toward the eye
            void Pole(double a0, double h0, double a1, double h1, double w, int rgb) { var p = At(a0, h0, 0); var q = At(a1, h1, 0); Sketch.Rope(Solid, p[0], p[1], p[2], q[0], q[1], q[2], 0, w, rgb, 1, 0, 6); }
            Pole(0, -.3, 0, tall, .055, Wood); Pole(-half - .12, tall - .3, half + .12, tall - .3, .042, WoodDark); foreach (var (a, h, r) in new[] { (0.0, tall + .08, .11), (-half - .15, tall - .3, .065), (half + .15, tall - .3, .065) }) { var p = At(a, h, 0); Effects.Ball(Solid, p[0], p[1], p[2], r, Gold, 1); }
            const int n = 8, m = 8; double len = 1.95 * open + .05; double[] Cloth(double u, double v) // u from -1 to 1 across, v from 0 at the bar to 1
            {
                double tail = v > .74 ? (v - .74) / .26 : 0, cut = (1 - Math.Abs(u)) * .4 * tail, wave = v * (.13 * Math.Sin(now * 3.1 + v * 4 + u * 1.2) + .05 * Math.Sin(now * 5.3 + u * 3)); return At(u * half * (1 - .06 * v), tall - .33 - (v - cut * .55) * len, .07 + wave);
            }
            int first = Solid.Count; for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++)
                {
                    double u = i * 2.0 / n - 1, v = j / (double)m; var p = Cloth(u, v); var q = Cloth(u + .02, v); var r = Cloth(u, v + .02); double ux = q[0] - p[0], uy = q[1] - p[1], uz = q[2] - p[2], vx = r[0] - p[0], vy = r[1] - p[1], vz = r[2] - p[2], nx = vy * uz - vz * uy, ny = vz * ux - vx * uz, nz = vx * uy - vy * ux, l = Math.Sqrt(nx * nx + ny * ny + nz * nz) + 1e-9;
                    if ((nx * sy + nz * cy) < 0) l = -l; Solid.Vertex(p[0], p[1], p[2], nx / l, ny / l, nz / l, Math.Abs(u) > .8 ? c[1] : c[0], .8 + .2 * v);
                }
            for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { int a = first + j * (n + 1) + i; Solid.Tri(a, a + n + 1, a + 1); Solid.Tri(a + 1, a + n + 1, a + n + 2); }
            double[] Mark(double a, double h) { var p = Cloth(a / half, (.33 * tall - h) / 1.95); return new[] { p[0] + sy * .025, p[1], p[2] + cy * .025 }; } // a little before the cloth: a lozenge and two chevrons under it, no country's sign
            void Patch(double[] p, double[] q, double[] r, int rgb) => Solid.Facet(p, q, r, rgb, 1, 1, 1, x - sy * 9, y + 2, z - cy * 9);
            if (open > .3)
            {
                const double mid = .83, w = .3, h = .36; Patch(Mark(0, mid + h), Mark(-w, mid), Mark(0, mid), c[2]); Patch(Mark(0, mid + h), Mark(w, mid), Mark(0, mid), Look.Times(c[2], .92)); Patch(Mark(0, mid - h), Mark(-w, mid), Mark(0, mid), Look.Times(c[2], .92)); Patch(Mark(0, mid - h), Mark(w, mid), Mark(0, mid), Look.Times(c[2], .84));
                for (int k = 0; k < 2; k++) foreach (int side in new[] { -1, 1 }) { double top = .36 - k * .24; Patch(Mark(0, top - .2), Mark(side * .5, top + .1), Mark(0, top - .07), c[2]); Patch(Mark(side * .5, top + .1), Mark(side * .5, top - .03), Mark(0, top - .2), c[2]); }
            }
            if (fall >= 1) Clods(x, y, z, t - .28);
        }

        /// <summary>A short pole askew, what is left of the flag hanging from it in tatters.</summary>
        void Rag(double x, double y, double z, double yaw, double t, int[] c)
        {
            double fall = Clamp(t / .24), lean = -.36 + (t < .24 ? 0 : .2 * Math.Exp(-(t - .24) * 4) * Math.Sin((t - .24) * 17)), up = 4 * (1 - fall * fall), cl = Math.Cos(lean), sl = Math.Sin(lean), cy = Math.Cos(yaw), sy = Math.Sin(yaw); const double tall = 2.35;
            double[] At(double a, double h, double d) { double a1 = a * cl + h * sl, h1 = h * cl - a * sl; return new[] { x + a1 * cy + d * sy, y + up + h1, z - a1 * sy + d * cy }; }
            var p0 = At(0, -.25, 0); var p1 = At(0, tall, 0); Sketch.Rope(Solid, p0[0], p0[1], p0[2], p1[0], p1[1], p1[2], 0, .048, Wood, 1, 0, 6); Effects.Ball(Solid, p1[0], p1[1], p1[2], .08, 0x9aa0aa, 1);
            int dull = Look.Mix(Look.Times(c[0], .82), 0x6a5a4a, .22), dark = Look.Mix(Look.Times(c[1], .85), 0x5a4a3a, .25); const int rows = 6; double high = .98 / rows;
            for (int j = 0; j < rows; j++) // strips of cloth, each torn off at its own length
            {
                double len = new[] { 1.2, .8, 1.35, 1, 1.1, .6 }[j], h0 = tall - .06 - j * high; const int n = 7; double[] P(double u, double edge) { double a = u * len, beat = Math.Sin(now * 4.2 - a * 2.9 + j * .35 * Math.Max(0, a - .4)); return At(.03 + a, h0 - edge * high * (1 - .8 * Math.Max(0, (a - .45) / (len - .4))) - .2 * a * a, .02 + .12 * a * beat); }
                for (int i = 0; i < n; i++) { double u0 = i / (double)n, u1 = (i + 1) / (double)n; var a = P(u0, 0); var b0 = P(u1, 0); var d = P(u0, 1); var e = P(u1, 1); int col = j == 0 || j == rows - 1 ? dark : dull; Solid.Facet(a, b0, d, col, .95, 1, .95, x - sy * 9, y + 2, z - cy * 9); if (i < n - 1) Solid.Facet(b0, e, d, col, 1, 1, .95, x - sy * 9, y + 2, z - cy * 9); }
            }
            if (fall >= 1) Clods(x, y, z, t - .24);
        }

        /// <summary>Earth thrown up where the pole went in: some lies round it, some still flies.</summary>
        void Clods(double x, double y, double z, double t)
        {
            for (int j = 0; j < 9; j++) { double a = j * 2.4, v = .8 + .7 * H(j, 3), s = Math.Min(t, .5), r = .1 + (j < 5 ? .06 * (j % 2) : v * s), h = j < 5 ? .02 : Math.Max(.02, 3.1 * s * (1 - s / .5) * (.6 + .5 * H(j, 5))); Effects.Ball(Solid, x + Math.Cos(a) * r, y + h, z + Math.Sin(a) * r, .045 + .05 * H(j, 7), j % 2 == 0 ? 0x6b4a2e : 0x553a24, 0); }
        }
    }
}
