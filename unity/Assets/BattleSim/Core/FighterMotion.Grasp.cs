using System;

namespace BattleSim.Core
{
    /// <summary>In somebody else's hands: squeezed by a kraken's tentacle he struggles against the coil; hurled high into the air he turns right over before he comes down.</summary>
    public partial class FighterMotion
    {
        double squeezed, wrapped, busy, flungT = 1, flungLen = .6, flungWay = 1, rose;

        void Grasp(Fighter f, double dt)
        {
            bool held = f.GrabT > 0 && f.GrabBy != null && !f.GrabBy.Dead; squeezed = held ? Math.Min(1, squeezed + dt / .18) : Math.Max(0, squeezed - dt / .25); busy = To(busy, atk > 0 || wind > .5 ? 1 : 0, dt, 9);
            if (squeezed > 0)
            {
                double q = Ease(squeezed), free = q * (1 - .8 * busy), t = idle, push = Sin(t * 8.5), kick = Sin(t * 12); root.RX -= (float)(.16 * q * (1 - .5 * busy)); root.RZ += (float)(.09 * Sin(t * 6.3) * q); body.SX *= (float)(1 - (.05 + .025 * push) * q); body.SZ *= (float)(1 - (.05 + .025 * push) * q);
                if (rig == "human")
                {   // both hands on the coil, pushing; the feet look for the ground
                    if (k != "bomber" && k != "hammer" && k != "banner") { armL.RX = Toward(armL.RX, -.55 + .16 * push, free); armR.RX = Toward(armR.RX, -.55 + .16 * push, free); armL.RZ = Toward(armL.RZ, -.62, free); armR.RZ = Toward(armR.RZ, .62, free); elbL.RX = Toward(elbL.RX, -1.05 - .25 * push, free); elbR.RX = Toward(elbR.RX, -1.05 - .25 * push, free); }
                    body.RY += (float)(.24 * Sin(t * 6.3) * free); head.RX -= (float)((.2 + .12 * push) * free); head.RZ += (float)(.14 * Sin(t * 6.3 + 1) * q);
                    legL.RX = Toward(legL.RX, -.3 + .5 * kick, .85 * q); legR.RX = Toward(legR.RX, -.3 - .5 * kick, .85 * q); kneeL.RX = Toward(kneeL.RX, .65 - .35 * kick, .85 * q); kneeR.RX = Toward(kneeR.RX, .65 + .35 * kick, .85 * q);
                }
                else { headP.RZ += (float)(.2 * push * q); headP.RX -= (float)(.2 * q); }
            }
            wrapped = f.BcBy != null && !f.BcBy.Dead ? Math.Min(1, wrapped + dt / .22) : Math.Max(0, wrapped - dt / .3);
            if (wrapped > 0)
            {   // wound up in a boa from the knees to the chest: he can only rock and gasp for air
                double q = Ease(wrapped), t = idle, gasp = .5 + .5 * Sin(t * 9); root.RZ += (float)(.1 * Sin(t * 4.4) * q); root.RX += (float)(.07 * Sin(t * 5.7 + 1) * q); body.SX *= (float)(1 - .06 * gasp * q); body.SZ *= (float)(1 - .06 * gasp * q);
                if (rig == "human")
                {
                    if (k != "bomber" && k != "hammer" && k != "banner") { armL.RX = Toward(armL.RX, -.12, q); armR.RX = Toward(armR.RX, -.12, q); armL.RY = Toward(armL.RY, 0, q); armR.RY = Toward(armR.RY, 0, q); armL.RZ = Toward(armL.RZ, .1, q); armR.RZ = Toward(armR.RZ, -.1, q); elbL.RX = Toward(elbL.RX, -.35, q); elbR.RX = Toward(elbR.RX, -.35, q); }
                    legL.RX = Toward(legL.RX, .05 * Sin(t * 5), q); legR.RX = Toward(legR.RX, -.05 * Sin(t * 5), q); body.RX = Toward(body.RX, -.04, q); body.RY = Toward(body.RY, .12 * Sin(t * 4.4), q); head.RX = Toward(head.RX, -.32 + .14 * gasp, q); head.RZ = Toward(head.RZ, .22 * Sin(t * 3.1), q); head.RY = Toward(head.RY, .3 * Sin(t * 1.9), q);
                }
                else { headP.RZ += (float)(.2 * Sin(t * 4.4) * q); headP.RX -= (float)(.2 * q); }
            }
            if (f.VY > 6.4 && rose <= 6.4 && !held && !f.Def.Has("fly") && f.Arc == null && f.Inside == null) { flungT = 0; flungLen = Clamp(2 * f.VY / 24, .5, .9); double sn = Sin(f.Face), cs = Math.Cos(f.Face); flungWay = f.KX * sn + f.KZ * cs < 0 ? -1 : 1; } // over backwards if that is where he flies
            rose = f.VY; if (flungT < 1) { flungT = Math.Min(1, flungT + dt / flungLen); Tumble(flungWay * Math.PI * 2 * flungT * flungT * (3 - 2 * flungT), Fighter.HeadH(f) * .5 / Math.Max(.2, Model.Scale)); }
        }
    }
}
