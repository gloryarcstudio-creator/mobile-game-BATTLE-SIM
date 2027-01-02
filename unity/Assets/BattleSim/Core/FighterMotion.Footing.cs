using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>How he stands while he stands: not like a doll with its feet side by side, but each in a way of his own, and in a fight with the rear foot turned out.</summary>
    public sealed partial class FighterMotion
    {
        static readonly HashSet<string> Stiff = new HashSet<string> { "gear", "undead" }; // wound up or dead, they stand as they were put
        int born; double footing = -1; // the number he was made with; 0 to 1: which way he stands

        /// <summary>guard: how far he is in his fighting stance.</summary>
        void Footing(double guard)
        {
            if (Afloat.Contains(k) || Prowls.ContainsKey(k)) return; if (footing < 0) { double h = Math.Sin(born * 12.9898 + k.Length * 78.233 + k[0]) * 43758.5; footing = h - Math.Floor(h); }
            double w = (1 - m) * (1 - air); if (w < .01) return; double q = w * (1 - Math.Min(1, guard * 1.4)) * (Stiff.Contains(race ?? "") ? .35 : 1), g = w * Math.Min(1, guard), skirt = gowned ? .35 : 1, side = footing * 7 % 1 < .5 ? 1 : -1;
            double apart = .07, outL = .2, outR = .2, ahead = 0; // feet a little apart, toes out
            if (footing < .36) { apart = .125; outL = outR = .3; } // firmly, legs wide
            else if (footing < .74) { ahead = .2; apart = .075; if (side > 0) outL = .42; else outR = .42; } // one foot set forward and turned out, its knee loose
            legL.RZ -= (float)(apart * q * skirt); legR.RZ += (float)(apart * q * skirt); legL.RY -= (float)(outL * q); legR.RY += (float)(outR * q);
            if (ahead > 0) { var leg = side > 0 ? legL : legR; var knee = side > 0 ? kneeL : kneeR; leg.RX -= (float)(ahead * q * skirt); knee.RX += (float)(ahead * .75 * q * skirt); body.RY += (float)(.07 * side * q); }
            legL.RZ -= (float)(.06 * g * skirt); legR.RZ += (float)(.09 * g * skirt); legR.RY += (float)(.5 * g); legL.RY -= (float)(.06 * g); legL.RX -= (float)(.07 * g * skirt); legR.RX += (float)(.06 * g * skirt); // in a fight: the left foot points at the foe, the right one stands across
        }
    }
}
