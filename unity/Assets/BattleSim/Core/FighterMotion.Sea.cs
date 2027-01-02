using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the sea folk: the triton's crest, the siren's tail ---- */

        Pose crest;
        double risen, crestV, swimT;

        /// <summary>The triton's crest lies low while he is calm and stands up before a blow, at a hit and in joy; the siren swims in the air with a wave that runs down her tail to the fluke.</summary>
        void Sea(Fighter f, double dt, bool won = false)
        {
            if (crest == null) { int i = Model.Find("crest"); crest = i < 0 ? none : Bones[i]; }
            bool swims = k == "siren" && tl[0] != none; if (crest == none && !swims) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), limp = dead || f != null && f.SleepT > 0;
            if (crest != none)
            {
                double want = limp ? 0 : f == null ? .25 + .75 * Clamp((Sin(idle * .8 + 1) - .3) / .3) : Math.Max(Math.Max(guard * .7, wind), Math.Max(atk > 0 || special > 0 ? 1 : .15 + .25 * m, Math.Max(Hit, won ? 1 : 0)));
                if (!still) for (double left = dt; left > 1e-6; left -= .01) { double h = Math.Min(.01, left); crestV += ((want - risen) * 170 - crestV * 15) * h; risen += crestV * h; }
                float s = (float)(.75 + .27 * Clamp(risen, -.1, 1.15)); crest.SY *= s; crest.SZ *= s;
            }
            if (!swims) return;
            if (!still && !dead) swimT += dt * (2.1 + 2.6 * m);
            double live = dead ? 1 - Ease(Fallen) : 1, big = (limp ? .25 : .1 + .16 * m + (won ? .08 : 0)) * live;
            if (dead) { double e = 1 - live; tl[0].RX -= (float)(droop * e); tl[0].RZ *= (float)(1 - .6 * e); tl[1].RX -= (float)((fallBack < 0 ? 1.0 : .6) * e); tl[2].RX -= (float)((fallBack < 0 ? 1.15 : .7) * e); } // stretched out along the ground, not curled into it
            for (int i = 0; i < 3; i++) tl[i].RX += (float)(big * (.55 + .5 * i) * Sin(swimT - i * .95) + (i == 0 ? .28 * m * live : 0)); // streaming out behind her as she goes
        }
    }
}
