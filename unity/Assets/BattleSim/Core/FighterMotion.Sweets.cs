using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the sweet folk ---- */

        /// <summary>The gum bubble while she waits: blown up in puffs, trembles, bursts, and a new one is chewed soft. The size, 1 = as big as it gets.</summary>
        static double Bubble(double t)
        {
            t = (t + 2.3) % 5; if (t < .5) return .01; // chewing
            if (t < 3.6) { double u = (t - .5) / 3.1, n = u * 4, k = Math.Floor(n); return .01 + .94 * (k + Ease((n - k) * 1.5)) / 4; } // four puffs
            return t < 4.4 ? .95 + .05 * Ease((t - 3.6) / .8) + .03 * Sin((t - 3.6) * 22) * Ease((t - 3.6) * 2) : t < 4.46 ? Clamp(1 - (t - 4.4) / .06, .01) : .01;
        }

        /// <summary>The upper layer of the cake sways a little after the lower one.</summary>
        double Layer => (1 - m) * .035 * Sin(idle * 2.2 - .7) + m * .06 * Sin(phase * 2 - .8);
    }
}
