using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- what sways on a head (bone `bloom`): flowers and leaves, a pompom, the clockwork folk's springs, plume, weathervane and cuckoo ---- */

        Pose bloom;
        bool sunny;
        double petalOpen = 1, cock, cockV, peep, petalTurn, petalSpin, nod, nodV, rock, rockV, growT;

        /// <summary>The sunflower's petals breathe, spread and turn like a wheel as he shoots, and fold when he sleeps or falls. The bamboo's leaves and the thistle's tuft bend behind the head on a spring and swing on; so do the alarm clock's ball and the tin soldier's plume. The weathervane turns with the wind and spins at a blow; the cuckoo pops out at every stroke.</summary>
        void Flora(Fighter f, double dt, bool won = false)
        {
            if (bloom == null) { int i = Model.Find("bloom"); bloom = i < 0 ? none : Bones[i]; sunny = k == "sunflower"; }
            if (bloom == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), limp = dead || f != null && f.SleepT > 0;
            if (!still)
            {
                growT += dt; double busy = limp || f == null ? 0 : won ? .8 : Math.Max(wind, atk > 0 || special > 0 ? 1 : 0);
                if (sunny)
                {
                    petalOpen = To(petalOpen, limp ? .74 : 1 + .03 * Sin(growT * 1.3) + .1 * busy - .12 * Hit, dt, limp ? 3 : 8);
                    petalSpin = To(petalSpin, busy * 1.6, dt, 4); petalTurn = (petalTurn + petalSpin * dt) % (Math.PI * 2);
                }
                if (k == "pendulum") peep = To(peep, limp ? 0 : busy > .6 ? 1 : 0, dt, busy > .6 ? 22 : 5);
                if (k == "chimer") { cockV = To(cockV, busy > .6 ? 9 : 0, dt, busy > .6 ? 8 : .9); cock = (cock + cockV * dt) % (Math.PI * 2); }
                double e = dead ? Ease(Fallen) : 0, lean = body.RX + head.RX, tilt = body.RZ + head.RZ, run = Clamp(v / 6, 0, 1.2) * m;
                double back = (-lean * .5 - run * .22 - .35 * air - .3 * Hit + .04 * Sin(growT * 1.6)) * (1 - e) + (limp ? .3 : 0), side = (-tilt * .5 + .07 * Sin(growT * 1.1 + 1) + run * .1 * Sin(phase)) * (1 - e);
                for (double left = dt; left > 1e-6; left -= .01) { double h = Math.Min(.01, left); nodV += ((back - nod) * 130 - nodV * 7) * h; nod += nodV * h; rockV += ((side - rock) * 130 - rockV * 7) * h; rock += rockV * h; }
            }
            if (sunny) { bloom.SX *= (float)petalOpen; bloom.SY *= (float)petalOpen; bloom.RZ += (float)(petalTurn + .06 * Sin(growT * .6)); bloom.RX += (float)(Clamp(nod, -.3, .3) * .3); return; }
            if (k == "pendulum") { bloom.Z += (float)(.16 * peep); bloom.Y += (float)(.05 * peep); bloom.RX += (float)(.35 * peep * Sin(growT * 16)); return; }
            if (k == "chimer") { bloom.RY += (float)(cock + .5 * Sin(growT * .5) + .2 * Sin(growT * 1.3)); return; }
            if (k == "alarm") { float q = (float)Clamp(1 + .5 * nodV * .2, .8, 1.25); bloom.SY *= q; }
            bloom.RX += (float)Clamp(nod, -.6, .6); bloom.RZ += (float)Clamp(rock, -.5, .5);
        }
    }
}
