using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the crystal folk: splinters that float about them (bone `orbit`) ---- */

        Pose orbit;
        double orbA, orbV = .5, orbR = 1, orbT;

        /// <summary>Splinters (and the beekeeper's bees, round his hive) go round a crystal fighter slowly and bob; they whirl and spread as he strikes, start aside at a hit, and sink and go out when he falls. The opal's rays turn behind her like a wheel.</summary>
        void Gems(Fighter f, double dt, bool won = false)
        {
            if (orbit == null) { int i = Model.Find("orbit"); orbit = i < 0 ? none : Bones[i]; }
            if (orbit == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), limp = dead || f != null && f.SleepT > 0;
            if (!still)
            {
                orbT += dt; double busy = limp || f == null ? 0 : won ? .8 : Math.Max(Math.Max(wind, .3 * m), atk > 0 || special > 0 ? 1 : 0);
                orbV = To(orbV, limp ? .15 : (k == "bee" ? 1.6 : .5) + 3.2 * busy, dt, 4); orbA = (orbA + orbV * dt) % (Math.PI * 2);
                orbR = To(orbR, dead ? .001 : (limp ? .8 : 1) + .12 * busy + .25 * Hit, dt, dead ? 3 : 9);
            }
            if (k == "prism") orbit.RZ += (float)orbA; else { orbit.RY += (float)orbA; orbit.Y += (float)(limp ? -.12 : .035 * Sin(orbT * 1.9)); }
            orbit.SX *= (float)orbR; orbit.SY *= (float)(k == "prism" || dead ? orbR : 1); orbit.SZ *= (float)orbR;
        }
    }
}
