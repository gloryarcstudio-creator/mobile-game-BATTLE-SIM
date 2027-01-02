using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the sky folk's wings: `hook` and `maul` are the arms of them, `quillL` and `quillR` the hands ---- */

        Pose quillL, quillR;
        double spread = .3, trail, trailV;

        /// <summary>The long feathers at the end of a wing trail behind each stroke and whip after it; while their owner waits the wings are half folded behind the back, and in battle they open.</summary>
        void Quills(Fighter f, double dt, bool won = false)
        {
            if (quillL == null) { int a = Model.Find("quillL"), b = Model.Find("quillR"); quillL = a < 0 ? none : Bones[a]; quillR = b < 0 ? none : Bones[b]; }
            if (quillL == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0); double e = dead ? Ease(Fallen) : 0, up = maul.RZ;
            if (!still)
            {
                spread = To(spread, dead ? .8 : f == null ? .3 + .12 * Sin(idle * .7) : f.SleepT > 0 ? .15 : won || m > .5 || f.Target != null ? 1 : .5, dt, 4);
                for (double left = dt; left > 1e-6; left -= .01) { double h = Math.Min(.01, left); trailV += ((up - trail) * 260 - trailV * 17) * h; trail += trailV * h; }
            }
            double fold = 1 - spread, lag = Clamp((trail - up) * 1.5, -.6, .6) * (1 - e);
            maul.RY += (float)(.75 * fold); hook.RY -= (float)(.75 * fold); maul.RZ -= (float)(.12 * fold); hook.RZ += (float)(.12 * fold);
            quillR.RZ += (float)(lag - .85 * fold); quillL.RZ -= (float)(lag - .85 * fold);
        }

        /// <summary>The owl and the harpy stand on their legs while they wait.</summary>
        void Perched() { legL.RX += (float)((-.05 - legL.RX) * fold); legR.RX += (float)((.05 - legR.RX) * fold); kneeL.RX *= (float)(1 - fold); kneeR.RX *= (float)(1 - fold); legL.RZ -= (float)(.06 * fold); legR.RZ += (float)(.06 * fold); }
    }
}
