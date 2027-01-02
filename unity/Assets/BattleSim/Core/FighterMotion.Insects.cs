using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- insects: feelers and jaws ---- */

        Pose feelL, feelR, feelL2, feelR2, manL, manR;
        double wipeL, wipeR, drawnL, drawnR; // a feeler drawn through the fore legs: how far down it should be, and is
        double feelT, lay, bite, tapIn = 1, tap, tapped;

        /// <summary>Feelers search the air each on its own, tap the ground now and then, lie back at a run and at a blow; the ends trail behind the roots. Jaws open for a bite, snap shut and chew at rest.</summary>
        void Feelers(Fighter f, double dt)
        {
            if (feelL == null) { Pose Bone(string n) { int i = Model.Find(n); return i < 0 ? none : Bones[i]; } feelL = Bone("feelL"); feelR = Bone("feelR"); feelL2 = Bone("feelL2"); feelR2 = Bone("feelR2"); manL = Bone("manL"); manR = Bone("manR"); if (feelL != none) feelT = rnd.NextDouble() * 20; }
            if (feelL == none && manL == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), limp = dead || f != null && f.SleepT > 0;
            if (!still)
            {
                feelT += dt * (limp ? 0 : 1 + .8 * m); lay = To(lay, limp ? .55 : .45 * m + .6 * Hit + (atk > 0 ? .25 : 0), dt, limp ? 5 : 10);
                if ((tapIn -= dt) < 0) { tapIn = .8 + rnd.NextDouble() * 2.6; tap = limp ? 0 : 1; tapped = rnd.Next(2) * 2 - 1; } tap = Math.Max(0, tap - dt * 1.7);
                double u = 1 - atk, want = limp ? .25 : atk > 0 ? (u < .18 ? 1 : 0) : special > 0 ? .55 + .45 * Sin(feelT * 14) : Math.Max(0, Sin(feelT * .9) - .35) * (.22 + .2 * Sin(feelT * 9)) + .3 * Hit; bite = To(bite, want, dt, atk > 0 ? 26 : 12);
            }
            drawnL = To(drawnL, wipeL, dt, 10); drawnR = To(drawnR, wipeR, dt, 10); wipeL = wipeR = 0; feelL.RX += (float)drawnL; feelR.RX += (float)drawnR; feelL2.RX += (float)(.8 * drawnL); feelR2.RX += (float)(.8 * drawnR);
            double Side(double late, int sg) => (limp ? 0 : 1) * (.17 * Sin(feelT * 2.1 - late + sg * .9) + .08 * Sin(feelT * 4.7 - late)); double Down(double late, int sg) => (limp ? 0 : 1) * (.13 * Sin(feelT * 1.7 - late + sg * 1.3) + (tapped == sg ? .5 * Sin(Math.Max(0, tap) * Math.PI) * (late > 0 ? 1.2 : 1) : 0));
            feelL.RX += (float)(Down(0, -1) - lay); feelR.RX += (float)(Down(0, 1) - lay); feelL.RY += (float)Side(0, -1); feelR.RY -= (float)Side(0, 1);
            feelL2.RX += (float)(Down(.7, -1) - .5 * lay); feelR2.RX += (float)(Down(.7, 1) - .5 * lay); feelL2.RY += (float)(1.3 * Side(.7, -1)); feelR2.RY -= (float)(1.3 * Side(.7, 1));
            manL.RY -= (float)(.62 * bite - .05); manR.RY += (float)(.62 * bite - .05);
        }

        Pose[] skin; double free = -1;
        /// <summary>The cicada in her old skin, and out of it: she shoots up, long and thin, shakes herself, and the crumpled wings fill out; then they lie like a roof and whirr as she runs.</summary>
        void Moult(bool bare, bool moving, double dt)
        {
            if (skin == null) { var names = new[] { "seg0", "hood", "digL", "digR" }; skin = new Pose[4]; for (int i = 0; i < 4; i++) { int b = Model.Find(names[i]); skin[i] = b < 0 ? none : Bones[b]; } }
            for (int i = 0; i < 4; i++) skin[i].Off = bare; wingL.Off = wingR.Off = !bare; if (!bare) { free = -1; return; }
            free = free < 0 ? 0 : free + dt; double full = Ease(Clamp((free - .12) / .75)), leap = Math.Max(0, 1 - free / .45), shake = free < .9 ? Sin(free * 46) * .13 * Sin(Math.PI * free / .9) : 0, whirr = Sin(buzz += dt * (moving || free < 1.1 ? 45 : 5)) * (moving ? .3 : free < 1.1 ? .25 * full : .04), open = moving ? .22 : 0;
            body.SX *= (float)(1 - .28 * leap); body.SY *= (float)(1 - .2 * leap); body.SZ *= (float)(1 + .38 * leap); body.RX -= (float)(.5 * leap); body.RZ += (float)shake;
            wingL.Size(.35 + .65 * full, .5 + .5 * full, .22 + .78 * full); wingR.Size(.35 + .65 * full, .5 + .5 * full, .22 + .78 * full); wingL.RZ = (float)(-whirr - open); wingR.RZ = (float)(whirr + open); wingL.RY = (float)(open * .8); wingR.RY = (float)(-open * .8);
        }
    }
}
