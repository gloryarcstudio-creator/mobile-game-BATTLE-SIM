using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the mushroom folk ---- */

        Pose brim;
        double brimX, brimXV, brimZ, brimZV, brimY, brimYV; bool brimOn;

        /// <summary>The cap sits on a soft stem: it trails after the head, is pressed flat by a step or a landing and springs up again.</summary>
        void Brim(Fighter f, double dt)
        {
            if (brim == null) { int i = Model.Find("brim"); brim = i < 0 ? none : Bones[i]; }
            if (brim == none) return;
            double x = body.RX + head.RX - .3 * Hit, z = body.RZ + head.RZ, y = body.Y + (f == null || dead ? 0 : .05 * m * Math.Abs(Sin(phase)) + .02 * (1 - m) * Sin(idle * 2.1));
            if (!brimOn) { brimOn = true; brimX = x; brimZ = z; brimY = y; }
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0); if (still) { brimX = x; brimZ = z; brimY = y; brimXV = brimZV = brimYV = 0; return; }
            for (double left = dt; left > 1e-6; left -= .01)
            {
                double h = Math.Min(.01, left);
                brimXV += ((x - brimX) * 170 - brimXV * 8) * h; brimX += brimXV * h; brimZV += ((z - brimZ) * 170 - brimZV * 8) * h; brimZ += brimZV * h; brimYV += ((y - brimY) * 260 - brimYV * 9) * h; brimY += brimYV * h;
            }
            double Soft(double v, double top) => top * Math.Tanh(v / top);
            brim.RX += (float)Soft((brimX - x) * .8, .3); brim.RZ += (float)Soft((brimZ - z) * .8, .3); double q = Soft((brimY - y) * 2.2, .16); brim.SY *= (float)(1 + q); brim.SX *= (float)(1 - .45 * q); brim.SZ *= (float)(1 - .45 * q);
        }
    }
}
