using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- demons: the spitter's fiery sac, the kindler's burning hair, tails that lash ---- */

        Pose sac, blaze;
        bool hellish;
        double sacS = 1, sacV, hellT, rage, lash, lashV, burn = 1, fanned;

        /// <summary>The spitter's sac fills before he spits and is slack after it; the kindler's hair flickers, streams behind him, flares up at a blow and dies with him; a demon's tail rises with his temper and cracks like a whip.</summary>
        void Hell(Fighter f, double dt, bool won = false)
        {
            if (sac == null) { int a = Model.Find("sac"), b = Model.Find("blaze"); sac = a < 0 ? none : Bones[a]; blaze = b < 0 ? none : Bones[b]; hellish = tl[0] != none && (k == "imp" || k == "spitter" || k == "devourer" || k == "kindler" || k == "changeling" || k == "lender"); }
            if (!hellish) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), limp = dead || f != null && f.SleepT > 0;
            double e = dead ? Ease(Fallen) : 0;
            if (!still)
            {
                hellT += dt; rage = To(rage, limp ? 0 : f == null ? .5 * Clamp((Sin(idle * .7) - .3) / .3) : won ? .6 : Math.Max(guard * .5, Math.Max(wind, atk > 0 || special > 0 ? 1 : 0)), dt, 7);
                double full = limp ? .85 : f == null ? 1 + .12 * rage : atk > 0 ? .72 : 1 + .38 * wind, aside = limp ? 0 : atk > 0 ? Sin(Math.Min(1, atk) * Math.PI * 2) * (blow % 2 == 0 ? .5 : -.5) : won ? .35 * Sin(hellT * 6) : 0;
                for (double left = dt; left > 1e-6; left -= .01) { double h = Math.Min(.01, left); sacV += ((full - sacS) * 240 - sacV * 13) * h; sacS += sacV * h; lashV += ((aside - lash) * 190 - lashV * 12) * h; lash += lashV * h; }
                burn = To(burn, dead ? .12 : (limp ? .75 : 1) + .4 * rage, dt, dead ? 2.5 : 8); fanned = To(fanned, limp ? 0 : m, dt, 5);
            }
            if (sac != none) { double s = Clamp(sacS + (still || dead ? 0 : .035 * Sin(hellT * 2.6)), .6, 1.55); sac.SX *= (float)(.4 + .6 * s); sac.SY *= (float)(.3 + .7 * s); sac.SZ *= (float)s; }
            if (blaze != none)
            {
                double live = still ? 0 : Math.Min(1, burn), a = Sin(hellT * 17) * .5 + Sin(hellT * 29 + 1) * .5, b = Sin(hellT * 13 + 2) * .5 + Sin(hellT * 23) * .5;
                blaze.SY *= (float)(burn * (1 + .13 * a * live)); blaze.SX *= (float)(Math.Min(1.15, .3 + .7 * burn) * (1 + .06 * b * live)); blaze.SZ *= (float)(Math.Min(1.15, .3 + .7 * burn) * (1 - .06 * b * live));
                blaze.RX -= (float)(.5 * fanned + .07 * b * live); blaze.RZ += (float)(.09 * a * live);
            }
            double up = rage * (1 - e), tip = up * .1 * Sin(hellT * 15);
            tl[0].RX += (float)(.3 * up); tl[1].RX += (float)(.22 * up); tl[2].RX += (float)(.3 * up + tip);
            for (int i = 0; i < 3; i++) tl[i].RY += (float)(lash * (.5 + .45 * i) * (1 - e));
        }
    }
}
