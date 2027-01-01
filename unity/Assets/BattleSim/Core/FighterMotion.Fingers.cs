using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- hands with nothing in them ---- */
        Pose fingL, fingR, nailL, nailR;
        double openL = .4, openR = .4, clutch; // clutch: how firmly the left hand holds on to what is in the right one

        /// <summary>A hand with nothing in it is a fist only in a fight: at ease the fingers hang loose, in fear, in joy and at a blow they fly open, and they close round a shaft.</summary>
        void Fingers(Fighter f, double dt, bool won)
        {
            if (fingL == null) { Pose At(string n) { int i = Model.Find(n); return i < 0 ? none : Bones[i]; } fingL = At("fingL"); fingR = At("fingR"); nailL = At("tipL"); nailR = At("tipR"); }
            double held = clutch; clutch = 0; if (fingL == none && fingR == none) return; double l, r, rate = 9;
            if (f == null) { l = .46 + .07 * Sin(idle * .7 + born); r = .46 + .07 * Sin(idle * .6 + born * 2); }
            else if (dead) { l = .7; r = .6; rate = 6; }
            else if (f.SleepT > 0 || f.SunT > 0) { l = .55; r = .5; rate = 4; }
            else if (Hit > .3f) { l = r = .85; rate = 22; }
            else if (f.FearT > 0 || won) { l = r = .96; }
            else if (special > 0) { l = r = .92; rate = 14; }
            else if (atk > 0) { l = r = 0; rate = 24; }
            else { bool near = f.Target != null && Battle.Sq(f.Target.X - f.X, f.Target.Z - f.Z) < 9; l = r = near ? .06 : .34 - .16 * m; }
            l *= 1 - held; if (cord != none) r *= 1 - grip; if (f == null || f.IceT <= 0 && f.StoneT <= 0 || dead) { openL = To(openL, l, dt, rate); openR = To(openR, r, dt, rate); }
            fingL.RZ -= (float)(.86 * openL); nailL.RZ -= (float)(1.1 * openL); fingR.RZ += (float)(.86 * openR); nailR.RZ += (float)(1.1 * openR);
        }
    }
}
