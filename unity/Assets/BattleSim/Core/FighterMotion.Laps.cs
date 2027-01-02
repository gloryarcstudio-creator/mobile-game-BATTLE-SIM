using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the cloths that hang from the belt of giants, lizards and beasts, one before and one behind ---- */

        Pose lapF, lapB;
        readonly double[] lap = new double[3], lapV = new double[3]; // how far the one before is lifted, the one behind, and both aside

        /// <summary>A cloth hangs plumb whatever the trunk does; the knee that comes forward lifts the one before, the leg that stays back the one behind; at a run they swing with the step, in the wind they fly.</summary>
        void Laps(Fighter f, double dt)
        {
            if (lapF == null) { int a = Model.Find("lapF"), b = Model.Find("lapB"); lapF = a < 0 ? none : Bones[a]; lapB = b < 0 ? none : Bones[b]; }
            if (lapF == none) return;
            double ahead = Math.Max(0, -Math.Min(legL.RX, legR.RX) - .14), after = Math.Max(0, Math.Max(legL.RX, legR.RX) - .14), down = dead ? Ease(Fallen) : 0;
            if (f == null || f.IceT <= 0 && f.StoneT <= 0)
            {
                double run = Clamp(v / 4, 0, 1.2) * m, g = Math.Abs(galeX) + Math.Abs(galeZ), flap = g * .12 * Sin(idle * 9.1);
                double before = (Math.Max(0, body.RX) + run * .1 * (1 + Sin(phase * 2)) + .03 * (1 + Sin(idle * 1.3)) + Math.Max(0, galeZ) * 1.1 + flap) * (1 - down), behind = (Math.Max(0, -body.RX) + run * (.3 + .12 * Sin(phase * 2 + 1)) + .5 * air + .03 * (1 + Sin(idle * 1.3 + 1)) + Math.Max(0, -galeZ) * 1.1 - flap) * (1 - down), side = (-body.RZ - (body.RY - spun) * .2 + run * .08 * Sin(phase) + galeX * .5) * (1 - down);
                for (double left = dt; left > 1e-6; left -= .01)
                {
                    double h = Math.Min(.01, left);
                    for (int i = 0; i < 3; i++) { double want = i == 0 ? Math.Max(before, ahead) : i == 1 ? Math.Max(behind, after) : side; lapV[i] += ((want - lap[i]) * 120 - lapV[i] * 10) * h; lap[i] += lapV[i] * h; }
                    for (int i = 0; i < 2; i++) if (lap[i] < 0) { lap[i] = 0; lapV[i] = Math.Max(0, lapV[i]); } // the legs are in the way
                }
            }
            lapF.RX -= (float)Clamp(Math.Max(lap[0], ahead), 0, 1.5); lapB.RX += (float)Clamp(Math.Max(lap[1], after), 0, 1.3); lapF.RZ += (float)Clamp(lap[2], -.3, .3); lapB.RZ += (float)Clamp(lap[2], -.3, .3);
        }
    }
}
