using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the undead: the green fire that keeps them going, skulls that sit loose on their necks ---- */

        Pose soul;
        bool loose;
        double fire = 1, soulT, pop, popV, twist, twistV, wasHit, rollOff;

        /// <summary>The fire in a dead man's ribs, visor or staff flickers, flares up before a blow and goes out when he falls; a skeleton's skull jumps on its neck when he is struck and rolls off at the end.</summary>
        void Grave(Fighter f, double dt, bool won = false)
        {
            if (soul == null) { int a = Model.Find("soul"); soul = a < 0 ? none : Bones[a]; loose = k == "skeleton" || k == "bones"; }
            if (soul == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), limp = dead || f != null && f.SleepT > 0;
            if (!still)
            {
                soulT += dt; double want = dead ? .001 : limp ? .6 : won ? 1.2 : f == null ? 1 : 1 + .16 * guard + .45 * Math.Max(wind, atk > 0 || special > 0 ? 1 : 0);
                fire = To(fire, want, dt, dead ? 3 : 9);
            }
            double live = still ? 0 : Math.Min(1, fire), p = Sin(soulT * 15) * .5 + Sin(soulT * 26 + 1) * .5, q = Sin(soulT * 11 + 2) * .5 + Sin(soulT * 19) * .5;
            soul.SY *= (float)(fire * (1 + .13 * p * live)); soul.SX *= (float)(Math.Pow(fire, .6) * (1 + .07 * q * live)); soul.SZ *= (float)(Math.Pow(fire, .6) * (1 - .07 * q * live));
            soul.RZ += (float)(.1 * q * live); soul.RX -= (float)(.35 * m * live);
            if (!loose) return;
            if (!still)
            {
                if (Hit > wasHit + .25 && !dead) { popV = Math.Max(popV, 1.5); twistV += hitX >= 0 ? 7 : -7; }
                if (won && pop <= 0 && popV <= 0 && Sin(soulT * 5) > .97) popV = 1.1;
                wasHit = Hit;
                for (double left = dt; left > 1e-6; left -= .01) { double h = Math.Min(.01, left); popV -= 11 * h; pop += popV * h; if (pop < 0) { pop = 0; popV = popV < -.5 ? -popV * .35 : 0; } twistV += (-twist * 130 - twistV * 9) * h; twist += twistV * h; }
                rollOff = To(rollOff, dead ? Ease(Fallen) : 0, dt, 4);
            }
            head.Y += (float)(pop + .16 * rollOff); head.RY += (float)(Clamp(twist, -.7, .7) + .9 * rollOff * (hitX >= 0 ? 1 : -1)); head.RZ += (float)(.12 * Clamp(twist, -.7, .7));
        }
    }
}
