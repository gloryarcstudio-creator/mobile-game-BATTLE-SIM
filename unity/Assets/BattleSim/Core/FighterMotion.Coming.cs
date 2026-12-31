using System;

namespace BattleSim.Core
{
    /// <summary>Who joins a battle that has begun does not simply stand there: he gets up from the ground, climbs out of a grave, swells out of a slime, shimmers into sight, unfolds.</summary>
    public partial class FighterMotion
    {
        double entered;

        /// <summary>Goes past its aim and comes back: from 0 to 1.</summary>
        static double Spring(double u) { u = Clamp(u) - 1; return 1 + 2.7 * u * u * u + 1.7 * u * u; }

        void Enter(Fighter f, double dt)
        {
            if (f.Comes == Coming.None) { entered = 1; return; }
            entered = Math.Min(1, entered + dt / (f.Comes == Coming.Grave ? 1.15 : f.Comes == Coming.Body ? .9 : f.Comes == Coming.Mirage ? .7 : f.Comes == Coming.Blob ? .55 : .5)); double u = entered, tall = Fighter.HeadH(f) / Math.Max(.2, Model.Scale); bool human = rig == "human", hands = human && k != "bomber" && k != "hammer" && k != "banner";
            switch (f.Comes)
            {
                case Coming.Body: // from his back, over a crouch, to his feet
                {
                    double lies = 1 - Ease((u - .16) / .56), bent = Sin(Math.PI * Clamp(u / .96)); if (human)
                    {
                        root.RX = (float)(root.RX * (1 - lies) - Math.PI / 2 * lies); root.Y += (float)(.13 * Sin(lies * Math.PI / 2)); Squat(1.05 * bent); body.RX += (float)((.45 + .5 * lies) * bent - .12 * lies * (1 - bent)); head.RX += (float)(.25 * bent * (1 - lies) + .3 * lies * bent);
                        if (hands) { double q = Math.Max(lies, .8 * bent); armL.RX = Toward(armL.RX, .55 * bent - .12 * lies, q); armR.RX = Toward(armR.RX, .55 * bent - .1 * lies, q); armL.RZ = Toward(armL.RZ, -.35 - .85 * lies, q); armR.RZ = Toward(armR.RZ, .35 + .8 * lies, q); elbL.RX = Toward(elbL.RX, -.25, q); elbR.RX = Toward(elbR.RX, -.25, q); }
                    }
                    else { root.RZ += (float)(Math.PI / 2 * lies); root.Y += (float)((gait != null ? broad * .9 : .28) * Sin(lies * Math.PI / 2)); if (rig != "rider") Couch(.8 * bent); }
                    break;
                }
                case Coming.Grave: // the hands first, then he hauls himself out
                {
                    double under = 1 - Ease(Clamp((u - .08) / .8)), q = Ease(under * 1.6), claw = Sin(u * 24); root.Y -= (float)((tall * .98) * under); root.RZ += (float)(.09 * Sin(u * 17) * under); body.RX += (float)(.3 * Sin(Math.PI * u));
                    if (hands) { armL.RX = Toward(armL.RX, -2.75 + .3 * claw, q); armR.RX = Toward(armR.RX, -2.75 - .3 * claw, q); armL.RZ = Toward(armL.RZ, -.2, q); armR.RZ = Toward(armR.RZ, .2, q); elbL.RX = Toward(elbL.RX, -.35 - .3 * claw, q); elbR.RX = Toward(elbR.RX, -.35 + .3 * claw, q); }
                    break;
                }
                case Coming.Blob: { double s = .25 + .75 * Spring(u * 1.3), w = Sin(u * 15) * (1 - u) * .32; Swell(s * (1 + w), s * (1 - w)); break; } // trembles like the jelly he is
                case Coming.Sprout: { double s = .12 + .88 * Spring(u); Swell(s, s * (1 + .25 * Sin(u * 11) * (1 - u))); root.RY += (float)(2.2 * (1 - Ease(u))); break; }
                case Coming.Egg: { double s = .35 + .65 * Spring(u); Swell(s, s); root.RZ += (float)(.2 * Sin(u * 26) * (1 - u)); break; }
                case Coming.Mirage: { double s = Ease(u), w = Sin(u * 22) * (1 - u) * .3; root.SX *= (float)Math.Max(.1, s + w * s); root.SZ *= (float)Math.Max(.1, s - w * s); root.SY *= (float)(1.4 - .4 * s); break; } // a wavering streak that takes on his shape
                case Coming.Paper: { double s = Ease(u); root.SX *= (float)Math.Max(.03, s); root.SY *= (float)(.25 + .75 * Ease(u * 1.5)); root.RY += (float)(Math.PI * 2 * (1 - s)); body.RX += (float)(.9 * (1 - s)); break; } // opens out, turning
            }
        }
        void Swell(double wide, double high) { root.SX *= (float)Math.Max(.03, wide); root.SY *= (float)Math.Max(.03, high); root.SZ *= (float)Math.Max(.03, wide); }
    }
}
