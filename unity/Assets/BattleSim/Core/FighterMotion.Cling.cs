using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- on somebody's back: the toffee on a foe's, gnawing at him, the remora on a friend's. She leaps there, holds on with arms and legs, and swings out when he turns ---- */

        Fighter backOf; double clungT, clungX, clungY, clungZ, clungFace, hostFace, whirled, whirlV, hugs;
        const double LeapT = .42;

        void Clings(Fighter f, double dt)
        {
            var h = f.ClingTo ?? f.RideH; if (h == null || dead || rig != "human") { backOf = null; clungX = f.X; clungY = f.Y; clungZ = f.Z; clungFace = f.Face; if (hugs <= 0) return; hugs = Math.Max(0, hugs - dt / .15); }
            else if (h != backOf) { backOf = h; clungT = 0; hostFace = h.Face; whirled = whirlV = 0; if (Battle.Hypot(clungX - f.X, clungZ - f.Z) > 4) { clungX = f.X; clungZ = f.Z; } }
            bool foe = f.ClingTo != null, on = h != null && backOf != null; double k = Math.Max(.2, Model.Scale);
            if (on)
            {
                clungT += dt; if (clungT > (foe ? LeapT * .6 : 0)) hugs = Math.Min(1, hugs + dt / .2); double by = Round(h.Face - hostFace); hostFace = h.Face; whirlV += (-whirled * 90 - whirlV * 9) * dt - by * 5; whirlV = Math.Max(-9, Math.Min(9, whirlV)); whirled = Math.Max(-.9, Math.Min(.9, whirled + whirlV * dt)); // he whirls round, she flies out to the side and comes back
                double u = clungT / LeapT; if (u < 1 && foe)
                {
                    double go = u * u * (3 - 2 * u), dx = (clungX - f.X) * (1 - go), dz = (clungZ - f.Z) * (1 - go), dy = (clungY - f.Y) * (1 - go) + Fighter.HeadH(h) * .6 * Sin(u * Math.PI), c = Math.Cos(f.Face), s = Sin(f.Face);
                    root.X += (float)((dx * c - dz * s) / k); root.Y += (float)(dy / k); root.Z += (float)((dx * s + dz * c) / k); root.RY += (float)(Round(clungFace - f.Face) * (1 - Ease(u * 1.15))); // over his head, turning in the air
                }
            }
            double q = Ease(hugs), bite = foe ? Math.Max(0, Sin(Clamp(f.Attacking / .3) * Math.PI)) : 0, tug = Sin(idle * 7) * .06, w = whirled;
            legL.RX += (float)((-1.25 - .1 * tug - legL.RX) * q); legR.RX += (float)((-1.25 + .1 * tug - legR.RX) * q); legL.RZ += (float)((-.5 - legL.RZ) * q); legR.RZ += (float)((.5 - legR.RZ) * q); kneeL.RX += (float)((1.0 - kneeL.RX) * q); kneeR.RX += (float)((1.0 - kneeR.RX) * q);
            armL.RX += (float)((-1.75 + tug - armL.RX) * q); elbL.RX += (float)((-.35 - elbL.RX) * q); armL.RY *= (float)(1 - q); armL.RZ += (float)((-.12 - armL.RZ) * q); elbL.RZ *= (float)(1 - q);
            if (foe) { armR.RX += (float)((-1.75 - tug - armR.RX) * q); elbR.RX += (float)((-.35 - elbR.RX) * q); armR.RY *= (float)(1 - q); armR.RZ += (float)((.12 - armR.RZ) * q); elbR.RZ *= (float)(1 - q); }
            body.RX += (float)((.12 + .12 * bite) * q); body.RY *= (float)(1 - .8 * q); head.RX += (float)((foe ? .5 * bite - .12 : -.1) * q); head.RZ += (float)(.28 * Sin(idle * 9) * bite * q);
            root.RZ += (float)(w * .9 * q); root.RY += (float)(w * .35 * q);
        }
    }
}
