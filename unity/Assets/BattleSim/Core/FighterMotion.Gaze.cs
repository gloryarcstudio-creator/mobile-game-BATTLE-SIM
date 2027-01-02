using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- where he looks ---- */
        Pose gazeL, gazeR;
        double gazeX, gazeY, gazeToX, gazeToY, gazeIn, gazeN, gazeBy;
        readonly double[] roll = new double[8]; double rollY, rollV, rollHit, rollTurn; bool goggling; // goggling eyes: how far each pupil has rolled and how fast

        /// <summary>The coloured rings slide over the whites: to the foe in a battle, here and there in quick glances before it, to and fro in fear. They get there before the head does.</summary>
        void Glance(Fighter f, double dt, bool still)
        {
            if (gazeL == null) { int a = Model.Find("gazeL"), b = Model.Find("gazeR"); gazeL = a < 0 ? none : Bones[a]; gazeR = b < 0 ? none : Bones[b]; gazeBy = a < 0 ? 0 : Math.Abs(Model.Bones[a].Pos[0]) * .15; a = Model.Find("googL"); b = Model.Find("googR"); if (a >= 0 && b >= 0) { goggling = true; gazeL = Bones[a]; gazeR = Bones[b]; gazeBy = Math.Abs(Model.Bones[a].Pos[0]) * .3; rollY = Model.Bones[a].Pos[1]; rollTurn = double.NaN; } }
            if (gazeL == none || gazeR == none) return;
            if (!still)
            {
                if ((gazeIn -= dt) <= 0)
                {
                    gazeN++; double p = Sin(born * 1.7 + gazeN * 12.9898) * 437.585, q = Sin(born * 2.3 + gazeN * 78.233) * 437.585; p -= Math.Floor(p); q -= Math.Floor(q);
                    gazeIn = .5 + 1.9 * q; gazeToX = p < .35 ? 0 : (p - .675) * 2.6; gazeToY = p < .35 ? 0 : (q - .6) * 1.1;
                }
                double x = gazeToX, y = gazeToY; var t = f?.Target;
                if (f != null && f.FearT > 0) { x = Sin(idle * 7 + born) * .9; y = Sin(idle * 4.3) * .3; }
                else if (t != null) { double dx = t.X - f.X, dz = t.Z - f.Z, a = Math.IEEERemainder(Math.Atan2(dx, dz) - f.Face, Math.PI * 2) - head.RY - body.RY, far = Math.Max(.6, Math.Sqrt(dx * dx + dz * dz)); x = Clamp(a * 2.2, -1, 1) + gazeToX * .12; y = Clamp((t.Y + 1.5 * t.R / .4 - f.Y - 1.5 * f.R / .4) / far * .9 + head.RX + body.RX, -1, 1); }
                if (heed > .3) { x = Clamp((heedA - head.RY - body.RY) * 2, -1, 1); y = 1; } // up at what comes down
                gazeX = To(gazeX, Clamp(x, -1, 1), dt, 24); gazeY = To(gazeY, Clamp(y, -1, 1), dt, 24);
            }
            if (goggling) { Goggle(f, dt, still); return; }
            float mx = (float)(gazeX * gazeBy), my = (float)(gazeY * gazeBy * .75), lift = (float)(gazeBy * .12 * (Math.Abs(gazeX) + Math.Abs(gazeY))); // the eyes are set a little outward, so each slides in its own plane
            gazeL.X += mx * .93f - lift * .37f; gazeL.Z += mx * .37f + lift * .93f; gazeL.Y += my; gazeR.X += mx * .93f + lift * .37f; gazeR.Z += -mx * .37f + lift * .93f; gazeR.Y += my;
        }

        /// <summary>The pupils of sweets and jelly lie loose in their round whites: they roll to where he looks, lag behind when he hops or turns, jump about at a knock and roll apart when he falls.</summary>
        void Goggle(Fighter f, double dt, bool still)
        {
            double high = root.Y * .5 + body.Y + body.SY * .6, turn = f == null ? body.RY : f.Face + body.RY, knock = Hit > .6f && rollHit <= .6 ? 1 : 0; rollHit = Hit;
            if (double.IsNaN(rollTurn)) { rollTurn = turn; rollY = high; for (int i = 0; i < 8; i++) roll[i] = 0; }
            if (still && !dead || dt <= 0) { rollTurn = turn; rollY = high; }
            else
            {
                double up = Math.Max(-4, Math.Min(4, (high - rollY) / dt)), push = Math.Max(-60, Math.Min(60, (up - rollV) / dt)), round = Math.Max(-6, Math.Min(6, Math.IEEERemainder(turn - rollTurn, Math.PI * 2) / dt)); rollY = high; rollTurn = turn; rollV = up;
                for (int e = 0; e < 2; e++)
                {
                    double sg = e == 0 ? -1 : 1, x = dead ? sg * .55 : gazeX, y = dead ? -.7 - sg * .25 : gazeY, hold = e == 0 ? 210 : 165; int k = e * 4; // one is always a little looser than the other
                    if (knock > 0) { roll[k + 2] += sg * 13; roll[k + 3] += 11 - 5 * e; }
                    for (double left = dt; left > 1e-6; left -= .01)
                    {
                        double h = Math.Min(.01, left); roll[k + 2] += ((x - roll[k]) * hold - round * 14 - roll[k + 2] * 15) * h; roll[k + 3] += ((y - roll[k + 1]) * hold - push * 2.2 - roll[k + 3] * 15) * h; roll[k] += roll[k + 2] * h; roll[k + 1] += roll[k + 3] * h;
                        double r = Math.Sqrt(roll[k] * roll[k] + roll[k + 1] * roll[k + 1]); if (r > 1) { double nx = roll[k] / r, ny = roll[k + 1] / r, v = roll[k + 2] * nx + roll[k + 3] * ny; roll[k] = nx; roll[k + 1] = ny; if (v > 0) { roll[k + 2] -= 1.4 * v * nx; roll[k + 3] -= 1.4 * v * ny; } } // the rim throws it back
                    }
                }
            }
            for (int e = 0; e < 2; e++) { var q = e == 0 ? gazeL : gazeR; double x = roll[e * 4], y = roll[e * 4 + 1]; q.X += (float)(x * gazeBy); q.Y += (float)(y * gazeBy * 1.1); q.Z -= (float)((x * x + y * y) * gazeBy * .12); }
        }
    }
}
