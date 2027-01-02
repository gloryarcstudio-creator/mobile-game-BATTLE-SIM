using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- eyebrows ---- */
        Pose browL, browR;
        double browUp, browKnit, browSly, browBy;

        /// <summary>His eyebrows: knit over the nose in a fight and at a blow, high and slanting in fear, raised in joy; before the battle one of them goes up now and then with a glance.</summary>
        void Brows(Fighter f, double dt, bool won, bool still)
        {
            if (browL == null) { int a = Model.Find("browL"), b = Model.Find("browR"); browL = a < 0 ? none : Bones[a]; browR = b < 0 ? none : Bones[b]; browBy = a < 0 ? 0 : Math.Abs(Model.Bones[a].Pos[0]) * .3; }
            if (browL == none || browR == none) return;
            double up = 0, knit = 0, sly = 0; var t = f?.Target;
            if (dead) { up = .2; knit = -.25; }
            else if (f == null) { if (drowsy > .05) up = .35 * drowsy; else { double p = Sin(born * 3.1 + gazeN * 41.37) * 437.585; p -= Math.Floor(p); if (p < .22) sly = 1; else if (p > .86) knit = .5; } }
            else if (f.SleepT > 0 || f.SunT > 0) up = .3;
            else if (f.FearT > 0) { up = 1; knit = -1; }
            else if (Hit > .3f) { up = -.35; knit = .9; }
            else if (won) { up = .75; knit = -.45; }
            else if (atk > 0 || special > 0) { up = -.45; knit = 1; }
            else { double near = t == null ? 0 : 1 - Clamp((Math.Sqrt((t.X - f.X) * (t.X - f.X) + (t.Z - f.Z) * (t.Z - f.Z)) - 2) / 6); knit = .25 + .45 * near - .9 * worn; up = -.2 * near + .15 * worn; }
            if (!still || dead) { browUp = To(browUp, up, dt, 11); browKnit = To(browKnit, knit, dt, 11); browSly = To(browSly, sly, dt, 9); }
            float y = (float)(browUp * browBy), x = (float)(Math.Max(0, browKnit) * browBy * .3), turn = (float)(browKnit * .3), one = (float)(browSly * browBy * .9); bool left = Sin(born * 7.7) > 0;
            browL.Y += y + (left ? one : -one * .25f); browR.Y += y + (left ? -one * .25f : one); browL.X += x; browR.X -= x; browL.RZ -= turn; browR.RZ += turn;
        }
    }
}
