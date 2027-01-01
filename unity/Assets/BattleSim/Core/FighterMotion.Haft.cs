using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- a heavy haft: one hand carries it, two hands strike with it ---- */

        static bool Hafts(string k) => k == "headsman" || k == "lumber" || k == "reaper" || k == "troll" || k == "avenger";
        double joined; // how far the left hand is on the haft
        /// <summary>How far the left hand is from the haft it holds, in the model's measure; NaN while he holds it in one hand.</summary>
        public double HandOff { get; private set; } = double.NaN;

        static double[] Out(double[][] a, double[] v) => new[] { a[0][0] * v[0] + a[1][0] * v[1] + a[2][0] * v[2], a[0][1] * v[0] + a[1][1] * v[1] + a[2][1] * v[2], a[0][2] * v[0] + a[1][2] * v[1] + a[2][2] * v[2] };
        static double[][] Out(double[][] a, double[][] b) => new[] { Out(a, b[0]), Out(a, b[1]), Out(a, b[2]) };
        static double[] Plus(double[] a, double[] b, double k = 1) => new[] { a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k };

        /// <summary>Before a foe the left hand takes the haft too: the blow keeps its way, the hands come together before the chest, and the left one slides down to the right one as it falls.</summary>
        void Haft(Fighter f, double dt)
        {
            if (along == null) Shaft(); HandOff = double.NaN; if (ahead < .6) return; var t = f?.Target; bool near = false;
            if (t != null && !t.Dead && t.Team != f.Team) { double dx = t.X - f.X, dz = t.Z - f.Z; near = Math.Sqrt(dx * dx + dz * dz) - f.R - t.R < f.Def.Range + 2.4; }
            joined = To(joined, near && !joyful && Fit(f) && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0) ? 1 : 0, dt, 8); double q = Ease(joined); if (f == null || q < .01) return;
            // where the hand and the haft are now, in the body's space
            var upper = Axes(armR); var elbow = Plus(new double[] { armR.X, armR.Y, armR.Z }, upper[1], -.27); var fore = Out(upper, Axes(elbR)); var hand = Plus(elbow, Out(fore, new double[] { wriR.X, wriR.Y, wriR.Z })); var all = Out(fore, Axes(wriR)); var d = Out(all, along);
            var pole = Plus(Plus(elbow, new double[] { armR.X, armR.Y, armR.Z }, -.5), hand, -.5); pole[1] -= .02;
            double fall = atk > 0 ? Ease((1 - atk) / .2) * (1 - Ease((1 - atk - .4) / .5)) : 0, lead = .3 - .15 * fall, left = -.33; var to = new[] { hand[0] * (1 - .72 * q), hand[1], hand[2] };
            for (int i = 0; i < 8; i++)
            {   // nearer to the left shoulder until the left arm is long enough
                double x = to[0] + d[0] * lead - left, y = to[1] + d[1] * lead - armL.Y, z = to[2] + d[2] * lead - armL.Z, over = Math.Sqrt(x * x + y * y + z * z) - .56; if (over <= 0) break; double l = (over + .01) * .6 / (over + .56) * q; to[0] -= x * l; to[1] -= y * l; to[2] -= z * l * .6;
            }
            var e = Hand(armR, elbR, to, pole, 1); Set(wriR, Into(e, all[0]), Into(e, all[1]), Into(e, all[2]), 1);
            var other = Plus(to, d, lead); Hand(armL, elbL, other, new[] { -.7, -1, -.1 }, q); if (q > .99) { var a = Axes(armL); var b = Plus(Plus(new double[] { armL.X, armL.Y, armL.Z }, a[1], -.27), Out(a, Axes(elbL))[1], -.28); HandOff = Math.Sqrt(Dot(Plus(b, other, -1), Plus(b, other, -1))); }
        }
    }
}
