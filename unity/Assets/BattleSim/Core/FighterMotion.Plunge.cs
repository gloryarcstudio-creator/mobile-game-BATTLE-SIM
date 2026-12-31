using System;

namespace BattleSim.Core
{
    /// <summary>Over the edge: whoever has no ground under him any more beats the air, kicks and turns over, all the way down to the water.</summary>
    public partial class FighterMotion
    {
        double plungeT, plungeTurn, plungePush, plungeLean, over; bool limp; // limp: he was dead before he went over
        /// <summary>How long he has been falling, seconds; 0 with ground under his feet.</summary>
        public double Plunging => plungeT;

        /// <summary>Is he falling? Notes at the first moment which way he was pushed, and how hard.</summary>
        void Edge(Fighter f, double dt)
        {
            bool falls = f.Y < -.08 && !f.Removed && !f.Under && f.Inside == null && (plungeT > 0 || !f.Dead || f.DeadT < 5.9) && (f.Dead || !f.Def.Has("fly")); // the long dead sink into the ground: that is no fall
            if (!falls) { plungeT = 0; over = To(over, 0, dt, 12); return; }
            if (plungeT <= 0)
            {
                double c = Math.Cos(f.Face), s = Sin(f.Face), x = f.KX * c - f.KZ * s, z = f.KX * s + f.KZ * c, push = Math.Sqrt(x * x + z * z); limp = dead; plungeTurn = 0;
                plungePush = Clamp(.3 + push / 5, .3, 1) * (z > .3 || push < .3 && rnd.NextDouble() < .5 ? 1 : -1); plungeLean = Clamp(x * .12, -.45, .45) + (rnd.NextDouble() - .5) * .3; // pushed from the front he goes over backwards
            }
            plungeT += dt; over = To(over, 1, dt, 9); plungeTurn += dt * plungePush * (limp ? 1.2 + 1.6 * plungeT : 1 + 4 * plungeT);
        }

        /// <summary>Laid over the pose: limbs first, then the whole figure turned about its middle.</summary>
        void Plunge(Fighter f)
        {
            if (over < .01) return; double q = over, t = idle * (heavy ? 9 : 13), wild = limp ? 0 : q; float Mixed(float from, double to, double k) => (float)(from + (to - from) * k);
            if (rig == "human")
            {
                bool full = k == "bomber" || k == "hammer" || k == "banner"; // both hands full: only his legs can help him
                if (!full)
                {   // wide rowing circles, one arm behind the other
                    armL.RX = Mixed(armL.RX, -1.9 + 1.0 * Sin(t), wild); armR.RX = Mixed(armR.RX, -1.9 + 1.0 * Sin(t + 2.4), wild); armL.RZ = Mixed(armL.RZ, -.75 + .45 * Math.Cos(t), wild); armR.RZ = Mixed(armR.RZ, .75 - .45 * Math.Cos(t + 2.4), wild);
                    armL.RY = Mixed(armL.RY, 0, wild); armR.RY = Mixed(armR.RY, 0, wild); elbL.RX = Mixed(elbL.RX, -.45 - .3 * Sin(t + 1), wild); elbR.RX = Mixed(elbR.RX, -.45 - .3 * Sin(t + 3.4), wild);
                }
                legL.RX = Mixed(legL.RX, -.45 + .75 * Sin(t * .8), wild); legR.RX = Mixed(legR.RX, -.45 - .75 * Sin(t * .8), wild); kneeL.RX = Mixed(kneeL.RX, .85 + .55 * Math.Cos(t * .8), wild); kneeR.RX = Mixed(kneeR.RX, .85 - .55 * Math.Cos(t * .8), wild);
                legL.RZ = Mixed(legL.RZ, -.2, wild); legR.RZ = Mixed(legR.RZ, .2, wild); body.RX = Mixed(body.RX, .1 * Sin(t * .5), wild); body.RY = Mixed(body.RY, .25 * Sin(t * .5 + 1), wild); head.RX = Mixed(head.RX, -.25, wild);
            }
            else if (rig != "engine")
            {
                for (int i = 0; i < 4; i++) { leg[i].RX = Mixed(leg[i].RX, (i < 2 ? -.3 : .3) + .7 * Sin(t + i * 1.9), wild); shin[i].RX = Mixed(shin[i].RX, (i < 2 ? .7 : -.6) + .4 * Sin(t + i * 1.9 + 1), wild); }
                headP.RX -= (float)(.25 * wild); wingL.RZ -= (float)((.5 + .5 * Sin(t)) * wild); wingR.RZ += (float)((.5 + .5 * Sin(t)) * wild);
            }
            /* turned about his middle, which goes straight down */
            double a = root.RX, b = root.RY, c = root.RZ, mid = rig == "human" ? (legL.Y > .2 ? legL.Y : .7) * 1.25 : .6; Lever(a, b, c, mid, out double x0, out double y0, out double z0);
            root.RX += (float)(plungeTurn * q); root.RZ += (float)(plungeLean * Math.Min(1, plungeT * 2.5) * q); Lever(root.RX, b, root.RZ, mid, out double x1, out double y1, out double z1); root.X -= (float)(x1 - x0); root.Y -= (float)(y1 - y0); root.Z -= (float)(z1 - z0);
        }
        /// <summary>Where the end of an upright lever of length h comes to when turned by X(a) * Y(b) * Z(c).</summary>
        static void Lever(double a, double b, double c, double h, out double x, out double y, out double z)
        {
            double u = -h * Sin(c), v = h * Math.Cos(c), w = -u * Sin(b); x = u * Math.Cos(b); y = v * Math.Cos(a) - w * Sin(a); z = v * Sin(a) + w * Math.Cos(a);
        }
    }
}
