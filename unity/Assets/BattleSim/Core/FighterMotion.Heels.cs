using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the legs of those on horseback ---- */

        Pose heelL, heelR;

        bool Spurred() { if (heelL == null) { int a = Model.Find("heelL"), b = Model.Find("heelR"); heelL = a < 0 ? none : Bones[a]; heelR = b < 0 ? none : Bones[b]; } return heelL != none; }

        /// <summary>However the rider leans, his feet stay in the stirrups: they give with the beat of the gallop, press the flanks while the horse gathers speed, brace forward when it rears.</summary>
        void Heels(double rear)
        {
            if (!Spurred()) return; double lean = -rider.RX * .9, beat = m * (.05 + .1 * haste) * Sin(phase * 2 + .6), press = m * (.03 + .05 * (.5 + .5 * Sin(phase * 2))) + (1 - m) * .012 * (1 + Sin(idle * 1.4));
            heelL.RX = (float)(lean + beat - .3 * rear); heelR.RX = (float)(lean + beat * .9 - .3 * rear); heelL.RZ = (float)press; heelR.RZ = (float)-press;
        }

        /// <summary>Thrown out of the saddle he kicks in the air, one leg before the other, and lies with his legs stretched; u: how much of the flight is over.</summary>
        void Kicked(double u)
        {
            if (!Spurred()) return; double e = Ease(u), air = Sin(u * Math.PI); heelL.RX = (float)(.75 * e + .5 * air * Sin(u * 11)); heelR.RX = (float)(.55 * e - .5 * air * Sin(u * 11)); heelL.RZ = (float)(.22 * e); heelR.RZ = (float)(-.3 * e);
        }
    }
}
