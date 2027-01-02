using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the dragon and his child ---- */

        /// <summary>The dragon's child cannot keep still: while waiting it hops with a flutter and puts its head on one side; in the air it paddles with its legs.</summary>
        void Child(bool fight, double z)
        {
            double t = idle + 1.3, calm = fight ? 0 : 1, gate = calm * Ease((Sin(t * .8) - .25) / .35), hop = gate * Math.Abs(Sin(t * 5.2)), air = 1 - fold; // three or four hops, then a rest
            body.Y += (float)(.14 * hop); body.RX -= (float)(.07 * hop); double fan = gate * (.16 + .14 * Sin(t * 26)); wingL.RZ -= (float)fan; wingR.RZ += (float)fan;
            headP.RZ += (float)(calm * .24 * Math.Tanh(3 * Sin(t * .55 + 1)) * (1 - gate) + air * .08 * Sin(wing * .5)); headP.RX -= (float)(.12 * hop);
            Palms(fight, z); for (int i = 0; i < 4; i++) leg[i].RX += (float)((i < 2 ? .35 : -.45) * hop + air * (1 - z) * .28 * Sin(wing * .7 + i * 1.7));
        }

        /// <summary>Until the battle the dragons stand on their own feet, a little heavier on one side and then on the other; the wings lift them when it begins.</summary>
        void Landed()
        {
            if (fold < .01) return; double q = fold, low = Model.Scale > 1.5 ? .235 : .225, w = .035 * Sin(idle * .7); body.Y -= (float)(low * q); body.RZ += (float)(w * q);
            for (int i = 0; i < 4; i++) { leg[i].RX += (float)(((i < 2 ? -.06 : .08) - leg[i].RX) * q); leg[i].RZ -= (float)(w * q); }
        }

        Pose palmL, palmR;
        /// <summary>The hands of a dragon's wings, and how the wings are held: raised over the back at rest, drawn in a little on the way up.</summary>
        void Palms(bool fight, double z)
        {
            double air = 1 - fold;
            if (palmL == null) { int a = Model.Find("palmL"), b = Model.Find("palmR"); palmL = a < 0 ? none : Bones[a]; palmR = b < 0 ? none : Bones[b]; }
            // the hand of the wing trails behind the arm: it droops as the arm goes up, and is bent up by the air as it comes down; on the way up the wing is drawn in a little
            double bend = (fight ? .46 : .07) * Sin(wing - 1.25) - .1 * z + .3 * fold, draw = .2 * air * Math.Max(0, Math.Cos(wing)) * (1 - z), rest = .2 * fold;
            palmL.RZ = (float)-bend; palmR.RZ = (float)bend; palmL.RY = (float)(-.5 * draw + .2 * fold); palmR.RY = (float)(.5 * draw - .2 * fold); wingL.RY += (float)(rest - draw); wingR.RY -= (float)(rest - draw); wingL.RZ -= (float)(.42 * fold); wingR.RZ += (float)(.42 * fold);
        }
        /// <summary>The old dragon has time: he looks slowly about him over the field; in the air neck and legs answer each stroke of the wings a little late.</summary>
        void Elder(bool fight, double z)
        {
            double air = 1 - fold, late = Sin(wing - .9) * air * (fight ? 1 : .2), look2 = fight ? 0 : .34 * Math.Tanh(2.2 * Sin(idle * .42 + .6));
            headP.RY += (float)look2; body.RY += (float)(look2 * .12); headP.RX += (float)(.1 * late * (1 - z) - .05 * Math.Abs(look2)); headP.Y += (float)(.05 * late);
            Palms(fight, z);
            leg[0].RX += (float)(.12 * late); leg[1].RX += (float)(.12 * Sin(wing - 1.3) * air); leg[2].RX += (float)(.16 * late); leg[3].RX += (float)(.16 * Sin(wing - 1.4) * air);
        }
    }
}
