using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the wind of the field: cloaks and hair fly with it, he bends against it and screws up his eyes ---- */

        /// <summary>How hard the wind blows across the field now, a minus: to the left (Fixtures.Gale). Only for drawing; whoever shows a field sets it.</summary>
        public static double Gale;

        double galeX, galeZ; // the same as he feels it: towards his side, and from behind him (a minus: into his face)

        void Weather(Fighter f, double dt)
        {
            double g = f.Under || f.Inside != null || f.Hidden || dead ? 0 : Gale, gust = g * (1 + .22 * Sin(idle * 5.1 + f.X * .4) + .12 * Sin(idle * 13.7));
            galeX = To(galeX, gust * Math.Cos(f.Face), dt, 7); galeZ = To(galeZ, gust * Math.Sin(f.Face), dt, 7);
            if (Math.Abs(galeX) + Math.Abs(galeZ) < .01 || f.IceT > 0 || f.StoneT > 0) return;
            if (f.Def.Has("fly")) { body.RZ -= (float)(galeX * .22); body.RX += (float)(galeZ * .12); return; } // carried off a little, he rides it
            double weight = f.Mass > 3.5 ? .25 : 1; if (rig != "human") return;
            body.RZ += (float)(galeX * .085 * weight); body.RX += (float)((galeZ < 0 ? -galeZ * .15 : -galeZ * .03) * weight); head.RX += (float)(Math.Max(0, -galeZ) * .16 * weight); head.RZ -= (float)(galeX * .05 * weight);
        }
    }
}
