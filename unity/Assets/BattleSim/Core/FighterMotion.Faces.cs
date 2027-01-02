using System;

namespace BattleSim.Core
{
    /// <summary>What a face says: the mouth on its bone `mouth` (made open in the model, shut to nothing here while he is calm; the calm mouth is drawn on the face), or the lower half of a muzzle on its bone `jaw`.</summary>
    public sealed partial class FighterMotion
    {
        Pose mouth, grin, jaw, smile, beard; double swing, swingV, sideways, sidewaysV, yawn, cry = -1, ran, talk; bool loud; int heard = -1, tusked; double grit, merry;
        /// <summary>How far his mouth is open, 0 to 1.</summary>
        public float Gape { get; private set; }

        /// <summary>He shouts as he charges and at about every other blow, cries out when he is hit, gasps in fear, cheers, yawns; the fallen lie with their lips apart.</summary>
        void Speak(Fighter f, double dt, bool won)
        {
            if (mouth == null) { Pose Bone(string n) { int i = Model.Find(n); return i < 0 ? none : Bones[i]; } mouth = Bone("mouth"); grin = Bone("grin"); jaw = Bone("jaw"); smile = Bone("smile"); beard = Bone("beard"); talk = rnd.NextDouble() * 6; cry = rnd.NextDouble() < .6 ? .1 + rnd.NextDouble() * .5 : 99; }
            if (mouth == none && jaw == none && smile == none && beard == none) return;
            double to = 0, wide = 1, rate = 15; talk += dt;
            if (f == null) { to = yawn; rate = 9; }
            else if (dead) { to = Fallen > .5f ? .24 : .8; rate = 9; }
            else if (f.IceT > 0 || f.StoneT > 0) to = Gape; // caught as he was
            else if (f.SleepT > 0) { to = .14 + .12 * Sin(talk * 2.2); rate = 6; }
            else if (f.HowlA > .08) { to = .92 + .08 * Sin(talk * 31); wide = .78; rate = 11; } // a long howl
            else if (Hit > .3f) { to = .7; wide = 1.12; rate = 38; }
            else if (f.FearT > 0) { to = .85 + .15 * Sin(talk * 21); wide = .72; }
            else if (won) { to = glad * (.62 + .38 * Sin(talk * 7.3)); wide = 1.14; }
            else if (atk > 0 && furious < .5) { if (heard != f.Blows) { heard = f.Blows; loud = rig != "human" || rnd.Next(5) < 3; } to = loud ? .92 : .22; rate = 26; }
            else if (furious > .1) { to = .85 + .15 * Sin(talk * 23); wide = 1.16; rate = 30; }
            else if (m > .6) { ran += dt; if (ran > cry && ran < cry + 1.3) { to = .8 + .2 * Sin(talk * 17); wide = 1.05; } } // a war cry, once
            if (k == "hound" && !dead && (f == null || f.IceT <= 0 && f.StoneT <= 0 && f.SleepT <= 0) && to < .3) { to = Sin(talk * .55) > -.2 || m > .3 ? .34 + .2 * Sin(talk * 13) : .02; rate = 24; } // he pants with his tongue out
            yawn = 0; Gape = (float)To(Gape, Clamp(to), dt, rate);
            if (tusked == 0) tusked = jaw != none && mouth != none && (k == "brute" || k == "shaman" || k == "axer" || k == "heaver" || k == "duelist") ? 1 : -1;
            if (tusked > 0) { double set = dead || f != null && (f.IceT > 0 || f.StoneT > 0 || f.SleepT > 0) ? 0 : 1 - Clamp(Gape * 3); grit = To(grit, set * Math.Max(guard, wind), dt, 6); jaw.RX += (float)(.24 * Gape - .07 * grit + .035 * set * (1 - grit) * Math.Max(0, Sin(talk * 3.1)) * Clamp(Sin(talk * .6) * 3)); jaw.Z += (float)(.022 * grit); jaw.X += (float)(.006 * set * (1 - grit) * Sin(talk * 3.1) * Clamp(Sin(talk * .6) * 3)); } // he chews as he waits, and sets his jaw before a fight
            else jaw.RX += .62f * Gape;
            smile.SY *= 1 + .75f * Gape; smile.SX *= (float)(1 + .1 * Gape * (wide > 1 ? 1 : -1));
            if (beard != none) Beard(f, dt);
            head.RX -= .1f * Math.Max(0, Gape - .4f); // the chin goes up with a shout
            merry = To(merry, grin != none && f != null && won && !dead && Hit <= .3f && f.FearT <= 0 && f.SleepT <= 0 ? 1 : 0, dt, 9); // a winner grins from ear to ear between his shouts
            if (merry < .3) grin.SX = grin.SY = grin.SZ = .001f; else { grin.SX *= (float)((.8 + .3 * merry) * (1 + .06 * Gape)); grin.SY *= (float)(merry * (.5 + .55 * Gape)); mouth.SX = mouth.SY = mouth.SZ = .001f; return; }
            if (Gape < .05f) { mouth.SX = mouth.SY = mouth.SZ = .001f; return; }
            mouth.SX *= (float)((.62 + .38 * Math.Min(1, Gape * 1.6)) * wide); mouth.SY *= Gape * 1.05f;
        }

        /// <summary>A beard hangs from the chin on a spring: it bounces with his steps, swings on after a blow, falls to the side when he leans and drops with the jaw.</summary>
        void Beard(Fighter f, double dt)
        {
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0); if (!still)
            {
                double want = -(body.RX + head.RX) * .55 + m * (.1 + .16 * Sin(phase * 2)) - .3 * air - .22 * Hit + .02 * Sin(talk * 1.7), side = -(body.RZ + head.RZ) * .6 + (body.RY - spun) * .22 + m * .07 * Sin(phase); if (dead) { want = 0; side = 0; }
                for (double left = dt; left > 1e-6; left -= .02) { double h = Math.Min(.02, left); swingV += ((Math.Max(-.5, Math.Min(.35, want)) - swing) * 110 - swingV * 8) * h; swing += swingV * h; sidewaysV += ((Math.Max(-.4, Math.Min(.4, side)) - sideways) * 90 - sidewaysV * 7) * h; sideways += sidewaysV * h; }
            }
            beard.RX += (float)Math.Max(-.7, Math.Min(.3, swing)) - .2f * Gape; beard.RZ += (float)Math.Max(-.5, Math.Min(.5, sideways)); beard.Y -= .035f * Gape;
        }
    }
}
