using System;

namespace BattleSim.Core
{
    /// <summary>What a face says: the mouth on its bone `mouth` (made open in the model, shut to nothing here while he is calm; the calm mouth is drawn on the face), or the lower half of a muzzle on its bone `jaw`.</summary>
    public sealed partial class FighterMotion
    {
        Pose mouth, jaw; double yawn, cry = -1, ran, talk; bool loud; int heard = -1;
        /// <summary>How far his mouth is open, 0 to 1.</summary>
        public float Gape { get; private set; }

        /// <summary>He shouts as he charges and at about every other blow, cries out when he is hit, gasps in fear, cheers, yawns; the fallen lie with their lips apart.</summary>
        void Speak(Fighter f, double dt, bool won)
        {
            if (mouth == null) { int at = Model.Find("mouth"); mouth = at < 0 ? none : Bones[at]; at = Model.Find("jaw"); jaw = at < 0 ? none : Bones[at]; talk = rnd.NextDouble() * 6; cry = rnd.NextDouble() < .6 ? .1 + rnd.NextDouble() * .5 : 99; }
            if (mouth == none && jaw == none) return;
            double to = 0, wide = 1, rate = 15; talk += dt;
            if (f == null) { to = yawn; rate = 9; }
            else if (dead) { to = Fallen > .5f ? .24 : .8; rate = 9; }
            else if (f.IceT > 0 || f.StoneT > 0) to = Gape; // caught as he was
            else if (f.SleepT > 0) { to = .14 + .12 * Sin(talk * 2.2); rate = 6; }
            else if (Hit > .3f) { to = .7; wide = 1.12; rate = 38; }
            else if (f.FearT > 0) { to = .85 + .15 * Sin(talk * 21); wide = .72; }
            else if (won) { to = glad * (.62 + .38 * Sin(talk * 7.3)); wide = 1.14; }
            else if (atk > 0) { if (heard != f.Blows) { heard = f.Blows; loud = rnd.Next(5) < 3; } to = loud ? .92 : .22; rate = 26; }
            else if (m > .6) { ran += dt; if (ran > cry && ran < cry + 1.3) { to = .8 + .2 * Sin(talk * 17); wide = 1.05; } } // a war cry, once
            yawn = 0; Gape = (float)To(Gape, Clamp(to), dt, rate);
            jaw.RX += .62f * Gape;
            if (Gape < .05f) { mouth.SX = mouth.SY = mouth.SZ = .001f; return; }
            mouth.SX *= (float)((.62 + .38 * Math.Min(1, Gape * 1.6)) * wide); mouth.SY *= Gape * 1.05f;
            head.RX -= .1f * Math.Max(0, Gape - .4f); // the chin goes up with a shout
        }
    }
}
