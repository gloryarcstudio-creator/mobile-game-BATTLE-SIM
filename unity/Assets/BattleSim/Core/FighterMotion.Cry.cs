using System;

namespace BattleSim.Core
{
    /// <summary>The war cry on the way to the foe: while he shouts (see Speak) the weapon goes up over his head and shakes; four-legged ones throw up their heads.</summary>
    public partial class FighterMotion
    {
        double cried;

        void WarCry(Fighter f, double dt)
        {
            bool melee = f.Def.Kind == "melee" || f.Def.Kind == "charge", on = melee && cry >= 0 && ran > cry && ran < cry + .95 && m > .6 && atk <= 0 && wind < .2 && (f.Target == null || (f.Target.X - f.X) * (f.Target.X - f.X) + (f.Target.Z - f.Z) * (f.Target.Z - f.Z) > 12) && special <= 0 && Hit < .2 && squeezed <= 0 && wrapped <= 0 && air < .1 && f.Inside == null && f.FearT <= 0 && f.Net <= 0 && f.Daze <= 0;
            cried = on ? Math.Min(1, cried + dt / .22) : Math.Max(0, cried - dt / .24); if (cried <= 0) return;
            double q = Ease(cried), t = idle, shake = Sin(t * 19);
            if (rig == "human")
            {
                if (k == "bomber" || k == "hammer" || k == "banner") return;
                if (k == "bear" && Fours > .3) { head.RX -= (float)((.42 + .05 * shake) * q); return; } // he roars as he runs, on all fours
                armR.RX = Toward(armR.RX, -2.75 + .16 * shake, q); armR.RY = Toward(armR.RY, 0, q); armR.RZ = Toward(armR.RZ, .18, q); elbR.RX = Toward(elbR.RX, -.22 - .12 * shake, q); body.RY += (float)(.14 * q); head.RX -= (float)(.14 * q); if (wriR != none) Point(.18 + .14 * shake, q); // the blade to the sky
            }
            else if (rig != "engine") { headP.RX -= (float)((.3 + .06 * shake) * q); headP.RZ += (float)(.08 * Sin(t * 11) * q); }
        }

        double furyT = -1, furious;
        /// <summary>How red he is with rage, 0 to 1: it beats like a pulse.</summary>
        public float Flush { get; private set; }

        /// <summary>The moment his rage takes him: he throws his arms wide and roars at the sky, shaking all over; then he goes red and heaves for breath.</summary>
        void Rage(Fighter f, double dt)
        {
            if (!f.Raged) { furyT = -1; furious = 0; Flush = 0; return; }
            if (furyT < 0) furyT = 0; furyT += dt; Flush = (float)(Clamp(furyT * 4) * (.62 + .38 * Sin(furyT * 9)));
            bool free = f.Net <= 0 && f.Daze <= 0 && f.SleepT <= 0 && f.FearT <= 0 && squeezed <= 0 && wrapped <= 0 && f.Inside == null; double q = free ? Ease(Clamp(furyT / .13)) * Ease(Clamp((.95 - furyT) / .28)) : 0; furious = q; if (q <= 0) return;
            double shake = Sin(furyT * 47) * .06; body.RZ += (float)(shake * .5 * q); head.RX -= (float)(.42 * q); head.RZ += (float)(shake * 1.4 * q);
            if (rig != "human") return; armL.RX = Toward(armL.RX, -.55, q); armR.RX = Toward(armR.RX, -.55, q); armL.RY = Toward(armL.RY, 0, q); armR.RY = Toward(armR.RY, 0, q); armL.RZ = Toward(armL.RZ, -1.35 + shake, q); armR.RZ = Toward(armR.RZ, 1.35 + shake, q); elbL.RX = Toward(elbL.RX, -.9, q); elbR.RX = Toward(elbR.RX, -.45, q); if (wriR != none) Point(.5, q);
        }
    }
}
