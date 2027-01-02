using System;

namespace BattleSim.Core
{
    /// <summary>What does not fell a fighter but shows on him: he coughs, reels befuddled, is sick with poison, slips on glaze, splashes in an ice hole, walks off bought. Laid over what he does, so he goes on fighting where he may.</summary>
    public partial class FighterMotion
    {
        double idleArm = 1;

        void Ail(Fighter f, double dt)
        {
            double Come(double now, bool on, double quick, double slow) => on ? Math.Min(1, now + dt / quick) : Math.Max(0, now - dt / slow);
            bool human = rig == "human", hands = human && k != "bomber" && k != "hammer" && k != "banner"; bool spare = hands && k != "shield" && k != "warden" && Model.Find("string") < 0; double t = idle, free = 1 - Ease(Math.Max(asleep, Math.Max(faint, caught))), arms = idleArm = To(idleArm, atk > 0 || wind > .3 || special > 0 ? .25 : 1, dt, 10); // a blow comes first
            choked = Come(choked, f.Cough > 0, .28, .5); muddled = Come(muddled, f.ConfT > 0, .25, .4); sick = Come(sick, f.VenomT > 0, .4, .6); slippery = Come(slippery, f.SlickT > 0, .24, .35); plunged = Come(plunged, f.PlgT > 0, .1, .35); bought = Come(bought, f.BribeT > 0, .3, .3);
            if (choked > 0)
            {   // three coughs and a gasp: each bends him double, a fist at his mouth
                double q = Ease(choked) * free, u = t * 1.15 % 1, fit = u < .72 ? Math.Pow(Math.Abs(Sin(u / .72 * Math.PI * 3)), .6) : -.35 * Sin((u - .72) / .28 * Math.PI);
                body.RX += (float)((.16 + .24 * fit) * q); if (human) { head.RX += (float)((.1 + .16 * fit) * q); Squat(.16 * Math.Max(0, fit) * q); } else headP.RX += (float)((.12 + .3 * fit) * q);
                if (spare) { armL.RX = Toward(armL.RX, -1.05 - .1 * fit, q * arms); armL.RZ = Toward(armL.RZ, .3, q * arms); elbL.RX = Toward(elbL.RX, -1.75, q * arms); }
            }
            if (muddled > 0)
            {   // he cannot find his feet: leans one way, then the other, his head a little later
                double q = Ease(muddled) * free; root.RZ += (float)(.13 * Sin(t * 2.3) * q); root.RY += (float)(.2 * Sin(t * 1.7 + 1) * q); body.RX += (float)(.07 * Sin(t * 3.1) * q); (human ? head : headP).RZ += (float)(.26 * Sin(t * 2.3 - .9) * q); (human ? head : headP).RY += (float)(.2 * Sin(t * 1.7) * q);
            }
            if (sick > 0)
            {   // bent, his head low, a shiver now and then
                double q = Ease(sick) * free, shiver = Sin(t * 31) * Math.Max(0, Sin(t * 1.6)); body.RX += (float)(.13 * q); body.RZ += (float)((.05 * Sin(t * 1.3) + .016 * shiver) * q); (human ? head : headP).RX += (float)(.17 * q); (human ? head : headP).RZ += (float)(.07 * Sin(t * 1.3 - .8) * q);
                if (spare) armL.RX = Toward(armL.RX, -.55, .45 * q * arms); if (spare) elbL.RX = Toward(elbL.RX, -1.3, .45 * q * arms); // a hand on his belly; not the one with the shield or the bow
            }
            if (slippery > 0)
            {   // his feet run away from him, his arms go round
                double q = Ease(slippery) * free; root.RZ += (float)(.09 * Sin(t * 9) * q); body.RX -= (float)(.12 * Sin(t * 6.1) * q); if (human) Squat(.22 * q);
                if (hands) { armL.RZ = Toward(armL.RZ, -1.05 + .4 * Sin(t * 9), q * arms); armR.RZ = Toward(armR.RZ, 1.05 + .4 * Sin(t * 9), q * arms); }
            }
            if (plunged > 0)
            {   // to the waist in icy water: he beats it with both arms and shudders
                double q = Ease(plunged) * free, beat = Sin(t * 11); root.RY += (float)(.12 * Sin(t * 5) * q); root.RZ += (float)(.02 * Sin(t * 37) * q); (human ? head : headP).RX -= (float)(.22 * q);
                if (hands) { armL.RX = Toward(armL.RX, -1.5 + .55 * beat, q); armR.RX = Toward(armR.RX, -1.5 - .55 * beat, q); armL.RZ = Toward(armL.RZ, -.75, q); armR.RZ = Toward(armR.RZ, .75, q); elbL.RX = Toward(elbL.RX, -.5, q); elbR.RX = Toward(elbR.RX, -.5, q); }
            }
            if (bought > 0)
            {   // off he goes, his nose in the air, the purse tossed up from his free hand
                double q = Ease(bought) * free; if (spare) { armL.RX = Toward(armL.RX, -1.05 - .12 * Math.Abs(Sin(t * 5)), q); armL.RZ = Toward(armL.RZ, .25, q); elbL.RX = Toward(elbL.RX, -1.2, q); } if (human) head.RX = Toward(head.RX, -.2, q); head.RY = Toward(head.RY, 0, q); body.RZ += (float)(.05 * Sin(t * 5) * q);
            }
        }
    }
}
