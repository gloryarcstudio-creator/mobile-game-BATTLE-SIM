using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the fairy people's wings (the pixie flies on hers and beats them in State) ---- */

        double beat, beatV = 1.8, beatA = .22, ajar = .15, wings = -1;

        /// <summary>Wings open and close slowly while a fairy stands, flutter as she runs, stand wide open and tremble as she casts, and hang when she sleeps or falls.</summary>
        void Fae(Fighter f, double dt, bool won = false)
        {
            if (wings < 0) wings = k == "enchant" ? 11 : k == "shrinker" ? 19 : k == "gatekeeper" ? 12 : k == "whisper" ? 9 : 0;
            if (wings == 0) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), limp = dead || f != null && f.SleepT > 0;
            if (!still)
            {
                double cast = limp ? 0 : Math.Max(wind, atk > 0 || special > 0 ? 1 : 0), run = limp ? 0 : Math.Max(m, won ? .8 : 0), busy = Math.Max(cast, run);
                beatV = To(beatV, 1.8 + (wings - 1.8) * busy, dt, 5); beat = (beat + beatV * dt) % (Math.PI * 2);
                beatA = To(beatA, limp ? 0 : cast > run ? .1 : .22 + .12 * run, dt, 6); ajar = To(ajar, limp ? .7 : cast > .5 ? -.2 : .15 + .1 * Hit, dt, limp ? 3 : 7);
            }
            double q = ajar + beatA * Sin(beat), low = limp ? .3 * Clamp((ajar - .15) / .5) : .08 * Sin(beat - .9) * beatA / .22;
            hook.RY -= (float)q; maul.RY += (float)q; hook.RZ += (float)low; maul.RZ -= (float)low;
        }
    }
}
