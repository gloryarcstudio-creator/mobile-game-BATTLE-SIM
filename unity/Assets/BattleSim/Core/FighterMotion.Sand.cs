using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the sand people: what turns by itself ---- */

        Pose halo, disc, swirl;
        double turnT, haloA, discA, swirlA, haloV = .3, discV, swirlV = 3, gust = 1;

        /// <summary>The sun behind the priest's head and the one on his staff turn against each other, faster as he strikes; the weaver's mirror sways on its pole and spins round when she weaves; sand whirls under the duster's hand, swells before a blow and falls with her.</summary>
        void Sand(Fighter f, double dt, bool won = false)
        {
            if (halo == null) { Pose Bone(string n) { int i = Model.Find(n); return i < 0 ? none : Bones[i]; } halo = Bone("halo"); disc = Bone("disc"); swirl = Bone("swirl"); }
            if (disc == none && swirl == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), limp = dead || f != null && f.SleepT > 0;
            if (!still)
            {
                turnT += dt; double busy = limp ? 0 : f == null ? 0 : won ? .7 : Math.Max(wind, atk > 0 || special > 0 ? 1 : 0);
                haloV = To(haloV, limp ? 0 : .3 + 2.4 * busy, dt, 3); haloA = (haloA + haloV * dt) % (Math.PI * 2);
                discV = To(discV, limp ? 0 : busy * 7, dt, 4); discA = (discA + discV * dt) % (Math.PI * 2);
                swirlV = To(swirlV, limp ? 0 : 3 + 8 * busy, dt, 4); swirlA = (swirlA + swirlV * dt) % (Math.PI * 2);
                gust = To(gust, dead ? .001 : (limp ? .5 : 1) + .45 * busy, dt, dead ? 4 : 7);
            }
            if (halo != none) { halo.RZ += (float)haloA; disc.RZ -= (float)(haloA * 2); }
            else if (disc != none) disc.RY += (float)(discA + (dead ? 0 : .3 * Sin(turnT * .9)));
            if (swirl != none) { swirl.RY += (float)swirlA; swirl.SX *= (float)gust; swirl.SZ *= (float)gust; swirl.SY *= (float)(.4 + .6 * gust) * (dead ? (float)gust : 1); }
        }
    }
}
