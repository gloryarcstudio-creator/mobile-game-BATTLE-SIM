using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- long hair: loose, in a tail or in a plait; the lancer's cape and the fox tail on a hat ---- */

        Pose hair0, hair1;
        readonly double[] hang = new double[4], hangV = new double[4]; // back and aside, of the upper and of the lower half

        /// <summary>Long hair hangs from the head on two springs, the lower half later than the upper: it streams back at a run, flies out in a turn, swings on after a blow, and never goes through the back.</summary>
        void Hair(Fighter f, double dt)
        {
            if (hair0 == null) { int a = Model.Find("hair0"), b = Model.Find("hair1"); hair0 = a < 0 ? none : Bones[a]; hair1 = b < 0 ? none : Bones[b]; }
            if (hair0 == none) return;
            if (f == null || f.IceT <= 0 && f.StoneT <= 0)
            {
                double e = dead ? Ease(Fallen) : 0, lean = body.RX + (rider == none ? head.RX : rider.RX + face.RX), tilt = body.RZ + (rider == none ? head.RZ : rider.RZ), turn = body.RY - spun + (rider == none ? head.RY : rider.RY), run = Clamp(v / 6, 0, 1.2) * m;
                double back = (-lean * .8 + run * (.52 + .14 * Sin(phase * 2)) + .55 * air + .3 * Hit + .035 * Sin(idle * 1.4)) * (1 - e), side = (-tilt * .8 - turn * .35 + run * .1 * Sin(phase) + .03 * Sin(idle * .9 + 1)) * (1 - e);
                double low = dead && fallBack > 0 ? -.04 - .5 * e : -.04; if (dead && fallBack > 0) { back = -.5 * e; side = .3 * e * (fallTwist > 0 ? -1 : 1); } // face down: it lies on his shoulders
                if (joyful) back += .12 * Sin(idle * 7); if (!dead) { double g = Math.Abs(galeX) + Math.Abs(galeZ); back += Math.Max(-.1, -galeZ * 1.3) + (g - Math.Max(0, galeZ)) * .1 + g * .06 * Sin(idle * 10.3); side += galeX * .75 + g * .09 * Sin(idle * 8.7); }
                for (double left = dt; left > 1e-6; left -= .01)
                {
                    double h = Math.Min(.01, left);
                    for (int i = 0; i < 4; i++) { double want = i < 2 ? i == 0 ? back : side : hang[i - 2] * .75; hangV[i] += ((want - hang[i]) * (i < 2 ? 95 : 70) - hangV[i] * (i < 2 ? 8.5 : 7)) * h; hang[i] += hangV[i] * h; }
                    for (int i = 0; i < 4; i += 2) if (hang[i] < low) { hang[i] = low; hangV[i] = Math.Max(0, hangV[i]); } // the back is in the way
                }
            }
            hair0.RX += (float)Clamp(hang[0], -.55, 1.1); hair0.RZ += (float)Clamp(hang[1], -.6, .6); hair1.RX += (float)Clamp(hang[2] * .9, -.5, .9); hair1.RZ += (float)Clamp(hang[3] * .9, -.6, .6);
        }
    }
}
