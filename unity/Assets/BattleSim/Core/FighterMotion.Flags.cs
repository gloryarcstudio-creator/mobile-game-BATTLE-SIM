using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- flags: cloth on three bones in a row; a wave runs from the pole to the tails ---- */

        Pose fl0, fl1, fl2; double wave, wafted, lanceUp; // where the wave is; which way the cloth flies; how far a pennon hangs back from its lance

        /// <summary>A flag streams behind whoever runs with it, turns with the wind of the field, flutters after a shot, and hangs a little when nothing moves it. Ice and stone hold it still.</summary>
        void Flags(Fighter f, double dt)
        {
            if (fl0 == null) { int a = Model.Find("fl0"); fl0 = a < 0 ? none : Bones[a]; if (a >= 0) { fl1 = Bones[Model.Find("fl1")]; fl2 = Bones[Model.Find("fl2")]; wave = (f == null ? 0 : f.X * 1.7 + f.Z) + idle * 5; } }
            if (fl0 == none) return;
            bool held = f != null && (f.IceT > 0 || f.StoneT > 0); double run = dead ? 0 : Clamp(v / 4, 0, 1.3) * m, g = Math.Min(1.5, Math.Abs(galeX) + Math.Abs(galeZ)), shot = rig == "engine" && f != null ? Math.Exp(-shotT * 2.2) : 0, stir = dead ? .12 : .42 + .5 * run + .6 * g + shot + (joyful ? .4 : 0);
            if (!held) wave += dt * (3.4 + 5.5 * Math.Min(1.6, stir));
            double a0 = .15 * stir, a1 = .42 * stir, a2 = .62 * stir, w0 = Sin(wave) * a0, w1 = Sin(wave - 1.3) * a1 + .05 * Sin(wave * .43), w2 = Sin(wave - 2.6) * a2 + .09 * Sin(wave * .61 + 1);
            if (lance != none)
            {   // from a lance: it hangs back along the shaft as that is levelled
                double low = Math.Max(0, Math.PI / 2 - .25 + lance.RX + rider.RX + body.RX); if (!held) lanceUp = To(lanceUp, dead ? 0 : Math.Min(1.15, low * .85), dt, 8);
                fl0.RX -= (float)lanceUp; fl0.RZ += (float)(w0 - galeX * .5); fl1.RZ += (float)w1; fl2.RZ += (float)w2; fl1.RX -= (float)(.06 + .05 * Sin(wave * .5)); return;
            }
            double side = galeX * 2, back = .5 + run * .8 - galeZ * 2; if (!held) wafted = To(wafted, dead ? 0 : Clamp(Math.Atan2(-side, back), -1.9, 1.9), dt, 4);
            double hang = .15 * (1 - Clamp(stir - .3)); fl0.RY += (float)(wafted + w0); fl1.RY += (float)w1; fl2.RY += (float)w2; fl0.RX -= (float)(hang * .5); fl1.RX -= (float)(hang * .6); fl2.RX -= (float)(hang * .6);
        }
    }
}
