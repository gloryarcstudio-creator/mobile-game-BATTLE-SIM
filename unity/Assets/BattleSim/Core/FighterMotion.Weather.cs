using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the wind of the field: cloaks and hair fly with it, he bends against it and screws up his eyes ---- */

        /// <summary>How hard the wind blows across the field now, a minus: to the left (Fixtures.Gale). Only for drawing; whoever shows a field sets it.</summary>
        public static double Gale;

        double galeX, galeZ; // the same as he feels it: towards his side, and from behind him (a minus: into his face)

        double towX, towZ;
        /// <summary>How hard the whirlpool of «Омут» tows at him, 0 to 1.</summary>
        public double Towed => Math.Sqrt(towX * towX + towZ * towZ);

        /// <summary>The current runs round the pool and in: whoever it has by the legs leans the other way, the free arm out for balance.</summary>
        void Tow(Fighter f, double dt)
        {
            double x = 0, z = 0, r = Math.Sqrt(f.X * f.X + f.Z * f.Z);
            if (Battle.Map.Whirl && !dead && r > .2 && r < Field.WhR && !f.Under && f.Inside == null && f.Arc == null && f.Y < 1 && !f.Def.Has("fly")) { double k = Math.Min(1, (Field.WhR - r) / (Field.WhR - Field.WhPool)) * (1 + .15 * Sin(idle * 3.1 + f.X)), c = f.X / r, s = f.Z / r, l = Math.Sqrt(Field.WhT * Field.WhT + Field.WhI * Field.WhI); k *= k; x = (-s * Field.WhT - c * Field.WhI) / l * k; z = (c * Field.WhT - s * Field.WhI) / l * k; }
            double cf = Math.Cos(f.Face), sf = Math.Sin(f.Face); towX = To(towX, x * cf - z * sf, dt, 5); towZ = To(towZ, x * sf + z * cf, dt, 5); double how = Towed; if (how < .01 || rig != "human" || f.IceT > 0 || f.StoneT > 0) return;
            double w = (f.Mass > 3.5 ? .4 : 1) * (1 - .6 * atk), rx = -.17 * towZ * w, rz = .2 * towX * w; body.RX += (float)rx; body.RZ += (float)rz; Footed(rx, rz); head.RX -= (float)(rx * .6); head.RZ -= (float)(rz * .6);
            double free = .5 * how * w * (1 - clutch) * (1 - aim); armL.RZ -= (float)free; if (atk <= 0 && special <= 0 && wind < .1) armR.RZ += (float)(free * .5);
        }

        void Weather(Fighter f, double dt)
        {
            Tow(f, dt);
            double g = f.Under || f.Inside != null || f.Hidden || dead ? 0 : Gale, gust = g * (1 + .22 * Sin(idle * 5.1 + f.X * .4) + .12 * Sin(idle * 13.7));
            galeX = To(galeX, gust * Math.Cos(f.Face), dt, 7); galeZ = To(galeZ, gust * Math.Sin(f.Face), dt, 7);
            if (Math.Abs(galeX) + Math.Abs(galeZ) < .01 || f.IceT > 0 || f.StoneT > 0) return;
            if (f.Def.Has("fly")) { body.RZ -= (float)(galeX * .22); body.RX += (float)(galeZ * .12); return; } // carried off a little, he rides it
            double weight = f.Mass > 3.5 ? .25 : 1; if (rig != "human") return;
            body.RZ += (float)(galeX * .085 * weight); body.RX += (float)((galeZ < 0 ? -galeZ * .15 : -galeZ * .03) * weight); head.RX += (float)(Math.Max(0, -galeZ) * .16 * weight); head.RZ -= (float)(galeX * .05 * weight);
        }
    }
}
