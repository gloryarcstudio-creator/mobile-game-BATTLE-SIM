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
                armR.RX = Toward(armR.RX, -2.75 + .16 * shake, q); armR.RY = Toward(armR.RY, 0, q); armR.RZ = Toward(armR.RZ, .18, q); elbR.RX = Toward(elbR.RX, -.22 - .12 * shake, q); body.RY += (float)(.14 * q); head.RX -= (float)(.14 * q); if (wriR != none) Point(.18 + .14 * shake, q); // the blade to the sky
            }
            else if (rig != "engine") { headP.RX -= (float)((.3 + .06 * shake) * q); headP.RZ += (float)(.08 * Sin(t * 11) * q); }
        }
    }
}
