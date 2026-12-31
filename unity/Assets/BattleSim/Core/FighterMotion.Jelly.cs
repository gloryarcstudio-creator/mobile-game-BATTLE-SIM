using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the jelly folk ---- */

        /// <summary>The copycat's mirror. While he waits he turns it to himself and makes faces at it; before a foe he holds it up to him, and strikes with it. The arm is jelly: it lags behind each hop.</summary>
        void Glass(bool fight, double z, double wind, double u, double hop)
        {
            double t = idle % 9, vain = fight ? 0 : Ease((t - 2.5) / .7) * (1 - Ease((t - 7) / .7)); // seven seconds in nine he looks about him, then at himself
            glass.RY = (float)(-1.25 * vain - .55 * z + .2 * wind);
            glass.RX = (float)(-.18 * hop * m + .1 * m + .95 * z - .55 * wind + .05 * Sin(idle * 2.6 - .9) + (u < 1 ? .3 * Sin(u * 17) * Math.Exp(-u * 4) * u : 0));
            glass.RZ = (float)(.16 * hop * m - .1 * m + .08 * vain + .05 * Sin(idle * 1.7));
            if (vain <= 0) return;
            headP.RY += (float)(.32 * vain); headP.RZ += (float)(.13 * vain * Sin(idle * 3.1)); headP.RX -= (float)(.1 * vain * Math.Max(0, Sin(idle * 1.9)));
        }
    }
}
