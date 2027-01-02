using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- something comes down from above, a star, a boulder, a bomb: he looks up at it, and just before it lands he ducks, an arm or the shield over his head ---- */

        double heed, cover, heedA, heedE;
        /// <summary>How far he looks up at what comes down on him, and how far he shields himself from it: 0 to 1.</summary>
        public double Heeds => heed;
        public double Covers => cover;

        /// <summary>He sees it: knees and back. Before the feet are planted.</summary>
        void Heed(Fighter f, double dt)
        {
            double left = 9, near = 0, x = 0, y = 0, z = 0; bool can = f != null && !dead && Fit(f) && f.FearT <= 0 && f.Arc == null && !f.Hidden; if (can) near = f.Overhead(out x, out y, out z, out left);
            bool sees = near > .15 && left < 1.1 && left > .02, ducks = sees && near > .6 && left < .42 && !f.Def.Has("fly");
            if (sees) { double dx = x - f.X, dz = z - f.Z, far = Math.Sqrt(dx * dx + dz * dz), high = y - f.Y - Fighter.HeadH(f); heedA = far < .3 ? heedA : Math.IEEERemainder(Math.Atan2(dx, dz) - f.Face, Math.PI * 2); heedE = Math.Atan2(high, Math.Max(.4, far)); }
            bool busy = atk > .35 || special > 0 || wind > .6; heed = To(heed, sees ? busy ? .35 : 1 : 0, dt, sees ? 10 : 6); cover = To(cover, ducks && !busy ? 1 : 0, dt, ducks ? 16 : 6); if (heed < .004) heed = 0; if (cover < .004) cover = 0;
            if (rig != "human" || cover <= 0) return; double lean = .2 * cover; body.RX += (float)lean; Footed(lean, 0); Knees(1.1 * cover * (gowned ? .4 : 1));
        }

        /// <summary>The head and the free hand, once all the rest is set.</summary>
        void Shield()
        {
            if (heed <= 0 && cover <= 0) return; double behind = Math.Abs(heedA) > 2 ? .5 : 1, turn = Clamp(heedA, -.9, .9) * behind, up = Clamp(heedE, 0, .8) * behind, h = heed * (1 - .8 * cover);
            if (rig != "human") { if (headP != none) { headP.RX -= (float)(.55 * up * heed); headP.RY += (float)(.5 * turn * heed); } return; }
            head.RY += (float)((turn - body.RY - head.RY) * .8 * h); head.RX += (float)((-up - head.RX) * h + .3 * cover); if (cover <= 0 || bow != none || armL == none || elbL == none) return;
            double size = Math.Abs(elbL.Y) > .05 ? 1 : 0, q = cover * (1 - clutch) * size; if (q > .01) Hand(armL, elbL, Place(armL) + new Vec(.15, .42, .27), new Vec(-1, .1, .35), q);
        }
    }
}
