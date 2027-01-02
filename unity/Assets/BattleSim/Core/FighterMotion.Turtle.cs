using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the turtle goes into his shell like a real one ---- */
        double tuck, tuckT, peek;

        /// <summary>He drops on his belly and draws head, arms and legs in, so that only the dome of the shell is left, rocking a little; before the time is up the head looks out to one side and the other, then he gets up.</summary>
        void Tuck(Fighter f, double dt)
        {
            bool hid = f != null && !f.Dead && f.InShT > .22; if (f != null && f.Dead) { tuck = peek = 0; return; }
            tuckT = hid ? tuckT + dt : 0; tuck = To(tuck, hid ? 1 : 0, dt, hid ? 13 : 8); peek = To(peek, hid && f.InShT < 1.15 ? 1 : 0, dt, 9); if (tuck < .004) return;
            double t = Ease(tuck), o = 1 - t, rock = hid ? Math.Exp(-tuckT * 3.2) * .22 * Sin(tuckT * 17) : 0, kick = .1 * Hit, look = peek * (f == null ? 0 : Sin((1.15 - f.InShT) * 7.5) * .55);
            body.RX = (float)(body.RX * o + (Math.PI / 2 - .04 - .16 * peek) * t); body.RY *= (float)o; body.RZ = (float)(body.RZ * o + (rock + kick) * t); body.Y = (float)(body.Y * o + (.17 + .1 * Math.Abs(rock)) * t); body.Z = (float)(body.Z * o - 1.02 * t); body.X *= (float)o; // his middle stays where he stood
            hook.Size(1 + .26 * t, 1 + .24 * t, 1 + .42 * t); hook.Z += (float)(.17 * t);
            double less = 1 - .72 * t; legL.Size(less, less, less); legR.Size(less, less, less); armL.Size(less, less, less); armR.Size(less, less, less);
            legL.Y += (float)(.18 * t); legR.Y += (float)(.18 * t); armL.Y -= (float)(.2 * t); armR.Y -= (float)(.2 * t); armL.X *= (float)(1 - .45 * t); armR.X *= (float)(1 - .45 * t); legL.Z -= (float)(.1 * t); legR.Z -= (float)(.1 * t);
            if (tuck > .8) legL.Off = legR.Off = armL.Off = armR.Off = true;
            double inn = t * (1 - .8 * peek), s = 1 - .3 * inn - .08 * t * peek; head.Size(s, s, s); head.Y += (float)(.42 * t * peek - .34 * inn); head.Z += (float)(.12 * t * peek - .05 * inn); // the head comes last and looks out first
            head.RX = (float)(head.RX * o - (.85 * peek + .3 * (1 - peek)) * t); head.RY = (float)(head.RY * o); head.RZ = (float)(head.RZ * o - look * t);
        }
    }
}
