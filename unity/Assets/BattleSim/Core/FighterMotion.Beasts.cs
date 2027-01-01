using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the great beasts: ears and trunk ---- */

        Pose earL, earR, nose1, nose2;
        double flare, flareV, curl, sway, earIn = 1, twitch, twitched, back;

        double fold = 1;
        /// <summary>Great wings lie half folded along the back while there is nobody to fight, and open for the battle.</summary>
        void Folded(bool fight, double dt) { fold = To(fold, fight ? 0 : 1, dt, 5); wingL.RY = (float)(-1.05 * fold); wingR.RY = (float)(1.05 * fold); }

        /// <summary>Ears stand out before a blow, lie back at a hit and flick now and then; the trunk's lower parts trail behind the upper one and curl when it goes up.</summary>
        void Ears(Fighter f, double dt, bool won = false)
        {
            if (earL == null) { Pose Bone(string n) { int i = Model.Find(n); return i < 0 ? none : Bones[i]; } earL = Bone("earL"); earR = Bone("earR"); nose1 = Bone("nose1"); nose2 = Bone("nose2"); }
            if (earL == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), trunk = nose1 != none, limp = dead || f != null && f.SleepT > 0;
            if (!still)
            {
                double wind = f != null && !limp ? Clamp(-headP.RX * 1.6) : 0, want = limp ? -.1 : (trunk ? .16 + .16 * Sin(idle * 1.9) : .05) + (trunk ? .95 : .4) * wind + m * .14 * Sin(phase * 2) - .55 * Hit - (f != null && f.FearT > 0 ? .5 : 0) + (won ? .3 + .25 * Sin(idle * 7) : 0);
                for (double left = dt; left > 1e-6; left -= .02) { double h = Math.Min(.02, left); flareV += ((want - flare) * 120 - flareV * 9) * h; flare += flareV * h; }
                if ((earIn -= dt) < 0) { earIn = 1.2 + rnd.NextDouble() * 3.5; twitch = limp ? 0 : 1; twitched = rnd.Next(2) * 2 - 1; } twitch = Math.Max(0, twitch - dt * 2.6);
                curl = To(curl, limp ? 0 : Math.Max(0, -wingL.RX - .2), dt, 11); sway = To(sway, limp ? 0 : -(body.RY - spun) * .5 + m * .12 * Sin(phase), dt, 7);
            }
            double open = Clamp(flare, -.35, 1.25), flick = Sin(twitch * Math.PI * 3) * twitch * .45, l = open + (twitched < 0 ? flick : 0), r = open + (twitched > 0 ? flick : 0);
            earL.RY += (float)(l * .8); earR.RY -= (float)(r * .8); earL.RZ -= (float)(l * .3); earR.RZ += (float)(r * .3);
            if (k == "hound" || rig == "rider" || k == "alpha" || k == "were" || k == "werewolf") { back = To(back, f != null && f.HowlA > .08 ? 1 : Math.Min(1.1, (rig == "human" ? .35 : .7) * m + .9 * Math.Max(0, -flare) + (atk > 0 ? .5 : 0)), dt, 9); earL.RX -= (float)back; earR.RX -= (float)back; } // laid back at a run and at a bite
            if (!trunk) return;
            double wave = limp ? 0 : 1 - Math.Min(1, curl); wingL.RZ += (float)(sway * .5 + .06 * wave * Sin(idle * .9));
            nose1.RX += (float)(.16 * wave * Sin(idle * 1.3 - .8) - .55 * curl); nose1.RZ += (float)(sway * .7 + .1 * wave * Sin(idle * .9 - .8));
            nose2.RX += (float)(.28 * wave * Sin(idle * 1.3 - 1.7) - .95 * curl); nose2.RZ += (float)(sway * .9 + .15 * wave * Sin(idle * .9 - 1.6));
        }
    }
}
