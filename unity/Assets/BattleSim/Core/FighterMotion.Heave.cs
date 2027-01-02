using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the orc who throws his own people: he grabs a friend, lifts him over his head and hurls him. In the battle the friend is in the air at once; here he is seen to get there ---- */

        double stoodX, stoodY, stoodZ; HeaveArc thrownBy;
        const double Lifted = .24, Hurled = .6; // how long he is on the way up over the head, and when he is where the battle has him, s

        /// <summary>The friend: from where he stood up over the orc's head, and from there after his own flight.</summary>
        void Hoisted(Fighter f)
        {
            var a = f.Arc; if (a == null || a.Pad || a.Tw || a.Ride || a.Resc || a.By == null) { thrownBy = null; stoodX = f.X; stoodY = f.Y; stoodZ = f.Z; return; }
            if (a != thrownBy) { thrownBy = a; double far = Battle.Hypot(stoodX - a.X0, stoodZ - a.Z0); if (far > 4) { stoodX = a.X0; stoodZ = a.Z0; } }
            double caught = Math.Min(Hurled, a.T * .7), t = a.Time; if (t >= caught) return;
            double up = Ease(t / Lifted), go = Clamp((t - Lifted) / (caught - Lifted)); go = go * go * (3 - 2 * go); double high = a.By.Def.Id == "heaver" ? 2.35 : 2.2;
            double x = stoodX + (a.X0 - stoodX) * up, y = stoodY + (high - stoodY) * Math.Sin(up * Math.PI / 2), z = stoodZ + (a.Z0 - stoodZ) * up; // close to the orc he is high already
            double dx = (x - f.X) * (1 - go), dy = (y - f.Y) * (1 - go), dz = (z - f.Z) * (1 - go), c = Math.Cos(f.Face), s = Math.Sin(f.Face), k = Math.Max(.2, Model.Scale);
            root.X += (float)((dx * c - dz * s) / k); root.Y += (float)(dy / k); root.Z += (float)((dx * s + dz * c) / k + .9 * up * (1 - go));
            root.RX -= (float)((Math.PI * .5 * up - Math.PI / 2 * a.Progress) * (1 - go)); // he lies on the two hands
        }

        double leant, landT = 9; const double Rises = .42;
        /// <summary>He who flies through the air turns over on his back; come down, he rolls up on his feet out of a crouch.</summary>
        void Lands(Fighter f, double dt)
        {
            if (f.Arc != null && !f.Arc.Ride) { leant = Math.PI / 2 * f.Arc.Progress; landT = 0; root.RX -= (float)leant; return; }
            if (landT >= Rises || dead) return; landT += dt; double u = Clamp(landT / Rises), left = 1 - Ease(u), low = Sin(Math.Sqrt(u) * Math.PI); root.RX -= (float)(leant * left); root.Y += (float)(.14 * left * Sin(leant));
            if (rig == "human") { Knees(.9 * low); armL.RX += (float)((-.9 - armL.RX) * low * .7); armR.RX += (float)((-.9 - armR.RX) * low * .7); armL.RZ -= (float)(.5 * low); armR.RZ += (float)(.5 * low); } else root.Y -= (float)(.05 * low);
        }

        /// <summary>The orc: down for him, up with both arms, and with the whole back after him.</summary>
        void Heaves()
        {
            if (k != "heaver" || special <= 0 || castLen < .65) return; double t = (1 - special) * castLen, share = Ease(t / .05) * (1 - Ease((t - .5) / .2)); if (share < .01) return;
            double up = Ease(t / (Lifted * .85)), go = Ease((t - Lifted - .04) / .15), total = -1.0 - 2.1 * up + 1.75 * go, bend = .7 * (1 - up) + .12 + .25 * go * (1 - go);
            Arms(share, total, bend, .1 + .12 * up); body.RX += (float)((.32 * (1 - up) - .2 * up * (1 - go) + .42 * go) * share); head.RX += (float)((-.3 * up * (1 - go) - .2 * go) * share);
        }
        void Arms(double share, double total, double bend, double wide)
        {
            armL.RX += (float)((total + bend - armL.RX) * share); armR.RX += (float)((total + bend - armR.RX) * share); elbL.RX += (float)((-bend - elbL.RX) * share); elbR.RX += (float)((-bend - elbR.RX) * share);
            armL.RY *= (float)(1 - share); armR.RY *= (float)(1 - share); armL.RZ += (float)((-wide - armL.RZ) * share); armR.RZ += (float)((wide - armR.RZ) * share);
        }
    }
}
