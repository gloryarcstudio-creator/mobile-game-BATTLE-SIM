using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- where he looks ---- */
        Pose gazeL, gazeR;
        double gazeX, gazeY, gazeToX, gazeToY, gazeIn, gazeN, gazeBy;

        /// <summary>The coloured rings slide over the whites: to the foe in a battle, here and there in quick glances before it, to and fro in fear. They get there before the head does.</summary>
        void Glance(Fighter f, double dt, bool still)
        {
            if (gazeL == null) { int a = Model.Find("gazeL"), b = Model.Find("gazeR"); gazeL = a < 0 ? none : Bones[a]; gazeR = b < 0 ? none : Bones[b]; gazeBy = a < 0 ? 0 : Math.Abs(Model.Bones[a].Pos[0]) * .15; }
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
                gazeX = To(gazeX, Clamp(x, -1, 1), dt, 24); gazeY = To(gazeY, Clamp(y, -1, 1), dt, 24);
            }
            float mx = (float)(gazeX * gazeBy), my = (float)(gazeY * gazeBy * .75), lift = (float)(gazeBy * .12 * (Math.Abs(gazeX) + Math.Abs(gazeY))); // the eyes are set a little outward, so each slides in its own plane
            gazeL.X += mx * .93f - lift * .37f; gazeL.Z += mx * .37f + lift * .93f; gazeL.Y += my; gazeR.X += mx * .93f + lift * .37f; gazeR.Z += -mx * .37f + lift * .93f; gazeR.Y += my;
        }
    }
}
