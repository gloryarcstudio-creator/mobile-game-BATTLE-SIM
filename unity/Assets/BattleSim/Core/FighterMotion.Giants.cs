using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- giants: a paunch on a spring ---- */

        Pose belly;
        double sagY, sagYV, sagX, sagXV, wasY = double.NaN, wasTurn, lift1;

        /// <summary>A giant's paunch rises with his breath, drops at every step, swings aside when he turns and shakes when he is hit or laughs.</summary>
        void Paunch(Fighter f, double dt)
        {
            if (belly == null) { int i = Model.Find("belly"); belly = i < 0 ? none : Bones[i]; }
            if (belly == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0); double turn = body.RY - spun, y = body.Y;
            if (double.IsNaN(wasY)) { wasY = y; wasTurn = turn; }
            if (!still && dt > 0)
            {
                double vy = Clamp((y - wasY) / dt, -3, 3), vt = Clamp((turn - wasTurn) / dt, -8, 8); wasY = y; wasTurn = turn; lift1 = To(lift1, vy, dt, 25);
                double down = -.03 * lift1 - .02 * m * Math.Abs(Sin(phase)) - (joyful ? .02 * Math.Abs(Sin(idle * 9)) : 0), aside = -.012 * vt + .02 * m * Sin(phase);
                for (double left = dt; left > 1e-6; left -= .01) { double h = Math.Min(.01, left); sagYV += ((down - sagY) * 210 - sagYV * 6.5 - 1.5 * Hit) * h; sagXV += ((aside - sagX) * 180 - sagXV * 6.5) * h; sagY += sagYV * h; sagX += sagXV * h; }
            }
            double a = Clamp(sagY, -.055, .055), b = Clamp(sagX, -.06, .06), breath = dead ? 0 : Sin(idle * 1.6), flat = dead ? Ease(Fallen) : 0;
            belly.Y += (float)a; belly.X += (float)b; belly.RZ -= (float)(b * 1.5); belly.Z -= (float)(.03 * flat);
            belly.SZ *= (float)(1 + .05 * breath - a * .9 - .12 * flat); belly.SY *= (float)(1 + .015 * breath + a * .8); belly.SX *= (float)(1 - a * .6 + .06 * flat);
        }
    }
}
